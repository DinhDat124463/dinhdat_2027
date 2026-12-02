Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Bắt chân vuông góc trên đoạn hữu hạn bê tông/thép; không thay đổi drawing hoặc lựa chọn.</summary>
Public Class clsRCB_Snap
    ''' <summary>Sao chép các đoạn vật lý vào cache, loại bỏ chú thích, DIM, hình chọn và đoạn cong.</summary>
    Public Shared Function Build_Snap_Geometry(drawing As KCS_DrawingObjectData) As cSTR_RCB_SnapGeometry
        Dim geometry As New cSTR_RCB_SnapGeometry()
        If drawing Is Nothing Then
            Return geometry
        End If
        For Each item In drawing
            If Not Build_Snap_Geometry_Ex_Is_Physical_Object(item) Then
                Continue For
            End If
            Dim line = TryCast(item, cSTR_DrawingLine)
            Dim polyline = TryCast(item, cSTR_DrawingPolyline)
            Dim rebar = TryCast(item, cSTR_DrawingStructureElement_Rebar)
            If line IsNot Nothing Then
                Build_Snap_Geometry_Ex_Add_Segment(geometry, line.start_point, line.end_point)
            ElseIf polyline IsNot Nothing Then
                Build_Snap_Geometry_Ex_Add_Polyline(geometry, polyline.points, polyline.is_closed, polyline.bulges)
            ElseIf rebar IsNot Nothing Then
                Build_Snap_Geometry_Ex_Add_Polyline(geometry, rebar.points, False, Nothing)
            End If
        Next
        geometry.Segments = geometry.Segments.OrderBy(Function(segment) Math.Min(segment.X1, segment.X2)).ToList()
        Return geometry
    End Function

    ''' <summary>Tìm chân vuông góc gần chuột nhất trong dung sai; không có điểm gốc hoặc chưa bật thì trả Nothing.</summary>
    Public Shared Function Find_Snap(geometry As cSTR_RCB_SnapGeometry, mousePoint As cSTR_Point, tolerance As Double, modes As ENUM_RCB_SnapModes, Optional referencePoint As cSTR_Point = Nothing) As cSTR_RCB_SnapResult
        If geometry Is Nothing OrElse mousePoint Is Nothing OrElse referencePoint Is Nothing OrElse modes <> ENUM_RCB_SnapModes.Perpendicular Then
            Return Nothing
        End If
        If tolerance <= 0 OrElse Double.IsNaN(tolerance) OrElse Double.IsInfinity(tolerance) Then
            Return Nothing
        End If
        Dim best As cSTR_Point = Nothing
        Dim bestDistance As Double = tolerance * tolerance
        For Each segment In geometry.Segments
            If Math.Min(segment.X1, segment.X2) > CDbl(mousePoint.X) + tolerance Then
                Exit For
            End If
            If Math.Max(segment.X1, segment.X2) < CDbl(mousePoint.X) - tolerance Then
                Continue For
            End If
            Dim perpendicular = Helper_Math.Return_Line_Vuong_Goc(segment, referencePoint)
            Dim foot = Helper_Math.Return_Giao_Diem_Hai_Doan_Thang(segment, perpendicular)
            If foot Is Nothing OrElse Not Is_Point_Within_Segment(foot, segment) Then
                Continue For
            End If
            Dim dx As Double = CDbl(foot.X - mousePoint.X)
            Dim dy As Double = CDbl(foot.Y - mousePoint.Y)
            Dim distance As Double = dx * dx + dy * dy
            If distance <= bestDistance Then
                bestDistance = distance
                best = foot
            End If
        Next
        If best Is Nothing Then
            Return Nothing
        End If
        Return New cSTR_RCB_SnapResult With {.Point = New cSTR_Point(best.X, best.Y), .Mode = ENUM_RCB_SnapModes.Perpendicular}
    End Function

    ''' <summary>Kiểm tra hộp giới hạn của điểm đã chiếu lên đường thẳng, không nhận chân nằm ngoài hai đầu.</summary>
    Public Shared Function Is_Point_Within_Segment(point As cSTR_Point, segment As cSTR_Line) As Boolean
        Const tolerance As Decimal = 0.00001D
        Dim withinX As Boolean = point.X >= Math.Min(segment.X1, segment.X2) - tolerance AndAlso point.X <= Math.Max(segment.X1, segment.X2) + tolerance
        Dim withinY As Boolean = point.Y >= Math.Min(segment.Y1, segment.Y2) - tolerance AndAlso point.Y <= Math.Max(segment.Y1, segment.Y2) + tolerance
        Return withinX AndAlso withinY
    End Function

    ''' <summary>Chỉ nhận các đường vật lý, bỏ cả đường hỗ trợ chọn và bê tông lót ngoài dầm.</summary>
    Private Shared Function Build_Snap_Geometry_Ex_Is_Physical_Object(item As cSTR_DrawingObject) As Boolean
        If item Is Nothing OrElse item.is_NotForCAD Then
            Return False
        End If
        Dim tag As String = item.xdata
        If Not String.IsNullOrEmpty(tag) Then
            If tag.StartsWith("RCB_SECTION_", StringComparison.Ordinal) OrElse tag.StartsWith("RCB_GUIDE_", StringComparison.Ordinal) OrElse tag.StartsWith("RCB_GEOMETRY_", StringComparison.Ordinal) OrElse tag.StartsWith("RCB_FOUNDATION", StringComparison.Ordinal) Then
                Return False
            End If
        End If
        Select Case item.layer
            Case ENUM_DrawingObjectLayer.BORDER, ENUM_DrawingObjectLayer.STEEL, ENUM_DrawingObjectLayer.STEEL_TOP, ENUM_DrawingObjectLayer.STEEL_BOTTOM, ENUM_DrawingObjectLayer.STEEL_HIDDEN, ENUM_DrawingObjectLayer.STEEL_SNODE, ENUM_DrawingObjectLayer.STIRRUP
                Return TypeOf item Is cSTR_DrawingLine OrElse TypeOf item Is cSTR_DrawingPolyline OrElse TypeOf item Is cSTR_DrawingStructureElement_Rebar
            Case Else
                Return False
        End Select
    End Function

    ''' <summary>Sao chép từng đoạn thẳng polyline, không nối qua điểm thiếu hoặc dùng dây cung thay đoạn cong.</summary>
    Private Shared Sub Build_Snap_Geometry_Ex_Add_Polyline(geometry As cSTR_RCB_SnapGeometry, points As List(Of cSTR_Point), isClosed As Boolean, bulges As List(Of Double))
        If points Is Nothing OrElse points.Count < 2 Then
            Return
        End If
        Dim count As Integer = points.Count - 1
        If isClosed Then
            count += 1
        End If
        For index As Integer = 0 To count - 1
            If bulges IsNot Nothing AndAlso index < bulges.Count AndAlso Math.Abs(bulges(index)) > 0.0000001 Then
                Continue For
            End If
            Build_Snap_Geometry_Ex_Add_Segment(geometry, points(index), points((index + 1) Mod points.Count))
        Next
    End Sub

    ''' <summary>Thêm bản sao đoạn không suy biến để cache không giữ tham chiếu hình học nguồn.</summary>
    Private Shared Sub Build_Snap_Geometry_Ex_Add_Segment(geometry As cSTR_RCB_SnapGeometry, first As cSTR_Point, last As cSTR_Point)
        If first Is Nothing OrElse last Is Nothing OrElse (first.X = last.X AndAlso first.Y = last.Y) Then
            Return
        End If
        geometry.Segments.Add(New cSTR_Line(first.X, first.Y, last.X, last.Y))
    End Sub
End Class
