param([string]$Mode)
$ErrorActionPreference='Stop'
$bin=Join-Path $PSScriptRoot "$Mode\bin"
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin "$name.dll"))}
$flags=[Reflection.BindingFlags]'Static,Public,NonPublic'
$scan=[kcs_sanhop_core.molFunc_PlanGeometry].Assembly.GetType('kcs_sanhop_core.molFunc_ArchitectureScan',$true)
$split=$scan.GetMethod('Split_Architecture_Plans',$flags)
$prepare=$scan.GetMethod('Prepare_Architecture_Plan',$flags)
$errors=[Collections.Generic.List[string]]::new()
function Assert($condition,$label){if(-not $condition){throw "FAIL $label ($errors)"};Write-Output "PASS $label"}
function New-Line($id,$layer,$x1,$y1,$x2,$y2){
 $l=[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingLine]::new()
 $l.handle=$id; $l.layer_cad=$layer
 $l.start_point=[kcs_common.clsSYS_TYPE+cSTR_Point]::new($x1,$y1)
 $l.end_point=[kcs_common.clsSYS_TYPE+cSTR_Point]::new($x2,$y2)
 return $l
}
function Split-Source($data,$layer){return ,$split.Invoke($null,[object[]]@($data.PSObject.BaseObject,'KCS_AXIS',$errors,$layer))}
function Read-Objects($records){return ,([kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($records))}
$doc=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'floor-source.sanhop')))
$f=@($doc['Floors'] | Where-Object {[string]$_['Name'] -eq 'Tầng 2'})[0]
$plan=[Newtonsoft.Json.JsonConvert]::DeserializeObject($f['Plan'].ToString(),[kcs_sanhop_core.cSTR_SanHopProject])
$source=Read-Objects $plan.OriginalScanObjects
$originalCount=$source.Count
$right=@($source|Where-Object handle -eq '7198A')[0]
$offsetX=$right.start_point.X-14890
$offsetY=$right.start_point.Y+110
$expected=@{}
foreach($row in Get-Content (Join-Path $PSScriptRoot 'dwg-entities.txt')){
 if($row -match '\(5 \. "(71989|7198A|7198B|7198C)"\).*\(10 ([-\d.]+) ([-\d.]+) 0.0\) \(11 ([-\d.]+) ([-\d.]+) 0.0\)'){
   $id=$Matches[1]; $edge=New-Line $id 'KCS_BORDER' ($offsetX+[decimal]$Matches[2]) ($offsetY+[decimal]$Matches[3]) ($offsetX+[decimal]$Matches[4]) ($offsetY+[decimal]$Matches[5])
   $expected[$id]=$edge
   if($id -ne '7198A'){$source.Add($edge)}
 }
}
Assert ($expected.Count -eq 4) 'read original four edges from DWG entity dump'
$legacy=Split-Source $source ''
Assert ($legacy.Count -eq 1 -and $legacy[0].Objects.Count -eq $originalCount) 'previous filter reproduces missing three edges'
$plans=Split-Source $source 'KCS_BORDER'
Assert ($plans.Count -eq 1 -and $plans[0].Objects.Count -eq $originalCount+3 -and $errors.Count -eq 0) 'one plan with exactly three recovered objects'
$updated=$prepare.Invoke($null,[object[]]@($plan,$plans[0],'KCS_AXIS',$errors))
Assert ($null -ne $updated -and $errors.Count -eq 0) 'apply to floor 2 and map to the existing grid'
foreach($recordSet in 'OriginalScanObjects','SourceObjects'){
 $objs=Read-Objects $updated.$recordSet
 foreach($id in $expected.Keys){
   $hits=@($objs|Where-Object handle -eq $id);$e=$expected[$id]
   Assert ($hits.Count -eq 1 -and $hits[0].layer_cad -eq 'KCS_BORDER' -and $hits[0].start_point.Check_Equals($e.start_point) -and $hits[0].end_point.Check_Equals($e.end_point)) "$recordSet exact WCS and handle $id"
 }
}
Assert ($updated.StructuralOpenings.Count -eq 4 -and $plan.OriginalScanObjects.Count -eq $originalCount) 'four opening markers and original project preserved'
$objs=Read-Objects $updated.SourceObjects
$perimeter=[kcs_sanhop_core.molFunc_PlanGeometry].Assembly.GetType('kcs_sanhop_core.molFunc_BeamPerimeter',$true).GetMethod('Get_Beam_Perimeters',$flags)
$envs=$perimeter.Invoke($null,[object[]]@($objs.PSObject.BaseObject,'KCS_BORDER','KCS_CHI',$plan.Columns,$errors))
Assert ($envs.Count -ge 1 -and $errors.Count -eq 0) 'recognized floor perimeter after assignment'
$full=@($envs|Where-Object { ($_.Points.X|Measure-Object -Maximum -Minimum).Maximum-($_.Points.X|Measure-Object -Maximum -Minimum).Minimum -eq 16200 -and ($_.Points.Y|Measure-Object -Maximum -Minimum).Maximum-($_.Points.Y|Measure-Object -Maximum -Minimum).Minimum -eq 6500 })
Assert ($full.Count -eq 1) 'recognized outer perimeter 16200 x 6500 mm'
$holes=[kcs_sanhop_core.molFunc_PlanGeometry]::Recognize_Stair_Openings($objs,'KCS_BORDER','KCS_CHI','',$envs,$errors)
Assert ($holes.Count -eq 4 -and $errors.Count -eq 0) 'recognized four openings inside floor'
$near=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
foreach($x in 0,1100){
 $near.Add((New-Line "H$x" 'KCS_AXIS' $x 500 ($x+1000) 500))
 $near.Add((New-Line "V$x" 'KCS_AXIS' ($x+500) 0 ($x+500) 1000))
}
foreach($coords in @(@(-185,10,1000,10),@(1000,10,1000,990),@(1000,990,-185,990),@(-185,990,-185,10))){
 $near.Add((New-Line "A$($near.Count)" 'custom' $coords[0] $coords[1] $coords[2] $coords[3]))
}
$pl=[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolyline]::new()
$pl.points=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Point]]::new();$pl.layer_cad='CUSTOM';$pl.handle='POLY';$pl.is_closed=$true
foreach($coords in @(@(1080,0),@(2110,0),@(2110,1010),@(1080,1010))){$pl.points.Add([kcs_common.clsSYS_TYPE+cSTR_Point]::new($coords[0],$coords[1]))}
$near.Add($pl)
$near.Add((New-Line 'OPEN' 'CUSTOM' -180 10 -185 -150))
$near.Add((New-Line 'OTHER' 'misc' -185 990 -185 10))
$near.Add((New-Line 'PARTIAL' 'CUSTOM' 1000 990 -220 990))
$near.Add((New-Line 'T' 'CUSTOM' 100 10 100 24))
$pair=Split-Source $near ' Custom '
Assert ($pair.Count -eq 2 -and $errors.Count -eq 0) 'two nearby plans remain distinct'
$first=Read-Objects $pair[0].Objects; $second=Read-Objects $pair[1].Objects
Assert ((@($first|Where-Object {$_.handle -like 'A*'})).Count -eq 4 -and $first.handle -notcontains 'POLY') 'four LINE edges on custom layer in first plan with T junction'
Assert ($second.handle -contains 'POLY' -and (@($second|Where-Object {$_.handle -like 'A*'})).Count -eq 0) 'enclosing polyline kept in the correct adjacent plan'
foreach($id in 'OPEN','OTHER','PARTIAL'){Assert ($first.handle -notcontains $id -and $second.handle -notcontains $id) "exclude unrelated or partial edge $id"}
$near.Add((New-Line 'R1' 'custom' -500 -500 2600 -500))
$near.Add((New-Line 'R2' 'custom' 2600 -500 2600 1600))
$near.Add((New-Line 'R3' 'custom' 2600 1600 -500 1600))
$near.Add((New-Line 'R4' 'custom' -500 1600 -500 -500))
$pair=Split-Source $near 'custom'
foreach($part in $pair){$items=Read-Objects $part.Objects;Assert (@($items|Where-Object {$_.handle -like 'R*'}).Count -eq 0) 'exclude enclosing frame shared by both plans'}

