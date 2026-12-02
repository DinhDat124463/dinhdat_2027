Imports System.Globalization
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Chỉnh vị trí và chiều cao nhấn dầm bằng TextBox số; chỉ cập nhật profile sau kiểm tra thành công.</summary>
Public Class ucRCB_NhanThep
    ''' <summary>Nhịp dầm đang liên kết, chỉ cập nhật sau khi toàn bộ thông số nhấn hợp lệ.</summary>
    Private ReadOnly xBeam_Local As cSTR_RCB_BEAM
    ''' <summary>Chiều dài giữa hai mép bê tông theo renderer, mm; làm mốc đo L2 Type1 và L3 Type3 từ mép phải.</summary>
    Private ReadOnly _profileLength As Decimal
    ''' <summary>Danh sách profile đang sửa theo kiểu nhấn của nhịp.</summary>
    Private CurrentProfiles As List(Of cSTR_RCB_Profile)
    ''' <summary>Chặn sự kiện khi đang nạp hoặc phục hồi các ô nhập.</summary>
    Private _isLoading As Boolean
    ''' <summary>Chuỗi đã nhận của từng ô nhấn dầm để Escape chỉ hủy ô đang sửa, không sửa profile.</summary>
    Private ReadOnly _acceptedProfileValues As New Dictionary(Of TextBox, String)()

    ''' <summary>Báo đúng một lần sau khi nhận profile hợp lệ.</summary>
    Public Event Value_Changed()
    ''' <summary>Trả danh sách lỗi cho View hiển thị, không tự mở thông báo nghiệp vụ.</summary>
    Public Event ValidationFailed(msg_error As List(Of String))

    ''' <summary>
    ''' Khởi tạo chi tiết nhấn với chiều dài giữa hai mép bê tông để đo L3 từ mép phải; nạp profile hiện có, không đổi hình học.
    ''' </summary>
    Public Sub New(xBeam As cSTR_RCB_BEAM, Optional profileLength As Nullable(Of Decimal) = Nothing)
        InitializeComponent()
        xBeam_Local = xBeam
        If profileLength.HasValue Then
            _profileLength = profileLength.Value
        ElseIf xBeam IsNot Nothing Then
            _profileLength = xBeam.Length
        End If
        TryUpdateProfiles_Ex_Hook_Inputs()
        RefreshFromBeam()
    End Sub

    ''' <summary>
    ''' Nạp lại danh sách chi tiết nhấn, sơ đồ kiểu dầm và các ô nhập từ nhịp đang liên kết. Tạm khóa xử lý thay đổi trong lúc nạp và xóa giao diện khi thiếu nhịp.
    ''' </summary>
    Public Sub RefreshFromBeam()
        Dim previousLoading As Boolean = _isLoading
        _isLoading = True
        Try
            If xBeam_Local Is Nothing Then
                CurrentProfiles = Nothing
                imagetype.ContentTemplate = Nothing
                HideAllControls()
                Return
            End If
            CurrentProfiles = xBeam_Local.List_Profile
            imagetype.ContentTemplate = Get_Beam_Type_Diagram(xBeam_Local.Type_Beam)
            LoadBeamType()
        Finally
            _isLoading = previousLoading
            TryUpdateProfiles_Ex_Remember_Inputs()
        End Try
    End Sub

    ''' <summary>
    ''' Đọc số hoặc phép tính ở các ô L, kiểm tra toàn bộ rồi cập nhật profile; giữ cách đo L2 Type1/L3 Type3 từ mép phải và hiện kết quả số khi thành công.
    ''' </summary>
    Public Function TryUpdateProfiles(ByRef msg_error As List(Of String)) As Boolean
        msg_error = New List(Of String)()
        If xBeam_Local Is Nothing Then
            msg_error.Add("Không có nhịp dầm để sửa chi tiết nhấn.")
            Return False
        End If
        If xBeam_Local.HasRetainedProfiles Then
            Return True
        End If
        Dim requiredCount As Integer = GetRequiredProfileCount(xBeam_Local.Type_Beam)
        If requiredCount = 0 Then
            Return True
        End If
        If CurrentProfiles Is Nothing OrElse CurrentProfiles.Count < requiredCount Then
            msg_error.Add("Chi tiết nhấn không đủ dữ liệu của kiểu dầm đang chọn.")
            Return False
        End If
        Dim station1 As Decimal
        Dim station2 As Decimal
        Dim station3 As Decimal
        Dim height1 As Decimal
        Dim height2 As Decimal
        ReadStation(txtStation.Text, "L1", station1, msg_error)
        ReadHeight(txtValue.Text, "H1", height1, msg_error)
        Select Case xBeam_Local.Type_Beam
            Case ENUM_TYPE_NHANTHEP.Type1, ENUM_TYPE_NHANTHEP.Type3, ENUM_TYPE_NHANTHEP.Type4
                ReadStation(txtStation2.Text, "L2", station2, msg_error)
        End Select
        If xBeam_Local.Type_Beam = ENUM_TYPE_NHANTHEP.Type3 Then
            Dim rightLength As Decimal
            Read_Length(txtStation3.Text, "L3", rightLength, msg_error)
            If rightLength < 0D OrElse rightLength > _profileLength Then
                msg_error.Add("L3 phải nằm trong khoảng từ 0 đến chiều dài giữa hai mép bê tông.")
            End If
            station3 = _profileLength - rightLength
            ReadHeight(txtValue2.Text, "H2", height2, msg_error)
        End If
        If msg_error.Count > 0 Then
            Return False
        End If
        Dim chamferRun As Decimal = 0D
        If xBeam_Local.Type_Beam = ENUM_TYPE_NHANTHEP.Type1 Then
            station2 = _profileLength - station2
            If cbbCorner.SelectedIndex = 1 Then chamferRun = Math.Abs(height1)
        End If
        Select Case xBeam_Local.Type_Beam
            Case ENUM_TYPE_NHANTHEP.Type1
                If height1 = 0D Then msg_error.Add("H1 của Type1 phải khác 0; chọn loại không nhấn để bỏ vùng nhấn.")
                If station1 + 2D * chamferRun >= station2 Then
                    msg_error.Add("L1 + L2 và hai vát phải chừa một đoạn ngang dương giữa hai mép bê tông.")
                End If
            Case ENUM_TYPE_NHANTHEP.Type4
                If station1 > station2 Then
                    msg_error.Add("L1 phải nhỏ hơn hoặc bằng L2.")
                End If
            Case ENUM_TYPE_NHANTHEP.Type3
                If station2 > station3 Then
                    msg_error.Add("L2 và L3 làm cuối đoạn xiên nằm trước đầu đoạn xiên. Hãy giảm L2 hoặc L3.")
                End If
        End Select
        If msg_error.Count > 0 Then
            Return False
        End If
        Select Case xBeam_Local.Type_Beam
            Case ENUM_TYPE_NHANTHEP.Type1
                CurrentProfiles(0).StartPoint = station1
                CurrentProfiles(0).EndPoint = station2 - 2D * chamferRun
                CurrentProfiles(0).Top = height1
                CurrentProfiles(0).IsType1Recess = True
                CurrentProfiles(0).UseChamfer45 = cbbCorner.SelectedIndex = 1
            Case ENUM_TYPE_NHANTHEP.Type2
                CurrentProfiles(0).StartPoint = station1
                CurrentProfiles(0).EndPoint = station1
                CurrentProfiles(0).Top = height1
            Case ENUM_TYPE_NHANTHEP.Type3
                CurrentProfiles(0).StartPoint = station1
                CurrentProfiles(0).EndPoint = station1
                CurrentProfiles(0).Top = height1
                CurrentProfiles(1).StartPoint = station2
                CurrentProfiles(1).EndPoint = station3
                CurrentProfiles(1).Bottom = height2
            Case ENUM_TYPE_NHANTHEP.Type4
                CurrentProfiles(0).StartPoint = station1
                CurrentProfiles(0).EndPoint = station2
                CurrentProfiles(0).Top = height1
                CurrentProfiles(1).StartPoint = station1
                CurrentProfiles(1).EndPoint = station2
                CurrentProfiles(1).Bottom = height1
        End Select
        txtStation.Text = FormatNumber(station1)
        Select Case xBeam_Local.Type_Beam
            Case ENUM_TYPE_NHANTHEP.Type1
                txtStation2.Text = FormatNumber(_profileLength - station2)
            Case ENUM_TYPE_NHANTHEP.Type3
                txtStation2.Text = FormatNumber(station2)
                txtStation3.Text = FormatNumber(_profileLength - station3)
            Case ENUM_TYPE_NHANTHEP.Type4
                txtStation2.Text = FormatNumber(station2)
        End Select
        txtValue.Text = FormatNumber(height1)
        If xBeam_Local.Type_Beam = ENUM_TYPE_NHANTHEP.Type3 Then txtValue2.Text = FormatNumber(height2)
        TryUpdateProfiles_Ex_Remember_Inputs()
        Return True
    End Function

    ''' <summary>Áp dụng lựa chọn góc của Type1 qua cùng kiểm tra L1/L2/H1, giữ hai mốc ngoài và chỉ đổi chiều ngang hai vát bên trong vùng.</summary>
    Private Sub cbbCorner_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
        If _isLoading OrElse xBeam_Local Is Nothing OrElse xBeam_Local.Type_Beam <> ENUM_TYPE_NHANTHEP.Type1 Then Return
        Commit_Profile_Values()
    End Sub

    ''' <summary>
    ''' Mở hộp thoại chọn kiểu nhấn với cửa sổ chủ của control. Khi người dùng xác nhận, nạp lại dữ liệu nhịp, phát Value_Changed và đánh dấu sự kiện chuột đã xử lý.
    ''' </summary>
    Private Sub imagetype_MouseLeftButtonDown(sender As Object, e As MouseButtonEventArgs)
        If xBeam_Local Is Nothing Then
            Return
        End If
        Dim dialog As New kcs_rcb_core.vSelected_Type(xBeam_Local, _profileLength)
        Dim owner As Window = Window.GetWindow(Me)
        If owner IsNot Nothing Then
            dialog.Owner = owner
        End If
        If dialog.ShowDialog() = True Then
            RefreshFromBeam()
            RaiseEvent Value_Changed()
        End If
        e.Handled = True
    End Sub

    ''' <summary>
    ''' Xác nhận dữ liệu chi tiết nhấn sau thay đổi ô nhập khi control đang ở trạng thái chỉnh sửa. Phát ValidationFailed nếu dữ liệu sai, hoặc phát Value_Changed sau khi cập nhật profile thành công.
    ''' </summary>
    Private Sub Commit_Profile_Values()
        If _isLoading Then
            Return
        End If
        Dim msg_error As List(Of String) = Nothing
        If Not TryUpdateProfiles(msg_error) Then
            RaiseEvent ValidationFailed(msg_error)
            Return
        End If
        RaiseEvent Value_Changed()
    End Sub

    ''' <summary>Enter xác nhận profile đúng một lần sau khi ô số được tính; Escape khôi phục riêng ô đang sửa.</summary>
    Private Sub ucRCB_NhanThep_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If _isLoading OrElse (e.Key <> Key.Enter AndAlso e.Key <> Key.Escape) Then Return
        Dim input = TryCast(e.OriginalSource, TextBox)
        If input Is Nothing Then input = TryCast(Keyboard.FocusedElement, TextBox)
        If input Is Nothing OrElse Not _acceptedProfileValues.ContainsKey(input) Then Return
        e.Handled = True
        If e.Key = Key.Escape Then
            input.Text = _acceptedProfileValues(input)
            Return
        End If
        Commit_Profile_Values()
    End Sub

#Region "Helper"
    ''' <summary>Bắt Enter/Escape trên control cha; TextBox số luôn hiện và dùng cùng cơ chế tính của giao diện.</summary>
    Private Sub TryUpdateProfiles_Ex_Hook_Inputs()
        AddHandler Me.PreviewKeyDown, AddressOf ucRCB_NhanThep_PreviewKeyDown
        TryUpdateProfiles_Ex_Remember_Inputs()
    End Sub

    ''' <summary>Ghi nhận nội dung đã nạp/áp dụng của cả năm ô để hủy chỉnh sửa riêng bằng Escape.</summary>
    Private Sub TryUpdateProfiles_Ex_Remember_Inputs()
        For Each input As TextBox In New TextBox() {txtStation, txtStation2, txtStation3, txtValue, txtValue2}
            _acceptedProfileValues(input) = input.Text
        Next
    End Sub
    ''' <summary>
    ''' Trả số profile cần có cho kiểu nhấn: một cho kiểu 2, hai cho kiểu 1, 3 và 4, hoặc không yêu cầu profile cho kiểu còn lại.
    ''' </summary>
    Private Function GetRequiredProfileCount(beamType As ENUM_TYPE_NHANTHEP) As Integer
        Select Case beamType
            Case ENUM_TYPE_NHANTHEP.Type1, ENUM_TYPE_NHANTHEP.Type2
                Return 1
            Case ENUM_TYPE_NHANTHEP.Type3, ENUM_TYPE_NHANTHEP.Type4
                Return 2
        End Select
        Return 0
    End Function

    ''' <summary>
    ''' Tính số hoặc biểu thức vị trí nhấn, thêm lỗi có tên trường nếu sai hoặc nằm ngoài chiều dài cho phép của kiểu dầm.
    ''' </summary>
    Private Sub ReadStation(text As String, label As String, ByRef value As Decimal, msg_error As List(Of String))
        If Not Read_Length(text, label, value, msg_error) Then
            Return
        End If
        Dim maximumLength As Decimal = xBeam_Local.Length
        If xBeam_Local.Type_Beam = ENUM_TYPE_NHANTHEP.Type1 Then
            maximumLength = _profileLength
        End If
        If value < 0 OrElse value > maximumLength Then
            msg_error.Add(label & " của chi tiết nhấn phải nằm trong chiều dài nhịp dầm.")
        End If
    End Sub

    ''' <summary>Đọc số hoặc phép tính của một trường L theo mm, thêm tên trường vào lỗi của dịch vụ mà không xóa các lỗi đã thu thập.</summary>
    Private Function Read_Length(text As String, label As String, ByRef value As Decimal, msg_error As List(Of String)) As Boolean
        Dim calculationErrors As New List(Of String)()
        If Not clsRCB_EditService.Try_Calculate_Length(text, value, calculationErrors) Then
            For Each message As String In calculationErrors
                msg_error.Add(label & " của chi tiết nhấn: " & message)
            Next
            Return False
        End If
        Return True
    End Function

    ''' <summary>
    ''' Đọc chiều cao hoặc biểu thức của chi tiết nhấn bằng cùng lõi tính số; thêm thông báo có tên trường khi sai.
    ''' </summary>
    Private Sub ReadHeight(text As String, label As String, ByRef value As Decimal, msg_error As List(Of String))
        Read_Length(text, label, value, msg_error)
    End Sub

    ''' <summary>
    ''' Định dạng số thập phân bằng InvariantCulture với tối đa tám chữ số sau dấu chấm, bỏ các chữ số 0 thừa để hiển thị trong ô chi tiết nhấn.
    ''' </summary>
    Private Function FormatNumber(value As Decimal) As String
        Return value.ToString("0.########", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>
    ''' Nạp trường chi tiết theo mẫu; nếu đã sửa từng biên thì chỉ dẫn sang tab Điểm nhấn để tránh ghi đè hình học.
    ''' </summary>
    Private Sub LoadBeamType()
        HideAllControls()
        retainedProfilesNote.Visibility = Visibility.Collapsed
        imagetype.Visibility = Visibility.Visible
        If xBeam_Local.HasRetainedProfiles Then
            retainedProfilesNote.Visibility = Visibility.Visible
            imagetype.Visibility = Visibility.Collapsed
            Return
        End If
        Dim requiredCount As Integer = GetRequiredProfileCount(xBeam_Local.Type_Beam)
        If requiredCount = 0 OrElse CurrentProfiles Is Nothing OrElse CurrentProfiles.Count < requiredCount Then
            Return
        End If
        rowStation.Visibility = Visibility.Visible
        rowValue.Visibility = Visibility.Visible
        txtStation.Text = FormatNumber(CurrentProfiles(0).StartPoint)
        txtValue.Text = FormatNumber(CurrentProfiles(0).Top)
        Select Case xBeam_Local.Type_Beam
            Case ENUM_TYPE_NHANTHEP.Type1
                rowStation2.Visibility = Visibility.Visible
                rowCorner.Visibility = Visibility.Visible
                Dim run As Decimal = 0D
                If CurrentProfiles(0).UseChamfer45 Then
                    run = Math.Abs(CurrentProfiles(0).Top)
                    cbbCorner.SelectedIndex = 1
                Else
                    cbbCorner.SelectedIndex = 0
                End If
                txtStation2.Text = FormatNumber(_profileLength - CurrentProfiles(0).EndPoint - 2D * run)
            Case ENUM_TYPE_NHANTHEP.Type3
                rowStation2.Visibility = Visibility.Visible
                rowStation3.Visibility = Visibility.Visible
                rowValue2.Visibility = Visibility.Visible
                txtStation2.Text = FormatNumber(CurrentProfiles(1).StartPoint)
                txtStation3.Text = FormatNumber(_profileLength - CurrentProfiles(1).EndPoint)
                txtValue2.Text = FormatNumber(CurrentProfiles(1).Bottom)
            Case ENUM_TYPE_NHANTHEP.Type4
                rowStation2.Visibility = Visibility.Visible
                txtStation2.Text = FormatNumber(CurrentProfiles(0).EndPoint)
        End Select
    End Sub

    ''' <summary>
    ''' Thu gọn toàn bộ hàng nhập vị trí và chiều cao chi tiết nhấn trên giao diện.
    ''' </summary>
    Private Sub HideAllControls()
        rowStation.Visibility = Visibility.Collapsed
        rowStation2.Visibility = Visibility.Collapsed
        rowStation3.Visibility = Visibility.Collapsed
        rowValue.Visibility = Visibility.Collapsed
        rowValue2.Visibility = Visibility.Collapsed
        rowCorner.Visibility = Visibility.Collapsed
    End Sub
#End Region
End Class
