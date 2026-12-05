param([string]$bin = 'D:\dinhdat_2027\Test\RCB\GeometryEditorColor-20261205\bin',
      [string]$project = 'D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26')
# Chụp ngầm ucRCB_GeometryEditor (cửa sổ ngoài màn hình, không kích hoạt) ở tab nhịp và gối để so với ảnh mẫu.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
foreach ($lib in 'Newtonsoft.Json.dll', 'kcs_common.dll', 'kcs_common_wpf.dll', 'kcs_drawingvisual.dll', 'kcs_rcb_core.dll') { [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib)) }
$app = [Windows.Application]::new(); $app.ShutdownMode = 'OnExplicitShutdown'
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$messages = [Collections.Generic.List[string]]::new(); $p = $null
if (![kcs_rcb_core.clsRCB_ProjectStore]::Try_Load($project, [ref]$p, [ref]$messages)) { throw ($messages -join ' ') }
$cfg = $p.RenderSettings; $cfg.Normalize(); [kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings = $cfg
$source = $p.Floors[0].Beams[0].Model
$dispatcher = [Windows.Threading.Dispatcher]::CurrentDispatcher
function Pump { $dispatcher.Invoke([Action] {}, 'ApplicationIdle') }
function Snap([scriptblock]$select, $name, [string]$type = "kcs_rcb_core.ucRCB_GeometryEditor") {
    $editor = New-Object $type
    $win = [Windows.Window]::new()
    $win.ShowActivated = $false; $win.ShowInTaskbar = $false; $win.WindowStyle = 'None'
    $win.WindowStartupLocation = 'Manual'; $win.Left = -30000; $win.Top = -30000
    $win.Width = 360; $win.Height = 640; $win.Content = $editor
    $win.Show(); Pump
    if ($editor.GetType().GetMethod("BindBeam")) { $editor.BindBeam([kcs_rcb_core.clsRCB_Project]::Clone_Model($source)) }; Pump
    & $select $editor; Pump
    $win.UpdateLayout(); Pump
    $rtb = [Windows.Media.Imaging.RenderTargetBitmap]::new([int]$editor.ActualWidth, [int]$editor.ActualHeight, 96, 96, [Windows.Media.PixelFormats]::Pbgra32)
    $rtb.Render($editor)
    $enc = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($rtb))
    $file = [IO.File]::Create((Join-Path $PSScriptRoot $name)); try { $enc.Save($file) } finally { $file.Dispose() }
    "$name : $([int]$editor.ActualWidth)x$([int]$editor.ActualHeight)"
    $win.Close()
}
Snap { param($e) $e.ShowBeam(0) } 'after-nhip.png'
Snap { param($e) $e.ShowSupport(1) } 'after-goi.png'
Snap { param($e) $e.SelectBeam(0) } 'after-dai.png' 'kcs_rcb_core.ucRCB_StirrupEditor'
Snap { param($e) $e.SelectBeam(0) } 'after-san.png' 'kcs_rcb_core.ucRCB_SlabEditor'
Snap { param($e) $e.SelectBeam(0) } 'after-dam-phu.png' 'kcs_rcb_core.ucRCB_SubPointEditor'
Snap { param($e) } 'after-ten-truc.png' 'kcs_rcb_core.ucRCB_AxisLabelEditor'
Snap { param($e) } 'after-thanh-thep.png' 'kcs_rcb_core.ucRCB_BarEditor'
