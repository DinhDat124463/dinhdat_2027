Option Strict On

Imports System.IO
Imports System.Text
Imports System.Threading
Imports kcs_common

Friend NotInheritable Class ChatHistoryStore
    Friend Const HistoryFileName As String = "history.json"
    Private ReadOnly lockPath As String
    Private ReadOnly historyPath As String

    Friend Sub New(directoryPath As String)
        historyPath = Path.Combine(directoryPath, HistoryFileName)
        lockPath = Path.Combine(directoryPath, "history.lock")
    End Sub

    ' Apply this window's edits to the latest committed history while holding the file lock.
    Friend Function Update_History(drafts As IDictionary(Of Guid, String), change As Func(Of ChatArchive, Boolean),
                                   msg_error As List(Of String), Optional initializeDefault As Boolean = False,
                                   Optional checkWriteAccess As Boolean = False) As ChatArchive
        msg_error.Clear()
        Try
            Using fileLock As FileStream = Acquire_File_Lock(lockPath)
                Dim history As ChatArchive
                Dim isNewFile As Boolean = False
                Try
                    Dim access As FileAccess = FileAccess.Read
                    If checkWriteAccess Then access = FileAccess.ReadWrite
                    Using stream As New FileStream(historyPath, FileMode.Open, access, FileShare.Read)
                        Using reader As New StreamReader(stream, New UTF8Encoding(False, True))
                            history = clsFunc_JSON.JSON_Convert_StringToClass(Of ChatArchive)(reader.ReadToEnd())
                        End Using
                    End Using
                    If history Is Nothing OrElse Not history.Is_Valid() Then
                        msg_error.Add("Không đọc được định dạng lịch sử. Tệp gốc được giữ tại " & historyPath)
                        Return Nothing
                    End If
                Catch ex As FileNotFoundException When initializeDefault AndAlso String.Equals(ex.FileName, historyPath, StringComparison.OrdinalIgnoreCase)
                    isNewFile = True
                    history = ChatArchive.Create_Initial()
                End Try

                If Not ChatAttachmentStore.Resolve_Paths(history, Path.GetDirectoryName(historyPath), msg_error) Then Return Nothing
                Dim hasDrafts As Boolean = drafts IsNot Nothing AndAlso drafts.Count > 0
                If hasDrafts Then history.Apply_Drafts(drafts)
                Dim changed As Boolean = change IsNot Nothing AndAlso change(history)
                If msg_error.Count > 0 Then Return Nothing
                If isNewFile OrElse hasDrafts OrElse changed Then
                    Write_Text_Atomically(historyPath, clsFunc_JSON.JSON_Convert_Class_to_String(history), isNewFile)
                End If
                Return history
            End Using
        Catch ex As Exception
            msg_error.Add("Không thể truy cập lịch sử chat tại " & historyPath & Environment.NewLine & ex.Message)
            Return Nothing
        End Try
    End Function

    Friend Function Save_Reply(spaceId As Guid, chatId As Guid, reply As ChatMessage, msg_error As List(Of String),
                               Optional completion As EmployeeProgress = Nothing) As ChatMessage
        msg_error.Clear()
        Dim recorded As ChatMessage = Nothing
        Dim saved As ChatArchive = Update_History(Nothing,
            Function(archive)
                Dim chat As ChatConversation = archive.Find_Workspace(spaceId)?.Find_Chat(chatId)
                If chat Is Nothing Then Return False
                recorded = chat.Record_Reply(reply)
                If recorded Is reply AndAlso completion IsNot Nothing Then chat.Record_Progress(reply.InReplyTo.Value, completion)
                Return recorded Is reply
            End Function, msg_error)
        If saved Is Nothing Then Return Nothing
        Return recorded
    End Function

    Friend Function Save_Progress(spaceId As Guid, chatId As Guid, messageId As Guid, progress As EmployeeProgress,
                                  msg_error As List(Of String)) As EmployeeProgress
        msg_error.Clear()
        Dim recorded As EmployeeProgress = Nothing
        Dim saved = Update_History(Nothing,
            Function(archive)
                Dim chat = archive.Find_Workspace(spaceId)?.Find_Chat(chatId)
                If chat Is Nothing Then Return False
                recorded = chat.Record_Progress(messageId, progress)
                Return recorded Is progress
            End Function, msg_error)
        If saved Is Nothing Then Return Nothing
        Return recorded
    End Function

    Friend Function Copy_History(history As ChatArchive, msg_error As List(Of String)) As ChatArchive
        msg_error.Clear()
        Try
            Using fileLock As FileStream = Acquire_File_Lock(lockPath)
                If File.Exists(historyPath) Then
                    msg_error.Add("Thư mục đích đã có history.json. Chọn lại thư mục để mở lịch sử đó.")
                    Return Nothing
                End If
                ChatAttachmentStore.Copy_Attachments(history, Path.GetDirectoryName(historyPath))
                Write_Text_Atomically(historyPath, clsFunc_JSON.JSON_Convert_Class_to_String(history), createNew:=True)
                ChatAttachmentStore.Resolve_Paths(history, Path.GetDirectoryName(historyPath), msg_error)
                Return history
            End Using
        Catch ex As Exception
            msg_error.Add("Không thể sao chép lịch sử chat đến " & historyPath & Environment.NewLine & ex.Message)
            Return Nothing
        End Try
    End Function

    Friend Shared Function Acquire_File_Lock(lockPath As String) As FileStream
        Dim wait As Stopwatch = Stopwatch.StartNew()
        Do
            Try
                Return New FileStream(lockPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None)
            Catch ex As IOException When (ex.HResult And &HFFFF) = 32 AndAlso wait.ElapsedMilliseconds < 2000
                Thread.Sleep(40)
            End Try
        Loop
    End Function

    Friend Shared Sub Write_Text_Atomically(filePath As String, contents As String, createNew As Boolean)
        Dim temporaryPath As String = filePath & "." & Guid.NewGuid().ToString("N") & ".tmp"
        Try
            Using stream As New FileStream(temporaryPath, FileMode.CreateNew, FileAccess.Write, FileShare.None)
                Using writer As New StreamWriter(stream, New UTF8Encoding(False, True), 4096, leaveOpen:=True)
                    writer.Write(contents)
                End Using
                stream.Flush(flushToDisk:=True)
            End Using
            If createNew Then
                File.Move(temporaryPath, filePath)
            Else
                File.Replace(temporaryPath, filePath, Nothing)
            End If
        Finally
            If File.Exists(temporaryPath) Then File.Delete(temporaryPath)
        End Try
    End Sub
End Class
