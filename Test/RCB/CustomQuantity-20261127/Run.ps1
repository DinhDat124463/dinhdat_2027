$ErrorActionPreference='Stop'
$build=Join-Path $PSScriptRoot 'build'
$framework='C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$refs=@('kcs_rcb_core','kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json') | ForEach-Object { '/r:'+(Join-Path $build ($_+'.dll')) }
$refs+=@('PresentationFramework','PresentationCore','WindowsBase','System.Xaml','System.Core','System','System.Xml') | ForEach-Object { '/r:'+(Join-Path $framework ($_+'.dll')) }
$exe=Join-Path $PSScriptRoot 'CustomQuantityTests.exe'
& 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe' /nologo /target:exe /platform:x64 ('/out:'+$exe) @refs (Join-Path $PSScriptRoot 'CustomQuantityTests.cs')
if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
& $exe $build 2>&1 | Tee-Object -FilePath (Join-Path $PSScriptRoot 'results.log')
exit $LASTEXITCODE