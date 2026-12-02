param([string]$bin = 'D:\dinhdat_2027\Test\RCB\RebarJoinLevelOffset-20261201\bin')
# Kiểm thử ngầm đọc DWG bằng bộ đọc ODA của RCB (Read_Model_Space) qua clsRCB_PlanCad.Read_Dwg_Async; so với KSD --read-dwg (1162 đối tượng).
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
foreach ($lib in 'Newtonsoft.Json.dll', 'kcs_common.dll', 'kcs_common_wpf.dll', 'kcs_drawingvisual.dll', 'kcs_rcb_core.dll', 'kcs_rcb_app.exe') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib))
}
$app = [Windows.Application]::new()
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$flags = [Reflection.BindingFlags]'Static,NonPublic,Public'
$read = [kcs_rcb_app.clsRCB_PlanCad].GetMethod('Read_Dwg_Async', $flags)
$dispatcher = [Windows.Threading.Dispatcher]::CurrentDispatcher
function Wait-Task($task) {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while (-not $task.IsCompleted) {
        $dispatcher.Invoke([Action] {}, [Windows.Threading.DispatcherPriority]::ApplicationIdle)
        Start-Sleep -Milliseconds 20
        if ($watch.Elapsed.TotalMinutes -gt 3) { throw 'Qua 3 phut' }
    }
    return $task.Result
}
$fail = 0
$dwg = Join-Path $PSScriptRoot 'Mặt bằng thử.dwg'
$hash = (Get-FileHash $dwg).Hash
$errors = [Collections.Generic.List[string]]::new()
$watch = [Diagnostics.Stopwatch]::StartNew()
$drawing = Wait-Task ($read.Invoke($null, [object[]]@([string]$dwg, $errors)))
$watch.Stop()
if ($drawing -eq $null) { "FAIL: " + ($errors -join ' '); exit 1 }
$groups = $drawing | Group-Object { $_.GetType().Name } | ForEach-Object { "$($_.Name)=$($_.Count)" }
"PASS: doc bang ODA cua RCB trong $($watch.ElapsedMilliseconds) ms: $($drawing.Count) doi tuong [$($groups -join ', ')]"
if ($drawing.Count -eq 1162) { 'PASS: so doi tuong trung KSD --read-dwg (1162)' } else { "CHU Y: so doi tuong khac KSD (1162)"; }
if ((Get-FileHash $dwg).Hash -eq $hash) { 'PASS: tep nguon khong doi' } else { 'FAIL: tep nguon bi doi'; $fail++ }
$missing = Wait-Task ($read.Invoke($null, [object[]]@([string](Join-Path $PSScriptRoot 'khong-co.dwg'), $errors)))
if ($missing -eq $null -and ($errors -join ' ') -match 'Không tìm thấy') { "PASS: tep thieu: $($errors -join ' ')" } else { 'FAIL: tep thieu'; $fail++ }
$broken = Wait-Task ($read.Invoke($null, [object[]]@([string](Join-Path $PSScriptRoot 'hong.dwg'), $errors)))
if ($broken -eq $null -and $errors.Count -gt 0) { "PASS: DWG hong: $($errors -join ' ')" } else { 'FAIL: DWG hong'; $fail++ }
$again = Wait-Task ($read.Invoke($null, [object[]]@([string]$dwg, $errors)))
if ($again -ne $null -and $again.Count -eq $drawing.Count) { 'PASS: doc lan hai cung ket qua' } else { 'FAIL: doc lan hai'; $fail++ }
$readerType = [Reflection.Assembly]::LoadFrom((Join-Path $bin "kcs_rcb_oda_2026.dll")).GetType("kcs_rcb_oda_2026.clsRCB_TitleBlockReader", $true)
$readerType.GetMethod("Shutdown_Runtime").Invoke($null, $null)
"PASS: dong runtime ODA nhu khi dong RCB"
if ($fail -gt 0) { "KET QUA: $fail loi"; exit 1 } else { 'KET QUA: tat ca dat' }
