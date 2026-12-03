Option Strict On

Imports System.Threading
Imports Newtonsoft.Json.Linq

Friend NotInheritable Class ChatGptCoordinator
    Implements IChatCoordinator

    Friend ReadOnly Account As CodexAccountClient
    Private ReadOnly employees As Dictionary(Of String, ISpecialistEmployee)

    Friend Sub New(Optional provider As String = "ChatGPT", Optional model As String = "")
        Account = New CodexAccountClient(provider, model)
        employees = New Dictionary(Of String, ISpecialistEmployee) From {
            {EmployeeCatalog.DocumentAnalystId, New DocumentAnalyst(Account, EmployeeCatalog.Find(EmployeeCatalog.DocumentAnalystId))},
            {EmployeeCatalog.StandardsId, New DocumentAnalyst(Account, EmployeeCatalog.Find(EmployeeCatalog.StandardsId))},
            {EmployeeCatalog.DrawingsId, New DrawingReviewer(Account)}
        }
    End Sub

    Public Async Function Process_Message_Async(request As CoordinatorRequest,
                                                token As CancellationToken) As Task(Of CoordinatorReply) Implements IChatCoordinator.Process_Message_Async
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        Await request.Report_Progress_Async(New EmployeeProgress With {
            .EmployeeId = EmployeeCatalog.CoordinatorId,
            .Message = EmployeeCatalog.CoordinatorName & " đang kiểm tra kết nối " & Account.Provider & "."
        }).ConfigureAwait(False)
        If Not Await Account.Is_Signed_In_Async(token).ConfigureAwait(False) Then
            msg_error.Add("Chọn Đăng nhập ở góc trên bên phải và hoàn tất đăng nhập tài khoản " & Account.Provider & ".")
            Return New CoordinatorReply(request.CurrentMessage.Id, msg_error)
        End If
        Await request.Report_Progress_Async(New EmployeeProgress With {
            .EmployeeId = EmployeeCatalog.CoordinatorId,
            .Message = EmployeeCatalog.CoordinatorName & " đang phân tích yêu cầu của bạn."
        }).ConfigureAwait(False)

        Dim previous = request.History.Select(Function(message) New With {
            .role = message.Role, .text = message.Text, .attachments = ChatAttachmentStore.Read_Context(message.Attachments, request.Images),
            .illustration = message.IsExampleReply OrElse message.AgentName = ChatMessage.TestAgentName})
        Dim library = request.LibraryDocuments.ToDictionary(Function(doc) doc.Id)
        Dim standards = request.LibraryDocuments.Where(Function(doc) Not String.IsNullOrEmpty(doc.Code)).ToList()
        For Each document In request.Documents
            If library.ContainsKey(document.Id) Then Continue For
            Dim edition As New LibraryDocument With {.Id = document.Id}
            Dim fileName = IO.Path.GetFileNameWithoutExtension(document.Name).TrimStart()
            KnowledgeLibrary.Detect_Code(edition, fileName, String.Empty)
            If edition.Code.Length > 0 AndAlso fileName.StartsWith(edition.Code.Split(" "c)(0), StringComparison.OrdinalIgnoreCase) Then
                standards.Add(edition)
            End If
        Next
        Dim requested = KnowledgeLibrary.Find_Requested_Standards(request.CurrentMessage.Text, standards)
        Dim documents = request.Documents.Select(
            Function(doc)
                Dim entry As LibraryDocument = Nothing
                If Not library.TryGetValue(doc.Id, entry) Then Return JObject.FromObject(New With {
                    .id = doc.Id, .name = doc.Name, .source = "project", .format = IO.Path.GetExtension(doc.FilePath).ToLowerInvariant()})
                Return JObject.FromObject(New With {
                    .id = doc.Id, .name = doc.Name, .source = "library", .standard = entry.Code, .year = entry.Year,
                    .superseded = entry.Superseded, .needsOcr = entry.NeedsOcr, .ocr = entry.OcrLanguage.Length > 0})
            End Function)
        Dim available = EmployeeCatalog.Employees.Where(Function(employee) employee.Enabled AndAlso employees.ContainsKey(employee.Id))
        Dim catalog = available.Select(Function(employee) New With {
            .id = employee.Id, .name = employee.Name, .mission = employee.Mission, .tools = employee.Tools})
        Dim input = JObject.FromObject(New With {
            .stage = "route", .scope = request.Scope, .project = request.ProjectName, .history = previous,
            .currentMessage = request.CurrentMessage.Text, .attachments = ChatAttachmentStore.Read_Context(request.CurrentMessage.Attachments, request.Images),
            .documents = documents, .employees = catalog})
        Dim pending = Find_Pending_Clarification(request.History)
        If pending IsNot Nothing Then input("pendingClarification") = pending
        If requested IsNot Nothing Then input("requestedStandardDocumentIds") = JArray.FromObject(requested.Select(Function(doc) doc.Id))
        Dim decision = Await Account.Ask_Async(input, "route.schema.json", token, request.Images).ConfigureAwait(False)
        Dim action = CStr(decision("action"))
        Dim lookup = CStr(decision("standardLookup"))
        If String.IsNullOrEmpty(lookup) AndAlso requested IsNot Nothing Then lookup = "lookup"
        If requested Is Nothing AndAlso (lookup = "lookup" OrElse lookup = "compare") Then
            ' The delegated task can carry an edition specified in an earlier clarification.
            requested = KnowledgeLibrary.Find_Requested_Standards(CStr(decision("task")), standards)
        End If
        Dim requiresEdition = requested IsNot Nothing AndAlso lookup <> "none"
        If requiresEdition Then
            If requested.Count = 0 Then
                Return New CoordinatorReply(request.CurrentMessage.Id,
                    "Chưa tìm thấy đủ tiêu chuẩn đúng số hiệu và phiên bản được hỏi trong thư viện hoặc các PDF của cuộc trò chuyện. Hãy thêm bản PDF có số hiệu và năm trong tên tệp.",
                    EmployeeCatalog.CoordinatorName, "needs_information")
            End If
            If action = "answer" AndAlso lookup = "compare" Then
                Return New CoordinatorReply(request.CurrentMessage.Id,
                    "Chưa xác định được hồ sơ cần đối chiếu với tiêu chuẩn. Hãy chỉ rõ hồ sơ và nội dung cần kiểm tra.",
                    EmployeeCatalog.CoordinatorName, "needs_information")
            End If
            If action = "answer" Then action = "delegate"
        End If
        Dim text As String = String.Empty
        Dim completionStatus As String = "completed"
        Dim clarification As JObject = Nothing
        Select Case action
            Case "answer"
                text = CStr(decision("text"))
            Case "clarify"
                text = CStr(decision("text"))
                completionStatus = "needs_information"
                clarification = decision
            Case "delegate"
                Dim selectedIds As New HashSet(Of String)(decision("documentIds").Values(Of String)(), StringComparer.OrdinalIgnoreCase)
                If lookup = "compare" AndAlso request.Images.Any(Function(image) selectedIds.Contains(image.Id.ToString())) Then
                    Return New CoordinatorReply(request.CurrentMessage.Id,
                        "Để đối chiếu bản vẽ với điều khoản tiêu chuẩn, hãy bổ sung bản PDF có văn bản đọc được của tờ cần kiểm tra và cho biết tiêu chuẩn áp dụng.",
                        EmployeeCatalog.CoordinatorName, "needs_information")
                End If
                If requiresEdition Then
                    Process_Message_Async_Ex_Select_Standards(request, decision, requested, standards, lookup)
                End If
                If lookup = "lookup" Then
                    decision("employeeId") = EmployeeCatalog.StandardsId
                ElseIf lookup = "compare" OrElse CStr(decision("employeeId")) = EmployeeCatalog.StandardsId Then
                    decision("employeeId") = EmployeeCatalog.DocumentAnalystId
                End If
                Dim hasDwg = request.Documents.Any(Function(doc) selectedIds.Contains(doc.Id.ToString()) AndAlso
                    String.Equals(IO.Path.GetExtension(doc.FilePath), ".dwg", StringComparison.OrdinalIgnoreCase))
                If hasDwg Then decision("employeeId") = EmployeeCatalog.DrawingsId
                If CStr(decision("employeeId")) = EmployeeCatalog.DrawingsId AndAlso
                   Not request.Documents.Any(Function(doc) Not library.ContainsKey(doc.Id) AndAlso selectedIds.Contains(doc.Id.ToString())) AndAlso
                   Not request.Images.Any(Function(image) selectedIds.Contains(image.Id.ToString())) Then
                    Return New CoordinatorReply(request.CurrentMessage.Id,
                        "Hãy đính kèm bản vẽ dạng PDF hoặc ảnh rõ chữ, hoặc chỉ rõ tờ bản vẽ trong hồ sơ dự án để rà soát.",
                        EmployeeCatalog.CoordinatorName, "needs_information")
                End If
                Dim order = Process_Message_Async_Ex_Create_Order(request, decision, msg_error)
                If msg_error.Count > 0 Then Return New CoordinatorReply(request.CurrentMessage.Id, msg_error)
                Dim assignee = EmployeeCatalog.Find(order.AssigneeId)
                Await request.Report_Progress_Async(New EmployeeProgress With {
                    .EmployeeId = EmployeeCatalog.CoordinatorId, .WorkOrder = order,
                    .Message = EmployeeCatalog.CoordinatorName & " đang giao việc cho " & assignee.Name & "."
                }).ConfigureAwait(False)
                Dim result = Await employees(order.AssigneeId).Execute_Work_Async(order, request, token).ConfigureAwait(False)
                If result.WorkOrderId <> order.Id OrElse result.EmployeeId <> order.AssigneeId Then
                    msg_error.Add("Kết quả trả về chưa khớp phiếu giao việc.")
                    Return New CoordinatorReply(request.CurrentMessage.Id, msg_error)
                End If
                Await request.Report_Progress_Async(New EmployeeProgress With {
                    .EmployeeId = result.EmployeeId, .Result = result,
                    .Message = assignee.Name & " đã gửi kết quả cho " & EmployeeCatalog.CoordinatorName & "."
                }).ConfigureAwait(False)
                If result.Status = "failed" Then
                    msg_error.AddRange(result.Errors)
                    If msg_error.Count = 0 Then msg_error.Add(assignee.Name & " chưa hoàn tất công việc.")
                    Return New CoordinatorReply(request.CurrentMessage.Id, msg_error)
                End If
                If result.Status <> "completed" AndAlso result.Status <> "needs_information" Then
                    msg_error.Add("Trạng thái kết quả của nhân viên chưa hợp lệ.")
                    Return New CoordinatorReply(request.CurrentMessage.Id, msg_error)
                End If
                completionStatus = result.Status
                If requiresEdition AndAlso completionStatus = "needs_information" Then
                    text = "Chưa đủ căn cứ trong các tài liệu đã đọc để trả lời theo tiêu chuẩn được hỏi." &
                        Environment.NewLine & String.Join(Environment.NewLine, result.MissingInformation)
                    Return New CoordinatorReply(request.CurrentMessage.Id, text, EmployeeCatalog.CoordinatorName, completionStatus)
                End If
                Await request.Report_Progress_Async(New EmployeeProgress With {
                    .EmployeeId = EmployeeCatalog.CoordinatorId,
                    .Message = EmployeeCatalog.CoordinatorName & " đang tổng hợp câu trả lời."
                }).ConfigureAwait(False)
                input("stage") = "compose"
                input("analysis") = JObject.FromObject(result)
                Dim composeImages = request.Images
                If result.EmployeeId = EmployeeCatalog.DrawingsId Then composeImages = Nothing
                Dim response = Await Account.Ask_Async(input, "compose.schema.json", token, composeImages).ConfigureAwait(False)
                text = CStr(response("text"))
                If Not String.IsNullOrWhiteSpace(text) Then
                    If result.Status = "needs_information" Then
                        clarification = response
                        text = "Chưa đủ căn cứ trong các hồ sơ đã đọc." & Environment.NewLine & text
                        text &= Environment.NewLine & String.Join(Environment.NewLine, result.MissingInformation)
                    End If
                    If result.Sources.Count > 0 Then
                        text &= Environment.NewLine & Environment.NewLine & String.Join(Environment.NewLine, result.Sources.Select(Function(source) source.DisplayText))
                    End If
                End If
            Case Else
                msg_error.Add("Nhân viên Điều phối trả về quyết định chưa hợp lệ.")
        End Select
        If msg_error.Count = 0 AndAlso String.IsNullOrWhiteSpace(text) Then msg_error.Add(Account.Provider & " chưa trả về nội dung.")
        If msg_error.Count > 0 Then Return New CoordinatorReply(request.CurrentMessage.Id, msg_error)
        Dim agentName = EmployeeCatalog.CoordinatorName & " · " & Account.Provider
        If Account.Model.Length > 0 Then agentName &= " · " & Account.Model
        Dim reply As New CoordinatorReply(request.CurrentMessage.Id, text.Trim(), agentName, completionStatus)
        If clarification IsNot Nothing Then Process_Message_Async_Ex_Read_Choices(clarification, reply)
        Return reply
    End Function

    Private Shared Sub Process_Message_Async_Ex_Select_Standards(request As CoordinatorRequest, decision As JObject,
                                                                 requested As List(Of LibraryDocument),
                                                                 standards As List(Of LibraryDocument), lookup As String)
        Dim selectedIds As New HashSet(Of String)(decision("documentIds").Values(Of String)(), StringComparer.OrdinalIgnoreCase)
        Dim documentIds As New JArray()
        For Each edition In requested.GroupBy(Function(doc) New With {Key doc.Code, Key doc.Year})
            Dim selected = edition.FirstOrDefault(Function(doc) selectedIds.Contains(doc.Id.ToString()))
            If selected Is Nothing Then selected = edition.First()
            documentIds.Add(selected.Id.ToString())
        Next
        If lookup = "compare" Then
            Dim standardIds As New HashSet(Of Guid)(standards.Select(Function(doc) doc.Id))
            For Each document In request.Documents
                If Not standardIds.Contains(document.Id) AndAlso selectedIds.Contains(document.Id.ToString()) Then
                    documentIds.Add(document.Id.ToString())
                End If
            Next
        End If
        decision("documentIds") = documentIds
        If String.IsNullOrWhiteSpace(CStr(decision("task"))) Then decision("task") = request.CurrentMessage.Text
        If String.IsNullOrWhiteSpace(CStr(decision("expectedOutput"))) Then
            decision("expectedOutput") = "Trả lời kèm trang và điều khoản có căn cứ trong tiêu chuẩn được hỏi."
        End If
    End Sub

    Private Shared Sub Process_Message_Async_Ex_Read_Choices(response As JObject, reply As CoordinatorReply)
        Dim groups = TryCast(response("quickReplies"), JArray)
        If groups Is Nothing Then Return
        Dim seen As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
        For Each group In groups.OfType(Of JObject)()
            Dim label = CStr(group("label"))?.Trim()
            Dim values = TryCast(group("options"), JArray)
            If String.IsNullOrWhiteSpace(label) OrElse values Is Nothing Then Continue For
            If label.Contains(vbLf) OrElse label.Contains(vbCr) Then Continue For
            Dim labels = values.Values(Of String)().Where(Function(value) Not String.IsNullOrWhiteSpace(value))
            Dim choices = labels.Select(Function(value) value.Trim()).Where(Function(value) Not value.Contains(vbLf) AndAlso Not value.Contains(vbCr))
            Dim options = choices.Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
            If options.Length >= 2 AndAlso seen.Add(label) Then
                reply.QuickReplies.Add(New ClarificationGroup With {.Label = label, .Options = options})
            End If
        Next
    End Sub

    Private Shared Function Find_Pending_Clarification(history As IReadOnlyList(Of ChatMessage)) As JObject
        ' Replies are stored directly after their user message, even when they arrive out of order.
        For replyIndex As Integer = history.Count - 1 To 1 Step -1
            Dim reply = history(replyIndex)
            If reply.Role <> ChatMessage.AssistantRole Then Continue For
            Dim requestIndex = replyIndex - 1
            Dim source = history(requestIndex)
            If reply.IsExampleReply OrElse source.Role <> ChatMessage.UserRole OrElse
               reply.InReplyTo.GetValueOrDefault() <> source.Id Then Return Nothing
            Dim completion = source.Progress.LastOrDefault()
            If completion Is Nothing OrElse completion.State <> "needs_information" Then Return Nothing
            Return New JObject From {{"requestIndex", requestIndex}, {"questionIndex", replyIndex}}
        Next
        Return Nothing
    End Function

    Private Function Process_Message_Async_Ex_Create_Order(request As CoordinatorRequest, decision As JObject,
                                                            msg_error As List(Of String)) As EmployeeWorkOrder
        Dim order As New EmployeeWorkOrder With {
            .MessageId = request.CurrentMessage.Id, .ChatId = request.ChatId,
            .ProjectId = request.ProjectId, .ProjectName = request.ProjectName,
            .RequesterId = EmployeeCatalog.CoordinatorId, .AssigneeId = CStr(decision("employeeId")),
            .Task = CStr(decision("task")), .ExpectedOutput = CStr(decision("expectedOutput"))
        }
        If Not employees.ContainsKey(If(order.AssigneeId, "")) OrElse
           String.IsNullOrWhiteSpace(order.Task) OrElse String.IsNullOrWhiteSpace(order.ExpectedOutput) Then
            msg_error.Add("Phiếu giao việc thiếu yêu cầu hoặc nhân viên đang hoạt động.")
            Return order
        End If
        For Each item In DirectCast(decision("documentIds"), JArray)
            Dim id As Guid
            If Not Guid.TryParse(CStr(item), id) Then
                msg_error.Add("Mã tài liệu trong phiếu giao việc chưa hợp lệ.")
                Return order
            End If
            If order.AssigneeId = EmployeeCatalog.DrawingsId AndAlso request.LibraryDocuments.Any(Function(entry) entry.Id = id) Then Continue For
            If order.Documents.Any(Function(entry) entry.Id = id) Then Continue For
            Dim document = request.Documents.FirstOrDefault(Function(doc) doc.Id = id)
            If document Is Nothing AndAlso order.AssigneeId = EmployeeCatalog.DrawingsId Then
                Dim image = request.Images.FirstOrDefault(Function(attachment) attachment.Id = id)
                If image IsNot Nothing Then document = New ProjectDocument(image.Id, image.FilePath, image.Name)
            End If
            If document Is Nothing Then
                msg_error.Add("Tài liệu được yêu cầu nằm ngoài phạm vi của đoạn chat này.")
                Return order
            End If
            order.Documents.Add(document)
        Next
        If order.Documents.Count = 0 Then msg_error.Add("Phiếu giao việc chưa chọn tài liệu để đọc.")
        If order.AssigneeId = EmployeeCatalog.DrawingsId Then
            Process_Message_Async_Ex_Read_Drawing_Pages(request, order, decision, msg_error)
        End If
        Dim terms = DirectCast(decision("keywords"), JArray).Values(Of String)()
        order.Keywords = terms.Where(Function(term) Not String.IsNullOrWhiteSpace(term)).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        Return order
    End Function

    Private Shared Sub Process_Message_Async_Ex_Read_Drawing_Pages(request As CoordinatorRequest, order As EmployeeWorkOrder,
                                                                    decision As JObject, msg_error As List(Of String))
        Dim selections = TryCast(decision("drawingPages"), JArray)
        If selections Is Nothing Then
            msg_error.Add("Chưa xác định được phạm vi trang PDF cần rà soát.")
            Return
        End If
        For Each selection In selections
            Dim id As Guid
            If Not Guid.TryParse(CStr(selection("documentId")), id) OrElse
               Not order.Documents.Any(Function(doc) doc.Id = id) OrElse
               request.Images.Any(Function(image) image.Id = id) OrElse order.DrawingPages.ContainsKey(id) Then
                msg_error.Add("Phạm vi trang phải thuộc đúng một PDF trong phiếu rà soát.")
                Return
            End If
            Dim selectedDocument = order.Documents.First(Function(doc) doc.Id = id)
            If Not String.Equals(IO.Path.GetExtension(selectedDocument.FilePath), ".pdf", StringComparison.OrdinalIgnoreCase) Then
                msg_error.Add("Phạm vi số trang chỉ áp dụng cho PDF. Với DWG, hãy nêu layout hoặc cấu kiện cần đọc.")
                Return
            End If
            Dim pages As New List(Of Integer)
            For Each value In selection("pages")
                Dim page As Integer
                If Not Integer.TryParse(CStr(value), page) OrElse page < 1 OrElse pages.Contains(page) Then
                    msg_error.Add("Số trang PDF phải là số nguyên dương và mỗi trang chỉ xuất hiện một lần.")
                    Return
                End If
                pages.Add(page)
            Next
            If pages.Count = 0 Then
                msg_error.Add("Chưa chọn trang nào cho PDF cần rà soát theo trang.")
                Return
            End If
            pages.Sort()
            order.DrawingPages.Add(id, pages)
        Next
    End Sub
End Class
