param([string]$BinDirectory,[string]$ReportFile)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($file in 'kcs_common.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll') {
    [void][Reflection.Assembly]::LoadFrom((Join-Path $BinDirectory $file))
}
$checks=[Collections.Generic.List[string]]::new()
$errors=[Collections.Generic.List[string]]::new()
$pageA3=[kcs_common.clsSYS_TYPE+ENUM_PageSize]::A3
$pageA4=[kcs_common.clsSYS_TYPE+ENUM_PageSize]::A4
function New-Point([decimal]$x,[decimal]$y) {
    $p=New-Object 'kcs_common.clsSYS_TYPE+cSTR_Point'
    $p.X=$x
    $p.Y=$y
    return $p
}
function Rectangle-Points([decimal]$x1,[decimal]$y1,[decimal]$x2,[decimal]$y2) {
    $p=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Point]]::new()
    $p.Add((New-Point $x1 $y1))
    $p.Add((New-Point $x2 $y1))
    $p.Add((New-Point $x2 $y2))
    $p.Add((New-Point $x1 $y2))
    return ,$p
}
function New-RectangleDrawing([decimal]$w,[decimal]$h) {
    $drawing=New-Object 'kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData'
    $poly=New-Object 'kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolyline'
    $poly.layer_cad='FRAME'
    $poly.is_closed=$true
    $poly.points=Rectangle-Points 1000 2000 (1000+$w) (2000+$h)
    [void]$drawing.Add($poly)
    return ,$drawing
}
function Check-Fit($source,$page,[decimal]$paperWidth,[decimal]$paperHeight,[string]$caseName) {
    $errors.Add('stale error')
    $frame=[kcs_sanhop_core.molFunc_TitleBlock]::Build_Title_Block($source,$page,$errors)
    if($null -eq $frame -or $errors.Count) { throw ($caseName+': '+($errors -join '|')) }
    $outer=$frame.Config.outer_frame
    if($outer.Get_Dx() -gt $paperWidth+0.000001 -or $outer.Get_Dy() -gt $paperHeight+0.000001) { throw 'Frame exceeds paper' }
    $fx=$outer.Get_Dx()/$frame.SourceBounds.Get_Dx()
    $fy=$outer.Get_Dy()/$frame.SourceBounds.Get_Dy()
    if([math]::Abs($fx-$fy) -gt 0.00000001) { throw 'Frame distorted' }
    if([math]::Abs($outer.Get_Dx()-$paperWidth) -gt 0.000001 -and [math]::Abs($outer.Get_Dy()-$paperHeight) -gt 0.000001) { throw 'Frame does not fill either dimension' }
    $checks.Add($caseName)
    return $frame
}
function Set-Space($frame,$points,[string]$field='drawing_space') {
    $updated=[kcs_sanhop_core.molFunc_TitleBlock]::Set_Title_Block_Region($frame,$field,$points,$errors,$false)
    if($null -eq $updated -or $errors.Count) { throw ('Set region failed: '+($errors -join '|')) }
    return $updated
}
function Validate-Frame($frame,[string]$caseName) {
    if(![kcs_sanhop_core.molFunc_TitleBlock]::Validate_Title_Block($frame,$errors)) { throw ($caseName+': '+($errors -join '|')) }
    $checks.Add($caseName)
}

$source=New-Object 'kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData'
$culture=[cultureinfo]::InvariantCulture
$scale=[decimal]0.013469387755
$insertX=[decimal]18676442.12247479
$insertY=[decimal]-302545.7434670605
foreach($row in Get-Content 'D:\dinhdat_2027\Test\SanHop\20261127-title-frame-inspect-203358\block-geometry.txt') {
    if($row.StartsWith('BLOCK ') -and $row -ne 'BLOCK khung kt') { break }
    if($row -notmatch '^\(\(0 . "(LINE|LWPOLYLINE)"') { continue }
    $kind=$Matches[1]
    $points=[Collections.Generic.List[kcs_common.clsSYS_TYPE+cSTR_Point]]::new()
    foreach($m in [regex]::Matches($row,'\((?:10|11) ([-+0-9.eE]+) ([-+0-9.eE]+)(?: [-+0-9.eE]+)?\)')) {
        $x=[decimal]::Parse($m.Groups[1].Value,[Globalization.NumberStyles]::Float,$culture)
        $y=[decimal]::Parse($m.Groups[2].Value,[Globalization.NumberStyles]::Float,$culture)
        $points.Add((New-Point ($insertX+$x*$scale) ($insertY+$y*$scale)))
    }
    if($kind -eq 'LWPOLYLINE') {
        $obj=New-Object 'kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolyline'
        $obj.points=$points
        $obj.is_closed=$row -match '\(70 . 1\)'
    } else {
        $obj=New-Object 'kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingLine'
        $obj.start_point=$points[0]
        $obj.end_point=$points[1]
    }
    $obj.layer_cad='FRAME'
    [void]$source.Add($obj)
}
$firstX=$source[0].points[0].X
$actual=Check-Fit $source $pageA3 420 297 'User DWG khung kt line geometry fits A3 uniformly'
if([math]::Abs($actual.Config.outer_frame.Get_Dy()-290.76923) -gt 0.01) { throw 'Unexpected user frame normalized height' }
$b=$actual.SourceBounds
$actual=Set-Space $actual (Rectangle-Points ($b.X1+$b.Get_Dx()*0.03) ($b.Y1+$b.Get_Dy()*0.03) ($b.X1+$b.Get_Dx()*0.85) ($b.Y1+$b.Get_Dy()*0.97))
Validate-Frame $actual 'User DWG manual drawing space validates'
if($source[0].points[0].X -ne $firstX) { throw 'Source geometry changed' }
$checks.Add('Original WCS geometry preserved')
$rendered=[kcs_sanhop_core.molFunc_TitleBlock]::Render_Title_Block($actual)
if($rendered.Count -le $source.Count) { throw 'Drawing-space overlay missing' }
$checks.Add('User frame preview overlay generated')

$wide=Check-Fit (New-RectangleDrawing 429 297) $pageA3 420 297 '429 by 297 frame fits A3'
Validate-Frame $wide 'Wide frame validates after detection'
$exact=Check-Fit (New-RectangleDrawing 420 297) $pageA3 420 297 'Exact A3 frame keeps physical dimensions'
$tall=Check-Fit (New-RectangleDrawing 297 429) $pageA3 420 297 'Tall frame limited by paper height'
$worldPoints=Rectangle-Points 1020 2030 1200 2300
$tall=Set-Space $tall $worldPoints
Validate-Frame $tall 'Manual drawing region uses fitted scale for tall frame'
$tall=Set-Space $tall (Rectangle-Points 1210 2030 1270 2080) 'tbv_space'
$tall=Set-Space $tall (Rectangle-Points 1210 2090 1270 2140) 'sbv_space'
Validate-Frame $tall 'Drawing name and number regions fit tall frame'

$preview=[kcs_sanhop_core.molFunc_TitleBlock]::Render_Title_Block($tall)
$overlays=@($preview | Where-Object { $_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolygon] })
if($overlays.Count -ne 3) { throw 'Missing preview overlays' }
if([math]::Abs($overlays[0].points[0].X-1020) -gt 0.000001 -or [math]::Abs($overlays[0].points[0].Y-2030) -gt 0.000001) { throw 'Overlay does not map back to source' }
$checks.Add('Tall frame preview overlay maps back to exact WCS pick')

$oldX=$tall.Config.drawing_space.X1
$oldWidth=$tall.Config.outer_frame.Get_Dx()
$changed=[kcs_sanhop_core.molFunc_TitleBlock]::Change_Title_Block_Page($tall,$pageA4,$errors)
if($null -eq $changed -or $errors.Count) { throw ($errors -join '|') }
$ratio=$changed.Config.outer_frame.Get_Dx()/$oldWidth
if([math]::Abs($changed.Config.drawing_space.X1-$oldX*$ratio) -gt 0.000001) { throw 'Page-change region scale incorrect' }
Validate-Frame $changed 'Changing A3 to A4 remaps all saved regions using fitted scale'
if($tall.Config.outer_frame.Get_Dx() -ne $oldWidth) { throw 'Changing paper changed input title block' }
$checks.Add('Page change preserves original frame')
$json=[Newtonsoft.Json.JsonConvert]::SerializeObject($changed)
$loaded=[Newtonsoft.Json.JsonConvert]::DeserializeObject($json,[kcs_sanhop_core.cSTR_TitleBlockData])
Validate-Frame $loaded 'Fitted frame survives JSON save-data roundtrip'

$legacy=Check-Fit (New-RectangleDrawing 420 297.5) $pageA3 420 297 'Slightly tall legacy geometry fits new paper bounds'
$legacy.Config.outer_frame.X2=420
$legacy.Config.outer_frame.Y2=297.5
$legacy=Set-Space $legacy (Rectangle-Points 1020 2030 1300 2250)
Validate-Frame $legacy 'Previously saved width-normalized frame remains readable'
$migrated=[kcs_sanhop_core.molFunc_TitleBlock]::Change_Title_Block_Page($legacy,$pageA3,$errors)
Validate-Frame $migrated 'Reapplying paper fits legacy frame and maps its regions'

$tampered=[Newtonsoft.Json.JsonConvert]::DeserializeObject($json,[kcs_sanhop_core.cSTR_TitleBlockData])
$tampered.Config.outer_frame.Y2+=10
if([kcs_sanhop_core.molFunc_TitleBlock]::Validate_Title_Block($tampered,$errors)) { throw 'Distorted saved frame accepted' }
$checks.Add('Distorted saved outer frame rejected')
$invalid=[kcs_sanhop_core.molFunc_TitleBlock]::Build_Title_Block((New-RectangleDrawing 0 297),$pageA3,$errors)
if($null -ne $invalid -or !$errors.Count) { throw 'Zero width frame accepted' }
$checks.Add('Degenerate frame rejected')
[pscustomobject]@{Passed=$checks.Count;Checks=$checks;UserFrameSourceWidth=$actual.SourceBounds.Get_Dx();UserFrameSourceHeight=$actual.SourceBounds.Get_Dy();UserFramePaperWidth=$actual.Config.outer_frame.Get_Dx();UserFramePaperHeight=$actual.Config.outer_frame.Get_Dy()} |
    ConvertTo-Json -Depth 4 | Set-Content $ReportFile -Encoding UTF8
"Passed $($checks.Count) title frame checks"