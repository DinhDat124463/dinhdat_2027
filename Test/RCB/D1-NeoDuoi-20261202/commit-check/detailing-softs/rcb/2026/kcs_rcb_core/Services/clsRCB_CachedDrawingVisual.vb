Imports System.Runtime.CompilerServices
Imports System.Windows
Imports System.Windows.Media
Imports kcs_common.clsSYS_TYPE
Imports kcs_common.clsSYS_VAR
Imports kcs_drawingvisual
Imports kcs_drawingvisual.clsSYS_TYPE

''' <summary>Renderer preview RCB dùng lại vector chữ không đổi; hình học và glyph mới vẫn do renderer thư viện dựng, không sửa nguồn/CAD.</summary>
Public Class clsRCB_CachedDrawingVisual
    Inherits Global.kcs_drawingvisual.KCS_DrawingVisual

    ''' <summary>Cache yếu theo primitive chữ, tự giải phóng khi bản vẽ cũ không còn được dùng.</summary>
    Private ReadOnly _textDrawings As New ConditionalWeakTable(Of cSTR_DrawingText, Text_RenderCache)()

    ''' <summary>Lưu vector chữ cùng bản chụp các thuộc tính ảnh hưởng hiển thị để nhận biết thay đổi tại chỗ mà không sửa đối tượng nguồn.</summary>
    Private NotInheritable Class Text_RenderCache
        ''' <summary>Các giá trị chữ, vị trí, font và màu tại thời điểm dựng vector.</summary>
        Private ReadOnly _snapshot As cSTR_DrawingText
        ''' <summary>Ký hiệu đường kính được thư viện dùng khi chuyển chuỗi CAD thành chữ hiển thị.</summary>
        Private ReadOnly _diameterSymbol As String
        ''' <summary>Ngôn ngữ định dạng dùng khi thư viện dựng chữ.</summary>
        Private ReadOnly _cultureName As String
        ''' <summary>Nhóm vector đã dựng bằng đúng hàm DrawObjects của thư viện.</summary>
        Public ReadOnly Drawing As DrawingGroup

        ''' <summary>Nhận vector đã dựng và sao chép riêng các giá trị đầu vào, không giữ tham chiếu điểm có thể bị sửa của nguồn.</summary>
        Public Sub New(source As cSTR_DrawingText, rendered As DrawingGroup)
            _snapshot = New cSTR_DrawingText With {
                .text_string = source.text_string, .height = source.height, .font_name = source.font_name, .font_weight = source.font_weight,
                .insertPoint = New cSTR_Point(source.insertPoint.X, source.insertPoint.Y), .rotate = source.rotate, .width_factor = source.width_factor,
                .hAlign = source.hAlign, .vAlign = source.vAlign, .stroke_color = source.stroke_color, .stroke_color_byInput = source.stroke_color_byInput}
            _diameterSymbol = SYS_KCS_CONFIG_BarNote_KyHieuDuongKinh
            _cultureName = Globalization.CultureInfo.CurrentCulture.Name
            Drawing = rendered
        End Sub

        ''' <summary>Kiểm tra những đầu vào thật sự được renderer chữ dùng; zoom và pan không làm mất cache.</summary>
        Public Function Matches(source As cSTR_DrawingText) As Boolean
            Dim sameContent = _snapshot.text_string = source.text_string AndAlso _snapshot.height = source.height AndAlso
                _snapshot.font_name = source.font_name AndAlso _snapshot.font_weight.Equals(source.font_weight)
            Dim samePlacement = _snapshot.insertPoint.X = source.insertPoint.X AndAlso _snapshot.insertPoint.Y = source.insertPoint.Y AndAlso
                _snapshot.rotate = source.rotate AndAlso _snapshot.width_factor = source.width_factor AndAlso
                _snapshot.hAlign = source.hAlign AndAlso _snapshot.vAlign = source.vAlign
            Dim sameColor = _snapshot.stroke_color = source.stroke_color AndAlso _snapshot.stroke_color_byInput.Equals(source.stroke_color_byInput)
            Dim sameFormat = _diameterSymbol = SYS_KCS_CONFIG_BarNote_KyHieuDuongKinh AndAlso _cultureName = Globalization.CultureInfo.CurrentCulture.Name
            Return sameContent AndAlso samePlacement AndAlso sameColor AndAlso sameFormat
        End Function
    End Class

    ''' <summary>Liên kết với viewport hiện hành để dùng đúng tỷ lệ, pan và zoom.</summary>
    Public Sub New(viewport As KCS_Viewport2D)
        MyBase.New(viewport)
    End Sub

    ''' <summary>Thay đúng visual chính trong host hiện có; Designer có thể giữ thêm cây hover, các control còn lại chỉ dùng cache glyph. Giữ lớp tham chiếu và thứ tự visual.</summary>
    Public Shared Sub Attach(control As ctrDrawingVisual, Optional cacheHover As Boolean = False)
        If TypeOf control.SYS_DrawingVisual Is clsRCB_CachedDrawingVisual Then Return
        Dim previous = control.SYS_DrawingVisual
        Dim host = TryCast(VisualTreeHelper.GetParent(previous), VisualHost)
        If host Is Nothing Then Return
        Dim visuals As New List(Of Visual)()
        Dim replacement As clsRCB_CachedDrawingVisual
        If cacheHover Then
            replacement = New clsRCB_HoverDrawingVisual(control.SYS_Viewport)
        Else
            replacement = New clsRCB_CachedDrawingVisual(control.SYS_Viewport)
        End If
        replacement.Clip = previous.Clip
        For index As Integer = 0 To VisualTreeHelper.GetChildrenCount(host) - 1
            Dim child = DirectCast(VisualTreeHelper.GetChild(host, index), Visual)
            If Object.ReferenceEquals(child, previous) Then
                visuals.Add(replacement)
            Else
                visuals.Add(child)
            End If
        Next
        host.ClearAll()
        For Each child In visuals
            host.Add(child)
        Next
        control.SYS_DrawingVisual = replacement
    End Sub

    ''' <summary>Vẽ lại viewport theo thứ tự primitive, chỉ tái dựng glyph khi thuộc tính chữ thay đổi.</summary>
    Public Overrides Sub Draw(objects As List(Of cSTR_DrawingObject))
        PreparePenCache()
        Using context = RenderOpen()
            context.PushTransform(SYS_Viewport.GetTransform())
            Draw_Ex_Draw_Objects(context, objects)
            context.Pop()
        End Using
    End Sub

    ''' <summary>Giữ nguyên thứ tự vẽ và dựng lại hình học bằng renderer chung; chữ đã có được ghép lại bằng vector theo đúng vị trí trong danh sách.</summary>
    Protected Sub Draw_Ex_Draw_Objects(context As DrawingContext, objects As IEnumerable(Of cSTR_DrawingObject))
        Dim geometry As New List(Of cSTR_DrawingObject)()
        For Each item In objects
            Dim text = TryCast(item, cSTR_DrawingText)
            If text Is Nothing Then
                geometry.Add(item)
                Continue For
            End If
            If geometry.Count > 0 Then
                DrawObjects(context, geometry)
                geometry.Clear()
            End If
            Draw_Ex_Draw_Text(context, text)
        Next
        If geometry.Count > 0 Then DrawObjects(context, geometry)
    End Sub

    ''' <summary>Dùng lại vector chữ khi nội dung/kiểu/vị trí không đổi; cache miss vẫn gọi renderer chung để giữ đúng font, canh chữ và ký hiệu CAD.</summary>
    Private Sub Draw_Ex_Draw_Text(context As DrawingContext, text As cSTR_DrawingText)
        If String.IsNullOrEmpty(text.text_string) Then Return
        Dim cached As Text_RenderCache = Nothing
        If Not _textDrawings.TryGetValue(text, cached) OrElse Not cached.Matches(text) Then
            Dim drawing As New DrawingGroup()
            Using textContext = drawing.Open()
                DrawObjects(textContext, New List(Of cSTR_DrawingObject) From {text})
            End Using
            If drawing.CanFreeze Then drawing.Freeze()
            cached = New Text_RenderCache(text, drawing)
            _textDrawings.Remove(text)
            _textDrawings.Add(text, cached)
        End If
        context.DrawDrawing(cached.Drawing)
    End Sub

End Class
