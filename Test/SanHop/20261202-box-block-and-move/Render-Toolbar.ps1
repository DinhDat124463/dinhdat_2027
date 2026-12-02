$ErrorActionPreference='Stop'
$bin=Join-Path $PSScriptRoot 'ODA\bin';Set-Location $bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($n in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin "$n.dll"))}
$asm=[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_sanhop_app.exe'))
$c=[Activator]::CreateInstance($asm.GetType('kcs_sanhop_app.ucBoxLayoutEditor'))
$panel=$c.FindName('pnlBoxCommands');$c.FindName('pnlBoxLayoutEditor').Children.Remove($panel)
$root=[Windows.Controls.Border]::new();$root.Background=[Windows.Media.Brushes]::White;$root.Padding=[Windows.Thickness]::new(12);$root.Child=$panel
$root.Measure([Windows.Size]::new(980,75));$root.Arrange([Windows.Rect]::new(0,0,980,75));$root.UpdateLayout()
$bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new(980,75,96,96,[Windows.Media.PixelFormats]::Pbgra32);$bitmap.Render($root)
$enc=[Windows.Media.Imaging.PngBitmapEncoder]::new();$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap));$stream=[IO.File]::Create((Join-Path $PSScriptRoot 'box-toolbar.png'));try{$enc.Save($stream)}finally{$stream.Dispose()}