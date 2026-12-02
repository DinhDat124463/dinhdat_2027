param($bin)
Set-Location $bin
$asm=[Reflection.Assembly]::LoadFrom("$bin\kcs_sanhop_core.dll")
$mod=$asm.GetType('kcs_sanhop_core.molFunc_BottomRebarAuto'); if(-not $mod){$mod=$asm.GetTypes()|?{$_.Name -eq 'molFunc_BottomRebarAuto'}}
$m=$mod.GetMethod('Merge_Rebar_Strip',[Reflection.BindingFlags]'Static,NonPublic,Public')
$ptType=$m.GetParameters()[0].ParameterType
$P=$ptType.GetGenericArguments()[0]; $Pt=$P.GetGenericArguments()[0]; "List=$P Point=$Pt"
function New-Ranges { New-Object $ptType.FullName }

$bridgeType=$ptType
# case1: two wide strips separated by narrow bridge covering [0,4000]
$ranges=[Activator]::CreateInstance($ptType); $bridges=[Activator]::CreateInstance($ptType)
$pts=[Activator]::CreateInstance($P)
$mk={param($l,$b,$r,$t) $lst=[Activator]::CreateInstance($P); foreach($xy in @(@($l,$b),@($r,$b),@($r,$t),@($l,$t))){ $p=[Activator]::CreateInstance($Pt); $p.X=[decimal]$xy[0]; $p.Y=[decimal]$xy[1]; $lst.Add($p)}; ,$lst}
$m.Invoke($null,@($ranges,[decimal]0,[decimal]4000,[decimal]0,[decimal]1000,[decimal]301,$bridges))
$bridges.Add((& $mk 0 1000 5000 1200))
$m.Invoke($null,@($ranges,[decimal]0,[decimal]4000,[decimal]1200,[decimal]2000,[decimal]301,$bridges))
"case1 bridged: count=$($ranges.Count) upper=$($ranges[0][2].Y)"
# case2: bridge too short -> no merge
$ranges=[Activator]::CreateInstance($ptType); $bridges=[Activator]::CreateInstance($ptType)
$m.Invoke($null,@($ranges,[decimal]0,[decimal]4000,[decimal]0,[decimal]1000,[decimal]301,$bridges))
$bridges.Add((& $mk 500 1000 5000 1200))
$m.Invoke($null,@($ranges,[decimal]0,[decimal]4000,[decimal]1200,[decimal]2000,[decimal]301,$bridges))
"case2 not covered: count=$($ranges.Count)"
# case3: no bridges (cap rebar path) direct adjacency
$ranges=[Activator]::CreateInstance($ptType)
$m.Invoke($null,@($ranges,[decimal]0,[decimal]4000,[decimal]0,[decimal]1000,[decimal]301,$null))
$m.Invoke($null,@($ranges,[decimal]0,[decimal]4000,[decimal]1000,[decimal]2000,[decimal]301,$null))
$m.Invoke($null,@($ranges,[decimal]0,[decimal]4000,[decimal]2100,[decimal]3000,[decimal]301,$null))
"case3 no bridges: count=$($ranges.Count)"

