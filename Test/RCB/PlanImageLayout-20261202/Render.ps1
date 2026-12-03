param([string]$bin = 'D:\dinhdat_2027\Test\RCB\RebarJoinLevelOffset-20261201\bin',
      [string]$project = 'D:\dinhdat_2027\Test\RCB\HuyNhieuNoi-20261127\ui-Debug\three-joins.rcb26')
# Chụp ngầm cửa sổ Nhận diện dầm từ DWG (ngoài màn hình, không kích hoạt) ở 1280x800 và 1000x660; nạp dầm mẫu và chọn gối/nhịp để thấy bảng tab.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
foreach ($lib in 'Newtonsoft.Json.dll', 'kcs_common.dll', 'kcs_common_wpf.dll', 'kcs_drawingvisual.dll', 'kcs_rcb_core.dll', 'kcs_rcb_app.exe') { [void][Reflection.Assembly]::LoadFrom((Join-Path $bin $lib)) }
$app = [Windows.Application]::new()
[kcs_common.clsKCS_Config]::KCS_Config_Default()
$messages = [Collections.Generic.List[string]]::new(); $p = $null
if (![kcs_rcb_core.clsRCB_ProjectStore]::Try_Load($project, [ref]$p, [ref]$messages)) { throw ($messages -join ' ') }
$cfg = $p.RenderSettings; $cfg.Normalize(); [kcs_rcb_core.clsSYS_VAR]::SYS_Config_Settings = $cfg
$model = $p.Floors[0].Beams[0].Model
$flags = [Reflection.BindingFlags]'Instance,NonPublic,Public'
$dispatcher = [Windows.Threading.Dispatcher]::CurrentDispatcher
function Pump { $dispatcher.Invoke([Action] {}, 'ApplicationIdle') }
function Snap($w, $h, $target, $name) {
    $view = [kcs_rcb_app.vRCB_PlanImage]::new()
    $view.ShowActivated = $false; $view.ShowInTaskbar = $false
    $view.WindowStartupLocation = 'Manual'; $view.Left = -30000; $view.Top = -30000
    $view.Width = $w; $view.Height = $h
    $view.Show(); Pump
    $editor = $view.FindName('beamEditor')
    $editor.Bind_Beam([kcs_rcb_core.clsRCB_Project]::Clone_Model($model), $false); Pump
    $select = $editor.GetType().GetMethod('Select_Target', $flags)
    $select.Invoke($editor, [object[]]@($target, 1)); Pump
    $view.UpdateLayout(); Pump
    $rtb = [Windows.Media.Imaging.RenderTargetBitmap]::new([int]$view.ActualWidth, [int]$view.ActualHeight, 96, 96, [Windows.Media.PixelFormats]::Pbgra32)
    $rtb.Render($view.Content)
    $enc = [Windows.Media.Imaging.PngBitmapEncoder]::new(); $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($rtb))
    $file = [IO.File]::Create((Join-Path $PSScriptRoot $name)); try { $enc.Save($file) } finally { $file.Dispose() }
    $tabs = $editor.FindName('inspectorTabs')
    "$name : $([int]$view.ActualWidth)x$([int]$view.ActualHeight); tab dang mo = $($tabs.SelectedItem.Header)"
    $view.Close()
}
Snap 1280 800 ([kcs_rcb_core.clsSYS_VAR+ENUM_RCB_GeometryTarget]::Support) 'layout-1280-goi.png'
Snap 1000 660 ([kcs_rcb_core.clsSYS_VAR+ENUM_RCB_GeometryTarget]::Beam) 'layout-1000-nhip.png'
