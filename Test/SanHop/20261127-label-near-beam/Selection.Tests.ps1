param([string]$Mode='ODA',[string]$BinDirectory)
$ErrorActionPreference='Stop'
$bin=$BinDirectory
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))}
$results=[Collections.Generic.List[object]]::new()
function Check([string]$name,[bool]$ok){if(-not $ok){throw "FAIL: $name"};$results.Add([pscustomobject]@{Name=$name;Passed=$true})}
$beams=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Model_Beam]]::new()
$rows=@(@(1,0,0,4000,0),@(2,6000,0,6000,4000),@(3,9000,0,12000,3000))
foreach($r in $rows){$b=[kcs_common.clsSYS_TYPE+cSTR_Model_Beam]::new();$b.id=$r[0];$b.spoint=[kcs_common.clsSYS_TYPE+cSTR_Point]::new($r[1],$r[2]);$b.epoint=[kcs_common.clsSYS_TYPE+cSTR_Point]::new($r[3],$r[4]);$b.section.b=220;$b.section.h=260;$beams.Add($b)}
$names=[Collections.Generic.Dictionary[int,string]]::new();foreach($b in $beams){$names.Add($b.id,'D-6 (22x26)')}
$before=[Newtonsoft.Json.JsonConvert]::SerializeObject($beams)
$drawing=[kcs_sanhop_core.molFunc_PlanEditing]::Draw_Beam_Members($beams,0,75,$null,$names,$true,$null)
$labels=@($drawing|Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText]})
$vp=[kcs_drawingvisual.KCS_Viewport2D]::new();$vp.ScreenWidth=1600;$vp.ScreenHeight=1000;$vp.DrawingScale=75
function Click-Label($label,$objects){$bounds=$label.Get_Bounds();$world=[Windows.Point]::new(($bounds.Left+$bounds.Width/2),($bounds.Top+$bounds.Height/2));$screen=$vp.WorldToScreen($world);return ,[kcs_sanhop_core.molFunc_PlanSelection]::Select_Plan_Objects($screen,$screen,$vp,$objects)}
$clicks=@()
foreach($zoom in 0.08,0.4){
 $vp.Scale=$zoom;$vp.CenterX=1735;$vp.CenterY=-812
 foreach($label in $labels){$hit=Click-Label $label $drawing;Check "Label click at zoom $zoom selects its beam ID $($label.indentify_data.object_id)" ($hit.Count-eq 1 -and $hit[0].object_id-eq $label.indentify_data.object_id);if($zoom-eq 0.4){$clicks+=,$hit}}
}
$first=$labels[0];$bounds=$first.Get_Bounds()
$p1=$vp.WorldToScreen([Windows.Point]::new(($bounds.Left-20),($bounds.Top-20)))
$p2=$vp.WorldToScreen([Windows.Point]::new(($bounds.Right+20),($bounds.Bottom+20)))
$window=[kcs_sanhop_core.molFunc_PlanSelection]::Select_Plan_Objects($p1,$p2,$vp,$drawing)
Check 'Window around label alone selects beam' ($window.Count-eq 1 -and $window[0].object_id-eq $first.indentify_data.object_id)
$cross=[kcs_sanhop_core.molFunc_PlanSelection]::Select_Plan_Objects($p2,$p1,$vp,$drawing)
Check 'Crossing window over label selects beam' ($cross.Count-eq 1 -and $cross[0].object_id-eq $first.indentify_data.object_id)
$combined=[kcs_sanhop_core.molFunc_PlanSelection]::Merge_Plan_Selection($clicks[0],$clicks[1],$true)
Check 'Shift adds another beam with the same name' ($combined.Count-eq 2)
$removed=[kcs_sanhop_core.molFunc_PlanSelection]::Merge_Plan_Selection($combined,$clicks[0],$true)
Check 'Shift removes correct beam by ID' ($removed.Count-eq 1 -and $removed[0].object_id-eq $clicks[1][0].object_id)
$p1=$vp.WorldToScreen([Windows.Point]::new(-1500,-1500));$p2=$vp.WorldToScreen([Windows.Point]::new(4500,1500))
$full=[kcs_sanhop_core.molFunc_PlanSelection]::Select_Plan_Objects($p1,$p2,$vp,$drawing)
Check 'Window containing beam edges, body and label returns one ID' ($full.Count-eq 1 -and $full[0].object_id-eq 1)
$selected=[kcs_sanhop_core.molFunc_PlanEditing]::Draw_Beam_Members($beams,1,75,$null,$names,$true,$null)
$colored=@($selected|Where-Object {($_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText] -or $_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingLine]) -and $_.indentify_data.object_id-eq 1})
Check 'Selected label and beam edges share highlight' (@($colored|Where-Object {$_.stroke_color-ne [kcs_common.clsSYS_TYPE+ENUM_Color]::Magenta}).Count-eq 0)
$hidden=[kcs_sanhop_core.molFunc_PlanEditing]::Draw_Beam_Members($beams,0,75,$null,$names,$false,$null)
Check 'Hidden labels create no selectable text' (@($hidden|Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText]}).Count-eq 0)
Check 'Selection and rendering preserve beam data' ($before-eq [Newtonsoft.Json.JsonConvert]::SerializeObject($beams))
# A label can be moved outside its member and overlap a different member's hit region.
$other=[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolygon]::new()
$other.points=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Point]]::new()
foreach($xy in @(@(($bounds.Left-5),($bounds.Top-5)),@(($bounds.Right+5),($bounds.Top-5)),@(($bounds.Right+5),($bounds.Bottom+5)),@(($bounds.Left-5),($bounds.Bottom+5)))){$other.points.Add([kcs_common.clsSYS_TYPE+cSTR_Point]::new($xy[0],$xy[1]))}
$other.is_ForSelectObject=$true;$other.indentify_data=[kcs_common.clsSYS_TYPE+cSTR_DrawingObject_IndentifyData]::new();$other.indentify_data.object_id=999;$other.indentify_data.object_type=[kcs_common.clsSYS_TYPE+ENUM_ElementType]::Beam;$other.indentify_data.order_id=20
$drawing.Insert(0,$other)
$overlap=Click-Label $first $drawing
Check 'Click label over another beam chooses the labelled beam' ($overlap.Count-eq 1 -and $overlap[0].object_id-eq $first.indentify_data.object_id)
[pscustomobject]@{Host=$Mode;Passed=$results.Count;Cases=$results}|ConvertTo-Json -Depth 5|Set-Content (Join-Path $PSScriptRoot "selection-$Mode.json") -Encoding UTF8
Get-Content -Raw (Join-Path $PSScriptRoot "selection-$Mode.json")