param([string]$Bin)
$ErrorActionPreference='Stop';Set-Location $Bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $Bin "$name.dll"))}
$e=[Collections.Generic.List[string]]::new();$s=[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new()
$p=[kcs_sanhop_core.molFunc_Project]::Load_Project("$PSScriptRoot\ODA-roundtrip.sanhop",[ref]$s,$e,$false)
$raw=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText("$PSScriptRoot\ODA-roundtrip.sanhop"),[kcs_sanhop_core.cSTR_SanHopProject])
'Current after load: '+[kcs_sanhop_core.molFunc_ShearRebar]::Check_Shear_Rebar_Current($p,$e)
foreach($field in 'Columns','Beams','Slabs','StructuralOpenings','OpenCaps','Boxes','BoxLayoutKey','BoxSettings','ColumnCaps','BoxOrigin','LoweredRegions'){
 if([Newtonsoft.Json.JsonConvert]::SerializeObject($raw.$field) -cne [Newtonsoft.Json.JsonConvert]::SerializeObject($p.$field)){"Changed on load: $field"}
}'Saved='+$p.ShearRebarLayoutKey
'Raw='+[kcs_sanhop_core.molFunc_ShearRebar]::Get_Shear_Rebar_Layout_Key($raw)
'Loaded='+[kcs_sanhop_core.molFunc_ShearRebar]::Get_Shear_Rebar_Layout_Key($p)
