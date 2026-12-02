$ErrorActionPreference='Stop'
$bin='D:\dinhdat_2027\Test\RCCd\DetailLayoutWpf\bin'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Data
foreach($name in @('Newtonsoft.Json.dll','kcs_common.dll','kcs_drawingvisual.dll','kcs_rccd_common.dll','kcs_common_wpf.dll','kcs_rccd_core.dll')){[Reflection.Assembly]::LoadFrom((Join-Path $bin $name))|Out-Null}
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_rccd_app.exe'))
[Windows.Application]::ResourceAssembly=$assembly
$app=New-Object Windows.Application;$app.ShutdownMode=[Windows.ShutdownMode]::OnExplicitShutdown
$type=$assembly.GetType('kcs_rccd_app.MainWindow');$flags=[Reflection.BindingFlags]'Instance,NonPublic'
$view=[Activator]::CreateInstance($type)
try{
 $view.WindowState=[Windows.WindowState]::Normal
 $view.Width=1920;$view.Height=1080;$view.Left=-22000;$view.Top=0
 $view.ShowInTaskbar=$false;$view.ShowActivated=$false;$view.Opacity=0
 $view.Show()
 $view.UpdateLayout();$view.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)
 $general=$type.GetField('project_general_settings',$flags).GetValue($view)
 $general.text_height_mm=[decimal]3.5
 $textHeight=$view.FindName('txtDrawingTextHeight')
 if($null -ne $textHeight){$textHeight.Text='3.5'}
 $type.GetField('is_detail_preview',$flags).SetValue($view,$true)
 $detailed=$view.FindName('radPreviewDetailed')
 if($null -ne $detailed){$detailed.IsChecked=$true}
 $method=$type.GetMethod('Reset_Preview',$flags)
 $method.Invoke($view,@())|Out-Null
 $view.UpdateLayout();$view.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)
 $type.GetMethod('Draw_Preview',$flags).Invoke($view,@())|Out-Null
 $view.UpdateLayout();$view.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)
 $cells=$type.GetField('detail_preview_cells',$flags).GetValue($view)
 if($cells.Count -ne 16){throw ('Expected 16 actual CAD preview cells; got '+$cells.Count)}
 $surface=$view.Content
 $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new([int][Math]::Ceiling($surface.ActualWidth),[int][Math]::Ceiling($surface.ActualHeight),96,96,[Windows.Media.PixelFormats]::Pbgra32)
 $bitmap.Render($surface)
 $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
 $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
 $output='D:\dinhdat_2027\Test\RCCd\DetailLayoutWpf\rccd-color-layout-wpf.png'
 $stream=[IO.File]::Create($output)
 try{$encoder.Save($stream)}finally{$stream.Dispose()}
 Write-Output ('Rendered real MainWindow: '+$bitmap.PixelWidth+' x '+$bitmap.PixelHeight+'; '+$cells.Count+' CAD cells; '+$output)
}finally{$view.Close();$app.Shutdown()}