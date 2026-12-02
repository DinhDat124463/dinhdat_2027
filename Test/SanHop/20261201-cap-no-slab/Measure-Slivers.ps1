param([string]$Bin='D:\dinhdat_2027\Test\SanHop\20261201-all-floor-layout\ODA\bin',[int]$Index=1)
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
$text=[IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop'))
$building=[Newtonsoft.Json.JsonConvert]::DeserializeObject($text,[kcs_sanhop_core.cSTR_SanHopBuilding])
$Floor=$building.Floors[$Index].Name; $plan=$building.Floors[$Index].Plan
$errors=[Collections.Generic.List[string]]::new()
$env1=Call $boundaries $plan.Beams $plan.Columns $errors
$x0=($env1[0].Points|Measure-Object X -Minimum).Minimum; $y0=($env1[0].Points|Measure-Object Y -Minimum).Minimum
function Rel($v,$o){[math]::Round([double]$v-[double]$o)}
function Box($pts){"x {0}..{1}  y {2}..{3}" -f (Rel ($pts|Measure-Object X -Minimum).Minimum $x0),(Rel ($pts|Measure-Object X -Maximum).Maximum $x0),(Rel ($pts|Measure-Object Y -Minimum).Minimum $y0),(Rel ($pts|Measure-Object Y -Maximum).Maximum $y0)}
"== $Floor (toạ độ tương đối so với góc dưới trái biên sàn, mm)"
$openings=Call $openingsOf $plan
$st=Call $stairs (Call $restore $openings) '' 'KCS_CHI' '' $env1 $errors
foreach($s in $st){"ô thang polygon=$($s.IsPolygonOpening): $(Box $s.Points)"}
foreach($b in $plan.Beams){"dầm D$($b.id) b=$($b.section.b): $(Box $b.Get_Regions())"}
foreach($c in $plan.Columns){"cột C$($c.id): $(Box $c.Get_Regions())"}
foreach($m in (Call $restore $plan.ColumnCaps)){
 $w=(($m.points|Measure-Object X -Maximum).Maximum-($m.points|Measure-Object X -Minimum).Minimum)
 $h=(($m.points|Measure-Object Y -Maximum).Maximum-($m.points|Measure-Object Y -Minimum).Minimum)
 "mũ cột $($m.xdata): $(Box $m.points)  (rộng $([math]::Round($w)) x cao $([math]::Round($h)), lỗ trong=$($m.inner_loops.Count))"
}
"-- mũ mở đã lưu"
foreach($m in (Call $restore $plan.OpenCaps)){
 "mũ mở cột $($m.xdata): $(Box $m.points)  lỗ trong=$($m.inner_loops.Count) số đỉnh=$($m.points.Count)"
}
"active floor id: $($building.ActiveFloorId)  =>  " + (($building.Floors | ? { $_.Id -eq $building.ActiveFloorId }).Name)
"-- mũ mở tính lại bằng Draw_Open_Cap (hệ số 5)"
$drawOpen=Method 'Draw_Open_Cap'
$oe=[Collections.Generic.List[string]]::new()
$oc=Call $drawOpen (Call $restore $openings) $plan.Columns $plan.Beams ([decimal]5) $oe
"lỗi: $($oe -join ' ')  số vùng: $($oc.Count)"
foreach($m in $oc){ "mũ mở cột $($m.xdata): $(Box $m.points) lỗ=$($m.inner_loops.Count)" }
