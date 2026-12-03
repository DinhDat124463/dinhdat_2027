$ErrorActionPreference='Stop'
$BinDirectory='D:\kcs-devteam-2027\detailing-softs\rccd\2026\kcs_rccd_app\bin\Debug'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Xaml,System.Data
$refs=@()
foreach($name in @('Newtonsoft.Json.dll','kcs_common.dll','kcs_drawingvisual.dll','kcs_rccd_common.dll','kcs_common_wpf.dll','kcs_rcb_core.dll','kcs_rccd_core.dll')){
 $path=Join-Path $BinDirectory $name
 [void][Reflection.Assembly]::LoadFrom($path)
 $refs+=$path
}
$fx='C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
foreach($name in @('PresentationFramework','PresentationCore','WindowsBase','System.Xaml','System.Data','System.Core','System','System.Xml')){$refs+=Join-Path $fx ($name+'.dll')}
$dll=Join-Path $PSScriptRoot 'ZoomExtentCheck.dll'
$compilerArgs=@('/nologo','/target:library','/codepage:65001',"/out:$dll")
foreach($ref in $refs){$compilerArgs+="/reference:$ref"}
$compilerArgs+=Join-Path $PSScriptRoot 'ZoomPanCheck.cs'
& 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe' @compilerArgs
if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
$assembly=[Reflection.Assembly]::LoadFrom($dll)
$method=$assembly.GetType('ZoomPanCheck').GetMethod('Main',[Reflection.BindingFlags]'Static,NonPublic')
$arguments=[object[]]::new(1)
$arguments[0]=[string[]]@($PSScriptRoot)
$result=$method.Invoke($null,$arguments)
exit [int]$result