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
function WaitTask([scriptblock]$done){
 $frame=[Windows.Threading.DispatcherFrame]::new();$timer=[Windows.Threading.DispatcherTimer]::new();$timer.Interval=[TimeSpan]::FromMilliseconds(1)
 $watch=[Diagnostics.Stopwatch]::StartNew()
 $tick=[EventHandler]{if((& $done) -or $watch.Elapsed.TotalSeconds -gt 30){$frame.Continue=$false}}
 $timer.add_Tick($tick);$timer.Start();try{[Windows.Threading.Dispatcher]::PushFrame($frame)}finally{$timer.Stop();$timer.remove_Tick($tick)}
 if($watch.Elapsed.TotalSeconds -gt 30){throw 'wait timeout'}
}
function WaitMove {WaitTask {-not (Field 'boxMoveRunning')}}
function SaveMove {[void](Call 'Save_Session' ([object[]]@()));Check (-not (Field 'boxMoveNeedsSave')) 'pending movement saved'}
OpenFloor 'Tầng 3';$ctrl=$w.FindName('boxLayoutControl');$view=$w.FindName('mainDrawingVisual');Click 'btnLayBoxes'
$before=(Field 'boxOrigin').Copy(0,0,0);Click 'btnMoveBoxesRight';Click 'btnLayBoxes'
Check ((Field 'boxOrigin').X -eq $before.X+10) 'rebuild during pending move uses newest origin';VerifyLayout 'rebuild during move'
$before=Json (Field 'boxOrigin');$beforeBoxes=Json (Field 'placedBoxes');Click 'btnMoveBoxesUp'
$w.FindName('mnuUndo').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.MenuItem]::ClickEvent))
Check ((Json (Field 'boxOrigin')) -ceq $before -and (Json (Field 'placedBoxes')) -ceq $beforeBoxes) 'undo during worker restores previous saved state'
$w.FindName('mnuRedo').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.MenuItem]::ClickEvent));VerifyLayout 'redo after undo during worker'
# Default origin and decimal coordinates must preserve old placement semantics.
SetField 'boxOrigin' $null;Click 'btnLayBoxes';$default=Call 'Get_Effective_Box_Origin' ([object[]]@());Click 'btnMoveBoxesLeft';SaveMove
Check ((Field 'boxOrigin').X -eq $default.X-10 -and (Field 'boxOrigin').Y -eq $default.Y) 'default origin shifts exactly 10 mm';VerifyLayout 'default origin'
$origin=(Field 'boxOrigin').Copy(0.25,0.75,0);SetField 'boxOrigin' $origin;Click 'btnLayBoxes';Click 'btnMoveBoxesDown';SaveMove
Check ((Field 'boxOrigin').X -eq $origin.X -and (Field 'boxOrigin').Y -eq $origin.Y-10) 'fractional origin retained';VerifyLayout 'fractional origin'
$before=(Field 'boxOrigin').Copy(0,0,0);Click 'btnMoveBoxesRight'
Check (Call 'Save_Before_Replace' ([object[]]@())) 'project close replace saves pending worker'
Check ((Field 'boxOrigin').X -eq $before.X+10) 'save before replace keeps latest origin';VerifyLayout 'save before replace'
[IO.File]::WriteAllText((Join-Path $run 'boundary-checks.json'),($checks|ConvertTo-Json))
"PASS $($checks.Count) boundary checks"