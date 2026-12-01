Option Strict On

Imports System.ComponentModel
Imports System.IO
Imports System.Threading
Imports System.Xml
Imports kcs_common_wpf

Public Class CivilEngineeringAssistant
    Private ReadOnly historyStore As ChatStorageLocation
    Private ReadOnly coordinator As IChatCoordinator
    Private ReadOnly aiSettingsPath As String
    Private ReadOnly windowLifetime As New CancellationTokenSource()
    Private ReadOnly dirtyDrafts As New Dictionary(Of Guid, String)
    Private history As ChatArchive
    Private ReadOnly sampleData As XmlElement
    Private ReadOnly msg_error As New List(Of String)

    Private currentSpace As ChatWorkspace
    Private currentChat As ChatConversation
    Private updatingNavigation As Boolean
    Private editingProjectId As Guid
    Private pendingReplyCount As Integer
    Private ReadOnly pendingChats As New HashSet(Of Guid)
    Private closeAfterReplies As Boolean

    Public Sub New()
        Me.New(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CivilEngineeringAssistant"))
    End Sub

    Friend Sub New(historyDirectory As String)
        Me.New(historyDirectory, New ChatGptCoordinator())
    End Sub

    Friend Sub New(historyDirectory As String, coordinator As IChatCoordinator)
        Me.coordinator = coordinator
        InitializeComponent()
        aiSettingsPath = Path.Combine(historyDirectory, "ai-settings.json")
        Load_AI_Settings()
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

    Private Sub Start_Personal_Chat(sender As Object, e As RoutedEventArgs)
        Open_Chat(history.Personal, history.Personal.PendingChat)
        requestInput.Focus()
    End Sub

    Private Sub Start_Project_Chat(sender As Object, e As RoutedEventArgs)
        Dim project = TryCast(DirectCast(sender, FrameworkElement).DataContext, ChatWorkspace)
        If project Is Nothing Then Return
        Open_Chat(project, project.PendingChat)
        requestInput.Focus()
    End Sub

    Private Sub Select_Project_Chat(sender As Object, e As SelectionChangedEventArgs)
        e.Handled = True
        If updatingNavigation Then Return
        Dim list = DirectCast(sender, ListBox)
        Dim project = TryCast(list.DataContext, ChatWorkspace)
        Dim chat = TryCast(list.SelectedItem, ChatConversation)
        If project Is Nothing OrElse chat Is Nothing OrElse chat Is currentChat Then Return
        Open_Chat(project, chat)
    End Sub

    Private Sub Select_Chat(sender As Object, e As SelectionChangedEventArgs)
        If updatingNavigation Then Return
        Dim chat As ChatConversation = TryCast(chatHistory.SelectedItem, ChatConversation)
        If chat IsNot Nothing AndAlso chat IsNot currentChat Then Open_Chat(history.Personal, chat)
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

            chatHistory.ItemsSource = history.Personal.Chats
            chatHistory.SelectedIndex = -1
            For Each project In history.Projects
                project.SelectedChat = Nothing
                If project Is space Then
                    project.IsExpanded = True
                    If chat IsNot space.PendingChat Then project.SelectedChat = chat
                End If
            Next
            If space Is history.Personal AndAlso chat IsNot space.PendingChat Then
                chatHistory.SelectedItem = chat
                chatHistory.ScrollIntoView(chat)
            End If

            messageList.ItemsSource = chat.Messages
            chatTitle.Text = If(String.IsNullOrWhiteSpace(chat.Title), "Cuộc trò chuyện mới", chat.Title)
            requestInput.Text = chat.Draft
            requestInput.CaretIndex = requestInput.Text.Length
            Open_Chat_Ex_Place_Composer(chat.Messages.Count = 0)
        Finally
            updatingNavigation = False
        End Try

        Update_Reply_Indicator()
        conversationScroll.ScrollToEnd()
    End Sub

    Private Sub Update_Reply_Indicator()
        If currentChat IsNot Nothing AndAlso pendingChats.Contains(currentChat.Id) Then
            replyIndicator.Visibility = Visibility.Visible
        Else
            replyIndicator.Visibility = Visibility.Collapsed
        End If
    End Sub

    Private Sub Use_Suggestion(sender As Object, e As RoutedEventArgs)
        requestInput.Text = CStr(DirectCast(sender, Button).Tag)
        requestInput.CaretIndex = requestInput.Text.Length
        requestInput.Focus()
    End Sub

    Private Sub Open_Chat_Ex_Show_Scope(space As ChatWorkspace)
        scopeTitle.Text = space.Name
        emptyHistory.Visibility = Visibility.Collapsed
        If history.Personal.Chats.Count = 0 Then emptyHistory.Visibility = Visibility.Visible
        historyHeading.Text = "CHAT CÁ NHÂN"

        If space Is history.Personal Then
            scopeIcon.Text = ChrW(&HE77B)
            showDocuments.Visibility = Visibility.Collapsed
            addProjectPdf.Visibility = Visibility.Collapsed
        Else
            scopeIcon.Text = ChrW(&HE8B7)
            showDocuments.Visibility = Visibility.Visible
            addProjectPdf.Visibility = Visibility.Visible
        End If

        projectPdfList.ItemsSource = space.Documents
        If space.IsExampleProject Then
            documentList.DataContext = sampleData
            documentList.Visibility = Visibility.Visible
            emptyDocuments.Visibility = Visibility.Collapsed
        Else
            documentList.DataContext = Nothing
            documentList.Visibility = Visibility.Collapsed
            emptyDocuments.Visibility = Visibility.Visible
            If space.Documents.Count > 0 Then emptyDocuments.Visibility = Visibility.Collapsed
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
            welcomeHeading.Visibility = Visibility.Visible
            Grid.SetRow(composer, 0)
            Grid.SetRowSpan(composer, 2)
        Else
            welcomeHeading.Visibility = Visibility.Collapsed
            Grid.SetRow(composer, 1)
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
        Dim selectedCoordinator As IChatCoordinator = coordinator
        Try
            If TypeOf coordinator Is ChatGptCoordinator Then
                selectedCoordinator = New ChatGptCoordinator(Get_AI_Provider(), Get_AI_Model())
                Save_AI_Settings()
            End If
        Catch ex As Exception
            msg_error.Clear()
            msg_error.Add(ex.Message)
            Show_History_Error(msg_error)
            Return
        End Try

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
        pendingChats.Add(chatId)
        Update_Reply_Indicator()
        conversationScroll.ScrollToEnd()
        Try
            Await Send_Message_Async_Ex_Receive_Reply(request, originFolder, spaceId, selectedCoordinator)
        Finally
            pendingReplyCount -= 1
            pendingChats.Remove(chatId)
            Update_Reply_Indicator()
            If pendingReplyCount = 0 AndAlso closeAfterReplies Then Close()
        End Try
    End Function

    Private Async Function Send_Message_Async_Ex_Receive_Reply(request As CoordinatorRequest, originFolder As String,
                                                              spaceId As Guid, selectedCoordinator As IChatCoordinator) As Task
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        Dim recorded As ChatMessage = Nothing
        Try
            Dim answer As CoordinatorReply = Await selectedCoordinator.Process_Message_Async(request, windowLifetime.Token)
            If answer IsNot Nothing AndAlso answer.InReplyTo = request.CurrentMessage.Id AndAlso answer.Errors.Count > 0 Then
                msg_error.AddRange(answer.Errors)
            ElseIf answer Is Nothing OrElse answer.InReplyTo <> request.CurrentMessage.Id OrElse String.IsNullOrWhiteSpace(answer.Text) Then
                msg_error.Add("Agent trả về phản hồi thiếu nội dung hoặc sai mã tin gốc.")
            Else
                Dim reply As New ChatMessage(answer.Text, role:=ChatMessage.AssistantRole, inReplyTo:=answer.InReplyTo, agentName:=answer.AgentName)
                Dim store As New ChatHistoryStore(originFolder)
                recorded = Await Task.Run(Function() store.Save_Reply(spaceId, request.ChatId, reply, msg_error))
            End If
        Catch ex As Exception
            msg_error.Add("Không thể nhận phản hồi từ agent điều phối." & Environment.NewLine & ex.Message)
        End Try
        If msg_error.Count > 0 Then
            closeAfterReplies = False
            Show_History_Error(msg_error)
            Return
        End If
        If recorded Is Nothing OrElse Not String.Equals(historyStore.CurrentFolder, originFolder, StringComparison.OrdinalIgnoreCase) Then Return
        Dim chat As ChatConversation = history.Find_Workspace(spaceId)?.Find_Chat(request.ChatId)
        If chat Is Nothing Then Return

        Dim followReply As Boolean = chat Is currentChat AndAlso conversationScroll.VerticalOffset >= conversationScroll.ScrollableHeight - 1
        chat.Record_Reply(recorded)
        If followReply Then conversationScroll.ScrollToEnd()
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
        If chat Is Nothing Then Return
        Dim space = history.Personal
        If Not space.Chats.Contains(chat) Then space = history.Projects.FirstOrDefault(Function(project) project.Chats.Contains(chat))
        If space Is Nothing Then Return
        Close_Project_Editor()
        Open_Chat(space, chat)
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
        Dim expandedProjects = New HashSet(Of Guid)(history.Projects.Where(Function(project) project.IsExpanded).Select(Function(project) project.Id))
        For Each project In saved.Projects
            project.IsExpanded = expandedProjects.Contains(project.Id)
        Next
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
        Try
            Save_AI_Settings()
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            msg_error.Clear()
            msg_error.Add("Không lưu được lựa chọn AI. " & ex.Message)
            Show_History_Error(msg_error)
            e.Cancel = True
            Return
        End Try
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

    Private Async Sub Sign_In_ChatGPT(sender As Object, e As RoutedEventArgs)
        If Not TypeOf coordinator Is ChatGptCoordinator Then Return
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        chatGptLogin.IsEnabled = False
        Dim provider = Get_AI_Provider()
        storageStatus.Text = "Đang kiểm tra phiên đăng nhập " & provider & "…"
        Try
            Save_AI_Settings()
            Dim account As New CodexAccountClient(provider, Get_AI_Model())
            Await account.Sign_In_Async(windowLifetime.Token)
            If Await account.Is_Signed_In_Async(windowLifetime.Token) Then
                storageStatus.Text = "Đã kết nối bằng tài khoản " & provider & "."
            Else
                storageStatus.Text = "Hoàn tất đăng nhập trong cửa sổ " & provider & " vừa mở, sau đó gửi tin."
            End If
            storageStatus.Foreground = DirectCast(FindResource("KCS_TextSecondaryColor"), Brush)
        Catch ex As OperationCanceledException When windowLifetime.IsCancellationRequested
            Return
        Catch ex As Exception
            msg_error.Add(ex.Message)
            Show_History_Error(msg_error)
        Finally
            chatGptLogin.IsEnabled = True
        End Try
    End Sub

    Private Function Get_AI_Provider() As String
        Return CStr(DirectCast(aiProvider.SelectedItem, ComboBoxItem).Content)
    End Function

    Private Function Get_AI_Model() As String
        Dim model = TryCast(aiModel.SelectedItem, String)
        If String.IsNullOrEmpty(model) Then Return String.Empty
        If model = "Mặc định" Then Return String.Empty
        Return model
    End Function

    Private Sub Select_AI_Provider(sender As Object, e As SelectionChangedEventArgs)
        If aiModel Is Nothing OrElse chatGptLoginText Is Nothing Then Return
        Dim provider = Get_AI_Provider()
        aiModel.ItemsSource = CodexAccountClient.Get_Models(provider)
        aiModel.SelectedIndex = 0
        chatGptLoginText.Text = "Đăng nhập"
        chatGptLogin.ToolTip = "Đăng nhập tài khoản " & provider & " bằng công cụ chính thức của nhà cung cấp."
    End Sub

    Private Sub Load_AI_Settings()
        Select_AI_Provider(Nothing, Nothing)
        Try
            If Not File.Exists(aiSettingsPath) Then Return
            Dim settings = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(aiSettingsPath))
            If CStr(settings("provider")) = "Claude" Then aiProvider.SelectedIndex = 1
            Dim model = CStr(settings("model"))
            If Not String.IsNullOrEmpty(model) Then
                Dim models = DirectCast(aiModel.ItemsSource, List(Of String))
                If Not models.Contains(model) Then
                    models.Add(model)
                    aiModel.Items.Refresh()
                End If
                aiModel.SelectedItem = model
            End If
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is Newtonsoft.Json.JsonException
            ' Start with the default selection when saved preferences cannot be read.
        End Try
    End Sub

    Private Sub Save_AI_Settings()
        Directory.CreateDirectory(Path.GetDirectoryName(aiSettingsPath))
        Dim settings = Newtonsoft.Json.Linq.JObject.FromObject(New With {.provider = Get_AI_Provider(), .model = Get_AI_Model()})
        File.WriteAllText(aiSettingsPath, settings.ToString(), New System.Text.UTF8Encoding(False))
    End Sub

    Protected Overrides Sub OnClosed(e As EventArgs)
        windowLifetime.Cancel()
        windowLifetime.Dispose()
        MyBase.OnClosed(e)
    End Sub

    Private Sub Add_Project_Pdf(sender As Object, e As RoutedEventArgs)
        msg_error.Clear()
        If currentSpace Is history.Personal Then Return
        Dim spaceId As Guid = currentSpace.Id
        Try
            Dim selected As String = kcs_common.clsFunc.Get_Open_File_Dialog("Hồ sơ dự án PDF", "pdf")
            If String.IsNullOrEmpty(selected) Then Return
            Dim saved = Save_Changes(Sub(archive) archive.Add_Document(spaceId, selected, msg_error))
            If saved IsNot Nothing Then Open_Saved_History(saved, spaceId, currentChat.Id)
        Catch ex As Exception
            msg_error.Add("Không thể thêm PDF vào dự án." & Environment.NewLine & ex.Message)
            Show_History_Error(msg_error)
        End Try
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
