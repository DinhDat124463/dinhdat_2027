param([Parameter(Mandatory)][string]$Name, [string]$Bin = 'D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\bin\Debug')
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$fx = 'C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$refs = @('/r:' + (Join-Path $Bin 'kcs_rcb_app.exe'))
foreach ($n in 'kcs_rcb_core','kcs_common','kcs_drawingvisual','kcs_common_wpf','Newtonsoft.Json') { $refs += '/r:' + (Join-Path $Bin ($n + '.dll')) }
foreach ($n in 'PresentationFramework','PresentationCore','WindowsBase','System.Xaml','System','System.Core') { $refs += '/r:' + (Join-Path $fx ($n + '.dll')) }
$exe = Join-Path $root 'KiemTraJointM.exe'
& 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe' /nologo /platform:x64 /target:exe ('/out:' + $exe) @refs (Join-Path $root 'KiemTraJointM.cs')
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
$data = 'D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\DuLieuKiemTra'
$sample = 'D:\dinhdat_2027\Test\RCB\MauCongTrinh-20261202\Cong-trinh-mau-10-dam-da-luu.rcb26'
$files = @($sample) + @('10-dam-chieu-dai-khac-nhau','Dam-2-den-6-nhip','Dam-2-nhip-320-to-hop','DuAnDam','AllType','123','Dam-1-nhip-Lop-I-M' | % { Join-Path $data ($_ + '.rcb26') })
& $exe $Bin $sample (Join-Path $root ($Name + '-hoiquy.log')) @files *> (Join-Path $root ($Name + '-console.log'))
"exit=$LASTEXITCODE"
