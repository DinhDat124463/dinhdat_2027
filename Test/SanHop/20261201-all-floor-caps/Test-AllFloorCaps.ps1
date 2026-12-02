$ErrorActionPreference='Stop'
$bin=Join-Path $PSScriptRoot 'ODA\bin'
Set-Location $bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin "$name.dll"))}
$static=[Reflection.BindingFlags]'Static,Public,NonPublic'
function Check($ok,$label){if(-not $ok){throw "FAIL $label"};"PASS $label"}
function As-Json($data){[Newtonsoft.Json.JsonConvert]::SerializeObject($data,[Newtonsoft.Json.Formatting]::None)}
function Call($m){$args0=$args;$p=$m.GetParameters();$a=New-Object object[] $p.Count;for($i=0;$i -lt $p.Count;$i++){if($i -lt $args0.Count){$a[$i]=$args0[$i]}else{$a[$i]=[Type]::Missing}};return ,$m.Invoke($null,$a)}

$text=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop'))
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject($text,[kcs_sanhop_core.cSTR_SanHopBuilding])
$before=As-Json $building
$cap=[kcs_sanhop_core.molFunc_ColumnCap]
$batch=$cap.GetMethod('Draw_All_Floor_Mu',$static)
Check ($null -ne $batch) 'Draw_All_Floor_Mu exists'
$results=[Collections.Generic.List[string]]::new()
$got=$batch.Invoke($null,[object[]]@($building.Floors,[decimal]6,$results,$null))
"Results: $($results -join ' / ')"
Check ($results.Count -eq $building.Floors.Count) 'one result line per floor'
Check ((As-Json $building) -ceq $before) 'floor records not modified'

$scanType=[kcs_sanhop_core.molFunc_ColumnCap].Assembly.GetTypes() | Where-Object { $_.GetMethod('Restore_Scan_Objects',$static) } | Select-Object -First 1
$restore=$scanType.GetMethod('Restore_Scan_Objects',$static)
$capture=([kcs_sanhop_core.molFunc_ColumnCap].Assembly.GetTypes() | Where-Object { $_.GetMethod('Capture_Structural_Openings',$static) } | Select-Object -First 1).GetMethod('Capture_Structural_Openings',$static)
$one=$cap.GetMethod('Draw_Mu',$static)
foreach($floor in $building.Floors){
 $plan=$floor.Plan; "floor $($floor.Name) openings=$($plan.StructuralOpenings.Count) source=$($plan.SourceObjects.Count)"
 $openings=$plan.StructuralOpenings
 if($null -eq $openings -or $openings.Count -eq 0){$openings=Call $capture (Call $restore $plan.SourceObjects) $plan.OpeningLayer}
 $errors=[Collections.Generic.List[string]]::new()
 $columns=[Newtonsoft.Json.JsonConvert]::DeserializeObject((As-Json $plan.Columns),$plan.Columns.GetType())
 $beams=[Newtonsoft.Json.JsonConvert]::DeserializeObject((As-Json $plan.Beams),$plan.Beams.GetType())
 $expected=$one.Invoke($null,[object[]]@((Call $restore $openings),$columns,'','KCS_CHI','',$errors,$beams,[decimal]6,$null))
 if($errors.Count -gt 0){ Check (-not $got.ContainsKey($floor.Id)) "failed floor omitted: $($floor.Name) ($($errors -join ' '))";continue }
 Check ((As-Json $expected) -ceq (As-Json $got[$floor.Id])) "caps identical to single-floor Draw_Mu: $($floor.Name) ($($expected.Count) vùng)"
}
$got2=$batch.Invoke($null,[object[]]@($building.Floors,[decimal]5,$results,$null))
$changed=$false
foreach($key in $got.Keys){ if((As-Json $got[$key]) -cne (As-Json $got2[$key])){$changed=$true} }
Check $changed 'divisor 5 gives different caps than divisor 6'
