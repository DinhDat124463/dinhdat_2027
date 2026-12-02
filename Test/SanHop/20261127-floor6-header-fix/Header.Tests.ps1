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
$before=Get-Content -Raw (Join-Path $PSScriptRoot 'before.json')|ConvertFrom-Json
$after=Get-Content -Raw (Join-Path $PSScriptRoot "after-$Mode.json")|ConvertFrom-Json
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop')),[kcs_sanhop_core.cSTR_SanHopBuilding])
$toGeometry=[kcs_sanhop_core.molFunc_PlanGeometry].GetMethod('Convert_Plan_Points_To_Geometry',$flags)
foreach($new in $after){
 $key="$($new.Floor) merge=$($new.Merge)";$old=@($before|Where-Object {$_.Floor-eq $new.Floor -and $_.Merge-eq $new.Merge})[0]
 Check "$key / input unchanged" $new.InputUnchanged
 if($old.Count-gt 0){
  $same=$new.Errors.Count-eq 0
  foreach($field in 'Beams','Extensions','Openings'){$same=$same -and [Newtonsoft.Json.Linq.JToken]::DeepEquals([Newtonsoft.Json.Linq.JToken]::Parse($old.$field),[Newtonsoft.Json.Linq.JToken]::Parse($new.$field))}
  Check "$key / previous successful output unchanged" $same
 }
 if($new.Floor-notin 'Tầng 6','Tầng mái'){continue}
 Check "$key / recognition now succeeds" ($new.Count-gt 0 -and $new.Errors.Count-eq 0)
 $plan=@($building.Floors|Where-Object {$_.Name-eq $new.Floor})[0].Plan
 $source=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($plan.SourceObjects);$errors=[Collections.Generic.List[string]]::new()
 $regions=$type.GetMethod('Get_Beam_Perimeters',$flags).Invoke($null,[object[]]@($source,$plan.BoundaryLayer,$plan.OpeningLayer,$plan.Columns,$errors))
 $beams=[Newtonsoft.Json.JsonConvert]::DeserializeObject($new.Beams,[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Model_Beam]])
 $states=[Newtonsoft.Json.JsonConvert]::DeserializeObject($new.Extensions,[Collections.Generic.List[kcs_sanhop_core.cSTR_BeamExtension]])
 $origin=$regions[0].Points[0];$floorGeometry=[Windows.Media.Geometry]::Empty
 foreach($region in $regions){$g=$toGeometry.Invoke($null,[object[]]@($region.Points,$origin));$floorGeometry=[Windows.Media.Geometry]::Combine($floorGeometry,$g,[Windows.Media.GeometryCombineMode]::Union,$null,0.001,[Windows.Media.ToleranceType]::Absolute)}
 $outside=0.0
 foreach($beam in $beams){$g=$toGeometry.Invoke($null,[object[]]@($beam.Get_Regions(),$origin));$outside+=[Windows.Media.Geometry]::Combine($g,$floorGeometry,[Windows.Media.GeometryCombineMode]::Exclude,$null,0.001,[Windows.Media.ToleranceType]::Absolute).GetArea()}
 Check "$key / full beam footprints stay inside floor" ($outside-lt 0.01)
 $valid=$true
 foreach($state in $states){
  $member=@($beams|Where-Object {$_.id-eq $state.BeamId})[0]
  if(-not [kcs_sanhop_core.molFunc_PlanEditing]::Beam_Extension_Matches($member,$state,$true)){$valid=$false}
  $lines=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Line]]::new();$lines.Add([kcs_common.clsSYS_TYPE+cSTR_Line]::new($state.BaseStart,$state.BaseEnd))
  $draw=[kcs_sanhop_core.molFunc_PlanEditing]::Extend_Beam_Route($lines,$state.StartExtension,$state.EndExtension,$errors)
  if($errors.Count-gt 0 -or -not $draw[0].Check_TrungNhau($member.Get_Line(),0.01)){$valid=$false}
 }
 Check "$key / extension metadata reconstructs beam and ID" $valid
 if($new.Floor-eq 'Tầng 6'){
  $headers=@($states|Where-Object {$_.BaseEnd.X-eq 19158407 -and $_.BaseEnd.Y-in -360664,-362604})
  Check "$key / both flagged ends stop at perimeter axis" ($headers.Count-eq 2 -and @($headers|Where-Object {$_.EndExtension-ne 0 -or $_.DrawEnd.X-ne 19158407 -or $_.StartExtension-ne 500}).Count-eq 0)
 }
}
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