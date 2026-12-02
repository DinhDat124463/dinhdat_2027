Imports System.Globalization
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Chuẩn bị native/cache từng dầm khi mở dự án bằng cùng pipeline hiện có, cô lập renderer trong các worker STA.</summary>
Public NotInheritable Class clsRCB_ProjectOpen
    ''' <summary>Nạp snapshot còn khớp tại STA điều phối và chuẩn bị khung xem riêng cùng lượt dựng lại của các dầm được giao cho nhóm worker.</summary>
    Public Shared Function Try_Prepare_Previews(floors As List(Of cSTR_Floor), settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, ByRef results As List(Of cSTR_RCB_OpenBeamResult), msg_error As List(Of String), progress As Action(Of String, Integer, Integer)) As Boolean
        Dim beams As New List(Of cSTR_Beam)()
        Dim previewFloors As New List(Of cSTR_Floor)()
        For Each floor In floors
            For Each beam In floor.Beams
                beams.Add(beam)
                previewFloors.Add(floor)
            Next
        Next
        Return Try_Prepare_Ex_Run(beams, previewFloors, settings, notes, results, msg_error, progress)
    End Function

    ''' <summary>Nạp snapshot hợp lệ tại caller, phân phối các dầm còn thiếu cho worker; giữ thứ tự và trả Nothing nếu bất kỳ dầm nào lỗi.</summary>
    Public Shared Function Try_Prepare(beams As List(Of cSTR_Beam), settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, ByRef results As List(Of cSTR_RCB_OpenBeamResult), msg_error As List(Of String), Optional progress As Action(Of String, Integer, Integer) = Nothing) As Boolean
        Return Try_Prepare_Ex_Run(beams, Nothing, settings, notes, results, msg_error, progress)
    End Function

    ''' <summary>Xác minh snapshot trước, ghép kết quả worker theo đúng thứ tự nguồn và chỉ trả khi cả lô thành công.</summary>
    Private Shared Function Try_Prepare_Ex_Run(beams As List(Of cSTR_Beam), floors As List(Of cSTR_Floor), settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, ByRef results As List(Of cSTR_RCB_OpenBeamResult), msg_error As List(Of String), progress As Action(Of String, Integer, Integer)) As Boolean
        msg_error.Clear()
        results = Nothing
        Try
            Dim prepared = Enumerable.Repeat(Of cSTR_RCB_OpenBeamResult)(Nothing, beams.Count).ToList()
            Dim pending As New List(Of Integer)()
            For index = 0 To beams.Count - 1
                If progress IsNot Nothing Then progress("Đang kiểm tra snapshot dầm " & beams(index).Name & "...", index, beams.Count)
                Dim rendered As cSTR_RCB_RenderResult = Nothing
                Dim entry As cSTR_RCB_PreviewCacheEntry = Nothing
                Dim restored As Boolean = False
                If beams(index).RBSInput Is Nothing Then restored = clsRCB_SavedDrawing.Try_Read(beams(index), settings, notes, rendered, entry)
                If restored Then
                    prepared(index) = New cSTR_RCB_OpenBeamResult With {.Model = clsRCB_Project.Clone_Model(beams(index).Model), .Entry = entry, .Restored = True}
                Else
                    pending.Add(index)
                End If
            Next
            If pending.Count > 1 AndAlso clsRCB_SplitWorkers.Is_Available() Then
                Dim pendingBeams = pending.Select(Function(index) beams(index)).ToList()
                Dim responses As clsRCB_SplitWorkerData.cSTR_RCB_SplitWorkerResponse()
                If floors Is Nothing Then
                    responses = clsRCB_SplitWorkers.Run_Open_Batch(pendingBeams, settings, notes, clsRCB_SplitWorkers.Get_Worker_Count(), progress, False)
                Else
                    Dim pendingFloors = pending.Select(Function(index) floors(index)).ToList()
                    responses = clsRCB_SplitWorkers.Run_Open_Preview_Batch(pendingBeams, pendingFloors, settings, notes, progress)
                End If
                For index = 0 To responses.Length - 1
                    Dim beamIndex = pending(index)
                    If responses(index).msg_error.Count > 0 Then
                        For Each message In responses(index).msg_error
                            msg_error.Add("Dầm " & beams(beamIndex).Name & ": " & message)
                        Next
                    ElseIf responses(index).OpenResult Is Nothing Then
                        msg_error.Add("Worker chưa trả đủ bản vẽ dầm " & beams(beamIndex).Name & ".")
                    ElseIf floors IsNot Nothing AndAlso responses(index).OpenResult.SinglePreview Is Nothing Then
                        msg_error.Add("Worker chưa trả đủ khung xem riêng dầm " & beams(beamIndex).Name & ".")
                    Else
                        prepared(beamIndex) = responses(index).OpenResult
                    End If
                Next
            Else
                For Each index In pending
                    If progress IsNot Nothing Then progress("Đang chuẩn bị bản vẽ dầm " & beams(index).Name & "...", index, beams.Count)
                    Dim beam = clsRCB_SplitWire.Read(Of cSTR_Beam)(clsRCB_SplitWire.Write(beams(index)))
                    beam.SavedDrawing = beams(index).SavedDrawing
                    Dim result As cSTR_RCB_OpenBeamResult = Nothing
                    SyncLock clsFunc_RCB.Render_Lock
                        Using context As New clsRCB_RenderContext(settings, notes)
                            If Not Try_Prepare_Beam(beam, settings, notes, result, msg_error) Then Return False
                        End Using
                    End SyncLock
                    prepared(index) = result
                    If progress IsNot Nothing Then progress("Đã chuẩn bị bản vẽ dầm " & beam.Name, index + 1, beams.Count)
                Next
            End If
            If msg_error.Count > 0 Then Return False
            results = prepared
            Return True
        Catch ex As Exception
            msg_error.Add("Không chuẩn bị được bản vẽ khi mở dự án: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Xử lý một bản sao dầm trong ngữ cảnh renderer riêng; snapshot lỗi dùng lại lõi chuẩn hóa/dựng/kiểm tra hiện có.</summary>
    Friend Shared Function Try_Prepare_Beam(beam As cSTR_Beam, settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, ByRef result As cSTR_RCB_OpenBeamResult, msg_error As List(Of String), Optional previewFloor As cSTR_Floor = Nothing) As Boolean
        msg_error.Clear()
        result = Nothing
        Dim rendered As cSTR_RCB_RenderResult = Nothing
        Dim entry As cSTR_RCB_PreviewCacheEntry = Nothing
        Dim singlePreview As cSTR_RCB_PreviewCacheEntry = Nothing
        Dim restored As Boolean = False
        If beam.RBSInput IsNot Nothing Then
            If Not clsFunc_RBS.Try_Render_Record(beam, notes, rendered, msg_error) Then Return False
            entry = New cSTR_RCB_PreviewCacheEntry With {.Drawing = rendered.Drawing, .PreviewDrawing = rendered.PreviewDrawing, .Bounds = rendered.Bounds}
        Else
            restored = clsRCB_SavedDrawing.Try_Read(beam, settings, notes, rendered, entry)
            If Not restored Then
                clsFunc_RCB.Normalize_Input(beam.Model)
                clsRCB_BarSelection.Normalize_Standard_Stations(beam.Model)
                If Not clsFunc_RCB.Try_Render_Beam(beam.Model, settings, notes, rendered, msg_error) Then Return False
            End If
        End If
        If beam.RBSInput Is Nothing AndAlso Not restored Then
            Dim cache As New clsRCB_PreviewCache()
            Dim floor = previewFloor
            If floor Is Nothing Then floor = New cSTR_Floor With {.id = 0}
            floor.Beams.Add(beam)
            If Not cache.Try_Prepare_Beam_With_Preview(floor, beam, rendered, singlePreview, msg_error) Then Return False
            Dim key = floor.id.ToString(CultureInfo.InvariantCulture) & ":" & beam.id.ToString(CultureInfo.InvariantCulture)
            entry = cache.Get_Beam_Entries(floor)(key)
        End If
        result = New cSTR_RCB_OpenBeamResult With {.Model = beam.Model, .Entry = entry, .Restored = restored}
        If previewFloor IsNot Nothing Then result.SinglePreview = singlePreview
        Return True
    End Function

    ''' <summary>Ghép khung một dầm từ hình cục bộ đã kiểm tra và thông tin tầng thật qua cùng pipeline cache của Main.</summary>
    Friend Shared Function Try_Prepare_Single_Preview(floor As cSTR_Floor, beam As cSTR_Beam, result As cSTR_RCB_OpenBeamResult, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        floor.Beams.Add(beam)
        Dim cache As New clsRCB_PreviewCache()
        If Not cache.Try_Restore_Beam(floor, beam, result.Entry, msg_error) Then Return False
        Dim drawing As kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData = Nothing
        If Not cache.Try_Render(floor, drawing, msg_error) Then Return False
        result.SinglePreview = cache.Get_Drawing_Entry(drawing)
        Return True
    End Function
End Class
