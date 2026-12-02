Imports System.Collections.Generic
Imports System.Globalization
Imports System.Linq
Imports System.Windows
Imports kcs_common.clsFunc_JSON
Imports kcs_common.clsSYS_VAR
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Dựng preview dùng chung cho nhập nhanh và Main, giữ đường chuẩn và bố cục/cache hiện có.</summary>
Public Class clsRCB_PreviewRenderer
    ''' <summary>
    ''' Dựng từng dầm từ bản sao hình chiếu Designer, chỉ giữ tên trục cho View chính rồi bổ sung tiêu đề và sắp mặt cắt thành bản vẽ tầng.
    ''' </summary>
    Public Shared Function Try_Render(floor As cSTR_Floor, ByRef result As KCS_DrawingObjectData, ByRef messages As List(Of String), Optional progressCallback As Action(Of String, Integer, Integer) = Nothing) As Boolean
        Return Try_Render_Ex_With_Cache(floor, result, messages, progressCallback, Nothing, Nothing, Nothing)
    End Function

    ''' <summary>Ghép tầng qua cùng bộ dựng dầm; khi có cache chỉ dựng dầm hết hiệu lực và luôn dịch trên bản sao, chưa công bố pending cho tới khi toàn bộ tầng thành công.</summary>
    Friend Shared Function Try_Render_Ex_With_Cache(floor As cSTR_Floor, ByRef result As KCS_DrawingObjectData, ByRef messages As List(Of String), progressCallback As Action(Of String, Integer, Integer), cache As clsRCB_PreviewCache, beamKeys As IDictionary(Of cSTR_Beam, String), pending As IDictionary(Of String, cSTR_RCB_PreviewCacheEntry), Optional captureDiagnostic As Action(Of KCS_DrawingObjectData) = Nothing) As Boolean
        Return Try_Render_Ex_Capture(floor, result, messages, progressCallback, cache, beamKeys, pending, Nothing, captureDiagnostic)
    End Function

    ''' <summary>Giữ một lõi ghép preview; snapshot hợp lệ do bước mở dự án vừa dựng được đưa vào cùng bước hậu xử lý, không tính lại thép/ghi chú.</summary>
    Friend Shared Function Try_Render_Ex_With_Prepared(floor As cSTR_Floor, ByRef result As KCS_DrawingObjectData, ByRef messages As List(Of String), progressCallback As Action(Of String, Integer, Integer), cache As clsRCB_PreviewCache, beamKeys As IDictionary(Of cSTR_Beam, String), pending As IDictionary(Of String, cSTR_RCB_PreviewCacheEntry), prepared As IDictionary(Of cSTR_Beam, cSTR_RCB_RenderResult)) As Boolean
        Return Try_Render_Ex_Capture(floor, result, messages, progressCallback, cache, beamKeys, pending, prepared, Nothing)
    End Function

    ''' <summary>Ghép cả phần dầm dựng lỗi khi có người xem chẩn đoán; chỉ thêm dầm hợp lệ vào cache chờ.</summary>
    Private Shared Function Try_Render_Ex_Capture(floor As cSTR_Floor, ByRef result As KCS_DrawingObjectData, ByRef messages As List(Of String), progressCallback As Action(Of String, Integer, Integer), cache As clsRCB_PreviewCache, beamKeys As IDictionary(Of cSTR_Beam, String), pending As IDictionary(Of String, cSTR_RCB_PreviewCacheEntry), prepared As IDictionary(Of cSTR_Beam, cSTR_RCB_RenderResult), captureDiagnostic As Action(Of KCS_DrawingObjectData)) As Boolean
        result = New KCS_DrawingObjectData()
        messages = New List(Of String)()
        If floor Is Nothing OrElse floor.Beams Is Nothing Then
            messages.Add("Chưa có tầng để dựng toàn bộ dầm.")
            Return False
        End If

        Dim previousBeam = SYS_ConfigBeam
        Dim previousDrawing = molRender.Data_Object
        Dim previousSectionDrawing = molRender.Section_Data_Object
        Dim previousBeamRegions = molRender.List_Region_Beam
        Dim previousSupportRegions = molRender.List_Region_Support
        Dim previousTopSegments = molRender.List_Segment_Top
        Dim previousBottomSegments = molRender.List_Segment_Bottom
        Dim previousRenderedBars = molRender.List_Beam_Rebar_Rendered
        Dim previousTextHeight = molRender.TextHeight_MID
        Dim previousObjectId = id_object
        Try
            molRender.Data_Object = New KCS_DrawingObjectData()
            molRender.Section_Data_Object = New KCS_DrawingObjectData()
            molRender.List_Region_Beam = New List(Of List(Of cSTR_Point))()
            molRender.List_Region_Support = New List(Of List(Of cSTR_Point))()
            molRender.List_Segment_Top = New List(Of cSTR_RCB_Segment)()
            molRender.List_Segment_Bottom = New List(Of cSTR_RCB_Segment)()
            molRender.List_Beam_Rebar_Rendered = New List(Of cSTR_Beam_Bar_Rendered_Info)()
            Dim nextTop As Decimal = 0
            Dim textHeight As Decimal = Get_TextHeight(SYS_Config_Settings.DrawScale)
            Dim rowSpacing As Decimal = Math.Max(5000, 8 * textHeight)
            Dim frameScale = If(cache?.TitleFrameScale, 0)
            Dim beamTotal As Integer = floor.Beams.Count
            Dim beamIndex As Integer = 0
            For Each record In floor.Beams
                beamIndex += 1
                If record Is Nothing OrElse (record.Model Is Nothing AndAlso record.RBSInput Is Nothing) Then
                    messages.Add("Tầng có dầm chưa có dữ liệu hình học và cốt thép.")
                    Continue For
                End If
                If progressCallback IsNot Nothing Then
                    Dim renderMessage As String = "Đang render mặt đứng, cốt thép và mặt cắt dầm " & record.Name & " [" & beamIndex.ToString() & "/" & beamTotal.ToString() & "]"
                    progressCallback(renderMessage, beamIndex - 1, beamTotal)
                End If
                Dim entry As cSTR_RCB_PreviewCacheEntry = Nothing
                Dim sourceKey As String = Nothing
                If cache IsNot Nothing Then
                    sourceKey = beamKeys(record)
                    If Not cache.Try_Render_Ex_Get_Beam(floor.id, record.id, sourceKey, entry) Then entry = Nothing
                End If
                If entry Is Nothing Then
                    Dim snapshot As cSTR_RCB_RenderResult = Nothing
                    If prepared IsNot Nothing Then prepared.TryGetValue(record, snapshot)
                    Dim partialDrawing As KCS_DrawingObjectData = Nothing
                    Dim captureBeam As Action(Of KCS_DrawingObjectData) = Nothing
                    If captureDiagnostic IsNot Nothing Then captureBeam = Sub(items) partialDrawing = items
                    If Not Try_Render_Ex_Draw_Beam(record, textHeight, entry, messages, frameScale, snapshot, captureBeam) Then
                        If partialDrawing Is Nothing OrElse partialDrawing.Count = 0 Then Continue For
                        Dim partialBounds = RCB_Render_Ex_Get_Drawing_Bounds(partialDrawing)
                        If partialBounds.IsEmpty Then Continue For
                        entry = New cSTR_RCB_PreviewCacheEntry With {.Drawing = partialDrawing, .Bounds = partialBounds}
                    ElseIf cache IsNot Nothing Then
                        entry.SourceKey = sourceKey
                        Dim beamCacheKey As String = floor.id.ToString(CultureInfo.InvariantCulture) & ":" & record.id.ToString(CultureInfo.InvariantCulture)
                        pending(beamCacheKey) = entry
                    End If
                End If
                Dim drawing As KCS_DrawingObjectData = entry.Drawing
                If cache IsNot Nothing Then drawing = RCB_Render_Ex_Copy_Drawing(entry.Drawing)
                Dim bounds As Rect = entry.Bounds
                Dim renderOrigin As New cSTR_Point(0, nextTop - CDec(bounds.Bottom))
                RCB_Render_Ex_Translate_Drawing(drawing, renderOrigin)
                RCB_Render_Ex_Set_Beam_Identity(drawing, floor.id, record, renderOrigin)
                result.AddRange(drawing)
                nextTop -= CDec(bounds.Height) + rowSpacing
                If progressCallback IsNot Nothing Then
                    Dim completedMessage As String = "Đã render dầm " & record.Name & " [" & beamIndex.ToString() & "/" & beamTotal.ToString() & "]"
                    progressCallback(completedMessage, beamIndex, beamTotal)
                End If
            Next
            If messages.Count = 0 Then Return True
            If captureDiagnostic IsNot Nothing AndAlso result.Count > 0 Then captureDiagnostic(result)
            Return False
        Catch ex As Exception
            messages.Add("Không dựng được toàn bộ dầm của tầng: " & ex.Message)
            If captureDiagnostic IsNot Nothing AndAlso result.Count > 0 Then captureDiagnostic(result)
            result = New KCS_DrawingObjectData()
            Return False
        Finally
            SYS_ConfigBeam = previousBeam
            molRender.Data_Object = previousDrawing
            molRender.Section_Data_Object = previousSectionDrawing
            molRender.List_Region_Beam = previousBeamRegions
            molRender.List_Region_Support = previousSupportRegions
            molRender.List_Segment_Top = previousTopSegments
            molRender.List_Segment_Bottom = previousBottomSegments
            molRender.List_Beam_Rebar_Rendered = previousRenderedBars
            molRender.TextHeight_MID = previousTextHeight
            id_object = previousObjectId
        End Try
    End Function

    ''' <summary>Dựng một dầm Main hoàn chỉnh ở tọa độ cục bộ, gồm tiêu đề/ô mặt cắt/đường chuẩn; dùng chung cho preview có cache và caller dựng trực tiếp.</summary>
    Private Shared Function Try_Render_Ex_Draw_Beam(record As cSTR_Beam, textHeight As Decimal, ByRef entry As cSTR_RCB_PreviewCacheEntry, msg_error As List(Of String), frameScale As Integer, Optional snapshot As cSTR_RCB_RenderResult = Nothing, Optional captureDiagnostic As Action(Of KCS_DrawingObjectData) = Nothing) As Boolean
        entry = Nothing
        If record.RBSInput IsNot Nothing Then
            Dim notes As cSTR_RBS_NoteSettingsFile = Nothing
            Dim noteError As String = Nothing
            If Not clsRBS_NoteSettingsStore.TryLoad(clsRBS_NoteSettingsStore.GetFilePath(), notes, noteError) Then
                msg_error.Add(noteError)
                Return False
            End If
            Dim renderedSection As cSTR_RCB_RenderResult = Nothing
            Dim sectionErrors As New List(Of String)()
            If Not clsFunc_RBS.Try_Render_Record_Ex_Capture(record, notes, renderedSection, sectionErrors, captureDiagnostic) Then
                msg_error.AddRange(sectionErrors)
                Return False
            End If
            entry = New cSTR_RCB_PreviewCacheEntry With {.Drawing = renderedSection.Drawing, .PreviewDrawing = renderedSection.PreviewDrawing, .Bounds = renderedSection.Bounds}
            Return True
        End If
        Dim drawScale = clsFunc_RCB.Get_Sheet_View_Scale(record.Model, SYS_Config_Settings, False, frameScale)
        Dim sectionScale = clsFunc_RCB.Get_Sheet_View_Scale(record.Model, SYS_Config_Settings, True, frameScale)
        Dim model As cSTR_RCB_INFO
        If Try_Render_Ex_Can_Reuse_Snapshot(snapshot, drawScale, sectionScale) Then
            ' Tỷ lệ kế thừa và tỷ lệ đặt riêng có thể bằng nhau nhưng thuộc hai chữ ký số hiệu thép khác nhau.
            model = clsRCB_Project.Clone_Model(snapshot.RenderedModel)
        Else
            Dim input = clsRCB_Project.Clone_Model(record.Model)
            If clsFunc_RCB.Get_Draw_Scale(input, SYS_Config_Settings) <> drawScale Then
                input.DrawingScaleOverride = drawScale
            End If
            If input.SectionDrawingScaleOverride.GetValueOrDefault(SYS_Config_Settings.SectionDrawScale) <> sectionScale Then
                input.SectionDrawingScaleOverride = sectionScale
            End If
            Dim renderMessages As List(Of String) = Nothing
            If Not clsRCB_DesignerRender.Try_RCB_Render_Ex_Snapshot(input, SYS_Config_Settings, snapshot, renderMessages, Nothing, captureDiagnostic) Then
                For Each message In renderMessages
                    msg_error.Add("Dầm " & record.Name & ": " & message)
                Next
                Return False
            End If
            model = snapshot.RenderedModel
        End If
        clsRCB_DesignerRender.Apply_Rendered_Result(model, snapshot)
        Dim rendered = snapshot.Drawing
        textHeight = Get_TextHeight(drawScale)
        Dim designerResult As New cSTR_RCB_RenderResult With {
            .Drawing = rendered, .Sections = molRender.Section_Data_Object, .RenderedModel = model,
            .RenderedBars = molRender.List_Beam_Rebar_Rendered, .BeamRegions = molRender.List_Region_Beam,
            .SupportRegions = molRender.List_Region_Support, .TopSegments = molRender.List_Segment_Top,
            .BottomSegments = molRender.List_Segment_Bottom, .RenderMarks = model.RenderMarks}
        Dim drawing = RCB_Render_Ex_Copy_Drawing(rendered)
        RCB_Render_Ex_Keep_Axis_Names(drawing)
        Dim sections = RCB_Render_Ex_Copy_Drawing(molRender.Section_Data_Object)
        ' Kết quả Designer đã có DIM/trục và lớp lót; preview không chạy lại bước bố trí.
        Dim bounds = RCB_Render_Ex_Get_Drawing_Bounds(drawing)
        If bounds.IsEmpty Then
            msg_error.Add("Dầm " & record.Name & " chưa có đối tượng để dựng hình.")
            Return False
        End If
        Dim length = model.List_Beam.Sum(Function(span) span.Length)
        Dim simpleTypeId As Integer
        Dim simpleInput As cSTR_RCB_Type4QuickInput = Nothing
        Dim isSimpleBeam = clsRCB_SimpleBeamLayout.Try_Read_Input(model, simpleTypeId, simpleInput)
        If isSimpleBeam Then
            length = simpleInput.L
        End If
        Dim titleDetails As New List(Of String)()
        If SYS_Config_Settings.Misc.ShowElementQuantity Then
            titleDetails.Add("SL=" & record.Quantity.ToString(CultureInfo.InvariantCulture))
        End If
        If SYS_Config_Settings.Misc.ShowElementLength Then
            titleDetails.Add("L=" & length.KCS_mm_to_m & " m")
        End If
        If SYS_Config_Settings.Misc.ShowElementScale Then
            titleDetails.Add("TL 1:" & drawScale.ToString(CultureInfo.InvariantCulture))
        End If
        Dim title = "%%u" & record.Name
        Dim titleX As Decimal = 1000D
        Dim titleY As Decimal = CDec(bounds.Top) - 3 * textHeight
        Dim titleAlignment As ENUM_TextHAlign = ENUM_TextHAlign.Left
        If Not model.ShowDetachedLongitudinalBars AndAlso model.RenderMarks IsNot Nothing AndAlso model.RenderMarks.SimpleBeamTypeId > 0 AndAlso model.RenderMarks.SimpleBeamTitlePoint IsNot Nothing Then
            titleX = model.RenderMarks.SimpleBeamTitlePoint.X
            titleY = Math.Min(titleY, model.RenderMarks.SimpleBeamTitlePoint.Y)
            titleAlignment = ENUM_TextHAlign.Center
        End If
        If titleDetails.Count > 0 Then
            title &= " (" & String.Join(", ", titleDetails) & ")"
        End If
        Dim titleObject = RCB_Render_Ex_Add_Text(drawing, titleX, titleY, title, Get_TextHeight_MID(drawScale), titleAlignment)
        titleObject.layer = ENUM_DrawingObjectLayer.TEXT_TCK
        titleObject.xdata = "RCB_BEAM_TITLE"
        Try
            clsRCB_SplitPresentation.Validate_Render_Layout(drawing, drawScale)
        Catch ex As InvalidOperationException When captureDiagnostic IsNot Nothing
            msg_error.Add("Dầm " & record.Name & ": " & ex.Message)
            captureDiagnostic(clsRCB_DrawingXData.Capture_Diagnostic_Drawing(drawing, ex, drawScale))
            Return False
        End Try
        Dim sectionMessages As List(Of String) = Nothing
        Dim sectionGroups = clsRCB_SectionLayout.Collect(model, molRender.List_Beam_Rebar_Rendered, molRender.List_Region_Beam, sectionMessages)
        If sectionMessages.Count > 0 Then
            Throw New InvalidOperationException(String.Join(Environment.NewLine, sectionMessages))
        End If
        RCB_Render_Ex_Add_Non_Print_Guides(drawing, textHeight)
        RCB_Render_Ex_Arrange_Sections(drawing, sections, drawScale, sectionGroups)
        clsRCB_RebarJoin.Append_To_Sheet(drawing, designerResult, record.Name, SYS_Config_Settings)
        If Not isSimpleBeam Then clsRCB_FloorRenderer.Try_Render_Ex_Set_Full_Beam_Text_Styles(drawing)
        bounds = RCB_Render_Ex_Get_Drawing_Bounds(drawing)
        entry = New cSTR_RCB_PreviewCacheEntry With {.Drawing = drawing, .Bounds = bounds, .DesignerResult = designerResult}
        Return True
    End Function

    Private Shared Function Try_Render_Ex_Can_Reuse_Snapshot(snapshot As cSTR_RCB_RenderResult, drawScale As Integer, sectionScale As Integer) As Boolean
        If snapshot Is Nothing OrElse snapshot.RenderedModel Is Nothing OrElse snapshot.RenderMarks Is Nothing Then Return False
        If snapshot.Drawing Is Nothing OrElse snapshot.Sections Is Nothing Then Return False
        Dim model = snapshot.RenderedModel
        If clsFunc_RCB.Get_Draw_Scale(model, SYS_Config_Settings) <> drawScale Then Return False
        If model.SectionDrawingScaleOverride.GetValueOrDefault(SYS_Config_Settings.SectionDrawScale) <> sectionScale Then Return False
        Return String.Equals(snapshot.RenderMarks.SourceKey, clsRCB_RebarMarks.Get_Source_Key(model, SYS_Config_Settings), StringComparison.Ordinal)
    End Function

    ''' <summary>
    ''' Trả khung bao đầy đủ của bản xem trước, kể cả các thành phần được dựng ra từ đối tượng kích thước.
    ''' </summary>
    Public Shared Function Get_Preview_Bounds(drawing As KCS_DrawingObjectData) As Rect
        Return Global.kcs_rcb_core.clsRCB_FloorRenderer.Get_Preview_Bounds(drawing)
    End Function

#Region "Helper"
    ''' <summary>Bỏ vòng và chữ ID phía trên của trục trong bản sao View chính; giữ tên phía dưới, đường trục và metadata, không sửa drawing Designer.</summary>
    Private Shared Sub RCB_Render_Ex_Keep_Axis_Names(drawing As KCS_DrawingObjectData)
        Global.kcs_rcb_core.clsRCB_FloorRenderer.RCB_Render_Ex_Keep_Axis_Names(drawing)
    End Sub

    ''' <summary>
    ''' Bổ sung đường chuẩn phía trên hình dọc trong View chính; khung chia ô được dựng cùng hàng mặt cắt. Chỉ thêm nét hiển thị, không sửa model hoặc drawing Designer.
    ''' </summary>
    Private Shared Sub RCB_Render_Ex_Add_Non_Print_Guides(drawing As KCS_DrawingObjectData, textHeight As Decimal)
        Dim beamPoints = molRender.List_Region_Beam.SelectMany(Function(region) region).ToList()
        If beamPoints.Count > 0 Then
            Dim horizontalPoints As New List(Of cSTR_Point)(beamPoints)
            For Each support In molRender.List_Region_Support
                horizontalPoints.AddRange(support)
            Next
            Dim leftX As Decimal = horizontalPoints.Min(Function(point) point.X) - 925D
            Dim rightX As Decimal = horizontalPoints.Max(Function(point) point.X)
            Dim guideY As Decimal = beamPoints.Max(Function(point) point.Y) + 8.8D * textHeight
            Dim guide As cSTR_DrawingLine = drawing.Add_Line(leftX, guideY, rightX, guideY, ENUM_DrawingObjectLayer.KHONG_IN)
            guide.xdata = "RCB_NON_PRINT_ELEVATION_GUIDE"
            guide.stroke_color = ENUM_Color.Gray
            guide.line_thickness = ENUM_LineThickness.Thin
            guide.is_ForSelectObject = False
            guide.is_NotForCAD = True
        End If

    End Sub

    ''' <summary>
    ''' Dựng vùng bê tông lót liên tục theo biên dưới dầm, sử dụng chiều dày và phần mở rộng trong thiết lập chung.
    ''' </summary>
    Friend Shared Sub RCB_Render_Ex_Add_Foundation(drawing As KCS_DrawingObjectData, model As cSTR_RCB_INFO)
        Global.kcs_rcb_core.clsRCB_FloorRenderer.RCB_Render_Ex_Add_Foundation(drawing, model)
    End Sub

    ''' <summary>
    ''' Xếp mặt cắt theo các ô RCB_NET tiếp giáp, đỉnh ô cùng cao độ; dùng công thức khung RBS, không nới theo chữ. Chỉ dịch bản sao Main, giữ vị trí tương đối của hình/DIM/ghi chú và tên trong mỗi ô.
    ''' </summary>
    Private Shared Sub RCB_Render_Ex_Arrange_Sections(drawing As KCS_DrawingObjectData, sections As KCS_DrawingObjectData, elevationScale As Integer, sectionGroups As List(Of cSTR_RCB_Section_Group))
        Global.kcs_rcb_core.clsRCB_FloorRenderer.RCB_Render_Ex_Arrange_Sections(drawing, sections, elevationScale, sectionGroups,
            Sub(groupKey As String, cell As Rect)
                Dim frame = drawing.Add_Rectangule(cell.Left, cell.Top, cell.Right, cell.Bottom, ENUM_DrawingObjectLayer.KHONG_IN)
                frame.xdata = groupKey & "|RCB_NON_PRINT_SECTION_FRAME"
                frame.stroke_color = ENUM_Color.Gray
                frame.line_thickness = ENUM_LineThickness.Thin
                frame.is_closed = True
                frame.is_ForSelectObject = False
                frame.is_NotForCAD = True
            End Sub)
    End Sub

    ''' <summary>
    ''' Sao chép sâu từng kiểu đối tượng được hỗ trợ để sắp bản vẽ độc lập; báo lỗi nếu gặp đối tượng chưa có cách sao chép.
    ''' </summary>
    Friend Shared Function RCB_Render_Ex_Copy_Drawing(source As KCS_DrawingObjectData) As KCS_DrawingObjectData
        Return Global.kcs_rcb_core.clsRCB_FloorRenderer.RCB_Render_Ex_Copy_Drawing(source)
    End Function

    ''' <summary>Chuyển tiếp API renderer hiện có sang dịch vụ quy tắc ghi chú cốt thép.</summary>
    Friend Shared Function Layout_Full_Beam_Notes(drawing As KCS_DrawingObjectData, msg_error As List(Of String)) As Boolean
        Return Global.kcs_rcb_core.clsRCB_FloorRenderer.Layout_Full_Beam_Notes(drawing, msg_error)
    End Function

    ''' <summary>Chuyển tiếp API renderer hiện có sang dịch vụ quy tắc ghi chú cốt thép.</summary>
    Friend Shared Function RCB_Render_Ex_Note_Bounds(item As cSTR_DrawingObject) As Rect
        Return Global.kcs_rcb_core.clsRCB_FloorRenderer.RCB_Render_Ex_Note_Bounds(item)
    End Function

    ''' <summary>Chuyển tiếp API renderer hiện có sang dịch vụ quy tắc ghi chú cốt thép.</summary>
    Friend Shared Sub RCB_Render_Ex_Note_Text_Gap(text As cSTR_DrawingText, shelfY As Decimal, gap As Decimal)
        Global.kcs_rcb_core.clsRCB_FloorRenderer.RCB_Render_Ex_Note_Text_Gap(text, shelfY, gap)
    End Sub

    ''' <summary>Chuyển tiếp API renderer hiện có sang dịch vụ quy tắc ghi chú cốt thép.</summary>
    Friend Shared Function RCB_Render_Ex_Get_Local_Beam_Face(x As Decimal, layer As ENUM_Beam_Bar_Layer, Optional spanIndex As Integer = -1) As Decimal
        Return Global.kcs_rcb_core.clsRCB_FloorRenderer.RCB_Render_Ex_Get_Local_Beam_Face(x, layer, spanIndex)
    End Function

    ''' <summary>
    ''' Thêm chữ căn giữa theo chiều đứng vào bản vẽ chi tiết và tắt khả năng chọn đối tượng chữ đó.
    ''' </summary>
    Private Shared Function RCB_Render_Ex_Add_Text(drawing As KCS_DrawingObjectData, x As Decimal, y As Decimal, text As String, height As Decimal, alignment As ENUM_TextHAlign) As cSTR_DrawingText
        Return Global.kcs_rcb_core.clsRCB_FloorRenderer.RCB_Render_Ex_Add_Text(drawing, x, y, text, height, alignment)
    End Function

    ''' <summary>
    ''' Hợp nhất khung bao các đối tượng, dựng riêng các thành phần kích thước để tính đúng phần chân, đường và chữ của kích thước.
    ''' </summary>
    Private Shared Function RCB_Render_Ex_Get_Drawing_Bounds(drawing As KCS_DrawingObjectData) As Rect
        Return Global.kcs_rcb_core.clsRCB_FloorRenderer.RCB_Render_Ex_Get_Drawing_Bounds(drawing)
    End Function

    ''' <summary>
    ''' Dịch tọa độ toàn bộ bản vẽ theo độ lệch yêu cầu và chỉ dịch một lần những điểm được nhiều đối tượng dùng chung.
    ''' </summary>
    Friend Shared Sub RCB_Render_Ex_Translate_Drawing(drawing As KCS_DrawingObjectData, offset As cSTR_Point)
        Global.kcs_rcb_core.clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(drawing, offset)
    End Sub

    ''' <summary>
    ''' Giữ tiền tố tầng/dầm và định danh chọn của bản xem trước; bổ sung BeamId, BeamName, FloorId sau XData chi tiết cho mọi đối tượng của dầm.
    ''' </summary>
    Private Shared Sub RCB_Render_Ex_Set_Beam_Identity(drawing As KCS_DrawingObjectData, floorId As Integer, beam As cSTR_Beam, Optional renderOrigin As cSTR_Point = Nothing)
        Global.kcs_rcb_core.clsRCB_FloorRenderer.RCB_Render_Ex_Set_Beam_Identity(drawing, floorId, beam, renderOrigin)
    End Sub
#End Region
End Class




