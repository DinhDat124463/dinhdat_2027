$ErrorActionPreference='Stop'
$bin='D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_core\bin\Debug'
Set-Location $bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin "$name.dll"))}
$text=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input-now.sanhop'))
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject($text,[kcs_sanhop_core.cSTR_SanHopBuilding])
$plan=($building.Floors | Where-Object { $_.Name -eq 'Tầng 3' }).Plan
function Show($beams,$label){ "== $label ($($beams.Count) dầm)"; $minX=19142537
 foreach($b in $beams){ $x1=[Math]::Min($b.spoint.X,$b.epoint.X); if($x1 -gt $minX+4000){continue}
 "D{0}: ({1:0},{2:0})->({3:0},{4:0}) b={5}x{6} align={7}/{8}" -f $b.id,$b.spoint.X,$b.spoint.Y,$b.epoint.X,$b.epoint.Y,$b.section.b,$b.section.h,$b.align_setting.Align_Mode,$b.align_setting.Offset } }
Show $plan.Beams 'Đã lưu'
$m=[kcs_sanhop_core.molFunc_BeamArrangement].GetMethod('Recognize_Floor_Beams',[Reflection.BindingFlags]'Static,NonPublic,Public')
foreach($merge in $true,$false){ $err=[Collections.Generic.List[string]]::new(); $r=$m.Invoke($null,@($plan,$merge,$err,$null)); if($r){ Show $r.Beams ("Nhận diện lại, gộp=" + $merge) } else { "lỗi: $err" } }
"--- lỗ mở (điểm)"
foreach($o in $plan.StructuralOpenings){ $j=[Newtonsoft.Json.Linq.JObject]::Parse($o.Json); ($j['points'] | ForEach-Object { "({0:0},{1:0})" -f [double]$_['X'],[double]$_['Y'] }) -join ' ' }