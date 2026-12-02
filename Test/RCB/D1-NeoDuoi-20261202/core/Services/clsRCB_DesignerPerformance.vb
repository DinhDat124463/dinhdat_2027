Imports System.Diagnostics

''' <summary>Đo các bước triển khai thép khi bộ kiểm tra gắn observer; không ghi tệp, đổi cấu hình hoặc thêm xử lý khi không đo.</summary>
Friend NotInheritable Class clsRCB_DesignerPerformance
    ''' <summary>Điểm nhận số đo ms của bộ kiểm tra; mặc định Nothing trong ứng dụng.</summary>
    Friend Shared Observer As Action(Of String, Double)

    ''' <summary>Mở một khoảng đo trên luồng gọi hiện tại; không cấp phát khi chưa gắn bộ đo.</summary>
    Friend Shared Function Measure_Step(name As String) As IDisposable
        If Observer Is Nothing Then Return Nothing
        Return New Measurement(name, Observer)
    End Function

    ''' <summary>Khoảng đo độc lập, báo cả bước kết thúc do ngoại lệ để truy nguyên thời gian.</summary>
    Private NotInheritable Class Measurement
        Implements IDisposable
        ''' <summary>Tên bước được đo.</summary>
        Private ReadOnly _name As String
        ''' <summary>Bộ nhận số đo tại thời điểm bắt đầu.</summary>
        Private ReadOnly _observer As Action(Of String, Double)
        ''' <summary>Mốc bắt đầu theo đồng hồ đơn điệu.</summary>
        Private ReadOnly _start As Long = Stopwatch.GetTimestamp()

        ''' <summary>Giữ tên và callback riêng cho khoảng đo.</summary>
        Public Sub New(name As String, observer As Action(Of String, Double))
            _name = name
            _observer = observer
        End Sub

        ''' <summary>Trả thời gian thực tế tính bằng ms, không hiển thị hoặc ghi dữ liệu dự án.</summary>
        Public Sub Dispose() Implements IDisposable.Dispose
            _observer(_name, (Stopwatch.GetTimestamp() - _start) * 1000D / Stopwatch.Frequency)
        End Sub
    End Class
End Class
