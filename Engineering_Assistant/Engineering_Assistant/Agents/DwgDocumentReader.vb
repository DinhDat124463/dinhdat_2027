Option Strict On

Imports System.CodeDom.Compiler
Imports System.IO
Imports System.Threading
Imports Microsoft.CSharp
Imports Newtonsoft.Json.Linq

Friend NotInheritable Class DwgDocumentReader
    Friend Shared Async Function Read_Async(document As ProjectDocument, folder As String, token As CancellationToken) As Task(Of JObject)
        Return Await Task.Run(Function() Read_Async_Ex_Read_Copy(document, folder, token), token).ConfigureAwait(False)
    End Function

    Private Shared Function Read_Async_Ex_Read_Copy(document As ProjectDocument, folder As String, token As CancellationToken) As JObject
        Dim core = Read_Async_Ex_Find_Core_Console()
        If core Is Nothing Then Throw New InvalidOperationException("Bộ đọc DWG cần AutoCAD Core Console 2021–2024 đã được kích hoạt trên máy.")
        Dim cadFolder = Path.GetDirectoryName(core)
        Dim working = Path.Combine(folder, "dwg-" & Guid.NewGuid().ToString("N"))
        Directory.CreateDirectory(working)
        Dim copy = Path.Combine(working, "drawing.dwg")
        File.Copy(document.FilePath, copy)
        File.SetAttributes(copy, FileAttributes.Normal)
        Dim output = Path.Combine(working, "entities.json")
        Dim bridge = Path.Combine(working, "DwgReaderBridge.dll")
        Dim source = Path.Combine(Path.GetDirectoryName(GetType(DwgDocumentReader).Assembly.Location), "Agents", "DwgReaderBridge.cs")
        Using compiler As New CSharpCodeProvider()
            Dim settings As New CompilerParameters With {
                .GenerateExecutable = False, .GenerateInMemory = False, .OutputAssembly = bridge,
                .CompilerOptions = "/optimize+ /platform:x64"
            }
            settings.ReferencedAssemblies.AddRange({
                "System.dll", "System.Core.dll", "System.Web.Extensions.dll",
                Path.Combine(cadFolder, "acdbmgd.dll"), Path.Combine(cadFolder, "accoremgd.dll")})
            Dim compiled = compiler.CompileAssemblyFromFile(settings, source)
            If compiled.Errors.HasErrors Then
                Throw New InvalidOperationException("Chưa nạp được bộ đọc DWG cho phiên bản AutoCAD trên máy. " &
                    String.Join(Environment.NewLine, compiled.Errors.Cast(Of CompilerError)().Where(Function(item) Not item.IsWarning).Select(Function(item) item.ErrorText)))
            End If
        End Using
        Dim script = Path.Combine(working, "read.scr")
        Dim trusted = working.Replace("\", "/")
        File.WriteAllLines(script, {
            "(setvar ""FILEDIA"" 0)",
            "(setvar ""CMDDIA"" 0)",
            "(setvar ""APPAUTOLOAD"" 0)",
            "(setvar ""ACADLSPASDOC"" 0)",
            "(setvar ""TRUSTEDPATHS"" """ & trusted & """)",
            "(setvar ""SECURELOAD"" 2)",
            "(command ""_.NETLOAD"" """ & bridge.Replace("\", "/") & """)",
            "CEA_READ_DWG",
            "_.QUIT",
            "_Y"
        }, New System.Text.UTF8Encoding(False))
        Dim profile = Path.Combine(working, "profile")
        Directory.CreateDirectory(profile)
        Dim arguments = "/i """ & copy & """ /s """ & script & """ /l en-US /readonly /isolate CEA_" &
            Guid.NewGuid().ToString("N") & " """ & profile & """"
        Dim info As New ProcessStartInfo(core, arguments) With {
            .UseShellExecute = False, .CreateNoWindow = True, .WorkingDirectory = working,
            .RedirectStandardInput = True, .RedirectStandardOutput = True, .RedirectStandardError = True
        }
        info.EnvironmentVariables("CEA_DWG_OUTPUT") = output
        Using process As New Process With {.StartInfo = info}
            process.Start()
            process.StandardInput.Close()
            Dim stdout = process.StandardOutput.ReadToEndAsync()
            Dim stderr = process.StandardError.ReadToEndAsync()
            Dim started = DateTime.UtcNow
            Try
                While Not process.WaitForExit(100)
                    token.ThrowIfCancellationRequested()
                    If DateTime.UtcNow - started > TimeSpan.FromMinutes(2) Then
                        Throw New TimeoutException("Đọc DWG quá thời gian chờ. Kiểm tra AutoCAD và thử lại bản vẽ nhỏ hơn.")
                    End If
                End While
                token.ThrowIfCancellationRequested()
                If Not File.Exists(output) Then
                    Throw New InvalidOperationException("AutoCAD chưa đọc được DWG. Kiểm tra tệp còn mở được và AutoCAD đã được kích hoạt trên máy.")
                End If
                Return JObject.Parse(File.ReadAllText(output, System.Text.Encoding.UTF8))
            Finally
                If Not process.HasExited Then process.Kill()
                process.WaitForExit()
                Task.WhenAll(stdout, stderr).GetAwaiter().GetResult()
            End Try
        End Using
    End Function

    Private Shared Function Read_Async_Ex_Find_Core_Console() As String
        Dim root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Autodesk")
        If Not Directory.Exists(root) Then Return Nothing
        Dim installs = Directory.GetDirectories(root, "AutoCAD *").OrderByDescending(Function(path) path, StringComparer.OrdinalIgnoreCase)
        For Each install In installs
            Dim release As Integer
            If Not Integer.TryParse(Path.GetFileName(install).Substring("AutoCAD ".Length), release) OrElse release < 2021 OrElse release > 2024 Then Continue For
            Dim candidate = Path.Combine(install, "accoreconsole.exe")
            If File.Exists(candidate) AndAlso File.Exists(Path.Combine(install, "acdbmgd.dll")) Then Return candidate
        Next
        Return Nothing
    End Function
End Class
