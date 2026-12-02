$ErrorActionPreference='Stop'
$dir=$PSScriptRoot
$rcb='D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\bin\Debug'
$framework='C:\Program Files (x86)\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8'
$ref=@(Join-Path $rcb 'kcs_rcb_app.exe')
foreach($dll in 'kcs_rcb_core','kcs_common','kcs_drawingvisual','Newtonsoft.Json') { $ref+=Join-Path $rcb ($dll+'.dll') }
foreach($dll in 'PresentationFramework','PresentationCore','WindowsBase','System.Xaml','System.Core','System','System.Xml') { $ref+=Join-Path $framework ($dll+'.dll') }
$arguments=@($ref | ForEach-Object { '/r:'+$_ })
$exe=Join-Path $dir 'ScaleInputs.exe'
& 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe' /nologo /target:exe /platform:x64 ('/out:'+$exe) @arguments (Join-Path $dir 'ScaleInputs.cs')
if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
$env:Path=$rcb+';'+$env:Path
& $exe $dir $rcb 'D:\dinhdat_2027\Test\RCB\KSD2027-KhungTen-20261125\Tu-dien-ten-so-034516\Hai-to-tu-dien.rcb26' 2>&1 | Tee-Object -FilePath (Join-Path $dir 'ket-qua.log')
exit $LASTEXITCODE