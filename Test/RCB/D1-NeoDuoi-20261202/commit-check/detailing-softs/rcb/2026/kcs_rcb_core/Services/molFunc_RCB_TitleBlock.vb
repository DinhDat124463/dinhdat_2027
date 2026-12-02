Imports kcs_common.clsSYS_TYPE
Imports kcs_common.clsFunc_JSON
Imports kcs_drawingvisual.clsSYS_TYPE

' Chuyển phần nghiệp vụ khung tên của SanHop vào RCB theo yêu cầu; không tham chiếu DLL/workspace cũ.
' Dùng chung FindClosedRegions, hình học KCS và serializer native RCB; không đổi thuật toán chia dầm.
''' <summary>Nhận khung và không gian vẽ bằng hình học chung; dữ liệu CAD gốc luôn được giữ độc lập.</summary>
Public Module molFunc_RCB_TitleBlock
    ''' <summary>Tạo khung từ tập đối tượng riêng; tâm khung gợi ý vùng kín, chưa có vùng thì cần pick trước khi lưu thiết lập.</summary>
    Public Function Build_Title_Block(objects As KCS_DrawingObjectData, pageSize As ENUM_PageSize, msg_error As List(Of String)) As cSTR_RCB_TitleBlockData
        msg_error.Clear()
        Try
            If objects Is Nothing OrElse objects.Count = 0 Then Throw New InvalidOperationException("Chưa có hình học khung tên.")
            Dim result As New cSTR_RCB_TitleBlockData()
            Dim captured = TryCast(objects, cSTR_RCB_TitleBlockDrawing)
            If captured IsNot Nothing Then
                result.EmbeddedDwg = captured.EmbeddedDwg
                result.ExternalSource = captured.ExternalSource
                objects = New KCS_DrawingObjectData()
                objects.AddRange(captured)
            End If
            result.SourceDrawingJson = clsRCB_SplitWire.Write(Of KCS_DrawingObjectData)(objects)
            If Get_Title_Block_Tags(result, msg_error) Is Nothing Then Return Nothing
            result.SourceBounds = Get_Title_Block_Source_Bounds(objects)
            result.Config.page_size = pageSize
            Dim paper = Get_PaperSize_Dimention(pageSize)
            Dim factor = paper.Width / result.SourceBounds.Get_Dx
            'Giữ đúng tỷ lệ đồng dạng; từ chối khổ giấy không khớp thay vì kéo giãn hình.
            If Math.Abs(result.SourceBounds.Get_Dy * factor - paper.Height) > 1D Then Throw New InvalidOperationException("Tỷ lệ rộng/cao của khung không khớp khổ giấy đã chọn (sai lệch quá 1 mm trên giấy). Hãy chọn lại khổ giấy hoặc chọn đúng đối tượng khung ngoài.")
            result.Config.outer_frame = New cSTR_Line(0, 0, paper.Width, result.SourceBounds.Get_Dy * factor)
            Dim pickErrors As New List(Of String)
            Dim space = Find_Drawing_Space(result, result.SourceBounds.Get_MidPoint(), pickErrors)
            If space IsNot Nothing Then result.Config.drawing_space = space
            Return result
        Catch ex As Exception
            msg_error.Add("Không lấy được khung tên: " & ex.Message)
            Return Nothing
        End Try
    End Function

    ''' <summary>Đổi khổ trên bản sao, giữ cấu hình và ánh xạ các vùng đã pick theo cùng tọa độ CAD gốc; không sửa nguồn.</summary>
    Public Function Change_Title_Block_Page(data As cSTR_RCB_TitleBlockData, pageSize As ENUM_PageSize, msg_error As List(Of String)) As cSTR_RCB_TitleBlockData
        msg_error.Clear()
        If data Is Nothing Then
            msg_error.Add("Chưa có khung tên để đổi khổ giấy.")
            Return Nothing
        End If
        Dim result = Build_Title_Block(Get_Title_Block_Source(data), pageSize, msg_error)
        If result Is Nothing Then Return Nothing
        Dim outer = result.Config.outer_frame
        result.Config = JSON_Make_Copy(data.Config)
        result.SourceName = data.SourceName
        result.DrawingName = data.DrawingName
        result.DrawingStartNumber = data.DrawingStartNumber
        result.DrawingNumberPrefix = data.DrawingNumberPrefix
        result.FrameScale = data.FrameScale
        result.EmbeddedDwg = data.EmbeddedDwg
        If data.ExternalSource IsNot Nothing Then result.ExternalSource = JSON_Make_Copy(data.ExternalSource)
        result.DrawPlotterDiagonal = data.DrawPlotterDiagonal
        result.UseDrawingTags = data.UseDrawingTags
        result.DrawingNameTag = data.DrawingNameTag
        result.DrawingNumberTag = data.DrawingNumberTag
        result.AttributeBaselines = data.AttributeBaselines
        result.DrawingSpaceContour = JSON_Make_Copy(data.DrawingSpaceContour)
        result.DrawingNameContour = JSON_Make_Copy(data.DrawingNameContour)
        result.DrawingNumberContour = JSON_Make_Copy(data.DrawingNumberContour)
        Dim ratio = Get_PaperSize_Dimention(pageSize).Width / Get_PaperSize_Dimention(data.Config.page_size).Width
        result.Config.page_size = pageSize
        result.Config.outer_frame = outer
        For Each region In New cSTR_Line() {result.Config.drawing_space, result.Config.tbv_space, result.Config.sbv_space}
            If region Is Nothing Then Continue For
            region.X1 *= ratio
            region.Y1 *= ratio
            region.X2 *= ratio
            region.Y2 *= ratio
        Next
        For Each contour In New List(Of cSTR_Point)() {result.DrawingSpaceContour, result.DrawingNameContour, result.DrawingNumberContour}
            If contour Is Nothing Then Continue For
            For Each point In contour
                point.X *= ratio
                point.Y *= ratio
            Next
        Next
        Return result
    End Function

    ''' <summary>Nhận ô kín hoặc đường bao REC/đa giác WCS vào candidate; lưu contour mm giấy cho chọn tay, Config chỉ giữ kích thước bao tương thích.</summary>
    Public Function Set_Title_Block_Region(data As cSTR_RCB_TitleBlockData, fieldName As String, points As List(Of cSTR_Point), msg_error As List(Of String), Optional findClosedCell As Boolean = False) As cSTR_RCB_TitleBlockData
        msg_error.Clear()
        If data Is Nothing OrElse data.SourceBounds Is Nothing OrElse data.Config Is Nothing OrElse data.SourceBounds.Get_Dx <= 0 Then
            msg_error.Add("Chưa có khung tên hợp lệ để chọn vùng.")
            Return Nothing
        End If
        If fieldName <> NameOf(cSTR_GetKhungTen_Config.drawing_space) AndAlso fieldName <> NameOf(cSTR_GetKhungTen_Config.tbv_space) AndAlso fieldName <> NameOf(cSTR_GetKhungTen_Config.sbv_space) Then
            msg_error.Add("Không xác định được vùng khung tên cần chọn.")
            Return Nothing
        End If
        Dim tags = Get_Title_Block_Tags(data, msg_error)
        If tags Is Nothing Then Return Nothing
        If data.UseDrawingTags AndAlso tags.Count > 0 AndAlso fieldName <> NameOf(cSTR_GetKhungTen_Config.drawing_space) Then
            msg_error.Add("Hãy bỏ tích Dùng tag ATT trước khi chọn vùng tên hoặc số bản vẽ.")
            Return Nothing
        End If
        If points Is Nothing OrElse points.Count = 0 OrElse points.Any(Function(point) point Is Nothing) Then
            msg_error.Add("Chưa có điểm hợp lệ để chọn vùng.")
            Return Nothing
        End If
        Dim contour As New List(Of cSTR_Point)
        Dim bounds As cSTR_Line
        If findClosedCell Then
            bounds = Find_Drawing_Space(data, points(0), msg_error)
            If bounds Is Nothing Then Return Nothing
        Else
            Dim factor = Get_PaperSize_Dimention(data.Config.page_size).Width / data.SourceBounds.Get_Dx
            Dim paperPoints = points.Select(Function(point) New cSTR_Point((point.X - data.SourceBounds.X1) * factor, (point.Y - data.SourceBounds.Y1) * factor)).ToList()
            contour = Set_Title_Block_Region_Ex_Validate_Contour(paperPoints, data.Config.outer_frame, msg_error)
            If contour Is Nothing Then Return Nothing
            bounds = Get_Corners_from_Region(contour)
        End If
        Dim result = JSON_Make_Copy(data)
        Select Case fieldName
            Case NameOf(cSTR_GetKhungTen_Config.tbv_space)
                result.Config.tbv_space = bounds
                result.DrawingNameContour = contour
            Case NameOf(cSTR_GetKhungTen_Config.sbv_space)
                result.Config.sbv_space = bounds
                result.DrawingNumberContour = contour
            Case Else
                result.Config.drawing_space = bounds
                result.DrawingSpaceContour = contour
        End Select
        Return result
    End Function

    ''' <summary>Dùng bộ kiểm tra contour chung trên tọa độ giấy; từ chối tự cắt, đỉnh trùng, diện tích rỗng và phần vượt khung ngoài.</summary>
    Private Function Set_Title_Block_Region_Ex_Validate_Contour(points As List(Of cSTR_Point), outer As cSTR_Line, msg_error As List(Of String)) As List(Of cSTR_Point)
        Dim contour = Set_Title_Block_Region_Ex_Validate_Polygon(points, msg_error)
        If contour Is Nothing Then Return Nothing
        If outer Is Nothing Then
            msg_error.Add("Thiếu biên khung ngoài để kiểm tra vùng.")
            Return Nothing
        End If
        If contour.Any(Function(point) point.X < outer.X1 - 0.001D OrElse point.X > outer.X2 + 0.001D OrElse point.Y < outer.Y1 - 0.001D OrElse point.Y > outer.Y2 + 0.001D) Then
            msg_error.Add("Vùng được chọn phải nằm trong khung ngoài.")
            Return Nothing
        End If
        Return contour
    End Function

    ''' <summary>Đọc danh sách tag từ đúng một block có ATT trong nguồn đã lưu; khung thường trả danh sách rỗng, nhiều block ATT báo lỗi để tránh gán nhầm.</summary>
    Public Function Get_Title_Block_Tags(data As cSTR_RCB_TitleBlockData, msg_error As List(Of String)) As List(Of String)
        msg_error.Clear()
        If data Is Nothing Then Return New List(Of String)
        Return Get_Title_Block_Tags_Ex_Read_Blocks(Get_Title_Block_Source(data), msg_error)
    End Function

    ''' <summary>Đọc tag từ danh sách đối tượng đã khôi phục để dùng chung với preview.</summary>
    Friend Function Get_Title_Block_Tags_Ex_Read_Blocks(objects As KCS_DrawingObjectData, msg_error As List(Of String)) As List(Of String)
        msg_error.Clear()
        Dim tags As New List(Of String)
        Dim blocks = objects.OfType(Of cSTR_DrawingBlock)().Where(Function(block) block.attribute IsNot Nothing AndAlso block.attribute.Count > 0).ToList()
        If blocks.Count > 1 Then
            msg_error.Add("Hãy chọn riêng một block khung tên có ATT để xác định đúng tag tên và số bản vẽ.")
            Return Nothing
        End If
        If blocks.Count = 0 Then Return tags
        Dim names = blocks(0).attribute.Keys.Where(Function(tag) Not String.IsNullOrWhiteSpace(tag)).Distinct(StringComparer.OrdinalIgnoreCase)
        Return names.OrderBy(Function(tag) tag, StringComparer.OrdinalIgnoreCase).ToList()
    End Function

    ''' <summary>Lấy các đoạn thẳng bằng bộ chuyển hình học SanHop hiện có; không bung/sửa dữ liệu người gọi.</summary>
    Public Function Get_Title_Block_Source_Bounds(objects As KCS_DrawingObjectData) As cSTR_Line
        Dim lines = Build_Title_Block_Ex_Get_Lines(objects)
        If lines.Count = 0 Then Throw New InvalidOperationException("Không tìm thấy Line/Polyline cạnh thẳng của khung tên. Hãy chọn đủ đối tượng khung ngoài.")
        Dim points = lines.SelectMany(Function(line) New cSTR_Point() {line.Get_P1(), line.Get_P2()}).ToList()
        Dim bounds = Get_Corners_from_Region(points)
        If bounds.Get_Dx <= 0 OrElse bounds.Get_Dy <= 0 Then Throw New InvalidOperationException("Khung tên phải có bề rộng và chiều cao dương.")
        Return bounds
    End Function

    Private Function Build_Title_Block_Ex_Get_Lines(objects As KCS_DrawingObjectData) As List(Of cSTR_Line)
        Dim result As New List(Of cSTR_Line)()
        For Each item In objects
            Dim line = TryCast(item, cSTR_DrawingLine)
            If line IsNot Nothing Then
                If line.start_point IsNot Nothing AndAlso line.end_point IsNot Nothing AndAlso
                   Not line.start_point.Check_Equals(line.end_point, 0.001D) Then
                    result.Add(line.Get_Line())
                End If
                Continue For
            End If
            Dim polyline = TryCast(item, cSTR_DrawingPolyline)
            If polyline Is Nothing OrElse polyline.points Is Nothing OrElse polyline.points.Count < 2 Then Continue For
            If polyline.points.Any(Function(point) point Is Nothing) Then Continue For
            If polyline.bulges IsNot Nothing AndAlso polyline.bulges.Any(Function(bulge) Math.Abs(bulge) > 0.000001R) Then Continue For
            For Each segment In polyline.Explode_to_Lines()
                If Not segment.start_point.Check_Equals(segment.end_point, 0.001D) Then result.Add(segment.Get_Line())
            Next
        Next
        Return result
    End Function

    ''' <summary>Tìm ô kín chữ nhật nhỏ nhất chứa điểm WCS; chỉ nhận biên thật song song X/Y, trả về tọa độ giấy/mm.</summary>
    Public Function Find_Drawing_Space(data As cSTR_RCB_TitleBlockData, point As cSTR_Point, msg_error As List(Of String)) As cSTR_Line
        msg_error.Clear()
        Try
            If data Is Nothing OrElse point Is Nothing OrElse data.SourceBounds Is Nothing Then Throw New InvalidOperationException("Chưa có khung tên để chọn không gian vẽ.")
            Dim lines = Build_Title_Block_Ex_Get_Lines(Get_Title_Block_Source(data))
            If lines.Any(Function(line) line.Check_ChuaPointSongSong(point) AndAlso Return_Khoang_Cach_Point_To_Line(point, line) <= 0.001D) Then Throw New InvalidOperationException("Điểm chọn nằm trên đường biên. Hãy chọn bên trong ô cần lấy.")
            Dim regions = Find_Drawing_Space_Ex_Closed_Regions(lines)
            Dim containing = regions.Where(Function(region) Check_Point_in_Region(point, region, False)).OrderBy(Function(region) Return_Dien_Tich_Region(region)).ToList()
            For Each region In containing.Take(1)
                Dim bounds = Get_Corners_from_Region(region)
                Dim rectangleArea = bounds.Get_Dx * bounds.Get_Dy
                If rectangleArea <= 0 Then Continue For
                If Math.Abs(Return_Dien_Tich_Region(region) - rectangleArea) > 0.001D Then Continue For
                Dim axisAligned = True
                For index As Integer = 0 To region.Count - 1
                    Dim first = region(index)
                    Dim second = region((index + 1) Mod region.Count)
                    If Math.Abs(first.X - second.X) > 0.001D AndAlso Math.Abs(first.Y - second.Y) > 0.001D Then axisAligned = False
                Next
                If Not axisAligned Then Continue For
                Dim factor = Get_PaperSize_Dimention(data.Config.page_size).Width / data.SourceBounds.Get_Dx
                Return New cSTR_Line((bounds.X1 - data.SourceBounds.X1) * factor, (bounds.Y1 - data.SourceBounds.Y1) * factor, (bounds.X2 - data.SourceBounds.X1) * factor, (bounds.Y2 - data.SourceBounds.Y1) * factor)
            Next
            Throw New InvalidOperationException("Không tìm thấy ô kín chữ nhật song song X/Y tại điểm chọn. Hãy chọn đủ đối tượng đường biên và pick bên trong ô.")
        Catch ex As Exception
            msg_error.Add(ex.Message)
            Return Nothing
        End Try
    End Function

    ''' <summary>Kiểm tra dữ liệu trước khi áp dụng hoặc mở dự án; Nothing là trạng thái dự án chưa có khung tên.</summary>
    Public Function Validate_Title_Block(data As cSTR_RCB_TitleBlockData, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        If data Is Nothing Then Return True
        Try
            If data.Config Is Nothing OrElse data.SourceBounds Is Nothing OrElse String.IsNullOrWhiteSpace(data.SourceDrawingJson) Then Throw New InvalidOperationException("Thiếu dữ liệu khung tên.")
            If data.EmbeddedDwg IsNot Nothing AndAlso (data.EmbeddedDwg.Length < 6 OrElse
                Not System.Text.Encoding.ASCII.GetString(data.EmbeddedDwg, 0, 6) Like "AC10##") Then
                Throw New InvalidOperationException("Dữ liệu DWG khung tên trong dự án không hợp lệ.")
            End If
            If data.DrawingStartNumber < 1 Then Throw New InvalidOperationException("Số bản vẽ bắt đầu phải là số nguyên lớn hơn 0.")
            If data.FrameScale < 0 Then Throw New InvalidOperationException("Tỷ lệ khung không hợp lệ.")
            Dim tags = Get_Title_Block_Tags(data, msg_error)
            If tags Is Nothing Then Return False
            For Each selectedTag In New String() {data.DrawingNameTag, data.DrawingNumberTag}
                If String.IsNullOrWhiteSpace(selectedTag) Then Continue For
                If Not tags.Contains(selectedTag, StringComparer.OrdinalIgnoreCase) Then Throw New InvalidOperationException("Tag tên/số bản vẽ không tồn tại trong block ATT đã chọn: " & selectedTag)
            Next
            If Not String.IsNullOrWhiteSpace(data.DrawingNameTag) AndAlso String.Equals(data.DrawingNameTag, data.DrawingNumberTag, StringComparison.OrdinalIgnoreCase) Then Throw New InvalidOperationException("Tên bản vẽ và số bản vẽ phải dùng hai tag ATT khác nhau.")
            If Not [Enum].IsDefined(GetType(ENUM_PageSize), data.Config.page_size) Then Throw New InvalidOperationException("Khổ giấy không hợp lệ.")
            Dim original = Get_Title_Block_Source(data)
            Dim rebuilt = Build_Title_Block(original, data.Config.page_size, msg_error)
            If rebuilt Is Nothing Then Return False
            Dim expected = rebuilt.SourceBounds
            Dim actual = data.SourceBounds
            If Math.Abs(expected.X1 - actual.X1) > 0.001D OrElse Math.Abs(expected.X2 - actual.X2) > 0.001D OrElse Math.Abs(expected.Y1 - actual.Y1) > 0.001D OrElse Math.Abs(expected.Y2 - actual.Y2) > 0.001D Then Throw New InvalidOperationException("Biên khung tên không khớp hình học đã lưu.")
            Dim outer = data.Config.outer_frame
            Dim space = data.Config.drawing_space
            If outer Is Nothing OrElse space Is Nothing OrElse space.Get_Dx <= 0 OrElse space.Get_Dy <= 0 Then Throw New InvalidOperationException("Hãy chọn không gian vẽ hợp lệ để lưu thiết lập.")
            Dim expectedOuter = rebuilt.Config.outer_frame
            If Math.Abs(outer.X1) > 0.001D OrElse Math.Abs(outer.Y1) > 0.001D OrElse Math.Abs(outer.X2 - expectedOuter.X2) > 0.001D OrElse Math.Abs(outer.Y2 - expectedOuter.Y2) > 0.001D Then Throw New InvalidOperationException("Kích thước khung trên giấy không khớp dữ liệu quét.")
            Dim regions As cSTR_Line() = {space, data.Config.tbv_space, data.Config.sbv_space}
            Dim contours As List(Of cSTR_Point)() = {data.DrawingSpaceContour, data.DrawingNameContour, data.DrawingNumberContour}
            For index = 0 To regions.Length - 1
                Dim region = regions(index)
                Dim hasContour = contours(index) IsNot Nothing AndAlso contours(index).Count > 0
                If index > 0 AndAlso Not hasContour AndAlso (region Is Nothing OrElse (region.Get_Dx = 0 AndAlso region.Get_Dy = 0)) Then Continue For
                If Not Validate_Title_Block_Ex_Region(data, region, contours(index), msg_error) Then Return False
            Next
            Return True
        Catch ex As Exception
            msg_error.Add("Khung tên không hợp lệ: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Vùng chọn tay giữ contour thật; vùng cũ/pick ô kín vẫn phải khớp đường bao CAD. Hộp bao chỉ đối chiếu kích thước tương thích.</summary>
    Private Function Validate_Title_Block_Ex_Region(data As cSTR_RCB_TitleBlockData, region As cSTR_Line, manualContour As List(Of cSTR_Point), msg_error As List(Of String)) As Boolean
        Dim outer = data.Config.outer_frame
        If region Is Nothing OrElse region.Get_Dx <= 0 OrElse region.Get_Dy <= 0 OrElse region.X1 < outer.X1 - 0.001D OrElse region.Y1 < outer.Y1 - 0.001D OrElse region.X2 > outer.X2 + 0.001D OrElse region.Y2 > outer.Y2 + 0.001D Then
            msg_error.Add("Vùng khung tên phải có kích thước dương và nằm trong khung ngoài.")
            Return False
        End If
        Dim expected As cSTR_Line
        If manualContour IsNot Nothing AndAlso manualContour.Count > 0 Then
            Dim contour = Set_Title_Block_Region_Ex_Validate_Contour(manualContour, outer, msg_error)
            If contour Is Nothing Then Return False
            expected = Get_Corners_from_Region(contour)
        Else
            Dim factor = outer.Get_Dx / data.SourceBounds.Get_Dx
            Dim center = region.Get_MidPoint()
            Dim point As New cSTR_Point(data.SourceBounds.X1 + center.X / factor, data.SourceBounds.Y1 + center.Y / factor)
            expected = Find_Drawing_Space(data, point, msg_error)
            If expected Is Nothing Then Return False
        End If
        If Math.Abs(expected.X1 - region.X1) > 0.001D OrElse Math.Abs(expected.X2 - region.X2) > 0.001D OrElse Math.Abs(expected.Y1 - region.Y1) > 0.001D OrElse Math.Abs(expected.Y2 - region.Y2) > 0.001D Then
            msg_error.Add("Kích thước vùng không khớp đường bao đã chọn.")
            Return False
        End If
        Return True
    End Function

    ''' <summary>Cùng mẫu dùng một định nghĩa trong DWG đích, kể cả qua các lần mở lại dự án.</summary>
    Public Function Get_Title_Block_Definition_Name(data As cSTR_RCB_TitleBlockData) As String
        Dim content = data.EmbeddedDwg
        If content Is Nothing Then content = System.Text.Encoding.UTF8.GetBytes(data.SourceDrawingJson)
        'Vùng/tag cần bỏ chữ khác nhau phải tạo định nghĩa riêng; số và tên mới vẫn là nội dung từng tờ.
        Dim fields = New With {
            .Version = 1, .UseDrawingTags = data.UseDrawingTags, .DrawingNameTag = data.DrawingNameTag, .DrawingNumberTag = data.DrawingNumberTag,
            .HasName = Not String.IsNullOrWhiteSpace(data.DrawingName), .NameRegion = data.Config.tbv_space, .NumberRegion = data.Config.sbv_space,
            .Outer = data.Config.outer_frame, .Bounds = data.SourceBounds}
        Dim signature = System.Text.Encoding.UTF8.GetBytes(Newtonsoft.Json.JsonConvert.SerializeObject(fields))
        Using hash = System.Security.Cryptography.SHA256.Create()
            Dim combined = content.Concat(signature).ToArray()
            Return "RCB_KT_" & BitConverter.ToString(hash.ComputeHash(combined)).Replace("-", "")
        End Using
    End Function

    ''' <summary>Khung DWG đặt gốc tại góc dưới trái khung ngoài. Các vùng đã chọn dùng mm giấy.</summary>
    Public Sub Add_Title_Block_References(drawing As KCS_DrawingObjectData, layout As clsRCB_SplitData.SplitResult, data As cSTR_RCB_TitleBlockData,
                                         Optional numbers As Dictionary(Of Tuple(Of Integer, Integer), Integer) = Nothing)
        Add_Title_Block_References(drawing, layout, data, numbers, False)
    End Sub

    Friend Sub Add_Title_Block_References(drawing As KCS_DrawingObjectData, layout As clsRCB_SplitData.SplitResult, data As cSTR_RCB_TitleBlockData,
                                          numbers As Dictionary(Of Tuple(Of Integer, Integer), Integer), linkTitleBlock As Boolean)
        If numbers Is Nothing Then numbers = clsRCB_TitleBlockLayout.Get_Frame_Numbers(layout, layout, data.DrawingStartNumber)
        Dim sheets = clsRCB_TitleBlockLayout.Create_Drawing(layout, data, numbers, False)
        If linkTitleBlock AndAlso data.UseDrawingTags Then
            'Hai trường đặt trong DWG đích. Layer và style cục bộ của XREF chỉ thuộc về DWG tham chiếu.
            For Each caption In sheets.OfType(Of cSTR_DrawingText)()
                caption.layer = ENUM_DrawingObjectLayer.TEXT
                caption.layer_cad = Nothing
                caption.text_style_cad = Nothing
            Next
        End If
        drawing.AddRange(sheets)
    End Sub

    ''' <summary>Dựng preview WCS trên bản sao; tô không gian xanh và khi điền theo vùng, tô tên cam và số tím.</summary>
    Public Function Render_Title_Block(data As cSTR_RCB_TitleBlockData) As KCS_DrawingObjectData
        If data Is Nothing Then Return New KCS_DrawingObjectData
        Dim source = clsRCB_TitleBlockLayout.Get_Template(data)
        source.AddRange(clsRCB_TitleBlockLayout.Create_Fields(data, data.DrawingStartNumber))
        Return Render_Title_Block_Ex_Add_Overlays(data, source)
    End Function

    ''' <summary>Thêm các lớp phủ preview vào danh sách mới, giữ nguyên các đối tượng nguồn đã nạp.</summary>
    Friend Function Render_Title_Block_Ex_Add_Overlays(data As cSTR_RCB_TitleBlockData, source As KCS_DrawingObjectData) As KCS_DrawingObjectData
        Dim result As New KCS_DrawingObjectData
        result.AddRange(source)
        Dim regions As cSTR_Line() = {data.Config.drawing_space, data.Config.tbv_space, data.Config.sbv_space}
        Dim contours As List(Of cSTR_Point)() = {data.DrawingSpaceContour, data.DrawingNameContour, data.DrawingNumberContour}
        Dim colors As ENUM_Color() = {ENUM_Color.Green, ENUM_Color.Orange, ENUM_Color.Magenta}
        Dim useTags = data.UseDrawingTags
        For index = 0 To regions.Length - 1
            If useTags AndAlso index > 0 Then Exit For
            Dim space = regions(index)
            If space Is Nothing OrElse space.Get_Dx <= 0 OrElse space.Get_Dy <= 0 Then Continue For
            Dim factor = Get_PaperSize_Dimention(data.Config.page_size).Width / data.SourceBounds.Get_Dx
            Dim paperPoints = contours(index)
            If paperPoints Is Nothing OrElse paperPoints.Count = 0 Then paperPoints = Convert_REC_to_Point_List(space)
            Dim worldPoints = paperPoints.Select(Function(point) New cSTR_Point(data.SourceBounds.X1 + point.X / factor, data.SourceBounds.Y1 + point.Y / factor)).ToList()
            Dim polygon As New cSTR_DrawingPolygon With {.points = worldPoints, .fill_brush = colors(index), .opacity = 0.3, .is_ForSelectObject = False, .is_NotForCAD = True}
            result.Add(polygon)
        Next
        If data.DrawPlotterDiagonal AndAlso data.SourceBounds IsNot Nothing Then
            Dim diagonal As cSTR_DrawingLine = result.Add_Line(data.SourceBounds, ENUM_DrawingObjectLayer.Plotter)
            diagonal.stroke_color = ENUM_Color.Red
            diagonal.line_type = ENUM_LineType.Continuous
            diagonal.display_stroke_multiplier = 2R
            diagonal.is_NotForCAD = True
        End If
        Return result
    End Function
    ''' <summary>Khôi phục bản sao CAD bằng serializer native hiện có của RCB; giữ nguyên WCS và dữ liệu DIM/ATT.</summary>
    Public Function Get_Title_Block_Source(data As cSTR_RCB_TitleBlockData) As KCS_DrawingObjectData
        If data Is Nothing OrElse String.IsNullOrWhiteSpace(data.SourceDrawingJson) Then Return New KCS_DrawingObjectData()
        Return clsRCB_SplitWire.Read(Of KCS_DrawingObjectData)(data.SourceDrawingJson)
    End Function

    ''' <summary>Adapter đơn vị cho thuật toán mặt kín chung: đổi dung sai 0.1 của bộ tìm vùng thành 0.001 đơn vị nguồn.</summary>
    Private Function Find_Drawing_Space_Ex_Closed_Regions(lines As List(Of cSTR_Line)) As List(Of List(Of cSTR_Point))
        Const coordinateFactor As Decimal = 100D
        Dim result As New List(Of List(Of cSTR_Point))()
        If lines.Count = 0 Then Return result
        Dim origin = lines(0).Get_P1()
        Dim scaledLines As New List(Of cSTR_Line)()
        For Each line In lines
            scaledLines.Add(New cSTR_Line((line.X1 - origin.X) * coordinateFactor,
                                         (line.Y1 - origin.Y) * coordinateFactor,
                                         (line.X2 - origin.X) * coordinateFactor,
                                         (line.Y2 - origin.Y) * coordinateFactor))
        Next
        For Each region In AutoSlabRegionFinder.FindClosedRegions(scaledLines, 0D)
            Dim points As New List(Of cSTR_Point)()
            For Each point In region
                points.Add(New cSTR_Point(origin.X + point.X / coordinateFactor, origin.Y + point.Y / coordinateFactor))
            Next
            If Math.Abs(Return_Dien_Tich_Region(points)) > 0.001D Then result.Add(points)
        Next
        Return result
    End Function

    ''' <summary>Giữ quy tắc contour đã kiểm chứng của SanHop; dùng phép giao cạnh và diện tích từ thư viện chung.</summary>
    Private Function Set_Title_Block_Region_Ex_Validate_Polygon(points As List(Of cSTR_Point), msg_error As List(Of String)) As List(Of cSTR_Point)
        msg_error.Clear()
        If points Is Nothing OrElse points.Count < 3 OrElse points.Any(Function(point) point Is Nothing) Then
            msg_error.Add("Đường bao cần ít nhất 3 đỉnh hợp lệ.")
            Return Nothing
        End If
        Dim result = points.Select(Function(point) point.Copy(0, 0, 0)).ToList()
        If result(0).Check_Equals(result.Last(), 0.001D) Then result.RemoveAt(result.Count - 1)
        If result.Count < 3 Then
            msg_error.Add("Đường bao cần ít nhất 3 đỉnh khác nhau.")
            Return Nothing
        End If
        Dim origin = result(0)
        Dim localPoints = result.Select(Function(point) point.Copy(-origin.X, -origin.Y, 0)).ToList()
        Dim edges = Get_BoundLines_of_Regions(localPoints)
        For index = 0 To edges.Count - 1
            If edges(index).Get_L() <= 0.001D Then
                msg_error.Add("Đường bao có đỉnh trùng nhau.")
                Return Nothing
            End If
            For other = index + 1 To edges.Count - 1
                Dim adjacent = other = index + 1 OrElse (index = 0 AndAlso other = edges.Count - 1)
                If edges(index).Check_Line_OverLap(edges(other), adjacent) OrElse
                    (Not adjacent AndAlso edges(index).Check_GiaoNhau(edges(other))) Then
                    msg_error.Add("Đường bao có cạnh tự cắt hoặc chồng nhau. Hãy chọn lại các đỉnh theo thứ tự quanh vùng khung tên.")
                    Return Nothing
                End If
            Next
        Next
        If Math.Abs(Return_Dien_Tich_Region(localPoints)) <= 0.001D Then
            msg_error.Add("Đường bao không có diện tích hợp lệ.")
            Return Nothing
        End If
        Return result
    End Function
    ''' <summary>Điểm snap WCS từ cạnh thẳng của chính nguồn khung tên, dùng chung cho REC và đa giác trên preview.</summary>
    Public Function Get_Title_Block_Snap_Points(data As cSTR_RCB_TitleBlockData) As List(Of cSTR_Point)
        Dim points As New List(Of cSTR_Point)()
        If data Is Nothing Then Return points
        Dim keys As New HashSet(Of Tuple(Of Decimal, Decimal))()
        For Each line In Build_Title_Block_Ex_Get_Lines(Get_Title_Block_Source(data))
            For Each point In New cSTR_Point() {line.Get_P1(), line.Get_P2()}
                Dim key = Tuple.Create(point.X, point.Y)
                If keys.Add(key) Then points.Add(point)
            Next
        Next
        Return points
    End Function
End Module
