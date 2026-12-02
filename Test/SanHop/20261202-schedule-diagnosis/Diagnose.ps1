$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
$bin='D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\bin\Debug'
Set-Location $bin
foreach($n in 'kcs_common','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom("$bin\$n.dll")}
$d=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText("$PSScriptRoot\input.sanhop"),[kcs_sanhop_core.cSTR_SanHopBuilding])
$e=[Collections.Generic.List[string]]::new()
foreach($f in $d.Floors){
 if($f.Name -eq 'Tầng 1'){continue}
 $r=[kcs_sanhop_core.molFunc_SlabSchedule]::Build_Slab_Schedule($f.Plan,$f.Name,$e,$true)
 "$($f.Name): count=$($r.Count) $($e -join ' | ')"
}