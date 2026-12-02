$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Data,System.Drawing,System.Windows.Forms
$bin='D:\kcs-devteam-2027\detailing-softs\rccd\2026\kcs_rccd_app\bin\Release'
$env:ODA_RUNTIME_DIR=Join-Path $bin 'ODA'
$env:TEMP=$PSScriptRoot; $env:TMP=$PSScriptRoot
foreach($name in 'kcs_common.dll','kcs_drawingvisual.dll','kcs_common_wpf.dll','kcs_common_wpf_v2.dll','kcs_common_oda.dll'){
 [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))
}
$hostAssembly=[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_rccd_app.exe'))
[Windows.Application]::ResourceAssembly=$hostAssembly
$app=[Windows.Application]::new()
$app.ShutdownMode=[Windows.ShutdownMode]::OnExplicitShutdown
$viewer=$null
try{
 $viewer=[kcs_common_oda.ctrODA_Object]::new()
 if(-not $viewer.OpenFile('D:\ZaloDownload\XREF_KHUNGTEN.dwg')){throw $viewer.LastError}
 $texts=@($viewer.ExtractDrawingEntities() | Where-Object {$_.Kind.ToString() -eq 'Text'})
 $texts | Select-Object Handle,TextStyleName,Text,Name,Height,WidthFactor,Rotation,HorizontalAlignment,VerticalAlignment,Points | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $PSScriptRoot 'raw-texts.json') -Encoding UTF8
 $texts | Select-Object TextStyleName,Text,WidthFactor | Format-Table -AutoSize
 if(-not $viewer.ExportDrawing((Join-Path $PSScriptRoot 'source-copy.dxf'),$false)){throw $viewer.LastError}
}finally{
 if($viewer){$viewer.Dispose()}
 [kcs_common_oda.ctrODA_Object]::ShutdownOda()
 $app.Shutdown()
}
