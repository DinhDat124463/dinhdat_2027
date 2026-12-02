Imports System.Globalization
Imports System.Windows
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Cập nhật màu chọn trên primitive Designer đã nạp; lưu nền ghi chú vô hình để DrawingVisual dùng lại thứ tự và khung bao, không sửa model hoặc thư viện chung.</summary>
Public NotInheritable Class clsRCB_SelectionRenderer
    ''' <summary>Tiền tố riêng của nhãn chiều dài trên làn; không cấp metadata chọn cho chữ phụ.</summary>
    Private Const CaptionPrefix As String = "RCB_LANE_CAPTION_"
    ''' <summary>Bản vẽ tương tác hiện hành, chỉ chứa nền ghi chú đang thực sự được chọn.</summary>
    Private _drawing As KCS_DrawingObjectData
    ''' <summary>Nguồn palette đã nạp, dùng nhận biết preview hoặc theme đã thay bản vẽ.</summary>
    Private _previewSource As KCS_DrawingObjectData
    ''' <summary>Primitive đầu tiên sau khi nạp; đổi tham chiếu khi theme tạo một bộ primitive khác.</summary>
    Private _nativeSentinel As cSTR_DrawingObject
    ''' <summary>Đầu ra render chỉ đọc sở hữu cache dò ghi chú; thay cache khi nguồn đổi tham chiếu.</summary>
    Private _notePickSource As KCS_DrawingObjectData
    ''' <summary>Khung glyph đã đo theo mm mô hình, chỉ gắn với đối tượng trong đầu ra render hiện hành.</summary>
    Private _notePickBounds As Dictionary(Of cSTR_DrawingObject, Rect)
    ''' <summary>Các nét/chữ nguồn và native theo khóa mảnh thép, đoạn quét hoặc chỉ số trục; lập một lần khi nhận drawing.</summary>
    Private ReadOnly _strokeTargets As New Dictionary(Of String, List(Of cSTR_DrawingObject))(StringComparer.Ordinal)
    ''' <summary>Màu gốc từng primitive, bao gồm màu theo palette tối để khôi phục chính xác khi bỏ chọn.</summary>
    Private ReadOnly _originalColors As New Dictionary(Of cSTR_DrawingObject, ENUM_Color)()
    ''' <summary>Độ đậm hiển thị gốc của từng primitive; không đổi lineweight CAD.</summary>
    Private ReadOnly _originalWidths As New Dictionary(Of cSTR_DrawingObject, Double)()
    ''' <summary>Trạng thái chọn gốc của từng primitive; đoạn/trục chưa chọn giữ nguyên cả giá trị mặc định khi bỏ chọn.</summary>
    Private ReadOnly _originalSelectionStates As New Dictionary(Of cSTR_DrawingObject, ENUM_Selection_Status)()
    ''' <summary>Nền ghi chú nguồn theo từng mảnh, đo một lần khi nạp bản vẽ cấu trúc.</summary>
    Private ReadOnly _backgrounds As New Dictionary(Of String, KCS_DrawingObjectData)(StringComparer.Ordinal)
    ''' <summary>Nền ghi chú trong bộ primitive native, có thể dùng chung đối tượng nguồn ở chế độ sáng.</summary>
    Private ReadOnly _nativeBackgrounds As New Dictionary(Of String, KCS_DrawingObjectData)(StringComparer.Ordinal)
    ''' <summary>Các khóa mảnh thép, đoạn quét và trục đã tô ở lượt trước, dùng cập nhật đúng phần thêm/bớt.</summary>
    Private ReadOnly _selectedKeys As New HashSet(Of String)(StringComparer.Ordinal)
    ''' <summary>Primitive vừa đổi trạng thái của lượt cập nhật, gồm nguồn/native; renderer chỉ nhận những instance thuộc cây viewport hiện hành.</summary>
    Friend ReadOnly Property Changed_Primitives As New List(Of cSTR_DrawingObject)()

    ''' <summary>Liên kết nhãn trên làn với mảnh để đổi màu cùng thép; chữ vẫn không tham gia hover/pick.</summary>
    Public Sub Register_Caption(caption As cSTR_DrawingText, barId As Integer, partId As Integer)
        caption.xdata = CaptionPrefix & barId.ToString(CultureInfo.InvariantCulture) & ":" & partId.ToString(CultureInfo.InvariantCulture)
    End Sub

    ''' <summary>Nạp một bản vẽ trung tính, lập chỉ mục nét chọn và nền chữ/vòng một lần; nền chưa chọn có cả fill và nét tắt nhưng giữ nguyên bounds native.</summary>
    Public Sub Set_Drawing(control As ctrDrawingVisual, drawing As KCS_DrawingObjectData, pickIdentities As IDictionary(Of Integer, cSTR_DrawingObject_IndentifyData), owner As cSTR_RCB_DrawingBeamOwner, renderData As KCS_DrawingObjectData)
        _drawing = drawing
        If Not Object.ReferenceEquals(_notePickSource, renderData) Then
            _notePickSource = renderData
            _notePickBounds = clsRCB_RebarNotes.Try_Pick_Note_Ex_Measure_Bounds(renderData)
        End If
        _previewSource = Nothing
        _nativeSentinel = Nothing
        _strokeTargets.Clear()
        _originalColors.Clear()
        _originalWidths.Clear()
        _originalSelectionStates.Clear()
        _backgrounds.Clear()
        _nativeBackgrounds.Clear()
        _selectedKeys.Clear()
        Changed_Primitives.Clear()
        Dim pieceObjects As New Dictionary(Of String, List(Of cSTR_DrawingObject))(StringComparer.Ordinal)
        For Each item In drawing
            Set_Drawing_Ex_Register_Stroke(item, pickIdentities)
            Dim key As String = Set_Drawing_Ex_Get_Piece_Key(item.indentify_data, pickIdentities)
            If key Is Nothing Then Continue For
            If Not pieceObjects.ContainsKey(key) Then pieceObjects.Add(key, New List(Of cSTR_DrawingObject)())
            pieceObjects(key).Add(item)
        Next
        Dim preview As New KCS_DrawingObjectData()
        preview.AddRange(drawing)
        For Each piece In pieceObjects
            Dim identities = piece.Value.Select(Function(item) item.indentify_data)
            Dim regions = clsRCB_RebarNotes.Create_Note_Highlights(piece.Value, identities)
            If regions.Count = 0 Then Continue For
            For index As Integer = 0 To regions.Count - 1
                regions(index).xdata = "RCB_NOTE_HIGHLIGHT_:" & piece.Key & ":" & index.ToString(CultureInfo.InvariantCulture)
                regions(index).is_NotForCAD = True
            Next
            clsRCB_DrawingXData.Set_Beam_Owner(regions, owner.BeamId, owner.BeamName, owner.FloorId)
            Try_Update_Selection_Ex_Show_Backgrounds(regions, False)
            _backgrounds.Add(piece.Key, regions)
            preview.AddRange(regions)
        Next
        clsRCB_EditorTheme.Set_Drawing_Preview(control, preview)
        _previewSource = clsRCB_EditorTheme.Get_Drawing_Source(control)
        _nativeSentinel = control.SYS_DrawingObjectData.FirstOrDefault()
        Dim backgroundKeys As New Dictionary(Of String, String)(StringComparer.Ordinal)
        For Each piece In _backgrounds
            For Each region In piece.Value
                backgroundKeys.Add(region.xdata, piece.Key)
            Next
            _nativeBackgrounds.Add(piece.Key, New KCS_DrawingObjectData())
        Next
        For Each item In control.SYS_DrawingObjectData
            Set_Drawing_Ex_Register_Stroke(item, pickIdentities)
            Dim key As String = Nothing
            If item.xdata IsNot Nothing AndAlso backgroundKeys.TryGetValue(item.xdata, key) Then
                _nativeBackgrounds(key).Add(item)
            End If
        Next
    End Sub

    ''' <summary>Dò ghi chú bằng nghiệp vụ hiện có và khung glyph đã đo; nguồn khác cache vẫn dùng phép đo gốc để tránh nhầm sau sửa hình học.</summary>
    Public Function Pick_Note(renderData As KCS_DrawingObjectData, point As cSTR_Point, tolerance As Decimal, ByRef identity As String, ByRef anchorX As Decimal) As Boolean
        Dim bounds As Dictionary(Of cSTR_DrawingObject, Rect) = Nothing
        If Object.ReferenceEquals(_notePickSource, renderData) Then bounds = _notePickBounds
        Return clsRCB_RebarNotes.Try_Pick_Note_Ex_With_Bounds(renderData, point, tolerance, identity, anchorX, bounds)
    End Function

    ''' <summary>Trả khóa ID thanh:mảnh thật từ metadata tạm; không thay identity nguồn hoặc suy theo số hiệu.</summary>
    Private Function Set_Drawing_Ex_Get_Piece_Key(identity As cSTR_DrawingObject_IndentifyData, pickIdentities As IDictionary(Of Integer, cSTR_DrawingObject_IndentifyData)) As String
        If identity Is Nothing OrElse identity.object_type <> ENUM_ElementType.Slab_Rebar_Top Then Return Nothing
        Dim logicalIdentity As cSTR_DrawingObject_IndentifyData = Nothing
        If Not pickIdentities.TryGetValue(identity.object_id, logicalIdentity) Then logicalIdentity = identity
        If logicalIdentity.object_part_id <= 0 Then Return Nothing
        Return logicalIdentity.object_id.ToString(CultureInfo.InvariantCulture) & ":" & logicalIdentity.object_part_id.ToString(CultureInfo.InvariantCulture)
    End Function

    ''' <summary>Lập chỉ mục mảnh thép/làn/nhãn chiều dài, đoạn quét và toàn bộ primitive trục; giữ màu glyph/vòng/đường dẫn ghi chú thép chính thức.</summary>
    Private Sub Set_Drawing_Ex_Register_Stroke(item As cSTR_DrawingObject, pickIdentities As IDictionary(Of Integer, cSTR_DrawingObject_IndentifyData))
        If _originalColors.ContainsKey(item) Then Return
        Dim key As String = Nothing
        Dim detail As String = clsRCB_RebarNotes.Get_Note_Identity(item.xdata)
        If clsRCB_GeometrySelection.Is_Stirrup_Pick(item.indentify_data) Then
            key = "STIRRUP:" & item.indentify_data.object_part_id.ToString(CultureInfo.InvariantCulture)
        ElseIf TypeOf item Is cSTR_DrawingText AndAlso detail IsNot Nothing AndAlso detail.StartsWith(CaptionPrefix, StringComparison.Ordinal) Then
            key = detail.Substring(CaptionPrefix.Length)
        ElseIf TypeOf item Is cSTR_DrawingStructureElement_Rebar OrElse (TypeOf item Is cSTR_DrawingPolyline AndAlso detail IsNot Nothing AndAlso detail.StartsWith("RCB_ASSIGNED_", StringComparison.Ordinal)) Then
            key = Set_Drawing_Ex_Get_Piece_Key(item.indentify_data, pickIdentities)
        ElseIf item.indentify_data IsNot Nothing Then
            If item.indentify_data.object_type = ENUM_ElementType.Model_Line AndAlso detail IsNot Nothing AndAlso detail.StartsWith("RCB_GUIDE_", StringComparison.Ordinal) Then
                key = "GUIDE:" & item.indentify_data.object_id.ToString(CultureInfo.InvariantCulture)
            ElseIf item.indentify_data.object_type = ENUM_ElementType.Truc Then
                key = "AXIS:" & item.indentify_data.object_part_id.ToString(CultureInfo.InvariantCulture)
            End If
        End If
        If key Is Nothing Then Return
        If Not _strokeTargets.ContainsKey(key) Then _strokeTargets.Add(key, New List(Of cSTR_DrawingObject)())
        _strokeTargets(key).Add(item)
        _originalColors.Add(item, item.stroke_color)
        _originalWidths.Add(item, item.display_stroke_multiplier)
        If Not key.StartsWith("GUIDE:", StringComparison.Ordinal) AndAlso Not key.StartsWith("AXIS:", StringComparison.Ordinal) Then
            item.selection_status = ENUM_Selection_Status.None
        End If
        _originalSelectionStates.Add(item, item.selection_status)
    End Sub

    ''' <summary>Chỉ đổi các mảnh thép, đoạn quét, trục thêm/bớt và nền liên kết; trả False nếu preview/theme đã thay primitive. Không đo bounds, ghép drawing hoặc nạp lại palette/chỉ mục chọn.</summary>
    Public Function Try_Update_Selection(control As ctrDrawingVisual, drawing As KCS_DrawingObjectData, identities As IEnumerable(Of cSTR_DrawingObject_IndentifyData), owner As cSTR_RCB_DrawingBeamOwner,
                                         Optional segmentIds As IEnumerable(Of Integer) = Nothing, Optional axisIndexes As IEnumerable(Of Integer) = Nothing,
                                         Optional stirrupSpanIndex As Integer? = Nothing) As Boolean
        Changed_Primitives.Clear()
        If Not Object.ReferenceEquals(drawing, _drawing) OrElse _nativeSentinel Is Nothing Then Return False
        If Not Object.ReferenceEquals(_previewSource, clsRCB_EditorTheme.Get_Drawing_Source(control)) Then Return False
        If Not Object.ReferenceEquals(_nativeSentinel, control.SYS_DrawingObjectData.FirstOrDefault()) Then Return False
        Dim selectedKeys As New HashSet(Of String)(StringComparer.Ordinal)
        For Each identity In identities
            Dim key As String = identity.object_id.ToString(CultureInfo.InvariantCulture) & ":" & identity.object_part_id.ToString(CultureInfo.InvariantCulture)
            selectedKeys.Add(key)
        Next
        If segmentIds IsNot Nothing Then
            For Each segmentId In segmentIds
                selectedKeys.Add("GUIDE:" & segmentId.ToString(CultureInfo.InvariantCulture))
            Next
        End If
        If axisIndexes IsNot Nothing Then
            For Each axisIndex In axisIndexes
                selectedKeys.Add("AXIS:" & axisIndex.ToString(CultureInfo.InvariantCulture))
            Next
        End If
        If stirrupSpanIndex.HasValue Then
            selectedKeys.Add("STIRRUP:" & stirrupSpanIndex.Value.ToString(CultureInfo.InvariantCulture))
        End If
        For Each key In _selectedKeys
            If Not selectedKeys.Contains(key) Then Try_Update_Selection_Ex_Set_Target(key, False, owner)
        Next
        For Each key In selectedKeys
            If Not _selectedKeys.Contains(key) Then Try_Update_Selection_Ex_Set_Target(key, True, owner)
        Next
        _selectedKeys.Clear()
        _selectedKeys.UnionWith(selectedKeys)
        Return True
    End Function

    ''' <summary>Tô đoạn xanh, trục cam, thép và đai đỏ; trả màu gốc khi bỏ chọn.</summary>
    Private Sub Try_Update_Selection_Ex_Set_Target(key As String, selected As Boolean, owner As cSTR_RCB_DrawingBeamOwner)
        Dim targets As List(Of cSTR_DrawingObject) = Nothing
        If _strokeTargets.TryGetValue(key, targets) Then
            Dim isAxis As Boolean = key.StartsWith("AXIS:", StringComparison.Ordinal)
            For Each item In targets
                Changed_Primitives.Add(item)
                If selected Then
                    If key.StartsWith("GUIDE:", StringComparison.Ordinal) Then
                        item.stroke_color = ENUM_Color.Green
                    ElseIf isAxis Then
                        item.stroke_color = ENUM_Color.Orange
                    Else
                        item.stroke_color = ENUM_Color.Red
                    End If
                    If Not TypeOf item Is cSTR_DrawingText OrElse isAxis Then item.display_stroke_multiplier = 2D
                Else
                    item.stroke_color = _originalColors(item)
                    item.display_stroke_multiplier = _originalWidths(item)
                End If
                If selected Then
                    item.selection_status = ENUM_Selection_Status.None
                Else
                    item.selection_status = _originalSelectionStates(item)
                End If
            Next
        End If
        Dim regions As KCS_DrawingObjectData = Nothing
        If Not _backgrounds.TryGetValue(key, regions) Then Return
        Dim nativeRegions As KCS_DrawingObjectData = _nativeBackgrounds(key)
        Changed_Primitives.AddRange(nativeRegions)
        If selected Then
            clsRCB_DrawingXData.Set_Beam_Owner(regions, owner.BeamId, owner.BeamName, owner.FloorId)
            clsRCB_DrawingXData.Set_Beam_Owner(nativeRegions, owner.BeamId, owner.BeamName, owner.FloorId)
            _drawing.AddRange(regions)
        Else
            For Each region In regions
                _drawing.Remove(region)
            Next
        End If
        Try_Update_Selection_Ex_Show_Backgrounds(regions, selected)
        Try_Update_Selection_Ex_Show_Backgrounds(nativeRegions, selected)
    End Sub

    ''' <summary>Bật nền đỏ nhạt/viền trắng nét đứt hoặc tắt cả fill và nét; không đổi điểm, thứ tự hoặc khung bao đã nạp.</summary>
    Private Sub Try_Update_Selection_Ex_Show_Backgrounds(regions As KCS_DrawingObjectData, visible As Boolean)
        For Each region As cSTR_DrawingPolygon In regions
            region.suppress_stroke = Not visible
            If visible Then
                region.fill_brush = ENUM_Color.Red
            Else
                region.fill_brush = ENUM_Color.None
            End If
        Next
    End Sub
End Class
