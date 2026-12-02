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

ClearDisplay
$box.Scale=50;$box.B=60000;$box.H=25000;$box.Method='At_Axis';$b.Model.SectionDrawingScaleOverride=25
$b.SplitSpaceFactors[0]=[decimal]1.1
$r=Split $floor (Settings $box 25)
$factor=[kcs_rcb_core.clsRCB_SplitDrawing]::Get_Space_Factor($r,$b.id,0)
$dim=FindDim $r.Parts[0].NativeDrawing 5000 10000 0.5 X $false
Check ((Near $factor 1.1) -and (Near (DimPreview $dim).height 125)) 'User frame x1.1 affects the usable box, span keeps 200 mm on paper with 2.5 mm text'
SectionBox $r.Sections[0] 300 500
ClearDisplay
$box.Scale=25;$box.B=30000;$box.H=12500;$b.Model.DrawingScaleOverride=50;$b.Model.SectionDrawingScaleOverride=25
$r=Split $floor (Settings $box 25)
$dim=FindDim $r.Parts[0].NativeDrawing 5000 2500 2 X $false
SectionBox $r.Sections[0] 300 500
Check ((Near (DimPreview $dim).height 62.5) -and $b.Model.List_Beam[0].Length -eq 5000) 'Explicit elevation override 50 retained; CAD span 5000 and frame annotation 2.5 mm'
