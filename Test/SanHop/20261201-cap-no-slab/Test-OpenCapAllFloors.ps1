$ErrorActionPreference='Stop'
$Bin=Join-Path $PSScriptRoot 'ODA\bin'
Set-Location $Bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $Bin "$name.dll"))}
$static=[Reflection.BindingFlags]'Static,Public,NonPublic'
$asm=[kcs_sanhop_core.molFunc_ColumnCap].Assembly
function Method($name){foreach($t in $asm.GetTypes()){$m=$t.GetMethod($name,$static);if($m){return $m}};throw "missing $name"}
function Check($ok,$label){if(-not $ok){throw "FAIL $label"};"PASS $label"}
function As-Json($d){[Newtonsoft.Json.JsonConvert]::SerializeObject($d)}
function Call($m){$args0=$args;$p=$m.GetParameters();$a=New-Object object[] $p.Count;for($i=0;$i -lt $p.Count;$i++){if($i -lt $args0.Count){$v=$args0[$i];if($null -ne $v){$v=$v.psobject.BaseObject};$a[$i]=$v}else{$a[$i]=[Type]::Missing}};return ,$m.Invoke($null,$a)}
function Copy-Of($d){return ,[Newtonsoft.Json.JsonConvert]::DeserializeObject((As-Json $d),$d.GetType())}
$restore=Method 'Restore_Scan_Objects'; $openingsOf=Method 'Get_Plan_Structural_Openings'; $one=Method 'Draw_Open_Cap'; $planFn=Method 'Draw_Plan_Open_Cap'
$text=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop'))
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject($text,[kcs_sanhop_core.cSTR_SanHopBuilding])
$before=As-Json $building
foreach($floor in $building.Floors){
 $plan=$floor.Plan
 $e1=[Collections.Generic.List[string]]::new(); $e2=[Collections.Generic.List[string]]::new()
 $got=$planFn.Invoke($null,[object[]]@($plan,[decimal]5,$e1))
 if($plan.Beams.Count -eq 0 -or $plan.Columns.Count -eq 0){ Check ($e1.Count -gt 0 -or $got.Count -eq 0) "$($floor.Name): no beams/columns -> error or empty ($($e1 -join ' '))"; continue }
 $ops=Call $openingsOf $plan
 $objs=Call $restore $ops
 $expected=Call $one $objs (Copy-Of $plan.Columns) (Copy-Of $plan.Beams) ([decimal]5) $e2
 Check ((As-Json $got) -ceq (As-Json $expected)) "$($floor.Name): identical to Draw_Open_Cap ($($got.Count) regions, $(@($got | % { $_.xdata } | Select-Object -Unique).Count) columns) errors=$($e1 -join ' ')"
}
$e=[Collections.Generic.List[string]]::new()
$d6=$planFn.Invoke($null,[object[]]@($building.Floors[1].Plan,[decimal]6,$e)); $d5=$planFn.Invoke($null,[object[]]@($building.Floors[1].Plan,[decimal]5,$e))
Check ((As-Json $d6) -cne (As-Json $d5)) 'divisor 6 differs from divisor 5'
Check ((As-Json $building) -ceq $before) 'floor records not modified'
