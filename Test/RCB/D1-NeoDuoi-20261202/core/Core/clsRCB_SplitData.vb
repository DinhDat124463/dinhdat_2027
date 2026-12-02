Imports System.Windows
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE

''' <summary>Dữ liệu riêng của việc chia bản vẽ, không thay đổi model hoặc thanh thép nguồn.</summary>
Public Class clsRCB_SplitData
    ''' <summary>Bản chia native được lưu theo tầng trong JSON dự án.</summary>
    Public Class SavedFloorSplit
        ''' <summary>Bản 3 dùng mốc hình học 25. Bản 4 giữ cả chi tiết các lớp nối trong khung của đoạn.</summary>
        Public Const CurrentVersion As Integer = 4
        Public Property Version As Integer
        Public Property SourceKey As String
        Public Property Payload As String
        Public Property PayloadHash As String
    End Class
    ''' <summary>Chọn vị trí ngắt tại trục định vị hoặc theo bề rộng khung bằng thuật toán chia tự do cũ.</summary>
    Public Enum SplitMethod
        ''' <summary>Tự chọn trong các trục nội bộ, không ngắt giữa nhịp.</summary>
        At_Axis = 0
        ''' <summary>Tự chọn điểm ngắt theo khung, chữ DIM và chiều dài thép; có thể ngắt giữa nhịp.</summary>
        Free = 1
    End Enum

    ''' <summary>Các cách xếp hình dọc và mặt cắt ngang trong vùng vẽ.</summary>
    Public Enum SplitArrangement
        ''' <summary>Xếp hết mặt đứng trong lượt chia rồi xếp mỗi mặt cắt nguồn một lần.</summary>
        Elevation_Then_Sections = 0
        ''' <summary>Xếp mặt đứng và các mặt cắt tương ứng, ưu tiên bên phải cùng dòng.</summary>
        Sections_With_Elevation = 1
        ''' <summary>Giá trị dữ liệu cũ, chuyển sang Sections_With_Elevation khi nhận thiết lập.</summary>
        Sections_Beside_Full_Elevation = 2
    End Enum

    ''' <summary>Đọc lựa chọn ghép từ cả thiết lập mới và thiết lập thứ ba trong bản cũ.</summary>
    Friend Shared Function Get_Split_Arrangement(arrangement As SplitArrangement) As SplitArrangement
        If arrangement = SplitArrangement.Sections_Beside_Full_Elevation Then Return SplitArrangement.Sections_With_Elevation
        Return arrangement
    End Function

    ''' <summary>Cấu hình ứng dụng lưu B/H theo mm mô hình và Scale theo mẫu số tỷ lệ khung. Thiết lập lõi dùng B × Scale và H × Scale để lấy kích thước mm mô hình.</summary>
    Public Class SplitSettings
        ''' <summary>Dùng sức chứa hình học của khung để xác định số dòng trong lượt chia.</summary>
        Friend Const AutomaticRowLimit As Integer = Integer.MaxValue

        ''' <summary>Tạo cấu hình không gian vẽ mặc định của ứng dụng theo mm mô hình, tương đương khổ A3 ở 1:25.</summary>
        Public Shared Function Create_Drawing_Space_Default() As SplitSettings
            Return New SplitSettings With {.B = 10500D, .H = 7425D, .Scale = 25, .Margin = 0D, .MaxRows = AutomaticRowLimit}
        End Function

        ''' <summary>Đọc mẫu số khung từ cấu hình ứng dụng. Giá trị 1 của cấu hình cũ dùng tỷ lệ dựng chung của dự án.</summary>
        Friend Function Get_Drawing_Space_Scale(drawingScale As Integer) As Integer
            If Scale = 1 AndAlso Not IsExplicitUnitScale AndAlso drawingScale > 1 Then Return drawingScale
            Return Scale
        End Function

        ''' <summary>Phân biệt tỷ lệ in 1:1 do người dùng nhập với giá trị 1 đại diện tỷ lệ dự án trong tệp cũ.</summary>
        <Newtonsoft.Json.JsonProperty(DefaultValueHandling:=Newtonsoft.Json.DefaultValueHandling.Ignore)>
        Public Property IsExplicitUnitScale As Boolean
        Public Property Place_Full_In_Frame As Boolean
        ''' <summary>Cờ phiên chia lại trong khung chung: giữ cách tìm điểm chia nhưng bố trí một đoạn kèm mặt cắt cho mỗi vùng nguồn.</summary>
        <Newtonsoft.Json.JsonIgnore>
        Public Property GroupSectionsWithEachPart As Boolean
        ''' <summary>Mẫu số tỷ lệ khung chứa trước khi đổi B/H sang đơn vị dựng hình; chỉ dùng trong phiên dựng, không thay tỷ lệ hình dầm hoặc JSON thiết lập cũ.</summary>
        <Newtonsoft.Json.JsonIgnore>
        Public Property SpaceScale As Integer
        ''' <summary>Cách chọn điểm ngắt được lưu cùng cấu hình; chưa có lựa chọn thì dùng tại trục định vị.</summary>
        Public Property Method As SplitMethod = SplitMethod.At_Axis
        ''' <summary>Bề rộng mm mô hình trong cấu hình ứng dụng. Với thiết lập đã chuyển cho lõi, B × Scale là bề rộng mm mô hình.</summary>
        Public Property B As Decimal = 420D
        ''' <summary>Chiều cao mm mô hình trong cấu hình ứng dụng. Với thiết lập đã chuyển cho lõi, H × Scale là chiều cao mm mô hình.</summary>
        Public Property H As Decimal = 297D
        ''' <summary>Mẫu số tỷ lệ khung trong cấu hình ứng dụng, độc lập với B/H. Sau khi chuyển cho lõi, Scale là tỷ lệ dựng hình.</summary>
        Public Property Scale As Integer = 25
        ''' <summary>Lề của API lõi/JSON cũ; luồng nhập không gian vẽ ở Main dùng 0 và không còn ô nhập lề.</summary>
        Public Property Margin As Decimal = 25D
        ''' <summary>Giá trị khoảng hở cũ giữ để tương thích JSON; không dùng khi bố trí theo khoảng cố định một ô góc.</summary>
        Public Property Gap As Decimal = 0D
        ''' <summary>Cách xếp hình dọc và mặt cắt; mặc định xếp lần lượt như SFDe cũ, kể cả khi JSON chưa có trường này.</summary>
        Public Property Arrangement As SplitArrangement = SplitArrangement.Elevation_Then_Sections
        ''' <summary>Giới hạn dòng cho API lõi và dữ liệu cũ. AutomaticRowLimit để bộ xếp tính theo phần còn trống của khung.</summary>
        Public Property MaxRows As Integer = 2
    End Class

    ''' <summary>Một lát cắt bản vẽ nguồn và phép dịch đến dòng đích, đơn vị mm mô hình.</summary>
    Public Class SplitPart
        Public Property FramedScale As Integer
        ''' <summary>Preview riêng của nội dung đoạn đã cắt/bố trí; chỉ đọc sau khi nhận kết quả.</summary>
        Public Property Source As KCS_DrawingObjectData
        ''' <summary>Nội dung riêng đã cắt và bố trí theo đoạn, giữ DIM thật để xuất KSD; Source là preview của chính nội dung này.</summary>
        Public Property NativeDrawing As KCS_DrawingObjectData
        ''' <summary>Nhãn tên riêng và nét ngắt của đoạn trong tọa độ nguồn; vẽ theo Offset, ngoài clip nội dung và cùng palette hiện hành.</summary>
        Public Property Annotations As New KCS_DrawingObjectData()
        ''' <summary>Lát X gốc dùng xác định điểm chia/mặt cắt; chỉ clip khi chưa có NativeDrawing. Rect.Top là Y nhỏ nhất trong hệ mô hình Y hướng lên.</summary>
        Public Property Clip As Rect
        ''' <summary>Độ dịch từ nguồn đến vị trí đặt.</summary>
        Public Property Offset As cSTR_Point
        ''' <summary>Bounds nội dung thực sau bố trí, gồm tên/nét ngắt rồi nới 100 mm mỗi cạnh một lần; giữ nguyên khi căn tiêu đề theo khung chung, không gồm dấu góc.</summary>
        Public Property Bounds As Rect
        ''' <summary>Khung trình bày làm đều trong từng vùng sau bố trí, dùng căn tâm tiêu đề và kiểm tra vùng nhìn; không dùng để chia, xếp chỗ hoặc dịch hình dầm.</summary>
        Public Property DisplayBounds As Rect = Rect.Empty
        ''' <summary>Tên dầm sở hữu đoạn.</summary>
        Public Property BeamName As String
        ''' <summary>Chỉ số vùng đặt hình dọc, bắt đầu từ 0; -1 khi chưa bố trí.</summary>
        Public Property RegionIndex As Integer = -1
        ''' <summary>Các mặt cắt nguồn tương ứng với khoảng X của đoạn; cùng một nguồn được chia sẻ giữa các đoạn sử dụng.</summary>
        Public Property Sections As New List(Of SplitSection)()
    End Class

    ''' <summary>Mặt cắt độc lập gồm primitive và bounds toàn bộ nội dung đã nới 100 mm mỗi cạnh; không phải block, không cắt bằng XClip và không dùng ô chữ nhật quy ước để xếp chỗ.</summary>
    Public Class SplitSection
        ''' <summary>Thứ tự khung chứa mặt cắt của riêng dầm, giữ nguyên khi lọc hoặc đổi vị trí hiển thị.</summary>
        Public Property ScaleFrameIndex As Integer = -1
        Public Property FramedScale As Integer
        Public Property SectionKey As String
        ''' <summary>Gối giữa sở hữu hình nối, đánh từ 0 theo model. Mặt cắt ngang thông thường có giá trị 0.</summary>
        <Newtonsoft.Json.JsonProperty(DefaultValueHandling:=Newtonsoft.Json.DefaultValueHandling.Ignore)>
        Public Property JoinSupportIndex As Integer
        ''' <summary>Dầm sở hữu mặt cắt, dùng phân biệt cùng ký hiệu ở các dầm khác nhau.</summary>
        Public Property BeamId As Integer
        ''' <summary>Tên dầm sở hữu, dùng báo lỗi và kiểm tra bố trí.</summary>
        Public Property BeamName As String
        ''' <summary>Số hiệu nhóm mặt cắt trong chính dầm sở hữu.</summary>
        Public Property SectionId As Integer
        ''' <summary>Primitive nguồn đầy đủ của mặt cắt, chỉ đọc và dùng chung giữa các vùng.</summary>
        Public Property Drawing As KCS_DrawingObjectData
        ''' <summary>Bounds toàn bộ mặt cắt nguồn gồm hình, tên, DIM và ghi chú, đã nới 100 mm mỗi cạnh đúng một lần theo tọa độ mô hình, không nhân tỷ lệ hoặc lấy khung ô quy ước.</summary>
        Public Property SourceBounds As Rect
        ''' <summary>Độ dịch từ tọa độ nguồn đến vị trí đặt; Nothing với nguồn chưa bố trí.</summary>
        Public Property Offset As cSTR_Point
        ''' <summary>Bounds nội dung đã nới 100 mm sau dịch, giữ kích thước thật; không gồm phần khung trình bày làm đều hoặc ô góc.</summary>
        Public Property Bounds As Rect
        ''' <summary>Khung trình bày theo bề rộng thật và chiều cao chung từng hàng mặt cắt, dùng vẽ nét Hidden và đặt dấu góc; không thay kích thước hoặc hình học nguồn.</summary>
        Public Property DisplayBounds As Rect = Rect.Empty
        ''' <summary>Vùng hình dọc yêu cầu mặt cắt, bắt đầu từ 0; cách tuần tự lưu vùng đầu tiên sử dụng nguồn, cách ghép lưu đúng vùng cần mặt cắt.</summary>
        Public Property OriginRegionIndex As Integer = -1
        ''' <summary>Vùng thực tế đặt mặt cắt; có thể khác vùng yêu cầu khi thiếu chỗ.</summary>
        Public Property RegionIndex As Integer = -1
        ''' <summary>Vùng nguồn yêu cầu bản sao mặt cắt khi xếp ghép. Cách tuần tự dùng -1.</summary>
        Public Property SourceRegionIndex As Integer = -1
    End Class

    ''' <summary>Bản chụp phần chia của một dầm, giữ tọa độ tuyệt đối và chỉ số vùng cục bộ để thay riêng mà không dịch dầm khác.</summary>
    Public Class SplitBeamLayout
        ''' <summary>Thiết lập tìm điểm chia trước khi đổi cách đặt cụm trong khung chung; giữ thuật toán cắt native khi chia lại.</summary>
        Public Property PlanningSettings As SplitSettings
        ''' <summary>Đầu vào độc lập của lần chia đã nhận, dùng dựng lại phần từ khung đổi tỷ lệ.</summary>
        <Newtonsoft.Json.JsonIgnore>
        Public Property SourceContext As clsSYS_VAR.cSTR_RCB_ScheduleRequest
        ''' <summary>Mẫu số hiệu lực = tỷ lệ triển khai × hệ số khung theo chỉ số vùng; Decimal giữ hệ số lẻ. Không có khóa thì hệ số 1 theo SpaceScale của Settings.</summary>
        Public Property SpaceScales As New Dictionary(Of Integer, Decimal)()
        ''' <summary>Định danh dầm trong tầng.</summary>
        Public Property BeamId As Integer
        ''' <summary>Giá trị tương thích bản chụp cũ, luôn bằng 1 trong kết quả mới và không còn điều khiển kích thước khung.</summary>
        Public Property FrameScale As Decimal = 1D
        ''' <summary>Thiết lập giấy B/H và tỷ lệ hiệu lực của đúng dầm nguồn.</summary>
        Public Property Settings As SplitSettings
        ''' <summary>Kết quả riêng đã đặt ở tọa độ tuyệt đối; không chứa danh sách bản chụp con.</summary>
        Public Property Layout As SplitResult
    End Class

    ''' <summary>Khung dùng chung và quan hệ với các vùng nguồn để chọn, đổi hệ số và ghi nhớ theo dầm.</summary>
    Public Class SplitFrame
        ''' <summary>ID dầm đầu tiên trong khung, dùng cùng chỉ số âm để chọn khung chung.</summary>
        Public Property BeamId As Integer
        ''' <summary>Chỉ số chọn âm, phân biệt khung chung với chỉ số vùng cục bộ không âm.</summary>
        Public Property Key As Integer
        ''' <summary>Bounds khung chung trong tọa độ mô hình Y hướng lên.</summary>
        Public Property Bounds As Rect
        ''' <summary>Các khóa vùng nguồn của những cụm được xếp vào khung; phục vụ chia lại và lưu hệ số.</summary>
        Public Property Members As New List(Of Tuple(Of Integer, Integer))()
        ''' <summary>Tỷ lệ khung tên, độc lập với tỷ lệ hình của từng dầm.</summary>
        Public Property Scale As Integer
        ''' <summary>Hệ số kích thước khung so với khung gốc.</summary>
        Public Property Factor As Decimal
    End Class

    ''' <summary>Thu nguyên nhân cuối của từng dầm trong một lượt chia trên Main, kể cả khi cả lượt thất bại.</summary>
    Friend NotInheritable Class SplitFailureReport
        ''' <summary>Tên theo thứ tự nhận kết quả, nguyên nhân gọn và hệ số khung thực sự đã thử.</summary>
        Private ReadOnly _beams As New List(Of (Name As String, Reason As String, Factor As Decimal))()

        ''' <summary>Số dầm bị bỏ qua trong phạm vi yêu cầu, gồm cả đề xuất tăng khung bị từ chối.</summary>
        Friend ReadOnly Property Count As Integer
            Get
                Return _beams.Count
            End Get
        End Property

        ''' <summary>Ghi một lần khi dầm bị loại; giữ nguyên nguyên nhân lạ và rút gọn các chẩn đoán hình học nhiều dòng.</summary>
        Friend Sub Add_Beam(name As String, detail As String, Optional factor As Decimal = 0D)
            Dim reason As String = String.Empty
            If Not String.IsNullOrWhiteSpace(detail) Then
                reason = detail.Trim().Split({ChrW(13), ChrW(10)}, StringSplitOptions.RemoveEmptyEntries)(0).Trim()
            End If
            For Each prefix In {"Không chia được bản vẽ dầm: ", "Dầm " & name & ": "}
                If reason.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) Then reason = reason.Substring(prefix.Length).Trim()
            Next
            If reason.StartsWith("Không tìm được cách chia tại trục định vị", StringComparison.Ordinal) Then
                reason = "Chia tại trục không vừa khung."
            ElseIf reason.StartsWith("Bounds sau nới cao ", StringComparison.Ordinal) Then
                reason = "Chiều cao mặt đứng vượt vùng vẽ."
            ElseIf reason.StartsWith("Bounds mặt cắt ", StringComparison.Ordinal) Then
                reason = "Mặt cắt vượt vùng vẽ."
            ElseIf reason.StartsWith("Đoạn ", StringComparison.Ordinal) AndAlso reason.Contains(" sau bố trí/nới bounds ") Then
                reason = "Đoạn mặt đứng vượt vùng vẽ."
            ElseIf reason.StartsWith("Không tìm thấy hình mặt cắt ", StringComparison.Ordinal) Then
                reason = "Thiếu hình mặt cắt ngang."
            ElseIf reason.StartsWith("Chưa tìm được cách chia vừa vùng, giữ chữ DIM", StringComparison.Ordinal) Then
                reason = "Không tìm được điểm cắt tự do vừa khung và giữ đủ DIM, cốt thép."
            ElseIf String.IsNullOrWhiteSpace(reason) Then
                reason = "Không dựng được bản chia."
            End If
            _beams.Add((name, reason, factor))
        End Sub

        ''' <summary>Trả nguyên nhân đã rút gọn theo tên dầm của một tầng, dùng ghép với ID dầm khi lưu trạng thái lỗi.</summary>
        Friend Function Get_Beam_Errors() As Dictionary(Of String, String)
            Dim errors As New Dictionary(Of String, String)(StringComparer.Ordinal)
            For Each beam In _beams
                errors(beam.Name) = beam.Reason
            Next
            Return errors
        End Function

        ''' <summary>Ghép một dòng cho mỗi nguyên nhân vào danh sách của thao tác; chỉ ghi hệ số khi cả nhóm đã thử cùng mức.</summary>
        Friend Sub Append_Messages(placedCount As Integer, msg_error As List(Of String))
            If Count = 0 Then Return
            msg_error.Insert(0, $"Đã xếp {placedCount} dầm. Bỏ qua {Count} dầm.")
            Dim shownNames As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Dim groups = _beams.GroupBy(Function(beam) beam.Reason, StringComparer.OrdinalIgnoreCase)
            For Each group In groups
                Dim names = group.Select(Function(beam) beam.Name).Where(Function(name) shownNames.Add(name)).ToList()
                If names.Count = 0 Then Continue For
                Dim reason = group.Key
                Dim factor = group.First().Factor
                If reason = "Chia tại trục không vừa khung." AndAlso factor > 0D AndAlso group.All(Function(beam) beam.Factor = factor) Then
                    reason = "Chia tại trục không vừa khung dù đã thử đến ×" & factor.ToString("0.00", Globalization.CultureInfo.GetCultureInfo("vi-VN")) & "."
                End If
                msg_error.Add(String.Join(", ", names) & " — " & reason)
            Next
        End Sub
    End Class

    ''' <summary>Kết quả chia nguồn và bố trí chung, giữ bản chụp theo dầm để chia lại mà không sửa model.</summary>
    Public Class SplitResult
        ''' <summary>Phân biệt bản chia theo bound và danh sách vùng nguồn tương ứng với bản chụp cũ.</summary>
        Public Property UsesBoundLayout As Boolean
        ''' <summary>Các khung dùng chung theo thứ tự đọc; rỗng với kết quả một dầm kiểu cũ.</summary>
        Public Property SharedFrames As New List(Of SplitFrame)()
        ''' <summary>Vị trí xuất theo dầm trong khung chung; BeamLayouts vẫn giữ bản chụp nguồn phục vụ chia lại.</summary>
        Public Property PackedBeamLayouts As New List(Of SplitBeamLayout)()
        ''' <summary>Các phần chia độc lập của từng dầm, dùng khi lọc hoặc sửa bố cục đã nhận.</summary>
        Public Property BeamLayouts As New List(Of SplitBeamLayout)()
        ''' <summary>Primitive bản vẽ gốc đầy đủ, gồm mặt cắt và đầu tầng; giữ nguyên tọa độ để hiển thị đối chiếu, không áp phép dịch hoặc clip của đoạn.</summary>
        Public Property OriginalDrawing As New KCS_DrawingObjectData()
        ''' <summary>Các lát cắt theo thứ tự dầm và đầu đến cuối.</summary>
        Public Property Parts As New List(Of SplitPart)()
        ''' <summary>Mặt cắt đã đặt độc lập: cách tuần tự mỗi nguồn một lần cho cả dầm; cách ghép mỗi nguồn một lần trong mỗi vùng hình dọc yêu cầu.</summary>
        Public Property Sections As New List(Of SplitSection)()
        ''' <summary>Các khung hiển thị theo thứ tự đọc; khung chung xuất hiện một lần dù chứa nhiều dầm.</summary>
        Public Property Regions As New List(Of Rect)()
        ''' <summary>Khung vùng, bounds trình bày đã làm đều và dấu góc; không có đường phân dòng ngang và không dùng để tính chỗ đặt.</summary>
        Public Property Guides As New KCS_DrawingObjectData()
        ''' <summary>Bounds dùng Zoom Extents, gồm bản gốc, các vùng chia và dấu góc ngoài.</summary>
        Public Property Bounds As Rect = Rect.Empty
        ''' <summary>Tổng số khung hiển thị; nhiều dầm được ghép chung khung theo phần chiếm chỗ thực.</summary>
        Public Property RegionCount As Integer
        ''' <summary>Số dầm hình dọc đã chia và nhận đầy đủ kết quả.</summary>
        Public Property SuccessfulBeamCount As Integer
        ''' <summary>Số dầm lỗi bị bỏ qua; lý do trả qua msg_error của thao tác chia.</summary>
        Public Property SkippedBeamCount As Integer
    End Class
End Class
