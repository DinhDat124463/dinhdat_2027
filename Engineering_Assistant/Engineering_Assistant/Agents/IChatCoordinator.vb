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

    Friend Sub New(saved As ChatArchive, spaceId As Guid, chatId As Guid, messageId As Guid)
        Dim space As ChatWorkspace = saved.Find_Workspace(spaceId)
        Dim chat As ChatConversation = space.Find_Chat(chatId)
        Me.ChatId = chat.Id
        If space.Id = saved.Personal.Id Then
            Scope = "personal"
            Documents = Array.Empty(Of ProjectDocument)()
        Else
            Scope = "project"
            ProjectId = space.Id
            ProjectName = space.Name
            Documents = space.Documents.ToList().AsReadOnly()
        End If

        CurrentMessage = chat.Messages.First(Function(item) item.Id = messageId)
        Dim priorMessages = chat.Messages.Take(chat.Messages.IndexOf(CurrentMessage))
        History = priorMessages.ToList().AsReadOnly()
    End Sub
End Class

Public NotInheritable Class CoordinatorReply
    Public ReadOnly Property InReplyTo As Guid
    Public ReadOnly Property Text As String
    Public ReadOnly Property AgentName As String
    Public ReadOnly Property Errors As IReadOnlyList(Of String) = Array.Empty(Of String)()

    Public Sub New(inReplyTo As Guid, text As String, Optional agentName As String = ChatMessage.TestAgentName)
        Me.InReplyTo = inReplyTo
        Me.Text = text
        Me.AgentName = agentName
    End Sub

    Friend Sub New(inReplyTo As Guid, msg_error As List(Of String))
        Me.InReplyTo = inReplyTo
        Errors = msg_error.ToList().AsReadOnly()
    End Sub
End Class
