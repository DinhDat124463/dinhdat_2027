$ErrorActionPreference='Stop'
$bin='D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_oda\bin\Debug\AutoCAD2023'
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework
foreach($name in 'kcs_common.dll','kcs_drawingvisual.dll','Newtonsoft.Json.dll','kcs_sanhop_core.dll'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin $name))}
$doc=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'input.sanhop')))
$floor=@($doc['Floors']|Where-Object {[string]$_['Name']-eq 'Tầng 6'})[0]
$plan=[Newtonsoft.Json.JsonConvert]::DeserializeObject($floor['Plan'].ToString(),[kcs_sanhop_core.cSTR_SanHopProject])
$source=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($plan.SourceObjects)
$columns=[kcs_sanhop_core.molFunc_SanHop]::Draw_Columns($plan.Columns,0)
$scene=[kcs_sanhop_core.molFunc_SanHop]::Render_Plan($source,[kcs_drawingvisual.clsSYS_TYPE+KCS_DrawingObjectData]::new(),$columns)
$layer=[kcs_common.clsSYS_TYPE+ENUM_DrawingObjectLayer]::TEXT
function Line([double]$x1,[double]$y1,[double]$x2,[double]$y2,$color){
 $line=$scene.Add_Line($x1,$y1,$x2,$y2,$layer,'',$null);$line.stroke_color=$color;$line.line_thickness=[kcs_common.clsSYS_TYPE+ENUM_LineThickness]::Thick;$line.order_id=200
}
function Text([double]$x,[double]$y,[string]$text,[double]$height,$color){
 $label=$scene.Add_Text([kcs_common.clsSYS_TYPE+cSTR_Point]::new($x,$y),$text,$height,0,[kcs_common.clsSYS_TYPE+ENUM_TextVAlign]::Middle,[kcs_common.clsSYS_TYPE+ENUM_TextHAlign]::Left,$layer)
 $label.stroke_color=$color;$label.order_id=210;$label.font_weight=[Windows.FontWeights]::Bold
}
$cyan=[kcs_common.clsSYS_TYPE+ENUM_Color]::LightBlue;$red=[kcs_common.clsSYS_TYPE+ENUM_Color]::Red;$yellow=[kcs_common.clsSYS_TYPE+ENUM_Color]::Yellow;$white=[kcs_common.clsSYS_TYPE+ENUM_Color]::White
$diagnosis=Get-Content -Raw (Join-Path $PSScriptRoot 'diagnosis.json')|ConvertFrom-Json
$bad=@($diagnosis.Cases|Where-Object {$_.Index-eq 3})[0]
$edge=19158517
Line $edge -363934 $edge -359900 $cyan
Text ($edge-800) -359720 'MÉP SÀN' 135 $cyan
$index=0
foreach($candidate in $bad.Candidates){
 $index++;$y=$candidate.Extended.Y1;$end=$candidate.Extended.X2
 Line $candidate.Extended.X1 $y $edge $y $yellow
 Line $edge $y $end $y $red
 Line $edge ($y-85) $edge ($y+85) $red
 Line $end ($y-85) $end ($y+85) $red
 Line $end $y ($end+300) ($y+220) $red
 Line ($end+300) ($y+220) ($end+600) ($y+220) $red
 Text ($end+660) ($y+220) "$index. VƯỢT BIÊN 390 mm" 135 $red
 Text ($end+660) ($y-30) 'Đầu dầm do code kéo thêm' 95 $white
}
Text 19154000 -359720 'TẦNG 6 — VỊ TRÍ BỊ BÁO LỖI' 125 $white
Text 19154000 -363380 'Vàng: tim dầm đang xét   |   Đỏ: đoạn vượt mép sàn' 100 $white
$view=[kcs_drawingvisual.ctrDrawingVisual]::new();$view.config_DrawingScale=40
$view.Measure([Windows.Size]::new(1600,900));$view.Arrange([Windows.Rect]::new(0,0,1600,900));$view.UpdateLayout();$view.Set_DrawingObjectData($scene)
function Save-View($file,$bounds){
 $view.Zoom_Window($bounds[0],$bounds[1],$bounds[2],$bounds[3],35);$view.Draw($false);$view.UpdateLayout()
 $bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new(1600,900,96,96,[Windows.Media.PixelFormats]::Pbgra32);$bitmap.Render($view)
 $encoder=[Windows.Media.Imaging.PngBitmapEncoder]::new();$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap));$stream=[IO.File]::Create((Join-Path $PSScriptRoot $file));try{$encoder.Save($stream)}finally{$stream.Dispose()}
}
Save-View 'floor6-error-detail.png' @(19153900,-363650,19161700,-359400)
Save-View 'floor6-error-overview.png' @(19141800,-364600,19162800,-356800)
Write-Output 'Rendered full plan and detail using the saved Floor 6 geometry and measured diagnostic axes.'