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
$oda=[Reflection.Assembly]::LoadFrom((Join-Path $root 'kcs_rcb_oda/bin/Debug/kcs_rcb_oda_2026.dll'))
$imp=$oda.GetTypes()|Where-Object Name -eq clsRCB_Import|Select-Object -First 1
$wire=$core.Assembly.GetType('kcs_rcb_core.clsRCB_SplitWire')
$empty=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
$probes=@(); ClearDisplay
Check ($b.Model.List_Beam.Count -ge 1 -and (Near $b.Model.List_Beam[0].Length 5000) -and (Near $fullHeight 500) -and (Near $sectionWidth 300)) 'AllType D1 source span 5000, rectangular section 300 x 500'
$cases=@(@(25,25),@(25,50),@(30,30),@(50,25),@(50,50))
foreach($case in $cases){
  $f=[int]$case[0];$s=[int]$case[1]
  $b.Model.SectionDrawingScaleOverride=$null
  if($s -ne $f){$b.Model.SectionDrawingScaleOverride=$s}
  $box.Scale=$f; $box.B=1200*$f; $box.H=500*$f; $box.Method='At_Axis';$cfg.Misc.ShowSectionScale=$true
  $runtime=Settings $box $cfg.DrawScale
  $r=Split $floor $runtime
  Check ($r.SuccessfulBeamCount -eq 1 -and $r.Parts.Count -eq 1 -and $r.Sections.Count -ge 1 -and $r.SharedFrames[0].Scale -eq $f) "F=$f S=$s real packed full elevation with $($r.Sections.Count) sections"
  $e=$r.Parts[0].NativeDrawing
  $se=@($r.Sections|ForEach-Object {$_.Drawing})
  $lfE=25.0/$f;$lfS=25.0/$s
  $el=FindDim $e 5000 (5000/$lfE) $lfE X $false
  $dw=FindDim $se 300 (300/$lfS) $lfS X $false
  $dh=FindDim $se 500 (500/$lfS) $lfS Y $false
  $edgeYs=@($e | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingPolyline' -and $_.layer -eq 'BORDER' -and $_.points.Count -eq 2 -and (Near $_.points[0].Y $_.points[1].Y)} | ForEach-Object {$_.points[0].Y} | Sort-Object -Unique)
  Check ($edgeYs.Count -eq 2 -and (Near ($edgeYs[-1]-$edgeYs[0]) (500/$lfE))) "concrete elevation height $(($edgeYs[-1]-$edgeYs[0])/$f) mm on paper"
  foreach($sect in $r.Sections){ SectionBox $sect (300/$lfS) (500/$lfS) }
  $marks=@(@($e)+$se|Where-Object {$textType.IsInstanceOfType($_) -and $_.layer -in 'TEXT','SOTHEP_TEXT'})
  $dims=@(@($e)+$se|Where-Object {$nativeType.IsInstanceOfType($_)})
  Check ($marks.Count -gt 20 -and @($marks|Where-Object {!(Near $_.height (2.5*$f))}).Count -eq 0) "$($marks.Count) notes print 2.5 mm"
  Check ($dims.Count -gt 3 -and @($dims|Where-Object {$_.dim_scale -ne $f -or !(Near $_.dim_text_height 2.5) -or !(Near (DimPreview $_).height (2.5*$f))}).Count -eq 0) "$($dims.Count) DIM use 2.5 mm and native frame style"
  Check (((DimPreview $el).text_string -eq '5000') -and ((DimPreview $dw).text_string -eq '300') -and ((DimPreview $dh).text_string -eq '500')) 'Native and preview show 5000, 300, 500'
  $length=[Math]::Abs($el.x2-$el.x1);$width=[Math]::Abs($dw.x2-$dw.x1);$height=[Math]::Abs($dh.y2-$dh.y1)
  Write-Host "ROW F=$f S=$s paper span=$($length/$f) section=$($width/$f)x$($height/$f) h_text=$($marks[0].height)"
  $packed=$wire.GetMethod('Write_Project_Split',$priv).Invoke($null,@($r))
  $reopened=$wire.GetMethod('Read_Project_Split',$priv).Invoke($null,@($packed))
  $cad=[kcs_rcb_core.clsRCB_SplitCad]::Create_Accepted_Drawing($reopened,$floor,$f,$empty,$false)
  $ca=@($null,$errList);$ca[0]=$cad
  if(!$imp.GetMethod('Try_Draw_Ex_Prepare_Drawing',$priv).Invoke($null,$ca)){throw ($errList -join '/')}
  $dimE=FindDim $cad 5000 $length $lfE X $true
  $dimW=FindDim $cad 300 $width $lfS X $true
  $dimH=FindDim $cad 500 $height $lfS Y $true
  $sampleNote=$cad|Where-Object {$textType.IsInstanceOfType($_) -and $_.layer -eq 'SOTHEP_TEXT'}|Select-Object -First 1
  Check ((Near $sampleNote.height (2.5*$f)) -and $null -ne $dimE -and $null -ne $dimW -and $null -ne $dimH) 'RCB CAD adapter sends true associative dimensions and paper-scaled notes'
  $probes += [ordered]@{f=$f;s=$s;dims=@((MakeProbe $dimE 5000);(MakeProbe $dimW 300);(MakeProbe $dimH 500));note=@{height=$sampleNote.height;value=$sampleNote.text_string;x=$sampleNote.insertPoint.X;y=$sampleNote.insertPoint.Y;style=$sampleNote.text_style_cad}}
}
ConvertTo-Json -InputObject $probes -Depth 6 | Set-Content -Encoding UTF8 (Join-Path $PSScriptRoot 'CAD-probes.json')
foreach($method in 'At_Axis','Free'){
  foreach($f in 25,50){
    $box.Scale=$f;$box.B=420*$f;$box.H=297*$f;$box.Method=$method;$b.Model.SectionDrawingScaleOverride=25
    $r=Split $floor (Settings $box $cfg.DrawScale)
    Check ($r.SuccessfulBeamCount -eq 1 -and $r.Parts.Count -gt 1 -and $r.Sections.Count -gt 0) "$method F=$f A3 D1 splits into $($r.Parts.Count) parts, $($r.RegionCount) frames"
    $first=$r.Parts[0].NativeDrawing
    $el=FindDim $first 5000 (5000.0*$f/25) (25.0/$f) X $false
    Check ((Near (DimPreview $el).height (2.5*$f)) -and (DimPreview $el).text_string -eq '5000') "$method F=$f all split coordinates compensate DIM"
  }
}
Check ((Get-FileHash $fixture -Algorithm SHA256).Hash -eq $initialHash -and (Near $b.Model.List_Beam[0].Length 5000) -and $null -eq $b.Model.DrawingScaleOverride) 'Source fixture, span and elevation override unchanged'
