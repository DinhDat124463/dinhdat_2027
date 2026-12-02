param([string]$Bin='D:\dinhdat_2027\Test\SanHop\20261201-all-floor-layout\ODA\bin')
$ErrorActionPreference='Stop'
Set-Location $Bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $Bin "$name.dll"))}
$static=[Reflection.BindingFlags]'Static,Public,NonPublic'
$asm=[kcs_sanhop_core.molFunc_ColumnCap].Assembly
function Method($name){foreach($t in $asm.GetTypes()){$m=$t.GetMethod($name,$static);if($m){return $m}};throw "missing $name"}
function Call($m){$args0=$args;$p=$m.GetParameters();$a=New-Object object[] $p.Count;for($i=0;$i -lt $p.Count;$i++){if($i -lt $args0.Count){$v=$args0[$i];if($null -ne $v){$v=$v.psobject.BaseObject};$a[$i]=$v}else{$a[$i]=[Type]::Missing}};return ,$m.Invoke($null,$a)}
$restore=Method 'Restore_Scan_Objects'
$openingsOf=Method 'Get_Plan_Structural_Openings'
$boundaries=Method 'Get_Structural_Boundaries'
$stairs=Method 'Recognize_Stair_Openings'
$drawMu=Method 'Draw_Mu'
$text=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop'))
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject($text,[kcs_sanhop_core.cSTR_SanHopBuilding])
$inv=[Globalization.CultureInfo]::InvariantCulture
foreach($floor in $building.Floors){
 $plan=$floor.Plan
 if($plan.Beams.Count -eq 0){continue}
 $errors=[Collections.Generic.List[string]]::new()
 $env1=Call $boundaries $plan.Beams $plan.Columns $errors
 $openings=Call $openingsOf $plan
 $stairList=Call $stairs (Call $restore $openings) '' 'KCS_CHI' '' $env1 $errors
 $muErrors=[Collections.Generic.List[string]]::new()
 $mu=Call $drawMu (Call $restore $openings) $plan.Columns '' 'KCS_CHI' '' $muErrors $plan.Beams ([decimal]6) $null
 $all=@(); $env1 | % { $all+=$_.Points }
 $minX=($all|Measure-Object X -Minimum).Minimum-1500; $maxX=($all|Measure-Object X -Maximum).Maximum+1500
 $minY=($all|Measure-Object Y -Minimum).Minimum-1500; $maxY=($all|Measure-Object Y -Maximum).Maximum+1500
 $sb=[Text.StringBuilder]::new()
 function P($pts){($pts | % { ([double]$_.X-$minX).ToString('0',$inv)+','+($maxY-[double]$_.Y).ToString('0',$inv) }) -join ' '}
 [void]$sb.AppendLine("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 $([int]($maxX-$minX)) $([int]($maxY-$minY))' style='background:#0d1a40'>")
 foreach($e in $env1){[void]$sb.AppendLine("<polygon points='$(P $e.Points)' fill='#1f3a7a' stroke='white' stroke-width='30'/>")}
 foreach($s in $stairList){[void]$sb.AppendLine("<polygon points='$(P $s.Points)' fill='#0d1a40' stroke='cyan' stroke-width='40' stroke-dasharray='200 100'/>")}
 foreach($b in $plan.Beams){[void]$sb.AppendLine("<polygon points='$(P $b.Get_Regions())' fill='#888' fill-opacity='0.5' stroke='none'/>")}
 foreach($c in $plan.Columns){[void]$sb.AppendLine("<polygon points='$(P $c.Get_Regions())' fill='orange'/>"); $cp=$c.Get_Regions(); [void]$sb.AppendLine("<text x='$((([double]$cp[0].X)-$minX).ToString('0',$inv))' y='$(($maxY-[double]$cp[0].Y+400).ToString('0',$inv))' fill='orange' font-size='350'>C$($c.id)</text>")}
 foreach($m in (Call $restore $plan.ColumnCaps)){[void]$sb.AppendLine("<polygon points='$(P $m.points)' fill='red' fill-opacity='0.35' stroke='red' stroke-width='25'/>")}
 foreach($m in $mu){[void]$sb.AppendLine("<polygon points='$(P $m.points)' fill='none' stroke='lime' stroke-width='25' stroke-dasharray='80 60'/>")}
 [void]$sb.AppendLine("</svg>")
 $file=Join-Path $PSScriptRoot ("caps-" + ($floor.Name -replace '\s','_') + ".svg")
 [IO.File]::WriteAllText($file,$sb.ToString())
 "$($floor.Name): boundaries=$($env1.Count) stairs=$($stairList.Count) storedCaps=$($plan.ColumnCaps.Count) recomputed=$($mu.Count) errors=$($errors -join ' ') $($muErrors -join ' ')"
}
