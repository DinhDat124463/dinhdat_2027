$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Data
$bin=Join-Path $PSScriptRoot 'bin'
foreach($name in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_rccd_common.dll','kcs_drawingvisual.dll','kcs_common_wpf.dll','kcs_common_wpf_v2.dll','kcs_rcb_core.dll','kcs_rccd_core.dll'){
 [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))
}
function Assert($value,$message){if(-not $value){throw $message}}
function Check-Tags($objects,$description){
 $circles=@($objects | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingCircle' -and $_.layer.ToString() -eq 'SOTHEP_CIRCLE'})
 $labels=@($objects | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingText' -and $_.layer.ToString() -eq 'SOTHEP_TEXT'})
 Assert ($circles.Count -gt 0) "No marks: $description"
 foreach($circle in $circles){
  $label=@($labels | Where-Object {[Math]::Abs($_.insertPoint.X-$circle.center_point.X) -lt 0.001 -and [Math]::Abs($_.insertPoint.Y-$circle.center_point.Y) -lt 0.001}) | Select-Object -First 1
  Assert ($null -ne $label) "Missing centered label: $description"
  Assert ([Math]::Abs(2*$circle.radius-$label.height) -lt 0.001) "Diameter mismatch: $description"
  Assert ($label.hAlign.ToString() -eq 'Center' -and $label.vAlign.ToString() -eq 'Middle') "Alignment mismatch: $description"
 }
 return $circles.Count
}
$store=[kcs_rccd_core.clsRccdProjectFile]::new()
$project=$null
Assert ($store.Load_Project('D:\dinhdat_2027\Test\RCCd\EndAnchor2027\old-format.rccd26',[ref]$project)) ($store.msg_error -join '; ')
$project.title_block=$null
$service=[kcs_rccd_core.clsRccdDrawingService]::new()
$total=0
foreach($height in 1.5,2.5,4){
 foreach($scale in 25,40,50){
  $project.general_settings.text_height_mm=[decimal]$height
  $config=$project.drawing_config;$config.Scale_Ele=$scale;$project.drawing_config=$config
  $details=$service.Build_Preview_Details($project)
  Assert ($null -ne $details -and $service.msg_error.Count -eq 0) ($service.msg_error -join '; ')
  foreach($column in $details.Values){
   foreach($cell in $column){
    $total+=Check-Tags $cell.Elevation_Objects "detail elevation $height/$scale"
    $total+=Check-Tags $cell.Section_Objects "detail section $height/$scale"
   }
  }
  $pages=$service.Build_Drawing_Pages($project)
  Assert ($null -ne $pages -and $service.msg_error.Count -eq 0) ($service.msg_error -join '; ')
  foreach($page in $pages){$total+=Check-Tags $page "dossier $height/$scale"}
  "PASS: D=h and centered labels, detail + dossier, text=$height mm, scale=1:$scale"
 }
}
foreach($height in 37.5,62.5,100){
 foreach($rot in 0,([Math]::PI/2)){
  $tags=[kcs_rccd_core.clsRccdCadAnnotations]::Build_Tag(0,0,'S1',$rot,$height)
  [void](Check-Tags $tags 'standalone tag')
 }
 foreach($direction in -1,1){
  $notes=[kcs_rccd_core.clsRccdCadAnnotations]::Build_Steel_Notes_Y('S1','D6',0,0,($direction*500),$false,$height)
  $line=@($notes | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingLine'})[0]
  Assert ([Math]::Abs([Math]::Abs($line.start_point.Y)-$height/2) -lt 0.001) 'Vertical leader misses circle'
 }
 $notes=[kcs_rccd_core.clsRccdCadAnnotations]::Build_Steel_Notes_X('1','D16',0,500,0,$false,$height)
 $line=@($notes | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingLine'})[0]
 Assert ([Math]::Abs($line.start_point.X-$height/2) -lt 0.001) 'Horizontal leader misses circle'
}
"PASS: $total generated circles checked; horizontal/vertical leaders touch circle edges."