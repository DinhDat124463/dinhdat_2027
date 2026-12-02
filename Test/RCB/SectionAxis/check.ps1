param([decimal]$leftDx=150,[decimal]$rightDx=250,[int]$sectionScale=25)
$config="Debug"; $leftOffset=0; $axisName="2"
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$bin='D:/dinhdat_2027/Test/RCB/SectionAxis/bin'
foreach($lib in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_common_wpf.dll','kcs_drawingvisual.dll','kcs_rcb_core.dll','kcs_rcb_app.exe'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib))}
$app=[Windows.Application]::new()
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$messages=[Collections.Generic.List[string]]::new()
$p=$null
if(![kcs_rcb_core.clsRCB_ProjectStore]::Try_Load('D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26',[ref]$p,[ref]$messages)){throw ($messages -join ' ')}
$cfg=$p.RenderSettings
$cfg.Normalize()
$cfg.Misc.InsertRebarJoinDetails=$true
$cfg.Misc.ShowSectionAxes=$true
[kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings=$cfg
$b=$p.Floors[0].Beams[0]
$b.Model.List_Beam[1].Length=6000
$b.Model.List_Support[1].section.Dx=$leftOffset
$b.SavedDrawing=$null
$b.Model.LabelAxit[1]=$axisName
$b.Model.List_Beam[0].Section.Dx=$leftDx
$b.Model.List_Beam[1].Section.Dx=$rightDx
$b.Model.SectionAxisLabel='A'
$r=$null
if(![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam_Split($b,$cfg,$p.SectionNoteSettings,[ref]$r,[ref]$messages,$p.CommonDrawingConfig)){throw ($messages -join ' ')}
$raw=$r.Sections
$axes=@($raw | Where-Object {$_.layer.ToString() -eq 'AXIS' -and $_.GetType().Name -eq 'cSTR_DrawingLine'})
if($axes.Count -lt 2){throw 'Missing named section axes'}
if(@($raw | Where-Object {$_.layer.ToString() -eq 'AXIS_SUB'}).Count -ne 0){throw 'Section still uses AXIS_SUB'}
foreach($axis in $axes){
 if($axis.line_type.ToString() -ne 'byLayer' -or $axis.stroke_color.ToString() -ne 'None'){throw 'Axis still has explicit color/line type'}
}
if(@($raw | Where-Object {$_.layer.ToString() -eq 'AXIS_LABEL' -and $_.text_string -eq 'A'}).Count -lt 2){throw 'Axis labels changed'}
$preview=[kcs_rcb_core.clsRCB_DrawingXData]::Create_Preview_Drawing($raw)
$bitmap=$null;$context=$null
if(![kcs_rcb_app.clsRCB_PlanCad]::Try_Prepare($preview,[ref]$bitmap,[ref]$context,$messages,$false)){throw ($messages -join ' ')}
$enc=[Windows.Media.Imaging.PngBitmapEncoder]::new();$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
$file=[IO.File]::Create((Join-Path $PSScriptRoot 'section-axis.png'))
try{$enc.Save($file)}finally{$file.Dispose()}
"PASS: $($axes.Count) section axes on AXIS, color/line type by layer; A labels preserved."

