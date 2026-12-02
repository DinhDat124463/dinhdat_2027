Imports System.Windows
Imports System.Windows.Media
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Bố trí ghi chú mặt cắt theo vai trò và hình học; không dùng số hiệu thanh để chọn vùng hoặc hàng, không sửa model đầu vào.</summary>
Public Class clsRBS_NoteLayout
    ''' <summary>Xếp vòng theo đường kính và khoảng chữ thực, giữ ghi chú đai ở hàng cắt đường bao và dựng lại đường dẫn; lỗi trả qua msg_error.</summary>
    Public Shared Function Arrange_Notes(drawing As KCS_DrawingObjectData, info As cSTR_RBS_Section_Info, centerX As Decimal, topY As Decimal, msg_error As List(Of String)) As Boolean
        Return Arrange_Notes(drawing, info, centerX, topY, msg_error, False)
    End Function

    Friend Shared Function Arrange_Notes(drawing As KCS_DrawingObjectData, info As cSTR_RBS_Section_Info, centerX As Decimal, topY As Decimal, msg_error As List(Of String), useCompactNotes As Boolean) As Boolean
        msg_error.Clear()
        If drawing Is Nothing OrElse info Is Nothing OrElse info.Section Is Nothing Then
            msg_error.Add("Chưa có dữ liệu để bố trí ghi chú mặt cắt.")
            Return False
        End If
        If molSYS_VAR_RBS.SYS_RBS_Keep_Note_Template_Positions Then Return True
        Dim groups = Arrange_Notes_Ex_Collect(drawing, info, CDbl(centerX), CDbl(topY))
        If groups.Count = 0 Then Return True
        For Each group In groups.Where(Function(item) item.IsStirrup)
            If group.StirrupContours.Count = 0 OrElse group.StirrupMinY > group.StirrupMaxY Then
                msg_error.Add("Không tìm được đường bao cốt đai để bố trí ghi chú mặt cắt.")
                Return False
            End If
        Next
        Dim noteTexts = groups.SelectMany(Function(group) group.Items).OfType(Of cSTR_DrawingText)()
        Dim h As Double = noteTexts.Max(Function(item) CDbl(item.height))
        Dim bottomY As Double = CDbl(topY - info.Section.H * info.ScaleFactor)
        Dim lowerEdge As Double = bottomY
        If info.IsFoundationBeam Then lowerEdge -= CDbl(kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_LotMong_T1 * info.ScaleFactor)
        For Each isRight As Boolean In New Boolean() {False, True}
            Dim column = groups.Where(Function(group) group.IsRight = isRight).ToList()
            If column.Count = 0 Then Continue For
            Arrange_Notes_Ex_Align_Column(column, CDbl(centerX), CDbl(info.Section.B * info.ScaleFactor), h, isRight, useCompactNotes)
            Dim middle As New List(Of cSTR_RBS_NoteLayoutGroup)()
            Dim outside As New List(Of cSTR_RBS_NoteLayoutGroup)()
            Dim stirrups = column.Where(Function(group) group.IsStirrup).ToList()
            If stirrups.Count > 0 Then
                Dim packed = Arrange_Notes_Ex_Pack_Middle(stirrups, CDbl(topY), bottomY, h)
                If Not packed AndAlso stirrups.Count = 1 Then
                    packed = Arrange_Notes_Ex_Pack_Middle(stirrups, CDbl(topY), bottomY, h, allowStirrupNearEdge:=True)
                End If
                If Not packed Then
                    'Khi hai vòng không đủ chỗ tiếp xúc, vẫn giữ hàng giao đúng đường bao từng đai.
                    For Each group In stirrups
                        Dim targetY = Math.Max(group.StirrupMinY, Math.Min(group.StirrupMaxY, CDec(group.DesiredY)))
                        Arrange_Notes_Ex_Move_Glyphs(group, 0, CDbl(targetY - group.Anchor.center_point.Y))
                    Next
                End If
                middle.AddRange(stirrups)
            End If
            Dim preferredGroups = column.Where(Function(group) group.IsMiddle AndAlso Not middle.Contains(group))
            Dim preferred = preferredGroups.OrderByDescending(Function(group) group.DesiredY).ThenBy(Function(group) group.Id).ToList()
            Dim inner = column.Where(Function(group) group.IsInner).OrderByDescending(Function(group) group.Depth).ThenBy(Function(group) group.Id).ToList()
            For Each group In preferred.Concat(inner)
                Dim trial As New List(Of cSTR_RBS_NoteLayoutGroup)(middle)
                trial.Add(group)
                If Arrange_Notes_Ex_Pack_Middle(trial, CDbl(topY), bottomY, h) Then
                    middle = trial
                Else
                    outside.Add(group)
                End If
            Next
            outside.AddRange(column.Where(Function(group) Not group.IsMiddle AndAlso Not group.IsInner))
            Arrange_Notes_Ex_Pack_Outside(outside, True, CDbl(topY), h)
            Arrange_Notes_Ex_Pack_Outside(outside, False, lowerEdge, h)
        Next
        If Not Arrange_Notes_Ex_Find_Stirrup_Targets(groups, msg_error) Then Return False
        Arrange_Notes_Ex_Reserve_Route_Space(groups, h, useCompactNotes)
        If useCompactNotes Then
            Arrange_Notes_Ex_Move_Inner_Notes_Right(drawing, groups, info, centerX, h)
        End If
        Arrange_Notes_Ex_Draw_Routes(drawing, groups, useCompactNotes)
        If Not Arrange_Notes_Ex_Validate(groups, msg_error) Then msg_error.Clear()
        Return True
    End Function

    ''' <summary>Đặt K/K3 sang phải sau khi xếp cột; chỉ phản chiếu nhóm còn ở trái để giữ đúng hướng chữ của nhóm đã nối nằm bên phải.</summary>
    Private Shared Sub Arrange_Notes_Ex_Move_Inner_Notes_Right(drawing As KCS_DrawingObjectData, groups As List(Of cSTR_RBS_NoteLayoutGroup), info As cSTR_RBS_Section_Info, centerX As Decimal, h As Double)
        Dim relocated = groups.Where(Function(group) group.Id >= 7 AndAlso group.Id <= 10).ToList()
        If relocated.Count = 0 Then Return
        For Each group In relocated
            If group.IsRight Then Continue For
            group.IsRight = True
            For Each circle In group.Circles
                circle.center_point.X = 2D * centerX - circle.center_point.X
            Next
            For Each caption In group.Items.OfType(Of cSTR_DrawingText)()
                caption.insertPoint.X = 2D * centerX - caption.insertPoint.X
                If caption.hAlign = ENUM_TextHAlign.Left Then
                    caption.hAlign = ENUM_TextHAlign.Right
                ElseIf caption.hAlign = ENUM_TextHAlign.Right Then
                    caption.hAlign = ENUM_TextHAlign.Left
                End If
            Next
        Next

        For Each isTop As Boolean In New Boolean() {True, False}
            Dim sideNotes = relocated.Where(Function(group) group.IsTop = isTop).ToList()
            If sideNotes.Count = 0 Then Continue For
            Dim references = groups.Where(Function(group) group.IsTop = isTop AndAlso group.Id >= 3 AndAlso group.Id <= 6).OrderByDescending(Function(group) group.Anchor.center_point.Y).ToList()
            Dim orderedNotes As List(Of cSTR_RBS_NoteLayoutGroup)
            If isTop Then
                orderedNotes = sideNotes.OrderByDescending(Function(group) group.Id).ToList()
            Else
                orderedNotes = sideNotes.OrderBy(Function(group) group.Id).ToList()
            End If
            Dim rowSpacing As Double = Arrange_Notes_Ex_Get_Row_Spacing(orderedNotes(0), orderedNotes.Last())
            Dim firstReferenceY As Double = CDbl(orderedNotes(0).Anchor.center_point.Y)
            If references.Count > 0 Then
                firstReferenceY = CDbl(references(0).Anchor.center_point.Y)
                If references.Count > 1 Then
                    rowSpacing = CDbl(references(0).Anchor.center_point.Y - references(1).Anchor.center_point.Y)
                End If
            End If
            For index As Integer = 0 To orderedNotes.Count - 1
                Dim referenceIndex As Integer = index
                If orderedNotes.Count = 1 AndAlso references.Count > 1 Then
                    If (isTop AndAlso orderedNotes(index).Id = 7) OrElse (Not isTop AndAlso orderedNotes(index).Id = 10) Then
                        referenceIndex = 1
                    End If
                End If
                Dim rowY As Double = firstReferenceY - referenceIndex * rowSpacing - rowSpacing / 3D
                Arrange_Notes_Ex_Move_Glyphs(orderedNotes(index), 0, rowY - CDbl(orderedNotes(index).Anchor.center_point.Y))
            Next
        Next
        Arrange_Notes_Ex_Align_Column(relocated, CDbl(centerX), CDbl(info.Section.B * info.ScaleFactor), h, True, True)
        Arrange_Notes_Ex_Reserve_Route_Space(relocated, h, True)
        Arrange_Notes_Ex_Clear_Vertical_Dim(drawing, relocated, info.DrawingConfig.DrawScale, h)
        Arrange_Notes_Ex_Reserve_Route_Space(relocated, h, True)
    End Sub

    ''' <summary>Nhích cả cặp vòng khi glyph chạm DIM đứng, giữ tọa độ DIM và khoảng cách giữa hai vòng.</summary>
    Private Shared Sub Arrange_Notes_Ex_Clear_Vertical_Dim(drawing As KCS_DrawingObjectData, groups As List(Of cSTR_RBS_NoteLayoutGroup), scale As Integer, h As Double)
        Dim dimensions = drawing.OfType(Of cSTR_DrawingDIM)().Where(Function(item) item.dim_direction = ENUM_Direction.Y AndAlso item.dim_side = ENUM_SideValue.BottomRight).ToList()
        If dimensions.Count = 0 Then Return
        Dim renderer As New clsRCB_PrimitiveClip(scale)
        Dim nativeDimensions As New KCS_DrawingObjectData()
        nativeDimensions.AddRange(dimensions)
        Dim previewDimensions = clsRCB_DrawingXData.Create_Preview_Drawing(nativeDimensions)
        Dim footprints = previewDimensions.Select(Function(item) renderer.Capture_Footprint(item)).Where(Function(footprint) Not footprint.Bounds.IsEmpty).ToList()
        Dim gap As Double = 0.15 * h
        For Each isTop As Boolean In New Boolean() {True, False}
            Dim sideNotes = groups.Where(Function(group) group.IsTop = isTop).ToList()
            Dim glyphs = sideNotes.SelectMany(Function(group) group.Items).Where(Function(item) TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle).ToList()
            Dim bounds As Rect = Rect.Empty
            Dim obstacles As Rect = Rect.Empty
            For Each glyph In glyphs
                Dim glyphFootprint = renderer.Capture_Footprint(glyph)
                Dim glyphBounds = glyphFootprint.Bounds
                If glyphBounds.IsEmpty Then Continue For
                bounds.Union(glyphBounds)
                For Each footprint In footprints
                    If Not footprint.Bounds.IntersectsWith(glyphBounds) OrElse footprint.FillContainsWithDetail(glyphFootprint) = IntersectionDetail.Empty Then Continue For
                    Dim verticalStrip As New RectangleGeometry(New Rect(glyphBounds.Left, footprint.Bounds.Top, glyphBounds.Width, footprint.Bounds.Height))
                    Dim localObstacle = Geometry.Combine(footprint, verticalStrip, GeometryCombineMode.Intersect, Nothing)
                    obstacles.Union(localObstacle.Bounds)
                Next
            Next
            If obstacles.IsEmpty Then Continue For
            Dim offset As Double = obstacles.Top - gap - bounds.Bottom
            If isTop Then offset = obstacles.Bottom + gap - bounds.Top
            For Each group In sideNotes
                Arrange_Notes_Ex_Move_Glyphs(group, 0, offset)
            Next
        Next
    End Sub

    ''' <summary>Thu nhóm và điểm chỉ gốc; gắn đường bao đai theo thứ tự đai chính rồi đai bổ sung của renderer, độc lập số hiệu thép.</summary>
    Private Shared Function Arrange_Notes_Ex_Collect(drawing As KCS_DrawingObjectData, info As cSTR_RBS_Section_Info, centerX As Double, topY As Double) As List(Of cSTR_RBS_NoteLayoutGroup)
        Dim groups As New List(Of cSTR_RBS_NoteLayoutGroup)()
        Dim noteObjects = drawing.Where(Function(item) item.indentify_data IsNot Nothing AndAlso item.indentify_data.order_id >= 1001 AndAlso item.indentify_data.order_id <= 1015)
        Dim hoops = drawing.OfType(Of cSTR_DrawingStructureElement_Stirrup_Round)().ToList()
        Dim mainHoopCount As Integer = 1
        If info.Stirrup IsNot Nothing AndAlso info.Stirrup.Main IsNot Nothing AndAlso info.Stirrup.Main.Type = ENUM_Beam_Stirrup_Shape_Type.Dai_Kep Then mainHoopCount = 2
        For Each entry In noteObjects.GroupBy(Function(item) item.indentify_data.object_part_id)
            Dim group As New cSTR_RBS_NoteLayoutGroup With {.Id = CInt(entry.First().indentify_data.object_id)}
            group.Items.AddRange(entry)
            group.Circles = group.Items.OfType(Of cSTR_DrawingCircle)().Where(Function(item) item.layer = ENUM_DrawingObjectLayer.SOTHEP_CIRCLE).ToList()
            If group.Circles.Count = 0 Then Continue For
            group.Anchor = group.Circles.OrderBy(Function(item) Math.Abs(CDbl(item.center_point.X) - centerX)).First()
            group.IsRight = CDbl(group.Anchor.center_point.X) > centerX
            Dim noteY As Decimal = group.Anchor.center_point.Y
            Dim polylines = group.Items.OfType(Of cSTR_DrawingPolyline)().ToList()
            Dim left As Double = centerX - CDbl(info.Section.B * info.ScaleFactor) / 2
            Dim right As Double = centerX + CDbl(info.Section.B * info.ScaleFactor) / 2
            For Each route In polylines
                If route.points.Count <> 2 Then Continue For
                If group.Id = 13 AndAlso Object.ReferenceEquals(route, polylines.First()) Then Continue For
                If Math.Abs(route.points.Last().Y - noteY) > 0.001D Then Continue For
                group.Routes.Add(route)
                Dim point = route.points.First()
                If CDbl(point.X) >= left - 0.001 AndAlso CDbl(point.X) <= right + 0.001 Then
                    group.Targets.Add(New cSTR_Point(point.X, point.Y))
                End If
            Next
            If group.IsStirrup Then
                group.Targets.Clear()
                For Each tick In group.Items.OfType(Of cSTR_DrawingLine)()
                    group.Targets.Add(New cSTR_Point((tick.start_point.X + tick.end_point.X) / 2D, (tick.start_point.Y + tick.end_point.Y) / 2D))
                Next
                Dim groupHoops As IEnumerable(Of cSTR_DrawingStructureElement_Stirrup_Round) = hoops.Take(mainHoopCount)
                If group.Id = 2 Then groupHoops = hoops.Skip(mainHoopCount)
                group.StirrupMinY = Decimal.MinValue
                group.StirrupMaxY = Decimal.MaxValue
                For Each hoop In groupHoops
                    Dim contours = molFunc_RBS.RCB_Draw_Section_Ex_Get_Stirrup_Contour(hoop, info.DrawingConfig.DrawScale)
                    Dim points = contours.SelectMany(Function(contour) contour).ToList()
                    If points.Count < 2 Then
                        group.StirrupContours.Clear()
                        Exit For
                    End If
                    group.StirrupContours.Add(contours)
                    group.StirrupMinY = Math.Max(group.StirrupMinY, points.Min(Function(point) point.Y))
                    group.StirrupMaxY = Math.Min(group.StirrupMaxY, points.Max(Function(point) point.Y))
                Next
            End If
            If group.Targets.Count = 0 Then
                Dim shelf = group.Routes.LastOrDefault()
                If shelf IsNot Nothing Then group.Targets.Add(New cSTR_Point(shelf.points.Last().X, shelf.points.Last().Y))
            End If
            Dim targetY As Double = CDbl(noteY)
            If group.Targets.Count > 0 Then targetY = group.Targets.Average(Function(point) CDbl(point.Y))
            If group.IsStirrup AndAlso group.StirrupContours.Count > 0 Then
                Dim textHeight = group.Items.OfType(Of cSTR_DrawingText)().Max(Function(item) item.height)
                Dim requestedY = molFunc_RBS.RCB_Draw_Section_Ex_Get_Stirrup_Note_Y(info, CDec(topY), textHeight, group.Id)
                targetY = CDbl(Math.Max(group.StirrupMinY, Math.Min(group.StirrupMaxY, requestedY)))
            End If
            Select Case group.Id
                Case 3, 5, 7, 9, 14
                    group.IsTop = True
                Case 4, 6, 8, 10, 15
                    group.IsTop = False
                Case Else
                    group.IsTop = targetY >= topY - CDbl(info.Section.H * info.ScaleFactor) / 2
            End Select
            group.IsMiddle = group.IsStirrup OrElse group.Id = 12 OrElse group.Id = 13
            group.IsInner = group.Id >= 7 AndAlso group.Id <= 10
            group.DesiredY = targetY
            If group.IsTop Then
                group.Depth = topY - targetY
            Else
                group.Depth = targetY - (topY - CDbl(info.Section.H * info.ScaleFactor))
            End If
            groups.Add(group)
        Next
        Return groups
    End Function

    ''' <summary>Căn cùng cột và nới cột ra ngoài khi chữ dài để còn hành lang đường dẫn; dịch riêng glyph, không dịch điểm chỉ.</summary>
    Private Shared Sub Arrange_Notes_Ex_Align_Column(groups As List(Of cSTR_RBS_NoteLayoutGroup), centerX As Double, width As Double, h As Double, isRight As Boolean, useCompactNotes As Boolean)
        Dim columnGap As Double = 8 * h
        Dim glyphGap As Double = 2 * h
        If useCompactNotes Then
            columnGap = 5 * h
            glyphGap = h
        End If
        Dim columnX As Double = centerX - width / 2 - columnGap
        If isRight Then columnX = centerX + width / 2 + columnGap
        For Each group In groups
            Arrange_Notes_Ex_Move_Glyphs(group, columnX - CDbl(group.Anchor.center_point.X), 0)
        Next
        Dim glyphs = groups.SelectMany(Function(group) group.Items).Where(Function(item) TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle).ToList()
        Dim offsetX As Double
        If isRight Then
            offsetX = Math.Max(0, centerX + width / 2 + glyphGap - glyphs.Min(Function(item) clsRCB_TextMeasure.Get_Bounds(item).Left))
        Else
            offsetX = Math.Min(0, centerX - width / 2 - glyphGap - glyphs.Max(Function(item) clsRCB_TextMeasure.Get_Bounds(item).Right))
        End If
        For Each group In groups
            Arrange_Notes_Ex_Move_Glyphs(group, offsetX, 0)
        Next
    End Sub

    ''' <summary>Xếp vòng giữa thân với biên 1,2h và giới hạn giao đai; riêng hàng đai ưu tiên được dùng phần biên khi thiếu chỗ.</summary>
    Private Shared Function Arrange_Notes_Ex_Pack_Middle(groups As List(Of cSTR_RBS_NoteLayoutGroup), topY As Double, bottomY As Double, h As Double, Optional allowStirrupNearEdge As Boolean = False) As Boolean
        Dim mainStirrup = groups.FirstOrDefault(Function(group) group.Id = 1)
        Dim additionalStirrup = groups.FirstOrDefault(Function(group) group.Id = 2)
        If mainStirrup IsNot Nothing AndAlso additionalStirrup IsNot Nothing Then
            Return Arrange_Notes_Ex_Pack_Stirrup_Pair(groups, mainStirrup, additionalStirrup, topY, bottomY, h)
        End If
        Dim ordered = groups.OrderByDescending(Function(group) group.DesiredY).ThenBy(Function(group) group.Id).ToList()
        Dim offsets As New List(Of Double) From {0}
        For index As Integer = 1 To ordered.Count - 1
            offsets.Add(offsets.Last() + Arrange_Notes_Ex_Get_Row_Spacing(ordered(index - 1), ordered(index)))
        Next
        Dim highest As Double = Double.PositiveInfinity
        Dim lowest As Double = Double.NegativeInfinity
        Dim desired As Double = 0
        For index As Integer = 0 To ordered.Count - 1
            Dim group = ordered(index)
            Dim margin As Double = 1.2 * h
            If group.IsStirrup AndAlso allowStirrupNearEdge Then margin = 0
            Dim rowMin As Double = bottomY + margin + group.Anchor.radius
            Dim rowMax As Double = topY - margin - group.Anchor.radius
            If group.IsStirrup Then
                rowMin = Math.Max(rowMin, CDbl(group.StirrupMinY))
                rowMax = Math.Min(rowMax, CDbl(group.StirrupMaxY))
            End If
            lowest = Math.Max(lowest, rowMin + offsets(index))
            highest = Math.Min(highest, rowMax + offsets(index))
            desired += group.DesiredY + offsets(index)
        Next
        If lowest > highest Then Return False
        Dim firstY As Double = Math.Max(lowest, Math.Min(highest, desired / ordered.Count))
        For index As Integer = 0 To ordered.Count - 1
            Dim group = ordered(index)
            Arrange_Notes_Ex_Move_Glyphs(group, 0, firstY - offsets(index) - CDbl(group.Anchor.center_point.Y))
        Next
        Return True
    End Function

    ''' <summary>Căn cặp đai gần giữa thân trong khoảng cả hai hàng cắt đúng đai; chừa đủ chữ giữa hai hàng, nhóm khác ghép ngoài cặp.</summary>
    Private Shared Function Arrange_Notes_Ex_Pack_Stirrup_Pair(groups As List(Of cSTR_RBS_NoteLayoutGroup), main As cSTR_RBS_NoteLayoutGroup, additional As cSTR_RBS_NoteLayoutGroup, topY As Double, bottomY As Double, h As Double) As Boolean
        Dim centerY As Double = (topY + bottomY) / 2
        Dim positions As New Dictionary(Of cSTR_RBS_NoteLayoutGroup, Double)()
        Dim pairSpacing As Double = Arrange_Notes_Ex_Get_Row_Spacing(main, additional)
        positions.Add(main, centerY + pairSpacing / 2D)
        positions.Add(additional, centerY - pairSpacing / 2D)
        Dim remaining = groups.Where(Function(group) Not Object.ReferenceEquals(group, main) AndAlso Not Object.ReferenceEquals(group, additional)).ToList()
        Dim above = remaining.Where(Function(group) group.DesiredY >= centerY).OrderBy(Function(group) group.DesiredY).ThenBy(Function(group) group.Id).ToList()
        Dim below = remaining.Where(Function(group) group.DesiredY < centerY).OrderByDescending(Function(group) group.DesiredY).ThenBy(Function(group) group.Id).ToList()
        Dim previous As cSTR_RBS_NoteLayoutGroup = main
        For Each group In above
            positions.Add(group, positions(previous) + Arrange_Notes_Ex_Get_Row_Spacing(group, previous))
            previous = group
        Next
        previous = additional
        For Each group In below
            positions.Add(group, positions(previous) - Arrange_Notes_Ex_Get_Row_Spacing(previous, group))
            previous = group
        Next
        Dim shiftMin As Double = Double.NegativeInfinity
        Dim shiftMax As Double = Double.PositiveInfinity
        For Each entry In positions
            Dim margin As Double = 1.2 * h
            If entry.Key.IsStirrup Then margin = 0
            Dim radius As Double = entry.Key.Anchor.radius
            Dim rowMin As Double = bottomY + margin + radius
            Dim rowMax As Double = topY - margin - radius
            If entry.Key.IsStirrup Then
                rowMin = Math.Max(rowMin, CDbl(entry.Key.StirrupMinY))
                rowMax = Math.Min(rowMax, CDbl(entry.Key.StirrupMaxY))
            End If
            shiftMin = Math.Max(shiftMin, rowMin - entry.Value)
            shiftMax = Math.Min(shiftMax, rowMax - entry.Value)
        Next
        If shiftMin > shiftMax Then Return False
        Dim shift As Double = Math.Max(shiftMin, Math.Min(shiftMax, 0))
        For Each entry In positions
            Arrange_Notes_Ex_Move_Glyphs(entry.Key, 0, entry.Value + shift - CDbl(entry.Key.Anchor.center_point.Y))
        Next
        Return True
    End Function

    ''' <summary>Xếp cụm ngoài theo lớp từ biên vào sâu; vòng đầu cách biên 1,2h, các hàng sau chừa đủ chiều cao chữ.</summary>
    Private Shared Sub Arrange_Notes_Ex_Pack_Outside(groups As List(Of cSTR_RBS_NoteLayoutGroup), isTop As Boolean, edgeY As Double, h As Double)
        Dim ordered = groups.Where(Function(group) group.IsTop = isTop).OrderBy(Function(group) group.Depth).ThenBy(Function(group) group.Id).ToList()
        Dim direction As Double = -1
        If isTop Then direction = 1
        Dim previous As cSTR_RBS_NoteLayoutGroup = Nothing
        Dim previousY As Double = edgeY + direction * 1.2 * h
        For Each group In ordered
            Dim rowSpacing As Double = group.Anchor.radius
            If previous IsNot Nothing Then rowSpacing = Arrange_Notes_Ex_Get_Row_Spacing(previous, group)
            Dim y As Double = previousY + direction * rowSpacing
            Arrange_Notes_Ex_Move_Glyphs(group, 0, y - CDbl(group.Anchor.center_point.Y))
            previousY = y
            previous = group
        Next
    End Sub

    ''' <summary>Tính khoảng tâm hai hàng từ đường kính vòng và glyph thật, giữ cỡ chữ ghi chú.</summary>
    Private Shared Function Arrange_Notes_Ex_Get_Row_Spacing(first As cSTR_RBS_NoteLayoutGroup, second As cSTR_RBS_NoteLayoutGroup) As Double
        Dim spacing As Double = first.Anchor.radius + second.Anchor.radius
        For Each group In New cSTR_RBS_NoteLayoutGroup() {first, second}
            Dim captions = group.Items.OfType(Of cSTR_DrawingText)().Where(Function(item) item.hAlign <> ENUM_TextHAlign.Center)
            For Each caption In captions
                Dim bounds = clsRCB_TextMeasure.Get_Bounds(caption)
                Dim captionGap As Decimal = CDec(bounds.Top) - group.Anchor.center_point.Y
                Dim requiredSpacing = molRender.Draw_Rebar_Note_Ex_Get_Row_Spacing(caption, captionGap)
                spacing = Math.Max(spacing, CDbl(requiredSpacing))
            Next
        Next
        Return spacing
    End Function

    ''' <summary>Dịch chữ và vòng tròn theo mm, giữ mọi điểm chỉ và nét thu gom cố định.</summary>
    Private Shared Sub Arrange_Notes_Ex_Move_Glyphs(group As cSTR_RBS_NoteLayoutGroup, dx As Double, dy As Double)
        Dim points As New HashSet(Of cSTR_Point)()
        For Each item In group.Items
            If TypeOf item Is cSTR_DrawingCircle Then
                points.Add(DirectCast(item, cSTR_DrawingCircle).center_point)
            ElseIf TypeOf item Is cSTR_DrawingText Then
                points.Add(DirectCast(item, cSTR_DrawingText).insertPoint)
            End If
        Next
        For Each point In points
            point.Move(New cSTR_Point(CDec(dx), CDec(dy)))
        Next
    End Sub

    ''' <summary>Giữ điểm gãy của thép dọc theo tỷ lệ 1:2; với đai trả chính giao điểm đã tìm trên hàng ngang.</summary>
    Private Shared Function Arrange_Notes_Ex_Get_Elbow(group As cSTR_RBS_NoteLayoutGroup, target As cSTR_Point, useCompactNotes As Boolean) As cSTR_Point
        Dim noteY As Decimal = group.Anchor.center_point.Y
        Dim direction As Decimal = -1D
        If group.IsRight Then direction = 1D
        Dim elbowX As Decimal = target.X
        If Not group.IsStirrup Then
            Dim horizontalFactor As Decimal = 0.5D
            If useCompactNotes Then horizontalFactor = 0.32D
            elbowX += direction * horizontalFactor * Math.Abs(noteY - target.Y)
        End If
        Return New cSTR_Point(elbowX, noteY)
    End Function

    ''' <summary>Tìm lại giao điểm từ tâm vòng theo phía đặt ghi chú, lấy một điểm cho từng đai và gộp các điểm trùng.</summary>
    Private Shared Function Arrange_Notes_Ex_Find_Stirrup_Targets(groups As List(Of cSTR_RBS_NoteLayoutGroup), msg_error As List(Of String)) As Boolean
        For Each group In groups.Where(Function(item) item.IsStirrup)
            Dim side As ENUM_RBS_NoteSide = ENUM_RBS_NoteSide.Left
            If group.IsRight Then side = ENUM_RBS_NoteSide.Right
            group.Targets.Clear()
            For Each contours In group.StirrupContours
                Dim target = molFunc_RBS.RCB_Draw_Section_Ex_Get_Stirrup_Intersection(contours, group.Anchor.center_point.Y, side)
                If target Is Nothing Then
                    msg_error.Add("Hàng ghi chú cốt đai không giao với đường bao đai cần chỉ.")
                    Return False
                End If
                If Not group.Targets.Any(Function(point) Math.Abs(point.X - target.X) <= 0.001D) Then group.Targets.Add(target)
            Next
        Next
        Return True
    End Function

    ''' <summary>Dịch cả cột glyph ra ngoài khi điểm gãy cần thêm chỗ; giữ nguyên độ nghiêng RCB cũ, các điểm chỉ và chuỗi vòng tròn tiếp xúc.</summary>
    Private Shared Sub Arrange_Notes_Ex_Reserve_Route_Space(groups As List(Of cSTR_RBS_NoteLayoutGroup), h As Double, useCompactNotes As Boolean)
        For Each isRight As Boolean In New Boolean() {False, True}
            Dim column = groups.Where(Function(group) group.IsRight = isRight).ToList()
            Dim offsetX As Double = 0
            If useCompactNotes Then
                For Each group In column
                    offsetX = Arrange_Notes_Ex_Reserve_Route_Space_Ex_Get_Offset({group}, h, isRight, True, offsetX)
                Next
            Else
                offsetX = Arrange_Notes_Ex_Reserve_Route_Space_Ex_Get_Offset(column, h, isRight, False, 0)
            End If
            For Each group In column
                Arrange_Notes_Ex_Move_Glyphs(group, offsetX, 0)
            Next
        Next
    End Sub

    Private Shared Function Arrange_Notes_Ex_Reserve_Route_Space_Ex_Get_Offset(groups As IEnumerable(Of cSTR_RBS_NoteLayoutGroup), h As Double, isRight As Boolean, useCompactNotes As Boolean, offset As Double) As Double
        Dim elbows = groups.SelectMany(Function(group) group.Targets.Select(Function(target) Arrange_Notes_Ex_Get_Elbow(group, target, useCompactNotes))).ToList()
        If elbows.Count = 0 Then Return offset
        Dim glyphs = groups.SelectMany(Function(group) group.Items).Where(Function(item) TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle).ToList()
        If isRight Then
            Return Math.Max(offset, CDbl(elbows.Max(Function(point) point.X)) + 0.5 * h - glyphs.Min(Function(item) clsRCB_TextMeasure.Get_Bounds(item).Left))
        End If
        Return Math.Min(offset, CDbl(elbows.Min(Function(point) point.X)) - 0.5 * h - glyphs.Max(Function(item) clsRCB_TextMeasure.Get_Bounds(item).Right))
    End Function

    ''' <summary>Dựng đường đai ngang và tick tại giao điểm mới; giữ nhánh thép dọc 1:2, điểm chỉ và collector của nhóm khác.</summary>
    Private Shared Sub Arrange_Notes_Ex_Draw_Routes(drawing As KCS_DrawingObjectData, groups As List(Of cSTR_RBS_NoteLayoutGroup), useCompactNotes As Boolean)
        For Each group In groups
            For Each route In group.Routes
                drawing.Remove(route)
                group.Items.Remove(route)
            Next
            If group.IsStirrup Then
                For Each tick In group.Items.OfType(Of cSTR_DrawingLine)().ToList()
                    drawing.Remove(tick)
                    group.Items.Remove(tick)
                Next
            End If
            Dim direction As Decimal = -1D
            If group.IsRight Then direction = 1D
            Dim noteY As Decimal = group.Anchor.center_point.Y
            Dim startX As Decimal = group.Anchor.center_point.X - direction * CDec(group.Anchor.radius)
            Dim elbows As New List(Of cSTR_Point)()
            For Each target In group.Targets
                Dim elbow As cSTR_Point = Arrange_Notes_Ex_Get_Elbow(group, target, useCompactNotes)
                elbows.Add(elbow)
                If group.IsStirrup Then
                    Dim textHeight = group.Items.OfType(Of cSTR_DrawingText)().Max(Function(item) item.height)
                    molFunc_RBS.RCB_Draw_Section_Ex_Add_Note_Tick(drawing, target, textHeight)
                    Dim tick = drawing.Last()
                    tick.indentify_data = group.Anchor.indentify_data
                    tick.is_ForSelectObject = group.Anchor.is_ForSelectObject
                    group.Items.Add(tick)
                Else
                    Arrange_Notes_Ex_Add_Route(drawing, group, New List(Of cSTR_Point) From {New cSTR_Point(target.X, target.Y), elbow})
                End If
            Next
            If elbows.Count = 0 Then Continue For
            Dim endX As Decimal = elbows.Max(Function(point) point.X)
            If group.IsRight Then endX = elbows.Min(Function(point) point.X)
            Arrange_Notes_Ex_Add_Route(drawing, group, New List(Of cSTR_Point) From {New cSTR_Point(startX, noteY), New cSTR_Point(endX, noteY)})
        Next
    End Sub

    ''' <summary>Thêm primitive đường dẫn với đúng định danh nhóm và layer chỉ thép của renderer.</summary>
    Private Shared Sub Arrange_Notes_Ex_Add_Route(drawing As KCS_DrawingObjectData, group As cSTR_RBS_NoteLayoutGroup, points As List(Of cSTR_Point))
        Dim route As New cSTR_DrawingPolyline With {.points = points, .layer = ENUM_DrawingObjectLayer.CHI, .indentify_data = group.Anchor.indentify_data, .is_ForSelectObject = group.Anchor.is_ForSelectObject}
        drawing.Add(route)
        group.Items.Add(route)
    End Sub

    ''' <summary>Kiểm tra đủ glyph khác nhóm và đường dẫn bằng WPF; dựng danh sách và hình học glyph một lần trong lượt không sửa tọa độ, cho phép tiếp xúc vòng tròn.</summary>
    Private Shared Function Arrange_Notes_Ex_Validate(groups As List(Of cSTR_RBS_NoteLayoutGroup), msg_error As List(Of String)) As Boolean
        Dim strokeCache As New Dictionary(Of Object, PathGeometry)()
        Dim glyphCache As New Dictionary(Of cSTR_DrawingObject, Geometry)()
        Dim glyphsByGroup As New List(Of List(Of cSTR_DrawingObject))()
        For Each group In groups
            Dim glyphs = group.Items.Where(Function(item) TypeOf item Is cSTR_DrawingCircle OrElse TypeOf item Is cSTR_DrawingText).ToList()
            glyphsByGroup.Add(glyphs)
        Next
        For firstIndex As Integer = 0 To groups.Count - 1
            Dim group = groups(firstIndex)
            For secondIndex As Integer = firstIndex + 1 To groups.Count - 1
                For Each glyph In glyphsByGroup(firstIndex)
                    Dim firstGeometry = Arrange_Notes_Ex_Glyph_Geometry(glyph, glyphCache)
                    For Each occupied In glyphsByGroup(secondIndex)
                        If Arrange_Notes_Ex_Glyphs_Intersect(firstGeometry, Arrange_Notes_Ex_Glyph_Geometry(occupied, glyphCache)) Then
                            msg_error.Add("Không bố trí được ghi chú mặt cắt: chữ hoặc vòng tròn của các nhóm thép bị chồng nhau.")
                            Return False
                        End If
                    Next
                Next
            Next
            Dim routes = group.Items.OfType(Of cSTR_DrawingPolyline)().ToList()
            Dim ticks = group.Items.OfType(Of cSTR_DrawingLine)().ToList()
            For otherIndex As Integer = 0 To groups.Count - 1
                If Object.ReferenceEquals(groups(otherIndex), group) Then Continue For
                For Each glyph In glyphsByGroup(otherIndex)
                    Dim obstacle = Arrange_Notes_Ex_Glyph_Geometry(glyph, glyphCache)
                    For Each route In routes
                        For index As Integer = 1 To route.points.Count - 1
                            If Arrange_Notes_Ex_Line_Hits_Glyph(route.points(index - 1), route.points(index), obstacle, strokeCache) Then
                                msg_error.Add("Không bố trí được ghi chú mặt cắt: đường dẫn xuyên chữ hoặc vòng tròn của nhóm khác.")
                                Return False
                            End If
                        Next
                    Next
                    For Each tick In ticks
                        If Arrange_Notes_Ex_Line_Hits_Glyph(tick.start_point, tick.end_point, obstacle, strokeCache) Then
                            msg_error.Add("Không bố trí được ghi chú mặt cắt: vạch chỉ thép xuyên ghi chú khác.")
                            Return False
                        End If
                    Next
                Next
            Next
        Next
        Return True
    End Function

    ''' <summary>Tạo hình học kiểm tra từ vòng tròn thật hoặc bounds chữ thật, co 0,001 mm để cho phép tiếp xúc biên; cache chỉ dùng trong một lượt kiểm tra không dịch hình hoặc sửa chữ.</summary>
    Private Shared Function Arrange_Notes_Ex_Glyph_Geometry(item As cSTR_DrawingObject, Optional glyphCache As Dictionary(Of cSTR_DrawingObject, Geometry) = Nothing) As Geometry
        Dim geometry As Geometry = Nothing
        If glyphCache IsNot Nothing AndAlso glyphCache.TryGetValue(item, geometry) Then Return geometry
        If TypeOf item Is cSTR_DrawingCircle Then
            Dim circle = DirectCast(item, cSTR_DrawingCircle)
            geometry = New EllipseGeometry(New Point(CDbl(circle.center_point.X), CDbl(circle.center_point.Y)), Math.Max(0, circle.radius - 0.001), Math.Max(0, circle.radius - 0.001))
        Else
            Dim bounds = clsRCB_TextMeasure.Get_Bounds(item)
            If bounds.Width > 0.002 AndAlso bounds.Height > 0.002 Then bounds.Inflate(-0.001, -0.001)
            geometry = New RectangleGeometry(bounds)
        End If
        geometry.Freeze()
        If glyphCache IsNot Nothing Then glyphCache.Add(item, geometry)
        Return geometry
    End Function

    ''' <summary>Lọc cặp đoạn–glyph cách xa theo bounds vùng nét thật; cặp gần hoặc tọa độ không an toàn vẫn dùng nguyên phép giao WPF, cache nét chỉ trong một lượt kiểm tra.</summary>
    Private Shared Function Arrange_Notes_Ex_Line_Hits_Glyph(first As cSTR_Point, last As cSTR_Point, obstacle As Geometry, Optional strokeCache As Dictionary(Of Object, PathGeometry) = Nothing) As Boolean
        Dim stroke As PathGeometry = Nothing
        Dim key = Tuple.Create(first.X, first.Y, last.X, last.Y)
        If strokeCache Is Nothing OrElse Not strokeCache.TryGetValue(key, stroke) Then
            Dim segment As New LineGeometry(New Point(CDbl(first.X), CDbl(first.Y)), New Point(CDbl(last.X), CDbl(last.Y)))
            stroke = segment.GetWidenedPathGeometry(New Pen(Brushes.Black, 0.001), 0.00001, ToleranceType.Absolute)
            stroke.Freeze()
            If strokeCache IsNot Nothing Then strokeCache.Add(key, stroke)
        End If
        If Arrange_Notes_Ex_Bounds_Are_Separated(stroke.Bounds, obstacle.Bounds) Then Return False
        Return stroke.FillContainsWithDetail(obstacle, 0.00001, ToleranceType.Absolute) <> IntersectionDetail.Empty
    End Function

    ''' <summary>Chỉ loại cặp có bounds hữu hạn, tọa độ nhỏ hơn một triệu mm và còn cách nhau sau nới 0,25 mm; miền khác giữ phép giao WPF để bảo toàn hành vi làm tròn.</summary>
    Private Shared Function Arrange_Notes_Ex_Bounds_Are_Separated(first As Rect, second As Rect) As Boolean
        If first.IsEmpty OrElse second.IsEmpty Then Return False
        For Each coordinate In New Double() {first.Left, first.Top, first.Right, first.Bottom, second.Left, second.Top, second.Right, second.Bottom}
            If Double.IsNaN(coordinate) OrElse Double.IsInfinity(coordinate) OrElse Math.Abs(coordinate) >= 1000000D Then Return False
        Next
        first.Inflate(0.25, 0.25)
        Return Not first.IntersectsWith(second)
    End Function

    ''' <summary>Lọc glyph ở xa bằng bounds hình học thật, sau đó giữ phép giao WPF và quy tắc tiếp xúc biên hiện có cho mọi cặp còn khả năng chạm.</summary>
    Private Shared Function Arrange_Notes_Ex_Glyphs_Intersect(first As Geometry, second As Geometry) As Boolean
        If Arrange_Notes_Ex_Bounds_Are_Separated(first.Bounds, second.Bounds) Then Return False
        Return first.FillContainsWithDetail(second) <> IntersectionDetail.Empty
    End Function

    ''' <summary>Đặt DIM và tên theo bounds thực riêng của từng mặt cắt; giữ điểm đo và khoảng cách các tầng DIM, không ép tên hoặc DIM của các tiết diện khác chiều cao về cùng hàng.</summary>
    Public Shared Function Align_Row(drawings As List(Of KCS_DrawingObjectData), h As Decimal, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        If drawings.Count = 0 Then Return True
        Dim dimensionPreviews As New Dictionary(Of cSTR_DrawingObject, KCS_DrawingObjectData)()
        For Each drawing In drawings
            For Each dimension In drawing.OfType(Of cSTR_DrawingDIM)()
                dimensionPreviews.Remove(dimension)
            Next
            Dim content As New KCS_DrawingObjectData()
            content.AddRange(drawing.Where(Function(item) Align_Row_Ex_Is_Content(item)))
            Dim bounds = clsRCB_FloorRenderer.Get_Preview_Bounds(clsRCB_DrawingXData.Create_Preview_Drawing(content))
            Dim dimensions = drawing.OfType(Of cSTR_DrawingDIM)().Where(Function(item) item.dim_direction = ENUM_Direction.X).ToList()
            If Not bounds.IsEmpty AndAlso dimensions.Count > 0 Then
                Dim baselines = dimensions.Select(Function(item) Math.Min(item.y1, item.y2) - item.dim_foot).ToList()
                Dim span As Double = baselines.Max() - baselines.Min()
                Dim targetY As Double = bounds.Top - 2D * CDbl(h) - span
                Dim shift As Double = Math.Min(targetY - baselines.Min(), dimensions.Min(Function(item) item.dim_foot))
                For Each dimension In dimensions
                    dimension.dim_side = ENUM_SideValue.BottomRight
                    dimension.dim_foot -= shift
                Next
                Dim axis As New KCS_DrawingObjectData()
                axis.AddRange(drawing.Where(Function(item) item.layer = ENUM_DrawingObjectLayer.AXIS_CIRCLE OrElse item.layer = ENUM_DrawingObjectLayer.AXIS_LABEL))
                clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(axis, New cSTR_Point(0, CDec(shift)))
            End If
            Place_Title_Ex_With_Dimensions(drawing, h, dimensionPreviews)
        Next
        Dim all As New KCS_DrawingObjectData()
        Dim sectionNotes As New List(Of cSTR_RBS_NoteLayoutGroup)()
        For Each drawing In drawings
            all.AddRange(drawing)
            Dim notes As New cSTR_RBS_NoteLayoutGroup()
            notes.Items.AddRange(drawing.Where(Function(item) item.indentify_data IsNot Nothing AndAlso item.indentify_data.order_id >= 1001 AndAlso item.indentify_data.order_id <= 1015))
            sectionNotes.Add(notes)
        Next
        Arrange_Notes_Ex_Validate(sectionNotes, msg_error)
        If Not Validate_Drawing_Ex_With_Dimensions(all, msg_error, dimensionPreviews) Then msg_error.Clear()
        Return True
    End Function

    ''' <summary>Chọn nội dung thực quyết định đáy bố trí, bỏ DIM, tên, ký hiệu trục dưới và khung không in.</summary>
    Private Shared Function Align_Row_Ex_Is_Content(item As cSTR_DrawingObject) As Boolean
        If TypeOf item Is cSTR_DrawingDIM Then Return False
        Select Case item.layer
            Case ENUM_DrawingObjectLayer.AXIS_CIRCLE, ENUM_DrawingObjectLayer.AXIS_LABEL, ENUM_DrawingObjectLayer.TEXT_TMCS, ENUM_DrawingObjectLayer.TEXT_TCK, ENUM_DrawingObjectLayer.KHONG_IN
                Return False
        End Select
        Return True
    End Function

    ''' <summary>Kiểm tra ghi chú với hình, DIM, trục và tên sau bố trí; cho phép đường dẫn giao nét nhưng không xuyên glyph cố định.</summary>
    Public Shared Function Validate_Drawing(drawing As KCS_DrawingObjectData, msg_error As List(Of String)) As Boolean
        Return Validate_Drawing_Ex_With_Dimensions(drawing, msg_error, Nothing)
    End Function

    ''' <summary>Giữ đầy đủ phép kiểm tra cuối, chỉ dùng lại primitive DIM đã dựng trong cùng lần căn hàng và không đổi kể từ khi đặt tên.</summary>
    Private Shared Function Validate_Drawing_Ex_With_Dimensions(drawing As KCS_DrawingObjectData, msg_error As List(Of String), dimensionPreviews As Dictionary(Of cSTR_DrawingObject, KCS_DrawingObjectData)) As Boolean
        Dim strokeCache As New Dictionary(Of Object, PathGeometry)()
        msg_error.Clear()
        Dim notes As New KCS_DrawingObjectData()
        Dim fixedObjects As New KCS_DrawingObjectData()
        For Each item In drawing
            If item.indentify_data IsNot Nothing AndAlso item.indentify_data.order_id >= 1001 AndAlso item.indentify_data.order_id <= 1015 Then
                notes.Add(item)
            Else
                If item.layer <> ENUM_DrawingObjectLayer.KHONG_IN Then fixedObjects.Add(item)
            End If
        Next
        Dim fixedPreview = clsRCB_DrawingXData.Create_Preview_Drawing_Ex_With_Dimensions(fixedObjects, dimensionPreviews)
        Dim fixedGlyphs = fixedPreview.Where(Function(item) TypeOf item Is cSTR_DrawingText OrElse (TypeOf item Is cSTR_DrawingCircle AndAlso item.layer <> ENUM_DrawingObjectLayer.STEEL_SNODE)).ToList()
        Dim obstacles = fixedGlyphs.Select(Function(item) Arrange_Notes_Ex_Glyph_Geometry(item)).ToList()
        For Each item In notes
            If TypeOf item Is cSTR_DrawingCircle OrElse TypeOf item Is cSTR_DrawingText Then
                Dim glyph = Arrange_Notes_Ex_Glyph_Geometry(item)
                If obstacles.Any(Function(obstacle) Arrange_Notes_Ex_Glyphs_Intersect(glyph, obstacle)) Then
                    msg_error.Add("Không bố trí được mặt cắt: ghi chú chồng hình, kích thước, trục hoặc tên.")
                    Return False
                End If
                For Each line In fixedPreview.OfType(Of cSTR_DrawingLine)()
                    If Arrange_Notes_Ex_Line_Hits_Glyph(line.start_point, line.end_point, glyph, strokeCache) Then
                        msg_error.Add("Không bố trí được mặt cắt: nét hình hoặc kích thước xuyên ghi chú.")
                        Return False
                    End If
                Next
                For Each route In fixedPreview.OfType(Of cSTR_DrawingPolyline)()
                    For index As Integer = 1 To route.points.Count - 1
                        If Arrange_Notes_Ex_Line_Hits_Glyph(route.points(index - 1), route.points(index), glyph, strokeCache) Then
                            msg_error.Add("Không bố trí được mặt cắt: nét hình hoặc kích thước xuyên ghi chú.")
                            Return False
                        End If
                    Next
                Next
            ElseIf TypeOf item Is cSTR_DrawingPolyline Then
                Dim route = DirectCast(item, cSTR_DrawingPolyline)
                For index As Integer = 1 To route.points.Count - 1
                    For Each obstacle In obstacles
                        If Arrange_Notes_Ex_Line_Hits_Glyph(route.points(index - 1), route.points(index), obstacle, strokeCache) Then
                            msg_error.Add("Không bố trí được mặt cắt: đường dẫn xuyên chữ hoặc vòng tròn của kích thước, trục hoặc tên.")
                            Return False
                        End If
                    Next
                Next
            End If
        Next
        Return True
    End Function

    ''' <summary>Đặt tên mặt cắt/dầm dưới bounds thực của hình, ghi chú, DIM và trục; giữ nội dung, phông, chiều cao và tâm X.</summary>
    Public Shared Sub Place_Title(drawing As KCS_DrawingObjectData, h As Decimal)
        Place_Title_Ex_With_Dimensions(drawing, h, Nothing)
    End Sub

    ''' <summary>Đặt tên theo toàn bộ bounds như hàm cha; nhận cache DIM đã ổn định sau dịch hàng, không đổi dữ liệu đo hoặc kiểu DIM.</summary>
    Private Shared Sub Place_Title_Ex_With_Dimensions(drawing As KCS_DrawingObjectData, h As Decimal, dimensionPreviews As Dictionary(Of cSTR_DrawingObject, KCS_DrawingObjectData))
        Dim titles = drawing.OfType(Of cSTR_DrawingText)().Where(Function(item) item.layer = ENUM_DrawingObjectLayer.TEXT_TMCS OrElse item.layer = ENUM_DrawingObjectLayer.TEXT_TCK).ToList()
        If titles.Count = 0 Then Return
        Dim content As New KCS_DrawingObjectData()
        content.AddRange(drawing.Where(Function(item) item.layer <> ENUM_DrawingObjectLayer.KHONG_IN AndAlso Not titles.Contains(TryCast(item, cSTR_DrawingText))))
        Dim preview = clsRCB_DrawingXData.Create_Preview_Drawing_Ex_With_Dimensions(content, dimensionPreviews)
        Dim axisCircle = preview.Any(Function(item) item.layer = ENUM_DrawingObjectLayer.AXIS_CIRCLE)
        If axisCircle AndAlso titles.Any(Function(item) item.layer = ENUM_DrawingObjectLayer.TEXT_TCK) Then
            Dim scale = content.OfType(Of cSTR_DrawingDIM)().Select(Function(item) item.dim_scale).DefaultIfEmpty(25).First()
            Place_Title_Ex_Below_Axis(preview, titles, h, Math.Max(1, scale))
            Return
        End If
        Dim bounds = clsRCB_FloorRenderer.Get_Preview_Bounds(preview)
        If bounds.IsEmpty Then Return
        Dim highestOffset As Double = titles.Max(Function(item) clsRCB_TextMeasure.Get_Bounds(item).Bottom - CDbl(item.insertPoint.Y))
        Dim commonY As Double = bounds.Top - 1.2D * CDbl(h) - highestOffset
        For Each title In titles
            title.insertPoint = New cSTR_Point(title.insertPoint.X, CDec(commonY))
        Next
    End Sub

    ''' <summary>Đo nét và glyph đã đảo Y theo renderer để tên dầm cách nội dung dưới cùng, kể cả vòng trục, bốn lần chiều cao chữ nhỏ.</summary>
    Private Shared Sub Place_Title_Ex_Below_Axis(preview As KCS_DrawingObjectData, titles As List(Of cSTR_DrawingText), h As Decimal, scale As Integer)
        Dim renderer As New clsRCB_PrimitiveClip(scale)
        Dim bounds As Rect = Rect.Empty
        For Each item In preview
            bounds.Union(renderer.Capture_Footprint(item).Bounds)
        Next
        If bounds.IsEmpty Then Return
        Dim highestOffset As Double = titles.Max(Function(item) renderer.Capture_Footprint(item).Bounds.Bottom - CDbl(item.insertPoint.Y))
        Dim titleY As Decimal = CDec(bounds.Top - 4D * CDbl(h) - highestOffset)
        For Each title In titles
            title.insertPoint = New cSTR_Point(title.insertPoint.X, titleY)
        Next
    End Sub
End Class




