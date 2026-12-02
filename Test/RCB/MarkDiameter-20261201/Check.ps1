param([switch]$Baseline)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$bin='D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\bin\Debug'
foreach($lib in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_common_wpf.dll','kcs_drawingvisual.dll','kcs_rcb_core.dll','kcs_rcb_app.exe'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib))}
$app=[Windows.Application]::new()
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$assembly=[kcs_rcb_core.clsRCB_RebarJoin].Assembly
$flags=[Reflection.BindingFlags]'Static,Public,NonPublic'
$script:checks=0
function Check([bool]$ok,[string]$label){if(!$ok){throw $label};$script:checks++;Write-Output ('PASS '+$label)}
function Near($a,$b){return [math]::Abs([double]$a-[double]$b) -lt 0.001}
function Native($value){return $value.PSObject.BaseObject}
function Verify-Marks($drawing,[string]$label,[bool]$requireLeader=$false){
 $circles=@($drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingCircle' -and $_.layer.ToString() -eq 'SOTHEP_CIRCLE'})
 Check ($circles.Count -gt 0) "$label has mark circles"
 foreach($circle in $circles){
  $marks=@($drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingText' -and $_.hAlign.ToString() -eq 'Center' -and $_.vAlign.ToString() -eq 'Middle' -and (Near $_.insertPoint.X $circle.center_point.X) -and (Near $_.insertPoint.Y $circle.center_point.Y)})
  Check ($marks.Count -gt 0) "$label centered number"
  Check (Near (2*$circle.radius) $marks[0].height) "$label diameter equals text height"
  if($requireLeader){
   $contacts=@($drawing | Where-Object {$_.GetType().Name -in @('cSTR_DrawingPolyline','cSTR_DrawingLeader')} | ForEach-Object {if($_.points.Count -gt 0){$_.points[0];$_.points[$_.points.Count-1]}} | Where-Object {(Near $_.Y $circle.center_point.Y) -and (Near ([math]::Abs($_.X-$circle.center_point.X)) $circle.radius)})
   Check ($contacts.Count -gt 0) "$label leader meets circle edge"
  }
 }
}
function Save-Image($drawing,[string]$name){
 $preview=[kcs_rcb_core.clsRCB_DrawingXData]::Create_Preview_Drawing($drawing)
 $bitmap=$null;$context=$null;$errors=[Collections.Generic.List[string]]::new()
 if(![kcs_rcb_app.clsRCB_PlanCad]::Try_Prepare($preview,[ref]$bitmap,[ref]$context,$errors,$false)){throw ($errors -join ' ')}
 $enc=[Windows.Media.Imaging.PngBitmapEncoder]::new();$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
 $file=[IO.File]::Create((Join-Path $PSScriptRoot $name));try{$enc.Save($file)}finally{$file.Dispose()}
}
$drawNote=$assembly.GetType('kcs_rcb_core.molRender').GetMethod('Draw_Rebar_Note_Ex_At_Scale',$flags)
$pointType=[kcs_common.clsSYS_TYPE+cSTR_Point]
$polyline=[kcs_common.clsSYS_TYPE+ENUM_DrawingObjectType]::Polyline
$markLayer=[kcs_common.clsSYS_TYPE+ENUM_DrawingObjectLayer]::SOTHEP_TEXT
foreach($scale in 10,25,50){
 foreach($left in $true,$false){
  foreach($above in $true,$false){
   foreach($reverse in $true,$false){
    $target=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,0)
    $shelf=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(100,400)
    if(!$above){$shelf.Y=-400}
    $args=[object[]]@('12A','2%%c22',$target,$shelf,$left,$above,'MARK_TEST',$scale,$true,[decimal]0,$polyline,$reverse,$markLayer)
    $draw=$drawNote.Invoke($null,$args)
    Verify-Marks $draw "Longitudinal 1:$scale left=$left above=$above reverse=$reverse" $true
    $route=@($draw | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingPolyline'})[0]
    $end=$route.points[$route.points.Count-1];if($reverse){$end=$route.points[0]}
    Check ((Near $end.X 0) -and (Near $end.Y 0)) 'Leader steel target preserved'
    if($scale -eq 25 -and !$left -and $above -and !$reverse){Save-Image $draw 'longitudinal-note.png'}
   }
  }
 }
}
if($Baseline){exit 0}
$errors=[Collections.Generic.List[string]]::new();$project=$null
$fixture='D:\dinhdat_2027\Test\RCB\HuyNoi-20261127\ui-Debug\joined.rcb26'
$fixtureHash=[Convert]::ToBase64String([Security.Cryptography.SHA256]::Create().ComputeHash([IO.File]::ReadAllBytes($fixture)))
if(![kcs_rcb_core.clsRCB_ProjectStore]::Try_Load($fixture,[ref]$project,[ref]$errors)){throw ($errors -join ' ')}
$cfg=$project.RenderSettings;$cfg.Normalize();$cfg.Misc.InsertRebarJoinDetails=$true;$cfg.Misc.ShowMiddleBarNotes=$true;$cfg.Misc.StirrupNoteOnDimension=$true
[kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings=$cfg
$beam=$project.Floors[0].Beams[0];$modelBefore=[Newtonsoft.Json.JsonConvert]::SerializeObject($beam.Model)
$result=$null
if(![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam($beam.Model,$cfg,$project.SectionNoteSettings,[ref]$result,[ref]$errors,$project.CommonDrawingConfig)){throw ($errors -join ' ')}
Check ([Newtonsoft.Json.JsonConvert]::SerializeObject($beam.Model) -eq $modelBefore) 'Full beam rendering preserves model and saved joins'
Verify-Marks $result.PreviewDrawing 'Full beam and stirrups'
Verify-Marks $result.SectionPreviewDrawing 'Beam cross sections and joint details'
Save-Image $result.PreviewDrawing 'full-beam.png'
$groups=[kcs_rcb_core.clsRCB_SectionLayout]::Collect($result.RenderedModel,$result.RenderedBars,$result.BeamRegions,[ref]$errors)
$base=$groups[0]
function Set-Layer($layer,$mark,$fi){$layer.IsEnabled=$true;$layer.Quantity=2;$layer.Diameter=$fi;$layer.Label=$mark;$layer.Labels.Clear();$layer.Labels.Add($mark);$layer.TransverseCoordinates=$null;$layer.TransverseBars=$null}
Set-Layer $base.DrawingInfo.Rebar.TopLayers[0] '1' 22
Set-Layer $base.DrawingInfo.Rebar.TopM '2' 16
Set-Layer $base.DrawingInfo.Rebar.TopLayers[1] '3' 16
Set-Layer $base.DrawingInfo.Rebar.TopLayers[2] '4' 16
Set-Layer $base.DrawingInfo.Rebar.BottomLayers[0] '5' 22
Set-Layer $base.DrawingInfo.Rebar.BottomM '6' 16
Set-Layer $base.DrawingInfo.Rebar.BottomLayers[1] '7' 16
Set-Layer $base.DrawingInfo.Rebar.BottomLayers[2] '8' 16
$base.DrawingInfo.Stirrup.Main.Label='9';$base.DrawingInfo.Stirrup.Main.Labels.Clear();$base.DrawingInfo.Stirrup.Main.Labels.Add('9')
$base.DrawingInfo.Stirrup.HasAdditional=$true;$base.DrawingInfo.Stirrup.Additional=[kcs_common.clsFunc_JSON]::JSON_Make_Copy($base.DrawingInfo.Stirrup.Main)
$base.DrawingInfo.Stirrup.Additional.Label='10';$base.DrawingInfo.Stirrup.Additional.Labels.Clear();$base.DrawingInfo.Stirrup.Additional.Labels.Add('10')
$frame=$assembly.GetType('kcs_rcb_core.molFunc_RCB_Section').GetMethod('Draw_Section_For_Frame',$flags)
foreach($compact in $false,$true){foreach($scale in 10,25,50){foreach($width in 300,600){
 $group=[kcs_common.clsFunc_JSON]::JSON_Make_Copy($base);$group.DrawingInfo.Section.B=$width;$group.DrawingInfo.Section.H=700
 $cfg.Misc.UseCompactRBSSectionNotes=$compact
 $before=[Newtonsoft.Json.JsonConvert]::SerializeObject($group.DrawingInfo)
 $draw=$frame.Invoke($null,[object[]]@((Native $group),$scale,$scale,(Native $cfg),(Native $project.SectionNoteSettings)))
 Verify-Marks $draw "Section compact=$compact B=$width scale=$scale" $true
 Check ([Newtonsoft.Json.JsonConvert]::SerializeObject($group.DrawingInfo) -eq $before) 'Section rendering preserves input'
 $circles=@($draw | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingCircle' -and $_.layer.ToString() -eq 'SOTHEP_CIRCLE'})
 $touching=0
 for($i=0;$i -lt $circles.Count;$i++){for($j=$i+1;$j -lt $circles.Count;$j++){
  $a=$circles[$i];$b=$circles[$j]
  if((Near $a.center_point.X $b.center_point.X) -and (Near ([math]::Abs($a.center_point.Y-$b.center_point.Y)) ($a.radius+$b.radius))){$touching++}
 }}
  $sameColumn=0
 for($i=0;$i -lt $circles.Count;$i++){for($j=$i+1;$j -lt $circles.Count;$j++){
  $a=$circles[$i];$b=$circles[$j]
  if(Near $a.center_point.X $b.center_point.X){
   Check ([math]::Abs($a.center_point.Y-$b.center_point.Y) -ge ($a.radius+$b.radius-0.001)) 'Mark rows do not overlap'
   $sameColumn++
  }
 }}
 Check ($sameColumn -gt 0) 'Stacked notes exercised'
 $glyphBounds=$assembly.GetType('kcs_rcb_core.clsRCB_RebarNotes').GetMethod('Get_Note_Bounds',$flags)
 $texts=@($draw | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingText' -and $_.indentify_data -ne $null -and $_.indentify_data.order_id -ge 1001 -and $_.indentify_data.order_id -le 1015})
 for($i=0;$i -lt $texts.Count;$i++){for($j=$i+1;$j -lt $texts.Count;$j++){
  $a=$texts[$i];$b=$texts[$j]
  if($a.indentify_data.object_part_id -eq $b.indentify_data.object_part_id){continue}
  $rectA=$glyphBounds.Invoke($null,[object[]]@((Native $a)));$rectB=$glyphBounds.Invoke($null,[object[]]@((Native $b)))
  $intersection=[Windows.Rect]::Intersect($rectA,$rectB)
  Check ($intersection.IsEmpty -or $intersection.Width -lt 0.001 -or $intersection.Height -lt 0.001) ('Note text rows clear: '+$a.text_string+' / '+$b.text_string)
 }}
 if($scale -eq 25 -and $width -eq 300){Save-Image $draw ('section-'+$compact+'.png')}
}}}
Check ([Convert]::ToBase64String([Security.Cryptography.SHA256]::Create().ComputeHash([IO.File]::ReadAllBytes($fixture))) -eq $fixtureHash) 'Saved fixture untouched'
# Native simple-beam adapters use the same drawing objects as the nine template types.
$module=$assembly.GetType('kcs_rcb_core.molRender');$field=$module.GetField('Data_Object',$flags)
$previousDrawing=$field.GetValue($null);$simpleDrawing=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
try{
 $field.SetValue($null,$simpleDrawing)
 $simpleType=$assembly.GetType('kcs_rcb_core.clsRCB_SimpleBeamLayout')
 $constructor=$simpleType.GetConstructors([Reflection.BindingFlags]'Instance,NonPublic')[0]
 $input=[kcs_rcb_core.clsSYS_VAR+cSTR_RCB_Type4QuickInput]::new()
 $simple=$constructor.Invoke([object[]]@((Native $beam.Model),1,$input))
 $barNote=$simpleType.GetMethod('Render_Ex_Add_Bar_Note',[Reflection.BindingFlags]'Instance,NonPublic')
 foreach($shelf in -300,300){
  $simpleDrawing.Clear()
  $null=$barNote.Invoke($simple,[object[]]@('12','2%%c22',[decimal]100,[decimal]$shelf,[decimal]200,[decimal]0,$true))
  Verify-Marks $simpleDrawing "Simple beam shelf=$shelf" $true
 }
 $simpleDrawing.Clear()
 $null=$simpleType.GetMethod('Render_Ex_Add_Stirrup_Mark',[Reflection.BindingFlags]'Instance,NonPublic').Invoke($simple,[object[]]@([decimal]100,[decimal]200,'9'))
 Verify-Marks $simpleDrawing 'Simple beam stirrup'
}finally{$field.SetValue($null,$previousDrawing)}
# I/M and K/K3 retain group dragging with the new measured row spacing.
$noteService=$assembly.GetType('kcs_rcb_core.clsRCB_RebarNotes')
$rowSpacingMethod=$module.GetMethod('Draw_Rebar_Note_Ex_Get_Row_Spacing',$flags)
$getGroup=$noteService.GetMethod('Try_Move_Note_Ex_Get_Group',$flags)
foreach($pair in @(@('IM','I','M'),@('KK3','K','K3'))){
 $firstId='RCB_TOP_'+$pair[0]+'_NOTE_0_TEST_'+$pair[1]
 $secondId='RCB_TOP_'+$pair[0]+'_NOTE_0_TEST_'+$pair[2]
 $first=$drawNote.Invoke($null,[object[]]@('1','2%%c22',[kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,0),[kcs_common.clsSYS_TYPE+cSTR_Point]::new(100,400),$false,$true,$firstId,25,$true,[decimal]500,$polyline,$false,$markLayer))
 $caption=@($first | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingText' -and $_.hAlign.ToString() -ne 'Center'})[0]
 $spacing=$rowSpacingMethod.Invoke($null,[object[]]@((Native $caption),[decimal]25))
 foreach($rowOffset in @($spacing,([decimal]62.5),($spacing+100))){
  $second=$drawNote.Invoke($null,[object[]]@('2','2%%c22',[kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,-30),[kcs_common.clsSYS_TYPE+cSTR_Point]::new(100,400+$rowOffset),$false,$true,$secondId,25,$true,[decimal]500,$polyline,$false,$markLayer))
  $drawing=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new();$drawing.AddRange($first);$drawing.AddRange($second)
  $group=$getGroup.Invoke($null,[object[]]@($drawing,$firstId))
  if($rowOffset -eq $spacing+100){Check ($group.Count -eq $first.Count) 'Distant note remains independently draggable'}
  else{Check ($group.Count -eq $drawing.Count) 'I/M or K/K3 rows remain one draggable group'}
 }
}
# Multiple marks on one horizontal shelf use the new diameter as their centre spacing.
$multiple=[kcs_common.clsFunc_JSON]::JSON_Make_Copy($base)
$multiple.DrawingInfo.Stirrup.Main.Labels.Clear()
foreach($number in '9','11','12'){$multiple.DrawingInfo.Stirrup.Main.Labels.Add($number)}
$draw=$frame.Invoke($null,[object[]]@((Native $multiple),25,25,(Native $cfg),(Native $project.SectionNoteSettings)))
Verify-Marks $draw 'Several marks on one shelf'
$mainCircles=@($draw | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingCircle' -and $_.layer.ToString() -eq 'SOTHEP_CIRCLE' -and $_.indentify_data -ne $null -and $_.indentify_data.order_id -eq 1001} | Sort-Object {$_.center_point.X})
Check ($mainCircles.Count -eq 3) 'Three mark circles share stirrup shelf'
for($i=1;$i -lt $mainCircles.Count;$i++){
 $a=$mainCircles[$i-1];$b=$mainCircles[$i]
 Check ((Near $a.center_point.Y $b.center_point.Y) -and (Near ($b.center_point.X-$a.center_point.X) ($a.radius+$b.radius))) 'Horizontal mark spacing equals sum of radii'
}
Write-Output ('TOTAL PASS '+$script:checks)
