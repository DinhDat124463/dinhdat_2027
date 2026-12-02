Imports System.Collections.ObjectModel
Imports kcs_common.clsSYS_TYPE
Imports kcs_common_wpf
Imports kcs_drawingvisual.clsSYS_TYPE

Public Class vRBS_NoteSettings
    Public Event SettingsSaved()
    ''' <summary>Caller có thể áp dụng palette giao diện lên preview; core tự nạp primitive khi không có caller.</summary>
    Public Shared Property Draw_Preview_Handler As Action(Of kcs_drawingvisual.ctrDrawingVisual, KCS_DrawingObjectData)

    Private _isLoading As Boolean
    Private _isViewLoaded As Boolean
    Private _isPreviewInitialized As Boolean
    Private _isSynchronizingNoteSelection As Boolean
    Private _selectedNoteLabel As Integer = -1
    Private _selectedGroupName As String = String.Empty
    Private _isPreviewPanning As Boolean
    Private _panStartScreen As Point
    Private _originalSectionInfo As cSTR_RBS_Section_Info
    ''' <summary>Vị trí ghi chú trước khi mở view, được phục hồi khi kết thúc xem trước.</summary>
    Private _originalPlacements As Dictionary(Of Integer, cSTR_RBS_NotePlacement)
    Private _activeProfile As RBSNoteProfilePreview
    Private _settingsFilePath As String
    Private ReadOnly _profiles As New ObservableCollection(Of RBSNoteProfilePreview)()
    Private ReadOnly _loadErrorMessages As New List(Of String)()
    Private _settings As New Dictionary(Of String, RBSNotePositionPreview)()

    ''' <summary>
    ''' Khởi tạo view thiết lập ghi chú sử dụng đường dẫn cấu hình mặc định.
    ''' </summary>
    Public Sub New()
        Me.New(String.Empty)
    End Sub

    ''' <summary>
    ''' Khởi tạo view thiết lập với tệp cấu hình chỉ định và dữ liệu mặt cắt mẫu độc lập.
    ''' </summary>
    Public Sub New(settingsFilePath As String)
        InitializeComponent()
        clsRCB_WindowSize.Attach(Me)
        _settingsFilePath = settingsFilePath
        CaptureOriginalSectionSize()
        InitializePreviewSectionData()
        LoadNoteSettings()
    End Sub

    ''' <summary>
    ''' Hiển thị mặt cắt mẫu theo cấu hình đang chọn và báo các lỗi đọc thiết lập nếu có.
    ''' </summary>
    Private Sub vRBS_NoteSettings_Loaded(sender As Object, e As RoutedEventArgs)
        _isViewLoaded = True
        Prepare_Profile_Layouts()
        Apply_Preview_Size()
        DrawPreview()
        If _loadErrorMessages.Count > 0 Then
            msg_error.AddRange(_loadErrorMessages)
            Dim errorMessage As String = String.Join(Environment.NewLine, _loadErrorMessages.Distinct())
            ToastService.Show(Me, errorMessage, ToastService.ENUM_ToastType.Error)
        End If
    End Sub

    ''' <summary>
    ''' Ghi nhớ đối tượng mặt cắt và vị trí ghi chú gốc để phục hồi khi đóng view.
    ''' </summary>
    Private Sub CaptureOriginalSectionSize()
        _originalSectionInfo = SYS_RBS_Section_Info
        _originalPlacements = clsRBS_NoteSettingsStore.ClonePlacements(SYS_RBS_Note_Placements)
    End Sub

    ''' <summary>
    ''' Tạo mặt cắt mẫu độc lập theo thiết lập cốt thép hiện hành.
    ''' </summary>
    Private Sub InitializePreviewSectionData()
        SYS_RBS_Section_Info = clsRBS_NoteProfiles.Create_Preview_Section(clsRBS_NoteProfiles.Preview_Width, 220D)
    End Sub

    ''' <summary>
    ''' Giữ bản nháp vị trí của cấu hình đang chọn và phục hồi dữ liệu mặt cắt gốc khi đóng view.
    ''' </summary>
    Private Sub vRBS_NoteSettings_Closing(sender As Object, e As ComponentModel.CancelEventArgs)
        SaveActiveProfilePlacements()
        RestoreOriginalSectionSize()
    End Sub

    ''' <summary>
    ''' Áp dụng ô số bằng Enter; hủy chọn cụm ghi chú khi nhấn Escape.
    ''' </summary>
    Private Sub vRBS_NoteSettings_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Enter AndAlso (txtHorizontalFactor.IsKeyboardFocusWithin OrElse txtVerticalFactor.IsKeyboardFocusWithin) Then
            Editor_Changed(Me, EventArgs.Empty)
            e.Handled = True
            Return
        End If
        If e.Key <> Key.Escape Then
            Return
        End If
        CancelNoteSelection()
        e.Handled = True
    End Sub

    ''' <summary>
    ''' Xóa nhóm ghi chú đang chọn và vùng highlight trên bản vẽ xem trước.
    ''' </summary>
    Private Sub CancelNoteSelection()
        _selectedNoteLabel = -1
        _selectedGroupName = String.Empty
        _isSynchronizingNoteSelection = True
        cbbNoteGroup.SelectedIndex = -1
        _isSynchronizingNoteSelection = False
        mainDrawingVisual.SYS_PreviewObjectData.Clear()
        mainDrawingVisual.SYS_PreviewVisual.Clear()
        lblSelectedNote.Text = "Chọn nhóm thép trong danh sách hoặc pick cụm ghi chú trên bản vẽ."
        mainDrawingVisual.Draw(False)
    End Sub

    ''' <summary>
    ''' Phục hồi mặt cắt và vị trí ghi chú gốc, không để bản nháp preview ảnh hưởng bản vẽ đang làm.
    ''' </summary>
    Private Sub RestoreOriginalSectionSize()
        SYS_RBS_Section_Info = _originalSectionInfo
        SYS_RBS_Note_Placements.Clear()
        For Each item As KeyValuePair(Of Integer, cSTR_RBS_NotePlacement) In _originalPlacements
            SYS_RBS_Note_Placements.Add(item.Key, ClonePlacement(item.Value))
        Next
    End Sub

    ''' <summary>
    ''' Nạp cấu hình theo H và chọn lại chiều cao đã lưu; B giả lập cố định 300 mm.
    ''' </summary>
    Private Sub LoadNoteSettings()
        _isLoading = True
        cbbTextSide.ItemsSource = New List(Of String) From {"Bên trái", "Bên phải"}
        cbbVerticalPosition.ItemsSource = New List(Of String) From {"Phía trên", "Giữa", "Phía dưới"}
        cbbHeight.ItemsSource = clsRBS_NoteProfiles.Get_Heights()

        Dim fileSettings As cSTR_RBS_NoteSettingsFile = Nothing
        Dim errorMessage As String = String.Empty
        Try
            If String.IsNullOrWhiteSpace(_settingsFilePath) Then
                _settingsFilePath = clsRBS_NoteSettingsStore.GetFilePath()
            End If
            If Not clsRBS_NoteSettingsStore.TryLoad(_settingsFilePath, fileSettings, errorMessage) Then
                _loadErrorMessages.Add(errorMessage)
                fileSettings = Nothing
            End If
        Catch ex As Exception
            _loadErrorMessages.Add("Không đọc được thiết lập ghi chú RBS: " & ex.Message)
        End Try
        If fileSettings Is Nothing Then
            fileSettings = clsRBS_NoteProfiles.Prepare_Settings(New cSTR_RBS_NoteSettingsFile())
        End If
        For Each profileData As cSTR_RBS_NoteProfileData In fileSettings.Profiles
            LoadProfileFromFile(profileData)
        Next
        Dim selectedProfile As RBSNoteProfilePreview = _profiles.FirstOrDefault(Function(profile) profile.Name = fileSettings.SelectedProfileName)
        If selectedProfile Is Nothing Then
            selectedProfile = _profiles(0)
        End If
        cbbHeight.SelectedItem = Decimal.Parse(selectedProfile.HMin)
        _isLoading = False
        cbbHeight_SelectionChanged(Me, Nothing)
    End Sub

    ''' <summary>
    ''' Tạo dòng mặc định theo H; đặt cặp ghi chú đai quanh giữa chiều cao dầm, xếp ghi chú thép hông sau cặp đai.
    ''' </summary>
    Private Sub AddDefaultProfilePlacements(profile As RBSNoteProfilePreview, minimumHeight As Decimal)
        AddProfilePlacement(profile, 9, ENUM_RBS_NoteZone.Top, 1)
        AddProfilePlacement(profile, 7, ENUM_RBS_NoteZone.Top, 3)
        AddProfilePlacement(profile, 5, ENUM_RBS_NoteZone.Top, 5)
        AddProfilePlacement(profile, 3, ENUM_RBS_NoteZone.Top, 7)
        AddProfilePlacement(profile, 4, ENUM_RBS_NoteZone.Bottom, 1)
        AddProfilePlacement(profile, 6, ENUM_RBS_NoteZone.Bottom, 3)
        AddProfilePlacement(profile, 8, ENUM_RBS_NoteZone.Bottom, 5)
        AddProfilePlacement(profile, 10, ENUM_RBS_NoteZone.Bottom, 7)
        AddProfilePlacement(profile, RBS_NoteGroup_HungBarTop, ENUM_RBS_NoteZone.Top, 9)
        AddProfilePlacement(profile, RBS_NoteGroup_HungBarBottom, ENUM_RBS_NoteZone.Bottom, 9)
        Dim textHeight As Decimal = Get_TextHeight(SYS_RBS_Section_Info.DrawingConfig.DrawScale)
        Dim middleRowCount As Integer = Math.Max(1, CInt(Math.Floor(minimumHeight / textHeight)))
        AddProfilePlacement(profile, 1, ENUM_RBS_NoteZone.Middle, 1)
        AddProfilePlacement(profile, 2, ENUM_RBS_NoteZone.Middle, 3)
        clsRBS_NoteProfiles.Center_Stirrup_Notes(profile.Placements, minimumHeight, textHeight)
        Dim firstStirrupRow As Integer = profile.Placements(1).RowIndex
        If middleRowCount < 5 Then
            profile.Placements(1).Side = ENUM_RBS_NoteSide.Right
            profile.Placements(2).Side = ENUM_RBS_NoteSide.Right
        End If
        Dim middleNoteRow As Integer = Math.Max(7, firstStirrupRow + 4)
        AddProfilePlacement(profile, 12, ENUM_RBS_NoteZone.Middle, middleNoteRow)
        AddProfilePlacement(profile, 13, ENUM_RBS_NoteZone.Middle, middleNoteRow + 2)
    End Sub

    ''' <summary>
    ''' Thêm một vị trí ghi chú có mã nhóm, vùng đặt và thứ tự dòng vào cấu hình mẫu.
    ''' </summary>
    Private Sub AddProfilePlacement(profile As RBSNoteProfilePreview, labelNumber As Integer, zone As ENUM_RBS_NoteZone, rowIndex As Integer)
        Dim placement As New cSTR_RBS_NotePlacement()
        placement.Side = ENUM_RBS_NoteSide.Left
        placement.Zone = zone
        placement.RowIndex = rowIndex
        placement.ColumnDistanceFactor = 7
        profile.Placements.Add(labelNumber, placement)
    End Sub

    ''' <summary>
    ''' Kiểm tra cấu hình đã lưu rồi chuyển thành dữ liệu chỉnh sửa và xem trước trên giao diện.
    ''' </summary>
    Private Sub LoadProfileFromFile(profileData As cSTR_RBS_NoteProfileData)
        If profileData Is Nothing Then
            _loadErrorMessages.Add("Tệp thiết lập RBS có cấu hình dầm bị thiếu dữ liệu.")
            Return
        End If
        Dim profileName As String = If(profileData.Name, String.Empty).Trim()
        Dim bMinText As String = profileData.BMin.ToString("0.############################")
        Dim bMaxText As String = profileData.BMax.ToString("0.############################")
        Dim hMinText As String = profileData.HMin.ToString("0.############################")
        Dim hMaxText As String = profileData.HMax.ToString("0.############################")
        If Not ValidateSavedPlacements(profileData) Then
            _loadErrorMessages.Add("Vị trí ghi chú của cấu hình '" & profileName & "' không hợp lệ; đang dùng vị trí mặc định.")
            profileData.Placements = New Dictionary(Of Integer, cSTR_RBS_NotePlacement)()
        End If

        Dim profile As RBSNoteProfilePreview = CreateProfile(profileName, bMinText, bMaxText, hMinText, hMaxText)
        For Each item As KeyValuePair(Of Integer, cSTR_RBS_NotePlacement) In profileData.Placements
            profile.Placements.Add(item.Key, ClonePlacement(item.Value))
        Next
        If profile.Placements.Count = 0 Then
            AddDefaultProfilePlacements(profile, profileData.HMin)
        End If
        EnsureSeparateHungBarPlacements(profile)
        Dim textHeight As Decimal = Get_TextHeight(SYS_RBS_Section_Info.DrawingConfig.DrawScale)
        clsRBS_NoteProfiles.Center_Stirrup_Notes(profile.Placements, profileData.HMin, textHeight)
        _profiles.Add(profile)
    End Sub

    ''' <summary>
    ''' Tách vị trí con kê trên và dưới khi đọc cấu hình cũ chỉ có một nhóm con kê.
    ''' </summary>
    Private Sub EnsureSeparateHungBarPlacements(profile As RBSNoteProfilePreview)
        If Not profile.Placements.ContainsKey(RBS_NoteGroup_HungBarTop) Then
            AddProfilePlacement(profile, RBS_NoteGroup_HungBarTop, ENUM_RBS_NoteZone.Top, 9)
        End If
        If profile.Placements.ContainsKey(RBS_NoteGroup_HungBarBottom) Then
            Return
        End If
        Dim previousPlacement As cSTR_RBS_NotePlacement = profile.Placements(RBS_NoteGroup_HungBarTop)
        Dim topPlacement As cSTR_RBS_NotePlacement = ClonePlacement(previousPlacement)
        Dim bottomPlacement As cSTR_RBS_NotePlacement = ClonePlacement(previousPlacement)
        If previousPlacement.Zone = ENUM_RBS_NoteZone.Bottom Then
            topPlacement.Zone = ENUM_RBS_NoteZone.Top
            topPlacement.RowIndex = 9
        Else
            bottomPlacement.Zone = ENUM_RBS_NoteZone.Bottom
            bottomPlacement.RowIndex = 9
        End If
        profile.Placements(RBS_NoteGroup_HungBarTop) = topPlacement
        profile.Placements.Add(RBS_NoteGroup_HungBarBottom, bottomPlacement)
    End Sub

    ''' <summary>
    ''' Kiểm tra mã nhóm, vùng, phía, số dòng và khoảng cách của các vị trí đọc từ tệp.
    ''' </summary>
    Private Function ValidateSavedPlacements(profileData As cSTR_RBS_NoteProfileData) As Boolean
        Dim placements As Dictionary(Of Integer, cSTR_RBS_NotePlacement) = profileData.Placements
        If placements Is Nothing Then
            Return False
        End If
        Dim textHeight As Decimal = Get_TextHeight(SYS_RBS_Section_Info.DrawingConfig.DrawScale)
        If textHeight <= 0 Then
            Return False
        End If
        Dim middleRowCount As Decimal = Math.Floor(profileData.HMin / textHeight)
        If middleRowCount > Integer.MaxValue - 10 Then
            Return False
        End If
        Dim maximumRowIndex As Decimal = Integer.MaxValue - 9 - middleRowCount
        Dim maximumColumnFactor As Decimal = Decimal.MaxValue / 4 / textHeight
        For Each item As KeyValuePair(Of Integer, cSTR_RBS_NotePlacement) In placements
            If String.IsNullOrWhiteSpace(GetNoteGroupName(item.Key)) OrElse item.Value Is Nothing Then
                Return False
            End If
            If item.Value.RowIndex < 1 OrElse item.Value.ColumnDistanceFactor < 2 Then
                Return False
            End If
            If item.Value.RowIndex > maximumRowIndex OrElse item.Value.ColumnDistanceFactor > maximumColumnFactor Then
                Return False
            End If
            If Not [Enum].IsDefined(GetType(ENUM_RBS_NoteSide), item.Value.Side) Then
                Return False
            End If
            If Not [Enum].IsDefined(GetType(ENUM_RBS_NoteZone), item.Value.Zone) Then
                Return False
            End If
        Next
        Return True
    End Function

    ''' <summary>
    ''' Tạo cấu hình xem trước cho một cặp B × H và thuộc tính ghi chú ban đầu của từng nhóm.
    ''' </summary>
    Private Function CreateProfile(profileName As String, bMin As String, bMax As String, hMin As String, hMax As String) As RBSNoteProfilePreview
        Dim profile As New RBSNoteProfilePreview(profileName, bMin, bMax, hMin, hMax)
        For Each groupName As String In GetNoteGroupNames()
            profile.Settings.Add(groupName, CreateDefaultSetting(groupName))
        Next
        Return profile
    End Function

    ''' <summary>
    ''' Lấy danh sách tên các nhóm ghi chú được hỗ trợ trong view thiết lập.
    ''' </summary>
    Private Function GetNoteGroupNames() As List(Of String)
        Dim groupNames As New List(Of String)()
        For Each choice As KeyValuePair(Of Integer, String) In GetNoteGroupChoices()
            groupNames.Add(choice.Value)
        Next
        Return groupNames
    End Function

    ''' <summary>
    ''' Tạo danh sách mã và tên nhóm thép theo thứ tự lựa chọn trên giao diện.
    ''' </summary>
    Private Function GetNoteGroupChoices() As List(Of KeyValuePair(Of Integer, String))
        Dim labelNumbers As New List(Of Integer) From {3, 5, 7, 9, RBS_NoteGroup_HungBarTop, 4, 6, 8, 10, RBS_NoteGroup_HungBarBottom, 1, 2, 12, 13}
        Dim choices As New List(Of KeyValuePair(Of Integer, String))()
        For Each labelNumber As Integer In labelNumbers
            Dim groupName As String = GetNoteGroupName(labelNumber)
            choices.Add(New KeyValuePair(Of Integer, String)(labelNumber, groupName))
        Next
        Return choices
    End Function

    ''' <summary>
    ''' Tạo thuộc tính chỉnh sửa ghi chú ban đầu theo phía trên hoặc dưới của nhóm thép.
    ''' </summary>
    Private Function CreateDefaultSetting(groupName As String) As RBSNotePositionPreview
        Dim result As New RBSNotePositionPreview()
        result.TextSide = "Bên trái"
        result.VerticalPosition = "Giữa"
        result.HorizontalFactor = 3
        result.VerticalFactor = 0
        result.RowSpacingFactor = 1.5
        result.LeaderType = "Gấp khúc"
        result.MergeSameNote = True
        If groupName.Contains("trên") Then
            result.VerticalPosition = "Phía trên"
        End If
        If groupName.Contains("dưới") Then
            result.VerticalPosition = "Phía dưới"
        End If
        Return result
    End Function

    ''' <summary>
    ''' Cho phép kéo cửa sổ bằng chuột trái trên thanh tiêu đề.
    ''' </summary>
    Private Sub borHeader_MouseDown(sender As Object, e As MouseButtonEventArgs)
        If e.LeftButton = MouseButtonState.Pressed Then
            DragMove()
        End If
    End Sub

    ''' <summary>
    ''' Đóng view thiết lập ghi chú đang mở.
    ''' </summary>
    Private Sub Close_View(sender As Object, e As RoutedEventArgs)
        Close()
    End Sub

    ''' <summary>
    ''' Lưu toàn bộ bản nháp theo H qua tệp tạm; lỗi lưu không làm mất các thay đổi đang chỉnh.
    ''' </summary>
    Private Sub btnSaveSettings_Click(sender As Object, e As RoutedEventArgs)
        msg_error.Clear()
        If _activeProfile Is Nothing Then
            Return
        End If
        SaveActiveProfilePlacements()
        Dim fileSettings As New cSTR_RBS_NoteSettingsFile()
        fileSettings.PresetSetVersion = clsRBS_NoteProfiles.Preset_Set_Version
        fileSettings.SelectedProfileName = _activeProfile.Name
        For Each profile As RBSNoteProfilePreview In _profiles
            Dim profileData As cSTR_RBS_NoteProfileData = CreateProfileData(profile)
            If Not ValidateSavedPlacements(profileData) Then
                msg_error.Add("Vị trí ghi chú của " & profile.Name & " không hợp lệ.")
            End If
            fileSettings.Profiles.Add(profileData)
        Next
        If msg_error.Count > 0 Then
            ToastService.Show(Me, String.Join(Environment.NewLine, msg_error), ToastService.ENUM_ToastType.Error)
            Return
        End If
        Dim errorMessage As String = String.Empty
        Try
            If String.IsNullOrWhiteSpace(_settingsFilePath) Then
                _settingsFilePath = clsRBS_NoteSettingsStore.GetFilePath()
            End If
        Catch ex As Exception
            errorMessage = "Không tạo được thư mục thiết lập RBS: " & ex.Message
        End Try
        If String.IsNullOrWhiteSpace(errorMessage) Then
            clsRBS_NoteSettingsStore.TrySave(_settingsFilePath, fileSettings, errorMessage)
        End If
        If Not String.IsNullOrWhiteSpace(errorMessage) Then
            msg_error.Add(errorMessage)
            ToastService.Show(Me, errorMessage, ToastService.ENUM_ToastType.Error)
            Return
        End If
        RaiseEvent SettingsSaved()
        ToastService.Show(Me, "Đã lưu thiết lập ghi chú theo chiều cao H.", ToastService.ENUM_ToastType.Success)
    End Sub

    ''' <summary>
    ''' Chuyển cấu hình trên giao diện thành dữ liệu lưu với các vị trí ghi chú được sao chép độc lập.
    ''' </summary>
    Private Function CreateProfileData(profile As RBSNoteProfilePreview) As cSTR_RBS_NoteProfileData
        Dim profileData As New cSTR_RBS_NoteProfileData()
        profileData.Name = profile.Name
        Decimal.TryParse(profile.BMin, profileData.BMin)
        Decimal.TryParse(profile.BMax, profileData.BMax)
        Decimal.TryParse(profile.HMin, profileData.HMin)
        Decimal.TryParse(profile.HMax, profileData.HMax)
        For Each item As KeyValuePair(Of Integer, cSTR_RBS_NotePlacement) In profile.Placements
            profileData.Placements.Add(item.Key, ClonePlacement(item.Value))
        Next
        Return profileData
    End Function

    ''' <summary>
    ''' Giữ bản nháp cũ và nạp chiều cao vừa chọn với B giả lập 300 mm.
    ''' </summary>
    Private Sub cbbHeight_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
        If _isLoading OrElse cbbHeight.SelectedItem Is Nothing Then
            Return
        End If
        Dim width As Decimal = clsRBS_NoteProfiles.Preview_Width
        Dim height As Decimal = CDec(cbbHeight.SelectedItem)
        Dim profileName As String = clsRBS_NoteProfiles.Get_Profile_Name(width, height)
        Dim profile As RBSNoteProfilePreview = _profiles.FirstOrDefault(Function(item) item.Name = profileName)
        If profile Is Nothing Then
            Return
        End If
        SaveActiveProfilePlacements()
        _activeProfile = profile
        _settings = profile.Settings
        LoadActiveProfilePlacements()
        lblSectionSize.Text = "H = " & height.ToString("0") & " mm · B giả lập = 300 mm"
        Apply_Preview_Size()
        _isPreviewInitialized = False
        DrawPreview()
        If _selectedNoteLabel >= 0 Then
            SelectNoteGroup(_selectedNoteLabel)
        End If
    End Sub

    ''' <summary>
    ''' Sao chép các vị trí đang chỉnh sửa vào bản nháp của cấu hình được chọn.
    ''' </summary>
    Private Sub SaveActiveProfilePlacements()
        If _activeProfile Is Nothing Then
            Return
        End If
        _activeProfile.Placements.Clear()
        For Each item As KeyValuePair(Of Integer, cSTR_RBS_NotePlacement) In SYS_RBS_Note_Placements
            _activeProfile.Placements.Add(item.Key, ClonePlacement(item.Value))
        Next
    End Sub

    ''' <summary>
    ''' Nạp bản sao các vị trí của cấu hình đang chọn vào trạng thái vẽ ghi chú.
    ''' </summary>
    Private Sub LoadActiveProfilePlacements()
        SYS_RBS_Note_Placements.Clear()
        If _activeProfile Is Nothing Then
            Return
        End If
        For Each item As KeyValuePair(Of Integer, cSTR_RBS_NotePlacement) In _activeProfile.Placements
            SYS_RBS_Note_Placements.Add(item.Key, ClonePlacement(item.Value))
        Next
    End Sub

    ''' <summary>
    ''' Sao chép phía đặt, vùng, dòng và khoảng cách để chỉnh sửa không ảnh hưởng cấu hình nguồn.
    ''' </summary>
    Private Function ClonePlacement(source As cSTR_RBS_NotePlacement) As cSTR_RBS_NotePlacement
        Dim result As New cSTR_RBS_NotePlacement()
        result.Side = source.Side
        result.Zone = source.Zone
        result.RowIndex = source.RowIndex
        result.ColumnDistanceFactor = source.ColumnDistanceFactor
        Return result
    End Function

    ''' <summary>
    ''' Dựng lại mặt cắt đúng kích thước đã chọn, dùng số thanh và thép cấu tạo từ thiết lập hiện hành.
    ''' </summary>
    Private Sub Apply_Preview_Size()
        If _activeProfile Is Nothing Then
            Return
        End If
        Dim width As Decimal = Decimal.Parse(_activeProfile.BMin)
        Dim height As Decimal = Decimal.Parse(_activeProfile.HMin)
        SYS_RBS_Section_Info = clsRBS_NoteProfiles.Create_Preview_Section(width, height)
    End Sub

    ''' <summary>Sắp xếp bản nháp của mọi mức H khi mở view; chỉ nút Lưu mới ghi thay đổi vào tệp.</summary>
    Private Sub Prepare_Profile_Layouts()
        Dim selectedProfile As RBSNoteProfilePreview = _activeProfile
        Try
            For Each profile As RBSNoteProfilePreview In _profiles
                _activeProfile = profile
                _settings = profile.Settings
                LoadActiveProfilePlacements()
                Apply_Preview_Size()
                Dim drawing As KCS_DrawingObjectData = BuildPreviewDrawing()
                If msg_error.Count > 0 Then
                    _loadErrorMessages.Add(profile.Name & ": " & String.Join("; ", msg_error))
                Else
                    SaveActiveProfilePlacements()
                End If
            Next
        Finally
            _activeProfile = selectedProfile
            _settings = selectedProfile.Settings
            LoadActiveProfilePlacements()
            Apply_Preview_Size()
        End Try
    End Sub

    ''' <summary>
    ''' Đưa thuộc tính của nhóm ghi chú đang chọn lên các ô chỉnh sửa.
    ''' </summary>
    Private Sub LoadSelectedNoteSetting()
        Dim groupName As String = _selectedGroupName
        If String.IsNullOrWhiteSpace(groupName) Then
            Return
        End If
        Dim setting As RBSNotePositionPreview = _settings(groupName)
        _isLoading = True
        cbbTextSide.SelectedItem = setting.TextSide
        cbbVerticalPosition.SelectedItem = setting.VerticalPosition
        txtHorizontalFactor.Text = setting.HorizontalFactor.ToString("0.##")
        txtVerticalFactor.Text = setting.VerticalFactor.ToString("0.##")
        _isLoading = False
    End Sub

    ''' <summary>
    ''' Áp dụng lựa chọn ngay; ô số chỉ áp dụng khi rời ô hoặc Enter để không ghi đè chuỗi đang nhập.
    ''' </summary>
    Private Sub Editor_Changed(sender As Object, e As EventArgs)
        If _isLoading Then
            Return
        End If
        Dim groupName As String = _selectedGroupName
        If String.IsNullOrWhiteSpace(groupName) Then
            Return
        End If
        Dim setting As RBSNotePositionPreview = _settings(groupName)
        setting.TextSide = ReadSelectedText(cbbTextSide, setting.TextSide)
        setting.VerticalPosition = ReadSelectedText(cbbVerticalPosition, setting.VerticalPosition)
        setting.HorizontalFactor = ReadDecimal(txtHorizontalFactor.Text, setting.HorizontalFactor)
        setting.VerticalFactor = ReadDecimal(txtVerticalFactor.Text, setting.VerticalFactor)
        SaveSettingToPlacement(setting)
        DrawPreview()
    End Sub

    ''' <summary>
    ''' Đọc giá trị combobox đang chọn hoặc giữ giá trị trước đó khi chưa có lựa chọn.
    ''' </summary>
    Private Function ReadSelectedText(editor As ComboBox, fallback As String) As String
        If editor.SelectedItem Is Nothing Then
            Return fallback
        End If
        Return CStr(editor.SelectedItem)
    End Function

    ''' <summary>
    ''' Đọc số thập phân từ ô nhập, dùng giá trị trước đó nếu nội dung chưa hợp lệ.
    ''' </summary>
    Private Function ReadDecimal(textValue As String, fallback As Decimal) As Decimal
        Dim result As Decimal
        If Decimal.TryParse(textValue, result) Then
            Return result
        End If
        Return fallback
    End Function

    ''' <summary>
    ''' Dựng mặt cắt và lưới dòng, cập nhật DrawingVisual và giữ viewport sau lần hiển thị đầu tiên.
    ''' </summary>
    Private Sub DrawPreview()
        If Not _isViewLoaded Then
            Return
        End If
        If mainDrawingVisual Is Nothing Then
            Return
        End If
        If SYS_RBS_Section_Info Is Nothing Then
            Return
        End If
        If SYS_RBS_Section_Info.DrawingConfig Is Nothing Then
            Return
        End If

        Dim drawing As KCS_DrawingObjectData = BuildPreviewDrawing()
        If msg_error.Count > 0 Then
            mainDrawingVisual.SYS_DrawingObjectData.Clear()
            CancelNoteSelection()
            _isSynchronizingNoteSelection = True
            cbbNoteGroup.ItemsSource = New List(Of KeyValuePair(Of Integer, String))()
            _isSynchronizingNoteSelection = False
            ToastService.Show(Me, String.Join(Environment.NewLine, msg_error.Distinct()), ToastService.ENUM_ToastType.Warning)
            Return
        End If
        SaveActiveProfilePlacements()
        If _selectedNoteLabel >= 0 Then
            LoadPlacementIntoSetting()
            LoadSelectedNoteSetting()
        End If
        RCB_Draw_Section_Ex_Reserve_Right_Dimension_Space(drawing, 0D, Get_TextHeight(SYS_RBS_Section_Info.DrawingConfig.DrawScale))
        clsRBS_NoteLayout.Place_Title(drawing, Get_TextHeight(SYS_RBS_Section_Info.DrawingConfig.DrawScale))
        DrawPreview_Ex_Update_Note_Groups(drawing)
        AddNoteGridToDrawing(drawing)

        mainDrawingVisual.config_DrawingScale = SYS_RBS_Section_Info.DrawingConfig.DrawScale
        mainDrawingVisual.Mouse_Event = ENUM_MouseEvent.Select
        mainDrawingVisual.isMouseMovePreview = True
        mainDrawingVisual.isShow_Coordinate = False
        If Draw_Preview_Handler IsNot Nothing Then
            Draw_Preview_Handler.Invoke(mainDrawingVisual, drawing)
        Else
            mainDrawingVisual.Set_DrawingObjectData(clsRCB_DrawingXData.Create_Preview_Drawing(drawing))
        End If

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
        DrawSelectedNoteHighlight()
    End Sub

    ''' <summary>
    ''' Chỉ cho chọn các nhóm ghi chú có thanh thực sự xuất hiện trên mặt cắt mẫu hiện tại.
    ''' </summary>
    Private Sub DrawPreview_Ex_Update_Note_Groups(drawing As KCS_DrawingObjectData)
        Dim visibleLabels As New HashSet(Of Integer)()
        For Each drawingObject As cSTR_DrawingObject In drawing
            If drawingObject.indentify_data IsNot Nothing Then
                visibleLabels.Add(drawingObject.indentify_data.object_part_id)
            End If
        Next
        Dim choices As New List(Of KeyValuePair(Of Integer, String))()
        For Each choice As KeyValuePair(Of Integer, String) In GetNoteGroupChoices()
            If visibleLabels.Contains(choice.Key) Then
                choices.Add(choice)
            End If
        Next
        _isSynchronizingNoteSelection = True
        cbbNoteGroup.ItemsSource = choices
        cbbNoteGroup.SelectedValue = _selectedNoteLabel
        _isSynchronizingNoteSelection = False
        If Not visibleLabels.Contains(_selectedNoteLabel) Then
            CancelNoteSelection()
        End If
    End Sub

#Region "Helper"

    ''' <summary>
    ''' Ghép các phần mặt cắt mẫu để thể hiện đủ ghi chú thép trên, dưới, đai và con kê.
    ''' </summary>
    Private Function BuildPreviewDrawing() As KCS_DrawingObjectData
        msg_error.Clear()
        Dim textHeight As Decimal = Get_TextHeight(SYS_RBS_Section_Info.DrawingConfig.DrawScale)
        Dim sectionHeight As Decimal = SYS_RBS_Section_Info.Section.H * SYS_RBS_Section_Info.ScaleFactor
        For attempt As Integer = 1 To 16
            Dim drawing As KCS_DrawingObjectData = BuildPreviewDrawing_Ex_Render()
            If msg_error.Count > 0 Then
                Return New KCS_DrawingObjectData()
            End If
            If Not clsRBS_NoteProfiles.Arrange_Notes(drawing, SYS_RBS_Note_Placements, textHeight, sectionHeight, _selectedNoteLabel, _selectedNoteLabel < 0) Then
                Return drawing
            End If
        Next
        msg_error.Add("Không tìm được bố trí ghi chú không va chạm cho chiều cao đang chọn.")
        Return New KCS_DrawingObjectData()
    End Function

    ''' <summary>Dựng lại đủ hình học và đường dẫn từ các vị trí ghi chú của bản nháp hiện tại.</summary>
    Private Function BuildPreviewDrawing_Ex_Render() As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        Dim info As cSTR_RBS_Section_Info = SYS_RBS_Section_Info
        Dim originalInfo As cSTR_RBS_Section_Info = info
        Dim originalKeepTemplatePositions As Boolean = SYS_RBS_Keep_Note_Template_Positions
        Try
            Dim numberedSections = clsRBS_RebarMarks.Create_Numbered_Sections(info)
            info = numberedSections(0)
            info.ScaleFactor = clsFunc_RBS.Get_Section_Scale_Factor(info.DrawingConfig.DrawScale)
            SYS_RBS_Section_Info = info
            SYS_RBS_Keep_Note_Template_Positions = True
            info.IsEndSection = True
            If Not AddPreviewDrawingPart(drawing, RCB_Draw_Section_Ex_Border(0, 0)) Then
                Return New KCS_DrawingObjectData()
            End If
            If Not AddPreviewDrawingPart(drawing, RCB_Draw_Section_Ex_Stirrup(0, 0)) Then
                Return New KCS_DrawingObjectData()
            End If
            If Not AddPreviewDrawingPart(drawing, RCB_Draw_Section_Ex_Rebar_Node(0, 0, drawing)) Then
                Return New KCS_DrawingObjectData()
            End If
            If Not AddPreviewDrawingPart(drawing, RCB_Draw_Section_Ex_CONKE(0, 0, drawing)) Then
                Return New KCS_DrawingObjectData()
            End If
            If Not AddPreviewDrawingPart(drawing, RCB_Draw_Section_Ex_Mid_Typical(0, 0, drawing)) Then
                Return New KCS_DrawingObjectData()
            End If

            If numberedSections.Count > 1 Then
                info = numberedSections(1)
                SYS_RBS_Section_Info = info
            End If
            If Not AddPreviewDrawingPart(drawing, RCB_Draw_Section_Ex_Add_Bottom_M_Bar(0, 0, drawing)) Then
                Return New KCS_DrawingObjectData()
            End If
            If Not AddPreviewDrawingPart(drawing, RCB_Draw_Section_Ex_Add_Bottom_K_Bar(0, 0, drawing)) Then
                Return New KCS_DrawingObjectData()
            End If
            If Not AddPreviewDrawingPart(drawing, RCB_Draw_Section_Ex_Add_Bottom_K3_Bar(0, 0, drawing)) Then
                Return New KCS_DrawingObjectData()
            End If
            If Not AddPreviewDrawingPart(drawing, RCB_Draw_Section_Ex_CONKE(0, 0, drawing)) Then
                Return New KCS_DrawingObjectData()
            End If
            If Not AddPreviewDrawingPart(drawing, RCB_Draw_Section_Ex_TCK(0, 0)) Then
                Return New KCS_DrawingObjectData()
            End If
        Finally
            SYS_RBS_Section_Info = originalInfo
            SYS_RBS_Keep_Note_Template_Positions = originalKeepTemplatePositions
        End Try
        Return drawing
    End Function

    ''' <summary>
    ''' Ghép một phần bản vẽ vào preview nếu quá trình dựng phần đó không báo lỗi.
    ''' </summary>
    Private Function AddPreviewDrawingPart(drawing As KCS_DrawingObjectData, part As KCS_DrawingObjectData) As Boolean
        If msg_error.Count > 0 Then
            Return False
        End If
        drawing.AddRange(part)
        Return True
    End Function

#End Region

    ''' <summary>
    ''' Đọc mã cụm ghi chú được pick trên bản vẽ và chọn nhóm chỉnh sửa tương ứng.
    ''' </summary>
    Private Sub mainDrawingVisual_Object_Selected(selectedList As List(Of cSTR_DrawingObject_IndentifyData), selectMode As ENUM_SelectMode, mouseButton As MouseButton)
        If selectedList Is Nothing OrElse selectedList.Count = 0 Then
            Return
        End If
        Dim selectedIdentity As cSTR_DrawingObject_IndentifyData = selectedList(0)
        SelectNoteGroup(selectedIdentity.object_part_id)
    End Sub

    ''' <summary>
    ''' Đồng bộ lựa chọn nhóm ghi chú từ danh sách khi người dùng chủ động thay đổi.
    ''' </summary>
    Private Sub cbbNoteGroup_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
        If _isLoading OrElse _isSynchronizingNoteSelection Then
            Return
        End If
        If cbbNoteGroup.SelectedItem Is Nothing Then
            Return
        End If
        Dim selectedGroup As KeyValuePair(Of Integer, String) = CType(cbbNoteGroup.SelectedItem, KeyValuePair(Of Integer, String))
        SelectNoteGroup(selectedGroup.Key)
    End Sub

    ''' <summary>
    ''' Chọn một nhóm ghi chú, nạp thuộc tính và highlight toàn bộ cụm trên preview.
    ''' </summary>
    Private Sub SelectNoteGroup(labelNumber As Integer)
        Dim groupName As String = GetNoteGroupName(labelNumber)
        If String.IsNullOrWhiteSpace(groupName) Then
            Return
        End If
        _selectedNoteLabel = labelNumber
        _selectedGroupName = groupName
        _isSynchronizingNoteSelection = True
        cbbNoteGroup.SelectedValue = labelNumber
        _isSynchronizingNoteSelection = False
        Dim displayLabel As Integer = labelNumber
        If labelNumber = RBS_NoteGroup_HungBarBottom Then
            displayLabel = 14
        End If
        lblSelectedNote.Text = displayLabel & " - " & groupName
        LoadPlacementIntoSetting()
        LoadSelectedNoteSetting()
        DrawSelectedNoteHighlight()
    End Sub

    ''' <summary>
    ''' Thu gom và tô nổi các đối tượng thuộc nhóm ghi chú đang chọn trong DrawingVisual.
    ''' </summary>
    Private Sub DrawSelectedNoteHighlight()
        mainDrawingVisual.SYS_PreviewObjectData.Clear()
        mainDrawingVisual.SYS_PreviewVisual.Clear()
        If _selectedNoteLabel < 0 Then
            Return
        End If
        For Each drawingObject As cSTR_DrawingObject In mainDrawingVisual.SYS_DrawingObjectData
            If Not drawingObject.is_ForSelectObject OrElse drawingObject.indentify_data Is Nothing Then
                Continue For
            End If
            If drawingObject.indentify_data.object_type <> ENUM_ElementType.Beam Then
                Continue For
            End If
            If drawingObject.indentify_data.object_part_id = _selectedNoteLabel Then
                mainDrawingVisual.SYS_PreviewObjectData.Add(drawingObject)
            End If
        Next
        mainDrawingVisual.SYS_PreviewVisual.Draw(mainDrawingVisual.SYS_PreviewObjectData)
    End Sub

    ''' <summary>
    ''' Chuyển vị trí đang vẽ thành các giá trị phía đặt, vùng, khoảng cách và dòng cho giao diện.
    ''' </summary>
    Private Sub LoadPlacementIntoSetting()
        Dim setting As RBSNotePositionPreview = _settings(_selectedGroupName)
        Dim placement As cSTR_RBS_NotePlacement = GetNotePlacement(_selectedNoteLabel)
        If placement.Side = ENUM_RBS_NoteSide.Left Then
            setting.TextSide = "Bên trái"
        Else
            setting.TextSide = "Bên phải"
        End If
        If placement.Zone = ENUM_RBS_NoteZone.Top Then
            setting.VerticalPosition = "Phía trên"
        ElseIf placement.Zone = ENUM_RBS_NoteZone.Bottom Then
            setting.VerticalPosition = "Phía dưới"
        Else
            setting.VerticalPosition = "Giữa"
        End If
        setting.HorizontalFactor = placement.ColumnDistanceFactor
        setting.VerticalFactor = GetGlobalRowNumber(placement.Zone, placement.RowIndex)
    End Sub

    ''' <summary>
    ''' Áp dụng riêng vị trí nhóm đang chỉnh; chỉ truyền lượng dịch cho chuỗi thép chính sát nhau và cùng hướng.
    ''' </summary>
    Private Sub SaveSettingToPlacement(setting As RBSNotePositionPreview)
        Dim placement As New cSTR_RBS_NotePlacement()
        If SYS_RBS_Note_Placements.ContainsKey(_selectedNoteLabel) Then
            placement = SYS_RBS_Note_Placements(_selectedNoteLabel)
        End If
        Dim previousPlacement As cSTR_RBS_NotePlacement = ClonePlacement(placement)
        If setting.TextSide = "Bên phải" Then
            placement.Side = ENUM_RBS_NoteSide.Right
        Else
            placement.Side = ENUM_RBS_NoteSide.Left
        End If
        If setting.VerticalPosition = "Phía trên" Then
            placement.Zone = ENUM_RBS_NoteZone.Top
        ElseIf setting.VerticalPosition = "Phía dưới" Then
            placement.Zone = ENUM_RBS_NoteZone.Bottom
        Else
            placement.Zone = ENUM_RBS_NoteZone.Middle
        End If
        Dim requestedGlobalRow As Integer = Math.Max(1, CInt(Math.Round(setting.VerticalFactor)))
        Dim selectedGlobalRow As Integer = ClampGlobalRowToZone(placement.Zone, requestedGlobalRow)
        SetPlacementRowFromGlobalRow(placement, selectedGlobalRow)
        placement.ColumnDistanceFactor = Math.Max(2, setting.HorizontalFactor)
        SYS_RBS_Note_Placements(_selectedNoteLabel) = placement
        Dim textHeight As Decimal = Get_TextHeight(SYS_RBS_Section_Info.DrawingConfig.DrawScale)
        Dim sectionHeight As Decimal = SYS_RBS_Section_Info.Section.H * SYS_RBS_Section_Info.ScaleFactor
        clsRBS_NoteProfiles.Shift_Note_Chain(mainDrawingVisual.SYS_DrawingObjectData, SYS_RBS_Note_Placements, _selectedNoteLabel, previousPlacement, sectionHeight, textHeight)
    End Sub

    ''' <summary>
    ''' Dựng toàn bộ đường dòng và số thứ tự vào bản vẽ xem trước mà không xuất sang CAD.
    ''' </summary>
    Private Sub AddNoteGridToDrawing(drawing As KCS_DrawingObjectData)
        Dim drawingBounds As Rect = Rect.Empty
        For Each drawingObject As cSTR_DrawingObject In drawing
            Dim objectBounds As Rect = drawingObject.Get_Bounds()
            If Not objectBounds.IsEmpty Then
                drawingBounds.Union(objectBounds)
            End If
        Next

        If drawingBounds.IsEmpty Then
            Return
        End If

        Dim textHeight As Decimal = Get_TextHeight(SYS_RBS_Section_Info.DrawingConfig.DrawScale)
        Dim sectionHeight As Decimal = SYS_RBS_Section_Info.Section.H * SYS_RBS_Section_Info.ScaleFactor
        Dim middleRowCount As Integer = Math.Max(1, CInt(Math.Floor(sectionHeight / textHeight)))
        Dim totalRowCount As Integer = 18 + middleRowCount
        Dim firstRowY As Decimal = 9.2 * textHeight
        Dim gridLeft As Decimal = CDec(drawingBounds.Left) - 2 * textHeight
        Dim gridRight As Decimal = CDec(drawingBounds.Right) + 2 * textHeight
        Dim rowNumberX As Decimal = gridLeft - 0.5 * textHeight

        For globalRow As Integer = 1 To totalRowCount
            Dim worldY As Decimal = firstRowY - (globalRow - 1) * textHeight
            Dim gridLine As cSTR_DrawingLine = DirectCast(drawing.Add_Line(gridLeft, worldY, gridRight, worldY, ENUM_DrawingObjectLayer.KHONG_IN), cSTR_DrawingLine)
            gridLine.stroke_color = ENUM_Color.DimGray
            gridLine.line_type = ENUM_LineType.Dash
            gridLine.line_thickness = ENUM_LineThickness.Thin
            gridLine.is_ForSelectObject = False
            gridLine.is_NotForCAD = True
            gridLine.order_id = -10

            Dim rowNumberPoint As New cSTR_Point(rowNumberX, worldY)
            Dim rowNumber As cSTR_DrawingText = DirectCast(drawing.Add_Text(rowNumberPoint, globalRow.ToString(), 0.55 * textHeight, 0, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.KHONG_IN), cSTR_DrawingText)
            rowNumber.stroke_color = ENUM_Color.DimGray
            rowNumber.width_factor = 0.8
            rowNumber.is_ForSelectObject = False
            rowNumber.is_NotForCAD = True
            rowNumber.order_id = -9
        Next
    End Sub

    ''' <summary>
    ''' Zoom bản vẽ tại vị trí chuột và cập nhật highlight cụm ghi chú đang chọn.
    ''' </summary>
    Private Sub mainDrawingVisual_PreviewMouseWheel(sender As Object, e As MouseWheelEventArgs)
        Dim mousePosition As Point = e.GetPosition(mainDrawingVisual)
        If e.Delta > 0 Then
            mainDrawingVisual.SYS_Viewport.ZoomIn(mousePosition)
        Else
            mainDrawingVisual.SYS_Viewport.ZoomOut(mousePosition)
        End If
        mainDrawingVisual.Draw(False)
        DrawSelectedNoteHighlight()
        e.Handled = True
    End Sub

    ''' <summary>
    ''' Bắt đầu pan bằng chuột giữa hoặc zoom extents khi nhấp đúp chuột giữa.
    ''' </summary>
    Private Sub mainDrawingVisual_PreviewMouseDown(sender As Object, e As MouseButtonEventArgs)
        If e.ChangedButton <> MouseButton.Middle Then
            Return
        End If
        If e.ClickCount = 2 Then
            mainDrawingVisual.SYS_Viewport.ZoomExtents(mainDrawingVisual.SYS_DrawingObjectData)
            mainDrawingVisual.Draw(False)
            DrawSelectedNoteHighlight()
            e.Handled = True
            Return
        End If
        _isPreviewPanning = True
        _panStartScreen = e.GetPosition(mainDrawingVisual)
        mainDrawingVisual.SYS_Viewport.Start_Pan()
        mainDrawingVisual.CaptureMouse()
        e.Handled = True
    End Sub

    ''' <summary>
    ''' Cập nhật vị trí viewport khi người dùng đang pan bằng chuột giữa.
    ''' </summary>
    Private Sub mainDrawingVisual_PreviewMouseMove(sender As Object, e As MouseEventArgs)
        If Not _isPreviewPanning OrElse e.MiddleButton <> MouseButtonState.Pressed Then
            Return
        End If
        Dim currentPosition As Point = e.GetPosition(mainDrawingVisual)
        mainDrawingVisual.SYS_Viewport.Pan(_panStartScreen, currentPosition)
        mainDrawingVisual.Draw(False)
        DrawSelectedNoteHighlight()
        e.Handled = True
    End Sub

    ''' <summary>
    ''' Kết thúc thao tác pan và trả quyền bắt chuột cho giao diện.
    ''' </summary>
    Private Sub mainDrawingVisual_PreviewMouseUp(sender As Object, e As MouseButtonEventArgs)
        If e.ChangedButton <> MouseButton.Middle OrElse Not _isPreviewPanning Then
            Return
        End If
        _isPreviewPanning = False
        mainDrawingVisual.ReleaseMouseCapture()
        e.Handled = True
    End Sub

    ''' <summary>
    ''' Chuyển dòng trong vùng trên, giữa hoặc dưới thành số dòng liên tục của lưới.
    ''' </summary>
    Private Function GetGlobalRowNumber(zone As ENUM_RBS_NoteZone, localRow As Integer) As Integer
        Dim middleRowCount As Integer = GetMiddleRowCountForPreview()
        If zone = ENUM_RBS_NoteZone.Top Then
            Return localRow
        End If
        If zone = ENUM_RBS_NoteZone.Middle Then
            Return 9 + localRow
        End If
        Return 9 + middleRowCount + localRow
    End Function

    ''' <summary>
    ''' Chuyển số dòng liên tục sang dòng cục bộ trong vùng đặt ghi chú.
    ''' </summary>
    Private Function GetLocalRowNumber(zone As ENUM_RBS_NoteZone, globalRow As Integer) As Integer
        Dim middleRowCount As Integer = GetMiddleRowCountForPreview()
        If zone = ENUM_RBS_NoteZone.Top Then
            Return Math.Min(9, globalRow)
        End If
        If zone = ENUM_RBS_NoteZone.Middle Then
            Return Math.Max(1, Math.Min(middleRowCount, globalRow - 9))
        End If
        Return Math.Max(1, globalRow - 9 - middleRowCount)
    End Function

    ''' <summary>
    ''' Xác định vùng và dòng cục bộ của ghi chú từ số dòng liên tục người dùng nhập.
    ''' </summary>
    Private Sub SetPlacementRowFromGlobalRow(placement As cSTR_RBS_NotePlacement, globalRow As Integer)
        Dim middleRowCount As Integer = GetMiddleRowCountForPreview()
        If globalRow <= 9 Then
            placement.Zone = ENUM_RBS_NoteZone.Top
            placement.RowIndex = globalRow
            Return
        End If
        If globalRow <= 9 + middleRowCount Then
            placement.Zone = ENUM_RBS_NoteZone.Middle
            placement.RowIndex = globalRow - 9
            Return
        End If
        placement.Zone = ENUM_RBS_NoteZone.Bottom
        placement.RowIndex = globalRow - 9 - middleRowCount
    End Sub

    ''' <summary>
    ''' Giới hạn số dòng nhập theo vùng trên, giữa hoặc dưới đang được chọn.
    ''' </summary>
    Private Function ClampGlobalRowToZone(zone As ENUM_RBS_NoteZone, globalRow As Integer) As Integer
        Dim middleRowCount As Integer = GetMiddleRowCountForPreview()
        If zone = ENUM_RBS_NoteZone.Top Then
            Return Math.Max(1, Math.Min(9, globalRow))
        End If
        If zone = ENUM_RBS_NoteZone.Middle Then
            Dim firstMiddleRow As Integer = 10
            Dim lastMiddleRow As Integer = 9 + middleRowCount
            Return Math.Max(firstMiddleRow, Math.Min(lastMiddleRow, globalRow))
        End If
        Dim firstBottomRow As Integer = 10 + middleRowCount
        Return Math.Max(firstBottomRow, globalRow)
    End Function

    ''' <summary>
    ''' Tính số dòng trong chiều cao mặt cắt theo đúng một chiều cao chữ cho mỗi dòng.
    ''' </summary>
    Private Function GetMiddleRowCountForPreview() As Integer
        Dim textHeight As Decimal = Get_TextHeight(SYS_RBS_Section_Info.DrawingConfig.DrawScale)
        Dim sectionHeight As Decimal = SYS_RBS_Section_Info.Section.H * SYS_RBS_Section_Info.ScaleFactor
        Return Math.Max(1, CInt(Math.Floor(sectionHeight / textHeight)))
    End Function

    ''' <summary>
    ''' Trả tên tiếng Việt của nhóm ghi chú từ mã ngữ nghĩa của lớp thép hoặc cốt đai.
    ''' </summary>
    Private Function GetNoteGroupName(labelNumber As Integer) As String
        Select Case labelNumber
            Case 1
                Return "Cốt đai chính"
            Case 2
                Return "Cốt đai bổ sung"
            Case 3
                Return "Thép chủ trên"
            Case 4
                Return "Thép chủ dưới"
            Case 5
                Return "Gia cường lớp 1 trên"
            Case 6
                Return "Gia cường lớp 1 dưới"
            Case 7
                Return "Thép K trên (lớp 2)"
            Case 8
                Return "Thép K dưới (lớp 2)"
            Case 9
                Return "Thép K3 trên (lớp 3)"
            Case 10
                Return "Thép K3 dưới (lớp 3)"
            Case 12
                Return "Thép hông"
            Case 13
                Return "Thép chống phình"
            Case RBS_NoteGroup_HungBarTop
                Return "Con kê trên"
            Case RBS_NoteGroup_HungBarBottom
                Return "Con kê dưới"
            Case Else
                Return String.Empty
        End Select
    End Function

    ''' <summary>Xử lý sự kiện Click của btnCloseDialog qua luồng xử lý chung hiện có.</summary>
    Private Sub btnCloseDialog_Click(sender As Object, e As RoutedEventArgs)
        Close_View(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnClose qua luồng xử lý chung hiện có.</summary>
    Private Sub btnClose_Click(sender As Object, e As RoutedEventArgs)
        Close_View(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbTextSide qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbTextSide_SelectionChanged(sender As Object, e As EventArgs)
        Editor_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện SelectionChanged của cbbVerticalPosition qua luồng xử lý chung hiện có.</summary>
    Private Sub cbbVerticalPosition_SelectionChanged(sender As Object, e As EventArgs)
        Editor_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện LostKeyboardFocus của txtHorizontalFactor qua luồng xử lý chung hiện có.</summary>
    Private Sub txtHorizontalFactor_LostKeyboardFocus(sender As Object, e As EventArgs)
        Editor_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện LostKeyboardFocus của txtVerticalFactor qua luồng xử lý chung hiện có.</summary>
    Private Sub txtVerticalFactor_LostKeyboardFocus(sender As Object, e As EventArgs)
        Editor_Changed(sender, e)
    End Sub
End Class

Public Class RBSNoteProfilePreview
    Public Property Name As String
    Public Property SizeDescription As String
    Public Property BMin As String
    Public Property BMax As String
    Public Property HMin As String
    Public Property HMax As String
    Public ReadOnly Property Settings As New Dictionary(Of String, RBSNotePositionPreview)()
    Public ReadOnly Property Placements As New Dictionary(Of Integer, cSTR_RBS_NotePlacement)()

    ''' <summary>
    ''' Khởi tạo cấu hình xem trước với tên và một cặp kích thước B × H tương ứng.
    ''' </summary>
    Public Sub New(profileName As String, bMinValue As String, bMaxValue As String, hMinValue As String, hMaxValue As String)
        Name = profileName
        BMin = bMinValue
        BMax = bMaxValue
        HMin = hMinValue
        HMax = hMaxValue
        UpdateSizeDescription()
    End Sub

    ''' <summary>
    ''' Hiển thị đúng một cặp bề rộng và chiều cao của cấu hình ghi chú.
    ''' </summary>
    Public Sub UpdateSizeDescription()
        SizeDescription = "B: " & BMin & " · H: " & HMin & " mm"
    End Sub
End Class

Public Class RBSNotePositionPreview
    Public Property TextSide As String
    Public Property VerticalPosition As String
    Public Property HorizontalFactor As Decimal
    Public Property VerticalFactor As Decimal
    Public Property RowSpacingFactor As Decimal
    Public Property LeaderType As String
    Public Property MergeSameNote As Boolean
End Class
