Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_common_wpf

Partial Public Class vMain_RBS
    ''' <summary>Ứng dụng cung cấp thao tác mở RCB đầy đủ; core không tham chiếu executable.</summary>
    Public Shared Property Open_Full_Beam_Handler As Action(Of Window)

    Private _isViewLoaded As Boolean
    Private _isUpdatingQuantityChoices As Boolean
    Private _isPreviewInitialized As Boolean
    Private ReadOnly msg_error As New List(Of String)()
    Private _sectionInput As cSTR_RBS_Section_Info
    Private _isCadMode As Boolean
    ''' <summary>Ngữ cảnh nhận dữ liệu về dự án, độc lập với chế độ chèn CAD.</summary>
    Private _isProjectMode As Boolean
    Private _saveProjectBeam As Func(Of cSTR_RBS_Section_Info, List(Of String), String)
    Private _isSavingProjectBeam As Boolean
    ''' <summary>Bản sao mặt cắt đang sửa; Nothing khi thêm từ phiên gần nhất.</summary>
    Private _projectInput As cSTR_RBS_Section_Info
    ''' <summary>Tên dầm và cao độ do dự án cung cấp.</summary>
    Private _projectName As String
    ''' <summary>Cao độ tầng hoặc dầm đang sửa, đơn vị mét.</summary>
    Private _projectElevation As String
    ''' <summary>Tên các dầm khác trong tầng, dùng chặn xác nhận tên trùng ngay trong editor.</summary>
    Public Property ExistingBeamNames As IEnumerable(Of String)

    ''' <summary>Đổi nút xác nhận thành nhận dữ liệu về Main; sửa dùng mặt cắt được chọn thay vì phiên ODA gần nhất.</summary>
    Public Sub Set_Project_Mode(input As cSTR_RBS_Section_Info, name As String, elevation As String)
        _isProjectMode = True
        If input IsNot Nothing Then _projectInput = kcs_common.clsFunc_JSON.JSON_Make_Copy(input)
        _projectName = name
        _projectElevation = elevation
        btnDraw.Content = "Thêm vào danh sách dầm"
        If input IsNot Nothing Then btnDraw.Content = "Hoàn thành"
        btnDraw.Width = 200
    End Sub

    ''' <summary>Mở luồng thêm liên tiếp. Main trả tên dầm kế tiếp khi nhận thành công, hoặc Nothing kèm lỗi.</summary>
    Public Sub Set_Project_Add_Mode(name As String, elevation As String, saveBeam As Func(Of cSTR_RBS_Section_Info, List(Of String), String))
        Set_Project_Mode(Nothing, name, elevation)
        _saveProjectBeam = saveBeam
        btnSaveAndContinue.Visibility = Visibility.Visible
        btnDraw.ClearValue(FrameworkElement.WidthProperty)
        btnDraw.Content = "Lưu và kết thúc"
        btnDraw.ToolTip = "Thêm dầm vào tầng hiện tại"
    End Sub

    ''' <summary>Khôi phục đúng thông số hình học, thép và đai của mặt cắt đang sửa trước lượt preview đầu tiên.</summary>
    Private Sub Set_Project_Mode_Ex_Restore_Input()
        Dim input = _projectInput
        If input Is Nothing Then Return
        cbbSectionCount.SelectedItem = input.SectionCount
        cbbBarCapacity.SelectedItem = Return_Beam_BarCapacity_Text_by_ID(input.BarCapacity)
        txtQuantity.Text = input.Quantity.ToString()
        txtB.Text = input.Section.B.ToString()
        txtH.Text = input.Section.H.ToString()
        txtDx.Text = input.Section.Dx.ToString()
        txtL.Text = input.Length.ToString()
        txtHF1.Text = input.Slab.Left.Thickness.ToString()
        txtCF1.Text = input.Slab.Left.OffsetFromBeamTop.ToString()
        txtHF2.Text = input.Slab.Right.Thickness.ToString()
        txtCF2.Text = input.Slab.Right.OffsetFromBeamTop.ToString()
        txtAxisLabel.Text = input.AxisLabel.Text
        chkFoundationBeam.IsChecked = input.IsFoundationBeam
        cbbStirrupFi.SelectedItem = input.Stirrup.Main.Diameter
        cbbStirrupType.SelectedItem = Return_Beam_Stirrup_Shape_Type_Text_by_ID(input.Stirrup.Main.Type)
        txtStirrupA1.Text = input.Stirrup.Main.Spacing1.ToString()
        txtStirrupA2.Text = input.Stirrup.Main.Spacing2.ToString()
        chkAdditionalStirrup.IsChecked = input.Stirrup.HasAdditional
        cbbAdditionalStirrupFi.SelectedItem = input.Stirrup.Additional.Diameter
        cbbAdditionalStirrupType.SelectedItem = Return_Beam_Stirrup_Shape_Type_Text_by_ID(input.Stirrup.Additional.Type)
        cbbAdditionalStirrupN.SelectedItem = input.Stirrup.Additional.Quantity
        txtAdditionalStirrupA.Text = input.Stirrup.Additional.Spacing1.ToString()
        Dim likeMain = input.Stirrup.Additional.Spacing1 = input.Stirrup.Main.Spacing1 AndAlso input.Stirrup.Additional.Spacing2 = input.Stirrup.Main.Spacing2
        If input.Stirrup.AdditionalFollowsMain.HasValue Then likeMain = input.Stirrup.AdditionalFollowsMain.Value
        rdbLikeMain.IsChecked = likeMain
        rdbManual.IsChecked = Not likeMain
        Set_Project_Mode_Ex_Restore_Layer(input.Rebar.TopLayers(0), cbbTopN, cbbTopFi, Nothing)
        Set_Project_Mode_Ex_Restore_Layer(input.Rebar.TopLayers(1), cbbTopAdditionalN, cbbTopAdditionalFi, chkTopAdditional)
        Set_Project_Mode_Ex_Restore_Layer(input.Rebar.TopLayers(2), cbbTopLayer3N, cbbTopLayer3Fi, chkTopLayer3)
        Set_Project_Mode_Ex_Restore_Layer(input.Rebar.BottomLayers(0), cbbBottomN, cbbBottomFi, Nothing)
        Set_Project_Mode_Ex_Restore_Layer(input.Rebar.BottomLayers(1), cbbBottomAdditionalN, cbbBottomAdditionalFi, chkBottomAdditional)
        Set_Project_Mode_Ex_Restore_Layer(input.Rebar.BottomLayers(2), cbbBottomLayer3N, cbbBottomLayer3Fi, chkBottomLayer3)
        Set_Project_Mode_Ex_Restore_Layer(input.Rebar.TopM, cbbTopMN, cbbTopMFi, chkTopM)
        Set_Project_Mode_Ex_Restore_Layer(input.Rebar.BottomM, cbbBottomMN, cbbBottomMFi, chkBottomM)
    End Sub

    ''' <summary>Nạp số lượng, đường kính và trạng thái lớp thép trước khi áp lại quy tắc sức chứa chung.</summary>
    Private Sub Set_Project_Mode_Ex_Restore_Layer(layer As cSTR_RBS_RebarLayerInfo, quantity As ComboBox, diameter As ComboBox, enabled As CheckBox)
        If _projectInput.BarCapacity = ENUM_Beam_BarCapacity.BarCapacity_Free Then
            quantity.IsEditable = True
            quantity.IsTextSearchEnabled = False
            If enabled Is Nothing OrElse layer.IsEnabled OrElse layer.Quantity > 0 Then quantity.Text = layer.Quantity.ToString()
        Else
            SetQuantityItems(quantity, Enumerable.Range(1, Math.Max(20, layer.Quantity)).ToList())
            quantity.SelectedItem = layer.Quantity
        End If
        diameter.SelectedItem = layer.Diameter
        If enabled IsNot Nothing Then enabled.IsChecked = layer.IsEnabled
    End Sub
    Public Property Session_File As String
    Public Property Note_Settings_File As String
    Private _cadUseCompactSectionNotes As Boolean?
    Private _fullBeamRequested As Boolean
    Public ReadOnly Property Full_Beam_Requested As Boolean
        Get
            Return _fullBeamRequested
        End Get
    End Property

    Public ReadOnly Property Section_Input As cSTR_RBS_Section_Info
        Get
            Return _sectionInput
        End Get
    End Property

    Public Sub Set_Cad_Mode()
        _isCadMode = True
        btnDraw.Content = "Chèn vào bản vẽ DWG"
    End Sub

    ''' <summary>Mở chế độ CAD với lựa chọn bố trí ghi chú đã đọc khi gọi lệnh.</summary>
    Public Sub Set_Cad_Mode(useCompactSectionNotes As Boolean)
        Set_Cad_Mode()
        _cadUseCompactSectionNotes = useCompactSectionNotes
    End Sub

    ''' <summary>
    ''' Khởi tạo các control của cửa sổ nhập và xem trước mặt cắt dầm.
    ''' </summary>
    Public Sub New()
        InitializeComponent()
        For Each editor In {cbbTopN, cbbTopMN, cbbTopAdditionalN, cbbTopLayer3N, cbbBottomN, cbbBottomMN, cbbBottomAdditionalN, cbbBottomLayer3N}
            editor.AddHandler(TextBox.TextChangedEvent, New TextChangedEventHandler(AddressOf Quantity_Text_Changed), True)
        Next
    End Sub

    ''' <summary>
    ''' Nạp dữ liệu mẫu và hiển thị mặt cắt lần đầu khi cửa sổ đã sẵn sàng.
    ''' </summary>
    Private Sub vMain_RBS_Loaded(sender As Object, e As RoutedEventArgs)
        If _isViewLoaded Then Return
        LoadFakeData()
        If String.IsNullOrWhiteSpace(Session_File) Then Session_File = clsRBS_EditorSession.Get_File("RBS")
        Dim values As Dictionary(Of String, String) = Nothing
        If clsRBS_EditorSession.Try_Load_RBS(Session_File, values, msg_error) Then
            clsRBS_EditorSession.Restore_RBS(Me, values)
            UpdateQuantityChoices()
            clsRBS_EditorSession.Restore_RBS(Me, values)
        Else
            ToastService.Show(Me, String.Join(Environment.NewLine, msg_error), ToastService.ENUM_ToastType.Warning)
        End If
        If _isProjectMode Then
            Set_Project_Mode_Ex_Restore_Input()
            UpdateQuantityChoices()
            Set_Project_Mode_Ex_Restore_Input()
            txtLabel.Text = _projectName
            txtElevation.Text = _projectElevation
        End If
        _isViewLoaded = True
        UpdatePreview(_isProjectMode)
    End Sub

    ''' <summary>
    ''' Cho phép kéo cửa sổ mặt cắt khi nhấn chuột trái trên vùng tiêu đề.
    ''' </summary>
    Private Sub borHeader_MouseDown(sender As Object, e As MouseButtonEventArgs)
        If e.ChangedButton = MouseButton.Left Then
            DragMove()
        End If
    End Sub

    ''' <summary>
    ''' Bật hoặc khóa phần nhập đai bổ sung và cập nhật preview mà vẫn giữ phần nhập trong layout.
    ''' </summary>
    Private Sub AdditionalStirrup_Changed(sender As Object, e As RoutedEventArgs)
        If grdAdditionalStirrup Is Nothing Then
            Return
        End If
        Dim isAdditionalStirrupEnabled As Boolean = chkAdditionalStirrup.IsChecked = True
        grdAdditionalStirrup.IsEnabled = isAdditionalStirrupEnabled
        If _isViewLoaded Then
            UpdatePreview(False)
        End If
    End Sub

    ''' <summary>
    ''' Làm mới bản vẽ sau khi người dùng thay đổi dữ liệu, tránh lặp sự kiện khi cập nhật danh sách số lượng.
    ''' </summary>
    Private Sub Input_Changed(sender As Object, e As EventArgs)
        If Not _isViewLoaded OrElse _isUpdatingQuantityChoices Then
            Return
        End If
        UpdatePreview(False)
    End Sub

    Private Sub Quantity_Text_Changed(sender As Object, e As TextChangedEventArgs)
        Dim editor = DirectCast(sender, ComboBox)
        If editor.IsEditable Then Input_Changed(editor, e)
    End Sub

    ''' <summary>
    ''' Kiểm tra dữ liệu và dựng lại mặt cắt, đồng thời hiển thị lỗi nhập liệu nếu có.
    ''' </summary>
    Private Sub btnDraw_Click(sender As Object, e As RoutedEventArgs)
        If _saveProjectBeam IsNot Nothing Then
            Save_Project_Beam(False)
            Return
        End If
        If Try_Confirm_RBS() AndAlso (_isCadMode OrElse _isProjectMode) Then DialogResult = True
    End Sub

    Private Sub btnSaveAndContinue_Click(sender As Object, e As RoutedEventArgs)
        Save_Project_Beam(True)
    End Sub

    Private Sub btnSaveAndContinue_PreviewMouseLeftButtonDown(sender As Object, e As MouseButtonEventArgs)
        If e.ClickCount > 1 Then e.Handled = True
    End Sub

    Private Function Try_Confirm_RBS() As Boolean
        If Not UpdatePreview(True) Then Return False
        If _isProjectMode Then
            msg_error.Clear()
            If String.IsNullOrWhiteSpace(_sectionInput.Label) Then msg_error.Add("Tên dầm không được trống.")
            If _sectionInput.Quantity <= 0 OrElse _sectionInput.Length <= 0 Then msg_error.Add("Số lượng và chiều dài dầm phải lớn hơn 0.")
            If ExistingBeamNames IsNot Nothing AndAlso ExistingBeamNames.Any(Function(name) String.Equals(name.Trim(), _sectionInput.Label.Trim(), StringComparison.OrdinalIgnoreCase)) Then msg_error.Add("Tên dầm đã tồn tại trong tầng.")
            If msg_error.Count > 0 Then
                ShowInputErrors(True)
                Return False
            End If
        End If
        Return True
    End Function

    ''' <summary>Chỉ chuyển sang lượt nhập mới hoặc đóng form sau khi Main nhận dầm thành công.</summary>
    Private Sub Save_Project_Beam(keepOpen As Boolean)
        If _isSavingProjectBeam OrElse _saveProjectBeam Is Nothing Then Return
        _isSavingProjectBeam = True
        Try
            If Not Try_Confirm_RBS() Then Return
            msg_error.Clear()
            Dim nextName = _saveProjectBeam(_sectionInput, msg_error)
            If nextName Is Nothing Then
                ShowInputErrors(True)
                Return
            End If
            If keepOpen Then
                txtLabel.Text = nextName
                txtLabel.Focus()
                txtLabel.SelectAll()
            End If
        Finally
            _isSavingProjectBeam = False
        End Try
        If Not keepOpen Then DialogResult = True
    End Sub

    ''' <summary>
    ''' Tạm rào lối mở thiết lập vị trí ghi chú trong khi chuẩn bị thuật toán chống chồng lấn RBS.
    ''' </summary>
    Private Sub btnNoteSettings_Click(sender As Object, e As RoutedEventArgs)
#If False Then
        Dim settingsView As New vRBS_NoteSettings()
        settingsView.Owner = Me
        settingsView.ShowDialog()
#End If
    End Sub

    ''' <summary>
    ''' Đóng cửa sổ nhập và xem trước mặt cắt dầm.
    ''' </summary>
    Private Sub Close_View(sender As Object, e As RoutedEventArgs)
        Close()
    End Sub

    ''' <summary>
    ''' Nạp dữ liệu mẫu và các lựa chọn đường kính, kiểu bố trí, cốt đai từ thư viện chung.
    ''' </summary>
    Private Sub LoadFakeData()
        Dim quantityList As New List(Of Integer) From {1, 2, 3, 4, 5, 6, 7, 8, 9, 10}
        Dim sectionCountList As New List(Of Integer) From {1, 2}
        Dim configuredDiameters As List(Of Integer) = kcs_common.KCS_Config_Object.Get_Fi_List()
        Dim mainDiameterList As List(Of Integer) = configuredDiameters.Where(Function(diameter) diameter >= 10).ToList()
        Dim stirrupDiameterList As List(Of Integer) = configuredDiameters.Where(Function(diameter) diameter > 0 AndAlso diameter <= 12).ToList()

        cbbSectionCount.ItemsSource = sectionCountList
        cbbBarCapacity.ItemsSource = Get_Beam_BarCapacity_List()
        cbbBarCapacity.SelectedItem = Return_Beam_BarCapacity_Text_by_ID(ENUM_Beam_BarCapacity.BarCapacity_Free)
        cbbTopMN.ItemsSource = quantityList
        SetDiameterItems(cbbTopMFi, mainDiameterList, 16)
        cbbBottomMN.ItemsSource = quantityList
        SetDiameterItems(cbbBottomMFi, mainDiameterList, 16)
        cbbTopMN.SelectedItem = 2
        cbbBottomMN.SelectedItem = 2
        SetDiameterItems(cbbStirrupFi, stirrupDiameterList, 8)
        SetDiameterItems(cbbAdditionalStirrupFi, stirrupDiameterList, 8)
        Dim stirrupShapeNames As New List(Of String) From {
            Return_Beam_Stirrup_Shape_Type_Text_by_ID(ENUM_Beam_Stirrup_Shape_Type.Dai_Don),
            Return_Beam_Stirrup_Shape_Type_Text_by_ID(ENUM_Beam_Stirrup_Shape_Type.Dai_Kep)
        }
        cbbStirrupType.ItemsSource = stirrupShapeNames
        cbbAdditionalStirrupType.ItemsSource = stirrupShapeNames
        cbbAdditionalStirrupN.ItemsSource = quantityList
        cbbBottomN.ItemsSource = quantityList
        SetDiameterItems(cbbBottomFi, mainDiameterList, 18)
        cbbBottomAdditionalN.ItemsSource = quantityList
        SetDiameterItems(cbbBottomAdditionalFi, mainDiameterList, 16)
        cbbBottomLayer3N.ItemsSource = quantityList
        SetDiameterItems(cbbBottomLayer3Fi, mainDiameterList, 14)
        cbbTopN.ItemsSource = quantityList
        SetDiameterItems(cbbTopFi, mainDiameterList, 18)
        cbbTopAdditionalN.ItemsSource = quantityList
        SetDiameterItems(cbbTopAdditionalFi, mainDiameterList, 16)
        cbbTopLayer3N.ItemsSource = quantityList
        SetDiameterItems(cbbTopLayer3Fi, mainDiameterList, 14)

        cbbSectionCount.SelectedItem = 1
        cbbStirrupType.SelectedItem = Return_Beam_Stirrup_Shape_Type_Text_by_ID(ENUM_Beam_Stirrup_Shape_Type.Dai_Don)
        cbbAdditionalStirrupType.SelectedItem = Return_Beam_Stirrup_Shape_Type_Text_by_ID(ENUM_Beam_Stirrup_Shape_Type.Dai_Don)
        cbbAdditionalStirrupN.SelectedItem = 2
        cbbBottomN.SelectedItem = 2
        cbbBottomAdditionalN.SelectedItem = 2
        cbbBottomLayer3N.SelectedItem = 2
        cbbTopN.SelectedItem = 2
        cbbTopAdditionalN.SelectedItem = 2
        cbbTopLayer3N.SelectedItem = 2

        txtLabel.Text = "D-1"
        txtQuantity.Text = "1"
        txtElevation.Text = "3"
        txtAxisLabel.Text = "A"
        txtB.Text = "220"
        txtH.Text = "500"
        txtDx.Text = "110"
        txtHF1.Text = "120"
        txtCF1.Text = "0"
        txtHF2.Text = "120"
        txtCF2.Text = "0"
        txtL.Text = "5000"
        txtStirrupA1.Text = "150"
        txtStirrupA2.Text = "200"
        txtAdditionalStirrupA.Text = "600"
        chkAdditionalStirrup.IsChecked = False
        chkBottomAdditional.IsChecked = True
        chkBottomLayer3.IsChecked = True
        chkTopAdditional.IsChecked = True
        chkTopLayer3.IsChecked = True
        chkFoundationBeam.IsChecked = False
        rdbLikeMain.IsChecked = True
    End Sub

    ''' <summary>
    ''' Nạp danh sách đường kính hợp lệ vào combobox và giữ các đường kính cần thiết của dữ liệu hiện tại.
    ''' </summary>
    Private Sub SetDiameterItems(editor As ComboBox, diameters As List(Of Integer), defaultDiameter As Integer)
        Dim available As List(Of Integer) = diameters.Where(Function(diameter) diameter > 0).Distinct().ToList()
        Dim currentDiameter As Integer = SelectedInteger(editor)
        If currentDiameter > 0 AndAlso Not available.Contains(currentDiameter) Then
            available.Add(currentDiameter)
        End If
        If defaultDiameter > 0 AndAlso Not available.Contains(defaultDiameter) Then
            available.Add(defaultDiameter)
        End If

        editor.ItemsSource = available.OrderBy(Function(diameter) diameter).ToList()
        editor.SelectedItem = defaultDiameter
    End Sub

    ''' <summary>
    ''' Cập nhật số lượng thép và đai bổ sung được phép theo bề rộng và kiểu bố trí đang chọn.
    ''' </summary>
    Private Function UpdateQuantityChoices() As Bar_Capacity_Info?
        If cbbBarCapacity.SelectedItem Is Nothing Then
            Return Nothing
        End If
        Dim width As Decimal
        If Not Decimal.TryParse(txtB.Text, width) OrElse width <= 0 Then
            Return Nothing
        End If
        _isUpdatingQuantityChoices = True
        Try
            Dim capacity As ENUM_Beam_BarCapacity = Return_Beam_BarCapacity_ID_by_Text(CStr(cbbBarCapacity.SelectedItem))
            Dim rules As Bar_Capacity_Info
            If capacity = ENUM_Beam_BarCapacity.BarCapacity_Free Then
                rules = Bar_Capacity_Free(width)
            Else
                rules = Bar_Capacity(capacity)
            End If
            UpdateSideQuantityChoices(rules, capacity, True)
            UpdateSideQuantityChoices(rules, capacity, False)
            Dim bottomQuantity As Integer = SelectedInteger(cbbBottomN)
            If capacity = ENUM_Beam_BarCapacity.BarCapacity_Free AndAlso (bottomQuantity <= 0) Then Return rules
            Dim stirrupQuantities As New List(Of Integer)()
            Dim additionalStirrupType As ENUM_Beam_Stirrup_Shape_Type = Return_Beam_Stirrup_Shape_Type_ID_by_Text(CStr(cbbAdditionalStirrupType.SelectedItem))
            Dim positionsPerStirrup As Integer = 2
            If additionalStirrupType = ENUM_Beam_Stirrup_Shape_Type.Dai_Kep Then
                positionsPerStirrup = 4
            End If
            If positionsPerStirrup = 4 AndAlso bottomQuantity >= 4 AndAlso bottomQuantity < 6 Then
                cbbAdditionalStirrupType.SelectedItem = Return_Beam_Stirrup_Shape_Type_Text_by_ID(ENUM_Beam_Stirrup_Shape_Type.Dai_Don)
                positionsPerStirrup = 2
            End If
            Dim maximumStirrups As Integer = Math.Max(0, (bottomQuantity - 2) \ positionsPerStirrup)
            For quantity As Integer = 1 To maximumStirrups
                stirrupQuantities.Add(quantity)
            Next
            SetQuantityItems(cbbAdditionalStirrupN, stirrupQuantities)
            chkAdditionalStirrup.IsEnabled = stirrupQuantities.Count > 0
            If Not chkAdditionalStirrup.IsEnabled Then
                chkAdditionalStirrup.IsChecked = False
            End If
            grdAdditionalStirrup.IsEnabled = chkAdditionalStirrup.IsChecked = True
            Return rules
        Finally
            _isUpdatingQuantityChoices = False
        End Try
    End Function

    ''' <summary>
    ''' Cập nhật lựa chọn I, M, K và K3 cho phía trên hoặc dưới theo khả năng bố trí thép.
    ''' </summary>
    Private Sub UpdateSideQuantityChoices(rules As Bar_Capacity_Info, capacity As ENUM_Beam_BarCapacity, isTop As Boolean)
        Dim mainEditor As ComboBox
        Dim mEditor As ComboBox
        Dim mDiameterEditor As ComboBox
        Dim mCheck As CheckBox
        Dim kEditor As ComboBox
        Dim k3Editor As ComboBox
        Dim mainQuantities As List(Of Integer)
        Dim mQuantities As List(Of Integer)
        Dim kQuantities As List(Of Integer)
        Dim kCheck As CheckBox
        Dim k3Check As CheckBox
        If isTop Then
            mainEditor = cbbTopN
            mEditor = cbbTopMN
            mDiameterEditor = cbbTopMFi
            mCheck = chkTopM
            kEditor = cbbTopAdditionalN
            k3Editor = cbbTopLayer3N
            mainQuantities = rules.Main_Top_Quantity
            mQuantities = rules.Add_Top_Loc1_Quantity
            kQuantities = rules.Add_Top_Loc2_Quantity
            kCheck = chkTopAdditional
            k3Check = chkTopLayer3
        Else
            mainEditor = cbbBottomN
            mEditor = cbbBottomMN
            mDiameterEditor = cbbBottomMFi
            mCheck = chkBottomM
            kEditor = cbbBottomAdditionalN
            k3Editor = cbbBottomLayer3N
            mainQuantities = rules.Main_Bottom_Quantity
            mQuantities = rules.Add_Bottom_Loc1_Quantity
            kQuantities = rules.Add_Bottom_Loc2_Quantity
            kCheck = chkBottomAdditional
            k3Check = chkBottomLayer3
        End If
        Dim isCustom As Boolean = capacity = ENUM_Beam_BarCapacity.BarCapacity_Free
        SetQuantityItems(mainEditor, mainQuantities, isCustom)
        Dim mainQuantity As Integer = SelectedInteger(mainEditor)
        Dim availableM As List(Of Integer) = mQuantities.FindAll(Function(quantity) quantity > 0 AndAlso mainQuantity >= 2 AndAlso CLng(quantity) + mainQuantity <= CInt(rules.Capacity))
        If capacity = ENUM_Beam_BarCapacity.BarCapacity_3_4_Thanh_HonHop AndAlso mainQuantity > 2 Then
            availableM.Clear()
        End If
        SetQuantityItems(mEditor, availableM, isCustom)
        Dim hasTwoSections As Boolean = SelectedInteger(cbbSectionCount) = 2
        Dim hasAvailableMPosition As Boolean = availableM.Count > 0
        If isCustom Then hasAvailableMPosition = mainQuantity >= 2
        mCheck.IsEnabled = hasTwoSections AndAlso (hasAvailableMPosition OrElse (isCustom AndAlso mCheck.IsChecked = True))
        If Not mCheck.IsEnabled Then
            mCheck.IsChecked = False
        End If
        UpdateMToolTip(mCheck, mEditor, mDiameterEditor, hasTwoSections, hasAvailableMPosition, mainQuantity)
        Dim mQuantity As Integer = 0
        If mCheck.IsChecked = True Then
            mQuantity = SelectedInteger(mEditor)
        End If
        Dim availableK As List(Of Integer) = kQuantities.FindAll(Function(quantity) quantity > 0)
        If capacity = ENUM_Beam_BarCapacity.BarCapacity_Free Then
            Dim outerQuantity As Long = CLng(mainQuantity) + mQuantity
            availableK = availableK.FindAll(Function(quantity) quantity <= outerQuantity)
        End If
        SetQuantityItems(kEditor, availableK, isCustom)
        SetQuantityItems(k3Editor, availableK, isCustom)
        Dim hasAvailableKPosition As Boolean = availableK.Count > 0
        If isCustom AndAlso mainQuantity > 0 Then hasAvailableKPosition = True
        kCheck.IsEnabled = hasAvailableKPosition OrElse (isCustom AndAlso kCheck.IsChecked = True)
        k3Check.IsEnabled = hasAvailableKPosition OrElse (isCustom AndAlso k3Check.IsChecked = True)
        If availableK.Count = 0 AndAlso Not isCustom Then
            kCheck.IsChecked = False
            k3Check.IsChecked = False
        End If
    End Sub

    ''' <summary>
    ''' Giải thích bằng tooltip vì sao thép M không thể bật theo số mặt cắt hoặc vị trí thép còn lại.
    ''' </summary>
    Private Sub UpdateMToolTip(mCheck As CheckBox, quantityEditor As ComboBox, diameterEditor As ComboBox, hasTwoSections As Boolean, hasAvailableMPosition As Boolean, mainQuantity As Integer)
        Dim toolTipText As String = String.Empty
        If Not hasTwoSections Then
            toolTipText = "Thép M chỉ dùng khi chọn 2 mặt cắt: M trên tại đầu gối và M dưới tại giữa nhịp."
        ElseIf Not hasAvailableMPosition Then
            toolTipText = "Kiểu bố trí hiện tại với " & mainQuantity & " thanh chủ không còn vị trí để bố trí thép M."
        End If

        mCheck.ToolTip = toolTipText
        quantityEditor.ToolTip = toolTipText
        diameterEditor.ToolTip = toolTipText

        ToolTipService.SetShowOnDisabled(mCheck, True)
        ToolTipService.SetShowOnDisabled(quantityEditor, True)
        ToolTipService.SetShowOnDisabled(diameterEditor, True)
    End Sub

    ''' <summary>
    ''' Đổi danh sách số lượng hợp lệ và giữ lựa chọn hiện tại hoặc chọn giá trị gần nhất.
    ''' </summary>
    Private Sub SetQuantityItems(editor As ComboBox, quantities As List(Of Integer), Optional allowInput As Boolean = False)
        Dim available As List(Of Integer) = quantities.Where(Function(quantity) quantity > 0).Distinct().OrderBy(Function(quantity) quantity).ToList()
        Dim selected As Integer = SelectedInteger(editor)
        Dim existing As List(Of Integer) = editor.Items.Cast(Of Integer)().ToList()
        Dim alreadyEditable As Boolean = editor.IsEditable AndAlso (editor.Text <> String.Empty OrElse existing.Count > 0)
        Dim preserveText As Boolean = allowInput AndAlso (alreadyEditable OrElse (_isViewLoaded AndAlso selected > 0))
        Dim input As String = editor.Text
        If allowInput OrElse editor.IsEditable Then editor.IsTextSearchEnabled = Not allowInput
        editor.IsEditable = allowInput
        If Not existing.SequenceEqual(available) Then
            editor.ItemsSource = available
        End If
        If preserveText Then
            If editor.Text <> input Then editor.Text = input
            Return
        End If
        If available.Contains(selected) Then
            editor.SelectedItem = selected
        ElseIf available.Count > 0 Then
            editor.SelectedItem = available.OrderBy(Function(quantity) Math.Abs(quantity - selected)).First()
        Else
            editor.SelectedIndex = -1
        End If
    End Sub

    ''' <summary>
    ''' Đọc dữ liệu hình học và cốt thép từ giao diện rồi dựng riêng mặt cắt với kiểm tra lỗi; bảng thống kê hiển thị ở vùng riêng trên Main.
    ''' </summary>
    Private Function UpdatePreview(showErrors As Boolean) As Boolean
        If _isUpdatingQuantityChoices Then
            Return False
        End If
        Dim capacityRules = UpdateQuantityChoices()
        msg_error.Clear()
        Dim sectionWidth As Decimal
        Dim sectionHeight As Decimal
        Dim axisOffset As Decimal
        Dim leftSlabThickness As Decimal
        Dim leftSlabOffset As Decimal
        Dim rightSlabThickness As Decimal
        Dim rightSlabOffset As Decimal
        Dim beamQuantity As Integer
        Dim beamLength As Decimal
        Dim mainStirrupSpacing1 As Integer
        Dim mainStirrupSpacing2 As Integer
        Dim additionalStirrupSpacing As Integer

        TryReadDecimal(txtB.Text, "B", sectionWidth)
        TryReadDecimal(txtH.Text, "H", sectionHeight)
        TryReadDecimal(txtDx.Text, "Dx", axisOffset)
        TryReadDecimal(txtHF1.Text, "HF1", leftSlabThickness)
        TryReadDecimal(txtCF1.Text, "CF1", leftSlabOffset)
        TryReadDecimal(txtHF2.Text, "HF2", rightSlabThickness)
        TryReadDecimal(txtCF2.Text, "CF2", rightSlabOffset)
        TryReadInteger(txtQuantity.Text, "Số lượng", beamQuantity)
        TryReadDecimal(txtL.Text, "L", beamLength)
        TryReadInteger(txtStirrupA1.Text, "A1 cốt đai chính", mainStirrupSpacing1)
        TryReadInteger(txtStirrupA2.Text, "A2 cốt đai chính", mainStirrupSpacing2)
        If chkAdditionalStirrup.IsChecked = True AndAlso rdbManual.IsChecked = True Then
            TryReadInteger(txtAdditionalStirrupA.Text, "Khoảng cách cốt đai bổ sung", additionalStirrupSpacing)
        End If
        If capacityRules.HasValue AndAlso cbbTopN.IsEditable Then
            UpdatePreview_Ex_Validate_Quantities("trên", cbbTopN, cbbTopMN, chkTopM, cbbTopAdditionalN, chkTopAdditional, cbbTopLayer3N, chkTopLayer3)
            UpdatePreview_Ex_Validate_Quantities("dưới", cbbBottomN, cbbBottomMN, chkBottomM, cbbBottomAdditionalN, chkBottomAdditional, cbbBottomLayer3N, chkBottomLayer3)
        End If
        If msg_error.Count > 0 Then
            ShowInputErrors(showErrors)
            Return False
        End If

        Dim section As New cSTR_RBS_BeamSection()
        section.B = sectionWidth
        section.H = sectionHeight
        section.Dx = axisOffset

        Dim leftSlab As New cSTR_RBS_SlabInfo()
        leftSlab.IsEnabled = leftSlabThickness > 0
        leftSlab.Thickness = leftSlabThickness
        leftSlab.OffsetFromBeamTop = leftSlabOffset

        Dim rightSlab As New cSTR_RBS_SlabInfo()
        rightSlab.IsEnabled = rightSlabThickness > 0
        rightSlab.Thickness = rightSlabThickness
        rightSlab.OffsetFromBeamTop = rightSlabOffset

        Dim slabs As New cSTR_RBS_SlabSerialInfo()
        slabs.Left = leftSlab
        slabs.Right = rightSlab

        Dim axisLabel As New cSTR_RBS_AxisLabelInfo()
        axisLabel.Text = txtAxisLabel.Text.Trim()
        axisLabel.IsEnabled = axisLabel.Text <> String.Empty

        Dim sectionInfo As New cSTR_RBS_Section_Info()
        If _isProjectMode AndAlso _projectInput IsNot Nothing Then sectionInfo = kcs_common.clsFunc_JSON.JSON_Make_Copy(_projectInput)
        sectionInfo.Elevation = txtElevation.Text.Trim()
        sectionInfo.SectionCount = SelectedInteger(cbbSectionCount)
        sectionInfo.BarCapacity = Return_Beam_BarCapacity_ID_by_Text(CStr(cbbBarCapacity.SelectedItem))
        sectionInfo.Label = txtLabel.Text.Trim()
        sectionInfo.Quantity = beamQuantity
        sectionInfo.Length = beamLength
        sectionInfo.Section = section
        sectionInfo.Slab = slabs
        sectionInfo.AxisLabel = axisLabel
        sectionInfo.IsFoundationBeam = chkFoundationBeam.IsChecked = True
        sectionInfo.MainBottomBarQuantity = SelectedInteger(cbbBottomN)

        Dim mainStirrup As New cSTR_RBS_StirrupInfo()
        mainStirrup.Diameter = SelectedInteger(cbbStirrupFi)
        mainStirrup.Spacing1 = mainStirrupSpacing1
        mainStirrup.Spacing2 = mainStirrupSpacing2
        mainStirrup.Type = Return_Beam_Stirrup_Shape_Type_ID_by_Text(CStr(cbbStirrupType.SelectedItem))
        mainStirrup.Quantity = 1

        Dim additionalStirrup As New cSTR_RBS_StirrupInfo()
        additionalStirrup.Diameter = SelectedInteger(cbbAdditionalStirrupFi)
        If rdbLikeMain.IsChecked = True Then
            additionalStirrup.Spacing1 = mainStirrupSpacing1
        Else
            additionalStirrup.Spacing1 = additionalStirrupSpacing
        End If
        If rdbLikeMain.IsChecked = True Then
            additionalStirrup.Spacing2 = mainStirrupSpacing2
        Else
            additionalStirrup.Spacing2 = additionalStirrup.Spacing1
        End If
        additionalStirrup.Type = Return_Beam_Stirrup_Shape_Type_ID_by_Text(CStr(cbbAdditionalStirrupType.SelectedItem))
        additionalStirrup.Quantity = SelectedInteger(cbbAdditionalStirrupN)

        Dim stirrupSerial As New cSTR_RBS_StirrupSerialInfo()
        stirrupSerial.Main = mainStirrup
        stirrupSerial.AdditionalFollowsMain = rdbLikeMain.IsChecked = True
        stirrupSerial.HasAdditional = chkAdditionalStirrup.IsChecked = True
        stirrupSerial.Additional = additionalStirrup
        sectionInfo.Stirrup = stirrupSerial

        Dim topLayer1 As New cSTR_RBS_RebarLayerInfo()
        topLayer1.IsEnabled = True
        topLayer1.Quantity = SelectedInteger(cbbTopN)
        topLayer1.Diameter = SelectedInteger(cbbTopFi)
        Dim topLayer2 As New cSTR_RBS_RebarLayerInfo()
        topLayer2.IsEnabled = chkTopAdditional.IsChecked = True
        topLayer2.Quantity = SelectedInteger(cbbTopAdditionalN)
        topLayer2.Diameter = SelectedInteger(cbbTopAdditionalFi)
        Dim topLayer3 As New cSTR_RBS_RebarLayerInfo()
        topLayer3.IsEnabled = chkTopLayer3.IsChecked = True
        topLayer3.Quantity = SelectedInteger(cbbTopLayer3N)
        topLayer3.Diameter = SelectedInteger(cbbTopLayer3Fi)
        Dim bottomLayer1 As New cSTR_RBS_RebarLayerInfo()
        bottomLayer1.IsEnabled = True
        bottomLayer1.Quantity = SelectedInteger(cbbBottomN)
        bottomLayer1.Diameter = SelectedInteger(cbbBottomFi)
        Dim bottomLayer2 As New cSTR_RBS_RebarLayerInfo()
        bottomLayer2.IsEnabled = chkBottomAdditional.IsChecked = True
        bottomLayer2.Quantity = SelectedInteger(cbbBottomAdditionalN)
        bottomLayer2.Diameter = SelectedInteger(cbbBottomAdditionalFi)
        Dim bottomLayer3 As New cSTR_RBS_RebarLayerInfo()
        bottomLayer3.IsEnabled = chkBottomLayer3.IsChecked = True
        bottomLayer3.Quantity = SelectedInteger(cbbBottomLayer3N)
        bottomLayer3.Diameter = SelectedInteger(cbbBottomLayer3Fi)

        Dim topM As New cSTR_RBS_RebarLayerInfo()
        topM.IsEnabled = sectionInfo.SectionCount = 2 AndAlso chkTopM.IsChecked = True
        topM.Quantity = SelectedInteger(cbbTopMN)
        topM.Diameter = SelectedInteger(cbbTopMFi)
        Dim bottomM As New cSTR_RBS_RebarLayerInfo()
        bottomM.IsEnabled = sectionInfo.SectionCount = 2 AndAlso chkBottomM.IsChecked = True
        bottomM.Quantity = SelectedInteger(cbbBottomMN)
        bottomM.Diameter = SelectedInteger(cbbBottomMFi)
        Dim rebarSerial As New cSTR_RBS_RebarSerialInfo()
        rebarSerial.TopM = topM
        rebarSerial.BottomM = bottomM
        rebarSerial.TopLayers.Add(topLayer1)
        rebarSerial.TopLayers.Add(topLayer2)
        rebarSerial.TopLayers.Add(topLayer3)
        rebarSerial.BottomLayers.Add(bottomLayer1)
        rebarSerial.BottomLayers.Add(bottomLayer2)
        rebarSerial.BottomLayers.Add(bottomLayer3)
        sectionInfo.Rebar = rebarSerial
        Dim notes As cSTR_RBS_NoteSettingsFile = Nothing
        Dim noteError As String = Nothing
        Dim noteFile = Note_Settings_File
        If String.IsNullOrWhiteSpace(noteFile) Then noteFile = clsRBS_NoteSettingsStore.GetFilePath()
        If Not clsRBS_NoteSettingsStore.TryLoad(noteFile, notes, noteError) Then
            msg_error.Add(noteError)
            ShowInputErrors(showErrors)
            Return False
        End If
        Dim rendered As cSTR_RBS_RenderResult = Nothing
        If Not Global.kcs_rcb_core.clsFunc_RBS.Try_Render_Ex_Capture(sectionInfo, notes, rendered, msg_error, Nothing, Nothing, _cadUseCompactSectionNotes) Then
            ShowInputErrors(showErrors)
            Return False
        End If
        _sectionInput = sectionInfo
        Dim drawing = rendered.PreviewDrawing

        mainDrawingVisual.config_DrawingScale = sectionInfo.DrawingConfig.DrawScale
        mainDrawingVisual.Mouse_Event = ENUM_MouseEvent.None
        mainDrawingVisual.isMouseMovePreview = False
        mainDrawingVisual.isShow_Coordinate = False
        mainDrawingVisual.Set_DrawingObjectData(drawing)
        If Not _isPreviewInitialized Then
            Dim previewBounds As Rect = Rect.Empty
            For Each drawingObject As cSTR_DrawingObject In mainDrawingVisual.SYS_DrawingObjectData
                Dim objectBounds As Rect = drawingObject.Get_Bounds()
                If Not objectBounds.IsEmpty Then
                    previewBounds.Union(objectBounds)
                End If
            Next
            If Not previewBounds.IsEmpty Then
                mainDrawingVisual.SYS_Viewport.ZoomToWorldRect(previewBounds, 16)
            End If
            _isPreviewInitialized = True
        End If
        mainDrawingVisual.Draw(False)
        Return True
    End Function

    ''' <summary>Kiểm tra số nguyên dương trước khi dựng mặt cắt ở chế độ tùy chỉnh.</summary>
    Private Sub UpdatePreview_Ex_Validate_Quantities(side As String, main As ComboBox, m As ComboBox, useM As CheckBox, k As ComboBox, useK As CheckBox, k3 As ComboBox, useK3 As CheckBox)
        Dim mainQuantity As Integer = UpdatePreview_Ex_Read_Quantity(main, "I " & side)
        If useM.IsChecked = True Then
            UpdatePreview_Ex_Read_Quantity(m, "M " & side)
            If mainQuantity < 2 Then msg_error.Add("Thép M " & side & " cần ít nhất hai thanh thép chủ.")
        End If
        If useK.IsChecked = True Then UpdatePreview_Ex_Read_Quantity(k, "K " & side)
        If useK3.IsChecked = True Then UpdatePreview_Ex_Read_Quantity(k3, "K3 " & side)
    End Sub

    Private Function UpdatePreview_Ex_Read_Quantity(editor As ComboBox, group As String) As Integer
        Dim quantity As Integer
        If Not TryReadInteger(editor.Text, "Số lượng thép " & group, quantity) Then Return 0
        If quantity <= 0 Then
            msg_error.Add("Số lượng thép " & group & " phải lớn hơn 0.")
            Return 0
        End If
        Return quantity
    End Function

    ''' <summary>Bấm chữ hoặc vòng số hiệu ghi chú để chọn lại đúng lớp thép/đai qua hộp chọn thép chung; không tác động DIM hoặc hình bê tông.</summary>
    Private Sub mainDrawingVisual_PreviewMouseLeftButtonDown(sender As Object, e As MouseButtonEventArgs)
        If Not _isViewLoaded OrElse _sectionInput Is Nothing Then Return
        Dim point = mainDrawingVisual.SYS_Viewport.ScreenToWorld(e.GetPosition(mainDrawingVisual))
        Dim groupId = Edit_Note_Bar_Ex_Pick_Group(point)
        If groupId = 0 Then Return
        e.Handled = True
        Dim quantity As ComboBox = Nothing
        Dim diameter As ComboBox = Nothing
        Dim spacing As TextBox = Nothing
        If Not Edit_Note_Bar_Ex_Get_Controls(groupId, quantity, diameter, spacing) Then Return
        Dim current As New cSTR_BAR_INFO With {.Fi = SelectedInteger(diameter)}
        If quantity IsNot Nothing Then
            current.N = SelectedInteger(quantity)
        ElseIf groupId = 2 AndAlso rdbLikeMain.IsChecked = True Then
            current.A = _sectionInput.Stirrup.Additional.Spacing1
        Else
            Integer.TryParse(spacing.Text, current.A)
        End If
        Dim selected = clsFunc.WPF_Get_Select_Bar(current)
        If selected Is Nothing Then Return
        Edit_Note_Bar(groupId, selected)
    End Sub

    ''' <summary>Hit-test chữ/vòng số bằng API hình học có sẵn, lấy mã vai trò từ metadata thay vì nội dung số hiệu trên ảnh.</summary>
    Private Function Edit_Note_Bar_Ex_Pick_Group(point As cSTR_Point) As Integer
        Dim tolerance As Double = 4D / Math.Max(0.000001D, mainDrawingVisual.SYS_Viewport.Scale)
        For Each item As cSTR_DrawingObject In mainDrawingVisual.SYS_DrawingObjectData
            If item.indentify_data Is Nothing Then Continue For
            Dim identity = item.indentify_data
            If identity.order_id < 1001 OrElse identity.order_id > 1010 Then Continue For
            If Not TypeOf item Is cSTR_DrawingText AndAlso Not TypeOf item Is cSTR_DrawingCircle Then Continue For
            Dim bounds = item.Get_Bounds()
            bounds.Inflate(tolerance, tolerance)
            If bounds.Contains(New Point(CDbl(point.X), CDbl(point.Y))) Then Return identity.object_part_id
        Next
        Return 0
    End Function

    ''' <summary>Ánh xạ vai trò ghi chú 1–10 vào ô nhập hiện có: đai, chủ, M, K, K3 ở trên/dưới; không dùng số hiệu thanh hiển thị.</summary>
    Private Function Edit_Note_Bar_Ex_Get_Controls(groupId As Integer, ByRef quantity As ComboBox, ByRef diameter As ComboBox, ByRef spacing As TextBox) As Boolean
        quantity = Nothing
        diameter = Nothing
        spacing = Nothing
        Select Case groupId
            Case 1
                diameter = cbbStirrupFi
                spacing = txtStirrupA1
            Case 2
                diameter = cbbAdditionalStirrupFi
                spacing = txtAdditionalStirrupA
            Case 3
                quantity = cbbTopN
                diameter = cbbTopFi
            Case 4
                quantity = cbbBottomN
                diameter = cbbBottomFi
            Case 5
                quantity = cbbTopMN
                diameter = cbbTopMFi
            Case 6
                quantity = cbbBottomMN
                diameter = cbbBottomMFi
            Case 7
                quantity = cbbTopAdditionalN
                diameter = cbbTopAdditionalFi
            Case 8
                quantity = cbbBottomAdditionalN
                diameter = cbbBottomAdditionalFi
            Case 9
                quantity = cbbTopLayer3N
                diameter = cbbTopLayer3Fi
            Case 10
                quantity = cbbBottomLayer3N
                diameter = cbbBottomLayer3Fi
            Case Else
                Return False
        End Select
        Return diameter.IsEnabled
    End Function

    ''' <summary>Kiểm tra lựa chọn trước khi cập nhật ô nhập rồi render đúng một lần; lỗi khôi phục toàn bộ đầu vào mặt cắt bằng luồng nạp hiện có.</summary>
    Private Sub Edit_Note_Bar(groupId As Integer, selected As cSTR_BAR_INFO)
        msg_error.Clear()
        If selected Is Nothing OrElse _sectionInput Is Nothing Then Return
        Dim quantity As ComboBox = Nothing
        Dim diameter As ComboBox = Nothing
        Dim spacing As TextBox = Nothing
        If Not Edit_Note_Bar_Ex_Get_Controls(groupId, quantity, diameter, spacing) Then Return
        If selected.Fi <= 0 Then msg_error.Add("Đường kính phải lớn hơn 0.")
        If quantity IsNot Nothing Then
            If Not quantity.IsEditable AndAlso Not quantity.Items.Cast(Of Integer)().Contains(selected.N) Then msg_error.Add("Số lượng thép không phù hợp với kích thước và kiểu bố trí đang chọn.")
        ElseIf selected.A <= 0 Then
            msg_error.Add("Khoảng cách đai phải lớn hơn 0.")
        End If
        If msg_error.Count > 0 Then
            ShowInputErrors(True)
            Return
        End If
        Dim previousInput = _sectionInput
        Dim previousLikeMain = rdbLikeMain.IsChecked
        Dim previousAdditionalSpacing = txtAdditionalStirrupA.Text
        _isViewLoaded = False
        Try
            SetDiameterItems(diameter, kcs_common.KCS_Config_Object.Get_Fi_List(), selected.Fi)
            If quantity IsNot Nothing Then
                If quantity.IsEditable Then
                    quantity.Text = selected.N.ToString()
                Else
                    quantity.SelectedItem = selected.N
                End If
            Else
                spacing.Text = selected.A.ToString()
                If groupId = 2 AndAlso selected.A <> previousInput.Stirrup.Additional.Spacing1 Then rdbManual.IsChecked = True
            End If
        Finally
            _isViewLoaded = True
        End Try
        If UpdatePreview(False) Then Return
        Dim errors As New List(Of String)(msg_error)
        Dim previousProjectInput = _projectInput
        _isViewLoaded = False
        Try
            _projectInput = previousInput
            Set_Project_Mode_Ex_Restore_Input()
            UpdateQuantityChoices()
            Set_Project_Mode_Ex_Restore_Input()
            rdbLikeMain.IsChecked = previousLikeMain
            rdbManual.IsChecked = previousLikeMain <> True
            txtAdditionalStirrupA.Text = previousAdditionalSpacing
        Finally
            _projectInput = previousProjectInput
            _isViewLoaded = True
        End Try
        msg_error.Clear()
        msg_error.AddRange(errors)
        ShowInputErrors(True)
    End Sub

    Private Sub Save_Last_RBS(sender As Object, e As ComponentModel.CancelEventArgs) Handles Me.Closing
        If _isSavingProjectBeam Then
            e.Cancel = True
            Return
        End If
        If Not _isViewLoaded OrElse e.Cancel Then Return
        msg_error.Clear()
        If Not clsRBS_EditorSession.Try_Save_RBS(Session_File, Me, msg_error) Then
            ToastService.Show(Me, String.Join(Environment.NewLine, msg_error), ToastService.ENUM_ToastType.Error)
        End If
    End Sub

    ''' <summary>
    ''' Đọc số thập phân trong ô nhập và bổ sung thông báo lỗi khi giá trị không hợp lệ.
    ''' </summary>
    Private Function TryReadDecimal(textValue As String, fieldName As String, ByRef number As Decimal) As Boolean
        Dim isValid As Boolean = Decimal.TryParse(textValue.Trim(), number)
        If Not isValid Then
            msg_error.Add(fieldName & " phải là số.")
        End If
        Return isValid
    End Function

    ''' <summary>
    ''' Đọc số nguyên trong ô nhập và bổ sung thông báo lỗi khi giá trị không hợp lệ.
    ''' </summary>
    Private Function TryReadInteger(textValue As String, fieldName As String, ByRef number As Integer) As Boolean
        Dim isValid As Boolean = Integer.TryParse(textValue.Trim(), number)
        If Not isValid Then
            msg_error.Add(fieldName & " phải là số nguyên.")
        End If
        Return isValid
    End Function

    ''' <summary>
    ''' Lấy số nguyên từ combobox, trả không khi chưa có mục được chọn.
    ''' </summary>
    Private Function SelectedInteger(editor As ComboBox) As Integer
        If editor.IsEditable Then
            Dim value As Integer
            Integer.TryParse(editor.Text, value)
            Return value
        End If
        If editor.SelectedItem Is Nothing Then
            Return 0
        End If
        Return CInt(editor.SelectedItem)
    End Function

    ''' <summary>
    ''' Hiện lỗi ngắn và giữ mặt cắt đã dựng thành công.
    ''' </summary>
    Private Sub ShowInputErrors(showErrors As Boolean)
        If Not showErrors Then
            Return
        End If
        Dim errorMessage As String = msg_error.FirstOrDefault()
        ToastService.Show(Me, errorMessage, ToastService.ENUM_ToastType.Error)
    End Sub

    ''' <summary>Xử lý sự kiện Click của btnClose qua luồng xử lý chung hiện có.</summary>
    Private Sub btnClose_Click(sender As Object, e As RoutedEventArgs)
        Close_View(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnExit qua luồng xử lý chung hiện có.</summary>
    Private Sub btnExit_Click(sender As Object, e As RoutedEventArgs)
        Close_View(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbAdditionalStirrupFi qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbAdditionalStirrupFi_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbAdditionalStirrupN qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbAdditionalStirrupN_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbAdditionalStirrupType qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbAdditionalStirrupType_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbBarCapacity qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbBarCapacity_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbBottomAdditionalFi qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbBottomAdditionalFi_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbBottomAdditionalN qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbBottomAdditionalN_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbBottomFi qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbBottomFi_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbBottomLayer3Fi qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbBottomLayer3Fi_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbBottomLayer3N qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbBottomLayer3N_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbBottomMFi qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbBottomMFi_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbBottomMN qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbBottomMN_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbBottomN qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbBottomN_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbSectionCount qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbSectionCount_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbStirrupFi qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbStirrupFi_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbStirrupType qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbStirrupType_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbTopAdditionalFi qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbTopAdditionalFi_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbTopAdditionalN qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbTopAdditionalN_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbTopFi qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbTopFi_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbTopLayer3Fi qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbTopLayer3Fi_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbTopLayer3N qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbTopLayer3N_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbTopMFi qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbTopMFi_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbTopMN qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbTopMN_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbTopN qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbTopN_SelectionChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkBottomAdditional qua luồng xử lý chung hiện có.</summary>
    Private Sub chkBottomAdditional_Checked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkBottomAdditional qua luồng xử lý chung hiện có.</summary>
    Private Sub chkBottomAdditional_Unchecked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkBottomLayer3 qua luồng xử lý chung hiện có.</summary>
    Private Sub chkBottomLayer3_Checked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkBottomLayer3 qua luồng xử lý chung hiện có.</summary>
    Private Sub chkBottomLayer3_Unchecked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkBottomM qua luồng xử lý chung hiện có.</summary>
    Private Sub chkBottomM_Checked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkBottomM qua luồng xử lý chung hiện có.</summary>
    Private Sub chkBottomM_Unchecked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkFoundationBeam qua luồng xử lý chung hiện có.</summary>
    Private Sub chkFoundationBeam_Checked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkFoundationBeam qua luồng xử lý chung hiện có.</summary>
    Private Sub chkFoundationBeam_Unchecked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkTopAdditional qua luồng xử lý chung hiện có.</summary>
    Private Sub chkTopAdditional_Checked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkTopAdditional qua luồng xử lý chung hiện có.</summary>
    Private Sub chkTopAdditional_Unchecked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkTopLayer3 qua luồng xử lý chung hiện có.</summary>
    Private Sub chkTopLayer3_Checked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkTopLayer3 qua luồng xử lý chung hiện có.</summary>
    Private Sub chkTopLayer3_Unchecked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkTopM qua luồng xử lý chung hiện có.</summary>
    Private Sub chkTopM_Checked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkTopM qua luồng xử lý chung hiện có.</summary>
    Private Sub chkTopM_Unchecked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của rdbLikeMain qua luồng xử lý chung hiện có.</summary>
    Private Sub rdbLikeMain_Checked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của rdbManual qua luồng xử lý chung hiện có.</summary>
    Private Sub rdbManual_Checked(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtAdditionalStirrupA qua luồng xử lý chung hiện có.</summary>
    Private Sub txtAdditionalStirrupA_TextChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtAxisLabel qua luồng xử lý chung hiện có.</summary>
    Private Sub txtAxisLabel_TextChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtB qua luồng xử lý chung hiện có.</summary>
    Private Sub txtB_TextChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtCF1 qua luồng xử lý chung hiện có.</summary>
    Private Sub txtCF1_TextChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtCF2 qua luồng xử lý chung hiện có.</summary>
    Private Sub txtCF2_TextChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtDx qua luồng xử lý chung hiện có.</summary>
    Private Sub txtDx_TextChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtElevation qua luồng xử lý chung hiện có.</summary>
    Private Sub txtElevation_TextChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtHF1 qua luồng xử lý chung hiện có.</summary>
    Private Sub txtHF1_TextChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtHF2 qua luồng xử lý chung hiện có.</summary>
    Private Sub txtHF2_TextChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtH qua luồng xử lý chung hiện có.</summary>
    Private Sub txtH_TextChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtL qua luồng xử lý chung hiện có.</summary>
    Private Sub txtL_TextChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtLabel qua luồng xử lý chung hiện có.</summary>
    Private Sub txtLabel_TextChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtQuantity qua luồng xử lý chung hiện có.</summary>
    Private Sub txtQuantity_TextChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtStirrupA1 qua luồng xử lý chung hiện có.</summary>
    Private Sub txtStirrupA1_TextChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtStirrupA2 qua luồng xử lý chung hiện có.</summary>
    Private Sub txtStirrupA2_TextChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkAdditionalStirrup qua luồng xử lý chung hiện có.</summary>
    Private Sub chkAdditionalStirrup_Checked(sender As Object, e As RoutedEventArgs)
        AdditionalStirrup_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkAdditionalStirrup qua luồng xử lý chung hiện có.</summary>
    Private Sub chkAdditionalStirrup_Unchecked(sender As Object, e As RoutedEventArgs)
        AdditionalStirrup_Changed(sender, e)
    End Sub
End Class


