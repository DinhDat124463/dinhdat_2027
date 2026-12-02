param([string]$bin = 'D:\dinhdat_2027\Test\RCB\WideSupportSplit-20261201\bin',
      [string]$project = 'D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26')
# Kiểm thử ngầm quy tắc tách thép tại gối rộng: B gối > 2 x hệ số neo x Ø với Cột/Cột mái/Vách.
# Kỳ vọng tính độc lập từ thuộc tính hệ số trong thiết lập, không gọi Is_Wide_Support của sản phẩm.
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
$cfg = $p.RenderSettings
$cfg.Normalize()
[kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings = $cfg
$beam = $p.Floors[0].Beams[0]
$anchor = $cfg.Anchor
$supportEnum = [kcs_common.clsSYS_TYPE+ENUM_BeamSupportType]

function Render($model) {
    $rendered = $null
    $msgs = [Collections.Generic.List[string]]::new()
    if (![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam($model, $cfg, $p.SectionNoteSettings, [ref]$rendered, [ref]$msgs, $p.CommonDrawingConfig)) { throw ($msgs -join ' ') }
    return $rendered
}
function Expected-Factor($type, $isTop) {
    switch ($type.ToString()) {
        'WALL' { if ($isTop) { return $anchor.WallTopFactor } else { return $anchor.WallBottomFactor } }
        'COLUMN' { if ($isTop) { return $anchor.ColumnTopFactor } else { return $anchor.ColumnBottomFactor } }
        'COLUMN_TOP' { if ($isTop) { return $anchor.ColumnTopFactor } else { return $anchor.ColumnBottomFactor } }
        default { return 0 }
    }
}
function Cut-At($rendered, $barId, $supportIndex) {
    $g = $rendered.RenderedBars | Where-Object { $_.bar_id -eq $barId }
    foreach ($s in $g.Segment_List) {
        if ($s.Info -ne $null -and $s.Info.N -eq 0) { continue }
        if ($s.EndCutSupportIndex -eq $supportIndex -or $s.StartCutSupportIndex -eq $supportIndex) { return $true }
    }
    return $false
}
function New-Model([string]$type, [decimal]$width, [bool]$sameSection = $true, $decision = $true) {
    $model = [kcs_rcb_core.clsRCB_Project]::Clone_Model($beam.Model)
    $model.RebarJoins = $null
    if ($sameSection) {
        $model.List_Beam[1].Section.B = $model.List_Beam[0].Section.B
        $model.List_Beam[1].Section.Dx = $model.List_Beam[0].Section.Dx
    }
    $model.List_Support[1].type = [Enum]::Parse($supportEnum, $type)
    $model.List_Support[1].section.B = $width
    $model.List_Support[1].section.Dx = $width / 2
    $model.List_Support[1].SplitWideSupport = $decision
    return $model
}

# 0. Quyết định của người dùng: chưa hỏi/không đồng ý thì không tách; dịch vụ tìm gối chưa hỏi; JSON giữ quyết định.
$editType = [kcs_rcb_core.clsRCB_EditService]
$flagsAll = [Reflection.BindingFlags]'Static,NonPublic,Public'
$getUndecided = $editType.GetMethod('Get_Undecided_Wide_Supports', $flagsAll)
$setDecision = $editType.GetMethod('Set_Wide_Support_Decision', $flagsAll)
foreach ($c in @(@{d = $null; n = 'chua hoi'}, @{d = $false; n = 'khong dong y'})) {
    $model = New-Model 'WALL' 3200 $true $c.d
    $r = Render $model
    $cut = (Cut-At $r 1 1) -or (Cut-At $r 2 1)
    if (-not $cut) { Pass "vach 3200 $($c.n): khong tach" } else { Fail "vach 3200 $($c.n): van tach" }
}
$model = New-Model 'WALL' 3200 $true $null
$list = $getUndecided.Invoke($null, [object[]]@($model, $cfg))
if (@($list).Count -eq 1 -and $list[0] -eq 1) { Pass 'goi rong chua hoi duoc tim thay: goi 2' } else { Fail "goi chua hoi: $(@($list) -join ',')" }
$narrow = New-Model 'WALL' 300 $true $null
if (@($getUndecided.Invoke($null, [object[]]@($narrow, $cfg))).Count -eq 0) { Pass 'goi hep khong can hoi' } else { Fail 'goi hep bi hoi' }
$beamSupport = New-Model 'BEAM' 3200 $true $null
if (@($getUndecided.Invoke($null, [object[]]@($beamSupport, $cfg))).Count -eq 0) { Pass 'dam do rong khong can hoi' } else { Fail 'dam do bi hoi' }
$indexes = [Collections.Generic.List[int]]::new(); $indexes.Add(1)
[void]$setDecision.Invoke($null, [object[]]@($model, $indexes, $true))
if (@($getUndecided.Invoke($null, [object[]]@($model, $cfg))).Count -eq 0 -and $model.List_Support[1].SplitWideSupport -eq $true) { Pass 'ghi quyet dinh True, khong hoi lai' } else { Fail 'ghi quyet dinh loi' }
$copy = [kcs_rcb_core.clsRCB_Project]::Clone_Model($model)
if ($copy.List_Support[1].SplitWideSupport -eq $true -and $copy.List_Support[0].SplitWideSupport -eq $null) { Pass 'sao chep JSON giu quyet dinh, goi khac van Nothing' } else { Fail 'sao chep mat quyet dinh' }
$json = [kcs_common.clsFunc_JSON]::JSON_Convert_Class_to_JSON($beam.Model)
if ($json -notmatch 'SplitWideSupport') { Pass 'du an cu khong ghi truong moi khi chua hoi' } else { Fail 'JSON du an cu co truong moi' }

# 1. Ma trận loại gối x bề rộng: cắt đúng khi B > 2 x hệ số x Ø, bằng ngưỡng thì không cắt.
$cases = @(
    @{t = 'COLUMN'; b = 300}, @{t = 'COLUMN'; b = 640}, @{t = 'COLUMN'; b = 641}, @{t = 'COLUMN'; b = 1320}, @{t = 'COLUMN'; b = 1321},
    @{t = 'WALL'; b = 960}, @{t = 'WALL'; b = 1000}, @{t = 'WALL'; b = 1320}, @{t = 'WALL'; b = 3200},
    @{t = 'COLUMN_TOP'; b = 3200}, @{t = 'BEAM'; b = 3200}, @{t = 'CONCRETE_SUPPORT'; b = 3200}
)
foreach ($c in $cases) {
    try {
        $model = New-Model $c.t $c.b
        $r = Render $model
        foreach ($bar in $model.Design) {
            $isTop = $bar.Layer_ID.ToString() -eq 'TOP'
            $factor = Expected-Factor $c.t $isTop
            $expected = $factor -gt 0 -and $c.b -gt 2 * $factor * $bar.Info.Fi
            $actual = Cut-At $r $bar.id 1
            $label = "$($c.t) B$($c.b) thanh $($bar.id) $($bar.Layer_ID) Ø$($bar.Info.Fi) nguong $(2 * $factor * $bar.Info.Fi)"
            if ($expected -eq $actual) { Pass "$label -> cat=$actual" } else { Fail "$label -> cat=$actual, ky vong $expected" }
            if ($actual) {
                # Neo đầu cắt: đầu mảnh trái vào trong gối đúng hệ số x Ø từ mép trái, đầu mảnh phải tương tự từ mép phải.
                $region = $r.SupportRegions[1]
                $left = ($region | Measure-Object -Property X -Minimum).Minimum
                $right = ($region | Measure-Object -Property X -Maximum).Maximum
                $g = $r.RenderedBars | Where-Object { $_.bar_id -eq $bar.id }
                $need = $factor * $bar.Info.Fi
                foreach ($s in $g.Segment_List) {
                    $pts = $s.Point_List
                    if ($s.EndCutSupportIndex -eq 1) {
                        $len = ($pts | Measure-Object -Property X -Maximum).Maximum - $left
                        if ($len + 0.001 -ge $need -and $len -le $c.b) { Pass "  neo trai $([math]::Round($len,1)) >= $need, nam trong goi" } else { Fail "  neo trai $len, can $need" }
                    }
                    if ($s.StartCutSupportIndex -eq 1) {
                        $len = $right - ($pts | Measure-Object -Property X -Minimum).Minimum
                        if ($len + 0.001 -ge $need -and $len -le $c.b) { Pass "  neo phai $([math]::Round($len,1)) >= $need, nam trong goi" } else { Fail "  neo phai $len, can $need" }
                    }
                }
            }
        }
    } catch {
        Fail ("dung $($c.t) B$($c.b) loi: " + $_.Exception.Message)
    }
}

# 2. Mốc chọn "gối rộng" trên làn thép.
foreach ($c in @(@{t = 'WALL'; b = 3200; want = $true}, @{t = 'WALL'; b = 300; want = $false}, @{t = 'BEAM'; b = 3200; want = $false})) {
    $model = New-Model $c.t $c.b
    $lanes = [kcs_rcb_core.clsRCB_BarSelection]::CreateLanes($model, 100)
    $text = (($lanes | ForEach-Object { $_.Points } | ForEach-Object { $_.Label, $_.ToolTip, $_.Description } ) -join '|')
    $has = $text -match 'gối rộng'
    if ($has -eq $c.want) { Pass "moc 'goi rong' $($c.t) B$($c.b): $has" } else { Fail "moc 'goi rong' $($c.t) B$($c.b): $has, ky vong $($c.want)" }
}

# 3. Không tự nối tại gối rộng: nhịp phải B500 và thấp hơn 30 mm. Gối hẹp vẫn tự nối như trước.
function Auto-Count($rendered) {
    $n = 0; foreach ($g in $rendered.RenderedBars) { foreach ($s in $g.Segment_List) { if ($s.AutoJoin -ne $null -and $s.Info.N -gt 0) { $n++ } } }
    return $n
}
foreach ($c in @(@{b = 300; wide = $false}, @{b = 3200; wide = $true})) {
    $model = New-Model 'WALL' $c.b $false
    $model.List_Beam[1].Section.H = $model.List_Beam[1].Section.H - 30
    try {
        $r = Render $model
        $auto = Auto-Count $r
        if ($c.wide -and $auto -eq 0) { Pass "vach B$($c.b) chenh 30 mm: khong tu noi" }
        elseif (-not $c.wide -and $auto -gt 0) { Pass "vach B$($c.b) chenh 30 mm: van tu noi $auto thanh" }
        else { Fail "vach B$($c.b) chenh 30 mm: tu noi $auto" }
    } catch { Fail ("dung vach B$($c.b) chenh 30 loi: " + $_.Exception.Message) }
}

# 4. Nối tay đã lưu tại gối rộng: dự án gốc B300/B500 có 3 cặp nối ở gối 2.
foreach ($c in @(@{t = 'COLUMN'; b = 300}, @{t = 'COLUMN'; b = 1400}, @{t = 'WALL'; b = 300}, @{t = 'WALL'; b = 1000}, @{t = 'WALL'; b = 3200})) {
    $model = New-Model $c.t $c.b $false
    $model.RebarJoins = [kcs_rcb_core.clsRCB_Project]::Clone_Model($beam.Model).RebarJoins
    try {
        $r = Render $model
        $joined = 0; foreach ($g in $r.RenderedBars) { foreach ($s in $g.Segment_List) { if ($s.JoinId -gt 0 -and $s.AutoJoin -eq $null -and $s.Info.N -gt 0) { $joined++ } } }
        if ($joined -eq @($model.RebarJoins).Count) { Pass "noi tay $($c.t) B$($c.b): giu $joined cap" } else { Fail "noi tay $($c.t) B$($c.b): $joined / $(@($model.RebarJoins).Count)" }
    } catch { "INFO: noi tay $($c.t) B$($c.b) bi tu choi: " + $_.Exception.Message }
}

# 5. Dữ liệu nguồn không đổi sau khi dựng.
$before = [kcs_common.clsFunc_JSON]::JSON_Convert_Class_to_JSON($beam.Model)
[void](Render ([kcs_rcb_core.clsRCB_Project]::Clone_Model($beam.Model)))
if ($before -eq [kcs_common.clsFunc_JSON]::JSON_Convert_Class_to_JSON($beam.Model)) { Pass 'model nguon khong doi' } else { Fail 'model nguon bi sua' }
if ($fail -gt 0) { "KET QUA: $fail loi"; exit 1 } else { 'KET QUA: tat ca dat' }
