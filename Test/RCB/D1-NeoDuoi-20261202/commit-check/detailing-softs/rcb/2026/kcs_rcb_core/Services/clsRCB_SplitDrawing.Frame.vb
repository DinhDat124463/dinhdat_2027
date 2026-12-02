Imports System.Linq
Imports System.Windows
Imports kcs_common.clsFunc_JSON
Imports kcs_rcb_core.clsSYS_VAR
Imports kcs_rcb_core.clsRCB_SplitData
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_common.clsSYS_TYPE

''' <summary>Thay riêng khung của từng dầm trên bản chụp độc lập; không scale primitive hoặc sửa kết quả các dầm khác.</summary>
Partial Public NotInheritable Class clsRCB_SplitDrawing
    ''' <summary>Ước tính từ khoảng X nguồn đã dựng của mặt đứng. Phép đo chỉ chọn mức để thử, chưa kiểm tra bố trí mặt cắt.</summary>
    Public Shared Function Estimate_Larger_Frame_Factor(group As SplitBeamLayout) As Decimal
        Dim settings = group.Settings
        Dim elevationScale = group.SourceContext.Beam.FramedElevationScale.GetValueOrDefault(settings.Scale)
        Dim frameScale = settings.SpaceScale
        If frameScale <= 0 Then frameScale = settings.Scale
        Dim left = group.Layout.Parts.Min(Function(part) part.Clip.Left)
        Dim right = group.Layout.Parts.Max(Function(part) part.Clip.Right)
        Dim inset = Math.Max(CDbl(settings.Margin * settings.Scale), CornerSizeOnPaper * settings.Scale)
        Dim requiredWidth = (right - left) * frameScale / elevationScale + 2D * (inset + BoundsPadding)
        Dim baseWidth = CDbl(settings.B * settings.Scale)
        If requiredWidth <= baseWidth * 1.1D Then Return 1.1D
        If requiredWidth <= baseWidth * 1.15D Then Return 1.15D
        Return 0D
    End Function

    ''' <summary>Đổi cùng hệ số cho các khóa (ID dầm, chỉ số khung) trên một bản sao; gán đủ hệ số trước khi chia mỗi dầm một lần từ khung chọn đầu tiên. Lỗi bất kỳ dầm nào không trả kết quả một phần.</summary>
    Public Shared Function Try_Scale_Spaces(source As SplitResult, targets As IEnumerable(Of Tuple(Of Integer, Integer)), factor As Decimal, ByRef result As SplitResult, msg_error As List(Of String), Optional progress As Action(Of String, Integer, Integer) = Nothing) As Boolean
        Return Try_Scale_Spaces_Ex_Run(source, targets, factor, Nothing, result, msg_error, progress)
    End Function

    ''' <summary>Đặt mọi vùng của các dầm đang xem về khung gốc, kể cả hệ số của vùng chưa xuất hiện trên bản vẽ.</summary>
    Friend Shared Function Try_Reset_Spaces(source As SplitResult, beamIds As IEnumerable(Of Integer), ByRef result As SplitResult, msg_error As List(Of String), Optional progress As Action(Of String, Integer, Integer) = Nothing) As Boolean
        Return Try_Scale_Spaces_Ex_Run(source, Nothing, 1D, New HashSet(Of Integer)(beamIds), result, msg_error, progress)
    End Function

    Private Shared Function Try_Scale_Spaces_Ex_Run(source As SplitResult, targets As IEnumerable(Of Tuple(Of Integer, Integer)), factor As Decimal, resetBeamIds As HashSet(Of Integer), ByRef result As SplitResult, msg_error As List(Of String), progress As Action(Of String, Integer, Integer)) As Boolean
        msg_error.Clear()
        result = Nothing
        Try
            If source Is Nothing Then Throw New InvalidOperationException("Chưa có kết quả chia dầm.")
            If factor <= 0D Then Throw New InvalidOperationException("Hệ số scale khung phải lớn hơn 0.")
            Dim selected As List(Of Tuple(Of Integer, Integer))
            Dim selectedFrameKeys As New HashSet(Of Integer)()
            Dim firstMutableFrame As Integer = 0
            If resetBeamIds IsNot Nothing Then
                selected = resetBeamIds.Select(Function(beamId) Tuple.Create(beamId, 0)).ToList()
            Else
                If targets Is Nothing Then Throw New InvalidOperationException("Chưa chọn không gian vẽ.")
                Dim requested = targets.ToList()
                selected = Try_Scale_Spaces_Ex_Expand_Shared(source, requested)
                If source.SharedFrames.Count > 0 AndAlso requested.Count > 0 AndAlso requested.All(Function(target) target.Item2 < 0) Then
                    selectedFrameKeys.UnionWith(requested.Select(Function(target) target.Item2))
                    firstMutableFrame = source.SharedFrames.FindIndex(Function(frame) selectedFrameKeys.Contains(frame.Key))
                End If
            End If
            If selected.Count = 0 Then Throw New InvalidOperationException("Chưa chọn không gian vẽ.")
            For Each target In selected
                If target Is Nothing Then Throw New InvalidOperationException("Khóa không gian vẽ không hợp lệ.")
                Dim group = source.BeamLayouts.FirstOrDefault(Function(item) item.BeamId = target.Item1)
                If group Is Nothing OrElse target.Item2 < 0 OrElse target.Item2 >= group.Layout.Regions.Count Then Throw New InvalidOperationException("Không tìm thấy không gian vẽ đã chọn.")
            Next
            Dim groups As New List(Of SplitBeamLayout)(source.BeamLayouts)
            For Each selection In selected.GroupBy(Function(item) item.Item1)
                Dim group = groups.First(Function(item) item.BeamId = selection.Key)
                Dim affected = selection.ToList()
                If (source.UsesBoundLayout AndAlso selectedFrameKeys.Count > 0) OrElse
                   (firstMutableFrame > 0 AndAlso Uses_Sequential_Arrangement(group)) Then
                    Dim displayed = source.PackedBeamLayouts.First(Function(item) item.BeamId = group.BeamId).Layout
                    Dim elevationRegions As New HashSet(Of Integer)()
                    For index = 0 To displayed.Parts.Count - 1
                        If selectedFrameKeys.Contains(source.SharedFrames(displayed.Parts(index).RegionIndex).Key) Then
                            elevationRegions.Add(group.Layout.Parts(index).RegionIndex)
                        End If
                    Next
                    affected.RemoveAll(Function(target) Not elevationRegions.Contains(target.Item2))
                    If affected.Count = 0 Then Continue For
                End If
                Dim baseScale = group.Settings.SpaceScale
                If baseScale <= 0 Then baseScale = group.Settings.Scale
                Dim effectiveScale = factor * baseScale
                Dim scales As New Dictionary(Of Integer, Decimal)(group.SpaceScales)
                Dim context = group.SourceContext
                If resetBeamIds IsNot Nothing Then
                    scales.Clear()
                    If context IsNot Nothing Then
                        context = JSON_Make_Copy(context)
                        context.Beam.SplitSpaceFactors = New Dictionary(Of Integer, Decimal)()
                        context.Beam.SplitSpaceScales = New Dictionary(Of Integer, Decimal)()
                    End If
                Else
                    For Each target In affected
                        If factor = 1D Then
                            scales.Remove(target.Item2)
                        Else
                            scales(target.Item2) = effectiveScale
                        End If
                    Next
                End If
                Dim candidate As New SplitBeamLayout With {.BeamId = group.BeamId, .Settings = group.Settings, .PlanningSettings = group.PlanningSettings, .SourceContext = context, .SpaceScales = scales, .Layout = group.Layout}
                Dim firstRegion = affected.Min(Function(item) item.Item2)
                Dim replacement = Try_Resize_Space_Ex_Resize_Group(candidate, firstRegion, effectiveScale, progress, allowFullReflow:=True)
                groups(groups.IndexOf(group)) = replacement
            Next
            Dim accepted As SplitResult
            If source.UsesBoundLayout Then
                Dim draft As New SplitResult With {.BeamLayouts = groups, .OriginalDrawing = source.OriginalDrawing, .SuccessfulBeamCount = source.SuccessfulBeamCount}
                Dim sectionFactors = Try_Scale_Spaces_Ex_Get_Bound_Section_Factors(source, selectedFrameKeys, firstMutableFrame, factor, resetBeamIds)
                Dim settings = If(groups(0).PlanningSettings, groups(0).Settings)
                accepted = Pack_Bounds(draft, settings.Arrangement, progress, source, firstMutableFrame, sectionFactors)
            ElseIf firstMutableFrame > 0 Then
                progress?.Invoke("Đang tính tọa độ bố trí…", 0, 0)
                Dim draft As New SplitResult With {.BeamLayouts = groups, .OriginalDrawing = source.OriginalDrawing, .SuccessfulBeamCount = source.SuccessfulBeamCount}
                Dim sectionFactors As New Dictionary(Of Tuple(Of Integer, Integer), Decimal)()
                Dim sequentialIds As New HashSet(Of Integer)(groups.Where(AddressOf Uses_Sequential_Arrangement).Select(Function(group) group.BeamId))
                For Each section In source.Sections
                    If section.RegionIndex < firstMutableFrame OrElse Not sequentialIds.Contains(section.BeamId) Then Continue For
                    Dim oldFrame = source.SharedFrames(section.RegionIndex)
                    Dim sectionFactor = oldFrame.Factor
                    If selectedFrameKeys.Contains(oldFrame.Key) Then sectionFactor = factor
                    sectionFactors(Tuple.Create(section.BeamId, section.SectionId)) = sectionFactor
                Next
                accepted = Arrange_Beam_Rows_Ex_Pack_Shared(draft, compactFrames:=False, locked:=source, firstMutableFrame:=firstMutableFrame, sectionFactors:=sectionFactors)
            Else
                accepted = Arrange_Beam_Rows(Try_Resplit_Ex_Combine(groups, source.OriginalDrawing, progress))
            End If
            accepted.SkippedBeamCount = source.SkippedBeamCount
            If resetBeamIds IsNot Nothing Then
                Dim visible = accepted
                If resetBeamIds.Count <> accepted.BeamLayouts.Count Then visible = Select_Split_Result(accepted, resetBeamIds)
                Dim frames = Get_Space_Regions(visible)
                If frames.Count = 0 OrElse frames.Any(Function(frame) Get_Space_Factor(visible, frame.Item1, frame.Item2) <> 1D) Then
                    Throw New InvalidOperationException("Các khung trong phạm vi đang xem chưa cùng về hệ số ×1.")
                End If
            End If
            result = accepted
            Return True
        Catch ex As Exception
            msg_error.Add("Không đổi được hệ số các khung đã chọn: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Ghi hệ số riêng của các mặt cắt nằm trên khung khác với mặt đứng yêu cầu.</summary>
    Private Shared Function Try_Scale_Spaces_Ex_Get_Bound_Section_Factors(source As SplitResult, requested As HashSet(Of Integer), lockedCount As Integer,
                                                                        factor As Decimal, resetBeamIds As HashSet(Of Integer)) As Dictionary(Of Tuple(Of Integer, Integer, Integer), Decimal)
        Dim factors As New Dictionary(Of Tuple(Of Integer, Integer, Integer), Decimal)()
        For Each section In source.Sections
            If section.RegionIndex < lockedCount OrElse resetBeamIds?.Contains(section.BeamId) Then Continue For
            Dim frame = source.SharedFrames(section.RegionIndex)
            Dim origin = source.SharedFrames(section.OriginRegionIndex)
            If requested.Contains(origin.Key) Then
                If requested.Contains(frame.Key) OrElse origin.Factor = frame.Factor Then Continue For
            ElseIf requested.Contains(frame.Key) Then
                factors(Tuple.Create(section.BeamId, section.SectionId, section.SourceRegionIndex)) = factor
                Continue For
            End If
            If frame.Factor <> origin.Factor Then factors(Tuple.Create(section.BeamId, section.SectionId, section.SourceRegionIndex)) = frame.Factor
        Next
        Return factors
    End Function

    ''' <summary>Đọc hệ số khung so với kích thước gốc: dữ liệu tương thích SpaceScales lưu mẫu số hiệu lực = tỷ lệ triển khai × hệ số, không đổi tỷ lệ nội dung.</summary>
    Public Shared Function Get_Space_Factor(group As SplitBeamLayout, regionIndex As Integer) As Decimal
        Dim baseScale = group.Settings.SpaceScale
        If baseScale <= 0 Then baseScale = group.Settings.Scale
        Dim effectiveScale As Decimal = baseScale
        Dim custom As Decimal
        If group.SpaceScales.TryGetValue(regionIndex, custom) Then effectiveScale = custom
        Return effectiveScale / baseScale
    End Function

    ''' <summary>Nhận hệ số khung tuyệt đối như 1; 1,1; 1,2, đổi sang mẫu số hiệu lực trong phiên rồi gọi cùng lõi chia lại; không làm tròn hệ số hoặc nhân dồn.</summary>
    Public Shared Function Try_Scale_Space(source As SplitResult, beamId As Integer, regionIndex As Integer, factor As Decimal, ByRef result As SplitResult, msg_error As List(Of String), Optional progress As Action(Of String, Integer, Integer) = Nothing) As Boolean
        If regionIndex < 0 Then Return Try_Scale_Spaces(source, New List(Of Tuple(Of Integer, Integer)) From {Tuple.Create(beamId, regionIndex)}, factor, result, msg_error, progress)
        msg_error.Clear()
        result = Nothing
        Try
            If factor <= 0D Then Throw New InvalidOperationException("Hệ số scale khung phải lớn hơn 0.")
            If source Is Nothing Then Throw New InvalidOperationException("Chưa có kết quả chia dầm.")
            Dim group = source.BeamLayouts.FirstOrDefault(Function(item) item.BeamId = beamId)
            If group Is Nothing Then Throw New InvalidOperationException("Không tìm thấy dầm của khung chứa.")
            Dim baseScale = group.Settings.SpaceScale
            If baseScale <= 0 Then baseScale = group.Settings.Scale
            Return Try_Resize_Space(source, beamId, regionIndex, factor * baseScale, result, msg_error, progress)
        Catch ex As Exception
            msg_error.Add("Không đổi được hệ số scale khung: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Adapter nhận mẫu số hiệu lực Decimal tương thích, dựng bản sao và chia lại từ khung chọn đến hết dầm; giao diện nhập hệ số qua Try_Scale_Space, không gọi API này bằng hệ số.</summary>
    Public Shared Function Try_Resize_Space(source As SplitResult, beamId As Integer, regionIndex As Integer, spaceScale As Decimal, ByRef result As SplitResult, msg_error As List(Of String), Optional progress As Action(Of String, Integer, Integer) = Nothing) As Boolean
        msg_error.Clear()
        result = Nothing
        Try
            If source Is Nothing Then Throw New InvalidOperationException("Chưa có kết quả chia dầm.")
            Dim group = source.BeamLayouts.FirstOrDefault(Function(item) item.BeamId = beamId)
            If group Is Nothing Then Throw New InvalidOperationException("Không tìm thấy dầm của khung chứa.")
            Dim replacement = Try_Resize_Space_Ex_Resize_Group(group, regionIndex, spaceScale, progress, allowFullReflow:=True)
            Dim groups As New List(Of SplitBeamLayout)(source.BeamLayouts)
            groups(groups.IndexOf(group)) = replacement
            result = Arrange_Beam_Rows(Try_Resplit_Ex_Combine(groups, source.OriginalDrawing, progress, previous:=source))
            Return True
        Catch ex As Exception
            msg_error.Add("Không đổi được tỷ lệ không gian vẽ: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Sắp lại cả dầm gốc và hàng chia sau đổi tỷ lệ bằng bounds thực; chỉ dịch xuống khi các hàng đè nhau, chừa 500 mm và không sửa nguồn.</summary>
    Public Shared Function Arrange_Beam_Rows(source As SplitResult) As SplitResult
        If source.UsesBoundLayout Then Return source
        If Needs_Shared_Arrangement(source) Then Return Arrange_Beam_Rows_Ex_Pack_Shared(source)
        Dim originals = clsRCB_DrawingXData.Copy_Drawing(source.OriginalDrawing)
        Dim bounds = Get_Beam_Bounds(originals)
        Dim groups As New List(Of SplitBeamLayout)()
        Dim nextTop As Double = Double.PositiveInfinity
        Dim neutral As New SplitSettings()
        For Each entry In bounds.OrderByDescending(Function(item) item.Value.Bottom)
            Dim group = source.BeamLayouts.FirstOrDefault(Function(item) item.BeamId = entry.Key)
            Dim area = entry.Value
            If group IsNot Nothing Then
                area.Union(clsRCB_FloorRenderer.Get_Preview_Bounds(group.Layout.Guides))
                For Each part In group.Layout.Parts
                    area.Union(part.Bounds)
                Next
                For Each section In group.Layout.Sections
                    area.Union(section.Bounds)
                Next
            End If
            Dim shiftY As Double = Math.Min(0D, nextTop - area.Bottom)
            If shiftY <> 0D Then
                Dim owned As New KCS_DrawingObjectData()
                For Each item In originals
                    Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
                    Dim detail As String = Nothing
                    If clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail) AndAlso owner.BeamId = entry.Key Then owned.Add(item)
                Next
                clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(owned, New kcs_common.clsSYS_TYPE.cSTR_Point(0D, CDec(shiftY)))
            End If
            If group IsNot Nothing Then
                Dim positioned As New SplitResult()
                Dim copied = Try_Resplit_Ex_Copy_Layout(group.Layout)
                Try_Split_Ex_Append_Beam(neutral, New Rect(0D, shiftY, 0D, 0D), -CDbl(neutral.B * neutral.Scale) / 2D, copied, positioned)
                groups.Add(New SplitBeamLayout With {.BeamId = group.BeamId, .Settings = group.Settings, .PlanningSettings = group.PlanningSettings, .SourceContext = group.SourceContext, .SpaceScales = New Dictionary(Of Integer, Decimal)(group.SpaceScales), .Layout = positioned})
            End If
            nextTop = area.Top + shiftY - 500D
        Next
        Dim result = Try_Resplit_Ex_Combine(groups, originals)
        result.SkippedBeamCount = source.SkippedBeamCount
        Return result
    End Function

    ''' <summary>Chia lại các dầm trong phạm vi yêu cầu, dùng lại hình đã chuẩn bị của dầm khác khi xếp chung.</summary>
    Public Shared Function Try_Resplit(floor As cSTR_Floor, settings As SplitSettings, renderSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, previous As SplitResult, ByRef result As SplitResult, msg_error As List(Of String), Optional progress As Action(Of String, Integer, Integer) = Nothing, Optional originalDrawing As KCS_DrawingObjectData = Nothing) As Boolean
        Return Try_Resplit(floor, settings, renderSettings, notes, previous, result, msg_error, progress, originalDrawing, Nothing)
    End Function

    ''' <summary>Chia lại phạm vi, trả đề xuất khung để xác nhận. Main nhận các dầm hợp lệ và gom lỗi của lượt chia vào failures.</summary>
    Friend Shared Function Try_Resplit(floor As cSTR_Floor, settings As SplitSettings, renderSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, previous As SplitResult, ByRef result As SplitResult, msg_error As List(Of String), progress As Action(Of String, Integer, Integer), originalDrawing As KCS_DrawingObjectData, frameOffers As Dictionary(Of Integer, Decimal), Optional getOriginal As Func(Of KCS_DrawingObjectData) = Nothing, Optional failures As SplitFailureReport = Nothing) As Boolean
        msg_error.Clear()
        result = Nothing
        Dim hasPrevious = previous IsNot Nothing AndAlso previous.BeamLayouts.Count > 0
        If Not hasPrevious AndAlso failures Is Nothing Then
            Return Try_Split(floor, settings, renderSettings, notes, result, msg_error, progress, originalDrawing, frameOffers, getOriginal)
        End If
        If Not Validate(settings, msg_error) Then Return False
        If floor Is Nothing OrElse floor.Beams Is Nothing OrElse floor.Beams.Count = 0 Then
            msg_error.Add("Chưa chọn dầm để chia lại.")
            Return False
        End If
        Try
            Dim groups As New List(Of SplitBeamLayout)()
            Dim getOriginals = getOriginal
            If hasPrevious Then
                groups.AddRange(previous.BeamLayouts)
                getOriginals = Function()
                                   Dim current = originalDrawing
                                   If current Is Nothing AndAlso getOriginal IsNot Nothing Then current = getOriginal()
                                   Return Try_Resplit_Ex_Merge_Originals(previous.OriginalDrawing, current)
                               End Function
            ElseIf originalDrawing IsNot Nothing Then
                getOriginals = Function() originalDrawing
            End If
            Dim rebuilt As SplitResult = Nothing
            If Not Try_Split_Ex_Run_With_Settings(floor, settings, renderSettings, notes, rebuilt, msg_error, progress, Nothing,
                                                  clsRCB_SplitWorkers.SplitWorkerCount, Nothing, frameOffers, packResult:=False,
                                                  getOriginal:=getOriginals, failures:=failures) Then Return False
            If rebuilt.SkippedBeamCount > 0 AndAlso failures Is Nothing Then Return False
            Dim accepted = rebuilt.BeamLayouts.ToDictionary(Function(group) group.BeamId)
            For Each beam In floor.Beams
                If beam Is Nothing OrElse beam.RBSInput IsNot Nothing Then Continue For
                Dim oldGroup = groups.FirstOrDefault(Function(group) group.BeamId = beam.id)
                Dim newGroup As SplitBeamLayout = Nothing
                If Not accepted.TryGetValue(beam.id, newGroup) Then
                    groups.Remove(oldGroup)
                ElseIf oldGroup IsNot Nothing Then
                    groups(groups.IndexOf(oldGroup)) = newGroup
                Else
                    groups.Add(newGroup)
                End If
            Next
            result = Try_Resplit_Ex_Pack_Accepted(groups, rebuilt.OriginalDrawing, previous, settings.Arrangement, accepted, progress, frameOffers, failures)
            Return result IsNot Nothing
        Catch ex As Exception
            msg_error.Add("Không chia lại khung riêng: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Xếp các dầm đã chuẩn bị và thử lại khi xác định được đúng dầm lỗi trong phạm vi; mỗi lần thử lại loại một dầm.</summary>
    Private Shared Function Try_Resplit_Ex_Pack_Accepted(groups As List(Of SplitBeamLayout), originals As KCS_DrawingObjectData, previous As SplitResult, arrangement As SplitArrangement?,
                                                         accepted As Dictionary(Of Integer, SplitBeamLayout), progress As Action(Of String, Integer, Integer),
                                                         frameOffers As Dictionary(Of Integer, Decimal), failures As SplitFailureReport) As SplitResult
        Do While accepted.Count > 0
            Try
                Dim packed = Try_Resplit_Ex_Combine(groups, originals, progress, arrangement, previous)
                If failures IsNot Nothing Then packed.SkippedBeamCount = failures.Count
                Return packed
            Catch ex As BeamLayoutException When failures IsNot Nothing AndAlso accepted.ContainsKey(ex.BeamId)
                Dim rejected = accepted(ex.BeamId)
                failures.Add_Beam(rejected.SourceContext.Beam.Name, ex.Reason)
                groups.Remove(rejected)
                frameOffers?.Remove(ex.BeamId)
                accepted.Remove(ex.BeamId)
            End Try
        Loop
        Return Nothing
    End Function

    ''' <summary>Giữ bản gốc đã nhận, bổ sung primitive của dầm mới từ bản xem trước để chia lại theo phạm vi.</summary>
    Private Shared Function Try_Resplit_Ex_Merge_Originals(previous As KCS_DrawingObjectData, current As KCS_DrawingObjectData) As KCS_DrawingObjectData
        If current Is Nothing Then Return previous
        Dim existingIds As New HashSet(Of Integer)()
        For Each item In previous
            Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
            Dim detail As String = Nothing
            If clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail) Then existingIds.Add(owner.BeamId)
        Next
        Dim originals As New KCS_DrawingObjectData()
        originals.AddRange(previous)
        For Each item In current
            Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
            Dim detail As String = Nothing
            If clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail) AndAlso Not existingIds.Contains(owner.BeamId) Then originals.Add(item)
        Next
        Return originals
    End Function

    ''' <summary>Bỏ các phương án khung thử bị từ chối, giữ bản vẽ gốc và xếp lại các dầm đã chia ở hệ số hiện hành.</summary>
    Friend Shared Function Remove_Axis_Frame_Offers(source As SplitResult, beamIds As ICollection(Of Integer), requestedIds As HashSet(Of Integer),
                                                   failures As SplitFailureReport, msg_error As List(Of String)) As SplitResult
        Dim keptGroups = source.BeamLayouts.Where(Function(group) Not beamIds.Contains(group.BeamId)).ToList()
        Dim accepted = keptGroups.Where(Function(group) requestedIds.Contains(group.BeamId)).ToDictionary(Function(group) group.BeamId)
        Try
            Return Try_Resplit_Ex_Pack_Accepted(keptGroups, source.OriginalDrawing, source, Nothing, accepted, Nothing, Nothing, failures)
        Catch ex As Exception
            msg_error.Add("Không xếp được các dầm ở hệ số khung đã chọn: " & ex.Message)
            Return Nothing
        End Try
    End Function

    ''' <summary>Dựng lại đúng các dầm đã chia bằng thiết lập riêng đã nhận và bản gốc mới; cùng pipeline worker/kiểm tra, chỉ trả kết quả khi toàn bộ dầm thành công.</summary>
    Public Shared Function Try_Resplit_Stored(floor As cSTR_Floor, previous As SplitResult, renderSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, ByRef result As SplitResult, msg_error As List(Of String), Optional progress As Action(Of String, Integer, Integer) = Nothing, Optional originalDrawing As KCS_DrawingObjectData = Nothing, Optional titleBlock As cSTR_RCB_TitleBlockData = Nothing) As Boolean
        msg_error.Clear()
        result = Nothing
        Dim resized As SplitSettings = Nothing
        If titleBlock IsNot Nothing Then
            Try
                Dim effective = clsRCB_TitleBlockLayout.Get_Drawing_Space(titleBlock, renderSettings.SplitDrawing, renderSettings.DrawScale)
                If Not Try_Create_Settings_From_Drawing_Space(effective, renderSettings.DrawScale, resized, msg_error) Then Return False
            Catch ex As Exception
                msg_error.Add("Không lấy được không gian vẽ của khung tên: " & ex.Message)
                Return False
            End Try
        End If
        Return Try_Resplit_Stored_Ex_In_Drawing_Space(floor, previous, renderSettings, notes, result, msg_error, progress, originalDrawing, resized)
    End Function

    ''' <summary>Chia lại theo kích thước khung đã quy đổi, giữ lựa chọn chia và hệ số riêng của từng dầm.</summary>
    Friend Shared Function Try_Resplit_Stored_Ex_In_Drawing_Space(floor As cSTR_Floor, previous As SplitResult, renderSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, ByRef result As SplitResult, msg_error As List(Of String), progress As Action(Of String, Integer, Integer), originalDrawing As KCS_DrawingObjectData, resized As SplitSettings) As Boolean
        msg_error.Clear()
        result = Nothing
        Try
            If floor Is Nothing OrElse previous Is Nothing OrElse previous.BeamLayouts.Count = 0 Then
                msg_error.Add("Chưa có bản chia đã nhận để dựng lại.")
                Return False
            End If
            Dim selectedFloor As New cSTR_Floor With {.id = floor.id, .Name = floor.Name, .Level = floor.Level}
            Dim settingsByBeam As New Dictionary(Of Integer, SplitSettings)()
            For Each group In previous.BeamLayouts
                Dim beam = floor.Beams.FirstOrDefault(Function(item) item.id = group.BeamId AndAlso item.RBSInput Is Nothing)
                If beam Is Nothing OrElse group.Settings Is Nothing Then
                    msg_error.Add("Không tìm được dầm hoặc thiết lập của bản chia " & group.BeamId.ToString() & ".")
                    Return False
                End If
                Dim configured = group.PlanningSettings
                If configured Is Nothing Then configured = group.Settings
                Dim settings = JSON_Make_Copy(configured)
                settings.SpaceScale = group.Settings.SpaceScale
                If resized IsNot Nothing Then
                    settings.B = resized.B
                    settings.H = resized.H
                    settings.Scale = resized.Scale
                    settings.SpaceScale = resized.SpaceScale
                    settings.Margin = resized.Margin
                    settings.IsExplicitUnitScale = resized.IsExplicitUnitScale
                End If
                settings.GroupSectionsWithEachPart = previous.SharedFrames.Count > 0 OrElse group.Settings.GroupSectionsWithEachPart
                settingsByBeam.Add(beam.id, settings)
                selectedFloor.Beams.Add(beam)
            Next
            Dim firstSettings = settingsByBeam(selectedFloor.Beams(0).id)
            Dim rebuilt As SplitResult = Nothing
            Dim sectionFactors As Dictionary(Of Tuple(Of Integer, Integer, Integer), Decimal) = Nothing
            If previous.UsesBoundLayout Then
                sectionFactors = Try_Scale_Spaces_Ex_Get_Bound_Section_Factors(previous, New HashSet(Of Integer)(), 0, 1D, Nothing)
            End If
            If Not Try_Split_Ex_Run_With_Settings(selectedFloor, firstSettings, renderSettings, notes, rebuilt, msg_error, progress, originalDrawing,
                                                  clsRCB_SplitWorkers.SplitWorkerCount, settingsByBeam, sectionFactors:=sectionFactors, previousLayout:=previous) Then Return False
            If rebuilt.SkippedBeamCount > 0 OrElse rebuilt.SuccessfulBeamCount <> selectedFloor.Beams.Count OrElse msg_error.Count > 0 Then Return False
            result = rebuilt
            Return True
        Catch ex As Exception
            msg_error.Add("Không dựng lại toàn bộ bản chia đã nhận: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Lấy phần hiển thị theo phạm vi mà không xóa bản chụp các dầm ngoài phạm vi, không dịch hoặc scale primitive.</summary>
    Public Shared Function Select_Split_Result(source As SplitResult, beamIds As IEnumerable(Of Integer)) As SplitResult
        Return Select_Split_Result(source, beamIds, False)
    End Function

    ''' <summary>Lọc bản chia cho Main và có thể căn các khung hiển thị ngay cạnh dầm gốc khi xem riêng.</summary>
    Friend Shared Function Select_Split_Result(source As SplitResult, beamIds As IEnumerable(Of Integer), alignSingleBeam As Boolean) As SplitResult
        Dim ids As New HashSet(Of Integer)(beamIds)
        Dim originals As New KCS_DrawingObjectData()
        For Each item In source.OriginalDrawing
            Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
            Dim detail As String = Nothing
            If clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail) Then
                If Not ids.Contains(owner.BeamId) Then Continue For
            ElseIf alignSingleBeam AndAlso source.SharedFrames.Count > 0 AndAlso ids.Count = 1 Then
                Continue For
            End If
            originals.Add(item)
        Next
        Dim groups = source.BeamLayouts.Where(Function(group) ids.Contains(group.BeamId)).ToList()
        If Not alignSingleBeam AndAlso groups.Count = source.BeamLayouts.Count AndAlso source.SharedFrames.Count > 0 Then
            Return New SplitResult With {
                .UsesBoundLayout = source.UsesBoundLayout, .OriginalDrawing = originals, .BeamLayouts = groups, .PackedBeamLayouts = source.PackedBeamLayouts,
                .SharedFrames = source.SharedFrames, .Parts = source.Parts, .Sections = source.Sections,
                .Regions = source.Regions, .Guides = source.Guides, .Bounds = source.Bounds,
                .RegionCount = source.RegionCount, .SuccessfulBeamCount = source.SuccessfulBeamCount, .SkippedBeamCount = source.SkippedBeamCount
            }
        End If
        If source.UsesBoundLayout AndAlso groups.Count > 0 Then
            Return Select_Split_Result_Ex_Keep_Stacked_Frames(source, groups, originals, alignSingleBeam AndAlso groups.Count = 1)
        End If
        If groups.Count = 1 AndAlso source.SharedFrames.Count > 0 Then
            Dim group = groups(0)
            Dim packed = source.PackedBeamLayouts.FirstOrDefault(Function(item) item.BeamId = group.BeamId)
            If packed IsNot Nothing AndAlso (alignSingleBeam OrElse group.Settings.Place_Full_In_Frame OrElse Uses_Sequential_Arrangement(group) OrElse
               (group.Settings.Method = SplitMethod.Free AndAlso packed.Layout.Parts.GroupBy(Function(part) part.RegionIndex).Any(Function(parts) parts.Count() > 1))) Then
                Return Select_Split_Result_Ex_Keep_Stacked_Frames(source, groups, originals, alignSingleBeam)
            End If
        End If
        Return Try_Resplit_Ex_Combine(groups, originals)
    End Function

    ''' <summary>Giữ bố trí đã nhận và khóa khung khi chuyển từ toàn tầng sang một dầm đã ghép đoạn.</summary>
    Private Shared Function Select_Split_Result_Ex_Keep_Stacked_Frames(source As SplitResult, groups As List(Of SplitBeamLayout), originals As KCS_DrawingObjectData, alignSingleBeam As Boolean) As SplitResult
        Dim result As New SplitResult With {.UsesBoundLayout = source.UsesBoundLayout, .OriginalDrawing = originals, .SuccessfulBeamCount = groups.Count, .BeamLayouts = groups}
        Dim ids As New HashSet(Of Integer)(groups.Select(Function(group) group.BeamId))
        For Each packed In source.PackedBeamLayouts.Where(Function(group) ids.Contains(group.BeamId))
            Dim layout = Try_Resplit_Ex_Copy_Layout(packed.Layout)
            result.PackedBeamLayouts.Add(New SplitBeamLayout With {
                .BeamId = packed.BeamId, .Settings = packed.Settings, .PlanningSettings = packed.PlanningSettings,
                .SourceContext = packed.SourceContext, .SpaceScales = packed.SpaceScales, .Layout = layout
            })
            result.Parts.AddRange(layout.Parts)
            result.Sections.AddRange(layout.Sections)
        Next
        Dim regionIndices As New Dictionary(Of Integer, Integer)()
        Dim regionOffsets As New Dictionary(Of Integer, Vector)()
        Dim originalBounds = clsRCB_FloorRenderer.Get_Preview_Bounds(originals)
        Dim right = originalBounds.Right
        Dim occupiedRegions = result.Parts.Select(Function(part) part.RegionIndex).Concat(result.Sections.Select(Function(section) section.RegionIndex))
        For Each index In occupiedRegions.Distinct().OrderBy(Function(value) value)
            Dim frame = source.SharedFrames(index)
            Dim frameBounds = frame.Bounds
            Dim offset As New Vector()
            If alignSingleBeam AndAlso Not originalBounds.IsEmpty Then
                Dim left = right + CornerSizeOnPaper * frame.Scale
                If result.Regions.Count > 0 Then left = right + frameBounds.Width / 2D
                offset = New Vector(left - frameBounds.Left, originalBounds.Bottom - frameBounds.Bottom)
                frameBounds.Offset(offset)
                right = frameBounds.Right
            End If
            regionIndices.Add(index, result.Regions.Count)
            regionOffsets.Add(index, offset)
            Dim members = frame.Members.Where(Function(entry) ids.Contains(entry.Item1)).ToList()
            result.SharedFrames.Add(New SplitFrame With {
                .BeamId = members(0).Item1, .Key = frame.Key, .Bounds = frameBounds,
                .Scale = frame.Scale, .Factor = frame.Factor, .Members = members
            })
            Try_Split_Ex_Rectangle(result.Guides, frameBounds, ENUM_Color.Gray, "RCB_SPLIT_REGION_" & result.Regions.Count.ToString(), ENUM_DrawingObjectLayer.BORDER)
            result.Regions.Add(frameBounds)
        Next
        For Each part In result.Parts
            Dim offset = regionOffsets(part.RegionIndex)
            part.Offset = New cSTR_Point(part.Offset.X + CDec(offset.X), part.Offset.Y + CDec(offset.Y))
            part.Bounds = Rect.Offset(part.Bounds, offset)
            If Not part.DisplayBounds.IsEmpty Then part.DisplayBounds = Rect.Offset(part.DisplayBounds, offset)
            part.RegionIndex = regionIndices(part.RegionIndex)
            If source.UsesBoundLayout Then Pack_Bounds_Ex_Add_Guide(result, part.DisplayBounds, result.SharedFrames(part.RegionIndex).Scale)
        Next
        For Each section In result.Sections
            Dim offset = regionOffsets(section.RegionIndex)
            section.Offset = New cSTR_Point(section.Offset.X + CDec(offset.X), section.Offset.Y + CDec(offset.Y))
            section.Bounds = Rect.Offset(section.Bounds, offset)
            If Not section.DisplayBounds.IsEmpty Then section.DisplayBounds = Rect.Offset(section.DisplayBounds, offset)
            section.RegionIndex = regionIndices(section.RegionIndex)
            Dim origin As Integer
            If source.UsesBoundLayout AndAlso regionIndices.TryGetValue(section.OriginRegionIndex, origin) Then
                section.OriginRegionIndex = origin
            Else
                section.OriginRegionIndex = section.RegionIndex
            End If
            If source.UsesBoundLayout Then Pack_Bounds_Ex_Add_Guide(result, section.DisplayBounds, result.SharedFrames(section.RegionIndex).Scale, section.SectionId)
        Next
        result.RegionCount = result.Regions.Count
        For Each packed In result.PackedBeamLayouts
            packed.Layout.Regions = New List(Of Rect)(result.Regions)
        Next
        result.Bounds = originalBounds
        For Each bounds In result.Regions
            result.Bounds = Rect.Union(result.Bounds, bounds)
        Next
        Return result
    End Function

    ''' <summary>Sao chép wrapper vị trí để ghép chỉ số vùng mà không sửa bản chụp dầm khác; dùng lại primitive nguồn và nhãn chỉ đọc.</summary>
    Private Shared Function Try_Resplit_Ex_Copy_Layout(source As SplitResult) As SplitResult
        Dim copied As New SplitResult With {.UsesBoundLayout = source.UsesBoundLayout, .Guides = source.Guides, .RegionCount = source.RegionCount}
        copied.Regions.AddRange(source.Regions)
        For Each part In source.Parts
            copied.Parts.Add(New SplitPart With {.Source = part.Source, .NativeDrawing = part.NativeDrawing, .Annotations = part.Annotations, .Clip = part.Clip, .Offset = part.Offset, .Bounds = part.Bounds, .DisplayBounds = part.DisplayBounds, .BeamName = part.BeamName, .RegionIndex = part.RegionIndex, .Sections = part.Sections, .FramedScale = part.FramedScale})
        Next
        For Each section In source.Sections
            copied.Sections.Add(New SplitSection With {.BeamId = section.BeamId, .BeamName = section.BeamName, .SectionId = section.SectionId, .JoinSupportIndex = section.JoinSupportIndex, .Drawing = section.Drawing, .SourceBounds = section.SourceBounds, .Offset = section.Offset, .Bounds = section.Bounds, .DisplayBounds = section.DisplayBounds, .OriginRegionIndex = section.OriginRegionIndex, .RegionIndex = section.RegionIndex, .FramedScale = section.FramedScale, .SectionKey = section.SectionKey, .ScaleFrameIndex = section.ScaleFrameIndex, .SourceRegionIndex = section.SourceRegionIndex})
        Next
        Return copied
    End Function

    ''' <summary>Ghép bản chụp theo dầm, chỉ đổi chỉ số vùng trên wrapper bản sao; giữ tọa độ và hình gốc.</summary>
    Private Shared Function Try_Resplit_Ex_Combine(groups As IEnumerable(Of SplitBeamLayout), originals As KCS_DrawingObjectData, Optional progress As Action(Of String, Integer, Integer) = Nothing,
                                                  Optional arrangement As SplitArrangement? = Nothing, Optional previous As SplitResult = Nothing) As SplitResult
        Dim combined As New SplitResult With {.OriginalDrawing = originals}
        Dim sources = groups.ToList()
        If sources.Count > 0 AndAlso (arrangement.HasValue OrElse sources.Any(Function(group) group.Layout.UsesBoundLayout)) Then
            Dim first = If(sources(0).PlanningSettings, sources(0).Settings)
            Dim mode = Get_Split_Arrangement(arrangement.GetValueOrDefault(first.Arrangement))
            For Each group In sources
                combined.BeamLayouts.Add(Try_Resplit_Ex_Use_Bound_Source(group, mode))
            Next
            combined.SuccessfulBeamCount = combined.BeamLayouts.Count
            Dim sectionFactors As Dictionary(Of Tuple(Of Integer, Integer, Integer), Decimal) = Nothing
            If previous IsNot Nothing AndAlso previous.UsesBoundLayout AndAlso previous.BeamLayouts.Count > 0 Then
                Dim previousSettings = If(previous.BeamLayouts(0).PlanningSettings, previous.BeamLayouts(0).Settings)
                If Get_Split_Arrangement(previousSettings.Arrangement) = mode Then
                    sectionFactors = Try_Scale_Spaces_Ex_Get_Bound_Section_Factors(previous, New HashSet(Of Integer)(), 0, 1D, Nothing)
                End If
            End If
            Return Pack_Bounds(combined, mode, progress, locked:=previous, sectionFactors:=sectionFactors)
        End If
        Dim neutralSettings As New SplitSettings()
        For Each group In sources
            combined.BeamLayouts.Add(group)
            Dim copied = Try_Resplit_Ex_Copy_Layout(group.Layout)
            Try_Split_Ex_Append_Beam(neutralSettings, New Rect(0, 0, 0, 0), -CDbl(neutralSettings.B * neutralSettings.Scale) / 2D, copied, combined)
        Next
        combined.SuccessfulBeamCount = combined.BeamLayouts.Count
        If Needs_Shared_Arrangement(combined) Then Return Arrange_Beam_Rows_Ex_Pack_Shared(combined)
        combined.Bounds = clsRCB_FloorRenderer.Get_Preview_Bounds(combined.Guides)
        combined.Bounds = Rect.Union(combined.Bounds, clsRCB_FloorRenderer.Get_Preview_Bounds(combined.OriginalDrawing))
        Return Apply_Framed_Section_Scales(combined)
    End Function

    Private Shared Function Try_Resplit_Ex_Use_Bound_Source(group As SplitBeamLayout, arrangement As SplitArrangement) As SplitBeamLayout
        Dim settings = If(group.PlanningSettings, group.Settings)
        If group.Layout.UsesBoundLayout AndAlso settings.Arrangement = arrangement Then Return group
        Dim planning = JSON_Make_Copy(settings)
        planning.Arrangement = arrangement
        Dim updated As New SplitBeamLayout With {
            .BeamId = group.BeamId, .Settings = group.Settings, .PlanningSettings = planning, .SourceContext = group.SourceContext,
            .SpaceScales = group.SpaceScales, .Layout = group.Layout
        }
        If group.Layout.UsesBoundLayout Then Return updated
        Dim anchor = group.Layout.Regions(0)
        Dim linked = New HashSet(Of Integer)(group.Layout.Parts.SelectMany(Function(part) part.Sections).Select(Function(section) section.SectionId))
        If group.Layout.Sections.Any(Function(section) Not linked.Contains(section.SectionId)) Then
            Throw New InvalidOperationException("Bản chia nguồn có mặt cắt chưa liên kết với mặt đứng.")
        End If
        updated.SpaceScales = New Dictionary(Of Integer, Decimal)()
        For index = 0 To group.Layout.Parts.Count - 1
            Dim scale As Decimal
            If group.SpaceScales.TryGetValue(group.Layout.Parts(index).RegionIndex, scale) Then updated.SpaceScales(index) = scale
        Next
        updated.Layout = Try_Resplit_Ex_Copy_Layout(group.Layout)
        Prepare_Bound_Sources(updated.Layout, updated, anchor.Left, anchor.Bottom)
        Return updated
    End Function
End Class

