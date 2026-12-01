Option Strict On

Imports System.IO
Imports System.Text

Friend NotInheritable Class ChatStorageLocation
    Private ReadOnly defaultFolder As String
    Private ReadOnly preferencePath As String
    Private ReadOnly lockPath As String
    Private activeFolder As String

    Friend Sub New(defaultFolder As String)
        Me.defaultFolder = Normalize_Folder(defaultFolder)
        preferencePath = Path.Combine(Me.defaultFolder, "storage-folder.txt")
        lockPath = Path.Combine(Me.defaultFolder, "storage-folder.lock")
    End Sub

    Friend ReadOnly Property CurrentFolder As String
        Get
            Return activeFolder
        End Get
    End Property

    Friend Function Load_History(msg_error As List(Of String)) As ChatArchive
        msg_error.Clear()
        Try
            Directory.CreateDirectory(defaultFolder)
            Using locationLock As FileStream = ChatHistoryStore.Acquire_File_Lock(lockPath)
                Dim selected As String = Read_Selected_Folder()
                activeFolder = If(selected, defaultFolder)
                Dim store As New ChatHistoryStore(activeFolder)
                Return store.Update_History(Nothing, Nothing, msg_error, initializeDefault:=selected Is Nothing)
            End Using
        Catch ex As Exception
            msg_error.Add("Không thể mở thiết lập nơi lưu chat tại " & preferencePath & Environment.NewLine & ex.Message)
            Return Nothing
        End Try
    End Function

    Friend Function Update_History(drafts As IDictionary(Of Guid, String), change As Action(Of ChatArchive),
                                   msg_error As List(Of String)) As ChatArchive
        msg_error.Clear()
        Try
            Using locationLock As FileStream = ChatHistoryStore.Acquire_File_Lock(lockPath)
                Dim selected As String = If(Read_Selected_Folder(), defaultFolder)
                If Not String.Equals(activeFolder, selected, StringComparison.OrdinalIgnoreCase) Then
                    msg_error.Add("Nơi lưu đã đổi. Bấm «Chọn nơi lưu chat…» để mở thư mục đang dùng." & Environment.NewLine & selected)
                    Return Nothing
                End If
                Dim store As New ChatHistoryStore(activeFolder)
                Return store.Update_History(drafts,
                    Function(archive)
                        If change Is Nothing Then Return False
                        change(archive)
                        Return msg_error.Count = 0
                    End Function, msg_error)
            End Using
        Catch ex As Exception
            msg_error.Add("Không thể truy cập thiết lập nơi lưu chat tại " & preferencePath & Environment.NewLine & ex.Message)
            Return Nothing
        End Try
    End Function

    Friend Function Change_Folder(folder As String, openExisting As Boolean, drafts As IDictionary(Of Guid, String),
                                  msg_error As List(Of String)) As ChatArchive
        msg_error.Clear()
        Try
            Dim selected As String = Normalize_Folder(folder)
            Dim destination As New ChatHistoryStore(selected)
            Using locationLock As FileStream = ChatHistoryStore.Acquire_File_Lock(lockPath)
                Dim result As ChatArchive
                If String.Equals(activeFolder, selected, StringComparison.OrdinalIgnoreCase) Then
                    result = destination.Update_History(drafts, Nothing, msg_error, checkWriteAccess:=True)
                Else
                    Dim hasDrafts As Boolean = drafts IsNot Nothing AndAlso drafts.Count > 0
                    Dim sourceHistory As ChatArchive = Nothing
                    If hasDrafts OrElse Not openExisting Then
                        If activeFolder Is Nothing Then
                            msg_error.Add("Chưa đọc được lịch sử nguồn. Hãy chọn thư mục có history.json của bạn.")
                            Return Nothing
                        End If
                        Dim source As New ChatHistoryStore(activeFolder)
                        sourceHistory = source.Update_History(drafts, Nothing, msg_error)
                        If sourceHistory Is Nothing Then Return Nothing
                    End If
                    If openExisting Then
                        result = destination.Update_History(Nothing, Nothing, msg_error, checkWriteAccess:=True)
                    Else
                        result = destination.Copy_History(sourceHistory, msg_error)
                    End If
                End If
                If result Is Nothing Then Return Nothing

                ChatHistoryStore.Write_Text_Atomically(preferencePath, selected, createNew:=Not File.Exists(preferencePath))
                activeFolder = selected
                Return result
            End Using
        Catch ex As Exception
            msg_error.Add("Không thể đổi nơi lưu chat sang " & folder & Environment.NewLine & ex.Message)
            Return Nothing
        End Try
    End Function

    Private Function Read_Selected_Folder() As String
        Try
            Return Normalize_Folder(File.ReadAllText(preferencePath, New UTF8Encoding(False, True)))
        Catch ex As FileNotFoundException When String.Equals(ex.FileName, preferencePath, StringComparison.OrdinalIgnoreCase)
            Return Nothing
        End Try
    End Function

    Friend Shared Function Normalize_Folder(folder As String) As String
        Dim root As String = Path.GetPathRoot(folder)
        If String.IsNullOrWhiteSpace(root) OrElse root = "\" OrElse root.EndsWith(":", StringComparison.Ordinal) Then
            Throw New InvalidDataException("Nơi lưu chat cần là đường dẫn thư mục đầy đủ.")
        End If
        Dim fullPath As String = Path.GetFullPath(folder).Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar)
        Dim withoutSeparator As String = fullPath.TrimEnd(Path.DirectorySeparatorChar)
        If withoutSeparator.Length < Path.GetPathRoot(fullPath).Length Then Return Path.GetPathRoot(fullPath)
        Return withoutSeparator
    End Function
End Class
