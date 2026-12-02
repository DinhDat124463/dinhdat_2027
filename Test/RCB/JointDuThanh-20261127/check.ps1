param([decimal]$leftDx=150,[decimal]$rightDx=250,[int]$sectionScale=25,[int]$joinCount=3)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$bin='D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\bin\Debug'
foreach($lib in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_common_wpf.dll','kcs_drawingvisual.dll','kcs_rcb_core.dll','kcs_rcb_app.exe'){
    [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib))
}
$app=[Windows.Application]::new()
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$messages=[Collections.Generic.List[string]]::new()
$sourceFile='D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26'
$fileHash=[Convert]::ToBase64String([Security.Cryptography.SHA256]::Create().ComputeHash([IO.File]::ReadAllBytes($sourceFile)))
$project=$null
if(![kcs_rcb_core.clsRCB_ProjectStore]::Try_Load($sourceFile,[ref]$project,[ref]$messages)){throw ($messages -join ' ')}
$settings=$project.RenderSettings
$settings.Normalize()
$settings.Misc.InsertRebarJoinDetails=$true
$settings.Misc.ShowSectionAxes=$true
[kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings=$settings
$beam=$project.Floors[0].Beams[0]
$beam.Model.List_Beam[0].Section.Dx=$leftDx
$beam.Model.List_Beam[1].Section.Dx=$rightDx
$beam.Model.SectionAxisLabel='A'
$beam.SavedDrawing=$null
while($beam.Model.RebarJoins.Count -gt $joinCount){$beam.Model.RebarJoins.RemoveAt($beam.Model.RebarJoins.Count-1)}
if($joinCount -eq 4){
    $link=$beam.Model.RebarJoins[2]
    $copy=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($link),$link.GetType())
    $copy.id=4
    $copy.LeftBar.RowIndex=3
    $copy.RightBar.RowIndex=3
    $beam.Model.RebarJoins.Add($copy)
}
$modelBefore=[Newtonsoft.Json.JsonConvert]::SerializeObject($beam.Model)
$rendered=$null
if(![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam($beam.Model,$settings,$project.SectionNoteSettings,[ref]$rendered,[ref]$messages,$project.CommonDrawingConfig)){throw ($messages -join ' ')}
$flags=[Reflection.BindingFlags]'Static,NonPublic'
$joinType=[kcs_rcb_core.clsRCB_RebarJoin]
$layers=$joinType.GetMethod('Get_Joined_Layers',$flags).Invoke($null,[object[]]@($rendered,$settings))
if($layers.Count -ne 1){throw 'Expected one joint layer'}
$layer=$layers[0]
$sourceBefore=[Newtonsoft.Json.JsonConvert]::SerializeObject($layer)
$barsBefore=[Newtonsoft.Json.JsonConvert]::SerializeObject($rendered.RenderedBars)
$drawing=$joinType.GetMethod('Draw_Joined_Layer',$flags).Invoke($null,[object[]]@($layer,$rendered,$beam.Name,$sectionScale,25))
$factor=$sectionScale/25.0
$leftFace=$layer.LeftFace*$factor
$rightFace=$layer.RightFace*$factor
$steel=@($drawing | Where-Object {$_.layer.ToString() -eq 'STEEL'})
$leftStation=$leftFace-10*$factor
$rightStation=$rightFace+10*$factor
$leftPaths=@($steel | Where-Object {($_.points.X | Measure-Object -Minimum).Minimum -lt $leftStation -and ($_.points.X | Measure-Object -Maximum).Maximum -gt $leftStation})
$rightPaths=@($steel | Where-Object {($_.points.X | Measure-Object -Minimum).Minimum -lt $rightStation -and ($_.points.X | Measure-Object -Maximum).Maximum -gt $rightStation})
$through=@($steel | Where-Object {($_.points.X | Measure-Object -Minimum).Minimum -lt $leftFace -and ($_.points.X | Measure-Object -Maximum).Maximum -gt $rightFace})
$leftFree=@($steel | Where-Object {[math]::Abs(($_.points.X | Measure-Object -Maximum).Maximum-$leftFace) -lt 0.001})
$rightFree=@($steel | Where-Object {[math]::Abs(($_.points.X | Measure-Object -Minimum).Minimum-$rightFace) -lt 0.001})
if($leftPaths.Count -ne 4 -or $rightPaths.Count -ne 4){throw "Expected 4 bars on each side, got $($leftPaths.Count)/$($rightPaths.Count)"}
if($through.Count -ne $joinCount){throw "Expected $joinCount continuous bars, got $($through.Count)"}
if($leftFree.Count -ne 4-$joinCount -or $rightFree.Count -ne 4-$joinCount){throw 'Unjoined bar ends do not stay separate'}
if($steel.Count -ne 8-$joinCount){throw 'Missing or duplicate steel paths'}
"PASS: 4 bars per side; $joinCount continuous; $(4-$joinCount) separate per side."
$labels=@($drawing | Where-Object {$_.layer.ToString() -eq 'SOTHEP_TEXT' -and $_.text_string -notmatch 'Ø|%%c|Φ|⌀'})
$marks=@($layer.Bars.Mark | Sort-Object -Unique)
if((@($labels.text_string | Sort-Object -Unique) -join '|') -ne ($marks -join '|')){throw 'Missing mark labels'}
if($joinCount -lt 4){
    $unjoinedMarks=@($layer.Bars | Where-Object {$_.JoinId -eq 0} | Select-Object -ExpandProperty Mark -Unique)
    foreach($mark in $unjoinedMarks){
        $remaining=@($labels | Where-Object {$_.text_string -eq $mark})
        if($remaining.Count -ne 2){throw 'Unjoined notes must be separate on both sides'}
        if(@($remaining | Where-Object {$_.insertPoint.X -lt $leftFace}).Count -ne 1 -or @($remaining | Where-Object {$_.insertPoint.X -gt $rightFace}).Count -ne 1){throw 'Unjoined notes placed on wrong side'}
    }
}
"PASS: joined and unjoined marks present; remaining bar notes separated by side."
foreach($path in $steel){
    foreach($point in $path.points){
        $matches=0
        foreach($bar in $layer.Bars){
            for($i=1;$i -lt $bar.Points.Count;$i++){
                $a=$bar.Points[$i-1];$b=$bar.Points[$i];$x=$point.X/$factor
                if($x -lt [math]::Min($a.X,$b.X)-0.001 -or $x -gt [math]::Max($a.X,$b.X)+0.001 -or [math]::Abs($b.X-$a.X) -lt 0.001){continue}
                $y=$a.Y+($b.Y-$a.Y)*($x-$a.X)/($b.X-$a.X)
                if([math]::Abs($point.Y/$factor+$y) -lt 0.001){$matches++}
            }
        }
        if($matches -eq 0){throw 'Drawing moved a physical rebar'}
    }
}
$again=$joinType.GetMethod('Draw_Joined_Layer',$flags).Invoke($null,[object[]]@($layer,$rendered,$beam.Name,$sectionScale,25))
if([Newtonsoft.Json.JsonConvert]::SerializeObject($drawing) -ne [Newtonsoft.Json.JsonConvert]::SerializeObject($again)){throw 'Repeat rendering changed output'}
if([Newtonsoft.Json.JsonConvert]::SerializeObject($layer) -ne $sourceBefore){throw 'Cached preview mutated'}
if([Newtonsoft.Json.JsonConvert]::SerializeObject($rendered.RenderedBars) -ne $barsBefore){throw 'Physical rebar mutated'}
$full=$null
if(![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam_Sheet($beam,$settings,$project.SectionNoteSettings,[ref]$full,[ref]$messages,$project.CommonDrawingConfig)){throw ($messages -join ' ')}
$fullSteel=@($full.Drawing | Where-Object {$_.layer.ToString() -eq 'STEEL' -and $_.xdata -like 'RCB_JOIN_*'})
if($fullSteel.Count -ne $steel.Count){throw "Full drawing has $($fullSteel.Count) joint paths, expected $($steel.Count)"}
$splitSection=[kcs_rcb_core.clsRCB_SplitDrawing].GetMethod('Create_Join_Section',$flags).Invoke($null,[object[]]@($beam,$rendered,$layer,25,$settings,$project.SectionNoteSettings,$sectionScale))
$splitSteel=@($splitSection.Drawing | Where-Object {$_.layer.ToString() -eq 'STEEL'})
if($splitSteel.Count -ne $steel.Count){throw 'Split drawing lost bars'}
"PASS: complete drawing and split section contain all $($steel.Count) steel paths."
$settings.Misc.InsertRebarJoinDetails=$false
$hidden=$joinType.GetMethod('Get_Joined_Layers',$flags).Invoke($null,[object[]]@($rendered,$settings))
if($hidden.Count -ne 0){throw 'Disabled joint details should stay hidden'}
$settings.Misc.InsertRebarJoinDetails=$true
if([Newtonsoft.Json.JsonConvert]::SerializeObject($beam.Model) -ne $modelBefore){throw 'Source model mutated'}
if([Convert]::ToBase64String([Security.Cryptography.SHA256]::Create().ComputeHash([IO.File]::ReadAllBytes($sourceFile))) -ne $fileHash){throw 'Saved project changed'}
$reload=$null
if(![kcs_rcb_core.clsRCB_ProjectStore]::Try_Load($sourceFile,[ref]$reload,[ref]$messages)){throw ($messages -join ' ')}
if($reload.Floors[0].Beams[0].Model.RebarJoins.Count -ne 3){throw 'Stored joins changed'}
"PASS: source model, cached rows, saved file and stored joins unchanged; repeat and visibility toggle stable."
$preview=[kcs_rcb_core.clsRCB_DrawingXData]::Create_Preview_Drawing($drawing)
$bitmap=$null;$context=$null
if(![kcs_rcb_app.clsRCB_PlanCad]::Try_Prepare($preview,[ref]$bitmap,[ref]$context,$messages,$false)){throw ($messages -join ' ')}
$encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new()
$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
$path=Join-Path $PSScriptRoot "joint-$joinCount-dx-$leftDx-$rightDx-scale-$sectionScale.png"
$stream=[IO.File]::Create($path)
try{$encoder.Save($stream)}finally{$stream.Dispose()}
"PASS native render: $path"
