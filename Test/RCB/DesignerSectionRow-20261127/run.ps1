$ErrorActionPreference='Stop'
$taskRoot=$PSScriptRoot
$bin='D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\bin\Debug'
$fx='C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$refs=@('/r:'+(Join-Path $bin 'kcs_rcb_app.exe'))
foreach($name in 'kcs_rcb_core','kcs_common','kcs_drawingvisual','kcs_common_wpf','Newtonsoft.Json'){$refs+='/r:'+(Join-Path $bin ($name+'.dll'))}
foreach($name in 'PresentationFramework','PresentationCore','WindowsBase','System.Xaml','System','System.Xml','System.Core','System.Xml.Linq'){$refs+='/r:'+(Join-Path $fx ($name+'.dll'))}
$program=Join-Path $taskRoot 'CheckBeamUi.exe'
& 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe' /nologo /platform:x64 /target:exe ('/out:'+$program) @refs (Join-Path $taskRoot 'CheckBeamUi.cs')
if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
$process=Start-Process -FilePath $program -ArgumentList @($taskRoot,$bin,'Debug') -WindowStyle Hidden -RedirectStandardOutput (Join-Path $taskRoot 'runner.log') -RedirectStandardError (Join-Path $taskRoot 'runner.err') -PassThru
$null=$process.Handle
$process.WaitForExit()
Get-Content -LiteralPath (Join-Path $taskRoot 'runner.log')
Get-Content -LiteralPath (Join-Path $taskRoot 'runner.err')
exit $process.ExitCode