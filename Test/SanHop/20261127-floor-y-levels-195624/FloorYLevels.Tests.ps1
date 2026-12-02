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
        Add-Label $drawing $y ("Tầng " + ($index + 1))
    }
    return ,$drawing
}

function Check-Levels($drawing, [int[]]$expected, [string]$caseName) {
    $errors.Add('stale error')
    $stories = [kcs_sanhop_core.molFunc_FloorScan]::Read_Floor_Markers($drawing, 'TEST_AXIS', $errors)
    if ($errors.Count -gt 0 -or $null -eq $stories) {
        throw ($caseName + ' failed with ' + ($errors -join ' | '))
    }
    $actual = @($stories | ForEach-Object level)
    if (($actual -join ',') -ne ($expected -join ',')) {
        throw ($caseName + ' unexpected levels ' + ($actual -join ','))
    }
    if ($stories[0].level -ne 0) { throw 'Lowest marker must have zero level' }
    $results.Add($caseName)
}

$ys = [decimal[]]@(-261904,-258004,-254504,-251004,-247504,-244004,-240504,-237804)
$drawing = New-Drawing $ys
Check-Levels $drawing @(0,3900,7400,10900,14400,17900,21400,24100) 'Eight negative-Y markers without elevation text'
if ($drawing[0].start_point.Y -ne -261904 -or $drawing[1].text_string -ne 'Tầng 1') {
    throw 'Input geometry or labels were changed'
}
$results.Add('Input geometry and labels preserved')

$translated = New-Drawing $ys 500000
Check-Levels $translated @(0,3900,7400,10900,14400,17900,21400,24100) 'Translation preserves relative elevations'

$withCaptions = New-Drawing @(10000,13600,17000)
foreach ($y in @(10000,13600,17000)) {
    Add-Label $withCaptions $y '+999.000'
    Add-Label $withCaptions $y '-9.876'
    Add-Label $withCaptions $y 'not an elevation'
}
Check-Levels $withCaptions @(0,3600,7000) 'Conflicting elevation captions are ignored'

$unordered = New-Drawing @(17000,10000,13600)
Check-Levels $unordered @(0,3600,7000) 'Selection order does not change levels'

$duplicates = New-Drawing @(10000,13600,17000)
$duplicates.Add($duplicates[0])
Add-Label $duplicates 10000 'Tầng 1'
Check-Levels $duplicates @(0,3600,7000) 'Duplicate line and identical name are grouped'

$fractional = New-Drawing @(-1000.25,2599.75)
Check-Levels $fractional @(0,3600) 'Fractional WCS baseline is subtracted before millimetre conversion'

$missingName = New-Drawing @(10000,13600)
$missingName[1].text_string = ''
$result = [kcs_sanhop_core.molFunc_FloorScan]::Read_Floor_Markers($missingName, 'TEST_AXIS', $errors)
if ($null -ne $result -or !($errors -match 'thiếu tên tầng') -or ($errors -match 'cao độ')) {
    throw 'Missing name validation failed'
}
$results.Add('Missing name reports only the name error')

$duplicateNames = New-Drawing @(10000,13600)
$duplicateNames[3].text_string = 'Tầng 1'
$result = [kcs_sanhop_core.molFunc_FloorScan]::Read_Floor_Markers($duplicateNames, 'TEST_AXIS', $errors)
if ($null -ne $result -or !($errors -match 'trùng')) { throw 'Duplicate name validation failed' }
$results.Add('Duplicate names across levels are rejected')

$multipleNames = New-Drawing @(10000,13600)
Add-Label $multipleNames 10000 'Tầng mái'
$result = [kcs_sanhop_core.molFunc_FloorScan]::Read_Floor_Markers($multipleNames, 'TEST_AXIS', $errors)
if ($null -ne $result -or !($errors -match 'nhiều tên tầng')) { throw 'Ambiguous names accepted' }
$results.Add('Multiple distinct names at one marker are rejected')

$tooTall = New-Drawing @(0,2147484000)
$result = [kcs_sanhop_core.molFunc_FloorScan]::Read_Floor_Markers($tooTall, 'TEST_AXIS', $errors)
if ($null -ne $result -or !($errors -match 'vượt phạm vi')) { throw 'Overflow range validation failed' }
$results.Add('Excessive relative elevation returns a business error')

$single = New-Drawing @(10000)
$result = [kcs_sanhop_core.molFunc_FloorScan]::Read_Floor_Markers($single, 'TEST_AXIS', $errors)
if ($null -ne $result -or !($errors -match 'ít nhất hai')) { throw 'Single marker accepted' }
$results.Add('At least two distinct markers required')

$result = [kcs_sanhop_core.molFunc_FloorScan]::Read_Floor_Markers($null, 'TEST_AXIS', $errors)
if ($null -ne $result -or $errors.Count -ne 1) { throw 'Empty source error collection failed' }
$results.Add('Empty source clears previous errors and returns a single error')

[pscustomobject]@{ Passed = $results.Count; Checks = $results; Assembly = (Join-Path $BinDirectory 'kcs_sanhop_core.dll') } |
    ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $ReportFile -Encoding UTF8
"Passed $($results.Count) floor marker checks"