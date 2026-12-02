Imports System.Diagnostics
Imports System.Globalization
Imports System.Windows
Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsRCB_SplitData
Imports kcs_rcb_core.clsSYS_VAR
Imports kcs_drawingvisual.clsSYS_TYPE

Partial Public NotInheritable Class clsRCB_SplitDrawing
    Private Const LayoutProgressIntervalMs As Long = 75

    ''' <summary>Lỗi xếp khung xác định được dầm sở hữu, kèm lý do ngắn cho kết quả chia trên Main.</summary>
    Private NotInheritable Class BeamLayoutException
        Inherits InvalidOperationException
        ''' <summary>Định danh dầm có đối tượng không xếp được.</summary>
        Friend ReadOnly BeamId As Integer
        ''' <summary>Nguyên nhân để gộp các dầm lỗi; Message giữ số đo chi tiết cho các luồng chẩn đoán.</summary>
        Friend ReadOnly Reason As String
        ''' <summary>Gắn nguyên nhân với đúng dầm ở vị trí phát hiện lỗi bố trí.</summary>
        Friend Sub New(beamId As Integer, reason As String, detail As String)
            MyBase.New(detail)
            Me.BeamId = beamId
            Me.Reason = reason
        End Sub
    End Class

    Private Structure BoundFrame
        Public Width As Double
        Public Height As Double
        Public Inset As Double
        Public Gap As Double
        Public Factor As Decimal
        Public Scale As Integer
        Public RowLimit As Integer

        Public Function Matches(other As BoundFrame) As Boolean
            Const tolerance = clsRCB_BoundPacking.Tolerance
            Return Scale = other.Scale AndAlso Factor = other.Factor AndAlso RowLimit = other.RowLimit AndAlso
                   Math.Abs(Width - other.Width) <= tolerance AndAlso Math.Abs(Height - other.Height) <= tolerance AndAlso
                   Math.Abs(Inset - other.Inset) <= tolerance
        End Function
    End Structure

    Private NotInheritable Class BoundFigure
        Public Group As SplitBeamLayout
        Public Part As SplitPart
        Public Owner As SplitPart
        Public SourceSection As SplitSection
        Public Section As SplitSection
        Public SourceRegion As Integer
        Public Frame As BoundFrame
        Public RowGroup As Integer
        Public PreferInline As Boolean
        ''' <summary>Chỉ nhận mặt đứng, mặt cắt ngang và các lớp nối của đoạn này cùng một khung.</summary>
        Public KeepWithOwner As Boolean
        Public ScaleFrameIndex As Integer
        ''' <summary>Khung đã nhận của hình để bảo toàn tỷ lệ mặt cắt riêng khi chia lại.</summary>
        Public PreviousFrame As Integer = -1
        ''' <summary>Đoạn dùng hình mặt cắt cùng nguồn và tỷ lệ đã đặt trên khung này.</summary>
        Public UsesSharedSection As Boolean
        ''' <summary>Ô ở hàng trước trong cùng khung, tính từ góc trên trái vùng sử dụng.</summary>
        Public OverflowSlot As Rect?

        ''' <summary>Khóa so sánh các bản mặt cắt theo dầm nguồn, số mặt cắt và mẫu số tỷ lệ hình.</summary>
        Public ReadOnly Property SectionIdentity As Tuple(Of Integer, Integer, Integer)
            Get
                Return Tuple.Create(Group.BeamId, Section.SectionId, Section.FramedScale)
            End Get
        End Property

        Public ReadOnly Property Bounds As Rect
            Get
                If Part IsNot Nothing Then Return Part.Bounds
                Return Section.SourceBounds
            End Get
        End Property
    End Class

    Private NotInheritable Class BoundDisplayRow
        Public ReadOnly Items As New List(Of Integer)()
        Public Height As Double
        Public UsedWidth As Double
    End Class

    Private Structure BoundPlacement
        Public Left As Double
        Public Down As Double
        Public RowHeight As Double
        Public RowNumber As Integer
    End Structure

    ''' <summary>Giữ một khóa vùng nguồn cho từng đoạn. Vị trí hiển thị sẽ được đặt chung sau khi nhận đủ các dầm.</summary>
    Private Shared Sub Prepare_Bound_Sources(source As SplitResult, group As SplitBeamLayout, left As Double, top As Double)
        source.Regions.Clear()
        source.Sections.Clear()
        source.Guides = New KCS_DrawingObjectData()
        Dim seen As New HashSet(Of Tuple(Of Integer, Integer))()
        For Each part In source.Parts
            part.RegionIndex = source.Regions.Count
            part.Bounds = Pack_Bounds_Ex_Get_Source_Bounds(part)
            part.Offset = New cSTR_Point(0D, 0D)
            part.DisplayBounds = part.Bounds
            Dim frame = Pack_Bounds_Ex_Get_Frame(group, Get_Space_Factor(group, part.RegionIndex))
            Dim anchor As New Rect(left, top - frame.Height, frame.Width, frame.Height)
            source.Regions.Add(anchor)
            left = anchor.Right + frame.Width / 2D
            For Each section In part.Sections
                If Not seen.Add(Tuple.Create(section.SectionId, section.FramedScale)) Then Continue For
                Dim prepared = Arrange_Beam_Rows_Ex_Place_Section(section, section.SourceBounds.Left, section.SourceBounds.Bottom, part.RegionIndex)
                source.Sections.Add(prepared)
            Next
        Next
        source.RegionCount = source.Regions.Count
        source.UsesBoundLayout = True
    End Sub

    ''' <summary>Xếp các bound đã chốt rồi đặt từng wrapper, dùng chung kết quả cho bản xem và bản xuất.</summary>
    Private Shared Function Pack_Bounds(source As SplitResult, arrangement As SplitArrangement, progress As Action(Of String, Integer, Integer),
                                        Optional locked As SplitResult = Nothing, Optional lockedCount As Integer = 0,
                                        Optional sectionFactors As Dictionary(Of Tuple(Of Integer, Integer, Integer), Decimal) = Nothing) As SplitResult
        Dim result As New SplitResult With {
            .UsesBoundLayout = True, .OriginalDrawing = source.OriginalDrawing, .BeamLayouts = source.BeamLayouts,
            .SuccessfulBeamCount = source.SuccessfulBeamCount, .SkippedBeamCount = source.SkippedBeamCount
        }
        If source.BeamLayouts.Count = 0 Then Return result
        Dim paired = Get_Split_Arrangement(arrangement) = SplitArrangement.Sections_With_Elevation
        Dim packedByBeam As New Dictionary(Of Integer, SplitResult)()
        Dim framesByPart As New Dictionary(Of SplitPart, Integer)()
        Dim fixedSections As New HashSet(Of Tuple(Of Integer, Integer, Integer))()
        Dim numbers As New Dictionary(Of Tuple(Of Integer, Integer), Integer)()
        Pack_Bounds_Ex_Keep_Prefix(result, locked, lockedCount, packedByBeam, framesByPart, fixedSections, numbers)
        Dim heldNumbers As New Dictionary(Of Tuple(Of Integer, Integer), Integer)(numbers)
        Dim numberOrder As New List(Of Tuple(Of Integer, Integer))()
        Dim usedNumbers As New HashSet(Of Integer)(numbers.Values)
        Dim nextNumber = 1
        Dim figures As New List(Of BoundFigure)()
        Dim laterSections As New List(Of BoundFigure)()
        Dim rowGroup = 0
        Dim reportClock = Stopwatch.StartNew()
        For index = 0 To source.BeamLayouts.Count - 1
            Dim group = source.BeamLayouts(index)
            Dim parts = group.Layout.Parts
            If paired Then
                usedNumbers.Clear()
                For Each entry In heldNumbers
                    If entry.Key.Item1 = group.BeamId Then usedNumbers.Add(entry.Value)
                Next
                nextNumber = 1
            End If
            Dim beamName = parts(0).BeamName
            If index = 0 OrElse reportClock.ElapsedMilliseconds >= LayoutProgressIntervalMs Then
                progress?.Invoke($"Đang chốt số mặt cắt và bound dầm {beamName}…", index, source.BeamLayouts.Count)
                reportClock.Restart()
            End If
            Dim sections As New Dictionary(Of Tuple(Of Integer, Integer), SplitSection)()
            Dim renumber As Boolean = False
            For Each part In parts
                For Each section In part.Sections
                    Dim key = Tuple.Create(group.BeamId, section.SectionId)
                    Dim sectionVariantKey = Tuple.Create(section.SectionId, section.FramedScale)
                    If sections.ContainsKey(sectionVariantKey) Then Continue For
                    If section.JoinSupportIndex > 0 Then
                        sections.Add(sectionVariantKey, section)
                        Continue For
                    End If
                    Dim number As Integer
                    If Not numbers.TryGetValue(key, number) Then
                        While Not usedNumbers.Add(nextNumber)
                            nextNumber += 1
                        End While
                        number = nextNumber
                        numbers.Add(key, number)
                        If paired Then numberOrder.Add(key)
                        nextNumber += 1
                    End If
                    sections.Add(sectionVariantKey, Pack_Bounds_Ex_Number_Section(section, number))
                    If section.SectionId <> number Then renumber = True
                Next
            Next
            Dim joinedParts As New HashSet(Of SplitPart)(parts.Where(Function(part) part.Sections.Any(Function(item) item.JoinSupportIndex > 0)))
            Dim sectionsWithJoins As New HashSet(Of Tuple(Of Integer, Integer))()
            If Not paired Then
                For Each owner In joinedParts
                    For Each section In owner.Sections
                        sectionsWithJoins.Add(Tuple.Create(section.SectionId, section.FramedScale))
                    Next
                Next
            End If
            Dim seen As New HashSet(Of Tuple(Of Integer, Integer))()
            Dim deferred As New HashSet(Of Tuple(Of Integer, Integer))()
            For Each part In parts
                Dim keepWithOwner = joinedParts.Contains(part)
                Dim inline = paired OrElse keepWithOwner
                If inline Then
                    rowGroup += 1
                    seen.Clear()
                End If
                Dim factor = Get_Space_Factor(group, part.RegionIndex)
                If Not framesByPart.ContainsKey(part) Then
                    figures.Add(New BoundFigure With {
                        .Group = group, .Owner = part, .Part = Pack_Bounds_Ex_Number_Part(part, group.BeamId, numbers, renumber), .SourceRegion = part.RegionIndex,
                        .RowGroup = rowGroup, .PreferInline = inline, .KeepWithOwner = keepWithOwner, .Frame = Pack_Bounds_Ex_Get_Frame(group, factor)
                    })
                End If
                For Each section In part.Sections
                    Dim sectionVariantKey = Tuple.Create(section.SectionId, section.FramedScale)
                    If Not inline AndAlso sectionsWithJoins.Contains(sectionVariantKey) Then Continue For
                    If Not inline AndAlso Not deferred.Add(sectionVariantKey) Then Continue For
                    If inline AndAlso Not seen.Add(sectionVariantKey) Then Continue For
                    Dim sourceRegion = -1
                    Dim targetRowGroup = -1
                    Dim destination = laterSections
                    If inline Then
                        sourceRegion = part.RegionIndex
                        targetRowGroup = rowGroup
                        destination = figures
                    End If
                    Dim key = Tuple.Create(group.BeamId, section.SectionId, sourceRegion)
                    If fixedSections.Contains(key) Then Continue For
                    Dim sectionFactor = factor
                    If Not keepWithOwner AndAlso sectionFactors IsNot Nothing Then
                        Dim specifiedFactor As Decimal
                        If sectionFactors.TryGetValue(key, specifiedFactor) Then sectionFactor = specifiedFactor
                    End If
                    Dim prepared = sections(sectionVariantKey)
                    destination.Add(New BoundFigure With {
                        .Group = group, .Owner = part, .SourceRegion = sourceRegion, .SourceSection = prepared, .Section = prepared,
                        .RowGroup = targetRowGroup, .KeepWithOwner = keepWithOwner, .Frame = Pack_Bounds_Ex_Get_Frame(group, sectionFactor)
                    })
                Next
                If keepWithOwner AndAlso Not paired Then rowGroup += 1
            Next
            If group.Layout.Sections.Any(Function(section) section.JoinSupportIndex = 0 AndAlso Not numbers.ContainsKey(Tuple.Create(group.BeamId, section.SectionId))) Then
                Throw New BeamLayoutException(group.BeamId, "Mặt cắt chưa liên kết với mặt đứng.", $"Dầm {beamName} có mặt cắt chưa liên kết với mặt đứng.")
            End If
        Next
        figures.AddRange(laterSections)
        progress?.Invoke($"Đang xét điểm đổi chiều cao của {figures.Count} bound…", 0, 0)
        Dim rows = Pack_Bounds_Ex_Plan(figures, lockedCount)
        Dim hasFrameScales = source.BeamLayouts.Any(Function(group) group.SourceContext?.Beam.FramedSectionFrameScales?.Count > 0)
        If hasFrameScales Then rows = Pack_Bounds_Ex_Resolve_Scales(figures, rows, locked, lockedCount, numbers, progress)
        If paired Then
            rows = Pack_Bounds_Ex_Number_Groups(result.SharedFrames, figures, rows, heldNumbers, numberOrder,
                                                numbers, locked, lockedCount, hasFrameScales, progress)
        End If
        Dim compactRows = paired OrElse figures.Any(Function(item) item.KeepWithOwner)
        Pack_Bounds_Ex_Place(result, figures, rows, packedByBeam, framesByPart, locked, lockedCount, compactRows, progress)
        Return result
    End Function

    ''' <summary>Đánh số theo các khung có liên hệ qua dầm, sau đó chốt lại bound chữ đã đổi.</summary>
    Private Shared Function Pack_Bounds_Ex_Number_Groups(heldFrames As List(Of SplitFrame), figures As List(Of BoundFigure),
                                                         rows As List(Of clsRCB_BoundPacking.Row), heldNumbers As Dictionary(Of Tuple(Of Integer, Integer), Integer),
                                                         numberOrder As List(Of Tuple(Of Integer, Integer)), numbers As Dictionary(Of Tuple(Of Integer, Integer), Integer),
                                                         locked As SplitResult, lockedCount As Integer, hasFrameScales As Boolean,
                                                         progress As Action(Of String, Integer, Integer)) As List(Of clsRCB_BoundPacking.Row)
        While True
            Dim parents As New Dictionary(Of Integer, Integer)()
            Dim firstBeamByFrame As New Dictionary(Of Integer, Integer)()
            For index = 0 To heldFrames.Count - 1
                For Each member In heldFrames(index).Members
                    Pack_Bounds_Ex_Number_Groups_Ex_Link(parents, firstBeamByFrame, index + 1, member.Item1)
                Next
            Next
            For Each row In rows
                For index = row.First To row.Ending - 1
                    Dim figure = figures(index)
                    If figure.UsesSharedSection Then Continue For
                    Pack_Bounds_Ex_Number_Groups_Ex_Link(parents, firstBeamByFrame, row.Frame, figure.Group.BeamId)
                Next
            Next

            Dim groupByBeam As New Dictionary(Of Integer, Integer)()
            For Each beamId In parents.Keys.ToList()
                groupByBeam.Add(beamId, Pack_Bounds_Ex_Number_Groups_Ex_Root(parents, beamId))
            Next
            Dim assigned As New Dictionary(Of Tuple(Of Integer, Integer), Integer)(heldNumbers)
            Dim usedByGroup As New Dictionary(Of Integer, HashSet(Of Integer))()
            For Each groupId In groupByBeam.Values.Distinct()
                usedByGroup.Add(groupId, New HashSet(Of Integer)())
            Next
            For Each entry In heldNumbers
                usedByGroup(groupByBeam(entry.Key.Item1)).Add(entry.Value)
            Next

            Dim changedBeams As New HashSet(Of Integer)()
            Dim nextByGroup As New Dictionary(Of Integer, Integer)()
            For Each key In numberOrder
                Dim groupId = groupByBeam(key.Item1)
                Dim number As Integer
                If Not nextByGroup.TryGetValue(groupId, number) Then number = 1
                While Not usedByGroup(groupId).Add(number)
                    number += 1
                End While
                assigned.Add(key, number)
                nextByGroup(groupId) = number + 1
                If numbers(key) <> number Then changedBeams.Add(key.Item1)
            Next
            If changedBeams.Count = 0 Then Exit While

            numbers = assigned
            Dim sections As New Dictionary(Of SplitSection, SplitSection)()
            For Each figure In figures
                Dim beamId = figure.Group.BeamId
                If Not changedBeams.Contains(beamId) Then Continue For
                If figure.Part IsNot Nothing Then
                    figure.Part = Pack_Bounds_Ex_Number_Part(figure.Owner, beamId, numbers, True)
                ElseIf figure.Section.JoinSupportIndex = 0 Then
                    Dim numbered As SplitSection = Nothing
                    If Not sections.TryGetValue(figure.Section, numbered) Then
                        Dim key = Tuple.Create(beamId, figure.Section.SectionId)
                        numbered = Pack_Bounds_Ex_Number_Section(figure.Section, numbers(key))
                        sections.Add(figure.Section, numbered)
                    End If
                    figure.Section = numbered
                End If
            Next
            ' Giữ biên giữa các nhóm độc lập khi đo lại để lần xếp sau chỉ có thể tách nhóm.
            progress?.Invoke("Đang xếp lại bound chữ theo số mặt cắt của từng nhóm khung…", 0, 0)
            rows = Pack_Bounds_Ex_Plan(figures, lockedCount, groupByBeam:=groupByBeam)
            If hasFrameScales Then
                rows = Pack_Bounds_Ex_Resolve_Scales(figures, rows, locked, lockedCount, numbers, progress, groupByBeam)
            End If
        End While
        Return rows
    End Function

    Private Shared Sub Pack_Bounds_Ex_Number_Groups_Ex_Link(parents As Dictionary(Of Integer, Integer), firstBeamByFrame As Dictionary(Of Integer, Integer),
                                                            frame As Integer, beamId As Integer)
        If Not parents.ContainsKey(beamId) Then parents.Add(beamId, beamId)
        Dim firstBeam As Integer
        If firstBeamByFrame.TryGetValue(frame, firstBeam) Then
            Dim beamRoot = Pack_Bounds_Ex_Number_Groups_Ex_Root(parents, beamId)
            parents(beamRoot) = Pack_Bounds_Ex_Number_Groups_Ex_Root(parents, firstBeam)
        Else
            firstBeamByFrame.Add(frame, beamId)
        End If
    End Sub

    Private Shared Function Pack_Bounds_Ex_Number_Groups_Ex_Root(parents As Dictionary(Of Integer, Integer), beamId As Integer) As Integer
        While parents(beamId) <> beamId
            Dim parent = parents(beamId)
            parents(beamId) = parents(parent)
            beamId = parents(beamId)
        End While
        Return beamId
    End Function

    Private Shared Function Pack_Bounds_Ex_Get_Source_Bounds(part As SplitPart) As Rect
        Dim bounds = part.Bounds
        If part.Offset IsNot Nothing Then bounds.Offset(-CDbl(part.Offset.X), -CDbl(part.Offset.Y))
        Return bounds
    End Function

    Private Shared Function Pack_Bounds_Ex_Get_Frame(group As SplitBeamLayout, factor As Decimal) As BoundFrame
        Dim settings = group.Settings
        Dim planning = If(group.PlanningSettings, settings)
        Dim scale = settings.SpaceScale
        If scale <= 0 Then scale = settings.Scale
        Dim gap = CornerSizeOnPaper * scale
        Return New BoundFrame With {
            .Width = CDbl(settings.B * settings.Scale * factor), .Height = CDbl(settings.H * settings.Scale * factor),
            .Inset = Math.Max(CDbl(settings.Margin * settings.Scale), gap), .Gap = gap, .Factor = factor, .Scale = scale, .RowLimit = planning.MaxRows
        }
    End Function

    ''' <summary>Thử những điểm chia đã hợp lệ theo sức chứa đã lưu nếu lần tìm điểm chia mới thất bại.</summary>
    Private Shared Function Try_Split_Ex_Prepared_Bounds_Fit(group As SplitBeamLayout) As Boolean
        For Each part In group.Layout.Parts
            Dim frame = Pack_Bounds_Ex_Get_Frame(group, Get_Space_Factor(group, part.RegionIndex))
            Dim width = frame.Width - 2D * frame.Inset
            Dim height = frame.Height - 2D * frame.Inset
            If Not Pack_Bounds_Ex_Fits(Pack_Bounds_Ex_Get_Source_Bounds(part), width, height) Then Return False
            If part.Sections.Any(Function(section) Not Pack_Bounds_Ex_Fits(section.SourceBounds, width, height)) Then Return False
        Next
        Return True
    End Function

    Private Shared Function Pack_Bounds_Ex_Fits(bounds As Rect, width As Double, height As Double) As Boolean
        Const tolerance = clsRCB_BoundPacking.Tolerance
        Return Not bounds.IsEmpty AndAlso bounds.Width > 0D AndAlso bounds.Height > 0D AndAlso
               bounds.Width <= width + tolerance AndAlso bounds.Height <= height + tolerance
    End Function

    Private Shared Function Pack_Bounds_Ex_Number_Part(source As SplitPart, beamId As Integer, numbers As Dictionary(Of Tuple(Of Integer, Integer), Integer),
                                                      renumber As Boolean) As SplitPart
        Dim native = source.NativeDrawing
        Dim preview = source.Source
        If renumber Then
            native = Arrange_Beam_Rows_Ex_Rename_Section_Marks(native, beamId, numbers)
            preview = Arrange_Beam_Rows_Ex_Rename_Section_Marks(preview, beamId, numbers)
        End If
        Dim part As New SplitPart With {
            .Source = preview, .NativeDrawing = native, .Annotations = source.Annotations, .Clip = source.Clip, .Sections = source.Sections,
            .FramedScale = source.FramedScale, .BeamName = source.BeamName, .Bounds = Pack_Bounds_Ex_Get_Source_Bounds(source)
        }
        If native IsNot source.NativeDrawing Then part.Bounds = Rect.Union(part.Bounds, Arrange_Beam_Rows_Ex_Measure_Part(part))
        Return part
    End Function

    Private Shared Function Pack_Bounds_Ex_Number_Section(source As SplitSection, number As Integer) As SplitSection
        If source.JoinSupportIndex > 0 Then Return source
        Dim label = number.ToString(CultureInfo.InvariantCulture)
        Dim title = label & "-" & label
        Dim sourceCaptions = source.Drawing.OfType(Of cSTR_DrawingText)().Where(Function(item) item.layer = ENUM_DrawingObjectLayer.TEXT_TMCS)
        If sourceCaptions.All(Function(caption) caption.text_string = Pack_Bounds_Ex_Number_Section_Ex_Title(caption.text_string, title)) Then Return source
        Dim drawing = clsRCB_DrawingXData.Copy_Drawing(source.Drawing)
        For Each caption In drawing.OfType(Of cSTR_DrawingText)().Where(Function(item) item.layer = ENUM_DrawingObjectLayer.TEXT_TMCS)
            caption.text_string = Pack_Bounds_Ex_Number_Section_Ex_Title(caption.text_string, title)
        Next
        Dim bounds = clsRCB_SplitPresentation.Get_Bounds(drawing)
        bounds.Inflate(BoundsPadding, BoundsPadding)
        Return New SplitSection With {
            .BeamId = source.BeamId, .BeamName = source.BeamName, .SectionId = source.SectionId, .SectionKey = source.SectionKey,
            .FramedScale = source.FramedScale, .Drawing = drawing, .SourceBounds = bounds
        }
    End Function

    Private Shared Function Pack_Bounds_Ex_Number_Section_Ex_Title(previous As String, title As String) As String
        If String.IsNullOrEmpty(previous) Then Return title
        Dim suffixStart = previous.IndexOf(" (", StringComparison.Ordinal)
        If previous.StartsWith("%%u", StringComparison.Ordinal) Then title = "%%u" & title
        If suffixStart >= 0 Then title &= previous.Substring(suffixStart)
        Return title
    End Function

    ''' <summary>Các khung đã nhận phía trước khung được đổi giữ nguyên vị trí và số mặt cắt.</summary>
    Private Shared Sub Pack_Bounds_Ex_Keep_Prefix(result As SplitResult, locked As SplitResult, lockedCount As Integer, packedByBeam As Dictionary(Of Integer, SplitResult),
                                                 framesByPart As Dictionary(Of SplitPart, Integer), fixed As HashSet(Of Tuple(Of Integer, Integer, Integer)),
                                                 numbers As Dictionary(Of Tuple(Of Integer, Integer), Integer))
        If lockedCount > 0 Then
            result.SharedFrames.AddRange(locked.SharedFrames.Take(lockedCount))
            result.Regions.AddRange(locked.Regions.Take(lockedCount))
            For index = 0 To lockedCount - 1
                Pack_Bounds_Ex_Add_Frame_Guide(result, index)
            Next
        End If
        For Each group In result.BeamLayouts
            Dim packed As New SplitResult With {.UsesBoundLayout = True}
            result.PackedBeamLayouts.Add(New SplitBeamLayout With {
                .BeamId = group.BeamId, .Settings = group.Settings, .PlanningSettings = group.PlanningSettings,
                .SourceContext = group.SourceContext, .SpaceScales = group.SpaceScales, .Layout = packed
            })
            packedByBeam.Add(group.BeamId, packed)
            If lockedCount = 0 Then Continue For
            Dim previous = locked.PackedBeamLayouts.First(Function(entry) entry.BeamId = group.BeamId).Layout
            Dim laterSections = previous.Sections.Where(Function(section) section.RegionIndex >= lockedCount).
                ToLookup(Function(section) Tuple.Create(section.SourceRegionIndex, section.SectionId))
            For Each part In previous.Parts
                If part.RegionIndex >= lockedCount Then Exit For
                Dim partIndex = packed.Parts.Count
                If partIndex >= group.Layout.Parts.Count OrElse group.Layout.Parts(partIndex).Clip <> part.Clip Then
                    Throw New InvalidOperationException("Không thể giữ nguyên các đoạn ở khung trước khung đã chọn.")
                End If
                Dim owner = group.Layout.Parts(partIndex)
                framesByPart.Add(owner, part.RegionIndex)
                For Each section In owner.Sections
                    If Not laterSections.Contains(Tuple.Create(owner.RegionIndex, section.SectionId)) Then
                        fixed.Add(Tuple.Create(group.BeamId, section.SectionId, owner.RegionIndex))
                    End If
                Next
                For Each label In part.NativeDrawing.OfType(Of cSTR_DrawingText)()
                    Dim sectionId = Arrange_Beam_Rows_Ex_Read_Section_Mark(label)
                    Dim number As Integer
                    If sectionId > 0 AndAlso Integer.TryParse(label.text_string, number) Then numbers(Tuple.Create(group.BeamId, sectionId)) = number
                Next
                packed.Parts.Add(part)
                result.Parts.Add(part)
                Pack_Bounds_Ex_Add_Guide(result, part.DisplayBounds, result.SharedFrames(part.RegionIndex).Scale)
            Next
            For Each section In previous.Sections
                If section.RegionIndex >= lockedCount Then Continue For
                fixed.Add(Tuple.Create(group.BeamId, section.SectionId, section.SourceRegionIndex))
                Dim caption = section.Drawing.OfType(Of cSTR_DrawingText)().FirstOrDefault(Function(item) item.layer = ENUM_DrawingObjectLayer.TEXT_TMCS)
                Dim number As Integer
                If caption IsNot Nothing AndAlso Integer.TryParse(caption.text_string.Replace("%%u", "").Split("-"c)(0), number) Then
                    numbers(Tuple.Create(group.BeamId, section.SectionId)) = number
                End If
                packed.Sections.Add(section)
                result.Sections.Add(section)
                Pack_Bounds_Ex_Add_Guide(result, section.DisplayBounds, result.SharedFrames(section.RegionIndex).Scale, section.SectionId)
            Next
        Next
    End Sub

    ''' <summary>Chốt từng khung ghép với các mặt cắt thật sự cần vẽ. Cách tuần tự vẫn xếp cả lô cùng quy cách.</summary>
    Private Shared Function Pack_Bounds_Ex_Plan(figures As List(Of BoundFigure), lockedCount As Integer,
                                                Optional keepSeparate As HashSet(Of Integer) = Nothing,
                                                Optional groupByBeam As Dictionary(Of Integer, Integer) = Nothing) As List(Of clsRCB_BoundPacking.Row)
        Dim rows As New List(Of clsRCB_BoundPacking.Row)()
        Dim shown As New HashSet(Of Tuple(Of Integer, Integer, Integer))()
        For Each figure In figures
            figure.UsesSharedSection = False
            figure.OverflowSlot = Nothing
        Next
        shown.Clear()
        Dim first = 0
        Dim frameIndex = lockedCount
        Dim openFrame As BoundFrame
        Dim hasJoinedParts = figures.Any(Function(item) item.KeepWithOwner)
        While first < figures.Count
            Dim head = figures(first)
            Dim frame = head.Frame
            Dim after As Integer
            If rows.Count > 0 AndAlso head.PreferInline AndAlso frame.Factor = 1D AndAlso openFrame.Factor > 1D AndAlso
               (keepSeparate Is Nothing OrElse Not keepSeparate.Contains(head.Group.BeamId)) AndAlso
               (groupByBeam Is Nothing OrElse groupByBeam(figures(first - 1).Group.BeamId) = groupByBeam(head.Group.BeamId)) AndAlso
               Pack_Bounds_Ex_Get_Frame(head.Group, openFrame.Factor).Matches(openFrame) Then
                after = first + 1
                While after < figures.Count AndAlso figures(after).RowGroup = head.RowGroup
                    after += 1
                End While
                Dim previous = rows.Last()
                If figures.GetRange(first, after - first).All(Function(item) frame.Matches(item.Frame)) AndAlso
                   Pack_Bounds_Ex_Plan_Rows(figures, first, after, openFrame, previous, shown, True, rows) Then
                    first = after
                    Continue While
                End If
            End If

            Dim paired = hasJoinedParts OrElse head.PreferInline OrElse head.SourceRegion >= 0 AndAlso head.Section IsNot Nothing
            Dim minimumHeight As Double = 0
            Dim elevations As Integer = 0
            after = first
            While after < figures.Count
                Dim item = figures(after)
                If Not frame.Matches(item.Frame) Then Exit While
                If groupByBeam IsNot Nothing AndAlso groupByBeam(item.Group.BeamId) <> groupByBeam(head.Group.BeamId) Then Exit While
                If after > first AndAlso Not (item.KeepWithOwner AndAlso item.Owner Is figures(after - 1).Owner) AndAlso
                   keepSeparate IsNot Nothing AndAlso keepSeparate.Contains(item.Group.BeamId) AndAlso
                   item.Group Is figures(after - 1).Group AndAlso item.PreviousFrame >= 0 AndAlso figures(after - 1).PreviousFrame >= 0 AndAlso
                   item.PreviousFrame <> figures(after - 1).PreviousFrame Then Exit While
                If paired AndAlso item.PreferInline Then
                    If elevations > 0 Then minimumHeight += frame.Gap
                    minimumHeight += item.Bounds.Height
                    elevations += 1
                    If after > first AndAlso (elevations > frame.RowLimit OrElse minimumHeight > frame.Height - 2D * frame.Inset + clsRCB_BoundPacking.Tolerance) Then Exit While
                End If
                after += 1
            End While
            shown.Clear()
            Dim newFrame As New clsRCB_BoundPacking.Row With {.Frame = frameIndex + 1}
            If Not Pack_Bounds_Ex_Plan_Rows(figures, first, after, frame, newFrame, shown, paired, rows) Then
                Dim reason = "Mặt đứng, mặt cắt ngang và chi tiết nối không vừa cùng một khung."
                Throw New BeamLayoutException(head.Group.BeamId, reason, $"Dầm {head.Owner.BeamName}: {reason}")
            End If
            openFrame = frame
            frameIndex = rows.Last().Frame
            first = rows.Last().Ending
        End While
        Return rows
    End Function

    ''' <summary>Xếp các bound chưa có trên khung đích. Khi sang khung khác, xét lại từ mặt đứng hoặc mặt cắt kế tiếp trong danh sách nguồn.</summary>
    Private Shared Function Pack_Bounds_Ex_Plan_Rows(figures As List(Of BoundFigure), first As Integer, after As Integer, frame As BoundFrame,
                                                     previous As clsRCB_BoundPacking.Row, shown As HashSet(Of Tuple(Of Integer, Integer, Integer)),
                                                     paired As Boolean, rows As List(Of clsRCB_BoundPacking.Row)) As Boolean
        Dim append = previous.NumberInFrame > 0
        Dim down As Double = 0
        If append AndAlso Not paired Then down = previous.Bottom + frame.Gap
        Dim width = frame.Width - 2D * frame.Inset
        Dim height = frame.Height - 2D * frame.Inset - down
        Dim maxRows = frame.RowLimit
        If Not paired Then maxRows -= previous.NumberInFrame
        If append AndAlso (maxRows <= 0 OrElse height <= 0) Then Return False

        Dim visible As New List(Of Integer)()
        Dim sharedIndices As New List(Of Integer)()
        Dim candidateSections As New HashSet(Of Tuple(Of Integer, Integer, Integer))(shown)
        For index = first To after - 1
            Dim figure = figures(index)
            If paired AndAlso figure.Section IsNot Nothing AndAlso Not candidateSections.Add(figure.SectionIdentity) Then
                sharedIndices.Add(index)
                Continue For
            End If
            If Not Pack_Bounds_Ex_Fits(figure.Bounds, width, height) Then
                If append Then Return False
                Dim caption = "Mặt đứng " & figure.Part?.BeamName
                Dim reason = "Mặt đứng vượt vùng vẽ."
                If figure.Section IsNot Nothing Then
                    caption = $"Mặt cắt {figure.Section.SectionId} của dầm {figure.Section.BeamName}"
                    reason = "Mặt cắt vượt vùng vẽ."
                    If figure.Section.JoinSupportIndex > 0 Then
                        caption = $"Chi tiết nối tại gối {figure.Section.JoinSupportIndex + 1} của dầm {figure.Section.BeamName}"
                        reason = "Chi tiết nối vượt vùng vẽ."
                    End If
                End If
                Throw New BeamLayoutException(figure.Group.BeamId, reason, $"{caption} có bound {figure.Bounds.Width:0.##} × {figure.Bounds.Height:0.##} mm, vượt vùng vẽ {width:0.##} × {height:0.##} mm.")
            End If
            visible.Add(index)
        Next

        Dim items(visible.Count - 1) As clsRCB_BoundPacking.Figure
        Dim rowLimit = visible.Count
        For i = visible.Count - 1 To 0 Step -1
            Dim figure = figures(visible(i))
            If i + 1 < visible.Count AndAlso figure.RowGroup <> figures(visible(i + 1)).RowGroup Then rowLimit = i + 1
            items(i) = New clsRCB_BoundPacking.Figure With {.Bounds = figure.Bounds, .RowLimit = rowLimit, .PreferInline = figure.PreferInline}
        Next
        Dim packer As New clsRCB_BoundPacking(items, width, height, frame.Gap, maxRows)
        Dim trial = packer.Pack()
        If paired Then
            visible.Add(after)
            Return Pack_Bounds_Ex_Plan_Rows_Ex_Accept_Compacted(figures, rows, trial, visible, sharedIndices, frame, previous, shown)
        End If
        If append AndAlso trial.Last().Frame > 1 Then Return False
        visible.Add(after)
        Dim head = figures(first)
        Dim fillOverflow = Not append AndAlso (head.PreferInline OrElse head.Section IsNot Nothing AndAlso head.SourceRegion >= 0)
        Dim firstFrameRow = rows.Count
        For Each row In trial
            If paired AndAlso row.Frame > 1 Then Exit For
            Dim frameNumber = previous.Frame + row.Frame - 1
            If fillOverflow AndAlso rows.Count > firstFrameRow AndAlso rows.Last().Frame <> frameNumber Then
                If Pack_Bounds_Ex_Plan_Rows_Ex_Fill_Overflow(figures, rows, firstFrameRow, after, width, frame.Gap, shown) Then Return True
                firstFrameRow = rows.Count
            End If
            rows.Add(New clsRCB_BoundPacking.Row With {
                .First = visible(row.First), .Ending = visible(row.Ending), .Frame = frameNumber,
                .NumberInFrame = previous.NumberInFrame + row.NumberInFrame, .Down = down + row.Down, .Height = row.Height
            })
            If paired Then
                For i = row.First To row.Ending - 1
                    Dim figure = figures(visible(i))
                    If figure.Section IsNot Nothing Then shown.Add(figure.SectionIdentity)
                Next
            End If
        Next
        Dim ending = rows.Last().Ending
        For Each index In sharedIndices
            If index >= ending Then Exit For
            figures(index).UsesSharedSection = True
        Next
        If fillOverflow Then Pack_Bounds_Ex_Plan_Rows_Ex_Fill_Overflow(figures, rows, firstFrameRow, after, width, frame.Gap, shown)
        Return True
    End Function

    ''' <summary>Nhận tiền tố dài nhất vừa khung sau khi dồn mặt cắt và dùng chung hình đã có.</summary>
    Private Shared Function Pack_Bounds_Ex_Plan_Rows_Ex_Accept_Compacted(figures As List(Of BoundFigure), rows As List(Of clsRCB_BoundPacking.Row),
                                                                       trial As List(Of clsRCB_BoundPacking.Row), visible As List(Of Integer),
                                                                       sharedIndices As List(Of Integer), frame As BoundFrame,
                                                                       previous As clsRCB_BoundPacking.Row,
                                                                       shown As HashSet(Of Tuple(Of Integer, Integer, Integer))) As Boolean
        Dim append = previous.NumberInFrame > 0
        Dim firstFrameRow = rows.Count
        If append Then
            While firstFrameRow > 0 AndAlso rows(firstFrameRow - 1).Frame = previous.Frame
                firstFrameRow -= 1
            End While
        End If
        Dim candidates = rows.GetRange(firstFrameRow, rows.Count - firstFrameRow)
        Dim retainedCount = candidates.Count
        Dim down As Double = 0D
        If retainedCount > 0 Then down = candidates.Last().Bottom + frame.Gap
        Dim baselineEnding = visible(0)
        For Each row In trial
            ' Phần chỗ thu hồi xét theo thứ tự nguồn: hoàn tất dầm đang có trong khung trước, sau đó mới tới trọn cụm của dầm kế tiếp.
            If row.Frame = 1 Then baselineEnding = visible(row.Ending)
            ' Down giữ thứ tự nguồn dù packer thử sang khung. Vị trí thật được tính từ bound sau dồn.
            candidates.Add(New clsRCB_BoundPacking.Row With {
                .First = visible(row.First), .Ending = visible(row.Ending), .Frame = previous.Frame,
                .NumberInFrame = candidates.Count + 1, .Down = down, .Height = row.Height
            })
            down += row.Height + frame.Gap
        Next
        Dim completingBeamId As Integer = -1
        If baselineEnding > visible(0) Then completingBeamId = figures(baselineEnding - 1).Group.BeamId
        For Each index In sharedIndices
            figures(index).UsesSharedSection = True
        Next

        Dim accepted As Boolean = False
        Dim height = frame.Height - 2D * frame.Inset
        Dim width = frame.Width - 2D * frame.Inset
        Dim sharedSet = New HashSet(Of Integer)(sharedIndices)
        While candidates.Count > retainedCount
            Dim lastRow = candidates.Last()
            Dim isNextBeam = figures(lastRow.Ending - 1).Group.BeamId <> completingBeamId
            If Not append AndAlso lastRow.Ending > baselineEnding AndAlso Not Pack_Bounds_Ex_Plan_Rows_Ex_Accept_Compacted_Ex_Ends_Beam(figures, lastRow.Ending, isNextBeam) Then
                ' Dầm đang có trong khung cần trọn phần mặt đứng còn lại; dầm kế tiếp cần trọn cả mặt đứng và mặt cắt.
                candidates.RemoveAt(candidates.Count - 1)
                Continue While
            End If
            If Not append Then
                Dim trialShown As New HashSet(Of Tuple(Of Integer, Integer, Integer))(shown)
                For index = visible(0) To lastRow.Ending - 1
                    If figures(index).Section IsNot Nothing Then trialShown.Add(figures(index).SectionIdentity)
                Next
                Pack_Bounds_Ex_Plan_Rows_Ex_Fill_Overflow(figures, candidates, 0, visible.Last(), width, frame.Gap, trialShown)
            End If
            Dim positions = Pack_Bounds_Ex_Plan_Display(figures, candidates, 0, frame)
            Dim usedHeight = positions.Values.Max(Function(position) position.Down + position.RowHeight)
            Dim usedRows = positions.Values.Max(Function(position) position.RowNumber)
            Dim fits = usedHeight <= height + clsRCB_BoundPacking.Tolerance AndAlso usedRows <= frame.RowLimit
            If Not fits AndAlso candidates.Last().Ending > lastRow.Ending Then
                For index = lastRow.Ending To candidates.Last().Ending - 1
                    figures(index).UsesSharedSection = sharedSet.Contains(index)
                    figures(index).OverflowSlot = Nothing
                Next
                candidates(candidates.Count - 1) = lastRow
                positions = Pack_Bounds_Ex_Plan_Display(figures, candidates, 0, frame)
                usedHeight = positions.Values.Max(Function(position) position.Down + position.RowHeight)
                usedRows = positions.Values.Max(Function(position) position.RowNumber)
                fits = usedHeight <= height + clsRCB_BoundPacking.Tolerance AndAlso usedRows <= frame.RowLimit
            End If
            Dim candidateEnd = candidates.Last().Ending
            Dim splitsOwner = candidateEnd < figures.Count AndAlso figures(candidateEnd).KeepWithOwner AndAlso
                              figures(candidateEnd - 1).Owner Is figures(candidateEnd).Owner
            If fits AndAlso Not splitsOwner Then
                accepted = True
                Exit While
            End If
            If append Then Exit While
            candidates.RemoveAt(candidates.Count - 1)
        End While

        Dim ending = visible(0)
        If accepted Then ending = candidates.Last().Ending
        For Each index In sharedIndices
            figures(index).UsesSharedSection = index < ending
        Next
        If Not accepted Then Return False

        rows.AddRange(candidates.Skip(retainedCount))
        For index = visible(0) To ending - 1
            If figures(index).Section IsNot Nothing Then shown.Add(figures(index).SectionIdentity)
        Next
        Return True
    End Function

    ''' <summary>
    ''' Kiểm tra điểm kết thúc của phần mở rộng có chứa trọn mặt đứng của dầm đứng ngay trước điểm đó hay không.
    ''' </summary>
    ''' <param name="figures">Danh sách bound theo thứ tự nguồn; các bound cùng dầm nằm liền nhau.</param>
    ''' <param name="ending">Chỉ số bound đầu tiên không thuộc phần mở rộng, lớn hơn 0.</param>
    ''' <param name="includeSections">True với dầm kế tiếp: yêu cầu trọn cả mặt cắt để không tách cụm của dầm sang hai khung.</param>
    ''' <returns>True khi sau điểm kết thúc không còn mặt đứng (và mặt cắt nếu yêu cầu) của cùng dầm; với dầm đang hoàn tất, mặt cắt còn lại để bước chèn mặt cắt xử lý.</returns>
    Private Shared Function Pack_Bounds_Ex_Plan_Rows_Ex_Accept_Compacted_Ex_Ends_Beam(figures As List(Of BoundFigure), ending As Integer, includeSections As Boolean) As Boolean
        Dim beamId = figures(ending - 1).Group.BeamId
        For index = ending To figures.Count - 1
            Dim item = figures(index)
            If item.Group.BeamId <> beamId Then Exit For
            If item.Part IsNot Nothing Then Return False
            If includeSections AndAlso Not item.UsesSharedSection Then Return False
        Next
        Return True
    End Function

    ''' <summary>Trước khi chuyển khung, chèn các mặt cắt còn lại vào đuôi những hàng trước mặt đứng sở hữu.</summary>
    Private Shared Function Pack_Bounds_Ex_Plan_Rows_Ex_Fill_Overflow(figures As List(Of BoundFigure), rows As List(Of clsRCB_BoundPacking.Row),
                                                                    firstFrameRow As Integer, after As Integer, width As Double, gap As Double,
                                                                    shown As HashSet(Of Tuple(Of Integer, Integer, Integer))) As Boolean
        Dim lastRowIndex = rows.Count - 1
        Dim lastRow = rows(lastRowIndex)
        Dim pending = lastRow.Ending
        If pending >= after OrElse figures(pending).Section Is Nothing OrElse figures(pending).KeepWithOwner OrElse figures(pending).SourceRegion < 0 Then Return False

        Dim owner = figures(pending).Owner
        Dim firstFigureInFrame = rows(firstFrameRow).First
        Dim ownerIndex = figures.FindLastIndex(pending - 1, pending - firstFigureInFrame, Function(item) item.Part IsNot Nothing)
        If ownerIndex < 0 OrElse figures(ownerIndex).Owner IsNot owner Then Return False
        Dim ownerRow = lastRowIndex
        While rows(ownerRow).First > ownerIndex
            ownerRow -= 1
        End While
        If ownerRow = firstFrameRow Then Return False

        Dim slots As New List(Of Rect)(ownerRow - firstFrameRow)
        For index = firstFrameRow To ownerRow - 1
            Dim row = rows(index)
            Dim left As Double = 0
            For placed = row.First To row.Ending - 1
                Dim item = figures(placed)
                If Not item.UsesSharedSection Then left += item.Bounds.Width + gap
            Next
            If left < width Then slots.Add(New Rect(left, row.Down, width - left, row.Height))
        Next
        If slots.Count = 0 Then Return False

        Dim sectionEnd = pending
        Dim groupWidth As Double = 0
        Dim groupHeight As Double = 0
        While sectionEnd < after
            Dim item = figures(sectionEnd)
            If item.Section Is Nothing OrElse item.Owner IsNot owner Then Exit While
            If Not shown.Contains(item.SectionIdentity) Then
                If groupWidth > 0 Then groupWidth += gap
                groupWidth += item.Bounds.Width
                groupHeight = Math.Max(groupHeight, item.Bounds.Height)
            End If
            sectionEnd += 1
        End While

        Const tolerance = clsRCB_BoundPacking.Tolerance
        Dim firstSlot = 0
        Dim lastSlot = slots.Count - 1
        Dim wholeGroupSlot = slots.FindLastIndex(Function(slot) groupWidth <= slot.Width + tolerance AndAlso groupHeight <= slot.Height + tolerance)
        If wholeGroupSlot >= 0 Then
            firstSlot = wholeGroupSlot
            lastSlot = wholeGroupSlot
        End If
        For index = firstSlot To lastSlot
            Dim slot = slots(index)
            Dim left = slot.Left
            While pending < sectionEnd
                Dim item = figures(pending)
                Dim identity = item.SectionIdentity
                If shown.Contains(identity) Then
                    item.UsesSharedSection = True
                Else
                    If Not Pack_Bounds_Ex_Fits(item.Bounds, slot.Right - left, slot.Height) Then Exit While
                    item.OverflowSlot = New Rect(left, slot.Top, item.Bounds.Width, slot.Height)
                    shown.Add(identity)
                    left += item.Bounds.Width + gap
                End If
                pending += 1
            End While
            If pending = sectionEnd Then Exit For
        Next
        If pending = lastRow.Ending Then Return False

        'Vẫn duyệt theo thứ tự nguồn để giữ khóa mặt đứng, số mặt cắt và phạm vi tỷ lệ của khung này.
        lastRow.Ending = pending
        rows(lastRowIndex) = lastRow
        Return True
    End Function

    ''' <summary>Chuẩn bị biến thể tỷ lệ theo khung giữa các lượt tính số học và dùng lại biến thể đã dựng.</summary>
    Private Shared Function Pack_Bounds_Ex_Resolve_Scales(figures As List(Of BoundFigure), rows As List(Of clsRCB_BoundPacking.Row), locked As SplitResult,
                                                         lockedCount As Integer, numbers As Dictionary(Of Tuple(Of Integer, Integer), Integer),
                                                         progress As Action(Of String, Integer, Integer),
                                                         Optional groupByBeam As Dictionary(Of Integer, Integer) = Nothing) As List(Of clsRCB_BoundPacking.Row)
        Dim rendered As New Dictionary(Of Integer, cSTR_RCB_RenderResult)()
        Dim variants As New Dictionary(Of Tuple(Of SplitSection, Integer), SplitSection)()
        Dim previousScopes As New Dictionary(Of Tuple(Of Integer, Integer, Integer), Integer)()
        If locked IsNot Nothing Then
            Dim owners As New Dictionary(Of Tuple(Of Integer, Integer), Integer)()
            For Each packed In locked.PackedBeamLayouts
                For index = 0 To packed.Layout.Parts.Count - 1
                    owners(Tuple.Create(packed.BeamId, index)) = packed.Layout.Parts(index).RegionIndex
                Next
            Next
            Dim copies = locked.Sections.ToLookup(Function(section) Tuple.Create(section.BeamId, section.SectionId, section.SourceRegionIndex))
            Dim onSheet = locked.Sections.ToLookup(Function(section) Tuple.Create(section.BeamId, section.SectionId, section.RegionIndex))
            For Each figure In figures
                Dim ownerFrame As Integer
                If Not owners.TryGetValue(Tuple.Create(figure.Group.BeamId, figure.Owner.RegionIndex), ownerFrame) Then Continue For
                figure.PreviousFrame = ownerFrame
                If figure.Section Is Nothing Then Continue For
                Dim key = Tuple.Create(figure.Group.BeamId, figure.Section.SectionId, figure.SourceRegion)
                Dim previous = copies(key).FirstOrDefault()
                If previous Is Nothing Then previous = onSheet(Tuple.Create(figure.Group.BeamId, figure.Section.SectionId, ownerFrame)).FirstOrDefault()
                If previous Is Nothing Then Continue For
                figure.PreviousFrame = previous.RegionIndex
                previousScopes(key) = previous.ScaleFrameIndex
            Next
        End If
        Dim keepSeparate As New HashSet(Of Integer)()
        For attempt = 1 To 8
            Pack_Bounds_Ex_Get_Scopes(figures, rows, locked, lockedCount)
            Dim retryLayout As Boolean = False
            For Each figure In figures
                If figure.Section Is Nothing OrElse figure.SourceRegion < 0 OrElse keepSeparate.Contains(figure.Group.BeamId) Then Continue For
                Dim previousScope As Integer
                Dim key = Tuple.Create(figure.Group.BeamId, figure.Section.SectionId, figure.SourceRegion)
                If previousScopes.TryGetValue(key, previousScope) AndAlso previousScope <> figure.ScaleFrameIndex AndAlso
                   Pack_Bounds_Ex_Get_Section_Scale(figure, previousScope) <> Pack_Bounds_Ex_Get_Section_Scale(figure, figure.ScaleFrameIndex) Then
                    If keepSeparate.Add(figure.Group.BeamId) Then retryLayout = True
                End If
            Next
            If retryLayout Then
                rows = Pack_Bounds_Ex_Plan(figures, lockedCount, keepSeparate, groupByBeam)
                Continue For
            End If
            Dim changed As Boolean = False
            For Each figure In figures
                If figure.Section Is Nothing Then Continue For
                Dim source = figure.SourceSection
                Dim group = figure.Group
                Dim scale = Pack_Bounds_Ex_Get_Section_Scale(figure, figure.ScaleFrameIndex)
                If scale = figure.Section.FramedScale Then Continue For
                Dim number As Integer
                If source.JoinSupportIndex = 0 Then number = numbers(Tuple.Create(group.BeamId, source.SectionId))
                Dim prepared As SplitSection = Nothing
                If scale = source.FramedScale Then
                    prepared = Pack_Bounds_Ex_Number_Section(source, number)
                Else
                    Dim key = Tuple.Create(source, scale)
                    If Not variants.TryGetValue(key, prepared) Then
                        progress?.Invoke($"Đang chuẩn bị tỷ lệ riêng cho mặt cắt dầm {source.BeamName}…", 0, 0)
                        Dim render As cSTR_RCB_RenderResult = Nothing
                        rendered.TryGetValue(group.BeamId, render)
                        prepared = Arrange_Beam_Rows_Ex_Get_Sequential_Section(group, source, figure.Frame.Scale, figure.ScaleFrameIndex, render)
                        prepared = Pack_Bounds_Ex_Number_Section(prepared, number)
                        rendered(group.BeamId) = render
                        variants.Add(key, prepared)
                    End If
                End If
                figure.Section = prepared
                changed = True
            Next
            If Not changed Then Return rows
            progress?.Invoke($"Đang xếp lại {figures.Count} bound với tỷ lệ riêng…", 0, 0)
            rows = Pack_Bounds_Ex_Plan(figures, lockedCount, keepSeparate, groupByBeam)
        Next
        Throw New InvalidOperationException("Tỷ lệ mặt cắt riêng chưa ổn định theo khung đích. Hãy thử hệ số khung hoặc tỷ lệ khác.")
    End Function

    ''' <summary>Lấy tỷ lệ riêng của đúng bản mặt cắt theo khung, dùng chung khi thử dồn và khi dựng hình.</summary>
    Private Shared Function Pack_Bounds_Ex_Get_Section_Scale(figure As BoundFigure, scope As Integer) As Integer
        Dim source = figure.SourceSection
        Dim beamScopes = figure.Group.SourceContext?.Beam.FramedSectionFrameScales
        Dim scales As Dictionary(Of String, Integer) = Nothing
        Dim scale As Integer
        If beamScopes IsNot Nothing AndAlso beamScopes.TryGetValue(scope, scales) AndAlso Not String.IsNullOrEmpty(source.SectionKey) AndAlso
           scales.TryGetValue(source.SectionKey, scale) Then Return scale
        Return source.FramedScale
    End Function

    Private Shared Sub Pack_Bounds_Ex_Get_Scopes(figures As List(Of BoundFigure), rows As List(Of clsRCB_BoundPacking.Row), locked As SplitResult, lockedCount As Integer)
        Dim lastFrame As New Dictionary(Of Integer, Integer)()
        Dim scopes As New Dictionary(Of Integer, Integer)()
        If lockedCount > 0 Then
            For Each beam In locked.Sections.Where(Function(item) item.RegionIndex < lockedCount).GroupBy(Function(item) item.BeamId)
                scopes(beam.Key) = beam.Select(Function(section) section.RegionIndex).Distinct().Count() - 1
                lastFrame(beam.Key) = -1
            Next
        End If
        For Each row In rows
            For index = row.First To row.Ending - 1
                Dim figure = figures(index)
                If figure.Section Is Nothing Then Continue For
                Dim beamId = figure.Group.BeamId
                If Not scopes.ContainsKey(beamId) Then
                    scopes.Add(beamId, 0)
                ElseIf lastFrame(beamId) <> row.Frame Then
                    scopes(beamId) += 1
                End If
                lastFrame(beamId) = row.Frame
                figure.ScaleFrameIndex = scopes(beamId)
            Next
        Next
    End Sub

    ''' <summary>Chốt vị trí trong khung ghép. Dùng lại chỗ trống bên phải mặt đứng cho mặt cắt đã đặt cùng khung.</summary>
    Private Shared Function Pack_Bounds_Ex_Plan_Display(figures As List(Of BoundFigure), rows As List(Of clsRCB_BoundPacking.Row),
                                                               first As Integer, frame As BoundFrame) As Dictionary(Of Integer, BoundPlacement)
        Dim elevations As New List(Of BoundDisplayRow)()
        Dim sections As New List(Of BoundDisplayRow)()
        Dim rowsByDown As New Dictionary(Of Double, BoundDisplayRow)()
        Dim last = first
        While last < rows.Count AndAlso rows(last).Frame = rows(first).Frame
            Dim row = rows(last)
            Dim display As New BoundDisplayRow With {.Height = row.Height}
            rowsByDown.Add(row.Down, display)
            If figures(row.First).Part IsNot Nothing OrElse figures(row.First).KeepWithOwner Then
                elevations.Add(display)
            Else
                sections.Add(display)
            End If
            last += 1
        End While

        For rowIndex = first To last - 1
            Dim row = rows(rowIndex)
            For index = row.First To row.Ending - 1
                Dim figure = figures(index)
                If figure.UsesSharedSection Then Continue For
                Dim destination = rowsByDown(row.Down)
                If figure.OverflowSlot.HasValue Then destination = rowsByDown(figure.OverflowSlot.Value.Top)
                If destination.Items.Count > 0 Then destination.UsedWidth += frame.Gap
                destination.Items.Add(index)
                destination.UsedWidth += figure.Bounds.Width
            Next
        Next

        Dim width = frame.Width - 2D * frame.Inset
        Pack_Bounds_Ex_Place_Ex_Promote_Sections(figures, elevations, sections, width, frame.Gap)

        Dim placements As New Dictionary(Of Integer, BoundPlacement)()
        Dim down As Double = 0D
        Dim rowNumber = 0
        For Each row In elevations.Concat(sections)
            If row.Items.Count = 0 Then Continue For
            rowNumber += 1
            Dim left As Double = 0D
            For Each index In row.Items
                placements.Add(index, New BoundPlacement With {.Left = left, .Down = down, .RowHeight = row.Height, .RowNumber = rowNumber})
                left += figures(index).Bounds.Width + frame.Gap
            Next
            down += row.Height + frame.Gap
        Next
        Return placements
    End Function

    ''' <summary>Chèn mặt cắt cùng dầm trong khung vào dòng còn chỗ, dùng bound đúng tỷ lệ của từng hình.</summary>
    Private Shared Sub Pack_Bounds_Ex_Place_Ex_Promote_Sections(figures As List(Of BoundFigure), elevations As List(Of BoundDisplayRow),
                                                               sections As List(Of BoundDisplayRow),
                                                               width As Double, gap As Double)
        If sections.Count = 0 OrElse elevations.Count = 0 Then Return
        Dim promoted As New HashSet(Of Integer)()
        For Each elevation In elevations
            If elevation.Items.Count = 0 OrElse figures(elevation.Items(0)).KeepWithOwner Then Continue For
            Dim remaining = width - elevation.UsedWidth - gap
            If remaining <= 0D Then Continue For
            Dim beamId = figures(elevation.Items(0)).Group.BeamId

            Dim originalCount = elevation.Items.Count
            For Each row In sections
                For Each index In row.Items
                    Dim figure = figures(index)
                    If figure.SourceRegion < 0 OrElse figure.KeepWithOwner Then Continue For
                    If promoted.Contains(index) OrElse Not Pack_Bounds_Ex_Fits(figure.Bounds, remaining, elevation.Height) Then Continue For
                    If figure.Group.BeamId <> beamId Then Continue For
                    elevation.Items.Add(index)
                    promoted.Add(index)
                    remaining -= figure.Bounds.Width + gap
                Next
            Next
            If elevation.Items.Count > originalCount Then
                ' Giữ mặt đứng đầu dòng. Các mặt cắt đi theo thứ tự nguồn, kể cả khi đến từ dòng trước.
                elevation.Items.Sort(1, elevation.Items.Count - 1, Comparer(Of Integer).Default)
            End If
        Next

        If promoted.Count = 0 Then Return
        For Each row In sections
            Dim removed = row.Items.RemoveAll(Function(index) promoted.Contains(index))
            If removed > 0 AndAlso row.Items.Count > 0 Then row.Height = row.Items.Max(Function(index) figures(index).Bounds.Height)
        Next
    End Sub

    ''' <summary>Gắn khung và độ dịch sau khi chốt dòng, kiểm tra lề và khoảng hở ngay khi ghi vị trí.</summary>
    Private Shared Sub Pack_Bounds_Ex_Place(result As SplitResult, figures As List(Of BoundFigure), rows As List(Of clsRCB_BoundPacking.Row),
                                           packedByBeam As Dictionary(Of Integer, SplitResult), framesByPart As Dictionary(Of SplitPart, Integer),
                                           locked As SplitResult, lockedCount As Integer, paired As Boolean, progress As Action(Of String, Integer, Integer))
        Pack_Bounds_Ex_Get_Scopes(figures, rows, locked, lockedCount)
        Dim originals = clsRCB_FloorRenderer.Get_Preview_Bounds(result.OriginalDrawing)
        Dim frameTop = originals.Bottom
        Dim firstLeft As Double? = Nothing
        If lockedCount > 0 Then
            frameTop = locked.SharedFrames(lockedCount).Bounds.Bottom
            firstLeft = locked.SharedFrames(lockedCount).Bounds.Left
        End If
        Dim current As SplitFrame = Nothing
        Dim currentMembers As New HashSet(Of Tuple(Of Integer, Integer))()
        Dim previousBottom As Double = 0D
        Dim reportClock = Stopwatch.StartNew()
        Dim template As BoundFrame
        Dim displayPositions As Dictionary(Of Integer, BoundPlacement) = Nothing
        For rowIndex = 0 To rows.Count - 1
            Dim row = rows(rowIndex)
            If current Is Nothing OrElse row.Frame > result.SharedFrames.Count Then
                template = figures(row.First).Frame
                current = Arrange_Beam_Rows_Ex_Add_Frame(result, current, figures(row.First).Group.BeamId, originals.Right, frameTop,
                                                         template.Width, template.Height, template.Scale, template.Factor, firstLeft)
                currentMembers.Clear()
                previousBottom = 0D
                If paired Then displayPositions = Pack_Bounds_Ex_Plan_Display(figures, rows, rowIndex, template)
            End If
            Dim frameIndex = row.Frame - 1
            Dim displayRowNumber = row.NumberInFrame
            Dim top = current.Bounds.Bottom - template.Inset - row.Down
            Dim left = current.Bounds.Left + template.Inset
            Dim interior = current.Bounds
            interior.Inflate(clsRCB_BoundPacking.Tolerance - template.Inset, clsRCB_BoundPacking.Tolerance - template.Inset)
            If row.Down + clsRCB_BoundPacking.Tolerance < previousBottom Then Throw New InvalidOperationException("Các dòng xếp còn chồng lấn.")
            previousBottom = row.Bottom + template.Gap
            For index = row.First To row.Ending - 1
                Dim figure = figures(index)
                If figure.UsesSharedSection Then Continue For
                Dim bounds = figure.Bounds
                Dim figureLeft = left
                Dim figureTop = top
                Dim displayHeight = row.Height
                If displayPositions IsNot Nothing Then
                    Dim position = displayPositions(index)
                    figureLeft = current.Bounds.Left + template.Inset + position.Left
                    figureTop = current.Bounds.Bottom - template.Inset - position.Down
                    displayHeight = position.RowHeight
                    displayRowNumber = position.RowNumber
                End If
                Dim target As New Rect(figureLeft, figureTop - bounds.Height, bounds.Width, bounds.Height)
                If Not interior.Contains(target) OrElse bounds.Height > displayHeight + clsRCB_BoundPacking.Tolerance Then
                    Throw New BeamLayoutException(figure.Group.BeamId, "Hình sau khi xếp vượt khung.", "Bound sau khi đặt vượt vùng sử dụng của khung.")
                End If
                Dim packed = packedByBeam(figure.Group.BeamId)
                If figure.Part IsNot Nothing Then
                    Dim part = figure.Part
                    part.Offset = New cSTR_Point(CDec(figureLeft - bounds.Left), CDec(figureTop - bounds.Bottom))
                    part.Bounds = target
                    part.DisplayBounds = target
                    part.RegionIndex = frameIndex
                    framesByPart.Add(figure.Owner, frameIndex)
                    result.Parts.Add(part)
                    packed.Parts.Add(part)
                    Pack_Bounds_Ex_Add_Guide(result, target, current.Scale)
                Else
                    Dim section = Arrange_Beam_Rows_Ex_Place_Section(figure.Section, figureLeft, figureTop, frameIndex)
                    section.DisplayBounds = New Rect(figureLeft, figureTop - displayHeight, bounds.Width, displayHeight)
                    section.OriginRegionIndex = framesByPart(figure.Owner)
                    section.SourceRegionIndex = figure.SourceRegion
                    section.ScaleFrameIndex = figure.ScaleFrameIndex
                    result.Sections.Add(section)
                    packed.Sections.Add(section)
                    Pack_Bounds_Ex_Add_Guide(result, section.DisplayBounds, current.Scale, section.SectionId)
                End If
                Dim anchor = Tuple.Create(figure.Group.BeamId, figure.Owner.RegionIndex)
                If currentMembers.Add(anchor) Then current.Members.Add(anchor)
                If displayPositions Is Nothing Then left += bounds.Width + template.Gap
            Next
            If row.First = 0 OrElse row.Ending = figures.Count OrElse reportClock.ElapsedMilliseconds >= LayoutProgressIntervalMs Then
                progress?.Invoke($"Đã đặt hình đến khung {row.Frame}, dòng {displayRowNumber}.", row.Ending, figures.Count)
                reportClock.Restart()
            End If
        Next
        result.RegionCount = result.Regions.Count
        result.Bounds = originals
        For Each frame In result.Regions
            result.Bounds = Rect.Union(result.Bounds, frame)
        Next
    End Sub

    Private Shared Sub Pack_Bounds_Ex_Add_Frame_Guide(result As SplitResult, index As Integer)
        Try_Split_Ex_Rectangle(result.Guides, result.Regions(index), ENUM_Color.Gray, "RCB_SPLIT_REGION_" & index.ToString(CultureInfo.InvariantCulture), ENUM_DrawingObjectLayer.BORDER)
    End Sub

    Private Shared Sub Pack_Bounds_Ex_Add_Guide(result As SplitResult, bounds As Rect, scale As Integer, Optional sectionId As Integer = 0)
        Dim gap = CornerSizeOnPaper * scale
        Dim color = ENUM_Color.Blue
        Dim boundsIdentity = String.Empty
        Dim cornersIdentity = String.Empty
        If sectionId <> 0 Then
            Dim identity = "RCB_SECTION_" & sectionId.ToString(CultureInfo.InvariantCulture) & "|RCB_NON_PRINT_SECTION"
            boundsIdentity = identity & "_BOUNDS"
            cornersIdentity = identity & "_CORNERS"
            color = ENUM_Color.Gray
        End If
        Try_Split_Ex_Rectangle(result.Guides, bounds, color, boundsIdentity)
        For Each x In New Double() {bounds.Left - gap, bounds.Right}
            For Each y In New Double() {bounds.Top - gap, bounds.Bottom}
                Try_Split_Ex_Rectangle(result.Guides, New Rect(x, y, gap, gap), ENUM_Color.Gray, cornersIdentity, ENUM_DrawingObjectLayer.KHONG_IN)
            Next
        Next
    End Sub
End Class
