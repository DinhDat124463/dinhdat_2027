param([ValidateSet('Debug','Release')][string]$Config='Debug',[ValidateSet('Before','After')][string]$Phase='After')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$bin='D:/kcs-devteam-2027/detailing-softs/rcb/2026/kcs_rcb_app/bin/'+$Config
foreach($lib in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_common_wpf.dll','kcs_drawingvisual.dll','kcs_rcb_core.dll','kcs_rcb_app.exe'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib))}
$app=[Windows.Application]::new()
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$errors=[Collections.Generic.List[string]]::new()
$project=$null
if(![kcs_rcb_core.clsRCB_ProjectStore]::Try_Load('D:/kcs-devteam-2027/detailing-softs/rcb/2026/kcs_rcb_app/DuLieuKiemTra/Dam-2-den-6-nhip.rcb26',[ref]$project,[ref]$errors)){throw ($errors -join ' ')}
$settings=[kcs_rcb_core.clsSYS_VAR+cSTR_Config_Settings]::new();$settings.Set_Default()
$settings.Misc.InsertRebarJoinDetails=$true
$settings.Misc.ShowSectionAxes=$true
[kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings=$settings
$notes=[kcs_rcb_core.cSTR_RBS_NoteSettingsFile]::new()
$flags=[Reflection.BindingFlags]'Static,NonPublic'
$join=[kcs_rcb_core.clsRCB_RebarJoin]
$out=Join-Path $PSScriptRoot ($Phase+'-'+$Config)
[IO.Directory]::CreateDirectory($out) | Out-Null
function Check([bool]$ok,[string]$label){if(!$ok){throw $label};Write-Output ('PASS '+$label)}
function Render($model){
 $result=$null
 if(![kcs_rcb_core.clsFunc_RCB]::Try_Render_Beam($model,$settings,$notes,[ref]$result,[ref]$errors)){throw ($errors -join ' ')}
 return $result
}
function Verify($drawing,[string]$case){
 $border=@($drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingPolyline' -and $_.layer.ToString() -eq 'BORDER'})
 $min=($border.points.X | Measure-Object -Minimum).Minimum
 $max=($border.points.X | Measure-Object -Maximum).Maximum
 $crossing=0
 foreach($poly in $border){
  for($i=1;$i -lt $poly.points.Count;$i++){
   $a=$poly.points[$i-1];$b=$poly.points[$i]
   if($a.X -eq $b.X -and ($a.X -eq $min -or $a.X -eq $max) -and $a.Y -ne $b.Y){$crossing++}
  }
 }
 $expected=0;if($Phase -eq 'Before'){$expected=2}
 Check ($crossing -eq $expected) "$case vertical outline at break ends: $crossing"
 $breaks=@($drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingPolyline' -and $_.layer.ToString() -eq 'CHI' -and $_.points.Count -gt 3})
 Check ($breaks.Count -eq 2) "$case keeps two zigzag breaklines"
 $nativeDims=@($drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingDIM'})
 if($nativeDims.Count -gt 0){
  $values=@($nativeDims | ForEach-Object {$_.text_string} | Sort-Object)
  $expectedValues=@('200','200','4000','5800')+($case.Split('-')[0].Split('x')) | Sort-Object
  Check (($values -join ',') -eq ($expectedValues -join ',')) "$case dimension values unchanged: $($values -join ',')"
 }
 $nonborder=@($drawing | Where-Object {$_.layer.ToString() -ne 'BORDER'})
 $signature=[Newtonsoft.Json.JsonConvert]::SerializeObject($nonborder)
 $base=Join-Path $PSScriptRoot ('Before-Debug/'+$case+'.json')
 if($Phase -eq 'Before'){[IO.File]::WriteAllText((Join-Path $out ($case+'.json')),$signature)}
 else {[IO.File]::WriteAllText((Join-Path $out ($case+'.json')),$signature);Check ($signature -eq [IO.File]::ReadAllText($base)) "$case steel, DIM, annotations and breaklines match baseline"}
}
foreach($pair in @(@(220,600),@(600,220),@(300,600))){
 $beam=[kcs_common.clsFunc_JSON]::JSON_Make_Copy($project.Floors[0].Beams[0])
 for($i=0;$i -lt 2;$i++){$beam.Model.List_Beam[$i].Section.B=$pair[$i];$beam.Model.List_Beam[$i].Section.Dx=$pair[$i]/2}
 $beam.Model.List_Beam[0].Length=4200;$beam.Model.List_Beam[1].Length=6000
 foreach($support in $beam.Model.List_Support){$support.section.B=400;$support.section.Dx=200;$support.section.H=900}
 foreach($bar in $beam.Model.Design | Where-Object {$_.Loc_ID.ToString() -eq 'I_BAR' -and $_.Layer_ID.ToString() -eq 'BOTTOM'}){$bar.Info.N=2;$bar.Info.Fi=18;$bar.PieceInfos.Clear()}
  $beam.Model.SectionAxisLabel='A';$beam.Model.RebarJoins=$null
 if(![kcs_rcb_core.clsRCB_StirrupLayout].GetMethod('Try_Rebuild_Automatic_Zones',$flags).Invoke($null,@($beam.Model,$errors))){throw ($errors -join ' ')}
 $modelJson=[Newtonsoft.Json.JsonConvert]::SerializeObject($beam.Model)
 $rendered=Render $beam.Model
 $lane=[kcs_rcb_core.clsSYS_VAR+cSTR_RCB_SelectionLane]::new()
 $lane.Layer=[kcs_common.clsSYS_TYPE+ENUM_Beam_Bar_Layer]::BOTTOM
 $lane.Location=[kcs_common.clsSYS_TYPE+ENUM_Beam_Bar_Loc]::I_BAR
 $preview=$null
 if(!$join::Try_Create_Preview($rendered.RenderedModel,$rendered.RenderedBars,$rendered.BeamRegions,$rendered.SupportRegions,$lane,1,[ref]$preview,$errors)){throw ($errors -join ' ')}
 $joined=$null
 $left=$preview.Bars | Where-Object {$_.IsLeft -and $_.RowIndex -eq 1} | Select-Object -First 1
 $right=$preview.Bars | Where-Object {!$_.IsLeft -and $_.RowIndex -eq 1} | Select-Object -First 1
 if(!$join::Try_Join($beam.Model,$rendered.RenderedBars,$preview,$left,$right,[ref]$joined,$errors)){throw ($errors -join ' ')}
 $beam.Model=$joined;$rendered=Render $joined
 $layers=$join.GetMethod('Get_Joined_Layers',$flags).Invoke($null,@($rendered,$settings))
 $live=$null
 if(!$join::Try_Create_Preview($rendered.RenderedModel,$rendered.RenderedBars,$rendered.BeamRegions,$rendered.SupportRegions,$lane,1,[ref]$live,$errors)){throw ($errors -join ' ')}
 Verify ($join::Draw_Preview($live,[int[]]@())) ($pair[0].ToString()+'x'+$pair[1]+'-preview')
 foreach($scale in 25,50){
  $drawing=$join.GetMethod('Draw_Joined_Layer',$flags).Invoke($null,@($layers[0],$rendered,$beam.Name,$scale,25))
  $case=$pair[0].ToString()+'x'+$pair[1]+'-scale'+$scale
  Verify $drawing $case
  if($pair[0] -eq 220 -and $scale -eq 25){
   $prepared=[kcs_rcb_core.clsRCB_DrawingXData]::Create_Preview_Drawing($drawing)
   $bitmap=$null;$context=$null
   if(![kcs_rcb_app.clsRCB_PlanCad]::Try_Prepare($prepared,[ref]$bitmap,[ref]$context,$errors,$false)){throw ($errors -join ' ')}
   $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new();$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
   $stream=[IO.File]::Create((Join-Path $out 'Joint-B220-B600.png'))
   try{$encoder.Save($stream)}finally{$stream.Dispose()}
  }
 }
}
'PASS all focused joint break-end checks'