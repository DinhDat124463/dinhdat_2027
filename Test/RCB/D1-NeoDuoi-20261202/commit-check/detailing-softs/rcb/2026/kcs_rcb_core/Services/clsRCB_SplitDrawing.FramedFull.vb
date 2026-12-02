Imports System.Windows
Imports System.Windows.Media
Imports System.Globalization
Imports kcs_common.clsFunc_JSON
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsRCB_SplitData
Imports kcs_rcb_core.clsSYS_VAR

Partial Public NotInheritable Class clsRCB_SplitDrawing
    Private Shared Function Try_Place_Framed_Full_Ex_Get_Initial_Settings(beam As cSTR_Beam, settings As SplitSettings) As SplitSettings
        Dim effectiveScale As Decimal
        If beam.SplitSpaceScales IsNot Nothing Then beam.SplitSpaceScales.TryGetValue(0, effectiveScale)
        If beam.SplitSpaceFactors IsNot Nothing Then
            Dim factor As Decimal
            If beam.SplitSpaceFactors.TryGetValue(0, factor) Then effectiveScale = factor * settings.SpaceScale
        End If
        If effectiveScale = 0D Then Return settings
        Return Try_Resize_Space_Ex_Get_Settings(settings, New Dictionary(Of Integer, Decimal) From {{0, effectiveScale}}, 0)
    End Function

    Public Shared Function Try_Edit_Framed_Scale(source As SplitResult, beamId As Integer, sectionKey As String, scale As Integer, ByRef result As SplitResult, msg_error As List(Of String)) As Boolean
        Dim targets = New Tuple(Of Integer, String)() {Tuple.Create(beamId, sectionKey)}
        Return Try_Edit_Framed_Content_Scales(source, targets, scale, result, msg_error)
    End Function

    Public Shared Function Try_Edit_Framed_Content_Scales(source As SplitResult, targets As IEnumerable(Of Tuple(Of Integer, String)), scale As Integer, ByRef result As SplitResult, msg_error As List(Of String), Optional progress As Action(Of String, Integer, Integer) = Nothing) As Boolean
        msg_error.Clear()
        result = Nothing
        Try
            Dim edits = targets.GroupBy(Function(target) target.Item1).ToList()
            If scale <= 0 OrElse edits.Count = 0 Then
                Throw New InvalidOperationException("Chưa chọn hình của dầm trong khung hoặc tỷ lệ không hợp lệ.")
            End If
            Dim groups As New List(Of SplitBeamLayout)(source.BeamLayouts)
            For Each edit In edits
                Dim original = source.BeamLayouts.First(Function(group) group.BeamId = edit.Key)
                If Not original.Settings.Place_Full_In_Frame OrElse original.Layout.Parts.Count = 0 Then
                    Throw New InvalidOperationException("Dầm đã chọn không còn hình trong khung.")
                End If
                Dim context = JSON_Make_Copy(original.SourceContext)
                For Each sectionKey In edit.Select(Function(target) target.Item2).Distinct()
                    If sectionKey Is Nothing Then
                        context.Beam.FramedElevationScale = scale
                    Else
                        Dim key = sectionKey
                        If Not original.Layout.Sections.Any(Function(section) section.SectionKey = key) Then
                            Throw New InvalidOperationException("Mặt cắt đã chọn không còn trong khung.")
                        End If
                        If context.Beam.FramedSectionScales Is Nothing Then context.Beam.FramedSectionScales = New Dictionary(Of String, Integer)(StringComparer.Ordinal)
                        context.Beam.FramedSectionScales(sectionKey) = scale
                    End If
                Next
                Dim draft As New SplitBeamLayout With {
                    .BeamId = original.BeamId, .Settings = original.Settings, .PlanningSettings = original.PlanningSettings,
                    .SourceContext = context, .SpaceScales = original.SpaceScales, .Layout = original.Layout
                }
                Dim frameScale = original.Settings.SpaceScale * Get_Space_Factor(original, 0)
                If progress IsNot Nothing Then progress("Đang đổi tỷ lệ hình dầm " & context.Beam.Name & "…", 0, 0)
                groups(groups.IndexOf(original)) = Try_Resize_Space_Ex_Resize_Group(draft, 0, frameScale, progress)
            Next
            If progress IsNot Nothing Then progress("Đang sắp xếp lại các hình trong khung…", 0, 0)
            Dim accepted = Try_Resplit_Ex_Combine(groups, source.OriginalDrawing, progress, previous:=source)
            accepted.SkippedBeamCount = source.SkippedBeamCount
            result = accepted
            Return True
        Catch ex As Exception
            msg_error.Add("Không đổi được tỷ lệ hình trong khung: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Ghi tỷ lệ vào đúng bản mặt cắt của khung đang chọn, giữ bản nguồn để dựng lại và chỉ nhận khi toàn bộ khung hợp lệ.</summary>
    Public Shared Function Try_Edit_Framed_Section_Frame(source As SplitResult, targets As IEnumerable(Of SplitSection), scale As Integer, ByRef result As SplitResult, msg_error As List(Of String), Optional progress As Action(Of String, Integer, Integer) = Nothing) As Boolean
        msg_error.Clear()
        result = Nothing
        Try
            Dim selected = targets.ToList()
            If scale <= 0 OrElse selected.Count = 0 Then Throw New InvalidOperationException("Chưa chọn mặt cắt hoặc tỷ lệ không hợp lệ.")
            Dim groups As New List(Of SplitBeamLayout)(source.BeamLayouts)
            For Each edits In selected.GroupBy(Function(section) section.BeamId)
                Dim original = source.BeamLayouts.First(Function(group) group.BeamId = edits.Key)
                Dim context = JSON_Make_Copy(original.SourceContext)
                If context.Beam.FramedSectionFrameScales Is Nothing Then context.Beam.FramedSectionFrameScales = New Dictionary(Of Integer, Dictionary(Of String, Integer))()
                For Each section In edits
                    Dim target = section
                    If target.ScaleFrameIndex < 0 OrElse Not source.Sections.Any(
                        Function(item) item.BeamId = target.BeamId AndAlso item.SectionKey = target.SectionKey AndAlso item.ScaleFrameIndex = target.ScaleFrameIndex) Then
                        Throw New InvalidOperationException("Mặt cắt đã chọn không còn trong khung.")
                    End If
                    Dim scales As Dictionary(Of String, Integer) = Nothing
                    If Not context.Beam.FramedSectionFrameScales.TryGetValue(target.ScaleFrameIndex, scales) Then
                        scales = New Dictionary(Of String, Integer)(StringComparer.Ordinal)
                        context.Beam.FramedSectionFrameScales.Add(target.ScaleFrameIndex, scales)
                    End If
                    scales(target.SectionKey) = scale
                Next
                groups(groups.IndexOf(original)) = New SplitBeamLayout With {
                    .BeamId = original.BeamId, .Settings = original.Settings, .PlanningSettings = original.PlanningSettings,
                    .SourceContext = context, .SpaceScales = original.SpaceScales, .Layout = original.Layout
                }
            Next
            If progress IsNot Nothing Then progress("Đang dựng các mặt cắt theo tỷ lệ riêng trong khung…", 0, 0)
            result = Try_Resplit_Ex_Combine(groups, source.OriginalDrawing, progress, previous:=source)
            If source.UsesBoundLayout Then
                Dim applied = result.Sections.ToLookup(Function(section) Tuple.Create(section.BeamId, section.SectionKey, section.ScaleFrameIndex))
                For Each section In selected
                    Dim key = Tuple.Create(section.BeamId, section.SectionKey, section.ScaleFrameIndex)
                    If Not applied(key).Any(Function(item) item.FramedScale = scale) Then
                        Throw New InvalidOperationException("Mặt cắt đã chọn không còn ở khung tương ứng sau khi đổi tỷ lệ.")
                    End If
                Next
            End If
            result.SkippedBeamCount = source.SkippedBeamCount
            Return True
        Catch ex As Exception
            result = Nothing
            msg_error.Add("Không đổi được tỷ lệ mặt cắt trong khung: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Áp dụng override sau khi đã xác định khung hiển thị. Bản chụp nguồn giữ hình học mặc định để các lần dựng không nhân dồn tỷ lệ.</summary>
    Private Shared Function Apply_Framed_Section_Scales(result As SplitResult, Optional firstMutableFrame As Integer = 0) As SplitResult
        Dim hasOverrides = result.BeamLayouts.Any(
            Function(group) group.SourceContext IsNot Nothing AndAlso group.SourceContext.Beam.FramedSectionFrameScales IsNot Nothing AndAlso group.SourceContext.Beam.FramedSectionFrameScales.Count > 0)
        If hasOverrides AndAlso result.PackedBeamLayouts.Count = 0 Then
            For Each group In result.BeamLayouts
                result.PackedBeamLayouts.Add(New SplitBeamLayout With {
                    .BeamId = group.BeamId, .Settings = group.Settings, .PlanningSettings = group.PlanningSettings,
                    .SourceContext = group.SourceContext, .SpaceScales = group.SpaceScales, .Layout = Try_Resplit_Ex_Copy_Layout(group.Layout)
                })
            Next
            result.Sections = result.PackedBeamLayouts.SelectMany(Function(group) group.Layout.Sections).ToList()
        End If
        Dim changedFrames As New HashSet(Of Integer)()
        For Each beamSections In result.Sections.GroupBy(Function(section) section.BeamId)
            Dim scopeIndex = 0
            Dim group = result.BeamLayouts.First(Function(item) item.BeamId = beamSections.Key)
            Dim rendered As cSTR_RCB_RenderResult = Nothing
            For Each frameSections In beamSections.GroupBy(Function(section) section.RegionIndex).OrderBy(Function(frame) frame.Key)
                If frameSections.Key < firstMutableFrame Then
                    scopeIndex += 1
                    Continue For
                End If
                For Each section In frameSections
                    section.ScaleFrameIndex = scopeIndex
                Next
                Dim frameScales As Dictionary(Of String, Integer) = Nothing
                If group.SourceContext Is Nothing OrElse group.SourceContext.Beam.FramedSectionFrameScales Is Nothing OrElse
                   Not group.SourceContext.Beam.FramedSectionFrameScales.TryGetValue(scopeIndex, frameScales) Then
                    scopeIndex += 1
                    Continue For
                End If
                Dim context = group.SourceContext
                For Each section In frameSections
                    Dim sectionScale As Integer
                    If Not frameScales.TryGetValue(section.SectionKey, sectionScale) OrElse sectionScale = section.FramedScale Then Continue For
                    If sectionScale <= 0 Then Throw New InvalidOperationException("Tỷ lệ mặt cắt trong khung phải lớn hơn 0.")
                    If rendered Is Nothing Then
                        Dim msg_error As New List(Of String)()
                        If Not Try_Split_Ex_Render_Elevation(context.Beam, group.Settings, context.Settings, context.Notes, rendered, msg_error) Then Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
                    End If
                    Dim frameScale = group.Settings.SpaceScale
                    If frameScale <= 0 Then frameScale = group.Settings.Scale
                    Dim replacement = Rebuild_Framed_Section(context, rendered, section, frameScale, sectionScale)
                    section.Drawing = replacement.Drawing
                    section.SourceBounds = replacement.SourceBounds
                    section.FramedScale = replacement.FramedScale
                    changedFrames.Add(section.RegionIndex)
                Next
                scopeIndex += 1
            Next
        Next
        For Each frameIndex In changedFrames
            Apply_Framed_Section_Scales_Ex_Place_Rows(result, frameIndex)
        Next
        If changedFrames.Count > 0 Then
            result.Guides = Apply_Framed_Section_Scales_Ex_Refresh_Guides(result.Guides, result.Sections, result.BeamLayouts)
            For Each group In result.PackedBeamLayouts
                group.Layout.Guides = Apply_Framed_Section_Scales_Ex_Refresh_Guides(group.Layout.Guides, group.Layout.Sections, result.BeamLayouts)
            Next
        End If
        Return result
    End Function

    Private Shared Sub Apply_Framed_Section_Scales_Ex_Place_Rows(result As SplitResult, frameIndex As Integer)
        Dim sections = result.Sections.Where(Function(section) section.RegionIndex = frameIndex).ToList()
        Dim frame = result.Regions(frameIndex)
        Dim firstGroup = result.BeamLayouts.First(Function(group) group.BeamId = sections(0).BeamId)
        Dim frameScale = firstGroup.Settings.SpaceScale
        If frameScale <= 0 Then frameScale = firstGroup.Settings.Scale
        Dim gap = CornerSizeOnPaper * frameScale
        For Each row In sections.GroupBy(Function(section) section.Bounds.Bottom)
            Dim left = row.Min(Function(section) section.Bounds.Left)
            For Each section In row.OrderBy(Function(item) item.Bounds.Left)
                Dim bounds = section.SourceBounds
                section.Offset = New cSTR_Point(CDec(left - bounds.Left), CDec(row.Key - bounds.Bottom))
                section.Bounds = New Rect(left, row.Key - bounds.Height, bounds.Width, bounds.Height)
                section.DisplayBounds = section.Bounds
                left += bounds.Width + gap
            Next
        Next
        Dim occupied = result.Parts.Where(Function(part) part.RegionIndex = frameIndex).Select(Function(part) part.Bounds).ToList()
        occupied.AddRange(sections.Select(Function(section) section.Bounds))
        For index = 0 To occupied.Count - 1
            If Not frame.Contains(occupied(index)) Then Throw New InvalidOperationException("Mặt cắt ở tỷ lệ mới vượt khung đã chọn.")
            For otherIndex = index + 1 To occupied.Count - 1
                If occupied(index).IntersectsWith(occupied(otherIndex)) Then Throw New InvalidOperationException("Mặt cắt ở tỷ lệ mới chồng lên hình khác trong khung đã chọn.")
            Next
        Next
    End Sub

    Private Shared Function Apply_Framed_Section_Scales_Ex_Refresh_Guides(source As KCS_DrawingObjectData, sections As IEnumerable(Of SplitSection), groups As IEnumerable(Of SplitBeamLayout)) As KCS_DrawingObjectData
        If Not source.Any(Function(item) item.xdata IsNot Nothing AndAlso item.xdata.Contains("RCB_NON_PRINT_SECTION")) Then Return source
        Dim guides As New KCS_DrawingObjectData()
        guides.AddRange(source.Where(Function(item) item.xdata Is Nothing OrElse Not item.xdata.Contains("RCB_NON_PRINT_SECTION")))
        For Each section In sections
            Dim identity = "RCB_SECTION_" & section.SectionId.ToString(CultureInfo.InvariantCulture)
            Try_Split_Ex_Rectangle(guides, section.DisplayBounds, ENUM_Color.Gray, identity & "|RCB_NON_PRINT_SECTION_BOUNDS")
            Dim settings = groups.First(Function(group) group.BeamId = section.BeamId).Settings
            Dim scale = settings.SpaceScale
            If scale <= 0 Then scale = settings.Scale
            Dim gap = CornerSizeOnPaper * scale
            For Each x In New Double() {section.DisplayBounds.Left - gap, section.DisplayBounds.Right}
                For Each y In New Double() {section.DisplayBounds.Top - gap, section.DisplayBounds.Bottom - gap}
                    Try_Split_Ex_Rectangle(guides, New Rect(x, y, gap, gap), ENUM_Color.Gray, identity & "|RCB_NON_PRINT_SECTION_CORNERS", ENUM_DrawingObjectLayer.KHONG_IN)
                Next
            Next
        Next
        Return guides
    End Function

    Private Shared Function Try_Place_Framed_Full(beam As cSTR_Beam, settings As SplitSettings, drawingSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, rendered As cSTR_RCB_RenderResult, ByRef result As SplitResult, Optional prepareOnly As Boolean = False) As Boolean
        result = Nothing
        Dim frameScale = settings.SpaceScale
        Dim elevationScale = beam.FramedElevationScale.GetValueOrDefault(settings.Scale)
        If frameScale <= 0 OrElse elevationScale <= 0 Then Throw New InvalidOperationException("Tỷ lệ khung hoặc mặt đứng không hợp lệ.")

        Dim placement = JSON_Make_Copy(settings)
        placement.B = settings.B * settings.Scale / frameScale
        placement.H = settings.H * settings.Scale / frameScale
        placement.Margin = settings.Margin * settings.Scale / frameScale
        placement.Scale = frameScale
        Dim gap = CornerSizeOnPaper * frameScale
        Dim inset = Math.Max(gap, CDbl(placement.Margin * frameScale))
        Dim usableWidth = CDbl(placement.B * frameScale) - 2D * inset
        Dim usableHeight = CDbl(placement.H * frameScale) - 2D * inset

        Dim native = Scale_Drawing_To_Frame(rendered.Drawing, elevationScale, frameScale)
        Dim bounds = clsRCB_SplitPresentation.Get_Bounds(native)
        If bounds.IsEmpty Then Return False
        bounds.Inflate(BoundsPadding, BoundsPadding)
        If bounds.Width > usableWidth OrElse bounds.Height > usableHeight Then Return False
        Dim part As New SplitPart With {
            .NativeDrawing = native, .Source = clsRCB_DrawingXData.Create_Preview_Drawing(native),
            .BeamName = beam.Name, .FramedScale = elevationScale,
            .Clip = clsRCB_FloorRenderer.Get_Preview_Bounds(rendered.PreviewDrawing)
        }
        For Each group In rendered.SectionGroups
            Dim section = Create_Framed_Section(beam, group, frameScale, drawingSettings, notes)
            If prepareOnly AndAlso (section.SourceBounds.Width > usableWidth + clsRCB_BoundPacking.Tolerance OrElse section.SourceBounds.Height > usableHeight + clsRCB_BoundPacking.Tolerance) Then Return False
            part.Sections.Add(section)
        Next
        For Each layer In clsRCB_RebarJoin.Get_Joined_Layers(rendered, drawingSettings)
            part.Sections.Add(Create_Join_Section(beam, rendered, layer, frameScale, drawingSettings, notes))
        Next
        If prepareOnly Then
            part.Bounds = bounds
            result = New SplitResult With {.Parts = New List(Of SplitPart) From {part}}
            Return True
        End If
        Dim placeSectionsInSharedLayout = settings.Arrangement = SplitArrangement.Sections_Beside_Full_Elevation
        If part.Sections.Count > 0 AndAlso Not placeSectionsInSharedLayout Then
            Dim rows As List(Of List(Of SplitSection)) = Nothing
            Dim sectionHeight As Double
            If Not Arrange_Sections(part.Sections, usableWidth, gap, rows, sectionHeight) Then Return False
            If 1 + rows.Count > placement.MaxRows Then Return False
            If bounds.Height + gap + sectionHeight > usableHeight Then Return False
        End If
        Dim candidate As New SplitResult()
        Dim regionIndex = Try_Split_Ex_Add_Region(placement, candidate)
        Dim region = candidate.Regions(regionIndex)
        part.RegionIndex = regionIndex
        part.Offset = New cSTR_Point(CDec(region.Left + inset - bounds.Left), CDec(region.Bottom - inset - bounds.Bottom))
        bounds.Offset(CDbl(part.Offset.X), CDbl(part.Offset.Y))
        part.Bounds = bounds
        part.DisplayBounds = bounds
        candidate.Parts.Add(part)
        If part.Sections.Count > 0 AndAlso Not placeSectionsInSharedLayout Then
            Dim regionBySection = part.Sections.ToDictionary(Function(section) section, Function(section) regionIndex)
            Try_Split_Ex_Place_Section_Group(placement, candidate, part.Sections, regionBySection, regionIndex, bounds.Top - gap)
        End If
        result = candidate
        Return True
    End Function

    Private Shared Function Create_Framed_Section(beam As cSTR_Beam, group As cSTR_RCB_Section_Group, frameScale As Integer, drawingSettings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, Optional frameSectionScale As Integer = 0) As SplitSection
        Dim sectionScale = Get_Framed_Section_Scale(beam, group.Key, frameScale, frameSectionScale)
        Dim drawing = Draw_Section_For_Frame(group, sectionScale, frameScale, drawingSettings, notes)
        Dim sectionDrawing = Scale_Drawing_To_Frame_Ex_Transform(drawing, 1D, frameScale)
        Dim sectionBounds = clsRCB_SplitPresentation.Get_Bounds(sectionDrawing)
        If sectionBounds.IsEmpty Then Throw New InvalidOperationException("Không đo được mặt cắt " & group.Id.ToString() & ".")
        sectionBounds.Inflate(BoundsPadding, BoundsPadding)
        Return New SplitSection With {
            .BeamId = beam.id, .BeamName = beam.Name, .SectionId = group.Id, .SectionKey = group.Key,
            .FramedScale = sectionScale, .Drawing = sectionDrawing, .SourceBounds = sectionBounds
        }
    End Function

    ''' <summary>Dùng cùng thứ tự ưu tiên tỷ lệ cho mặt cắt ngang và chi tiết nối của dầm.</summary>
    Private Shared Function Get_Framed_Section_Scale(beam As cSTR_Beam, key As String, frameScale As Integer, frameSectionScale As Integer) As Integer
        If frameSectionScale > 0 Then Return frameSectionScale
        Dim saved As Integer
        If beam.FramedSectionScales IsNot Nothing AndAlso beam.FramedSectionScales.TryGetValue(key, saved) Then Return saved
        If beam.Model IsNot Nothing Then Return beam.Model.SectionDrawingScaleOverride.GetValueOrDefault(frameScale)
        Return frameScale
    End Function

    ''' <summary>Giữ một hình cho mỗi lớp đã nối ở một gối; khóa âm tách các hình này khỏi dãy số mặt cắt ngang.</summary>
    Private Shared Function Create_Join_Section(beam As cSTR_Beam, rendered As cSTR_RCB_RenderResult, layer As cSTR_RCB_JoinPreview,
                                                frameScale As Integer, settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile,
                                                Optional frameSectionScale As Integer = 0) As SplitSection
        Dim key = clsRCB_RebarJoin.Get_Layer_Key(layer)
        Dim sectionScale = Get_Framed_Section_Scale(beam, key, frameScale, frameSectionScale)
        Dim id = -layer.Bars.Where(Function(bar) bar.JoinId > 0).Min(Function(bar) bar.JoinId)
        SyncLock clsFunc_RCB.Render_Lock
            Using context As New clsRCB_RenderContext(settings, notes, framedDrawing:=True)
                Dim drawing = clsRCB_RebarJoin.Draw_Joined_Layer(layer, rendered, beam.Name, sectionScale, frameScale)
                Dim bounds = clsRCB_SplitPresentation.Get_Bounds(drawing)
                If bounds.IsEmpty Then Throw New InvalidOperationException($"Không đo được chi tiết nối của {beam.Name} tại gối {layer.SupportIndex + 1}.")
                bounds.Inflate(BoundsPadding, BoundsPadding)
                Return New SplitSection With {
                    .BeamId = beam.id, .BeamName = beam.Name, .JoinSupportIndex = layer.SupportIndex, .SectionId = id,
                    .SectionKey = key, .FramedScale = sectionScale, .Drawing = drawing, .SourceBounds = bounds
                }
            End Using
        End SyncLock
    End Function

    ''' <summary>Dựng lại đúng loại hình của nguồn khi đổi tỷ lệ trong một khung.</summary>
    Private Shared Function Rebuild_Framed_Section(context As cSTR_RCB_ScheduleRequest, rendered As cSTR_RCB_RenderResult, source As SplitSection,
                                                   frameScale As Integer, sectionScale As Integer) As SplitSection
        If source.JoinSupportIndex > 0 Then
            Dim layer = clsRCB_RebarJoin.Get_Joined_Layers(rendered, context.Settings).First(Function(item) clsRCB_RebarJoin.Get_Layer_Key(item) = source.SectionKey)
            Return Create_Join_Section(context.Beam, rendered, layer, frameScale, context.Settings, context.Notes, sectionScale)
        End If
        Dim group = rendered.SectionGroups.First(Function(item) item.Key = source.SectionKey)
        Return Create_Framed_Section(context.Beam, group, frameScale, context.Settings, context.Notes, sectionScale)
    End Function

    ''' <summary>Đổi từ hình học 1:1 sang tọa độ khung; chữ nguồn đã dựng theo mẫu số hình. DIM giữ đối tượng native và bù hệ số đo.</summary>
    Friend Shared Function Scale_Drawing_To_Frame(source As KCS_DrawingObjectData, viewScale As Integer, frameScale As Integer) As KCS_DrawingObjectData
        Return Scale_Drawing_To_Frame_Ex_Transform(source, CDec(frameScale) / viewScale, frameScale)
    End Function

    ''' <summary>Áp dụng hệ số đồng dạng tường minh lên bản sao bằng cùng bộ đổi tọa độ của hình trong khung.</summary>
    Friend Shared Function Scale_Drawing_To_Frame_Ex_Transform(source As KCS_DrawingObjectData, factor As Decimal, frameScale As Integer) As KCS_DrawingObjectData
        If factor <= 0D Then Throw New ArgumentOutOfRangeException(NameOf(factor))
        Dim drawing As New KCS_DrawingObjectData()
        For Each item In clsRCB_DrawingXData.Copy_Drawing(source)
            Dim dimension = TryCast(item, cSTR_DrawingDIM)
            If dimension Is Nothing Then
                drawing.Add(item)
            Else
                drawing.AddRange(clsRCB_SplitPresentation.Create_Single_Dimensions(dimension))
            End If
        Next
        Dim points As New HashSet(Of cSTR_Point)()
        For index = 0 To drawing.Count - 1
            Dim item = drawing(index)
            If TypeOf item Is cSTR_DrawingStructureElement_Rebar Then
                item = clsRCB_RebarPolyline.Create_From_Rebar(DirectCast(item, cSTR_DrawingStructureElement_Rebar))
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_Stirrup_Round Then
                item = clsRCB_RebarPolyline.Create_From_Stirrup(DirectCast(item, cSTR_DrawingStructureElement_Stirrup_Round))
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_Stirrup_C Then
                item = clsRCB_RebarPolyline.Create_From_Stirrup(DirectCast(item, cSTR_DrawingStructureElement_Stirrup_C))
            End If
            drawing(index) = item
            If TypeOf item Is cSTR_DrawingLine Then
                Dim line = DirectCast(item, cSTR_DrawingLine)
                points.Add(line.start_point)
                points.Add(line.end_point)
            ElseIf TypeOf item Is cSTR_DrawingBreakLine Then
                Dim line = DirectCast(item, cSTR_DrawingBreakLine)
                points.Add(line.start_point)
                points.Add(line.end_point)
            ElseIf TypeOf item Is cSTR_DrawingPolyline Then
                points.UnionWith(DirectCast(item, cSTR_DrawingPolyline).points)
            ElseIf TypeOf item Is cSTR_DrawingPolygon Then
                Dim polygon = DirectCast(item, cSTR_DrawingPolygon)
                points.UnionWith(polygon.points)
                For Each loopPoints In polygon.inner_loops
                    points.UnionWith(loopPoints)
                Next
            ElseIf TypeOf item Is cSTR_DrawingHatch Then
                Dim hatch = DirectCast(item, cSTR_DrawingHatch)
                points.UnionWith(hatch.points)
                For Each loopPoints In hatch.inner_loops
                    points.UnionWith(loopPoints)
                Next
                hatch.pattern_scale = hatch.EffectivePatternScale() * CDbl(factor)
                hatch.scale = frameScale
                hatch.pattern_strokes = Try_Place_Framed_Full_Ex_Scale_Geometry(hatch.pattern_strokes, factor)
                hatch.pattern_dots = Try_Place_Framed_Full_Ex_Scale_Geometry(hatch.pattern_dots, factor)
            ElseIf TypeOf item Is cSTR_DrawingCircle Then
                Dim circle = DirectCast(item, cSTR_DrawingCircle)
                points.Add(circle.center_point)
                circle.radius *= CDbl(factor)
            ElseIf TypeOf item Is cSTR_DrawingText Then
                Dim caption = DirectCast(item, cSTR_DrawingText)
                points.Add(caption.insertPoint)
                caption.height *= CDbl(factor)
            ElseIf TypeOf item Is cSTR_DrawingBlock Then
                Dim block = DirectCast(item, cSTR_DrawingBlock)
                points.Add(block.insertPoint)
                block.scale *= CDbl(factor)
            ElseIf TypeOf item Is cSTR_DrawingStructureElement_RebarNode Then
                Dim node = DirectCast(item, cSTR_DrawingStructureElement_RebarNode)
                points.Add(node.insertPoint)
                node.scale *= CDbl(factor)
            ElseIf TypeOf item Is cSTR_DrawingLevelSymbol Then
                Dim level = DirectCast(item, cSTR_DrawingLevelSymbol)
                points.Add(level.insertPoint)
                level.draw_scale = frameScale
            ElseIf TypeOf item Is cSTR_DrawingLeader Then
                Dim leader = DirectCast(item, cSTR_DrawingLeader)
                points.UnionWith(leader.points)
                leader.dim_scale = frameScale
            ElseIf TypeOf item Is cSTR_DrawingDIM Then
                Dim dimension = DirectCast(item, cSTR_DrawingDIM)
                If dimension.dim_linear_factor = 0D Then dimension.dim_linear_factor = 1D
                If String.IsNullOrWhiteSpace(dimension.text_string) Then
                    Dim dx = dimension.x2 - dimension.x1
                    Dim dy = dimension.y2 - dimension.y1
                    Dim measurement = Math.Sqrt(dx * dx + dy * dy) * dimension.dim_linear_factor
                    dimension.text_string = Math.Round(measurement, 0, MidpointRounding.ToEven).ToString(CultureInfo.InvariantCulture)
                End If
                dimension.x1 *= CDbl(factor)
                dimension.y1 *= CDbl(factor)
                dimension.x2 *= CDbl(factor)
                dimension.y2 *= CDbl(factor)
                dimension.dim_foot *= CDbl(factor)
                dimension.dim_scale = frameScale
                dimension.dim_style_name = Get_DimStyle(frameScale)
                dimension.dim_linear_factor /= CDbl(factor)
            ElseIf factor <> 1D Then
                Throw New InvalidOperationException("Chưa hỗ trợ quy đổi đối tượng " & item.type.ToString() & " trong khung.")
            End If
        Next
        For Each point In points
            If point Is Nothing Then Continue For
            point.X *= factor
            point.Y *= factor
        Next
        Return drawing
    End Function

    Private Shared Function Try_Place_Framed_Full_Ex_Scale_Geometry(source As Geometry, factor As Decimal) As Geometry
        If source Is Nothing OrElse factor = 1D Then Return source
        Dim scaled As New GeometryGroup With {.Transform = New ScaleTransform(CDbl(factor), CDbl(factor))}
        scaled.Children.Add(source)
        scaled.Freeze()
        Return scaled
    End Function
End Class
