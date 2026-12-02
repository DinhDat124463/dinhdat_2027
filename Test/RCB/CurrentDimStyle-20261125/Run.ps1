$ErrorActionPreference='Stop'
$folder=$PSScriptRoot
$ksd='D:/kcs-devteam-2027/detailing-softs/kcs-structural-detailing/KCS Structural Detailing/bin/Debug'
$framework='C:/Program Files (x86)/Reference Assemblies/Microsoft/Framework/.NETFramework/v4.8'
$refs=@((Join-Path $ksd 'KCS Structural Detailing.exe'))
foreach($name in @('kcs_rcb_oda_2026','kcs_rcb_core','kcs_drawingvisual','kcs_common','kcs_common_oda','Newtonsoft.Json')) {
 $refs+=Join-Path $ksd ($name+'.dll')
}
foreach($name in @('System','System.Core','System.Xaml','PresentationCore','PresentationFramework','WindowsBase','System.Windows.Forms','WindowsFormsIntegration')) {
 $refs+=Join-Path $framework ($name+'.dll')
}
$arguments=@($refs | ForEach-Object { '/r:'+$_ })
$runner=Join-Path $folder 'CurrentDimStyle.Tests.exe'
& 'C:/Program Files/Microsoft Visual Studio/2022/Community/MSBuild/Current/Bin/Roslyn/csc.exe' /nologo /platform:x64 /target:exe "/out:$runner" @arguments (Join-Path $folder 'CurrentDimStyle.Tests.cs')
if($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$runFolder=Join-Path $folder ('Run-'+[Guid]::NewGuid().ToString('N'))
[void](New-Item -ItemType Directory -Path $runFolder)
$env:PATH=$ksd+';'+$env:PATH
$process=Start-Process -FilePath $runner -ArgumentList ('"'+$runFolder+'" "'+$ksd+'"') -WorkingDirectory $ksd -WindowStyle Hidden -PassThru -RedirectStandardOutput (Join-Path $runFolder 'stdout.log') -RedirectStandardError (Join-Path $runFolder 'stderr.log')
$processHandle=$process.Handle
$process.WaitForExit()
$process.Refresh()
Get-Content -LiteralPath (Join-Path $runFolder 'stdout.log')
if($process.ExitCode -ne 0) { throw (Get-Content -LiteralPath (Join-Path $runFolder 'stderr.log') -Raw) }
Write-Output $runFolder
