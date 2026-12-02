param([string]$bin = 'D:\dinhdat_2027\Test\RCB\RebarJoinLevelOffset-20261201\bin',
      [string]$project = 'D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26')
# Kiểm tra vị trí ngang thép 3D khi hai nhịp lệch trục Dx: thanh phải nằm trong bề rộng bê tông của từng nhịp nó đi qua.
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
$beam = $p.Floors[0].Beams[0]
$cover = [kcs_rcb_core.clsSYS_VAR]::A_BV

function Check-Case($name, $b1, $dx1, $b2, $dx2) {
    $model = [kcs_rcb_core.clsRCB_Project]::Clone_Model($beam.Model)
    $model.RebarJoins = $null
    $model.List_Beam[0].Section.B = $b1; $model.List_Beam[0].Section.Dx = $dx1
    $model.List_Beam[1].Section.B = $b2; $model.List_Beam[1].Section.Dx = $dx2
    "== $name : nhip1 B$b1 Dx$dx1 (mep $(-$dx1)..$($b1-$dx1)) | nhip2 B$b2 Dx$dx2 (mep $(-$dx2)..$($b2-$dx2))"
    $rendered = $null
    $msgs = [Collections.Generic.List[string]]::new()
    if (![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam($model, $cfg, $p.SectionNoteSettings, [ref]$rendered, [ref]$msgs, $p.CommonDrawingConfig)) { "  LOI DUNG: " + ($msgs -join ' '); return }
    $physical = $null
    if (![kcs_rcb_core.clsRCB_Rebar3D]::Try_Build($rendered.RenderedModel, $rendered.RenderedBars, $rendered.BeamRegions, [ref]$physical, $msgs)) { "  LOI 3D: " + ($msgs -join ' '); return }
    $cuts = @(); foreach ($g in $rendered.RenderedBars) { foreach ($s in $g.Segment_List) { if ($s.EndCutSupportIndex -eq 1) { $cuts += $g.bar_id } } }
    "  thanh bi cat tai goi 2: " + (($cuts | Sort-Object -Unique) -join ',')
    $bad = 0
    foreach ($row in $physical) {
        if ($row.BarId -le 0) { continue }
        $design = $rendered.RenderedModel.Design | Where-Object { $_.id -eq $row.BarId }
        for ($spanIndex = 0; $spanIndex -lt 2; $spanIndex++) {
            $region = $rendered.BeamRegions[$spanIndex]
            $mid = (($region | Measure-Object -Property X -Minimum).Minimum + ($region | Measure-Object -Property X -Maximum).Maximum) / 2
            $seg = $null
            for ($i = 1; $i -lt $row.Points.Count; $i++) {
                $a = $row.Points[$i - 1]; $c = $row.Points[$i]
                if ([math]::Min($a.X, $c.X) -le $mid -and [math]::Max($a.X, $c.X) -ge $mid -and [math]::Abs($c.X - $a.X) -gt 0.001) { $seg = @($a, $c); break }
            }
            if ($seg -eq $null) { continue }
            $y = $seg[0].Y + ($mid - $seg[0].X) / ($seg[1].X - $seg[0].X) * ($seg[1].Y - $seg[0].Y)
            $section = $rendered.RenderedModel.List_Beam[$spanIndex].Section
            $lo = -$section.Dx + $cover; $hi = $section.B - $section.Dx - $cover
            if ($y -lt $lo -or $y -gt $hi) {
                $bad++
                "  NGOAI BE TONG: thanh $($row.BarId) $($design.Layer_ID)/$($design.Loc_ID) hang $($row.RowIndex) giua nhip $($spanIndex+1): y=$([math]::Round($y,1)), gioi han $lo..$hi"
            }
        }
    }
    if ($bad -eq 0) { "  OK: moi thanh nam trong be tong o giua hai nhip" }
}

Check-Case 'Goc (dung tam)' 300 150 500 250
Check-Case 'Cung B, nhip 2 lech mep trai' 300 150 300 100
Check-Case 'Cung B, nhip 2 lech manh' 300 150 300 0
Check-Case 'Khac B, nhip 2 can mep trai cot' 300 150 500 200
