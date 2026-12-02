param([string]$BinDirectory,[string]$Mode='ODA')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $BinDirectory $name))}
$flags=[Reflection.BindingFlags]'Static,NonPublic,Public';$type=[kcs_sanhop_core.molFunc_BeamPerimeter]
$checks=[Collections.Generic.List[object]]::new()
function Check($name,[bool]$ok){if(-not $ok){throw "FAIL: $name"};$checks.Add([pscustomobject]@{Name=$name;Passed=$true})}
function Region($left,$bottom,$right,$top){
 $r=[kcs_sanhop_core.cSTR_VoidBoxPlacementRegion]::new();$r.Points=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Point]]::new()
 foreach($xy in @(@($left,$bottom),@($right,$bottom),@($right,$top),@($left,$top))){$r.Points.Add([kcs_common.clsSYS_TYPE+cSTR_Point]::new($xy[0],$xy[1]))};return $r
}
# Verify each endpoint independently, including mirrored and two-boundary openings.
foreach($case in 'RightBoundary','LeftBoundary','BothBoundaries','Internal','InvalidInteriorTail'){
 $left=7000;$right=9890;$start=500;$end=0
 switch($case){
  'LeftBoundary'{$left=110;$right=3000;$start=0;$end=500}
  'BothBoundaries'{$left=110;$right=9890;$start=0;$end=0}
  'Internal'{$left=3000;$right=7000;$start=500;$end=500}
  'InvalidInteriorTail'{$left=7000;$right=9700;$start=500;$end=500}
 }
 $envelopes=[Collections.Generic.List[kcs_sanhop_core.cSTR_VoidBoxPlacementRegion]]::new();$envelopes.Add((Region 0 0 10000 6000))
 $holes=[Collections.Generic.List[kcs_sanhop_core.cSTR_VoidBoxPlacementRegion]]::new();$holes.Add((Region ($left+110) 2110 ($right-110) 3890))
 $columns=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_XDATA_COLUMN]]::new()
 foreach($x in $left,$right){foreach($y in 1000,5000){$c=[kcs_common.clsSYS_TYPE+cSTR_XDATA_COLUMN]::new();$c.insertion_point=[kcs_common.clsSYS_TYPE+cSTR_Point]::new($x,$y);$columns.Add($c)}}
 $errors=[Collections.Generic.List[string]]::new();$states=[Collections.Generic.List[kcs_sanhop_core.cSTR_BeamExtension]]::new()
 $inputs=[Newtonsoft.Json.JsonConvert]::SerializeObject(@($envelopes,$holes,$columns))
 $beams=$type.GetMethod('Create_Perimeter_Beams',$flags).Invoke($null,[object[]]@($envelopes,$holes,$columns,$errors,$states))
 if($case-eq 'InvalidInteriorTail'){
  Check "$case / genuine out-of-floor tail is still rejected" ($beams.Count-eq 0 -and $errors.Count-gt 0 -and $errors[0]-like '*vượt biên*')
 }else{
  Check "$case / creation succeeds with two header states" ($errors.Count-eq 0 -and $states.Count-eq 2)
  Check "$case / only interior ends extend 500 mm" (@($states|Where-Object {$_.StartExtension-ne $start -or $_.EndExtension-ne $end -or $_.DrawStart.X-ne ($left-$start) -or $_.DrawEnd.X-ne ($right+$end)}).Count-eq 0)
 }
 Check "$case / source geometry untouched" ($inputs-eq [Newtonsoft.Json.JsonConvert]::SerializeObject(@($envelopes,$holes,$columns)))
}
$predicate=$type.GetMethod('Create_Perimeter_Beams_Ex_Is_Perimeter_Support',$flags)
foreach($case in 'Aligned','Reversed','BeyondEndpoint','ParallelOffset','CrossesPerpendicular','Diagonal'){
 $beam=[kcs_common.clsSYS_TYPE+cSTR_Model_Beam]::new();$beam.spoint=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,0);$beam.epoint=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,1000)
 $support=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(0,200,0,800);$point=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,500);$expected=$true
 switch($case){
  'Reversed'{$beam.spoint=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,1000);$beam.epoint=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,0)}
  'BeyondEndpoint'{$point.Y=1100;$expected=$false}
  'ParallelOffset'{$point.X=10;$support=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(10,200,10,800);$expected=$false}
  'CrossesPerpendicular'{$support=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(-500,500,500,500);$expected=$false}
  'Diagonal'{$beam.epoint.X=1000;$point.X=500;$support=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(200,200,800,800)}
 }
 $perimeter=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Model_Beam]]::new();$perimeter.Add($beam)
 $found=$predicate.Invoke($null,[object[]]@($point,$support,$perimeter))
 Check "Finite perimeter support / $case" ($found-eq $expected)
}
$coverage=$type.GetMethod('Create_Perimeter_Beams_Ex_Is_Covered',$flags)
foreach($case in 'Full','ReverseFull','PartialLeft','PartialRight','ExistingInsideCandidate','TouchOnly','Disjoint','Offset','Crossing','Empty'){
 $beam=[kcs_common.clsSYS_TYPE+cSTR_Model_Beam]::new();$beam.spoint=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(0,0);$beam.epoint=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(10000,0)
 $axis=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(2000,0,8000,0);$expected=$false
 switch($case){
  'Full'{$expected=$true}
  'ReverseFull'{$axis=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(8000,0,2000,0);$expected=$true}
  'PartialLeft'{$axis=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(-2000,0,4000,0)}
  'PartialRight'{$axis=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(6000,0,12000,0)}
  'ExistingInsideCandidate'{$axis=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(-2000,0,12000,0)}
  'TouchOnly'{$axis=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(10000,0,14000,0)}
  'Disjoint'{$axis=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(11000,0,14000,0)}
  'Offset'{$axis=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(2000,10,8000,10)}
  'Crossing'{$axis=[kcs_common.clsSYS_TYPE+cSTR_Line]::new(5000,-1000,5000,1000)}
 }
 $members=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Model_Beam]]::new();if($case-ne 'Empty'){$members.Add($beam)}
 Check "Full coverage / $case" ($coverage.Invoke($null,[object[]]@($axis,$members))-eq $expected)
}
# Exact decimal rectangle sweep, independent of the production join/coverage methods.
function Difference($beforeBeams,$afterBeams){
 $sets=@();foreach($members in @($beforeBeams,$afterBeams)){
  $rects=@();foreach($member in $members){$points=$member.Get_Regions();$xs=@($points|ForEach-Object {[decimal]$_.X}|Sort-Object -Unique);$ys=@($points|ForEach-Object {[decimal]$_.Y}|Sort-Object -Unique);if($xs.Count-ne 2 -or $ys.Count-ne 2){throw 'Nonrectangular fixture beam'};$rects+=,@($xs[0],$ys[0],$xs[1],$ys[1])};$sets+=,@($rects)
 }
 $all=@($sets[0])+@($sets[1]);$xs=@($all|ForEach-Object {$_[0];$_[2]}|Sort-Object -Unique);$ys=@($all|ForEach-Object {$_[1];$_[3]}|Sort-Object -Unique)
 $added=[decimal]0;$removed=[decimal]0;$cells=@()
 for($x=0;$x-lt $xs.Count-1;$x++){for($y=0;$y-lt $ys.Count-1;$y++){
  $cx=($xs[$x]+$xs[$x+1])/2;$cy=($ys[$y]+$ys[$y+1])/2;$covered=@($false,$false)
  for($set=0;$set-lt 2;$set++){foreach($r in $sets[$set]){if($cx-gt $r[0] -and $cx-lt $r[2] -and $cy-gt $r[1] -and $cy-lt $r[3]){$covered[$set]=$true;break}}}
  $area=($xs[$x+1]-$xs[$x])*($ys[$y+1]-$ys[$y])
  if($covered[0] -and -not $covered[1]){$removed+=$area}
  if($covered[1] -and -not $covered[0]){$added+=$area;$cells+=,@($xs[$x],$ys[$y],$xs[$x+1],$ys[$y+1])}
 }}
 return [pscustomobject]@{Added=$added;Removed=$removed;Cells=$cells}
}
$before=Get-Content -Raw (Join-Path $PSScriptRoot 'before.json')|ConvertFrom-Json;$after=Get-Content -Raw (Join-Path $PSScriptRoot "after-$Mode.json")|ConvertFrom-Json
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop')),[kcs_sanhop_core.cSTR_SanHopBuilding])
$toGeometry=[kcs_sanhop_core.molFunc_PlanGeometry].GetMethod('Convert_Plan_Points_To_Geometry',$flags);$actual=@()
foreach($new in $after){
 $key="$($new.Floor) merge=$($new.Merge)";$old=@($before|Where-Object {$_.Floor-eq $new.Floor -and $_.Merge-eq $new.Merge})[0]
 Check "$key / input and previous error status preserved" ($new.InputUnchanged -and ($new.Errors-join '; ')-eq ($old.Errors-join '; '))
 if($new.Count-eq 0){continue}
 $a=[Newtonsoft.Json.JsonConvert]::DeserializeObject($old.Beams,[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Model_Beam]])
 $b=[Newtonsoft.Json.JsonConvert]::DeserializeObject($new.Beams,[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Model_Beam]])
 $delta=Difference $a $b
 Check "$key / no existing beam footprint removed" ($delta.Removed-eq 0)
 $plan=@($building.Floors|Where-Object {$_.Name-eq $new.Floor})[0].Plan;$errors=[Collections.Generic.List[string]]::new();$source=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($plan.SourceObjects)
 $regions=$type.GetMethod('Get_Beam_Perimeters',$flags).Invoke($null,[object[]]@($source,$plan.BoundaryLayer,$plan.OpeningLayer,$plan.Columns,$errors))
 $holes=[kcs_sanhop_core.molFunc_PlanGeometry]::Recognize_Stair_Openings($source,$plan.BoundaryLayer,$plan.OpeningLayer,'',$regions,$errors)
 $origin=$regions[0].Points[0];$floorGeometry=[Windows.Media.Geometry]::Empty;$holeGeometry=[Windows.Media.Geometry]::Empty
 foreach($region in $regions){$g=$toGeometry.Invoke($null,[object[]]@($region.Points,$origin));$floorGeometry=[Windows.Media.Geometry]::Combine($floorGeometry,$g,[Windows.Media.GeometryCombineMode]::Union,$null,0.001,[Windows.Media.ToleranceType]::Absolute)}
 foreach($hole in $holes){$g=$toGeometry.Invoke($null,[object[]]@($hole.Points,$origin));$holeGeometry=[Windows.Media.Geometry]::Combine($holeGeometry,$g,[Windows.Media.GeometryCombineMode]::Union,$null,0.001,[Windows.Media.ToleranceType]::Absolute)}
 $outside=0.0;$intrusion=0.0
 foreach($cell in $delta.Cells){$g=[Windows.Media.RectangleGeometry]::new([Windows.Rect]::new(($cell[0]-$origin.X),($cell[1]-$origin.Y),($cell[2]-$cell[0]),($cell[3]-$cell[1])));$outside+=[Windows.Media.Geometry]::Combine($g,$floorGeometry,[Windows.Media.GeometryCombineMode]::Exclude,$null,0.001,[Windows.Media.ToleranceType]::Absolute).GetArea();$intrusion+=[Windows.Media.Geometry]::Combine($g,$holeGeometry,[Windows.Media.GeometryCombineMode]::Intersect,$null,0.001,[Windows.Media.ToleranceType]::Absolute).GetArea()}
 Check "$key / added material stays inside slab and outside openings" ($outside-lt 0.01 -and $intrusion-lt 0.01)
 $states=[Newtonsoft.Json.JsonConvert]::DeserializeObject($new.Extensions,[Collections.Generic.List[kcs_sanhop_core.cSTR_BeamExtension]])
 $valid=$true;foreach($state in $states){$member=@($b|Where-Object {$_.id-eq $state.BeamId})[0];if(-not [kcs_sanhop_core.molFunc_PlanEditing]::Beam_Extension_Matches($member,$state,$true)){$valid=$false};$lines=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Line]]::new();$lines.Add([kcs_common.clsSYS_TYPE+cSTR_Line]::new($state.BaseStart,$state.BaseEnd));$draw=[kcs_sanhop_core.molFunc_PlanEditing]::Extend_Beam_Route($lines,$state.StartExtension,$state.EndExtension,$errors);if($errors.Count-gt 0 -or -not $draw[0].Check_TrungNhau($member.Get_Line(),0.01)){$valid=$false}}
 Check "$key / extension IDs and baseline reconstruct the final beam" $valid
 if($new.Floor-eq 'Tum'){Check "$key / no geometry added without opening" ($delta.Added-eq 0)}else{
  $top=($holes[0].Points|Measure-Object -Property Y -Maximum).Maximum+110
  $headers=@($b|Where-Object {$_.spoint.Y-eq $top -and $_.epoint.Y-eq $top})
  Check "$key / one continuous top header across adjacent openings" ($headers.Count-eq 1)
 }
 if($new.Floor-eq 'Tầng 6'){
  $topHeader=@($b|Where-Object {$_.spoint.Y-eq -360664 -and $_.epoint.Y-eq -360664})[0]
  Check "$key / former 750 mm gap covered with correct outer endpoints" ($topHeader.spoint.X-eq 19153957 -and $topHeader.epoint.X-eq 19158407 -and $delta.Added-eq 165000)
  $ends=@($states|Where-Object {$_.BaseEnd.X-eq 19158407 -and $_.BaseEnd.Y-in -360664,-362604})
  Check "$key / right ends retain zero extension and interior ends 500 mm" ($ends.Count-eq 2 -and @($ends|Where-Object {$_.EndExtension-ne 0 -or $_.StartExtension-ne 500}).Count-eq 0)
 }
 $actual+=[pscustomobject]@{Floor=$new.Floor;Merge=$new.Merge;Before=$old.Count;After=$new.Count;AddedArea=$delta.Added;RemovedArea=$delta.Removed}
}
# Reorder the three adjacent opening inputs: no middle span may disappear.
$plan=@($building.Floors|Where-Object {$_.Name-eq 'Tầng 6'})[0].Plan;$source=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($plan.SourceObjects);$errors=[Collections.Generic.List[string]]::new()
$regions=$type.GetMethod('Get_Beam_Perimeters',$flags).Invoke($null,[object[]]@($source,$plan.BoundaryLayer,$plan.OpeningLayer,$plan.Columns,$errors));$holes=[kcs_sanhop_core.molFunc_PlanGeometry]::Recognize_Stair_Openings($source,$plan.BoundaryLayer,$plan.OpeningLayer,'',$regions,$errors)
foreach($order in @(@(0,1,2,3),@(0,2,1,3),@(1,0,2,3),@(1,2,0,3),@(2,0,1,3),@(2,1,0,3),@(0,2,3))){
 $ordered=[Collections.Generic.List[kcs_sanhop_core.cSTR_VoidBoxPlacementRegion]]::new();foreach($i in $order){$ordered.Add($holes[$i])};$states=[Collections.Generic.List[kcs_sanhop_core.cSTR_BeamExtension]]::new();$errors.Clear()
 $b=$type.GetMethod('Create_Perimeter_Beams',$flags).Invoke($null,[object[]]@($regions,$ordered,$plan.Columns,$errors,$states));$top=@($b|Where-Object {$_.spoint.Y-eq -360664 -and $_.epoint.Y-eq -360664}|Sort-Object {$_.spoint.X})
 if($order.Count-eq 4){Check "Opening order $($order-join ',') retains full header" ($errors.Count-eq 0 -and $top.Count-eq 1 -and $top[0].spoint.X-eq 19153957 -and $top[0].epoint.X-eq 19158407)}else{Check 'Absent middle opening is not replaced by arbitrary gap joining' ($errors.Count-eq 0 -and $top.Count-eq 2 -and $top[1].spoint.X-$top[0].epoint.X-eq 750)}
}
$actual|ConvertTo-Json -Depth 4|Set-Content (Join-Path $PSScriptRoot "areas-$Mode.json") -Encoding UTF8
# Batch command and single-floor entry points must agree after the correction.
$batch=[kcs_sanhop_core.molFunc_BeamArrangement].GetMethod('Recognize_All_Floor_Beams',$flags)
foreach($merge in $true,$false){
 $messages=[Collections.Generic.List[string]]::new();$results=$batch.Invoke($null,[object[]]@($building.Floors,$merge,$messages,$null))
 foreach($floor in $building.Floors){
  $single=@($after|Where-Object {$_.Floor-eq $floor.Name -and $_.Merge-eq $merge})[0]
  $ok=$results.ContainsKey($floor.Id)-eq ($single.Count-gt 0)
  if($single.Count-gt 0){$data=[Newtonsoft.Json.JsonConvert]::SerializeObject($results[$floor.Id].Beams);$ok=$ok -and [Newtonsoft.Json.Linq.JToken]::DeepEquals([Newtonsoft.Json.Linq.JToken]::Parse($data),[Newtonsoft.Json.Linq.JToken]::Parse($single.Beams))}
  Check "Batch merge=$merge matches single / $($floor.Name)" $ok
 }
}
[pscustomobject]@{Host=$Mode;Passed=$checks.Count;Checks=$checks}|ConvertTo-Json -Depth 5|Set-Content (Join-Path $PSScriptRoot "tests-$Mode.json") -Encoding UTF8
Write-Output "$Mode : $($checks.Count) checks passed"