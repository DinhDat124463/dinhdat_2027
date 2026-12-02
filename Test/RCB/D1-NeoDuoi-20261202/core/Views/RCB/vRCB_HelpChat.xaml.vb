Imports System.ComponentModel
Imports System.Diagnostics
Imports System.Threading
Imports System.Threading.Tasks
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Documents
Imports System.Windows.Input
Imports Newtonsoft.Json.Linq

''' <summary>Hiển thị câu trả lời và các mục nguồn từ danh mục Markdown RCB.</summary>
Public Class vRCB_HelpChat
    ''' <summary>Bỏ qua kết quả lượt hỏi khi cửa sổ đã đóng.</summary>
    Private ReadOnly _lifetime As New CancellationTokenSource()

    ''' <summary>Phiên ChatGPT được ứng dụng cấp riêng cho cửa sổ này.</summary>
    Private ReadOnly _session As IRCB_HelpChatSession

    ''' <summary>Trạng thái chờ người dùng hoàn tất đăng nhập trong trình duyệt.</summary>
    Private _loginPending As Boolean

    ''' <summary>Chặn hai thao tác tài khoản hoặc lượt hỏi cùng làm việc với một phiên.</summary>
    Private _busy As Boolean
    Private _searchContext As New clsRCB_HelpWebsite.Search_Context()

    ''' <summary>Khởi tạo giao diện, để nội dung hỏi đáp chỉ khả dụng sau khi đăng nhập.</summary>
    Public Sub New(session As IRCB_HelpChatSession)
        _session = session
        InitializeComponent()
        AddHandler _session.Notification, AddressOf Session_Notification
        Refresh_Account_View()
    End Sub

    ''' <summary>Khôi phục trạng thái đăng nhập đã lưu ở lần mở trước.</summary>
    Private Async Sub vRCB_HelpChat_Loaded(sender As Object, e As RoutedEventArgs)
        If _busy OrElse _lifetime.IsCancellationRequested Then Return
        _busy = True
        Refresh_Account_View("Đang kiểm tra tài khoản…")
        Dim token As CancellationToken = _lifetime.Token
        Dim msg_error As New List(Of String)
        Await _session.Connect(msg_error)
        If token.IsCancellationRequested Then Return
        _busy = False
        Refresh_Account_View(String.Join(Environment.NewLine, msg_error))
    End Sub

    ''' <summary>Đăng nhập, hủy lần đăng nhập đang chờ hoặc đăng xuất tài khoản của Hỏi đáp.</summary>
    Private Async Sub btnAccount_Click(sender As Object, e As RoutedEventArgs)
        If _busy OrElse _lifetime.IsCancellationRequested Then Return
        _busy = True
        Refresh_Account_View("Đang kết nối ChatGPT…")
        Dim token As CancellationToken = _lifetime.Token
        Dim msg_error As New List(Of String)
        Try
            If Not Await _session.Connect(msg_error) OrElse token.IsCancellationRequested Then Return
            If _loginPending Then
                If Await _session.Cancel_Login(msg_error) Then _loginPending = False
            ElseIf _session.IsSignedIn Then
                If Await _session.Logout(msg_error) AndAlso Not token.IsCancellationRequested Then
                    pnlConversation.Children.Clear()
                    _searchContext = New clsRCB_HelpWebsite.Search_Context()
                End If
            Else
                Dim authUrl As String = Await _session.Start_Login(msg_error)
                If Not token.IsCancellationRequested AndAlso Not String.IsNullOrWhiteSpace(authUrl) Then
                    _loginPending = True
                    Open_With_Windows(authUrl, "Không mở được trình duyệt để đăng nhập ChatGPT.")
                End If
            End If
        Finally
            If Not token.IsCancellationRequested Then
                _busy = False
                Refresh_Account_View(String.Join(Environment.NewLine, msg_error))
            End If
        End Try
    End Sub

    ''' <summary>Nhận hoàn tất đăng nhập từ luồng Codex và đọc kết quả trên Dispatcher của View.</summary>
    Private Sub Session_Notification(message As JObject)
        If CStr(message("method")) <> "account/login/completed" OrElse _lifetime.IsCancellationRequested Then Return
        Dispatcher.BeginInvoke(New Action(Async Sub()
                                              If _lifetime.IsCancellationRequested Then Return
                                              _loginPending = False
                                              Try
                                                  Await _session.Refresh_Account()
                                                  If Not _lifetime.IsCancellationRequested Then Refresh_Account_View()
                                              Catch ex As Exception
                                                  If Not _lifetime.IsCancellationRequested Then Refresh_Account_View("Chưa xác nhận được đăng nhập ChatGPT. Hãy thử lại.")
                                              End Try
                                          End Sub))
    End Sub

    ''' <summary>Đồng bộ trạng thái nút tài khoản và ô hỏi đáp với phiên thực tế.</summary>
    Private Sub Refresh_Account_View(Optional status As String = Nothing)
        pnlQuestionControls.IsEnabled = _session.IsSignedIn AndAlso Not _busy AndAlso Not _loginPending
        btnAccount.IsEnabled = Not _busy
        If _loginPending Then
            btnAccount.Content = "Hủy đăng nhập"
            lblAccount.Text = "Hoàn tất đăng nhập trong trình duyệt."
        ElseIf _session.IsSignedIn Then
            btnAccount.Content = "Đăng xuất"
            lblAccount.Text = _session.AccountLabel
        Else
            btnAccount.Content = "Đăng nhập ChatGPT"
            lblAccount.Text = "Đăng nhập để hỏi về RCB."
        End If
        If Not String.IsNullOrWhiteSpace(status) Then lblAccount.Text = status
    End Sub


    ''' <summary>Trả lời từ các mục Markdown liên quan và hiển thị tên mục đã dẫn chứng.</summary>
    Private Async Function Show_Exchange(question As String) As Task
        If Not pnlQuestionControls.IsEnabled Then Return
        _busy = True
        Refresh_Account_View()
        Dim token As CancellationToken = _lifetime.Token
        Dim msg_error As New List(Of String)
        pnlConversation.Children.Add(Show_Exchange_Ex_Create_Bubble(question, HorizontalAlignment.Right, "KCS_LightPrimaryColor"))
        pnlConversation.Children.Add(New FrameworkElement With {.Height = 8})
        Dim reply As Border = Show_Exchange_Ex_Create_Bubble("Đang đọc hướng dẫn và tổng hợp câu trả lời…", HorizontalAlignment.Stretch, "KCS_BGLightColor")
        pnlConversation.Children.Add(reply)
        pnlConversation.Children.Add(New FrameworkElement With {.Height = 10})
        scrConversation.ScrollToEnd()

        Try
            Dim answer As clsRCB_HelpWebsite.Answer = Await clsRCB_HelpWebsite.Find_Answer(question, _session, _searchContext, msg_error, token)
            If token.IsCancellationRequested Then Return
            Dim content As StackPanel = DirectCast(reply.Child, StackPanel)
            Dim text As TextBlock = DirectCast(content.Children(0), TextBlock)
            If answer Is Nothing Then
                text.Inlines.Clear()
                If msg_error.Count > 0 Then
                    text.Inlines.Add(New Run(String.Join(Environment.NewLine, msg_error)))
                    text.Inlines.Add(New LineBreak())
                End If
                text.Inlines.Add(New Run("Tôi chưa tìm thấy câu trả lời cho phần này, vui lòng truy cập để hỏi trực tiếp HTKT "))
                Dim supportUrl As New Uri("https://support.ketcausoft.com/")
                Show_Exchange_Ex_Add_Link(text, supportUrl.AbsoluteUri, supportUrl)
            Else
                text.Text = If(answer.Body, String.Empty)
                For Each title As String In answer.Local_Sources
                    Dim sourceText As New TextBlock With {
                        .Text = clsRCB_HelpWebsite.Verified_Markdown_Source_Name & " · " & title,
                        .TextWrapping = TextWrapping.Wrap, .Margin = New Thickness(0, 5, 0, 0)}
                    sourceText.SetResourceReference(TextBlock.ForegroundProperty, "KCS_TextSecondaryColor")
                    content.Children.Add(sourceText)
                Next
                If answer.Show_Structural_Referral Then
                    If String.IsNullOrWhiteSpace(answer.Body) Then
                        Show_Exchange_Ex_Add_Forum_Referral(text)
                    Else
                        Dim forum As New TextBlock With {.TextWrapping = TextWrapping.Wrap, .Margin = New Thickness(0, 8, 0, 0)}
                        Show_Exchange_Ex_Add_Forum_Referral(forum)
                        content.Children.Add(forum)
                    End If
                End If
            End If
            reply.BringIntoView(New Rect(0, 0, 1, 1))
        Catch ex As OperationCanceledException When token.IsCancellationRequested
            Return
        Finally
            If Not token.IsCancellationRequested Then
                _busy = False
                Refresh_Account_View()
            End If
        End Try
    End Function

    ''' <summary>Hiện lời nhắn cố định về tính toán kết cấu kèm liên kết diễn đàn.</summary>
    Private Sub Show_Exchange_Ex_Add_Forum_Referral(text As TextBlock)
        text.Inlines.Add(New Run("Hỏi đáp RCB chỉ hỗ trợ xử lý lỗi và hướng dẫn sử dụng phần mềm. Nếu có câu hỏi về tính toán kết cấu, bạn có thể đăng câu hỏi trên "))
        Dim forum As New Uri("https://www.ketcausoft.com/forum/forum-threads/cac-phan-mem-phuc-vu-cong-tac-thiet-ke")
        Show_Exchange_Ex_Add_Link(text, "diễn đàn KetcauSoft", forum)
        text.Inlines.Add(New Run("."))
    End Sub

    ''' <summary>Thêm liên kết do RCB xác định, mở trong trình duyệt mặc định.</summary>
    Private Sub Show_Exchange_Ex_Add_Link(text As TextBlock, label As String, address As Uri)
        Dim link As New Hyperlink(New Run(label)) With {.NavigateUri = address}
        AddHandler link.RequestNavigate, AddressOf GuideLink_RequestNavigate
        text.Inlines.Add(link)
    End Sub


    ''' <summary>Tạo khối chữ tự xuống dòng với màu nền từ theme KCS.</summary>
    Private Function Show_Exchange_Ex_Create_Bubble(copy As String, alignment As HorizontalAlignment, brushKey As String) As Border
        Dim text As New TextBlock With {.Text = copy, .TextWrapping = TextWrapping.Wrap}
        text.SetResourceReference(TextBlock.ForegroundProperty, "KCS_TextPrimaryColor")
        Dim content As New StackPanel With {.Margin = New Thickness(12, 8, 12, 8)}
        content.Children.Add(text)
        Dim bubble As New Border With {
            .HorizontalAlignment = alignment,
            .CornerRadius = New CornerRadius(8),
            .Child = content
        }
        bubble.SetResourceReference(Border.BackgroundProperty, brushKey)
        Return bubble
    End Function

    ''' <summary>Gửi câu hỏi đã nhập bằng nút Gửi.</summary>
    Private Async Sub btnSend_Click(sender As Object, e As RoutedEventArgs)
        Await Send_Question()
    End Sub

    ''' <summary>Gửi câu hỏi khi người dùng nhấn Enter trong ô nhập.</summary>
    Private Async Sub txtQuestion_KeyDown(sender As Object, e As KeyEventArgs)
        If e.Key <> Key.Enter Then Return
        e.Handled = True
        Await Send_Question()
    End Sub

    ''' <summary>Bỏ qua câu hỏi rỗng và trả lại tiêu điểm về ô nhập sau khi gửi.</summary>
    Private Async Function Send_Question() As Task
        Dim question As String = txtQuestion.Text.Trim()
        If question.Length = 0 Then Return
        txtQuestion.Clear()
        Await Show_Exchange(question)
        If IsVisible Then txtQuestion.Focus()
    End Function

    ''' <summary>Mở liên kết hỗ trợ trong trình duyệt mặc định.</summary>
    Private Sub GuideLink_RequestNavigate(sender As Object, e As Navigation.RequestNavigateEventArgs)
        e.Handled = True
        Open_With_Windows(e.Uri.AbsoluteUri, "Không mở được bài hướng dẫn.")
    End Sub

    ''' <summary>Mở tệp hoặc URL qua Windows Shell để hệ điều hành chọn ứng dụng mặc định.</summary>
    Private Sub Open_With_Windows(target As String, errorMessage As String)
        Try
            Using launched As Process = Process.Start(New ProcessStartInfo(target) With {.UseShellExecute = True})
            End Using
        Catch ex As Win32Exception
            kcs_common_wpf.ToastService.Show(Me, errorMessage, kcs_common_wpf.ToastService.ENUM_ToastType.Error)
        End Try
    End Sub


    ''' <summary>Đặt vị trí ban đầu và theo dõi cửa sổ chính khi cửa sổ hỏi đáp còn mở.</summary>
    Protected Overrides Sub OnSourceInitialized(e As EventArgs)
        MyBase.OnSourceInitialized(e)
        If Owner Is Nothing Then Return
        AddHandler Owner.LocationChanged, AddressOf Owner_BoundsChanged
        AddHandler Owner.SizeChanged, AddressOf Owner_BoundsChanged
        AddHandler Owner.StateChanged, AddressOf Owner_BoundsChanged
        AddHandler Owner.DpiChanged, AddressOf Owner_BoundsChanged
        Position_At_Owner_Corner()
    End Sub

    ''' <summary>Bỏ theo dõi cửa sổ chính khi đóng hỏi đáp.</summary>
    Protected Overrides Sub OnClosed(e As EventArgs)
        If Owner IsNot Nothing Then
            RemoveHandler Owner.LocationChanged, AddressOf Owner_BoundsChanged
            RemoveHandler Owner.SizeChanged, AddressOf Owner_BoundsChanged
            RemoveHandler Owner.StateChanged, AddressOf Owner_BoundsChanged
            RemoveHandler Owner.DpiChanged, AddressOf Owner_BoundsChanged
        End If
        _lifetime.Cancel()
        RemoveHandler _session.Notification, AddressOf Session_Notification
        _session.Dispose()
        _lifetime.Dispose()
        MyBase.OnClosed(e)
    End Sub

    ''' <summary>Cập nhật góc neo khi vị trí, kích thước, trạng thái hoặc DPI của RCB thay đổi.</summary>
    Private Sub Owner_BoundsChanged(sender As Object, e As EventArgs)
        Position_At_Owner_Corner()
    End Sub

    ''' <summary>Neo vào vùng nội dung của RCB bằng tọa độ màn hình quy đổi sang đơn vị WPF.</summary>
    Private Sub Position_At_Owner_Corner()
        If Owner Is Nothing OrElse Owner.WindowState = WindowState.Minimized Then Return
        Dim ownerContent As FrameworkElement = TryCast(Owner.Content, FrameworkElement)
        If ownerContent Is Nothing Then Return
        Dim source As PresentationSource = PresentationSource.FromVisual(ownerContent)
        If source Is Nothing OrElse source.CompositionTarget Is Nothing Then Return

        Dim lowerRight As New Point(ownerContent.ActualWidth, ownerContent.ActualHeight)
        Dim screenPoint As Point = ownerContent.PointToScreen(lowerRight)
        Dim position As Point = source.CompositionTarget.TransformFromDevice.Transform(screenPoint)
        Left = position.X - Width
        Top = position.Y - Height
    End Sub


    ''' <summary>Đóng cửa sổ hỏi đáp.</summary>
    Private Sub btnClose_Click(sender As Object, e As RoutedEventArgs)
        Close()
    End Sub
End Class
