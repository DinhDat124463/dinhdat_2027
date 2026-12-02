param([string]$config="Debug")
$leftOffset=0; $axisName="2"
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$bin='D:/kcs-devteam-2027/detailing-softs/rcb/2026/kcs_rcb_app/bin/'+$config
foreach($lib in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_common_wpf.dll','kcs_drawingvisual.dll','kcs_rcb_core.dll','kcs_rcb_app.exe'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib))}
$app=[Windows.Application]::new()
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$messages=[Collections.Generic.List[string]]::new()
$p=$null
if(![kcs_rcb_core.clsRCB_ProjectStore]::Try_Load('D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26',[ref]$p,[ref]$messages)){throw ($messages -join ' ')}
$cfg=$p.RenderSettings
$cfg.Normalize()
$cfg.Misc.InsertRebarJoinDetails=$true
[kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings=$cfg
$draw=$null;$errors=$null
if(![kcs_rcb_app.clsRCB_FloorRenderer]::Try_Render($p.Floors[0],[ref]$draw,[ref]$errors)){throw ($errors -join ' ')}
$frames=@($draw | Where-Object {$_.xdata -like '*RCB_NON_PRINT_JOIN_FRAME*'})
$sections=@($draw | Where-Object {$_.xdata -like '*RCB_NON_PRINT_SECTION_FRAME*'})
if($frames.Count -eq 0 -or $sections.Count -eq 0){throw 'Missing frames'}
$sectionLow=($sections.points.Y | Measure-Object -Minimum).Minimum
$sectionHigh=($sections.points.Y | Measure-Object -Maximum).Maximum
foreach($frame in $frames){
 if($frame.stroke_color.ToString() -ne "Gray" -or $frame.stroke_color -ne $sections[0].stroke_color -or $frame.line_thickness -ne $sections[0].line_thickness){throw "Join/section frame appearance differs"}
 $low=($frame.points.Y | Measure-Object -Minimum).Minimum
 $high=($frame.points.Y | Measure-Object -Maximum).Maximum
 if([math]::Abs($low-$sectionLow) -gt 0.001 -or [math]::Abs($high-$sectionHigh) -gt 0.001){throw 'Frame not aligned'}
 if($frame.layer.ToString() -ne 'KHONG_IN' -or -not $frame.is_NotForCAD -or $frame.is_ForSelectObject){throw 'Incorrect frame properties'}
}
$preview=[kcs_rcb_core.clsRCB_DrawingXData]::Create_Preview_Drawing($draw)
$bitmap=$null;$context=$null
if(![kcs_rcb_app.clsRCB_PlanCad]::Try_Prepare($preview,[ref]$bitmap,[ref]$context,$messages,$false)){throw ($messages -join ' ')}
$enc=[Windows.Media.Imaging.PngBitmapEncoder]::new()
$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
$file=[IO.File]::Create((Join-Path $PSScriptRoot ("framed-"+$config+".png")))
try{$enc.Save($file)}finally{$file.Dispose()}
"PASS: $($frames.Count) join frames aligned to $($sections.Count) section frames; KHONG_IN, excluded from CAD."

# Kiểm tra hình đầy đủ không phát sinh khung khi không có khung mặt cắt.
$unframed=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
foreach($item in $draw){
 if($item.xdata -like '*RCB_NON_PRINT_SECTION_FRAME*' -or $item.xdata -like '*RCB_JOIN_*'){continue}
 [void]$unframed.Add($item)
}
$flags=[Reflection.BindingFlags]'Static,NonPublic'
$beam=$p.Floors[0].Beams[0];$rendered=$null
if(![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam($beam.Model,$cfg,$p.SectionNoteSettings,[ref]$rendered,[ref]$messages,$p.CommonDrawingConfig)){throw ($messages -join ' ')}
[kcs_rcb_core.clsRCB_RebarJoin].GetMethod('Append_To_Sheet',$flags).Invoke($null,[object[]]@($unframed,$rendered,$beam.Name,$cfg))
if(@($unframed | Where-Object {$_.xdata -like '*RCB_NON_PRINT_JOIN_FRAME*'}).Count -gt 0){throw 'Unexpected frame in unframed drawing'}
'PASS: no join frame when section frames are absent.'

