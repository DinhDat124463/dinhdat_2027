param([string]$CoreDirectory,[string]$Mode='check')
$ErrorActionPreference='Stop'
$bin='D:\kcs-devteam-2026\detailing-softs\rccd\2026\kcs_rccd_app\bin\Debug'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Xaml,System.Data
$refs=@()
foreach($name in @('Newtonsoft.Json.dll','kcs_common.dll','kcs_drawingvisual.dll','kcs_rccd_common.dll','kcs_common_wpf.dll')){
 $path=Join-Path $bin $name
 [void][Reflection.Assembly]::LoadFrom($path)
 $refs+=$path
}
$core=Join-Path $CoreDirectory 'kcs_rccd_core.dll'
[void][Reflection.Assembly]::LoadFrom($core)
$refs+=$core
if($Mode -eq 'ui'){
 $app=Join-Path $bin 'kcs_rccd_app.exe'
 [void][Reflection.Assembly]::LoadFrom($app)
 $refs+=$app
}
$framework='C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
foreach($name in @('PresentationFramework.dll','PresentationCore.dll','WindowsBase.dll','System.Xaml.dll','System.Data.dll','System.Core.dll','System.dll','System.Xml.dll')){$refs+=Join-Path $framework $name}
$dll=Join-Path $PSScriptRoot ($Mode+'.dll')
$compilerArgs=@('/nologo','/noconfig','/target:library','/codepage:65001',"/out:$dll")
foreach($ref in $refs){$compilerArgs+="/reference:$ref"}
if($Mode -eq 'ui'){$compilerArgs+=Join-Path $PSScriptRoot 'UiCheck.cs'}else{$compilerArgs+=Join-Path $PSScriptRoot 'BehaviorCheck.cs'}
& 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' @compilerArgs
if($LASTEXITCODE -ne 0){throw 'Test compilation failed'}
[void][Reflection.Assembly]::LoadFrom($dll)
try{if($Mode -eq 'ui'){[UiCheck]::Run($PSScriptRoot)}else{[BehaviorCheck]::Run($PSScriptRoot,$Mode)}}catch{Write-Output $_.Exception.ToString();exit 1}
