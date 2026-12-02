''' <summary>Các giai đoạn đánh số chung cho thép dầm; giá trị thể hiện thứ tự nghiệp vụ, không phải số hiệu thanh.</summary>
Public Enum ENUM_RebarMarkGroup
    ''' <summary>Thép chính dưới.</summary>
    BottomMain
    ''' <summary>Thép tăng cường dưới.</summary>
    BottomAdditional
    ''' <summary>Thép chính trên.</summary>
    TopMain
    ''' <summary>Thép tăng cường trên.</summary>
    TopAdditional
    ''' <summary>Đai chính và đai bổ sung theo từng nhịp.</summary>
    Stirrup
    ''' <summary>Đai treo tại dầm phụ.</summary>
    Hanger
    ''' <summary>Thép hông.</summary>
    SideBar
    ''' <summary>Đai chống phình.</summary>
    SideTie
    ''' <summary>Con kê.</summary>
    Conke
End Enum

''' <summary>Ứng viên chuẩn hóa của bộ đánh số chung; adapter cung cấp vị trí, khóa cấu tạo và nơi nhận số trên bản render.</summary>
Public Class cSTR_RebarMarkCandidate
    ''' <summary>Giai đoạn nghiệp vụ dùng chung cho RCB và RBS.</summary>
    Public Property Group As ENUM_RebarMarkGroup
    ''' <summary>Thứ tự nhịp từ trái sang phải; bằng 0 nếu đầu vào không có tọa độ dọc.</summary>
    Public Property SpanOrder As Integer
    ''' <summary>Tọa độ đầu thanh hoặc đầu vùng đai, mm; bằng 0 khi chỉ có mặt cắt.</summary>
    Public Property StartX As Decimal
    ''' <summary>Thứ tự lớp tại cùng vị trí: M, K, K3; với đai, chính trước bổ sung.</summary>
    Public Property LayerOrder As Integer
    ''' <summary>Định danh nguồn dạng số dùng phân xử thứ tự ổn định khi trùng vị trí và lớp.</summary>
    Public Property SourceOrder As Integer
    ''' <summary>Tọa độ đầu mảnh trong cùng thanh, mm.</summary>
    Public Property PieceX As Decimal
    ''' <summary>Khóa cấu tạo có đủ bằng chứng để dùng lại số trong cùng giai đoạn; không chỉ gồm đường kính.</summary>
    Public Property ShapeKey As String
    ''' <summary>Số hiệu do lõi chung cấp, bắt đầu từ 1 trong mỗi lượt.</summary>
    Public Property Mark As String
    ''' <summary>Ghi số vừa cấp vào bản render của adapter; không tham chiếu dữ liệu dự án sống.</summary>
    Public Property ApplyMark As System.Action(Of String)
End Class
