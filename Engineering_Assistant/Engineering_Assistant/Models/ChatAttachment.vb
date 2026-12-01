Option Strict On

Imports Newtonsoft.Json

Public NotInheritable Class ChatAttachment
    Public ReadOnly Property Id As Guid
    Public ReadOnly Property Name As String
    Public ReadOnly Property StoredFileName As String
    Public ReadOnly Property ContentType As String
    Public ReadOnly Property Size As Long

    <JsonIgnore>
    Public Property FilePath As String

    <JsonIgnore>
    Public ReadOnly Property IsImage As Boolean
        Get
            Return ContentType = "image/png" OrElse ContentType = "image/jpeg"
        End Get
    End Property

    <JsonIgnore>
    Public ReadOnly Property Thumbnail As BitmapSource
        Get
            If Not IsImage OrElse Not IO.File.Exists(FilePath) Then Return Nothing
            Try
                Dim preview As New BitmapImage()
                Using stream = IO.File.OpenRead(FilePath)
                    preview.BeginInit()
                    preview.CacheOption = BitmapCacheOption.OnLoad
                    preview.DecodePixelWidth = 180
                    preview.StreamSource = stream
                    preview.EndInit()
                End Using
                preview.Freeze()
                Return preview
            Catch ex As Exception
                Return Nothing
            End Try
        End Get
    End Property

    <JsonConstructor>
    Public Sub New(id As Guid, name As String, storedFileName As String, contentType As String, size As Long)
        Me.Id = id
        Me.Name = name
        Me.StoredFileName = storedFileName
        Me.ContentType = contentType
        Me.Size = size
    End Sub
End Class
