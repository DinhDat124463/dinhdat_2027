Option Strict On

Imports System.Collections.ObjectModel
Imports Newtonsoft.Json

Public Class ChatArchive
    <JsonProperty(Required:=Required.Always)>
    Public Property Version As Integer
    <JsonProperty(Required:=Required.Always)>
    Public Property Personal As ChatWorkspace
    <JsonProperty(Required:=Required.Always)>
    Public ReadOnly Property Projects As New ObservableCollection(Of ChatWorkspace)

    Friend Shared Function Create_Empty() As ChatArchive
        Dim personal As New ChatWorkspace("Chat cá nhân") With {.Id = New Guid("c3ef7a58-b6be-4a36-bba8-770bce217304")}
        Return New ChatArchive With {.Version = 1, .Personal = personal}
    End Function

    Friend Shared Function Create_Initial() As ChatArchive
        Dim archive As ChatArchive = Create_Empty()
        Dim project As New ChatWorkspace("Nhà điều hành A") With {.IsExampleProject = True}
        Dim example As New ChatConversation With {.Title = "Đối chiếu vật liệu cột"}
        example.Messages.Add(New ChatMessage("Kiểm tra cấp độ bền bê tông cột tầng 2 trên bản vẽ có khớp với thuyết minh không."))
        example.Messages.Add(New ChatMessage("Hai hồ sơ ghi khác cấp độ bền bê tông cho cùng nhóm cột tầng 2.", isExampleReply:=True))
        project.Chats.Add(example)
        archive.Projects.Add(project)
        Return archive
    End Function

    Friend Function Find_Workspace(id As Guid) As ChatWorkspace
        If Personal.Id = id Then Return Personal
        Return Projects.FirstOrDefault(Function(space) space.Id = id)
    End Function

    Friend Function Is_Valid() As Boolean
        If Version <> 1 OrElse Personal Is Nothing Then Return False
        Dim ids As New HashSet(Of Guid)
        For Each space As ChatWorkspace In {Personal}.Concat(Projects)
            If space Is Nothing OrElse String.IsNullOrWhiteSpace(space.Name) OrElse Not ids.Add(space.Id) Then Return False
            If space.PendingChat Is Nothing OrElse space.PendingChat.Messages.Count <> 0 Then Return False
            For Each document As ProjectDocument In space.Documents
                If document Is Nothing OrElse String.IsNullOrWhiteSpace(document.FilePath) OrElse Not ids.Add(document.Id) Then Return False
            Next
            For Each chat As ChatConversation In space.Chats
                If chat Is Nothing OrElse Not ids.Add(chat.Id) OrElse String.IsNullOrWhiteSpace(chat.Title) Then Return False
                If chat.Messages.Count = 0 Then Return False
                For Each message As ChatMessage In chat.Messages
                    If message Is Nothing OrElse Not ids.Add(message.Id) Then Return False
                    If message.Role <> ChatMessage.UserRole AndAlso message.Role <> ChatMessage.AssistantRole Then Return False
                    For Each progress In message.Progress
                        If progress Is Nothing OrElse Not ids.Add(progress.Id) OrElse String.IsNullOrWhiteSpace(progress.Message) Then Return False
                    Next
                Next
            Next
        Next
        Return Not ids.Contains(Guid.Empty)
    End Function

    Friend Sub Apply_Drafts(changes As IDictionary(Of Guid, String))
        If changes.Count = 0 Then Return
        For Each space As ChatWorkspace In {Personal}.Concat(Projects)
            Dim draft As String = Nothing
            If changes.TryGetValue(space.Id, draft) Then space.PendingChat.Draft = draft
            For Each chat As ChatConversation In space.Chats
                If changes.TryGetValue(chat.Id, draft) Then chat.Draft = draft
            Next
        Next
    End Sub

    Friend Sub Add_Project(project As ChatWorkspace, msg_error As List(Of String))
        msg_error.Clear()
        project.Name = project.Name.Trim()
        If Not Validate_Project_Name(project.Name, Guid.Empty, msg_error) Then Return
        Projects.Add(project)
    End Sub

    Friend Sub Add_Document(projectId As Guid, filePath As String, msg_error As List(Of String))
        msg_error.Clear()
        Dim project As ChatWorkspace = Find_Project(projectId, msg_error)
        If project Is Nothing Then Return
        Dim extension = IO.Path.GetExtension(filePath)
        If Not {".pdf", ".dwg"}.Contains(extension, StringComparer.OrdinalIgnoreCase) OrElse Not IO.File.Exists(filePath) Then
            msg_error.Add("Hãy chọn một tệp PDF hoặc DWG đang có trên máy.")
            Return
        End If
        Dim fullPath As String = IO.Path.GetFullPath(filePath)
        If project.Documents.Any(Function(doc) String.Equals(doc.FilePath, fullPath, StringComparison.OrdinalIgnoreCase)) Then Return
        project.Documents.Add(New ProjectDocument(Guid.NewGuid(), fullPath))
    End Sub

    Friend Sub Rename_Project(projectId As Guid, name As String, msg_error As List(Of String))
        msg_error.Clear()
        Dim project As ChatWorkspace = Find_Project(projectId, msg_error)
        If project Is Nothing Then Return
        Dim trimmedName As String = name.Trim()
        If Validate_Project_Name(trimmedName, projectId, msg_error) Then project.Name = trimmedName
    End Sub

    Friend Sub Delete_Project(projectId As Guid, msg_error As List(Of String))
        msg_error.Clear()
        Dim project As ChatWorkspace = Find_Project(projectId, msg_error)
        If project IsNot Nothing Then Projects.Remove(project)
    End Sub

    Private Function Find_Project(projectId As Guid, msg_error As List(Of String)) As ChatWorkspace
        Dim project As ChatWorkspace = Projects.FirstOrDefault(Function(item) item.Id = projectId)
        If project Is Nothing Then msg_error.Add("Dự án này không còn trong lịch sử.")
        Return project
    End Function

    Private Function Validate_Project_Name(name As String, projectId As Guid, msg_error As List(Of String)) As Boolean
        If String.IsNullOrWhiteSpace(name) Then
            msg_error.Add("Nhập tên dự án.")
        ElseIf Projects.Any(Function(item) item.Id <> projectId AndAlso String.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)) Then
            msg_error.Add("Đã có dự án mang tên này.")
        End If
        Return msg_error.Count = 0
    End Function

    Friend Sub Append_Message(spaceId As Guid, chatId As Guid, isNew As Boolean, message As ChatMessage, msg_error As List(Of String))
        msg_error.Clear()
        Dim space As ChatWorkspace = Find_Workspace(spaceId)
        If space Is Nothing Then
            msg_error.Add("Không tìm thấy dự án của cuộc trò chuyện.")
            Return
        End If
        Dim chat As ChatConversation
        If isNew Then
            chat = New ChatConversation With {.Id = chatId, .Title = message.Text.Split({ControlChars.Cr, ControlChars.Lf}, 2)(0)}
            If String.IsNullOrWhiteSpace(chat.Title) AndAlso message.Attachments.Count > 0 Then chat.Title = message.Attachments(0).Name
            space.Chats.Insert(0, chat)
            space.PendingChat.Draft = String.Empty
            space.PendingChat.DraftAttachments.Clear()
        Else
            chat = Find_Saved_Chat(space, chatId, msg_error)
            If chat Is Nothing Then Return
            Dim index As Integer = space.Chats.IndexOf(chat)
            If index > 0 Then space.Chats.Move(index, 0)
        End If
        chat.Messages.Add(message)
        chat.Draft = String.Empty
        chat.DraftAttachments.Clear()
    End Sub

    Friend Sub Change_Draft_Attachments(spaceId As Guid, chatId As Guid, additions As IEnumerable(Of ChatAttachment),
                                       removeId As Guid, msg_error As List(Of String))
        msg_error.Clear()
        Dim space = Find_Workspace(spaceId)
        Dim chat = space?.Find_Chat(chatId)
        If space IsNot Nothing AndAlso space.PendingChat.Id = chatId Then chat = space.PendingChat
        If chat Is Nothing Then
            msg_error.Add("Đoạn chat này không còn trong lịch sử.")
            Return
        End If
        Dim removed = chat.DraftAttachments.FirstOrDefault(Function(item) item.Id = removeId)
        If removed IsNot Nothing Then chat.DraftAttachments.Remove(removed)
        If additions Is Nothing Then Return
        Dim items = additions.ToList()
        If chat.DraftAttachments.Count + items.Count > ChatAttachmentStore.MaximumPerMessage Then
            msg_error.Add("Mỗi tin nhắn đính kèm tối đa 10 tệp.")
            Return
        End If
        For Each attachment In items
            chat.DraftAttachments.Add(attachment)
        Next
    End Sub

    Friend Sub Rename_Chat(spaceId As Guid, chatId As Guid, title As String, msg_error As List(Of String))
        msg_error.Clear()
        Dim chat As ChatConversation = Find_Saved_Chat(Find_Workspace(spaceId), chatId, msg_error)
        If chat IsNot Nothing Then chat.Title = title
    End Sub

    Friend Sub Delete_Chat(spaceId As Guid, chatId As Guid, msg_error As List(Of String))
        msg_error.Clear()
        Dim space As ChatWorkspace = Find_Workspace(spaceId)
        Dim chat As ChatConversation = Find_Saved_Chat(space, chatId, msg_error)
        If chat IsNot Nothing Then space.Chats.Remove(chat)
    End Sub

    Private Function Find_Saved_Chat(space As ChatWorkspace, chatId As Guid, msg_error As List(Of String)) As ChatConversation
        If space IsNot Nothing Then
            Dim chat As ChatConversation = space.Find_Chat(chatId)
            If chat IsNot Nothing Then Return chat
        End If
        msg_error.Add("Đoạn chat này không còn trong lịch sử. Bạn có thể sao chép nội dung đang soạn sang Chat mới.")
        Return Nothing
    End Function
End Class
