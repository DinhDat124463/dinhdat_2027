$ErrorActionPreference='Stop'
$bin='D:\dinhdat_2027\Test\SanHop\20261201-all-floor-shear\bin'
Set-Location $bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin "$name.dll"))}
$text=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop'))
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject($text,[kcs_sanhop_core.cSTR_SanHopBuilding])
$floor=$building.Floors | Where-Object { $_.Name -eq 'Tầng 3' }
$plan=$floor.Plan
"Tầng 3: $($plan.Beams.Count) dầm, $($plan.Columns.Count) cột, prefix=$($plan.BeamNamePrefix)"
$minX=($plan.Beams | ForEach-Object { [Math]::Min($_.spoint.X,$_.epoint.X) } | Measure-Object -Minimum).Minimum
"minX=$minX"
foreach($b in $plan.Beams){
 $x1=[Math]::Min($b.spoint.X,$b.epoint.X); $x2=[Math]::Max($b.spoint.X,$b.epoint.X)
 if($x1 -gt $minX+4000){continue}
 "D{0}: ({1:0},{2:0})->({3:0},{4:0}) b={5} h={6} align={7} off={8}" -f $b.id,$b.spoint.X,$b.spoint.Y,$b.epoint.X,$b.epoint.Y,$b.section.b,$b.section.h,$b.align_setting.Align_Mode,($b.align_setting | ConvertTo-Json -Compress -Depth 2)
}
"--- cột gần cạnh trái"
foreach($c in $plan.Columns){ if($c.insertion_point.X -lt $minX+1500){ "C{0}: ({1:0},{2:0}) cx={3} cy={4}" -f $c.id,$c.insertion_point.X,$c.insertion_point.Y,$c.cx,$c.cy } }
"--- lỗ mở"
foreach($o in $plan.StructuralOpenings){ $j=[Newtonsoft.Json.Linq.JObject]::Parse($o.Json); "$($o.ObjectKind) layer=$($j['layer_cad']) xdata=$($j['xdata'])" }
