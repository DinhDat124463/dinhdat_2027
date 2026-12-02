param([Parameter(Mandatory)][string]$Bin,[Parameter(Mandatory)][string]$Out)
$ErrorActionPreference='Stop'
Set-Location $Bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $Bin "$name.dll"))}
$static=[Reflection.BindingFlags]'Static,Public,NonPublic'
$asm=[kcs_sanhop_core.molFunc_ColumnCap].Assembly
function Method($name){foreach($t in $asm.GetTypes()){$m=$t.GetMethod($name,$static);if($m){return $m}};throw "missing $name"}
function Call($m){$args0=$args;$p=$m.GetParameters();$a=New-Object object[] $p.Count;for($i=0;$i -lt $p.Count;$i++){if($i -lt $args0.Count){$v=$args0[$i];if($null -ne $v){$v=$v.psobject.BaseObject};$a[$i]=$v}else{$a[$i]=[Type]::Missing}};return ,$m.Invoke($null,$a)}
$restore=Method 'Restore_Scan_Objects'; $openingsOf=Method 'Get_Plan_Structural_Openings'; $drawMu=Method 'Draw_Mu'; $boundaries=Method 'Get_Structural_Boundaries'
$text=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop'))
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject($text,[kcs_sanhop_core.cSTR_SanHopBuilding])
$lines=[Collections.Generic.List[string]]::new()
foreach($floor in $building.Floors){
 $plan=$floor.Plan; if($plan.Beams.Count -eq 0){continue}
 $errors=[Collections.Generic.List[string]]::new()
 $env1=Call $boundaries $plan.Beams $plan.Columns $errors
 $x0=($env1[0].Points|Measure-Object X -Minimum).Minimum; $y0=($env1[0].Points|Measure-Object Y -Minimum).Minimum
 $mu=Call $drawMu (Call $restore (Call $openingsOf $plan)) $plan.Columns '' 'KCS_CHI' '' $errors $plan.Beams ([decimal]6) $null
 $lines.Add("## $($floor.Name) errors=$($errors -join ' ')")
 foreach($m in $mu){
  $xs=$m.points|Measure-Object X -Minimum -Maximum; $ys=$m.points|Measure-Object Y -Minimum -Maximum
  $lines.Add(("cap {0}: x {1}..{2} y {3}..{4} pts={5} holes={6}" -f $m.xdata,[math]::Round($xs.Minimum-$x0),[math]::Round($xs.Maximum-$x0),[math]::Round($ys.Minimum-$y0),[math]::Round($ys.Maximum-$y0),$m.points.Count,$m.inner_loops.Count))
 }
}
[IO.File]::WriteAllLines($Out,$lines,[Text.UTF8Encoding]::new($true))
