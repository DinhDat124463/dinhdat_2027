Imports System.Linq
Imports System.Windows
Imports kcs_common.clsFunc_JSON
Imports kcs_rcb_core.clsSYS_VAR
Imports kcs_rcb_core.clsRCB_SplitData
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_common.clsSYS_TYPE

''' <summary>Chia lại phần còn lại của dầm khi đổi kích thước không gian, dùng cùng lõi chọn điểm ngắt và kiểm tra native.</summary>
Partial Public NotInheritable Class clsRCB_SplitDrawing
    ''' <summary>Chia từ khung được chọn, giữ nguyên khung trước và tỷ lệ riêng từng khung sau; chỉ nhận kết quả đầy đủ trên bản sao.</summary>
    Private Shared Function Try_Resize_Space_Ex_Resize_Group(source As SplitBeamLayout, regionIndex As Integer, spaceScale As Decimal, Optional progress As Action(Of String, Integer, Integer) = Nothing, Optional allowFullReflow As Boolean = False) As SplitBeamLayout
        If regionIndex < 0 OrElse regionIndex >= source.Layout.Regions.Count OrElse spaceScale <= 0 Then Throw New InvalidOperationException("Chỉ số khung phải hợp lệ và tỷ lệ phải lớn hơn 0.")
        If source.SourceContext Is Nothing Then Throw New InvalidOperationException("Thiếu dữ liệu nguồn để chia lại không gian vẽ.")
        Dim scales As New Dictionary(Of Integer, Decimal)(source.SpaceScales)
        Dim baseScale = source.Settings.SpaceScale
        If baseScale <= 0 Then baseScale = source.Settings.Scale
        If spaceScale = baseScale Then
            scales.Remove(regionIndex)
        Else
            scales(regionIndex) = spaceScale
        End If
        Dim settingsAt As Func(Of Integer, SplitSettings) = Function(index) Try_Resize_Space_Ex_Get_Settings(source.Settings, scales, index + regionIndex)
        Dim context = source.SourceContext
        Dim rendered As cSTR_RCB_RenderResult = Nothing
        Dim msg_error As New List(Of String)()
        If progress IsNot Nothing Then progress("Đang dựng nguồn để chia lại không gian vẽ...", 0, 0)
        If Not Try_Split_Ex_Render_Elevation(context.Beam, source.Settings, context.Settings, context.Notes, rendered, msg_error) Then Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        If source.Layout.UsesBoundLayout Then
            Return Try_Resize_Space_Ex_Rebuild_Bounds(source, regionIndex, scales, rendered, settingsAt, allowFullReflow, progress)
        End If
        Dim reflowFull As Boolean = False
        If source.Layout.Parts.Count = 1 AndAlso source.Layout.Parts(0).FramedScale > 0 Then
            Dim framedSettings = settingsAt(0)
            Dim framed As SplitResult = Nothing
            If allowFullReflow Then
                Dim frameScales As Dictionary(Of String, Integer) = Nothing
                If context.Beam.FramedSectionFrameScales IsNot Nothing AndAlso context.Beam.FramedSectionFrameScales.TryGetValue(0, frameScales) Then
                    context = JSON_Make_Copy(context)
                    If context.Beam.FramedSectionScales Is Nothing Then context.Beam.FramedSectionScales = New Dictionary(Of String, Integer)(StringComparer.Ordinal)
                    For Each section In source.Layout.Sections
                        Dim sectionScale As Integer
                        If frameScales.TryGetValue(section.SectionKey, sectionScale) Then context.Beam.FramedSectionScales(section.SectionKey) = sectionScale
                    Next
                End If
            End If
            If Try_Place_Framed_Full(context.Beam, framedSettings, context.Settings, context.Notes, rendered, framed) Then
                Dim positioned As New SplitResult()
                Dim previousFrame = source.Layout.Regions(0)
                Try_Split_Ex_Append_Beam(framedSettings, previousFrame, previousFrame.Left - framed.Regions(0).Width / 2D, framed, positioned)
                Return New SplitBeamLayout With {.BeamId = source.BeamId, .Settings = source.Settings, .PlanningSettings = source.PlanningSettings, .SourceContext = source.SourceContext, .SpaceScales = scales, .Layout = positioned}
            End If
            If Not allowFullReflow Then
                Throw New InvalidOperationException("Dầm full và các mặt cắt không vừa kích thước khung đã chọn.")
            End If
            reflowFull = True
        End If
        Dim preceding = source.Layout.Parts.Where(Function(part) part.RegionIndex < regionIndex).ToList()
        Dim remaining = source.Layout.Parts.Where(Function(part) part.RegionIndex >= regionIndex).ToList()
        Dim suffix As New SplitResult()
        Dim sections As New Dictionary(Of Integer, SplitSection)()
        Dim rows As New List(Of List(Of SplitPart))()
        Dim current As New List(Of SplitPart)()
        Dim sourceBounds = clsRCB_FloorRenderer.Get_Preview_Bounds(rendered.PreviewDrawing)
        Dim endX = sourceBounds.Right
        Dim nextX = endX
        If regionIndex = 0 Then
            nextX = sourceBounds.Left
        ElseIf remaining.Count > 0 Then
            nextX = remaining(0).Clip.Left
        End If
        While nextX < endX - 0.001
            If rows.Count > 4096 Then Throw New InvalidOperationException("Số không gian chia lại vượt giới hạn.")
            Dim settings = settingsAt(rows.Count)
            Dim maximumRows = settings.MaxRows
            If settings.Arrangement = SplitArrangement.Sections_With_Elevation Then maximumRows -= 1
            If current.Count >= maximumRows Then
                rows.Add(current)
                current = New List(Of SplitPart)()
                Continue While
            End If
            If progress IsNot Nothing Then progress("Đang tối ưu vị trí cắt…", rows.Count, 0)
            Dim planned As SplitResult = Nothing
            Dim number = preceding.Count + rows.Sum(Function(row) row.Count) + current.Count + 1
            Dim planningSettings = JSON_Make_Copy(settings)
            planningSettings.SpaceScale = settings.SpaceScale
            If source.PlanningSettings IsNot Nothing Then
                planningSettings.Arrangement = source.PlanningSettings.Arrangement
                planningSettings.MaxRows = source.PlanningSettings.MaxRows
            End If
            If Not Try_Split_Ex_Beam(context.Beam, planningSettings, context.Settings, context.Notes, planned, msg_error, rendered, nextX, number) Then
                If current.Count > 0 Then
                    rows.Add(current)
                    current = New List(Of SplitPart)()
                    Continue While
                End If
                Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
            End If
            Dim part = planned.Parts(0)
            For index = 0 To part.Sections.Count - 1
                Dim section = part.Sections(index)
                If Not sections.ContainsKey(section.SectionId) Then sections.Add(section.SectionId, section)
                part.Sections(index) = sections(section.SectionId)
            Next
            Dim trial As New SplitResult()
            trial.Parts.AddRange(current)
            trial.Parts.Add(part)
            trial = Try_Resplit_Ex_Copy_Layout(trial)
            Try_Split_Ex_Place(settings, trial)
            If current.Count > 0 AndAlso trial.Regions.Count > 1 Then
                rows.Add(current)
                current = New List(Of SplitPart)()
                Continue While
            End If
            current.Add(part)
            If part.Clip.Right <= nextX + 0.001 Then Throw New InvalidOperationException("Điểm chia không tiến về cuối dầm.")
            nextX = part.Clip.Right
        End While
        If current.Count > 0 Then rows.Add(current)
        Dim total = preceding.Count + rows.Sum(Function(row) row.Count)
        Dim partNumber = preceding.Count
        If progress IsNot Nothing Then progress("Đang tính tọa độ bố trí…", 0, 0)
        Dim originalTitle = rendered.PreviewDrawing.OfType(Of cSTR_DrawingText)().First(Function(item) Try_Split_Ex_Is_Title(item))
        For index = 0 To rows.Count - 1
            Dim settings = settingsAt(index)
            Dim row As New SplitResult()
            For Each part In rows(index)
                partNumber += 1
                For Each title In part.Annotations.OfType(Of cSTR_DrawingText)().Where(Function(item) item.xdata = "RCB_SPLIT_TITLE")
                    title.text_string = originalTitle.text_string
                    If total > 1 Then title.text_string &= " (Đoạn " & partNumber.ToString() & "/" & total.ToString() & ")"
                Next
                row.Parts.Add(part)
            Next
            Try_Split_Ex_Place(settings, row)
            If row.Regions.Count <> 1 Then Throw New InvalidOperationException("Không xếp được các đoạn trong không gian đã chia lại.")
            Try_Split_Ex_Equalize_Bounds(settings, row)
            Dim left As Double = 0D
            If suffix.Regions.Count > 0 Then left = suffix.Regions.Last().Right + CDbl(settings.B * settings.Scale) / 2D
            Try_Split_Ex_Append_Beam(settings, New Rect(0, 0, 0, 0), left - CDbl(settings.B * settings.Scale) / 2D, row, suffix)
        Next
        Dim extra As New List(Of SplitSection)()
        Dim covered As New HashSet(Of Integer)(suffix.Parts.SelectMany(Function(part) part.Sections).Select(Function(section) section.SectionId))
        Dim sectionSources As IEnumerable(Of SplitSection) = source.Layout.Sections.Where(Function(item) item.RegionIndex >= regionIndex)
        If reflowFull AndAlso source.Layout.Sections.Any(Function(section) Not covered.Contains(section.SectionId)) Then
            Dim firstFrame = settingsAt(0)
            sectionSources = Try_Split_Ex_Collect_Sections(rendered, context.Beam, firstFrame, firstFrame.SpaceScale, context.Settings, context.Notes, False).Values
        End If
        For Each section In sectionSources
            If covered.Add(section.SectionId) Then extra.Add(section)
        Next
        If progress IsNot Nothing Then progress("Đang kiểm tra lề và va chạm…", 0, 0)
        Try_Split_Ex_Place_Sections(settingsAt(0), suffix, settingsAt, extra)
        Dim layout = Try_Resplit_Ex_Copy_Layout(source.Layout)
        layout.Parts.RemoveAll(Function(part) part.RegionIndex >= regionIndex)
        layout.Sections.RemoveAll(Function(section) section.RegionIndex >= regionIndex)
        layout.Regions.RemoveRange(regionIndex, layout.Regions.Count - regionIndex)
        layout.Guides = New KCS_DrawingObjectData()
        For Each guide In source.Layout.Guides
            Dim bounds = clsRCB_FloorRenderer.Get_Preview_Bounds(New KCS_DrawingObjectData From {guide})
            If bounds.IsEmpty Then Continue For
            Dim center As New Point(bounds.Left + bounds.Width / 2D, bounds.Top + bounds.Height / 2D)
            Dim belongsToPrefix = source.Layout.Regions.Take(regionIndex).Any(
                Function(region)
                    region.Inflate(CornerSizeOnPaper * source.Settings.Scale, CornerSizeOnPaper * source.Settings.Scale)
                    Return region.Contains(center)
                End Function)
            If belongsToPrefix Then layout.Guides.Add(guide)
        Next
        Dim anchor = source.Layout.Regions(regionIndex)
        Dim firstSettings = settingsAt(0)
        Try_Split_Ex_Append_Beam(firstSettings, New Rect(0, anchor.Bottom, 0, 0), anchor.Left - CDbl(firstSettings.B * firstSettings.Scale) / 2D, suffix, layout)
        Return New SplitBeamLayout With {.BeamId = source.BeamId, .Settings = source.Settings, .PlanningSettings = source.PlanningSettings, .SourceContext = context, .SpaceScales = scales, .Layout = layout}
    End Function

    ''' <summary>Chốt bound của các đoạn cần làm lại, giữ nguyên nguồn trước vùng được đổi.</summary>
    Private Shared Function Try_Resize_Space_Ex_Rebuild_Bounds(source As SplitBeamLayout, regionIndex As Integer, scales As Dictionary(Of Integer, Decimal),
                                                              rendered As cSTR_RCB_RenderResult, settingsAt As Func(Of Integer, SplitSettings),
                                                              allowFullReflow As Boolean, progress As Action(Of String, Integer, Integer)) As SplitBeamLayout
        Dim layout As New SplitResult()
        Dim replacement As New SplitBeamLayout With {
            .BeamId = source.BeamId, .Settings = source.Settings, .PlanningSettings = source.PlanningSettings,
            .SourceContext = source.SourceContext, .SpaceScales = scales, .Layout = layout
        }
        Dim context = source.SourceContext
        Dim anchor = source.Layout.Regions(0)
        If source.Layout.Parts.Count = 1 AndAlso source.Layout.Parts(0).FramedScale > 0 Then
            Dim full As SplitResult = Nothing
            If Try_Place_Framed_Full(context.Beam, settingsAt(0), context.Settings, context.Notes, rendered, full, prepareOnly:=True) Then
                layout.Parts.AddRange(full.Parts)
                Prepare_Bound_Sources(layout, replacement, anchor.Left, anchor.Bottom)
                Return replacement
            End If
            If Not allowFullReflow Then Throw New InvalidOperationException("Dầm nguyên hoặc mặt cắt vượt vùng sử dụng của khung đã chọn.")
        End If
        Dim copied = Try_Resplit_Ex_Copy_Layout(source.Layout)
        layout.Parts.AddRange(copied.Parts.Where(Function(part) part.RegionIndex < regionIndex))
        Dim preceding = layout.Parts.Count
        Dim sourceBounds = clsRCB_FloorRenderer.Get_Preview_Bounds(rendered.PreviewDrawing)
        Dim nextX = sourceBounds.Left
        If regionIndex > 0 Then nextX = source.Layout.Parts(regionIndex).Clip.Left
        Dim endX = sourceBounds.Right
        Dim sections As New Dictionary(Of Integer, SplitSection)()
        Dim msg_error As New List(Of String)()
        While nextX < endX - 0.001
            Dim index = layout.Parts.Count
            If index >= 4096 Then Throw New InvalidOperationException("Số không gian chia lại vượt giới hạn.")
            Dim settings = settingsAt(index - preceding)
            Dim planned As SplitResult = Nothing
            progress?.Invoke($"Đang chuẩn bị lại đoạn {index + 1} của dầm {context.Beam.Name}…", 0, 0)
            If Not Try_Split_Ex_Beam(context.Beam, settings, context.Settings, context.Notes, planned, msg_error, rendered, nextX, index + 1, sectionCache:=sections) Then
                Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
            End If
            Dim part = planned.Parts(0)
            If part.Clip.Right <= nextX + 0.001 Then Throw New InvalidOperationException("Điểm chia không tiến về cuối dầm.")
            layout.Parts.Add(part)
            nextX = part.Clip.Right
        End While
        Dim originalTitle = rendered.PreviewDrawing.OfType(Of cSTR_DrawingText)().First(Function(item) Try_Split_Ex_Is_Title(item))
        For index = preceding To layout.Parts.Count - 1
            Dim part = layout.Parts(index)
            Dim updated = False
            For Each title In part.Annotations.OfType(Of cSTR_DrawingText)().Where(Function(item) item.xdata = "RCB_SPLIT_TITLE")
                Dim caption = originalTitle.text_string
                If layout.Parts.Count > 1 Then caption &= $" (Đoạn {index + 1}/{layout.Parts.Count})"
                If title.text_string = caption Then Continue For
                title.text_string = caption
                updated = True
            Next
            If updated Then part.Bounds = Rect.Union(part.Bounds, Arrange_Beam_Rows_Ex_Measure_Part(part))
        Next
        Prepare_Bound_Sources(layout, replacement, anchor.Left, anchor.Bottom)
        Return replacement
    End Function

    ''' <summary>Quy đổi khung theo tỷ lệ riêng tuyệt đối từ kích thước gốc; không thay tỷ lệ hình học, DIM hoặc model.</summary>
    Private Shared Function Try_Resize_Space_Ex_Get_Settings(source As SplitSettings, scales As Dictionary(Of Integer, Decimal), index As Integer) As SplitSettings
        Dim baseScale = source.SpaceScale
        If baseScale <= 0 Then baseScale = source.Scale
        Dim scale As Decimal = baseScale
        Dim custom As Decimal
        If scales.TryGetValue(index, custom) Then scale = custom
        Dim settings = JSON_Make_Copy(source)
        settings.SpaceScale = baseScale
        settings.B = source.B * scale / baseScale
        settings.H = source.H * scale / baseScale
        Dim msg_error As New List(Of String)()
        If Not Validate(settings, msg_error) Then Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        Return settings
    End Function
End Class
