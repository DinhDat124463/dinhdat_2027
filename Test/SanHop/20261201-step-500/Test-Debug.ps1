$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($n in 'kcs_common','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom("D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\bin\Debug\$n.dll")}
$d=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText("$PSScriptRoot\input.sanhop"),[kcs_sanhop_core.cSTR_SanHopBuilding])
$p=($d.Floors|Where-Object Name -eq 'Tầng 3').Plan
$e=[Collections.Generic.List[string]]::new()
$m=[kcs_sanhop_core.molFunc_BeamArrangement].GetMethod('Recognize_Floor_Beams',[Reflection.BindingFlags]'Static,NonPublic')
foreach($merge in $true,$false){
$r=$m.Invoke($null,@($p,$merge,$e,$null))
if($e.Count){throw ($e -join ' ')}
$beams=@($r.Beams|Where-Object {[math]::Abs($_.spoint.X-19143627) -lt 1 -and [math]::Abs($_.epoint.X-19143627) -lt 1})
foreach($y in -336200,-338000,-340600){
 if(-not @($beams|Where-Object {[math]::Min($_.spoint.Y,$_.epoint.Y) -le $y -and [math]::Max($_.spoint.Y,$_.epoint.Y) -ge $y}).Count){throw "gap at $y"}
}
foreach($y in -335989,-340829){
 $h=@($r.Beams|Where-Object {[math]::Abs($_.spoint.Y-$y) -lt 1 -and [math]::Abs($_.epoint.Y-$y) -lt 1 -and [math]::Abs([math]::Max($_.spoint.X,$_.epoint.X)-19144127) -lt 1})
 if($h.Count -ne 1){throw "header not extended at $y"}
 if(-not @($r.BeamExtensions|Where-Object {$_.BeamId -eq $h[0].id -and ($_.StartExtension -eq 500 -or $_.EndExtension -eq 500)}).Count){throw 'missing extension state'}
}
"PASS connected route merge=$merge count=$($r.Beams.Count)"
}