$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Data,System.Drawing,System.Windows.Forms
$bin=Join-Path $PSScriptRoot 'bin'
foreach($name in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_rccd_common.dll','kcs_drawingvisual.dll','kcs_common_wpf.dll','kcs_common_wpf_v2.dll','kcs_rcb_core.dll','kcs_rccd_core.dll'){
 [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))
}
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_rccd_app.exe'))
$app=[Windows.Application]::new()
[Windows.Application]::ResourceAssembly=$assembly
$app.ShutdownMode=[Windows.ShutdownMode]::OnExplicitShutdown
$flags=[Reflection.BindingFlags]'Instance,NonPublic'
function Assert($value,$message){if(-not $value){throw $message}}
function Field($name){return $window.GetType().GetField($name,$flags)}
function Call($name,$argsList){return $window.GetType().GetMethod($name,$flags).Invoke($window,$argsList)}
function Wait-Task($task){
 $frame=[Windows.Threading.DispatcherFrame]::new()
 $timer=[Windows.Threading.DispatcherTimer]::new([Windows.Threading.DispatcherPriority]::Background)
 $timer.Interval=[TimeSpan]::FromMilliseconds(5)
 $watch=[Diagnostics.Stopwatch]::StartNew()
 $state=@{ticks=0;timedOut=$false}
 $timer.add_Tick({
  $state.ticks++
  if($task.IsCompleted){$timer.Stop();$frame.Continue=$false}
  elseif($watch.Elapsed.TotalSeconds -gt 40){$state.timedOut=$true;$timer.Stop();$frame.Continue=$false}
 })
 $timer.Start()
 try{[Windows.Threading.Dispatcher]::PushFrame($frame)}finally{$timer.Stop()}
 Assert (-not $state.timedOut) 'Timed out waiting for scale update'
 Assert ($state.ticks -gt 0) 'UI dispatcher did not respond'
 return $task.GetAwaiter().GetResult()
}
try{
 $window=[kcs_rccd_app.MainWindow]::new()
 $window.WindowState=[Windows.WindowState]::Normal
 $window.Opacity=0; $window.ShowActivated=$false; $window.ShowInTaskbar=$false
 $window.Show()
 $busy=Field 'is_changing_drawing_mode'
 $config=Field 'project_draw_config'
 $overlay=$window.FindName('drawingModeOverlay')
 $main=$window.FindName('borMain')
 $method=$window.GetType().GetMethod('Change_Elevation_Scale',$flags)
 $same=$method.Invoke($window,@($config.GetValue($window).Scale_Ele.ToString()))
 Assert ($same.IsCompleted -and $same.Result -and -not $busy.GetValue($window)) 'Unchanged scale should not show progress'
 foreach($mode in $false,$true){
  (Field 'is_drawing_mode').SetValue($window,$mode)
  [void](Call 'Change_Drawing_Mode_Ex_Update_View' @())
  $target='35';if($mode){$target='30'}
  $task=$method.Invoke($window,@($target))
  Assert ($busy.GetValue($window) -and $overlay.Visibility -eq 'Visible' -and -not $main.IsEnabled) "Progress missing for mode $mode"
  Assert ($window.FindName('lblDrawingModeProgress').Text.Contains("1:$target")) 'Progress text missing target scale'
  $overlap=$method.Invoke($window,@('50'))
  Assert ($overlap.IsCompleted -and -not $overlap.Result) 'Concurrent scale change accepted'
  Assert (Wait-Task $task) "Scale update failed for mode $mode"
  Assert (-not $busy.GetValue($window) -and $overlay.Visibility -eq 'Collapsed' -and $main.IsEnabled) 'Busy state not released'
  Assert ($config.GetValue($window).Scale_Ele -eq [int]$target) 'Scale not committed'
 }
 $oldOutput=(Field 'drawing_output').GetValue($window)
 $oldSnapshot=(Field 'drawing_snapshot').GetValue($window)
 (Field 'project_title').SetValue($window,[kcs_rcb_core.cSTR_RCB_TitleBlockData]::new())
 $failed=$method.Invoke($window,@('50'))
 Assert (-not (Wait-Task $failed)) 'Invalid drawing unexpectedly succeeded'
 Assert ($config.GetValue($window).Scale_Ele -eq 30) 'Failed build changed scale'
 Assert ([object]::ReferenceEquals($oldOutput,(Field 'drawing_output').GetValue($window))) 'Failed build replaced drawing'
 Assert ($oldSnapshot -eq (Field 'drawing_snapshot').GetValue($window)) 'Failed build replaced snapshot'
 Assert (-not $busy.GetValue($window) -and $main.IsEnabled -and $overlay.Visibility -eq 'Collapsed') 'Failure left progress open'
 'PASS: Progress visible for preview and dossier; UI responds; overlapping changes blocked; unchanged scale skips work; failed build preserves scale/drawing and releases progress.'
}finally{
 if($null -ne $window){$window.Close()}
 $app.Shutdown()
}