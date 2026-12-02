Imports System.Globalization
Imports kcs_common.clsFunc_JSON
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>
''' Cho phép chỉnh loại sàn, chiều dày và cao độ hai phía của nhịp đang chọn, đồng thời hiển thị mặt cắt mẫu bằng DrawingVisual.
''' </summary>
Public Class ucRCB_SlabEditor
    ''' <summary>Lưu model dầm nháp đang được trình biên tập thao tác.</summary>
    Private _beam As cSTR_RCB_INFO
    ''' <summary>Lưu chỉ số nhịp đang chỉnh trong model dầm nháp; giá trị -1 biểu thị chưa có nhịp hợp lệ.</summary>
    Private _selectedBeamIndex As Integer = -1
    ''' <summary>Ngăn các sự kiện nhập liệu dựng lại preview trong khi control đang nạp dữ liệu.</summary>
    Private _isLoading As Boolean = True
    ''' <summary>Lưu dữ liệu hình vẽ mẫu hiện đang được gửi tới DrawingVisual.</summary>
    Private _previewDrawing As KCS_DrawingObjectData = New KCS_DrawingObjectData()

    ''' <summary>Phát dữ liệu thay đổi sàn đã hợp lệ để màn hình cha cập nhật nhịp đang chọn.</summary>
    Public Event ApplyRequested(change As cSTR_RCB_SlabChange)
    ''' <summary>Phát danh sách lỗi nhập liệu để màn hình cha hiển thị bằng toast chung.</summary>
    Public Event ValidationFailed(messages As List(Of String))

    ''' <summary>
    ''' Khởi tạo editor bản sàn với bốn dạng tiết diện và bộ thông số mặc định Hf = 120 mm, Cf = 0.
    ''' </summary>
    Public Sub New()
        InitializeComponent()
        cbbSlabType.ItemsSource = New List(Of String) From {"Sàn hai bên", "Chỉ sàn bên trái", "Chỉ sàn bên phải", "Không có sàn"}
        cbbSlabType.SelectedIndex = 0
        txtHf1.Text = "120"
        txtCf1.Text = "0"
        txtHf2.Text = "120"
        txtCf2.Text = "0"
        _isLoading = False
        UpdateSlabTypeState()
    End Sub

    ''' <summary>
    ''' Gắn model bản nháp và giữ nhịp đang chọn trong giới hạn hợp lệ trước khi nạp thông số sàn.
    ''' </summary>
    Public Sub BindBeam(beam As cSTR_RCB_INFO)
        _beam = beam
        If beam Is Nothing OrElse beam.List_Beam Is Nothing OrElse beam.List_Beam.Count = 0 Then
            _selectedBeamIndex = -1
            Return
        End If
        If _selectedBeamIndex < 0 Then
            _selectedBeamIndex = 0
        ElseIf _selectedBeamIndex >= beam.List_Beam.Count Then
            _selectedBeamIndex = beam.List_Beam.Count - 1
        End If
        LoadSelectedSlab()
    End Sub

    ''' <summary>
    ''' Chọn nhịp từ bản vẽ và nạp thông số sàn tương ứng khi chỉ số hợp lệ.
    ''' </summary>
    Public Sub SelectBeam(index As Integer)
        If _beam Is Nothing OrElse _beam.List_Beam Is Nothing OrElse index < 0 OrElse index >= _beam.List_Beam.Count Then
            Return
        End If
        _selectedBeamIndex = index
        LoadSelectedSlab()
    End Sub

    ''' <summary>
    ''' Cập nhật trạng thái hai nhóm thông số và sơ đồ minh họa khi người dùng đổi loại tiết diện.
    ''' </summary>
    Private Sub cbbSlabType_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
        If Not _isLoading Then
            UpdateSlabTypeState()
        End If
    End Sub

    ''' <summary>
    ''' Xác nhận Hf hoặc Cf bằng Enter rồi cập nhật hình minh họa tiết diện.
    ''' </summary>
    Private Sub SlabValue_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key <> Key.Enter Then
            Return
        End If
        e.Handled = True
        If _isLoading Then
            Return
        End If
        RenderSlabPreview()
        RaiseSlabChange()
    End Sub

    ''' <summary>
    ''' Khởi tạo dữ liệu và zoom vừa hình mẫu sau khi DrawingVisual đã có kích thước hiển thị.
    ''' </summary>
    Private Sub slabPreviewDrawing_Loaded(sender As Object, e As RoutedEventArgs)
        RenderSlabPreview()
    End Sub

    ''' <summary>
    ''' Zoom lại hình mẫu theo kích thước viewport mới mà không thay đổi dữ liệu sàn hoặc model dầm.
    ''' </summary>
    Private Sub slabPreviewDrawing_SizeChanged(sender As Object, e As SizeChangedEventArgs)
        If Not slabPreviewDrawing.IsLoaded OrElse _previewDrawing Is Nothing OrElse _previewDrawing.Count = 0 Then
            Return
        End If
        slabPreviewDrawing.Draw(True)
    End Sub

    ''' <summary>
    ''' Phát thay đổi chỉ cho nhịp đang chọn sau khi đọc và kiểm tra dữ liệu nhập.
    ''' </summary>
    Private Sub btnApplyCurrent_Click(sender As Object, e As RoutedEventArgs)
        RaiseSlabChange()
    End Sub

    ''' <summary>
    ''' Nạp bản sao thông số sàn của nhịp hiện tại vào các trường nhập và đồng bộ loại tiết diện.
    ''' </summary>
    Private Sub LoadSelectedSlab()
        If _selectedBeamIndex < 0 OrElse _selectedBeamIndex >= _beam.List_Beam.Count Then
            Return
        End If
        Dim slab As cSTR_RCB_SlabSerialInfo = _beam.List_Beam(_selectedBeamIndex).Slab
        If slab Is Nothing Then
            slab = New cSTR_RCB_SlabSerialInfo()
        End If
        If slab.Left Is Nothing Then
            slab.Left = New cSTR_RCB_SlabInfo()
        End If
        If slab.Right Is Nothing Then
            slab.Right = New cSTR_RCB_SlabInfo()
        End If
        _isLoading = True
        cbbSlabType.SelectedIndex = GetSlabTypeIndex(slab)
        txtHf1.Text = slab.Left.Thickness.ToString(CultureInfo.InvariantCulture)
        txtCf1.Text = slab.Left.OffsetFromBeamTop.ToString(CultureInfo.InvariantCulture)
        txtHf2.Text = slab.Right.Thickness.ToString(CultureInfo.InvariantCulture)
        txtCf2.Text = slab.Right.OffsetFromBeamTop.ToString(CultureInfo.InvariantCulture)
        _isLoading = False
        UpdateSlabTypeState()
    End Sub

    ''' <summary>
    ''' Đọc dữ liệu, kiểm tra Hf/Cf theo chiều cao dầm rồi phát phạm vi áp dụng được yêu cầu.
    ''' </summary>
    Private Sub RaiseSlabChange()
        Dim slab As cSTR_RCB_SlabSerialInfo = Nothing
        If Not TryReadSlab(slab) Then
            Return
        End If
        Dim change As New cSTR_RCB_SlabChange()
        change.BeamIndex = _selectedBeamIndex
        change.Slab = JSON_Make_Copy(slab)
        RaiseEvent ApplyRequested(change)
    End Sub

    ''' <summary>
    ''' Chuyển nội dung bốn ô số thành dữ liệu sàn và trả lỗi khi giá trị âm, bằng không hoặc vượt chiều cao dầm.
    ''' </summary>
    Private Function TryReadSlab(ByRef slab As cSTR_RCB_SlabSerialInfo) As Boolean
        Dim msg_error As New List(Of String)()
        msg_error.Clear()
        Dim hf1 As Decimal
        Dim cf1 As Decimal
        Dim hf2 As Decimal
        Dim cf2 As Decimal
        ReadDecimal(txtHf1.Text, "Hf1", hf1, msg_error)
        ReadDecimal(txtCf1.Text, "Cf1", cf1, msg_error)
        ReadDecimal(txtHf2.Text, "Hf2", hf2, msg_error)
        ReadDecimal(txtCf2.Text, "Cf2", cf2, msg_error)
        Dim leftEnabled As Boolean = cbbSlabType.SelectedIndex = 0 OrElse cbbSlabType.SelectedIndex = 1
        Dim rightEnabled As Boolean = cbbSlabType.SelectedIndex = 0 OrElse cbbSlabType.SelectedIndex = 2
        Dim beamHeight As Decimal = 0D
        If _beam IsNot Nothing AndAlso _selectedBeamIndex >= 0 AndAlso _selectedBeamIndex < _beam.List_Beam.Count Then
            beamHeight = _beam.List_Beam(_selectedBeamIndex).Section.H
        End If
        ValidateSide(leftEnabled, hf1, cf1, beamHeight, "trái", msg_error)
        ValidateSide(rightEnabled, hf2, cf2, beamHeight, "phải", msg_error)
        If msg_error.Count > 0 Then
            RaiseEvent ValidationFailed(msg_error)
            Return False
        End If
        slab = New cSTR_RCB_SlabSerialInfo()
        slab.Left.IsEnabled = leftEnabled
        slab.Left.Thickness = hf1
        slab.Left.OffsetFromBeamTop = cf1
        slab.Right.IsEnabled = rightEnabled
        slab.Right.Thickness = hf2
        slab.Right.OffsetFromBeamTop = cf2
        Return True
    End Function

    ''' <summary>
    ''' Đọc số thập phân không âm theo định dạng bất biến và thêm lỗi có tên trường khi nội dung không hợp lệ.
    ''' </summary>
    Private Sub ReadDecimal(text As String, fieldName As String, ByRef value As Decimal, msg_error As List(Of String))
        If Not Decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, value) OrElse value < 0D Then
            msg_error.Add(fieldName & " phải là số không âm.")
        End If
    End Sub

    ''' <summary>
    ''' Kiểm tra một phía đang bật có chiều dày dương và tổng Hf + Cf không vượt chiều cao dầm.
    ''' </summary>
    Private Sub ValidateSide(enabled As Boolean, thickness As Decimal, offset As Decimal, beamHeight As Decimal, sideName As String, msg_error As List(Of String))
        If Not enabled Then
            Return
        End If
        If thickness <= 0D Then
            msg_error.Add("Chiều dày sàn bên " & sideName & " phải lớn hơn 0.")
        End If
        If thickness + offset > beamHeight Then
            msg_error.Add("Hf + Cf của sàn bên " & sideName & " không được vượt chiều cao dầm.")
        End If
    End Sub

    ''' <summary>
    ''' Trả chỉ số loại tiết diện theo trạng thái bật của sàn trái và phải.
    ''' </summary>
    Private Function GetSlabTypeIndex(slab As cSTR_RCB_SlabSerialInfo) As Integer
        If slab.Left.IsEnabled AndAlso slab.Right.IsEnabled Then
            Return 0
        End If
        If slab.Left.IsEnabled Then
            Return 1
        End If
        If slab.Right.IsEnabled Then
            Return 2
        End If
        Return 3
    End Function

    ''' <summary>
    ''' Bật đúng trường nhập cho loại sàn hai bên, trái, phải hoặc không có sàn rồi dựng lại hình mẫu.
    ''' </summary>
    Private Sub UpdateSlabTypeState()
        Dim leftEnabled As Boolean = cbbSlabType.SelectedIndex = 0 OrElse cbbSlabType.SelectedIndex = 1
        Dim rightEnabled As Boolean = cbbSlabType.SelectedIndex = 0 OrElse cbbSlabType.SelectedIndex = 2
        txtHf1.IsEnabled = leftEnabled
        txtCf1.IsEnabled = leftEnabled
        txtHf2.IsEnabled = rightEnabled
        txtCf2.IsEnabled = rightEnabled
        RenderSlabPreview()
    End Sub

    ''' <summary>
    ''' Tạo bản sao dữ liệu sàn từ các giá trị đang nhập, dựng drawing mẫu và zoom vừa viewport mà không sửa model dầm nháp.
    ''' </summary>
    Private Sub RenderSlabPreview()
        If slabPreviewDrawing Is Nothing OrElse cbbSlabType Is Nothing Then
            Return
        End If

        Dim leftEnabled As Boolean = cbbSlabType.SelectedIndex = 0 OrElse cbbSlabType.SelectedIndex = 1
        Dim rightEnabled As Boolean = cbbSlabType.SelectedIndex = 0 OrElse cbbSlabType.SelectedIndex = 2
        Dim previewSlab As New cSTR_RCB_SlabSerialInfo()
        previewSlab.Left.IsEnabled = leftEnabled
        previewSlab.Left.Thickness = RenderSlabPreview_ex_ReadValue(txtHf1, 120D)
        previewSlab.Left.OffsetFromBeamTop = RenderSlabPreview_ex_ReadValue(txtCf1, 0D)
        previewSlab.Right.IsEnabled = rightEnabled
        previewSlab.Right.Thickness = RenderSlabPreview_ex_ReadValue(txtHf2, 120D)
        previewSlab.Right.OffsetFromBeamTop = RenderSlabPreview_ex_ReadValue(txtCf2, 0D)

        Dim beamWidth As Decimal = 300D
        Dim beamHeight As Decimal = 700D
        If _beam IsNot Nothing AndAlso _beam.List_Beam IsNot Nothing AndAlso _selectedBeamIndex >= 0 AndAlso _selectedBeamIndex < _beam.List_Beam.Count Then
            Dim selectedBeam As cSTR_RCB_BEAM = _beam.List_Beam(_selectedBeamIndex)
            If selectedBeam IsNot Nothing AndAlso selectedBeam.Section IsNot Nothing Then
                beamWidth = selectedBeam.Section.B
                beamHeight = selectedBeam.Section.H
            End If
        End If

        _previewDrawing = clsRCB_SlabPreviewRenderer.Render(beamWidth, beamHeight, previewSlab)
        Dim drawingScale As Integer = 50
        If SYS_Config_Settings IsNot Nothing AndAlso SYS_Config_Settings.DrawScale > 0 Then
            drawingScale = SYS_Config_Settings.DrawScale
        End If
        slabPreviewDrawing.config_DrawingScale = drawingScale
        slabPreviewDrawing.Mouse_Event = ENUM_MouseEvent.None
        slabPreviewDrawing.isMouseMovePreview = False
        slabPreviewDrawing.isShow_Coordinate = False
        clsRCB_EditorTheme.Set_Drawing_Preview(slabPreviewDrawing, _previewDrawing)
        If slabPreviewDrawing.IsLoaded Then
            slabPreviewDrawing.Draw(True)
        End If
    End Sub

    ''' <summary>
    ''' Đọc giá trị không âm phục vụ preview; khi ô đang trống hoặc chưa nhập xong, trả giá trị mẫu mà không phát lỗi giao diện.
    ''' </summary>
    Private Function RenderSlabPreview_ex_ReadValue(textBox As TextBox, defaultValue As Decimal) As Decimal
        If textBox Is Nothing Then
            Return defaultValue
        End If
        Dim value As Decimal
        Dim isValid As Boolean = Decimal.TryParse(textBox.Text, NumberStyles.Number, CultureInfo.InvariantCulture, value)
        If Not isValid OrElse value < 0D Then
            Return defaultValue
        End If
        Return value
    End Function
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtCf1 qua luồng xử lý chung hiện có.</summary>
    Private Sub txtCf1_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        SlabValue_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtCf2 qua luồng xử lý chung hiện có.</summary>
    Private Sub txtCf2_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        SlabValue_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtHf1 qua luồng xử lý chung hiện có.</summary>
    Private Sub txtHf1_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        SlabValue_PreviewKeyDown(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện PreviewKeyDown của txtHf2 qua luồng xử lý chung hiện có.</summary>
    Private Sub txtHf2_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        SlabValue_PreviewKeyDown(sender, e)
    End Sub
End Class
