Imports System.Globalization
Imports System.Windows
Imports kcs_common.clsFunc_JSON
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsRCB_SplitData

''' <summary>Dùng chung kích thước, điểm đặt và nội dung khung tên cho thiết lập, Main và payload CAD.</summary>
Public NotInheritable Class clsRCB_TitleBlockLayout
    ''' <summary>Lớp nghiệp vụ chỉ cung cấp các thao tác tĩnh.</summary>
    Private Sub New()
    End Sub

    ''' <summary>Trả cấu hình mm bản vẽ của riêng dự án; giữ nguyên cấu hình nhập tay của ứng dụng.</summary>
    Public Shared Function Get_Drawing_Space(title As cSTR_RCB_TitleBlockData, stored As SplitSettings, drawingScale As Integer) As SplitSettings
        If stored Is Nothing Then stored = SplitSettings.Create_Drawing_Space_Default()
        Dim result = JSON_Make_Copy(stored)
        If title Is Nothing Then Return result
        Dim scale = title.FrameScale
        If scale <= 0 Then scale = stored.Get_Drawing_Space_Scale(drawingScale)
        If scale <= 0 OrElse title.Config Is Nothing OrElse title.Config.drawing_space Is Nothing OrElse title.Config.scale_for_plan <= 0 Then
            Throw New InvalidOperationException("Chưa có vùng xếp dầm và tỷ lệ khung hợp lệ.")
        End If
        result.B = title.Config.drawing_space.Get_Dx * scale * title.Config.scale_for_plan
        result.H = title.Config.drawing_space.Get_Dy * scale * title.Config.scale_for_plan
        result.Scale = scale
        result.IsExplicitUnitScale = (scale = 1)
        result.Margin = 0D
        Return result
    End Function

    ''' <summary>Lấy thiết lập dựng hình cho tỷ lệ khung của dự án; chỉ tạo bản sao khi khác tỷ lệ nhập tay.</summary>
    Friend Shared Function Get_Render_Settings(settings As clsSYS_VAR.cSTR_Config_Settings, frameScale As Integer) As clsSYS_VAR.cSTR_Config_Settings
        If frameScale <= 0 Then Return settings
        If settings.SplitDrawing IsNot Nothing AndAlso settings.SplitDrawing.Get_Drawing_Space_Scale(settings.DrawScale) = frameScale Then Return settings
        Dim result = JSON_Make_Copy(settings)
        If result.SplitDrawing Is Nothing Then result.SplitDrawing = SplitSettings.Create_Drawing_Space_Default()
        result.SplitDrawing.Scale = frameScale
        result.SplitDrawing.IsExplicitUnitScale = (frameScale = 1)
        Return result
    End Function

    ''' <summary>Gán số theo khung đầy đủ của tầng; bản xem riêng vẫn giữ số của khung trong toàn dự án.</summary>
    Public Shared Function Get_Frame_Numbers(fullLayout As SplitResult, visibleLayout As SplitResult, firstNumber As Integer) As Dictionary(Of Tuple(Of Integer, Integer), Integer)
        Dim result As New Dictionary(Of Tuple(Of Integer, Integer), Integer)()
        Dim allFrames = clsRCB_SplitDrawing.Get_Space_Regions(fullLayout)
        If firstNumber < 1 OrElse CLng(firstNumber) + allFrames.Count - 1 > Integer.MaxValue Then
            Throw New InvalidOperationException("Số bắt đầu vượt phạm vi đánh số cho toàn bộ khung.")
        End If
        For Each frame In clsRCB_SplitDrawing.Get_Space_Regions(visibleLayout)
            Dim index = allFrames.FindIndex(Function(candidate) candidate.Item2 = frame.Item2 AndAlso (frame.Item2 < 0 OrElse candidate.Item1 = frame.Item1))
            If index < 0 Then Throw New InvalidOperationException("Không tìm được thứ tự của khung trong bản bố trí đầy đủ.")
            result.Add(Tuple.Create(frame.Item1, frame.Item2), firstNumber + index)
        Next
        Return result
    End Function

    ''' <summary>Lấy điểm đặt và tỷ lệ qua công thức dùng chung; mỗi vùng chỉ có một tham chiếu khung.</summary>
    Public Shared Function Create_References(layout As SplitResult, title As cSTR_RCB_TitleBlockData) As List(Of cSTR_DrawingBlock)
        Dim result As New List(Of cSTR_DrawingBlock)()
        Dim blockName = molFunc_RCB_TitleBlock.Get_Title_Block_Definition_Name(title)
        Dim sourceToPaper = title.Config.outer_frame.Get_Dx / title.SourceBounds.Get_Dx
        For Each frame In clsRCB_SplitDrawing.Get_Space_Regions(layout)
            Dim factor = clsRCB_SplitDrawing.Get_Space_Factor(layout, frame.Item1, frame.Item2)
            Dim paperScale = frame.Item4 * factor
            Dim bounds As New cSTR_Line(CDec(frame.Item3.Left), CDec(frame.Item3.Top), CDec(frame.Item3.Right), CDec(frame.Item3.Bottom))
            result.Add(New cSTR_DrawingBlock With {
                .block_name = blockName, .insertPoint = title.Config.Cal_Insertion_Point(paperScale, bounds),
                .scale = CDbl(sourceToPaper * paperScale * title.Config.scale_for_plan),
                .layer = ENUM_DrawingObjectLayer.byName, .layer_cad = "0"})
        Next
        Return result
    End Function

    ''' <summary>Dựng khung hoặc tham chiếu cùng chữ riêng từng tờ; luôn dùng bản sao và phép đặt giống nhau ở hai backend.</summary>
    Public Shared Function Create_Drawing(layout As SplitResult, title As cSTR_RCB_TitleBlockData,
                                         numbers As Dictionary(Of Tuple(Of Integer, Integer), Integer), preview As Boolean) As KCS_DrawingObjectData
        Dim result As New KCS_DrawingObjectData()
        If title Is Nothing Then Return result
        Dim references = Create_References(layout, title)
        Dim frames = clsRCB_SplitDrawing.Get_Space_Regions(layout)
        Dim template As KCS_DrawingObjectData = Nothing
        If preview Then template = Get_Template(title)
        For index = 0 To references.Count - 1
            Dim reference = references(index)
            Dim frame = frames(index)
            Dim number = numbers(Tuple.Create(frame.Item1, frame.Item2))
            Dim local As New KCS_DrawingObjectData()
            If preview Then local.AddRange(template)
            local.AddRange(Create_Fields(title, number))
            Dim origin As New cSTR_Point(-title.SourceBounds.X1, -title.SourceBounds.Y1)
            Dim normalized = clsRCB_DrawingXData.Copy_Drawing(local, origin)
            Dim scaled = clsRCB_SplitDrawing.Scale_Drawing_To_Frame_Ex_Transform(normalized, CDec(reference.scale), frame.Item4)
            Dim placed = clsRCB_DrawingXData.Copy_Drawing(scaled, reference.insertPoint)
            For Each item In placed
                item.handle = Nothing
                item.is_ForSelectObject = False
            Next
            If Not preview Then result.Add(reference)
            result.AddRange(placed)
        Next
        Return result
    End Function

    ''' <summary>Bản mẫu hình học bỏ carrier đã được extract và chỉ bỏ chữ sẽ được thay trong các vùng/tag đã chọn.</summary>
    Public Shared Function Get_Template(title As cSTR_RCB_TitleBlockData) As KCS_DrawingObjectData
        Dim source = molFunc_RCB_TitleBlock.Get_Title_Block_Source(title)
        Dim replaced = Get_Replaced_Texts(title, source)
        Dim result As New KCS_DrawingObjectData()
        For Each item In source
            If TypeOf item Is cSTR_DrawingBlock Then Continue For
            If TypeOf item Is cSTR_DrawingText AndAlso replaced.Contains(DirectCast(item, cSTR_DrawingText)) Then Continue For
            result.Add(item)
        Next
        Return result
    End Function

    ''' <summary>Chữ của tên/số ở WCS nguồn; backend dịch và scale cùng mẫu, không sửa khung đã lưu.</summary>
    Public Shared Function Create_Fields(title As cSTR_RCB_TitleBlockData, number As Integer) As KCS_DrawingObjectData
        Dim source = molFunc_RCB_TitleBlock.Get_Title_Block_Source(title)
        Dim result As New KCS_DrawingObjectData()
        Create_Fields_Ex_Add(result, title, source, True, title.DrawingName)
        Create_Fields_Ex_Add(result, title, source, False, Format_Drawing_Number(title.DrawingNumberPrefix, number))
        Return result
    End Function

    ''' <summary>Định dạng số đã cấp cho khung, dùng chung cho preview và bản vẽ xuất.</summary>
    Public Shared Function Format_Drawing_Number(prefix As String, number As Long) As String
        If String.IsNullOrWhiteSpace(prefix) Then Return number.ToString(CultureInfo.InvariantCulture)
        Return prefix & number.ToString("D2", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>Kiểm tra đủ hai trường trước khi xuất khung. Bản nháp vẫn có thể xem trước từng trường đang chọn.</summary>
    Public Shared Function Validate_Fields(title As cSTR_RCB_TitleBlockData, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        If title Is Nothing Then Return True
        If String.IsNullOrWhiteSpace(title.DrawingName) Then msg_error.Add("Hãy nhập Tên bản vẽ.")
        If title.DrawingStartNumber < 1 Then msg_error.Add("Số bắt đầu phải là số nguyên lớn hơn 0.")
        If title.UseDrawingTags Then
            If String.IsNullOrWhiteSpace(title.DrawingNameTag) Then msg_error.Add("Chưa chọn tag ATT cho Tên bản vẽ.")
            If String.IsNullOrWhiteSpace(title.DrawingNumberTag) Then msg_error.Add("Chưa chọn tag ATT cho Số bản vẽ.")
            If Not String.IsNullOrWhiteSpace(title.DrawingNameTag) AndAlso String.Equals(title.DrawingNameTag, title.DrawingNumberTag, StringComparison.OrdinalIgnoreCase) Then
                msg_error.Add("Tên bản vẽ và số bản vẽ phải dùng hai tag ATT khác nhau.")
            End If
        Else
            Dim nameRegion = title.Config?.tbv_space
            Dim numberRegion = title.Config?.sbv_space
            If nameRegion Is Nothing OrElse nameRegion.Get_Dx <= 0 OrElse nameRegion.Get_Dy <= 0 Then msg_error.Add("Chưa chọn vùng Tên bản vẽ.")
            If numberRegion Is Nothing OrElse numberRegion.Get_Dx <= 0 OrElse numberRegion.Get_Dy <= 0 Then msg_error.Add("Chưa chọn vùng Số bản vẽ.")
        End If
        If msg_error.Count = 0 Then
            Try
                Create_Fields(title, title.DrawingStartNumber)
            Catch ex As Exception
                msg_error.Add(ex.Message)
            End Try
        End If
        If msg_error.Count = 0 Then Return True
        msg_error.Add("Hãy hoàn tất hai ô trong Lấy thông tin khung tên trước khi xuất.")
        Return False
    End Function

    ''' <summary>Tìm đúng chữ nguồn thuộc vai trò tên/số, dùng cho preview và làm sạch mẫu native trong database riêng.</summary>
    Public Shared Function Get_Replaced_Texts(title As cSTR_RCB_TitleBlockData, source As KCS_DrawingObjectData) As HashSet(Of cSTR_DrawingText)
        Dim result As New HashSet(Of cSTR_DrawingText)()
        For Each isName In New Boolean() {True, False}
            If isName AndAlso String.IsNullOrWhiteSpace(title.DrawingName) Then Continue For
            If title.UseDrawingTags Then
                Dim tagged = Create_Fields_Ex_Find_Tag_Text(title, source, isName)
                If tagged IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(tagged.text_string) Then result.Add(tagged)
            Else
                Dim region = title.Config.sbv_space
                If isName Then region = title.Config.tbv_space
                If region Is Nothing OrElse region.Get_Dx <= 0 OrElse region.Get_Dy <= 0 Then Continue For
                Dim factor = title.Config.outer_frame.Get_Dx / title.SourceBounds.Get_Dx
                For Each caption In source.OfType(Of cSTR_DrawingText)()
                    Dim point As New cSTR_Point((caption.insertPoint.X - title.SourceBounds.X1) * factor, (caption.insertPoint.Y - title.SourceBounds.Y1) * factor)
                    If point.X >= region.X1 AndAlso point.X <= region.X2 AndAlso point.Y >= region.Y1 AndAlso point.Y <= region.Y2 Then result.Add(caption)
                Next
            End If
        Next
        Return result
    End Function

    ''' <summary>Ghép tag theo điểm trích từ chính ATTRIB. Mẫu hình học cũ chỉ dùng giá trị chữ khi xác định được duy nhất.</summary>
    Private Shared Function Create_Fields_Ex_Find_Tag_Text(title As cSTR_RCB_TitleBlockData, source As KCS_DrawingObjectData, isName As Boolean,
                                                          Optional ByRef baseline As cSTR_Line = Nothing) As cSTR_DrawingText
        Dim tag = title.DrawingNumberTag
        If isName Then tag = title.DrawingNameTag
        If String.IsNullOrWhiteSpace(tag) Then Return Nothing
        Dim block = source.OfType(Of cSTR_DrawingBlock)().SingleOrDefault(Function(item) item.attribute IsNot Nothing AndAlso item.attribute.Keys.Contains(tag, StringComparer.OrdinalIgnoreCase))
        If block Is Nothing Then Throw New InvalidOperationException("Không tìm thấy tag ATT " & tag & " trong khung tên.")
        Dim actualTag = block.attribute.Keys.First(Function(key) String.Equals(key, tag, StringComparison.OrdinalIgnoreCase))
        Dim value = Convert.ToString(block.attribute(actualTag), CultureInfo.InvariantCulture)
        Dim texts = source.OfType(Of cSTR_DrawingText)().Where(Function(item) String.Equals(item.text_string, value, StringComparison.Ordinal))
        baseline = Nothing
        If title.AttributeBaselines IsNot Nothing Then title.AttributeBaselines.TryGetValue(tag.ToUpperInvariant(), baseline)
        If baseline IsNot Nothing Then
            Dim x = title.SourceBounds.X1 + baseline.X2
            Dim y = title.SourceBounds.Y1 + baseline.Y2
            texts = texts.Where(Function(item) item.insertPoint IsNot Nothing AndAlso Math.Abs(item.insertPoint.X - x) <= 0.001D AndAlso Math.Abs(item.insertPoint.Y - y) <= 0.001D)
        End If
        Dim matches = texts.Take(2).ToList()
        If matches.Count <> 1 OrElse (baseline Is Nothing AndAlso String.IsNullOrWhiteSpace(value)) Then
            Throw New InvalidOperationException("Không xác định duy nhất vị trí tag ATT " & tag & ". Hãy chọn vùng tên/số trực tiếp trên mẫu.")
        End If
        Return matches(0)
    End Function

    ''' <summary>Điền tại vị trí ATT hoặc xếp dòng chữ trong vùng được chọn, giữ chiều cao chữ cấu hình và kiểm tra vừa ô.</summary>
    Private Shared Sub Create_Fields_Ex_Add(result As KCS_DrawingObjectData, title As cSTR_RCB_TitleBlockData, source As KCS_DrawingObjectData, isName As Boolean, value As String)
        If String.IsNullOrWhiteSpace(value) Then Return
        If title.UseDrawingTags Then
            Dim baseline As cSTR_Line = Nothing
            Dim tagged = Create_Fields_Ex_Find_Tag_Text(title, source, isName, baseline)
            If tagged Is Nothing Then Return
            Dim copy As New KCS_DrawingObjectData From {tagged}
            Dim caption = DirectCast(clsRCB_DrawingXData.Copy_Drawing(copy)(0), cSTR_DrawingText)
            caption.text_string = value.Trim()
            If baseline IsNot Nothing AndAlso (baseline.X1 <> baseline.X2 OrElse baseline.Y1 <> baseline.Y2) Then
                Dim baselineCenter = baseline.Get_MidPoint()
                caption.insertPoint = New cSTR_Point(title.SourceBounds.X1 + baselineCenter.X, title.SourceBounds.Y1 + baselineCenter.Y)
                caption.hAlign = ENUM_TextHAlign.Center
                'FIT lưu hệ số kéo của chuỗi cũ. Đo lại tên/số mới và giới hạn theo chiều dài hai điểm căn.
                Dim textWidth = caption.Get_FormattedText().WidthIncludingTrailingWhitespace
                caption.width_factor = CDbl(kcs_common.clsSYS_VAR.SYS_CAD_TextWF)
                If textWidth > 0 Then caption.width_factor = Math.Min(caption.width_factor, CDbl(baseline.Get_L()) / textWidth)
            End If
            result.Add(caption)
            Return
        End If
        Dim region = title.Config.sbv_space
        Dim height = title.Config.sbv_textHeight
        If isName Then
            region = title.Config.tbv_space
            height = title.Config.tbv_textHeight
        End If
        If region Is Nothing OrElse region.Get_Dx <= 0 OrElse region.Get_Dy <= 0 Then Return
        If height <= 0 Then Throw New InvalidOperationException("Chiều cao chữ khung tên phải lớn hơn 0.")
        Dim factor = title.Config.outer_frame.Get_Dx / title.SourceBounds.Get_Dx
        Dim probe As New cSTR_DrawingText With {.insertPoint = New cSTR_Point(), .height = CDbl(height), .text_string = value.Trim()}
        Dim maxWidth = CDbl(region.Get_Dx)
        Dim lines As New List(Of String)()
        Dim line As String = ""
        For Each word In value.Trim().Split(New Char() {" "c, ChrW(13), ChrW(10)}, StringSplitOptions.RemoveEmptyEntries)
            Dim candidate = word
            If line.Length > 0 Then candidate = line & " " & word
            probe.text_string = candidate
            If probe.Get_FormattedText().WidthIncludingTrailingWhitespace * probe.width_factor > maxWidth Then
                If line.Length = 0 Then Throw New InvalidOperationException("Tên/số bản vẽ quá dài so với vùng đã chọn.")
                lines.Add(line)
                line = word
                probe.text_string = line
                If probe.Get_FormattedText().WidthIncludingTrailingWhitespace * probe.width_factor > maxWidth Then Throw New InvalidOperationException("Tên/số bản vẽ quá dài so với vùng đã chọn.")
            Else
                line = candidate
            End If
        Next
        If line.Length > 0 Then lines.Add(line)
        Dim lineHeight = height * 1.6D
        If lines.Count * lineHeight > region.Get_Dy Then Throw New InvalidOperationException("Vùng tên/số bản vẽ chưa đủ chiều cao cho nội dung đã nhập.")
        Dim center = region.Get_MidPoint()
        For index = 0 To lines.Count - 1
            Dim paperY = center.Y + (CDec(lines.Count - 1) / 2D - index) * lineHeight
            Dim point As New cSTR_Point(title.SourceBounds.X1 + center.X / factor, title.SourceBounds.Y1 + paperY / factor)
            result.Add_Text(point, lines(index), CDbl(height / factor), 0, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.TEXT)
        Next
    End Sub
End Class