Option Strict On

Imports System.Collections.ObjectModel
Imports Newtonsoft.Json

Public Class ChatWorkspace
    Implements System.ComponentModel.INotifyPropertyChanged

    Private expanded As Boolean
    Private selectedConversation As ChatConversation
    Public Event PropertyChanged As System.ComponentModel.PropertyChangedEventHandler Implements System.ComponentModel.INotifyPropertyChanged.PropertyChanged

    <JsonIgnore>
    Public Property IsExpanded As Boolean
        Get
            Return expanded
        End Get
        Set(value As Boolean)
            If expanded = value Then Return
            expanded = value
            RaiseEvent PropertyChanged(Me, New System.ComponentModel.PropertyChangedEventArgs(NameOf(IsExpanded)))
        End Set
    End Property

    <JsonIgnore>
    Public Property SelectedChat As ChatConversation
        Get
            Return selectedConversation
        End Get
        Set(value As ChatConversation)
            If selectedConversation Is value Then Return
            selectedConversation = value
            RaiseEvent PropertyChanged(Me, New System.ComponentModel.PropertyChangedEventArgs(NameOf(SelectedChat)))
        End Set
    End Property
    <JsonProperty(Required:=Required.Always)>
    Public Property Id As Guid = Guid.NewGuid()
    <JsonProperty(Required:=Required.Always)>
    Public Property Name As String
    Public Property IsExampleProject As Boolean
    <JsonProperty(Required:=Required.Always)>
    Public ReadOnly Property Chats As New ObservableCollection(Of ChatConversation)
    Public ReadOnly Property Documents As New ObservableCollection(Of ProjectDocument)
    <JsonProperty(Required:=Required.Always)>
    Public Property PendingChat As New ChatConversation()

    Public Sub New(name As String)
        Me.Name = name
    End Sub

    Friend Function Find_Chat(chatId As Guid) As ChatConversation
        Return Chats.FirstOrDefault(Function(item) item.Id = chatId)
    End Function
End Class

Public NotInheritable Class ProjectDocument
    Public ReadOnly Property Id As Guid
    Public ReadOnly Property FilePath As String

    <JsonIgnore>
    Public ReadOnly Property Name As String
        Get
            Return IO.Path.GetFileName(FilePath)
        End Get
    End Property

    <JsonConstructor>
    Public Sub New(id As Guid, filePath As String)
        Me.Id = id
        Me.FilePath = filePath
    End Sub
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
    Public ReadOnly Property AgentName As String

    <JsonConstructor>
    Public Sub New(text As String, Optional isExampleReply As Boolean = False, Optional id As Guid = Nothing,
                   Optional role As String = Nothing, Optional inReplyTo As Guid? = Nothing, Optional agentName As String = Nothing)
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
        If role = AssistantRole AndAlso Not isExampleReply Then Me.AgentName = If(agentName, TestAgentName)
    End Sub

    Public Const TestAgentName As String = "Agent điều phối · Bản thử"
End Class
