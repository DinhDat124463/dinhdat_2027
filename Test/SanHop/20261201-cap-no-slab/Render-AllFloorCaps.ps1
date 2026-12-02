$ErrorActionPreference='Stop'
$Bin=Join-Path $PSScriptRoot 'ODA\bin'
Set-Location $Bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $Bin "$name.dll"))}
$static=[Reflection.BindingFlags]'Static,Public,NonPublic'
$asm=[kcs_sanhop_core.molFunc_ColumnCap].Assembly
function Method($name){foreach($t in $asm.GetTypes()){$m=$t.GetMethod($name,$static);if($m){return $m}};throw "missing $name"}
function Call($m){$args0=$args;$p=$m.GetParameters();$a=New-Object object[] $p.Count;for($i=0;$i -lt $p.Count;$i++){if($i -lt $args0.Count){$v=$args0[$i];if($null -ne $v){$v=$v.psobject.BaseObject};$a[$i]=$v}else{$a[$i]=[Type]::Missing}};return ,$m.Invoke($null,$a)}
$restore=Method 'Restore_Scan_Objects'; $openingsOf=Method 'Get_Plan_Structural_Openings'; $boundaries=Method 'Get_Structural_Boundaries'; $stairs=Method 'Recognize_Stair_Openings'; $batch=Method 'Draw_All_Floor_Mu'
$text=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop'))
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject($text,[kcs_sanhop_core.cSTR_SanHopBuilding])
$results=[Collections.Generic.List[string]]::new()
$got=$batch.Invoke($null,[object[]]@($building.Floors,[decimal]6,$results,$null))
$results | Set-Content -Encoding utf8 (Join-Path $PSScriptRoot 'all-floor-caps-result.txt')
$inv=[Globalization.CultureInfo]::InvariantCulture
foreach($floor in $building.Floors){
 if(-not $got.ContainsKey($floor.Id)){continue}
 $plan=$floor.Plan; $errors=[Collections.Generic.List[string]]::new()
 $env1=Call $boundaries $plan.Beams $plan.Columns $errors
 $st=Call $stairs (Call $restore (Call $openingsOf $plan)) '' 'KCS_CHI' '' $env1 $errors
 $all=@(); $env1 | % { $all+=$_.Points }
 $minX=($all|Measure-Object X -Minimum).Minimum-1000; $maxX=($all|Measure-Object X -Maximum).Maximum+1000
 $minY=($all|Measure-Object Y -Minimum).Minimum-1000; $maxY=($all|Measure-Object Y -Maximum).Maximum+1000
 function P($pts){($pts | % { ([double]$_.X-$minX).ToString('0',$inv)+','+($maxY-[double]$_.Y).ToString('0',$inv) }) -join ' '}
 $sb=[Text.StringBuilder]::new()
 [void]$sb.AppendLine("<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 $([int]($maxX-$minX)) $([int]($maxY-$minY))' width='1800'><rect width='100%' height='100%' fill='#0d1a40'/>")
 foreach($e in $env1){[void]$sb.AppendLine("<polygon points='$(P $e.Points)' fill='#1f3a7a' stroke='white' stroke-width='30'/>")}
 foreach($s in $st){[void]$sb.AppendLine("<polygon points='$(P $s.Points)' fill='#0d1a40' stroke='white' stroke-width='25' stroke-dasharray='200 100'/>")}
 foreach($b in $plan.Beams){[void]$sb.AppendLine("<polygon points='$(P $b.Get_Regions())' fill='#9aa5c0' fill-opacity='0.45'/>")}
 foreach($m in $got[$floor.Id]){[void]$sb.AppendLine("<polygon points='$(P $m.points)' fill='#c0143c' fill-opacity='0.45' stroke='red' stroke-width='30' stroke-dasharray='120 70'/>")}
 foreach($c in $plan.Columns){$cp=$c.Get_Regions();[void]$sb.AppendLine("<polygon points='$(P $cp)' fill='orange'/><text x='$((([double]$cp[0].X)-$minX).ToString('0',$inv))' y='$(($maxY-[double]$cp[0].Y+420).ToString('0',$inv))' fill='orange' font-size='330'>C$($c.id)</text>")}
 [void]$sb.AppendLine("<text x='200' y='500' fill='white' font-size='420'>$($floor.Name) — $($results | ? { $_ -like "$($floor.Name):*" })</text></svg>")
 [IO.File]::WriteAllText((Join-Path $PSScriptRoot ("final-" + $floor.Name.Replace(' ','_') + ".svg")),$sb.ToString(),[Text.UTF8Encoding]::new($false))
}
