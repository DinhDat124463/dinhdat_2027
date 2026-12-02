$ErrorActionPreference='Stop'
. "$PSScriptRoot\Check.ps1"
foreach($n in 'kcs_common_wpf','kcs_sanhop_app'){ $ext='.dll';if($n -eq 'kcs_sanhop_app'){$ext='.exe'};[void][Reflection.Assembly]::LoadFrom("$bin\$n$ext") }
$w=[kcs_sanhop_app.MainWindow]::new();$wt=$w.GetType();$flags=[Reflection.BindingFlags]'Instance,NonPublic'
$wt.GetField('changingFloor',$flags).SetValue($w,$true)
$d.ActiveFloorId=$d.Floors[3].Id
$wt.GetMethod('Set_Opened_Building',$flags).Invoke($w,@($d))
$p=[Newtonsoft.Json.JsonConvert]::DeserializeObject([Newtonsoft.Json.JsonConvert]::SerializeObject($d.Floors[3].Plan),[kcs_sanhop_core.cSTR_SanHopProject]);$p.TitleBlock=$d.TitleBlock
$source=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.SourceObjects)
$wt.GetMethod('Apply_Floor_Project',$flags).Invoke($w,@($p,$source,'','Tầng 4'))
$capture=$wt.GetMethod('Capture_Project_Ex_Create_Snapshot',$flags)
$snapshot=$capture.Invoke($w,@('',$null))
$getName=$wt.GetMethod('Get_Grouped_Plan_Floor_Name',$flags)
$n=$getName.Invoke($w,@([kcs_sanhop_core.ENUM_PlanSheet]::StructuralPlan,$snapshot)); if($n -ne 'Tầng 3, 4, 5'){throw "actual UI snapshot name: $n"}
$snapshot.Beams[0].section.h+=10
$n=$getName.Invoke($w,@([kcs_sanhop_core.ENUM_PlanSheet]::StructuralPlan,$snapshot));if($n -ne 'Tầng 4'){throw "unsaved edit name: $n"}
'PASS actual MainWindow load/capture/group naming and unsaved edit'