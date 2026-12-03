param([string]$bin = 'D:\dinhdat_2027\Test\RCB\RebarJoinLevelOffset-20261201\bin')
# Kiểm thử ngầm: khung Progress chia dầm giữ nguyên chiều cao với nội dung 1, 3, 5 dòng và dòng dài.
# Áp cùng thiết lập nhãn như MainWindow.Run_Project_Progress_Async; cửa sổ đặt ngoài màn hình, không kích hoạt.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
foreach ($lib in 'Newtonsoft.Json.dll', 'kcs_common.dll', 'kcs_common_wpf.dll') { [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib)) }
$app = [Windows.Application]::new()
$progress = [kcs_common_wpf.clsProgressBar]::new('RCB – Đang chia dầm')
$flags = [Reflection.BindingFlags]'Instance,NonPublic,Public'
$field = $progress.GetType().GetFields($flags) | Where-Object { $_.FieldType.Name -eq 'vProgressBar' } | Select-Object -First 1
$form = $field.GetValue($progress)
$form.ShowActivated = $false
$form.WindowStartupLocation = 'Manual'
$form.Left = -20000; $form.Top = -20000
$form.Width = 600
$label = $form.FindName('lblProgress')
$label.TextWrapping = 'NoWrap'; $label.TextTrimming = 'CharacterEllipsis'; $label.HorizontalAlignment = 'Stretch'; $label.VerticalAlignment = 'Top'
$label.Height = 5 * $label.FontSize * $label.FontFamily.LineSpacing
$form.Show()
$long = 'Tầng 1/2 · Tầng 2 — D1 (trục A) — Chia tại trục định vị: Đang tối ưu vị trí cắt… rất dài để kiểm tra cắt dấu ba chấm ở cuối dòng'
$texts = @(
    'Đang chuẩn bị dữ liệu dầm...',
    "D2 (trục B, C) — Chia tại trục định vị: Đang tối ưu vị trí cắt…`nD3 (trục 2, 4) — Đang tối ưu…`nĐã hoàn tất 1/6 dầm",
    "$long`nD2 (trục B, C) — Chia tại trục định vị`nD3 (trục 2, 4)`nD4 (trục 3)`nĐã hoàn tất 0/6 dầm")
$heights = @()
foreach ($t in $texts) {
    $label.Text = $t
    $form.UpdateLayout()
    $form.Dispatcher.Invoke([Action] {}, 'Background')
    $heights += [math]::Round($form.ActualHeight, 2)
}
$form.Close()
"Chieu cao cua so: $($heights -join ', ')"
if (@($heights | Sort-Object -Unique).Count -eq 1) { 'PASS: chieu cao khong doi voi 1, 3, 5 dong' } else { 'FAIL: chieu cao thay doi'; exit 1 }
