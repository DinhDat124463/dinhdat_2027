param([string]$BinDirectory=(Join-Path $PSScriptRoot 'bin'))
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Xaml,System.Data,System.Windows.Forms
foreach($name in @('Newtonsoft.Json.dll','kcs_common.dll','kcs_drawingvisual.dll','kcs_rccd_common.dll','kcs_common_wpf.dll','kcs_rcb_core.dll','kcs_rccd_core.dll','kcs_rccd_app.exe')){
 [void][Reflection.Assembly]::LoadFrom((Join-Path $BinDirectory $name))
}
[System.Windows.Application]::ResourceAssembly=[kcs_rccd_app.MainWindow].Assembly
$app=New-Object System.Windows.Application
$app.ShutdownMode=[System.Windows.ShutdownMode]::OnExplicitShutdown
function Pump { [System.Windows.Threading.Dispatcher]::CurrentDispatcher.Invoke([System.Windows.Threading.DispatcherPriority]::ApplicationIdle,[Action]{}) }
function Check($condition,[string]$description) { if(-not $condition){throw $description}; Write-Output "PASS: $description" }
function Click($button){$button.RaiseEvent([System.Windows.RoutedEventArgs]::new([System.Windows.Controls.Button]::ClickEvent)); Pump}
function Save-Visual($element,[string]$name){
 $element.UpdateLayout()
 $bitmap=[System.Windows.Media.Imaging.RenderTargetBitmap]::new([int][Math]::Ceiling($element.ActualWidth),[int][Math]::Ceiling($element.ActualHeight),96,96,[System.Windows.Media.PixelFormats]::Pbgra32)
 $bitmap.Render($element)
 $encoder=New-Object System.Windows.Media.Imaging.PngBitmapEncoder
 $encoder.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
 $stream=[IO.File]::Create((Join-Path $PSScriptRoot $name))
 try{$encoder.Save($stream)}finally{$stream.Dispose()}
}
$window=$null
try{
 $config=[kcs_rccd_core.clsRccdDrawSettings]::Create_Default_Config()
 $before=[Newtonsoft.Json.JsonConvert]::SerializeObject($config)
 $window=[kcs_rccd_app.vDrawSettings]::new($config,2,$null)
 $window.WindowStartupLocation=[System.Windows.WindowStartupLocation]::Manual
 $window.Left=-15000
 $window.Top=-15000
 $window.ShowInTaskbar=$false
 $window.ShowActivated=$false
 $popup=$window.FindName('popupDrawModeHelp')
 $image=$window.FindName('imgDrawModeHelp')
 $button=$window.FindName('btnDrawModeInfo')
 $image.Opacity=0
 $window.Show()
 Pump
 Check ($button.Style -eq $window.FindResource('KCS_InfoButton')) 'Uses shared KCS_InfoButton style'
 Check ($image.Source.PixelWidth -gt 1000 -and $image.Source.PixelHeight -gt 700) 'Embedded help image loaded from application resource'
 Check (-not $popup.IsOpen) 'Help is closed when settings opens'
 $image.MaxHeight=1
 Click $button
 Check $popup.IsOpen 'Info click opens illustration'
 Check ($image.ActualWidth -le $image.MaxWidth+1 -and $image.ActualHeight -le $image.MaxHeight+1) 'Illustration fits working area limits'
 Write-Output ('Image display: {0} x {1}; screen limits: {2} x {3}' -f $image.ActualWidth,$image.ActualHeight,$image.MaxWidth,$image.MaxHeight)
 $source=[System.Windows.PresentationSource]::FromVisual($image)
 $key=[System.Windows.Input.KeyEventArgs]::new([System.Windows.Input.Keyboard]::PrimaryDevice,$source,0,[System.Windows.Input.Key]::Escape)
 $key.RoutedEvent=[System.Windows.Input.Keyboard]::PreviewKeyDownEvent
 $image.RaiseEvent($key)
 Pump
 Check (-not $popup.IsOpen -and $key.Handled) 'Escape closes image without closing settings'
 Check $window.IsVisible 'Settings remains open after Escape'
 Click $button
 Click $button
 Check (-not $popup.IsOpen) 'Second Info click closes illustration'
 Click $button
 $outside=[System.Windows.Input.MouseButtonEventArgs]::new([System.Windows.Input.Mouse]::PrimaryDevice,0,[System.Windows.Input.MouseButton]::Left)
 $outside.RoutedEvent=[System.Windows.Input.Mouse]::PreviewMouseDownEvent
 $window.FindName('radByStory').RaiseEvent($outside)
 Pump
 Check (-not $popup.IsOpen) 'Clicking another setting closes illustration'
 Check (-not $outside.Handled) 'Outside click remains available for editing settings'
 Click $button
 $window.Left-=1
 Pump
 Check (-not $popup.IsOpen) 'Moving settings closes floating illustration'
 Check ($window.FindName('cboLapCycle').SelectedItem -eq 2) 'Existing lap-cycle input preserved'
 Check ([Newtonsoft.Json.JsonConvert]::SerializeObject($config) -eq $before) 'Help interactions leave drawing configuration unchanged'
 $image.Opacity=1
 Save-Visual $window.Content 'settings-info-button.png'
 Save-Visual $image 'help-at-display-size.png'
 $image.Opacity=0
 Click $button
 $window.Close()
 Pump
 Check (-not $popup.IsOpen) 'Closing settings also closes illustration'
 Write-Output 'WPF runtime checks passed.'
}finally{
 if($window -ne $null){$window.Close()}
 $app.Shutdown()
}