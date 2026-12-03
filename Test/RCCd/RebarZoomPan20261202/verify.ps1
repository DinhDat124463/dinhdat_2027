param([string]$BinDirectory=(Join-Path $PSScriptRoot 'bin'))
$ErrorActionPreference='Stop'
$fx='C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$libs=@('kcs_rccd_core.dll','kcs_rccd_common.dll','kcs_common.dll','kcs_drawingvisual.dll','kcs_rcb_core.dll','Newtonsoft.Json.dll' | ForEach-Object { '/r:'+(Join-Path $BinDirectory $_) })
$libs+=@('System','System.Core','System.Data','PresentationCore','PresentationFramework','WindowsBase','System.Xaml','System.Xml' | ForEach-Object { '/r:'+(Join-Path $fx ($_+'.dll')) })
$exe=Join-Path $PSScriptRoot 'bin\ZoomPanCheck.exe'
& 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe' /nologo /platform:x64 "/out:$exe" @libs (Join-Path $PSScriptRoot 'ZoomPanCheck.cs')
if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
$env:TEMP=$PSScriptRoot
$env:TMP=$PSScriptRoot
& $exe $PSScriptRoot 2>&1 | Tee-Object -FilePath (Join-Path $PSScriptRoot 'results.txt')
exit $LASTEXITCODE
