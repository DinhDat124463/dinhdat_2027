Imports System.Windows.Input
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_common_wpf

''' <summary>Hiện mặt bằng ngang của từng hàng tại gối, chọn các cặp và gửi một yêu cầu nối cho Designer.</summary>
Public Class ucRCB_RebarJoinPreview
    ''' <summary>Dữ liệu mặt bằng được dựng từ kết quả đã nhận của Designer.</summary>
    Private _preview As cSTR_RCB_JoinPreview
    ''' <summary>Tập chỉ số thanh được pick hoặc quét; giữ đủ tập để báo lỗi khi chọn quá hai thanh.</summary>
    Private ReadOnly _selected As New List(Of Integer)()
    ''' <summary>Gộp các yêu cầu fit trong cùng lượt layout; callback luôn dùng dữ liệu preview mới nhất.</summary>
    Private _previewDrawPending As Boolean
    ''' <summary>Yêu cầu Designer đóng khung preview bằng nút X.</summary>
    Public Event CloseRequested()
    ''' <summary>Yêu cầu nối hai thanh; caller kiểm tra và commit trên bản sao model.</summary>
    Public Event JoinRequested(preview As cSTR_RCB_JoinPreview, first As cSTR_RCB_JoinBar, second As cSTR_RCB_JoinBar)
    ''' <summary>Yêu cầu hủy các cặp nối được chọn trên mặt bằng của một hàng tại gối trong cùng một lượt.</summary>
    Public Event UnjoinRequested(preview As cSTR_RCB_JoinPreview, joinIds As List(Of Integer))

    ''' <summary>Khởi tạo control và dùng cơ chế chọn DrawingVisual hiện có.</summary>
    Public Sub New()
        InitializeComponent()
        joinDrawing.Mouse_Event = ENUM_MouseEvent.Select
        joinDrawing.isMouseMovePreview = True
        joinDrawing.isShow_Coordinate = False
        joinDrawing.SnapMode_On = False
    End Sub

    ''' <summary>Nạp kết quả mới, xóa lựa chọn cũ và fit phần hai nhịp sát gối.</summary>
    Public Sub Show_Preview(preview As cSTR_RCB_JoinPreview)
        Clear_Batch()
        preview.AllowLargeLevelOffset = True
        Display_Lane(preview)
    End Sub

    ''' <summary>Hiện đúng mặt bằng hàng đang xem và dùng chung tọa độ DrawingVisual cho hình vẽ và thao tác chọn.</summary>
    Private Sub Display_Lane(preview As cSTR_RCB_JoinPreview)
        _preview = preview
        _selected.Clear()
        lblTitle.Text = "Nối thép · " & Get_Lane_Name(preview) & " · Gối " & (preview.SupportIndex + 1)
        Refresh_Preview()
    End Sub

    ''' <summary>Chọn lại thanh vừa nối để hiển thị số hiệu trên mặt bằng.</summary>
    Public Sub Select_Joined(joinId As Integer)
        _selected.Clear()
        Dim index = _preview.Bars.FindIndex(Function(bar) bar.JoinId = joinId)
        If index >= 0 Then _selected.Add(index)
        Refresh_Preview()
        Focus()
    End Sub

    ''' <summary>Esc bỏ chọn, Space xác nhận nối và Delete hủy cặp đang chọn khi mở riêng một hàng.</summary>
    Public Function Handle_Key(e As KeyEventArgs) As Boolean
        If Keyboard.Modifiers <> ModifierKeys.None Then
            Return False
        End If
        If e.Key = Key.Escape Then
            If _drafts IsNot Nothing Then
                For index As Integer = 0 To _drafts.Count - 1
                    Dim draft = _drafts(index)
                    For Each pair In draft.Choices
                        pair.IsStaged = False
                    Next
                    DirectCast(lstJoinLanes.Items(index), ListBoxItem).Content = Get_Lane_Status(draft)
                Next
            End If
            _selected.Clear()
            _selectionNotice = String.Empty
            Refresh_Preview()
            Return True
        End If
        If e.Key = Key.Space Then
            If e.IsRepeat Then Return True
            Request_Join()
            Return True
        End If
        If e.Key = Key.Delete Then
            If e.IsRepeat Then Return True
            Request_Unjoin()
            Return True
        End If
        Return e.Key = Key.Enter
    End Function

    ''' <summary>Yêu cầu nối dùng chung cho phím Space và nút Nối thép: khi quét nhiều hàng gửi các cặp đã xếp, khi mở một hàng gửi đúng cặp hai thanh đang chọn; thiếu điều kiện thì hiện lỗi trên khung.</summary>
    Private Sub Request_Join()
        If _preview Is Nothing Then Return
        If _drafts IsNot Nothing Then
            If _selected.Count > 0 Then
                _selectionNotice = "Chọn đủ một cặp hoặc bỏ chọn đầu thanh đang chọn trước khi nối."
                Refresh_Preview()
            Else
                RaiseEvent BatchJoinRequested(_drafts)
            End If
            Return
        End If
        If _selected.Count = 2 Then
            RaiseEvent JoinRequested(_preview, _preview.Bars(_selected(0)), _preview.Bars(_selected(1)))
            Return
        End If
        If _selected.Count = 1 AndAlso _preview.Bars(_selected(0)).JoinId > 0 Then Return
        Show_Join_Errors(New List(Of String) From {"Chọn đúng hai thanh, mỗi thanh ở một nhịp, trước khi nối."})
    End Sub

    ''' <summary>Yêu cầu hủy nối dùng chung cho phím Delete và nút Bỏ nối: gửi các mối nối có thanh trong tập chọn; không áp dụng khi đang quét nhiều hàng.</summary>
    Private Sub Request_Unjoin()
        If _preview Is Nothing OrElse _drafts IsNot Nothing Then Return
        Dim joinIds As List(Of Integer) = Get_Selected_Join_Ids()
        If joinIds.Count > 0 Then
            RaiseEvent UnjoinRequested(_preview, joinIds)
        Else
            Show_Join_Errors(New List(Of String) From {"Chọn các thanh đã nối để hủy nối."})
        End If
    End Sub

    ''' <summary>Trả các ID mối nối, không trùng, của những thanh đã nối trong tập chọn hiện tại.</summary>
    Private Function Get_Selected_Join_Ids() As List(Of Integer)
        Dim joinedBars = _selected.Select(Function(index) _preview.Bars(index)).Where(Function(bar) bar.JoinId > 0)
        Return joinedBars.Select(Function(bar) bar.JoinId).Distinct().ToList()
    End Function

    ''' <summary>Bật nút Nối thép khi chọn đúng hai thanh hoặc khi quét nhiều hàng không còn đầu thanh chọn dở; bật nút Bỏ nối khi tập chọn có thanh đã nối và không quét nhiều hàng.</summary>
    Private Sub Update_Action_Buttons()
        If btnJoin Is Nothing OrElse btnUnjoin Is Nothing Then Return
        If _preview Is Nothing Then
            btnJoin.IsEnabled = False
            btnUnjoin.IsEnabled = False
            Return
        End If
        If _drafts IsNot Nothing Then
            btnJoin.IsEnabled = _selected.Count = 0
            btnUnjoin.IsEnabled = False
            Return
        End If
        btnJoin.IsEnabled = _selected.Count = 2
        btnUnjoin.IsEnabled = Get_Selected_Join_Ids().Count > 0
    End Sub

    ''' <summary>Nối như phím Space rồi trả focus cho hình để tiếp tục dùng phím.</summary>
    Private Sub btnJoin_Click(sender As Object, e As RoutedEventArgs)
        Request_Join()
        joinDrawing.Focus()
    End Sub

    ''' <summary>Hủy nối như phím Delete rồi trả focus cho hình để tiếp tục dùng phím.</summary>
    Private Sub btnUnjoin_Click(sender As Object, e As RoutedEventArgs)
        Request_Unjoin()
        joinDrawing.Focus()
    End Sub

    ''' <summary>Pick thêm/bỏ từng thanh; quét thay tập chọn bằng toàn bộ thanh trong vùng, không tự cắt còn hai thanh.</summary>
    Private Sub joinDrawing_Object_Selected(items As List(Of cSTR_DrawingObject_IndentifyData), mode As ENUM_SelectMode, button As MouseButton)
        If button <> MouseButton.Left OrElse _preview Is Nothing OrElse items Is Nothing Then Return
        Dim indices As New List(Of Integer)()
        For Each item In items
            Dim index As Integer
            If item Is Nothing OrElse item.object_type <> ENUM_ElementType.Slab_Rebar_Top OrElse Not Integer.TryParse(CStr(item.object_id), index) Then Continue For
            If index < 0 OrElse index >= _preview.Bars.Count Then Continue For
            If Not indices.Contains(index) Then indices.Add(index)
            If mode = ENUM_SelectMode.byPick Then Exit For
        Next
        If _drafts IsNot Nothing Then
            Select_Batch_Bars(indices, mode)
            joinDrawing.Focus()
            Refresh_Preview()
            Return
        End If
        If mode = ENUM_SelectMode.byWindow Then _selected.Clear()
        For Each index In indices
            If _selected.Contains(index) Then
                If mode = ENUM_SelectMode.byPick Then _selected.Remove(index)
            Else
                _selected.Add(index)
            End If
        Next
        joinDrawing.Focus()
        Refresh_Preview()
    End Sub

    ''' <summary>Luôn fit toàn bộ hình cục bộ khi dữ liệu/lựa chọn đổi; không gọi pipeline dựng toàn dầm.</summary>
    Private Sub Refresh_Preview()
        lblStatus.SetResourceReference(TextBlock.ForegroundProperty, "KCS_TextPrimaryColor")
        Update_Action_Buttons()
        If _drafts IsNot Nothing Then
            Refresh_Batch()
            Queue_Preview_Draw()
            Return
        End If
        joinDrawing.Set_DrawingObjectData(clsRCB_RebarJoin.Draw_Preview(_preview, _selected))
        Queue_Preview_Draw()
        lblStatus.Text = "Space: nối"
        If _selected.Count = 1 AndAlso _preview.Bars(_selected(0)).JoinId > 0 Then
            lblStatus.Text = _preview.Bars(_selected(0)).Mark & " · Đã nối · Delete: hủy nối"
        ElseIf _selected.Any(Function(index) _preview.Bars(index).JoinId > 0) Then
            lblStatus.Text = "Đã chọn " & _selected.Count & " thanh · Delete: hủy các mối nối đã chọn"
        ElseIf _selected.Count > 2 Then
            lblStatus.Text = "Đã chọn " & _selected.Count & " thanh · Quét lại hoặc bỏ chọn để còn đúng 2 thanh."
        End If
    End Sub

    ''' <summary>Đợi Loaded và layout của DrawingVisual hoàn tất trước khi fit, tránh dùng kích thước viewport cũ hoặc bằng 0.</summary>
    Private Sub Queue_Preview_Draw()
        If _preview Is Nothing OrElse _previewDrawPending Then Return
        _previewDrawPending = True
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, New Action(AddressOf Queue_Preview_Draw_Ex_Draw))
    End Sub

    ''' <summary>Fit dữ liệu hiện tại sau layout; khung chưa sẵn sàng sẽ được yêu cầu lại bởi Loaded, đổi kích thước hoặc hiện lại.</summary>
    Private Sub Queue_Preview_Draw_Ex_Draw()
        _previewDrawPending = False
        If _preview Is Nothing OrElse Not IsLoaded OrElse Not joinDrawing.IsLoaded OrElse Not IsVisible Then Return
        If joinDrawing.SYS_Viewport.ScreenWidth <= 0 OrElse joinDrawing.SYS_Viewport.ScreenHeight <= 0 Then Return
        joinDrawing.Draw(True)
    End Sub

    ''' <summary>Phát yêu cầu đóng khung cho Designer, không đóng cửa sổ thiết kế dầm.</summary>
    Private Sub btnClose_Click(sender As Object, e As RoutedEventArgs)
        RaiseEvent CloseRequested()
    End Sub

    ''' <summary>Chặn lăn chuột trong preview để giữ Zoom Extents; không truyền zoom tới vùng dầm phía sau.</summary>
    Private Sub drawingHost_PreviewMouseWheel(sender As Object, e As MouseWheelEventArgs)
        e.Handled = True
    End Sub

    ''' <summary>Chặn bắt đầu pan/nhấp đúp chuột giữa; chuột trái tiếp tục pick và quét theo DrawingVisual.</summary>
    Private Sub drawingHost_PreviewMouseDown(sender As Object, e As MouseButtonEventArgs)
        If e.ChangedButton = MouseButton.Middle Then e.Handled = True
    End Sub

    ''' <summary>Chặn nhả chuột giữa tương ứng thao tác pan bị khóa trong preview.</summary>
    Private Sub drawingHost_PreviewMouseUp(sender As Object, e As MouseButtonEventArgs)
        If e.ChangedButton = MouseButton.Middle Then e.Handled = True
    End Sub

    ''' <summary>Yêu cầu fit sau khi cả control cha và DrawingVisual con hoàn tất Loaded.</summary>
    Private Sub ucRCB_RebarJoinPreview_Loaded(sender As Object, e As RoutedEventArgs)
        Queue_Preview_Draw()
    End Sub

    ''' <summary>Giữ phần gối và hai nhịp trong khung khi vùng preview đổi kích thước.</summary>
    Private Sub drawingHost_SizeChanged(sender As Object, e As SizeChangedEventArgs)
        Queue_Preview_Draw()
    End Sub

    ''' <summary>Fit khi mở lại khung đã ẩn, kể cả trường hợp kích thước không đổi nên không có SizeChanged.</summary>
    Private Sub ucRCB_RebarJoinPreview_IsVisibleChanged(sender As Object, e As DependencyPropertyChangedEventArgs)
        If IsVisible Then Queue_Preview_Draw()
    End Sub

    ''' <summary>Hiện lỗi của thao tác nối ngay dưới preview, không che hình vẽ bằng toast.</summary>
    Friend Sub Show_Join_Errors(msg_error As List(Of String))
        lblStatus.Text = String.Join(Environment.NewLine, msg_error)
        lblStatus.SetResourceReference(TextBlock.ForegroundProperty, "KCS_DangerColor")
    End Sub

End Class
