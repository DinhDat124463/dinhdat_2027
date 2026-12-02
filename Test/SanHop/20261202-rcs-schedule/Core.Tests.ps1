$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
$bin="D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\bin\Debug"
Set-Location $bin
foreach($n in 'kcs_common','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom("$bin\$n.dll")}
$d=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText("$PSScriptRoot\input.sanhop"),[kcs_sanhop_core.cSTR_SanHopBuilding])
$e=[Collections.Generic.List[string]]::new()
$flags=[Reflection.BindingFlags]'Static,Public,NonPublic'
$method=[kcs_sanhop_core.molFunc_PlanExport].GetMethod('Build_Plan_Output_Ex_At_Scale',$flags)
foreach($f in $d.Floors){
 if($f.Plan.BottomRebars.Count -eq 0){continue}
 foreach($preview in $false,$true){
 $r=[kcs_sanhop_core.molFunc_SlabSchedule]::Build_Slab_Schedule($f.Plan,$f.Name,$e,$preview)
 if(!$r){throw "$($f.Name) schedule: $($e -join ' | ')"}
 "$($f.Name) schedule preview=$preview count=$($r.Count)"
 }
 $f.Plan.TitleBlock=$d.TitleBlock
$frameMethod=[kcs_sanhop_core.molFunc_PlanExport].GetMethod("Build_Slab_Schedule_Preview",$flags)
$framed=$frameMethod.Invoke($null,@($f.Plan,$f.Name,$e)); if(!$framed){throw ($e -join " | ")}; "Framed preview count=$($framed.Count)"
 foreach($kind in 'BottomRebar','TopRebar','CapRebar'){
 $k=[Enum]::Parse([kcs_sanhop_core.ENUM_PlanSheet],$kind)
 $r=$method.Invoke($null,@($f.Plan,$k,$e,$f,$true,$false))
 if(!$r){throw "$($f.Name) export: $($e -join ' | ')"}
 $payloads=@($r | Where-Object {$_ -is [kcs_sanhop_core.cSTR_DrawingRcsRebar]})
 if(!$payloads.Count){throw "Missing RCS payload: $kind"}
 foreach($p in $payloads){
 $data=[kcs_sanhop_core.molFunc_RcsExport]::Build_Rcs_XData($p,'AA','BB',[kcs_common.clsSYS_TYPE+cSTR_Point]::new(123,456))
 if($data.Count -ne 9 -or $data[1].Split('$').Count -ne 19){throw 'Wrong RCS schema'}
 }
 "$($f.Name) $kind RCS=$($payloads.Count)"
 }
}
'PASS'


$before=[Newtonsoft.Json.JsonConvert]::SerializeObject($d)
$buildingOutput=[kcs_sanhop_core.molFunc_PlanExport]::Build_Building_Plan_Output($d,$e,$true)
if(!$buildingOutput){throw ($e -join '|')}
if([Newtonsoft.Json.JsonConvert]::SerializeObject($d) -cne $before){throw 'source mutated'}
"PASS building export: $($buildingOutput.Count) objects; source unchanged"
$p=$payloads[0]
$p.RangeStart=$null;$p.RangeEnd=$null
$s=[Newtonsoft.Json.JsonConvert]::DeserializeObject($p.Bar.xdata,[kcs_sanhop_core.cSTR_BottomRebarSettings])
$s.BarInfo.N=3;$p.Bar.xdata=[Newtonsoft.Json.JsonConvert]::SerializeObject($s)
$values=[kcs_sanhop_core.molFunc_RcsExport]::Build_Rcs_XData($p,'AA','',[kcs_common.clsSYS_TYPE+cSTR_Point]::new())
if($values[1].Split('$')[3] -ne '3' -or $values[5] -ne ''){throw 'explicit quantity failed'}
$s.BarInfo.N=0;$p.Bar.xdata=[Newtonsoft.Json.JsonConvert]::SerializeObject($s)
$failed=$false
try{[void][kcs_sanhop_core.molFunc_RcsExport]::Build_Rcs_XData($p,'AA','',[kcs_common.clsSYS_TYPE+cSTR_Point]::new())}catch{$failed=$true}
if(!$failed){throw 'invalid quantity accepted'}
'PASS explicit quantity and rejected missing quantity'
$f=$d.Floors[1]
$f.Plan.TitleBlock=$d.TitleBlock
$raw=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($f.Plan.BottomRebars)
$raw.RemoveAll([Predicate[kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingObject]]{param($x) $x -is [kcs_drawingvisual.clsSYS_TYPE+cSTR_DrawingDIM]}) | Out-Null
foreach($x in $raw){$meta=[Newtonsoft.Json.JsonConvert]::DeserializeObject($x.xdata,[kcs_sanhop_core.cSTR_BottomRebarSettings]);$meta.DrawRange=$false;$meta.BarInfo.N=3;$x.xdata=[Newtonsoft.Json.JsonConvert]::SerializeObject($meta)}
$f.Plan.BottomRebars=[kcs_sanhop_core.molFunc_ScanData]::Capture_Scan_Objects($raw)
$out=$method.Invoke($null,@($f.Plan,[kcs_sanhop_core.ENUM_PlanSheet]::BottomRebar,$e,$f,$true,$false))
if(!$out){throw ($e -join '|')}
$untagged=@($out | Where-Object {$_ -is [kcs_sanhop_core.cSTR_DrawingRcsRebar]})
if($untagged.Count -ne $raw.Count){throw 'untagged count failed'}
foreach($p in $untagged){if($p.TagCircle -or $p.RangeStart){throw 'unexpected tag or range'}}
'PASS actual no-range export'
