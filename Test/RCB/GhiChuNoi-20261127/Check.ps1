param([string]$config,[int]$leftOffset,[string]$axisName="3")
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$bin='D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\bin\'+$config
foreach($lib in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_common_wpf.dll','kcs_drawingvisual.dll','kcs_rcb_core.dll','kcs_rcb_app.exe'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib))}
$app=[Windows.Application]::new()
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$messages=[Collections.Generic.List[string]]::new()
$p=$null
if(![kcs_rcb_core.clsRCB_ProjectStore]::Try_Load('D:\dinhdat_2027\Test\RCB\HuyNoi-20261127\ui-Debug\joined.rcb26',[ref]$p,[ref]$messages)){throw ($messages -join ' ')}
$cfg=$p.RenderSettings
$cfg.Normalize()
$cfg.Misc.InsertRebarJoinDetails=$true
[kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings=$cfg
$b=$p.Floors[0].Beams[0]
$b.Model.List_Beam[1].Length=6000
$b.Model.List_Support[1].section.Dx=$leftOffset
$b.SavedDrawing=$null
$b.Model.LabelAxit[1]=$axisName
$r=$null
if(![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam($b.Model,$cfg,$p.SectionNoteSettings,[ref]$r,[ref]$messages,$p.CommonDrawingConfig)){throw ($messages -join ' ')}
$group=$r.SectionGroups[0]
$group.DrawingInfo | ConvertTo-Json -Depth 5 | Set-Content -Encoding utf8 -LiteralPath (Join-Path $PSScriptRoot 'section.json')
$info=$group.DrawingInfo
Write-Output ("B="+$info.Section.B+" H="+$info.Section.H+" TopLayers="+$info.Rebar.TopLayers.Count)