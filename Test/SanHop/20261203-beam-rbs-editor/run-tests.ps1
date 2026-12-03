$ErrorActionPreference = 'Stop'
$testRun = $PSScriptRoot
$references = @('System.Xaml.dll','WindowsBase.dll','PresentationCore.dll','PresentationFramework.dll','Microsoft.VisualBasic.dll') | ForEach-Object { '/r:C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8\' + $_ }
$references += @('kcs_common.dll','kcs_common_wpf.dll','kcs_drawingvisual.dll','kcs_rcb_core.dll','kcs_sanhop_core.dll','kcs_sanhop_app.exe','Newtonsoft.Json.dll') | ForEach-Object { '/r:' + "$testRun\bin\" + $_ }
& 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe' /nologo /target:exe "/out:$testRun\bin\EditorTest.exe" $references "$testRun\EditorTest.cs"
if ($LASTEXITCODE -eq 0) { & "$testRun\bin\EditorTest.exe" $testRun; exit $LASTEXITCODE } else { exit $LASTEXITCODE }