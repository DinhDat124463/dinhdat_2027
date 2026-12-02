Imports System.Text
Imports kcs_common.clsFunc_JSON
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsFunc_Render
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Ghi và đọc dầm sở hữu trong XData mà không đổi hình học, định danh chi tiết hoặc trạng thái chọn của đối tượng.</summary>
Public Class clsRCB_DrawingXData
    ''' <summary>Sao chép sâu các đối tượng vẽ theo đúng kiểu runtime để backend CAD có thể gán handle hoặc đổi metadata mà không sửa cache preview.</summary>
    Public Shared Function Copy_Drawing(source As KCS_DrawingObjectData) As KCS_DrawingObjectData
        Return clsRCB_FloorRenderer.RCB_Render_Ex_Copy_Drawing(source)
    End Function

    ''' <summary>Sao chép phần đã dựng để xem lỗi và đánh dấu vùng giao nếu validator cung cấp bounds theo mm mô hình.</summary>
    Friend Shared Function Capture_Diagnostic_Drawing(source As KCS_DrawingObjectData, failure As Exception, scale As Integer) As KCS_DrawingObjectData
        Dim drawing = Copy_Drawing(source)
        If Not TypeOf failure.Data("CollisionBounds") Is System.Windows.Rect Then Return drawing
        Dim bounds = DirectCast(failure.Data("CollisionBounds"), System.Windows.Rect)
        If bounds.IsEmpty Then Return drawing
        Dim padding = Math.Max(1, scale)
        bounds.Inflate(padding, padding)
        Dim marker = drawing.Add_Rectangule(bounds.Left, bounds.Top, bounds.Right, bounds.Bottom, ENUM_DrawingObjectLayer.KHONG_IN)
        marker.stroke_color = ENUM_Color.byInput
        marker.stroke_color_byInput = System.Windows.Media.Colors.OrangeRed
        marker.is_ForSelectObject = False
        marker.is_NotForCAD = True
        Return drawing
    End Function

    ''' <summary>Sao chép rồi dịch bản vẽ 2D RCB theo mm bằng thuật toán bố cục hiện có; không sửa tọa độ hoặc metadata nguồn.</summary>
    Public Shared Function Copy_Drawing(source As KCS_DrawingObjectData, offset As cSTR_Point) As KCS_DrawingObjectData
        If offset Is Nothing Then Throw New ArgumentNullException(NameOf(offset))
        Dim drawing = Copy_Drawing(source)
        clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(drawing, offset)
        Return drawing
    End Function

    ''' <summary>Giữ chữ ký API gán dầm sở hữu cũ; tự nhận diện vùng hoặc giữ vùng đã có, không đổi XData chi tiết.</summary>
    Public Shared Sub Set_Beam_Owner(drawing As KCS_DrawingObjectData, beamId As Integer, beamName As String, Optional floorId As Nullable(Of Integer) = Nothing, Optional renderOrigin As cSTR_Point = Nothing)
        Set_Beam_Owner(drawing, beamId, beamName, floorId, renderOrigin, Nothing)
    End Sub

    ''' <summary>
    ''' Chuyển đối tượng tổng hợp bằng renderer dùng chung và adapter khe hở chân DIM của RCB; truyền thông tin dầm xuống nét/chữ, giữ thứ tự nhóm DrawingVisual và nguồn native.
    ''' </summary>
    Public Shared Function Create_Preview_Drawing(drawing As KCS_DrawingObjectData) As KCS_DrawingObjectData
        Return Create_Preview_Drawing_Ex_With_Dimensions(drawing, Nothing)
    End Function

    ''' <summary>Dùng renderer chung và bộ primitive DIM của đúng giai đoạn căn hàng; caller phải hủy cache khi đổi DIM hoặc môi trường dựng, không dùng qua lượt render khác.</summary>
    Friend Shared Function Create_Preview_Drawing_Ex_With_Dimensions(drawing As KCS_DrawingObjectData, dimensionPreviews As Dictionary(Of cSTR_DrawingObject, KCS_DrawingObjectData)) As KCS_DrawingObjectData
        Dim dimensions As New KCS_DrawingObjectData()
        Dim columns As New KCS_DrawingObjectData()
        Dim levels As New KCS_DrawingObjectData()
        Dim strips As New KCS_DrawingObjectData()
        Dim ordinary As New KCS_DrawingObjectData()
        For Each item In drawing
            Select Case item.type
                Case ENUM_DrawingObjectType.Polyline
                    Dim polyline = DirectCast(item, cSTR_DrawingPolyline)
                    If polyline.bulges IsNot Nothing AndAlso polyline.bulges.Any(Function(value) Math.Abs(value) > 0.000000000001) Then
                        ordinary.Add(clsRCB_RebarPolyline.Create_Preview(polyline))
                    Else
                        ordinary.Add(item)
                    End If
                Case ENUM_DrawingObjectType.Dimension, ENUM_DrawingObjectType.Dimension_X, ENUM_DrawingObjectType.Dimension_X_Continuous, ENUM_DrawingObjectType.Dimension_Y, ENUM_DrawingObjectType.Dimension_Y_Continuous
                    Dim children As KCS_DrawingObjectData = Nothing
                    If dimensionPreviews Is Nothing OrElse Not dimensionPreviews.TryGetValue(item, children) Then
                        Using clsRCB_DesignerPerformance.Measure_Step("Render.DimensionPreview.Build")
                            children = clsRCB_DimensionLayout.Create_Preview(DirectCast(item, cSTR_DrawingDIM))
                        End Using
                        If dimensionPreviews IsNot Nothing Then dimensionPreviews.Add(item, children)
                    End If
                    Create_Preview_Drawing_Ex_Add_Children(dimensions, children, item)
                Case ENUM_DrawingObjectType.Concrete_Column
                    Dim column As cSTR_DrawingStructureElement_ConcreteColumn = DirectCast(item, cSTR_DrawingStructureElement_ConcreteColumn)
                    Create_Preview_Drawing_Ex_Add_Children(columns, Render_Unit_ConcreteColumn(column), item)
                Case ENUM_DrawingObjectType.Level_Symbol
                    Dim level As cSTR_DrawingLevelSymbol = DirectCast(item, cSTR_DrawingLevelSymbol)
                    Create_Preview_Drawing_Ex_Add_Children(levels, Render_Unit_LevelSymbol(level), item)
                Case ENUM_DrawingObjectType.Block
                    Dim block As cSTR_DrawingBlock = DirectCast(item, cSTR_DrawingBlock)
                    Dim symbol = clsRCB_Elevation.Create_Block_Preview(block)
                    If symbol Is Nothing Then
                        ordinary.Add(item)
                    Else
                        Create_Preview_Drawing_Ex_Add_Children(levels, symbol, item)
                    End If
                Case ENUM_DrawingObjectType.StructureModel_Strip
                    Dim strip As cSTR_DrawingStructureElement_STRIP = DirectCast(item, cSTR_DrawingStructureElement_STRIP)
                    Create_Preview_Drawing_Ex_Add_Children(strips, Render_Unit_Strip(strip), item)
                Case Else
                    ordinary.Add(item)
            End Select
        Next
        Dim preview As New KCS_DrawingObjectData()
        preview.AddRange(dimensions)
        preview.AddRange(columns)
        preview.AddRange(levels)
        preview.AddRange(strips)
        preview.AddRange(ordinary)
        Return preview
    End Function

    ''' <summary>
    ''' Giữ nguyên primitive do thư viện chung tạo và XData riêng của primitive; chỉ truyền phần dầm sở hữu từ đối tượng cha trước khi ghép preview.
    ''' </summary>
    Private Shared Sub Create_Preview_Drawing_Ex_Add_Children(preview As KCS_DrawingObjectData, children As KCS_DrawingObjectData, parent As cSTR_DrawingObject)
        Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
        Dim detailXData As String = Nothing
        If Try_Read_Beam_Owner(parent.xdata, owner, detailXData) Then
            Set_Beam_Owner(children, owner.BeamId, owner.BeamName, owner.FloorId, owner.RenderOrigin, owner.IsSection)
        End If
        preview.AddRange(children)
    End Sub

    ''' <summary>
    ''' Bổ sung thông tin dầm và gốc renderer theo mm cho drawing; thay phần sở hữu cũ, giữ nguyên XData chi tiết và sao chép mốc đầu vào nếu có.
    ''' </summary>
    Public Shared Sub Set_Beam_Owner(drawing As KCS_DrawingObjectData, beamId As Integer, beamName As String, floorId As Nullable(Of Integer), renderOrigin As cSTR_Point, isSection As Nullable(Of Boolean))
        If drawing Is Nothing Then
            Return
        End If
        Dim owner As New cSTR_RCB_DrawingBeamOwner()
        owner.BeamId = beamId
        owner.BeamName = If(beamName, String.Empty)
        owner.FloorId = floorId
        If renderOrigin IsNot Nothing Then
            owner.RenderOrigin = New cSTR_Point(renderOrigin.X, renderOrigin.Y, renderOrigin.Z)
        End If
        Dim json As String = JSON_Convert_Class_to_JSON(owner)
        Dim suffix As String = BeamOwnerXDataMarker & Convert.ToBase64String(Encoding.UTF8.GetBytes(json))
        owner.IsSection = True
        Dim sectionJson As String = JSON_Convert_Class_to_JSON(owner)
        Dim sectionSuffix As String = BeamOwnerXDataMarker & Convert.ToBase64String(Encoding.UTF8.GetBytes(sectionJson))
        For Each item In drawing
            If item Is Nothing Then
                Continue For
            End If
            Dim previousOwner As cSTR_RCB_DrawingBeamOwner = Nothing
            Dim detailXData As String = Nothing
            Try_Read_Beam_Owner(item.xdata, previousOwner, detailXData)
            Dim section As Boolean = False
            If previousOwner IsNot Nothing Then section = previousOwner.IsSection
            If Not String.IsNullOrEmpty(detailXData) Then
                For Each identity In detailXData.Split("|"c)
                    'Chi tiết nối thép dùng tỷ lệ mặt cắt ngang, không thuộc vùng hình dọc.
                    If identity.StartsWith("RCB_JOIN_", StringComparison.Ordinal) Then
                        section = True
                        Continue For
                    End If
                    If Not identity.StartsWith("RCB_SECTION_", StringComparison.Ordinal) Then Continue For
                    Dim sectionId As Integer
                    If Integer.TryParse(identity.Substring("RCB_SECTION_".Length), sectionId) Then section = True
                Next
            End If
            If isSection.HasValue Then section = isSection.Value
            If section Then
                item.xdata = detailXData & sectionSuffix
            Else
                item.xdata = detailXData & suffix
            End If
        Next
    End Sub

    ''' <summary>
    ''' Đọc BeamId, BeamName và FloorId nếu có; trả riêng XData chi tiết nguyên trạng. XData cũ hoặc phần sở hữu không hợp lệ trả False và được giữ nguyên.
    ''' </summary>
    Public Shared Function Try_Read_Beam_Owner(xdata As String, ByRef owner As cSTR_RCB_DrawingBeamOwner, ByRef detailXData As String) As Boolean
        owner = Nothing
        detailXData = xdata
        If String.IsNullOrEmpty(xdata) Then
            Return False
        End If
        Dim markerIndex As Integer = xdata.LastIndexOf(BeamOwnerXDataMarker, StringComparison.Ordinal)
        If markerIndex < 0 Then
            Return False
        End If
        Dim payload As String = xdata.Substring(markerIndex + BeamOwnerXDataMarker.Length)
        Dim json As String
        Try
            json = Encoding.UTF8.GetString(Convert.FromBase64String(payload))
        Catch ex As FormatException
            Return False
        End Try
        Dim parsed As cSTR_RCB_DrawingBeamOwner = JSON_Convert_StringToClass(Of cSTR_RCB_DrawingBeamOwner)(json)
        If parsed Is Nothing Then
            Return False
        End If
        owner = parsed
        detailXData = xdata.Substring(0, markerIndex)
        Return True
    End Function
    ''' <summary>Sao chép độc lập Line/Text/Circle/Polyline/Leader chuẩn bằng thuộc tính tường minh, giữ hình học/nét/CAD/metadata; kiểu tổng hợp hoặc kiểu con dùng đường JSON đầy đủ hiện có.</summary>
    Friend Shared Function Copy_Primitives(source As IEnumerable(Of cSTR_DrawingObject)) As KCS_DrawingObjectData
        Dim result As New KCS_DrawingObjectData()
        For Each item In source
            Dim copied As cSTR_DrawingObject
            If item.GetType() Is GetType(cSTR_DrawingText) Then
                Dim text = DirectCast(item, cSTR_DrawingText)
                copied = New cSTR_DrawingText With {
                    .text_style_cad = text.text_style_cad, .text_string = text.text_string,
                    .insertPoint = Copy_Primitives_Ex_Point(text.insertPoint),
                    .height = text.height, .hAlign = text.hAlign, .vAlign = text.vAlign,
                    .rotate = text.rotate, .width_factor = text.width_factor,
                    .font_name = text.font_name, .font_weight = text.font_weight}
            ElseIf item.GetType() Is GetType(cSTR_DrawingCircle) Then
                Dim circle = DirectCast(item, cSTR_DrawingCircle)
                copied = New cSTR_DrawingCircle With {
                    .center_point = Copy_Primitives_Ex_Point(circle.center_point),
                    .radius = circle.radius, .fill_brush = circle.fill_brush,
                    .fill_brush_byInput = circle.fill_brush_byInput, .opacity = circle.opacity}
            ElseIf item.GetType() Is GetType(cSTR_DrawingPolyline) Then
                Dim route = DirectCast(item, cSTR_DrawingPolyline)
                Dim bulges As List(Of Double) = Nothing
                If route.bulges IsNot Nothing Then bulges = New List(Of Double)(route.bulges)
                copied = New cSTR_DrawingPolyline With {
                    .points = Copy_Primitives_Ex_Points(route.points), .bulges = bulges,
                    .width_cad = route.width_cad, .is_closed = route.is_closed}
            ElseIf item.GetType() Is GetType(cSTR_DrawingLeader) Then
                Dim leader = DirectCast(item, cSTR_DrawingLeader)
                copied = New cSTR_DrawingLeader With {
                    .points = Copy_Primitives_Ex_Points(leader.points),
                    .dim_scale = leader.dim_scale, .leader_head_type = leader.leader_head_type}
            ElseIf item.GetType() Is GetType(cSTR_DrawingLine) Then
                Dim line = DirectCast(item, cSTR_DrawingLine)
                copied = New cSTR_DrawingLine With {
                    .start_point = Copy_Primitives_Ex_Point(line.start_point),
                    .end_point = Copy_Primitives_Ex_Point(line.end_point)}
            Else
                Dim singleItem As New KCS_DrawingObjectData()
                singleItem.Add(item)
                result.AddRange(clsRCB_FloorRenderer.RCB_Render_Ex_Copy_Drawing_Ex_Composite(singleItem))
                Continue For
            End If
            Copy_Primitives_Ex_Properties(item, copied)
            result.Add(copied)
        Next
        Return result
    End Function

    ''' <summary>Dùng phép sao chép điểm 3D không làm tròn của common và giữ định danh; điểm con ngoài kiểu chuẩn đi qua sao chép JSON hiện có.</summary>
    Private Shared Function Copy_Primitives_Ex_Point(source As cSTR_Point) As cSTR_Point
        If source Is Nothing Then Return Nothing
        If source.GetType() IsNot GetType(cSTR_Point) Then Return JSON_Make_Copy(source)
        Dim copied = source.Copy(0D, 0D, 0D)
        copied.id = source.id
        copied.model_id = source.model_id
        copied.label = source.label
        Return copied
    End Function

    ''' <summary>Tách danh sách và từng điểm để dịch ứng viên không làm đổi cụm nguồn hoặc ứng viên khác; giữ cả danh sách rỗng và Nothing.</summary>
    Private Shared Function Copy_Primitives_Ex_Points(source As List(Of cSTR_Point)) As List(Of cSTR_Point)
        If source Is Nothing Then Return Nothing
        Dim copied As New List(Of cSTR_Point)(source.Count)
        For Each point In source
            copied.Add(Copy_Primitives_Ex_Point(point))
        Next
        Return copied
    End Function

    ''' <summary>Giữ đủ thuộc tính cơ sở của primitive và tách metadata chọn thanh; không thay màu, kiểu nét, thứ tự vẽ hoặc liên kết CAD.</summary>
    Private Shared Sub Copy_Primitives_Ex_Properties(source As cSTR_DrawingObject, copied As cSTR_DrawingObject)
        copied.color_index_cad = source.color_index_cad
        copied.id = source.id
        copied.handle = source.handle
        copied.type = source.type
        copied.layer = source.layer
        copied.layer_cad = source.layer_cad
        copied.stroke_color = source.stroke_color
        copied.stroke_color_byInput = source.stroke_color_byInput
        copied.line_type = source.line_type
        copied.line_type_cad = source.line_type_cad
        copied.line_thickness = source.line_thickness
        copied.display_stroke_multiplier = source.display_stroke_multiplier
        copied.xdata = source.xdata
        copied.is_ForSelectObject = source.is_ForSelectObject
        copied.is_NotForCAD = source.is_NotForCAD
        copied.selection_status = source.selection_status
        copied.order_id = source.order_id
        If source.indentify_data IsNot Nothing Then
            Dim identity = source.indentify_data
            If identity.GetType() Is GetType(cSTR_DrawingObject_IndentifyData) Then
                copied.indentify_data = New cSTR_DrawingObject_IndentifyData With {
                    .object_id = identity.object_id, .object_type = identity.object_type,
                    .object_part_id = identity.object_part_id, .order_id = identity.order_id}
            Else
                copied.indentify_data = JSON_Make_Copy(identity)
            End If
        End If
    End Sub

End Class
