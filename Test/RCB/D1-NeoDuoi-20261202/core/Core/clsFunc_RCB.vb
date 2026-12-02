Imports System.Globalization
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Kiểm tra và dựng bản vẽ RCB từ dữ liệu độc lập; các hàm công khai nhận thiết lập tường minh và không đọc cấu hình máy.</summary>
Public Class clsFunc_RCB
    ''' <summary>Mẫu số gốc của hình dầm full và mặt cắt ở kích thước mô hình 1:1.</summary>
    Friend Const ReferenceDrawingScale As Integer = 25

    ''' <summary>Tuần tự hóa các lượt dựng dùng bộ renderer kế thừa có trạng thái module.</summary>
    Friend Shared ReadOnly Render_Lock As New Object()

    ''' <summary>Bản sao thiết lập ghi chú mặt cắt của lượt dựng hiện hành; chỉ tồn tại trong ngữ cảnh render.</summary>
    Friend Shared Current_Note_Settings As cSTR_RBS_NoteSettingsFile

    ''' <summary>Lấy tỷ lệ mặt đứng riêng nếu có, còn lại dùng mặc định chung; không thay model hoặc thiết lập.</summary>
    Public Shared Function Get_Draw_Scale(model As cSTR_RCB_INFO, settings As cSTR_Config_Settings) As Integer
        If model IsNot Nothing AndAlso model.DrawingScaleOverride.HasValue Then Return model.DrawingScaleOverride.Value
        Return settings.DrawScale
    End Function

    ''' <summary>Lấy tỷ lệ mặt đứng hoặc mặt cắt trên bản vẽ Main trước khi chia theo khung.</summary>
    Friend Shared Function Get_Sheet_View_Scale(model As cSTR_RCB_INFO, settings As cSTR_Config_Settings, isSection As Boolean, Optional frameScale As Integer = 0) As Integer
        Dim viewScale = model.DrawingScaleOverride
        If isSection Then viewScale = model.SectionDrawingScaleOverride
        If viewScale.HasValue Then Return viewScale.Value
        If frameScale > 0 Then Return frameScale
        If settings.SplitDrawing IsNot Nothing AndAlso settings.SplitDrawing.Scale > 0 Then
            Return settings.SplitDrawing.Get_Drawing_Space_Scale(settings.DrawScale)
        End If
        If isSection Then Return settings.SectionDrawScale
        Return settings.DrawScale
    End Function

    ''' <summary>Áp dụng mặc định tách thép cho dầm chưa chọn cách thể hiện thủ công, khi tạo dầm ở ngưỡng trở lên hoặc tăng mẫu số tỷ lệ từ dưới ngưỡng đến ngưỡng trở lên.</summary>
    Public Shared Sub Apply_Detached_Bars_Default(model As cSTR_RCB_INFO, settings As cSTR_Config_Settings, Optional previousScale As Integer? = Nothing)
        If model Is Nothing OrElse model.LongitudinalPresentationIsManual Then Return
        Dim scaleThreshold As Integer = settings.DetachedLongitudinalBarsScale
        If Not settings.UseDetachedLongitudinalBarsDefault OrElse previousScale.GetValueOrDefault() >= scaleThreshold Then Return
        If Get_Draw_Scale(model, settings) >= scaleThreshold Then model.ShowDetachedLongitudinalBars = True
    End Sub

    ''' <summary>Dựng mặt đứng và mặt cắt từ bản sao model, thiết lập RCB và mẫu ghi chú; trả dữ liệu DrawingVisual theo mm, không thay đầu vào hoặc trạng thái lượt trước.</summary>
    ''' <param name="commonConfig">Chuỗi cấu hình KCS xuất bởi API chung; Nothing giữ môi trường đồ họa hiện hành. Cấu hình tạm luôn được khôi phục.</param>
    Public Shared Function Try_Render_Beam(input As cSTR_RCB_INFO, settings As cSTR_Config_Settings, noteSettings As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RCB_RenderResult, ByRef msg_error As List(Of String), Optional commonConfig As String = Nothing) As Boolean
        Return Try_Render_Beam_Ex_Render(input, settings, noteSettings, result, msg_error, commonConfig, Nothing, True)
    End Function

    ''' <summary>Dựng bằng cùng lõi; Designer giữ cache riêng và không tạo thêm preview/bounds mà View sẽ dựng lại.</summary>
    Friend Shared Function Try_Render_Beam_Ex_Render(input As cSTR_RCB_INFO, settings As cSTR_Config_Settings, noteSettings As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RCB_RenderResult, ByRef msg_error As List(Of String), commonConfig As String, cache As clsRCB_DesignerCache, preparePreview As Boolean) As Boolean
        Return Try_Render_Beam_Ex_Capture(input, settings, noteSettings, result, msg_error, commonConfig, cache, preparePreview, Nothing)
    End Function

    ''' <summary>Dựng bằng cùng pipeline, cho phép caller preview nhận hình đã dựng tới bước lỗi trước khi ngữ cảnh tạm được phục hồi.</summary>
    ''' <param name="discardedJoinIds">Danh sách nhận ID nối bị loại trên bản sao khi sửa Dx; Nothing giữ chế độ dựng thông thường, không tự bỏ cặp nối.</param>
    Friend Shared Function Try_Render_Beam_Ex_Capture(input As cSTR_RCB_INFO, settings As cSTR_Config_Settings, noteSettings As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RCB_RenderResult, ByRef msg_error As List(Of String), commonConfig As String, cache As clsRCB_DesignerCache, preparePreview As Boolean, captureDiagnostic As Action(Of KCS_DrawingObjectData), Optional geometryOnly As Boolean = False, Optional discardedJoinIds As ISet(Of Integer) = Nothing) As Boolean
        If msg_error Is Nothing Then msg_error = New List(Of String)()
        msg_error.Clear()
        result = Nothing
        If input Is Nothing Then msg_error.Add("Chưa có dữ liệu dầm để dựng bản vẽ.")
        If settings Is Nothing Then msg_error.Add("Chưa có thiết lập dựng bản vẽ RCB.")
        If settings IsNot Nothing AndAlso settings.DrawScale <= 0 Then msg_error.Add("Tỷ lệ bản vẽ RCB phải lớn hơn 0.")
        If noteSettings Is Nothing Then msg_error.Add("Chưa có thiết lập ghi chú mặt cắt.")
        If msg_error.Count > 0 Then Return False
        SyncLock Render_Lock
            Try
                Using context As New clsRCB_RenderContext(settings, noteSettings, commonConfig)
                    Dim candidate As cSTR_RCB_INFO = clsRCB_Project.Clone_Model(input)
                    If candidate Is Nothing Then
                        msg_error.Add("Không sao chép được dữ liệu dầm để dựng bản vẽ.")
                        Return False
                    End If
                    Dim drawing As KCS_DrawingObjectData = Nothing
                    Dim renderMessages As List(Of String) = Nothing
                    If Not Try_RCB_Render(candidate, drawing, renderMessages, cache, captureDiagnostic, geometryOnly:=geometryOnly, discardedJoinIds:=discardedJoinIds) Then
                        msg_error.AddRange(renderMessages)
                        Return False
                    End If
                    Dim preview As KCS_DrawingObjectData = Nothing
                    Dim sectionPreview As KCS_DrawingObjectData = Nothing
                    Dim bounds As System.Windows.Rect = System.Windows.Rect.Empty
                    If preparePreview Then
                        preview = clsRCB_DrawingXData.Create_Preview_Drawing(drawing)
                        sectionPreview = clsRCB_DrawingXData.Create_Preview_Drawing(molRender.Section_Data_Object)
                        bounds = clsRCB_FloorRenderer.Get_Preview_Bounds(preview)
                        Dim sectionBounds As System.Windows.Rect = clsRCB_FloorRenderer.Get_Preview_Bounds(sectionPreview)
                        If Not sectionBounds.IsEmpty Then bounds.Union(sectionBounds)
                    End If
                    result = New cSTR_RCB_RenderResult With {
                        .Drawing = drawing, .Sections = molRender.Section_Data_Object,
                        .PreviewDrawing = preview, .SectionPreviewDrawing = sectionPreview,
                        .RenderedBars = molRender.List_Beam_Rebar_Rendered,
                        .BeamRegions = molRender.List_Region_Beam, .SupportRegions = molRender.List_Region_Support,
                        .TopSegments = molRender.List_Segment_Top, .BottomSegments = molRender.List_Segment_Bottom,
                        .RenderMarks = candidate.RenderMarks, .RenderedModel = candidate, .Bounds = bounds}
                    Return True
                End Using
            Catch ex As Exception
                msg_error.Add("Không dựng được bản vẽ dầm: " & ex.Message)
                result = Nothing
                Return False
            End Try
        End SyncLock
    End Function

    ''' <summary>Ghép bản vẽ tầng theo bố cục hiện có, báo tiến trình từng dầm nếu caller yêu cầu; không thêm làn chọn/đường chuẩn preview hoặc sửa tầng nguồn.</summary>
    Public Shared Function Try_Render_Floor(floor As cSTR_Floor, settings As cSTR_Config_Settings, noteSettings As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RCB_RenderResult, ByRef msg_error As List(Of String), Optional commonConfig As String = Nothing, Optional progressCallback As Action(Of String, Integer, Integer) = Nothing) As Boolean
        If msg_error Is Nothing Then msg_error = New List(Of String)()
        msg_error.Clear()
        result = Nothing
        If floor Is Nothing Then msg_error.Add("Chưa có dữ liệu tầng để dựng bản vẽ.")
        If settings Is Nothing Then msg_error.Add("Chưa có thiết lập dựng bản vẽ RCB.")
        If settings IsNot Nothing AndAlso settings.DrawScale <= 0 Then msg_error.Add("Tỷ lệ bản vẽ RCB phải lớn hơn 0.")
        If noteSettings Is Nothing Then msg_error.Add("Chưa có thiết lập ghi chú mặt cắt.")
        If msg_error.Count > 0 Then Return False
        SyncLock Render_Lock
            Try
                Using context As New clsRCB_RenderContext(settings, noteSettings, commonConfig)
                    Dim candidate As KCS_DrawingObjectData = Nothing
                    If Not clsRCB_FloorRenderer.Try_Render(floor, candidate, msg_error, progressCallback) Then Return False
                    Dim preview = clsRCB_DrawingXData.Create_Preview_Drawing(candidate)
                    result = New cSTR_RCB_RenderResult With {
                        .Drawing = candidate, .PreviewDrawing = preview,
                        .Bounds = clsRCB_FloorRenderer.Get_Preview_Bounds(preview)}
                    Return True
                End Using
            Catch ex As Exception
                msg_error.Add("Không dựng được bản vẽ tầng: " & ex.Message)
                Return False
            End Try
        End SyncLock
    End Function

    ''' <summary>Dựng trọn một bản vẽ dầm độc lập bằng bố cục đang dùng cho tầng: tiêu đề, mặt đứng và mặt cắt, không thêm khung/làn chọn preview.</summary>
    Public Shared Function Try_Render_Beam_Sheet(beam As cSTR_Beam, settings As cSTR_Config_Settings, noteSettings As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RCB_RenderResult, ByRef msg_error As List(Of String), Optional commonConfig As String = Nothing) As Boolean
        Return Try_Render_Beam_Sheet_Ex_Render(beam, settings, noteSettings, result, msg_error, commonConfig, True)
    End Function

    ''' <summary>Dựng riêng hình dọc cùng tên dầm, DIM và ghi chú để chia; không ghép hàng mặt cắt vào drawing hoặc bounds.</summary>
    Public Shared Function Try_Render_Beam_Elevation(beam As cSTR_Beam, settings As cSTR_Config_Settings, noteSettings As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RCB_RenderResult, ByRef msg_error As List(Of String), Optional commonConfig As String = Nothing) As Boolean
        Return Try_Render_Beam_Sheet_Ex_Render(beam, settings, noteSettings, result, msg_error, commonConfig, False)
    End Function

    ''' <summary>Dựng nguồn chia dầm trong một ngữ cảnh: hình dọc có tên, mặt cắt primitive riêng và nhóm/vị trí X gốc; không ghép mặt cắt vào bounds hình dọc.</summary>
    Public Shared Function Try_Render_Beam_Split(beam As cSTR_Beam, settings As cSTR_Config_Settings, noteSettings As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RCB_RenderResult, ByRef msg_error As List(Of String), Optional commonConfig As String = Nothing) As Boolean
        Return Try_Render_Beam_Sheet_Ex_Render(beam, settings, noteSettings, result, msg_error, commonConfig, False, True)
    End Function

    ''' <summary>Dựng hình học và chữ theo quy ước in của mặt đứng và mặt cắt đặt trong khung.</summary>
    Friend Shared Function Try_Render_Framed_Beam(beam As cSTR_Beam, settings As cSTR_Config_Settings, noteSettings As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RCB_RenderResult, ByRef msg_error As List(Of String)) As Boolean
        Return Try_Render_Beam_Sheet_Ex_Render(beam, settings, noteSettings, result, msg_error, Nothing, includeSections:=False, captureSections:=True, framedDrawing:=True)
    End Function

    ''' <summary>Dùng chung ngữ cảnh dựng an toàn cho sheet, hình dọc và nguồn chia; có thể trả nhóm mặt cắt riêng mà không ghép vào bounds hình dọc.</summary>
    Private Shared Function Try_Render_Beam_Sheet_Ex_Render(beam As cSTR_Beam, settings As cSTR_Config_Settings, noteSettings As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RCB_RenderResult, ByRef msg_error As List(Of String), commonConfig As String, includeSections As Boolean, Optional captureSections As Boolean = False, Optional framedDrawing As Boolean = False) As Boolean
        If msg_error Is Nothing Then msg_error = New List(Of String)()
        msg_error.Clear()
        result = Nothing
        If beam Is Nothing OrElse (beam.Model Is Nothing AndAlso beam.RBSInput Is Nothing) Then msg_error.Add("Chưa có dữ liệu dầm để vẽ.")
        If settings Is Nothing OrElse settings.DrawScale <= 0 Then msg_error.Add("Thiết lập tỷ lệ bản vẽ không hợp lệ.")
        If noteSettings Is Nothing Then msg_error.Add("Chưa có thiết lập mặt cắt.")
        If msg_error.Count > 0 Then Return False
        SyncLock Render_Lock
            Try
                Using context As New clsRCB_RenderContext(settings, noteSettings, commonConfig, framedDrawing:=framedDrawing)
                    Dim entry As cSTR_RCB_RenderResult = Nothing
                    Dim textHeight = Get_TextHeight(settings.DrawScale)
                    If Not clsRCB_FloorRenderer.Try_Render_Ex_Draw_Beam(beam, textHeight, entry, msg_error, includeSections, useLocalLowerOrigins:=Not includeSections) Then Return False
                    If framedDrawing Then clsRCB_DimensionLayout.Set_Framed_Text_Height(entry.Drawing)
                    clsRCB_DrawingXData.Set_Beam_Owner(entry.Drawing, beam.id, beam.Name, renderOrigin:=New cSTR_Point(0, 0))
                    entry.PreviewDrawing = clsRCB_DrawingXData.Create_Preview_Drawing(entry.Drawing)
                    If captureSections Then
                        Dim sectionMessages As List(Of String) = Nothing
                        entry.SectionGroups = clsRCB_SectionLayout.Collect(entry.RenderedModel, entry.RenderedBars, entry.BeamRegions, sectionMessages)
                        If sectionMessages.Count > 0 Then
                            msg_error.AddRange(sectionMessages)
                            Return False
                        End If
                        entry.Sections = clsRCB_DrawingXData.Copy_Drawing(molRender.Section_Data_Object)
                        If framedDrawing Then clsRCB_DimensionLayout.Set_Framed_Text_Height(entry.Sections)
                        For Each group In entry.SectionGroups
                            Dim identity = "RCB_SECTION_" & group.Id.ToString(CultureInfo.InvariantCulture)
                            Dim groupDrawing As New KCS_DrawingObjectData()
                            groupDrawing.AddRange(entry.Sections.Where(Function(item) item.xdata = identity))
                            If groupDrawing.Count = 0 Then
                                msg_error.Add("Không tìm thấy hình mặt cắt " & group.Id.ToString() & " của dầm " & beam.Name & ".")
                                Return False
                            End If
                            Dim primitives = clsRCB_DrawingXData.Create_Preview_Drawing(groupDrawing)
                            For Each item In primitives
                                item.xdata = identity
                                item.is_NotForCAD = True
                                item.is_ForSelectObject = False
                            Next
                            entry.SectionPreviewDrawing.AddRange(primitives)
                        Next
                        clsRCB_DrawingXData.Set_Beam_Owner(entry.SectionPreviewDrawing, beam.id, beam.Name, renderOrigin:=New cSTR_Point(0, 0))
                    End If
                    result = entry
                    Return True
                End Using
            Catch ex As Exception
                msg_error.Add("Không dựng được bản vẽ dầm đầy đủ: " & ex.Message)
                Return False
            End Try
        End SyncLock
    End Function

    ''' <summary>Dựng model tạm theo mốc chân DIM của bản gốc hoặc nguồn chia; cập nhật và kiểm tra lại chữ cao độ tầng sau bố trí.</summary>
    ''' <param name="discardedJoinIds">Chỉ dùng cho bản sao thử sửa Dx để bỏ cặp nối mất điều kiện; kết quả chỉ có hiệu lực khi toàn bộ lượt dựng thành công.</param>
    Friend Shared Function Try_RCB_Render(input As cSTR_RCB_INFO, ByRef result As KCS_DrawingObjectData, ByRef msg_error As List(Of String), Optional cache As clsRCB_DesignerCache = Nothing, Optional captureDiagnostic As Action(Of KCS_DrawingObjectData) = Nothing, Optional useLocalLowerOrigins As Boolean = False, Optional geometryOnly As Boolean = False, Optional discardedJoinIds As ISet(Of Integer) = Nothing) As Boolean
        msg_error = New List(Of String)()
        result = New KCS_DrawingObjectData()
        Dim previousSettings = SYS_Config_Settings
        Dim diagnostic As KCS_DrawingObjectData = Nothing
        Dim captureLayout As Action(Of KCS_DrawingObjectData) = Nothing
        If captureDiagnostic IsNot Nothing Then captureLayout = Sub(items) diagnostic = items
        Try
            Dim renderSettings = kcs_common.clsFunc_JSON.JSON_Make_Copy(previousSettings)
            renderSettings.Normalize()
            renderSettings.DrawScale = Get_Draw_Scale(input, previousSettings)
            If input.SectionDrawingScaleOverride.HasValue Then renderSettings.SectionDrawScale = input.SectionDrawingScaleOverride.Value
            If renderSettings.DrawScale <= 0 Then
                msg_error.Add("Tỷ lệ mặt đứng của dầm phải là số nguyên lớn hơn 0.")
                Return False
            End If
            SYS_Config_Settings = renderSettings
            If Current_Note_Settings Is Nothing Then
                msg_error.Add("Cần khởi tạo ngữ cảnh dựng hình với thiết lập ghi chú tường minh.")
                Return False
            End If
            Normalize_Input(input)
            Dim validation = Validate_Input(input)
            msg_error.AddRange(validation.Errors)
            msg_error.AddRange(validation.Warnings)
            If Not validation.IsValid Then Return False
            SYS_ConfigBeam = input
            RCB_Render_Ex_Draw_Model(input, Current_Note_Settings, cache, captureLayout, useLocalLowerOrigins, geometryOnly, discardedJoinIds)
            If clsRCB_Elevation.Apply_Label_Offset(molRender.Data_Object, input.LevelLabelOffset) Then
                clsRCB_SplitPresentation.Validate_Layout(molRender.Data_Object, renderSettings.DrawScale)
            End If
            If Not geometryOnly Then input.RenderMarks.SourceKey = clsRCB_RebarMarks.Get_Source_Key(input, previousSettings)
            result = molRender.Data_Object
            Return True
        Catch ex As Exception
            msg_error.Add(ex.Message)
            If captureDiagnostic IsNot Nothing Then
                If diagnostic Is Nothing AndAlso molRender.Data_Object.Count > 0 Then
                    diagnostic = clsRCB_DrawingXData.Capture_Diagnostic_Drawing(molRender.Data_Object, ex, SYS_Config_Settings.DrawScale)
                End If
                If diagnostic IsNot Nothing Then captureDiagnostic(diagnostic)
            End If
            result = New KCS_DrawingObjectData()
            Return False
        Finally
            SYS_Config_Settings = previousSettings
        End Try
    End Function

    ''' <summary>Giữ nguyên thuật toán dựng và cấp số trên bản sao; chỉ cập nhật cache của model tạm do core sở hữu.</summary>
    ''' <param name="discardedJoinIds">Khi có, đồng bộ các cặp nối bị loại từ bản sao render về model tạm; không dùng cho lượt dựng thông thường.</param>
    Private Shared Sub RCB_Render_Ex_Draw_Model(input As cSTR_RCB_INFO, noteSettings As cSTR_RBS_NoteSettingsFile, cache As clsRCB_DesignerCache, captureDiagnostic As Action(Of KCS_DrawingObjectData), useLocalLowerOrigins As Boolean, geometryOnly As Boolean, discardedJoinIds As ISet(Of Integer))
        Try
            Dim candidate = clsRCB_Project.Clone_Model(input)
            SYS_ConfigBeam = clsRCB_EditService.Create_Render_Model(candidate)
            molRender.RCB_Render(noteSettings, cache, captureDiagnostic, useLocalLowerOrigins, geometryOnly, discardedJoinIds)
            If discardedJoinIds IsNot Nothing AndAlso input.RebarJoins IsNot Nothing Then input.RebarJoins.RemoveAll(Function(link) discardedJoinIds.Contains(link.id))
            If geometryOnly Then Return
            If input.Design.Count <> SYS_ConfigBeam.Design.Count Then input.Design = SYS_ConfigBeam.Design
            If Not input.IsFoundationBeam Then
                For Each bar In input.Design
                    Dim renderedBar = SYS_ConfigBeam.Design.First(Function(item) item.id = bar.id)
                    bar.Length_ORG = renderedBar.Length_ORG
                    bar.Length_CutRebar = renderedBar.Length_CutRebar
                Next
            End If
            input.RenderMarks = SYS_ConfigBeam.RenderMarks
        Finally
            SYS_ConfigBeam = input
        End Try
    End Sub


    ''' <summary>
    ''' Kiểm tra gối có nằm ở đầu hoặc cuối toàn tuyến để cho phép các loại gối chỉ dùng tại biên như công xôn và đầu tự do.
    ''' </summary>
    Public Shared Function Can_Use_End_Only_Support(input As cSTR_RCB_INFO, supportIndex As Integer) As Boolean
        If input Is Nothing OrElse input.List_Support Is Nothing OrElse input.List_Support.Count < 2 Then Return False
        If supportIndex < 0 OrElse supportIndex >= input.List_Support.Count Then Return False
        Return supportIndex = 0 OrElse supportIndex = input.List_Support.Count - 1
    End Function

    ''' <summary>Lấy H tiết diện của nhịp tiếp giáp gối console ở đầu hoặc cuối tuyến, đơn vị mm.</summary>
    Friend Shared Function Try_Get_Console_Height(input As cSTR_RCB_INFO, supportIndex As Integer, ByRef height As Decimal) As Boolean
        height = 0D
        If Not Can_Use_End_Only_Support(input, supportIndex) Then Return False
        Return Try_Get_Adjacent_Span_Height(input, supportIndex, height)
    End Function

    ''' <summary>Lấy H tiết diện lớn nhất trong các nhịp tiếp giáp gối, đơn vị mm; gối biên dùng nhịp kề duy nhất.</summary>
    Friend Shared Function Try_Get_Adjacent_Span_Height(input As cSTR_RCB_INFO, supportIndex As Integer, ByRef height As Decimal) As Boolean
        height = 0D
        If input Is Nothing OrElse input.List_Beam Is Nothing OrElse input.List_Support Is Nothing Then Return False
        If input.List_Beam.Count + 1 <> input.List_Support.Count OrElse supportIndex < 0 OrElse supportIndex >= input.List_Support.Count Then Return False
        Dim firstSpanIndex As Integer = Math.Max(0, supportIndex - 1)
        Dim lastSpanIndex As Integer = Math.Min(supportIndex, input.List_Beam.Count - 1)
        For spanIndex As Integer = firstSpanIndex To lastSpanIndex
            Dim span = input.List_Beam(spanIndex)
            If span Is Nothing OrElse span.Section Is Nothing OrElse span.Section.H <= 0D Then
                height = 0D
                Return False
            End If
            height = Math.Max(height, span.Section.H)
        Next
        Return height > 0D
    End Function

    ''' <summary>Đồng bộ H dầm đỡ theo nhịp kề cao nhất và H console theo nhịp đầu/cuối trên mô hình đang chỉnh sửa.</summary>
    Public Shared Sub Sync_Support_Heights(input As cSTR_RCB_INFO)
        If input Is Nothing OrElse input.List_Support Is Nothing Then Return
        Sync_Console_Heights(input)
        For supportIndex As Integer = 0 To input.List_Support.Count - 1
            Dim support = input.List_Support(supportIndex)
            If support Is Nothing OrElse support.section Is Nothing OrElse support.type <> ENUM_BeamSupportType.BEAM Then Continue For
            Dim height As Decimal
            If Try_Get_Adjacent_Span_Height(input, supportIndex, height) Then support.section.H = height
        Next
    End Sub

    ''' <summary>Đồng bộ riêng H của các console đầu và cuối trên mô hình đang được chuẩn hóa hoặc chỉnh sửa.</summary>
    Public Shared Sub Sync_Console_Heights(input As cSTR_RCB_INFO)
        If input.List_Support.Count < 2 Then Return
        For Each supportIndex As Integer In {0, input.List_Support.Count - 1}
            Dim support = input.List_Support(supportIndex)
            If support Is Nothing OrElse support.section Is Nothing OrElse support.type <> ENUM_BeamSupportType.CONSOLE Then Continue For
            Dim height As Decimal
            If Try_Get_Console_Height(input, supportIndex, height) Then
                support.section.H = height
            End If
        Next
    End Sub

    ''' <summary>
    ''' Kiểm tra vị trí các gối công xôn và đầu tự do, trả lỗi nếu chúng nằm giữa tuyến; không thay đổi dữ liệu mô hình.
    ''' </summary>
    Public Shared Function Validate_End_Only_Support_Positions(input As cSTR_RCB_INFO) As List(Of String)
        Dim messages As New List(Of String)()
        If input Is Nothing OrElse input.List_Support Is Nothing Then Return messages
        For supportIndex As Integer = 0 To input.List_Support.Count - 1
            Dim support = input.List_Support(supportIndex)
            If support IsNot Nothing AndAlso (support.type = ENUM_BeamSupportType.CONSOLE OrElse support.type = ENUM_BeamSupportType.FREE OrElse support.type = ENUM_BeamSupportType.END_BEARING) AndAlso Not Can_Use_End_Only_Support(input, supportIndex) Then
                messages.Add($"Gối {supportIndex + 1}: Công xôn, đầu tự do và gối kê đầu dầm chỉ được đặt tại gối đầu hoặc cuối toàn tuyến dầm. Hãy chọn loại gối khác.")
            End If
        Next
        Return messages
    End Function

    ''' <summary>
    ''' Kiểm tra nhịp, gối, đoạn nhấn, vùng đai và thép dọc; tổng hợp lỗi cùng cảnh báo để quyết định mô hình có thể dựng hình hay không.
    ''' </summary>
    Public Shared Function Validate_Input(input As cSTR_RCB_INFO) As cSTR_RCB_Validation_Result
        Dim result As New cSTR_RCB_Validation_Result
        If input Is Nothing Then
            result.Errors.Add("Dữ liệu dầm không được để trống.")
            Return result
        End If

        If input.List_Beam Is Nothing OrElse input.List_Beam.Count = 0 Then
            result.Errors.Add("Tuyến dầm phải có ít nhất một nhịp.")
            Return result
        End If

        result.Errors.AddRange(Validate_End_Only_Support_Positions(input))
        If input.List_Support Is Nothing OrElse input.List_Support.Count <> input.List_Beam.Count + 1 Then
            result.Errors.Add("Số gối phải bằng số nhịp cộng một.")
        Else
            For supportIndex = 0 To input.List_Support.Count - 1
                Dim support = input.List_Support(supportIndex)
                If support Is Nothing OrElse support.section Is Nothing Then
                    result.Errors.Add($"Gối {supportIndex + 1} chưa có tiết diện.")
                    Continue For
                End If
                Dim supportHeight As Decimal = support.section.H
                If support.type = ENUM_BeamSupportType.CONSOLE Then
                    Try_Get_Console_Height(input, supportIndex, supportHeight)
                ElseIf support.type = ENUM_BeamSupportType.BEAM Then
                    Try_Get_Adjacent_Span_Height(input, supportIndex, supportHeight)
                End If
                If support.section.B <= 0 OrElse supportHeight <= 0 Then
                    result.Errors.Add($"Tiết diện gối {supportIndex + 1} phải có B và H lớn hơn 0.")
                End If
                If support.section.Dx < -support.section.B OrElse support.section.Dx > support.section.B Then
                    result.Errors.Add($"Độ lệch trục gối {supportIndex + 1} phải từ -B đến B.")
                End If
                If Not [Enum].IsDefined(GetType(ENUM_BeamSupportType), support.type) Then
                    result.Errors.Add($"Kiểu gối {supportIndex + 1} không hợp lệ.")
                End If
            Next
        End If

        For i = 0 To input.List_Beam.Count - 1
            Dim span = input.List_Beam(i)
            If span Is Nothing Then
                result.Errors.Add($"Nhịp {i + 1} không có dữ liệu.")
                Continue For
            End If
            If span.Length <= 0 Then
                result.Errors.Add($"Chiều dài nhịp {i + 1} phải lớn hơn 0.")
            End If
            If span.Section Is Nothing Then
                result.Errors.Add($"Nhịp {i + 1} chưa có tiết diện.")
            ElseIf span.Section.B <= 0 OrElse span.Section.H <= 0 Then
                result.Errors.Add($"Tiết diện nhịp {i + 1} phải có B và H lớn hơn 0.")
            End If
            If span.Type_Beam = ENUM_TYPE_NHANTHEP.Roof Then
                If input.IsFoundationBeam Then result.Errors.Add("Mẫu hai mái không áp dụng chế độ dầm móng.")
                If span.RoofProfile Is Nothing Then
                    result.Errors.Add($"Nhịp {i + 1} chưa có thông số đỉnh hai mái.")
                ElseIf input.List_Support IsNot Nothing AndAlso input.List_Support.Count = input.List_Beam.Count + 1 AndAlso input.List_Support(i) IsNot Nothing AndAlso input.List_Support(i + 1) IsNot Nothing AndAlso input.List_Support(i).section IsNot Nothing AndAlso input.List_Support(i + 1).section IsNot Nothing Then
                    Dim clearLength As Decimal = clsRCB_SectionLayout.GetRightClearDistance(input, i) - clsRCB_SectionLayout.GetLeftClearDistance(input, i)
                    If span.RoofProfile.PeakDistance <= 0D OrElse span.RoofProfile.PeakDistance >= clearLength Then result.Errors.Add($"Đỉnh hai mái nhịp {i + 1} phải nằm giữa hai mép gối.")
                    If span.RoofProfile.Rise <= 0D OrElse span.StartLevel + span.RoofProfile.Rise <= span.EndLevel Then result.Errors.Add($"Đỉnh hai mái nhịp {i + 1} phải cao hơn cả hai đầu dầm.")
                End If
                If span.List_Profile IsNot Nothing AndAlso span.List_Profile.Count > 0 Then result.Errors.Add($"Dầm hai mái nhịp {i + 1} không đồng thời dùng profile nhấn.")
            End If
            If span.List_Profile IsNot Nothing Then
                For Each profile In span.List_Profile
                    If profile Is Nothing Then
                        result.Errors.Add($"Nhịp {i + 1} có đoạn nhấn chưa có dữ liệu.")
                        Continue For
                    End If
                    If profile.StartPoint < 0 OrElse profile.EndPoint < profile.StartPoint OrElse profile.EndPoint > span.Length Then
                        result.Errors.Add($"Vị trí đoạn nhấn {profile.id + 1} của nhịp {i + 1} phải nằm trong chiều dài nhịp và có điểm cuối không trước điểm đầu.")
                    End If
                Next
            End If
            If span.SubPoints Is Nothing Then
                span.SubPoints = New List(Of cSTR_RCB_SubPoint)()
            End If
            For Each subPoint In span.SubPoints
                If subPoint Is Nothing OrElse subPoint.Section Is Nothing Then
                    result.Errors.Add($"Nhịp {i + 1} có dầm phụ hoặc trụ chưa có dữ liệu hình học.")
                    Continue For
                End If
                If Not [Enum].IsDefined(GetType(ENUM_RCB_SubPoint_Type), subPoint.Type) Then
                    result.Errors.Add($"Nhịp {i + 1} có loại dầm phụ hoặc trụ không hợp lệ.")
                End If
                If Not [Enum].IsDefined(GetType(ENUM_RCB_SubPoint_Display_Mode), subPoint.DisplayMode) Then
                    result.Errors.Add($"Nhịp {i + 1} có kiểu thể hiện dầm phụ hoặc trụ không hợp lệ.")
                End If
                If subPoint.X <= 0D OrElse subPoint.X >= span.Length Then
                    result.Errors.Add($"Vị trí dầm phụ hoặc trụ của nhịp {i + 1} phải nằm bên trong nhịp.")
                End If
                If subPoint.Section.B <= 0D OrElse subPoint.Section.H <= 0D OrElse subPoint.Section.Dx < 0D OrElse subPoint.Section.Dx > subPoint.Section.B Then
                    result.Errors.Add($"Kích thước hoặc độ lệch trục của dầm phụ/trụ tại nhịp {i + 1} không hợp lệ.")
                End If
                If subPoint.HasShearReinforcement AndAlso subPoint.BarCount <= 0 Then
                    result.Errors.Add($"Số lượng cốt gia cường tại nhịp {i + 1} phải lớn hơn 0.")
                End If
                If subPoint.HasShearReinforcement AndAlso subPoint.ReinforcementType = ENUM_RCB_SubPoint_Reinforcement_Type.HangerBar AndAlso subPoint.BarFi <= 0 Then
                    result.Errors.Add($"Đường kính cốt treo tại nhịp {i + 1} phải lớn hơn 0.")
                End If
            Next
            If span.Slab Is Nothing OrElse span.Slab.Left Is Nothing OrElse span.Slab.Right Is Nothing Then
                result.Errors.Add($"Nhịp {i + 1} chưa có dữ liệu bản sàn.")
            ElseIf span.Section IsNot Nothing Then
                Validate_Slab_Side(span.Slab.Left, span.Section.H, i, "trái", result)
                Validate_Slab_Side(span.Slab.Right, span.Section.H, i, "phải", result)
            End If
            If input.List_Support IsNot Nothing AndAlso input.List_Support.Count = input.List_Beam.Count + 1 Then
                Dim leftSupport = input.List_Support(i)
                Dim rightSupport = input.List_Support(i + 1)
                If leftSupport IsNot Nothing AndAlso rightSupport IsNot Nothing AndAlso leftSupport.section IsNot Nothing AndAlso rightSupport.section IsNot Nothing Then
                    Dim clearLength = span.Length - (leftSupport.section.B - leftSupport.section.Dx) - rightSupport.section.Dx
                    If leftSupport.type = ENUM_BeamSupportType.END_BEARING Then
                        clearLength += leftSupport.section.B
                    End If
                    If rightSupport.type = ENUM_BeamSupportType.END_BEARING Then
                        clearLength += rightSupport.section.B
                    End If
                    If leftSupport.type = ENUM_BeamSupportType.FREE OrElse leftSupport.type = ENUM_BeamSupportType.NONE Then
                        clearLength += leftSupport.section.B - leftSupport.section.Dx
                    End If
                    If rightSupport.type = ENUM_BeamSupportType.FREE OrElse rightSupport.type = ENUM_BeamSupportType.NONE Then
                        clearLength += rightSupport.section.Dx
                    End If
                    If clearLength <= 0 Then
                        result.Errors.Add($"Nhịp {i + 1} không còn chiều dài thông thủy sau khi trừ kích thước gối.")
                    End If
                End If
            End If

            If span.StirrupZones Is Nothing Then
                Continue For
            End If
            Dim minimumZoneDistance As Decimal = 0D
            Dim maximumZoneDistance As Decimal = span.Length
            If input.List_Support IsNot Nothing AndAlso input.List_Support.Count = input.List_Beam.Count + 1 Then
                Dim firstSupport = input.List_Support(i)
                Dim lastSupport = input.List_Support(i + 1)
                If firstSupport IsNot Nothing AndAlso lastSupport IsNot Nothing AndAlso firstSupport.section IsNot Nothing AndAlso lastSupport.section IsNot Nothing Then
                    Dim beamStart As cSTR_Point = Nothing
                    Dim beamEnd As cSTR_Point = Nothing
                    If molRender_Span.RCB_Render_Ex_Get_Beam_Start_End(0D, 0D, span, firstSupport, lastSupport, input.IsFoundationBeam, beamStart, beamEnd) Then
                        If i = 0 AndAlso firstSupport.type = ENUM_BeamSupportType.END_BEARING Then
                            minimumZoneDistance = beamStart.X
                        End If
                        If lastSupport.section.Dx < 0D Then
                            maximumZoneDistance = Math.Max(maximumZoneDistance, beamEnd.X)
                        End If
                        If i = input.List_Beam.Count - 1 AndAlso lastSupport.type = ENUM_BeamSupportType.END_BEARING Then
                            maximumZoneDistance = beamEnd.X
                        End If
                    End If
                End If
            End If
            For Each zone In span.StirrupZones
                If zone Is Nothing Then
                    result.Errors.Add($"Nhịp {i + 1} có vùng đai chưa có dữ liệu.")
                    Continue For
                End If
                If zone.StartDistance < minimumZoneDistance OrElse zone.EndDistance > maximumZoneDistance OrElse zone.EndDistance <= zone.StartDistance Then
                    result.Errors.Add($"Vùng đai {zone.id} của nhịp {i + 1} nằm ngoài chiều dài nhịp.")
                End If
                If zone.Info Is Nothing OrElse zone.Info.Fi <= 0 OrElse zone.Info.A <= 0 Then
                    result.Errors.Add($"Vùng đai {zone.id} của nhịp {i + 1} chưa có đường kính hoặc bước đai hợp lệ.")
                End If
            Next
        Next

        If input.Design Is Nothing OrElse input.Design.Count = 0 Then
            result.Warnings.Add("Tuyến dầm chưa có dữ liệu cốt thép dọc.")
        Else
            For Each bar In input.Design
                Validate_Bar_Input(input, bar, result)
                If bar IsNot Nothing AndAlso bar.PieceInfos IsNot Nothing Then
                    For Each entry In bar.PieceInfos
                        If entry.Key < 0 OrElse entry.Value Is Nothing OrElse entry.Value.N <= 0 OrElse entry.Value.Fi <= 0 Then
                            result.Errors.Add("Thông số mảnh thép của thanh " & bar.id & " không hợp lệ; không được xóa mảnh thép chủ bằng số lượng 0.")
                        End If
                    Next
                End If
                If bar IsNot Nothing AndAlso bar.PieceAnchors IsNot Nothing Then
                    For Each entry In bar.PieceAnchors
                        If entry.Key < 0 OrElse entry.Value Is Nothing Then
                            result.Errors.Add($"Thanh {bar.id} có thông số neo mảnh không hợp lệ.")
                            Continue For
                        End If
                        For Each node In {entry.Value.Start, entry.Value.Finish}
                            If node IsNot Nothing AndAlso (node.L1_User < 0D OrElse node.L2_User < 0D) Then
                                result.Errors.Add($"Thanh {bar.id}, mảnh {entry.Key + 1}: L1 và L2 phải không âm.")
                            End If
                        Next
                    Next
                End If
            Next
            If result.Errors.Count = 0 Then
                Validate_Bar_Overlaps(input, result)
            End If
        End If
        Return result
    End Function

    ''' <summary>
    ''' Bổ sung danh sách và thông tin thép còn thiếu, đồng bộ số nhịp và H dầm đỡ/console theo các nhịp tiếp giáp.
    ''' </summary>
    Public Shared Sub Normalize_Input(input As cSTR_RCB_INFO)
        If input Is Nothing Then
            Return
        End If
        If input.List_Beam Is Nothing Then
            input.List_Beam = New List(Of cSTR_RCB_BEAM)
        End If
        For Each span In input.List_Beam
            If span IsNot Nothing AndAlso span.SubPoints Is Nothing Then
                span.SubPoints = New List(Of cSTR_RCB_SubPoint)()
            End If
            If span IsNot Nothing AndAlso span.Slab Is Nothing Then
                span.Slab = New cSTR_RCB_SlabSerialInfo()
            End If
            If span IsNot Nothing AndAlso span.Slab.Left Is Nothing Then
                span.Slab.Left = New cSTR_RCB_SlabInfo()
            End If
            If span IsNot Nothing AndAlso span.Slab.Right Is Nothing Then
                span.Slab.Right = New cSTR_RCB_SlabInfo()
            End If
        Next
        If input.List_Support Is Nothing Then
            input.List_Support = New List(Of cSTR_RCB_SUPPORT)
        End If
        Sync_Support_Heights(input)
        If input.Design Is Nothing Then
            input.Design = New List(Of cSTR_Beam_Bar_Info)
        End If
        If input.Level Is Nothing Then
            input.Level = New List(Of String)
        End If
        If input.LabelAxit Is Nothing Then
            input.LabelAxit = New List(Of String)
        End If
        If input.Bar_Info Is Nothing Then
            input.Bar_Info = New cSTR_BAR_INFO
        End If

        input.SoNhip = input.List_Beam.Count
        For Each span In input.List_Beam
            If span Is Nothing Then
                Continue For
            End If
            If span.List_Profile Is Nothing Then
                span.List_Profile = New List(Of cSTR_RCB_Profile)
            End If
            If span.StirrupZones Is Nothing Then
                span.StirrupZones = New List(Of cSTR_RCB_Stirrup_Zone)
            End If
            If span.SectionStations Is Nothing Then
                span.SectionStations = New List(Of cSTR_RCB_Section_Station)
            End If
        Next
    End Sub

    ''' <summary>
    ''' Tính tọa độ đầu nhịp bằng tổng chiều dài các nhịp trước; từ chối mô hình rỗng hoặc chỉ số nhịp ngoài phạm vi.
    ''' </summary>
    Public Shared Function Get_Span_Start_X(input As cSTR_RCB_INFO, spanIndex As Integer) As Decimal
        If input Is Nothing OrElse input.List_Beam Is Nothing Then
            Throw New ArgumentNullException(NameOf(input))
        End If
        If spanIndex < 0 OrElse spanIndex >= input.List_Beam.Count Then
            Throw New ArgumentOutOfRangeException(NameOf(spanIndex))
        End If

        Dim x As Decimal = 0
        For i = 0 To spanIndex - 1
            x += input.List_Beam(i).Length
        Next
        Return x
    End Function

    ''' <summary>
    ''' Đổi khoảng cách mặt cắt tính từ đầu hoặc cuối nhịp thành tọa độ chung của tuyến dầm.
    ''' </summary>
    Public Shared Function Get_Section_Station_X(input As cSTR_RCB_INFO, spanIndex As Integer, station As cSTR_RCB_Section_Station) As Decimal
        If station Is Nothing Then
            Throw New ArgumentNullException(NameOf(station))
        End If
        Dim span = input.List_Beam(spanIndex)
        Dim localX = If(station.Reference = ENUM_RCB_Station_Reference.FromStart, station.Distance, span.Length - station.Distance)
        Return Get_Span_Start_X(input, spanIndex) + localX
    End Function

#Region "Helper"
    ''' <summary>
    ''' Phát hiện các thanh cùng lớp và vị trí gia cường có phạm vi chồng nhau; ghi rõ thanh và đoạn giao nhau vào kết quả kiểm tra.
    ''' </summary>
    Friend Shared Sub Validate_Bar_Overlaps(input As cSTR_RCB_INFO, result As cSTR_RCB_Validation_Result)
        For firstIndex As Integer = 0 To input.Design.Count - 2
            Dim firstBar As cSTR_Beam_Bar_Info = input.Design(firstIndex)
            Dim firstLine As cSTR_Line = Nothing
            If Not Try_Get_Bar_Range_Line(input, firstBar, firstLine) Then
                Continue For
            End If

            For secondIndex As Integer = firstIndex + 1 To input.Design.Count - 1
                Dim secondBar As cSTR_Beam_Bar_Info = input.Design(secondIndex)
                If firstBar.Layer_ID <> secondBar.Layer_ID OrElse firstBar.Loc_ID <> secondBar.Loc_ID Then
                    Continue For
                End If

                Dim secondLine As cSTR_Line = Nothing
                If Not Try_Get_Bar_Range_Line(input, secondBar, secondLine) Then
                    Continue For
                End If
                If Not firstLine.Check_Line_OverLap(secondLine, True) Then
                    Continue For
                End If

                Dim firstStart As Decimal = Math.Min(firstLine.X1, firstLine.X2)
                Dim firstEnd As Decimal = Math.Max(firstLine.X1, firstLine.X2)
                Dim secondStart As Decimal = Math.Min(secondLine.X1, secondLine.X2)
                Dim secondEnd As Decimal = Math.Max(secondLine.X1, secondLine.X2)
                Dim overlapStart As Decimal = Math.Max(firstStart, secondStart)
                Dim overlapEnd As Decimal = Math.Min(firstEnd, secondEnd)
                Dim startText As String = overlapStart.ToString("0.##", CultureInfo.InvariantCulture)
                Dim endText As String = overlapEnd.ToString("0.##", CultureInfo.InvariantCulture)
                Dim layerText As String = "thép trên"
                If firstBar.Layer_ID = ENUM_Beam_Bar_Layer.BOTTOM Then
                    layerText = "thép dưới"
                End If
                Dim locationText As String = Get_Bar_Overlap_Location(firstBar.Loc_ID)
                result.Errors.Add($"Thanh {firstBar.id} và thanh {secondBar.id} chồng nhau tại {layerText}, {locationText}, từ {startText} đến {endText} mm.")
            Next
        Next
    End Sub

    ''' <summary>
    ''' Lấy đoạn phạm vi theo phương dọc của thanh từ hai nút đầu cuối; trả thất bại nếu nút không xác định được hoặc hai đầu trùng nhau.
    ''' </summary>
    Friend Shared Function Try_Get_Bar_Range_Line(input As cSTR_RCB_INFO, bar As cSTR_Beam_Bar_Info, ByRef line As cSTR_Line) As Boolean
        line = Nothing
        If bar Is Nothing OrElse bar.SNode Is Nothing OrElse bar.ENode Is Nothing Then
            Return False
        End If

        Dim startX As Decimal
        Dim endX As Decimal
        If Not Try_Get_Bar_Node_X(input, bar.SNode, startX) OrElse Not Try_Get_Bar_Node_X(input, bar.ENode, endX) Then
            Return False
        End If
        If startX = endX Then
            Return False
        End If

        line = New cSTR_Line(New cSTR_Point(startX, 0), New cSTR_Point(endX, 0))
        Return True
    End Function

    ''' <summary>
    ''' Diễn giải vị trí thép chủ, gia cường M, K hoặc K3 thành tên lớp dùng trong thông báo chồng thanh.
    ''' </summary>
    Friend Shared Function Get_Bar_Overlap_Location(location As ENUM_Beam_Bar_Loc) As String
        Select Case location
            Case ENUM_Beam_Bar_Loc.I_BAR
                Return "lớp 1 - thép chủ"
            Case ENUM_Beam_Bar_Loc.M_BAR
                Return "lớp 1 - gia cường"
            Case ENUM_Beam_Bar_Loc.K_BAR
                Return "lớp 2"
            Case ENUM_Beam_Bar_Loc.K3_BAR
                Return "lớp 3"
            Case Else
                Return location.ToString()
        End Select
    End Function

    ''' <summary>
    ''' Kiểm tra số lượng, đường kính, các nút và chiều đi của thanh; bổ sung các lỗi của thanh vào kết quả chung.
    ''' </summary>
    Friend Shared Sub Validate_Bar_Input(input As cSTR_RCB_INFO, bar As cSTR_Beam_Bar_Info, result As cSTR_RCB_Validation_Result)
        If bar Is Nothing Then
            result.Errors.Add("Tuyến dầm có thanh thép chưa có dữ liệu.")
            Return
        End If
        If bar.Info Is Nothing Then
            result.Errors.Add($"Thanh thép {bar.id} chưa có số lượng và đường kính.")
        Else
            If bar.Info.N <= 0 Then
                result.Errors.Add($"Số lượng thanh thép {bar.id} phải lớn hơn 0.")
            End If
            If bar.Info.Fi <= 0 Then
                result.Errors.Add($"Đường kính thanh thép {bar.id} phải lớn hơn 0.")
            End If
        End If

        Dim startValid = Validate_Bar_Node(input, bar.SNode, bar.id, True, result)
        Dim endValid = Validate_Bar_Node(input, bar.ENode, bar.id, False, result)
        If Not startValid OrElse Not endValid Then
            Return
        End If
        If bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR Then
            Dim mainStart As Decimal
            Dim mainEnd As Decimal
            If Try_Get_Bar_Node_X(input, bar.SNode, mainStart) AndAlso Try_Get_Bar_Node_X(input, bar.ENode, mainEnd) Then
                If (Math.Abs(mainStart) > 0.001D OrElse Math.Abs(mainEnd - input.List_Beam.Sum(Function(span) span.Length)) > 0.001D) AndAlso Not Validate_Bar_Input_Ex_Main_Coverage(input, bar.Layer_ID) Then
                    result.Errors.Add("Thép chủ lớp 1 phải chạy suốt tuyến dầm; không được rút ngắn gây gián đoạn.")
                End If
            End If
            If bar.HiddenPieces IsNot Nothing AndAlso bar.HiddenPieces.Count > 0 Then
                result.Errors.Add("Không được bỏ hoặc xóa mảnh thép chủ lớp 1.")
            End If
        End If
        If Not bar.SNode.IsSpanStation AndAlso Not bar.ENode.IsSpanStation Then
            Return
        End If

        Dim startX As Decimal
        Dim endX As Decimal
        If Not Try_Get_Bar_Node_X(input, bar.SNode, startX) OrElse Not Try_Get_Bar_Node_X(input, bar.ENode, endX) Then
            Return
        End If
        If endX <= startX Then
            result.Errors.Add($"Thanh thép {bar.id} phải có điểm cuối nằm sau điểm đầu.")
        End If
    End Sub

    ''' <summary>Cho phép thép chủ nhập từ RCBc chia tại gối khi các đoạn cùng lớp nối tiếp phủ kín toàn tuyến; không chấp nhận rút ngắn một thanh, khoảng hở, đảo chiều hoặc đoạn chồng nhau.</summary>
    Private Shared Function Validate_Bar_Input_Ex_Main_Coverage(input As cSTR_RCB_INFO, layer As ENUM_Beam_Bar_Layer) As Boolean
        Dim ranges As New List(Of cSTR_Line)()
        For Each item In input.Design
            If item Is Nothing OrElse item.Layer_ID <> layer OrElse item.Loc_ID <> ENUM_Beam_Bar_Loc.I_BAR Then Continue For
            If item.SNode Is Nothing OrElse item.ENode Is Nothing OrElse item.SNode.IsSpanStation OrElse item.ENode.IsSpanStation Then Return False
            If item.SNode.ID < 0 OrElse item.ENode.ID > input.List_Beam.Count OrElse item.ENode.ID <= item.SNode.ID Then Return False
            Dim startX As Decimal
            Dim endX As Decimal
            If Not Try_Get_Bar_Node_X(input, item.SNode, startX) OrElse Not Try_Get_Bar_Node_X(input, item.ENode, endX) Then Return False
            ranges.Add(New cSTR_Line(startX, 0D, endX, 0D))
        Next
        If ranges.Count < 2 Then Return False
        Dim position As Decimal = 0D
        For Each range In ranges.OrderBy(Function(item) item.X1)
            If Math.Abs(range.X1 - position) > 0.001D Then Return False
            position = range.X2
        Next
        Return Math.Abs(position - input.List_Beam.Sum(Function(span) span.Length)) <= 0.001D
    End Function

    ''' <summary>
    ''' Kiểm tra nút đầu hoặc cuối thanh, chỉ số gối và nhịp, khoảng cách trong nhịp cùng chiều dài neo nhập tay.
    ''' </summary>
    Friend Shared Function Validate_Bar_Node(input As cSTR_RCB_INFO, node As cSTR_Beam_Bar_Node, barId As Integer, isStart As Boolean, result As cSTR_RCB_Validation_Result) As Boolean
        Dim nodeName As String = "Điểm cuối"
        If isStart Then
            nodeName = "Điểm đầu"
        End If
        If node Is Nothing Then
            result.Errors.Add($"{nodeName} của thanh thép {barId} chưa có dữ liệu.")
            Return False
        End If

        Dim isValid As Boolean = True
        Dim beamCount = input.List_Beam.Count
        Dim minimumId As Integer = 1
        Dim maximumId As Integer = beamCount
        If isStart Then
            minimumId = 0
            maximumId = beamCount - 1
        End If
        If node.ID < minimumId OrElse node.ID > maximumId Then
            result.Errors.Add($"{nodeName} của thanh thép {barId} có chỉ số gối không hợp lệ.")
            isValid = False
        End If
        If node.AnchorByManual AndAlso (node.L1_User < 0 OrElse node.L2_User < 0) Then
            result.Errors.Add($"L1 và L2 tại {nodeName.ToLower()} của thanh thép {barId} không được âm.")
            isValid = False
        End If
        If Not node.IsSpanStation Then
            Return isValid
        End If

        If node.SpanIndex < 0 OrElse node.SpanIndex >= beamCount Then
            result.Errors.Add($"{nodeName} của thanh thép {barId} có chỉ số nhịp không hợp lệ.")
            Return False
        End If
        Dim span = input.List_Beam(node.SpanIndex)
        If span Is Nothing Then
            result.Errors.Add($"{nodeName} của thanh thép {barId} thuộc nhịp chưa có dữ liệu.")
            Return False
        End If
        If node.Distance < 0 OrElse node.Distance > span.Length Then
            result.Errors.Add($"{nodeName} của thanh thép {barId} nằm ngoài chiều dài nhịp {node.SpanIndex + 1}.")
            isValid = False
        End If

        Dim expectedId = node.SpanIndex
        If Not isStart Then
            expectedId += 1
        End If
        If node.ID <> expectedId Then
            result.Errors.Add($"{nodeName} của thanh thép {barId} có chỉ số gối không khớp với nhịp đã chọn.")
            isValid = False
        End If
        Return isValid
    End Function

    ''' <summary>
    ''' Tính tọa độ dọc của nút theo gối hoặc vị trí trong nhịp; trả thất bại nếu các nhịp phía trước thiếu chiều dài hợp lệ.
    ''' </summary>
    Friend Shared Function Try_Get_Bar_Node_X(input As cSTR_RCB_INFO, node As cSTR_Beam_Bar_Node, ByRef x As Decimal) As Boolean
        Dim spanCount = node.ID
        If node.IsSpanStation Then
            spanCount = node.SpanIndex
        End If

        x = 0
        For spanIndex = 0 To spanCount - 1
            Dim span = input.List_Beam(spanIndex)
            If span Is Nothing OrElse span.Length <= 0 Then
                Return False
            End If
            x += span.Length
        Next
        If node.IsSpanStation Then
            x += node.Distance
        End If
        Return True
    End Function

    ''' <summary>
    ''' Kiểm tra một phía bản sàn theo chiều cao dầm; bỏ qua phía tắt và báo lỗi khi Hf, Cf hoặc tổng Hf + Cf vượt giới hạn.
    ''' </summary>
    Friend Shared Sub Validate_Slab_Side(slab As cSTR_RCB_SlabInfo, beamHeight As Decimal, spanIndex As Integer, sideName As String, result As cSTR_RCB_Validation_Result)
        If slab Is Nothing OrElse Not slab.IsEnabled Then
            Return
        End If
        If slab.Thickness <= 0D Then
            result.Errors.Add($"Chiều dày sàn bên {sideName} của nhịp {spanIndex + 1} phải lớn hơn 0.")
        End If
        If slab.OffsetFromBeamTop < 0D Then
            result.Errors.Add($"Cao độ tương đối sàn bên {sideName} của nhịp {spanIndex + 1} không được âm.")
        End If
        If slab.Thickness + slab.OffsetFromBeamTop > beamHeight Then
            result.Errors.Add($"Hf + Cf của sàn bên {sideName} tại nhịp {spanIndex + 1} không được vượt chiều cao dầm.")
        End If
    End Sub
#End Region
End Class


