Imports System.Globalization
Imports System.Windows
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Public NotInheritable Class clsRCB_DesignerRender
    ''' <summary>Xếp bản sao mặt cắt và joint của Designer theo thứ tự nguồn, cách đều theo bounds thật, cùng mép trên và tâm hàng tại X=0; chỉ tịnh tiến từng cụm.</summary>
    Friend Shared Sub Arrange_Section_Preview(drawing As KCS_DrawingObjectData, drawScale As Integer)
        If drawing Is Nothing OrElse drawing.Count = 0 Then Return
        Dim groups = drawing.GroupBy(Function(item) item.xdata.Split("|"c)(0))
        Dim layouts As New List(Of (Drawing As KCS_DrawingObjectData, Bounds As Rect))()
        For Each group In groups
            Dim groupDrawing As New KCS_DrawingObjectData()
            groupDrawing.AddRange(group)
            Dim bounds = clsRCB_FloorRenderer.Get_Preview_Bounds(groupDrawing)
            If bounds.IsEmpty Then Continue For
            layouts.Add((groupDrawing, bounds))
        Next
        If layouts.Count = 0 Then Return

        Dim gap = CDbl(4D * Get_TextHeight(drawScale))
        Dim rowWidth = layouts.Sum(Function(layout) layout.Bounds.Width) + gap * (layouts.Count - 1)
        Dim nextX = -rowWidth / 2D
        For Each layout In layouts
            'Tọa độ bản vẽ hướng Y lên trên nên mép trên là Bounds.Bottom.
            Dim offset As New cSTR_Point(CDec(nextX - layout.Bounds.Left), -CDec(layout.Bounds.Bottom))
            clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(layout.Drawing, offset)
            nextX += layout.Bounds.Width + gap
        Next
    End Sub

    ''' <summary>
    ''' Nạp mẫu ghi chú của editor rồi gọi Try_Render_Beam; nhận cache chiều dài/số hiệu cho bản nháp, không thay cấu tạo hoặc tọa độ model.
    ''' </summary>
    Public Shared Function Try_RCB_Render(input As cSTR_RCB_INFO, ByRef result As KCS_DrawingObjectData, ByRef msg_error As List(Of String)) As Boolean
        Return Try_RCB_Render_Ex_Cached(input, result, msg_error, Nothing)
    End Function

    ''' <summary>Dựng bản nháp với cache thuộc riêng Designer; vẫn kiểm tra và tính lại các phần phụ thuộc thép hoặc cấu hình đã đổi.</summary>
    Friend Shared Function Try_RCB_Render_Ex_Cached(input As cSTR_RCB_INFO, ByRef result As KCS_DrawingObjectData, ByRef msg_error As List(Of String), cache As clsRCB_DesignerCache) As Boolean
        Return Try_RCB_Render_Ex_Capture(input, result, msg_error, cache, Nothing)
    End Function

    ''' <summary>Dựng bản nháp bằng cùng cache và chuyển riêng phần hình bị từ chối tới View yêu cầu chẩn đoán.</summary>
    Friend Shared Function Try_RCB_Render_Ex_Capture(input As cSTR_RCB_INFO, ByRef result As KCS_DrawingObjectData, ByRef msg_error As List(Of String), cache As clsRCB_DesignerCache, captureDiagnostic As Action(Of KCS_DrawingObjectData)) As Boolean
        result = New KCS_DrawingObjectData()
        Dim rendered As cSTR_RCB_RenderResult = Nothing
        If Not Try_RCB_Render_Ex_Snapshot(input, SYS_Config_Settings, rendered, msg_error, cache, captureDiagnostic) Then Return False
        Try
            Apply_Rendered_Result(input, rendered)
            result = rendered.Drawing
            Return True
        Catch ex As Exception
            msg_error.Add("Không dựng được bản vẽ dầm: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Dựng qua pipeline và cache Designer; geometryOnly chỉ lấy bê tông/trục/gối và DIM hình học cho nhận diện mặt bằng. Mặc định vẫn dựng đầy đủ thép/mặt cắt.</summary>
    ''' <param name="discardedJoinIds">Chỉ truyền khi sửa Dx: thu ID cặp nối mất điều kiện trên bản sao render; caller chỉ nhận danh sách sau khi dựng thành công. Nothing giữ kiểm tra nối nghiêm ngặt.</param>
    Friend Shared Function Try_RCB_Render_Ex_Snapshot(input As cSTR_RCB_INFO, settings As cSTR_Config_Settings, ByRef rendered As cSTR_RCB_RenderResult, ByRef msg_error As List(Of String), cache As clsRCB_DesignerCache, Optional captureDiagnostic As Action(Of KCS_DrawingObjectData) = Nothing, Optional geometryOnly As Boolean = False, Optional discardedJoinIds As ISet(Of Integer) = Nothing) As Boolean
        If msg_error Is Nothing Then msg_error = New List(Of String)()
        msg_error.Clear()
        rendered = Nothing
        Try
            SyncLock clsFunc_RCB.Render_Lock
                Dim noteSettings = clsFunc_RCB.Current_Note_Settings
                If noteSettings Is Nothing Then noteSettings = RCB_Render_Ex_Load_Note_Settings()
                Return clsFunc_RCB.Try_Render_Beam_Ex_Capture(input, settings, noteSettings, rendered, msg_error, Nothing, cache, False, captureDiagnostic, geometryOnly, discardedJoinIds)
            End SyncLock
        Catch ex As Exception
            msg_error.Add("Không dựng được bản vẽ dầm: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Bổ sung thép chủ và đai mặc định còn thiếu trước khi dựng bản nháp hoặc ứng viên hình học Designer.</summary>
    Friend Shared Function Try_Prepare_Model(model As cSTR_RCB_INFO, ByRef msg_error As List(Of String)) As Boolean
        clsRCB_BarSelection.Ensure_Main_Bars(model, True)
        If clsRCB_StirrupLayout.TryEnsureDefaultStirrups(model, msg_error) Then Return True
        If msg_error.Count = 0 Then msg_error.Add("Không tự động bố trí được cốt đai cho dầm.")
        Return False
    End Function

    ''' <summary>Nhận cùng kết quả đã dựng vào bản nháp và bộ đệm module, dùng chung cho render mới và snapshot lúc mở dự án; không đổi cấu tạo hoặc điểm thép.</summary>
    Friend Shared Sub Apply_Rendered_Result(input As cSTR_RCB_INFO, rendered As cSTR_RCB_RenderResult)
        molRender.Data_Object = rendered.Drawing
        molRender.Section_Data_Object = rendered.Sections
        molRender.List_Region_Beam = rendered.BeamRegions
        molRender.List_Region_Support = rendered.SupportRegions
        molRender.List_Segment_Top = rendered.TopSegments
        molRender.List_Segment_Bottom = rendered.BottomSegments
        molRender.List_Beam_Rebar_Rendered = rendered.RenderedBars
        molRender.TextHeight_MID = Get_TextHeight(clsFunc_RCB.Get_Draw_Scale(input, SYS_Config_Settings))
        If input.Design.Count <> rendered.RenderedModel.Design.Count Then input.Design = rendered.RenderedModel.Design
        If Not input.IsFoundationBeam Then
            For Each bar In input.Design
                Dim cached = rendered.RenderedModel.Design.First(Function(item) item.id = bar.id)
                bar.Length_ORG = cached.Length_ORG
                bar.Length_CutRebar = cached.Length_CutRebar
            Next
        End If
        input.RenderMarks = rendered.RenderMarks
    End Sub

    ''' <summary>
    ''' Đọc cấu hình vị trí ghi chú mặt cắt đã lưu; báo ngoại lệ nếu tệp thiết lập không thể đọc hoặc không hợp lệ.
    ''' </summary>
    Private Shared Function RCB_Render_Ex_Load_Note_Settings() As cSTR_RBS_NoteSettingsFile
        Dim settings As cSTR_RBS_NoteSettingsFile = Nothing
        Dim errorMessage As String = String.Empty
        Dim filePath As String = clsRBS_NoteSettingsStore.GetFilePath()
        If Not clsRBS_NoteSettingsStore.TryLoad(filePath, settings, errorMessage) Then
            Throw New InvalidOperationException(errorMessage)
        End If
        Return settings
    End Function

End Class
