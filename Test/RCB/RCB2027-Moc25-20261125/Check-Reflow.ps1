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

[void][Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_rcb_app.exe'))
$appProject=[kcs_rcb_app.clsRCB_Project];$key=$appProject.GetMethod('Get_Floor_Split_Source_Key',$priv)
$props=[Reflection.BindingFlags]'Instance,NonPublic'
$layoutProp=$floor.GetType().GetProperty('SplitDrawing',$props);$keyProp=$floor.GetType().GetProperty('SplitDrawingSourceKey',$props)
function SetLayout($value){$layoutProp.SetValue($floor,$value);$keyProp.SetValue($floor,$key.Invoke($null,@($floor)))}
function PrepareManual($space,$cache){
  $all=$null
  if(![kcs_rcb_app.clsRCB_TitleBlockProject]::Try_Prepare($proj,$null,$cache,[ref]$all,$errList,$null,$space)){throw ($errList -join ' / ')}
  return $all[$floor]
}
$proj.Floors.Clear();$proj.Floors.Add($floor);$proj.TitleBlock=$null;$proj.SelectedFloorId=$floor.id;$proj.SelectedBeamId=$b.id
ClearDisplay
$box.Scale=25;$box.B=30000;$box.H=14500;$box.Method='At_Axis';$box.Arrangement='Sections_With_Elevation'
$b.Model.SectionDrawingScaleOverride=25
$f25=Split $floor (Settings $box $cfg.DrawScale)
SetLayout $f25
$cache=[kcs_rcb_core.clsRCB_PreviewCache]::new()
$copy=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($box),$box.GetType())
$copy.Scale=50
$r=PrepareManual $copy $cache
Check ($r -ne $layoutProp.GetValue($floor) -and ($layoutProp.GetValue($floor)).SharedFrames[0].Scale -eq 25 -and $r.SharedFrames[0].Scale -eq 50) 'Main prepares manual resize 25 to 50 without mutating accepted 1:25 layout'
$el=FindDim $r.Parts[0].NativeDrawing 5000 10000 0.5 X $false
SectionBox $r.Sections[0] 300 500
Check ((Near (DimPreview $el).height 125) -and $r.BeamLayouts[0].Settings.Method -eq 'At_Axis' -and $r.BeamLayouts[0].Settings.Arrangement -eq $box.Arrangement) 'Manual scale change reflows with selected method, arrangement and frame lettering'
$small=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($copy),$box.GetType())
$small.B=100;$small.H=100
$bad=$null
$ok=[kcs_rcb_app.clsRCB_TitleBlockProject]::Try_Prepare($proj,$null,$cache,[ref]$bad,$errList,$null,$small)
Check (!$ok -and $null -eq $bad -and $errList.Count -gt 0 -and ($layoutProp.GetValue($floor)).SharedFrames[0].Scale -eq 25) 'An invalid target frame leaves the previously accepted drawing intact'
$cfg.SplitDrawing=$copy
SetLayout $r
$save=Join-Path $PSScriptRoot 'D1-trong-khung-50.rcb26'
if(![kcs_rcb_app.clsRCB_Project]::Try_Save($proj,$save,[ref]$errList,$null,$cache,$false)){throw ($errList -join '/')}
$reread=$null;$cache2=$null
if(![kcs_rcb_app.clsRCB_Project]::Try_Load_With_Preview($save,[ref]$reread,[ref]$cache2,[ref]$errList,$null)){throw ($errList -join '/')}
$accepted=($layoutProp.GetValue($reread.Floors[0]))
Check ($null -ne $accepted -and $accepted.SharedFrames[0].Scale -eq 50) 'Main reopens saved v3 layout on frame 1:50'
$el=FindDim $accepted.Parts[0].NativeDrawing 5000 10000 0.5 X $false
SectionBox $accepted.Sections[0] 300 500
$legacyPath=Join-Path $PSScriptRoot 'D1-kiem-tra-migrate-v2.rcb26'
$legacy=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText($save))
$serialized=$legacy['Floors'][0]['SavedSplitDrawing']
Check (([int]$serialized['Version']) -eq 3) 'Project persists layout format 3'
$wire=$core.Assembly.GetType('kcs_rcb_core.clsRCB_SplitWire')
$old=$wire.GetMethod('Read_Project_Split',$priv).Invoke($null,@([string]$serialized['Payload']))
$stale=FindDim $old.Parts[0].NativeDrawing 5000 10000 0.5 X $false
$stale.dim_linear_factor=1.0
$legacyPayload=$wire.GetMethod('Write_Project_Split',$priv).Invoke($null,@($old))
$serialized['Payload']=[Newtonsoft.Json.Linq.JValue]::new([string]$legacyPayload)
$serialized['PayloadHash']=[Newtonsoft.Json.Linq.JValue]::new([string][kcs_common.clsFunc]::md5($legacyPayload))
$serialized['Version']=[Newtonsoft.Json.Linq.JValue]::new([int64]2)
[IO.File]::WriteAllText($legacyPath,$legacy.ToString())
$oldRead=$null;$oldCache=$null
if(![kcs_rcb_app.clsRCB_Project]::Try_Load_With_Preview($legacyPath,[ref]$oldRead,[ref]$oldCache,[ref]$errList,$null)){throw ($errList -join '/')}
Check ($null -ne ($layoutProp.GetValue($oldRead.Floors[0]))) 'Legacy v2 layout rebuilds at original sheet scale'
$el=FindDim ($layoutProp.GetValue($oldRead.Floors[0])).Parts[0].NativeDrawing 5000 10000 0.5 X $false
SectionBox ($layoutProp.GetValue($oldRead.Floors[0])).Sections[0] 300 500
Check ((Near $el.dim_linear_factor 0.5) -and $null -eq $oldRead.Floors[0].Beams[0].Model.DrawingScaleOverride) 'Legacy v2 native DIM rebuilt using baseline 25'
$cfg.SplitDrawing=$box;$box.Scale=25;$box.B=10500;$box.H=7425
$r=Split $floor (Settings $box $cfg.DrawScale)
$groupList=@($r.Sections|Group-Object RegionIndex)
Check ($groupList.Count -gt 1) "A3 D1 cross sections occupy $($groupList.Count) distinct frames"
$idx=$groupList[0].Group[0].RegionIndex
function EditSections($src,$n,$scale){
  $targets=[System.Collections.Generic.List[kcs_rcb_core.clsRCB_SplitData+SplitSection]]::new()
  foreach($section in $src.Sections){if($section.RegionIndex -eq $n){$targets.Add($section)}}
  $out=$null
  if(![kcs_rcb_core.clsRCB_SplitDrawing]::Try_Edit_Framed_Section_Frame($src,$targets,$scale,[ref]$out,$errList,$null)){throw ($errList -join '/')}
  return $out
}
$edited=EditSections $r $idx 50
$edited2=EditSections $edited $idx 50
foreach($sc in $edited2.Sections){
  if($sc.RegionIndex -eq $idx){SectionBox $sc 600 1000}else{SectionBox $sc 300 500}
}
$back=EditSections $edited2 $idx 25
foreach($sc in $back.Sections){SectionBox $sc 300 500}
Check ($b.Model.SectionDrawingScaleOverride -eq 25 -and (Near $b.Model.List_Beam[0].Length 5000)) 'Main frame-local change repeated twice and reversal leave model and other frames intact'
