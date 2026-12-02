Imports System.Globalization
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE

''' <summary>Thống nhất nội dung cao độ theo mét cho giao diện và bản vẽ, không sửa dữ liệu nguồn.</summary>
Public Class clsRCB_Elevation
    ''' <summary>Định dạng số thành +0.000/-0.000/0.000; chấp nhận dấu chấm hoặc phẩy, giữ nguyên nhãn không phải số.</summary>
    Public Shared Function Format_Text(text As String) As String
        If text Is Nothing Then Return String.Empty
        Dim elevation As Decimal
        If Not Try_Read_Metres(text, elevation) Then Return text
        Return elevation.ToString("+0.000;-0.000;0.000", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>Đọc cao độ dạng số theo mét, chấp nhận dấu chấm hoặc dấu phẩy thập phân và không diễn giải nhãn chữ.</summary>
    Public Shared Function Try_Read_Metres(text As String, ByRef elevation As Decimal) As Boolean
        Dim numericText As String = If(text, String.Empty).Trim().Replace(",", ".")
        Return Decimal.TryParse(numericText, NumberStyles.AllowLeadingSign Or NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, elevation)
    End Function

    ''' <summary>Cộng chênh lệch mét vào chữ số của block COS_CD trên bản vẽ đã bố trí; giữ tiền tố mốc A/B/C, nhãn chữ và mọi tọa độ.</summary>
    Friend Shared Function Apply_Label_Offset(drawing As KCS_DrawingObjectData, offset As Decimal) As Boolean
        If offset = 0D Then Return False
        Dim changed As Boolean = False
        For Each label In drawing.OfType(Of cSTR_DrawingText)()
            If label.xdata Is Nothing OrElse Not label.xdata.StartsWith("RCB_END_LEVEL_TEXT_", StringComparison.Ordinal) Then Continue For
            Dim valueText = label.text_string
            If String.IsNullOrWhiteSpace(valueText) Then Continue For
            Dim prefix As String = String.Empty
            If valueText.StartsWith("A ", StringComparison.Ordinal) OrElse valueText.StartsWith("B ", StringComparison.Ordinal) OrElse valueText.StartsWith("C ", StringComparison.Ordinal) Then
                prefix = valueText.Substring(0, 2)
                valueText = valueText.Substring(2)
            End If
            If String.Equals(valueText, "%%p0.000", StringComparison.OrdinalIgnoreCase) OrElse String.Equals(valueText, "%%p+0.000", StringComparison.OrdinalIgnoreCase) Then
                valueText = "0.000"
            End If
            Dim level As Decimal
            If Not Try_Read_Metres(valueText, level) Then Continue For
            Dim shiftedLevel = Math.Round(level + offset, 3)
            Dim shifted = prefix & "%%p0.000"
            If shiftedLevel <> 0D Then shifted = prefix & shiftedLevel.Convert_Level_Symbol()
            If shifted = label.text_string Then Continue For
            label.text_string = shifted
            changed = True
        Next
        Return changed
    End Function

    ''' <summary>Đọc nhãn RCB_NET theo mét: dấu phẩy chia dòng, phần sau dấu gạch chéo là bù cao độ. Cộng độ lệch hình học vào dòng số trước khi định dạng ba số lẻ.</summary>
    Friend Shared Function Try_Format_End_Levels(text As String, ByRef labels As List(Of String), msg_error As List(Of String), Optional geometryOffsetMetres As Decimal = 0D) As Boolean
        msg_error.Clear()
        labels = New List(Of String)()
        If text Is Nothing Then text = String.Empty
        Dim parts As String() = text.Split("/"c)
        Dim offset As Decimal = 0D
        If parts.Length > 1 Then
            Dim offsetText As String = parts(1).Trim().Replace(",", ".")
            If Not Decimal.TryParse(offsetText, NumberStyles.Float, CultureInfo.InvariantCulture, offset) Then
                msg_error.Add("Phần bù cao độ sau dấu / phải là số theo đơn vị mét.")
                Return False
            End If
        End If
        For Each row As String In parts(0).Split(","c)
            Dim label As String = row.Trim()
            Dim value As Decimal
            If Decimal.TryParse(label, NumberStyles.Float, CultureInfo.InvariantCulture, value) Then
                label = (value + offset + geometryOffsetMetres).Convert_Level_Symbol()
            ElseIf offset > 0D Then
                label &= " + " & offset.ToString(CultureInfo.InvariantCulture)
            ElseIf offset < 0D Then
                label &= " - " & Math.Abs(offset).ToString(CultureInfo.InvariantCulture)
            End If
            If label.Length > 0 Then labels.Add(label)
        Next
        Return True
    End Function

    ''' <summary>Dựng preview block COS_CD gốc tại tỷ lệ block×25: đổi gốc ký hiệu chung sang mép trái block, giữ baseline/tam giác và nửa trái đặc; đường dẫn/chữ do renderer RCB dựng riêng.</summary>
    Friend Shared Function Create_Block_Preview(block As cSTR_DrawingBlock) As KCS_DrawingObjectData
        If block Is Nothing OrElse Not String.Equals(block.block_name, "COS_CD", StringComparison.OrdinalIgnoreCase) Then Return Nothing
        Dim drawScale As Integer = CInt(block.scale * 25D)
        Dim center As New cSTR_Point(block.insertPoint.X + 3.5D * drawScale, block.insertPoint.Y)
        Dim symbol As New cSTR_DrawingLevelSymbol With {.insertPoint = center, .draw_scale = drawScale}
        Dim sharedDrawing = kcs_drawingvisual.clsFunc_Render.Render_Unit_LevelSymbol(symbol)
        Dim result As New KCS_DrawingObjectData()
        ' Ký hiệu chung gồm baseline, trục/đường dẫn và tam giác. Block gốc chỉ
        ' giữ baseline/tam giác; trục ngắn và hatch dưới đây khớp KCS_STYLE.dwg.
        For Each index As Integer In New Integer() {0, 2, 3, 4}
            result.Add(sharedDrawing(index))
        Next
        result.Add_Line(center.X, center.Y, center.X, center.Y + 2D * drawScale, ENUM_DrawingObjectLayer.CHI)
        Dim fill As New cSTR_DrawingPolygon()
        fill.points = New List(Of cSTR_Point) From {
            New cSTR_Point(center.X - 2D * drawScale, center.Y + 2D * drawScale),
            New cSTR_Point(center.X, center.Y), New cSTR_Point(center.X, center.Y + 2D * drawScale)}
        fill.layer = ENUM_DrawingObjectLayer.CHI
        fill.fill_brush = Get_ColorIndex_byLayer(ENUM_DrawingObjectLayer.CHI)
        fill.opacity = 1D
        fill.suppress_stroke = True
        result.Add(fill)
        For Each item As cSTR_DrawingObject In result
            item.xdata = block.xdata
            item.order_id = block.order_id
            item.is_ForSelectObject = False
            item.is_NotForCAD = True
        Next
        Return result
    End Function
End Class
