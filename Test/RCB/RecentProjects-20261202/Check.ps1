param([string]$bin = 'D:\dinhdat_2027\Test\RCB\RebarJoinLevelOffset-20261201\bin')
# Kiểm thử ngầm (chỉ đọc) Load_Recent_Projects trên tệp lịch sử thật: không còn mục nào trỏ tới tệp không tồn tại.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
foreach ($lib in 'Newtonsoft.Json.dll', 'kcs_common.dll', 'kcs_common_wpf.dll', 'kcs_drawingvisual.dll', 'kcs_rcb_core.dll', 'kcs_rcb_app.exe') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib))
}
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$asm = [Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_rcb_app.exe'))
$flags = [Reflection.BindingFlags]'Static,NonPublic,Public'
$configType = [Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_rcb_core.dll')).GetTypes() | Where-Object { $_.Name -eq 'clsRCB_ConfigPath' } | Select-Object -First 1
$historyFile = $configType.GetMethod('Get_File', $flags).Invoke($null, [object[]]@('RecentProjects.json', $null))
$raw = Get-Content $historyFile -Raw | ConvertFrom-Json
$missing = @($raw | Where-Object { -not (Test-Path -LiteralPath $_.FilePath) })
"Tep lich su: $historyFile; tong $(@($raw).Count) muc, $($missing.Count) muc khong con tep"
$missing | ForEach-Object { "  mat tep: $($_.FilePath)" }
$module = $asm.GetTypes() | Where-Object { $_.Name -eq 'molRCB_RecentProjects' } | Select-Object -First 1
$loaded = $module.GetMethod('Load_Recent_Projects', $flags).Invoke($null, $null)
$bad = @($loaded | Where-Object { -not (Test-Path -LiteralPath $_.FilePath) })
"Danh sach hien thi: $($loaded.Count) du an"
if ($bad.Count -eq 0) { 'PASS: khong con muc nao tro toi tep khong ton tai' } else { "FAIL: $($bad.Count) muc mat tep van hien"; exit 1 }
$existing = @($raw | Where-Object { (Test-Path -LiteralPath $_.FilePath) -and ($_.FilePath -match '\.(rcb26|rcbc4)$') })
if ($loaded.Count -eq $existing.Count) { 'PASS: giu du cac muc con tep' } else { "FAIL: giu $($loaded.Count)/$($existing.Count) muc con tep"; exit 1 }
'KET QUA: tat ca dat'
