$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$bin='D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\bin\Debug'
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
$r=$null
if(![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam($b.Model,$cfg,$p.SectionNoteSettings,[ref]$r,[ref]$messages,$p.CommonDrawingConfig)){throw ($messages -join ' ')}
$j=[kcs_rcb_core.clsRCB_RebarJoin]
$flags=[Reflection.BindingFlags]'Static,NonPublic'
$layers=$j.GetMethod('Get_Joined_Layers',$flags).Invoke($null,@($r,$cfg))
$native=$j.GetMethod('Draw_Joined_Layer',$flags).Invoke($null,@($layers[0],$r,$b.Name,[int]$cfg.SectionDrawScale,[int]$cfg.DrawScale))

function Check([bool]$ok,[string]$label){if(!$ok){throw $label};Write-Output ('PASS '+$label)}
$lane=[kcs_rcb_core.clsSYS_VAR+cSTR_RCB_SelectionLane]::new()
$lane.Layer=$layers[0].Layer
$lane.Location=$layers[0].Location
$live=$null
Check ([kcs_rcb_core.clsRCB_RebarJoin]::Try_Create_Preview($r.RenderedModel,$r.RenderedBars,$r.BeamRegions,$r.SupportRegions,$lane,1,[ref]$live,$messages)) 'Normal Designer preview creation'
$liveDrawing=[kcs_rcb_core.clsRCB_RebarJoin]::Draw_Preview($live,[int[]]@())
$liveTexts=@($liveDrawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingText'} | ForEach-Object {$_.text_string})
Check (@($liveTexts | Where-Object {$_ -eq '750'}).Count -eq 2) 'Designer upper station dimensions'
Check (@($liveTexts | Where-Object {$_ -eq '900'}).Count -eq 2) 'Designer lower station dimensions'
$sheet=$null
Check ([kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam_Sheet($b,$cfg,$p.SectionNoteSettings,[ref]$sheet,[ref]$messages,$p.CommonDrawingConfig)) ('Render full sheet '+($messages -join ' '))
$fullDetail=@($sheet.Drawing | Where-Object {$_.xdata -like 'RCB_JOIN_*'})
Check (@($fullDetail | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingDIM'}).Count -eq 8) 'Full drawing contains eight detail dimensions'
$box=$cfg.SplitDrawing
$box.Scale=25
$box.B=30000
$box.H=12500
$args=@($box,25,$null,$messages)
$adapt=[kcs_rcb_core.clsRCB_SplitDrawing].GetMethod('Try_Create_Settings_From_Drawing_Space',$flags)
Check ($adapt.Invoke($null,$args)) 'Prepare split settings'
$split=$null
Check ([kcs_rcb_core.clsRCB_SplitDrawing]::Try_Resplit($p.Floors[0],$args[2],$cfg,$p.SectionNoteSettings,$null,[ref]$split,$messages,$null,$null)) ('Normal split pipeline '+($messages -join ' '))
$details=@($split.Sections | Where-Object {$_.SectionKey -like 'RCB_JOIN_*'})
Check ($details.Count -eq 1) 'Split pipeline groups two joins into one detail'
Check (@($details[0].Drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingDIM'}).Count -eq 8) 'Split detail contains eight native dimensions'
$preview1=[Newtonsoft.Json.JsonConvert]::SerializeObject($liveDrawing)
$preview2=[Newtonsoft.Json.JsonConvert]::SerializeObject([kcs_rcb_core.clsRCB_RebarJoin]::Draw_Preview($live,[int[]]@()))
Check ($preview1 -eq $preview2) 'Repeated drawing reuses annotations without duplication'
