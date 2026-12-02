Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Một thanh riêng trên mặt bằng tại gối, ánh xạ về nhóm, mảnh và vị trí ngang của kết quả dựng.</summary>
Public Class cSTR_RCB_JoinBar
    ''' <summary>Định danh cặp nối đã lưu; 0 khi thanh chưa nối.</summary>
    Public Property JoinId As Integer
    ''' <summary>Định danh nhóm thép nguồn.</summary>
    Public Property BarId As Integer
    ''' <summary>Chỉ số mảnh vật lý trong nhóm nguồn.</summary>
    Public Property PieceIndex As Integer
    ''' <summary>Chỉ số thanh theo bề rộng của mảnh nguồn.</summary>
    Public Property RowIndex As Integer
    ''' <summary>True khi thanh đi từ nhịp bên trái của gối đang xem.</summary>
    Public Property IsLeft As Boolean
    ''' <summary>Đường kính thanh, mm.</summary>
    Public Property Diameter As Integer
    ''' <summary>Số hiệu mảnh đã được pipeline cấp.</summary>
    Public Property Mark As String
    ''' <summary>Đường hình học thật X dọc dầm, Y ngang dầm, Z cao độ, đơn vị mm.</summary>
    Public Property Points As New List(Of cSTR_Point)()
End Class

''' <summary>Cặp thanh riêng được nối liền tại gối; lưu định danh nguồn để dựng lại từ hình học hiện hành.</summary>
Public Class cSTR_RCB_RebarJoin
    ''' <summary>Định danh cặp nối trong tuyến dầm.</summary>
    Public Property id As Integer
    ''' <summary>Chỉ số gối chung, bắt đầu từ 0.</summary>
    Public Property SupportIndex As Integer
    ''' <summary>Thanh riêng phía nhịp trái.</summary>
    Public Property LeftBar As cSTR_RCB_JoinBar
    ''' <summary>Thanh riêng phía nhịp phải.</summary>
    Public Property RightBar As cSTR_RCB_JoinBar
    ''' <summary>Trường hướng nối của dự án cũ. Tuyến hiện hành được dựng từ hai mép gối.</summary>
    Public Property AlignRight As Boolean
    ''' <summary>Số lượng nguồn trái tại lúc nối, dùng phát hiện thay đổi vị trí các thanh.</summary>
    Public Property LeftQuantity As Integer
    ''' <summary>Số lượng nguồn phải tại lúc nối, dùng phát hiện thay đổi vị trí các thanh.</summary>
    Public Property RightQuantity As Integer
End Class

''' <summary>Dữ liệu mặt bằng cục bộ tại một breakpoint, không thay đổi model hoặc kết quả render.</summary>
Public Class cSTR_RCB_JoinPreview
    ''' <summary>Gối chung của hai nhịp, chỉ số từ 0.</summary>
    Public Property SupportIndex As Integer
    ''' <summary>Phía thép trên hoặc dưới được chọn.</summary>
    Public Property Layer As ENUM_Beam_Bar_Layer
    ''' <summary>Hàng I/M/K/K3 được chọn.</summary>
    Public Property Location As ENUM_Beam_Bar_Loc
    ''' <summary>Nhãn của hàng chọn thép.</summary>
    Public Property Label As String
    ''' <summary>Mép gối phía trái theo X toàn tuyến, mm.</summary>
    Public Property LeftFace As Decimal
    ''' <summary>Mép gối phía phải theo X toàn tuyến, mm.</summary>
    Public Property RightFace As Decimal
    ''' <summary>Giới hạn trái của phần nhịp đang xem, mm.</summary>
    Public Property MinimumX As Decimal
    ''' <summary>Giới hạn phải của phần nhịp đang xem, mm.</summary>
    Public Property MaximumX As Decimal
    ''' <summary>Bề rộng nhịp trái, mm.</summary>
    Public Property LeftWidth As Decimal
    ''' <summary>Bề rộng nhịp phải, mm.</summary>
    Public Property RightWidth As Decimal
    ''' <summary>Tọa độ tâm nhịp theo phương ngang so với trục, mm; B/2 - Dx.</summary>
    Public Property LeftCenter As Decimal
    Public Property RightCenter As Decimal
    ''' <summary>Kích thước thật của cột theo phương ngang dầm, mm; bằng 0 khi gối không phải cột hoặc gối bê tông.</summary>
    Public Property ColumnDepth As Decimal
    ''' <summary>Biên bê tông của gối trên mặt đứng (X dọc dầm, Y cao độ), mm; dùng kiểm tra lớp bảo vệ của đoạn bẻ xiên.</summary>
    Public Property SupportRegion As List(Of cSTR_Point)
    ''' <summary>Biên gối đã dựng của toàn tuyến, đơn vị mm; chỉ đọc để kiểm tra cả neo ở gối kế bên, không lưu vào dự án.</summary>
    Friend Property SupportRegions As List(Of List(Of cSTR_Point))
    ''' <summary>Cho phép xét cặp thanh chênh cao độ từ 50 mm trở lên để người dùng xác nhận trong khung Nối thép.</summary>
    Public Property AllowLargeLevelOffset As Boolean
    ''' <summary>DIM và trục cục bộ đã dựng, chỉ dùng để hiển thị trong khung nối.</summary>
    Friend ReadOnly Property PlanReferences As New KCS_DrawingObjectData()
    ''' <summary>Ghi chú WEFLY và các chỉ số thanh cùng số hiệu để tô sáng khi pick hoặc quét.</summary>
    Friend ReadOnly Property PlanNotes As New List(Of (BarIndices As Integer(), Primitives As KCS_DrawingObjectData))()
    ''' <summary>Các thanh riêng có thân đi tới gối từ một trong hai nhịp.</summary>
    Public Property Bars As New List(Of cSTR_RCB_JoinBar)()
End Class

''' <summary>Một cách ghép hai đầu thanh trong một preview; chỉ tồn tại khi đang quét nhiều hàng.</summary>
Friend Class cSTR_RCB_JoinChoice
    ''' <summary>Chỉ số thanh nhịp trước trong danh sách Bars của preview.</summary>
    Public Property LeftIndex As Integer
    ''' <summary>Chỉ số thanh nhịp sau trong danh sách Bars của preview.</summary>
    Public Property RightIndex As Integer
    ''' <summary>Số thứ tự hai thanh chưa nối trên mặt bằng ngang, đếm từ dưới lên trong từng nhịp.</summary>
    Public Property Caption As String
    ''' <summary>Lý do cặp không thể nối; rỗng khi cặp đã qua kiểm tra.</summary>
    Public Property Problem As String = String.Empty
    ''' <summary>Cặp sẽ được đưa vào cùng thao tác Space.</summary>
    Public Property IsStaged As Boolean
    ''' <summary>Đoạn nối đã kiểm tra giữa hai mép và qua tim gối, theo tọa độ vật lý mm.</summary>
    Public Property SupportPath As List(Of cSTR_Point)
End Class

''' <summary>Các cặp đã kiểm tra và lựa chọn tạm trong riêng một lớp/phía tại gối; không ghi vào dự án.</summary>
Friend Class cSTR_RCB_JoinLaneDraft
    ''' <summary>Mặt bằng của hàng, dùng chung chỉ số khi vẽ, quét và ghép.</summary>
    Public Property Preview As cSTR_RCB_JoinPreview
    ''' <summary>Các cách ghép giữa hai nhịp, kể cả cặp bị loại để giải thích khi chọn.</summary>
    Public ReadOnly Property Choices As New List(Of cSTR_RCB_JoinChoice)()
End Class
