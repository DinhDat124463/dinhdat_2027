$ErrorActionPreference='Stop'
$bin='D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\bin\Debug'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))}
$doc=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop')))
$f=@($doc['Floors']|Where-Object {[string]$_['Id']-eq [string]$doc['ActiveFloorId']})[0]
$plan=[Newtonsoft.Json.JsonConvert]::DeserializeObject($f['Plan'].ToString(),[kcs_sanhop_core.cSTR_SanHopProject])
$o=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($plan.SourceObjects)
$errors=[Collections.Generic.List[string]]::new()
$reports=@()
foreach($merge in $true,$false){
 $ext=[Collections.Generic.List[kcs_sanhop_core.cSTR_BeamExtension]]::new()
 $b=[kcs_sanhop_core.molFunc_BeamArrangement]::Arrange_Beams_With_Extensions($o,$plan.BoundaryLayer,$plan.OpeningLayer,$plan.Columns,$errors,[ref]$ext,$merge,$null)
 $duplicateGroups=@($b|Group-Object { $ends=@(('{0},{1}'-f $_.spoint.X,$_.spoint.Y),('{0},{1}'-f $_.epoint.X,$_.epoint.Y))|Sort-Object;'{0}|{1}|{2}x{3}|{4}|{5}|{6}' -f $ends[0],$ends[1],$_.section.b,$_.section.h,$_.align_setting.Offset,$_.dy,$_.level_id }|Where-Object Count -gt 1)
 $names=[kcs_sanhop_core.molFunc_BeamNaming]::Get_Beam_Names($b,$plan.Columns,'D',$errors)
 $dupes=@($duplicateGroups|ForEach-Object {[pscustomobject]@{Copies=$_.Count;Ids=@($_.Group|ForEach-Object {$_.id});Names=@($_.Group|ForEach-Object {$names[$_.id]});Axis=$_.Name}})
 $render=[kcs_sanhop_core.molFunc_PlanEditing]::Draw_Beam_Members($b,0,75,$null,$names,$true,$null)
 $labels=@($render|Where-Object {$_ -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingText]})
 $reports+= [pscustomobject]@{Floor=[string]$f['Name'];Merge=$merge;Count=$b.Count;DuplicateGroups=$dupes;ExtraExactDuplicates=($duplicateGroups|ForEach-Object {$_.Count-1}|Measure-Object -Sum).Sum;LabelNames=@($labels|Group-Object text_string|ForEach-Object {[pscustomobject]@{Name=$_.Name;Count=$_.Count}});Errors=@($errors)}
}
$reports|ConvertTo-Json -Depth 8|Set-Content (Join-Path $PSScriptRoot 'duplicates.json') -Encoding UTF8
$reports|ConvertTo-Json -Depth 8