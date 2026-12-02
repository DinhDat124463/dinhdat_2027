param([string]$AssemblyDirectory)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$testRoot=$PSScriptRoot
if([string]::IsNullOrWhiteSpace($AssemblyDirectory)){$AssemblyDirectory=Join-Path $testRoot 'bin'}
foreach($name in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_rccd_common.dll','kcs_drawingvisual.dll','kcs_common_wpf.dll','kcs_rccd_core.dll'){
    [void][Reflection.Assembly]::LoadFrom((Join-Path $AssemblyDirectory $name))
}
function Assert-Case($ok,[string]$why){if(-not $ok){throw ($caseName+' / '+$why)}}
function Near($a,$b){return [Math]::Abs([double]$a-[double]$b) -lt 0.001}
function New-Project([int]$shape,[int]$cx,[int]$cy,[int]$nx,[int]$ny,[int]$lap,[bool]$boundary,[bool]$closed,[int]$offset){
    $project=[kcs_rccd_core.cRccdProjectData]::new()
    $project.foundation_level_mm=-1500
    $story=[kcs_common.clsSYS_TYPE+cSTR_Story_byLevel]::new()
    $story.id=1
    $story.label='Tầng 1'
    $story.level=3900
    $project.stories.Add($story)
    $service=[kcs_rccd_core.clsRccdColumnService]::new()
    $samples=$null
    if(-not $service.Create_Sample_Columns($project.stories,[ref]$samples)){throw ($service.msg_error -join ' / ')}
    $column=$samples[$shape-1]
    $column.top_offset_mm=$offset
    $section=$column.sections[0].section
    $section.cx=$cx
    $section.cy=$cy
    $rebar=$column.reinforcement[0]
    $bars=$rebar.bars
    $bars.A_Ns_t2=$nx
    $bars.B_Ns_t3=$ny
    if($boundary){$bars.E_Fi2=16; $rebar.layout='TAP_TRUNG_THEO_PHUONG_T2'; $rebar.boundary_length=300; $rebar.web_count=5}
    $rebar.bars=$bars
    if($closed){$rebar.stirrup_shape='Dai_LongKin'}
    $project.columns.Add($column)
    $config=$project.drawing_config
    $config.Lap_Type=$lap
    $config.Is_Auto_Group=$false
    $config.Is_Stirrup_Explode=$true
    $project.drawing_config=$config
    return $project
}
function On-Steel($pt,$polylines){
    foreach($curve in $polylines){
        $points=$curve.points
        for($i=1;$i -lt $points.Count;$i++){
            $a=$points[$i-1]; $b=$points[$i]
            if((Near $a.X $pt.X) -and (Near $a.Y $pt.Y)){return $true}
            if($curve.bulges.Count -ge $i -and -not (Near $curve.bulges[$i-1] 0)){continue}
            $dx=$b.X-$a.X; $dy=$b.Y-$a.Y
            if((Near ($dy*($pt.X-$a.X)) ($dx*($pt.Y-$a.Y))) -and $pt.X -ge ([Math]::Min($a.X,$b.X)-0.001) -and $pt.X -le ([Math]::Max($a.X,$b.X)+0.001) -and $pt.Y -ge ([Math]::Min($a.Y,$b.Y)-0.001) -and $pt.Y -le ([Math]::Max($a.Y,$b.Y)+0.001)){return $true}
        }
    }
    return $false
}
function Has-Tick($pt,$lines){
    foreach($ln in $lines){
        if($ln.color_index_cad -ne 3){continue}
        if((Near (($ln.start_point.X+$ln.end_point.X)/2) $pt.X) -and (Near (($ln.start_point.Y+$ln.end_point.Y)/2) $pt.Y)){return $true}
    }
    return $false
}
function Save-Detail($drawing,$left,$bottom,$cx,$cy,$fileName){
    $viewer=[kcs_drawingvisual.ctrDrawingVisual]::new()
    $w=900; $h=550; $headroom=475
    if($cy -gt $cx){$w=675; $h=875; $headroom=735}
    $viewer.Width=$w
    $viewer.Height=$h
    $viewer.config_DrawingScale=25
    $viewer.config_isWithThickness=$false
    $viewer.Measure([Windows.Size]::new($w,$h))
    $viewer.Arrange([Windows.Rect]::new(0,0,$w,$h))
    $viewer.UpdateLayout()
    $viewer.SYS_Viewport.ScreenWidth=$w
    $viewer.SYS_Viewport.ScreenHeight=$h
    $visualObjects=[kcs_rccd_core.clsRccdDrawingAdapter]::Convert_To_Visual($drawing)
    $viewer.Set_DrawingObjectData($visualObjects)
    $viewer.Zoom_Window($left-525,$bottom-250,$left+$cx+230,$bottom+$cy+$headroom,15)
    $image=[Windows.Media.Imaging.RenderTargetBitmap]::new($w,$h,96,96,[Windows.Media.PixelFormats]::Pbgra32)
    $image.Render($viewer)
    $png=[Windows.Media.Imaging.PngBitmapEncoder]::new()
    $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($image))
    $stream=[IO.File]::Create((Join-Path $testRoot $fileName))
    try{$png.Save($stream)}finally{$stream.Dispose()}
}
function Check-Drawing($drawing,$cx,$cy,$secondBar,$boundary,$expectTag,$renderName,$singleHorizontal=$false){
    $outlines=@($drawing | Where-Object {$_.layer -eq 'BORDER' -and $_.GetType().Name -eq 'cSTR_DrawingPolyline' -and $_.points.Count -eq 5 -and (Near ($_.points[1].X-$_.points[0].X) $cx) -and (Near ($_.points[2].Y-$_.points[0].Y) $cy)})
    Assert-Case ($outlines.Count -eq 1) ('concrete section count '+$outlines.Count)
    $left=$outlines[0].points[0].X; $bottom=$outlines[0].points[0].Y; $top=$bottom+$cy; $mid=($bottom+$top)/2
    $marks=@($drawing | Where-Object {$_.layer -eq 'SOTHEP_TEXT' -and $_.insertPoint.X -ge $left-590 -and $_.insertPoint.X -lt $left -and $_.insertPoint.Y -ge $bottom -and $_.insertPoint.Y -le $top+475})
    $main=@($marks | Where-Object text_string -ceq S1)
    $bar1=@($marks | Where-Object text_string -ceq '1')
    $bar2=@($marks | Where-Object text_string -ceq '2')
    Assert-Case ($main.Count -eq 1 -and $bar1.Count -eq 1 -and $bar2.Count -eq [int]$secondBar) 'unexpected main/longitudinal tag count'
    $highest=$bar1[0].insertPoint
    if($secondBar){$highest=$bar2[0].insertPoint}
    $p=$main[0].insertPoint
    $raised=$expectTag -in 'S3','S4','mixed'
    $expectedMainY=$mid
    if($raised){$expectedMainY=$highest.Y+125}
    Assert-Case ((Near $p.X $highest.X) -and (Near $p.Y $expectedMainY)) 'incorrect S1 row or left alignment'
    $lines=@($drawing | Where-Object {$_.layer -eq 'CHI' -and $_.GetType().Name -eq 'cSTR_DrawingLine'})
    $steel=@($drawing | Where-Object {$_.layer -eq 'STEEL' -and $_.GetType().Name -eq 'cSTR_DrawingPolyline' -and $_.points[0].X -ge $left -and $_.points[0].X -le $left+$cx -and $_.points[0].Y -ge $bottom -and $_.points[0].Y -le $top})
    function Horizontal-From($pos){
        $found=@($lines | Where-Object {(Near $_.start_point.X ($pos.X+62.5)) -and (Near $_.start_point.Y $pos.Y) -and (Near $_.end_point.Y $pos.Y)})
        Assert-Case ($found.Count -eq 1) 'missing or duplicate horizontal leader'
        return $found[0]
    }
    function Ticks-On-Run($run){
        return @($lines | Where-Object {$_.color_index_cad -eq 3 -and (Near (($_.start_point.Y+$_.end_point.Y)/2) $run.end_point.Y) -and (($_.start_point.X+$_.end_point.X)/2) -ge $left -and (($_.start_point.X+$_.end_point.X)/2) -le $run.end_point.X+0.001})
    }
    $mainRun=Horizontal-From $p
    if($boundary){
        $s2=@($marks | Where-Object text_string -ceq S2)
        Assert-Case ($s2.Count -eq 1 -and (Near $s2[0].insertPoint.Y $expectedMainY) -and (Near ($p.X-$s2[0].insertPoint.X) 125)) 'boundary S2 must accompany S1'
    }
    if($raised){
        $referenceRun=Horizontal-From $highest
        $elbow=$referenceRun.end_point
        $reference=@($lines | Where-Object {-not (Near $_.start_point.Y $_.end_point.Y) -and (((Near $_.start_point.X $elbow.X) -and (Near $_.start_point.Y $elbow.Y)) -or ((Near $_.end_point.X $elbow.X) -and (Near $_.end_point.Y $elbow.Y)))})
        Assert-Case ($reference.Count -eq 1) 'cannot identify the longitudinal leader to compare inclinations'
        $r=$reference[0]
        $slope=($r.end_point.X-$r.start_point.X)/($r.end_point.Y-$r.start_point.Y)
        $branches=@($lines | Where-Object {(Near $_.start_point.Y $p.Y) -and $_.end_point.Y -le $top -and $_.end_point.Y -ge $bottom -and $_.end_point.X -ge $left -and $_.end_point.X -le $left+$cx})
        $expectedCount=1
        if($boundary){$expectedCount=2}
        Assert-Case ($branches.Count -eq $expectedCount) 'main leader branch count'
        foreach($branch in $branches){
            Assert-Case ($branch.start_point.X -ge $mainRun.start_point.X -and $branch.start_point.X -le $mainRun.end_point.X) 'disconnected main branch'
            Assert-Case (Near ($branch.end_point.X-$branch.start_point.X) ($slope*($branch.end_point.Y-$branch.start_point.Y))) 'S1/S2 leader must be parallel to longitudinal leader'
            if(Near $branch.end_point.Y ($top-30)){
                $sameX=@($drawing | Where-Object {$_.layer -eq 'STEEL_SNODE' -and (Near $_.insertPoint.X $branch.end_point.X) -and $_.insertPoint.Y -gt $bottom -and $_.insertPoint.Y -lt $top})
                Assert-Case ($sameX.Count -eq 0) 'main hoop tick should lie between longitudinal bars'
            }
            Assert-Case ((On-Steel $branch.end_point $steel) -and (Has-Tick $branch.end_point $lines)) 'main leader misses the stirrup'
        }
    }elseif($singleHorizontal){
        $extra=@($lines | Where-Object {(Near $_.start_point.X $mainRun.end_point.X) -and (Near $_.start_point.Y $mid) -and (Near $_.end_point.X $mainRun.end_point.X) -and (-not (Near $_.end_point.Y $mid))})
        Assert-Case ($extra.Count -eq 1 -and (On-Steel $extra[0].end_point $steel) -and (Has-Tick $extra[0].end_point $lines)) 'a one-row open hoop needs a connector to its true elevation'
    }else{
        Assert-Case ((On-Steel $mainRun.end_point $steel) -and (Has-Tick $mainRun.end_point $lines)) 'centred main leader must reach the main hoop'
        $mainTicks=@(Ticks-On-Run $mainRun)
        $expectedCount=1
        if($boundary){$expectedCount=2}
        Assert-Case ($mainTicks.Count -eq $expectedCount) 'number of linked stirrups on the centred main row'
    }
    $s3=@($marks | Where-Object text_string -ceq S3)
    $s4=@($marks | Where-Object text_string -ceq S4)
    Assert-Case ($s3.Count -eq [int]($expectTag -in 'S3','mixed') -and $s4.Count -eq [int]($expectTag -in 'S4','mixed')) 'wrong transverse tie tags'
    $allAux=@($drawing | Where-Object {$_.layer -eq 'SOTHEP_TEXT' -and $_.text_string -in 'S3','S4' -and $_.insertPoint.X -ge $left-590 -and $_.insertPoint.X -lt $left+$cx -and $_.insertPoint.Y -ge $bottom -and $_.insertPoint.Y -le $top+750})
    Assert-Case ($allAux.Count -eq ($s3.Count+$s4.Count)) 'duplicate or vertical secondary mark'
    $centerMarks=$main
    $centerRun=$mainRun
    if($raised){
        $centerMarks=@(($s3+$s4) | Sort-Object {$_.insertPoint.X})
        $right=$centerMarks[-1].insertPoint
        Assert-Case (Near $right.X $p.X) 'side row must align with the main tag'
        $centerRun=Horizontal-From $right
        if($expectTag -eq 'mixed'){Assert-Case (Near ($right.X-$centerMarks[0].insertPoint.X) 125) 'combined S3/S4 tags should sit next to one another'}
        Assert-Case ((On-Steel $centerRun.end_point $steel) -and (Has-Tick $centerRun.end_point $lines)) 'transverse leader misses rebar'
        foreach($tick in @(Ticks-On-Run $centerRun)){
            $point=[kcs_common.clsSYS_TYPE+cSTR_Point]::new(($tick.start_point.X+$tick.end_point.X)/2,$mid)
            Assert-Case (On-Steel $point $steel) 'a secondary slash misses its tie'
        }
    }
    foreach($mark in $centerMarks){
        $pos=$mark.insertPoint
        $ring=@($drawing | Where-Object {$_.layer -eq 'SOTHEP_CIRCLE' -and (Near $_.center_point.X $pos.X) -and (Near $_.center_point.Y $mid)})
        Assert-Case ((Near ($pos.Y-$bottom) ($top-$pos.Y)) -and (Near $mark.rotate 0) -and $ring.Count -eq 1) 'tag and ring should both be centred at half section height'
    }
    Assert-Case ((Near $centerRun.start_point.Y $mid) -and (Near $centerRun.end_point.Y $mid)) 'leader must be horizontal at half section height'
    if($renderName){Save-Detail $drawing $left $bottom $cx $cy $renderName}
}
$cases=@(
    @{name='Wall closed ties 1000x300';shape=3;cx=1000;cy=300;nx=9;ny=2;lap=2;closed=1;tag='S4'},
    @{name='Wall with both S3 and S4';shape=3;cx=1000;cy=300;nx=9;ny=2;lap=2;mixed=1;tag='mixed'},
    @{name='Wall with main hoop only';shape=3;cx=1000;cy=300;nx=9;ny=2;lap=2;noTies=1;tag='none'},
    @{name='Boundary wall with closed ties';shape=3;cx=1800;cy=350;nx=3;ny=3;lap=2;boundary=1;closed=1;tag='S4'},
    @{name='Boundary wall without auxiliary ties';shape=3;cx=1800;cy=301;nx=3;ny=3;lap=2;boundary=1;noTies=1;tag='none'},
    @{name='Rectangular main hoop only, odd depth';shape=1;cx=450;cy=551;nx=3;ny=3;lap=1;tag='none'},
    @{name='Rectangular with S5 only';shape=1;cx=400;cy=801;nx=3;ny=7;lap=2;xMark='S5';tag='none'},
    @{name='Rectangular with S6 only';shape=1;cx=401;cy=800;nx=3;ny=7;lap=2;closed=1;xMark='S6';tag='none'},
    @{name='REC_2 below threshold with stale Y tie';shape=4;cx=499;cy=601;nx=3;ny=3;lap=2;stale=1;tag='none'},
    @{name='Legacy rectangular with one horizontal bar row';shape=1;cx=520;cy=340;nx=5;ny=2;lap=1;legacy='horizontal';tag='none'},
    @{name='Legacy rectangular with one vertical bar row';shape=1;cx=520;cy=341;nx=2;ny=5;lap=1;legacy='vertical';tag='none'},
    @{name='Wall 1000x300, two rows';shape=3;cx=1000;cy=300;nx=9;ny=2;lap=2;tag='S3';image='Vach-1000x300-ho-so.png'},
    @{name='Wall 1200x250, one row, raised top';shape=3;cx=1200;cy=250;nx=7;ny=2;lap=1;offset=1000;tag='S3'},
    @{name='Wall boundary groups';shape=3;cx=1800;cy=300;nx=3;ny=3;lap=1;boundary=1;tag='S3'},
    @{name='Rectangular 500x500, one row';shape=1;cx=500;cy=500;nx=5;ny=2;lap=1;tag='S3'},
    @{name='Rectangular 500x800, two rows';shape=1;cx=500;cy=800;nx=7;ny=3;lap=2;tag='S3'},
    @{name='Rectangular closed ties only';shape=1;cx=600;cy=650;nx=5;ny=2;lap=2;closed=1;tag='S4'},
    @{name='Rectangular with mixed ties';shape=1;cx=900;cy=650;nx=7;ny=2;lap=2;mixed=1;tag='mixed'},
    @{name='REC_2 600x800, two rows';shape=4;cx=600;cy=800;nx=3;ny=2;lap=2;tag='S3';image='Cot-chu-nhat-600x800-ho-so.png'},
    @{name='REC_2 at 500 mm, one row';shape=4;cx=500;cy=600;nx=3;ny=2;lap=1;tag='S3'},
    @{name='REC_2 below 500 mm';shape=4;cx=499;cy=600;nx=3;ny=2;lap=2;tag='none'},
    @{name='REC_2 with leftover auxiliary tie record';shape=4;cx=600;cy=800;nx=3;ny=2;lap=2;stale=1;tag='S3'}
)
foreach($c in $cases){
    $caseName=$c.name
    $project=New-Project $c.shape $c.cx $c.cy $c.nx $c.ny $c.lap ([bool]$c.boundary) ([bool]$c.closed) ([int]$c.offset)
    if($c.noTies -or $c.legacy){
        $source=[kcs_rccd_core.clsRccdCadDrawingEngine]::new($project)
        $flags=[Reflection.BindingFlags]'NonPublic,Instance'
        $type=$source.GetType()
        $stories=$type.GetField('Data_Story_Table',$flags).GetValue($source)
        $columns=$type.GetField('Data_Column_Table',$flags).GetValue($source)
        $rows=$type.GetField('Data_Column_Line_Table',$flags).GetValue($source).Copy()
        $ties=$type.GetField('Data_Column_Line_SubStirrup_Table',$flags).GetValue($source).Clone()
        if($c.legacy -eq 'horizontal'){$rows.Rows[0]['rebar_ncy']=1}
        if($c.legacy -eq 'vertical'){$rows.Rows[0]['rebar_ncx']=1}
        $engine=[kcs_rccd_core.clsRccdCadDrawingEngine]::new($stories,$columns,$rows,$ties,$project.drawing_config,$project.foundation_level_mm,$null,$null)
        $pages=$engine.Build_Pages()
    }elseif($c.mixed -or $c.stale){
        $engine=[kcs_rccd_core.clsRccdCadDrawingEngine]::new($project)
        $table=$engine.GetType().GetField('Data_Column_Line_SubStirrup_Table',[Reflection.BindingFlags]'NonPublic,Instance').GetValue($engine)
        if($c.mixed){
            $tie=$table.Rows[$table.Rows.Count-1]
            $tie['type']=[rccd_common.clsSYS_VAR]::SYS_ID_STIRRUP_TYPE_01_DAIKIN
            $tie['bar_id1']=4; $tie['bar_id2']=6
        }else{
            [void]$table.Rows.Add(1,$project.columns[0].id,1,[rccd_common.clsSYS_VAR]::SYS_ID_DIRECTION_02_Y,[rccd_common.clsSYS_VAR]::SYS_ID_STIRRUP_TYPE_02_DAIMOC,1,1)
        }
        $pages=$engine.Build_Pages()
    }else{
        $drawingService=[kcs_rccd_core.clsRccdDrawingService]::new()
        $pages=$drawingService.Build_Drawing_Pages($project)
        Assert-Case ($null -ne $pages) ('could not build dossier: '+($drawingService.msg_error -join ' / '))
    }
    Assert-Case ($pages.Count -eq 1) 'expected one page'
    Check-Drawing $pages[0] $c.cx $c.cy ($c.lap -eq 2 -or $c.boundary) ([bool]$c.boundary) $c.tag $c.image ($c.legacy -eq 'horizontal')
    if($c.xMark){
        $transverse=@($pages[0] | Where-Object {$_.layer -eq 'SOTHEP_TEXT' -and $_.text_string -ceq $c.xMark})
        Assert-Case ($transverse.Count -gt 0) 'missing X-direction annotation in the fixture'
    }
    Write-Output ('PASS '+$caseName)
}
$caseName='Wall with changing bar groups over two storeys'
$project=New-Project 3 1000 300 9 2 2 $false $false 0
$upper=[kcs_common.clsSYS_TYPE+cSTR_Story_byLevel]::new()
$upper.id=2
$upper.label='Tầng 2'
$upper.level=7800
$project.stories.Add($upper)
$col=$project.columns[0]
$upperSection=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($col.sections[0]),$col.sections[0].GetType())
$upperSection.level_id=2
$upperSection.section.cx=800
$upperSection.section.cy=350
$col.sections.Add($upperSection)
$upperRebar=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($col.reinforcement[0]),$col.reinforcement[0].GetType())
$upperRebar.level_id=2
$upperBars=$upperRebar.bars
$upperBars.A_Ns_t2=7
$upperRebar.bars=$upperBars
$col.reinforcement.Add($upperRebar)
$service=[kcs_rccd_core.clsRccdDrawingService]::new()
$pages=$service.Build_Drawing_Pages($project)
Assert-Case ($null -ne $pages -and $pages.Count -eq 1) ('multi-storey build: '+($service.msg_error -join ' / '))
Check-Drawing $pages[0] 1000 300 $true $false 'S3' $null
Check-Drawing $pages[0] 800 350 $true $false 'S3' $null
$bar2a=@($pages[0] | Where-Object {$_.layer -eq 'SOTHEP_TEXT' -and $_.text_string -ceq '2a'})
Assert-Case ($bar2a.Count -ge 1) 'missing reduced bar groups'
Write-Output ('PASS '+$caseName)
$caseName='Neighbouring storeys switch from raised S1 to centred S1'
$upperBars=$upperRebar.bars
$upperBars.A_Ns_t2=4
$upperRebar.bars=$upperBars
$pages=$service.Build_Drawing_Pages($project)
Assert-Case ($null -ne $pages -and $pages.Count -eq 1) ('multi-storey transition: '+($service.msg_error -join ' / '))
Check-Drawing $pages[0] 1000 300 $true $false 'S3' $null
Check-Drawing $pages[0] 800 350 $true $false 'none' $null
Write-Output ('PASS '+$caseName)
