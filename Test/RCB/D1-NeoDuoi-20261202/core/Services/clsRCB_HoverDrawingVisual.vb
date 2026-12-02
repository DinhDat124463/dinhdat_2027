Imports System.Globalization
Imports System.Windows
Imports System.Windows.Media
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual
Imports kcs_drawingvisual.clsSYS_TYPE

''' <summary>Giữ cây visual vector của Designer khi chọn/hover/quét; chỉ thay nhánh vừa đổi để WPF dùng lại bounds nhánh tĩnh, không đo lại ghi chú hoặc dựng lại toàn cảnh.</summary>
Friend Class clsRCB_HoverDrawingVisual
    Inherits clsRCB_CachedDrawingVisual

    ''' <summary>Cây visual theo đúng thứ tự primitive; nhánh tĩnh giữ bounds WPF khi chỉ một nhánh chọn/hover thay đổi.</summary>
    Private _scene As ContainerVisual
    ''' <summary>Membership viewport của cây hiện hành; nguồn hoặc transform đổi phải dựng lại cây.</summary>
    Private _source As List(Of cSTR_DrawingObject)
    ''' <summary>Phân biệt cây nền đã sẵn với hover đã được áp dụng, để Draw mới luôn buộc View xét lại cùng tập hover.</summary>
    Private _hoverIsCurrent As Boolean
    ''' <summary>Ma trận viewport dùng để dựng nét theo độ dày màn hình; thay đổi viewport phải dựng lại cây.</summary>
    Private _matrix As Matrix
    ''' <summary>Transform được đẩy vào DrawingContext của từng visual như renderer gốc, tránh sai khác làm tròn alpha của glyph qua Visual.Transform.</summary>
    Private _transform As Transform
    ''' <summary>Tỷ lệ kỹ thuật của cây hiện hành, dùng nhận biết pen đã đổi dù ma trận viewport còn như cũ.</summary>
    Private _drawingScale As Decimal
    ''' <summary>Chế độ độ dày nét đã dùng khi dựng cây; thay đổi phải nhận lại vector qua renderer chung.</summary>
    Private _withThickness As Boolean
    ''' <summary>Nhóm có thể đổi màu, ánh xạ theo đúng instance primitive của viewport.</summary>
    Private ReadOnly _strokes As New Dictionary(Of cSTR_DrawingObject, DrawingVisual)()
    ''' <summary>Vector nét nguyên trạng trước hover, kể cả màu của lựa chọn đã xác nhận.</summary>
    Private ReadOnly _normal As New Dictionary(Of cSTR_DrawingObject, DrawingGroup)()
    ''' <summary>Vector tô sáng tạo bằng renderer hiện có, giữ theo màu hover hoặc quét hiện hành.</summary>
    Private ReadOnly _highlighted As New Dictionary(Of cSTR_DrawingObject, DrawingGroup)()
    Private _hoverColor As ENUM_Color
    ''' <summary>Nhóm nền theo mã thanh/mảnh, giữ vị trí dưới toàn bộ nội dung dầm.</summary>
    Private ReadOnly _backgrounds As New Dictionary(Of String, List(Of DrawingVisual))(StringComparer.Ordinal)
    ''' <summary>Vector nền đã đo một lần trong viewport hiện tại, mỗi nhóm hiển thị chỉ nhận hoặc bỏ vector này.</summary>
    Private ReadOnly _backgroundDrawings As New Dictionary(Of DrawingVisual, DrawingGroup)()
    ''' <summary>Các nét đang hover để phục hồi đúng phần vừa rời vùng quét.</summary>
    Private _activeStrokes As New HashSet(Of cSTR_DrawingObject)()
    ''' <summary>Các thanh/mảnh có nền hover đang hiện.</summary>
    Private _activePieces As New HashSet(Of String)(StringComparer.Ordinal)
    ''' <summary>Nhánh vector của từng hàng ghi chú kéo được, gồm nền chọn nếu có.</summary>
    Private ReadOnly _noteRows As New Dictionary(Of String, List(Of DrawingVisual))(StringComparer.Ordinal)
    ''' <summary>Nhánh gốc đang ẩn trong lúc preview cụm kéo.</summary>
    Private ReadOnly _hiddenNoteRows As New List(Of DrawingVisual)()
    ''' <summary>Visual tạm chỉ chứa cụm ghi chú tại vị trí chuột hợp lệ cuối cùng.</summary>
    Private _noteDragVisual As DrawingVisual
    ''' <summary>Primitive cụm kéo hợp lệ cuối để hiện lại nếu viewport được dựng mới trong lúc giữ chuột.</summary>
    Private _noteDragPreview As KCS_DrawingObjectData

    ''' <summary>Nhận viewport của control hiện có, giữ renderer glyph và primitive dùng chung.</summary>
    Public Sub New(viewport As KCS_Viewport2D)
        MyBase.New(viewport)
    End Sub

    ''' <summary>Nhận bản vẽ hoặc viewport mới, dựng cây vector bằng renderer hiện có; lượt chỉ đổi lựa chọn dùng lại nhánh tĩnh qua Try_Draw_Selection.</summary>
    Public Overrides Sub Draw(objects As List(Of cSTR_DrawingObject))
        Draw_Hover_Ex_Clear()
        Draw_Hover_Ex_Create_Scene(objects)
        If _noteDragPreview IsNot Nothing Then Draw_Note_Drag(_noteDragPreview)
    End Sub

    ''' <summary>Giải phóng mọi nhóm thuộc viewport cũ; không dựng lại vector trong bước chuyển sang cây hover.</summary>
    Private Sub Draw_Hover_Ex_Clear()
        _scene = Nothing
        _source = Nothing
        _hoverIsCurrent = False
        Children.Clear()
        _strokes.Clear()
        _normal.Clear()
        _highlighted.Clear()
        _backgrounds.Clear()
        _backgroundDrawings.Clear()
        _activeStrokes.Clear()
        _activePieces.Clear()
        _noteRows.Clear()
        _hiddenNoteRows.Clear()
        _noteDragVisual = Nothing
    End Sub

    ''' <summary>Cho View biết cây hover đã bị Draw làm mất hiệu lực, kể cả khi danh sách hover chưa đổi.</summary>
    Friend ReadOnly Property Has_Hover As Boolean
        Get
            Return Has_Scene AndAlso _hoverIsCurrent
        End Get
    End Property

    ''' <summary>Cây nền còn khớp viewport, kể cả khi chưa có lượt hover; dùng cho cập nhật lựa chọn và kết thúc tương tác.</summary>
    Friend ReadOnly Property Has_Scene As Boolean
        Get
            Return _scene IsNot Nothing AndAlso _matrix = SYS_Viewport.GetTransform().Value AndAlso _drawingScale = SYS_Viewport.DrawingScale AndAlso _withThickness = SYS_Viewport.isWith_Thickness
        End Get
    End Property

    ''' <summary>Cập nhật các nhóm vector vào/ra vùng hover; không thay membership, metadata hoặc dữ liệu hình học của nguồn.</summary>
    Friend Sub Draw_Hover(source As List(Of cSTR_DrawingObject), preview As List(Of cSTR_DrawingObject), Optional hoverColor As ENUM_Color = ENUM_Color.Red)
        If Not Has_Scene OrElse Not Object.ReferenceEquals(source, _source) Then
            Draw_Hover_Ex_Clear()
            Draw_Hover_Ex_Create_Scene(source)
        End If
        Dim colorChanged As Boolean = _hoverColor <> hoverColor
        If colorChanged Then
            _highlighted.Clear()
            _hoverColor = hoverColor
        End If
        Dim strokes As New HashSet(Of cSTR_DrawingObject)(preview.Where(Function(item) _strokes.ContainsKey(item) AndAlso Draw_Hover_Ex_Is_Stroke(item)))
        For Each item In _activeStrokes
            If Not strokes.Contains(item) Then
                Draw_Hover_Ex_Present(_strokes(item), _normal(item))
            End If
        Next
        For Each item In strokes
            If Not colorChanged AndAlso _activeStrokes.Contains(item) Then Continue For
            If Not _highlighted.ContainsKey(item) Then
                Dim originalColor = item.stroke_color
                Dim originalWidth = item.display_stroke_multiplier
                Try
                    If item.indentify_data.object_type = ENUM_ElementType.Model_Line Then
                        item.stroke_color = ENUM_Color.Green
                    Else
                        item.stroke_color = hoverColor
                    End If
                    item.display_stroke_multiplier = 2
                    _highlighted.Add(item, Draw_Hover_Ex_Capture(New List(Of cSTR_DrawingObject) From {item}))
                Finally
                    item.stroke_color = originalColor
                    item.display_stroke_multiplier = originalWidth
                End Try
            End If
            Draw_Hover_Ex_Present(_strokes(item), _highlighted(item))
        Next
        Dim pieces As New HashSet(Of String)(StringComparer.Ordinal)
        For Each item In preview
            If item.indentify_data.object_type = ENUM_ElementType.Slab_Rebar_Top Then
                Dim identity = item.indentify_data
                pieces.Add(identity.object_id.ToString(CultureInfo.InvariantCulture) & ":" & identity.object_part_id.ToString(CultureInfo.InvariantCulture))
            End If
        Next
        For Each key In _activePieces
            If Not pieces.Contains(key) AndAlso _backgrounds.ContainsKey(key) Then
                For Each group In _backgrounds(key)
                    Draw_Hover_Ex_Present(group, Nothing)
                Next
            End If
        Next
        For Each key In pieces
            If _activePieces.Contains(key) OrElse Not _backgrounds.ContainsKey(key) Then Continue For
            For Each group In _backgrounds(key)
                Draw_Hover_Ex_Present(group, _backgroundDrawings(group))
            Next
        Next
        _activeStrokes = strokes
        _activePieces = pieces
        _hoverIsCurrent = True
    End Sub

    ''' <summary>Dựng các vùng nền theo đúng renderer ghi chú và tách cây thành nhóm tĩnh/nhóm nét tương tác theo thứ tự nguồn.</summary>
    Private Sub Draw_Hover_Ex_Create_Scene(source As List(Of cSTR_DrawingObject))
        PreparePenCache()
        _scene = New ContainerVisual()
        _source = source
        _transform = SYS_Viewport.GetTransform()
        _matrix = _transform.Value
        _drawingScale = SYS_Viewport.DrawingScale
        _withThickness = SYS_Viewport.isWith_Thickness
        Dim identities = source.Where(Function(item) item.indentify_data IsNot Nothing).Select(Function(item) item.indentify_data)
        Dim backgrounds = clsRCB_RebarNotes.Create_Note_Highlights(source, identities)
        For Each item In backgrounds
            Dim lastSeparator = item.xdata.LastIndexOf(":"c)
            Dim pieceSeparator = item.xdata.LastIndexOf(":"c, lastSeparator - 1)
            Dim key = item.xdata.Substring(pieceSeparator + 1)
            If Not _backgrounds.ContainsKey(key) Then _backgrounds.Add(key, New List(Of DrawingVisual)())
            Dim group As New DrawingVisual()
            _backgrounds(key).Add(group)
            _backgroundDrawings.Add(group, Draw_Hover_Ex_Capture(New List(Of cSTR_DrawingObject) From {item}))
            _scene.Children.Add(group)
        Next
        Dim staticObjects As New List(Of cSTR_DrawingObject)()
        Dim geometryOutline As cSTR_DrawingPolyline = Nothing
        For Each item In source
            Dim interactive As Boolean = Draw_Hover_Ex_Is_Stroke(item)
            If item.indentify_data IsNot Nothing AndAlso item.indentify_data.object_type = ENUM_ElementType.Truc Then interactive = True
            Dim detail As String = clsRCB_RebarNotes.Get_Note_Identity(item.xdata)
            Dim noteRow As String = Draw_Note_Drag_Ex_Get_Row(detail)
            If noteRow IsNot Nothing Then interactive = True
            If detail = clsRCB_GeometrySelection.SelectionOutlineTag Then
                geometryOutline = DirectCast(item, cSTR_DrawingPolyline)
                Continue For
            End If
            If detail IsNot Nothing AndAlso (detail.StartsWith("RCB_LANE_CAPTION_", StringComparison.Ordinal) OrElse detail.StartsWith("RCB_NOTE_HIGHLIGHT_:", StringComparison.Ordinal)) Then interactive = True
            If Not interactive Then
                staticObjects.Add(item)
                Continue For
            End If
            If staticObjects.Count > 0 Then
                Dim staticVisual As New DrawingVisual()
                Draw_Hover_Ex_Present(staticVisual, Draw_Hover_Ex_Capture(staticObjects))
                _scene.Children.Add(staticVisual)
                staticObjects.Clear()
            End If
            If _strokes.ContainsKey(item) Then
                _scene.Children.Add(_strokes(item))
                Continue For
            End If
            Dim normal = Draw_Hover_Ex_Capture(New List(Of cSTR_DrawingObject) From {item})
            Dim group As New DrawingVisual()
            Draw_Hover_Ex_Present(group, normal)
            _scene.Children.Add(group)
            _strokes.Add(item, group)
            _normal.Add(item, normal)
            If noteRow IsNot Nothing Then
                If Not _noteRows.ContainsKey(noteRow) Then _noteRows.Add(noteRow, New List(Of DrawingVisual)())
                _noteRows(noteRow).Add(group)
            End If
        Next
        If staticObjects.Count > 0 Then
            Dim staticVisual As New DrawingVisual()
            Draw_Hover_Ex_Present(staticVisual, Draw_Hover_Ex_Capture(staticObjects))
            _scene.Children.Add(staticVisual)
        End If
        If geometryOutline IsNot Nothing Then Draw_Hover_Ex_Present_Geometry_Outline(geometryOutline)
        Using context = RenderOpen()
        End Using
        Children.Add(_scene)
    End Sub

    ''' <summary>Ẩn các hàng gốc một lần rồi chỉ cập nhật vector cụm kéo; giữ nguyên cây hình dầm và DIM.</summary>
    Friend Sub Draw_Note_Drag(moved As KCS_DrawingObjectData)
        _noteDragPreview = moved
        If _noteDragVisual Is Nothing Then
            Dim identities = moved.Select(Function(item) clsRCB_RebarNotes.Get_Note_Identity(item.xdata)).Distinct()
            For Each identity In identities
                Dim row As List(Of DrawingVisual) = Nothing
                If identity Is Nothing OrElse Not _noteRows.TryGetValue(identity, row) Then Continue For
                For Each visual In row
                    visual.Opacity = 0D
                    _hiddenNoteRows.Add(visual)
                Next
            Next
            _noteDragVisual = New DrawingVisual()
            _scene.Children.Add(_noteDragVisual)
        End If
        Draw_Hover_Ex_Present(_noteDragVisual, Draw_Hover_Ex_Capture(moved.OrderBy(Function(item) item.order_id)))
    End Sub

    ''' <summary>Bỏ lớp kéo và hiện lại các nhánh gốc trước khi nhận kết quả hoặc hủy.</summary>
    Friend Sub Clear_Note_Drag()
        _noteDragPreview = Nothing
        If _noteDragVisual Is Nothing Then Return
        _scene.Children.Remove(_noteDragVisual)
        _noteDragVisual = Nothing
        For Each visual In _hiddenNoteRows
            visual.Opacity = 1D
        Next
        _hiddenNoteRows.Clear()
    End Sub

    ''' <summary>Lấy khóa hàng của ghi chú hoặc vùng chọn đi cùng hàng đó.</summary>
    Private Function Draw_Note_Drag_Ex_Get_Row(detail As String) As String
        If detail Is Nothing Then Return Nothing
        Const highlightPrefix As String = "RCB_NOTE_HIGHLIGHT_"
        If detail.StartsWith(highlightPrefix, StringComparison.Ordinal) Then
            Dim separator = detail.IndexOf(":"c, highlightPrefix.Length)
            If separator >= 0 Then detail = detail.Substring(highlightPrefix.Length, separator - highlightPrefix.Length)
        End If
        If clsRCB_RebarNotes.Is_Draggable_Note_Identity(detail) Then Return detail
        Return Nothing
    End Function

    ''' <summary>Vẽ viền chọn trên cây Designer với bề dày 2 DIP, giữ độ rõ khi zoom hoặc bật độ dày nét bản vẽ.</summary>
    Private Sub Draw_Hover_Ex_Present_Geometry_Outline(outline As cSTR_DrawingPolyline)
        Dim points = outline.points.Select(Function(point) New Point(point.X, point.Y)).ToList()
        Dim segment As New PolyLineSegment(points.Skip(1), True)
        Dim figure As New PathFigure(points(0), {segment}, True) With {.IsFilled = False}
        Dim geometry As New PathGeometry({figure})
        Dim pen As New Pen(New SolidColorBrush(outline.stroke_color_byInput), 2D / SYS_Viewport.Scale)
        Dim visual As New DrawingVisual()
        Using context = visual.RenderOpen()
            context.PushTransform(_transform)
            context.DrawGeometry(Nothing, pen, geometry)
            context.Pop()
        End Using
        _scene.Children.Add(visual)
    End Sub

    ''' <summary>Đổi đúng nội dung một visual con, để WPF giữ bounds các visual tĩnh bên cạnh; Nothing xóa lớp hover.</summary>
    Private Sub Draw_Hover_Ex_Present(target As DrawingVisual, drawing As DrawingGroup)
        Using context = target.RenderOpen()
            context.PushTransform(_transform)
            If drawing IsNot Nothing Then context.DrawDrawing(drawing)
            context.Pop()
        End Using
    End Sub

    ''' <summary>Nhận nét làn, thép dọc và cốt đai có định danh chọn.</summary>
    Private Function Draw_Hover_Ex_Is_Stroke(item As cSTR_DrawingObject) As Boolean
        If item.indentify_data Is Nothing Then Return False
        If TypeOf item Is cSTR_DrawingLine AndAlso clsRCB_GeometrySelection.Is_Stirrup_Pick(item.indentify_data) Then Return True
        If item.indentify_data.object_type <> ENUM_ElementType.Model_Line AndAlso item.indentify_data.object_type <> ENUM_ElementType.Slab_Rebar_Top Then Return False
        Return Not TypeOf item Is cSTR_DrawingText AndAlso Not TypeOf item Is cSTR_DrawingCircle AndAlso Not TypeOf item Is cSTR_DrawingPolygon
    End Function

    ''' <summary>Cập nhật primitive vừa đổi màu/nền trong cùng nguồn và viewport; nguồn, transform, tỷ lệ kỹ thuật hoặc chế độ nét đổi trả False để caller dựng lại đúng cây.</summary>
    Friend Function Try_Draw_Selection(source As List(Of cSTR_DrawingObject), changed As IEnumerable(Of cSTR_DrawingObject)) As Boolean
        If Not Has_Scene OrElse Not Object.ReferenceEquals(source, _source) Then Return False
        For Each item In changed.Distinct()
            Dim visual As DrawingVisual = Nothing
            If Not _strokes.TryGetValue(item, visual) Then Continue For
            Dim normal = Draw_Hover_Ex_Capture(New List(Of cSTR_DrawingObject) From {item})
            _normal(item) = normal
            _highlighted.Remove(item)
            Draw_Hover_Ex_Present(visual, normal)
        Next
        Return True
    End Function

    ''' <summary>Dựng vector bất biến bằng đúng renderer đang dùng, giữ glyph và độ dày/net đứt của viewport hiện tại.</summary>
    Private Function Draw_Hover_Ex_Capture(objects As IEnumerable(Of cSTR_DrawingObject)) As DrawingGroup
        Dim result As New DrawingGroup()
        Using context = result.Open()
            Draw_Ex_Draw_Objects(context, objects)
        End Using
        result.Freeze()
        Return result
    End Function
End Class
