Imports kcs_common.clsSYS_TYPE

Partial Public NotInheritable Class clsRCB_RebarJoin
    ''' <summary>Giữ các cặp chờ còn hợp lệ sau Undo/Redo theo định danh thanh vật lý của hai đầu.</summary>
    Friend Shared Sub Restore_Staged_Pairs(current As cSTR_RCB_JoinLaneDraft, previous As cSTR_RCB_JoinLaneDraft)
        Dim staged As New HashSet(Of (String, String))()
        For Each pair In previous.Choices
            If pair.IsStaged Then
                staged.Add((Get_Row_Key(previous.Preview.Bars(pair.LeftIndex)), Get_Row_Key(previous.Preview.Bars(pair.RightIndex))))
            End If
        Next
        For Each pair In current.Choices
            Dim leftKey = Get_Row_Key(current.Preview.Bars(pair.LeftIndex))
            Dim rightKey = Get_Row_Key(current.Preview.Bars(pair.RightIndex))
            pair.IsStaged = pair.Problem.Length = 0 AndAlso staged.Contains((leftKey, rightKey))
        Next
    End Sub

    ''' <summary>Xét các cặp trong đúng một hàng; chọn sẵn khi hai đầu chỉ có thể ghép với nhau.</summary>
    Friend Shared Function Create_Join_Draft(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), preview As cSTR_RCB_JoinPreview) As cSTR_RCB_JoinLaneDraft
        Dim draft As New cSTR_RCB_JoinLaneDraft With {.Preview = preview}
        If preview Is Nothing OrElse Not Can_Join_At_Support(model, preview.SupportIndex) Then Return draft
        Dim indices = Enumerable.Range(0, preview.Bars.Count).Where(Function(i) preview.Bars(i).JoinId = 0)
        Dim ordered = indices.OrderBy(Function(i) preview.Bars(i).Points(0).Y).ToList()
        Dim left = ordered.Where(Function(i) preview.Bars(i).IsLeft).ToList()
        Dim right = ordered.Where(Function(i) Not preview.Bars(i).IsLeft).ToList()
        Dim msg_error As New List(Of String)()
        For leftOrdinal As Integer = 0 To left.Count - 1
            Dim leftBar = preview.Bars(left(leftOrdinal))
            For rightOrdinal As Integer = 0 To right.Count - 1
                Dim rightBar = preview.Bars(right(rightOrdinal))
                Dim choice As New cSTR_RCB_JoinChoice With {.LeftIndex = left(leftOrdinal), .RightIndex = right(rightOrdinal)}
                choice.Caption = (leftOrdinal + 1) & "↔" & (rightOrdinal + 1) & " Ø" & leftBar.Diameter
                Dim path As List(Of cSTR_Point) = Nothing
                If Try_Validate_Pair(model, rendered, preview, leftBar, rightBar, msg_error, path) Then
                    ' Giữ cả điểm cắt đã trùng mép trong dung sai của Join_Paths_Ex_Trim.
                    choice.SupportPath = path.Where(Function(p) p.X >= preview.LeftFace - 0.001D AndAlso p.X <= preview.RightFace + 0.001D).ToList()
                Else
                    choice.Problem = String.Join(" ", msg_error)
                End If
                draft.Choices.Add(choice)
            Next
        Next
        Dim valid = draft.Choices.Where(Function(pair) pair.Problem.Length = 0).ToList()
        Dim leftMatches = valid.ToLookup(Function(pair) pair.LeftIndex)
        Dim rightMatches = valid.ToLookup(Function(pair) pair.RightIndex)
        For Each pair In valid
            pair.IsStaged = leftMatches(pair.LeftIndex).Count() = 1 AndAlso rightMatches(pair.RightIndex).Count() = 1
        Next
        Return draft
    End Function

    ''' <summary>Kiểm tra lại tất cả cặp đã chọn tại cùng gối rồi thêm vào một bản sao model cho một lần nhận và hoàn tác.</summary>
    Friend Shared Function Try_Join_Batch(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), drafts As IList(Of cSTR_RCB_JoinLaneDraft), ByRef result As cSTR_RCB_INFO, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        result = Nothing
        If drafts Is Nothing OrElse drafts.Count = 0 Then
            msg_error.Add("Chọn ít nhất một cặp thanh để nối.")
            Return False
        End If
        Dim firstPreview = drafts(0)?.Preview
        If firstPreview Is Nothing OrElse Not Can_Join_At_Support(model, firstPreview.SupportIndex) Then
            msg_error.Add(JoinSectionMessage)
            Return False
        End If
        Dim links As New List(Of cSTR_RCB_RebarJoin)()
        Dim used As New HashSet(Of String)(StringComparer.Ordinal)
        If model.RebarJoins IsNot Nothing Then
            For Each saved In model.RebarJoins
                used.Add(Get_Row_Key(saved.LeftBar))
                used.Add(Get_Row_Key(saved.RightBar))
            Next
        End If
        Dim pairErrors As New List(Of String)()
        For Each draft In drafts
            Dim preview = draft?.Preview
            If preview Is Nothing OrElse preview.SupportIndex <> firstPreview.SupportIndex Then
                msg_error.Add("Chọn các hàng thép tại cùng một gối giữa.")
                Return False
            End If
            For Each pair In draft.Choices.Where(Function(item) item.IsStaged)
                Dim left = preview.Bars(pair.LeftIndex)
                Dim right = preview.Bars(pair.RightIndex)
                Dim link As cSTR_RCB_RebarJoin = Nothing
                If Not Try_Prepare_Link(model, rendered, preview, left, right, link, pairErrors) Then
                    msg_error.Add(preview.Label & " · " & String.Join(" ", pairErrors))
                ElseIf Not used.Add(Get_Row_Key(left)) OrElse Not used.Add(Get_Row_Key(right)) Then
                    msg_error.Add(preview.Label & " · Một thanh đã thuộc cặp nối khác.")
                Else
                    links.Add(link)
                End If
            Next
        Next
        If msg_error.Count > 0 Then Return False
        If links.Count = 0 Then
            msg_error.Add("Chọn ít nhất một cặp thanh để nối.")
            Return False
        End If
        Dim candidate = clsRCB_Project.Clone_Model(model)
        For Each link In links
            Append_Link(candidate, link)
        Next
        result = candidate
        Return True
    End Function
End Class
