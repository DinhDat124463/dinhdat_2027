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
            {EmployeeCatalog.DocumentAnalystId, New DocumentAnalyst(Account)}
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
        Dim documents = request.Documents.Select(
            Function(doc)
                Dim entry As LibraryDocument = Nothing
                If Not library.TryGetValue(doc.Id, entry) Then Return JObject.FromObject(New With {.id = doc.Id, .name = doc.Name, .source = "project"})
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
        Dim decision = Await Account.Ask_Async(input, "route.schema.json", token, request.Images).ConfigureAwait(False)
        Dim text As String = String.Empty
        Dim completionStatus As String = "completed"
        Select Case CStr(decision("action"))
            Case "answer"
                text = CStr(decision("text"))
            Case "clarify"
                text = CStr(decision("text"))
                completionStatus = "needs_information"
            Case "delegate"
                Dim order = Process_Message_Async_Ex_Create_Order(request, decision, msg_error)
                If msg_error.Count > 0 Then Return New CoordinatorReply(request.CurrentMessage.Id, msg_error)
                Await request.Report_Progress_Async(New EmployeeProgress With {
                    .EmployeeId = EmployeeCatalog.CoordinatorId, .WorkOrder = order,
                    .Message = EmployeeCatalog.CoordinatorName & " đang giao việc cho " & EmployeeCatalog.DocumentAnalystName & "."
                }).ConfigureAwait(False)
                Dim result = Await employees(order.AssigneeId).Execute_Work_Async(order, request, token).ConfigureAwait(False)
                If result.WorkOrderId <> order.Id OrElse result.EmployeeId <> order.AssigneeId Then
                    msg_error.Add("Kết quả trả về chưa khớp phiếu giao việc.")
                    Return New CoordinatorReply(request.CurrentMessage.Id, msg_error)
                End If
                Await request.Report_Progress_Async(New EmployeeProgress With {
                    .EmployeeId = result.EmployeeId, .Result = result,
                    .Message = EmployeeCatalog.DocumentAnalystName & " đã gửi kết quả cho " & EmployeeCatalog.CoordinatorName & "."
                }).ConfigureAwait(False)
                If result.Status = "failed" Then
                    msg_error.AddRange(result.Errors)
                    If msg_error.Count = 0 Then msg_error.Add("Nhân viên Phân tích hồ sơ chưa hoàn tất công việc.")
                    Return New CoordinatorReply(request.CurrentMessage.Id, msg_error)
                End If
                If result.Status <> "completed" AndAlso result.Status <> "needs_information" Then
                    msg_error.Add("Trạng thái kết quả của nhân viên chưa hợp lệ.")
                    Return New CoordinatorReply(request.CurrentMessage.Id, msg_error)
                End If
                completionStatus = result.Status
                Await request.Report_Progress_Async(New EmployeeProgress With {
                    .EmployeeId = EmployeeCatalog.CoordinatorId,
                    .Message = EmployeeCatalog.CoordinatorName & " đang tổng hợp câu trả lời."
                }).ConfigureAwait(False)
                input("stage") = "compose"
                input("analysis") = JObject.FromObject(result)
                Dim response = Await Account.Ask_Async(input, "compose.schema.json", token, request.Images).ConfigureAwait(False)
                text = CStr(response("text"))
                If Not String.IsNullOrWhiteSpace(text) Then
                    If result.Status = "needs_information" Then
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
        Return New CoordinatorReply(request.CurrentMessage.Id, text.Trim(), agentName, completionStatus)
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
            Dim document = request.Documents.FirstOrDefault(Function(doc) doc.Id = id)
            If document Is Nothing Then
                msg_error.Add("Tài liệu được yêu cầu nằm ngoài phạm vi của đoạn chat này.")
                Return order
            End If
            If Not order.Documents.Contains(document) Then order.Documents.Add(document)
        Next
        If order.Documents.Count = 0 Then msg_error.Add("Phiếu giao việc chưa chọn tài liệu để đọc.")
        Dim terms = DirectCast(decision("keywords"), JArray).Values(Of String)()
        order.Keywords = terms.Where(Function(term) Not String.IsNullOrWhiteSpace(term)).Distinct(StringComparer.OrdinalIgnoreCase).ToList()
        Return order
    End Function
End Class
