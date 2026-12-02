$ErrorActionPreference='Stop'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
$bin="$PSScriptRoot\ODA\bin"
foreach($n in 'kcs_common','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom("$bin\$n.dll")}
[kcs_common.clsKCS_Config]::File_Load_KCS_Config()
$d=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText('D:\Design\MR KHUONG\SanHop2.sanhop'),[kcs_sanhop_core.cSTR_SanHopBuilding])
$flags=[Reflection.BindingFlags]'Static,Public,NonPublic';$t=[kcs_sanhop_core.molFunc_PlanExport]
$groups=$t.GetMethod('Get_Plan_Floor_Groups',$flags);$name=$t.GetMethod('Get_Plan_Floor_Groups_Ex_Name',$flags)
$before=[Newtonsoft.Json.JsonConvert]::SerializeObject($d)
foreach($kind in 'ColumnPlan','StructuralPlan','BottomRebar','TopRebar','CapRebar','ShearRebar','Boxes') {
$k=[Enum]::Parse([kcs_sanhop_core.ENUM_PlanSheet],$kind)
$sw=[Diagnostics.Stopwatch]::StartNew();$g=$groups.Invoke($null,@($d,$k));$sw.Stop()
"$kind $($sw.ElapsedMilliseconds) ms"
foreach($f in $d.Floors){if($g.ContainsKey($f.Id)){"  $($f.Name) => $($name.Invoke($null,[object[]](,$g[$f.Id])))"}}
}
if($before -cne [Newtonsoft.Json.JsonConvert]::SerializeObject($d)){throw 'source modified'}
'PASS source unchanged'
$signature=$t.GetMethod('Get_Plan_Floor_Groups_Ex_Signature',$flags)
$a=[Newtonsoft.Json.Linq.JObject]::Parse($signature.Invoke($null,@($d.Floors[2].Plan,[kcs_sanhop_core.ENUM_PlanSheet]::StructuralPlan,$d.CommonDrawingScale)))
$b=[Newtonsoft.Json.Linq.JObject]::Parse($signature.Invoke($null,@($d.Floors[3].Plan,[kcs_sanhop_core.ENUM_PlanSheet]::StructuralPlan,$d.CommonDrawingScale)))
foreach($p in $a.Properties()){if(![Newtonsoft.Json.Linq.JToken]::DeepEquals($p.Value,$b[$p.Name])) {"DIFF $($p.Name)";[IO.File]::WriteAllText("$PSScriptRoot\a-$($p.Name).json",$p.Value.ToString());[IO.File]::WriteAllText("$PSScriptRoot\b-$($p.Name).json",$b[$p.Name].ToString())}}