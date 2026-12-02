Imports System.Windows.Input
Imports kcs_common_wpf
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Partial Public Class vRCB_BeamDesigner
    ''' <summary>Control preview tạo muộn ở lần chọn breakpoint đầu tiên.</summary>
    Private _joinPreview As ucRCB_RebarJoinPreview
    ''' <summary>Hàng thép có breakpoint đang chọn; -1 khi panel đóng.</summary>
    Private _selectedJoinLane As Integer = -1
    ''' <summary>Tọa độ breakpoint đang chọn, mm toàn tuyến.</summary>
    Private _selectedJoinX As Decimal?

    ''' <summary>Ưu tiên click vào hình thoi của hàng thép; không thay thao tác chọn hình học gối.</summary>
    Private Function Try_Show_Join_Preview(screenPoint As Point) As Boolean
        Dim lane As cSTR_RCB_SelectionLane = Nothing
        Dim supportIndex As Integer
        If Not Try_Get_Join_Breakpoint(screenPoint, lane, supportIndex) Then Return False
        Return Show_Join_Lanes({lane}, supportIndex)
    End Function

    ''' <summary>Mở các hàng có điểm nối đỏ trong kết quả quét window/crossing; bỏ điểm vàng và giữ luồng chọn thép khi có đối tượng khác.</summary>
    Private Function Try_Select_Join_Breakpoint(selected As List(Of cSTR_DrawingObject_IndentifyData)) As Boolean
        If Keyboard.Modifiers <> ModifierKeys.None OrElse selected.Count = 0 Then Return False
        Dim breakpoints = selected.Where(Function(item) item.object_type = ENUM_ElementType.Model_Joint).ToList()
        If breakpoints.Count = 0 Then Return False
        Dim axes = selected.Where(Function(item) item.object_type = ENUM_ElementType.Truc).ToList()
        If breakpoints.Count + axes.Count <> selected.Count Then Return False
        Dim selectedLanes As New List(Of cSTR_RCB_SelectionLane)()
        Dim supportIndex As Integer = -1
        For Each identity In breakpoints
            Dim laneId As Integer
            If Not Integer.TryParse(CStr(identity.object_id), laneId) Then Return False
            Dim lane = _lanes.FirstOrDefault(Function(item) item.Id = laneId)
            Dim pointIndex = CInt(identity.object_part_id)
            If lane Is Nothing OrElse pointIndex < 0 OrElse pointIndex >= lane.Points.Count Then Return False
            Dim breakpoint = lane.Points(pointIndex)
            If breakpoint.PointType <> ENUM_RCB_SelectionPointType.GeometryBreakpoint Then Return False
            If Not breakpoint.CanJoinRebar Then Continue For
            Dim currentSupport = Get_Join_Support(breakpoint.X)
            If currentSupport < 0 OrElse (supportIndex >= 0 AndAlso currentSupport <> supportIndex) Then
                If breakpoints.Count = 1 Then Return False
                Hide_Join_Preview()
                ToastService.Show(Me, "Quét các hình thoi tại cùng một gối giữa để nối nhiều hàng.", ToastService.ENUM_ToastType.Warning)
                Return True
            End If
            supportIndex = currentSupport
            If Not selectedLanes.Contains(lane) Then selectedLanes.Add(lane)
        Next
        If selectedLanes.Count = 0 Then Return True
        ' Trục cùng gối có thể nằm trong khung quét dù chỉ một phía còn hàng nối hợp lệ.
        If axes.Count > 0 Then
            If axes.Any(Function(axis) axis.object_part_id <> supportIndex) Then Return False
        End If
        Return Show_Join_Lanes(selectedLanes.OrderByDescending(Function(lane) lane.Y).ToList(), supportIndex)
    End Function

    ''' <summary>Nhận diện gối theo tọa độ dọc của hình thoi; chỉ xét thêm gối biên khi hover.</summary>
    Private Function Get_Join_Support(x As Decimal, Optional includeEndSupports As Boolean = False) As Integer
        Dim firstSupport = 1
        Dim lastSupport = _editingBeam.Model.List_Beam.Count - 1
        If includeEndSupports Then
            firstSupport = 0
            lastSupport = _editingBeam.Model.List_Beam.Count
        End If
        For index As Integer = firstSupport To lastSupport
            If Math.Abs(_editingBeam.Model.Return_Position_by_Point(index) - x) <= 0.001D Then Return index
        Next
        Return -1
    End Function

    ''' <summary>Dùng cùng vùng bắt 7 pixel theo viewport; hover được xét thêm đầu tuyến, thao tác mở preview chỉ nhận gối giữa.</summary>
    Private Function Try_Get_Join_Breakpoint(screenPoint As Point, ByRef selectedLane As cSTR_RCB_SelectionLane, ByRef selectedSupport As Integer, Optional includeEndSupports As Boolean = False) As Boolean
        selectedLane = Nothing
        selectedSupport = -1
        If Not _isLoaded OrElse _lanes.Count = 0 Then Return False
        Dim point = mainDrawingVisual.SYS_Viewport.ScreenToWorld(screenPoint)
        Dim nearPoint = mainDrawingVisual.SYS_Viewport.ScreenToWorld(New Point(screenPoint.X + 7, screenPoint.Y + 7))
        Dim tolerance As Double = Math.Max(Math.Abs(nearPoint.X - point.X), Math.Abs(nearPoint.Y - point.Y))
        For Each lane In _lanes
            For Each breakpoint In lane.Points
                If breakpoint.PointType <> ENUM_RCB_SelectionPointType.GeometryBreakpoint Then Continue For
                If Math.Abs(point.X - breakpoint.X) > tolerance OrElse Math.Abs(point.Y - lane.Y) > tolerance Then Continue For
                Dim supportIndex = Get_Join_Support(breakpoint.X, includeEndSupports)
                If supportIndex < 0 Then Continue For
                selectedLane = lane
                selectedSupport = supportIndex
                Return True
            Next
        Next
        Return False
    End Function

    ''' <summary>Tô cam riêng hình thoi đang hover; lớp tạm không thay nền đỏ/vàng theo khả năng nối của lượt dựng.</summary>
    Private Sub Draw_Join_Hover(screenPoint As Point)
        Dim lane As cSTR_RCB_SelectionLane = Nothing
        Dim supportIndex As Integer
        If Not Try_Get_Join_Breakpoint(screenPoint, lane, supportIndex, True) Then Return
        Dim x = _editingBeam.Model.Return_Position_by_Point(supportIndex)
        Dim diamond = mainDrawingVisual.SYS_ViewportObjectData.OfType(Of cSTR_DrawingPolygon)().FirstOrDefault(
            Function(item) clsRCB_RebarNotes.Get_Note_Identity(item.xdata) = "RCB_JOIN_BREAKPOINT" AndAlso item.points.Count = 4 AndAlso
                Math.Abs(item.points(0).X - x) < 0.001D AndAlso Math.Abs((item.points(0).Y + item.points(2).Y) / 2D - lane.Y) < 0.001D)
        If diamond Is Nothing Then Return
        Dim preview = clsRCB_FloorRenderer.RCB_Render_Ex_Copy_Drawing(New KCS_DrawingObjectData From {diamond})
        Dim highlight = DirectCast(preview(0), cSTR_DrawingPolygon)
        highlight.fill_brush_byInput = System.Windows.Media.Colors.Orange
        highlight.stroke_color_byInput = System.Windows.Media.Colors.Orange
        ' PreviewVisual mặc định ép màu magenta; dùng renderer primitive để giữ đúng cam của hình thoi.
        Dim renderer As New kcs_drawingvisual.KCS_DrawingVisual(mainDrawingVisual.SYS_Viewport)
        renderer.Draw(preview)
        Using context = mainDrawingVisual.SYS_PreviewVisual.RenderOpen()
            context.DrawDrawing(renderer.Drawing)
        End Using
    End Sub

    ''' <summary>Nạp mặt bằng từ dữ liệu đã render và tạo control khi cần; màu breakpoint giữ theo khả năng nối.</summary>
    Private Sub Show_Join_Preview(lane As cSTR_RCB_SelectionLane, supportIndex As Integer)
        Show_Join_Lanes({lane}, supportIndex)
    End Sub

    ''' <summary>Tìm lại gối và các hàng theo dữ liệu vừa phục hồi trước khi nạp mặt bằng mới cho Undo/Redo.</summary>
    Private Sub Restore_Designer_State_Ex_Join_Preview(supportId As Integer, active As cSTR_RCB_JoinPreview, drafts As IReadOnlyList(Of cSTR_RCB_JoinLaneDraft))
        Dim supports = _editingBeam.Model.List_Support
        Dim supportIndex = active.SupportIndex
        If supportIndex >= supports.Count OrElse supports(supportIndex).id <> supportId Then
            supportIndex = supports.FindIndex(Function(support) support.id = supportId)
        End If
        Dim previousRows As IEnumerable(Of cSTR_RCB_JoinPreview) = {active}
        If drafts IsNot Nothing Then previousRows = drafts.Select(Function(draft) draft.Preview)
        Dim lanes As New List(Of cSTR_RCB_SelectionLane)()
        Dim activeIndex As Integer = -1
        For Each row In previousRows
            Dim lane = _lanes.FirstOrDefault(Function(item) item.Layer = row.Layer AndAlso item.Location = row.Location)
            If lane Is Nothing Then Continue For
            If row Is active Then activeIndex = lanes.Count
            lanes.Add(lane)
        Next
        If lanes.Count > 0 Then Show_Join_Lanes(lanes, supportIndex, activeIndex, drafts)
    End Sub

    ''' <summary>Nạp các hàng tại cùng gối trong một lần dựng mặt bằng; khi hoàn tác, đối chiếu cặp chờ theo hai thanh nguồn.</summary>
    Private Function Show_Join_Lanes(lanes As IList(Of cSTR_RCB_SelectionLane), supportIndex As Integer, Optional activeIndex As Integer = -1, Optional previousDrafts As IReadOnlyList(Of cSTR_RCB_JoinLaneDraft) = Nothing) As Boolean
        If Not clsRCB_RebarJoin.Can_Join_At_Support(_editingBeam.Model, supportIndex, molRender.List_Region_Beam, molRender.List_Region_Support) Then
            Hide_Join_Preview()
            Return False
        End If
        Dim previews As List(Of cSTR_RCB_JoinPreview) = Nothing
        Dim msg_error As New List(Of String)()
        If Not clsRCB_RebarJoin.Try_Create_Previews(_editingBeam.Model, molRender.List_Beam_Rebar_Rendered, molRender.List_Region_Beam, molRender.List_Region_Support, lanes, supportIndex, previews, msg_error) Then
            Hide_Join_Preview()
            _joinPreview.Show_Join_Errors(msg_error)
            Return True
        End If
        CancelSelection(False)
        If _joinPreview Is Nothing Then
            _joinPreview = New ucRCB_RebarJoinPreview()
            AddHandler _joinPreview.JoinRequested, AddressOf Join_Preview_Requested
            AddHandler _joinPreview.UnjoinRequested, AddressOf Join_Preview_Unjoin_Requested
            AddHandler _joinPreview.CloseRequested, AddressOf Join_Preview_Close_Requested
            AddHandler _joinPreview.BatchJoinRequested, AddressOf Join_Preview_Batch_Requested
            AddHandler _joinPreview.AllowLargeOffsetChanged, AddressOf Join_Preview_Allow_Large_Offset_Changed
            joinPreviewHost.Content = _joinPreview
        End If
        For Each preview In previews
            preview.AllowLargeLevelOffset = _joinPreview.AllowLargeOffset
        Next
        _selectedJoinLane = lanes(0).Id
        _selectedJoinX = _editingBeam.Model.Return_Position_by_Point(supportIndex)
        joinPreviewHost.Visibility = Visibility.Visible
        If previews.Count = 1 Then
            _joinPreview.Show_Preview(previews(0))
        Else
            Dim drafts As New List(Of cSTR_RCB_JoinLaneDraft)()
            For Each preview In previews
                Dim draft = clsRCB_RebarJoin.Create_Join_Draft(_editingBeam.Model, molRender.List_Beam_Rebar_Rendered, preview)
                If previousDrafts IsNot Nothing Then
                    Dim previous = previousDrafts.First(Function(item) item.Preview.Layer = preview.Layer AndAlso item.Preview.Location = preview.Location)
                    clsRCB_RebarJoin.Restore_Staged_Pairs(draft, previous)
                End If
                drafts.Add(draft)
            Next
            _joinPreview.Show_Batch(drafts, activeIndex)
        End If
        Present_Drawing(molRender.Data_Object, False, False)
        _joinPreview.Focus()
        Return True
    End Function

    ''' <summary>Xét lại các cặp của lượt nhiều hàng theo tùy chọn nối bẻ xiên mới; giữ hàng đang xem và các cặp chờ còn hợp lệ, không sửa model.</summary>
    Private Sub Join_Preview_Allow_Large_Offset_Changed()
        Dim active = _joinPreview.ActivePreview
        Dim drafts = _joinPreview.BatchDrafts
        If active Is Nothing OrElse drafts Is Nothing Then Return
        Dim supportId = _editingBeam.Model.List_Support(active.SupportIndex).id
        Restore_Designer_State_Ex_Join_Preview(supportId, active, drafts.ToList())
    End Sub

    ''' <summary>Đóng riêng khung nối thép bằng nút X và trả focus về mặt đứng.</summary>
    Private Sub Join_Preview_Close_Requested()
        Hide_Join_Preview()
        Present_Drawing(molRender.Data_Object, False, False)
        mainDrawingVisual.Focus()
    End Sub

    ''' <summary>Đóng preview và xóa dấu chọn, không sửa model hoặc lịch sử.</summary>
    Private Sub Hide_Join_Preview()
        _selectedJoinLane = -1
        _selectedJoinX = Nothing
        joinPreviewHost.Visibility = Visibility.Collapsed
        If _joinPreview IsNot Nothing Then _joinPreview.Clear_Batch()
    End Sub

    ''' <summary>Dựng thử và nhận toàn bộ cặp hợp lệ bằng một lần commit; báo tổng số cặp sau khi nhận.</summary>
    Private Sub Join_Preview_Batch_Requested(drafts As List(Of cSTR_RCB_JoinLaneDraft))
        Dim updated As cSTR_RCB_INFO = Nothing
        Dim msg_error As New List(Of String)()
        If Not clsRCB_RebarJoin.Try_Join_Batch(_editingBeam.Model, molRender.List_Beam_Rebar_Rendered, drafts, updated, msg_error) Then
            _joinPreview.Show_Join_Errors(msg_error)
            Return
        End If
        Dim count = drafts.Sum(Function(draft) draft.Choices.Where(Function(pair) pair.IsStaged).Count())
        Dim support = drafts(0).Preview.SupportIndex + 1
        If CommitBeamModel(updated) Then
            mainDrawingVisual.Focus()
            ToastService.Show(Me, "Đã nối " & count & " cặp tại gối " & support & ".", ToastService.ENUM_ToastType.Success)
        End If
    End Sub

    ''' <summary>Chọn thanh đã nối trên mặt đứng sẽ sửa hai lớp nguồn của cặp đó, kể cả khi không còn thanh rời để chọn; không đưa mảnh render sinh thêm vào model.</summary>
    Private Function Resolve_Joined_Layer_Selection(identities As List(Of cSTR_DrawingObject_IndentifyData)) As List(Of cSTR_DrawingObject_IndentifyData)
        Dim result As New List(Of cSTR_DrawingObject_IndentifyData)()
        For Each identity In identities
            Dim link As cSTR_RCB_RebarJoin = Nothing
            If identity.object_type = ENUM_ElementType.Slab_Rebar_Top AndAlso identity.object_part_id > 0 Then
                Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = identity.object_id)
                If rendered IsNot Nothing AndAlso identity.object_part_id <= rendered.Segment_List.Count Then
                    Dim joinId = rendered.Segment_List(identity.object_part_id - 1).JoinId
                    If joinId > 0 Then link = clsRCB_RebarJoin.Find_Link(SYS_ConfigBeam, molRender.List_Beam_Rebar_Rendered, joinId)
                End If
            End If
            If link Is Nothing Then
                result.Add(identity)
                Continue For
            End If
            For Each source In {link.LeftBar, link.RightBar}
                result.Add(New cSTR_DrawingObject_IndentifyData With {
                    .object_type = ENUM_ElementType.Slab_Rebar_Top,
                    .object_id = source.BarId, .object_part_id = source.PieceIndex + 1})
            Next
        Next
        Return result
    End Function

    ''' <summary>Tô chọn cả thanh nối thuộc lớp đang sửa; lấy metadata từ cache, không thay hình học hay thông tin thanh nguồn.</summary>
    Private Sub Refresh_Selection_Ex_Add_Joined_Pieces(identities As List(Of cSTR_DrawingObject_IndentifyData))
        Dim links = clsRCB_RebarJoin.Get_All_Links(SYS_ConfigBeam, molRender.List_Beam_Rebar_Rendered)
        If links.Count = 0 Then Return
        Dim sourceKeys As New HashSet(Of (BarId As Integer, PieceIndex As Integer))()
        For Each identity In identities
            sourceKeys.Add((CInt(identity.object_id), identity.object_part_id - 1))
        Next
        For Each link In links
            Dim selectsLeft = sourceKeys.Contains((link.LeftBar.BarId, link.LeftBar.PieceIndex))
            Dim selectsRight = sourceKeys.Contains((link.RightBar.BarId, link.RightBar.PieceIndex))
            If Not selectsLeft AndAlso Not selectsRight Then Continue For
            Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = link.LeftBar.BarId)
            If rendered Is Nothing Then Continue For
            Dim index = rendered.Segment_List.FindIndex(Function(piece) piece.JoinId = link.id)
            If index < 0 OrElse sourceKeys.Contains((rendered.bar_id, index)) Then Continue For
            sourceKeys.Add((rendered.bar_id, index))
            identities.Add(New cSTR_DrawingObject_IndentifyData With {
                .object_type = ENUM_ElementType.Slab_Rebar_Top,
                .object_id = rendered.bar_id, .object_part_id = index + 1})
        Next
    End Sub

    ''' <summary>Đưa Esc về khung nối đang mở để bỏ chọn ở cả một hàng và nhiều hàng; định tuyến các phím khác khi focus trong khung.</summary>
    Private Function Handle_Join_Key(e As KeyEventArgs) As Boolean
        If _joinPreview Is Nothing OrElse joinPreviewHost.Visibility <> Visibility.Visible Then Return False
        If e.Key = Key.Escape Then
            _joinPreview.Handle_Key(e)
            Return True
        End If
        If Not _joinPreview.IsKeyboardFocusWithin Then Return False
        Return _joinPreview.Handle_Key(e)
    End Function

    ''' <summary>Nhận một bước Undo cho toàn bộ các cặp bị hủy rồi mở lại đúng hàng tại gối với các thanh nguồn.</summary>
    Private Sub Join_Preview_Unjoin_Requested(preview As cSTR_RCB_JoinPreview, joinIds As List(Of Integer))
        Dim updated As cSTR_RCB_INFO = Nothing
        Dim msg_error As New List(Of String)()
        If Not clsRCB_RebarJoin.Try_Unjoin(_editingBeam.Model, preview.SupportIndex, joinIds, updated, msg_error) Then
            _joinPreview.Show_Join_Errors(msg_error)
            Return
        End If
        If CommitBeamModel(updated) Then
            Dim lane = _lanes.First(Function(item) item.Layer = preview.Layer AndAlso item.Location = preview.Location)
            Show_Join_Preview(lane, preview.SupportIndex)
        End If
    End Sub

    ''' <summary>Tạo cặp nối trên bản sao, kiểm tra bằng pipeline chung rồi nhận một bước Undo.</summary>
    Private Sub Join_Preview_Requested(preview As cSTR_RCB_JoinPreview, first As cSTR_RCB_JoinBar, second As cSTR_RCB_JoinBar)
        Dim updated As cSTR_RCB_INFO = Nothing
        Dim msg_error As New List(Of String)()
        If Not clsRCB_RebarJoin.Try_Join(_editingBeam.Model, molRender.List_Beam_Rebar_Rendered, preview, first, second, updated, msg_error) Then
            _joinPreview.Show_Join_Errors(msg_error)
            Return
        End If
        Dim lane = _lanes.First(Function(item) item.Id = _selectedJoinLane)
        If CommitBeamModel(updated) Then
            Show_Join_Preview(lane, preview.SupportIndex)
        End If
    End Sub
End Class
