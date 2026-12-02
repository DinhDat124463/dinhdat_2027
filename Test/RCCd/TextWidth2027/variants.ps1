$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase,System.Data,System.Drawing,System.Windows.Forms
$bin=Join-Path $PSScriptRoot 'bin'
$env:ODA_RUNTIME_DIR='D:\kcs-devteam-2027\detailing-softs\rccd\2026\kcs_rccd_app\bin\Release\ODA'
$env:TEMP=$PSScriptRoot; $env:TMP=$PSScriptRoot
foreach($name in 'Newtonsoft.Json.dll','kcs_common.dll','kcs_rccd_common.dll','kcs_drawingvisual.dll','kcs_common_wpf.dll','kcs_common_wpf_v2.dll','kcs_rcb_core.dll','kcs_common_oda.dll','kcs_rccd_core.dll','kcs_rccd_oda_2026.dll'){
 [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))
}
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $bin 'kcs_rccd_app.exe'))
[Windows.Application]::ResourceAssembly=$assembly
$app=[Windows.Application]::new()
$app.ShutdownMode=[Windows.ShutdownMode]::OnExplicitShutdown
[Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new())
function Assert($value,$message){if(-not $value){throw $message}}
$reader=$null
try {
 $lines=[IO.File]::ReadAllLines((Join-Path $PSScriptRoot 'source-copy.dxf'))
 foreach($styleFactor in @(0.5,1.4)){
  $modified=[string[]]$lines.Clone()
  $recordType='';$styleName='';$changedStyles=0;$changedInserts=0
  for($i=0;$i -lt $modified.Length-1;$i+=2){
   $code=$modified[$i].Trim();$value=$modified[$i+1].Trim()
   if($code -eq '0'){$recordType=$value;$styleName=''}
   if($recordType -eq 'STYLE' -and $code -eq '2'){$styleName=$value}
   if($recordType -eq 'STYLE' -and $styleName -eq 'ARIAL' -and $code -eq '41'){
    $modified[$i+1]=$styleFactor.ToString([Globalization.CultureInfo]::InvariantCulture);$changedStyles++
   }
   if($recordType -eq 'INSERT' -and $code -eq '41'){
    $modified[$i+1]=([double]::Parse($value,[Globalization.CultureInfo]::InvariantCulture)*2).ToString('R',[Globalization.CultureInfo]::InvariantCulture);$changedInserts++
   }
  }
  Assert ($changedStyles -eq 1 -and $changedInserts -gt 0) 'Fixture failed to change style/block'
  $dxf=Join-Path $PSScriptRoot "variant-$styleFactor.dxf"
  $dwg=Join-Path $PSScriptRoot "variant-$styleFactor.dwg"
  [IO.File]::WriteAllLines($dxf,$modified,[Text.UTF8Encoding]::new($false))
  $reader=[kcs_common_oda.ctrODA_Object]::new()
  Assert ($reader.OpenFile($dxf)) 'Cannot open fixture DXF'
  Assert ($reader.ExportDrawing($dwg,$false)) 'Cannot export fixture DWG'
  $native=@($reader.ExtractDrawingEntities() | Where-Object {$_.Kind.ToString() -eq 'Text'})
  $reader.Dispose();$reader=$null
  $adapter=[kcs_rccd_oda_2026.clsRccdTitleDwg]::new()
  $errors=[Collections.Generic.List[string]]::new()
  $task=$adapter.Read_Dwg($dwg,$errors)
  while(-not $task.IsCompleted){$app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)}
  $drawing=$task.GetAwaiter().GetResult()
  Assert ($null -ne $drawing -and $errors.Count -eq 0) ($errors -join '; ')
  $texts=@($drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingText'})
  foreach($old in $native){
   $text=@($texts | Where-Object {$_.handle -eq $old.Handle})[0]
   $expected=$old.WidthFactor
   if($old.Handle -in @('31A','31B','3C8')){$expected*=$styleFactor}
   Assert ([Math]::Abs($text.width_factor-$expected) -lt 0.0000001) "Fixture width wrong: $styleFactor/$($old.Handle)"
  }
  "PASS: style $styleFactor with non-uniform nested block scale, all $($texts.Count) text factors."
 }
}finally{
 if($reader){$reader.Dispose()}
 [kcs_common_oda.ctrODA_Object]::ShutdownOda()
 $app.Shutdown()
}