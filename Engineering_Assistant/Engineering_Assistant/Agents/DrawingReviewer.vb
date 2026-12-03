Option Strict On

Imports System.IO
Imports System.Threading
Imports Newtonsoft.Json.Linq

Friend NotInheritable Class DrawingReviewer
    Implements ISpecialistEmployee

    Private ReadOnly account As CodexAccountClient

    Friend Sub New(account As CodexAccountClient)
        Me.account = account
    End Sub

    Public Async Function Execute_Work_Async(order As EmployeeWorkOrder, request As CoordinatorRequest,
                                             token As CancellationToken) As Task(Of EmployeeWorkResult) Implements ISpecialistEmployee.Execute_Work_Async
        Dim result As New EmployeeWorkResult With {
            .WorkOrderId = order.Id, .EmployeeId = EmployeeCatalog.DrawingsId, .Status = "failed"
        }
        Dim msg_error = result.Errors
        msg_error.Clear()
        If order.AssigneeId <> EmployeeCatalog.DrawingsId OrElse order.RequesterId <> EmployeeCatalog.CoordinatorId OrElse
           Not order.ProjectId.Equals(request.ProjectId) OrElse order.ChatId <> request.ChatId OrElse order.MessageId <> request.CurrentMessage.Id Then
            msg_error.Add("Phiếu rà soát bản vẽ chưa khớp với yêu cầu hiện tại.")
            Return result
        End If

        Dim folder = Path.Combine(Path.GetTempPath(), "cea-drawing-" & Guid.NewGuid().ToString("N"))
        Dim pages As New List(Of (Document As ProjectDocument, Page As Integer, Image As ChatAttachment))
        Dim summaries As New List(Of String)
        Try
            Directory.CreateDirectory(folder)
            For Each reference In order.Documents
                token.ThrowIfCancellationRequested()
                Dim image = request.Images.FirstOrDefault(Function(item) item.Id = reference.Id)
                If image IsNot Nothing Then
                    Dim attachment As New ProjectDocument(image.Id, image.FilePath, image.Name)
                    pages.Add((attachment, 0, image))
                    Continue For
                End If
                Dim document = request.Documents.FirstOrDefault(Function(item) item.Id = reference.Id)
                If document Is Nothing OrElse request.LibraryDocuments.Any(Function(item) item.Id = reference.Id) Then
                    msg_error.Add("Phiếu rà soát có tệp nằm ngoài hồ sơ bản vẽ của chat.")
                    Return result
                End If
                If String.Equals(Path.GetExtension(document.FilePath), ".dwg", StringComparison.OrdinalIgnoreCase) Then
                    Await Execute_Work_Async_Ex_Read_Dwg(document, order, request, folder, summaries, result, token).ConfigureAwait(False)
                    If msg_error.Count > 0 Then Return result
                    Continue For
                End If
                If Not File.Exists(document.FilePath) OrElse Not String.Equals(Path.GetExtension(document.FilePath), ".pdf", StringComparison.OrdinalIgnoreCase) Then
                    result.MissingInformation.Add("Cần bản DWG, PDF hoặc ảnh mở được của «" & document.Name & "».")
                    Continue For
                End If
                Await request.Report_Progress_Async(New EmployeeProgress With {
                    .EmployeeId = EmployeeCatalog.DrawingsId, .Message = "Đang đọc các tờ trong «" & document.Name & "»."
                }).ConfigureAwait(False)
                Dim selectedPages As List(Of Integer) = Nothing
                order.DrawingPages.TryGetValue(document.Id, selectedPages)
                Try
                    Await Task.Run(Sub()
                                       ScannedPdfReader.Render_Drawing_Pages(document.FilePath, folder,
                                           Sub(page, raster) pages.Add((document, page, raster)), token, selectedPages)
                                   End Sub, token).ConfigureAwait(False)
                Catch ex As ArgumentOutOfRangeException
                    result.MissingInformation.Add("«" & document.Name & "»: " & ex.Message)
                End Try
            Next
            If pages.Count = 0 AndAlso summaries.Count = 0 AndAlso result.MissingInformation.Count = 0 Then
                result.MissingInformation.Add("Hãy gửi bản vẽ DWG, PDF hoặc ảnh, kèm nội dung cần rà soát.")
            End If

            For start As Integer = 0 To pages.Count - 1 Step ChatAttachmentStore.MaximumPerMessage
                token.ThrowIfCancellationRequested()
                Dim count = Math.Min(pages.Count - start, ChatAttachmentStore.MaximumPerMessage)
                Dim batch = pages.GetRange(start, count)
                Await request.Report_Progress_Async(New EmployeeProgress With {
                    .EmployeeId = EmployeeCatalog.DrawingsId,
                    .Message = "Đang rà soát hình " & (start + 1).ToString() & "–" & (start + count).ToString() & "/" & pages.Count.ToString() & "."
                }).ConfigureAwait(False)
                Dim sources = batch.Select(Function(item, index) New With {
                    .source = index + 1, .document = item.Document.Name, .page = item.Page, .imageIndex = index + 1})
                Dim input = JObject.FromObject(New With {
                    .stage = "review_drawings", .task = order.Task, .expectedOutput = order.ExpectedOutput,
                    .question = request.CurrentMessage.Text, .sources = sources})
                Dim images = batch.Select(Function(item) item.Image).ToList()
                Dim review = Await account.Ask_Async(input, "drawing-review.schema.json", token, images).ConfigureAwait(False)
                Dim observations = DirectCast(review("observations"), JArray)
                For Each observation In observations
                    Dim source As Integer
                    Dim location = CStr(observation("location"))
                    Dim detail = CStr(observation("observation"))
                    If Not Integer.TryParse(CStr(observation("source")), source) OrElse source < 1 OrElse source > batch.Count OrElse
                       String.IsNullOrWhiteSpace(location) OrElse String.IsNullOrWhiteSpace(detail) Then
                        msg_error.Add("Chưa xác định được tờ bản vẽ hoặc vị trí của nhận xét.")
                        Return result
                    End If
                    Dim item = batch(source - 1)
                    result.Sources.Add(New EmployeeEvidence With {
                        .DocumentId = item.Document.Id, .DocumentName = item.Document.Name, .Page = item.Page,
                        .DrawingLocation = location.Trim(), .Quote = detail.Trim()})
                Next
                Dim missing = review("missingInformation").Values(Of String)().Where(Function(value) Not String.IsNullOrWhiteSpace(value)).ToList()
                If missing.Count = 0 AndAlso (Not CBool(review("sufficient")) OrElse observations.Count = 0) Then
                    missing.Add("Cần ảnh rõ hơn hoặc chi tiết liên quan để đối chiếu «" & batch(0).Document.Name & "».")
                End If
                result.MissingInformation.AddRange(missing)
                summaries.Add(CStr(review("summary")))
            Next
            result.Summary = String.Join(Environment.NewLine, summaries)
            If result.MissingInformation.Count > 0 Then
                result.Status = "needs_information"
            Else
                result.Status = "completed"
            End If
        Catch ex As Exception When Not TypeOf ex Is OperationCanceledException
            msg_error.Add("Chưa hoàn tất rà soát bản vẽ. " & ex.Message)
        Finally
            If Directory.Exists(folder) Then Directory.Delete(folder, recursive:=True)
        End Try
        Return result
    End Function

    Private Async Function Execute_Work_Async_Ex_Read_Dwg(document As ProjectDocument, order As EmployeeWorkOrder,
                                                          request As CoordinatorRequest, folder As String,
                                                          summaries As List(Of String), result As EmployeeWorkResult,
                                                          token As CancellationToken) As Task
        Await request.Report_Progress_Async(New EmployeeProgress With {
            .EmployeeId = EmployeeCatalog.DrawingsId, .Message = "Đang đọc đối tượng DWG trong «" & document.Name & "»."
        }).ConfigureAwait(False)
        Dim drawing = Await DwgDocumentReader.Read_Async(document, folder, token).ConfigureAwait(False)
        Dim records = DirectCast(drawing("entities"), JArray).OfType(Of JObject)().
            Where(Function(entity) Not String.IsNullOrWhiteSpace(CStr(entity("text")))).ToList()
        Dim keywords = KnowledgeLibrary.Tokenize(order.Task & " " & String.Join(" ", order.Keywords)).Distinct().ToList()
        Dim ranked = records.OrderByDescending(
            Function(entity) KnowledgeLibrary.Tokenize(CStr(entity("text"))).Intersect(keywords).Count()).ToList()
        Dim selected = ranked.Take(160).ToList()
        If selected.Count > 0 Then
            Dim excerpts = selected.Select(Function(entity, index) New With {
                .source = index + 1, .entity = entity})
            Dim input = JObject.FromObject(New With {
                .stage = "review_dwg", .task = order.Task, .document = document.Name,
                .units = drawing("units"), .limitations = drawing("limitations"), .totalTextEntities = records.Count, .selectedTextEntities = selected.Count,
                .passages = excerpts})
            Dim review = Await account.Ask_Async(input, "evidence.schema.json", token).ConfigureAwait(False)
            If CBool(review("sufficient")) AndAlso DirectCast(review("citations"), JArray).Count = 0 Then
                result.Errors.Add("Nhận xét về DWG chưa kèm đối tượng làm căn cứ.")
                Return
            End If
            For Each citation In DirectCast(review("citations"), JArray)
                Dim source As Integer
                Dim quote = CStr(citation("quote"))
                If Not Integer.TryParse(CStr(citation("source")), source) OrElse source < 1 OrElse source > selected.Count OrElse String.IsNullOrWhiteSpace(quote) Then
                    result.Errors.Add("Chưa xác định được đối tượng DWG làm căn cứ.")
                    Return
                End If
                Dim entity = selected(source - 1)
                If Not CStr(entity("text")).Contains(quote) Then
                    result.Errors.Add("Trích dẫn chưa khớp nội dung đối tượng DWG.")
                    Return
                End If
                Dim location = CStr(entity("layout")) & " · Handle " & CStr(entity("handle")) & " · Layer " & CStr(entity("layer"))
                result.Sources.Add(New EmployeeEvidence With {
                    .DocumentId = document.Id, .DocumentName = document.Name, .DrawingLocation = location, .Quote = quote})
            Next
            summaries.Add(CStr(review("text")))
            result.MissingInformation.AddRange(review("missingInformation").Values(Of String)())
            If Not CBool(review("sufficient")) AndAlso result.MissingInformation.Count = 0 Then
                result.MissingInformation.Add("Cần xác định rõ cấu kiện hoặc vùng cần đọc trong «" & document.Name & "».")
            End If
            If selected.Count < records.Count Then
                summaries.Add("Đã tra " & selected.Count.ToString() & "/" & records.Count.ToString() & " đối tượng có chữ theo nội dung yêu cầu trong «" & document.Name & "».")
            End If
        End If
        If selected.Count = 0 Then
            result.MissingInformation.Add("Chưa tìm được chữ hoặc kích thước trong «" & document.Name & "». Cần ảnh hoặc PDF của vùng muốn rà soát.")
        End If
    End Function
End Class
