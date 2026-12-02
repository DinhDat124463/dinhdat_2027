Imports System.Text
Imports Newtonsoft.Json

''' <summary>Định danh một entity thuộc một lần triển khai dầm; dữ liệu thuần dùng chung giữa RCB và ODA.</summary>
Public Class clsRCB_DrawingLink
    ''' <summary>ID dự án nguồn.</summary>
    Public Property ProjectId As String
    ''' <summary>ID tầng nguồn.</summary>
    Public Property FloorId As Integer
    ''' <summary>ID dầm trong tầng.</summary>
    Public Property BeamId As Integer
    ''' <summary>ID lần triển khai; giữ nguyên khi cập nhật.</summary>
    Public Property InstanceId As String
    ''' <summary>True chỉ với circle mốc gốc.</summary>
    Public Property BeamOrigin As Boolean
    ''' <summary>Dấu dữ liệu nguồn đã triển khai, không phụ thuộc vị trí MOVE trong CAD.</summary>
    Public Property SourceSignature As String
    ''' <summary>Tiền tố tách metadata liên kết khỏi XData nghiệp vụ sẵn có.</summary>
    Private Const Link_Marker As String = "|RCB_LINK_V1:"

    ''' <summary>Ghi liên kết sau XData chi tiết, thay riêng liên kết cũ nếu có.</summary>
    Public Function Write_Link(xdata As String) As String
        Dim detail As String = xdata
        If detail Is Nothing Then detail = String.Empty
        Dim index = detail.LastIndexOf(Link_Marker, StringComparison.Ordinal)
        If index >= 0 Then detail = detail.Substring(0, index)
        Return detail & Link_Marker & Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(Me)))
    End Function

    ''' <summary>Đọc và kiểm tra đủ bốn định danh; metadata hỏng không được nhận diện bằng tên/hình dạng.</summary>
    Public Shared Function Try_Read(xdata As String, ByRef link As clsRCB_DrawingLink) As Boolean
        link = Nothing
        If String.IsNullOrEmpty(xdata) Then Return False
        Dim index = xdata.LastIndexOf(Link_Marker, StringComparison.Ordinal)
        If index < 0 Then Return False
        Try
            Dim json = Encoding.UTF8.GetString(Convert.FromBase64String(xdata.Substring(index + Link_Marker.Length)))
            Dim candidate = JsonConvert.DeserializeObject(Of clsRCB_DrawingLink)(json)
            If candidate Is Nothing OrElse String.IsNullOrWhiteSpace(candidate.ProjectId) OrElse String.IsNullOrWhiteSpace(candidate.InstanceId) Then Return False
            If candidate.FloorId <= 0 OrElse candidate.BeamId <= 0 Then Return False
            link = candidate
            Return True
        Catch ex As Exception When TypeOf ex Is FormatException OrElse TypeOf ex Is JsonException
            Return False
        End Try
    End Function
End Class

''' <summary>Yêu cầu cập nhật các dầm đã lưu trong JSON dự án, không truyền bản nháp editor.</summary>
Public Class clsRCB_UpdateRequest
    ''' <summary>Đường dẫn JSON nguồn đã lưu thành công.</summary>
    Public Property Filename As String
    ''' <summary>ID dự án phải khớp tệp nguồn và XData DWG.</summary>
    Public Property ProjectId As String
    ''' <summary>Tầng của các dầm được chọn.</summary>
    Public Property FloorId As Integer
    ''' <summary>ID các dầm được chọn trong MainWindow.</summary>
    Public Property BeamIds As New List(Of Integer)()
    ''' <summary>Chỉ kiểm tra khác biệt, không vẽ hoặc xóa.</summary>
    Public Property PreviewOnly As Boolean = True
    ''' <summary>Các lần triển khai đã được người dùng xác nhận.</summary>
    Public Property ApprovedChanges As New List(Of clsRCB_BeamChange)()
End Class

''' <summary>Yêu cầu triển khai mới các dầm đã lưu từ MainWindow sang DWG đang mở qua localhost.</summary>
Public Class clsRCB_ExportRequest
    ''' <summary>True xuất riêng các khung đã bố trí, False xuất bản full, Nothing dùng hành vi của caller cũ.</summary>
    <Newtonsoft.Json.JsonProperty(NullValueHandling:=Newtonsoft.Json.NullValueHandling.Ignore)>
    Public Property FramesOnly As Boolean?

    ''' <summary>Liên kết khung tên của cả lượt xuất bằng XREF. Yêu cầu cũ mặc định chèn Block.</summary>
    <Newtonsoft.Json.JsonProperty(DefaultValueHandling:=Newtonsoft.Json.DefaultValueHandling.Ignore)>
    Public Property LinkTitleBlock As Boolean

    ''' <summary>Tỷ lệ bảng CTK từ Thiết lập chung tại lúc Main xác nhận xuất; một giá trị cho cả lô.</summary>
    <Newtonsoft.Json.JsonProperty(NullValueHandling:=Newtonsoft.Json.NullValueHandling.Ignore)>
    Public Property CTKTableScale As Integer?

    ''' <summary>Các yêu cầu native từng tầng khi xuất một lô nhiều mặt bằng; lô dùng chung tệp và ProjectId.</summary>
    <Newtonsoft.Json.JsonProperty(NullValueHandling:=Newtonsoft.Json.NullValueHandling.Ignore)>
    Public Property FloorRequests As List(Of clsRCB_ExportRequest)

    ''' <summary>Nhận diện yêu cầu mang bản vẽ native đơn lẻ hoặc một lô mặt bằng.</summary>
    <Newtonsoft.Json.JsonIgnore>
    Public ReadOnly Property Has_Native_Drawing As Boolean
        Get
            Return Not String.IsNullOrWhiteSpace(DrawingPayload) OrElse FloorRequests IsNot Nothing
        End Get
    End Property
    ''' <summary>Giá trị HOANGVAN theo vị trí đối tượng trong DrawingPayload, dành cho đầu nhận AutoCAD.</summary>
    Public Property ShopXData As New Dictionary(Of Integer, KeyValuePair(Of String, Short))()
    ''' <summary>Dòng CTK theo ID dầm, thu cùng lượt chuẩn bị xuất native. Caller cũ có thể để trống để adapter thu từ dự án.</summary>
    Public Property CTKRows As Dictionary(Of Integer, List(Of kcs_common.KCS_CTK_FileService.cSTR_CTK_Info))
    ''' <summary>Native đã nhận trên Main, đóng bằng serializer whitelist của core; Nothing dành cho caller xuất cũ.</summary>
    Public Property DrawingPayload As String
    ''' <summary>Checksum payload để phát hiện nội dung bị thay trước khi hỏi điểm chèn.</summary>
    Public Property DrawingChecksum As String
    ''' <summary>Checksum toàn tệp dự án đã lưu tương ứng với bản dựng Main.</summary>
    Public Property ProjectChecksum As String
    ''' <summary>MVID core dựng native; không nhận payload từ renderer khác phiên bản.</summary>
    Public Property RendererId As String
    ''' <summary>Đường dẫn JSON dự án đã lưu thành công trên cùng máy.</summary>
    Public Property Filename As String
    ''' <summary>ID dự án cần khớp nguồn trước khi cấp liên kết DWG.</summary>
    Public Property ProjectId As String
    ''' <summary>Tầng chứa các dầm cần xuất.</summary>
    Public Property FloorId As Integer
    ''' <summary>Các ID dầm được chọn, thứ tự vẽ lấy theo danh sách trong tầng.</summary>
    Public Property BeamIds As New List(Of Integer)()
End Class

''' <summary>Kết quả triển khai mới; phân biệt hoàn thành, hủy, bận và lỗi.</summary>
Public Class clsRCB_ExportResponse
    ''' <summary>KSD đã chuẩn bị mẫu riêng; RCB hỏi nơi lưu trước khi tiếp tục xuất.</summary>
    Public Const Save_Title_Block_Status As String = "save_title_block"
    <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
    Public Property TitleBlockDwg As Byte()
    ''' <summary>DWG đích đang mở trong KSD, phải khác file khung tên.</summary>
    <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
    Public Property DrawingFile As String
    ''' <summary>Trạng thái thao tác, chỉ ok khi host đã xác nhận đầy đủ handle.</summary>
    Public Property Status As String = "error"
    ''' <summary>Số dầm nguồn đã triển khai thành công trong một lô.</summary>
    Public Property BeamCount As Integer
    ''' <summary>Thông tin hoặc lỗi của thao tác, không tự hiển thị từ module nghiệp vụ.</summary>
    Public Property Messages As New List(Of String)()
End Class

''' <summary>Kết quả cập nhật tất cả các lần triển khai của dầm được chọn.</summary>
Public Class clsRCB_UpdateResponse
    ''' <summary>Số lần triển khai đã cập nhật, không phải số dầm nguồn.</summary>
    Public Property UpdatedCount As Integer
    ''' <summary>Xác nhận đầu nhận hỗ trợ so sánh, ngăn dùng nhầm DLL cũ.</summary>
    Public Property ComparisonSupported As Boolean
    ''' <summary>Các lần triển khai hợp lệ có thay đổi.</summary>
    Public Property Changes As New List(Of clsRCB_BeamChange)()
    ''' <summary>Danh sách lỗi và các lần triển khai bị bỏ qua.</summary>
    Public Property Messages As New List(Of String)()
End Class

''' <summary>Một lần triển khai có thay đổi, đối chiếu lại sau khi người dùng xác nhận.</summary>
Public Class clsRCB_BeamChange
    ''' <summary>ID dầm nguồn.</summary>
    Public Property BeamId As Integer
    ''' <summary>Tên dầm hiện tại để hiển thị.</summary>
    Public Property BeamName As String
    ''' <summary>ID lần triển khai.</summary>
    Public Property InstanceId As String
    ''' <summary>Layout chứa lần triển khai.</summary>
    Public Property Layout As String
    ''' <summary>Handle mốc tại thời điểm xem trước.</summary>
    Public Property MarkerHandle As String
    ''' <summary>Dấu dữ liệu cũ đã xem trước.</summary>
    Public Property PreviousSignature As String
    ''' <summary>Dấu dữ liệu mới đã xác nhận.</summary>
    Public Property SourceSignature As String
End Class
