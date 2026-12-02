$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Data,System.Drawing,System.Windows.Forms
$bin=Join-Path $PSScriptRoot 'bin'
foreach($name in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_rccd_common.dll','kcs_drawingvisual.dll','kcs_common_wpf.dll','kcs_common_wpf_v2.dll','kcs_rcb_core.dll','kcs_rccd_core.dll'){
 [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))
}
function Assert($value,$message){if(-not $value){throw $message}}
$source='D:\dinhdat_2027\Test\RCCd\EndAnchor2027\old-format.rccd26'
$document=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText($source))
$factors=[Newtonsoft.Json.Linq.JArray]::new()
foreach($value in 1,1.1,2,0,-1){$factors.Add([Newtonsoft.Json.Linq.JValue]::new([decimal]$value))}
$document['sheet_factors']=$factors
$path=Join-Path $PSScriptRoot 'legacy-factors.rccd26'
[IO.File]::WriteAllText($path,$document.ToString())
$store=[kcs_rccd_core.clsRccdProjectFile]::new()
$project=$null
Assert ($store.Load_Project($path,[ref]$project)) ($store.msg_error -join '; ')
$fixture=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText('D:\dinhdat_2027\Test\RCCd\TitleSheets2027\fixtures\Hai-to-co-ten-va-so.rcb26'))
$title=[Newtonsoft.Json.JsonConvert]::DeserializeObject($fixture['TitleBlock'].ToString(),[kcs_rcb_core.cSTR_RCB_TitleBlockData])
$title.FrameScale=25
$project.title_block=$title
$method=[kcs_rccd_core.cRccdTitleSheet].GetMethod('Create_Sheet',[Reflection.BindingFlags]'Static,NonPublic')
$first=$method.Invoke($null,@($project,0))
foreach($index in 1..5){
 $sheet=$method.Invoke($null,@($project,$index))
 Assert ($sheet.Width -eq $first.Width -and $sheet.Height -eq $first.Height -and $sheet.Region -eq $first.Region) "Sheet $index has different scale or drawing region"
 Assert ($sheet.Frame.scale -eq $first.Frame.scale) "Frame scale differs on sheet $index"
}
Assert ($first.Width -eq $title.Config.outer_frame.Get_Dx()*$title.FrameScale*$title.Config.scale_for_plan) 'Expected factor 1'
$saved=Join-Path $PSScriptRoot 'saved.rccd26'
Assert ($store.Save_Project($saved,$project)) ($store.msg_error -join '; ')
$after=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText($saved))
Assert ($null -eq $after['sheet_factors']) 'Removed factor still saved'
$reopened=$null
Assert ($store.Load_Project($saved,[ref]$reopened)) ($store.msg_error -join '; ')
$appAssembly=[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_rccd_app.exe'))
$app=[Windows.Application]::new()
[Windows.Application]::ResourceAssembly=$appAssembly
$app.ShutdownMode=[Windows.ShutdownMode]::OnExplicitShutdown
try{
 $editor=[kcs_rccd_app.ucRccdTitleBlockEditor]::new()
 Assert ($null -eq $editor.FindName('txtSheetFactors')) 'Factor editor still present'
 Assert ($null -ne $editor.FindName('txtFrameScale')) 'Frame scale editor removed accidentally'
}finally{$app.Shutdown()}
'PASS: Legacy factors ignored; all 6 sheets use factor 1; save/reopen and editor verified.'