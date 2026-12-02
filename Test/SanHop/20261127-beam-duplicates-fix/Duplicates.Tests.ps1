param([string]$Mode='ODA',[string]$BinDirectory)
$ErrorActionPreference='Stop'
$bin=$BinDirectory;if([string]::IsNullOrWhiteSpace($bin)){$bin=Join-Path $PSScriptRoot "$Mode\bin"}
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))}
$flags=[Reflection.BindingFlags]'Static,NonPublic,Public'
$remove=[kcs_sanhop_core.molFunc_BeamPerimeter].GetMethod('Create_Perimeter_Beams_Ex_Merge_Shared_Beams',$flags)
$clip=[kcs_sanhop_core.molFunc_BeamArrangement].GetMethod('Arrange_Beams_Ex_Exclude_Openings',$flags)
$toGeometry=[kcs_sanhop_core.molFunc_PlanGeometry].GetMethod('Convert_Plan_Points_To_Geometry',$flags)
$checks=[Collections.Generic.List[object]]::new()
function Check([string]$name,[bool]$ok){if(-not $ok){throw "FAIL: $name"};$checks.Add([pscustomobject]@{Name=$name;Passed=$true})}
function New-Beam([decimal]$x1=0,[decimal]$y1=0,[decimal]$x2=10000,[decimal]$y2=0){$b=[kcs_common.clsSYS_TYPE+cSTR_Model_Beam]::new();$b.spoint=[kcs_common.clsSYS_TYPE+cSTR_Point]::new($x1,$y1);$b.epoint=[kcs_common.clsSYS_TYPE+cSTR_Point]::new($x2,$y2);$b.section.b=220;$b.section.h=260;return $b}
function Beam-List($items){$list=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Model_Beam]]::new();foreach($b in $items){$list.Add($b)};return ,$list}
foreach($case in 'Exact','Reversed','Contained','Adjacent','Partial','DifferentHeight','DifferentWidth','DifferentLevel','DifferentDy','DifferentZ','DifferentOffset'){
 $a=New-Beam;$b=New-Beam;$expected=2
 switch($case){
  'Exact'{$expected=1}
  'Reversed'{$b=New-Beam 10000 0 0 0;$expected=1}
  'Contained'{$b=New-Beam 1000 0 9000 0;$expected=1}
  'Adjacent'{$b=New-Beam 10000 0 15000 0}
  'Partial'{$b=New-Beam 9000 0 15000 0;$expected=1}
  'DifferentHeight'{$b.section.h=400}
  'DifferentWidth'{$b.section.b=300}
  'DifferentLevel'{$b.level_id=2}
  'DifferentDy'{$b.dy=200}
  'DifferentZ'{$b.spoint.Z=100;$b.epoint.Z=100}
  'DifferentOffset'{$b.align_setting.Offset=30}
 }
 $list=Beam-List @($a,$b)
 $states=[Collections.Generic.List[kcs_sanhop_core.cSTR_BeamExtension]]::new();[void]$remove.Invoke($null,[object[]]@($list,$states))
 Check "Shared beam normalization / $case" ($list.Count-eq $expected)
}
# Two overlapping headers retain the two outer supports and their 500 mm tails.
foreach($reverse in $false,$true){
 $first=New-Beam -500 0 4500 0
 $last=New-Beam 3500 0 8500 0
 $lastBase=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(4000,0,8000,0)
 if($reverse){$last=New-Beam 8500 0 3500 0;$lastBase=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(8000,0,4000,0)}
 $states=[Collections.Generic.List[kcs_sanhop_core.cSTR_BeamExtension]]::new()
 $states.Add([kcs_sanhop_core.molFunc_PlanEditing]::Create_Beam_Extension($first,[kcs_common.clsSYS_TYPE+cSTR_Line]::new(0,0,4000,0),500,500))
 $states.Add([kcs_sanhop_core.molFunc_PlanEditing]::Create_Beam_Extension($last,$lastBase,500,500))
 $list=Beam-List @($first,$last)
 [void]$remove.Invoke($null,[object[]]@($list,$states))
 Check "Merged header retains outer supports and 500 mm tails / reversed=$reverse" ($list.Count-eq 1 -and $states.Count-eq 1 -and $list[0].spoint.X-eq -500 -and $list[0].epoint.X-eq 8500 -and $states[0].BaseStart.X-eq 0 -and $states[0].BaseEnd.X-eq 8000 -and $states[0].StartExtension-eq 500 -and $states[0].EndExtension-eq 500)
}
$hole=[kcs_sanhop_core.cSTR_VoidBoxPlacementRegion]::new()
$hole.Points=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Point]]::new()
foreach($p in @(@(2000,-100),@(4000,-100),@(4000,100),@(2000,100))){$hole.Points.Add([kcs_common.clsSYS_TYPE+cSTR_Point]::new($p[0],$p[1]))}
$holes=[Collections.Generic.List[kcs_sanhop_core.cSTR_VoidBoxPlacementRegion]]::new();$holes.Add($hole)
foreach($case in 'Through','OnEdge','OnEdgeReversed','Outside','TouchesCorner'){
 $b=New-Beam;$expected=2;$length=8000
 switch($case){
  'OnEdge'{$b=New-Beam 0 100 10000 100;$expected=1;$length=10000}
  'OnEdgeReversed'{$b=New-Beam 10000 100 0 100;$expected=1;$length=10000}
  'Outside'{$b=New-Beam 0 200 10000 200;$expected=1;$length=10000}
  'TouchesCorner'{$b=New-Beam 0 100 2000 100;$expected=1;$length=2000}
 }
 $inputBeams=Beam-List @($b);$beforeBeam=[Newtonsoft.Json.JsonConvert]::SerializeObject($inputBeams)
 $out=$clip.Invoke($null,[object[]]@($inputBeams,$holes))
 $total=($out|ForEach-Object {$_.Get_Line().Get_L()}|Measure-Object -Sum).Sum
 Check "Opening clipping / $case" ($out.Count-eq $expected -and [math]::Abs($total-$length)-lt 0.001 -and $beforeBeam-eq [Newtonsoft.Json.JsonConvert]::SerializeObject($inputBeams))
}
function Geometry-Of($beams,$origin){
 $g=[Windows.Media.Geometry]::Empty
 foreach($b in $beams){$part=$toGeometry.Invoke($null,[object[]]@($b.Get_Regions(),$origin));$g=[Windows.Media.Geometry]::Combine($g,$part,[Windows.Media.GeometryCombineMode]::Union,$null,0.001,[Windows.Media.ToleranceType]::Absolute)}
 return $g
}
# Independent exact decimal sweep for the axis-aligned rectangular fixture beams.
# WPF Geometry.Combine accumulates float rounding when unions use different segmentations.
function Rectangle-Difference($beforeBeams,$afterBeams){
 $rectSets=@()
 foreach($members in @($beforeBeams,$afterBeams)){
  $rects=@()
  foreach($member in $members){
   $points=@($member.Get_Regions());$xs=@($points|ForEach-Object {[decimal]$_.X}|Sort-Object -Unique);$ys=@($points|ForEach-Object {[decimal]$_.Y}|Sort-Object -Unique)
   if($xs.Count-ne 2 -or $ys.Count-ne 2){throw 'Fixture is not an axis-aligned rectangle'}
   $rects+=,@($xs[0],$ys[0],$xs[1],$ys[1])
  }
  $rectSets+=,@($rects)
 }
 $all=@($rectSets[0])+@($rectSets[1]);$xs=@($all|ForEach-Object {$_[0];$_[2]}|Sort-Object -Unique);$ys=@($all|ForEach-Object {$_[1];$_[3]}|Sort-Object -Unique)
 $area=[decimal]0
 for($x=0;$x-lt $xs.Count-1;$x++){for($y=0;$y-lt $ys.Count-1;$y++){
  $cx=($xs[$x]+$xs[$x+1])/2;$cy=($ys[$y]+$ys[$y+1])/2;$covered=@($false,$false)
  for($set=0;$set-lt 2;$set++){foreach($r in $rectSets[$set]){if($cx-gt $r[0] -and $cx-lt $r[2] -and $cy-gt $r[1] -and $cy-lt $r[3]){$covered[$set]=$true;break}}}
  if($covered[0]-ne $covered[1]){$area+=($xs[$x+1]-$xs[$x])*($ys[$y+1]-$ys[$y])}
 }}
 return $area
}
$before=Get-Content -Raw (Join-Path $PSScriptRoot 'before.json')|ConvertFrom-Json
$after=Get-Content -Raw (Join-Path $PSScriptRoot "after-$Mode.json")|ConvertFrom-Json
$summary=@()
for($i=0;$i-lt $before.Count;$i++){
 $old=$before[$i];$new=$after[$i];$key="$($new.File) / $($new.Floor) / merge=$($new.Merge)"
 $a=[Newtonsoft.Json.JsonConvert]::DeserializeObject($old.Beams,[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Model_Beam]])
 $b=[Newtonsoft.Json.JsonConvert]::DeserializeObject($new.Beams,[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Model_Beam]])
 $origin=$a[0].spoint
 
 $difference=Rectangle-Difference $a $b
 Check "$key / same physical footprint" ($difference-lt 0.01)
 $overlaps=0;$joinErrors=[Collections.Generic.List[string]]::new()
 for($x=0;$x-lt $b.Count;$x++){for($y=$x+1;$y-lt $b.Count;$y++){
  $joined=[kcs_sanhop_core.molFunc_BeamJoin]::Join_Beams($b[$x],$b[$y],$joinErrors)
  if($null-eq $joined){continue}
  $gx=$toGeometry.Invoke($null,[object[]]@($b[$x].Get_Regions(),$origin));$gy=$toGeometry.Invoke($null,[object[]]@($b[$y].Get_Regions(),$origin))
  $area=[Windows.Media.Geometry]::Combine($gx,$gy,[Windows.Media.GeometryCombineMode]::Intersect,$null,0.001,[Windows.Media.ToleranceType]::Absolute).GetArea()
  if($area-gt 0.01){$overlaps++;Write-Output ("Overlap IDs {0}/{1}, area {2}, axes {3},{4}->{5},{6} and {7},{8}->{9},{10}" -f $b[$x].id,$b[$y].id,$area,$b[$x].spoint.X,$b[$x].spoint.Y,$b[$x].epoint.X,$b[$x].epoint.Y,$b[$y].spoint.X,$b[$y].spoint.Y,$b[$y].epoint.X,$b[$y].epoint.Y)}
 }}
 Check "$key / no repeated compatible beam footprint" ($overlaps-eq 0)
 $oldExt=[Newtonsoft.Json.JsonConvert]::DeserializeObject($old.Extensions,[Collections.Generic.List[kcs_sanhop_core.cSTR_BeamExtension]]);$newExt=[Newtonsoft.Json.JsonConvert]::DeserializeObject($new.Extensions,[Collections.Generic.List[kcs_sanhop_core.cSTR_BeamExtension]])
 $validExtensions=$true
 foreach($state in $newExt){
  $member=@($b|Where-Object {$_.id-eq $state.BeamId})[0]
  if($null-eq $member){$validExtensions=$false;continue}
  $typedState=[Newtonsoft.Json.JsonConvert]::DeserializeObject(($state|ConvertTo-Json -Depth 6),[kcs_sanhop_core.cSTR_BeamExtension])
  if(-not [kcs_sanhop_core.molFunc_PlanEditing]::Beam_Extension_Matches($member,$typedState,$true)){$validExtensions=$false}
  $base=[kcs_common.clsSYS_TYPE+cSTR_Line]::new($typedState.BaseStart,$typedState.BaseEnd)
  $baseLines=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Line]]::new();$baseLines.Add($base)
  $rebuildErrors=[Collections.Generic.List[string]]::new()
  $rebuilt=[kcs_sanhop_core.molFunc_PlanEditing]::Extend_Beam_Route($baseLines,$typedState.StartExtension,$typedState.EndExtension,$rebuildErrors)
  if($rebuildErrors.Count-gt 0 -or $rebuilt.Count-ne 1 -or -not $rebuilt[0].Check_TrungNhau($member.Get_Line(),0.01)){$validExtensions=$false}
 }
 foreach($state in $oldExt){
  $oldDraw=[kcs_common.clsSYS_TYPE+cSTR_Line]::new($state.DrawStart.X,$state.DrawStart.Y,$state.DrawEnd.X,$state.DrawEnd.Y)
  $covered=$false
  foreach($updated in $newExt){
   $line=[kcs_common.clsSYS_TYPE+cSTR_Line]::new($updated.DrawStart.X,$updated.DrawStart.Y,$updated.DrawEnd.X,$updated.DrawEnd.Y)
   if($line.Check_SongSong($oldDraw) -and [math]::Abs($line.Khoang_Cach_2Line($oldDraw)) -lt 0.001 -and $line.Check_ChuaPointSongSong($oldDraw.Get_P1()) -and $line.Check_ChuaPointSongSong($oldDraw.Get_P2())){$covered=$true}
  }
  if(-not $covered){$validExtensions=$false}
 }
 Check "$key / extension IDs, coverage and reconstructed length valid" $validExtensions
 Check "$key / no errors or source changes" ($new.Error.Count-eq 0 -and $new.SourceUnchanged -and $new.ColumnsUnchanged)
 $summary+=[pscustomobject]@{Case=$key;Before=$old.Count;After=$new.Count;FootprintDifference=$difference;Overlaps=$overlaps;Extensions=$newExt.Count}
}
[pscustomobject]@{Host=$Mode;Passed=$checks.Count;Checks=$checks;Actual=$summary}|ConvertTo-Json -Depth 6|Set-Content (Join-Path $PSScriptRoot "tests-$Mode.json") -Encoding UTF8
[pscustomobject]@{Passed=$checks.Count;Actual=$summary}|ConvertTo-Json -Depth 5