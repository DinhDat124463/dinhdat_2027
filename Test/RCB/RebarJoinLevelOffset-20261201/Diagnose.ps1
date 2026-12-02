param([string]$bin = 'D:\dinhdat_2027\Test\RCB\RebarJoinLevelOffset-20261201\bin',
      [string]$project = 'D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26',
      [decimal]$delta = 30,
      [decimal]$dx2 = -1)
# Chẩn đoán các đầu thanh tự do tại gối 2 sau khi giảm H nhịp 2: chênh cao độ, tuyến nối và số đối tác.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
foreach ($lib in 'Newtonsoft.Json.dll', 'kcs_common.dll', 'kcs_common_wpf.dll', 'kcs_drawingvisual.dll', 'kcs_rcb_core.dll', 'kcs_rcb_app.exe') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib))
}
$app = [Windows.Application]::new()
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$flags = [Reflection.BindingFlags]'Static,NonPublic,Public'
$joinType = [kcs_rcb_core.clsRCB_RebarJoin]
$messages = [Collections.Generic.List[string]]::new()
$p = $null
if (![kcs_rcb_core.clsRCB_ProjectStore]::Try_Load($project, [ref]$p, [ref]$messages)) { throw ($messages -join ' ') }
$cfg = $p.RenderSettings
$cfg.Normalize()
[kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings = $cfg
$beam = $p.Floors[0].Beams[0]
$model = [kcs_rcb_core.clsRCB_Project]::Clone_Model($beam.Model)
$model.RebarJoins = $null
$model.List_Beam[1].Section.H = $model.List_Beam[1].Section.H - $delta
if ($dx2 -ge 0) { $model.List_Beam[1].Section.B = 300; $model.List_Beam[1].Section.Dx = $dx2 }
$rendered = $null
if (![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam($model, $cfg, $p.SectionNoteSettings, [ref]$rendered, [ref]$messages, $p.CommonDrawingConfig)) { throw ($messages -join ' ') }
$physical = $null
if (![kcs_rcb_core.clsRCB_Rebar3D]::Try_Build($rendered.RenderedModel, $rendered.RenderedBars, $rendered.BeamRegions, [ref]$physical, $messages)) { throw ($messages -join ' ') }
$create = $joinType.GetMethod('Create_Preview_From_Rows', $flags)
$offsetMethod = $joinType.GetMethod('Get_Level_Offset', $flags)
$pathMethod = $joinType.GetMethod('Try_Get_Join_Path', $flags)
$support = $rendered.SupportRegions[1]
"Mep goi: " + ($support | Measure-Object -Property X -Minimum -Maximum | ForEach-Object { "$($_.Minimum) .. $($_.Maximum)" })
foreach ($g in $rendered.RenderedBars) {
    for ($i = 0; $i -lt $g.Segment_List.Count; $i++) {
        $s = $g.Segment_List[$i]
        if ($s.EndCutSupportIndex -ne $null -or $s.StartCutSupportIndex -ne $null) {
            $bar = $rendered.RenderedModel.Design | Where-Object { $_.id -eq $g.bar_id }
            "  bar $($g.bar_id) $($bar.Layer_ID)/$($bar.Loc_ID) piece $i cut start=$($s.StartCutSupportIndex) end=$($s.EndCutSupportIndex) N=$($s.Info.N) Ø$($s.Info.Fi)"
        }
    }
}
$rows = $rendered.RenderedModel.Design | ForEach-Object { "$($_.Layer_ID)|$($_.Loc_ID)" } | Sort-Object -Unique
foreach ($row in $rows) {
    $parts = $row.Split('|')
    $lane = [kcs_rcb_core.clsSYS_VAR+cSTR_RCB_SelectionLane]::new()
    $lane.Layer = [Enum]::Parse($lane.Layer.GetType(), $parts[0])
    $lane.Location = [Enum]::Parse($lane.Location.GetType(), $parts[1])
    $preview = $create.Invoke($null, [object[]]@($rendered.RenderedModel, $rendered.RenderedBars, $rendered.BeamRegions, $rendered.SupportRegions, $lane, 1, $physical))
    $preview.AllowLargeLevelOffset = $true
    $free = @($preview.Bars | Where-Object { $_.JoinId -eq 0 })
    if ($free.Count -eq 0) { continue }
    "Hang $row : trai=$(@($free | Where-Object IsLeft).Count) phai=$(@($free | Where-Object { -not $_.IsLeft }).Count)"
    foreach ($l in @($free | Where-Object IsLeft)) {
        foreach ($rb in @($free | Where-Object { -not $_.IsLeft })) {
            $off = 'loi'
            try { $off = $offsetMethod.Invoke($null, [object[]]@($l.Points, $rb.Points, $preview.LeftFace, $preview.RightFace)) } catch { $off = $_.Exception.InnerException.Message }
            $errs = [Collections.Generic.List[string]]::new()
            $path = $null
            $ok = $pathMethod.Invoke($null, [object[]]@($rendered.RenderedModel, $rendered.RenderedBars, $preview, $l.psobject.BaseObject, $rb.psobject.BaseObject, $errs, $path))
            "   L(bar$($l.BarId) r$($l.RowIndex) Ø$($l.Diameter) y=$([math]::Round($l.Points[$l.Points.Count-1].Y))) - R(bar$($rb.BarId) r$($rb.RowIndex) Ø$($rb.Diameter) y=$([math]::Round($rb.Points[0].Y))) chenh=$off tuyen=$ok $($errs -join ' ')"
        }
    }
}
