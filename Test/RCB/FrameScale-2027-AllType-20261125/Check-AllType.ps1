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
$b.Model.DrawingScaleOverride=50
$b.Model.SectionDrawingScaleOverride=25
$b.FramedElevationScale=$null
$b.FramedSectionScales.Clear()
$b.FramedSectionFrameScales.Clear()
$box.Scale=25
$runtime=Settings $box $cfg.DrawScale
Check ((Near ($runtime.B*$runtime.Scale) $box.B) -and (Near ($runtime.H*$runtime.Scale) $box.H)) "Frame dimensions use entered model millimetres ($($box.B) x $($box.H))"
Check ((Near ([kcs_common.clsSYS_VAR]::SYS_KCS_CONFIG_TEXT_HEIGHT) 2)) 'Unmodified AllType input has a 2.0 mm paper annotation setting'
$r=Split $floor $runtime
Check ($r.SuccessfulBeamCount -eq 1 -and $r.SharedFrames[0].Scale -eq 25 -and $r.Parts[0].FramedScale -eq 50 -and $r.Sections[0].FramedScale -eq 25) "D1 sheet 1:25, elevation 1:50 and $($r.Sections.Count) sections 1:25"
$e=$r.Parts[0].NativeDrawing
$edgeYs=@($e | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingPolyline' -and $_.layer -eq 'BORDER' -and $_.points.Count -eq 2 -and (Near $_.points[0].Y $_.points[1].Y)} | ForEach-Object {$_.points[0].Y} | Sort-Object -Unique)
$eh=$edgeYs[-1]-$edgeYs[0]
Check ((Near $eh ($fullHeight/2)) -and $edgeYs.Count -eq 2) "Elevation concrete outline height $eh model mm ($($eh/25) mm on paper)"
foreach($s in $r.Sections) {
  $concrete=@($s.Drawing | Where-Object {$_.layer -eq 'Concrete_Region'} | ForEach-Object { $ys=@($_.points|ForEach-Object {[double]$_.Y}|Sort-Object);$xs=@($_.points|ForEach-Object {[double]$_.X}|Sort-Object);[pscustomobject]@{H=$ys[-1]-$ys[0];B=$xs[-1]-$xs[0]} } | Where-Object {(Near $_.B $sectionWidth) -and (Near $_.H $fullHeight)})
  Check ($concrete.Count -eq 1 -and (Near $concrete[0].H (2*$eh))) "Section $($s.SectionId) concrete $sectionWidth x $fullHeight model mm ($($fullHeight/25) mm on paper); height ratio 2"
}
$edims=@($e | Where-Object {$nativeType.IsInstanceOfType($_)})
$allSect=@($r.Sections | ForEach-Object {$_.Drawing})
$sdims=@($allSect | Where-Object {$nativeType.IsInstanceOfType($_)})
$marks=@(@($e)+$allSect | Where-Object {$textType.IsInstanceOfType($_) -and $_.layer -in 'TEXT','SOTHEP_TEXT'})
Check ($marks.Count -gt 20 -and @($marks|Where-Object {!(Near $_.height 62.5)}).Count -eq 0) "$($marks.Count) notes on Main have height 62.5, or 2.5 mm on paper"
Check ($edims.Count -gt 0 -and $sdims.Count -gt 0 -and @(@($edims)+$sdims|Where-Object {$_.dim_scale -ne 25 -or !(Near $_.dim_text_height 2.5) -or !(Near (DimPreview $_).height 62.5)}).Count -eq 0) "$($edims.Count+$sdims.Count) native DIM and their WPF labels use a 2.5 mm paper text height"
$nativeE=$edims | Where-Object {$_.text_string -eq '5000'} | Select-Object -First 1
$nativeS=$sdims | Where-Object {$_.text_string -eq '500'} | Select-Object -First 1
Check ((Near ([Math]::Abs($nativeE.x2-$nativeE.x1)) 2500) -and (Near $nativeE.dim_linear_factor 2) -and (DimPreview $nativeE).text_string -eq '5000') 'Elevation span measures 2500 x 2 = 5000 mm'
Check ((Near ([Math]::Abs($nativeS.y2-$nativeS.y1)) 500) -and (Near $nativeS.dim_linear_factor 1) -and (DimPreview $nativeS).text_string -eq '500') 'Section height measures 500 x 1 = 500 mm'
$wire=$core.Assembly.GetType('kcs_rcb_core.clsRCB_SplitWire')
$w=$wire.GetMethod('Write_Project_Split',$priv).Invoke($null,@($r))
$reopened=$wire.GetMethod('Read_Project_Split',$priv).Invoke($null,@($w))
$rd=@($reopened.Parts[0].NativeDrawing|Where-Object {$nativeType.IsInstanceOfType($_) -and $_.text_string -eq '5000'})[0]
Check ($reopened.SharedFrames[0].Scale -eq 25 -and $reopened.Parts[0].FramedScale -eq 50 -and $reopened.Sections[0].FramedScale -eq 25 -and (Near $rd.dim_linear_factor 2) -and (Near $rd.dim_text_height 2.5)) 'Saved layout roundtrip retains sheet and view scales, DIMLFAC and DIMTXT'
$empty=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
$cad=[kcs_rcb_core.clsRCB_SplitCad]::Create_Accepted_Drawing($reopened,$floor,25,$empty,$false)
$oda=[Reflection.Assembly]::LoadFrom((Join-Path $root 'kcs_rcb_oda/bin/Debug/kcs_rcb_oda_2026.dll'))
$imp=$oda.GetTypes()| Where-Object Name -eq clsRCB_Import | Select-Object -First 1
$a=@($null,$errList);$a[0]=$cad
if(!$imp.GetMethod('Try_Draw_Ex_Prepare_Drawing',$priv).Invoke($null,$a)){throw ($errList -join '/')}
$dimE=$cad | Where-Object {$nativeType.IsInstanceOfType($_) -and (Near $_.dim_linear_factor 2) -and (Near ([Math]::Abs($_.x2-$_.x1)) 2500)} | Select-Object -First 1
$dimS=$cad | Where-Object {$nativeType.IsInstanceOfType($_) -and (Near $_.dim_linear_factor 1) -and (Near ([Math]::Abs($_.y2-$_.y1)) 500)} | Select-Object -First 1
$label=$cad | Where-Object {$textType.IsInstanceOfType($_) -and $_.layer -eq 'SOTHEP_TEXT'} | Select-Object -First 1
Check ($null -ne $dimE -and $null -ne $dimS -and [string]::IsNullOrEmpty($dimE.text_string) -and [string]::IsNullOrEmpty($dimS.text_string) -and (Near $label.height 62.5)) 'CAD adapter delivers live dimensions, and note height 62.5'
@{dims=@($dimE,$dimS|ForEach-Object{[ordered]@{x1=$_.x1;y1=$_.y1;x2=$_.x2;y2=$_.y2;foot=$_.dim_foot;side=[int]$_.dim_side;style=$_.dim_style_name;factor=$_.dim_linear_factor;height=$_.dim_text_height;den=$_.dim_scale;label=$_.text_string}});note=@{height=$label.height;value=$label.text_string;x=$label.insertPoint.X;y=$label.insertPoint.Y;style=$label.text_style_cad}}|ConvertTo-Json -Depth 4|Set-Content -Encoding UTF8 (Join-Path $PSScriptRoot 'CAD-probes.json')
$box.Scale=30
$cfg.DrawScale=25
$cfg.SectionDrawScale=40
$b.Model.DrawingScaleOverride=$null
$b.Model.SectionDrawingScaleOverride=$null
$runtime=Settings $box 25
$r=Split $floor $runtime
Check ($r.Parts.Count -gt 0 -and $r.Sections.Count -gt 0 -and ($r.BeamLayouts[0].Settings.Scale -eq 30) -and @($r.Parts|ForEach-Object {$_.NativeDrawing}|Where-Object {$nativeType.IsInstanceOfType($_) -and $_.dim_scale -ne 30}).Count -eq 0 -and @($r.Sections|Where-Object FramedScale -ne 30).Count -eq 0) 'Untouched D1 elevation and sections inherit sheet 1:30 even with project values 25 and 40'
$beamSheet=$null
if(![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam_Sheet($b,$cfg,$notes,[ref]$beamSheet,[ref]$errList,$null)){throw ($errList -join '/')}
Check ($beamSheet.RenderedModel.DrawingScaleOverride -eq 30 -and $beamSheet.RenderedModel.SectionDrawingScaleOverride -eq 30 -and $null -eq $b.Model.DrawingScaleOverride -and $null -eq $b.Model.SectionDrawingScaleOverride) 'Original Main sheet also inherits 1:30 and leaves model overrides unset'
$edit=$r.Sections[0]
$group=[System.Collections.Generic.List[kcs_rcb_core.clsRCB_SplitData+SplitSection]]::new()
foreach($s in $r.Sections){if($s.RegionIndex -eq $edit.RegionIndex){$group.Add($s)}}
$next=$null
if(![kcs_rcb_core.clsRCB_SplitDrawing]::Try_Edit_Framed_Section_Frame($r,$group,50,[ref]$next,$errList,$null)){throw ($errList -join '/')}
Check (@($next.Sections | Where-Object {$_.RegionIndex -eq $edit.RegionIndex -and $_.FramedScale -ne 50}).Count -eq 0 -and ($next.BeamLayouts[0].Settings.Scale -eq 30) -and @($next.Sections | Where-Object {$_.RegionIndex -ne $edit.RegionIndex -and $_.FramedScale -ne 30}).Count -eq 0) "Changing sections on sheet $($edit.RegionIndex+1) to 1:50 preserves elevation 1:30 and section scales on other sheets"
$box.Scale=1;$box.IsExplicitUnitScale=$false
Check ((Settings $box 25).SpaceScale -eq 25) 'Legacy 1 sentinel reads the project denominator 25'
$box.IsExplicitUnitScale=$true
Check ((Settings $box 25).SpaceScale -eq 1) 'Explicit 1:1 sheet remains 1:1'
Check ((Near ([kcs_common.clsSYS_VAR]::SYS_KCS_CONFIG_TEXT_HEIGHT) 2)) 'Framed render restores the project annotation setting 2.0 mm'
Check ((Get-FileHash $fixture -Algorithm SHA256).Hash -eq $initialHash) 'Original AllType fixture untouched'
