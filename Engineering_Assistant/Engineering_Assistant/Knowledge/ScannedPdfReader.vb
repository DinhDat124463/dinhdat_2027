Option Strict On

Imports System.Text
Imports System.Threading
Imports Windows.Data.Pdf
Imports Windows.Foundation
Imports Windows.Graphics.Imaging
Imports Windows.Media.Ocr
Imports Windows.Storage
Imports Windows.Storage.Streams

''' <summary>
''' Reads scanned PDFs (pages that are only images) with the OCR engine built into Windows 10/11.
''' Pages are rendered by Windows' own PDF renderer, so no extra library is needed.
''' Vietnamese needs the Windows "Vietnamese" OCR language feature; without it English OCR is used and
''' diacritics are lost, which the library reports so the file can be read again later.
''' Runs synchronously: call it from a background thread.
''' </summary>
Friend NotInheritable Class ScannedPdfReader
    ' Page width in pixels for OCR: about 260 dpi on A4, enough for small table text and within OCR limits.
    Private Const RenderWidth As UInteger = 2200

    ''' <summary>Best OCR language installed: Vietnamese if present, else the first available, else Nothing.</summary>
    Friend Shared Function Best_Language() As String
        Try
            Dim tags = OcrEngine.AvailableRecognizerLanguages.Select(Function(language) language.LanguageTag).ToList()
            Dim vietnamese = tags.FirstOrDefault(Function(tag) Is_Vietnamese(tag))
            Return If(vietnamese, tags.FirstOrDefault())
        Catch ex As Exception
            ' OCR is not available on this Windows edition.
            Return Nothing
        End Try
    End Function

    Friend Shared Function Is_Vietnamese(languageTag As String) As Boolean
        Return Not String.IsNullOrEmpty(languageTag) AndAlso languageTag.StartsWith("vi", StringComparison.OrdinalIgnoreCase)
    End Function

    ''' <summary>Renders complete sheets, preserving their aspect ratio and one-based PDF page number.</summary>
    Friend Shared Sub Render_Drawing_Pages(filePath As String, folder As String,
                                           onPage As Action(Of Integer, ChatAttachment), token As CancellationToken,
                                           Optional selectedPages As IReadOnlyCollection(Of Integer) = Nothing)
        Dim file = Wait_For(StorageFile.GetFileFromPathAsync(filePath), token)
        Dim pdf = Wait_For(PdfDocument.LoadFromFileAsync(file), token)
        Dim pageCount = CInt(pdf.PageCount)
        Dim pages As IEnumerable(Of Integer) = Enumerable.Range(1, pageCount)
        If selectedPages IsNot Nothing AndAlso selectedPages.Count > 0 Then
            Dim requested = selectedPages.Distinct().OrderBy(Function(number) number).ToArray()
            For Each number In requested
                If number < 1 OrElse number > pageCount Then
                    Dim message = "Trang " & number.ToString() & " nằm ngoài phạm vi của " &
                        IO.Path.GetFileName(filePath) & " (" & pageCount.ToString() & " trang)."
                    Throw New ArgumentOutOfRangeException(NameOf(selectedPages), message)
                End If
            Next
            pages = requested
        End If
        IO.Directory.CreateDirectory(folder)
        For Each pageNumber In pages
            token.ThrowIfCancellationRequested()
            Using page = pdf.GetPage(CUInt(pageNumber - 1))
                Dim bytes = Render_Drawing_Pages_Ex_Encode_Page(page, token)
                Dim id = Guid.NewGuid()
                Dim storedName = id.ToString("N") & ".jpg"
                Dim path = IO.Path.Combine(folder, storedName)
                IO.File.WriteAllBytes(path, bytes)
                Dim name = IO.Path.GetFileNameWithoutExtension(filePath) & " - trang " & pageNumber.ToString() & ".jpg"
                Dim attachment As New ChatAttachment(id, name, storedName, "image/jpeg", bytes.LongLength) With {.FilePath = path}
                onPage(pageNumber, attachment)
            End Using
        Next
    End Sub

    Private Shared Function Render_Drawing_Pages_Ex_Encode_Page(page As PdfPage, token As CancellationToken) As Byte()
        Dim longEdge As UInteger = 3000
        Do
            Dim options As New PdfPageRenderOptions With {.BitmapEncoderId = BitmapEncoder.JpegEncoderId}
            If page.Size.Width >= page.Size.Height Then
                options.DestinationWidth = longEdge
            Else
                options.DestinationHeight = longEdge
            End If
            Using stream As New InMemoryRandomAccessStream()
                Wait_For(page.RenderToStreamAsync(stream, options), token)
                If stream.Size = 0 Then Throw New IO.InvalidDataException("Trang PDF chưa kết xuất được ảnh.")
                If stream.Size <= CULng(ChatAttachmentStore.MaximumImageBytes) Then
                    Using reader As New DataReader(stream.GetInputStreamAt(0))
                        Dim size = CUInt(stream.Size)
                        If Wait_For(reader.LoadAsync(size), token) <> size Then Throw New IO.EndOfStreamException()
                        Dim bytes(CInt(size) - 1) As Byte
                        reader.ReadBytes(bytes)
                        Return bytes
                    End Using
                End If
            End Using
            longEdge = longEdge * 3UI \ 4UI
        Loop
    End Function

    ''' <summary>Recognizes every page and passes (page number, page count, text with one line per OCR line) to onPage.</summary>
    Friend Shared Sub Read_Pages(filePath As String, languageTag As String,
                                 onPage As Action(Of Integer, Integer, String), token As CancellationToken)
        Dim engine = OcrEngine.TryCreateFromLanguage(New Windows.Globalization.Language(languageTag))
        If engine Is Nothing Then Throw New InvalidOperationException("Windows chưa có bộ OCR cho ngôn ngữ " & languageTag & ".")
        Dim file = Wait_For(StorageFile.GetFileFromPathAsync(filePath), token)
        Dim pdf = Wait_For(PdfDocument.LoadFromFileAsync(file), token)
        Dim pageCount = CInt(pdf.PageCount)
        For index = 0 To pageCount - 1
            token.ThrowIfCancellationRequested()
            Using page As PdfPage = pdf.GetPage(CUInt(index))
                Using stream As New InMemoryRandomAccessStream()
                    Dim options As New PdfPageRenderOptions With {.DestinationWidth = RenderWidth}
                    Wait_For(page.RenderToStreamAsync(stream, options), token)
                    Dim decoder = Wait_For(BitmapDecoder.CreateAsync(stream), token)
                    Using bitmap As SoftwareBitmap = Wait_For(decoder.GetSoftwareBitmapAsync(), token)
                        Dim result As OcrResult = Wait_For(engine.RecognizeAsync(bitmap), token)
                        Dim lines As IReadOnlyList(Of OcrLine) = result.Lines
                        Dim text As New StringBuilder()
                        For Each line As OcrLine In lines
                            text.AppendLine(line.Text)
                        Next
                        onPage(index + 1, pageCount, text.ToString())
                    End Using
                End Using
            End Using
        Next
    End Sub

    Private Shared Function Wait_For(Of T)(operation As IAsyncOperation(Of T), token As CancellationToken) As T
        Using done As New ManualResetEventSlim()
            operation.Completed = Sub(info, status) done.Set()
            Wait_For_Completion(done, operation, token)
            Return operation.GetResults()
        End Using
    End Function

    Private Shared Sub Wait_For(action As IAsyncAction, token As CancellationToken)
        Using done As New ManualResetEventSlim()
            action.Completed = Sub(info, status) done.Set()
            Wait_For_Completion(done, action, token)
            action.GetResults()
        End Using
    End Sub

    Private Shared Sub Wait_For_Completion(done As ManualResetEventSlim, operation As IAsyncInfo, token As CancellationToken)
        Try
            done.Wait(token)
        Catch ex As OperationCanceledException
            operation.Cancel()
            ' Leave the completion event alive until the native callback has run.
            done.Wait()
            Throw
        End Try
        If operation.Status = AsyncStatus.Error Then Throw New InvalidOperationException("Windows OCR lỗi: " & operation.ErrorCode.Message, operation.ErrorCode)
    End Sub
End Class
