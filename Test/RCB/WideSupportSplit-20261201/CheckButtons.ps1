param([string]$bin = 'D:\dinhdat_2027\Test\RCB\WideSupportSplit-20261201\bin',
      [string]$project = 'D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26',
      [string]$png = 'D:\dinhdat_2027\Test\RCB\WideSupportSplit-20261201\join-buttons.png')
# Dựng ngầm khung Nối thép (không mở cửa sổ): kiểm tra bật/tắt hai nút theo tập chọn và chụp bố cục ra PNG.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
foreach ($lib in 'Newtonsoft.Json.dll', 'kcs_common.dll', 'kcs_common_wpf.dll', 'kcs_drawingvisual.dll', 'kcs_rcb_core.dll', 'kcs_rcb_app.exe') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib))
}
$app = [Windows.Application]::new()
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$fail = 0
function Pass($m) { "PASS: $m" }
function Fail($m) { "FAIL: $m"; $script:fail++ }
$messages = [Collections.Generic.List[string]]::new()
$p = $null
if (![kcs_rcb_core.clsRCB_ProjectStore]::Try_Load($project, [ref]$p, [ref]$messages)) { throw ($messages -join ' ') }
$cfg = $p.RenderSettings; $cfg.Normalize()
[kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings = $cfg
$model = [kcs_rcb_core.clsRCB_Project]::Clone_Model($p.Floors[0].Beams[0].Model)
$rendered = $null
if (![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam($model, $cfg, $p.SectionNoteSettings, [ref]$rendered, [ref]$messages, $p.CommonDrawingConfig)) { throw ($messages -join ' ') }
$lane = [kcs_rcb_core.clsSYS_VAR+cSTR_RCB_SelectionLane]::new()
$lane.Layer = 'BOTTOM'
$lane.Location = 'I_BAR'
$preview = $null
$errs = [Collections.Generic.List[string]]::new()
if (![kcs_rcb_core.clsRCB_RebarJoin]::Try_Create_Preview($rendered.RenderedModel, $rendered.RenderedBars, $rendered.BeamRegions, $rendered.SupportRegions, $lane, 1, [ref]$preview, $errs)) { throw ($errs -join ' ') }
"Thanh trong preview: " + (($preview.Bars | ForEach-Object { "$($_.Mark)/Join$($_.JoinId)/Left$($_.IsLeft)" }) -join ', ')

$control = [kcs_rcb_core.ucRCB_RebarJoinPreview]::new()
$control.Width = 500; $control.Height = 300
$control.Show_Preview($preview)
$type = $control.GetType()
$flags = [Reflection.BindingFlags]'Instance,NonPublic,Public'
$selected = $type.GetField('_selected', $flags).GetValue($control)
$refresh = $type.GetMethod('Refresh_Preview', $flags)
$btnJoin = $control.FindName('btnJoin')
$btnUnjoin = $control.FindName('btnUnjoin')
function Check-State($name, $indexes, $wantJoin, $wantUnjoin) {
    $selected.Clear(); foreach ($i in $indexes) { $selected.Add($i) }
    [void]$refresh.Invoke($control, $null)
    if ($btnJoin.IsEnabled -eq $wantJoin -and $btnUnjoin.IsEnabled -eq $wantUnjoin) { Pass "$name : Noi=$($btnJoin.IsEnabled) BoNoi=$($btnUnjoin.IsEnabled)" }
    else { Fail "$name : Noi=$($btnJoin.IsEnabled) BoNoi=$($btnUnjoin.IsEnabled), ky vong $wantJoin/$wantUnjoin" }
}
$joined = @(); $free = @()
for ($i = 0; $i -lt $preview.Bars.Count; $i++) { if ($preview.Bars[$i].JoinId -gt 0) { $joined += $i } else { $free += $i } }
Check-State 'khong chon' @() $false $false
if ($free.Count -ge 1) { Check-State 'chon 1 thanh chua noi' @($free[0]) $false $false }
if ($free.Count -ge 2) { Check-State 'chon 2 thanh chua noi' @($free[0], $free[1]) $true $false }
if ($joined.Count -ge 1) { Check-State 'chon 1 thanh da noi' @($joined[0]) $false $true }
if ($joined.Count -ge 1 -and $free.Count -ge 1) { Check-State 'chon 1 da noi + 1 chua noi' @($joined[0], $free[0]) $true $true }
if ($free.Count -ge 3) { Check-State 'chon 3 thanh' @($free[0], $free[1], $free[2]) $false $false }

# Bấm nút: nút Nối với cặp đang chọn phát sự kiện JoinRequested; nút Bỏ nối phát UnjoinRequested.
$events = [Collections.Generic.List[string]]::new()
$control.add_JoinRequested({ param($pv, $a, $b) $events.Add("join $($a.Mark)-$($b.Mark)") })
$control.add_UnjoinRequested({ param($pv, $ids) $events.Add("unjoin " + ($ids -join ',')) })
$click = [Windows.RoutedEventArgs]::new([Windows.Controls.Primitives.ButtonBase]::ClickEvent)
if ($free.Count -ge 2) { $selected.Clear(); $selected.Add($free[0]); $selected.Add($free[1]); [void]$refresh.Invoke($control, $null); $btnJoin.RaiseEvent($click) }
if ($joined.Count -ge 1) { $selected.Clear(); $selected.Add($joined[0]); [void]$refresh.Invoke($control, $null); $btnUnjoin.RaiseEvent($click) }
"Su kien: " + ($events -join ' | ')
if (($free.Count -lt 2 -or ($events | Where-Object { $_ -like 'join*' })) -and ($joined.Count -lt 1 -or ($events | Where-Object { $_ -like 'unjoin*' }))) { Pass 'bam nut phat dung su kien' } else { Fail 'bam nut khong phat su kien' }

# Chụp bố cục, không hiện cửa sổ.
$selected.Clear(); $selected.Add($joined[0]); $selected.Add($free[0]); [void]$refresh.Invoke($control, $null)
$control.Measure([Windows.Size]::new(500, 300)); $control.Arrange([Windows.Rect]::new(0, 0, 500, 300)); $control.UpdateLayout()
$bmp = [Windows.Media.Imaging.RenderTargetBitmap]::new(500, 300, 96, 96, [Windows.Media.PixelFormats]::Pbgra32)
$bmp.Render($control)
$enc = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
$fs = [IO.File]::Create($png); $enc.Save($fs); $fs.Close()
"Anh: $png; nut Noi rong $([math]::Round($btnJoin.ActualWidth)) cao $([math]::Round($btnJoin.ActualHeight))"
if ($fail -gt 0) { "KET QUA: $fail loi"; exit 1 } else { 'KET QUA: tat ca dat' }
