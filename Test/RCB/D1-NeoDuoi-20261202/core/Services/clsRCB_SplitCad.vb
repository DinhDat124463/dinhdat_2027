Imports System.Windows
Imports System.Windows.Media
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR
Imports kcs_rcb_core.clsRCB_SplitData

''' <summary>Chuyển kết quả chia sang đối tượng bản vẽ độc lập, giữ DIM thật; không tạo block hoặc dùng XCLIP.</summary>
Public NotInheritable Class clsRCB_SplitCad
    ''' <summary>Dựng bản gốc và các vùng chia theo thiết lập trong dự án, trong ngữ cảnh đồ họa tường minh và được phục hồi sau lượt dựng.</summary>
    ''' <param name="originalFloor">Ngữ cảnh toàn tầng nếu chỉ dựng một số dầm; giữ cột vùng theo dầm dài nhất và vị trí/gốc bản vẽ khi cập nhật.</param>
    Public Shared Function Try_Render(floor As cSTR_Floor, settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, commonConfig As String, ByRef result As cSTR_RCB_RenderResult, msg_error As List(Of String), Optional originalFloor As cSTR_Floor = Nothing, Optional progressCallback As Action(Of String, Integer, Integer) = Nothing) As Boolean
        msg_error.Clear()
        result = Nothing
        Dim report As Action(Of String, Integer, Integer) =
            Sub(message, currentValue, maximumValue)
                If progressCallback Is Nothing Then Return
                Try
                    progressCallback(message, 0, 0)
                Catch
                    'Đóng View tiến trình không làm thay kết quả dựng dầm.
                End Try
            End Sub
        Try
            SyncLock clsFunc_RCB.Render_Lock
                Using context As New clsRCB_RenderContext(settings, notes, commonConfig)
                    Dim original As cSTR_RCB_RenderResult = Nothing
                    Dim sourceFloor = originalFloor
                    If sourceFloor Is Nothing Then sourceFloor = floor
                    report("Đang dựng bản gốc các dầm để triển khai...", 0, 0)
                    If Not clsFunc_RCB.Try_Render_Floor(sourceFloor, settings, notes, original, msg_error, commonConfig, report) Then Return False
                    original.Drawing = Try_Render_Ex_Remove_Schedule_Primitives(original.Drawing)
                    original.PreviewDrawing = clsRCB_DrawingXData.Create_Preview_Drawing(original.Drawing)
                    Dim splitSettings As SplitSettings = Nothing
                    If Not clsRCB_SplitDrawing.Try_Create_Settings_From_Drawing_Space(settings.SplitDrawing, settings.DrawScale, splitSettings, msg_error) Then Return False
                    Dim layout As SplitResult = Nothing
                    Dim hasElevation = floor.Beams.Any(Function(beam) beam IsNot Nothing AndAlso beam.RBSInput Is Nothing)
                    If hasElevation Then
                        If Not clsRCB_SplitDrawing.Try_Split(floor, splitSettings, settings, notes, layout, msg_error, progress:=report, originalDrawing:=original.PreviewDrawing) Then Return False
                    End If
                    If layout Is Nothing Then layout = New SplitResult With {.OriginalDrawing = original.PreviewDrawing}
                    layout = clsRCB_SplitDrawing.Select_Split_Result(layout, floor.Beams.Select(Function(beam) beam.id))
                    Dim originalNative As New KCS_DrawingObjectData()
                    Dim selectedIds As New HashSet(Of Integer)(floor.Beams.Select(Function(beam) beam.id))
                    For Each item In original.Drawing
                        Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
                        Dim detail As String = Nothing
                        If clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail) AndAlso Not selectedIds.Contains(owner.BeamId) Then Continue For
                        originalNative.Add(item)
                    Next
                    Dim drawing = Create_Drawing(layout, floor, settings.DrawScale, originalNative)
                    result = New cSTR_RCB_RenderResult With {.Drawing = drawing, .PreviewDrawing = clsRCB_DrawingXData.Create_Preview_Drawing(drawing), .Bounds = clsRCB_SplitPresentation.Get_Bounds(drawing)}
                    Return True
                End Using
            End SyncLock
        Catch ex As Exception
            msg_error.Add("Không dựng được bản vẽ chia dầm để triển khai sang KCS Structural Detailing (KSD): " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Loại khung bảng, hình thanh và số đo CTK khỏi nguồn hình dầm.</summary>
    Friend Shared Function Try_Render_Ex_Remove_Schedule_Primitives(source As KCS_DrawingObjectData) As KCS_DrawingObjectData
        Dim result As New KCS_DrawingObjectData()
        For Each item In source
            If item.layer = ENUM_DrawingObjectLayer.THONGKE Then Continue For
            Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
            Dim detail As String = Nothing
            clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail)
            If detail IsNot Nothing AndAlso (detail.Contains("RCB_SCHEDULE") OrElse detail.Contains("RCB_CTK_")) Then Continue For
            result.Add(item)
        Next
        Return result
    End Function

    ''' <summary>Giữ bản gốc và ghép native/Offset của snapshot Main theo ID; khung chung giữ hình học và nhận chủ là một dầm được chọn.</summary>
    Public Shared Function Create_Accepted_Drawing(source As SplitResult, floor As cSTR_Floor, drawingScale As Integer, originalNative As KCS_DrawingObjectData, Optional compactSingleBeam As Boolean = True) As KCS_DrawingObjectData
        Dim ids As New HashSet(Of Integer)(floor.Beams.Select(Function(beam) beam.id))
        Dim accepted As New SplitResult With {.OriginalDrawing = source.OriginalDrawing}
        accepted.BeamLayouts.AddRange(source.BeamLayouts.Where(Function(group) ids.Contains(group.BeamId)))
        accepted.PackedBeamLayouts.AddRange(source.PackedBeamLayouts.Where(Function(group) ids.Contains(group.BeamId)))
        For index = 0 To source.SharedFrames.Count - 1
            Dim frame = source.SharedFrames(index)
            Dim members = frame.Members.Where(Function(member) ids.Contains(member.Item1)).ToList()
            If members.Count = 0 Then Continue For
            Dim identity = "RCB_SPLIT_REGION_" & index.ToString()
            Dim guides As New KCS_DrawingObjectData()
            guides.AddRange(source.Guides.Where(Function(item) item.xdata = identity))
            guides = clsRCB_DrawingXData.Copy_Drawing(guides)
            For Each guide In guides
                guide.xdata = "RCB_SPLIT_REGION_" & accepted.SharedFrames.Count.ToString()
            Next
            accepted.Guides.AddRange(guides)
            accepted.SharedFrames.Add(New SplitFrame With {.BeamId = members(0).Item1, .Key = frame.Key, .Bounds = frame.Bounds, .Scale = frame.Scale, .Factor = frame.Factor, .Members = members})
        Next
        Dim splitOffset As cSTR_Point = Nothing
        If compactSingleBeam AndAlso ids.Count = 1 Then
            splitOffset = Create_Accepted_Drawing_Ex_Get_Split_Offset(accepted, originalNative, ids.Single(), drawingScale)
        End If
        Return Create_Drawing_Ex_Compose(accepted, floor, drawingScale, originalNative, splitOffset)
    End Function

    ''' <summary>Căn cụm khung của một dầm theo mép phải và mép trên của bản nguyên tuyến, với khe 5 mm trên giấy.</summary>
    Private Shared Function Create_Accepted_Drawing_Ex_Get_Split_Offset(layout As SplitResult, original As KCS_DrawingObjectData, beamId As Integer, drawingScale As Integer) As cSTR_Point
        If original Is Nothing OrElse layout.BeamLayouts.Count = 0 Then Return Nothing
        Dim originalBeam As New KCS_DrawingObjectData()
        For Each item In original
            If item.is_NotForCAD Then Continue For
            Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
            Dim detail As String = Nothing
            If clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail) AndAlso owner.BeamId = beamId Then originalBeam.Add(item)
        Next
        Dim originalBounds = clsRCB_SplitPresentation.Get_Bounds(originalBeam)
        If originalBounds.IsEmpty Then Return Nothing

        Dim regions = layout.SharedFrames.Select(Function(frame) frame.Bounds)
        If layout.SharedFrames.Count = 0 Then
            Dim group = layout.BeamLayouts.Single()
            If layout.PackedBeamLayouts.Count > 0 Then group = layout.PackedBeamLayouts.Single()
            regions = group.Layout.Regions
        End If
        Dim frameBounds = Rect.Empty
        For Each region In regions
            frameBounds.Union(region)
        Next
        If frameBounds.IsEmpty Then Return Nothing

        Dim gap = 5D * drawingScale
        'Rect.Bottom là Y lớn nhất, tương ứng mép trên trong tọa độ CAD.
        Return New cSTR_Point(CDec(originalBounds.Right) + gap - CDec(frameBounds.Left),
                              CDec(originalBounds.Bottom) - CDec(frameBounds.Bottom))
    End Function

    ''' <summary>Sao chép bản gốc, cắt primitive từng đoạn rồi dịch đến đúng vị trí đã bố trí; gắn cùng gốc dầm cho mọi vùng để cập nhật DWG.</summary>
    Public Shared Function Create_Drawing(layout As SplitResult, floor As cSTR_Floor, drawingScale As Integer, Optional originalNative As KCS_DrawingObjectData = Nothing) As KCS_DrawingObjectData
        Return Create_Drawing_Ex_Compose(layout, floor, drawingScale, originalNative, Nothing)
    End Function

    Private Shared Function Create_Drawing_Ex_Compose(layout As SplitResult, floor As cSTR_Floor, drawingScale As Integer, originalNative As KCS_DrawingObjectData, splitOffset As cSTR_Point) As KCS_DrawingObjectData
        Dim original = originalNative
        If original Is Nothing Then original = layout.OriginalDrawing
        Dim result = clsRCB_DrawingXData.Copy_Drawing(original)
        Dim clipper As New clsRCB_PrimitiveClip(drawingScale)
        Dim placedGroups = layout.BeamLayouts
        If layout.PackedBeamLayouts.Count > 0 Then placedGroups = layout.PackedBeamLayouts
        Dim owners As New Dictionary(Of Integer, cSTR_RCB_DrawingBeamOwner)()
        For Each group In placedGroups
            Dim beam = floor.Beams.First(Function(item) item.id = group.BeamId)
            Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
            For Each item In layout.OriginalDrawing
                Dim found As cSTR_RCB_DrawingBeamOwner = Nothing
                Dim detail As String = Nothing
                If clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, found, detail) AndAlso found.BeamId = beam.id Then
                    owner = found
                    Exit For
                End If
            Next
            If owner Is Nothing Then Throw New InvalidOperationException("Thiếu gốc bản vẽ của dầm " & beam.Name & ".")
            owners.Add(beam.id, owner)
            Dim placed As New KCS_DrawingObjectData()
            For Each part In group.Layout.Parts
                Dim clipped = part.NativeDrawing
                If clipped Is Nothing Then clipped = clipper.Clip_Drawing(part.Source, part.Clip)
                placed.AddRange(clsRCB_DrawingXData.Copy_Drawing(clipped, part.Offset))
                Dim annotations = clsRCB_DrawingXData.Copy_Drawing(part.Annotations, part.Offset)
                For Each annotation In annotations
                    annotation.is_NotForCAD = False
                Next
                placed.AddRange(annotations)
            Next
            For Each section In group.Layout.Sections
                Dim sectionDrawing = clsRCB_DrawingXData.Copy_Drawing(section.Drawing, section.Offset)
                placed.AddRange(sectionDrawing.Where(Function(item) Not item.is_NotForCAD))
            Next
            Dim guides = clsRCB_DrawingXData.Copy_Drawing(group.Layout.Guides)
            For Each guide In guides
                guide.is_NotForCAD = False
            Next
            placed.AddRange(guides)
            If splitOffset IsNot Nothing Then clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(placed, splitOffset)
            clsRCB_DrawingXData.Set_Beam_Owner(placed, beam.id, beam.Name, floor.id, owner.RenderOrigin)
            result.AddRange(placed)
        Next
        If layout.SharedFrames.Count > 0 Then
            For index = 0 To layout.SharedFrames.Count - 1
                Dim frame = layout.SharedFrames(index)
                Dim identity = "RCB_SPLIT_REGION_" & index.ToString()
                Dim sourceGuides As New KCS_DrawingObjectData()
                sourceGuides.AddRange(layout.Guides.Where(Function(item) item.xdata = identity))
                Dim guides = clsRCB_DrawingXData.Copy_Drawing(sourceGuides)
                For Each guide In guides
                    guide.is_NotForCAD = False
                Next
                If splitOffset IsNot Nothing Then clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(guides, splitOffset)
                Dim owner = owners(frame.BeamId)
                clsRCB_DrawingXData.Set_Beam_Owner(guides, frame.BeamId, owner.BeamName, floor.id, owner.RenderOrigin)
                result.AddRange(guides)
            Next
        End If
        Dim native = clipper.Clip_Drawing(result, New Rect(-1000000000000, -1000000000000, 2000000000000, 2000000000000))
        ' Mỗi luồng dùng đường kính chấm tại 1:25 để tính tỷ lệ chèn block KCS_SNODE.
        Dim rbsBeamIds As New HashSet(Of Integer)(floor.Beams.Where(Function(beam) beam.RBSInput IsNot Nothing).Select(Function(beam) beam.id))
        For index As Integer = 0 To native.Count - 1
            Dim circle = TryCast(native(index), cSTR_DrawingCircle)
            If circle Is Nothing OrElse circle.layer <> ENUM_DrawingObjectLayer.STEEL_SNODE Then Continue For
            Dim referenceDiameter As Decimal = molFunc_RBS.FULL_BEAM_STEEL_NODE_DISPLAY_DIAMETER
            Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
            Dim detail As String = Nothing
            If rbsBeamIds.Count > 0 AndAlso clsRCB_DrawingXData.Try_Read_Beam_Owner(circle.xdata, owner, detail) AndAlso rbsBeamIds.Contains(owner.BeamId) Then
                referenceDiameter = molFunc_RBS.KCS_SNODE_DIAMETER
            End If
            native(index) = New cSTR_DrawingStructureElement_RebarNode With {
                .insertPoint = circle.center_point,
                .scale = circle.radius * 2 / referenceDiameter,
                .layer = circle.layer,
                .layer_cad = circle.layer_cad,
                .xdata = circle.xdata}
        Next
        Return native
    End Function
End Class

''' <summary>Adapter cắt hình học primitive theo Rect mô hình, giữ nét/chữ nguyên vẹn khi nằm trọn trong lát cắt và dùng renderer chung cho phần cong/chữ bị cắt.</summary>
Public NotInheritable Class clsRCB_PrimitiveClip
    Inherits kcs_drawingvisual.KCS_DrawingVisual

    ''' <summary>Sai số làm phẳng đường cong, mm mô hình; nhỏ hơn độ phân giải nét in thông thường.</summary>
    Private Const FlattenTolerance As Double = 0.05

    ''' <summary>Footprint bất biến theo các đầu vào renderer của primitive chuẩn hoặc toàn bộ dữ liệu kiểu khác; dùng cache riêng hoặc cache Designer đã đối chiếu môi trường.</summary>
    Private ReadOnly _layoutFootprints As New Dictionary(Of Object, Geometry)()
    ''' <summary>Khung thật của từng Geometry đã Freeze, dùng chung giữa đo cụm/trục và kiểm tra DIM khi hình học không đổi.</summary>
    Private ReadOnly _layoutBounds As New Dictionary(Of Geometry, Rect)()
    ''' <summary>Memo phép giao WPF của hai Geometry bất biến; caller vẫn xét đầy đủ quy tắc va chạm theo ngữ cảnh hiện tại.</summary>
    Private ReadOnly _layoutIntersections As New Dictionary(Of Tuple(Of Geometry, Geometry), Boolean)()

    ''' <summary>Chuẩn bị renderer theo tỷ lệ bản vẽ; không dùng zoom màn hình để quyết định hình học xuất.</summary>
    Public Sub New(drawingScale As Integer)
        MyBase.New(New KCS_Viewport2D With {.DrawingScale = drawingScale, .Scale = 1000000, .isWith_Thickness = True})
        PreparePenCache()
    End Sub

    ''' <summary>Nhận cache Geometry bất biến của Designer sau khi caller đối chiếu môi trường; viewport/pen vẫn tạo mới theo đúng tỷ lệ lượt hiện tại.</summary>
    Friend Sub New(drawingScale As Integer, layoutFootprints As Dictionary(Of Object, Geometry), Optional layoutBounds As Dictionary(Of Geometry, Rect) = Nothing, Optional layoutIntersections As Dictionary(Of Tuple(Of Geometry, Geometry), Boolean) = Nothing)
        Me.New(drawingScale)
        _layoutFootprints = layoutFootprints
        If layoutBounds IsNot Nothing Then _layoutBounds = layoutBounds
        If layoutIntersections IsNot Nothing Then _layoutIntersections = layoutIntersections
    End Sub

    ''' <summary>Cắt trên bản sao độc lập; giữ metadata của từng primitive và không thay đổi giá trị DIM hoặc tọa độ nguồn.</summary>
    Public Function Clip_Drawing(source As KCS_DrawingObjectData, clip As Rect) As KCS_DrawingObjectData
        Return Clip_Drawing(source, clip, clip)
    End Function

    ''' <summary>Giữ nguyên block cao độ ở đoạn chứa điểm chèn theo biên chia logic; phần gối lặp dùng biên cắt riêng cho các nét khác.</summary>
    Friend Function Clip_Drawing(source As KCS_DrawingObjectData, clip As Rect, blockClip As Rect) As KCS_DrawingObjectData
        Dim result As New KCS_DrawingObjectData()
        For Each item In clsRCB_DrawingXData.Copy_Drawing(source)
            If item.is_NotForCAD Then Continue For
            Dim block = TryCast(item, cSTR_DrawingBlock)
            If block IsNot Nothing AndAlso String.Equals(block.block_name, "COS_CD", StringComparison.OrdinalIgnoreCase) Then
                Dim insertion As New Point(CDbl(block.insertPoint.X), CDbl(block.insertPoint.Y))
                If blockClip.Contains(insertion) AndAlso insertion.X < blockClip.Right Then result.Add(block)
                Continue For
            End If
            Clip_Drawing_Ex_Object(item, clip, result)
        Next
        Return result
    End Function

    ''' <summary>Giữ đường tâm thép và polyline có cung bằng bulge; chỉ các kiểu còn lại mới cắt hình học vùng tô từ renderer.</summary>
    Private Sub Clip_Drawing_Ex_Object(item As cSTR_DrawingObject, clip As Rect, result As KCS_DrawingObjectData)
        Dim rebar = TryCast(item, cSTR_DrawingStructureElement_Rebar)
        If rebar IsNot Nothing Then
            Dim native = clsRCB_RebarPolyline.Create_From_Rebar(rebar)
            result.AddRange(clsRCB_RebarPolyline.Clip(native, clip))
            Return
        End If
        Dim roundStirrup = TryCast(item, cSTR_DrawingStructureElement_Stirrup_Round)
        If roundStirrup IsNot Nothing Then
            result.AddRange(clsRCB_RebarPolyline.Clip(clsRCB_RebarPolyline.Create_From_Stirrup(roundStirrup), clip))
            Return
        End If
        Dim cStirrup = TryCast(item, cSTR_DrawingStructureElement_Stirrup_C)
        If cStirrup IsNot Nothing Then
            result.AddRange(clsRCB_RebarPolyline.Clip(clsRCB_RebarPolyline.Create_From_Stirrup(cStirrup), clip))
            Return
        End If
        Dim steelLine = TryCast(item, cSTR_DrawingLine)
        If steelLine IsNot Nothing AndAlso (item.layer = ENUM_DrawingObjectLayer.STEEL OrElse item.layer = ENUM_DrawingObjectLayer.STIRRUP) Then
            result.AddRange(clsRCB_RebarPolyline.Clip(clsRCB_RebarPolyline.Create_From_Line(steelLine), clip))
            Return
        End If
        Dim nativePolyline = TryCast(item, cSTR_DrawingPolyline)
        If nativePolyline IsNot Nothing Then
            result.AddRange(clsRCB_RebarPolyline.Clip(nativePolyline, clip))
            Return
        End If
        Dim bounds = item.Get_Bounds()
        Dim captured As DrawingGroup = Nothing
        If TypeOf item Is cSTR_DrawingText Then
            captured = Clip_Drawing_Ex_Capture(item)
            bounds = captured.Bounds
        End If
        If Not clip.IntersectsWith(bounds) Then Return
        If clip.Contains(bounds) AndAlso Not TypeOf item Is cSTR_DrawingBlock Then
            result.Add(item)
            Return
        End If
        Dim line = TryCast(item, cSTR_DrawingLine)
        If line IsNot Nothing Then
            Clip_Drawing_Ex_Line(line, clip, result)
            Return
        End If
        If captured Is Nothing Then captured = Clip_Drawing_Ex_Capture(item)
        If captured.Children.Count = 0 Then Throw New InvalidOperationException("Renderer chưa cung cấp hình học rời cho " & item.type.ToString() & ".")
        Clip_Drawing_Ex_Vector(captured, Matrix.Identity, New RectangleGeometry(clip), 1, item, result)
    End Sub

    ''' <summary>Cắt đoạn thẳng bằng giao khoảng tham số với bốn cạnh, không nối thêm nét ở mặt cắt.</summary>
    Private Shared Sub Clip_Drawing_Ex_Line(line As cSTR_DrawingLine, clip As Rect, result As KCS_DrawingObjectData)
        Dim x = CDbl(line.start_point.X)
        Dim y = CDbl(line.start_point.Y)
        Dim dx = CDbl(line.end_point.X) - x
        Dim dy = CDbl(line.end_point.Y) - y
        Dim first As Double = 0
        Dim last As Double = 1
        Dim origins = {x, y}
        Dim deltas = {dx, dy}
        Dim minima = {clip.Left, clip.Top}
        Dim maxima = {clip.Right, clip.Bottom}
        For axis As Integer = 0 To 1
            If Math.Abs(deltas(axis)) < 0.000000001 Then
                If origins(axis) < minima(axis) OrElse origins(axis) > maxima(axis) Then Return
            Else
                Dim a = (minima(axis) - origins(axis)) / deltas(axis)
                Dim b = (maxima(axis) - origins(axis)) / deltas(axis)
                first = Math.Max(first, Math.Min(a, b))
                last = Math.Min(last, Math.Max(a, b))
                If last <= first Then Return
            End If
        Next
        If Math.Abs(dx) + Math.Abs(dy) < 0.000000001 Then Return
        line.start_point = New cSTR_Point(x + first * dx, y + first * dy)
        line.end_point = New cSTR_Point(x + last * dx, y + last * dy)
        result.Add(line)
    End Sub

    ''' <summary>Lấy đúng nét và glyph của renderer DrawingVisual hiện có trong hệ tọa độ mô hình, không áp transform viewport.</summary>
    Private Function Clip_Drawing_Ex_Capture(item As cSTR_DrawingObject) As DrawingGroup
        Dim polyline = TryCast(item, cSTR_DrawingPolyline)
        If polyline IsNot Nothing AndAlso polyline.bulges IsNot Nothing AndAlso polyline.bulges.Any(Function(value) Math.Abs(value) > 0.000000000001) Then
            item = clsRCB_RebarPolyline.Create_Preview(polyline)
        End If
        Dim group As New DrawingGroup()
        Using context = group.Open()
            Dim block = TryCast(item, cSTR_DrawingBlock)
            Dim symbol = clsRCB_Elevation.Create_Block_Preview(block)
            If symbol Is Nothing Then
                DrawObjects(context, New cSTR_DrawingObject() {item})
            Else
                DrawObjects(context, symbol)
            End If
        End Using
        Return group
    End Function

    ''' <summary>Lấy footprint nét/glyph thật bằng renderer hiện có để kiểm tra bố trí; không tạo hoặc thay đối tượng xuất DWG.</summary>
    Friend Function Capture_Footprint(item As cSTR_DrawingObject) As Geometry
        Dim result As New GeometryGroup With {.FillRule = FillRule.Nonzero}
        Capture_Footprint_Ex_Collect(Clip_Drawing_Ex_Capture(item), Matrix.Identity, result)
        Return result
    End Function

    ''' <summary>Dùng lại footprint thật khi đầu vào hình học/nét/chữ giữ nguyên; metadata không được renderer đọc không làm mất hit. Kiểu ngoài danh sách chuẩn vẫn khóa toàn bộ dữ liệu.</summary>
    Friend Function Capture_Layout_Footprint(item As cSTR_DrawingObject) As Geometry
        Dim key = Capture_Layout_Footprint_Ex_Get_Key(item)
        Dim footprint As Geometry = Nothing
        If _layoutFootprints.TryGetValue(key, footprint) Then
            Using clsRCB_DesignerPerformance.Measure_Step("Cache.LayoutFootprintHit")
                Return footprint
            End Using
        End If
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Layout.FootprintMiss")
            footprint = Capture_Footprint(item)
            footprint.Freeze()
            _layoutFootprints.Add(key, footprint)
        End Using
        Return footprint
    End Function

    ''' <summary>Trả bounds WPF thật theo mm mô hình; chỉ memo Geometry bất biến, Geometry còn mutable luôn đo lại để không giữ khung cũ sau dịch/sửa nét.</summary>
    Friend Function Capture_Layout_Bounds(footprint As Geometry) As Rect
        If Not footprint.IsFrozen Then Return footprint.Bounds
        Dim bounds As Rect
        If Not _layoutBounds.TryGetValue(footprint, bounds) Then
            bounds = footprint.Bounds
            _layoutBounds.Add(footprint, bounds)
        End If
        Return bounds
    End Function

    ''' <summary>Kiểm tra giao hình bằng đúng FillContainsWithDetail và thứ tự hai đầu vào; chỉ dùng lại khi cả hai Geometry đã Freeze. Không memo lỗi, metadata hoặc ngoại lệ tiếp xúc giữa các DIM.</summary>
    Friend Function Check_Layout_Intersection(first As Geometry, other As Geometry) As Boolean
        If Not first.IsFrozen OrElse Not other.IsFrozen Then
            Return first.FillContainsWithDetail(other) <> IntersectionDetail.Empty
        End If
        Dim key = Tuple.Create(first, other)
        Dim intersects As Boolean
        If _layoutIntersections.TryGetValue(key, intersects) Then Return intersects
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Layout.IntersectionMiss")
            intersects = first.FillContainsWithDetail(other) <> IntersectionDetail.Empty
        End Using
        _layoutIntersections.Add(key, intersects)
        Return intersects
    End Function

    ''' <summary>Khóa giá trị các dữ liệu DrawObjects/GetCachedPen/Draw_Text đọc cho Line/Text/Circle/Polyline chuẩn; dùng lại khóa glyph, giữ màu/tô/nét, không dùng ID/XData làm hình học. Polyline và kiểu con/tổng hợp giữ JSON của dữ liệu tương ứng.</summary>
    Private Shared Function Capture_Layout_Footprint_Ex_Get_Key(item As cSTR_DrawingObject) As Object
        Dim shape As Object
        If item.GetType() Is GetType(cSTR_DrawingLine) Then
            Dim line = DirectCast(item, cSTR_DrawingLine)
            If line.start_point Is Nothing OrElse line.end_point Is Nothing Then Return Newtonsoft.Json.JsonConvert.SerializeObject(item)
            shape = Tuple.Create(Tuple.Create(line.start_point.X, line.start_point.Y, line.start_point.Z),
                Tuple.Create(line.end_point.X, line.end_point.Y, line.end_point.Z))
        ElseIf item.GetType() Is GetType(cSTR_DrawingText) Then
            Dim text = DirectCast(item, cSTR_DrawingText)
            If text.insertPoint Is Nothing Then Return Newtonsoft.Json.JsonConvert.SerializeObject(item)
            shape = clsRCB_TextMeasure.Get_Bounds_Ex_Get_Key(text)
        ElseIf item.GetType() Is GetType(cSTR_DrawingCircle) Then
            Dim circle = DirectCast(item, cSTR_DrawingCircle)
            If circle.center_point Is Nothing Then Return Newtonsoft.Json.JsonConvert.SerializeObject(item)
            Dim center = Tuple.Create(circle.center_point.X, circle.center_point.Y, circle.center_point.Z)
            shape = Tuple.Create(center, circle.radius, circle.fill_brush, circle.fill_brush_byInput, circle.opacity)
        ElseIf item.GetType() Is GetType(cSTR_DrawingPolyline) Then
            Dim polyline = DirectCast(item, cSTR_DrawingPolyline)
            shape = Newtonsoft.Json.JsonConvert.SerializeObject(New Object() {polyline.points, polyline.bulges, polyline.is_closed, polyline.width_cad})
        Else
            Return item.GetType().FullName & ":" & Newtonsoft.Json.JsonConvert.SerializeObject(item)
        End If
        Dim appearance = Tuple.Create(item.type, item.layer, item.stroke_color, item.stroke_color_byInput,
            item.line_type, item.line_thickness, item.display_stroke_multiplier)
        Return Tuple.Create(item.GetType(), appearance, shape)
    End Function

    ''' <summary>Đọc đúng bề dày nét mô hình từ pen của renderer, gồm layer và hệ số nét; phục vụ khe hở thật ở đuôi trục.</summary>
    Friend Function Get_Stroke_Thickness(item As cSTR_DrawingObject, scale As Integer) As Double
        Dim pen = GetCachedPen(item, scale)
        If pen Is Nothing Then Return 0
        Return pen.Thickness
    End Function

    ''' <summary>Tích lũy transform của cây Drawing; lấy cả vùng tô, nét có bề dày và hình học glyph mà không viết lại renderer.</summary>
    Private Shared Sub Capture_Footprint_Ex_Collect(drawing As Drawing, parent As Matrix, result As GeometryGroup)
        Dim group = TryCast(drawing, DrawingGroup)
        If group IsNot Nothing Then
            Dim transform = Matrix.Identity
            If group.Transform IsNot Nothing Then transform = group.Transform.Value
            transform.Append(parent)
            For Each child In group.Children
                Capture_Footprint_Ex_Collect(child, transform, result)
            Next
            Return
        End If
        Dim geometries As New List(Of Geometry)()
        Dim shape = TryCast(drawing, GeometryDrawing)
        If shape IsNot Nothing Then
            If shape.Brush IsNot Nothing Then geometries.Add(shape.Geometry.Clone())
            If shape.Pen IsNot Nothing Then geometries.Add(shape.Geometry.GetWidenedPathGeometry(shape.Pen))
        End If
        Dim glyph = TryCast(drawing, GlyphRunDrawing)
        If glyph IsNot Nothing Then geometries.Add(glyph.GlyphRun.BuildGeometry())
        For Each geometry In geometries
            Dim transform = Matrix.Identity
            If geometry.Transform IsNot Nothing Then transform = geometry.Transform.Value
            transform.Append(parent)
            geometry.Transform = New MatrixTransform(transform)
            result.Children.Add(geometry)
        Next
    End Sub

    ''' <summary>Duyệt cây nét/glyph đã render, tích lũy transform và clip; xuất các vùng tô rời, kể cả phần chữ hoặc đường cong giao biên.</summary>
    Private Shared Sub Clip_Drawing_Ex_Vector(drawing As Drawing, parent As Matrix, clip As Geometry, opacity As Double, source As cSTR_DrawingObject, result As KCS_DrawingObjectData)
        Dim group = TryCast(drawing, DrawingGroup)
        If group IsNot Nothing Then
            Dim transform = Matrix.Identity
            If group.Transform IsNot Nothing Then transform = group.Transform.Value
            transform.Append(parent)
            Dim localClip = clip
            If group.ClipGeometry IsNot Nothing Then
                Dim boundary = group.ClipGeometry.Clone()
                Dim boundaryTransform = Matrix.Identity
                If boundary.Transform IsNot Nothing Then boundaryTransform = boundary.Transform.Value
                boundaryTransform.Append(transform)
                boundary.Transform = New MatrixTransform(boundaryTransform)
                localClip = Geometry.Combine(clip, boundary, GeometryCombineMode.Intersect, Nothing)
            End If
            For Each child In group.Children
                Clip_Drawing_Ex_Vector(child, transform, localClip, opacity * group.Opacity, source, result)
            Next
            Return
        End If
        Dim shape = TryCast(drawing, GeometryDrawing)
        If shape IsNot Nothing Then
            If shape.Brush IsNot Nothing Then Clip_Drawing_Ex_Fill(shape.Geometry, shape.Brush, parent, clip, opacity, source, result)
            If shape.Pen IsNot Nothing Then
                Dim outline = shape.Geometry.GetWidenedPathGeometry(shape.Pen, FlattenTolerance, ToleranceType.Absolute)
                Clip_Drawing_Ex_Fill(outline, shape.Pen.Brush, parent, clip, opacity, source, result)
            End If
            Return
        End If
        Dim glyph = TryCast(drawing, GlyphRunDrawing)
        If glyph IsNot Nothing Then
            Clip_Drawing_Ex_Fill(glyph.GlyphRun.BuildGeometry(), glyph.ForegroundBrush, parent, clip, opacity, source, result)
            Return
        End If
        Throw New InvalidOperationException("Không thể chuyển thành primitive CAD: " & drawing.GetType().Name)
    End Sub

    ''' <summary>Giao vùng tô với lát cắt rồi tách contour ngoài/lỗ; giữ các đảo rời và lỗ chữ, không đóng mặt cắt bằng nét in.</summary>
    Private Shared Sub Clip_Drawing_Ex_Fill(geometry As Geometry, brush As Brush, parent As Matrix, clip As Geometry, opacity As Double, source As cSTR_DrawingObject, result As KCS_DrawingObjectData)
        Dim solid = TryCast(brush, SolidColorBrush)
        If solid Is Nothing Then Throw New InvalidOperationException("Chỉ hỗ trợ vùng tô màu đơn khi cắt primitive.")
        If opacity * solid.Opacity * solid.Color.ScA <= 0 Then Return
        Dim moved = geometry.Clone()
        Dim transform = Matrix.Identity
        If moved.Transform IsNot Nothing Then transform = moved.Transform.Value
        transform.Append(parent)
        moved.Transform = New MatrixTransform(transform)
        Dim intersection = Geometry.Combine(moved, clip, GeometryCombineMode.Intersect, Nothing, FlattenTolerance, ToleranceType.Absolute)
        Dim flattened = intersection.GetFlattenedPathGeometry(FlattenTolerance, ToleranceType.Absolute)
        Dim contours As New List(Of List(Of cSTR_Point))()
        Dim regions As New List(Of PathGeometry)()
        For Each figure In flattened.Figures
            Dim points As New List(Of cSTR_Point) From {New cSTR_Point(figure.StartPoint.X, figure.StartPoint.Y)}
            For Each segment In figure.Segments
                Dim poly = TryCast(segment, PolyLineSegment)
                If poly IsNot Nothing Then
                    For Each point In poly.Points
                        points.Add(New cSTR_Point(point.X, point.Y))
                    Next
                Else
                    Dim line = TryCast(segment, LineSegment)
                    If line Is Nothing Then Throw New InvalidOperationException("Contour chưa được làm phẳng.")
                    points.Add(New cSTR_Point(line.Point.X, line.Point.Y))
                End If
            Next
            If points.Count < 3 Then Continue For
            Dim region As New PathGeometry(New PathFigure() {figure.Clone()})
            If region.GetArea() < 0.00000001 Then Continue For
            contours.Add(points)
            regions.Add(region)
        Next
        Dim parents As New List(Of Integer)()
        Dim depths As New List(Of Integer)()
        For index As Integer = 0 To contours.Count - 1
            Dim sample As New Point(CDbl(contours(index)(0).X), CDbl(contours(index)(0).Y))
            Dim container As Integer = -1
            Dim area = Double.PositiveInfinity
            Dim depth As Integer = 0
            For other As Integer = 0 To contours.Count - 1
                If other = index Then Continue For
                If regions(other).GetArea() <= regions(index).GetArea() Then Continue For
                If Not regions(other).FillContains(sample) Then Continue For
                depth += 1
                If regions(other).GetArea() < area Then
                    area = regions(other).GetArea()
                    container = other
                End If
            Next
            parents.Add(container)
            depths.Add(depth)
        Next
        For index As Integer = 0 To contours.Count - 1
            If depths(index) Mod 2 <> 0 Then Continue For
            Dim polygon As New cSTR_DrawingPolygon With {.points = contours(index), .suppress_stroke = True, .fill_brush = ENUM_Color.byInput, .fill_brush_byInput = solid.Color, .opacity = opacity * solid.Opacity, .layer = source.layer, .layer_cad = source.layer_cad, .xdata = source.xdata, .indentify_data = source.indentify_data, .order_id = source.order_id}
            For hole As Integer = 0 To contours.Count - 1
                If parents(hole) = index AndAlso depths(hole) Mod 2 = 1 Then polygon.inner_loops.Add(contours(hole))
            Next
            result.Add(polygon)
        Next
    End Sub
End Class
