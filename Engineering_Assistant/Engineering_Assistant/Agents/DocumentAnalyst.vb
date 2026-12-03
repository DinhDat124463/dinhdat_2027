Option Strict On

Imports System.Threading
Imports Newtonsoft.Json.Linq

Friend NotInheritable Class DocumentAnalyst
    Implements ISpecialistEmployee

    Private ReadOnly account As CodexAccountClient
    Private ReadOnly employee As EmployeeDefinition

    Friend Sub New(account As CodexAccountClient, employee As EmployeeDefinition)
        Me.account = account
        Me.employee = employee
    End Sub

    Public Async Function Execute_Work_Async(order As EmployeeWorkOrder, request As CoordinatorRequest,
                                             token As CancellationToken) As Task(Of EmployeeWorkResult) Implements ISpecialistEmployee.Execute_Work_Async
        Dim result As New EmployeeWorkResult With {
            .WorkOrderId = order.Id, .EmployeeId = employee.Id, .Status = "failed"
        }
        Dim msg_error As List(Of String) = result.Errors
        msg_error.Clear()
        Dim selected = Execute_Work_Async_Ex_Validate_Order(order, request, msg_error)
        If msg_error.Count > 0 Then Return result

        Dim passages As New List(Of DocumentPassage)
        Dim library = request.LibraryDocuments.ToDictionary(Function(doc) doc.Id)
        For Each document In selected
            token.ThrowIfCancellationRequested()
            Dim entry As LibraryDocument = Nothing
            If library.TryGetValue(document.Id, entry) Then
                ' Library documents are already indexed: search them instead of reading every page.
                Execute_Work_Async_Ex_Search_Library(order, request, entry, document, passages, result)
                Continue For
            End If
            Await request.Report_Progress_Async(New EmployeeProgress With {
                .EmployeeId = employee.Id,
                .Message = employee.Name & " đang đọc «" & document.Name & "»."
            }).ConfigureAwait(False)
            Dim readErrors As New List(Of String)
            Dim found = Await Task.Run(
                Function() ProjectDocumentReader.Read_Passages({document}, order.Keywords.ToArray(), readErrors, token, result.MissingInformation),
                token).ConfigureAwait(False)
            passages.AddRange(found)
            msg_error.AddRange(readErrors)
        Next
        If msg_error.Count > 0 Then
            result.Summary = "Có hồ sơ chưa đọc được."
            Return result
        End If
        If result.MissingInformation.Count > 0 Then
            result.Status = "needs_information"
            result.Summary = "Cần bổ sung văn bản đọc được cho các hồ sơ đã giao."
            Return result
        End If

        Await request.Report_Progress_Async(New EmployeeProgress With {
            .EmployeeId = employee.Id,
            .Message = employee.Name & " đang phân tích nội dung và kiểm tra nguồn trích dẫn."
        }).ConfigureAwait(False)
        Dim excerpts = passages.Select(Function(passage, index) New With {
            .source = index + 1, .document = passage.Document.Name, .page = passage.Page, .clause = passage.Clause,
            .ocr = library.ContainsKey(passage.Document.Id) AndAlso library(passage.Document.Id).OcrLanguage.Length > 0, .text = passage.Text})
        Dim input = JObject.FromObject(New With {
            .stage = "analyze_documents", .employee = employee.Name, .task = order.Task, .expectedOutput = order.ExpectedOutput,
            .project = order.ProjectName, .passages = excerpts})
        Try
            Dim analysis = Await account.Ask_Async(input, "evidence.schema.json", token).ConfigureAwait(False)
            Execute_Work_Async_Ex_Validate_Evidence(analysis, passages, selected, result)
        Catch ex As Exception When Not TypeOf ex Is OperationCanceledException
            msg_error.Add("Chưa hoàn tất phân tích hồ sơ. " & ex.Message)
        End Try
        Return result
    End Function

    Private Shared Sub Execute_Work_Async_Ex_Search_Library(order As EmployeeWorkOrder, request As CoordinatorRequest,
                                                            entry As LibraryDocument, document As ProjectDocument,
                                                            passages As List(Of DocumentPassage), result As EmployeeWorkResult)
        If entry.NeedsOcr Then
            result.MissingInformation.Add("«" & document.Name & "» là bản scan chưa có lớp văn bản. Cần bản PDF có văn bản hoặc đã OCR.")
            Return
        End If
        Dim query = request.CurrentMessage.Text & " " & order.Task & " " & String.Join(" ", order.Keywords)
        Dim hits = request.Library.Search_Document_Passages(query, entry.Id, limit:=6)
        If hits.Count = 0 Then
            result.MissingInformation.Add("Chưa tìm thấy đoạn văn làm căn cứ trong «" & document.Name & "».")
            Return
        End If
        For Each hit In hits
            passages.Add(New DocumentPassage(document, hit.Chunk.Page, hit.Chunk.Text, hit.Chunk.Clause))
        Next
    End Sub

    Private Function Execute_Work_Async_Ex_Validate_Order(order As EmployeeWorkOrder, request As CoordinatorRequest,
                                                                msg_error As List(Of String)) As List(Of ProjectDocument)
        Dim selected As New List(Of ProjectDocument)
        If order.AssigneeId <> employee.Id OrElse order.RequesterId <> EmployeeCatalog.CoordinatorId OrElse
           Not order.ProjectId.Equals(request.ProjectId) OrElse
           order.ChatId <> request.ChatId OrElse order.MessageId <> request.CurrentMessage.Id OrElse
           String.IsNullOrWhiteSpace(order.Task) OrElse String.IsNullOrWhiteSpace(order.ExpectedOutput) OrElse order.Documents.Count = 0 Then
            msg_error.Add("Phiếu giao việc chưa khớp yêu cầu, dự án hoặc nhân viên phụ trách.")
            Return selected
        End If
        For Each reference In order.Documents
            Dim document = request.Documents.FirstOrDefault(Function(doc) doc.Id = reference.Id)
            If document Is Nothing Then
                msg_error.Add("Hồ sơ trong phiếu giao việc nằm ngoài phạm vi của đoạn chat.")
                Return selected
            End If
            If Not selected.Contains(document) Then selected.Add(document)
        Next
        Return selected
    End Function

    Private Sub Execute_Work_Async_Ex_Validate_Evidence(analysis As JObject, passages As List(Of DocumentPassage),
                                                              selected As List(Of ProjectDocument), result As EmployeeWorkResult)
        Dim msg_error As List(Of String) = result.Errors
        msg_error.Clear()
        Dim cited As New HashSet(Of Guid)
        Dim sources As New List(Of EmployeeEvidence)
        For Each citation In DirectCast(analysis("citations"), JArray)
            Dim sourceNumber As Integer
            If Not Integer.TryParse(CStr(citation("source")), sourceNumber) OrElse sourceNumber < 1 OrElse sourceNumber > passages.Count Then
                msg_error.Add("Chưa xác minh được mã nguồn của trích dẫn.")
                Return
            End If
            Dim source = passages(sourceNumber - 1)
            Dim rawQuote = CStr(citation("quote"))
            If String.IsNullOrWhiteSpace(rawQuote) Then
                msg_error.Add(employee.Name & " chưa cung cấp đoạn trích.")
                Return
            End If
            Dim quote = ProjectDocumentReader.Normalize_Text(rawQuote)
            If Not source.Text.Contains(quote) Then
                msg_error.Add("Trích dẫn chưa khớp văn bản trên trang PDF.")
                Return
            End If
            cited.Add(source.Document.Id)
            sources.Add(New EmployeeEvidence With {
                .DocumentId = source.Document.Id, .DocumentName = source.Document.Name, .Page = source.Page, .Clause = source.Clause, .Quote = quote
            })
        Next
        Dim sufficient = CBool(analysis("sufficient"))
        If sufficient AndAlso selected.Any(Function(doc) Not cited.Contains(doc.Id)) Then
            msg_error.Add("Chưa dẫn đủ nguồn cho các hồ sơ được giao.")
            Return
        End If
        Dim summary = CStr(analysis("text"))
        If String.IsNullOrWhiteSpace(summary) Then
            msg_error.Add(employee.Name & " chưa trả nội dung phân tích.")
            Return
        End If
        result.Summary = summary.Trim()
        result.Sources = sources
        If sufficient Then
            result.Status = "completed"
        Else
            result.Status = "needs_information"
            result.MissingInformation = DirectCast(analysis("missingInformation"), JArray).Values(Of String)().
                Where(Function(item) Not String.IsNullOrWhiteSpace(item)).ToList()
            If result.MissingInformation.Count = 0 Then result.MissingInformation.Add("Cần bổ sung hồ sơ chứa dữ kiện được hỏi.")
        End If
    End Sub
End Class
