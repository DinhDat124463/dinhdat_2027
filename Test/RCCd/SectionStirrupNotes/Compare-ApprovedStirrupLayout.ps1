param([string]$AssemblyDirectory)
$ErrorActionPreference='Stop'
$previewDir=$PSScriptRoot
$fixture=[IO.File]::ReadAllText((Join-Path $previewDir 'Check-SectionStirrupNotes.ps1'))
$cut=$fixture.IndexOf('$cases=@(')
if($cut -lt 0){throw 'Drawing fixtures unavailable'}
$definitions=$fixture.Substring(0,$cut).Replace('$testRoot=$PSScriptRoot','$testRoot=$previewDir')
. ([ScriptBlock]::Create($definitions)) -AssemblyDirectory $AssemblyDirectory
function One-Object($items,$description) {
    if(@($items).Count -ne 1){throw ('Expected one '+$description+', found '+@($items).Count)}
    return $items[0]
}
function New-PreviewCase([string]$secondary){
    $project=New-Project 3 1000 300 9 2 2 $false ($secondary -eq 'S4') 0
    if($secondary -in 'None','mixed'){
        $fixtureData=[kcs_rccd_core.clsRccdCadDrawingEngine]::new($project)
        $fields=[Reflection.BindingFlags]'Instance,NonPublic'
        $type=$fixtureData.GetType()
        $stories=$type.GetField('Data_Story_Table',$fields).GetValue($fixtureData)
        $columns=$type.GetField('Data_Column_Table',$fields).GetValue($fixtureData)
        $rows=$type.GetField('Data_Column_Line_Table',$fields).GetValue($fixtureData)
        $ties=$type.GetField('Data_Column_Line_SubStirrup_Table',$fields).GetValue($fixtureData)
        $previewTies=$ties.Clone()
        if($secondary -eq 'mixed'){
            $previewTies=$ties.Copy()
            $lastTie=$previewTies.Rows[$previewTies.Rows.Count-1]
            $lastTie['type']=[rccd_common.clsSYS_VAR]::SYS_ID_STIRRUP_TYPE_01_DAIKIN
            $lastTie['bar_id1']=6
            $lastTie['bar_id2']=8
        }
        $engine=[kcs_rccd_core.clsRccdCadDrawingEngine]::new($stories,$columns,$rows,$previewTies,$project.drawing_config,$project.foundation_level_mm,$null,$null)
        $pages=$engine.Build_Pages()
    }else{
        $svc=[kcs_rccd_core.clsRccdDrawingService]::new()
        $pages=$svc.Build_Drawing_Pages($project)
    }
    if($pages.Count -ne 1){throw 'Expected exactly one drawing page'}
    $drawing=$pages[0]
    $box=One-Object @($drawing | Where-Object {$_.layer -eq 'BORDER' -and $_.GetType().Name -eq 'cSTR_DrawingPolyline' -and $_.points.Count -eq 5 -and (Near ($_.points[1].X-$_.points[0].X) 1000) -and (Near ($_.points[2].Y-$_.points[0].Y) 300)}) 'concrete cross-section'
    $left=$box.points[0].X; $bottom=$box.points[0].Y; $roof=$box.points[2].Y; $midY=($bottom+$roof)/2
    $marks=@($drawing | Where-Object {$_.layer -eq 'SOTHEP_TEXT' -and $_.insertPoint.X -gt $left-580 -and $_.insertPoint.X -lt $left -and $_.insertPoint.Y -ge $bottom -and $_.insertPoint.Y -lt $roof+500})
    $wanted=switch($secondary){'S3'{'S3'} 'S4'{'S4'} 'mixed'{'S3'; 'S4'} 'None'{'S1'}}
    $atMid=@($drawing | Where-Object {$_.layer -eq 'SOTHEP_TEXT' -and $_.text_string -in $wanted -and $_.insertPoint.X -gt $left-650 -and $_.insertPoint.X -lt $left -and (Near $_.insertPoint.Y $midY)} | Sort-Object {$_.insertPoint.X})
    if($atMid.Count -ne @($wanted).Count){throw ($secondary+' / centred marks count')}
    foreach($mark in $atMid){
        $ring=One-Object @($drawing | Where-Object {$_.layer -eq 'SOTHEP_CIRCLE' -and (Near $_.center_point.X $mark.insertPoint.X) -and (Near $_.center_point.Y $midY)}) 'ring on the mid-height'
        if(-not (Near ($ring.center_point.Y-$bottom) ($roof-$ring.center_point.Y))){throw ($secondary+' / not at half section height')}
    }
    if($atMid.Count -eq 2 -and -not (Near ($atMid[1].insertPoint.X-$atMid[0].insertPoint.X) 125)){throw 'The paired tags should touch side by side'}
    $primaryX=$atMid[-1].insertPoint.X
    $currentLines=@($drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingLine' -and $_.layer -eq 'CHI'})
    $run=One-Object @($currentLines | Where-Object {(Near $_.start_point.X ($primaryX+62.5)) -and (Near $_.start_point.Y $midY) -and (Near $_.end_point.Y $midY)}) 'centred horizontal leader'
    $cap=One-Object @($drawing | Where-Object {$_.layer -eq 'TEXT' -and (Near $_.insertPoint.X ($primaryX+87.5)) -and (Near $_.insertPoint.Y ($midY+25))}) 'associated caption'
    $steel=@($drawing | Where-Object {$_.layer -eq 'STEEL' -and $_.GetType().Name -eq 'cSTR_DrawingPolyline'})
    $centerTicks=@($currentLines | Where-Object {$_.color_index_cad -eq 3 -and (Near (($_.start_point.Y+$_.end_point.Y)/2) $midY) -and ((($_.start_point.X+$_.end_point.X)/2) -ge $left) -and ((($_.start_point.X+$_.end_point.X)/2) -le $run.end_point.X)})
    if($centerTicks.Count -eq 0 -or -not (On-Steel $run.end_point $steel) -or -not (Has-Tick $run.end_point $currentLines)){throw ($secondary+' / centre leader is detached')}
    foreach($tick in $centerTicks){
        $centerPoint=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(($tick.start_point.X+$tick.end_point.X)/2, $midY)
        if(-not (On-Steel $centerPoint $steel)){throw ($secondary+' / centre tick detached from tie')}
    }
    $sectionObjects=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
    $inside=$false
    foreach($part in $drawing){
        if([object]::ReferenceEquals($part,$box)){$inside=$true}
        if($inside){[void]$sectionObjects.Add($part)}
    }
    if($secondary -ne 'None'){
        $s1=One-Object @($marks | Where-Object text_string -ceq S1) 'S1'
        $bar2=One-Object @($marks | Where-Object text_string -ceq 2) '2'
        if(-not (Near ($s1.insertPoint.Y-$bar2.insertPoint.Y) 125)){throw 'S1 is not in the next row above bar 2'}
    }
    return [pscustomobject]@{Objects=$sectionObjects;Left=$left;Bottom=$bottom;MidOffset=($midY-$bottom);Marks=($wanted -join '/');Scenario=$secondary}

}
$cases=@((New-PreviewCase 'S3'),(New-PreviewCase 'S4'),(New-PreviewCase 'mixed'),(New-PreviewCase 'None'))
$w=740; $h=410; $header=42; $allWidth=2*$w+1; $allHeight=2*($h+$header)+1
$paper=[Windows.Controls.Canvas]::new()
$paper.Width=$allWidth; $paper.Height=$allHeight
$paper.Background=[Windows.Media.BrushConverter]::new().ConvertFromString('#0f1b41')
$views=@()
for($i=0;$i -lt $cases.Count;$i++){
    $sample=$cases[$i]
    $x=($i%2)*($w+1); $y=[Math]::Floor($i/2)*($h+$header+1)
    $heading=[Windows.Controls.TextBlock]::new()
    $heading.Text=@('Có S3','Có S4','Có cả S3 và S4','Chỉ có đai chính S1')[ $i ]
    $heading.FontFamily=[Windows.Media.FontFamily]::new('Segoe UI')
    $heading.FontSize=21; $heading.FontWeight=[Windows.FontWeights]::SemiBold
    $heading.Foreground=[Windows.Media.Brushes]::WhiteSmoke
    [Windows.Controls.Canvas]::SetLeft($heading,$x+20); [Windows.Controls.Canvas]::SetTop($heading,$y+8)
    [void]$paper.Children.Add($heading)
    $view=[kcs_drawingvisual.ctrDrawingVisual]::new()
    $view.Width=$w; $view.Height=$h; $view.config_DrawingScale=25; $view.config_isWithThickness=$false
    [Windows.Controls.Canvas]::SetLeft($view,$x); [Windows.Controls.Canvas]::SetTop($view,$y+$header)
    [void]$paper.Children.Add($view)
    $views+= $view
}
$separator=[Windows.Controls.Border]::new()
$separator.Background=[Windows.Media.BrushConverter]::new().ConvertFromString('#506284')
$separator.Width=1; $separator.Height=$allHeight
[Windows.Controls.Canvas]::SetLeft($separator,$w); [void]$paper.Children.Add($separator)
$rowDivider=[Windows.Controls.Border]::new()
$rowDivider.Background=$separator.Background; $rowDivider.Width=$allWidth; $rowDivider.Height=1
[Windows.Controls.Canvas]::SetTop($rowDivider,$h+$header); [void]$paper.Children.Add($rowDivider)
$paper.Measure([Windows.Size]::new($allWidth,$allHeight))
$paper.Arrange([Windows.Rect]::new(0,0,$allWidth,$allHeight))
$paper.UpdateLayout()
for($i=0;$i -lt $cases.Count;$i++){
    $sample=$cases[$i]; $view=$views[$i]
    $view.SYS_Viewport.ScreenWidth=$w; $view.SYS_Viewport.ScreenHeight=$h
    $view.Set_DrawingObjectData([kcs_rccd_core.clsRccdDrawingAdapter]::Convert_To_Visual($sample.Objects))
    $view.Zoom_Window($sample.Left-660,$sample.Bottom-250,$sample.Left+1230,$sample.Bottom+775,12)
}
$bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new($allWidth,$allHeight,96,96,[Windows.Media.PixelFormats]::Pbgra32)
$bitmap.Render($paper)
$encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
$outFile=Join-Path $previewDir 'S1-S3-S4-ho-so.png'
$stream=[IO.File]::Create($outFile)
try{$encoder.Save($stream)}finally{$stream.Dispose()}
$cases | Select-Object Scenario,Marks,MidOffset
Write-Output ($outFile+' ('+(Get-Item -LiteralPath $outFile).Length+' bytes)')
function Get-PixelHash([string]$filename){
    $str=[IO.File]::OpenRead($filename)
    try{
        $frame=[Windows.Media.Imaging.BitmapDecoder]::Create($str,[Windows.Media.Imaging.BitmapCreateOptions]::PreservePixelFormat,[Windows.Media.Imaging.BitmapCacheOption]::OnLoad).Frames[0]
    }finally{$str.Dispose()}
    $image=[Windows.Media.Imaging.FormatConvertedBitmap]::new($frame,[Windows.Media.PixelFormats]::Bgra32,$null,0)
    $stride=$image.PixelWidth*4
    $bytes=[byte[]]::new($image.PixelHeight*$stride)
    $image.CopyPixels($bytes,$stride,0)
    $sha=[Security.Cryptography.SHA256]::Create()
    try{return "$($image.PixelWidth)x$($image.PixelHeight) "+[BitConverter]::ToString($sha.ComputeHash($bytes))}finally{$sha.Dispose()}
}
$approvedFile=Join-Path $previewDir 'S1-S3-S4-giua-chieu-cao-tiet-dien.png'
$expected=Get-PixelHash $approvedFile
$actual=Get-PixelHash $outFile
Write-Output ('Approved '+$expected)
Write-Output ('Actual   '+$actual)
if($actual -ne $expected){throw 'The rendered pixels differ from the approved four-section drawing'}
Write-Output 'PASS - all four dossier sections match the approved drawing pixel for pixel.'
