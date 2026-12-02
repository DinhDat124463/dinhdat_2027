Imports System.Globalization
Imports System.Collections.Concurrent
Imports System.IO
Imports System.Text
Imports System.Threading
Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsRCB_SplitData
Imports kcs_rcb_core.clsRCB_SplitWorkerData
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Xử lý chia/mở nhiều dầm bằng 2–4 tiến trình STA độc lập; giữ nguyên lõi dựng/kiểm tra và chỉ ghép kết quả tại caller.</summary>
Public NotInheritable Class clsRCB_SplitWorkers
    ''' <summary>Số worker tối đa khi chuẩn bị mặt đứng và mặt cắt cho lượt chia.</summary>
    Friend Const SplitWorkerCount As Integer = 4

    ''' <summary>Số worker mở dự án tự động theo CPU, tối đa bốn.</summary>
    Friend Shared Function Get_Worker_Count() As Integer
        Return Math.Min(4, Math.Max(2, Environment.ProcessorCount \ 2))
    End Function

    ''' <summary>Executable nằm cạnh đúng core đang nạp; host nạp DLL từ byte không có đường dẫn thì giữ tuần tự, không tìm hoặc gọi KSD.</summary>
    Friend Shared Function Get_Executable() As String
        Dim location = GetType(clsRCB_SplitWorkers).Assembly.Location
        If String.IsNullOrWhiteSpace(location) Then Return Nothing
        Dim filename = "kcs_rcb_split_worker.exe"
        If Not Environment.Is64BitProcess Then filename = "kcs_rcb_split_worker.x86.exe"
        Return Path.Combine(Path.GetDirectoryName(location), filename)
    End Function

    ''' <summary>Giữ tương thích các host chỉ triển khai DLL cũ: thiếu worker thì dùng luồng tuần tự hiện có.</summary>
    Friend Shared Function Is_Available() As Boolean
        Return File.Exists(Get_Executable())
    End Function

    ''' <summary>Phân phối lô chia dầm khi caller đã có bản gốc.</summary>
    Friend Shared Function Run_Batch(beams As List(Of cSTR_Beam), settings As SplitSettings(), renderSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, workerCount As Integer, progress As Action(Of String, Integer, Integer)) As cSTR_RCB_SplitWorkerResponse()
        Return Run_Batch_With_Original(beams, settings, renderSettings, notes, workerCount, progress, Nothing)
    End Function

    ''' <summary>Chụp model và môi trường trước khi giao dầm cho worker, rồi chuẩn bị bản gốc trên luồng gọi.</summary>
    Friend Shared Function Run_Batch_With_Original(beams As List(Of cSTR_Beam), settings As SplitSettings(), renderSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile,
                                                   workerCount As Integer, progress As Action(Of String, Integer, Integer), prepareOriginal As Action) As cSTR_RCB_SplitWorkerResponse()
        Dim requests As New List(Of cSTR_RCB_SplitWorkerRequest)()
        Dim captions As New List(Of String)()
        Dim assemblyId = GetType(clsRCB_SplitWorkers).Assembly.ManifestModule.ModuleVersionId.ToString()
        Dim commonConfig = kcs_common.clsKCS_Config.KCS_Config_Get_to_String()
        For index = 0 To beams.Count - 1
            Dim context As New cSTR_RCB_ScheduleRequest With {
                .Beam = beams(index), .Settings = renderSettings, .Notes = notes,
                .CommonConfig = commonConfig, .Culture = CultureInfo.CurrentCulture.Name}
            Dim request As New cSTR_RCB_SplitWorkerRequest With {
                .RequestId = Guid.NewGuid().ToString("N"), .AssemblyId = assemblyId, .Context = context,
                .Settings = settings(index), .SpaceScale = settings(index).SpaceScale,
                .Language = kcs_common.clsSYS_VAR.SYS_Language, .UICulture = CultureInfo.CurrentUICulture.Name,
                .NumberFormat = DirectCast(CultureInfo.CurrentCulture.NumberFormat.Clone(), NumberFormatInfo),
                .NumberFormatReadOnly = CultureInfo.CurrentCulture.NumberFormat.IsReadOnly}
            requests.Add(request)
            Dim caption As String = "Chia tại trục định vị"
            If settings(index).Method = SplitMethod.Free Then caption = "Chia tự do theo khung"
            captions.Add(beams(index).Name & " — " & caption)
        Next
        Return Run_Batch_Ex_Execute(requests, captions, workerCount, progress, prepareOriginal)
    End Function

    ''' <summary>Dùng chung nhóm pipe để mở dầm; caller đã xác minh snapshot lỗi có thể bỏ payload đó, không gửi hoặc giải mã lặp trong worker.</summary>
    Friend Shared Function Run_Open_Batch(beams As List(Of cSTR_Beam), settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, workerCount As Integer, progress As Action(Of String, Integer, Integer), Optional includeSnapshots As Boolean = True) As cSTR_RCB_SplitWorkerResponse()
        Return Run_Open_Batch_Ex_Create_Requests(beams, Nothing, settings, notes, workerCount, progress, includeSnapshots)
    End Function

    ''' <summary>Mở từng dầm và chuẩn bị khung xem riêng trong một lượt worker; trả theo đúng thứ tự tầng và dầm.</summary>
    Friend Shared Function Run_Open_Preview_Batch(beams As List(Of cSTR_Beam), floors As List(Of cSTR_Floor), settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, progress As Action(Of String, Integer, Integer)) As cSTR_RCB_SplitWorkerResponse()
        Return Run_Open_Batch_Ex_Create_Requests(beams, floors, settings, notes, Get_Worker_Count(), progress, False)
    End Function

    ''' <summary>Chụp môi trường và thông tin tầng nếu cần ghép khung xem riêng tại worker.</summary>
    Private Shared Function Run_Open_Batch_Ex_Create_Requests(beams As List(Of cSTR_Beam), floors As List(Of cSTR_Floor), settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, workerCount As Integer, progress As Action(Of String, Integer, Integer), includeSnapshots As Boolean) As cSTR_RCB_SplitWorkerResponse()
        Dim requests As New List(Of cSTR_RCB_SplitWorkerRequest)()
        Dim captions As New List(Of String)()
        Dim assemblyId = GetType(clsRCB_SplitWorkers).Assembly.ManifestModule.ModuleVersionId.ToString()
        Dim commonConfig = kcs_common.clsKCS_Config.KCS_Config_Get_to_String()
        For index As Integer = 0 To beams.Count - 1
            Dim beam = beams(index)
            Dim saved As cSTR_RCB_SavedDrawing = Nothing
            If includeSnapshots Then saved = beam.SavedDrawing
            Dim previewFloor As cSTR_Floor = Nothing
            If floors IsNot Nothing Then
                Dim floor = floors(index)
                previewFloor = New cSTR_Floor With {.id = floor.id, .Name = floor.Name, .Level = floor.Level}
            End If
            Dim context As New cSTR_RCB_ScheduleRequest With {
                .Beam = beam, .Settings = settings, .Notes = notes,
                .CommonConfig = commonConfig, .Culture = CultureInfo.CurrentCulture.Name}
            requests.Add(New cSTR_RCB_SplitWorkerRequest With {
                .RequestId = Guid.NewGuid().ToString("N"), .AssemblyId = assemblyId, .Context = context,
                .Operation = WorkerOperation.OpenProject, .SavedDrawing = saved, .PreviewFloor = previewFloor,
                .Language = kcs_common.clsSYS_VAR.SYS_Language, .UICulture = CultureInfo.CurrentUICulture.Name,
                .NumberFormat = DirectCast(CultureInfo.CurrentCulture.NumberFormat.Clone(), NumberFormatInfo),
                .NumberFormatReadOnly = CultureInfo.CurrentCulture.NumberFormat.IsReadOnly})
            captions.Add("Mở dầm " & beam.Name)
        Next
        Return Run_Batch_Ex_Execute(requests, captions, workerCount, progress)
    End Function

    ''' <summary>Phân phối động các yêu cầu đã chụp trên caller; task chỉ trao đổi chuỗi, native được đọc trên đúng luồng nhận kết quả.</summary>
    Private Shared Function Run_Batch_Ex_Execute(requests As List(Of cSTR_RCB_SplitWorkerRequest), captions As List(Of String), workerCount As Integer, progress As Action(Of String, Integer, Integer), Optional prepareOriginal As Action = Nothing) As cSTR_RCB_SplitWorkerResponse()
        If requests.Count = 0 Then Return New cSTR_RCB_SplitWorkerResponse() {}
        Dim frames = requests.Select(Function(request) clsRCB_SplitWire.Write(request)).ToArray()
        Dim assemblyId = GetType(clsRCB_SplitWorkers).Assembly.ManifestModule.ModuleVersionId.ToString()
        Dim responses(requests.Count - 1) As String
        Dim results(requests.Count - 1) As cSTR_RCB_SplitWorkerResponse
        Dim readyPreviews As New ConcurrentQueue(Of Integer)()
        Dim readDuringBatch As Boolean = requests(0).PreviewFloor IsNot Nothing
        Dim nextIndex As Integer = -1
        Dim completed As Integer = 0
        Dim stateLock As New Object()
        Dim states(requests.Count - 1) As String
        Dim tasks As New List(Of Task)()
        Dim actualCount = Math.Min(requests.Count, Math.Min(SplitWorkerCount, Math.Max(2, workerCount)))
        For workerIndex = 0 To actualCount - 1
            tasks.Add(Task.Run(
                Sub()
                    Dim worker As Process = Nothing
                    Try
                        While True
                            Dim index = Interlocked.Increment(nextIndex)
                            If index >= requests.Count Then Exit While
                            Dim response As String = Nothing
                            SyncLock stateLock
                                states(index) = captions(index) & ": đang chuẩn bị…"
                            End SyncLock
                            'Một lần khởi động lại nếu pipe/tiến trình lỗi; lỗi nghiệp vụ không dựng lại hoặc bỏ kiểm tra.
                            For attempt = 0 To 1
                                Try
                                    If worker Is Nothing Then worker = Run_Batch_Ex_Start(assemblyId)
                                    Using writer As New StreamWriter(worker.StandardInput.BaseStream, New UTF8Encoding(False), 65536, True)
                                        writer.WriteLine(frames(index))
                                    End Using
                                    response = Run_Batch_Ex_Read(worker, TimeSpan.FromMinutes(15), requests(index).RequestId, Sub(message)
                                        SyncLock stateLock
                                            states(index) = captions(index) & ": " & message
                                        End SyncLock
                                    End Sub)
                                    Exit For
                                Catch ex As Exception
                                    Run_Batch_Ex_Stop(worker)
                                    worker = Nothing
                                    If attempt = 1 Then
                                        Dim failed As New cSTR_RCB_SplitWorkerResponse With {.RequestId = requests(index).RequestId, .AssemblyId = assemblyId}
                                        If requests(index).Context.Beam IsNot Nothing Then failed.BeamId = requests(index).Context.Beam.id
                                        failed.msg_error.Add("Không chạy được worker xử lý dầm: " & ex.Message)
                                        response = clsRCB_SplitWire.Write(failed)
                                    End If
                                End Try
                            Next
                            responses(index) = response
                            frames(index) = Nothing
                            If readDuringBatch Then readyPreviews.Enqueue(index)
                            SyncLock stateLock
                                states(index) = Nothing
                                Interlocked.Increment(completed)
                            End SyncLock
                        End While
                    Finally
                        Run_Batch_Ex_Stop(worker)
                    End Try
                End Sub))
        Next
        Dim running = tasks.ToArray()
        Dim reported As String = Nothing
        Try
            'Renderer bản gốc ở luồng gọi, từng worker đang dựng trên STA của tiến trình riêng.
            prepareOriginal?.Invoke()
            Do
                Dim finished = Task.WaitAll(running, 100)
                Dim readyIndex As Integer
                While readyPreviews.TryDequeue(readyIndex)
                    results(readyIndex) = Run_Batch_Ex_Read_Response(requests(readyIndex), responses(readyIndex))
                    responses(readyIndex) = Nothing
                End While
                Dim current As Integer
                Dim message As String
                SyncLock stateLock
                    current = completed
                    Dim active = states.Where(Function(value) Not String.IsNullOrEmpty(value)).ToArray()
                    message = String.Join(Environment.NewLine, active)
                    If message.Length > 0 Then message &= Environment.NewLine
                    message &= "Đã hoàn tất " & current.ToString() & "/" & requests.Count.ToString() & " dầm"
                End SyncLock
                If message <> reported Then
                    If progress IsNot Nothing Then progress(message, current, requests.Count)
                    reported = message
                End If
                If finished Then Exit Do
            Loop
        Catch
            'Dựng bản gốc hoặc callback lỗi thì dừng giao thêm dầm và chờ từng worker đóng kênh.
            Interlocked.Exchange(nextIndex, requests.Count)
            Try
                Task.WaitAll(running)
            Catch ex As AggregateException
                'Giữ lỗi gốc để caller báo; các task đã kết thúc và đóng đúng tiến trình sở hữu.
            End Try
            Throw
        End Try
        If Not readDuringBatch Then
            For index = 0 To results.Length - 1
                results(index) = Run_Batch_Ex_Read_Response(requests(index), responses(index))
                responses(index) = Nothing
            Next
        End If
        Return results
    End Function

    ''' <summary>Đọc và xác thực dữ liệu native trên luồng điều phối; danh sách vẫn theo thứ tự yêu cầu dù worker hoàn tất sớm hơn.</summary>
    Private Shared Function Run_Batch_Ex_Read_Response(request As cSTR_RCB_SplitWorkerRequest, frame As String) As cSTR_RCB_SplitWorkerResponse
        Dim response = clsRCB_SplitWire.Read(Of cSTR_RCB_SplitWorkerResponse)(frame)
        Dim expectedId As Integer = 0
        If request.Context.Beam IsNot Nothing Then expectedId = request.Context.Beam.id
        If response.RequestId <> request.RequestId OrElse response.AssemblyId <> request.AssemblyId OrElse response.BeamId <> expectedId Then Throw New InvalidOperationException("Kết quả worker không khớp dầm/DLL được yêu cầu.")
        If response.msg_error.Count > 0 Then
            response.Result = Nothing
            response.OpenResult = Nothing
        End If
        Return response
    End Function

    ''' <summary>Mở đúng executable worker ẩn, xác minh DLL bằng bắt tay trước khi gửi model; đọc stderr nền để không nghẽn pipe.</summary>
    Private Shared Function Run_Batch_Ex_Start(assemblyId As String) As Process
        Dim parentId = Process.GetCurrentProcess().Id
        Dim start As New ProcessStartInfo(Get_Executable(), parentId.ToString(CultureInfo.InvariantCulture)) With {
            .UseShellExecute = False, .CreateNoWindow = True, .WindowStyle = ProcessWindowStyle.Hidden,
            .RedirectStandardInput = True, .RedirectStandardOutput = True, .RedirectStandardError = True,
            .StandardOutputEncoding = New UTF8Encoding(False), .StandardErrorEncoding = New UTF8Encoding(False)}
        Dim worker As New Process With {.StartInfo = start}
        Try
            worker.Start()
            Dim drainErrors = worker.StandardError.ReadToEndAsync()
            Dim ready = clsRCB_SplitWire.Read(Of cSTR_RCB_SplitWorkerResponse)(Run_Batch_Ex_Read(worker, TimeSpan.FromSeconds(30)))
            If ready.RequestId <> "ready" OrElse ready.AssemblyId <> assemblyId OrElse ready.ProcessId <> worker.Id Then Throw New InvalidOperationException("Worker chia đang nạp sai phiên bản core.")
            Return worker
        Catch
            Run_Batch_Ex_Stop(worker)
            Throw
        End Try
    End Function

    ''' <summary>Đọc một frame có giới hạn chờ, không chặn Dispatcher hoặc giữ khóa renderer trong tiến trình cha.</summary>
    Private Shared Function Run_Batch_Ex_Read(worker As Process, timeout As TimeSpan, Optional requestId As String = Nothing, Optional report As Action(Of String) = Nothing) As String
        Dim watch = Stopwatch.StartNew()
        Do
            Dim remaining = timeout - watch.Elapsed
            If remaining <= TimeSpan.Zero Then Throw New TimeoutException("Worker chia vượt thời gian chờ trả kết quả.")
            Dim pending = worker.StandardOutput.ReadLineAsync()
            If Not pending.Wait(remaining) Then Throw New TimeoutException("Worker chia vượt thời gian chờ trả kết quả.")
            Dim frame = pending.Result
            If frame Is Nothing Then Throw New InvalidOperationException("Worker chia đã dừng trước khi trả kết quả.")
            If Not frame.StartsWith("RCB_PROGRESS|", StringComparison.Ordinal) Then Return frame
            Dim prefix = "RCB_PROGRESS|" & requestId & "|"
            If requestId Is Nothing OrElse Not frame.StartsWith(prefix, StringComparison.Ordinal) Then Throw New InvalidOperationException("Tiến độ chia không khớp yêu cầu hiện hành.")
            If report IsNot Nothing Then report(frame.Substring(prefix.Length))
        Loop
    End Function

    ''' <summary>Đóng pipe để worker tự thoát; chỉ kết thúc đúng tiến trình do lượt chia này tạo nếu còn giữ tài nguyên.</summary>
    Private Shared Sub Run_Batch_Ex_Stop(worker As Process)
        If worker Is Nothing Then Return
        Try
            If Not worker.HasExited Then
                worker.StandardInput.Close()
                If Not worker.WaitForExit(2000) Then
                    worker.Kill()
                    worker.WaitForExit(2000)
                End If
            End If
        Catch ex As InvalidOperationException
            'Tiến trình chưa khởi động hoặc đã thoát khi đóng kênh.
        Catch ex As IOException
            If Not worker.HasExited Then worker.Kill()
        Finally
            worker.Dispose()
        End Try
    End Sub

    ''' <summary>Điểm vào STA ẩn dùng chung cho chia/mở dầm, nhận môi trường từ caller và không mở form hoặc lưu dự án.</summary>
    Public Shared Function Run_Worker(parentId As Integer) As Integer
        Using parentWatch As New Timer(Sub(state) Run_Worker_Ex_Check_Parent(parentId), Nothing, 1000, 1000)
            kcs_common.clsKCS_Config.KCS_Config_Default()
            Using input As New StreamReader(Console.OpenStandardInput(), New UTF8Encoding(False)), output As New StreamWriter(Console.OpenStandardOutput(), New UTF8Encoding(False)) With {.AutoFlush = True}
                Dim ready As New cSTR_RCB_SplitWorkerResponse With {
                    .RequestId = "ready", .AssemblyId = GetType(clsRCB_SplitWorkers).Assembly.ManifestModule.ModuleVersionId.ToString(), .ProcessId = Process.GetCurrentProcess().Id}
                output.WriteLine(clsRCB_SplitWire.Write(ready))
                While True
                    Dim line = input.ReadLine()
                    If line Is Nothing Then Return 0
                    Dim response = Run_Worker_Ex_Process(line, Sub(requestId, message) output.WriteLine("RCB_PROGRESS|" & requestId & "|" & message))
                    output.WriteLine(clsRCB_SplitWire.Write(response))
                End While
            End Using
        End Using
        Return 0
    End Function

    ''' <summary>Khôi phục môi trường dầm rồi gọi đúng hàm lõi; trả nguyên danh sách lỗi, không giữ kết quả dở giữa hai yêu cầu.</summary>
    Private Shared Function Run_Worker_Ex_Process(line As String, Optional report As Action(Of String, String) = Nothing) As cSTR_RCB_SplitWorkerResponse
        Dim response As New cSTR_RCB_SplitWorkerResponse With {
            .AssemblyId = GetType(clsRCB_SplitWorkers).Assembly.ManifestModule.ModuleVersionId.ToString(), .ProcessId = Process.GetCurrentProcess().Id}
        Dim oldCulture = CultureInfo.CurrentCulture
        Dim oldUICulture = CultureInfo.CurrentUICulture
        Try
            Dim request = clsRCB_SplitWire.Read(Of cSTR_RCB_SplitWorkerRequest)(line)
            response.RequestId = request.RequestId
            If request.Context.Beam IsNot Nothing Then response.BeamId = request.Context.Beam.id
            If request.AssemblyId <> response.AssemblyId Then Throw New InvalidOperationException("Yêu cầu chia dùng phiên bản core khác worker.")
            Dim culture As New CultureInfo(request.Context.Culture, False)
            If request.NumberFormat Is Nothing Then Throw New InvalidOperationException("Thiếu định dạng số của môi trường chia dầm.")
            culture.NumberFormat = request.NumberFormat
            If request.NumberFormatReadOnly Then culture.NumberFormat = NumberFormatInfo.ReadOnly(culture.NumberFormat)
            CultureInfo.CurrentCulture = culture
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(request.UICulture)
            kcs_common.clsSYS_VAR.SYS_Language = request.Language
            Using context As New clsRCB_RenderContext(request.Context.Settings, request.Context.Notes, request.Context.CommonConfig, request.Context)
                If request.Operation = WorkerOperation.OpenProject Then
                    request.Context.Beam.SavedDrawing = request.SavedDrawing
                    If report IsNot Nothing Then
                        Dim message As String = "Đang kiểm tra snapshot hoặc dựng lại bản vẽ..."
                        If request.PreviewFloor IsNot Nothing Then message = "Đang dựng bản vẽ và chuẩn bị khung xem riêng..."
                        report(request.RequestId, message)
                    End If
                    Dim result As cSTR_RCB_OpenBeamResult = Nothing
                    Dim beam = request.Context.Beam
                    If clsRCB_ProjectOpen.Try_Prepare_Beam(beam, request.Context.Settings, request.Context.Notes, result, response.msg_error, request.PreviewFloor) Then
                        If request.PreviewFloor IsNot Nothing AndAlso result.SinglePreview Is Nothing Then
                            If report IsNot Nothing Then report(request.RequestId, "Đang chuẩn bị khung xem riêng...")
                            If Not clsRCB_ProjectOpen.Try_Prepare_Single_Preview(request.PreviewFloor, beam, result, response.msg_error) Then Return response
                        End If
                        response.OpenResult = result
                    End If
                ElseIf request.Operation = WorkerOperation.Split Then
                    request.Settings.SpaceScale = request.SpaceScale
                    Dim result As SplitResult = Nothing
                    If clsRCB_SplitDrawing.Try_Split_Ex_Worker(request, result, response.msg_error, Sub(message)
                        If report IsNot Nothing Then report(request.RequestId, message)
                    End Sub) Then response.Result = result
                Else
                    Throw New InvalidOperationException("Loại công việc worker không hợp lệ.")
                End If
            End Using
        Catch ex As Exception
            response.Result = Nothing
            response.OpenResult = Nothing
            response.msg_error.Add(ex.Message)
        Finally
            CultureInfo.CurrentCulture = oldCulture
            CultureInfo.CurrentUICulture = oldUICulture
        End Try
        Return response
    End Function

    ''' <summary>Worker tự thoát nếu tiến trình sở hữu đã đóng, tránh để tác vụ dựng nặng mồ côi sau khi Main kết thúc.</summary>
    Private Shared Sub Run_Worker_Ex_Check_Parent(parentId As Integer)
        If parentId <= 0 Then Return
        Try
            Using parent = Process.GetProcessById(parentId)
                If parent.HasExited Then Environment.Exit(0)
            End Using
        Catch ex As ArgumentException
            Environment.Exit(0)
        End Try
    End Sub
End Class
