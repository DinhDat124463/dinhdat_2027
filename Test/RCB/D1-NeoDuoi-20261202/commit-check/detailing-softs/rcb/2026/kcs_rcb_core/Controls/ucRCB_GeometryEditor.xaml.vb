Imports System.Globalization
Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Public Class ucRCB_GeometryEditor
    Private _beam As cSTR_RCB_INFO
    Private _isLoading As Boolean
    Private _profileBeam As cSTR_RCB_BEAM
    Private _profileEditor As ucRCB_NhanThep
    Private _selectedTarget As Nullable(Of ENUM_RCB_GeometryTarget)
    Private _selectedBeamIndex As Integer = -1
    ''' <summary>Tooltip gốc khai báo trong XAML của nút căn mép trái, dùng để khôi phục khi gối đầu nhịp căn mép được.</summary>
    Private _beamAlignLeftToolTip As Object
    ''' <summary>Tooltip gốc khai báo trong XAML của nút căn mép phải, dùng để khôi phục khi gối đầu nhịp căn mép được.</summary>
    Private _beamAlignRightToolTip As Object

    Public Event ApplyRequested(change As cSTR_RCB_GeometryChange)
    Public Event ValidationFailed(messages As List(Of String))
    Public Event TargetSelectionChanged(target As ENUM_RCB_GeometryTarget, index As Integer)
    Public Event BeamTypeApplyRequested(index As Integer, beamType As ENUM_TYPE_NHANTHEP)
    Public Event SpanLengthApplyRequested(index As Integer, length As Decimal)

    Public ReadOnly Property SelectedTarget As Nullable(Of ENUM_RCB_GeometryTarget)
        Get
            Return _selectedTarget
        End Get
    End Property

    Public ReadOnly Property SelectedIndex As Integer
        Get
            If Not _selectedTarget.HasValue Then
                Return -1
            End If
            If _selectedTarget.Value = ENUM_RCB_GeometryTarget.Support Then
                Return cbbSupport.SelectedIndex
            End If
            Return _selectedBeamIndex
        End Get
    End Property

    ''' <summary>
    ''' Khởi tạo giao diện sửa hình học, nạp danh sách kiểu nhấn dầm và thiết lập trạng thái ban đầu khi chưa liên kết mô hình.
    ''' </summary>
    Public Sub New()
        InitializeComponent()
        InitializeBeamTypes()
        BindBeam(Nothing)
        Update_Axis_Shortcuts()
    End Sub

    ''' <summary>
    ''' Liên kết control với mô hình dầm được truyền vào và nạp lại danh sách gối, nhịp cùng phần chỉnh sửa đang được chọn.
    ''' </summary>
    Public Sub BindBeam(beam As cSTR_RCB_INFO)
        _beam = beam
        RefreshSelections()
    End Sub

    ''' <summary>
    ''' Thay tham chiếu mô hình dầm đang dùng cho các lần đọc và tạo yêu cầu sửa hình học tiếp theo.
    ''' </summary>
    Public Sub UpdateModelReference(beam As cSTR_RCB_INFO)
        _beam = beam
        Dim supportCount As Integer = If(beam Is Nothing OrElse beam.List_Support Is Nothing, 0, beam.List_Support.Count)
        Dim spanCount As Integer = If(beam Is Nothing OrElse beam.List_Beam Is Nothing, 0, beam.List_Beam.Count)
        If cbbSupport.Items.Count <> supportCount OrElse _selectedBeamIndex >= spanCount Then
            RefreshSelections()
        End If
    End Sub

    ''' <summary>
    ''' Tạo lại danh sách gối và nhịp kèm nhãn trục từ mô hình, giới hạn các chỉ số chọn theo dữ liệu mới và cập nhật khả năng chỉnh sửa. Khôi phục loại đối tượng đang chọn, nạp lại các trường của đối tượng đó và xóa thông báo lỗi.
    ''' </summary>
    Public Sub RefreshSelections()
        Dim selectedTarget As Nullable(Of ENUM_RCB_GeometryTarget) = _selectedTarget
        Dim supportIndex As Integer = cbbSupport.SelectedIndex
        Dim beamIndex As Integer = _selectedBeamIndex
        Dim supports As New List(Of String)()
        Dim spanCount As Integer = 0
        If _beam IsNot Nothing Then
            If _beam.List_Support IsNot Nothing Then
                For index As Integer = 0 To _beam.List_Support.Count - 1
                    supports.Add("Gối " & (index + 1).ToString(CultureInfo.InvariantCulture) & " · Trục " & GetAxisLabel(index))
                Next
            End If
            If _beam.List_Beam IsNot Nothing Then
                spanCount = _beam.List_Beam.Count
            End If
        End If
        Dim previousLoading As Boolean = _isLoading
        _isLoading = True
        Try
            cbbSupport.ItemsSource = supports
            If supports.Count > 0 Then
                cbbSupport.SelectedIndex = Math.Max(0, Math.Min(supportIndex, supports.Count - 1))
            Else
                cbbSupport.SelectedIndex = -1
            End If
            If spanCount > 0 Then
                _selectedBeamIndex = Math.Max(0, Math.Min(beamIndex, spanCount - 1))
            Else
                _selectedBeamIndex = -1
            End If
            grpSupport.IsEnabled = supports.Count > 0
            grpBeam.IsEnabled = spanCount > 0
        Finally
            _isLoading = previousLoading
        End Try
        txtValidationMessage.Text = ""
        If Not selectedTarget.HasValue Then
            ClearTarget()
        ElseIf selectedTarget.Value = ENUM_RCB_GeometryTarget.Support Then
            ShowSupport(cbbSupport.SelectedIndex)
        Else
            ShowBeam(_selectedBeamIndex)
        End If
    End Sub

    ''' <summary>
    ''' Chọn và nạp gối theo chỉ số, gỡ phần sửa chi tiết nhấn và hiển thị nhóm trường gối. Xóa đối tượng chọn nếu chỉ số nằm ngoài danh sách.
    ''' </summary>
    Public Sub ShowSupport(index As Integer)
        If index < 0 OrElse index >= cbbSupport.Items.Count Then
            ClearTarget()
            Return
        End If
        _selectedTarget = ENUM_RCB_GeometryTarget.Support
        txtValidationMessage.Text = ""
        Dim previousLoading As Boolean = _isLoading
        _isLoading = True
        Try
            cbbSupport.SelectedIndex = index
            LoadSupport()
            _profileBeam = Nothing
            CreateProfileEditor()
        Finally
            _isLoading = previousLoading
        End Try
        grpSupport.Visibility = Visibility.Visible
        grpBeam.Visibility = Visibility.Collapsed
    End Sub

    ''' <summary>
    ''' Chọn và nạp nhịp theo chỉ số, bao gồm bản sao chi tiết nhấn, rồi hiển thị nhóm trường nhịp. Xóa đối tượng chọn nếu chỉ số nằm ngoài danh sách.
    ''' </summary>
    Public Sub ShowBeam(index As Integer)
        If _beam Is Nothing OrElse _beam.List_Beam Is Nothing OrElse index < 0 OrElse index >= _beam.List_Beam.Count Then
            ClearTarget()
            Return
        End If
        _selectedTarget = ENUM_RCB_GeometryTarget.Beam
        txtValidationMessage.Text = ""
        Dim previousLoading As Boolean = _isLoading
        _isLoading = True
        Try
            _selectedBeamIndex = index
            LoadBeam()
        Finally
            _isLoading = previousLoading
        End Try
        grpSupport.Visibility = Visibility.Collapsed
        grpBeam.Visibility = Visibility.Visible
    End Sub

    ''' <summary>
    ''' Xóa đối tượng hình học đang chọn, thu gọn hai nhóm chỉnh sửa, gỡ bản sao và control chi tiết nhấn, đồng thời xóa thông báo lỗi.
    ''' </summary>
    Public Sub ClearTarget()
        _selectedTarget = Nothing
        _selectedBeamIndex = -1
        grpSupport.Visibility = Visibility.Collapsed
        grpBeam.Visibility = Visibility.Collapsed
        _profileBeam = Nothing
        CreateProfileEditor()
        txtValidationMessage.Text = ""
    End Sub

    ''' <summary>
    ''' Hiển thị phần chỉnh sửa gối khi chỉ số yêu cầu thuộc danh sách gối hiện có.
    ''' </summary>
    Public Sub SelectSupport(index As Integer)
        If index >= 0 AndAlso index < cbbSupport.Items.Count Then
            ShowSupport(index)
        End If
    End Sub

    ''' <summary>
    ''' Hiển thị phần chỉnh sửa nhịp khi chỉ số yêu cầu thuộc danh sách nhịp hiện có.
    ''' </summary>
    Public Sub SelectBeam(index As Integer)
        If _beam IsNot Nothing AndAlso _beam.List_Beam IsNot Nothing AndAlso index >= 0 AndAlso index < _beam.List_Beam.Count Then
            ShowBeam(index)
        End If
    End Sub

    ''' <summary>
    ''' Kiểm tra gối đang chọn, kích thước B và H dương, Dx nằm trong khoảng -B đến B, chênh cao là số hợp lệ và loại gối đã chọn. Trả False cùng danh sách lỗi khi thiếu hoặc sai dữ liệu; khi hợp lệ, tạo yêu cầu sửa gối với tiết diện mới và chỉ số lựa chọn.
    ''' </summary>
    Public Function TryGetSupportChange(ByRef change As cSTR_RCB_GeometryChange, ByRef messages As List(Of String)) As Boolean
        change = Nothing
        messages = New List(Of String)()
        Dim support As cSTR_RCB_SUPPORT = GetSelectedSupport()
        If support Is Nothing OrElse support.section Is Nothing Then
            messages.Add("Hãy chọn một gối có dữ liệu tiết diện.")
            Return False
        End If
        Dim width As Decimal
        Dim height As Decimal
        Dim axisOffset As Decimal
        Dim levelOffset As Decimal
        If Not TryReadDecimal(txtSupportB, width) OrElse width <= 0 Then
            messages.Add("B của gối phải là số lớn hơn 0.")
        End If
        If Not TryReadDecimal(txtSupportDx, axisOffset) Then
            messages.Add("Dx của gối phải là một số hợp lệ.")
        ElseIf axisOffset < -width OrElse axisOffset > width Then
            messages.Add("Dx của gối phải nằm trong khoảng từ -B đến B.")
        End If
        Dim supportType As ENUM_BeamSupportType
        If cbbSupportType.SelectedItem Is Nothing Then
            If (support.type = ENUM_BeamSupportType.CONSOLE OrElse support.type = ENUM_BeamSupportType.FREE OrElse support.type = ENUM_BeamSupportType.END_BEARING) AndAlso Not clsFunc_RCB.Can_Use_End_Only_Support(_beam, cbbSupport.SelectedIndex) Then
                messages.Add("Gối giữa đang có loại công xôn hoặc đầu tự do không hợp lệ. Hãy chọn loại gối khác.")
            Else
                messages.Add("Hãy chọn loại gối.")
            End If
        Else
            supportType = CType(cbbSupportType.SelectedItem, KeyValuePair(Of ENUM_BeamSupportType, String)).Key
            If (supportType = ENUM_BeamSupportType.CONSOLE OrElse supportType = ENUM_BeamSupportType.FREE OrElse supportType = ENUM_BeamSupportType.END_BEARING) AndAlso Not clsFunc_RCB.Can_Use_End_Only_Support(_beam, cbbSupport.SelectedIndex) Then
                messages.Add("Công xôn và đầu tự do chỉ được chọn cho gối đầu hoặc cuối toàn tuyến dầm.")
            ElseIf supportType = ENUM_BeamSupportType.CONSOLE Then
                If Not clsFunc_RCB.Try_Get_Console_Height(_beam, cbbSupport.SelectedIndex, height) Then
                    messages.Add("Nhịp tiếp giáp console phải có H lớn hơn 0.")
                End If
            ElseIf supportType = ENUM_BeamSupportType.BEAM Then
                If Not clsFunc_RCB.Try_Get_Adjacent_Span_Height(_beam, cbbSupport.SelectedIndex, height) Then
                    messages.Add("Các nhịp tiếp giáp dầm đỡ phải có H lớn hơn 0.")
                End If
            ElseIf Not TryReadDecimal(txtSupportH, height) OrElse height <= 0D Then
                messages.Add("H của gối phải là số lớn hơn 0.")
            End If
        End If
        If Not TryReadDecimal(txtSupportDy, levelOffset) Then
            messages.Add("Chênh cao gối phải là một số hợp lệ.")
        End If
        If messages.Count > 0 Then
            Return False
        End If
        Dim section As New cSTR_RCB_Section_Info()
        section.B = width
        section.H = height
        section.Dx = axisOffset
        section.Dy = levelOffset
        change = New cSTR_RCB_GeometryChange()
        change.Target = ENUM_RCB_GeometryTarget.Support
        change.Index = cbbSupport.SelectedIndex
        change.Section = section
        change.SupportType = supportType
        Return True
    End Function

    ''' <summary>
    ''' Kiểm tra kích thước, Dx, cao độ và chi tiết nhấn của nhịp đang chọn; tạo yêu cầu sửa hình học khi dữ liệu hợp lệ.
    ''' </summary>
    Public Function TryGetBeamChange(ByRef change As cSTR_RCB_GeometryChange, ByRef msg_error As List(Of String)) As Boolean
        change = Nothing
        msg_error = New List(Of String)()
        msg_error.Clear()
        Dim span As cSTR_RCB_BEAM = GetSelectedBeam()
        If span Is Nothing OrElse span.Section Is Nothing Then
            msg_error.Add("Hãy chọn một nhịp có dữ liệu tiết diện.")
            Return False
        End If
        Dim width As Decimal
        Dim height As Decimal
        Dim axisOffset As Decimal
        Dim beamLevel As Decimal
        If Not TryReadDecimal(txtBeamB, width) OrElse width <= 0 Then
            msg_error.Add("B của dầm phải là số lớn hơn 0.")
        End If
        If Not TryReadDecimal(txtBeamH, height) OrElse height <= 0 Then
            msg_error.Add("H của dầm phải là số lớn hơn 0.")
        End If
        If Not TryReadDecimal(txtBeamDx, axisOffset) Then
            msg_error.Add("Dx của nhịp phải là một số hợp lệ.")
        End If
        If Not TryReadDecimal(txtBeamDy, beamLevel) Then
            msg_error.Add("Cao độ tương đối của dầm phải là một số hợp lệ.")
        End If
        If cbbBeamType.SelectedValue Is Nothing Then
            msg_error.Add("Hãy chọn loại dầm.")
        End If
        If _profileEditor IsNot Nothing Then
            Dim profileMessages As List(Of String) = Nothing
            If Not _profileEditor.TryUpdateProfiles(profileMessages) Then
                msg_error.AddRange(profileMessages)
            End If
        Else
            msg_error.Add("Không tải được chi tiết nhấn của nhịp dầm đang chọn.")
        End If
        If msg_error.Count > 0 Then
            Return False
        End If
        Dim section As New cSTR_RCB_Section_Info()
        section.B = width
        section.H = height
        section.Dx = axisOffset
        section.Dy = span.Section.Dy
        change = New cSTR_RCB_GeometryChange()
        change.Target = ENUM_RCB_GeometryTarget.Beam
        change.Index = _selectedBeamIndex
        change.Section = section
        change.StartLevel = beamLevel
        change.EndLevel = beamLevel
        change.BeamType = _profileBeam.Type_Beam
        If _profileBeam IsNot Nothing Then
            change.Profiles = CopyProfiles(_profileBeam.List_Profile)
            change.HasRetainedProfiles = _profileBeam.HasRetainedProfiles
        End If
        Return True
    End Function

    ''' <summary>
    ''' Nạp gối vừa được chọn ngoài quá trình nạp giao diện và phát TargetSelectionChanged nếu đã chọn được đối tượng hợp lệ.
    ''' </summary>
    Private Sub cbbSupport_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
        If _isLoading Then
            Return
        End If
        Dim index As Integer = cbbSupport.SelectedIndex
        ShowSupport(index)
        If _selectedTarget.HasValue Then
            RaiseEvent TargetSelectionChanged(ENUM_RCB_GeometryTarget.Support, index)
        End If
    End Sub

    ''' <summary>
    ''' Bật ô chênh cao cho gối dầm hoặc công xôn, hiển thị H tự động theo nhịp tiếp giáp và kiểm tra vị trí trước khi áp dụng.
    ''' </summary>
    Private Sub cbbSupportType_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
        lblSupportH.Text = "H (mm)"
        If cbbSupportType.SelectedItem Is Nothing Then
            txtSupportDy.IsEnabled = False
            txtSupportH.IsReadOnly = False
            If supportDiagram IsNot Nothing Then supportDiagram.Visibility = Visibility.Collapsed
            Return
        End If
        Dim choice As KeyValuePair(Of ENUM_BeamSupportType, String) = CType(cbbSupportType.SelectedItem, KeyValuePair(Of ENUM_BeamSupportType, String))
        Dim supportType As ENUM_BeamSupportType = choice.Key
        If Not _isLoading AndAlso (supportType = ENUM_BeamSupportType.CONSOLE OrElse supportType = ENUM_BeamSupportType.FREE OrElse supportType = ENUM_BeamSupportType.END_BEARING) AndAlso Not clsFunc_RCB.Can_Use_End_Only_Support(_beam, cbbSupport.SelectedIndex) Then
            cbbSupportType.SelectedIndex = -1
            txtValidationMessage.Text = "Công xôn và đầu tự do chỉ được chọn cho gối đầu hoặc cuối toàn tuyến dầm."
            RaiseEvent ValidationFailed(New List(Of String) From {txtValidationMessage.Text})
            Return
        End If
        Show_Support_Diagram(supportType)
        txtSupportDy.IsEnabled = supportType = ENUM_BeamSupportType.BEAM OrElse supportType = ENUM_BeamSupportType.CONSOLE
        txtSupportH.IsReadOnly = supportType = ENUM_BeamSupportType.CONSOLE OrElse supportType = ENUM_BeamSupportType.BEAM
        If supportType = ENUM_BeamSupportType.COLUMN OrElse supportType = ENUM_BeamSupportType.COLUMN_TOP OrElse supportType = ENUM_BeamSupportType.CONCRETE_SUPPORT Then
            lblSupportH.Text = "H mặt bằng (mm)"
            txtSupportH.ToolTip = "Kích thước gối vuông góc tuyến dầm trên mặt bằng joint, đơn vị mm."
        ElseIf supportType = ENUM_BeamSupportType.BEAM Then
            txtSupportH.ToolTip = "H tự lấy bằng chiều cao lớn nhất của các nhịp tiếp giáp gối."
        ElseIf supportType = ENUM_BeamSupportType.CONSOLE Then
            txtSupportH.ToolTip = "H tự lấy bằng chiều cao nhịp tiếp giáp console."
        Else
            txtSupportH.ToolTip = "Kích thước H của tiết diện gối"
        End If
        If Not _isLoading AndAlso txtSupportH.IsReadOnly Then
            Show_Automatic_Support_Height()
        End If
        ApplyCurrentGeometry()
    End Sub

    ''' <summary>Hiện sơ đồ mặt đứng theo loại gối và phía của nhịp tiếp giáp.</summary>
    Private Sub Show_Support_Diagram(supportType As ENUM_BeamSupportType)
        Const beamLeft As Double = 20
        Const beamRight As Double = 200
        Const beamTop As Double = 30
        Const beamHeight As Double = 22
        Const columnTop As Double = 11
        Const columnBottom As Double = 71
        Dim supportIndex As Integer = cbbSupport.SelectedIndex
        Dim atEnd As Boolean = clsFunc_RCB.Can_Use_End_Only_Support(_beam, supportIndex)
        Dim supportWidth As Double = 32
        If supportType = ENUM_BeamSupportType.WALL Then supportWidth = 54
        Dim axisX As Double = 110
        If atEnd Then axisX = beamRight - supportWidth / 2
        Dim supportLeft As Double = axisX - supportWidth / 2
        Dim beam As New RectangleGeometry(New Rect(beamLeft, beamTop, beamRight - beamLeft, beamHeight))
        Dim support As Geometry = Geometry.Empty
        Dim hatch As Geometry = Geometry.Empty
        Select Case supportType
            Case ENUM_BeamSupportType.COLUMN, ENUM_BeamSupportType.WALL, ENUM_BeamSupportType.CONCRETE_SUPPORT
                support = New RectangleGeometry(New Rect(supportLeft, columnTop, supportWidth, columnBottom - columnTop))
                If supportType = ENUM_BeamSupportType.CONCRETE_SUPPORT Then
                    Dim hatchLines As New GeometryGroup()
                    For y As Double = columnTop + 12 To columnBottom - 4 Step 12
                        hatchLines.Children.Add(New LineGeometry(New Point(supportLeft + 3, y), New Point(supportLeft + supportWidth - 3, y - 7)))
                    Next
                    hatch = hatchLines
                End If
            Case ENUM_BeamSupportType.COLUMN_TOP
                support = New RectangleGeometry(New Rect(supportLeft, beamTop, supportWidth, columnBottom - beamTop))
            Case ENUM_BeamSupportType.BEAM, ENUM_BeamSupportType.CONSOLE
                support = New RectangleGeometry(New Rect(supportLeft, beamTop, supportWidth, beamHeight))
                If atEnd Then beam.Rect = New Rect(beamLeft, beamTop, supportLeft - beamLeft, beamHeight)
            Case ENUM_BeamSupportType.END_BEARING
                Dim beamBottom As Double = beamTop + beamHeight
                support = New RectangleGeometry(New Rect(supportLeft, beamBottom, supportWidth, columnBottom - beamBottom))
            Case ENUM_BeamSupportType.FREE
                axisX = beamRight
            Case ENUM_BeamSupportType.NONE
                ' Dầm nối liên tục chỉ có thân dầm.
            Case Else
                supportDiagram.Visibility = Visibility.Collapsed
                Return
        End Select

        supportDiagramBeam.Data = beam
        supportDiagramBody.Data = support
        supportDiagramHatch.Data = hatch
        supportDiagramAxis.Data = Geometry.Empty
        If supportType <> ENUM_BeamSupportType.NONE Then
            supportDiagramAxis.Data = New LineGeometry(New Point(axisX, 5), New Point(axisX, 77))
        End If
        supportDiagramDirection.ScaleX = 1
        If atEnd AndAlso supportIndex = 0 Then supportDiagramDirection.ScaleX = -1
        supportDiagram.Visibility = Visibility.Visible
    End Sub

    ''' <summary>
    ''' Gán kiểu nhấn mới vào bản sao nhịp đang sửa, tạo lại control chi tiết nhấn và thử áp dụng hình học. Bỏ qua khi đang nạp, thiếu dữ liệu hoặc kiểu nhấn vẫn như hiện tại.
    ''' </summary>
    Private Sub cbbBeamType_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
        If _isLoading OrElse _profileBeam Is Nothing OrElse cbbBeamType.SelectedItem Is Nothing Then
            Return
        End If
        Dim choice As KeyValuePair(Of ENUM_TYPE_NHANTHEP, String) = CType(cbbBeamType.SelectedItem, KeyValuePair(Of ENUM_TYPE_NHANTHEP, String))
        Dim beamType As ENUM_TYPE_NHANTHEP = choice.Key
        If _profileBeam.Type_Beam = beamType Then
            Return
        End If
        _profileBeam.Set_Beam_Type(beamType, CreateProfileEditor_Ex_Get_Profile_Length())
        CreateProfileEditor()
        txtValidationMessage.Text = ""
        ApplyCurrentGeometry()
    End Sub

    ''' <summary>
    ''' Đồng bộ lựa chọn kiểu nhấn từ bản sao nhịp sau khi control chi tiết nhấn thay đổi, xóa thông báo lỗi và thử phát yêu cầu sửa hình học.
    ''' </summary>
    Private Sub _profileEditor_Value_Changed()
        If _profileBeam Is Nothing Then
            Return
        End If
        Dim previousLoading As Boolean = _isLoading
        _isLoading = True
        Try
            cbbBeamType.SelectedValue = _profileBeam.Type_Beam
        Finally
            _isLoading = previousLoading
        End Try
        txtValidationMessage.Text = ""
        ApplyCurrentGeometry()
    End Sub

    ''' <summary>
    ''' Hiển thị danh sách lỗi do control chi tiết nhấn trả về và chuyển tiếp qua sự kiện ValidationFailed.
    ''' </summary>
    Private Sub _profileEditor_ValidationFailed(messages As List(Of String))
        ShowValidation(messages)
    End Sub

    ''' <summary>
    ''' Đặt nhanh trục trùng mép trái Dx=0, giữa Dx=B/2 hoặc mép phải Dx=B; kiểm tra B dương rồi áp dụng qua luồng sửa hình học hiện có.
    ''' </summary>
    Private Sub Set_Axis_Click(sender As Object, e As RoutedEventArgs)
        Dim width As Decimal
        If Not TryReadDecimal(txtSupportB, width) OrElse width <= 0 Then
            ShowValidation(New List(Of String) From {"B của gối phải là số lớn hơn 0 trước khi đặt nhanh trục."})
            Return
        End If
        Dim axisOffset As Decimal
        Dim button As Button = TryCast(sender, Button)
        If button Is Nothing Then Return
        Select Case CStr(button.Tag)
            Case "Left"
                axisOffset = 0D
            Case "Right"
                axisOffset = width
            Case Else
                axisOffset = width / 2
        End Select
        txtSupportDx.Text = FormatNumber(axisOffset)
        txtValidationMessage.Text = ""
        ApplyCurrentGeometry()
    End Sub

    ''' <summary>Nhận Dx căn theo gối đầu nhịp rồi gửi qua luồng sửa riêng nhịp đang chọn, giữ cơ chế kiểm tra và nhận mô hình hiện có.</summary>
    Private Sub Set_Beam_Alignment(alignment As HorizontalAlignment)
        Dim msg_error As New List(Of String)()
        msg_error.Clear()
        Dim width As Decimal
        If Not TryReadDecimal(txtBeamB, width) OrElse width <= 0D Then
            msg_error.Add("B của dầm phải là số lớn hơn 0 trước khi căn theo gối đầu.")
            ShowValidation(msg_error)
            Return
        End If
        Dim axisOffset As Decimal
        If Not clsRCB_EditService.Try_Get_Beam_Alignment_Dx(_beam, _selectedBeamIndex, width, alignment, axisOffset, msg_error) Then
            ShowValidation(msg_error)
            Return
        End If
        txtBeamDx.Text = FormatNumber(axisOffset)
        txtValidationMessage.Text = ""
        ApplyCurrentGeometry(spanAxisRequested:=True)
    End Sub

    ''' <summary>Khóa hai nút căn mép ← / → khi gối đầu nhịp đang chọn không có mép ngang mặt bằng và đổi tooltip sang lý do; nút Giữa giữ nguyên, không sửa model.</summary>
    Private Sub Update_Beam_Align_Buttons()
        If btnBeamAlignLeft Is Nothing OrElse btnBeamAlignRight Is Nothing Then Return
        If _beamAlignLeftToolTip Is Nothing Then
            _beamAlignLeftToolTip = btnBeamAlignLeft.ToolTip
            _beamAlignRightToolTip = btnBeamAlignRight.ToolTip
        End If
        Dim msg_error As New List(Of String)()
        msg_error.Clear()
        Dim canAlign As Boolean = clsRCB_EditService.Can_Align_Beam_To_Support_Edge(_beam, _selectedBeamIndex, msg_error)
        btnBeamAlignLeft.IsEnabled = canAlign
        btnBeamAlignRight.IsEnabled = canAlign
        If canAlign Then
            btnBeamAlignLeft.ToolTip = _beamAlignLeftToolTip
            btnBeamAlignRight.ToolTip = _beamAlignRightToolTip
        Else
            Dim reason As String = String.Join(Environment.NewLine, msg_error)
            btnBeamAlignLeft.ToolTip = reason
            btnBeamAlignRight.ToolTip = reason
        End If
    End Sub

    ''' <summary>Chỉ hiện hai nút đặt trục trùng mép khi B dương và 0 ≤ Dx ≤ B; dữ liệu thiếu/sai hoặc trục ngoài cột thì ẩn hai nút, giữ nút Giữa và không sửa model.</summary>
    Private Sub Update_Axis_Shortcuts()
        If btnLeftAxis Is Nothing OrElse btnRightAxis Is Nothing Then Return
        Dim width As Decimal
        Dim axisOffset As Decimal
        Dim hasWidth As Boolean = TryReadDecimal(txtSupportB, width)
        Dim hasOffset As Boolean = TryReadDecimal(txtSupportDx, axisOffset)
        Dim buttonVisibility As Visibility = Visibility.Collapsed
        If hasWidth AndAlso hasOffset AndAlso width > 0D AndAlso axisOffset >= 0D AndAlso axisOffset <= width Then
            buttonVisibility = Visibility.Visible
        End If
        btnLeftAxis.Visibility = buttonVisibility
        btnRightAxis.Visibility = buttonVisibility
    End Sub

    ''' <summary>Tự điền Dx bằng nửa B khi sửa bề rộng hợp lệ; giữ Dx đã lưu khi nạp gối.</summary>
    Private Sub txtSupportB_TextChanged(sender As Object, e As TextChangedEventArgs)
        If Not _isLoading AndAlso txtSupportDx IsNot Nothing Then
            Dim width As Decimal
            If TryReadDecimal(txtSupportB, width) AndAlso width > 0D Then
                txtSupportDx.Text = FormatNumber(width / 2D)
            End If
        End If
        Update_Axis_Shortcuts()
    End Sub

    ''' <summary>Ẩn hoặc hiện hai nút mép theo Dx đang nhập, kể cả khi trục nằm ngoài cột; giữ nguyên giá trị người dùng.</summary>
    Private Sub txtSupportDx_TextChanged(sender As Object, e As TextChangedEventArgs)
        Update_Axis_Shortcuts()
    End Sub

    ''' <summary>Đặt Dx về giữa tiết diện khi nhập B dương, giữ Dx đã lưu trong lúc nạp nhịp.</summary>
    Private Sub txtBeamB_TextChanged(sender As Object, e As TextChangedEventArgs)
        If _isLoading OrElse txtBeamDx Is Nothing Then Return
        Dim width As Decimal
        If TryReadDecimal(txtBeamB, width) AndAlso width > 0D Then
            txtBeamDx.Text = FormatNumber(width / 2D)
        End If
    End Sub

    ''' <summary>
    ''' Xác nhận các ô kích thước bằng Enter trước khi gửi yêu cầu sửa hình học.
    ''' </summary>
    Private Sub GeometryInput_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key <> Key.Enter Then
            Return
        End If
        e.Handled = True
        ApplyCurrentGeometry(sender Is txtBeamH, sender Is txtBeamDx)
    End Sub

    ''' <summary>
    ''' Kiểm tra các trường gối hoặc nhịp theo đối tượng đang chọn rồi phát ApplyRequested với yêu cầu sửa hợp lệ và xóa thông báo lỗi. Dừng khi đang nạp, chưa chọn đối tượng hoặc dữ liệu chưa hợp lệ.
    ''' </summary>
    Private Sub ApplyCurrentGeometry(Optional heightRequested As Boolean = False, Optional spanAxisRequested As Boolean = False)
        If _isLoading OrElse Not _selectedTarget.HasValue Then
            Return
        End If
        Dim change As cSTR_RCB_GeometryChange = Nothing
        Dim messages As List(Of String) = Nothing
        Dim isValid As Boolean
        If _selectedTarget.Value = ENUM_RCB_GeometryTarget.Support Then
            isValid = TryGetSupportChange(change, messages)
        Else
            isValid = TryGetBeamChange(change, messages)
            If isValid Then change.ApplyToSelectedSpanOnly = spanAxisRequested
        End If
        If Not isValid Then
            ShowValidation(messages)
            Return
        End If
        If change.Target = ENUM_RCB_GeometryTarget.Beam Then
            Dim span = GetSelectedBeam()
            Dim displayedLevel As Decimal = Decimal.Parse(FormatNumber(span.StartLevel), CultureInfo.InvariantCulture)
            Dim sectionChanged As Boolean = change.Section.B <> span.Section.B OrElse
                                            change.Section.H <> span.Section.H OrElse
                                            change.Section.Dx <> span.Section.Dx
            change.PreserveSpanLevels = (heightRequested OrElse spanAxisRequested OrElse sectionChanged) AndAlso change.StartLevel = displayedLevel
        End If
        txtValidationMessage.Text = ""
        RaiseEvent ApplyRequested(change)
    End Sub

#Region "Helper"
    ''' <summary>
    ''' Nạp danh sách lựa chọn gồm kiểu không nhấn và bốn kiểu nhấn dầm vào ComboBox kiểu dầm.
    ''' </summary>
    Private Sub InitializeBeamTypes()
        Dim choices As New List(Of KeyValuePair(Of ENUM_TYPE_NHANTHEP, String))()
        choices.Add(New KeyValuePair(Of ENUM_TYPE_NHANTHEP, String)(ENUM_TYPE_NHANTHEP.Default, "Không nhấn"))
        choices.Add(New KeyValuePair(Of ENUM_TYPE_NHANTHEP, String)(ENUM_TYPE_NHANTHEP.Type1, "Nhấn kiểu 1"))
        choices.Add(New KeyValuePair(Of ENUM_TYPE_NHANTHEP, String)(ENUM_TYPE_NHANTHEP.Type2, "Nhấn kiểu 2"))
        choices.Add(New KeyValuePair(Of ENUM_TYPE_NHANTHEP, String)(ENUM_TYPE_NHANTHEP.Type3, "Nhấn kiểu 3"))
        choices.Add(New KeyValuePair(Of ENUM_TYPE_NHANTHEP, String)(ENUM_TYPE_NHANTHEP.Type4, "Nhấn kiểu 4"))
        cbbBeamType.ItemsSource = choices
    End Sub

    ''' <summary>
    ''' Nạp loại gối và các giá trị B, H, Dx, Dy; loại công xôn và đầu tự do chỉ có tại hai gối ngoài cùng. Báo dữ liệu cũ sai mà không tự đổi loại gối.
    ''' </summary>
    Private Sub LoadSupport()
        Dim support As cSTR_RCB_SUPPORT = GetSelectedSupport()
        If support Is Nothing OrElse support.section Is Nothing Then
            txtSupportB.Text = ""
            txtSupportH.Text = ""
            txtSupportDx.Text = ""
            txtSupportDy.Text = ""
            cbbSupportType.ItemsSource = Nothing
            Return
        End If
        Dim allowEndOnlyTypes As Boolean = clsFunc_RCB.Can_Use_End_Only_Support(_beam, cbbSupport.SelectedIndex)
        Dim types As New List(Of ENUM_BeamSupportType)()
        For Each label As String In kcs_common.clsSYS_TYPE.Get_BeamSupportType_List()
            Dim supportType = kcs_common.clsSYS_TYPE.Return_BeamSupportType_ID_by_Text(label)
            If (supportType = ENUM_BeamSupportType.CONSOLE OrElse supportType = ENUM_BeamSupportType.FREE OrElse supportType = ENUM_BeamSupportType.END_BEARING) AndAlso Not allowEndOnlyTypes Then Continue For
            If Not types.Contains(supportType) Then types.Add(supportType)
        Next
        If Not types.Contains(support.type) AndAlso ((support.type <> ENUM_BeamSupportType.CONSOLE AndAlso support.type <> ENUM_BeamSupportType.FREE AndAlso support.type <> ENUM_BeamSupportType.END_BEARING) OrElse allowEndOnlyTypes) Then
            types.Add(support.type)
        End If
        Dim choices As New List(Of KeyValuePair(Of ENUM_BeamSupportType, String))()
        For Each supportType As ENUM_BeamSupportType In types
            Dim label As String = kcs_common.clsSYS_TYPE.Return_BeamSupportType_Text_by_ID(supportType)
            If supportType = ENUM_BeamSupportType.CONCRETE_SUPPORT Then
                label = "Gối đổ bê tông sẵn"
            ElseIf String.IsNullOrWhiteSpace(label) Then
                label = "Nối liên tục"
            End If
            choices.Add(New KeyValuePair(Of ENUM_BeamSupportType, String)(supportType, label))
        Next
        cbbSupportType.ItemsSource = choices
        If (support.type = ENUM_BeamSupportType.CONSOLE OrElse support.type = ENUM_BeamSupportType.FREE OrElse support.type = ENUM_BeamSupportType.END_BEARING) AndAlso Not allowEndOnlyTypes Then
            cbbSupportType.SelectedIndex = -1
            txtValidationMessage.Text = "Gối giữa đang có loại công xôn hoặc đầu tự do không hợp lệ. Dữ liệu chưa bị đổi; hãy chọn loại gối khác."
        Else
            cbbSupportType.SelectedValue = support.type
        End If
        txtSupportB.Text = FormatNumber(support.section.B)
        If support.type = ENUM_BeamSupportType.BEAM OrElse (support.type = ENUM_BeamSupportType.CONSOLE AndAlso allowEndOnlyTypes) Then
            Show_Automatic_Support_Height()
        Else
            txtSupportH.Text = FormatNumber(support.section.H)
        End If
        txtSupportDx.Text = FormatNumber(support.section.Dx)
        txtSupportDy.Text = FormatNumber(support.section.Dy)
    End Sub

    ''' <summary>Hiển thị H lớn nhất của các nhịp tiếp giáp dầm đỡ/console; để trống khi nhịp chưa có H hợp lệ.</summary>
    Private Sub Show_Automatic_Support_Height()
        Dim height As Decimal
        If clsFunc_RCB.Try_Get_Adjacent_Span_Height(_beam, cbbSupport.SelectedIndex, height) Then
            txtSupportH.Text = FormatNumber(height)
        Else
            txtSupportH.Text = ""
        End If
    End Sub

    ''' <summary>
    ''' Nạp tiết diện, cao độ và kiểu nhấn của nhịp đang chọn; sao chép mô hình dầm rồi tạo control sửa profile từ nhịp của bản sao. Xóa các trường khi thiếu dữ liệu và hiển thị, phát lỗi khi việc sao chép hoặc nạp chi tiết nhấn thất bại.
    ''' </summary>
    Private Sub LoadBeam()
        Update_Beam_Align_Buttons()
        Dim span As cSTR_RCB_BEAM = GetSelectedBeam()
        If span Is Nothing OrElse span.Section Is Nothing Then
            txtBeamLength.Text = ""
            txtBeamB.Text = ""
            txtBeamH.Text = ""
            txtBeamDx.Text = ""
            txtBeamDy.Text = ""
            cbbBeamType.SelectedIndex = -1
            _profileBeam = Nothing
            CreateProfileEditor()
            Return
        End If
        Dim previousLoading As Boolean = _isLoading
        _isLoading = True
        Try
            txtBeamLength.Text = span.Length.ToString("0.############################", CultureInfo.InvariantCulture)
            txtBeamB.Text = FormatNumber(span.Section.B)
            txtBeamH.Text = FormatNumber(span.Section.H)
            txtBeamDx.Text = FormatNumber(span.Section.Dx)
            txtBeamDy.Text = FormatNumber(span.StartLevel)
            cbbBeamType.SelectedValue = span.Type_Beam
            Dim cloned As cSTR_RCB_INFO = clsRCB_Project.Clone_Model(_beam)
            _profileBeam = cloned.List_Beam(_selectedBeamIndex)
            CreateProfileEditor()
        Catch ex As Exception
            _profileBeam = Nothing
            CreateProfileEditor()
            ShowValidation(New List(Of String) From {"Không tải được chi tiết nhấn dầm: " & ex.Message})
        Finally
            _isLoading = previousLoading
        End Try
    End Sub

    ''' <summary>
    ''' Gỡ các sự kiện của control chi tiết nhấn cũ, làm sạch vùng chứa và cập nhật trạng thái chỉnh sửa. Khi có bản sao nhịp, tạo control mới, đăng ký sự kiện thay đổi và lỗi rồi đưa vào vùng chứa.
    ''' </summary>
    Private Sub CreateProfileEditor()
        If _profileEditor IsNot Nothing Then
            RemoveHandler _profileEditor.Value_Changed, AddressOf _profileEditor_Value_Changed
            RemoveHandler _profileEditor.ValidationFailed, AddressOf _profileEditor_ValidationFailed
        End If
        _profileEditor = Nothing
        profileEditorHost.Content = Nothing
        profileDetailsBorder.IsEnabled = _profileBeam IsNot Nothing
        If _profileBeam Is Nothing Then
            Return
        End If
        Dim profileLength As Decimal = CreateProfileEditor_Ex_Get_Profile_Length()
        _profileEditor = New ucRCB_NhanThep(_profileBeam, profileLength)
        AddHandler _profileEditor.Value_Changed, AddressOf _profileEditor_Value_Changed
        AddHandler _profileEditor.ValidationFailed, AddressOf _profileEditor_ValidationFailed
        profileEditorHost.Content = _profileEditor
    End Sub

    ''' <summary>Lấy chiều dài giữa hai mép bê tông qua cùng hàm renderer cho phần nhập và khởi tạo kiểu nhấn; thiếu ngữ cảnh gối giữ cách dùng Length hiện có.</summary>
    Private Function CreateProfileEditor_Ex_Get_Profile_Length() As Decimal
        Dim profileLength As Decimal = _profileBeam.Length
        If _beam IsNot Nothing AndAlso _beam.List_Support IsNot Nothing AndAlso _selectedBeamIndex >= 0 AndAlso _selectedBeamIndex + 1 < _beam.List_Support.Count Then
            Dim firstSupport = _beam.List_Support(_selectedBeamIndex)
            Dim lastSupport = _beam.List_Support(_selectedBeamIndex + 1)
            If firstSupport IsNot Nothing AndAlso lastSupport IsNot Nothing AndAlso firstSupport.section IsNot Nothing AndAlso lastSupport.section IsNot Nothing Then
                Dim beamStart As cSTR_Point = Nothing
                Dim beamEnd As cSTR_Point = Nothing
                If molRender_Span.RCB_Render_Ex_Get_Beam_Start_End(0D, 0D, _profileBeam, firstSupport, lastSupport, _beam.IsFoundationBeam, beamStart, beamEnd) Then
                    profileLength = beamEnd.X - beamStart.X
                End If
            End If
        End If
        Return profileLength
    End Function

    ''' <summary>
    ''' Sao chép độc lập ID, mốc định vị, vị trí đầu cuối và độ nhấn hai biên; trả danh sách rỗng khi nguồn chưa có dữ liệu.
    ''' </summary>
    Private Function CopyProfiles(source As List(Of cSTR_RCB_Profile)) As List(Of cSTR_RCB_Profile)
        Dim result As New List(Of cSTR_RCB_Profile)()
        If source Is Nothing Then
            Return result
        End If
        For Each profile As cSTR_RCB_Profile In source
            Dim copied As New cSTR_RCB_Profile()
            copied.id = profile.id
            copied.ReferencePoint = profile.ReferencePoint
            copied.IsType1Recess = profile.IsType1Recess
            copied.UseChamfer45 = profile.UseChamfer45
            copied.StartPoint = profile.StartPoint
            copied.EndPoint = profile.EndPoint
            copied.Top = profile.Top
            copied.Bottom = profile.Bottom
            result.Add(copied)
        Next
        Return result
    End Function

    ''' <summary>
    ''' Trả gối trong mô hình tương ứng với chỉ số đang chọn khi đối tượng hiện tại là gối; trả Nothing khi sai loại đối tượng, thiếu danh sách hoặc chỉ số vượt phạm vi.
    ''' </summary>
    Private Function GetSelectedSupport() As cSTR_RCB_SUPPORT
        If Not _selectedTarget.HasValue OrElse _selectedTarget.Value <> ENUM_RCB_GeometryTarget.Support Then
            Return Nothing
        End If
        Dim index As Integer = cbbSupport.SelectedIndex
        If _beam Is Nothing OrElse _beam.List_Support Is Nothing OrElse index < 0 OrElse index >= _beam.List_Support.Count Then
            Return Nothing
        End If
        Return _beam.List_Support(index)
    End Function

    ''' <summary>
    ''' Trả nhịp trong mô hình tương ứng với chỉ số đang chọn khi đối tượng hiện tại là nhịp; trả Nothing khi sai loại đối tượng, thiếu danh sách hoặc chỉ số vượt phạm vi.
    ''' </summary>
    Private Function GetSelectedBeam() As cSTR_RCB_BEAM
        If Not _selectedTarget.HasValue OrElse _selectedTarget.Value <> ENUM_RCB_GeometryTarget.Beam Then
            Return Nothing
        End If
        Dim index As Integer = _selectedBeamIndex
        If _beam Is Nothing OrElse _beam.List_Beam Is Nothing OrElse index < 0 OrElse index >= _beam.List_Beam.Count Then
            Return Nothing
        End If
        Return _beam.List_Beam(index)
    End Function

    ''' <summary>
    ''' Trả nhãn trục có nội dung tại vị trí yêu cầu trong mô hình; dùng số thứ tự trục bắt đầu từ 1 khi nhãn trục chưa có.
    ''' </summary>
    Private Function GetAxisLabel(index As Integer) As String
        If _beam IsNot Nothing AndAlso _beam.LabelAxit IsNot Nothing AndAlso index < _beam.LabelAxit.Count Then
            Dim label As String = _beam.LabelAxit(index)
            If Not String.IsNullOrWhiteSpace(label) Then
                Return label
            End If
        End If
        Return (index + 1).ToString(CultureInfo.InvariantCulture)
    End Function

    ''' <summary>
    ''' Ghép danh sách lỗi thành các dòng trên giao diện và phát ValidationFailed để bên sử dụng control xử lý thông báo.
    ''' </summary>
    Private Sub ShowValidation(messages As List(Of String))
        txtValidationMessage.Text = String.Join(Environment.NewLine, messages)
        RaiseEvent ValidationFailed(messages)
    End Sub

    ''' <summary>
    ''' Lấy nội dung TextBox, bỏ khoảng trắng đầu cuối và đổi dấu phẩy thành dấu chấm rồi thử đọc số thập phân bằng InvariantCulture; trả giá trị qua tham số đầu ra.
    ''' </summary>
    Private Function TryReadDecimal(input As TextBox, ByRef value As Decimal) As Boolean
        Dim text As String = input.Text.Trim().Replace(",", ".")
        Return Decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, value)
    End Function

    ''' <summary>
    ''' Định dạng số bằng InvariantCulture với tối đa tám chữ số thập phân và bỏ số 0 thừa để hiển thị trong các trường hình học.
    ''' </summary>
    Private Function FormatNumber(value As Decimal) As String
        Return value.ToString("0.########", CultureInfo.InvariantCulture)
    End Function
#End Region
    ''' <summary>Gửi chiều dài đã tính qua Enter cho riêng nhịp đang chọn.</summary>
    Private Sub txtBeamLength_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key <> Key.Enter Then Return
        e.Handled = True
        If _isLoading OrElse GetSelectedBeam() Is Nothing Then Return

        Dim msg_error As New List(Of String)()
        msg_error.Clear()
        Dim length As Decimal
        If Not TryReadDecimal(txtBeamLength, length) Then
            msg_error.Add("Hãy nhập số hoặc phép tính cho chiều dài nhịp.")
            ShowValidation(msg_error)
            Return
        End If

        txtValidationMessage.Text = ""
        RaiseEvent SpanLengthApplyRequested(_selectedBeamIndex, length)
    End Sub

    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtBeamB qua luồng xử lý chung hiện có.</summary>
    Private Sub txtBeamB_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        GeometryInput_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xác nhận Dx bằng Enter cho riêng nhịp đang chọn.</summary>
    Private Sub txtBeamDx_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        GeometryInput_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtBeamDy qua luồng xử lý chung hiện có.</summary>
    Private Sub txtBeamDy_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        GeometryInput_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtBeamH qua luồng xử lý chung hiện có.</summary>
    Private Sub txtBeamH_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        GeometryInput_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtSupportB qua luồng xử lý chung hiện có.</summary>
    Private Sub txtSupportB_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        GeometryInput_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtSupportDx qua luồng xử lý chung hiện có.</summary>
    Private Sub txtSupportDx_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        GeometryInput_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtSupportDy qua luồng xử lý chung hiện có.</summary>
    Private Sub txtSupportDy_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        GeometryInput_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtSupportH qua luồng xử lý chung hiện có.</summary>
    Private Sub txtSupportH_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        GeometryInput_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnCenterAxis qua luồng xử lý chung hiện có.</summary>
    Private Sub btnCenterAxis_Click(sender As Object, e As RoutedEventArgs)
        Set_Axis_Click(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnLeftAxis qua luồng xử lý chung hiện có.</summary>
    Private Sub btnLeftAxis_Click(sender As Object, e As RoutedEventArgs)
        Set_Axis_Click(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnRightAxis qua luồng xử lý chung hiện có.</summary>
    Private Sub btnRightAxis_Click(sender As Object, e As RoutedEventArgs)
        Set_Axis_Click(sender, e)
    End Sub

    ''' <summary>Căn mép trái tiết diện nhịp theo mép gối đầu trên mặt bằng.</summary>
    Private Sub btnBeamAlignLeft_Click(sender As Object, e As RoutedEventArgs)
        Set_Beam_Alignment(HorizontalAlignment.Left)
    End Sub

    ''' <summary>Căn tim tiết diện nhịp theo trục gối đầu.</summary>
    Private Sub btnBeamAlignCenter_Click(sender As Object, e As RoutedEventArgs)
        Set_Beam_Alignment(HorizontalAlignment.Center)
    End Sub

    ''' <summary>Căn mép phải tiết diện nhịp theo mép gối đầu trên mặt bằng.</summary>
    Private Sub btnBeamAlignRight_Click(sender As Object, e As RoutedEventArgs)
        Set_Beam_Alignment(HorizontalAlignment.Right)
    End Sub
End Class
