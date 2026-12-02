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
$r=$null
if(![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam($b.Model,$cfg,$p.SectionNoteSettings,[ref]$r,[ref]$messages,$p.CommonDrawingConfig)){throw ($messages -join ' ')}
$flags=[Reflection.BindingFlags]'Static,NonPublic'
$t=[kcs_rcb_core.clsRCB_RebarJoin]
$layers=$t.GetMethod('Get_Joined_Layers',$flags).Invoke($null,[object[]]@($r,$cfg))
$draw=$t.GetMethod('Draw_Joined_Layer',$flags).Invoke($null,[object[]]@($layers[0],$r,'D2N',25,25))
$texts=@($draw | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingText'})
if($texts | Where-Object {$_.text_string -match 'L='}){throw 'Length still shown'}
$notes=@($draw | Where-Object {$_.xdata -like 'RCB_JOIN_NOTE_*'})
$circles=@($notes | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingCircle'})
$xs=@($circles | ForEach-Object {$_.center_point.X} | Sort-Object -Unique)
if($xs.Count -ne 2){throw "Expected two aligned columns, got $($xs -join ',')"}
$preview=[kcs_rcb_core.clsRCB_DrawingXData]::Create_Preview_Drawing($draw)
$bitmap=$null;$context=$null
if(![kcs_rcb_app.clsRCB_PlanCad]::Try_Prepare($preview,[ref]$bitmap,[ref]$context,$messages,$false)){throw ($messages -join ' ')}
$enc=[Windows.Media.Imaging.PngBitmapEncoder]::new()
$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
$file=[IO.File]::Create((Join-Path $PSScriptRoot 'notes.png'))
try{$enc.Save($file)}finally{$file.Dispose()}
"PASS: no length caption; note circles aligned on two columns: $($xs -join ', ')"
foreach($item in $notes){
 $expected=switch($item.GetType().Name){
 'cSTR_DrawingText' {'SOTHEP_TEXT'}
 'cSTR_DrawingCircle' {'SOTHEP_CIRCLE'}
 'cSTR_DrawingLine' {'CHI'}
 'cSTR_DrawingPolyline' {'CHI'}
 default {throw "Unexpected note type $($item.GetType().Name)"}
 }
 if($item.layer.ToString() -ne $expected){throw "Wrong layer $($item.layer), expected $expected"}
}
if(@($draw | Where-Object {$_.layer.ToString() -eq 'STEEL'}).Count -eq 0){throw 'Missing steel'}
$notes | Group-Object {$_.GetType().Name + ': ' + $_.layer} | Select-Object Count,Name | Format-Table
'PASS: steel and all note layers verified'

$measure=[kcs_rcb_core.clsRCB_RebarJoin].Assembly.GetType('kcs_rcb_core.clsRCB_RebarNotes').GetMethod('Get_Note_Bounds',$flags)
foreach($scale in @(25,50,75)){
 $detail=$t.GetMethod('Draw_Joined_Layer',$flags).Invoke($null,[object[]]@($layers[0],$r,'D2N',$scale,25))
 $factor=$scale/25.0
 $rows=@($detail | Where-Object {$_.xdata -like 'RCB_JOIN_NOTE_*'} | Group-Object xdata)
 $banks=$rows | Group-Object {(@($_.Group | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingCircle'}))[0].center_point.X}
 foreach($bank in $banks){
  $width=$layers[0].RightWidth
  if([double]$bank.Name -lt [double]$layers[0].LeftFace*$factor){$width=$layers[0].LeftWidth}
  $bottom=[double]::PositiveInfinity
  $rings=@()
  foreach($row in $bank.Group){
   foreach($g in $row.Group){
    if($g.is_NotForCAD){throw 'CAD object excluded'}
    if($g.GetType().Name -in @('cSTR_DrawingText','cSTR_DrawingCircle')){
     $bounds=$measure.Invoke($null,[object[]]@($g.PSObject.BaseObject))
     $bottom=[Math]::Min($bottom,$bounds.Top)
     if($g.GetType().Name -eq 'cSTR_DrawingCircle'){$rings+=,$bounds}
    }
   }
  }
  $gap=($bottom-$width*$factor/2)/$factor
  if([Math]::Abs($gap-100) -gt 0.001){throw "Concrete gap $gap, scale $scale"}
  $rings=@($rings | Sort-Object Top)
  for($i=1;$i -lt $rings.Count;$i++){
   $rowGap=$rings[$i].Top-$rings[$i-1].Bottom
   if($rowGap -lt 0 -or $rowGap -gt $rings[$i].Height*0.026){throw "Rows not compact: $rowGap"}
  }
  "PASS scale=$scale sideX=$($bank.Name): concrete clearance=$gap mm; stacked rows=$($rings.Count)"
 }
}



foreach($side in @(@($layers[0].LeftFace,$layers[0].LeftWidth),@($layers[0].RightFace,$layers[0].RightWidth))){
 foreach($poly in @($draw | Where-Object {$_.layer.ToString() -eq 'BORDER' -and $_.GetType().Name -eq 'cSTR_DrawingPolyline'})){
  for($i=1;$i -lt $poly.points.Count;$i++){
   $a=$poly.points[$i-1];$z=$poly.points[$i]
   if([Math]::Abs($a.X-$side[0]) -lt 0.001 -and [Math]::Abs($z.X-$side[0]) -lt 0.001){
    $low=[Math]::Max([Math]::Min($a.Y,$z.Y),-$side[1]/2)
    $high=[Math]::Min([Math]::Max($a.Y,$z.Y),$side[1]/2)
    if($high-$low -gt 0.001){throw 'Concrete line crosses beam body'}
   }
  }
 }
}
'PASS: no vertical concrete edges inside either beam'
