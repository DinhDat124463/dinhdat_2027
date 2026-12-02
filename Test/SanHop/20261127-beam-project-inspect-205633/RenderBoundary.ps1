$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$data=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'input.sanhop')|ConvertFrom-Json
$floor=$data.Floors|Where-Object Id -eq $data.ActiveFloorId
$items=@($floor.Plan.SourceObjects|ForEach-Object {$_.Json|ConvertFrom-Json})
$detail=Get-Content -Raw -LiteralPath (Join-Path $PSScriptRoot 'opening-detail.json')|ConvertFrom-Json
$envelopes=@(foreach($loop in $detail.Envelopes){
 $points=@(foreach($pair in $loop.Split('|')){ $xy=$pair.Trim().Split(',');[pscustomobject]@{X=[double]$xy[0];Y=[double]$xy[1]} })
 ,$points
})
$bmp=[Drawing.Bitmap]::new(2080,1080)
$g=[Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode=[Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$g.Clear([Drawing.ColorTranslator]::FromHtml('#F3F5F8'))
$font=[Drawing.Font]::new('Segoe UI',20,[Drawing.FontStyle]::Regular)
$small=[Drawing.Font]::new('Segoe UI',17,[Drawing.FontStyle]::Regular)
$title=[Drawing.Font]::new('Segoe UI',30,[Drawing.FontStyle]::Bold)
$bold=[Drawing.Font]::new('Segoe UI',22,[Drawing.FontStyle]::Bold)
$ink=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#253449'))
$muted=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#65748A'))
$red=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#C43D3D'))
$border=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#B87910'),2.7)
$beam=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#7390A6'),1.8)
$other=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#D0D6DE'),1.2)
$opening=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#7E5CB7'),2)
$bad=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#D03B3B'),4)
$columnFill=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#BAC7D4'))
$floorFill=[Drawing.SolidBrush]::new([Drawing.ColorTranslator]::FromHtml('#DCEFE0'))
$white=[Drawing.SolidBrush]::new([Drawing.Color]::White)
function New-View($rect,[double]$x1,[double]$y1,[double]$x2,[double]$y2) {
 $scale=[math]::Min(($rect.Width-50)/($x2-$x1),($rect.Height-50)/($y2-$y1))
 return @{Scale=$scale;X=$rect.X+($rect.Width-($x2-$x1)*$scale)/2;Y=$rect.Y+($rect.Height-($y2-$y1)*$scale)/2;MinX=$x1;MaxY=$y2}
}
function Screen-Point($view,[double]$x,[double]$y) {
 return [Drawing.PointF]::new([single]($view.X+($x-$view.MinX)*$view.Scale),[single]($view.Y+($view.MaxY-$y)*$view.Scale))
}
function Screen-Points($view,$points) {
 return ,([Drawing.PointF[]]@(foreach($p in $points){Screen-Point $view $p.X $p.Y}))
}
function Draw-Plan($view,$clip) {
 $state=$g.Save()
 $g.SetClip($clip)
 foreach($points in $envelopes) {
  $sp=Screen-Points $view $points
  if($sp.Count-ge 3){$g.FillPolygon($floorFill,$sp)}
 }
 foreach($item in $items){
  if($item.layer_cad -eq 'KCS_KHONG_IN'){continue}
  $points=@()
  if($item.points){$points=@($item.points)}
  if($item.start_point){$points=@($item.start_point,$item.end_point)}
  if($points.Count-lt 2){continue}
  $sp=Screen-Points $view $points
  $pen=$other
  if($item.layer_cad-eq 'KCS_BORDER'){$pen=$border}
  if($item.layer_cad-eq 'KCS_BEAM'){$pen=$beam}
  if($item.layer_cad-eq 'KCS_CHI'){$pen=$opening}
  if($item.layer_cad-eq 'KCS_COLUMN' -and $sp.Count-ge 3){$g.FillPolygon($columnFill,$sp)}
  if($item.is_closed){$g.DrawPolygon($pen,$sp)}else{$g.DrawLines($pen,$sp)}
  if($item.handle -in '71B6A','71B6B'){$g.DrawLines($bad,$sp)}
 }
 $g.Restore($state)
}
$g.DrawString('Tầng 3 · mặt bằng đã quét',$title,$ink,45,25)
$g.DrawString('SanHop.sanhop · đối chiếu biên sàn và vùng chương trình nhận được',$font,$muted,48,80)
$mainRect=[Drawing.RectangleF]::new(40,185,1420,735)
$zoomRect=[Drawing.RectangleF]::new(1510,185,530,735)
$g.FillRectangle($white,$mainRect)
$g.FillRectangle($white,$zoomRect)
$g.DrawString('Toàn bộ mặt bằng',$bold,$ink,62,143)
$g.DrawString('Phóng to vị trí ngắt',$bold,$ink,1524,143)
$view=New-View $mainRect 19142200 -341950 19159000 -334850
$zoom=New-View $zoomRect 19143200 -336200 19144400 -335000
Draw-Plan $view $mainRect
Draw-Plan $zoom $zoomRect
$p1=Screen-Point $view 19143517 -335659
$p2=Screen-Point $view 19143517 -335879
$cx=($p1.X+$p2.X)/2
$cy=($p1.Y+$p2.Y)/2
$g.DrawEllipse($bad,[single]($cx-25),[single]($cy-25),50,50)
$callout=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#C43D3D'),1.7)
$g.DrawLine($callout,[single]($cx+25),[single]$cy,[single]($cx+150),[single]($cy-75))
$g.DrawString('Khoảng ngắt 220 mm',$small,$red,[single]($cx+155),[single]($cy-97))
$q1=Screen-Point $zoom 19143517 -335659
$q2=Screen-Point $zoom 19143517 -335879
$dash=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#D03B3B'),1.7)
$dash.DashStyle=[Drawing.Drawing2D.DashStyle]::Dash
$g.DrawLine($dash,$q1,$q2)
foreach($q in @($q1,$q2)){$g.FillEllipse($red,[single]($q.X-5),[single]($q.Y-5),10,10)}
$dimension=[Drawing.Pen]::new([Drawing.ColorTranslator]::FromHtml('#C43D3D'),2)
$dimension.StartCap=[Drawing.Drawing2D.LineCap]::ArrowAnchor
$dimension.EndCap=[Drawing.Drawing2D.LineCap]::ArrowAnchor
$dx=$q1.X-50
$g.DrawLine($dimension,[single]$dx,$q1.Y,[single]$dx,$q2.Y)
$g.DrawString('220 mm',$font,$red,[single]($q2.X+20),[single](($q1.Y+$q2.Y)/2-18))
$g.DrawString('Hai đoạn 71B6A và 71B6B',$small,$muted,1527,925)
$legendY=954
$g.DrawLine($border,62,$legendY+15,118,$legendY+15)
$g.DrawString('Biên KCS_BORDER',$small,$ink,133,$legendY-1)
$g.DrawLine($beam,480,$legendY+15,536,$legendY+15)
$g.DrawString('Nét dầm KCS_BEAM',$small,$ink,551,$legendY-1)
$g.FillRectangle($floorFill,940,$legendY+2,50,27)
$g.DrawString('Vùng sàn chương trình nhận',$small,$ink,1006,$legendY-1)
$g.DrawString('Vùng xanh chỉ bao phủ phần dưới và cụm ô thang. Các nét biên phía trên vẫn có trong dữ liệu quét.',$font,$ink,62,1014)
$output=Join-Path $PSScriptRoot 'tang-3-bien-san.png'
$bmp.Save($output,[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose()
$bmp.Dispose()
Write-Output $output