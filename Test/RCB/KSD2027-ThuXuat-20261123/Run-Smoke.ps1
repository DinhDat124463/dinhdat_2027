$ErrorActionPreference = 'Stop'
$testRoot = 'D:\dinhdat_2027\Test\RCB\KSD2027-ThuXuat-20261123'
$appBin = 'D:\kcs-devteam-2027\detailing-softs\rcb\2026\RCB_2026\bin\Debug'
$ksdBin = 'D:\kcs-devteam-2027\detailing-softs\kcs-structural-detailing\KCS Structural Detailing\bin\Debug'
$framework = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$testFile = Join-Path $testRoot 'RcbKsdSmoke.cs'
$testExe = Join-Path $testRoot 'RcbKsdSmoke.exe'
$referenceDlls = @((Join-Path $ksdBin 'KCS Structural Detailing.exe'),(Join-Path $appBin 'RCB_2026.exe'))
foreach ($name in @('kcs_rcb_oda_2026.dll','kcs_rcb_core.dll','kcs_drawingvisual.dll','kcs_common.dll','kcs_lisence_v2.dll','kcs_common_api.dll','Newtonsoft.Json.dll')) { $referenceDlls += Join-Path $ksdBin $name }
foreach ($name in @('PresentationCore.dll','PresentationFramework.dll','WindowsBase.dll','System.Xaml.dll')) { $referenceDlls += Join-Path $framework $name }
$referenceArgs = @($referenceDlls | ForEach-Object { '/reference:' + $_ })
& 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /platform:x64 /target:exe "/out:$testExe" @referenceArgs $testFile
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$runDir = Join-Path $testRoot ('run-' + [Guid]::NewGuid().ToString('N'))
[void][IO.Directory]::CreateDirectory($runDir)
& $testExe $runDir $ksdBin $appBin | Tee-Object -FilePath (Join-Path $runDir 'smoke.log')
$testExitCode = $LASTEXITCODE
Write-Output $runDir
exit $testExitCode
