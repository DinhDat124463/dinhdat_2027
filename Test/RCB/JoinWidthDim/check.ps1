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
$r=$null
if(![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam($b.Model,$cfg,$p.SectionNoteSettings,[ref]$r,[ref]$messages,$p.CommonDrawingConfig)){throw ($messages -join ' ')}
$flags=[Reflection.BindingFlags]'Static,NonPublic'
$t=[kcs_rcb_core.clsRCB_RebarJoin]
$layers=$t.GetMethod('Get_Joined_Layers',$flags).Invoke($null,[object[]]@($r,$cfg))
$draw=$t.GetMethod('Draw_Joined_Layer',$flags).Invoke($null,[object[]]@($layers[0],$r,'D2N',$sectionScale,25))
$factor=$sectionScale/25.0
$layer=$layers[0]
if($layer.LeftCenter -ne 150-$leftDx -or $layer.RightCenter -ne 250-$rightDx){throw 'Dx not reflected in preview'}
$measure=[kcs_rcb_core.clsRCB_RebarJoin].Assembly.GetType('kcs_rcb_core.clsRCB_RebarNotes').GetMethod('Get_Note_Bounds',$flags)
$notes=@($draw | Where-Object {$_.xdata -like 'RCB_JOIN_NOTE_*'})
foreach($bank in @($notes | Group-Object {if($_.GetType().Name -eq 'cSTR_DrawingCircle'){$_.center_point.X}else{'other'}} | Where-Object Name -ne 'other')){
 $ring=$bank.Group | Sort-Object {$_.center_point.Y} | Select-Object -First 1
 $center=$layer.RightCenter;$width=$layer.RightWidth
 if($ring.center_point.X -lt $layer.LeftFace*$factor){$center=$layer.LeftCenter;$width=$layer.LeftWidth}
 $gap=($ring.center_point.Y-$ring.radius)/$factor-($center+$width/2)
 if([math]::Abs($gap-100) -gt 0.001){throw "Incorrect concrete clearance $gap"}
}
$dims=@($draw | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingDIM' -and $_.type.ToString() -eq 'Dimension_Y'})
$expected=@(@((-$leftDx),(300-$leftDx)),@((-$rightDx),(500-$rightDx)))
if($dims.Count -ne 2){throw 'Missing width dimensions'}
for($i=0;$i -lt 2;$i++){
 if([math]::Abs($dims[$i].y1/$factor-$expected[$i][0]) -gt 0.001 -or [math]::Abs($dims[$i].y2/$factor-$expected[$i][1]) -gt 0.001){throw 'DIM does not follow Dx'}
}
# Full geometry intersects each span face at expected shifted positions; compare against the centred source rows.
foreach($bar in $layer.Bars){
 foreach($point in $bar.Points){
  if(($bar.JoinId -gt 0 -or $bar.IsLeft) -and $point.X -ge $layer.MinimumX -and $point.X -lt $layer.LeftFace-0.001){
   if($point.Y -lt -$leftDx -or $point.Y -gt 300-$leftDx){throw 'Left steel outside shifted beam'}
  }elseif(($bar.JoinId -gt 0 -or -not $bar.IsLeft) -and $point.X -le $layer.MaximumX -and $point.X -gt $layer.RightFace+0.001){
   if($point.Y -lt -$rightDx -or $point.Y -gt 500-$rightDx){throw 'Right steel outside shifted beam'}
  }
 }
}
$preview=[kcs_rcb_core.clsRCB_DrawingXData]::Create_Preview_Drawing($draw)
$bitmap=$null;$context=$null
if(![kcs_rcb_app.clsRCB_PlanCad]::Try_Prepare($preview,[ref]$bitmap,[ref]$context,$messages,$false)){throw ($messages -join ' ')}
$enc=[Windows.Media.Imaging.PngBitmapEncoder]::new()
$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
$file=[IO.File]::Create((Join-Path $PSScriptRoot "dx-$leftDx-$rightDx-scale-$sectionScale.png"))
try{$enc.Save($file)}finally{$file.Dispose()}
"PASS Dx=$leftDx/$rightDx scale=${sectionScale}: centres=$($layer.LeftCenter)/$($layer.RightCenter), steel within shifted concrete, width DIM and 100mm clearance"





$dims=@($draw | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingDIM' -and $_.type.ToString() -eq 'Dimension_Y'})
$h=[kcs_common.Helper_KCSConfig]::Get_TextHeight(25)
for($i=0;$i -lt 2;$i++){
 $dim=$dims[$i];$side=[int]$dim.dim_side
 $edge=$layer.MinimumX*$factor
 if($i -eq 1){$edge=$layer.MaximumX*$factor}
 $lineX=$dim.x1-$side*$dim.dim_foot
 $offset=[math]::Abs($lineX-$edge)
 if([math]::Abs($offset-4*$h) -gt 0.001){throw 'Unequal dimension offset'}
 if([math]::Abs($dim.dim_foot-2*$h) -gt 0.001){throw 'Witness not shortened'}
 if([math]::Abs(($dim.y2-$dim.y1)/$factor-@(300,500)[$i]) -gt 0.001){throw 'Width changed'}
}
'PASS: symmetric offset 4h, witness length 2h, width values unchanged.'
