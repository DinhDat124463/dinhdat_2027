$ErrorActionPreference='Stop'
$root=$PSScriptRoot
Set-Location "$root\bin"
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($n in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_rcb_core','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom("$root\bin\$n.dll")}
[kcs_common.clsKCS_Config]::File_Load_KCS_Config()
[kcs_rcb_core.clsRBS_NoteSettingsStore].GetField('Active_Editor_File',[Reflection.BindingFlags]'Static,NonPublic').SetValue($null,"$root\notes.json")
$errors=[Collections.Generic.List[string]]::new()
$flags=[Reflection.BindingFlags]'Static,Public,NonPublic'
$load=[kcs_sanhop_core.molFunc_Project].GetMethod('Load_Building',$flags)
$argsLoad=[object[]]@("$root\input.sanhop",$null,$null,$errors,$false)
$project=$load.Invoke($null,$argsLoad)
if($null -eq $project){throw ($errors -join '; ')}
$building=$argsLoad[1]
$before=[Newtonsoft.Json.JsonConvert]::SerializeObject($building)
'Floors: ' + (($building.Floors | ForEach-Object { $_.Name + ': ' + $_.Plan.Beams.Count + ' beams, ' + $_.Plan.ShearRebars.Count + ' shear' }) -join '; ')
'Common scale: ' + $building.CommonDrawingScale

$checks=[Collections.Generic.List[string]]::new()
function Check($ok,$label){ if(-not $ok){throw $label}; $checks.Add($label) }
function Json($value){[Newtonsoft.Json.JsonConvert]::SerializeObject($value)}
$export=[kcs_sanhop_core.molFunc_PlanExport]
$select=$export.GetMethod('Build_Plan_Sheets_Ex_Select',$flags)
$boundsMethod=$export.GetMethod('Get_Drawing_Content_Bounds',$flags)
$allFrames=[Collections.Generic.List[object]]::new()
foreach($floor in $building.Floors){
 if($floor.Plan.Beams.Count -eq 0){continue}
 $plan=[Newtonsoft.Json.JsonConvert]::DeserializeObject((Json $floor.Plan),[kcs_sanhop_core.cSTR_SanHopProject])
 $plan.TitleBlock=$building.TitleBlock;$plan.DrawingScale=$building.CommonDrawingScale
 $elevation='';if($floor.ElevationMm.HasValue){$elevation=($floor.ElevationMm/1000).ToString('0.###')}
 $sheets=$select.Invoke($null,[object[]]@($plan,$errors,$floor.Name,$null,$true,$null,$false,$elevation))
 Check ($null -ne $sheets) ($floor.Name+': '+($errors -join '; '))
 $beam=$sheets[$sheets.Count-1];$shear=$sheets[$sheets.Count-2]
 Check ($beam.Kind -eq [kcs_sanhop_core.ENUM_PlanSheet]::BeamSections -and $beam.DrawingNumber -eq 'KC-09') "$($floor.Name): last sheet is KC-09"
 Check ($shear.Kind -eq [kcs_sanhop_core.ENUM_PlanSheet]::ShearRebar -and $beam.FrameBounds.Y2 -lt $shear.FrameBounds.Y1) "$($floor.Name): beam sheet below CT/CC with a gap"
 Check ($beam.GridObjects.Count -eq 0 -and $beam.StructureObjects.Count -eq 0 -and $beam.BoxObjects.Count -eq 0) "$($floor.Name): no plan background in dossier"
 Check (@($beam.Objects|Where-Object {$_.GetType().Name -like '*Stirrup*'}).Count -eq 0) "$($floor.Name): composite stirrups converted"
 $round=@($beam.Objects|Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingPolyline] -and $_.layer -eq [kcs_common.clsSYS_TYPE+ENUM_DrawingObjectLayer]::STIRRUP})
 Check ($round.Count -gt 0 -and @($round|Where-Object {$_.bulges.Count -eq $_.points.Count -and @($_.bulges|Where-Object {[math]::Abs($_)-gt 0.001}).Count -gt 0}).Count -eq $round.Count) "$($floor.Name): rounded stirrup bulges preserved"
 $isolated=$export::Build_Plan_Output($plan,[kcs_sanhop_core.ENUM_PlanSheet]::BeamSections,$errors,$floor,$true)
 Check ($null -ne $isolated) "$($floor.Name): standalone core export succeeds"
 Check (@($isolated|Where-Object {$_ -is [kcs_sanhop_core.cSTR_DrawingPlanBlock]}).Count -eq 0) "$($floor.Name): no reused grid/structure CAD blocks"
 $titles=@($beam.Objects|Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText] -and $_.layer -eq [kcs_common.clsSYS_TYPE+ENUM_DrawingObjectLayer]::TEXT_TCK})
 Check ($titles.Count -gt 0 -and @($titles|Where-Object {$_.text_string -match 'SL=\d+, L='}).Count -eq $titles.Count) "$($floor.Name): names, SL and length remain"
 $schedule=@($beam.Objects|Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText] -and $_.text_string -eq 'BẢNG THỐNG KÊ CỐT THÉP'})
 Check ($schedule.Count -eq 1 -and $schedule[0].insertPoint.X -gt $titles[0].insertPoint.X) "$($floor.Name): one schedule on the right"
 $allFrames.Add([pscustomobject]@{Floor=$floor.Name;ShearFrame=$shear.FrameBounds;BeamFrame=$beam.FrameBounds;TitleCount=$titles.Count;Stirrups=$round.Count})
 if($floor.Name -eq 'Tầng 2'){
  $scan=[kcs_sanhop_core.molFunc_ScanData]::Capture_Scan_Objects($beam.Objects)
  [IO.File]::WriteAllText("$root\beam-sheet.json",(Json $scan))
  [IO.File]::WriteAllText("$root\beam-frame.json",(Json $beam.FrameBounds))
  $noShear=[Newtonsoft.Json.JsonConvert]::DeserializeObject((Json $plan),[kcs_sanhop_core.cSTR_SanHopProject]);$noShear.ShearRebars.Clear()
  $noShearSheets=$select.Invoke($null,[object[]]@($noShear,$errors,$floor.Name,$null,$true,$null,$false,$elevation))
  Check ($null -ne $noShearSheets -and $noShearSheets[$noShearSheets.Count-1].Kind -eq [kcs_sanhop_core.ENUM_PlanSheet]::BeamSections) 'Missing CT/CC does not suppress beam dossier'
 }
}
$groups=$export.GetMethod('Get_Plan_Floor_Groups',$flags).Invoke($null,[object[]]@($building,[kcs_sanhop_core.ENUM_PlanSheet]::BeamSections))
Check (@($groups.Values|Where-Object {$_.Count -ne 1}).Count -eq 0) 'Beam dossiers remain per floor even when plan sheets share architecture'
Check ((Json $building) -ceq $before) 'All source floors unchanged'
[IO.File]::WriteAllText("$root\frames.json",(Json $allFrames))
[IO.File]::WriteAllText("$root\checks.json",(Json $checks))
'PASS '+$checks.Count+' checks'