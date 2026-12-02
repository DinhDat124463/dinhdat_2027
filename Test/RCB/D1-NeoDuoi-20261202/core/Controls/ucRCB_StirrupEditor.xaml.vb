Imports System.Globalization
Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Public Class ucRCB_StirrupEditor
    Private _beam As cSTR_RCB_INFO
    Private _isLoading As Boolean
    Private _selectedBeamIndex As Integer = -1
    Private _settings As New cSTR_RCB_StirrupSettings()

    Public Event ApplyRequested(change As cSTR_RCB_StirrupChange)
    Public Event ValidationFailed(messages As List(Of String))

    ''' <summary>
    ''' Khởi tạo giao diện thiết lập cốt đai, nạp danh sách kiểu phân bố và hình dạng từ thư viện chung rồi thiết lập trạng thái ban đầu khi chưa chọn mô hình.
    ''' </summary>
    Public Sub New()
        InitializeComponent()
        _isLoading = True
        cbbDistribution.ItemsSource = kcs_common.clsSYS_TYPE.Get_Beam_Stirrup_PhanBo_Type_List()
        cbbShape.ItemsSource = kcs_common.clsSYS_TYPE.Get_Beam_Stirrup_Shape_Type_List()
        cbbAdditionalShape.ItemsSource = kcs_common.clsSYS_TYPE.Get_Beam_Stirrup_Shape_Type_List()
        _isLoading = False
        BindBeam(Nothing)
    End Sub

    ''' <summary>
    ''' Liên kết control với mô hình dầm được truyền vào rồi nạp thiết lập cốt đai của nhịp đang được chọn trên bản vẽ.
    ''' </summary>
    Public Sub BindBeam(beam As cSTR_RCB_INFO)
        _beam = beam
        RefreshSelections()
    End Sub

    ''' <summary>
    ''' Thay tham chiếu mô hình dầm dùng khi đọc nhịp và tạo các yêu cầu sửa cốt đai tiếp theo.
    ''' </summary>
    Public Sub UpdateModelReference(beam As cSTR_RCB_INFO)
        _beam = beam
    End Sub

    ''' <summary>
    ''' Giới hạn chỉ số nhịp đang chọn theo mô hình mới, cập nhật phạm vi áp dụng và nạp thiết lập cốt đai của nhịp đó.
    ''' </summary>
    Public Sub RefreshSelections()
        _isLoading = True
        Dim beamCount As Integer = 0
        If _beam IsNot Nothing AndAlso _beam.List_Beam IsNot Nothing Then
            beamCount = _beam.List_Beam.Count
        End If
        If beamCount > 0 Then
            _selectedBeamIndex = Math.Max(0, Math.Min(_selectedBeamIndex, beamCount - 1))
        Else
            _selectedBeamIndex = -1
        End If
        _isLoading = False
        LoadSelectedBeam()
    End Sub

    ''' <summary>
    ''' Chuyển lựa chọn sang nhịp hợp lệ đang được chọn trên bản vẽ rồi nạp thiết lập cốt đai của nhịp đó.
    ''' </summary>
    Public Sub SelectBeam(index As Integer)
        If _beam IsNot Nothing AndAlso _beam.List_Beam IsNot Nothing AndAlso index >= 0 AndAlso index < _beam.List_Beam.Count Then
            _selectedBeamIndex = index
            LoadSelectedBeam()
        End If
    End Sub

    ''' <summary>
    ''' Đọc thiết lập cốt đai cho nhịp đang chọn và nhờ dịch vụ xây dựng vùng phân bố khi cốt đai được bật. Trả False cùng lỗi khi thiếu nhịp, thiết lập sai hoặc không dựng được vùng; khi hợp lệ, tạo yêu cầu gồm chỉ số nhịp, thiết lập và danh sách vùng.
    ''' </summary>
    Public Function TryGetChange(ByRef change As cSTR_RCB_StirrupChange, ByRef messages As List(Of String)) As Boolean
        change = Nothing
        messages = New List(Of String)()
        Dim span As cSTR_RCB_BEAM = GetSelectedBeam()
        If span Is Nothing Then
            messages.Add("Hãy chọn nhịp dầm cần thiết lập cốt đai.")
            Return False
        End If
        Dim settings As cSTR_RCB_StirrupSettings = Nothing
        If Not TryReadSettings(settings, messages) Then
            Return False
        End If
        Dim zones As New List(Of cSTR_RCB_Stirrup_Zone)()
        If Not clsRCB_StirrupLayout.TryBuildZones(_beam, _selectedBeamIndex, settings, zones, messages) Then
            Return False
        End If
        change = New cSTR_RCB_StirrupChange()
        change.BeamIndex = _selectedBeamIndex
        change.Settings = settings
        change.Zones = zones
        Return True
    End Function

    ''' <summary>
    ''' Cập nhật khả năng nhập các phần cốt đai theo lựa chọn hiện tại, xóa thông báo lỗi và thử phát yêu cầu áp dụng thiết lập ngoài quá trình nạp giao diện.
    ''' </summary>
    Private Sub Settings_Changed(sender As Object, e As EventArgs)
        If _isLoading Then
            Return
        End If
        UpdateEnabledState()
        txtValidationMessage.Text = ""
        ApplyCurrentSettings()
    End Sub

    ''' <summary>Xác nhận các khoảng cách cốt đai khi người dùng nhấn Enter.</summary>
    Private Sub Settings_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key <> Key.Enter Then
            Return
        End If
        e.Handled = True
        Settings_Changed(sender, e)
    End Sub

    ''' <summary>
    ''' Thử tạo yêu cầu sửa cốt đai từ giao diện rồi xóa thông báo lỗi và phát ApplyRequested khi hợp lệ. Dừng khi đang nạp hoặc dữ liệu chưa hợp lệ.
    ''' </summary>
    Private Sub ApplyCurrentSettings()
        If _isLoading Then
            Return
        End If
        Dim change As cSTR_RCB_StirrupChange = Nothing
        Dim messages As List(Of String) = Nothing
        If Not TryGetChange(change, messages) Then
            RaiseEvent ValidationFailed(messages)
            Return
        End If
        txtValidationMessage.Text = ""
        RaiseEvent ApplyRequested(change)
    End Sub

#Region "Helper"
    ''' <summary>
    ''' Sao chép thiết lập cốt đai của nhịp đang chọn hoặc suy ra thiết lập từ nhịp và vùng đai hiện có, rồi nạp vào các trường giao diện. Đưa bản thiết lập đang sửa về chế độ phân bố tự động, cập nhật trạng thái bật các trường và xóa thông báo lỗi.
    ''' </summary>
    Private Sub LoadSelectedBeam()
        _isLoading = True
        Dim span As cSTR_RCB_BEAM = GetSelectedBeam()
        If span Is Nothing Then
            _settings = New cSTR_RCB_StirrupSettings()
        ElseIf span.StirrupSettings IsNot Nothing Then
            If span.StirrupSettings.UseCustomZones Then
                _settings = clsRCB_StirrupLayout.InferSettings(span)
            Else
                _settings = clsRCB_StirrupLayout.CopySettings(span.StirrupSettings)
            End If
        Else
            _settings = clsRCB_StirrupLayout.InferSettings(span)
        End If
        _settings.Enabled = True
        _settings.UseCustomZones = False
        cbbDistribution.SelectedItem = kcs_common.clsSYS_TYPE.Return_Beam_Stirrup_PhanBo_Type_Text_by_ID(_settings.Distribution)
        cbbDiameter.ItemsSource = GetDiameterChoices(_settings.Fi)
        cbbDiameter.SelectedItem = _settings.Fi
        cbbShape.SelectedItem = kcs_common.clsSYS_TYPE.Return_Beam_Stirrup_Shape_Type_Text_by_ID(_settings.Shape)
        txtSpacingSupport.Text = _settings.SpacingSupport.ToString(CultureInfo.InvariantCulture)
        txtSpacingMiddle.Text = _settings.SpacingMiddle.ToString(CultureInfo.InvariantCulture)
        chkAdditional.IsChecked = _settings.HasAdditional
        chkAdditionalLikeMain.IsChecked = _settings.AdditionalLikeMain
        cbbAdditionalDiameter.ItemsSource = GetDiameterChoices(_settings.AdditionalFi)
        cbbAdditionalDiameter.SelectedItem = _settings.AdditionalFi
        cbbAdditionalShape.SelectedItem = kcs_common.clsSYS_TYPE.Return_Beam_Stirrup_Shape_Type_Text_by_ID(_settings.AdditionalShape)
        txtAdditionalSpacing.Text = _settings.AdditionalSpacing.ToString(CultureInfo.InvariantCulture)
        _isLoading = False
        UpdateEnabledState()
        txtValidationMessage.Text = ""
    End Sub

    ''' <summary>
    ''' Bật các nhóm nhập khi có nhịp hợp lệ; chỉ cho nhập bước đai bổ sung riêng khi không dùng cùng bước đai chính, và cho nhập A2 khi chọn phân bố 1/4.
    ''' </summary>
    Private Sub UpdateEnabledState()
        Dim enabled As Boolean = GetSelectedBeam() IsNot Nothing
        grdStirrupEditor.IsEnabled = enabled
        grdAutoSettings.IsEnabled = enabled
        chkAdditional.IsEnabled = enabled
        grdAdditionalStirrup.IsEnabled = enabled AndAlso chkAdditional.IsChecked = True
        txtAdditionalSpacing.IsEnabled = enabled AndAlso chkAdditional.IsChecked = True AndAlso chkAdditionalLikeMain.IsChecked <> True
        txtSpacingMiddle.IsEnabled = enabled AndAlso cbbDistribution.SelectedItem IsNot Nothing AndAlso CStr(cbbDistribution.SelectedItem) = kcs_common.clsSYS_TYPE.Return_Beam_Stirrup_PhanBo_Type_Text_by_ID(ENUM_Beam_Stirrup_PhanBo_Type.PhanBo_14)
    End Sub

    ''' <summary>
    ''' Tạo bản sao thiết lập, luôn bật cốt đai và chuyển bản sửa về phân bố tự động. Kiểm tra kiểu phân bố, đường kính, hình dạng và các bước đai nguyên dương cần thiết; thêm lỗi vào messages và trả kết quả kiểm tra.
    ''' </summary>
    Private Function TryReadSettings(ByRef settings As cSTR_RCB_StirrupSettings, messages As List(Of String)) As Boolean
        settings = clsRCB_StirrupLayout.CopySettings(_settings)
        settings.Enabled = True
        settings.UseCustomZones = False
        If cbbDistribution.SelectedItem Is Nothing Then
            messages.Add("Hãy chọn kiểu phân bố cốt đai.")
        Else
            settings.Distribution = kcs_common.clsSYS_TYPE.Return_Beam_Stirrup_PhanBo_Type_ID_by_Text(CStr(cbbDistribution.SelectedItem))
        End If
        If cbbDiameter.SelectedItem Is Nothing Then
            messages.Add("Hãy chọn đường kính đai chính.")
        Else
            settings.Fi = CInt(cbbDiameter.SelectedItem)
        End If
        If cbbShape.SelectedItem Is Nothing Then
            messages.Add("Hãy chọn kiểu đai chính.")
        Else
            settings.Shape = kcs_common.clsSYS_TYPE.Return_Beam_Stirrup_Shape_Type_ID_by_Text(CStr(cbbShape.SelectedItem))
        End If
        If Not TryReadPositiveInteger(txtSpacingSupport.Text, settings.SpacingSupport) Then
            messages.Add("A1 của đai chính phải là số nguyên lớn hơn 0.")
        End If
        If settings.Distribution = ENUM_Beam_Stirrup_PhanBo_Type.PhanBo_14 Then
            If Not TryReadPositiveInteger(txtSpacingMiddle.Text, settings.SpacingMiddle) Then
                messages.Add("A2 của đai chính phải là số nguyên lớn hơn 0.")
            End If
        End If
        settings.HasAdditional = chkAdditional.IsChecked = True
        settings.AdditionalLikeMain = chkAdditionalLikeMain.IsChecked = True
        If settings.HasAdditional Then
            If cbbAdditionalDiameter.SelectedItem Is Nothing Then
                messages.Add("Hãy chọn đường kính đai bổ sung.")
            Else
                settings.AdditionalFi = CInt(cbbAdditionalDiameter.SelectedItem)
            End If
            If cbbAdditionalShape.SelectedItem Is Nothing Then
                messages.Add("Hãy chọn kiểu đai bổ sung.")
            Else
                settings.AdditionalShape = kcs_common.clsSYS_TYPE.Return_Beam_Stirrup_Shape_Type_ID_by_Text(CStr(cbbAdditionalShape.SelectedItem))
            End If
            If Not settings.AdditionalLikeMain AndAlso Not TryReadPositiveInteger(txtAdditionalSpacing.Text, settings.AdditionalSpacing) Then
                messages.Add("A của đai bổ sung phải là số nguyên lớn hơn 0.")
            End If
        End If
        Return messages.Count = 0
    End Function

    ''' <summary>
    ''' Trả nhịp theo chỉ số đang chọn trong mô hình liên kết; trả Nothing khi thiếu mô hình, thiếu danh sách nhịp hoặc chỉ số vượt phạm vi.
    ''' </summary>
    Private Function GetSelectedBeam() As cSTR_RCB_BEAM
        Dim index As Integer = _selectedBeamIndex
        If _beam Is Nothing OrElse _beam.List_Beam Is Nothing OrElse index < 0 OrElse index >= _beam.List_Beam.Count Then
            Return Nothing
        End If
        Return _beam.List_Beam(index)
    End Function

    ''' <summary>
    ''' Lấy các đường kính dương trong cấu hình chung, loại giá trị trùng, bổ sung đường kính hiện tại nếu cần và trả danh sách tăng dần để giữ lựa chọn hiện có.
    ''' </summary>
    Private Function GetDiameterChoices(current As Integer) As List(Of Integer)
        Dim diameters As List(Of Integer) = kcs_common.KCS_Config_Object.Get_Fi_List().Where(Function(value) value > 0).Distinct().ToList()
        If current > 0 AndAlso Not diameters.Contains(current) Then
            diameters.Add(current)
        End If
        Return diameters.OrderBy(Function(value) value).ToList()
    End Function

    ''' <summary>
    ''' Bỏ khoảng trắng đầu cuối rồi thử đọc số nguyên bằng InvariantCulture; chỉ trả True khi đọc được giá trị lớn hơn 0 và trả giá trị qua tham số đầu ra.
    ''' </summary>
    Private Function TryReadPositiveInteger(text As String, ByRef value As Integer) As Boolean
        Return Integer.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, value) AndAlso value > 0
    End Function

#End Region
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbAdditionalDiameter qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbAdditionalDiameter_SelectionChanged(sender As Object, e As EventArgs)
        Settings_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbAdditionalShape qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbAdditionalShape_SelectionChanged(sender As Object, e As EventArgs)
        Settings_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbDiameter qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbDiameter_SelectionChanged(sender As Object, e As EventArgs)
        Settings_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbDistribution qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbDistribution_SelectionChanged(sender As Object, e As EventArgs)
        Settings_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbShape qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbShape_SelectionChanged(sender As Object, e As EventArgs)
        Settings_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkAdditionalLikeMain qua luồng xử lý chung hiện có.</summary>
    Private Sub chkAdditionalLikeMain_Checked(sender As Object, e As EventArgs)
        Settings_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkAdditionalLikeMain qua luồng xử lý chung hiện có.</summary>
    Private Sub chkAdditionalLikeMain_Unchecked(sender As Object, e As EventArgs)
        Settings_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkAdditional qua luồng xử lý chung hiện có.</summary>
    Private Sub chkAdditional_Checked(sender As Object, e As EventArgs)
        Settings_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkAdditional qua luồng xử lý chung hiện có.</summary>
    Private Sub chkAdditional_Unchecked(sender As Object, e As EventArgs)
        Settings_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtAdditionalSpacing qua luồng xử lý chung hiện có.</summary>
    Private Sub txtAdditionalSpacing_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        Settings_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtSpacingMiddle qua luồng xử lý chung hiện có.</summary>
    Private Sub txtSpacingMiddle_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        Settings_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtSpacingSupport qua luồng xử lý chung hiện có.</summary>
    Private Sub txtSpacingSupport_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        Settings_PreviewKeyDown(sender, e)
    End Sub
End Class
