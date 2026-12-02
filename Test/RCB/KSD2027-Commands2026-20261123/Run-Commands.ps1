$ErrorActionPreference = 'Stop'
$testRoot = $PSScriptRoot
$bin = 'D:\kcs-devteam-2027\detailing-softs\kcs-structural-detailing\KCS Structural Detailing\bin\Debug'
$frameworkPath = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$references = @('KCS Structural Detailing.exe','kcs_drawingvisual.dll','kcs_rcb_oda_2026.dll','kcs_rcb_core.dll','kcs_lisence_v2.dll','kcs_common.dll') | ForEach-Object { '/reference:' + (Join-Path $bin $_) }
$references += @('PresentationFramework.dll','PresentationCore.dll','WindowsBase.dll','System.Xaml.dll') | ForEach-Object { '/reference:' + (Join-Path $frameworkPath $_) }
$sourceFile = Join-Path $testRoot 'CommandSmoke.cs'
$exe = Join-Path $testRoot 'CommandSmoke.exe'
& 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /platform:x64 /target:exe ("/out:" + $exe) @references $sourceFile
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$runDir = Join-Path $testRoot ('run-' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($runDir)
& $exe $bin $runDir | Tee-Object -FilePath (Join-Path $runDir 'results.log')
$code = $LASTEXITCODE
Write-Output $runDir
exit $code