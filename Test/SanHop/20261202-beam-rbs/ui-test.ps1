try {
$ErrorActionPreference = 'Stop'
$testRoot = Split-Path -Parent $PSCommandPath
Set-Location "$testRoot\bin"
Add-Type -AssemblyName PresentationFramework,PresentationCore,WindowsBase
foreach ($name in @('kcs_common','kcs_common_wpf','kcs_drawingvisual','kcs_rcb_core','kcs_sanhop_core')) {
    [void][Reflection.Assembly]::LoadFrom("$testRoot\bin\$name.dll")
}
[kcs_common.clsKCS_Config]::File_Load_KCS_Config()
[kcs_rcb_core.clsRBS_NoteSettingsStore].GetField('Active_Editor_File',[Reflection.BindingFlags]'Static,NonPublic').SetValue($null,"$testRoot\notes.json")
function Pump-Dispatcher {
    [Windows.Threading.Dispatcher]::CurrentDispatcher.Invoke([Action]{}, [Windows.Threading.DispatcherPriority]::Background)
    [Threading.Thread]::Sleep(40)
}
function Wait-Preview {
    $watch = [Diagnostics.Stopwatch]::StartNew()
    while ($editor.FindName('lblPreviewStatus').Text -eq 'Đang dựng mặt cắt…' -and $watch.Elapsed.TotalSeconds -lt 15) { Pump-Dispatcher }
    Assert ($editor.FindName('borPreviewStatus').Visibility -eq 'Collapsed') $editor.FindName('lblPreviewStatus').Text
    Assert ($editor.FindName('drawingPreview').SYS_DrawingObjectData.Count -gt 0) 'Empty RBS preview'
}
$assembly = [Reflection.Assembly]::LoadFrom("$testRoot\bin\kcs_sanhop_app.exe")
$app = New-Object Windows.Application
$app.ShutdownMode = [Windows.ShutdownMode]::OnExplicitShutdown
[Threading.SynchronizationContext]::SetSynchronizationContext([Windows.Threading.DispatcherSynchronizationContext]::new([Windows.Threading.Dispatcher]::CurrentDispatcher))
$app.Add_DispatcherUnhandledException({ param($sender,$eventArgs) [IO.File]::WriteAllText("$testRoot\dispatcher-error.txt",$eventArgs.Exception.ToString()); $eventArgs.Handled = $true })
$flags = [Reflection.BindingFlags]'Instance,NonPublic,Public'
$type = $assembly.GetType('kcs_sanhop_app.MainWindow')
$ctor = $type.GetConstructor($flags, $null, [Type[]]@([string],[bool]), $null)
$window = $ctor.Invoke(@("$testRoot\layers.json", $false))
function Set-Field($name, $value) { $type.GetField($name, $flags).SetValue($window, $value) }
function Get-Field($name) { return ,$type.GetField($name, $flags).GetValue($window) }
function Invoke-Method($name, [object[]]$arguments) { return $type.GetMethod($name, $flags).Invoke($window, $arguments) }
function Assert($condition, $message) { if (-not $condition) { throw $message } }
Set-Field 'restoringWorkflowSelection' $true
$beams = Get-Field 'beamMembers'
foreach ($spec in @(@(1,300,500,4200),@(2,250,450,3600))) {
    $beam = New-Object 'kcs_common.clsSYS_TYPE+cSTR_Model_Beam'
    $beam.id = $spec[0]
    $beam.section.b = $spec[1]
    $beam.section.h = $spec[2]
    $beam.epoint.X = $spec[3]
    $beam.spoint.Y = $spec[0] * 1500
    $beam.epoint.Y = $beam.spoint.Y
    $beams.Add($beam)
}
$building = New-Object 'kcs_sanhop_core.cSTR_SanHopBuilding'
foreach ($number in @(2,3)) {
    $floor = New-Object 'kcs_sanhop_core.cSTR_SanHopFloor'
    $floor.Plan = New-Object 'kcs_sanhop_core.cSTR_SanHopProject'
    $floor.Id = [guid]::NewGuid()
    $floor.Name = "Tầng $number"
    $building.Floors.Add($floor)
}
$building.ActiveFloorId = $building.Floors[0].Id
Set-Field 'building' $building
Invoke-Method 'Show_Beam_Prefix' @('D','Tầng 2')
$window.FindName('rdbBeamDrawing').IsChecked = $true
$editor = $window.FindName('beamDrawingControl')
$grid = $editor.FindName('grdBeams')
Assert ($editor.Visibility -eq 'Visible') 'Beam editor hidden'
Assert ($window.FindName('borFloorPanel').Visibility -eq 'Visible') 'Floor selector hidden'
Assert ($window.FindName('grdDrawingArea').Visibility -eq 'Collapsed') 'Plan canvas overlaps dossier'
Write-Output ('Headers=' + (($grid.Columns | ForEach-Object { $_.Header }) -join ','))
Assert ((($grid.Columns | ForEach-Object { $_.Header }) -join ',') -eq 'Dầm,SL,B,H,L') 'Unexpected columns'
Write-Output ('Rows=' + $grid.Items.Count + ' beams=' + $beams.Count + ' status=' + $window.FindName('lblStatus').Text)
Write-Output (Get-Field 'msg_error')
Assert ($grid.Items.Count -eq 2) 'Missing beam rows'
Assert ($grid.Items[0].B -eq 300 -and $grid.Items[0].H -eq 500 -and $grid.Items[0].LengthText -eq '4200') 'Invalid beam dimensions'
Assert ($grid.Items[0].Quantity -eq 1) 'Invalid quantity'
Assert ($window.FindName('planExportControl').Visibility -eq 'Collapsed') 'Wrong export button in beam tab'
Wait-Preview
$grid.SelectedIndex = 1
$grid.SelectedIndex = 0
$grid.SelectedIndex = 1
Wait-Preview
Assert ($grid.SelectedValue -eq 2) 'Beam selection failed'
Invoke-Method 'Update_Floor_Selector' @()
$body = $window.FindName('bodyHost')
$body.Measure([Windows.Size]::new(1500,800))
$body.Arrange([Windows.Rect]::new(0,0,1500,800))
$body.UpdateLayout()
Pump-Dispatcher
$image = [Windows.Media.Imaging.RenderTargetBitmap]::new(1500,800,96,96,[Windows.Media.PixelFormats]::Pbgra32)
$image.Render($body)
$encoder = New-Object Windows.Media.Imaging.PngBitmapEncoder
$encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($image))
$stream = [IO.File]::Create("$testRoot\beam-rbs-ui.png")
$encoder.Save($stream)
$stream.Dispose()
$grid.SelectedIndex = 0
$beams.Clear()
Invoke-Method 'Refresh_Plan' @($false)
Pump-Dispatcher
Pump-Dispatcher
Assert ($grid.Items.Count -eq 0) 'Stale rows for empty floor'
Assert ($editor.FindName('drawingPreview').SYS_DrawingObjectData.Count -eq 0) 'Stale RBS after empty floor'
Assert ($editor.FindName('lblEmptyBeams').Visibility -eq 'Visible') 'Empty floor message missing'
Assert ($null -eq $grid.SelectedItem) 'Stale selection for empty floor'
$body.Measure([Windows.Size]::new(900,530))
$body.Arrange([Windows.Rect]::new(0,0,900,530))
$body.UpdateLayout()
Pump-Dispatcher
Assert ($editor.ActualWidth -gt 400) 'Dossier collapsed at small size'
'PASS: column headers, real B/H/L, SL=1, selection, three panels, empty-floor refresh, small layout, background RBS rendering, rapid selection, stale result suppression.' | Set-Content "$testRoot\smoke-result.txt" -Encoding UTF8
Get-Content "$testRoot\smoke-result.txt"

} catch { Write-Output ($_ | Out-String); [Environment]::Exit(1) }
[Environment]::Exit(0)