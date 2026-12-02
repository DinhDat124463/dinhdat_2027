param([string]$config,[int]$leftOffset,[string]$axisName="3",[int]$rightWidth=600)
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
$b.Model.List_Beam[1].Section.B=$rightWidth
$b.Model.List_Beam[1].Section.Dx=$rightWidth/2
$b.Model.List_Beam[1].Length=6000
$b.Model.List_Support[1].section.Dx=$leftOffset
$b.SavedDrawing=$null
$b.Model.LabelAxit[1]=$axisName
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
function Verify-Native($drawing,$label) {
 $dims=@($drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingDIM'})
 $horizontal=@($dims | Where-Object {$_.x1 -ne $_.x2} | Sort-Object x1)
 $values=($horizontal | ForEach-Object {$_.text_string}) -join ','
 Check ($values -eq ($expectedTop -join ',')) "$label lower chain $values"
 Check (@($horizontal | Where-Object {$_.dim_side.ToString() -ne 'BottomRight' -or $_.y1 -ge 0}).Count -eq 0) "$label all longitudinal DIM below"
 Check (($dims | Where-Object {$_.x1 -eq $_.x2} | ForEach-Object {$_.text_string} | Sort-Object) -join ',' -eq ("300,"+$rightWidth)) "$label width 300/500"
 $circles=@($drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingCircle' -and $_.layer.ToString() -eq 'AXIS_CIRCLE'})
 $expectedRings=1
 if ($axisName.Length -eq 0) {$expectedRings=0}
 Check ($circles.Count -eq $expectedRings) "$label lower axis ring only"
 $line=[kcs_rcb_core.clsRCB_DimensionLayout]::Get_Line_Y($horizontal[0])
 foreach($circle in $circles) {Check ($circle.center_point.Y+$circle.radius -lt $line) "$label ring below DIM"}
 $notes=@($drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingText' -and $_.text_string -match 'L='})
 foreach($note in $notes) {
  $bounds=[kcs_rcb_core.clsRCB_RebarJoin].Assembly.GetType("kcs_rcb_core.clsRCB_RebarNotes").GetMethod("Get_Note_Bounds",[Reflection.BindingFlags]"Static,Public,NonPublic").Invoke($null,[object[]]@($note.PSObject.BaseObject))
  Check ($bounds.Top -gt $horizontal[0].y1) "$label note above DIM origin"
 }
}

function Verify-Layers($drawing,$label) {
 $outlines=@($drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingPolyline' -and $_.points.Count -eq 4 -and $_.stroke_color.ToString() -eq 'Gray'})
 Check ($outlines.Count -eq 3) "$label three concrete outlines"
 Check (@($outlines | Where-Object {$_.layer.ToString() -ne 'BORDER'}).Count -eq 0) "$label concrete outlines on BORDER"
 $steel=@($drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingPolyline' -and $_.stroke_color.ToString() -eq 'LightBlue'})
 Check ($steel.Count -gt 0 -and @($steel | Where-Object {$_.layer.ToString() -ne 'STEEL'}).Count -eq 0) "$label steel bars on STEEL"
}
function Verify-Gaps($drawing,$label) {
 Verify-Layers $drawing $label
 $outlines=@($drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingPolyline' -and $_.layer.ToString() -eq 'BORDER'})
 $min=($outlines | ForEach-Object {$_.points} | ForEach-Object {$_.X} | Measure-Object -Minimum).Minimum
 $max=($outlines | ForEach-Object {$_.points} | ForEach-Object {$_.X} | Measure-Object -Maximum).Maximum
 $dims=@($drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingDIM' -and $_.type.ToString() -eq 'Dimension_Y'})
 foreach($dim in $dims) {
  $side=[int]$dim.dim_side
  $edge=$min
  if($side -lt 0){$edge=$max}
  $gap=$dim.dim_scale/2
  Check ([math]::Abs(($edge-$dim.x1)*$side-$gap) -lt 0.00001) "$label 0.5 mm paper witness gap"
  $parts=[kcs_rcb_core.clsRCB_DimensionLayout]::Create_Preview($dim)
  $witness=@($parts | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingLine' -and [math]::Abs($_.start_point.Y-$_.end_point.Y) -lt 0.001 -and ([math]::Abs($_.start_point.Y-$dim.y1) -lt 0.001 -or [math]::Abs($_.start_point.Y-$dim.y2) -lt 0.001)})
  Check ($witness.Count -eq 2) "$label two rendered witnesses"
  foreach($line in $witness){Check ([math]::Abs(($edge-$line.start_point.X)*$side-$gap) -lt 0.00001) "$label rendered gap"}
 }
}
Verify-Layers $liveDrawing 'Designer'

$expectedTop=@((5000-$leftOffset),$leftOffset,(300-$leftOffset),(6000-(300-$leftOffset))) | Where-Object {$_ -ne 0}
foreach($section in 25,50) {
 foreach($frame in 25,50) {
  $drawing=$j.GetMethod('Draw_Joined_Layer',$flags).Invoke($null,@($layers[0],$r,$b.Name,$section,$frame))
  Verify-Gaps $drawing "Native"
 Verify-Native $drawing "Native section $section frame $frame"
  $first=$drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingDIM' -and $_.dim_side.ToString() -eq 'BottomRight' -and $_.x1 -ne $_.x2} | Select-Object -First 1
  $visible=($first.x2-$first.x1)*$first.dim_linear_factor
  Check ([math]::Abs($visible-(1.5*$rightWidth)) -lt 0.0001) "Witness stays on breakline"
 }
}
$liveDims=@($liveDrawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingText'})
$numbers=($liveDims | ForEach-Object {$_.text_string}) -join ','
foreach($value in @($expectedTop)+@(300,$rightWidth)){Check (@($liveDims | Where-Object {$_.text_string -eq [string]$value}).Count -gt 0) "Designer DIM $value in $numbers" }
if ($leftOffset -eq 150) {
 $render=[kcs_rcb_core.clsRCB_DrawingXData]::Create_Preview_Drawing($native)
 $bitmap=$null; $context=$null
 Check ([kcs_rcb_app.clsRCB_PlanCad]::Try_Prepare($render,[ref]$bitmap,[ref]$context,$messages,$false)) 'Render detail to bitmap'
 $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
 $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
 $stream=[IO.File]::Create((Join-Path $PSScriptRoot "Chi-tiet-$config-$leftOffset.png"))
 try{$encoder.Save($stream)}finally{$stream.Dispose()}
}
$sheet=$null
Check ([kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam_Sheet($b,$cfg,$p.SectionNoteSettings,[ref]$sheet,[ref]$messages,$p.CommonDrawingConfig)) ('Render full sheet '+($messages -join ' '))
$fullDetail=@($sheet.Drawing | Where-Object {$_.xdata -like 'RCB_JOIN_*'})
Check (@($fullDetail | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingDIM'}).Count -eq ($expectedTop.Count + 2)) 'Full drawing contains expected detail dimensions'
Verify-Native $fullDetail "Full sheet"
Verify-Gaps $fullDetail "Full sheet"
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
Check (@($details[0].Drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingDIM'}).Count -eq ($expectedTop.Count + 2)) 'Split detail contains expected native dimensions'
Verify-Native $details[0].Drawing "Split sheet"
Verify-Gaps $details[0].Drawing "Split sheet"
$preview1=[Newtonsoft.Json.JsonConvert]::SerializeObject($liveDrawing)
$preview2=[Newtonsoft.Json.JsonConvert]::SerializeObject([kcs_rcb_core.clsRCB_RebarJoin]::Draw_Preview($live,[int[]]@()))
Check ($preview1 -eq $preview2) 'Repeated drawing reuses annotations without duplication'
