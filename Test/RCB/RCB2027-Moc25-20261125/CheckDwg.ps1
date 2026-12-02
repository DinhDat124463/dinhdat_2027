$ErrorActionPreference='Stop'
$folder=$PSScriptRoot
$bin=Join-Path (Get-Location) 'kcs_rcb_app\bin\Debug'
$oda='D:\kcs-devteam-2027\common\kcs_common_oda\bin\Debug'
$env:ODA_RUNTIME_DIR=Join-Path $oda 'ODA'
$env:Path=$env:ODA_RUNTIME_DIR+';'+$oda+';'+$bin+';'+$env:Path
$fx='C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$refs=@('/r:'+(Join-Path $oda 'kcs_common_oda.dll');'/r:'+(Join-Path $bin 'Newtonsoft.Json.dll'))
foreach($name in 'PresentationFramework','PresentationCore','WindowsBase','System.Xaml','System.Xml','System.Linq.Expressions','System.Core','System.Windows.Forms','WindowsFormsIntegration','System','System.Drawing','System.Xml.Linq'){
  $file=Join-Path $fx ($name+'.dll')
  if(Test-Path -LiteralPath $file){$refs+='/r:'+$file}
}
$program=Join-Path $folder 'CheckDwg.exe'
& 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe' /nologo /platform:x64 /target:exe ('/out:'+$program) @refs (Join-Path $folder 'CheckDwg.cs')
if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
& $program $folder $bin $oda
exit $LASTEXITCODE
