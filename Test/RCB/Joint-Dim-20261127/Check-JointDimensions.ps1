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

$testRoot='D:\dinhdat_2027\Test\RCB\Joint-Dim-20261127'
[void][IO.Directory]::CreateDirectory($testRoot)
$checks=0
function Check([bool]$ok,[string]$label){if(!$ok){throw $label};$script:checks++;Write-Output ('PASS '+$label)}
$dimType=[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingDIM]
$polyType=[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolyline]
$circleType=[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingCircle]
$textType=[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText]
function Verify($drawing,$source,$factor,$frame,$expected){
 $dims=@($drawing | Where-Object {$dimType.IsInstanceOfType($_)})
 Check ($dims.Count -eq $expected.Count) "Native dimension count $($expected.Count)"
 $values=@($dims | ForEach-Object {[decimal]$_.text_string} | Sort-Object)
 Check (($values -join ',') -eq (($expected | Sort-Object) -join ',')) ('Measurements '+($values -join ','))
 foreach($dim in $dims){
  Check ([Math]::Abs($dim.dim_linear_factor-1/$factor) -lt 0.00001) 'DIM compensates geometry scale'
  Check ($dim.dim_style_name -eq ('KCS_DIM'+$frame) -and $dim.dim_text_height -eq 2.5) 'DIM uses frame text height and style'
 }
 $breaks=@($drawing | Where-Object {$polyType.IsInstanceOfType($_) -and $_.layer.ToString() -eq 'CHI' -and $_.points.Count -eq 6})
 Check ($breaks.Count -eq 2 -and @($breaks | Where-Object {$_.points.Count -ge 6}).Count -eq 2) 'Two zigzag breaklines'
 Check (!$drawing[0].is_closed -and !$drawing[1].is_closed -and $drawing[2].is_closed) 'Span ends open and support outline closed'
 Check (@($drawing | Where-Object {$_.is_NotForCAD -or $_.is_ForSelectObject}).Count -eq 0) 'Detail is exported and nonselectable in preview'
 $horizontal=@($dims | Where-Object {$_.x1 -ne $_.x2})
 $top=@($horizontal | Where-Object {$_.y1 -gt 0})
 $bottom=@($horizontal | Where-Object {$_.y1 -lt 0})
 Check ($bottom.Count -eq 2) 'Two lower dimensions to axis'
 $topLine=$top[0].y1+$top[0].dim_foot*[int]$top[0].dim_side
 $bottomLine=$bottom[0].y1+$bottom[0].dim_foot*[int]$bottom[0].dim_side
 $rings=@($drawing | Where-Object {$circleType.IsInstanceOfType($_) -and $_.layer.ToString() -eq 'AXIS_CIRCLE'})
 Check (@($rings | Where-Object {$_.center_point.Y-$_.radius -gt $topLine}).Count -eq 1) 'Upper axis circle above upper DIM'
 if($rings.Count -eq 2){Check (@($rings | Where-Object {$_.center_point.Y+$_.radius -lt $bottomLine}).Count -eq 1) 'Lower axis circle below lower DIM'}
 $caption=$drawing | Where-Object {$textType.IsInstanceOfType($_) -and $_.layer.ToString() -eq 'TEXT_TMCS'}
 Check ($caption.text_string -eq '%%uGối 2 (Nối I trên)') 'Approved detail title'
 Check ([Math]::Abs($caption.insertPoint.X-5000*$factor) -lt 0.001) 'Title centered on support axis'
}
foreach($section in 25,50){
 foreach($frame in 25,50){
  $detail=$j.GetMethod('Draw_Joined_Layer',$flags).Invoke($null,@($layers[0],$r,$b.Name,$section,$frame))
  $factor=[kcs_rcb_core.clsFunc_RBS]::Get_Section_Scale_Factor($section)
  Verify $detail $layers[0] $factor $frame @(300,500,750,150,150,750,900,900)
 }
}
$d=[kcs_rcb_core.clsRCB_DrawingXData]::Create_Preview_Drawing($native)
$bitmap=$null
$context=$null
if(![kcs_rcb_app.clsRCB_PlanCad]::Try_Prepare($d,[ref]$bitmap,[ref]$context,$messages,$false)){throw ($messages -join ' ')}
$enc=[Windows.Media.Imaging.PngBitmapEncoder]::new()
$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
$file=[IO.File]::Create((Join-Path $testRoot 'D2N-Joint-Implemented.png'))
try{$enc.Save($file)}finally{$file.Dispose()}
# Reuse a preview with unequal faces about the axis to verify actual station dimensions.
$offset=[kcs_common.clsFunc_JSON]::JSON_Make_Copy($layers[0])
$offset.LeftFace=4800
$offset.RightFace=5100
$detail=$j.GetMethod('Draw_Joined_Layer',$flags).Invoke($null,@($offset,$r,$b.Name,25,25))
Verify $detail $offset 1 25 @(300,500,700,200,100,800,900,900)
$offset.LeftFace=5000
$offset.RightFace=5300
$detail=$j.GetMethod('Draw_Joined_Layer',$flags).Invoke($null,@($offset,$r,$b.Name,25,25))
Verify $detail $offset 1 25 @(300,500,900,300,600,900,900)
$p.Floors[0].Beams[0].Model.LabelAxit[1]=''
$r.RenderedModel.LabelAxit[1]=''
$detail=$j.GetMethod('Draw_Joined_Layer',$flags).Invoke($null,@($layers[0],$r,$b.Name,25,25))
Check (@($detail | Where-Object {$circleType.IsInstanceOfType($_) -and $_.layer.ToString() -eq 'AXIS_CIRCLE'}).Count -eq 1) 'Unnamed axis omits lower circle'
'CHECKS '+$checks
