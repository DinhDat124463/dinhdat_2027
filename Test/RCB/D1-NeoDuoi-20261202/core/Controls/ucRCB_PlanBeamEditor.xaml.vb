Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Editor hình học nhịp/gối nhúng trong mặt bằng; dùng editor và pipeline Designer, chỉ dựng bê tông/gối/trục/DIM, không dựng hoặc chọn thép.</summary>
Public Class ucRCB_PlanBeamEditor
    Private _model As cSTR_RCB_INFO
    Private _rendered As cSTR_RCB_RenderResult
    Private _cache As New clsRCB_DesignerCache()
    Private _targets As New List(Of cSTR_RCB_GeometryTarget)()
    Private _loading As Boolean
    Private _dirty As Boolean
    Private _editingLength As Boolean
    Private _dirtyGeometry As Boolean
    Private _selectedTarget As Nullable(Of ENUM_RCB_GeometryTarget)
    Private _selectedIndex As Integer = -1

    ''' <summary>Caller nhận ứng viên đã kiểm tra trước khi thay bản nháp nhận diện.</summary>
    Public Property ApplyGeometry As Func(Of cSTR_RCB_GeometryChange, cSTR_RCB_INFO, Boolean)
    ''' <summary>Caller lưu L người dùng nhập riêng với L từ DWG.</summary>
    Public Property ApplyLength As Func(Of Integer, Decimal, cSTR_RCB_INFO, Boolean)
    Public Property ApplyAxis As Action(Of Integer, String)
    Public Event ValidationFailed(msg_error As List(Of String))

    Public Sub New()
        InitializeComponent()
        Me.AddHandler(TextBox.TextChangedEvent, New TextChangedEventHandler(AddressOf Commit_Fields_Ex_TextChanged))
        AddHandler Me.PreviewMouseDown, AddressOf Commit_Fields_Ex_Before_Selection
        beamDrawing.Mouse_Event = ENUM_MouseEvent.Select
        beamDrawing.isMouseMovePreview = True
        beamDrawing.isShow_Coordinate = False
        beamDrawing.config_isWithThickness = False
        AddHandler supportEditor.ApplyRequested, AddressOf Apply_Geometry
        AddHandler spanEditor.ApplyRequested, AddressOf Apply_Geometry
        AddHandler spanEditor.SpanLengthApplyRequested, AddressOf Apply_Length
        AddHandler supportEditor.ValidationFailed, AddressOf Show_Errors
        AddHandler spanEditor.ValidationFailed, AddressOf Show_Errors
        AddHandler supportEditor.TargetSelectionChanged, AddressOf Select_Target
        AddHandler spanEditor.TargetSelectionChanged, AddressOf Select_Target
    End Sub

    ''' <summary>Nạp model độc lập, giữ chỉ số đang sửa khi caller nhận thay đổi trong cùng tuyến.</summary>
    Public Sub Bind_Beam(model As cSTR_RCB_INFO, Optional sameBeam As Boolean = False)
        _loading = True
        Try
            If Not sameBeam Then
                _selectedTarget = Nothing
                _selectedIndex = -1
                inspectorHost.Visibility = Visibility.Collapsed
            End If
            _model = model
            If Not sameBeam Then _cache = New clsRCB_DesignerCache()
            supportEditor.BindBeam(model)
            spanEditor.BindBeam(model)
            If model IsNot Nothing Then
                supportEditor.ShowSupport(Math.Max(0, supportEditor.SelectedIndex))
                spanEditor.ShowBeam(Math.Max(0, spanEditor.SelectedIndex))
            End If
            _dirty = False
            _dirtyGeometry = False
            _editingLength = False
            Bind_Beam_Ex_Load_Axis_Name()
            Refresh_Preview()
        Finally
            _loading = False
        End Try
    End Sub

    ''' <summary>Chốt nội dung đang sửa trước khi chuyển tuyến hoặc thêm dầm; không tự xác nhận trường thiếu khi chỉ xem.</summary>
    Public Function Commit_Fields() As Boolean
        If _model Is Nothing OrElse Not _dirty Then Return True
        If _editingLength Then
            Dim input = TryCast(spanEditor.FindName("txtBeamLength"), TextBox)
            Dim length As Decimal
            If input Is Nothing OrElse Not Decimal.TryParse(input.Text.Replace(",", "."), Globalization.NumberStyles.Number, Globalization.CultureInfo.InvariantCulture, length) OrElse length <= 0D Then
                Show_Errors(New List(Of String) From {"L nhịp phải lớn hơn 0 (mm)."})
                Return False
            End If
            Dim pending As cSTR_RCB_GeometryChange = Nothing
            Dim errors As New List(Of String)()
            If _dirtyGeometry AndAlso Not spanEditor.TryGetBeamChange(pending, errors) Then
                Show_Errors(errors)
                Return False
            End If
            If Not Apply_Length_Ex_Accept(spanEditor.SelectedIndex, length) Then Return False
            If pending IsNot Nothing Then Return Apply_Geometry_Ex_Accept(pending)
            Return True
        End If
        Dim change As cSTR_RCB_GeometryChange = Nothing
        Dim msg_error As New List(Of String)()
        Dim accepted As Boolean
        If _selectedTarget = ENUM_RCB_GeometryTarget.Support Then
            accepted = supportEditor.TryGetSupportChange(change, msg_error)
        Else
            accepted = spanEditor.TryGetBeamChange(change, msg_error)
        End If
        If Not accepted Then
            Show_Errors(msg_error)
            Return False
        End If
        Return Apply_Geometry_Ex_Accept(change)
    End Function

    Private Sub Apply_Geometry(change As cSTR_RCB_GeometryChange)
        If _loading Then Return
        Apply_Geometry_Ex_Accept(change)
    End Sub

    ''' <summary>Dùng cùng lõi tạo ứng viên như Designer; model đủ trường phải dựng/kiểm tra trước khi nhận.</summary>
    Private Function Apply_Geometry_Ex_Accept(change As cSTR_RCB_GeometryChange) As Boolean
        Dim msg_error As New List(Of String)()
        Dim candidate As cSTR_RCB_INFO = Nothing
        If Not clsRCB_EditService.Try_Update_Geometry_Ex_Create_Candidate(_model, change, candidate, msg_error) Then
            Show_Errors(msg_error)
            Return False
        End If
        Dim rendered As cSTR_RCB_RenderResult = Nothing
        If Refresh_Preview_Ex_Can_Render(candidate) AndAlso Not Refresh_Preview_Ex_Try_Render(candidate, rendered, msg_error) Then
            Show_Errors(msg_error)
            Return False
        End If
        If ApplyGeometry Is Nothing OrElse Not ApplyGeometry.Invoke(change, candidate) Then Return False
        Dim fit = _rendered Is Nothing
        _model = candidate
        _rendered = rendered
        _dirty = False
        _dirtyGeometry = False
        _editingLength = False
        _loading = True
        Try
            supportEditor.BindBeam(candidate)
            spanEditor.BindBeam(candidate)
            supportEditor.ShowSupport(Math.Max(0, supportEditor.SelectedIndex))
            spanEditor.ShowBeam(Math.Max(0, spanEditor.SelectedIndex))
        Finally
            _loading = False
        End Try
        Bind_Beam_Ex_Load_Axis_Name()
        Refresh_Preview_Ex_Present(fit)
        Return True
    End Function

    Private Sub Apply_Length(index As Integer, length As Decimal)
        If _loading OrElse ApplyLength Is Nothing Then Return
        Apply_Length_Ex_Accept(index, length)
    End Sub

    ''' <summary>Đổi L bằng hàm co giãn profile hiện có; chỉ nhận khi preview của ứng viên đủ trường hợp lệ.</summary>
    Private Function Apply_Length_Ex_Accept(index As Integer, length As Decimal) As Boolean
        If _model Is Nothing OrElse ApplyLength Is Nothing OrElse length <= 0D Then Return False
        Dim candidate = clsRCB_Project.Clone_Model(_model)
        clsRCB_EditService.ResizeSpan(candidate.List_Beam(index), length)
        Dim rendered As cSTR_RCB_RenderResult = Nothing
        Dim msg_error As New List(Of String)()
        If Refresh_Preview_Ex_Can_Render(candidate) AndAlso Not Refresh_Preview_Ex_Try_Render(candidate, rendered, msg_error) Then
            Show_Errors(msg_error)
            Return False
        End If
        If Not ApplyLength.Invoke(index, length, candidate) Then Return False
        Dim fit = _rendered Is Nothing
        _model = candidate
        _rendered = rendered
        _loading = True
        Try
            supportEditor.BindBeam(candidate)
            spanEditor.BindBeam(candidate)
            supportEditor.ShowSupport(Math.Max(0, supportEditor.SelectedIndex))
            spanEditor.ShowBeam(index)
            Bind_Beam_Ex_Load_Axis_Name()
            _dirty = False
            _dirtyGeometry = False
            _editingLength = False
        Finally
            _loading = False
        End Try
        Refresh_Preview_Ex_Present(fit)
        Return True
    End Function

    ''' <summary>Không dựng số liệu thay thế khi còn thiếu chiều dài hoặc tiết diện.</summary>
    Private Function Refresh_Preview_Ex_Can_Render(model As cSTR_RCB_INFO) As Boolean
        Return model IsNot Nothing AndAlso model.List_Beam.Count > 0 AndAlso
            model.List_Support.Count = model.List_Beam.Count + 1 AndAlso
            model.List_Beam.All(Function(span) span.Length > 0D AndAlso span.Section.B > 0D AndAlso span.Section.H > 0D) AndAlso
            model.List_Support.All(Function(support) support.section.B > 0D AndAlso support.section.H > 0D)
    End Function

    Private Function Refresh_Preview_Ex_Try_Render(model As cSTR_RCB_INFO, ByRef rendered As cSTR_RCB_RenderResult, ByRef msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        Dim candidate = clsRCB_Project.Clone_Model(model)
        If Not clsRCB_Type1Profiles.Validate_Profiles(candidate, msg_error) Then Return False
        If Not clsRCB_DesignerRender.Try_Prepare_Model(candidate, msg_error) Then Return False
        Return clsRCB_DesignerRender.Try_RCB_Render_Ex_Snapshot(candidate, SYS_Config_Settings, rendered, msg_error, _cache, geometryOnly:=True)
    End Function

    Private Sub Refresh_Preview()
        _rendered = Nothing
        Dim msg_error As New List(Of String)()
        If Refresh_Preview_Ex_Can_Render(_model) Then
            Refresh_Preview_Ex_Try_Render(_model, _rendered, msg_error)
        End If
        Refresh_Preview_Ex_Present(True)
        If msg_error.Count > 0 Then drawingHost.ToolTip = String.Join(Environment.NewLine, msg_error)
    End Sub

    Private Sub Refresh_Preview_Ex_Present(fit As Boolean)
        ' Bảng nổi dùng chính hình dầm làm sơ đồ; dành chiều cao cho các ô B/H/Dx/Dy.
        Dim supportDiagram = TryCast(supportEditor.FindName("supportDiagram"), FrameworkElement)
        If supportDiagram IsNot Nothing Then supportDiagram.Visibility = Visibility.Collapsed
        _targets.Clear()
        Dim drawing As New KCS_DrawingObjectData()
        If _rendered IsNot Nothing Then
            drawing.AddRange(_rendered.Drawing)
            _targets = clsRCB_GeometrySelection.CreateTargets(_rendered.SupportRegions, _rendered.BeamRegions)
            drawing.AddRange(clsRCB_GeometrySelection.CreateSelectionDrawing(_targets, _selectedTarget, _selectedIndex))
            drawingHost.ToolTip = "Chọn gối hoặc nhịp trên hình để chỉnh. Enter áp dụng · Lăn chuột zoom · Chuột giữa pan."
        Else
            drawingHost.ToolTip = "Bổ sung L và tiết diện còn thiếu để dựng hình dầm."
        End If
        beamDrawing.Set_DrawingObjectData(drawing)
        If IsLoaded Then beamDrawing.Draw(fit)
    End Sub

    ''' <summary>Hiển thị editor của đúng đối tượng đã pick, giữ DrawingVisual toàn chiều rộng như vDesign.</summary>
    Private Sub Select_Target(target As ENUM_RCB_GeometryTarget, index As Integer)
        If _loading OrElse _model Is Nothing Then Return
        _selectedTarget = target
        _selectedIndex = index
        _loading = True
        Try
            supportPanel.Visibility = Visibility.Collapsed
            spanEditor.Visibility = Visibility.Collapsed
            If target = ENUM_RCB_GeometryTarget.Support Then
                supportEditor.ShowSupport(index)
                Bind_Beam_Ex_Load_Axis_Name()
                supportPanel.Visibility = Visibility.Visible
                txtInspectorTitle.Text = "Gối " & (index + 1).ToString()
            Else
                spanEditor.ShowBeam(index)
                spanEditor.Visibility = Visibility.Visible
                txtInspectorTitle.Text = "Nhịp " & (index + 1).ToString()
            End If
            inspectorHost.Visibility = Visibility.Visible
        Finally
            _loading = False
        End Try
        Refresh_Preview_Ex_Present(False)
    End Sub

    ''' <summary>Dùng vùng pick và định danh hình học chung của Designer, không dựng hoặc thay model khi chọn.</summary>
    Private Sub beamDrawing_Object_Selected(selectedList As List(Of cSTR_DrawingObject_IndentifyData), selectMode As ENUM_SelectMode, mouseButton As Input.MouseButton)
        If mouseButton <> Input.MouseButton.Left OrElse selectedList Is Nothing Then Return
        For Each identity In selectedList
            Dim target As cSTR_RCB_GeometryTarget = Nothing
            If clsRCB_GeometrySelection.TryGetTarget(_targets, identity, target) Then
                Select_Target(target.Target, target.Index)
                Return
            End If
        Next
    End Sub

    Private Sub drawingHost_SizeChanged(sender As Object, e As SizeChangedEventArgs)
        If IsLoaded Then beamDrawing.Draw(True)
    End Sub

    ''' <summary>Chuột trái để DrawingVisual pick/quét như Designer; chuột giữa giao cho pan native, nhấp đúp để vừa hình.</summary>
    Private Sub drawingHost_PreviewMouseDown(sender As Object, e As Input.MouseButtonEventArgs)
        If e.ChangedButton = Input.MouseButton.Middle Then
            If e.ClickCount = 2 Then
                beamDrawing.Draw(True)
                e.Handled = True
            End If
            Return
        End If
        If e.ChangedButton <> Input.MouseButton.Left Then Return
        If Not Commit_Fields() Then
            e.Handled = True
            Return
        End If
        Apply_Axis_Name()
        If _rendered Is Nothing Then
            e.Handled = True
            Return
        End If
        beamDrawing.Focus()
        Dim point = beamDrawing.SYS_Viewport.ScreenToWorld(e.GetPosition(beamDrawing))
        If Not _targets.Any(Function(target) kcs_common.Helper_Math.Check_Point_in_Region(point, target.Points, True)) Then
            Close_Inspector()
        End If
    End Sub

    Private Sub drawingHost_PreviewMouseWheel(sender As Object, e As Input.MouseWheelEventArgs)
        Dim point = e.GetPosition(beamDrawing)
        If e.Delta > 0 Then
            beamDrawing.SYS_Viewport.ZoomIn(point)
        Else
            beamDrawing.SYS_Viewport.ZoomOut(point)
        End If
        beamDrawing.Draw(False)
        e.Handled = True
    End Sub

    ''' <summary>Chỉ ẩn bảng thuộc tính sau khi dữ liệu đang nhập hợp lệ; giữ mức zoom và hình đã dựng.</summary>
    Private Function Close_Inspector() As Boolean
        If Not Commit_Fields() Then Return False
        Apply_Axis_Name()
        inspectorHost.Visibility = Visibility.Collapsed
        _selectedTarget = Nothing
        _selectedIndex = -1
        Refresh_Preview_Ex_Present(False)
        Return True
    End Function

    Private Sub Close_Inspector_Click(sender As Object, e As RoutedEventArgs)
        Close_Inspector()
    End Sub

    Private Sub Editor_PreviewKeyDown(sender As Object, e As Input.KeyEventArgs)
        If e.Key = Input.Key.Escape AndAlso inspectorHost.Visibility = Visibility.Visible Then
            Close_Inspector()
            e.Handled = True
        End If
    End Sub

    ''' <summary>Chốt các ô trước khi mở bộ chọn gối/nhịp hoặc chuyển tab, giữ editor khi dữ liệu nhập không hợp lệ.</summary>
    Private Sub Commit_Fields_Ex_Before_Selection(sender As Object, e As Input.MouseButtonEventArgs)
        If Not _dirty OrElse _loading Then Return
        Dim current = TryCast(e.OriginalSource, DependencyObject)
        While current IsNot Nothing AndAlso current IsNot Me
            If TypeOf current Is ComboBox Then
                If Not Commit_Fields() Then e.Handled = True
                Return
            End If
            current = Media.VisualTreeHelper.GetParent(current)
        End While
    End Sub

    Private Sub Commit_Fields_Ex_TextChanged(sender As Object, e As TextChangedEventArgs)
        If _loading Then Return
        Dim input = TryCast(e.OriginalSource, TextBox)
        If input Is Nothing OrElse Not input.IsKeyboardFocused OrElse input Is txtSupportAxis Then Return
        _dirty = True
        If input.Name = "txtBeamLength" Then
            _editingLength = True
        Else
            _dirtyGeometry = True
        End If
    End Sub

    Private Sub Bind_Beam_Ex_Load_Axis_Name()
        txtSupportAxis.Text = String.Empty
        If _model Is Nothing Then Return
        Dim index = supportEditor.SelectedIndex
        If index >= 0 AndAlso index < _model.LabelAxit.Count Then txtSupportAxis.Text = _model.LabelAxit(index)
    End Sub

    Private Sub txtSupportAxis_LostKeyboardFocus(sender As Object, e As Input.KeyboardFocusChangedEventArgs)
        Apply_Axis_Name()
    End Sub

    Private Sub txtSupportAxis_PreviewKeyDown(sender As Object, e As Input.KeyEventArgs)
        If e.Key <> Input.Key.Enter Then Return
        Apply_Axis_Name()
        e.Handled = True
    End Sub

    Private Sub Apply_Axis_Name()
        If _loading OrElse _model Is Nothing OrElse ApplyAxis Is Nothing Then Return
        If _selectedTarget <> ENUM_RCB_GeometryTarget.Support OrElse inspectorHost.Visibility <> Visibility.Visible Then Return
        Dim index = supportEditor.SelectedIndex
        If index < 0 OrElse index >= _model.LabelAxit.Count Then Return
        _model.LabelAxit(index) = txtSupportAxis.Text.Trim()
        ApplyAxis.Invoke(index, _model.LabelAxit(index))
    End Sub

    Private Sub Show_Errors(msg_error As List(Of String))
        RaiseEvent ValidationFailed(msg_error)
    End Sub
End Class