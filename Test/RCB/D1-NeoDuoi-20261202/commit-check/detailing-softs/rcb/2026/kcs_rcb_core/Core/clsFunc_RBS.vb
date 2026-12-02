Imports kcs_common.clsFunc_JSON
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Điểm gọi dựng mặt cắt RBS độc lập từ dữ liệu và mẫu ghi chú truyền vào, dùng chung thuật toán mặt cắt hiện có.</summary>
Public Class clsFunc_RBS
    ''' <summary>Quy đổi tỷ lệ mặt cắt ngang sang hệ số hình học theo RCB_NET: 25 là 1, 50 là 2; DIM dùng nghịch đảo hệ số để giữ số đo thật.</summary>
    Public Shared Function Get_Section_Scale_Factor(drawScale As Integer) As Decimal
        Return CDec(drawScale) / clsFunc_RCB.ReferenceDrawingScale
    End Function

    ''' <summary>Dựng riêng mặt cắt cho preview dự án và trả dữ liệu CTK cho bảng thống kê riêng; tên và số lượng lấy từ wrapper, dữ liệu nguồn không đổi.</summary>
    Public Shared Function Try_Render_Record(beam As cSTR_Beam, notes As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RCB_RenderResult, msg_error As List(Of String)) As Boolean
        Return Try_Render_Record_Ex_Capture(beam, notes, result, msg_error, Nothing)
    End Function

    ''' <summary>Dựng mặt cắt của dầm Main và chuyển phần hình khi lỗi sang kênh riêng cho preview.</summary>
    Friend Shared Function Try_Render_Record_Ex_Capture(beam As cSTR_Beam, notes As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RCB_RenderResult, msg_error As List(Of String), captureDiagnostic As Action(Of KCS_DrawingObjectData)) As Boolean
        msg_error.Clear()
        result = Nothing
        If beam Is Nothing OrElse beam.RBSInput Is Nothing Then
            msg_error.Add("Chưa có dữ liệu dầm mặt cắt.")
            Return False
        End If
        Dim input = JSON_Make_Copy(beam.RBSInput)
        input.Label = beam.Name
        input.Quantity = beam.Quantity
        Dim rendered As cSTR_RBS_RenderResult = Nothing
        If Not Try_Render_Ex_Capture(input, notes, rendered, msg_error, Nothing, captureDiagnostic) Then Return False
        result = New cSTR_RCB_RenderResult With {.Drawing = rendered.Drawing, .PreviewDrawing = rendered.PreviewDrawing, .Bounds = rendered.Bounds, .RBSSchedule = rendered.ScheduleRows}
        Return True
    End Function

    ''' <summary>Dựng mặt cắt theo mm trên bản sao, trả lỗi qua danh sách và khôi phục ngữ cảnh RCB/RBS kể cả khi dựng thất bại.</summary>
    Public Shared Function Try_Render(input As cSTR_RBS_Section_Info, noteSettings As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RBS_RenderResult, ByRef msg_error As List(Of String), Optional commonConfig As String = Nothing) As Boolean
        Return Try_Render_Ex_Capture(input, noteSettings, result, msg_error, commonConfig, Nothing)
    End Function

    ''' <summary>Dựng mặt cắt với lựa chọn bố trí ghi chú của phiên CAD.</summary>
    Public Shared Function Try_Render(input As cSTR_RBS_Section_Info, noteSettings As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RBS_RenderResult, ByRef msg_error As List(Of String), commonConfig As String, useCompactSectionNotes As Boolean) As Boolean
        Return Try_Render_Ex_Capture(input, noteSettings, result, msg_error, commonConfig, Nothing, useCompactSectionNotes)
    End Function

    ''' <summary>Giữ kết quả hợp lệ riêng với phần hình chẩn đoán do chính renderer RBS trả về khi gặp lỗi.</summary>
    Friend Shared Function Try_Render_Ex_Capture(input As cSTR_RBS_Section_Info, noteSettings As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RBS_RenderResult, ByRef msg_error As List(Of String), commonConfig As String, captureDiagnostic As Action(Of KCS_DrawingObjectData), Optional useCompactSectionNotes As Boolean? = Nothing) As Boolean
        If msg_error Is Nothing Then msg_error = New List(Of String)()
        msg_error.Clear()
        result = Nothing
        If input Is Nothing Then msg_error.Add("Chưa có dữ liệu mặt cắt RBS.")
        If noteSettings Is Nothing Then msg_error.Add("Chưa có thiết lập ghi chú mặt cắt.")
        If msg_error.Count > 0 Then Return False
        SyncLock clsFunc_RCB.Render_Lock
            Try
                Dim settings As New cSTR_Config_Settings()
                settings.Set_Default()
                settings.Misc = If(SYS_Config_Settings?.Misc, settings.Misc)
                If useCompactSectionNotes.HasValue Then
                    settings.Misc = JSON_Make_Copy(settings.Misc)
                    settings.Misc.UseCompactRBSSectionNotes = useCompactSectionNotes.Value
                End If
                Using context As New clsRCB_RenderContext(settings, noteSettings, commonConfig)
                    Dim candidate = JSON_Make_Copy(input)
                    If candidate Is Nothing OrElse candidate.Section Is Nothing Then
                        msg_error.Add("Không sao chép được dữ liệu tiết diện RBS.")
                        Return False
                    End If
                    candidate.ScaleFactor = Get_Section_Scale_Factor(candidate.DrawingConfig.DrawScale)
                    molSYS_VAR_RBS.SYS_RBS_Section_Info = candidate
                    Dim placements As Dictionary(Of Integer, cSTR_RBS_NotePlacement) = Nothing
                    Dim profileName As String = Nothing
                    If clsRBS_NoteSettingsStore.TryGetPlacementsForSection(clsFunc_RCB.Current_Note_Settings, candidate.Section.B, candidate.Section.H, placements, profileName) Then
                        molSYS_VAR_RBS.SYS_RBS_Note_Placements = placements
                    End If
                    Dim numberedSections As List(Of cSTR_RBS_Section_Info) = Nothing
                    Dim drawing = molFunc_RBS.RCB_Draw_Section_Ex_Beam(0D, 0D, numberedSections, captureDiagnostic)
                    msg_error.AddRange(molSYS_VAR_RBS.msg_error)
                    If msg_error.Count > 0 Then Return False
                    Dim schedule As List(Of kcs_common.KCS_CTK_FileService.cSTR_CTK_Info) = Nothing
                    If Not clsRBS_RebarSchedule.Try_Collect(numberedSections, schedule, msg_error) Then
                        If captureDiagnostic IsNot Nothing Then captureDiagnostic(drawing)
                        Return False
                    End If
                    Dim preview = clsRCB_DrawingXData.Create_Preview_Drawing(drawing)
                    result = New cSTR_RBS_RenderResult With {
                        .Drawing = drawing, .PreviewDrawing = preview, .ScheduleRows = schedule,
                        .Bounds = clsRCB_FloorRenderer.Get_Preview_Bounds(preview)}
                    Return True
                End Using
            Catch ex As Exception
                msg_error.Add("Không dựng được mặt cắt RBS: " & ex.Message)
                Return False
            End Try
        End SyncLock
    End Function

    ''' <summary>Dựng sheet minh họa cục bộ có bảng CTK primitive bên trái bằng renderer chung RCB; ODA dùng Try_Render và Draw_CTK của host khi chèn KSD, không xuất bảng này.</summary>
    Public Shared Function Try_Render_Sheet(input As cSTR_RBS_Section_Info, noteSettings As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RBS_RenderResult, ByRef msg_error As List(Of String), Optional commonConfig As String = Nothing) As Boolean
        If msg_error Is Nothing Then msg_error = New List(Of String)()
        msg_error.Clear()
        result = Nothing
        SyncLock clsFunc_RCB.Render_Lock
            Try
                Dim settings As New cSTR_Config_Settings()
                settings.Set_Default()
                settings.Misc = If(SYS_Config_Settings?.Misc, settings.Misc)
                If input IsNot Nothing AndAlso input.DrawingConfig IsNot Nothing Then settings.DrawScale = input.DrawingConfig.DrawScale
                Using context As New clsRCB_RenderContext(settings, noteSettings, commonConfig)
                    Dim candidate As cSTR_RBS_RenderResult = Nothing
                    If Not Try_Render(input, noteSettings, candidate, msg_error, commonConfig) Then Return False
                    Dim source As New cSTR_RCB_RenderResult With {.RBSSchedule = candidate.ScheduleRows}
                    clsRCB_RebarSchedule.Append_To_Sheet(candidate.Drawing, source, input.Label, input.Quantity, settings)
                    candidate.PreviewDrawing = clsRCB_DrawingXData.Create_Preview_Drawing(candidate.Drawing)
                    candidate.Bounds = clsRCB_FloorRenderer.Get_Preview_Bounds(candidate.PreviewDrawing)
                    result = candidate
                    Return True
                End Using
            Catch ex As Exception
                msg_error.Add("Không dựng được mặt cắt và thống kê RBS: " & ex.Message)
                Return False
            End Try
        End SyncLock
    End Function
End Class
