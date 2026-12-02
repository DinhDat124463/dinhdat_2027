$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
$bin="D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\bin\Debug"; Set-Location $bin
foreach($n in 'kcs_common','kcs_drawingvisual','kcs_common_wpf','Newtonsoft.Json','kcs_sanhop_core','kcs_common_oda','kcs_sanhop_oda'){[void][Reflection.Assembly]::LoadFrom("$bin\$n.dll")}
[kcs_common.clsKCS_Config]::File_Load_KCS_Config()
"Style: $([kcs_common.clsSYS_VAR]::SYS_KCS_CONFIG_FILE_STYLE)"
$v=[kcs_common_oda.ctrODA_Object]::new()
try {
 if(!$v.CreateNewDrawing("$PSScriptRoot\rcs-native.dwg")){throw 'create drawing failed'}
 $client=[kcs_sanhop_oda.clsOdaCadClient]::new($v)
 $d=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText("$PSScriptRoot\input.sanhop"),[kcs_sanhop_core.cSTR_SanHopBuilding])
 $f=$d.Floors | Where-Object Name -eq 'Tầng 2'; $f.Plan.TitleBlock=$d.TitleBlock
 $e=[Collections.Generic.List[string]]::new()
 $m=[kcs_sanhop_core.molFunc_PlanExport].GetMethod('Build_Plan_Output_Ex_At_Scale',[Reflection.BindingFlags]'Static,Public,NonPublic')
 $r=$m.Invoke($null,@($f.Plan,[kcs_sanhop_core.ENUM_PlanSheet]::CapRebar,$e,$f.PSObject.BaseObject,$true,$false))
 if(!$r){throw ($e -join '|')}
 $p=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
 foreach($item in $r){if($item -is [kcs_sanhop_core.cSTR_DrawingRcsRebar]){$p.Add($item)}}
 "Payload count=$($p.Count)"
 $client.Insert_At_Point($p,[kcs_common.clsSYS_TYPE+cSTR_Point]::new(123,456),$null)
 $schedule=[kcs_sanhop_core.molFunc_SlabSchedule]::Build_Slab_Schedule($f.Plan,$f.Name,$e,$false)
 $client.Insert_At_Point($schedule,[kcs_common.clsSYS_TYPE+cSTR_Point]::new(-5000,0),$null)
 $v.SaveDrawing($false)
 $count=0
 foreach($entity in $v.ReadModelSpaceEntities()){
 $data=$v.ReadEntityXData($entity.Handle,'RCS_REBAR')
 if($data){$count++; "BAR $($entity.Handle) $data"}
 }
 "Bars with RCS XData=$count"
 if($count -ne $p.Count){throw 'Missing native XData'}
 'PASS'
} finally {$v.Dispose()}
