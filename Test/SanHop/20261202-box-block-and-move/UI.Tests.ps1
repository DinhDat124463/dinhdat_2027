param([string]$Mode,[string]$Bin)
$ErrorActionPreference='Stop'
if(-not $Bin){$Bin=Join-Path $PSScriptRoot "$Mode\bin"}
Set-Location $Bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $Bin "$name.dll"))}
$appFile='kcs_sanhop_app.exe'
if($Mode -like '*AutoCAD*'){
 $appFile='kcs_sanhop_oda.dll';$cad='C:\Program Files\Autodesk\AutoCAD 2023';$env:PATH=$cad+';'+$env:PATH
 foreach($n in 'AcCoreMgd','AcDbMgd','AcMgd'){[void][Reflection.Assembly]::LoadFrom((Join-Path $cad "$n.dll"))}
}
$asm=[Reflection.Assembly]::LoadFrom((Join-Path $Bin $appFile));$mw=$asm.GetType('kcs_sanhop_app.MainWindow',$true)
$instance=[Reflection.BindingFlags]'Instance,Public,NonPublic';$static=[Reflection.BindingFlags]'Static,Public,NonPublic'
$checks=[Collections.Generic.List[string]]::new()
function Check($ok,$label){if(-not $ok){throw "FAIL $label"};$checks.Add($label)}
function Json($v){[Newtonsoft.Json.JsonConvert]::SerializeObject($v)}
function Field($name){return ,$mw.GetField($name,$instance).GetValue($w)}
function SetField($name,$v){$mw.GetField($name,$instance).SetValue($w,$v)}
function Call($name,$values){return ,$mw.GetMethod($name,$instance).Invoke($w,$values)}
function ReadBuilding($path){[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText($path),[kcs_sanhop_core.cSTR_SanHopBuilding])}
$run=Join-Path $PSScriptRoot "$Mode-ui";[void][IO.Directory]::CreateDirectory($run)
$dest=Join-Path $run 'project.sanhop';$errors=[Collections.Generic.List[string]]::new()
$app=[Windows.Application]::Current;if(-not $app){$app=[Windows.Application]::new()}
$w=$mw.GetConstructor($instance,$null,[type[]]@([string],[bool]),$null).Invoke([object[]]@([string](Join-Path $run 'settings.json'),$false))
SetField 'sessionPath' ([string](Join-Path $run 'session.sanhop'))
function OpenFloor($floorName){
 $d=ReadBuilding (Join-Path $PSScriptRoot 'input.sanhop');$f=@($d.Floors|Where-Object Name -eq $floorName)[0]
 $d.ActiveFloorId=$f.Id;$d.ProjectPath=$dest;[IO.File]::WriteAllText($dest,(Json $d))
 OpenCopy
}
function OpenCopy {
 $load=[kcs_sanhop_core.molFunc_Project].GetMethod('Load_Building',$static)
 $a=[object[]]@([string]$dest,$null,$null,$errors,$false);$p=$load.Invoke($null,$a)
 if(-not $p){throw ($errors -join '; ')}
 [void](Call 'Set_Opened_Building' ([object[]](,$a[1])));[void](Call 'Apply_Opened_Project' ([object[]]@($p,$a[2],[string]$dest)))
 $w.FindName('rdbBoxes').IsChecked=$true
}
function Click($name){$ctrl.FindName($name).RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.Button]::ClickEvent))}
function VerifyLayout($label){
 $e=[Collections.Generic.List[string]]::new()
 $p=Call 'Capture_Project' ([object[]]@([string]$dest))
 $caps=[Collections.Generic.List[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolygon]]::new()
 foreach($x in [kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.ColumnCaps)){$caps.Add($x)}
 $markers=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.StructuralOpenings)
 $actual=[kcs_sanhop_core.molFunc_BoxPlacement]::Lay_Boxes($markers,'','KCS_CHI','',$p.Beams,$caps,$p.LoweredRegions,$p.BoxOrigin,$p.BoxSettings,$e,$p.Slabs,$p.Columns,$null)
 Check ($e.Count -eq 0) "$label core succeeds"
 Check ((Json $actual) -ceq (Json (Field 'placedBoxes'))) "$label UI equals recomputed layout"
 Check (Call 'Boxes_Are_Current' ([object[]]@())) "$label layout key current"
 $saved=ReadBuilding $dest;$sf=($saved.Floors|Where-Object Id -eq $saved.ActiveFloorId).Plan
 Check ((Json $sf.BoxOrigin) -ceq (Json $p.BoxOrigin)) "$label origin saved"
 Check ((Json $sf.Boxes) -ceq (Json $actual)) "$label boxes saved"
}
OpenFloor 'Tầng 3';$ctrl=$w.FindName('boxLayoutControl')
Click 'btnLayBoxes';VerifyLayout 'baseline picked fractional origin'
$baseOrigin=Json (Field 'boxOrigin');$baseBoxes=Json (Field 'placedBoxes')
$otherBefore=ReadBuilding $dest
foreach($entry in @(@('Left',-10,0),@('Up',0,10),@('Down',0,-10),@('Right',10,0))){
 $origin=Field 'boxOrigin';$x=$origin.X;$y=$origin.Y
 Click ('btnMoveBoxes'+$entry[0]);$newOrigin=Field 'boxOrigin'
 Check ($newOrigin.X-$x -eq $entry[1] -and $newOrigin.Y-$y -eq $entry[2]) "$($entry[0]) exact 10 mm with fractional origin"
 VerifyLayout $entry[0]
}
Check ((Json (Field 'boxOrigin')) -ceq $baseOrigin) 'opposite directions restore origin'
Check ((Json (Field 'placedBoxes')) -ceq $baseBoxes) 'opposite directions restore layout'
$otherAfter=ReadBuilding $dest
foreach($f in $otherBefore.Floors|Where-Object Name -ne 'Tầng 3'){
 $a=($otherAfter.Floors|Where-Object Id -eq $f.Id).Plan
 Check ((Json $a.Boxes) -ceq (Json $f.Plan.Boxes) -and (Json $a.BoxOrigin) -ceq (Json $f.Plan.BoxOrigin)) "$($f.Name) not changed by arrows"
}
Click 'btnMoveBoxesRight';$movedOrigin=Json (Field 'boxOrigin');$movedBoxes=Json (Field 'placedBoxes')
$w.FindName('mnuUndo').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.MenuItem]::ClickEvent))
Check ((Json (Field 'boxOrigin')) -ceq $baseOrigin) 'undo restores grid origin'
Check ((Json (Field 'placedBoxes')) -ceq $baseBoxes) 'undo restores layout'
$w.FindName('mnuRedo').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.MenuItem]::ClickEvent))
Check ((Json (Field 'boxOrigin')) -ceq $movedOrigin -and (Json (Field 'placedBoxes')) -ceq $movedBoxes) 'redo restores shifted layout'
OpenCopy
Check ((Json (Field 'boxOrigin')) -ceq $movedOrigin -and (Json (Field 'placedBoxes')) -ceq $movedBoxes) 'reopen restores origin and boxes'
SetField 'recognitionInProgress' $true;Click 'btnMoveBoxesLeft';SetField 'recognitionInProgress' $false
Check ((Json (Field 'boxOrigin')) -ceq $movedOrigin) 'busy click ignored'
$settings=$ctrl.FindName('boxSettingsControl');$old=$settings.FindName('txtNormalLength').Text;$settings.FindName('txtNormalLength').Text='bad'
Click 'btnMoveBoxesLeft'
Check ((Json (Field 'boxOrigin')) -ceq $movedOrigin -and (Json (Field 'placedBoxes')) -ceq $movedBoxes) 'invalid settings keep old origin and boxes'
$settings.FindName('txtNormalLength').Text=$old
OpenFloor 'Tầng 4';$ctrl=$w.FindName('boxLayoutControl');Check ($null -eq (Field 'boxOrigin')) 'floor starts with default origin'
$default=Call 'Get_Effective_Box_Origin' ([object[]]@());Click 'btnMoveBoxesLeft';$shifted=Field 'boxOrigin'
Check ($shifted.X -eq $default.X-10 -and $shifted.Y -eq $default.Y) 'default origin moves left without clamping'
VerifyLayout 'default left'
Click 'btnMoveBoxesDown';VerifyLayout 'default down'
$panel=$ctrl.FindName('pnlBoxCommands');$panel.Measure([Windows.Size]::new(1200,100));$panel.Arrange([Windows.Rect]::new(0,0,1200,100));$panel.UpdateLayout()
$bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new(1200,100,96,96,[Windows.Media.PixelFormats]::Pbgra32);$bitmap.Render($panel)
$enc=[Windows.Media.Imaging.PngBitmapEncoder]::new();$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap));$stream=[IO.File]::Create((Join-Path $run 'toolbar.png'));try{$enc.Save($stream)}finally{$stream.Dispose()}
[IO.File]::WriteAllText((Join-Path $run 'checks.json'),($checks|ConvertTo-Json))
"PASS $($checks.Count) WPF checks"