Imports System.Globalization
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Public Class clsRCB_GeometrySelection
    ''' <summary>Định danh viền chọn để Designer giữ độ dày theo màn hình khi zoom.</summary>
    Friend Const SelectionOutlineTag As String = "RCB_SELECTED_GEOMETRY_OUTLINE"
    Private Const StirrupPickPriority As Integer = 2500000

    ''' <summary>Gắn định danh chọn theo nhịp sở hữu cho nét đai trên bản sao tương tác của Designer.</summary>
    Friend Shared Function Set_Stirrup_Pick_Target(item As cSTR_DrawingObject, spans As List(Of cSTR_RCB_BEAM)) As Boolean
        If Not TypeOf item Is cSTR_DrawingLine Then Return False
        If item.layer <> ENUM_DrawingObjectLayer.STIRRUP AndAlso item.layer <> ENUM_DrawingObjectLayer.STEEL Then Return False
        Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
        Dim detail As String = Nothing
        clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail)
        If String.IsNullOrEmpty(detail) Then Return False

        Dim spanIndex As Integer
        If item.layer = ENUM_DrawingObjectLayer.STIRRUP AndAlso detail.StartsWith("STIRRUP_", StringComparison.Ordinal) Then
            Dim parts = detail.Split("_"c)
            Dim spanId As Integer
            If parts.Length <> 3 OrElse Not Integer.TryParse(parts(1), NumberStyles.Integer, CultureInfo.InvariantCulture, spanId) Then Return False
            spanIndex = spans.FindIndex(Function(span) span.id = spanId)
        ElseIf item.layer = ENUM_DrawingObjectLayer.STIRRUP AndAlso detail.StartsWith("RCB_SUBPOINT_STIRRUP_", StringComparison.Ordinal) Then
            Dim parts = detail.Split("_"c)
            If parts.Length <> 5 OrElse Not Integer.TryParse(parts(3), NumberStyles.Integer, CultureInfo.InvariantCulture, spanIndex) Then Return False
        ElseIf item.layer = ENUM_DrawingObjectLayer.STEEL AndAlso spans.Count = 1 AndAlso detail.StartsWith("RCB_SIMPLE_STIRRUP_", StringComparison.Ordinal) Then
            Dim lineIndex As Integer
            If Not Integer.TryParse(detail.Substring("RCB_SIMPLE_STIRRUP_".Length), NumberStyles.None, CultureInfo.InvariantCulture, lineIndex) Then Return False
            spanIndex = 0
        Else
            Return False
        End If
        If spanIndex < 0 OrElse spanIndex >= spans.Count Then Return False

        item.indentify_data = New cSTR_DrawingObject_IndentifyData With {
            .object_type = ENUM_ElementType.Beam,
            .object_id = spanIndex + 1,
            .object_part_id = spanIndex,
            .order_id = StirrupPickPriority
        }
        item.is_ForSelectObject = True
        Return True
    End Function

    ''' <summary>Phân biệt nét đai với vùng bê tông của cùng nhịp trong kết quả pick.</summary>
    Friend Shared Function Is_Stirrup_Pick(identity As cSTR_DrawingObject_IndentifyData) As Boolean
        Return identity IsNot Nothing AndAlso identity.object_type = ENUM_ElementType.Beam AndAlso identity.order_id = StirrupPickPriority
    End Function

    ''' <summary>
    ''' Tạo danh sách vùng gối và nhịp có thể chọn từ các đa giác đã dựng, giữ chỉ số để ánh xạ về mô hình.
    ''' </summary>
    Public Shared Function CreateTargets(supportRegions As List(Of List(Of cSTR_Point)), beamRegions As List(Of List(Of cSTR_Point))) As List(Of cSTR_RCB_GeometryTarget)
        Dim targets As New List(Of cSTR_RCB_GeometryTarget)()
        AddTargets(targets, supportRegions, ENUM_RCB_GeometryTarget.Support)
        AddTargets(targets, beamRegions, ENUM_RCB_GeometryTarget.Beam)
        Return targets
    End Function

    ''' <summary>
    ''' Tạo vùng pick nhịp/gối và vẽ viền riêng trên hình bê tông của đối tượng đang chọn. Các đối tượng này chỉ dùng trong preview.
    ''' </summary>
    ''' <param name="fillSelected">True thì phủ mờ nền DeepSkyBlue lên vùng nhịp/gối đang chọn; nét phủ không in và không xuất CAD.</param>
    Public Shared Function CreateSelectionDrawing(targets As List(Of cSTR_RCB_GeometryTarget), selectedTarget As Nullable(Of ENUM_RCB_GeometryTarget), selectedIndex As Integer, Optional fillSelected As Boolean = False) As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        For Each target In targets
            Dim selected As Boolean = selectedTarget.HasValue AndAlso selectedTarget.Value = target.Target AndAlso selectedIndex = target.Index
            Dim polygon As New cSTR_DrawingPolygon()
            polygon.points = CopyPoints(target.Points)
            If selected AndAlso fillSelected Then
                polygon.fill_brush = ENUM_Color.byInput
                polygon.fill_brush_byInput = Colors.DeepSkyBlue
            Else
                polygon.fill_brush = ENUM_Color.None
            End If
            polygon.stroke_color = ENUM_Color.None
            polygon.suppress_stroke = True
            polygon.opacity = 0.22
            polygon.layer = ENUM_DrawingObjectLayer.KHONG_IN
            polygon.is_NotForCAD = True
            polygon.is_ForSelectObject = True
            polygon.order_id = -100
            polygon.xdata = "RCB_GEOMETRY_" & target.Target.ToString() & "_" & target.Index.ToString()
            polygon.indentify_data = New cSTR_DrawingObject_IndentifyData()
            polygon.indentify_data.object_type = GetObjectType(target.Target)
            polygon.indentify_data.object_id = target.Index + 1
            polygon.indentify_data.object_part_id = target.Index
            polygon.indentify_data.order_id = GetPriority(target.Target)
            drawing.Add(polygon)
            If selected Then
                Dim outline = drawing.Add_Polyline(CopyPoints(target.Points), ENUM_DrawingObjectLayer.KHONG_IN, SelectionOutlineTag, is_closed:=True)
                outline.stroke_color = ENUM_Color.byInput
                outline.stroke_color_byInput = Colors.DeepSkyBlue
                outline.line_type = ENUM_LineType.Continuous
                outline.display_stroke_multiplier = 2D
                outline.order_id = 99
                outline.is_NotForCAD = True
            End If
        Next
        Return drawing
    End Function

    ''' <summary>
    ''' Tìm vùng hình học khớp loại, độ ưu tiên và mã chọn của đối tượng người dùng vừa pick.
    ''' </summary>
    Public Shared Function TryGetTarget(targets As List(Of cSTR_RCB_GeometryTarget), identity As cSTR_DrawingObject_IndentifyData, ByRef result As cSTR_RCB_GeometryTarget) As Boolean
        result = Nothing
        If identity Is Nothing Then
            Return False
        End If
        For Each target In targets
            If identity.object_type <> GetObjectType(target.Target) Then
                Continue For
            End If
            If identity.order_id <> GetPriority(target.Target) Then
                Continue For
            End If
            If CStr(identity.object_id) = (target.Index + 1).ToString() AndAlso CStr(identity.object_part_id) = target.Index.ToString() Then
                result = target
                Return True
            End If
        Next
        Return False
    End Function

#Region "Helper"
    ''' <summary>
    ''' Thêm vùng gối hoặc nhịp có đủ điểm tạo đa giác vào danh sách chọn và sao chép tọa độ để tránh dùng chung điểm nguồn.
    ''' </summary>
    Private Shared Sub AddTargets(targets As List(Of cSTR_RCB_GeometryTarget), regions As List(Of List(Of cSTR_Point)), kind As ENUM_RCB_GeometryTarget)
        If regions Is Nothing Then
            Return
        End If
        For index As Integer = 0 To regions.Count - 1
            If regions(index) Is Nothing OrElse regions(index).Count < 3 Then
                Continue For
            End If
            Dim target As New cSTR_RCB_GeometryTarget()
            target.Target = kind
            target.Index = index
            target.Points = CopyPoints(regions(index))
            targets.Add(target)
        Next
    End Sub

    ''' <summary>
    ''' Sao chép độc lập các tọa độ của đa giác để thao tác với hình chọn không làm thay đổi vùng dầm hoặc gối gốc.
    ''' </summary>
    Private Shared Function CopyPoints(points As List(Of cSTR_Point)) As List(Of cSTR_Point)
        Return points.Select(Function(point) New cSTR_Point(point.X, point.Y)).ToList()
    End Function

    ''' <summary>
    ''' Ánh xạ loại vùng chọn gối hoặc dầm sang loại phần tử dùng trong dữ liệu nhận diện DrawingVisual.
    ''' </summary>
    Private Shared Function GetObjectType(target As ENUM_RCB_GeometryTarget) As ENUM_ElementType
        If target = ENUM_RCB_GeometryTarget.Support Then
            Return ENUM_ElementType.Column
        End If
        Return ENUM_ElementType.Beam
    End Function

    ''' <summary>
    ''' Trả mức ưu tiên pick cao hơn cho gối để vùng gối được nhận diện trước khi chồng lên vùng dầm.
    ''' </summary>
    Private Shared Function GetPriority(target As ENUM_RCB_GeometryTarget) As Integer
        If target = ENUM_RCB_GeometryTarget.Support Then
            Return 2000000
        End If
        Return 500000
    End Function
#End Region
End Class
