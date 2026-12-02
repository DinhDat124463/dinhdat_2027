Imports System.Runtime.CompilerServices
Imports System.Windows
Imports System.Windows.Media
Imports kcs_drawingvisual
Imports kcs_drawingvisual.clsSYS_TYPE

''' <summary>Chuyển preview editor tới palette của caller; khi chạy độc lập dùng primitive của core.</summary>
Public NotInheritable Class clsRCB_EditorTheme
    ''' <summary>Dựng vector nhãn dùng chung để đo/vẽ overlay: hai dòng cho mặt cắt, một dòng cho thông tin khung; giữ font, cỡ chữ theo cấu hình và đo đủ nét nhấn.</summary>
    Public Shared Function Create_Scale_Label(title As String, drawScale As Integer, Optional pixelsPerDip As Double = 1D, Optional singleLine As Boolean = False) As DrawingGroup
        Dim titleHeight = kcs_common.Helper_KCSConfig.Get_TextHeight(drawScale)
        Dim ratioHeight = kcs_common.Helper_KCSConfig.Get_TextHeight_BIG(drawScale)
        Dim titleObject As New cSTR_DrawingText With {.text_string = title, .height = titleHeight, .font_name = "Segoe UI", .font_weight = FontWeights.SemiBold}
        Dim ratioObject As New cSTR_DrawingText With {.text_string = "1:" & drawScale.ToString(Globalization.CultureInfo.InvariantCulture), .height = ratioHeight, .font_name = "Segoe UI", .font_weight = FontWeights.SemiBold}
        If singleLine Then titleObject.height = kcs_common.Helper_KCSConfig.Get_TextHeight_MID(drawScale)
        Dim titleText = titleObject.Get_FormattedText(pixelsPerDip, kcs_common.clsSYS_TYPE.ENUM_Color.White)
        titleText.SetForegroundBrush(New SolidColorBrush(Color.FromRgb(156, 176, 200)))
        Dim ratioText = ratioObject.Get_FormattedText(pixelsPerDip, kcs_common.clsSYS_TYPE.ENUM_Color.White)
        Dim gap = CDbl(titleHeight) / 2D
        Dim ratioTop = -gap - ratioText.Height
        Dim titleTop = ratioTop - gap - titleText.Height
        Dim accent As New Pen(New SolidColorBrush(Color.FromRgb(126, 216, 182)), CDbl(ratioHeight) / 10D)
        Dim drawing As New DrawingGroup()
        Using context = drawing.Open()
            If singleLine Then
                titleText.SetForegroundBrush(Brushes.White)
                Dim top = -gap - titleText.Height
                context.DrawLine(accent, New Point(0D, top), New Point(0D, -gap))
                context.DrawText(titleText, New Point(gap, top))
            Else
                context.DrawLine(accent, New Point(0D, titleTop), New Point(0D, -gap))
                context.DrawText(titleText, New Point(gap, titleTop))
                context.DrawText(ratioText, New Point(gap, ratioTop))
            End If
        End Using
        If drawing.CanFreeze Then drawing.Freeze()
        Return drawing
    End Function

    Private Shared ReadOnly _sources As New ConditionalWeakTable(Of ctrDrawingVisual, KCS_DrawingObjectData)()

    Public Shared Property Draw_Preview_Handler As Action(Of ctrDrawingVisual, KCS_DrawingObjectData)
    Public Shared Property Get_Source_Handler As Func(Of ctrDrawingVisual, KCS_DrawingObjectData)

    Public Shared Sub Set_Drawing_Preview(control As ctrDrawingVisual, drawing As KCS_DrawingObjectData)
        If Draw_Preview_Handler IsNot Nothing Then
            Draw_Preview_Handler.Invoke(control, drawing)
            Return
        End If
        Dim source As KCS_DrawingObjectData = Create_Measured_Preview(clsRCB_DrawingXData.Create_Preview_Drawing(drawing))
        _sources.Remove(control)
        _sources.Add(control, source)
        control.Set_DrawingObjectData(source)
    End Sub

    ''' <summary>Chuyển chữ preview sang adapter đo có cache, giữ nguyên primitive khác; không thay drawing nguồn hoặc renderer thư viện chung.</summary>
    Public Shared Function Create_Measured_Preview(drawing As KCS_DrawingObjectData) As KCS_DrawingObjectData
        Dim result As New KCS_DrawingObjectData()
        For Each item In drawing
            Dim text = TryCast(item, cSTR_DrawingText)
            If text Is Nothing Then
                result.Add(item)
            Else
                Dim copy As New PreviewText(text)
                result.Add(copy)
            End If
        Next
        Return result
    End Function

    ''' <summary>Primitive chữ riêng của preview RCB; dùng nguyên dữ liệu và cách vẽ chung, chỉ tái sử dụng phép đo glyph không đổi.</summary>
    Private NotInheritable Class PreviewText
        Inherits cSTR_DrawingText

        ''' <summary>Chuyển chữ sang adapter đo bằng sao chép thuộc tính; tách điểm và metadata có thể sửa, không tuần tự hóa lại toàn bộ primitive.</summary>
        Public Sub New(source As cSTR_DrawingText)
            color_index_cad = source.color_index_cad
            id = source.id
            handle = source.handle
            type = source.type
            layer = source.layer
            layer_cad = source.layer_cad
            stroke_color = source.stroke_color
            stroke_color_byInput = source.stroke_color_byInput
            line_type = source.line_type
            line_type_cad = source.line_type_cad
            line_thickness = source.line_thickness
            display_stroke_multiplier = source.display_stroke_multiplier
            indentify_data = kcs_common.clsFunc_JSON.JSON_Make_Copy(source.indentify_data)
            xdata = source.xdata
            is_ForSelectObject = source.is_ForSelectObject
            is_NotForCAD = source.is_NotForCAD
            selection_status = source.selection_status
            order_id = source.order_id
            text_style_cad = source.text_style_cad
            text_string = source.text_string
            If source.insertPoint IsNot Nothing Then
                insertPoint = New kcs_common.clsSYS_TYPE.cSTR_Point(source.insertPoint.X, source.insertPoint.Y, source.insertPoint.Z) With {
                    .id = source.insertPoint.id, .model_id = source.insertPoint.model_id, .label = source.insertPoint.label}
            End If
            height = source.height
            hAlign = source.hAlign
            vAlign = source.vAlign
            rotate = source.rotate
            width_factor = source.width_factor
            font_name = source.font_name
            font_weight = source.font_weight
        End Sub

        ''' <summary>Trả bounds hiện hành từ cache theo toàn bộ hình thức chữ và điểm chèn; đổi font/nội dung/scale tự làm mất hit.</summary>
        Public Overrides Function Get_Bounds() As System.Windows.Rect
            Return clsRCB_TextMeasure.Get_Bounds(Me)
        End Function
    End Class

    Public Shared Function Get_Drawing_Source(control As ctrDrawingVisual) As KCS_DrawingObjectData
        If Get_Source_Handler IsNot Nothing Then
            Return Get_Source_Handler.Invoke(control)
        End If
        Dim source As KCS_DrawingObjectData = Nothing
        _sources.TryGetValue(control, source)
        Return source
    End Function
End Class
