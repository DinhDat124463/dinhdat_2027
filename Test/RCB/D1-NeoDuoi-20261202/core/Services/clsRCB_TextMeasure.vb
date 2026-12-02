Imports System.Globalization
Imports System.Windows
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE

''' <summary>Đo bound chữ bằng renderer chung. Lượt chia có thể dùng lại bound tại gốc chèn.</summary>
Friend NotInheritable Class clsRCB_TextMeasure
    ''' <summary>Cache riêng từng luồng, tối đa 65536 Rect để đủ các lượt thử vị trí của tầng nhiều dầm; không giữ model, drawing hoặc tài nguyên WPF.</summary>
    <ThreadStatic>
    Private Shared _bounds As Dictionary(Of Object, Rect)

    ''' <summary>Cache bound tại gốc theo kiểu chữ. Tách với bounds tại tọa độ thật của bản xem trước và Designer.</summary>
    <ThreadStatic>
    Private Shared _originBounds As Dictionary(Of Object, Rect)

    <ThreadStatic>
    Private Shared _translateBounds As Boolean

    ''' <summary>Chọn cách đo trên đúng luồng gọi trong phạm vi Using, kể cả khi renderer hoặc callback báo lỗi.</summary>
    Friend Shared Function Use_Translated_Bounds(Optional enabled As Boolean = True) As IDisposable
        Return New Translated_Bounds_Scope(enabled)
    End Function

    ''' <summary>Trả bound tại điểm chèn theo cách đo hiện hành.</summary>
    Friend Shared Function Get_Bounds(item As cSTR_DrawingObject) As Rect
        Dim text = TryCast(item, cSTR_DrawingText)
        If text Is Nothing Then Return item.Get_Bounds()
        If _translateBounds Then Return Get_Bounds_Ex_Translate(text)

        If _bounds Is Nothing Then _bounds = New Dictionary(Of Object, Rect)()
        Dim key = Get_Bounds_Ex_Get_Key(text)
        Dim bounds As Rect
        If Not _bounds.TryGetValue(key, bounds) Then
            bounds = Get_Bounds_Ex_Measure(text, text.insertPoint.X, text.insertPoint.Y)
            If _bounds.Count >= 65536 Then _bounds.Clear()
            _bounds.Add(key, bounds)
        End If
        Return bounds
    End Function

    ''' <summary>Cùng kiểu chữ dùng chung kích thước. Đặt bound về tọa độ mô hình bằng độ dịch điểm chèn.</summary>
    Private Shared Function Get_Bounds_Ex_Translate(text As cSTR_DrawingText) As Rect
        If _originBounds Is Nothing Then _originBounds = New Dictionary(Of Object, Rect)()
        Dim key = Get_Bounds_Ex_Get_Glyph_Key(text)
        Dim bounds As Rect
        If Not _originBounds.TryGetValue(key, bounds) Then
            bounds = Get_Bounds_Ex_Measure(text, 0D, 0D)
            If _originBounds.Count >= 4096 Then _originBounds.Clear()
            _originBounds.Add(key, bounds)
        End If
        If Not bounds.IsEmpty Then bounds.Offset(CDbl(text.insertPoint.X), CDbl(text.insertPoint.Y))
        Return bounds
    End Function

    Private Shared Function Get_Bounds_Ex_Measure(text As cSTR_DrawingText, x As Decimal, y As Decimal) As Rect
        Dim detached As New cSTR_DrawingText With {
            .text_string = text.text_string, .font_name = text.font_name, .font_weight = text.font_weight,
            .height = text.height, .width_factor = text.width_factor, .rotate = text.rotate,
            .hAlign = text.hAlign, .vAlign = text.vAlign, .insertPoint = New cSTR_Point(x, y)}
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Text.BoundsMiss")
            Return detached.Get_Bounds()
        End Using
    End Function

    ''' <summary>Tạo cùng khóa giá trị của glyph cho đo tại chỗ, nhận bounds worker và cache footprint; không giữ tham chiếu điểm mutable hoặc metadata ngoài renderer chữ.</summary>
    Friend Shared Function Get_Bounds_Ex_Get_Key(text As cSTR_DrawingText) As Object
        Return Tuple.Create(Get_Bounds_Ex_Get_Glyph_Key(text), text.insertPoint.X, text.insertPoint.Y)
    End Function

    Private Shared Function Get_Bounds_Ex_Get_Glyph_Key(text As cSTR_DrawingText) As Object
        Dim environment = Tuple.Create(text.font_weight.ToOpenTypeWeight(), CultureInfo.CurrentCulture.Name, kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_BarNote_KyHieuDuongKinh)
        Return Tuple.Create(text.text_string, text.font_name, text.height, text.width_factor, text.rotate, CInt(text.hAlign), CInt(text.vAlign), environment)
    End Function

    ''' <summary>Nhận bounds native đã đo trong worker sau khi caller xác thực toàn bộ môi trường; không nội suy, làm tròn hoặc đổi hình chữ.</summary>
    Friend Shared Sub Prime_Bounds(drawing As KCS_DrawingObjectData, measured As List(Of Rect))
        If drawing.Count <> measured.Count Then Throw New ArgumentException("Số bounds preview không khớp primitive.")
        If _bounds Is Nothing Then _bounds = New Dictionary(Of Object, Rect)()
        If _bounds.Count + measured.Count >= 65536 Then _bounds.Clear()
        For index As Integer = 0 To drawing.Count - 1
            Dim text = TryCast(drawing(index), cSTR_DrawingText)
            If text IsNot Nothing Then _bounds(Get_Bounds_Ex_Get_Key(text)) = measured(index)
        Next
    End Sub

    ''' <summary>Khôi phục cách đo của caller khi các lượt dựng lồng nhau trên STA.</summary>
    Private NotInheritable Class Translated_Bounds_Scope
        Implements IDisposable

        Private ReadOnly _previous As Boolean

        Public Sub New(enabled As Boolean)
            _previous = _translateBounds
            _translateBounds = enabled
        End Sub

        Public Sub Dispose() Implements IDisposable.Dispose
            _translateBounds = _previous
        End Sub
    End Class
End Class
