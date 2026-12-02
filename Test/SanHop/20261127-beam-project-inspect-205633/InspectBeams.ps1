param([string]$ProjectFile,[string]$ReportFile)
$ErrorActionPreference='Stop'
$bin='D:\dinhdat_2027\Test\SanHop\20261127-title-frame-fit-203709\AutoCAD2023\bin'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll') {
 [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))
}
$json=[IO.File]::ReadAllText($ProjectFile)
$document=[Newtonsoft.Json.Linq.JObject]::Parse($json)
$activeId=[string]$document['ActiveFloorId']
$reports=[Collections.Generic.List[object]]::new()
foreach($floor in $document['Floors']) {
 $name=[string]$floor['Name']
 $id=[string]$floor['Id']
 if($id -ne $activeId -and $name -ne 'Tầng 2') { continue }
 $plan=[Newtonsoft.Json.JsonConvert]::DeserializeObject($floor['Plan'].ToString(),[kcs_sanhop_core.cSTR_SanHopProject])
 $objects=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($plan.SourceObjects)
 $errors=[Collections.Generic.List[string]]::new()
 $extensions=[Collections.Generic.List[kcs_sanhop_core.cSTR_BeamExtension]]::new()
 $timer=[Diagnostics.Stopwatch]::StartNew()
 try {
  $beams=[kcs_sanhop_core.molFunc_BeamArrangement]::Arrange_Beams_With_Extensions($objects,$plan.BoundaryLayer,$plan.OpeningLayer,$plan.Columns,$errors,[ref]$extensions,$false,$null)
  $reports.Add([pscustomobject]@{Floor=$name;BoundaryLayer=$plan.BoundaryLayer;SourceCount=$objects.Count;ColumnCount=$plan.Columns.Count;ReturnedBeams=$beams.Count;Errors=@($errors);Seconds=$timer.Elapsed.TotalSeconds})
 } catch {
  $reports.Add([pscustomobject]@{Floor=$name;Exception=$_.Exception.GetBaseException().Message;Errors=@($errors);Seconds=$timer.Elapsed.TotalSeconds})
 }
}
$reports | ConvertTo-Json -Depth 5 | Set-Content $ReportFile -Encoding UTF8
$reports | ConvertTo-Json -Depth 5