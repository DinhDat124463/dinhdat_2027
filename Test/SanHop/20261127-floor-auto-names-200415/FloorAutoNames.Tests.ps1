param([string]$BinDirectory, [string]$ReportFile)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName WindowsBase, PresentationCore, PresentationFramework
foreach ($name in 'kcs_common.dll','kcs_drawingvisual.dll','kcs_sanhop_core.dll') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $BinDirectory $name))
}
$results = [Collections.Generic.List[string]]::new()
$errors = [Collections.Generic.List[string]]::new()

function New-Point([decimal]$x, [decimal]$y) {
    $point = New-Object 'kcs_common.clsSYS_TYPE+cSTR_Point'
    $point.X = $x
    $point.Y = $y
    return $point
}

function Add-Label($drawing, [decimal]$y, [string]$caption) {
    $text = New-Object 'kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText'
    $text.insertPoint = New-Point 100 ($y + 100)
    $text.text_string = $caption
    [void]$drawing.Add($text)
}

function New-Drawing([decimal[]]$Ys, [decimal]$offset = 0) {
    $drawing = New-Object 'kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData'
    for ($index = 0; $index -lt $Ys.Count; $index++) {
        $y = $Ys[$index] + $offset
        $line = New-Object 'kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingLine'
        $line.start_point = New-Point 0 $y
        $line.end_point = New-Point 5000 $y
        $line.layer_cad = 'TEST_AXIS'
        [void]$drawing.Add($line)

    }
    return ,$drawing
}

function Check-Floors($drawing, [int[]]$levels, [string[]]$names, [string]$caseName) {
    $errors.Add('stale error')
    $stories = [kcs_sanhop_core.molFunc_FloorScan]::Read_Floor_Markers($drawing, 'TEST_AXIS', $errors)
    if ($null -eq $stories -or $errors.Count) { throw ($caseName + ': ' + ($errors -join ' | ')) }
    if ((@($stories | ForEach-Object level) -join ',') -ne ($levels -join ',')) { throw ($caseName + ': incorrect levels') }
    if ((@($stories | ForEach-Object label) -join ',') -ne ($names -join ',')) { throw ($caseName + ': incorrect names') }
    $results.Add($caseName)
}

$ys = @(-261904,-258004,-254504,-251004,-247504,-244004,-240504,-237804)
$levels = @(0,3900,7400,10900,14400,17900,21400,24100)
$names = @('Tầng 1','Tầng 2','Tầng 3','Tầng 4','Tầng 5','Tầng 6','Tầng mái','Tum')
$drawing = New-Drawing $ys
Check-Floors $drawing $levels $names 'Eight negative-Y markers with no text'
if ($drawing.Count -ne 8 -or $drawing[0].start_point.Y -ne -261904) { throw 'Input geometry changed' }
$results.Add('Input drawing preserved')

$translated = New-Drawing $ys 500000
Check-Floors $translated $levels $names 'World translation preserves labels and relative levels'

$unordered = New-Drawing @(-237804,-258004,-240504,-261904,-254504,-251004,-247504,-244004)
Check-Floors $unordered $levels $names 'Unordered selection sorted bottom to top'

$two = New-Drawing @(-10000,-6400)
Check-Floors $two @(0,3600) @('Tầng mái','Tum') 'Two markers use roof and Tum'

$three = New-Drawing @(10000,13600,17000)
Check-Floors $three @(0,3600,7000) @('Tầng 1','Tầng mái','Tum') 'Three markers use first floor roof and Tum'

$duplicates = New-Drawing $ys
[void]$duplicates.Add($duplicates[0])
[void]$duplicates.Add($duplicates[7])
Check-Floors $duplicates $levels $names 'Duplicate lines do not add floor numbers'

$reversed = New-Drawing $ys
foreach ($line in $reversed) {
    $start = $line.start_point
    $line.start_point = $line.end_point
    $line.end_point = $start
}
Check-Floors $reversed $levels $names 'Reversing line endpoints preserves labels and levels'

$withText = New-Drawing $ys
foreach ($y in $ys) {
    Add-Label $withText $y 'Tầng 999'
    Add-Label $withText $y 'Tầng mái'
    Add-Label $withText $y '+999.000'
    Add-Label $withText $y '-9.876'
}
Check-Floors $withText $levels $names 'Conflicting text is ignored'

$filtered = New-Drawing $ys
$other = New-Object 'kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingLine'
$other.start_point = New-Point 0 -300000
$other.end_point = New-Point 5000 -300000
$other.layer_cad = 'OTHER_LAYER'
[void]$filtered.Add($other)
$vertical = New-Object 'kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingLine'
$vertical.start_point = New-Point 0 -310000
$vertical.end_point = New-Point 0 -230000
$vertical.layer_cad = 'TEST_AXIS'
[void]$filtered.Add($vertical)
Check-Floors $filtered $levels $names 'Other layer and vertical line do not become markers'

$fractional = New-Drawing @(-1000.25,2599.75,5999.75)
Check-Floors $fractional @(0,3600,7000) @('Tầng 1','Tầng mái','Tum') 'Fractional baseline subtracted before conversion'

$tooTall = New-Drawing @(0,2147484000)
$result = [kcs_sanhop_core.molFunc_FloorScan]::Read_Floor_Markers($tooTall, 'TEST_AXIS', $errors)
if ($null -ne $result -or !($errors -match 'vượt phạm vi')) { throw 'Overflow validation failed' }
$results.Add('Excessive relative height returns a business error')

$single = New-Drawing @(10000)
$result = [kcs_sanhop_core.molFunc_FloorScan]::Read_Floor_Markers($single, 'TEST_AXIS', $errors)
if ($null -ne $result -or !($errors -match 'ít nhất hai')) { throw 'Single marker accepted' }
$results.Add('Single marker rejected')

$result = [kcs_sanhop_core.molFunc_FloorScan]::Read_Floor_Markers($null, 'TEST_AXIS', $errors)
if ($null -ne $result -or $errors.Count -ne 1) { throw 'Empty source error reset failed' }
$results.Add('Empty input clears previous errors')
[pscustomobject]@{ Passed = $results.Count; Checks = $results; ExampleNames = $names; ExampleLevelsMm = $levels } |
    ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $ReportFile -Encoding UTF8
"Passed $($results.Count) floor naming checks"