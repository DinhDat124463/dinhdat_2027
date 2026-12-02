param([string]$Bin,[string]$Phase)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $Bin "$name.dll"))}
$flags=[Reflection.BindingFlags]'Static,Public,NonPublic'
$capType=[kcs_sanhop_core.molFunc_ColumnCap]
$draw=$capType.GetMethod('Draw_Floor_Mu',$flags)
$drawOpen=$capType.GetMethod('Draw_Plan_Open_Cap',$flags)
$geom=[kcs_sanhop_core.molFunc_PlanGeometry].GetMethod('Convert_Plan_Points_To_Geometry',$flags)
$scan=[kcs_sanhop_core.molFunc_ScanData]
function Json($value){[Newtonsoft.Json.JsonConvert]::SerializeObject($value)}
function Read-Building($path){[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText($path),[kcs_sanhop_core.cSTR_SanHopBuilding])}
function Combine($a,$b,$mode){[Windows.Media.Geometry]::Combine($a,$b,[Windows.Media.GeometryCombineMode]$mode,$null,0.001,[Windows.Media.ToleranceType]::Absolute)}
function Geometry($points,$origin){$geom.Invoke($null,[object[]]@($points,$origin))}
function Region-Geometry($regions,$origin){
 $all=[Windows.Media.Geometry]::Empty
 foreach($r in $regions){$g=Geometry $r.points $origin;foreach($hole in $r.inner_loops){$g=Combine $g (Geometry $hole $origin) 'Exclude'};$all=Combine $all $g 'Union'}
 return $all
}
$checks=[Collections.Generic.List[string]]::new()
function Check($ok,$label){if(-not $ok){throw "FAIL $label"};$checks.Add($label)}
$building=Read-Building (Join-Path $PSScriptRoot 'input.sanhop')
$baseline=$null;if($Phase -notin 'before','probe'){$baseline=Read-Building (Join-Path $PSScriptRoot 'before.sanhop')}
$report=[Collections.Generic.List[object]]::new()
foreach($floor in $building.Floors){
 $p=$floor.Plan;if($p.Beams.Count -eq 0){continue}
 $source=Json $p;$errors=[Collections.Generic.List[string]]::new()
 $caps=$draw.Invoke($null,[object[]]@($p,[decimal]$p.ColumnCapDivisor,$errors))
 Check ($errors.Count -eq 0) "$($floor.Name): ordinary generation"
 $open=$drawOpen.Invoke($null,[object[]]@($p,[decimal]$p.OpenCapDivisor,$errors))
 Check ($errors.Count -eq 0) "$($floor.Name): open generation"
 Check ((Json $p) -eq $source) "$($floor.Name): input unchanged"
 $delta=0.0;$removed=0.0
 if($baseline){
  $oldPlan=($baseline.Floors|Where-Object Name -eq $floor.Name).Plan
  $oldCaps=$scan::Restore_Scan_Objects($oldPlan.ColumnCaps)
  Check (($caps.xdata -join ',') -eq ($oldCaps.xdata -join ',')) "$($floor.Name): same column IDs"
  Check ((Json ($scan::Capture_Scan_Objects($open))) -eq (Json $oldPlan.OpenCaps)) "$($floor.Name): open caps unchanged"
  $origin=$p.Beams[0].spoint
  $oldGeometry=Region-Geometry $oldCaps $origin;$newGeometry=Region-Geometry $caps $origin
  $added=Combine $newGeometry $oldGeometry 'Exclude';$lost=Combine $oldGeometry $newGeometry 'Exclude'
  $delta=$added.GetArea(0.001,[Windows.Media.ToleranceType]::Absolute);$removed=$lost.GetArea(0.001,[Windows.Media.ToleranceType]::Absolute)
  Check ($removed -lt 2) "$($floor.Name): original cap retained ($removed mm2)"
  $members=[Windows.Media.Geometry]::Empty
  foreach($b in $p.Beams){$members=Combine $members (Geometry ($b.Get_Regions()) $origin) 'Union'}
  foreach($c in $p.Columns){$members=Combine $members (Geometry ($c.Get_Regions()) $origin) 'Union'}
  $outside=Combine $added $members 'Exclude'
  Check ($outside.GetArea(0.001,[Windows.Media.ToleranceType]::Absolute) -lt 2) "$($floor.Name): additions only on structural members"
  if($floor.Name -eq 'Tầng 5'){
   foreach($id in 9,10){
    $r=@($caps|Where-Object xdata -eq "$id")
    $col=@($p.Columns|Where-Object id -eq $id)[0]
    $header=@($p.Beams|Where-Object {$_.spoint.Y -eq $col.insertion_point.Y -and $_.epoint.Y -eq $_.spoint.Y})[0]
    $beamY=$header.Get_Regions().Y|Measure-Object -Minimum -Maximum
    $xs=$r.points.X|Measure-Object -Minimum -Maximum
    $points=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Point]]::new()
    foreach($xy in @(@($xs.Minimum,$beamY.Minimum),@($xs.Maximum,$beamY.Minimum),@($xs.Maximum,$beamY.Maximum),@($xs.Minimum,$beamY.Maximum))){$points.Add([kcs_common.clsSYS_TYPE+cSTR_Point]::new([decimal]$xy[0],[decimal]$xy[1]))}
    $expected=Geometry $points $origin;$actual=Region-Geometry $r $origin
    $missing=Combine $expected $actual 'Exclude'
    Check ($missing.GetArea(0.001,[Windows.Media.ToleranceType]::Absolute) -lt 2) "Tầng 5 C${id}: full beam width 220 mm across entire cap"
    $bottom=($r.points.Y|Measure-Object -Minimum).Minimum
    Check ([math]::Abs($bottom-$beamY.Minimum) -lt 0.01) "Tầng 5 C${id}: stops at beam edge facing opening"
    $list=[Collections.Generic.List[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolygon]]::new();foreach($item in $r){$list.Add($item)}
    $sizes=$capType::Resize_Mu_Ex_Get_Sizes($col,$list)
    $markers=$scan::Restore_Scan_Objects($p.StructuralOpenings)
    $resized=$capType::Resize_Mu($col,$list,($sizes[0]+100),$sizes[1],$sizes[2],$sizes[3],$markers,'','KCS_CHI','',$errors,$p.Beams,$p.Columns)
    Check ($errors.Count -eq 0) "Tầng 5 C${id}: resize succeeds"
    $resizeGeometry=Region-Geometry $resized $origin
    $missing=Combine $expected $resizeGeometry 'Exclude'
    Check ($missing.GetArea(0.001,[Windows.Media.ToleranceType]::Absolute) -lt 2) "Tầng 5 C${id}: resize retains beam coverage"
   }
  }
  if($floor.Name -eq 'Tum'){Check ($delta -lt 2) 'Floor without openings unchanged'}
 }
 $p.ColumnCaps=$scan::Capture_Scan_Objects($caps);$p.OpenCaps=$scan::Capture_Scan_Objects($open)
 $report.Add([pscustomobject]@{Floor=$floor.Name;Caps=$caps.Count;AddedMm2=[math]::Round($delta,2);RemovedMm2=[math]::Round($removed,2)})
}
if($baseline){
 $errors=[Collections.Generic.List[string]]::new()
 $saved=Join-Path $PSScriptRoot "$Phase-roundtrip.sanhop"
 $project=[kcs_sanhop_core.molFunc_Project]
 $write=$project.GetMethod('Write_Project',$flags)
 Check ($write.Invoke($null,[object[]]@([string]$saved,$building.PSObject.BaseObject,$errors))) 'Save building through application serializer'
 $load=$project.GetMethod('Load_Building',$flags)
 $loadArgs=[object[]]@([string]$saved,$null,$null,$errors,$false)
 $loaded=$load.Invoke($null,$loadArgs)
 Check ($errors.Count -eq 0 -and $null -ne $loaded) "Load building through application validator: $errors"
 $loadedBuilding=$loadArgs[1]
 foreach($f in $building.Floors){
  if($f.Plan.Beams.Count -eq 0){continue}
  $loadedPlan=($loadedBuilding.Floors|Where-Object Name -eq $f.Name).Plan
  $a=Region-Geometry ($scan::Restore_Scan_Objects($f.Plan.ColumnCaps)) $f.Plan.Beams[0].spoint
  $b=Region-Geometry ($scan::Restore_Scan_Objects($loadedPlan.ColumnCaps)) $f.Plan.Beams[0].spoint
  $xor=Combine $a $b 'Xor'
  Check ($xor.GetArea(0.001,[Windows.Media.ToleranceType]::Absolute) -lt 2) "$($f.Name): save/reopen retains cap geometry"
 }
}
[IO.File]::WriteAllText((Join-Path $PSScriptRoot "$Phase.sanhop"),(Json $building),[Text.UTF8Encoding]::new($true))
[IO.File]::WriteAllText((Join-Path $PSScriptRoot "$Phase-checks.json"),($checks|ConvertTo-Json),[Text.UTF8Encoding]::new($true))
$report|Format-Table -AutoSize
"PASS $($checks.Count) checks"
