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
$source='D:\ZaloDownload\XREF_KHUNGTEN.dwg'
$before=(Get-FileHash $source).Hash
$reader=$null
try{
 $adapter=[kcs_rccd_oda_2026.clsRccdTitleDwg]::new()
 $errors=[Collections.Generic.List[string]]::new()
 $task=$adapter.Read_Dwg($source,$errors)
 $watch=[Diagnostics.Stopwatch]::StartNew()
 while(-not $task.IsCompleted){
  if($watch.Elapsed.TotalSeconds -gt 40){throw 'DWG read timed out'}
  $app.Dispatcher.Invoke([Action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle)
 }
 $drawing=$task.GetAwaiter().GetResult()
 Assert ($null -ne $drawing -and $errors.Count -eq 0) ($errors -join '; ')
 $texts=@($drawing | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingText'})
 $texts | Select-Object handle,text_style_cad,text_string,font_name,insertPoint,height,width_factor | ConvertTo-Json -Depth 4 | Set-Content (Join-Path $PSScriptRoot 'decoded-texts.json') -Encoding UTF8
 foreach($expected in 'NGÀY','NỘI DUNG CHỈNH SỬA','%%UPHÁT HÀNH','%%UCHỦ ĐẦU TƯ:'){
  Assert (@($texts | Where-Object {$_.text_string -ceq $expected}).Count -gt 0) "Missing decoded text: $expected"
 }
 $raw=Get-Content (Join-Path $PSScriptRoot 'raw-texts.json') -Raw | ConvertFrom-Json
 foreach($old in $raw | Where-Object {$_.TextStyleName -eq 'ARIAL'}){
  $text=@($texts | Where-Object {$_.handle -eq $old.Handle})
  Assert ($text.Count -eq 1 -and $text[0].text_string -ceq $old.Text) "Unicode changed: $($old.Handle)"
 }
 $mtextHandles=@('31A','31B','3C8')
 foreach($old in $raw){
  $text=@($texts | Where-Object {$_.handle -eq $old.Handle})[0]
  $expectedWidth=$old.WidthFactor
  if($old.Handle -in $mtextHandles){$expectedWidth*=0.85}
  Assert ([Math]::Abs($text.width_factor-$expectedWidth) -lt 0.00000001) "Wrong width: $($old.Handle)"
  Assert ([Math]::Abs($text.height-$old.Height) -lt 0.000001) "Height changed: $($old.Handle)"
 }
 $sample=@($texts | Where-Object {$_.handle -eq '31A'})[0]
 $actualBounds=$sample.Get_Bounds()
 $factor=$sample.width_factor
 $sample.width_factor=1
 $unitBounds=$sample.Get_Bounds()
 $sample.width_factor=$factor
 Assert ([Math]::Abs($actualBounds.Width/$unitBounds.Width-0.85) -lt 0.000001) 'Rendered geometry ignores inherited factor'
 'PASS: all 41 widths verified; TEXT/ATTRIB unchanged, 3 MTEXT inherit 0.85, rendered width ratio 0.85.'
 Assert ([kcs_rccd_core.clsRccdVniText]::Decode('yù yø yû yõ î YÙ YØ YÛ YÕ Î') -ceq 'ý ỳ ỷ ỹ ỵ Ý Ỳ Ỷ Ỹ Ỵ') 'Y tone mapping wrong'
 Assert ([kcs_rccd_core.clsRccdVniText]::Decode('%%U 123 ABC') -ceq '%%U 123 ABC') 'CAD codes changed'
 $embedded=Join-Path $PSScriptRoot 'embedded-unmodified.dwg'
 [IO.File]::WriteAllBytes($embedded,$drawing.EmbeddedDwg)
 $reader=[kcs_common_oda.ctrODA_Object]::new()
 Assert ($reader.OpenFile($embedded)) 'Cannot reopen embedded native drawing'
 $native=@($reader.ExtractDrawingEntities() | Where-Object {$_.Kind.ToString() -eq 'Text'})
 Assert (@($native | Where-Object {$_.Text -ceq 'NGAØY'}).Count -gt 0) 'Embedded DWG was modified'
 Assert ($before -eq (Get-FileHash $source).Hash) 'Source DWG was modified'
 $viewer=[kcs_drawingvisual.ctrDrawingVisual]::new()
 $viewer.Width=1000;$viewer.Height=780;$viewer.config_DrawingScale=1
 $viewer.Measure([Windows.Size]::new(1000,780))
 $viewer.Arrange([Windows.Rect]::new(0,0,1000,780));$viewer.UpdateLayout()
 $viewer.SYS_Viewport.ScreenWidth=1000;$viewer.SYS_Viewport.ScreenHeight=780
 $viewer.Set_DrawingObjectData($drawing)
 $viewer.Zoom_Window(27600,17400,31900,22300,25)
 $image=[Windows.Media.Imaging.RenderTargetBitmap]::new(1000,780,96,96,[Windows.Media.PixelFormats]::Pbgra32)
 $image.Render($viewer)
 $png=[Windows.Media.Imaging.PngBitmapEncoder]::new()
 $png.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($image))
 $stream=[IO.File]::Create((Join-Path $PSScriptRoot 'fixed-title-detail.png'))
 try{$png.Save($stream)}finally{$stream.Dispose()}
 "PASS: $($texts.Count) texts checked; VNI decoded, Unicode preserved, native DWG unchanged."
 $titleErrors=[Collections.Generic.List[string]]::new()
 $title=[kcs_rcb_core.molFunc_RCB_TitleBlock]::Build_Title_Block($drawing,[kcs_common.clsSYS_TYPE+ENUM_PageSize]::A3,$titleErrors)
 Assert ($null -ne $title -and $titleErrors.Count -eq 0) ($titleErrors -join '; ')
 $saved=Join-Path $PSScriptRoot 'corrected-title.json'
 [IO.File]::WriteAllText($saved,[Newtonsoft.Json.JsonConvert]::SerializeObject($title))
 $reopened=[Newtonsoft.Json.JsonConvert]::DeserializeObject([IO.File]::ReadAllText($saved),[kcs_rcb_core.cSTR_RCB_TitleBlockData])
 $restored=[kcs_rcb_core.molFunc_RCB_TitleBlock]::Get_Title_Block_Source($reopened)
 Assert (@($restored | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingText' -and $_.text_string -ceq 'NỘI DUNG CHỈNH SỬA'}).Count -eq 1) 'Decoded text lost after reopening project'
 foreach($text in $texts){
  $restoredText=@($restored | Where-Object {$_.GetType().Name -eq 'cSTR_DrawingText' -and $_.handle -eq $text.handle})[0]
  Assert ([Math]::Abs($restoredText.width_factor-$text.width_factor) -lt 0.00000001) "Width lost during serialization: $($text.handle)"
 }
 'PASS: corrected text and all width factors survive serialization/deserialization.'
 $texts | Where-Object {$_.text_string -match 'NGÀY|NỘI DUNG|PHÁT HÀNH|CHỦ ĐẦU'} | Select-Object text_string
}finally{
 if($reader){$reader.Dispose()}
 [kcs_common_oda.ctrODA_Object]::ShutdownOda()
 $app.Shutdown()
}
