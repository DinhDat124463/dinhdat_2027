$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Data
$bin=Join-Path $PSScriptRoot 'bin'
foreach($name in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_rccd_common.dll','kcs_drawingvisual.dll','kcs_common_wpf.dll','kcs_common_wpf_v2.dll','kcs_rcb_core.dll','kcs_rccd_core.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))}
function Assert($value,$message){if(-not $value){throw $message}}
function Json($value){[Newtonsoft.Json.JsonConvert]::SerializeObject($value)}
$p=[kcs_rccd_core.cRccdProjectData]::new()
$p.foundation_level_mm=-1500
foreach($i in 1..4){$s=[kcs_common.clsSYS_TYPE+cSTR_Story_byLevel]::new();$s.id=$i;$s.label="Tầng $i";$s.level=$i*3900;$p.stories.Add($s)}
$svc=[kcs_rccd_core.clsRccdColumnService]::new()
$cols=$null
Assert ($svc.Create_Sample_Columns($p.stories,[ref]$cols)) ($svc.msg_error -join ';')
$p.columns=$cols
foreach($c in $cols){Assert ($c.quantity -eq 1) 'Default quantity'}
$n=0
foreach($bad in '','0','-1','1.5','abc','2147483648'){
 Assert (-not $svc.Read_Column_Quantity($bad,[ref]$n)) "Accepted invalid $bad"
 Assert ($svc.msg_error.Count -eq 1) 'Errors not reset'
}
Assert ($svc.Read_Column_Quantity(' 12 ',[ref]$n) -and $n -eq 12 -and $svc.msg_error.Count -eq 0) 'Valid quantity'
$oldJson=(Json $p) -replace '"quantity":1,',''
$old=[Newtonsoft.Json.JsonConvert]::DeserializeObject($oldJson,[kcs_rccd_core.cRccdProjectData])
Assert (@($old.columns|Where-Object quantity -ne 1).Count -eq 0) 'Old file default'
$files=[kcs_rccd_core.clsRccdProjectFile]::new()
$cols[0].quantity=7
Assert ($files.Save_Project((Join-Path $PSScriptRoot 'quantity.rccd26'),$p)) ($files.msg_error -join ';')
$restored=$null
Assert ($files.Load_Project((Join-Path $PSScriptRoot 'quantity.rccd26'),[ref]$restored)) ($files.msg_error -join ';')
Assert ($restored.columns[0].quantity -eq 7) 'Save/load quantity'
$copy=$null
Assert ($svc.Copy_Column($cols[0].id,$cols,$p.stories,[ref]$copy)) ($svc.msg_error -join ';')
Assert ($copy.quantity -eq 7) 'Copy quantity'
$cols[0].quantity=0
Assert (-not $svc.Check_Columns($cols,$p.stories)) 'Invalid model quantity accepted'
$cols[0].quantity=1
$draw=[kcs_rccd_core.clsRccdDrawingService]::new()
$base=$draw.Build_Drawing_Pages($p)
$baseText=Json $base
$cols[0].quantity=7
$changed=$draw.Build_Drawing_Pages($p)
Assert ($changed.Count -eq $base.Count) 'Quantity duplicated pages'
Assert ((Json $changed).Replace('(SL: 7)','(SL: 1)') -ceq $baseText) 'Quantity changed representative geometry or bar notes'
$elev=[kcs_rccd_core.clsRccdColumnElevationService]::new()
foreach($cycle in 1..3){
 foreach($c in $cols){
  foreach($story in $p.stories){
   $c.quantity=1;$a=$elev.Build_Elevation($c,$story.id,$p.stories,$p.foundation_level_mm,$p.drawing_config,$cycle)
   $c.quantity=7;$b=$elev.Build_Elevation($c,$story.id,$p.stories,$p.foundation_level_mm,$p.drawing_config,$cycle)
   Assert ($null -ne $a -and $null -ne $b) ($elev.msg_error -join ';')
   Assert ((Json $a.Bars) -ceq (Json $b.Bars)) 'Quantity changed elevation geometry'
   for($i=0;$i -lt $a.Bar_Groups.Count;$i++){
    Assert ($a.Bar_Groups[$i].Quantity -eq $b.Bar_Groups[$i].Quantity) 'Representative note multiplied'
    Assert ($b.Bar_Groups[$i].Schedule_Quantity -eq $a.Bar_Groups[$i].Schedule_Quantity*7) 'Schedule multiplier/owner wrong'
   }
  }
 }
}
'PASS core: defaults, integer validation, old JSON, persistence, copy, drawings, schedule data x7 for four shapes and cycles 1-3.'
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_rccd_app.exe'))
[Windows.Application]::ResourceAssembly=$assembly
$app=[Windows.Application]::new();$app.ShutdownMode='OnExplicitShutdown'
$flags=[Reflection.BindingFlags]'Instance,NonPublic'
function Field($name){$w.GetType().GetField($name,$flags)}
function Call($name,$values){$w.GetType().GetMethod($name,$flags).Invoke($w,$values)}
function Pump{$w.UpdateLayout();$app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)}
function Wait-Task($t){
 $watch=[Diagnostics.Stopwatch]::StartNew()
 while(-not $t.IsCompleted){Pump;if($watch.Elapsed.TotalSeconds -gt 45){throw 'UI task timeout'}}
 $t.GetAwaiter().GetResult()
}
function Find-Inputs($node){
 if($node -is [Windows.Controls.TextBox] -and $node.DataContext -is [kcs_rccd_core.cRccdColumnData]){,$node}
 for($i=0;$i -lt [Windows.Media.VisualTreeHelper]::GetChildrenCount($node);$i++){Find-Inputs ([Windows.Media.VisualTreeHelper]::GetChild($node,$i))}
}
try{
 $w=[kcs_rccd_app.MainWindow]::new();$w.Opacity=0;$w.ShowActivated=$false;$w.ShowInTaskbar=$false;$w.WindowState='Normal';$w.Show()
 [Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new())
 (Field 'is_restoring_column_history').SetValue($w,$true)
 $actual=(Field 'project_columns').GetValue($w);$actual.Clear()
 foreach($c in $cols){$c.quantity=1;$actual.Add($c)}
 $stories=(Field 'project_stories').GetValue($w);$stories.Clear();foreach($s in $p.stories){$stories.Add($s)}
 (Field 'is_restoring_column_history').SetValue($w,$false)
 [void](Call 'Draw_Preview' @());Pump
 $inputs=@(Find-Inputs ($w.FindName('listColumns')))
 Assert ($inputs.Count -gt 0) 'Quantity controls missing'
 $input=$inputs[0];$id=$input.DataContext.id
 $input.Text='5'
 $t=Call 'Edit_Column_Quantity' @($input)
 Wait-Task $t
 Assert ($actual[0].quantity -eq 5 -and $input.Text -eq '5') 'Inline commit/binding failed'
 [void](Call 'Apply_Column_History' @($false));Pump
 Assert ($actual[0].quantity -eq 1) 'Undo failed'
 [void](Call 'Apply_Column_History' @($true));Pump
 Assert ($actual[0].quantity -eq 5) 'Redo failed'
 $targets=[Collections.Generic.List[Tuple[int,int]]]::new()
 foreach($s in $actual[0].sections){$targets.Add([Tuple]::Create([int]$id,[int]$s.level_id))}
 $dialog=[kcs_rccd_app.vBatchColumnSections]::new($actual,$stories,$targets)
 Assert ($dialog.FindName('txtColumnQuantity').Text -eq '5') 'Editor did not read inline quantity'
 $dialog.Opacity=0;$dialog.ShowActivated=$false;$dialog.ShowInTaskbar=$false
 $state=@{error=$null;ran=$false}
 $timer=[Windows.Threading.DispatcherTimer]::new();$timer.Interval=[TimeSpan]::FromMilliseconds(30)
 $timer.add_Tick({
  $timer.Stop()
  try{
   $dialog.FindName('txtColumnQuantity').Text='9'
   [void]$dialog.GetType().GetMethod('Complete_Click',$flags).Invoke($dialog,@($null,[Windows.RoutedEventArgs]::new()))
   $state.ran=$true
  }catch{$state.error=$_;$dialog.Close()}
 })
 $timer.Start();[void]$dialog.ShowDialog();$timer.Stop()
 if($state.error){throw $state.error}
 Assert ($state.ran -and $dialog.Result_Columns[0].quantity -eq 9) 'Editor completion failed'
 Assert ($actual[0].quantity -eq 5) 'Editor mutated source before apply'
 (Field 'is_restoring_column_history').SetValue($w,$true)
 for($i=0;$i -lt $actual.Count;$i++){$actual[$i]=$dialog.Result_Columns[$i]}
 (Field 'is_restoring_column_history').SetValue($w,$false);Pump
 $inputs=@(Find-Inputs ($w.FindName('listColumns')))
 Assert ($inputs[0].Text -eq '9') 'List did not refresh from editor'
 $input=$inputs[0];$input.Text='0';Wait-Task (Call 'Edit_Column_Quantity' @($input))
 Assert ($actual[0].quantity -eq 9 -and $input.Text -eq '9') 'Invalid inline input changed model'
 Assert (Call 'Edit_Column_Quantity_Ex_Is_Input' @($input)) 'Quantity input not excluded from drag/double click'
 $key=[Windows.Input.KeyEventArgs]::new([Windows.Input.Keyboard]::PrimaryDevice,[Windows.PresentationSource]::FromVisual($w),0,[Windows.Input.Key]::Escape)
 $key.RoutedEvent=[Windows.Input.Keyboard]::PreviewKeyDownEvent
 $input.Text='123'
 $input.RaiseEvent($key)
 Assert ($input.Text -eq '9' -and $actual[0].quantity -eq 9 -and $key.Handled) 'Escape did not cancel quantity'
 $targets.Add([Tuple]::Create([int]$actual[1].id,[int]$actual[1].sections[0].level_id))
 $mixed=[kcs_rccd_app.vBatchColumnSections]::new($actual,$stories,$targets)
 Assert ($mixed.FindName('txtColumnQuantity').Text -eq '') 'Mixed quantities should leave editor blank'
 $mixed.Close()
 (Field 'is_drawing_mode').SetValue($w,$true)
 [void](Call 'Change_Drawing_Mode_Ex_Update_View' @())
 $input.Text='6';Wait-Task (Call 'Edit_Column_Quantity' @($input))
 Assert ($actual[0].quantity -eq 6) 'Dossier quantity update failed'
 Assert ((Field 'drawing_snapshot').GetValue($w).Contains('"quantity":6')) 'Dossier cache not invalidated'
 Assert (-not (Field 'is_changing_drawing_mode').GetValue($w)) 'Busy did not release'
 'PASS WPF: actual list template, inline save, undo/redo, modal editor, synchronization, invalid input rollback, dossier refresh.'
}finally{if($w){$w.Close()};$app.Shutdown()}