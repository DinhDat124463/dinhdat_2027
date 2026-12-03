Option Strict On

Imports System.Globalization
Imports System.IO
Imports System.Security.Cryptography
Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading
Imports Newtonsoft.Json
Imports UglyToad.PdfPig
Imports UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor

''' <summary>One passage of a library document: a clause, or part of one, on a single page.</summary>
Public NotInheritable Class LibraryChunk
    Public Property Page As Integer
    Public Property Clause As String = String.Empty
    Public Property Text As String = String.Empty
End Class

''' <summary>A standard, template or reference file in the company knowledge library, with its indexed text.</summary>
Public NotInheritable Class LibraryDocument
    Public Property Id As Guid
    Public Property RelativePath As String = String.Empty
    Public Property Length As Long
    Public Property LastWriteUtc As DateTime
    ''' <summary>Standard number without year, e.g. "TCVN 2737". Empty for other documents.</summary>
    Public Property Code As String = String.Empty
    Public Property Year As Integer
    Public Property PageCount As Integer
    Public Property Chunks As New List(Of LibraryChunk)
    Public Property ReadError As String = String.Empty
    ''' <summary>OCR language used for a scanned PDF ("vi", "en-US"…); empty when the PDF had a text layer.</summary>
    Public Property OcrLanguage As String = String.Empty

    ''' <summary>Set after loading: a newer edition of the same standard is in the library.</summary>
    <JsonIgnore> Public Property Superseded As Boolean
    <JsonIgnore> Public Property FullPath As String = String.Empty

    <JsonIgnore> Public ReadOnly Property NeedsOcr As Boolean
        Get
            Return ReadError.Length = 0 AndAlso PageCount > 0 AndAlso Chunks.Count = 0
        End Get
    End Property

    <JsonIgnore> Public ReadOnly Property Title As String
        Get
            Dim name = Path.GetFileNameWithoutExtension(RelativePath)
            If Code.Length = 0 Then Return name
            Dim edition = Code & If(Year > 0, ":" & Year.ToString(CultureInfo.InvariantCulture), String.Empty)
            Return edition & " · " & name
        End Get
    End Property
End Class

Public NotInheritable Class LibraryHit
    Public ReadOnly Property Document As LibraryDocument
    Public ReadOnly Property Chunk As LibraryChunk
    Public ReadOnly Property Score As Double

    Friend Sub New(document As LibraryDocument, chunk As LibraryChunk, score As Double)
        Me.Document = document
        Me.Chunk = chunk
        Me.Score = score
    End Sub
End Class

Friend NotInheritable Class LibraryIndexFile
    Public Property FormatVersion As Integer
    Public Property Documents As New List(Of LibraryDocument)
End Class

''' <summary>
''' Company knowledge library: a folder of standards (TCVN…), templates and references, indexed on this
''' machine so each question sends only the few relevant passages to ChatGPT or Claude.
''' The index is saved as <c>.cea-index.json</c> inside the folder so colleagues sharing it reuse the work;
''' when the folder is read-only it is kept under the app's local data folder instead.
''' </summary>
Public NotInheritable Class KnowledgeLibrary
    Friend Const IndexFileName As String = ".cea-index.json"
    Private Const FormatVersion As Integer = 4
    Private Const ChunkLength As Integer = 1400
    Private Shared ReadOnly SupportedExtensions As String() = {".pdf", ".txt", ".md"}
    Private Shared ReadOnly CodePattern As New Regex(
        "\b(TCVN|TCXDVN|TCXD|QCVN|TCCS)\s*(\d{2,5}(?:-\d{1,2}(?!\d))?)(?!\d)(?:\s*[:_\-/\s]\s*(?:năm\s+)?((?:19|20)\d{2})(?!\d))?",
        RegexOptions.IgnoreCase Or RegexOptions.CultureInvariant)
    ' Clause headings such as "3.1.18 Tình huống tính toán" or "6.2 Tải trọng gió".
    Private Shared ReadOnly ClausePattern As New Regex("^\s*(\d{1,2}(?:\.\d{1,3}){1,4})\.?\s+\S", RegexOptions.CultureInvariant)
    Private Shared ReadOnly TokenPattern As New Regex("[\p{L}\p{N}]+(?:[.,]\d+)*", RegexOptions.CultureInvariant)

    Private ReadOnly localDataFolder As String
    Private ReadOnly preferencePath As String
    Private snapshot As LibrarySnapshot = LibrarySnapshot.Empty
    Private ReadOnly refreshGate As New SemaphoreSlim(1, 1)

    Friend Sub New(localDataFolder As String)
        Me.localDataFolder = localDataFolder
        preferencePath = Path.Combine(localDataFolder, "library-folder.txt")
    End Sub

    Friend ReadOnly Property Folder As String
        Get
            Return snapshot.Folder
        End Get
    End Property

    Friend ReadOnly Property Documents As IReadOnlyList(Of LibraryDocument)
        Get
            Return snapshot.Documents
        End Get
    End Property

    ''' <summary>Folder chosen earlier on this Windows account, or Nothing.</summary>
    Friend Function Read_Saved_Folder() As String
        Try
            Dim saved = File.ReadAllText(preferencePath, New UTF8Encoding(False)).Trim()
            If saved.Length > 0 AndAlso Directory.Exists(saved) Then Return saved
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
        End Try
        Return Nothing
    End Function

    Friend Sub Save_Folder(folder As String)
        Directory.CreateDirectory(localDataFolder)
        File.WriteAllText(preferencePath, folder, New UTF8Encoding(False))
    End Sub

    ''' <summary>
    ''' Indexes the folder: re-reads only files that are new or changed since the saved index, then marks
    ''' older editions of the same standard as superseded. Safe to call from a background thread.
    ''' </summary>
    Friend Async Function Refresh_Async(folder As String, progress As IProgress(Of String), token As CancellationToken) As Task
        Await refreshGate.WaitAsync(token).ConfigureAwait(False)
        Try
            Dim built = Await Task.Run(Function() Build_Snapshot(folder, progress, token), token).ConfigureAwait(False)
            Volatile.Write(snapshot, built)
        Finally
            refreshGate.Release()
        End Try
    End Function

    ''' <summary>Best passages for a question. Superseded editions rank lower but stay searchable.</summary>
    Friend Function Search(query As String, Optional documentIds As IEnumerable(Of Guid) = Nothing,
                           Optional limit As Integer = 8) As List(Of LibraryHit)
        Return Volatile.Read(snapshot).Search(query, documentIds, limit, matchStandards:=True)
    End Function

    ''' <summary>Ranks passages within a document already selected for a validated work order.</summary>
    Friend Function Search_Document_Passages(query As String, documentId As Guid, limit As Integer) As List(Of LibraryHit)
        Return Volatile.Read(snapshot).Search(query, {documentId}, limit, matchStandards:=False)
    End Function

    Private Function Build_Snapshot(folder As String, progress As IProgress(Of String), token As CancellationToken) As LibrarySnapshot
        folder = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar)
        Dim indexPath = Path.Combine(folder, IndexFileName)
        Dim fallbackPath = Path.Combine(localDataFolder, "library-index", Hash_Text(folder.ToLowerInvariant()) & ".json")
        Dim previous = Read_Index(indexPath)
        If previous.Count = 0 Then previous = Read_Index(fallbackPath)

        Dim files = Directory.EnumerateFiles(folder, "*.*", SearchOption.AllDirectories).
            Where(Function(file) SupportedExtensions.Contains(Path.GetExtension(file).ToLowerInvariant())).
            OrderBy(Function(file) file, StringComparer.OrdinalIgnoreCase).ToList()
        Dim ocrLanguage = ScannedPdfReader.Best_Language()
        Dim documents As New List(Of LibraryDocument)
        Dim changed As Boolean = previous.Count <> files.Count
        For index = 0 To files.Count - 1
            token.ThrowIfCancellationRequested()
            Dim info As New FileInfo(files(index))
            Dim relative = info.FullName.Substring(folder.Length).TrimStart(Path.DirectorySeparatorChar)
            Dim known As LibraryDocument = Nothing
            If previous.TryGetValue(relative, known) AndAlso known.Length = info.Length AndAlso known.LastWriteUtc = info.LastWriteTimeUtc AndAlso
               Not Needs_New_Ocr(known, ocrLanguage) Then
                known.FullPath = info.FullName
                documents.Add(known)
                Continue For
            End If
            changed = True
            progress?.Report("Đang đọc " & (index + 1).ToString() & "/" & files.Count.ToString() & ": " & info.Name)
            documents.Add(Read_Document(info, relative, ocrLanguage, progress, token))
        Next
        Mark_Superseded(documents)
        If changed Then Save_Index(documents, indexPath, fallbackPath)
        Return New LibrarySnapshot(folder, documents)
    End Function

    ''' <summary>
    ''' A scanned PDF is read again when OCR became possible, or when Vietnamese OCR was installed after
    ''' it had been read with another language (which loses the diacritics).
    ''' </summary>
    Private Shared Function Needs_New_Ocr(known As LibraryDocument, ocrLanguage As String) As Boolean
        If ocrLanguage Is Nothing Then Return False
        If known.OcrLanguage.Length > 0 AndAlso known.ReadError.Length > 0 Then Return True
        If String.Equals(known.OcrLanguage, ocrLanguage, StringComparison.OrdinalIgnoreCase) Then Return False
        If known.NeedsOcr Then Return True
        Return known.OcrLanguage.Length > 0 AndAlso ScannedPdfReader.Is_Vietnamese(ocrLanguage)
    End Function

    Private Shared Function Read_Document(info As FileInfo, relative As String, ocrLanguage As String,
                                          progress As IProgress(Of String), token As CancellationToken) As LibraryDocument
        Dim document As New LibraryDocument With {
            .Id = Library_Id(relative),
            .RelativePath = relative, .Length = info.Length, .LastWriteUtc = info.LastWriteTimeUtc, .FullPath = info.FullName}
        Dim firstPages As New StringBuilder()
        Dim clause As String = String.Empty
        Try
            If info.Extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase) Then
                Using pdf As PdfDocument = PdfDocument.Open(info.FullName)
                    document.PageCount = pdf.NumberOfPages
                    Dim corruptPages As Integer = 0
                    Dim containsPageImages As Boolean = False
                    Dim shortPageTexts As New Dictionary(Of String, Integer)(StringComparer.Ordinal)
                    For Each page In pdf.GetPages()
                        token.ThrowIfCancellationRequested()
                        Dim text = ContentOrderTextExtractor.GetText(page)
                        If page.NumberOfImages > 0 Then containsPageImages = True
                        If Read_Document_Ex_Is_Corrupt_Text(text) Then
                            corruptPages += 1
                            clause = String.Empty
                            Continue For
                        End If
                        If text.Length > 0 AndAlso text.Length <= 400 Then
                            Dim pageText = ProjectDocumentReader.Normalize_Text(text)
                            If pageText.Length > 0 Then
                                Dim occurrences As Integer
                                shortPageTexts.TryGetValue(pageText, occurrences)
                                shortPageTexts(pageText) = occurrences + 1
                            End If
                        End If
                        If page.Number <= 2 Then firstPages.AppendLine(text)
                        clause = Add_Chunks(document, page.Number, text, clause)
                    Next
                    ' Some scans expose only the same short watermark on every body page.
                    Dim watermarkOnly = containsPageImages AndAlso shortPageTexts.Values.Any(
                        Function(count) count >= 3 AndAlso count >= pdf.NumberOfPages * 0.9)
                    If watermarkOnly OrElse corruptPages > pdf.NumberOfPages \ 2 Then
                        document.Chunks.Clear()
                    End If
                End Using
                If document.Chunks.Count = 0 AndAlso document.PageCount > 0 AndAlso ocrLanguage IsNot Nothing Then
                    ' Scanned standard: no text layer, so recognize the page images with Windows OCR.
                    document.OcrLanguage = ocrLanguage
                    clause = String.Empty
                    ScannedPdfReader.Read_Pages(info.FullName, ocrLanguage,
                        Sub(page, total, text)
                            progress?.Report("OCR trang " & page.ToString() & "/" & total.ToString() & ": " & info.Name)
                            If page <= 2 Then firstPages.AppendLine(text)
                            clause = Add_Chunks(document, page, text, clause)
                        End Sub, token)
                End If
            Else
                Dim text = File.ReadAllText(info.FullName, Encoding.UTF8)
                document.PageCount = 1
                firstPages.Append(text, 0, Math.Min(text.Length, 4000))
                Add_Chunks(document, 1, text, clause)
            End If
        Catch ex As Exception When Not TypeOf ex Is OperationCanceledException
            document.ReadError = ex.Message
        End Try
        Detect_Code(document, Path.GetFileNameWithoutExtension(relative), firstPages.ToString())
        Return document
    End Function

    Private Shared Function Read_Document_Ex_Is_Corrupt_Text(text As String) As Boolean
        ' An unmapped PDF font can yield control codes in place of letters. A few symbols inside
        ' formulas are normal. Reject only pages where invalid glyphs dominate the extracted text.
        Dim visibleCount As Integer = 0
        Dim invalidCount As Integer = 0
        For Each character In text
            If Char.IsWhiteSpace(character) Then Continue For
            visibleCount += 1
            If Char.IsControl(character) OrElse character = ChrW(&HFFFD) Then invalidCount += 1
        Next
        Return invalidCount >= 4 AndAlso invalidCount * 3 >= visibleCount
    End Function

    ''' <summary>Splits a page at clause headings, then into pieces of about ChunkLength characters.</summary>
    Private Shared Function Add_Chunks(document As LibraryDocument, page As Integer, text As String, clause As String) As String
        Dim current As New StringBuilder()
        Dim flush = Sub()
                        Dim body = ProjectDocumentReader.Normalize_Text(current.ToString())
                        current.Clear()
                        While body.Length > 0
                            Dim finish = Math.Min(ChunkLength, body.Length)
                            If finish < body.Length Then
                                Dim space = body.LastIndexOf(" "c, finish - 1, finish)
                                If space > ChunkLength \ 2 Then finish = space + 1
                            End If
                            If Char.IsHighSurrogate(body(finish - 1)) Then finish -= 1
                            document.Chunks.Add(New LibraryChunk With {.Page = page, .Clause = clause, .Text = body.Substring(0, finish).Trim()})
                            body = body.Substring(finish).Trim()
                        End While
                    End Sub
        For Each line In text.Replace(vbCr, "").Split(ControlChars.Lf)
            Dim heading = ClausePattern.Match(line)
            ' Table-of-contents lines ("4.2.5 Mức và hệ số …… 49") are not where the clause starts.
            If heading.Success AndAlso Not line.Contains("....") AndAlso Not line.Contains("…") Then
                flush()
                clause = heading.Groups(1).Value
            End If
            current.AppendLine(line)
        Next
        flush()
        Return clause
    End Function

    Friend Shared Sub Detect_Code(document As LibraryDocument, fileName As String, firstPages As String)
        ' Only the file name says which standard a file IS; its pages also cite many other standards.
        Dim match = CodePattern.Match(fileName)
        If Not match.Success Then Return
        document.Code = match.Groups(1).Value.ToUpperInvariant() & " " & match.Groups(2).Value
        If match.Groups(3).Success Then
            document.Year = Integer.Parse(match.Groups(3).Value, CultureInfo.InvariantCulture)
        Else
            ' The file name often omits the year; the cover page usually states "TCVN 9386-1:2025".
            Dim edition = CodePattern.Matches(firstPages).Cast(Of Match)().
                FirstOrDefault(Function(item) item.Groups(2).Value = match.Groups(2).Value AndAlso item.Groups(3).Success)
            If edition IsNot Nothing Then document.Year = Integer.Parse(edition.Groups(3).Value, CultureInfo.InvariantCulture)
        End If
    End Sub

    ''' <summary>Nothing means unrestricted. An empty list means at least one named edition is unavailable.</summary>
    Friend Shared Function Find_Requested_Standards(query As String, documents As IEnumerable(Of LibraryDocument)) As List(Of LibraryDocument)
        Dim references = CodePattern.Matches(If(query, String.Empty))
        If references.Count = 0 Then Return Nothing

        Dim selected As New List(Of LibraryDocument)
        For Each reference As Match In references
            Dim code = reference.Groups(1).Value.ToUpperInvariant() & " " & reference.Groups(2).Value
            Dim matches = documents.Where(Function(doc) doc.Code = code OrElse doc.Code.StartsWith(code & "-", StringComparison.OrdinalIgnoreCase)).ToList()
            If reference.Groups(3).Success Then
                Dim year = Integer.Parse(reference.Groups(3).Value, CultureInfo.InvariantCulture)
                matches = matches.Where(Function(doc) doc.Year = year).ToList()
            Else
                Dim editions = matches.GroupBy(Function(doc) doc.Code)
                matches = New List(Of LibraryDocument)
                For Each group In editions
                    Dim latest = group.Max(Function(doc) doc.Year)
                    matches.AddRange(group.Where(Function(doc) doc.Year = latest))
                Next
            End If
            If matches.Count = 0 Then Return New List(Of LibraryDocument)
            selected.AddRange(matches)
        Next
        Return selected.Distinct().ToList()
    End Function

    Private Shared Sub Mark_Superseded(documents As List(Of LibraryDocument))
        For Each edition In documents.Where(Function(doc) doc.Code.Length > 0).GroupBy(Function(doc) doc.Code)
            Dim latest = edition.Max(Function(doc) doc.Year)
            For Each document In edition
                document.Superseded = document.Year > 0 AndAlso document.Year < latest
            Next
        Next
    End Sub

    Private Shared Function Read_Index(indexPath As String) As Dictionary(Of String, LibraryDocument)
        Dim result As New Dictionary(Of String, LibraryDocument)(StringComparer.OrdinalIgnoreCase)
        Try
            If Not File.Exists(indexPath) Then Return result
            Dim saved = JsonConvert.DeserializeObject(Of LibraryIndexFile)(File.ReadAllText(indexPath, Encoding.UTF8))
            If saved Is Nothing OrElse saved.FormatVersion <> FormatVersion Then Return result
            For Each document In saved.Documents
                result(document.RelativePath) = document
            Next
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is JsonException
            ' A damaged or unreadable index is rebuilt from the files.
        End Try
        Return result
    End Function

    Private Shared Sub Save_Index(documents As List(Of LibraryDocument), indexPath As String, fallbackPath As String)
        Dim json = JsonConvert.SerializeObject(New LibraryIndexFile With {.FormatVersion = FormatVersion, .Documents = documents})
        Try
            ' Unhide first: overwriting a hidden file with File.WriteAllText fails.
            If File.Exists(indexPath) Then File.SetAttributes(indexPath, FileAttributes.Normal)
            File.WriteAllText(indexPath, json, New UTF8Encoding(False))
            File.SetAttributes(indexPath, FileAttributes.Hidden)
            Return
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            ' Read-only shared folder: keep the index for this machine only.
        End Try
        Directory.CreateDirectory(Path.GetDirectoryName(fallbackPath))
        File.WriteAllText(fallbackPath, json, New UTF8Encoding(False))
    End Sub

    Private Shared Function Library_Id(relative As String) As Guid
        Using md5Hash = MD5.Create()
            Return New Guid(md5Hash.ComputeHash(Encoding.UTF8.GetBytes("library:" & relative.ToLowerInvariant())))
        End Using
    End Function

    Private Shared Function Hash_Text(value As String) As String
        Using sha = SHA1.Create()
            Return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(value))).Replace("-", "").Substring(0, 16)
        End Using
    End Function

    ''' <summary>Lower-case, accent-free search terms so "tai trong" also finds "tải trọng".</summary>
    Friend Shared Function Tokenize(text As String) As List(Of String)
        Dim folded As New StringBuilder(text.Length)
        For Each ch In text.ToLowerInvariant().Normalize(NormalizationForm.FormD)
            If CharUnicodeInfo.GetUnicodeCategory(ch) = UnicodeCategory.NonSpacingMark Then Continue For
            folded.Append(If(ch = "đ"c, "d"c, ch))
        Next
        Return TokenPattern.Matches(folded.ToString()).Cast(Of Match)().Select(Function(match) match.Value.TrimEnd("."c, ","c)).ToList()
    End Function

    ''' <summary>Immutable search state for one indexing pass (BM25 over word and word-pair terms).</summary>
    Private NotInheritable Class LibrarySnapshot
        Friend Shared ReadOnly Empty As New LibrarySnapshot(Nothing, New List(Of LibraryDocument))
        Private Const K1 As Double = 1.2
        Private Const B As Double = 0.75

        Friend ReadOnly Folder As String
        Friend ReadOnly Documents As IReadOnlyList(Of LibraryDocument)
        Private ReadOnly entries As New List(Of (Document As LibraryDocument, Chunk As LibraryChunk, Terms As Dictionary(Of String, Integer), Length As Integer))
        Private ReadOnly documentFrequency As New Dictionary(Of String, Integer)
        Private ReadOnly averageLength As Double

        Friend Sub New(folder As String, documents As List(Of LibraryDocument))
            Me.Folder = folder
            Me.Documents = documents.AsReadOnly()
            For Each document In documents
                For Each chunk In document.Chunks
                    Dim terms = Count_Terms(Tokenize(chunk.Clause & " " & chunk.Text))
                    Dim length = terms.Values.Sum()
                    entries.Add((document, chunk, terms, length))
                    For Each term In terms.Keys
                        Dim count As Integer
                        documentFrequency.TryGetValue(term, count)
                        documentFrequency(term) = count + 1
                    Next
                Next
            Next
            If entries.Count > 0 Then averageLength = entries.Average(Function(entry) entry.Length)
        End Sub

        Private Shared Function Count_Terms(tokens As List(Of String)) As Dictionary(Of String, Integer)
            Dim terms As New Dictionary(Of String, Integer)
            For index = 0 To tokens.Count - 1
                Add_Term(terms, tokens(index))
                If index + 1 < tokens.Count Then Add_Term(terms, tokens(index) & "_" & tokens(index + 1))
            Next
            Return terms
        End Function

        Private Shared Sub Add_Term(terms As Dictionary(Of String, Integer), term As String)
            Dim count As Integer
            terms.TryGetValue(term, count)
            terms(term) = count + 1
        End Sub

        Friend Function Search(query As String, documentIds As IEnumerable(Of Guid), limit As Integer, matchStandards As Boolean) As List(Of LibraryHit)
            Dim queryTerms = Count_Terms(Tokenize(If(query, String.Empty))).Keys.Where(Function(term) documentFrequency.ContainsKey(term)).ToList()
            If queryTerms.Count = 0 Then Return New List(Of LibraryHit)
            Dim allowed = If(documentIds Is Nothing, Nothing, New HashSet(Of Guid)(documentIds))
            Dim requested As List(Of LibraryDocument) = Nothing
            If matchStandards Then requested = Find_Requested_Standards(query, Documents)
            If requested IsNot Nothing Then
                Dim requestedIds = requested.Select(Function(doc) doc.Id)
                If allowed Is Nothing Then
                    allowed = New HashSet(Of Guid)(requestedIds)
                Else
                    allowed.IntersectWith(requestedIds)
                End If
                If allowed.Count = 0 Then Return New List(Of LibraryHit)
            End If
            Dim mentioned = Tokenize(query).ToList()
            Dim hits As New List(Of LibraryHit)
            For Each entry In entries
                If allowed IsNot Nothing AndAlso Not allowed.Contains(entry.Document.Id) Then Continue For
                Dim score As Double = 0
                For Each term In queryTerms
                    Dim frequency As Integer
                    If Not entry.Terms.TryGetValue(term, frequency) Then Continue For
                    Dim df = documentFrequency(term)
                    Dim idf = Math.Log(1 + (entries.Count - df + 0.5) / (df + 0.5))
                    Dim weight = If(term.Contains("_"), 1.6, 1.0)
                    score += weight * idf * frequency * (K1 + 1) / (frequency + K1 * (1 - B + B * entry.Length / Math.Max(1, averageLength)))
                Next
                If score <= 0 Then Continue For
                ' A bare number is a ranking hint; only a named standard restricts the candidates.
                If requested Is Nothing AndAlso entry.Document.Code.Length > 0 Then
                    Dim number = entry.Document.Code.Split(" "c)(1).Split("-"c)(0)
                    If mentioned.Contains(number) Then score *= 1.8
                End If
                If entry.Chunk.Clause.Length > 0 AndAlso mentioned.Contains(entry.Chunk.Clause) Then score *= 1.5
                If requested Is Nothing AndAlso entry.Document.Superseded Then score *= 0.6
                If entry.Chunk.Text.Contains("......") Then score *= 0.3
                hits.Add(New LibraryHit(entry.Document, entry.Chunk, score))
            Next
            Return hits.OrderByDescending(Function(hit) hit.Score).Take(limit).ToList()
        End Function
    End Class
End Class
