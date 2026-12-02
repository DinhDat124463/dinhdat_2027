Imports System.IO
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading
Imports System.Threading.Tasks
Imports Newtonsoft.Json.Linq

''' <summary>Phiên ChatGPT do ứng dụng RCB sở hữu, được truyền vào cửa sổ hỏi đáp của core.</summary>
Public Interface IRCB_HelpChatSession
    Inherits IDisposable

    ''' <summary>Thông báo nền về thay đổi tài khoản.</summary>
    Event Notification(message As JObject)
    ''' <summary>Trạng thái đăng nhập do Codex trả về.</summary>
    ReadOnly Property IsSignedIn As Boolean
    ''' <summary>Tên tài khoản và gói để hiển thị trong cửa sổ.</summary>
    ReadOnly Property AccountLabel As String
    ''' <summary>Kết nối tiến trình Codex và đọc trạng thái tài khoản.</summary>
    Function Connect(msg_error As List(Of String)) As Task(Of Boolean)
    ''' <summary>Đọc trạng thái sau khi đăng nhập qua trình duyệt.</summary>
    Function Refresh_Account() As Task
    ''' <summary>Yêu cầu URL xác thực ChatGPT cho lần đăng nhập.</summary>
    Function Start_Login(msg_error As List(Of String)) As Task(Of String)
    ''' <summary>Hủy yêu cầu xác thực hiện tại.</summary>
    Function Cancel_Login(msg_error As List(Of String)) As Task(Of Boolean)
    ''' <summary>Đăng xuất tài khoản ChatGPT của phiên Hỏi đáp.</summary>
    Function Logout(msg_error As List(Of String)) As Task(Of Boolean)
    ''' <summary>Gửi câu hỏi và tài liệu hiện hành trong cùng hội thoại.</summary>
    Function Send_Help_Message(payload As String, msg_error As List(Of String)) As Task(Of JObject)
End Interface


''' <summary>Tra cứu thao tác RCB từ danh mục Markdown đã xác minh được đóng gói khi build.</summary>
Friend NotInheritable Class clsRCB_HelpWebsite
    ''' <summary>Tên tài liệu nguồn của các hướng dẫn Markdown đã xác minh.</summary>
    Friend Const Verified_Markdown_Source_Name As String = "TONG_HOP_CHUC_NANG.md"

    Private Shared ReadOnly Verified_Articles As New Lazy(Of List(Of Article))(AddressOf Read_Verified_Markdown)
    Private Shared ReadOnly Search_Stop_Words As New HashSet(Of String)(
        {"ban", "cai", "cho", "co", "cua", "da", "do", "day", "duoc", "gi", "giup", "hay",
         "khi", "lam", "lap", "la", "nao", "nay", "nhu", "o", "phan", "ra", "thi", "thiet", "tro", "toi", "trong", "va", "voi"})
    ''' <summary>Câu trả lời do AI tổng hợp từ các mục Markdown đã xác minh.</summary>
    Friend Class Answer
        ''' <summary>Cho biết giao diện cần kèm liên kết diễn đàn về tính toán kết cấu.</summary>
        Friend Property Show_Structural_Referral As Boolean
        Friend Property Needs_More_Sources As Boolean
        ''' <summary>Câu trả lời bằng tiếng Việt.</summary>
        Friend Property Body As String
        ''' <summary>Các mục Markdown cục bộ đã được dẫn chứng, không có URL công khai.</summary>
        Friend ReadOnly Property Local_Sources As New HashSet(Of String)
    End Class

    ''' <summary>Nội dung thao tác của một mục chức năng.</summary>
    Private Class Passage
        ''' <summary>Văn bản thao tác đã xác minh.</summary>
        Friend Property Body As String
    End Class

    ''' <summary>Tên chức năng và các đoạn hướng dẫn trong danh mục Markdown.</summary>
    Private Class Article
        ''' <summary>Tên chức năng trong danh mục.</summary>
        Friend Property Title As String
        ''' <summary>Các đoạn theo thứ tự xuất hiện.</summary>
        Friend ReadOnly Property Passages As New List(Of Passage)
    End Class


    ''' <summary>Giữ ngữ cảnh chọn nguồn trong một cửa sổ Hỏi đáp.</summary>
    Friend Class Search_Context
        Friend Property Last_Question As String
        Friend ReadOnly Property Topics As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
    End Class

    ''' <summary>Chọn các mục liên quan trước, rồi mở rộng một lần nếu AI thiếu căn cứ.</summary>
    Friend Shared Async Function Find_Answer(question As String, session As IRCB_HelpChatSession, context As Search_Context,
                                             msg_error As List(Of String), cancellation As CancellationToken) As Task(Of Answer)
        msg_error.Clear()
        Dim sourceDuration As Stopwatch = Stopwatch.StartNew()
        cancellation.ThrowIfCancellationRequested()

        Dim localRanked As List(Of Article) = Find_Answer_Ex_Rank(Verified_Articles.Value, question, context)
        Dim initial As List(Of Article) = localRanked.Take(3).ToList()
        If Verified_Articles.Value.Count = 0 Then
            msg_error.Add("Không đọc được nội dung hướng dẫn RCB.")
            Return Nothing
        End If
        Trace.TraceInformation("RCB Help: selected {0}/{1} documents in {2} ms.", initial.Count, localRanked.Count, sourceDuration.ElapsedMilliseconds)

        Dim first As Answer = Await Find_Answer_Ex_Ask(question, session, initial, msg_error, cancellation).ConfigureAwait(False)
        Dim result As Answer = first
        If msg_error.Count = 0 AndAlso (first Is Nothing OrElse first.Needs_More_Sources) Then
            Dim expanded As List(Of Article) = localRanked.Take(7).ToList()
            If Not expanded.SequenceEqual(initial) Then
                Dim more As Answer = Await Find_Answer_Ex_Ask(question, session, expanded, msg_error, cancellation).ConfigureAwait(False)
                If more IsNot Nothing Then result = more
            End If
        End If

        If result IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(result.Body) Then
            context.Last_Question = question
            If result.Local_Sources.Count > 0 Then
                context.Topics.Clear()
                context.Topics.UnionWith(result.Local_Sources)
            End If
        End If
        Return result
    End Function

    ''' <summary>Xếp theo từ của câu hỏi hiện tại, có tính đến chủ đề vừa được dẫn chứng.</summary>
    Private Shared Function Find_Answer_Ex_Rank(articles As IEnumerable(Of Article), question As String, context As Search_Context) As List(Of Article)
        Dim currentText As String = Regex.Replace(Find_Answer_Ex_Normalize(question), "\bo dau\b", "")
        Dim previousText As String = Regex.Replace(Find_Answer_Ex_Normalize(context.Last_Question), "\bo dau\b", "")
        Dim currentWords As String() = Find_Answer_Ex_Get_Words(currentText)
        Dim previousWords As String() = Find_Answer_Ex_Get_Words(previousText)
        Dim phrase As String = " " & String.Join(" ", currentWords) & " "
        Dim ranked As New List(Of KeyValuePair(Of Article, Integer))
        For Each article As Article In articles
            Dim titleText As String = Find_Answer_Ex_Normalize(article.Title)
            Dim bodyText As String = Find_Answer_Ex_Normalize(String.Join(" ", article.Passages.Select(Function(passage) passage.Body)))
            Dim title As New HashSet(Of String)(Find_Answer_Ex_Get_Words(titleText))
            Dim body As New HashSet(Of String)(Find_Answer_Ex_Get_Words(bodyText))
            Dim score As Integer = currentWords.Count(Function(word) title.Contains(word)) * 12
            score += currentWords.Count(Function(word) body.Contains(word)) * 4
            If currentWords.Length > 1 Then
                If titleText.Contains(phrase) Then score += 20
                If bodyText.Contains(phrase) Then score += 12
            End If
            score += previousWords.Count(Function(word) title.Contains(word)) * 2
            score += previousWords.Count(Function(word) body.Contains(word))
            If context.Topics.Contains(article.Title) Then score += 7
            If score > 0 Then ranked.Add(New KeyValuePair(Of Article, Integer)(article, score))
        Next
        Return ranked.OrderByDescending(Function(entry) entry.Value).Select(Function(entry) entry.Key).ToList()
    End Function

    ''' <summary>So khớp được tiếng Việt có dấu và không dấu trong cùng tài liệu.</summary>
    Private Shared Function Find_Answer_Ex_Normalize(value As String) As String
        If String.IsNullOrWhiteSpace(value) Then Return String.Empty
        Dim normalized As String = value.ToLowerInvariant().Replace("đ", "d").Normalize(NormalizationForm.FormD)
        normalized = Regex.Replace(normalized, "\p{Mn}", "")
        Return " " & Regex.Replace(normalized, "[^\p{L}\p{Nd}]+", " ").Trim() & " "
    End Function

    Private Shared Function Find_Answer_Ex_Get_Words(normalized As String) As String()
        Dim words As String() = normalized.Split({" "c}, StringSplitOptions.RemoveEmptyEntries)
        Return words.Where(Function(word) Not Search_Stop_Words.Contains(word)).Distinct().ToArray()
    End Function

    ''' <summary>Gửi các mục Markdown và kiểm tra mã đoạn được dẫn chứng trong lượt hiện tại.</summary>
    Private Shared Async Function Find_Answer_Ex_Ask(question As String, session As IRCB_HelpChatSession, articles As List(Of Article),
                                                    msg_error As List(Of String), cancellation As CancellationToken) As Task(Of Answer)
        Dim passages As New Dictionary(Of Integer, Article)
        Dim documents As JArray = Find_Answer_Ex_Create_Documents(articles, passages)
        Dim input As New JObject From {{"Question", question}, {"Documents", documents}}
        Dim payload As String = input.ToString(Newtonsoft.Json.Formatting.None)
        cancellation.ThrowIfCancellationRequested()
        Dim duration As Stopwatch = Stopwatch.StartNew()
        Dim result As JObject = Await session.Send_Help_Message(payload, msg_error).ConfigureAwait(False)
        Trace.TraceInformation("RCB Help: AI turn with {0} documents, {1} characters in {2} ms.", articles.Count, payload.Length, duration.ElapsedMilliseconds)
        cancellation.ThrowIfCancellationRequested()
        If result Is Nothing Then Return Nothing
        Return Find_Answer_Ex_Read_Reply(result, passages)
    End Function
    ''' <summary>Đọc các mục chức năng đã xác minh được trích khi build và giữ các bước của mỗi chức năng trong cùng một đoạn.</summary>
    Private Shared Function Read_Verified_Markdown() As List(Of Article)
        Dim articles As New List(Of Article)
        Dim assembly = GetType(clsRCB_HelpWebsite).Assembly
        Using stream As Stream = assembly.GetManifestResourceStream("kcs_rcb_core.TONG_HOP_CHUC_NANG.Verified.md")
            If stream Is Nothing Then Return articles
            Using reader As New StreamReader(stream, Encoding.UTF8)
                Dim markdown As String = reader.ReadToEnd()
                Dim entries As MatchCollection = Regex.Matches(markdown, "(?ms)^## (?<title>[^\r\n]+)\r?\n(?<body>.*?)(?=^## |\z)")
                For Each entry As Match In entries
                    Dim article As New Article With {.Title = entry.Groups("title").Value.Trim()}
                    article.Passages.Add(New Passage With {.Body = entry.Groups("body").Value.Trim()})
                    articles.Add(article)
                Next
            End Using
        End Using
        Return articles.Where(Function(article) article.Passages.Count > 0).ToList()
    End Function


    ''' <summary>Đánh mã đoạn theo lượt để mô hình dẫn chứng đúng mục Markdown.</summary>
    Private Shared Function Find_Answer_Ex_Create_Documents(articles As List(Of Article), passages As Dictionary(Of Integer, Article)) As JArray
        Dim documents As New JArray()
        For Each article As Article In articles
            Dim sections As New JArray()
            For Each passage As Passage In article.Passages
                Dim passageId As Integer = passages.Count + 1
                passages.Add(passageId, article)
                sections.Add(New JObject From {{"Id", passageId}, {"Text", passage.Body}, {"Figures", New JArray()}})
            Next
            Dim origin As String = Verified_Markdown_Source_Name & " đã xác minh"
            documents.Add(New JObject From {{"Title", article.Title}, {"Source", origin}, {"Passages", sections}})
        Next
        Return documents
    End Function

    ''' <summary>Chỉ hiện câu trả lời dẫn chứng được mục Markdown hợp lệ.</summary>
    Private Shared Function Find_Answer_Ex_Read_Reply(result As JObject, passages As Dictionary(Of Integer, Article)) As Answer
        If result("Status")?.Type <> JTokenType.String Then Return Nothing
        Dim status As String = CStr(result("Status"))
        Dim referral As Answer = Nothing
        Select Case status
            Case "structural"
                Return New Answer With {.Show_Structural_Referral = True}
            Case "mixed"
                referral = New Answer With {.Show_Structural_Referral = True, .Needs_More_Sources = True}
            Case "answered", "clarify"
                ' Hai trạng thái này cần nội dung hợp lệ trước khi hiển thị.
            Case Else
                Return Nothing
        End Select

        If result("Answer")?.Type <> JTokenType.String Then Return referral
        Dim body As String = CStr(result("Answer")).Trim()
        Dim sourceIds As JArray = TryCast(result("PassageIds"), JArray)
        Dim figureIds As JArray = TryCast(result("FigureIds"), JArray)
        If body.Length = 0 OrElse sourceIds Is Nothing OrElse figureIds Is Nothing Then Return referral

        If status = "clarify" Then
            If sourceIds.Count <> 0 OrElse figureIds.Count <> 0 Then Return Nothing
            If Not Regex.IsMatch(body, "^[^?\r\n]+\?$") Then Return Nothing
            Return New Answer With {.Body = body}
        End If

        If sourceIds.Count = 0 Then Return referral
        Dim reply As New Answer With {.Body = body, .Show_Structural_Referral = referral IsNot Nothing}
        For Each id As JToken In sourceIds
            Dim number As Integer
            If id.Type <> JTokenType.Integer OrElse Not Integer.TryParse(id.ToString(), number) OrElse Not passages.ContainsKey(number) Then Return referral
            Dim article As Article = passages(number)
            reply.Local_Sources.Add(article.Title)
        Next
        Return reply
    End Function


End Class
