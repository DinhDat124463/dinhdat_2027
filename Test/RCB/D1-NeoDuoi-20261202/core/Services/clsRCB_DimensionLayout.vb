Imports System.Windows
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE

''' <summary>Tách điểm đo DIM ngang khỏi vị trí hàng DIM; bố trí lại hàng và ghi chú mà không kéo điểm đo rời hình học.</summary>
Public NotInheritable Class clsRCB_DimensionLayout
    Private Const Detached_End_Extension_On_Paper As Decimal = 0.5D

    ''' <summary>Ghi DIMTXT theo mm giấy ngay trên DIM để xuất CAD dùng đúng chiều cao chữ của khung.</summary>
    Friend Shared Sub Set_Framed_Text_Height(drawing As KCS_DrawingObjectData)
        For Each dimension In drawing.OfType(Of cSTR_DrawingDIM)()
            dimension.dim_text_height = CDbl(clsRCB_RenderContext.Framed_Note_Height_On_Paper)
        Next
    End Sub

    ''' <summary>Lấy cao độ đường DIM ngang theo mm mô hình, giữ quy ước dấu dim_side của contract chung.</summary>
    Public Shared Function Get_Line_Y(dimension As cSTR_DrawingDIM) As Double
        Return dimension.y1 + dimension.dim_foot * CInt(dimension.dim_side)
    End Function

    ''' <summary>Đặt hai điểm đo ngang lên cùng cao độ gốc thực, giữ X, giá trị hiển thị, style và cao độ hàng DIM đã nhận.</summary>
    Public Shared Sub Set_Origin_Y(dimension As cSTR_DrawingDIM, originY As Double)
        If Math.Abs(dimension.y1 - dimension.y2) > 0.001 Then Throw New InvalidOperationException("Chỉ đặt lại gốc đo của DIM ngang.")
        Dim lineY = Get_Line_Y(dimension)
        dimension.y1 = originY
        dimension.y2 = originY
        Set_Line_Y(dimension, lineY)
    End Sub

    ''' <summary>Đặt đầu đường gióng DIM ngang thấp hơn mép cắt gối/dầm 4 lần tỷ lệ riêng của DIM theo RCB_NET; giữ X, giá trị đo, style và hàng DIM đã nhận. Đơn vị mm mô hình.</summary>
    Public Shared Sub Set_Lower_Origin(dimension As cSTR_DrawingDIM, cutBottomY As Double)
        Set_Origin_Y(dimension, Get_Lower_Origin_Y(cutBottomY, dimension.dim_scale))
    End Sub

    ''' <summary>Tính cao độ đầu gióng theo đáy hình và khe bốn lần tỷ lệ, đơn vị mm mô hình.</summary>
    Friend Shared Function Get_Lower_Origin_Y(cutBottomY As Double, scale As Integer) As Double
        Return cutBottomY - 4D * Math.Max(1, scale)
    End Function

    ''' <summary>Dời hàng DIM và ghi chú sở hữu theo mm; đổi khoảng chân/phía đặt khi qua gốc, không dịch điểm đo hoặc chuỗi giá trị.</summary>
    Public Shared Sub Move_Rows(drawing As KCS_DrawingObjectData, offsetY As Double)
        Dim annotations As New KCS_DrawingObjectData()
        For Each item In drawing
            Dim dimension = TryCast(item, cSTR_DrawingDIM)
            If dimension IsNot Nothing Then
                If Math.Abs(dimension.y1 - dimension.y2) > 0.001 Then Throw New InvalidOperationException("Chỉ bố trí riêng hàng DIM ngang.")
                Set_Line_Y(dimension, Get_Line_Y(dimension) + offsetY)
            Else
                annotations.Add(item)
            End If
        Next
        clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(annotations, New cSTR_Point(0, CDec(offsetY)))
    End Sub

    ''' <summary>Đo phần hàng DIM cần dịch bằng renderer thật, gồm chữ/dấu đầu/đường đo và ghi chú; không dùng chiều dài chân gióng để đẩy hàng.</summary>
    Public Shared Function Get_Row_Bounds(drawing As KCS_DrawingObjectData) As Rect
        Return Get_Row_Bounds_Ex_With_Renderer(drawing, Nothing)
    End Function

    ''' <summary>Đo đúng phần hàng DIM như API công khai, nhận renderer hiện có để giữ cache footprint/bounds trong lượt giải; không đổi điểm đo hoặc style.</summary>
    Friend Shared Function Get_Row_Bounds_Ex_With_Renderer(drawing As KCS_DrawingObjectData, renderer As clsRCB_PrimitiveClip) As Rect
        Dim row As New KCS_DrawingObjectData()
        Dim scale As Integer = 1
        For Each item In drawing
            Dim dimension = TryCast(item, cSTR_DrawingDIM)
            If dimension Is Nothing Then
                row.Add(item)
                Continue For
            End If
            scale = Math.Max(1, dimension.dim_scale)
            For Each child In Create_Preview(dimension)
                If Not Get_Row_Bounds_Ex_Is_Witness(dimension, child) Then row.Add(child)
            Next
        Next
        If renderer Is Nothing Then renderer = New clsRCB_PrimitiveClip(scale)
        Return clsRCB_DetachedBars.Get_Render_Bounds(row, renderer)
    End Function

    ''' <summary>Đổi cao độ hàng thành chiều đặt và khoảng cách không âm theo contract renderer; không đổi điểm đo, giá trị hoặc kiểu DIM. Khoảng âm làm đường gióng của renderer đi ngược nên phải đảo phía đặt.</summary>
    Public Shared Sub Set_Line_Y(dimension As cSTR_DrawingDIM, lineY As Double)
        If Math.Abs(dimension.y1 - dimension.y2) > 0.001D Then Throw New InvalidOperationException("Chỉ căn hàng cho DIM ngang.")
        Dim side = CInt(dimension.dim_side)
        If side = 0 Then Throw New InvalidOperationException("DIM ngang thiếu phía đặt hàng.")
        Dim distance As Double = (lineY - dimension.y1) / side
        If distance < 0D Then
            dimension.dim_side = CType(-side, ENUM_SideValue)
            distance = -distance
        End If
        dimension.dim_foot = distance
    End Sub

    ''' <summary>Giữ DIM đo thật và xếp lệch cao độ khi bao chữ của các khoảng ngắn giao nhau.</summary>
    Friend Shared Sub Place_Short_Labels(candidates As List(Of cSTR_DrawingDIM), row As List(Of cSTR_DrawingDIM), direction As Integer)
        If candidates.Count = 0 Then Return
        Dim scale = Math.Max(1, candidates(0).dim_scale)
        Dim renderer As New clsRCB_PrimitiveClip(scale)
        Dim glyphs As New Dictionary(Of cSTR_DrawingDIM, Rect)()
        For Each dimension In row
            Dim label = Create_Preview(dimension).OfType(Of cSTR_DrawingText)().Single()
            Dim bounds = renderer.Capture_Layout_Footprint(label).Bounds
            If bounds.IsEmpty Then Continue For
            bounds.Inflate(scale / 4D, scale / 4D)
            glyphs.Add(dimension, bounds)
        Next

        Dim shortDimensions = candidates.Where(Function(dimension) glyphs.ContainsKey(dimension) AndAlso
            glyphs(dimension).Width > Math.Abs(dimension.x2 - dimension.x1)).OrderBy(Function(dimension) dimension.x1).ToList()
        Dim moving As New HashSet(Of cSTR_DrawingDIM)(shortDimensions)
        Dim occupied = glyphs.Where(Function(entry) Not moving.Contains(entry.Key)).Select(Function(entry) entry.Value).ToList()
        For Each dimension In shortDimensions
            Dim bounds = glyphs(dimension)
            Dim stepY As Double = bounds.Height + scale / 2D
            Dim offsetY As Double = 0D
            While occupied.Any(Function(other) other.IntersectsWith(bounds))
                bounds.Offset(0D, direction * stepY)
                offsetY += direction * stepY
            End While
            Set_Line_Y(dimension, Get_Line_Y(dimension) + offsetY)
            occupied.Add(bounds)
        Next
    End Sub

    ''' <summary>Dùng renderer DIM chung để đặt chữ ngang, thu gọn nét và đặt chữ móc phía ngoài cho thép tách rời.</summary>
    Public Shared Function Create_Preview(dimension As cSTR_DrawingDIM) As KCS_DrawingObjectData
        Dim preview = kcs_drawingvisual.clsFunc_Render.Render_Unit_Dimention(dimension)
        Dim scale As Integer = dimension.dim_scale
        If scale <= 0 Then scale = Math.Max(1, kcs_common.clsSYS_TYPE.SYS_DrawScale)
        If dimension.dim_text_height > 0 Then
            For Each label In preview.OfType(Of cSTR_DrawingText)()
                label.height = dimension.dim_text_height * scale
            Next
        End If
        If Not Is_Detached(dimension) Then Return preview
        Create_Preview_Ex_Compact_Detached_Lines(dimension, preview, scale)
        If dimension.type = ENUM_DrawingObjectType.Dimension_Y Then
            Create_Preview_Ex_Place_Detached_Hook_Label(dimension, preview, scale)
        End If
        Return preview
    End Function

    ''' <summary>Giữ hình dấu đầu và hướng nét gióng, thu gọn dấu và phần vượt để đọc được đoạn đo ngắn.</summary>
    Private Shared Sub Create_Preview_Ex_Compact_Detached_Lines(dimension As cSTR_DrawingDIM, preview As KCS_DrawingObjectData, scale As Integer)
        Dim gap As Decimal = Get_Witness_Gap(dimension)
        Dim extension As Decimal = Detached_End_Extension_On_Paper * scale
        For Each line In preview.OfType(Of cSTR_DrawingLine)()
            If line.layer = ENUM_DrawingObjectLayer.DIM_STICK Then
                Dim length = kcs_common.clsFunc_Math.Return_Khoang_Cach(line.start_point, line.end_point)
                If length <= 2D * extension Then Continue For
                Dim midpoint = kcs_common.clsFunc_Math.Return_Point_In_Line(line.start_point, line.end_point, length / 2D)
                line.start_point = kcs_common.clsFunc_Math.Return_Point_In_Line(midpoint, line.start_point, extension)
                line.end_point = kcs_common.clsFunc_Math.Return_Point_In_Line(midpoint, line.end_point, extension)
            ElseIf Get_Row_Bounds_Ex_Is_Witness(dimension, line) Then
                Dim length = kcs_common.clsFunc_Math.Return_Khoang_Cach(line.start_point, line.end_point)
                Dim compactLength = CDec(dimension.dim_foot) + extension
                If length > compactLength Then line.end_point = kcs_common.clsFunc_Math.Return_Point_In_Line(line.start_point, line.end_point, compactLength)
                If gap > 0D AndAlso length > gap Then line.start_point = kcs_common.clsFunc_Math.Return_Point_In_Line(line.start_point, line.end_point, gap)
            End If
        Next
    End Sub

    ''' <summary>Đặt chữ DIM đứng phía ngoài móc của thép tách rời.</summary>
    Private Shared Sub Create_Preview_Ex_Place_Detached_Hook_Label(dimension As cSTR_DrawingDIM, preview As KCS_DrawingObjectData, scale As Integer)
        Dim label = preview.OfType(Of cSTR_DrawingText)().Single()
        Dim renderer As New clsRCB_PrimitiveClip(scale)
        Dim labelBounds = renderer.Capture_Footprint(label).Bounds
        If labelBounds.IsEmpty Then Return
        Dim textGap As Decimal = scale / 2D
        Dim lineX As Decimal = CDec(dimension.x1 - dimension.dim_foot * CInt(dimension.dim_side))
        If dimension.dim_side = ENUM_SideValue.TopLeft Then
            label.insertPoint.X += lineX - textGap - CDec(labelBounds.Right)
        Else
            label.insertPoint.X += lineX + textGap - CDec(labelBounds.Left)
        End If
    End Sub

    ''' <summary>Khe đầu gióng cục bộ 0,5 mm giấy, giới hạn bởi nửa chân DIM để luôn còn nét.</summary>
    Friend Shared Function Get_Witness_Gap(dimension As cSTR_DrawingDIM) As Decimal
        Return Math.Min(Math.Max(1, dimension.dim_scale) / 2D, CDec(dimension.dim_foot) / 2D)
    End Function

    ''' <summary>Nhận đúng định danh DIM thép tách rời ở nguồn hoặc sau tiền tố ghép tầng; không đổi XData và không nhận nhầm DIM bê tông/mặt cắt.</summary>
    Friend Shared Function Is_Detached(dimension As cSTR_DrawingDIM) As Boolean
        If String.IsNullOrEmpty(dimension.xdata) Then Return False
        Return dimension.xdata.StartsWith("RCB_DETACHED_", StringComparison.Ordinal) OrElse dimension.xdata.IndexOf("|RCB_DETACHED_", StringComparison.Ordinal) >= 0
    End Function

    ''' <summary>Nhận nét gióng ở điểm đo, kể cả sau khi chừa khe; loại khỏi bounds riêng của đường DIM và chữ.</summary>
    Private Shared Function Get_Row_Bounds_Ex_Is_Witness(dimension As cSTR_DrawingDIM, item As cSTR_DrawingObject) As Boolean
        Dim line = TryCast(item, cSTR_DrawingLine)
        If line Is Nothing OrElse line.layer <> ENUM_DrawingObjectLayer.DIM Then Return False
        If dimension.type = ENUM_DrawingObjectType.Dimension_Y AndAlso Is_Detached(dimension) Then
            If Math.Abs(line.start_point.Y - line.end_point.Y) > 0.001D Then Return False
            Dim atEnd As Boolean = Math.Abs(line.start_point.Y - CDec(dimension.y1)) <= 0.001D OrElse Math.Abs(line.start_point.Y - CDec(dimension.y2)) <= 0.001D
            Dim shiftedX As Decimal = CDec(dimension.x1) - CInt(dimension.dim_side) * Get_Witness_Gap(dimension)
            Return atEnd AndAlso (Math.Abs(line.start_point.X - CDec(dimension.x1)) <= 0.001D OrElse Math.Abs(line.start_point.X - shiftedX) <= 0.001D)
        End If
        If Math.Abs(dimension.y1 - dimension.y2) > 0.001 OrElse Math.Abs(line.start_point.X - line.end_point.X) > 0.001D Then Return False
        Dim first = Math.Abs(line.start_point.X - CDec(dimension.x1)) <= 0.001D AndAlso Math.Abs(line.start_point.Y - CDec(dimension.y1)) <= 0.001D
        Dim last = Math.Abs(line.start_point.X - CDec(dimension.x2)) <= 0.001D AndAlso Math.Abs(line.start_point.Y - CDec(dimension.y2)) <= 0.001D
        If Not (first OrElse last) AndAlso Is_Detached(dimension) Then
            Dim gap = Get_Witness_Gap(dimension)
            Dim direction = Math.Sign(Get_Line_Y(dimension) - dimension.y1)
            Dim startY = CDec(dimension.y1) + direction * gap
            first = Math.Abs(line.start_point.X - CDec(dimension.x1)) <= 0.001D AndAlso Math.Abs(line.start_point.Y - startY) <= 0.001D
            last = Math.Abs(line.start_point.X - CDec(dimension.x2)) <= 0.001D AndAlso Math.Abs(line.start_point.Y - startY) <= 0.001D
        End If
        Return first OrElse last
    End Function
End Class
