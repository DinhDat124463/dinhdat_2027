param([string]$BinDirectory,[string]$Phase)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $BinDirectory $name))}
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop')),[kcs_sanhop_core.cSTR_SanHopBuilding])
$recognize=[kcs_sanhop_core.molFunc_BeamArrangement].GetMethod('Recognize_Floor_Beams',[Reflection.BindingFlags]'Static,NonPublic,Public')
$reports=@()
foreach($floor in $building.Floors){foreach($merge in $true,$false){
 $errors=[Collections.Generic.List[string]]::new();$before=[Newtonsoft.Json.JsonConvert]::SerializeObject($floor.Plan)
 $result=$recognize.Invoke($null,[object[]]@($floor.Plan,$merge,$errors,$null))
 $beams=$null;$extensions=$null;$openings=$null;$count=0
 if($null-ne $result){$count=$result.Beams.Count;$beams=[Newtonsoft.Json.JsonConvert]::SerializeObject($result.Beams);$extensions=[Newtonsoft.Json.JsonConvert]::SerializeObject($result.BeamExtensions);$openings=[Newtonsoft.Json.JsonConvert]::SerializeObject($result.StructuralOpenings)}
 $reports+=[pscustomobject]@{Floor=$floor.Name;Merge=$merge;Count=$count;Errors=@($errors);Beams=$beams;Extensions=$extensions;Openings=$openings;InputUnchanged=($before-eq [Newtonsoft.Json.JsonConvert]::SerializeObject($floor.Plan))}
}}
$reports|ConvertTo-Json -Depth 5|Set-Content (Join-Path $PSScriptRoot "$Phase.json") -Encoding UTF8
$reports|Select-Object Floor,Merge,Count,Errors,InputUnchanged|ConvertTo-Json -Depth 4