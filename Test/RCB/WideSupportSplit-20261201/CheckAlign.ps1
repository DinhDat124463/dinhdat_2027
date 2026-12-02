param([string]$bin = 'D:\dinhdat_2027\Test\RCB\WideSupportSplit-20261201\bin')
# Kiểm thử ngầm nút căn theo trục định vị: Left Dx=0, Center Dx=B/2, Right Dx=B; B<=0 báo lỗi.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
foreach ($lib in 'Newtonsoft.Json.dll', 'kcs_common.dll', 'kcs_common_wpf.dll', 'kcs_drawingvisual.dll', 'kcs_rcb_core.dll') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib))
}
$fail = 0
$method = [kcs_rcb_core.clsRCB_EditService].GetMethod('Try_Get_Beam_Alignment_Dx', [Reflection.BindingFlags]'Static,NonPublic,Public')
function Run($b, $align) {
    $msgs = [Collections.Generic.List[string]]::new()
    $args = [object[]]@([decimal]$b, [Windows.HorizontalAlignment]$align, [decimal]0, $msgs)
    $ok = $method.Invoke($null, $args)
    return @{ ok = $ok; dx = $args[2]; msg = ($msgs -join ' ') }
}
$cases = @(
    @{b = 300; a = 'Left'; ok = $true; dx = 0}, @{b = 300; a = 'Center'; ok = $true; dx = 150}, @{b = 300; a = 'Right'; ok = $true; dx = 300},
    @{b = 500; a = 'Left'; ok = $true; dx = 0}, @{b = 500; a = 'Center'; ok = $true; dx = 250}, @{b = 500; a = 'Right'; ok = $true; dx = 500},
    @{b = 0; a = 'Left'; ok = $false; dx = 0}, @{b = -100; a = 'Right'; ok = $false; dx = 0}, @{b = 300; a = 'Stretch'; ok = $false; dx = 0}
)
foreach ($c in $cases) {
    $r = Run $c.b $c.a
    if ($r.ok -eq $c.ok -and $r.dx -eq $c.dx) { "PASS: B$($c.b) $($c.a) -> ok=$($r.ok) Dx=$($r.dx) $($r.msg)" } else { "FAIL: B$($c.b) $($c.a) -> ok=$($r.ok) Dx=$($r.dx), ky vong $($c.ok)/$($c.dx)"; $fail++ }
}
if ($fail -gt 0) { "KET QUA: $fail loi"; exit 1 } else { 'KET QUA: tat ca dat' }
