Imports kcs_common.clsSYS_TYPE

Partial Public Class ucRCB_RebarJoinPreview
    ''' <summary>Các hàng được quét tại gối đang mở, chỉ giữ trong thời gian xem trước.</summary>
    Private _drafts As List(Of cSTR_RCB_JoinLaneDraft)
    ''' <summary>Phản hồi cho thao tác pick/quét trên hàng đang xem.</summary>
    Private _selectionNotice As String
    ''' <summary>Yêu cầu Designer nhận tất cả các cặp đã đánh dấu trong một thao tác.</summary>
    Friend Event BatchJoinRequested(drafts As List(Of cSTR_RCB_JoinLaneDraft))

    ''' <summary>Hàng đang hiển thị, kể cả khi người dùng đã chuyển hàng trong lượt quét.</summary>
    Friend ReadOnly Property ActivePreview As cSTR_RCB_JoinPreview
        Get
            Return _preview
        End Get
    End Property

    ''' <summary>Các hàng và cặp chờ của khung đang mở để đối chiếu khi phục hồi lịch sử.</summary>
    Friend ReadOnly Property BatchDrafts As IReadOnlyList(Of cSTR_RCB_JoinLaneDraft)
        Get
            Return _drafts
        End Get
    End Property

    ''' <summary>Cho Designer hủy các lựa chọn tạm khi nhận lượt dựng model mới.</summary>
    Friend ReadOnly Property IsBatchOpen As Boolean
        Get
            Return _drafts IsNot Nothing
        End Get
    End Property

    ''' <summary>Tên ngắn của hàng theo lớp và phía thép, dùng trong tiêu đề và danh sách chọn.</summary>
    Private Shared Function Get_Lane_Name(preview As cSTR_RCB_JoinPreview) As String
        Dim side = " dưới"
        If preview.Layer = ENUM_Beam_Bar_Layer.TOP Then side = " trên"
        Return preview.Location.ToString().Replace("_BAR", String.Empty) & side
    End Function

    ''' <summary>Hủy danh sách tạm trước khi đóng hoặc chuyển sang gối khác.</summary>
    Friend Sub Clear_Batch()
        If _drafts Is Nothing Then Return
        _drafts = Nothing
        _preview = Nothing
        _selected.Clear()
        _selectionNotice = String.Empty
        lstJoinLanes.Items.Clear()
        lstJoinLanes.Visibility = Visibility.Collapsed
        joinDetailHost.Visibility = Visibility.Collapsed
    End Sub

    ''' <summary>Mở nhiều hàng và ưu tiên hiển thị hàng có cặp cần người dùng chọn.</summary>
    Friend Sub Show_Batch(drafts As List(Of cSTR_RCB_JoinLaneDraft), Optional activeIndex As Integer = -1)
        Clear_Batch()
        _drafts = drafts
        For Each draft In drafts
            lstJoinLanes.Items.Add(New ListBoxItem With {.Content = Get_Lane_Status(draft)})
        Next
        lstJoinLanes.Visibility = Visibility.Visible
        joinDetailHost.Visibility = Visibility.Visible
        If activeIndex < 0 Then activeIndex = drafts.FindIndex(Function(draft) draft.Choices.Any(Function(pair) pair.Problem.Length = 0 AndAlso Not pair.IsStaged))
        If activeIndex < 0 Then activeIndex = drafts.FindIndex(Function(draft) draft.Choices.Any(Function(pair) pair.IsStaged))
        lstJoinLanes.SelectedIndex = Math.Max(0, activeIndex)
        lstJoinLanes.ScrollIntoView(lstJoinLanes.SelectedItem)
    End Sub

    ''' <summary>Đổi mặt bằng đang xem; các cặp đã ghép ở tất cả các hàng vẫn thuộc lượt Space hiện tại.</summary>
    Private Sub lstJoinLanes_SelectionChanged(sender As Object, e As SelectionChangedEventArgs)
        If _drafts Is Nothing OrElse lstJoinLanes.SelectedIndex < 0 Then Return
        _selectionNotice = String.Empty
        Display_Lane(_drafts(lstJoinLanes.SelectedIndex).Preview)
    End Sub

    ''' <summary>Tóm tắt số cặp đã xếp, các đầu còn ghép được và trường hợp hàng không đủ điều kiện.</summary>
    Private Shared Function Get_Lane_Status(draft As cSTR_RCB_JoinLaneDraft) As String
        Dim prefix = Get_Lane_Name(draft.Preview) & " · "
        If draft.Choices.Count = 0 Then Return prefix & "Thiếu đầu thanh tự do"
        Dim valid = draft.Choices.Where(Function(pair) pair.Problem.Length = 0).ToList()
        If valid.Count = 0 Then
            If draft.Choices.All(Function(pair) draft.Preview.Bars(pair.LeftIndex).Diameter <> draft.Preview.Bars(pair.RightIndex).Diameter) Then Return prefix & "Khác đường kính"
            Return prefix & "Chưa đủ điều kiện nối"
        End If
        Dim staged = valid.Where(Function(pair) pair.IsStaged).ToList()
        If staged.Count = 0 Then Return prefix & "Cần chọn cặp"
        Dim usedLeft As New HashSet(Of Integer)(staged.Select(Function(pair) pair.LeftIndex))
        Dim usedRight As New HashSet(Of Integer)(staged.Select(Function(pair) pair.RightIndex))
        Dim caption = prefix & staged.Count & " cặp chờ nối"
        If valid.Any(Function(pair) Not usedLeft.Contains(pair.LeftIndex) AndAlso Not usedRight.Contains(pair.RightIndex)) Then caption &= " · còn cặp để chọn"
        Return caption
    End Function

    ''' <summary>Ghép hai đầu bằng pick hoặc quét; bấm vào thân màu cam để bỏ riêng cặp đó khỏi lượt nối.</summary>
    Private Sub Select_Batch_Bars(indices As List(Of Integer), mode As ENUM_SelectMode)
        Dim draft = _drafts(lstJoinLanes.SelectedIndex)
        _selectionNotice = String.Empty
        If mode = ENUM_SelectMode.byWindow Then _selected.Clear()
        If mode = ENUM_SelectMode.byPick AndAlso indices.Count = 1 AndAlso _selected.Count = 0 Then
            Dim index = indices(0)
            Dim staged = draft.Choices.FirstOrDefault(Function(pair) pair.IsStaged AndAlso (pair.LeftIndex = index OrElse pair.RightIndex = index))
            If staged IsNot Nothing Then
                staged.IsStaged = False
                Return
            End If
        End If
        For Each index In indices
            If _selected.Contains(index) Then
                _selected.Remove(index)
            Else
                _selected.Add(index)
            End If
        Next
        Dim stagedPairs = draft.Choices.Where(Function(pair) pair.IsStaged)
        If _selected.Any(Function(i) _preview.Bars(i).JoinId > 0) Then
            _selectionNotice = "Thanh này đã nối. Để hủy nối, mở riêng hình thoi của hàng, chọn thanh rồi nhấn Delete."
        ElseIf stagedPairs.Any(Function(pair) _selected.Contains(pair.LeftIndex) OrElse _selected.Contains(pair.RightIndex)) Then
            _selectionNotice = "Đầu thanh đã thuộc cặp màu cam. Bấm vào thân màu cam để bỏ cặp trước."
        ElseIf _selected.Count > 2 Then
            _selectionNotice = "Vùng quét có " & _selected.Count & " thanh. Quét một thanh mỗi nhịp cho từng cặp."
        ElseIf _selected.Count < 2 Then
            Return
        Else
            Dim pair = draft.Choices.FirstOrDefault(Function(choice) _selected.Contains(choice.LeftIndex) AndAlso _selected.Contains(choice.RightIndex))
            If pair Is Nothing Then
                _selectionNotice = "Hai đầu phải nằm ở hai nhịp. Chọn một thanh bên trái và một thanh bên phải gối."
            ElseIf pair.Problem.Length > 0 Then
                _selectionNotice = pair.Problem
            Else
                pair.IsStaged = True
            End If
        End If
        _selected.Clear()
    End Sub

    ''' <summary>Cập nhật hình của hàng hiện tại, danh sách cặp và số cặp sẽ nhận trên toàn bộ các hàng.</summary>
    Private Sub Refresh_Batch()
        Dim index = lstJoinLanes.SelectedIndex
        Dim draft = _drafts(index)
        Dim staged = draft.Choices.Where(Function(pair) pair.IsStaged).ToList()
        joinDrawing.Set_DrawingObjectData(clsRCB_RebarJoin.Draw_Preview(_preview, _selected, staged))
        DirectCast(lstJoinLanes.Items(index), ListBoxItem).Content = Get_Lane_Status(draft)
        Dim lines As New List(Of String)()
        If staged.Count > 0 Then lines.Add("Cặp chờ nối: " & String.Join(", ", staged.Select(Function(pair) pair.Caption)) & ".")
        If Not String.IsNullOrEmpty(_selectionNotice) Then
            lines.Add(_selectionNotice)
        ElseIf _selected.Count = 1 Then
            lines.Add("Chọn thanh ở nhịp đối diện để ghép cặp.")
        ElseIf draft.Choices.Count = 0 Then
            lines.Add("Cần một đầu thanh chưa nối ở mỗi nhịp.")
        ElseIf draft.Choices.All(Function(pair) pair.Problem.Length > 0) Then
            lines.AddRange(draft.Choices.Select(Function(pair) pair.Problem).Distinct())
        Else
            lines.Add("Chọn một thanh mỗi nhịp để ghép. Bấm thân màu cam để bỏ cặp.")
        End If
        lblJoinDetail.Text = String.Join(" ", lines)
        Dim count = _drafts.Sum(Function(lane) lane.Choices.Where(Function(pair) pair.IsStaged).Count())
        lblStatus.Text = "Space: nối " & count & " cặp · Esc: hủy lượt"
    End Sub
End Class
