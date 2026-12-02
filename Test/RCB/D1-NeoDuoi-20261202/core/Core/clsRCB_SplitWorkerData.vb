Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsRCB_SplitData
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Thông điệp kín cho chia/mở dầm qua nhóm worker core; không lưu model hoặc dữ liệu trao đổi xuống đĩa.</summary>
Friend NotInheritable Class clsRCB_SplitWorkerData
    ''' <summary>Loại công việc trong cùng nhóm worker native; mặc định giữ tương thích yêu cầu chia hiện có.</summary>
    Friend Enum WorkerOperation
        ''' <summary>Chia dầm theo khung và phương pháp được yêu cầu.</summary>
        Split = 0
        ''' <summary>Nạp snapshot hoặc dựng lại một dầm khi mở dự án.</summary>
        OpenProject = 1
    End Enum
    ''' <summary>Một dầm cùng toàn bộ môi trường dựng đã chụp trước khi chạy nhóm worker.</summary>
    Friend Class cSTR_RCB_SplitWorkerRequest
        ''' <summary>Khóa yêu cầu duy nhất, dùng chặn ghép nhầm kết quả của dầm khác.</summary>
        Public Property RequestId As String
        ''' <summary>Định danh module core thực tế; worker dùng DLL khác phải từ chối.</summary>
        Public Property AssemblyId As String
        ''' <summary>Model, thiết lập, ghi chú và môi trường KCS theo DTO chụp renderer đã có.</summary>
        Public Property Context As cSTR_RCB_ScheduleRequest
        ''' <summary>Thiết lập chia đã quy đổi về tỷ lệ dầm, không thay hình thép.</summary>
        Public Property Settings As SplitSettings
        ''' <summary>Tỷ lệ khung phiên dựng; tách riêng vì SplitSettings.SpaceScale không được lưu JSON.</summary>
        Public Property SpaceScale As Integer
        ''' <summary>Ngôn ngữ kỹ thuật của phiên gọi, độc lập với culture định dạng số.</summary>
        Public Property Language As ENUM_Language
        ''' <summary>Culture giao diện được chụp riêng với culture định dạng số.</summary>
        Public Property UICulture As String
        ''' <summary>Định dạng số thực tế của caller, gồm tùy chỉnh dấu thập phân của Windows; không chỉ truyền tên culture.</summary>
        Public Property NumberFormat As System.Globalization.NumberFormatInfo
        ''' <summary>Trạng thái chỉ đọc của định dạng số gốc, thuộc chữ ký snapshot và không được mất khi sao chép qua JSON.</summary>
        Public Property NumberFormatReadOnly As Boolean
        ''' <summary>Chọn pipeline xử lý; không thay đổi giao thức chia hiện có khi không khai báo.</summary>
        Public Property Operation As WorkerOperation
        ''' <summary>Snapshot chỉ truyền tường minh cho mở dự án, tránh gửi kèm model ở các công việc chia.</summary>
        Public Property SavedDrawing As cSTR_RCB_SavedDrawing
        ''' <summary>Thông tin tầng để ghép khung xem riêng trong cùng lượt mở dầm; danh sách dầm để trống khi gửi.</summary>
        Public Property PreviewFloor As cSTR_Floor
    End Class

    ''' <summary>Kết quả một dầm nguyên vẹn hoặc danh sách lỗi; không công bố phần dựng dở.</summary>
    Friend Class cSTR_RCB_SplitWorkerResponse
        ''' <summary>Khóa yêu cầu được worker xác nhận, hoặc ready ở bắt tay đầu phiên.</summary>
        Public Property RequestId As String
        ''' <summary>Module core đang được worker nạp, dùng kiểm tra đúng DLL.</summary>
        Public Property AssemblyId As String
        ''' <summary>PID tiến trình thực thi để kiểm chứng các worker độc lập.</summary>
        Public Property ProcessId As Integer
        ''' <summary>Định danh dầm được xử lý, đối chiếu lại trước ghép.</summary>
        Public Property BeamId As Integer
        ''' <summary>Phần chia chưa ghép vào tầng; Nothing khi có lỗi nghiệp vụ hoặc lỗi worker.</summary>
        Public Property Result As SplitResult
        ''' <summary>Native và cache đầy đủ của dầm mở dự án; Nothing khi công việc chia hoặc có lỗi.</summary>
        Public Property OpenResult As cSTR_RCB_OpenBeamResult
        ''' <summary>Lỗi riêng của dầm hoặc lỗi giao tiếp; không tự hiển thị thông báo.</summary>
        Public Property msg_error As New List(Of String)()
    End Class
End Class
