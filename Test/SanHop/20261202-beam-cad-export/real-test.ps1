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
$watch=[Diagnostics.Stopwatch]::StartNew()
$output=[kcs_sanhop_core.molFunc_PlanExport]::Build_Building_Plan_Output($building,$errors,$true)
if($null -eq $output){throw ($errors -join '; ')}
if($before -cne [Newtonsoft.Json.JsonConvert]::SerializeObject($building)){throw 'Source changed'}
'PASS real building export: ' + $output.Count + ' objects, ' + $watch.ElapsedMilliseconds + ' ms'
$scan=[kcs_sanhop_core.molFunc_ScanData]::Capture_Scan_Objects($output)
[IO.File]::WriteAllText("$root\building-output.json",[Newtonsoft.Json.JsonConvert]::SerializeObject($scan))
'PASS' | Set-Content "$root\real-result.txt"