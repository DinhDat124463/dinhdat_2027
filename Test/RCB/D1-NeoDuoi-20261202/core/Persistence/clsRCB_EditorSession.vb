Imports System.IO
Imports System.Windows.Controls.Primitives
Imports kcs_rcb_core.clsSYS_VAR
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

''' <summary>Lưu phiên editor độc lập với dự án. Mọi hàm đọc/ghi nhận đường dẫn tường minh để kiểm thử không chạm cấu hình cá nhân.</summary>
Public NotInheritable Class clsRCB_EditorSession
    Public Shared Function Get_File(name As String) As String
        Return clsRBS_EditorSession.Get_File(name)
    End Function

    Public Shared Function Try_Load_Designer(filename As String, ByRef state As cSTR_RCB_DesignerState, ByRef settings As cSTR_Config_Settings, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        state = Nothing
        settings = Nothing
        Try
            If Not File.Exists(filename) Then Return True
            Dim payload = Try_Load_Ex_Read(filename, "DesignerODA")
            Dim candidate = payload("State").ToObject(Of cSTR_RCB_DesignerState)()
            Dim configuration = payload("Settings").ToObject(Of cSTR_Config_Settings)()
            If candidate Is Nothing OrElse candidate.Beam Is Nothing OrElse candidate.Beam.Model Is Nothing OrElse configuration Is Nothing Then Throw New InvalidDataException("Thiếu dầm hoặc thiết lập editor.")
            If configuration.DrawScale <= 0 Then Throw New InvalidDataException("Tỷ lệ bản vẽ không hợp lệ.")
            candidate.Beam.Model = clsRCB_Project.Clone_Model(candidate.Beam.Model)
            configuration.Normalize()
            state = candidate
            settings = configuration
            Return True
        Catch ex As Exception
            msg_error.Add("Không đọc được dữ liệu thiết kế dầm của lần làm việc trước: " & ex.Message)
            Return False
        End Try
    End Function

    Public Shared Function Try_Save_Designer(filename As String, state As cSTR_RCB_DesignerState, settings As cSTR_Config_Settings, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        If state Is Nothing OrElse state.Beam Is Nothing OrElse state.Beam.Model Is Nothing OrElse settings Is Nothing Then
            msg_error.Add("Chưa có dữ liệu Designer để lưu.")
            Return False
        End If
        Try
            Dim payload As New JObject From {{"Version", 1}, {"Kind", "DesignerODA"}, {"State", JObject.FromObject(state)}, {"Settings", JObject.FromObject(settings)}}
            Return Try_Save_Ex_Write(filename, payload, msg_error)
        Catch ex As Exception
            msg_error.Add("Không thu được dữ liệu Designer: " & ex.Message)
            Return False
        End Try
    End Function

    Private Shared Function Try_Load_Ex_Read(filename As String, kind As String) As JObject
        Return clsRBS_EditorSession.Try_Load_Ex_Read(filename, kind)
    End Function

    Private Shared Function Try_Save_Ex_Write(filename As String, payload As JObject, msg_error As List(Of String)) As Boolean
        Return clsRBS_EditorSession.Try_Save_Ex_Write(filename, payload, msg_error)
    End Function
End Class
