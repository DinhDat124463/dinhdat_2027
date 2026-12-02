Imports System.IO
Imports kcs_common
Imports kcs_common.clsFunc_JSON
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Đọc thiết lập RCB qua đường dẫn tường minh; không chọn thư mục cấu hình hoặc sửa thiết lập toàn cục của ứng dụng.</summary>
Public NotInheritable Class clsRCB_SettingsStore
    ''' <summary>Đọc bảng Settings của KCS_File_Object; tệp chưa có dùng mặc định RCB, tệp hỏng trả lỗi và không trả thiết lập dở.</summary>
    Public Shared Function Try_Load(filename As String, ByRef settings As cSTR_Config_Settings, ByRef msg_error As List(Of String)) As Boolean
        If msg_error Is Nothing Then msg_error = New List(Of String)()
        msg_error.Clear()
        settings = Nothing
        Try
            If String.IsNullOrWhiteSpace(filename) Then
                msg_error.Add("Chưa có đường dẫn thiết lập RCB.")
                Return False
            End If
            Dim candidate As New cSTR_Config_Settings()
            candidate.Set_Default()
            If File.Exists(filename) Then
                Dim source As New KCS_File_Object(filename)
                If Not source.Load() Then Throw New InvalidDataException("Không đọc được định dạng thiết lập RCB.")
                Dim tableName As String = String.Empty
                Dim found As Boolean = False
                For Each line As String In source.xlist
                    If source.Check_TableName(line) Then
                        tableName = source.Get_TableName(line)
                    ElseIf tableName = "Settings" Then
                        candidate = JSON_Convert_StringToClass(Of cSTR_Config_Settings)(line)
                        found = True
                    End If
                Next
                If Not found OrElse candidate Is Nothing Then Throw New InvalidDataException("Thiếu bảng Settings trong tệp thiết lập RCB.")
            End If
            If candidate.DrawScale <= 0 Then Throw New InvalidDataException("Tỷ lệ bản vẽ RCB phải lớn hơn 0.")
            candidate.Normalize()
            settings = candidate
            Return True
        Catch ex As Exception
            msg_error.Add("Không đọc được thiết lập RCB: " & ex.Message)
            Return False
        End Try
    End Function
End Class
