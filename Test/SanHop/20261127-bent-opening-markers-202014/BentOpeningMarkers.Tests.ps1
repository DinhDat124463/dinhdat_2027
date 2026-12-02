param([string]$BinDirectory, [string]$ReportFile)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName WindowsBase, PresentationCore, PresentationFramework
foreach ($name in 'kcs_common.dll','kcs_drawingvisual.dll','kcs_sanhop_core.dll') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $BinDirectory $name))
}
$checks = [Collections.Generic.List[string]]::new()
$errors = [Collections.Generic.List[string]]::new()
$validator = [kcs_sanhop_core.molFunc_PlanGeometry].GetMethod('Is_Opening_Marker', [Reflection.BindingFlags]'Static,NonPublic')

function New-Point([decimal]$x, [decimal]$y) {
    $point = New-Object 'kcs_common.clsSYS_TYPE+cSTR_Point'
    $point.X = $x
    $point.Y = $y
    return $point
}
function New-Polyline([object[]]$coordinates, [bool]$closed = $false) {
    $polyline = New-Object 'kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolyline'
    $polyline.points = [Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Point]]::new()
    foreach ($pair in $coordinates) { $polyline.points.Add((New-Point $pair[0] $pair[1])) }
    $polyline.is_closed = $closed
    $polyline.layer_cad = 'KCS_CHI'
    return $polyline
}
function New-Source {
    return ,(New-Object 'kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData')
}
function Get-RectKey($points) {
    $x = @($points | ForEach-Object X)
    $y = @($points | ForEach-Object Y)
    return (@(($x | Measure-Object -Minimum).Minimum, ($y | Measure-Object -Minimum).Minimum,
        ($x | Measure-Object -Maximum).Maximum, ($y | Measure-Object -Maximum).Maximum) -join ',')
}
function Check-Openings($source, $envelopes, [string[]]$expected, [string]$caseName) {
    $errors.Add('stale')
    $actual = [kcs_sanhop_core.molFunc_PlanGeometry]::Recognize_Stair_Openings($source, 'BOUNDARY', 'KCS_CHI', 'COLUMN', $envelopes, $errors)
    if ($errors.Count) { throw ($caseName + ': ' + ($errors -join ' | ')) }
    $keys = @($actual | ForEach-Object { Get-RectKey $_.Points })
    if (($keys | Sort-Object) -join '|' -ne (($expected | Sort-Object) -join '|')) { throw ($caseName + ': wrong rectangles ' + ($keys -join '|')) }
    $checks.Add($caseName)
    return ,$actual
}
$floor = New-Object 'kcs_sanhop_core.cSTR_VoidBoxPlacementRegion'
$floor.Points = (New-Polyline @(@(0,0),@(8000,0),@(8000,8000),@(0,8000)) $true).points
$envelopes = [Collections.Generic.List[kcs_sanhop_core.cSTR_VoidBoxPlacementRegion]]::new()
$envelopes.Add($floor)
$source = New-Source
foreach ($bounds in @(@(1000,3000,2200,6000),@(2500,3000,5000,6000),@(5300,3000,6500,6000),@(1000,500,6500,2500))) {
    $x1,$y1,$x2,$y2 = $bounds
    $elbowX = $x1 + ($x2-$x1)/10
    $elbowY = $y2 - ($y2-$y1)/10
    [void]$source.Add((New-Polyline @(@($x1,$y1),@($elbowX,$elbowY),@($x2,$y2))))
}
$expected = @('1000,3000,2200,6000','2500,3000,5000,6000','5300,3000,6500,6000','1000,500,6500,2500')
$before = @($source | ForEach-Object { ($_.points | ForEach-Object { "$($_.X),$($_.Y)" }) -join ';' }) -join '|'
[void](Check-Openings $source $envelopes $expected 'Four bent three-vertex markers produce four rectangles')
$after = @($source | ForEach-Object { ($_.points | ForEach-Object { "$($_.X),$($_.Y)" }) -join ';' }) -join '|'
if ($before -ne $after) { throw 'Input vertices changed' }
$checks.Add('Original bent marker vertices preserved')

foreach ($marker in $source) {
    if (!$validator.Invoke($null, @($marker))) { throw 'Architecture marker validation still rejects bent polyline' }
    $diagonal = [kcs_sanhop_core.molFunc_PlanGeometry]::Convert_Opening_Marker_To_Diagonal($marker)
    if (!$diagonal.start_point.Check_Equals($marker.points[0],0.001) -or !$diagonal.end_point.Check_Equals($marker.points[2],0.001)) { throw 'Endpoints changed' }
    if ([object]::ReferenceEquals($diagonal.start_point,$marker.points[0]) -or $diagonal.layer_cad -ne 'KCS_CHI') { throw 'Copy or layer lost' }
}
$checks.Add('Architecture validator accepts all four bent markers')
$checks.Add('Diagonals copy the two original endpoints and preserve layer')

$captured = [kcs_sanhop_core.molFunc_PlanGeometry]::Capture_Structural_Openings($source, 'KCS_CHI')
$restored = [kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($captured)
foreach ($marker in $restored) { if (!$validator.Invoke($null,@($marker))) { throw 'Restored marker validation failed' } }
[void](Check-Openings $restored $envelopes $expected 'Captured structural markers survive save-data conversion')

foreach ($marker in $restored) { $marker.points.Reverse() }
[void](Check-Openings $restored $envelopes $expected 'Reversed bent markers produce the same four openings')

$duplicates = New-Source
$duplicates.AddRange($source)
$line = [kcs_sanhop_core.molFunc_PlanGeometry]::Convert_Opening_Marker_To_Diagonal($source[0])
[void]$duplicates.Add($line)
[void](Check-Openings $duplicates $envelopes $expected 'LINE and bent marker for the same hole are deduplicated')
if (![object]::ReferenceEquals($line,[kcs_sanhop_core.molFunc_PlanGeometry]::Convert_Opening_Marker_To_Diagonal($line))) { throw 'LINE behavior changed' }
$checks.Add('Existing LINE conversion remains compatible')

$straight = New-Source
[void]$straight.Add((New-Polyline @(@(1000,1000),@(1500,1500),@(2000,2000))))
[void](Check-Openings $straight $envelopes @('1000,1000,2000,2000') 'Existing straight open polyline remains supported')

$closed = New-Source
[void]$closed.Add((New-Polyline @(@(1000,1000),@(2500,1000),@(2500,2000),@(1000,2000)) $true))
[void](Check-Openings $closed $envelopes @('1000,1000,2500,2000') 'Closed rectangular contour remains supported')

$concave = New-Source
[void]$concave.Add((New-Polyline @(@(1000,1000),@(3000,1000),@(3000,2000),@(2000,2000),@(2000,3000),@(1000,3000)) $true))
$result = Check-Openings $concave $envelopes @('1000,1000,3000,3000') 'Closed concave contour retains polygon representation'
if (!$result[0].IsPolygonOpening -or $result[0].Points.Count -ne 6) { throw 'Polygon contour was replaced by a rectangle' }

$arc = New-Polyline @(@(1000,1000),@(1500,1900),@(2500,2000))
$arc.bulges.Add(0.25)
if ($validator.Invoke($null,@($arc.PSObject.BaseObject))) { throw 'Curved marker unexpectedly accepted' }
$checks.Add('Polyline with a curved segment is rejected')

$invalid = New-Polyline @(@(1000,1000),@(1500,1900))
$invalid.points.Add($null)
if ($validator.Invoke($null,@($invalid.PSObject.BaseObject))) { throw 'Missing point accepted' }
$checks.Add('Polyline with a missing vertex is rejected')

$outside = New-Source
[void]$outside.Add((New-Polyline @(@(7000,7000),@(7100,9000),@(9000,9500))))
$result = [kcs_sanhop_core.molFunc_PlanGeometry]::Recognize_Stair_Openings($outside, 'BOUNDARY', 'KCS_CHI', 'COLUMN', $envelopes, $errors)
if ($result.Count -ne 0 -or !($errors -match 'vượt biên')) { throw 'Opening beyond floor boundary accepted' }
$checks.Add('Bent marker beyond the floor boundary is rejected')

$zeroWidth = New-Source
[void]$zeroWidth.Add((New-Polyline @(@(1000,1000),@(1500,1900),@(1000,2500))))
$result = [kcs_sanhop_core.molFunc_PlanGeometry]::Recognize_Stair_Openings($zeroWidth, 'BOUNDARY', 'KCS_CHI', 'COLUMN', $envelopes, $errors)
if ($result.Count -ne 0 -or !($errors -match 'chiều dài và chiều rộng')) { throw 'Zero width opening accepted' }
$checks.Add('Endpoints with zero opening width are rejected')

[pscustomobject]@{Passed=$checks.Count;Checks=$checks;SampleOpeningCount=4;SampleRectangles=$expected} |
    ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $ReportFile -Encoding UTF8
"Passed $($checks.Count) opening marker checks"