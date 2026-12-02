Imports System.Globalization
Imports System.Windows
Imports kcs_common.clsSYS_TYPE
Imports kcs_common.clsFunc_JSON
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Bố trí DIM chung trên nguồn rồi lấy đoạn kế thừa; bản chia giữ chữ gốc, kẹp đầu DIM tới biên hình và kiểm tra đầy đủ chữ/nét.</summary>
Public NotInheritable Class clsRCB_SplitPresentation
    ''' <summary>Cắt bản sao nguồn theo X; giữ DIM thật và giá trị gốc. Vùng hình tùy chọn giữ đủ gối, còn clip xác định nhịp/trục và DIM thuộc đoạn.</summary>
    Public Shared Function Try_Create(source As KCS_DrawingObjectData, clip As Rect, scale As Integer, ByRef result As KCS_DrawingObjectData, msg_error As List(Of String), Optional physicalClip As Nullable(Of Rect) = Nothing) As Boolean
        Return Try_Create_Ex_Build(source, clip, scale, result, msg_error, physicalClip, False)
    End Function

    ''' <summary>Bố trí DIM một lần trên hình dọc chưa có tên/hàng mặt cắt; bản gốc và các đoạn dùng chung kết quả native, không sửa drawing đầu vào.</summary>
    Friend Shared Function Try_Arrange_Source(source As KCS_DrawingObjectData, scale As Integer, ByRef result As KCS_DrawingObjectData, msg_error As List(Of String), Optional preserveLowerOrigins As Boolean = False) As Boolean
        Return Try_Arrange_Source_Ex_Cached(source, scale, result, msg_error, Nothing, preserveLowerOrigins:=preserveLowerOrigins)
    End Function

    ''' <summary>Giữ cùng pipeline DIM/trục/kiểm tra, chỉ dùng lại footprint bất biến trong cache Designer có môi trường phù hợp; không dùng lại kết quả hợp lệ/lỗi của bố cục khác.</summary>
    Friend Shared Function Try_Arrange_Source_Ex_Cached(source As KCS_DrawingObjectData, scale As Integer, ByRef result As KCS_DrawingObjectData, msg_error As List(Of String), cache As clsRCB_DesignerCache, Optional captureDiagnostic As Action(Of KCS_DrawingObjectData) = Nothing, Optional preserveLowerOrigins As Boolean = False, Optional editedSpan As Integer? = Nothing, Optional repairAfterDimensions As Func(Of Boolean) = Nothing) As Boolean
        msg_error.Clear()
        result = Nothing
        Dim uniqueSource As New KCS_DrawingObjectData()
        Dim seenDimensions As New HashSet(Of cSTR_DrawingDIM)()
        For Each item In source
            Dim dimension = TryCast(item, cSTR_DrawingDIM)
            If dimension IsNot Nothing AndAlso Not seenDimensions.Add(dimension) Then Continue For
            uniqueSource.Add(item)
        Next
        Dim normalized As New KCS_DrawingObjectData()
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Layout.Normalize")
            For Each item In clsRCB_DrawingXData.Copy_Drawing(uniqueSource)
                Dim dimension = TryCast(item, cSTR_DrawingDIM)
                If dimension Is Nothing Then
                    normalized.Add(item)
                    Continue For
                End If
                For Each singleDimension In Create_Single_Dimensions(dimension)
                    If String.IsNullOrEmpty(singleDimension.text_string) Then
                        singleDimension.text_string = clsRCB_DimensionLayout.Create_Preview(singleDimension).OfType(Of cSTR_DrawingText)().Single().text_string
                    End If
                    normalized.Add(singleDimension)
                Next
            Next
        End Using
        Dim axes As New KCS_DrawingObjectData()
        axes.AddRange(normalized.Where(Function(item) clsRCB_AxisLayout.Is_Axis_Object(item)))
        Dim content As New KCS_DrawingObjectData()
        content.AddRange(normalized.Where(Function(item) Not clsRCB_AxisLayout.Is_Axis_Object(item)))
        Dim placedAxes As KCS_DrawingObjectData = Nothing
        Dim renderer As clsRCB_PrimitiveClip
        If cache Is Nothing Then
            renderer = New clsRCB_PrimitiveClip(scale)
        Else
            renderer = cache.Create_Layout_Renderer(scale)
        End If
        Try_Arrange_Source_Ex_Clear_Type3_Bottom_Dimensions(content, scale, renderer)
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Layout.Axes")
            If Not clsRCB_AxisLayout.Try_Place_Complete_Ex_With_Renderer(axes, content, scale, placedAxes, msg_error, renderer) Then Return False
        End Using
        normalized = content
        normalized.AddRange(placedAxes)
        If normalized.Any(Function(item) If(item.xdata, String.Empty).StartsWith("RCB_SIMPLE_STIRRUP_NOTE_", StringComparison.Ordinal)) Then
            If Not clsRCB_SplitNotes.Try_Layout_Simple_Notes(normalized, renderer, msg_error) Then Return False
        End If
        Dim model = SYS_ConfigBeam
        Dim repairType3Notes As Boolean = model IsNot Nothing AndAlso model.List_Beam IsNot Nothing AndAlso model.List_Beam.Count = 1 AndAlso
            model.List_Beam(0).Type_Beam = ENUM_TYPE_NHANTHEP.Type3 AndAlso Not model.ShowDetachedLongitudinalBars
        Dim noteClip As New Rect(-1000000000000D, -1000000000000D, 2000000000000D, 2000000000000D)
        Try
            Validate_Layout_Ex_With_Renderer(normalized, renderer, requireClearProfileSteps:=True)
            Using clsRCB_DesignerPerformance.Measure_Step("Render.Layout.Notes")
                clsRCB_SplitNotes.Validate_Notes(normalized, noteClip, scale, renderer, editedSpan:=editedSpan, includeMiddleBars:=repairType3Notes)
            End Using
            result = normalized
            Return True
        Catch ex As InvalidOperationException When ex.Data.Contains("CollisionBounds")
            'Chỉ bố trí lại khi nguồn thực sự còn va chạm; giữ nguyên bố cục đã hợp lệ của các chế độ khác.
        End Try
        Dim bounds = Rect.Empty
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Layout.FallbackBounds")
            bounds = clsRCB_DetachedBars.Get_Render_Bounds(clsRCB_DrawingXData.Create_Preview_Drawing(normalized), renderer)
        End Using
        If Not bounds.IsEmpty Then bounds.Inflate(1D, 1D)
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Layout.Fallback")
            If Not Try_Create_Ex_Build(normalized, bounds, scale, result, msg_error, Nothing, False, True, renderer, captureDiagnostic, preserveLowerOrigins) Then Return False
        End Using
        If repairType3Notes Then
            Using clsRCB_DesignerPerformance.Measure_Step("Render.Layout.Type3Notes")
                Dim rendered As New cSTR_RCB_RenderResult With {.RenderedModel = model, .RenderedBars = molRender.List_Beam_Rebar_Rendered}
                Try_Arrange_Source_Ex_Clear_Type3_Bottom_Dimensions(result, scale, renderer, keepFoot:=True, includeMiddleBars:=True)
                clsRCB_SplitNotes.Repair_Type3_Source_Notes(result, rendered, bounds, scale, renderer)
                Try_Arrange_Source_Ex_Clear_Type3_Bottom_Dimensions(result, scale, renderer, keepFoot:=True)
                Try
                    clsRCB_SplitNotes.Validate_Notes(result, noteClip, scale, renderer, includeMiddleBars:=True)
                Catch ex As InvalidOperationException When ex.Data.Contains("CollisionBounds")
                    If repairAfterDimensions IsNot Nothing AndAlso repairAfterDimensions() Then
                        Return Try_Arrange_Source_Ex_Cached(source, scale, result, msg_error, cache, captureDiagnostic, preserveLowerOrigins, editedSpan)
                    End If
                    clsRCB_SplitNotes.Repair_Type3_Source_Notes(result, rendered, bounds, scale, renderer, combineShelfOffsets:=True)
                    Try
                        clsRCB_SplitNotes.Validate_Notes(result, noteClip, scale, renderer, includeMiddleBars:=True)
                    Catch remaining As InvalidOperationException When remaining.Data.Contains("CollisionBounds")
                        If String.Equals(TryCast(remaining.Data("ObstacleIdentity"), String), "RCB_DIM_REINFORCEMENT", StringComparison.Ordinal) AndAlso
                            Try_Arrange_Source_Ex_Clear_Type3_Upper_Row(result, noteClip, scale, renderer) Then
                            Return True
                        End If
                        msg_error.Add(remaining.Message)
                        If captureDiagnostic IsNot Nothing Then captureDiagnostic(clsRCB_DrawingXData.Capture_Diagnostic_Drawing(result, remaining, scale))
                        result = Nothing
                        Return False
                    End Try
                End Try
            End Using
        End If
        Return True
    End Function

    ''' <summary>Thử nâng nguyên hàng DIM gia cường trên khi chỉ còn vướng ghi chú. Giữ trạm X, số đo và chiều dài chân.</summary>
    Private Shared Function Try_Arrange_Source_Ex_Clear_Type3_Upper_Row(drawing As KCS_DrawingObjectData, noteClip As Rect, scale As Integer, renderer As clsRCB_PrimitiveClip) As Boolean
        Dim dimensions = drawing.OfType(Of cSTR_DrawingDIM)().Where(Function(item) Get_Identity(item) = "RCB_DIM_REINFORCEMENT" AndAlso Math.Abs(item.y1 - item.y2) < 0.001).ToList()
        If dimensions.Count = 0 Then Return False
        Dim original = dimensions.Select(Function(item) Tuple.Create(item.y1, item.y2)).ToArray()
        Dim stepY As Double = CDbl(Get_TextHeight(scale) / 2D)
        Dim accepted As Boolean = False
        Try
            For tier As Integer = 1 To 16
                For index As Integer = 0 To dimensions.Count - 1
                    dimensions(index).y1 = original(index).Item1 + tier * stepY
                    dimensions(index).y2 = original(index).Item2 + tier * stepY
                Next
                Try
                    clsRCB_SplitNotes.Validate_Notes(drawing, noteClip, scale, renderer, includeMiddleBars:=True)
                    Validate_Layout_Ex_With_Renderer(drawing, renderer, requireClearProfileSteps:=True)
                    accepted = True
                    Return True
                Catch collision As InvalidOperationException When collision.Data.Contains("CollisionBounds")
                    Continue For
                End Try
            Next
            Return False
        Finally
            If Not accepted Then
                For index As Integer = 0 To dimensions.Count - 1
                    dimensions(index).y1 = original(index).Item1
                    dimensions(index).y2 = original(index).Item2
                Next
            End If
        End Try
    End Function

    ''' <summary>Thử đưa DIM dưới ra ngoài thân khi vướng chân chỉ dốc Type3 hoặc ghi chú chống phình ở một nhịp. Giữ mốc X, trị số và có thể dời cả đầu gióng để giữ chiều dài chân.</summary>
    Private Shared Sub Try_Arrange_Source_Ex_Clear_Type3_Bottom_Dimensions(drawing As KCS_DrawingObjectData, scale As Integer, renderer As clsRCB_PrimitiveClip, Optional keepFoot As Boolean = False, Optional includeMiddleBars As Boolean = False)
        Dim stations As List(Of Decimal) = Nothing
        Dim isRising = clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(SYS_ConfigBeam, 0, stations)
        If Not isRising AndAlso Not includeMiddleBars Then Return
        Dim slopeNotes As New KCS_DrawingObjectData()
        Dim slopeIdentities As New HashSet(Of String)(StringComparer.Ordinal)
        For Each leader In drawing.OfType(Of cSTR_DrawingPolyline)()
            Dim identity = Get_Identity(leader)
            If includeMiddleBars AndAlso identity.StartsWith("RCB_MIDDLE_BAR_NOTE_", StringComparison.Ordinal) Then
                slopeIdentities.Add(identity)
                Continue For
            End If
            If Not isRising Then Continue For
            Dim isSlopeI = identity.StartsWith("RCB_BOTTOM_IM_NOTE_0_RISING_SLOPE_", StringComparison.Ordinal)
            Dim isK = identity.StartsWith("RCB_BOTTOM_KK3_NOTE_0_TYPE3_", StringComparison.Ordinal) AndAlso identity.EndsWith("_K", StringComparison.Ordinal)
            If Not isSlopeI AndAlso Not isK Then Continue For
            If leader.points.Count < 3 Then Continue For
            Dim foot = leader.points.Last()
            If foot.X > stations(2) AndAlso foot.X < stations(3) Then slopeIdentities.Add(identity)
        Next
        If slopeIdentities.Count = 0 OrElse molRender.List_Region_Beam.Count = 0 OrElse molRender.List_Region_Beam(0).Count = 0 Then Return
        slopeNotes.AddRange(drawing.Where(Function(item) slopeIdentities.Contains(Get_Identity(item))))
        Dim bottomY As Decimal = molRender.List_Region_Beam(0).Min(Function(point) point.Y)
        Dim stepY As Decimal = Get_TextHeight(scale) / 2D
        Dim clip As New Rect(-1000000000000D, -1000000000000D, 2000000000000D, 2000000000000D)
        For Each dimension In drawing.OfType(Of cSTR_DrawingDIM)()
            If Not Is_Bottom_Reinforcement_Dimension(dimension) OrElse dimension.text_string = "500" Then Continue For
            If Not includeMiddleBars AndAlso (Math.Max(dimension.x1, dimension.x2) <= stations(2) OrElse Math.Min(dimension.x1, dimension.x2) >= stations(3)) Then Continue For
            If Not Get_Identity(dimension).StartsWith("RCB_DIM_BOTTOM_REINFORCEMENT_0_", StringComparison.Ordinal) Then Continue For
            Dim dimensionOnly As New KCS_DrawingObjectData From {dimension}
            If clsRCB_SplitNotes.Try_Extract_Ex_Fits(slopeNotes, dimensionOnly, clip, renderer, New Dictionary(Of cSTR_DrawingObject, System.Windows.Media.Geometry)()) Then Continue For
            Dim originalY = clsRCB_DimensionLayout.Get_Line_Y(dimension)
            Dim originalStartY = dimension.y1
            Dim originalEndY = dimension.y2
            Dim accepted As Boolean = False
            Try
                For tier As Integer = 1 To 10
                    Dim rowY As Double = CDbl(bottomY - tier * stepY)
                    If keepFoot Then
                        Dim offsetY As Double = rowY - originalY
                        dimension.y1 = originalStartY + offsetY
                        dimension.y2 = originalEndY + offsetY
                    Else
                        clsRCB_DimensionLayout.Set_Line_Y(dimension, rowY)
                    End If
                    Dim rowBounds = clsRCB_DimensionLayout.Get_Row_Bounds_Ex_With_Renderer(dimensionOnly, renderer)
                    If rowBounds.IsEmpty OrElse rowBounds.Bottom >= CDbl(bottomY) Then Continue For
                    Try
                        Validate_Layout_Ex_With_Renderer(drawing, renderer, profileStepToCheck:=dimension)
                        accepted = True
                        Exit For
                    Catch ex As InvalidOperationException When ex.Data.Contains("CollisionBounds")
                        Continue For
                    End Try
                Next
            Finally
                If Not accepted Then
                    dimension.y1 = originalStartY
                    dimension.y2 = originalEndY
                    clsRCB_DimensionLayout.Set_Line_Y(dimension, originalY)
                End If
            End Try
        Next
    End Sub

    ''' <summary>Dùng solver chung trong vùng nhịp và hai gối. Các ghi chú nhịp khác chỉ là vật cản cố định; DIM ngoài vùng giữ hàng cũ nếu vẫn đo cùng mốc.</summary>
    Friend Shared Function Try_Arrange_Edited_Span(source As KCS_DrawingObjectData, previous As kcs_rcb_core.clsSYS_VAR.cSTR_RCB_RenderResult, editedSpan As Integer, scale As Integer, cache As clsRCB_DesignerCache, ByRef result As KCS_DrawingObjectData, msg_error As List(Of String), captureDiagnostic As Action(Of KCS_DrawingObjectData), preserveLowerOrigins As Boolean) As Boolean
        msg_error.Clear()
        result = Nothing
        Dim beam = kcs_rcb_core.clsSYS_VAR.SYS_ConfigBeam
        Dim spanStart = clsFunc_RCB.Get_Span_Start_X(beam, editedSpan)
        Dim spanEnd = spanStart + beam.List_Beam(editedSpan).Length
        Dim region = molRender.List_Region_Beam(editedSpan)
        Dim left = Math.Min(spanStart, region.Min(Function(point) point.X))
        Dim right = Math.Max(spanEnd, region.Max(Function(point) point.X))
        For index As Integer = editedSpan To editedSpan + 1
            Dim current = molRender.List_Region_Support(index)
            Dim original = previous.SupportRegions(index)
            Dim originalPoints = original.Select(Function(point) Tuple.Create(point.X, point.Y))
            If current.Select(Function(point) Tuple.Create(point.X, point.Y)).SequenceEqual(originalPoints) Then Continue For
            For Each point In current.Concat(original)
                left = Math.Min(left, point.X)
                right = Math.Max(right, point.X)
            Next
        Next
        Dim renderer = cache.Create_Layout_Renderer(scale)
        For Each item In source.Where(Function(value) clsRCB_RebarNotes.Get_Note_Span(value) = editedSpan)
            Dim bounds = renderer.Capture_Layout_Bounds(renderer.Capture_Layout_Footprint(item))
            If bounds.IsEmpty Then Continue For
            left = Math.Min(left, CDec(bounds.Left))
            right = Math.Max(right, CDec(bounds.Right))
        Next
        Dim local As New KCS_DrawingObjectData()
        Dim retained As New KCS_DrawingObjectData()
        Dim fixedNotes As New KCS_DrawingObjectData()
        Dim fixedNoteKeys As New HashSet(Of String)(StringComparer.Ordinal)
        Dim fixedDimensions As New KCS_DrawingObjectData()
        Dim changedOutsideDimensions As New List(Of Rect)()
        Dim fixedDimensionKeys As New HashSet(Of Tuple(Of String, Double, Double, Double, Double, Integer))()
        Dim previousDimensions = previous.Drawing.OfType(Of cSTR_DrawingDIM)().ToLookup(AddressOf Try_Arrange_Edited_Span_Ex_Dimension_Key)
        Dim rebuildRisingRow As Boolean = False
        If editedSpan <> 0 Then
            Dim sourceRisingKeys = source.OfType(Of cSTR_DrawingDIM)().Where(AddressOf Is_Rising_Reinforcement_Dimension).
                Select(AddressOf Try_Arrange_Edited_Span_Ex_Dimension_Key)
            Dim previousRisingKeys = previous.Drawing.OfType(Of cSTR_DrawingDIM)().Where(AddressOf Is_Rising_Reinforcement_Dimension).
                Select(AddressOf Try_Arrange_Edited_Span_Ex_Dimension_Key)
            Dim sourceRisingRow As New HashSet(Of Tuple(Of String, Double, Double, Double, Double, Integer))(sourceRisingKeys)
            rebuildRisingRow = Not sourceRisingRow.SetEquals(previousRisingKeys)
            If rebuildRisingRow AndAlso sourceRisingRow.Count > 0 Then
                left = Math.Min(left, molRender.List_Region_Beam(0).Min(Function(point) point.X))
            End If
        End If
        Dim previousAxes = previous.Drawing.Where(AddressOf clsRCB_AxisLayout.Is_Axis_Object).ToLookup(Function(item) Get_Identity(item), StringComparer.Ordinal)
        Dim retainedAxes As New HashSet(Of String)(StringComparer.Ordinal)
        Dim visitedDimensions As New HashSet(Of cSTR_DrawingDIM)()
        For Each item In source
            Dim noteSpan = clsRCB_RebarNotes.Get_Note_Span(item)
            If noteSpan >= 0 AndAlso noteSpan <> editedSpan Then
                fixedNotes.Add(item)
                fixedNoteKeys.Add(Get_Identity(item))
                Continue For
            End If
            If clsRCB_AxisLayout.Is_Axis_Object(item) Then
                Dim identity = Get_Identity(item)
                Dim axis As Integer
                If Integer.TryParse(identity.Substring("RCB_AXIS_".Length), axis) AndAlso axis <> editedSpan AndAlso axis <> editedSpan + 1 AndAlso previousAxes.Contains(identity) Then
                    If retainedAxes.Add(identity) Then
                        Dim axes As New KCS_DrawingObjectData()
                        axes.AddRange(previousAxes(identity))
                        retained.AddRange(clsRCB_DrawingXData.Copy_Drawing(axes))
                    End If
                    Continue For
                End If
            End If
            Dim dimension = TryCast(item, cSTR_DrawingDIM)
            If dimension IsNot Nothing Then
                If Not visitedDimensions.Add(dimension) Then Continue For
                For Each singleDimension In Create_Single_Dimensions(dimension)
                    Dim key = Try_Arrange_Edited_Span_Ex_Dimension_Key(singleDimension)
                    Dim middle = (singleDimension.x1 + singleDimension.x2) / 2D
                    Dim outside = middle < spanStart OrElse middle > spanEnd
                    Dim original = previousDimensions(key).FirstOrDefault()
                    Dim intersects = Math.Min(singleDimension.x1, singleDimension.x2) <= right AndAlso Math.Max(singleDimension.x1, singleDimension.x2) >= left
                    Dim rebuildRowMember As Boolean = rebuildRisingRow AndAlso Is_Rising_Reinforcement_Dimension(singleDimension)
                    If outside AndAlso original IsNot Nothing AndAlso Not rebuildRowMember Then
                        Dim copy = clsRCB_DrawingXData.Copy_Drawing(New KCS_DrawingObjectData From {original})(0)
                        copy.id = singleDimension.id
                        retained.Add(copy)
                        If intersects Then
                            fixedDimensions.Add(copy)
                            fixedDimensionKeys.Add(key)
                        End If
                    ElseIf intersects OrElse original Is Nothing OrElse rebuildRowMember Then
                        local.Add(singleDimension)
                        If outside AndAlso (original Is Nothing OrElse rebuildRowMember) Then
                            changedOutsideDimensions.Add(Get_Bounds(New KCS_DrawingObjectData From {singleDimension}))
                        End If
                    Else
                        retained.Add(singleDimension)
                    End If
                Next
                Continue For
            End If
            If noteSpan = editedSpan OrElse Try_Arrange_Edited_Span_Ex_Touches(item, renderer, left, right) Then
                local.Add(item)
            Else
                retained.Add(item)
            End If
        Next
        Dim boundaryNotes As New KCS_DrawingObjectData()
        For Each group In fixedNotes.GroupBy(Function(item) Get_Identity(item))
            If group.Any(Function(item) Try_Arrange_Edited_Span_Ex_Touches(item, renderer, left, right) OrElse
                changedOutsideDimensions.Any(Function(bounds) bounds.IntersectsWith(renderer.Capture_Layout_Bounds(renderer.Capture_Layout_Footprint(item))))) Then
                boundaryNotes.AddRange(group)
            End If
        Next
        local.AddRange(boundaryNotes)
        local.AddRange(fixedDimensions)
        Dim arranged As KCS_DrawingObjectData = Nothing
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Layout.EditedSpan")
            If Not Try_Arrange_Source_Ex_Cached(local, scale, arranged, msg_error, cache, captureDiagnostic, preserveLowerOrigins, editedSpan) Then Return False
            arranged.RemoveAll(Function(item)
                                   Dim dimension = TryCast(item, cSTR_DrawingDIM)
                                   Return fixedNoteKeys.Contains(Get_Identity(item)) OrElse
                                       (dimension IsNot Nothing AndAlso fixedDimensionKeys.Contains(Try_Arrange_Edited_Span_Ex_Dimension_Key(dimension)))
                               End Function)
            Dim editedCount = arranged.Count
            arranged.AddRange(boundaryNotes)
            arranged.AddRange(fixedDimensions)
            Validate_Render_Layout(arranged, scale, renderer)
            Try
                Dim noteClip As New Rect(-1000000000000D, -1000000000000D, 2000000000000D, 2000000000000D)
                clsRCB_SplitNotes.Validate_Notes(arranged, noteClip, scale, renderer, editedSpan:=editedSpan)
            Catch ex As InvalidOperationException When ex.Data.Contains("CollisionBounds")
                'Giữ đầu ra đã dựng khi chỉ còn giao trình bày, theo quy tắc chung.
            End Try
            arranged.RemoveRange(editedCount, arranged.Count - editedCount)
        End Using
        retained.AddRange(arranged)
        retained.AddRange(fixedNotes)
        result = retained
        Return True
    End Function

    ''' <summary>Nhận DIM ngoài vùng theo mốc đo. Với hàng Type3 như D2, bỏ phần Y đã dịch khỏi khóa để giữ trọn hàng khi các mốc X còn khớp.</summary>
    Private Shared Function Try_Arrange_Edited_Span_Ex_Dimension_Key(dimension As cSTR_DrawingDIM) As Tuple(Of String, Double, Double, Double, Double, Integer)
        Dim identity = Get_Identity(dimension)
        If identity = Rising_Reinforcement_Row_Identity Then
            Return Tuple.Create(identity, dimension.x1, dimension.x2, 0.0R, 0.0R, CInt(dimension.dim_side))
        End If
        Return Tuple.Create(identity, dimension.x1, dimension.x2, dimension.y1, dimension.y2, CInt(dimension.dim_side))
    End Function

    ''' <summary>Lọc vật cản theo footprint native; vùng bê tông trong suốt dùng khung hình học làm đầu vào cho solver.</summary>
    Private Shared Function Try_Arrange_Edited_Span_Ex_Touches(item As cSTR_DrawingObject, renderer As clsRCB_PrimitiveClip, left As Decimal, right As Decimal) As Boolean
        Dim bounds = renderer.Capture_Layout_Bounds(renderer.Capture_Layout_Footprint(item))
        If bounds.IsEmpty Then bounds = item.Get_Bounds()
        Return Not bounds.IsEmpty AndAlso bounds.Right >= left AndAlso bounds.Left <= right
    End Function

    ''' <summary>Lấy đoạn từ nguồn đã bố trí; đầu DIM vượt biên hình được kẹp tới điểm cắt, giữ nguyên chữ gốc, hàng/style và drawing nguồn.</summary>
    Friend Shared Function Try_Extract(source As KCS_DrawingObjectData, clip As Rect, scale As Integer, ByRef result As KCS_DrawingObjectData, msg_error As List(Of String), physicalClip As Rect) As Boolean
        Return Try_Create_Ex_Build(source, clip, scale, result, msg_error, physicalClip, True)
    End Function

    ''' <summary>Lõi bản trình bày; nguồn đã bố trí, nhánh lấy đoạn chỉ kẹp đầu DIM của bản sao tới biên hình, không tự đổi hàng hoặc chữ gốc.</summary>
    Private Shared Function Try_Create_Ex_Build(source As KCS_DrawingObjectData, clip As Rect, scale As Integer, ByRef result As KCS_DrawingObjectData, msg_error As List(Of String), physicalClip As Nullable(Of Rect), preserveLayout As Boolean, Optional wholeSource As Boolean = False, Optional layoutRenderer As clsRCB_PrimitiveClip = Nothing, Optional captureDiagnostic As Action(Of KCS_DrawingObjectData) = Nothing, Optional preserveLowerOrigins As Boolean = False) As Boolean
        msg_error.Clear()
        result = Nothing
        Dim drawing As KCS_DrawingObjectData = Nothing
        Try
            If Not preserveLayout AndAlso layoutRenderer Is Nothing Then layoutRenderer = New clsRCB_PrimitiveClip(scale)
            Dim copied = clsRCB_DrawingXData.Copy_Drawing(source)
            Dim ordinary As New KCS_DrawingObjectData()
            Dim dimensions As New List(Of cSTR_DrawingDIM)()
            Dim noteGroups As New Dictionary(Of String, KCS_DrawingObjectData)(StringComparer.Ordinal)
            Dim axes As New KCS_DrawingObjectData()
            For Each item In copied
                Dim identity = Get_Identity(item)
                Dim dimension = TryCast(item, cSTR_DrawingDIM)
                If dimension IsNot Nothing Then
                    dimensions.AddRange(Create_Single_Dimensions(dimension))
                ElseIf identity.StartsWith("RCB_STIRRUP_NOTE_", StringComparison.Ordinal) Then
                    If Not noteGroups.ContainsKey(identity) Then noteGroups.Add(identity, New KCS_DrawingObjectData())
                    noteGroups(identity).Add(item)
                ElseIf identity.StartsWith("RCB_AXIS_", StringComparison.Ordinal) Then
                    axes.Add(item)
                Else
                    ordinary.Add(item)
                End If
            Next
            Dim clipper As New clsRCB_PrimitiveClip(scale)
            Dim drawingClip = clip
            If physicalClip.HasValue Then drawingClip = physicalClip.Value
            If wholeSource Then
                drawing = ordinary
            Else
                drawing = clipper.Clip_Drawing(ordinary, drawingClip, clip)
                'Vùng bê tông không in vẫn cần cho kiểm tra tầng DIM sau cắt và sau căn tên.
                'Dùng chính bộ cắt vùng tô; đầu ra trở lại trong suốt/không in, không thêm nét hoặc thay bounds hình thực.
                For Each region In ordinary.OfType(Of cSTR_DrawingPolygon)()
                    If Not region.is_NotForCAD OrElse region.indentify_data Is Nothing OrElse region.indentify_data.object_type <> ENUM_ElementType.Beam Then Continue For
                    Dim regionSource As New KCS_DrawingObjectData From {region}
                    Dim solid = DirectCast(clsRCB_DrawingXData.Copy_Drawing(regionSource)(0), cSTR_DrawingPolygon)
                    solid.is_NotForCAD = False
                    solid.opacity = 1D
                    solid.suppress_stroke = True
                    solid.fill_brush = ENUM_Color.byInput
                    solid.fill_brush_byInput = System.Windows.Media.Colors.Black
                    Dim solidSource As New KCS_DrawingObjectData From {solid}
                    For Each clipped In clipper.Clip_Drawing(solidSource, drawingClip).OfType(Of cSTR_DrawingPolygon)()
                        clipped.is_NotForCAD = True
                        clipped.is_ForSelectObject = False
                        clipped.opacity = 0D
                        clipped.fill_brush = ENUM_Color.None
                        clipped.stroke_color = ENUM_Color.None
                        drawing.Add(clipped)
                    Next
                Next
            End If
            Dim rows As New Dictionary(Of Double, KCS_DrawingObjectData)()
            Dim dimensionGroups As New Dictionary(Of cSTR_DrawingDIM, KCS_DrawingObjectData)()
            Dim risingReinforcementRow As New KCS_DrawingObjectData()
            Dim consumedNotes As New HashSet(Of String)(StringComparer.Ordinal)
            For Each dimension In dimensions
                Dim dimensionClip = clip
                If Get_Identity(dimension) = "RCB_DIM_SUPPORT" Then dimensionClip = drawingClip
                Dim originalLeft = Math.Min(dimension.x1, dimension.x2)
                Dim originalRight = Math.Max(dimension.x1, dimension.x2)
                Dim horizontal = Math.Abs(dimension.y2 - dimension.y1) < 0.001 AndAlso originalRight - originalLeft > 0.001
                If originalRight - originalLeft > 0.001 Then
                    If originalRight < dimensionClip.Left + 0.001 OrElse originalLeft > dimensionClip.Right - 0.001 Then Continue For
                Else
                    If originalLeft < dimensionClip.Left OrElse originalLeft > dimensionClip.Right Then Continue For
                End If
                If String.IsNullOrEmpty(dimension.text_string) Then
                    dimension.text_string = clsRCB_DimensionLayout.Create_Preview(dimension).OfType(Of cSTR_DrawingText)().Single().text_string
                End If
                Dim group As New KCS_DrawingObjectData()
                If horizontal Then
                    Dim left = Math.Max(originalLeft, drawingClip.Left)
                    Dim right = Math.Min(originalRight, drawingClip.Right)
                    If preserveLayout Then
                        If dimension.x1 <= dimension.x2 Then
                            Try_Create_Ex_Set_Clipped_Measurement(dimension, left, dimension.y1, right, dimension.y2)
                        Else
                            Try_Create_Ex_Set_Clipped_Measurement(dimension, right, dimension.y1, left, dimension.y2)
                        End If
                    Else
                        If dimension.x1 <= dimension.x2 Then
                            dimension.x1 = left
                            dimension.x2 = right
                        Else
                            dimension.x1 = right
                            dimension.x2 = left
                        End If
                    End If
                    group.Add(dimension)
                    If Get_Identity(dimension) = "RCB_DIM_STIRRUP" Then
                        For Each note In noteGroups
                            Dim noteBounds = Get_Bounds(note.Value)
                            Dim center = noteBounds.Left + noteBounds.Width / 2D
                            'Tìm vùng gốc bằng tâm ghi chú, không dùng tâm DIM đã cắt.
                            If center < originalLeft - 0.01 OrElse center > originalRight + 0.01 Then Continue For
                            If consumedNotes.Contains(note.Key) Then Continue For
                            Dim noteOffset As Decimal = 0D
                            Dim clippedDimension = left > originalLeft + 0.001D OrElse right < originalRight - 0.001D
                            If Not preserveLayout OrElse clippedDimension Then
                                Dim shiftX = (left + right) / 2D - center
                                'Khi phần DIM còn thấy ngắn, dịch tối thiểu để trọn vòng và chữ nằm trong đoạn.
                                If preserveLayout AndAlso noteBounds.Width <= drawingClip.Width Then
                                    Dim minShift = drawingClip.Left - noteBounds.Left
                                    Dim maxShift = drawingClip.Right - noteBounds.Right
                                    shiftX = Math.Max(minShift, Math.Min(shiftX, maxShift))
                                End If
                                noteOffset = CDec(shiftX)
                            End If
                            Dim notes = clsRCB_DrawingXData.Copy_Drawing(note.Value, New cSTR_Point(noteOffset, 0D))
                            group.AddRange(notes)
                            consumedNotes.Add(note.Key)
                        Next
                    End If
                Else
                    If originalRight - originalLeft > 0.001 Then
                        'Adapter chỉ cắt đường đo trình bày theo lát X; giữ góc và nhãn toàn phần đã chụp trước khi cắt.
                        Dim x1 = dimension.x1
                        Dim y1 = dimension.y1
                        Dim dx = dimension.x2 - x1
                        Dim dy = dimension.y2 - y1
                        Dim first = Math.Max(0D, Math.Min((drawingClip.Left - x1) / dx, (drawingClip.Right - x1) / dx))
                        Dim last = Math.Min(1D, Math.Max((drawingClip.Left - x1) / dx, (drawingClip.Right - x1) / dx))
                        If preserveLayout Then
                            Try_Create_Ex_Set_Clipped_Measurement(dimension, x1 + first * dx, y1 + first * dy, x1 + last * dx, y1 + last * dy)
                        Else
                            dimension.x1 = x1 + first * dx
                            dimension.y1 = y1 + first * dy
                            dimension.x2 = x1 + last * dx
                            dimension.y2 = y1 + last * dy
                        End If
                    End If
                    group.Add(dimension)
                End If
                Dim identity = Get_Identity(dimension)
                If horizontal AndAlso identity = Rising_Reinforcement_Row_Identity Then
                    risingReinforcementRow.AddRange(group)
                    dimensionGroups.Add(dimension, risingReinforcementRow)
                ElseIf Not Is_Bottom_Reinforcement_Dimension(dimension) Then
                    dimensionGroups.Add(dimension, group)
                End If
                Dim lowerChain = identity = "RCB_DIM_STIRRUP" OrElse identity = "RCB_DIM_SUPPORT" OrElse identity = "RCB_DIM_AXIS"
                If horizontal AndAlso lowerChain Then
                    Dim rowY = dimension.y1 + dimension.dim_foot * CInt(dimension.dim_side)
                    Dim key = Math.Round(rowY, 3)
                    If Not rows.ContainsKey(key) Then rows.Add(key, New KCS_DrawingObjectData())
                    rows(key).AddRange(group)
                Else
                    drawing.AddRange(group)
                End If
            Next
            'Ghi chú không có DIM sở hữu vẫn được giữ nguyên cụm nếu nằm trong đoạn.
            For Each note In noteGroups
                If consumedNotes.Contains(note.Key) Then Continue For
                Dim bounds = Get_Bounds(note.Value)
                Dim center = bounds.Left + bounds.Width / 2D
                If center > clip.Left AndAlso center < clip.Right Then drawing.AddRange(note.Value)
            Next
            Dim gap As Double = Math.Max(Get_TextHeight(scale), Get_DimSpace(scale))
            Dim lowerDimensions As New KCS_DrawingObjectData()
            For Each row In rows.OrderByDescending(Function(item) item.Key)
                lowerDimensions.AddRange(row.Value)
            Next
            If lowerDimensions.Count > 0 Then
                If Not preserveLayout Then
                    If Not preserveLowerOrigins Then Try_Create_Ex_Anchor_Lower_Dimensions(drawing, lowerDimensions)
                    Dim fixedBounds = Get_Bounds(drawing)
                    Dim bounds = clsRCB_DimensionLayout.Get_Row_Bounds(lowerDimensions)
                    If Not fixedBounds.IsEmpty Then
                        Dim offsetY = fixedBounds.Top - gap - bounds.Bottom
                        'Mặt đứng gốc đã bố trí đủ chân theo đáy chung; chỉ dời xuống khi cần thêm chỗ.
                        If preserveLowerOrigins Then offsetY = Math.Min(0D, offsetY)
                        clsRCB_DimensionLayout.Move_Rows(lowerDimensions, offsetY)
                    End If
                End If
                drawing.AddRange(lowerDimensions)
            End If
            If preserveLayout Then
                For Each group In axes.GroupBy(Function(item) Get_Identity(item))
                    Dim circle = group.OfType(Of cSTR_DrawingCircle)().OrderBy(Function(item) item.center_point.Y).FirstOrDefault()
                    If circle IsNot Nothing AndAlso circle.center_point.X >= CDec(clip.Left) AndAlso circle.center_point.X <= CDec(clip.Right) Then drawing.AddRange(group)
                Next
            Else
                Try_Create_Ex_Resolve_Profile_Steps(drawing, gap, layoutRenderer)
                Dim fallback = clsRCB_DrawingXData.Copy_Drawing(drawing)
                Try
                    Try_Create_Ex_Resolve_Dimensions(drawing, dimensionGroups, scale, gap, layoutRenderer)
                Catch ex As InvalidOperationException When ex.Data.Contains("CollisionBounds")
                    'Dùng bố cục đủ đối tượng trước khi dò tầng, rồi tiếp tục đặt trục theo chính bố cục đó.
                    drawing = fallback
                End Try
                If Not Try_Create_Ex_Place_Axes(axes, clip, drawing, scale, msg_error, wholeSource, layoutRenderer) Then Return False
            End If
            If Not preserveLayout Then
                Validate_Render_Layout(drawing, scale, layoutRenderer)
                Using clsRCB_DesignerPerformance.Measure_Step("Render.Layout.Notes")
                    clsRCB_SplitNotes.Validate_Notes(drawing, drawingClip, scale, layoutRenderer, allowPresentationOverlap:=True)
                End Using
            End If
            result = drawing
            Return True
        Catch ex As Exception
            msg_error.Add("Không bố trí được đoạn chia: " & ex.Message)
            If captureDiagnostic IsNot Nothing AndAlso drawing IsNot Nothing AndAlso drawing.Count > 0 Then
                captureDiagnostic(clsRCB_DrawingXData.Capture_Diagnostic_Drawing(drawing, ex, scale))
            End If
            Return False
        End Try
    End Function

    ''' <summary>Chụp chữ gốc bằng renderer trước khi kẹp hai đầu DIM của bản sao tới biên hình; giữ cả nhãn thay thế, hàng, phía đặt, style và tỷ lệ.</summary>
    Private Shared Sub Try_Create_Ex_Set_Clipped_Measurement(dimension As cSTR_DrawingDIM, x1 As Double, y1 As Double, x2 As Double, y2 As Double)
        If Math.Abs(dimension.x1 - x1) < 0.001D AndAlso Math.Abs(dimension.y1 - y1) < 0.001D AndAlso Math.Abs(dimension.x2 - x2) < 0.001D AndAlso Math.Abs(dimension.y2 - y2) < 0.001D Then Return
        Dim originalText = clsRCB_DimensionLayout.Create_Preview(dimension).OfType(Of cSTR_DrawingText)().Single().text_string
        dimension.x1 = x1
        dimension.y1 = y1
        dimension.x2 = x2
        dimension.y2 = y2
        dimension.text_string = originalText
    End Sub

    ''' <summary>Thử dời cột DIM bậc trên Type 3 theo hai hướng quanh vị trí ban đầu. Nếu không tìm được vị trí sạch, giữ nguyên DIM để tiếp tục dựng hình.</summary>
    Private Shared Sub Try_Create_Ex_Resolve_Profile_Steps(drawing As KCS_DrawingObjectData, gap As Double, renderer As clsRCB_PrimitiveClip)
        For Each dimension In drawing.OfType(Of cSTR_DrawingDIM)().Where(AddressOf Is_Profile_Step)
            If Try_Create_Ex_Resolve_Profile_Steps_Ex_Is_Clear(drawing, dimension, renderer) Then Continue For
            Dim originalFoot = dimension.dim_foot
            Dim originalSide = dimension.dim_side
            Dim originalOffset = originalFoot * CInt(originalSide)
            Dim clear As Boolean = False
            For attempt = 1 To 8
                For Each direction In New Integer() {CInt(originalSide), -CInt(originalSide)}
                    Dim offset = originalOffset + direction * attempt * gap / 2D
                    If Math.Abs(offset) < 0.001D Then Continue For
                    dimension.dim_foot = Math.Abs(offset)
                    dimension.dim_side = CType(Math.Sign(offset), ENUM_SideValue)
                    clear = Try_Create_Ex_Resolve_Profile_Steps_Ex_Is_Clear(drawing, dimension, renderer)
                    If clear Then Exit For
                Next
                If clear Then Exit For
            Next
            If Not clear Then
                dimension.dim_foot = originalFoot
                dimension.dim_side = originalSide
            End If
        Next
    End Sub

    ''' <summary>Kiểm tra chữ, đường DIM và dấu đầu ở vị trí thử bằng chính bộ kiểm tra footprint của bản vẽ.</summary>
    Private Shared Function Try_Create_Ex_Resolve_Profile_Steps_Ex_Is_Clear(drawing As KCS_DrawingObjectData, dimension As cSTR_DrawingDIM, renderer As clsRCB_PrimitiveClip) As Boolean
        Try
            Validate_Layout_Ex_With_Renderer(drawing, renderer, requireClearProfileSteps:=True, profileStepToCheck:=dimension)
            Return True
        Catch ex As InvalidOperationException When ex.Data.Contains("CollisionBounds")
            Return False
        End Try
    End Function

    ''' <summary>Tách tầng theo cụm va chạm, giữ mốc X, chữ và tỷ lệ. Hàng gia cường Type3 như D2 dịch cả gióng để giữ chiều dài chân. Mỗi trạng thái mới vẫn được kiểm tra bằng renderer chung.</summary>
    Private Shared Sub Try_Create_Ex_Resolve_Dimensions(drawing As KCS_DrawingObjectData, groups As Dictionary(Of cSTR_DrawingDIM, KCS_DrawingObjectData), scale As Integer, gap As Double, renderer As clsRCB_PrimitiveClip)
        Try_Create_Ex_Resolve_Bottom_Rows(drawing, scale, renderer)
        Dim lastCollision As InvalidOperationException = Nothing
        Dim validationFailures As New Dictionary(Of String, InvalidOperationException)(StringComparer.Ordinal)
        Dim visitedLayouts As New HashSet(Of String)(StringComparer.Ordinal)
        Dim rowBounds As New Dictionary(Of String, Rect)(StringComparer.Ordinal)
        Dim movableItems As New HashSet(Of cSTR_DrawingObject)(groups.Values.SelectMany(Function(group) group))
        Dim movableDrawing As New KCS_DrawingObjectData()
        movableDrawing.AddRange(drawing.Where(Function(item) movableItems.Contains(item)))
        Dim preferredAbove As New Dictionary(Of cSTR_DrawingDIM, Boolean)()
        For Each dimension In groups.Keys
            Dim above As Boolean = dimension.dim_side = ENUM_SideValue.TopLeft
            preferredAbove.Add(dimension, above)
        Next
        For attempt = 0 To Math.Max(16, groups.Count * 2)
            'Nội dung cố định, thứ tự và membership không đổi trong hàm này; chỉ Move_Rows được sửa các cụm trong movableDrawing.
            Dim validationKey = Newtonsoft.Json.JsonConvert.SerializeObject(movableDrawing)
            Dim sideKey = String.Concat(groups.Keys.Select(Function(dimension) If(preferredAbove(dimension), "1", "0")))
            If Not visitedLayouts.Add(validationKey & "|" & sideKey) Then Throw lastCollision
            Try
                Dim previousFailure As InvalidOperationException = Nothing
                If validationFailures.TryGetValue(validationKey, previousFailure) Then
                    Using clsRCB_DesignerPerformance.Measure_Step("Cache.LayoutFailureHit")
                        Throw previousFailure
                    End Using
                End If
                Validate_Layout_Ex_With_Renderer(drawing, renderer)
                Return
            Catch ex As InvalidOperationException When ex.Data.Contains("CollisionBounds")
                If Not validationFailures.ContainsKey(validationKey) Then validationFailures.Add(validationKey, ex)
                lastCollision = ex
                If ex.Data.Contains("SectionLabelIndex") Then
                    If Try_Create_Ex_Layout_Section_Labels(drawing, scale) Then
                        'Nhãn thuộc phần cố định của bộ giải; phải bỏ lỗi cũ khi cụm chữ/vạch vừa dịch.
                        validationFailures.Clear()
                        visitedLayouts.Clear()
                        Continue For
                    End If
                End If
                If Not ex.Data.Contains("DimensionIndex") Then Throw
                Dim dimensionIndex = CInt(ex.Data("DimensionIndex"))
                If dimensionIndex < 0 OrElse dimensionIndex >= drawing.Count Then Throw
                Dim dimension = TryCast(drawing(dimensionIndex), cSTR_DrawingDIM)
                If dimension Is Nothing OrElse Not groups.ContainsKey(dimension) Then Throw
                If Math.Abs(dimension.y2 - dimension.y1) > 0.001 Then Throw
                Dim group = groups(dimension)
                Dim occupied As Rect
                If ex.Data.Contains("ObstacleBounds") Then
                    occupied = DirectCast(ex.Data("ObstacleBounds"), Rect)
                Else
                    Dim remaining As New KCS_DrawingObjectData()
                    remaining.AddRange(drawing.Where(Function(item) Not group.Contains(item)))
                    occupied = Get_Bounds(remaining)
                End If
                If Is_Rising_Reinforcement_Dimension(dimension) Then
                    Dim rowPreview = clsRCB_DrawingXData.Create_Preview_Drawing(group)
                    Dim fullRowBounds = clsRCB_DetachedBars.Get_Render_Bounds(rowPreview, renderer)
                    Dim rise As Double = occupied.Bottom + gap - fullRowBounds.Top
                    For Each member In group.OfType(Of cSTR_DrawingDIM)()
                        member.y1 += rise
                        member.y2 += rise
                    Next
                    Continue For
                End If
                Dim bounds = Try_Create_Ex_Get_Row_Bounds(group, rowBounds)
                Dim offsetY As Double
                Dim above As Boolean = preferredAbove(dimension)
                If ex.Data.Contains("WitnessBlocked") Then
                    'Kéo dài chân cùng phía vẫn xuyên chữ cố định; phải thử phía ngược với hàng thực tế.
                    above = clsRCB_DimensionLayout.Get_Line_Y(dimension) < dimension.y1
                    preferredAbove(dimension) = above
                End If
                If above Then
                    'Giữ hàng đúng phía đã chọn kể cả khi đối tượng gây va chạm nằm phía bên kia gốc đo.
                    offsetY = Math.Max(occupied.Bottom + gap, dimension.y1 + gap) - bounds.Top
                Else
                    offsetY = Math.Min(occupied.Top - gap, dimension.y1 - gap) - bounds.Bottom
                End If
                clsRCB_DimensionLayout.Move_Rows(group, offsetY)
            End Try
        Next
        Throw lastCollision
    End Sub

    ''' <summary>Chỉ thử tách tầng DIM đáy khi tập cố định thực sự va chạm; giữ DIM 500, điểm đo, chữ và style. Mọi ứng viên phải nằm trong bê tông và qua cùng validator/cache; lỗi không nhận bố cục một phần.</summary>
    Private Shared Sub Try_Create_Ex_Resolve_Bottom_Rows(drawing As KCS_DrawingObjectData, scale As Integer, renderer As clsRCB_PrimitiveClip)
        Dim fixedDrawing As New KCS_DrawingObjectData()
        For Each item In drawing
            Dim dimension = TryCast(item, cSTR_DrawingDIM)
            If dimension IsNot Nothing AndAlso Not Is_Bottom_Reinforcement_Dimension(dimension) Then Continue For
            Dim identity = Get_Identity(item)
            If clsRCB_AxisLayout.Is_Axis_Object(item) OrElse identity.StartsWith("RCB_SECTION_LABEL_", StringComparison.Ordinal) Then Continue For
            fixedDrawing.Add(item)
        Next
        If Not fixedDrawing.OfType(Of cSTR_DrawingDIM)().Any() Then Return
        Dim chains = fixedDrawing.OfType(Of cSTR_DrawingDIM)().GroupBy(Function(item) Get_Identity(item)).ToList()
        For Each chain In chains
            Dim localDrawing As New KCS_DrawingObjectData()
            localDrawing.AddRange(fixedDrawing.Where(Function(item) Not TypeOf item Is cSTR_DrawingDIM))
            localDrawing.AddRange(chain)
            Dim visited As New HashSet(Of String)(StringComparer.Ordinal)
            Dim attempts As Integer = 0
            Dim failure As InvalidOperationException = Nothing
            If Not Try_Create_Ex_Resolve_Bottom_Rows_Ex_Search(localDrawing, scale, renderer, visited, attempts, failure) Then Throw failure
        Next
        Validate_Layout_Ex_With_Renderer(fixedDrawing, renderer)
    End Sub

    ''' <summary>Thử các tầng theo chiều cao glyph thật quanh hàng ban đầu, ưu tiên DIM ngắn và độ dịch nhỏ; giới hạn số trạng thái, phục hồi từng nhánh lỗi và kiểm tra đủ cặp bằng validator chung.</summary>
    Private Shared Function Try_Create_Ex_Resolve_Bottom_Rows_Ex_Search(drawing As KCS_DrawingObjectData, scale As Integer, renderer As clsRCB_PrimitiveClip, visited As HashSet(Of String), ByRef attempts As Integer, ByRef failure As InvalidOperationException, Optional depth As Integer = 0, Optional moved As HashSet(Of cSTR_DrawingDIM) = Nothing) As Boolean
        Dim dimensions = drawing.OfType(Of cSTR_DrawingDIM)().ToList()
        If depth > Math.Min(8, dimensions.Count * 2) Then Return False
        If moved Is Nothing Then moved = New HashSet(Of cSTR_DrawingDIM)()
        Dim key = String.Join(";", dimensions.Select(Function(item) clsRCB_DimensionLayout.Get_Line_Y(item).ToString("R", CultureInfo.InvariantCulture)))
        key &= "|" & String.Join(",", dimensions.Select(Function(item) moved.Contains(item).ToString()))
        If Not visited.Add(key) Then Return False
        attempts += 1
        If attempts > 512 Then Return False
        Try
            Validate_Layout_Ex_With_Renderer(drawing, renderer)
            Return True
        Catch ex As InvalidOperationException
            failure = ex
            If Not ex.Data.Contains("DimensionIndex") Then Return False
            Dim index = CInt(ex.Data("DimensionIndex"))
            If index < 0 OrElse index >= drawing.Count Then Return False
            Dim dimension = TryCast(drawing(index), cSTR_DrawingDIM)
            If Not Is_Bottom_Reinforcement_Dimension(dimension) OrElse dimension.text_string = "500" Then Return False
            If moved.Contains(dimension) Then Return False
            Dim originalY = clsRCB_DimensionLayout.Get_Line_Y(dimension)
            Dim baseY = dimension.y1 + 1.2D * Math.Max(1, dimension.dim_scale)
            Dim row = New KCS_DrawingObjectData From {dimension}
            Dim bounds = clsRCB_DimensionLayout.Get_Row_Bounds_Ex_With_Renderer(row, renderer)
            Dim stepY = bounds.Height + Math.Max(Get_TextSpace(scale), Get_DimSpace(scale))
            Dim witnessExtent As Double = Get_DimExt(scale)
            For Each line In clsRCB_DimensionLayout.Create_Preview(dimension).OfType(Of cSTR_DrawingLine)()
                If line.layer <> ENUM_DrawingObjectLayer.DIM OrElse Math.Abs(line.start_point.X - line.end_point.X) > 0.001D Then Continue For
                Dim witnessBounds = renderer.Capture_Layout_Footprint(line).Bounds
                witnessExtent = Math.Max(witnessExtent, witnessBounds.Height - Math.Abs(originalY - dimension.y1))
            Next
            Dim candidateRows As New SortedSet(Of Double)()
            For Each other In dimensions
                If other IsNot dimension Then candidateRows.Add(clsRCB_DimensionLayout.Get_Line_Y(other))
            Next
            For Each region In drawing.OfType(Of cSTR_DrawingPolygon)()
                If region.indentify_data Is Nothing OrElse region.indentify_data.object_type <> ENUM_ElementType.Beam Then Continue For
                If region.points Is Nothing OrElse region.points.Count < 4 Then Continue For
                If region.points.Max(Function(point) point.X) < bounds.Left OrElse region.points.Min(Function(point) point.X) > bounds.Right Then Continue For
                candidateRows.Add(CDbl(region.points.Min(Function(point) point.Y)) - (bounds.Top - originalY) + 0.01D)
                candidateRows.Add(CDbl(region.points.Max(Function(point) point.Y)) - (bounds.Bottom - originalY) - 0.01D)
                candidateRows.Add(CDbl(region.points.Min(Function(point) point.Y)) + witnessExtent + 0.01D)
                candidateRows.Add(CDbl(region.points.Max(Function(point) point.Y)) - witnessExtent - 0.01D)
            Next
            For band As Integer = 1 To 5
                For Each direction As Double In New Double() {1D, -1D}
                    candidateRows.Add(baseY + direction * band * stepY)
                Next
            Next
            For Each obstacle In drawing
                If obstacle Is dimension Then Continue For
                Dim obstacleBounds = renderer.Capture_Layout_Footprint(obstacle).Bounds
                If obstacleBounds.IsEmpty OrElse obstacleBounds.Right < bounds.Left OrElse obstacleBounds.Left > bounds.Right Then Continue For
                Dim clearance = Math.Max(Get_TextSpace(scale), Get_DimSpace(scale))
                candidateRows.Add(obstacleBounds.Top - (bounds.Bottom - originalY) - clearance)
                candidateRows.Add(obstacleBounds.Bottom - (bounds.Top - originalY) + clearance)
            Next
            moved.Add(dimension)
            For Each rowY In candidateRows.OrderBy(Function(value) Math.Abs(value - baseY)).ThenBy(Function(value) value)
                If Math.Abs(rowY - originalY) < 0.001D Then Continue For
                clsRCB_DimensionLayout.Set_Line_Y(dimension, rowY)
                If Try_Create_Ex_Bottom_Row_Inside(drawing, dimension, renderer) Then
                    If Try_Create_Ex_Resolve_Bottom_Rows_Ex_Search(drawing, scale, renderer, visited, attempts, failure, depth + 1, moved) Then Return True
                End If
                clsRCB_DimensionLayout.Set_Line_Y(dimension, originalY)
            Next
            moved.Remove(dimension)
            Return False
        End Try
    End Function

    ''' <summary>Đo glyph/hàng DIM thật và kiểm tra hành lang trong polygon bê tông bằng lõi hiện có; dấu gạch ở đầu đo được vươn qua đúng mép như DIM gốc, chữ phải nằm trong thân. Không dùng hộp gối hoặc vùng trống làm giới hạn.</summary>
    Private Shared Function Try_Create_Ex_Bottom_Row_Inside(drawing As KCS_DrawingObjectData, dimension As cSTR_DrawingDIM, renderer As clsRCB_PrimitiveClip) As Boolean
        Dim row As New KCS_DrawingObjectData From {dimension}
        Dim bounds = clsRCB_DetachedBars.Get_Render_Bounds(row, renderer)
        If bounds.IsEmpty Then Return False
        Dim glyphs As New KCS_DrawingObjectData()
        glyphs.AddRange(clsRCB_DimensionLayout.Create_Preview(dimension).OfType(Of cSTR_DrawingText)())
        Dim glyphBounds = clsRCB_DetachedBars.Get_Render_Bounds(glyphs, renderer)
        If glyphBounds.IsEmpty Then Return False
        Dim left = Math.Min(Math.Min(dimension.x1, dimension.x2), glyphBounds.Left)
        Dim right = Math.Max(Math.Max(dimension.x1, dimension.x2), glyphBounds.Right)
        For Each polygon In drawing.OfType(Of cSTR_DrawingPolygon)()
            If polygon.indentify_data Is Nothing OrElse polygon.indentify_data.object_type <> ENUM_ElementType.Beam Then Continue For
            If molRender_Support.RCB_Render_Ex_Anchor_Cut_Region_Contains_Rectangle(polygon.points, CDec(left), CDec(right), CDec(bounds.Top), CDec(bounds.Bottom)) Then Return True
        Next
        Return False
    End Function

    ''' <summary>Cho lõi ghi chú đặt lại chữ/vạch mặt cắt khi DIM mới dịch gây va chạm; trả True khi có dịch để caller kiểm tra lại toàn bộ và bỏ cache lỗi phụ thuộc phần cố định.</summary>
    Private Shared Function Try_Create_Ex_Layout_Section_Labels(drawing As KCS_DrawingObjectData, scale As Integer) As Boolean
        Dim labels As New KCS_DrawingObjectData()
        labels.AddRange(drawing.Where(Function(item) Get_Identity(item).StartsWith("RCB_SECTION_LABEL_", StringComparison.Ordinal)))
        Dim before = Newtonsoft.Json.JsonConvert.SerializeObject(labels)
        Dim msg_error As New List(Of String)()
        If Not clsRCB_RebarNotes.Layout_Section_Labels_Ex_With_Scale(drawing, scale, msg_error) Then
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        Return before <> Newtonsoft.Json.JsonConvert.SerializeObject(labels)
    End Function

    ''' <summary>Dùng lại bounds hàng DIM/ghi chú đã đo bằng renderer khi toàn bộ dữ liệu cụm giữ nguyên; cache chỉ sống trong một lần giải bố cục, tự miss khi dịch hoặc sửa DIM.</summary>
    Private Shared Function Try_Create_Ex_Get_Row_Bounds(drawing As KCS_DrawingObjectData, cache As Dictionary(Of String, Rect)) As Rect
        Dim key = Newtonsoft.Json.JsonConvert.SerializeObject(drawing)
        Dim bounds As Rect
        If Not cache.TryGetValue(key, bounds) Then
            bounds = clsRCB_DimensionLayout.Get_Row_Bounds(drawing)
            cache.Add(key, bounds)
        End If
        Return bounds
    End Function

    ''' <summary>Giữ chân DIM gối đã chừa khe 4 lần tỷ lệ; chuỗi vùng đai/trục dùng cùng mốc đó hoặc chừa khe từ đáy gối/dầm thực khi không có DIM gối trong đoạn.</summary>
    Private Shared Sub Try_Create_Ex_Anchor_Lower_Dimensions(drawing As KCS_DrawingObjectData, lower As KCS_DrawingObjectData)
        Dim supportDimensions = lower.OfType(Of cSTR_DrawingDIM)().Where(Function(item) Get_Identity(item) = "RCB_DIM_SUPPORT").ToList()
        Dim originY As Double
        If supportDimensions.Count > 0 Then
            originY = supportDimensions.Min(Function(item) Math.Min(item.y1, item.y2))
        Else
            Dim columns = drawing.Where(Function(item) item.indentify_data IsNot Nothing AndAlso item.indentify_data.object_type = ENUM_ElementType.Column).ToList()
            Dim physical As New KCS_DrawingObjectData()
            If columns.Count > 0 Then
                physical.AddRange(columns)
            Else
                physical.AddRange(drawing.Where(Function(item) item.layer = ENUM_DrawingObjectLayer.BEAM OrElse item.layer = ENUM_DrawingObjectLayer.BORDER OrElse item.layer = ENUM_DrawingObjectLayer.COLUMN))
            End If
            Dim bounds = Get_Bounds(physical)
            If bounds.IsEmpty Then Return
            originY = bounds.Top
        End If
        For Each dimension In lower.OfType(Of cSTR_DrawingDIM)()
            If Get_Identity(dimension) = "RCB_DIM_SUPPORT" Then Continue For
            If supportDimensions.Count > 0 Then
                clsRCB_DimensionLayout.Set_Origin_Y(dimension, originY)
            Else
                clsRCB_DimensionLayout.Set_Lower_Origin(dimension, originY)
            End If
        Next
    End Sub

    ''' <summary>Lấy định danh nghiệp vụ trước phần sở hữu dầm; không thay XData nguồn.</summary>
    Private Shared Function Get_Identity(item As cSTR_DrawingObject) As String
        Dim owner As clsSYS_VAR.cSTR_RCB_DrawingBeamOwner = Nothing
        Dim detail As String = Nothing
        clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail)
        Return If(detail, String.Empty)
    End Function

    ''' <summary>Nhận riêng DIM đứng đo bậc trên Type 3, kể cả khi XData đã ghép định danh sở hữu dầm.</summary>
    Private Shared Function Is_Profile_Step(dimension As cSTR_DrawingDIM) As Boolean
        Return Is_Type3_Profile_Dimension(dimension, topStepOnly:=True)
    End Function


    ''' <summary>Nhận nhóm DIM đứng riêng của Type 3 để giữ bản vẽ khi còn va chạm trình bày.</summary>
    Private Shared Function Is_Type3_Profile_Dimension(dimension As cSTR_DrawingDIM, Optional topStepOnly As Boolean = False) As Boolean
        If dimension Is Nothing OrElse dimension.type <> ENUM_DrawingObjectType.Dimension_Y Then Return False
        Dim identity = Get_Identity(dimension)
        If Not identity.StartsWith("RCB_DIM_PROFILE_", StringComparison.Ordinal) Then Return False
        If identity.EndsWith("_TOP_STEP", StringComparison.Ordinal) Then Return True
        If topStepOnly Then Return False
        Return identity.EndsWith("_START_HEIGHT", StringComparison.Ordinal) OrElse identity.EndsWith("_BOTTOM_RISE", StringComparison.Ordinal)
    End Function

    ''' <summary>Cho phép DIM đứng đo độ nhấn Type 1 hoặc bậc Type 2 chạm biên bê tông của thân dầm. Chữ và nét ghi chú không thuộc ngoại lệ này.</summary>
    Private Shared Function Validate_Layout_Ex_Is_Profile_Beam_Contact(dimension As cSTR_DrawingDIM, obstacle As cSTR_DrawingObject) As Boolean
        If dimension Is Nothing OrElse dimension.type <> ENUM_DrawingObjectType.Dimension_Y Then Return False
        If obstacle.indentify_data Is Nothing OrElse obstacle.indentify_data.object_type <> ENUM_ElementType.Beam Then Return False
        Dim isBeamBorder = TypeOf obstacle Is cSTR_DrawingPolyline AndAlso obstacle.layer = ENUM_DrawingObjectLayer.BORDER
        If Not TypeOf obstacle Is cSTR_DrawingPolygon AndAlso Not isBeamBorder Then Return False
        Dim identity = Get_Identity(dimension)
        Return identity.StartsWith("RCB_DIM_TYPE1_DROP_", StringComparison.Ordinal) OrElse identity.StartsWith("RCB_DIM_TYPE2_DROP_", StringComparison.Ordinal)
    End Function

    ''' <summary>Nhận phần cột DIM bậc có thể dời khỏi thép. Chân gióng ngang vẫn nối với hai điểm đo cố định.</summary>
    Private Shared Function Validate_Layout_Ex_Is_Profile_Step_Body(item As cSTR_DrawingObject, dimension As cSTR_DrawingDIM, obstacle As cSTR_DrawingObject) As Boolean
        If obstacle.layer <> ENUM_DrawingObjectLayer.STEEL OrElse Not Is_Profile_Step(dimension) Then Return False
        Dim line = TryCast(item, cSTR_DrawingLine)
        Return line Is Nothing OrElse line.layer <> ENUM_DrawingObjectLayer.DIM OrElse Math.Abs(line.start_point.Y - line.end_point.Y) > 0.001D
    End Function

    ''' <summary>Nhận DIM ngang của chuỗi gia cường dưới đặt trong thân dầm, cả trước và sau khi ghép metadata tầng; không nhận DIM bê tông, thép trên hoặc thép tách rời.</summary>
    Friend Shared Function Is_Bottom_Reinforcement_Dimension(dimension As cSTR_DrawingDIM) As Boolean
        If dimension Is Nothing OrElse Math.Abs(dimension.y1 - dimension.y2) > 0.001D Then Return False
        If dimension.type <> ENUM_DrawingObjectType.Dimension_X AndAlso dimension.type <> ENUM_DrawingObjectType.Dimension Then Return False
        Dim identity = Get_Identity(dimension)
        Return identity.StartsWith("RCB_DIM_BOTTOM_REINFORCEMENT_", StringComparison.Ordinal) AndAlso
            Not identity.EndsWith("_TYPE4_EXTERIOR", StringComparison.Ordinal)
    End Function

    ''' <summary>Định danh chung của hai đoạn DIM K/K3 đặt trên thép dưới của nhịp đầu Type3 như D2.</summary>
    Friend Const Rising_Reinforcement_Row_Identity As String = "RCB_DIM_RISING_REINFORCEMENT_0"

    ''' <summary>Nhận DIM ngang thuộc hàng K/K3 dưới Type3 để giữ hai đoạn cùng cao độ khi dời.</summary>
    Friend Shared Function Is_Rising_Reinforcement_Dimension(dimension As cSTR_DrawingDIM) As Boolean
        Return dimension IsNot Nothing AndAlso dimension.type = ENUM_DrawingObjectType.Dimension_X AndAlso
            Math.Abs(dimension.y2 - dimension.y1) <= 0.001D AndAlso
            Get_Identity(dimension) = Rising_Reinforcement_Row_Identity
    End Function

    ''' <summary>Giữ tiếp xúc được duyệt giữa chữ DIM đáy và đai đứng; tầng mới chỉ được nhận khi nằm trong bê tông thật.</summary>
    Private Shared Function Validate_Layout_Ex_Is_Approved_Bottom_Contact(first As cSTR_DrawingObject, firstDimension As cSTR_DrawingDIM, other As cSTR_DrawingObject, otherDimension As cSTR_DrawingDIM, interiorRows As HashSet(Of cSTR_DrawingDIM)) As Boolean
        If Is_Bottom_Reinforcement_Dimension(firstDimension) AndAlso otherDimension Is Nothing Then
            Return Validate_Layout_Ex_Is_Approved_Stirrup_Contact(first, firstDimension, other, interiorRows.Contains(firstDimension))
        End If
        If Is_Bottom_Reinforcement_Dimension(otherDimension) AndAlso firstDimension Is Nothing Then
            Return Validate_Layout_Ex_Is_Approved_Stirrup_Contact(other, otherDimension, first, interiorRows.Contains(otherDimension))
        End If
        Return False
    End Function

    ''' <summary>Chỉ nhận chữ DIM đáy với đai đứng tại hàng cũ hoặc tầng mới đã kiểm tra nằm trong bê tông; các thanh dọc, chữ và đường dẫn khác vẫn phải kiểm tra.</summary>
    Private Shared Function Validate_Layout_Ex_Is_Approved_Stirrup_Contact(primitive As cSTR_DrawingObject, dimension As cSTR_DrawingDIM, obstacle As cSTR_DrawingObject, interiorRow As Boolean) As Boolean
        If Not TypeOf primitive Is cSTR_DrawingText Then Return False
        If obstacle.layer <> ENUM_DrawingObjectLayer.STIRRUP Then Return False
        Dim line = TryCast(obstacle, cSTR_DrawingLine)
        If line IsNot Nothing Then
            If Math.Abs(line.start_point.X - line.end_point.X) > 0.001D Then Return False
        Else
            Dim polyline = TryCast(obstacle, cSTR_DrawingPolyline)
            If polyline Is Nothing OrElse polyline.points.Count < 2 Then Return False
            If polyline.bulges IsNot Nothing AndAlso polyline.bulges.Any(Function(value) Math.Abs(value) > 0.000001D) Then Return False
            Dim stationX = polyline.points(0).X
            If polyline.points.Any(Function(point) Math.Abs(point.X - stationX) > 0.001D) Then Return False
        End If
        Dim expectedY = dimension.y1 + 1.2D * Math.Max(1, dimension.dim_scale)
        Return interiorRow OrElse Math.Abs(clsRCB_DimensionLayout.Get_Line_Y(dimension) - expectedY) <= 0.001D
    End Function

    ''' <summary>Adapter tách chuỗi tọa độ DIM liên tục thành DIM đơn theo cùng contract; giữ giá trị thay thế, tỷ lệ, style và metadata.</summary>
    Friend Shared Function Create_Single_Dimensions(source As cSTR_DrawingDIM) As List(Of cSTR_DrawingDIM)
        If Not source.is_dimContinuous Then Return New List(Of cSTR_DrawingDIM) From {source}
        Dim result As New List(Of cSTR_DrawingDIM)()
        For index = 1 To source.value_list.Count - 1
            If Math.Abs(source.value_list(index) - source.value_list(index - 1)) < 0.001D Then Continue For
            Dim dimension = JSON_Make_Copy(source)
            dimension.is_dimContinuous = False
            dimension.value_list.Clear()
            If source.dim_direction = ENUM_Direction.X Then
                dimension.type = ENUM_DrawingObjectType.Dimension_X
                dimension.x1 = CDbl(source.value_list(index - 1))
                dimension.x2 = CDbl(source.value_list(index))
            Else
                dimension.type = ENUM_DrawingObjectType.Dimension_Y
                dimension.y1 = CDbl(source.value_list(index - 1))
                dimension.y2 = CDbl(source.value_list(index))
            End If
            result.Add(dimension)
        Next
        Return result
    End Function

    ''' <summary>Đo đầy đủ chữ, chân, dấu đầu và đường DIM bằng renderer chung trong tọa độ mô hình.</summary>
    Friend Shared Function Get_Bounds(drawing As KCS_DrawingObjectData) As Rect
        Return clsRCB_FloorRenderer.RCB_Render_Ex_Get_Drawing_Bounds(clsRCB_DrawingXData.Create_Preview_Drawing(drawing))
    End Function

    ''' <summary>Kiểm tra chữ/nét thật sau bố trí, nhận các va chạm trình bày được phép của thép tách rời và nhóm DIM đứng Type 3.</summary>
    Friend Shared Sub Validate_Layout(drawing As KCS_DrawingObjectData, scale As Integer)
        Validate_Layout_Ex_With_Renderer(drawing, New clsRCB_PrimitiveClip(scale))
    End Sub

    ''' <summary>Kiểm tra đầu ra dựng hình; phần trình bày còn giao nét được giữ, lỗi dựng primitive vẫn được trả về caller.</summary>
    Friend Shared Sub Validate_Render_Layout(drawing As KCS_DrawingObjectData, scale As Integer, Optional renderer As clsRCB_PrimitiveClip = Nothing)
        If renderer Is Nothing Then renderer = New clsRCB_PrimitiveClip(scale)
        Try
            Validate_Layout_Ex_With_Renderer(drawing, renderer)
        Catch ex As InvalidOperationException When ex.Data.Contains("CollisionBounds")
            'Giữ đủ nét, chữ và điểm đo sau khi đã thử bố trí.
        End Try
    End Sub

    ''' <summary>Kiểm tra va chạm bằng footprint thật, bỏ qua cặp thuộc hai DIM. Khi bố trí, có thể yêu cầu DIM bậc hết va chạm và chỉ xét riêng DIM đang thử.</summary>
    Private Shared Sub Validate_Layout_Ex_With_Renderer(drawing As KCS_DrawingObjectData, renderer As clsRCB_PrimitiveClip, Optional requireClearProfileSteps As Boolean = False, Optional profileStepToCheck As cSTR_DrawingDIM = Nothing)
        Dim interiorRows As New HashSet(Of cSTR_DrawingDIM)()
        For Each dimension In drawing.OfType(Of cSTR_DrawingDIM)()
            If Not Is_Bottom_Reinforcement_Dimension(dimension) Then Continue For
            Dim baseY = dimension.y1 + 1.2D * Math.Max(1, dimension.dim_scale)
            If Math.Abs(clsRCB_DimensionLayout.Get_Line_Y(dimension) - baseY) < 0.001D Then Continue For
            If Try_Create_Ex_Bottom_Row_Inside(drawing, dimension, renderer) Then interiorRows.Add(dimension)
        Next
        Dim primitives As New List(Of cSTR_DrawingObject)()
        Dim parents As New List(Of String)()
        Dim isDimension As New List(Of Boolean)()
        Dim dimensionOwners As New List(Of cSTR_DrawingDIM)()
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Layout.Expand")
            For index = 0 To drawing.Count - 1
                Dim item = drawing(index)
                Dim dimension = TryCast(item, cSTR_DrawingDIM)
                If profileStepToCheck IsNot Nothing AndAlso dimension IsNot Nothing AndAlso dimension IsNot profileStepToCheck Then Continue For
                If dimension IsNot Nothing Then
                    For Each child In clsRCB_DimensionLayout.Create_Preview(dimension)
                        primitives.Add(child)
                        parents.Add("DIM:" & index.ToString(CultureInfo.InvariantCulture) & ":" & Get_Identity(item) & ":" & dimension.text_string)
                        isDimension.Add(True)
                        dimensionOwners.Add(dimension)
                    Next
                Else
                    Dim identity = Get_Identity(item)
                    If String.IsNullOrEmpty(identity) Then identity = "OBJECT:" & index.ToString(CultureInfo.InvariantCulture) & ":" & item.type.ToString() & ":" & item.layer.ToString()
                    primitives.Add(item)
                    parents.Add(identity)
                    isDimension.Add(False)
                    dimensionOwners.Add(Nothing)
                End If
            Next
        End Using
        Dim footprints As New Dictionary(Of Integer, System.Windows.Media.Geometry)()
        Dim measuredBounds As New List(Of Rect)()
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Layout.Footprints")
            For index = 0 To primitives.Count - 1
                Dim item = primitives(index)
                Dim footprint = renderer.Capture_Layout_Footprint(item)
                footprints.Add(index, footprint)
                Dim bounds = renderer.Capture_Layout_Bounds(footprint)
                If Not bounds.IsEmpty Then bounds.Inflate(0.01, 0.01)
                measuredBounds.Add(bounds)
            Next
        End Using
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Layout.Pairs")
            Dim ordered = Enumerable.Range(0, primitives.Count).OrderBy(Function(index) measuredBounds(index).Left).ToList()
            For position As Integer = 0 To ordered.Count - 1
                Dim first = ordered(position)
                For nextPosition As Integer = position + 1 To ordered.Count - 1
                    Dim otherIndex = ordered(nextPosition)
                    If measuredBounds(otherIndex).Left > measuredBounds(first).Right Then Exit For
                    If Not measuredBounds(first).IntersectsWith(measuredBounds(otherIndex)) Then Continue For
                    If parents(first) = parents(otherIndex) Then Continue For
                    If isDimension(first) AndAlso isDimension(otherIndex) Then Continue For
                    If profileStepToCheck IsNot Nothing AndAlso dimensionOwners(first) IsNot profileStepToCheck AndAlso dimensionOwners(otherIndex) IsNot profileStepToCheck Then Continue For
                    Dim firstText = TypeOf primitives(first) Is cSTR_DrawingText
                    Dim secondText = TypeOf primitives(otherIndex) Is cSTR_DrawingText
                    Dim firstAnnotation = parents(first).StartsWith("RCB_STIRRUP_NOTE_", StringComparison.Ordinal) OrElse parents(first).StartsWith("RCB_AXIS_", StringComparison.Ordinal) OrElse parents(first) = "RCB_SPLIT_TITLE" OrElse parents(first) = "RCB_BEAM_TITLE"
                    Dim otherAnnotation = parents(otherIndex).StartsWith("RCB_STIRRUP_NOTE_", StringComparison.Ordinal) OrElse parents(otherIndex).StartsWith("RCB_AXIS_", StringComparison.Ordinal) OrElse parents(otherIndex) = "RCB_SPLIT_TITLE" OrElse parents(otherIndex) = "RCB_BEAM_TITLE"
                    Dim protectedText = (firstText OrElse secondText) AndAlso (isDimension(first) OrElse isDimension(otherIndex) OrElse firstAnnotation OrElse otherAnnotation)
                    Dim noteDimension = (isDimension(first) AndAlso clsRCB_SplitNotes.Is_Longitudinal_Note(primitives(otherIndex))) OrElse (isDimension(otherIndex) AndAlso clsRCB_SplitNotes.Is_Longitudinal_Note(primitives(first)))
                    Dim profileStepSteel = Validate_Layout_Ex_Is_Profile_Step_Body(primitives(first), dimensionOwners(first), primitives(otherIndex)) OrElse
                                           Validate_Layout_Ex_Is_Profile_Step_Body(primitives(otherIndex), dimensionOwners(otherIndex), primitives(first))
                    If Not protectedText AndAlso Not noteDimension AndAlso Not profileStepSteel Then Continue For
                    If renderer.Check_Layout_Intersection(footprints(first), footprints(otherIndex)) Then
                        If parents(first).IndexOf("RCB_DETACHED_", StringComparison.Ordinal) >= 0 OrElse parents(otherIndex).IndexOf("RCB_DETACHED_", StringComparison.Ordinal) >= 0 Then
                            'Người dùng cho phép giữ va chạm khi tách thép; không sửa chữ, nét, số đo hoặc áp dụng cho cặp DIM thường.
                            Continue For
                        End If
                        If Validate_Layout_Ex_Is_Approved_Bottom_Contact(primitives(first), dimensionOwners(first), primitives(otherIndex), dimensionOwners(otherIndex), interiorRows) Then Continue For
                        Dim movable = dimensionOwners(first)
                        If secondText AndAlso dimensionOwners(otherIndex) IsNot Nothing Then movable = dimensionOwners(otherIndex)
                        If movable Is Nothing Then movable = dimensionOwners(otherIndex)
                        If Is_Type3_Profile_Dimension(movable) Then
                            If Not requireClearProfileSteps OrElse Not Is_Profile_Step(movable) Then Continue For
                        End If
                        Dim obstacleIndex = otherIndex
                        If movable IsNot Nothing AndAlso dimensionOwners(otherIndex) Is movable Then obstacleIndex = first
                        If Validate_Layout_Ex_Is_Profile_Beam_Contact(movable, primitives(obstacleIndex)) Then Continue For
                        Dim failure As New InvalidOperationException("Nội dung đoạn chia còn va chạm giữa " & parents(first) & " và " & parents(otherIndex) & ".")
                        failure.Data("CollisionBounds") = Rect.Intersect(renderer.Capture_Layout_Bounds(footprints(first)), renderer.Capture_Layout_Bounds(footprints(otherIndex)))
                        If movable IsNot Nothing Then
                            failure.Data("DimensionIndex") = drawing.IndexOf(movable)
                            Dim movingIndex = If(obstacleIndex = otherIndex, first, otherIndex)
                            Dim movingLine = TryCast(primitives(movingIndex), cSTR_DrawingLine)
                            If dimensionOwners(obstacleIndex) Is Nothing AndAlso TypeOf primitives(obstacleIndex) Is cSTR_DrawingText AndAlso movingLine IsNot Nothing Then
                                If Math.Abs(movingLine.start_point.X - movingLine.end_point.X) < 0.001D AndAlso Math.Abs(movable.y1 - movable.y2) < 0.001D Then failure.Data("WitnessBlocked") = True
                            End If
                        End If
                        Dim sectionLabelIndex = obstacleIndex
                        If movable Is Nothing AndAlso parents(first).StartsWith("RCB_SECTION_LABEL_", StringComparison.Ordinal) Then sectionLabelIndex = first
                        If parents(sectionLabelIndex).StartsWith("RCB_SECTION_LABEL_", StringComparison.Ordinal) Then
                            failure.Data("SectionLabelIndex") = drawing.IndexOf(primitives(sectionLabelIndex))
                        End If
                        Dim obstacleBounds = Rect.Empty
                        For index = 0 To primitives.Count - 1
                            If parents(index) = parents(obstacleIndex) Then obstacleBounds.Union(renderer.Capture_Layout_Bounds(footprints(index)))
                        Next
                        failure.Data("ObstacleBounds") = obstacleBounds
                        Throw failure
                    End If
                Next
            Next
        End Using
    End Sub

    ''' <summary>Chọn trục thuộc đoạn rồi dùng cùng lõi với bản gốc để đặt vòng/tên sát DIM và cắt đuôi trước vòng; giữ nguồn và đầu trên.</summary>
    Private Shared Function Try_Create_Ex_Place_Axes(axes As KCS_DrawingObjectData, clip As Rect, drawing As KCS_DrawingObjectData, scale As Integer, msg_error As List(Of String), Optional placeUpperSymbols As Boolean = False, Optional renderer As clsRCB_PrimitiveClip = Nothing) As Boolean
        Dim selected As New KCS_DrawingObjectData()
        For Each group In axes.GroupBy(Function(item) Get_Identity(item))
            Dim bottomCircle = group.OfType(Of cSTR_DrawingCircle)().OrderBy(Function(item) item.center_point.Y).FirstOrDefault()
            If bottomCircle Is Nothing Then Continue For
            If bottomCircle.center_point.X < CDec(clip.Left) OrElse bottomCircle.center_point.X > CDec(clip.Right) Then Continue For
            selected.AddRange(group)
        Next
        Dim placed As KCS_DrawingObjectData = Nothing
        If placeUpperSymbols Then
            If Not clsRCB_AxisLayout.Try_Place_Complete_Ex_With_Renderer(selected, drawing, scale, placed, msg_error, renderer) Then Return False
        Else
            If Not clsRCB_AxisLayout.Try_Place(selected, drawing, scale, placed, msg_error) Then Return False
        End If
        drawing.AddRange(placed)
        Return True
    End Function
End Class









