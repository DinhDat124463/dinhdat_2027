Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Tập trung hình học gối, đầu neo, tách thép tại gối và gối đổ bê tông; chia nhóm bằng Region, không sở hữu model thiết kế.</summary>
Module molRender_Support
    ''' <summary>Chênh cao tối đa để giữ thép liên tục qua gối thường, đơn vị mm.</summary>
    Private Const MAX_CONTINUOUS_REBAR_LEVEL_DIFFERENCE As Decimal = 50

#Region "Helper"

#Region "01 - Hinh hoc goi"

    ''' <summary>
    ''' Dựng gối theo loại, xác định giới hạn từ dầm lân cận và cho chân cột dầm móng dừng đúng tại đáy dầm.
    ''' </summary>
    Sub RCB_Render_Ex_Support(Po As cSTR_Point)
        Dim CurrentX As Decimal = Po.X
        For i = 0 To SYS_ConfigBeam.List_Support.Count - 1
            Dim Support = SYS_ConfigBeam.List_Support(i)
            Dim bottom As Decimal
            Dim top As Decimal
            RCB_Render_Ex_Get_Support_Vertical_Limits(i, bottom, top)
            Dim columnBottom As Decimal = If(SYS_ConfigBeam.IsFoundationBeam, bottom, bottom - 250)
            Select Case Support.type
                Case ENUM_BeamSupportType.COLUMN, ENUM_BeamSupportType.WALL, ENUM_BeamSupportType.CONCRETE_SUPPORT
                    RCB_Render_Ex_Support_Column(New cSTR_Point(CurrentX, Po.Y), Support, columnBottom, top + 250)
                Case ENUM_BeamSupportType.COLUMN_TOP
                    RCB_Render_Ex_Support_Column(New cSTR_Point(CurrentX, Po.Y), Support, columnBottom, top, True)
                Case ENUM_BeamSupportType.END_BEARING
                    RCB_Render_Ex_Support_End_Bearing(CurrentX, Support, i, bottom, top)
                Case ENUM_BeamSupportType.CONSOLE, ENUM_BeamSupportType.BEAM
                    RCB_Render_Ex_Support_Console(New cSTR_Point(CurrentX, Po.Y), Support, top, i)
                Case ENUM_BeamSupportType.FREE, ENUM_BeamSupportType.NONE
                    RCB_Render_Ex_Support_Free(New cSTR_Point(CurrentX, Po.Y), Support, bottom, top)
            End Select

            If i < SYS_ConfigBeam.List_Beam.Count Then
                Dim Beam = SYS_ConfigBeam.List_Beam(i)
                CurrentX += Beam.Length
            End If
        Next
    End Sub

    ''' <summary>
    ''' Cắt nét cột qua thân dầm; với dầm móng chỉ giữ phần cột phía trên và loại bỏ toàn bộ chân cột bên dưới.
    ''' </summary>
    Friend Sub RCB_Render_Ex_Trim_Column_And_Beam()
        Dim List_ColumnLines As List(Of cSTR_DrawingLine) = Data_Object.OfType(Of cSTR_DrawingLine).Where(Function(x) x.indentify_data IsNot Nothing AndAlso x.indentify_data.object_type = ENUM_ElementType.Column).ToList()
        For Each ColumnLine As cSTR_DrawingLine In List_ColumnLines.ToList()
            For i As Integer = 1 To SYS_ConfigBeam.SoNhip
                Dim regionId As Integer = i
                Dim xList_Segment_Top = List_Segment_Top.Where(Function(x) x.region_id = regionId).ToList
                Dim xList_Segment_Bottom = List_Segment_Bottom.Where(Function(x) x.region_id = regionId).ToList
                Dim TopLine As New cSTR_Line(xList_Segment_Top.First.StartPoint, xList_Segment_Top.Last.EndPoint)
                Dim BottomLine As New cSTR_Line(xList_Segment_Bottom.First.StartPoint, xList_Segment_Bottom.Last.EndPoint)
                Dim PointTop As cSTR_Point = Return_Giao_Diem_Hai_Doan_Thang(ColumnLine.Get_Line, TopLine)
                Dim PointBottom As cSTR_Point = Return_Giao_Diem_Hai_Doan_Thang(ColumnLine.Get_Line, BottomLine)
                If PointTop Is Nothing OrElse PointBottom Is Nothing Then
                    Continue For
                End If
                If Not Check_Point_In_Line(PointTop, ColumnLine.Get_Line) Then
                    Continue For
                End If
                If Not Check_Point_In_Line(PointBottom, ColumnLine.Get_Line) Then
                    Continue For
                End If
                If Not Check_Point_In_Line(PointTop, TopLine) Then
                    Continue For
                End If
                If Not Check_Point_In_Line(PointBottom, BottomLine) Then
                    Continue For
                End If
                If Return_Khoang_Cach(ColumnLine.start_point, PointBottom) < Return_Khoang_Cach(ColumnLine.start_point, PointTop) Then
                    Trao_Doi_Gia_Tri(PointTop, PointBottom)
                End If
                Data_Object.Remove(ColumnLine)
                If Not SYS_ConfigBeam.IsFoundationBeam AndAlso Not ColumnLine.start_point.Check_Equals(PointTop) Then
                    Dim upperColumnLine As New cSTR_DrawingLine()
                    upperColumnLine.start_point = ColumnLine.start_point
                    upperColumnLine.end_point = PointTop
                    upperColumnLine.layer = ENUM_DrawingObjectLayer.BORDER
                    upperColumnLine.indentify_data = ColumnLine.indentify_data
                    Data_Object.Add(upperColumnLine)
                End If
                If Not ColumnLine.end_point.Check_Equals(PointBottom) Then
                    Dim lowerColumnLine As New cSTR_DrawingLine()
                    lowerColumnLine.start_point = PointBottom
                    lowerColumnLine.end_point = ColumnLine.end_point
                    lowerColumnLine.layer = ENUM_DrawingObjectLayer.BORDER
                    lowerColumnLine.indentify_data = ColumnLine.indentify_data
                    Data_Object.Add(lowerColumnLine)
                End If
                Exit For
            Next
        Next
    End Sub

    ''' <summary>
    ''' Vẽ hình cột và đa giác gối; gối đổ bê tông thêm hatch BTLOT, các loại cột khác giữ nguyên.
    ''' </summary>
    Sub RCB_Render_Ex_Support_Column(Po As cSTR_Point, Support As cSTR_RCB_SUPPORT, Bottom As Decimal, Top As Decimal, Optional roofColumn As Boolean = False)
        Dim LeftTop As New cSTR_Point(Po.X - Support.section.Dx, Po.Y + Top)
        Dim LeftBottom As New cSTR_Point(Po.X - Support.section.Dx, Po.Y + Bottom)

        Dim RightTop As New cSTR_Point(Po.X - Support.section.Dx + Support.section.B, Po.Y + Top)
        Dim RightBottom As New cSTR_Point(Po.X - Support.section.Dx + Support.section.B, Po.Y + Bottom)

        Dim ColumnIdentify As New cSTR_DrawingObject_IndentifyData()
        ColumnIdentify.object_id = RCB_Render_Ex_Get_Next_Object_ID()
        ColumnIdentify.object_type = ENUM_ElementType.Column

        Dim xLine_Left As New cSTR_DrawingLine
        xLine_Left.start_point = LeftBottom
        xLine_Left.end_point = LeftTop
        xLine_Left.layer = ENUM_DrawingObjectLayer.BORDER
        xLine_Left.indentify_data = ColumnIdentify
        Data_Object.Add(xLine_Left)

        Dim xLine_Right As New cSTR_DrawingLine
        xLine_Right.start_point = RightBottom
        xLine_Right.end_point = RightTop
        xLine_Right.layer = ENUM_DrawingObjectLayer.BORDER
        xLine_Right.indentify_data = ColumnIdentify
        Data_Object.Add(xLine_Right)

        If roofColumn Then
            Data_Object.Add_Line(LeftTop.X, LeftTop.Y, RightTop.X, RightTop.Y, ENUM_DrawingObjectLayer.BORDER)
        Else
            Data_Object.Add_BreakLine(LeftTop, RightTop, SYS_Config_Settings.DrawScale)
        End If
        If Not SYS_ConfigBeam.IsFoundationBeam Then
            Data_Object.Add_BreakLine(LeftBottom, RightBottom, SYS_Config_Settings.DrawScale)
        End If

        Dim Region As New List(Of cSTR_Point)
        Region.Add(LeftBottom)
        Region.Add(LeftTop)
        Region.Add(RightTop)
        Region.Add(RightBottom)
        Region.Add(LeftBottom)
        List_Region_Support.Add(Region)
        'Vùng nền chỉ dành cho palette preview; bản vẽ CAD vẫn dùng nét cột/gối nguồn.
        Dim previewRegion As New cSTR_DrawingPolygon With {
            .points = Region, .layer = ENUM_DrawingObjectLayer.COLUMN,
            .fill_brush = ENUM_Color.None, .stroke_color = ENUM_Color.None,
            .suppress_stroke = True, .indentify_data = ColumnIdentify,
            .is_NotForCAD = True, .is_ForSelectObject = False, .order_id = -2}
        Data_Object.Add(previewRegion)
        If Support.type = ENUM_BeamSupportType.CONCRETE_SUPPORT Then
            Dim hatch = Data_Object.Add_Hatch(Region, ENUM_HatchName.BTLOT, ENUM_DrawingObjectLayer.HATCH, SYS_Config_Settings.DrawScale)
            hatch.fill_brush = ENUM_Color.LightYellow
            hatch.opacity = 0.22
            hatch.order_id = -1
            hatch.xdata = "RCB_CONCRETE_SUPPORT_" & Support.id.ToString(Globalization.CultureInfo.InvariantCulture)
            hatch.indentify_data = ColumnIdentify
            hatch.is_ForSelectObject = True
        End If
    End Sub

    ''' <summary>
    ''' Trả cao độ nhỏ nhất/lớn nhất của các điểm biên dầm tiếp giáp gối qua ByRef để dựng gối đúng cao độ hai phía.
    ''' </summary>
    Private Sub RCB_Render_Ex_Get_Support_Vertical_Limits(supportIndex As Integer, ByRef bottom As Decimal, ByRef top As Decimal)
        Dim points As New List(Of cSTR_Point)()
        If supportIndex > 0 Then
            Dim spanId = SYS_ConfigBeam.List_Beam(supportIndex - 1).id
            points.Add(List_Segment_Top.Last(Function(segment) segment.region_id = spanId).EndPoint)
            points.Add(List_Segment_Bottom.Last(Function(segment) segment.region_id = spanId).EndPoint)
        End If
        If supportIndex < List_Region_Beam.Count Then
            Dim spanId = SYS_ConfigBeam.List_Beam(supportIndex).id
            points.Add(List_Segment_Top.First(Function(segment) segment.region_id = spanId).StartPoint)
            points.Add(List_Segment_Bottom.First(Function(segment) segment.region_id = spanId).StartPoint)
        End If
        bottom = points.Min(Function(point) point.Y)
        top = points.Max(Function(point) point.Y)
    End Sub

    ''' <summary>
    ''' Dựng khối kê dưới đáy thực và nét đứng bê tông tại mép ngoài đầu dầm.
    ''' </summary>
    Private Sub RCB_Render_Ex_Support_End_Bearing(axisX As Decimal, support As cSTR_RCB_SUPPORT, supportIndex As Integer, beamBottom As Decimal, beamTop As Decimal)
        Dim spanIndex As Integer = 0
        If supportIndex > 0 Then
            spanIndex = SYS_ConfigBeam.List_Beam.Count - 1
        End If
        Dim spanId As Integer = SYS_ConfigBeam.List_Beam(spanIndex).id
        Dim left As Decimal = axisX - support.section.Dx
        Dim right As Decimal = left + support.section.B
        Dim region As New List(Of cSTR_Point)()
        For Each segment In List_Segment_Bottom.Where(Function(item) item.region_id = spanId)
            Dim startX As Decimal = Math.Max(left, segment.StartPoint.X)
            Dim endX As Decimal = Math.Min(right, segment.EndPoint.X)
            If endX <= startX Then
                Continue For
            End If
            Dim line As New cSTR_Line(segment.StartPoint, segment.EndPoint)
            region.Add(New cSTR_Point(startX, line.Get_Y_by_X(startX)))
            region.Add(New cSTR_Point(endX, line.Get_Y_by_X(endX)))
        Next
        If region.Count < 2 Then
            Throw New InvalidOperationException("Không xác định được mặt kê dưới đầu dầm.")
        End If
        Dim bottomY As Decimal = region.Min(Function(point) point.Y) - support.section.H
        region.Add(New cSTR_Point(right, bottomY))
        region.Add(New cSTR_Point(left, bottomY))
        region.Add(New cSTR_Point(region(0).X, region(0).Y))
        List_Region_Support.Add(region)
        Dim outline = Data_Object.Add_Polyline(region, ENUM_DrawingObjectLayer.BORDER)
        outline.xdata = "RCB_END_BEARING_" & support.id.ToString(Globalization.CultureInfo.InvariantCulture)
        Dim outerX As Decimal = left
        If supportIndex > 0 Then outerX = right
        Dim endFace = Data_Object.Add_Line(outerX, beamTop, outerX, beamBottom, ENUM_DrawingObjectLayer.BORDER, outline.xdata)
        endFace.is_ForSelectObject = False
        Dim hatch = Data_Object.Add_Hatch(region, ENUM_HatchName.BTLOT, ENUM_DrawingObjectLayer.HATCH, SYS_Config_Settings.DrawScale)
        hatch.fill_brush = ENUM_Color.LightYellow
        hatch.opacity = 0.22D
        hatch.order_id = -1
        hatch.xdata = outline.xdata
    End Sub

    ''' <summary>
    ''' Lưu vùng gối console/dầm theo kích thước và độ lệch, rồi dựng nét ngoài nối với biên dầm trái/phải, giữ hở tại phần dầm tiếp giáp.
    ''' </summary>
    Private Sub RCB_Render_Ex_Support_Console(origin As cSTR_Point, support As cSTR_RCB_SUPPORT, beamTop As Decimal, supportIndex As Integer)
        Dim leftX = origin.X - support.section.Dx
        Dim rightX = leftX + support.section.B
        Dim topY = beamTop + support.section.Dy
        Dim bottomY = topY - support.section.H
        Dim leftBeamTop As cSTR_Point = Nothing
        Dim leftBeamBottom As cSTR_Point = Nothing
        Dim rightBeamTop As cSTR_Point = Nothing
        Dim rightBeamBottom As cSTR_Point = Nothing
        If supportIndex > 0 Then
            Dim spanId = SYS_ConfigBeam.List_Beam(supportIndex - 1).id
            leftBeamTop = List_Segment_Top.Last(Function(segment) segment.region_id = spanId).EndPoint
            leftBeamBottom = List_Segment_Bottom.Last(Function(segment) segment.region_id = spanId).EndPoint
        End If
        If supportIndex < SYS_ConfigBeam.List_Beam.Count Then
            Dim spanId = SYS_ConfigBeam.List_Beam(supportIndex).id
            rightBeamTop = List_Segment_Top.First(Function(segment) segment.region_id = spanId).StartPoint
            rightBeamBottom = List_Segment_Bottom.First(Function(segment) segment.region_id = spanId).StartPoint
        End If
        Dim points As New List(Of cSTR_Point)()
        points.Add(New cSTR_Point(leftX, topY))
        points.Add(New cSTR_Point(leftX, bottomY))
        points.Add(New cSTR_Point(rightX, bottomY))
        points.Add(New cSTR_Point(rightX, topY))
        points.Add(points(0))
        Dim region As New List(Of cSTR_Point)(points)
        List_Region_Support.Add(region)
        Dim outline As New List(Of cSTR_Point)()
        If leftBeamTop Is Nothing Then
            outline.Add(rightBeamTop)
            outline.Add(New cSTR_Point(rightX, topY))
            outline.Add(New cSTR_Point(leftX, topY))
            outline.Add(New cSTR_Point(leftX, bottomY))
            outline.Add(New cSTR_Point(rightX, bottomY))
            outline.Add(rightBeamBottom)
            Data_Object.Add_Polyline(outline, ENUM_DrawingObjectLayer.BORDER)
        ElseIf rightBeamTop Is Nothing Then
            outline.Add(leftBeamTop)
            outline.Add(New cSTR_Point(leftX, topY))
            outline.Add(New cSTR_Point(rightX, topY))
            outline.Add(New cSTR_Point(rightX, bottomY))
            outline.Add(New cSTR_Point(leftX, bottomY))
            outline.Add(leftBeamBottom)
            Data_Object.Add_Polyline(outline, ENUM_DrawingObjectLayer.BORDER)
        Else
            outline.Add(leftBeamTop)
            outline.Add(New cSTR_Point(leftX, topY))
            outline.Add(New cSTR_Point(rightX, topY))
            outline.Add(rightBeamTop)
            Data_Object.Add_Polyline(outline, ENUM_DrawingObjectLayer.BORDER)
            outline = New List(Of cSTR_Point)()
            outline.Add(leftBeamBottom)
            outline.Add(New cSTR_Point(leftX, bottomY))
            outline.Add(New cSTR_Point(rightX, bottomY))
            outline.Add(rightBeamBottom)
            Data_Object.Add_Polyline(outline, ENUM_DrawingObjectLayer.BORDER)
        End If
    End Sub

    ''' <summary>
    ''' Lưu vùng đầu tự do hoặc gối NONE theo kích thước; chỉ thêm nét đứng tại trục nếu loại gối là FREE.
    ''' </summary>
    Private Sub RCB_Render_Ex_Support_Free(origin As cSTR_Point, support As cSTR_RCB_SUPPORT, bottom As Decimal, top As Decimal)
        Dim left = origin.X - support.section.Dx
        Dim right = left + support.section.B
        Dim region = Convert_REC_to_Point_List(left, bottom, right, top, True)
        List_Region_Support.Add(region)
        If support.type = ENUM_BeamSupportType.FREE Then
            Data_Object.Add_Line(origin.X, bottom, origin.X, top, ENUM_DrawingObjectLayer.BORDER)
        End If
    End Sub

#End Region

#Region "02 - Truc va kich thuoc goi"

    ''' <summary>
    ''' Dựng chuỗi mép trái - tim - mép phải, chừa khe đầu gióng bốn lần tỷ lệ dưới mốc đáy và giữ hàng DIM, giá trị.
    ''' </summary>
    ''' <param name="commonBottomY">Cao độ đáy chung theo mm của dầm gốc. Nothing dùng đáy từng gối cho nguồn chia.</param>
    Friend Sub RCB_Render_Ex_Support_Dimensions(originY As Decimal, dimensionFoot As Decimal, commonBottomY As Decimal?)
        If SYS_Config_Settings IsNot Nothing AndAlso SYS_Config_Settings.Misc IsNot Nothing AndAlso Not SYS_Config_Settings.Misc.ShowSupportDimensions Then
            Return
        End If
        Dim axisX As Decimal = 0D
        For supportIndex As Integer = 0 To SYS_ConfigBeam.List_Support.Count - 1
            Dim support As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(supportIndex)
            If support IsNot Nothing AndAlso support.section IsNot Nothing AndAlso support.section.B > 0 AndAlso support.type <> ENUM_BeamSupportType.FREE AndAlso support.type <> ENUM_BeamSupportType.NONE Then
                Dim leftX As Decimal = axisX - support.section.Dx
                Dim rightX As Decimal = leftX + support.section.B
                Dim firstX As Decimal = Math.Min(leftX, axisX)
                Dim lastX As Decimal = Math.Max(rightX, axisX)
                Dim middleX As Decimal = Math.Max(leftX, Math.Min(axisX, rightX))
                Dim hasBearingStirrupDimension As Boolean = False
                If supportIndex = 0 Then
                    Dim span As cSTR_RCB_BEAM = SYS_ConfigBeam.List_Beam(0)
                    Dim stations As List(Of Decimal) = Nothing
                    If span.StirrupSettings IsNot Nothing AndAlso span.StirrupSettings.Enabled AndAlso Not span.StirrupSettings.UseCustomZones Then
                        hasBearingStirrupDimension = clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(SYS_ConfigBeam, 0, stations)
                    End If
                End If
                If Not hasBearingStirrupDimension Then
                    If supportIndex >= List_Region_Support.Count OrElse List_Region_Support(supportIndex).Count = 0 Then Throw New InvalidOperationException("Thiếu vùng gối thực để đặt điểm đo DIM.")
                    Dim bottomY As Decimal
                    If commonBottomY.HasValue Then
                        bottomY = commonBottomY.Value
                    Else
                        bottomY = List_Region_Support(supportIndex).Min(Function(point) point.Y)
                    End If
                    Dim leftDimension = RCB_Render_Ex_Add_Dimension_X(firstX, middleX, originY, dimensionFoot, "RCB_DIM_SUPPORT")
                    Dim rightDimension = RCB_Render_Ex_Add_Dimension_X(middleX, lastX, originY, dimensionFoot, "RCB_DIM_SUPPORT")
                    If leftDimension IsNot Nothing Then clsRCB_DimensionLayout.Set_Lower_Origin(leftDimension, CDbl(bottomY))
                    If rightDimension IsNot Nothing Then clsRCB_DimensionLayout.Set_Lower_Origin(rightDimension, CDbl(bottomY))
                End If
            End If
            If supportIndex < SYS_ConfigBeam.List_Beam.Count Then
                axisX += SYS_ConfigBeam.List_Beam(supportIndex).Length
            End If
        Next
    End Sub

    ''' <summary>
    ''' Sau khi có đủ DIM/ghi chú, dùng lõi chung đặt vòng/tên trục dưới sát phần chiếm chỗ thật và chừa khe giấy nhỏ.
    ''' Thay riêng bản sao primitive trục đúng thứ tự; đuôi trục dừng trước vòng, giữ đầu trên, metadata và toàn bộ hình học dầm/thép.
    ''' </summary>
    Friend Sub RCB_Render_Ex_Axis_Ex_Place_Bottom_Names()
        Dim axes As New KCS_DrawingObjectData()
        For Each item In Data_Object
            If clsRCB_AxisLayout.Is_Axis_Object(item) Then axes.Add(item)
        Next
        Dim placed As KCS_DrawingObjectData = Nothing
        Dim msg_error As New List(Of String)()
        Dim scale = Math.Max(1, SYS_Config_Settings.DrawScale)
        If Not clsRCB_AxisLayout.Try_Place(axes, Data_Object, scale, placed, msg_error) Then
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        Dim axisIndex As Integer = 0
        For index As Integer = 0 To Data_Object.Count - 1
            If Not clsRCB_AxisLayout.Is_Axis_Object(Data_Object(index)) Then Continue For
            Data_Object(index) = placed(axisIndex)
            axisIndex += 1
        Next
    End Sub

    ''' <summary>
    ''' Dựng kích thước tổng từng nhịp giữa hai tim trục liên tiếp ở tầng dưới cùng của chuỗi kích thước.
    ''' </summary>
    Friend Sub RCB_Render_Ex_Axis_Dimensions(originY As Decimal, dimensionFoot As Decimal)
        Dim axisX As Decimal = 0D
        For Each span As cSTR_RCB_BEAM In SYS_ConfigBeam.List_Beam
            Dim nextAxisX As Decimal = axisX + span.Length
            RCB_Render_Ex_Add_Dimension_X(axisX, nextAxisX, originY, dimensionFoot, "RCB_DIM_AXIS")
            axisX = nextAxisX
        Next
    End Sub

    ''' <summary>
    ''' Thêm trục tại các gối theo chiều dài tích lũy của nhịp và biên dầm; ID trục nằm phía trên, tên trục đã khai báo nằm phía dưới.
    ''' </summary>
    Sub RCB_Render_Ex_Axis(Po As cSTR_Point)
        Dim CurrentX As Decimal = Po.X
        Dim minimumY = List_Region_Beam.SelectMany(Function(region) region).Min(Function(point) point.Y)
        Dim maximumY = List_Region_Beam.SelectMany(Function(region) region).Max(Function(point) point.Y)
        Dim MaxBeamHeight = maximumY - minimumY
        For i = 0 To SYS_ConfigBeam.List_Support.Count - 1
            Dim AxisId As String = (i + 1).ToString()
            Dim AxisName As String = String.Empty
            If SYS_ConfigBeam.LabelAxit IsNot Nothing AndAlso i < SYS_ConfigBeam.LabelAxit.Count Then
                AxisName = If(SYS_ConfigBeam.LabelAxit(i), String.Empty).Trim()
            End If
            Dim onlyNamedAxes As Boolean = SYS_Config_Settings IsNot Nothing AndAlso SYS_Config_Settings.Misc IsNot Nothing AndAlso SYS_Config_Settings.Misc.OnlyShowNamedAxes
            If Not onlyNamedAxes OrElse Not String.IsNullOrWhiteSpace(AxisName) Then
                RCB_Render_Ex_Add_Axis(New cSTR_Point(CurrentX, minimumY), AxisId, AxisName, MaxBeamHeight, i)
            End If
            If i < SYS_ConfigBeam.List_Beam.Count Then
                CurrentX += SYS_ConfigBeam.List_Beam(i).Length
            End If
        Next
    End Sub

    ''' <summary>
    ''' Thêm đường trục, hai vòng tròn và hai nhãn vào Data_Object; giữ vòng tròn dưới thấp hơn toàn bộ chuỗi kích thước và cộng chiều dày lót dương cho dầm móng, không dịch trục trên; gắn metadata Truc để DrawingVisual nhận biết trục được chọn.
    ''' </summary>
    Sub RCB_Render_Ex_Add_Axis(Po As cSTR_Point, axisId As String, axisName As String, H_Dam As Decimal, axisIndex As Integer)
        Dim X1 As Decimal = Po.X
        Dim bottomOffset As Decimal = Math.Max(H_Dam, 8.5D * TextHeight_MID)
        Dim Y1 As Decimal = Po.Y - bottomOffset
        If SYS_ConfigBeam.IsFoundationBeam Then
            Y1 -= Math.Max(0, kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_LotMong_T1)
        End If
        Dim X2 As Decimal = Po.X
        Dim Y2 As Decimal = Po.Y + H_Dam + 500
        Dim identity As New cSTR_DrawingObject_IndentifyData()
        identity.object_id = axisIndex + 1
        identity.object_part_id = axisIndex
        identity.object_type = ENUM_ElementType.Truc
        identity.order_id = 3000000
        Dim bottomCircle = Data_Object.Add_Circle(X1, Y1, TextHeight_MID, ENUM_DrawingObjectLayer.AXIS_CIRCLE)
        Dim topCircle = Data_Object.Add_Circle(X1, Y2, TextHeight_MID, ENUM_DrawingObjectLayer.AXIS_CIRCLE)
        Dim axisLine = Data_Object.Add_Line(X1, Y1, X1, Y2, ENUM_DrawingObjectLayer.AXIS, "RCB_AXIS_" & axisIndex.ToString(), identity)
        Dim nameText = Data_Object.Add_Text(New cSTR_Point(X1, Y1), axisName, TextHeight_MID, 0, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.AXIS_LABEL)
        Dim idText = Data_Object.Add_Text(New cSTR_Point(X1, Y2), axisId, TextHeight_MID, 0, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.AXIS_LABEL)
        For Each drawingObject As cSTR_DrawingObject In New cSTR_DrawingObject() {bottomCircle, topCircle, axisLine, nameText, idText}
            drawingObject.indentify_data = identity
            drawingObject.is_ForSelectObject = True
            drawingObject.order_id = identity.order_id
            drawingObject.xdata = "RCB_AXIS_" & axisIndex.ToString()
        Next
    End Sub

#End Region

#Region "03 - Dau thep tai goi va nut tram"

    ''' <summary>
    ''' Tạo các điểm đầu thép trên theo kiểu đầu thanh, chiều dài gia cường và neo thủ công hoặc quy tắc neo; trả rỗng khi thanh không phủ vùng dầm.
    ''' </summary>
    Function RCB_Render_Ex_Rebar_Top_Type_Start(xobject As cSTR_Beam_Bar_Info, xList_Region As List(Of List(Of cSTR_Point)), xList_Region_Beam As List(Of List(Of cSTR_Point))) As List(Of cSTR_Point)
        Dim xList As New List(Of cSTR_Point)
        Dim BeamRegion_List = RCB_Render_Ex_Get_Beam_Region_List(xobject, xList_Region_Beam)
        If BeamRegion_List.Count = 0 Then
            Return xList
        End If
        Dim xSupport_Point As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(xobject.SNode.ID)
        Dim B As Decimal = xSupport_Point.section.B


        Dim Y_Max As Decimal
        Dim Y_Min As Decimal
        RCB_Render_Ex_Legacy_Beam_Limits(xobject, True, Y_Min, Y_Max)
        Dim H_Beam As Decimal = Y_Max - Y_Min

        If RCB_Render_Ex_Anchor_Should_Use(xobject, True) Then
            Return RCB_Render_Ex_Anchor_Create_Endpoint(xobject, True, True, Y_Min, Y_Max)
        End If

        Select Case xobject.SNode.Type
            Case ENUM_TYPE_STARTEND.Kieu1
                Dim xMin As Decimal = RCB_Render_Ex_Return_X_by_Point(xobject.SNode.ID, xList_Region(xobject.SNode.ID), ENUM_GIAODIEM.GIAODIEM_Left)
                Dim L1 As Decimal = xobject.Return_ChieuDaiThepGiaCuong(xMin, BeamRegion_List)
                If xobject.SNode.ID = 0 AndAlso xMin - L1 < xMin Then
                    L1 = 0
                End If
                If xobject.SNode.AnchorByManual Then
                    L1 = xobject.SNode.L1_User
                End If
                If xobject.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                    xList.Add(New cSTR_Point(xMin - L1 + SYS_L_Cheo, Y_Max - SYS_H_Cheo))
                End If
                xList.Add(New cSTR_Point(xMin - L1, Y_Max))
            Case ENUM_TYPE_STARTEND.Kieu2
                Dim xMin As Decimal = RCB_Render_Ex_Return_X_by_Point(xobject.SNode.ID, xList_Region(xobject.SNode.ID), ENUM_GIAODIEM.GIAODIEM_Right)
                Dim L1 As Decimal = 0
                Dim L2 As Decimal = 0
                Select Case SYS_Config_Settings.Type
                    Case ENUM_CHIEUDAINEO.BeamHeight
                        If xobject.SNode.ID <> 0 AndAlso xobject.SNode.ID <> xList_Region.Count - 1 Then
                            L1 = B + H_Beam
                            L2 = 0
                        Else
                            L1 = B
                            L2 = H_Beam
                        End If
                    Case ENUM_CHIEUDAINEO.DiameterMultiple
                        Dim Lneo As Decimal = SYS_Config_Settings.Return_LNeo(xobject.Info.Fi)
                        If Lneo >= L1 Then
                            L1 = Lneo
                        End If
                        If L1 >= B Then
                            L1 = B
                        End If
                        L2 = Lneo - L1
                        If L2 <= 0 Then
                            L2 = 0
                        End If
                        If xobject.SNode.ID <> 0 AndAlso xobject.SNode.ID <> xList_Region.Count - 1 Then
                            L1 += L2
                            L2 = 0
                        End If
                End Select

                If xobject.SNode.AnchorByManual Then
                    L1 = xobject.SNode.L1_User
                    L2 = xobject.SNode.L2_User
                End If

                If xobject.SNode.ID <> 0 AndAlso xobject.SNode.ID <> xList_Region.Count - 1 Then
                    If xobject.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                        xList.Add(New cSTR_Point(xMin - L1 + SYS_L_Cheo, Y_Max - SYS_H_Cheo))
                    End If
                End If
                xList.Add(New cSTR_Point(xMin - L1, Y_Max - L2))
                If xobject.SNode.ID = 0 Then
                    xList.Add(New cSTR_Point(xMin - L1, Y_Max))
                End If
            Case ENUM_TYPE_STARTEND.Kieu3
                Dim xMin As Decimal = RCB_Render_Ex_Return_X_by_Point(xobject.SNode.ID, xList_Region(xobject.SNode.ID), ENUM_GIAODIEM.GIAODIEM_Right)
                Dim L1 As Decimal = xobject.Return_ChieuDaiThepGiaCuong(xMin, BeamRegion_List)
                If xobject.SNode.AnchorByManual Then
                    L1 = xobject.SNode.L1_User
                End If
                If xobject.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                    xList.Add(New cSTR_Point(xMin + L1 + SYS_L_Cheo, Y_Max - SYS_H_Cheo))
                End If
                xList.Add(New cSTR_Point(xMin + L1, Y_Max))
        End Select
        Return xList
    End Function

    ''' <summary>
    ''' Tạo các điểm cuối thép trên theo kiểu đầu thanh và kích thước gối, ưu tiên neo theo quy tắc hoặc chiều dài do người dùng đặt.
    ''' </summary>
    Function RCB_Render_Ex_Rebar_Top_Type_End(xobject As cSTR_Beam_Bar_Info, xList_Region As List(Of List(Of cSTR_Point)), xList_Region_Beam As List(Of List(Of cSTR_Point))) As List(Of cSTR_Point)
        Dim xList As New List(Of cSTR_Point)
        Dim xMin As Decimal = RCB_Render_Ex_Return_X_by_Point(xobject.ENode.ID, xList_Region(xobject.ENode.ID), ENUM_GIAODIEM.GIAODIEM_Left)

        Dim Y_Max As Decimal
        Dim Y_Min As Decimal
        RCB_Render_Ex_Legacy_Beam_Limits(xobject, False, Y_Min, Y_Max)
        Dim H_Beam As Decimal = Y_Max - Y_Min

        Dim xSupport_Point As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(xobject.ENode.ID)
        Dim B As Decimal = xSupport_Point.section.B

        If RCB_Render_Ex_Anchor_Should_Use(xobject, False) Then
            Return RCB_Render_Ex_Anchor_Create_Endpoint(xobject, False, True, Y_Min, Y_Max)
        End If

        Select Case xobject.ENode.Type
            Case ENUM_TYPE_STARTEND.Kieu1
                Dim xMax As Decimal = RCB_Render_Ex_Return_X_by_Point(xobject.ENode.ID, xList_Region(xobject.ENode.ID), ENUM_GIAODIEM.GIAODIEM_Right)
                Dim L1 As Decimal = xobject.Return_ChieuDaiThepGiaCuong(xMin, xList_Region_Beam)
                If xobject.ENode.ID >= xList_Region_Beam.Count Then
                    If xMax + L1 > xMax Then
                        L1 = 0
                    End If
                End If
                If xobject.ENode.AnchorByManual Then
                    L1 = xobject.ENode.L1_User
                End If
                xList.Add(New cSTR_Point(xMax + L1, Y_Max))

                If xobject.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                    xList.Add(New cSTR_Point(xMax + L1 - SYS_L_Cheo, Y_Max - SYS_H_Cheo))
                End If
            Case ENUM_TYPE_STARTEND.Kieu2
                Dim L1 As Decimal = 0
                Dim L2 As Decimal = 0

                Select Case SYS_Config_Settings.Type
                    Case ENUM_CHIEUDAINEO.BeamHeight
                        If xobject.ENode.ID <> 0 And xobject.ENode.ID <> xList_Region.Count - 1 Then
                            L1 = B + H_Beam
                            L2 = 0
                        Else
                            L1 = B
                            L2 = H_Beam
                        End If
                    Case ENUM_CHIEUDAINEO.DiameterMultiple
                        Dim Lneo As Decimal = SYS_Config_Settings.Return_LNeo(xobject.Info.Fi)
                        If Lneo >= L1 Then
                            L1 = Lneo
                        End If
                        If L1 >= B Then
                            L1 = B
                        End If
                        L2 = Lneo - L1
                        If L2 <= 0 Then
                            L2 = 0
                        End If
                        If xobject.ENode.ID <> 0 And xobject.ENode.ID <> xList_Region.Count - 1 Then
                            L1 = L1 + L2
                            L2 = 0
                        End If
                End Select

                If xobject.ENode.AnchorByManual Then
                    L1 = xobject.ENode.L1_User
                    L2 = xobject.ENode.L2_User
                End If

                xList.Add(New cSTR_Point(xMin + L1, Y_Max))
                xList.Add(New cSTR_Point(xMin + L1, Y_Max - L2))

                If xobject.ENode.ID <> 0 And xobject.ENode.ID <> xList_Region.Count - 1 Then
                    If xobject.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                        xList.Add(New cSTR_Point(xMin + L1 - SYS_L_Cheo, Y_Max - L2 - SYS_H_Cheo))
                    End If
                End If
            Case ENUM_TYPE_STARTEND.Kieu3
                Dim L1 As Decimal = xobject.Return_ChieuDaiThepGiaCuong(xMin, xList_Region_Beam)

                If xobject.ENode.AnchorByManual Then
                    L1 = xobject.ENode.L1_User
                End If
                xList.Add(New cSTR_Point(xMin - L1, Y_Max))

                If xobject.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                    xList.Add(New cSTR_Point(xMin - L1 - SYS_L_Cheo, Y_Max - SYS_H_Cheo))
                End If
        End Select

        Return xList
    End Function

    ''' <summary>
    ''' Tạo các điểm đầu thép dưới theo kiểu đầu thanh và chiều dài neo/gia cường, ưu tiên neo theo quy tắc hoặc thông số thủ công.
    ''' </summary>
    Function RCB_Render_Ex_Rebar_Bottom_Type_Start(xobject As cSTR_Beam_Bar_Info, xList_Region As List(Of List(Of cSTR_Point)), xList_Region_Beam As List(Of List(Of cSTR_Point))) As List(Of cSTR_Point)
        Dim xList As New List(Of cSTR_Point)
        Dim BeamRegion_List = RCB_Render_Ex_Get_Beam_Region_List(xobject, xList_Region_Beam)
        If BeamRegion_List.Count = 0 Then
            Return xList
        End If
        Dim xSupport_Point As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(xobject.SNode.ID)
        Dim B As Decimal = xSupport_Point.section.B
        Dim Y_Max As Decimal
        Dim Y_Min As Decimal
        RCB_Render_Ex_Legacy_Beam_Limits(xobject, True, Y_Min, Y_Max)
        Dim H_Beam As Decimal = Y_Max - Y_Min

        If RCB_Render_Ex_Anchor_Should_Use(xobject, True) Then
            Return RCB_Render_Ex_Anchor_Create_Endpoint(xobject, True, False, Y_Min, Y_Max)
        End If

        Select Case xobject.SNode.Type
            Case ENUM_TYPE_STARTEND.Kieu1
                Dim xMin As Decimal = RCB_Render_Ex_Return_X_by_Point(xobject.SNode.ID, xList_Region(xobject.SNode.ID), ENUM_GIAODIEM.GIAODIEM_Left)
                Dim L1 As Decimal = xobject.Return_ChieuDaiThepGiaCuong(xMin, xList_Region_Beam)
                If xobject.SNode.ID = 0 Then
                    If xMin - L1 < xMin Then
                        L1 = 0
                    End If
                End If

                If xobject.SNode.AnchorByManual Then
                    L1 = xobject.SNode.L1_User
                End If

                If xobject.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                    xList.Add(New cSTR_Point(xMin - L1 + SYS_L_Cheo, Y_Min + SYS_H_Cheo))
                End If
                xList.Add(New cSTR_Point(xMin - L1, Y_Min))

            Case ENUM_TYPE_STARTEND.Kieu2
                Dim xMin As Decimal = RCB_Render_Ex_Return_X_by_Point(xobject.SNode.ID, xList_Region(xobject.SNode.ID), ENUM_GIAODIEM.GIAODIEM_Right)
                Dim L1 As Decimal = 0
                Dim L2 As Decimal = 0
                Select Case SYS_Config_Settings.Type
                    Case ENUM_CHIEUDAINEO.BeamHeight
                        If xobject.SNode.ID <> 0 And xobject.SNode.ID <> xList_Region.Count - 1 Then
                            L1 = B + H_Beam
                            L2 = 0
                        Else
                            L1 = B
                            L2 = H_Beam
                        End If
                    Case ENUM_CHIEUDAINEO.DiameterMultiple
                        Dim Lneo As Decimal = SYS_Config_Settings.Return_LNeo(xobject.Info.Fi)
                        If Lneo >= L1 Then
                            L1 = Lneo
                        End If
                        If L1 >= B Then
                            L1 = B
                        End If
                        L2 = Lneo - L1
                        If L2 <= 0 Then
                            L2 = 0
                        End If
                        If xobject.SNode.ID <> 0 And xobject.SNode.ID <> xList_Region.Count - 1 Then
                            L1 = L1 + L2
                            L2 = 0
                        End If
                End Select

                If xobject.SNode.AnchorByManual Then
                    L1 = xobject.SNode.L1_User
                    L2 = xobject.SNode.L2_User
                End If

                If xobject.SNode.ID <> 0 And xobject.SNode.ID <> xList_Region.Count - 1 Then
                    If xobject.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                        xList.Add(New cSTR_Point(xMin - L1 + SYS_L_Cheo, Y_Min + L2 + SYS_H_Cheo))
                    End If
                End If
                If L2 <> 0 Then
                    xList.Add(New cSTR_Point(xMin - L1, Y_Min + L2))
                End If
                xList.Add(New cSTR_Point(xMin - L1, Y_Min))
            Case ENUM_TYPE_STARTEND.Kieu3
                Dim xMin As Decimal = RCB_Render_Ex_Return_X_by_Point(xobject.SNode.ID, xList_Region(xobject.SNode.ID), ENUM_GIAODIEM.GIAODIEM_Right)
                Dim L1 As Decimal = xobject.Return_ChieuDaiThepGiaCuong(xMin, xList_Region_Beam)
                If xobject.SNode.AnchorByManual Then
                    L1 = xobject.SNode.L1_User
                End If

                If xobject.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                    xList.Add(New cSTR_Point(xMin + L1 + SYS_L_Cheo, Y_Min + SYS_H_Cheo))
                End If
                xList.Add(New cSTR_Point(xMin + L1, Y_Min))
        End Select

        Return xList
    End Function

    ''' <summary>
    ''' Tạo các điểm cuối thép dưới theo kiểu đầu thanh, vị trí gối và chiều dài neo/gia cường, kèm điểm móc xiên của thép M khi cần.
    ''' </summary>
    Function RCB_Render_Ex_Rebar_Bottom_Type_End(xobject As cSTR_Beam_Bar_Info, xList_Region As List(Of List(Of cSTR_Point)), xList_Region_Beam As List(Of List(Of cSTR_Point))) As List(Of cSTR_Point)
        Dim xList As New List(Of cSTR_Point)
        Dim xMin As Decimal = RCB_Render_Ex_Return_X_by_Point(xobject.ENode.ID, xList_Region(xobject.ENode.ID), ENUM_GIAODIEM.GIAODIEM_Left)

        Dim Y_Max As Decimal
        Dim Y_Min As Decimal
        RCB_Render_Ex_Legacy_Beam_Limits(xobject, False, Y_Min, Y_Max)
        Dim H_Beam As Decimal = Y_Max - Y_Min

        Dim xSupport_Point As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(xobject.ENode.ID)
        Dim B As Decimal = xSupport_Point.section.B

        If RCB_Render_Ex_Anchor_Should_Use(xobject, False) Then
            Return RCB_Render_Ex_Anchor_Create_Endpoint(xobject, False, False, Y_Min, Y_Max)
        End If

        Select Case xobject.ENode.Type
            Case ENUM_TYPE_STARTEND.Kieu1
                Dim xMax As Decimal = RCB_Render_Ex_Return_X_by_Point(xobject.ENode.ID, xList_Region(xobject.ENode.ID), ENUM_GIAODIEM.GIAODIEM_Right)
                Dim L1 As Decimal = xobject.Return_ChieuDaiThepGiaCuong(xMax, xList_Region_Beam)
                If xobject.ENode.ID >= xList_Region_Beam.Count Then
                    If xMax + L1 > xMax Then
                        L1 = 0
                    End If
                End If
                If xobject.ENode.AnchorByManual Then
                    L1 = xobject.ENode.L1_User
                End If
                xList.Add(New cSTR_Point(xMax + L1, Y_Min))

                If xobject.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                    xList.Add(New cSTR_Point(xMax + L1 - SYS_L_Cheo, Y_Min + SYS_H_Cheo))
                End If
            Case ENUM_TYPE_STARTEND.Kieu2
                Dim L1 As Decimal = 0
                Dim L2 As Decimal = 0
                Select Case SYS_Config_Settings.Type
                    Case ENUM_CHIEUDAINEO.BeamHeight

                        If xobject.ENode.ID <> 0 And xobject.ENode.ID <> xList_Region.Count - 1 Then
                            L1 = B + H_Beam
                            L2 = 0
                        Else
                            L1 = B
                            L2 = H_Beam
                        End If
                    Case ENUM_CHIEUDAINEO.DiameterMultiple
                        Dim Lneo As Decimal = SYS_Config_Settings.Return_LNeo(xobject.Info.Fi)
                        If Lneo >= L1 Then
                            L1 = Lneo
                        End If
                        If L1 >= B Then
                            L1 = B
                        End If
                        L2 = Lneo - L1
                        If L2 <= 0 Then
                            L2 = 0
                        End If
                        If xobject.ENode.ID <> 0 And xobject.ENode.ID <> xList_Region.Count - 1 Then
                            L1 = L1 + L2
                            L2 = 0
                        End If
                End Select

                If xobject.ENode.AnchorByManual Then
                    L1 = xobject.ENode.L1_User
                    L2 = xobject.ENode.L2_User
                End If

                xList.Add(New cSTR_Point(xMin + L1, Y_Min))
                If xobject.ENode.ID = xList_Region.Count - 1 Then
                    xList.Add(New cSTR_Point(xMin + L1, Y_Min + L2))
                End If

                If xobject.ENode.ID <> xList_Region.Count - 1 Then
                    If xobject.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                        xList.Add(New cSTR_Point(xMin + L1 - SYS_L_Cheo, Y_Min + SYS_H_Cheo))
                    End If
                End If
            Case ENUM_TYPE_STARTEND.Kieu3
                xMin = RCB_Render_Ex_Return_X_by_Point(xobject.ENode.ID - 1, xList_Region(xobject.ENode.ID), ENUM_GIAODIEM.GIAODIEM_Left)

                Dim L1 As Decimal = xobject.Return_ChieuDaiThepGiaCuong(xMin, xList_Region_Beam)

                If xobject.ENode.AnchorByManual Then
                    L1 = xobject.ENode.L2_User
                End If
                xMin = RCB_Render_Ex_Return_X_by_Point(xobject.ENode.ID, xList_Region(xobject.ENode.ID), ENUM_GIAODIEM.GIAODIEM_Left)
                xList.Add(New cSTR_Point(xMin - L1, Y_Min))

                If xobject.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                    xList.Add(New cSTR_Point(xMin - L1 - SYS_L_Cheo, Y_Min + SYS_H_Cheo))
                End If
        End Select

        Return xList
    End Function

    ''' <summary>
    ''' Tạo đầu thanh theo breakpoint trạm: tại đầu và cuối toàn tuyến dùng quy tắc neo legacy để lấy chiều dài neo từ thiết lập; breakpoint nội bộ ở chế độ tự động giữ đường chạy thẳng; chế độ thủ công dựng L1/L2.
    ''' </summary>
    Friend Function RCB_Render_Ex_Build_Station_Endpoint(bar As cSTR_Beam_Bar_Info, isStart As Boolean, isTop As Boolean, basePoint As cSTR_Point) As List(Of cSTR_Point)
        Dim node As cSTR_Beam_Bar_Node
        If isStart Then
            node = bar.SNode
        Else
            node = bar.ENode
        End If

        If Not node.IsSpanStation Then
            Return RCB_Render_Ex_Build_Legacy_Endpoint(RCB_Render_Ex_Clone_Legacy_Bar(bar), isStart, isTop)
        End If
        Dim supportIndex As Integer
        If RCB_Render_Ex_Try_Get_Station_Support(node, basePoint.X, supportIndex) Then
            Dim legacyM = RCB_Render_Ex_Build_M_Support_Endpoint(bar, node, supportIndex, isStart, isTop, basePoint)
            If legacyM IsNot Nothing Then Return legacyM
            Dim isFirstBeamEnd As Boolean = isStart AndAlso supportIndex = 0
            Dim isLastBeamEnd As Boolean = Not isStart AndAlso supportIndex = SYS_ConfigBeam.List_Support.Count - 1
            If isFirstBeamEnd OrElse isLastBeamEnd Then
                Dim legacyBar = RCB_Render_Ex_Clone_Legacy_Bar(bar)
                If isStart Then
                    legacyBar.SNode.ID = supportIndex
                Else
                    legacyBar.ENode.ID = supportIndex
                End If
                Return RCB_Render_Ex_Build_Legacy_Endpoint(legacyBar, isStart, isTop)
            End If
        End If
        If node.AnchorByManual Then
            Return RCB_Render_Ex_Build_Manual_Station_Endpoint(node, basePoint, isStart, isTop)
        End If

        Dim points As New List(Of cSTR_Point)
        points.Add(New cSTR_Point(basePoint.X, basePoint.Y))
        Return points
    End Function

    ''' <summary>
    ''' Tạo đường neo tại trạm theo chiều dài ngang L1 và đứng L2 do người dùng nhập, sắp điểm theo phía đầu/cuối và thép trên/dưới.
    ''' </summary>
    Friend Function RCB_Render_Ex_Build_Manual_Station_Endpoint(node As cSTR_Beam_Bar_Node, basePoint As cSTR_Point, isStart As Boolean, isTop As Boolean) As List(Of cSTR_Point)
        Dim horizontalDirection As Decimal = 1
        If isStart Then
            horizontalDirection = -1
        End If
        Dim verticalDirection As Decimal = 1
        If isTop Then
            verticalDirection = -1
        End If

        Dim hookX = basePoint.X + horizontalDirection * node.L1_User
        Dim hookY = basePoint.Y + verticalDirection * node.L2_User
        Dim points As New List(Of cSTR_Point)
        If isStart Then
            RCB_Render_Ex_Append_RebarPoint(points, New cSTR_Point(hookX, hookY))
            RCB_Render_Ex_Append_RebarPoint(points, New cSTR_Point(hookX, basePoint.Y))
            RCB_Render_Ex_Append_RebarPoint(points, New cSTR_Point(basePoint.X, basePoint.Y))
        Else
            RCB_Render_Ex_Append_RebarPoint(points, New cSTR_Point(basePoint.X, basePoint.Y))
            RCB_Render_Ex_Append_RebarPoint(points, New cSTR_Point(hookX, basePoint.Y))
            RCB_Render_Ex_Append_RebarPoint(points, New cSTR_Point(hookX, hookY))
        End If
        Return points
    End Function

    ''' <summary>
    ''' Chọn bộ dựng đầu thép trên/dưới theo kiểu legacy; ở gối FREE/NONE không neo trả điểm biên dầm, còn đầu tự do theo quy tắc được xử lý riêng.
    ''' </summary>
    Friend Function RCB_Render_Ex_Build_Legacy_Endpoint(bar As cSTR_Beam_Bar_Info, isStart As Boolean, isTop As Boolean) As List(Of cSTR_Point)
        Dim node = If(isStart, bar.SNode, bar.ENode)
        Dim support = SYS_ConfigBeam.List_Support(node.ID)
        If bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR AndAlso node.Type = ENUM_TYPE_STARTEND.Kieu2 AndAlso Not node.AnchorByManual Then
            Dim bottom As Decimal
            Dim top As Decimal
            RCB_Render_Ex_Legacy_Beam_Limits(bar, isStart, bottom, top)
            Dim basePoint As New cSTR_Point(0D, If(isTop, top, bottom))
            Dim legacyM = RCB_Render_Ex_Build_M_Support_Endpoint(bar, node, node.ID, isStart, isTop, basePoint)
            If legacyM IsNot Nothing Then Return legacyM
        End If
        If Not node.AnchorByManual AndAlso (support.type = ENUM_BeamSupportType.FREE OrElse support.type = ENUM_BeamSupportType.NONE) Then
            Dim useFreeEndAnchorage As Boolean = support.type = ENUM_BeamSupportType.FREE AndAlso node.Type = ENUM_TYPE_STARTEND.Kieu2
            SYS_Config_Settings.Normalize()
            useFreeEndAnchorage = useFreeEndAnchorage AndAlso SYS_Config_Settings.Anchor.UseRuleBasedAnchorage
            If Not useFreeEndAnchorage Then
                Dim spanIndex = Math.Min(SYS_ConfigBeam.List_Beam.Count - 1, Math.Max(0, If(isStart, node.ID, node.ID - 1)))
                Dim spanId = SYS_ConfigBeam.List_Beam(spanIndex).id
                Dim segments = If(isTop, List_Segment_Top, List_Segment_Bottom).Where(Function(segment) segment.region_id = spanId).ToList()
                Dim endpoint = RCB_Render_Ex_Type1_Recess_Face_Point(segments, isStart)
                Return New List(Of cSTR_Point) From {New cSTR_Point(endpoint.X, endpoint.Y)}
            End If
        End If
        If isTop Then
            If isStart Then
                Return RCB_Render_Ex_Rebar_Top_Type_Start(bar, List_Region_Support, List_Region_Beam)
            End If
            Return RCB_Render_Ex_Rebar_Top_Type_End(bar, List_Region_Support, List_Region_Beam)
        End If
        If isStart Then
            Return RCB_Render_Ex_Rebar_Bottom_Type_Start(bar, List_Region_Support, List_Region_Beam)
        End If
        Return RCB_Render_Ex_Rebar_Bottom_Type_End(bar, List_Region_Support, List_Region_Beam)
    End Function

    ''' <summary>Đầu M kiểu 2 lấy tuyến neo của thanh I cùng phía gối. Nếu thiếu I, neo thẳng theo hệ số gối như RCB_NET.</summary>
    Private Function RCB_Render_Ex_Build_M_Support_Endpoint(bar As cSTR_Beam_Bar_Info, node As cSTR_Beam_Bar_Node, supportIndex As Integer, isStart As Boolean, isTop As Boolean, basePoint As cSTR_Point) As List(Of cSTR_Point)
        If bar.Loc_ID <> ENUM_Beam_Bar_Loc.M_BAR OrElse node.Type <> ENUM_TYPE_STARTEND.Kieu2 OrElse node.AnchorByManual Then Return Nothing
        Dim support = SYS_ConfigBeam.List_Support(supportIndex)
        If support.type = ENUM_BeamSupportType.NONE OrElse support.type = ENUM_BeamSupportType.CONCRETE_SUPPORT Then Return Nothing
        If RCB_Render_Ex_M_End_Has_Level_Transition(supportIndex, isTop) Then Return Nothing

        Dim mainBar = RCB_Render_Ex_Find_M_Main_End(bar, supportIndex, isStart)
        If mainBar IsNot Nothing Then
            Dim mainNode = If(isStart, mainBar.SNode, mainBar.ENode)
            If Not mainNode.IsSpanStation Then Return RCB_Render_Ex_Build_Legacy_Endpoint(mainBar, isStart, isTop)
            Dim mainPoint = RCB_Render_Ex_Resolve_Station_Point(mainNode, isStart, isTop)
            Return RCB_Render_Ex_Build_Station_Endpoint(mainBar, isStart, isTop, mainPoint)
        End If

        Select Case support.type
            Case ENUM_BeamSupportType.COLUMN, ENUM_BeamSupportType.COLUMN_TOP, ENUM_BeamSupportType.WALL, ENUM_BeamSupportType.BEAM
                Dim region = List_Region_Support(supportIndex)
                Dim length = RCB_Render_Ex_Anchor_Get_Required_Length(bar, supportIndex, isTop, includeAdditionalForM:=True)
                Dim endX As Decimal
                If isStart Then
                    endX = region.Max(Function(point) point.X) - length
                Else
                    endX = region.Min(Function(point) point.X) + length
                End If
                Return New List(Of cSTR_Point) From {New cSTR_Point(endX, basePoint.Y)}
        End Select
        Return Nothing
    End Function

    ''' <summary>Tìm thanh chủ đầu tiên cùng lớp và cùng phía gối theo thứ tự thiết kế, như vòng tìm của RCB_NET.</summary>
    Private Function RCB_Render_Ex_Find_M_Main_End(bar As cSTR_Beam_Bar_Info, supportIndex As Integer, isStart As Boolean) As cSTR_Beam_Bar_Info
        For Each candidate In SYS_ConfigBeam.Design
            If candidate Is Nothing OrElse candidate.Layer_ID <> bar.Layer_ID OrElse candidate.Loc_ID <> ENUM_Beam_Bar_Loc.I_BAR Then Continue For
            Dim candidateNode = If(isStart, candidate.SNode, candidate.ENode)
            If RCB_Render_Ex_Anchor_Node_Is_At_Support(candidateNode, supportIndex, False) Then Return candidate
            If candidateNode Is Nothing OrElse Not candidateNode.IsSpanStation Then Continue For
            If candidateNode.SpanIndex < 0 OrElse candidateNode.SpanIndex >= SYS_ConfigBeam.List_Beam.Count Then Continue For
            Dim point = RCB_Render_Ex_Resolve_Station_Point(candidateNode, isStart, candidate.Layer_ID = ENUM_Beam_Bar_Layer.TOP)
            Dim candidateSupport As Integer
            If RCB_Render_Ex_Try_Get_Station_Support(candidateNode, point.X, candidateSupport) AndAlso candidateSupport = supportIndex Then Return candidate
        Next
        Return Nothing
    End Function

    ''' <summary>Trả thanh chủ tương ứng ở đầu M kiểu 2, gồm nút theo gối và trạm đúng mép gối.</summary>
    Friend Function RCB_Render_Ex_Get_M_Main_End(bar As cSTR_Beam_Bar_Info, isStart As Boolean) As cSTR_Beam_Bar_Info
        If bar.Loc_ID <> ENUM_Beam_Bar_Loc.M_BAR Then Return Nothing
        Dim node = If(isStart, bar.SNode, bar.ENode)
        If node.Type <> ENUM_TYPE_STARTEND.Kieu2 OrElse node.AnchorByManual Then Return Nothing
        Dim supportIndex As Integer = node.ID
        If node.IsSpanStation Then
            Dim point = RCB_Render_Ex_Resolve_Station_Point(node, isStart, bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP)
            If Not RCB_Render_Ex_Try_Get_Station_Support(node, point.X, supportIndex) Then Return Nothing
        End If
        If supportIndex < 0 OrElse supportIndex >= SYS_ConfigBeam.List_Support.Count Then Return Nothing
        Dim supportType = SYS_ConfigBeam.List_Support(supportIndex).type
        If supportType = ENUM_BeamSupportType.NONE OrElse supportType = ENUM_BeamSupportType.CONCRETE_SUPPORT Then Return Nothing
        If RCB_Render_Ex_M_End_Has_Level_Transition(supportIndex, bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP) Then Return Nothing
        Return RCB_Render_Ex_Find_M_Main_End(bar, supportIndex, isStart)
    End Function

    ''' <summary>Giữ tuyến neo của kcs_rcb_app tại gối giữa hai nhịp có biên không đồng cốt.</summary>
    Private Function RCB_Render_Ex_M_End_Has_Level_Transition(supportIndex As Integer, isTop As Boolean) As Boolean
        If supportIndex <= 0 OrElse supportIndex >= SYS_ConfigBeam.List_Beam.Count Then Return False
        Dim boundary = If(isTop, List_Segment_Top, List_Segment_Bottom)
        Dim leftId = SYS_ConfigBeam.List_Beam(supportIndex - 1).id
        Dim rightId = SYS_ConfigBeam.List_Beam(supportIndex).id
        Dim left = RCB_Render_Ex_Type1_Recess_Face_Point(boundary.Where(Function(segment) segment.region_id = leftId).ToList(), False)
        Dim right = RCB_Render_Ex_Type1_Recess_Face_Point(boundary.Where(Function(segment) segment.region_id = rightId).ToList(), True)
        Return Not left.Y.KCS_Equals(right.Y, 0.001D)
    End Function

    ''' <summary>
    ''' Lấy cao độ biên dưới và trên tại đầu nhịp chứa nút legacy qua ByRef để các bộ dựng neo dùng chiều cao dầm thực.
    ''' </summary>
    Private Sub RCB_Render_Ex_Legacy_Beam_Limits(bar As cSTR_Beam_Bar_Info, isStart As Boolean, ByRef yMin As Decimal, ByRef yMax As Decimal)
        Dim node = If(isStart, bar.SNode, bar.ENode)
        Dim spanIndex = Math.Min(SYS_ConfigBeam.List_Beam.Count - 1, Math.Max(0, If(isStart, node.ID, node.ID - 1)))
        Dim spanId = SYS_ConfigBeam.List_Beam(spanIndex).id
        Dim top = List_Segment_Top.Where(Function(segment) segment.region_id = spanId).ToList()
        Dim bottom = List_Segment_Bottom.Where(Function(segment) segment.region_id = spanId).ToList()
        yMax = RCB_Render_Ex_Type1_Recess_Face_Point(top, isStart).Y
        yMin = RCB_Render_Ex_Type1_Recess_Face_Point(bottom, isStart).Y
    End Sub

    ''' <summary>
    ''' Nhận diện trạm trùng trục hoặc mép bê tông của gối đầu/cuối nhịp và trả chỉ số gối qua ByRef; trạm giữa nhịp trả False.
    ''' </summary>
    Private Function RCB_Render_Ex_Try_Get_Station_Support(node As cSTR_Beam_Bar_Node, x As Decimal, ByRef supportIndex As Integer) As Boolean
        Dim spanIndex = node.SpanIndex
        Dim leftAxisX = clsFunc_RCB.Get_Span_Start_X(SYS_ConfigBeam, spanIndex)
        Dim rightAxisX = leftAxisX + SYS_ConfigBeam.List_Beam(spanIndex).Length
        Dim region = List_Region_Beam(spanIndex)
        Dim leftX = region.Min(Function(point) point.X)
        Dim rightX = region.Max(Function(point) point.X)
        Dim selectedX = leftAxisX + node.Distance
        Dim tolerance As Decimal = 0.001

        If selectedX.KCS_Equals(leftAxisX, tolerance) OrElse x.KCS_Equals(leftX, tolerance) Then
            supportIndex = spanIndex
            Return True
        End If
        If selectedX.KCS_Equals(rightAxisX, tolerance) OrElse x.KCS_Equals(rightX, tolerance) Then
            supportIndex = spanIndex + 1
            Return True
        End If
        Return False
    End Function

    ''' <summary>
    ''' Tạo bản thanh dùng cho xử lý legacy với hai nút sao chép độc lập, giữ thông tin thanh và chiều dài hiện có mà không đổi nút nguồn.
    ''' </summary>
    Private Function RCB_Render_Ex_Clone_Legacy_Bar(bar As cSTR_Beam_Bar_Info) As cSTR_Beam_Bar_Info
        Dim clone As New cSTR_Beam_Bar_Info
        clone.id = bar.id
        clone.Info = bar.Info
        clone.Layer_ID = bar.Layer_ID
        clone.Loc_ID = bar.Loc_ID
        clone.SNode = RCB_Render_Ex_Clone_Legacy_Node(bar.SNode)
        clone.ENode = RCB_Render_Ex_Clone_Legacy_Node(bar.ENode)
        clone.Cut_Rebar = bar.Cut_Rebar
        clone.Length_ORG = bar.Length_ORG
        clone.Length_CutRebar = bar.Length_CutRebar
        Return clone
    End Function

    ''' <summary>
    ''' Sao chép nút và tọa độ điểm riêng, tắt IsSpanStation để bộ dựng legacy dùng chỉ số gối nhưng giữ kiểu neo và thông số L1/L2.
    ''' </summary>
    Private Function RCB_Render_Ex_Clone_Legacy_Node(node As cSTR_Beam_Bar_Node) As cSTR_Beam_Bar_Node
        Dim clone As New cSTR_Beam_Bar_Node
        clone.IsSpanStation = False
        clone.SpanIndex = node.SpanIndex
        clone.Distance = node.Distance
        clone.StationOrigin = node.StationOrigin
        clone.AnchorByManual = node.AnchorByManual
        clone.PreserveManualAnchorDimensions = node.PreserveManualAnchorDimensions
        clone.Type = node.Type
        clone.ID = node.ID
        clone.L1_User = node.L1_User
        clone.L2_User = node.L2_User
        If node.xPoint IsNot Nothing Then
            clone.xPoint = New cSTR_Point(node.xPoint.X, node.xPoint.Y)
        End If
        Return clone
    End Function

#End Region

#Region "04 - Tach thep va bao ve neo tai goi"

    ''' <summary>True khi hai nhịp kề nhau khác bề rộng B hoặc lệch tâm dầm trên mặt bằng (B/2 − Dx chênh quá 0,001 mm); mọi thanh I, M, K, K3 đi qua gối chung phải chia tại đây (joint thép).</summary>
    Friend Function Is_Span_Plan_Changed(left As cSTR_RCB_BEAM, right As cSTR_RCB_BEAM) As Boolean
        If left?.Section Is Nothing OrElse right?.Section Is Nothing Then Return False
        If left.Section.B <> right.Section.B Then Return True
        Dim leftCenter As Decimal = left.Section.B / 2D - left.Section.Dx
        Dim rightCenter As Decimal = right.Section.B / 2D - right.Section.Dx
        Return Math.Abs(leftCenter - rightCenter) > 0.001D
    End Function

    ''' <summary>Trả hai mép gối khi biên nhịp chênh quá 50 mm; thép chủ có thể xét thêm thay đổi bề rộng hoặc lệch tâm nhịp trên mặt bằng.</summary>
    Friend Iterator Function Get_Support_Cut_Faces(spans As List(Of cSTR_RCB_BEAM), beamSegments As List(Of cSTR_RCB_Segment), Optional includeWidthChanges As Boolean = False) As IEnumerable(Of (SupportIndex As Integer, LeftPoint As cSTR_Point, RightPoint As cSTR_Point))
        For Each faces In Get_Support_Faces(spans, beamSegments)
            Dim widthChanged As Boolean = False
            If includeWidthChanges Then
                widthChanged = Is_Span_Plan_Changed(spans(faces.SupportIndex - 1), spans(faces.SupportIndex))
            End If
            If widthChanged OrElse Math.Abs(faces.LeftPoint.Y - faces.RightPoint.Y) > MAX_CONTINUOUS_REBAR_LEVEL_DIFFERENCE Then
                Yield faces
            End If
        Next
    End Function

    ''' <summary>Trả hai mép của mọi gối giữa theo biên nhịp đã dựng: điểm cuối biên nhịp trái và điểm đầu biên nhịp phải; bỏ qua gối thiếu biên.</summary>
    Private Iterator Function Get_Support_Faces(spans As List(Of cSTR_RCB_BEAM), beamSegments As List(Of cSTR_RCB_Segment)) As IEnumerable(Of (SupportIndex As Integer, LeftPoint As cSTR_Point, RightPoint As cSTR_Point))
        If beamSegments Is Nothing OrElse spans Is Nothing OrElse spans.Count < 2 Then Return

        Dim segmentsBySpan = beamSegments.ToLookup(Function(segment) segment.region_id)
        For supportIndex As Integer = 1 To spans.Count - 1
            Dim leftSegment = segmentsBySpan(spans(supportIndex - 1).id).LastOrDefault()
            Dim rightSegment = segmentsBySpan(spans(supportIndex).id).FirstOrDefault()
            If leftSegment Is Nothing OrElse rightSegment Is Nothing Then Continue For
            Yield (supportIndex, leftSegment.EndPoint, rightSegment.StartPoint)
        Next
    End Function

    ''' <summary>
    ''' True khi gối giữa là Cột, Cột tầng mái hoặc Vách và bề rộng gối dọc tuyến dầm (section.B, mm) lớn hơn hẳn 2 × hệ số neo theo loại gối và lớp × Ø; thanh đi qua gối này phải cắt và neo riêng hai bên. Không cộng hệ số neo bổ sung.
    ''' </summary>
    ''' <param name="support">Gối giữa đang xét.</param>
    ''' <param name="diameter">Đường kính thanh, mm.</param>
    ''' <param name="isTop">True với thép lớp trên.</param>
    ''' <param name="anchorSettings">Hệ số neo dùng để xét; Nothing dùng thiết lập neo đang dựng `SYS_Config_Settings.Anchor`.</param>
    Friend Function Is_Wide_Support(support As cSTR_RCB_SUPPORT, diameter As Decimal, isTop As Boolean, Optional anchorSettings As cSTR_RCB_AnchorSettings = Nothing) As Boolean
        If support Is Nothing OrElse support.section Is Nothing OrElse diameter <= 0D Then Return False
        Select Case support.type
            Case ENUM_BeamSupportType.COLUMN, ENUM_BeamSupportType.COLUMN_TOP, ENUM_BeamSupportType.WALL
            Case Else
                Return False
        End Select
        If anchorSettings Is Nothing Then
            anchorSettings = SYS_Config_Settings.Anchor
        End If
        Dim factor As Decimal = anchorSettings.GetFactor(support.type, isTop)
        If factor <= 0D Then Return False
        Dim threshold As Decimal = 2D * factor * diameter
        Return support.section.B > threshold
    End Function

    ''' <summary>True khi gối quá rộng theo `Is_Wide_Support` và người dùng đã đồng ý tách (`SplitWideSupport = True`); renderer, mốc chọn và tự nối chỉ dùng điều kiện này.</summary>
    Friend Function Is_Wide_Support_Split(support As cSTR_RCB_SUPPORT, diameter As Decimal, isTop As Boolean) As Boolean
        If support Is Nothing OrElse Not support.SplitWideSupport.GetValueOrDefault(False) Then Return False
        Return Is_Wide_Support(support, diameter, isTop)
    End Function

    ''' <summary>Trả bản sao danh sách điểm cắt của lớp, bổ sung hai mép các gối giữa quá rộng mà người dùng đã đồng ý tách, theo `Is_Wide_Support_Split` với đường kính của thanh.</summary>
    Private Function RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Add_Wide_Support_Points(layerCutPoints As List(Of cSTR_Point), supportFaces As List(Of (SupportIndex As Integer, LeftPoint As cSTR_Point, RightPoint As cSTR_Point)), bar As cSTR_Beam_Bar_Info, isTop As Boolean) As List(Of cSTR_Point)
        Dim result As New List(Of cSTR_Point)(layerCutPoints)
        If bar.Info Is Nothing Then Return result
        For Each faces In supportFaces
            Dim support As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(faces.SupportIndex)
            If Not Is_Wide_Support_Split(support, bar.Info.Fi, isTop) Then Continue For
            RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Add_Cut_Point(result, faces.LeftPoint)
            RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Add_Cut_Point(result, faces.RightPoint)
        Next
        Return result
    End Function

    ''' <summary>
    ''' Chia mọi thanh I, M, K, K3 tại joint thép: gối chênh biên trên 50 mm, gối đổi B hoặc lệch tâm nhịp, và gối quá rộng so với Ø của thanh đã được đồng ý tách; giữ neo đầu cuối và đánh dấu đầu cắt để dựng neo từng mảnh.
    ''' </summary>
    ''' <remarks>Không cắt tại đầu M đã chọn đúng trạm và trong gối có neo được bảo vệ; người dùng nối lại các mảnh qua khung Nối thép.</remarks>
    Sub RCB_Render_Ex_Xu_Ly_Thep_Cot(isTop As Boolean)
        Dim beamSegments As New List(Of cSTR_RCB_Segment)
        If isTop Then
            beamSegments = List_Segment_Top
        Else
            beamSegments = List_Segment_Bottom
        End If

        Dim cutPoints As New List(Of cSTR_Point)
        Dim supportCutFaces = Get_Support_Cut_Faces(SYS_ConfigBeam.List_Beam, beamSegments, includeWidthChanges:=True).ToList()
        For Each faces In supportCutFaces
            RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Add_Cut_Point(cutPoints, faces.LeftPoint)
            RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Add_Cut_Point(cutPoints, faces.RightPoint)
        Next

        Dim Layer As ENUM_Beam_Bar_Layer = If(isTop, ENUM_Beam_Bar_Layer.TOP, ENUM_Beam_Bar_Layer.BOTTOM)
        Dim allSupportFaces = Get_Support_Faces(SYS_ConfigBeam.List_Beam, beamSegments).ToList()

        For Each BeamBar In List_Beam_Rebar_Rendered
            Dim BeamLayer = SYS_ConfigBeam.Design.FirstOrDefault(Function(x) x.id = BeamBar.bar_id AndAlso x.Layer_ID = Layer)
            If BeamLayer Is Nothing Then
                Continue For
            End If

            Dim layerCutPoints = RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Add_Wide_Support_Points(cutPoints, allSupportFaces, BeamLayer, isTop)
            Dim barCutPoints As List(Of cSTR_Point) = RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Get_Bar_Cut_Points(layerCutPoints, BeamLayer)
            Dim cutPointByX = barCutPoints.GroupBy(Function(point) point.X).ToDictionary(Function(group) group.Key, Function(group) group.First().Y)
            Dim NewSegments As New List(Of cSTR_Beam_Bar_Rendered_Segment)
            For Each Segment In BeamBar.Segment_List
                NewSegments.AddRange(RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Split_Segment(Segment, barCutPoints))
            Next

            Dim protectedSegmentIndexes As List(Of Integer) = RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Get_Protected_Segment_Indexes(NewSegments, BeamLayer)
            If BeamLayer.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                For Each faces In supportCutFaces
                    If BeamLayer.SNode.SpanIndex <> faces.SupportIndex - 1 OrElse BeamLayer.ENode.SpanIndex <> faces.SupportIndex Then Continue For
                    If Not RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Is_Selected_M_Endpoint(faces.LeftPoint, BeamLayer.SNode) OrElse
                       Not RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Is_Selected_M_Endpoint(faces.RightPoint, BeamLayer.ENode) Then Continue For
                    Dim supportType = SYS_ConfigBeam.List_Support(faces.SupportIndex).type
                    If supportType = ENUM_BeamSupportType.NONE OrElse supportType = ENUM_BeamSupportType.CONCRETE_SUPPORT Then Continue For

                    ' Hai mốc B là hai đầu thanh đã chọn, nên phần giữa gối là thân M cần giữ.
                    Dim supportRegion = List_Region_Support(faces.SupportIndex)
                    For segmentIndex As Integer = 0 To NewSegments.Count - 1
                        Dim segment = NewSegments(segmentIndex)
                        If Not RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Segment_Leaves_Support(segment, supportRegion) Then
                            RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Add_Protected_Index(protectedSegmentIndexes, segmentIndex)
                            segment.KeepSelectedSupportEnds = Not BeamLayer.SNode.AnchorByManual AndAlso Not BeamLayer.ENode.AnchorByManual
                        End If
                    Next
                    Exit For
                Next
            End If
            For segmentIndex As Integer = 0 To NewSegments.Count - 1
                If protectedSegmentIndexes.Contains(segmentIndex) Then
                    Continue For
                End If
                Dim Segment As cSTR_Beam_Bar_Rendered_Segment = NewSegments(segmentIndex)
                For Each Point In Segment.Point_List
                    Dim CutY As Decimal = 0
                    If cutPointByX.TryGetValue(Point.X, CutY) Then
                        If isTop AndAlso Point.Y > CutY Then
                            Point.Y = CutY
                        ElseIf Not isTop AndAlso Point.Y < CutY Then
                            Point.Y = CutY
                        End If
                    End If
                Next
            Next

            Dim keptSegments As New List(Of cSTR_Beam_Bar_Rendered_Segment)
            For segmentIndex As Integer = 0 To NewSegments.Count - 1
                Dim Segment As cSTR_Beam_Bar_Rendered_Segment = NewSegments(segmentIndex)
                If protectedSegmentIndexes.Contains(segmentIndex) Then
                    keptSegments.Add(Segment)
                    Continue For
                End If
                If Not RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_IsSegmentInSupport(Segment) Then
                    keptSegments.Add(Segment)
                End If
            Next
            RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Mark_Cut_Ends(keptSegments, barCutPoints)
            BeamBar.Segment_List = keptSegments
        Next
    End Sub

    ''' <summary>Dựng neo ở mốc mép gối đã chọn sau các bước chia để giữ đúng chỉ số mảnh và đầu thanh gốc.</summary>
    Friend Sub RCB_Render_Ex_Add_Selected_M_Anchors(bars As List(Of cSTR_Beam_Bar_Info), isTop As Boolean, automaticHooksByBar As Dictionary(Of Integer, List(Of cSTR_Point)))
        Dim boundary = If(isTop, List_Segment_Top, List_Segment_Bottom)
        Dim cutFaces = Get_Support_Cut_Faces(SYS_ConfigBeam.List_Beam, boundary).ToList()
        If cutFaces.Count = 0 Then Return
        For Each bar In bars
            If bar.Loc_ID <> ENUM_Beam_Bar_Loc.M_BAR Then Continue For
            Dim automaticHooks As List(Of cSTR_Point) = Nothing
            If Not automaticHooksByBar.TryGetValue(bar.id, automaticHooks) Then Continue For
            Dim rendered = List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = bar.id)
            If rendered Is Nothing OrElse rendered.Segment_List.Count = 0 Then Continue For
            For Each faces In cutFaces
                Dim supportType = SYS_ConfigBeam.List_Support(faces.SupportIndex).type
                Select Case supportType
                    Case ENUM_BeamSupportType.COLUMN, ENUM_BeamSupportType.COLUMN_TOP, ENUM_BeamSupportType.WALL, ENUM_BeamSupportType.BEAM
                    Case Else
                        Continue For
                End Select
                If bar.SNode.SpanIndex = faces.SupportIndex Then
                    RCB_Render_Ex_Add_Selected_M_Anchors_Ex_Apply(rendered.Segment_List(0), bar, 0, faces.SupportIndex, faces.RightPoint, True, isTop, automaticHooks)
                End If
                If bar.ENode.SpanIndex = faces.SupportIndex - 1 Then
                    Dim lastIndex = rendered.Segment_List.Count - 1
                    RCB_Render_Ex_Add_Selected_M_Anchors_Ex_Apply(rendered.Segment_List(lastIndex), bar, lastIndex, faces.SupportIndex, faces.LeftPoint, False, isTop, automaticHooks)
                End If
            Next
        Next
    End Sub

    ''' <summary>Dựng neo tự động tại mép gối đã chọn làm đầu M từ phía nhịp, sau khi đã chia mảnh.</summary>
    Private Sub RCB_Render_Ex_Add_Selected_M_Anchors_Ex_Apply(piece As cSTR_Beam_Bar_Rendered_Segment, bar As cSTR_Beam_Bar_Info, pieceIndex As Integer, supportIndex As Integer, face As cSTR_Point, isStart As Boolean, isTop As Boolean, automaticHooks As List(Of cSTR_Point))
        Dim node = If(isStart, bar.SNode, bar.ENode)
        If node.AnchorByManual OrElse Not RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Is_Selected_M_Endpoint(face, node) Then Return
        If node.Type <> ENUM_TYPE_STARTEND.Kieu2 Then Return
        If If(isStart, piece.StartCutFaceX, piece.EndCutFaceX).HasValue Then Return
        If If(isStart, piece.ConcreteStartSupportIndex, piece.ConcreteEndSupportIndex) >= 0 Then Return
        Dim anchors As cSTR_Beam_Bar_Piece_Anchors = Nothing
        If bar.PieceAnchors IsNot Nothing AndAlso bar.PieceAnchors.TryGetValue(pieceIndex, anchors) AndAlso anchors IsNot Nothing Then
            Dim edited = If(isStart, anchors.Start, anchors.Finish)
            If edited IsNot Nothing AndAlso edited.AnchorByManual Then Return
        End If

        Dim points = piece.Point_List
        If points.Count < 3 OrElse Not RCB_Render_Ex_Matches_Automatic_M_Hook(points, automaticHooks, isStart) Then Return
        Dim markerIndex As Integer = If(isStart, 0, points.Count - 1)
        Dim faceIndex As Integer = If(isStart, 1, points.Count - 2)
        Dim bodyIndex As Integer = If(isStart, 2, points.Count - 3)
        Dim joint = points(faceIndex)
        If Not joint.X.KCS_Equals(face.X, 0.001D) Then Return
        Dim inwardDirection As Integer = If(isStart, 1, -1)
        If inwardDirection * (points(bodyIndex).X - joint.X) <= 0.001D Then Return

        Dim pieceBar = clsRCB_BarSelection.Get_Piece_Bar(bar, pieceIndex)
        Dim anchor = RCB_Render_Ex_Anchor_Create_Cut_Endpoint(pieceBar, supportIndex, Not isStart, isTop, joint.Y)
        If anchor.Count = 0 Then Return
        Dim tip = anchor.Last()
        Dim anchorLength As Decimal = Math.Abs(tip.X - joint.X)
        If anchor.Count > 1 Then
            Dim cover = RCB_Render_Ex_Anchor_Get_Layer_Cover(pieceBar)
            anchorLength += Math.Abs(tip.Y - joint.Y) - 2D * cover
        End If
        Dim requiredLength = RCB_Render_Ex_Anchor_Get_Required_Length(pieceBar, supportIndex, isTop)
        If anchorLength + 0.001D < requiredLength Then
            Dim msg_error As New List(Of String)
            msg_error.Clear()
            msg_error.Add($"Thanh thép {bar.id}: gối {supportIndex + 1} không đủ chỗ neo {requiredLength:0.###} mm từ mép đã chọn.")
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        Dim marker = points(markerIndex)
        points.RemoveAt(markerIndex)
        For Each point In anchor
            If isStart Then
                RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Prepend_Point(points, point)
            Else
                RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Append_Point(points, point)
            End If
        Next
        If anchor.Count = 1 Then
            Dim movedMarker As New cSTR_Point(tip.X + marker.X - joint.X, tip.Y + marker.Y - joint.Y)
            If isStart Then
                points.Insert(0, movedMarker)
                automaticHooks(0) = movedMarker
                automaticHooks(1) = tip
            Else
                points.Add(movedMarker)
                automaticHooks(2) = tip
                automaticHooks(3) = movedMarker
            End If
        End If
        piece.HasSelectedSupportAnchorage = True
    End Sub

    ''' <summary>
    ''' Bổ sung bản sao tọa độ điểm cắt vào danh sách nếu chưa có điểm trùng trong sai số 0,001, tránh tách thanh nhiều lần tại cùng vị trí.
    ''' </summary>
    Private Sub RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Add_Cut_Point(cutPoints As List(Of cSTR_Point), point As cSTR_Point)
        If cutPoints.Any(Function(existingPoint) existingPoint.Check_Equals(point, 0.001)) Then
            Return
        End If
        cutPoints.Add(New cSTR_Point(point.X, point.Y))
    End Sub

    ''' <summary>
    ''' Lọc các điểm cắt của thanh, loại điểm thuộc khoảng X của gối neo được bảo vệ ở nút đầu hoặc nút cuối; trả danh sách điểm cắt còn áp dụng cho thanh.
    ''' </summary>
    Private Function RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Get_Bar_Cut_Points(cutPoints As List(Of cSTR_Point), bar As cSTR_Beam_Bar_Info) As List(Of cSTR_Point)
        Dim result As New List(Of cSTR_Point)
        For Each cutPoint As cSTR_Point In cutPoints
            If bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                If RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Is_Selected_M_Endpoint(cutPoint, bar.SNode) OrElse
                   RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Is_Selected_M_Endpoint(cutPoint, bar.ENode) Then
                    Continue For
                End If
            End If
            If RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Point_Is_In_Protected_Support(cutPoint, bar.SNode) Then
                Continue For
            End If
            If RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Point_Is_In_Protected_Support(cutPoint, bar.ENode) Then
                Continue For
            End If
            result.Add(cutPoint)
        Next
        Return result
    End Function

    ''' <summary>Giữ móc M liền thân khi điểm cắt đã là trạm được chọn làm đầu thanh. Tại đó điểm thân nằm trước mũi móc nên không phải điểm cắt giữa thanh.</summary>
    Private Function RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Is_Selected_M_Endpoint(point As cSTR_Point, node As cSTR_Beam_Bar_Node) As Boolean
        If Not node.IsSpanStation OrElse node.StationOrigin <> ENUM_RCB_StationOrigin.Manual Then Return False

        Dim stationX As Decimal = RCB_Render_Ex_Anchor_Get_Node_Global_X(node)
        Return stationX.KCS_Equals(point.X, 0.001D)
    End Function

    ''' <summary>
    ''' Xác định gối neo được bảo vệ của nút rồi kiểm tra điểm có nằm trong khoảng X của vùng gối render đó hay không.
    ''' </summary>
    Private Function RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Point_Is_In_Protected_Support(point As cSTR_Point, node As cSTR_Beam_Bar_Node) As Boolean
        Dim supportIndex As Integer
        If Not RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Try_Get_Protected_Support_Index(node, supportIndex) Then
            Return False
        End If
        Return RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Point_Is_In_Support_X_Range(point, List_Region_Support(supportIndex))
    End Function

    ''' <summary>
    ''' Quy đổi nút gối hoặc trạm ở đầu cuối nhịp thành chỉ số gối trong dữ liệu render. Bảo vệ neo thủ công hoặc đầu tự động kiểu 2 tại gối thực để hình dạng neo và hình dạng khi tắt neo không bị cắt bỏ.
    ''' </summary>
    Private Function RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Try_Get_Protected_Support_Index(node As cSTR_Beam_Bar_Node, ByRef supportIndex As Integer) As Boolean
        supportIndex = -1
        If node Is Nothing Then
            Return False
        End If

        If node.IsSpanStation Then
            If node.SpanIndex < 0 OrElse node.SpanIndex >= SYS_ConfigBeam.List_Beam.Count Then
                Return False
            End If
            Dim tolerance As Decimal = 0.001
            Dim spanLength As Decimal = SYS_ConfigBeam.List_Beam(node.SpanIndex).Length
            If node.Distance.KCS_Equals(0, tolerance) Then
                supportIndex = node.SpanIndex
            ElseIf node.Distance.KCS_Equals(spanLength, tolerance) Then
                supportIndex = node.SpanIndex + 1
            Else
                Return False
            End If
        Else
            supportIndex = node.ID
        End If

        If supportIndex < 0 OrElse supportIndex >= List_Region_Support.Count Then
            Return False
        End If
        If SYS_ConfigBeam.List_Support(supportIndex).type = ENUM_BeamSupportType.CONCRETE_SUPPORT Then
            Return False
        End If
        If node.AnchorByManual Then
            Return True
        End If
        If node.Type <> ENUM_TYPE_STARTEND.Kieu2 Then
            Return False
        End If
        Return SYS_ConfigBeam.List_Support(supportIndex).type <> ENUM_BeamSupportType.NONE
    End Function

    ''' <summary>
    ''' Tập hợp các chỉ số đoạn liên tục từ đầu và cuối thanh nằm trong gối neo được bảo vệ, gồm đoạn đầu tiên đi ra khỏi gối để giữ phần neo khi cắt thép qua cột.
    ''' </summary>
    Private Function RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Get_Protected_Segment_Indexes(segments As List(Of cSTR_Beam_Bar_Rendered_Segment), bar As cSTR_Beam_Bar_Info) As List(Of Integer)
        Dim result As New List(Of Integer)
        If segments Is Nothing OrElse segments.Count = 0 Then
            Return result
        End If

        Dim startSupportIndex As Integer
        If RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Try_Get_Protected_Support_Index(bar.SNode, startSupportIndex) Then
            Dim supportRegion As List(Of cSTR_Point) = List_Region_Support(startSupportIndex)
            RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Protect_Start_Segments(segments, supportRegion, result)
        End If
        Dim endSupportIndex As Integer
        If RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Try_Get_Protected_Support_Index(bar.ENode, endSupportIndex) Then
            Dim supportRegion As List(Of cSTR_Point) = List_Region_Support(endSupportIndex)
            RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Protect_End_Segments(segments, supportRegion, result)
        End If
        Return result
    End Function

    ''' <summary>
    ''' Khi điểm đầu thanh nằm trong khoảng X của gối, bổ sung các chỉ số đoạn từ đầu thanh vào danh sách bảo vệ cho tới và gồm đoạn đầu tiên đi ra khỏi gối.
    ''' </summary>
    Private Sub RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Protect_Start_Segments(segments As List(Of cSTR_Beam_Bar_Rendered_Segment), supportRegion As List(Of cSTR_Point), protectedIndexes As List(Of Integer))
        Dim firstPoint As cSTR_Point = RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Get_First_Point(segments)
        If firstPoint Is Nothing Then
            Return
        End If
        If Not RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Point_Is_In_Support_X_Range(firstPoint, supportRegion) Then
            Return
        End If

        For segmentIndex As Integer = 0 To segments.Count - 1
            RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Add_Protected_Index(protectedIndexes, segmentIndex)
            If RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Segment_Leaves_Support(segments(segmentIndex), supportRegion) Then
                Exit For
            End If
        Next
    End Sub

    ''' <summary>
    ''' Khi điểm cuối thanh nằm trong khoảng X của gối, bổ sung các chỉ số đoạn từ cuối thanh vào danh sách bảo vệ cho tới và gồm đoạn đầu tiên đi ra khỏi gối.
    ''' </summary>
    Private Sub RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Protect_End_Segments(segments As List(Of cSTR_Beam_Bar_Rendered_Segment), supportRegion As List(Of cSTR_Point), protectedIndexes As List(Of Integer))
        Dim lastPoint As cSTR_Point = RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Get_Last_Point(segments)
        If lastPoint Is Nothing Then
            Return
        End If
        If Not RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Point_Is_In_Support_X_Range(lastPoint, supportRegion) Then
            Return
        End If

        For segmentIndex As Integer = segments.Count - 1 To 0 Step -1
            RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Add_Protected_Index(protectedIndexes, segmentIndex)
            If RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Segment_Leaves_Support(segments(segmentIndex), supportRegion) Then
                Exit For
            End If
        Next
    End Sub

    ''' <summary>
    ''' Thêm chỉ số đoạn vào danh sách bảo vệ khi chỉ số đó chưa được ghi nhận.
    ''' </summary>
    Private Sub RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Add_Protected_Index(protectedIndexes As List(Of Integer), segmentIndex As Integer)
        If Not protectedIndexes.Contains(segmentIndex) Then
            protectedIndexes.Add(segmentIndex)
        End If
    End Sub

    ''' <summary>
    ''' Duyệt các đoạn theo thứ tự thanh và trả điểm đầu của đoạn đầu tiên có dữ liệu điểm; trả Nothing nếu toàn bộ danh sách chưa có điểm.
    ''' </summary>
    Private Function RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Get_First_Point(segments As List(Of cSTR_Beam_Bar_Rendered_Segment)) As cSTR_Point
        For Each Segment As cSTR_Beam_Bar_Rendered_Segment In segments
            If Segment IsNot Nothing AndAlso Segment.Point_List IsNot Nothing AndAlso Segment.Point_List.Count > 0 Then
                Return Segment.Point_List.First()
            End If
        Next
        Return Nothing
    End Function

    ''' <summary>
    ''' Duyệt các đoạn từ cuối thanh và trả điểm cuối của đoạn cuối cùng có dữ liệu điểm; trả Nothing nếu toàn bộ danh sách chưa có điểm.
    ''' </summary>
    Private Function RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Get_Last_Point(segments As List(Of cSTR_Beam_Bar_Rendered_Segment)) As cSTR_Point
        For segmentIndex As Integer = segments.Count - 1 To 0 Step -1
            Dim Segment As cSTR_Beam_Bar_Rendered_Segment = segments(segmentIndex)
            If Segment IsNot Nothing AndAlso Segment.Point_List IsNot Nothing AndAlso Segment.Point_List.Count > 0 Then
                Return Segment.Point_List.Last()
            End If
        Next
        Return Nothing
    End Function

    ''' <summary>
    ''' Trả True khi đoạn có ít nhất một điểm nằm ngoài khoảng X của vùng gối; dùng để xác định giới hạn các đoạn neo cần bảo vệ.
    ''' </summary>
    Private Function RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Segment_Leaves_Support(segment As cSTR_Beam_Bar_Rendered_Segment, supportRegion As List(Of cSTR_Point)) As Boolean
        If segment Is Nothing OrElse segment.Point_List Is Nothing Then
            Return False
        End If
        For Each point As cSTR_Point In segment.Point_List
            If Not RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Point_Is_In_Support_X_Range(point, supportRegion) Then
                Return True
            End If
        Next
        Return False
    End Function

    ''' <summary>
    ''' Kiểm tra tọa độ X của điểm thuộc khoảng nhỏ nhất đến lớn nhất của vùng gối với sai số 0,001; trả False khi điểm hoặc vùng gối thiếu dữ liệu.
    ''' </summary>
    Private Function RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Point_Is_In_Support_X_Range(point As cSTR_Point, supportRegion As List(Of cSTR_Point)) As Boolean
        If point Is Nothing Then
            Return False
        End If
        If supportRegion Is Nothing OrElse supportRegion.Count = 0 Then
            Return False
        End If

        Dim minimumX As Decimal = supportRegion.Min(Function(regionPoint) regionPoint.X)
        Dim maximumX As Decimal = supportRegion.Max(Function(regionPoint) regionPoint.X)
        Dim tolerance As Decimal = 0.001
        Dim isAfterMinimum As Boolean = point.X >= minimumX - tolerance
        Dim isBeforeMaximum As Boolean = point.X <= maximumX + tolerance
        Return isAfterMinimum AndAlso isBeforeMaximum
    End Function

    ''' <summary>
    ''' Chèn điểm cắt theo thứ tự đường thanh rồi tách thành các mảnh; giữ ID và mặt gối đổ bê tông trên mảnh đầu/cuối tương ứng, giới hạn điểm cuối trên mảnh cuối. Trả rỗng khi nguồn chưa đủ hai điểm.
    ''' </summary>
    Friend Function RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Split_Segment(Segment As cSTR_Beam_Bar_Rendered_Segment, CutPoints As List(Of cSTR_Point)) As List(Of cSTR_Beam_Bar_Rendered_Segment)
        Dim Result As New List(Of cSTR_Beam_Bar_Rendered_Segment)
        If Segment Is Nothing OrElse Segment.Point_List Is Nothing OrElse Segment.Point_List.Count < 2 Then
            Return Result
        End If
        Dim Points As New List(Of cSTR_Point)
        For pointIndex As Integer = 0 To Segment.Point_List.Count - 2
            Dim startPoint As cSTR_Point = Segment.Point_List(pointIndex)
            Dim endPoint As cSTR_Point = Segment.Point_List(pointIndex + 1)
            If Points.Count = 0 Then
                Points.Add(startPoint)
            End If

            Dim segmentLine As New cSTR_Line(startPoint, endPoint)
            Dim pointsOnPart As New List(Of cSTR_Point)
            For Each candidatePoint As cSTR_Point In CutPoints
                If candidatePoint.Check_Equals(startPoint, 0.001) Then
                    Continue For
                End If
                If candidatePoint.Check_Equals(endPoint, 0.001) Then
                    Continue For
                End If
                If Not Check_Point_In_Line(candidatePoint, segmentLine) Then
                    Continue For
                End If
                pointsOnPart.Add(candidatePoint)
            Next
            pointsOnPart = pointsOnPart.OrderBy(Function(cutPoint) Return_Khoang_Cach(startPoint, cutPoint)).ToList()

            For Each cutPoint As cSTR_Point In pointsOnPart
                If Not Points.Any(Function(existingPoint) existingPoint.Check_Equals(cutPoint, 0.001)) Then
                    Points.Add(New cSTR_Point(cutPoint.X, cutPoint.Y))
                End If
            Next
            If Not Points.Last().Check_Equals(endPoint, 0.001) Then
                Points.Add(endPoint)
            End If
        Next
        Dim Current As New cSTR_Beam_Bar_Rendered_Segment
        Current.id = Segment.id
        Current.ConcreteStartSupportIndex = Segment.ConcreteStartSupportIndex
        Current.StartCutFaceX = Segment.StartCutFaceX
        Current.StartCutSupportIndex = Segment.StartCutSupportIndex
        Current.Point_List.Add(Points(0))

        For i = 1 To Points.Count - 1
            Dim currentPoint As cSTR_Point = Points(i)
            Current.Point_List.Add(currentPoint)
            Dim isCutPoint As Boolean = RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Is_Cut_Point(currentPoint, CutPoints)
            If isCutPoint AndAlso i < Points.Count - 1 Then
                Result.Add(Current)
                Current = New cSTR_Beam_Bar_Rendered_Segment
                Current.id = Segment.id
                Current.Point_List.Add(currentPoint)
            End If
        Next
        Current.IsLastEndpointLimited = Segment.IsLastEndpointLimited
        Current.ConcreteEndSupportIndex = Segment.ConcreteEndSupportIndex
        Current.EndCutFaceX = Segment.EndCutFaceX
        Current.EndCutSupportIndex = Segment.EndCutSupportIndex
        Result.Add(Current)
        Return Result
    End Function

    ''' <summary>
    ''' Kiểm tra điểm có trùng với một điểm trong danh sách điểm cắt theo sai số tọa độ 0,001 hay không.
    ''' </summary>
    Private Function RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Is_Cut_Point(point As cSTR_Point, cutPoints As List(Of cSTR_Point)) As Boolean
        For Each cutPoint As cSTR_Point In cutPoints
            If cutPoint.Check_Equals(point, 0.001) Then
                Return True
            End If
        Next
        Return False
    End Function

    ''' <summary>
    ''' Phân loại đoạn thép nằm trọn trong một gối bằng cách kiểm tra toàn bộ điểm thuộc cùng khoảng X của gối và trung điểm thuộc polygon gối; giữ lại thanh chạy xuyên qua gối dù trung điểm nằm trong cột.
    ''' </summary>
    Private Function RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_IsSegmentInSupport(Segment As cSTR_Beam_Bar_Rendered_Segment) As Boolean
        If Segment Is Nothing OrElse Segment.Point_List Is Nothing OrElse Segment.Point_List.Count < 2 Then
            Return False
        End If
        Dim FirstPoint = Segment.Point_List.First()
        Dim LastPoint = Segment.Point_List.Last()
        Dim MidPoint As New cSTR_Point((FirstPoint.X + LastPoint.X) / 2, (FirstPoint.Y + LastPoint.Y) / 2)
        For Each supportRegion As List(Of cSTR_Point) In List_Region_Support
            If Not Check_Point_in_Region(MidPoint, supportRegion) Then
                Continue For
            End If
            If Segment.Point_List.All(Function(point) RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Point_Is_In_Support_X_Range(point, supportRegion)) Then
                Return True
            End If
        Next
        Return False
    End Function

    ''' <summary>
    ''' Ghi mặt gối ở hai đầu sinh ra do cắt, để tính neo sau khi đã xác định chỉ số mảnh cuối cùng.
    ''' </summary>
    Private Sub RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Mark_Cut_Ends(segments As List(Of cSTR_Beam_Bar_Rendered_Segment), cutPoints As List(Of cSTR_Point))
        If segments Is Nothing OrElse segments.Count = 0 OrElse cutPoints Is Nothing OrElse cutPoints.Count = 0 Then Return
        For supportIndex As Integer = 1 To SYS_ConfigBeam.List_Support.Count - 2
            If SYS_ConfigBeam.List_Support(supportIndex).type = ENUM_BeamSupportType.CONCRETE_SUPPORT Then
                Continue For
            End If
            Dim supportRegion As List(Of cSTR_Point) = List_Region_Support(supportIndex)
            If supportRegion Is Nothing OrElse supportRegion.Count = 0 Then Continue For
            Dim supportLeft As Decimal = supportRegion.Min(Function(point) point.X)
            Dim supportRight As Decimal = supportRegion.Max(Function(point) point.X)
            Dim tolerance As Decimal = 0.001
            Dim hasLeftCut As Boolean = cutPoints.Any(Function(point) Math.Abs(point.X - supportLeft) <= tolerance)
            Dim hasRightCut As Boolean = cutPoints.Any(Function(point) Math.Abs(point.X - supportRight) <= tolerance)
            If Not hasLeftCut AndAlso Not hasRightCut Then Continue For

            If hasLeftCut Then
                Dim leftSegment = RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Find_Segment_End_At_X(segments, supportLeft, tolerance)
                If leftSegment IsNot Nothing Then
                    leftSegment.EndCutFaceX = supportLeft
                    leftSegment.EndCutSupportIndex = supportIndex
                End If
            End If

            If hasRightCut Then
                Dim rightSegment = RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Find_Segment_Start_At_X(segments, supportRight, tolerance)
                If rightSegment IsNot Nothing Then
                    rightSegment.StartCutFaceX = supportRight
                    rightSegment.StartCutSupportIndex = supportIndex
                End If
            End If
        Next
    End Sub

    ''' <summary>Dựng neo ở đầu cắt bằng đường kính của mảnh sau khi chia tại tất cả các gối.</summary>
    Friend Sub RCB_Render_Ex_Add_Cut_Anchors(bars As List(Of cSTR_Beam_Bar_Info), isTop As Boolean)
        For Each bar In bars
            Dim rendered = List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = bar.id)
            If rendered Is Nothing Then Continue For
            Dim pieces = rendered.Segment_List.Where(Function(piece) piece.Point_List IsNot Nothing AndAlso piece.Point_List.Count >= 2).ToList()
            For pieceIndex As Integer = 0 To pieces.Count - 1
                Dim piece = pieces(pieceIndex)
                Dim hasStart = piece.StartCutSupportIndex.HasValue AndAlso piece.ConcreteStartSupportIndex < 0
                Dim hasEnd = piece.EndCutSupportIndex.HasValue AndAlso piece.ConcreteEndSupportIndex < 0
                If Not hasStart AndAlso Not hasEnd Then Continue For
                Dim pieceBar = bar
                If bar.PieceInfos IsNot Nothing AndAlso bar.PieceInfos.ContainsKey(pieceIndex) Then
                    pieceBar = clsRCB_BarSelection.Get_Piece_Bar(bar, pieceIndex)
                End If
                Dim points = piece.Point_List
                If hasStart Then
                    Dim anchor = RCB_Render_Ex_Anchor_Create_Cut_Endpoint(pieceBar, piece.StartCutSupportIndex.Value, False, isTop, points.First().Y)
                    For Each point In anchor
                        RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Prepend_Point(points, point)
                    Next
                End If
                If hasEnd Then
                    Dim anchor = RCB_Render_Ex_Anchor_Create_Cut_Endpoint(pieceBar, piece.EndCutSupportIndex.Value, True, isTop, points.Last().Y)
                    For Each point In anchor
                        RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Append_Point(points, point)
                    Next
                End If
            Next
        Next
    End Sub

    ''' <summary>Tìm đoạn thép có điểm cuối tại hoành độ yêu cầu trong dung sai.</summary>
    Private Function RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Find_Segment_End_At_X(segments As List(Of cSTR_Beam_Bar_Rendered_Segment), x As Decimal, tolerance As Decimal) As cSTR_Beam_Bar_Rendered_Segment
        Return segments.LastOrDefault(Function(segment) segment IsNot Nothing AndAlso segment.Point_List IsNot Nothing AndAlso segment.Point_List.Count > 0 AndAlso Math.Abs(segment.Point_List.Last().X - x) <= tolerance)
    End Function

    ''' <summary>Tìm đoạn thép có điểm đầu tại hoành độ yêu cầu trong dung sai.</summary>
    Private Function RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Find_Segment_Start_At_X(segments As List(Of cSTR_Beam_Bar_Rendered_Segment), x As Decimal, tolerance As Decimal) As cSTR_Beam_Bar_Rendered_Segment
        Return segments.FirstOrDefault(Function(segment) segment IsNot Nothing AndAlso segment.Point_List IsNot Nothing AndAlso segment.Point_List.Count > 0 AndAlso Math.Abs(segment.Point_List.First().X - x) <= tolerance)
    End Function

    ''' <summary>Nối điểm vào cuối tuyến thép nếu không trùng điểm cuối hiện có.</summary>
    Private Sub RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Append_Point(points As List(Of cSTR_Point), point As cSTR_Point)
        If points Is Nothing OrElse point Is Nothing Then Return
        If points.Count = 0 OrElse Not points.Last().Check_Equals(point, 0.001) Then points.Add(New cSTR_Point(point.X, point.Y))
    End Sub

    ''' <summary>Chèn điểm vào đầu tuyến thép nếu không trùng điểm đầu hiện có.</summary>
    Private Sub RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Prepend_Point(points As List(Of cSTR_Point), point As cSTR_Point)
        If points Is Nothing OrElse point Is Nothing Then Return
        If points.Count = 0 OrElse Not points.First().Check_Equals(point, 0.001) Then points.Insert(0, New cSTR_Point(point.X, point.Y))
    End Sub

#End Region

#Region "05 - Neo theo cau hinh va lop bao ve"

    ''' <summary>
    ''' Tạo neo cho đầu mới do CUT tại gối giữa theo tọa độ trước offset; thép trên COLUMN_TOP dùng chung mốc đo neo cột mái theo đáy bê tông của nhịp cùng phía. Bù lớp bảo vệ một lần; không trả lại điểm mặt dầm đã có trên segment.
    ''' </summary>
    Private Function RCB_Render_Ex_Anchor_Create_Cut_Endpoint(bar As cSTR_Beam_Bar_Info, supportIndex As Integer, isLeftPiece As Boolean, isTop As Boolean, baseY As Decimal) As List(Of cSTR_Point)
        Dim result As New List(Of cSTR_Point)
        If supportIndex < 0 OrElse supportIndex >= SYS_ConfigBeam.List_Support.Count Then Return result
        Dim support As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(supportIndex)
        If support Is Nothing OrElse support.type = ENUM_BeamSupportType.NONE OrElse support.type = ENUM_BeamSupportType.FREE Then Return result
        Dim supportRegion As List(Of cSTR_Point) = List_Region_Support(supportIndex)
        If supportRegion Is Nothing OrElse supportRegion.Count = 0 Then Return result

        Dim supportLeft As Decimal = supportRegion.Min(Function(point) point.X)
        Dim supportRight As Decimal = supportRegion.Max(Function(point) point.X)
        Dim nearFaceX As Decimal = If(isLeftPiece, supportLeft, supportRight)
        Dim farFaceX As Decimal = If(isLeftPiece, supportRight, supportLeft)
        Dim horizontalDirection As Decimal = If(isLeftPiece, 1, -1)
        Dim renderCover As Decimal = RCB_Render_Ex_Anchor_Get_Layer_Cover(bar)
        Dim layerCover As Decimal = renderCover
        Dim requiredLength As Decimal = RCB_Render_Ex_Anchor_Get_Required_Length(bar, supportIndex, isTop)
        If requiredLength <= 0 Then Return result

        Dim supportWidth As Decimal = Math.Max(0, supportRight - supportLeft)
        Dim availableHorizontal As Decimal = Math.Max(0, supportWidth - layerCover)
        Dim useRoofColumnOrigin As Boolean = isTop AndAlso support.type = ENUM_BeamSupportType.COLUMN_TOP
        useRoofColumnOrigin = useRoofColumnOrigin AndAlso SYS_Config_Settings.Anchor.UseRuleBasedAnchorage
        useRoofColumnOrigin = useRoofColumnOrigin AndAlso SYS_Config_Settings.Anchor.RoofColumnAnchorOrigin <> ENUM_RCB_RoofColumnAnchorOrigin.InnerSupportFace
        If useRoofColumnOrigin Then
            Dim beamBottom As Decimal
            Dim beamTop As Decimal
            If RCB_Render_Ex_Anchor_Try_Get_Beam_Limits(Not isLeftPiece, supportIndex, beamBottom, beamTop) Then
                Dim roofHookLength As Decimal
                Dim roofHookRequired As Boolean
                If RCB_Render_Ex_Anchor_Try_Get_Physical_Hook_Length(bar, supportIndex, layerCover, beamBottom, baseY, requiredLength, roofHookLength, roofHookRequired) Then
                    Dim roofBendX As Decimal = farFaceX - horizontalDirection * (layerCover - renderCover)
                    Return RCB_Render_Ex_Anchor_Create_Hooked_Endpoint(False, True, roofBendX, baseY, roofHookLength + renderCover)
                End If
            End If
        End If
        If requiredLength <= availableHorizontal Then
            result.Add(New cSTR_Point(nearFaceX + horizontalDirection * requiredLength, baseY))
            Return result
        End If

        If RCB_Render_Ex_Anchor_Can_Extend_Straight(bar, supportIndex, isLeftPiece, baseY + If(isTop, -renderCover, renderCover), requiredLength, layerCover) Then
            result.Add(New cSTR_Point(nearFaceX + horizontalDirection * requiredLength, baseY))
            Return result
        End If

        Dim missingLength As Decimal = requiredLength - availableHorizontal
        Dim physicalHookLength As Decimal = RCB_Render_Ex_Anchor_Round_Hook(missingLength)
        If SYS_Config_Settings.Anchor.UseRuleBasedAnchorage AndAlso RCB_Render_Ex_Anchor_Has_Receiving_Spans(supportIndex) Then
            physicalHookLength = Math.Max(physicalHookLength, Math.Ceiling(missingLength / 50D) * 50D)
        End If
        physicalHookLength = RCB_Render_Ex_Anchor_Limit_Physical_Hook(physicalHookLength, support, supportRegion, layerCover, renderCover, baseY, isTop)
        If physicalHookLength <= 0 Then
            Dim cappedEndX As Decimal = farFaceX - horizontalDirection * layerCover
            result.Add(New cSTR_Point(cappedEndX, baseY))
            Return result
        End If

        Dim anchorBendX As Decimal = farFaceX - horizontalDirection * (layerCover - renderCover)
        Dim rawHookLength As Decimal = physicalHookLength + renderCover
        ' Trả góc uốn trước đầu móc; nhánh đầu phải tự đảo thứ tự khi chèn vào đầu đoạn.
        Return RCB_Render_Ex_Anchor_Create_Hooked_Endpoint(False, isTop, anchorBendX, baseY, rawHookLength)
    End Function

    ''' <summary>Kiểm tra gối cột/vách có hai nhịp kề để có thể xét kéo thẳng qua mặt gối.</summary>
    Private Function RCB_Render_Ex_Anchor_Has_Receiving_Spans(supportIndex As Integer) As Boolean
        If List_Region_Beam Is Nothing OrElse supportIndex <= 0 OrElse supportIndex >= List_Region_Beam.Count Then Return False
        Dim support = SYS_ConfigBeam.List_Support(supportIndex)
        Select Case support.type
            Case ENUM_BeamSupportType.COLUMN, ENUM_BeamSupportType.WALL, ENUM_BeamSupportType.COLUMN_TOP
                Return True
            Case Else
                Return False
        End Select
    End Function

    ''' <summary>Kiểm tra toàn hành lang ở cao độ thép đã offset, gồm đoạn trong gối và phần lớp bảo vệ kéo vào nhịp nhận; trên mặt bằng, thanh góc phải còn trong lồng đai của nhịp nhận.</summary>
    ''' <param name="bar">Nhóm thép (hoặc mảnh) đang neo; dùng vị trí cấu tạo và số lượng để xét thanh góc trên mặt bằng.</param>
    Friend Function RCB_Render_Ex_Anchor_Can_Extend_Straight(bar As cSTR_Beam_Bar_Info, supportIndex As Integer, isLeftPiece As Boolean, renderedY As Decimal, requiredLength As Decimal, layerCover As Decimal) As Boolean
        Const tolerance As Decimal = 0.001
        If Not RCB_Render_Ex_Anchor_Has_Receiving_Spans(supportIndex) Then Return False
        If Not RCB_Render_Ex_Anchor_Can_Extend_Straight_Ex_Fits_Plan(bar, supportIndex, isLeftPiece) Then Return False
        Dim neighborIndex As Integer = If(isLeftPiece, supportIndex, supportIndex - 1)
        Dim neighborRegion = List_Region_Beam(neighborIndex)
        Dim supportRegion = List_Region_Support(supportIndex)
        If neighborRegion Is Nothing OrElse neighborRegion.Count < 4 Then Return False
        If supportRegion Is Nothing OrElse supportRegion.Count < 4 Then Return False
        If neighborRegion.Any(Function(point) point Is Nothing) OrElse supportRegion.Any(Function(point) point Is Nothing) Then Return False
        If layerCover <= tolerance Then Return False

        Dim supportLeft As Decimal = supportRegion.Min(Function(point) point.X)
        Dim supportRight As Decimal = supportRegion.Max(Function(point) point.X)
        Dim nearFaceX As Decimal = If(isLeftPiece, supportLeft, supportRight)
        Dim farFaceX As Decimal = If(isLeftPiece, supportRight, supportLeft)
        Dim direction As Decimal = If(isLeftPiece, 1, -1)
        Dim targetX As Decimal = nearFaceX + direction * requiredLength
        If Not SYS_Config_Settings.Anchor.UseRuleBasedAnchorage AndAlso direction * (targetX - farFaceX) <= tolerance Then Return False
        Dim receivingFaceX As Decimal = If(isLeftPiece, neighborRegion.Min(Function(point) point.X), neighborRegion.Max(Function(point) point.X))
        If Math.Abs(receivingFaceX - farFaceX) > tolerance Then Return False

        Dim lowerY As Decimal = renderedY - layerCover
        Dim upperY As Decimal = renderedY + layerCover
        Dim targetWithCoverX As Decimal = targetX + direction * layerCover
        If direction * (targetWithCoverX - farFaceX) <= tolerance Then Return False
        ' Cot/vach trong renderer la polygon chu nhat; kiem tra hanh lang qua goi.
        If Not RCB_Render_Ex_Anchor_Cut_Region_Contains_Rectangle(supportRegion, supportLeft, supportRight, lowerY, upperY) Then Return False
        ' Kiem tra TOAN BO phan neo trong dam, ke ca profile va cover tai dau neo.
        Return RCB_Render_Ex_Anchor_Cut_Region_Contains_Rectangle(neighborRegion, Math.Min(farFaceX, targetWithCoverX), Math.Max(farFaceX, targetWithCoverX), lowerY, upperY)
    End Function

    ''' <summary>
    ''' Kiểm tra trên mặt bằng: nhóm có thanh ở góc lồng đai (I, K, K3 từ 2 thanh) chỉ được neo thẳng sang nhịp nhận khi lồng đai nhịp nhận không hẹp hơn lồng đai nhịp chứa thân thanh ở cả hai phía, có xét Dx và đường kính đai.
    ''' </summary>
    ''' <param name="bar">Nhóm thép hoặc mảnh đang neo.</param>
    ''' <param name="supportIndex">Gối giữa mà neo đi qua.</param>
    ''' <param name="isLeftPiece">True khi thân thanh thuộc nhịp bên trái gối và neo đi sang phải.</param>
    ''' <returns>True khi neo thẳng không làm thanh góc ra ngoài lồng đai nhịp nhận; M và nhóm một thanh luôn True.</returns>
    ''' <remarks>Lớp bảo vệ và Ø/2 giống nhau ở hai nhịp nên chỉ so mép bê tông trừ đường kính đai (mm), cùng hệ tọa độ ngang với Has_Cover: mép trái = −Dx, mép phải = B − Dx.</remarks>
    Private Function RCB_Render_Ex_Anchor_Can_Extend_Straight_Ex_Fits_Plan(bar As cSTR_Beam_Bar_Info, supportIndex As Integer, isLeftPiece As Boolean) As Boolean
        Const tolerance As Decimal = 0.001
        If bar Is Nothing OrElse bar.Info Is Nothing Then Return True
        If bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then Return True
        If bar.Info.N < 2 Then Return True
        Dim ownIndex As Integer = If(isLeftPiece, supportIndex - 1, supportIndex)
        Dim receivingIndex As Integer = If(isLeftPiece, supportIndex, supportIndex - 1)
        Dim beams = SYS_ConfigBeam.List_Beam
        If ownIndex < 0 OrElse ownIndex >= beams.Count OrElse receivingIndex < 0 OrElse receivingIndex >= beams.Count Then Return True
        Dim own = beams(ownIndex)
        Dim receiving = beams(receivingIndex)
        Dim ownStirrup As Decimal = RCB_Render_Ex_Anchor_Can_Extend_Straight_Ex_Get_Stirrup_Diameter(own)
        Dim receivingStirrup As Decimal = RCB_Render_Ex_Anchor_Can_Extend_Straight_Ex_Get_Stirrup_Diameter(receiving)
        Dim ownLeft As Decimal = -own.Section.Dx + ownStirrup
        Dim ownRight As Decimal = own.Section.B - own.Section.Dx - ownStirrup
        Dim receivingLeft As Decimal = -receiving.Section.Dx + receivingStirrup
        Dim receivingRight As Decimal = receiving.Section.B - receiving.Section.Dx - receivingStirrup
        If receivingLeft > ownLeft + tolerance Then Return False
        If receivingRight < ownRight - tolerance Then Return False
        Return True
    End Function

    ''' <summary>Lấy đường kính đai lớn nhất (mm) trong các vùng đai của nhịp; 0 khi nhịp chưa có đai.</summary>
    Private Function RCB_Render_Ex_Anchor_Can_Extend_Straight_Ex_Get_Stirrup_Diameter(span As cSTR_RCB_BEAM) As Decimal
        Dim diameter As Decimal = 0D
        If span.StirrupZones Is Nothing Then Return diameter
        For Each zone In span.StirrupZones
            If zone.Info IsNot Nothing Then diameter = Math.Max(diameter, zone.Info.Fi)
        Next
        Return diameter
    End Function

    ''' <summary>Kiểm tra hành lang chữ nhật nằm trong vùng bê tông và không bị cạnh biên cắt qua.</summary>
    Friend Function RCB_Render_Ex_Anchor_Cut_Region_Contains_Rectangle(region As List(Of cSTR_Point), minimumX As Decimal, maximumX As Decimal, minimumY As Decimal, maximumY As Decimal) As Boolean
        Const tolerance As Decimal = 0.001
        If region Is Nothing OrElse region.Count < 4 Then Return False
        If maximumX - minimumX <= 2 * tolerance OrElse maximumY - minimumY <= 2 * tolerance Then Return False
        Dim center As New cSTR_Point((minimumX + maximumX) / 2, (minimumY + maximumY) / 2)
        If Not Check_Point_in_Region(center, region) Then Return False
        For index As Integer = 0 To region.Count - 1
            Dim first = region(index)
            Dim last = region((index + 1) Mod region.Count)
            If first Is Nothing OrElse last Is Nothing Then Return False
            If RCB_Render_Ex_Anchor_Cut_Edge_Intersects_Box(first, last, minimumX + tolerance, maximumX - tolerance, minimumY + tolerance, maximumY - tolerance) Then Return False
        Next
        Return True
    End Function

    ''' <summary>Kiểm tra cạnh biên giao với phần bên trong hành lang chữ nhật theo hai trục.</summary>
    Private Function RCB_Render_Ex_Anchor_Cut_Edge_Intersects_Box(first As cSTR_Point, last As cSTR_Point, minimumX As Decimal, maximumX As Decimal, minimumY As Decimal, maximumY As Decimal) As Boolean
        Dim entry As Decimal = 0
        Dim leaving As Decimal = 1
        If Not RCB_Render_Ex_Anchor_Cut_Clip_Axis(first.X, last.X - first.X, minimumX, maximumX, entry, leaving) Then Return False
        Return RCB_Render_Ex_Anchor_Cut_Clip_Axis(first.Y, last.Y - first.Y, minimumY, maximumY, entry, leaving)
    End Function

    ''' <summary>Thu hẹp khoảng tham số của cạnh theo giới hạn một trục và báo còn phần giao hay không.</summary>
    Private Function RCB_Render_Ex_Anchor_Cut_Clip_Axis(origin As Decimal, delta As Decimal, minimum As Decimal, maximum As Decimal, ByRef entry As Decimal, ByRef leaving As Decimal) As Boolean
        If delta = 0 Then Return origin >= minimum AndAlso origin <= maximum
        Dim first As Decimal = (minimum - origin) / delta
        Dim last As Decimal = (maximum - origin) / delta
        entry = Math.Max(entry, Math.Min(first, last))
        leaving = Math.Min(leaving, Math.Max(first, last))
        Return entry <= leaving
    End Function

    ''' <summary>
    ''' Chuẩn hóa cấu hình và kiểm tra đầu kiểu Kieu2 có gối thực, không neo thủ công để chọn bộ dựng đầu thanh dùng chung cho cả trạng thái bật và tắt neo.
    ''' </summary>
    Friend Function RCB_Render_Ex_Anchor_Should_Use(bar As cSTR_Beam_Bar_Info, isStart As Boolean) As Boolean
        If bar Is Nothing Then
            Return False
        End If
        If SYS_Config_Settings Is Nothing Then
            Return False
        End If
        SYS_Config_Settings.Normalize()
        Dim node As cSTR_Beam_Bar_Node
        If isStart Then
            node = bar.SNode
        Else
            node = bar.ENode
        End If
        If node Is Nothing Then
            Return False
        End If
        If node.AnchorByManual Then
            Return False
        End If
        If node.Type <> ENUM_TYPE_STARTEND.Kieu2 Then
            Return False
        End If
        If node.ID < 0 OrElse node.ID >= SYS_ConfigBeam.List_Support.Count Then
            Return False
        End If

        Dim support As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(node.ID)
        If support Is Nothing OrElse support.section Is Nothing Then
            Return False
        End If
        Return support.type <> ENUM_BeamSupportType.NONE
    End Function

    ''' <summary>
    ''' Tạo đầu neo thẳng hoặc móc tại làn gốc của lớp từ mặt gối và chiều dài yêu cầu; xử lý riêng đầu tự do, console và giới hạn hình học. Làn tránh chồng móc dưới được chọn từ hình thực sau offset/làm tròn.
    ''' </summary>
    Friend Function RCB_Render_Ex_Anchor_Create_Endpoint(bar As cSTR_Beam_Bar_Info, isStart As Boolean, isTop As Boolean, beamBottom As Decimal, beamTop As Decimal) As List(Of cSTR_Point)
        Dim node As cSTR_Beam_Bar_Node
        If isStart Then
            node = bar.SNode
        Else
            node = bar.ENode
        End If

        Dim supportIndex As Integer = node.ID
        Dim support As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(supportIndex)
        Dim supportRegion As List(Of cSTR_Point) = List_Region_Support(supportIndex)
        Dim supportLeft As Decimal = supportRegion.Min(Function(point) point.X)
        Dim supportRight As Decimal = supportRegion.Max(Function(point) point.X)
        Dim baseY As Decimal
        If isTop Then
            baseY = beamTop
        Else
            baseY = beamBottom
        End If

        Dim nearFaceX As Decimal
        Dim farFaceX As Decimal
        Dim horizontalDirection As Decimal
        If isStart Then
            nearFaceX = supportRight
            farFaceX = supportLeft
            horizontalDirection = -1
        Else
            nearFaceX = supportLeft
            farFaceX = supportRight
            horizontalDirection = 1
        End If

        Dim renderCover As Decimal = RCB_Render_Ex_Anchor_Get_Layer_Cover(bar)
        If support.type = ENUM_BeamSupportType.END_BEARING Then
            Return RCB_Render_Ex_Anchor_Create_Free_Endpoint(bar, isStart, isTop, beamBottom, beamTop, renderCover)
        End If
        If support.type = ENUM_BeamSupportType.CONCRETE_SUPPORT Then
            Return New List(Of cSTR_Point) From {New cSTR_Point(nearFaceX, baseY)}
        End If
        If Not SYS_Config_Settings.Anchor.UseRuleBasedAnchorage Then
            Return RCB_Render_Ex_Anchor_Create_Endpoint_Without_Anchorage(isStart, isTop, farFaceX, horizontalDirection, beamBottom, beamTop, renderCover)
        End If
        If support.type = ENUM_BeamSupportType.FREE Then
            Return RCB_Render_Ex_Anchor_Create_Free_Endpoint(bar, isStart, isTop, beamBottom, beamTop, renderCover)
        End If

        Dim layerCover As Decimal = renderCover
        Dim anchorBendX As Decimal = farFaceX - horizontalDirection * (layerCover - renderCover)
        Dim requiredLength As Decimal = RCB_Render_Ex_Anchor_Get_Required_Length(bar, supportIndex, isTop)
        ' Neo cột mái dùng mốc đứng riêng thì giữ quy tắc đã chọn.
        Dim usesRoofVerticalOrigin As Boolean = isTop AndAlso support.type = ENUM_BeamSupportType.COLUMN_TOP AndAlso
            SYS_Config_Settings.Anchor.RoofColumnAnchorOrigin <> ENUM_RCB_RoofColumnAnchorOrigin.InnerSupportFace
        If Not usesRoofVerticalOrigin AndAlso requiredLength > Math.Abs(farFaceX - nearFaceX) - layerCover Then
            Dim renderedY As Decimal = baseY + If(isTop, -renderCover, renderCover)
            If RCB_Render_Ex_Anchor_Can_Extend_Straight(bar, supportIndex, Not isStart, renderedY, requiredLength, layerCover) Then
                Return New List(Of cSTR_Point) From {New cSTR_Point(nearFaceX + horizontalDirection * requiredLength, baseY)}
            End If
        End If

        Dim physicalHookLength As Decimal
        Dim hookRequired As Boolean
        Dim hasHook As Boolean = RCB_Render_Ex_Anchor_Try_Get_Physical_Hook_Length(bar, supportIndex, layerCover, beamBottom, beamTop, requiredLength, physicalHookLength, hookRequired)
        If hasHook Then
            Dim rawHookLength As Decimal = physicalHookLength + renderCover
            Return RCB_Render_Ex_Anchor_Create_Hooked_Endpoint(isStart, isTop, anchorBendX, baseY, rawHookLength)
        End If

        If hookRequired Then
            Dim cappedEndX As Decimal = farFaceX - horizontalDirection * layerCover
            Return New List(Of cSTR_Point) From {New cSTR_Point(cappedEndX, baseY)}
        End If

        If support.type = ENUM_BeamSupportType.CONSOLE Then
            Dim straightEndX As Decimal = farFaceX - horizontalDirection * layerCover
            Return New List(Of cSTR_Point) From {New cSTR_Point(straightEndX, baseY)}
        End If
        If requiredLength <= 0 Then
            Return New List(Of cSTR_Point) From {New cSTR_Point(nearFaceX, baseY)}
        End If

        Dim straightAnchorX As Decimal = nearFaceX + horizontalDirection * requiredLength
        Return New List(Of cSTR_Point) From {New cSTR_Point(straightAnchorX, baseY)}
    End Function

    ''' <summary>
    ''' Tạo đầu thanh khi tắt neo: thép dưới chạy thẳng và chừa lớp bảo vệ tại mặt xa của gối; thép trên bắt đầu bẻ tại mặt gối để bước offset chỉ áp dụng lớp bảo vệ một lần, rồi dừng tại cao độ thép chính lớp 1 phía dưới.
    ''' </summary>
    Private Function RCB_Render_Ex_Anchor_Create_Endpoint_Without_Anchorage(isStart As Boolean, isTop As Boolean, farFaceX As Decimal, horizontalDirection As Decimal, beamBottom As Decimal, beamTop As Decimal, renderCover As Decimal) As List(Of cSTR_Point)
        If Not isTop Then
            Dim endpointX As Decimal = farFaceX - horizontalDirection * renderCover
            Return New List(Of cSTR_Point) From {New cSTR_Point(endpointX, beamBottom)}
        End If

        Dim beamHeight As Decimal = Math.Max(0, beamTop - beamBottom)
        Dim bottomMainLayerCover As Decimal = Get_Rebar_Fabrication_Cover()
        If renderCover > bottomMainLayerCover Then bottomMainLayerCover *= 2D
        Dim hookLength As Decimal = Math.Max(0, beamHeight - bottomMainLayerCover)
        Return RCB_Render_Ex_Anchor_Create_Hooked_Endpoint(isStart, True, farFaceX, beamTop, hookLength)
    End Function

    ''' <summary>
    ''' Tạo đầu thanh tại mép dầm tự do; thép trên thuộc lớp được phép uốn có móc theo chiều cao dầm, các trường hợp khác trả đầu thẳng có lớp bảo vệ.
    ''' </summary>
    Private Function RCB_Render_Ex_Anchor_Create_Free_Endpoint(bar As cSTR_Beam_Bar_Info, isStart As Boolean, isTop As Boolean, beamBottom As Decimal, beamTop As Decimal, renderCover As Decimal) As List(Of cSTR_Point)
        Dim endpointX As Decimal = RCB_Render_Ex_Anchor_Get_Beam_Endpoint_X(bar, isStart, isTop)
        Dim horizontalDirection As Decimal = If(isStart, -1, 1)
        Dim baseY As Decimal = If(isTop, beamTop, beamBottom)
        Dim bendThisLayer As Boolean = RCB_Render_Ex_Anchor_Should_Bend_Cantilever_Layer(bar)
        If Not isTop OrElse Not bendThisLayer Then
            Dim straightEndX As Decimal = endpointX - horizontalDirection * renderCover
            Return New List(Of cSTR_Point) From {New cSTR_Point(straightEndX, baseY)}
        End If

        Dim beamHeight As Decimal = Math.Max(0, beamTop - beamBottom)
        Dim rawHookLength As Decimal = Math.Max(0, beamHeight - 2 * Get_Rebar_Fabrication_Cover())
        Return RCB_Render_Ex_Anchor_Create_Hooked_Endpoint(isStart, True, endpointX, baseY, rawHookLength)
    End Function

    ''' <summary>
    ''' Lấy hoành độ đầu hoặc cuối của biên trên/dưới ở nhịp tương ứng với đầu thanh, giới hạn chỉ số nhịp trong danh sách hiện hành.
    ''' </summary>
    Private Function RCB_Render_Ex_Anchor_Get_Beam_Endpoint_X(bar As cSTR_Beam_Bar_Info, isStart As Boolean, isTop As Boolean) As Decimal
        Dim node As cSTR_Beam_Bar_Node = If(isStart, bar.SNode, bar.ENode)
        Dim spanIndex As Integer
        If isStart Then
            spanIndex = Math.Min(SYS_ConfigBeam.List_Beam.Count - 1, Math.Max(0, node.ID))
        Else
            spanIndex = Math.Min(SYS_ConfigBeam.List_Beam.Count - 1, Math.Max(0, node.ID - 1))
        End If
        Dim spanId As Integer = SYS_ConfigBeam.List_Beam(spanIndex).id
        Dim segments As List(Of cSTR_RCB_Segment)
        If isTop Then
            segments = List_Segment_Top.Where(Function(segment) segment.region_id = spanId).ToList()
        Else
            segments = List_Segment_Bottom.Where(Function(segment) segment.region_id = spanId).ToList()
        End If
        If isStart Then
            Return segments.First().StartPoint.X
        End If
        Return segments.Last().EndPoint.X
    End Function

    ''' <summary>
    ''' Tạo cặp điểm góc uốn và đầu móc đứng theo phía thép trên/dưới, sắp thứ tự phù hợp khi ghép vào đầu hoặc cuối đường thanh.
    ''' </summary>
    Private Function RCB_Render_Ex_Anchor_Create_Hooked_Endpoint(isStart As Boolean, isTop As Boolean, bendX As Decimal, baseY As Decimal, hookLength As Decimal) As List(Of cSTR_Point)
        Dim verticalDirection As Decimal
        If isTop Then
            verticalDirection = -1
        Else
            verticalDirection = 1
        End If
        Dim bendPoint As New cSTR_Point(bendX, baseY)
        Dim hookPoint As New cSTR_Point(bendX, baseY + verticalDirection * hookLength)
        If isStart Then
            Return New List(Of cSTR_Point) From {hookPoint, bendPoint}
        End If
        Return New List(Of cSTR_Point) From {bendPoint, hookPoint}
    End Function

    ''' <summary>Trả khoảng lùi theo lớp I/M, K hoặc K3 cho hình gia công hoặc hình đứng.</summary>
    Friend Function RCB_Render_Ex_Anchor_Get_Layer_Cover(bar As cSTR_Beam_Bar_Info, Optional forDrawing As Boolean = False) As Decimal
        Dim cover As Decimal = Get_Rebar_Fabrication_Cover()
        If forDrawing Then cover = SYS_Config_Settings.DrawScale
        Select Case bar.Loc_ID
            Case ENUM_Beam_Bar_Loc.K_BAR
                Return 2D * cover
            Case ENUM_Beam_Bar_Loc.K3_BAR
                Return 3D * cover
            Case Else
                Return cover
        End Select
    End Function

    Friend Function Get_Rebar_Fabrication_Cover() As Decimal
        If SYS_ConfigBeam IsNot Nothing AndAlso SYS_ConfigBeam.IsFoundationBeam Then
            Return kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanMong
        End If
        Return kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
    End Function

    ''' <summary>Tính chiều dài mảnh dưới trên bản thử riêng rồi kiểm tra móc sau làm tròn với thép trên đã hoàn tất; khi chồng chỉ đổi làn trên đường chưa làm tròn để không cộng dồn phần bù của lượt bị loại. Chỉ nhận hình học và chiều dài của lượt hợp lệ, không sửa model nguồn.</summary>
    Friend Sub Process_Bottom_Anchorage(bar As cSTR_Beam_Bar_Info, piece As cSTR_Beam_Bar_Rendered_Segment, points As List(Of cSTR_Point), hasStartHook As Boolean, hasEndHook As Boolean, preserveProfileAnchorage As Boolean, roundingCandidates As List(Of Func(Of Decimal, List(Of cSTR_Point))), isFirstPiece As Boolean, isLastPiece As Boolean)
        Dim originalLength As Decimal = bar.Length_ORG
        Dim originalCutLength As Decimal = bar.Length_CutRebar
        Dim maximumWidth As Decimal = 0D
        For Each region In List_Region_Support
            If region IsNot Nothing AndAlso region.Count > 0 Then
                maximumWidth = Math.Max(maximumWidth, region.Max(Function(point) point.X) - region.Min(Function(point) point.X))
            End If
        Next
        Dim cover As Decimal = Get_Rebar_Fabrication_Cover()
        If cover <= 0D Then
            Process_Bottom_Anchorage_Ex_Throw_Error(bar.id, "khoảng cách làn neo phải lớn hơn 0.")
        End If
        Dim maximumAttempts As Integer = CInt(Math.Ceiling(maximumWidth / cover)) + 2
        Dim checkedCandidates As New List(Of Func(Of Decimal, List(Of cSTR_Point)))()
        If roundingCandidates IsNot Nothing Then
            For Each buildCandidate In roundingCandidates
                Dim sourceBuilder = buildCandidate
                checkedCandidates.Add(Function(extension) Process_Bottom_Anchorage_Ex_Build_Candidate(sourceBuilder, extension, bar, piece, hasStartHook, hasEndHook, isFirstPiece, isLastPiece, maximumAttempts))
            Next
        End If
        Dim lanePoints = points.Select(Function(point) New cSTR_Point(point.X, point.Y)).ToList()
        For attempt As Integer = 0 To maximumAttempts
            Dim trialPoints = lanePoints.Select(Function(point) New cSTR_Point(point.X, point.Y)).ToList()
            bar.Length_ORG = originalLength
            bar.Length_CutRebar = originalCutLength
            clsRCB_RebarLength.Process_Piece(bar, piece, trialPoints, SYS_Config_Settings.RebarLength, hasStartHook, hasEndHook, preserveProfileAnchorage, checkedCandidates)
            Dim startMoved As Boolean = Process_Bottom_Anchorage_Ex_Resolve_End(bar, piece, lanePoints, True, hasStartHook, isFirstPiece, trialPoints)
            Dim endMoved As Boolean = Process_Bottom_Anchorage_Ex_Resolve_End(bar, piece, lanePoints, False, hasEndHook, isLastPiece, trialPoints)
            If Not startMoved AndAlso Not endMoved Then
                points.Clear()
                points.AddRange(trialPoints)
                Return
            End If
        Next
        Process_Bottom_Anchorage_Ex_Throw_Error(bar.id, "không tìm được làn móc dưới hợp lệ sau khi tính lại chiều dài.")
    End Sub

    ''' <summary>Dựng ứng viên bù chiều dài bằng builder hiện có rồi áp dụng cùng bộ chọn móc dưới; không để builder khôi phục làn cũ ở đầu thường khi đầu đối diện có neo profile hoặc gối đổ bê tông.</summary>
    Private Function Process_Bottom_Anchorage_Ex_Build_Candidate(buildCandidate As Func(Of Decimal, List(Of cSTR_Point)), extension As Decimal, bar As cSTR_Beam_Bar_Info, piece As cSTR_Beam_Bar_Rendered_Segment, hasStartHook As Boolean, hasEndHook As Boolean, isFirstPiece As Boolean, isLastPiece As Boolean, maximumAttempts As Integer) As List(Of cSTR_Point)
        Dim builtPoints = buildCandidate(extension)
        Dim candidate = builtPoints.Select(Function(point) New cSTR_Point(point.X, point.Y)).ToList()
        For attempt As Integer = 0 To maximumAttempts
            Dim startMoved As Boolean = Process_Bottom_Anchorage_Ex_Resolve_End(bar, piece, candidate, True, hasStartHook, isFirstPiece, keepRoundingExtension:=True)
            Dim endMoved As Boolean = Process_Bottom_Anchorage_Ex_Resolve_End(bar, piece, candidate, False, hasEndHook, isLastPiece, keepRoundingExtension:=True)
            If Not startMoved AndAlso Not endMoved Then
                Return candidate
            End If
        Next
        Process_Bottom_Anchorage_Ex_Throw_Error(bar.id, "ứng viên bù làm tròn không còn làn móc dưới hợp lệ.")
        Return Nothing
    End Function

    ''' <summary>Đổi làn riêng móc dưới bị chồng. Với ứng viên bù, giữ phần tăng của chính móc đó nếu tuyến mới vẫn nằm trong lớp bảo vệ.</summary>
    Private Function Process_Bottom_Anchorage_Ex_Resolve_End(bar As cSTR_Beam_Bar_Info, piece As cSTR_Beam_Bar_Rendered_Segment, points As List(Of cSTR_Point), isStart As Boolean, hasDisplayHook As Boolean, isSourceEnd As Boolean, Optional collisionPoints As List(Of cSTR_Point) = Nothing, Optional keepRoundingExtension As Boolean = False) As Boolean
        If points Is Nothing OrElse points.Count < 3 Then Return False
        Dim tipIndex As Integer = points.Count - 1
        Dim bendIndex As Integer = tipIndex - 1
        Dim bodyIndex As Integer = bendIndex - 1
        If isStart Then
            tipIndex = 0
            If hasDisplayHook Then tipIndex = 1
            bendIndex = tipIndex + 1
            bodyIndex = bendIndex + 1
        ElseIf hasDisplayHook Then
            tipIndex -= 1
            bendIndex = tipIndex - 1
            bodyIndex = bendIndex - 1
        End If
        If bodyIndex < 0 OrElse bodyIndex >= points.Count Then Return False
        Dim tip As cSTR_Point = points(tipIndex)
        Dim bend As cSTR_Point = points(bendIndex)
        If Not tip.X.KCS_Equals(bend.X, 0.001D) OrElse tip.Y <= bend.Y + 0.001D Then Return False
        If collisionPoints Is Nothing Then collisionPoints = points
        Dim collisionTipIndex As Integer = tipIndex
        Dim collisionBendIndex As Integer = bendIndex
        If Not isStart Then
            collisionTipIndex = collisionPoints.Count - 1
            If hasDisplayHook Then collisionTipIndex -= 1
            collisionBendIndex = collisionTipIndex - 1
        End If
        If collisionTipIndex < 0 OrElse collisionTipIndex >= collisionPoints.Count OrElse collisionBendIndex < 0 OrElse collisionBendIndex >= collisionPoints.Count Then Return False
        Dim hook As New List(Of cSTR_Point) From {collisionPoints(collisionTipIndex), collisionPoints(collisionBendIndex)}
        If Not Process_Bottom_Anchorage_Ex_Overlaps_Top(hook, bar) Then Return False
        If If(isStart, piece.HasManualPieceStart, piece.HasManualPieceEnd) Then
            Process_Bottom_Anchorage_Ex_Throw_Error(bar.id, "móc dưới nhập riêng của mảnh đang chồng móc trên.")
        End If

        Dim node As cSTR_Beam_Bar_Node = bar.ENode
        If isStart Then node = bar.SNode
        If isSourceEnd AndAlso node IsNot Nothing Then
            If node.AnchorByManual OrElse node.L1_User > 0D OrElse node.L2_User > 0D OrElse node.Type <> ENUM_TYPE_STARTEND.Kieu2 Then
                Process_Bottom_Anchorage_Ex_Throw_Error(bar.id, "móc dưới nhập riêng đang chồng móc trên; giữ nguyên dữ liệu neo thủ công.")
            End If
        End If
        Dim hasFixedProfileEnd As Boolean = piece.AlignedEndAnchorage > 0D OrElse piece.UseEndBoundaryAnchorage OrElse piece.ConcreteEndSupportIndex >= 0
        If isStart Then
            hasFixedProfileEnd = piece.AlignedStartAnchorage > 0D OrElse piece.UseStartBoundaryAnchorage OrElse piece.ConcreteStartSupportIndex >= 0
        End If
        If hasFixedProfileEnd Then
            Process_Bottom_Anchorage_Ex_Throw_Error(bar.id, "neo theo profile hoặc gối đổ bê tông còn chồng móc trên sau khi dựng và làm tròn; không tự dịch tuyến neo đã ràng buộc.")
        End If

        Dim supportIndex As Integer = Process_Bottom_Anchorage_Ex_Find_Support(bend)
        If supportIndex < 0 Then
            Process_Bottom_Anchorage_Ex_Throw_Error(bar.id, "không xác định được gối chứa móc dưới để tính lại neo.")
        End If
        Dim supportRegion = List_Region_Support(supportIndex)
        Dim leftFace As Decimal = supportRegion.Min(Function(point) point.X)
        Dim rightFace As Decimal = supportRegion.Max(Function(point) point.X)
        Dim laneStep As Decimal = Get_Rebar_Fabrication_Cover()
        Dim nextX As Decimal = bend.X - laneStep
        If isStart Then nextX = bend.X + laneStep
        Dim renderCover As Decimal = RCB_Render_Ex_Anchor_Get_Layer_Cover(bar)
        If nextX < leftFace + renderCover - 0.001D OrElse nextX > rightFace - renderCover + 0.001D Then
            Process_Bottom_Anchorage_Ex_Throw_Error(bar.id, $"gối {supportIndex + 1} không còn làn bên trong đủ lớp bảo vệ cho móc dưới.")
        End If
        If (isStart AndAlso nextX >= points(bodyIndex).X - 0.001D) OrElse (Not isStart AndAlso nextX <= points(bodyIndex).X + 0.001D) Then
            Process_Bottom_Anchorage_Ex_Throw_Error(bar.id, "phần thân còn lại không đủ chỗ để lùi riêng điểm bẻ móc dưới.")
        End If
        Dim layerCover As Decimal = rightFace - nextX
        If isStart Then layerCover = nextX - leftFace
        Dim beamBottom As Decimal = bend.Y - renderCover
        Dim beamTop As Decimal = supportRegion.Max(Function(point) point.Y)
        Dim requiredLength As Decimal = RCB_Render_Ex_Anchor_Get_Required_Length(bar, supportIndex, False)
        Dim hookLength As Decimal
        Dim hookRequired As Boolean
        If Not RCB_Render_Ex_Anchor_Try_Get_Physical_Hook_Length(bar, supportIndex, layerCover, beamBottom, beamTop, requiredLength, hookLength, hookRequired) Then
            Process_Bottom_Anchorage_Ex_Throw_Error(bar.id, "không tính được chiều dài móc dưới tại làn neo mới.")
        End If
        Dim roundingExtension As Decimal = 0D
        If keepRoundingExtension Then
            'Đo phần bù trên làn cũ trước khi thay móc bằng chiều dài neo tối thiểu ở làn mới.
            Dim previousCover As Decimal = rightFace - bend.X
            If isStart Then previousCover = bend.X - leftFace
            Dim previousHookLength As Decimal
            If RCB_Render_Ex_Anchor_Try_Get_Physical_Hook_Length(bar, supportIndex, previousCover, beamBottom, beamTop, requiredLength, previousHookLength, hookRequired) Then
                roundingExtension = Math.Max(0D, tip.Y - bend.Y - previousHookLength)
            End If
        End If
        Dim newTip As New cSTR_Point(nextX, bend.Y + hookLength)
        points(tipIndex) = newTip
        points(bendIndex) = New cSTR_Point(nextX, bend.Y)
        If hasDisplayHook Then
            Dim displayIndex As Integer = points.Count - 1
            If isStart Then displayIndex = 0
            Dim displayPoint As cSTR_Point = points(displayIndex)
            points(displayIndex) = New cSTR_Point(displayPoint.X + newTip.X - tip.X, displayPoint.Y + newTip.Y - tip.Y)
        End If
        If roundingExtension > 0.001D Then
            Dim extended = molRender_Span.RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Extend_Opposite_End(points, roundingExtension, renderCover, isStart, hasDisplayHook, bar)
            points(tipIndex) = extended(tipIndex)
            If hasDisplayHook Then
                Dim displayIndex As Integer = points.Count - 1
                If isStart Then displayIndex = 0
                points(displayIndex) = extended(displayIndex)
            End If
        End If
        Return True
    End Function

    ''' <summary>Tìm gối thường chứa điểm bẻ dưới theo hình học thực; đầu CUT dùng cùng tra cứu, không phụ thuộc thứ tự thanh hoặc ID đầu nguồn của mảnh.</summary>
    Private Function Process_Bottom_Anchorage_Ex_Find_Support(bend As cSTR_Point) As Integer
        For supportIndex As Integer = 0 To List_Region_Support.Count - 1
            Dim support = SYS_ConfigBeam.List_Support(supportIndex)
            If support.type = ENUM_BeamSupportType.NONE OrElse support.type = ENUM_BeamSupportType.FREE OrElse support.type = ENUM_BeamSupportType.END_BEARING OrElse support.type = ENUM_BeamSupportType.CONCRETE_SUPPORT Then Continue For
            Dim region = List_Region_Support(supportIndex)
            If region Is Nothing OrElse region.Count = 0 Then Continue For
            Dim minimumX As Decimal = region.Min(Function(point) point.X)
            Dim maximumX As Decimal = region.Max(Function(point) point.X)
            Dim minimumY As Decimal = region.Min(Function(point) point.Y)
            Dim maximumY As Decimal = region.Max(Function(point) point.Y)
            If bend.X >= minimumX - 0.001D AndAlso bend.X <= maximumX + 0.001D AndAlso bend.Y >= minimumY - 0.001D AndAlso bend.Y <= maximumY + 0.001D Then
                Return supportIndex
            End If
        Next
        Return -1
    End Function

    ''' <summary>So sánh móc đứng ứng viên với hình gia công thép trên đã hoàn tất offset/làm tròn; chỉ xét cùng X và khoảng đứng giao lớn hơn 0,001 mm, bỏ mảnh ẩn hoặc chưa dựng.</summary>
    Private Function Process_Bottom_Anchorage_Ex_Overlaps_Top(candidate As List(Of cSTR_Point), Optional currentBar As cSTR_Beam_Bar_Info = Nothing) As Boolean
        For Each rendered In List_Beam_Rebar_Rendered
            Dim topBar = SYS_ConfigBeam.Design.FirstOrDefault(Function(item) item.id = rendered.bar_id)
            If topBar IsNot Nothing AndAlso topBar.Layer_ID <> ENUM_Beam_Bar_Layer.TOP Then
                If currentBar Is Nothing Then Continue For
                If topBar.id = currentBar.id Then Continue For
                If CInt(topBar.Loc_ID) <= 1 AndAlso CInt(currentBar.Loc_ID) <= 1 Then Continue For
            End If
            If topBar Is Nothing Then Continue For
            For Each piece In rendered.Segment_List
                Dim points = If(piece.FabricationPoints, piece.RenderPoints)
                If points Is Nothing OrElse points.Count < 2 Then Continue For
                Dim firstPhysicalIndex As Integer = 0
                Dim lastPhysicalIndex As Integer = points.Count - 1
                If piece.HasDisplayStartHook Then firstPhysicalIndex += 1
                If piece.HasDisplayEndHook Then lastPhysicalIndex -= 1
                For topIndex As Integer = firstPhysicalIndex + 1 To lastPhysicalIndex
                    Dim first = points(topIndex - 1)
                    Dim last = points(topIndex)
                    If Not first.X.KCS_Equals(last.X, 0.001D) Then Continue For
                    For candidateIndex As Integer = 1 To candidate.Count - 1
                        Dim candidateFirst = candidate(candidateIndex - 1)
                        Dim candidateLast = candidate(candidateIndex)
                        If Not candidateFirst.X.KCS_Equals(candidateLast.X, 0.001D) OrElse Not candidateFirst.X.KCS_Equals(first.X, 0.001D) Then Continue For
                        If RCB_Render_Ex_Anchor_Intervals_Overlap(Math.Min(first.Y, last.Y), Math.Max(first.Y, last.Y), Math.Min(candidateFirst.Y, candidateLast.Y), Math.Max(candidateFirst.Y, candidateLast.Y)) Then
                            Return True
                        End If
                    Next
                Next
            Next
        Next
        Return False
    End Function

    ''' <summary>Trả lỗi bố trí neo qua danh sách nghiệp vụ để caller hủy toàn bộ kết quả render; không thay dữ liệu nguồn hoặc hiển thị thông báo tại module.</summary>
    Private Sub Process_Bottom_Anchorage_Ex_Throw_Error(barId As Integer, detail As String)
        Dim msg_error As New List(Of String)()
        msg_error.Clear()
        msg_error.Add($"Thanh thép {barId}: {detail}")
        Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
    End Sub

    ''' <summary>
    ''' Kiểm tra hai khoảng cao độ móc có phần giao lớn hơn dung sai 0,001 để phát hiện xung đột giữa các làn neo.
    ''' </summary>
    Private Function RCB_Render_Ex_Anchor_Intervals_Overlap(firstMinimum As Decimal, firstMaximum As Decimal, secondMinimum As Decimal, secondMaximum As Decimal) As Boolean
        Dim overlap As Decimal = Math.Min(firstMaximum, secondMaximum) - Math.Max(firstMinimum, secondMinimum)
        Return overlap > 0.001
    End Function

    ''' <summary>
    ''' Lấy cao độ biên trên/dưới ở đầu nhịp tiếp giáp gối qua ByRef; trả False khi chỉ số nhịp ngoài phạm vi hoặc cache biên chưa có dữ liệu.
    ''' </summary>
    Private Function RCB_Render_Ex_Anchor_Try_Get_Beam_Limits(isStart As Boolean, supportIndex As Integer, ByRef beamBottom As Decimal, ByRef beamTop As Decimal) As Boolean
        Dim spanIndex As Integer
        If isStart Then
            spanIndex = supportIndex
        Else
            spanIndex = supportIndex - 1
        End If
        If spanIndex < 0 OrElse spanIndex >= SYS_ConfigBeam.List_Beam.Count Then
            Return False
        End If

        Dim spanId As Integer = SYS_ConfigBeam.List_Beam(spanIndex).id
        Dim topSegments As List(Of cSTR_RCB_Segment) = List_Segment_Top.Where(Function(segment) segment.region_id = spanId).ToList()
        Dim bottomSegments As List(Of cSTR_RCB_Segment) = List_Segment_Bottom.Where(Function(segment) segment.region_id = spanId).ToList()
        If topSegments.Count = 0 OrElse bottomSegments.Count = 0 Then
            Return False
        End If
        beamTop = RCB_Render_Ex_Type1_Recess_Face_Point(topSegments, isStart).Y
        beamBottom = RCB_Render_Ex_Type1_Recess_Face_Point(bottomSegments, isStart).Y
        Return True
    End Function

    ''' <summary>Cho phép tuyến nhấn xuyên gối có bê tông trong phần còn đủ ABV; không mở đường qua gối đổ bê tông hoặc tự sửa cao độ nhịp kề.</summary>
    Friend Function RCB_Render_Ex_Type1_Recess_Support_Limit(bar As cSTR_Beam_Bar_Info, spanIndex As Integer, isStart As Boolean, isTop As Boolean, baseY As Decimal, cover As Decimal) As Decimal
        Dim supportIndex As Integer = spanIndex + 1
        Dim adjacentSpan As Integer = spanIndex + 1
        If isStart Then
            supportIndex = spanIndex
            adjacentSpan = spanIndex - 1
        End If
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        Dim support = SYS_ConfigBeam.List_Support(supportIndex)
        Select Case support.type
            Case ENUM_BeamSupportType.COLUMN, ENUM_BeamSupportType.COLUMN_TOP, ENUM_BeamSupportType.WALL, ENUM_BeamSupportType.BEAM, ENUM_BeamSupportType.CONSOLE
            Case Else
                msg_error.Add($"Thanh thép {bar.id}: không thể chuyển tiếp hạ cốt xuyên loại gối này; không cho thép vượt biên hoặc xuyên gối đổ bê tông.")
        End Select
        If adjacentSpan < 0 OrElse adjacentSpan >= SYS_ConfigBeam.List_Beam.Count Then
            msg_error.Add($"Thanh thép {bar.id}: không có nhịp kề để chuyển tiếp qua gối.")
        End If
        If msg_error.Count > 0 Then
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        Dim boundary As List(Of cSTR_RCB_Segment) = List_Segment_Bottom
        If isTop Then
            boundary = List_Segment_Top
        End If
        Dim adjacentId As Integer = SYS_ConfigBeam.List_Beam(adjacentSpan).id
        Dim segments = boundary.Where(Function(segment) segment.region_id = adjacentId).ToList()
        Dim adjacentPoint = RCB_Render_Ex_Type1_Recess_Face_Point(segments, Not isStart)
        If Not adjacentPoint.Y.KCS_Equals(baseY, 0.001D) Then
            msg_error.Add($"Thanh thép {bar.id}: cao độ nhịp kề không trùng đầu tuyến 6×|L3| tại gối {supportIndex + 1}; không tự dịch thép hoặc thay bê tông.")
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        Dim region = List_Region_Support(supportIndex)
        If isStart Then
            Return region.Min(Function(point) point.X) + cover
        End If
        Return region.Max(Function(point) point.X) - cover
    End Function

    ''' <summary>Kiểm tra cạnh thép và neo trong gối kề vùng nhấn theo miền bê tông thực, trừ ABV trên/dưới; mặt nối nhịp không phải mặt ngoài của cột.</summary>
    Friend Sub RCB_Render_Ex_Validate_Type1_Recess_Support_Cover(bar As cSTR_Beam_Bar_Info, points As List(Of cSTR_Point), cover As Decimal, hasStartHook As Boolean, hasEndHook As Boolean)
        Dim firstEdge As Integer = 1
        Dim lastEdge As Integer = points.Count - 1
        If hasStartHook Then
            firstEdge += 1
        End If
        If hasEndHook Then
            lastEdge -= 1
        End If
        Dim checkedSupports As New HashSet(Of Integer)
        For spanIndex As Integer = 0 To SYS_ConfigBeam.List_Beam.Count - 1
            Dim span = SYS_ConfigBeam.List_Beam(spanIndex)
            Dim top = List_Segment_Top.Where(Function(segment) segment.region_id = span.id).ToList()
            Dim leftX As Decimal = top.First().StartPoint.X
            Dim rightX As Decimal = top.Last().EndPoint.X
            For Each profile In span.List_Profile.Where(Function(item) item.IsType1Recess)
                Dim fullEnd As Decimal = profile.EndPoint
                If profile.UseChamfer45 Then fullEnd += 2D * Math.Max(Math.Abs(profile.Top), Math.Abs(profile.Bottom))
                For Each isStart As Boolean In New Boolean() {True, False}
                    Dim supportIndex As Integer = spanIndex + 1
                    Dim atFace As Boolean = (leftX + fullEnd).KCS_Equals(rightX, 0.001D)
                    If isStart Then
                        supportIndex = spanIndex
                        atFace = profile.StartPoint.KCS_Equals(0D, 0.001D)
                    End If
                    If Not atFace OrElse Not checkedSupports.Add(supportIndex) Then
                        Continue For
                    End If
                    Select Case SYS_ConfigBeam.List_Support(supportIndex).type
                        Case ENUM_BeamSupportType.COLUMN, ENUM_BeamSupportType.COLUMN_TOP, ENUM_BeamSupportType.WALL, ENUM_BeamSupportType.BEAM, ENUM_BeamSupportType.CONSOLE
                        Case Else
                            Continue For
                    End Select
                    Dim region = List_Region_Support(supportIndex)
                    Dim minimumX As Decimal = region.Min(Function(point) point.X)
                    Dim maximumX As Decimal = region.Max(Function(point) point.X)
                    Dim minimumY As Decimal = region.Min(Function(point) point.Y) + cover
                    Dim maximumY As Decimal = region.Max(Function(point) point.Y) - cover
                    For index As Integer = firstEdge To lastEdge
                        Dim edge As New cSTR_Line(points(index - 1), points(index))
                        Dim fromX As Decimal = Math.Max(minimumX, Math.Min(edge.X1, edge.X2))
                        Dim toX As Decimal = Math.Min(maximumX, Math.Max(edge.X1, edge.X2))
                        If fromX > toX Then
                            Continue For
                        End If
                        Dim first As cSTR_Point = edge.Get_P1
                        Dim last As cSTR_Point = edge.Get_P2
                        If edge.X1 <> edge.X2 Then
                            first = New cSTR_Point(fromX, edge.Get_Y_by_X(fromX))
                            last = New cSTR_Point(toX, edge.Get_Y_by_X(toX))
                        End If
                        Dim minY As Decimal = Math.Min(first.Y, last.Y)
                        Dim maxY As Decimal = Math.Max(first.Y, last.Y)
                        Dim boxLeft As Decimal = Math.Max(minimumX, fromX - 0.01D)
                        Dim boxRight As Decimal = Math.Min(maximumX, toX + 0.01D)
                        If minY < minimumY - 0.001D OrElse maxY > maximumY + 0.001D OrElse Not RCB_Render_Ex_Anchor_Cut_Region_Contains_Rectangle(region, boxLeft, boxRight, minY - cover, maxY + cover) Then
                            Dim msg_error As New List(Of String)
                            msg_error.Clear()
                            msg_error.Add($"Thanh thép {bar.id}: chuyển tiếp hoặc neo hạ cốt tại gối {supportIndex + 1} vượt ABV {cover}; giữ nguyên bê tông và chiều dài neo yêu cầu.")
                            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
                        End If
                    Next
                    RCB_Render_Ex_Validate_Type1_Recess_Support_Cover_Ex_Minimum_Neo(bar, points, supportIndex, firstEdge, lastEdge)
                Next
            Next
        Next
    End Sub

    ''' <summary>Đo neo tự động từ mặt gối tới đầu thanh trên đường thực đã offset; bỏ mũi M và không nhận chiều dài thân trong nhịp làm neo.</summary>
    Private Sub RCB_Render_Ex_Validate_Type1_Recess_Support_Cover_Ex_Minimum_Neo(bar As cSTR_Beam_Bar_Info, points As List(Of cSTR_Point), supportIndex As Integer, firstEdge As Integer, lastEdge As Integer)
        If Not SYS_Config_Settings.Anchor.UseRuleBasedAnchorage Then
            Return
        End If
        Dim region = List_Region_Support(supportIndex)
        For Each isStart As Boolean In New Boolean() {True, False}
            Dim node As cSTR_Beam_Bar_Node = bar.ENode
            Dim faceX As Decimal = region.Min(Function(point) point.X)
            Dim fromIndex As Integer = lastEdge
            Dim toIndex As Integer = firstEdge - 1
            Dim direction As Integer = -1
            If isStart Then
                node = bar.SNode
                faceX = region.Max(Function(point) point.X)
                fromIndex = firstEdge - 1
                toIndex = lastEdge
                direction = 1
            End If
            If node.AnchorByManual OrElse Not RCB_Render_Ex_Anchor_Node_Is_At_Support(node, supportIndex) Then
                Continue For
            End If
            If (isStart AndAlso points(fromIndex).X > faceX + 0.001D) OrElse (Not isStart AndAlso points(fromIndex).X < faceX - 0.001D) Then
                Continue For
            End If
            Dim length As Decimal = 0D
            Dim foundFace As Boolean = False
            For index As Integer = fromIndex To toIndex - direction Step direction
                Dim first = points(index)
                Dim last = points(index + direction)
                If (isStart AndAlso last.X >= faceX) OrElse (Not isStart AndAlso last.X <= faceX) Then
                    Dim edge As New cSTR_Line(first, last)
                    Dim joint As New cSTR_Point(faceX, last.Y)
                    If first.X <> last.X Then
                        joint.Y = edge.Get_Y_by_X(faceX)
                    End If
                    length += Return_Khoang_Cach(first, joint)
                    foundFace = True
                    Exit For
                End If
                length += Return_Khoang_Cach(first, last)
            Next
            Dim required As Decimal = RCB_Render_Ex_Anchor_Get_Required_Length(bar, supportIndex, bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP)
            If foundFace AndAlso length + 0.001D < required Then
                Dim msg_error As New List(Of String)
                msg_error.Clear()
                msg_error.Add($"Thanh thép {bar.id}: neo tại gối {supportIndex + 1} chỉ có {length:0.###} mm, cần ít nhất {required:0.###} mm từ mặt gối; không rút ngắn neo để hạ cốt.")
                Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
            End If
        Next
    End Sub

    ''' <summary>
    ''' Tính chiều dài neo từ đường kính và hệ số theo loại gối/lớp, cộng hệ số gia cường khi thanh I có thép K cùng lớp phủ qua gối.
    ''' </summary>
    Friend Function RCB_Render_Ex_Anchor_Get_Required_Length(bar As cSTR_Beam_Bar_Info, supportIndex As Integer, isTop As Boolean, Optional includeAdditionalForM As Boolean = False) As Decimal
        If bar.Info Is Nothing OrElse bar.Info.Fi <= 0 Then
            Return 0
        End If
        Dim support As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(supportIndex)
        Dim factor As Decimal = SYS_Config_Settings.Anchor.GetFactor(support.type, isTop)
        If RCB_Render_Ex_Anchor_Has_Additional_Layer(bar, supportIndex, includeAdditionalForM) Then
            factor += SYS_Config_Settings.Anchor.AdditionalFactor
        End If
        If factor <= 0 Then
            Return 0
        End If
        Return factor * bar.Info.Fi
    End Function

    ''' <summary>
    ''' Xác định móc và chiều dài thực qua ByRef theo loại gối; thép trên COLUMN_TOP dùng mốc mép trong, góc bẻ hoặc đáy bê tông đã chọn, các gối khác giữ cấu tạo và làm tròn hiện hành.
    ''' </summary>
    Private Function RCB_Render_Ex_Anchor_Try_Get_Physical_Hook_Length(bar As cSTR_Beam_Bar_Info, supportIndex As Integer, layerCover As Decimal, beamBottom As Decimal, beamTop As Decimal, requiredLength As Decimal, ByRef physicalHookLength As Decimal, ByRef hookRequired As Boolean) As Boolean
        physicalHookLength = 0
        hookRequired = False
        Dim support As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(supportIndex)
        Dim supportRegion As List(Of cSTR_Point) = List_Region_Support(supportIndex)
        Dim renderCover As Decimal = RCB_Render_Ex_Anchor_Get_Layer_Cover(bar)
        Dim isTop As Boolean = bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP
        Dim beamHeight As Decimal = Math.Max(0, beamTop - beamBottom)

        If support.type = ENUM_BeamSupportType.CONSOLE Then
            If Not isTop OrElse Not RCB_Render_Ex_Anchor_Should_Bend_Cantilever_Layer(bar) Then
                Return False
            End If
            hookRequired = True
            Dim rawHookLength As Decimal = Math.Max(0, beamHeight - 2 * Get_Rebar_Fabrication_Cover())
            physicalHookLength = Math.Max(0, rawHookLength - renderCover)
            Return physicalHookLength > 0
        End If
        If requiredLength <= 0 Then
            Return False
        End If

        If isTop AndAlso support.type = ENUM_BeamSupportType.COLUMN_TOP Then
            ' Mốc đáy bê tông không phụ thuộc lớp thép I/M/K/K3 hoặc tim thép dưới.
            Dim measuredAnchorLength As Decimal = Math.Max(requiredLength, SYS_Config_Settings.Anchor.MinimumHookLength)
            Select Case SYS_Config_Settings.Anchor.RoofColumnAnchorOrigin
                Case ENUM_RCB_RoofColumnAnchorOrigin.UpperBend
                    hookRequired = True
                    physicalHookLength = measuredAnchorLength
                    Return True
                Case ENUM_RCB_RoofColumnAnchorOrigin.BeamConcreteBottom
                    hookRequired = True
                    physicalHookLength = Math.Max(0, beamHeight - renderCover) + measuredAnchorLength
                    Return True
                Case ENUM_RCB_RoofColumnAnchorOrigin.InnerSupportFace
                    ' Dùng tiếp quy tắc neo từ mặt gối: trừ phần ngang rồi làm tròn móc còn thiếu.
            End Select
        End If

        Dim supportLeft As Decimal = supportRegion.Min(Function(point) point.X)
        Dim supportRight As Decimal = supportRegion.Max(Function(point) point.X)
        Dim supportWidth As Decimal = supportRight - supportLeft
        Dim availableHorizontal As Decimal = Math.Max(0, supportWidth - layerCover)
        If requiredLength <= availableHorizontal Then
            Return False
        End If

        hookRequired = True
        Dim missingLength As Decimal = requiredLength - availableHorizontal
        physicalHookLength = RCB_Render_Ex_Anchor_Round_Hook(missingLength)
        If RCB_Render_Ex_Anchor_Has_Receiving_Spans(supportIndex) OrElse RCB_Render_Ex_Anchor_Try_Get_Physical_Hook_Length_Ex_Local_Face(bar, supportIndex) Then
            physicalHookLength = Math.Max(physicalHookLength, Math.Ceiling(missingLength / 50D) * 50D)
        End If
        physicalHookLength = RCB_Render_Ex_Anchor_Limit_Physical_Hook(physicalHookLength, support, supportRegion, layerCover, renderCover, If(isTop, beamTop, beamBottom), isTop)
        Return physicalHookLength > 0
    End Function

    ''' <summary>Nhận diện đầu thanh neo tại mép nhịp có nhấn cục bộ để không làm tròn giảm phần neo thiếu; không tác động các gối/profile cũ.</summary>
    Private Function RCB_Render_Ex_Anchor_Try_Get_Physical_Hook_Length_Ex_Local_Face(bar As cSTR_Beam_Bar_Info, supportIndex As Integer) As Boolean
        For Each isStart As Boolean In New Boolean() {True, False}
            Dim node As cSTR_Beam_Bar_Node = bar.ENode
            Dim spanIndex As Integer = supportIndex - 1
            If isStart Then
                node = bar.SNode
                spanIndex = supportIndex
            End If
            If spanIndex < 0 OrElse spanIndex >= SYS_ConfigBeam.List_Beam.Count OrElse Not RCB_Render_Ex_Anchor_Node_Is_At_Support(node, supportIndex) Then
                Continue For
            End If
            Dim span = SYS_ConfigBeam.List_Beam(spanIndex)
            Dim segments = List_Segment_Top.Where(Function(segment) segment.region_id = span.id).ToList()
            Dim clearLength As Decimal = segments.Last().EndPoint.X - segments.First().StartPoint.X
            For Each profile In span.List_Profile.Where(Function(item) item.IsType1Recess)
                Dim fullEnd As Decimal = profile.EndPoint
                If profile.UseChamfer45 Then fullEnd += 2D * Math.Max(Math.Abs(profile.Top), Math.Abs(profile.Bottom))
                If isStart AndAlso profile.StartPoint.KCS_Equals(0D, 0.001D) Then
                    Return True
                End If
                If Not isStart AndAlso fullEnd.KCS_Equals(clearLength, 0.001D) Then
                    Return True
                End If
            Next
        Next
        Return False
    End Function

    ''' <summary>
    ''' Áp dụng lựa chọn chỉ uốn lớp một tại console/đầu tự do; khi bật giới hạn chỉ nhóm I và M được tạo móc.
    ''' </summary>
    Private Function RCB_Render_Ex_Anchor_Should_Bend_Cantilever_Layer(bar As cSTR_Beam_Bar_Info) As Boolean
        If Not SYS_Config_Settings.Anchor.CantileverOnlyLayerOne Then
            Return True
        End If
        Return bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR OrElse bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR
    End Function

    ''' <summary>
    ''' Kiểm tra đầu thanh kiểu Kieu2, không neo thủ công và thực sự nằm tại gối yêu cầu trước khi đưa vào phân làn neo.
    ''' </summary>
    Private Function RCB_Render_Ex_Anchor_Endpoint_Is_At_Support(bar As cSTR_Beam_Bar_Info, isStart As Boolean, supportIndex As Integer) As Boolean
        Dim node As cSTR_Beam_Bar_Node = If(isStart, bar.SNode, bar.ENode)
        If node Is Nothing OrElse node.AnchorByManual OrElse node.Type <> ENUM_TYPE_STARTEND.Kieu2 Then
            Return False
        End If
        Return RCB_Render_Ex_Anchor_Node_Is_At_Support(node, supportIndex)
    End Function

    ''' <summary>
    ''' Làm tròn riêng móc và giữ phần neo còn thiếu khi dùng quy tắc neo theo gối; chiều dài không dương trả 0.
    ''' </summary>
    Private Function RCB_Render_Ex_Anchor_Round_Hook(length As Decimal) As Decimal
        If length <= 0 Then
            Return 0
        End If
        Dim roundedLength = clsRCB_RebarLength.Round_Detail_Length(length, SYS_Config_Settings.Anchor.MinimumHookLength)
        If SYS_Config_Settings.Anchor.UseRuleBasedAnchorage Then
            Return Math.Max(length, roundedLength)
        End If
        Return roundedLength
    End Function

    ''' <summary>
    ''' Giới hạn móc tại gối loại dầm theo phần chiều cao còn lại sau lớp bảo vệ và offset lớp; các loại gối khác giữ chiều dài đã tính.
    ''' </summary>
    Private Function RCB_Render_Ex_Anchor_Limit_Physical_Hook(hookLength As Decimal, support As cSTR_RCB_SUPPORT, supportRegion As List(Of cSTR_Point), layerCover As Decimal, renderCover As Decimal, baseY As Decimal, isTop As Boolean) As Decimal
        If support.type <> ENUM_BeamSupportType.BEAM Then
            Return hookLength
        End If

        Dim availableHeight As Decimal
        If isTop Then
            Dim supportBottom As Decimal = supportRegion.Min(Function(point) point.Y)
            Dim renderedBaseY As Decimal = baseY - renderCover
            availableHeight = renderedBaseY - supportBottom - layerCover
        Else
            Dim supportTop As Decimal = supportRegion.Max(Function(point) point.Y)
            Dim renderedBaseY As Decimal = baseY + renderCover
            availableHeight = supportTop - renderedBaseY - layerCover
        End If
        availableHeight = Math.Max(0, availableHeight)
        Return Math.Min(hookLength, availableHeight)
    End Function

    ''' <summary>
    ''' Kiểm tra thanh I có thanh K khác cùng lớp phủ qua gối hay không để quyết định cộng hệ số chiều dài neo bổ sung.
    ''' </summary>
    Private Function RCB_Render_Ex_Anchor_Has_Additional_Layer(bar As cSTR_Beam_Bar_Info, supportIndex As Integer, Optional includeAdditionalForM As Boolean = False) As Boolean
        If bar.Loc_ID <> ENUM_Beam_Bar_Loc.I_BAR AndAlso Not (includeAdditionalForM AndAlso bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR) Then
            Return False
        End If
        If SYS_ConfigBeam.Design Is Nothing Then
            Return False
        End If
        For Each otherBar As cSTR_Beam_Bar_Info In SYS_ConfigBeam.Design
            If otherBar Is Nothing OrElse otherBar.id = bar.id Then
                Continue For
            End If
            If otherBar.Layer_ID <> bar.Layer_ID OrElse otherBar.Loc_ID <> ENUM_Beam_Bar_Loc.K_BAR Then
                Continue For
            End If
            If RCB_Render_Ex_Anchor_Bar_Covers_Support(otherBar, supportIndex) Then
                Return True
            End If
        Next
        Return False
    End Function

    ''' <summary>
    ''' So sánh hoành độ trục gối với khoảng giữa hai nút của thanh, kể cả nút theo trạm nhịp, với dung sai 0,001.
    ''' </summary>
    Private Function RCB_Render_Ex_Anchor_Bar_Covers_Support(bar As cSTR_Beam_Bar_Info, supportIndex As Integer) As Boolean
        If bar.SNode Is Nothing OrElse bar.ENode Is Nothing Then
            Return False
        End If
        Dim supportX As Decimal = SYS_ConfigBeam.Return_Position_by_Point(supportIndex)
        Dim startX As Decimal = RCB_Render_Ex_Anchor_Get_Node_Global_X(bar.SNode)
        Dim endX As Decimal = RCB_Render_Ex_Anchor_Get_Node_Global_X(bar.ENode)
        Dim minimumX As Decimal = Math.Min(startX, endX)
        Dim maximumX As Decimal = Math.Max(startX, endX)
        Return supportX >= minimumX - 0.001 AndAlso supportX <= maximumX + 0.001
    End Function

    ''' <summary>
    ''' Đổi nút theo trục gối hoặc khoảng cách trong nhịp thành hoành độ toàn dầm bằng chiều dài nhịp tích lũy.
    ''' </summary>
    Private Function RCB_Render_Ex_Anchor_Get_Node_Global_X(node As cSTR_Beam_Bar_Node) As Decimal
        If Not node.IsSpanStation Then
            Return SYS_ConfigBeam.Return_Position_by_Point(node.ID)
        End If

        Dim spanIndex As Integer = Math.Min(SYS_ConfigBeam.List_Beam.Count - 1, Math.Max(0, node.SpanIndex))
        Dim result As Decimal = 0
        For index As Integer = 0 To spanIndex - 1
            result += SYS_ConfigBeam.List_Beam(index).Length
        Next
        result += node.Distance
        Return result
    End Function

    ''' <summary>
    ''' Kiểm tra chỉ số gối hoặc trạm đầu/cuối nhịp; mặc định chỉ xét Kieu2, có thể bỏ điều kiện kiểu để phát hiện mọi đầu thủ công tại gối cấm thép.
    ''' </summary>
    Friend Function RCB_Render_Ex_Anchor_Node_Is_At_Support(node As cSTR_Beam_Bar_Node, supportIndex As Integer, Optional requireSupportAnchor As Boolean = True) As Boolean
        If node Is Nothing Then
            Return False
        End If
        If requireSupportAnchor AndAlso node.Type <> ENUM_TYPE_STARTEND.Kieu2 Then
            Return False
        End If
        If Not node.IsSpanStation Then
            Return node.ID = supportIndex
        End If
        If node.SpanIndex < 0 OrElse node.SpanIndex >= SYS_ConfigBeam.List_Beam.Count Then
            Return False
        End If
        Dim tolerance As Decimal = 0.001
        If node.Distance.KCS_Equals(0, tolerance) Then
            Return node.SpanIndex = supportIndex
        End If
        Dim spanLength As Decimal = SYS_ConfigBeam.List_Beam(node.SpanIndex).Length
        If node.Distance.KCS_Equals(spanLength, tolerance) Then
            Return node.SpanIndex + 1 = supportIndex
        End If
        Return False
    End Function

#End Region

#Region "06 - Goi do be tong"

    ''' <summary>Dựng hàng chống phình có đầu chạm gối đổ bê tông bằng cùng bộ neo và làm tròn; không đưa thanh tạm vào model thiết kế.</summary>
    Friend Function Create_Concrete_Middle_Bar(firstSpanIndex As Integer, lastSpanIndex As Integer, startX As Decimal, endX As Decimal, y As Decimal, ByRef length As Decimal) As List(Of cSTR_Point)
        Dim bar As New cSTR_Beam_Bar_Info()
        bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR
        bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP
        bar.Info = New cSTR_BAR_INFO With {.N = 2, .Fi = SYS_Config_Settings.Typical_Mid_Fi}
        bar.SNode = New cSTR_Beam_Bar_Node With {.ID = firstSpanIndex}
        bar.ENode = New cSTR_Beam_Bar_Node With {.ID = lastSpanIndex + 1}
        Dim piece As New cSTR_Beam_Bar_Rendered_Segment()
        If SYS_ConfigBeam.List_Support(firstSpanIndex).type = ENUM_BeamSupportType.CONCRETE_SUPPORT Then
            piece.ConcreteStartSupportIndex = firstSpanIndex
        End If
        If SYS_ConfigBeam.List_Support(lastSpanIndex + 1).type = ENUM_BeamSupportType.CONCRETE_SUPPORT Then
            piece.ConcreteEndSupportIndex = lastSpanIndex + 1
        End If
        Dim points As New List(Of cSTR_Point) From {New cSTR_Point(startX, y), New cSTR_Point(endX, y)}
        Dim hasStartHook As Boolean = False
        Dim hasEndHook As Boolean = False
        Dim candidates As New List(Of Func(Of Decimal, List(Of cSTR_Point)))
        Apply_Concrete_Support_Anchorage(bar, piece, points, True, hasStartHook, hasEndHook, candidates)
        clsRCB_RebarLength.Process_Piece(bar, piece, points, SYS_Config_Settings.RebarLength, False, False, True, candidates)
        Validate_Concrete_Support_Clearance(bar, points)
        length = piece.Length_CutRebar
        Return points
    End Function

    ''' <summary>Tách các mảnh tại hai mặt gối cấm thép, bỏ phần trong gối và ghi mặt neo mới; không thay thanh nguồn.</summary>
    Friend Sub Split_Concrete_Supports(bars As List(Of cSTR_Beam_Bar_Info), automaticHooks As Dictionary(Of Integer, List(Of cSTR_Point)))
        For supportIndex As Integer = 0 To SYS_ConfigBeam.List_Support.Count - 1
            If SYS_ConfigBeam.List_Support(supportIndex).type <> ENUM_BeamSupportType.CONCRETE_SUPPORT Then
                Continue For
            End If
            Dim region As List(Of cSTR_Point) = List_Region_Support(supportIndex)
            Dim left As Decimal = region.Min(Function(point) point.X)
            Dim right As Decimal = region.Max(Function(point) point.X)
            For Each rendered As cSTR_Beam_Bar_Rendered_Info In List_Beam_Rebar_Rendered
                Dim bar As cSTR_Beam_Bar_Info = bars.FirstOrDefault(Function(value) value.id = rendered.bar_id)
                If bar Is Nothing Then
                    Continue For
                End If
                For Each node As cSTR_Beam_Bar_Node In New cSTR_Beam_Bar_Node() {bar.SNode, bar.ENode}
                    If node.AnchorByManual AndAlso RCB_Render_Ex_Anchor_Node_Is_At_Support(node, supportIndex, False) Then
                        Throw_Concrete_Support_Error(bar.id, supportIndex, "đầu thanh đang neo thủ công; cần chuyển sang tự động để neo hoàn toàn trong dầm.")
                    End If
                Next
                Dim originalHooks As List(Of cSTR_Point) = Nothing
                automaticHooks.TryGetValue(bar.id, originalHooks)
                Dim result As New List(Of cSTR_Beam_Bar_Rendered_Segment)
                For Each piece As cSTR_Beam_Bar_Rendered_Segment In rendered.Segment_List
                    Dim points As List(Of cSTR_Point) = piece.Point_List
                    If points.Count < 2 Then
                        Continue For
                    End If
                    If RCB_Render_Ex_Matches_Automatic_M_Hook(points, originalHooks, True) AndAlso points(1).X >= left - 0.001D AndAlso points(1).X <= right + 0.001D Then
                        points.RemoveAt(0)
                    End If
                    If RCB_Render_Ex_Matches_Automatic_M_Hook(points, originalHooks, False) AndAlso points(points.Count - 2).X >= left - 0.001D AndAlso points(points.Count - 2).X <= right + 0.001D Then
                        points.RemoveAt(points.Count - 1)
                    End If
                    Dim cuts As New List(Of cSTR_Point)
                    For Each face As Decimal In New Decimal() {left, right}
                        For index As Integer = 1 To points.Count - 1
                            Dim edge As New cSTR_Line(points(index - 1), points(index))
                            If face < Math.Min(edge.X1, edge.X2) OrElse face > Math.Max(edge.X1, edge.X2) Then
                                Continue For
                            End If
                            If edge.X1.KCS_Equals(edge.X2, 0.001D) Then
                                cuts.Add(edge.Get_P1)
                                cuts.Add(edge.Get_P2)
                            Else
                                Dim intersection As cSTR_Point = Return_Giao_Diem_Hai_Doan_Thang(edge, New cSTR_Line(face, 0D, face, 1D))
                                If intersection IsNot Nothing Then
                                    cuts.Add(intersection)
                                End If
                            End If
                        Next
                    Next
                    Dim splitPieces = RCB_Render_Ex_Xu_Ly_Thep_Cot_Ex_Split_Segment(piece, cuts)
                    For Each split As cSTR_Beam_Bar_Rendered_Segment In splitPieces
                        If split.Point_List.All(Function(point) point.X >= left - 0.001D AndAlso point.X <= right + 0.001D) Then
                            Continue For
                        End If
                        If split.Point_List.First().X.KCS_Equals(right, 0.001D) Then
                            split.ConcreteStartSupportIndex = supportIndex
                        End If
                        If split.Point_List.Last().X.KCS_Equals(left, 0.001D) Then
                            split.ConcreteEndSupportIndex = supportIndex
                        End If
                        result.Add(split)
                    Next
                Next
                If result.Count = 0 AndAlso rendered.Segment_List.Count > 0 Then
                    Throw_Concrete_Support_Error(bar.id, supportIndex, "không còn thân thép ngoài vùng gối.")
                End If
                rendered.Segment_List = result
            Next
        Next
    End Sub

    ''' <summary>Trừ abv ở mặt gối rồi dựng hai đầu neo trên bản sao; cung cấp ứng viên bù 50 cho bộ tính chiều dài, không cắt ngắn neo.</summary>
    Friend Function Apply_Concrete_Support_Anchorage(bar As cSTR_Beam_Bar_Info, piece As cSTR_Beam_Bar_Rendered_Segment, points As List(Of cSTR_Point), isTop As Boolean, ByRef startDisplayHook As Boolean, ByRef endDisplayHook As Boolean, roundingCandidates As List(Of Func(Of Decimal, List(Of cSTR_Point)))) As Boolean
        Dim startSupport As Integer = piece.ConcreteStartSupportIndex
        Dim endSupport As Integer = piece.ConcreteEndSupportIndex
        If startSupport < 0 AndAlso endSupport < 0 Then
            Return False
        End If
        Dim body = points.Select(Function(point) New cSTR_Point(point.X, point.Y)).ToList()
        Dim cover As Decimal = RCB_Render_Ex_Anchor_Get_Layer_Cover(bar)
        If startSupport >= 0 Then
            Dim face As Decimal = List_Region_Support(startSupport).Max(Function(point) point.X) + cover
            body = Apply_Concrete_Support_Anchorage_Ex_Trim(body, face, True, bar.id, startSupport)
        End If
        If endSupport >= 0 Then
            Dim face As Decimal = List_Region_Support(endSupport).Min(Function(point) point.X) - cover
            body = Apply_Concrete_Support_Anchorage_Ex_Trim(body, face, False, bar.id, endSupport)
        End If
        Dim autoStart As Integer = If(piece.HasManualPieceStart, -1, startSupport)
        Dim autoEnd As Integer = If(piece.HasManualPieceEnd, -1, endSupport)
        Dim result As List(Of cSTR_Point) = Apply_Concrete_Support_Anchorage_Ex_Build(bar, body, autoStart, autoEnd, isTop, 0D, 0D)
        roundingCandidates.Clear()
        If autoEnd >= 0 Then
            roundingCandidates.Add(Function(extension) Apply_Concrete_Support_Anchorage_Ex_Build(bar, body, autoStart, autoEnd, isTop, 0D, extension))
        End If
        If autoStart >= 0 Then
            roundingCandidates.Add(Function(extension) Apply_Concrete_Support_Anchorage_Ex_Build(bar, body, autoStart, autoEnd, isTop, extension, 0D))
        End If
        points.Clear()
        points.AddRange(result)
        If startSupport >= 0 Then
            startDisplayHook = False
        End If
        If endSupport >= 0 Then
            endDisplayHook = False
        End If
        piece.IsLastEndpointLimited = True
        Return True
    End Function

    ''' <summary>Cắt phần đầu hoặc cuối đường thép tại mặt gối đã lùi abv bằng giao đường thẳng dùng chung; không kéo dài thân để tạo chỗ neo.</summary>
    Private Function Apply_Concrete_Support_Anchorage_Ex_Trim(points As List(Of cSTR_Point), face As Decimal, isStart As Boolean, barId As Integer, supportIndex As Integer) As List(Of cSTR_Point)
        Dim ordered As New List(Of cSTR_Point)(points)
        If Not isStart Then
            ordered.Reverse()
        End If
        For index As Integer = 1 To ordered.Count - 1
            Dim previous As cSTR_Point = ordered(index - 1)
            Dim current As cSTR_Point = ordered(index)
            Dim isInside As Boolean = current.X < face - 0.001D
            If isStart Then
                isInside = current.X > face + 0.001D
            End If
            If Not isInside Then
                Continue For
            End If
            Dim edge As New cSTR_Line(previous, current)
            Dim joint As cSTR_Point = Return_Giao_Diem_Hai_Doan_Thang(edge, New cSTR_Line(face, 0D, face, 1D))
            If joint Is Nothing OrElse face < Math.Min(edge.X1, edge.X2) - 0.001D OrElse face > Math.Max(edge.X1, edge.X2) + 0.001D Then
                Exit For
            End If
            Dim result As New List(Of cSTR_Point) From {joint}
            result.AddRange(ordered.Skip(index).Select(Function(point) New cSTR_Point(point.X, point.Y)))
            If Not isStart Then
                result.Reverse()
            End If
            Return result
        Next
        Throw_Concrete_Support_Error(barId, supportIndex, "thân thép không còn đủ chỗ sau khi trừ lớp bảo vệ tại mặt gối.")
        Return Nothing
    End Function

    ''' <summary>Ghép hai tuyến neo vào thân đã trừ abv; kiểm tra đường thép không tự cắt, không đi vào gối và không thiếu neo.</summary>
    Private Function Apply_Concrete_Support_Anchorage_Ex_Build(bar As cSTR_Beam_Bar_Info, body As List(Of cSTR_Point), startSupport As Integer, endSupport As Integer, isTop As Boolean, startExtension As Decimal, endExtension As Decimal) As List(Of cSTR_Point)
        Dim result = body.Select(Function(point) New cSTR_Point(point.X, point.Y)).ToList()
        Dim startAnchor As List(Of cSTR_Point) = Nothing
        Dim endAnchor As List(Of cSTR_Point) = Nothing
        If startSupport >= 0 Then
            startAnchor = Apply_Concrete_Support_Anchorage_Ex_Select_End(bar, result, startSupport, True, isTop, startExtension)
        End If
        If endSupport >= 0 Then
            endAnchor = Apply_Concrete_Support_Anchorage_Ex_Select_End(bar, result, endSupport, False, isTop, endExtension)
        End If
        ' Chọn đủ hai làn trên thân trước khi ghép: không để cắt đầu cuối làm mất neo đầu kia.
        If startAnchor IsNot Nothing Then
            startAnchor.Reverse()
            result.InsertRange(0, startAnchor)
        End If
        If endAnchor IsNot Nothing Then
            result.AddRange(endAnchor)
        End If
        Validate_Concrete_Support_Clearance(bar, result)
        For firstIndex As Integer = 1 To result.Count - 1
            Dim firstEdge As New cSTR_Line(result(firstIndex - 1), result(firstIndex))
            For secondIndex As Integer = firstIndex + 2 To result.Count - 1
                Dim secondEdge As New cSTR_Line(result(secondIndex - 1), result(secondIndex))
                If firstEdge.Check_GiaoNhau(secondEdge) OrElse Check_Point_In_Line(secondEdge.Get_P1, firstEdge) OrElse Check_Point_In_Line(secondEdge.Get_P2, firstEdge) OrElse Check_Point_In_Line(firstEdge.Get_P1, secondEdge) Then
                    Throw_Concrete_Support_Error(bar.id, Math.Max(startSupport, endSupport), "tuyến neo giao hoặc chồng lên chính thanh thép; không đủ chỗ neo trong dầm.")
                End If
            Next
        Next
        Return result
    End Function

    ''' <summary>Giữ neo trên; nếu móc đứng dưới chồng móc trên đã dựng thì lùi riêng điểm bẻ vào dầm từng ABV, không tịnh tiến thân. Tính lại trên cả ứng viên bù làm tròn.</summary>
    Private Function Apply_Concrete_Support_Anchorage_Ex_Select_End(bar As cSTR_Beam_Bar_Info, ByRef body As List(Of cSTR_Point), supportIndex As Integer, isStart As Boolean, isTop As Boolean, extension As Decimal) As List(Of cSTR_Point)
        Dim candidateBody = body.Select(Function(point) New cSTR_Point(point.X, point.Y)).ToList()
        Do
            Dim joint As cSTR_Point = candidateBody.Last()
            If isStart Then
                joint = candidateBody.First()
            End If
            Dim anchor = Apply_Concrete_Support_Anchorage_Ex_Create_End(bar, joint, supportIndex, isStart, isTop, extension)
            If isTop OrElse Not Apply_Concrete_Support_Anchorage_Ex_Overlaps_Top(anchor, joint) Then
                body = candidateBody
                Return anchor
            End If
            Dim laneStep As Decimal = Get_Rebar_Fabrication_Cover()
            Dim nextFace As Decimal = joint.X - laneStep
            If isStart Then
                nextFace = joint.X + laneStep
            End If
            candidateBody = Apply_Concrete_Support_Anchorage_Ex_Trim(candidateBody, nextFace, isStart, bar.id, supportIndex)
        Loop
    End Function

    ''' <summary>Ghép điểm nối với tuyến neo gối đổ bê tông rồi dùng chung kiểm tra móc đứng theo hình gia công thép trên đã hoàn tất.</summary>
    Private Function Apply_Concrete_Support_Anchorage_Ex_Overlaps_Top(anchor As List(Of cSTR_Point), joint As cSTR_Point) As Boolean
        Dim candidate As New List(Of cSTR_Point) From {joint}
        candidate.AddRange(anchor)
        Return Process_Bottom_Anchorage_Ex_Overlaps_Top(candidate)
    End Function

    ''' <summary>Dựng neo từ mặt gối đã lùi abv hoặc làn phía trong dành cho móc dưới; bắt buộc đoạn đầu đi đứng vào dầm, kiểm tra toàn tuyến và không tính thân trước điểm bẻ vào neo.</summary>
    Private Function Apply_Concrete_Support_Anchorage_Ex_Create_End(bar As cSTR_Beam_Bar_Info, joint As cSTR_Point, supportIndex As Integer, isStart As Boolean, isTop As Boolean, extension As Decimal) As List(Of cSTR_Point)
        Dim spanIndex As Integer = supportIndex - 1
        Dim inward As Decimal = -1D
        If isStart Then
            spanIndex = supportIndex
            inward = 1D
        End If
        If spanIndex < 0 OrElse spanIndex >= SYS_ConfigBeam.List_Beam.Count Then
            Throw_Concrete_Support_Error(bar.id, supportIndex, "không tìm thấy nhịp phía neo.")
        End If
        Dim cover As Decimal = RCB_Render_Ex_Anchor_Get_Layer_Cover(bar)
        Dim supportRegion As List(Of cSTR_Point) = List_Region_Support(supportIndex)
        Dim coveredFace As Decimal = supportRegion.Min(Function(point) point.X) - cover
        If isStart Then
            coveredFace = supportRegion.Max(Function(point) point.X) + cover
        End If
        Dim laneOffset As Decimal = coveredFace - joint.X
        If isStart Then
            laneOffset = joint.X - coveredFace
        End If
        Dim laneStep As Decimal = Get_Rebar_Fabrication_Cover()
        Dim laneRemainder As Decimal = laneOffset - Math.Round(laneOffset / laneStep) * laneStep
        If laneOffset < -0.001D OrElse Math.Abs(laneRemainder) > 0.001D OrElse (isTop AndAlso laneOffset > 0.001D) Then
            Throw_Concrete_Support_Error(bar.id, supportIndex, "điểm bẻ neo phải đúng làn abv phía trong dầm; không được dịch neo trên hoặc đi vào gối.")
        End If
        Dim spanProfile As New cSTR_RCB_Segment With {.region_id = SYS_ConfigBeam.List_Beam(spanIndex).id}
        Dim region As List(Of cSTR_Point) = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Covered_Region(spanProfile, cover)
        If Not RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_Inside_Cover(joint, region) Then
            Throw_Concrete_Support_Error(bar.id, supportIndex, "điểm bẻ neo nằm ngoài miền bê tông đã trừ abv.")
        End If
        Dim requiredLength As Decimal = RCB_Render_Ex_Anchor_Get_Required_Length(bar, supportIndex, isTop)
        requiredLength = Math.Max(requiredLength, SYS_Config_Settings.Anchor.MinimumHookLength) + extension
        Dim directionY As Decimal = 1D
        If isTop Then
            directionY = -1D
        End If
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        For Each useBoundary As Boolean In New Boolean() {False, True}
            Try
                Dim anchor As List(Of cSTR_Point) = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Follow_Cover(joint, New cSTR_Point(0D, directionY), requiredLength, region, isTop, inward, bar.id, useBoundary, True)
                Dim firstPoint As cSTR_Point = anchor.FirstOrDefault(Function(point) Not point.Check_Equals(joint, 0.001D))
                If firstPoint Is Nothing Then
                    Throw New InvalidOperationException("Không tạo được đoạn neo từ mặt gối.")
                End If
                Dim firstLegGoesIntoBeam As Boolean = firstPoint.X.KCS_Equals(joint.X, 0.001D) AndAlso (firstPoint.Y - joint.Y) * directionY > 0.001D
                If Not firstLegGoesIntoBeam Then
                    Throw New InvalidOperationException("Không đủ chỗ cho đoạn neo đứng vào dầm tại cao độ đã hạ; không chuyển neo vào gối.")
                End If
                Dim current As cSTR_Point = joint
                Dim actualLength As Decimal = 0D
                For Each point As cSTR_Point In anchor
                    If RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_First_Exit(current, point, region) IsNot Nothing Then
                        Throw New InvalidOperationException("Tuyến neo vượt lớp bảo vệ.")
                    End If
                    actualLength += Return_Khoang_Cach(current, point)
                    current = point
                Next
                If actualLength + 0.001D >= requiredLength Then
                    Return anchor
                End If
                msg_error.Add($"Chỉ bố trí được {actualLength:0.##} mm, yêu cầu {requiredLength:0.##} mm.")
            Catch ex As InvalidOperationException
                msg_error.Add(ex.Message)
            End Try
        Next
        Throw_Concrete_Support_Error(bar.id, supportIndex, "không đủ chỗ neo trong dầm. " & String.Join(" ", msg_error))
        Return Nothing
    End Function

    ''' <summary>Chặn mọi cạnh thép cắt qua vùng gối đổ bê tông mở rộng theo abv của lớp, kể cả phần bù làm tròn hoặc đầu nhập tay.</summary>
    Friend Sub Validate_Concrete_Support_Clearance(bar As cSTR_Beam_Bar_Info, points As List(Of cSTR_Point))
        Dim cover As Decimal = RCB_Render_Ex_Anchor_Get_Layer_Cover(bar)
        For supportIndex As Integer = 0 To SYS_ConfigBeam.List_Support.Count - 1
            If SYS_ConfigBeam.List_Support(supportIndex).type <> ENUM_BeamSupportType.CONCRETE_SUPPORT Then
                Continue For
            End If
            Dim region = List_Region_Support(supportIndex)
            Dim left As Decimal = region.Min(Function(point) point.X) - cover
            Dim right As Decimal = region.Max(Function(point) point.X) + cover
            For index As Integer = 1 To points.Count - 1
                Dim minimumX As Decimal = Math.Min(points(index - 1).X, points(index).X)
                Dim maximumX As Decimal = Math.Max(points(index - 1).X, points(index).X)
                If maximumX > left + 0.001D AndAlso minimumX < right - 0.001D Then
                    Throw_Concrete_Support_Error(bar.id, supportIndex, "đường thép hoặc phần bù làm tròn đi vào vùng gối/lớp bảo vệ.")
                End If
            Next
        Next
    End Sub

    ''' <summary>Thu thập lỗi hình học gối để luồng render trả về View; không hiển thị thông báo trong module.</summary>
    Private Sub Throw_Concrete_Support_Error(barId As Integer, supportIndex As Integer, detail As String)
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        msg_error.Add($"Thanh thép {barId}, Gối đổ bê tông {supportIndex + 1}: {detail}")
        Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
    End Sub

#End Region

#End Region
End Module
