Option Strict On

Imports System.Text
Imports System.Threading
Imports Newtonsoft.Json.Linq

Friend NotInheritable Class ChatGptCoordinator
    Implements IChatCoordinator

    Friend ReadOnly Account As CodexAccountClient

    Friend Sub New(Optional provider As String = "ChatGPT", Optional model As String = "")
        Account = New CodexAccountClient(provider, model)
    End Sub

    Public Async Function Process_Message_Async(request As CoordinatorRequest,
                                                token As CancellationToken) As Task(Of CoordinatorReply) Implements IChatCoordinator.Process_Message_Async
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        If Not Await Account.Is_Signed_In_Async(token).ConfigureAwait(False) Then
            msg_error.Add("Chọn Đăng nhập ở góc trên bên phải và hoàn tất đăng nhập tài khoản " & Account.Provider & ".")
            Return New CoordinatorReply(request.CurrentMessage.Id, msg_error)
        End If

        Dim previous = request.History.Select(Function(message) New With {
            .role = message.Role, .text = message.Text, .illustration = message.IsExampleReply OrElse message.AgentName = ChatMessage.TestAgentName})
        Dim documents = request.Documents.Select(Function(doc) New With {.id = doc.Id, .name = doc.Name})
        Dim input = JObject.FromObject(New With {
            .stage = "route", .scope = request.Scope, .project = request.ProjectName, .history = previous,
            .currentMessage = request.CurrentMessage.Text, .documents = documents})
        Dim decision As JObject = Await Account.Ask_Async(input, "route.schema.json", token).ConfigureAwait(False)
        Dim text As String = String.Empty
        Select Case CStr(decision("action"))
            Case "answer", "clarify"
                text = CStr(decision("text"))
            Case "delegate"
                text = Await Process_Message_Async_Ex_Read_Documents(request, input, decision, msg_error, token).ConfigureAwait(False)
            Case Else
                msg_error.Add("Agent trả về một quyết định ngoài ba hướng xử lý của ứng dụng.")
        End Select
        If msg_error.Count = 0 AndAlso String.IsNullOrWhiteSpace(text) Then msg_error.Add(Account.Provider & " chưa trả về nội dung.")
        If msg_error.Count > 0 Then Return New CoordinatorReply(request.CurrentMessage.Id, msg_error)
        Dim agentName = "Agent điều phối · " & Account.Provider
        If Account.Model.Length > 0 Then agentName &= " · " & Account.Model
        Return New CoordinatorReply(request.CurrentMessage.Id, text.Trim(), agentName)
    End Function

    Private Async Function Process_Message_Async_Ex_Read_Documents(request As CoordinatorRequest, input As JObject, decision As JObject,
                                                                   msg_error As List(Of String), token As CancellationToken) As Task(Of String)
        Dim selected As New List(Of ProjectDocument)
        Dim ids As JArray = TryCast(decision("documentIds"), JArray)
        If request.Scope <> "project" OrElse ids Is Nothing OrElse ids.Count = 0 Then
            Return "Hãy chọn dự án và thêm PDF trong mục Hồ sơ dự án để mình tra tài liệu bạn cần."
        End If
        For Each item In ids
            Dim id As Guid
            If Not Guid.TryParse(CStr(item), id) Then
                msg_error.Add("Agent trả về mã tài liệu không hợp lệ.")
                Return String.Empty
            End If
            Dim doc As ProjectDocument = request.Documents.FirstOrDefault(Function(candidate) candidate.Id = id)
            If doc Is Nothing Then
                msg_error.Add("Tài liệu được yêu cầu nằm ngoài danh mục của dự án này.")
                Return String.Empty
            End If
            If Not selected.Contains(doc) Then selected.Add(doc)
        Next
        Dim keywords = DirectCast(decision("keywords"), JArray).Values(Of String)()
        Dim terms = keywords.Where(Function(term) Not String.IsNullOrWhiteSpace(term)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
        Dim passages = Await Task.Run(Function() ProjectDocumentReader.Read_Passages(selected, terms, msg_error, token), token).ConfigureAwait(False)
        If msg_error.Count > 0 Then Return String.Empty

        Dim excerpts = passages.Select(Function(passage, index) New With {
            .source = index + 1, .document = passage.Document.Name, .page = passage.Page, .text = passage.Text})
        input("stage") = "synthesize"
        input("passages") = JArray.FromObject(excerpts)
        Dim result = Await Account.Ask_Async(input, "evidence.schema.json", token).ConfigureAwait(False)
        Return Format_Cited_Answer(result, passages, selected, msg_error)
    End Function

    Private Shared Function Format_Cited_Answer(result As JObject, passages As List(Of DocumentPassage),
                                                selected As List(Of ProjectDocument), msg_error As List(Of String)) As String
        Dim cited As New HashSet(Of Guid)
        Dim lines As New List(Of String)
        For Each citation In DirectCast(result("citations"), JArray)
            Dim sourceNumber As Integer
            If Not Integer.TryParse(CStr(citation("source")), sourceNumber) OrElse sourceNumber < 1 OrElse sourceNumber > passages.Count Then
                msg_error.Add("Chưa xác minh được mã nguồn của trích dẫn.")
                Return String.Empty
            End If
            Dim source = passages(sourceNumber - 1)
            Dim quote As String = ProjectDocumentReader.Normalize_Text(CStr(citation("quote")))
            If quote.Length = 0 OrElse Not source.Text.Contains(quote) Then
                msg_error.Add("Trích dẫn của agent chưa khớp với văn bản trên trang PDF.")
                Return String.Empty
            End If
            cited.Add(source.Document.Id)
            lines.Add(source.Document.Name & " · Trang " & source.Page.ToString() & " — «" & quote & "»")
        Next
        Dim sufficient As Boolean = CBool(result("sufficient"))
        If sufficient AndAlso selected.Any(Function(doc) Not cited.Contains(doc.Id)) Then
            msg_error.Add("Agent chưa dẫn đủ nguồn để kết luận cho các hồ sơ đã chọn.")
            Return String.Empty
        End If
        Dim text As String = CStr(result("text"))
        If String.IsNullOrWhiteSpace(text) Then
            msg_error.Add("Agent chưa trả về nội dung phân tích.")
            Return String.Empty
        End If
        Dim answer As New StringBuilder()
        If Not sufficient Then answer.AppendLine("Chưa đủ căn cứ trong các đoạn hồ sơ đã đọc.")
        answer.Append(text.Trim())
        If lines.Count > 0 Then answer.Append(Environment.NewLine & Environment.NewLine & String.Join(Environment.NewLine, lines))
        Return answer.ToString()
    End Function
End Class
