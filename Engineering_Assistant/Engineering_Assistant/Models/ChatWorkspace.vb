Option Strict On

Imports System.Collections.ObjectModel
Imports Newtonsoft.Json

Public Class ChatWorkspace
    <JsonProperty(Required:=Required.Always)>
    Public Property Id As Guid = Guid.NewGuid()
    <JsonProperty(Required:=Required.Always)>
    Public Property Name As String
    Public Property IsExampleProject As Boolean
    <JsonProperty(Required:=Required.Always)>
    Public ReadOnly Property Chats As New ObservableCollection(Of ChatConversation)
    <JsonProperty(Required:=Required.Always)>
    Public Property PendingChat As New ChatConversation()

    Public Sub New(name As String)
        Me.Name = name
    End Sub

    Friend Function Find_Chat(chatId As Guid) As ChatConversation
        Return Chats.FirstOrDefault(Function(item) item.Id = chatId)
    End Function
End Class

Public Class ChatConversation
    <JsonProperty(Required:=Required.Always)>
    Public Property Id As Guid = Guid.NewGuid()
    Public Property Title As String
    Public Property Draft As String = String.Empty
    <JsonProperty(Required:=Required.Always)>
    Public ReadOnly Property Messages As New ObservableCollection(Of ChatMessage)

    Friend Function Record_Reply(reply As ChatMessage) As ChatMessage
        Dim sourceId As Guid = reply.InReplyTo.GetValueOrDefault()
        Dim source As ChatMessage = Messages.FirstOrDefault(Function(item) item.Id = sourceId AndAlso item.Role = ChatMessage.UserRole)
        If source Is Nothing Then Return Nothing

        Dim existing As ChatMessage = Messages.FirstOrDefault(Function(item) item.InReplyTo.GetValueOrDefault() = sourceId)
        If existing IsNot Nothing Then Return existing

        Messages.Insert(Messages.IndexOf(source) + 1, reply)
        Return reply
    End Function
End Class

Public Class ChatMessage
    Public Const UserRole As String = "user"
    Public Const AssistantRole As String = "assistant"

    Public ReadOnly Property Id As Guid
    Public ReadOnly Property Role As String
    Public ReadOnly Property InReplyTo As Guid?
    <JsonProperty(Required:=Required.Always)>
    Public ReadOnly Property Text As String
    Public ReadOnly Property IsExampleReply As Boolean

    <JsonConstructor>
    Public Sub New(text As String, Optional isExampleReply As Boolean = False, Optional id As Guid = Nothing,
                   Optional role As String = Nothing, Optional inReplyTo As Guid? = Nothing)
        If id = Guid.Empty Then id = Guid.NewGuid()
        If role Is Nothing Then
            role = UserRole
            If isExampleReply Then role = AssistantRole
        End If
        Me.Id = id
        Me.Role = role
        Me.Text = text
        Me.IsExampleReply = isExampleReply
        Me.InReplyTo = inReplyTo
    End Sub
End Class
