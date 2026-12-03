$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
$root='D:\kcs-devteam-2027\detailing-softs\rcb\2026'
$lib=Join-Path $root 'kcs_rcb_app\bin\Debug'
$folder=$PSScriptRoot
$refs=@('System.Core.dll')
foreach($n in @('PresentationFramework','PresentationCore','WindowsBase','System.Xaml')){$refs+=[Reflection.Assembly]::LoadWithPartialName($n).Location}
foreach($n in @('kcs_common.dll','kcs_drawingvisual.dll','kcs_common_wpf.dll','Newtonsoft.Json.dll')){$refs+=Join-Path $lib $n}
$refs+=Join-Path $root 'kcs_rcb_core\bin\Debug\kcs_rcb_core.dll'
$exe=Join-Path $folder 'Checks.exe'
Add-Type -Path (Join-Path $folder 'Checks.cs') -ReferencedAssemblies $refs -OutputAssembly $exe -OutputType ConsoleApplication
& $exe $lib (Join-Path $folder 'baseline.dll') $folder before
if($LASTEXITCODE -ne 0){throw 'Baseline check failed'}
& $exe $lib (Join-Path $root 'kcs_rcb_core\bin\Debug\kcs_rcb_core.dll') $folder after
if($LASTEXITCODE -ne 0){throw 'Production check failed'}