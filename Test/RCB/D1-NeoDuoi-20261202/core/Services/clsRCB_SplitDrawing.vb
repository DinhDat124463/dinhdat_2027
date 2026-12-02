Imports System.Windows
Imports kcs_common.clsFunc_JSON
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR
Imports kcs_rcb_core.clsRCB_SplitData
Imports kcs_rcb_core.clsRCB_SplitWorkerData

''' <summary>Giữ bản gốc để đối chiếu, chia hình dọc theo chiều dài thép tối thiểu và xếp các đoạn kèm mặt cắt vào khung dùng chung theo thứ tự dầm.</summary>
Partial Public NotInheritable Class clsRCB_SplitDrawing
    ''' <summary>Khoảng nới cố định mỗi cạnh bounds, mm mô hình, không nhân tỷ lệ.</summary>
    Private Const BoundsPadding As Double = 100D
    Private Const MinimumSteelPieceLength As Double = 100D
    Private Const PreparedPartCacheLimit As Integer = 96
    ''' <summary>Cạnh ô vuông căn góc trên giấy, mm; cũng là khoảng hở cố định giữa hai bounds liên tiếp.</summary>
    Private Const CornerSizeOnPaper As Double = 5D

    ''' <summary>Nhận B/H mm ở tỷ lệ 1:1 và tỷ lệ khung tên độc lập; kiểm tra vùng quy đổi bằng tỷ lệ dựng hình hiện hành rồi trả thiết lập giấy để lưu, không thay tỷ lệ vẽ dầm.</summary>
    Public Shared Function Try_Create_Settings_From_Title_Block(width As Decimal, height As Decimal, titleBlockScale As Integer, drawingScale As Integer, ByRef result As SplitSettings, msg_error As List(Of String), Optional arrangement As SplitArrangement = SplitArrangement.Elevation_Then_Sections, Optional maxRows As Integer = 2) As Boolean
        msg_error.Clear()
        result = Nothing
        If titleBlockScale <= 0 Then
            msg_error.Add("Mẫu số tỷ lệ quy đổi của không gian vẽ phải là số nguyên lớn hơn 0.")
            Return False
        End If
        Dim candidate As SplitSettings = Nothing
        Try
            If Not Try_Create_Settings_From_Space(width * titleBlockScale, height * titleBlockScale, drawingScale, candidate, msg_error, arrangement, maxRows) Then Return False
        Catch ex As OverflowException
            msg_error.Add("Kích thước không gian vẽ sau khi quy đổi quá lớn.")
            Return False
        End Try
        candidate.B = width
        candidate.H = height
        candidate.Scale = titleBlockScale
        result = candidate
        Return True
    End Function

    ''' <summary>Chuyển không gian vẽ mm mô hình sang thiết lập lõi, giữ cách xếp/số dòng do caller chọn; dùng tỷ lệ dựng hiện hành, lề 0 và không sửa cấu hình nguồn.</summary>
    Public Shared Function Try_Create_Settings_From_Space(width As Decimal, height As Decimal, drawingScale As Integer, ByRef result As SplitSettings, msg_error As List(Of String), Optional arrangement As SplitArrangement = SplitArrangement.Elevation_Then_Sections, Optional maxRows As Integer = 2) As Boolean
        msg_error.Clear()
        result = Nothing
        If drawingScale <= 0 Then
            msg_error.Add("Tỷ lệ dựng hình hiện hành phải lớn hơn 0.")
            Return False
        End If
        Dim candidate As New SplitSettings With {.B = width / drawingScale, .H = height / drawingScale, .Scale = drawingScale, .Margin = 0D, .Arrangement = Get_Split_Arrangement(arrangement), .MaxRows = maxRows}
        If Not Validate(candidate, msg_error) Then Return False
        result = candidate
        Return True
    End Function

    ''' <summary>Đọc B/H mm mô hình từ cấu hình ứng dụng cho Main và CAD, đồng thời giữ mẫu số tỷ lệ khung riêng.</summary>
    Friend Shared Function Try_Create_Settings_From_Drawing_Space(stored As SplitSettings, drawingScale As Integer, ByRef result As SplitSettings, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        result = Nothing
        If stored Is Nothing Then stored = SplitSettings.Create_Drawing_Space_Default()
        If stored.Scale <= 0 Then
            msg_error.Add("Mẫu số tỷ lệ khung phải là số nguyên lớn hơn 0.")
            Return False
        End If
        Dim frameScale = stored.Get_Drawing_Space_Scale(drawingScale)
        If Not Try_Create_Settings_From_Space(stored.B, stored.H, frameScale, result, msg_error, stored.Arrangement, SplitSettings.AutomaticRowLimit) Then Return False
        result.SpaceScale = frameScale
        result.Place_Full_In_Frame = True
        result.Method = stored.Method
        Return True
    End Function

    ''' <summary>Kiểm tra kích thước vùng, tỷ lệ, lề, cách xếp và số dòng trước khi dựng hoặc lưu; trả lỗi qua msg_error.</summary>
    Public Shared Function Validate(settings As SplitSettings, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        If settings Is Nothing Then
            msg_error.Add("Chưa có thiết lập chia dầm.")
            Return False
        End If
        If settings.Scale <= 0 Then msg_error.Add("Tỷ lệ phải lớn hơn 0.")
        If settings.B <= 0D OrElse settings.H <= 0D Then msg_error.Add("B và H phải lớn hơn 0.")
        If settings.Margin < 0D Then msg_error.Add("Lề không được âm.")
        If Not [Enum].IsDefined(GetType(SplitMethod), settings.Method) Then msg_error.Add("Cách chia dầm không hợp lệ.")
        If settings.B <= 2D * settings.Margin OrElse settings.H <= 2D * settings.Margin Then msg_error.Add("Kích thước vùng phải lớn hơn tổng hai lề.")
        If Not [Enum].IsDefined(GetType(SplitArrangement), settings.Arrangement) Then msg_error.Add("Cách sắp xếp bản vẽ không hợp lệ.")
        If settings.MaxRows < 1 Then msg_error.Add("Số dòng tối đa phải là số nguyên lớn hơn 0.")
        If settings.Scale > 0 Then
            Dim inset = Math.Max(CDbl(settings.Margin * settings.Scale), CornerSizeOnPaper * settings.Scale)
            Dim usableWidth = CDbl(settings.B * settings.Scale) - 2D * inset
            Dim usableHeight = CDbl(settings.H * settings.Scale) - 2D * inset
            If usableWidth <= 2D * BoundsPadding OrElse usableHeight <= 2D * BoundsPadding Then
                msg_error.Add("Vùng dùng được sau khi chừa ô góc phải rộng và cao hơn 200 mm để nới bounds 100 mm mỗi cạnh.")
            End If
        End If
        Return msg_error.Count = 0
    End Function

    ''' <summary>Giữ nguyên primitive bản gốc và xếp các vùng của mỗi dầm cùng hàng bên phải. Bỏ qua dầm lỗi, trả lý do qua msg_error; True khi có ít nhất một dầm thành công.</summary>
    ''' <param name="originalDrawing">Primitive toàn tầng từ cache Main, giữ nguyên tọa độ hiện có. Nothing thì dựng bản gốc bằng bộ ghép tầng hiện có và thiết lập tường minh.</param>
    Public Shared Function Try_Split(floor As cSTR_Floor, settings As SplitSettings, renderSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, ByRef result As SplitResult, msg_error As List(Of String), Optional progress As Action(Of String, Integer, Integer) = Nothing, Optional originalDrawing As KCS_DrawingObjectData = Nothing) As Boolean
        Return Try_Split(floor, settings, renderSettings, notes, result, msg_error, progress, originalDrawing, Nothing)
    End Function

    ''' <summary>Chuẩn bị cả phương án khung thử khi Main yêu cầu; caller xác nhận trước khi nhận các dầm có đề xuất.</summary>
    Friend Shared Function Try_Split(floor As cSTR_Floor, settings As SplitSettings, renderSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, ByRef result As SplitResult, msg_error As List(Of String), progress As Action(Of String, Integer, Integer), originalDrawing As KCS_DrawingObjectData, frameOffers As Dictionary(Of Integer, Decimal), Optional getOriginal As Func(Of KCS_DrawingObjectData) = Nothing) As Boolean
        Return Try_Split_Ex_Run_With_Settings(floor, settings, renderSettings, notes, result, msg_error, progress, originalDrawing, clsRCB_SplitWorkers.SplitWorkerCount, Nothing, frameOffers, getOriginal:=getOriginal)
    End Function

    ''' <summary>Dùng cùng lõi chia cho tuần tự và nhóm tiến trình; nhận kết quả theo thứ tự nguồn rồi mới ghép hàng, không công bố dữ liệu worker đang dựng.</summary>
    Friend Shared Function Try_Split_Ex_Run(floor As cSTR_Floor, settings As SplitSettings, renderSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, ByRef result As SplitResult, msg_error As List(Of String), progress As Action(Of String, Integer, Integer), originalDrawing As KCS_DrawingObjectData, workerCount As Integer) As Boolean
        Return Try_Split_Ex_Run_With_Settings(floor, settings, renderSettings, notes, result, msg_error, progress, originalDrawing, workerCount, Nothing)
    End Function

    ''' <summary>Chạy cùng pipeline chia/worker/bố trí với thiết lập chung hoặc thiết lập đã nhận riêng từng dầm; không thay dữ liệu hoặc bỏ kiểm tra.</summary>
    Private Shared Function Try_Split_Ex_Run_With_Settings(floor As cSTR_Floor, settings As SplitSettings, renderSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, ByRef result As SplitResult, msg_error As List(Of String), progress As Action(Of String, Integer, Integer), originalDrawing As KCS_DrawingObjectData, workerCount As Integer, settingsByBeam As Dictionary(Of Integer, SplitSettings), Optional frameOffers As Dictionary(Of Integer, Decimal) = Nothing, Optional packResult As Boolean = True,
                                                           Optional sectionFactors As Dictionary(Of Tuple(Of Integer, Integer, Integer), Decimal) = Nothing,
                                                           Optional getOriginal As Func(Of KCS_DrawingObjectData) = Nothing, Optional previousLayout As SplitResult = Nothing,
                                                           Optional failures As SplitFailureReport = Nothing) As Boolean
        result = Nothing
        frameOffers?.Clear()
        If Not Validate(settings, msg_error) Then Return False
        If floor Is Nothing OrElse floor.Beams Is Nothing OrElse floor.Beams.Count = 0 Then
            msg_error.Add("Tầng hiện tại chưa có dầm để chia.")
            Return False
        End If
        If renderSettings Is Nothing Then
            msg_error.Add("Chưa có thiết lập dựng hình.")
            Return False
        End If
        Dim callback = progress
        If callback IsNot Nothing Then
            progress = Sub(message, current, total)
                           'Main xử lý hàng đợi WPF trong callback. Các thao tác ngoài lượt chia dùng cách đo tại vị trí thật.
                           Using clsRCB_TextMeasure.Use_Translated_Bounds(False)
                               callback(message, current, total)
                           End Using
                       End Sub
        End If
        Dim textBounds = clsRCB_TextMeasure.Use_Translated_Bounds()
        Try
            Dim beams As New List(Of cSTR_Beam)()
            For Each beam In floor.Beams
                If beam Is Nothing OrElse beam.RBSInput Is Nothing Then beams.Add(beam)
            Next
            If beams.Count = 0 Then
                msg_error.Add("Tầng hiện tại chưa có dầm hình dọc để chia; cấu kiện chỉ có mặt cắt RBS không thuộc lượt chia này.")
                Return False
            End If
            Dim candidate As New SplitResult()
            Dim drawingSettings = JSON_Make_Copy(renderSettings)
            'Khi dựng lại thiết lập từng dầm, giữ tỷ lệ mặc định của dự án cho các dầm kế thừa.
            If settingsByBeam Is Nothing Then drawingSettings.DrawScale = settings.Scale
            Dim beamSettingsList As New List(Of SplitSettings)()
            For Each beam In beams
                Dim configured = settings
                If settingsByBeam IsNot Nothing Then
                    If beam Is Nothing OrElse Not settingsByBeam.TryGetValue(beam.id, configured) Then
                        msg_error.Add("Chưa có thiết lập chia đã nhận của dầm cần dựng lại.")
                        Return False
                    End If
                    If Not Validate(configured, msg_error) Then Return False
                End If
                beamSettingsList.Add(Try_Split_Ex_Get_Beam_Settings(beam, configured, drawingSettings))
            Next
            Dim responses As cSTR_RCB_SplitWorkerResponse() = Nothing
            Dim useWorkers = workerCount > 1 AndAlso beams.Count > 1 AndAlso Not beams.Contains(Nothing) AndAlso clsRCB_SplitWorkers.Is_Available()
            Dim originalBounds As Dictionary(Of Integer, Rect) = Nothing
            Dim prepareOriginal As Action =
                Sub()
                    If originalDrawing Is Nothing Then
                        Dim message = "Đang chuẩn bị bản vẽ gốc…"
                        If useWorkers Then message = "Đang chuẩn bị bản vẽ gốc trong lúc worker chia dầm…"
                        progress?.Invoke(message, 0, 0)
                    End If
                    candidate.OriginalDrawing = Try_Split_Ex_Prepare_Original(floor, renderSettings, notes, originalDrawing, getOriginal, progress)
                    originalBounds = Get_Beam_Bounds(candidate.OriginalDrawing)
                End Sub
            If useWorkers Then
                Dim count = Math.Min(clsRCB_SplitWorkers.SplitWorkerCount, Math.Min(workerCount, beams.Count))
                progress?.Invoke($"Đang chuẩn bị mặt đứng và mặt cắt với {count} worker…", 0, beams.Count)
                responses = clsRCB_SplitWorkers.Run_Batch_With_Original(beams, beamSettingsList.ToArray(), drawingSettings, notes, workerCount, progress, prepareOriginal)
            Else
                prepareOriginal()
            End If
            Dim sharedRight As Double = Double.NegativeInfinity
            For Each bounds In originalBounds.Values
                If Not bounds.IsEmpty Then sharedRight = Math.Max(sharedRight, bounds.Right)
            Next
            For index As Integer = 0 To beams.Count - 1
                Dim beam = beams(index)
                Dim beamName As String = "dòng " & (index + 1).ToString()
                If beam IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(beam.Name) Then beamName = beam.Name.Trim()
                If responses Is Nothing AndAlso progress IsNot Nothing Then progress("Đang chia dầm " & beamName, index, beams.Count)
                Dim beamResult As SplitResult = Nothing
                Dim beamErrors As New List(Of String)()
                Dim beamSettings = beamSettingsList(index)
                Dim planningSettings = JSON_Make_Copy(beamSettings)
                Dim beamIndex = index
                Dim succeeded As Boolean
                If responses Is Nothing Then
                    succeeded = Try_Split_Ex_Beam(beam, beamSettings, drawingSettings, notes, beamResult, beamErrors, report:=Sub(message)
                        If progress IsNot Nothing Then progress(beamName & " — " & message, beamIndex, beams.Count)
                    End Sub, prepareOnly:=True)
                Else
                    beamResult = responses(index).Result
                    beamErrors.AddRange(responses(index).msg_error)
                    succeeded = beamResult IsNot Nothing AndAlso beamErrors.Count = 0
                End If
                Dim lastFailure = beamErrors.FirstOrDefault()
                Dim attemptedFactor As Decimal = 0D
                Dim layoutSettings = beamSettings
                Dim uniformFactor As Decimal = 1D
                Dim needsConfirmation As Boolean = False
                If Not succeeded AndAlso beam IsNot Nothing AndAlso beamSettings.Place_Full_In_Frame AndAlso beamSettings.Method = SplitMethod.At_Axis Then
                    Dim storedFactors = beam.SplitSpaceFactors
                    Dim legacyCount = If(beam.SplitSpaceScales?.Count, 0)
                    Dim storedCount = If(storedFactors?.Count, 0)
                    Dim trialFactors As Decimal() = {}
                    If legacyCount = 0 Then
                        If storedCount > 0 AndAlso storedFactors.Values.All(Function(value) value = storedFactors.Values.First()) AndAlso storedFactors.Values.First() > 1D Then
                            trialFactors = {storedFactors.Values.First()}
                        ElseIf frameOffers IsNot Nothing AndAlso (storedCount = 0 OrElse storedFactors.Values.All(Function(value) value = 1D)) Then
                            trialFactors = {1.1D, 1.15D}
                            needsConfirmation = True
                        End If
                    End If
                    For Each factor In trialFactors
                        Dim trial As SplitResult = Nothing
                        Dim trialSettings As SplitSettings = Nothing
                        attemptedFactor = factor
                        If Not Try_Split_Ex_Test_Axis_Frame(beam, beamSettings, drawingSettings, notes, factor,
                                                          trial, trialSettings, beamErrors, progress, beamIndex, beams.Count, lastFailure) Then Continue For
                        beamResult = trial
                        layoutSettings = trialSettings
                        uniformFactor = factor
                        succeeded = True
                        Exit For
                    Next
                End If
                If Not succeeded Then
                    candidate.SkippedBeamCount += 1
                    If failures Is Nothing Then
                        For Each message In beamErrors
                            msg_error.Add("Bỏ qua dầm " & beamName & ": " & message)
                        Next
                    Else
                        failures.Add_Beam(beamName, lastFailure, attemptedFactor)
                    End If
                    Continue For
                End If
                Dim beamLayout As SplitBeamLayout
                Try
                    Dim legacyScales As New Dictionary(Of Integer, Decimal)()
                    If beam.SplitSpaceScales IsNot Nothing Then legacyScales = New Dictionary(Of Integer, Decimal)(beam.SplitSpaceScales)
                    Dim framedFull = beamResult.Parts.Count = 1 AndAlso beamResult.Parts(0).FramedScale > 0
                    If Not framedFull AndAlso (beams.Count > 1 OrElse settings.GroupSectionsWithEachPart) AndAlso legacyScales.Count > 0 Then
                        Dim legacyLayout = Try_Resplit_Ex_Copy_Layout(beamResult)
                        Try_Split_Ex_Place(planningSettings, legacyLayout)
                        Dim expandedScales As New Dictionary(Of Integer, Decimal)()
                        For partIndex = 0 To legacyLayout.Parts.Count - 1
                            Dim legacyScale As Decimal
                            If legacyScales.TryGetValue(legacyLayout.Parts(partIndex).RegionIndex, legacyScale) Then expandedScales(partIndex) = legacyScale
                        Next
                        legacyScales = expandedScales
                    End If
                    Dim beamBounds As Rect
                    If Not originalBounds.TryGetValue(beam.id, beamBounds) OrElse beamBounds.IsEmpty Then
                        Throw New InvalidOperationException("Không xác định được vị trí bản vẽ gốc để đặt hàng vùng chia.")
                    End If
                    Dim resizeContext = JSON_Make_Copy(New cSTR_RCB_ScheduleRequest With {.Beam = beam, .Settings = drawingSettings, .Notes = notes})
                    beamLayout = New SplitBeamLayout With {.BeamId = beam.id, .Settings = beamSettings, .PlanningSettings = planningSettings, .Layout = beamResult, .SourceContext = resizeContext}
                    beamLayout.SpaceScales = legacyScales
                    If uniformFactor <> 1D Then
                        For regionIndex = 0 To beamResult.Parts.Count - 1
                            beamLayout.SpaceScales(regionIndex) = uniformFactor * layoutSettings.SpaceScale
                        Next
                    ElseIf beam.SplitSpaceFactors IsNot Nothing Then
                        Dim baseScale = beamSettings.SpaceScale
                        If baseScale <= 0 Then baseScale = beamSettings.Scale
                        For Each factor In beam.SplitSpaceFactors
                            If factor.Key < 0 OrElse factor.Value <= 0D Then Throw New InvalidOperationException("Hệ số khung chứa riêng không hợp lệ.")
                            beamLayout.SpaceScales(factor.Key) = factor.Value * baseScale
                        Next
                    End If
                    If beamLayout.SpaceScales.Any(Function(item) item.Key < 0 OrElse item.Value <= 0D) Then
                        Throw New InvalidOperationException("Tỷ lệ khung chứa riêng không hợp lệ.")
                    End If
                    Dim left = sharedRight + CDbl(settings.B * settings.Scale) / 2D
                    Prepare_Bound_Sources(beamResult, beamLayout, left, beamBounds.Bottom)
                    If uniformFactor = 1D AndAlso beamLayout.SpaceScales.Count > 0 Then
                        For Each spaceOverride In beamLayout.SpaceScales.OrderBy(Function(item) item.Key)
                            If framedFull OrElse spaceOverride.Key >= beamLayout.Layout.Regions.Count Then Continue For
                            Try
                                beamLayout = Try_Resize_Space_Ex_Resize_Group(beamLayout, spaceOverride.Key, spaceOverride.Value, progress)
                            Catch ex As InvalidOperationException When Try_Split_Ex_Prepared_Bounds_Fit(beamLayout)
                                progress?.Invoke($"Dầm {beamName} — dùng các đoạn đã chuẩn bị vừa hệ số khung lưu sẵn.", index + 1, beams.Count)
                            End Try
                            Exit For
                        Next
                    End If
                Catch ex As InvalidOperationException
                    candidate.SkippedBeamCount += 1
                    If failures Is Nothing Then
                        msg_error.Add("Bỏ qua dầm " & beamName & ": " & ex.Message)
                    Else
                        failures.Add_Beam(beamName, ex.Message)
                    End If
                    Continue For
                End Try
                If needsConfirmation AndAlso uniformFactor > 1D Then frameOffers.Add(beam.id, uniformFactor)
                candidate.BeamLayouts.Add(beamLayout)
                candidate.SuccessfulBeamCount += 1
            Next
            If candidate.SuccessfulBeamCount = 0 Then
                If failures Is Nothing Then msg_error.Add("Không có dầm nào chia được; giữ nguyên bản vẽ đang hiển thị.")
                Return False
            End If
            If Not packResult Then
                result = candidate
                Return True
            End If
            result = Pack_Bounds(candidate, settings.Arrangement, progress, locked:=previousLayout, sectionFactors:=sectionFactors)
            progress?.Invoke($"Đã bố trí {result.Parts.Count} mặt đứng và {result.Sections.Count} mặt cắt trong {result.RegionCount} khung.", beams.Count, beams.Count)
            Return True
        Catch ex As Exception
            msg_error.Add("Không chia được bản vẽ dầm: " & ex.Message)
            Return False
        Finally
            textBounds.Dispose()
        End Try
    End Function

    ''' <summary>Lấy bản gốc trên luồng gọi, dùng lại bản ghép Main khi có và tách phép đo của cache preview khỏi lượt chia.</summary>
    Private Shared Function Try_Split_Ex_Prepare_Original(floor As cSTR_Floor, renderSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile,
                                                         original As KCS_DrawingObjectData, getOriginal As Func(Of KCS_DrawingObjectData),
                                                         progress As Action(Of String, Integer, Integer)) As KCS_DrawingObjectData
        If original Is Nothing AndAlso getOriginal IsNot Nothing Then
            Using clsRCB_TextMeasure.Use_Translated_Bounds(False)
                original = getOriginal()
            End Using
        End If
        If original Is Nothing Then original = Try_Split_Ex_Render_Original(floor, renderSettings, notes, progress)
        Return clsRCB_DrawingXData.Copy_Drawing(original)
    End Function

    ''' <summary>Chuẩn bị thử mặt đứng và mặt cắt tại trục theo sức chứa khung lớn hơn, giữ tỷ lệ dựng hình.</summary>
    Private Shared Function Try_Split_Ex_Test_Axis_Frame(beam As cSTR_Beam, settings As SplitSettings, drawingSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile,
                                                        factor As Decimal, ByRef result As SplitResult, ByRef layoutSettings As SplitSettings,
                                                        beamErrors As List(Of String), progress As Action(Of String, Integer, Integer), beamIndex As Integer, beamCount As Integer, ByRef lastFailure As String) As Boolean
        Dim msg_error As New List(Of String)()
        msg_error.Clear()
        Dim baseScale = settings.SpaceScale
        If baseScale <= 0 Then baseScale = settings.Scale
        layoutSettings = Try_Resize_Space_Ex_Get_Settings(settings, New Dictionary(Of Integer, Decimal) From {{0, factor * baseScale}}, 0)
        Dim factorText = factor.ToString("0.00", Globalization.CultureInfo.GetCultureInfo("vi-VN"))
        If progress IsNot Nothing Then progress($"{beam.Name} — Kiểm tra khung ×{factorText}…", beamIndex, beamCount)
        If Not Try_Split_Ex_Beam(beam, layoutSettings, drawingSettings, notes, result, msg_error, useGivenFrameSize:=True, prepareOnly:=True) Then
            lastFailure = msg_error.FirstOrDefault()
            beamErrors.Add($"Khung ×{factorText}: {String.Join(Environment.NewLine, msg_error)}")
            Return False
        End If
        Return True
    End Function

    ''' <summary>Quy đổi thiết lập không gian sang đúng tỷ lệ dầm một lần; tuần tự và worker dùng cùng dữ liệu này, giữ tỷ lệ khung chứa riêng.</summary>
    Private Shared Function Try_Split_Ex_Get_Beam_Settings(beam As cSTR_Beam, settings As SplitSettings, drawingSettings As cSTR_Config_Settings) As SplitSettings
        Dim result = JSON_Make_Copy(settings)
        result.Arrangement = Get_Split_Arrangement(result.Arrangement)
        result.SpaceScale = settings.SpaceScale
        If result.SpaceScale <= 0 Then result.SpaceScale = settings.Scale
        If beam IsNot Nothing Then
            If beam.FramedElevationScale.HasValue OrElse (beam.FramedSectionScales IsNot Nothing AndAlso beam.FramedSectionScales.Count > 0) Then
                result.Place_Full_In_Frame = True
            End If
            If beam.FramedSectionFrameScales IsNot Nothing AndAlso beam.FramedSectionFrameScales.Count > 0 Then result.Place_Full_In_Frame = True
            If result.Place_Full_In_Frame AndAlso beam.Model IsNot Nothing Then
                result.Scale = beam.Model.DrawingScaleOverride.GetValueOrDefault(clsFunc_RCB.ReferenceDrawingScale)
            Else
                result.Scale = clsFunc_RCB.Get_Draw_Scale(beam.Model, drawingSettings)
            End If
            result.B = settings.B * settings.Scale / result.Scale
            result.H = settings.H * settings.Scale / result.Scale
        End If
        Dim margin = Math.Max(settings.Margin * settings.Scale, CDec(CornerSizeOnPaper) * result.SpaceScale)
        result.Margin = margin / result.Scale
        Return result
    End Function

    ''' <summary>Điểm gọi kín của worker vào đúng thuật toán chia dầm gốc; không ghép lại tầng hoặc thay quy tắc kiểm tra hình học.</summary>
    Friend Shared Function Try_Split_Ex_Worker(request As cSTR_RCB_SplitWorkerRequest, ByRef result As SplitResult, msg_error As List(Of String), Optional report As Action(Of String) = Nothing) As Boolean
        Using clsRCB_TextMeasure.Use_Translated_Bounds()
            Return Try_Split_Ex_Beam(request.Context.Beam, request.Settings, request.Context.Settings, request.Context.Notes, result, msg_error, report:=report, prepareOnly:=True)
        End Using
    End Function

    ''' <summary>Dựng bản gốc theo bộ ghép tầng hiện có trong ngữ cảnh an toàn khi caller không có cache; giữ phần dựng được để dầm lỗi không chặn các dầm tốt.</summary>
    Private Shared Function Try_Split_Ex_Render_Original(floor As cSTR_Floor, settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, Optional progress As Action(Of String, Integer, Integer) = Nothing) As KCS_DrawingObjectData
        SyncLock clsFunc_RCB.Render_Lock
            Using context As New clsRCB_RenderContext(settings, notes)
                Dim drawing As KCS_DrawingObjectData = Nothing
                Dim msg_error As New List(Of String)()
                clsRCB_FloorRenderer.Try_Render(floor, drawing, msg_error, progress)
                Return clsRCB_DrawingXData.Create_Preview_Drawing(drawing)
            End Using
        End SyncLock
    End Function

    ''' <summary>Đo riêng bounds đầy đủ của từng dầm theo metadata sở hữu trong bản gốc, không dịch hoặc sửa primitive đầu vào.</summary>
    Public Shared Function Get_Beam_Bounds(drawing As KCS_DrawingObjectData) As Dictionary(Of Integer, Rect)
        Dim originals As New Dictionary(Of Integer, KCS_DrawingObjectData)()
        For Each item In drawing
            Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
            Dim detail As String = Nothing
            If Not clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail) Then Continue For
            If Not originals.ContainsKey(owner.BeamId) Then originals.Add(owner.BeamId, New KCS_DrawingObjectData())
            originals(owner.BeamId).Add(item)
        Next
        Dim bounds As New Dictionary(Of Integer, Rect)()
        For Each original In originals
            bounds.Add(original.Key, clsRCB_FloorRenderer.Get_Preview_Bounds(original.Value))
        Next
        Return bounds
    End Function

    ''' <summary>Dịch hàng vùng sang cột chung cách mép phải xa nhất của các dầm gốc B/2, giữ mép trên theo từng bản gốc; ghép chỉ số vùng mà không dịch bản gốc.</summary>
    Private Shared Sub Try_Split_Ex_Append_Beam(settings As SplitSettings, originalBounds As Rect, sharedRight As Double, beam As SplitResult, result As SplitResult)
        Dim offsetX = sharedRight + CDbl(settings.B * settings.Scale) / 2D
        Dim offsetY = originalBounds.Bottom
        Dim offset As New cSTR_Point(CDec(offsetX), CDec(offsetY))
        Dim firstRegionIndex = result.Regions.Count
        For Each part In beam.Parts
            part.Offset = New cSTR_Point(part.Offset.X + offset.X, part.Offset.Y + offset.Y)
            Dim bounds = part.Bounds
            bounds.Offset(offsetX, offsetY)
            part.Bounds = bounds
            Dim displayBounds = part.DisplayBounds
            displayBounds.Offset(offsetX, offsetY)
            part.DisplayBounds = displayBounds
            part.RegionIndex += firstRegionIndex
        Next
        For Each section In beam.Sections
            section.Offset = New cSTR_Point(section.Offset.X + offset.X, section.Offset.Y + offset.Y)
            Dim bounds = section.Bounds
            bounds.Offset(offsetX, offsetY)
            section.Bounds = bounds
            If Not section.DisplayBounds.IsEmpty Then
                Dim displayBounds = section.DisplayBounds
                displayBounds.Offset(offsetX, offsetY)
                section.DisplayBounds = displayBounds
            End If
            section.OriginRegionIndex += firstRegionIndex
            section.RegionIndex += firstRegionIndex
        Next
        Dim guides = clsRCB_DrawingXData.Copy_Drawing(beam.Guides, offset)
        Const regionPrefix As String = "RCB_SPLIT_REGION_"
        For Each guide In guides
            If String.IsNullOrEmpty(guide.xdata) OrElse Not guide.xdata.StartsWith(regionPrefix, StringComparison.Ordinal) Then Continue For
            Dim localIndex As Integer
            If Integer.TryParse(guide.xdata.Substring(regionPrefix.Length), localIndex) Then
                guide.xdata = regionPrefix & (firstRegionIndex + localIndex).ToString(Globalization.CultureInfo.InvariantCulture)
            End If
        Next
        For Each region In beam.Regions
            region.Offset(offsetX, offsetY)
            result.Regions.Add(region)
        Next
        result.Parts.AddRange(beam.Parts)
        result.Sections.AddRange(beam.Sections)
        result.Guides.AddRange(guides)
        result.RegionCount = result.Regions.Count
    End Sub

    ''' <summary>Dựng lát cắt, tên và nét ngắt bằng lõi chung trước khi xếp hàng; chia lại khung dùng sourceRender chỉ đọc, startX theo mm nguồn và số thứ tự đoạn tiếp nối để lấy đoạn kế tiếp, không render lại từng đoạn hoặc sửa nguồn.</summary>
    Private Shared Function Try_Split_Ex_Beam(beam As cSTR_Beam, settings As SplitSettings, drawingSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, ByRef result As SplitResult, msg_error As List(Of String), Optional sourceRender As cSTR_RCB_RenderResult = Nothing, Optional startX As Double = Double.NaN, Optional firstPartNumber As Integer = 1, Optional report As Action(Of String) = Nothing, Optional useGivenFrameSize As Boolean = False, Optional prepareOnly As Boolean = False, Optional sectionCache As Dictionary(Of Integer, SplitSection) = Nothing) As Boolean
        msg_error.Clear()
        result = Nothing
        If beam Is Nothing Then
            msg_error.Add("Chưa có dữ liệu dầm.")
            Return False
        End If
        Try
            If report IsNot Nothing Then report("Đang dựng và kiểm tra bản vẽ nguồn…")
            Dim rendered As cSTR_RCB_RenderResult = sourceRender
            If rendered Is Nothing Then
                If Not Try_Split_Ex_Render_Elevation(beam, settings, drawingSettings, notes, rendered, msg_error) Then Return False
            End If
            If settings.Place_Full_In_Frame AndAlso Double.IsNaN(startX) Then
                Dim frameSettings = settings
                If Not useGivenFrameSize Then frameSettings = Try_Place_Framed_Full_Ex_Get_Initial_Settings(beam, settings)
                If Try_Place_Framed_Full(beam, frameSettings, drawingSettings, notes, rendered, result, prepareOnly) Then Return True
            End If
            Dim frameSettingsForParts = settings
            Dim frameScale = settings.Scale
            If settings.Place_Full_In_Frame AndAlso settings.SpaceScale > 0 Then frameScale = settings.SpaceScale
            Dim elevationScale = settings.Scale
            If settings.Place_Full_In_Frame Then elevationScale = beam.FramedElevationScale.GetValueOrDefault(settings.Scale)
            If elevationScale <> frameScale OrElse elevationScale <> settings.Scale Then
                'Bộ chia vẫn tìm điểm ngắt trên dầm 1:1. Quy ngược sức chứa khung sang tọa độ nguồn.
                Dim planning = JSON_Make_Copy(settings)
                planning.Scale = elevationScale
                planning.B = settings.B * settings.Scale / frameScale
                planning.H = settings.H * settings.Scale / frameScale
                Dim inset = Math.Max(settings.Margin * settings.Scale, CDec(CornerSizeOnPaper) * settings.Scale)
                Dim extraPadding = Math.Max(0D, CDec(BoundsPadding) / elevationScale - CDec(BoundsPadding) / frameScale)
                If settings.Method = SplitMethod.Free Then
                    'Phần nới 100 mm giữ nguyên sau quy đổi, nên phải dành phần thiếu trong tọa độ nguồn.
                    extraPadding = Math.Max(0D, CDec(BoundsPadding) / frameScale - CDec(BoundsPadding) / elevationScale)
                End If
                planning.Margin = inset / frameScale + extraPadding
                settings = planning
            End If
            Dim source = rendered.PreviewDrawing
            Dim bounds = clsRCB_FloorRenderer.Get_Preview_Bounds(source)
            If Not Double.IsNaN(startX) Then bounds = New Rect(startX, bounds.Top, bounds.Right - startX, bounds.Height)
            Dim bars As New List(Of List(Of cSTR_Point))()
            For Each bar In rendered.RenderedBars
                For Each piece In bar.Segment_List
                    If piece.Point_List IsNot Nothing AndAlso piece.Point_List.Count >= 2 Then bars.Add(piece.Point_List)
                Next
            Next
            Dim title = source.OfType(Of cSTR_DrawingText)().FirstOrDefault(Function(item) Try_Split_Ex_Is_Title(item))
            If title Is Nothing Then
                msg_error.Add("Không tìm thấy tên cấu kiện trong bản vẽ hình dọc.")
                Return False
            End If
            Dim content As New KCS_DrawingObjectData()
            For Each item In rendered.Drawing
                Dim text = TryCast(item, cSTR_DrawingText)
                If text IsNot Nothing AndAlso Try_Split_Ex_Is_Title(text) Then Continue For
                If item.layer = ENUM_DrawingObjectLayer.KHONG_IN Then
                    Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
                    Dim detail As String = Nothing
                    clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail)
                    If Not String.IsNullOrEmpty(detail) AndAlso detail.EndsWith("RCB_NON_PRINT_ELEVATION_GUIDE", StringComparison.Ordinal) Then Continue For
                End If
                content.Add(item)
            Next
            If report IsNot Nothing Then report("Đang tối ưu vị trí cắt…")
            Dim candidate As SplitResult = Nothing
            SyncLock clsFunc_RCB.Render_Lock
                Using context As New clsRCB_RenderContext(drawingSettings, notes, framedDrawing:=frameSettingsForParts.Place_Full_In_Frame)
                    SYS_Config_Settings.DrawScale = settings.Scale
                    SYS_ConfigBeam = rendered.RenderedModel
                    molRender.List_Beam_Rebar_Rendered = rendered.RenderedBars
                    molRender.List_Region_Beam = rendered.BeamRegions
                    molRender.List_Region_Support = rendered.SupportRegions
                    molRender.List_Segment_Top = rendered.TopSegments
                    molRender.List_Segment_Bottom = rendered.BottomSegments
                    If settings.Method = SplitMethod.Free Then
                        If Not Try_Split_Ex_Plan_Free(beam, rendered, content, title, bounds, bars, settings, frameSettingsForParts, frameScale, candidate, msg_error, Not Double.IsNaN(startX), firstPartNumber) Then Return False
                    Else
                        If Not Try_Split_Ex_Plan_Axes(beam, rendered, content, title, bounds, bars, settings, candidate, msg_error, Not Double.IsNaN(startX), firstPartNumber) Then Return False
                    End If
                End Using
            End SyncLock
            If report IsNot Nothing Then report("Đang chuẩn bị mặt cắt ngang…")
            Dim sectionSources = sectionCache
            If sectionSources Is Nothing OrElse sectionSources.Count = 0 Then
                sectionSources = Try_Split_Ex_Collect_Sections(rendered, beam, frameSettingsForParts, frameScale, drawingSettings, notes, Double.IsNaN(startX))
                If sectionCache IsNot Nothing Then
                    For Each entry In sectionSources
                        sectionCache.Add(entry.Key, entry.Value)
                    Next
                End If
            End If
            Dim joinDetails = sectionSources.Values.Where(Function(section) section.JoinSupportIndex > 0).OrderBy(Function(section) section.JoinSupportIndex).ThenByDescending(Function(section) section.SectionId).ToList()
            For index As Integer = 0 To candidate.Parts.Count - 1
                Dim part = candidate.Parts(index)
                If settings.Method <> SplitMethod.Free AndAlso elevationScale <> frameScale Then Try_Split_Ex_Scale_Part(part, elevationScale, frameScale)
                Dim isLastPart = index = candidate.Parts.Count - 1
                If Not Double.IsNaN(startX) Then isLastPart = part.Clip.Right >= clsRCB_FloorRenderer.Get_Preview_Bounds(source).Right - 0.000001
                For Each group In rendered.SectionGroups
                    If group.Cuts.Any(Function(cut) Try_Split_Ex_Section_Belongs(cut.GlobalX, part.Clip, isLastPart)) Then part.Sections.Add(sectionSources(group.Id))
                Next
                For Each detail In joinDetails
                    Dim supportX = rendered.RenderedModel.Return_Position_by_Point(detail.JoinSupportIndex)
                    If Try_Split_Ex_Section_Belongs(supportX, part.Clip, isLastPart) Then part.Sections.Add(detail)
                Next
            Next
            result = candidate
            Return True
        Catch ex As Exception
            msg_error.Add("Không chia được bản vẽ dầm: " & ex.Message)
            Return False
        End Try
    End Function

    Private Shared Function Try_Split_Ex_Render_Elevation(beam As cSTR_Beam, settings As SplitSettings, drawingSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, ByRef rendered As cSTR_RCB_RenderResult, msg_error As List(Of String)) As Boolean
        If settings.Place_Full_In_Frame Then
            Dim elevationScale = beam.FramedElevationScale.GetValueOrDefault(settings.Scale)
            Dim frameScale = settings.SpaceScale
            If frameScale <= 0 Then frameScale = settings.Scale
            If drawingSettings.DrawScale <> elevationScale OrElse drawingSettings.SectionDrawScale <> frameScale Then
                drawingSettings = JSON_Make_Copy(drawingSettings)
                drawingSettings.DrawScale = elevationScale
                drawingSettings.SectionDrawScale = frameScale
            End If
            If beam.Model IsNot Nothing AndAlso clsFunc_RCB.Get_Draw_Scale(beam.Model, drawingSettings) <> elevationScale Then
                beam = JSON_Make_Copy(beam)
                beam.Model.DrawingScaleOverride = elevationScale
            End If
            Return clsFunc_RCB.Try_Render_Framed_Beam(beam, drawingSettings, notes, rendered, msg_error)
        End If
        Return clsFunc_RCB.Try_Render_Beam_Split(beam, drawingSettings, notes, rendered, msg_error)
    End Function

    Private Shared Sub Try_Split_Ex_Scale_Part(part As SplitPart, elevationScale As Integer, frameScale As Integer)
        Dim previewRegions As New KCS_DrawingObjectData()
        previewRegions.AddRange(part.Source.OfType(Of cSTR_DrawingPolygon)().Where(Function(region) region.order_id = -2))
        part.NativeDrawing = Scale_Drawing_To_Frame(part.NativeDrawing, elevationScale, frameScale)
        part.Annotations = Scale_Drawing_To_Frame(part.Annotations, elevationScale, frameScale)
        Dim previewContent As New KCS_DrawingObjectData()
        For Each item In part.NativeDrawing
            Dim region = TryCast(item, cSTR_DrawingPolygon)
            If region IsNot Nothing AndAlso region.is_NotForCAD AndAlso region.indentify_data IsNot Nothing AndAlso region.indentify_data.object_type = ENUM_ElementType.Beam Then Continue For
            previewContent.Add(item)
        Next
        part.Source = clsRCB_DrawingXData.Create_Preview_Drawing(previewContent)
        part.Source.AddRange(Scale_Drawing_To_Frame(previewRegions, elevationScale, frameScale))
        Dim factor = CDbl(frameScale) / elevationScale
        Dim bounds = part.Bounds
        bounds.Scale(factor, factor)
        bounds.Inflate(BoundsPadding * (1D - factor), BoundsPadding * (1D - factor))
        part.Bounds = bounds
    End Sub

    ''' <summary>Lấy bounds toàn bộ mặt cắt, nới 100 mm mỗi cạnh đúng một lần. Khi chia lại nhiều khung khác cỡ, hoãn kiểm tra vừa khung đến lúc xếp vào khung đích; vẫn đo renderer thật và không dùng ô quy ước.</summary>
    Private Shared Function Try_Split_Ex_Collect_Sections(rendered As cSTR_RCB_RenderResult, beam As cSTR_Beam, settings As SplitSettings, frameScale As Integer, drawingSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, validateFrame As Boolean) As Dictionary(Of Integer, SplitSection)
        Dim drawings As New Dictionary(Of String, KCS_DrawingObjectData)(StringComparer.Ordinal)
        If Not settings.Place_Full_In_Frame Then
            For Each item In rendered.Sections
                Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
                Dim detail As String = Nothing
                clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail)
                If String.IsNullOrEmpty(detail) Then Continue For
                If Not drawings.ContainsKey(detail) Then drawings.Add(detail, New KCS_DrawingObjectData())
                drawings(detail).Add(item)
            Next
        End If
        Dim inset = Math.Max(CDbl(settings.Margin * settings.Scale), CornerSizeOnPaper * settings.Scale)
        Dim usableWidth = CDbl(settings.B * settings.Scale) - 2D * inset
        Dim usableHeight = CDbl(settings.H * settings.Scale) - 2D * inset
        Dim sources As New Dictionary(Of Integer, SplitSection)()
        For Each group In rendered.SectionGroups
            Dim section As SplitSection
            If settings.Place_Full_In_Frame Then
                section = Create_Framed_Section(beam, group, frameScale, drawingSettings, notes)
            Else
                Dim identity = "RCB_SECTION_" & group.Id.ToString(Globalization.CultureInfo.InvariantCulture)
                Dim drawing As KCS_DrawingObjectData = Nothing
                If Not drawings.TryGetValue(identity, drawing) Then Throw New InvalidOperationException("Thiếu primitive mặt cắt " & group.Id.ToString() & ".")
                Dim measuredBounds = clsRCB_SplitPresentation.Get_Bounds(drawing)
                If measuredBounds.IsEmpty OrElse measuredBounds.Width <= 0 OrElse measuredBounds.Height <= 0 Then Throw New InvalidOperationException("Mặt cắt " & group.Id.ToString() & " không có bounds nội dung hợp lệ.")
                measuredBounds.Inflate(BoundsPadding, BoundsPadding)
                section = New SplitSection With {.BeamId = beam.id, .BeamName = beam.Name, .SectionId = group.Id, .SectionKey = group.Key, .Drawing = drawing, .SourceBounds = measuredBounds}
            End If
            Dim sourceBounds = section.SourceBounds
            If validateFrame AndAlso (sourceBounds.Width > usableWidth + 0.0001 OrElse sourceBounds.Height > usableHeight + 0.0001) Then
                Dim boundsSize = "Bounds mặt cắt " & group.Id.ToString() & " sau nới 100 mm mỗi cạnh rộng " & sourceBounds.Width.ToString("0.##") & ", cao " & sourceBounds.Height.ToString("0.##") & " mm"
                Dim regionSize = "vùng sử dụng " & usableWidth.ToString("0.##") & " × " & usableHeight.ToString("0.##") & " mm."
                Throw New InvalidOperationException(boundsSize & ", vượt " & regionSize)
            End If
            sources.Add(group.Id, section)
        Next
        For Each layer In clsRCB_RebarJoin.Get_Joined_Layers(rendered, drawingSettings)
            Dim detail = Create_Join_Section(beam, rendered, layer, frameScale, drawingSettings, notes)
            sources.Add(detail.SectionId, detail)
        Next
        Return sources
    End Function

    ''' <summary>Gán vị trí mặt cắt trong khoảng X nguồn; điểm trùng biên trong sai số 0,000001 mm thuộc đoạn sau, riêng đoạn cuối nhận cả biên phải.</summary>
    Private Shared Function Try_Split_Ex_Section_Belongs(x As Decimal, clip As Rect, isLastPart As Boolean) As Boolean
        If Math.Abs(x - CDec(clip.Left)) <= 0.000001D Then Return True
        If Math.Abs(x - CDec(clip.Right)) <= 0.000001D Then Return isLastPart
        Return x > CDec(clip.Left) AndAlso x < CDec(clip.Right)
    End Function

    ''' <summary>Nhận diện đúng vai trò tên cấu kiện sau khi tách phần dầm sở hữu khỏi XData, không dựa vào chuỗi tên hiển thị.</summary>
    Private Shared Function Try_Split_Ex_Is_Title(text As cSTR_DrawingText) As Boolean
        Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
        Dim detail As String = Nothing
        clsRCB_DrawingXData.Try_Read_Beam_Owner(text.xdata, owner, detail)
        If String.IsNullOrEmpty(detail) Then Return False
        Return detail.EndsWith("RCB_BEAM_TITLE", StringComparison.Ordinal)
    End Function

    ''' <summary>Sao chép tên/kiểu chữ, thêm chỉ số đoạn và đặt tâm ban đầu để tính bounds; sau bố trí căn lại X theo khung chung của vùng, giữ nguyên nội dung tên khi chỉ có một đoạn.</summary>
    Private Shared Sub Try_Split_Ex_Add_Title(part As SplitPart, original As cSTR_DrawingText, number As Integer, count As Integer)
        Dim title = JSON_Make_Copy(original)
        If title Is Nothing Then Throw New InvalidOperationException("Không sao chép được tên cấu kiện cho đoạn chia.")
        If count > 1 Then title.text_string &= " (Đoạn " & number.ToString() & "/" & count.ToString() & ")"
        title.insertPoint = New cSTR_Point(CDec(part.Clip.Left + part.Clip.Width / 2D), original.insertPoint.Y)
        title.hAlign = ENUM_TextHAlign.Center
        title.xdata = "RCB_SPLIT_TITLE"
        title.is_NotForCAD = True
        title.is_ForSelectObject = False
        part.Annotations.Add(title)
    End Sub

    ''' <summary>Dùng bộ chọn điểm ngắt tự do theo khung, chữ DIM và chiều dài thép tối thiểu; có thể lấy đoạn đầu để chia tiếp theo cỡ khung riêng.</summary>
    Private Shared Function Try_Split_Ex_Plan_Free(beam As cSTR_Beam, rendered As cSTR_RCB_RenderResult, content As KCS_DrawingObjectData, title As cSTR_DrawingText, bounds As Rect, bars As List(Of List(Of cSTR_Point)), settings As SplitSettings, frameSettings As SplitSettings, frameScale As Integer, ByRef result As SplitResult, msg_error As List(Of String), Optional firstPartOnly As Boolean = False, Optional firstPartNumber As Integer = 1) As Boolean
        msg_error.Clear()
        result = Nothing
        Dim dimensionClearances As New Dictionary(Of cSTR_DrawingDIM, Double)()
        Dim cutGlyphBounds As New Dictionary(Of cSTR_DrawingDIM, Rect)()
        Dim breakTemplate As New KCS_DrawingObjectData()
        breakTemplate.Add_BreakLine(New cSTR_Point(0D, 0D), New cSTR_Point(0D, 1000D), settings.Scale)
        Dim breakBounds = clsRCB_SplitPresentation.Get_Bounds(breakTemplate)
        Dim glyphRenderer As New clsRCB_PrimitiveClip(settings.Scale)
        Dim preparedBodies As New Dictionary(Of Tuple(Of Rect, Rect), PreparedPartBody)()
        Dim beamBottom = rendered.BeamRegions.SelectMany(Function(region) region).Min(Function(point) point.Y)
        Dim beamTop = rendered.BeamRegions.SelectMany(Function(region) region).Max(Function(point) point.Y)
        For Each sourceDimension In rendered.Drawing.OfType(Of cSTR_DrawingDIM)()
            For Each dimension In clsRCB_SplitPresentation.Create_Single_Dimensions(sourceDimension)
                If Math.Abs(dimension.y1 - dimension.y2) > 0.001 OrElse Math.Abs(dimension.x2 - dimension.x1) < 0.001 Then Continue For
                Dim primitive = clsRCB_DimensionLayout.Create_Preview(dimension)
                Dim labelWidth As Double = 0D
                Dim boundaryWidth As Double = 0D
                For Each label In primitive.OfType(Of cSTR_DrawingText)()
                    Dim labelBounds = glyphRenderer.Capture_Layout_Footprint(label).Bounds
                    labelWidth = Math.Max(labelWidth, labelBounds.Width)
                    If Not labelBounds.IsEmpty AndAlso labelBounds.Bottom >= beamBottom AndAlso labelBounds.Top <= beamTop Then
                        boundaryWidth = breakBounds.Width
                        Dim left = labelBounds.Left - breakBounds.Right - 0.01D
                        Dim right = labelBounds.Right - breakBounds.Left + 0.01D
                        cutGlyphBounds.Add(dimension, New Rect(left, labelBounds.Top, right - left, labelBounds.Height))
                    End If
                Next
                dimensionClearances.Add(dimension, labelWidth + 2D * boundaryWidth + 2D * Get_DimExt(settings.Scale) + Get_TextSpace(settings.Scale))
            Next
        Next
        Dim cuts As List(Of Double) = Nothing
        Dim rows As Integer
        Dim frameInset = Math.Max(CDbl(frameSettings.Margin * frameSettings.Scale), CornerSizeOnPaper * frameSettings.Scale)
        Dim frameWidth = CDbl(frameSettings.B * frameSettings.Scale) - 2D * frameInset
        Dim frameHeight = CDbl(frameSettings.H * frameSettings.Scale) - 2D * frameInset
        Dim noteBounds = Try_Split_Ex_Plan_Free_Ex_Measure_Notes(content)
        Dim limitNoteWidth As Func(Of Integer, Double, Double, Double, Double) = Nothing
        If noteBounds.Count > 0 Then
            limitNoteWidth =
                Function(partIndex, left, right, width)
                    Dim occupiedLeft = left
                    Dim bottom As Decimal
                    Dim top As Decimal
                    If firstPartNumber + partIndex > 1 AndAlso Try_Get_Break_Limits(rendered, left, bottom, top) Then
                        occupiedLeft += Math.Min(0D, breakBounds.Left)
                    End If
                    Return Try_Split_Ex_Plan_Free_Ex_Limit_Note_Width(left, occupiedLeft, right, width, noteBounds)
                End Function
        End If
        Dim candidate As New SplitResult()
        Dim partErrors As New List(Of String)()
        Dim validatePart As Func(Of Integer, Integer, Double, Double, Double?) =
            Function(index, count, left, right)
                If index = 0 Then candidate.Parts.Clear()
                If firstPartOnly AndAlso index > 0 Then Return Nothing
                Dim clip As New Rect(left, bounds.Top, right - left, bounds.Height)
                Dim part As SplitPart = Nothing
                Dim widthOverflow As Double
                If Not Try_Split_Ex_Create_Part(beam, rendered, content, title, clip, settings, firstPartNumber + index, firstPartNumber + count - 1,
                                                part, partErrors, preparedBodies, widthOverflow) Then Return widthOverflow
                If settings.Scale <> frameScale Then
                    Try_Split_Ex_Scale_Part(part, settings.Scale, frameScale)
                    Dim placedBounds = part.Bounds
                    placedBounds.Union(Arrange_Beam_Rows_Ex_Measure_Part(part))
                    If placedBounds.Width > frameWidth + 0.0001 OrElse placedBounds.Height > frameHeight + 0.0001 Then
                        partErrors.Add("Đoạn dầm sau quy đổi tỷ lệ vượt kích thước sử dụng của khung.")
                        Return Math.Max(0D, placedBounds.Width - frameWidth) * settings.Scale / frameScale
                    End If
                    part.Bounds = placedBounds
                End If
                candidate.Parts.Add(part)
                Return Nothing
            End Function
        If Try_Plan_Ex_With_Glyph_Bounds(bounds, bars, settings, cuts, rows, msg_error, True, dimensionClearances, cutGlyphBounds, validatePart, limitNoteWidth) Then
            result = candidate
            Return True
        End If
        If partErrors.Count > 0 Then
            msg_error.Clear()
            msg_error.AddRange(partErrors)
        End If
        Return False
    End Function

    ''' <summary>Đo một lần các hàng ghi chú giữ nguyên tọa độ, theo thứ tự X của chân chỉ.</summary>
    Private Shared Function Try_Split_Ex_Plan_Free_Ex_Measure_Notes(content As KCS_DrawingObjectData) As List(Of KeyValuePair(Of Double, Rect))
        Dim notes = content.Where(AddressOf clsRCB_SplitNotes.Is_Longitudinal_Note)
        Dim rows = notes.GroupBy(Function(item) clsRCB_RebarNotes.Get_Note_Identity(item.xdata))
        Dim measured As New List(Of KeyValuePair(Of Double, Rect))()
        For Each row In rows
            Dim leader = row.OfType(Of cSTR_DrawingPolyline)().First()
            Dim group As New KCS_DrawingObjectData()
            group.AddRange(row)
            Dim bounds = clsRCB_SplitPresentation.Get_Bounds(group)
            If Not bounds.IsEmpty Then measured.Add(New KeyValuePair(Of Double, Rect)(CDbl(leader.points.Last().X), bounds))
        Next
        Return measured.OrderBy(Function(item) item.Key).ToList()
    End Function

    ''' <summary>Chọn điểm cắt tại tim gối giữa của mô hình để dùng ít đoạn nhất. Khi chia lại từng khung, lấy đoạn đầu xa nhất vừa khung và đạt kiểm tra thép, DIM, tên và nét ngắt.</summary>
    Private Shared Function Try_Split_Ex_Plan_Axes(beam As cSTR_Beam, rendered As cSTR_RCB_RenderResult, content As KCS_DrawingObjectData, title As cSTR_DrawingText, bounds As Rect, bars As List(Of List(Of cSTR_Point)), settings As SplitSettings, ByRef result As SplitResult, msg_error As List(Of String), Optional firstPartOnly As Boolean = False, Optional firstPartNumber As Integer = 1, Optional report As Action(Of String) = Nothing) As Boolean
        msg_error.Clear()
        result = Nothing
        Dim stations As New List(Of Double) From {bounds.Left}
        Dim spans = rendered.RenderedModel.List_Beam
        Dim supportX As Decimal = 0D
        For spanIndex As Integer = 0 To spans.Count - 2
            supportX += spans(spanIndex).Length
            Dim x = CDbl(supportX)
            If x > bounds.Left + 0.001 AndAlso x < bounds.Right - 0.001 Then stations.Add(x)
        Next
        stations.Add(bounds.Right)
        Dim inset = Math.Max(CDbl(settings.Margin * settings.Scale), CornerSizeOnPaper * settings.Scale)
        Dim width = CDbl(settings.B * settings.Scale) - 2D * inset - 2D * BoundsPadding
        If width <= 0D Then
            msg_error.Add("Khung không còn bề rộng sử dụng sau khi dành chỗ cho dấu góc và bounds.")
            Return False
        End If
        Dim lastIndex = stations.Count - 1
        Dim minimumCount = Math.Max(1, CInt(Math.Ceiling(bounds.Width / width)))
        If firstPartOnly Then minimumCount = 1
        Dim maximumCount = Math.Min(lastIndex, 4096)
        If firstPartOnly Then maximumCount = 1
        Dim trialErrors As New List(Of String)()
        Dim lastDetail As String = String.Empty
        Dim preparedBodies As New Dictionary(Of Tuple(Of Rect, Rect), PreparedPartBody)()
        For count As Integer = minimumCount To maximumCount
            Dim paths As New Dictionary(Of Integer, List(Of SplitPart)) From {{0, New List(Of SplitPart)()}}
            For number As Integer = 1 To count
                Dim nextPaths As New Dictionary(Of Integer, List(Of SplitPart))()
                For Each entry In paths.OrderByDescending(Function(item) item.Key)
                    Dim firstIndex = entry.Key
                    For endIndex As Integer = lastIndex To firstIndex + 1 Step -1
                        If nextPaths.ContainsKey(endIndex) Then Continue For
                        If Not firstPartOnly AndAlso number = count AndAlso endIndex <> lastIndex Then Continue For
                        If number < count AndAlso endIndex = lastIndex Then Continue For
                        If lastIndex - endIndex < count - number Then Continue For
                        If stations(endIndex) - stations(firstIndex) > width + 0.0001 Then Continue For
                        If Not firstPartOnly AndAlso stations(lastIndex) - stations(endIndex) > (count - number) * width + 0.0001 Then Continue For
                        Dim previousCuts As New List(Of Double) From {bounds.Left}
                        For Each previous In entry.Value
                            previousCuts.Add(previous.Clip.Right)
                        Next
                        If endIndex < lastIndex AndAlso Not Try_Plan_Ex_Valid_Steel(stations(endIndex), previousCuts, bars) Then Continue For
                        Dim clip As New Rect(stations(firstIndex), bounds.Top, stations(endIndex) - stations(firstIndex), bounds.Height)
                        Dim part As SplitPart = Nothing
                        Dim drawingNumber = firstPartNumber + number - 1
                        Dim drawingCount = firstPartNumber + count - 1
                        If firstPartOnly AndAlso endIndex < lastIndex Then drawingCount = drawingNumber + 1
                        If Not Try_Split_Ex_Create_Part(beam, rendered, content, title, clip, settings, drawingNumber, drawingCount,
                                                        part, trialErrors, preparedBodies) Then
                            lastDetail = String.Join(Environment.NewLine, trialErrors)
                            Continue For
                        End If
                        Dim path As New List(Of SplitPart)(entry.Value)
                        path.Add(part)
                        nextPaths.Add(endIndex, path)
                        If firstPartOnly Then
                            result = New SplitResult()
                            result.Parts.Add(part)
                            Return True
                        End If
                    Next
                Next
                paths = nextPaths
                If paths.Count = 0 Then Exit For
            Next
            Dim accepted As List(Of SplitPart) = Nothing
            If paths.TryGetValue(lastIndex, accepted) AndAlso accepted.Count = count Then
                result = New SplitResult()
                result.Parts.AddRange(accepted)
                Return True
            End If
        Next
        msg_error.Add("Không tìm được cách chia tại trục định vị vừa khung và giữ bố cục hợp lệ. Hãy tăng kích thước không gian vẽ; phần mềm không tự ngắt giữa nhịp.")
        If Not String.IsNullOrEmpty(lastDetail) Then msg_error.Add(lastDetail)
        Return False
    End Function

    ''' <summary>Phần thân hoàn chỉnh phụ thuộc hai biên cắt. Tiêu đề và nét ngắt được tạo riêng theo từng phương án chia.</summary>
    Private Structure PreparedPartBody
        Public NativeDrawing As KCS_DrawingObjectData
        Public PreviewDrawing As KCS_DrawingObjectData
        Public Bounds As Rect
    End Structure

    ''' <summary>Dựng và kiểm tra đoạn giữa hai biên ứng viên bằng renderer thật, dùng lại thân đoạn đã dựng cho đúng cặp biên.</summary>
    Private Shared Function Try_Split_Ex_Create_Part(beam As cSTR_Beam, rendered As cSTR_RCB_RenderResult, content As KCS_DrawingObjectData,
                                                     title As cSTR_DrawingText, clip As Rect, settings As SplitSettings, number As Integer, count As Integer,
                                                     ByRef result As SplitPart, msg_error As List(Of String),
                                                     preparedBodies As Dictionary(Of Tuple(Of Rect, Rect), PreparedPartBody), Optional ByRef widthOverflow As Double = 0D) As Boolean
        msg_error.Clear()
        result = Nothing
        widthOverflow = 0D
        Try
            Dim inset = Math.Max(CDbl(settings.Margin * settings.Scale), CornerSizeOnPaper * settings.Scale)
            Dim usableWidth = CDbl(settings.B * settings.Scale) - 2D * inset
            Dim usableHeight = CDbl(settings.H * settings.Scale) - 2D * inset
            Dim drawingClip = clip
            If settings.Method = SplitMethod.At_Axis Then
                Dim left = clip.Left
                Dim right = clip.Right
                If number > 1 Then left = Try_Split_Ex_Get_Support_Edge(rendered, clip.Left, False) - 6D * settings.Scale
                If number < count Then right = Try_Split_Ex_Get_Support_Edge(rendered, clip.Right, True) + 6D * settings.Scale
                drawingClip = New Rect(left, clip.Top, right - left, clip.Height)
            End If
            Dim body As New PreparedPartBody()
            Dim key = Tuple.Create(clip, drawingClip)
            If Not preparedBodies.TryGetValue(key, body) Then
                Dim physicalClip As Rect? = Nothing
                If settings.Method = SplitMethod.At_Axis Then physicalClip = drawingClip
                If Not Try_Split_Ex_Create_Part_Ex_Prepare_Body(rendered, content, clip, physicalClip, settings.Scale,
                                                                body, msg_error) Then Return False
                If preparedBodies.Count >= PreparedPartCacheLimit Then preparedBodies.Clear()
                preparedBodies.Add(key, body)
            End If
            Dim part As New SplitPart With {.NativeDrawing = body.NativeDrawing, .Source = body.PreviewDrawing, .Clip = clip, .BeamName = beam.Name}
            Try_Split_Ex_Add_Title(part, title, number, count)
            Dim actualBounds = body.Bounds
            Dim titleBounds = clsRCB_SplitPresentation.Get_Bounds(part.Annotations)
            Dim titleGap = Math.Max(Get_TextHeight(settings.Scale), Get_DimSpace(settings.Scale))
            clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(part.Annotations, New cSTR_Point(0D, CDec(actualBounds.Top - titleGap - titleBounds.Bottom)))
            If number > 1 Then Try_Split_Ex_Add_Break_Line(part, rendered, drawingClip.Left, settings.Scale, "RCB_SPLIT_BREAK_LEFT")
            If number < count Then Try_Split_Ex_Add_Break_Line(part, rendered, drawingClip.Right, settings.Scale, "RCB_SPLIT_BREAK_RIGHT")
            actualBounds.Union(clsRCB_SplitPresentation.Get_Bounds(part.Annotations))
            'Kiểm tra cả phần gối lặp và phần nhô tới break line trước khi nhận đoạn.
            Dim occupied As New Rect(Math.Min(drawingClip.Left, actualBounds.Left), actualBounds.Top, Math.Max(drawingClip.Right, actualBounds.Right) - Math.Min(drawingClip.Left, actualBounds.Left), actualBounds.Height)
            occupied.Inflate(BoundsPadding, BoundsPadding)
            If occupied.Width > usableWidth + 0.0001 OrElse occupied.Height > usableHeight + 0.0001 Then
                widthOverflow = Math.Max(0D, occupied.Width - usableWidth)
                Dim suggestedHeight = Math.Ceiling(occupied.Height + 2D * inset)
                msg_error.Add("Đoạn " & number.ToString() & "/" & count.ToString() & " sau bố trí/nới bounds rộng " & occupied.Width.ToString("0.##") & ", cao " & occupied.Height.ToString("0.##") & " mm; vùng dùng được " & usableWidth.ToString("0.##") & " × " & usableHeight.ToString("0.##") & " mm. H cần ít nhất " & suggestedHeight.ToString("0") & " mm.")
                Return False
            End If
            part.Bounds = occupied
            result = part
            Return True
        Catch ex As Exception
            msg_error.Add(ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Chuẩn bị thân đoạn chỉ đọc, gồm native, phần nền preview và bound trước khi thêm tiêu đề/nét ngắt.</summary>
    Private Shared Function Try_Split_Ex_Create_Part_Ex_Prepare_Body(rendered As cSTR_RCB_RenderResult, content As KCS_DrawingObjectData,
                                                                    clip As Rect, physicalClip As Rect?, scale As Integer,
                                                                    ByRef body As PreparedPartBody, msg_error As List(Of String)) As Boolean
        Dim native As KCS_DrawingObjectData = Nothing
        If Not clsRCB_SplitNotes.Try_Extract(content, rendered, clip, scale, native, msg_error, physicalClip) Then Return False
        Dim previewContent As New KCS_DrawingObjectData()
        For Each item In native
            Dim region = TryCast(item, cSTR_DrawingPolygon)
            If region IsNot Nothing AndAlso region.is_NotForCAD AndAlso region.indentify_data IsNot Nothing AndAlso region.indentify_data.object_type = ENUM_ElementType.Beam Then Continue For
            previewContent.Add(item)
        Next
        Dim preview = clsRCB_DrawingXData.Create_Preview_Drawing(previewContent)
        Try_Split_Ex_Add_Preview_Regions(content, physicalClip.GetValueOrDefault(clip), scale, preview)
        body = New PreparedPartBody With {.NativeDrawing = native, .PreviewDrawing = preview, .Bounds = clsRCB_SplitPresentation.Get_Bounds(native)}
        Return True
    End Function

    ''' <summary>Lấy mép ngoài thực của toàn bộ vùng gối chứa tim trục; không đoán chiều rộng gối khi dữ liệu hình học thiếu.</summary>
    Private Shared Function Try_Split_Ex_Get_Support_Edge(rendered As cSTR_RCB_RenderResult, axisX As Double, rightEdge As Boolean) As Double
        Dim supportBounds = Rect.Empty
        For Each region In rendered.SupportRegions
            If region Is Nothing OrElse region.Count < 3 Then Continue For
            Dim left = CDbl(region.Min(Function(point) point.X))
            Dim right = CDbl(region.Max(Function(point) point.X))
            If axisX < left - 0.001 OrElse axisX > right + 0.001 Then Continue For
            Dim bottom = CDbl(region.Min(Function(point) point.Y))
            Dim top = CDbl(region.Max(Function(point) point.Y))
            supportBounds.Union(New Rect(left, bottom, right - left, top - bottom))
        Next
        If supportBounds.IsEmpty Then Throw New InvalidOperationException("Không xác định được mép gối tại trục X = " & axisX.ToString("0.###") & " mm.")
        If rightEdge Then Return supportBounds.Right
        Return supportBounds.Left
    End Function

    ''' <summary>Cắt vùng nền dầm/cột bằng renderer clip hiện có rồi giữ riêng trong preview đoạn; không thêm vùng tô vào NativeDrawing hoặc thay bounds bố trí.</summary>
    Private Shared Sub Try_Split_Ex_Add_Preview_Regions(content As KCS_DrawingObjectData, clip As Rect, scale As Integer, preview As KCS_DrawingObjectData)
        Dim regions As New KCS_DrawingObjectData()
        For Each polygon In content.OfType(Of cSTR_DrawingPolygon)()
            If Not polygon.is_NotForCAD OrElse polygon.indentify_data Is Nothing Then Continue For
            If polygon.indentify_data.object_type <> ENUM_ElementType.Beam AndAlso polygon.indentify_data.object_type <> ENUM_ElementType.Column Then Continue For
            Dim region = JSON_Make_Copy(polygon)
            region.is_NotForCAD = False
            region.suppress_stroke = True
            region.fill_brush = ENUM_Color.Gray
            region.opacity = 1D
            regions.Add(region)
        Next
        Dim clipper As New clsRCB_PrimitiveClip(scale)
        For Each item In clipper.Clip_Drawing(regions, clip)
            Dim region = DirectCast(item, cSTR_DrawingPolygon)
            region.fill_brush = ENUM_Color.None
            region.stroke_color = ENUM_Color.None
            region.suppress_stroke = True
            region.is_NotForCAD = True
            region.is_ForSelectObject = False
            region.order_id = -2
            preview.Add(region)
        Next
    End Sub

    ''' <summary>Lấy biên bê tông tại X cắt bằng API hình học hiện có rồi thêm break line theo tỷ lệ; ưu tiên thân dầm, dùng gối khi đường cắt nằm trong gối.</summary>
    Private Shared Sub Try_Split_Ex_Add_Break_Line(part As SplitPart, rendered As cSTR_RCB_RenderResult, x As Double, scale As Integer, xdata As String)
        Dim bottom As Decimal
        Dim top As Decimal
        If Not Try_Get_Break_Limits(rendered, x, bottom, top) Then Return
        Dim line = DirectCast(part.Annotations.Add_BreakLine(New cSTR_Point(CDec(x), bottom), New cSTR_Point(CDec(x), top), scale), cSTR_DrawingPolyline)
        line.xdata = xdata
        line.is_NotForCAD = True
        line.is_ForSelectObject = False
    End Sub

    ''' <summary>Tìm biên bê tông tại đường chia để nhận đúng phần nhô của nét ngắt.</summary>
    Private Shared Function Try_Get_Break_Limits(rendered As cSTR_RCB_RenderResult, x As Double, ByRef bottom As Decimal, ByRef top As Decimal) As Boolean
        Dim levels As New List(Of Decimal)()
        Dim regionSets As New List(Of List(Of List(Of cSTR_Point))) From {rendered.BeamRegions, rendered.SupportRegions}
        For Each regions In regionSets
            If regions Is Nothing Then Continue For
            For Each region In regions
                If region Is Nothing OrElse region.Count < 3 Then Continue For
                Dim regionBottom As Decimal
                Dim regionTop As Decimal
                If molRender_Span.RCB_Render_Ex_Try_Get_Vertical_Limits(region, CDec(x), regionBottom, regionTop) Then
                    levels.Add(regionBottom)
                    levels.Add(regionTop)
                End If
            Next
            If levels.Count > 0 Then Exit For
        Next
        If levels.Count = 0 Then Return False
        bottom = levels.Min()
        top = levels.Max()
        Return True
    End Function

    ''' <summary>Lập điểm chia từ bounds hình dọc chưa nới, dự phòng 100 mm mỗi cạnh và kiểm tra thép vật lý; rows là sức chứa hình dọc theo chiều cao, chặn tại N hoặc N - 1 theo cách xếp, không tạo ô dòng cố định.</summary>
    ''' <param name="deferHeightValidation">Nguồn có bố trí lại chiều cao kiểm tra H sau khi dựng từng đoạn; caller hình học cũ vẫn kiểm tra chiều cao bounds đầu vào.</param>
    ''' <param name="dimensionClearances">Bề rộng tối thiểu phần DIM còn thấy dựa trên glyph/dấu đầu; Nothing giữ nguyên contract lập điểm chia hình học cũ.</param>
    Public Shared Function Try_Plan(bounds As Rect, bars As List(Of List(Of cSTR_Point)), settings As SplitSettings, ByRef cuts As List(Of Double), ByRef rows As Integer, msg_error As List(Of String), Optional deferHeightValidation As Boolean = False, Optional dimensionClearances As Dictionary(Of cSTR_DrawingDIM, Double) = Nothing) As Boolean
        Return Try_Plan_Ex_With_Glyph_Bounds(bounds, bars, settings, cuts, rows, msg_error, deferHeightValidation, dimensionClearances, Nothing)
    End Function

    ''' <summary>Lập điểm cắt theo vùng chữ thực, bề rộng khung và chiều dài thép tối thiểu.</summary>
    Private Shared Function Try_Plan_Ex_With_Glyph_Bounds(bounds As Rect, bars As List(Of List(Of cSTR_Point)), settings As SplitSettings, ByRef cuts As List(Of Double), ByRef rows As Integer, msg_error As List(Of String), deferHeightValidation As Boolean, dimensionClearances As Dictionary(Of cSTR_DrawingDIM, Double), cutGlyphBounds As Dictionary(Of cSTR_DrawingDIM, Rect), Optional validatePart As Func(Of Integer, Integer, Double, Double, Double?) = Nothing,
                                                       Optional limitNoteWidth As Func(Of Integer, Double, Double, Double, Double) = Nothing) As Boolean
        cuts = Nothing
        rows = 0
        If Not Validate(settings, msg_error) Then Return False
        Dim inset = Math.Max(CDbl(settings.Margin * settings.Scale), CornerSizeOnPaper * settings.Scale)
        Dim width As Double = CDbl(settings.B * settings.Scale) - 2D * inset - 2D * BoundsPadding
        Dim height As Double = CDbl(settings.H * settings.Scale) - 2D * inset
        If bounds.IsEmpty OrElse bounds.Width <= 0 OrElse bounds.Height <= 0 Then
            msg_error.Add("Bounds dầm không có kích thước hợp lệ.")
            Return False
        End If
        Dim occupiedHeight As Double = bounds.Height + 2D * BoundsPadding
        If Not deferHeightValidation AndAlso occupiedHeight > height + 0.0001 Then
            Dim suggestedSpaceHeight As Double = Math.Ceiling(occupiedHeight + 2D * inset)
            Dim sizeMessage As String = "Bounds sau nới cao " & occupiedHeight.ToString("0.##") & " mm; vùng dùng được " & height.ToString("0.##") & " mm."
            Dim settingMessage As String = "Cần chiều cao không gian vẽ H từ " & suggestedSpaceHeight.ToString("0") & " mm."
            msg_error.Add(sizeMessage & Environment.NewLine & settingMessage)
            Return False
        End If
        Dim rowGap As Double = CornerSizeOnPaper * settings.Scale
        rows = Math.Max(1, CInt(Math.Floor((height + rowGap) / (occupiedHeight + rowGap))))
        Dim maximumElevationRows = settings.MaxRows
        If settings.Arrangement = SplitArrangement.Sections_With_Elevation Then maximumElevationRows -= 1
        rows = Math.Min(rows, maximumElevationRows)
        Dim firstCount As Double = Math.Ceiling(bounds.Width / width)
        If firstCount > 4096 Then
            msg_error.Add("Số đoạn vượt giới hạn xử lý 4.096 đoạn cho một dầm.")
            Return False
        End If
        Dim initialCount As Integer = Math.Max(1, CInt(firstCount))
        Dim renderBudget As Integer = 64
        For count As Integer = initialCount To Math.Min(4096, initialCount + 255)
            Dim trial As New List(Of Double) From {bounds.Left}
            For cutIndex As Integer = 1 To count - 1
                Dim previous = trial.Last()
                Dim ideal = bounds.Left + bounds.Width * cutIndex / count
                Dim lower = Math.Max(previous + 0.0001, bounds.Right - (count - cutIndex) * width)
                Dim upper = Math.Min(previous + width, bounds.Right - 0.0001)
                If limitNoteWidth IsNot Nothing Then upper = limitNoteWidth(cutIndex - 1, previous, upper, width)
                Dim checkCut As Func(Of Double, Double?) = Nothing
                If validatePart IsNot Nothing Then
                    ideal = upper
                    Dim partIndex = cutIndex - 1
                    Dim partCount = count
                    checkCut = Function(value)
                                   Dim overflow = validatePart(partIndex, partCount, previous, value)
                                   If overflow.HasValue Then renderBudget -= 1
                                   Return overflow
                               End Function
                End If
                Dim chosen As Double
                If Not Try_Plan_Ex_Find_Cut(ideal, lower, upper, trial, bars, chosen, dimensionClearances, cutGlyphBounds, checkCut, settings.Scale) Then Exit For
                trial.Add(chosen)
            Next
            If trial.Count = count AndAlso bounds.Right - trial.Last() <= width + 0.0001 Then
                If validatePart Is Nothing OrElse Not validatePart(count - 1, count, trial.Last(), bounds.Right).HasValue Then
                    trial.Add(bounds.Right)
                    cuts = trial
                    Return True
                End If
                renderBudget -= 1
            End If
            If renderBudget <= 0 Then Exit For
        Next
        msg_error.Add($"Chưa tìm được cách chia vừa vùng, giữ chữ DIM nguyên vẹn và bảo đảm phần thanh thép mỗi phía tối thiểu {MinimumSteelPieceLength:0} mm sau 256 phương án số đoạn; hãy kiểm tra dầm hoặc kích thước vùng.")
        Return False
    End Function

    ''' <summary>Thu giới hạn phải theo phần nhô của các hàng đã thuộc đoạn. Khi thêm một hàng làm vượt bề rộng, thử cắt ngay trước chân chỉ của hàng đó.</summary>
    Private Shared Function Try_Split_Ex_Plan_Free_Ex_Limit_Note_Width(left As Double, occupiedLeft As Double, limit As Double, width As Double, notes As List(Of KeyValuePair(Of Double, Rect))) As Double
        Dim occupiedRight = left
        For Each note In notes
            Dim footX = note.Key
            If footX < left - 0.000001D Then Continue For
            If footX >= limit - 0.000001D Then Exit For

            Dim nextLeft = Math.Min(occupiedLeft, note.Value.Left)
            Dim nextRight = Math.Max(occupiedRight, note.Value.Right)
            Dim limitForRow = nextLeft + width
            If footX >= limitForRow - 0.000001D OrElse nextRight > limitForRow + 0.0001D Then Return footX

            occupiedLeft = nextLeft
            occupiedRight = nextRight
            limit = Math.Min(limit, limitForRow)
        Next
        Return limit
    End Function

    ''' <summary>Tạo ứng viên tại điểm dự kiến, biên chiều rộng và biên vùng thép ngắn; chọn gần nhất, hòa thì chọn X nhỏ hơn.</summary>
    Private Shared Function Try_Plan_Ex_Find_Cut(ideal As Double, lower As Double, upper As Double, previousCuts As List(Of Double), bars As List(Of List(Of cSTR_Point)), ByRef chosen As Double, Optional dimensionClearances As Dictionary(Of cSTR_DrawingDIM, Double) = Nothing, Optional cutGlyphBounds As Dictionary(Of cSTR_DrawingDIM, Rect) = Nothing, Optional validateCut As Func(Of Double, Double?) = Nothing, Optional drawingScale As Integer = 1) As Boolean
        If lower > upper Then Return False
        Dim candidates As New List(Of Double) From {Math.Max(lower, Math.Min(upper, ideal)), lower, upper}
        If cutGlyphBounds IsNot Nothing Then
            For Each glyph In cutGlyphBounds.Values
                candidates.Add(glyph.Left)
                candidates.Add(glyph.Right)
            Next
        End If
        If dimensionClearances IsNot Nothing Then
            For Each entry In dimensionClearances
                Dim left = Math.Min(entry.Key.x1, entry.Key.x2)
                Dim right = Math.Max(entry.Key.x1, entry.Key.x2)
                candidates.AddRange(New Double() {left, right, left + entry.Value, right - entry.Value})
            Next
        End If
        If bars IsNot Nothing Then
            For Each path In bars
                candidates.Add(CDbl(path(0).X))
                Dim stations As New List(Of Double) From {0}
                For index As Integer = 1 To path.Count - 1
                    stations.Add(stations.Last() + CDbl(New cSTR_Line(path(index - 1), path(index)).Get_L()))
                    candidates.Add(CDbl(path(index).X))
                Next
                Dim anchors As New List(Of Double) From {0, stations.Last()}
                For Each previous In previousCuts.Skip(1)
                    anchors.AddRange(Try_Plan_Ex_Intersections(path, stations, previous))
                Next
                For Each anchor In anchors
                    For Each target In New Double() {anchor - MinimumSteelPieceLength, anchor + MinimumSteelPieceLength}
                        For index As Integer = 1 To path.Count - 1
                            Dim length = stations(index) - stations(index - 1)
                            If length <= 0 OrElse target < stations(index - 1) OrElse target > stations(index) Then Continue For
                            Dim fraction = (target - stations(index - 1)) / length
                            candidates.Add(CDbl(path(index - 1).X) + fraction * CDbl(path(index).X - path(index - 1).X))
                        Next
                    Next
                Next
            Next
        End If
        Dim eligible = candidates.Where(Function(value) value >= lower - 0.000001 AndAlso value <= upper + 0.000001).Distinct().ToList()
        eligible = eligible.OrderBy(Function(value) Math.Round(Math.Abs(value - ideal), 6)).ThenBy(Function(value) value).ToList()
        Dim retries As Integer = 0
        Dim nextCandidate As Integer = 0
        While nextCandidate < eligible.Count
            Dim candidate = eligible(nextCandidate)
            nextCandidate += 1
            Dim fitsLabels As Boolean = True
            If cutGlyphBounds IsNot Nothing Then
                For Each entry In cutGlyphBounds
                    Dim left = Math.Min(entry.Key.x1, entry.Key.x2)
                    Dim right = Math.Max(entry.Key.x1, entry.Key.x2)
                    If candidate > left + 0.001D AndAlso candidate < right - 0.001D Then Continue For
                    If candidate > entry.Value.Left AndAlso candidate < entry.Value.Right Then
                        fitsLabels = False
                        Exit For
                    End If
                Next
            End If
            If Not fitsLabels Then Continue While
            If dimensionClearances IsNot Nothing Then
                For Each entry In dimensionClearances
                    Dim left = Math.Min(entry.Key.x1, entry.Key.x2)
                    Dim right = Math.Max(entry.Key.x1, entry.Key.x2)
                    If candidate <= left + 0.001 OrElse candidate >= right - 0.001 Then Continue For
                    Dim visibleLeft = left
                    For Each previous In previousCuts
                        If previous > left AndAlso previous < candidate Then visibleLeft = Math.Max(visibleLeft, previous)
                    Next
                    If candidate - visibleLeft < entry.Value - 0.001 OrElse right - candidate < entry.Value - 0.001 Then
                        fitsLabels = False
                        Exit For
                    End If
                Next
            End If
            If Not fitsLabels Then Continue While
            If Try_Plan_Ex_Valid_Steel(candidate, previousCuts, bars) Then
                If validateCut IsNot Nothing Then
                    Dim overflow = validateCut(candidate)
                    If overflow.HasValue Then
                        retries += 1
                        If retries >= 16 Then Return False
                        'Lùi đúng phần nhô đã đo. Nếu chưa đo được bề rộng, thử lùi một khoảng nhỏ trên giấy.
                        Dim retreat = overflow.Value
                        If retreat <= 0D Then retreat = drawingScale / 4D
                        Dim shorter = candidate - retreat
                        If shorter >= lower AndAlso Not eligible.Contains(shorter) Then
                            Dim nextIndex = eligible.FindIndex(nextCandidate, Function(value) value < shorter)
                            If nextIndex < 0 Then nextIndex = eligible.Count
                            eligible.Insert(nextIndex, shorter)
                        End If
                        Continue While
                    End If
                End If
                chosen = candidate
                Return True
            End If
        End While
        Return False
    End Function

    ''' <summary>Trả lý trình dọc đường thép tại giao điểm với đường chia đứng, bỏ tiếp xúc tại đầu/cuối thanh.</summary>
    Private Shared Function Try_Plan_Ex_Intersections(path As List(Of cSTR_Point), stations As List(Of Double), x As Double) As List(Of Double)
        Dim result As New List(Of Double)()
        For index As Integer = 1 To path.Count - 1
            Dim x1 = CDbl(path(index - 1).X)
            Dim x2 = CDbl(path(index).X)
            If Math.Abs(x2 - x1) < 0.000001 Then Continue For
            Dim fraction = (x - x1) / (x2 - x1)
            If fraction < 0 OrElse fraction > 1 Then Continue For
            Dim station = stations(index - 1) + fraction * (stations(index) - stations(index - 1))
            If station > 0.000001 AndAlso station < stations.Last() - 0.000001 Then result.Add(station)
        Next
        Return result.Distinct().OrderBy(Function(value) value).ToList()
    End Function

    ''' <summary>Kiểm tra chiều dài tối thiểu của mọi phần đường thép, kể cả phần giữa hai điểm chia.</summary>
    Private Shared Function Try_Plan_Ex_Valid_Steel(x As Double, previousCuts As List(Of Double), bars As List(Of List(Of cSTR_Point))) As Boolean
        If bars Is Nothing Then Return True
        For Each path In bars
            Dim stations As New List(Of Double) From {0}
            For index As Integer = 1 To path.Count - 1
                stations.Add(stations.Last() + CDbl(New cSTR_Line(path(index - 1), path(index)).Get_L()))
            Next
            Dim intersections = Try_Plan_Ex_Intersections(path, stations, x)
            If intersections.Count = 0 Then Continue For
            intersections.Add(0)
            intersections.Add(stations.Last())
            For Each previous In previousCuts.Skip(1)
                intersections.AddRange(Try_Plan_Ex_Intersections(path, stations, previous))
            Next
            intersections = intersections.Distinct().OrderBy(Function(value) value).ToList()
            For index As Integer = 1 To intersections.Count - 1
                If intersections(index) - intersections(index - 1) < MinimumSteelPieceLength - 0.0001 Then Return False
            Next
        Next
        Return True
    End Function

    ''' <summary>Xếp hình dọc theo giới hạn dòng và chiều cao thực; cách ghép dành đủ số hàng mặt cắt theo bề rộng riêng, giữ lề và khoảng hở ô góc.</summary>
    Private Shared Sub Try_Split_Ex_Place(settings As SplitSettings, result As SplitResult)
        Dim height = CDbl(settings.H * settings.Scale)
        Dim corner As Double = CornerSizeOnPaper * settings.Scale
        Dim inset = Math.Max(CDbl(settings.Margin * settings.Scale), corner)
        Dim usableHeight = height - 2D * inset
        Dim regionIndex As Integer = 0
        Dim regionParts As New List(Of SplitPart)()
        Dim frameHeight As Double = 0D
        Dim maximumRows = settings.MaxRows
        Dim matchSections = settings.Arrangement = SplitArrangement.Sections_With_Elevation
        If matchSections Then maximumRows -= 1
        For Each part In result.Parts
            Dim proposedFrameHeight = Math.Max(frameHeight, part.Bounds.Height)
            Dim proposedRows = regionParts.Count + 1
            Dim requiredHeight = proposedRows * proposedFrameHeight + (proposedRows - 1) * corner
            Dim fitsSections = True
            If matchSections Then
                Dim elevationHeight = regionParts.Sum(Function(row) row.Bounds.Height) + part.Bounds.Height + regionParts.Count * corner
                requiredHeight = elevationHeight
                Dim sections = regionParts.SelectMany(Function(row) row.Sections).Concat(part.Sections).
                    GroupBy(Function(section) section.SectionId).Select(Function(group) group.First()).ToList()
                If sections.Count > 0 Then
                    Dim region As New Rect(0D, -height, CDbl(settings.B * settings.Scale), height)
                    If regionParts.Count > 0 Then region = result.Regions(regionIndex)
                    Dim rowTop = region.Bottom - inset - elevationHeight - corner
                    fitsSections = Try_Split_Ex_Section_Group_Fits(settings, region, rowTop, settings.MaxRows - proposedRows, sections)
                End If
            End If
            If regionParts.Count > 0 AndAlso (proposedRows > maximumRows OrElse requiredHeight > usableHeight + 0.0001 OrElse Not fitsSections) Then
                regionParts.Clear()
                frameHeight = 0D
            End If
            If regionParts.Count = 0 Then
                regionIndex = Try_Split_Ex_Add_Region(settings, result)
            End If
            regionParts.Add(part)
            frameHeight = Math.Max(frameHeight, part.Bounds.Height)
            Dim regionX = result.Regions(regionIndex).Left
            Dim nextTop = -inset
            For rowIndex As Integer = 0 To regionParts.Count - 1
                Dim placedPart = regionParts(rowIndex)
                Dim occupied = placedPart.Bounds
                Dim targetLeft = regionX + inset
                Dim targetTop = -inset - rowIndex * (frameHeight + corner)
                If matchSections Then targetTop = nextTop
                Dim shiftX = targetLeft - occupied.Left
                Dim shiftY = targetTop - occupied.Bottom
                If placedPart.Offset Is Nothing Then placedPart.Offset = New cSTR_Point()
                placedPart.Offset = New cSTR_Point(placedPart.Offset.X + CDec(shiftX), placedPart.Offset.Y + CDec(shiftY))
                placedPart.Bounds = New Rect(targetLeft, targetTop - occupied.Height, occupied.Width, occupied.Height)
                placedPart.RegionIndex = regionIndex
                nextTop = placedPart.Bounds.Top - corner
            Next
        Next
    End Sub

    ''' <summary>Làm đều khung trong từng vùng rồi căn tiêu đề theo tâm khung; giữ mép trái/mép trên, bounds xếp chỗ, clip, Offset và hình dầm.</summary>
    Private Shared Sub Try_Split_Ex_Equalize_Bounds(settings As SplitSettings, result As SplitResult)
        Dim corner = CornerSizeOnPaper * settings.Scale
        For Each region In result.Parts.GroupBy(Function(part) part.RegionIndex)
            Dim width = region.Max(Function(part) part.Bounds.Width)
            Dim height = region.Max(Function(part) part.Bounds.Height)
            For Each part In region
                Dim displayHeight = height
                If settings.Arrangement = SplitArrangement.Sections_With_Elevation Then displayHeight = part.Bounds.Height
                Dim bounds As New Rect(part.Bounds.Left, part.Bounds.Bottom - displayHeight, width, displayHeight)
                part.DisplayBounds = bounds
                Dim titleCenterX As Decimal = CDec(bounds.Left + bounds.Width / 2D) - part.Offset.X
                Dim titles = part.Annotations.OfType(Of cSTR_DrawingText)().Where(Function(text) text.xdata = "RCB_SPLIT_TITLE")
                For Each title In titles
                    title.insertPoint.X = titleCenterX
                    title.hAlign = ENUM_TextHAlign.Center
                Next
                If part.NativeDrawing IsNot Nothing Then
                    Dim finalDrawing As New KCS_DrawingObjectData()
                    finalDrawing.AddRange(part.NativeDrawing)
                    finalDrawing.AddRange(part.Annotations)
                    Dim finalBounds = clsRCB_SplitPresentation.Get_Bounds(finalDrawing)
                    finalBounds.Offset(CDbl(part.Offset.X), CDbl(part.Offset.Y))
                    Dim toleranceBounds = bounds
                    toleranceBounds.Inflate(0.01, 0.01)
                    If Not toleranceBounds.Contains(finalBounds) Then Throw New InvalidOperationException("Nội dung sau căn tên vượt khung trình bày của đoạn chia.")
                End If
                Try_Split_Ex_Rectangle(result.Guides, bounds, ENUM_Color.Blue)
                For Each x In New Double() {bounds.Left - corner, bounds.Right}
                    For Each y In New Double() {bounds.Top - corner, bounds.Bottom}
                        Try_Split_Ex_Rectangle(result.Guides, New Rect(x, y, corner, corner), ENUM_Color.Gray, layer:=ENUM_DrawingObjectLayer.KHONG_IN)
                    Next
                Next
            Next
        Next
    End Sub

    ''' <summary>Xếp mặt cắt theo bounds thật và giới hạn dòng; settingsAt cung cấp cỡ từng khung khi chia lại, extraSources giữ mặt cắt còn lại từ các khung cũ. Kiểm tra vừa vùng và thêm dấu góc bằng cùng lõi, không đổi primitive nguồn.</summary>
    Private Shared Sub Try_Split_Ex_Place_Sections(settings As SplitSettings, result As SplitResult, Optional settingsAt As Func(Of Integer, SplitSettings) = Nothing, Optional extraSources As List(Of SplitSection) = Nothing)
        If result.Regions.Count = 0 Then Try_Split_Ex_Add_Region(settings, result)
        Dim longitudinalRegionCount = result.Regions.Count
        Dim matchSections = settings.Arrangement = SplitArrangement.Sections_With_Elevation
        For originIndex As Integer = 0 To longitudinalRegionCount - 1
            If Not matchSections AndAlso originIndex <> longitudinalRegionCount - 1 Then Continue For
            If settingsAt IsNot Nothing Then settings = settingsAt(originIndex)
            Dim currentOrigin As Integer = originIndex
            Dim parts = result.Parts.Where(Function(part) part.RegionIndex = currentOrigin).ToList()
            Dim sourceParts = parts
            If Not matchSections Then sourceParts = result.Parts
            Dim sources As New List(Of SplitSection)()
            Dim seen As New HashSet(Of Integer)()
            Dim sourceRegions As New Dictionary(Of SplitSection, Integer)()
            For Each part In sourceParts
                For Each source In part.Sections
                    If seen.Add(source.SectionId) Then
                        sources.Add(source)
                        sourceRegions.Add(source, part.RegionIndex)
                    End If
                Next
            Next
            If extraSources IsNot Nothing AndAlso (Not matchSections OrElse originIndex = 0) Then
                For Each source In extraSources
                    If sources.Any(Function(item) item.SectionId = source.SectionId) Then Continue For
                    sources.Add(source)
                    sourceRegions.Add(source, originIndex)
                Next
            End If
            If sources.Count = 0 Then Continue For
            Dim regionIndex = originIndex
            Dim region = result.Regions(regionIndex)
            Dim gap = CornerSizeOnPaper * settings.Scale
            Dim inset = Math.Max(CDbl(settings.Margin * settings.Scale), gap)
            Dim rowTop = region.Bottom - inset
            If parts.Count > 0 Then
                rowTop = parts.Min(Function(part) part.Bounds.Bottom) - parts.Max(Function(part) part.Bounds.Height) - gap
                If matchSections Then rowTop = parts.Min(Function(part) part.Bounds.Top) - gap
            End If
            Dim availableRows = settings.MaxRows - parts.Count
            Dim pending As New List(Of SplitSection)()
            For Each source In sources
                Dim proposed As New List(Of SplitSection)(pending)
                proposed.Add(source)
                If Not Try_Split_Ex_Section_Group_Fits(settings, region, rowTop, availableRows, proposed) Then
                    If pending.Count > 0 Then Try_Split_Ex_Place_Section_Group(settings, result, pending, sourceRegions, regionIndex, rowTop)
                    pending.Clear()
                    If settingsAt IsNot Nothing Then settings = settingsAt(result.Regions.Count)
                    gap = CornerSizeOnPaper * settings.Scale
                    inset = Math.Max(CDbl(settings.Margin * settings.Scale), gap)
                    regionIndex = Try_Split_Ex_Add_Region(settings, result)
                    region = result.Regions(regionIndex)
                    rowTop = region.Bottom - inset
                    availableRows = settings.MaxRows
                    proposed = New List(Of SplitSection) From {source}
                    If Not Try_Split_Ex_Section_Group_Fits(settings, region, rowTop, availableRows, proposed) Then
                        Throw New InvalidOperationException("Không đủ chỗ cho khung mặt cắt " & source.SectionId.ToString() & " sau khi chừa dấu góc.")
                    End If
                End If
                pending.Add(source)
            Next
            If pending.Count > 0 Then Try_Split_Ex_Place_Section_Group(settings, result, pending, sourceRegions, regionIndex, rowTop)
        Next
    End Sub

    ''' <summary>Chia mặt cắt thành các hàng theo bề rộng thật và thứ tự nguồn; trả chiều cao mm mô hình gồm khe giữa hàng, không nới lại bounds hoặc sửa nguồn.</summary>
    Private Shared Function Arrange_Sections(sources As List(Of SplitSection), availableWidth As Double, gap As Double, ByRef rows As List(Of List(Of SplitSection)), ByRef occupiedHeight As Double) As Boolean
        rows = New List(Of List(Of SplitSection))()
        occupiedHeight = 0D
        Dim current As New List(Of SplitSection)()
        Dim rowWidth As Double = 0D
        Dim rowHeight As Double = 0D
        For Each section In sources
            Dim bounds = section.SourceBounds
            If bounds.Width > availableWidth + 0.0001D Then Return False
            Dim requiredWidth = bounds.Width
            If current.Count > 0 Then requiredWidth += rowWidth + gap
            If current.Count > 0 AndAlso requiredWidth > availableWidth + 0.0001D Then
                rows.Add(current)
                occupiedHeight += rowHeight + gap
                current = New List(Of SplitSection)()
                rowWidth = 0D
                rowHeight = 0D
            End If
            If current.Count > 0 Then rowWidth += gap
            current.Add(section)
            rowWidth += bounds.Width
            rowHeight = Math.Max(rowHeight, bounds.Height)
        Next
        If current.Count > 0 Then
            rows.Add(current)
            occupiedHeight += rowHeight
        End If
        Return True
    End Function

    ''' <summary>Kiểm tra nhóm mặt cắt bằng cùng cách chia hàng theo bounds thật dùng lúc đặt hình; tính đủ số dòng, khoảng hở và lề ô góc.</summary>
    Private Shared Function Try_Split_Ex_Section_Group_Fits(settings As SplitSettings, region As Rect, rowTop As Double, availableRows As Integer, sources As List(Of SplitSection)) As Boolean
        If availableRows < 1 OrElse sources.Count = 0 Then Return False
        Dim gap = CornerSizeOnPaper * settings.Scale
        Dim inset = Math.Max(CDbl(settings.Margin * settings.Scale), gap)
        Dim usableWidth = region.Width - 2D * inset
        Dim rows As List(Of List(Of SplitSection)) = Nothing
        Dim requiredHeight As Double
        If Not Arrange_Sections(sources, usableWidth, gap, rows, requiredHeight) Then Return False
        If rows.Count > availableRows Then Return False
        Return rowTop - requiredHeight >= region.Top + inset - 0.0001D
    End Function

    ''' <summary>Đặt nhóm theo các hàng đã tính bằng bề rộng thật; chiều cao trình bày bằng nhau trong từng hàng, giữ hình học nguồn và dấu góc.</summary>
    Private Shared Sub Try_Split_Ex_Place_Section_Group(settings As SplitSettings, result As SplitResult, sources As List(Of SplitSection), sourceRegions As Dictionary(Of SplitSection, Integer), regionIndex As Integer, rowTop As Double)
        Dim region = result.Regions(regionIndex)
        Dim gap = CornerSizeOnPaper * settings.Scale
        Dim inset = Math.Max(CDbl(settings.Margin * settings.Scale), gap)
        Dim rows As List(Of List(Of SplitSection)) = Nothing
        Dim occupiedHeight As Double
        If Not Arrange_Sections(sources, region.Width - 2D * inset, gap, rows, occupiedHeight) Then Throw New InvalidOperationException("Mặt cắt vượt bề rộng vùng sử dụng.")
        Dim top = rowTop
        For Each row In rows
            Dim height = row.Max(Function(source) source.SourceBounds.Height)
            Dim left = region.Left + inset
            For Each source In row
                Dim offset As New cSTR_Point(CDec(left - source.SourceBounds.Left), CDec(top - source.SourceBounds.Bottom))
                Dim bounds As New Rect(left, top - source.SourceBounds.Height, source.SourceBounds.Width, source.SourceBounds.Height)
                Dim displayBounds As New Rect(left, top - height, source.SourceBounds.Width, height)
                result.Sections.Add(New SplitSection With {
                    .BeamId = source.BeamId, .BeamName = source.BeamName, .SectionId = source.SectionId,
                    .FramedScale = source.FramedScale, .SectionKey = source.SectionKey, .JoinSupportIndex = source.JoinSupportIndex,
                    .Drawing = source.Drawing, .SourceBounds = source.SourceBounds, .Offset = offset, .Bounds = bounds, .DisplayBounds = displayBounds,
                    .OriginRegionIndex = sourceRegions(source), .RegionIndex = regionIndex})
                Dim identity = "RCB_SECTION_" & source.SectionId.ToString(Globalization.CultureInfo.InvariantCulture)
                Try_Split_Ex_Rectangle(result.Guides, displayBounds, ENUM_Color.Gray, identity & "|RCB_NON_PRINT_SECTION_BOUNDS")
                For Each x In New Double() {displayBounds.Left - gap, displayBounds.Right}
                    For Each y In New Double() {displayBounds.Top - gap, displayBounds.Bottom - gap}
                        Try_Split_Ex_Rectangle(result.Guides, New Rect(x, y, gap, gap), ENUM_Color.Gray, identity & "|RCB_NON_PRINT_SECTION_CORNERS", ENUM_DrawingObjectLayer.KHONG_IN)
                    Next
                Next
                left += source.SourceBounds.Width + gap
            Next
            top -= height + gap
        Next
    End Sub

    ''' <summary>Tạo đúng một vùng B × H mới bên phải, cách vùng trước B/2 và thẳng mép trên; trả chỉ số vùng bắt đầu từ 0.</summary>
    Private Shared Function Try_Split_Ex_Add_Region(settings As SplitSettings, result As SplitResult) As Integer
        Dim index = result.Regions.Count
        Dim width = CDbl(settings.B * settings.Scale)
        Dim height = CDbl(settings.H * settings.Scale)
        Dim left As Double = 0D
        If result.Regions.Count > 0 Then left = result.Regions.Last().Right + width / 2D
        Dim bounds As New Rect(left, -height, width, height)
        result.Regions.Add(bounds)
        result.RegionCount = result.Regions.Count
        Try_Split_Ex_Rectangle(result.Guides, bounds, ENUM_Color.Gray, "RCB_SPLIT_REGION_" & index.ToString(), ENUM_DrawingObjectLayer.BORDER)
        Return index
    End Function

    ''' <summary>Thêm bounds sắp xếp HIDDEN, khung không gian vẽ BORDER hoặc ô góc KHONG_IN theo layer được chọn. Chỉ hiển thị, không tham gia chọn hoặc xuất CAD.</summary>
    Private Shared Sub Try_Split_Ex_Rectangle(drawing As KCS_DrawingObjectData, bounds As Rect, color As ENUM_Color, Optional xdata As String = "", Optional layer As ENUM_DrawingObjectLayer = ENUM_DrawingObjectLayer.HIDDEN)
        Dim frame = drawing.Add_Rectangule(CDec(bounds.Left), CDec(bounds.Top), CDec(bounds.Right), CDec(bounds.Bottom), layer)
        frame.is_closed = True
        frame.stroke_color = color
        frame.line_thickness = ENUM_LineThickness.Thin
        frame.is_ForSelectObject = False
        frame.is_NotForCAD = True
        frame.xdata = xdata
    End Sub
End Class
