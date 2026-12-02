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
$groups=[kcs_rcb_core.clsRCB_SectionLayout]::Collect($r.RenderedModel,$r.RenderedBars,$r.BeamRegions,[ref]$messages)
$group=$groups[0]
$group.DrawingInfo | ConvertTo-Json -Depth 12 | Set-Content -Encoding utf8 -LiteralPath (Join-Path $PSScriptRoot "section.json")
Write-Output ("Groups="+$groups.Count+" B="+$group.DrawingInfo.Section.B+" H="+$group.DrawingInfo.Section.H)
$cfg.Misc.UseCompactRBSSectionNotes=$true
$info=$group.DrawingInfo
function Set-Layer($layer,$mark,$fi) {
 $layer.IsEnabled=$true;$layer.Quantity=2;$layer.Diameter=$fi;$layer.Label=$mark
 $layer.Labels.Clear();$layer.Labels.Add($mark);$layer.TransverseCoordinates=$null;$layer.TransverseBars=$null
}
Set-Layer $info.Rebar.TopLayers[0] '3' 22
Set-Layer $info.Rebar.TopM '9' 16
Set-Layer $info.Rebar.TopLayers[1] '10' 16
Set-Layer $info.Rebar.TopLayers[2] '11' 16
$split=$info.Rebar.TopLayers[2]
$split.TransverseCoordinates=[Collections.Generic.List[decimal]]::new();$split.TransverseCoordinates.Add(-90);$split.TransverseCoordinates.Add(90)
$split.TransverseBars=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_BAR_INFO]]::new()
foreach($mark in '11','11A'){$bar=[kcs_common.clsSYS_TYPE+cSTR_BAR_INFO]::new();$bar.N=1;$bar.Fi=16;$bar.SH=$mark;$split.TransverseBars.Add($bar)}
$split.Label='11,11A';$split.Labels.Clear();$split.Labels.Add('11');$split.Labels.Add('11A')
$method=[kcs_rcb_core.clsRCB_RebarJoin].Assembly.GetType('kcs_rcb_core.molFunc_RCB_Section').GetMethod('Draw_Section_For_Frame',[Reflection.BindingFlags]'Static,NonPublic')
$draw=$method.Invoke($null,[object[]]@($group.PSObject.BaseObject,25,25,$cfg.PSObject.BaseObject,$p.SectionNoteSettings.PSObject.BaseObject))
$draw | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingText' -and $_.indentify_data -ne $null -and $_.indentify_data.order_id -ge 1007 -and $_.indentify_data.order_id -le 1010} | ForEach-Object {Write-Output ($_.text_string+' '+$_.insertPoint.X+','+$_.insertPoint.Y+' '+$_.hAlign+' group='+$_.indentify_data.object_part_id)}
$preview=[kcs_rcb_core.clsRCB_DrawingXData]::Create_Preview_Drawing($draw)
$bitmap=$null;$context=$null
if(![kcs_rcb_app.clsRCB_PlanCad]::Try_Prepare($preview,[ref]$bitmap,[ref]$context,$messages,$false)){throw ($messages -join ' ')}
$enc=[Windows.Media.Imaging.PngBitmapEncoder]::new();$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
$file=[IO.File]::Create((Join-Path $PSScriptRoot 'after.png'));try{$enc.Save($file)}finally{$file.Dispose()}

function Check([bool]$ok,[string]$label){if(!$ok){throw $label};Write-Output ("PASS "+$label)}
function Verify($drawing,$splitRole,$otherRole,$label){
 $notes=@($drawing | Where-Object {$_.indentify_data -ne $null -and $_.indentify_data.order_id -in @((1000+$splitRole),(1000+$otherRole))})
 $groups=@($notes | Group-Object {$_.indentify_data.object_part_id})
 Check ($groups.Count -eq 3) "$label three separate note groups"
 foreach($entry in $groups) {
  $circle=@($entry.Group | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingCircle'})[0]
  $content=@($entry.Group | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingText' -and $_.text_string.Contains('%%c')})[0]

  $targets=@($entry.Group | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingPolyline' -and $_.points.Count -eq 2 -and [math]::Abs($_.points[0].X) -le $width*$scale/50 -and $_.points[0].Y -le 0 -and $_.points[0].Y -ge -500*$scale/25} | ForEach-Object {$_.points[0]})
  $role=[int]$entry.Group[0].indentify_data.order_id-1000
  $expectedCount=1
  if($role -eq $otherRole){$expectedCount=2}
  Check ($targets.Count -eq $expectedCount -and $content.text_string -eq ($expectedCount.ToString()+'%%c16')) "$label quantities and leader targets match"
  if($role -eq $splitRole){
   $mark=@($entry.Group | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingText' -and $_.layer.ToString() -eq 'SOTHEP_TEXT'})[0].text_string
   if($mark -eq '11'){Check ($targets[0].X -lt 0) "$label 11 points to left source bar"}
   if($mark -eq '11A'){Check ($targets[0].X -gt 0) "$label 11A points to right source bar"}
  }

  if($circle.center_point.X -gt 0) {
   Check ($content.hAlign.ToString() -eq 'Right' -and $content.insertPoint.X -lt $circle.center_point.X-$circle.radius) "$label right note text inside circle column"
  } else {
   Check ($content.hAlign.ToString() -eq 'Left' -and $content.insertPoint.X -gt $circle.center_point.X+$circle.radius) "$label left note text inside circle column"
  }
 }
 $getBounds=[kcs_rcb_core.clsRCB_RebarJoin].Assembly.GetType('kcs_rcb_core.clsRCB_RebarNotes').GetMethod('Get_Note_Bounds',[Reflection.BindingFlags]'Static,Public,NonPublic')
 for($i=0;$i -lt $groups.Count;$i++) {
  foreach($a in $groups[$i].Group) {
   if($a.GetType().Name -eq 'cSTR_DrawingCircle') {$ga=[Windows.Media.EllipseGeometry]::new([Windows.Point]::new($a.center_point.X,$a.center_point.Y),[double]$a.radius-0.001,[double]$a.radius-0.001)}
   elseif($a.GetType().Name -eq 'cSTR_DrawingText') {$rect=$getBounds.Invoke($null,[object[]]@($a.PSObject.BaseObject));$rect.Inflate(-0.001,-0.001);$ga=[Windows.Media.RectangleGeometry]::new($rect)} else {continue}
   for($k=$i+1;$k -lt $groups.Count;$k++){
    foreach($b in $groups[$k].Group) {
     if($b.GetType().Name -eq 'cSTR_DrawingCircle') {$gb=[Windows.Media.EllipseGeometry]::new([Windows.Point]::new($b.center_point.X,$b.center_point.Y),[double]$b.radius-0.001,[double]$b.radius-0.001)}
     elseif($b.GetType().Name -eq 'cSTR_DrawingText') {$rect=$getBounds.Invoke($null,[object[]]@($b.PSObject.BaseObject));$rect.Inflate(-0.001,-0.001);$gb=[Windows.Media.RectangleGeometry]::new($rect)} else {continue}
     $intersection=[Windows.Media.Geometry]::Combine($ga,$gb,[Windows.Media.GeometryCombineMode]::Intersect,$null)
     Check ($intersection.GetArea() -lt 0.00001) "$label independent glyph collision check"
    }
   }
  }
 }
}
$base=[kcs_common.clsFunc_JSON]::JSON_Make_Copy($group)
foreach($compact in @($true,$false)) {
 foreach($atTop in @($true,$false)){
  foreach($width in 300,600){
   foreach($scale in 25,50) {
    $candidate=[kcs_common.clsFunc_JSON]::JSON_Make_Copy($base)
    $candidate.DrawingInfo.Section.B=$width
    $cfg.Misc.UseCompactRBSSectionNotes=$compact
    $splitRole=9;$otherRole=7
    if(!$atTop){
     $candidate.DrawingInfo.Rebar.BottomLayers[1]=[kcs_common.clsFunc_JSON]::JSON_Make_Copy($base.DrawingInfo.Rebar.TopLayers[1])
     $candidate.DrawingInfo.Rebar.BottomLayers[2]=[kcs_common.clsFunc_JSON]::JSON_Make_Copy($base.DrawingInfo.Rebar.TopLayers[2])
     $candidate.DrawingInfo.Rebar.TopLayers[1].IsEnabled=$false
     $candidate.DrawingInfo.Rebar.TopLayers[2].IsEnabled=$false
     $splitRole=10;$otherRole=8
    }
    $draw=$method.Invoke($null,[object[]]@($candidate.PSObject.BaseObject,$scale,$scale,$cfg.PSObject.BaseObject,$p.SectionNoteSettings.PSObject.BaseObject))
    Verify $draw $splitRole $otherRole "Compact=$compact Top=$atTop B=$width 1:$scale"
   }
  }
 }
}
