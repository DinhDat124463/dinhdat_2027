param([string]$Config='Debug',[string]$Phase='after')
$ErrorActionPreference='Stop'
$bin='D:/kcs-devteam-2027/detailing-softs/rcb/2026/kcs_rcb_app/bin/'+$Config
$fx='C:/Program Files (x86)/Reference Assemblies/Microsoft/Framework/.NETFramework/v4.8'
$refs=@()
foreach($name in 'kcs_rcb_core','kcs_common','kcs_drawingvisual','kcs_common_wpf','Newtonsoft.Json'){$refs+='/r:'+(Join-Path $bin ($name+'.dll'))}
foreach($name in 'PresentationFramework','PresentationCore','WindowsBase','System.Xaml','System','System.Xml','System.Core'){$refs+='/r:'+(Join-Path $fx ($name+'.dll'))}
$exe=Join-Path $PSScriptRoot ('Check-'+$Config+'.exe')
& 'C:/Program Files/Microsoft Visual Studio/2022/Community/MSBuild/Current/Bin/Roslyn/csc.exe' /nologo /platform:x64 /target:exe ('/out:'+$exe) @refs (Join-Path $PSScriptRoot 'Check.cs')
if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
$proc=Start-Process $exe -ArgumentList $bin,$PSScriptRoot,$Phase -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $PSScriptRoot ($Phase+'-'+$Config+'.log')) -RedirectStandardError (Join-Path $PSScriptRoot ($Phase+'-'+$Config+'-error.log'))
$proc.WaitForExit()
Get-Content (Join-Path $PSScriptRoot ($Phase+'-'+$Config+'.log')) | Select-Object -Last 16
Get-Content (Join-Path $PSScriptRoot ($Phase+'-'+$Config+'-error.log'))
exit $proc.ExitCode