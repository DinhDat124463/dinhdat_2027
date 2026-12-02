Imports kcs_rcb_core.clsSYS_VAR
Public Class vSelected_Type
    Private xBeam_Local As cSTR_RCB_BEAM
    ''' <summary>Chiều dài giữa hai mép bê tông được editor truyền vào để khởi tạo L3 Type3 theo mép phải, đơn vị mm.</summary>
    Private ReadOnly _profileLength As Nullable(Of Decimal)
    ''' <summary>
    ''' Giữ nhịp đang chỉnh và chiều dài bê tông tùy chọn để khởi tạo đúng kích thước mặc định khi chọn loại nhấn mới.
    ''' </summary>
    Sub New(xBeam As cSTR_RCB_BEAM, Optional profileLength As Nullable(Of Decimal) = Nothing)

        InitializeComponent()
        diagramType0.ContentTemplate = Get_Beam_Type_Diagram(ENUM_TYPE_NHANTHEP.Default)
        diagramType1.ContentTemplate = Get_Beam_Type_Diagram(ENUM_TYPE_NHANTHEP.Type1)
        diagramType2.ContentTemplate = Get_Beam_Type_Diagram(ENUM_TYPE_NHANTHEP.Type2)
        diagramType3.ContentTemplate = Get_Beam_Type_Diagram(ENUM_TYPE_NHANTHEP.Type3)
        diagramType4.ContentTemplate = Get_Beam_Type_Diagram(ENUM_TYPE_NHANTHEP.Type4)
        clsRCB_WindowSize.Attach(Me)
        xBeam_Local = xBeam
        _profileLength = profileLength

    End Sub

    ''' <summary>
    ''' Di chuyển cửa sổ chọn hình dạng khi giữ nút chuột trái trên thanh tiêu đề.
    ''' </summary>
    Private Sub borHeader_MouseDown(sender As Object, e As MouseButtonEventArgs)
        If e.LeftButton = MouseButtonState.Pressed Then
            Me.DragMove()
        End If
    End Sub

    ''' <summary>
    ''' Chấp nhận loại hình dạng hiện đang lưu trên nhịp và đóng cửa sổ.
    ''' </summary>
    Private Sub btnOk_Click(sender As Object, e As RoutedEventArgs)
        Me.DialogResult = True
    End Sub
    ''' <summary>
    ''' Đóng cửa sổ chọn loại với kết quả hủy.
    ''' </summary>
    Private Sub Close_View(sender As Object, e As RoutedEventArgs)
        Me.DialogResult = False
    End Sub

    ''' <summary>
    ''' Gán loại nhấn mặc định cho nhịp đang sửa và trả kết quả chấp nhận.
    ''' </summary>
    Private Sub btnShape0_Click(sender As Object, e As RoutedEventArgs)
        xBeam_Local.Type_Beam = ENUM_TYPE_NHANTHEP.Default
        Me.DialogResult = True
    End Sub

    ''' <summary>
    ''' Gán loại nhấn Type1 cho nhịp đang sửa và trả kết quả chấp nhận.
    ''' </summary>
    Private Sub btnShape1_Click(sender As Object, e As RoutedEventArgs)
        xBeam_Local.Type_Beam = ENUM_TYPE_NHANTHEP.Type1
        Me.DialogResult = True
    End Sub

    ''' <summary>
    ''' Gán loại nhấn Type2 cho nhịp đang sửa và trả kết quả chấp nhận.
    ''' </summary>
    Private Sub btnShape2_Click(sender As Object, e As RoutedEventArgs)
        xBeam_Local.Type_Beam = ENUM_TYPE_NHANTHEP.Type2
        Me.DialogResult = True
    End Sub

    ''' <summary>
    ''' Gán loại nhấn Type3 cho nhịp đang sửa và trả kết quả chấp nhận.
    ''' </summary>
    Private Sub btnShape3_Click(sender As Object, e As RoutedEventArgs)
        xBeam_Local.Set_Beam_Type(ENUM_TYPE_NHANTHEP.Type3, _profileLength)
        Me.DialogResult = True
    End Sub

    ''' <summary>
    ''' Gán loại nhấn Type4 cho nhịp đang sửa và trả kết quả chấp nhận.
    ''' </summary>
    Private Sub btnShape4_Click(sender As Object, e As RoutedEventArgs)
        xBeam_Local.Type_Beam = ENUM_TYPE_NHANTHEP.Type4
        Me.DialogResult = True
    End Sub

    ''' <summary>Hủy cửa sổ chọn loại bằng Escape qua cùng handler nút đóng, không dùng IsCancel trên Button.</summary>
    Private Sub vSelected_Type_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Escape Then
            e.Handled = True
            Close_View(sender, e)
        End If
    End Sub

    ''' <summary>Xử lý sự kiện Click của btnCancel qua luồng xử lý chung hiện có.</summary>
    Private Sub btnCancel_Click(sender As Object, e As RoutedEventArgs)
        Close_View(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnClose qua luồng xử lý chung hiện có.</summary>
    Private Sub btnClose_Click(sender As Object, e As RoutedEventArgs)
        Close_View(sender, e)
    End Sub
End Class
