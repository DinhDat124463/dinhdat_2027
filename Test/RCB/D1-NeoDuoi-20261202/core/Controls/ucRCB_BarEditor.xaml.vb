Imports System.Windows.Controls.Primitives
Imports System.Text.RegularExpressions
Imports System.Windows.Input
Imports System.Globalization

Public Class ucRCB_BarEditor
    Private _isUpdating As Boolean
    ''' <summary>Nội dung số lượng đã xác nhận hoặc nạp bằng mã, dùng tránh xác nhận lặp khi rời ô sau Enter.</summary>
    Private _confirmedQuantityText As String = String.Empty

    Public Event ValueChanged As EventHandler

    ''' <summary>Danh sách số lượng gợi ý; khi cho phép gõ, đổi danh sách vẫn giữ nội dung hiện tại để View kiểm tra.</summary>
    Public Property QuantityChoices As IEnumerable(Of Integer)
        Get
            Return TryCast(cbbQuantity.ItemsSource, IEnumerable(Of Integer))
        End Get
        Set(value As IEnumerable(Of Integer))
            If Not AllowQuantityInput Then
                SetItemsSource(cbbQuantity, value)
                Return
            End If
            Dim quantityText As String = cbbQuantity.Text
            Dim previousUpdating As Boolean = _isUpdating
            _isUpdating = True
            Try
                cbbQuantity.ItemsSource = value
                Dim quantity As Integer
                If Integer.TryParse(quantityText, NumberStyles.Integer, CultureInfo.InvariantCulture, quantity) Then
                    cbbQuantity.SelectedItem = quantity
                End If
                cbbQuantity.Text = quantityText
            Finally
                _isUpdating = previousUpdating
            End Try
        End Set
    End Property

    ''' <summary>Cho phép gõ số lượng trong chế độ tùy chỉnh; danh sách vẫn cung cấp các giá trị gợi ý theo bề rộng.</summary>
    Public Property AllowQuantityInput As Boolean
        Get
            Return cbbQuantity.IsEditable
        End Get
        Set(value As Boolean)
            If cbbQuantity.IsEditable = value Then Return
            Dim selected As Nullable(Of Integer) = SelectedQuantity
            Dim previousUpdating As Boolean = _isUpdating
            _isUpdating = True
            Try
                cbbQuantity.IsEditable = value
                cbbQuantity.IsTextSearchEnabled = Not value
                cbbQuantity.SelectedItem = selected
                If value Then
                    If selected.HasValue Then
                        cbbQuantity.Text = selected.Value.ToString(CultureInfo.InvariantCulture)
                    Else
                        cbbQuantity.Text = String.Empty
                    End If
                End If
                _confirmedQuantityText = cbbQuantity.Text.Trim()
            Finally
                _isUpdating = previousUpdating
            End Try
        End Set
    End Property

    Public Property DiameterChoices As IEnumerable(Of Integer)
        Get
            Return TryCast(cbbDiameter.ItemsSource, IEnumerable(Of Integer))
        End Get
        Set(value As IEnumerable(Of Integer))
            SetItemsSource(cbbDiameter, value)
        End Set
    End Property

    ''' <summary>Số lượng nguyên dương từ ô gõ hoặc mục chọn; Nothing khi để trống hoặc nội dung không hợp lệ.</summary>
    Public Property SelectedQuantity As Nullable(Of Integer)
        Get
            If AllowQuantityInput Then
                Dim quantity As Integer
                If Integer.TryParse(cbbQuantity.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, quantity) AndAlso quantity > 0 Then
                    Return quantity
                End If
                Return Nothing
            End If
            If cbbQuantity.SelectedItem Is Nothing Then
                Return Nothing
            End If
            Return Convert.ToInt32(cbbQuantity.SelectedItem)
        End Get
        Set(value As Nullable(Of Integer))
            Dim previousUpdating As Boolean = _isUpdating
            _isUpdating = True
            Try
                cbbQuantity.SelectedItem = value
                If AllowQuantityInput Then
                    If value.HasValue Then
                        cbbQuantity.Text = value.Value.ToString(CultureInfo.InvariantCulture)
                    Else
                        cbbQuantity.Text = String.Empty
                    End If
                End If
                _confirmedQuantityText = cbbQuantity.Text.Trim()
            Finally
                _isUpdating = previousUpdating
            End Try
            UpdateQuickBarText()
        End Set
    End Property

    Public Property SelectedDiameter As Nullable(Of Integer)
        Get
            If cbbDiameter.SelectedItem Is Nothing Then
                Return Nothing
            End If
            Return Convert.ToInt32(cbbDiameter.SelectedItem)
        End Get
        Set(value As Nullable(Of Integer))
            SetSelectedItem(cbbDiameter, value)
            UpdateQuickBarText()
        End Set
    End Property

    ''' <summary>Cho biết đầu thanh đang tự động tính neo; khi bật sẽ đặt về 0 và khóa L1/L2.</summary>
    Public Property StartAutomatic As Boolean
        Get
            Return chkStartAutomatic.IsChecked = True
        End Get
        Set(value As Boolean)
            SetChecked(chkStartAutomatic, value)
            UpdateEndpointInputState(True)
        End Set
    End Property

    ''' <summary>Cho biết cuối thanh đang tự động tính neo; khi bật sẽ đặt về 0 và khóa L1/L2.</summary>
    Public Property EndAutomatic As Boolean
        Get
            Return chkEndAutomatic.IsChecked = True
        End Get
        Set(value As Boolean)
            SetChecked(chkEndAutomatic, value)
            UpdateEndpointInputState(False)
        End Set
    End Property

    Public Property StartL1Text As String
        Get
            Return txtStartL1.Text
        End Get
        Set(value As String)
            SetText(txtStartL1, value)
        End Set
    End Property

    Public Property StartL2Text As String
        Get
            Return txtStartL2.Text
        End Get
        Set(value As String)
            SetText(txtStartL2, value)
        End Set
    End Property

    Public Property EndL1Text As String
        Get
            Return txtEndL1.Text
        End Get
        Set(value As String)
            SetText(txtEndL1, value)
        End Set
    End Property

    Public Property EndL2Text As String
        Get
            Return txtEndL2.Text
        End Get
        Set(value As String)
            SetText(txtEndL2, value)
        End Set
    End Property

    ''' <summary>Cho phép chỉnh chế độ và kích thước neo của đầu đang chọn.</summary>
    Public WriteOnly Property EndpointsEnabled As Boolean
        Set(value As Boolean)
            chkStartAutomatic.IsEnabled = value
            chkEndAutomatic.IsEnabled = value
            txtStartL1.IsEnabled = value AndAlso Not StartAutomatic
            txtStartL2.IsEnabled = value AndAlso Not StartAutomatic
            txtEndL1.IsEnabled = value AndAlso Not EndAutomatic
            txtEndL2.IsEnabled = value AndAlso Not EndAutomatic
        End Set
    End Property

    Public Property PropertiesEnabled As Boolean
        Get
            Return grdBarProperties.IsEnabled
        End Get
        Set(value As Boolean)
            grdBarProperties.IsEnabled = value
        End Set
    End Property

    Public Property StartLengthsEnabled As Boolean
        Get
            Return txtStartL1.IsEnabled AndAlso txtStartL2.IsEnabled
        End Get
        Set(value As Boolean)
            txtStartL1.IsEnabled = value
            txtStartL2.IsEnabled = value
        End Set
    End Property

    Public Property EndLengthsEnabled As Boolean
        Get
            Return txtEndL1.IsEnabled AndAlso txtEndL2.IsEnabled
        End Get
        Set(value As Boolean)
            txtEndL1.IsEnabled = value
            txtEndL2.IsEnabled = value
        End Set
    End Property

    Public Property BarSummary As String
        Get
            Return txtBarSummary.Text
        End Get
        Set(value As String)
            txtBarSummary.Text = value
        End Set
    End Property

    Public Property Instructions As String
        Get
            Return txtInstructions.Text
        End Get
        Set(value As String)
            txtInstructions.Text = value
        End Set
    End Property

    Public Property CapacityMessage As String
        Get
            Return txtCapacityWarning.Text
        End Get
        Set(value As String)
            Dim message As String = If(value, "").Trim()
            txtCapacityWarning.Text = message
            capacityWarning.Visibility = If(message.Length > 0, Visibility.Visible, Visibility.Collapsed)
            barPropertiesScroll.Visibility = If(message.Length > 0, Visibility.Collapsed, Visibility.Visible)
        End Set
    End Property

    ''' <summary>
    ''' Đồng bộ ô nhập nhanh theo số lượng và đường kính đang chọn, rồi phát ValueChanged cho bên sử dụng control. Bỏ qua sự kiện sinh ra trong lúc cập nhật giao diện bằng mã.
    ''' </summary>
    Private Sub Input_Changed(sender As Object, e As EventArgs)
        If _isUpdating Then
            Return
        End If
        UpdateQuickBarText()
        RaiseEvent ValueChanged(Me, EventArgs.Empty)
    End Sub

    ''' <summary>
    ''' Chuyển đầu/cuối thanh giữa chế độ tự động và thủ công; giữ nguyên kiểu do quy tắc vị trí đã chọn và khóa L1/L2 khi tự động.
    ''' </summary>
    Private Sub AutomaticMode_Changed(sender As Object, e As RoutedEventArgs)
        If _isUpdating Then
            Return
        End If
        Dim isStart As Boolean = Object.ReferenceEquals(sender, chkStartAutomatic)
        UpdateEndpointInputState(isStart)
        RaiseEvent ValueChanged(Me, EventArgs.Empty)
    End Sub

    ''' <summary>
    ''' Xác nhận các giá trị L1/L2 của đầu hoặc cuối thanh khi người dùng nhấn Enter; việc gõ số không cập nhật model hay render lại bản vẽ.
    ''' </summary>
    Private Sub LengthInput_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If _isUpdating OrElse e.Key <> Key.Enter Then
            Return
        End If
        RaiseEvent ValueChanged(Me, EventArgs.Empty)
        txtLengthConfirmation.Visibility = Visibility.Collapsed
        e.Handled = True
    End Sub

    ''' <summary>
    ''' Đồng bộ trạng thái cho phép chọn kiểu và nhập L1/L2 của một đầu thanh theo checkbox tự động tương ứng.
    ''' </summary>
    Private Sub UpdateEndpointInputState(isStart As Boolean)
        If isStart Then
            Dim isManual As Boolean = chkStartAutomatic.IsChecked <> True
            txtStartL1.IsEnabled = isManual
            txtStartL2.IsEnabled = isManual
            If Not isManual Then
                SetText(txtStartL1, "0")
                SetText(txtStartL2, "0")
            End If
            Return
        End If
        Dim isEndManual As Boolean = chkEndAutomatic.IsChecked <> True
        txtEndL1.IsEnabled = isEndManual
        txtEndL2.IsEnabled = isEndManual
        If Not isEndManual Then
            SetText(txtEndL1, "0")
            SetText(txtEndL2, "0")
        End If
    End Sub

    ''' <summary>
    ''' Xác nhận ký hiệu cốt thép nhập nhanh khi người dùng nhấn Enter và đánh dấu phím đã xử lý.
    ''' </summary>
    Private Sub txtQuickBar_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key <> Key.Enter Then
            Return
        End If
        ApplyQuickBarText()
        e.Handled = True
    End Sub

    ''' <summary>
    ''' Phân tích ký hiệu dạng 2D18, chấp nhận D, Ø hoặc Φ. Chế độ tùy chỉnh nhận số lượng nguyên dương ngoài gợi ý; chế độ thiết lập sẵn và đường kính giữ kiểm tra danh sách. Đồng bộ hai ô trước khi phát ValueChanged để View kiểm tra sức chứa.
    ''' </summary>
    Private Sub ApplyQuickBarText()
        If _isUpdating Then
            Return
        End If
        Dim input As String = txtQuickBar.Text.Trim()
        Dim match As Match = Regex.Match(input, "^(\d+)\s*[DØΦ]\s*(\d+)$", RegexOptions.IgnoreCase)
        If Not match.Success Then
            UpdateQuickBarText()
            txtQuickBar.ToolTip = "Nhập theo dạng 2D18."
            Return
        End If
        Dim quantity As Integer
        Dim diameter As Integer
        If Not Integer.TryParse(match.Groups(1).Value, quantity) OrElse quantity <= 0 Then
            UpdateQuickBarText()
            txtQuickBar.ToolTip = "Số lượng thanh phải lớn hơn 0."
            Return
        End If
        If Not Integer.TryParse(match.Groups(2).Value, diameter) OrElse diameter <= 0 Then
            UpdateQuickBarText()
            txtQuickBar.ToolTip = "Đường kính thanh phải lớn hơn 0."
            Return
        End If
        Dim quantities As IEnumerable(Of Integer) = QuantityChoices
        If Not AllowQuantityInput AndAlso (quantities Is Nothing OrElse Not quantities.Contains(quantity)) Then
            UpdateQuickBarText()
            txtQuickBar.ToolTip = "Số lượng " & quantity.ToString() & " không có trong danh sách lựa chọn."
            Return
        End If
        Dim diameters As IEnumerable(Of Integer) = DiameterChoices
        If diameters Is Nothing OrElse Not diameters.Contains(diameter) Then
            UpdateQuickBarText()
            txtQuickBar.ToolTip = "Đường kính D" & diameter.ToString() & " không có trong danh sách lựa chọn."
            Return
        End If
        _isUpdating = True
        Try
            cbbQuantity.SelectedItem = quantity
            If AllowQuantityInput Then cbbQuantity.Text = quantity.ToString(CultureInfo.InvariantCulture)
            _confirmedQuantityText = cbbQuantity.Text.Trim()
            cbbDiameter.SelectedItem = diameter
            txtQuickBar.Text = quantity.ToString() & "D" & diameter.ToString()
            txtQuickBar.ToolTip = "Nhập theo dạng 2D18"
        Finally
            _isUpdating = False
        End Try
        RaiseEvent ValueChanged(Me, EventArgs.Empty)
    End Sub

    ''' <summary>
    ''' Ghép số lượng được chọn hoặc nhập và đường kính thành ký hiệu dạng 2D18 khi cả hai giá trị hợp lệ.
    ''' </summary>
    Private Sub UpdateQuickBarText()
        Dim quantity As Nullable(Of Integer) = SelectedQuantity
        If Not quantity.HasValue OrElse cbbDiameter.SelectedItem Is Nothing Then
            Return
        End If
        Dim diameter As Integer = Convert.ToInt32(cbbDiameter.SelectedItem)
        SetText(txtQuickBar, quantity.Value.ToString(CultureInfo.InvariantCulture) & "D" & diameter.ToString())
        txtQuickBar.ToolTip = "Nhập theo dạng 2D18"
    End Sub

    ''' <summary>
    ''' Gán nguồn danh sách cho control lựa chọn trong khi bật cờ cập nhật để tránh phát ValueChanged từ các sự kiện phát sinh; khôi phục cờ trong Finally.
    ''' </summary>
    Private Sub SetItemsSource(target As ItemsControl, value As Object)
        _isUpdating = True
        Try
            target.ItemsSource = value
        Finally
            _isUpdating = False
        End Try
    End Sub

    ''' <summary>
    ''' Gán mục được chọn cho Selector trong khi bật cờ cập nhật để bỏ qua các sự kiện thay đổi phát sinh; khôi phục cờ trong Finally.
    ''' </summary>
    Private Sub SetSelectedItem(target As Selector, value As Object)
        _isUpdating = True
        Try
            target.SelectedItem = value
        Finally
            _isUpdating = False
        End Try
    End Sub

    ''' <summary>
    ''' Gán chỉ số lựa chọn cho Selector trong khi bật cờ cập nhật để bỏ qua các sự kiện thay đổi phát sinh; khôi phục cờ trong Finally.
    ''' </summary>
    Private Sub SetSelectedIndex(target As Selector, value As Integer)
        _isUpdating = True
        Try
            target.SelectedIndex = value
        Finally
            _isUpdating = False
        End Try
    End Sub

    ''' <summary>
    ''' Gán nội dung cho TextBox trong khi bật cờ cập nhật để bỏ qua các sự kiện thay đổi phát sinh; khôi phục cờ trong Finally.
    ''' </summary>
    Private Sub SetText(target As TextBox, value As String)
        _isUpdating = True
        Try
            target.Text = value
        Finally
            _isUpdating = False
        End Try
        If txtLengthConfirmation IsNot Nothing Then
            txtLengthConfirmation.Visibility = Visibility.Collapsed
        End If
    End Sub

    ''' <summary>
    ''' Gán trạng thái checkbox trong khi chặn sự kiện ValueChanged phát sinh từ việc đồng bộ giao diện bằng mã.
    ''' </summary>
    Private Sub SetChecked(target As CheckBox, value As Boolean)
        _isUpdating = True
        Try
            target.IsChecked = value
        Finally
            _isUpdating = False
        End Try
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbDiameter qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbDiameter_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbQuantity qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbQuantity_SelectionChanged(sender As Object, e As EventArgs)
        If _isUpdating Then Return
        If AllowQuantityInput Then
            If cbbQuantity.SelectedItem Is Nothing Then Return
            Dim quantity As Integer = Convert.ToInt32(cbbQuantity.SelectedItem)
            SelectedQuantity = quantity
        End If
        Input_Changed(sender, e)
    End Sub

    ''' <summary>Xác nhận số lượng gõ khi Enter; khi danh sách đang mở, để ComboBox nhận mục đang chọn.</summary>
    Private Sub cbbQuantity_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If Not AllowQuantityInput OrElse e.Key <> Key.Enter OrElse e.IsRepeat OrElse cbbQuantity.IsDropDownOpen Then Return
        Apply_Quantity_Input(confirmUnchanged:=True)
        e.Handled = True
    End Sub

    ''' <summary>Xác nhận số lượng gõ khi rời ô, giữ lượt xác nhận duy nhất nếu Enter đã xử lý nội dung đó.</summary>
    Private Sub cbbQuantity_LostKeyboardFocus(sender As Object, e As KeyboardFocusChangedEventArgs)
        If cbbQuantity.IsKeyboardFocusWithin OrElse cbbQuantity.IsDropDownOpen Then Return
        Apply_Quantity_Input()
    End Sub

    ''' <summary>Chuẩn hóa số lượng và xác nhận qua View. Enter xác nhận cả giá trị đang hiển thị để áp dụng cho nhiều thanh khác số lượng; rời ô chỉ xác nhận nội dung mới.</summary>
    Private Sub Apply_Quantity_Input(Optional confirmUnchanged As Boolean = False)
        If _isUpdating OrElse Not AllowQuantityInput OrElse Not cbbQuantity.IsEnabled Then Return
        Dim input As String = cbbQuantity.Text.Trim()
        If Not confirmUnchanged AndAlso String.Equals(input, _confirmedQuantityText, StringComparison.Ordinal) Then Return
        _confirmedQuantityText = input
        Dim quantity As Nullable(Of Integer) = SelectedQuantity
        If quantity.HasValue Then SelectedQuantity = quantity
        Input_Changed(cbbQuantity, EventArgs.Empty)
    End Sub

    ''' <summary>Xử lý sự kiện Checked của chkEndAutomatic qua luồng xử lý chung hiện có.</summary>
    Private Sub chkEndAutomatic_Checked(sender As Object, e As RoutedEventArgs)
        AutomaticMode_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkEndAutomatic qua luồng xử lý chung hiện có.</summary>
    Private Sub chkEndAutomatic_Unchecked(sender As Object, e As RoutedEventArgs)
        AutomaticMode_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkStartAutomatic qua luồng xử lý chung hiện có.</summary>
    Private Sub chkStartAutomatic_Checked(sender As Object, e As RoutedEventArgs)
        AutomaticMode_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkStartAutomatic qua luồng xử lý chung hiện có.</summary>
    Private Sub chkStartAutomatic_Unchecked(sender As Object, e As RoutedEventArgs)
        AutomaticMode_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtEndL1 qua luồng xử lý chung hiện có.</summary>
    Private Sub txtEndL1_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        LengthInput_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtEndL2 qua luồng xử lý chung hiện có.</summary>
    Private Sub txtEndL2_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        LengthInput_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtStartL1 qua luồng xử lý chung hiện có.</summary>
    Private Sub txtStartL1_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        LengthInput_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtStartL2 qua luồng xử lý chung hiện có.</summary>
    Private Sub txtStartL2_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        LengthInput_PreviewKeyDown(sender, e)
    End Sub
End Class
