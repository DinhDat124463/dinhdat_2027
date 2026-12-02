param([string]$bin = 'D:\dinhdat_2027\Test\RCB\RebarJoinLevelOffset-20261201\bin',
      [string]$ksd = 'D:\dinhdat_2027\Test\RCB\KsdDwgRead-20261201\ksd\KCS Structural Detailing.exe',
      [string]$oldKsd = 'D:\kcs-devteam-2027\detailing-softs\kcs-structural-detailing\KCS Structural Detailing\bin\Release\KCS Structural Detailing.exe')
# Kiểm thử ngầm đọc DWG qua KSD --read-dwg: tìm EXE, đọc tệp, hủy, lỗi đường dẫn, chọn vùng và dựng ảnh.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
foreach ($lib in 'Newtonsoft.Json.dll', 'kcs_common.dll', 'kcs_common_wpf.dll', 'kcs_drawingvisual.dll', 'kcs_rcb_core.dll', 'kcs_rcb_app.exe') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib))
}
$app = [Windows.Application]::new()
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$flags = [Reflection.BindingFlags]'Static,NonPublic,Public'
$reader = [kcs_rcb_app.clsRCB_KsdDwgReader]
$fail = 0
function Pass($m) { "PASS: $m" }
function Fail($m) { "FAIL: $m"; $script:fail++ }
$find = $reader.GetMethod('Try_Find_Ksd', $flags)
$read = $reader.GetMethod('Read_Async', $flags)
$crop = $reader.GetMethod('Crop_Region', $flags)

# 1. Tìm EXE qua biến môi trường; bản cũ 1.0.0.0 bị báo cần cập nhật.
$env:KSD_DWG_READER_EXE = $oldKsd
$msgs = [Collections.Generic.List[string]]::new()
$args1 = [object[]]@($null, $msgs)
$ok = $find.Invoke($null, $args1)
if (-not $ok -and ($msgs -join ' ') -match 'cập nhật') { Pass "ban KSD cu bi tu choi: $($msgs -join ' ')" } else { Fail "ban cu: ok=$ok $($msgs -join ' ')" }
$env:KSD_DWG_READER_EXE = $ksd
$args1 = [object[]]@($null, $msgs)
$ok = $find.Invoke($null, $args1)
$exe = $args1[0]
if ($ok -and $exe -eq (Get-Item $ksd).FullName) { Pass "tim thay KSD 1.0.0.1: $exe" } else { Fail "khong tim thay KSD: $($msgs -join ' ')"; exit 1 }

function Read-Dwg($path, $token) {
    $task = $read.Invoke($null, [object[]]@([string]$exe, [string]$path, $token))
    return $task.GetAwaiter().GetResult()
}
$none = [Threading.CancellationToken]::None

# 2. Đọc tệp mẫu, tên có khoảng trắng và tiếng Việt; tệp nguồn giữ nguyên.
$src = 'D:\dinhdat_2027\Test\RCB\EmbeddedTitleBlock-20261123\checked\Hai-to.dwg'
$copy = Join-Path $PSScriptRoot 'Mặt bằng thử.dwg'
Copy-Item $src $copy -Force
$hashBefore = (Get-FileHash $copy).Hash
$watch = [Diagnostics.Stopwatch]::StartNew()
$result = Read-Dwg $copy $none
$watch.Stop()
$hashAfter = (Get-FileHash $copy).Hash
if ($result.Item1 -eq $null) { Fail ('doc tep loi: ' + ($result.Item2 -join ' ')); exit 1 }
$drawing = $result.Item1
$groups = $drawing | Group-Object { $_.GetType().Name } | ForEach-Object { "$($_.Name)=$($_.Count)" }
Pass "doc '$([IO.Path]::GetFileName($copy))' trong $($watch.ElapsedMilliseconds) ms: $($drawing.Count) doi tuong [$($groups -join ', ')]"
if ($hashBefore -eq $hashAfter) { Pass 'tep nguon khong doi' } else { Fail 'tep nguon bi thay doi' }
if (@(Get-Process | Where-Object { $_.Path -eq $exe }).Count -eq 0) { Pass 'tien trinh KSD da thoat' } else { Fail 'tien trinh KSD con chay' }

# 3. Chọn vùng: khung bao toàn bộ giữ đủ đối tượng có hình; nửa trái chỉ giữ đối tượng nằm trọn.
$all = [Windows.Rect]::Empty
foreach ($item in $drawing) { if ($item -isnot [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingBlock]) { $b = $item.Get_Bounds(); if (-not $b.IsEmpty) { $all.Union($b) } } }
$whole = $crop.Invoke($null, [object[]]@($drawing, [Windows.Rect]::new($all.X - 1, $all.Y - 1, $all.Width + 2, $all.Height + 2)))
$half = $crop.Invoke($null, [object[]]@($drawing, [Windows.Rect]::new($all.X - 1, $all.Y - 1, $all.Width / 2, $all.Height + 2)))
"  khung toan bo: $($whole.Count)/$($drawing.Count) doi tuong; nua trai: $($half.Count)"
if ($whole.Count -gt 0 -and $half.Count -gt 0 -and $half.Count -lt $whole.Count) { Pass 'cat vung giu dung doi tuong nam tron trong khung' } else { Fail 'cat vung sai' }
$outside = @($half | Where-Object { $_ -isnot [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingBlock] -and $_.Get_Bounds().Right -gt ($all.X - 1 + $all.Width / 2) + 0.001 })
if ($outside.Count -eq 0) { Pass 'khong co doi tuong vuot ra ngoai khung' } else { Fail "$($outside.Count) doi tuong vuot khung" }
$prepare = [kcs_rcb_app.clsRCB_PlanCad].GetMethod('Prepare_In_Background', $flags)
$prepared = $prepare.Invoke($null, [object[]]@($half, $false)).Result
if ($prepared.Item1) {
    $enc = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($prepared.Item2))
    $file = [IO.File]::Create((Join-Path $PSScriptRoot 'region-half.png'))
    try { $enc.Save($file) } finally { $file.Dispose() }
    $full = $prepare.Invoke($null, [object[]]@($drawing, $false)).Result
    $enc = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($full.Item2))
    $file = [IO.File]::Create((Join-Path $PSScriptRoot 'full.png'))
    try { $enc.Save($file) } finally { $file.Dispose() }
    Pass 'dung anh vung da chon va toan bo ban ve'
} else { Fail ('dung anh vung loi: ' + ($prepared.Item4 -join ' ')) }

# 4. Hủy giữa chừng: tiến trình KSD bị dừng, trả lỗi đã hủy.
$cts = [Threading.CancellationTokenSource]::new()
$task = $read.Invoke($null, [object[]]@([string]$exe, [string]$copy, $cts.Token))
Start-Sleep -Milliseconds 300
$cts.Cancel()
$cancelled = $task.GetAwaiter().GetResult()
Start-Sleep -Milliseconds 500
if ($cancelled.Item1 -eq $null -and ($cancelled.Item2 -join ' ') -match 'hủy') { Pass 'huy doc tra loi da huy' } else { Fail ('huy: ' + ($cancelled.Item2 -join ' ')) }
if (@(Get-Process | Where-Object { $_.Path -eq $exe }).Count -eq 0) { Pass 'tien trinh KSD bi dung khi huy' } else { Fail 'tien trinh KSD con chay sau huy' }

# 5. Đường dẫn thiếu, sai đuôi, DWG hỏng.
$missing = Read-Dwg (Join-Path $PSScriptRoot 'khong-co.dwg') $none
if ($missing.Item1 -eq $null -and ($missing.Item2 -join ' ') -match 'Không tìm thấy') { Pass "tep thieu: $($missing.Item2 -join ' ')" } else { Fail 'tep thieu' }
$txt = Join-Path $PSScriptRoot 'sai.txt'; Set-Content $txt 'x'
$wrong = Read-Dwg $txt $none
if ($wrong.Item1 -eq $null -and ($wrong.Item2 -join ' ') -match '\.dwg') { Pass "sai duoi: $($wrong.Item2 -join ' ')" } else { Fail 'sai duoi' }
$bad = Join-Path $PSScriptRoot 'hong.dwg'; [IO.File]::WriteAllBytes($bad, [byte[]](1..200))
$broken = Read-Dwg $bad $none
if ($broken.Item1 -eq $null -and $broken.Item2.Count -gt 0) { Pass "DWG hong: $($broken.Item2 -join ' ')" } else { Fail 'DWG hong khong bao loi' }

# 6. JSON sai version bị từ chối.
try { $reader.GetMethod('Decode_V1', $flags).Invoke($null, [object[]]@('{"version":2,"objects":[]}')); Fail 'version 2 van nhan' }
catch { Pass ('version 2 bi tu choi: ' + $_.Exception.InnerException.Message) }
$empty = $reader.GetMethod('Decode_V1', $flags).Invoke($null, [object[]]@('{"objects":[],"version":1}'))
if ($empty.Count -eq 0) { Pass 'mang rong hop le, thu tu truong khac van doc duoc' } else { Fail 'mang rong' }

if ($fail -gt 0) { "KET QUA: $fail loi"; exit 1 } else { 'KET QUA: tat ca dat' }
