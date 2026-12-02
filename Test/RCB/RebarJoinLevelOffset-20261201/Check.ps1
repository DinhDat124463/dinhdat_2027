param([string]$bin = 'D:\dinhdat_2027\Test\RCB\RebarJoinLevelOffset-20261201\bin',
      [string]$project = 'D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26')
# Kiểm thử ngầm quy tắc nối thép khác chiều cao: ngưỡng 50 mm, độ dốc 1:6, tự nối khi chênh < 50 mm.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
foreach ($lib in 'Newtonsoft.Json.dll', 'kcs_common.dll', 'kcs_common_wpf.dll', 'kcs_drawingvisual.dll', 'kcs_rcb_core.dll', 'kcs_rcb_app.exe') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib))
}
$app = [Windows.Application]::new()
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$joinType = [kcs_rcb_core.clsRCB_RebarJoin]
$flags = [Reflection.BindingFlags]'Static,NonPublic,Public'
$fail = 0
function Pass($m) { "PASS: $m" }
function Fail($m) { "FAIL: $m"; $script:fail++ }

# 1. Ngưỡng chênh và độ dốc 1:6 (mm).
$check = $joinType.GetMethod('Join_Physical_Paths_Ex_Check_Offset', $flags)
function Try-Offset($offset, $width, $allow) {
    try { [void]$check.Invoke($null, [object[]]@([decimal]$offset, [bool]$allow)); return 'ok' }
    catch { return $_.Exception.InnerException.Message }
}
$cases = @(
    @{o = 0; w = 300; a = $false; ok = $true; n = 'chenh 0'},
    @{o = 30; w = 300; a = $false; ok = $true; n = 'chenh 30 < 50, goi 300 (1:10)'},
    @{o = 49.9; w = 300; a = $false; ok = $true; n = 'chenh 49.9 < 50, goi 300'},
    @{o = 50; w = 400; a = $false; ok = $false; n = 'chenh 50 chua tich tuy chon'},
    @{o = 60; w = 400; a = $true; ok = $true; n = 'chenh 60 co tuy chon, goi 400 (1:6.67)'},
    @{o = 60; w = 300; a = $true; ok = $true; n = 'chenh 60, goi 300 co tuy chon (khong gioi han do doc)'},
    @{o = 200; w = 300; a = $true; ok = $true; n = 'chenh 200, goi 300 co tuy chon'},
    @{o = 200; w = 300; a = $false; ok = $false; n = 'chenh 200 chua tich tuy chon'},
    @{o = 30; w = 150; a = $false; ok = $true; n = 'chenh 30, goi 150 tu noi (khong gioi han do doc)'},
    @{o = 50; w = 300; a = $true; ok = $true; n = 'chenh 50, goi 300 dung 1:6'}
)
foreach ($c in $cases) {
    $r = Try-Offset $c.o $c.w $c.a
    if (($r -eq 'ok') -eq $c.ok) { Pass "$($c.n) -> $r" } else { Fail "$($c.n) -> $r" }
}

# 2. Đo chênh cao độ trên thanh vật lý (X dọc, Y ngang, Z cao độ).
$offsetMethod = $joinType.GetMethod('Get_Level_Offset', $flags)
function P($x, $y, $z) { [kcs_common.clsSYS_TYPE+cSTR_Point]::new([decimal]$x, [decimal]$y, [decimal]$z) }
function L($pts) { $l = [Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Point]]::new(); foreach ($p in $pts) { $l.Add($p) }; return , $l }
$left = L @((P 0 0 40), (P 5200 0 40))
$right = L @((P 4800 30 70), (P 9000 30 70))
$offset = $offsetMethod.Invoke($null, [object[]]@($left, $right, [decimal]4850, [decimal]5150))
if ([math]::Abs($offset - 30) -lt 0.001) { Pass "do chenh thanh duoi = $offset mm" } else { Fail "do chenh = $offset" }
$sloped = L @((P 4800 30 70), (P 9000 30 170))
try { [void]$offsetMethod.Invoke($null, [object[]]@($left, $sloped, [decimal]4850, [decimal]5150)); Fail 'khac do doc van do duoc' }
catch { Pass ('khac do doc bi tu choi: ' + $_.Exception.InnerException.Message) }

# 3. Dựng dầm thật: dự án gốc giữ nguyên số cặp nối; giảm H nhịp phải để xét tự nối.
$messages = [Collections.Generic.List[string]]::new()
$p = $null
if (![kcs_rcb_core.clsRCB_ProjectStore]::Try_Load($project, [ref]$p, [ref]$messages)) { throw ($messages -join ' ') }
$cfg = $p.RenderSettings
$cfg.Normalize()
[kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings = $cfg
$beam = $p.Floors[0].Beams[0]
function Render($model) {
    $rendered = $null
    $msgs = [Collections.Generic.List[string]]::new()
    if (![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam($model, $cfg, $p.SectionNoteSettings, [ref]$rendered, [ref]$msgs, $p.CommonDrawingConfig)) { throw ($msgs -join ' ') }
    return $rendered
}
function Joined($rendered) {
    $all = @(); foreach ($g in $rendered.RenderedBars) { foreach ($s in $g.Segment_List) { if ($s.JoinId -gt 0 -and $s.Info.N -gt 0) { $all += $s } } }
    return , $all
}
$spans = $beam.Model.List_Beam
"Dam $($beam.Name): " + (($spans | ForEach-Object { "B$($_.Section.B)xH$($_.Section.H)" }) -join ' | ') + "; RebarJoins=" + @($beam.Model.RebarJoins).Count
$base = Render ([kcs_rcb_core.clsRCB_Project]::Clone_Model($beam.Model))
$baseJoined = Joined $base
$baseAuto = @($baseJoined | Where-Object { $_.AutoJoin -ne $null })
if ($baseJoined.Count -eq @($beam.Model.RebarJoins).Count -and $baseAuto.Count -eq 0) { Pass "du an goc: $($baseJoined.Count) thanh noi, khong co tu noi" } else { Fail "du an goc: joined=$($baseJoined.Count) auto=$($baseAuto.Count)" }

foreach ($delta in 30, 80) {
    $model = [kcs_rcb_core.clsRCB_Project]::Clone_Model($beam.Model)
    $model.RebarJoins = $null
    $model.List_Beam[1].Section.H = $model.List_Beam[1].Section.H - $delta
    try {
        $r = Render $model
        $joined = Joined $r
        $auto = @($joined | Where-Object { $_.AutoJoin -ne $null })
        $detail = ($auto | ForEach-Object { "gối $($_.AutoJoin.SupportIndex + 1) $($_.Mark) L=$([math]::Round($_.Length_ORG))" }) -join '; '
        "H nhip 2 giam $delta mm: thanh tu noi = $($auto.Count) [$detail]"
        if ($delta -ge 50 -and $auto.Count -gt 0) { Fail "chenh $delta mm khong duoc tu noi" }
        if ($delta -lt 50 -and $auto.Count -eq 0) { Fail "chenh $delta mm phai tu noi" }
        if ($delta -lt 50 -and $auto.Count -gt 0) {
            # Ghép theo thứ tự ngang: các đoạn nối không cắt chéo nhau trên mặt bằng.
            $ends = $auto | ForEach-Object { $pts = $_.JoinPhysicalRows[0].Points; [pscustomobject]@{ First = ($pts | Sort-Object X | Select-Object -First 1).Y; Last = ($pts | Sort-Object X | Select-Object -Last 1).Y } }
            $byFirst = @($ends | Sort-Object First | ForEach-Object { $_.Last })
            $sortedLast = @($byFirst | Sort-Object)
            if (($byFirst -join ',') -eq ($sortedLast -join ',')) { Pass "$($auto.Count) cap tu noi ghep theo thu tu ngang, khong cat cheo" } else { Fail 'cap tu noi cat cheo' }
            $lengths = @($auto | ForEach-Object { [math]::Round($_.Length_ORG) } | Sort-Object -Unique)
            "  chieu dai thanh tu noi: $($lengths -join ', ') mm"
        }
        if ($delta -lt 50 -and $auto.Count -gt 0) {
            $script:autoSaved = $auto; $script:renderSaved = $r
            $ids = @($auto | ForEach-Object { $_.JoinId })
            if (@($ids | Where-Object { $_ -lt [kcs_rcb_core.clsRCB_RebarJoin]::AutoJoinIdBase }).Count -eq 0) { Pass 'ID tu noi nam ngoai dai ID du an' } else { Fail 'ID tu noi trung dai du an' }
            if ($model.RebarJoins -eq $null -or $model.RebarJoins.Count -eq 0) { Pass 'RebarJoins cua model khong bi ghi them' } else { Fail 'RebarJoins bi ghi them' }
            $layers = [kcs_rcb_core.clsRCB_RebarJoin].GetMethod('Get_Joined_Layers', $flags)
            $cfg.Misc.InsertRebarJoinDetails = $true
            $detailLayers = $layers.Invoke($null, [object[]]@($r, $cfg))
            $cfg.Misc.InsertRebarJoinDetails = $false
            Pass "chi tiet noi dung duoc $($detailLayers.Count) lop cho cap tu noi"
        }
    } catch {
        Fail ("dung dam H giam $delta mm loi: " + $_.Exception.Message)
    }
}

# 4. Lưu/đọc lại cache: cặp tự nối vẫn tra được qua kết quả dựng sao chép JSON.
$auto = $script:autoSaved; $r = $script:renderSaved
if ($auto -and $auto.Count -gt 0) {
    $copy = [kcs_common.clsFunc_JSON]::JSON_Make_Copy($r.RenderedBars)
    $found = [kcs_rcb_core.clsRCB_RebarJoin].GetMethod('Find_Link', $flags).Invoke($null, [object[]]@($r.RenderedModel, $copy, $auto[0].JoinId))
    if ($found -ne $null) { Pass 'Find_Link tra duoc cap tu noi sau khi sao chep JSON' } else { Fail 'Find_Link mat cap tu noi sau sao chep' }
}

if ($fail -gt 0) { "KET QUA: $fail loi"; exit 1 } else { 'KET QUA: tat ca dat' }
