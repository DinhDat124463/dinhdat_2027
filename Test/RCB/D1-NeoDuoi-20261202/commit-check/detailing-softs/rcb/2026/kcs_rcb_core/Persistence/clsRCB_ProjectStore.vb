Imports System.IO
Imports System.Text
Imports kcs_common.clsFunc_JSON
Imports kcs_rcb_core.clsSYS_VAR
Imports Newtonsoft.Json.Linq

''' <summary>Đọc định dạng JSON dự án RCB 2026 dùng chung cho WPF và CAD; không tự tìm cấu hình máy hoặc ghi tệp nguồn.</summary>
Public NotInheritable Class clsRCB_ProjectStore
    Public Const Project_File_Extension As String = ".rcb26"

    ''' <summary>Đọc dự án phiên bản 1, kiểm tra cấu trúc và phục hồi profile bằng thuật toán hiện có; chỉ trả ứng viên hoàn chỉnh khi thành công.</summary>
    Public Shared Function Try_Load(filename As String, ByRef project As cSTR_Project, ByRef msg_error As List(Of String)) As Boolean
        If msg_error Is Nothing Then msg_error = New List(Of String)()
        msg_error.Clear()
        project = Nothing
        Try
            If String.IsNullOrWhiteSpace(filename) OrElse Not File.Exists(filename) Then
                msg_error.Add("Không tìm thấy tệp dự án RCB.")
                Return False
            End If
            Dim json = File.ReadAllText(filename, Encoding.UTF8)
            Dim token = JObject.Parse(json)
            If Not TypeOf token("Floors") Is JArray Then
                msg_error.Add("Tệp không có danh sách tầng của dự án RCB.")
                Return False
            End If
            Dim candidate = JSON_Convert_StringToClass(Of cSTR_Project)(json)
            If token("ProjectId") Is Nothing Then candidate.ProjectId = Nothing
            If Not Validate_Project(candidate, msg_error) Then Return False
            Restore_Project_Profiles(candidate, token)
            project = candidate
            Return True
        Catch ex As Exception
            msg_error.Add("Không đọc được dự án RCB: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Kiểm tra phiên bản, tầng, dầm và định danh theo cùng quy tắc lưu/mở hiện có của ứng dụng WPF.</summary>
    Public Shared Function Validate_Project(project As cSTR_Project, msg_error As List(Of String)) As Boolean
        If msg_error Is Nothing Then msg_error = New List(Of String)()
        msg_error.Clear()
        If project Is Nothing OrElse project.Floors Is Nothing Then
            msg_error.Add("Dự án dầm chưa có danh sách tầng hợp lệ.")
            Return False
        End If
        If project.Version <> 1 Then
            msg_error.Add("Phiên bản dữ liệu dự án dầm chưa được hỗ trợ.")
            Return False
        End If
        If project.TitleBlock IsNot Nothing Then
            Dim titleErrors As New List(Of String)()
            If Not molFunc_RCB_TitleBlock.Validate_Title_Block(project.TitleBlock, titleErrors) Then
                msg_error.AddRange(titleErrors)
            End If
        End If
        Dim floorIds As New HashSet(Of Integer)()
        Dim floorNames As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each floor In project.Floors
            If floor Is Nothing Then
                msg_error.Add("Dự án có tầng chưa có dữ liệu.")
                Continue For
            End If
            If floor.id <= 0 OrElse Not floorIds.Add(floor.id) Then
                msg_error.Add("Mã tầng phải lớn hơn 0 và không được trùng.")
            End If
            If String.IsNullOrWhiteSpace(floor.Name) OrElse Not floorNames.Add(floor.Name.Trim()) Then
                msg_error.Add("Tên tầng không được trống hoặc trùng nhau.")
            End If
            If floor.Beams Is Nothing Then
                msg_error.Add("Tầng '" & floor.Name & "' chưa có danh sách dầm hợp lệ.")
                Continue For
            End If
            Dim beamIds As New HashSet(Of Integer)()
            Dim beamNames As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            For Each beam In floor.Beams
                If beam Is Nothing Then
                    msg_error.Add("Tầng '" & floor.Name & "' có dầm chưa có dữ liệu.")
                    Continue For
                End If
                If beam.id <= 0 OrElse Not beamIds.Add(beam.id) Then
                    msg_error.Add("Mã dầm trong tầng '" & floor.Name & "' phải lớn hơn 0 và không được trùng.")
                End If
                If String.IsNullOrWhiteSpace(beam.Name) OrElse Not beamNames.Add(beam.Name.Trim()) Then
                    msg_error.Add("Tên dầm trong tầng '" & floor.Name & "' không được trống hoặc trùng nhau.")
                End If
                If beam.Quantity <= 0 Then
                    msg_error.Add("Số lượng dầm '" & beam.Name & "' phải lớn hơn 0.")
                End If
                If beam.SplitSpaceScales IsNot Nothing AndAlso beam.SplitSpaceScales.Any(Function(item) item.Key < 0 OrElse item.Value <= 0) Then
                    msg_error.Add("Tỷ lệ không gian vẽ của dầm '" & beam.Name & "' không hợp lệ.")
                End If

                If beam.Model Is Nothing AndAlso beam.RBSInput Is Nothing Then
                    msg_error.Add("Dầm '" & beam.Name & "' chưa có mô hình hình học và cốt thép.")
                End If
                If beam.RBSInput IsNot Nothing Then
                    Dim input = beam.RBSInput
                    If beam.Model IsNot Nothing OrElse input.Section Is Nothing OrElse input.Length <= 0 OrElse input.SectionCount < 1 OrElse input.SectionCount > 2 Then
                        msg_error.Add("Dữ liệu mặt cắt của dầm '" & beam.Name & "' không hợp lệ.")
                    ElseIf input.Section.B <= 0 OrElse input.Section.H <= 0 Then
                        msg_error.Add("Kích thước mặt cắt của dầm '" & beam.Name & "' phải lớn hơn 0.")
                    End If
                End If
            Next
        Next
        Return msg_error.Count = 0
    End Function

    ''' <summary>Phục hồi danh sách profile theo vị trí tầng/dầm trong JSON, giữ tương thích dữ liệu Type1 cũ.</summary>
    Friend Shared Sub Restore_Project_Profiles(project As cSTR_Project, token As JToken)
        If project Is Nothing OrElse project.Floors Is Nothing Then
            Return
        End If
        Dim floorTokens = TryCast(token("Floors"), JArray)
        If floorTokens Is Nothing Then
            Return
        End If
        For floorIndex = 0 To Math.Min(project.Floors.Count, floorTokens.Count) - 1
            Dim floor = project.Floors(floorIndex)
            Dim floorToken = floorTokens(floorIndex)
            If floor Is Nothing OrElse floor.Beams Is Nothing OrElse floorToken.Type <> JTokenType.Object Then
                Continue For
            End If
            Dim beamTokens = TryCast(floorToken("Beams"), JArray)
            If beamTokens Is Nothing Then
                Continue For
            End If
            For beamIndex = 0 To Math.Min(floor.Beams.Count, beamTokens.Count) - 1
                Dim beam = floor.Beams(beamIndex)
                Dim beamToken = beamTokens(beamIndex)
                If beam IsNot Nothing AndAlso beamToken.Type = JTokenType.Object Then
                    clsRCB_Project.Restore_Profiles(beam.Model, beamToken("Model"))
                End If
            Next
        Next
    End Sub
End Class

