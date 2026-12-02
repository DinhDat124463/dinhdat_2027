Imports System.Globalization
Imports System.Windows
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Partial Public NotInheritable Class clsRCB_RebarJoin
    ''' <summary>Chuẩn bị ghi chú, kích thước và trục một lần khi mở một hàng. Quét và đổi màu dùng lại kết quả này.</summary>
    Private Shared Sub Prepare_Plan_Annotations(preview As cSTR_RCB_JoinPreview, model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info),
                                                Optional frameScale As Integer = 0, Optional geometryFactor As Decimal = 1D)
        Dim support = model.List_Support(preview.SupportIndex)
        Select Case support.type
            Case ENUM_BeamSupportType.COLUMN, ENUM_BeamSupportType.COLUMN_TOP, ENUM_BeamSupportType.CONCRETE_SUPPORT
                preview.ColumnDepth = support.section.H * geometryFactor
        End Select
        Dim scale = frameScale
        If scale = 0 Then scale = clsFunc_RCB.Get_Draw_Scale(model, SYS_Config_Settings)
        If scale <= 0 Then Throw New InvalidOperationException("Tỷ lệ ghi chú mặt bằng phải lớn hơn 0.")
        'Chỉ đổi hệ chiếu của bản sao; preview.Bars luôn giữ tọa độ vật lý để nối, kiểm tra và thống kê.
        Dim projection = kcs_common.clsFunc_JSON.JSON_Make_Copy(preview)
        projection.LeftCenter = -preview.LeftCenter
        projection.RightCenter = -preview.RightCenter
        For Each bar In projection.Bars
            For Each point In bar.Points
                point.Y = -point.Y
            Next
        Next
        Prepare_Plan_Annotations_Ex_Bar_Notes(projection, rendered, scale, geometryFactor)
        Prepare_Plan_Annotations_Ex_Dimensions_And_Axis(projection, model, scale, geometryFactor, frameScale > 0)
        preview.PlanNotes.Clear()
        preview.PlanNotes.AddRange(projection.PlanNotes)
        preview.PlanReferences.Clear()
        preview.PlanReferences.AddRange(projection.PlanReferences)
    End Sub

    ''' <summary>Gom thanh còn lại riêng từng nhịp, thanh đã nối một lần qua gối, theo số hiệu, đường kính và chiều dài gia công.</summary>
    Private Shared Sub Prepare_Plan_Annotations_Ex_Bar_Notes(preview As cSTR_RCB_JoinPreview, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), scale As Integer, geometryFactor As Decimal)
        preview.PlanNotes.Clear()
        Dim groups As New Dictionary(Of (Side As Integer, Mark As String, Diameter As Integer, Length As Decimal), List(Of Integer))()
        Dim lengths As New Dictionary(Of (Integer, Integer), Decimal)()
        For index As Integer = 0 To preview.Bars.Count - 1
            Dim bar = preview.Bars(index)
            Dim pieceKey = (bar.BarId, bar.PieceIndex)
            Dim length As Decimal
            If Not lengths.TryGetValue(pieceKey, length) Then
                Dim piece = rendered.First(Function(item) item.bar_id = bar.BarId).Segment_List(bar.PieceIndex)
                length = clsRCB_RebarSchedule.Get_Schedule_Length(CTK.clsCTK_Shape.Get_Piece_Shape(piece))
                lengths.Add(pieceKey, length)
            End If
            Dim side As Integer = 0
            If bar.JoinId = 0 Then
                side = 1
                If bar.IsLeft Then side = -1
            End If
            Dim key = (side, bar.Mark, bar.Diameter, length)
            Dim members As List(Of Integer) = Nothing
            If Not groups.TryGetValue(key, members) Then
                members = New List(Of Integer)()
                groups.Add(key, members)
            End If
            members.Add(index)
        Next

        Dim placements As New List(Of (Members As List(Of Integer), Caption As String, OnLeft As Boolean, Above As Boolean, Reach As Decimal))()
        For Each group In groups
            Dim face = preview.LeftFace
            If group.Key.Side > 0 Then face = preview.RightFace
            Dim meanY = group.Value.Average(Function(index) Get_Transverse_At_Station(preview.Bars(index).Points, face))
            Dim centerY = preview.LeftCenter
            If group.Key.Side > 0 Then centerY = preview.RightCenter
            Dim above = meanY >= centerY
            Dim onLeft = group.Key.Side < 0 OrElse (group.Key.Side = 0 AndAlso above)
            Dim bars = group.Value.Select(Function(index) preview.Bars(index)).ToList()
            Dim farX = Math.Min(preview.MaximumX, bars.Min(Function(bar) bar.Points.Max(Function(point) point.X)))
            Dim reach = farX - preview.RightFace
            If onLeft Then
                farX = Math.Max(preview.MinimumX, bars.Max(Function(bar) bar.Points.Min(Function(point) point.X)))
                reach = preview.LeftFace - farX
            End If
            Dim caption = kcs_common.clsFunc.Return_Bar_Notes_N_Fi(group.Value.Count, group.Key.Diameter)
            placements.Add((group.Value, caption, onLeft, above, reach))
        Next

        Dim height = Get_TextHeight(scale)
        Dim shelfLength As Decimal = 0D
        For Each note In placements
            shelfLength = Math.Max(shelfLength, molRender.Draw_Rebar_Note_Ex_Get_Shelf_Length(note.Caption, height))
        Next
        'Mỗi phía chỉ có một cụm phía trên hình, không tách riêng ghi chú thanh trên và dưới.
        For Each bank In placements.GroupBy(Function(note) note.OnLeft)
            Dim notes = bank.ToList()
            If Not bank.Key Then notes.Reverse()
            Dim run = notes.Min(Function(note) note.Reach)
            Dim outerReach = run * notes.Count / (notes.Count + 2D)
            Dim shelfStartX = preview.RightFace + outerReach + height / 2D
            Dim edge = preview.RightCenter + preview.RightWidth / 2D
            If bank.Key Then
                shelfStartX = preview.LeftFace - outerReach - height / 2D
                edge = preview.LeftCenter + preview.LeftWidth / 2D
            End If
            edge += 100D * geometryFactor
            Dim previousGlyphs As New List(Of Rect)()
            For row As Integer = 0 To notes.Count - 1
                Dim note = notes(row)
                'Chân dẫn so le theo chiều cao chữ để cụm gọn, không giãn theo chiều dài nhịp.
                Dim leaderSpacing = Math.Min(0.75D * height, run / (notes.Count + 2D))
                Dim fromFace = outerReach - row * leaderSpacing
                Dim x = preview.RightFace + fromFace
                If note.OnLeft Then x = preview.LeftFace - fromFace
                Dim bar = preview.Bars(note.Members(0))
                Dim barPositions = note.Members.Select(Function(index) Get_Transverse_At_Station(preview.Bars(index).Points, x)).Distinct().ToList()
                Dim targetY = barPositions.Min()
                Dim target As New cSTR_Point(x, targetY)
                Dim shelfY = edge + height

                Dim identity = "RCB_JOIN_NOTE_" & note.Members(0)
                'Các đầu ghi chú cùng phía thẳng hàng; chân chỉ thanh vẫn so le để tránh giao nhau.

                Dim cluster = molRender.Draw_Rebar_Note_Ex_At_Scale(bar.Mark, note.Caption, target, New cSTR_Point(shelfStartX, shelfY), note.OnLeft, True, identity, scale, shelfLength:=shelfLength)
                Dim tick = cluster.OfType(Of cSTR_DrawingLine)().Single()
                For Each y In barPositions
                    If y = targetY Then Continue For
                    Dim offset = y - targetY
                    cluster.Add_Line(tick.start_point.X, tick.start_point.Y + offset, tick.end_point.X, tick.end_point.Y + offset, tick.layer, identity)
                Next
                Dim bounds As Rect = Rect.Empty
                For Each item In cluster
                    If TypeOf item Is cSTR_DrawingText Then item.layer = ENUM_DrawingObjectLayer.SOTHEP_TEXT
                    item.is_ForSelectObject = False
                    item.is_NotForCAD = True
                    item.stroke_color = ENUM_Color.White
                    If TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle Then bounds.Union(clsRCB_RebarNotes.Get_Note_Bounds(item))
                Next
                '100 mm đo đến mép nét chữ/vòng, cùng cách đo bounds của dầm full.
                Dim shiftY = edge - CDec(bounds.Top)
                Dim glyphs = cluster.Where(Function(item) TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle).ToList()
                If previousGlyphs.Count > 0 Then
                    shiftY = Decimal.MinValue
                    For Each glyph In glyphs
                        Dim currentBounds = clsRCB_RebarNotes.Get_Note_Bounds(glyph)
                        For Each previousBounds In previousGlyphs
                            If currentBounds.Right < previousBounds.Left OrElse currentBounds.Left > previousBounds.Right Then Continue For
                            Dim requiredShift = CDec(previousBounds.Bottom - currentBounds.Top) + 0.05D * height
                            shiftY = Math.Max(shiftY, requiredShift)
                        Next
                    Next
                End If
                previousGlyphs.Clear()
                For Each item In cluster
                    If TypeOf item Is cSTR_DrawingText Then
                        DirectCast(item, cSTR_DrawingText).insertPoint.Y += shiftY
                    ElseIf TypeOf item Is cSTR_DrawingCircle Then
                        DirectCast(item, cSTR_DrawingCircle).center_point.Y += shiftY
                    ElseIf TypeOf item Is cSTR_DrawingPolyline Then
                        Dim points = DirectCast(item, cSTR_DrawingPolyline).points
                        'Chỉ dịch đoạn ngang, giữ nguyên chân chỉ và dấu gạch trên thép.
                        For pointIndex As Integer = 0 To points.Count - 2
                            points(pointIndex).Y += shiftY
                        Next
                    End If
                Next
                For Each glyph In glyphs
                    previousGlyphs.Add(clsRCB_RebarNotes.Get_Note_Bounds(glyph))
                Next

                preview.PlanNotes.Add((note.Members.ToArray(), cluster))
            Next
        Next
    End Sub

    ''' <summary>Đặt chuỗi DIM chia nhịp tại hai mép gối phía dưới hình thu gọn và vòng tên trục bên dưới chuỗi DIM.</summary>
    Private Shared Sub Prepare_Plan_Annotations_Ex_Dimensions_And_Axis(preview As cSTR_RCB_JoinPreview, model As cSTR_RCB_INFO, scale As Integer, geometryFactor As Decimal, nativeDimensions As Boolean)
        Dim height = Get_TextHeight(scale)
        Dim halfDepth = preview.ColumnDepth / 2D

        Dim notes As New KCS_DrawingObjectData()
        For Each note In preview.PlanNotes
            notes.AddRange(note.Primitives)
        Next
        Dim noteBounds As Rect = Rect.Empty
        For Each item In notes
            noteBounds.Union(clsRCB_RebarNotes.Get_Note_Bounds(item))
        Next

        Dim references = preview.PlanReferences
        references.Clear()
        Dim axisX = model.Return_Position_by_Point(preview.SupportIndex) * geometryFactor
        Dim topEdge = Math.Max(halfDepth, Math.Max(preview.LeftCenter + preview.LeftWidth / 2D, preview.RightCenter + preview.RightWidth / 2D))
        Dim bottomEdge = Math.Min(-halfDepth, Math.Min(preview.LeftCenter - preview.LeftWidth / 2D, preview.RightCenter - preview.RightWidth / 2D))
        If Not noteBounds.IsEmpty Then
            topEdge = Math.Max(topEdge, CDec(noteBounds.Bottom))
            bottomEdge = Math.Min(bottomEdge, CDec(noteBounds.Top))
        End If
        Dim bottomFootY = bottomEdge - height
        Dim dimFoot = CDec(Get_DimFoot2(scale))
        Dim axisTop = topEdge + height
        Dim axisBottom = bottomFootY - dimFoot - height
        Dim name As String = String.Empty
        If model.LabelAxit IsNot Nothing AndAlso preview.SupportIndex < model.LabelAxit.Count Then
            name = If(model.LabelAxit(preview.SupportIndex), String.Empty).Trim()
        End If
        Dim ringHeight = Get_TextHeight_MID(scale)
        references.Add_Line(axisX, axisBottom, axisX, axisTop, ENUM_DrawingObjectLayer.AXIS)
        If name.Length > 0 Then
            Prepare_Plan_Annotations_Ex_Axis_Label(references, axisX, axisBottom, name, ringHeight, False)
        End If

        Dim dimensions As New KCS_DrawingObjectData()
        dimensions.Add_DIM_Y(preview.MinimumX, preview.LeftCenter - preview.LeftWidth / 2D, preview.LeftCenter + preview.LeftWidth / 2D, 4D * height, ENUM_SideValue.TopLeft, scale)
        dimensions.Add_DIM_Y(preview.MaximumX, preview.RightCenter - preview.RightWidth / 2D, preview.RightCenter + preview.RightWidth / 2D, 4D * height, ENUM_SideValue.BottomRight, scale)
        Dim stations = New List(Of Decimal) From {preview.MinimumX, preview.LeftFace, axisX, preview.RightFace, preview.MaximumX}
        stations = stations.Distinct().OrderBy(Function(x) x).ToList()
        For index As Integer = 1 To stations.Count - 1
            dimensions.Add_DIM_X(stations(index - 1), stations(index), bottomFootY, dimFoot, ENUM_SideValue.BottomRight, scale)
        Next
        For Each dimension In dimensions.OfType(Of cSTR_DrawingDIM)()
            If dimension.type = ENUM_DrawingObjectType.Dimension_Y Then
                'Hai DIM cách nét ngắt 4h; đường gióng chỉ chiếm 2h cuối để không áp sát nét ngắt.
                'Chỉ dời gốc gióng theo X, giữ nguyên hai mép đo theo Y và vị trí đường DIM.
                Dim gap = 2D * height
                Dim offsetX = CInt(dimension.dim_side) * gap
                dimension.x1 -= CDbl(offsetX)
                dimension.x2 -= CDbl(offsetX)
                dimension.dim_foot -= CDbl(gap)
            End If
            If dimension.type = ENUM_DrawingObjectType.Dimension_X Then
                ' Hai nét ngắt đại diện cho hai trục kề. Tim và mép gối giữa giữ đúng trạm trong mô hình.
                Dim startX = CDec(dimension.x1) / geometryFactor
                Dim endX = CDec(dimension.x2) / geometryFactor
                If dimension.x1 = CDbl(preview.MinimumX) Then startX = model.Return_Position_by_Point(preview.SupportIndex - 1)
                If dimension.x2 = CDbl(preview.MaximumX) Then endX = model.Return_Position_by_Point(preview.SupportIndex + 1)
                dimension.text_string = Math.Abs(endX - startX).ToString("0.########", CultureInfo.InvariantCulture)
            ElseIf nativeDimensions Then
                Dim width = Math.Abs(CDec(dimension.y2) - CDec(dimension.y1)) / geometryFactor
                dimension.text_string = width.ToString("0.########", CultureInfo.InvariantCulture)
            End If
            If nativeDimensions Then
                dimension.dim_linear_factor = 1D / geometryFactor
                dimension.dim_style_name = Get_DimStyle(scale)
                dimension.dim_text_height = CDbl(clsRCB_RenderContext.Framed_Note_Height_On_Paper)
                references.Add(dimension)
                Continue For
            End If
            For Each part In clsRCB_DimensionLayout.Create_Preview(dimension)
                part.stroke_color = ENUM_Color.LightBlue
                references.Add(part)
            Next
        Next
        Dim leftBottom As New cSTR_Point(preview.MinimumX, preview.LeftCenter - preview.LeftWidth / 2D)
        Dim leftTop As New cSTR_Point(preview.MinimumX, preview.LeftCenter + preview.LeftWidth / 2D)
        Dim rightBottom As New cSTR_Point(preview.MaximumX, preview.RightCenter - preview.RightWidth / 2D)
        Dim rightTop As New cSTR_Point(preview.MaximumX, preview.RightCenter + preview.RightWidth / 2D)
        Dim leftBreak = DirectCast(references.Add_BreakLine(leftBottom, leftTop, scale), cSTR_DrawingPolyline)
        Dim rightBreak = DirectCast(references.Add_BreakLine(rightBottom, rightTop, scale), cSTR_DrawingPolyline)
        leftBreak.stroke_color = ENUM_Color.Gray
        rightBreak.stroke_color = ENUM_Color.Gray
        Dim transverseAxisName = If(model.SectionAxisLabel, String.Empty).Trim()
        If SYS_Config_Settings.Misc.ShowSectionAxes AndAlso transverseAxisName.Length > 0 Then
            'Trục mặt cắt chiếu thành đường ngang tại Y=0, không dịch theo tâm của từng nhịp.
            Dim dimensionBounds = clsRCB_FloorRenderer.Get_Preview_Bounds(references)
            Dim occupied = New KCS_DrawingObjectData()
            occupied.AddRange(references)
            For Each note In preview.PlanNotes
                occupied.AddRange(note.Primitives)
            Next
            Dim occupiedBounds = clsRCB_FloorRenderer.Get_Preview_Bounds(occupied)
            'Chừa khoảng thoáng từ mép phải vòng A đến toàn bộ DIM và ghi chú bên trong.
            Dim lineStartX = Math.Min(preview.MinimumX - 5D * height, CDec(occupiedBounds.Left) - 2D * ringHeight)
            Dim lineEndX = Math.Max(preview.MaximumX + 5D * height, CDec(dimensionBounds.Right) + height)
            Dim axisLabel = DirectCast(references.Add_Text(New cSTR_Point(lineStartX, 0D), transverseAxisName, ringHeight, 0D, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.AXIS_LABEL), cSTR_DrawingText)
            Dim radius = Math.Max(ringHeight, CDec(clsRCB_RebarNotes.Get_Note_Bounds(axisLabel).Width) / 2D + ringHeight / 4D)
            axisLabel.insertPoint.X = lineStartX - radius
            references.Add_Circle(axisLabel.insertPoint.X, 0D, radius, ENUM_DrawingObjectLayer.AXIS_CIRCLE)
            references.Add_Line(lineStartX, 0D, lineEndX, 0D, ENUM_DrawingObjectLayer.AXIS)
        End If
        For Each item In references
            item.is_ForSelectObject = False
            item.is_NotForCAD = True
        Next
    End Sub

    ''' <summary>Đặt vòng trục tiếp xúc đầu đường tim, đo chiều rộng chữ để tên dài vẫn nằm trong vòng.</summary>
    Private Shared Sub Prepare_Plan_Annotations_Ex_Axis_Label(drawing As KCS_DrawingObjectData, x As Decimal, lineEnd As Decimal, label As String, height As Decimal, above As Boolean)
        Dim text = DirectCast(drawing.Add_Text(New cSTR_Point(x, lineEnd), label, height, 0, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.AXIS_LABEL), cSTR_DrawingText)
        Dim radius = Math.Max(height, CDec(clsRCB_RebarNotes.Get_Note_Bounds(text).Width) / 2D + height / 4D)
        Dim offset = radius
        If Not above Then offset = -radius
        text.insertPoint.Y = lineEnd + offset
        text.stroke_color = ENUM_Color.White
        Dim circle = DirectCast(drawing.Add_Circle(x, text.insertPoint.Y, radius, ENUM_DrawingObjectLayer.AXIS_CIRCLE), cSTR_DrawingCircle)
        circle.stroke_color = ENUM_Color.LightBlue
    End Sub

End Class
