Option Strict On

Imports System.Text
Imports System.Text.RegularExpressions
Imports System.Threading
Imports UglyToad.PdfPig
Imports UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor

Friend NotInheritable Class DocumentPassage
    Public ReadOnly Document As ProjectDocument
    Public ReadOnly Page As Integer
    Public ReadOnly Text As String
    ''' <summary>Clause number of a library passage, e.g. "6.2.3"; empty for project PDFs.</summary>
    Public ReadOnly Clause As String

    Friend Sub New(document As ProjectDocument, page As Integer, text As String, Optional clause As String = "")
        Me.Clause = If(clause, "")
        Me.Document = document
        Me.Page = page
        Me.Text = text
    End Sub
End Class

Friend NotInheritable Class ProjectDocumentReader
    Friend Shared Function Read_Passages(documents As IEnumerable(Of ProjectDocument), terms As String(),
                                         msg_error As List(Of String), token As CancellationToken,
                                         Optional missingInformation As List(Of String) = Nothing) As List(Of DocumentPassage)
        msg_error.Clear()
        Dim found As New List(Of DocumentPassage)
        For Each document As ProjectDocument In documents
            token.ThrowIfCancellationRequested()
            Try
                Dim best As New List(Of (Score As Integer, Passage As DocumentPassage))
                Using pdf As PdfDocument = PdfDocument.Open(document.FilePath)
                    For Each page In pdf.GetPages()
                        token.ThrowIfCancellationRequested()
                        Dim text As String = Normalize_Text(ContentOrderTextExtractor.GetText(page))
                        Dim start As Integer = 0
                        While start < text.Length
                            Dim finish As Integer = Math.Min(start + 1600, text.Length)
                            If finish < text.Length Then
                                Dim space As Integer = text.LastIndexOf(" "c, finish - 1, finish - start)
                                If space > start Then finish = space + 1
                                If Char.IsHighSurrogate(text(finish - 1)) Then finish -= 1
                            End If
                            Dim excerpt As String = text.Substring(start, finish - start).Trim()
                            Dim score As Integer = terms.Count(Function(term) excerpt.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
                            best.Add((score, New DocumentPassage(document, page.Number, excerpt)))
                            best = best.OrderByDescending(Function(entry) entry.Score).Take(3).ToList()
                            start = finish
                        End While
                    Next
                End Using
                If best.Count = 0 Then
                    Dim missing = "PDF «" & document.Name & "» chưa có lớp văn bản đọc được. Hãy dùng bản PDF có văn bản hoặc đã OCR."
                    If missingInformation Is Nothing Then
                        msg_error.Add(missing)
                    Else
                        missingInformation.Add(missing)
                    End If
                End If
                found.AddRange(best.Select(Function(entry) entry.Passage))
            Catch ex As Exception When Not TypeOf ex Is OperationCanceledException
                msg_error.Add("Không đọc được PDF «" & document.Name & "». Kiểm tra lại tệp gốc và quyền mở tệp.")
            End Try
        Next
        Return found
    End Function

    Friend Shared Function Normalize_Text(value As String) As String
        Return Regex.Replace(value.Normalize(NormalizationForm.FormC), "\s+", " ").Trim()
    End Function
End Class
