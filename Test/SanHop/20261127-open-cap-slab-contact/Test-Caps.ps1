param([string]$Mode)
$ErrorActionPreference='Stop'
$bin=Join-Path $PSScriptRoot "$Mode\bin"
Set-Location $bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($n in 'kcs_common','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin "$n.dll"))}
$doc=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop')))
$floor=@($doc['Floors']|Where-Object {$_['Name'].ToString() -eq 'Tầng 5'})[0]
$p=[Newtonsoft.Json.JsonConvert]::DeserializeObject($floor['Plan'].ToString(),[kcs_sanhop_core.cSTR_SanHopProject])
$geometry=[kcs_sanhop_core.molFunc_ColumnCap]
$draw=$geometry.GetMethod('Draw_Open_Cap',[Reflection.BindingFlags]'Static,Public,NonPublic')
$errors=[Collections.Generic.List[string]]::new()
$markers=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.StructuralOpenings)
function Check($ok,$label){if(-not $ok){throw "FAIL $label"}; "PASS $label"}
function New-Caps($source,$divisor){return ,$draw.Invoke($null,[object[]]@($source.PSObject.BaseObject,$p.Columns,$p.Beams,[decimal]$divisor,$errors))}
$old=$geometry::Draw_Mu($markers,$p.Columns,'','KCS_CHI','',$errors,$p.Beams,$p.OpenCapDivisor,$null)
$actual=New-Caps $markers $p.OpenCapDivisor
"New cap IDs $($actual.xdata -join ',') | errors $errors"
Check ($errors.Count -eq 0) 'open cap calculation succeeds'
$eps=0.01
$beam=@($p.Beams|Where-Object {$_.spoint.Y -eq $p.Columns[8].insertion_point.Y -and $_.epoint.Y -eq $_.spoint.Y})[0]
$edge=($beam.Get_Regions().Y|Measure-Object -Maximum).Maximum
foreach($id in '9','10'){
 $prior=@($old|Where-Object xdata -eq $id)[0]
 $new=@($actual|Where-Object xdata -eq $id)
 Check ($new.Count -eq 1 -and $new[0].points.Count -eq 4 -and $new[0].inner_loops.Count -eq 0) "single rectangular slab cap $id"
 $above=@($prior.points|Where-Object {$_.Y -ge $edge-$eps})
 $xmin=($above.X|Measure-Object -Minimum).Minimum;$xmax=($above.X|Measure-Object -Maximum).Maximum
 $ymax=($above.Y|Measure-Object -Maximum).Maximum
 foreach($x in $xmin,$xmax){foreach($y in $edge,$ymax){Check (@($new[0].points|Where-Object {[math]::Abs($_.X-$x) -le $eps -and [math]::Abs($_.Y-$y) -le $eps}).Count -eq 1) "approved corner $id ($x,$y)"}}
 Check (@($prior.points|Where-Object {$_.Y -lt $edge-220}).Count -gt 0) "ordinary cap still has original outline $id"
}
foreach($id in '11','12'){Check ($actual.xdata -notcontains $id) "no open cap at beam-only column $id"}
foreach($id in '1','2','3','4'){
 $before=@($old|Where-Object xdata -eq $id)[0];$after=@($actual|Where-Object xdata -eq $id)[0]
 Check ([Newtonsoft.Json.JsonConvert]::SerializeObject($before.points) -eq [Newtonsoft.Json.JsonConvert]::SerializeObject($after.points)) "remote cap identical $id"
}
$empty=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
foreach($div in 4,7){
 $a=New-Caps $empty $div
 $b=$geometry::Draw_Mu($empty,$p.Columns,'','KCS_CHI','',$errors,$p.Beams,$div,$null)
 Check ($errors.Count -eq 0 -and [Newtonsoft.Json.JsonConvert]::SerializeObject($a) -eq [Newtonsoft.Json.JsonConvert]::SerializeObject($b)) "floor without openings identical at divisor $div"
}
$bad=New-Caps $markers 0
Check ($errors.Count -gt 0 -and $bad.Count -eq 0) 'invalid divisor produces an error'
$records=[kcs_sanhop_core.molFunc_ScanData]::Capture_Scan_Objects($actual)
[IO.File]::WriteAllText((Join-Path $PSScriptRoot "$Mode\actual-caps.json"),[Newtonsoft.Json.JsonConvert]::SerializeObject($records))

