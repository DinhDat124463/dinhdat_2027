param([string]$BuildDir = "D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app\bin\Debug",
      [string]$WorkDir = "D:\dinhdat_2027\Test\RCB\BarCapacityFreeMode")
# Kiểm tra lưu/đọc chế độ "Số lượng cốt thép tùy chỉnh" (chạy ngầm, không mở form).
# Sao lưu tệp Design Config.txt thật trước khi chạy và khôi phục nguyên trạng trong finally.
$ErrorActionPreference = "Stop"
$common = Join-Path $BuildDir "kcs_common.dll"
$core = Join-Path $BuildDir "kcs_rcb_core.dll"
[void][System.Reflection.Assembly]::LoadFrom($common)
[void][System.Reflection.Assembly]::LoadFrom($core)
$source = @"
Imports kcs_common.clsSYS_TYPE
Public Class BarCapacityProbe
    Public Shared Function Config_Path() As String
        Return kcs_common.Helper_Func.Get_Config_Folder_v2(ENUM_ConfigPath_Type.ByKcsGeneral, "Design Config.txt")
    End Function
    ' Mô phỏng nút Hoàn thành của form: gán chế độ vào cấu hình trong bộ nhớ rồi lưu nguyên cấu trúc.
    Public Shared Sub Simulate_Dialog_Save(freeMode As Boolean)
        SYS_Design_Config.BeamDesign_Config.BarCapacity_isFreeMode = freeMode
        SYS_Design_Config.Save()
    End Sub
    Public Shared Sub Reset_Memory()
        SYS_Design_Config = New STR_Design_Config()
        SYS_Design_Config.BeamDesign_Config.Bar_Spacing_Min = 65
        SYS_Design_Config.BeamDesign_Config.Bar_Spacing_Max = 400
    End Sub
    Public Shared Function Read_Memory_FreeMode() As Boolean
        Return SYS_Design_Config.BeamDesign_Config.BarCapacity_isFreeMode
    End Function
End Class
"@
Add-Type -TypeDefinition $source -Language VisualBasic -ReferencedAssemblies $common, $core
$path = [BarCapacityProbe]::Config_Path()
"Tệp cấu hình: $path"
$backup = Join-Path $WorkDir "Design Config.backup.txt"
$existed = Test-Path -LiteralPath $path
if ($existed) { Copy-Item -LiteralPath $path -Destination $backup -Force }
$fail = 0
try {
    # A. Tái hiện lỗi cũ: cấu hình trong bộ nhớ thiếu vật liệu, lưu Tùy chỉnh rồi đọc lại.
    [BarCapacityProbe]::Reset_Memory()
    [BarCapacityProbe]::Simulate_Dialog_Save($true)
    [kcs_rcb_core.clsRCB_BarCapacity]::RefreshSharedConfiguration()
    $oldResult = [BarCapacityProbe]::Read_Memory_FreeMode()
    "INFO Luồng cũ (không nạp trước): lưu Tùy chỉnh, đọc lại = $oldResult"
    # B. Luồng mới: nạp đầy đủ trước khi mở form.
    foreach ($mode in @($true, $false, $true)) {
        [BarCapacityProbe]::Reset_Memory()
        [kcs_rcb_core.clsRCB_BarCapacity]::Prepare_Settings_Dialog()
        [BarCapacityProbe]::Simulate_Dialog_Save($mode)
        [kcs_rcb_core.clsRCB_BarCapacity]::RefreshSharedConfiguration()
        $got = [BarCapacityProbe]::Read_Memory_FreeMode()
        $pass = $got -eq $mode
        if (-not $pass) { $fail++ }
        "{0,-4} Luồng mới: lưu FreeMode={1}, đọc lại={2}" -f $(if ($pass) { "PASS" } else { "FAIL" }), $mode, $got
    }
} finally {
    if ($existed) { Copy-Item -LiteralPath $backup -Destination $path -Force; "Đã khôi phục tệp cấu hình gốc." }
    elseif (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force; "Đã xóa tệp cấu hình do test tạo." }
}
"TỔNG LỖI: $fail"
