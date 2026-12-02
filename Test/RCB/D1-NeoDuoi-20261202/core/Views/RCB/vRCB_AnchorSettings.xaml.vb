Imports System.Collections.Generic
Imports System.Globalization
Imports System.Linq
Imports kcs_common.clsSYS_TYPE
Imports kcs_common_wpf
Imports kcs_rcb_core.clsSYS_VAR
Imports PreviewCanvas = kcs_common_wpf.clsCanvas_v2

Public Class vRCB_AnchorSettings
    ''' <summary>Bản sao thiết lập neo đang được chỉnh sửa trong hộp thoại.</summary>
    Private _settings As cSTR_RCB_AnchorSettings
    ''' <summary>Bản sao thiết lập cắt chẵn chiều dài thép đang được chỉnh sửa.</summary>
    Private _rebarLengthSettings As cSTR_RCB_RebarLengthSettings
    ''' <summary>Bản sao các tùy chọn hiển thị mặt đứng, DIM, trục và tên mặt cắt.</summary>
    Private _miscSettings As cSTR_RCB_MiscSettings
    Private _cutRebar As Nullable(Of Boolean)
    Private _mainTop As Integer
    Private _mainTop2 As Integer
    Private _mainTop3 As Integer
    Private _mainBottom As Integer
    Private _mainBottom2 As Integer
    Private _mainBottom3 As Integer
    Private _middleBarHeightLimit As Integer
    Private _middleBarDiameter As Integer
    Private _middleBarSpacing As Integer
    Private _middleBarEmbedLength As Integer
    Private _middleBarMode As ENUM_MidBarMode
    Private _middleStirrupDiameter As Integer
    Private _middleStirrupSpacing As Integer
    Private _hungBarType As ENUM_Typical_Hungbar_Rebar
    Private _hungBarRebarDiameter As Integer
    Private _hungBarRebarSpacing As Integer
    Private _hungBarStirrupDiameter As Integer
    Private _hungBarStirrupSpacing As Integer
    Private _isLoaded As Boolean
    Private ReadOnly msg_error As New List(Of String)()

    Public ReadOnly Property Settings As cSTR_RCB_AnchorSettings
        Get
            Return _settings
        End Get
    End Property

    Public ReadOnly Property RebarLengthSettings As cSTR_RCB_RebarLengthSettings
        Get
            Return _rebarLengthSettings
        End Get
    End Property

    Public ReadOnly Property MiscSettings As cSTR_RCB_MiscSettings
        Get
            Return _miscSettings
        End Get
    End Property

    Public ReadOnly Property CutRebar As Nullable(Of Boolean)
        Get
            Return _cutRebar
        End Get
    End Property

    ''' <summary>
    ''' Ghi tỷ lệ mặt đứng, tỷ lệ mặt cắt ngang và thiết lập tỷ lệ tách thép vào bản sao cấu hình chung.
    ''' </summary>
    Public Sub ApplyDrawScale(configSettings As cSTR_Config_Settings)
        If configSettings Is Nothing Then
            Return
        End If
        Dim drawScale As Integer
        Dim sectionDrawScale As Integer
        Dim detachedBarsScale As Integer
        If Not Integer.TryParse(txtMiscDrawScale.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, drawScale) OrElse drawScale <= 0 Then Return
        If Not Integer.TryParse(txtMiscSectionDrawScale.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, sectionDrawScale) OrElse sectionDrawScale <= 0 Then Return
        If Not Integer.TryParse(txtMiscDetachedLongitudinalBarsScale.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, detachedBarsScale) OrElse detachedBarsScale <= 0 Then Return
        configSettings.DrawScale = drawScale
        configSettings.SectionDrawScale = sectionDrawScale
        configSettings.UseDetachedLongitudinalBarsDefault = chkUseDetachedLongitudinalBarsDefault.IsChecked.GetValueOrDefault()
        configSettings.DetachedLongitudinalBarsScale = detachedBarsScale
    End Sub

    Public ReadOnly Property MainTop As Integer
        Get
            Return _mainTop
        End Get
    End Property

    Public ReadOnly Property MainTop2 As Integer
        Get
            Return _mainTop2
        End Get
    End Property

    Public ReadOnly Property MainTop3 As Integer
        Get
            Return _mainTop3
        End Get
    End Property

    Public ReadOnly Property MainBottom As Integer
        Get
            Return _mainBottom
        End Get
    End Property

    Public ReadOnly Property MainBottom2 As Integer
        Get
            Return _mainBottom2
        End Get
    End Property

    Public ReadOnly Property MainBottom3 As Integer
        Get
            Return _mainBottom3
        End Get
    End Property

    Public ReadOnly Property MiddleBarHeightLimit As Integer
        Get
            Return _middleBarHeightLimit
        End Get
    End Property

    Public ReadOnly Property MiddleBarDiameter As Integer
        Get
            Return _middleBarDiameter
        End Get
    End Property

    Public ReadOnly Property MiddleBarSpacing As Integer
        Get
            Return _middleBarSpacing
        End Get
    End Property

    Public ReadOnly Property MiddleBarEmbedLength As Integer
        Get
            Return _middleBarEmbedLength
        End Get
    End Property

    Public ReadOnly Property MiddleBarMode As ENUM_MidBarMode
        Get
            Return _middleBarMode
        End Get
    End Property

    Public ReadOnly Property MiddleStirrupDiameter As Integer
        Get
            Return _middleStirrupDiameter
        End Get
    End Property

    Public ReadOnly Property MiddleStirrupSpacing As Integer
        Get
            Return _middleStirrupSpacing
        End Get
    End Property

    Public ReadOnly Property HungBarType As ENUM_Typical_Hungbar_Rebar
        Get
            Return _hungBarType
        End Get
    End Property

    Public ReadOnly Property HungBarRebarDiameter As Integer
        Get
            Return _hungBarRebarDiameter
        End Get
    End Property

    Public ReadOnly Property HungBarRebarSpacing As Integer
        Get
            Return _hungBarRebarSpacing
        End Get
    End Property

    Public ReadOnly Property HungBarStirrupDiameter As Integer
        Get
            Return _hungBarStirrupDiameter
        End Get
    End Property

    Public ReadOnly Property HungBarStirrupSpacing As Integer
        Get
            Return _hungBarStirrupSpacing
        End Get
    End Property

    ''' <summary>
    ''' Tạo bản sao các thiết lập cốt thép, nạp editor và chọn tab được yêu cầu khi mở hộp thoại.
    ''' </summary>
    Public Sub New(configSettings As cSTR_Config_Settings, cutRebar As Nullable(Of Boolean), Optional selectedTabIndex As Integer = 0)
        InitializeComponent()
        clsRCB_WindowSize.Attach(Me)
        AddHandler SourceInitialized, AddressOf vRCB_AnchorSettings_SourceInitialized
        Dim source As cSTR_Config_Settings = configSettings
        If source Is Nothing Then
            source = New cSTR_Config_Settings()
            source.Set_Default()
        End If
        _settings = CloneAnchorSettings(source.Anchor)
        _rebarLengthSettings = CloneRebarLengthSettings(source.RebarLength)
        _miscSettings = CloneMiscSettings(source.Misc)
        rdbShowRepeatedLongitudinalINotes.IsChecked = _miscSettings.ShowRepeatedLongitudinalINotes
        rdbHideRepeatedLongitudinalINotes.IsChecked = Not _miscSettings.ShowRepeatedLongitudinalINotes
        rdbCompactRBSSectionNotes.IsChecked = _miscSettings.UseCompactRBSSectionNotes
        rdbAutomaticRBSSectionNotes.IsChecked = Not _miscSettings.UseCompactRBSSectionNotes
        _cutRebar = cutRebar
        _mainTop = source.MainTop
        _mainTop2 = source.MainTop_2
        _mainTop3 = source.MainTop_3
        _mainBottom = source.MainBottom
        _mainBottom2 = source.MainBottom_2
        _mainBottom3 = source.MainBottom_3
        _middleBarHeightLimit = source.Typical_Mid_Hd
        _middleBarDiameter = source.Typical_Mid_Fi
        _middleBarSpacing = source.Typical_Mid_A
        _middleBarEmbedLength = source.Typical_Mid_Len
        _middleBarMode = source.Typical_Mid_Mode
        _middleStirrupDiameter = source.Typical_Mid_Stirrup.Fi
        _middleStirrupSpacing = source.Typical_Mid_Stirrup.A
        _hungBarType = source.Typical_Hungbar_Rebar
        _hungBarRebarDiameter = source.Typical_Hungbar_Info_Cotthep.Fi
        _hungBarRebarSpacing = source.Typical_Hungbar_Info_Cotthep.A
        _hungBarStirrupDiameter = source.Typical_Hungbar_Info_Daimoc.Fi
        _hungBarStirrupSpacing = source.Typical_Hungbar_Info_Daimoc.A
        Dim sectionDrawScale As Integer = source.SectionDrawScale
        If sectionDrawScale <= 0 Then sectionDrawScale = source.DrawScale
        LoadEditor(source.DrawScale, sectionDrawScale)
        chkUseDetachedLongitudinalBarsDefault.IsChecked = source.UseDetachedLongitudinalBarsDefault
        txtMiscDetachedLongitudinalBarsScale.Text = source.DetachedLongitudinalBarsScale.ToString(CultureInfo.InvariantCulture)
        'Giữ chỉ số nhóm của API cũ; thứ tự danh mục trên màn hình không đổi nơi gọi đang chọn.
        Dim pages As System.Windows.Controls.RadioButton() = {rdbAnchor, rdbAdditionalBarLength, rdbMiddleBar, rdbMisc, rdbHungBar, rdbRebarLength, rdbCrossSection, rdbLongitudinalSection}
        Dim pageIndex = Math.Max(0, Math.Min(selectedTabIndex, pages.Length - 1))
        pages(pageIndex).IsChecked = True
    End Sub

    ''' <summary>Căn giữa màn hình chứa RCB khi mở, sau khi kích thước đã lưu được khôi phục theo đơn vị WPF.</summary>
    Private Sub vRCB_AnchorSettings_SourceInitialized(sender As Object, e As EventArgs)
        Dim source As PresentationSource = PresentationSource.FromVisual(Me)
        If source Is Nothing OrElse source.CompositionTarget Is Nothing Then Return

        Dim ownerWindow As Window = Owner
        If ownerWindow Is Nothing Then ownerWindow = Me
        Dim ownerHandle As IntPtr = New System.Windows.Interop.WindowInteropHelper(ownerWindow).Handle
        Dim screen As System.Windows.Forms.Screen = System.Windows.Forms.Screen.FromHandle(ownerHandle)
        Dim screenWorkArea As System.Drawing.Rectangle = screen.WorkingArea
        Dim workArea As New Rect(screenWorkArea.X, screenWorkArea.Y, screenWorkArea.Width, screenWorkArea.Height)
        workArea.Transform(source.CompositionTarget.TransformFromDevice)

        WindowStartupLocation = WindowStartupLocation.Manual
        Left = workArea.Left + (workArea.Width - Width) / 2
        Top = workArea.Top + (workArea.Height - Height) / 2
    End Sub

    ''' <summary>
    ''' Đưa thiết lập neo, cắt chẵn, chiều dài gia cường, thép chống phình, con kê và thông số hiển thị hiện tại lên các ô nhập.
    ''' </summary>
    Private Sub LoadEditor(drawScale As Integer, sectionDrawScale As Integer)
        txtProfileFactor.Text = FormatNumber(_settings.ProfileFactor)
        chkUseRuleBasedAnchorage.IsChecked = _settings.UseRuleBasedAnchorage
        txtWallTopFactor.Text = FormatNumber(_settings.WallTopFactor)
        txtWallBottomFactor.Text = FormatNumber(_settings.WallBottomFactor)
        txtColumnTopFactor.Text = FormatNumber(_settings.ColumnTopFactor)
        txtColumnBottomFactor.Text = FormatNumber(_settings.ColumnBottomFactor)
        txtSupportBeamTopFactor.Text = FormatNumber(_settings.SupportBeamTopFactor)
        txtSupportBeamBottomFactor.Text = FormatNumber(_settings.SupportBeamBottomFactor)
        txtAdditionalFactor.Text = FormatNumber(_settings.AdditionalFactor)
        txtMinimumHookLength.Text = FormatNumber(_settings.MinimumHookLength)
        rdbCantileverLayerOneOnly.IsChecked = _settings.CantileverOnlyLayerOne
        rdbCantileverAllLayers.IsChecked = Not _settings.CantileverOnlyLayerOne

        txtStockLength.Text = _rebarLengthSettings.StockLength.ToString(CultureInfo.InvariantCulture)
        txtMaxDivisor.Text = _rebarLengthSettings.MaxDivisor.ToString(CultureInfo.InvariantCulture)
        txtTolerance.Text = _rebarLengthSettings.Tolerance.ToString(CultureInfo.InvariantCulture)
        txtCustomLengths.Text = String.Join("; ", _rebarLengthSettings.CustomLengths)
        chkCutRebar.IsChecked = _cutRebar.GetValueOrDefault()
        txtMainTopDivisor.Text = _mainTop.ToString(CultureInfo.InvariantCulture)
        txtMainTopDivisor2.Text = _mainTop2.ToString(CultureInfo.InvariantCulture)
        txtMainTopDivisor3.Text = _mainTop3.ToString(CultureInfo.InvariantCulture)
        txtMainBottomDivisor.Text = _mainBottom.ToString(CultureInfo.InvariantCulture)
        txtMainBottomDivisor2.Text = _mainBottom2.ToString(CultureInfo.InvariantCulture)
        txtMainBottomDivisor3.Text = _mainBottom3.ToString(CultureInfo.InvariantCulture)
        txtMiddleBarHeightLimit.Text = _middleBarHeightLimit.ToString(CultureInfo.InvariantCulture)
        txtMiddleBarDiameter.Text = _middleBarDiameter.ToString(CultureInfo.InvariantCulture)
        txtMiddleBarSpacing.Text = _middleBarSpacing.ToString(CultureInfo.InvariantCulture)
        txtMiddleBarEmbedLength.Text = _middleBarEmbedLength.ToString(CultureInfo.InvariantCulture)
        txtMiddleStirrupDiameter.Text = _middleStirrupDiameter.ToString(CultureInfo.InvariantCulture)
        txtMiddleStirrupSpacing.Text = _middleStirrupSpacing.ToString(CultureInfo.InvariantCulture)
        rdbMiddleBarPassColumns.IsChecked = _middleBarMode = ENUM_MidBarMode.KeoDaiQuaCot
        rdbMiddleBarStopAtColumns.IsChecked = _middleBarMode = ENUM_MidBarMode.NgatTaiCot
        rdbHungBarRebar.IsChecked = _hungBarType = ENUM_Typical_Hungbar_Rebar.Cotthep
        rdbHungBarStirrup.IsChecked = _hungBarType = ENUM_Typical_Hungbar_Rebar.Daimoc
        txtHungBarRebarDiameter.Text = _hungBarRebarDiameter.ToString(CultureInfo.InvariantCulture)
        txtHungBarRebarSpacing.Text = _hungBarRebarSpacing.ToString(CultureInfo.InvariantCulture)
        txtHungBarStirrupDiameter.Text = _hungBarStirrupDiameter.ToString(CultureInfo.InvariantCulture)
        txtHungBarStirrupSpacing.Text = _hungBarStirrupSpacing.ToString(CultureInfo.InvariantCulture)
        txtMiscDrawScale.Text = drawScale.ToString(CultureInfo.InvariantCulture)
        txtMiscSectionDrawScale.Text = sectionDrawScale.ToString(CultureInfo.InvariantCulture)
        rdbStirrupNoteOnDimension.IsChecked = _miscSettings.StirrupNoteOnDimension
        rdbStirrupNoteOnElevation.IsChecked = Not _miscSettings.StirrupNoteOnDimension
        chkShowStirrupQuantity.IsChecked = _miscSettings.ShowStirrupQuantity
        chkShowElementQuantity.IsChecked = _miscSettings.ShowElementQuantity
        chkShowElementLength.IsChecked = _miscSettings.ShowElementLength
        chkShowElementScale.IsChecked = _miscSettings.ShowElementScale
        chkShowSectionScale.IsChecked = _miscSettings.ShowSectionScale
        chkInsertRebarJoinDetails.IsChecked = _miscSettings.InsertRebarJoinDetails
        chkOnlyShowNamedAxes.IsChecked = _miscSettings.OnlyShowNamedAxes
        chkShowSectionAxes.IsChecked = _miscSettings.ShowSectionAxes
        chkOnlyShowNamedSectionAxes.IsChecked = _miscSettings.ShowSectionAxes AndAlso _miscSettings.OnlyShowNamedSectionAxes.GetValueOrDefault(True)
        chkShowSupportDimensions.IsChecked = _miscSettings.ShowSupportDimensions
        rdbSectionLabelBoth.IsChecked = _miscSettings.SectionLabelPlacement = ENUM_RCB_SectionLabelPlacement.Both
        rdbSectionLabelTop.IsChecked = _miscSettings.SectionLabelPlacement = ENUM_RCB_SectionLabelPlacement.TopOnly
        rdbSectionLabelBottom.IsChecked = _miscSettings.SectionLabelPlacement = ENUM_RCB_SectionLabelPlacement.BottomOnly
        txtSectionLabelTopOffset.Text = FormatNumber(_miscSettings.SectionLabelTopOffset)
        txtSectionLabelBottomOffset.Text = FormatNumber(_miscSettings.SectionLabelBottomOffset)

        UpdateAnchorEditorState()
        _isLoaded = True
        UpdateLengthPreview()
        Draw_AdditionalBarLength_Preview(canvasSupportBarLengthPreview, {txtMainTopDivisor, txtMainTopDivisor2, txtMainTopDivisor3}, True, 0)
        Draw_AdditionalBarLength_Preview(canvasSpanBarLengthPreview, {txtMainBottomDivisor, txtMainBottomDivisor2, txtMainBottomDivisor3}, False, 0)
    End Sub

    ''' <summary>
    ''' Kiểm tra toàn bộ thiết lập cốt thép, con kê và thông số hiển thị; chỉ trả kết quả khi dữ liệu hợp lệ.
    ''' </summary>
    Private Sub btnOk_Click(sender As Object, e As RoutedEventArgs)
        Dim updatedAnchorSettings As cSTR_RCB_AnchorSettings = Nothing
        Dim updatedRebarLengthSettings As cSTR_RCB_RebarLengthSettings = Nothing
        msg_error.Clear()

        TryReadAnchorSettings(updatedAnchorSettings)
        TryReadRebarLengthSettings(updatedRebarLengthSettings, msg_error)
        TryReadAdditionalBarLengthSettings()
        TryReadMiddleBarSettings()
        TryReadHungBarSettings()
        TryReadMiscSettings()
        If msg_error.Count > 0 Then
            ToastService.Show(Me, String.Join(Environment.NewLine, msg_error.Distinct()), ToastService.ENUM_ToastType.Error)
            Return
        End If

        _settings = updatedAnchorSettings
        _rebarLengthSettings = updatedRebarLengthSettings
        _cutRebar = chkCutRebar.IsChecked.GetValueOrDefault()
        DialogResult = True
        Close()
    End Sub

    ''' <summary>
    ''' Đọc các tùy chọn từ tab thông số khác, giữ lựa chọn giao diện sáng/tối, DIM chiều cao bê tông và cách thể hiện đai.
    ''' </summary>
    Private Function TryReadMiscSettings() As Boolean
        If ReadPositiveInteger(txtMiscDrawScale.Text, "Tỷ lệ mặt đứng") <= 0 Then
            Return False
        End If
        If ReadPositiveInteger(txtMiscSectionDrawScale.Text, "Tỷ lệ mặt cắt ngang") <= 0 Then
            Return False
        End If
        If ReadPositiveInteger(txtMiscDetachedLongitudinalBarsScale.Text, "Mẫu số tỷ lệ tách thép dọc") <= 0 Then
            Return False
        End If
        Dim settings = CloneMiscSettings(_miscSettings)
        settings.ShowRepeatedLongitudinalINotes = rdbShowRepeatedLongitudinalINotes.IsChecked.GetValueOrDefault()
        settings.UseCompactRBSSectionNotes = rdbCompactRBSSectionNotes.IsChecked.GetValueOrDefault()
        settings.StirrupNoteOnDimension = rdbStirrupNoteOnDimension.IsChecked.GetValueOrDefault()
        settings.ShowStirrupQuantity = chkShowStirrupQuantity.IsChecked.GetValueOrDefault()
        settings.ShowElementQuantity = chkShowElementQuantity.IsChecked.GetValueOrDefault()
        settings.ShowElementLength = chkShowElementLength.IsChecked.GetValueOrDefault()
        settings.ShowElementScale = chkShowElementScale.IsChecked.GetValueOrDefault()
        settings.ShowSectionScale = chkShowSectionScale.IsChecked.GetValueOrDefault()
        settings.InsertRebarJoinDetails = chkInsertRebarJoinDetails.IsChecked.GetValueOrDefault()
        settings.OnlyShowNamedAxes = chkOnlyShowNamedAxes.IsChecked.GetValueOrDefault()
        settings.ShowSectionAxes = chkShowSectionAxes.IsChecked.GetValueOrDefault()
        Dim onlyNamedSectionAxes As Boolean = settings.ShowSectionAxes AndAlso chkOnlyShowNamedSectionAxes.IsChecked.GetValueOrDefault()
        If settings.OnlyShowNamedSectionAxes.HasValue OrElse Not onlyNamedSectionAxes Then
            settings.OnlyShowNamedSectionAxes = onlyNamedSectionAxes
        End If
        settings.ShowSupportDimensions = chkShowSupportDimensions.IsChecked.GetValueOrDefault()
        If rdbSectionLabelTop.IsChecked.GetValueOrDefault() Then
            settings.SectionLabelPlacement = ENUM_RCB_SectionLabelPlacement.TopOnly
        ElseIf rdbSectionLabelBottom.IsChecked.GetValueOrDefault() Then
            settings.SectionLabelPlacement = ENUM_RCB_SectionLabelPlacement.BottomOnly
        Else
            settings.SectionLabelPlacement = ENUM_RCB_SectionLabelPlacement.Both
        End If
        Dim topOffset As Decimal
        Dim bottomOffset As Decimal
        If Not TryParseNumber(txtSectionLabelTopOffset.Text, topOffset) Then
            msg_error.Add("Khoảng cách St phải là một số.")
        End If
        If Not TryParseNumber(txtSectionLabelBottomOffset.Text, bottomOffset) Then
            msg_error.Add("Khoảng cách Sb phải là một số.")
        End If
        settings.SectionLabelTopOffset = topOffset
        settings.SectionLabelBottomOffset = bottomOffset
        _miscSettings = settings
        Return msg_error.Count = 0
    End Function

    ''' <summary>Bỏ chọn điều kiện tên trục khi tắt trục mặt cắt ngang.</summary>
    Private Sub chkShowSectionAxes_Unchecked(sender As Object, e As RoutedEventArgs)
        chkOnlyShowNamedSectionAxes.IsChecked = False
    End Sub

    ''' <summary>
    ''' Đọc loại con kê cùng đường kính và khoảng cách của con kê cốt thép và cốt đai móc.
    ''' </summary>
    Private Function TryReadHungBarSettings() As Boolean
        _hungBarRebarDiameter = ReadPositiveInteger(txtHungBarRebarDiameter.Text, "Đường kính con kê bằng cốt thép")
        _hungBarRebarSpacing = ReadPositiveInteger(txtHungBarRebarSpacing.Text, "Khoảng cách con kê bằng cốt thép")
        _hungBarStirrupDiameter = ReadPositiveInteger(txtHungBarStirrupDiameter.Text, "Đường kính cốt đai móc")
        _hungBarStirrupSpacing = ReadPositiveInteger(txtHungBarStirrupSpacing.Text, "Khoảng cách cốt đai móc")
        If rdbHungBarStirrup.IsChecked.GetValueOrDefault() Then
            _hungBarType = ENUM_Typical_Hungbar_Rebar.Daimoc
        Else
            _hungBarType = ENUM_Typical_Hungbar_Rebar.Cotthep
        End If
        Return msg_error.Count = 0
    End Function

    ''' <summary>
    ''' Đọc thông số thép hông và đai chống phình; chiều dài ăn vào cột nhận số nguyên không âm, các thông số khác phải dương.
    ''' </summary>
    Private Function TryReadMiddleBarSettings() As Boolean
        _middleBarHeightLimit = ReadPositiveInteger(txtMiddleBarHeightLimit.Text, "Chiều cao dầm bắt đầu bố trí thép chống phình")
        _middleBarDiameter = ReadPositiveInteger(txtMiddleBarDiameter.Text, "Đường kính thép chống phình")
        _middleBarSpacing = ReadPositiveInteger(txtMiddleBarSpacing.Text, "Khoảng cách thép chống phình")
        If Not Integer.TryParse(txtMiddleBarEmbedLength.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, _middleBarEmbedLength) OrElse _middleBarEmbedLength < 0 Then
            msg_error.Add("Chiều dài thép chống phình ăn vào cột phải là số nguyên không âm.")
        End If
        _middleStirrupDiameter = ReadPositiveInteger(txtMiddleStirrupDiameter.Text, "Đường kính đai chống phình")
        _middleStirrupSpacing = ReadPositiveInteger(txtMiddleStirrupSpacing.Text, "Khoảng cách đai chống phình")
        If rdbMiddleBarStopAtColumns.IsChecked.GetValueOrDefault() Then
            _middleBarMode = ENUM_MidBarMode.NgatTaiCot
        Else
            _middleBarMode = ENUM_MidBarMode.KeoDaiQuaCot
        End If
        Return msg_error.Count = 0
    End Function

    ''' <summary>
    ''' Đọc sáu hệ số chia nhịp của thép gia cường nhịp và gối theo từng lớp.
    ''' </summary>
    Private Function TryReadAdditionalBarLengthSettings() As Boolean
        _mainBottom = ReadPositiveInteger(txtMainBottomDivisor.Text, "Hệ số thép nhịp lớp 1")
        _mainBottom2 = ReadPositiveInteger(txtMainBottomDivisor2.Text, "Hệ số thép nhịp lớp 2")
        _mainBottom3 = ReadPositiveInteger(txtMainBottomDivisor3.Text, "Hệ số thép nhịp lớp 3")
        _mainTop = ReadPositiveInteger(txtMainTopDivisor.Text, "Hệ số thép gối lớp 1")
        _mainTop2 = ReadPositiveInteger(txtMainTopDivisor2.Text, "Hệ số thép gối lớp 2")
        _mainTop3 = ReadPositiveInteger(txtMainTopDivisor3.Text, "Hệ số thép gối lớp 3")
        Return msg_error.Count = 0
    End Function

    ''' <summary>
    ''' Đọc hệ số neo tại điểm nhấn dầm, hệ số neo vào gối và lựa chọn công xôn; trả False và tích lũy lỗi khi giá trị không hợp lệ.
    ''' </summary>
    Private Function TryReadAnchorSettings(ByRef settings As cSTR_RCB_AnchorSettings) As Boolean
        Dim profileLabel As String = "Hệ số neo tại điểm nhấn dầm"
        Dim wallTopLabel As String = "Hệ số neo thép trên vào vách"
        Dim wallBottomLabel As String = "Hệ số neo thép dưới vào vách"
        Dim columnTopLabel As String = "Hệ số neo thép trên vào cột"
        Dim columnBottomLabel As String = "Hệ số neo thép dưới vào cột"
        Dim beamTopLabel As String = "Hệ số neo thép trên vào dầm đỡ"
        Dim beamBottomLabel As String = "Hệ số neo thép dưới vào dầm đỡ"
        Dim additionalLabel As String = "Hệ số gia tăng neo"
        Dim minimumHookLabel As String = "Chiều dài đoạn móc tối thiểu"

        settings = New cSTR_RCB_AnchorSettings()
        settings.ProfileFactor = ReadPositiveNumber(txtProfileFactor.Text, profileLabel)
        settings.UseRuleBasedAnchorage = chkUseRuleBasedAnchorage.IsChecked.GetValueOrDefault()
        settings.WallTopFactor = ReadPositiveNumber(txtWallTopFactor.Text, wallTopLabel)
        settings.WallBottomFactor = ReadPositiveNumber(txtWallBottomFactor.Text, wallBottomLabel)
        settings.ColumnTopFactor = ReadPositiveNumber(txtColumnTopFactor.Text, columnTopLabel)
        settings.ColumnBottomFactor = ReadPositiveNumber(txtColumnBottomFactor.Text, columnBottomLabel)
        settings.SupportBeamTopFactor = ReadPositiveNumber(txtSupportBeamTopFactor.Text, beamTopLabel)
        settings.SupportBeamBottomFactor = ReadPositiveNumber(txtSupportBeamBottomFactor.Text, beamBottomLabel)
        settings.AdditionalFactor = ReadNonNegativeNumber(txtAdditionalFactor.Text, additionalLabel)
        settings.MinimumHookLength = ReadPositiveNumber(txtMinimumHookLength.Text, minimumHookLabel)
        settings.CantileverOnlyLayerOne = rdbCantileverLayerOneOnly.IsChecked.GetValueOrDefault()
        settings.RoofColumnAnchorOrigin = _settings.RoofColumnAnchorOrigin
        Return msg_error.Count = 0
    End Function

    ''' <summary>
    ''' Đọc chiều dài cây, số lần chia, dung sai và chiều dài bổ sung; kiểm tra số dương, trùng và giới hạn cây thép.
    ''' </summary>
    Private Function TryReadRebarLengthSettings(ByRef settings As cSTR_RCB_RebarLengthSettings, messages As List(Of String)) As Boolean
        settings = New cSTR_RCB_RebarLengthSettings()
        Dim stockLength As Integer
        Dim maxDivisor As Integer
        Dim tolerance As Integer

        If Not Integer.TryParse(txtStockLength.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, stockLength) OrElse stockLength <= 0 Then
            messages.Add("Chiều dài cây thép phải là số nguyên dương.")
        End If
        If Not Integer.TryParse(txtMaxDivisor.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, maxDivisor) OrElse maxDivisor < 2 OrElse maxDivisor > 100 Then
            messages.Add("Số lần chia cây thép phải từ 2 đến 100.")
        End If
        If Not Integer.TryParse(txtTolerance.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, tolerance) OrElse tolerance < 0 Then
            messages.Add("Chiều dài cắt giảm tối đa phải là số nguyên không âm.")
        End If

        Dim seenLengths As New HashSet(Of Integer)()
        Dim separators As Char() = {";"c, ","c, " "c, ChrW(9), ChrW(10), ChrW(13)}
        For Each entry As String In txtCustomLengths.Text.Split(separators, StringSplitOptions.RemoveEmptyEntries)
            Dim length As Integer
            If Not Integer.TryParse(entry, NumberStyles.Integer, CultureInfo.InvariantCulture, length) OrElse length <= 0 Then
                messages.Add("Chiều dài bổ sung phải là số nguyên dương: " & entry)
            ElseIf Not seenLengths.Add(length) Then
                messages.Add("Chiều dài bổ sung bị trùng: " & entry & " mm.")
            ElseIf stockLength > 0 AndAlso length > stockLength Then
                messages.Add("Chiều dài bổ sung không được lớn hơn chiều dài cây thép: " & entry & " mm.")
            Else
                settings.CustomLengths.Add(length)
            End If
        Next

        If messages.Count > 0 Then
            Return False
        End If
        settings.StockLength = stockLength
        settings.MaxDivisor = maxDivisor
        settings.Tolerance = tolerance
        Return True
    End Function

    ''' <summary>
    ''' Đọc số lớn hơn 0; ghi lỗi theo tên trường và trả 0 nếu nhập không hợp lệ.
    ''' </summary>
    Private Function ReadPositiveNumber(text As String, fieldName As String) As Decimal
        Dim value As Decimal
        If Not TryParseNumber(text, value) OrElse value <= 0 Then
            msg_error.Add(fieldName & " phải là số lớn hơn 0.")
            Return 0
        End If
        Return value
    End Function

    ''' <summary>
    ''' Đọc hệ số nguyên lớn hơn 0; ghi lỗi theo tên trường khi dữ liệu không hợp lệ.
    ''' </summary>
    Private Function ReadPositiveInteger(text As String, fieldName As String) As Integer
        Dim value As Integer
        If Not Integer.TryParse(If(text, String.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, value) OrElse value <= 0 Then
            msg_error.Add(fieldName & " phải là số nguyên lớn hơn 0.")
            Return 0
        End If
        Return value
    End Function

    ''' <summary>
    ''' Đọc số không âm; ghi lỗi theo tên trường và trả 0 nếu nhập không hợp lệ.
    ''' </summary>
    Private Function ReadNonNegativeNumber(text As String, fieldName As String) As Decimal
        Dim value As Decimal
        If Not TryParseNumber(text, value) OrElse value < 0 Then
            msg_error.Add(fieldName & " phải là số không âm.")
            Return 0
        End If
        Return value
    End Function

    ''' <summary>
    ''' Đọc số thập phân dùng dấu chấm hoặc phẩy theo quy ước ô nhập số RCB; không diễn giải dấu thập phân thành dấu phân nhóm nghìn.
    ''' </summary>
    Private Function TryParseNumber(text As String, ByRef value As Decimal) As Boolean
        Dim input As String = If(text, String.Empty).Trim().Replace(",", ".")
        Dim numericStyle = NumberStyles.AllowLeadingSign Or NumberStyles.AllowDecimalPoint
        Return Decimal.TryParse(input, numericStyle, CultureInfo.InvariantCulture, value)
    End Function

    ''' <summary>
    ''' Hiển thị đủ độ chính xác Decimal theo invariant để mở rồi lưu lại form không tự đổi thiết lập.
    ''' </summary>
    Private Function FormatNumber(value As Decimal) As String
        Return value.ToString("0.############################", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>
    ''' Sao chép độc lập các quy tắc neo và chuẩn hóa bản sao trước khi chỉnh sửa.
    ''' </summary>
    Private Function CloneAnchorSettings(source As cSTR_RCB_AnchorSettings) As cSTR_RCB_AnchorSettings
        Dim clone As New cSTR_RCB_AnchorSettings()
        If source Is Nothing Then
            Return clone
        End If
        clone.ProfileFactor = source.ProfileFactor
        clone.UseRuleBasedAnchorage = source.UseRuleBasedAnchorage
        clone.WallTopFactor = source.WallTopFactor
        clone.WallBottomFactor = source.WallBottomFactor
        clone.ColumnTopFactor = source.ColumnTopFactor
        clone.ColumnBottomFactor = source.ColumnBottomFactor
        clone.SupportBeamTopFactor = source.SupportBeamTopFactor
        clone.SupportBeamBottomFactor = source.SupportBeamBottomFactor
        clone.AdditionalFactor = source.AdditionalFactor
        clone.MinimumHookLength = source.MinimumHookLength
        clone.CantileverOnlyLayerOne = source.CantileverOnlyLayerOne
        clone.RoofColumnAnchorOrigin = source.RoofColumnAnchorOrigin
        clone.Normalize()
        Return clone
    End Function

    ''' <summary>
    ''' Sao chép thiết lập cắt chẵn và danh sách chiều dài bổ sung để hộp thoại không sửa dữ liệu gốc.
    ''' </summary>
    Private Function CloneRebarLengthSettings(source As cSTR_RCB_RebarLengthSettings) As cSTR_RCB_RebarLengthSettings
        Dim clone As New cSTR_RCB_RebarLengthSettings()
        If source Is Nothing Then
            Return clone
        End If
        clone.StockLength = source.StockLength
        clone.MaxDivisor = source.MaxDivisor
        clone.Tolerance = source.Tolerance
        If source.CustomLengths IsNot Nothing Then
            clone.CustomLengths = New List(Of Integer)(source.CustomLengths)
        End If
        Return clone
    End Function

    ''' <summary>
    ''' Sao chép độc lập nhóm thông số hiển thị để đóng hộp thoại không làm thay đổi cấu hình đang dùng.
    ''' </summary>
    Private Function CloneMiscSettings(source As cSTR_RCB_MiscSettings) As cSTR_RCB_MiscSettings
        If source Is Nothing Then
            Return New cSTR_RCB_MiscSettings()
        End If
        Return kcs_common.clsFunc_JSON.JSON_Make_Copy(source)
    End Function

    ''' <summary>
    ''' Cập nhật khả năng chỉnh sửa các nhóm thông số khi bật/tắt quy tắc neo.
    ''' </summary>
    Private Sub chkUseRuleBasedAnchorage_Click(sender As Object, e As RoutedEventArgs)
        UpdateAnchorEditorState()
    End Sub

    ''' <summary>
    ''' Giữ checkbox neo luôn có thể chọn lại; chỉ bật hoặc khóa phần nhập hệ số, chiều dài móc và quy tắc công xôn.
    ''' </summary>
    Private Sub UpdateAnchorEditorState()
        Dim enabled As Boolean = chkUseRuleBasedAnchorage.IsChecked.GetValueOrDefault()
        grdFactorsContent.IsEnabled = enabled
        grpHook.IsEnabled = enabled
        grpCantilever.IsEnabled = enabled
        btnRoofColumnAnchor.IsEnabled = enabled
    End Sub

    ''' <summary>Mở View mốc neo cột mái trên bản nháp; chỉ nhận lựa chọn khi View con hoàn thành, chưa lưu cấu hình đang dùng.</summary>
    Private Sub btnRoofColumnAnchor_Click(sender As Object, e As RoutedEventArgs)
        Dim editor As New vRCB_RoofColumnAnchorSettings(_settings.RoofColumnAnchorOrigin)
        editor.Owner = Me
        If editor.ShowDialog().GetValueOrDefault() Then
            _settings.RoofColumnAnchorOrigin = editor.SelectedOrigin
        End If
    End Sub

    ''' <summary>Cập nhật hình và đường kích thước của đúng nhóm, lớp thép khi nhập hoặc chọn ô hệ số.</summary>
    Private Sub AdditionalBarLengthInput_Changed(sender As Object, e As RoutedEventArgs)
        If Not _isLoaded Then Return
        Dim input As TextBox = DirectCast(sender, TextBox)
        Dim inputs As TextBox() = {txtMainTopDivisor, txtMainTopDivisor2, txtMainTopDivisor3}
        Dim layerIndex As Integer = Array.IndexOf(inputs, input)
        If layerIndex >= 0 Then
            Draw_AdditionalBarLength_Preview(canvasSupportBarLengthPreview, inputs, True, layerIndex)
        Else
            inputs = {txtMainBottomDivisor, txtMainBottomDivisor2, txtMainBottomDivisor3}
            layerIndex = Array.IndexOf(inputs, input)
            Draw_AdditionalBarLength_Preview(canvasSpanBarLengthPreview, inputs, False, layerIndex)
        End If
    End Sub

    ''' <summary>Vẽ sơ đồ ba lớp theo tỷ lệ L/k, đo từ hai mép thông thủy và dùng nét DIM cho lớp đang nhập.</summary>
    Private Sub Draw_AdditionalBarLength_Preview(preview As Canvas, inputs As TextBox(), isSupport As Boolean, activeLayer As Integer)
        preview.Children.Clear()
        Dim outline As New PreviewCanvas.STR_Canvas_Tag With {
            .border_color = DirectCast(FindResource("KCS_TextGrayColor"), Brush),
            .border_thickness = 1,
            .background_color = DirectCast(FindResource("KCS_BGGrayColor"), Brush)
        }
        Dim dimension As New PreviewCanvas.STR_Canvas_Tag With {
            .border_color = DirectCast(FindResource("KCS_TextGrayColor"), Brush),
            .border_thickness = 1
        }
        Dim guide As PreviewCanvas.STR_Canvas_Tag = dimension
        guide.stroke_dash_array = New DoubleCollection({2, 2})
        Dim bar As New PreviewCanvas.STR_Canvas_Tag With {.border_thickness = 2}
        If isSupport Then
            bar.border_color = DirectCast(FindResource("KCS_TextLink"), Brush)
        Else
            bar.border_color = DirectCast(FindResource("KCS_DarkPrimaryColor"), Brush)
        End If

        Dim leftFace As Double = 40
        Dim rightFace As Double = 360
        Dim clearLength As Double = rightFace - leftFace
        PreviewCanvas.Canvas_Add_Rectangle(preview, 10, 40, 390, 132, outline, False).Opacity = 0.45
        PreviewCanvas.Canvas_Add_Rectangle(preview, 20, 40, leftFace, 132, outline, True).Opacity = 0.65
        PreviewCanvas.Canvas_Add_Rectangle(preview, rightFace, 40, 380, 132, outline, True).Opacity = 0.65

        For layerIndex As Integer = 0 To inputs.Length - 1
            Dim divisor As Integer
            Dim valid As Boolean = Integer.TryParse(inputs(layerIndex).Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, divisor) AndAlso divisor > 0
            Dim barY As Double = 56 + layerIndex * 32
            Dim label As String = "Lớp " & (layerIndex + 1).ToString(CultureInfo.InvariantCulture) & " · —"
            If valid Then
                label = "Lớp " & (layerIndex + 1).ToString(CultureInfo.InvariantCulture) & " · L/" & divisor.ToString(CultureInfo.InvariantCulture)
                Dim edgeDistance As Double = clearLength / divisor
                Dim leftEnd As Double = leftFace + edgeDistance
                Dim rightEnd As Double = rightFace - edgeDistance
                If isSupport Then
                    PreviewCanvas.Canvas_Add_Line(preview, 20, barY, leftEnd, barY, bar)
                    PreviewCanvas.Canvas_Add_Line(preview, rightEnd, barY, 380, barY, bar)
                ElseIf leftEnd < rightEnd Then
                    PreviewCanvas.Canvas_Add_Line(preview, leftEnd, barY, rightEnd, barY, bar)
                End If
                If layerIndex = activeLayer Then
                    Draw_AdditionalBarLength_Preview_Ex_Draw_Dimension(preview, leftFace, leftEnd, 24, dimension)
                    Draw_AdditionalBarLength_Preview_Ex_Draw_Dimension(preview, rightEnd, rightFace, 24, dimension)
                    PreviewCanvas.Canvas_Add_Line(preview, leftFace, 24, leftFace, 40, guide)
                    PreviewCanvas.Canvas_Add_Line(preview, rightFace, 24, rightFace, 40, guide)
                    PreviewCanvas.Canvas_Add_Text(preview, (leftFace + leftEnd) / 2, 14, "L / k", 12, KCS_TextAlignment.BottomCenter, dimension)
                    PreviewCanvas.Canvas_Add_Text(preview, (rightEnd + rightFace) / 2, 14, "L / k", 12, KCS_TextAlignment.BottomCenter, dimension)
                    PreviewCanvas.Canvas_Add_Line(preview, leftEnd, 24, leftEnd, barY, guide)
                    PreviewCanvas.Canvas_Add_Line(preview, rightEnd, 24, rightEnd, barY, guide)
                End If
            End If
            Dim layerLabel = PreviewCanvas.Canvas_Add_Text(preview, 200, barY - 18, label, 12, KCS_TextAlignment.TopCenter, dimension, layerIndex = activeLayer)
            If layerIndex = activeLayer Then layerLabel.Foreground = bar.border_color
        Next

        PreviewCanvas.Canvas_Add_Line(preview, leftFace, 132, leftFace, 158, dimension)
        PreviewCanvas.Canvas_Add_Line(preview, rightFace, 132, rightFace, 158, dimension)
        Draw_AdditionalBarLength_Preview_Ex_Draw_Dimension(preview, leftFace, rightFace, 154, dimension)
        PreviewCanvas.Canvas_Add_Text(preview, 200, 178, "L · Nhịp thông thủy", 13, KCS_TextAlignment.BottomCenter, dimension)
        For Each text As TextBlock In preview.Children.OfType(Of TextBlock)()
            text.FontFamily = FontFamily
        Next
    End Sub

    ''' <summary>Vẽ đoạn DIM và hai dấu gạch giới hạn bằng API Canvas dùng chung, theo tọa độ sơ đồ minh họa.</summary>
    Private Sub Draw_AdditionalBarLength_Preview_Ex_Draw_Dimension(preview As Canvas, x1 As Double, x2 As Double, y As Double, tag As PreviewCanvas.STR_Canvas_Tag)
        PreviewCanvas.Canvas_Add_Line(preview, x1, y, x2, y, tag)
        PreviewCanvas.Canvas_Add_Line(preview, x1 - 3, y + 4, x1 + 3, y - 4, tag)
        PreviewCanvas.Canvas_Add_Line(preview, x2 - 3, y + 4, x2 + 3, y - 4, tag)
    End Sub

    ''' <summary>
    ''' Tính lại danh sách chiều dài cắt xem trước khi người dùng sửa thông số sau khi nạp editor.
    ''' </summary>
    Private Sub RebarLengthInput_Changed(sender As Object, e As TextChangedEventArgs)
        If Not _isLoaded Then
            Return
        End If
        UpdateLengthPreview()
    End Sub

    ''' <summary>
    ''' Kiểm tra thông số chiều dài và hiển thị các chiều dài cắt hợp lệ hoặc hướng dẫn sửa dữ liệu.
    ''' </summary>
    Private Sub UpdateLengthPreview()
        Dim settings As cSTR_RCB_RebarLengthSettings = Nothing
        Dim messages As New List(Of String)()
        If Not TryReadRebarLengthSettings(settings, messages) Then
            lstCutLengths.ItemsSource = Nothing
            txtLengthPreviewHint.Text = "Nhập giá trị hợp lệ để xem danh sách chiều dài cắt."
            Return
        End If

        Dim lengths As New List(Of String)()
        For Each length As Integer In settings.Get_List_Length()
            lengths.Add(length.ToString(CultureInfo.InvariantCulture) & " mm")
        Next
        lstCutLengths.ItemsSource = lengths
        txtLengthPreviewHint.Text = "Tính chiều dài thực trước khi tìm chiều dài cắt phù hợp. Thanh không cắt chẵn được làm tròn lên theo bước 50 mm."
    End Sub

    ''' <summary>
    ''' Cho phép kéo cửa sổ bằng thanh tiêu đề khi nhấn chuột trái.
    ''' </summary>
    Private Sub borHeader_MouseDown(sender As Object, e As MouseButtonEventArgs)
        If e.ChangedButton = MouseButton.Left Then
            DragMove()
        End If
    End Sub

    ''' <summary>
    ''' Đóng hộp thoại với kết quả hủy, không trả thiết lập chỉnh sửa cho cửa sổ gọi.
    ''' </summary>
    Private Sub Close_View(sender As Object, e As RoutedEventArgs)
        DialogResult = False
        Close()
    End Sub

    ''' <summary>
    ''' Đóng hình mẫu trước khi dùng Escape để hủy hộp thoại thiết lập.
    ''' </summary>
    Private Sub vRCB_AnchorSettings_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Escape Then
            e.Handled = True
            If popupLongitudinalNotesPreview.IsOpen Then
                popupLongitudinalNotesPreview.IsOpen = False
                Return
            End If
            If popupDetachedBarsSample.IsOpen Then
                popupDetachedBarsSample.IsOpen = False
                Return
            End If
            DialogResult = False
            Close()
        End If
    End Sub
    ''' <summary>Mở hình mẫu tách thép dọc cạnh ô nhập ngưỡng mà không thay đổi dữ liệu nhập.</summary>
    Private Sub btnDetachedBarsSample_Click(sender As Object, e As RoutedEventArgs)
        popupDetachedBarsSample.IsOpen = True
    End Sub
    ''' <summary>Đóng hình mẫu tách thép dọc và giữ hộp thiết lập đang mở.</summary>
    Private Sub btnCloseDetachedBarsSample_Click(sender As Object, e As RoutedEventArgs)
        popupDetachedBarsSample.IsOpen = False
    End Sub
    ''' <summary>Mở đúng ảnh thu nhỏ vừa bấm và giữ trạng thái chọn ghi chú.</summary>
    Private Sub LongitudinalNotesPreview_Click(sender As Object, e As RoutedEventArgs)
        Dim previewButton = DirectCast(sender, System.Windows.Controls.Button)
        Dim thumbnail = DirectCast(previewButton.Content, System.Windows.Controls.Image)
        imgLongitudinalNotesPreview.Source = thumbnail.Source
        popupLongitudinalNotesPreview.IsOpen = True
        btnCloseLongitudinalNotesPreview.Focus()
    End Sub
    ''' <summary>Đóng ảnh phóng to và giữ hộp thiết lập đang mở.</summary>
    Private Sub btnCloseLongitudinalNotesPreview_Click(sender As Object, e As RoutedEventArgs)
        popupLongitudinalNotesPreview.IsOpen = False
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnCancel qua luồng xử lý chung hiện có.</summary>
    Private Sub btnCancel_Click(sender As Object, e As RoutedEventArgs)
        Close_View(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnClose qua luồng xử lý chung hiện có.</summary>
    Private Sub btnClose_Click(sender As Object, e As RoutedEventArgs)
        Close_View(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtCustomLengths qua luồng xử lý chung hiện có.</summary>
    Private Sub txtCustomLengths_TextChanged(sender As Object, e As TextChangedEventArgs)
        RebarLengthInput_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtMaxDivisor qua luồng xử lý chung hiện có.</summary>
    Private Sub txtMaxDivisor_TextChanged(sender As Object, e As TextChangedEventArgs)
        RebarLengthInput_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtStockLength qua luồng xử lý chung hiện có.</summary>
    Private Sub txtStockLength_TextChanged(sender As Object, e As TextChangedEventArgs)
        RebarLengthInput_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện TextChanged của txtTolerance qua luồng xử lý chung hiện có.</summary>
    Private Sub txtTolerance_TextChanged(sender As Object, e As TextChangedEventArgs)
        RebarLengthInput_Changed(sender, e)
    End Sub
End Class
