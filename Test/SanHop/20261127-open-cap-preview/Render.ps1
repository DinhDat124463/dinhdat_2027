$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing,WindowsBase,PresentationCore,PresentationFramework
$bin='D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\bin\Debug'
foreach($n in 'kcs_common','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin "$n.dll"))}
$doc=[Newtonsoft.Json.Linq.JObject]::Parse([IO.File]::ReadAllText('D:\Design\MR KHUONG\SanHop2.sanhop'))
$floor=@($doc['Floors'] | Where-Object {$_['Name'].ToString() -eq 'Tầng 5'})[0]
$p=[Newtonsoft.Json.JsonConvert]::DeserializeObject($floor['Plan'].ToString(),[kcs_sanhop_core.cSTR_SanHopProject])
$caps=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.OpenCaps)
$markers=[kcs_sanhop_core.molFunc_ScanData]::Restore_Scan_Objects($p.StructuralOpenings)
$bmp=[Drawing.Bitmap]::new(1510,810)
$g=[Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode='AntiAlias';$g.TextRenderingHint='AntiAliasGridFit'
function Color($hex){[Drawing.ColorTranslator]::FromHtml($hex)}
function Brush($hex){[Drawing.SolidBrush]::new((Color $hex))}
function Pen($hex,$width){[Drawing.Pen]::new((Color $hex),[single]$width)}
function Label($s,$x,$y,$size,$ink,$bold=$false){$style=[Drawing.FontStyle]::Regular;if($bold){$style=[Drawing.FontStyle]::Bold};$font=[Drawing.Font]::new('Segoe UI',[single]$size,$style,[Drawing.GraphicsUnit]::Pixel);$b=Brush $ink;$g.DrawString($s,$font,$b,[single]$x,[single]$y);$font.Dispose();$b.Dispose()}
$g.Clear((Color '#f2f5f8'))
Label 'Mũ mở quanh ô thang' 28 14 32 '#172b44' $true
Label 'Tầng 5  /  SanHop2.sanhop' 32 59 18 '#516277'
$bg=Brush '#12243b';$beam=Brush '#354b62';$edge=Pen '#9cb3c7' 1.2
$cap=Brush '#783746';$dash=Pen '#ff8287' 2.7;$dash.DashStyle='Dash'
$column=Brush '#74552e';$colEdge=Pen '#ffc369' 2.5
$markerPen=Pen '#7990a6' 1.2
$scale=0.165;$xmin=19154480;$ymax=-337400;$top=152
function px($x){[single]($left+16+($x-$xmin)*$scale)}
function py($y){[single]($top+($ymax-$y)*$scale)}
function Points($src){[Drawing.PointF[]]$a=@(foreach($v in $src){[Drawing.PointF]::new((px $v.X),(py $v.Y))});return ,$a}
$near=@($p.Columns|Where-Object {$_.id -in 9,10,11,12})
if($near.Count -ne 4){throw 'Missing columns'}
$upper=$near|Where-Object id -eq 9
$crossBeam=@($p.Beams|Where-Object { $_.spoint.Y -eq $upper.insertion_point.Y -and $_.epoint.Y -eq $upper.insertion_point.Y })[0]
$stopY=($crossBeam.Get_Regions().Y | Measure-Object -Maximum).Maximum
foreach($panel in 0,1){
 $left=28+734*$panel
 $title='Hiện tại';if($panel){$title='Phương án đề xuất'}
 Label $title $left 104 25 '#172b44' $true
 $area=[Drawing.Rectangle]::new($left,$top,720,585);$g.FillRectangle($bg,$area);$g.SetClip($area)
 foreach($b in $p.Beams){$pts=Points ($b.Get_Regions());$g.FillPolygon($beam,$pts);$g.DrawPolygon($edge,$pts)}
 foreach($m in $markers){$pts=Points $m.points;$g.DrawLines($markerPen,$pts)}
 foreach($c in $caps|Where-Object {$_.xdata -in '9','10'}){
  if(!$panel){$pts=Points $c.points}
  else{
   $above=@($c.points|Where-Object {$_.Y -ge $stopY-0.01})
   $x1=($above.X|Measure-Object -Minimum).Minimum;$x2=($above.X|Measure-Object -Maximum).Maximum;$y2=($above.Y|Measure-Object -Maximum).Maximum
   $pts=[Drawing.PointF[]]@([Drawing.PointF]::new((px $x1),(py $stopY)),[Drawing.PointF]::new((px $x2),(py $stopY)),[Drawing.PointF]::new((px $x2),(py $y2)),[Drawing.PointF]::new((px $x1),(py $y2)))
  }
  $g.FillPolygon($cap,$pts);$g.DrawPolygon($dash,$pts)
 }
 foreach($c in $near){$pts=Points ($c.Get_Regions());$g.FillPolygon($column,$pts);$g.DrawPolygon($colEdge,$pts);$x=px $c.insertion_point.X;$y=py $c.insertion_point.Y;Label ([string]$c.id) ($x-12) ($y-12) 16 '#ffffff' $true}
 $g.ResetClip()
}
Label 'Dải mũ rộng 110 mm còn chạy xuống dọc hai dầm.' 28 747 19 '#34485c'
Label 'Mũ 9 và 10 dừng ở mép dầm ngang phía có bản sàn.' 762 747 19 '#34485c'
Label 'Đỏ nét đứt: biên mũ mở      Cam: cột      Xám xanh: dầm' 28 781 16 '#516277'
$bmp.Save((Join-Path $PSScriptRoot 'mu-mo-tang-5.png'),[Drawing.Imaging.ImageFormat]::Png)
$g.Dispose();$bmp.Dispose()
