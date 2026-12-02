Imports System.Globalization
Imports System.Windows.Automation.Peers
Imports kcs_common.clsSYS_TYPE
Imports kcs_common_wpf
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Partial Public Class vRCB_BeamDesigner
    ''' <summary>Nhóm nhịp/gối/đai/sàn/dầm phụ được tạo khi sửa hình học; editor tên trục có vòng đời độc lập, không tham gia kiểm tra model/render.</summary>
    Private _geometryEditorsInitialized As Boolean
    ''' <summary>Control sửa nhịp của phiên hiện tại, chưa tạo khi chỉ xem bản vẽ.</summary>
    Private geometryEditor As ucRCB_GeometryEditor
    ''' <summary>Control sửa gối của phiên hiện tại, chưa tạo khi chỉ xem bản vẽ.</summary>
    Private supportEditor As ucRCB_GeometryEditor
    ''' <summary>Control sửa cốt đai của phiên hiện tại, chưa tạo khi chỉ xem bản vẽ.</summary>
    Private stirrupEditor As ucRCB_StirrupEditor
    ''' <summary>Control sửa bản sàn của phiên hiện tại, chưa tạo khi chỉ xem bản vẽ.</summary>
    Private slabEditor As ucRCB_SlabEditor
    ''' <summary>Control sửa dầm phụ/trụ của phiên hiện tại, chưa tạo khi chỉ xem bản vẽ.</summary>
    Private subPointEditor As ucRCB_SubPointEditor
    ''' <summary>Control sửa tên trục được tạo riêng khi chọn trục, giữ lại khi mở nhóm hình học hoặc thay model trong cùng phiên.</summary>
    Private axisLabelEditor As ucRCB_AxisLabelEditor

    ''' <summary>Tạo và nối sự kiện editor trục ngoài cây hiển thị; chỉ gắn sau khi đã nạp dòng/lựa chọn, không tạo editor hình học đang đóng.</summary>
    Private Sub Ensure_Axis_Label_Editor()
        If axisLabelEditor IsNot Nothing Then Return
        Using clsRCB_DesignerPerformance.Measure_Step("Editors.Axis.Create")
            axisLabelEditor = New ucRCB_AxisLabelEditor()
            AddHandler axisLabelEditor.ApplyRequested, AddressOf axisLabelEditor_ApplyRequested
            AddHandler axisLabelEditor.ValidationFailed, AddressOf axisLabelEditor_ValidationFailed
            RegisterName("axisLabelEditor", axisLabelEditor)
        End Using
    End Sub

    ''' <summary>Gắn đúng instance editor sau khi đã nạp dòng/lựa chọn; không thay content khi cache hiện hành vẫn được dùng.</summary>
    Private Sub Ensure_Axis_Label_Editor_Ex_Attach()
        If Object.ReferenceEquals(axisLabelEditorContent.Content, axisLabelEditor) Then Return
        axisLabelEditorContent.Content = axisLabelEditor
    End Sub

    ''' <summary>Tạo và nối đúng các sự kiện cũ khi mở panel lần đầu, sau đó bind model đã nhận mới nhất; không dựng hoặc nhận model mới.</summary>
    Private Sub Ensure_Geometry_Editors()
        If _geometryEditorsInitialized Then Return
        Using clsRCB_DesignerPerformance.Measure_Step("Editors.Create")
            geometryEditor = New ucRCB_GeometryEditor()
            supportEditor = New ucRCB_GeometryEditor()
            stirrupEditor = New ucRCB_StirrupEditor()
            slabEditor = New ucRCB_SlabEditor()
            subPointEditor = New ucRCB_SubPointEditor()
            Ensure_Axis_Label_Editor()
            AddHandler geometryEditor.ApplyRequested, AddressOf geometryEditor_ApplyRequested
            AddHandler geometryEditor.BeamTypeApplyRequested, AddressOf geometryEditor_BeamTypeApplyRequested
            AddHandler geometryEditor.SpanLengthApplyRequested, AddressOf geometryEditor_SpanLengthApplyRequested
            AddHandler geometryEditor.TargetSelectionChanged, AddressOf geometryEditor_TargetSelectionChanged
            AddHandler geometryEditor.ValidationFailed, AddressOf geometryEditor_ValidationFailed
            AddHandler supportEditor.ApplyRequested, AddressOf supportEditor_ApplyRequested
            AddHandler supportEditor.BeamTypeApplyRequested, AddressOf supportEditor_BeamTypeApplyRequested
            AddHandler supportEditor.TargetSelectionChanged, AddressOf supportEditor_TargetSelectionChanged
            AddHandler supportEditor.ValidationFailed, AddressOf supportEditor_ValidationFailed
            AddHandler stirrupEditor.ApplyRequested, AddressOf stirrupEditor_ApplyRequested
            AddHandler stirrupEditor.ValidationFailed, AddressOf stirrupEditor_ValidationFailed
            AddHandler slabEditor.ApplyRequested, AddressOf slabEditor_ApplyRequested
            AddHandler slabEditor.ValidationFailed, AddressOf slabEditor_ValidationFailed
            AddHandler subPointEditor.ApplyRequested, AddressOf subPointEditor_ApplyRequested
            AddHandler subPointEditor.ValidationFailed, AddressOf subPointEditor_ValidationFailed
            geometryEditorContent.Content = geometryEditor
            supportEditorContent.Content = supportEditor
            stirrupEditorContent.Content = stirrupEditor
            slabEditorContent.Content = slabEditor
            subPointEditorContent.Content = subPointEditor
            RegisterName("geometryEditor", geometryEditor)
            RegisterName("supportEditor", supportEditor)
            RegisterName("stirrupEditor", stirrupEditor)
            RegisterName("slabEditor", slabEditor)
            RegisterName("subPointEditor", subPointEditor)
            _geometryEditorsInitialized = True
            RefreshBeamEditors_Ex_Bind_Editors()
        End Using
    End Sub

    ''' <summary>Đồng bộ các editor đã tạo với model hiện hành; editor trục hoạt động riêng khi nhóm hình học chưa tồn tại, không tạo control đang đóng.</summary>
    Private Sub RefreshBeamEditors_Ex_Bind_Editors()
        If _geometryEditorsInitialized Then
            geometryEditor.BindBeam(_editingBeam.Model)
            supportEditor.BindBeam(_editingBeam.Model)
            stirrupEditor.BindBeam(_editingBeam.Model)
            slabEditor.BindBeam(_editingBeam.Model)
            subPointEditor.BindBeam(_editingBeam.Model)
        End If
        If axisLabelEditor IsNot Nothing Then
            axisLabelEditor.BindBeam(_editingBeam.Model)
            Ensure_Axis_Label_Editor_Ex_Attach()
        End If
    End Sub
    Private _editingBeam As cSTR_Beam
    Private _resultBeam As cSTR_Beam
    Private _resultRebarLength As cSTR_RCB_RebarLengthSettings
    Private _workingSettings As cSTR_Config_Settings
    ''' <summary>Tên dầm hợp lệ đã nhận gần nhất trong Designer; dùng khôi phục ô nhập sai, đồng bộ cùng Undo/Redo.</summary>
    Private _acceptedBeamName As String
    ''' <summary>Chuỗi số lượng dầm hợp lệ đã nhận gần nhất; không nhận nội dung sai vào lịch sử.</summary>
    Private _acceptedBeamQuantity As String
    Private _cutRebar As Boolean
    Private _isAccepted As Boolean
    Private ReadOnly msg_error As New List(Of String)()
    Private _stateCaptured As Boolean
    Private _stateRestored As Boolean
    Private _previousBeam As cSTR_RCB_INFO
    Private _previousSettings As cSTR_Config_Settings
    Private _previousDrawing As KCS_DrawingObjectData
    Private _previousSectionDrawing As KCS_DrawingObjectData
    Private _previousBeamRegions As List(Of List(Of cSTR_Point))
    Private _previousSupportRegions As List(Of List(Of cSTR_Point))
    Private _previousTopSegments As List(Of cSTR_RCB_Segment)
    Private _previousBottomSegments As List(Of cSTR_RCB_Segment)
    Private _previousRenderedBars As List(Of cSTR_Beam_Bar_Rendered_Info)
    Private _previousTextHeight As Decimal
    Private _previousObjectId As Integer
    Private _previousDiagonalLength As Integer
    Private _previousDiagonalHeight As Integer
    Private _selectedEditTab As Integer
    Private _isChangingEditTab As Boolean
    Private _isChangingApplyScope As Boolean
    ''' <summary>Lịch sử riêng của bản nháp; kết thúc cùng cửa sổ, không thay đổi lịch sử hoặc tệp dự án Main.</summary>
    Private ReadOnly _designerUndo As New clsRCB_DesignerUndo()
    ''' <summary>Chặn ghi lịch sử và áp dụng ô nhập khi đang phục hồi một trạng thái Undo.</summary>
    Private _isRestoringUndo As Boolean

    Public Event ValidationFailed(messages As List(Of String))
    Public Property ExistingBeamNames As New List(Of String)()

    Public ReadOnly Property ResultBeam As cSTR_Beam
        Get
            Return _resultBeam
        End Get
    End Property

    ''' <summary>Bản dựng native đã kiểm tra ở lần xác nhận thành công; Main dùng lại DIM này khi ghép preview, không dựng phương án DIM riêng.</summary>
    Public ReadOnly Property ResultDrawing As cSTR_RCB_RenderResult
        Get
            Return _resultDrawing
        End Get
    End Property

    ''' <summary>Snapshot của đúng kết quả xác nhận; xóa khi xác nhận lại, lỗi hoặc hủy Designer.</summary>
    Private _resultDrawing As cSTR_RCB_RenderResult

    Public ReadOnly Property ResultRebarLength As cSTR_RCB_RebarLengthSettings
        Get
            Return _resultRebarLength
        End Get
    End Property

    ''' <summary>
    ''' Kiểm tra tên, số lượng, tỷ lệ và model dầm; áp dụng bản nháp rồi trả kết quả hợp lệ mà chưa sửa dự án gốc.
    ''' </summary>
    Public Function TryConfirmBeam(Optional showErrors As Boolean = True) As Boolean
        _resultBeam = Nothing
        _resultRebarLength = Nothing
        _resultDrawing = Nothing
        msg_error.Clear()
        If _stateRestored Then
            SetValidationError("Cửa sổ thiết kế dầm đã đóng.", showErrors)
            Return False
        End If
        Dim name As String = Nothing
        Dim quantity As Integer
        Try_Read_Metadata(name, quantity, msg_error)
        If _editingBeam Is Nothing OrElse _editingBeam.Model Is Nothing Then
            msg_error.Add("Chưa có dữ liệu hình học và cốt thép của dầm.")
        End If
        Dim drawScale As Integer
        Try_Read_Draw_Scale(drawScale)
        Dim sectionAxisLabel As String = txtSectionAxisLabel.Text.Trim()
        If msg_error.Count > 0 Then
            PresentValidation(showErrors)
            Return False
        End If
        If Not InitializeDesigner(showErrors) Then
            Return False
        End If
        If _draftBars.Count > 0 Then
            If Not ConfirmSelection(showErrors, False) Then
                Return False
            End If
        ElseIf _selectedBars.Count > 0 Then
            If Not TryUpdateEditedBars(_selectedBars, showErrors) Then
                Return False
            End If
        End If
        If Not Apply_Section_Axis_Label(sectionAxisLabel) Then Return False
        If Not Apply_Draw_Scale(drawScale) Then Return False
        Try
            Dim candidate As cSTR_RCB_INFO = clsRCB_Project.Clone_Model(_editingBeam.Model)
            Dim messages As List(Of String) = Nothing
            Dim confirmedDrawing As cSTR_RCB_RenderResult = Nothing
            If Not TryValidateModel(candidate, messages, confirmedDrawing) Then
                msg_error.Clear()
                msg_error.AddRange(messages)
                PresentValidation(showErrors)
                Return False
            End If
            Dim result As New cSTR_Beam()
            result.id = _editingBeam.id
            result.Name = name
            result.Quantity = quantity
            result.Model = candidate
            _resultBeam = result
            _resultRebarLength = CloneRebarLength(_workingSettings.RebarLength)
            _resultDrawing = confirmedDrawing
            Return True
        Catch ex As Exception
            _resultDrawing = Nothing
            SetValidationError("Không xác nhận được thiết kế dầm: " & ex.Message, showErrors)
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Xóa kết quả chưa chấp nhận và phục hồi toàn bộ trạng thái renderer trước khi mở Designer.
    ''' </summary>
    Private Sub vRCB_BeamDesigner_Closed(sender As Object, e As EventArgs)
        End_Note_Drag(True)
        If Not _isAccepted Then
            _resultBeam = Nothing
            _resultRebarLength = Nothing
            _resultDrawing = Nothing
        End If
        _isLoaded = False
        clsRBS_NoteSettingsStore.Active_Editor_File = _previousNoteSettingsFile
        RestoreGlobalState()
    End Sub

    ''' <summary>
    ''' Cập nhật tiêu đề và tên dầm sở hữu trong XData theo tên đang nhập, không dựng lại hình học hoặc thay đổi vùng chọn.
    ''' </summary>
    Private Sub txtBeamName_TextChanged(sender As Object, e As TextChangedEventArgs)
        If txtBeamName Is Nothing Then
            Return
        End If
        Title = "Thiết kế dầm " & txtBeamName.Text.Trim()
        Update_Drawing_Beam_Owner()
    End Sub

    ''' <summary>
    ''' Gắn ID bản nháp, tên đang nhập và tầng được truyền vào cho mọi đối tượng hình chiếu/mặt cắt; không sửa dầm nguồn.
    ''' </summary>
    Private Sub Update_Drawing_Beam_Owner()
        If _editingBeam Is Nothing OrElse txtBeamName Is Nothing Then
            Return
        End If
        Dim beamName As String = txtBeamName.Text.Trim()
        clsRCB_DrawingXData.Set_Beam_Owner(_drawing, _editingBeam.id, beamName, _ownerFloorId)
        clsRCB_DrawingXData.Set_Beam_Owner(_sectionDrawing, _editingBeam.id, beamName, _ownerFloorId)
        If mainDrawingVisual IsNot Nothing Then
            clsRCB_DrawingXData.Set_Beam_Owner(mainDrawingVisual.SYS_DrawingObjectData, _editingBeam.id, beamName, _ownerFloorId)
        End If
        If sectionDrawingVisual IsNot Nothing Then
            clsRCB_DrawingXData.Set_Beam_Owner(sectionDrawingVisual.SYS_DrawingObjectData, _editingBeam.id, beamName, _ownerFloorId)
        End If
    End Sub



    ''' <summary>
    ''' Phân tích và áp dụng biểu thức chiều dài nhịp khi người dùng nhấn Enter.
    ''' </summary>
    Private Sub txtQuickSpanDiagram_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key <> Key.Enter Then
            Return
        End If
        ApplyQuickSpanDiagram()
        e.Handled = True
    End Sub

    ''' <summary>
    ''' Áp dụng biểu thức chiều dài nhịp khi người dùng rời ô nhập nhanh.
    ''' </summary>
    Private Sub txtQuickSpanDiagram_LostKeyboardFocus(sender As Object, e As KeyboardFocusChangedEventArgs)
        ApplyQuickSpanDiagram()
    End Sub

    ''' <summary>Nhận tên trục khi rời ô nhập trong phiên Designer đang sửa.</summary>
    Private Sub txtSectionAxisLabel_LostKeyboardFocus(sender As Object, e As KeyboardFocusChangedEventArgs)
        If Not _isLoaded OrElse _isLoadingEditor OrElse _stateRestored Then Return
        Apply_Section_Axis_Label(txtSectionAxisLabel.Text.Trim())
    End Sub

    ''' <summary>Nhận tên trục khi nhấn Enter trong ô nhập.</summary>
    Private Sub txtSectionAxisLabel_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key <> Key.Enter Then Return
        e.Handled = True
        txtSectionAxisLabel_LostKeyboardFocus(sender, Nothing)
    End Sub

    ''' <summary>Áp dụng tên trục mặt cắt trên bản nháp qua luồng dựng và Undo/Redo của Designer.</summary>
    Private Function Apply_Section_Axis_Label(label As String) As Boolean
        msg_error.Clear()
        Dim currentLabel As String = If(_editingBeam.Model.SectionAxisLabel, String.Empty)
        If String.Equals(currentLabel, label, StringComparison.Ordinal) Then
            txtSectionAxisLabel.Text = label
            Return True
        End If
        Dim updated = clsRCB_Project.Clone_Model(_editingBeam.Model)
        updated.SectionAxisLabel = label
        Return CommitBeamModel(updated)
    End Function

    ''' <summary>
    ''' Nhận thay đổi tiết diện/cao độ nhịp và chuyển tới service cập nhật model.
    ''' </summary>
    Private Sub geometryEditor_ApplyRequested(change As cSTR_RCB_GeometryChange)
        If Not change.ApplyToSelectedSpanOnly Then
            change.ApplyToFollowing = chkSharedApplyToFollowing.IsChecked = True
            change.ApplyToAll = chkSharedApplyToAll.IsChecked = True
        End If
        ApplyGeometryChange(change, geometryEditor)
    End Sub

    ''' <summary>Sửa riêng chiều dài nhịp theo cùng luồng xác nhận từ DIM nhịp.</summary>
    Private Sub geometryEditor_SpanLengthApplyRequested(index As Integer, length As Decimal)
        If Not Edit_Span_Length_Ex_Apply(index, length) Then
            Editor_ValidationFailed_Ex_Restore_Inputs(geometryEditor)
        End If
    End Sub

    ''' <summary>
    ''' Nhận thay đổi gối/cột và chuyển tới service cập nhật model.
    ''' </summary>
    Private Sub supportEditor_ApplyRequested(change As cSTR_RCB_GeometryChange)
        ApplyGeometryChange(change, supportEditor)
    End Sub

    ''' <summary>
    ''' Kiểm tra và cập nhật hình học trên model mới qua EditService; chỉ nhận model khi service thành công.
    ''' </summary>
    Private Sub ApplyGeometryChange(change As cSTR_RCB_GeometryChange, editor As ucRCB_GeometryEditor)
        Dim updated As cSTR_RCB_INFO = Nothing
        Dim messages As List(Of String) = Nothing
        Dim rendered As cSTR_RCB_RenderResult = Nothing
        If Not clsRCB_EditService.Try_Update_Geometry_Ex_Render(_editingBeam.Model, change, updated, messages, _workingSettings, _renderCache, rendered) Then
            Editor_ValidationFailed_Ex_Restore_Inputs(editor)
            Editor_ValidationFailed(messages)
            Return
        End If
        CommitBeamModel(updated, editor, rendered)
    End Sub

    ''' <summary>
    ''' Đồng bộ đối tượng nhịp hoặc gối đang chỉnh từ editor sang drawing.
    ''' </summary>
    Private Sub Geometry_TargetSelectionChanged(target As ENUM_RCB_GeometryTarget, index As Integer)
        SelectGeometry(target, index)
    End Sub

    ''' <summary>
    ''' Cập nhật loại nhấn của nhịp qua EditService, phục hồi editor khi lỗi và refresh preview khi thành công.
    ''' </summary>
    Private Sub Geometry_BeamTypeApplyRequested(index As Integer, beamType As ENUM_TYPE_NHANTHEP)
        If Not _isLoaded OrElse index < 0 OrElse index >= _editingBeam.Model.List_Beam.Count Then
            Return
        End If
        Dim span = _editingBeam.Model.List_Beam(index)
        If span.Type_Beam = beamType Then
            Return
        End If
        Dim change As New cSTR_RCB_GeometryChange()
        change.Target = ENUM_RCB_GeometryTarget.Beam
        change.Index = index
        change.Section = span.Section
        change.StartLevel = span.StartLevel
        change.EndLevel = span.EndLevel
        change.BeamType = beamType
        change.ApplyToFollowing = chkSharedApplyToFollowing.IsChecked = True
        change.ApplyToAll = chkSharedApplyToAll.IsChecked = True
        ApplyGeometryChange(change, geometryEditor)
    End Sub

    ''' <summary>
    ''' Áp dụng phương án và thông số đai qua EditService rồi cập nhật preview của dầm đang thiết kế.
    ''' </summary>
    Private Sub stirrupEditor_ApplyRequested(change As cSTR_RCB_StirrupChange)
        change.ApplyToFollowing = Not _selectedStirrupSpanIndex.HasValue AndAlso chkSharedApplyToFollowing.IsChecked = True
        change.ApplyToAll = Not _selectedStirrupSpanIndex.HasValue AndAlso chkSharedApplyToAll.IsChecked = True
        Dim updated As cSTR_RCB_INFO = Nothing
        Dim messages As List(Of String) = Nothing
        Dim rendered As cSTR_RCB_RenderResult = Nothing
        If Not clsRCB_EditService.Try_Update_Stirrups_Ex_Render(_editingBeam.Model, change, updated, messages, _workingSettings, _renderCache, rendered) Then
            Editor_ValidationFailed_Ex_Restore_Inputs(stirrupEditor)
            Editor_ValidationFailed(messages)
            Return
        End If
        CommitBeamModel(updated, stirrupEditor, rendered)
    End Sub

    ''' <summary>
    ''' Áp dụng danh sách dầm phụ và trụ của nhịp qua EditService; chỉ thay model bản nháp và render lại khi candidate hợp lệ.
    ''' </summary>
    Private Sub subPointEditor_ApplyRequested(change As cSTR_RCB_SubPointChange)
        Dim updated As cSTR_RCB_INFO = Nothing
        Dim messages As List(Of String) = Nothing
        If Not clsRCB_EditService.Try_Update_SubPoints(_editingBeam.Model, change, updated, messages) Then
            Editor_ValidationFailed_Ex_Restore_Inputs(subPointEditor)
            Editor_ValidationFailed(messages)
            Return
        End If
        CommitBeamModel(updated)
    End Sub

    ''' <summary>
    ''' Áp dụng thông số bản sàn và phạm vi nhịp qua EditService, chỉ cập nhật model bản nháp khi candidate dựng hợp lệ.
    ''' </summary>
    Private Sub slabEditor_ApplyRequested(change As cSTR_RCB_SlabChange)
        change.ApplyToFollowing = chkSharedApplyToFollowing.IsChecked = True
        change.ApplyToAll = chkSharedApplyToAll.IsChecked = True
        Dim updated As cSTR_RCB_INFO = Nothing
        Dim messages As List(Of String) = Nothing
        If Not clsRCB_EditService.Try_Update_Slab(_editingBeam.Model, change, updated, messages) Then
            Editor_ValidationFailed_Ex_Restore_Inputs(slabEditor)
            Editor_ValidationFailed(messages)
            Return
        End If
        CommitBeamModel(updated, slabEditor)
    End Sub

    ''' <summary>
    ''' Gửi sơ đồ nhịp mới tới EditService và nhận model cập nhật nếu hợp lệ.
    ''' </summary>
    Private Sub ApplySpanDiagram(change As cSTR_RCB_SpanDiagramChange)
        Dim updated As cSTR_RCB_INFO = Nothing
        Dim messages As List(Of String) = Nothing
        If Not clsRCB_EditService.Try_Update_Span_Diagram(_editingBeam.Model, change, updated, messages) Then
            txtQuickSpanDiagram.Text = GetSpanDiagramExpression(_editingBeam.Model)
            Editor_ValidationFailed(messages)
            Return
        End If
        CommitBeamModel(updated)
    End Sub

    ''' <summary>
    ''' Mở ô nhập dùng chung cho chiều dài nhịp được bấm trên hình; chỉ nhận số dương và giữ mô hình cũ khi hủy hoặc cập nhật thất bại.
    ''' </summary>
    Private Sub Edit_Span_Length(spanIndex As Integer)
        If _editingBeam Is Nothing OrElse _editingBeam.Model Is Nothing OrElse _editingBeam.Model.List_Beam Is Nothing Then
            Return
        End If
        If spanIndex < 0 OrElse spanIndex >= _editingBeam.Model.List_Beam.Count Then
            Return
        End If

        Dim currentLength As Decimal = _editingBeam.Model.List_Beam(spanIndex).Length
        Dim inputText As String = kcs_common_wpf.clsFunc.WPF_Get_Input_String(
                        "Sửa chiều dài nhịp " & (spanIndex + 1).ToString(CultureInfo.InvariantCulture),
                        "Chiều dài nhịp",
                        currentLength.ToString("0.##", CultureInfo.InvariantCulture))
        If String.IsNullOrWhiteSpace(inputText) Then
            Return
        End If

        msg_error.Clear()
        Dim newLength As Decimal
        Dim isValidNumber As Boolean = Decimal.TryParse(inputText.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, newLength)
        If Not isValidNumber Then
            isValidNumber = Decimal.TryParse(inputText.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, newLength)
        End If
        If Not isValidNumber OrElse newLength <= 0 Then
            msg_error.Add("Chiều dài nhịp phải là số lớn hơn 0.")
            ShowErrors()
            Return
        End If
        Edit_Span_Length_Ex_Apply(spanIndex, newLength)
    End Sub

    ''' <summary>
    ''' Thay đúng chiều dài nhịp được chọn qua EditService và chỉ commit khi mô hình mới dựng thử hợp lệ.
    ''' </summary>
    Private Function Edit_Span_Length_Ex_Apply(spanIndex As Integer, newLength As Decimal) As Boolean
        msg_error.Clear()
        If _editingBeam Is Nothing OrElse _editingBeam.Model Is Nothing OrElse _editingBeam.Model.List_Beam Is Nothing Then
            msg_error.Add("Chưa có dữ liệu dầm để sửa chiều dài nhịp.")
            ShowErrors()
            Return False
        End If
        If spanIndex < 0 OrElse spanIndex >= _editingBeam.Model.List_Beam.Count Then
            msg_error.Add("Nhịp cần sửa không thuộc dầm hiện tại.")
            ShowErrors()
            Return False
        End If
        If newLength <= 0 Then
            msg_error.Add("Chiều dài nhịp phải là số lớn hơn 0.")
            ShowErrors()
            Return False
        End If

        Dim currentLength As Decimal = _editingBeam.Model.List_Beam(spanIndex).Length
        If newLength = currentLength Then
            Return True
        End If

        Dim change As New cSTR_RCB_SpanDiagramChange()
        For Each span As cSTR_RCB_BEAM In _editingBeam.Model.List_Beam
            change.Lengths.Add(span.Length)
        Next
        change.Lengths(spanIndex) = newLength

        Dim updated As cSTR_RCB_INFO = Nothing
        Dim messages As List(Of String) = Nothing
        If Not clsRCB_EditService.Try_Update_Span_Diagram(_editingBeam.Model, change, updated, messages) Then
            Editor_ValidationFailed(messages)
            Return False
        End If
        Return CommitBeamModel(updated)
    End Function

    ''' <summary>
    ''' Gửi danh sách tên trục mới tới EditService và nhận model cập nhật nếu dựng thử thành công.
    ''' </summary>
    Private Sub axisLabelEditor_ApplyRequested(change As cSTR_RCB_AxisLabelsChange)
        Dim updated As cSTR_RCB_INFO = Nothing
        Dim messages As List(Of String) = Nothing
        If Not clsRCB_EditService.Try_Update_Axis_Labels(_editingBeam.Model, change, updated, messages) Then
            Editor_ValidationFailed_Ex_Restore_Inputs(axisLabelEditor)
            Editor_ValidationFailed(messages)
            Return
        End If
        CommitBeamModel(updated, axisLabelEditor)
    End Sub


    ''' <summary>
    ''' Phân tích biểu thức nhập nhanh thành chiều dài các nhịp; giữ sơ đồ cũ nếu biểu thức sai.
    ''' </summary>
    Private Sub ApplyQuickSpanDiagram()
        If _isLoadingEditor OrElse _editingBeam Is Nothing OrElse _editingBeam.Model Is Nothing Then
            Return
        End If

        Dim expression As String = txtQuickSpanDiagram.Text.Trim()
        Dim currentExpression As String = GetSpanDiagramExpression(_editingBeam.Model)
        If String.Equals(expression, currentExpression, StringComparison.Ordinal) Then
            Return
        End If

        Dim lengths As List(Of Decimal) = Nothing
        Dim messages As List(Of String) = Nothing
        If Not clsRCB_EditService.Try_Parse_Span_Diagram(expression, lengths, messages) Then
            txtQuickSpanDiagram.Text = currentExpression
            Editor_ValidationFailed(messages)
            Return
        End If

        Dim change As New cSTR_RCB_SpanDiagramChange()
        change.Lengths.AddRange(lengths)
        ApplySpanDiagram(change)
    End Sub

    ''' <summary>
    ''' Ghi nhớ tab người dùng chủ động chọn, bỏ qua thay đổi tab do chương trình đồng bộ.
    ''' </summary>
    Private Sub geometryTabControl_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
        If geometryTabControl Is Nothing Then
            Return
        End If
        UpdateSharedApplyScopeVisibility()
        If _isChangingEditTab Then
            Return
        End If
        If geometryTabControl.SelectedIndex >= 0 Then
            _selectedEditTab = geometryTabControl.SelectedIndex
        End If
    End Sub

    ''' <summary>
    ''' Giữ hai checkbox phạm vi dùng chung loại trừ nhau cho các tab chỉnh nhịp, cốt đai và bản sàn.
    ''' </summary>
    Private Sub SharedApplyScope_Changed(sender As Object, e As RoutedEventArgs)
        If _isChangingApplyScope Then
            Return
        End If
        _isChangingApplyScope = True
        Try
            If sender Is chkSharedApplyToFollowing AndAlso chkSharedApplyToFollowing.IsChecked = True Then
                chkSharedApplyToAll.IsChecked = False
            ElseIf sender Is chkSharedApplyToAll AndAlso chkSharedApplyToAll.IsChecked = True Then
                chkSharedApplyToFollowing.IsChecked = False
            End If
        Finally
            _isChangingApplyScope = False
        End Try
    End Sub

    ''' <summary>
    ''' Chỉ hiện bộ chọn phạm vi dùng chung khi tab hiện tại là chỉnh sửa nhịp, cốt đai hoặc bản sàn.
    ''' </summary>
    Private Sub UpdateSharedApplyScopeVisibility()
        If sharedApplyScopePanel Is Nothing OrElse geometryTabControl Is Nothing Then
            Return
        End If
        Dim selectedItem As Object = geometryTabControl.SelectedItem
        Dim isSupportedTab As Boolean = Not _selectedStirrupSpanIndex.HasValue AndAlso
            (selectedItem Is geometryTab OrElse selectedItem Is stirrupTab OrElse selectedItem Is slabTab)
        sharedApplyScopePanel.Visibility = If(isSupportedTab, Visibility.Visible, Visibility.Collapsed)
    End Sub

    ''' <summary>
    ''' Nhận lỗi từ các control chỉnh sửa và hiển thị qua luồng validation của Designer.
    ''' </summary>
    Private Sub Editor_ValidationFailed(messages As List(Of String))
        msg_error.Clear()
        If messages IsNot Nothing Then
            msg_error.AddRange(messages)
        End If
        If msg_error.Count > 0 Then
            Me.ShowErrors()
        End If
    End Sub

    ''' <summary>Đọc tên/số lượng; ô sai trả về giá trị đã nhận gần nhất và ghi lỗi, không nhận vào model/lịch sử.</summary>
    Private Function Try_Read_Metadata(ByRef name As String, ByRef quantity As Integer, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        Dim requestedName As String = txtBeamName.Text.Trim()
        name = requestedName
        If name.Length = 0 Then
            msg_error.Add("Tên dầm không được để trống.")
            txtBeamName.Text = _acceptedBeamName
        ElseIf ExistingBeamNames IsNot Nothing AndAlso ExistingBeamNames.Any(Function(existing) String.Equals(If(existing, "").Trim(), requestedName, StringComparison.OrdinalIgnoreCase)) Then
            msg_error.Add("Tên dầm đã tồn tại trong tầng đang chọn: " & name & ".")
            txtBeamName.Text = _acceptedBeamName
        End If
        If Not Integer.TryParse(txtBeamQuantity.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, quantity) OrElse quantity <= 0 Then
            msg_error.Add("Số lượng dầm phải là số nguyên lớn hơn 0.")
            txtBeamQuantity.Text = _acceptedBeamQuantity
        End If
        Return msg_error.Count = 0
    End Function

    ''' <summary>Nạp lại riêng nhóm nhập bị từ chối từ model đã nhận, giữ lựa chọn nhịp/gối/trục và không render hoặc ghi Undo.</summary>
    Private Sub Editor_ValidationFailed_Ex_Restore_Inputs(editor As Object)
        If editor Is Nothing OrElse _editingBeam Is Nothing OrElse _editingBeam.Model Is Nothing Then Return
        If TypeOf editor Is ucRCB_GeometryEditor Then
            DirectCast(editor, ucRCB_GeometryEditor).BindBeam(_editingBeam.Model)
        ElseIf editor Is stirrupEditor Then
            stirrupEditor.BindBeam(_editingBeam.Model)
        ElseIf editor Is slabEditor Then
            slabEditor.BindBeam(_editingBeam.Model)
        ElseIf editor Is subPointEditor Then
            subPointEditor.BindBeam(_editingBeam.Model)
        ElseIf editor Is axisLabelEditor Then
            axisLabelEditor.BindBeam(_editingBeam.Model)
            axisLabelEditor.SelectAxes(_selectedAxisIndexes)
        End If
    End Sub
    ''' <summary>Khôi phục nhóm nhập bị lỗi từ dữ liệu đã nhận rồi báo lỗi trong Designer.</summary>
    Private Sub geometryEditor_ValidationFailed(messages As List(Of String))
        Editor_ValidationFailed_Ex_Restore_Inputs(geometryEditor)
        Editor_ValidationFailed(messages)
    End Sub

    ''' <summary>Khôi phục nhóm nhập bị lỗi từ dữ liệu đã nhận rồi báo lỗi trong Designer.</summary>
    Private Sub stirrupEditor_ValidationFailed(messages As List(Of String))
        Editor_ValidationFailed_Ex_Restore_Inputs(stirrupEditor)
        Editor_ValidationFailed(messages)
    End Sub

    ''' <summary>Khôi phục nhóm nhập bị lỗi từ dữ liệu đã nhận rồi báo lỗi trong Designer.</summary>
    Private Sub slabEditor_ValidationFailed(messages As List(Of String))
        Editor_ValidationFailed_Ex_Restore_Inputs(slabEditor)
        Editor_ValidationFailed(messages)
    End Sub

    ''' <summary>Khôi phục nhóm nhập bị lỗi từ dữ liệu đã nhận rồi báo lỗi trong Designer.</summary>
    Private Sub subPointEditor_ValidationFailed(messages As List(Of String))
        Editor_ValidationFailed_Ex_Restore_Inputs(subPointEditor)
        Editor_ValidationFailed(messages)
    End Sub

    ''' <summary>Khôi phục nhóm nhập bị lỗi từ dữ liệu đã nhận rồi báo lỗi trong Designer.</summary>
    Private Sub supportEditor_ValidationFailed(messages As List(Of String))
        Editor_ValidationFailed_Ex_Restore_Inputs(supportEditor)
        Editor_ValidationFailed(messages)
    End Sub

    ''' <summary>Khôi phục nhóm nhập bị lỗi từ dữ liệu đã nhận rồi báo lỗi trong Designer.</summary>
    Private Sub axisLabelEditor_ValidationFailed(messages As List(Of String))
        Editor_ValidationFailed_Ex_Restore_Inputs(axisLabelEditor)
        Editor_ValidationFailed(messages)
    End Sub


#Region "Undo / Redo"
    ''' <summary>Ghi một bước cho toàn bộ dữ liệu bản nháp sau thay đổi thành công; render/chọn lại cùng dữ liệu không thêm bước.</summary>
    Private Function Record_Designer_State() As Boolean
        If Not _isLoaded OrElse _isRestoringUndo OrElse _isLoadingEditor Then Return True
        Dim msg_error As New List(Of String)()
        Dim name As String = Nothing
        Dim quantity As Integer
        If Not Try_Read_Metadata(name, quantity, msg_error) Then
            Editor_ValidationFailed(msg_error)
            Return False
        End If
        If _designerUndo.Try_Record_State(_editingBeam, txtBeamName.Text, txtBeamQuantity.Text, msg_error) Then
            _acceptedBeamName = txtBeamName.Text
            _acceptedBeamQuantity = txtBeamQuantity.Text
            Return True
        End If
        Editor_ValidationFailed(msg_error)
        Return False
    End Function

    ''' <summary>Gộp việc nhập tên hoặc số lượng thành một bước khi rời ô; Ctrl+Z trong ô cũng ghi phần đang nhập trước khi hoàn tác.</summary>
    Private Sub Metadata_LostKeyboardFocus(sender As Object, e As KeyboardFocusChangedEventArgs)
        Record_Designer_State()
    End Sub

    ''' <summary>Hoàn tác một bước dữ liệu qua cùng luồng kiểm tra và phục hồi dùng cho Redo.</summary>
    Private Function Undo_Designer() As Boolean
        Return Restore_Designer_State(False)
    End Function

    ''' <summary>Làm lại bước vừa hoàn tác qua cùng luồng kiểm tra và phục hồi dùng cho Undo.</summary>
    Private Function Redo_Designer() As Boolean
        Return Restore_Designer_State(True)
    End Function

    ''' <summary>Phục hồi theo hướng Undo hoặc Redo sau khi dựng thử; chỉ dịch chuyển lịch sử khi editor và bản vẽ khôi phục thành công.</summary>
    Private Function Restore_Designer_State(redo As Boolean) As Boolean
        msg_error.Clear()
        If Not _isLoaded OrElse _isRestoringUndo OrElse _stateRestored Then Return False
        If Not Record_Designer_State() Then Return False
        Dim previous As cSTR_RCB_DesignerState = Nothing
        Dim found As Boolean
        If redo Then
            found = _designerUndo.Try_Get_Next(previous, msg_error)
        Else
            found = _designerUndo.Try_Get_Previous(previous, msg_error)
        End If
        If Not found Then
            If msg_error.Count > 0 Then ShowErrors()
            Return False
        End If
        Dim messages As List(Of String) = Nothing
        Dim renderedResult As cSTR_RCB_RenderResult = Nothing
        If Not TryValidateModel(previous.Beam.Model, messages, renderedResult) Then
            Editor_ValidationFailed(messages)
            Return False
        End If
        Dim current As New cSTR_RCB_DesignerState With {.Beam = CloneBeam(_editingBeam), .NameText = txtBeamName.Text, .QuantityText = txtBeamQuantity.Text}
        Dim joinPreview As cSTR_RCB_JoinPreview = Nothing
        Dim joinDrafts As IReadOnlyList(Of cSTR_RCB_JoinLaneDraft) = Nothing
        Dim supportId As Integer
        If joinPreviewHost.Visibility = Visibility.Visible Then
            joinPreview = _joinPreview.ActivePreview
            joinDrafts = _joinPreview.BatchDrafts
            supportId = _editingBeam.Model.List_Support(joinPreview.SupportIndex).id
        End If
        Dim previousLoading As Boolean = _isLoadingEditor
        Dim restored As Boolean = False
        _isRestoringUndo = True
        _isLoadingEditor = True
        Try
            restored = Restore_Designer_State_Ex_Apply(previous, renderedResult)
            If restored Then
                If redo Then
                    _designerUndo.Accept_Redo()
                Else
                    _designerUndo.Accept_Undo()
                End If
            Else
                messages = New List(Of String)(msg_error)
                Restore_Designer_State_Ex_Apply(current)
            End If
        Catch ex As Exception
            messages = New List(Of String) From {"Không phục hồi được dữ liệu thiết kế dầm: " & ex.Message}
            Restore_Designer_State_Ex_Apply(current)
        Finally
            _isLoadingEditor = previousLoading
            _isRestoringUndo = False
        End Try
        If joinPreview IsNot Nothing Then Restore_Designer_State_Ex_Join_Preview(supportId, joinPreview, joinDrafts)
        If Not restored Then Editor_ValidationFailed(messages)
        Return restored
    End Function

    ''' <summary>Thay bản nháp và hai ô thông tin, bỏ các tham chiếu chọn cũ rồi nạp lại editor, bản vẽ 2D và mặt cắt; giữ viewport hiện tại.</summary>
    Private Function Restore_Designer_State_Ex_Apply(state As cSTR_RCB_DesignerState, Optional renderedResult As cSTR_RCB_RenderResult = Nothing) As Boolean
        Clear_Snap_Preview()
        _editingBeam = state.Beam
        txtBeamName.Text = state.NameText
        txtBeamQuantity.Text = state.QuantityText
        _acceptedBeamName = state.NameText
        _acceptedBeamQuantity = state.QuantityText
        If _editingBeam.Model.SymbolicStirrupDisplayOverride.HasValue Then
            _workingSettings.Misc.ShowSymbolicStirrups = _editingBeam.Model.SymbolicStirrupDisplayOverride.Value
            If _workingSettings.Misc.ShowSymbolicStirrups Then
                cbbStirrupDisplay.SelectedIndex = 1
            Else
                cbbStirrupDisplay.SelectedIndex = 0
            End If
        End If
        Return CommitBeamModel(_editingBeam.Model, renderedResult:=renderedResult)
    End Function
#End Region

#Region "Helper"
    ''' <summary>
    ''' Kiểm tra chỉ số nhịp/gối, bỏ lựa chọn thép rồi mở editor và render highlight đối tượng.
    ''' </summary>
    Private Sub SelectGeometry(target As ENUM_RCB_GeometryTarget, index As Integer)
        Dim count As Integer = _editingBeam.Model.List_Beam.Count
        If target = ENUM_RCB_GeometryTarget.Support Then
            count = _editingBeam.Model.List_Support.Count
        End If
        If index < 0 OrElse index >= count Then
            Return
        End If
        CancelSelection(False)
        _selectedAxisIndexes.Clear()
        ShowGeometrySelection(target, index)
        Refresh_Selection(rebuildInteraction:=True)
    End Sub

    ''' <summary>Chọn toàn bộ đai của nhịp và chỉ cập nhật phần tương tác trên bản vẽ đã nhận.</summary>
    Private Sub Select_Stirrups(spanIndex As Integer)
        If spanIndex < 0 OrElse spanIndex >= _editingBeam.Model.List_Beam.Count Then Return
        If _selectedStirrupSpanIndex.HasValue AndAlso _selectedStirrupSpanIndex.Value = spanIndex Then Return

        Dim previousGeometry = _selectedGeometryTarget
        CancelSelection(False)
        Select_Stirrups_Ex_Show_Tab(spanIndex)
        Refresh_Selection(previousGeometry.HasValue)
    End Sub

    ''' <summary>Hiện riêng tab Cốt đai và nạp thiết lập của đúng nhịp đang chọn.</summary>
    Private Sub Select_Stirrups_Ex_Show_Tab(spanIndex As Integer)
        If spanIndex < 0 OrElse spanIndex >= _editingBeam.Model.List_Beam.Count Then Return

        Ensure_Geometry_Editors()
        _selectedStirrupSpanIndex = spanIndex
        geometryTab.Visibility = Visibility.Collapsed
        supportTab.Visibility = Visibility.Collapsed
        slabTab.Visibility = Visibility.Collapsed
        subPointTab.Visibility = Visibility.Collapsed
        axisLabelTab.Visibility = Visibility.Collapsed
        stirrupTab.Visibility = Visibility.Visible
        stirrupEditor.SelectBeam(spanIndex)
        SelectEditTab(geometryTabControl.Items.IndexOf(stirrupTab))
        geometryHost.Visibility = Visibility.Visible
    End Sub

    ''' <summary>
    ''' Đồng bộ lựa chọn/dòng trục trước khi hiện panel; giữ dòng, ô và editor không đổi, tránh ẩn/hiện trung gian hoặc tạo editor hình học chưa cần dùng.
    ''' </summary>
    Private Sub ShowAxisLabelSelection(indexes As IEnumerable(Of Integer))
        CancelSelection_Ex_Clear_State(False, False)
        _selectedGeometryTarget = Nothing
        _selectedGeometryIndex = -1
        _selectedStirrupSpanIndex = Nothing
        _selectedAxisIndexes.Clear()
        For Each index As Integer In indexes
            If index >= 0 AndAlso index < _editingBeam.Model.List_Support.Count Then
                _selectedAxisIndexes.Add(index)
            End If
        Next
        If _selectedAxisIndexes.Count = 0 Then
            ClearGeometrySelection()
            Return
        End If
        Ensure_Axis_Label_Editor()
        Dim isFirstPresentation As Boolean = Not Object.ReferenceEquals(axisLabelEditorContent.Content, axisLabelEditor)
        If _geometryEditorsInitialized Then
            geometryEditor.ClearTarget()
            supportEditor.ClearTarget()
        End If
        geometryTab.Visibility = Visibility.Collapsed
        stirrupTab.Visibility = Visibility.Collapsed
        slabTab.Visibility = Visibility.Collapsed
        subPointTab.Visibility = Visibility.Collapsed
        supportTab.Visibility = Visibility.Collapsed
        axisLabelTab.Visibility = Visibility.Visible
        Using clsRCB_DesignerPerformance.Measure_Step("Editors.Axis.Bind")
            axisLabelEditor.BindBeam(_editingBeam.Model)
            axisLabelEditor.SelectAxes(_selectedAxisIndexes)
        End Using
        Ensure_Axis_Label_Editor_Ex_Attach()
        SelectEditTab(geometryTabControl.Items.IndexOf(axisLabelTab))
        If isFirstPresentation Then ShowAxisLabelSelection_Ex_Prepare_Automation()
        geometryHost.Visibility = Visibility.Visible
    End Sub

    ''' <summary>Chuẩn bị layout theo đúng viewport và cache peer WPF trước lần hiện đầu có listener; Hidden giữ panel chưa hiện, Finally phục hồi trạng thái trước khi caller công bố nhánh hoàn chỉnh.</summary>
    Private Sub ShowAxisLabelSelection_Ex_Prepare_Automation()
        If geometryHost.Visibility <> Visibility.Collapsed Then Return
        If Not AutomationPeer.ListenerExists(AutomationEvents.StructureChanged) Then Return
        Dim overlay = TryCast(geometryHost.Parent, FrameworkElement)
        Dim availableSize As Size = previewHost.RenderSize
        If overlay Is Nothing OrElse availableSize.Width <= 0 OrElse availableSize.Height <= 0 Then Return
        Dim originalVisibility = geometryHost.Visibility
        Try
            geometryHost.Visibility = Visibility.Hidden
            Dim visibilityBinding = overlay.GetBindingExpression(UIElement.VisibilityProperty)
            If visibilityBinding IsNot Nothing Then visibilityBinding.UpdateTarget()
            Using clsRCB_DesignerPerformance.Measure_Step("Editors.Axis.PrepareLayout")
                overlay.Measure(availableSize)
                overlay.Arrange(New Rect(New Point(0, 0), availableSize))
            End Using
            Using clsRCB_DesignerPerformance.Measure_Step("Editors.Axis.Automation")
                Dim peer = UIElementAutomationPeer.CreatePeerForElement(axisLabelEditor)
                If peer Is Nothing Then Return
                Dim pending As New Stack(Of AutomationPeer)()
                Dim visited As New HashSet(Of AutomationPeer)()
                pending.Push(peer)
                While pending.Count > 0
                    Dim currentPeer = pending.Pop()
                    If Not visited.Add(currentPeer) Then Continue While
                    Dim children = currentPeer.GetChildren()
                    If children Is Nothing Then Continue While
                    For Each child In children
                        pending.Push(child)
                    Next
                End While
            End Using
        Finally
            geometryHost.Visibility = originalVisibility
        End Try
    End Sub

    ''' <summary>
    ''' Hiển thị các tab riêng của gối hoặc nhịp; Điểm nhấn chỉ xuất hiện khi chọn nhịp và luôn đọc đúng model hiện hành.
    ''' </summary>
    Private Sub ShowGeometrySelection(target As ENUM_RCB_GeometryTarget, index As Integer)
        Ensure_Geometry_Editors()
        _selectedGeometryTarget = target
        _selectedGeometryIndex = index
        geometryHost.Visibility = Visibility.Visible
        If target = ENUM_RCB_GeometryTarget.Support Then
            geometryTab.Visibility = Visibility.Collapsed
            stirrupTab.Visibility = Visibility.Collapsed
            slabTab.Visibility = Visibility.Collapsed
            subPointTab.Visibility = Visibility.Collapsed
            supportTab.Visibility = Visibility.Visible
            axisLabelTab.Visibility = Visibility.Visible
            supportEditor.ShowSupport(index)
            Dim axisTabIndex As Integer = geometryTabControl.Items.IndexOf(axisLabelTab)
            If _selectedEditTab = axisTabIndex Then
                SelectEditTab(axisTabIndex)
            Else
                SelectEditTab(geometryTabControl.Items.IndexOf(supportTab))
            End If
        Else
            geometryTab.Visibility = Visibility.Visible
            stirrupTab.Visibility = Visibility.Visible
            slabTab.Visibility = Visibility.Visible
            subPointTab.Visibility = Visibility.Visible
            supportTab.Visibility = Visibility.Collapsed
            axisLabelTab.Visibility = Visibility.Collapsed
            geometryEditor.ShowBeam(index)
            Dim supportIndex As Integer = Math.Min(index, _editingBeam.Model.List_Support.Count - 1)
            supportEditor.ShowSupport(supportIndex)
            stirrupEditor.SelectBeam(index)
            slabEditor.SelectBeam(index)
            subPointEditor.SelectBeam(index)
            Dim geometryTabIndex As Integer = geometryTabControl.Items.IndexOf(geometryTab)
            Dim stirrupTabIndex As Integer = geometryTabControl.Items.IndexOf(stirrupTab)
            Dim slabTabIndex As Integer = geometryTabControl.Items.IndexOf(slabTab)
            Dim subPointTabIndex As Integer = geometryTabControl.Items.IndexOf(subPointTab)
            If _selectedEditTab = stirrupTabIndex OrElse _selectedEditTab = slabTabIndex OrElse _selectedEditTab = subPointTabIndex Then
                SelectEditTab(_selectedEditTab)
            Else
                SelectEditTab(geometryTabIndex)
            End If
        End If
    End Sub

    ''' <summary>
    ''' Bỏ highlight nhịp/gối, xóa target của editor và ẩn panel chỉnh hình học.
    ''' </summary>
    Private Sub ClearGeometrySelection()
        _selectedGeometryTarget = Nothing
        _selectedGeometryIndex = -1
        _selectedStirrupSpanIndex = Nothing
        _selectedAxisIndexes.Clear()
        If _geometryEditorsInitialized Then
            geometryEditor.ClearTarget()
            supportEditor.ClearTarget()
        End If
        geometryTab.Visibility = Visibility.Visible
        supportTab.Visibility = Visibility.Collapsed
        stirrupTab.Visibility = Visibility.Visible
        slabTab.Visibility = Visibility.Visible
        subPointTab.Visibility = Visibility.Visible
        axisLabelTab.Visibility = Visibility.Visible
        geometryHost.Visibility = Visibility.Collapsed
    End Sub

    ''' <summary>
    ''' Nạp editor và render lần đầu theo kích thước màn hình; trả kết quả thành công của lần render khởi tạo.
    ''' </summary>
    Private Function InitializeDesigner(showErrors As Boolean) As Boolean
        If _isLoaded Then
            If _drawing.Count > 0 Then Return True
            Return RebuildDrawing(True, showErrors) AndAlso Record_Designer_State()
        End If
        Dim availableHeight As Double = SystemParameters.WorkArea.Height - 200
        barEditorHost.MaxHeight = Math.Max(360, Math.Min(620, availableHeight))
        geometryHost.MaxHeight = barEditorHost.MaxHeight
        MaxHeight = SystemParameters.WorkArea.Height
        MinWidth = Math.Min(MinWidth, SystemParameters.WorkArea.Width - 32)
        Width = Math.Min(Width, SystemParameters.WorkArea.Width - 32)
        _isLoaded = True
        Using clsRCB_DesignerPerformance.Measure_Step("Open.BindEditors")
            RefreshBeamEditors()
        End Using
        Dim rendered As Boolean = False
        If _startupPreviewCache IsNot Nothing AndAlso _ownerFloorId.HasValue Then
            Using clsRCB_DesignerPerformance.Measure_Step("Open.Snapshot")
                Dim snapshot As cSTR_RCB_RenderResult = Nothing
                If _startupPreviewCache.Try_Get_Designer_Result(_ownerFloorId.Value, _editingBeam, snapshot) Then
                    clsRCB_DesignerRender.Apply_Rendered_Result(SYS_ConfigBeam, snapshot)
                    RebuildDrawing_Ex_Present(snapshot.Drawing, True)
                    rendered = True
                End If
            End Using
        End If
        If Not rendered Then rendered = RebuildDrawing(True, showErrors)
        Using clsRCB_DesignerPerformance.Measure_Step("Open.RecordState")
            If rendered Then Record_Designer_State()
        End Using
        If rendered Then InitializeDesigner_Ex_Ask_Wide_Supports()
        Using clsRCB_DesignerPerformance.Measure_Step("Open.EditorState")
            UpdateEditorState()
        End Using
        Return rendered
    End Function

    ''' <summary>
    ''' Gắn các editor với bản nháp, giữ loại gối đã lưu của dầm còn đủ điều kiện dựng theo mẫu đơn giản.
    ''' </summary>
    Private Sub RefreshBeamEditors()
        SYS_ConfigBeam = _editingBeam.Model
        SYS_Config_Settings = _workingSettings
        Dim simpleTypeId As Integer
        Dim simpleInput As cSTR_RCB_Type4QuickInput = Nothing
        If _editingBeam.Model IsNot Nothing AndAlso Not clsRCB_SimpleBeamLayout.Try_Read_Input(_editingBeam.Model, simpleTypeId, simpleInput) Then
            clsRCB_EditService.Apply_Quick_Beam_Type(_editingBeam.Model, _editingBeam.Model.IsFoundationBeam, _editingBeam.Model.IsRoofBeam)
        End If
        RefreshBeamEditors_Ex_Bind_Editors()
        Dim previousLoading As Boolean = _isLoadingEditor
        _isLoadingEditor = True
        Try
            Update_Rebar_Note_Toggle()
            If _editingBeam.Model.ShowDetachedLongitudinalBars Then
                cbbLongitudinalPresentation.SelectedIndex = 1
            Else
                cbbLongitudinalPresentation.SelectedIndex = 0
            End If
            chkFoundationBeam.IsChecked = _editingBeam.Model IsNot Nothing AndAlso _editingBeam.Model.IsFoundationBeam
            chkRoofBeam.IsChecked = _editingBeam.Model IsNot Nothing AndAlso _editingBeam.Model.IsRoofBeam
            Dim drawScaleText As String = clsFunc_RCB.Get_Draw_Scale(_editingBeam.Model, _workingSettings).ToString(CultureInfo.InvariantCulture)
            If txtDrawScale.Text <> drawScaleText Then _selectionTextHeight = 0
            txtDrawScale.Text = drawScaleText
            txtQuickSpanDiagram.IsEnabled = _editingBeam.Model IsNot Nothing
            txtQuickSpanDiagram.Text = GetSpanDiagramExpression(_editingBeam.Model)
            txtSectionAxisLabel.Text = If(_editingBeam.Model.SectionAxisLabel, String.Empty)
        Finally
            _isLoadingEditor = previousLoading
        End Try
        geometryHost.IsEnabled = _editingBeam.Model IsNot Nothing
        barEditorHost.IsEnabled = _editingBeam.Model IsNot Nothing
        chkFoundationBeam.IsEnabled = _editingBeam.Model IsNot Nothing
        chkRoofBeam.IsEnabled = _editingBeam.Model IsNot Nothing
    End Sub

    ''' <summary>Đọc mẫu số tỷ lệ mặt đứng; chỉ nhận số nguyên dương và thu thập lỗi trước khi thay bản nháp.</summary>
    Private Function Try_Read_Draw_Scale(ByRef value As Integer) As Boolean
        If Not Integer.TryParse(txtDrawScale.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, value) OrElse value <= 0 Then
            msg_error.Add("Tỷ lệ mặt đứng phải là số nguyên lớn hơn 0, ví dụ 25 cho tỷ lệ 1:25.")
            Return False
        End If
        Return True
    End Function

    ''' <summary>Nhận tỷ lệ riêng qua luồng commit model để dựng lại bản vẽ, hỗ trợ Undo/Redo và phục hồi khi lỗi; không lưu thiết lập chung.</summary>
    Private Function Apply_Draw_Scale(value As Integer) As Boolean
        Dim previousScale As Integer = clsFunc_RCB.Get_Draw_Scale(_editingBeam.Model, _workingSettings)
        If previousScale = value Then Return True
        Dim updated = clsRCB_Project.Clone_Model(_editingBeam.Model)
        updated.DrawingScaleOverride = value
        clsFunc_RCB.Apply_Detached_Bars_Default(updated, _workingSettings, previousScale)
        _selectionTextHeight = 0
        Return CommitBeamModel(updated)
    End Function

    ''' <summary>Nhận tỷ lệ khi rời ô nhập và báo lỗi tại View; dữ liệu sai không thay bản nháp.</summary>
    Private Sub txtDrawScale_LostKeyboardFocus(sender As Object, e As System.Windows.Input.KeyboardFocusChangedEventArgs)
        If Not _isLoaded OrElse _isLoadingEditor OrElse _stateRestored Then Return
        msg_error.Clear()
        Dim value As Integer
        If Not Try_Read_Draw_Scale(value) Then
            PresentValidation(True)
            Return
        End If
        Apply_Draw_Scale(value)
    End Sub

    ''' <summary>Nhận tỷ lệ bằng Enter, giữ phím này trong ô nhập để không kích hoạt lệnh hoàn thành dầm.</summary>
    Private Sub txtDrawScale_PreviewKeyDown(sender As Object, e As System.Windows.Input.KeyEventArgs)
        If e.Key <> System.Windows.Input.Key.Enter Then Return
        e.Handled = True
        txtDrawScale_LostKeyboardFocus(sender, Nothing)
    End Sub

    ''' <summary>
    ''' Trả chuỗi chiều dài từng nhịp nối bằng dấu cộng; trả rỗng khi chưa có model.
    ''' </summary>
    Private Function GetSpanDiagramExpression(model As cSTR_RCB_INFO) As String
        If model Is Nothing OrElse model.List_Beam Is Nothing Then
            Return ""
        End If

        Return String.Join("+", model.List_Beam.Select(Function(span) span.Length.ToString("0.##", CultureInfo.InvariantCulture)))
    End Function

    ''' <summary>
    ''' Nhận model bản nháp và kết quả dựng hình học đã kiểm tra nếu có; trước khi dựng, hỏi về gối rộng chưa có quyết định và dựng lại khi người dùng đồng ý tách. Cập nhật editor, giữ target/tab và chỉ ghi Undo khi bản vẽ được nhận.
    ''' </summary>
    Private Function CommitBeamModel(updated As cSTR_RCB_INFO, Optional liveEditor As Object = Nothing, Optional renderedResult As cSTR_RCB_RenderResult = Nothing) As Boolean
        If Not _isLoaded Then Return False
        Dim splitDecision As Boolean? = Ask_Wide_Support_Split(updated)
        If splitDecision.GetValueOrDefault(False) Then
            ' Kết quả dựng sẵn chưa tách thép tại gối rộng nên phải dựng lại.
            renderedResult = Nothing
        End If
        If renderedResult Is Nothing Then
            Dim messages As List(Of String) = Nothing
            If Not clsRCB_DesignerRender.Try_Prepare_Model(updated, messages) OrElse
                Not clsRCB_DesignerRender.Try_RCB_Render_Ex_Snapshot(updated, _workingSettings, renderedResult, messages, _renderCache) Then
                Editor_ValidationFailed_Ex_Restore_Inputs(liveEditor)
                Editor_ValidationFailed(messages)
                Return False
            End If
        End If
        Dim selectedTarget As Nullable(Of ENUM_RCB_GeometryTarget) = _selectedGeometryTarget
        Dim selectedIndex As Integer = _selectedGeometryIndex
        Dim selectedStirrupSpanIndex As Integer? = _selectedStirrupSpanIndex
        Dim selectedAxisIndexes As List(Of Integer) = _selectedAxisIndexes.OrderBy(Function(index) index).ToList()
        CancelSelection(False)
        _editingBeam.Model = updated
        SYS_ConfigBeam = updated
        SYS_Config_Settings = _workingSettings
        If liveEditor IsNot Nothing AndAlso liveEditor Is geometryEditor Then
            geometryEditor.UpdateModelReference(updated)
            supportEditor.BindBeam(updated)
            stirrupEditor.BindBeam(updated)
        ElseIf liveEditor IsNot Nothing AndAlso liveEditor Is supportEditor Then
            geometryEditor.BindBeam(updated)
            supportEditor.UpdateModelReference(updated)
            stirrupEditor.BindBeam(updated)
        ElseIf liveEditor IsNot Nothing AndAlso liveEditor Is stirrupEditor Then
            geometryEditor.BindBeam(updated)
            supportEditor.BindBeam(updated)
            stirrupEditor.UpdateModelReference(updated)
            axisLabelEditor.BindBeam(updated)
        ElseIf liveEditor IsNot Nothing AndAlso liveEditor Is axisLabelEditor Then
            If _geometryEditorsInitialized Then
                geometryEditor.BindBeam(updated)
                supportEditor.BindBeam(updated)
                stirrupEditor.BindBeam(updated)
            End If
            axisLabelEditor.BindBeam(updated)
            For Each axisIndex As Integer In selectedAxisIndexes
                If axisIndex >= 0 AndAlso axisIndex < updated.List_Support.Count Then
                    _selectedAxisIndexes.Add(axisIndex)
                End If
            Next
            axisLabelEditor.SelectAxes(_selectedAxisIndexes)
        Else
            RefreshBeamEditors()
        End If
        If selectedTarget.HasValue Then
            Dim count As Integer = updated.List_Beam.Count
            If selectedTarget.Value = ENUM_RCB_GeometryTarget.Support Then
                count = updated.List_Support.Count
            End If
            If count > 0 Then
                selectedIndex = Math.Max(0, Math.Min(selectedIndex, count - 1))
                ShowGeometrySelection(selectedTarget.Value, selectedIndex)
            End If
        ElseIf selectedStirrupSpanIndex.HasValue Then
            Select_Stirrups_Ex_Show_Tab(selectedStirrupSpanIndex.Value)
        ElseIf _selectedAxisIndexes.Count > 0 Then
            ShowAxisLabelSelection(_selectedAxisIndexes.ToList())
        End If
        If Not String.IsNullOrEmpty(_noteDragIdentity) Then End_Note_Drag(True)
        clsRCB_DesignerRender.Apply_Rendered_Result(updated, renderedResult)
        RebuildDrawing_Ex_Present(renderedResult.Drawing, False)
        Record_Designer_State()
        Return True
    End Function

    ''' <summary>
    ''' Hỏi một lần cho mọi gối rộng chưa có quyết định của model bản nháp rồi ghi cùng câu trả lời vào các gối đó. Đồng ý là tách thép, không đồng ý là giữ liền.
    ''' </summary>
    ''' <returns>Nothing khi không có gối cần hỏi; ngược lại là quyết định vừa ghi.</returns>
    Private Function Ask_Wide_Support_Split(model As cSTR_RCB_INFO) As Boolean?
        Dim supportIndexes As List(Of Integer) = clsRCB_EditService.Get_Undecided_Wide_Supports(model, _workingSettings)
        If supportIndexes.Count = 0 Then Return Nothing
        Dim supportNames As String = String.Join(", ", supportIndexes.Select(Function(index) "Gối " & (index + 1).ToString(CultureInfo.InvariantCulture)))
        Dim message As String = "Phát hiện gối đỡ có chiều rộng lớn (" & supportNames & "). Bạn có muốn tách thanh thép ra không?"
        Dim answer = kcs_common_wpf.clsFunc.WPF_MsgBox_Confirm(message)
        Dim split As Boolean = answer = kcs_common_wpf.clsFunc.ENUM_Dialog_Result.YesOk
        clsRCB_EditService.Set_Wide_Support_Decision(model, supportIndexes, split)
        Return split
    End Function

    ''' <summary>
    ''' Khi mở Designer, hỏi về gối rộng chưa có quyết định trên bản sao model và nhận câu trả lời qua `CommitBeamModel` thành một bước Undo; không làm gì khi không có gối cần hỏi.
    ''' </summary>
    Private Sub InitializeDesigner_Ex_Ask_Wide_Supports()
        Dim candidate As cSTR_RCB_INFO = clsRCB_Project.Clone_Model(_editingBeam.Model)
        If clsRCB_EditService.Get_Undecided_Wide_Supports(candidate, _workingSettings).Count = 0 Then Return
        CommitBeamModel(candidate)
    End Sub

    ''' <summary>
    ''' Chọn tab theo chỉ số hợp lệ mà không ghi đè state tab người dùng đã chọn.
    ''' </summary>
    Private Sub SelectEditTab(index As Integer)
        Dim tabIndex As Integer = Math.Max(0, Math.Min(index, geometryTabControl.Items.Count - 1))
        _isChangingEditTab = True
        Try
            geometryTabControl.SelectedIndex = tabIndex
        Finally
            _isChangingEditTab = False
        End Try
        UpdateSharedApplyScopeVisibility()
    End Sub

    ''' <summary>
    ''' Gán thép nháp hoặc cập nhật thép đang chọn; trả False và báo lỗi nếu chưa có phạm vi/thanh phù hợp.
    ''' </summary>
    Private Function ApplyPendingSelection(showErrors As Boolean) As Boolean
        If _draftBars.Count > 0 Then
            Return ConfirmSelection(showErrors)
        End If
        If _selectedBars.Count > 0 Then
            If Not TryUpdateEditedBars(_selectedBars, showErrors) Then
                Return False
            End If
            If showErrors Then
                Show_Toast("Đã cập nhật các thanh thép đang chọn.", ToastService.ENUM_ToastType.Success)
            End If
            Return True
        End If
        SetValidationError("Hãy quét chọn các đoạn bố trí thép hoặc chọn thanh đã có.", showErrors)
        Return False
    End Function

    ''' <summary>
    ''' Sao chép thông tin dầm và deep copy model để phiên thiết kế độc lập với dầm nguồn.
    ''' </summary>
    Private Function CloneBeam(seed As cSTR_Beam) As cSTR_Beam
        Dim clone As New cSTR_Beam()
        If seed Is Nothing Then
            Return clone
        End If
        clone.id = seed.id
        clone.Name = seed.Name
        clone.Quantity = seed.Quantity
        clone.Model = clsRCB_Project.Clone_Model(seed.Model)
        Return clone
    End Function

    ''' <summary>
    ''' Sao chép và chuẩn hóa cấu hình cho Designer, dùng mặc định nếu không có nguồn.
    ''' </summary>
    Private Function CloneSettings(source As cSTR_Config_Settings) As cSTR_Config_Settings
        Dim clone As cSTR_Config_Settings
        If source Is Nothing Then
            clone = New cSTR_Config_Settings()
            clone.Set_Default()
        Else
            clone = kcs_common.clsFunc_JSON.JSON_Make_Copy(source)
        End If
        clone.Normalize()
        clone.RebarLength = CloneRebarLength(clone.RebarLength)
        Return clone
    End Function

    ''' <summary>
    ''' Sao chép thiết lập chiều dài và danh sách chiều dài bổ sung, không chia sẻ danh sách với nguồn.
    ''' </summary>
    Private Function CloneRebarLength(source As cSTR_RCB_RebarLengthSettings) As cSTR_RCB_RebarLengthSettings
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
    ''' Thử render model ứng viên bằng lõi vDesign; trả snapshot native để Main giữ nguyên DIM sau xác nhận, luôn phục hồi biến renderer trong Finally.
    ''' </summary>
    Private Function TryValidateModel(candidate As cSTR_RCB_INFO, ByRef messages As List(Of String), Optional ByRef renderedResult As cSTR_RCB_RenderResult = Nothing) As Boolean
        renderedResult = Nothing
        Dim previousBeam As cSTR_RCB_INFO = SYS_ConfigBeam
        Dim previousDrawing As KCS_DrawingObjectData = molRender.Data_Object
        Dim previousSectionDrawing As KCS_DrawingObjectData = molRender.Section_Data_Object
        Dim previousBeamRegions As List(Of List(Of cSTR_Point)) = molRender.List_Region_Beam
        Dim previousSupportRegions As List(Of List(Of cSTR_Point)) = molRender.List_Region_Support
        Dim previousTopSegments As List(Of cSTR_RCB_Segment) = molRender.List_Segment_Top
        Dim previousBottomSegments As List(Of cSTR_RCB_Segment) = molRender.List_Segment_Bottom
        Dim previousRenderedBars As List(Of cSTR_Beam_Bar_Rendered_Info) = molRender.List_Beam_Rebar_Rendered
        Dim previousTextHeight As Decimal = molRender.TextHeight_MID
        Dim previousObjectId As Integer = id_object
        Try
            AllocateRenderState()
            Dim notes As cSTR_RBS_NoteSettingsFile = Nothing
            Dim noteError As String = Nothing
            If Not clsRBS_NoteSettingsStore.TryLoad(clsRBS_NoteSettingsStore.GetFilePath(), notes, noteError) Then
                messages = New List(Of String) From {noteError}
                Return False
            End If
            If Not clsFunc_RCB.Try_Render_Beam_Ex_Render(candidate, SYS_Config_Settings, notes, renderedResult, messages, Nothing, Nothing, False) Then Return False
            clsRCB_DesignerRender.Apply_Rendered_Result(candidate, renderedResult)
            Return True
        Finally
            SYS_ConfigBeam = previousBeam
            molRender.Data_Object = previousDrawing
            molRender.Section_Data_Object = previousSectionDrawing
            molRender.List_Region_Beam = previousBeamRegions
            molRender.List_Region_Support = previousSupportRegions
            molRender.List_Segment_Top = previousTopSegments
            molRender.List_Segment_Bottom = previousBottomSegments
            molRender.List_Beam_Rebar_Rendered = previousRenderedBars
            molRender.TextHeight_MID = previousTextHeight
            id_object = previousObjectId
        End Try
    End Function

    ''' <summary>
    ''' Thay danh sách lỗi bằng một thông báo và chuyển tới luồng hiển thị hoặc phát sự kiện validation.
    ''' </summary>
    Private Sub SetValidationError(message As String, showErrors As Boolean)
        msg_error.Clear()
        msg_error.Add(message)
        PresentValidation(showErrors)
    End Sub

    ''' <summary>
    ''' Hiển thị lỗi bằng toast hoặc phát ValidationFailed tùy yêu cầu của cửa sổ gọi.
    ''' </summary>
    Private Sub PresentValidation(showErrors As Boolean)
        If showErrors Then
            Me.ShowErrors()
        Else
            RaiseEvent ValidationFailed(New List(Of String)(msg_error))
        End If
    End Sub

    ''' <summary>
    ''' Ghi lại model, cấu hình, drawing, cache và thông số renderer trước khi kích hoạt phiên Designer.
    ''' </summary>
    Private Sub CaptureGlobalState()
        _previousBeam = SYS_ConfigBeam
        _previousSettings = SYS_Config_Settings
        _previousDrawing = molRender.Data_Object
        _previousSectionDrawing = molRender.Section_Data_Object
        _previousBeamRegions = molRender.List_Region_Beam
        _previousSupportRegions = molRender.List_Region_Support
        _previousTopSegments = molRender.List_Segment_Top
        _previousBottomSegments = molRender.List_Segment_Bottom
        _previousRenderedBars = molRender.List_Beam_Rebar_Rendered
        _previousTextHeight = molRender.TextHeight_MID
        _previousObjectId = id_object
        _previousDiagonalLength = molRender.SYS_L_Cheo
        _previousDiagonalHeight = molRender.SYS_H_Cheo
        _stateCaptured = True
    End Sub

    ''' <summary>
    ''' Chuyển renderer sang model/cấu hình bản nháp và cấp bộ cache riêng cho phiên thiết kế.
    ''' </summary>
    Private Sub ActivateDesignerState()
        SYS_ConfigBeam = _editingBeam.Model
        SYS_Config_Settings = _workingSettings
        AllocateRenderState()
    End Sub

    ''' <summary>
    ''' Tạo các collection drawing, mặt cắt, vùng hình học, đoạn biên và thép render riêng cho phiên xử lý.
    ''' </summary>
    Private Sub AllocateRenderState()
        molRender.Data_Object = New KCS_DrawingObjectData()
        molRender.Section_Data_Object = New KCS_DrawingObjectData()
        molRender.List_Region_Beam = New List(Of List(Of cSTR_Point))()
        molRender.List_Region_Support = New List(Of List(Of cSTR_Point))()
        molRender.List_Segment_Top = New List(Of cSTR_RCB_Segment)()
        molRender.List_Segment_Bottom = New List(Of cSTR_RCB_Segment)()
        molRender.List_Beam_Rebar_Rendered = New List(Of cSTR_Beam_Bar_Rendered_Info)()
    End Sub

    ''' <summary>
    ''' Phục hồi một lần toàn bộ biến renderer đã lưu, tránh để dữ liệu bản nháp rò sang cửa sổ gọi.
    ''' </summary>
    Private Sub RestoreGlobalState()
        If Not _stateCaptured OrElse _stateRestored Then
            Return
        End If
        SYS_ConfigBeam = _previousBeam
        SYS_Config_Settings = _previousSettings
        molRender.Data_Object = _previousDrawing
        molRender.Section_Data_Object = _previousSectionDrawing
        molRender.List_Region_Beam = _previousBeamRegions
        molRender.List_Region_Support = _previousSupportRegions
        molRender.List_Segment_Top = _previousTopSegments
        molRender.List_Segment_Bottom = _previousBottomSegments
        molRender.List_Beam_Rebar_Rendered = _previousRenderedBars
        molRender.TextHeight_MID = _previousTextHeight
        molRender.SYS_L_Cheo = _previousDiagonalLength
        molRender.SYS_H_Cheo = _previousDiagonalHeight
        id_object = _previousObjectId
        _stateRestored = True
    End Sub
#End Region
End Class
