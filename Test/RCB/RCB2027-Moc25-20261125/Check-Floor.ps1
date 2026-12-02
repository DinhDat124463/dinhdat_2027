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

$appAssembly=[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_rcb_app.exe'))
foreach($name in 'kcs_common_wpf','kcs_common_wpf_v2'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin ($name+'.dll')))}

$floor=$proj.Floors[0]
$cases=@(@(25,50),@(50,25))
foreach($case in $cases){
$F=[int]$case[0];$S=[int]$case[1]
$cfg.SplitDrawing.Scale=$F;$cfg.SplitDrawing.B=420*$F;$cfg.SplitDrawing.H=297*$F
foreach($b in $floor.Beams){
    $b.Model.DrawingScaleOverride=$null
    $b.Model.SectionDrawingScaleOverride=$S
    $b.FramedElevationScale=$null
    $b.FramedSectionScales.Clear()
    $b.FramedSectionFrameScales.Clear()
}
$adapter=[kcs_rcb_core.clsRCB_SplitDrawing].GetMethod('Try_Create_Settings_From_Drawing_Space',[Reflection.BindingFlags]'Static,NonPublic')
$rtargs=@($cfg.SplitDrawing,$cfg.DrawScale,$null,$errList)
if(!$adapter.Invoke($null,$rtargs)){throw ($errList -join ' / ')}
$runtime=$rtargs[2]
foreach($method in 'At_Axis','Free'){
   $runtime.Method=$method
   $result=$null
   $ok=[kcs_rcb_core.clsRCB_SplitDrawing]::Try_Resplit($floor,$runtime,$cfg,$notes,$null,[ref]$result,$errList,$null,$null)
   if(!$ok){throw ($method+': '+($errList -join ' / '))}
   if($result.SuccessfulBeamCount -ne $floor.Beams.Count){Write-Host ("CASE-MESSAGES allType F="+$F+" S="+$S+" "+($errList -join ' / '))}
   foreach($layout in $result.BeamLayouts){
      if($layout.Settings.Scale -ne 25){throw 'Incorrect elevation denominator'}
      foreach($part in $layout.Layout.Parts){if($part.FramedScale -gt 0 -and $part.FramedScale -ne 25){throw 'Wrong whole elevation denominator'}}
   }
   if(@($result.SharedFrames|Where-Object Scale -ne $F).Count -gt 0 -or @($result.Sections|Where-Object FramedScale -ne $S).Count -gt 0){throw 'Incorrect section/sheet denominator'}
   Write-Host ('PASS '+$method+': '+$result.SuccessfulBeamCount+'/'+$floor.Beams.Count+' beams; '+$result.Parts.Count+' elevations; '+$result.Sections.Count+' sections; '+$result.SharedFrames.Count+" sheets. F=$F S=$S.")
}
}
