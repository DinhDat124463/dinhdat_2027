Imports System.Globalization
Imports System.Linq
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports kcs_common.clsSYS_VAR
Imports kcs_common.clsSYS_TYPE
Imports kcs_common_wpf
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Nhập nhanh một dầm Type4 trên bản nháp; dùng DrawingVisual hiện có và chỉ trả dầm khi hoàn thành.</summary>
Public Class vRCB_Type4QuickEntry
    ''' <summary>Danh sách lỗi của thao tác nhập hoặc dựng hình hiện tại.</summary>
    Private ReadOnly msg_error As New List(Of String)()
    ''' <summary>Các tên đã tồn tại trong tầng do Main truyền vào, không tham chiếu danh sách dự án.</summary>
    Public Property ExistingBeamNames As New List(Of String)()
    ''' <summary>Dầm đã được người dùng hoàn thành; Nothing khi đóng hoặc hủy.</summary>
    Public Property ResultBeam As cSTR_Beam
    ''' <summary>Bản nháp có thông số và hình xem trước được nhận gần nhất.</summary>
    Private _draftBeam As cSTR_Beam
    ''' <summary>Cho biết đã hoàn tất khởi tạo control để cho phép cập nhật preview.</summary>
    Private _isReady As Boolean
    ''' <summary>Cho biết đã zoom vừa hình lần đầu; các lần nhập tiếp theo giữ viewport.</summary>
    Private _hasPreview As Boolean

    ''' <summary>Khởi tạo form nhập nhanh theo tên mới và cao độ tầng; không ghi vào model hoặc tệp dự án.</summary>
    Public Sub New(beamName As String, floorLevel As String)
        InitializeComponent()
        clsRCB_WindowSize.Attach(Me)
        txtName.Text = beamName
        Dim level As Decimal
        If floorLevel IsNot Nothing AndAlso Decimal.TryParse(floorLevel.Replace(",", "."), NumberStyles.Float, CultureInfo.InvariantCulture, level) Then
            txtLevel.Text = level.ToString("+0.000;-0.000;0.000", CultureInfo.InvariantCulture)
        End If
    End Sub

    ''' <summary>Nạp mẫu Type 01/02 trước khi mở View; chỉ gán ô nhập để lần Loaded dùng bộ render Type4 hiện có.</summary>
    Public Sub Load_Initial_Input(input As cSTR_RCB_Type4QuickInput)
        txtName.Text = input.Name
        txtQuantity.Text = input.Quantity.ToString(CultureInfo.InvariantCulture)
        txtB.Text = input.B.ToString(CultureInfo.InvariantCulture)
        txtH.Text = input.H.ToString(CultureInfo.InvariantCulture)
        txtL.Text = input.L.ToString(CultureInfo.InvariantCulture)
        txtL1.Text = input.L1.ToString(CultureInfo.InvariantCulture)
        txtL2.Text = input.L2.ToString(CultureInfo.InvariantCulture)
        txtC1.Text = input.C1.ToString(CultureInfo.InvariantCulture)
        txtC2.Text = input.C2.ToString(CultureInfo.InvariantCulture)
        txtD1.Text = input.D1.ToString(CultureInfo.InvariantCulture)
        txtLevel.Text = input.Level.ToString("+0.000;-0.000;0.000", CultureInfo.InvariantCulture)
        cbbDirection.SelectedIndex = 1
        If input.SlopesDown Then cbbDirection.SelectedIndex = 0
        txtTopBar.Text = input.TopBar
        txtBottomBar.Text = input.BottomBar
        txtStirrup.Text = input.Stirrup
        cbbLevelReference.SelectedIndex = 1
        If input.Levels.ReferenceA Then cbbLevelReference.SelectedIndex = 0
        chkLevelA.IsChecked = input.Levels.ShowA
        chkLevelB.IsChecked = input.Levels.ShowB
    End Sub

    ''' <summary>Dựng Type4 mẫu khi View đã có kích thước thật và đặt con trỏ tại tên dầm.</summary>
    Private Sub vRCB_Type4QuickEntry_Loaded(sender As Object, e As RoutedEventArgs)
        _isReady = True
        Update_Preview()
        txtName.Focus()
        txtName.SelectAll()
    End Sub

    ''' <summary>Đọc số mm hoặc m bằng dấu chấm/phẩy thập phân; gom lỗi mà không sửa chuỗi nhập chưa hợp lệ.</summary>
    Private Function Update_Preview_Ex_Read_Number(control As TextBox, label As String) As Decimal
        Dim value As Decimal
        Dim text As String = control.Text.Trim().Replace(",", ".")
        If Not Decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, value) Then
            msg_error.Add(label & " phải là số hợp lệ.")
        End If
        Return value
    End Function

    ''' <summary>Thu thông số giao diện vào DTO tạm; kiểm tra nghiệp vụ và dựng hình nằm trong dịch vụ nhập nhanh.</summary>
    Private Function Update_Preview_Ex_Read_Input() As cSTR_RCB_Type4QuickInput
        Dim input As New cSTR_RCB_Type4QuickInput()
        input.Name = txtName.Text.Trim()
        Dim quantity As Integer
        If Not Integer.TryParse(txtQuantity.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, quantity) Then
            msg_error.Add("Số lượng dầm phải là số nguyên.")
        End If
        input.Quantity = quantity
        input.B = Update_Preview_Ex_Read_Number(txtB, "B")
        input.H = Update_Preview_Ex_Read_Number(txtH, "H")
        input.L = Update_Preview_Ex_Read_Number(txtL, "L")
        input.L1 = Update_Preview_Ex_Read_Number(txtL1, "L1")
        input.L2 = Update_Preview_Ex_Read_Number(txtL2, "L2")
        input.C1 = Update_Preview_Ex_Read_Number(txtC1, "C1")
        input.C2 = Update_Preview_Ex_Read_Number(txtC2, "C2")
        input.D1 = Update_Preview_Ex_Read_Number(txtD1, "D1")
        input.Level = Update_Preview_Ex_Read_Number(txtLevel, "Cao độ")
        input.SlopesDown = cbbDirection.SelectedIndex = 0
        input.TopBar = txtTopBar.Text
        input.BottomBar = txtBottomBar.Text
        input.Stirrup = txtStirrup.Text
        input.Levels.ReferenceA = cbbLevelReference.SelectedIndex = 0
        input.Levels.ShowA = chkLevelA.IsChecked.GetValueOrDefault()
        input.Levels.ShowB = chkLevelB.IsChecked.GetValueOrDefault()
        Return input
    End Function

    ''' <summary>Dựng thử từ thông số hiện tại; chỉ thay bản nháp và preview khi thành công, giữ hình trước nếu lỗi.</summary>
    Private Function Update_Preview() As Boolean
        msg_error.Clear()
        Dim input As cSTR_RCB_Type4QuickInput = Update_Preview_Ex_Read_Input()
        If ExistingBeamNames.Any(Function(name) String.Equals(name.Trim(), input.Name, StringComparison.OrdinalIgnoreCase)) Then
            msg_error.Add("Tên dầm đã tồn tại trong tầng.")
        End If
        If msg_error.Count > 0 Then
            Update_Preview_Ex_Show_Errors()
            Return False
        End If
        Dim candidate As cSTR_Beam = Nothing
        Dim drawing As KCS_DrawingObjectData = Nothing
        If Not clsRCB_Type4QuickEntry.Try_Create(input, candidate, drawing, msg_error) Then
            Update_Preview_Ex_Show_Errors()
            Return False
        End If
        previewDrawing.Mouse_Event = ENUM_MouseEvent.None
        previewDrawing.isMouseMovePreview = False
        previewDrawing.isShow_Coordinate = False
        previewDrawing.config_DrawingScale = SYS_Config_Settings.DrawScale
        clsRCB_EditorTheme.Set_Drawing_Preview(previewDrawing, drawing)
        If Not _hasPreview Then
            Dim source As KCS_DrawingObjectData = clsRCB_EditorTheme.Get_Drawing_Source(previewDrawing)
            Dim bounds As Rect = clsRCB_FloorRenderer.Get_Preview_Bounds(source)
            If Not bounds.IsEmpty Then previewDrawing.SYS_Viewport.ZoomToWorldRect(bounds, 30)
        End If
        previewDrawing.Draw(False)
        _draftBeam = candidate
        _hasPreview = True
        Return True
    End Function

    ''' <summary>Hiển thị danh sách lỗi của thao tác hiện tại bằng ToastService chung; không xóa bản nháp hợp lệ.</summary>
    Private Sub Update_Preview_Ex_Show_Errors()
        ToastService.Show(Me, String.Join(Environment.NewLine, msg_error), ToastService.ENUM_ToastType.Warning)
    End Sub

    ''' <summary>Đổi chiều xiên hoặc nhãn cao độ và dựng lại từ toàn bộ thông số đang nhập.</summary>
    Private Sub Choice_Changed(sender As Object, e As RoutedEventArgs)
        If _isReady Then Update_Preview()
    End Sub

    ''' <summary>Mở lại bảng Type 01–09; giữ tên, số lượng, cao độ và chỉ trả kết quả cho Main khi hoàn thành editor được chọn.</summary>
    Private Sub btnSelectBeam_Click(sender As Object, e As RoutedEventArgs)
        msg_error.Clear()
        Dim picker As vRCB_SimpleBeamType = Nothing
        Dim slopedView As vRCB_SlopedQuickEntry = Nothing
        Try
            picker = New vRCB_SimpleBeamType()
            picker.Owner = Me
            If picker.ShowDialog() <> True Then Return

            Dim input As cSTR_RCB_QuickBeamInput = Nothing
            If Not clsRCB_QuickBeamEntry.Try_Get_Simple_Beam_Input(picker.SelectedType, txtName.Text, txtLevel.Text, input, msg_error) Then
                Update_Preview_Ex_Show_Errors()
                Return
            End If
            Dim quantity As Integer
            If Not Integer.TryParse(txtQuantity.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, quantity) Then
                msg_error.Add("Số lượng dầm phải là số nguyên.")
            End If
            input.Quantity = quantity
            input.Level = Update_Preview_Ex_Read_Number(txtLevel, "Cao độ")
            If msg_error.Count > 0 Then
                Update_Preview_Ex_Show_Errors()
                Return
            End If

            If TypeOf input Is cSTR_RCB_Type4QuickInput Then
                Dim wasReady As Boolean = _isReady
                _isReady = False
                Try
                    Load_Initial_Input(DirectCast(input, cSTR_RCB_Type4QuickInput))
                Finally
                    _isReady = wasReady
                End Try
                _hasPreview = False
                Update_Preview()
            Else
                slopedView = New vRCB_SlopedQuickEntry(input.Name, txtLevel.Text)
                slopedView.Owner = Me
                slopedView.ExistingBeamNames = ExistingBeamNames.ToList()
                slopedView.Load_Initial_Input(input)
                If slopedView.ShowDialog() = True Then
                    ResultBeam = slopedView.ResultBeam
                    DialogResult = True
                    Close()
                End If
            End If
        Catch ex As Exception
            msg_error.Clear()
            msg_error.Add("Không mở hoặc nhận được mẫu dầm: " & ex.Message)
            Update_Preview_Ex_Show_Errors()
        Finally
            If slopedView IsNot Nothing Then slopedView.Close()
            If picker IsNot Nothing Then picker.Close()
        End Try
    End Sub

    ''' <summary>Hiện tiến trình và khóa form khi kiểm tra, render bản nháp cuối; chỉ trả dữ liệu thành công để Main commit/lưu.</summary>
    Private Sub btnApply_Click(sender As Object, e As RoutedEventArgs)
        Dim progress As New clsProgressBar("RCB - Hoàn thành dầm đơn giản")
        Dim previousEnabled As Boolean = IsEnabled
        Try
            IsEnabled = False
            progress.IsIndeterminate = True
            progress.Progress_Label = "Đang render dầm đơn giản..."
            progress.Show()
            Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.Background, New Action(Sub() progress.Progress_Label = "Đang render dầm đơn giản..."))
            If Not Update_Preview() Then Return
            ResultBeam = New cSTR_Beam With {.Name = _draftBeam.Name, .Quantity = _draftBeam.Quantity, .Model = clsRCB_Project.Clone_Model(_draftBeam.Model)}
        Finally
            progress.Hide()
            IsEnabled = previousEnabled
        End Try
        DialogResult = True
        Close()
    End Sub

    ''' <summary>Hủy hoặc đóng bằng nút tường minh, không trả dầm chưa hoàn thành.</summary>
    Private Sub Cancel_View(sender As Object, e As RoutedEventArgs)
        ResultBeam = Nothing
        DialogResult = False
        Close()
    End Sub

    ''' <summary>Enter chỉ cập nhật preview; Escape hủy toàn bộ bản nháp.</summary>
    Private Sub vRCB_Type4QuickEntry_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Escape Then
            e.Handled = True
            Cancel_View(sender, e)
        ElseIf e.Key = Key.Enter AndAlso _isReady Then
            e.Handled = True
            Update_Preview()
        End If
    End Sub

    ''' <summary>Kéo View bằng tiêu đề khi nút chuột trái đang được giữ.</summary>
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
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbDirection qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbDirection_SelectionChanged(sender As Object, e As RoutedEventArgs)
        Choice_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkLevelA qua luồng xử lý chung hiện có.</summary>
    Private Sub chkLevelA_Checked(sender As Object, e As RoutedEventArgs)
        Choice_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkLevelA qua luồng xử lý chung hiện có.</summary>
    Private Sub chkLevelA_Unchecked(sender As Object, e As RoutedEventArgs)
        Choice_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkLevelB qua luồng xử lý chung hiện có.</summary>
    Private Sub chkLevelB_Checked(sender As Object, e As RoutedEventArgs)
        Choice_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkLevelB qua luồng xử lý chung hiện có.</summary>
    Private Sub chkLevelB_Unchecked(sender As Object, e As RoutedEventArgs)
        Choice_Changed(sender, e)
    End Sub
End Class
