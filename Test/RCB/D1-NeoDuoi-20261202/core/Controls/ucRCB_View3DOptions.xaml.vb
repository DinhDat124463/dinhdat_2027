''' <summary>Bảng điều chỉnh độ đậm hiển thị 3D; chỉ giữ trạng thái giao diện trong phiên Designer, không sửa model hoặc cấu hình dự án.</summary>
Public Class ucRCB_View3DOptions
    ''' <summary>Thông báo thanh kéo thay đổi để khung 3D cập nhật material mà không dựng lại hình hoặc đổi camera.</summary>
    Public Event OpacityChanged As EventHandler

    ''' <summary>Độ đặc bê tông từ 0 đến 1, quy đổi từ thanh kéo phần trăm.</summary>
    Public ReadOnly Property ConcreteOpacity As Double
        Get
            Return concreteOpacitySlider.Value / 100D
        End Get
    End Property

    ''' <summary>Độ đặc thép từ 0 đến 1; cập nhật riêng material thép dọc, không ảnh hưởng bê tông.</summary>
    Public ReadOnly Property SteelOpacity As Double
        Get
            Return steelOpacitySlider.Value / 100D
        End Get
    End Property

    ''' <summary>Khởi tạo bê tông ở 50% và toàn bộ cốt thép ở 100%; giữ giá trị người dùng chỉnh trong phiên.</summary>
    Public Sub New()
        InitializeComponent()
    End Sub

    ''' <summary>Phát thay đổi ngay trong khi kéo hoặc dùng bàn phím, không chờ Enter và không ghi file.</summary>
    Private Sub Opacity_Changed(sender As Object, e As RoutedPropertyChangedEventArgs(Of Double))
        RaiseEvent OpacityChanged(Me, EventArgs.Empty)
    End Sub
    ''' <summary>Xử lý sự kiện ValueChanged của concreteOpacitySlider qua luồng xử lý chung hiện có.</summary>
    Private Sub concreteOpacitySlider_ValueChanged(sender As Object, e As RoutedPropertyChangedEventArgs(Of Double))
        Opacity_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện ValueChanged của steelOpacitySlider qua luồng xử lý chung hiện có.</summary>
    Private Sub steelOpacitySlider_ValueChanged(sender As Object, e As RoutedPropertyChangedEventArgs(Of Double))
        Opacity_Changed(sender, e)
    End Sub
End Class
