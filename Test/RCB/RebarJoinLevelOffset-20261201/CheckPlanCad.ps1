param([string]$bin = 'D:\dinhdat_2027\Test\RCB\RebarJoinLevelOffset-20261201\bin',
      [string]$project = 'D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26')
# Kiểm thử ngầm dựng ảnh DWG trên luồng STA nền (Prepare_In_Background) so với cách dựng trên luồng gọi.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
foreach ($lib in 'Newtonsoft.Json.dll', 'kcs_common.dll', 'kcs_common_wpf.dll', 'kcs_drawingvisual.dll', 'kcs_rcb_core.dll', 'kcs_rcb_app.exe') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib))
}
$app = [Windows.Application]::new()
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$messages = [Collections.Generic.List[string]]::new()
$p = $null
if (![kcs_rcb_core.clsRCB_ProjectStore]::Try_Load($project, [ref]$p, [ref]$messages)) { throw ($messages -join ' ') }
$cfg = $p.RenderSettings
$cfg.Normalize()
[kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings = $cfg
$draw = $null; $errors = $null
if (![kcs_rcb_app.clsRCB_FloorRenderer]::Try_Render($p.Floors[0], [ref]$draw, [ref]$errors)) { throw ($errors -join ' ') }
$source = [kcs_rcb_core.clsRCB_DrawingXData]::Create_Preview_Drawing($draw)
$flags = [Reflection.BindingFlags]'Static,NonPublic,Public'
$method = [kcs_rcb_app.clsRCB_PlanCad].GetMethod('Prepare_In_Background', $flags)
$watch = [Diagnostics.Stopwatch]::StartNew()
$task = $method.Invoke($null, [object[]]@($source, $false))
$result = $task.Result
$watch.Stop()
if (-not $result.Item1) { "FAIL: " + ($result.Item4 -join ' '); exit 1 }
$image = $result.Item2
if (-not $image.IsFrozen -or $image.PixelWidth -ne 2000) { 'FAIL: anh khong Freeze hoac sai kich thuoc'; exit 1 }
$bitmap = $null; $context = $null
if (![kcs_rcb_app.clsRCB_PlanCad]::Try_Prepare($source, [ref]$bitmap, [ref]$context, $messages, $false)) { throw ($messages -join ' ') }
if ($context -ne $result.Item3) { 'FAIL: ngu canh anh xa khac cach dung tren luong goi'; exit 1 }
$enc = [Windows.Media.Imaging.PngBitmapEncoder]::new()
$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($image))
$file = [IO.File]::Create((Join-Path $PSScriptRoot 'plan-background.png'))
try { $enc.Save($file) } finally { $file.Dispose() }
"PASS: dung anh DWG tren luong STA nen trong $($watch.ElapsedMilliseconds) ms; anh Freeze, ngu canh trung khop."
