param([string]$phase='build',[string]$run='run-01')
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$app = 'D:\kcs-devteam-2027\detailing-softs\rcb\2026\RCB_2026\bin\Debug'
$ksd = 'D:\kcs-devteam-2027\detailing-softs\kcs-structural-detailing\KCS Structural Detailing\bin\Debug'
$art = Join-Path $root $run
[void][IO.Directory]::CreateDirectory($art)
$env:TEMP=$art
$env:TMP=$art
$env:PATH=$app+';'+$ksd+';'+$env:PATH
$harness=Join-Path $root 'Verify.exe'
if($phase -eq 'build'){
    $fx='C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
    $libs=@((Join-Path $ksd 'KCS Structural Detailing.exe'),(Join-Path $app 'RCB_2026.exe'))
    foreach($name in 'kcs_rcb_oda_2026','kcs_rcb_core','kcs_common_oda','kcs_common','kcs_common_api','kcs_drawingvisual','kcs_common_wpf','kcs_lisence_v2','Newtonsoft.Json'){
        $libs += Join-Path $app ($name+'.dll')
    }
    foreach($name in 'PresentationCore','PresentationFramework','WindowsBase','System.Xaml','System.Windows.Forms','WindowsFormsIntegration','System.Xml','System.Xml.Linq','System.Core','System.Drawing','System'){
        $libs += Join-Path $fx ($name+'.dll')
    }
    $params=@($libs|ForEach-Object {'/r:'+$_})
    & 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe' /nologo /platform:x64 /target:exe "/out:$harness" @params (Join-Path $root 'Verify.cs') (Join-Path $root 'VerifyXref.cs')
} else {
    & $harness $phase $art $app $ksd 'D:\ZaloDownload\XREF_KHUNGTEN.dwg' 2>&1 | Tee-Object -FilePath (Join-Path $art ($phase+'.log'))
}
exit $LASTEXITCODE