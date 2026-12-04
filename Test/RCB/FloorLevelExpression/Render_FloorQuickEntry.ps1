param([string]$BuildDir = "D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\bin\Debug",
      [string]$OutDir = "D:\dinhdat_2027\Test\RCB\FloorLevelExpression")
# Render form Nhập nhanh chiều cao tầng ra PNG mà không hiển thị cửa sổ (không giành focus).
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
$core = [System.Reflection.Assembly]::LoadFrom((Join-Path $BuildDir "kcs_rcb_core.dll"))
$app = [System.Reflection.Assembly]::LoadFrom((Join-Path $BuildDir "kcs_rcb_app.exe"))
$wpfApp = New-Object System.Windows.Application
$viewType = $app.GetTypes() | Where-Object { $_.Name -eq "vRCB_FloorQuickEntry" } | Select-Object -First 1
$ctor = $viewType.GetConstructors()[0]
$projType = $ctor.GetParameters()[0].ParameterType
foreach ($case in @(@("ok", "3900 + 5*3600"), @("loi", "3900 + 5*"), @("trong", ""))) {
    $project = [Activator]::CreateInstance($projType)
    $floorsProp = $projType.GetProperty("Floors")
    $floorsProp.SetValue($project, [Activator]::CreateInstance($floorsProp.PropertyType))
    $args2 = New-Object object[] 1; $args2[0] = $project
    $view = $ctor.Invoke($args2)
    $view.FindName("txtHeights").Text = $case[1]
    $content = $view.Content
    $res = $view.Resources; $view.Content = $null; $view.Resources = New-Object System.Windows.ResourceDictionary; $content.Resources.MergedDictionaries.Add($res)
    $w = 480; $h = 360
    $content.Measure((New-Object System.Windows.Size $w, $h))
    $content.Arrange((New-Object System.Windows.Rect 0, 0, $w, $h))
    $content.UpdateLayout()
    $bmp = New-Object System.Windows.Media.Imaging.RenderTargetBitmap $w, $h, 96, 96, ([System.Windows.Media.PixelFormats]::Pbgra32)
    $bmp.Render($content)
    $enc = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
    $enc.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bmp))
    $out = Join-Path $OutDir ("FloorQuickEntry_" + $case[0] + ".png")
    $fs = [System.IO.File]::Create($out); $enc.Save($fs); $fs.Close()
    "OK $out"
}
