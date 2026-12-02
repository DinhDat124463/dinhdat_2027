Imports System.Globalization
Imports kcs_common.clsSYS_TYPE
Imports kcs_common_wpf
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Partial Public Class vRCB_BeamDesigner
    ''' <summary>Cache hình học và mặt cắt của riêng bản nháp; không chia sẻ giữa Designer hoặc với Main.</summary>
    Private ReadOnly _renderCache As New clsRCB_DesignerCache()
    ''' <summary>Cache Main chỉ đọc khi khởi tạo, luôn đối chiếu chữ ký và nhận bản sao trước khi trình bày.</summary>
    Private ReadOnly _startupPreviewCache As clsRCB_PreviewCache
    Private _isLoaded As Boolean
    Private _isLoadingEditor As Boolean
    ''' <summary>Chặn đổi cách thể hiện lồng nhau trong lúc Progress đang dựng và cập nhật bản vẽ.</summary>
    Private _isChangingLongitudinalPresentation As Boolean
    Private _isPreviewInitialized As Boolean
    ''' <summary>Hàng ghi chú đang chờ kéo hoặc đang kéo; Nothing khi dùng luồng chọn thép thông thường.</summary>
    Private _noteDragIdentity As String
    ''' <summary>Ghi chú đang chọn riêng với thanh thép, để Space chỉ đảo cụm khi không nhập liệu.</summary>
    Private _selectedNoteIdentity As String
    ''' <summary>Chiều preview do Space chọn trong lượt giữ chuột; Nothing giữ chiều ban đầu.</summary>
    Private _noteDragLeftSide As Nullable(Of Boolean)
    ''' <summary>Điểm chuột gần nhất để dựng lại preview sau Space mà không đổi X/chân thép.</summary>
    Private _noteDragLastPoint As Point

    ''' <summary>Điểm chuột màn hình lúc bắt đầu kéo, dùng ngưỡng kéo và đổi sang tọa độ mô hình.</summary>
    Private _noteDragStart As Point
    ''' <summary>Cột X của chữ/vòng trước khi kéo, đơn vị mm mô hình.</summary>
    Private _noteDragAnchorX As Decimal
    ''' <summary>Cột X xem trước hợp lệ gần nhất trong lượt kéo, đơn vị mm mô hình.</summary>
    Private _noteDragCurrentX As Decimal
    ''' <summary>Cho biết chuột đã vượt ngưỡng click, tránh tạo Undo khi chỉ chọn ghi chú.</summary>
    Private _noteDragMoved As Boolean
    ''' <summary>Vị trí chuột hiện tại đáp ứng đúng mảnh thép và khoảng cách 100 mm.</summary>
    Private _noteDragValid As Boolean
    ''' <summary>Đầu ra render nguồn chỉ đọc với ID thanh/mảnh thật; dịch vụ kéo chỉ sao chép cụm cần di chuyển, không sao chép bản vẽ khi click.</summary>
    Private _noteDragSource As KCS_DrawingObjectData
    ''' <summary>Cụm gốc chỉ đọc, tra một lần khi bắt đầu dịch và dùng đến khi thả hoặc hủy.</summary>
    Private _noteDragGroup As KCS_DrawingObjectData
    ''' <summary>Chặn hover của Designer trong khi DrawingVisual sở hữu thao tác pan chuột giữa.</summary>
    Private _isPanning As Boolean
    Private _lanes As New List(Of cSTR_RCB_SelectionLane)
    Private _segments As New List(Of cSTR_RCB_SelectionSegment)
    Private _selectedSegmentIds As New HashSet(Of Integer)
    Private _draftBars As New List(Of cSTR_Beam_Bar_Info)
    Private _selectedBars As New List(Of cSTR_Beam_Bar_Info)
    ''' <summary>Chỉ số các mảnh vật lý đang chọn theo ID thanh nguồn; tách thông số nhưng giữ tuyến thép chủ.</summary>
    Private ReadOnly _selectedPieces As New Dictionary(Of Integer, List(Of Integer))()
    ''' <summary>Ánh xạ mã tương tác riêng của từng mảnh trong Designer về ID thanh/chỉ số mảnh nguồn; không lưu vào model.</summary>
    Private ReadOnly _piecePickIdentities As New Dictionary(Of Integer, cSTR_DrawingObject_IndentifyData)()
    Private _ignoreNextSelection As Boolean
    Private _selectedBar As cSTR_Beam_Bar_Info
    Private _drawing As New KCS_DrawingObjectData
    ''' <summary>Bộ cập nhật màu/nền theo mảnh trên primitive đã nạp; bỏ thao tác sao chép và khai triển bản vẽ khi chỉ chọn thép.</summary>
    Private ReadOnly _selectionRenderer As New clsRCB_SelectionRenderer()
    ''' <summary>Các primitive hover đã trình bày; Nothing khi cần dựng lại sau thay bản vẽ hoặc kết thúc chọn.</summary>
    Private _hoverObjects As List(Of cSTR_DrawingObject)
    ''' <summary>Bounds viewport tại lần hover trước để không dùng lại hình sau pan/zoom.</summary>
    Private _hoverViewport As Rect
    ''' <summary>Màu của lần preview trước để phân biệt hover với quét chọn trên cùng tập nét.</summary>
    Private _hoverColor As ENUM_Color
    Private _sectionDrawing As New KCS_DrawingObjectData
    ''' <summary>Mặt cắt đã dựng/kiểm tra có dữ liệu mới chưa nạp vào viewport đang ẩn; chỉ trì hoãn trình bày, không trì hoãn kiểm tra hình học.</summary>
    Private _isSectionPreviewDirty As Boolean
    Private _selectionTextHeight As Decimal
    Private _isCreatingBar As Boolean = True
    Private _geometryTargets As New List(Of cSTR_RCB_GeometryTarget)()
    Private ReadOnly _selectedAxisIndexes As New HashSet(Of Integer)()
    Private _selectedGeometryTarget As Nullable(Of ENUM_RCB_GeometryTarget)
    Private _selectedGeometryIndex As Integer = -1
    Private _selectedStirrupSpanIndex As Integer?
    ''' <summary>Mặt cắt đang hiện trong vùng phụ phía dưới.</summary>
    Private _isSectionPreviewVisible As Boolean = True
#If False Then ' Hiển thị 3D tạm ngưng.
    ''' <summary>Trạng thái khung bê tông 3D tại vùng mặt cắt phía dưới; mặc định ẩn và loại trừ hiển thị mặt cắt.</summary>
    Private _isConcrete3DVisible As Boolean
    ''' <summary>Khung Helix thuộc phiên Designer; chỉ khởi tạo khi lần đầu thực sự hiển thị 3D, không tải control 3D trong lúc mở form 2D.</summary>
    Private concrete3DPreview As ucRCB_Concrete3D
#End If
    ''' <summary>Tầng chứa bản nháp do Main truyền vào; Nothing khi mở Designer độc lập, không suy đoán từ trạng thái toàn cục.</summary>
    Private ReadOnly _ownerFloorId As Nullable(Of Integer)

    ''' <summary>
    ''' Mở Designer độc lập trên bản sao dầm, không tự gán tầng khi chưa có ngữ cảnh dự án.
    ''' </summary>
    Public Sub New(seed As cSTR_Beam)
        Me.New(seed, Nothing)
    End Sub

    ''' <summary>
    ''' Lưu state renderer, tạo bản sao dầm/cấu hình và nhận tầng sở hữu cho XData; phục hồi state nếu khởi tạo thất bại.
    ''' </summary>
    Public Sub New(seed As cSTR_Beam, floorId As Nullable(Of Integer), Optional settings As cSTR_Config_Settings = Nothing, Optional cadSessionFile As String = Nothing, Optional noteSettingsFile As String = Nothing)
        Me.New(seed, floorId, settings, cadSessionFile, noteSettingsFile, Nothing)
    End Sub

    ''' <summary>Mở Designer với cache Main tùy chọn; chỉ nhận snapshot đúng chữ ký trong bước Loaded, thiếu hoặc hết hiệu lực dùng pipeline dựng cũ.</summary>
    Public Sub New(seed As cSTR_Beam, floorId As Nullable(Of Integer), settings As cSTR_Config_Settings, cadSessionFile As String, noteSettingsFile As String, startupPreviewCache As clsRCB_PreviewCache)
        clsRCB_RenderPreparation.Prepare()
        clsRCB_BarCapacity.RefreshSharedConfiguration()
        _ownerFloorId = floorId
        _startupPreviewCache = startupPreviewCache
        CaptureGlobalState()
        Try
            _previousNoteSettingsFile = clsRBS_NoteSettingsStore.Active_Editor_File
            If Not String.IsNullOrWhiteSpace(noteSettingsFile) Then clsRBS_NoteSettingsStore.Active_Editor_File = noteSettingsFile
            Using clsRCB_DesignerPerformance.Measure_Step("Open.Xaml")
                InitializeComponent()
            End Using
            clsRCB_CachedDrawingVisual.Attach(mainDrawingVisual, True)
            clsRCB_CachedDrawingVisual.Attach(sectionDrawingVisual)
            AddHandler mainDrawingVisual.LostMouseCapture, AddressOf mainDrawingVisual_LostMouseCapture
            clsRCB_WindowSize.Attach(Me)
            Using clsRCB_DesignerPerformance.Measure_Step("Open.Clone")
                _editingBeam = CloneBeam(seed)
                If settings Is Nothing Then
                    _workingSettings = CloneSettings(_previousSettings)
                Else
                    _workingSettings = CloneSettings(settings)
                End If
            End Using
            txtDrawScale.Text = clsFunc_RCB.Get_Draw_Scale(_editingBeam.Model, _workingSettings).ToString(CultureInfo.InvariantCulture)
            If _editingBeam.Model.ShowDetachedLongitudinalBars Then
                cbbLongitudinalPresentation.SelectedIndex = 1
            Else
                cbbLongitudinalPresentation.SelectedIndex = 0
            End If
            _cadSessionFile = cadSessionFile
            If Not String.IsNullOrWhiteSpace(_cadSessionFile) Then btnOk.Content = "Chèn vào bản vẽ DWG"
            If _editingBeam.Model IsNot Nothing AndAlso _editingBeam.Model.SymbolicStirrupDisplayOverride.HasValue Then
                _workingSettings.Misc.ShowSymbolicStirrups = _editingBeam.Model.SymbolicStirrupDisplayOverride.Value
            End If
            _isSectionPreviewVisible = _workingSettings.ShowSectionPreview
            Update_Rebar_Note_Toggle()
            If _workingSettings.Misc.ShowSymbolicStirrups Then
                cbbStirrupDisplay.SelectedIndex = 1
            Else
                cbbStirrupDisplay.SelectedIndex = 0
            End If
            ActivateDesignerState()
            txtBeamName.Text = _editingBeam.Name
            txtBeamQuantity.Text = _editingBeam.Quantity.ToString(CultureInfo.InvariantCulture)
            _acceptedBeamName = txtBeamName.Text
            _acceptedBeamQuantity = txtBeamQuantity.Text
            ApplySectionPreviewVisibility(False)
            Using clsRCB_DesignerPerformance.Measure_Step("Open.InitializeEditor")
                InitializeEditor()
            End Using
        Catch
            clsRBS_NoteSettingsStore.Active_Editor_File = _previousNoteSettingsFile
            RestoreGlobalState()
            Throw
        End Try
    End Sub

    ''' <summary>
    ''' Khởi tạo editor và preview khi Designer được mở.
    ''' </summary>
    Private Sub vRCB_BeamDesigner_Loaded(sender As Object, e As RoutedEventArgs)
        Using clsRCB_DesignerPerformance.Measure_Step("Open.Loaded")
            InitializeDesigner(True)
        End Using
    End Sub

    ''' <summary>
    ''' Mở hoặc đóng bảng cài đặt nhanh chứa loại dầm, ghi chú thép, DIM chiều cao bê tông và thiết lập số lượng cốt thép.
    ''' </summary>
    Private Sub btnDesignerSettings_Click(sender As Object, e As RoutedEventArgs)
        designerSettingsPopup.IsOpen = Not designerSettingsPopup.IsOpen
    End Sub
    ''' <summary>Mở thiết lập số lượng dùng chung và áp dụng cấu hình đã xác nhận vào dầm đang chỉnh.</summary>
    Private Sub btnBarQuantitySettings_Click(sender As Object, e As RoutedEventArgs)
        If Not _isLoaded Then Return
        designerSettingsPopup.IsOpen = False
        Dim accepted As Boolean = kcs_design_core.KCS_BarCapacity.Show_Dialog()
        If accepted Then
            clsRCB_BarCapacity.RefreshSharedConfiguration()
        End If
        Apply_Bar_Quantity_Settings(accepted)
    End Sub

    ''' <summary>Nhận số lượng trên bản sao dầm qua luồng dựng hình và Undo hiện có; khôi phục thanh hoặc mảnh đang chọn sau khi hợp lệ.</summary>
    Private Function Apply_Bar_Quantity_Settings(accepted As Boolean) As Boolean
        msg_error.Clear()
        If Not accepted OrElse Not _isLoaded OrElse _editingBeam Is Nothing Then Return False
        Dim selectedBarIds = _selectedBars.Select(Function(bar) bar.id).ToList()
        Dim selectedPieces = _selectedPieces.ToDictionary(
            Function(entry) entry.Key, Function(entry) New List(Of Integer)(entry.Value))
        Dim updated As cSTR_RCB_INFO = Nothing
        If Not clsRCB_BarCapacity.Try_Apply_Quantity_Settings(_editingBeam.Model, updated, msg_error) Then
            Me.ShowErrors()
            Return False
        End If
        If Not CommitBeamModel(updated) Then Return False

        For Each entry In selectedPieces
            Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(bar) bar.bar_id = entry.Key)
            If rendered Is Nothing Then Continue For
            Dim indices = entry.Value.Where(Function(index) index >= 0 AndAlso index < rendered.Segment_List.Count).ToList()
            If indices.Count > 0 Then
                _selectedPieces(entry.Key) = indices
            End If
        Next
        If selectedBarIds.Count > 0 Then
            SelectBars(selectedBarIds)
        End If
        Return True
    End Function


#If False Then ' Hiển thị 3D tạm ngưng.
    ''' <summary>Bật/tắt 3D trong vùng mặt cắt phía dưới, tự ẩn mặt cắt; lỗi mở 3D khôi phục mặt cắt đang hiện trước thao tác.</summary>
    Private Sub btnToggle3DPreview_Click(sender As Object, e As RoutedEventArgs)
        Dim previousSectionVisible As Boolean = _isSectionPreviewVisible
        _isConcrete3DVisible = Not _isConcrete3DVisible
        If _isConcrete3DVisible Then
            _isSectionPreviewVisible = False
        End If
        Apply_Concrete3D_Visibility()
        If _isConcrete3DVisible Then
            Refresh_Concrete3D(True)
            If Not _isConcrete3DVisible AndAlso previousSectionVisible Then
                _isSectionPreviewVisible = True
                ApplySectionPreviewVisibility(False)
            End If
        End If
    End Sub

    ''' <summary>Đồng bộ khung 3D qua cùng bộ bố trí vùng dưới dùng cho mặt cắt, không mở cột bên phải.</summary>
    Private Sub Apply_Concrete3D_Visibility()
        ApplySectionPreviewVisibility(False)
    End Sub

    ''' <summary>Dựng bê tông, thép dọc, chống phình, cốt treo và đủ trạm đai từ cùng lượt render 2D của bản nháp; lỗi 3D chỉ đóng khung 3D, giữ bản vẽ 2D.</summary>
    Private Sub Refresh_Concrete3D(fit As Boolean)
        If Not _isConcrete3DVisible Then Return
        msg_error.Clear()
        Try
            Dim drawing As kcs_common_helix3D_v2.clsSYS_TYPE.KCS_DrawingObjectData3D_v2 = Nothing
            Dim bounds As System.Windows.Media.Media3D.Rect3D
            Dim selectedSpanIndex As Integer = -1
            If _selectedGeometryTarget.HasValue AndAlso _selectedGeometryTarget.Value = ENUM_RCB_GeometryTarget.Beam Then
                selectedSpanIndex = _selectedGeometryIndex
            End If
            If clsRCB_Concrete3D.Try_Build(_editingBeam.Model, molRender.List_Region_Beam, molRender.List_Region_Support, drawing, bounds, msg_error, selectedSpanIndex, molRender.Data_Object) Then
                Dim steel As List(Of cSTR_RCB_Rebar3D) = Nothing
                If clsRCB_Rebar3D.Try_Build(_editingBeam.Model, molRender.List_Beam_Rebar_Rendered, molRender.List_Region_Beam, steel, msg_error) Then
                    Dim stirrups As List(Of cSTR_RCB_Rebar3D) = Nothing
                    If Not clsRCB_Rebar3D.Try_Build_Stirrups_From_Steel(_editingBeam.Model, molRender.List_Beam_Rebar_Rendered, molRender.List_Region_Beam, steel, stirrups, msg_error) Then
                        Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
                    End If
                    steel.AddRange(stirrups)
                    Dim middleBars As List(Of cSTR_RCB_Rebar3D) = Nothing
                    If Not clsRCB_Rebar3D.Try_Build_Middle_Bars(_editingBeam.Model, molRender.Data_Object, molRender.List_Region_Beam, _workingSettings.Typical_Mid_Fi, middleBars, msg_error) Then
                        Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
                    End If
                    steel.AddRange(middleBars)
                    Dim hangerBars As List(Of cSTR_RCB_Rebar3D) = Nothing
                    If Not clsRCB_Rebar3D.Try_Build_Hanger_Bars(_editingBeam.Model, molRender.List_Region_Beam, hangerBars, msg_error) Then
                        Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
                    End If
                    steel.AddRange(hangerBars)
                    Dim steelColor As System.Windows.Media.Color = System.Windows.Media.Color.FromRgb(&H55, &HD6, &HA0)
                    If concrete3DPreview Is Nothing Then
                        Dim preview As New ucRCB_Concrete3D()
                        concrete3DHost.Child = preview
                        RegisterName("concrete3DPreview", preview)
                        concrete3DPreview = preview
                    End If
                    concrete3DPreview.Show_Model(drawing, bounds, fit, steel, steelColor)
                    Return
                End If
            End If
        Catch ex As Exception
            msg_error.Add("Không hiển thị được dầm và cốt thép 3D: " & ex.Message)
        End Try
        _isConcrete3DVisible = False
        Apply_Concrete3D_Visibility()
        ShowErrors()
    End Sub
#End If

    ''' <summary>
    ''' Bật hoặc tắt mặt cắt tại vùng dưới và khôi phục trạng thái trước đó nếu lưu thiết lập thất bại.
    ''' </summary>
    Private Sub btnToggleSectionPreview_Click(sender As Object, e As RoutedEventArgs)
        Dim previousSectionVisible As Boolean = _isSectionPreviewVisible
        _isSectionPreviewVisible = Not _isSectionPreviewVisible
        Dim previousValue As Boolean = _workingSettings.ShowSectionPreview
        _workingSettings.ShowSectionPreview = _isSectionPreviewVisible
        If _previousSettings IsNot Nothing Then
            _previousSettings.ShowSectionPreview = _isSectionPreviewVisible
        End If
        Dim saveMessages As New List(Of String)()
        If Not _workingSettings.Save(saveMessages) Then
            _isSectionPreviewVisible = previousSectionVisible
            _workingSettings.ShowSectionPreview = previousValue
            If _previousSettings IsNot Nothing Then
                _previousSettings.ShowSectionPreview = previousValue
            End If
            msg_error.Clear()
            msg_error.AddRange(saveMessages)
            ShowErrors()
            ' ElseIf _isSectionPreviewVisible Then
            ' _isConcrete3DVisible = False
        End If
        ApplySectionPreviewVisibility(Not previousSectionVisible AndAlso _isSectionPreviewVisible)
    End Sub

    ''' <summary>
    ''' Bố trí vùng mặt cắt phía dưới. Khi hiện mặt cắt, cập nhật bố cục và căn khung hai vùng bằng hàm sẵn có. Ẩn không đổi viewport.
    ''' </summary>
    Private Sub ApplySectionPreviewVisibility(fitDrawing As Boolean)
        sectionPreviewHost.Visibility = Visibility.Collapsed
        ' concrete3DHost.Visibility = Visibility.Collapsed
        btnToggleSectionPreview.Content = "Hiện mặt cắt"
        ' btnToggle3DPreview.Content = "View 3D"
        ' If _isConcrete3DVisible Then
        ' _isSectionPreviewVisible = False
        ' concrete3DHost.Visibility = Visibility.Visible
        ' btnToggle3DPreview.Content = "Ẩn 3D"
        ' sectionPreviewRow.MinHeight = 280
        ' ElseIf _isSectionPreviewVisible Then
        If _isSectionPreviewVisible Then
            sectionPreviewHost.Visibility = Visibility.Visible
            btnToggleSectionPreview.Content = "Ẩn mặt cắt"
            sectionPreviewRow.MinHeight = 150
        End If

        If _isSectionPreviewVisible Then
            sectionPreviewRow.Height = New GridLength(150, GridUnitType.Pixel)
            sectionPreviewSplitterRow.Height = New GridLength(5)
            sectionPreviewSplitter.Visibility = Visibility.Visible
        Else
            sectionPreviewRow.MinHeight = 0
            sectionPreviewRow.Height = New GridLength(0)
            sectionPreviewSplitterRow.Height = New GridLength(0)
            sectionPreviewSplitter.Visibility = Visibility.Collapsed
        End If
        If fitDrawing AndAlso _isSectionPreviewVisible Then
            Present_Section_Preview()
            UpdateLayout()
            Me.FitDrawing()
            mainDrawingVisual.Draw(False)
            If _sectionDrawing IsNot Nothing AndAlso _sectionDrawing.Count > 0 Then
                FitSectionDrawing()
                sectionDrawingVisual.Draw(False)
            End If
        End If
    End Sub

    ''' <summary>Nạp mặt cắt đã kiểm tra vào viewport khi người dùng đang xem vùng này; giữ dữ liệu mới nhất nếu vùng đang ẩn.</summary>
    Private Sub Present_Section_Preview()
        If Not _isSectionPreviewVisible OrElse Not _isSectionPreviewDirty Then Return
        sectionDrawingVisual.config_DrawingScale = SYS_Config_Settings.SectionDrawScale
        sectionDrawingVisual.Mouse_Event = ENUM_MouseEvent.None
        sectionDrawingVisual.isMouseMovePreview = False
        sectionDrawingVisual.isShow_Coordinate = False
        clsRCB_EditorTheme.Set_Drawing_Preview(sectionDrawingVisual, _sectionDrawing)
        _isSectionPreviewDirty = False
    End Sub

    ''' <summary>
    ''' Xác nhận thiết kế hợp lệ, đánh dấu đã chấp nhận và trả kết quả về Main trước khi đóng.
    ''' </summary>
    Private Sub btnOk_Click(sender As Object, e As RoutedEventArgs)
        If Not TryConfirmBeam() Then
            Return
        End If
        _isAccepted = True
        DialogResult = True
        Close()
    End Sub

    ''' <summary>
    ''' Bật/tắt dầm móng, tự bỏ lựa chọn dầm mái khi cần rồi đồng bộ loại cột và render lại drawing.
    ''' </summary>
    Private Sub Foundation_Changed(sender As Object, e As RoutedEventArgs)
        If Not _isLoaded OrElse _isLoadingEditor OrElse SYS_ConfigBeam Is Nothing Then
            Return
        End If
        If chkFoundationBeam.IsChecked = True Then
            Dim previousLoading As Boolean = _isLoadingEditor
            _isLoadingEditor = True
            Try
                chkRoofBeam.IsChecked = False
            Finally
                _isLoadingEditor = previousLoading
            End Try
        End If
        ApplyQuickBeamType()
    End Sub

    ''' <summary>
    ''' Bật/tắt dầm mái, tự bỏ lựa chọn dầm móng khi cần rồi đồng bộ loại cột và render lại drawing.
    ''' </summary>
    Private Sub Roof_Changed(sender As Object, e As RoutedEventArgs)
        If Not _isLoaded OrElse _isLoadingEditor OrElse SYS_ConfigBeam Is Nothing Then
            Return
        End If
        If chkRoofBeam.IsChecked = True Then
            Dim previousLoading As Boolean = _isLoadingEditor
            _isLoadingEditor = True
            Try
                chkFoundationBeam.IsChecked = False
            Finally
                _isLoadingEditor = previousLoading
            End Try
        End If
        ApplyQuickBeamType()
    End Sub

    ''' <summary>
    ''' Dựng thử hai lựa chọn nhanh trước khi áp dụng lên model; thất bại giữ nguyên lựa chọn/hình cũ, thành công làm mới editor và hình 2D và mặt cắt.
    ''' </summary>
    Private Sub ApplyQuickBeamType()
        Dim isFoundationBeam As Boolean = chkFoundationBeam.IsChecked = True
        Dim isRoofBeam As Boolean = chkRoofBeam.IsChecked = True
        Dim candidate As cSTR_RCB_INFO = clsRCB_Project.Clone_Model(SYS_ConfigBeam)
        clsRCB_EditService.Apply_Quick_Beam_Type(candidate, isFoundationBeam, isRoofBeam)
        Dim messages As List(Of String) = Nothing
        If Not TryValidateModel(candidate, messages) Then
            RefreshBeamEditors()
            msg_error.Clear()
            If messages IsNot Nothing Then
                msg_error.AddRange(messages)
            End If
            PresentValidation(True)
            Return
        End If
        CommitBeamModel(candidate)
    End Sub

    ''' <summary>
    ''' Chuyển sự kiện thay đổi thuộc tính thép sang luồng cập nhật trực tiếp các thanh đang sửa.
    ''' </summary>
    Private Sub barEditor_ValueChanged(sender As Object, e As EventArgs)
        Input_Changed(sender, e)
    End Sub

    ''' <summary>
    ''' Cập nhật thép nháp hoặc thép đang chọn khi chế độ neo tự động hoặc thông số thanh thay đổi.
    ''' </summary>
    Private Sub Input_Changed(sender As Object, e As EventArgs)
        If Not _isLoaded OrElse _isLoadingEditor Then
            Return
        End If
        Dim editedBars As List(Of cSTR_Beam_Bar_Info) = _selectedBars
        If _draftBars.Count > 0 Then
            editedBars = _draftBars
        End If
        If editedBars.Count = 0 Then
            Return
        End If
        TryUpdateEditedBars(editedBars, False)
    End Sub

    ''' <summary>
    ''' Ctrl+Z hoàn tác, Ctrl+Shift+Z làm lại; Space/Enter chỉ xác nhận một lần mỗi nhấn, Escape hủy chờ điểm nhấn trước khi bỏ chọn.
    ''' </summary>
    Private Sub vRCB_BeamDesigner_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If Handle_Join_Key(e) Then
            e.Handled = True
            Return
        End If
        Dim editingNoteInput As Boolean = TypeOf Keyboard.FocusedElement Is TextBox OrElse TypeOf Keyboard.FocusedElement Is ComboBox
        If e.Key = Key.Space AndAlso Keyboard.Modifiers = ModifierKeys.None AndAlso Not editingNoteInput Then
            If Not String.IsNullOrEmpty(_noteDragIdentity) OrElse Not String.IsNullOrEmpty(_selectedNoteIdentity) Then
                If Not e.IsRepeat Then
                    If Not String.IsNullOrEmpty(_noteDragIdentity) Then
                        Toggle_Note_Drag_Direction()
                    Else
                        Flip_Selected_Note()
                    End If
                End If
                e.Handled = True
                Return
            End If
        End If
        If Not String.IsNullOrEmpty(_noteDragIdentity) Then
            End_Note_Drag(True)
            If e.Key = Key.Escape OrElse e.Key = Key.Delete Then
                e.Handled = True
                Return
            End If
        End If
        If e.Key = Key.Z AndAlso Keyboard.Modifiers = (ModifierKeys.Control Or ModifierKeys.Shift) Then
            Redo_Designer()
            e.Handled = True
            Return
        End If
        If e.Key = Key.Z AndAlso Keyboard.Modifiers = ModifierKeys.Control Then
            Undo_Designer()
            e.Handled = True
            Return
        End If
        If e.Key = Key.Escape Then
            Dim editingInput As TextBox = TryCast(Keyboard.FocusedElement, TextBox)
            If editingInput IsNot Nothing Then
                Dim profileInputNames As String() = {"txtInput", "txtStation", "txtStation2", "txtStation3", "txtValue", "txtValue2"}
                If profileInputNames.Contains(editingInput.Name) Then Return
            End If
            Clear_Snap_Preview()
            CancelSelection()
            _ignoreNextSelection = Mouse.LeftButton = MouseButtonState.Pressed
            mainDrawingVisual.Focus()
            e.Handled = True
            Return
        End If
        Dim isEditing As Boolean = TypeOf Keyboard.FocusedElement Is TextBox OrElse TypeOf Keyboard.FocusedElement Is ComboBox
        If e.Key = Key.F5 Then
            RebuildDrawing(False)
            e.Handled = True
        ElseIf Not isEditing AndAlso (e.Key = Key.Space OrElse e.Key = Key.Enter) Then
            If Not e.IsRepeat Then
                Using clsRCB_DesignerPerformance.Measure_Step("Space.Total")
                    ApplyPendingSelection(True)
                End Using
            End If
            e.Handled = True
        ElseIf Not isEditing AndAlso e.Key = Key.Delete Then
            e.Handled = True
            If e.IsRepeat Then Return
            If Not String.IsNullOrEmpty(_selectedNoteIdentity) Then
                Delete_Selected_Note()
            ElseIf _selectedAxisIndexes.Count > 0 Then
                If axisLabelEditor IsNot Nothing Then axisLabelEditor.DeleteSelectedAxisNames()
            Else
                DeleteSelectedBar()
            End If
        End If
    End Sub

    ''' <summary>
    ''' Giải mã kết quả pick/quét từ DrawingVisual thành nhịp, gối, nhóm đai, đoạn bố trí hoặc thanh thép; hỗ trợ Shift bỏ chọn thép dọc.
    ''' </summary>
    Private Sub mainDrawingVisual_Object_Selected(selectedList As List(Of cSTR_DrawingObject_IndentifyData), selectMode As ENUM_SelectMode, mouseButton As MouseButton)
        If _ignoreNextSelection Then
            _ignoreNextSelection = False
            Return
        End If
        If Not _isLoaded OrElse mouseButton <> MouseButton.Left Then
            Return
        End If
        If selectedList Is Nothing OrElse selectedList.Count = 0 Then
            Return
        End If
        _selectedNoteIdentity = Nothing
        selectedList = selectedList.Where(Function(identity) identity IsNot Nothing).Select(Function(identity) Resolve_Piece_Pick_Identity(identity)).ToList()
        If selectMode = ENUM_SelectMode.byWindow AndAlso Try_Select_Join_Breakpoint(selectedList) Then Return
        If clsRCB_RebarJoin.Get_All_Links(_editingBeam.Model, molRender.List_Beam_Rebar_Rendered).Count > 0 Then
            selectedList = Resolve_Joined_Layer_Selection(selectedList)
            If selectedList.Count = 0 Then Return
        End If
        If joinPreviewHost.Visibility = Visibility.Visible Then
            Hide_Join_Preview()
            Present_Drawing(molRender.Data_Object, False, False)
        End If
        If selectMode = ENUM_SelectMode.byPick Then
            Dim spanLengthIdentity As cSTR_DrawingObject_IndentifyData = selectedList.FirstOrDefault(Function(identity) identity IsNot Nothing AndAlso identity.object_type = ENUM_ElementType.Text)
            If spanLengthIdentity IsNot Nothing Then
                Dim spanIndex As Integer
                If Integer.TryParse(CStr(spanLengthIdentity.object_id), spanIndex) Then
                    Edit_Span_Length(spanIndex)
                End If
                Return
            End If
        End If
        Dim axisIndexes As List(Of Integer) = selectedList.Where(Function(identity) identity IsNot Nothing AndAlso identity.object_type = ENUM_ElementType.Truc).Select(Function(identity) CInt(identity.object_part_id)).Where(Function(index) index >= 0 AndAlso index < SYS_ConfigBeam.List_Support.Count).Distinct().OrderBy(Function(index) index).ToList()
        If axisIndexes.Count > 0 Then
            ' Dim clearConcreteSelection As Boolean = _isConcrete3DVisible AndAlso _selectedGeometryTarget.HasValue AndAlso _selectedGeometryTarget.Value = ENUM_RCB_GeometryTarget.Beam
            Dim rebuildInteraction As Boolean = _selectedGeometryTarget.HasValue
            ShowAxisLabelSelection(axisIndexes)
            Refresh_Selection(rebuildInteraction)
            Return
        End If
        If selectMode = ENUM_SelectMode.byPick Then
            Dim geometry As cSTR_RCB_GeometryTarget = Nothing
            For Each identity In selectedList
                If clsRCB_GeometrySelection.Is_Stirrup_Pick(identity) Then
                    Select_Stirrups(identity.object_part_id)
                    Return
                End If
                If clsRCB_GeometrySelection.TryGetTarget(_geometryTargets, identity, geometry) Then
                    SelectGeometry(geometry.Target, geometry.Index)
                    Return
                End If
            Next
        End If
        Dim removeSelection As Boolean = (Keyboard.Modifiers And ModifierKeys.Shift) = ModifierKeys.Shift
        Dim guideIds As New List(Of Integer)
        Dim barIds As New List(Of Integer)
        For Each selectedInfo As cSTR_DrawingObject_IndentifyData In selectedList
            If selectedInfo Is Nothing Then
                Continue For
            End If
            Dim objectId As Integer
            If Not Integer.TryParse(CStr(selectedInfo.object_id), objectId) Then
                Continue For
            End If
            If selectedInfo.object_type = ENUM_ElementType.Model_Line Then
                guideIds.Add(objectId)
            ElseIf selectedInfo.object_type = ENUM_ElementType.Slab_Rebar_Top Then
                barIds.Add(objectId)
            End If
        Next
        If barIds.Count > 0 Then
            If selectMode = ENUM_SelectMode.byPick AndAlso Not removeSelection Then
                _selectedBars.Clear()
                _selectedPieces.Clear()
            End If
            For Each barId In barIds.Distinct()
                Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = barId)
                If rendered Is Nothing OrElse rendered.Segment_List.Count = 0 Then Continue For
                Dim singleGeneratedPiece As Boolean = rendered.Segment_List.Count = 1 AndAlso
                    (Not clsRCB_BarSelection.Is_Piece_Source_Endpoint(rendered, 0, True) OrElse
                     Not clsRCB_BarSelection.Is_Piece_Source_Endpoint(rendered, 0, False))
                If rendered.Segment_List.Count > 1 OrElse singleGeneratedPiece Then
                    Dim parts = selectedList.Where(Function(item) CInt(item.object_id) = barId AndAlso item.object_part_id > 0).Select(Function(item) CInt(item.object_part_id) - 1).Distinct().ToList()
                    If singleGeneratedPiece AndAlso parts.Count = 0 Then parts.Add(0)
                    If removeSelection Then
                        _selectedPieces.Remove(barId)
                    ElseIf parts.Count > 0 Then
                        _selectedPieces(barId) = parts
                    End If
                End If
            Next
            If _selectedPieces.Count > 0 AndAlso Not removeSelection Then
                For Each barId In barIds.Distinct()
                    If _selectedPieces.ContainsKey(barId) Then Continue For
                    Dim cache = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = barId)
                    If cache IsNot Nothing AndAlso cache.Segment_List.Count = 1 Then _selectedPieces(barId) = New List(Of Integer) From {0}
                Next
            End If
            SelectBars(barIds, removeSelection)
        ElseIf _isCreatingBar Then
            SelectGuideSegments(guideIds, removeSelection)
        End If
    End Sub

    ''' <summary>
    ''' Bắt đầu pan/fit hoặc chọn thường; khi đang chờ điểm nhấn chỉ ghi vị trí click và chặn chọn đối tượng phía dưới.
    ''' </summary>
    Private Sub previewHost_PreviewMouseDown(sender As Object, e As MouseButtonEventArgs)
        If e.ChangedButton = MouseButton.Left AndAlso Keyboard.Modifiers = ModifierKeys.None AndAlso Try_Show_Join_Preview(e.GetPosition(mainDrawingVisual)) Then
            e.Handled = True
            Return
        End If
        If e.ChangedButton = MouseButton.Left AndAlso Keyboard.Modifiers = ModifierKeys.None AndAlso Begin_Note_Drag(e.GetPosition(mainDrawingVisual)) Then
            e.Handled = True
            Return
        End If
        If Not String.IsNullOrEmpty(_noteDragIdentity) Then End_Note_Drag(True)
        If e.ChangedButton = MouseButton.Left Then _selectedNoteIdentity = Nothing
        If e.ChangedButton = MouseButton.Middle Then
            ClearDrawingPreview()
            If e.ClickCount = 2 Then
                FitDrawing()
                mainDrawingVisual.Draw(False)
            Else
                _isPanning = True
                ' DrawingVisual nhận MouseDown để quản lý capture, cache và nhịp pan.
                Return
            End If
            e.Handled = True
            Return
        End If
        If e.ChangedButton = MouseButton.Left Then
            _ignoreNextSelection = False
            mainDrawingVisual.Focus()
        End If
    End Sub

    ''' <summary>
    ''' Chuyển MouseMove chuột giữa cho DrawingVisual pan theo frame; giữ xóa snap và chặn thao tác quét đã hủy bằng Escape.
    ''' </summary>
    Private Sub previewHost_PreviewMouseMove(sender As Object, e As MouseEventArgs)
        If Not String.IsNullOrEmpty(_noteDragIdentity) Then
            Update_Note_Drag(e.GetPosition(mainDrawingVisual))
            e.Handled = True
            Return
        End If
        If Not _isLoaded Then
            Return
        End If
        If e.LeftButton = MouseButtonState.Pressed OrElse e.MiddleButton = MouseButtonState.Pressed OrElse e.RightButton = MouseButtonState.Pressed Then
            Clear_Snap_Preview()
        End If
        If _isPanning AndAlso e.MiddleButton = MouseButtonState.Pressed Then
            ' DrawingVisual chỉ ghi vị trí chuột và dùng lại cache hiển thị theo frame.
            Return
        End If
        If _ignoreNextSelection AndAlso e.LeftButton = MouseButtonState.Pressed Then
            e.Handled = True
        End If
    End Sub

    ''' <summary>
    ''' Hoàn tất click ghi chú trước luồng chọn thường; để DrawingVisual nhận MouseUp và hoàn tất pan/capture bằng cơ chế sẵn có.
    ''' </summary>
    Private Sub previewHost_PreviewMouseUp(sender As Object, e As MouseButtonEventArgs)
        If e.ChangedButton = MouseButton.Left AndAlso Not String.IsNullOrEmpty(_noteDragIdentity) Then
            Update_Note_Drag(e.GetPosition(mainDrawingVisual))
            End_Note_Drag(False)
            e.Handled = True
            Return
        End If
        If e.ChangedButton = MouseButton.Middle AndAlso _isPanning Then
            _isPanning = False
        End If
    End Sub

    ''' <summary>
    ''' Xóa preview tạm rồi zoom quanh con trỏ theo bánh xe trong vùng vẽ.
    ''' </summary>
    Private Sub previewHost_PreviewMouseWheel(sender As Object, e As MouseWheelEventArgs)
        If Not String.IsNullOrEmpty(_noteDragIdentity) Then
            e.Handled = True
            Return
        End If
        ClearDrawingPreview()
        Dim mousePosition As Point = e.GetPosition(mainDrawingVisual)
        If e.Delta > 0 Then
            mainDrawingVisual.SYS_Viewport.ZoomIn(mousePosition)
        Else
            mainDrawingVisual.SYS_Viewport.ZoomOut(mousePosition)
        End If
        mainDrawingVisual.Draw(False)
        e.Handled = True
    End Sub

    ''' <summary>
    ''' Giữ highlight quét/pick hiện tại và cập nhật dấu vuông góc nếu đang chọn mốc điểm nhấn.
    ''' </summary>
    Private Sub previewHost_MouseMove(sender As Object, e As MouseEventArgs)
        If Not String.IsNullOrEmpty(_noteDragIdentity) Then Return
        If Not _isLoaded OrElse _isPanning OrElse _ignoreNextSelection Then
            Return
        End If
        If e.MiddleButton = MouseButtonState.Pressed OrElse e.RightButton = MouseButtonState.Pressed Then
            Return
        End If
        RenderSelectionPreview(e.LeftButton = MouseButtonState.Pressed, e.GetPosition(mainDrawingVisual))
        If e.LeftButton = MouseButtonState.Released Then
            Draw_Join_Hover(e.GetPosition(mainDrawingVisual))
        Else
            Clear_Snap_Preview()
        End If
    End Sub

    ''' <summary>
    ''' Xóa hover sau chọn, giữ cây vector còn hiệu lực; chỉ vẽ lại khi cây cũ không còn khớp viewport, không thay tọa độ hoặc kết quả chọn.
    ''' </summary>
    Private Sub previewHost_MouseUp(sender As Object, e As MouseButtonEventArgs)
        If e.ChangedButton = MouseButton.Middle Then Return
        If Not String.IsNullOrEmpty(_noteDragIdentity) Then Return
        If Not _isLoaded OrElse _isPanning Then
            Return
        End If
        Dim retainedRenderer = TryCast(mainDrawingVisual.SYS_DrawingVisual, clsRCB_HoverDrawingVisual)
        If retainedRenderer IsNot Nothing AndAlso retainedRenderer.Has_Scene Then
            ClearDrawingPreview()
            Return
        End If
        _hoverObjects = Nothing
        mainDrawingVisual.SYS_DrawingVisual.Draw(mainDrawingVisual.SYS_ViewportObjectData)
    End Sub

    ''' <summary>
    ''' Xóa preview hover/quét và dấu snap khi rời vùng chọn; giữ các nhánh vector tĩnh nếu cây hiện hành còn hiệu lực.
    ''' </summary>
    Private Sub previewHost_MouseLeave(sender As Object, e As MouseEventArgs)
        If Not String.IsNullOrEmpty(_noteDragIdentity) Then Return
        Clear_Snap_Preview()
        If Not _isLoaded OrElse _isPanning Then
            Return
        End If
        Dim retainedRenderer = TryCast(mainDrawingVisual.SYS_DrawingVisual, clsRCB_HoverDrawingVisual)
        If retainedRenderer IsNot Nothing AndAlso retainedRenderer.Has_Scene Then
            ClearDrawingPreview()
            Return
        End If
        _hoverObjects = Nothing
        mainDrawingVisual.SYS_PreviewVisual.Clear()
        mainDrawingVisual.SYS_DrawingVisual.Draw(mainDrawingVisual.SYS_ViewportObjectData)
    End Sub

#Region "Helper"
    ''' <summary>
    ''' Lấy gợi ý theo bề rộng các thanh đang chọn, mở nhập tay ở chế độ tùy chỉnh và giữ số lượng hiện tại khi nạp lại editor.
    ''' </summary>
    Private Sub RefreshQuantityChoices(bars As IEnumerable(Of cSTR_Beam_Bar_Info), preferredQuantity As Nullable(Of Integer))
        Dim selectedBars = bars.ToList()
        Dim choices As List(Of Integer) = clsRCB_BarCapacity.GetQuantityChoices(SYS_ConfigBeam, selectedBars)
        Dim selectedWidths = selectedBars.Select(Function(bar) clsRCB_BarCapacity.GetControllingWidth(SYS_ConfigBeam, bar))
        barEditor.AllowQuantityInput = selectedBars.Count > 0 AndAlso selectedWidths.All(
            Function(width) width > 0 AndAlso clsRCB_BarCapacity.GetCapacityByWidth(width) = ENUM_Beam_BarCapacity.BarCapacity_Free)
        barEditor.QuantityChoices = choices
        If preferredQuantity.HasValue AndAlso (barEditor.AllowQuantityInput OrElse choices.Contains(preferredQuantity.Value)) Then
            barEditor.SelectedQuantity = preferredQuantity
            Return
        End If
        If choices.Count > 0 Then
            barEditor.SelectedQuantity = choices.First()
        Else
            barEditor.SelectedQuantity = Nothing
        End If
    End Sub

    ''' <summary>
    ''' Áp dụng editor cho nhiều thanh và thử render; cảnh báo trước khi số lượng thép chủ đạt tối đa phải xóa thép M lớp 1 giao nhau.
    ''' Khôi phục thông số ban đầu và các thanh M đã xóa nếu cập nhật hoặc render thất bại.
    ''' </summary>
    Private Function TryUpdateEditedBars(bars As List(Of cSTR_Beam_Bar_Info), showErrors As Boolean) As Boolean
        If _selectedPieces.Count > 0 AndAlso _draftBars.Count = 0 Then
            Return Update_Selected_Pieces(showErrors)
        End If
        Dim middleBarsToRemove As New List(Of cSTR_Beam_Bar_Info)()
        Dim selectedQuantity As Nullable(Of Integer) = barEditor.SelectedQuantity
        If selectedQuantity.HasValue Then
            middleBarsToRemove = clsRCB_BarCapacity.GetMiddleBarsToRemoveAtMaximum(SYS_ConfigBeam, bars, selectedQuantity.Value)
        End If
        If middleBarsToRemove.Count > 0 AndAlso Not ConfirmRemoveMiddleBars(bars, middleBarsToRemove.Count) Then
            RestoreEditorQuantity(bars)
            Return False
        End If
        Dim originals As New Dictionary(Of cSTR_Beam_Bar_Info, cSTR_Beam_Bar_Info)()
        For Each bar In bars
            originals.Add(bar, kcs_common.clsFunc_JSON.JSON_Make_Copy(bar))
        Next
        Dim originalJoins = kcs_common.clsFunc_JSON.JSON_Make_Copy(SYS_ConfigBeam.RebarJoins)
        Dim joinedSources As New Dictionary(Of Integer, List(Of Integer))()
        If _draftBars.Count = 0 AndAlso originalJoins IsNot Nothing AndAlso originalJoins.Count > 0 Then
            For Each bar In SYS_ConfigBeam.Design
                If Not originals.ContainsKey(bar) Then originals.Add(bar, kcs_common.clsFunc_JSON.JSON_Make_Copy(bar))
            Next
            For Each bar In bars
                Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = bar.id)
                If rendered Is Nothing Then Continue For
                Dim indices As New List(Of Integer)()
                For index As Integer = 0 To rendered.Segment_List.Count - 1
                    If rendered.Segment_List(index).JoinId = 0 Then indices.Add(index)
                Next
                If indices.Count > 0 Then joinedSources.Add(bar.id, indices)
            Next
        End If
        Dim removedMiddleBarIndexes As New Dictionary(Of cSTR_Beam_Bar_Info, Integer)()
        For Each middleBar As cSTR_Beam_Bar_Info In middleBarsToRemove
            removedMiddleBarIndexes.Add(middleBar, SYS_ConfigBeam.Design.IndexOf(middleBar))
            SYS_ConfigBeam.Design.Remove(middleBar)
        Next
        Dim success As Boolean = False
        Dim applyCutRebar As Boolean = Not bars.Any(Function(bar) _draftBars.Contains(bar))
        Try
            For Each bar In bars
                If Not TryApplyEditor(bar, showErrors, applyCutRebar) Then
                    Return False
                End If
            Next
            If joinedSources.Count > 0 AndAlso Not clsRCB_BarSelection.Update_Pieces(SYS_ConfigBeam, joinedSources, molRender.List_Beam_Rebar_Rendered, barEditor.SelectedQuantity.Value, barEditor.SelectedDiameter.Value, msg_error) Then
                Me.ShowErrors()
                Return False
            End If
            success = RebuildDrawing(False, showErrors)
            If Not success AndAlso Not showErrors Then Me.ShowErrors()
            If success Then Record_Designer_State()
            Return success
        Finally
            If Not success Then
                Dim messages As New List(Of String)(msg_error)
                For Each item In originals
                    item.Key.Info = item.Value.Info
                    item.Key.PieceInfos = item.Value.PieceInfos
                    item.Key.SNode = item.Value.SNode
                    item.Key.ENode = item.Value.ENode
                    item.Key.Cut_Rebar = item.Value.Cut_Rebar
                    item.Key.Length_ORG = item.Value.Length_ORG
                    item.Key.Length_CutRebar = item.Value.Length_CutRebar
                Next
                SYS_ConfigBeam.RebarJoins = originalJoins
                For Each item In removedMiddleBarIndexes.OrderBy(Function(entry) entry.Value)
                    SYS_ConfigBeam.Design.Insert(Math.Min(item.Value, SYS_ConfigBeam.Design.Count), item.Key)
                Next
                msg_error.Clear()
                msg_error.AddRange(messages)
                If bars.Count > 0 Then LoadBarEditor(bars(0))
            End If
        End Try
    End Function

    ''' <summary>Sửa cả lớp tại mảnh chọn, gồm các thanh đã nối; thử dựng rồi nhận một bước Undo hoặc phục hồi đủ các lớp và liên kết bị ảnh hưởng.</summary>
    Private Function Update_Selected_Pieces(showErrors As Boolean) As Boolean
        msg_error.Clear()
        If Not barEditor.SelectedQuantity.HasValue Then msg_error.Add("Số lượng thép phải là số nguyên lớn hơn 0.")
        If Not barEditor.SelectedDiameter.HasValue Then msg_error.Add("Chưa chọn đường kính thép.")
        If msg_error.Count > 0 Then
            If _selectedBar IsNot Nothing Then LoadBarEditor(_selectedBar)
            If showErrors Then Me.ShowErrors()
            Return False
        End If
        Dim startNode = Read_Piece_Endpoint(True)
        Dim endNode = Read_Piece_Endpoint(False)
        If startNode Is Nothing OrElse endNode Is Nothing Then
            msg_error.Add("L1 và L2 của đầu neo nhập tay phải là số không âm.")
            If showErrors Then Me.ShowErrors()
            Return False
        End If
        Dim first = _selectedPieces.First()
        Dim firstBar = SYS_ConfigBeam.Design.First(Function(item) item.id = first.Key)
        Dim firstRendered = molRender.List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = first.Key)
        Dim changeStart = Piece_Endpoint_Changed(startNode, clsRCB_BarSelection.Get_Piece_Endpoint(firstBar, firstRendered, first.Value.First(), True))
        Dim changeEnd = Piece_Endpoint_Changed(endNode, clsRCB_BarSelection.Get_Piece_Endpoint(firstBar, firstRendered, first.Value.First(), False))
        Dim originals As New Dictionary(Of Integer, cSTR_Beam_Bar_Info)()
        Dim originalJoins = kcs_common.clsFunc_JSON.JSON_Make_Copy(SYS_ConfigBeam.RebarJoins)
        If originalJoins IsNot Nothing AndAlso originalJoins.Count > 0 Then
            For Each bar In SYS_ConfigBeam.Design
                originals(bar.id) = kcs_common.clsFunc_JSON.JSON_Make_Copy(bar)
            Next
        End If
        Dim quantity = barEditor.SelectedQuantity.Value
        Dim diameter = barEditor.SelectedDiameter.Value
        Dim changeInfo As Boolean = False
        For Each entry In _selectedPieces
            Dim bar = SYS_ConfigBeam.Design.First(Function(item) item.id = entry.Key)
            originals(entry.Key) = kcs_common.clsFunc_JSON.JSON_Make_Copy(bar)
            Dim pieces = entry.Value.Select(Function(index) clsRCB_BarSelection.Get_Piece_Bar(bar, index))
            If pieces.Any(Function(piece) piece.Info.N <> quantity OrElse piece.Info.Fi <> diameter) Then changeInfo = True
        Next
        If changeInfo AndAlso Not clsRCB_BarSelection.Update_Pieces(SYS_ConfigBeam, _selectedPieces, molRender.List_Beam_Rebar_Rendered, quantity, diameter, msg_error) Then
            If _selectedBar IsNot Nothing Then LoadBarEditor(_selectedBar)
            Me.ShowErrors()
            Return False
        End If
        For Each entry In _selectedPieces
            Dim bar = SYS_ConfigBeam.Design.First(Function(item) item.id = entry.Key)
            Dim rendered = molRender.List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = entry.Key)
            For Each index In entry.Value
                If changeStart Then Update_Piece_Endpoint(bar, rendered, index, True, startNode)
                If changeEnd Then Update_Piece_Endpoint(bar, rendered, index, False, endNode)
            Next
        Next
        If RebuildDrawing(False, showErrors) Then
            Update_Selected_Pieces_Ex_Commit_Anchor_Transfers(changeStart, changeEnd)
            If _selectedBar IsNot Nothing Then LoadBarEditor(_selectedBar)
            Record_Designer_State()
            Return True
        End If
        Dim failureMessages As New List(Of String)(msg_error)
        For Each entry In originals
            Dim bar = SYS_ConfigBeam.Design.First(Function(item) item.id = entry.Key)
            bar.PieceInfos = entry.Value.PieceInfos
            bar.PieceAnchors = entry.Value.PieceAnchors
            bar.SNode = entry.Value.SNode
            bar.ENode = entry.Value.ENode
        Next
        SYS_ConfigBeam.RebarJoins = originalJoins
        msg_error.Clear()
        msg_error.AddRange(failureMessages)
        If _selectedBar IsNot Nothing Then LoadBarEditor(_selectedBar)
        If Not showErrors Then Me.ShowErrors()
        Return False
    End Function

    ''' <summary>Lưu L1/L2 đã dựng hợp lệ vào đúng đầu mảnh vừa sửa và cập nhật các ô nhập.</summary>
    Private Sub Update_Selected_Pieces_Ex_Commit_Anchor_Transfers(changeStart As Boolean, changeEnd As Boolean)
        If Not changeStart AndAlso Not changeEnd Then Return
        Dim hasTransfer As Boolean = False
        For Each entry In _selectedPieces
            Dim bar = SYS_ConfigBeam.Design.First(Function(item) item.id = entry.Key)
            If bar.PieceAnchors Is Nothing Then Continue For
            Dim rendered = molRender.List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = entry.Key)
            For Each index In entry.Value
                Dim anchors As cSTR_Beam_Bar_Piece_Anchors = Nothing
                If Not bar.PieceAnchors.TryGetValue(index, anchors) Then Continue For
                Dim piece = rendered.Segment_List(index)
                If changeStart AndAlso anchors.Start IsNot Nothing AndAlso piece.StartAnchorTransfer > 0D Then
                    anchors.Start = New cSTR_Beam_Bar_Node With {
                        .AnchorByManual = True,
                        .L1_User = anchors.Start.L1_User - piece.StartAnchorTransfer,
                        .L2_User = anchors.Start.L2_User + piece.StartAnchorTransfer}
                    hasTransfer = True
                End If
                If changeEnd AndAlso anchors.Finish IsNot Nothing AndAlso piece.EndAnchorTransfer > 0D Then
                    anchors.Finish = New cSTR_Beam_Bar_Node With {
                        .AnchorByManual = True,
                        .L1_User = anchors.Finish.L1_User - piece.EndAnchorTransfer,
                        .L2_User = anchors.Finish.L2_User + piece.EndAnchorTransfer}
                    hasTransfer = True
                End If
            Next
        Next
        If hasTransfer AndAlso _selectedBar IsNot Nothing Then LoadBarEditor(_selectedBar)
    End Sub

    Private Function Read_Piece_Endpoint(isStart As Boolean) As cSTR_Beam_Bar_Node
        Dim automatic = If(isStart, barEditor.StartAutomatic, barEditor.EndAutomatic)
        Dim node As New cSTR_Beam_Bar_Node With {.AnchorByManual = Not automatic}
        If automatic Then Return node
        Dim l1 As Decimal
        Dim l2 As Decimal
        If Not TryReadLength(If(isStart, barEditor.StartL1Text, barEditor.EndL1Text), l1) OrElse
           Not TryReadLength(If(isStart, barEditor.StartL2Text, barEditor.EndL2Text), l2) Then Return Nothing
        node.L1_User = l1
        node.L2_User = l2
        Return node
    End Function

    Private Function Piece_Endpoint_Changed(current As cSTR_Beam_Bar_Node, previous As cSTR_Beam_Bar_Node) As Boolean
        If current.AnchorByManual <> previous.AnchorByManual Then Return True
        Return current.AnchorByManual AndAlso (current.L1_User <> previous.L1_User OrElse current.L2_User <> previous.L2_User)
    End Function

    Private Sub Update_Piece_Endpoint(bar As cSTR_Beam_Bar_Info, rendered As cSTR_Beam_Bar_Rendered_Info, index As Integer, isStart As Boolean, node As cSTR_Beam_Bar_Node)
        If clsRCB_BarSelection.Is_Piece_Source_Endpoint(rendered, index, isStart) Then
            UpdateNodeFromEditor(If(isStart, bar.SNode, bar.ENode), Not node.AnchorByManual, node.L1_User, node.L2_User)
            Return
        End If
        If bar.PieceAnchors Is Nothing Then bar.PieceAnchors = New Dictionary(Of Integer, cSTR_Beam_Bar_Piece_Anchors)()
        Dim anchors As cSTR_Beam_Bar_Piece_Anchors = Nothing
        If Not bar.PieceAnchors.TryGetValue(index, anchors) Then anchors = New cSTR_Beam_Bar_Piece_Anchors()
        Dim manual = If(node.AnchorByManual, node, Nothing)
        If isStart Then
            anchors.Start = manual
        Else
            anchors.Finish = manual
        End If
        If anchors.Start Is Nothing AndAlso anchors.Finish Is Nothing Then
            bar.PieceAnchors.Remove(index)
        Else
            bar.PieceAnchors(index) = anchors
        End If
    End Sub

    ''' <summary>
    ''' Hỏi người dùng trước khi xóa thép gia cường M lớp 1 do thép chủ cùng phía được tăng lên số lượng tối đa.
    ''' </summary>
    Private Function ConfirmRemoveMiddleBars(mainBars As IEnumerable(Of cSTR_Beam_Bar_Info), middleBarCount As Integer) As Boolean
        Dim sides As List(Of ENUM_Beam_Bar_Layer) = mainBars.Where(Function(bar) bar IsNot Nothing AndAlso bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR).Select(Function(bar) bar.Layer_ID).Distinct().ToList()
        Dim sideText As String = "cùng phía"
        If sides.Count = 1 Then
            sideText = If(sides.First() = ENUM_Beam_Bar_Layer.TOP, "phía trên", "phía dưới")
        End If
        Dim message As String = "Thép chủ lớp 1 đã đạt số lượng tối đa. " & middleBarCount.ToString(CultureInfo.InvariantCulture) & " thanh thép gia cường lớp 1 " & sideText & " sẽ bị xóa." & Environment.NewLine & "Bạn có muốn tiếp tục?"
        Dim answer = kcs_common_wpf.clsFunc.WPF_MsgBox_Confirm(message)
        Return answer = kcs_common_wpf.clsFunc.ENUM_Dialog_Result.YesOk
    End Function

    ''' <summary>
    ''' Trả ô số lượng về giá trị hiện tại của mô hình khi người dùng không đồng ý xóa thép gia cường.
    ''' </summary>
    Private Sub RestoreEditorQuantity(bars As IEnumerable(Of cSTR_Beam_Bar_Info))
        Dim quantities As List(Of Integer) = bars.Where(Function(bar) bar IsNot Nothing AndAlso bar.Info IsNot Nothing).Select(Function(bar) bar.Info.N).Distinct().ToList()
        _isLoadingEditor = True
        barEditor.SelectedQuantity = If(quantities.Count = 1, New Nullable(Of Integer)(quantities.First()), Nothing)
        _isLoadingEditor = False
    End Sub

    ''' <summary>
    ''' Tô hover thép và đai bằng cây vector giữ lại, dùng cùng dung sai bắt nét của DrawingVisual.
    ''' </summary>
    Private Sub RenderSelectionPreview(isScanning As Boolean, mousePosition As Point)
        mainDrawingVisual.SYS_PreviewVisual.Clear()
        Dim previewObjects As New List(Of cSTR_DrawingObject)()
        Dim stirrupHit As Boolean = False
        Dim worldPoint As cSTR_Point = Nothing
        Dim selectionTolerance As Double
        For Each item As cSTR_DrawingObject In mainDrawingVisual.SYS_PreviewObjectData.Distinct()
            If item.indentify_data Is Nothing Then
                Continue For
            End If
            If _isCreatingBar AndAlso isScanning Then
                If item.indentify_data.object_type = ENUM_ElementType.Model_Line OrElse item.indentify_data.object_type = ENUM_ElementType.Slab_Rebar_Top Then
                    previewObjects.Add(item)
                End If
            ElseIf item.indentify_data.object_type = ENUM_ElementType.Slab_Rebar_Top Then
                previewObjects.Add(item)
            ElseIf Not isScanning AndAlso Not stirrupHit AndAlso item.is_ForSelectObject AndAlso TypeOf item Is cSTR_DrawingLine AndAlso
                clsRCB_GeometrySelection.Is_Stirrup_Pick(item.indentify_data) Then
                ' Cốt đai và bê tông cùng nhịp có thể chung nhóm preview. Chỉ tô nét thực sự trúng con trỏ.
                If worldPoint Is Nothing Then
                    worldPoint = mainDrawingVisual.SYS_Viewport.ScreenToWorld(mousePosition)
                    selectionTolerance = mainDrawingVisual.SYS_Viewport.Get_SelectionTolerence()
                End If
                If item.Check_Select(worldPoint, selectionTolerance) Then
                    previewObjects.Add(item)
                    stirrupHit = True
                End If
            End If
        Next
        Dim hoverColor As ENUM_Color = ENUM_Color.Red
        If isScanning Then hoverColor = ENUM_Color.Orange
        Dim viewportBounds = mainDrawingVisual.SYS_Viewport.Get_WorldBounds()
        Dim hoverRenderer = TryCast(mainDrawingVisual.SYS_DrawingVisual, clsRCB_HoverDrawingVisual)
        Dim hoverIsValid As Boolean = hoverRenderer Is Nothing OrElse hoverRenderer.Has_Hover
        If hoverIsValid AndAlso _hoverObjects IsNot Nothing AndAlso _hoverViewport = viewportBounds AndAlso _hoverColor = hoverColor AndAlso _hoverObjects.SequenceEqual(previewObjects) Then Return
        _hoverObjects = Nothing
        If hoverRenderer IsNot Nothing Then
            If previewObjects.Count > 0 OrElse hoverRenderer.Has_Hover Then
                hoverRenderer.Draw_Hover(mainDrawingVisual.SYS_ViewportObjectData, previewObjects, hoverColor)
            End If
            _hoverObjects = previewObjects
            _hoverViewport = viewportBounds
            _hoverColor = hoverColor
            Return
        End If
        Dim noteBackgrounds = clsRCB_RebarNotes.Create_Note_Highlights(mainDrawingVisual.SYS_ViewportObjectData, previewObjects.Select(Function(item) item.indentify_data))
        Dim hoveredObjects As New List(Of cSTR_DrawingObject)(previewObjects)
        previewObjects = previewObjects.Where(Function(item) Not TypeOf item Is cSTR_DrawingText AndAlso Not TypeOf item Is cSTR_DrawingCircle AndAlso Not TypeOf item Is cSTR_DrawingPolygon).ToList()
        Dim originalColors As New Dictionary(Of cSTR_DrawingObject, ENUM_Color)()
        Dim originalWidths As New Dictionary(Of cSTR_DrawingObject, Double)()
        Try
            For Each item As cSTR_DrawingObject In previewObjects
                originalColors.Add(item, item.stroke_color)
                originalWidths.Add(item, item.display_stroke_multiplier)
                If item.indentify_data.object_type = ENUM_ElementType.Model_Line Then
                    item.stroke_color = ENUM_Color.Green
                Else
                    item.stroke_color = hoverColor
                End If
                item.display_stroke_multiplier = 2
            Next
            Dim highlightDrawing As New List(Of cSTR_DrawingObject)(noteBackgrounds)
            highlightDrawing.AddRange(mainDrawingVisual.SYS_ViewportObjectData)
            mainDrawingVisual.SYS_DrawingVisual.Draw(highlightDrawing)
            _hoverObjects = hoveredObjects
            _hoverViewport = viewportBounds
            _hoverColor = hoverColor
        Finally
            For Each item As cSTR_DrawingObject In previewObjects
                item.stroke_color = originalColors(item)
                item.display_stroke_multiplier = originalWidths(item)
            Next
        End Try
    End Sub

    ''' <summary>
    ''' Khởi tạo lựa chọn số lượng, đường kính, chế độ neo và chiều dài đầu/cuối cho editor thép.
    ''' </summary>
    Private Sub InitializeEditor()
        _isLoadingEditor = True
        barEditor.QuantityChoices = New List(Of Integer) From {1}
        barEditor.DiameterChoices = GetDiameterChoices(16)
        barEditor.SelectedQuantity = 2
        barEditor.SelectedDiameter = 16
        _cutRebar = False
        barEditor.StartL1Text = "0"
        barEditor.StartL2Text = "0"
        barEditor.EndL1Text = "0"
        barEditor.EndL2Text = "0"
        barEditor.StartAutomatic = True
        barEditor.EndAutomatic = True
        barEditor.CapacityMessage = ""
        _isLoadingEditor = False
    End Sub

    ''' <summary>
    ''' Kiểm tra và thêm thép nháp, dựng một lần rồi dùng kết quả hợp lệ để bỏ chọn/hiển thị; lỗi dựng hủy phần thêm, thành công ghi một bước Undo.
    ''' </summary>
    Private Function ConfirmSelection(Optional showErrors As Boolean = True, Optional notify As Boolean = True) As Boolean
        If _draftBars.Count = 0 Then
            SetValidationError("Hãy quét chọn ít nhất một đoạn bố trí thép trước khi xác nhận.", showErrors)
            Return False
        End If
        Dim previousLengths As New Dictionary(Of Integer, Tuple(Of Decimal, Decimal))()
        Dim originalDesign As New List(Of cSTR_Beam_Bar_Info)(SYS_ConfigBeam.Design)
        Dim createdBars As New List(Of cSTR_Beam_Bar_Info)(_draftBars)
        Using clsRCB_DesignerPerformance.Measure_Step("Space.ValidateAndMerge")
            Dim capacityMessage As String = ""
            If Not clsRCB_BarCapacity.TryValidateNewMiddleBars(SYS_ConfigBeam, _draftBars, capacityMessage) Then
                barEditor.CapacityMessage = capacityMessage
                barEditor.PropertiesEnabled = False
                Return False
            End If
            For Each bar As cSTR_Beam_Bar_Info In _draftBars
                If Not TryApplyEditor(bar, showErrors, True) Then
                    Return False
                End If
            Next
            For Each existingBar As cSTR_Beam_Bar_Info In SYS_ConfigBeam.Design
                previousLengths(existingBar.id) = Tuple.Create(existingBar.Length_ORG, existingBar.Length_CutRebar)
            Next
            SYS_ConfigBeam.Design.AddRange(createdBars)
            clsRCB_BarSelection.Merge_Continuous_Bars(SYS_ConfigBeam)
        End Using
        Dim renderData As KCS_DrawingObjectData = Nothing
        If Not RebuildDrawing_Ex_Render(showErrors, renderData) Then
            Dim messages As New List(Of String)(msg_error)
            SYS_ConfigBeam.Design = originalDesign
            msg_error.Clear()
            msg_error.AddRange(messages)
            Return False
        End If
        Dim cutMessages As List(Of String) = GetNewCutRebarMessages(previousLengths)
        Using clsRCB_DesignerPerformance.Measure_Step("Space.Present")
            CancelSelection(False)
            RebuildDrawing_Ex_Present(renderData, False)
        End Using
        Using clsRCB_DesignerPerformance.Measure_Step("Space.Undo")
            Record_Designer_State()
        End Using
        mainDrawingVisual.Focus()
        If notify Then
            Dim assignedMessage As String = "Đã gán thép cho " & createdBars.Count.ToString(CultureInfo.InvariantCulture) & " phạm vi."
            If cutMessages.Count > 0 Then
                Show_Toast(assignedMessage & Environment.NewLine & String.Join(Environment.NewLine, cutMessages), ToastService.ENUM_ToastType.Warning)
            Else
                Show_Toast(assignedMessage, ToastService.ENUM_ToastType.Success)
            End If
        End If
        Return True
    End Function

    ''' <summary>
    ''' Tìm các thanh vừa đổi chiều dài cắt sau xác nhận và tạo thông báo theo số hiệu mảnh của lượt dựng đã chấp nhận cùng chiều dài trước/sau.
    ''' </summary>
    Private Function GetNewCutRebarMessages(previousLengths As Dictionary(Of Integer, Tuple(Of Decimal, Decimal))) As List(Of String)
        Dim messages As New List(Of String)()
        For Each bar As cSTR_Beam_Bar_Info In SYS_ConfigBeam.Design
            If bar Is Nothing OrElse Not bar.Cut_Rebar OrElse bar.Length_ORG <= bar.Length_CutRebar + 0.001D Then
                Continue For
            End If
            Dim previous As Tuple(Of Decimal, Decimal) = Nothing
            Dim existedBefore As Boolean = previousLengths IsNot Nothing AndAlso previousLengths.TryGetValue(bar.id, previous)
            If existedBefore AndAlso previous.Item1.KCS_Equals(bar.Length_ORG, 0.001) AndAlso previous.Item2.KCS_Equals(bar.Length_CutRebar, 0.001) Then
                Continue For
            End If
            Dim barName As String = clsRCB_RebarMarks.Get_Bar_Marks(SYS_ConfigBeam, bar)
            messages.Add("Thanh " & barName & " vừa được cắt chẵn: " & FormatLength(bar.Length_ORG) & " → " & FormatLength(bar.Length_CutRebar) & " mm.")
        Next
        Return messages
    End Function

    ''' <summary>
    ''' Xóa lựa chọn và thanh thép nháp, ẩn panel chỉnh sửa và cập nhật từ cache khi yêu cầu; giữ chữ ký của luồng hủy hiện có.
    ''' </summary>
    Private Sub CancelSelection(Optional redraw As Boolean = True)
        CancelSelection_Ex_Clear_State(redraw, True)
    End Sub

    ''' <summary>Xóa cùng trạng thái chọn; cho phép caller chuyển ngay sang trục giữ panel đến lúc đồng bộ xong, tránh ẩn/hiện trung gian.</summary>
    Private Sub CancelSelection_Ex_Clear_State(redraw As Boolean, clearGeometryPanel As Boolean)
        Hide_Join_Preview()
        ' Dim clearConcreteSelection As Boolean = _isConcrete3DVisible AndAlso _selectedGeometryTarget.HasValue AndAlso _selectedGeometryTarget.Value = ENUM_RCB_GeometryTarget.Beam
        Dim rebuildInteraction As Boolean = _selectedGeometryTarget.HasValue
        _selectedNoteIdentity = Nothing
        If clearGeometryPanel Then ClearGeometrySelection()
        _selectedSegmentIds.Clear()
        _draftBars.Clear()
        _selectedBars.Clear()
        _selectedPieces.Clear()
        _selectedBar = Nothing
        _ignoreNextSelection = False
        ClearDrawingPreview()
        If _isLoaded Then
            UpdateEditorState()
            If redraw Then
                Refresh_Selection(rebuildInteraction)
            End If
        End If
    End Sub

    ''' <summary>
    ''' Xóa dữ liệu preview, overlay và snap tạm trên DrawingVisual.
    ''' </summary>
    Private Sub ClearDrawingPreview()
        _hoverObjects = Nothing
        Dim hoverRenderer = TryCast(mainDrawingVisual.SYS_DrawingVisual, clsRCB_HoverDrawingVisual)
        If hoverRenderer IsNot Nothing AndAlso hoverRenderer.Has_Hover Then
            hoverRenderer.Draw_Hover(mainDrawingVisual.SYS_ViewportObjectData, New List(Of cSTR_DrawingObject)())
        End If
        mainDrawingVisual.SYS_PreviewObjectData.Clear()
        mainDrawingVisual.SYS_PreviewVisual.Clear()
        mainDrawingVisual.SYS_OverlayVisual.Clear()
        Clear_Snap_Preview()
    End Sub

    ''' <summary>
    ''' Thêm/bỏ các đoạn quét trên hàng M/K/K3, tạo thanh nháp và cập nhật tương tác từ cache đã nhận; không dựng lại dầm hoặc cho quét hàng thép chủ.
    ''' </summary>
    Private Sub SelectGuideSegments(selectedIds As List(Of Integer), Optional removeSelection As Boolean = False)
        If selectedIds Is Nothing OrElse selectedIds.Count = 0 Then
            Return
        End If
        ' Dim clearConcreteSelection As Boolean = _isConcrete3DVisible AndAlso _selectedGeometryTarget.HasValue AndAlso _selectedGeometryTarget.Value = ENUM_RCB_GeometryTarget.Beam
        Dim rebuildInteraction As Boolean = _selectedGeometryTarget.HasValue
        ClearGeometrySelection()
        _selectedBar = Nothing
        _selectedBars.Clear()
        _selectedPieces.Clear()
        For Each segment As cSTR_RCB_SelectionSegment In _segments
            Dim lane As cSTR_RCB_SelectionLane = _lanes.First(Function(item) item.Id = segment.LaneId)
            If lane.Location = ENUM_Beam_Bar_Loc.I_BAR OrElse Not selectedIds.Contains(segment.Id) Then
                Continue For
            End If
            If removeSelection Then
                _selectedSegmentIds.Remove(segment.Id)
            Else
                _selectedSegmentIds.Add(segment.Id)
            End If
        Next
        BuildDraftBars()
        UpdateEditorState()
        Refresh_Selection(rebuildInteraction)
    End Sub

    ''' <summary>
    ''' Ghép các đoạn quét liền nhau trên từng hàng thành thanh nháp, nhưng luôn tách thanh tại breakpoint hình học rồi áp dụng thông số editor hiện tại.
    ''' </summary>
    Private Sub BuildDraftBars()
        _draftBars.Clear()
        Dim nextId As Integer = kcs_common.clsFunc.Get_NewID(SYS_ConfigBeam.Design.Cast(Of Object)())
        For Each lane As cSTR_RCB_SelectionLane In _lanes
            Dim selectedSegments As List(Of cSTR_RCB_SelectionSegment) = _segments.Where(Function(segment) segment.LaneId = lane.Id AndAlso _selectedSegmentIds.Contains(segment.Id)).OrderBy(Function(segment) segment.StartPoint.X).ToList()
            Dim firstPoint As cSTR_RCB_SelectionPoint = Nothing
            Dim lastPoint As cSTR_RCB_SelectionPoint = Nothing
            For Each segment As cSTR_RCB_SelectionSegment In selectedSegments
                If firstPoint Is Nothing Then
                    firstPoint = segment.StartPoint
                ElseIf Not lastPoint.X.KCS_Equals(segment.StartPoint.X, 0.001) Then
                    AddDraftBar(firstPoint, lastPoint, nextId)
                    firstPoint = segment.StartPoint
                ElseIf segment.StartPoint.PointType = ENUM_RCB_SelectionPointType.GeometryBreakpoint Then
                    AddDraftBar(firstPoint, lastPoint, nextId)
                    firstPoint = segment.StartPoint
                End If
                lastPoint = segment.EndPoint
            Next
            If firstPoint IsNot Nothing Then
                AddDraftBar(firstPoint, lastPoint, nextId)
            End If
        Next
        If _draftBars.Count = 0 Then
            Return
        End If
        Dim preferredQuantity As Nullable(Of Integer) = barEditor.SelectedQuantity
        RefreshQuantityChoices(_draftBars, preferredQuantity)
        For Each bar As cSTR_Beam_Bar_Info In _draftBars
            TryApplyEditor(bar, False, False)
        Next
    End Sub

    ''' <summary>
    ''' Tạo thanh nháp từ hai điểm chọn, cấp ID/số hiệu kế tiếp và thêm vào danh sách nháp.
    ''' </summary>
    Private Sub AddDraftBar(firstPoint As cSTR_RCB_SelectionPoint, lastPoint As cSTR_RCB_SelectionPoint, ByRef nextId As Integer)
        Dim bar As cSTR_Beam_Bar_Info = CreateSelectionBar(firstPoint, lastPoint)
        If bar Is Nothing Then
            Return
        End If
        bar.id = nextId
        bar.Info.SH = nextId.ToString(CultureInfo.InvariantCulture)
        nextId += 1
        _draftBars.Add(bar)
    End Sub

    ''' <summary>
    ''' Thêm/bỏ chọn thanh theo ID, nạp editor và cập nhật màu/nền từ cache đã nhận; không dựng lại thép, chiều dài hoặc mặt cắt.
    ''' </summary>
    Private Sub SelectBars(selectedIds As List(Of Integer), Optional removeSelection As Boolean = False)
        If selectedIds Is Nothing OrElse selectedIds.Count = 0 Then
            Return
        End If
        ' Dim clearConcreteSelection As Boolean = _isConcrete3DVisible AndAlso _selectedGeometryTarget.HasValue AndAlso _selectedGeometryTarget.Value = ENUM_RCB_GeometryTarget.Beam
        Dim rebuildInteraction As Boolean = _selectedGeometryTarget.HasValue
        ClearGeometrySelection()
        _selectedSegmentIds.Clear()
        _draftBars.Clear()
        For Each bar As cSTR_Beam_Bar_Info In SYS_ConfigBeam.Design
            If Not selectedIds.Contains(bar.id) Then
                Continue For
            End If
            If removeSelection Then
                _selectedBars.Remove(bar)
            ElseIf Not _selectedBars.Contains(bar) Then
                _selectedBars.Add(bar)
            End If
        Next
        _selectedBar = _selectedBars.FirstOrDefault()
        If _selectedBar IsNot Nothing Then
            LoadBarEditor(_selectedBar)
        End If
        UpdateEditorState()
        Refresh_Selection(rebuildInteraction)
    End Sub

    ''' <summary>
    ''' Xóa các thanh đang chọn ngoài thép chủ I; giữ thép chủ lớp 1 trên/dưới và cập nhật preview.
    ''' </summary>
    Private Sub DeleteSelectedBar()
        If _selectedPieces.Count > 0 Then
            Dim candidate = clsRCB_Project.Clone_Model(SYS_ConfigBeam)
            If Not clsRCB_BarSelection.Delete_Pieces(candidate, _selectedPieces, molRender.List_Beam_Rebar_Rendered, msg_error) Then
                Me.ShowErrors()
                Return
            End If
            CommitBeamModel(candidate)
            Return
        End If
        If _selectedBars.Count = 0 Then
            ShowError("Hãy chọn thanh thép cần xoá.")
            Return
        End If
        Dim removableBars = _selectedBars.Where(Function(bar) bar.Loc_ID <> ENUM_Beam_Bar_Loc.I_BAR).ToList()
        If removableBars.Count = 0 Then
            ShowError("Thép chủ lớp 1 trên và dưới luôn được bố trí, không thể xoá. Có thể chỉnh số lượng và đường kính.")
            Return
        End If
        Dim protectedCount As Integer = _selectedBars.Count - removableBars.Count
        Dim removableIds As New HashSet(Of Integer)(removableBars.Select(Function(bar) bar.id))
        Dim updated = clsRCB_Project.Clone_Model(SYS_ConfigBeam)
        updated.Design.RemoveAll(Function(bar) removableIds.Contains(bar.id))
        If Not CommitBeamModel(updated) Then Return
        Dim message As String = "Đã xoá " & removableBars.Count.ToString(CultureInfo.InvariantCulture) & " thanh thép."
        If protectedCount > 0 Then
            message &= " Giữ lại thép chủ lớp 1 trên và dưới."
        End If
        Show_Toast(message, ToastService.ENUM_ToastType.Success)
    End Sub

    ''' <summary>
    ''' Tạo thanh từ hai điểm khác nhau trên cùng hàng bố trí, xác định lớp/vị trí và hai node theo nhịp.
    ''' </summary>
    Private Function CreateSelectionBar(firstPoint As cSTR_RCB_SelectionPoint, lastPoint As cSTR_RCB_SelectionPoint) As cSTR_Beam_Bar_Info
        If firstPoint Is Nothing OrElse lastPoint Is Nothing Then
            Return Nothing
        End If
        If firstPoint.LaneId <> lastPoint.LaneId OrElse firstPoint.X.KCS_Equals(lastPoint.X, 0.001) Then
            Return Nothing
        End If
        Dim lane As cSTR_RCB_SelectionLane = _lanes.FirstOrDefault(Function(item) item.Id = firstPoint.LaneId)
        If lane Is Nothing Then
            Return Nothing
        End If
        Dim startPoint = firstPoint
        Dim endPoint = lastPoint
        If firstPoint.X > lastPoint.X Then
            startPoint = lastPoint
            endPoint = firstPoint
        End If
        Dim startNode As cSTR_Beam_Bar_Node = Nothing
        Dim endNode As cSTR_Beam_Bar_Node = Nothing
        If Not clsRCB_BarSelection.Try_Create_Station_Node(SYS_ConfigBeam, startPoint, True, startNode, msg_error) Then Return Nothing
        If Not clsRCB_BarSelection.Try_Create_Station_Node(SYS_ConfigBeam, endPoint, False, endNode, msg_error) Then Return Nothing
        Dim bar As New cSTR_Beam_Bar_Info()
        bar.id = kcs_common.clsFunc.Get_NewID(SYS_ConfigBeam.Design.Cast(Of Object)())
        bar.Layer_ID = lane.Layer
        bar.Loc_ID = lane.Location
        bar.Info.N = 2
        bar.Info.Fi = 16
        bar.Info.SH = bar.id.ToString(CultureInfo.InvariantCulture)
        bar.SNode = startNode
        bar.ENode = endNode
        Return bar
    End Function

    ''' <summary>
    ''' Kiểm tra số lượng, đường kính và L1/L2; chỉ cập nhật thông tin thép/neo khi toàn bộ giá trị hợp lệ. Cờ cắt chẵn chỉ được đưa vào model khi luồng gọi đã xác nhận thanh, không áp dụng cho preview đang quét.
    ''' </summary>
    Private Function TryApplyEditor(bar As cSTR_Beam_Bar_Info, showValidationErrors As Boolean, Optional applyCutRebar As Boolean = True) As Boolean
        msg_error.Clear()
        Dim quantity As Integer
        Dim diameter As Integer
        Dim selectedQuantity As Nullable(Of Integer) = barEditor.SelectedQuantity
        Dim selectedDiameter As Nullable(Of Integer) = barEditor.SelectedDiameter
        Dim startL1 As Decimal
        Dim startL2 As Decimal
        Dim endL1 As Decimal
        Dim endL2 As Decimal
        If Not selectedQuantity.HasValue OrElse selectedQuantity.Value <= 0 Then
            msg_error.Add("Số lượng thép phải lớn hơn 0.")
        Else
            quantity = selectedQuantity.Value
            Dim quantityMessage As String = ""
            If Not clsRCB_BarCapacity.TryValidateQuantity(SYS_ConfigBeam, bar, quantity, quantityMessage) Then
                msg_error.Add(quantityMessage)
            End If
        End If
        If Not selectedDiameter.HasValue OrElse selectedDiameter.Value <= 0 Then
            msg_error.Add("Đường kính thép phải lớn hơn 0.")
        Else
            diameter = selectedDiameter.Value
        End If
        If Not barEditor.StartAutomatic AndAlso (Not TryReadLength(barEditor.StartL1Text, startL1) OrElse Not TryReadLength(barEditor.StartL2Text, startL2)) Then
            msg_error.Add("L1 và L2 đầu thanh phải là số không âm.")
        End If
        If Not barEditor.EndAutomatic AndAlso (Not TryReadLength(barEditor.EndL1Text, endL1) OrElse Not TryReadLength(barEditor.EndL2Text, endL2)) Then
            msg_error.Add("L1 và L2 cuối thanh phải là số không âm.")
        End If
        If msg_error.Count > 0 Then
            LoadBarEditor(bar)
            If showValidationErrors Then
                Me.ShowErrors()
            End If
            Return False
        End If
        bar.Info.N = quantity
        bar.Info.Fi = diameter
        bar.Cut_Rebar = applyCutRebar AndAlso _cutRebar
        UpdateNodeFromEditor(bar.SNode, barEditor.StartAutomatic, startL1, startL2)
        UpdateNodeFromEditor(bar.ENode, barEditor.EndAutomatic, endL1, endL2)
        Return True
    End Function

    ''' <summary>
    ''' Gán trạng thái neo thủ công và chiều dài L1/L2; node theo điểm chọn luôn dùng Kiểu 2 nội bộ để renderer xử lý đúng tọa độ station.
    ''' </summary>
    Private Sub UpdateNodeFromEditor(node As cSTR_Beam_Bar_Node, isAutomatic As Boolean, length1 As Decimal, length2 As Decimal)
        Dim changed As Boolean = node.AnchorByManual = isAutomatic OrElse node.L1_User <> length1 OrElse node.L2_User <> length2
        If changed Then node.PreserveManualAnchorDimensions = Not isAutomatic
        node.AnchorByManual = Not isAutomatic
        If node.IsSpanStation Then
            node.Type = ENUM_TYPE_STARTEND.Kieu2
        End If
        node.L1_User = length1
        node.L2_User = length2
    End Sub

    ''' <summary>
    ''' Nạp thông số một thanh vào editor, cập nhật số lượng, đường kính, chế độ tự động và L1/L2 của hai đầu.
    ''' </summary>
    Private Sub LoadBarEditor(bar As cSTR_Beam_Bar_Info)
        Dim startNode = bar.SNode
        Dim endNode = bar.ENode
        If _selectedPieces.ContainsKey(bar.id) Then
            Dim index = _selectedPieces(bar.id).First()
            Dim rendered = molRender.List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = bar.id)
            startNode = clsRCB_BarSelection.Get_Piece_Endpoint(bar, rendered, index, True)
            endNode = clsRCB_BarSelection.Get_Piece_Endpoint(bar, rendered, index, False)
            bar = clsRCB_BarSelection.Get_Piece_Bar(bar, index)
        End If
        _isLoadingEditor = True
        Dim selectedBars As New List(Of cSTR_Beam_Bar_Info)()
        If _selectedBars.Count > 0 Then
            selectedBars.AddRange(_selectedBars)
        Else
            selectedBars.Add(bar)
        End If
        RefreshQuantityChoices(selectedBars, bar.Info.N)
        barEditor.DiameterChoices = GetDiameterChoices(bar.Info.Fi)
        barEditor.SelectedDiameter = bar.Info.Fi
        barEditor.StartAutomatic = Not startNode.AnchorByManual
        barEditor.EndAutomatic = Not endNode.AnchorByManual
        _cutRebar = bar.Cut_Rebar
        barEditor.StartL1Text = FormatLength(startNode.L1_User)
        barEditor.StartL2Text = FormatLength(startNode.L2_User)
        barEditor.EndL1Text = FormatLength(endNode.L1_User)
        barEditor.EndL2Text = FormatLength(endNode.L2_User)
        _isLoadingEditor = False
    End Sub

    ''' <summary>
    ''' Đồng bộ khả năng sửa, panel thép, số nhịp, hướng dẫn và thông tin thanh theo lựa chọn hiện tại.
    ''' </summary>
    Private Sub UpdateEditorState()
        If SYS_ConfigBeam Is Nothing Then
            barEditor.PropertiesEnabled = False
            barEditorHost.Visibility = Visibility.Collapsed
            Title = "Thiết kế dầm"
            Return
        End If
        Dim bars As List(Of cSTR_Beam_Bar_Info) = _selectedBars
        If _draftBars.Count > 0 Then
            bars = _draftBars
        End If
        Dim hasBarSelection As Boolean = bars.Count > 0
        Dim capacityMessage As String = ""
        Dim canAddMiddleBars As Boolean = _draftBars.Count = 0 OrElse clsRCB_BarCapacity.TryValidateNewMiddleBars(SYS_ConfigBeam, _draftBars, capacityMessage)
        barEditor.CapacityMessage = capacityMessage
        barEditor.PropertiesEnabled = hasBarSelection AndAlso canAddMiddleBars
        barEditor.EndpointsEnabled = hasBarSelection AndAlso canAddMiddleBars
        barEditorHost.Visibility = If(hasBarSelection, Visibility.Visible, Visibility.Collapsed)
        Title = "Thiết kế dầm " & txtBeamName.Text.Trim()
        If _isCreatingBar Then
            barEditor.Instructions = "Quét các đoạn M/K/K3 → Space gán thép · Bấm thanh đã có để sửa · Delete xoá · ESC bỏ chọn"
        Else
            barEditor.Instructions = "Quét chọn thanh đã có để sửa cả thanh · ESC bỏ chọn · Delete xóa thanh"
        End If

        If _selectedPieces.Count > 0 Then
            barEditor.Instructions = "Số lượng là tổng cả lớp, gồm thanh đã nối · Đổi đường kính áp dụng cả các lớp nối liền"
        End If
        If bars.Count > 0 Then
            Dim bar As cSTR_Beam_Bar_Info = bars.First()

            If _draftBars.Count > 0 Then
                barEditor.BarSummary = "Số hiệu " & clsRCB_RebarMarks.Get_Bar_Marks(SYS_ConfigBeam, bar) & " · " & bar.Info.Get_TextNotes().Replace("%%c", "Ø") & " · Chiều dài cập nhật sau khi gán thép"
            ElseIf _selectedPieces.ContainsKey(bar.id) Then
                Dim pieceIndex = _selectedPieces(bar.id).First()
                Dim rendered = molRender.List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = bar.id)
                Dim piece = rendered.Segment_List(pieceIndex)
                Dim effective = clsRCB_BarSelection.Get_Piece_Bar(bar, pieceIndex)
                barEditor.BarSummary = "Mảnh " & (pieceIndex + 1) & "/" & rendered.Segment_List.Count & " · Số hiệu " & piece.Mark & " · " & GetBarCaption(effective, piece.Length_CutRebar).Replace("%%c", "Ø")
            Else
                barEditor.BarSummary = "Số hiệu " & clsRCB_RebarMarks.Get_Bar_Marks(SYS_ConfigBeam, bar) & " · " & GetBarCaption(bar, GetRenderedBarLength(bar)).Replace("%%c", "Ø")
                barEditor.BarSummary &= Environment.NewLine & "Chiều dài thật: " & FormatLength(bar.Length_ORG) & " mm"
            End If
        Else
            barEditor.BarSummary = "—"
        End If
    End Sub

    ''' <summary>
    ''' Render bản nháp, tạo hàng chọn/highlight, gắn XData và làm mới bộ đệm snap; chỉ đổi drawing khi render thành công.
    ''' </summary>
    Private Function RebuildDrawing(fitPreview As Boolean, Optional showErrors As Boolean = True) As Boolean
        Dim renderData As KCS_DrawingObjectData = Nothing
        If Not RebuildDrawing_Ex_Render(showErrors, renderData) Then
            Return False
        End If
        RebuildDrawing_Ex_Present(renderData, fitPreview)
        Return True
    End Function

    ''' <summary>
    ''' Kiểm tra bản nháp và dựng đầy đủ thép, ghi chú, mặt cắt vào cache chung; chỉ trả kết quả hợp lệ, chưa thay bản vẽ tương tác.
    ''' </summary>
    Private Function RebuildDrawing_Ex_Render(showErrors As Boolean, ByRef renderData As KCS_DrawingObjectData) As Boolean
        renderData = Nothing
        If Not String.IsNullOrEmpty(_noteDragIdentity) Then End_Note_Drag(True)
        If Not _isLoaded OrElse SYS_ConfigBeam Is Nothing Then
            Return False
        End If
        Dim messages As List(Of String) = Nothing
        Dim isRendered As Boolean
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Total")
            If _drawing.Count = 0 Then
                Dim candidate = clsRCB_Project.Clone_Model(SYS_ConfigBeam)
                If clsRCB_DesignerRender.Try_Prepare_Model(candidate, messages) Then
                    Dim snapshot As cSTR_RCB_RenderResult = Nothing
                    isRendered = clsRCB_DesignerRender.Try_RCB_Render_Ex_Snapshot(candidate, _workingSettings, snapshot, messages, _renderCache)
                    If isRendered Then
                        SYS_ConfigBeam.Design = candidate.Design
                        For index As Integer = 0 To SYS_ConfigBeam.List_Beam.Count - 1
                            SYS_ConfigBeam.List_Beam(index).StirrupSettings = candidate.List_Beam(index).StirrupSettings
                            SYS_ConfigBeam.List_Beam(index).StirrupZones = candidate.List_Beam(index).StirrupZones
                        Next
                        clsRCB_DesignerRender.Apply_Rendered_Result(SYS_ConfigBeam, snapshot)
                        renderData = snapshot.Drawing
                    End If
                End If
            Else
                isRendered = clsRCB_DesignerRender.Try_RCB_Render_Ex_Cached(SYS_ConfigBeam, renderData, messages, _renderCache)
            End If
        End Using
        If Not isRendered Then
            msg_error.Clear()
            If messages IsNot Nothing Then
                msg_error.AddRange(messages)
            End If
            If msg_error.Count = 0 Then
                msg_error.Add("Không dựng được hình dầm từ dữ liệu hiện tại.")
            End If
            If showErrors Then
                Me.ShowErrors()
            End If
            Return False
        End If
        Return True
    End Function

    ''' <summary>
    ''' Trình bày đầy đủ một kết quả dựng mới, cập nhật bộ đệm tương tác, hình 2D và mặt cắt qua cùng bộ trình bày; không tính lại thép hoặc ghi lịch sử.
    ''' </summary>
    Private Sub RebuildDrawing_Ex_Present(renderData As KCS_DrawingObjectData, fitPreview As Boolean)
        Hide_Join_Preview()
        Present_Drawing(renderData, fitPreview, True)
    End Sub

    ''' <summary>Đổi màu/nền phần lựa chọn vừa thêm/bớt trên primitive đã nạp, giữ palette/chỉ mục khi chuyển giữa thép, đoạn quét và trục. Chỉ nạp lại khi preview/theme hoặc vùng hình học đã đổi.</summary>
    Private Sub Refresh_Selection(Optional rebuildInteraction As Boolean = False)
        If Not String.IsNullOrEmpty(_noteDragIdentity) Then End_Note_Drag(True)
        ClearDrawingPreview()
        If molRender.Data_Object Is Nothing OrElse molRender.Data_Object.Count = 0 Then
            RebuildDrawing(False)
            Return
        End If
        Dim isUpdated As Boolean = False
        If Not rebuildInteraction Then
            Dim owner As New cSTR_RCB_DrawingBeamOwner With {.BeamId = _editingBeam.id, .BeamName = txtBeamName.Text.Trim(), .FloorId = _ownerFloorId}
            isUpdated = _selectionRenderer.Try_Update_Selection(mainDrawingVisual, _drawing, Refresh_Selection_Ex_Get_Pieces(), owner, _selectedSegmentIds, _selectedAxisIndexes, _selectedStirrupSpanIndex)
        End If
        If isUpdated Then
            Dim retainedRenderer = TryCast(mainDrawingVisual.SYS_DrawingVisual, clsRCB_HoverDrawingVisual)
            Dim isPresented As Boolean = False
            If retainedRenderer IsNot Nothing Then
                isPresented = retainedRenderer.Try_Draw_Selection(mainDrawingVisual.SYS_ViewportObjectData, _selectionRenderer.Changed_Primitives)
            End If
            If Not isPresented Then mainDrawingVisual.Draw(False)
        Else
            Present_Drawing(molRender.Data_Object, False, False)
        End If
        ' If clearConcreteSelection Then
            ' If _isConcrete3DVisible Then Refresh_Concrete3D(False)
        ' End If
    End Sub

    ''' <summary>Lấy metadata thật của các mảnh đang chọn từ cache render; giữ quy tắc chọn riêng mảnh và bỏ phần không có hình học.</summary>
    Private Function Refresh_Selection_Ex_Get_Pieces() As List(Of cSTR_DrawingObject_IndentifyData)
        Dim result As New List(Of cSTR_DrawingObject_IndentifyData)()
        For Each bar In _selectedBars
            Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = bar.id)
            If rendered Is Nothing Then Continue For
            For pieceIndex As Integer = 0 To rendered.Segment_List.Count - 1
                If rendered.Segment_List(pieceIndex).RenderPoints.Count < 2 Then Continue For
                If _selectedPieces.ContainsKey(bar.id) AndAlso Not _selectedPieces(bar.id).Contains(pieceIndex) Then Continue For
                result.Add(New cSTR_DrawingObject_IndentifyData With {.object_id = bar.id, .object_part_id = pieceIndex + 1, .object_type = ENUM_ElementType.Slab_Rebar_Top})
            Next
        Next
        Refresh_Selection_Ex_Add_Joined_Pieces(result)
        Return result
    End Function

    ''' <summary>Ghép bản sao tương tác trung tính và nạp chỉ mục màu/nền một lần cho kết quả đã nhận. Kết quả mới cập nhật mặt cắt; chuyển loại đối tượng chỉ nạp lại phần tương tác từ cache.</summary>
    Private Sub Present_Drawing(renderData As KCS_DrawingObjectData, fitPreview As Boolean, updateModelViews As Boolean)
        If _selectionTextHeight <= 0 Then
            Dim availableWidth As Double = Math.Max(400, mainDrawingVisual.ActualWidth - 220)
            Dim totalLength As Decimal = SYS_ConfigBeam.List_Beam.Sum(Function(span) span.Length)
            _selectionTextHeight = Math.Max(Get_TextHeight(clsFunc_RCB.Get_Draw_Scale(SYS_ConfigBeam, SYS_Config_Settings)), totalLength / CDec(availableWidth) * 16)
        End If
        If Not String.IsNullOrEmpty(_selectedNoteIdentity) AndAlso Not renderData.Any(Function(item) clsRCB_RebarNotes.Get_Note_Identity(item.xdata) = _selectedNoteIdentity) Then
            _selectedNoteIdentity = Nothing
        End If
        Dim textHeight As Decimal = _selectionTextHeight
        If updateModelViews Then
            ' Mốc, mảnh, ghi chú và kích thước trong panel thuộc riêng kết quả đã nhận trước đó.
            If joinPreviewHost.Visibility = Visibility.Visible Then Hide_Join_Preview()
            _lanes = clsRCB_BarSelection.CreateLanes(SYS_ConfigBeam, textHeight, molRender.List_Segment_Top, molRender.List_Segment_Bottom)
            clsRCB_BarSelection.Place_Lanes(_lanes, renderData, textHeight)
            _segments = clsRCB_BarSelection.CreateSegments(_lanes)
            _geometryTargets = clsRCB_GeometrySelection.CreateTargets(molRender.List_Region_Support, molRender.List_Region_Beam)
            Dim joinMessages As New List(Of String)()
            If Not clsRCB_RebarJoin.Try_Update_Join_Availability(SYS_ConfigBeam, molRender.List_Beam_Rebar_Rendered, molRender.List_Region_Beam, molRender.List_Region_Support, _lanes, joinMessages) Then
                Editor_ValidationFailed(joinMessages)
            End If
        End If
        _drawing = New KCS_DrawingObjectData()
        Dim highlightedTarget = _selectedGeometryTarget
        _drawing.AddRange(clsRCB_GeometrySelection.CreateSelectionDrawing(_geometryTargets, highlightedTarget, _selectedGeometryIndex, fillSelected:=True))
        _drawing.AddRange(clsRCB_FloorRenderer.RCB_Render_Ex_Copy_Drawing(renderData))
        Dim laneDrawing = clsRCB_BarSelection.DrawLanes(_lanes, SYS_ConfigBeam, textHeight, _selectedJoinLane, _selectedJoinX)
        _drawing.AddRange(laneDrawing)
        Present_Drawing_Ex_Update_Legend(laneDrawing)
        _drawing.AddRange(clsRCB_RebarNotes.Create_Note_Pick_Regions(_drawing))
        SetSelectableObjects()
        AddSelectionDrawing(textHeight)
        Prepare_Piece_Pick_Identities()
        If updateModelViews Then
            'Tạo bản sao riêng cho viewport Designer, không ghép joint vào nguồn mặt cắt dùng lại khi render.
            _sectionDrawing = clsRCB_FloorRenderer.RCB_Render_Ex_Copy_Drawing(molRender.Section_Data_Object)
            If SYS_Config_Settings.Misc.InsertRebarJoinDetails Then
                Dim jointSource As New cSTR_RCB_RenderResult With {
                    .RenderedModel = SYS_ConfigBeam,
                    .RenderedBars = molRender.List_Beam_Rebar_Rendered,
                    .BeamRegions = molRender.List_Region_Beam,
                    .SupportRegions = molRender.List_Region_Support}
                clsRCB_RebarJoin.Append_To_Sheet(_sectionDrawing, jointSource, txtBeamName.Text.Trim(), SYS_Config_Settings)
            End If
            clsRCB_DesignerRender.Arrange_Section_Preview(_sectionDrawing, clsFunc_RCB.Get_Draw_Scale(SYS_ConfigBeam, SYS_Config_Settings))
            Update_Drawing_Beam_Owner()
        Else
            clsRCB_DrawingXData.Set_Beam_Owner(_drawing, _editingBeam.id, txtBeamName.Text.Trim(), _ownerFloorId)
        End If
        mainDrawingVisual.config_DrawingScale = clsFunc_RCB.Get_Draw_Scale(SYS_ConfigBeam, SYS_Config_Settings)
        mainDrawingVisual.Mouse_Event = ENUM_MouseEvent.Select
        mainDrawingVisual.isMouseMovePreview = True
        mainDrawingVisual.isShow_Coordinate = False
        Dim owner As New cSTR_RCB_DrawingBeamOwner With {.BeamId = _editingBeam.id, .BeamName = txtBeamName.Text.Trim(), .FloorId = _ownerFloorId}
        Using clsRCB_DesignerPerformance.Measure_Step("Present.SelectionIndex")
            _selectionRenderer.Set_Drawing(mainDrawingVisual, _drawing, _piecePickIdentities, owner, renderData)
            _selectionRenderer.Try_Update_Selection(mainDrawingVisual, _drawing, Refresh_Selection_Ex_Get_Pieces(), owner, _selectedSegmentIds, _selectedAxisIndexes, _selectedStirrupSpanIndex)
        End Using
        If updateModelViews Then
            _isSectionPreviewDirty = True
            Present_Section_Preview()
        End If
        If fitPreview AndAlso Not _isPreviewInitialized Then
            FitDrawing()
            _isPreviewInitialized = True
        End If
        If updateModelViews AndAlso _isSectionPreviewVisible AndAlso _sectionDrawing.Count > 0 Then
            FitSectionDrawing()
        End If
        Using clsRCB_DesignerPerformance.Measure_Step("Present.Snap")
            Refresh_Snap_State()
        End Using
        mainDrawingVisual.Draw(False)
        If updateModelViews Then
            If _isSectionPreviewVisible Then sectionDrawingVisual.Draw(False)
            ' If _isConcrete3DVisible Then Refresh_Concrete3D(False)
        End If
    End Sub

    ''' <summary>Hiện đúng các loại điểm thực sự được vẽ trên làn chọn; thu gọn cả biểu tượng, nhãn và khoảng cách của mục ẩn.</summary>
    Private Sub Present_Drawing_Ex_Update_Legend(laneDrawing As KCS_DrawingObjectData)
        Dim breakpoints = laneDrawing.OfType(Of cSTR_DrawingPolygon)().Where(Function(item) item.xdata = "RCB_JOIN_BREAKPOINT")
        Dim colors As New HashSet(Of System.Windows.Media.Color)(breakpoints.Select(Function(item) item.fill_brush_byInput))
        legendStandardPoints.Visibility = If(laneDrawing.OfType(Of cSTR_DrawingCircle)().Any(), Visibility.Visible, Visibility.Collapsed)
        legendBreakpoints.Visibility = If(colors.Contains(System.Windows.Media.Color.FromRgb(255, 179, 0)), Visibility.Visible, Visibility.Collapsed)
        legendJoinablePoints.Visibility = If(colors.Contains(System.Windows.Media.Colors.Red), Visibility.Visible, Visibility.Collapsed)
        legendDiameterMismatch.Visibility = If(colors.Contains(System.Windows.Media.Colors.MediumPurple), Visibility.Visible, Visibility.Collapsed)
        Dim hasVisibleItem As Boolean = False
        For Each item As FrameworkElement In {legendStandardPoints, legendBreakpoints, legendJoinablePoints, legendDiameterMismatch}
            item.Margin = New Thickness(0)
            If item.Visibility <> Visibility.Visible Then Continue For
            If hasVisibleItem Then item.Margin = New Thickness(14, 0, 0, 0)
            hasVisibleItem = True
        Next
        selectionLegend.Visibility = If(hasVisibleItem, Visibility.Visible, Visibility.Collapsed)
    End Sub

    ''' <summary>Đồng bộ checkbox với ghi chú thực tế: mẫu đơn giản và phương án thép tách rời luôn có số/quy cách, không ghi đè cấu hình chung khi đổi model hoặc Undo/Redo.</summary>
    Private Sub Update_Rebar_Note_Toggle()
        Dim previousLoading As Boolean = _isLoadingEditor
        _isLoadingEditor = True
        Try
            Dim requiresFullNotes As Boolean = clsRCB_QuickBeamEntry.Requires_Full_Rebar_Notes(_editingBeam.Model) OrElse _editingBeam.Model.ShowDetachedLongitudinalBars
            chkShowReinforcementNotes.IsEnabled = Not requiresFullNotes
            chkShowReinforcementNotes.IsChecked = requiresFullNotes OrElse _workingSettings.Misc.ShowMiddleBarNotes
        Finally
            _isLoadingEditor = previousLoading
        End Try
    End Sub

    ''' <summary>
    ''' Bật/tắt đồng thời ghi chú I/M, K/K3 và chống phình cho dầm thông thường; chín mẫu đơn giản luôn bật. Lưu sau khi dựng hợp lệ, khôi phục lựa chọn và bản vẽ nếu dựng hoặc lưu thất bại.
    ''' </summary>
    Private Sub ReinforcementNotes_Changed(sender As Object, e As RoutedEventArgs)
        If Not _isLoaded OrElse _isLoadingEditor OrElse _workingSettings Is Nothing OrElse _workingSettings.Misc Is Nothing Then
            Return
        End If
        If clsRCB_QuickBeamEntry.Requires_Full_Rebar_Notes(_editingBeam.Model) Then
            Update_Rebar_Note_Toggle()
            Return
        End If
        Dim previousValue As Boolean = _workingSettings.Misc.ShowMiddleBarNotes
        Dim selectedValue As Boolean = chkShowReinforcementNotes.IsChecked = True
        If selectedValue = previousValue Then
            Return
        End If
        msg_error.Clear()
        _workingSettings.Misc.ShowMiddleBarNotes = selectedValue
        Dim isRendered As Boolean = RebuildDrawing(False, False)
        Dim isSaved As Boolean = False
        If isRendered Then
            isSaved = _workingSettings.Save(msg_error)
        End If
        If Not isSaved Then
            Dim failureMessages As New List(Of String)(msg_error)
            _workingSettings.Misc.ShowMiddleBarNotes = previousValue
            Update_Rebar_Note_Toggle()
            If isRendered Then RebuildDrawing(False, False)
            msg_error.Clear()
            msg_error.AddRange(failureMessages)
            ShowErrors()
            Return
        End If
        If _previousSettings IsNot Nothing AndAlso _previousSettings.Misc IsNot Nothing Then
            _previousSettings.Misc.ShowMiddleBarNotes = selectedValue
        End If
    End Sub

    ''' <summary>Hiện Progress trong suốt đổi cách thể hiện, commit/Undo và cập nhật hình; luôn đóng và khôi phục tương tác, giữ rollback của CommitBeamModel.</summary>
    Private Sub cbbLongitudinalPresentation_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
        If Not _isLoaded OrElse _isLoadingEditor OrElse _isChangingLongitudinalPresentation OrElse _editingBeam Is Nothing OrElse _editingBeam.Model Is Nothing Then Return
        Dim selectedIndex As Integer = cbbLongitudinalPresentation.SelectedIndex
        If selectedIndex <> 0 AndAlso selectedIndex <> 1 Then Return
        Dim selected As Boolean = selectedIndex = 1
        If selected = _editingBeam.Model.ShowDetachedLongitudinalBars Then Return
        msg_error.Clear()
        Dim title As String = "RCB – Đang đổi cách thể hiện thép dọc"
        Dim message As String = "Đang kiểm tra và dựng thép trong bê tông..."
        If selected Then
            title = "RCB – Đang tách thép dọc"
            message = "Đang kiểm tra và dựng các lớp thép tách rời..."
        End If
        Dim progress As New clsProgressBar(title)
        Dim previousEnabled As Boolean = IsEnabled
        Dim unexpectedMessage As String = String.Empty
        _isChangingLongitudinalPresentation = True
        Try
            designerSettingsPopup.IsOpen = False
            IsEnabled = False
            progress.IsIndeterminate = True
            progress.Progress_Label = message
            progress.Show()
            Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.Background, New Action(Sub() progress.Progress_Label = message))
            Dim updated = clsRCB_Project.Clone_Model(_editingBeam.Model)
            updated.ShowDetachedLongitudinalBars = selected
            updated.LongitudinalPresentationIsManual = True
            CommitBeamModel(updated)
            progress.Progress_Label = "Đang cập nhật bản vẽ..."
            RefreshBeamEditors()
            FitDrawing()
            mainDrawingVisual.Draw(False)
            Dispatcher.Invoke(System.Windows.Threading.DispatcherPriority.Background, New Action(Sub() progress.Progress_Label = "Đang cập nhật bản vẽ..."))
        Catch ex As Exception
            unexpectedMessage = "Không đổi được cách thể hiện thép dọc: " & ex.Message
        Finally
            Try
                progress.Hide()
            Finally
                IsEnabled = previousEnabled
                _isChangingLongitudinalPresentation = False
                If IsVisible Then Activate()
            End Try
        End Try
        If Not String.IsNullOrWhiteSpace(unexpectedMessage) Then
            msg_error.Clear()
            msg_error.Add(unexpectedMessage)
            ShowErrors()
        End If
    End Sub

    ''' <summary>
    ''' Đổi cách thể hiện đai và lưu sau khi preview hợp lệ; giữ model, lựa chọn, viewport và khôi phục chế độ cũ khi dựng hoặc lưu lỗi.
    ''' </summary>
    Private Sub cbbStirrupDisplay_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
        If Not _isLoaded OrElse _isLoadingEditor OrElse _workingSettings Is Nothing OrElse _workingSettings.Misc Is Nothing Then
            Return
        End If
        Dim hasBeamOverride As Boolean = _editingBeam IsNot Nothing AndAlso _editingBeam.Model IsNot Nothing AndAlso _editingBeam.Model.SymbolicStirrupDisplayOverride.HasValue
        Dim previousValue As Boolean = _workingSettings.Misc.ShowSymbolicStirrups
        Dim previousOverride As Nullable(Of Boolean) = Nothing
        If hasBeamOverride Then
            previousOverride = _editingBeam.Model.SymbolicStirrupDisplayOverride
            previousValue = previousOverride.Value
        End If
        Dim selectedValue As Boolean = cbbStirrupDisplay.SelectedIndex = 1
        If selectedValue = previousValue Then
            Return
        End If
        msg_error.Clear()
        _workingSettings.Misc.ShowSymbolicStirrups = selectedValue
        If hasBeamOverride Then
            _editingBeam.Model.SymbolicStirrupDisplayOverride = selectedValue
        End If
        Dim isRendered As Boolean = RebuildDrawing(False, False)
        Dim isSaved As Boolean = False
        If isRendered Then
            isSaved = _workingSettings.Save(msg_error)
        End If
        If Not isSaved Then
            Dim failureMessages As New List(Of String)(msg_error)
            _workingSettings.Misc.ShowSymbolicStirrups = previousValue
            If hasBeamOverride Then
                _editingBeam.Model.SymbolicStirrupDisplayOverride = previousOverride
            End If
            If previousValue Then
                cbbStirrupDisplay.SelectedIndex = 1
            Else
                cbbStirrupDisplay.SelectedIndex = 0
            End If
            If isRendered Then RebuildDrawing(False, False)
            msg_error.Clear()
            msg_error.AddRange(failureMessages)
            ShowErrors()
            Return
        End If
        If _previousSettings IsNot Nothing AndAlso _previousSettings.Misc IsNot Nothing Then
            _previousSettings.Misc.ShowSymbolicStirrups = selectedValue
        End If
        If hasBeamOverride Then Record_Designer_State()
    End Sub

    ''' <summary>
    ''' Zoom extents drawing mặt cắt khi vùng hiển thị mặt cắt đổi kích thước.
    ''' </summary>
    Private Sub sectionPreviewHost_SizeChanged(sender As Object, e As SizeChangedEventArgs)
        If Not _isSectionPreviewVisible OrElse sectionDrawingVisual Is Nothing OrElse _sectionDrawing Is Nothing OrElse _sectionDrawing.Count = 0 Then
            Return
        End If
        FitSectionDrawing()
        sectionDrawingVisual.Draw(False)
    End Sub

    ''' <summary>
    ''' Thiết lập đối tượng có thể pick và ưu tiên ID; trục chỉ nhận chọn tại chữ tên/ID, không nhận đường trục hoặc vòng tròn. Giữ chọn hình học, guide hợp lệ và thanh thép.
    ''' </summary>
    Private Sub SetSelectableObjects()
        For Each item As cSTR_DrawingObject In _drawing
            item.is_ForSelectObject = False
            If clsRCB_RebarNotes.Get_Note_Identity(item.xdata) = "RCB_JOIN_BREAKPOINT" Then
                item.is_ForSelectObject = item.indentify_data IsNot Nothing
                Continue For
            End If
            If clsRCB_GeometrySelection.Set_Stirrup_Pick_Target(item, SYS_ConfigBeam.List_Beam) Then Continue For
            If item.xdata IsNot Nothing AndAlso item.xdata.StartsWith("RCB_GEOMETRY_", StringComparison.Ordinal) Then
                item.is_ForSelectObject = True
                Continue For
            End If
            If item.xdata IsNot Nothing AndAlso item.xdata.StartsWith("RCB_AXIS_", StringComparison.Ordinal) Then
                item.is_ForSelectObject = TypeOf item Is cSTR_DrawingText
                Continue For
            End If
            If item.xdata IsNot Nothing AndAlso item.xdata.StartsWith("RCB_SPAN_LENGTH_", StringComparison.Ordinal) Then
                item.is_ForSelectObject = True
                Continue For
            End If
            If item.indentify_data Is Nothing Then
                Continue For
            End If
            If item.indentify_data.object_type = ENUM_ElementType.Model_Line AndAlso item.xdata IsNot Nothing AndAlso item.xdata.StartsWith("RCB_GUIDE_", StringComparison.Ordinal) Then
                Dim lane As cSTR_RCB_SelectionLane = _lanes.FirstOrDefault(Function(value) value.Id = CInt(item.indentify_data.object_part_id))
                item.is_ForSelectObject = _isCreatingBar AndAlso lane IsNot Nothing AndAlso lane.Location <> ENUM_Beam_Bar_Loc.I_BAR
            ElseIf item.xdata IsNot Nothing AndAlso item.xdata.StartsWith("RCB_NOTE_PICK_", StringComparison.Ordinal) Then
                item.is_ForSelectObject = True
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_Rebar OrElse
                   (item.indentify_data.object_type = ENUM_ElementType.Slab_Rebar_Top AndAlso item.xdata IsNot Nothing AndAlso item.xdata.StartsWith("RCB_BAR_", StringComparison.Ordinal)) Then
                item.is_ForSelectObject = True
                item.indentify_data.order_id = 1000000 + CInt(item.indentify_data.object_id)
            End If
        Next
    End Sub

    ''' <summary>
    ''' Dựng làn/nhãn chiều dài trung tính; bộ cập nhật chọn riêng tô màu đoạn, trục và mảnh sau khi nạp primitive để giữ đúng màu gốc khi bỏ chọn.
    ''' </summary>
    Private Sub AddSelectionDrawing(textHeight As Decimal)
        Dim drawScale = clsFunc_RCB.Get_Draw_Scale(SYS_ConfigBeam, SYS_Config_Settings)
        Dim captionHeight As Decimal = 2D * Get_TextHeight(drawScale)
        Dim laneCaptions As New List(Of (LaneId As Integer, Label As cSTR_DrawingText, IsJoined As Boolean))()
        For Each bar As cSTR_Beam_Bar_Info In SYS_ConfigBeam.Design
            Dim lane = _lanes.FirstOrDefault(Function(item) item.Layer = bar.Layer_ID AndAlso item.Location = bar.Loc_ID)
            Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = bar.id)
            If rendered Is Nothing Then Continue For
            Dim rangeSource = rendered
            If rendered.Segment_List.Any(Function(piece) piece.JoinId > 0) Then
                rangeSource = New cSTR_Beam_Bar_Rendered_Info With {.bar_id = rendered.bar_id, .Info = rendered.Info, .Segment_List = rendered.Segment_List.Where(Function(piece) piece.JoinId = 0).ToList()}
            End If
            Dim assignedRanges = clsRCB_BarSelection.Create_Assigned_Piece_Ranges(SYS_ConfigBeam, lane, bar, rangeSource)
            For pieceIndex As Integer = 0 To rendered.Segment_List.Count - 1
                Dim piece = rendered.Segment_List(pieceIndex)
                If piece.RenderPoints.Count < 2 Then Continue For
                If piece.Info.N = 0 Then Continue For
                Dim scheduleRow = CTK.clsCTK_Shape.Get_Piece_Shape(piece)
                Dim displayLength = clsRCB_RebarSchedule.Get_Schedule_Length(scheduleRow)
                Dim caption = piece.Info.Get_TextNotes() & " · L=" & displayLength.ToString("0", CultureInfo.InvariantCulture) & " mm"
                If Not String.IsNullOrWhiteSpace(piece.Mark) Then caption = piece.Mark & " · " & caption
                Dim startX = piece.RenderPoints.Min(Function(point) point.X)
                Dim endX = piece.RenderPoints.Max(Function(point) point.X)
                If lane IsNot Nothing Then
                    Dim laneStartX As Decimal = startX
                    Dim laneEndX As Decimal = endX
                    If piece.JoinId = 0 AndAlso pieceIndex < assignedRanges.Count AndAlso assignedRanges(pieceIndex) IsNot Nothing Then
                        laneStartX = assignedRanges(pieceIndex).StartPoint.X
                        laneEndX = assignedRanges(pieceIndex).EndPoint.X
                    End If
                    Dim annotation = AddAssignedLaneBar(bar, lane, laneStartX, laneEndX, caption, textHeight, captionHeight, ENUM_Color.White, pieceIndex + 1)
                    laneCaptions.Add((lane.Id, annotation, piece.JoinId > 0))
                End If
            Next
        Next
        For Each laneGroup In laneCaptions.GroupBy(Function(item) item.LaneId)
            If Not laneGroup.Any(Function(item) item.IsJoined) Then Continue For
            Dim captions = laneGroup.Select(Function(item) item.Label).OrderBy(Function(label) label.insertPoint.X).ToList()
            AddSelectionDrawing_Ex_Arrange_Captions(captions, CDbl(captionHeight) / 2)
        Next
        UpdateEditorState()
    End Sub

    ''' <summary>Tách nhãn trên cùng làn theo bounds chữ thực, giữ thứ tự từ trái sang phải. Hai lượt dồn ngược chiều chia đều độ dịch quanh vị trí nhãn ban đầu.</summary>
    Private Sub AddSelectionDrawing_Ex_Arrange_Captions(captions As List(Of cSTR_DrawingText), gap As Double)
        If captions.Count < 2 Then Return
        Dim bounds = captions.Select(Function(label) clsRCB_TextMeasure.Get_Bounds(label)).ToArray()
        Dim shiftRight(captions.Count - 1) As Double
        For index As Integer = 1 To captions.Count - 1
            Dim previousRight = bounds(index - 1).Right + shiftRight(index - 1)
            shiftRight(index) = Math.Max(0, previousRight + gap - bounds(index).Left)
        Next
        Dim shiftLeft As Double = 0
        For index As Integer = captions.Count - 1 To 0 Step -1
            If index < captions.Count - 1 Then
                Dim nextLeft = bounds(index + 1).Left + shiftLeft
                shiftLeft = Math.Min(0, nextLeft - gap - bounds(index).Right)
            End If
            captions(index).insertPoint.X += CDec((shiftRight(index) + shiftLeft) / 2)
        Next
    End Sub

    ''' <summary>
    ''' Gán mã tương tác riêng cho mỗi mảnh và dùng chung mã đó giữa mặt đứng/làn chọn, để hover của DrawingVisual không gom theo thanh nguồn.
    ''' Chỉ thay identity của đối tượng hiển thị; giữ XData, thứ tự pick và mã nguồn trong ánh xạ cục bộ của Designer.
    ''' </summary>
    Private Sub Prepare_Piece_Pick_Identities()
        _piecePickIdentities.Clear()
        Dim pickIdsByPiece As New Dictionary(Of String, Integer)(StringComparer.Ordinal)
        Dim nextPickId As Integer = -1
        For Each item As cSTR_DrawingObject In _drawing
            Dim logicalIdentity = item.indentify_data
            If logicalIdentity Is Nothing OrElse logicalIdentity.object_type <> ENUM_ElementType.Slab_Rebar_Top OrElse logicalIdentity.object_part_id <= 0 Then
                Continue For
            End If
            Dim key As String = logicalIdentity.object_id.ToString(CultureInfo.InvariantCulture) & ":" & logicalIdentity.object_part_id.ToString(CultureInfo.InvariantCulture)
            Dim pickId As Integer
            If Not pickIdsByPiece.TryGetValue(key, pickId) Then
                pickId = nextPickId
                nextPickId -= 1
                pickIdsByPiece.Add(key, pickId)
                _piecePickIdentities.Add(pickId, kcs_common.clsFunc_JSON.JSON_Make_Copy(logicalIdentity))
            End If
            Dim displayIdentity = kcs_common.clsFunc_JSON.JSON_Make_Copy(logicalIdentity)
            displayIdentity.object_id = pickId
            item.indentify_data = displayIdentity
        Next
    End Sub

    ''' <summary>Giải mã identity tương tác thành ID thanh và mảnh nguồn; không sửa identity của đối tượng DrawingVisual.</summary>
    Private Function Resolve_Piece_Pick_Identity(identity As cSTR_DrawingObject_IndentifyData) As cSTR_DrawingObject_IndentifyData
        Dim logicalIdentity As cSTR_DrawingObject_IndentifyData = Nothing
        If identity IsNot Nothing AndAlso identity.object_type = ENUM_ElementType.Slab_Rebar_Top AndAlso _piecePickIdentities.TryGetValue(identity.object_id, logicalIdentity) Then
            Return logicalIdentity
        End If
        Return identity
    End Function

    ''' <summary>
    ''' Lấy các đối tượng hình học thép render thuộc ID của một thanh trong drawing hiện tại.
    ''' </summary>
    Private Function GetRenderedBarPieces(bar As cSTR_Beam_Bar_Info) As List(Of cSTR_DrawingStructureElement_Rebar)
        Return _drawing.OfType(Of cSTR_DrawingStructureElement_Rebar)().Where(Function(item) item.indentify_data IsNot Nothing AndAlso Resolve_Piece_Pick_Identity(item.indentify_data).object_id = bar.id).ToList()
    End Function

    ''' <summary>
    ''' Trả chiều dài gia công đã được renderer tính và loại móc 45 độ hiển thị của lớp M; chỉ cộng hình học drawing làm phương án dự phòng khi model chưa có chiều dài.
    ''' </summary>
    Private Function GetRenderedBarLength(bar As cSTR_Beam_Bar_Info) As Decimal
        If bar IsNot Nothing AndAlso bar.Length_CutRebar > 0 Then
            Return bar.Length_CutRebar
        End If
        Dim length As Decimal = 0
        For Each piece As cSTR_DrawingStructureElement_Rebar In GetRenderedBarPieces(bar)
            For index As Integer = 1 To piece.points.Count - 1
                length += piece.points(index - 1).Get_KhoangCach_to_Point(piece.points(index))
            Next
        Next
        Return length
    End Function

    ''' <summary>
    ''' Tạo nội dung số lượng/đường kính kèm tổng chiều dài thanh để hiển thị trên hàng bố trí.
    ''' </summary>
    Private Function GetBarCaption(bar As cSTR_Beam_Bar_Info, length As Decimal) As String
        Return bar.Info.Get_TextNotes() & " · L=" & FormatLength(length) & " mm"
    End Function

    ''' <summary>
    ''' Vẽ khoảng hiển thị trên làn bằng màu xanh/cam và gắn metadata mảnh; khoảng sơ đồ thép chủ không thay chiều dài thật trong nhãn.
    ''' </summary>
    Private Function AddAssignedLaneBar(bar As cSTR_Beam_Bar_Info, lane As cSTR_RCB_SelectionLane, startX As Decimal, endX As Decimal, caption As String, textHeight As Decimal, captionHeight As Decimal, color As ENUM_Color, Optional piecePart As Integer = 0) As cSTR_DrawingText
        Dim points As New List(Of cSTR_Point) From {New cSTR_Point(startX, lane.Y), New cSTR_Point(endX, lane.Y)}
        Dim line As cSTR_DrawingPolyline = _drawing.Add_Polyline(points, ENUM_DrawingObjectLayer.KHONG_IN)
        line.stroke_color = ENUM_Color.Green
        If color = ENUM_Color.Orange Then
            line.stroke_color = ENUM_Color.Orange
        End If
        line.line_type = ENUM_LineType.Continuous
        line.line_thickness = ENUM_LineThickness.Medium
        line.display_stroke_multiplier = 2
        line.layer = ENUM_DrawingObjectLayer.KHONG_IN
        line.is_NotForCAD = True
        line.is_ForSelectObject = True
        line.order_id = 18
        line.xdata = "RCB_ASSIGNED_" & bar.id.ToString(CultureInfo.InvariantCulture)
        line.indentify_data = New cSTR_DrawingObject_IndentifyData()
        line.indentify_data.object_type = ENUM_ElementType.Slab_Rebar_Top
        line.indentify_data.object_id = bar.id
        line.indentify_data.object_part_id = piecePart
        line.indentify_data.order_id = 1000000 + bar.id
        Dim noteY As Decimal = lane.Y + 0.75 * textHeight
        If lane.Layer = ENUM_Beam_Bar_Layer.BOTTOM Then
            noteY = lane.Y - 0.75 * textHeight
        End If
        Dim laneCaptionHeight As Decimal = 0.55 * textHeight
        Dim noteX As Decimal = (startX + endX) / 2 + 1.2 * laneCaptionHeight
        Dim annotation = AddDrawingText(noteX, noteY, caption, captionHeight, color)
        _selectionRenderer.Register_Caption(annotation, bar.id, piecePart)
        Return annotation
    End Function

    ''' <summary>
    ''' Chuyển node theo gối hoặc station trong nhịp thành điểm có tọa độ X và nhãn trên hàng bố trí.
    ''' </summary>
    Private Function GetBarSelectionPoint(node As cSTR_Beam_Bar_Node, laneId As Integer) As cSTR_RCB_SelectionPoint
        Dim point As New cSTR_RCB_SelectionPoint()
        point.LaneId = laneId
        point.Label = GetNodeLabel(node)
        point.StationOrigin = node.StationOrigin
        If node.IsSpanStation Then
            point.SpanIndex = node.SpanIndex
            point.Distance = node.Distance
            point.X = SYS_ConfigBeam.Return_Position_by_Point(node.SpanIndex) + node.Distance
        Else
            point.SpanIndex = Math.Min(node.ID, SYS_ConfigBeam.List_Beam.Count - 1)
            point.X = SYS_ConfigBeam.Return_Position_by_Point(node.ID)
            point.Distance = point.X - SYS_ConfigBeam.Return_Position_by_Point(point.SpanIndex)
        End If
        Return point
    End Function

    ''' <summary>
    ''' Thêm chữ căn giữa theo màu yêu cầu vào preview, đánh dấu chỉ dùng cho giao diện và không xuất CAD.
    ''' </summary>
    Private Function AddDrawingText(x As Decimal, y As Decimal, text As String, height As Decimal, color As ENUM_Color) As cSTR_DrawingText
        Dim note As cSTR_DrawingText = _drawing.Add_Text(New cSTR_Point(x, y), text, height, 0, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.TEXT)
        note.stroke_color = color
        note.is_NotForCAD = True
        note.order_id = 20
        Return note
    End Function

    ''' <summary>
    ''' Tính bounds các đối tượng drawing dầm và zoom vừa vùng hiển thị với khoảng đệm.
    ''' </summary>
    Private Sub FitDrawing()
        Dim bounds As Rect = Rect.Empty
        For Each item As cSTR_DrawingObject In _drawing
            Dim itemBounds As Rect = clsRCB_TextMeasure.Get_Bounds(item)
            If Not itemBounds.IsEmpty Then
                bounds.Union(itemBounds)
            End If
        Next
        If Not bounds.IsEmpty Then
            mainDrawingVisual.SYS_Viewport.ZoomToWorldRect(bounds, 20)
        End If
    End Sub

    ''' <summary>
    ''' Tính bounds mặt cắt và zoom vừa DrawingVisual riêng của mặt cắt.
    ''' </summary>
    Private Sub FitSectionDrawing()
        Dim bounds = clsRCB_FloorRenderer.Get_Preview_Bounds(_sectionDrawing)
        If Not bounds.IsEmpty Then
            sectionDrawingVisual.SYS_Viewport.ZoomToWorldRect(bounds, 20)
        End If
    End Sub

    ''' <summary>
    ''' Thay danh sách lỗi bằng một thông báo rồi hiển thị qua luồng lỗi Designer.
    ''' </summary>
    Private Sub ShowError(message As String)
        msg_error.Clear()
        msg_error.Add(message)
        Me.ShowErrors()
    End Sub

    ''' <summary>
    ''' Phát ValidationFailed với bản sao danh sách lỗi và hiển thị toast lỗi không trùng nội dung.
    ''' </summary>
    Private Sub ShowErrors()
        RaiseEvent ValidationFailed(New List(Of String)(msg_error))
        Show_Toast(msg_error.FirstOrDefault(), ToastService.ENUM_ToastType.Error)
    End Sub

    ''' <summary>Hiển thị thông báo ở góc phải phía trên vùng bản vẽ, bên dưới hàng nhập liệu theo bố cục hiện tại của form.</summary>
    Private Sub Show_Toast(message As String, type As ToastService.ENUM_ToastType)
        Dim root = TryCast(Content, UIElement)
        Dim drawingTop = previewHost.TranslatePoint(New Point(0, 0), root).Y
        Dim offsetY = CInt(Math.Ceiling(drawingTop)) + 5
        ToastService.Show(Me, message, type, offsetY:=offsetY)
    End Sub

    ''' <summary>
    ''' Đọc chiều dài không âm, chấp nhận dấu phẩy thập phân bằng cách chuyển sang định dạng invariant.
    ''' </summary>
    Private Function TryReadLength(input As String, ByRef value As Decimal) As Boolean
        Dim text As String = input.Trim().Replace(",", ".")
        Return Decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, value) AndAlso value >= 0
    End Function

    ''' <summary>
    ''' Tạo nhãn gối hoặc nhịp/khoảng cách cho node để hiển thị trên hàng bố trí.
    ''' </summary>
    Private Function GetNodeLabel(node As cSTR_Beam_Bar_Node) As String
        If node.IsSpanStation Then
            Return "Nhịp " & (node.SpanIndex + 1).ToString(CultureInfo.InvariantCulture) & " · " & FormatLength(node.Distance) & " mm"
        End If
        Return "Gối " & (node.ID + 1).ToString(CultureInfo.InvariantCulture)
    End Function

    ''' <summary>
    ''' Định dạng chiều dài theo invariant với tối đa hai chữ số thập phân.
    ''' </summary>
    Private Function FormatLength(value As Decimal) As String
        Return value.ToString("0.##", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>
    ''' Dùng danh sách đường kính chung, loại giá trị sai/trùng và bổ sung đường kính hiện tại trước khi sắp tăng dần.
    ''' </summary>
    Private Function GetDiameterChoices(currentDiameter As Integer) As List(Of Integer)
        Dim diameters As List(Of Integer) = kcs_common.KCS_Config_Object.Get_Fi_List()
        diameters = diameters.Where(Function(value) value > 0).Distinct().ToList()
        If currentDiameter > 0 AndAlso Not diameters.Contains(currentDiameter) Then
            diameters.Add(currentDiameter)
        End If
        Return diameters.OrderBy(Function(value) value).ToList()
    End Function
#End Region
#Region "Keo ghi chu"
    ''' <summary>Bắt đầu giữ cụm ghi chú vùng B bằng hit test hiện có; dùng nguồn render chỉ đọc, không sao chép toàn bản vẽ hoặc thay model/lịch sử khi chỉ click.</summary>
    Private Function Begin_Note_Drag(screenPoint As Point) As Boolean
        If Not _isLoaded OrElse _isPanning OrElse molRender.Data_Object Is Nothing Then Return False
        Dim point = mainDrawingVisual.SYS_Viewport.ScreenToWorld(screenPoint)
        Dim tolerance As Decimal = CDec(4D / Math.Max(0.000001D, mainDrawingVisual.SYS_Viewport.Scale))
        Dim identity As String = Nothing
        Dim anchorX As Decimal
        If Not _selectionRenderer.Pick_Note(molRender.Data_Object, point, tolerance, identity, anchorX) Then Return False
        _noteDragIdentity = identity
        _selectedNoteIdentity = identity
        _noteDragLeftSide = Nothing
        _noteDragLastPoint = screenPoint
        _noteDragAnchorX = anchorX
        _noteDragCurrentX = anchorX
        _noteDragStart = screenPoint
        _noteDragMoved = False
        _noteDragValid = True
        _noteDragSource = molRender.Data_Object
        _ignoreNextSelection = False
        mainDrawingVisual.Focus()
        Clear_Snap_Preview()
        mainDrawingVisual.Mouse_Event = ENUM_MouseEvent.None
        mainDrawingVisual.CaptureMouse()
        Return True
    End Function

    ''' <summary>Xem trước theo X chuột, tự bám biên bê tông 100 mm và giữ đúng chân thép; không ghi vị trí chưa được thả chuột vào model.</summary>
    Private Sub Update_Note_Drag(screenPoint As Point)
        _noteDragLastPoint = screenPoint
        If String.IsNullOrEmpty(_noteDragIdentity) Then Return
        If Not _noteDragMoved AndAlso Math.Abs(screenPoint.X - _noteDragStart.X) < SystemParameters.MinimumHorizontalDragDistance Then Return
        _noteDragMoved = True
        Dim origin = mainDrawingVisual.SYS_Viewport.ScreenToWorld(_noteDragStart)
        Dim current = mainDrawingVisual.SYS_Viewport.ScreenToWorld(screenPoint)
        Dim anchorX As Decimal = _noteDragAnchorX + current.X - origin.X
        Dim moved As KCS_DrawingObjectData = Nothing
        Dim msg_error As New List(Of String)()
        If _noteDragGroup Is Nothing Then
            _noteDragGroup = clsRCB_RebarNotes.Try_Move_Note_Ex_Get_Group(_noteDragSource, _noteDragIdentity)
            ClearDrawingPreview()
        End If
        _noteDragValid = clsRCB_RebarNotes.Try_Place_Note_Drag(_noteDragGroup, _noteDragIdentity, anchorX, _noteDragLeftSide, moved, msg_error)
        If Not _noteDragValid Then Return
        _noteDragCurrentX = anchorX
        Dim renderer = DirectCast(mainDrawingVisual.SYS_DrawingVisual, clsRCB_HoverDrawingVisual)
        If Not renderer.Has_Scene Then mainDrawingVisual.Draw(False)
        For Each item In moved
            item.stroke_color = ENUM_Color.Orange
            item.is_ForSelectObject = False
        Next
        renderer.Draw_Note_Drag(moved)
    End Sub

    ''' <summary>Thả chuột nhận một bước Undo sau kiểm tra; chỉ khôi phục preview nếu đã kéo/Space. Click thường chọn qua primitive có sẵn, không nạp lại bản vẽ.</summary>
    Private Sub End_Note_Drag(cancel As Boolean)
        If String.IsNullOrEmpty(_noteDragIdentity) Then Return
        Dim identity = _noteDragIdentity
        Dim source = _noteDragSource
        Dim wasMoved = _noteDragMoved
        Dim wasValid = _noteDragValid
        Dim anchorX = _noteDragCurrentX
        Dim side = _noteDragLeftSide
        _noteDragIdentity = Nothing
        _noteDragSource = Nothing
        _noteDragGroup = Nothing
        mainDrawingVisual.Mouse_Event = ENUM_MouseEvent.Select
        mainDrawingVisual.ReleaseMouseCapture()
        If wasMoved Then DirectCast(mainDrawingVisual.SYS_DrawingVisual, clsRCB_HoverDrawingVisual).Clear_Note_Drag()
        If cancel Then
            _selectedNoteIdentity = Nothing
            Return
        End If
        If Not wasMoved Then
            Dim glyph = source.FirstOrDefault(Function(item) item.xdata = identity AndAlso item.indentify_data IsNot Nothing)
            If glyph IsNot Nothing Then
                mainDrawingVisual_Object_Selected(New List(Of cSTR_DrawingObject_IndentifyData) From {glyph.indentify_data}, ENUM_SelectMode.byPick, MouseButton.Left)
                _selectedNoteIdentity = identity
            End If
            Return
        End If
        If Not wasValid OrElse (Math.Abs(anchorX - _noteDragAnchorX) <= 0.001D AndAlso Not side.HasValue) Then Return
        Dim msg_error As New List(Of String)()
        Dim updated As cSTR_RCB_INFO = Nothing
        Dim updatedDrawing As KCS_DrawingObjectData = Nothing
        If Not clsRCB_EditService.Try_Edit_Rebar_Note(SYS_ConfigBeam, source, identity, anchorX, side, _renderCache, updated, updatedDrawing, msg_error) Then
            Editor_ValidationFailed(msg_error)
            Return
        End If
        Commit_Note_Change(updated, updatedDrawing)
    End Sub

    ''' <summary>Xóa một hàng ghi chú trong Design và ghi một bước Undo, kể cả khi thao tác chọn cũng nhận ra thanh thép.</summary>
    Private Sub Delete_Selected_Note()
        Dim updated As cSTR_RCB_INFO = Nothing
        Dim updatedDrawing As KCS_DrawingObjectData = Nothing
        If Not clsRCB_EditService.Try_Delete_Rebar_Note(SYS_ConfigBeam, molRender.Data_Object, _selectedNoteIdentity, updated, updatedDrawing, msg_error) Then
            ShowErrors()
            Return
        End If

        If Commit_Note_Change(updated, updatedDrawing) Then CancelSelection()
    End Sub

    ''' <summary>Nhận bản vẽ chỉnh ghi chú và ghi một bước Undo; nếu thao tác thất bại, phục hồi bản vẽ và bản nháp trước khi đổi.</summary>
    Private Function Commit_Note_Change(updated As cSTR_RCB_INFO, updatedDrawing As KCS_DrawingObjectData) As Boolean
        Dim previous = _editingBeam.Model
        Dim previousDrawing = molRender.Data_Object
        Dim selectedIds As New HashSet(Of Integer)(_selectedBars.Select(Function(bar) bar.id))
        Dim activeId As Nullable(Of Integer) = Nothing
        If _selectedBar IsNot Nothing Then activeId = _selectedBar.id
        Dim accepted As Boolean = False
        Dim failure As String = Nothing
        Try
            _editingBeam.Model = updated
            SYS_ConfigBeam = updated
            molRender.Data_Object = updatedDrawing
            Commit_Note_Change_Ex_Rebind_Selection(updated, selectedIds, activeId)
            Present_Drawing(updatedDrawing, False, False)
            accepted = Record_Designer_State()
        Catch ex As Exception
            failure = "Không hiển thị được thay đổi ghi chú: " & ex.Message
        Finally
            If Not accepted Then
                _editingBeam.Model = previous
                SYS_ConfigBeam = previous
                molRender.Data_Object = previousDrawing
                Commit_Note_Change_Ex_Rebind_Selection(previous, selectedIds, activeId)
                Present_Drawing(previousDrawing, False, False)
            End If
        End Try
        If failure IsNot Nothing Then Editor_ValidationFailed(New List(Of String) From {failure})
        Return accepted
    End Function

    ''' <summary>Space khi giữ chuột chỉ đảo chiều preview tại X hiện tại, không ghi model/lịch sử trước khi thả.</summary>
    Private Function Toggle_Note_Drag_Direction() As Boolean
        If String.IsNullOrEmpty(_noteDragIdentity) Then Return False
        Dim origin = mainDrawingVisual.SYS_Viewport.ScreenToWorld(_noteDragStart)
        Dim current = mainDrawingVisual.SYS_Viewport.ScreenToWorld(_noteDragLastPoint)
        Dim anchorX As Decimal = _noteDragAnchorX + current.X - origin.X
        Dim key As String = Nothing
        Dim msg_error As New List(Of String)()
        Dim flipped As KCS_DrawingObjectData = Nothing
        Dim isLeft As Boolean
        If Not clsRCB_RebarNotes.Try_Flip_Note_Ex_At_X(_noteDragSource, _noteDragIdentity, anchorX, _noteDragLeftSide, flipped, key, isLeft, msg_error) Then Return False
        _noteDragLeftSide = isLeft
        _noteDragMoved = True
        Update_Note_Drag(_noteDragLastPoint)
        Return _noteDragValid
    End Function

    ''' <summary>Space đảo cụm đã chọn tại nguyên X, chỉ nhận chiều mới và ghi Undo khi cụm qua kiểm tra cục bộ.</summary>
    Private Function Flip_Selected_Note() As Boolean
        If Not _isLoaded OrElse String.IsNullOrEmpty(_selectedNoteIdentity) Then Return False
        Dim updated As cSTR_RCB_INFO = Nothing
        Dim updatedDrawing As KCS_DrawingObjectData = Nothing
        Dim msg_error As New List(Of String)()
        If Not clsRCB_EditService.Try_Edit_Rebar_Note(SYS_ConfigBeam, molRender.Data_Object, _selectedNoteIdentity, Nothing, Nothing, _renderCache, updated, updatedDrawing, msg_error) Then
            Editor_ValidationFailed(msg_error)
            Return False
        End If
        Return Commit_Note_Change(updated, updatedDrawing)
    End Function

    ''' <summary>Ánh xạ lựa chọn theo ID sang model sau nhận/hoàn tác vị trí; không giữ tham chiếu thanh cũ khiến editor hoặc highlight sửa nhầm bản sao.</summary>
    Private Sub Commit_Note_Change_Ex_Rebind_Selection(model As cSTR_RCB_INFO, selectedIds As HashSet(Of Integer), activeId As Nullable(Of Integer))
        _selectedBars = model.Design.Where(Function(bar) selectedIds.Contains(bar.id)).ToList()
        _selectedBar = Nothing
        If activeId.HasValue Then
            _selectedBar = model.Design.FirstOrDefault(Function(bar) bar.id = activeId.Value)
            If _selectedBar Is Nothing Then _selectedBar = _draftBars.FirstOrDefault(Function(bar) bar.id = activeId.Value)
        End If
    End Sub
    ''' <summary>Bỏ trạng thái pan khi DrawingVisual mất capture; hủy preview ghi chú nếu điều khiển khác lấy capture, không commit vị trí dở.</summary>
    Private Sub mainDrawingVisual_LostMouseCapture(sender As Object, e As MouseEventArgs)
        _isPanning = False
        If Not String.IsNullOrEmpty(_noteDragIdentity) Then End_Note_Drag(True)
    End Sub
#End Region
    ''' <summary>Xử lý sự kiện LostKeyboardFocus của txtBeamName qua luồng xử lý chung hiện có.</summary>
    Private Sub txtBeamName_LostKeyboardFocus(sender As Object, e As KeyboardFocusChangedEventArgs)
        Metadata_LostKeyboardFocus(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện LostKeyboardFocus của txtBeamQuantity qua luồng xử lý chung hiện có.</summary>
    Private Sub txtBeamQuantity_LostKeyboardFocus(sender As Object, e As KeyboardFocusChangedEventArgs)
        Metadata_LostKeyboardFocus(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkFoundationBeam qua luồng xử lý chung hiện có.</summary>
    Private Sub chkFoundationBeam_Checked(sender As Object, e As RoutedEventArgs)
        Foundation_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkFoundationBeam qua luồng xử lý chung hiện có.</summary>
    Private Sub chkFoundationBeam_Unchecked(sender As Object, e As RoutedEventArgs)
        Foundation_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkRoofBeam qua luồng xử lý chung hiện có.</summary>
    Private Sub chkRoofBeam_Checked(sender As Object, e As RoutedEventArgs)
        Roof_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkRoofBeam qua luồng xử lý chung hiện có.</summary>
    Private Sub chkRoofBeam_Unchecked(sender As Object, e As RoutedEventArgs)
        Roof_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkShowReinforcementNotes qua luồng xử lý chung hiện có.</summary>
    Private Sub chkShowReinforcementNotes_Checked(sender As Object, e As RoutedEventArgs)
        ReinforcementNotes_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkShowReinforcementNotes qua luồng xử lý chung hiện có.</summary>
    Private Sub chkShowReinforcementNotes_Unchecked(sender As Object, e As RoutedEventArgs)
        ReinforcementNotes_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện BeamTypeApplyRequested của geometryEditor qua luồng xử lý chung hiện có.</summary>
    Private Sub geometryEditor_BeamTypeApplyRequested(index As Integer, beamType As ENUM_TYPE_NHANTHEP)
        Geometry_BeamTypeApplyRequested(index, beamType)
    End Sub
    ''' <summary>Xử lý sự kiện BeamTypeApplyRequested của supportEditor qua luồng xử lý chung hiện có.</summary>
    Private Sub supportEditor_BeamTypeApplyRequested(index As Integer, beamType As ENUM_TYPE_NHANTHEP)
        Geometry_BeamTypeApplyRequested(index, beamType)
    End Sub
    ''' <summary>Xử lý sự kiện TargetSelectionChanged của geometryEditor qua luồng xử lý chung hiện có.</summary>
    Private Sub geometryEditor_TargetSelectionChanged(target As ENUM_RCB_GeometryTarget, index As Integer)
        Geometry_TargetSelectionChanged(target, index)
    End Sub
    ''' <summary>Xử lý sự kiện TargetSelectionChanged của supportEditor qua luồng xử lý chung hiện có.</summary>
    Private Sub supportEditor_TargetSelectionChanged(target As ENUM_RCB_GeometryTarget, index As Integer)
        Geometry_TargetSelectionChanged(target, index)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkSharedApplyToAll qua luồng xử lý chung hiện có.</summary>
    Private Sub chkSharedApplyToAll_Checked(sender As Object, e As RoutedEventArgs)
        SharedApplyScope_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkSharedApplyToAll qua luồng xử lý chung hiện có.</summary>
    Private Sub chkSharedApplyToAll_Unchecked(sender As Object, e As RoutedEventArgs)
        SharedApplyScope_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của chkSharedApplyToFollowing qua luồng xử lý chung hiện có.</summary>
    Private Sub chkSharedApplyToFollowing_Checked(sender As Object, e As RoutedEventArgs)
        SharedApplyScope_Changed(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Unchecked của chkSharedApplyToFollowing qua luồng xử lý chung hiện có.</summary>
    Private Sub chkSharedApplyToFollowing_Unchecked(sender As Object, e As RoutedEventArgs)
        SharedApplyScope_Changed(sender, e)
    End Sub
End Class



