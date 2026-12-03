Option Strict On

Imports System.IO
Imports System.Text
Imports System.Threading
Imports Microsoft.Win32
Imports Newtonsoft.Json.Linq

Friend NotInheritable Class CodexAccountClient
    Friend ReadOnly Provider As String
    Friend ReadOnly Model As String

    Friend Sub New(Optional provider As String = "ChatGPT", Optional model As String = "")
        If provider <> "ChatGPT" AndAlso provider <> "Claude" Then Throw New ArgumentException("Nhà cung cấp không hợp lệ.")
        If model.Length > 150 OrElse (model.Length > 0 AndAlso Not System.Text.RegularExpressions.Regex.IsMatch(model, "\A[a-zA-Z0-9][a-zA-Z0-9._:/\[\]-]*\z")) Then
            Throw New ArgumentException("Mã model chỉ được chứa chữ, số và các ký tự . _ : / [ ] -")
        End If
        Me.Provider = provider
        Me.Model = model
    End Sub

    Private Const AccountUrl As String = "https://developers.openai.com/codex/cli/"
    Private Const ExecOptions As String =
        "exec --ignore-user-config --skip-git-repo-check --ephemeral --color never " &
        "-c default_permissions=cea-chat -c ""permissions.cea-chat.filesystem={':workspace_roots'='read'}"" " &
        "-c forced_login_method=chatgpt -c model_provider=openai -c approval_policy=never -c web_search=disabled " &
        "-c project_doc_max_bytes=0 --disable shell_tool --disable unified_exec --disable apps --disable plugins " &
        "--disable hooks --disable multi_agent --disable memories --disable view_image --disable image_generation"

    Friend Async Function Is_Signed_In_Async(token As CancellationToken) As Task(Of Boolean)
        If Provider = "Claude" Then
            Dim claudeStatus = Await Run_Codex_Async("auth status", Nothing, Path.GetTempPath(), TimeSpan.FromSeconds(20), token).ConfigureAwait(False)
            If claudeStatus.ExitCode <> 0 Then Return False
            Dim statusData = JObject.Parse(claudeStatus.Output)
            Return CBool(statusData("loggedIn")) AndAlso CStr(statusData("authMethod")) = "claude.ai"
        End If
        Dim result = Await Run_Codex_Async("login status", Nothing, Path.GetTempPath(), TimeSpan.FromSeconds(12), token).ConfigureAwait(False)
        Dim status As String = result.Output & result.Diagnostic
        Return result.ExitCode = 0 AndAlso status.IndexOf("Logged in using ChatGPT", StringComparison.OrdinalIgnoreCase) >= 0
    End Function

    Friend Async Function Sign_In_Async(token As CancellationToken) As Task
        If Await Is_Signed_In_Async(token).ConfigureAwait(False) Then Return
        If Provider = "Claude" Then
            Dim loginInfo As New ProcessStartInfo(Find_Claude(), "auth login") With {
                .UseShellExecute = True, .WorkingDirectory = Path.GetTempPath()
            }
            Using loginProcess As Process = Process.Start(loginInfo)
                Return
            End Using
        End If
        Dim result = Await Run_Codex_Async("login", Nothing, Path.GetTempPath(), TimeSpan.FromMinutes(5), token).ConfigureAwait(False)
        If result.ExitCode <> 0 OrElse Not Await Is_Signed_In_Async(token).ConfigureAwait(False) Then
            Throw New InvalidOperationException("Chưa hoàn tất đăng nhập. Hãy mở lại Đăng nhập ChatGPT và xác nhận trong trình duyệt.")
        End If
    End Function

    Friend Async Function Ask_Async(input As JObject, schema As String, token As CancellationToken,
                                   Optional images As IReadOnlyList(Of ChatAttachment) = Nothing) As Task(Of JObject)
        Dim assemblyDirectory As String = Path.GetDirectoryName(GetType(CodexAccountClient).Assembly.Location)
        Dim resources As String = Path.Combine(assemblyDirectory, "Agents")
        Dim instructions As String = Path.Combine(resources, "CoordinatorInstructions.md")
        Dim schemaFile As String = Path.Combine(resources, schema)
        Dim arguments As String = ExecOptions & " -c ""model_instructions_file=" & instructions & """ --output-schema """ & schemaFile & """ -"
        If Model.Length > 0 Then arguments &= " --model " & Model
        If Provider = "Claude" Then
            Dim schemaJson As String = JObject.Parse(File.ReadAllText(schemaFile)).ToString(Newtonsoft.Json.Formatting.None)
            arguments = "-p --output-format json --no-session-persistence --tools """" --strict-mcp-config --disable-slash-commands " &
                "--setting-sources """" --settings ""{\""disableAllHooks\"":true}"" --permission-mode dontAsk " &
                "--system-prompt-file """ & instructions & """ --json-schema """ & schemaJson.Replace("""", "\""") & """"
            If Model.Length > 0 Then arguments &= " --model " & Model
        End If
        Dim workDirectory As String = Path.Combine(Path.GetTempPath(), "cea-turn-" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(workDirectory)
        Dim temporaryImages As New List(Of String)
        Try
            Dim prompt = input.ToString(Newtonsoft.Json.Formatting.None)
            Dim streamingImages = Provider = "Claude" AndAlso images IsNot Nothing AndAlso images.Count > 0
            If images IsNot Nothing AndAlso images.Count > 0 Then
                Dim blocks As New JArray(JObject.FromObject(New With {.type = "text", .text = prompt}))
                For index As Integer = 0 To images.Count - 1
                    token.ThrowIfCancellationRequested()
                    Dim attachment = images(index)
                    Dim bytes = File.ReadAllBytes(attachment.FilePath)
                    If bytes.LongLength > ChatAttachmentStore.MaximumImageBytes Then Throw New InvalidDataException("Ảnh đính kèm vượt giới hạn 4 MB.")
                    If Provider = "Claude" Then
                        blocks.Add(JObject.FromObject(New With {
                            .type = "text", .text = "Ảnh số " & (index + 1).ToString() & ": " & attachment.Name}))
                        blocks.Add(JObject.FromObject(New With {
                            .type = "image", .source = New With {.type = "base64", .media_type = attachment.ContentType, .data = Convert.ToBase64String(bytes)}}))
                    Else
                        Dim extension = ".png"
                        If attachment.ContentType = "image/jpeg" Then extension = ".jpg"
                        Dim imagePath = Path.Combine(workDirectory, "image-" & (index + 1).ToString() & extension)
                        File.WriteAllBytes(imagePath, bytes)
                        temporaryImages.Add(imagePath)
                        arguments &= " --image """ & imagePath & """"
                    End If
                Next
                If streamingImages Then
                    arguments = arguments.Replace("--output-format json", "--input-format stream-json --output-format stream-json --verbose")
                    Dim userMessage = JObject.FromObject(New With {
                        .type = "user", .message = New With {.role = "user", .content = blocks}})
                    prompt = userMessage.ToString(Newtonsoft.Json.Formatting.None) & Environment.NewLine
                End If
            End If
            Dim result = Await Run_Codex_Async(arguments, prompt, workDirectory,
                                               TimeSpan.FromSeconds(100), token).ConfigureAwait(False)
            If result.ExitCode <> 0 Then
                Dim diagnostic As String = result.Diagnostic.ToLowerInvariant()
                If diagnostic.Contains("usage limit") OrElse diagnostic.Contains("quota") OrElse diagnostic.Contains("429") Then
                    Throw New InvalidOperationException("Tài khoản " & Provider & " đang bị giới hạn lượt dùng. Hãy thử lại sau.")
                End If
                If diagnostic.Contains("401") OrElse diagnostic.Contains("unauthorized") Then
                    Throw New InvalidOperationException("Phiên " & Provider & " đã hết hiệu lực. Hãy đăng nhập lại.")
                End If
                Throw New InvalidOperationException(Provider & " chưa trả được kết quả. Kiểm tra kết nối, đăng nhập, hạn mức và quyền dùng model đã chọn.")
            End If
            Dim response As JObject
            If streamingImages Then
                response = Nothing
                For Each line In result.Output.Split({ControlChars.Cr, ControlChars.Lf}, StringSplitOptions.RemoveEmptyEntries)
                    Dim item = JObject.Parse(line)
                    If CStr(item("type")) = "result" Then response = item
                Next
                If response Is Nothing Then Throw New InvalidDataException("Claude chưa trả kết quả sau khi nhận ảnh.")
            Else
                response = JObject.Parse(result.Output)
            End If
            If Provider = "Claude" Then
                If CBool(response("is_error")) OrElse TryCast(response("structured_output"), JObject) Is Nothing Then
                    Throw New InvalidOperationException("Claude chưa trả được dữ liệu đúng cấu trúc. Kiểm tra model, hạn mức và phiên bản Claude Code.")
                End If
                Return DirectCast(response("structured_output"), JObject)
            End If
            Return response
        Finally
            Try
                For Each imagePath In temporaryImages
                    File.Delete(imagePath)
                Next
                Directory.Delete(workDirectory)
            Catch ex As IOException
                ' The CLI can briefly hold the directory open on exit.
            End Try
        End Try
    End Function

    Private Async Function Run_Codex_Async(arguments As String, input As String, workingDirectory As String,
                                                 timeout As TimeSpan, token As CancellationToken) As Task(Of (ExitCode As Integer, Output As String, Diagnostic As String))
        token.ThrowIfCancellationRequested()
        Dim executable As String
        If Provider = "Claude" Then
            executable = Find_Claude()
        Else
            executable = Find_Codex()
        End If
        Dim info As New ProcessStartInfo(executable, arguments) With {
            .WorkingDirectory = workingDirectory, .UseShellExecute = False, .CreateNoWindow = True,
            .RedirectStandardInput = True, .RedirectStandardOutput = True, .RedirectStandardError = True,
            .StandardOutputEncoding = Encoding.UTF8, .StandardErrorEncoding = Encoding.UTF8
        }
        For Each name As String In {"OPENAI_API_KEY", "CODEX_API_KEY", "CODEX_ACCESS_TOKEN", "OPENAI_BASE_URL",
            "ANTHROPIC_API_KEY", "ANTHROPIC_AUTH_TOKEN", "ANTHROPIC_BASE_URL", "CLAUDE_CODE_OAUTH_TOKEN",
            "CLAUDE_CODE_USE_BEDROCK", "CLAUDE_CODE_USE_VERTEX", "CLAUDE_CODE_USE_FOUNDRY"}
            info.EnvironmentVariables.Remove(name)
        Next

        Using cli As New Process With {.StartInfo = info, .EnableRaisingEvents = True}
            Dim exited As New TaskCompletionSource(Of Boolean)(TaskCreationOptions.RunContinuationsAsynchronously)
            AddHandler cli.Exited, Sub() exited.TrySetResult(True)
            cli.Start()
            Using deadline As CancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(token)
                deadline.CancelAfter(timeout)
                Using registration = deadline.Token.Register(
                    Sub()
                        Run_Codex_Async_Ex_Stop(cli)
                        exited.TrySetCanceled()
                    End Sub)
                    Try
                        Dim outputTask = cli.StandardOutput.ReadToEndAsync()
                        Dim diagnosticTask = cli.StandardError.ReadToEndAsync()
                        If input IsNot Nothing Then
                            Dim bytes As Byte() = New UTF8Encoding(False).GetBytes(input)
                            Await cli.StandardInput.BaseStream.WriteAsync(bytes, 0, bytes.Length, deadline.Token).ConfigureAwait(False)
                        End If
                        cli.StandardInput.Close()
                        Await exited.Task.ConfigureAwait(False)
                        Dim streams = Await Task.WhenAll(outputTask, diagnosticTask).ConfigureAwait(False)
                        deadline.Token.ThrowIfCancellationRequested()
                        Return (cli.ExitCode, streams(0), streams(1))
                    Catch ex As Exception When deadline.IsCancellationRequested
                        token.ThrowIfCancellationRequested()
                        Throw New TimeoutException("Đã hết thời gian chờ " & Provider & ". Bạn có thể gửi lại yêu cầu.")
                    Finally
                        Run_Codex_Async_Ex_Stop(cli)
                    End Try
                End Using
            End Using
        End Using
    End Function

    Private Shared Sub Run_Codex_Async_Ex_Stop(cli As Process)
        Try
            If Not cli.HasExited Then cli.Kill()
        Catch ex As InvalidOperationException
            ' Completion and cancellation can arrive together.
        End Try
    End Sub

    Private Shared Function Find_Codex() As String
        Dim packagePath As String = Find_Codex_Ex_Desktop_Package()
        If packagePath IsNot Nothing Then Return packagePath
        For Each directory As String In If(Environment.GetEnvironmentVariable("PATH"), "").Split(Path.PathSeparator)
            Dim entry As String = directory.Trim().Trim(""""c)
            If entry.Length = 0 OrElse Not Path.IsPathRooted(entry) Then Continue For
            Dim candidate As String = Path.Combine(entry, "codex.exe")
            If File.Exists(candidate) Then Return candidate
        Next
        Dim localBin As String = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin", "codex.exe")
        If File.Exists(localBin) Then Return localBin
        Throw New FileNotFoundException("Cần cài Codex cho Windows hoặc thêm codex.exe vào PATH. Hướng dẫn tại " & AccountUrl)
    End Function

    Private Shared Function Find_Claude() As String
        Dim localPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin", "claude.exe")
        If File.Exists(localPath) Then Return localPath
        For Each directory In If(Environment.GetEnvironmentVariable("PATH"), "").Split(Path.PathSeparator)
            Dim entry = directory.Trim().Trim(""""c)
            If Not Path.IsPathRooted(entry) Then Continue For
            Dim candidate = Path.Combine(entry, "claude.exe")
            If File.Exists(candidate) Then Return candidate
        Next
        Throw New FileNotFoundException("Cần cài Claude Code cho Windows. Hướng dẫn tại https://code.claude.com/docs/en/setup")
    End Function

    Friend Shared Function Get_Models(provider As String) As List(Of String)
        Dim models As New List(Of String) From {"Mặc định"}
        If provider = "Claude" Then
            models.AddRange({"sonnet", "opus", "haiku"})
            Return models
        End If
        Dim codexDirectory = Environment.GetEnvironmentVariable("CODEX_HOME")
        If String.IsNullOrWhiteSpace(codexDirectory) Then codexDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex")
        Dim cache = Path.Combine(codexDirectory, "models_cache.json")
        Try
            If File.Exists(cache) Then
                Dim data = JObject.Parse(File.ReadAllText(cache))
                For Each entry In DirectCast(data("models"), JArray)
                    If CStr(entry("visibility")) <> "list" Then Continue For
                    Dim modelId = CStr(entry("slug"))
                    If Not String.IsNullOrWhiteSpace(modelId) AndAlso Not models.Contains(modelId) Then models.Add(modelId)
                Next
            End If
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is Newtonsoft.Json.JsonException
            ' An editable model field remains available if Codex has no readable catalog.
        End Try
        Return models
    End Function

    Private Shared Function Find_Codex_Ex_Desktop_Package() As String
        Const packages As String = "Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages"
        Using userKey = RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Registry64)
            Using installed = userKey.OpenSubKey(packages)
                If installed Is Nothing Then Return Nothing
                Dim latest As New Version(0, 0)
                Dim exe As String = Nothing
                For Each name As String In installed.GetSubKeyNames()
                    If Not name.StartsWith("OpenAI.Codex_", StringComparison.OrdinalIgnoreCase) OrElse
                       Not name.EndsWith("__2p2nqsd0c76g0", StringComparison.OrdinalIgnoreCase) Then Continue For
                    Dim version As Version = Nothing
                    If Not System.Version.TryParse(name.Split("_"c)(1), version) OrElse version.CompareTo(latest) < 0 Then Continue For
                    Using package = installed.OpenSubKey(name)
                        Dim root As String = TryCast(package?.GetValue("PackageRootFolder"), String)
                        If String.IsNullOrEmpty(root) Then Continue For
                        Dim candidate As String = Path.Combine(root, "app", "resources", "codex.exe")
                        If File.Exists(candidate) Then
                            latest = version
                            exe = candidate
                        End If
                    End Using
                Next
                Return exe
            End Using
        End Using
    End Function
End Class
