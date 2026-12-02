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
$timings=[Collections.Generic.List[object]]::new()
function MeasureAction($name,[scriptblock]$action){
 $watch=[Diagnostics.Stopwatch]::StartNew();$null=& $action;$watch.Stop()
 $timings.Add([pscustomobject]@{Stage=$name;Ms=[math]::Round($watch.Elapsed.TotalMilliseconds,2)})
}
OpenFloor 'Tầng 3';$ctrl=$w.FindName('boxLayoutControl');$view=$w.FindName('mainDrawingVisual')
$view.Measure([Windows.Size]::new(1280,720));$view.Arrange([Windows.Rect]::new(0,0,1280,720));$view.UpdateLayout()
Click 'btnLayBoxes'
for($i=0;$i -lt 5;$i++){
 $direction='Right';if($i%2){$direction='Left'}
 MeasureAction 'FullMoveClick' {Click ('btnMoveBoxes'+$direction);$w.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)}
}
$p=Call 'Capture_Project' ([object[]]@([string]$dest))
$caps=[Collections.Generic.List[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolygon]]::new();foreach($c in [kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.ColumnCaps)){$caps.Add($c)}
$markers=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.StructuralOpenings)
for($i=0;$i -lt 5;$i++){
 MeasureAction 'CloneLayoutInputs' {
  foreach($name in 'structuralOpeningObjects','beamMembers','recognizedColumns','loweredBoxRegions','boxOrigin','boxSettings','slabMembers'){$v=Field $name;if($null -ne $v){$null=[Newtonsoft.Json.JsonConvert]::DeserializeObject((Json $v),$v.GetType())}}
  $null=[kcs_sanhop_core.molFunc_ScanData]::Capture_Scan_Objects((Field 'capRegions'))
 }
 MeasureAction 'LayBoxesCore' {$null=[kcs_sanhop_core.molFunc_BoxPlacement]::Lay_Boxes($markers,'','KCS_CHI','',$p.Beams,$caps,$p.LoweredRegions,$p.BoxOrigin,$p.BoxSettings,$errors,$p.Slabs,$p.Columns,$null)}
 if($errors.Count){throw ($errors -join '; ')}
 MeasureAction 'DrawBoxes' {$null=[kcs_sanhop_core.molFunc_BoxPlacement]::Draw_Boxes((Field 'placedBoxes'),$true)}
 MeasureAction 'BoxLayoutKey' {$null=Call 'Get_Box_Layout_Key' ([object[]]@())}
 MeasureAction 'RefreshPlan' {[void](Call 'Refresh_Plan' ([object[]]@($false)));$w.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)}
 MeasureAction 'DrawViewport' {$view.Draw($false)}
 MeasureAction 'SaveSession' {[void](Call 'Save_Session' ([object[]]@()))}
 MeasureAction 'GroupedFloorTitle' {[void](Call 'Get_Grouped_Plan_Floor_Name' ([object[]]@([kcs_sanhop_core.ENUM_PlanSheet]::Boxes,$p)))}
}
$summary=@(foreach($g in $timings|Group-Object Stage){$samples=@($g.Group.Ms|Sort-Object);[pscustomobject]@{Stage=$g.Name;MedianMs=$samples[[int][math]::Floor($samples.Count/2)];MinMs=$samples[0];MaxMs=$samples[-1]}})
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'timings.json'),($timings|ConvertTo-Json))
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'summary.json'),($summary|ConvertTo-Json))
"Floor 3: $($p.Boxes.Count) boxes, $($p.Beams.Count) beams, $($p.SourceObjects.Count) source records"
$summary|Format-Table -AutoSize