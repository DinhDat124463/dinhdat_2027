Imports System.Windows
Imports kcs_common.clsFunc_JSON
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE

''' <summary>Adapter đường thép sang polyline CAD và cắt LINE/ARC theo Rect; vùng tô preview không tham gia dữ liệu xuất.</summary>
Public NotInheritable Class clsRCB_RebarPolyline
    ''' <summary>Sai số nối hai đầu đoạn theo mm mô hình.</summary>
    Private Const PointTolerance As Double = 0.0000001
    ''' <summary>Sai số tham số trên một đoạn, không phụ thuộc chiều dài thanh.</summary>
    Private Const ParameterTolerance As Double = 0.000000000001

    ''' <summary>Giữ một nét thép/đai thẳng thành polyline hai đỉnh, gồm Z và toàn bộ thông tin trình bày.</summary>
    Public Shared Function Create_From_Line(source As cSTR_DrawingLine) As cSTR_DrawingPolyline
        Dim result = Copy_Metadata_As_Polyline(source)
        Add_Vertex(result, source.start_point)
        Add_Vertex(result, source.end_point)
        Return result
    End Function

    ''' <summary>Dựng đai kín bằng tám tiếp điểm và bốn bulge, cùng bán kính/giới hạn hình học của contract CAD hiện có.</summary>
    Public Shared Function Create_From_Stirrup(source As cSTR_DrawingStructureElement_Stirrup_Round) As cSTR_DrawingPolyline
        Dim left As Double = Math.Min(CDbl(source.start_point.X), CDbl(source.end_point.X))
        Dim right As Double = Math.Max(CDbl(source.start_point.X), CDbl(source.end_point.X))
        Dim bottom As Double = Math.Min(CDbl(source.start_point.Y), CDbl(source.end_point.Y))
        Dim top As Double = Math.Max(CDbl(source.start_point.Y), CDbl(source.end_point.Y))
        Dim radius = Math.Max(0, Math.Min(kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_BendingRadius, Math.Min(right - left, top - bottom) / 2))
        Dim result = Copy_Metadata_As_Polyline(source)
        Dim z = source.start_point.Z
        result.points.AddRange(New cSTR_Point() {
            New cSTR_Point(left, top - radius, z), New cSTR_Point(left, bottom + radius, z),
            New cSTR_Point(left + radius, bottom, z), New cSTR_Point(right - radius, bottom, z),
            New cSTR_Point(right, bottom + radius, z), New cSTR_Point(right, top - radius, z),
            New cSTR_Point(right - radius, top, z), New cSTR_Point(left + radius, top, z)})
        Dim bulge As Double = 0
        If radius > PointTolerance Then bulge = Math.Sqrt(2) - 1
        result.bulges.AddRange(New Double() {0, bulge, 0, bulge, 0, bulge, 0, bulge})
        result.is_closed = True
        Return result
    End Function

    ''' <summary>Dựng đường đai C với hai móc nửa tròn theo hướng hai đầu gốc; không dựng vùng tô hoặc thêm móc tại điểm cắt.</summary>
    Public Shared Function Create_From_Stirrup(source As cSTR_DrawingStructureElement_Stirrup_C) As cSTR_DrawingPolyline
        Dim direction As New Vector(CDbl(source.end_point.X - source.start_point.X), CDbl(source.end_point.Y - source.start_point.Y))
        Dim length = direction.Length
        If length <= PointTolerance Then Throw New InvalidOperationException("Đai C cần hai đầu phân biệt.")
        direction.Normalize()
        Dim radius As Double = Math.Max(0, kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_Offset)
        Dim xValues As Double() = {radius + 30, radius, radius, length - radius, length - radius, length - radius - 30}
        Dim yValues As Double() = {-radius, -radius, radius, radius, -radius, -radius}
        Dim result = Copy_Metadata_As_Polyline(source)
        For index As Integer = 0 To xValues.Length - 1
            result.points.Add(New cSTR_Point(source.start_point.X + xValues(index) * direction.X - yValues(index) * direction.Y,
                                            source.start_point.Y + xValues(index) * direction.Y + yValues(index) * direction.X, source.start_point.Z))
            result.bulges.Add(0)
        Next
        If radius > PointTolerance Then
            result.bulges(1) = -1
            result.bulges(3) = -1
        End If
        Return result
    End Function

    ''' <summary>Dựng đường tâm với cung uốn tròn và móc đầu mút theo contract Rebar_Type1; không đổi các điểm hoặc metadata nguồn.</summary>
    Public Shared Function Create_From_Rebar(source As cSTR_DrawingStructureElement_Rebar) As cSTR_DrawingPolyline
        Dim points As New List(Of cSTR_Point)()
        For Each point In source.points
            If point Is Nothing Then Throw New InvalidOperationException("Đường thép có đỉnh rỗng.")
            If points.Count = 0 OrElse Not Same_Point(points.Last(), point) Then points.Add(point)
        Next
        If points.Count < 2 Then Throw New InvalidOperationException("Đường thép cần ít nhất hai đỉnh phân biệt.")
        Dim result = Copy_Metadata_As_Polyline(source)
        Dim radius As Double = Math.Max(0, kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_BendingRadius)
        Dim withHooks As Boolean = source.info IsNot Nothing AndAlso source.info.Fi <= 8
        If withHooks AndAlso radius > 0 Then
            Create_From_Rebar_Ex_Hook(result, points(0), points(1), radius, True)
        Else
            Add_Vertex(result, points(0))
        End If
        For index As Integer = 1 To points.Count - 2
            Dim point = points(index)
            Dim incoming As New Vector(CDbl(point.X - points(index - 1).X), CDbl(point.Y - points(index - 1).Y))
            Dim outgoing As New Vector(CDbl(points(index + 1).X - point.X), CDbl(points(index + 1).Y - point.Y))
            If Not source.isWith_RoundCorner OrElse radius <= 0 OrElse incoming.Length < 100 OrElse outgoing.Length < 100 Then
                Add_Vertex(result, point)
                Continue For
            End If
            Dim incomingLength = incoming.Length
            Dim outgoingLength = outgoing.Length
            incoming.Normalize()
            outgoing.Normalize()
            Dim turn As Double = Math.Atan2(Vector.CrossProduct(incoming, outgoing), Vector.Multiply(incoming, outgoing))
            If Math.Abs(turn) < 0.0000001 OrElse Math.Abs(turn) >= Math.PI - 0.0000001 Then
                Add_Vertex(result, point)
                Continue For
            End If
            'Dùng cùng khoảng cách tới tiếp điểm như DrawingVisual của dầm gốc.
            Dim tangentDistance = Math.Min(radius, Math.Min(incomingLength, outgoingLength) / 2)
            Dim start As New cSTR_Point(point.X - incoming.X * tangentDistance, point.Y - incoming.Y * tangentDistance, point.Z)
            Dim finish As New cSTR_Point(point.X + outgoing.X * tangentDistance, point.Y + outgoing.Y * tangentDistance, point.Z)
            Add_Vertex(result, start)
            result.bulges(result.bulges.Count - 1) = Math.Tan(turn / 4)
            Add_Vertex(result, finish)
        Next
        If withHooks AndAlso radius > 0 Then
            Create_From_Rebar_Ex_Hook(result, points.Last(), points(points.Count - 2), radius, False)
        Else
            Add_Vertex(result, points.Last())
        End If
        Return result
    End Function

    ''' <summary>Giữ móc ở hai đầu thật của thanh; các đầu sinh ra khi clip không được thêm móc mới.</summary>
    Private Shared Sub Create_From_Rebar_Ex_Hook(result As cSTR_DrawingPolyline, endpoint As cSTR_Point, neighbor As cSTR_Point, radius As Double, atStart As Boolean)
        Dim toward As New Vector(CDbl(neighbor.X - endpoint.X), CDbl(neighbor.Y - endpoint.Y))
        If toward.Length <= PointTolerance Then Throw New InvalidOperationException("Không xác định được hướng móc thép.")
        toward.Normalize()
        Dim side As New Vector(-toward.Y, toward.X)
        If Not atStart Then side = -side
        Dim tangent As New cSTR_Point(endpoint.X + toward.X * radius, endpoint.Y + toward.Y * radius, endpoint.Z)
        Dim bend As New cSTR_Point(tangent.X + side.X * radius, tangent.Y + side.Y * radius, endpoint.Z)
        Dim tail As New cSTR_Point(endpoint.X + toward.X * 2 * radius + side.X * radius, endpoint.Y + toward.Y * 2 * radius + side.Y * radius, endpoint.Z)
        If atStart Then
            Add_Vertex(result, tail)
            Add_Vertex(result, bend)
            result.bulges(result.bulges.Count - 1) = 1
            Add_Vertex(result, tangent)
        Else
            Add_Vertex(result, tangent)
            result.bulges(result.bulges.Count - 1) = 1
            Add_Vertex(result, bend)
            Add_Vertex(result, tail)
        End If
    End Sub

    ''' <summary>Cắt chính xác từng đoạn thẳng/cung tròn, giữ bulge phần cung còn lại và tách các mảnh rời; không tạo cạnh đóng tại biên cắt.</summary>
    Public Shared Function Clip(source As cSTR_DrawingPolyline, rectangle As Rect) As KCS_DrawingObjectData
        Dim result As New KCS_DrawingObjectData()
        If source.points.Count < 2 OrElse rectangle.IsEmpty Then Return result
        If source.bulges IsNot Nothing AndAlso source.bulges.Count > 0 AndAlso source.bulges.Count <> source.points.Count Then Throw New InvalidOperationException("Số bulge không khớp số đỉnh polyline thép.")
        Dim count As Integer = source.points.Count - 1
        If source.is_closed Then count += 1
        Dim current As cSTR_DrawingPolyline = Nothing
        For index As Integer = 0 To count - 1
            Dim first = source.points(index)
            Dim last = source.points((index + 1) Mod source.points.Count)
            Dim bulge = Get_Bulge(source, index)
            Dim cuts As New List(Of Double) From {0, 1}
            Clip_Ex_Find_Intersections(first, last, bulge, rectangle, cuts)
            Dim ordered = cuts.OrderBy(Function(value) value).ToList()
            For cutIndex As Integer = 0 To ordered.Count - 2
                Dim lower = ordered(cutIndex)
                Dim upper = ordered(cutIndex + 1)
                If upper - lower <= ParameterTolerance Then Continue For
                Dim middle = Get_Point(first, last, bulge, (lower + upper) / 2)
                If Not Contains_Point(rectangle, middle) Then
                    current = Nothing
                    Continue For
                End If
                Dim start = Get_Point(first, last, bulge, lower)
                Dim finish = Get_Point(first, last, bulge, upper)
                If Same_Point(start, finish) Then Continue For
                If current Is Nothing OrElse Not Same_Point(current.points.Last(), start) Then
                    current = Copy_Metadata_As_Polyline(source)
                    current.width_cad = source.width_cad
                    Add_Vertex(current, start)
                    result.Add(current)
                End If
                Dim retainedBulge = bulge
                If lower > ParameterTolerance OrElse upper < 1 - ParameterTolerance Then
                    Dim sweep = 4 * Math.Atan(bulge)
                    retainedBulge = Math.Tan(sweep * (upper - lower) / 4)
                End If
                current.bulges(current.bulges.Count - 1) = retainedBulge
                Add_Vertex(current, finish)
            Next
        Next
        If source.is_closed AndAlso result.Count > 1 Then Clip_Ex_Join_Closed_Seam(result)
        If source.is_closed AndAlso result.Count = 1 Then
            Dim loopLine = DirectCast(result(0), cSTR_DrawingPolyline)
            If Same_Point(loopLine.points(0), loopLine.points.Last()) Then
                loopLine.points.RemoveAt(loopLine.points.Count - 1)
                loopLine.bulges.RemoveAt(loopLine.bulges.Count - 1)
                loopLine.is_closed = True
            End If
        End If
        Return result
    End Function

    ''' <summary>Nối hai mảnh tiếp giáp qua đỉnh đầu của polyline kín; không nối những mảnh bị ngăn bởi phần ngoài Rect.</summary>
    Private Shared Sub Clip_Ex_Join_Closed_Seam(result As KCS_DrawingObjectData)
        Dim first = DirectCast(result(0), cSTR_DrawingPolyline)
        Dim last = DirectCast(result.Last(), cSTR_DrawingPolyline)
        If Not Same_Point(last.points.Last(), first.points(0)) Then Return
        last.bulges(last.bulges.Count - 1) = first.bulges(0)
        For index As Integer = 1 To first.points.Count - 1
            last.points.Add(New cSTR_Point(first.points(index).X, first.points(index).Y, first.points(index).Z))
            last.bulges.Add(first.bulges(index))
        Next
        result.RemoveAt(0)
    End Sub

    ''' <summary>Thu giao điểm LINE/ARC với bốn cạnh Rect thành các tham số trong [0,1]; cả tiếp tuyến và cung lớn đều được xét.</summary>
    Private Shared Sub Clip_Ex_Find_Intersections(first As cSTR_Point, last As cSTR_Point, bulge As Double, rectangle As Rect, cuts As List(Of Double))
        If Math.Abs(bulge) <= ParameterTolerance Then
            Dim dx As Double = CDbl(last.X - first.X)
            Dim dy As Double = CDbl(last.Y - first.Y)
            If Math.Abs(dx) > PointTolerance Then
                Clip_Ex_Add_Parameter(cuts, (rectangle.Left - CDbl(first.X)) / dx)
                Clip_Ex_Add_Parameter(cuts, (rectangle.Right - CDbl(first.X)) / dx)
            End If
            If Math.Abs(dy) > PointTolerance Then
                Clip_Ex_Add_Parameter(cuts, (rectangle.Top - CDbl(first.Y)) / dy)
                Clip_Ex_Add_Parameter(cuts, (rectangle.Bottom - CDbl(first.Y)) / dy)
            End If
            Return
        End If
        Dim center As Point
        Dim radius As Double
        Dim startAngle As Double
        Get_Arc(first, last, bulge, center, radius, startAngle)
        Dim sweep = 4 * Math.Atan(bulge)
        For Each x In New Double() {rectangle.Left, rectangle.Right}
            Dim ratio = (x - center.X) / radius
            If Math.Abs(ratio) > 1 + ParameterTolerance Then Continue For
            Dim angle = Math.Acos(Math.Max(-1, Math.Min(1, ratio)))
            Clip_Ex_Add_Angle(cuts, angle, startAngle, sweep)
            Clip_Ex_Add_Angle(cuts, -angle, startAngle, sweep)
        Next
        For Each y In New Double() {rectangle.Top, rectangle.Bottom}
            Dim ratio = (y - center.Y) / radius
            If Math.Abs(ratio) > 1 + ParameterTolerance Then Continue For
            Dim angle = Math.Asin(Math.Max(-1, Math.Min(1, ratio)))
            Clip_Ex_Add_Angle(cuts, angle, startAngle, sweep)
            Clip_Ex_Add_Angle(cuts, Math.PI - angle, startAngle, sweep)
        Next
    End Sub

    ''' <summary>Đổi góc giao điểm thành tham số có hướng của cung; không thêm điểm thuộc phần ngoài góc quét.</summary>
    Private Shared Sub Clip_Ex_Add_Angle(cuts As List(Of Double), angle As Double, startAngle As Double, sweep As Double)
        Dim distance = (angle - startAngle) * Math.Sign(sweep)
        distance = distance Mod (2 * Math.PI)
        If distance < 0 Then distance += 2 * Math.PI
        Clip_Ex_Add_Parameter(cuts, distance / Math.Abs(sweep))
    End Sub

    ''' <summary>Chặn tham số vượt đầu đoạn và gộp giao điểm trùng ở góc Rect.</summary>
    Private Shared Sub Clip_Ex_Add_Parameter(cuts As List(Of Double), value As Double)
        If value < -ParameterTolerance OrElse value > 1 + ParameterTolerance Then Return
        value = Math.Max(0, Math.Min(1, value))
        If Not cuts.Any(Function(existing) Math.Abs(existing - value) <= ParameterTolerance) Then cuts.Add(value)
    End Sub

    ''' <summary>Tạo bản sao lấy mẫu cung chỉ cho WPF preview chưa đọc bulge; bản polyline CAD gốc giữ nguyên cung tròn.</summary>
    Public Shared Function Create_Preview(source As cSTR_DrawingPolyline) As cSTR_DrawingPolyline
        Dim result = Copy_Metadata_As_Polyline(source)
        result.width_cad = source.width_cad
        result.is_closed = source.is_closed
        If source.points.Count = 0 Then Return result
        Add_Vertex(result, source.points(0))
        Dim count = source.points.Count - 1
        If source.is_closed Then count += 1
        For index As Integer = 0 To count - 1
            Dim first = source.points(index)
            Dim last = source.points((index + 1) Mod source.points.Count)
            Dim bulge = Get_Bulge(source, index)
            Dim steps As Integer = 1
            If Math.Abs(bulge) > ParameterTolerance Then
                Dim center As Point
                Dim radius As Double
                Dim startAngle As Double
                Get_Arc(first, last, bulge, center, radius, startAngle)
                Dim stepAngle = 2 * Math.Acos(Math.Max(-1, Math.Min(1, 1 - 0.05 / radius)))
                steps = CInt(Math.Ceiling(Math.Abs(4 * Math.Atan(bulge)) / Math.Max(0.000001, stepAngle)))
                If steps > 100000 Then Throw New InvalidOperationException("Cung polyline quá lớn để dựng preview an toàn.")
            End If
            For stepIndex As Integer = 1 To steps
                Add_Vertex(result, Get_Point(first, last, bulge, CDbl(stepIndex) / steps))
            Next
        Next
        If result.is_closed AndAlso Same_Point(result.points(0), result.points.Last()) Then
            result.points.RemoveAt(result.points.Count - 1)
            result.bulges.RemoveAt(result.bulges.Count - 1)
        End If
        Return result
    End Function

    ''' <summary>Lấy vị trí thật trên đoạn thẳng hoặc cung, giữ Z của đường thép phẳng và không làm tròn tọa độ biên.</summary>
    Private Shared Function Get_Point(first As cSTR_Point, last As cSTR_Point, bulge As Double, parameter As Double) As cSTR_Point
        If parameter <= ParameterTolerance Then Return New cSTR_Point(first.X, first.Y, first.Z)
        If parameter >= 1 - ParameterTolerance Then Return New cSTR_Point(last.X, last.Y, last.Z)
        If Math.Abs(bulge) <= ParameterTolerance Then
            Return New cSTR_Point(first.X + (last.X - first.X) * parameter, first.Y + (last.Y - first.Y) * parameter, first.Z + (last.Z - first.Z) * parameter)
        End If
        Dim center As Point
        Dim radius As Double
        Dim startAngle As Double
        Get_Arc(first, last, bulge, center, radius, startAngle)
        Dim angle = startAngle + 4 * Math.Atan(bulge) * parameter
        Return New cSTR_Point(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle), first.Z)
    End Function

    ''' <summary>Giải tâm/bán kính cung từ hai đỉnh và bulge CAD; bảo toàn dấu hướng quay và chặn cung không phẳng.</summary>
    Private Shared Sub Get_Arc(first As cSTR_Point, last As cSTR_Point, bulge As Double, ByRef center As Point, ByRef radius As Double, ByRef startAngle As Double)
        Dim dx As Double = CDbl(last.X - first.X)
        Dim dy As Double = CDbl(last.Y - first.Y)
        Dim chord = Math.Sqrt(dx * dx + dy * dy)
        If chord <= PointTolerance OrElse Math.Abs(CDbl(first.Z - last.Z)) > PointTolerance Then Throw New InvalidOperationException("Cung thép cần hai đầu phân biệt trong cùng mặt phẳng XY.")
        Dim offset = (1 - bulge * bulge) / (4 * bulge)
        center = New Point((CDbl(first.X) + CDbl(last.X)) / 2 - dy * offset, (CDbl(first.Y) + CDbl(last.Y)) / 2 + dx * offset)
        radius = chord * (1 + bulge * bulge) / (4 * Math.Abs(bulge))
        startAngle = Math.Atan2(CDbl(first.Y) - center.Y, CDbl(first.X) - center.X)
    End Sub

    ''' <summary>Đọc bulge đầu cạnh; danh sách rỗng là polyline chỉ có đoạn thẳng.</summary>
    Private Shared Function Get_Bulge(source As cSTR_DrawingPolyline, index As Integer) As Double
        If source.bulges Is Nothing OrElse source.bulges.Count = 0 Then Return 0
        Return source.bulges(index)
    End Function

    ''' <summary>Sao chép metadata bằng serializer chung rồi đổi kiểu DTO, không giữ các đỉnh hoặc trạng thái đóng của đối tượng nguồn.</summary>
    Private Shared Function Copy_Metadata_As_Polyline(source As cSTR_DrawingObject) As cSTR_DrawingPolyline
        Dim result = JSON_Convert_StringToClass(Of cSTR_DrawingPolyline)(JSON_Convert_Class_to_String(source))
        If result Is Nothing Then Throw New InvalidOperationException("Không sao chép được metadata đường thép.")
        result.type = ENUM_DrawingObjectType.Polyline
        result.points = New List(Of cSTR_Point)()
        result.bulges = New List(Of Double)()
        result.is_closed = False
        result.handle = Nothing
        Return result
    End Function

    ''' <summary>Thêm đỉnh độc lập và một bulge bằng 0; không tạo cạnh dài bằng 0 ở chỗ nối các đoạn.</summary>
    Private Shared Sub Add_Vertex(target As cSTR_DrawingPolyline, point As cSTR_Point)
        If target.points.Count > 0 AndAlso Same_Point(target.points.Last(), point) Then Return
        target.points.Add(New cSTR_Point(point.X, point.Y, point.Z))
        target.bulges.Add(0)
    End Sub

    ''' <summary>Đối chiếu hai đầu theo sai số mm, gồm Z để không nối nhầm các mảnh khác mặt phẳng.</summary>
    Private Shared Function Same_Point(first As cSTR_Point, last As cSTR_Point) As Boolean
        Return Math.Abs(CDbl(first.X - last.X)) <= PointTolerance AndAlso Math.Abs(CDbl(first.Y - last.Y)) <= PointTolerance AndAlso Math.Abs(CDbl(first.Z - last.Z)) <= PointTolerance
    End Function

    ''' <summary>Kiểm tra tâm đoạn nằm trong hoặc sát biên Rect; cạnh trùng biên không bị loại vì sai số lượng giác.</summary>
    Private Shared Function Contains_Point(rectangle As Rect, point As cSTR_Point) As Boolean
        Return CDbl(point.X) >= rectangle.Left - PointTolerance AndAlso CDbl(point.X) <= rectangle.Right + PointTolerance AndAlso CDbl(point.Y) >= rectangle.Top - PointTolerance AndAlso CDbl(point.Y) <= rectangle.Bottom + PointTolerance
    End Function
End Class
