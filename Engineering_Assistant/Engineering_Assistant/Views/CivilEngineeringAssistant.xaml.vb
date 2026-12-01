Option Strict On

Imports System.ComponentModel
Imports System.IO
Imports System.Threading
Imports System.Xml
Imports kcs_common_wpf

Public Class CivilEngineeringAssistant
    Private ReadOnly historyStore As ChatStorageLocation
    Private ReadOnly coordinator As IChatCoordinator
    Private ReadOnly dirtyDrafts As New Dictionary(Of Guid, String)
    Private history As ChatArchive
    Private ReadOnly sampleData As XmlElement
    Private ReadOnly msg_error As New List(Of String)

    Private currentSpace As ChatWorkspace
    Private currentChat As ChatConversation
    Private updatingNavigation As Boolean
    Private editingProjectId As Guid
    Private pendingReplyCount As Integer
    Private closeAfterReplies As Boolean

    Public Sub New()
        Me.New(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CivilEngineeringAssistant"))
    End Sub

    Friend Sub New(historyDirectory As String)
        Me.New(historyDirectory, New TestChatCoordinator())
    End Sub

    Friend Sub New(historyDirectory As String, coordinator As IChatCoordinator)
        Me.coordinator = coordinator
        InitializeComponent()
        Width = Math.Min(Width, SystemParameters.WorkArea.Width)
        Height = Math.Min(Height, SystemParameters.WorkArea.Height)
        Dim preview As XmlDataProvider = DirectCast(FindResource("PreviewData"), XmlDataProvider)
        sampleData = preview.Document.DocumentElement

        historyStore = New ChatStorageLocation(historyDirectory)
        history = historyStore.Load_History(msg_error)
        historyFolderPath.Text = If(historyStore.CurrentFolder, "Chưa mở được thư mục lưu")
        If history Is Nothing Then
            history = ChatArchive.Create_Empty()
            Show_History_Error(msg_error)
        End If
        projectList.ItemsSource = history.Projects
        Open_Chat(history.Personal, history.Personal.PendingChat)
    End Sub

    Private Sub Border_MouseDown(sender As Object, e As MouseButtonEventArgs)
        If e.ChangedButton = MouseButton.Left AndAlso e.LeftButton = MouseButtonState.Pressed Then
            DragMove()
        End If
    End Sub

    Private Sub Close_Window(sender As Object, e As RoutedEventArgs)
        Close()
    End Sub

    Private Sub Minimize_Window(sender As Object, e As RoutedEventArgs)
        WindowState = WindowState.Minimized
    End Sub

    Private Sub Start_Personal_Chat(sender As Object, e As RoutedEventArgs)
        Open_Chat(history.Personal, history.Personal.PendingChat)
        requestInput.Focus()
    End Sub

    Private Sub Start_Project_Chat(sender As Object, e As RoutedEventArgs)
        Open_Chat(currentSpace, currentSpace.PendingChat)
        requestInput.Focus()
    End Sub

    Private Sub Select_Project(sender As Object, e As SelectionChangedEventArgs)
        If updatingNavigation Then Return
        Dim project As ChatWorkspace = TryCast(projectList.SelectedItem, ChatWorkspace)
        If project Is Nothing Then Return

        If project.Chats.Count > 0 Then
            Open_Chat(project, project.Chats(0))
        Else
            Open_Chat(project, project.PendingChat)
        End If
    End Sub

    Private Sub Select_Chat(sender As Object, e As SelectionChangedEventArgs)
        If updatingNavigation Then Return
        Dim chat As ChatConversation = TryCast(chatHistory.SelectedItem, ChatConversation)
        If chat IsNot Nothing AndAlso chat IsNot currentChat Then Open_Chat(currentSpace, chat)
    End Sub

    Private Sub Open_Chat(space As ChatWorkspace, chat As ChatConversation)
        If currentSpace IsNot Nothing AndAlso currentSpace.Id <> space.Id Then Close_Project_Editor()
        If currentChat Is Nothing OrElse chat.Id <> currentChat.Id Then
            detailsPane.Visibility = Visibility.Collapsed
            sourceExcerpt.Visibility = Visibility.Collapsed
            sourceExcerpt.DataContext = Nothing
            sourceTab.IsSelected = True
            chatActionPanel.Visibility = Visibility.Collapsed
        End If

        updatingNavigation = True
        Try
            currentSpace = space
            currentChat = chat
            Open_Chat_Ex_Show_Scope(space)

            chatHistory.ItemsSource = space.Chats
            If chat Is space.PendingChat Then
                chatHistory.SelectedIndex = -1
            Else
                chatHistory.SelectedItem = chat
                chatHistory.ScrollIntoView(chat)
            End If

            messageList.ItemsSource = chat.Messages
            chatTitle.Text = chat.Title
            requestInput.Text = chat.Draft
            requestInput.CaretIndex = requestInput.Text.Length
            Open_Chat_Ex_Place_Composer(chat.Messages.Count = 0)
        Finally
            updatingNavigation = False
        End Try

        conversationScroll.ScrollToEnd()
    End Sub

    Private Sub Open_Chat_Ex_Show_Scope(space As ChatWorkspace)
        scopeTitle.Text = space.Name
        emptyHistory.Visibility = Visibility.Collapsed
        If space.Chats.Count = 0 Then emptyHistory.Visibility = Visibility.Visible

        If space Is history.Personal Then
            historyHeading.Text = "CHAT CÁ NHÂN"
            scopeIcon.Text = ChrW(&HE77B)
            projectList.SelectedIndex = -1
            newProjectChat.Visibility = Visibility.Collapsed
            showDocuments.Visibility = Visibility.Collapsed
        Else
            historyHeading.Text = "CHAT TRONG DỰ ÁN"
            scopeIcon.Text = ChrW(&HE8B7)
            projectList.SelectedItem = space
            newProjectChat.Visibility = Visibility.Visible
            showDocuments.Visibility = Visibility.Visible
        End If

        If space.IsExampleProject Then
            documentList.DataContext = sampleData
            documentList.Visibility = Visibility.Visible
            emptyDocuments.Visibility = Visibility.Collapsed
        Else
            documentList.DataContext = Nothing
            documentList.Visibility = Visibility.Collapsed
            emptyDocuments.Visibility = Visibility.Visible
        End If
        If currentChat.Messages.Any(Function(item) item.IsExampleReply) Then
            agentSteps.DataContext = sampleData
            progressTab.Visibility = Visibility.Visible
        Else
            agentSteps.DataContext = Nothing
            progressTab.Visibility = Visibility.Collapsed
        End If
    End Sub

    Private Sub Open_Chat_Ex_Place_Composer(isEmpty As Boolean)
        If isEmpty Then
            chatTitle.Visibility = Visibility.Collapsed
            welcomeHeading.Visibility = Visibility.Visible
            Grid.SetRow(composer, 1)
            Grid.SetRowSpan(composer, 2)
        Else
            chatTitle.Visibility = Visibility.Visible
            welcomeHeading.Visibility = Visibility.Collapsed
            Grid.SetRow(composer, 2)
            Grid.SetRowSpan(composer, 1)
        End If
    End Sub

    Private Sub Update_Message_Input(sender As Object, e As TextChangedEventArgs)
        Dim text As String = requestInput.Text
        sendMessage.IsEnabled = Not String.IsNullOrWhiteSpace(text)
        If text.Length = 0 Then
            inputHint.Visibility = Visibility.Visible
        Else
            inputHint.Visibility = Visibility.Collapsed
        End If
        If Not updatingNavigation AndAlso currentChat IsNot Nothing Then
            currentChat.Draft = text
            If currentChat Is currentSpace.PendingChat Then
                dirtyDrafts(currentSpace.Id) = text
            Else
                dirtyDrafts(currentChat.Id) = text
            End If
        End If
    End Sub

    Private Async Sub Message_KeyDown(sender As Object, e As KeyEventArgs)
        If e.Key <> Key.Enter Then Return
        Select Case Keyboard.Modifiers
            Case ModifierKeys.None
                e.Handled = True
                Await Send_Message_Async()
            Case ModifierKeys.Shift
                e.Handled = True
                Dim startOfBreak As Integer = requestInput.SelectionStart
                requestInput.SelectedText = Environment.NewLine
                requestInput.Select(startOfBreak + Environment.NewLine.Length, 0)
        End Select
    End Sub

    Private Async Sub Send_Message_Click(sender As Object, e As RoutedEventArgs)
        Await Send_Message_Async()
    End Sub

    Private Async Function Send_Message_Async() As Task
        Dim text As String = requestInput.Text.Trim()
        If closeAfterReplies OrElse text.Length = 0 Then Return

        Dim originFolder As String = historyStore.CurrentFolder
        Dim spaceId As Guid = currentSpace.Id
        Dim isNew As Boolean = currentChat Is currentSpace.PendingChat
        Dim chatId As Guid = currentChat.Id
        If isNew Then chatId = Guid.NewGuid()
        Dim message As New ChatMessage(text)
        Dim saved As ChatArchive = Save_Changes(Sub(data) data.Append_Message(spaceId, chatId, isNew, message, msg_error))
        If saved Is Nothing Then Return
        Dim request As New CoordinatorRequest(saved, spaceId, chatId, message.Id)
        Open_Saved_History(saved, spaceId, chatId)
        requestInput.Focus()

        pendingReplyCount += 1
        Try
            Await Send_Message_Async_Ex_Receive_Reply(request, originFolder, spaceId)
        Finally
            pendingReplyCount -= 1
            If pendingReplyCount = 0 AndAlso closeAfterReplies Then Close()
        End Try
    End Function

    Private Async Function Send_Message_Async_Ex_Receive_Reply(request As CoordinatorRequest, originFolder As String,
                                                              spaceId As Guid) As Task
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        Try
            Dim answer As CoordinatorReply = Await coordinator.Process_Message_Async(request, CancellationToken.None)
            If answer Is Nothing OrElse answer.InReplyTo <> request.CurrentMessage.Id OrElse String.IsNullOrWhiteSpace(answer.Text) Then
                msg_error.Add("Agent trả về phản hồi thiếu nội dung hoặc sai mã tin gốc.")
            Else
                Dim reply As New ChatMessage(answer.Text, role:=ChatMessage.AssistantRole, inReplyTo:=answer.InReplyTo)
                Dim store As New ChatHistoryStore(originFolder)
                Dim recorded As ChatMessage = Await Task.Run(Function() store.Save_Reply(spaceId, request.ChatId, reply, msg_error))
                If recorded IsNot Nothing AndAlso String.Equals(historyStore.CurrentFolder, originFolder, StringComparison.OrdinalIgnoreCase) Then
                    Dim chat As ChatConversation = history.Find_Workspace(spaceId)?.Find_Chat(request.ChatId)
                    If chat IsNot Nothing Then
                        Dim followReply As Boolean = chat Is currentChat AndAlso conversationScroll.VerticalOffset >= conversationScroll.ScrollableHeight - 1
                        chat.Record_Reply(recorded)
                        If followReply Then conversationScroll.ScrollToEnd()
                    End If
                End If
            End If
        Catch ex As Exception
            msg_error.Add("Không thể nhận phản hồi từ agent điều phối." & Environment.NewLine & ex.Message)
        End Try
        If msg_error.Count > 0 Then Show_History_Error(msg_error)
    End Function

    Private Sub Begin_Create_Project(sender As Object, e As RoutedEventArgs)
        editingProjectId = Guid.Empty
        projectEditorHeading.Text = "Tên dự án"
        projectName.Clear()
        saveProjectName.Content = "Tạo"
        Open_Project_Name_Editor()
    End Sub

    Private Sub Begin_Project_Action(sender As Object, e As RoutedEventArgs)
        Dim command As MenuItem = DirectCast(sender, MenuItem)
        Dim project As ChatWorkspace = TryCast(command.DataContext, ChatWorkspace)
        If project Is Nothing OrElse Not history.Projects.Contains(project) Then Return
        editingProjectId = project.Id
        If CStr(command.Tag) = "Rename" Then
            projectEditorHeading.Text = "Đổi tên dự án"
            projectName.Text = project.Name
            saveProjectName.Content = "Lưu tên"
            Open_Project_Name_Editor()
        Else
            chatActionPanel.Visibility = Visibility.Collapsed
            projectError.Visibility = Visibility.Collapsed
            projectEditorHeading.Text = "Xoá dự án """ & project.Name & """ cùng toàn bộ đoạn chat và bản nháp trong dự án?"
            projectName.Visibility = Visibility.Collapsed
            saveProjectName.Visibility = Visibility.Collapsed
            confirmProjectDelete.Visibility = Visibility.Visible
            projectEditor.Visibility = Visibility.Visible
            projectEditor.BringIntoView()
            cancelProjectAction.Focus()
        End If
    End Sub

    Private Sub Open_Project_Name_Editor()
        chatActionPanel.Visibility = Visibility.Collapsed
        projectError.Visibility = Visibility.Collapsed
        projectName.Visibility = Visibility.Visible
        saveProjectName.Visibility = Visibility.Visible
        confirmProjectDelete.Visibility = Visibility.Collapsed
        projectEditor.Visibility = Visibility.Visible
        projectEditor.BringIntoView()
        projectName.Focus()
        projectName.SelectAll()
    End Sub

    Private Sub Project_Name_KeyDown(sender As Object, e As KeyEventArgs)
        Select Case e.Key
            Case Key.Enter
                e.Handled = True
                Save_Project_Name()
            Case Key.Escape
                e.Handled = True
                Close_Project_Editor()
                addProject.Focus()
        End Select
    End Sub

    Private Sub Save_Project_Name_Click(sender As Object, e As RoutedEventArgs)
        Save_Project_Name()
    End Sub

    Private Sub Save_Project_Name()
        Dim name As String = projectName.Text.Trim()
        Dim spaceId As Guid = currentSpace.Id
        Dim chatId As Guid = currentChat.Id
        Dim saved As ChatArchive
        If editingProjectId = Guid.Empty Then
            Dim project As New ChatWorkspace(name)
            saved = Save_Changes(Sub(data) data.Add_Project(project, msg_error), projectError)
            spaceId = project.Id
            chatId = project.PendingChat.Id
        Else
            saved = Save_Changes(Sub(data) data.Rename_Project(editingProjectId, name, msg_error), projectError)
        End If
        If saved Is Nothing Then
            projectName.Focus()
            Return
        End If
        Close_Project_Editor()
        Open_Saved_History(saved, spaceId, chatId)
        requestInput.Focus()
    End Sub

    Private Sub Delete_Project_Click(sender As Object, e As RoutedEventArgs)
        Dim saved As ChatArchive = Save_Changes(Sub(data) data.Delete_Project(editingProjectId, msg_error), projectError)
        If saved Is Nothing Then Return
        Close_Project_Editor()
        Open_Saved_History(saved, currentSpace.Id, currentChat.Id)
    End Sub

    Private Sub Cancel_Project_Click(sender As Object, e As RoutedEventArgs)
        Close_Project_Editor()
        addProject.Focus()
    End Sub

    Private Sub Close_Project_Editor()
        editingProjectId = Guid.Empty
        projectName.Clear()
        projectError.Visibility = Visibility.Collapsed
        projectEditor.Visibility = Visibility.Collapsed
    End Sub

    Private Sub Show_Item_Menu(sender As Object, e As RoutedEventArgs)
        Dim button As Button = DirectCast(sender, Button)
        button.ContextMenu.PlacementTarget = button
        button.ContextMenu.Placement = Primitives.PlacementMode.Bottom
        button.ContextMenu.IsOpen = True
    End Sub

    Private Sub Begin_Chat_Action(sender As Object, e As RoutedEventArgs)
        Dim command As MenuItem = DirectCast(sender, MenuItem)
        Dim chat As ChatConversation = TryCast(command.DataContext, ChatConversation)
        If chat Is Nothing OrElse Not currentSpace.Chats.Contains(chat) Then Return
        Close_Project_Editor()
        Open_Chat(currentSpace, chat)
        chatActionPanel.Visibility = Visibility.Visible
        chatActionError.Visibility = Visibility.Collapsed
        If CStr(command.Tag) = "Rename" Then
            chatActionHeading.Text = "Tên đoạn chat"
            renameInput.Visibility = Visibility.Visible
            renameInput.Text = chat.Title
            confirmRename.Visibility = Visibility.Visible
            confirmDelete.Visibility = Visibility.Collapsed
            renameInput.Focus()
            renameInput.SelectAll()
        Else
            chatActionHeading.Text = "Xoá đoạn chat này?" & Environment.NewLine & chat.Title
            renameInput.Visibility = Visibility.Collapsed
            confirmRename.Visibility = Visibility.Collapsed
            confirmDelete.Visibility = Visibility.Visible
            cancelChatAction.Focus()
        End If
        chatActionPanel.BringIntoView()
    End Sub

    Private Sub Cancel_Chat_Action(sender As Object, e As RoutedEventArgs)
        chatActionPanel.Visibility = Visibility.Collapsed
        chatHistory.Focus()
    End Sub

    Private Sub Rename_KeyDown(sender As Object, e As KeyEventArgs)
        Select Case e.Key
            Case Key.Enter
                e.Handled = True
                Rename_Chat()
            Case Key.Escape
                e.Handled = True
                chatActionPanel.Visibility = Visibility.Collapsed
                chatHistory.Focus()
        End Select
    End Sub

    Private Sub Rename_Chat_Click(sender As Object, e As RoutedEventArgs)
        Rename_Chat()
    End Sub

    Private Sub Rename_Chat()
        msg_error.Clear()
        Dim title As String = renameInput.Text.Trim()
        If title.Length = 0 Then
            msg_error.Add("Nhập tên đoạn chat.")
            chatActionError.Text = String.Join(Environment.NewLine, msg_error)
            chatActionError.Visibility = Visibility.Visible
            renameInput.Focus()
            Return
        End If
        Dim spaceId As Guid = currentSpace.Id
        Dim chatId As Guid = currentChat.Id
        Dim saved As ChatArchive = Save_Changes(Sub(data) data.Rename_Chat(spaceId, chatId, title, msg_error))
        If saved Is Nothing Then Return
        chatActionPanel.Visibility = Visibility.Collapsed
        Open_Saved_History(saved, spaceId, chatId)
    End Sub

    Private Sub Delete_Chat_Click(sender As Object, e As RoutedEventArgs)
        Dim spaceId As Guid = currentSpace.Id
        Dim chatId As Guid = currentChat.Id
        Dim saved As ChatArchive = Save_Changes(Sub(data) data.Delete_Chat(spaceId, chatId, msg_error))
        If saved Is Nothing Then Return
        chatActionPanel.Visibility = Visibility.Collapsed
        Open_Saved_History(saved, spaceId, Guid.Empty)
    End Sub

    Private Function Save_Changes(change As Action(Of ChatArchive), Optional inlineError As TextBlock = Nothing) As ChatArchive
        Dim saved As ChatArchive = historyStore.Update_History(dirtyDrafts, change, msg_error)
        If saved Is Nothing Then
            If inlineError Is Nothing Then
                Show_History_Error(msg_error)
            Else
                inlineError.Text = String.Join(Environment.NewLine, msg_error)
                inlineError.Visibility = Visibility.Visible
            End If
            Return Nothing
        End If
        dirtyDrafts.Clear()
        storageStatus.Text = "Lịch sử chat được lưu tự động."
        storageStatus.Foreground = DirectCast(FindResource("KCS_TextSecondaryColor"), Brush)
        Return saved
    End Function

    Private Sub Choose_History_Folder(sender As Object, e As RoutedEventArgs)
        msg_error.Clear()
        Try
            Dim selected As String = kcs_common.clsFunc.Get_Select_Path()
            If String.IsNullOrEmpty(selected) Then Return
            selected = ChatStorageLocation.Normalize_Folder(selected)
            Dim openExisting As Boolean = File.Exists(Path.Combine(selected, ChatHistoryStore.HistoryFileName))
            If openExisting AndAlso Not String.Equals(selected, historyStore.CurrentFolder, StringComparison.OrdinalIgnoreCase) Then
                Dim prompt As String = "Đã có lịch sử chat trong thư mục này." & Environment.NewLine & selected &
                                       Environment.NewLine & Environment.NewLine &
                                       "Mở lịch sử này và dùng thư mục cho các lần lưu tiếp theo? Lịch sử hiện tại được giữ ở thư mục cũ."
                Dim choice As MessageBoxResult = MessageBox.Show(Me, prompt, "Chọn nơi lưu chat", MessageBoxButton.YesNo,
                                                                MessageBoxImage.Question, MessageBoxResult.No)
                If choice <> MessageBoxResult.Yes Then Return
            End If
            Switch_History_Folder(selected, openExisting)
        Catch ex As Exception
            msg_error.Add("Không thể chọn thư mục lưu chat." & Environment.NewLine & ex.Message)
            Show_History_Error(msg_error)
        End Try
    End Sub

    Private Sub Switch_History_Folder(selected As String, openExisting As Boolean)
        Dim keepSelection As Boolean = Not openExisting OrElse String.Equals(selected, historyStore.CurrentFolder, StringComparison.OrdinalIgnoreCase)
        Dim saved As ChatArchive = historyStore.Change_Folder(selected, openExisting, dirtyDrafts, msg_error)
        If saved Is Nothing Then
            Show_History_Error(msg_error)
            Return
        End If

        dirtyDrafts.Clear()
        Close_Project_Editor()
        chatActionPanel.Visibility = Visibility.Collapsed
        historyFolderPath.Text = historyStore.CurrentFolder
        storageStatus.Text = "Đã chọn thư mục lưu chat."
        storageStatus.Foreground = DirectCast(FindResource("KCS_TextSecondaryColor"), Brush)
        If keepSelection Then
            Open_Saved_History(saved, currentSpace.Id, currentChat.Id)
        Else
            Open_Saved_History(saved, saved.Personal.Id, saved.Personal.PendingChat.Id)
        End If
    End Sub

    Private Sub Show_History_Error(msg_error As List(Of String))
        Dim message As String = String.Join(Environment.NewLine, msg_error)
        storageStatus.Text = message
        storageStatus.Foreground = DirectCast(FindResource("KCS_DangerDarkColor"), Brush)
        ToastService.Show(Me, message, ToastService.ENUM_ToastType.Error)
    End Sub

    Private Sub Open_Saved_History(saved As ChatArchive, spaceId As Guid, chatId As Guid)
        history = saved
        updatingNavigation = True
        Try
            projectList.ItemsSource = history.Projects
        Finally
            updatingNavigation = False
        End Try

        Dim space As ChatWorkspace = history.Find_Workspace(spaceId)
        If space Is Nothing Then
            Open_Chat(history.Personal, history.Personal.PendingChat)
            Return
        End If
        If space.PendingChat.Id = chatId Then
            Open_Chat(space, space.PendingChat)
            Return
        End If
        Dim chat As ChatConversation = space.Find_Chat(chatId)
        If chat Is Nothing Then
            If space.Chats.Count = 0 Then
                chat = space.PendingChat
            Else
                chat = space.Chats(0)
            End If
        End If
        Open_Chat(space, chat)
    End Sub

    Private Sub Save_Before_Closing(sender As Object, e As CancelEventArgs)
        If e.Cancel Then Return
        If pendingReplyCount > 0 Then
            closeAfterReplies = True
            storageStatus.Text = "Đang chờ lưu phản hồi trước khi đóng…"
            e.Cancel = True
            Return
        End If
        closeAfterReplies = False
        If dirtyDrafts.Count = 0 Then Return
        If Save_Changes(Nothing) IsNot Nothing Then Return
        Dim prompt As String = String.Join(Environment.NewLine, msg_error) & Environment.NewLine &
                               "Bạn có muốn đóng ứng dụng và bỏ các thay đổi bản nháp chưa lưu?"
        Dim choice As MessageBoxResult = MessageBox.Show(Me, prompt, Title, MessageBoxButton.YesNo,
                                                          MessageBoxImage.Warning, MessageBoxResult.No)
        e.Cancel = choice <> MessageBoxResult.Yes
    End Sub

    Private Sub Show_Documents(sender As Object, e As RoutedEventArgs)
        detailsPane.Visibility = Visibility.Visible
        sourceTab.IsSelected = True
    End Sub

    Private Sub Show_Source(sender As Object, e As RoutedEventArgs)
        Dim sourceButton As Button = DirectCast(sender, Button)
        sourceExcerpt.DataContext = sourceButton.DataContext
        sourceExcerpt.Visibility = Visibility.Visible
        detailsPane.Visibility = Visibility.Visible
        sourceTab.IsSelected = True
        sourceExcerpt.BringIntoView()
    End Sub

    Private Sub Show_Progress(sender As Object, e As RoutedEventArgs)
        detailsPane.Visibility = Visibility.Visible
        progressTab.IsSelected = True
    End Sub

    Private Sub Close_Details_Click(sender As Object, e As RoutedEventArgs)
        detailsPane.Visibility = Visibility.Collapsed
    End Sub
End Class
