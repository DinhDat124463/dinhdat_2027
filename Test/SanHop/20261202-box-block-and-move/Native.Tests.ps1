param([string]$Bin)
$ErrorActionPreference='Stop'
if(-not $Bin){$Bin=Join-Path $PSScriptRoot 'ODA\bin'}
Set-Location $Bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($n in 'kcs_common','kcs_drawingvisual','kcs_common_wpf','Newtonsoft.Json','kcs_sanhop_core','kcs_common_oda','kcs_sanhop_oda'){[void][Reflection.Assembly]::LoadFrom((Join-Path $Bin "$n.dll"))}
[kcs_common.clsKCS_Config]::File_Load_KCS_Config()
$records=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'ODA-box-blocks.json')),[Collections.Generic.List[kcs_sanhop_core.cSTR_ScanObjectData]])
$payload=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($records)
$payload[1].insertPoint.X+=30000
$path=Join-Path $PSScriptRoot 'boxes-native.dwg'
$checks=[Collections.Generic.List[string]]::new()
function Check($ok,$label){if(-not $ok){throw "FAIL $label"};$checks.Add($label)}
function CheckDrawing($view,$label){
 $entities=@($view.ReadModelSpaceEntities())
 Check ($entities.Count -eq 2) "$label exactly two top-level entities for two plans"
 foreach($e in $entities){$name='';Check ($view.TryGetBlockReferenceNameByHandle($e.Handle,[ref]$name) -and $name -like '*_HOP*') "$label top-level entity is parent box block"}
 $blocks=@($view.GetEditableBlockList())
 foreach($parent in $payload){Check (@($blocks|Where-Object {$_ -like ($parent.block_name+'*')}).Count -ge 1) "$label parent definition present"}
 Check (@($blocks|Where-Object {$_ -like 'SANHOP_HOP_R30_THUONG*'}).Count -ge 1) "$label normal child definition present"
 Check (@($blocks|Where-Object {$_ -like 'SANHOP_HOP_R30_HA_COT*'}).Count -ge 1) "$label lowered child definition present"
}
$v=[kcs_common_oda.ctrODA_Object]::new()
try{
 Check ($v.CreateNewDrawing($path)) 'create test drawing'
 $client=[kcs_sanhop_oda.clsOdaCadClient]::new($v)
 $client.Insert_At_Point($payload,[kcs_common.clsSYS_TYPE+cSTR_Point]::new(123,456),$null)
 CheckDrawing $v 'insert'
 Check ($v.SaveDrawing($false)) 'save DWG'
}finally{$v.Dispose()}
$v=[kcs_common_oda.ctrODA_Object]::new()
try{Check ($v.OpenFile($path)) 'reopen DWG';CheckDrawing $v 'reopened'}finally{$v.Dispose()}
[IO.File]::WriteAllText((Join-Path $PSScriptRoot 'native-checks.json'),($checks|ConvertTo-Json))
"PASS $($checks.Count) native ODA checks"