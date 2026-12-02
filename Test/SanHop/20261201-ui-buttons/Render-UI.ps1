$ErrorActionPreference='Stop'
$bin='D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\bin\Debug'
$out=$PSScriptRoot
Set-Location $bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework,System.Xaml
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin "$name.dll"))}
$asm=[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_sanhop_app.exe'))
if([Windows.Application]::Current -eq $null){ $app=New-Object Windows.Application; $app.ShutdownMode='OnExplicitShutdown' }
$flags=[Reflection.BindingFlags]'Instance,Public,NonPublic'
function Field($obj,$name){ $p=$obj.GetType().GetProperty($name,$flags); if($p){return $p.GetValue($obj)}; $fi=$obj.GetType().GetField($name,$flags); if(-not $fi){$fi=$obj.GetType().GetField("_"+$name,$flags)}; $fi.GetValue($obj) }
function Save-Png($element,$file,$width){
 $element.Measure([Windows.Size]::new($width,[double]::PositiveInfinity))
 $h=[Math]::Max(20,$element.DesiredSize.Height)
 $element.Arrange([Windows.Rect]::new(0,0,$width,$h)); $element.UpdateLayout()
 $bmp=New-Object Windows.Media.Imaging.RenderTargetBitmap ([int]$width),([int]$h),96,96,([Windows.Media.PixelFormats]::Pbgra32)
 $bg=New-Object Windows.Controls.Border;
 $dv=New-Object Windows.Media.DrawingVisual; $dc=$dv.RenderOpen(); $dc.DrawRectangle([Windows.Media.Brushes]::White,$null,[Windows.Rect]::new(0,0,$width,$h)); $dc.Close(); $bmp.Render($dv)
 $bmp.Render($element)
 $enc=New-Object Windows.Media.Imaging.PngBitmapEncoder; $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
 $fs=[IO.File]::Create((Join-Path $out $file)); $enc.Save($fs); $fs.Close(); "saved $file ($width x $([int]$h))"
}
# 1. Bảng CT/CC: thiếu hộp trên Tầng mái, kết quả cũ nguồn.
$shear=[Activator]::CreateInstance($asm.GetType('kcs_sanhop_app.ucShearRebarEditor',$true))
$shear.GetType().GetMethod('Show_Conditions',$flags).Invoke($shear,@('Tầng mái',4,0))
$shear.GetType().GetMethod('Show_Source_Status',$flags).Invoke($shear,@($true,$false))
(Field $shear 'lblQuantities').Text='CT 52 vị trí · CC 9 cụm · chỉnh tay 0'
(Field $shear 'btnGenerateAllFloors').Content='Tất cả tầng (7)'
$wrap=New-Object Windows.Controls.Border; $wrap.Padding='12'; $wrap.Child=$shear
Save-Png $wrap 'shear-panel-blocked.png' 390
$shear.GetType().GetMethod('Show_Conditions',$flags).Invoke($shear,@('Tầng mái',4,120))
$shear.GetType().GetMethod('Show_Source_Status',$flags).Invoke($shear,@($true,$true))
Save-Png $wrap 'shear-panel-ready.png' 390
# 2. Toolbar hộp và mũ mở.
$box=[Activator]::CreateInstance($asm.GetType('kcs_sanhop_app.ucBoxLayoutEditor',$true))
(Field $box 'lblBoxStatus').Text='120 hộp · ⚠ nguồn đã đổi, cần rải lại'; (Field $box 'btnLayBoxesAllFloors').Content='Tất cả tầng (7)'

Save-Png $box 'toolbar-boxes.png' 640
$cap=[Activator]::CreateInstance($asm.GetType('kcs_sanhop_app.ucCapRebarEditor',$true))
(Field $cap 'lblOpenCapStatus').Text='4 mũ mở'; (Field $cap 'btnDrawOpenCap').IsEnabled=$true; (Field $cap 'btnDrawOpenCapAllFloors').IsEnabled=$true; (Field $cap 'btnDrawOpenCapAllFloors').Content='Tất cả tầng (7)'

Save-Png $cap 'toolbar-open-cap.png' 640
# 3. Thanh công cụ Mặt bằng kết cấu với nút ▾.
$plan=[Activator]::CreateInstance($asm.GetType('kcs_sanhop_app.ucPlanLayoutEditor',$true))
foreach($n in 'butRecognizeBeams','btnDrawMu','butRecognizeColumns'){ (Field $plan $n).IsEnabled=$true }
$w=New-Object Windows.Window; $w.Width=1500; $w.Height=200; $w.Left=-3000; $w.Top=0; $w.ShowInTaskbar=$false; $w.Content=$plan; $w.Show(); (Field $plan 'pnlColumnCommands').Visibility='Visible'; $w.UpdateLayout(); $cmds=Field $plan 'pnlPlanCommands'; "cmds $($cmds.ActualWidth)x$($cmds.ActualHeight)"; $bmp=New-Object Windows.Media.Imaging.RenderTargetBitmap ([int]$cmds.ActualWidth),([int]$cmds.ActualHeight),96,96,([Windows.Media.PixelFormats]::Pbgra32); $bmp.Render($cmds); $enc=New-Object Windows.Media.Imaging.PngBitmapEncoder; $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp)); $fs=[IO.File]::Create((Join-Path $out 'toolbar-structure.png')); $enc.Save($fs); $fs.Close(); $w.Content=$null; $w.Close()
(Field $plan 'pnlColumnCommands').Visibility='Visible'
$w=New-Object Windows.Window; $w.Width=1500; $w.Height=200; $w.Left=-3000; $w.Top=0; $w.ShowInTaskbar=$false; $w.Content=$plan; $w.Show(); (Field $plan 'pnlColumnCommands').Visibility='Visible'; $w.UpdateLayout(); $cmds=Field $plan 'pnlPlanCommands'; "cmds $($cmds.ActualWidth)x$($cmds.ActualHeight)"; $bmp=New-Object Windows.Media.Imaging.RenderTargetBitmap ([int]$cmds.ActualWidth),([int]$cmds.ActualHeight),96,96,([Windows.Media.PixelFormats]::Pbgra32); $bmp.Render($cmds); $enc=New-Object Windows.Media.Imaging.PngBitmapEncoder; $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp)); $fs=[IO.File]::Create((Join-Path $out 'toolbar-structure.png')); $enc.Save($fs); $fs.Close(); $w.Content=$null; $w.Close(); $cmds.Visibility='Visible'; (Field $plan 'pnlStructuralCommands').Visibility='Visible'; $cmds.Orientation='Vertical'; $cmds.Measure([Windows.Size]::new(1300,500)); foreach($c in $cmds.Children){ "child $($c.Name) vis=$($c.Visibility) h=$($c.DesiredSize.Height) n=$($c.Children.Count)" }; Save-Png $cmds 'toolbar-structure.png' 1300
$menu=(Field $plan 'btnDrawMu').Parent.Children | Where-Object { $_ -is [Windows.Controls.Button] -and $_.Content -eq '▾' } | Select-Object -First 1
"scope buttons: " + (@((Field $plan 'pnlStructuralCommands').Children | Where-Object { $_ -is [Windows.Controls.Button] -and $_.Content -eq '▾' }).Count + @((Field $plan 'pnlColumnCommands').Children | Where-Object { $_ -is [Windows.Controls.Button] -and $_.Content -eq '▾' }).Count)
"menu items: " + (($menu.ContextMenu.Items | ForEach-Object { $_.Header }) -join ' | ')
# 4. Bảng kết quả tất cả tầng.
$rowType=$asm.GetType('kcs_sanhop_app.cSTR_AllFloorResultRow',$true)
$listType=[Collections.Generic.List``1].MakeGenericType($rowType); $rows=[Activator]::CreateInstance($listType)
foreach($r in @(@('Tầng 2',$true,'CT 118 vị trí · CC 30 cụm'),@('Tầng 6',$false,'Giữ kết quả cũ. Hãy vẽ mũ mở và rải hộp trước khi bố trí CT/CC.'),@('Tầng mái',$true,'CT 52 vị trí · CC 9 cụm'))){ $row=[Activator]::CreateInstance($rowType); $row.FloorName=$r[0]; $row.Succeeded=$r[1]; $row.Detail=$r[2]; $rows.Add($row) }
$winType=$asm.GetType('kcs_sanhop_app.vAllFloorsResult',$true)
$fn=[Func[Guid,Threading.Tasks.Task[bool]]]{ param($id) [Threading.Tasks.Task]::FromResult($true) }
$win=$winType.GetConstructors($flags)[0].Invoke(@('Bố trí CT/CC tất cả tầng','2/3 tầng',$rows,$fn))
$content=$win.Content; $win.Content=$null
Save-Png $content 'result-window.png' 540
# 5. Thanh bên với chấm trạng thái (dùng style của App).
$dict=$shear.Resources
$panel=New-Object Windows.Controls.StackPanel; $panel.Width=60; $panel.Background=$dict['KCS_PrimaryColor']; $panel.Resources.MergedDictionaries.Add($dict)
foreach($s in @('done','stale','','done')){ $rb=New-Object Windows.Controls.RadioButton; $rb.Height=40; $rb.Margin='5,2'; $rb.Style=$dict['SanHopSidebarChoice']; $rb.Content=(New-Object Windows.Controls.TextBlock -Property @{Text='▣';FontSize=22;Foreground='White';HorizontalAlignment='Center'}); [Windows.Automation.AutomationProperties]::SetItemStatus($rb,$s); $panel.Children.Add($rb) | Out-Null }
Save-Png $panel 'sidebar-badges.png' 60
