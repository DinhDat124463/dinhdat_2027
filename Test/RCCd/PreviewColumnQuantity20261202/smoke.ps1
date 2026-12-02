$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Xaml,System.Data
$bin='D:\kcs-devteam-2027\detailing-softs\rccd\2026\kcs_rccd_app\bin\Debug'
foreach($name in @('Newtonsoft.Json.dll','kcs_common.dll','kcs_drawingvisual.dll','kcs_rccd_common.dll','kcs_common_wpf.dll','kcs_common_wpf_v2.dll','kcs_rcb_core.dll','kcs_rccd_core.dll','kcs_rccd_app.exe')){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))}
[Windows.Application]::ResourceAssembly=[kcs_rccd_app.MainWindow].Assembly
$app=[Windows.Application]::new();$app.ShutdownMode='OnExplicitShutdown'
$flags=[Reflection.BindingFlags]'Instance,NonPublic'
function Field($name){$w.GetType().GetField($name,$flags)}
function Call($name,$values){$w.GetType().GetMethod($name,$flags).Invoke($w,$values)}
function Pump{$w.UpdateLayout();$app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)}
function Runs($drawing){if($drawing -is [Windows.Media.GlyphRunDrawing]){Write-Output (-join $drawing.GlyphRun.Characters)}elseif($drawing -is [Windows.Media.DrawingGroup]){foreach($child in $drawing.Children){Runs $child}}}
function Capture($name){$root=$w.Content;$bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new([int]$root.ActualWidth,[int]$root.ActualHeight,96,96,[Windows.Media.PixelFormats]::Pbgra32);$bmp.Render($root);$enc=[Windows.Media.Imaging.PngBitmapEncoder]::new();$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp));$file=[IO.File]::Create((Join-Path $PSScriptRoot $name));try{$enc.Save($file)}finally{$file.Dispose()}}
$w=$null
try{
 $w=[kcs_rccd_app.MainWindow]::new();$w.WindowStartupLocation='Manual';$w.WindowState='Normal';$w.Left=-15000;$w.Top=-15000;$w.Width=1600;$w.Height=900;$w.ShowActivated=$false;$w.ShowInTaskbar=$false;$w.Show();Pump
 [Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new())
 $columns=(Field 'project_columns').GetValue($w);$columns[1].quantity=2; $w.FindName('listColumns').Items.Refresh(); Pump
 foreach($detailed in @($false,$true)){
  (Field 'is_detail_preview').SetValue($w,$detailed);[void](Call 'Draw_Preview' @());Pump
  $text=@(Runs ((Field 'preview_column_visual').GetValue($w).Drawing)) -join ''
  Write-Output "Detailed=$detailed : $text"
  if(-not $text.Contains('C-1 (SL: 1)') -or -not $text.Contains('C-2 (SL: 2)')){throw 'Caption missing name or quantity'}
  Capture ('preview-'+$detailed+'.png')
 }
 $viewport=(Field 'preview_viewport').GetValue($w);$viewBefore=@($viewport.Scale,$viewport.CenterX,$viewport.CenterY) -join '|'
 $input=[Windows.Controls.TextBox]::new();$input.DataContext=$columns[1];$input.Text='5'
 $task=Call 'Edit_Column_Quantity' @($input);$watch=[Diagnostics.Stopwatch]::StartNew()
 while(-not $task.IsCompleted){Pump;if($watch.Elapsed.TotalSeconds -gt 30){throw 'Quantity update timeout'}}
 $task.GetAwaiter().GetResult();Pump
 $text=@(Runs ((Field 'preview_column_visual').GetValue($w).Drawing)) -join ''
 if(-not $text.Contains('C-2 (SL: 5)')){throw 'Footer did not update after quantity edit'}
 if((@($viewport.Scale,$viewport.CenterX,$viewport.CenterY) -join '|') -ne $viewBefore){throw 'Quantity update changed viewport'}
 $target=(Field 'preview_column_name_targets').GetValue($w) | Where-Object {$_.Item1 -eq $columns[1].id} | Select-Object -First 1
 $point=[Windows.Point]::new($target.Item2.X+$target.Item2.Width/2,$target.Item2.Y+$target.Item2.Height/2)
 [void](Call 'Edit_Preview_Column_Name' @($point))
 if($w.FindName('txtPreviewColumnName').Text -ne 'C-2'){throw 'Quantity leaked into name editor'}
 Write-Output 'PASS: Both previews show quantities; actual quantity edit refreshes footer; viewport preserved; rename editor contains only column name.'
}finally{if($w){$w.Close()};$app.Shutdown()}