param([string[]]$TestNames=@('VerifyLayersPlotter','VerifyRender','VerifyFastTagged'))
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$bin=Join-Path $root 'bin'
$fx='C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$libs=@('kcs_rccd_app.exe','kcs_rccd_core.dll','kcs_rccd_oda_2026.dll','kcs_rccd_common.dll','kcs_common.dll','kcs_drawingvisual.dll','kcs_rcb_core.dll','kcs_common_oda.dll','Newtonsoft.Json.dll' | ForEach-Object { '/r:'+(Join-Path $bin $_) })
$libs+=@('System','System.Core','System.Data','PresentationCore','PresentationFramework','WindowsBase','System.Xaml','System.Xml','System.Drawing','WindowsFormsIntegration','System.Windows.Forms' | ForEach-Object { '/r:'+(Join-Path $fx ($_+'.dll')) })
foreach($testName in $TestNames){
  $exe=Join-Path $bin ($testName+'.exe')
  & 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe' /nologo /platform:x64 "/out:$exe" @libs (Join-Path $root ($testName+'.cs'))
  if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
  $env:TEMP=$root
  $env:TMP=$root
  & $exe $root
  if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
}

