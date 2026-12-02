Imports System.Globalization
Imports System.Windows
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Tách bản sao hình thép dọc khỏi bê tông; giữ X và dữ liệu vật lý, vẽ móc tượng trưng 2H cùng DIM chiều dài thật.</summary>
Friend NotInheritable Class clsRCB_DetachedBars
    ''' <summary>Dựng các hàng thép trên/dưới từ mảnh nguồn rồi kéo trục qua các hàng đã đặt. Giữ hình học thép và chính sách va chạm trình bày của phần tách rời.</summary>
    Friend Shared Function Try_Arrange(source As KCS_DrawingObjectData, ByRef result As KCS_DrawingObjectData, msg_error As List(Of String), Optional preserveLowerOrigins As Boolean = False) As Boolean
        msg_error.Clear()
        result = Nothing
        Try
            Dim steel = source.Where(Function(item) item.layer = ENUM_DrawingObjectLayer.STEEL AndAlso item.indentify_data IsNot Nothing AndAlso item.xdata IsNot Nothing AndAlso item.xdata.StartsWith("RCB_BAR_", StringComparison.Ordinal)).ToList()
            If steel.Count = 0 Then Throw New InvalidOperationException("Không tìm thấy hình thép dọc liên kết với thanh nguồn.")
            Dim candidate As New KCS_DrawingObjectData()
            For Each item In source
                If steel.Contains(item) OrElse Try_Arrange_Ex_Is_Longitudinal_Note(item) Then Continue For
                If item.xdata IsNot Nothing AndAlso item.xdata.StartsWith("RCB_MIDDLE_BAR_", StringComparison.Ordinal) Then Continue For
                candidate.Add(item)
            Next
            Dim scale As Integer = SYS_Config_Settings.DrawScale
            Dim arrangedBase As KCS_DrawingObjectData = Nothing
            If Not clsRCB_SplitPresentation.Try_Arrange_Source(candidate, scale, arrangedBase, msg_error, preserveLowerOrigins) Then Return False
            candidate = arrangedBase
            Dim height As Decimal = Get_TextHeight(scale)
            Dim renderer As New clsRCB_PrimitiveClip(scale)
            Dim fixedDrawing As New KCS_DrawingObjectData()
            fixedDrawing.AddRange(candidate.Where(Function(item) Not clsRCB_AxisLayout.Is_Axis_Object(item)))
            Dim fixedBounds = Get_Render_Bounds(fixedDrawing, renderer)
            If fixedBounds.IsEmpty Then Throw New InvalidOperationException("Không đo được phần bê tông và DIM để tách thép.")
            Dim rowGap As Decimal = 2.5D * height
            Dim supportAxes = Try_Arrange_Ex_Get_Support_Axes(source)
            Dim previousTopEdge As Decimal? = Nothing
            Dim previousBottomEdge As Decimal? = Nothing
            Dim groups = steel.GroupBy(Function(item) Tuple.Create(item.indentify_data.object_id, item.indentify_data.object_part_id)).ToList()
            Dim layerRows As New Dictionary(Of Tuple(Of ENUM_Beam_Bar_Layer, ENUM_Beam_Bar_Loc), KCS_DrawingObjectData)()
            Dim piecesByLayer As New Dictionary(Of Tuple(Of ENUM_Beam_Bar_Layer, ENUM_Beam_Bar_Loc), List(Of (Drawing As KCS_DrawingObjectData, LeftX As Decimal, RightX As Decimal, BodyY As Decimal, HasHook As Boolean)))()
            For Each group In groups
                Dim bar = SYS_ConfigBeam.Design.FirstOrDefault(Function(item) item.id = group.Key.Item1)
                If bar Is Nothing Then Throw New InvalidOperationException("Thiếu thanh nguồn của hình thép " & group.Key.Item1.ToString() & ".")
                Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = bar.id)
                Dim pieceIndex As Integer = group.Key.Item2 - 1
                If rendered Is Nothing OrElse pieceIndex < 0 OrElse pieceIndex >= rendered.Segment_List.Count Then Throw New InvalidOperationException("Thiếu mảnh vật lý của thanh " & bar.id.ToString() & ".")
                Dim piece = rendered.Segment_List(pieceIndex)
                Dim rowSource As New KCS_DrawingObjectData()
                rowSource.AddRange(group)
                Dim length = CTK.clsCTK_Shape.Get_Piece_Shape(piece).Get_SicmaL()
                Dim body = clsRCB_RebarNotes.Get_Piece_Body_Points(piece)
                Dim fabrication = CTK.clsCTK_Shape.Get_Piece_Points(piece)
                Dim hasDisplayDiagonals = piece.HasDisplayStartHook OrElse piece.HasDisplayEndHook
                Dim bodyY As Decimal
                Dim row = Try_Arrange_Ex_Create_Row(rowSource, piece.Info, piece.Mark, length, height, scale, renderer, supportAxes, body, hasDisplayDiagonals, bodyY, fabrication, bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP)
                Dim layerKey = Tuple.Create(bar.Layer_ID, bar.Loc_ID)
                If Not layerRows.ContainsKey(layerKey) Then
                    layerRows.Add(layerKey, New KCS_DrawingObjectData())
                    piecesByLayer.Add(layerKey, New List(Of (Drawing As KCS_DrawingObjectData, LeftX As Decimal, RightX As Decimal, BodyY As Decimal, HasHook As Boolean))())
                End If
                Dim hasHook = row.OfType(Of cSTR_DrawingDIM)().Any(Function(dimension) dimension.type = ENUM_DrawingObjectType.Dimension_Y)
                piecesByLayer(layerKey).Add((row, body.Min(Function(point) point.X), body.Max(Function(point) point.X), bodyY, hasHook))
                layerRows(layerKey).AddRange(row)
            Next
            For Each layer As ENUM_Beam_Bar_Layer In {ENUM_Beam_Bar_Layer.TOP, ENUM_Beam_Bar_Layer.BOTTOM}
                Dim locations = New ENUM_Beam_Bar_Loc() {ENUM_Beam_Bar_Loc.I_BAR, ENUM_Beam_Bar_Loc.M_BAR, ENUM_Beam_Bar_Loc.K_BAR, ENUM_Beam_Bar_Loc.K3_BAR}
                If layer = ENUM_Beam_Bar_Layer.TOP Then
                    locations = New ENUM_Beam_Bar_Loc() {ENUM_Beam_Bar_Loc.I_BAR, ENUM_Beam_Bar_Loc.K3_BAR, ENUM_Beam_Bar_Loc.K_BAR, ENUM_Beam_Bar_Loc.M_BAR}
                End If
                For Each location As ENUM_Beam_Bar_Loc In locations
                    Dim layerKey = Tuple.Create(layer, location)
                    If Not layerRows.ContainsKey(layerKey) Then Continue For
                    Dim row = layerRows(layerKey)
                    Try_Arrange_Ex_Separate_Pieces(piecesByLayer(layerKey), height, renderer)
                    If location = ENUM_Beam_Bar_Loc.I_BAR Then Try_Arrange_Ex_Align_Main_Dimensions(piecesByLayer(layerKey), layer = ENUM_Beam_Bar_Layer.TOP)
                    If layer = ENUM_Beam_Bar_Layer.TOP Then
                        Try_Arrange_Ex_Place_Row(row, True, CDec(fixedBounds.Bottom) + 100D, rowGap, previousTopEdge, renderer)
                    Else
                        Try_Arrange_Ex_Place_Row(row, False, CDec(fixedBounds.Top) - 100D, rowGap, previousBottomEdge, renderer)
                    End If
                    candidate.AddRange(row)
                Next
            Next
            Dim middleLines = source.OfType(Of cSTR_DrawingLine)().Where(Function(item) item.xdata IsNot Nothing AndAlso item.xdata.StartsWith("RCB_MIDDLE_BAR_", StringComparison.Ordinal) AndAlso Not item.xdata.StartsWith("RCB_MIDDLE_BAR_NOTE_", StringComparison.Ordinal)).ToList()
            For Each middle As cSTR_DrawingLine In middleLines
                Dim mark = SYS_ConfigBeam.RenderMarks.MiddleBars.FirstOrDefault(Function(item) Math.Abs(item.StartX - Math.Min(middle.start_point.X, middle.end_point.X)) < 0.001D AndAlso Math.Abs(item.EndX - Math.Max(middle.start_point.X, middle.end_point.X)) < 0.001D)
                If mark Is Nothing Then Throw New InvalidOperationException("Thiếu số hiệu thanh chống phình khi tách hình.")
                Dim rowSource As New KCS_DrawingObjectData From {middle}
                Dim info As New cSTR_BAR_INFO With {.N = 2, .Fi = SYS_Config_Settings.Typical_Mid_Fi}
                Dim length = Math.Round(mark.EndX - mark.StartX)
                Dim row = Try_Arrange_Ex_Create_Row(rowSource, info, mark.Mark, length, height, scale, renderer, supportAxes, isTop:=False)
                Try_Arrange_Ex_Place_Row(row, False, CDec(fixedBounds.Top) - 100D, rowGap, previousBottomEdge, renderer)
                candidate.AddRange(row)
            Next
            If Not Try_Arrange_Ex_Extend_Axes(candidate, scale, renderer, msg_error) Then Return False
            clsRCB_SplitPresentation.Validate_Render_Layout(candidate, scale)
            result = candidate
            Return True
        Catch ex As Exception
            msg_error.Add("Không thể hiện được thép dọc tách rời: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Tách các mảnh cùng lớp chồng hình chiếu X, kể cả khác thanh nguồn. Ưu tiên mảnh có móc ở dưới, lệch thân ít nhất một chiều cao chữ và chừa đủ footprint móc trước khi đặt cả hàng.</summary>
    Private Shared Sub Try_Arrange_Ex_Separate_Pieces(pieces As List(Of (Drawing As KCS_DrawingObjectData, LeftX As Decimal, RightX As Decimal, BodyY As Decimal, HasHook As Boolean)), height As Decimal, renderer As clsRCB_PrimitiveClip)
        Dim ordered = pieces.OrderByDescending(Function(piece) piece.HasHook).
            ThenBy(Function(piece) piece.BodyY).
            ThenByDescending(Function(piece) piece.RightX - piece.LeftX).ToList()
        Dim steelBounds As New List(Of Rect)()
        For Each piece In ordered
            Dim steel As New KCS_DrawingObjectData()
            steel.AddRange(piece.Drawing.Where(Function(item) item.layer = ENUM_DrawingObjectLayer.STEEL))
            steelBounds.Add(Get_Render_Bounds(steel, renderer))
        Next
        Dim offsets(ordered.Count - 1) As Decimal
        For index As Integer = 1 To ordered.Count - 1
            Dim upperBounds = steelBounds(index)
            For lowerIndex As Integer = 0 To index - 1
                Dim lowerBounds = steelBounds(lowerIndex)
                Dim sharedLength = Math.Min(upperBounds.Right, lowerBounds.Right) - Math.Max(upperBounds.Left, lowerBounds.Left)
                If sharedLength <= 0.001D Then Continue For
                offsets(index) = Math.Max(offsets(index), offsets(lowerIndex) + height)
                Dim lowerTop = CDec(lowerBounds.Bottom) + offsets(lowerIndex)
                If CDec(upperBounds.Top) + offsets(index) <= lowerTop + 0.001D Then
                    offsets(index) = lowerTop - CDec(upperBounds.Top) + height
                End If
            Next
        Next
        For index As Integer = 1 To ordered.Count - 1
            If offsets(index) > 0D Then
                clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(ordered(index).Drawing, New cSTR_Point(0D, offsets(index)))
            End If
        Next
    End Sub

    ''' <summary>Căn DIM ngang của các mảnh I chồng theo X ra ngoài cụm, phía dưới thép trên và phía trên thép dưới.</summary>
    Private Shared Sub Try_Arrange_Ex_Align_Main_Dimensions(pieces As List(Of (Drawing As KCS_DrawingObjectData, LeftX As Decimal, RightX As Decimal, BodyY As Decimal, HasHook As Boolean)), isTop As Boolean)
        Dim dimensions As New List(Of cSTR_DrawingDIM)()
        Dim groupRight As Decimal? = Nothing
        For Each piece In pieces.OrderBy(Function(item) item.LeftX)
            If groupRight.HasValue AndAlso piece.LeftX >= groupRight.Value - 0.001D Then
                Try_Arrange_Ex_Align_Main_Dimensions_Ex_Set_Outer_Line(dimensions, isTop)
                dimensions.Clear()
                groupRight = Nothing
            End If
            groupRight = Math.Max(groupRight.GetValueOrDefault(piece.RightX), piece.RightX)
            dimensions.AddRange(piece.Drawing.OfType(Of cSTR_DrawingDIM)().Where(Function(item) item.type = ENUM_DrawingObjectType.Dimension_X))
        Next
        Try_Arrange_Ex_Align_Main_Dimensions_Ex_Set_Outer_Line(dimensions, isTop)
    End Sub

    ''' <summary>Đưa các đường DIM về biên ngoài tương ứng của cụm, giữ điểm đo và chữ native.</summary>
    Private Shared Sub Try_Arrange_Ex_Align_Main_Dimensions_Ex_Set_Outer_Line(dimensions As List(Of cSTR_DrawingDIM), isTop As Boolean)
        If dimensions.Count < 2 Then Return
        Dim lineY = dimensions.Min(Function(item) clsRCB_DimensionLayout.Get_Line_Y(item))
        If Not isTop Then lineY = dimensions.Max(Function(item) clsRCB_DimensionLayout.Get_Line_Y(item))
        For Each dimension In dimensions
            clsRCB_DimensionLayout.Set_Line_Y(dimension, lineY)
        Next
    End Sub

    ''' <summary>Lấy X tim gối từ trục thực tế của bản vẽ; dùng mốc hình học gối khi mẫu đơn giản không có đủ vòng trục.</summary>
    Private Shared Function Try_Arrange_Ex_Get_Support_Axes(source As KCS_DrawingObjectData) As List(Of Decimal)
        Dim drawnAxes = source.OfType(Of cSTR_DrawingCircle)().Where(Function(item) item.layer = ENUM_DrawingObjectLayer.AXIS_CIRCLE).
            Select(Function(item) item.center_point.X).Distinct().OrderBy(Function(value) value).ToList()
        If drawnAxes.Count = SYS_ConfigBeam.List_Beam.Count + 1 Then Return drawnAxes
        If SYS_ConfigBeam.RenderMarks IsNot Nothing AndAlso SYS_ConfigBeam.RenderMarks.SimpleBeamTypeId > 0 Then
            Dim supportCenters = molRender.List_Region_Support.Select(Function(region) (region.Min(Function(point) point.X) + region.Max(Function(point) point.X)) / 2D)
            Dim simpleAxes = supportCenters.OrderBy(Function(value) value).ToList()
            If simpleAxes.Count < 2 Then Throw New InvalidOperationException("Không xác định được tim gối của mẫu dầm đơn giản.")
            Return simpleAxes
        End If

        Dim axes As New List(Of Decimal) From {0D}
        For Each span In SYS_ConfigBeam.List_Beam
            axes.Add(axes.Last() + span.Length)
        Next
        Return axes
    End Function

    ''' <summary>Dùng lõi bố trí trục chung để đưa vòng và nhãn ra ngoài phần chiếm chỗ sau khi đã đặt hết thép. Thay cụm tại đúng vị trí trong danh sách vẽ để giữ thứ tự nét.</summary>
    Private Shared Function Try_Arrange_Ex_Extend_Axes(drawing As KCS_DrawingObjectData, scale As Integer, renderer As clsRCB_PrimitiveClip, msg_error As List(Of String)) As Boolean
        Dim axes As New KCS_DrawingObjectData()
        Dim axisIndices As New List(Of Integer)()
        For index As Integer = 0 To drawing.Count - 1
            If Not clsRCB_AxisLayout.Is_Axis_Object(drawing(index)) Then Continue For
            axes.Add(drawing(index))
            axisIndices.Add(index)
        Next
        If axes.Count = 0 Then Return True

        Dim extendedAxes As KCS_DrawingObjectData = Nothing
        Dim verticalOverrun As Double = scale '1 mm trên giấy để đầu nét vượt qua hàng ngoài cùng.
        If Not clsRCB_AxisLayout.Try_Place_Complete_Ex_With_Renderer(axes, drawing, scale, extendedAxes, msg_error, renderer, verticalOverrun) Then Return False
        For index As Integer = 0 To axisIndices.Count - 1
            drawing(axisIndices(index)) = extendedAxes(index)
        Next
        Return True
    End Function

    ''' <summary>Nhận diện riêng ghi chú dọc cũ, giữ ghi chú đai, cao độ, ký hiệu cắt và toàn bộ DIM bê tông.</summary>
    Private Shared Function Try_Arrange_Ex_Is_Longitudinal_Note(item As cSTR_DrawingObject) As Boolean
        If String.IsNullOrEmpty(item.xdata) Then Return False
        For Each prefix In {"RCB_TOP_IM_NOTE_", "RCB_BOTTOM_IM_NOTE_", "RCB_TOP_KK3_NOTE_", "RCB_BOTTOM_KK3_NOTE_", "RCB_MIDDLE_BAR_NOTE_", "RCB_SIMPLE_NOTE_STICK"}
            If item.xdata.StartsWith(prefix, StringComparison.Ordinal) Then Return True
        Next
        Return False
    End Function

    ''' <summary>Dựng mảnh với số hiệu, quy cách và L gia công phía trên; móc hiển thị 2H chữ và DIM giữ kích thước thật.</summary>
    Private Shared Function Try_Arrange_Ex_Create_Row(source As KCS_DrawingObjectData, info As cSTR_BAR_INFO, mark As String, physicalLength As Decimal, height As Decimal, scale As Integer, renderer As clsRCB_PrimitiveClip, supportAxes As List(Of Decimal), Optional body As List(Of cSTR_Point) = Nothing, Optional hasDisplayDiagonals As Boolean = False, Optional ByRef bodyY As Decimal = 0D, Optional fabrication As List(Of cSTR_Point) = Nothing, Optional isTop As Boolean = True) As KCS_DrawingObjectData
        Dim row = clsRCB_DrawingXData.Copy_Drawing(source)
        Dim points As New List(Of cSTR_Point)()
        For Each item In row
            points.AddRange(Try_Arrange_Ex_Get_Points(item))
        Next
        If points.Count < 2 OrElse info Is Nothing OrElse String.IsNullOrWhiteSpace(mark) Then Throw New InvalidOperationException("Thiếu hình học, quy cách hoặc số hiệu của mảnh thép tách rời.")
        If body Is Nothing Then body = points
        If fabrication Is Nothing Then fabrication = kcs_common.clsFunc_JSON.JSON_Make_Copy(body)
        body = Try_Arrange_Ex_Create_Row_Ex_Set_Symbolic_Hooks(row, body, height)
        Dim noteReference As KCS_DrawingObjectData = row
        Dim notePoints As List(Of cSTR_Point) = points
        If hasDisplayDiagonals Then
            ' Renderer xuất thân thật thành Rebar_Type1 và các mũi xiên thành nét riêng.
            noteReference = New KCS_DrawingObjectData()
            noteReference.AddRange(row.Where(Function(item) item.type = ENUM_DrawingObjectType.Rebar_Type1))
            notePoints = body
        End If
        If body IsNot Nothing AndAlso body.Count >= 2 AndAlso
            (Is_Detached_Hook_Edge(body(0), body(1)) OrElse Is_Detached_Hook_Edge(body(body.Count - 2), body.Last())) Then
            Dim noteSpan = Try_Arrange_Ex_Create_Row_Ex_Get_Note_Span(body)
            Dim steel = row.OfType(Of cSTR_DrawingStructureElement_Rebar)().FirstOrDefault()
            If noteSpan IsNot Nothing AndAlso steel IsNot Nothing Then
                Dim noteSteel = kcs_common.clsFunc_JSON.JSON_Make_Copy(steel)
                notePoints = New List(Of cSTR_Point) From {noteSpan.Get_P1(), noteSpan.Get_P2()}
                noteSteel.points = notePoints
                noteReference = New KCS_DrawingObjectData From {noteSteel}
            End If
        End If
        Dim bounds = Get_Render_Bounds(noteReference, renderer)
        Dim target As New cSTR_Point((points.First().X + points.Last().X) / 2D, points(0).Y)
        Dim longest As Decimal = -1D
        For Each item In row
            Dim path = Try_Arrange_Ex_Get_Points(item)
            For index As Integer = 1 To path.Count - 1
                Dim length = Math.Abs(path(index).X - path(index - 1).X)
                If length <= longest Then Continue For
                longest = length
                target = New cSTR_Point((path(index).X + path(index - 1).X) / 2D, (path(index).Y + path(index - 1).Y) / 2D)
            Next
        Next
        Dim partIdentity As String = String.Empty
        If source(0).indentify_data IsNot Nothing Then partIdentity = "_PIECE_" & source(0).indentify_data.object_part_id.ToString(CultureInfo.InvariantCulture)
        Dim identity As String = "RCB_DETACHED_" & source(0).xdata & partIdentity & "_" & mark
        Dim quantityAndDiameter As String = kcs_common.clsFunc.Return_Bar_Notes_N_Fi(info.N, info.Fi)
        Dim lengthText As String = physicalLength.ToString("0.########", CultureInfo.InvariantCulture)
        Dim caption As String = $"{quantityAndDiameter} (L = {lengthText} mm)"
        Dim noteSource = molRender.Draw_Rebar_Note(mark, caption, target, New cSTR_Point(target.X, CDec(bounds.Bottom) + 3D * height), True, True, identity)
        Dim note As New KCS_DrawingObjectData()
        note.AddRange(noteSource.Where(Function(item) TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle))
        Dim captionText = note.OfType(Of cSTR_DrawingText)().Single(Function(item) item.layer = ENUM_DrawingObjectLayer.TEXT)
        Dim captionBounds = Get_Render_Bounds(New KCS_DrawingObjectData From {captionText}, renderer)
        Dim circle = note.OfType(Of cSTR_DrawingCircle)().Single()
        Dim markObjects As New KCS_DrawingObjectData()
        markObjects.AddRange(note.Where(Function(item) item IsNot captionText))
        Dim circleY = CDec(captionBounds.Top + captionBounds.Height / 2D)
        clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(markObjects, New cSTR_Point(0D, circleY - circle.center_point.Y))
        Dim noteBounds = Get_Render_Bounds(note, renderer)
        Dim centerX = (notePoints.Min(Function(point) point.X) + notePoints.Max(Function(point) point.X)) / 2D
        Dim noteShift As New cSTR_Point(centerX - CDec(noteBounds.Left + noteBounds.Width / 2D), CDec(bounds.Bottom) + scale - CDec(noteBounds.Top))
        clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(note, noteShift)
        If source(0).indentify_data IsNot Nothing Then
            For Each glyph In note.Where(Function(item) TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle)
                glyph.indentify_data = kcs_common.clsFunc_JSON.JSON_Make_Copy(source(0).indentify_data)
                glyph.indentify_data.order_id = 1000000 + glyph.indentify_data.object_id
            Next
        End If
        row.AddRange(note)
        Try_Arrange_Ex_Create_Row_Ex_Add_Dimensions(row, body, fabrication, supportAxes, target.Y, identity, scale, height, isTop)
        bodyY = target.Y
        clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(row, New cSTR_Point(0D, -target.Y))
        Return row
    End Function


    ''' <summary>Tạo bản sao thân mảnh và rút hoặc kéo hai móc đứng đầu/cuối về 2H chữ trên primitive tách rời; giữ nguyên X, thân giữa, mũi xiên và dữ liệu vật lý.</summary>
    Private Shared Function Try_Arrange_Ex_Create_Row_Ex_Set_Symbolic_Hooks(row As KCS_DrawingObjectData, body As List(Of cSTR_Point), height As Decimal) As List(Of cSTR_Point)
        Dim symbolicBody = kcs_common.clsFunc_JSON.JSON_Make_Copy(body)
        If body.Count < 3 Then Return symbolicBody
        For endIndex As Integer = 0 To 1
            Dim tipIndex As Integer = 0
            Dim cornerIndex As Integer = 1
            If endIndex = 1 Then
                tipIndex = body.Count - 1
                cornerIndex = body.Count - 2
            End If
            Dim tip = body(tipIndex)
            Dim corner = body(cornerIndex)
            If Not Is_Detached_Hook_Edge(tip, corner) Then Continue For
            Dim symbolicTipY = corner.Y + Math.Sign(tip.Y - corner.Y) * 2D * height
            symbolicBody(tipIndex).Y = symbolicTipY
            Dim matched As Boolean = False
            For Each steel In row.OfType(Of cSTR_DrawingStructureElement_Rebar)()
                If steel.points.Count < 2 Then Continue For
                Dim displayTip = steel.points.First()
                If endIndex = 1 Then displayTip = steel.points.Last()
                If Math.Abs(displayTip.X - tip.X) > 0.001D OrElse Math.Abs(displayTip.Y - tip.Y) > 0.001D Then Continue For
                displayTip.Y = symbolicTipY
                matched = True
            Next
            If Not matched Then Throw New InvalidOperationException("Không xác định được đầu móc trên hình thép tách rời.")
        Next
        Return symbolicBody
    End Function

    ''' <summary>Lấy đoạn ngang liền dài nhất làm mốc ghi chú. Khi thân chỉ có dốc, dùng đoạn thân có hình chiếu ngang dài nhất.</summary>
    Private Shared Function Try_Arrange_Ex_Create_Row_Ex_Get_Note_Span(body As List(Of cSTR_Point)) As cSTR_Line
        Const tolerance As Decimal = 0.001D
        Dim longestHorizontal As cSTR_Line = Nothing
        Dim longestSlope As cSTR_Line = Nothing
        Dim horizontalLength As Decimal = 0D
        Dim slopeLength As Decimal = 0D
        Dim runStart As cSTR_Point = Nothing
        Dim runDirection As Integer = 0
        For index As Integer = 1 To body.Count - 1
            Dim first = body(index - 1)
            Dim last = body(index)
            Dim dx = last.X - first.X
            Dim dy = last.Y - first.Y
            If Math.Abs(dx) <= tolerance AndAlso Math.Abs(dy) <= tolerance Then Continue For
            If Math.Abs(dx) > tolerance AndAlso Math.Abs(dy) <= tolerance Then
                Dim direction = Math.Sign(dx)
                If runStart Is Nothing OrElse direction <> runDirection OrElse Math.Abs(last.Y - runStart.Y) > tolerance Then
                    runStart = first
                    runDirection = direction
                End If
                Dim length = Math.Abs(last.X - runStart.X)
                If length > horizontalLength Then
                    horizontalLength = length
                    longestHorizontal = New cSTR_Line(runStart, last)
                End If
            Else
                runStart = Nothing
                If Math.Abs(dx) > slopeLength Then
                    slopeLength = Math.Abs(dx)
                    longestSlope = New cSTR_Line(first, last)
                End If
            End If
        Next
        If longestHorizontal IsNot Nothing Then Return longestHorizontal
        Return longestSlope
    End Function

    ''' <summary>Nhận cạnh móc đứng thật theo cùng dung sai dùng để dựng DIM móc.</summary>
    Private Shared Function Is_Detached_Hook_Edge(first As cSTR_Point, last As cSTR_Point) As Boolean
        Return Math.Abs(first.X - last.X) <= 0.001D AndAlso Math.Abs(first.Y - last.Y) > 0.001D
    End Function

    ''' <summary>DIM ngang nằm dưới thân thép trên và trên thân thép dưới, cách thêm một chiều cao chữ. DIM móc ghi chiều cao thật từ đường gia công.</summary>
    Private Shared Sub Try_Arrange_Ex_Create_Row_Ex_Add_Dimensions(row As KCS_DrawingObjectData, body As List(Of cSTR_Point), fabrication As List(Of cSTR_Point), supportAxes As List(Of Decimal), originY As Decimal, identity As String, scale As Integer, height As Decimal, isTop As Boolean)
        If body.Count < 2 Then Throw New InvalidOperationException("Thiếu điểm đầu thân để đặt DIM thép tách rời.")
        Dim dimensions As New KCS_DrawingObjectData()
        Dim foot As Decimal = 2D * scale
        Dim endPoints As cSTR_Point() = {body.First(), body.Last()}
        Dim fabricationEnds As cSTR_Point() = {fabrication.First(), fabrication.Last()}
        For index As Integer = 0 To endPoints.Length - 1
            Dim endX = endPoints(index).X
            Dim axis = supportAxes.OrderBy(Function(value) Math.Abs(value - endX)).First()
            If Math.Abs(axis - endX) <= 0.001D Then Continue For
            Dim side As ENUM_SideValue = ENUM_SideValue.BottomRight
            If Not isTop Then side = ENUM_SideValue.TopLeft
            dimensions.Add_DIM_X(Math.Min(axis, endX), Math.Max(axis, endX), originY, foot, side, scale)
            Dim dimension = DirectCast(dimensions.Last(), cSTR_DrawingDIM)
            dimension.xdata = identity & "_DIM_" & index.ToString(CultureInfo.InvariantCulture)
            dimension.dim_linear_factor = 1D
            dimension.text_string = Math.Round(Math.Abs(axis - fabricationEnds(index).X)).ToString(CultureInfo.InvariantCulture)
            Dim lineY = clsRCB_DimensionLayout.Get_Line_Y(dimension)
            If isTop Then
                lineY -= CDbl(height)
            Else
                lineY += CDbl(height)
            End If
            clsRCB_DimensionLayout.Set_Line_Y(dimension, lineY)
        Next

        Dim middleX = (body.Min(Function(point) point.X) + body.Max(Function(point) point.X)) / 2D
        Dim endEdges As New List(Of Integer) From {0}
        If body.Count > 2 Then endEdges.Add(body.Count - 2)
        For Each index In endEdges
            Dim first = body(index)
            Dim last = body(index + 1)
            If Not Is_Detached_Hook_Edge(first, last) Then Continue For
            Dim fabricationIndex As Integer = 0
            If index > 0 Then fabricationIndex = fabrication.Count - 2
            Dim actualFirst = fabrication(fabricationIndex)
            Dim actualLast = fabrication(fabricationIndex + 1)
            If Not Is_Detached_Hook_Edge(actualFirst, actualLast) Then Continue For
            Dim side As ENUM_SideValue = ENUM_SideValue.TopLeft
            If first.X > middleX Then side = ENUM_SideValue.BottomRight
            dimensions.Add_DIM_Y(first.X, Math.Min(first.Y, last.Y), Math.Max(first.Y, last.Y), foot, side, scale)
            Dim dimension = DirectCast(dimensions.Last(), cSTR_DrawingDIM)
            dimension.xdata = identity & "_HOOK_DIM_" & index.ToString(CultureInfo.InvariantCulture)
            Dim actualHeight = Math.Abs(actualLast.Y - actualFirst.Y)
            Dim displayHeight = Math.Abs(last.Y - first.Y)
            dimension.dim_linear_factor = CDbl(actualHeight / displayHeight)
            dimension.text_string = Math.Round(actualHeight).ToString(CultureInfo.InvariantCulture)
        Next

        For Each dimension As cSTR_DrawingDIM In dimensions
            dimension.dim_style_name = Get_DimStyle(scale)
            dimension.is_ForSelectObject = False
        Next
        row.AddRange(dimensions)
    End Sub

    ''' <summary>Adapter đọc đúng đường điểm primitive thép đã dựng, không làm thẳng móc hoặc tính lại chiều dài thanh.</summary>
    Private Shared Function Try_Arrange_Ex_Get_Points(item As cSTR_DrawingObject) As List(Of cSTR_Point)
        If TypeOf item Is cSTR_DrawingStructureElement_Rebar Then Return DirectCast(item, cSTR_DrawingStructureElement_Rebar).points
        If TypeOf item Is cSTR_DrawingPolyline Then Return DirectCast(item, cSTR_DrawingPolyline).points
        If TypeOf item Is cSTR_DrawingLine Then
            Dim line = DirectCast(item, cSTR_DrawingLine)
            Return New List(Of cSTR_Point) From {line.start_point, line.end_point}
        End If
        Throw New InvalidOperationException("Chưa có đường điểm của primitive thép " & item.GetType().Name & ".")
    End Function

    ''' <summary>Đo toàn bộ chữ, nét, cung, DIM và bề dày bằng footprint thật trong hệ Y hướng lên, đơn vị mm; dùng lại hình học không đổi của renderer cục bộ, khóa dữ liệu tự đổi sau dịch hình.</summary>
    Friend Shared Function Get_Render_Bounds(drawing As KCS_DrawingObjectData, renderer As clsRCB_PrimitiveClip) As Rect
        Dim bounds As Rect = Rect.Empty
        For Each item In clsRCB_DrawingXData.Create_Preview_Drawing(drawing)
            bounds.Union(renderer.Capture_Layout_Bounds(renderer.Capture_Layout_Footprint(item)))
        Next
        Return bounds
    End Function

    ''' <summary>Dịch cả cụm theo Y. Hàng đầu giữ khoảng hở với hình dầm; các hàng kế tiếp đo khe từ biên nét thép, kể cả móc.</summary>
    Private Shared Sub Try_Arrange_Ex_Place_Row(row As KCS_DrawingObjectData, isTop As Boolean, firstRowEdge As Decimal, rowGap As Decimal, ByRef previousSteelEdge As Decimal?, renderer As clsRCB_PrimitiveClip)
        Dim steel As New KCS_DrawingObjectData()
        steel.AddRange(row.Where(Function(item) item.layer = ENUM_DrawingObjectLayer.STEEL))
        Dim steelBounds = Get_Render_Bounds(steel, renderer)
        If steelBounds.IsEmpty Then Throw New InvalidOperationException("Không đo được biên nét thép của hàng tách rời.")
        Dim placementBounds = steelBounds
        If Not previousSteelEdge.HasValue Then placementBounds = Get_Render_Bounds(row, renderer)

        Dim offsetY As Decimal
        If isTop Then
            Dim nearEdge As Decimal = firstRowEdge
            If previousSteelEdge.HasValue Then nearEdge = previousSteelEdge.Value + rowGap
            offsetY = nearEdge - CDec(placementBounds.Top)
        Else
            Dim nearEdge As Decimal = firstRowEdge
            If previousSteelEdge.HasValue Then nearEdge = previousSteelEdge.Value - rowGap
            offsetY = nearEdge - CDec(placementBounds.Bottom)
        End If
        clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(row, New cSTR_Point(0D, offsetY))
        Dim placedSteel = Get_Render_Bounds(steel, renderer)
        If isTop Then
            previousSteelEdge = CDec(placedSteel.Bottom)
        Else
            previousSteelEdge = CDec(placedSteel.Top)
        End If
    End Sub
End Class
