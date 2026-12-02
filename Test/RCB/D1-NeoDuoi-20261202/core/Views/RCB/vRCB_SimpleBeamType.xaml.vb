Imports System.Globalization
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input

''' <summary>Chọn mẫu dầm đơn giản Type 01–09; chỉ trả mã đã chọn, không tạo hoặc sửa dữ liệu dự án.</summary>
Public Class vRCB_SimpleBeamType
    ''' <summary>Mã Type 01–09 đã chọn; bằng 0 khi hủy hoặc đóng View.</summary>
    Public Property SelectedType As Integer

    ''' <summary>Khởi tạo bảng chọn mẫu và gắn cơ chế ghi nhớ kích thước cửa sổ hiện có.</summary>
    Public Sub New()
        InitializeComponent()
        clsRCB_WindowSize.Attach(Me)
    End Sub

    ''' <summary>Nhận mã từ thẻ mẫu được bấm rồi trả kết quả để Main mở View nhập nhanh tương ứng.</summary>
    Private Sub Select_Type_Click(sender As Object, e As RoutedEventArgs)
        Dim button As Button = DirectCast(sender, Button)
        Dim typeId As Integer = Integer.Parse(CStr(button.Tag), CultureInfo.InvariantCulture)
        SelectedType = typeId
        DialogResult = True
        Close()
    End Sub

    ''' <summary>Hủy chọn mẫu mà không trả mã hoặc dầm chưa hoàn thành.</summary>
    Private Sub Cancel_View(sender As Object, e As RoutedEventArgs)
        SelectedType = 0
        DialogResult = False
        Close()
    End Sub

    ''' <summary>Escape hủy theo cùng thao tác nút đóng; Enter/Space giữ hành vi bàn phím của nút mẫu.</summary>
    Private Sub vRCB_SimpleBeamType_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Escape Then
            e.Handled = True
            Cancel_View(sender, e)
        End If
    End Sub

    ''' <summary>Kéo View khi giữ chuột trái trên thanh tiêu đề.</summary>
    Private Sub borHeader_MouseDown(sender As Object, e As MouseButtonEventArgs)
        If e.LeftButton = MouseButtonState.Pressed Then DragMove()
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnCancel qua luồng xử lý chung hiện có.</summary>
    Private Sub btnCancel_Click(sender As Object, e As RoutedEventArgs)
        Cancel_View(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnClose qua luồng xử lý chung hiện có.</summary>
    Private Sub btnClose_Click(sender As Object, e As RoutedEventArgs)
        Cancel_View(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnType01 qua luồng xử lý chung hiện có.</summary>
    Private Sub btnType01_Click(sender As Object, e As RoutedEventArgs)
        Select_Type_Click(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnType02 qua luồng xử lý chung hiện có.</summary>
    Private Sub btnType02_Click(sender As Object, e As RoutedEventArgs)
        Select_Type_Click(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnType03 qua luồng xử lý chung hiện có.</summary>
    Private Sub btnType03_Click(sender As Object, e As RoutedEventArgs)
        Select_Type_Click(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnType04 qua luồng xử lý chung hiện có.</summary>
    Private Sub btnType04_Click(sender As Object, e As RoutedEventArgs)
        Select_Type_Click(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnType05 qua luồng xử lý chung hiện có.</summary>
    Private Sub btnType05_Click(sender As Object, e As RoutedEventArgs)
        Select_Type_Click(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnType06 qua luồng xử lý chung hiện có.</summary>
    Private Sub btnType06_Click(sender As Object, e As RoutedEventArgs)
        Select_Type_Click(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnType07 qua luồng xử lý chung hiện có.</summary>
    Private Sub btnType07_Click(sender As Object, e As RoutedEventArgs)
        Select_Type_Click(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnType08 qua luồng xử lý chung hiện có.</summary>
    Private Sub btnType08_Click(sender As Object, e As RoutedEventArgs)
        Select_Type_Click(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnType09 qua luồng xử lý chung hiện có.</summary>
    Private Sub btnType09_Click(sender As Object, e As RoutedEventArgs)
        Select_Type_Click(sender, e)
    End Sub
End Class
