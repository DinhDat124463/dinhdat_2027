Imports System.Globalization
Imports System.IO
Imports Newtonsoft.Json.Linq
Imports kcs_common.KCS_CTK_FileService
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE

Namespace CTK
    ''' <summary>Dựng hình thanh CTK từ tọa độ và màu entity/layer của DWG TK_*; chỉ thay giá trị attribute, không kéo giãn hình theo kích thước gia công.</summary>
    Public NotInheritable Class clsCTK_Render
        ''' <summary>Bộ mẫu nhúng chỉ đọc, nạp đúng một lần an toàn giữa các luồng; không phụ thuộc DWG, AutoCAD hoặc cấu hình máy lúc chạy.</summary>
        Private Shared ReadOnly Templates As New Lazy(Of JObject)(AddressOf Try_Render_Ex_Load_Templates)

        ''' <summary>Dựng riêng hình thanh theo Type_ID CTK tại gốc block và tỷ lệ đồng dạng; tọa độ/kích thước nguồn tính bằng mm, không đổi dữ liệu thanh.</summary>
        ''' <param name="insertPoint">Gốc block TK_*: bên trái dòng số liệu, cách mép trái toàn bảng 15 đơn vị; Y là đáy dòng.</param>
        Public Shared Function Try_Render(row As cSTR_CTK_Info, insertPoint As cSTR_Point, scale As Decimal, ByRef result As KCS_DrawingObjectData, msg_error As List(Of String)) As Boolean
            result = Nothing
            msg_error.Clear()
            If row Is Nothing Then
                msg_error.Add("Chưa có dữ liệu thanh thép CTK.")
                Return False
            End If
            Return Try_Render_Block(Try_Render_Ex_Get_Block_Name(row.Type_ID), row, insertPoint, scale, result, msg_error)
        End Function

        ''' <summary>Dựng hình và chữ kích thước của một block TK_* tường minh; không lấy đường khung bảng, cột số hiệu hoặc các cột khối lượng trong block.</summary>
        Public Shared Function Try_Render_Block(blockName As String, row As cSTR_CTK_Info, insertPoint As cSTR_Point, scale As Decimal, ByRef result As KCS_DrawingObjectData, msg_error As List(Of String)) As Boolean
            result = Nothing
            msg_error.Clear()
            If row Is Nothing OrElse insertPoint Is Nothing OrElse scale <= 0D Then
                msg_error.Add("Dữ liệu thanh, điểm chèn hoặc tỷ lệ hình CTK không hợp lệ.")
                Return False
            End If
            Try
                Dim template = Try_Render_Ex_Get_Template(blockName)
                Dim drawing As New KCS_DrawingObjectData()
                For Each entity As JObject In DirectCast(template("Entities"), JArray)
                    Dim kind = entity.Value(Of String)("Kind")
                    Dim item As cSTR_DrawingObject
                    Select Case kind
                        Case "Line"
                            Dim points = Try_Render_Ex_Transform_Points(DirectCast(entity("Points"), JArray), insertPoint, scale)
                            item = drawing.Add_Line(points(0), points(1), ENUM_DrawingObjectLayer.THONGKE)
                        Case "Polyline"
                            Dim points = Try_Render_Ex_Transform_Points(DirectCast(entity("Points"), JArray), insertPoint, scale)
                            Dim polyline As New cSTR_DrawingPolyline With {.points = points, .is_closed = entity.Value(Of Boolean)("Closed"), .layer = ENUM_DrawingObjectLayer.THONGKE}
                            drawing.Add(polyline)
                            item = polyline
                        Case "Text"
                            Dim tag = entity.Value(Of String)("Tag")
                            Dim value = entity.Value(Of String)("Text")
                            If Not String.IsNullOrEmpty(tag) Then value = Try_Render_Ex_Get_Value(row, tag)
                            If String.IsNullOrEmpty(value) Then Continue For
                            Dim text = Try_Render_Ex_Text(entity, value, insertPoint, scale)
                            drawing.Add(text)
                            item = text
                        Case Else
                            Throw New InvalidDataException("Mẫu CTK có primitive chưa hỗ trợ: " & kind & ".")
                    End Select
                    Try_Render_Ex_Apply_Color(item, entity)
                    item.is_ForSelectObject = False
                    item.xdata = "RCB_CTK_" & blockName & "_" & entity.Value(Of String)("Tag")
                Next
                result = drawing
                Return True
            Catch ex As Exception
                msg_error.Add("Không dựng được hình thanh " & blockName & ": " & ex.Message)
                Return False
            End Try
        End Function

        ''' <summary>Giữ màu ACI hiệu lực đã tra từ entity/layer trong DWG; layer trình bày CTK giữ riêng để palette Main không đổi màu nét thép của mẫu.</summary>
        Private Shared Sub Try_Render_Ex_Apply_Color(item As cSTR_DrawingObject, entity As JObject)
            Dim colorIndex = entity.Value(Of Integer)("ResolvedColorIndex")
            item.color_index_cad = colorIndex
            item.layer_cad = entity.Value(Of String)("Layer")
            Select Case colorIndex
                Case 1
                    item.stroke_color = ENUM_Color.Red
                Case 2
                    item.stroke_color = ENUM_Color.Yellow
                Case 3
                    item.stroke_color = ENUM_Color.Lime
                Case 4
                    item.stroke_color = ENUM_Color.byInput
                    item.stroke_color_byInput = System.Windows.Media.Colors.Cyan
                Case 5
                    item.stroke_color = ENUM_Color.Blue
                Case 6
                    item.stroke_color = ENUM_Color.Magenta
                Case 7
                    item.stroke_color = ENUM_Color.White
                Case Else
                    Throw New InvalidDataException("Màu ACI chưa có trong bộ mẫu CTK: " & colorIndex.ToString(CultureInfo.InvariantCulture) & ".")
            End Select
            If TypeOf item Is cSTR_DrawingText AndAlso item.stroke_color = ENUM_Color.byInput Then
                Throw New InvalidDataException("Chữ màu cyan cần hỗ trợ RGB; bộ mẫu hình TK hiện tại chỉ có chữ màu vàng.")
            End If
        End Sub

        ''' <summary>Lấy chiều cao dòng 9 hoặc 18 từ khung block nguồn để caller chừa đúng chỗ; kiểu không có mẫu phát sinh lỗi cho thao tác render cha thu thập.</summary>
        Friend Shared Function Get_Row_Height(typeId As Integer) As Decimal
            Return Try_Render_Ex_Get_Template(Try_Render_Ex_Get_Block_Name(typeId)).Value(Of Decimal)("Height")
        End Function

        ''' <summary>Giữ ánh xạ CTK dùng chung: Type_ID + 1; Type 67 xoắn dùng riêng TK_67, Type -1 dùng TK_0.</summary>
        Private Shared Function Try_Render_Ex_Get_Block_Name(typeId As Integer) As String
            If typeId = 67 Then Return "TK_67"
            Return "TK_" & (CLng(typeId) + 1L).ToString(CultureInfo.InvariantCulture)
        End Function

        ''' <summary>Đọc bộ mẫu JSON nhúng đã trích từ DWG; trả đối tượng chỉ dùng nội bộ và không sửa sau khi nạp.</summary>
        Private Shared Function Try_Render_Ex_Load_Templates() As JObject
            Using stream = GetType(clsCTK_Render).Assembly.GetManifestResourceStream("kcs_rcb_core.CTK.TK_Shapes.json")
                If stream Is Nothing Then Throw New InvalidDataException("Không tìm thấy tài nguyên hình CTK nhúng trong core.")
                Using reader As New StreamReader(stream)
                    Dim document = JObject.Parse(reader.ReadToEnd())
                    Return DirectCast(document("Blocks"), JObject)
                End Using
            End Using
        End Function

        ''' <summary>Tra đúng tên block của bộ mẫu nhúng, không thay bằng hình gần giống khi thiếu mẫu.</summary>
        Private Shared Function Try_Render_Ex_Get_Template(blockName As String) As JObject
            If String.IsNullOrWhiteSpace(blockName) Then Throw New ArgumentException("Chưa có tên block TK_*.")
            Dim template = TryCast(Templates.Value(blockName), JObject)
            If template Is Nothing Then Throw New ArgumentException("Không có block " & blockName & " trong DWG mẫu.")
            Return template
        End Function

        ''' <summary>Đổi các điểm nguồn sang mm bản vẽ bằng cùng một tỷ lệ theo X/Y; giữ nguyên cung đã chia dây với sai số tối đa 0,0001 đơn vị mẫu.</summary>
        Private Shared Function Try_Render_Ex_Transform_Points(source As JArray, insertPoint As cSTR_Point, scale As Decimal) As List(Of cSTR_Point)
            Dim points As New List(Of cSTR_Point)()
            For Each point As JArray In source
                points.Add(New cSTR_Point(insertPoint.X + point(0).Value(Of Decimal)() * scale, insertPoint.Y + point(1).Value(Of Decimal)() * scale))
            Next
            Return points
        End Function

        ''' <summary>Giữ điểm căn, hướng xoay, chiều cao và hệ số rộng Arial của attribute DWG; ánh xạ căn Middle đặc biệt của DXF sang WPF.</summary>
        Private Shared Function Try_Render_Ex_Text(entity As JObject, value As String, insertPoint As cSTR_Point, scale As Decimal) As cSTR_DrawingText
            Dim position = DirectCast(entity("Position"), JArray)
            Dim point As New cSTR_Point(insertPoint.X + position(0).Value(Of Decimal)() * scale, insertPoint.Y + position(1).Value(Of Decimal)() * scale)
            Dim text As New cSTR_DrawingText With {.text_string = value, .insertPoint = point, .height = entity.Value(Of Double)("Height") * CDbl(scale), .width_factor = entity.Value(Of Double)("WidthFactor"), .rotate = entity.Value(Of Double)("Rotation"), .font_name = "Arial", .text_style_cad = entity.Value(Of String)("Style"), .layer = ENUM_DrawingObjectLayer.THONGKE}
            Select Case entity.Value(Of Integer)("HAlign")
                Case 1, 4
                    text.hAlign = ENUM_TextHAlign.Center
                Case 2
                    text.hAlign = ENUM_TextHAlign.Right
                Case Else
                    text.hAlign = ENUM_TextHAlign.Left
            End Select
            Select Case entity.Value(Of Integer)("VAlign")
                Case 1
                    text.vAlign = ENUM_TextVAlign.Bottom
                Case 2
                    text.vAlign = ENUM_TextVAlign.Middle
                Case 3
                    text.vAlign = ENUM_TextVAlign.Top
                Case Else
                    text.vAlign = ENUM_TextVAlign.Baseline
            End Select
            If entity.Value(Of Integer)("HAlign") = 4 Then text.vAlign = ENUM_TextVAlign.Middle
            Return text
        End Function

        ''' <summary>Lấy kích thước thực theo đúng tag của block; giá trị 0 để trống như bộ dựng CTK dùng chung, BUOC/SV là bước/số vòng thép xoắn.</summary>
        Private Shared Function Try_Render_Ex_Get_Value(row As cSTR_CTK_Info, tag As String) As String
            Dim value As Integer
            Select Case tag
                Case "L1", "BUOC"
                    value = row.L1
                Case "L2"
                    value = row.L2
                Case "L3"
                    value = row.L3
                Case "L4"
                    value = row.L4
                Case "L5"
                    value = row.L5
                Case "L6"
                    value = row.L6
                Case "L7"
                    value = row.L7
                Case "M"
                    value = row.M
                Case "R"
                    value = row.R
                Case "D"
                    value = row.D
                Case "H"
                    value = row.H
                Case "SV"
                    value = row.SL
                Case Else
                    Throw New InvalidDataException("Chưa ánh xạ số liệu cho tag CTK " & tag & ".")
            End Select
            If value = 0 Then Return String.Empty
            Return value.ToString(CultureInfo.CurrentCulture)
        End Function
    End Class
End Namespace
