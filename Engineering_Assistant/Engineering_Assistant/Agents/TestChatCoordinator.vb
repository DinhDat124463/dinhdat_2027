Option Strict On

Imports System.Globalization
Imports System.Text
Imports System.Threading

Friend NotInheritable Class TestChatCoordinator
    Implements IChatCoordinator

    Public Async Function Process_Message_Async(request As CoordinatorRequest,
                                                cancellationToken As CancellationToken) As Task(Of CoordinatorReply) Implements IChatCoordinator.Process_Message_Async
        ' Leave time to switch chats while exercising the same asynchronous contract as a live agent.
        Await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken).ConfigureAwait(False)

        Dim response As New StringBuilder()
        response.AppendLine("Đã nhận «" & request.CurrentMessage.Text & "».")
        response.AppendLine()
        If request.Scope = "personal" Then
            response.AppendLine("Phạm vi · Chat cá nhân")
        Else
            response.AppendLine("Phạm vi · Dự án " & request.ProjectName)
        End If
        response.Append("Lịch sử trước tin này · " & request.History.Count.ToString() & " tin")

        Const previewCount As Integer = 3
        If request.History.Count > previewCount Then response.Append(" (trích 3 tin gần nhất)")
        Dim recentMessages = request.History.Skip(Math.Max(0, request.History.Count - previewCount))
        For Each message As ChatMessage In recentMessages
            Dim speaker As String = "Bạn"
            If message.Role = ChatMessage.AssistantRole Then speaker = "Trợ lý"
            response.AppendLine()
            response.Append(speaker & " — " & Process_Message_Async_Ex_Excerpt(message.Text))
        Next
        Return New CoordinatorReply(request.CurrentMessage.Id, response.ToString())
    End Function

    Private Shared Function Process_Message_Async_Ex_Excerpt(text As String) As String
        Dim firstLine As String = text.Split({ControlChars.Cr, ControlChars.Lf}, 2)(0)
        Dim characters As New StringInfo(firstLine)
        If characters.LengthInTextElements > 96 Then Return characters.SubstringByTextElements(0, 96) & "…"
        If firstLine.Length < text.Length Then Return firstLine & "…"
        Return firstLine
    End Function
End Class
