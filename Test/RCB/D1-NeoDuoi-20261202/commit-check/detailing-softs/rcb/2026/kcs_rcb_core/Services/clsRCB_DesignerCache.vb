Imports System.Globalization
Imports kcs_common.clsFunc_JSON
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

''' <summary>Giữ bê tông/mặt cắt đã dựng của một Designer trên bản sao độc lập; dùng lại footprint bất biến khi đầy đủ dữ liệu và môi trường còn tương thích.</summary>
Friend NotInheritable Class clsRCB_DesignerCache
    ''' <summary>Chỉ số nhịp đổi Type trong lượt dựng hiện tại; Nothing dùng phạm vi dựng toàn dầm.</summary>
    Friend Property Type_Edit_Span As Integer?
    ''' <summary>Hình dọc và các biên đã nhận, chỉ đọc trong lượt đổi Type để giữ phần không đổi.</summary>
    Friend Property Type_Edit_Source As cSTR_RCB_RenderResult
    ''' <summary>Khóa đầy đủ của phần bê tông ở lượt đã chấp nhận.</summary>
    Private _concreteKey As String
    ''' <summary>Hình học bê tông, vùng và đoạn biên trước khi thêm thép/ghi chú.</summary>
    Private _concrete As cSTR_RCB_RenderResult
    ''' <summary>Bộ đếm đối tượng ngay sau phần bê tông.</summary>
    Private _objectId As Integer
    ''' <summary>Các mặt cắt chưa căn hàng ở lượt thành công gần nhất.</summary>
    Private _sections As New Dictionary(Of String, KCS_DrawingObjectData)(StringComparer.Ordinal)
    ''' <summary>Ngữ cảnh ảnh hưởng đến nét/chữ/mặt cắt, chụp một lần mỗi lượt.</summary>
    Private _environment As String
    ''' <summary>Chữ ký môi trường của footprint bất biến; thay tỷ lệ, cấu hình hoặc môi trường chữ/nét thì bỏ cache, còn đổi primitive tạo khóa đối tượng mới.</summary>
    Private _layoutFootprintEnvironment As String
    ''' <summary>Footprint theo đầy đủ đầu vào hình học/nét/chữ của renderer, thuộc riêng Designer; không giữ primitive/model, lỗi bố trí hoặc dữ liệu ghi xuống dự án.</summary>
    Private _layoutFootprints As New Dictionary(Of Object, System.Windows.Media.Geometry)()
    ''' <summary>Bounds thật theo Geometry đã Freeze; bỏ cùng cache footprint khi đổi môi trường hoặc vượt ngưỡng.</summary>
    Private _layoutBounds As New Dictionary(Of System.Windows.Media.Geometry, System.Windows.Rect)()
    ''' <summary>Kết quả giao hình thuần túy giữa hai Geometry bất biến; không chứa quy tắc cho phép tiếp xúc, metadata hoặc lỗi bố cục.</summary>
    Private _layoutIntersections As New Dictionary(Of Tuple(Of System.Windows.Media.Geometry, System.Windows.Media.Geometry), Boolean)()
    ''' <summary>Khóa hình học đang thử, bỏ các dữ liệu thép và kết quả được sinh lại.</summary>
    Private _pendingConcreteKey As String
    ''' <summary>Hình học đang thử; chỉ nhận vào cache sau toàn bộ render thành công.</summary>
    Private _pendingConcrete As cSTR_RCB_RenderResult
    ''' <summary>Bộ đếm tương ứng hình học đang thử.</summary>
    Private _pendingObjectId As Integer
    ''' <summary>Các mặt cắt được dùng trong lượt đang thử; thay toàn bộ khi commit để không tích lũy.</summary>
    Private _pendingSections As Dictionary(Of String, KCS_DrawingObjectData)
    ''' <summary>Đầu ra thép trên/dưới của lượt hợp lệ gần nhất; không giữ số hiệu, DIM hoặc kết quả bố trí cuối.</summary>
    Private _barLayers As New Dictionary(Of ENUM_Beam_Bar_Layer, cSTR_RCB_RebarLayerCache)()
    ''' <summary>Các phía thép được dùng ở lượt thử; chỉ thay cache chính sau khi mọi kiểm tra đã thành công.</summary>
    Private _pendingBarLayers As Dictionary(Of ENUM_Beam_Bar_Layer, cSTR_RCB_RebarLayerCache)

    ''' <summary>Mở giao dịch cache từ model render đã chuẩn hóa và toàn bộ cấu hình; giữ lượt đã thành công nếu lượt mới bị lỗi.</summary>
    Friend Sub Begin_Render(noteSettings As cSTR_RBS_NoteSettingsFile)
        _environment = JsonConvert.SerializeObject(New Object() {SYS_Config_Settings, noteSettings, kcs_common.clsKCS_Config.KCS_Config_Get_to_String(), CultureInfo.CurrentCulture.Name})
        Dim geometry = JObject.FromObject(SYS_ConfigBeam)
        For Each propertyName In {"Design", "RenderMarks", "MiddleStirrups", "HangerBars"}
            geometry.Remove(propertyName)
        Next
        _pendingConcreteKey = _environment & geometry.ToString(Formatting.None)
        _pendingConcrete = Nothing
        _pendingSections = New Dictionary(Of String, KCS_DrawingObjectData)(StringComparer.Ordinal)
        _pendingBarLayers = New Dictionary(Of ENUM_Beam_Bar_Layer, cSTR_RCB_RebarLayerCache)()
    End Sub

    ''' <summary>Dựng lại đúng phía thép đổi đầu vào; phía không đổi nhận bản sao hình học và chiều dài đã tính. Các thanh cùng phía là một đơn vị phụ thuộc vì neo I/K và căn neo qua gối có thể ảnh hưởng lẫn nhau.</summary>
    Friend Sub Draw_Bar_Layer(layer As ENUM_Beam_Bar_Layer, draw As Action)
        If SYS_ConfigBeam.Design Is Nothing Then
            draw()
            Return
        End If
        Dim bars = SYS_ConfigBeam.Design.Where(Function(bar) bar.Layer_ID = layer).ToList()
        Dim barInputs = JArray.FromObject(bars)
        For Each bar As JObject In barInputs
            bar.Remove("Length_ORG")
            bar.Remove("Length_CutRebar")
        Next
        Dim oppositeInputs As JArray = Nothing
        If layer = ENUM_Beam_Bar_Layer.TOP AndAlso SYS_ConfigBeam.List_Beam.Any(Function(span) span.Type_Beam = ENUM_TYPE_NHANTHEP.Type2 OrElse span.Type_Beam = ENUM_TYPE_NHANTHEP.Type3) Then
            oppositeInputs = JArray.FromObject(SYS_ConfigBeam.Design.Where(Function(bar) bar.Layer_ID = ENUM_Beam_Bar_Layer.BOTTOM))
            For Each bar As JObject In oppositeInputs
                bar.Remove("Length_ORG")
                bar.Remove("Length_CutRebar")
            Next
        End If
        Dim key = _pendingConcreteKey & JsonConvert.SerializeObject(New Object() {layer, id_object, barInputs, oppositeInputs})
        Dim cached As cSTR_RCB_RebarLayerCache = Nothing
        If _barLayers.TryGetValue(layer, cached) AndAlso cached.Key = key Then
            Using clsRCB_DesignerPerformance.Measure_Step("Cache.BarLayerHit." & layer.ToString())
                Dim renderedBars = JSON_Make_Copy(cached.RenderedBars)
                Dim restoredDrawing = clsRCB_DrawingXData.Copy_Drawing(cached.Drawing)
                For Each item In restoredDrawing
                    'ID drawing do KCS_Database.Add cấp lại theo ngữ cảnh hiện tại, không phải ID thanh.
                    item.id = 0
                    Dim entity = TryCast(item, cSTR_DrawingStructureElement_Rebar)
                    If entity Is Nothing OrElse entity.indentify_data Is Nothing Then Continue For
                    Dim rendered = renderedBars.First(Function(value) value.bar_id = entity.indentify_data.object_id)
                    Dim physicalPieces = rendered.Segment_List.Where(Function(piece) piece.Point_List IsNot Nothing AndAlso piece.Point_List.Count >= 2).ToList()
                    Dim pieceIndex = entity.indentify_data.object_part_id - 1
                    entity.points = physicalPieces(pieceIndex).RenderPoints
                    entity.info = physicalPieces(pieceIndex).Info
                Next
                molRender.Data_Object.AddRange(restoredDrawing)
                molRender.List_Beam_Rebar_Rendered.AddRange(renderedBars)
                For Each bar In bars
                    bar.Length_ORG = cached.Lengths(bar.id).Item1
                    bar.Length_CutRebar = cached.Lengths(bar.id).Item2
                Next
                id_object = cached.ObjectId
                _pendingBarLayers.Add(layer, cached)
            End Using
            Return
        End If
        Dim drawingStart = molRender.Data_Object.Count
        Dim renderedStart = molRender.List_Beam_Rebar_Rendered.Count
        draw()
        Dim layerDrawing As New KCS_DrawingObjectData()
        layerDrawing.AddRange(molRender.Data_Object.Skip(drawingStart))
        Dim lengths As New Dictionary(Of Integer, Tuple(Of Decimal, Decimal))()
        For Each bar In bars
            lengths.Add(bar.id, Tuple.Create(bar.Length_ORG, bar.Length_CutRebar))
        Next
        cached = New cSTR_RCB_RebarLayerCache With {
            .Key = key, .Drawing = clsRCB_DrawingXData.Copy_Drawing(layerDrawing),
            .RenderedBars = JSON_Make_Copy(molRender.List_Beam_Rebar_Rendered.Skip(renderedStart).ToList()),
            .Lengths = lengths, .ObjectId = id_object}
        _pendingBarLayers.Add(layer, cached)
    End Sub

    ''' <summary>Tạo renderer mới cho lượt hiện tại, chỉ dùng lại Geometry bất biến khi môi trường tương thích; giới hạn tích lũy 8192 mục giữa các lượt.</summary>
    Friend Function Create_Layout_Renderer(scale As Integer) As clsRCB_PrimitiveClip
        Dim environment = JsonConvert.SerializeObject(New Object() {
            _environment, scale, clsRCB_PreviewCache.Get_Common_Config_Key(),
            kcs_common.clsSYS_VAR.SYS_CAD_TextWF, kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_BendingRadius,
            kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_Offset, kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_SectionSymbol_Lenght,
            kcs_common.clsSYS_TYPE.SYS_Detailing_Config.DrawScale_Plan, kcs_common.clsSYS_TYPE.SYS_DrawScale,
            kcs_drawingvisual.molSYS_VAR.SYS_Config_BrushOpacity, CultureInfo.CurrentCulture.Name, CultureInfo.CurrentCulture.NumberFormat})
        If _layoutFootprintEnvironment <> environment OrElse _layoutFootprints.Count >= 8192 OrElse _layoutBounds.Count >= 8192 Then
            _layoutFootprints = New Dictionary(Of Object, System.Windows.Media.Geometry)()
            _layoutBounds = New Dictionary(Of System.Windows.Media.Geometry, System.Windows.Rect)()
            _layoutIntersections = New Dictionary(Of Tuple(Of System.Windows.Media.Geometry, System.Windows.Media.Geometry), Boolean)()
            _layoutFootprintEnvironment = environment
        End If
        If _layoutIntersections.Count >= 8192 Then
            _layoutIntersections = New Dictionary(Of Tuple(Of System.Windows.Media.Geometry, System.Windows.Media.Geometry), Boolean)()
        End If
        Return New clsRCB_PrimitiveClip(scale, _layoutFootprints, _layoutBounds, _layoutIntersections)
    End Function

    ''' <summary>Phục hồi bê tông không đổi trên bản sao và gắn biên vào profile hiện tại. Nếu không dùng được cache thì dựng qua pipeline chung rồi chụp đầu ra trước bước dựng thép.</summary>
    Friend Sub Draw_Concrete(draw As Action)
        If _concrete IsNot Nothing AndAlso _concreteKey = _pendingConcreteKey Then
            Using clsRCB_DesignerPerformance.Measure_Step("Cache.ConcreteHit")
                Dim top = JSON_Make_Copy(_concrete.TopSegments)
                Dim bottom = JSON_Make_Copy(_concrete.BottomSegments)
                If molRender_Span.RCB_Render_Ex_Try_Rebind_Border_Profiles(top.Concat(bottom), SYS_ConfigBeam.List_Beam) Then
                    molRender.Data_Object.AddRange(clsRCB_FloorRenderer.RCB_Render_Ex_Copy_Drawing(_concrete.Drawing))
                    molRender.List_Region_Beam = JSON_Make_Copy(_concrete.BeamRegions)
                    molRender.List_Region_Support = JSON_Make_Copy(_concrete.SupportRegions)
                    molRender.List_Segment_Top = top
                    molRender.List_Segment_Bottom = bottom
                    id_object = _objectId
                    _pendingConcrete = _concrete
                    _pendingObjectId = _objectId
                    Return
                End If
            End Using
        End If
        draw()
        _pendingConcrete = New cSTR_RCB_RenderResult With {
            .Drawing = clsRCB_FloorRenderer.RCB_Render_Ex_Copy_Drawing(molRender.Data_Object),
            .BeamRegions = JSON_Make_Copy(molRender.List_Region_Beam), .SupportRegions = JSON_Make_Copy(molRender.List_Region_Support),
            .TopSegments = JSON_Make_Copy(molRender.List_Segment_Top), .BottomSegments = JSON_Make_Copy(molRender.List_Segment_Bottom)}
        _pendingObjectId = id_object
    End Sub

    ''' <summary>Dựng lại đúng nhóm mặt cắt có thay đổi cấu tạo/số hiệu/vị trí/cấu hình; nhóm không đổi dùng lại bản sao trước căn hàng.</summary>
    Friend Function Draw_Section(group As cSTR_RCB_Section_Group, x As Decimal, y As Decimal, draw As Func(Of KCS_DrawingObjectData)) As KCS_DrawingObjectData
        Dim key = _environment & JsonConvert.SerializeObject(New Object() {group.Id, group.HasMainStirrup, group.DrawingInfo, x, y})
        Dim drawing As KCS_DrawingObjectData = Nothing
        If _sections.TryGetValue(key, drawing) Then
            Using clsRCB_DesignerPerformance.Measure_Step("Cache.SectionHit")
                _pendingSections(key) = drawing
                Return clsRCB_FloorRenderer.RCB_Render_Ex_Copy_Drawing(drawing)
            End Using
        End If
        drawing = draw()
        _pendingSections(key) = clsRCB_FloorRenderer.RCB_Render_Ex_Copy_Drawing(drawing)
        Return drawing
    End Function

    ''' <summary>Nhận cache sau khi cả hình học, ghi chú và kiểm tra bố trí đã thành công; không giữ đầu ra dựng dở.</summary>
    Friend Sub Accept_Render()
        _concreteKey = _pendingConcreteKey
        _concrete = _pendingConcrete
        _objectId = _pendingObjectId
        _sections = _pendingSections
        _barLayers = _pendingBarLayers
        _pendingBarLayers = Nothing
        _pendingSections = Nothing
        _pendingConcrete = Nothing
    End Sub
End Class
