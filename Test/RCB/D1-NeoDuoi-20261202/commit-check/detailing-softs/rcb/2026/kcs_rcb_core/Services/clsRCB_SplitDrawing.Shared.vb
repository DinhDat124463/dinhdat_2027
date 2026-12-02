Imports System.Linq
Imports System.Windows
Imports kcs_rcb_core.clsRCB_SplitData
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_common.clsSYS_TYPE

''' <summary>Xếp các cụm đoạn dầm và mặt cắt vào khung chung; chỉ dịch wrapper, giữ nguyên primitive và dữ liệu nguồn.</summary>
Partial Public NotInheritable Class clsRCB_SplitDrawing
    ''' <summary>Trả mỗi khung hiển thị đúng một lần với khóa chọn, bounds và tỷ lệ khung tên; hỗ trợ kết quả một dầm cũ.</summary>
    Public Shared Function Get_Space_Regions(source As SplitResult) As List(Of Tuple(Of Integer, Integer, Rect, Integer))
        Dim spaces As New List(Of Tuple(Of Integer, Integer, Rect, Integer))()
        If source.SharedFrames.Count > 0 Then
            For Each frame In source.SharedFrames
                spaces.Add(Tuple.Create(frame.BeamId, frame.Key, frame.Bounds, frame.Scale))
            Next
        Else
            For Each group In source.BeamLayouts
                Dim scale = group.Settings.SpaceScale
                If scale <= 0 Then scale = group.Settings.Scale
                For index = 0 To group.Layout.Regions.Count - 1
                    spaces.Add(Tuple.Create(group.BeamId, index, group.Layout.Regions(index), scale))
                Next
            Next
        End If
        Return spaces
    End Function

    ''' <summary>Lấy hệ số theo khóa hiển thị; khóa âm tra khung chung, khóa không âm tra vùng nguồn của dầm.</summary>
    Public Shared Function Get_Space_Factor(source As SplitResult, beamId As Integer, regionIndex As Integer) As Decimal
        If regionIndex < 0 Then Return source.SharedFrames.First(Function(item) item.BeamId = beamId AndAlso item.Key = regionIndex).Factor
        Return Get_Space_Factor(source.BeamLayouts.First(Function(item) item.BeamId = beamId), regionIndex)
    End Function

    Private Shared Function Uses_Sequential_Arrangement(group As SplitBeamLayout) As Boolean
        Dim settings = group.PlanningSettings
        If settings Is Nothing Then settings = group.Settings
        Return settings.Arrangement <> SplitArrangement.Sections_With_Elevation
    End Function

    ''' <summary>Đọc tùy chọn từ thiết lập trước khi chia và xếp vùng nguồn.</summary>
    Private Shared Function Uses_Inline_Sections(group As SplitBeamLayout) As Boolean
        Dim settings = group.PlanningSettings
        If settings Is Nothing Then settings = group.Settings
        Return settings.Arrangement = SplitArrangement.Sections_Beside_Full_Elevation
    End Function

    Private Shared Function Needs_Shared_Arrangement(source As SplitResult) As Boolean
        If source.BeamLayouts.Count > 1 Then Return True
        If source.BeamLayouts.Count = 0 Then Return False
        Dim group = source.BeamLayouts(0)
        If Uses_Inline_Sections(group) Then Return True
        Return Uses_Sequential_Arrangement(group) AndAlso
            (group.Settings.Arrangement = SplitArrangement.Sections_With_Elevation OrElse
             (group.Settings.Place_Full_In_Frame AndAlso group.Layout.Parts.Count > 1))
    End Function

    ''' <summary>Đưa bản lưu về thứ tự mặt đứng rồi mặt cắt theo từng dầm bằng các hình đã dựng.</summary>
    Friend Shared Function Restore_Sequential_Arrangement(source As SplitResult) As SplitResult
        If source.UsesBoundLayout Then Return source
        If Not Needs_Shared_Arrangement(source) Then Return source
        If Not source.BeamLayouts.Any(AddressOf Uses_Sequential_Arrangement) Then Return source
        If source.PackedBeamLayouts.Count <> source.BeamLayouts.Count Then Return Arrange_Beam_Rows_Ex_Pack_Shared(source)
        Dim previousFrame = -1
        Dim previousBottom = Double.PositiveInfinity
        For Each group In source.BeamLayouts
            Dim packed = source.PackedBeamLayouts.First(Function(item) item.BeamId = group.BeamId).Layout
            If packed.Parts.Count = 0 Then Continue For
            Dim firstElevationFrame = packed.Parts.Min(Function(part) part.RegionIndex)
            Dim firstElevationTop = packed.Parts.Where(Function(part) part.RegionIndex = firstElevationFrame).Max(Function(part) part.Bounds.Bottom)
            If firstElevationFrame < previousFrame OrElse
               (firstElevationFrame = previousFrame AndAlso firstElevationTop >= previousBottom) Then
                Return Arrange_Beam_Rows_Ex_Pack_Shared(source)
            End If
            If Not Uses_Sequential_Arrangement(group) Then
                previousFrame = -1
                Continue For
            End If
            Dim expectedSections = group.Layout.Parts.SelectMany(Function(part) part.Sections).Select(Function(section) section.SectionId).Distinct().Count()
            If packed.Sections.Count <> expectedSections OrElse packed.Sections.Select(Function(section) section.SectionId).Distinct().Count() <> expectedSections Then
                Return Arrange_Beam_Rows_Ex_Pack_Shared(source)
            End If
            Dim lastElevationFrame = packed.Parts.Max(Function(part) part.RegionIndex)
            Dim lastElevationBottom = packed.Parts.Where(Function(part) part.RegionIndex = lastElevationFrame).Min(Function(part) part.Bounds.Top)
            If Not Uses_Inline_Sections(group) AndAlso packed.Sections.Any(Function(section) section.RegionIndex < lastElevationFrame OrElse
                                   (section.RegionIndex = lastElevationFrame AndAlso section.Bounds.Bottom >= lastElevationBottom)) Then
                Return Arrange_Beam_Rows_Ex_Pack_Shared(source)
            End If
            previousFrame = lastElevationFrame
            previousBottom = lastElevationBottom
            If packed.Sections.Count > 0 Then
                previousFrame = packed.Sections.Max(Function(section) section.RegionIndex)
                Dim sectionBottom = packed.Sections.Where(Function(section) section.RegionIndex = previousFrame).Min(Function(section) section.Bounds.Top)
                If previousFrame = lastElevationFrame Then sectionBottom = Math.Min(sectionBottom, lastElevationBottom)
                previousBottom = sectionBottom
            End If
        Next
        Return source
    End Function

    ''' <summary>Xếp theo thứ tự dầm/đoạn từ trên xuống. Thử dùng phần trống của khung trước trước khi tạo khung có hệ số khác.</summary>
    Private Shared Function Arrange_Beam_Rows_Ex_Pack_Shared(source As SplitResult, Optional compactFrames As Boolean = True, Optional locked As SplitResult = Nothing, Optional firstMutableFrame As Integer = 0, Optional sectionFactors As Dictionary(Of Tuple(Of Integer, Integer), Decimal) = Nothing) As SplitResult
        Dim result As New SplitResult With {.OriginalDrawing = source.OriginalDrawing, .SuccessfulBeamCount = source.SuccessfulBeamCount, .SkippedBeamCount = source.SkippedBeamCount}
        result.BeamLayouts.AddRange(source.BeamLayouts)
        Dim originalBounds = clsRCB_FloorRenderer.Get_Preview_Bounds(source.OriginalDrawing)
        Dim frameTop = originalBounds.Bottom
        Dim firstFrameLeft As Double? = Nothing
        If firstMutableFrame > 0 Then
            result.SharedFrames.AddRange(locked.SharedFrames.Take(firstMutableFrame))
            result.Regions.AddRange(locked.Regions.Take(firstMutableFrame))
            For index = 0 To firstMutableFrame - 1
                Dim identity = "RCB_SPLIT_REGION_" & index.ToString()
                result.Guides.AddRange(locked.Guides.Where(Function(guide) guide.xdata = identity))
            Next
            firstFrameLeft = locked.SharedFrames(firstMutableFrame).Bounds.Left
            frameTop = locked.SharedFrames(firstMutableFrame).Bounds.Bottom
        End If
        Dim current As SplitFrame = Nothing
        Dim cursor As Double
        Dim currentInset As Double
        Dim currentRows As Integer
        Dim currentRowLimit As Integer
        Dim currentCompacted As Boolean
        Dim compactedInsets As New Dictionary(Of Integer, Double)()
        Dim measuredParts As New Dictionary(Of SplitPart, Rect)()
        For Each group In source.BeamLayouts
            Dim arrangementSettings = group.PlanningSettings
            If arrangementSettings Is Nothing Then arrangementSettings = group.Settings
            Dim rowLimit = arrangementSettings.MaxRows
            Dim sequential = Uses_Sequential_Arrangement(group)
            Dim inlineSections = Uses_Inline_Sections(group)
            Dim assignedSections As New HashSet(Of Integer)(group.Layout.Parts.SelectMany(Function(item) item.Sections).Select(Function(item) item.SectionId))
            If group.Layout.Sections.Any(Function(item) Not assignedSections.Contains(item.SectionId)) Then Throw New InvalidOperationException("Có mặt cắt chưa gắn với đoạn dầm; không nhận khung chung thiếu nội dung.")
            Dim packed As New SplitResult()
            result.PackedBeamLayouts.Add(New SplitBeamLayout With {.BeamId = group.BeamId, .Settings = group.Settings, .PlanningSettings = group.PlanningSettings, .SourceContext = group.SourceContext, .SpaceScales = group.SpaceScales, .Layout = packed})
            Dim partIndex As Integer = 0
            If firstMutableFrame > 0 Then
                Dim previous = locked.PackedBeamLayouts.First(Function(item) item.BeamId = group.BeamId).Layout
                Dim fixedParts = previous.Parts.Where(Function(part) part.RegionIndex < firstMutableFrame).ToList()
                For Each fixedPart In fixedParts
                    Dim previousSource = locked.BeamLayouts.First(Function(item) item.BeamId = group.BeamId)
                    If partIndex >= group.Layout.Parts.Count OrElse group.Layout.Parts(partIndex).Clip <> fixedPart.Clip OrElse
                       Not Object.ReferenceEquals(group.Layout.Parts(partIndex).NativeDrawing, previousSource.Layout.Parts(partIndex).NativeDrawing) Then
                        Throw New InvalidOperationException("Không thể chia lại từ khung đã chọn mà vẫn giữ nguyên các đoạn dầm phía trước.")
                    End If
                    partIndex += 1
                Next
                packed.Parts.AddRange(fixedParts)
                packed.Sections.AddRange(previous.Sections.Where(Function(section) section.RegionIndex < firstMutableFrame))
                result.Parts.AddRange(packed.Parts)
                result.Sections.AddRange(packed.Sections)
            End If
            While partIndex < group.Layout.Parts.Count
                Dim original = group.Layout.Parts(partIndex)
                Dim factor = Get_Space_Factor(group, original.RegionIndex)
                Dim width = CDbl(group.Settings.B * group.Settings.Scale * factor)
                Dim height = CDbl(group.Settings.H * group.Settings.Scale * factor)
                Dim gap = CornerSizeOnPaper * group.Settings.Scale
                Dim inset = Math.Max(CDbl(group.Settings.Margin * group.Settings.Scale), gap)
                Dim scale = group.Settings.SpaceScale
                If scale <= 0 Then scale = group.Settings.Scale
                Dim part = Try_Resplit_Ex_Copy_Layout(New SplitResult With {.Parts = New List(Of SplitPart) From {original}}).Parts(0)
                If part.FramedScale > 0 Then
                    gap = CornerSizeOnPaper * scale
                    inset = Math.Max(CDbl(group.Settings.Margin * group.Settings.Scale), gap)
                End If
                Dim body = Arrange_Beam_Rows_Ex_Measure_Part(original, measuredParts)
                Dim canStack = Not sequential AndAlso part.FramedScale = 0
                Dim sections = part.Sections.GroupBy(Function(item) item.SectionId).Select(Function(items) items.First()).ToList()
                If sequential Then sections.Clear()
                Dim sectionRows As List(Of List(Of SplitSection)) = Nothing
                Dim sectionHeight As Double
                If Not Arrange_Sections(sections, width - 2D * inset, gap, sectionRows, sectionHeight) Then Throw New InvalidOperationException("Mặt cắt của dầm " & original.BeamName & " vượt bề rộng khung chung.")
                Dim occupiedHeight = body.Height
                If sectionRows.Count > 0 Then occupiedHeight += gap + sectionHeight
                If body.Width > width - 2D * inset + 0.0001 OrElse occupiedHeight > height - 2D * inset + 0.0001 Then
                    Throw New InvalidOperationException("Cụm đoạn và mặt cắt tương ứng của dầm " & original.BeamName & " không vừa khung; giữ nguyên tỷ lệ và kết quả đã nhận.")
                End If
                Dim needsFrame = current Is Nothing
                If current IsNot Nothing Then
                    Dim differentFrame = Math.Abs(current.Bounds.Width - width) > 0.0001 OrElse
                        Math.Abs(current.Bounds.Height - height) > 0.0001 OrElse current.Factor <> factor
                    Dim sameBeam = current.Members.Any(Function(entry) entry.Item1 = group.BeamId)
                    Dim availableInset = Math.Max(currentInset, inset)
                    Dim availableWidth = current.Bounds.Width - 2D * availableInset
                    Dim availableHeight = Math.Min(cursor, current.Bounds.Bottom - inset) - current.Bounds.Top - availableInset
                    Dim destinationRows As List(Of List(Of SplitSection)) = Nothing
                    Dim destinationSectionHeight As Double
                    Dim sectionsFit = Arrange_Sections(sections, availableWidth, gap, destinationRows, destinationSectionHeight)
                    Dim destinationHeight = body.Height
                    If destinationRows.Count > 0 Then destinationHeight += gap + destinationSectionHeight
                    Dim availableRows = Math.Min(currentRowLimit, rowLimit) - currentRows
                    needsFrame = current.Scale <> scale OrElse (canStack AndAlso sameBeam) OrElse
                        Not sectionsFit OrElse body.Width > availableWidth + 0.0001 OrElse destinationHeight > availableHeight + 0.0001
                    If differentFrame AndAlso (Not compactFrames OrElse sameBeam) Then needsFrame = True
                    If (sequential OrElse differentFrame OrElse currentCompacted) AndAlso 1 + destinationRows.Count > availableRows Then needsFrame = True
                    If Not needsFrame Then
                        sectionRows = destinationRows
                        currentRowLimit = Math.Min(currentRowLimit, rowLimit)
                        currentCompacted = currentCompacted OrElse differentFrame
                    End If
                End If
                If needsFrame Then
                    current = Arrange_Beam_Rows_Ex_Add_Frame(result, current, group.BeamId, originalBounds.Right, frameTop, width, height, scale, factor, firstFrameLeft)
                    cursor = current.Bounds.Bottom - inset
                    currentInset = inset
                    currentRows = 0
                    currentRowLimit = rowLimit
                    currentCompacted = False
                End If
                cursor = Math.Min(cursor, current.Bounds.Bottom - inset)
                currentInset = Math.Max(currentInset, inset)
                Dim targetLeft = current.Bounds.Left + inset
                Dim band As New List(Of Tuple(Of SplitPart, Rect)) From {Tuple.Create(part, body)}
                partIndex += 1
                If canStack Then
                    Dim availableWidth = current.Bounds.Width - 2D * currentInset
                    Dim availableHeight = cursor - current.Bounds.Top - currentInset
                    Dim availableRows = rowLimit
                    If currentCompacted Then availableRows = currentRowLimit - currentRows
                    Arrange_Beam_Rows_Ex_Stack_Parts(group, partIndex, band, sections, availableWidth, availableHeight, gap, availableRows, If(firstMutableFrame > 0, CType(current.Factor, Decimal?), Nothing), measuredParts)
                End If
                If Not Arrange_Sections(sections, current.Bounds.Width - 2D * currentInset, gap, sectionRows, sectionHeight) Then Throw New InvalidOperationException("Mặt cắt vượt bề rộng khung chung sau gom đoạn.")
                Dim availableGroupRows = rowLimit
                If sequential OrElse currentCompacted Then availableGroupRows = currentRowLimit - currentRows
                If band.Count + sectionRows.Count > availableGroupRows Then Throw New InvalidOperationException("Cụm dầm vượt số dòng cho phép của khung chung.")
                Dim frameIndex = result.SharedFrames.Count - 1
                If currentCompacted Then compactedInsets(frameIndex) = currentInset
                Dim top = cursor
                For Each elevation In band
                    Dim placedPart = elevation.Item1
                    Dim bounds = elevation.Item2
                    placedPart.Offset = New cSTR_Point(CDec(targetLeft - bounds.Left), CDec(top - bounds.Bottom))
                    placedPart.Bounds = New Rect(targetLeft, top - bounds.Height, bounds.Width, bounds.Height)
                    placedPart.DisplayBounds = placedPart.Bounds
                    placedPart.RegionIndex = frameIndex
                    packed.Parts.Add(placedPart)
                    result.Parts.Add(placedPart)
                    top = placedPart.Bounds.Top - gap
                Next
                Dim rowTop = top
                If inlineSections AndAlso group.Layout.Parts.Count = 1 AndAlso part.FramedScale > 0 Then
                    rowTop = Arrange_Beam_Rows_Ex_Place_Inline_Sections(group, part, current, currentInset, gap, packed, result, original.RegionIndex)
                End If
                For Each row In sectionRows
                    Dim rowHeight = row.Max(Function(item) item.SourceBounds.Height)
                    Dim sectionLeft = targetLeft
                    For Each section In row
                        Dim sectionTop = rowTop
                        Dim placed As New SplitSection With {.BeamId = group.BeamId, .BeamName = section.BeamName, .SectionId = section.SectionId, .JoinSupportIndex = section.JoinSupportIndex, .Drawing = section.Drawing, .SourceBounds = section.SourceBounds,
                            .FramedScale = section.FramedScale, .SectionKey = section.SectionKey,
                            .Offset = New cSTR_Point(CDec(sectionLeft - section.SourceBounds.Left), CDec(sectionTop - section.SourceBounds.Bottom)),
                            .Bounds = New Rect(sectionLeft, sectionTop - section.SourceBounds.Height, section.SourceBounds.Width, section.SourceBounds.Height),
                            .DisplayBounds = New Rect(sectionLeft, sectionTop - rowHeight, section.SourceBounds.Width, rowHeight), .OriginRegionIndex = frameIndex, .RegionIndex = frameIndex}
                        packed.Sections.Add(placed)
                        result.Sections.Add(placed)
                        sectionLeft += section.SourceBounds.Width + gap
                    Next
                    rowTop -= rowHeight + gap
                Next
                Dim member = Tuple.Create(group.BeamId, original.RegionIndex)
                If Not current.Members.Contains(member) Then current.Members.Add(member)
                cursor = rowTop
                currentRows += band.Count + sectionRows.Count
            End While
            If sequential Then
                Dim lastElevationFrame = current
                Arrange_Beam_Rows_Ex_Place_Sequential_Sections(result, group, packed, originalBounds, current, cursor, currentInset, currentRows, currentRowLimit, firstFrameLeft, frameTop, sectionFactors)
                If current IsNot lastElevationFrame Then currentCompacted = False
                If currentCompacted Then compactedInsets(result.Regions.Count - 1) = currentInset
            End If
        Next
        result.RegionCount = result.Regions.Count
        result.Bounds = originalBounds
        For Each frame In result.SharedFrames
            result.Bounds = Rect.Union(result.Bounds, frame.Bounds)
        Next
        Try
            Dim renumber = result.BeamLayouts.Any(AddressOf Uses_Inline_Sections)
            If renumber Then
                Apply_Framed_Section_Scales(result, firstMutableFrame)
                Arrange_Beam_Rows_Ex_Number_Sections(result, firstMutableFrame)
            End If
            Arrange_Beam_Rows_Ex_Align_Shared_Titles(result, firstMutableFrame)
            If Not renumber Then Apply_Framed_Section_Scales(result, firstMutableFrame)
        Catch ex As InvalidOperationException When compactedInsets.Count > 0
            ' Kích thước sau căn tên hoặc áp dụng tỷ lệ mặt cắt riêng có thể lớn hơn phần đã đo.
            Return Arrange_Beam_Rows_Ex_Pack_Shared(source, compactFrames:=False, locked:=locked, firstMutableFrame:=firstMutableFrame, sectionFactors:=sectionFactors)
        End Try
        If compactedInsets.Count > 0 Then
            For Each entry In compactedInsets
                Dim frameIndex = entry.Key
                Dim interior = result.Regions(frameIndex)
                interior.Inflate(0.0001 - entry.Value, 0.0001 - entry.Value)
                Dim occupied = result.Parts.Where(Function(part) part.RegionIndex = frameIndex).Select(Function(part) part.Bounds)
                Dim sections = result.Sections.Where(Function(section) section.RegionIndex = frameIndex).Select(Function(section) section.Bounds)
                If occupied.Concat(sections).Any(Function(bounds) Not interior.Contains(bounds)) Then
                    Return Arrange_Beam_Rows_Ex_Pack_Shared(source, compactFrames:=False, locked:=locked, firstMutableFrame:=firstMutableFrame, sectionFactors:=sectionFactors)
                End If
            Next
            Dim scopedBeams = source.BeamLayouts.Where(
                Function(group) Not Uses_Sequential_Arrangement(group) AndAlso group.Layout.Parts.Count > 1 AndAlso
                    group.SourceContext?.Beam.FramedSectionFrameScales?.Count > 0).ToList()
            If scopedBeams.Count > 0 Then
                Dim separate = Arrange_Beam_Rows_Ex_Pack_Shared(source, compactFrames:=False, locked:=locked, firstMutableFrame:=firstMutableFrame, sectionFactors:=sectionFactors)
                For Each group In scopedBeams
                    Dim before = separate.PackedBeamLayouts.First(Function(item) item.BeamId = group.BeamId).Layout
                    Dim after = result.PackedBeamLayouts.First(Function(item) item.BeamId = group.BeamId).Layout
                    If Not Arrange_Beam_Rows_Ex_Keeps_Section_Scales(before, after) Then Return separate
                Next
            End If
        End If
        Return result
    End Function

    Private Shared Function Arrange_Beam_Rows_Ex_Add_Frame(result As SplitResult, previous As SplitFrame, beamId As Integer, originalRight As Double, frameTop As Double, width As Double, height As Double, scale As Integer, factor As Decimal, firstFrameLeft As Double?) As SplitFrame
        Dim left = originalRight + width / 2D
        If previous IsNot Nothing Then
            left = previous.Bounds.Right + width / 2D
        ElseIf firstFrameLeft.HasValue Then
            left = firstFrameLeft.Value
        End If
        Dim frame As New SplitFrame With {.BeamId = beamId, .Key = -result.SharedFrames.Count - 1, .Bounds = New Rect(left, frameTop - height, width, height), .Scale = scale, .Factor = factor}
        result.SharedFrames.Add(frame)
        result.Regions.Add(frame.Bounds)
        Try_Split_Ex_Rectangle(result.Guides, frame.Bounds, ENUM_Color.Gray, "RCB_SPLIT_REGION_" & (result.SharedFrames.Count - 1).ToString(), ENUM_DrawingObjectLayer.BORDER)
        Return frame
    End Function

    ''' <summary>Đặt các mặt cắt vừa phần bên phải mặt đứng và trả mép dưới thực của dòng kế tiếp.</summary>
    Private Shared Function Arrange_Beam_Rows_Ex_Place_Inline_Sections(group As SplitBeamLayout, part As SplitPart, frame As SplitFrame, inset As Double, gap As Double,
                                                                      packed As SplitResult, result As SplitResult, sourceRegion As Integer) As Double
        Dim left = part.Bounds.Right + gap
        Dim top = part.Bounds.Bottom
        Dim bottom = part.Bounds.Top
        Dim rendered As cSTR_RCB_RenderResult = Nothing
        For Each source In part.Sections
            Dim section = Arrange_Beam_Rows_Ex_Get_Sequential_Section(group, source, frame.Scale, 0, rendered)
            Dim bounds = section.SourceBounds
            If left + bounds.Width > frame.Bounds.Right - inset OrElse top - bounds.Height < frame.Bounds.Top + inset Then Exit For
            Dim placed = Arrange_Beam_Rows_Ex_Place_Section(section, left, top, part.RegionIndex)
            packed.Sections.Add(placed)
            result.Sections.Add(placed)
            Dim member = Tuple.Create(group.BeamId, sourceRegion)
            If Not frame.Members.Contains(member) Then frame.Members.Add(member)
            bottom = Math.Min(bottom, placed.Bounds.Top)
            left = placed.Bounds.Right + gap
        Next
        Return bottom - gap
    End Function

    ''' <summary>Tạo vị trí mặt cắt độc lập với dữ liệu nguồn, dùng cho hàng thường và hàng cùng mặt đứng.</summary>
    Private Shared Function Arrange_Beam_Rows_Ex_Place_Section(section As SplitSection, left As Double, top As Double, frameIndex As Integer) As SplitSection
        Dim bounds = section.SourceBounds
        Dim placedBounds As New Rect(left, top - bounds.Height, bounds.Width, bounds.Height)
        Return New SplitSection With {
            .BeamId = section.BeamId, .BeamName = section.BeamName, .SectionId = section.SectionId, .JoinSupportIndex = section.JoinSupportIndex, .SectionKey = section.SectionKey,
            .Drawing = section.Drawing, .SourceBounds = bounds, .FramedScale = section.FramedScale,
            .Offset = New cSTR_Point(CDec(left - bounds.Left), CDec(top - bounds.Bottom)),
            .Bounds = placedBounds, .DisplayBounds = placedBounds, .OriginRegionIndex = frameIndex, .RegionIndex = frameIndex
        }
    End Function

    ''' <summary>Xếp mặt cắt TH2 ngay sau mặt đứng cuối của dầm hiện tại, gộp theo số hiệu của dầm đó.</summary>
    Private Shared Sub Arrange_Beam_Rows_Ex_Place_Sequential_Sections(result As SplitResult, group As SplitBeamLayout, packed As SplitResult, originalBounds As Rect, ByRef current As SplitFrame, ByRef cursor As Double, ByRef currentInset As Double, ByRef currentRows As Integer, ByRef currentRowLimit As Integer, firstFrameLeft As Double?, frameTop As Double, sectionFactors As Dictionary(Of Tuple(Of Integer, Integer), Decimal))
        Dim settings = group.Settings
        Dim rowLimit = settings.MaxRows
        If group.PlanningSettings IsNot Nothing Then rowLimit = group.PlanningSettings.MaxRows
        Dim scale = settings.SpaceScale
        If scale <= 0 Then scale = settings.Scale
        Dim gap = CornerSizeOnPaper * scale
        Dim inset = Math.Max(CDbl(settings.Margin * settings.Scale), gap)
        Dim sections As New List(Of Tuple(Of SplitSection, Integer))()
        Dim seen As New HashSet(Of Integer)(packed.Sections.Select(Function(section) section.SectionId))
        For Each part In group.Layout.Parts
            For Each section In part.Sections
                If seen.Add(section.SectionId) Then sections.Add(Tuple.Create(section, part.RegionIndex))
            Next
        Next
        Dim rendered As cSTR_RCB_RenderResult = Nothing
        Dim sectionIndex As Integer = 0
        Dim beamSectionFrame As SplitFrame = Nothing
        Dim scopeIndex = packed.Sections.Select(Function(section) section.RegionIndex).Distinct().Count() - 1
        If current IsNot Nothing AndAlso packed.Sections.Any(Function(section) section.RegionIndex = result.Regions.Count - 1) Then beamSectionFrame = current
        While sectionIndex < sections.Count
            Dim first = sections(sectionIndex)
            Dim factor = Get_Space_Factor(group, first.Item2)
            Dim savedFactor As Decimal
            Dim keepFactor = sectionFactors IsNot Nothing AndAlso sectionFactors.TryGetValue(Tuple.Create(group.BeamId, first.Item1.SectionId), savedFactor)
            If keepFactor Then factor = savedFactor
            Dim trialScope = scopeIndex
            If current IsNot beamSectionFrame OrElse trialScope < 0 Then trialScope += 1
            Dim firstSection = Arrange_Beam_Rows_Ex_Get_Sequential_Section(group, first.Item1, scale, trialScope, rendered)
            Dim rowInset = Math.Max(currentInset, inset)
            Dim rowTop = cursor
            If current IsNot Nothing Then rowTop = Math.Min(cursor, current.Bounds.Bottom - rowInset)
            If current Is Nothing OrElse current.Scale <> scale OrElse currentRows >= Math.Min(rowLimit, currentRowLimit) OrElse
               (keepFactor AndAlso current.Factor <> factor) OrElse
               firstSection.SourceBounds.Width > current.Bounds.Width - 2D * rowInset + 0.0001 OrElse
               rowTop - firstSection.SourceBounds.Height < current.Bounds.Top + rowInset - 0.0001 Then
                Dim width = CDbl(settings.B * settings.Scale * factor)
                Dim height = CDbl(settings.H * settings.Scale * factor)
                trialScope = scopeIndex + 1
                firstSection = Arrange_Beam_Rows_Ex_Get_Sequential_Section(group, first.Item1, scale, trialScope, rendered)
                If firstSection.SourceBounds.Width > width - 2D * inset + 0.0001 OrElse
                   firstSection.SourceBounds.Height > height - 2D * inset + 0.0001 Then
                    Throw New InvalidOperationException("Mặt cắt của dầm " & firstSection.BeamName & " không vừa khung.")
                End If
                current = Arrange_Beam_Rows_Ex_Add_Frame(result, current, group.BeamId, originalBounds.Right, frameTop, width, height, scale, factor, firstFrameLeft)
                rowInset = inset
                rowTop = current.Bounds.Bottom - inset
                currentRows = 0
                currentRowLimit = rowLimit
            End If
            beamSectionFrame = current
            scopeIndex = trialScope
            Dim frameIndex = result.Regions.Count - 1
            Dim sectionLeft = current.Bounds.Left + rowInset
            Dim rowHeight As Double = 0D
            While sectionIndex < sections.Count
                Dim item = sections(sectionIndex)
                Dim itemFactor As Decimal
                If sectionFactors IsNot Nothing AndAlso sectionFactors.TryGetValue(Tuple.Create(group.BeamId, item.Item1.SectionId), itemFactor) AndAlso itemFactor <> current.Factor Then Exit While
                Dim section = firstSection
                If item IsNot first Then section = Arrange_Beam_Rows_Ex_Get_Sequential_Section(group, item.Item1, scale, scopeIndex, rendered)
                Dim bounds = section.SourceBounds
                If sectionLeft + bounds.Width > current.Bounds.Right - rowInset + 0.0001 OrElse
                   rowTop - bounds.Height < current.Bounds.Top + rowInset - 0.0001 Then Exit While
                Dim placed = Arrange_Beam_Rows_Ex_Place_Section(section, sectionLeft, rowTop, frameIndex)
                packed.Sections.Add(placed)
                result.Sections.Add(placed)
                Dim member = Tuple.Create(group.BeamId, item.Item2)
                If Not current.Members.Contains(member) Then current.Members.Add(member)
                sectionLeft += bounds.Width + gap
                rowHeight = Math.Max(rowHeight, bounds.Height)
                sectionIndex += 1
            End While
            cursor = rowTop - rowHeight - gap
            currentInset = rowInset
            currentRows += 1
            currentRowLimit = Math.Min(currentRowLimit, rowLimit)
        End While
    End Sub

    Private Shared Function Arrange_Beam_Rows_Ex_Get_Sequential_Section(group As SplitBeamLayout, section As SplitSection, frameScale As Integer, scopeIndex As Integer, ByRef rendered As cSTR_RCB_RenderResult) As SplitSection
        Dim context = group.SourceContext
        Dim sectionOverrides = context?.Beam.FramedSectionFrameScales
        Dim frameScales As Dictionary(Of String, Integer) = Nothing
        Dim sectionScale As Integer
        If sectionOverrides Is Nothing OrElse Not sectionOverrides.TryGetValue(scopeIndex, frameScales) OrElse
           String.IsNullOrEmpty(section.SectionKey) OrElse Not frameScales.TryGetValue(section.SectionKey, sectionScale) OrElse sectionScale = section.FramedScale Then Return section
        If rendered Is Nothing Then
            Dim msg_error As New List(Of String)()
            If Not Try_Split_Ex_Render_Elevation(context.Beam, group.Settings, context.Settings, context.Notes, rendered, msg_error) Then Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        Return Rebuild_Framed_Section(context, rendered, section, frameScale, sectionScale)
    End Function

    ''' <summary>Đánh số theo thứ tự bố trí, giữ cùng số trên các khung có liên quan khi mặt cắt phải sang khung khác.</summary>
    Private Shared Sub Arrange_Beam_Rows_Ex_Number_Sections(result As SplitResult, firstMutableFrame As Integer)
        Dim usedByFrame = result.Regions.Select(Function(region) New HashSet(Of Integer)()).ToArray()
        Dim numbers As New Dictionary(Of Tuple(Of Integer, Integer), Integer)()
        Dim framesBySection As New Dictionary(Of Tuple(Of Integer, Integer), HashSet(Of Integer))()
        For Each group In result.PackedBeamLayouts
            For Each part In group.Layout.Parts
                If part.NativeDrawing Is Nothing Then Continue For
                For Each label In part.NativeDrawing.OfType(Of cSTR_DrawingText)()
                    Dim sectionId = Arrange_Beam_Rows_Ex_Read_Section_Mark(label)
                    If sectionId = 0 Then Continue For
                    Dim key = Tuple.Create(group.BeamId, sectionId)
                    If Not framesBySection.ContainsKey(key) Then framesBySection.Add(key, New HashSet(Of Integer)())
                    framesBySection(key).Add(part.RegionIndex)
                    If part.RegionIndex < firstMutableFrame Then numbers(key) = Integer.Parse(label.text_string, Globalization.CultureInfo.InvariantCulture)
                Next
            Next
            For Each section In group.Layout.Sections
                If section.JoinSupportIndex > 0 Then Continue For
                Dim key = Tuple.Create(group.BeamId, section.SectionId)
                If Not framesBySection.ContainsKey(key) Then framesBySection.Add(key, New HashSet(Of Integer)())
                framesBySection(key).Add(section.RegionIndex)
                If section.RegionIndex < firstMutableFrame Then
                    Dim caption = section.Drawing.OfType(Of cSTR_DrawingText)().FirstOrDefault(Function(item) item.layer = ENUM_DrawingObjectLayer.TEXT_TMCS)
                    If caption IsNot Nothing Then numbers(key) = Integer.Parse(caption.text_string.Replace("%%u", "").Split("-"c)(0), Globalization.CultureInfo.InvariantCulture)
                End If
            Next
        Next
        For Each entry In numbers
            For Each frameIndex In framesBySection(entry.Key)
                usedByFrame(frameIndex).Add(entry.Value)
            Next
        Next
        For Each section In result.Sections
            If section.JoinSupportIndex > 0 Then Continue For
            Dim key = Tuple.Create(section.BeamId, section.SectionId)
            If numbers.ContainsKey(key) Then Continue For
            Dim frames = framesBySection(key)
            Dim number As Integer = 1
            While frames.Any(Function(frameIndex) usedByFrame(frameIndex).Contains(number))
                number += 1
            End While
            numbers.Add(key, number)
            For Each frameIndex In frames
                usedByFrame(frameIndex).Add(number)
            Next
        Next
        For Each group In result.PackedBeamLayouts
            For Each part In group.Layout.Parts
                If part.RegionIndex < firstMutableFrame Then Continue For
                part.NativeDrawing = Arrange_Beam_Rows_Ex_Rename_Section_Marks(part.NativeDrawing, group.BeamId, numbers)
                part.Source = Arrange_Beam_Rows_Ex_Rename_Section_Marks(part.Source, group.BeamId, numbers)
            Next
            For Each section In group.Layout.Sections
                If section.RegionIndex < firstMutableFrame OrElse section.JoinSupportIndex > 0 Then Continue For
                Dim number = numbers(Tuple.Create(group.BeamId, section.SectionId))
                If number = section.SectionId Then Continue For
                section.Drawing = clsRCB_DrawingXData.Copy_Drawing(section.Drawing)
                Dim captionText = number.ToString(Globalization.CultureInfo.InvariantCulture)
                For Each caption In section.Drawing.OfType(Of cSTR_DrawingText)().Where(Function(item) item.layer = ENUM_DrawingObjectLayer.TEXT_TMCS)
                    Dim scaleStart = caption.text_string.IndexOf(" (", StringComparison.Ordinal)
                    Dim scaleSuffix As String = String.Empty
                    If scaleStart >= 0 Then scaleSuffix = caption.text_string.Substring(scaleStart)
                    caption.text_string = "%%u" & captionText & "-" & captionText & scaleSuffix
                Next
                Dim bounds = clsRCB_SplitPresentation.Get_Bounds(section.Drawing)
                bounds.Inflate(BoundsPadding, BoundsPadding)
                section.SourceBounds = bounds
                bounds.Offset(section.Offset.X, section.Offset.Y)
                section.Bounds = bounds
                section.DisplayBounds = bounds
            Next
        Next
    End Sub

    ''' <summary>Lấy ID nhóm mặt cắt từ metadata gốc của ký hiệu trên mặt đứng.</summary>
    Private Shared Function Arrange_Beam_Rows_Ex_Read_Section_Mark(label As cSTR_DrawingText) As Integer
        Const prefix As String = "RCB_SECTION_LABEL_"
        Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
        Dim identity As String = Nothing
        clsRCB_DrawingXData.Try_Read_Beam_Owner(label.xdata, owner, identity)
        If String.IsNullOrEmpty(identity) OrElse Not identity.StartsWith(prefix, StringComparison.Ordinal) Then Return 0
        Dim sectionId As Integer
        Integer.TryParse(identity.Substring(prefix.Length), sectionId)
        Return sectionId
    End Function

    ''' <summary>Đổi số trên bản sao hiển thị và xuất của mặt đứng, giữ nguyên metadata nguồn.</summary>
    Private Shared Function Arrange_Beam_Rows_Ex_Rename_Section_Marks(source As KCS_DrawingObjectData, beamId As Integer, numbers As Dictionary(Of Tuple(Of Integer, Integer), Integer)) As KCS_DrawingObjectData
        If source Is Nothing OrElse numbers.Count = 0 Then Return source
        Dim drawing As KCS_DrawingObjectData = Nothing
        Dim index = 0
        For Each item In source
            Dim label = TryCast(item, cSTR_DrawingText)
            If label IsNot Nothing Then
                Dim sectionId = Arrange_Beam_Rows_Ex_Read_Section_Mark(label)
                Dim number As Integer
                If sectionId > 0 AndAlso numbers.TryGetValue(Tuple.Create(beamId, sectionId), number) Then
                    Dim caption = number.ToString(Globalization.CultureInfo.InvariantCulture)
                    If label.text_string <> caption Then
                        If drawing Is Nothing Then
                            drawing = New KCS_DrawingObjectData()
                            drawing.AddRange(source.Take(index))
                        End If
                        label = clsRCB_DrawingXData.Copy_Drawing(New KCS_DrawingObjectData From {label}).OfType(Of cSTR_DrawingText)().Single()
                        label.text_string = caption
                        drawing.Add(label)
                        index += 1
                        Continue For
                    End If
                End If
            End If
            If drawing IsNot Nothing Then drawing.Add(item)
            index += 1
        Next
        Return If(drawing, source)
    End Function

    Private Shared Function Arrange_Beam_Rows_Ex_Keeps_Section_Scales(before As SplitResult, after As SplitResult) As Boolean
        Dim beforeScales = before.Sections.ToLookup(Function(section) Tuple.Create(section.RegionIndex, section.SectionId), Function(section) section.FramedScale)
        Dim afterScales = after.Sections.ToLookup(Function(section) Tuple.Create(section.RegionIndex, section.SectionId), Function(section) section.FramedScale)
        For index = 0 To before.Parts.Count - 1
            Dim previousPart = before.Parts(index)
            Dim placedPart = after.Parts(index)
            For Each section In previousPart.Sections
                Dim previousKey = Tuple.Create(previousPart.RegionIndex, section.SectionId)
                Dim placedKey = Tuple.Create(placedPart.RegionIndex, section.SectionId)
                If beforeScales(previousKey).First() <> afterScales(placedKey).First() Then Return False
            Next
        Next
        Return True
    End Function

    ''' <summary>Đo native và annotations rồi nới 100 mm; dùng lại phép đo của cùng nguồn chỉ trong lượt xếp hiện hành, trước khi căn lại tên.</summary>
    Private Shared Function Arrange_Beam_Rows_Ex_Measure_Part(part As SplitPart, Optional measured As Dictionary(Of SplitPart, Rect) = Nothing) As Rect
        Dim bounds As Rect
        If measured IsNot Nothing AndAlso measured.TryGetValue(part, bounds) Then Return bounds
        If part.NativeDrawing Is Nothing Then Throw New InvalidOperationException("Thiếu bản vẽ native của đoạn " & part.BeamName & ".")
        Dim drawing As New KCS_DrawingObjectData()
        drawing.AddRange(part.NativeDrawing)
        drawing.AddRange(part.Annotations)
        bounds = clsRCB_SplitPresentation.Get_Bounds(drawing)
        If bounds.IsEmpty Then Throw New InvalidOperationException("Không đo được cụm đoạn dầm.")
        bounds.Inflate(BoundsPadding, BoundsPadding)
        If measured IsNot Nothing Then measured.Add(part, bounds)
        Return bounds
    End Function

    ''' <summary>Thử các đoạn tiếp theo của cùng dầm; tính đủ các hàng mặt cắt theo bề rộng thật và giữ giới hạn dòng của khung đích.</summary>
    Private Shared Sub Arrange_Beam_Rows_Ex_Stack_Parts(group As SplitBeamLayout, ByRef partIndex As Integer, band As List(Of Tuple(Of SplitPart, Rect)), ByRef sections As List(Of SplitSection), availableWidth As Double, availableHeight As Double, gap As Double, rowLimit As Integer, frameFactor As Decimal?, measuredParts As Dictionary(Of SplitPart, Rect))
        Dim elevationHeight = band(0).Item2.Height
        While partIndex < group.Layout.Parts.Count AndAlso band.Count < rowLimit
            Dim nextPart = group.Layout.Parts(partIndex)
            If frameFactor.HasValue AndAlso Get_Space_Factor(group, nextPart.RegionIndex) <> frameFactor.Value Then Return
            Dim nextSections = sections.Concat(nextPart.Sections).GroupBy(Function(item) item.SectionId).Select(Function(items) items.First()).ToList()
            Dim sectionRows As List(Of List(Of SplitSection)) = Nothing
            Dim sectionHeight As Double
            If Not Arrange_Sections(nextSections, availableWidth, gap, sectionRows, sectionHeight) Then Return
            Dim neededRows = band.Count + 1 + sectionRows.Count
            If sectionRows.Count > 0 Then sectionHeight += gap
            If neededRows > rowLimit Then Return
            Dim body = Arrange_Beam_Rows_Ex_Measure_Part(nextPart, measuredParts)
            Dim nextElevationHeight = elevationHeight + gap + body.Height
            If body.Width > availableWidth + 0.0001 OrElse nextElevationHeight + sectionHeight > availableHeight + 0.0001 Then Return
            Dim copy = Try_Resplit_Ex_Copy_Layout(New SplitResult With {.Parts = New List(Of SplitPart) From {nextPart}}).Parts(0)
            band.Add(Tuple.Create(copy, body))
            sections = nextSections
            elevationHeight = nextElevationHeight
            partIndex += 1
        End While
    End Sub

    ''' <summary>Căn tên các đoạn trên cùng trục trong từng khung, sao chép riêng annotations trước khi đổi X và đo lại đủ bounds để kiểm tra cuối.</summary>
    Private Shared Sub Arrange_Beam_Rows_Ex_Align_Shared_Titles(result As SplitResult, firstMutableFrame As Integer)
        For Each frameParts In result.Parts.Where(Function(item) item.RegionIndex >= firstMutableFrame).GroupBy(Function(item) item.RegionIndex)
            Dim left = frameParts.Min(Function(item) item.Bounds.Left)
            Dim width = frameParts.Max(Function(item) item.Bounds.Width)
            Dim center = left + width / 2D
            For Each part In frameParts
                part.Annotations = clsRCB_DrawingXData.Copy_Drawing(part.Annotations)
                For Each title In part.Annotations.OfType(Of cSTR_DrawingText)().Where(Function(item) item.xdata = "RCB_SPLIT_TITLE")
                    title.insertPoint.X = CDec(center) - part.Offset.X
                    title.hAlign = ENUM_TextHAlign.Center
                Next
                Dim complete As New KCS_DrawingObjectData()
                complete.AddRange(part.NativeDrawing)
                complete.AddRange(part.Annotations)
                Dim bounds = clsRCB_SplitPresentation.Get_Bounds(complete)
                bounds.Inflate(BoundsPadding, BoundsPadding)
                bounds.Offset(part.Offset.X, part.Offset.Y)
                part.Bounds = bounds
                part.DisplayBounds = New Rect(left, bounds.Top, width, bounds.Height)
            Next
        Next
        For regionIndex = 0 To result.Regions.Count - 1
            Dim currentRegion = regionIndex
            Dim occupied = result.Parts.Where(Function(item) item.RegionIndex = currentRegion).Select(Function(item) item.Bounds).ToList()
            occupied.AddRange(result.Sections.Where(Function(item) item.RegionIndex = currentRegion).Select(Function(item) item.Bounds))
            For index = 0 To occupied.Count - 1
                If Not result.Regions(regionIndex).Contains(occupied(index)) Then Throw New InvalidOperationException("Nội dung vượt khung chung sau căn tên đoạn.")
                For otherIndex = index + 1 To occupied.Count - 1
                    If occupied(index).IntersectsWith(occupied(otherIndex)) Then Throw New InvalidOperationException("Các cụm còn chồng lấn trong khung chung sau căn tên đoạn.")
                Next
            Next
        Next
    End Sub

    ''' <summary>Đổi khóa khung chung âm thành toàn bộ vùng nguồn có nội dung trong khung; giữ khóa vùng cũ không âm cho dữ liệu tương thích.</summary>
    Private Shared Function Try_Scale_Spaces_Ex_Expand_Shared(source As SplitResult, targets As IEnumerable(Of Tuple(Of Integer, Integer))) As List(Of Tuple(Of Integer, Integer))
        Dim expanded As New List(Of Tuple(Of Integer, Integer))()
        For Each target In targets
            If target Is Nothing Then Throw New InvalidOperationException("Khóa khung không hợp lệ.")
            If target.Item2 >= 0 Then
                expanded.Add(target)
            Else
                Dim frame = source.SharedFrames.FirstOrDefault(
                    Function(item) item.Key = target.Item2 AndAlso item.Members.Any(Function(member) member.Item1 = target.Item1))
                If frame Is Nothing Then Throw New InvalidOperationException("Không tìm thấy khung dùng chung đã chọn.")
                expanded.AddRange(frame.Members)
            End If
        Next
        Return expanded.Distinct().ToList()
    End Function
End Class
