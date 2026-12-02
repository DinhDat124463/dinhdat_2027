param([string]$bin = 'D:\dinhdat_2027\Test\RCB\WideSupportSplit-20261201\bin',
      [string]$project = 'D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26')
# In nhanh cấu trúc dầm mẫu: nhịp, gối, thanh thép và hệ số neo.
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
$cfg = $p.RenderSettings; $cfg.Normalize()
$a = $cfg.Anchor
"Anchor: WallTop $($a.WallTopFactor) WallBot $($a.WallBottomFactor) ColTop $($a.ColumnTopFactor) ColBot $($a.ColumnBottomFactor)"
$m = $p.Floors[0].Beams[0].Model
for ($i = 0; $i -lt $m.List_Beam.Count; $i++) { $s = $m.List_Beam[$i]; "Span $i L$($s.Length) B$($s.Section.B) H$($s.Section.H) Dx$($s.Section.Dx)" }
for ($i = 0; $i -lt $m.List_Support.Count; $i++) { $s = $m.List_Support[$i]; "Support $i $($s.type) B$($s.section.B) H$($s.section.H)" }
foreach ($b in $m.Design) { "Bar $($b.id) $($b.Layer_ID)/$($b.Loc_ID) Fi$($b.Info.Fi) N$($b.Info.N) S[$($b.SNode.ID),$($b.SNode.SpanIndex)] E[$($b.ENode.ID),$($b.ENode.SpanIndex)]" }
"Joins: $($m.RebarJoins.Count)"
