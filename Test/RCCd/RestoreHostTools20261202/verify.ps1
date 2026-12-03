param([string]$BinDirectory='D:\kcs-devteam-2027\detailing-softs\rccd\2026\kcs_rccd_app\bin\Debug')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Xaml,System.Data
$refs=@()
foreach($name in @('Newtonsoft.Json.dll','kcs_common.dll','kcs_drawingvisual.dll','kcs_rccd_common.dll','kcs_common_wpf.dll','kcs_rcb_core.dll','kcs_rccd_core.dll','kcs_rccd_app.exe')){
 $path=Join-Path $BinDirectory $name
 [void][Reflection.Assembly]::LoadFrom($path)
 $refs+=$path
}
$framework='C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
foreach($name in @('PresentationFramework.dll','PresentationCore.dll','WindowsBase.dll','System.Xaml.dll','System.Data.dll','System.Core.dll','System.dll','System.Xml.dll')){$refs+=Join-Path $framework $name}
$dll=Join-Path $PSScriptRoot 'HostToolsCheck.dll'
$compilerArgs=@('/nologo','/noconfig','/target:library','/codepage:65001',"/out:$dll")
foreach($ref in $refs){$compilerArgs+="/reference:$ref"}
$compilerArgs+=Join-Path $PSScriptRoot 'HostToolsCheck.cs'
& 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' @compilerArgs
if($LASTEXITCODE -ne 0){throw 'Test compilation failed'}
[void][Reflection.Assembly]::LoadFrom($dll)
try{[HostToolsCheck]::Run($PSScriptRoot)}catch{Write-Output $_.Exception.ToString();exit 1}

