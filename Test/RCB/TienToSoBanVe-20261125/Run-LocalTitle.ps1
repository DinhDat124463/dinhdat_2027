$ErrorActionPreference='Stop'
$folder=$PSScriptRoot
$rcb='D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\bin\Release'
$ksd='D:\kcs-devteam-2027\detailing-softs\kcs-structural-detailing\KCS Structural Detailing\bin\Release'
$framework='C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$references=@((Join-Path $rcb 'kcs_rcb_app.exe'),(Join-Path $ksd 'KCS Structural Detailing.exe'))
foreach($dll in 'kcs_rcb_oda_2026','kcs_rcb_core','kcs_common_oda','kcs_common','kcs_common_api','kcs_drawingvisual','kcs_common_wpf','kcs_lisence_v2','Newtonsoft.Json') {$references+=Join-Path $rcb ($dll+'.dll')}
foreach($dll in 'PresentationFramework','PresentationCore','WindowsBase','System.Xaml','System.Windows.Forms','WindowsFormsIntegration','System.Xml','System.Xml.Linq','System.Core','System.Drawing','System') {$references+=Join-Path $framework ($dll+'.dll')}
$env:Path=$ksd+';'+$rcb+';'+$env:Path
$argsRef=@($references | ForEach-Object {'/r:'+$_})
$program=Join-Path $folder 'CheckLocalTitle.exe'
& 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe' /nologo /platform:x64 /target:exe ('/out:'+$program) @argsRef (Join-Path $folder 'CheckLocalTitle.cs')
if ($LASTEXITCODE -ne 0) {exit $LASTEXITCODE}
& $program $folder $rcb $ksd | Tee-Object -FilePath (Join-Path $folder 'localhost.log')
exit $LASTEXITCODE