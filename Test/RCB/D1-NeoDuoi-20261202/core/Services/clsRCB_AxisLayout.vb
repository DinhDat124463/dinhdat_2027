Imports System.Windows
Imports System.Windows.Media
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE

''' <summary>Bố trí vòng tên trục theo footprint DIM/ghi chú; lõi hoàn chỉnh còn giữ ID trên của Designer ngoài nội dung, không đổi tim X.</summary>
Public NotInheritable Class clsRCB_AxisLayout
    ''' <summary>Khe hở tối thiểu giữa nét thật, tính theo mm trên giấy và nhân tỷ lệ bản vẽ khi dựng.</summary>
    Private Const Paper_Clearance As Double = 0.1

    ''' <summary>Sai số tọa độ mô hình khi ghép nhãn với tâm vòng và kiểm tra kết quả bố trí, đơn vị mm.</summary>
    Private Const Coordinate_Tolerance As Double = 0.001

    ''' <summary>Nhận diện các primitive cùng trục bằng định danh trước metadata dầm; không dựa vào vị trí hoặc tên chữ.</summary>
    Friend Shared Function Is_Axis_Object(item As cSTR_DrawingObject) As Boolean
        Dim identity = Get_Axis_Identity(item)
        Return identity.StartsWith("RCB_AXIS_", StringComparison.Ordinal) OrElse identity.Contains("|RCB_AXIS_")
    End Function

    ''' <summary>Dựng bản sao cụm trục dưới phần chiếm chỗ thật của nội dung, giữ X/vòng/chữ/đầu trên; chỉ công bố đầu ra sau khi kiểm tra không giao nét.</summary>
    ''' <param name="axes">Các primitive trục nguồn; không bị thay đổi kể cả khi lỗi.</param>
    ''' <param name="content">Hình và DIM/ghi chú đã bố trí trong tọa độ mô hình; mọi trục trong danh sách này được loại khi đo.</param>
    ''' <param name="scale">Tỷ lệ bản vẽ dùng đo nét, chữ và đổi khe giấy sang mm mô hình.</param>
    ''' <param name="placed">Bản sao trục đúng thứ tự nguồn; Nothing nếu bố trí không hợp lệ.</param>
    Public Shared Function Try_Place(axes As KCS_DrawingObjectData, content As KCS_DrawingObjectData, scale As Integer, ByRef placed As KCS_DrawingObjectData, msg_error As List(Of String)) As Boolean
        Return Try_Place_Ex_Build(axes, content, scale, placed, msg_error, False)
    End Function

    ''' <summary>Bố trí cả vòng dưới và ID trên cho kết quả dùng chung của Designer/Main; chỉ nâng ID trên khi còn chạm phần chiếm chỗ của bản vẽ.</summary>
    Friend Shared Function Try_Place_Complete(axes As KCS_DrawingObjectData, content As KCS_DrawingObjectData, scale As Integer, ByRef placed As KCS_DrawingObjectData, msg_error As List(Of String)) As Boolean
        Return Try_Place_Ex_Build(axes, content, scale, placed, msg_error, True)
    End Function

    ''' <summary>Dùng cùng lõi đặt trục và renderer cục bộ. Khoảng vượt biên dọc tính theo mm mô hình, mặc định bằng 0 cho bố trí thông thường.</summary>
    Friend Shared Function Try_Place_Complete_Ex_With_Renderer(axes As KCS_DrawingObjectData, content As KCS_DrawingObjectData, scale As Integer, ByRef placed As KCS_DrawingObjectData, msg_error As List(Of String), renderer As clsRCB_PrimitiveClip, Optional verticalOverrun As Double = 0D) As Boolean
        Return Try_Place_Ex_Build(axes, content, scale, placed, msg_error, True, renderer, verticalOverrun)
    End Function

    ''' <summary>Đo footprint thật và đặt vòng tên ngoài biên, cộng khoảng vượt theo phương dọc nếu có. Caller chọn bố trí cả ID trên hoặc giữ đầu trên.</summary>
    Private Shared Function Try_Place_Ex_Build(axes As KCS_DrawingObjectData, content As KCS_DrawingObjectData, scale As Integer, ByRef placed As KCS_DrawingObjectData, msg_error As List(Of String), placeUpperSymbols As Boolean, Optional renderer As clsRCB_PrimitiveClip = Nothing, Optional verticalOverrun As Double = 0D) As Boolean
        msg_error.Clear()
        placed = Nothing
        Try
            If axes Is Nothing OrElse content Is Nothing OrElse scale <= 0 Then Throw New InvalidOperationException("Thiếu nội dung hoặc tỷ lệ để bố trí tên trục.")
            Dim candidate = clsRCB_DrawingXData.Copy_Drawing(axes)
            If candidate.Count = 0 Then
                placed = candidate
                Return True
            End If
            If renderer Is Nothing Then renderer = New clsRCB_PrimitiveClip(scale)
            Dim fixedDrawing As New KCS_DrawingObjectData()
            For Each item In content
                If Not Is_Axis_Object(item) Then fixedDrawing.Add(item)
            Next
            Dim occupied = clsRCB_DetachedBars.Get_Render_Bounds(fixedDrawing, renderer)
            If Not occupied.IsEmpty AndAlso verticalOverrun > 0D Then occupied.Inflate(0D, verticalOverrun)
            Dim clearance = Paper_Clearance * scale
            Dim symbols As New List(Of Geometry)()
            Dim upperSymbols As New List(Of Geometry)()
            Dim axisLines As New List(Of cSTR_DrawingLine)()
            Dim groups = candidate.GroupBy(Function(item) Get_Axis_Identity(item)).ToList()
            For Each group In groups
                Dim circle = group.OfType(Of cSTR_DrawingCircle)().OrderBy(Function(item) item.center_point.Y).FirstOrDefault()
                If circle Is Nothing Then Continue For
                If circle.radius <= 0 Then Throw New InvalidOperationException("Vòng tên trục cần bán kính dương.")
                If placeUpperSymbols Then
                    Dim upperCircle = group.OfType(Of cSTR_DrawingCircle)().OrderByDescending(Function(item) item.center_point.Y).FirstOrDefault()
                    If upperCircle IsNot circle Then
                        Dim upperOldY = upperCircle.center_point.Y
                        Dim upperSymbol As New KCS_DrawingObjectData From {upperCircle}
                        upperSymbol.AddRange(group.OfType(Of cSTR_DrawingText)().Where(Function(label) Math.Abs(label.insertPoint.Y - upperOldY) <= CDec(Coordinate_Tolerance)))
                        Dim upperBounds = clsRCB_DetachedBars.Get_Render_Bounds(upperSymbol, renderer)
                        Dim upperOffset As Decimal = 0D
                        If Not occupied.IsEmpty Then upperOffset = CDec(Math.Max(0D, occupied.Bottom + clearance - upperBounds.Top))
                        If Math.Abs(upperOffset) > CDec(Coordinate_Tolerance) Then
                            upperCircle.center_point.Y += upperOffset
                            For Each label In upperSymbol.OfType(Of cSTR_DrawingText)()
                                label.insertPoint.Y += upperOffset
                            Next
                            For Each line In group.OfType(Of cSTR_DrawingLine)()
                                If line.layer <> ENUM_DrawingObjectLayer.AXIS OrElse Math.Abs(line.start_point.X - line.end_point.X) > CDec(Coordinate_Tolerance) Then Continue For
                                If line.start_point.Y > line.end_point.Y Then
                                    line.start_point.Y = upperCircle.center_point.Y
                                Else
                                    line.end_point.Y = upperCircle.center_point.Y
                                End If
                            Next
                        End If
                        upperSymbols.Add(Try_Place_Ex_Get_Footprint(upperSymbol, renderer))
                    End If
                End If
                Dim oldY = circle.center_point.Y
                Dim symbol As New KCS_DrawingObjectData From {circle}
                For Each label In group.OfType(Of cSTR_DrawingText)()
                    If Math.Abs(label.insertPoint.Y - oldY) <= CDec(Coordinate_Tolerance) Then symbol.Add(label)
                Next
                Dim oldBounds = clsRCB_DetachedBars.Get_Render_Bounds(symbol, renderer)
                If oldBounds.IsEmpty Then Throw New InvalidOperationException("Không đo được vòng và tên trục.")
                Dim offsetY As Decimal = 0
                If Not occupied.IsEmpty Then offsetY = CDec(occupied.Top - clearance - oldBounds.Bottom)
                'WPF làm tròn contour nét; không dịch lại vì sai số dưới 0,001 mm khi bố trí lặp.
                If Math.Abs(offsetY) <= CDec(Coordinate_Tolerance) Then offsetY = 0
                circle.center_point.Y += offsetY
                For Each label In symbol.OfType(Of cSTR_DrawingText)()
                    label.insertPoint.Y += offsetY
                Next
                Dim footprint = Try_Place_Ex_Get_Footprint(symbol, renderer)
                Dim symbolTop = footprint.Bounds.Bottom
                symbols.Add(footprint)
                For Each line In group.OfType(Of cSTR_DrawingLine)()
                    If line.layer <> ENUM_DrawingObjectLayer.AXIS OrElse Math.Abs(line.start_point.X - line.end_point.X) > CDec(Coordinate_Tolerance) Then Continue For
                    Dim halfStroke = renderer.Get_Stroke_Thickness(line, scale) / 2
                    Dim endpointY = CDec(symbolTop + clearance + halfStroke)
                    Dim upperY = Math.Max(line.start_point.Y, line.end_point.Y)
                    If endpointY >= upperY Then Throw New InvalidOperationException("Không đủ chiều dài đường trục phía trên vòng tên.")
                    If line.start_point.Y <= line.end_point.Y Then
                        line.start_point.Y = endpointY
                    Else
                        line.end_point.Y = endpointY
                    End If
                    axisLines.Add(line)
                Next
            Next
            Try_Place_Ex_Validate(symbols, axisLines, renderer)
            Try_Place_Ex_Validate(upperSymbols, New List(Of cSTR_DrawingLine)(), renderer)
            placed = candidate
            Return True
        Catch ex As Exception
            msg_error.Add("Không bố trí được vòng tên trục: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Lấy định danh primitive trước metadata sở hữu dầm để bản gốc và bản đã ghép tầng dùng cùng cách gom trục.</summary>
    Private Shared Function Get_Axis_Identity(item As cSTR_DrawingObject) As String
        If item Is Nothing OrElse String.IsNullOrEmpty(item.xdata) Then Return String.Empty
        Dim owner As clsSYS_VAR.cSTR_RCB_DrawingBeamOwner = Nothing
        Dim detail As String = Nothing
        clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail)
        If detail Is Nothing Then Return item.xdata
        Return detail
    End Function

    ''' <summary>Đo nét/glyph thật từ renderer hiện có, gồm đủ DIM, block ký hiệu và cung; không đổi đối tượng CAD nguồn.</summary>
    Private Shared Function Try_Place_Ex_Get_Footprint(drawing As KCS_DrawingObjectData, renderer As clsRCB_PrimitiveClip) As GeometryGroup
        Dim result As New GeometryGroup()
        For Each item In clsRCB_DrawingXData.Create_Preview_Drawing(drawing)
            Dim footprint = renderer.Capture_Layout_Footprint(item)
            If Not renderer.Capture_Layout_Bounds(footprint).IsEmpty Then result.Children.Add(footprint)
        Next
        result.Freeze()
        Return result
    End Function

    ''' <summary>Kiểm tra các vòng/tên độc lập và mọi đường trục với vòng/tên sau bố trí; nét trục được kiểm tra liên tục để không dựa vào pha nét đứt.</summary>
    Private Shared Sub Try_Place_Ex_Validate(symbols As List(Of Geometry), lines As List(Of cSTR_DrawingLine), renderer As clsRCB_PrimitiveClip)
        For firstIndex As Integer = 0 To symbols.Count - 1
            For secondIndex As Integer = firstIndex + 1 To symbols.Count - 1
                If Not renderer.Capture_Layout_Bounds(symbols(firstIndex)).IntersectsWith(renderer.Capture_Layout_Bounds(symbols(secondIndex))) Then Continue For
                If renderer.Check_Layout_Intersection(symbols(firstIndex), symbols(secondIndex)) Then Return
            Next
        Next
        For Each line In lines
            Dim probe = kcs_common.clsFunc_JSON.JSON_Make_Copy(line)
            probe.line_type = ENUM_LineType.Continuous
            Dim footprint = renderer.Capture_Layout_Footprint(probe)
            For Each symbol In symbols
                If Not renderer.Capture_Layout_Bounds(footprint).IntersectsWith(renderer.Capture_Layout_Bounds(symbol)) Then Continue For
                If renderer.Check_Layout_Intersection(footprint, symbol) Then Return
            Next
        Next
    End Sub
End Class

