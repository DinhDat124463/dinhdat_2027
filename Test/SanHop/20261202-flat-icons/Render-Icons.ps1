$ErrorActionPreference='Stop'
$bin='D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\bin\Debug'
Set-Location $bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework,System.Xaml
foreach($n in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin "$n.dll"))}
$asm=[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_sanhop_app.exe'))
if(-not [Windows.Application]::Current){ $app=New-Object Windows.Application }
$dict=[Windows.Markup.XamlReader]::Parse([IO.File]::ReadAllText('D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\Controls\SidebarIcons.xaml'))
$keys='SidebarIconSettings','SidebarIconTitleBlock','SidebarIconFloors','SidebarIconGrid','SidebarIconScan','SidebarIconColumns','SidebarIconBeamPlan','SidebarIconBottomSteel','SidebarIconBottomAdditional','SidebarIconBoxes','SidebarIconTopSteel','SidebarIconTopAdditional','SidebarIconShearSteel','SidebarIconBeamDrawing','SidebarIconBeamSchedule','SidebarIconSlabSchedule','SidebarIconFooting','SidebarIconExport'
$panel=New-Object Windows.Controls.WrapPanel; $panel.Width=540; $panel.Background=[Windows.Media.BrushConverter]::new().ConvertFrom('#4CAF50')
foreach($k in $keys){ $b=New-Object Windows.Controls.Border; $b.Width=60; $b.Height=48; $img=New-Object Windows.Controls.Image; $img.Width=30; $img.Height=30; $img.Source=$dict[$k]; $b.Child=$img; $panel.Children.Add($b)|Out-Null }
$panel.Measure([Windows.Size]::new(540,1000)); $panel.Arrange([Windows.Rect]::new(0,0,540,$panel.DesiredSize.Height)); $panel.UpdateLayout()
$bmp=New-Object Windows.Media.Imaging.RenderTargetBitmap 540,([int]$panel.DesiredSize.Height),96,96,([Windows.Media.PixelFormats]::Pbgra32); $bmp.Render($panel)
$enc=New-Object Windows.Media.Imaging.PngBitmapEncoder; $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp)); $fs=[IO.File]::Create((Join-Path $PSScriptRoot 'icons.png')); $enc.Save($fs); $fs.Close(); 'saved'
