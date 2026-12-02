param([string]$BinDirectory,[string]$OutputDirectory)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Xaml,System.Data
$refs=@()
foreach($name in @('Newtonsoft.Json.dll','kcs_common.dll','kcs_rccd_core.dll','kcs_common_wpf.dll','kcs_drawingvisual.dll','kcs_rccd_common.dll','kcs_rccd_app.exe')) { $path=Join-Path $BinDirectory $name; [void][Reflection.Assembly]::LoadFrom($path); $refs+=$path }
$framework='C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
foreach($name in @('PresentationFramework.dll','PresentationCore.dll','WindowsBase.dll','System.Xaml.dll','System.Data.dll','System.Core.dll','System.dll','System.Xml.dll')) { $refs+=Join-Path $framework $name }
$dll=Join-Path $PSScriptRoot 'LapIntervalCheck.dll'
$args=@('/nologo','/noconfig','/target:library','/codepage:65001',"/out:$dll")
foreach($ref in $refs){$args+="/reference:$ref"}
$args+=Join-Path $PSScriptRoot 'LapIntervalCheck.cs'
& 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' @args
if($LASTEXITCODE -ne 0){throw 'Test compilation failed'}
[void][Reflection.Assembly]::LoadFrom($dll)
try{[LapIntervalCheck]::Run($OutputDirectory)}catch{Write-Output $_.Exception.ToString();exit 1}


