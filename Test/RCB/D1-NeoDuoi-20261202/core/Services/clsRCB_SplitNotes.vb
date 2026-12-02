Imports System.Windows
Imports System.Windows.Media
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Trích ghi chú thép dọc theo chân chỉ gốc và dùng chung phép kiểm trình bày khi dựng nguồn.</summary>
Friend NotInheritable Class clsRCB_SplitNotes
    ''' <summary>Nhận diện ghi chú I/M và K/K3 theo định danh nghiệp vụ đã bỏ thông tin chủ dầm.</summary>
    Friend Shared Function Is_Longitudinal_Note(item As cSTR_DrawingObject) As Boolean
        Dim identity = clsRCB_RebarNotes.Get_Note_Identity(item.xdata)
        If String.IsNullOrEmpty(identity) Then Return False
        Return identity.StartsWith("RCB_TOP_IM_NOTE_", StringComparison.Ordinal) OrElse identity.StartsWith("RCB_BOTTOM_IM_NOTE_", StringComparison.Ordinal) OrElse identity.StartsWith("RCB_TOP_KK3_NOTE_", StringComparison.Ordinal) OrElse identity.StartsWith("RCB_BOTTOM_KK3_NOTE_", StringComparison.Ordinal)
    End Function

    ''' <summary>Nhận ghi chú hàng chống phình để kiểm tra cùng ghi chú I/M/K/K3 trong mặt đứng Type3 một nhịp.</summary>
    Private Shared Function Is_Middle_Bar_Note(item As cSTR_DrawingObject) As Boolean
        Dim identity = clsRCB_RebarNotes.Get_Note_Identity(item.xdata)
        Return Not String.IsNullOrEmpty(identity) AndAlso identity.StartsWith("RCB_MIDDLE_BAR_NOTE_", StringComparison.Ordinal)
    End Function

    ''' <summary>Bố trí lại cụm ghi chú dọc hoặc chống phình còn va chạm trên mặt đứng Type3 một nhịp. Ưu tiên giữ nguyên chân chỉ.</summary>
    Friend Shared Sub Repair_Type3_Source_Notes(drawing As KCS_DrawingObjectData, rendered As cSTR_RCB_RenderResult, clip As Rect, scale As Integer, renderer As clsRCB_PrimitiveClip, Optional combineShelfOffsets As Boolean = False)
        Dim identities = drawing.Where(Function(item) Is_Longitudinal_Note(item) OrElse Is_Middle_Bar_Note(item)).
            Select(Function(item) clsRCB_RebarNotes.Get_Note_Identity(item.xdata)).Distinct(StringComparer.Ordinal).ToList()
        If identities.Count = 0 OrElse clip.IsEmpty Then Return
        Dim stepY As Decimal = Get_TextHeight(scale) / 2D
        Dim allowance As Decimal = 4D * stepY
        If combineShelfOffsets Then allowance = 48D * stepY
        clip.Inflate(CDbl(allowance), 0D)
        Dim footprints As New Dictionary(Of cSTR_DrawingObject, Geometry)()
        Dim risingStations As List(Of Decimal) = Nothing
        Dim isRising As Boolean = clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(rendered.RenderedModel, 0, risingStations)
        If combineShelfOffsets Then identities.Reverse()
        For pass As Integer = 1 To 2
            Dim changed As Boolean = False
            Dim seen As New HashSet(Of String)(StringComparer.Ordinal)
            Dim provisional As New HashSet(Of cSTR_DrawingObject)()
            If combineShelfOffsets Then
                For Each identity In identities
                    If seen.Contains(identity) Then Continue For
                    Dim group = clsRCB_RebarNotes.Try_Move_Note_Ex_Get_Group(drawing, identity)
                    seen.UnionWith(group.Select(Function(item) clsRCB_RebarNotes.Get_Note_Identity(item.xdata)))
                    Dim obstacles As New KCS_DrawingObjectData()
                    obstacles.AddRange(drawing.Where(Function(item) Not group.Contains(item)))
                    If Not Try_Extract_Ex_Fits(group, obstacles, clip, renderer, footprints, checkSteelShelf:=True) Then provisional.UnionWith(group)
                Next
                seen.Clear()
            End If
            For Each identity In identities
                If seen.Contains(identity) Then Continue For
                Dim group = clsRCB_RebarNotes.Try_Move_Note_Ex_Get_Group(drawing, identity)
                seen.UnionWith(group.Select(Function(item) clsRCB_RebarNotes.Get_Note_Identity(item.xdata)))
                Dim obstacles As New KCS_DrawingObjectData()
                If combineShelfOffsets Then
                    If Not provisional.Contains(group(0)) Then Continue For
                    obstacles.AddRange(drawing.Where(Function(item) Not provisional.Contains(item)))
                    provisional.ExceptWith(group)
                Else
                    obstacles.AddRange(drawing.Where(Function(item) Not group.Contains(item)))
                    If Try_Extract_Ex_Fits(group, obstacles, clip, renderer, footprints, checkSteelShelf:=True) Then Continue For
                End If

                Dim placed As KCS_DrawingObjectData
                If combineShelfOffsets Then
                    placed = Repair_Type3_Source_Notes_Ex_Place_Combined_Shelf(group, obstacles, clip, stepY, renderer, footprints)
                    If placed Is Nothing AndAlso Not (isRising AndAlso Repair_Type3_Source_Notes_Ex_Has_Priority_Foot(group, identity, risingStations)) Then
                        placed = Repair_Type3_Source_Notes_Ex_Place_Rows(group, rendered, obstacles, clip, scale, stepY, renderer, footprints)
                        If placed Is Nothing AndAlso Not Is_Middle_Bar_Note(group(0)) AndAlso Not identity.Contains("_HOOK_BAR_") Then
                            Dim failure As String = Nothing
                            Try_Extract_Ex_Place(group, rendered, obstacles, clip, scale, renderer, footprints, placed, failure, keepVerticalTail:=True)
                        End If
                    End If
                Else
                    placed = Repair_Type3_Source_Notes_Ex_Place_Shelf(group, obstacles, clip, stepY, renderer, footprints)
                    If placed Is Nothing Then
                        If Is_Middle_Bar_Note(group(0)) Then
                            placed = Repair_Type3_Source_Notes_Ex_Place_Middle_Bar(group, obstacles, clip, stepY, renderer, footprints)
                        ElseIf Not identity.Contains("_HOOK_BAR_") AndAlso Not (isRising AndAlso Repair_Type3_Source_Notes_Ex_Has_Priority_Foot(group, identity, risingStations)) Then
                            Dim failure As String = Nothing
                            Try_Extract_Ex_Place(group, rendered, obstacles, clip, scale, renderer, footprints, placed, failure, keepVerticalTail:=True)
                        End If
                    End If
                End If
                If placed Is Nothing Then Continue For
                For index As Integer = 0 To group.Count - 1
                    drawing(drawing.IndexOf(group(index))) = placed(index)
                    footprints.Remove(group(index))
                Next
                changed = True
            Next
            If Not changed Then Exit For
        Next
    End Sub

    ''' <summary>Thử đồng thời hai hướng dịch kệ trên lưới hiện có khi các lượt thử riêng đã hết chỗ. Giữ chân trên mảnh thép và kiểm tra lại từng nét.</summary>
    Private Shared Function Repair_Type3_Source_Notes_Ex_Place_Combined_Shelf(group As KCS_DrawingObjectData, obstacles As KCS_DrawingObjectData, clip As Rect, stepY As Decimal, renderer As clsRCB_PrimitiveClip, footprints As Dictionary(Of cSTR_DrawingObject, Geometry)) As KCS_DrawingObjectData
        Dim placed = Repair_Type3_Source_Notes_Ex_Place_Combined_Shelf_Ex_Search(group, obstacles, clip, stepY, renderer, footprints)
        If placed IsNot Nothing OrElse Is_Middle_Bar_Note(group(0)) Then Return placed
        Dim leader = group.OfType(Of cSTR_DrawingPolyline)().First()
        Dim identity = clsRCB_RebarNotes.Get_Note_Identity(leader.xdata)
        Dim flipped As KCS_DrawingObjectData = Nothing
        Dim errors As New List(Of String)()
        If Not clsRCB_RebarNotes.Try_Place_Split_Note(group, identity, leader.points(1).X, Not clsRCB_RebarNotes.Is_Note_Left_Side(group), flipped, errors) Then Return Nothing
        Dim originalFeet = group.OfType(Of cSTR_DrawingPolyline)().Select(Function(item) Tuple.Create(item.points.Last().X, item.points.Last().Y))
        Dim flippedFeet = flipped.OfType(Of cSTR_DrawingPolyline)().Select(Function(item) Tuple.Create(item.points.Last().X, item.points.Last().Y))
        If Not originalFeet.SequenceEqual(flippedFeet) Then Return Nothing
        Return Repair_Type3_Source_Notes_Ex_Place_Combined_Shelf_Ex_Search(flipped, obstacles, clip, stepY, renderer, footprints)
    End Function

    ''' <summary>Thử dịch kệ X/Y theo hướng hiện tại trong phạm vi dành cho cụm còn va chạm.</summary>
    Private Shared Function Repair_Type3_Source_Notes_Ex_Place_Combined_Shelf_Ex_Search(group As KCS_DrawingObjectData, obstacles As KCS_DrawingObjectData, clip As Rect, stepY As Decimal, renderer As clsRCB_PrimitiveClip, footprints As Dictionary(Of cSTR_DrawingObject, Geometry)) As KCS_DrawingObjectData
        Dim direction As Integer = 1
        Dim identity = clsRCB_RebarNotes.Get_Note_Identity(group(0).xdata)
        If identity.StartsWith("RCB_BOTTOM_", StringComparison.Ordinal) Then direction = -1
        Dim isMiddleBar As Boolean = Is_Middle_Bar_Note(group(0))
        Dim directions As Integer() = {direction}
        If isMiddleBar Then directions = {1, -1}
        For stepIndex As Integer = 1 To 24
            For Each horizontalDirection As Integer In New Integer() {-1, 1}
                Dim offsetX As Decimal = horizontalDirection * stepIndex * 2D * stepY
                Dim shifted = Offset_Note_Shelf(group, New cSTR_Point(offsetX, 0D), keepVerticalTail:=True)
                If shifted Is Nothing Then Continue For
                If Not isMiddleBar Then shifted = clsRCB_RebarNotes.Try_Place_Split_Note_Ex_Keep_Clearance(group, shifted)
                For tier As Integer = 1 To 24
                    For Each verticalDirection In directions
                        If tier = 2 AndAlso verticalDirection = direction Then Continue For
                        Dim candidate = Offset_Note_Shelf(shifted, New cSTR_Point(0D, verticalDirection * tier * stepY))
                        If Try_Extract_Ex_Fits(candidate, obstacles, clip, renderer, footprints, checkSteelShelf:=True) Then Return candidate
                        For Each item In candidate
                            footprints.Remove(item)
                        Next
                    Next
                Next
            Next
        Next
        Return Nothing
    End Function

    ''' <summary>Khi cụm gộp không còn chỗ, thử từng hàng với các hàng đã nhận làm vật cản. Giữ chân, số hiệu và thứ tự primitive của mỗi hàng.</summary>
    Private Shared Function Repair_Type3_Source_Notes_Ex_Place_Rows(group As KCS_DrawingObjectData, rendered As cSTR_RCB_RenderResult, obstacles As KCS_DrawingObjectData, clip As Rect, scale As Integer, stepY As Decimal, renderer As clsRCB_PrimitiveClip, footprints As Dictionary(Of cSTR_DrawingObject, Geometry)) As KCS_DrawingObjectData
        Dim rows = group.GroupBy(Function(item) clsRCB_RebarNotes.Get_Note_Identity(item.xdata), StringComparer.Ordinal).ToList()
        If rows.Count < 2 Then Return Nothing
        Dim fixedObstacles As New KCS_DrawingObjectData()
        fixedObstacles.AddRange(obstacles)
        Dim replacements As New Dictionary(Of cSTR_DrawingObject, cSTR_DrawingObject)()
        For Each items In rows
            Dim row As New KCS_DrawingObjectData()
            row.AddRange(items)
            Dim placed = row
            If Not Try_Extract_Ex_Fits(row, fixedObstacles, clip, renderer, footprints, checkSteelShelf:=True) Then
                placed = Repair_Type3_Source_Notes_Ex_Place_Shelf(row, fixedObstacles, clip, stepY, renderer, footprints)
                If placed Is Nothing Then placed = Repair_Type3_Source_Notes_Ex_Place_Combined_Shelf(row, fixedObstacles, clip, stepY, renderer, footprints)
                If placed Is Nothing AndAlso Not items.Key.Contains("_HOOK_BAR_") Then
                    Dim failure As String = Nothing
                    Try_Extract_Ex_Place(row, rendered, fixedObstacles, clip, scale, renderer, footprints, placed, failure, keepVerticalTail:=True)
                End If
                If placed Is Nothing Then Return Nothing
            End If
            For index As Integer = 0 To row.Count - 1
                replacements.Add(row(index), placed(index))
            Next
            fixedObstacles.AddRange(placed)
        Next
        Dim result As New KCS_DrawingObjectData()
        result.AddRange(group.Select(Function(item) replacements(item)))
        Return result
    End Function

    ''' <summary>Giữ chân chỉ I/K trên dốc và chân của cặp K/K3 dưới đã gộp ở thân cao trong mẫu Type3 như D2.</summary>
    Private Shared Function Repair_Type3_Source_Notes_Ex_Has_Priority_Foot(group As KCS_DrawingObjectData, identity As String, stations As List(Of Decimal)) As Boolean
        If Not identity.StartsWith("RCB_BOTTOM_", StringComparison.Ordinal) Then Return False
        If identity.Contains("_RISING_SLOPE_") Then Return True
        If Not identity.StartsWith("RCB_BOTTOM_KK3_NOTE_", StringComparison.Ordinal) Then Return False
        If group.OfType(Of cSTR_DrawingCircle)().Count() > 1 Then Return True
        If Not identity.EndsWith("_K", StringComparison.Ordinal) Then Return False
        Dim foot = group.OfType(Of cSTR_DrawingPolyline)().First().points.Last()
        Return foot.X > stations(2) AndAlso foot.X < stations(3)
    End Function

    ''' <summary>Thử nâng/hạ hoặc kéo ngang kệ chữ, giữ cả cụm và chân chỉ. Chỉ nhận ứng viên qua phép giao nét của renderer chung.</summary>
    Private Shared Function Repair_Type3_Source_Notes_Ex_Place_Shelf(group As KCS_DrawingObjectData, obstacles As KCS_DrawingObjectData, clip As Rect, stepY As Decimal, renderer As clsRCB_PrimitiveClip, footprints As Dictionary(Of cSTR_DrawingObject, Geometry)) As KCS_DrawingObjectData
        Dim direction As Integer = 1
        Dim identity = clsRCB_RebarNotes.Get_Note_Identity(group(0).xdata)
        If identity.StartsWith("RCB_BOTTOM_", StringComparison.Ordinal) Then direction = -1
        Dim isMiddleBar As Boolean = Is_Middle_Bar_Note(group(0))
        Dim directions As Integer() = {direction}
        If isMiddleBar Then directions = {1, -1}
        For Each verticalDirection In directions
            For tier As Integer = 1 To 12
                Dim candidate = Offset_Note_Shelf(group, New cSTR_Point(0D, verticalDirection * tier * stepY))
                If Try_Extract_Ex_Fits(candidate, obstacles, clip, renderer, footprints, checkSteelShelf:=True) Then Return candidate
                For Each item In candidate
                    footprints.Remove(item)
                Next
            Next
        Next
        For stepIndex As Integer = 1 To 16
            For Each horizontalDirection As Integer In New Integer() {-1, 1}
                Dim offsetX As Decimal = horizontalDirection * stepIndex * 2D * stepY
                Dim candidate = Offset_Note_Shelf(group, New cSTR_Point(offsetX, 0D), keepVerticalTail:=True)
                If candidate Is Nothing Then Continue For
                If Not isMiddleBar Then candidate = clsRCB_RebarNotes.Try_Place_Split_Note_Ex_Keep_Clearance(group, candidate)
                If Try_Extract_Ex_Fits(candidate, obstacles, clip, renderer, footprints, checkSteelShelf:=True) Then Return candidate
                Dim lifted = Offset_Note_Shelf(candidate, New cSTR_Point(0D, direction * 2D * stepY))
                If Try_Extract_Ex_Fits(lifted, obstacles, clip, renderer, footprints, checkSteelShelf:=True) Then Return lifted
                For Each item In lifted
                    footprints.Remove(item)
                Next
                For Each item In candidate
                    footprints.Remove(item)
                Next
            Next
        Next
        Return Nothing
    End Function

    ''' <summary>Thử cột chân khác trên đúng hàng chống phình đã dựng khi kệ quanh chân cũ hết chỗ.</summary>
    Private Shared Function Repair_Type3_Source_Notes_Ex_Place_Middle_Bar(group As KCS_DrawingObjectData, obstacles As KCS_DrawingObjectData, clip As Rect, stepY As Decimal, renderer As clsRCB_PrimitiveClip, footprints As Dictionary(Of cSTR_DrawingObject, Geometry)) As KCS_DrawingObjectData
        Dim leader = group.OfType(Of cSTR_DrawingPolyline)().FirstOrDefault()
        If leader Is Nothing Then Return Nothing
        Dim foot = leader.points.Last()
        Dim steelIdentity = clsRCB_RebarNotes.Get_Note_Identity(leader.xdata).Replace("RCB_MIDDLE_BAR_NOTE_", "RCB_MIDDLE_BAR_")
        Dim steel = obstacles.OfType(Of cSTR_DrawingLine)().FirstOrDefault(
            Function(line) clsRCB_RebarNotes.Get_Note_Identity(line.xdata) = steelIdentity AndAlso line.start_point.Y = foot.Y AndAlso line.end_point.Y = foot.Y)
        If steel Is Nothing Then Return Nothing
        Dim left As Decimal = Math.Min(steel.start_point.X, steel.end_point.X)
        Dim right As Decimal = Math.Max(steel.start_point.X, steel.end_point.X)
        Dim width As Decimal = right - left
        Dim stations = Enumerable.Range(1, 7).Select(Function(index) left + index * width / 8D).
            OrderBy(Function(x) Math.Abs(x - foot.X))
        For Each x In stations
            Dim candidate = clsRCB_DrawingXData.Copy_Drawing(group, New cSTR_Point(x - foot.X, 0D))
            If Try_Extract_Ex_Fits(candidate, obstacles, clip, renderer, footprints, checkSteelShelf:=True) Then Return candidate
            Dim placed = Repair_Type3_Source_Notes_Ex_Place_Shelf(candidate, obstacles, clip, stepY, renderer, footprints)
            If placed IsNot Nothing Then Return placed
            For Each item In candidate
                footprints.Remove(item)
            Next
        Next
        Dim caption = group.OfType(Of cSTR_DrawingText)().FirstOrDefault(Function(item) item.layer = ENUM_DrawingObjectLayer.TEXT)
        Dim mark = group.OfType(Of cSTR_DrawingText)().FirstOrDefault(Function(item) item.layer = ENUM_DrawingObjectLayer.SOTHEP_TEXT)
        If caption Is Nothing OrElse mark Is Nothing Then Return Nothing
        Dim flippedLeft As Boolean = Not clsRCB_RebarNotes.Is_Note_Left_Side(group)
        Dim isAbove As Boolean = leader.points(1).Y >= foot.Y
        For Each x In {foot.X}.Concat(stations).Distinct()
            Dim target As New cSTR_Point(x, foot.Y)
            Dim notePoint As New cSTR_Point(x, leader.points(1).Y)
            Dim flipped = Repair_Type3_Source_Notes_Ex_Create_Middle_Note(group, mark.text_string, caption.text_string, target, notePoint, flippedLeft, isAbove)
            If Try_Extract_Ex_Fits(flipped, obstacles, clip, renderer, footprints, checkSteelShelf:=True) Then Return flipped
            Dim placed = Repair_Type3_Source_Notes_Ex_Place_Shelf(flipped, obstacles, clip, stepY, renderer, footprints)
            If placed IsNot Nothing Then Return placed
            For Each item In flipped
                footprints.Remove(item)
            Next
        Next
        'Ở tỷ lệ lớn, hai đầu khoảng trống giữa các chữ DIM có thể nằm giữa các trạm chia tám.
        Dim stepX As Decimal = Math.Max(5D, stepY / 2D)
        Dim fineCount As Integer = Math.Max(0, CInt(Math.Floor(width / stepX)) - 1)
        Dim fineStations = Enumerable.Range(1, fineCount).Select(Function(index) left + index * stepX).
            OrderBy(Function(x) Math.Abs(x - foot.X))
        Dim originalShelfY As Decimal = leader.points(1).Y
        For Each x In fineStations
            Dim target As New cSTR_Point(x, foot.Y)
            For tier As Integer = 0 To 12
                For Each direction As Integer In New Integer() {1, -1}
                    If tier = 0 AndAlso direction < 0 Then Continue For
                    Dim shelfY As Decimal = originalShelfY + direction * tier * stepY
                    Dim notePoint As New cSTR_Point(x, shelfY)
                    For Each isLeft As Boolean In New Boolean() {flippedLeft, Not flippedLeft}
                        Dim candidate = Repair_Type3_Source_Notes_Ex_Create_Middle_Note(group, mark.text_string, caption.text_string, target, notePoint, isLeft, shelfY >= foot.Y, alignCaption:=False)
                        If Try_Extract_Ex_Fits(candidate, obstacles, clip, renderer, footprints, checkSteelShelf:=True, middleCaptionShelfY:=shelfY) Then Return candidate
                        For Each item In candidate
                            footprints.Remove(item)
                        Next
                    Next
                Next
            Next
        Next
        Return Nothing
    End Function

    ''' <summary>Dựng ứng viên chống phình bằng renderer ghi chú hiện có và giữ định danh của các primitive nguồn.</summary>
    Private Shared Function Repair_Type3_Source_Notes_Ex_Create_Middle_Note(group As KCS_DrawingObjectData, mark As String, caption As String, target As cSTR_Point, notePoint As cSTR_Point, isLeft As Boolean, isAbove As Boolean, Optional alignCaption As Boolean = True) As KCS_DrawingObjectData
        Dim candidate = molRender.Draw_Rebar_Note_Ex_Create(mark, caption, target, notePoint, isLeft, isAbove, group(0).xdata, alignCaption)
        For index As Integer = 0 To group.Count - 1
            candidate(index).id = group(index).id
            candidate(index).order_id = group(index).order_id
            candidate(index).indentify_data = group(index).indentify_data
        Next
        Return candidate
    End Function

    ''' <summary>Giữ vị trí mẫu khi hợp lệ. Nếu va chạm, dịch chữ, vòng và đầu đường dẫn của ghi chú thép; giữ chân chỉ và stick trên thanh.</summary>
    Friend Shared Function Try_Layout_Simple_Notes(drawing As KCS_DrawingObjectData, renderer As clsRCB_PrimitiveClip, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        Dim footprints As New Dictionary(Of cSTR_DrawingObject, Geometry)()
        Dim groups = drawing.Where(Function(item) Is_Longitudinal_Note(item) OrElse
                                       If(item.xdata, String.Empty).StartsWith("RCB_SIMPLE_STIRRUP_NOTE_", StringComparison.Ordinal)).
            GroupBy(Function(item) clsRCB_RebarNotes.Get_Note_Identity(item.xdata)).ToList()
        Dim clip As New Rect(-1000000000000D, -1000000000000D, 2000000000000D, 2000000000000D)
        For Each group In groups
            Dim source As New KCS_DrawingObjectData()
            source.AddRange(group)
            Dim obstacles As New KCS_DrawingObjectData()
            obstacles.AddRange(drawing.Where(Function(item) Not source.Contains(item)))
            Dim failure As String = Nothing
            If Try_Extract_Ex_Fits(source, obstacles, clip, renderer, footprints, failure) Then Continue For

            Dim placed = Try_Layout_Simple_Notes_Ex_Find_Position(source, obstacles, clip, renderer, footprints)
            If placed Is Nothing Then Continue For
            For index As Integer = 0 To source.Count - 1
                drawing(drawing.IndexOf(source(index))) = placed(index)
                footprints.Remove(source(index))
            Next
        Next
        Return True
    End Function

    ''' <summary>Thử các vị trí lân cận theo kích thước thực của vòng; ưu tiên độ dịch nhỏ và giữ cụm về cùng phía chân chỉ.</summary>
    Private Shared Function Try_Layout_Simple_Notes_Ex_Find_Position(source As KCS_DrawingObjectData, obstacles As KCS_DrawingObjectData, clip As Rect, renderer As clsRCB_PrimitiveClip, footprints As Dictionary(Of cSTR_DrawingObject, Geometry)) As KCS_DrawingObjectData
        Dim leader = source.OfType(Of cSTR_DrawingPolyline)().SingleOrDefault()
        Dim circle = source.OfType(Of cSTR_DrawingCircle)().Single()
        Dim stepSize = circle.radius / 2D
        Dim direction As Integer = 0
        If leader IsNot Nothing Then direction = Math.Sign(leader.points(0).Y - leader.points.Last().Y)
        Dim verticalDirections As Integer() = {direction}
        If direction = 0 Then verticalDirections = New Integer() {-1, 1}
        For distance As Integer = 1 To 16
            For verticalSteps As Integer = 0 To distance
                Dim horizontalSteps = distance - verticalSteps
                For Each horizontalDirection As Integer In New Integer() {-1, 1}
                    If horizontalSteps = 0 AndAlso horizontalDirection = 1 Then Continue For
                    For Each verticalDirection In verticalDirections
                        If verticalSteps = 0 AndAlso verticalDirection = 1 AndAlso direction = 0 Then Continue For
                        Dim offset As New cSTR_Point(horizontalSteps * horizontalDirection * stepSize, verticalSteps * verticalDirection * stepSize)
                        Dim candidate = Offset_Note_Shelf(source, offset)
                        If Try_Extract_Ex_Fits(candidate, obstacles, clip, renderer, footprints) Then Return candidate
                        For Each item In candidate
                            footprints.Remove(item)
                        Next
                    Next
                Next
            Next
        Next
        Return Nothing
    End Function

    ''' <summary>Lấy phần hình theo biên vật lý và sao chép nguyên hàng ghi chú của chân chỉ thuộc biên logic.</summary>
    Friend Shared Function Try_Extract(source As KCS_DrawingObjectData, rendered As cSTR_RCB_RenderResult, clip As Rect, scale As Integer, ByRef result As KCS_DrawingObjectData, msg_error As List(Of String), Optional axisDrawingClip As Rect? = Nothing) As Boolean
        msg_error.Clear()
        result = Nothing
        Try
            Dim drawingClip = axisDrawingClip.GetValueOrDefault(clip)
            Dim ordinary As New KCS_DrawingObjectData()
            Dim sourceNotes As New KCS_DrawingObjectData()
            For Each item In source
                If Is_Longitudinal_Note(item) Then
                    sourceNotes.Add(item)
                Else
                    ordinary.Add(item)
                End If
            Next

            Dim candidate As KCS_DrawingObjectData = Nothing
            If Not clsRCB_SplitPresentation.Try_Extract(ordinary, clip, scale, candidate, msg_error, drawingClip) Then Return False
            Dim ownedNotes As New KCS_DrawingObjectData()
            For Each row In sourceNotes.GroupBy(Function(item) clsRCB_RebarNotes.Get_Note_Identity(item.xdata))
                Dim leader = row.OfType(Of cSTR_DrawingPolyline)().First()
                Dim targetX = CDbl(leader.points.Last().X)
                'Biên phải thuộc đoạn sau, kể cả khi phần gối có mặt trên cả hai đoạn.
                If targetX < clip.Left - 0.000001D OrElse targetX >= clip.Right - 0.000001D Then Continue For
                If Not axisDrawingClip.HasValue AndAlso Try_Extract_Ex_Get_Interval(row, rendered, drawingClip) Is Nothing Then Continue For
                ownedNotes.AddRange(row)
            Next
            candidate.AddRange(clsRCB_DrawingXData.Copy_Drawing(ownedNotes))
            result = candidate
            Return True
        Catch ex As Exception
            msg_error.Add(ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Lấy phạm vi thân mảnh thật giao với đoạn, bỏ các mũi M chỉ dùng thể hiện; đầu mảnh chạm biên mà không còn chiều dài không tạo ghi chú.</summary>
    Private Shared Function Try_Extract_Ex_Get_Interval(row As IEnumerable(Of cSTR_DrawingObject), rendered As cSTR_RCB_RenderResult, clip As Rect) As cSTR_Line
        Dim glyph = row.FirstOrDefault(Function(item) TypeOf item Is cSTR_DrawingCircle)
        If glyph Is Nothing OrElse glyph.indentify_data Is Nothing Then Throw New InvalidOperationException("Ghi chú thép thiếu định danh thanh/mảnh.")
        Dim identity = glyph.indentify_data
        Dim bar = rendered.RenderedBars.FirstOrDefault(Function(item) item.bar_id = identity.object_id)
        Dim index As Integer = CInt(identity.object_part_id) - 1
        If bar Is Nothing OrElse index < 0 OrElse index >= bar.Segment_List.Count Then Throw New InvalidOperationException("Ghi chú không liên kết được tới mảnh thép nguồn.")
        Dim piece = bar.Segment_List(index)
        Dim points = piece.RenderPoints.ToList()
        If piece.HasDisplayStartHook AndAlso points.Count > 0 Then points.RemoveAt(0)
        If piece.HasDisplayEndHook AndAlso points.Count > 0 Then points.RemoveAt(points.Count - 1)
        If points.Count < 2 Then Return Nothing
        Dim left = Math.Max(CDec(clip.Left), points.Min(Function(point) point.X))
        Dim right = Math.Min(CDec(clip.Right), points.Max(Function(point) point.X))
        If right <= left + 0.001D Then Return Nothing
        Return New cSTR_Line(left, 0D, right, 0D)
    End Function

    ''' <summary>Thử hai chiều trên khoảng chung của mảnh; với dầm có nhịp Type 3, có thể dời hàng chữ ra xa bê tông và giữ chân chỉ.</summary>
    Private Shared Function Try_Extract_Ex_Place(group As KCS_DrawingObjectData, rendered As cSTR_RCB_RenderResult, obstacles As KCS_DrawingObjectData, clip As Rect, scale As Integer, renderer As clsRCB_PrimitiveClip, footprints As Dictionary(Of cSTR_DrawingObject, Geometry), ByRef placed As KCS_DrawingObjectData, ByRef failure As String, Optional keepVerticalTail As Boolean = False) As Boolean
        placed = Nothing
        Dim leader = group.OfType(Of cSTR_DrawingPolyline)().First()
        Dim left = CDec(clip.Left) + 0.1D
        Dim right = CDec(clip.Right) - 0.1D
        For Each row In group.GroupBy(Function(value) clsRCB_RebarNotes.Get_Note_Identity(value.xdata))
            Dim interval = Try_Extract_Ex_Get_Interval(row, rendered, clip)
            If interval Is Nothing Then Return False
            Dim rowLeader = row.OfType(Of cSTR_DrawingPolyline)().First()
            Dim targetOffset = rowLeader.points.Last().X - leader.points(1).X
            left = Math.Max(left, interval.X1 - targetOffset + 0.1D)
            right = Math.Min(right, interval.X2 - targetOffset - 0.1D)
        Next
        If right <= left Then Return False
        Dim preferred = Math.Max(left, Math.Min(right, leader.points(1).X))
        Dim anchors As New List(Of Decimal) From {preferred, (left + right) / 2D}
        Dim stepX = Math.Max(10D, Get_TextHeight(scale) / 2D)
        Dim steps = CInt(Math.Ceiling((right - left) / stepX))
        For index = 0 To steps
            anchors.Add(Math.Min(right, left + index * stepX))
        Next
        Dim ordered = anchors.Distinct().OrderBy(Function(value) Math.Abs(value - preferred)).ToList()
        Dim originalSide = clsRCB_RebarNotes.Is_Note_Left_Side(group)
        Dim identity = clsRCB_RebarNotes.Get_Note_Identity(leader.xdata)
        Dim errors As New List(Of String)()
        For Each anchor In ordered
            For Each side In New Boolean() {originalSide, Not originalSide}
                Dim candidate As KCS_DrawingObjectData = Nothing
                If Not clsRCB_RebarNotes.Try_Place_Split_Note(group, identity, anchor, side, candidate, errors) Then
                    failure = String.Join("; ", errors)
                    Continue For
                End If
                If Not Try_Extract_Ex_Fits(candidate, obstacles, clip, renderer, footprints, failure, checkSteelShelf:=keepVerticalTail) Then
                    For Each item In candidate
                        footprints.Remove(item)
                    Next
                    Continue For
                End If
                placed = candidate
                Return True
            Next
        Next
        'Đuôi thanh ngắn có thể không đủ chỗ cho vòng/chữ ngay trên cột chân chỉ.
        'Dịch riêng phần chú thích, giữ nguyên điểm cuối và stick trên đúng thân mảnh.
        Dim targetAnchors As New List(Of Decimal) From {preferred, (left + right) / 2D, left, right}
        Dim noteAnchors As New List(Of Decimal)()
        Dim noteSteps = CInt(Math.Ceiling(clip.Width / stepX))
        For index = 0 To noteSteps
            noteAnchors.Add(Math.Min(CDec(clip.Right), CDec(clip.Left) + index * stepX))
        Next
        Dim orderedNotes = noteAnchors.OrderBy(Function(value) Math.Abs(value - preferred)).ToList()
        Dim canShiftShelf = rendered.RenderedModel IsNot Nothing AndAlso rendered.RenderedModel.List_Beam.Any(Function(span) span.Type_Beam = ENUM_TYPE_NHANTHEP.Type3)
        Dim blockedShelves As New List(Of KCS_DrawingObjectData)()
        For Each anchor In targetAnchors.Distinct()
            For Each side In New Boolean() {originalSide, Not originalSide}
                Dim template As KCS_DrawingObjectData = Nothing
                If Not clsRCB_RebarNotes.Try_Place_Split_Note(group, identity, anchor, side, template, errors) Then Continue For
                Dim glyphBounds = Rect.Empty
                If canShiftShelf Then
                    For Each item In template
                        If TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle Then
                            glyphBounds.Union(Try_Extract_Ex_Footprint(item, renderer, footprints).Bounds)
                            footprints.Remove(item)
                        End If
                    Next
                End If
                For Each noteAnchor In orderedNotes
                    Dim offsetX = noteAnchor - anchor
                    If Not glyphBounds.IsEmpty AndAlso (glyphBounds.Left + offsetX < clip.Left - 0.01D OrElse glyphBounds.Right + offsetX > clip.Right + 0.01D) Then Continue For
                    Dim candidate = Offset_Note_Shelf(template, New cSTR_Point(offsetX, 0D), keepVerticalTail)
                    If candidate Is Nothing Then Continue For
                    candidate = clsRCB_RebarNotes.Try_Place_Split_Note_Ex_Keep_Clearance(template, candidate)
                    If Try_Extract_Ex_Fits(candidate, obstacles, clip, renderer, footprints, failure, checkSteelShelf:=keepVerticalTail) Then
                        placed = candidate
                        Return True
                    End If
                    For Each item In candidate
                        footprints.Remove(item)
                    Next
                    If canShiftShelf Then blockedShelves.Add(candidate)
                Next
            Next
        Next
        If blockedShelves.Count = 0 Then Return False

        'Giữ khoảng hở đã tính tại X mới, chỉ dời hàng chữ ra xa bê tông khi hàng cũ không dùng được.
        Dim shelfDirection As Decimal = 1D
        If identity.StartsWith("RCB_BOTTOM_", StringComparison.Ordinal) Then shelfDirection = -1D
        Dim shelfStep = Get_TextHeight(scale)
        For shelfLevel As Integer = 1 To 4
            Dim offset As New cSTR_Point(0D, shelfLevel * shelfStep * shelfDirection)
            For Each shelf In blockedShelves
                Dim candidate = Offset_Note_Shelf(shelf, offset)
                If Try_Extract_Ex_Fits(candidate, obstacles, clip, renderer, footprints, failure, checkSteelShelf:=keepVerticalTail) Then
                    placed = candidate
                    Return True
                End If
                For Each item In candidate
                    footprints.Remove(item)
                Next
            Next
        Next
        Return False
    End Function

    ''' <summary>Dịch kệ chữ/vòng, giữ điểm cuối và stick trên thanh. Nếu dịch ngang ở mặt đứng Type3, đưa đoạn nghiêng ra ngoài vùng thép trước đoạn đứng xuống chân chỉ.</summary>
    Private Shared Function Offset_Note_Shelf(template As KCS_DrawingObjectData, offset As cSTR_Point, Optional keepVerticalTail As Boolean = False) As KCS_DrawingObjectData
        Dim result = clsRCB_DrawingXData.Copy_Primitives(template)
        For Each item In result
            If TypeOf item Is cSTR_DrawingText Then
                Dim point = DirectCast(item, cSTR_DrawingText).insertPoint
                point.X += offset.X
                point.Y += offset.Y
            ElseIf TypeOf item Is cSTR_DrawingCircle Then
                Dim point = DirectCast(item, cSTR_DrawingCircle).center_point
                point.X += offset.X
                point.Y += offset.Y
            ElseIf TypeOf item Is cSTR_DrawingPolyline Then
                Dim points = DirectCast(item, cSTR_DrawingPolyline).points
                Dim shelfSide As Integer = 0
                If keepVerticalTail Then
                    If points.Count < 3 Then Return Nothing
                    shelfSide = Math.Sign(points(0).X - points.Last().X)
                End If
                For index = 0 To points.Count - 2
                    points(index).X += offset.X
                    points(index).Y += offset.Y
                Next
                If keepVerticalTail Then
                    Dim corner = points(1)
                    Dim foot = points.Last()
                    If Is_Middle_Bar_Note(item) Then
                        If Math.Sign(points(0).X - foot.X) <> shelfSide Then Return Nothing
                        corner.X = foot.X
                    Else
                        Dim layer As ENUM_Beam_Bar_Layer = ENUM_Beam_Bar_Layer.TOP
                        If clsRCB_RebarNotes.Get_Note_Identity(item.xdata).StartsWith("RCB_BOTTOM_", StringComparison.Ordinal) Then layer = ENUM_Beam_Bar_Layer.BOTTOM
                        Dim face = clsRCB_RebarNotes.Get_Local_Beam_Face(foot.X, layer, 0)
                        Dim gap = Get_TextSpace(Math.Max(1, SYS_Config_Settings.DrawScale))
                        Dim approachY As Decimal = Math.Min(corner.Y, Math.Max(foot.Y, face) + gap)
                        If layer = ENUM_Beam_Bar_Layer.BOTTOM Then approachY = Math.Max(corner.Y, Math.Min(foot.Y, face) - gap)
                        If points.Count > 3 Then points.RemoveRange(2, points.Count - 3)
                        If corner.X <> foot.X Then points.Insert(2, New cSTR_Point(foot.X, approachY))
                    End If
                End If
            End If
        Next
        Return result
    End Function

    ''' <summary>Đo primitive bằng renderer hiện hành; dùng lại footprint bất biến của cache bố cục khi có, giữ bản tra theo tham chiếu trong lượt kiểm tra.</summary>
    Private Shared Function Try_Extract_Ex_Footprint(item As cSTR_DrawingObject, renderer As clsRCB_PrimitiveClip, cache As Dictionary(Of cSTR_DrawingObject, Geometry)) As Geometry
        Dim result As Geometry = Nothing
        If Not cache.TryGetValue(item, result) Then
            Dim dimension = TryCast(item, cSTR_DrawingDIM)
            If dimension Is Nothing Then
                result = renderer.Capture_Layout_Footprint(item)
            Else
                Dim children As New GeometryGroup With {.FillRule = FillRule.Nonzero}
                For Each child In clsRCB_DimensionLayout.Create_Preview(dimension)
                    children.Children.Add(renderer.Capture_Layout_Footprint(child))
                Next
                children.Freeze()
                result = children
            End If
            cache.Add(item, result)
        End If
        Return result
    End Function

    ''' <summary>Kiểm tra toàn cụm trong đoạn; trả riêng loại lỗi giao nét để phân biệt với vượt biên khi nhận bản vẽ.</summary>
    Friend Shared Function Try_Extract_Ex_Fits(group As KCS_DrawingObjectData, obstacles As KCS_DrawingObjectData, clip As Rect, renderer As clsRCB_PrimitiveClip, cache As Dictionary(Of cSTR_DrawingObject, Geometry), Optional ByRef failure As String = Nothing, Optional ByRef collisionBounds As Nullable(Of Rect) = Nothing, Optional checkSteelShelf As Boolean = False, Optional middleCaptionShelfY As Decimal? = Nothing, Optional ByRef obstacleIdentity As String = Nothing) As Boolean
        collisionBounds = Nothing
        obstacleIdentity = Nothing
        For Each item In group
            'Ứng viên chống phình trong lượt dò dày có chung XData; chữ cuối chỉ cần đo khi các nét đứng trước đã đạt.
            If middleCaptionShelfY.HasValue AndAlso item.layer = ENUM_DrawingObjectLayer.TEXT AndAlso TypeOf item Is cSTR_DrawingText Then
                clsRCB_RebarNotes.Set_Text_Gap(DirectCast(item, cSTR_DrawingText), middleCaptionShelfY.Value, SYS_Config_Settings.DrawScale)
            End If
            Dim footprint = Try_Extract_Ex_Footprint(item, renderer, cache)
            Dim bounds = renderer.Capture_Layout_Bounds(footprint)
            If Not bounds.IsEmpty AndAlso (bounds.Left < clip.Left - 0.01D OrElse bounds.Right > clip.Right + 0.01D) Then
                failure = "Cụm vượt biên X: " & bounds.Left.ToString("0.##") & "–" & bounds.Right.ToString("0.##") & "."
                Return False
            End If
            Dim glyph = TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle
            Dim stick As Boolean = checkSteelShelf AndAlso TypeOf item Is cSTR_DrawingLine AndAlso Is_Longitudinal_Note(item)
            Dim shelf As Geometry = Nothing
            Dim leader = TryCast(item, cSTR_DrawingPolyline)
            If checkSteelShelf AndAlso leader IsNot Nothing AndAlso leader.points.Count >= 3 Then
                shelf = footprint
                If Math.Abs(leader.points(leader.points.Count - 2).X - leader.points.Last().X) < 0.001D Then
                    Dim route = DirectCast(clsRCB_DrawingXData.Copy_Primitives({item})(0), cSTR_DrawingPolyline)
                    route.points.RemoveAt(route.points.Count - 1)
                    shelf = renderer.Capture_Layout_Footprint(route)
                End If
            End If
            Dim comparedObjects As IEnumerable(Of cSTR_DrawingObject) = obstacles
            If checkSteelShelf Then
                'Hai hàng gộp có thể chung đường dẫn, nhưng đường dẫn của một hàng vẫn phải tránh chữ và vòng của hàng kia.
                comparedObjects = comparedObjects.Concat(group.Where(Function(other) other.xdata <> item.xdata))
            End If
            Dim searchBounds As Rect = bounds
            If shelf IsNot Nothing Then searchBounds.Union(renderer.Capture_Layout_Bounds(shelf))
            For Each obstacle In comparedObjects
                If obstacle.is_NotForCAD AndAlso TypeOf obstacle Is cSTR_DrawingPolygon Then Continue For
                Dim obstacleFootprint As Geometry = Nothing
                If cache.TryGetValue(obstacle, obstacleFootprint) AndAlso Not searchBounds.IntersectsWith(renderer.Capture_Layout_Bounds(obstacleFootprint)) Then Continue For
                Dim dimension = TryCast(obstacle, cSTR_DrawingDIM)
                Dim otherGlyph = TypeOf obstacle Is cSTR_DrawingText OrElse TypeOf obstacle Is cSTR_DrawingCircle
                Dim comparedFootprint = footprint
                If Not glyph AndAlso Not otherGlyph AndAlso dimension Is Nothing Then
                    If obstacle.layer <> ENUM_DrawingObjectLayer.STEEL Then Continue For
                    If shelf IsNot Nothing Then
                        comparedFootprint = shelf
                    ElseIf Not stick OrElse Not Try_Extract_Ex_Is_Opposite_Steel(item, obstacle) Then
                        Continue For
                    End If
                End If
                If obstacleFootprint Is Nothing Then obstacleFootprint = Try_Extract_Ex_Footprint(obstacle, renderer, cache)
                If Try_Extract_Ex_Overlaps(item, comparedFootprint, obstacle, obstacleFootprint, renderer) Then
                    obstacleIdentity = clsRCB_RebarNotes.Get_Note_Identity(obstacle.xdata)
                    failure = "Va chạm " & item.type.ToString() & "/" & clsRCB_RebarNotes.Get_Note_Identity(item.xdata) & " với " & obstacle.type.ToString() & "/" & obstacleIdentity & "."
                    collisionBounds = Rect.Intersect(bounds, renderer.Capture_Layout_Bounds(obstacleFootprint))
                    Return False
                End If
            Next
        Next
        Return True
    End Function

    ''' <summary>Nhận nét thép dọc phía đối diện chân chỉ. Nét stick được phép tiếp xúc thanh cùng phía theo quy ước ghi chú.</summary>
    Private Shared Function Try_Extract_Ex_Is_Opposite_Steel(stick As cSTR_DrawingObject, obstacle As cSTR_DrawingObject) As Boolean
        If obstacle.indentify_data Is Nothing OrElse Not If(obstacle.xdata, String.Empty).StartsWith("RCB_BAR_", StringComparison.Ordinal) Then Return False
        Dim barId = CInt(obstacle.indentify_data.object_id)
        Dim bar = SYS_ConfigBeam.Design.FirstOrDefault(Function(value) value.id = barId)
        If bar Is Nothing Then Return False
        Dim isTop = clsRCB_RebarNotes.Get_Note_Identity(stick.xdata).StartsWith("RCB_TOP_", StringComparison.Ordinal)
        Return isTop <> (bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP)
    End Function

    ''' <summary>Đối chiếu nét/glyph thật qua cache phép giao bất biến của renderer; giữ đúng tiếp xúc hai vòng cùng cột và kiểm tra nét xuyên chữ.</summary>
    Private Shared Function Try_Extract_Ex_Overlaps(first As cSTR_DrawingObject, a As Geometry, other As cSTR_DrawingObject, b As Geometry, renderer As clsRCB_PrimitiveClip) As Boolean
        Dim firstBounds = renderer.Capture_Layout_Bounds(a)
        Dim otherBounds = renderer.Capture_Layout_Bounds(b)
        If Not firstBounds.IntersectsWith(otherBounds) Then Return False
        If TypeOf other Is cSTR_DrawingDIM AndAlso TypeOf b Is GeometryGroup AndAlso
            Math.Max(Math.Abs(otherBounds.Left), Math.Abs(otherBounds.Right)) < 1000000D AndAlso
            Math.Max(Math.Abs(otherBounds.Top), Math.Abs(otherBounds.Bottom)) < 1000000D Then
            'Khung bao cả DIM có thể chứa khoảng trống giữa chữ, đường gióng và dấu đầu.
            'Nới như bộ lọc footprint ghi chú, rồi chỉ loại khi cách xa từng nét thật của DIM.
            firstBounds.Inflate(0.25D, 0.25D)
            Dim dimFootprint = DirectCast(b, GeometryGroup)
            If Not dimFootprint.Children.Any(Function(child) firstBounds.IntersectsWith(renderer.Capture_Layout_Bounds(child))) Then Return False
        End If
        Dim firstCircle = TryCast(first, cSTR_DrawingCircle)
        Dim otherCircle = TryCast(other, cSTR_DrawingCircle)
        If firstCircle IsNot Nothing AndAlso otherCircle IsNot Nothing Then
            If Math.Abs(firstCircle.center_point.X - otherCircle.center_point.X) < 0.001D AndAlso Math.Abs(Math.Abs(firstCircle.center_point.Y - otherCircle.center_point.Y) - firstCircle.radius - otherCircle.radius) < 0.001D Then Return False
        End If
        Return renderer.Check_Layout_Intersection(a, b)
    End Function

    ''' <summary>Kiểm tra glyph/nét quanh cụm đổi vị trí hoặc chiều trong khung bao nới hai chiều cao chữ, kể cả DIM hoặc đối tượng từ nhịp bên đi vào vùng.</summary>
    Friend Shared Function Fits_Edited_Note(group As KCS_DrawingObjectData, drawing As KCS_DrawingObjectData, scale As Integer, renderer As clsRCB_PrimitiveClip, footprints As Dictionary(Of cSTR_DrawingObject, Geometry)) As Boolean
        Dim area As Rect = Rect.Empty
        For Each item In group
            area.Union(renderer.Capture_Layout_Bounds(Try_Extract_Ex_Footprint(item, renderer, footprints)))
        Next
        If area.IsEmpty Then Return False
        Dim padding As Double = 2D * Get_TextHeight(scale)
        area.Inflate(padding, padding)
        Dim rows As New HashSet(Of String)(group.Select(Function(item) clsRCB_RebarNotes.Get_Note_Identity(item.xdata)), StringComparer.Ordinal)
        Dim obstacles As New KCS_DrawingObjectData()
        For Each item In drawing
            If item.is_NotForCAD AndAlso TypeOf item Is cSTR_DrawingPolygon Then Continue For
            Dim identity = clsRCB_RebarNotes.Get_Note_Identity(item.xdata)
            If rows.Contains(identity) Then Continue For
            Dim bounds = renderer.Capture_Layout_Bounds(Try_Extract_Ex_Footprint(item, renderer, footprints))
            If bounds.IntersectsWith(area) Then obstacles.Add(item)
        Next
        If Not clsRCB_RebarNotes.Clears_Section_Labels(group, obstacles) Then Return False
        Return Try_Extract_Ex_Fits(group, obstacles, area, renderer, footprints)
    End Function

    ''' <summary>Kiểm tra biên và va chạm của cụm dọc, gồm chống phình nếu caller yêu cầu. Khi nhận đầu ra có cho phép giao nét, vẫn kiểm tra toàn bộ biên đoạn.</summary>
    Friend Shared Sub Validate_Notes(drawing As KCS_DrawingObjectData, clip As Rect, scale As Integer, Optional renderer As clsRCB_PrimitiveClip = Nothing, Optional allowPresentationOverlap As Boolean = False, Optional editedSpan As Integer? = Nothing, Optional includeMiddleBars As Boolean = False)
        If renderer Is Nothing Then renderer = New clsRCB_PrimitiveClip(scale)
        Dim footprints As New Dictionary(Of cSTR_DrawingObject, Geometry)()
        Dim seen As New HashSet(Of String)(StringComparer.Ordinal)
        For Each item In drawing.Where(Function(value) Is_Longitudinal_Note(value) OrElse (includeMiddleBars AndAlso Is_Middle_Bar_Note(value)))
            If editedSpan.HasValue AndAlso clsRCB_RebarNotes.Get_Note_Span(item) <> editedSpan.Value Then Continue For
            Dim identity = clsRCB_RebarNotes.Get_Note_Identity(item.xdata)
            If seen.Contains(identity) Then Continue For
            Dim group = clsRCB_RebarNotes.Try_Move_Note_Ex_Get_Group(drawing, identity)
            Dim members As New HashSet(Of String)(group.Select(Function(value) clsRCB_RebarNotes.Get_Note_Identity(value.xdata)), StringComparer.Ordinal)
            seen.UnionWith(members)
            Dim obstacles As New KCS_DrawingObjectData()
            If Not allowPresentationOverlap Then obstacles.AddRange(drawing.Where(Function(value) Not members.Contains(clsRCB_RebarNotes.Get_Note_Identity(value.xdata))))
            Dim failure As String = Nothing
            Dim collisionBounds As Nullable(Of Rect) = Nothing
            Dim obstacleIdentity As String = Nothing
            If Not Try_Extract_Ex_Fits(group, obstacles, clip, renderer, footprints, failure, collisionBounds, checkSteelShelf:=includeMiddleBars, obstacleIdentity:=obstacleIdentity) Then
                Dim invalid As New InvalidOperationException("Ghi chú còn vượt biên hoặc va chạm: " & identity & ". " & failure)
                If collisionBounds.HasValue Then invalid.Data("CollisionBounds") = collisionBounds.Value
                If obstacleIdentity IsNot Nothing Then invalid.Data("ObstacleIdentity") = obstacleIdentity
                Throw invalid
            End If
        Next
    End Sub
End Class
