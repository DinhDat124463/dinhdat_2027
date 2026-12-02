param([string]$BinDirectory,[string]$Phase='after',[switch]$Baseline)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $BinDirectory $name))}
$checks=[Collections.Generic.List[object]]::new();$metrics=[Collections.Generic.List[object]]::new()
function Check($name,[bool]$ok){$checks.Add([pscustomobject]@{Name=$name;Passed=$ok});if(-not $ok -and -not $Baseline){throw "FAIL: $name"}}
function New-Beams([int]$count,[double]$length,[double]$angle,[bool]$reverse=$false,[decimal]$offset=0){
 $beams=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Model_Beam]]::new()
 for($i=1;$i-le $count;$i++){
  $b=[kcs_common.clsSYS_TYPE+cSTR_Model_Beam]::new();$b.id=$i;$b.spoint=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(19143000,-340000);$b.epoint=$b.spoint.Copy([decimal]($length*[math]::Cos($angle)),[decimal]($length*[math]::Sin($angle)),0)
  if($reverse){$p=$b.spoint;$b.spoint=$b.epoint;$b.epoint=$p}
  $b.section.b=220;$b.section.h=260;$b.align_setting.Offset=$offset;$beams.Add($b)
 }
 return ,$beams
}
function Draw-Labels($beams,[int]$scale){
 $names=[Collections.Generic.Dictionary[int,string]]::new();foreach($b in $beams){$names.Add($b.id,'D-6 (22x26)')}
 return ,[kcs_sanhop_core.molFunc_PlanEditing]::Draw_Beam_Members($beams,0,$scale,$null,$names,$true,$null)
}
function Label-Metrics($scene,$beams){
 $rows=@()
 foreach($label in $scene){if($label -isnot [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText]){continue}
  $beam=@($beams|Where-Object {$_.id-eq $label.indentify_data.object_id})[0]
  $faces=$beam.Get_Baselines();$center=([kcs_common.clsSYS_TYPE+cSTR_Line]::new($faces[0].Get_MidPoint(),$faces[1].Get_MidPoint())).Get_MidPoint()
  $dx=[double]($label.insertPoint.X-$center.X);$dy=[double]($label.insertPoint.Y-$center.Y)
  $normal=-$dx*[math]::Sin($label.rotate)+$dy*[math]::Cos($label.rotate);$along=$dx*[math]::Cos($label.rotate)+$dy*[math]::Sin($label.rotate)
  $rows+=[pscustomobject]@{Id=$beam.id;Normal=$normal;Along=$along;Limit=($beam.section.b/2+$label.height);AlongLimit=[math]::Max(0,($beam.Get_Line().Get_L()-$label.Get_FormattedText().Width)/2);Label=$label}
 }
 return $rows
}
foreach($scale in 30,75,100){foreach($angle in 0,([math]::PI/2),([math]::PI*37/180)){
 foreach($reverse in $false,$true){
  $beams=New-Beams 3 100 $angle $reverse 325
  $saved=[Newtonsoft.Json.JsonConvert]::SerializeObject($beams);$scene=Draw-Labels $beams $scale;$rows=@(Label-Metrics $scene $beams)
  $key="Crowded scale=$scale angle=$angle reversed=$reverse"
  Check "$key / fixed perpendicular distance and retained IDs" ($rows.Count-eq 3 -and @($rows|Where-Object {[math]::Abs([math]::Abs($_.Normal)-$_.Limit)-gt 0.01 -or [math]::Abs($_.Along)-gt 0.01}).Count-eq 0)
  Check "$key / second label uses opposite edge" ($rows[0].Normal*$rows[1].Normal-lt 0)
  Check "$key / input unchanged" ($saved-eq [Newtonsoft.Json.JsonConvert]::SerializeObject($beams))
 }
}}
$beams=New-Beams 2 10000 0;$scene=Draw-Labels $beams 75;$rows=@(Label-Metrics $scene $beams)
Check 'Long beam slides along original edge before switching sides' ($rows[0].Normal*$rows[1].Normal-gt 0 -and [math]::Abs($rows[1].Along)-gt 1 -and [math]::Abs($rows[1].Along)-le $rows[1].AlongLimit+0.01)
Check 'Long beam labels no longer overlap' (-not $rows[0].Label.Get_Bounds().IntersectsWith($rows[1].Label.Get_Bounds()))
# Force both sides to be occupied, with a smaller obstruction on the opposite side.
$private=[kcs_sanhop_core.molFunc_PlanEditing].GetMethod('Draw_Beam_Members_Ex_Draw_Label',[Reflection.BindingFlags]'NonPublic,Static')
$beams=New-Beams 1 100 0;$probe=Draw-Labels $beams 75;$first=@(Label-Metrics $probe $beams)[0];$bounds=$first.Label.Get_Bounds();$previous=[Collections.Generic.List[Windows.Rect]]::new()
$previous.Add([Windows.Rect]::new(($bounds.X-500),($bounds.Y-500),($bounds.Width+1000),($bounds.Height+1000)))
$opposite=$bounds;$opposite.Offset(0,(-2*$first.Limit));$previous.Add([Windows.Rect]::new(($opposite.X+$opposite.Width/2-5),($opposite.Y+$opposite.Height/2-5),10,10))
$output=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new();$identity=[kcs_common.clsSYS_TYPE+cSTR_DrawingObject_IndentifyData]::new();$identity.object_id=1;$identity.object_type=[kcs_common.clsSYS_TYPE+ENUM_ElementType]::Beam
[void]$private.Invoke($null,[object[]]@($output,$beams[0],$identity,0,75,'D-6 (22x26)',$previous))
$row=@(Label-Metrics $output $beams)[0]
Check 'Crowded fallback picks less overlap while staying near its beam' ($row.Normal-lt 0 -and [math]::Abs([math]::Abs($row.Normal)-$row.Limit)-lt 0.01)
# Actual saved beams are kept, including duplicates: this verifies placement independently of recognition.
$doc=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop')))
foreach($floor in $doc['Floors']){
 if([string]$floor['Name']-notin 'Tầng 2','Tầng 3'){continue}
 $plan=[Newtonsoft.Json.JsonConvert]::DeserializeObject($floor['Plan'].ToString(),[kcs_sanhop_core.cSTR_SanHopProject]);$saved=[Newtonsoft.Json.JsonConvert]::SerializeObject($plan)
 $errors=[Collections.Generic.List[string]]::new();$names=[kcs_sanhop_core.molFunc_BeamNaming]::Get_Beam_Names($plan.Beams,$plan.Columns,'D',$errors)
 $scene=[kcs_sanhop_core.molFunc_PlanEditing]::Draw_Beam_Members($plan.Beams,0,75,$null,$names,$true,$null);$rows=@(Label-Metrics $scene $plan.Beams)
 $far=@($rows|Where-Object {[math]::Abs($_.Normal)-gt $_.Limit+0.01})
 Check "Saved $($floor['Name']) / all labels stay near beam" ($far.Count-eq 0 -and $rows.Count-eq $plan.Beams.Count)
 foreach($r in $rows){if([math]::Abs($r.Along)-gt $r.AlongLimit+0.01){Write-Output ("Along beam {0}: along {1}, limit {2}, normal {3}, angle {4}" -f $r.Id,$r.Along,$r.AlongLimit,$r.Normal,$r.Label.rotate)}}; Check "Saved $($floor['Name']) / labels stay within along-beam limit" (@($rows|Where-Object {[math]::Abs($_.Along)-gt $_.AlongLimit+0.01}).Count-eq 0)
 Check "Saved $($floor['Name']) / original data unchanged" ($saved-eq [Newtonsoft.Json.JsonConvert]::SerializeObject($plan))
 $metrics.Add([pscustomobject]@{Floor=[string]$floor['Name'];Beams=$plan.Beams.Count;FarLabels=$far.Count;MaxDistance=($rows|ForEach-Object {[math]::Abs($_.Normal)}|Measure-Object -Maximum).Maximum})
 if([string]$floor['Name']-eq 'Tầng 2'){
  $source=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($plan.SourceObjects)
  $columns=[kcs_sanhop_core.molFunc_SanHop]::Draw_Columns($plan.Columns,0);$scene=[kcs_sanhop_core.molFunc_SanHop]::Render_Plan($source,$scene,$columns)
  $view=[kcs_drawingvisual.ctrDrawingVisual]::new();$view.config_DrawingScale=75;$view.Measure([Windows.Size]::new(1600,900));$view.Arrange([Windows.Rect]::new(0,0,1600,900));$view.UpdateLayout();$view.Set_DrawingObjectData($scene);$view.Draw($true);$view.UpdateLayout()
  $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new(1600,900,96,96,[Windows.Media.PixelFormats]::Pbgra32);$bitmap.Render($view)
  $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new();$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap));$stream=[IO.File]::Create((Join-Path $PSScriptRoot "saved-floor2-$Phase.png"));try{$encoder.Save($stream)}finally{$stream.Dispose()}
 }
}
$report=[pscustomobject]@{Passed=@($checks|Where-Object {$_.Passed}).Count;Failed=@($checks|Where-Object {-not $_.Passed}).Count;Checks=$checks;Actual=$metrics}
$report|ConvertTo-Json -Depth 6|Set-Content (Join-Path $PSScriptRoot "labels-$Phase.json") -Encoding UTF8
$report|Select-Object Passed,Failed,Actual|ConvertTo-Json -Depth 5