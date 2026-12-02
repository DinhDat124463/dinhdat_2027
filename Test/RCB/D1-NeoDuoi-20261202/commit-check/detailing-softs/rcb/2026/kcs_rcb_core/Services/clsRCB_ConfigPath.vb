Imports System.IO
Imports kcs_common
Imports kcs_common.clsSYS_TYPE

''' <summary>Chuyển tên tệp cấu hình RCB sang thư mục cấu hình KCS chung, giữ dữ liệu cũ khi đích chưa có.</summary>
Public Class clsRCB_ConfigPath
    ''' <summary>Lấy đường dẫn qua Get_Config_Folder_v2, tạo thư mục cha và sao chép tệp cũ nếu chưa có tệp mới.</summary>
    Public Shared Function Get_File(relativeName As String, Optional legacyFile As String = Nothing) As String
        Dim filename As String = Helper_Func.Get_Config_Folder_v2(ENUM_ConfigPath_Type.ByKcsGeneral, Path.Combine("RCB", relativeName))
        Directory.CreateDirectory(Path.GetDirectoryName(filename))
        If Not File.Exists(filename) AndAlso Not String.IsNullOrWhiteSpace(legacyFile) AndAlso File.Exists(legacyFile) Then
            File.Copy(legacyFile, filename, False)
        End If
        Return filename
    End Function

    ''' <summary>Lấy thư mục phiên qua hàm chung; chuyển bản sao thư mục cũ trọn vẹn trước khi dùng, không ghi đè thư mục đã có.</summary>
    Public Shared Function Get_Folder(relativeName As String, Optional legacyFolder As String = Nothing) As String
        Dim folder As String = Helper_Func.Get_Config_Folder_v2(ENUM_ConfigPath_Type.ByKcsGeneral, Path.Combine("RCB", relativeName))
        Directory.CreateDirectory(Path.GetDirectoryName(folder))
        If Not Directory.Exists(folder) AndAlso Not String.IsNullOrWhiteSpace(legacyFolder) AndAlso Directory.Exists(legacyFolder) Then
            Dim stagingFolder As String = Path.Combine(Path.GetDirectoryName(folder), ".m" & Guid.NewGuid().ToString("N").Substring(0, 8))
            Directory.CreateDirectory(stagingFolder)
            clsFunc.Copy_Folder_Contents(legacyFolder, stagingFolder)
            Directory.Move(stagingFolder, folder)
        End If
        Directory.CreateDirectory(folder)
        Return folder
    End Function
End Class
