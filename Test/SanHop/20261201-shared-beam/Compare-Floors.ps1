param([string]$Bin,[string]$Out)
$ErrorActionPreference='Stop'
Set-Location $Bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $Bin "$name.dll"))}
$text=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input-now.sanhop'))
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject($text,[kcs_sanhop_core.cSTR_SanHopBuilding])
$m=[kcs_sanhop_core.molFunc_BeamArrangement].GetMethod('Recognize_Floor_Beams',[Reflection.BindingFlags]'Static,NonPublic,Public')
$lines=New-Object Collections.Generic.List[string]
foreach($floor in $building.Floors){ foreach($merge in $true,$false){
 $err=[Collections.Generic.List[string]]::new(); $r=$m.Invoke($null,@($floor.Plan,$merge,$err,$null))
 if(-not $r){ $lines.Add("$($floor.Name) gop=$merge LOI: $($err -join ' ')"); continue }
 $lines.Add("$($floor.Name) gop=$merge : $($r.Beams.Count) dam")
 foreach($b in ($r.Beams | Sort-Object {[Math]::Round([Math]::Min($_.spoint.X,$_.epoint.X))},{[Math]::Round([Math]::Min($_.spoint.Y,$_.epoint.Y))})){
  $lines.Add(("  ({0:0},{1:0})-({2:0},{3:0}) {4}x{5}" -f [Math]::Min($b.spoint.X,$b.epoint.X),[Math]::Min($b.spoint.Y,$b.epoint.Y),[Math]::Max($b.spoint.X,$b.epoint.X),[Math]::Max($b.spoint.Y,$b.epoint.Y),$b.section.b,$b.section.h)) }
 $lines.Add("  ext: " + (($r.BeamExtensions | ForEach-Object { "{0:0}/{1:0}" -f $_.StartExtension,$_.EndExtension }) -join ' '))
}}
[IO.File]::WriteAllLines($Out,$lines,(New-Object Text.UTF8Encoding $true))
