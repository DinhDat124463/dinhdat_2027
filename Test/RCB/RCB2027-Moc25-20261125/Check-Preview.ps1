$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$bin=Join-Path (Get-Location) 'kcs_rcb_app/bin/Debug'
foreach($name in 'Newtonsoft.Json','kcs_common','kcs_drawingvisual','kcs_rcb_core'){ [void][Reflection.Assembly]::LoadFrom((Join-Path $bin ($name+'.dll'))) }
$errList=[System.Collections.Generic.List[string]]::new()
$proj=$null
if(![kcs_rcb_core.clsRCB_ProjectStore]::Try_Load((Join-Path (Get-Location) 'kcs_rcb_app/DuLieuKiemTra/AllType.rcb26'),[ref]$proj,[ref]$errList)){throw ($errList -join ' / ')}
$cfg=$proj.RenderSettings
$cfg.Normalize()
$notes=$proj.SectionNoteSettings
[kcs_common.clsKCS_Config]::KCS_Config_Set_from_String($proj.CommonDrawingConfig)
[kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings=$cfg

$root=(Get-Location).Path
$fixture=Join-Path $root 'kcs_rcb_app/DuLieuKiemTra/AllType.rcb26'
$initialHash=(Get-FileHash $fixture -Algorithm SHA256).Hash
$allFloor=$proj.Floors[0]
$floor=[kcs_rcb_core.clsSYS_VAR+cSTR_Floor]::new()
$floor.id=$allFloor.id; $floor.Name=$allFloor.Name; $floor.Level=$allFloor.Level
$b=$allFloor.Beams | Where-Object Name -eq D1 | Select-Object -First 1
$floor.Beams.Add($b)
$priv=[Reflection.BindingFlags]'Static,NonPublic'
$core=[kcs_rcb_core.clsRCB_SplitDrawing]
$adapt=$core.GetMethod('Try_Create_Settings_From_Drawing_Space',$priv)
$nativeType=[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingDIM]
$textType=[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText]
$box=$cfg.SplitDrawing
$fullHeight=[double]$b.Model.List_Beam[0].Section.H
$sectionWidth=[double]$b.Model.List_Beam[0].Section.B
function Check([bool]$pass,[string]$what){if(!$pass){throw "FAIL $what"};Write-Host "PASS $what"}
function Near($real,$want){return [Math]::Abs([double]$real-[double]$want) -lt 0.0001}
function Settings($source,$den){
   $a=@($source,$den,$null,$errList)
   if(!$adapt.Invoke($null,$a)){throw ($errList -join ' / ')}
   return $a[2]
}
function Split($f,$runtime){
   $s=$null
   if(![kcs_rcb_core.clsRCB_SplitDrawing]::Try_Resplit($f,$runtime,$cfg,$notes,$null,[ref]$s,$errList,$null,$null)){throw ($errList -join ' / ')}
   return $s
}
function DimPreview($dim){return [kcs_rcb_core.clsRCB_DimensionLayout]::Create_Preview($dim) | Where-Object {$textType.IsInstanceOfType($_)} | Select-Object -First 1}

function ClearDisplay {
  $b.Model.DrawingScaleOverride=$null; $b.Model.SectionDrawingScaleOverride=$null
  $b.FramedElevationScale=$null
  $b.FramedSectionScales.Clear(); $b.FramedSectionFrameScales.Clear()
  $b.SplitSpaceScales.Clear(); $b.SplitSpaceFactors.Clear()
}
function SectionBox($s,$width,$height){
  $out=@($s.Drawing | Where-Object {$_.layer -eq 'Concrete_Region'} | ForEach-Object {
      $xs=@($_.points | ForEach-Object {[double]$_.X}|Sort-Object);$ys=@($_.points | ForEach-Object {[double]$_.Y}|Sort-Object)
      [pscustomobject]@{W=$xs[-1]-$xs[0];H=$ys[-1]-$ys[0]}
  })
  $correct=@($out | Where-Object {(Near $_.W $width) -and (Near $_.H $height)})
  Check ($correct.Count -eq 1) ("section {0} concrete polygon {1} x {2}, expecting {3} x {4}" -f $s.SectionId,($out.W -join ','),($out.H -join ','),$width,$height)
}
function MakeProbe($dim,$value){
  $p=[ordered]@{}
  foreach($key in 'x1','y1','x2','y2'){$p[$key]=$dim.$key}
  $p.foot=$dim.dim_foot; $p.side=[int]$dim.dim_side;$p.style=$dim.dim_style_name;$p.factor=$dim.dim_linear_factor;$p.height=$dim.dim_text_height;$p.den=$dim.dim_scale;$p.label=$dim.text_string;$p.value=$value
  return $p
}
function FindDim($list,$value,$size,$lf,$axis,[bool]$live){
  $items=@($list | Where-Object {$nativeType.IsInstanceOfType($_)} | Where-Object {
    $length=if($axis -eq 'X'){[Math]::Abs($_.x2-$_.x1)}else{[Math]::Abs($_.y2-$_.y1)}
    (Near $length $size) -and (Near $_.dim_linear_factor $lf) -and (($live -and [string]::IsNullOrEmpty($_.text_string)) -or (!$live -and $_.text_string -eq [string]$value))
  })
  if($items.Count -lt 1){throw "Missing $axis dimension value=$value geometry=$size LFAC=$lf live=$live"}
  return $items[0]
}

$app=[Windows.Application]::new()
$app.ShutdownMode='OnExplicitShutdown'
try{
  ClearDisplay
  $cfg.Misc.ShowSectionScale=$true;$box.Scale=25;$box.B=30000;$box.H=12500
  $previews=[System.Collections.Generic.List[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]]::new()
  $world=[Windows.Rect]::Empty
  foreach($s in 25,50){
    $b.Model.SectionDrawingScaleOverride=$s
    $r=Split $floor (Settings $box 25)
    $native=$r.Sections[0].Drawing
    $cap=($native|Where-Object {$textType.IsInstanceOfType($_) -and $_.layer -eq 'TEXT_TMCS'}|Select-Object -First 1).text_string
    $pattern=if($s -eq 25){'1:25\)'}else{'1:12[,.]5\)'}
    Check ($cap -match $pattern) "Actual section title $cap on F=25 with input $s"
    $primitive=[kcs_rcb_core.clsRCB_DrawingXData]::Create_Preview_Drawing($native)
    $previews.Add($primitive)
    $bounds=[kcs_rcb_core.clsRCB_FloorRenderer]::Get_Preview_Bounds($primitive)
    $world.Union($bounds)
  }
  $w=670;$h=520;$barH=47
  $visual=[Windows.Media.DrawingVisual]::new();$dc=$visual.RenderOpen()
  $bg=[Windows.Media.BrushConverter]::new().ConvertFromString('#111C40')
  $dc.DrawRectangle($bg,$null,[Windows.Rect]::new(0,0,2*$w,$h+$barH))
  for($i=0;$i -lt 2;$i++){
    $ctrl=[kcs_drawingvisual.ctrDrawingVisual]::new()
    $ctrl.config_DrawingScale=25;$ctrl.Mouse_Event='None';$ctrl.isShow_Coordinate=$false
    $ctrl.Measure([Windows.Size]::new($w,$h));$ctrl.Arrange([Windows.Rect]::new(0,0,$w,$h));$ctrl.UpdateLayout()
    $ctrl.Set_DrawingObjectData($previews[$i]);$ctrl.SYS_Viewport.ZoomToWorldRect($world,32);$ctrl.Draw($false)
    $img=[Windows.Media.Imaging.RenderTargetBitmap]::new($w,$h,96,96,[Windows.Media.PixelFormats]::Pbgra32);$img.Render($ctrl)
    $dc.DrawImage($img,[Windows.Rect]::new($i*$w,$barH,$w,$h))
    $title=if($i -eq 0){'Khung 1:25   ·   Mặt cắt 25   ·   12 × 20 mm trên giấy'}else{'Khung 1:25   ·   Mặt cắt 50   ·   24 × 40 mm trên giấy'}
    $ft=[Windows.Media.FormattedText]::new($title,[Globalization.CultureInfo]::GetCultureInfo('vi-VN'),[Windows.FlowDirection]::LeftToRight,[Windows.Media.Typeface]::new('Segoe UI'),18,[Windows.Media.Brushes]::White,1.0)
    $dc.DrawText($ft,[Windows.Point]::new($i*$w+22,10))
  }
  $dc.Close()
  $bm=[Windows.Media.Imaging.RenderTargetBitmap]::new(2*$w,$h+$barH,96,96,[Windows.Media.PixelFormats]::Pbgra32);$bm.Render($visual)
  $enc=[Windows.Media.Imaging.PngBitmapEncoder]::new();$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bm))
  $str=[IO.File]::Create((Join-Path $PSScriptRoot 'D1-mat-cat-25-va-50.png'))
  try{$enc.Save($str)}finally{$str.Dispose()}
}finally{$app.Shutdown()}
