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
OpenFloor 'Tầng 3';$ctrl=$w.FindName('boxLayoutControl');$view=$w.FindName('mainDrawingVisual')
$view.Measure([Windows.Size]::new(1280,720));$view.Arrange([Windows.Rect]::new(0,0,1280,720));$view.UpdateLayout()
Click 'btnLayBoxes';$view.Draw($true)
$origin0=Json (Field 'boxOrigin');$boxes0=Json (Field 'placedBoxes')
$originalFile=[IO.File]::ReadAllText($dest);$historyCount=(Field 'planHistory').Count
$cache=Field 'boxMoveBaseScene';Check ($null -ne $cache) 'full refresh prepares background scene'
$timings=[Collections.Generic.List[object]]::new()
foreach($direction in 'Right','Left','Up','Down','Right'){
 $old=(Field 'boxOrigin').Copy(0,0,0);$watch=[Diagnostics.Stopwatch]::StartNew();Click ('btnMoveBoxes'+$direction);$inputMs=$watch.Elapsed.TotalMilliseconds
 WaitMove;$watch.Stop();$timings.Add([pscustomobject]@{Direction=$direction;InputMs=$inputMs;PreviewMs=$watch.Elapsed.TotalMilliseconds})
 $new=Field 'boxOrigin';$dx=0;$dy=0;switch($direction){'Right'{$dx=10}'Left'{$dx=-10}'Up'{$dy=10}'Down'{$dy=-10}}
 Check ($new.X-$old.X -eq $dx -and $new.Y-$old.Y -eq $dy) "$direction exact 10 mm"
 Check ([object]::ReferenceEquals($cache,(Field 'boxMoveBaseScene'))) "$direction retains background scene"
 Check (Call 'Boxes_Are_Current' ([object[]]@())) "$direction layout key current"
}
Check ([IO.File]::ReadAllText($dest) -ceq $originalFile) 'no disk write between rapid steps'
$start=(Field 'boxOrigin').Copy(0,0,0);$watch=[Diagnostics.Stopwatch]::StartNew()
for($i=0;$i -lt 10;$i++){Click 'btnMoveBoxesRight'}
$runningTask=Field 'boxMoveTask';WaitMove;$watch.Stop()
Check ((Field 'boxOrigin').X-$start.X -eq 100 -and (Field 'boxOrigin').Y -eq $start.Y) 'ten rapid requests accumulate 100 mm'
Check ([object]::ReferenceEquals($runningTask,(Field 'boxMoveTask'))) 'burst uses one worker task'
$burstMs=$watch.Elapsed.TotalMilliseconds
SaveMove;VerifyLayout 'coalesced burst'
Check ((Field 'planHistory').Count -eq $historyCount+1) 'gesture creates one history entry'
$finalOrigin=Json (Field 'boxOrigin');$finalBoxes=Json (Field 'placedBoxes')
$w.FindName('mnuUndo').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.MenuItem]::ClickEvent))
Check ((Json (Field 'boxOrigin')) -ceq $origin0 -and (Json (Field 'placedBoxes')) -ceq $boxes0) 'undo restores whole gesture'
$w.FindName('mnuRedo').RaiseEvent([Windows.RoutedEventArgs]::new([Windows.Controls.MenuItem]::ClickEvent))
Check ((Json (Field 'boxOrigin')) -ceq $finalOrigin -and (Json (Field 'placedBoxes')) -ceq $finalBoxes) 'redo restores final result'
OpenCopy;Check ((Json (Field 'boxOrigin')) -ceq $finalOrigin -and (Json (Field 'placedBoxes')) -ceq $finalBoxes) 'reopen final movement'
$ctrl=$w.FindName('boxLayoutControl');$view=$w.FindName('mainDrawingVisual')
Click 'btnMoveBoxesUp';SaveMove;VerifyLayout 'save during worker waits for final origin'
$before=Json (Field 'boxOrigin');Click 'btnMoveBoxesDown';WaitMove
WaitTask {-not (Field 'boxMoveNeedsSave')};Check (-not (Field 'boxMoveNeedsSave')) 'idle timer saves without another user command'
VerifyLayout 'idle autosave'
$before=Json (Field 'boxOrigin');$beforeBoxes=Json (Field 'placedBoxes');Click 'btnMoveBoxesRight';(Field 'boxSettings').OriginOffsetX+=1;WaitMove
Check ((Json (Field 'boxOrigin')) -ceq $before -and (Json (Field 'placedBoxes')) -ceq $beforeBoxes) 'changed source discards in-flight result'
OpenCopy;$ctrl=$w.FindName('boxLayoutControl');$view=$w.FindName('mainDrawingVisual')
$before=Json (Field 'boxOrigin');$settings=$ctrl.FindName('boxSettingsControl');$length=$settings.FindName('txtNormalLength').Text;$settings.FindName('txtNormalLength').Text='bad';Click 'btnMoveBoxesRight'
Check ((Json (Field 'boxOrigin')) -ceq $before -and -not (Field 'boxMoveRunning')) 'invalid input keeps model and starts no worker'
$settings.FindName('txtNormalLength').Text=$length
# Hover uses actual viewport hit testing; moving between boxes must reuse the group overlay.
$view.Measure([Windows.Size]::new(1280,720));$view.Arrange([Windows.Rect]::new(0,0,1280,720));$view.UpdateLayout();$view.Draw($true)
$boxes=Field 'placedBoxes'
function HoverBox($index){
 $b=$boxes[$index];$x=($b.Points.X|Measure-Object -Average).Average;$y=($b.Points.Y|Measure-Object -Average).Average
 $screen=$view.SYS_Viewport.WorldToScreen([Windows.Point]::new($x,$y));SetField 'planMousePreviewPoint' $screen;SetField 'planMousePreviewPending' $true
 [void](Call 'Render_Plan_Mouse_Preview' ([object[]]@($null,[EventArgs]::Empty)))
}
HoverBox 0;$hover=$view.SYS_PreviewObjectData
$ids=@($hover|Where-Object {$_.indentify_data.object_type -eq [kcs_common.clsSYS_TYPE+ENUM_ElementType]::Model_Area}|ForEach-Object {$_.indentify_data.object_id}|Sort-Object -Unique)
Check ($ids.Count -eq $boxes.Count) 'hover one box highlights every box'
Check ((Field 'selectedPlanMembers').Count -eq 0) 'group hover does not select boxes for automatic dimensions'
HoverBox 1;Check ([object]::ReferenceEquals($hover,$view.SYS_PreviewObjectData)) 'hover another box reuses same overlay'
$bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new(1280,720,96,96,[Windows.Media.PixelFormats]::Pbgra32);$bitmap.Render($view);$enc=[Windows.Media.Imaging.PngBitmapEncoder]::new();$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap));$stream=[IO.File]::Create((Join-Path $run 'hover.png'));try{$enc.Save($stream)}finally{$stream.Dispose()}
SetField 'planMousePreviewPoint' ([Windows.Point]::new(-1000,-1000));SetField 'planMousePreviewPending' $true;[void](Call 'Render_Plan_Mouse_Preview' ([object[]]@($null,[EventArgs]::Empty)))
Check ($null -eq (Field 'planHoveredIdentity') -and $view.SYS_PreviewObjectData.Count -eq 0) 'hover clears off boxes'
# Any regular refresh rebuilds the base after architecture/geometry changes.
$baseBefore=Field 'boxMoveBaseScene';[void](Call 'Refresh_Plan' ([object[]]@($false)));Check (-not [object]::ReferenceEquals($baseBefore,(Field 'boxMoveBaseScene'))) 'normal refresh invalidates background cache'
# Switching floor while a request is running must persist the move to the original floor.
$before=(Field 'boxOrigin').Copy(0,0,0);Click 'btnMoveBoxesRight'
$target=(ReadBuilding $dest).Floors|Where-Object Name -eq 'Tầng 4'
$ctx=[Threading.SynchronizationContext]::Current;[Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new($w.Dispatcher))
try{$switch=Call 'Switch_Floor' ([object[]]@($target.Id,$null))}finally{[Threading.SynchronizationContext]::SetSynchronizationContext($ctx)}
WaitTask {$switch.IsCompleted};Check $switch.Result 'switch floor waits for movement'
$saved=ReadBuilding $dest;$third=($saved.Floors|Where-Object Name -eq 'Tầng 3').Plan
Check ($third.BoxOrigin.X -eq $before.X+10) 'pending movement saved on original floor'
Check ((Call 'Get_Active_Floor' ([object[]]@())).Name -eq 'Tầng 4') 'destination floor remains correct'
$timings|Format-Table -AutoSize
"Burst10PreviewMs=$([math]::Round($burstMs,2))"
[IO.File]::WriteAllText((Join-Path $run 'timings.json'),($timings|ConvertTo-Json))
[IO.File]::WriteAllText((Join-Path $run 'checks.json'),($checks|ConvertTo-Json))
"PASS $($checks.Count) fast movement and hover checks"