Option Strict On

Imports System.IO
Imports System.Text
Imports Newtonsoft.Json.Linq

Friend NotInheritable Class ChatAttachmentStore
    Friend Const MaximumPerMessage As Integer = 10
    Friend Const MaximumFileBytes As Long = 20L * 1024 * 1024
    Friend Const MaximumImageBytes As Long = 4L * 1024 * 1024
    Friend Const SupportedExtensions As String = "pdf,dwg,png,jpg,jpeg,bmp,txt,md,csv"

    Friend Shared Function Import_File(source As String, folder As String, msg_error As List(Of String)) As ChatAttachment
        msg_error.Clear()
        Try
            Dim extension = Path.GetExtension(source).ToLowerInvariant()
            If Not SupportedExtensions.Split(","c).Contains(extension.TrimStart("."c)) Then
                msg_error.Add("Chưa hỗ trợ tệp «" & Path.GetFileName(source) & "». Hãy chọn PDF, DWG, PNG, JPG, BMP, TXT, MD hoặc CSV.")
                Return Nothing
            End If
            Dim size = New FileInfo(source).Length
            If size = 0 OrElse size > MaximumFileBytes Then
                msg_error.Add("Tệp «" & Path.GetFileName(source) & "» phải có nội dung và không quá 20 MB.")
                Return Nothing
            End If
            If {".png", ".jpg", ".jpeg", ".bmp"}.Contains(extension) Then
                Using stream = File.OpenRead(source)
                    Dim decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnDemand)
                    Return Import_Image(decoder.Frames(0), Path.GetFileName(source), folder, msg_error)
                End Using
            End If
            Dim contentType = "text/plain"
            If extension = ".pdf" Then contentType = "application/pdf"
            If extension = ".dwg" Then contentType = "image/vnd.dwg"
            Dim id = Guid.NewGuid()
            Dim storedName = id.ToString("N") & extension
            Dim destination = Path.Combine(folder, "attachments", storedName)
            Directory.CreateDirectory(Path.GetDirectoryName(destination))
            File.Copy(source, destination, overwrite:=False)
            Return New ChatAttachment(id, Path.GetFileName(source), storedName, contentType, size) With {.FilePath = destination}
        Catch ex As Exception
            msg_error.Add("Không thể đính kèm tệp «" & Path.GetFileName(source) & "». " & ex.Message)
            Return Nothing
        End Try
    End Function

    Friend Shared Function Import_Image(bitmap As BitmapSource, name As String, folder As String,
                                        msg_error As List(Of String)) As ChatAttachment
        msg_error.Clear()
        Try
            If bitmap Is Nothing Then
                msg_error.Add("Không đọc được ảnh trong bộ nhớ tạm.")
                Return Nothing
            End If
            If CLng(bitmap.PixelWidth) * bitmap.PixelHeight > 40000000 OrElse bitmap.PixelWidth > 8000 OrElse bitmap.PixelHeight > 8000 Then
                msg_error.Add("Ảnh quá lớn. Hãy cắt vùng cần trao đổi; mỗi cạnh tối đa 8000 pixel và tổng tối đa 40 triệu pixel.")
                Return Nothing
            End If
            Dim encoder As New PngBitmapEncoder()
            encoder.Frames.Add(BitmapFrame.Create(bitmap))
            Using buffer As New MemoryStream()
                encoder.Save(buffer)
                If buffer.Length > MaximumImageBytes Then
                    msg_error.Add("Ảnh sau khi lưu PNG vượt 4 MB. Hãy cắt vùng cần trao đổi hoặc giảm kích thước ảnh.")
                    Return Nothing
                End If
                Dim id = Guid.NewGuid()
                Dim storedName = id.ToString("N") & ".png"
                Dim destination = Path.Combine(folder, "attachments", storedName)
                Directory.CreateDirectory(Path.GetDirectoryName(destination))
                Using output = New FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None)
                    buffer.Position = 0
                    buffer.CopyTo(output)
                End Using
                Return New ChatAttachment(id, name, storedName, "image/png", buffer.Length) With {.FilePath = destination}
            End Using
        Catch ex As Exception
            msg_error.Add("Không thể lưu ảnh đính kèm. " & ex.Message)
            Return Nothing
        End Try
    End Function

    Friend Shared Function Enumerate_Attachments(archive As ChatArchive) As IEnumerable(Of ChatAttachment)
        Dim spaces = {archive.Personal}.Concat(archive.Projects)
        Dim chats = spaces.SelectMany(Function(space) space.Chats.Concat({space.PendingChat}))
        Return chats.SelectMany(Function(chat) chat.DraftAttachments.Concat(chat.Messages.SelectMany(Function(message) message.Attachments)))
    End Function

    Friend Shared Function Resolve_Paths(archive As ChatArchive, folder As String, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        For Each attachment In Enumerate_Attachments(archive)
            If attachment Is Nothing OrElse attachment.Id = Guid.Empty OrElse String.IsNullOrWhiteSpace(attachment.Name) OrElse
               String.IsNullOrWhiteSpace(attachment.StoredFileName) OrElse
               Not System.Text.RegularExpressions.Regex.IsMatch(attachment.StoredFileName, "\A[a-f0-9]{32}\.(pdf|dwg|png|jpg|jpeg|bmp|txt|md|csv)\z") Then
                msg_error.Add("Thông tin tệp đính kèm trong lịch sử chưa hợp lệ.")
                Return False
            End If
            attachment.FilePath = Path.Combine(folder, "attachments", attachment.StoredFileName)
        Next
        Return True
    End Function

    Friend Shared Sub Copy_Attachments(archive As ChatArchive, destinationFolder As String)
        For Each attachment In Enumerate_Attachments(archive).GroupBy(Function(item) item.StoredFileName).Select(Function(group) group.First())
            Dim destination = Path.Combine(destinationFolder, "attachments", attachment.StoredFileName)
            Directory.CreateDirectory(Path.GetDirectoryName(destination))
            If File.Exists(destination) Then
                ' A prior copy may have stopped before history.json was written.
                If Not File.ReadAllBytes(destination).SequenceEqual(File.ReadAllBytes(attachment.FilePath)) Then
                    Throw New IOException("Đã có tệp đính kèm khác tại " & destination)
                End If
            Else
                File.Copy(attachment.FilePath, destination, overwrite:=False)
            End If
        Next
    End Sub

    Friend Shared Function Read_Context(attachments As IEnumerable(Of ChatAttachment), images As List(Of ChatAttachment)) As JArray
        Dim result As New JArray()
        For Each attachment In attachments
            Dim entry = JObject.FromObject(New With {.id = attachment.Id, .name = attachment.Name, .contentType = attachment.ContentType})
            Try
                If Not File.Exists(attachment.FilePath) Then Throw New FileNotFoundException()
                If attachment.IsImage Then
                    Dim index = images.FindIndex(Function(image) image.Id = attachment.Id)
                    If index >= 0 Then
                        entry("imageNumber") = index + 1
                    Else
                        entry("unavailable") = "Ảnh cũ không được gửi lại vì mỗi lượt chỉ kèm tối đa 10 ảnh gần nhất. Yêu cầu người dùng đính kèm lại nếu cần xem ảnh này."
                    End If
                ElseIf attachment.ContentType = "text/plain" Then
                    Using reader As New StreamReader(attachment.FilePath, New UTF8Encoding(False, True), detectEncodingFromByteOrderMarks:=True)
                        Dim buffer(24000) As Char
                        Dim count = reader.ReadBlock(buffer, 0, buffer.Length)
                        entry("text") = New String(buffer, 0, Math.Min(count, 24000))
                        entry("truncated") = count > 24000
                    End Using
                ElseIf attachment.ContentType = "image/vnd.dwg" Then
                    entry("reading") = "Giao mã tài liệu này cho Nhân viên Rà soát bản vẽ để đọc DWG."
                Else
                    entry("reading") = "Dùng mã tài liệu này khi giao đọc hồ sơ hoặc rà soát bản vẽ PDF."
                End If
            Catch ex As Exception
                entry("unavailable") = "Không đọc được tệp này. Hãy yêu cầu đính kèm lại tệp còn mở được."
            End Try
            result.Add(entry)
        Next
        Return result
    End Function
End Class
