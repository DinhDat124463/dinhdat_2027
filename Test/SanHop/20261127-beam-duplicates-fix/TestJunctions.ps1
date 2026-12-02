param([string]$BinDirectory,[string]$ReportFile)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $BinDirectory $name))}
$flags=[Reflection.BindingFlags]'Static,NonPublic,Public'
$type=[kcs_sanhop_core.molFunc_BeamPerimeter]
$bridgeMethod=$type.GetMethod('Get_Beam_Perimeters_Ex_Create_Junction_Bridges',$flags)
$perimeterMethod=$type.GetMethod('Get_Beam_Perimeters',$flags)
$results=[Collections.Generic.List[object]]::new()
function Check([string]$name,[bool]$condition){if(-not $condition){throw "FAIL: $name"};$results.Add([pscustomobject]@{Name=$name;Passed=$true})}
function New-Lines($rows,[double]$angle=0,[double]$tx=0,[double]$ty=0,[bool]$reverse=$false){
 $lines=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Line]]::new()
 $a=$angle*[math]::PI/180
 foreach($r in $rows){
  $x1=$tx+$r[0]*[math]::Cos($a)-$r[1]*[math]::Sin($a);$y1=$ty+$r[0]*[math]::Sin($a)+$r[1]*[math]::Cos($a)
  $x2=$tx+$r[2]*[math]::Cos($a)-$r[3]*[math]::Sin($a);$y2=$ty+$r[2]*[math]::Sin($a)+$r[3]*[math]::Cos($a)
  if($reverse){$line=[kcs_common.clsSYS_TYPE+cSTR_Line]::new($x2,$y2,$x1,$y1)}else{$line=[kcs_common.clsSYS_TYPE+cSTR_Line]::new($x1,$y1,$x2,$y2)}
  $lines.Add($line)
 }
 if($reverse){$lines.Reverse()}
 return ,$lines
}
function Bridges($boundary,$source){return ,$bridgeMethod.Invoke($null,[object[]]@($boundary,$source))}
foreach($width in 110,220,400){
 $boundaryRows=@(@(0,0,0,1000),@(0,(1000+$width),0,2000))
 $sourceRows=$boundaryRows+@(@(220,0,220,1000),@(220,(1000+$width),220,2000),@(220,1000,720,1000),@(220,(1000+$width),720,(1000+$width)))
 foreach($angle in 0,37,90){
  $boundary=New-Lines $boundaryRows $angle 19143627 -341549 $true
  $source=New-Lines $sourceRows $angle 19143627 -341549 $true
  $bridges=Bridges $boundary $source
  Check "Joint width $width mm / rotation $angle / WCS translation / reversed edges" ($bridges.Count -eq 1 -and [math]::Abs([double]$bridges[0].Get_L()-$width)-lt 0.001)
 }
}
$bRows=@(@(0,0,0,1000),@(0,1220,0,2000))
$sRows=$bRows+@(@(220,0,220,1000),@(220,1220,220,2000),@(220,1000,720,1000),@(220,1220,720,1220))
$b=New-Lines $bRows
foreach($missing in 2,3,4,5){
 $s=New-Lines @($sRows|Where-Object { $true })
 $s.RemoveAt($missing)
 Check "Reject junction missing evidence edge $missing" ((Bridges $b $s).Count-eq 0)
}
Check 'Reject plain collinear gap' ((Bridges $b (New-Lines $bRows)).Count-eq 0)
$s=New-Lines ($sRows+ ,@(220,1000,220,1220))
Check 'Preserve notch with continuous opposite boundary' ((Bridges $b $s).Count-eq 0)
$s=New-Lines ($sRows[0..4]+ ,@(300,1220,720,1220))
Check 'Reject mismatched branch face offsets' ((Bridges $b $s).Count-eq 0)
$s=New-Lines ($sRows+ ,@(0,1080,0,1140))
$bOccupied=New-Lines ($bRows+ ,@(0,1080,0,1140))
Check 'Do not bridge over intermediate boundary' ((Bridges $bOccupied $s).Count-eq 0)
$bTouch=New-Lines @(@(0,0,0,1000),@(0,1000,0,2000))
Check 'Already touching boundary needs no bridge' ((Bridges $bTouch (New-Lines $sRows)).Count-eq 0)
# Full perimeter: 4000 x 2000 with a 500 x 800 recess on the right.
$objects=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
$outline=$bRows+@(@(0,2000,4000,2000),@(4000,2000,4000,1400),@(4000,1400,3500,1400),@(3500,1400,3500,600),@(3500,600,4000,600),@(4000,600,4000,0),@(4000,0,0,0))
foreach($layer in 'BORDER','BEAM'){
 $rows=$outline;if($layer-eq 'BEAM'){$rows=$sRows[2..5]}
 foreach($l in (New-Lines $rows)){
  $obj=[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingLine]::new();$obj.layer_cad=$layer;$obj.start_point=$l.Get_P1();$obj.end_point=$l.Get_P2();[void]$objects.Add($obj)
 }
}
$errors=[Collections.Generic.List[string]]::new()
$columns=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_XDATA_COLUMN]]::new()
$before=[Newtonsoft.Json.JsonConvert]::SerializeObject($objects)
$regions=$perimeterMethod.Invoke($null,[object[]]@($objects.PSObject.BaseObject,'BORDER','OPENING',$columns,$errors))
Check 'Closed region reconstructed through beam node' ($regions.Count-eq 1 -and $errors.Count-eq 0)
$area=0D;$pts=$regions[0].Points
for($i=0;$i-lt $pts.Count;$i++){ $j=($i+1)%$pts.Count;$area+=$pts[$i].X*$pts[$j].Y-$pts[$j].X*$pts[$i].Y }
Check 'Recess retained, polygon area 7.6 m2' ([math]::Abs([math]::Abs([double]$area)/2-7600000)-lt 1)
Check 'Source geometry unchanged' ($before-eq [Newtonsoft.Json.JsonConvert]::SerializeObject($objects))
# Actual saved floor, through the same Core entry point called by MainWindow.
$doc=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop')))
$floor=@($doc['Floors']|Where-Object {[string]$_['Id']-eq [string]$doc['ActiveFloorId']})[0]
$plan=[Newtonsoft.Json.JsonConvert]::DeserializeObject($floor['Plan'].ToString(),[kcs_sanhop_core.cSTR_SanHopProject])
$objects=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($plan.SourceObjects)
$before=[Newtonsoft.Json.JsonConvert]::SerializeObject($objects)
$columnsBefore=[Newtonsoft.Json.JsonConvert]::SerializeObject($plan.Columns)
$errors.Clear()
$regions=$perimeterMethod.Invoke($null,[object[]]@($objects.PSObject.BaseObject,$plan.BoundaryLayer,$plan.OpeningLayer,$plan.Columns,$errors))
$ys=@($regions|ForEach-Object {$_.Points}|ForEach-Object {$_.Y})
Check 'Actual floor has one full envelope, height 6500 mm' ($regions.Count-eq 1 -and (($ys|Measure-Object -Maximum).Maximum-($ys|Measure-Object -Minimum).Minimum)-eq 6500)
$openings=[kcs_sanhop_core.molFunc_PlanGeometry]::Recognize_Stair_Openings($objects,$plan.BoundaryLayer,$plan.OpeningLayer,'',$regions,$errors)
Check 'Actual four openings recognized' ($openings.Count-eq 4 -and $errors.Count-eq 0)
$counts=@()
foreach($merge in $false,$true){
 $errors.Add('stale error')
 $extensions=[Collections.Generic.List[kcs_sanhop_core.cSTR_BeamExtension]]::new()
 $beams=[kcs_sanhop_core.molFunc_BeamArrangement]::Arrange_Beams_With_Extensions($objects,$plan.BoundaryLayer,$plan.OpeningLayer,$plan.Columns,$errors,[ref]$extensions,$merge,$null)
 Check "Actual beam arrangement merge=$merge succeeds and clears stale errors" ($beams.Count-gt 0 -and $errors.Count-eq 0)
 $counts+=@{Merge=$merge;Beams=$beams.Count;Extensions=$extensions.Count}
 if(-not $merge){[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'recognized-beams.json'),[Newtonsoft.Json.JsonConvert]::SerializeObject($beams),[Text.UTF8Encoding]::new($true))}
}
Check 'Actual source and columns unchanged' ($before-eq [Newtonsoft.Json.JsonConvert]::SerializeObject($objects) -and $columnsBefore-eq [Newtonsoft.Json.JsonConvert]::SerializeObject($plan.Columns))
[pscustomobject]@{Passed=$results.Count;Cases=$results;ActualCounts=$counts}|ConvertTo-Json -Depth 6|Set-Content -LiteralPath $ReportFile -Encoding UTF8
Get-Content -Raw -LiteralPath $ReportFile