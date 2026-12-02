Imports kcs_common.clsSYS_TYPE
Imports kcs_common.KCS_CTK_FileService
Imports Newtonsoft.Json.Linq

Partial Public Class clsSYS_VAR
    ''' <summary>Bản thống kê độc lập, không chứa đối tượng WPF hoặc trạng thái hàng đợi; tọa độ hình bảng theo mm.</summary>
    Public Class cSTR_RCB_BeamSchedule
        ''' <summary>Phiên bản thuật toán lưu bảng để vô hiệu hóa dữ liệu khi định dạng thay đổi.</summary>
        Public Property Version As Integer = 1
        ''' <summary>Chữ ký dữ liệu dầm và môi trường dựng tại thời điểm lập bảng.</summary>
        Public Property SourceKey As String
        ''' <summary>Các dòng thống kê đã thu bằng lõi CTK hiện có.</summary>
        Public Property Rows As New List(Of cSTR_CTK_Info)()
        ''' <summary>Đường thanh tự do tương ứng từng dòng; Nothing nếu dòng dùng hình CTK chuẩn, tọa độ mm.</summary>
        Public Property Paths As New List(Of List(Of cSTR_Point))()
        ''' <summary>Primitive của bảng riêng có header tại gốc (0,0); chỉ gồm line, polyline và text.</summary>
        Public Property Drawing As New JArray()
        ''' <summary>Primitive của thân bảng tại gốc (0,0), dùng ghép tầng với một header chung.</summary>
        Public Property BodyDrawing As New JArray()
        ''' <summary>Cao độ đáy của bảng có header, mm; dùng ghép bảng không cần dựng lại.</summary>
        Public Property NextTop As Decimal
        ''' <summary>Cao độ đáy của thân bảng không header, mm.</summary>
        Public Property BodyNextTop As Decimal
    End Class

    ''' <summary>Đầu vào thuần dữ liệu của tiến trình thống kê riêng; không đọc tệp cấu hình trong worker.</summary>
    Public Class cSTR_RCB_ScheduleRequest
        ''' <summary>Bản sao độc lập của dầm được xác nhận ở giao diện.</summary>
        Public Property Beam As cSTR_Beam
        ''' <summary>Thiết lập dựng được chụp cùng dữ liệu dầm.</summary>
        Public Property Settings As cSTR_Config_Settings
        ''' <summary>Mẫu ghi chú được chụp cùng dữ liệu dầm.</summary>
        Public Property Notes As cSTR_RBS_NoteSettingsFile
        ''' <summary>Cấu hình KCS xuất qua API chung.</summary>
        Public Property CommonConfig As String
        ''' <summary>Chữ ký xác định chính xác đầu vào mà caller đang chờ.</summary>
        Public Property SourceKey As String
        ''' <summary>Văn hóa định dạng số và đo chữ của phiên giao diện.</summary>
        Public Property Culture As String
        ''' <summary>Hệ số bề rộng chữ kỹ thuật chưa nằm trong chuỗi cấu hình KCS chung.</summary>
        Public Property TextWidthFactor As Decimal = kcs_common.clsSYS_VAR.SYS_CAD_TextWF
        ''' <summary>Bán kính uốn hiển thị dùng khi render nguồn thanh, mm.</summary>
        Public Property BarBendingRadius As Integer = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_BendingRadius
        ''' <summary>Khoảng dịch hiển thị thanh, mm.</summary>
        Public Property BarOffset As Integer = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_Offset
        ''' <summary>Chiều dài ký hiệu mặt cắt kỹ thuật, mm trên giấy.</summary>
        Public Property SectionSymbolLength As Decimal = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_SectionSymbol_Lenght
        ''' <summary>Tỷ lệ mặt bằng chung tại thời điểm chụp tác vụ.</summary>
        Public Property PlanDrawScale As Integer = kcs_common.clsSYS_TYPE.SYS_Detailing_Config.DrawScale_Plan
        ''' <summary>Tỷ lệ bản vẽ chung tại thời điểm chụp tác vụ.</summary>
        Public Property DrawingScale As Integer = kcs_common.clsSYS_TYPE.SYS_DrawScale
    End Class

    ''' <summary>Kết quả trao đổi qua pipe; không công bố bảng một phần khi lập thống kê lỗi.</summary>
    Public Class cSTR_RCB_ScheduleResponse
        ''' <summary>Bảng hoàn chỉnh, Nothing khi gặp lỗi.</summary>
        Public Property Schedule As cSTR_RCB_BeamSchedule
        ''' <summary>Các lỗi nghiệp vụ của tác vụ.</summary>
        Public Property msg_error As New List(Of String)()
    End Class
End Class
