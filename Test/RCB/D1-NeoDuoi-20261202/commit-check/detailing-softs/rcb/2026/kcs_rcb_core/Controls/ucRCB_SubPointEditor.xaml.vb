Imports System.Globalization
Imports System.Linq
Imports kcs_common.clsFunc_JSON
Imports kcs_rcb_core.clsSYS_VAR

Public Class ucRCB_SubPointEditor
    ''' <summary>Xác nhận ô thông số cấu kiện đang chọn bằng Enter và gửi yêu cầu cập nhật.</summary>
    Private Sub ucRCB_SubPointEditor_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key <> Key.Enter OrElse Not TypeOf Keyboard.FocusedElement Is TextBox Then
            Return
        End If
        e.Handled = True
        If Not _isLoading Then
            btnUpdate_Click(sender, e)
        End If
    End Sub

    Private _beam As cSTR_RCB_INFO
    Private _items As New List(Of cSTR_RCB_SubPoint)()
    Private _isLoading As Boolean = True
    Private _selectedBeamIndex As Integer = -1

    Public Event ApplyRequested(change As cSTR_RCB_SubPointChange)
    Public Event ValidationFailed(messages As List(Of String))

    ''' <summary>
    ''' Khởi tạo editor dầm phụ và trụ, nạp danh sách đường kính thép rồi thiết lập trạng thái chưa có model.
    ''' </summary>
    Public Sub New()
        InitializeComponent()
        cbbFi.ItemsSource = kcs_common.KCS_Config_Object.Get_Fi_List().Where(Function(value) value > 0).Distinct().OrderBy(Function(value) value).ToList()
        _isLoading = False
        BindBeam(Nothing)
    End Sub

    ''' <summary>
    ''' Gắn model bản nháp và nạp danh sách nhịp cùng các cấu kiện của nhịp đang chọn.
    ''' </summary>
    Public Sub BindBeam(beam As cSTR_RCB_INFO)
        _beam = beam
        If beam Is Nothing OrElse beam.List_Beam Is Nothing OrElse beam.List_Beam.Count = 0 Then
            _selectedBeamIndex = -1
        ElseIf _selectedBeamIndex < 0 Then
            _selectedBeamIndex = 0
        ElseIf _selectedBeamIndex >= beam.List_Beam.Count Then
            _selectedBeamIndex = beam.List_Beam.Count - 1
        End If
        LoadItems()
    End Sub

    ''' <summary>
    ''' Chọn nhịp theo chỉ số hợp lệ để đồng bộ với nhịp đang được chọn trên bản vẽ.
    ''' </summary>
    Public Sub SelectBeam(index As Integer)
        If _beam IsNot Nothing AndAlso _beam.List_Beam IsNot Nothing AndAlso index >= 0 AndAlso index < _beam.List_Beam.Count Then
            _selectedBeamIndex = index
            LoadItems()
        End If
    End Sub

    ''' <summary>
    ''' Nạp dữ liệu cấu kiện được chọn vào các trường nhập.
    ''' </summary>
    Private Sub lstItems_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
        Dim index As Integer = lstItems.SelectedIndex
        If _isLoading OrElse index < 0 OrElse index >= _items.Count Then
            Return
        End If
        Dim item = _items(index)
        _isLoading = True
        rdbBeam.IsChecked = item.Type = ENUM_RCB_SubPoint_Type.Beam
        rdbPillar.IsChecked = item.Type = ENUM_RCB_SubPoint_Type.Pillar
        txtX.Text = item.X.ToString(CultureInfo.InvariantCulture)
        txtB.Text = item.Section.B.ToString(CultureInfo.InvariantCulture)
        txtDx.Text = item.Section.Dx.ToString(CultureInfo.InvariantCulture)
        txtH.Text = item.Section.H.ToString(CultureInfo.InvariantCulture)
        chkReinforcement.IsChecked = item.HasShearReinforcement
        rdbStirrup.IsChecked = item.ReinforcementType = ENUM_RCB_SubPoint_Reinforcement_Type.Stirrup
        rdbHanger.IsChecked = item.ReinforcementType = ENUM_RCB_SubPoint_Reinforcement_Type.HangerBar
        txtCount.Text = item.BarCount.ToString(CultureInfo.InvariantCulture)
        cbbFi.SelectedItem = item.BarFi
        rdbDetailed.IsChecked = item.DisplayMode = ENUM_RCB_SubPoint_Display_Mode.Detailed
        rdbCallout.IsChecked = item.DisplayMode = ENUM_RCB_SubPoint_Display_Mode.DetailCallout
        _isLoading = False
        UpdateEnabledState()
    End Sub

    ''' <summary>
    ''' Thêm cấu kiện hợp lệ vào danh sách nhịp và yêu cầu Designer áp dụng trên bản sao.
    ''' </summary>
    Private Sub btnAdd_Click(sender As Object, e As RoutedEventArgs)
        Dim item As cSTR_RCB_SubPoint = Nothing
        If Not TryReadItem(item) Then
            Return
        End If
        item.id = If(_items.Count = 0, 1, _items.Max(Function(value) value.id) + 1)
        If _items.Any(Function(value) value.Type = item.Type AndAlso value.X = item.X) Then
            RaiseEvent ValidationFailed(New List(Of String) From {"Vị trí này đã có một cấu kiện cùng loại."})
            Return
        End If
        _items.Add(item)
        ApplyItems()
    End Sub

    ''' <summary>
    ''' Ghi đè cấu kiện đang chọn bằng dữ liệu hợp lệ và yêu cầu Designer áp dụng.
    ''' </summary>
    Private Sub btnUpdate_Click(sender As Object, e As RoutedEventArgs)
        Dim index As Integer = lstItems.SelectedIndex
        If index < 0 Then
            Return
        End If
        Dim item As cSTR_RCB_SubPoint = Nothing
        If Not TryReadItem(item) Then
            Return
        End If
        item.id = _items(index).id
        _items(index) = item
        ApplyItems()
    End Sub

    ''' <summary>
    ''' Xóa cấu kiện đang chọn và yêu cầu Designer áp dụng danh sách còn lại.
    ''' </summary>
    Private Sub btnDelete_Click(sender As Object, e As RoutedEventArgs)
        Dim index As Integer = lstItems.SelectedIndex
        If index < 0 Then
            Return
        End If
        _items.RemoveAt(index)
        ApplyItems()
    End Sub

    ''' <summary>
    ''' Xóa toàn bộ dầm phụ và trụ của nhịp đang chọn.
    ''' </summary>
    Private Sub btnClear_Click(sender As Object, e As RoutedEventArgs)
        _items.Clear()
        ApplyItems()
    End Sub

    ''' <summary>
    ''' Cập nhật trường nhập theo loại cấu kiện.
    ''' </summary>
    Private Sub Type_Changed(sender As Object, e As RoutedEventArgs)
        If Not _isLoading Then
            UpdateEnabledState()
        End If
    End Sub

    ''' <summary>
    ''' Cập nhật trường gia cường khi bật hoặc tắt lựa chọn.
    ''' </summary>
    Private Sub Reinforcement_Changed(sender As Object, e As RoutedEventArgs)
        If Not _isLoading Then
            UpdateEnabledState()
        End If
    End Sub

    ''' <summary>
    ''' Cập nhật trường đường kính khi chuyển giữa cốt đai và cốt treo.
    ''' </summary>
    Private Sub ReinforcementType_Changed(sender As Object, e As RoutedEventArgs)
        If Not _isLoading Then
            UpdateEnabledState()
        End If
    End Sub

    ''' <summary>
    ''' Sao chép cấu kiện của nhịp đang chọn vào bộ đệm giao diện và dựng lại nhãn danh sách.
    ''' </summary>
    Private Sub LoadItems()
        _items = New List(Of cSTR_RCB_SubPoint)()
        Dim span = GetSelectedSpan()
        If span IsNot Nothing AndAlso span.SubPoints IsNot Nothing Then
            For Each item In span.SubPoints.OrderBy(Function(value) value.X)
                _items.Add(JSON_Make_Copy(item))
            Next
        End If
        RefreshList()
        If _items.Count = 0 Then
            LoadDefaultInput()
        End If
    End Sub

    ''' <summary>
    ''' Nạp bộ thông số mẫu ban đầu cho form thêm mới, tự giới hạn vị trí X theo chiều dài nhịp đang chọn.
    ''' </summary>
    Private Sub LoadDefaultInput()
        Dim span As cSTR_RCB_BEAM = GetSelectedSpan()
        Dim defaultX As Decimal = 1000D
        If span IsNot Nothing AndAlso span.Length <= 2000D Then
            defaultX = span.Length / 2D
        End If
        _isLoading = True
        rdbBeam.IsChecked = True
        rdbPillar.IsChecked = False
        txtX.Text = defaultX.ToString(CultureInfo.InvariantCulture)
        txtB.Text = "300"
        txtDx.Text = "150"
        txtH.Text = "500"
        chkReinforcement.IsChecked = True
        rdbStirrup.IsChecked = True
        rdbHanger.IsChecked = False
        txtCount.Text = "5"
        If cbbFi.Items.Contains(8) Then
            cbbFi.SelectedItem = 8
        ElseIf cbbFi.Items.Count > 0 Then
            cbbFi.SelectedIndex = 0
        End If
        rdbDetailed.IsChecked = True
        rdbCallout.IsChecked = False
        _isLoading = False
        UpdateEnabledState()
    End Sub

    ''' <summary>
    ''' Phát thay đổi chứa bản sao toàn bộ danh sách của nhịp hiện tại.
    ''' </summary>
    Private Sub ApplyItems()
        Dim change As New cSTR_RCB_SubPointChange()
        change.BeamIndex = _selectedBeamIndex
        change.Items = _items.OrderBy(Function(value) value.X).Select(Function(value) JSON_Make_Copy(value)).ToList()
        RaiseEvent ApplyRequested(change)
    End Sub

    ''' <summary>
    ''' Dựng nhãn DP/TR theo vị trí và giữ lựa chọn hiện tại khi có thể.
    ''' </summary>
    Private Sub RefreshList()
        Dim selected As Integer = lstItems.SelectedIndex
        _items = _items.OrderBy(Function(value) value.X).ToList()
        lstItems.ItemsSource = _items.Select(Function(value) If(value.Type = ENUM_RCB_SubPoint_Type.Beam, "(DP): ", "(TR): ") & value.X.ToString("0.##", CultureInfo.InvariantCulture)).ToList()
        If _items.Count > 0 Then
            lstItems.SelectedIndex = Math.Max(0, Math.Min(selected, _items.Count - 1))
        End If
    End Sub

    ''' <summary>
    ''' Đọc và kiểm tra trường nhập, trả cấu kiện mới hoặc phát danh sách lỗi cho Designer.
    ''' </summary>
    Private Function TryReadItem(ByRef item As cSTR_RCB_SubPoint) As Boolean
        Dim messages As New List(Of String)()
        Dim x As Decimal
        Dim width As Decimal
        Dim dx As Decimal
        Dim height As Decimal
        Dim count As Integer
        If Not Decimal.TryParse(txtX.Text, NumberStyles.Number, CultureInfo.InvariantCulture, x) Then
            messages.Add("Vị trí X không hợp lệ.")
        End If
        If Not Decimal.TryParse(txtB.Text, NumberStyles.Number, CultureInfo.InvariantCulture, width) OrElse width <= 0D Then
            messages.Add("Chiều rộng Cx phải lớn hơn 0.")
        End If
        If Not Decimal.TryParse(txtDx.Text, NumberStyles.Number, CultureInfo.InvariantCulture, dx) OrElse dx < 0D OrElse dx > width Then
            messages.Add("Dx phải nằm từ 0 đến Cx.")
        End If
        If Not Decimal.TryParse(txtH.Text, NumberStyles.Number, CultureInfo.InvariantCulture, height) OrElse height <= 0D Then
            messages.Add("Chiều cao H phải lớn hơn 0.")
        End If
        Dim span = GetSelectedSpan()
        If span Is Nothing OrElse x <= 0D OrElse x >= span.Length OrElse x - dx < 0D OrElse x - dx + width > span.Length Then
            messages.Add("Cấu kiện phải nằm hoàn toàn bên trong nhịp.")
        End If
        If Not Integer.TryParse(txtCount.Text, count) OrElse count <= 0 Then
            messages.Add("Số lượng cốt gia cường phải lớn hơn 0.")
        End If
        If messages.Count > 0 Then
            RaiseEvent ValidationFailed(messages)
            Return False
        End If
        Dim subPointType As ENUM_RCB_SubPoint_Type = ENUM_RCB_SubPoint_Type.Beam
        If rdbPillar.IsChecked = True Then
            subPointType = ENUM_RCB_SubPoint_Type.Pillar
        End If
        Dim reinforcementType As ENUM_RCB_SubPoint_Reinforcement_Type = ENUM_RCB_SubPoint_Reinforcement_Type.Stirrup
        If rdbHanger.IsChecked = True Then
            reinforcementType = ENUM_RCB_SubPoint_Reinforcement_Type.HangerBar
        End If
        Dim barDiameter As Integer = 16
        If cbbFi.SelectedItem IsNot Nothing Then
            barDiameter = CInt(cbbFi.SelectedItem)
        End If
        Dim displayMode As ENUM_RCB_SubPoint_Display_Mode = ENUM_RCB_SubPoint_Display_Mode.Detailed
        If rdbCallout.IsChecked = True Then
            displayMode = ENUM_RCB_SubPoint_Display_Mode.DetailCallout
        End If
        Dim section As New cSTR_RCB_Section_Info()
        section.B = width
        section.H = height
        section.Dx = dx
        item = New cSTR_RCB_SubPoint()
        item.Type = subPointType
        item.X = x
        item.Section = section
        item.HasShearReinforcement = chkReinforcement.IsChecked = True
        item.ReinforcementType = reinforcementType
        item.BarCount = count
        item.BarFi = barDiameter
        item.DisplayMode = displayMode
        Return True
    End Function

    ''' <summary>
    ''' Trả nhịp đang chọn hoặc Nothing khi chỉ số/model không hợp lệ.
    ''' </summary>
    Private Function GetSelectedSpan() As cSTR_RCB_BEAM
        If _beam Is Nothing OrElse _beam.List_Beam Is Nothing OrElse _selectedBeamIndex < 0 OrElse _selectedBeamIndex >= _beam.List_Beam.Count Then
            Return Nothing
        End If
        Return _beam.List_Beam(_selectedBeamIndex)
    End Function

    ''' <summary>
    ''' Chỉ cho chỉnh gia cường đối với dầm phụ và hiện đường kính khi chọn cốt treo.
    ''' </summary>
    Private Sub UpdateEnabledState()
        Dim isBeam As Boolean = rdbBeam.IsChecked = True
        chkReinforcement.IsEnabled = isBeam
        If Not isBeam Then
            chkReinforcement.IsChecked = False
        End If
        pnlReinforcementType.IsEnabled = isBeam AndAlso chkReinforcement.IsChecked = True
        txtCount.IsEnabled = pnlReinforcementType.IsEnabled
        lblFi.Visibility = If(pnlReinforcementType.IsEnabled AndAlso rdbHanger.IsChecked = True, Visibility.Visible, Visibility.Collapsed)
        cbbFi.Visibility = lblFi.Visibility
    End Sub
    ''' <summary>Xử lý sự kiện Checked của rdbBeam qua luồng xử lý chung hiện có.</summary>
    Private Sub rdbBeam_Checked(sender As Object, e As RoutedEventArgs)
        Type_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của rdbPillar qua luồng xử lý chung hiện có.</summary>
    Private Sub rdbPillar_Checked(sender As Object, e As RoutedEventArgs)
        Type_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkReinforcement qua luồng xử lý chung hiện có.</summary>
    Private Sub chkReinforcement_Checked(sender As Object, e As RoutedEventArgs)
        Reinforcement_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkReinforcement qua luồng xử lý chung hiện có.</summary>
    Private Sub chkReinforcement_Unchecked(sender As Object, e As RoutedEventArgs)
        Reinforcement_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của rdbHanger qua luồng xử lý chung hiện có.</summary>
    Private Sub rdbHanger_Checked(sender As Object, e As RoutedEventArgs)
        ReinforcementType_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của rdbStirrup qua luồng xử lý chung hiện có.</summary>
    Private Sub rdbStirrup_Checked(sender As Object, e As RoutedEventArgs)
        ReinforcementType_Changed(sender, e)
    End Sub
End Class
