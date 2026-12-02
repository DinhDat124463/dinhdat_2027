$ErrorActionPreference='Stop'
$bin='D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\bin\Debug'
$out=$PSScriptRoot
Set-Location $bin
Add-Type -AssemblyName WindowsBase,PresentationCore,PresentationFramework,System.Xaml
foreach($name in 'kcs_common','kcs_common_wpf','kcs_drawingvisual','Newtonsoft.Json','kcs_sanhop_core'){[void][Reflection.Assembly]::LoadFrom((Join-Path $bin "$name.dll"))}
$asm=[Reflection.Assembly]::LoadFrom('D:\kcs-devteam-2027\detailing-softs\san_hop\kcs_sanhop_app\obj\Debug\kcs_sanhop_app.exe')
$flags=[Reflection.BindingFlags]'Instance,Public,NonPublic'
function Field($obj,$name){ $p=$obj.GetType().GetProperty($name,$flags); if($p){return $p.GetValue($obj)}; $fi=$obj.GetType().GetField($name,$flags); if(-not $fi){$fi=$obj.GetType().GetField("_"+$name,$flags)}; $fi.GetValue($obj) }
function Shot($plan,$file,$columns){
 $w=New-Object Windows.Window; $w.Width=420; $w.Height=1100; $w.Left=-3000; $w.Top=0; $w.ShowInTaskbar=$false
 $border=New-Object Windows.Controls.Border; $border.Padding='12'; $border.Background='White'; $border.Child=$plan; $w.Content=$border; $w.Show()
 if($columns){ (Field $plan 'pnlColumnCommands').Visibility='Visible'; (Field $plan 'pnlStructuralCommands').Visibility='Collapsed'; (Field $plan 'pnlBeamNaming').Visibility='Collapsed'; (Field $plan 'butRecognizeColumns').IsEnabled=$true; (Field $plan 'btnRecognizeColumnsAllFloors').Content='Tất cả tầng (8)' }
 else { (Field $plan 'pnlColumnCommands').Visibility='Collapsed'; (Field $plan 'pnlStructuralCommands').Visibility='Visible'; foreach($n in 'butRecognizeBeams','btnDrawMu','btnExtendBeam'){ (Field $plan $n).IsEnabled=$true }; (Field $plan 'txtBeamPrefix').Text='D3'; (Field $plan 'btnRecognizeBeamsAllFloors').Content='Tất cả tầng (8)'; (Field $plan 'btnDrawMuAllFloors').Content='Tất cả tầng (7)' }
 $w.UpdateLayout()
 $h=[int][Math]::Ceiling($plan.ActualHeight+24)
 $bmp=New-Object Windows.Media.Imaging.RenderTargetBitmap 420,$h,96,96,([Windows.Media.PixelFormats]::Pbgra32); $bmp.Render($border)
 $enc=New-Object Windows.Media.Imaging.PngBitmapEncoder; $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp)); $fs=[IO.File]::Create((Join-Path $out $file)); $enc.Save($fs); $fs.Close(); $w.Content=$null; $w.Close(); "saved $file 420x$h"
}
$type=$asm.GetType('kcs_sanhop_app.ucPlanLayoutEditor',$true)
Shot ([Activator]::CreateInstance($type)) 'panel-structure.png' $false
Shot ([Activator]::CreateInstance($type)) 'panel-columns.png' $true
