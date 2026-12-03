Option Strict On

Imports System.Threading

Public Interface IChatCoordinator
    Function Process_Message_Async(request As CoordinatorRequest, cancellationToken As CancellationToken) As Task(Of CoordinatorReply)
End Interface

Public NotInheritable Class CoordinatorRequest
    Public ReadOnly Property Scope As String
    Public ReadOnly Property ProjectId As Guid?
    Public ReadOnly Property ProjectName As String
    Public ReadOnly Property ChatId As Guid
    Public ReadOnly Property CurrentMessage As ChatMessage
    Public ReadOnly Property History As IReadOnlyList(Of ChatMessage)
    Friend ReadOnly Property Documents As IReadOnlyList(Of ProjectDocument)
    Friend ReadOnly Property Images As List(Of ChatAttachment)
    Friend ReadOnly Property Library As KnowledgeLibrary
    ''' <summary>Company library documents, also listed in Documents under the same ids.</summary>
    Friend ReadOnly Property LibraryDocuments As IReadOnlyList(Of LibraryDocument) = Array.Empty(Of LibraryDocument)()
    Private ReadOnly progressSink As Func(Of EmployeeProgress, Task)

    Friend Sub New(saved As ChatArchive, spaceId As Guid, chatId As Guid, messageId As Guid,
                   Optional progressSink As Func(Of EmployeeProgress, Task) = Nothing,
                   Optional library As KnowledgeLibrary = Nothing)
        Me.progressSink = progressSink
        Dim space As ChatWorkspace = saved.Find_Workspace(spaceId)
        Dim chat As ChatConversation = space.Find_Chat(chatId)
        Me.ChatId = chat.Id
        If space.Id = saved.Personal.Id Then
            Scope = "personal"
        Else
            Scope = "project"
            ProjectId = space.Id
            ProjectName = space.Name
        End If

        CurrentMessage = chat.Messages.First(Function(item) item.Id = messageId)
        Dim priorMessages = chat.Messages.Take(chat.Messages.IndexOf(CurrentMessage))
        History = priorMessages.ToList().AsReadOnly()
        Dim attachments = History.Concat({CurrentMessage}).SelectMany(Function(message) message.Attachments).ToList()
        Dim availableDocuments As New List(Of ProjectDocument)
        If Scope = "project" Then availableDocuments.AddRange(space.Documents)
        For Each attachment In attachments.Where(Function(item) item.ContentType = "application/pdf" OrElse item.ContentType = "image/vnd.dwg")
            availableDocuments.Add(New ProjectDocument(attachment.Id, attachment.FilePath, attachment.Name))
        Next
        Me.Library = library
        If library IsNot Nothing Then
            LibraryDocuments = library.Documents
            For Each document In LibraryDocuments
                availableDocuments.Add(New ProjectDocument(document.Id, document.FullPath, document.Title))
            Next
        End If
        Documents = availableDocuments.AsReadOnly()
        Images = attachments.Where(Function(item) item.IsImage AndAlso IO.File.Exists(item.FilePath)).
            Reverse().Take(ChatAttachmentStore.MaximumPerMessage).Reverse().ToList()
    End Sub

    Public Function Report_Progress_Async(progress As EmployeeProgress) As Task
        If progressSink Is Nothing Then Return Task.CompletedTask
        Return progressSink(progress)
    End Function
End Class

Public NotInheritable Class CoordinatorReply
    Public ReadOnly Property InReplyTo As Guid
    Public ReadOnly Property Text As String
    Public ReadOnly Property AgentName As String
    Public ReadOnly Property CompletionStatus As String
    Public ReadOnly Property QuickReplies As New List(Of ClarificationGroup)
    Public ReadOnly Property Errors As IReadOnlyList(Of String) = Array.Empty(Of String)()

    Public Sub New(inReplyTo As Guid, text As String, Optional agentName As String = ChatMessage.TestAgentName,
                   Optional completionStatus As String = "completed")
        Me.InReplyTo = inReplyTo
        Me.Text = text
        Me.AgentName = agentName
        Me.CompletionStatus = completionStatus
    End Sub

    Friend Sub New(inReplyTo As Guid, msg_error As List(Of String))
        Me.InReplyTo = inReplyTo
        Errors = msg_error.ToList().AsReadOnly()
    End Sub
End Class
