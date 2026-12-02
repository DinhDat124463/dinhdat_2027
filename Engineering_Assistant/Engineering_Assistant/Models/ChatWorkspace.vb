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
    Public ReadOnly Property DisplayName As String

    <JsonIgnore>
    Public ReadOnly Property Name As String
        Get
            If Not String.IsNullOrWhiteSpace(DisplayName) Then Return DisplayName
            Return IO.Path.GetFileName(FilePath)
        End Get
    End Property

    <JsonConstructor>
    Public Sub New(id As Guid, filePath As String, Optional displayName As String = Nothing)
        Me.Id = id
        Me.FilePath = filePath
        Me.DisplayName = displayName
    End Sub
End Class

Public Class ChatConversation
    <JsonProperty(Required:=Required.Always)>
    Public Property Id As Guid = Guid.NewGuid()
    Public Property Title As String
    Public Property Draft As String = String.Empty
    Public ReadOnly Property DraftAttachments As New ObservableCollection(Of ChatAttachment)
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

    Friend Function Record_Progress(messageId As Guid, progress As EmployeeProgress) As EmployeeProgress
        Dim source = Messages.FirstOrDefault(Function(message) message.Id = messageId AndAlso message.Role = ChatMessage.UserRole)
        If source Is Nothing Then Return Nothing
        Dim existing = source.Progress.FirstOrDefault(Function(item) item.Id = progress.Id)
        If existing IsNot Nothing Then Return existing
        If source.Progress.Any(Function(item) item.State <> "running") Then Return Nothing
        source.Progress.Add(progress)
        Return progress
    End Function
End Class

Public NotInheritable Class ClarificationGroup
    Public Property Label As String
    Public Property Options As String()
End Class

Public Class ChatMessage
    Implements System.ComponentModel.INotifyPropertyChanged

    Public Event PropertyChanged As System.ComponentModel.PropertyChangedEventHandler Implements System.ComponentModel.INotifyPropertyChanged.PropertyChanged
    Public ReadOnly Property Progress As New ObservableCollection(Of EmployeeProgress)
    Public ReadOnly Property QuickReplies As New List(Of ClarificationGroup)
    Public ReadOnly Property Attachments As New ObservableCollection(Of ChatAttachment)
    Private processing As Boolean

    <JsonIgnore>
    Public Property IsProcessing As Boolean
        Get
            Return processing
        End Get
        Set(value As Boolean)
            If processing = value Then Return
            processing = value
            RaiseEvent PropertyChanged(Me, New System.ComponentModel.PropertyChangedEventArgs(NameOf(ProgressSummary)))
        End Set
    End Property

    <JsonIgnore>
    Public ReadOnly Property HasProgress As Boolean
        Get
            Return Progress.Count > 0
        End Get
    End Property

    <JsonIgnore>
    Public ReadOnly Property ProgressSummary As String
        Get
            If Progress.Count = 0 Then Return String.Empty
            Dim last = Progress.Last()
            If Not IsProcessing AndAlso last.State = "running" Then Return "Lần cập nhật cuối · " & last.Message
            Return last.Message
        End Get
    End Property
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
        AddHandler Progress.CollectionChanged,
            Sub()
                RaiseEvent PropertyChanged(Me, New System.ComponentModel.PropertyChangedEventArgs(NameOf(HasProgress)))
                RaiseEvent PropertyChanged(Me, New System.ComponentModel.PropertyChangedEventArgs(NameOf(ProgressSummary)))
            End Sub
    End Sub

    Public Const TestAgentName As String = "Agent điều phối · Bản thử"
End Class
