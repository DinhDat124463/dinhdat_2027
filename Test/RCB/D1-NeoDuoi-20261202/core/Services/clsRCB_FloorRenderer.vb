Imports System.Collections.Generic
Imports System.Globalization
Imports System.Linq
Imports System.Windows
Imports kcs_common.clsFunc_JSON
Imports kcs_common.clsSYS_VAR
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Ghép bản vẽ dầm và tầng bằng cùng đầu ra RCB, giữ hình học và metadata độc lập với giao diện hoặc bộ nhớ đệm preview.</summary>
Public Class clsRCB_FloorRenderer
    ''' <summary>Dựng và ghép các dầm của một tầng từ bản sao, giữ thứ tự và bố cục hiện có; không dùng cache hoặc thêm đường chuẩn chỉ phục vụ preview.</summary>
    Public Shared Function Try_Render(floor As cSTR_Floor, ByRef result As KCS_DrawingObjectData, ByRef msg_error As List(Of String), Optional progressCallback As Action(Of String, Integer, Integer) = Nothing) As Boolean
        result = New KCS_DrawingObjectData()
        If msg_error Is Nothing Then
            msg_error = New List(Of String)()
        Else
            msg_error.Clear()
        End If
        If floor Is Nothing OrElse floor.Beams Is Nothing Then
            msg_error.Add("Chưa có tầng để dựng toàn bộ dầm.")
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
            Dim beamTotal As Integer = floor.Beams.Count
            Dim beamIndex As Integer = 0
            For Each record In floor.Beams
                beamIndex += 1
                If record Is Nothing OrElse (record.Model Is Nothing AndAlso record.RBSInput Is Nothing) Then
                    msg_error.Add("Tầng có dầm chưa có dữ liệu hình học và cốt thép.")
                    Continue For
                End If
                If progressCallback IsNot Nothing Then
                    Dim renderMessage As String = "Đang render mặt đứng, cốt thép và mặt cắt dầm " & record.Name & " [" & beamIndex.ToString() & "/" & beamTotal.ToString() & "]"
                    progressCallback(renderMessage, beamIndex - 1, beamTotal)
                End If
                Dim entry As cSTR_RCB_RenderResult = Nothing
                If Not Try_Render_Ex_Draw_Beam(record, textHeight, entry, msg_error) Then
                    Continue For
                End If
                Dim drawing As KCS_DrawingObjectData = entry.Drawing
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
            Return msg_error.Count = 0
        Catch ex As Exception
            msg_error.Add("Không dựng được toàn bộ dầm của tầng: " & ex.Message)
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

    ''' <summary>Dựng dầm ở tọa độ cục bộ, ghép tên và mặt đứng. Nguồn chia có thể bỏ hàng mặt cắt và giữ mốc chân DIM cục bộ từng gối.</summary>
    Friend Shared Function Try_Render_Ex_Draw_Beam(record As cSTR_Beam, textHeight As Decimal, ByRef entry As cSTR_RCB_RenderResult, msg_error As List(Of String), Optional includeSections As Boolean = True, Optional useLocalLowerOrigins As Boolean = False) As Boolean
        entry = Nothing
        If record.RBSInput IsNot Nothing Then
            If Not includeSections Then
                msg_error.Add("Dầm " & record.Name & " chỉ có mặt cắt, chưa có hình dọc để chia.")
                Return False
            End If
            Dim sectionErrors As New List(Of String)()
            Dim success = clsFunc_RBS.Try_Render_Record(record, clsFunc_RCB.Current_Note_Settings, entry, sectionErrors)
            msg_error.AddRange(sectionErrors)
            Return success
        End If
        Dim model = clsRCB_Project.Clone_Model(record.Model)
        If includeSections Then
            model.DrawingScaleOverride = clsFunc_RCB.Get_Sheet_View_Scale(model, SYS_Config_Settings, False)
            model.SectionDrawingScaleOverride = clsFunc_RCB.Get_Sheet_View_Scale(model, SYS_Config_Settings, True)
        End If
        Dim drawScale As Integer = clsFunc_RCB.Get_Draw_Scale(model, SYS_Config_Settings)
        textHeight = Get_TextHeight(drawScale)
        Dim rendered As KCS_DrawingObjectData = Nothing
        Dim renderMessages As List(Of String) = Nothing
        If Not clsFunc_RCB.Try_RCB_Render(model, rendered, renderMessages, useLocalLowerOrigins:=useLocalLowerOrigins) Then
            If renderMessages IsNot Nothing Then
                For Each message In renderMessages
                    msg_error.Add("Dầm " & record.Name & ": " & message)
                Next
            End If
            Return False
        End If
        Dim drawing = RCB_Render_Ex_Copy_Drawing(rendered)
        RCB_Render_Ex_Keep_Axis_Names(drawing)
        ' Lõi render đã bố trí DIM/trục và lớp lót; caller chỉ ghép tên, mặt cắt và bảng thống kê.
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
        clsRCB_SplitPresentation.Validate_Render_Layout(drawing, drawScale)
        If includeSections Then
            Dim sections = RCB_Render_Ex_Copy_Drawing(molRender.Section_Data_Object)
            Dim sectionMessages As List(Of String) = Nothing
            Dim sectionGroups = clsRCB_SectionLayout.Collect(model, molRender.List_Beam_Rebar_Rendered, molRender.List_Region_Beam, sectionMessages)
            If sectionMessages.Count > 0 Then
                Throw New InvalidOperationException(String.Join(Environment.NewLine, sectionMessages))
            End If
            RCB_Render_Ex_Arrange_Sections(drawing, sections, drawScale, sectionGroups)
        End If
        If Not isSimpleBeam Then Try_Render_Ex_Set_Full_Beam_Text_Styles(drawing)
        If includeSections Then
            If SYS_Config_Settings.Misc.InsertRebarJoinDetails Then
                Dim detailSource As New cSTR_RCB_RenderResult With {
                    .RenderedModel = model, .RenderedBars = molRender.List_Beam_Rebar_Rendered,
                    .BeamRegions = molRender.List_Region_Beam, .SupportRegions = molRender.List_Region_Support}
                clsRCB_RebarJoin.Append_To_Sheet(drawing, detailSource, record.Name, SYS_Config_Settings)
            End If
            clsRCB_RebarSchedule.Append_To_Sheet(drawing, model, record.Name, record.Quantity, molRender.List_Beam_Rebar_Rendered, molRender.List_Region_Beam)
        End If
        bounds = RCB_Render_Ex_Get_Drawing_Bounds(drawing)
        entry = New cSTR_RCB_RenderResult With {
            .Drawing = drawing, .Bounds = bounds,
            .RenderedModel = model,
            .RenderedBars = New List(Of cSTR_Beam_Bar_Rendered_Info)(molRender.List_Beam_Rebar_Rendered),
            .BeamRegions = molRender.List_Region_Beam, .SupportRegions = molRender.List_Region_Support}
        Return True
    End Function

    Friend Shared Sub Try_Render_Ex_Set_Full_Beam_Text_Styles(drawing As KCS_DrawingObjectData)
        For Each textObject As cSTR_DrawingText In drawing.OfType(Of cSTR_DrawingText)()
            Select Case textObject.layer
                Case ENUM_DrawingObjectLayer.TEXT_TCK, ENUM_DrawingObjectLayer.TEXT_TMCS
                    textObject.text_style_cad = "KCS_BIGTEXT"
                Case Else
                    textObject.text_style_cad = "KCS_SMTEXT"
            End Select
        Next
    End Sub

    ''' <summary>
    ''' Trả khung bao đầy đủ của bản xem trước, kể cả các thành phần được dựng ra từ đối tượng kích thước.
    ''' </summary>
    Public Shared Function Get_Preview_Bounds(drawing As KCS_DrawingObjectData) As Rect
        Return RCB_Render_Ex_Get_Drawing_Bounds(drawing)
    End Function

    ''' <summary>Bỏ ID trên của trục trong bản sao View chính và rút đầu trục đến đỉnh đường gióng DIM trên tại tim trục.</summary>
    Friend Shared Sub RCB_Render_Ex_Keep_Axis_Names(drawing As KCS_DrawingObjectData)
        Dim axisLines = drawing.OfType(Of cSTR_DrawingLine)().Where(Function(item) item.layer = ENUM_DrawingObjectLayer.AXIS AndAlso Not String.IsNullOrEmpty(item.xdata) AndAlso item.xdata.StartsWith("RCB_AXIS_", StringComparison.Ordinal)).ToList()
        If axisLines.Count = 0 Then Return
        Dim upperWitnessTips = RCB_Render_Ex_Keep_Axis_Names_Ex_Get_Upper_Witness_Tips(drawing)
        For Each axisLine In axisLines
            Dim idY = Math.Max(axisLine.start_point.Y, axisLine.end_point.Y)
            Dim axisObjects = drawing.Where(Function(item) item.xdata = axisLine.xdata).ToList()
            For Each item In axisObjects
                Dim circle = TryCast(item, cSTR_DrawingCircle)
                If circle IsNot Nothing AndAlso circle.layer = ENUM_DrawingObjectLayer.AXIS_CIRCLE Then
                    If Math.Abs(circle.center_point.Y - idY) <= 0.001D Then drawing.Remove(item)
                End If
                Dim label = TryCast(item, cSTR_DrawingText)
                If label IsNot Nothing AndAlso label.layer = ENUM_DrawingObjectLayer.AXIS_LABEL Then
                    If Math.Abs(label.insertPoint.Y - idY) <= 0.001D Then drawing.Remove(item)
                End If
            Next
            Dim upperPoint = axisLine.end_point
            Dim lowerPoint = axisLine.start_point
            If axisLine.start_point.Y > axisLine.end_point.Y Then
                upperPoint = axisLine.start_point
                lowerPoint = axisLine.end_point
            End If
            Dim witnessTop = upperWitnessTips.Where(Function(point) Math.Abs(point.X - upperPoint.X) <= 0.001D).
                Select(Function(point) point.Y).DefaultIfEmpty(idY).Max()
            If witnessTop > lowerPoint.Y AndAlso witnessTop < idY Then upperPoint.Y = witnessTop
        Next
    End Sub

    ''' <summary>Lấy đầu nét gióng đi lên từ primitive DIM ngang, gồm phần vượt đường DIM do renderer chung dựng.</summary>
    Private Shared Function RCB_Render_Ex_Keep_Axis_Names_Ex_Get_Upper_Witness_Tips(drawing As KCS_DrawingObjectData) As List(Of cSTR_Point)
        Dim tips As New List(Of cSTR_Point)()
        For Each dimension In drawing.OfType(Of cSTR_DrawingDIM)()
            If Math.Abs(dimension.y1 - dimension.y2) > 0.001D Then Continue For
            Select Case dimension.type
                Case ENUM_DrawingObjectType.Dimension, ENUM_DrawingObjectType.Dimension_X, ENUM_DrawingObjectType.Dimension_X_Continuous
                    For Each line In clsRCB_DimensionLayout.Create_Preview(dimension).OfType(Of cSTR_DrawingLine)()
                        If line.layer <> ENUM_DrawingObjectLayer.DIM OrElse Math.Abs(line.start_point.X - line.end_point.X) > 0.001D Then Continue For
                        If line.end_point.Y > line.start_point.Y Then tips.Add(line.end_point)
                    Next
            End Select
        Next
        Return tips
    End Function

    ''' <summary>
    ''' Dựng vùng bê tông lót liên tục theo biên dưới dầm, sử dụng chiều dày và phần mở rộng trong thiết lập chung.
    ''' </summary>
    Friend Shared Sub RCB_Render_Ex_Add_Foundation(drawing As KCS_DrawingObjectData, model As cSTR_RCB_INFO)
        If drawing Is Nothing OrElse model Is Nothing OrElse Not model.IsFoundationBeam OrElse molRender.List_Segment_Bottom.Count = 0 Then
            Return
        End If
        Dim blindingThickness As Decimal = SYS_KCS_CONFIG_Detail_LotMong_T1
        Dim blindingProjection As Decimal = SYS_KCS_CONFIG_Detail_LotMong_T2
        If blindingThickness <= 0 Then Return
        Dim segments = molRender.List_Segment_Bottom.OrderBy(Function(segment) Math.Min(segment.StartPoint.X, segment.EndPoint.X)).ToList()
        Dim topPoints As New List(Of cSTR_Point)()
        Dim firstSegment = segments.First()
        Dim firstPoint = If(firstSegment.StartPoint.X <= firstSegment.EndPoint.X, firstSegment.StartPoint, firstSegment.EndPoint)
        Dim leftFoundationX As Decimal = firstPoint.X - Math.Max(0, blindingProjection)
        If molRender.List_Region_Support.Count > 0 AndAlso molRender.List_Region_Support.First().Count > 0 Then leftFoundationX = molRender.List_Region_Support.First().Min(Function(point) point.X) - Math.Max(0, blindingProjection)
        topPoints.Add(New cSTR_Point(leftFoundationX, firstPoint.Y))
        topPoints.Add(New cSTR_Point(firstPoint.X, firstPoint.Y))
        Dim currentPoint As New cSTR_Point(firstPoint.X, firstPoint.Y)
        For Each segment In segments
            Dim startPoint = If(segment.StartPoint.X <= segment.EndPoint.X, segment.StartPoint, segment.EndPoint)
            Dim endPoint = If(segment.StartPoint.X <= segment.EndPoint.X, segment.EndPoint, segment.StartPoint)
            If startPoint.X > currentPoint.X Then
                Dim supportBottom As Decimal = Math.Min(currentPoint.Y, startPoint.Y)
                topPoints.Add(New cSTR_Point(currentPoint.X, supportBottom))
                topPoints.Add(New cSTR_Point(startPoint.X, supportBottom))
            End If
            If startPoint.X <> currentPoint.X OrElse startPoint.Y <> currentPoint.Y Then topPoints.Add(New cSTR_Point(startPoint.X, startPoint.Y))
            topPoints.Add(New cSTR_Point(endPoint.X, endPoint.Y))
            currentPoint = New cSTR_Point(endPoint.X, endPoint.Y)
        Next
        Dim rightFoundationX As Decimal = currentPoint.X + Math.Max(0, blindingProjection)
        If molRender.List_Region_Support.Count > 0 AndAlso molRender.List_Region_Support.Last().Count > 0 Then rightFoundationX = molRender.List_Region_Support.Last().Max(Function(point) point.X) + Math.Max(0, blindingProjection)
        topPoints.Add(New cSTR_Point(rightFoundationX, currentPoint.Y))
        Dim foundationPoints As New List(Of cSTR_Point)(topPoints)
        For Each point In topPoints.AsEnumerable().Reverse()
            foundationPoints.Add(New cSTR_Point(point.X, point.Y - blindingThickness))
        Next
        Dim hatch = drawing.Add_Hatch(foundationPoints, ENUM_HatchName.BTLOT, ENUM_DrawingObjectLayer.HATCH, clsFunc_RCB.Get_Draw_Scale(model, SYS_Config_Settings))
        hatch.fill_brush = ENUM_Color.LightYellow
        hatch.opacity = 0.22
        hatch.xdata = "RCB_FOUNDATION"
        drawing.Add_Polyline(foundationPoints, ENUM_DrawingObjectLayer.BORDER, "RCB_FOUNDATION", Nothing, True)
    End Sub

    ''' <summary>
    ''' Xếp mặt cắt cùng đỉnh bê tông trong các ô bằng nhau, mép trái hàng ô trùng bounds hình dọc; lấy bounds thực và khung RBS lớn nhất, giữ tên/DIM và chỉ tịnh tiến nguyên cụm hình học.
    ''' </summary>
    Friend Shared Sub RCB_Render_Ex_Arrange_Sections(drawing As KCS_DrawingObjectData, sections As KCS_DrawingObjectData, elevationScale As Integer, sectionGroups As List(Of cSTR_RCB_Section_Group), Optional sectionFrame As Action(Of String, Rect) = Nothing)
        If sections.Count = 0 Then
            Return
        End If
        Dim textHeight = Get_TextHeight(elevationScale)
        Dim groups = sections.GroupBy(Function(item) item.xdata).ToList()
        Dim drawingBounds = RCB_Render_Ex_Get_Drawing_Bounds(drawing)
        Dim headerSpace As Double = CDbl(4D * textHeight)
        Dim headerSpaces As New Dictionary(Of Integer, Double)()
        For Each section In sectionGroups
            Dim scale = section.DrawingInfo.DrawingConfig.DrawScale
            Dim label = clsRCB_EditorTheme.Create_Scale_Label("MẶT CẮT NGANG", scale)
            Dim clearance = CDbl(kcs_common.Helper_KCSConfig.Get_TextHeight(scale))
            headerSpace = Math.Max(headerSpace, label.Bounds.Height + 2D * clearance)
        Next
        Dim rowTopY As Decimal = CDec(drawingBounds.Top - headerSpace)
        Dim drawingsBySection As New Dictionary(Of String, KCS_DrawingObjectData)()
        Dim centersBySection As New Dictionary(Of String, Decimal)()
        Dim halfWidth As Double = 0
        Dim upperOffset As Double = 0
        Dim lowerOffset As Double = 0
        For Each group In groups
            Dim groupDrawing As New KCS_DrawingObjectData()
            groupDrawing.AddRange(group)
            Dim caption = groupDrawing.OfType(Of cSTR_DrawingText)().FirstOrDefault(Function(item) item.layer = ENUM_DrawingObjectLayer.TEXT_TMCS)
            If caption Is Nothing Then Throw New InvalidOperationException("Mặt cắt chưa có tên để sắp xếp trong bản vẽ dầm.")
            Dim section = sectionGroups.FirstOrDefault(Function(item) group.Key = "RCB_SECTION_" & item.Id.ToString(CultureInfo.InvariantCulture))
            If section Is Nothing Then Throw New InvalidOperationException("Không tìm thấy tiết diện của ô mặt cắt " & group.Key & ".")
            Dim info = section.DrawingInfo
            Dim referenceCell = molFunc_RBS.Get_Section_Frame_Bounds(info.Section, 1D, 0D, 0D)
            Dim displayFactor = CDbl(elevationScale) / info.DrawingConfig.DrawScale
            Dim cell = Rect.Transform(referenceCell, New Media.Matrix(displayFactor, 0D, 0D, displayFactor, 0D, 0D))
            Dim content As New KCS_DrawingObjectData()
            content.AddRange(groupDrawing.Where(Function(item) item.layer <> ENUM_DrawingObjectLayer.KHONG_IN))
            Dim bounds = RCB_Render_Ex_Get_Drawing_Bounds(clsRCB_DrawingXData.Create_Preview_Drawing(content))
            halfWidth = Math.Max(halfWidth, cell.Width / 2D)
            upperOffset = Math.Max(upperOffset, cell.Bottom)
            lowerOffset = Math.Min(lowerOffset, cell.Top)
            If Not bounds.IsEmpty Then
                halfWidth = Math.Max(halfWidth, Math.Max(CDbl(caption.insertPoint.X) - bounds.Left, bounds.Right - CDbl(caption.insertPoint.X)) + 2D * CDbl(textHeight))
                upperOffset = Math.Max(upperOffset, bounds.Bottom + 2D * CDbl(textHeight))
                lowerOffset = Math.Min(lowerOffset, bounds.Top - 2D * CDbl(textHeight))
            End If
            drawingsBySection.Add(group.Key, groupDrawing)
            centersBySection.Add(group.Key, caption.insertPoint.X)
        Next
        Dim cellWidth As Decimal = CDec(2D * halfWidth)
        Dim sectionTopY As Decimal = rowTopY - CDec(upperOffset)
        Dim nextCenterX As Decimal = CDec(drawingBounds.Left + halfWidth)
        For Each group In groups
            Dim groupDrawing = drawingsBySection(group.Key)
            RCB_Render_Ex_Translate_Drawing(groupDrawing, New cSTR_Point(nextCenterX - centersBySection(group.Key), sectionTopY))
            Dim cell As New Rect(CDbl(nextCenterX) - halfWidth, CDbl(sectionTopY) + lowerOffset, CDbl(cellWidth), upperOffset - lowerOffset)
            If sectionFrame IsNot Nothing Then sectionFrame(group.Key, cell)
            nextCenterX += cellWidth
        Next
        drawing.AddRange(sections)
    End Sub

    ''' <summary>
    ''' Sao chép sâu từng kiểu đối tượng được hỗ trợ để sắp bản vẽ độc lập; báo lỗi nếu gặp đối tượng chưa có cách sao chép.
    ''' </summary>
    Friend Shared Function RCB_Render_Ex_Copy_Drawing(source As KCS_DrawingObjectData) As KCS_DrawingObjectData
        Return clsRCB_DrawingXData.Copy_Primitives(source)
    End Function

    ''' <summary>Sao chép đầy đủ các kiểu tổng hợp/kiểu con bằng đường JSON hiện có; kiểu primitive chuẩn dùng lõi tường minh.</summary>
    Friend Shared Function RCB_Render_Ex_Copy_Drawing_Ex_Composite(source As KCS_DrawingObjectData) As KCS_DrawingObjectData
        Dim result As New KCS_DrawingObjectData()
        For Each item In source
            Dim copied As cSTR_DrawingObject = Nothing
            If TypeOf item Is cSTR_DrawingLine Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingLine))
            ElseIf TypeOf item Is cSTR_DrawingBlock Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingBlock))
            ElseIf TypeOf item Is cSTR_DrawingBreakLine Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingBreakLine))
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_ConcreteColumn Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingStructureElement_ConcreteColumn))
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_Rebar Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingStructureElement_Rebar))
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_Stirrup_Round Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingStructureElement_Stirrup_Round))
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_Stirrup_C Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingStructureElement_Stirrup_C))
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_RebarNode Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingStructureElement_RebarNode))
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_RebarTag_Type1 Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingStructureElement_RebarTag_Type1))
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_STRIP Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingStructureElement_STRIP))
            ElseIf TypeOf item Is cSTR_DrawingPolyline Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingPolyline))
            ElseIf TypeOf item Is cSTR_DrawingPolygon Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingPolygon))
            ElseIf TypeOf item Is cSTR_DrawingHatch Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingHatch))
            ElseIf TypeOf item Is cSTR_DrawingCircle Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingCircle))
            ElseIf TypeOf item Is cSTR_DrawingLevelSymbol Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingLevelSymbol))
            ElseIf TypeOf item Is cSTR_DrawingText Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingText))
            ElseIf TypeOf item Is cSTR_DrawingLeader Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingLeader))
            ElseIf TypeOf item Is cSTR_DrawingDIM Then
                copied = JSON_Make_Copy(DirectCast(item, cSTR_DrawingDIM))
            End If
            If copied Is Nothing Then
                Throw New InvalidOperationException("Không sao chép được đối tượng " & item.GetType().Name & " của hình dầm.")
            End If
            result.Add(copied)
        Next
        Return result
    End Function

    ''' <summary>Chuyển tiếp API renderer hiện có sang dịch vụ quy tắc ghi chú cốt thép.</summary>
    Friend Shared Function Layout_Full_Beam_Notes(drawing As KCS_DrawingObjectData, msg_error As List(Of String)) As Boolean
        Return clsRCB_RebarNotes.Layout_Notes(drawing, msg_error)
    End Function

    ''' <summary>Chuyển tiếp API renderer hiện có sang dịch vụ quy tắc ghi chú cốt thép.</summary>
    Friend Shared Function RCB_Render_Ex_Note_Bounds(item As cSTR_DrawingObject) As Rect
        Return clsRCB_RebarNotes.Get_Note_Bounds(item)
    End Function

    ''' <summary>Chuyển tiếp API renderer hiện có sang dịch vụ quy tắc ghi chú cốt thép.</summary>
    Friend Shared Sub RCB_Render_Ex_Note_Text_Gap(text As cSTR_DrawingText, shelfY As Decimal, gap As Decimal)
        clsRCB_RebarNotes.Set_Text_Gap(text, shelfY, gap)
    End Sub

    ''' <summary>Chuyển tiếp API renderer hiện có sang dịch vụ quy tắc ghi chú cốt thép.</summary>
    Friend Shared Function RCB_Render_Ex_Get_Local_Beam_Face(x As Decimal, layer As ENUM_Beam_Bar_Layer, Optional spanIndex As Integer = -1) As Decimal
        Return clsRCB_RebarNotes.Get_Local_Beam_Face(x, layer, spanIndex)
    End Function

    ''' <summary>
    ''' Thêm chữ căn giữa theo chiều đứng vào bản vẽ chi tiết và tắt khả năng chọn đối tượng chữ đó.
    ''' </summary>
    Friend Shared Function RCB_Render_Ex_Add_Text(drawing As KCS_DrawingObjectData, x As Decimal, y As Decimal, text As String, height As Decimal, alignment As ENUM_TextHAlign) As cSTR_DrawingText
        Dim item = drawing.Add_Text(New cSTR_Point(x, y), text, height, 0, ENUM_TextVAlign.Middle, alignment, ENUM_DrawingObjectLayer.TEXT)
        item.is_ForSelectObject = False
        Return item
    End Function

    ''' <summary>
    ''' Hợp nhất khung bao các đối tượng, dựng riêng các thành phần kích thước để tính đúng phần chân, đường và chữ của kích thước.
    ''' </summary>
    Friend Shared Function RCB_Render_Ex_Get_Drawing_Bounds(drawing As KCS_DrawingObjectData) As Rect
        Dim bounds = Rect.Empty
        If drawing Is Nothing Then
            Return bounds
        End If
        For Each item In drawing
            If TypeOf item Is cSTR_DrawingDIM Then
                Dim dimensionDrawing = clsRCB_DimensionLayout.Create_Preview(DirectCast(item, cSTR_DrawingDIM))
                For Each part In dimensionDrawing
                    bounds.Union(clsRCB_TextMeasure.Get_Bounds(part))
                Next
            ElseIf TypeOf item Is cSTR_DrawingBlock Then
                Dim symbol = clsRCB_Elevation.Create_Block_Preview(DirectCast(item, cSTR_DrawingBlock))
                If symbol Is Nothing Then
                    bounds.Union(clsRCB_TextMeasure.Get_Bounds(item))
                Else
                    For Each part In symbol
                        bounds.Union(clsRCB_TextMeasure.Get_Bounds(part))
                    Next
                End If
            Else
                bounds.Union(clsRCB_TextMeasure.Get_Bounds(item))
            End If
        Next
        Return bounds
    End Function

    ''' <summary>
    ''' Dịch hình học và gốc renderer trong XData theo mm; chỉ dịch một lần những điểm hình học được nhiều đối tượng dùng chung.
    ''' </summary>
    Friend Shared Sub RCB_Render_Ex_Translate_Drawing(drawing As KCS_DrawingObjectData, offset As cSTR_Point)
        Dim pointSet As New HashSet(Of cSTR_Point)()
        For Each item In drawing
            Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
            Dim detailXData As String = Nothing
            If clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detailXData) AndAlso owner.RenderOrigin IsNot Nothing Then
                owner.RenderOrigin.Move(offset)
                Dim ownedDrawing As New KCS_DrawingObjectData()
                ownedDrawing.Add(item)
                clsRCB_DrawingXData.Set_Beam_Owner(ownedDrawing, owner.BeamId, owner.BeamName, owner.FloorId, owner.RenderOrigin)
            End If
            If TypeOf item Is cSTR_DrawingLine Then
                Dim line = DirectCast(item, cSTR_DrawingLine)
                pointSet.Add(line.start_point)
                pointSet.Add(line.end_point)
            ElseIf TypeOf item Is cSTR_DrawingBreakLine Then
                Dim line = DirectCast(item, cSTR_DrawingBreakLine)
                pointSet.Add(line.start_point)
                pointSet.Add(line.end_point)
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_ConcreteColumn Then
                Dim column = DirectCast(item, cSTR_DrawingStructureElement_ConcreteColumn)
                If column.data IsNot Nothing Then
                    pointSet.Add(column.data.insertion_point)
                End If
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_Rebar Then
                pointSet.UnionWith(DirectCast(item, cSTR_DrawingStructureElement_Rebar).points)
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_Stirrup_Round Then
                Dim stirrup = DirectCast(item, cSTR_DrawingStructureElement_Stirrup_Round)
                pointSet.Add(stirrup.start_point)
                pointSet.Add(stirrup.end_point)
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_Stirrup_C Then
                Dim stirrup = DirectCast(item, cSTR_DrawingStructureElement_Stirrup_C)
                pointSet.Add(stirrup.start_point)
                pointSet.Add(stirrup.end_point)
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_RebarNode Then
                pointSet.Add(DirectCast(item, cSTR_DrawingStructureElement_RebarNode).insertPoint)
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_RebarTag_Type1 Then
                pointSet.UnionWith(DirectCast(item, cSTR_DrawingStructureElement_RebarTag_Type1).points)
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_STRIP Then
                Dim strip = DirectCast(item, cSTR_DrawingStructureElement_STRIP)
                pointSet.Add(strip.start_point)
                pointSet.Add(strip.end_point)
            ElseIf TypeOf item Is cSTR_DrawingPolyline Then
                pointSet.UnionWith(DirectCast(item, cSTR_DrawingPolyline).points)
            ElseIf TypeOf item Is cSTR_DrawingPolygon Then
                Dim polygon = DirectCast(item, cSTR_DrawingPolygon)
                pointSet.UnionWith(polygon.points)
                For Each loopPoints In polygon.inner_loops
                    pointSet.UnionWith(loopPoints)
                Next
            ElseIf TypeOf item Is cSTR_DrawingHatch Then
                Dim hatch = DirectCast(item, cSTR_DrawingHatch)
                pointSet.UnionWith(hatch.points)
                For Each loopPoints In hatch.inner_loops
                    pointSet.UnionWith(loopPoints)
                Next
                hatch.MovePatternPreview(offset)
            ElseIf TypeOf item Is cSTR_DrawingCircle Then
                pointSet.Add(DirectCast(item, cSTR_DrawingCircle).center_point)
            ElseIf TypeOf item Is cSTR_DrawingLevelSymbol Then
                pointSet.Add(DirectCast(item, cSTR_DrawingLevelSymbol).insertPoint)
            ElseIf TypeOf item Is cSTR_DrawingText Then
                pointSet.Add(DirectCast(item, cSTR_DrawingText).insertPoint)
            ElseIf TypeOf item Is cSTR_DrawingBlock Then
                pointSet.Add(DirectCast(item, cSTR_DrawingBlock).insertPoint)
            ElseIf TypeOf item Is cSTR_DrawingLeader Then
                pointSet.UnionWith(DirectCast(item, cSTR_DrawingLeader).points)
            ElseIf TypeOf item Is cSTR_DrawingDIM Then
                Dim dimension = DirectCast(item, cSTR_DrawingDIM)
                dimension.x1 += offset.X
                dimension.x2 += offset.X
                dimension.y1 += offset.Y
                dimension.y2 += offset.Y
                If dimension.is_dimContinuous Then
                    Dim delta = If(dimension.dim_direction = ENUM_Direction.Y, offset.Y, offset.X)
                    For index = 0 To dimension.value_list.Count - 1
                        dimension.value_list(index) += delta
                    Next
                End If
            End If
        Next
        For Each point In pointSet
            If point IsNot Nothing Then
                point.Move(offset)
            End If
        Next
    End Sub

    ''' <summary>
    ''' Giữ tiền tố tầng/dầm và định danh chọn của bản xem trước; bổ sung BeamId, BeamName, FloorId sau XData chi tiết cho mọi đối tượng của dầm.
    ''' </summary>
    Friend Shared Sub RCB_Render_Ex_Set_Beam_Identity(drawing As KCS_DrawingObjectData, floorId As Integer, beam As cSTR_Beam, Optional renderOrigin As cSTR_Point = Nothing)
        Dim beamId As Integer = beam.id
        Dim prefix = "RCB_FLOOR_" & floorId.ToString(CultureInfo.InvariantCulture) & "_BEAM_" & beamId.ToString(CultureInfo.InvariantCulture)
        For Each item In drawing
            item.is_ForSelectObject = False
            item.selection_status = ENUM_Selection_Status.None
            item.xdata = prefix & "|" & If(item.xdata, String.Empty)
            If item.indentify_data Is Nothing Then
                item.indentify_data = New cSTR_DrawingObject_IndentifyData()
            End If
            item.indentify_data.object_part_id = beamId
        Next
        If beam.RBSInput IsNot Nothing Then
            clsRCB_DrawingXData.Set_Beam_Owner(drawing, beamId, beam.Name, floorId, renderOrigin, True)
        Else
            clsRCB_DrawingXData.Set_Beam_Owner(drawing, beamId, beam.Name, floorId, renderOrigin)
        End If
    End Sub
End Class



