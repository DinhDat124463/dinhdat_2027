param([decimal]$leftDx=150,[decimal]$rightDx=250,[int]$sectionScale=25)
$config="Debug"; $leftOffset=0; $axisName="2"
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$bin='D:/kcs-devteam-2027/detailing-softs/rcb/2026/kcs_rcb_app/bin/Debug'
foreach($lib in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_common_wpf.dll','kcs_drawingvisual.dll','kcs_rcb_core.dll','kcs_rcb_app.exe'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib))}
$app=[Windows.Application]::new()
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$messages=[Collections.Generic.List[string]]::new()
$p=$null
if(![kcs_rcb_core.clsRCB_ProjectStore]::Try_Load('D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26',[ref]$p,[ref]$messages)){throw ($messages -join ' ')}
$cfg=$p.RenderSettings
$cfg.Normalize()
$cfg.Misc.InsertRebarJoinDetails=$true
[kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings=$cfg
$b=$p.Floors[0].Beams[0]
$b.Model.List_Beam[1].Length=6000
$b.Model.List_Support[1].section.Dx=$leftOffset
$b.SavedDrawing=$null
$b.Model.LabelAxit[1]=$axisName
$b.Model.List_Beam[0].Section.Dx=$leftDx
$b.Model.List_Beam[1].Section.Dx=$rightDx
$b.Model.SectionAxisLabel='A'
$cfg.Misc.ShowSectionAxes=$true
$r=$null
if(![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam($b.Model,$cfg,$p.SectionNoteSettings,[ref]$r,[ref]$messages,$p.CommonDrawingConfig)){throw ($messages -join ' ')}
$flags=[Reflection.BindingFlags]'Static,NonPublic'
$t=[kcs_rcb_core.clsRCB_RebarJoin]
$layers=$t.GetMethod('Get_Joined_Layers',$flags).Invoke($null,[object[]]@($r,$cfg))
$before=[Newtonsoft.Json.JsonConvert]::SerializeObject($r.RenderedBars)
$sourceBefore=[Newtonsoft.Json.JsonConvert]::SerializeObject($layers[0])
$draw=$t.GetMethod('Draw_Joined_Layer',$flags).Invoke($null,[object[]]@($layers[0],$r,'D2N',$sectionScale,25))
if([Newtonsoft.Json.JsonConvert]::SerializeObject($r.RenderedBars) -ne $before){throw 'Physical 3D steel mutated'}
if([Newtonsoft.Json.JsonConvert]::SerializeObject($layers[0]) -ne $sourceBefore){throw 'Source preview mutated'}
$factor=$sectionScale/25.0
$axes=@($draw | Where-Object {$_.layer.ToString() -eq 'AXIS' -and $_.GetType().Name -eq 'cSTR_DrawingLine'})
$horizontal=@($axes | Where-Object {[math]::Abs($_.start_point.Y) -lt 0.001 -and [math]::Abs($_.end_point.Y) -lt 0.001})
if($horizontal.Count -ne 1){throw 'Missing horizontal A axis at Y=0'}
if($horizontal[0].line_type.ToString() -ne 'byLayer' -or $horizontal[0].stroke_color.ToString() -ne 'None'){throw 'Axis overrides layer style'}
if(@($draw | Where-Object {$_.layer.ToString() -eq 'AXIS_LABEL' -and $_.text_string -eq 'A'}).Count -ne 1){throw 'Missing A label'}
$dims=@($draw | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingDIM' -and $_.type.ToString() -eq 'Dimension_Y'})
$expected=@(@(($leftDx-300),$leftDx),@(($rightDx-500),$rightDx))
for($i=0;$i -lt 2;$i++){
 if([math]::Abs($dims[$i].y1/$factor-$expected[$i][0]) -gt 0.001 -or [math]::Abs($dims[$i].y2/$factor-$expected[$i][1]) -gt 0.001){throw 'Wrong projected width/Dx endpoints'}
}
foreach($steel in @($draw | Where-Object {$_.layer.ToString() -eq 'STEEL'})){
 foreach($point in $steel.points){
  $matches=0
  foreach($bar in $layers[0].Bars){
   for($i=1;$i -lt $bar.Points.Count;$i++){
    $a=$bar.Points[$i-1];$z=$bar.Points[$i];$x=$point.X/$factor
    if($x -lt [math]::Min($a.X,$z.X)-0.001 -or $x -gt [math]::Max($a.X,$z.X)+0.001){continue}
    if([math]::Abs($z.X-$a.X) -lt 0.001){continue}
    $physicalY=$a.Y+($z.Y-$a.Y)*($x-$a.X)/($z.X-$a.X)
    if([math]::Abs($point.Y/$factor+$physicalY) -lt 0.001){$matches++}
   }
  }
  if($matches -eq 0){throw 'Steel projection disagrees with unchanged 3D source'}
 }
}
$again=$t.GetMethod('Draw_Joined_Layer',$flags).Invoke($null,[object[]]@($layers[0],$r,'D2N',$sectionScale,25))
if([Newtonsoft.Json.JsonConvert]::SerializeObject($draw) -ne [Newtonsoft.Json.JsonConvert]::SerializeObject($again)){throw 'Projection differs on repeat draw'}
$noteCircles=@($draw | Where-Object {$_.layer.ToString() -eq 'SOTHEP_CIRCLE'})
foreach($bank in @($noteCircles | Group-Object {$_.center_point.X})){
 $ring=$bank.Group | Sort-Object {$_.center_point.Y} | Select-Object -First 1
 $top=$rightDx
 if($ring.center_point.X -lt $layers[0].LeftFace*$factor){$top=$leftDx}
 $clearance=($ring.center_point.Y-$ring.radius)/$factor-$top
 if([math]::Abs($clearance-100) -gt 0.001){throw "Projected note gap $clearance"}
}
$aCircle=@($draw | Where-Object {$_.layer.ToString() -eq 'AXIS_CIRCLE' -and [math]::Abs($_.center_point.Y) -lt 0.001})[0]
if($null -eq $aCircle){throw 'Missing A circle'}
$obstacles=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
foreach($item in $draw){
 if($item.xdata -like 'RCB_JOIN_NOTE_*' -or $item.GetType().Name -eq 'cSTR_DrawingDIM'){[void]$obstacles.Add($item)}
}
$primitives=[kcs_rcb_core.clsRCB_DrawingXData]::Create_Preview_Drawing($obstacles)
$bounds=[kcs_rcb_core.clsRCB_FloorRenderer]::Get_Preview_Bounds($primitives)
$clearance=$bounds.Left-($aCircle.center_point.X+$aCircle.radius)
if($clearance -lt 2*$aCircle.radius-0.001){throw "A too near DIM/notes: $clearance"}
"PASS A circle clearance to DIM and notes = $clearance mm"
$joined=@($layers[0].Bars | Where-Object {$_.JoinId -gt 0})
$unjoined=@($layers[0].Bars | Where-Object {$_.JoinId -eq 0})
if($unjoined.Count -eq 0){throw 'Fixture must include unjoined source bars'}
$steel=@($draw | Where-Object {$_.layer.ToString() -eq 'STEEL'})
if($steel.Count -ne $joined.Count){throw "Expected $($joined.Count) joined paths, got $($steel.Count)"}
$labels=@($draw | Where-Object {$_.layer.ToString() -eq 'SOTHEP_TEXT' -and $_.text_string -notmatch 'Ø|%%c|Φ|⌀'})
$expected=@($joined.Mark | Sort-Object -Unique)
$actual=@($labels.text_string | Sort-Object -Unique)
if(($expected -join '|') -ne ($actual -join '|')){throw "Unexpected note labels $($actual -join ',')"}
"PASS: $($joined.Count) joined bars and matching labels only; $($unjoined.Count) unjoined source bars retained."
$preview=[kcs_rcb_core.clsRCB_DrawingXData]::Create_Preview_Drawing($draw)
$bitmap=$null;$context=$null
if(![kcs_rcb_app.clsRCB_PlanCad]::Try_Prepare($preview,[ref]$bitmap,[ref]$context,$messages,$false)){throw ($messages -join ' ')}
$enc=[Windows.Media.Imaging.PngBitmapEncoder]::new();$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
$file=[IO.File]::Create((Join-Path $PSScriptRoot "joint-A-dx-$leftDx-$rightDx-scale-$sectionScale.png"))
try{$enc.Save($file)}finally{$file.Dispose()}
"PASS Dx=$leftDx/$rightDx scale=$sectionScale : axis A at 0, projection matches Dx and unchanged 3D steel; repeat stable"



