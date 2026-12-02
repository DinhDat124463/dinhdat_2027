param([string]$Config='before')
$ErrorActionPreference='Stop'
$testRoot=$PSScriptRoot
$runtime=Join-Path $testRoot $Config
if($Config -eq 'before' -and -not (Test-Path -LiteralPath (Join-Path $runtime 'kcs_rcb_core.dll'))) {
 [void](New-Item -ItemType Directory -Path $runtime -Force)
 Get-ChildItem -LiteralPath 'D:/kcs-devteam-2027/detailing-softs/rcb/2026/kcs_rcb_app/bin/Debug' -Filter '*.dll' | Copy-Item -Destination $runtime -Force
}
$refs=@('System.dll','System.Core.dll')
foreach($lib in @('Newtonsoft.Json.dll','kcs_common.dll','kcs_common_wpf.dll','kcs_drawingvisual.dll','kcs_rcb_core.dll')) {$refs+=Join-Path $runtime $lib}
foreach($name in @('PresentationFramework','PresentationCore','WindowsBase','System.Xaml')) {$refs+=[Reflection.Assembly]::LoadWithPartialName($name).Location}
$runner=Join-Path $runtime ('DetachedOverlap.'+[Guid]::NewGuid().ToString('N')+'.exe')
Add-Type -Path (Join-Path $testRoot 'DetachedOverlapChecks.cs') -ReferencedAssemblies $refs -OutputAssembly $runner -OutputType ConsoleApplication
$stdout=Join-Path $testRoot ($Config+'.stdout.log')
$stderr=Join-Path $testRoot ($Config+'.stderr.log')
$process=Start-Process -FilePath $runner -ArgumentList ('"'+$testRoot+'" '+$Config) -WindowStyle Hidden -PassThru -RedirectStandardOutput $stdout -RedirectStandardError $stderr
$processHandle = $process.Handle
$process.WaitForExit()
$process.Refresh()
Get-Content -LiteralPath $stdout
if($process.ExitCode -ne 0) {throw (Get-Content -LiteralPath $stderr -Raw)}



