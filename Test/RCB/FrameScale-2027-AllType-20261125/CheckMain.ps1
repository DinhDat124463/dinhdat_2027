$ErrorActionPreference='Stop'
$folder=$PSScriptRoot
$bin=Join-Path (Get-Location) 'kcs_rcb_app\bin\Debug'
$fx='C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$refs=@('/r:'+(Join-Path $bin 'kcs_rcb_app.exe'))
foreach($n in 'kcs_rcb_core','kcs_common','kcs_drawingvisual','kcs_common_wpf','kcs_common_wpf_v2','Newtonsoft.Json'){$refs+='/r:'+(Join-Path $bin ($n+'.dll'))}
foreach($n in 'PresentationFramework','PresentationCore','WindowsBase','System.Xaml','System','System.Xml','System.Core','System.Xml.Linq'){$refs+='/r:'+(Join-Path $fx ($n+'.dll'))}
$program=Join-Path $folder 'CheckMain.exe'
& 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe' /nologo /platform:x64 /target:exe ('/out:'+$program) @refs (Join-Path $folder 'CheckMain.cs')
if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
& $program $bin (Join-Path (Get-Location) 'kcs_rcb_app\DuLieuKiemTra\AllType.rcb26')
exit $LASTEXITCODE