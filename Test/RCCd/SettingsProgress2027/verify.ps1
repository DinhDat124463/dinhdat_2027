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
function Pump-Until($condition){
 $watch=[Diagnostics.Stopwatch]::StartNew()
 while(-not (& $condition)){
  if($watch.Elapsed.TotalSeconds -gt 45){throw 'UI test timed out'}
  $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)
 }
}
function Invoke-Dialog($handler,$viewType,$accept){
 $state=@{error=$null;closed=$false}
 $timer=[Windows.Threading.DispatcherTimer]::new()
 $timer.Interval=[TimeSpan]::FromMilliseconds(20)
 $timer.add_Tick({
  try{
   $dialog=@($app.Windows | Where-Object {$_.GetType().Name -eq $viewType}) | Select-Object -First 1
   if($dialog){
    $timer.Stop()
    $dialog.Opacity=0
    if($viewType -eq 'vGeneralSettings'){$dialog.FindName('radCenterNotes').IsChecked=$true}
    if($accept){
     $name=@{vGeneralSettings='Save_Settings';vDrawSettings='Accept_Settings';vStoryElevation='Accept_Click'}[$viewType]
     [void]$dialog.GetType().GetMethod($name,$flags).Invoke($dialog,@($null,[Windows.RoutedEventArgs]::new()))
    }else{$dialog.DialogResult=$false}
    $state.closed=$true
   }
  }catch{$state.error=$_;$timer.Stop();if($dialog){$dialog.Close()}}
 })
 $timer.Start()
 try{[void](Call $handler @($null,[Windows.RoutedEventArgs]::new()))}finally{$timer.Stop()}
 if($state.error){throw $state.error}
 Assert $state.closed "Dialog $viewType was not handled"
 if($accept){
  Assert ((Field 'is_changing_drawing_mode').GetValue($window)) "Missing busy after $viewType completion"
  Assert ($window.FindName('drawingModeOverlay').Visibility -eq 'Visible') "Missing overlay: $viewType"
  Assert (-not $window.FindName('borMain').IsEnabled) 'Main UI not locked'
  Pump-Until { -not (Field 'is_changing_drawing_mode').GetValue($window) }
 }else{
  Assert (-not (Field 'is_changing_drawing_mode').GetValue($window)) 'Cancel started work'
 }
 Assert ($window.FindName('drawingModeOverlay').Visibility -eq 'Collapsed' -and $window.FindName('borMain').IsEnabled) 'Busy was not released'
}
try{
 [Windows.EventManager]::RegisterClassHandler([Windows.Window],[Windows.FrameworkElement]::LoadedEvent,[Windows.RoutedEventHandler]{param($sender,$e) if($sender -is [Windows.Window]){$sender.Opacity=0;$sender.ShowInTaskbar=$false}})
 $window=[kcs_rccd_app.MainWindow]::new()
 $window.WindowState=[Windows.WindowState]::Normal
 $window.Opacity=0;$window.ShowActivated=$false;$window.ShowInTaskbar=$false
 $window.Show()
 [Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new())
 $method=$window.GetType().GetMethod('Apply_Settings',$flags)
 $busy=Field 'is_changing_drawing_mode'
 foreach($mode in 'simple','detail','dossier'){
  (Field 'is_drawing_mode').SetValue($window,($mode -eq 'dossier'))
  (Field 'is_detail_preview').SetValue($window,($mode -eq 'detail'))
  [void](Call 'Change_Drawing_Mode_Ex_Update_View' @())
  Invoke-Dialog 'Edit_General_Settings' 'vGeneralSettings' $true
  Invoke-Dialog 'Edit_Draw_Settings' 'vDrawSettings' $true
  Invoke-Dialog 'Edit_Stories' 'vStoryElevation' $true
  "PASS: actual General/Draw/Story completion buttons show and release progress in $mode."
 }
 Invoke-Dialog 'Edit_General_Settings' 'vGeneralSettings' $false
 Invoke-Dialog 'Edit_Draw_Settings' 'vDrawSettings' $false
 Invoke-Dialog 'Edit_Stories' 'vStoryElevation' $false
 $state=@{runs=0}
 $action=[Func[bool]]({$state.runs++;return $true}.GetNewClosure())
 $first=$method.Invoke($window,@($action,'test progress',$false))
 Assert ($busy.GetValue($window)) 'Progress not immediate'
 $second=$method.Invoke($window,@($action,'duplicate',$false))
 Assert ($second.IsCompleted -and -not $second.Result) 'Duplicate accepted'
 Assert (Wait-Task $first) 'Successful callback failed'
 Assert ($state.runs -eq 1) 'Callback ran more than once'
 $failure=[Func[bool]]{throw 'Injected test exception'}
 $task=$method.Invoke($window,@($failure,'failure',$false))
 Assert (-not (Wait-Task $task)) 'Exception succeeded'
 Assert (-not $busy.GetValue($window) -and $window.FindName('borMain').IsEnabled) 'Exception left UI locked'
 $rejected=[Func[bool]]{return $false}
 Assert (-not (Wait-Task ($method.Invoke($window,@($rejected,'rejected',$false))))) 'Rejected validation succeeded'
 Assert (-not $busy.GetValue($window)) 'Rejected validation left busy'
 (Field 'project_title').SetValue($window,[kcs_rcb_core.cSTR_RCB_TitleBlockData]::new())
 Assert (-not (Wait-Task ($method.Invoke($window,@($action,'build failure',$false))))) 'Invalid dossier build succeeded'
 Assert (-not $busy.GetValue($window) -and $null -eq (Field 'drawing_output').GetValue($window)) 'Failed build left busy or stale output'
 (Field 'project_title').SetValue($window,$null)
 Assert (Wait-Task ($method.Invoke($window,@($action,'retry',$false)))) 'Retry after failure failed'
 'PASS: cancel, repeated clicks, validation rejection, exception, failed build and retry cleanup.'

 $fixture=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText('D:\dinhdat_2027\Test\RCCd\TitleSheets2027\fixtures\Hai-to-co-ten-va-so.rcb26'))
 $title=[Newtonsoft.Json.JsonConvert]::DeserializeObject($fixture['TitleBlock'].ToString(),[kcs_rcb_core.cSTR_RCB_TitleBlockData])
 foreach($outcome in 'success','failure','exception'){
  $state=@{calls=0;applied=0}
  $completion=[Threading.Tasks.TaskCompletionSource[bool]]::new()
  $apply=[Func[kcs_rcb_core.cSTR_RCB_TitleBlockData,Threading.Tasks.Task[bool]]] {param($candidate) $state.calls++;return $completion.Task}
  $editor=[kcs_rccd_app.ucRccdTitleBlockEditor]::new($title,$null,$null,$apply)
  $editor.add_Applied({$state.applied++})
  $click=$editor.GetType().GetMethod('btnApply_Click',$flags)
  [void]$click.Invoke($editor,@($null,[Windows.RoutedEventArgs]::new()))
  Assert ($editor.IsBusy -and $editor.FindName('prgSource').Visibility -eq 'Visible') 'Title progress missing immediately'
  Assert (-not $editor.FindName('btnApply').IsEnabled -and -not $editor.FindName('btnCancel').IsEnabled) 'Title actions not locked'
  Pump-Until {$state.calls -gt 0 -or -not $editor.IsBusy}
  Assert ($state.calls -eq 1 -and $editor.IsBusy) 'Title stopped progress before callback finished'
  [void]$click.Invoke($editor,@($null,[Windows.RoutedEventArgs]::new()))
  Assert ($state.calls -eq 1) 'Title duplicate applied'
  if($outcome -eq 'exception'){$completion.SetException([Exception]::new('Injected title failure'))}
  else{$completion.SetResult(($outcome -eq 'success'))}
  Pump-Until {-not $editor.IsBusy}
  Assert ($editor.FindName('prgSource').Visibility -eq 'Collapsed' -and $editor.FindName('btnApply').IsEnabled) 'Title progress not released'
  $expected=0;if($outcome -eq 'success'){$expected=1}
  Assert ($state.applied -eq $expected) 'Title closed on failed apply'
  "PASS: title completion progress and duplicate prevention: $outcome."
 }
}finally{
 if($window){$window.Close()}
 $app.Shutdown()
}