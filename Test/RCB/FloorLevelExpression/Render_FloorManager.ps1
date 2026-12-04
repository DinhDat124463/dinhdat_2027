param([string]$BuildDir = "D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\bin\Debug",
      [string]$OutFile = "D:\dinhdat_2027\Test\RCB\FloorLevelExpression\FloorManager.png")
# Render form Danh sách tầng ra PNG mà không hiển thị cửa sổ (không giành focus).
$ErrorActionPreference = "Stop"
Add-Type -AssemblyName PresentationFramework, PresentationCore, WindowsBase
$core = [System.Reflection.Assembly]::LoadFrom((Join-Path $BuildDir "kcs_rcb_core.dll"))
$app = [System.Reflection.Assembly]::LoadFrom((Join-Path $BuildDir "kcs_rcb_app.exe"))
$wpfApp = New-Object System.Windows.Application
$viewType = $app.GetTypes() | Where-Object { $_.Name -eq "vRCB_FloorManager" } | Select-Object -First 1
$ctor = $viewType.GetConstructors() | Where-Object { $_.GetParameters().Count -eq 2 } | Select-Object -First 1
$projType = $ctor.GetParameters()[0].ParameterType
$project = [Activator]::CreateInstance($projType)
$floorsProp = $projType.GetProperty("Floors")
$floors = [Activator]::CreateInstance($floorsProp.PropertyType)
$floorType = $floorsProp.PropertyType.GetGenericArguments()[0]
$i = 1
foreach ($lv in @("-1.5", "0", "3.9", "7.5", "11.1")) {
    $f = [Activator]::CreateInstance($floorType)
    $f.id = $i; $f.Name = "Tầng " + $i; $f.Level = $lv
    $floors.Add($f); $i++
}
$floorsProp.SetValue($project, $floors)
$args2 = New-Object object[] 2; $args2[0] = $project; $args2[1] = 3
$view = $ctor.Invoke($args2)
$view.FindName("txtFloorLevel").Text = "+3900+3600"
# MultiSelect: chọn thêm tầng 4, 5 để kiểm tra trạng thái chọn nhiều.
$grid = $view.FindName("grdFloors"); [void]$grid.SelectedItems.Add($floors[3]); [void]$grid.SelectedItems.Add($floors[4])
$content = $view.Content
$res = $view.Resources; $view.Content = $null; $view.Resources = New-Object System.Windows.ResourceDictionary; $content.Resources.MergedDictionaries.Add($res)
$w = 760; $h = 500
$content.Measure((New-Object System.Windows.Size $w, $h))
$content.Arrange((New-Object System.Windows.Rect 0, 0, $w, $h))
$content.UpdateLayout()
$bmp = New-Object System.Windows.Media.Imaging.RenderTargetBitmap $w, $h, 96, 96, ([System.Windows.Media.PixelFormats]::Pbgra32)
$bmp.Render($content)
$enc = New-Object System.Windows.Media.Imaging.PngBitmapEncoder
$enc.Frames.Add([System.Windows.Media.Imaging.BitmapFrame]::Create($bmp))
$fs = [System.IO.File]::Create($OutFile); $enc.Save($fs); $fs.Close()
"OK $OutFile"
