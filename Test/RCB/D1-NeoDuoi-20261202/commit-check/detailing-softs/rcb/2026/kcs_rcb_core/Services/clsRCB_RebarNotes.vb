Imports System.Collections.Generic
Imports System.Globalization
Imports System.Linq
Imports System.Windows
Imports System.Windows.Media
Imports kcs_common.clsFunc_JSON
Imports kcs_common.clsSYS_VAR
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Dựng chống phình và ghi chú I/M, K/K3 theo phần thân thép chung trên/dưới; giữ nguyên model và hình học thép.</summary>
Friend Class clsRCB_RebarNotes
    ''' <summary>Lượt cứu cụm Type3 cho phép lõi DIM/trục bố trí phần có thể dời sau khi đã đặt lại cụm.</summary>
    Private Shared deferMovableAnnotations As Boolean
    ''' <summary>Cụm đã đặt và thao tác dò lại của lượt dựng hiện tại, chỉ dùng dưới khóa render.</summary>
    Private Shared pendingNoteRepairs As List(Of cSTR_NotePlacement)

    ''' <summary>Giữ cụm đã dựng và bộ dò dành riêng cho cụm trong một lượt bố trí.</summary>
    Private NotInheritable Class cSTR_NotePlacement
        ''' <summary>Các primitive ở vị trí ưu tiên, thuộc danh sách bản vẽ của lượt dựng.</summary>
        Public ReadOnly Group As KCS_DrawingObjectData

        ''' <summary>Thử lại cụm với vật cản hiện tại và trả ứng viên độc lập.</summary>
        Public ReadOnly Search As Func(Of KCS_DrawingObjectData, KCS_DrawingObjectData)

        ''' <summary>Nhóm các cụm phụ thuộc nhau vì dùng chung cách chia khoảng thân của một bộ mảnh thép.</summary>
        Public RelatedPieces As cSTR_NotePlacement

        ''' <summary>Gắn cụm ưu tiên với bộ dò sử dụng cùng mốc và cùng mảnh thép.</summary>
        Public Sub New(group As KCS_DrawingObjectData, search As Func(Of KCS_DrawingObjectData, KCS_DrawingObjectData))
            Me.Group = group
            Me.Search = search
        End Sub
    End Class

    ''' <summary>Lấy chỉ số nhịp theo định danh nghiệp vụ của ghi chú thép dọc, đai, chống phình và cốt treo.</summary>
    Friend Shared Function Get_Note_Span(item As cSTR_DrawingObject) As Integer
        Dim identity = Get_Note_Identity(item.xdata)
        If String.IsNullOrEmpty(identity) Then Return -1
        Dim index As Integer
        If Is_Draggable_Note_Identity(identity) OrElse identity.StartsWith("RCB_MIDDLE_BAR_NOTE_", StringComparison.Ordinal) OrElse identity.StartsWith("RCB_SUBPOINT_HANGER_NOTE_", StringComparison.Ordinal) Then
            index = 4
        ElseIf identity.StartsWith("RCB_STIRRUP_NOTE_", StringComparison.Ordinal) Then
            index = 3
        Else
            Return -1
        End If
        Dim parts = identity.Split("_"c)
        Dim span As Integer
        If parts.Length <= index OrElse Not Integer.TryParse(parts(index), NumberStyles.None, CultureInfo.InvariantCulture, span) Then Return -1
        Return span
    End Function

    ''' <summary>Giữ nguyên chữ, vòng và hướng các cụm ngoài nhịp đổi. Làm mới số hiệu và chân chỉ nếu mảnh thép qua gối đã đổi.</summary>
    Friend Shared Sub Keep_Span_Notes(drawing As KCS_DrawingObjectData, previous As cSTR_RCB_RenderResult, editedSpan As Integer)
        Dim oldGroups = previous.Drawing.Where(Function(item) Get_Note_Span(item) >= 0 AndAlso Get_Note_Span(item) <> editedSpan).
            ToLookup(Function(item) Get_Note_Identity(item.xdata), StringComparer.Ordinal)
        Dim originalBars = previous.RenderedBars.ToLookup(Function(bar) bar.bar_id)
        Dim newTexts = drawing.OfType(Of cSTR_DrawingText)().Where(Function(item) oldGroups.Contains(Get_Note_Identity(item.xdata))).
            ToLookup(Function(item) Get_Note_Identity(item.xdata), StringComparer.Ordinal)
        drawing.RemoveAll(Function(item) oldGroups.Contains(Get_Note_Identity(item.xdata)))
        For Each group In oldGroups
            Dim retained = Copy_Note_Primitives(group)
            If Is_Draggable_Note_Identity(group.Key) Then
                Keep_Span_Notes_Ex_Update_Bar(retained, originalBars)
            Else
                For Each caption In retained.OfType(Of cSTR_DrawingText)()
                    Dim current = newTexts(group.Key).FirstOrDefault(Function(item) item.vAlign = caption.vAlign)
                    If current IsNot Nothing Then caption.text_string = current.text_string
                Next
            End If
            For Each item In retained
                item.id = 0
                drawing.Add(item)
            Next
        Next
    End Sub

    ''' <summary>Đồng bộ số hiệu mảnh dùng chung qua gối; giữ cột X, chữ, vòng và chiều của cụm đã nhận.</summary>
    Private Shared Sub Keep_Span_Notes_Ex_Update_Bar(group As KCS_DrawingObjectData, originalBars As ILookup(Of Integer, cSTR_Beam_Bar_Rendered_Info))
        Dim leader = group.OfType(Of cSTR_DrawingPolyline)().FirstOrDefault()
        Dim markText = group.OfType(Of cSTR_DrawingText)().FirstOrDefault(Function(item) item.vAlign = ENUM_TextVAlign.Middle AndAlso item.indentify_data IsNot Nothing)
        If leader Is Nothing OrElse markText Is Nothing Then Return
        Dim identity = markText.indentify_data
        Dim bar = SYS_ConfigBeam.Design.FirstOrDefault(Function(item) item.id = identity.object_id)
        If bar Is Nothing Then Throw New InvalidOperationException("Không còn thanh nguồn của ghi chú ở nhịp giữ nguyên.")
        Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = bar.id)
        If rendered Is Nothing Then Throw New InvalidOperationException("Không còn hình mảnh thép nguồn của ghi chú ở nhịp giữ nguyên.")
        Dim oldTarget = leader.points.Last()
        Dim pieceIndex = identity.object_part_id - 1
        Dim info As cSTR_BAR_INFO = Nothing
        Dim mark As String = Nothing
        Dim target As cSTR_Point = Nothing
        Dim foundPiece As Integer = -1
        Dim unchanged As Boolean = False
        If pieceIndex >= 0 AndAlso pieceIndex < rendered.Segment_List.Count Then
            Dim piece = rendered.Segment_List(pieceIndex)
            Dim original = originalBars(bar.id).FirstOrDefault()
            If original IsNot Nothing AndAlso pieceIndex < original.Segment_List.Count Then
                Dim previousPoints = original.Segment_List(pieceIndex).RenderPoints.Select(Function(point) Tuple.Create(point.X, point.Y, point.Z))
                unchanged = piece.RenderPoints.Select(Function(point) Tuple.Create(point.X, point.Y, point.Z)).SequenceEqual(previousPoints)
            End If
            If unchanged Then
                info = piece.Info
                mark = piece.Mark
            End If
        End If
        If Not unchanged Then
            If Not Draw_IM_Notes_Ex_Find_Piece(bar.Layer_ID, bar.Loc_ID, oldTarget.X, bar.id, target, info, mark, requiredPieceIndex:=pieceIndex, foundPieceIndex:=foundPiece) AndAlso
               Not Draw_IM_Notes_Ex_Find_Piece(bar.Layer_ID, bar.Loc_ID, oldTarget.X, bar.id, target, info, mark, foundPieceIndex:=foundPiece) Then
                Dim spanIndex = Get_Note_Span(leader)
                Dim left = clsFunc_RCB.Get_Span_Start_X(SYS_ConfigBeam, spanIndex)
                Dim right = left + SYS_ConfigBeam.List_Beam(spanIndex).Length
                Dim closestDistance As Decimal = Decimal.MaxValue
                For index As Integer = 0 To rendered.Segment_List.Count - 1
                    Dim piece = rendered.Segment_List(index)
                    For Each point In piece.RenderPoints
                        If point.X < left OrElse point.X > right Then Continue For
                        Dim distance = Math.Abs(point.X - oldTarget.X)
                        If distance >= closestDistance Then Continue For
                        target = New cSTR_Point(point.X, point.Y, point.Z)
                        closestDistance = distance
                        foundPiece = index
                        info = piece.Info
                        mark = piece.Mark
                    Next
                Next
            End If
            If target Is Nothing OrElse foundPiece < 0 Then Throw New InvalidOperationException("Không còn chân chỉ hợp lệ của ghi chú ở nhịp giữ nguyên.")
            Dim deltaX = target.X - oldTarget.X
            Dim deltaY = target.Y - oldTarget.Y
            leader.points(leader.points.Count - 1) = target
            If leader.points.Count > 3 AndAlso leader.points(leader.points.Count - 2).X = oldTarget.X Then
                leader.points(leader.points.Count - 2).X = target.X
            End If
            For Each stick In group.OfType(Of cSTR_DrawingLine)()
                stick.start_point.X += deltaX
                stick.end_point.X += deltaX
                stick.start_point.Y += deltaY
                stick.end_point.Y += deltaY
            Next
            For Each item In group
                If item.indentify_data IsNot Nothing Then item.indentify_data.object_part_id = foundPiece + 1
            Next
        End If
        If info Is Nothing OrElse String.IsNullOrWhiteSpace(mark) Then Return
        markText.text_string = mark
        For Each caption In group.OfType(Of cSTR_DrawingText)().Where(Function(item) item IsNot markText)
            caption.text_string = kcs_common.clsFunc.Return_Bar_Notes_N_Fi(info.N, info.Fi)
        Next
    End Sub

    ''' <summary>Đặt đủ cụm tại mốc ưu tiên, sau đó kiểm tra và chỉ dò lại cụm còn vướng.</summary>
    Friend Shared Function Draw_Longitudinal_Notes(drawing As KCS_DrawingObjectData, msg_error As List(Of String), editedSpan As Integer?, ByRef repairAfterDimensions As Func(Of Boolean)) As Boolean
        repairAfterDimensions = Nothing
        Dim repairs As New List(Of cSTR_NotePlacement)()
        Dim previousRepairs = pendingNoteRepairs
        pendingNoteRepairs = repairs
        Try
            Using clsRCB_DesignerPerformance.Measure_Step("Render.Notes.KK3")
                If Not Draw_KK3_Notes(drawing, msg_error, editedSpan) Then Return False
            End Using
            Using clsRCB_DesignerPerformance.Measure_Step("Render.Notes.Top")
                If Not Draw_Top_Notes(drawing, msg_error, editedSpan) Then Return False
            End Using
            Using clsRCB_DesignerPerformance.Measure_Step("Render.Notes.Bottom")
                If Not Draw_Bottom_Notes(drawing, msg_error, editedSpan) Then Return False
            End Using
        Finally
            pendingNoteRepairs = previousRepairs
        End Try
        'Type3 một nhịp thử bộ dò chung với DIM trước. Chỉ dò lại từ nguồn nếu lượt đó còn lỗi ghi chú.
        If Not editedSpan.HasValue AndAlso SYS_ConfigBeam.List_Beam.Count = 1 AndAlso SYS_ConfigBeam.List_Beam(0).Type_Beam = ENUM_TYPE_NHANTHEP.Type3 Then
            repairAfterDimensions = Function() Draw_Longitudinal_Notes_Ex_Repair(drawing, repairs, searchAllConflicts:=True)
            Return True
        End If
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Notes.Repair")
            Draw_Longitudinal_Notes_Ex_Repair(drawing, repairs)
        End Using
        Return True
    End Function

    ''' <summary>Kiểm tra nét thật trên bản vẽ đã có đủ cụm. Dò theo thứ tự đã dựng và cập nhật vật cản sau mỗi cụm được nhận.</summary>
    Private Shared Function Draw_Longitudinal_Notes_Ex_Repair(drawing As KCS_DrawingObjectData, repairs As List(Of cSTR_NotePlacement), Optional searchAllConflicts As Boolean = False) As Boolean
        Dim scale = SYS_Config_Settings.DrawScale
        Dim renderer As New clsRCB_PrimitiveClip(scale)
        Dim footprints As New Dictionary(Of cSTR_DrawingObject, Geometry)()
        Dim clip As New Rect(-1000000000000D, -1000000000000D, 2000000000000D, 2000000000000D)
        Dim conflicts As New List(Of cSTR_NotePlacement)()
        Dim provisional As New HashSet(Of cSTR_DrawingObject)()
        Dim scheduled As New HashSet(Of cSTR_NotePlacement)()
        Dim changed As Boolean = False
        For Each repair In repairs
            Dim group = repair.Group
            If Not drawing.Contains(group(0)) Then Continue For
            Dim members As New HashSet(Of cSTR_DrawingObject)(group)
            Dim obstacles As New KCS_DrawingObjectData()
            obstacles.AddRange(drawing.Where(Function(item) Not members.Contains(item)))
            If Clears_Section_Labels(group, obstacles) AndAlso clsRCB_SplitNotes.Try_Extract_Ex_Fits(group, obstacles, clip, renderer, footprints) Then Continue For
            Dim affected = repair
            If searchAllConflicts AndAlso repair.RelatedPieces IsNot Nothing AndAlso repair.RelatedPieces.Group.All(Function(item) drawing.Contains(item)) Then
                affected = repair.RelatedPieces
            End If
            If scheduled.Add(affected) Then
                conflicts.Add(affected)
                provisional.UnionWith(affected.Group)
            End If
        Next
        For Each repair In conflicts
            Dim group = repair.Group
            Dim obstacles As New KCS_DrawingObjectData()
            'Cụm vướng xử lý sau chưa giữ chỗ. Cụm đã đạt ở lượt rà đầu vẫn là vật cản.
            obstacles.AddRange(drawing.Where(Function(item) Not provisional.Contains(item)))
            provisional.ExceptWith(group)
            If Not searchAllConflicts AndAlso Clears_Section_Labels(group, obstacles) AndAlso clsRCB_SplitNotes.Try_Extract_Ex_Fits(group, obstacles, clip, renderer, footprints) Then Continue For
            Dim placed As KCS_DrawingObjectData
            Dim previousDeferral = deferMovableAnnotations
            deferMovableAnnotations = searchAllConflicts
            Try
                placed = repair.Search(obstacles)
            Finally
                deferMovableAnnotations = previousDeferral
            End Try
            If placed Is Nothing Then Continue For
            Dim groupIndex = drawing.IndexOf(group(0))
            For Each item In group
                drawing.Remove(item)
                footprints.Remove(item)
            Next
            drawing.InsertRange(groupIndex, placed)
            changed = True
        Next
        Return changed
    End Function
    ''' <summary>Sửa riêng ghi chú K trên vướng cụm I/M và vòng I dưới vướng trục sau khi DIM và trục đã đặt xong.</summary>
    Friend Shared Function Repair_Type3_Note_Collisions(drawing As KCS_DrawingObjectData, editedSpan As Integer?) As KCS_DrawingObjectData
        If Not SYS_ConfigBeam.List_Beam.Any(Function(span) span.Type_Beam = ENUM_TYPE_NHANTHEP.Type3) Then Return drawing
        Dim scale As Integer = SYS_Config_Settings.DrawScale
        Dim renderer As New clsRCB_PrimitiveClip(scale)
        Dim footprints As New Dictionary(Of cSTR_DrawingObject, Geometry)()
        Dim middleNotes As New KCS_DrawingObjectData()
        middleNotes.AddRange(drawing.Where(
            Function(item)
                Dim identity = Get_Note_Identity(item.xdata)
                Return Not String.IsNullOrEmpty(identity) AndAlso identity.StartsWith("RCB_TOP_IM_NOTE_", StringComparison.Ordinal) AndAlso
                    identity.EndsWith("_M", StringComparison.Ordinal)
            End Function))
        Dim axisLines As New KCS_DrawingObjectData()
        axisLines.AddRange(drawing.OfType(Of cSTR_DrawingLine)().Where(Function(item) clsRCB_AxisLayout.Is_Axis_Object(item)))
        For Each leader In drawing.OfType(Of cSTR_DrawingPolyline)().ToList()
            Dim identity As String = Get_Note_Identity(leader.xdata)
            If String.IsNullOrEmpty(identity) Then Continue For
            Dim isTopK As Boolean = identity.StartsWith("RCB_TOP_KK3_NOTE_", StringComparison.Ordinal) AndAlso identity.EndsWith("_K", StringComparison.Ordinal)
            Dim isBottomI As Boolean = identity.StartsWith("RCB_BOTTOM_IM_NOTE_", StringComparison.Ordinal) AndAlso identity.EndsWith("_I", StringComparison.Ordinal)
            If Not isTopK AndAlso Not isBottomI Then Continue For
            Dim spanIndex As Integer = Get_Note_Span(leader)
            If spanIndex < 0 OrElse spanIndex >= SYS_ConfigBeam.List_Beam.Count OrElse
                (editedSpan.HasValue AndAlso editedSpan.Value <> spanIndex) OrElse
                SYS_ConfigBeam.List_Beam(spanIndex).Type_Beam <> ENUM_TYPE_NHANTHEP.Type3 Then Continue For

            Dim group = Try_Move_Note_Ex_Get_Group(drawing, identity)
            Dim circles = group.OfType(Of cSTR_DrawingCircle)().ToList()
            If circles.Count <> 1 Then Continue For
            Dim checkedNotes As New KCS_DrawingObjectData()
            Dim obstacles As KCS_DrawingObjectData
            Dim direction As Integer = 1
            Dim isLeft As Boolean = False
            If isTopK Then
                checkedNotes.AddRange(group)
                obstacles = middleNotes
            Else
                checkedNotes.Add(circles(0))
                obstacles = axisLines
                Dim span = molRender.List_Region_Beam(spanIndex)
                Dim centerX As Decimal = (span.Min(Function(point) point.X) + span.Max(Function(point) point.X)) / 2D
                isLeft = leader.points(1).X > centerX
                If isLeft Then direction = -1
            End If
            If clsRCB_SplitNotes.Fits_Edited_Note(checkedNotes, obstacles, scale, renderer, footprints) Then Continue For

            Dim moved = Repair_Type3_Note_Collisions_Ex_Find_Placement(drawing, leader, circles(0), identity, direction, isLeft, renderer, footprints)
            If moved IsNot Nothing Then drawing = Replace_Local_Note_Rows(drawing, {moved})
        Next
        Return drawing
    End Function

    Private Shared Function Repair_Type3_Note_Collisions_Ex_Find_Placement(drawing As KCS_DrawingObjectData, leader As cSTR_DrawingPolyline, circle As cSTR_DrawingCircle, identity As String, direction As Integer, isLeft As Boolean, renderer As clsRCB_PrimitiveClip, footprints As Dictionary(Of cSTR_DrawingObject, Geometry)) As KCS_DrawingObjectData
        Dim part = circle.indentify_data
        If part Is Nothing OrElse part.object_part_id < 1 Then Return Nothing
        Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(bar) bar.bar_id = part.object_id)
        If rendered Is Nothing OrElse part.object_part_id > rendered.Segment_List.Count Then Return Nothing
        Dim piece = rendered.Segment_List(part.object_part_id - 1)
        Dim target = leader.points.Last()
        Dim horizontal = Get_Piece_Horizontal_Intervals(piece, endInset:=0D).FirstOrDefault(
            Function(edge) target.X >= edge.X1 - 0.001D AndAlso target.X <= edge.X2 + 0.001D AndAlso Math.Abs(target.Y - edge.Y1) <= 0.001D)
        If horizontal Is Nothing Then Return Nothing
        Dim limit As Decimal = horizontal.X2 - 0.01D
        If direction < 0 Then limit = horizontal.X1 + 0.01D
        Dim distance As Decimal = Math.Max(0D, direction * (limit - target.X))
        Dim scale As Integer = SYS_Config_Settings.DrawScale
        Dim msg_error As New List(Of String)()
        Dim offset As Decimal = 0D
        Dim stepSize As Decimal = 25D
        Dim previousOffset As Decimal = 0D
        Dim best As KCS_DrawingObjectData = Nothing
        Do
            Dim moved As KCS_DrawingObjectData = Nothing
            Dim key As String = Nothing
            Dim x As Decimal = target.X + direction * offset
            Dim fits As Boolean = Try_Place_Note(drawing, identity, x, isLeft, moved, key, msg_error) AndAlso
                clsRCB_SplitNotes.Fits_Edited_Note(moved, drawing, scale, renderer, footprints)
            If fits Then
                best = moved
                If stepSize = 1D OrElse offset = 0D Then Return best
                distance = offset
                offset = previousOffset
                stepSize = 1D
            End If
            If offset >= distance Then Exit Do
            previousOffset = offset
            offset = Math.Min(distance, offset + stepSize)
        Loop
        Return best
    End Function

#Region "01 - Ghi chu chong phinh"
    ''' <summary>
    ''' Dựng ghi chú cho từng hàng chống phình tại trung điểm thân thép để kiểm tra sau khi đã có đủ ghi chú.
    ''' </summary>
    Friend Shared Sub Draw_Middle_Bar_Note(drawing As KCS_DrawingObjectData, spanIndex As Integer, rowIndex As Integer, clearStartX As Decimal, clearEndX As Decimal, barY As Decimal, barMark As String)
        If Not clsRCB_QuickBeamEntry.Requires_Full_Rebar_Notes(SYS_ConfigBeam) AndAlso Not SYS_Config_Settings.Misc.ShowMiddleBarNotes Then
            Return
        End If
        Dim textHeight As Decimal = Get_TextHeight(SYS_Config_Settings.DrawScale)
        Dim jointX As Decimal = (clearStartX + clearEndX) / 2D
        Dim noteY As Decimal = barY + 2D * textHeight
        Dim caption As String = kcs_common.clsFunc.Return_Bar_Notes_N_Fi(2, SYS_Config_Settings.Typical_Mid_Fi)
        Dim identity As String = $"RCB_MIDDLE_BAR_NOTE_{spanIndex}_{rowIndex}"
        Dim target As New cSTR_Point(jointX, barY)
        Dim notePoint As New cSTR_Point(jointX, noteY)
        drawing.AddRange(molRender.Draw_Rebar_Note(barMark, caption, target, notePoint, False, True, identity))
    End Sub
#End Region

#Region "02 - Ghi chu I va M tren va duoi"
    ''' <summary>Gộp I/M phía trên tại phần thân chung, ghi riêng phần chỉ có I hoặc M; giữ nguyên số hiệu và hình học thép.</summary>
    Friend Shared Function Draw_Top_Notes(drawing As KCS_DrawingObjectData, msg_error As List(Of String), Optional editedSpan As Integer? = Nothing) As Boolean
        Return Draw_IM_Notes(drawing, ENUM_Beam_Bar_Layer.TOP, msg_error, editedSpan)
    End Function

    ''' <summary>Gộp I/M phía dưới tại phần thân chung, ghi riêng phần dư và giữ khoảng cách bê tông 100 mm.</summary>
    Friend Shared Function Draw_Bottom_Notes(drawing As KCS_DrawingObjectData, msg_error As List(Of String), Optional editedSpan As Integer? = Nothing) As Boolean
        Return Draw_IM_Notes(drawing, ENUM_Beam_Bar_Layer.BOTTOM, msg_error, editedSpan)
    End Function

    ''' <summary>Dùng cùng thuật toán chia khoảng thân thép của K/K3 để dựng I/M theo từng nhịp; phần chỉ có I hoặc M vẫn giữ ghi chú riêng, không sửa thép/model.</summary>
    Private Shared Function Draw_IM_Notes(drawing As KCS_DrawingObjectData, layer As ENUM_Beam_Bar_Layer, msg_error As List(Of String), editedSpan As Integer?) As Boolean
        msg_error.Clear()
        If Not clsRCB_QuickBeamEntry.Requires_Full_Rebar_Notes(SYS_ConfigBeam) AndAlso Not SYS_Config_Settings.Misc.ShowMiddleBarNotes Then
            Return True
        End If
        Dim notes As New KCS_DrawingObjectData()
        Dim dimensionPreviews As New Dictionary(Of cSTR_DrawingObject, KCS_DrawingObjectData)()
        Dim matchingBars = SYS_ConfigBeam.Design.Where(Function(bar) bar.Layer_ID = layer AndAlso (bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR OrElse bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR))
        Dim bars = matchingBars.OrderBy(Function(bar) bar.id).ToList()
        If bars.Count = 0 Then Return True
        Dim notePrefix As String = "RCB_TOP_IM_NOTE"
        If layer = ENUM_Beam_Bar_Layer.BOTTOM Then notePrefix = "RCB_BOTTOM_IM_NOTE"
        Dim locationsOrder As ENUM_Beam_Bar_Loc() = {ENUM_Beam_Bar_Loc.I_BAR, ENUM_Beam_Bar_Loc.M_BAR}
        Dim supportByBarId As New Dictionary(Of Integer, Integer)()
        If Not editedSpan.HasValue OrElse editedSpan.Value = 0 Then
            If Not Draw_IM_Notes_Ex_Draw_Rising_I(drawing, notes, bars, layer, notePrefix, msg_error, dimensionPreviews) Then Return False
        End If
        For spanIndex As Integer = editedSpan.GetValueOrDefault() To editedSpan.GetValueOrDefault(SYS_ConfigBeam.List_Beam.Count - 1)
            Dim intervalsByBarId As Dictionary(Of Integer, List(Of cSTR_Line)) = Nothing
            If Not Draw_Bar_Notes_Ex_Collect_Intervals(bars, spanIndex, intervalsByBarId, msg_error) Then
                Return False
            End If
            If Not Draw_Bar_Notes_Ex_Draw_Intervals(drawing, notes, bars, intervalsByBarId, supportByBarId, spanIndex, layer, notePrefix, msg_error, dimensionPreviews, locationsOrder) Then
                Return False
            End If
            If layer = ENUM_Beam_Bar_Layer.TOP AndAlso SYS_ConfigBeam.List_Beam(spanIndex).Type_Beam = ENUM_TYPE_NHANTHEP.Type2 Then
                Draw_IM_Notes_Ex_Remove_Paired_I_Duplicates(notes, spanIndex)
            End If
        Next
        If Not SYS_Config_Settings.Misc.ShowRepeatedLongitudinalINotes Then
            Draw_IM_Notes_Ex_Hide_Repeated_I(notes, notePrefix)
        End If
        drawing.AddRange(notes)
        Return True
    End Function

    ''' <summary>Ẩn trọn hàng I riêng khi cùng thanh và mảnh đã có trong cụm I/M của cùng lớp trên mặt đứng.</summary>
    Private Shared Sub Draw_IM_Notes_Ex_Hide_Repeated_I(notes As KCS_DrawingObjectData, notePrefix As String)
        Dim pairedPieces As New HashSet(Of Tuple(Of Integer, Integer))()
        Dim standaloneRows As New Dictionary(Of String, Tuple(Of Integer, Integer))(StringComparer.Ordinal)
        Dim rows = notes.OfType(Of cSTR_DrawingCircle)().Where(Function(item) item.indentify_data IsNot Nothing)
        For Each row In rows
            Dim identity = Get_Note_Identity(row.xdata)
            If String.IsNullOrEmpty(identity) OrElse Not identity.StartsWith(notePrefix & "_", StringComparison.Ordinal) OrElse
               Not identity.EndsWith("_I", StringComparison.Ordinal) Then Continue For
            Dim piece = Tuple.Create(row.indentify_data.object_id, row.indentify_data.object_part_id)
            Dim group = Try_Move_Note_Ex_Get_Group(notes, identity)
            Dim hasMiddle = group.OfType(Of cSTR_DrawingCircle)().Any(
                Function(item) Get_Note_Identity(item.xdata).EndsWith("_M", StringComparison.Ordinal))
            If hasMiddle Then
                pairedPieces.Add(piece)
            Else
                standaloneRows(identity) = piece
            End If
        Next
        Dim repeatedRows = standaloneRows.Where(Function(row) pairedPieces.Contains(row.Value))
        Dim removedIdentities As New HashSet(Of String)(repeatedRows.Select(Function(row) row.Key), StringComparer.Ordinal)
        notes.RemoveAll(Function(item) item.xdata IsNot Nothing AndAlso removedIdentities.Contains(Get_Note_Identity(item.xdata)))
    End Sub

    ''' <summary>Trong nhịp Type2, giữ I riêng ngoài phần thân M cục bộ đã được ghi ở cả hai phía bậc.</summary>
    Private Shared Sub Draw_IM_Notes_Ex_Remove_Paired_I_Duplicates(notes As KCS_DrawingObjectData, spanIndex As Integer)
        Dim rows = notes.OfType(Of cSTR_DrawingCircle)().Where(Function(item) item.indentify_data IsNot Nothing AndAlso Get_Note_Span(item) = spanIndex AndAlso
            Get_Note_Identity(item.xdata).EndsWith("_I", StringComparison.Ordinal)).ToList()
        Dim pairedPieces As New HashSet(Of Tuple(Of Integer, Integer))()
        Dim pairedMiddlePieces As New Dictionary(Of Integer, HashSet(Of Integer))()
        Dim singleRows As New List(Of cSTR_DrawingCircle)()
        For Each row In rows
            Dim group = Try_Move_Note_Ex_Get_Group(notes, Get_Note_Identity(row.xdata))
            Dim middle = group.OfType(Of cSTR_DrawingCircle)().FirstOrDefault(Function(item) Get_Note_Identity(item.xdata).EndsWith("_M", StringComparison.Ordinal))
            If middle IsNot Nothing Then
                pairedPieces.Add(Tuple.Create(row.indentify_data.object_id, row.indentify_data.object_part_id))
                Dim middleId As Integer = middle.indentify_data.object_id
                Dim pieces As HashSet(Of Integer) = Nothing
                If Not pairedMiddlePieces.TryGetValue(middleId, pieces) Then
                    pieces = New HashSet(Of Integer)()
                    pairedMiddlePieces.Add(middleId, pieces)
                End If
                pieces.Add(middle.indentify_data.object_part_id)
            Else
                singleRows.Add(row)
            End If
        Next
        Dim localMiddle = Get_Type2_Local_Middle_Bodies(spanIndex, pairedMiddlePieces.Where(Function(entry) entry.Value.Count >= 2).Select(Function(entry) entry.Key))
        Dim leaders = notes.OfType(Of cSTR_DrawingPolyline)().ToLookup(Function(item) Get_Note_Identity(item.xdata), StringComparer.Ordinal)
        Dim removedRows As New HashSet(Of String)(StringComparer.Ordinal)
        For Each row In singleRows
            If localMiddle.Count > 0 Then
                Dim leader = leaders(Get_Note_Identity(row.xdata)).FirstOrDefault()
                If leader IsNot Nothing Then
                    Dim targetX As Decimal = leader.points.Last().X
                    If localMiddle.All(Function(body) targetX < body.X1 - 0.001D OrElse targetX > body.X2 + 0.001D) Then Continue For
                End If
            End If
            If pairedPieces.Contains(Tuple.Create(row.indentify_data.object_id, row.indentify_data.object_part_id)) Then removedRows.Add(row.xdata)
        Next
        notes.RemoveAll(Function(item) removedRows.Contains(item.xdata))
    End Sub

    ''' <summary>Trả phạm vi thân M trên nằm lọt trong nhịp và được chia qua bậc Type2.</summary>
    Private Shared Function Get_Type2_Local_Middle_Bodies(spanIndex As Integer, barIds As IEnumerable(Of Integer)) As List(Of cSTR_Line)
        Dim region = molRender.List_Region_Beam(spanIndex)
        Dim leftX As Decimal = region.Min(Function(point) point.X)
        Dim rightX As Decimal = region.Max(Function(point) point.X)
        Dim result As New List(Of cSTR_Line)()
        For Each barId In barIds
            Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(bar) bar.bar_id = barId)
            If rendered Is Nothing OrElse Not rendered.Segment_List.Any(Function(piece) piece.StartCutFaceX.HasValue AndAlso Not piece.StartCutSupportIndex.HasValue) Then Continue For
            Dim bodies = Get_Bar_Body_Intervals(barId)
            If bodies.Count > 0 AndAlso bodies.All(Function(body) body.X1 > leftX + 0.001D AndAlso body.X2 < rightX - 0.001D) Then
                result.AddRange(bodies)
            End If
        Next
        Return result
    End Function

    ''' <summary>Đặt ghi chú thép chủ Type3 giật lên trên từng thân thật; thép dưới ghi ở đoạn xiên hoặc thân ngang cao. Mỗi ghi chú dùng số hiệu mảnh thật và bộ đặt chung.</summary>
    Private Shared Function Draw_IM_Notes_Ex_Draw_Rising_I(drawing As KCS_DrawingObjectData, notes As KCS_DrawingObjectData, bars As List(Of cSTR_Beam_Bar_Info), layer As ENUM_Beam_Bar_Layer, notePrefix As String, msg_error As List(Of String), dimensionPreviews As Dictionary(Of cSTR_DrawingObject, KCS_DrawingObjectData)) As Boolean
        Dim stations As List(Of Decimal) = Nothing
        If Not clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(SYS_ConfigBeam, 0, stations) Then Return True
        Dim zones = clsRCB_MiddleBarLayout.Get_Type3_Zones(SYS_ConfigBeam.List_Beam(0), molRender.List_Region_Beam(0))
        If zones.Count <> 2 Then Return True
        Dim firstUpperEnd As Decimal = stations(4)
        If layer = ENUM_Beam_Bar_Layer.TOP Then
            For Each bar In bars
                If bar.Loc_ID <> ENUM_Beam_Bar_Loc.M_BAR Then Continue For
                For Each interval In Get_Bar_Body_Intervals(bar.id)
                    If interval.X1 > stations(1) AndAlso interval.X1 < firstUpperEnd Then firstUpperEnd = interval.X1
                Next
            Next
        End If
        Dim locations As New List(Of ENUM_Beam_Bar_Loc) From {ENUM_Beam_Bar_Loc.I_BAR}
        For Each bar In bars
            If bar.Loc_ID <> ENUM_Beam_Bar_Loc.I_BAR Then Continue For
            Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = bar.id)
            If rendered Is Nothing Then Continue For
            Dim barIds As New List(Of Integer) From {bar.id}
            Dim cover As Decimal = molRender_Support.RCB_Render_Ex_Anchor_Get_Layer_Cover(bar, forDrawing:=True)
            For pieceIndex As Integer = 0 To rendered.Segment_List.Count - 1
                Dim piece = rendered.Segment_List(pieceIndex)
                Dim horizontals = Get_Piece_Horizontal_Intervals(piece)
                Dim pieces As New List(Of Integer) From {pieceIndex}
                If layer = ENUM_Beam_Bar_Layer.TOP Then
                    Dim low = Draw_IM_Notes_Ex_Clip_Rising_Interval(horizontals, stations(0), stations(1), zones(0).TopY - cover)
                    Dim high = Draw_IM_Notes_Ex_Clip_Rising_Interval(horizontals, stations(1), firstUpperEnd, zones(1).TopY - cover)
                    Dim hasLowPair As Boolean = False
                    If low IsNot Nothing Then
                        If Not Draw_IM_Notes_Ex_Draw_Rising_I_Ex_Draw_Low_Pair(drawing, notes, bars, bar, pieceIndex, horizontals, low, stations, zones(0).TopY, notePrefix, msg_error, dimensionPreviews, hasLowPair) Then Return False
                    End If
                    If low IsNot Nothing AndAlso Not hasLowPair Then
                        If Not Draw_Bar_Notes_Ex_Draw_Group(drawing, notes, 0, layer, low.X1, low.X2, locations, barIds, notePrefix, "RISING_LOW", msg_error, pieces, dimensionPreviews:=dimensionPreviews) Then Return False
                    End If
                    If high IsNot Nothing Then
                        If Not Draw_Bar_Notes_Ex_Draw_Group(drawing, notes, 0, layer, high.X1, high.X2, locations, barIds, notePrefix, "RISING_HIGH", msg_error, pieces, dimensionPreviews:=dimensionPreviews) Then Return False
                    End If
                Else
                    Dim high = Draw_IM_Notes_Ex_Clip_Rising_Interval(horizontals, stations(3), stations(4), zones(1).BottomY + cover)
                    If high IsNot Nothing Then
                        Dim highMidpoint As Decimal = (high.X1 + high.X2) / 2D
                        If Not Draw_Bar_Notes_Ex_Draw_Group(drawing, notes, 0, layer, highMidpoint, high.X2, locations, barIds, notePrefix, "RISING_BOTTOM", msg_error, pieces, dimensionPreviews:=dimensionPreviews) Then Return False
                        Continue For
                    End If
                    Dim hasSlope As Boolean
                    If Not Draw_Bar_Notes_Ex_Draw_Rising_Slope(drawing, notes, layer, bar, pieceIndex, stations, notePrefix, msg_error, dimensionPreviews, hasSlope) Then Return False
                End If
            Next
        Next
        Return True
    End Function

    ''' <summary>Ghép hai mảnh I/M ở cao độ thấp khi thân ngang chung đi qua bậc giật, dùng phần thân bên phải bậc làm vùng đặt.</summary>
    Private Shared Function Draw_IM_Notes_Ex_Draw_Rising_I_Ex_Draw_Low_Pair(drawing As KCS_DrawingObjectData, notes As KCS_DrawingObjectData, bars As List(Of cSTR_Beam_Bar_Info), mainBar As cSTR_Beam_Bar_Info, mainPieceIndex As Integer, mainHorizontals As List(Of cSTR_Line), mainLeft As cSTR_Line, stations As List(Of Decimal), lowTopY As Decimal, notePrefix As String, msg_error As List(Of String), dimensionPreviews As Dictionary(Of cSTR_DrawingObject, KCS_DrawingObjectData), ByRef hasPair As Boolean) As Boolean
        Dim stepX = stations(1)
        'Khoảng ngang đã chừa 0,01 mm ở mỗi đầu cạnh, kể cả tại đỉnh chia đúng X bậc.
        Const edgeTolerance As Decimal = 0.011D
        If mainLeft.X2 < stepX - edgeTolerance Then Return True
        Dim mainRight = Draw_IM_Notes_Ex_Clip_Rising_Interval(mainHorizontals, stepX, stations(4), mainLeft.Y1)
        If mainRight Is Nothing OrElse mainRight.X1 > stepX + edgeTolerance Then Return True
        For Each middleBar In bars
            If middleBar.Loc_ID <> ENUM_Beam_Bar_Loc.M_BAR Then Continue For
            Dim middleY = lowTopY - molRender_Support.RCB_Render_Ex_Anchor_Get_Layer_Cover(middleBar, forDrawing:=True)
            Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = middleBar.id)
            If rendered Is Nothing Then Continue For
            For middlePieceIndex As Integer = 0 To rendered.Segment_List.Count - 1
                Dim horizontals = Get_Piece_Horizontal_Intervals(rendered.Segment_List(middlePieceIndex))
                Dim middleLeft = Draw_IM_Notes_Ex_Clip_Rising_Interval(horizontals, stations(0), stepX, middleY)
                If middleLeft Is Nothing OrElse middleLeft.X2 < stepX - edgeTolerance Then Continue For
                Dim middleRight = Draw_IM_Notes_Ex_Clip_Rising_Interval(horizontals, stepX, stations(4), middleY)
                If middleRight Is Nothing OrElse middleRight.X1 > stepX + edgeTolerance Then Continue For
                Dim startX = Math.Max(mainRight.X1, middleRight.X1)
                Dim endX = Math.Min(mainRight.X2, middleRight.X2)
                If endX <= startX + 0.001D Then Continue For
                Dim locations As New List(Of ENUM_Beam_Bar_Loc) From {ENUM_Beam_Bar_Loc.M_BAR, ENUM_Beam_Bar_Loc.I_BAR}
                Dim barIds As New List(Of Integer) From {middleBar.id, mainBar.id}
                Dim pieces As New List(Of Integer) From {middlePieceIndex, mainPieceIndex}
                hasPair = True
                Return Draw_Bar_Notes_Ex_Draw_Group(drawing, notes, 0, ENUM_Beam_Bar_Layer.TOP, startX, endX, locations, barIds, notePrefix, "RISING_LOW_IM", msg_error, pieces, dimensionPreviews:=dimensionPreviews, centerOnHorizontal:=True)
            Next
        Next
        Return True
    End Function

    ''' <summary>Đặt ghi chú I hoặc K riêng trên phần thân xiên thực giao với dốc Type3. Nếu mảnh không có thân xiên trong dốc, caller tiếp tục bố trí theo quy tắc cũ.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Rising_Slope(drawing As KCS_DrawingObjectData, notes As KCS_DrawingObjectData, layer As ENUM_Beam_Bar_Layer, bar As cSTR_Beam_Bar_Info, pieceIndex As Integer, stations As List(Of Decimal), notePrefix As String, msg_error As List(Of String), dimensionPreviews As Dictionary(Of cSTR_DrawingObject, KCS_DrawingObjectData), ByRef hasSlope As Boolean) As Boolean
        hasSlope = False
        Dim rendered = molRender.List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = bar.id)
        Dim points = Get_Piece_Body_Points(rendered.Segment_List(pieceIndex))
        Dim preferredX As Decimal = Draw_Bar_Notes_Ex_Get_Rising_Slope_X(stations, bar.Loc_ID)
        Dim selected As cSTR_Line = Nothing
        Dim nearest As Decimal = Decimal.MaxValue
        For index As Integer = 1 To points.Count - 1
            Dim first = points(index - 1)
            Dim last = points(index)
            If last.X <= first.X + 0.001D OrElse last.Y <= first.Y + 0.001D Then Continue For
            Dim left As Decimal = Math.Max(stations(2), first.X) + 0.01D
            Dim right As Decimal = Math.Min(stations(3), last.X) - 0.01D
            If right <= left Then Continue For
            Dim distance As Decimal = Math.Max(0D, Math.Max(left - preferredX, preferredX - right))
            If distance >= nearest Then Continue For
            selected = New cSTR_Line(left, 0D, right, 0D)
            nearest = distance
        Next
        If selected Is Nothing Then Return True
        hasSlope = True
        Dim locations As New List(Of ENUM_Beam_Bar_Loc) From {bar.Loc_ID}
        Dim barIds As New List(Of Integer) From {bar.id}
        Dim pieces As New List(Of Integer) From {pieceIndex}
        Return Draw_Bar_Notes_Ex_Draw_Group(drawing, notes, 0, layer, selected.X1, selected.X2, locations, barIds, notePrefix, "RISING_SLOPE", msg_error, pieces, dimensionPreviews:=dimensionPreviews)
    End Function

    ''' <summary>Tính mốc chân chỉ theo hình chiếu X của dốc Type3, từ trái sang phải theo mm: I tại một phần ba, K riêng tại hai phần ba.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Get_Rising_Slope_X(stations As List(Of Decimal), location As ENUM_Beam_Bar_Loc) As Decimal
        Dim offset As Decimal = (stations(3) - stations(2)) / 3D
        If location = ENUM_Beam_Bar_Loc.K_BAR Then offset *= 2D
        Return stations(2) + offset
    End Function

    ''' <summary>Cắt khoảng ngang mảnh thép theo biên X của thân và giữ khoảng dài nhất, đơn vị mm mô hình.</summary>
    Private Shared Function Draw_IM_Notes_Ex_Clip_Rising_Interval(intervals As List(Of cSTR_Line), startX As Decimal, endX As Decimal, bodyY As Decimal) As cSTR_Line
        Dim longest As Decimal = 0.001D
        Dim result As cSTR_Line = Nothing
        For Each interval In intervals
            If Math.Abs(interval.Y1 - bodyY) > 0.001D Then Continue For
            Dim left As Decimal = Math.Max(startX, interval.X1)
            Dim right As Decimal = Math.Min(endX, interval.X2)
            If right - left <= longest Then Continue For
            result = New cSTR_Line(left, interval.Y1, right, interval.Y1)
            longest = right - left
        Next
        Return result
    End Function

    ''' <summary>Lấy các khoảng X toàn cục theo mm của thân thép đã dựng dùng chung cho DIM và ghi chú; bỏ mũi M, mảnh ẩn và chỉ ghép khoảng chạm/chồng. Đọc cache render, không sửa model hoặc đường thanh.</summary>
    Friend Shared Function Get_Bar_Body_Intervals(barId As Integer) As List(Of cSTR_Line)
        Dim result As New List(Of cSTR_Line)()
        Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = barId)
        If rendered Is Nothing Then Return result
        Dim intervals As New List(Of cSTR_Line)()
        For Each piece In rendered.Segment_List
            Dim interval = Get_Piece_Body_Interval(piece)
            If interval IsNot Nothing Then intervals.Add(interval)
        Next
        For Each interval In intervals.OrderBy(Function(item) item.X1)
            If result.Count > 0 AndAlso interval.X1 <= result.Last().X2 + 0.001D Then
                result.Last().X2 = Math.Max(result.Last().X2, interval.X2)
            Else
                result.Add(interval)
            End If
        Next
        Return result
    End Function

    ''' <summary>Lấy danh sách riêng các điểm thân mảnh theo mm, bỏ đúng mũi M hiển thị đã được renderer đánh dấu; giữ điểm neo vật lý, không sửa RenderPoints.</summary>
    Friend Shared Function Get_Piece_Body_Points(piece As cSTR_Beam_Bar_Rendered_Segment) As List(Of cSTR_Point)
        If piece.JoinOriginalInfo IsNot Nothing AndAlso piece.Info.N = 0 Then Return New List(Of cSTR_Point)()
        Dim points = piece.RenderPoints.ToList()
        If piece.HasDisplayEndHook AndAlso points.Count > 0 Then points.RemoveAt(points.Count - 1)
        If piece.HasDisplayStartHook AndAlso points.Count > 0 Then points.RemoveAt(0)
        Return points
    End Function

    ''' <summary>Chiếu riêng thân mảnh đã dựng lên trục X toàn cục theo mm, bỏ mũi M hiển thị.</summary>
    Private Shared Function Get_Piece_Body_Interval(piece As cSTR_Beam_Bar_Rendered_Segment) As cSTR_Line
        Dim points = Get_Piece_Body_Points(piece)
        If points.Count < 2 Then Return Nothing
        Return New cSTR_Line(points.Min(Function(point) point.X), 0D, points.Max(Function(point) point.X), 0D)
    End Function

    ''' <summary>Nhận diện thanh gia cường cục bộ qua một gối trong: hai đầu nằm trong hai nhịp kề và không phủ trọn nhịp nào; Thanh phủ trọn nhịp được giữ ở nhánh chạy suốt.</summary>
    Private Shared Function Draw_IM_Notes_Ex_Get_Support_Index(barId As Integer) As Integer
        Dim intervals = Get_Bar_Body_Intervals(barId)
        If intervals.Count = 0 Then Return -1
        Dim bar = SYS_ConfigBeam.Design.FirstOrDefault(Function(item) item.id = barId)
        If bar Is Nothing Then Return -1
        Dim cover As Decimal = molRender_Support.RCB_Render_Ex_Anchor_Get_Layer_Cover(bar, forDrawing:=True)
        For Each region In molRender.List_Region_Beam
            Dim left As Decimal = region.Min(Function(point) point.X)
            Dim right As Decimal = region.Max(Function(point) point.X)
            If intervals.Any(Function(interval) interval.X1 <= left + cover + 0.001D AndAlso interval.X2 >= right - cover - 0.001D) Then Return -1
        Next
        Dim startX As Decimal = intervals.First().X1
        Dim endX As Decimal = intervals.Last().X2
        For supportIndex As Integer = 1 To SYS_ConfigBeam.List_Beam.Count - 1
            Dim supportType = SYS_ConfigBeam.List_Support(supportIndex).type
            If supportType = ENUM_BeamSupportType.NONE OrElse supportType = ENUM_BeamSupportType.FREE Then Continue For
            Dim leftRegion = molRender.List_Region_Beam(supportIndex - 1)
            Dim rightRegion = molRender.List_Region_Beam(supportIndex)
            Dim leftFace As Decimal = leftRegion.Max(Function(point) point.X)
            Dim rightFace As Decimal = rightRegion.Min(Function(point) point.X)
            If startX >= leftRegion.Min(Function(point) point.X) AndAlso startX < leftFace - 0.001D AndAlso endX > rightFace + 0.001D AndAlso endX <= rightRegion.Max(Function(point) point.X) Then
                Dim reachesLeft As Boolean = intervals.Any(Function(interval) interval.X1 < leftFace - 0.001D AndAlso interval.X2 >= leftFace - cover - 0.001D)
                Dim reachesRight As Boolean = intervals.Any(Function(interval) interval.X2 > rightFace + 0.001D AndAlso interval.X1 <= rightFace + cover + 0.001D)
                If reachesLeft AndAlso reachesRight Then Return supportIndex
            End If
        Next
        Return -1
    End Function

    ''' <summary>Lấy điểm trên cạnh thân thép cuối tại X gần mép ngoài tương ứng với lớp trên/dưới, cùng thông tin và số hiệu đúng mảnh; không chọn cạnh đứng hoặc mũi M hiển thị.</summary>
    Private Shared Function Draw_IM_Notes_Ex_Find_Piece(layer As ENUM_Beam_Bar_Layer, location As ENUM_Beam_Bar_Loc, x As Decimal, barId As Integer, ByRef target As cSTR_Point, ByRef info As cSTR_BAR_INFO, ByRef mark As String, Optional ByRef foundBarId As Integer = -1, Optional horizontalOnly As Boolean = False, Optional requiredPieceIndex As Integer = -1, Optional ByRef foundPieceIndex As Integer = -1) As Boolean
        target = Nothing
        For Each bar In SYS_ConfigBeam.Design.OrderBy(Function(item) item.id)
            If bar.Layer_ID <> layer OrElse bar.Loc_ID <> location Then
                Continue For
            End If
            If barId >= 0 AndAlso bar.id <> barId Then
                Continue For
            End If
            Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = bar.id)
            If rendered Is Nothing Then
                Continue For
            End If
            For pieceIndex As Integer = 0 To rendered.Segment_List.Count - 1
                If requiredPieceIndex >= 0 AndAlso pieceIndex <> requiredPieceIndex Then Continue For
                Dim piece = rendered.Segment_List(pieceIndex)
                Dim firstIndex As Integer = 0
                If piece.JoinOriginalInfo IsNot Nothing AndAlso piece.Info.N = 0 Then Continue For
                Dim lastIndex As Integer = piece.RenderPoints.Count - 1
                If piece.HasDisplayStartHook Then firstIndex += 1
                If piece.HasDisplayEndHook Then lastIndex -= 1
                For pointIndex As Integer = firstIndex + 1 To lastIndex
                    Dim first = piece.RenderPoints(pointIndex - 1)
                    Dim last = piece.RenderPoints(pointIndex)
                    If Math.Abs(last.X - first.X) <= 0.001D Then
                        Continue For
                    End If
                    If x < Math.Min(first.X, last.X) - 0.001D OrElse x > Math.Max(first.X, last.X) + 0.001D Then
                        Continue For
                    End If
                    If horizontalOnly AndAlso Math.Abs(last.Y - first.Y) > 0.001D Then Continue For
                    Dim line As New cSTR_Line(first, last)
                    Dim y As Decimal = line.Get_Y_by_X(x)
                    Dim usePoint As Boolean = target Is Nothing
                    If target IsNot Nothing Then
                        If layer = ENUM_Beam_Bar_Layer.TOP Then
                            usePoint = y > target.Y
                        Else
                            usePoint = y < target.Y
                        End If
                    End If
                    If usePoint Then
                        target = New cSTR_Point(x, y)
                        info = piece.Info
                        mark = piece.Mark
                        foundBarId = bar.id
                        foundPieceIndex = pieceIndex
                    End If
                Next
            Next
        Next
        Return target IsNot Nothing AndAlso info IsNot Nothing AndAlso info.N > 0 AndAlso info.Fi > 0 AndAlso Not String.IsNullOrWhiteSpace(mark)
    End Function

    ''' <summary>Chọn khoảng ngang chung của các mảnh thép Type1/Type2/Type3/Type4 theo mm toàn cục; I/M trên Type1 ưu tiên vùng hạ, Type2 ưu tiên giữa khoảng mỗi phía bậc; K/K3 trên ưu tiên phía gối gần khoảng đang ghi, lớp dưới ưu tiên giữa khoảng. Chỉ trả phạm vi đặt chân chỉ, không đổi thép hoặc sinh thêm ghi chú.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Select_Profile_Interval(spanIndex As Integer, layer As ENUM_Beam_Bar_Layer, locations As List(Of ENUM_Beam_Bar_Loc), barIds As List(Of Integer), ByRef startX As Decimal, ByRef endX As Decimal, Optional pieceIndexes As List(Of Integer) = Nothing) As Boolean
        Dim candidates As New List(Of cSTR_Line) From {New cSTR_Line(startX, 0D, endX, 0D)}
        For rowIndex As Integer = 0 To locations.Count - 1
            Dim horizontalIntervals As New List(Of cSTR_Line)()
            For Each bar In SYS_ConfigBeam.Design
                If bar.Layer_ID <> layer OrElse bar.Loc_ID <> locations(rowIndex) Then Continue For
                If barIds(rowIndex) >= 0 AndAlso bar.id <> barIds(rowIndex) Then Continue For
                Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = bar.id)
                If rendered Is Nothing Then Continue For
                For pieceIndex As Integer = 0 To rendered.Segment_List.Count - 1
                    If pieceIndexes IsNot Nothing AndAlso pieceIndexes(rowIndex) >= 0 AndAlso pieceIndex <> pieceIndexes(rowIndex) Then Continue For
                    Dim piece = rendered.Segment_List(pieceIndex)
                    horizontalIntervals.AddRange(Get_Piece_Horizontal_Intervals(piece))
                Next
            Next
            Dim intersections As New List(Of cSTR_Line)()
            For Each candidate In candidates
                For Each interval In horizontalIntervals
                    Dim left As Decimal = Math.Max(candidate.X1, interval.X1)
                    Dim right As Decimal = Math.Min(candidate.X2, interval.X2)
                    If right > left + 0.001D Then intersections.Add(New cSTR_Line(left, 0D, right, 0D))
                Next
            Next
            candidates = intersections
            If candidates.Count = 0 Then Return False
        Next
        Dim preferredX As Decimal = (startX + endX) / 2D
        If layer = ENUM_Beam_Bar_Layer.TOP Then
            Dim spanId As Integer = SYS_ConfigBeam.List_Beam(spanIndex).id
            Dim tops = molRender.List_Segment_Top.Where(Function(segment) segment.region_id = spanId AndAlso segment.EndPoint.X > segment.StartPoint.X AndAlso Math.Abs(segment.EndPoint.Y - segment.StartPoint.Y) <= 0.001D).ToList()
            Dim isMainGroup As Boolean = locations.Contains(ENUM_Beam_Bar_Loc.I_BAR) OrElse locations.Contains(ENUM_Beam_Bar_Loc.M_BAR)
            If isMainGroup AndAlso SYS_ConfigBeam.List_Beam(spanIndex).Type_Beam = ENUM_TYPE_NHANTHEP.Type1 Then
                Dim lowerFace = tops.OrderBy(Function(segment) segment.StartPoint.Y).FirstOrDefault()
                If lowerFace IsNot Nothing Then preferredX = (lowerFace.StartPoint.X + lowerFace.EndPoint.X) / 2D
            ElseIf Not isMainGroup Then
                Dim region = molRender.List_Region_Beam(spanIndex)
                Dim leftFace As Decimal = region.Min(Function(point) point.X)
                Dim rightFace As Decimal = region.Max(Function(point) point.X)
                If preferredX <= (leftFace + rightFace) / 2D Then
                    preferredX = leftFace
                Else
                    preferredX = rightFace
                End If
            End If
        End If
        Dim selected = candidates.OrderBy(Function(interval) Math.Abs((interval.X1 + interval.X2) / 2D - preferredX)).ThenByDescending(Function(interval) interval.X2 - interval.X1).First()
        startX = selected.X1
        endX = selected.X2
        Return True
    End Function

    ''' <summary>Lấy các đoạn ngang XY của thân mảnh thép đã dựng theo mm toàn cục. Ghi chú lùi 0,01 mm khỏi chỗ bẻ, DIM dùng mốc chính xác với độ lùi bằng 0. Bỏ mũi hiển thị và giữ điểm nguồn.</summary>
    Friend Shared Function Get_Piece_Horizontal_Intervals(piece As cSTR_Beam_Bar_Rendered_Segment, Optional endInset As Decimal = 0.01D) As List(Of cSTR_Line)
        Dim intervals As New List(Of cSTR_Line)()
        If piece.JoinOriginalInfo IsNot Nothing AndAlso piece.Info.N = 0 Then Return intervals
        Dim firstIndex As Integer = 0
        Dim lastIndex As Integer = piece.RenderPoints.Count - 1
        If piece.HasDisplayStartHook Then firstIndex += 1
        If piece.HasDisplayEndHook Then lastIndex -= 1
        For pointIndex As Integer = firstIndex + 1 To lastIndex
            Dim first = piece.RenderPoints(pointIndex - 1)
            Dim last = piece.RenderPoints(pointIndex)
            If Math.Abs(last.Y - first.Y) > 0.001D OrElse Math.Abs(last.X - first.X) <= 0.001D Then Continue For
            intervals.Add(New cSTR_Line(Math.Min(first.X, last.X) + endInset, first.Y, Math.Max(first.X, last.X) - endInset, last.Y))
        Next
        Return intervals
    End Function

    ''' <summary>Ghép I/M theo thân mảnh Type2–Type4. I/M Type3 có bậc và I/M trên Type4 ưu tiên đoạn ngang theo bậc và ghi mỗi mảnh một lần trong nhịp.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Physical_Pieces(drawing As KCS_DrawingObjectData, notes As KCS_DrawingObjectData, spanIndex As Integer, layer As ENUM_Beam_Bar_Layer, startX As Decimal, endX As Decimal, locations As List(Of ENUM_Beam_Bar_Loc), barIds As List(Of Integer), notePrefix As String, intervalName As String, msg_error As List(Of String), dimensionPreviews As Dictionary(Of cSTR_DrawingObject, KCS_DrawingObjectData)) As Boolean
        Dim firstPlacement As Integer = 0
        Dim recordCoverage As Boolean = pendingNoteRepairs IsNot Nothing AndAlso SYS_ConfigBeam.List_Beam.Count = 1 AndAlso
            SYS_ConfigBeam.List_Beam(spanIndex).Type_Beam = ENUM_TYPE_NHANTHEP.Type3 AndAlso notePrefix.EndsWith("_IM_NOTE", StringComparison.Ordinal)
        If recordCoverage Then firstPlacement = pendingNoteRepairs.Count
        If Not Draw_Bar_Notes_Ex_Draw_Physical_Pieces_Ex_Draw(drawing, notes, spanIndex, layer, startX, endX, locations, barIds, notePrefix, intervalName, msg_error, dimensionPreviews) Then Return False
        If Not recordCoverage OrElse pendingNoteRepairs.Count = firstPlacement Then Return True

        Dim placements = pendingNoteRepairs.Skip(firstPlacement).ToList()
        Dim related As New KCS_DrawingObjectData()
        related.AddRange(placements.SelectMany(Function(placement) placement.Group))
        Dim originalPieces = Draw_Bar_Notes_Ex_Draw_Physical_Pieces_Ex_Get_Piece_Keys(related)
        Dim retry As Func(Of KCS_DrawingObjectData, KCS_DrawingObjectData) =
            Function(obstacles)
                Dim replacement As New KCS_DrawingObjectData()
                Dim placementErrors As New List(Of String)()
                If Not Draw_Bar_Notes_Ex_Draw_Physical_Pieces_Ex_Draw(obstacles, replacement, spanIndex, layer, startX, endX, locations, barIds, notePrefix, intervalName, placementErrors, dimensionPreviews) Then Return Nothing
                If Not originalPieces.SetEquals(Draw_Bar_Notes_Ex_Draw_Physical_Pieces_Ex_Get_Piece_Keys(replacement)) Then Return Nothing
                Return replacement
            End Function
        Dim coverage As New cSTR_NotePlacement(related, retry)
        For Each placement In placements
            placement.RelatedPieces = coverage
        Next
        Return True
    End Function

    ''' <summary>Đối chiếu độ phủ của các hàng trước và sau khi chọn khoảng thân khác cho cụm I/M.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Physical_Pieces_Ex_Get_Piece_Keys(group As KCS_DrawingObjectData) As HashSet(Of Tuple(Of Decimal, Decimal))
        Return New HashSet(Of Tuple(Of Decimal, Decimal))(group.OfType(Of cSTR_DrawingCircle)().
            Where(Function(item) item.indentify_data IsNot Nothing).
            Select(Function(item) Tuple.Create(CDec(item.indentify_data.object_id), CDec(item.indentify_data.object_part_id))))
    End Function

    ''' <summary>Chọn phạm vi và độ phủ của ghi chú theo giao thân thép thật và thử các khoảng theo thứ tự của profile.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Physical_Pieces_Ex_Draw(drawing As KCS_DrawingObjectData, notes As KCS_DrawingObjectData, spanIndex As Integer, layer As ENUM_Beam_Bar_Layer, startX As Decimal, endX As Decimal, locations As List(Of ENUM_Beam_Bar_Loc), barIds As List(Of Integer), notePrefix As String, intervalName As String, msg_error As List(Of String), dimensionPreviews As Dictionary(Of cSTR_DrawingObject, KCS_DrawingObjectData)) As Boolean
        Dim span = SYS_ConfigBeam.List_Beam(spanIndex)
        Dim beamType = span.Type_Beam
        Dim typeIdentity As String = beamType.ToString().ToUpperInvariant()
        Dim isIM As Boolean = notePrefix.EndsWith("_IM_NOTE", StringComparison.Ordinal)
        Dim preferType2UpperIM As Boolean = beamType = ENUM_TYPE_NHANTHEP.Type2 AndAlso isIM AndAlso layer = ENUM_Beam_Bar_Layer.TOP AndAlso
            molRender.List_Segment_Top.Any(Function(face) face.region_id = span.id AndAlso face.Profile IsNot Nothing AndAlso
                Not face.Profile.IsType1Recess AndAlso Math.Abs(face.StartPoint.X - face.EndPoint.X) <= 0.001D AndAlso
                Math.Abs(face.StartPoint.Y - face.EndPoint.Y) > 0.001D)
        Dim preferType4HorizontalI As Boolean = beamType = ENUM_TYPE_NHANTHEP.Type4 AndAlso isIM AndAlso
            locations.Count = 1 AndAlso locations(0) = ENUM_Beam_Bar_Loc.I_BAR
        Dim preferType4UpperIM As Boolean = beamType = ENUM_TYPE_NHANTHEP.Type4 AndAlso isIM AndAlso
            layer = ENUM_Beam_Bar_Layer.TOP AndAlso locations.Contains(ENUM_Beam_Bar_Loc.I_BAR) AndAlso locations.Contains(ENUM_Beam_Bar_Loc.M_BAR)
        Dim risingStations As List(Of Decimal) = Nothing
        Dim isRisingIM As Boolean = isIM AndAlso clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(SYS_ConfigBeam, spanIndex, risingStations)
        Dim preferType3SteppedIM As Boolean = beamType = ENUM_TYPE_NHANTHEP.Type3 AndAlso isIM AndAlso Not isRisingIM AndAlso
            locations.Contains(ENUM_Beam_Bar_Loc.I_BAR) AndAlso locations.Contains(ENUM_Beam_Bar_Loc.M_BAR)
        If preferType3SteppedIM Then
            Dim spanRegion = molRender.List_Region_Beam(spanIndex)
            preferType3SteppedIM = startX <= spanRegion.Min(Function(point) point.X) + 0.001D AndAlso
                endX >= spanRegion.Max(Function(point) point.X) - 0.001D
        End If
        Dim noteEachPieceOnce As Boolean = preferType4UpperIM OrElse preferType3SteppedIM
        If isIM Then typeIdentity = intervalName & "_" & typeIdentity
        Dim pieceLocations As New List(Of ENUM_Beam_Bar_Loc)()
        Dim pieceBars As New List(Of Integer)()
        Dim pieceIndexes As New List(Of Integer)()
        Dim pieceIntervals As New List(Of List(Of cSTR_Line))()
        Dim piecePreferredSpans As New List(Of Integer)()
        Dim horizontalMembers As New HashSet(Of Integer)()
        Dim trimmedMHooks As New List(Of cSTR_Line)()
        Dim hasNotedPiece As Boolean = False
        Dim boundaries As New SortedSet(Of Decimal) From {startX, endX}
        For rowIndex As Integer = 0 To locations.Count - 1
            For Each bar In SYS_ConfigBeam.Design.OrderBy(Function(item) item.id)
                If bar.Layer_ID <> layer OrElse bar.Loc_ID <> locations(rowIndex) Then Continue For
                If barIds(rowIndex) >= 0 AndAlso bar.id <> barIds(rowIndex) Then Continue For
                Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = bar.id)
                If rendered Is Nothing Then Continue For
                If beamType = ENUM_TYPE_NHANTHEP.Type4 AndAlso Not isIM Then
                    Dim sourceStartX As Decimal
                    Dim sourceEndX As Decimal
                    If Not clsFunc_RCB.Try_Get_Bar_Node_X(SYS_ConfigBeam, bar.SNode, sourceStartX) OrElse Not clsFunc_RCB.Try_Get_Bar_Node_X(SYS_ConfigBeam, bar.ENode, sourceEndX) Then
                        msg_error.Add("Không xác định được phạm vi thanh Type4 " & bar.id.ToString(CultureInfo.InvariantCulture) & ".")
                        Return False
                    End If
                    Dim region = molRender.List_Region_Beam(spanIndex)
                    Dim bodyLeft As Decimal = Math.Max(region.Min(Function(point) point.X), Math.Min(sourceStartX, sourceEndX))
                    Dim bodyRight As Decimal = Math.Min(region.Max(Function(point) point.X), Math.Max(sourceStartX, sourceEndX))
                    If bodyRight > bodyLeft + 0.001D AndAlso bodyRight > startX + 0.001D AndAlso bodyLeft < endX - 0.001D Then
                        Dim hasVisibleBody As Boolean = False
                        Dim hasHorizontalBody As Boolean = False
                        For Each piece In rendered.Segment_List
                            If piece.RenderPoints Is Nothing OrElse piece.RenderPoints.Count < 2 Then Continue For
                            Dim firstX As Decimal = piece.RenderPoints.Min(Function(point) point.X)
                            Dim lastX As Decimal = piece.RenderPoints.Max(Function(point) point.X)
                            If lastX > bodyLeft + 0.001D AndAlso firstX < bodyRight - 0.001D Then hasVisibleBody = True
                            For Each horizontal In Get_Piece_Horizontal_Intervals(piece)
                                If horizontal.X2 > bodyLeft + 0.001D AndAlso horizontal.X1 < bodyRight - 0.001D Then
                                    hasHorizontalBody = True
                                    Exit For
                                End If
                            Next
                            If hasHorizontalBody Then Exit For
                        Next
                        If hasVisibleBody AndAlso Not hasHorizontalBody Then
                            msg_error.Add("Thanh " & bar.id.ToString(CultureInfo.InvariantCulture) & " của Type4 không có đoạn thân ngang trong nhịp " & (spanIndex + 1).ToString(CultureInfo.InvariantCulture) & " để đặt ghi chú; không thể bỏ qua thanh khi ghép nhóm.")
                            Return False
                        End If
                    End If
                End If
                For pieceIndex As Integer = 0 To rendered.Segment_List.Count - 1
                    Dim partId As Integer = pieceIndex + 1
                    If rendered.Segment_List(pieceIndex).JoinOriginalInfo IsNot Nothing AndAlso rendered.Segment_List(pieceIndex).Info.N = 0 Then Continue For
                    If isRisingIM AndAlso notes.Any(Function(item) item.xdata IsNot Nothing AndAlso item.xdata.StartsWith(notePrefix & "_0_RISING_", StringComparison.Ordinal) AndAlso item.indentify_data IsNot Nothing AndAlso item.indentify_data.object_id = bar.id AndAlso item.indentify_data.object_part_id = partId) Then
                        hasNotedPiece = True
                        Continue For
                    End If
                    Dim rowName As String = bar.Loc_ID.ToString().Replace("_BAR", String.Empty)
                    Dim identity As String = $"{notePrefix}_{spanIndex}_{typeIdentity}_BAR_{bar.id}_PIECE_{pieceIndex}_{rowName}"
                    If notes.Any(Function(item) item.xdata = identity) Then
                        hasNotedPiece = True
                        Continue For
                    End If
                    Dim intervals As New List(Of cSTR_Line)()
                    Dim preferredSpan As Integer = spanIndex
                    If isIM Then
                        Dim piece = rendered.Segment_List(pieceIndex)
                        Dim body = piece.RenderPoints.ToList()
                        If piece.HasDisplayEndHook AndAlso body.Count > 0 Then body.RemoveAt(body.Count - 1)
                        If piece.HasDisplayStartHook AndAlso body.Count > 0 Then body.RemoveAt(0)
                        If beamType = ENUM_TYPE_NHANTHEP.Type3 AndAlso layer = ENUM_Beam_Bar_Layer.TOP Then
                            Dim originalPointCount = body.Count
                            Dim trimmedHooks As List(Of cSTR_Line) = Nothing
                            If bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then trimmedHooks = trimmedMHooks
                            Draw_Bar_Notes_Ex_Draw_Physical_Pieces_Ex_Trim_Type3_Hook(body, span.id, molRender_Support.RCB_Render_Ex_Anchor_Get_Layer_Cover(bar, forDrawing:=True), trimmedHooks)
                            If body.Count < originalPointCount AndAlso
                                (body.Count < 2 OrElse body.Max(Function(point) point.X) <= startX + 0.001D OrElse
                                 body.Min(Function(point) point.X) >= endX - 0.001D) Then
                                hasNotedPiece = True
                                Continue For
                            End If
                        End If
                        If body.Count >= 2 Then
                            Dim bodyLeft As Decimal = body.Min(Function(point) point.X)
                            Dim bodyRight As Decimal = body.Max(Function(point) point.X)
                            Dim longestOverlap As Decimal = 0D
                            For candidateSpan As Integer = 0 To molRender.List_Region_Beam.Count - 1
                                Dim region = molRender.List_Region_Beam(candidateSpan)
                                Dim overlap As Decimal = Math.Min(bodyRight, region.Max(Function(point) point.X)) - Math.Max(bodyLeft, region.Min(Function(point) point.X))
                                If overlap > longestOverlap + 0.001D Then
                                    longestOverlap = overlap
                                    preferredSpan = candidateSpan
                                End If
                            Next
                            Dim left As Decimal = Math.Max(startX, body.Min(Function(point) point.X))
                            Dim right As Decimal = Math.Min(endX, body.Max(Function(point) point.X))
                            If right > left + 0.001D Then
                                intervals.Add(New cSTR_Line(left, 0D, right, 0D))
                            End If
                        End If
                    End If
                    Dim faces = molRender.List_Segment_Top
                    Dim cover As Decimal = molRender_Support.RCB_Render_Ex_Anchor_Get_Layer_Cover(bar, forDrawing:=True)
                    If layer = ENUM_Beam_Bar_Layer.BOTTOM Then faces = molRender.List_Segment_Bottom
                    If Not isIM OrElse preferType4HorizontalI OrElse noteEachPieceOnce OrElse preferType2UpperIM Then
                        Dim horizontalIntervals As New List(Of cSTR_Line)()
                        For Each horizontal In Get_Piece_Horizontal_Intervals(rendered.Segment_List(pieceIndex))
                            For Each face In faces
                                If face.region_id <> SYS_ConfigBeam.List_Beam(spanIndex).id OrElse Math.Abs(face.StartPoint.Y - face.EndPoint.Y) > 0.001D Then Continue For
                                Dim bodyY As Decimal = face.StartPoint.Y - cover
                                If layer = ENUM_Beam_Bar_Layer.BOTTOM Then bodyY = face.StartPoint.Y + cover
                                If Math.Abs(horizontal.Y1 - bodyY) > 0.001D Then Continue For
                                Dim left As Decimal = Math.Max(startX, Math.Max(horizontal.X1, Math.Min(face.StartPoint.X, face.EndPoint.X)))
                                Dim right As Decimal = Math.Min(endX, Math.Min(horizontal.X2, Math.Max(face.StartPoint.X, face.EndPoint.X)))
                                If right <= left + 0.001D Then Continue For
                                horizontalIntervals.Add(New cSTR_Line(left, 0D, right, 0D))
                            Next
                        Next
                        If horizontalIntervals.Count > 0 Then
                            intervals = horizontalIntervals
                            If preferType4HorizontalI OrElse preferType2UpperIM Then
                                preferredSpan = spanIndex
                            End If
                            If isIM Then horizontalMembers.Add(pieceBars.Count)
                        End If
                    End If
                    For Each interval In intervals
                        boundaries.Add(interval.X1)
                        boundaries.Add(interval.X2)
                    Next
                    If isRisingIM AndAlso bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR AndAlso preferredSpan <> spanIndex Then
                        hasNotedPiece = True
                        Continue For
                    End If
                    If intervals.Count = 0 Then Continue For
                    If isRisingIM AndAlso bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then preferredSpan = spanIndex
                    pieceLocations.Add(bar.Loc_ID)
                    pieceBars.Add(bar.id)
                    pieceIndexes.Add(pieceIndex)
                    pieceIntervals.Add(intervals)
                    piecePreferredSpans.Add(preferredSpan)
                Next
            Next
        Next
        Dim offFaceMembers As New HashSet(Of Integer)()
        If preferType2UpperIM Then
            Dim barsOnFace As New HashSet(Of Integer)(horizontalMembers.Select(Function(member) pieceBars(member)))
            For member As Integer = 0 To pieceBars.Count - 1
                If barsOnFace.Contains(pieceBars(member)) AndAlso Not horizontalMembers.Contains(member) Then offFaceMembers.Add(member)
            Next
        End If
        Dim stations = boundaries.ToList()
        Dim ranges As New List(Of cSTR_Line)()
        Dim members As New List(Of List(Of Integer))()
        For stationIndex As Integer = 0 To stations.Count - 2
            Dim left As Decimal = stations(stationIndex)
            Dim right As Decimal = stations(stationIndex + 1)
            If right <= left + 0.001D Then Continue For
            Dim midpoint As Decimal = (left + right) / 2D
            Dim included As New List(Of Integer)()
            For pieceIndex As Integer = 0 To pieceIntervals.Count - 1
                If offFaceMembers.Contains(pieceIndex) Then Continue For
                If pieceIntervals(pieceIndex).Any(Function(interval) interval.X1 <= midpoint AndAlso interval.X2 >= midpoint) Then included.Add(pieceIndex)
            Next
            If included.Count = 0 Then Continue For
            If ranges.Count > 0 AndAlso members.Last().SequenceEqual(included) AndAlso Math.Abs(ranges.Last().X2 - left) <= 0.001D Then
                ranges.Last().X2 = right
            Else
                ranges.Add(New cSTR_Line(left, 0D, right, 0D))
                members.Add(included)
            End If
        Next
        Dim rangeIndexes = Enumerable.Range(0, ranges.Count).ToList()
        Dim ordered As List(Of Integer)
        If preferType2UpperIM AndAlso locations.Count = 1 AndAlso locations(0) = ENUM_Beam_Bar_Loc.I_BAR Then
            ordered = rangeIndexes.OrderByDescending(Function(index) ranges(index).X2 - ranges(index).X1).ThenBy(Function(index) ranges(index).X1).ToList()
        ElseIf isIM AndAlso Not preferType4HorizontalI Then
            Dim bodyLengths As New List(Of Decimal)()
            For Each intervals In pieceIntervals
                bodyLengths.Add(intervals.Sum(Function(interval) interval.X2 - interval.X1))
            Next
            Dim constrainedBodyLengths As New Dictionary(Of Integer, Decimal)()
            For Each rangeIndex In rangeIndexes
                Dim shortestBody = members(rangeIndex).Min(Function(member) bodyLengths(member))
                constrainedBodyLengths.Add(rangeIndex, shortestBody)
            Next
            Dim constrainedRanges = rangeIndexes.OrderBy(Function(index) constrainedBodyLengths(index))
            ordered = constrainedRanges.ThenBy(Function(index) ranges(index).X2 - ranges(index).X1).ThenByDescending(Function(index) members(index).Count).ThenBy(Function(index) ranges(index).X1).ToList()
        Else
            ordered = rangeIndexes.OrderByDescending(Function(index) ranges(index).X2 - ranges(index).X1).ThenByDescending(Function(index) members(index).Count).ThenBy(Function(index) ranges(index).X1).ToList()
        End If
        Dim noted As New HashSet(Of Integer)(offFaceMembers)
        Dim notedInSpan As New HashSet(Of Integer)()
        Dim continuingI As New HashSet(Of Integer)()
        If isIM Then
            Dim spanPrefix As String = notePrefix & "_" & spanIndex.ToString(CultureInfo.InvariantCulture) & "_"
            Dim existingGlyphs = notes.Where(Function(item) item.xdata IsNot Nothing AndAlso item.xdata.StartsWith(spanPrefix, StringComparison.Ordinal) AndAlso item.indentify_data IsNot Nothing).ToList()
            For member As Integer = 0 To pieceBars.Count - 1
                If piecePreferredSpans(member) <> spanIndex Then noted.Add(member)
                Dim barId As Integer = pieceBars(member)
                Dim partId As Integer = pieceIndexes(member) + 1
                If existingGlyphs.Any(Function(item) item.indentify_data.object_id = barId AndAlso item.indentify_data.object_part_id = partId) Then
                    noted.Add(member)
                    notedInSpan.Add(member)
                End If
            Next
        End If
        Dim hasPlacedInterval As Boolean = False
        Dim placementErrors As New List(Of String)()
        For Each rangeIndex In ordered
            If isIM AndAlso hasPlacedInterval AndAlso members(rangeIndex).All(Function(member) noted.Contains(member)) Then Continue For
            Dim selectedLocations As New List(Of ENUM_Beam_Bar_Loc)()
            Dim selectedBars As New List(Of Integer)()
            Dim selectedPieces As New List(Of Integer)()
            Dim selectedMembers As New List(Of Integer)()
            Dim membersByCoverage = members(rangeIndex).OrderBy(Function(member) noted.Contains(member)).ThenBy(Function(member) piecePreferredSpans(member) <> spanIndex)
            Dim availableMembers = membersByCoverage.ThenBy(Function(member) pieceIntervals(member).Sum(Function(bodyInterval) bodyInterval.X2 - bodyInterval.X1)).ToList()
            If preferType4UpperIM Then
                availableMembers = availableMembers.OrderByDescending(Function(member) pieceLocations(member)).ToList()
            ElseIf preferType3SteppedIM Then
                Dim range = ranges(rangeIndex)
                Dim faceY = Get_Local_Beam_Face((range.X1 + range.X2) / 2D, layer, spanIndex)
                Dim spanId = SYS_ConfigBeam.List_Beam(spanIndex).id
                Dim topY = molRender.List_Segment_Top.Where(Function(face) face.region_id = spanId).Max(Function(face) face.StartPoint.Y)
                If layer = ENUM_Beam_Bar_Layer.TOP AndAlso Math.Abs(topY - faceY) <= 0.001D Then
                    availableMembers = availableMembers.OrderBy(Function(member) pieceLocations(member)).ToList()
                Else
                    availableMembers = availableMembers.OrderByDescending(Function(member) pieceLocations(member)).ToList()
                End If
            End If
            Dim needsType3MNote As Boolean = preferType3SteppedIM AndAlso members(rangeIndex).Any(
                Function(member) pieceLocations(member) = ENUM_Beam_Bar_Loc.M_BAR AndAlso horizontalMembers.Contains(member) AndAlso Not noted.Contains(member))
            For Each member In availableMembers
                If (Not isIM OrElse noteEachPieceOnce) AndAlso noted.Contains(member) Then
                    Dim canPairContinuingI As Boolean = needsType3MNote AndAlso pieceLocations(member) = ENUM_Beam_Bar_Loc.I_BAR AndAlso
                        horizontalMembers.Contains(member) AndAlso Not notedInSpan.Contains(member)
                    If Not canPairContinuingI Then Continue For
                End If
                If selectedLocations.Contains(pieceLocations(member)) Then Continue For
                selectedMembers.Add(member)
                selectedLocations.Add(pieceLocations(member))
                selectedBars.Add(pieceBars(member))
                selectedPieces.Add(pieceIndexes(member))
            Next
            If selectedLocations.Count = 0 Then Continue For
            Dim interval = ranges(rangeIndex)
            If trimmedMHooks.Count > 0 AndAlso selectedLocations.Count = 2 AndAlso
                selectedLocations.Contains(ENUM_Beam_Bar_Loc.I_BAR) AndAlso selectedLocations.Contains(ENUM_Beam_Bar_Loc.M_BAR) Then
                Dim mMember = selectedMembers(selectedLocations.IndexOf(ENUM_Beam_Bar_Loc.M_BAR))
                Dim mBarId = pieceBars(mMember)
                Dim mPartId = pieceIndexes(mMember) + 1
                Dim hasMNote = notes.OfType(Of cSTR_DrawingCircle)().Any(Function(item) item.indentify_data IsNot Nothing AndAlso
                    item.indentify_data.object_id = mBarId AndAlso item.indentify_data.object_part_id = mPartId)
                If hasMNote Then
                    Dim iMember = selectedMembers(selectedLocations.IndexOf(ENUM_Beam_Bar_Loc.I_BAR))
                    Dim iPiece = molRender.List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = pieceBars(iMember)).Segment_List(pieceIndexes(iMember))
                    Dim iBody = Get_Piece_Body_Points(iPiece)
                    If iBody.Any(Function(point) point.X > endX + 0.001D) Then
                        continuingI.Add(iMember)
                        Continue For
                    End If
                End If
            End If
            If selectedLocations.Count = 1 AndAlso selectedLocations(0) = ENUM_Beam_Bar_Loc.I_BAR AndAlso
                trimmedMHooks.Any(Function(hook) interval.X1 >= hook.X1 - 0.001D AndAlso interval.X2 <= hook.X2 + 0.001D) Then Continue For
            Dim rangeIdentity As String = intervalName
            If isIM Then rangeIdentity &= "_BODY_" & rangeIndex.ToString(CultureInfo.InvariantCulture)
            placementErrors.Clear()
            Dim useHorizontal As Boolean = selectedMembers.All(Function(member) horizontalMembers.Contains(member))
            If Not Draw_Bar_Notes_Ex_Draw_Group(drawing, notes, spanIndex, layer, interval.X1, interval.X2, selectedLocations, selectedBars, notePrefix, rangeIdentity, placementErrors, selectedPieces, dimensionPreviews:=dimensionPreviews, centerOnHorizontal:=useHorizontal, preferType4UpperIM:=preferType4UpperIM, preferType3SteppedIM:=preferType3SteppedIM, allowPresentationOverlap:=False) Then Continue For
            hasPlacedInterval = True
            For Each member In selectedMembers
                noted.Add(member)
                notedInSpan.Add(member)
            Next
        Next
        For member As Integer = 0 To pieceIntervals.Count - 1
            If noted.Contains(member) OrElse continuingI.Contains(member) Then Continue For
            Dim ownLocations As New List(Of ENUM_Beam_Bar_Loc) From {pieceLocations(member)}
            Dim ownBars As New List(Of Integer) From {pieceBars(member)}
            Dim ownPieces As New List(Of Integer) From {pieceIndexes(member)}
            Dim ownIntervals = pieceIntervals(member).OrderByDescending(Function(interval) interval.X2 - interval.X1).ToList()
            For Each allowOverlap In New Boolean() {False, True}
                For Each interval In ownIntervals
                    placementErrors.Clear()
                    If Draw_Bar_Notes_Ex_Draw_Group(drawing, notes, spanIndex, layer, interval.X1, interval.X2, ownLocations, ownBars, notePrefix, intervalName, placementErrors, ownPieces, dimensionPreviews:=dimensionPreviews, centerOnHorizontal:=horizontalMembers.Contains(member), preferType4UpperIM:=preferType4UpperIM, preferType3SteppedIM:=preferType3SteppedIM, allowPresentationOverlap:=allowOverlap) Then
                        noted.Add(member)
                        Exit For
                    End If
                Next
                If noted.Contains(member) Then Exit For
            Next
            If Not noted.Contains(member) Then
                msg_error.AddRange(placementErrors)
                msg_error.Add("Mảnh " & pieceBars(member).ToString(CultureInfo.InvariantCulture) & ":" & pieceIndexes(member).ToString(CultureInfo.InvariantCulture) & " không đặt được trong khoảng thân " & startX.ToString(CultureInfo.InvariantCulture) & "–" & endX.ToString(CultureInfo.InvariantCulture) & " mm.")
                Return False
            End If
        Next
        If pieceIntervals.Count = 0 AndAlso Not hasNotedPiece Then
            msg_error.Add("Không có đoạn thân thép ngang để ghi chú " & beamType.ToString() & " tại nhịp " & (spanIndex + 1).ToString(CultureInfo.InvariantCulture) & ".")
            Return False
        End If
        Return True
    End Function

    ''' <summary>Loại chân ngang của móc đi xuống tại bậc đứng Type3 khỏi phần thân dùng để đặt ghi chú I/M.</summary>
    Private Shared Sub Draw_Bar_Notes_Ex_Draw_Physical_Pieces_Ex_Trim_Type3_Hook(body As List(Of cSTR_Point), spanId As Integer, cover As Decimal, trimmedHooks As List(Of cSTR_Line))
        For Each isStart In {True, False}
            If body.Count < 4 Then Return
            Dim tipIndex As Integer = body.Count - 1
            Dim stepIndex As Integer = -1
            If isStart Then
                tipIndex = 0
                stepIndex = 1
            End If
            Dim tip = body(tipIndex)
            Dim bend = body(tipIndex + stepIndex)
            Dim joint = body(tipIndex + 2 * stepIndex)
            Dim tolerance As Decimal = 0.001D
            If Math.Abs(tip.Y - bend.Y) > tolerance OrElse Math.Abs(bend.X - joint.X) > tolerance OrElse joint.Y <= bend.Y Then Continue For
            Dim faces = molRender.List_Segment_Top.Where(Function(face) face.region_id = spanId AndAlso face.Profile IsNot Nothing)
            For Each face In faces
                If Math.Abs(face.StartPoint.X - face.EndPoint.X) > tolerance Then Continue For
                If Math.Abs(Math.Abs(face.StartPoint.X - joint.X) - cover) > tolerance Then Continue For
                Dim topY = Math.Max(face.StartPoint.Y, face.EndPoint.Y)
                If Math.Abs(joint.Y - (topY - cover)) > tolerance Then Continue For
                If trimmedHooks IsNot Nothing Then
                    trimmedHooks.Add(New cSTR_Line(Math.Min(tip.X, bend.X), tip.Y, Math.Max(tip.X, bend.X), tip.Y))
                End If
                body.RemoveAt(tipIndex)
                Exit For
            Next
        Next
    End Sub

    ''' <summary>Điều phối I/M theo mảnh Type2–Type4 ở cả hai lớp; K/K3 Type3/Type4 theo mảnh và lớp trên Type2 theo bậc bê tông. Chỉ dựng ghi chú, không sửa model hoặc đường thép.</summary>
    Private Shared Function Draw_Bar_Notes(drawing As KCS_DrawingObjectData, notes As KCS_DrawingObjectData, spanIndex As Integer, layer As ENUM_Beam_Bar_Layer, startX As Decimal, endX As Decimal, locations As List(Of ENUM_Beam_Bar_Loc), barIds As List(Of Integer), notePrefix As String, intervalName As String, msg_error As List(Of String), dimensionPreviews As Dictionary(Of cSTR_DrawingObject, KCS_DrawingObjectData)) As Boolean
        Dim span = SYS_ConfigBeam.List_Beam(spanIndex)
        Dim isIM As Boolean = notePrefix.EndsWith("_IM_NOTE", StringComparison.Ordinal)
        If span.Type_Beam = ENUM_TYPE_NHANTHEP.Type3 OrElse span.Type_Beam = ENUM_TYPE_NHANTHEP.Type4 OrElse (isIM AndAlso span.Type_Beam = ENUM_TYPE_NHANTHEP.Type2) Then
            Return Draw_Bar_Notes_Ex_Draw_Physical_Pieces(drawing, notes, spanIndex, layer, startX, endX, locations, barIds, notePrefix, intervalName, msg_error, dimensionPreviews:=dimensionPreviews)
        End If
        If span.Type_Beam <> ENUM_TYPE_NHANTHEP.Type2 OrElse layer <> ENUM_Beam_Bar_Layer.TOP Then
            Return Draw_Bar_Notes_Ex_Draw_Group(drawing, notes, spanIndex, layer, startX, endX, locations, barIds, notePrefix, intervalName, msg_error, dimensionPreviews:=dimensionPreviews)
        End If
        Dim boundaries As New SortedSet(Of Decimal) From {startX, endX}
        For Each segment In molRender.List_Segment_Top
            If segment.region_id <> span.id OrElse segment.Profile Is Nothing Then Continue For
            If Math.Abs(segment.StartPoint.Y - segment.EndPoint.Y) <= 0.001D Then Continue For
            If segment.StartPoint.X > startX AndAlso segment.StartPoint.X < endX Then boundaries.Add(segment.StartPoint.X)
            If segment.EndPoint.X > startX AndAlso segment.EndPoint.X < endX Then boundaries.Add(segment.EndPoint.X)
        Next
        Dim stations = boundaries.ToList()
        Dim notedPieces As New HashSet(Of String)()
        For intervalIndex As Integer = 0 To stations.Count - 2
            Dim left As Decimal = stations(intervalIndex)
            Dim right As Decimal = stations(intervalIndex + 1)
            If right - left <= 0.001D Then Continue For
            Dim selectedLocations As New List(Of ENUM_Beam_Bar_Loc)()
            Dim selectedBarIds As New List(Of Integer)()
            Dim selectedPieces As New List(Of Integer)()
            For rowIndex As Integer = 0 To locations.Count - 1
                Dim target As cSTR_Point = Nothing
                Dim info As cSTR_BAR_INFO = Nothing
                Dim mark As String = Nothing
                Dim foundBar As Integer = -1
                Dim foundPiece As Integer = -1
                If Not Draw_IM_Notes_Ex_Find_Piece(layer, locations(rowIndex), (left + right) / 2D, barIds(rowIndex), target, info, mark, foundBar, True, -1, foundPiece) Then
                    msg_error.Add("Không tìm được đoạn thép ngang Type2 ở phía " & (intervalIndex + 1).ToString(CultureInfo.InvariantCulture) & " của nhịp " & (spanIndex + 1).ToString(CultureInfo.InvariantCulture) & ".")
                    Return False
                End If
                Dim pieceKey As String = foundBar.ToString(CultureInfo.InvariantCulture) & ":" & foundPiece.ToString(CultureInfo.InvariantCulture)
                If Not notedPieces.Add(pieceKey) AndAlso Not notePrefix.EndsWith("_IM_NOTE", StringComparison.Ordinal) Then Continue For
                selectedLocations.Add(locations(rowIndex))
                selectedBarIds.Add(foundBar)
                selectedPieces.Add(foundPiece)
            Next
            If selectedLocations.Count = 0 Then Continue For
            Dim sideName As String = intervalName & "_TYPE2_" & intervalIndex.ToString(CultureInfo.InvariantCulture)
            If Not Draw_Bar_Notes_Ex_Draw_Group(drawing, notes, spanIndex, layer, left, right, selectedLocations, selectedBarIds, notePrefix, sideName, msg_error, selectedPieces, dimensionPreviews:=dimensionPreviews) Then Return False
        Next
        Return True
    End Function

    ''' <summary>Thu khoảng chân chỉ I trên Type2 về thân ngang ngay trước đoạn xiên của mảnh đã chọn, giới hạn trong khoảng của nhịp theo mm toàn cục.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Select_Type2_Approach(barId As Integer, pieceIndex As Integer, ByRef startX As Decimal, ByRef endX As Decimal) As Boolean
        Dim rendered = molRender.List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = barId)
        Dim piece = rendered.Segment_List(pieceIndex)
        Dim firstIndex As Integer = 0
        Dim lastIndex As Integer = piece.RenderPoints.Count - 1
        If piece.HasDisplayStartHook Then firstIndex += 1
        If piece.HasDisplayEndHook Then lastIndex -= 1
        For pointIndex As Integer = firstIndex + 1 To lastIndex - 1
            Dim first = piece.RenderPoints(pointIndex - 1)
            Dim bend = piece.RenderPoints(pointIndex)
            Dim slopeEnd = piece.RenderPoints(pointIndex + 1)
            If Math.Abs(first.Y - bend.Y) > 0.001D OrElse Math.Abs(slopeEnd.Y - bend.Y) <= 0.001D Then Continue For
            If bend.X - first.X <= 0.001D OrElse slopeEnd.X - bend.X <= 0.001D Then Continue For
            Dim left As Decimal = Math.Max(startX, first.X + 0.01D)
            Dim right As Decimal = Math.Min(endX, bend.X - 0.01D)
            If bend.X >= endX OrElse right <= left + 0.001D Then Continue For
            startX = left
            endX = right
            Return True
        Next
        Return False
    End Function

    ''' <summary>Dựng cụm trên đúng thân mảnh, thử mốc theo cặp K/K3 cùng lớp và phía gối trước khi dùng quy tắc vị trí riêng của profile. Né DIM, chữ và ký hiệu mặt cắt.</summary>
    ''' <param name="dimensionPreviews">Primitive native của DIM nguồn không đổi, chỉ dùng trong lượt bố trí I/M hoặc K/K3 hiện tại; không giữ qua lượt render, đổi DIM hoặc môi trường dựng.</param>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Group(drawing As KCS_DrawingObjectData, notes As KCS_DrawingObjectData, spanIndex As Integer, layer As ENUM_Beam_Bar_Layer, startX As Decimal, endX As Decimal, locations As List(Of ENUM_Beam_Bar_Loc), barIds As List(Of Integer), notePrefix As String, intervalName As String, msg_error As List(Of String), Optional pieceIndexes As List(Of Integer) = Nothing, Optional fixedHookTarget As cSTR_Point = Nothing, Optional dimensionPreviews As Dictionary(Of cSTR_DrawingObject, KCS_DrawingObjectData) = Nothing, Optional centerOnHorizontal As Boolean = False, Optional preferType4UpperIM As Boolean = False, Optional preferType3SteppedIM As Boolean = False, Optional allowPresentationOverlap As Boolean = True) As Boolean
        Dim allowedStartX As Decimal = startX
        Dim allowedEndX As Decimal = endX
        Dim isAbove As Boolean = layer = ENUM_Beam_Bar_Layer.TOP
        Dim direction As Decimal = 1D
        Dim layerCaption As String = "phía trên"
        If Not isAbove Then
            direction = -1D
            layerCaption = "phía dưới"
        End If
        Dim beamType = SYS_ConfigBeam.List_Beam(spanIndex).Type_Beam
        Dim usesProfileLayout As Boolean = beamType = ENUM_TYPE_NHANTHEP.Type1 OrElse beamType = ENUM_TYPE_NHANTHEP.Type2 OrElse beamType = ENUM_TYPE_NHANTHEP.Type3 OrElse beamType = ENUM_TYPE_NHANTHEP.Type4
        Dim isIM As Boolean = notePrefix.EndsWith("_IM_NOTE", StringComparison.Ordinal)
        Dim isStandaloneI As Boolean = isIM AndAlso locations.Count = 1 AndAlso locations(0) = ENUM_Beam_Bar_Loc.I_BAR
        Dim useType1Recess As Boolean = False
        If beamType = ENUM_TYPE_NHANTHEP.Type1 AndAlso isAbove AndAlso isStandaloneI AndAlso fixedHookTarget Is Nothing Then
            useType1Recess = Draw_Bar_Notes_Ex_Draw_Group_Ex_Select_Type1_Recess(spanIndex, barIds(0), startX, endX)
            If useType1Recess Then
                allowedStartX = startX
                allowedEndX = endX
            End If
        End If
        Dim isPairedIM As Boolean = isIM AndAlso locations.Count = 2
        Dim type2OutsideLeft As Boolean? = Nothing
        If beamType = ENUM_TYPE_NHANTHEP.Type2 AndAlso Not isAbove AndAlso isPairedIM AndAlso fixedHookTarget Is Nothing Then
            type2OutsideLeft = Draw_Bar_Notes_Ex_Draw_Group_Ex_Select_Type2_Bottom_IM(spanIndex, startX, endX)
            If type2OutsideLeft.HasValue Then
                allowedStartX = startX
                allowedEndX = endX
            End If
        End If
        Dim isRisingLowIM As Boolean = intervalName = "RISING_LOW_IM"
        Dim isPairedKK3 As Boolean = Not isIM AndAlso locations.Count = 2
        Dim isStandaloneK As Boolean = Not isIM AndAlso locations.Count = 1 AndAlso locations(0) = ENUM_Beam_Bar_Loc.K_BAR
        Dim keepType2KAfterDrop As Boolean = False
        If beamType = ENUM_TYPE_NHANTHEP.Type2 AndAlso isAbove AndAlso isStandaloneK AndAlso
            fixedHookTarget Is Nothing AndAlso pieceIndexes IsNot Nothing Then
            Dim rendered = molRender.List_Beam_Rebar_Rendered.First(Function(bar) bar.bar_id = barIds(0))
            Dim piece = rendered.Segment_List(pieceIndexes(0))
            If piece.StartCutFaceX.HasValue AndAlso Not piece.StartCutSupportIndex.HasValue Then
                Dim cutX As Decimal = piece.StartCutFaceX.Value
                Dim spanId As Integer = SYS_ConfigBeam.List_Beam(spanIndex).id
                keepType2KAfterDrop = cutX < endX AndAlso molRender.List_Segment_Top.Any(
                    Function(face) face.region_id = spanId AndAlso face.Profile IsNot Nothing AndAlso
                        face.StartPoint.Y > face.EndPoint.Y AndAlso face.StartPoint.X.KCS_Equals(cutX, 0.001D) AndAlso
                        face.EndPoint.X.KCS_Equals(cutX, 0.001D))
                If keepType2KAfterDrop Then startX = Math.Max(startX, cutX + 0.01D)
            End If
        End If
        Dim deferRisingRow As Boolean = intervalName = "RISING_HIGH" AndAlso Not isAbove AndAlso isPairedKK3
        Dim slopeStations As List(Of Decimal) = Nothing
        Dim isRisingSlope As Boolean = intervalName = "RISING_SLOPE" AndAlso Not isAbove AndAlso
            clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(SYS_ConfigBeam, spanIndex, slopeStations)
        Dim prioritySupport As Integer = -1
        Dim hasReinforcement As Boolean = False
        Dim hasSingleK As Boolean = False
        If Not isRisingLowIM AndAlso Not isRisingSlope AndAlso fixedHookTarget Is Nothing AndAlso (isPairedIM OrElse isStandaloneI OrElse isStandaloneK) Then
            Dim reinforcementSupport = Draw_Bar_Notes_Ex_Draw_Group_Ex_Get_Reinforcement_Support(spanIndex, layer, (startX + endX) / 2D, hasReinforcement, hasSingleK)
            If isPairedIM OrElse (isStandaloneI AndAlso Not hasSingleK) Then prioritySupport = reinforcementSupport
        End If
        Dim useKBodyFraction = isPairedKK3 OrElse (isStandaloneK AndAlso hasSingleK AndAlso Draw_Bar_Notes_Ex_Draw_Group_Ex_Has_IM_Body(spanIndex, layer))
        Dim type1RecessAnchor As Decimal? = Nothing
        If beamType = ENUM_TYPE_NHANTHEP.Type1 AndAlso isAbove AndAlso isPairedIM AndAlso fixedHookTarget Is Nothing AndAlso
            spanIndex = 0 AndAlso SYS_ConfigBeam.List_Beam.Count = 2 AndAlso prioritySupport = 1 AndAlso Not hasSingleK Then
            type1RecessAnchor = Draw_Bar_Notes_Ex_Draw_Group_Ex_Select_Type1_IM_Recess(spanIndex, locations, barIds, pieceIndexes, startX, endX)
            If type1RecessAnchor.HasValue Then
                allowedStartX = startX
                allowedEndX = endX
            End If
        End If
        Dim useBodyFraction As Boolean = Not type2OutsideLeft.HasValue AndAlso Not useType1Recess AndAlso Not isRisingLowIM AndAlso fixedHookTarget Is Nothing AndAlso
            (useKBodyFraction OrElse prioritySupport >= 0 OrElse (isPairedIM AndAlso Not hasReinforcement))
        Dim priorityStartX As Decimal = startX
        Dim priorityEndX As Decimal = endX
        Dim useType2Approach As Boolean = False
        If beamType = ENUM_TYPE_NHANTHEP.Type2 AndAlso isAbove AndAlso isStandaloneI AndAlso fixedHookTarget Is Nothing AndAlso pieceIndexes IsNot Nothing Then
            useType2Approach = Draw_Bar_Notes_Ex_Select_Type2_Approach(barIds(0), pieceIndexes(0), startX, endX)
            If useType2Approach Then
                allowedStartX = startX
                allowedEndX = endX
            End If
        End If
        Dim requireHorizontalBody As Boolean = type1RecessAnchor.HasValue OrElse type2OutsideLeft.HasValue OrElse useType1Recess OrElse useType2Approach OrElse centerOnHorizontal OrElse (usesProfileLayout AndAlso Not isIM AndAlso Not isRisingSlope)
        If requireHorizontalBody AndAlso Not type1RecessAnchor.HasValue AndAlso Not type2OutsideLeft.HasValue AndAlso Not useType1Recess AndAlso Not useType2Approach AndAlso Not centerOnHorizontal AndAlso fixedHookTarget Is Nothing Then
            If Not Draw_Bar_Notes_Ex_Select_Profile_Interval(spanIndex, layer, locations, barIds, startX, endX, pieceIndexes) Then
                msg_error.Add("Không có đoạn thép ngang chung để đặt ghi chú dầm giật cấp tại nhịp " & (spanIndex + 1).ToString(CultureInfo.InvariantCulture) & ".")
                Return False
            End If
        End If
        If keepType2KAfterDrop Then
            allowedStartX = startX
            allowedEndX = endX
        End If
        Dim noteX As Decimal = New cSTR_Line(startX, 0D, endX, 0D).Get_MidPoint().X
        Dim placementPieces = pieceIndexes
        Dim bodyStartX As Decimal
        Dim bodyEndX As Decimal
        If type1RecessAnchor.HasValue Then
            noteX = type1RecessAnchor.Value
        ElseIf isRisingSlope Then
            noteX = Draw_Bar_Notes_Ex_Get_Rising_Slope_X(slopeStations, locations(0))
            noteX = Math.Max(startX, Math.Min(noteX, endX))
        ElseIf useBodyFraction AndAlso Draw_Bar_Notes_Ex_Draw_Group_Ex_Get_Common_Body(spanIndex, layer, locations, barIds, pieceIndexes, priorityStartX, priorityEndX, noteX, useKBodyFraction, bodyStartX, bodyEndX, placementPieces, prioritySupport) Then
            Dim offset As Decimal = (bodyEndX - bodyStartX) / 3D
            If Not useKBodyFraction Then offset *= 2D
            noteX = bodyStartX + offset
            If prioritySupport = spanIndex + 1 Then noteX = bodyEndX - offset
            noteX = Math.Max(startX, Math.Min(noteX, endX))
        ElseIf useType2Approach Then
            noteX = startX + (endX - startX) * 0.75D
        ElseIf centerOnHorizontal AndAlso preferType4UpperIM Then
            noteX = Draw_Bar_Notes_Ex_Draw_Group_Ex_Get_Type4_Upper_X(spanIndex, startX, endX)
        ElseIf centerOnHorizontal AndAlso preferType3SteppedIM Then
            noteX = Draw_Bar_Notes_Ex_Draw_Group_Ex_Get_Type3_X(spanIndex, layer, startX, endX)
        ElseIf centerOnHorizontal AndAlso Not isAbove Then
            noteX = Draw_Bar_Notes_Ex_Draw_Group_Ex_Get_Type4_Bottom_X(spanIndex, noteX, startX, endX)
        ElseIf beamType = ENUM_TYPE_NHANTHEP.Type4 AndAlso Not isAbove AndAlso locations.Count = 2 AndAlso
            notePrefix.EndsWith("_KK3_NOTE", StringComparison.Ordinal) Then
            noteX = Draw_Bar_Notes_Ex_Draw_Group_Ex_Get_Type4_Bottom_KK3_X(spanIndex, noteX, startX, endX)
        ElseIf isStandaloneI AndAlso Not centerOnHorizontal AndAlso Not useType1Recess Then
            noteX = startX + (endX - startX) / 3D
        End If
        Dim targets As New List(Of cSTR_Point)()
        Dim captions As New List(Of String)()
        Dim marks As New List(Of String)()
        Dim noteIdentities As New List(Of cSTR_DrawingObject_IndentifyData)()
        Dim steelStartX As Decimal = Decimal.MinValue
        Dim steelEndX As Decimal = Decimal.MaxValue
        For rowIndex As Integer = 0 To locations.Count - 1
            Dim location = locations(rowIndex)
            Dim target As cSTR_Point = Nothing
            Dim info As cSTR_BAR_INFO = Nothing
            Dim mark As String = Nothing
            Dim barId As Integer = barIds(rowIndex)
            Dim foundBarId As Integer = -1
            Dim foundPieceIndex As Integer = -1
            Dim requiredPiece As Integer = -1
            If placementPieces IsNot Nothing Then requiredPiece = placementPieces(rowIndex)
            If fixedHookTarget IsNot Nothing Then
                Dim rendered = molRender.List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = barId)
                Dim piece = rendered.Segment_List(requiredPiece)
                target = New cSTR_Point(fixedHookTarget.X, fixedHookTarget.Y)
                info = piece.Info
                mark = piece.Mark
                foundBarId = barId
                foundPieceIndex = requiredPiece
                If info Is Nothing OrElse info.N <= 0 OrElse info.Fi <= 0 OrElse String.IsNullOrWhiteSpace(mark) Then
                    msg_error.Add("Thiếu quy cách hoặc số hiệu mảnh thép M tại đầu móc của nhịp " & (spanIndex + 1).ToString(CultureInfo.InvariantCulture) & ".")
                    Return False
                End If
            ElseIf Not Draw_IM_Notes_Ex_Find_Piece(layer, location, noteX, barId, target, info, mark, foundBarId, requireHorizontalBody, requiredPiece, foundPieceIndex) Then
                'Khoảng logic có thể đã bù cover tới mặt gối dù thân mảnh kết thúc trước đó.
                'Khi mốc ưu tiên nằm ngoài thép, tính lại trên giao thân thực bằng cùng lõi chọn khoảng hiện có.
                If beamType = ENUM_TYPE_NHANTHEP.Default AndAlso fixedHookTarget Is Nothing Then
                    Dim physicalStart = startX
                    Dim physicalEnd = endX
                    If Draw_Bar_Notes_Ex_Select_Profile_Interval(spanIndex, layer, locations, barIds, physicalStart, physicalEnd, pieceIndexes) Then
                        If physicalStart > startX + 0.001D OrElse physicalEnd < endX - 0.001D Then
                            Return Draw_Bar_Notes_Ex_Draw_Group(drawing, notes, spanIndex, layer, physicalStart, physicalEnd, locations, barIds, notePrefix, intervalName, msg_error, pieceIndexes, fixedHookTarget, dimensionPreviews)
                        End If
                    End If
                End If
                msg_error.Add("Không tìm được mảnh thép " & location.ToString() & " " & layerCaption & " tại vị trí ưu tiên của ghi chú nhịp " & (spanIndex + 1).ToString(CultureInfo.InvariantCulture) & "; ID thanh " & barId.ToString(CultureInfo.InvariantCulture) & ", X=" & noteX.ToString(CultureInfo.InvariantCulture) & " mm.")
                Return False
            End If
            targets.Add(target)
            captions.Add(kcs_common.clsFunc.Return_Bar_Notes_N_Fi(info.N, info.Fi))
            marks.Add(mark)
            noteIdentities.Add(New cSTR_DrawingObject_IndentifyData With {.object_id = foundBarId, .object_part_id = foundPieceIndex + 1, .object_type = ENUM_ElementType.Slab_Rebar_Top, .order_id = 1000000 + foundBarId})
            Dim physicalInterval As cSTR_Line
            If fixedHookTarget IsNot Nothing Then
                Dim rendered = molRender.List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = foundBarId)
                Dim points = rendered.Segment_List(requiredPiece).RenderPoints
                physicalInterval = New cSTR_Line(points.Min(Function(point) point.X), 0D, points.Max(Function(point) point.X), 0D)
            Else
                physicalInterval = Get_Bar_Body_Intervals(foundBarId).FirstOrDefault(Function(interval) interval.X1 <= target.X + 0.001D AndAlso interval.X2 >= target.X - 0.001D)
                If physicalInterval Is Nothing Then
                    msg_error.Add("Không xác định được phạm vi thân thép cho ghi chú nhịp " & (spanIndex + 1).ToString(CultureInfo.InvariantCulture) & ".")
                    Return False
                End If
                If requiredPiece >= 0 AndAlso (useBodyFraction OrElse beamType = ENUM_TYPE_NHANTHEP.Type3 OrElse beamType = ENUM_TYPE_NHANTHEP.Type4) Then
                    Dim rendered = molRender.List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = foundBarId)
                    Dim piece = rendered.Segment_List(requiredPiece)
                    physicalInterval = Get_Piece_Body_Interval(piece)
                End If
            End If
            steelStartX = Math.Max(steelStartX, physicalInterval.X1)
            steelEndX = Math.Min(steelEndX, physicalInterval.X2)
        Next
        If keepType2KAfterDrop Then
            steelStartX = Math.Max(steelStartX, allowedStartX)
            steelEndX = Math.Min(steelEndX, allowedEndX)
        End If
        Dim height As Decimal = Get_TextHeight(SYS_Config_Settings.DrawScale)
        Dim occupied As New List(Of Rect)()
        Dim occupiedRoutes As New List(Of Rect)()
        Dim sectionObjects As New KCS_DrawingObjectData()
        Dim dimensionBounds As New List(Of Rect)()
        Dim risingStations As List(Of Decimal) = Nothing
        Dim reserveUpperDimensions As Boolean = isIM AndAlso isAbove AndAlso clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(SYS_ConfigBeam, spanIndex, risingStations)
        If pendingNoteRepairs Is Nothing Then
            For Each item In drawing.Concat(notes)
                If deferMovableAnnotations AndAlso clsRCB_AxisLayout.Is_Axis_Object(item) AndAlso (TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle) Then Continue For
                If Not String.IsNullOrEmpty(item.xdata) AndAlso item.xdata.StartsWith("RCB_SECTION_LABEL_", StringComparison.Ordinal) Then
                    If Not deferMovableAnnotations Then sectionObjects.Add(item)
                ElseIf TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle Then
                    Dim bounds = Get_Note_Bounds(item)
                    If Not bounds.IsEmpty Then
                        bounds.Inflate(CDbl(0.2D * height), CDbl(0.2D * height))
                        occupied.Add(bounds)
                    End If
                ElseIf item.xdata IsNot Nothing AndAlso item.xdata.Contains("_NOTE_") AndAlso (TypeOf item Is cSTR_DrawingPolyline OrElse TypeOf item Is cSTR_DrawingLeader) Then
                    occupiedRoutes.AddRange(Draw_IM_Notes_Ex_Get_Bounds(New cSTR_DrawingObject() {item}))
                ElseIf TypeOf item Is cSTR_DrawingLine AndAlso item.xdata IsNot Nothing AndAlso item.xdata.StartsWith("RCB_AXIS_", StringComparison.Ordinal) Then
                    occupiedRoutes.AddRange(Draw_IM_Notes_Ex_Get_Bounds(New cSTR_DrawingObject() {item}))
                ElseIf item.layer = ENUM_DrawingObjectLayer.COLUMN OrElse item.layer = ENUM_DrawingObjectLayer.BEAM OrElse item.layer = ENUM_DrawingObjectLayer.BORDER OrElse item.layer = ENUM_DrawingObjectLayer.CHI Then
                    If Layout_Notes_Ex_Points(item) IsNot Nothing Then occupiedRoutes.AddRange(Draw_IM_Notes_Ex_Get_Bounds(New cSTR_DrawingObject() {item}))
                End If
            Next
            Dim dimensionObjects As New KCS_DrawingObjectData()
            For Each item In drawing
                Dim dimension = TryCast(item, cSTR_DrawingDIM)
                If dimension Is Nothing Then Continue For
                If deferRisingRow AndAlso clsRCB_SplitPresentation.Is_Rising_Reinforcement_Dimension(dimension) Then Continue For
                If deferMovableAnnotations AndAlso Math.Abs(dimension.y1 - dimension.y2) < 0.001D AndAlso Not clsRCB_SplitPresentation.Is_Bottom_Reinforcement_Dimension(dimension) Then
                    If Not reserveUpperDimensions OrElse dimension.xdata <> "RCB_DIM_REINFORCEMENT" Then Continue For
                End If
                dimensionObjects.Add(item)
            Next
            Dim dimensionPreview = clsRCB_DrawingXData.Create_Preview_Drawing_Ex_With_Dimensions(dimensionObjects, dimensionPreviews)
            If isIM OrElse Not usesProfileLayout Then
                dimensionBounds = Draw_IM_Notes_Ex_Get_Bounds(dimensionPreview)
            Else
                sectionObjects.AddRange(dimensionPreview)
            End If
        End If
        Dim faceY As Decimal = Get_Local_Beam_Face(noteX, layer, spanIndex)
        Dim shelfLength As Decimal = 0D
        Dim rowSpacing As Decimal = 2D * molRender.Draw_Rebar_Note_Ex_Get_Mark_Radius(height)
        For rowIndex As Integer = 0 To targets.Count - 1
            Dim requiredLength = molRender.Draw_Rebar_Note_Ex_Get_Shelf_Length(captions(rowIndex), height)
            shelfLength = Math.Max(shelfLength, requiredLength)
            Dim caption As New cSTR_DrawingText With {
                .text_string = captions(rowIndex), .insertPoint = New cSTR_Point(0D, 0D), .height = height,
                .width_factor = SYS_KCS_CONFIG_Text_WidthFactor}
            Dim requiredSpacing = molRender.Draw_Rebar_Note_Ex_Get_Row_Spacing(caption, SYS_Config_Settings.DrawScale)
            rowSpacing = Math.Max(rowSpacing, requiredSpacing)
        Next
        Dim createGroup As Func(Of Boolean, KCS_DrawingObjectData) =
            Function(isLeft As Boolean)
                Dim group As New KCS_DrawingObjectData()
                For rowIndex As Integer = 0 To targets.Count - 1
                    Dim shelfRow As Integer = rowIndex
                    If type2OutsideLeft.HasValue AndAlso locations(rowIndex) = ENUM_Beam_Bar_Loc.I_BAR Then shelfRow = 0
                    If type2OutsideLeft.HasValue AndAlso locations(rowIndex) = ENUM_Beam_Bar_Loc.M_BAR Then shelfRow = 1
                    Dim shelfY As Decimal = faceY + direction * (2D * height + shelfRow * rowSpacing)
                    Dim notePoint As New cSTR_Point(noteX, shelfY)
                    Dim rowName As String = locations(rowIndex).ToString().Replace("_BAR", String.Empty)
                    Dim identity As String = $"{notePrefix}_{spanIndex}_{intervalName}_{rowName}"
                    If intervalName = "I" Then identity = $"{notePrefix}_{spanIndex}_I"
                    If fixedHookTarget Is Nothing AndAlso (beamType = ENUM_TYPE_NHANTHEP.Type3 OrElse beamType = ENUM_TYPE_NHANTHEP.Type4 OrElse isIM) AndAlso pieceIndexes IsNot Nothing Then
                        Dim typeIdentity As String = beamType.ToString().ToUpperInvariant()
                        If notePrefix.EndsWith("_IM_NOTE", StringComparison.Ordinal) Then typeIdentity = intervalName & "_" & typeIdentity
                        identity = $"{notePrefix}_{spanIndex}_{typeIdentity}_BAR_{barIds(rowIndex)}_PIECE_{pieceIndexes(rowIndex)}_{rowName}"
                    End If
                    Dim rowDrawing = molRender.Draw_Rebar_Note(marks(rowIndex), captions(rowIndex), targets(rowIndex), notePoint, isLeft, isAbove, identity, shelfLength)
                    For Each glyph As cSTR_DrawingObject In rowDrawing
                        If TypeOf glyph Is cSTR_DrawingText OrElse TypeOf glyph Is cSTR_DrawingCircle Then
                            glyph.indentify_data = JSON_Make_Copy(noteIdentities(rowIndex))
                        End If
                    Next
                    group.AddRange(rowDrawing)
                Next
                Return group
            End Function
        Dim groups As New List(Of Lazy(Of KCS_DrawingObjectData)) From {
            New Lazy(Of KCS_DrawingObjectData)(Function() createGroup(False)),
            New Lazy(Of KCS_DrawingObjectData)(Function() createGroup(True))}
        Dim type2LocalMiddleSide As Boolean? = Nothing
        If beamType = ENUM_TYPE_NHANTHEP.Type2 AndAlso isAbove AndAlso isStandaloneI Then
            Dim middleIds = SYS_ConfigBeam.Design.Where(Function(bar) bar.Layer_ID = layer AndAlso bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR).Select(Function(bar) bar.id)
            Dim localMiddle = Get_Type2_Local_Middle_Bodies(spanIndex, middleIds)
            If localMiddle.Count > 0 Then
                If endX <= localMiddle.Min(Function(body) body.X1) + 0.001D Then type2LocalMiddleSide = False
                If startX >= localMiddle.Max(Function(body) body.X2) - 0.001D Then type2LocalMiddleSide = True
            End If
        End If
        Dim prefersInward As Boolean = False
        If type2OutsideLeft.HasValue Then
            Dim outward As New Lazy(Of KCS_DrawingObjectData)(Function() createGroup(type2OutsideLeft.Value))
            groups(0) = outward
            groups(1) = outward
        ElseIf type2LocalMiddleSide.HasValue Then
            Dim inward As New Lazy(Of KCS_DrawingObjectData)(Function() createGroup(type2LocalMiddleSide.Value))
            groups(0) = inward
            groups(1) = inward
        Else
            prefersInward = Draw_Bar_Notes_Ex_Draw_Group_Ex_Prefer_Inward(groups, spanIndex)
        End If
        If pendingNoteRepairs IsNot Nothing Then
            Dim preferred = Draw_Bar_Notes_Ex_Create_Candidate(groups(0).Value, layer, 0D, fixedHookTarget IsNot Nothing)
            If preferred Is Nothing OrElse Not Draw_IM_Notes_Ex_Point_Within_Steel(preferred, 0D, steelStartX, steelEndX) Then
                msg_error.Add("Không đặt được chân ghi chú tại mốc ưu tiên của nhịp " & (spanIndex + 1).ToString(CultureInfo.InvariantCulture) & ".")
                Return False
            End If
            Dim saved As KCS_DrawingObjectData = Nothing
            If Try_Move_Note_Ex_Get_Saved(groups(0).Value, Get_Note_Identity(groups(0).Value(0).xdata), saved) Then
                If Not (isIM OrElse isRisingSlope OrElse keepType2KAfterDrop) OrElse Draw_IM_Notes_Ex_Point_Within_Steel(saved, 0D, allowedStartX, allowedEndX) Then
                    preferred = saved
                End If
            End If
            notes.AddRange(preferred)
            Dim repair As Func(Of KCS_DrawingObjectData, KCS_DrawingObjectData) =
                Function(obstaclesForRepair)
                    Dim replacement As New KCS_DrawingObjectData()
                    Dim placementErrors As New List(Of String)()
                    If Draw_Bar_Notes_Ex_Draw_Group(obstaclesForRepair, replacement, spanIndex, layer, startX, endX, locations, barIds, notePrefix, intervalName, placementErrors, pieceIndexes, fixedHookTarget, dimensionPreviews, centerOnHorizontal, preferType4UpperIM, preferType3SteppedIM, allowPresentationOverlap:=False) Then
                        Return replacement
                    End If
                    Return Nothing
                End Function
            pendingNoteRepairs.Add(New cSTR_NotePlacement(preferred, repair))
            Return True
        End If
        Dim sectionBounds = Draw_IM_Notes_Ex_Get_Bounds(sectionObjects)
        Dim manual As KCS_DrawingObjectData = Nothing
        If Try_Move_Note_Ex_Get_Saved(groups(0).Value, Get_Note_Identity(groups(0).Value(0).xdata), manual) Then
            Dim manualWithinInterval As Boolean = True
            If isIM OrElse isRisingSlope OrElse keepType2KAfterDrop Then manualWithinInterval = Draw_IM_Notes_Ex_Point_Within_Steel(manual, 0D, allowedStartX, allowedEndX)
            Dim manualBounds = Draw_IM_Notes_Ex_Get_Bounds(manual)
            Dim manualGlyphs = manual.Where(Function(item) TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle)
            Dim manualOverlap = Draw_IM_Notes_Ex_Get_Overlap(Draw_IM_Notes_Ex_Get_Bounds(manual, fixedHookTarget Is Nothing), sectionBounds, 0D)
            manualOverlap += Draw_IM_Notes_Ex_Get_Overlap(manualBounds, dimensionBounds, 0D)
            manualOverlap += Draw_IM_Notes_Ex_Get_Overlap(manualBounds, occupied, 0D)
            manualOverlap += Draw_IM_Notes_Ex_Get_Overlap(Draw_IM_Notes_Ex_Get_Bounds(manualGlyphs), occupiedRoutes, 0D)
            If manualWithinInterval AndAlso manualOverlap = 0D AndAlso Not deferMovableAnnotations Then
                notes.AddRange(manual)
                Return True
            End If
        End If
        Dim canMove As Func(Of Decimal, Boolean) = Function(offsetX) Draw_IM_Notes_Ex_Can_Move_Group(layer, locations, barIds, targets, captions, marks, offsetX, requireHorizontalBody, placementPieces, isIM OrElse isRisingSlope)
        Dim geometryObstacles As New KCS_DrawingObjectData()
        geometryObstacles.AddRange(drawing.Concat(notes).Where(
            Function(item)
                Dim dimension = TryCast(item, cSTR_DrawingDIM)
                If dimension IsNot Nothing AndAlso Math.Abs(dimension.y1 - dimension.y2) < 0.001D AndAlso Not clsRCB_SplitPresentation.Is_Bottom_Reinforcement_Dimension(dimension) Then
                    Dim reserveRisingRow As Boolean = Not deferMovableAnnotations AndAlso Not deferRisingRow AndAlso
                        clsRCB_SplitPresentation.Is_Rising_Reinforcement_Dimension(dimension)
                    Dim reserveTopRow As Boolean = reserveUpperDimensions AndAlso dimension.xdata = "RCB_DIM_REINFORCEMENT"
                    If Not reserveRisingRow AndAlso Not reserveTopRow Then Return False
                End If
                If clsRCB_AxisLayout.Is_Axis_Object(item) AndAlso (TypeOf item Is cSTR_DrawingCircle OrElse TypeOf item Is cSTR_DrawingText) Then Return False
                Dim identity = Get_Note_Identity(item.xdata)
                Return String.IsNullOrEmpty(identity) OrElse Not identity.StartsWith("RCB_SECTION_LABEL_", StringComparison.Ordinal)
            End Function))
        Dim geometryRenderer As New Lazy(Of clsRCB_PrimitiveClip)(Function() New clsRCB_PrimitiveClip(SYS_Config_Settings.DrawScale))
        Dim geometryFootprints As New Dictionary(Of cSTR_DrawingObject, System.Windows.Media.Geometry)()
        Dim candidateFailure As String = Nothing
        Dim acceptsCandidate As Func(Of KCS_DrawingObjectData, Boolean) =
            Function(candidate)
                If isRisingLowIM AndAlso Is_Note_Left_Side(candidate) Then Return False
                If intervalName = "RISING_LOW" Then
                    Dim stepClearance As Decimal = Get_DimSpace(Math.Max(1, SYS_Config_Settings.DrawScale))
                    For Each glyph In candidate
                        If Not TypeOf glyph Is cSTR_DrawingText AndAlso Not TypeOf glyph Is cSTR_DrawingCircle Then Continue For
                        Dim bounds = Get_Note_Bounds(glyph)
                        If Not bounds.IsEmpty AndAlso bounds.Right > allowedEndX - stepClearance Then Return False
                    Next
                End If
                Dim geometryClip As New Rect(-1000000000000D, -1000000000000D, 2000000000000D, 2000000000000D)
                Return clsRCB_SplitNotes.Try_Extract_Ex_Fits(candidate, geometryObstacles, geometryClip, geometryRenderer.Value, geometryFootprints, candidateFailure)
            End Function
        Dim minimumShift As Decimal = startX - noteX
        Dim maximumShift As Decimal = endX - noteX
        If fixedHookTarget IsNot Nothing Then
            minimumShift = steelStartX - noteX
            maximumShift = steelEndX - noteX
            canMove = Function(offsetX) True
        End If
        Dim fixedCheck As Func(Of KCS_DrawingObjectData, Boolean) = Nothing
        If type1RecessAnchor.HasValue OrElse type2OutsideLeft.HasValue OrElse prefersInward OrElse isStandaloneI OrElse deferMovableAnnotations OrElse intervalName = "RISING_LOW" OrElse isRisingLowIM Then fixedCheck = acceptsCandidate
        If isRisingSlope Then
            Dim slopePlacement = Draw_Bar_Notes_Ex_Draw_Group_Ex_Place_Rising_Slope(groups, drawing, notes, geometryObstacles, layer, geometryRenderer.Value, geometryFootprints)
            If slopePlacement IsNot Nothing Then
                notes.AddRange(slopePlacement)
                Return True
            End If
        End If
        Dim placed = Draw_IM_Notes_Ex_Place_Group(groups, occupied, sectionBounds, minimumShift, maximumShift, steelStartX, steelEndX, canMove, layer, fixedHookTarget IsNot Nothing, dimensionBounds, occupiedRoutes, fixedCheck, isRisingSlope, nearestFirst:=type1RecessAnchor.HasValue)
        If placed Is Nothing AndAlso fixedHookTarget Is Nothing Then
            Dim region = molRender.List_Region_Beam(spanIndex)
            Dim searchStartX As Decimal = Math.Max(steelStartX, region.Min(Function(point) point.X))
            Dim searchEndX As Decimal = Math.Min(steelEndX, region.Max(Function(point) point.X))
            If isIM OrElse isRisingSlope Then
                searchStartX = Math.Max(searchStartX, allowedStartX)
                searchEndX = Math.Min(searchEndX, allowedEndX)
            End If
            placed = Draw_IM_Notes_Ex_Place_Group(groups, occupied, sectionBounds, searchStartX - noteX, searchEndX - noteX, steelStartX, steelEndX, canMove, layer, dimensionBounds:=dimensionBounds, occupiedRoutes:=occupiedRoutes, acceptsCandidate:=fixedCheck, followBodySlope:=isRisingSlope)
        End If
        If placed IsNot Nothing Then
            notes.AddRange(placed)
            Return True
        End If
        If sectionBounds.Count > 0 OrElse deferMovableAnnotations Then
            Dim movableSections As New List(Of Rect)()
            placed = Draw_IM_Notes_Ex_Place_Group(groups, occupied, movableSections, minimumShift, maximumShift, steelStartX, steelEndX, canMove, layer, dimensionBounds:=dimensionBounds, occupiedRoutes:=occupiedRoutes, acceptsCandidate:=acceptsCandidate, followBodySlope:=isRisingSlope, nearestFirst:=type1RecessAnchor.HasValue)
            If placed IsNot Nothing Then
                notes.AddRange(placed)
                Return True
            End If
        End If
        'Thử lại trên đúng thân thép và giữ khoảng hở bê tông, cho phép giao với phần trình bày khác.
        If allowPresentationOverlap AndAlso Not isRisingLowIM Then
            placed = Draw_IM_Notes_Ex_Place_Group(groups, New List(Of Rect)(), New List(Of Rect)(), minimumShift, maximumShift, steelStartX, steelEndX, canMove, layer, fixedHookTarget IsNot Nothing, followBodySlope:=isRisingSlope)
            If placed IsNot Nothing Then
                notes.AddRange(placed)
                Return True
            End If
        End If
        Dim groupName As String = String.Join("/", locations.Select(Function(location) location.ToString().Replace("_BAR", String.Empty)))
        msg_error.Add("Không đặt được chân ghi chú " & groupName & " " & layerCaption & " trong phạm vi mảnh thép của nhịp " & (spanIndex + 1).ToString(CultureInfo.InvariantCulture) & ".")
        If Not String.IsNullOrEmpty(candidateFailure) Then msg_error.Add(candidateFailure)
        Return False
    End Function

    ''' <summary>Giới hạn cụm I/M dưới ở phía ngoài vùng K3 qua gối giữa của dầm hai nhịp Type2.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Group_Ex_Select_Type2_Bottom_IM(spanIndex As Integer, ByRef startX As Decimal, ByRef endX As Decimal) As Boolean?
        If SYS_ConfigBeam.List_Beam.Count <> 2 OrElse
            SYS_ConfigBeam.List_Beam.Any(Function(span) span.Type_Beam <> ENUM_TYPE_NHANTHEP.Type2) Then Return Nothing

        Dim supportX As Decimal = clsFunc_RCB.Get_Span_Start_X(SYS_ConfigBeam, 1)
        Dim lowerK3 = SYS_ConfigBeam.Design.Where(Function(bar) bar.Layer_ID = ENUM_Beam_Bar_Layer.BOTTOM AndAlso bar.Loc_ID = ENUM_Beam_Bar_Loc.K3_BAR)
        Dim crossing = lowerK3.SelectMany(Function(bar) Get_Bar_Body_Intervals(bar.id)).
            Where(Function(body) body.X1 < supportX AndAlso body.X2 > supportX).ToList()
        If crossing.Count = 0 Then Return Nothing

        If spanIndex = 0 Then
            Dim outsideEnd As Decimal = Math.Min(endX, crossing.Min(Function(body) body.X1) - 0.001D)
            If outsideEnd <= startX + 0.001D Then Return Nothing
            endX = outsideEnd
            Return True
        End If
        Dim outsideStart As Decimal = Math.Max(startX, crossing.Max(Function(body) body.X2) + 0.001D)
        If endX <= outsideStart + 0.001D Then Return Nothing
        startX = outsideStart
        Return False
    End Function

    ''' <summary>Lấy mốc hai phần ba từ trái trong vùng nhấn và giới hạn dò vào đoạn ngang chung của I/M.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Group_Ex_Select_Type1_IM_Recess(spanIndex As Integer, locations As List(Of ENUM_Beam_Bar_Loc), barIds As List(Of Integer), pieceIndexes As List(Of Integer), ByRef startX As Decimal, ByRef endX As Decimal) As Decimal?
        Dim spanId As Integer = SYS_ConfigBeam.List_Beam(spanIndex).id
        Dim transitions = molRender.List_Segment_Top.Where(Function(face) face.region_id = spanId AndAlso face.Profile IsNot Nothing AndAlso
            face.Profile.IsType1Recess AndAlso face.Profile.Top < 0D).ToList()
        For Each entry In transitions
            If entry.EndPoint.Y >= entry.StartPoint.Y Then Continue For
            Dim exitFace = transitions.FirstOrDefault(Function(face) face.Profile Is entry.Profile AndAlso face.EndPoint.Y > face.StartPoint.Y)
            If exitFace Is Nothing Then Continue For
            Dim leftX As Decimal = Math.Max(startX, entry.EndPoint.X)
            Dim rightX As Decimal = Math.Min(endX, exitFace.StartPoint.X)
            If rightX <= leftX + 0.001D Then Continue For
            If Not Draw_Bar_Notes_Ex_Select_Profile_Interval(spanIndex, ENUM_Beam_Bar_Layer.TOP, locations, barIds, leftX, rightX, pieceIndexes) Then Continue For
            Dim preferredX As Decimal = entry.EndPoint.X + (exitFace.StartPoint.X - entry.EndPoint.X) * 2D / 3D
            startX = leftX
            endX = rightX
            Return Math.Max(leftX, Math.Min(rightX, preferredX))
        Next
        Return Nothing
    End Function

    ''' <summary>Chọn đoạn ngang dài nhất trong vùng hạ Type1 chỉ có I trên, theo thân thép thực.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Group_Ex_Select_Type1_Recess(spanIndex As Integer, barId As Integer, ByRef startX As Decimal, ByRef endX As Decimal) As Boolean
        Dim source = SYS_ConfigBeam.Design.First(Function(bar) bar.id = barId)
        Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(bar) bar.bar_id = barId)
        If rendered Is Nothing Then Return False
        Dim rangeStart As Decimal = startX
        Dim rangeEnd As Decimal = endX
        Dim reinforcement = SYS_ConfigBeam.Design.Where(Function(bar) bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP AndAlso bar.Loc_ID <> ENUM_Beam_Bar_Loc.I_BAR)
        Dim reinforcementBodies = reinforcement.SelectMany(Function(bar) Get_Bar_Body_Intervals(bar.id))
        Dim blocked = reinforcementBodies.Where(Function(body) body.X1 < rangeEnd AndAlso body.X2 > rangeStart).OrderBy(Function(body) body.X1).ToList()
        Dim available As New List(Of cSTR_Line)()
        Dim nextStart As Decimal = rangeStart
        For Each body In blocked
            If body.X1 > nextStart + 0.001D Then available.Add(New cSTR_Line(nextStart, 0D, body.X1 - 0.001D, 0D))
            nextStart = Math.Max(nextStart, body.X2 + 0.001D)
        Next
        If rangeEnd > nextStart + 0.001D Then available.Add(New cSTR_Line(nextStart, 0D, rangeEnd, 0D))
        If available.Count = 0 Then Return False

        Dim cover As Decimal = molRender_Support.RCB_Render_Ex_Anchor_Get_Layer_Cover(source, forDrawing:=True)
        Dim spanId As Integer = SYS_ConfigBeam.List_Beam(spanIndex).id
        Dim transitions = molRender.List_Segment_Top.Where(Function(face) face.region_id = spanId AndAlso face.Profile IsNot Nothing AndAlso face.Profile.IsType1Recess AndAlso face.Profile.Top < 0D)
        Dim bestLength As Decimal = 0D
        Dim bestStart As Decimal = startX
        Dim bestEnd As Decimal = endX
        For Each transition In transitions
            If transition.EndPoint.Y >= transition.StartPoint.Y Then Continue For
            Dim exitTransition = transitions.FirstOrDefault(Function(face) face.Profile Is transition.Profile AndAlso face.EndPoint.Y > face.StartPoint.Y)
            If exitTransition Is Nothing Then Continue For
            Dim steelY As Decimal = transition.EndPoint.Y - cover
            For Each piece In rendered.Segment_List
                For Each horizontal In Get_Piece_Horizontal_Intervals(piece)
                    If Math.Abs(horizontal.Y1 - steelY) > 0.001D Then Continue For
                    Dim recessStart As Decimal = Math.Max(horizontal.X1, transition.EndPoint.X)
                    Dim recessEnd As Decimal = Math.Min(horizontal.X2, exitTransition.StartPoint.X)
                    For Each interval In available
                        Dim left As Decimal = Math.Max(interval.X1, recessStart)
                        Dim right As Decimal = Math.Min(interval.X2, recessEnd)
                        If right - left <= bestLength + 0.001D Then Continue For
                        bestLength = right - left
                        bestStart = left
                        bestEnd = right
                    Next
                Next
            Next
        Next
        If bestLength <= 0D Then Return False
        startX = bestStart
        endX = bestEnd
        Return True
    End Function

    ''' <summary>Thử giữ X mốc trên dốc bằng hai chiều kệ và các khoảng hở Y. Nếu chỉ vướng hàng DIM thép dưới, chuyển va chạm đó sang bước bố trí DIM chung sau khi đặt ghi chú.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Group_Ex_Place_Rising_Slope(groups As List(Of Lazy(Of KCS_DrawingObjectData)), drawing As KCS_DrawingObjectData, notes As KCS_DrawingObjectData, geometryObstacles As KCS_DrawingObjectData, layer As ENUM_Beam_Bar_Layer, renderer As clsRCB_PrimitiveClip, footprints As Dictionary(Of cSTR_DrawingObject, System.Windows.Media.Geometry)) As KCS_DrawingObjectData
        Dim fixedObstacles As New KCS_DrawingObjectData()
        fixedObstacles.AddRange(geometryObstacles.Where(Function(item)
                                                          Dim dimension = TryCast(item, cSTR_DrawingDIM)
                                                          Return dimension Is Nothing OrElse Not clsRCB_SplitPresentation.Is_Bottom_Reinforcement_Dimension(dimension)
                                                      End Function))
        Dim clip As New Rect(-1000000000000D, -1000000000000D, 2000000000000D, 2000000000000D)
        Dim stepY As Decimal = Get_TextHeight(SYS_Config_Settings.DrawScale) / 2D
        Dim sectionObstacles As New KCS_DrawingObjectData()
        sectionObstacles.AddRange(drawing.Concat(notes).Where(Function(item)
                                                                 Dim identity = Get_Note_Identity(item.xdata)
                                                                 Return identity IsNot Nothing AndAlso identity.StartsWith("RCB_SECTION_LABEL_", StringComparison.Ordinal)
                                                             End Function))
        Dim deferred As KCS_DrawingObjectData = Nothing
        For tier As Integer = 0 To 6
            For Each group In groups
                Dim candidate = Draw_Bar_Notes_Ex_Create_Candidate(group.Value, layer, 0D, clearance:=100D + tier * stepY)
                If Not Clears_Section_Labels(candidate, sectionObstacles) Then Continue For
                If clsRCB_SplitNotes.Try_Extract_Ex_Fits(candidate, geometryObstacles, clip, renderer, footprints) Then Return candidate
                If deferred Is Nothing AndAlso clsRCB_SplitNotes.Try_Extract_Ex_Fits(candidate, fixedObstacles, clip, renderer, footprints) Then
                    deferred = candidate
                End If
            Next
        Next
        Return deferred
    End Function

    ''' <summary>Lấy giao hình chiếu X của các mảnh đang ghi. Ghi chú K theo gối dùng thân thực trong nhịp; I/M và I riêng còn giới hạn trong đoạn đang ghi.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Group_Ex_Get_Common_Body(spanIndex As Integer, layer As ENUM_Beam_Bar_Layer, locations As List(Of ENUM_Beam_Bar_Loc), barIds As List(Of Integer), pieceIndexes As List(Of Integer), startX As Decimal, endX As Decimal, seedX As Decimal, useReinforcementBody As Boolean, ByRef bodyStartX As Decimal, ByRef bodyEndX As Decimal, ByRef placementPieces As List(Of Integer), ByRef supportIndex As Integer) As Boolean
        Dim region = molRender.List_Region_Beam(spanIndex)
        Dim leftFace As Decimal = region.Min(Function(point) point.X)
        Dim rightFace As Decimal = region.Max(Function(point) point.X)
        bodyStartX = Math.Max(startX, leftFace)
        bodyEndX = Math.Min(endX, rightFace)
        If useReinforcementBody Then
            bodyStartX = leftFace
            bodyEndX = rightFace
        End If
        Dim resolvedPieces As New List(Of Integer)()
        Dim commonSupports As New List(Of Integer) From {spanIndex, spanIndex + 1}
        For rowIndex As Integer = 0 To locations.Count - 1
            Dim barId As Integer = barIds(rowIndex)
            Dim pieceIndex As Integer = -1
            If pieceIndexes IsNot Nothing Then pieceIndex = pieceIndexes(rowIndex)
            If pieceIndex < 0 Then
                Dim target As cSTR_Point = Nothing
                Dim info As cSTR_BAR_INFO = Nothing
                Dim mark As String = Nothing
                If Not Draw_IM_Notes_Ex_Find_Piece(layer, locations(rowIndex), seedX, barId, target, info, mark, barId, foundPieceIndex:=pieceIndex) Then Return False
            End If
            Dim rendered = molRender.List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = barId)
            Dim piece = rendered.Segment_List(pieceIndex)
            Dim body = Get_Piece_Body_Interval(piece)
            If body Is Nothing Then Return False
            bodyStartX = Math.Max(bodyStartX, body.X1)
            bodyEndX = Math.Min(bodyEndX, body.X2)
            If useReinforcementBody Then
                Dim bar = SYS_ConfigBeam.Design.First(Function(item) item.id = barId)
                Dim supports = Draw_Bar_Notes_Ex_Draw_Group_Ex_Get_Piece_Supports(bar, piece, spanIndex, leftFace, rightFace, body.X1, body.X2)
                commonSupports = commonSupports.Intersect(supports).ToList()
            End If
            resolvedPieces.Add(pieceIndex)
        Next
        If bodyEndX - bodyStartX <= 0.001D Then Return False
        If useReinforcementBody Then
            Dim preferLeft As Boolean = bodyStartX - leftFace <= rightFace - bodyEndX
            supportIndex = spanIndex + 1
            If commonSupports.Contains(spanIndex) AndAlso (preferLeft OrElse Not commonSupports.Contains(spanIndex + 1)) Then
                supportIndex = spanIndex
            ElseIf commonSupports.Count = 0 AndAlso preferLeft Then
                supportIndex = spanIndex
            End If
        End If
        placementPieces = resolvedPieces
        Return True
    End Function

    ''' <summary>Nhận diện gối kề của mảnh bằng metadata neo hoặc phần thân tới mặt gối trong dung sai cover. Nếu không tới mặt gối, gán về đầu nhịp gần mảnh hơn.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Group_Ex_Get_Piece_Supports(bar As cSTR_Beam_Bar_Info, piece As cSTR_Beam_Bar_Rendered_Segment, spanIndex As Integer, leftFace As Decimal, rightFace As Decimal, pieceStart As Decimal, pieceEnd As Decimal) As List(Of Integer)
        Dim supports As New List(Of Integer)()
        Dim cover As Decimal = molRender_Support.RCB_Render_Ex_Anchor_Get_Layer_Cover(bar, forDrawing:=True)
        If piece.ConcreteStartSupportIndex = spanIndex OrElse pieceStart <= leftFace + cover + 0.001D Then supports.Add(spanIndex)
        If piece.ConcreteEndSupportIndex = spanIndex + 1 OrElse pieceEnd >= rightFace - cover - 0.001D Then supports.Add(spanIndex + 1)
        If supports.Count = 0 Then
            If pieceStart - leftFace <= rightFace - pieceEnd Then
                supports.Add(spanIndex)
            Else
                supports.Add(spanIndex + 1)
            End If
        End If
        Return supports
    End Function

    ''' <summary>Xét gối kề có giao thân K/K3 hoặc K riêng trong nhịp cùng lớp. Nếu cả hai đầu có gia cường, xét đầu gần giữa đoạn đang ghi hơn.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Group_Ex_Get_Reinforcement_Support(spanIndex As Integer, layer As ENUM_Beam_Bar_Layer, groupX As Decimal, ByRef hasReinforcement As Boolean, ByRef hasSingleK As Boolean) As Integer
        Dim region = molRender.List_Region_Beam(spanIndex)
        Dim leftFace As Decimal = region.Min(Function(point) point.X)
        Dim rightFace As Decimal = region.Max(Function(point) point.X)
        Dim kIntervals As New Dictionary(Of Integer, List(Of cSTR_Line)) From {{spanIndex, New List(Of cSTR_Line)()}, {spanIndex + 1, New List(Of cSTR_Line)()}}
        Dim k3Intervals As New Dictionary(Of Integer, List(Of cSTR_Line)) From {{spanIndex, New List(Of cSTR_Line)()}, {spanIndex + 1, New List(Of cSTR_Line)()}}
        For Each bar In SYS_ConfigBeam.Design
            If bar.Layer_ID <> layer OrElse (bar.Loc_ID <> ENUM_Beam_Bar_Loc.K_BAR AndAlso bar.Loc_ID <> ENUM_Beam_Bar_Loc.K3_BAR) Then Continue For
            Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = bar.id)
            If rendered Is Nothing Then Continue For
            Dim intervals = kIntervals
            If bar.Loc_ID = ENUM_Beam_Bar_Loc.K3_BAR Then intervals = k3Intervals
            For Each piece In rendered.Segment_List
                Dim body = Get_Piece_Body_Interval(piece)
                If body Is Nothing Then Continue For
                Dim left As Decimal = Math.Max(leftFace, body.X1)
                Dim right As Decimal = Math.Min(rightFace, body.X2)
                If right - left <= 0.001D Then Continue For
                hasReinforcement = True
                Dim supports = Draw_Bar_Notes_Ex_Draw_Group_Ex_Get_Piece_Supports(bar, piece, spanIndex, leftFace, rightFace, body.X1, body.X2)
                For Each supportIndex In supports
                    intervals(supportIndex).Add(New cSTR_Line(left, 0D, right, 0D))
                Next
            Next
        Next
        Dim leftHasSteel As Boolean = kIntervals(spanIndex).Count > 0 OrElse k3Intervals(spanIndex).Count > 0
        Dim rightHasSteel As Boolean = kIntervals(spanIndex + 1).Count > 0 OrElse k3Intervals(spanIndex + 1).Count > 0
        Dim selectedSupport As Integer = spanIndex
        If rightHasSteel AndAlso (Not leftHasSteel OrElse groupX - leftFace > rightFace - groupX) Then selectedSupport = spanIndex + 1
        Dim hasPair = kIntervals(selectedSupport).Any(Function(k) k3Intervals(selectedSupport).Any(Function(k3) Math.Min(k.X2, k3.X2) - Math.Max(k.X1, k3.X1) > 0.001D))
        hasSingleK = kIntervals(selectedSupport).Count > 0 AndAlso k3Intervals(spanIndex).Count = 0 AndAlso k3Intervals(spanIndex + 1).Count = 0
        If hasPair OrElse hasSingleK Then Return selectedSupport
        Return -1
    End Function

    ''' <summary>Nhận phần thân I/M chung còn hiển thị trong nhịp của ghi chú K riêng.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Group_Ex_Has_IM_Body(spanIndex As Integer, layer As ENUM_Beam_Bar_Layer) As Boolean
        Dim region = molRender.List_Region_Beam(spanIndex)
        Dim leftFace = region.Min(Function(point) point.X)
        Dim rightFace = region.Max(Function(point) point.X)
        Dim bars = SYS_ConfigBeam.Design.Where(Function(bar) bar.Layer_ID = layer)
        Dim mainBodies = bars.Where(Function(bar) bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR).SelectMany(Function(bar) Get_Bar_Body_Intervals(bar.id)).ToList()
        Dim middleBodies = bars.Where(Function(bar) bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR).SelectMany(Function(bar) Get_Bar_Body_Intervals(bar.id))
        Return middleBodies.Any(Function(middle) mainBodies.Any(Function(main) Math.Min(rightFace, Math.Min(main.X2, middle.X2)) - Math.Max(leftFace, Math.Max(main.X1, middle.X1)) > 0.001D))
    End Function

    ''' <summary>Chọn điểm ưu tiên theo phía bậc Type3 trong khoảng ngang chung, chừa chỗ cho K/K3 giữa các cụm I/M.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Group_Ex_Get_Type3_X(spanIndex As Integer, layer As ENUM_Beam_Bar_Layer, startX As Decimal, endX As Decimal) As Decimal
        Dim centerX = (startX + endX) / 2D
        Dim spanId = SYS_ConfigBeam.List_Beam(spanIndex).id
        Dim isAbove = layer = ENUM_Beam_Bar_Layer.TOP
        Dim segments = molRender.List_Segment_Top
        If Not isAbove Then segments = molRender.List_Segment_Bottom
        Dim faces = segments.Where(Function(face) face.region_id = spanId AndAlso
            face.EndPoint.X > face.StartPoint.X AndAlso Math.Abs(face.StartPoint.Y - face.EndPoint.Y) <= 0.001D).ToList()
        If faces.Count < 2 Then Return centerX
        Dim leftY = faces.OrderBy(Function(face) face.StartPoint.X).First().StartPoint.Y
        Dim rightY = faces.OrderByDescending(Function(face) face.EndPoint.X).First().EndPoint.Y
        If Math.Abs(leftY - rightY) <= 0.001D Then Return centerX
        Dim faceY = Get_Local_Beam_Face(centerX, layer, spanIndex)
        Dim isHigh = Math.Abs(faceY - Math.Max(leftY, rightY)) <= 0.001D
        Dim fraction As Decimal
        If isAbove Then
            fraction = 0.25D
            If isHigh Then fraction = 0.4D
        Else
            fraction = 0.5D
            If isHigh Then fraction = 0.25D
        End If
        If leftY < rightY Then fraction = 1D - fraction
        Return startX + (endX - startX) * fraction
    End Function

    ''' <summary>Ưu tiên ghi chú I/M Type4 trong đoạn ngang gần dốc, chừa khoảng lớn hơn về phía thấp để tách chân chỉ khỏi cụm thép xiên.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Group_Ex_Get_Type4_Upper_X(spanIndex As Integer, startX As Decimal, endX As Decimal) As Decimal
        Dim centerX = (startX + endX) / 2D
        Dim spanId = SYS_ConfigBeam.List_Beam(spanIndex).id
        Dim faces = molRender.List_Segment_Top.Where(Function(face) face.region_id = spanId).ToList()
        Dim horizontal = faces.FirstOrDefault(Function(face) Math.Abs(face.StartPoint.Y - face.EndPoint.Y) <= 0.001D AndAlso
            centerX > face.StartPoint.X AndAlso centerX < face.EndPoint.X)
        If horizontal Is Nothing Then Return centerX
        For Each face In faces
            If face.EndPoint.X - face.StartPoint.X <= 0.001D OrElse Math.Abs(face.EndPoint.Y - face.StartPoint.Y) <= 0.001D Then Continue For
            If Math.Abs(face.EndPoint.X - horizontal.StartPoint.X) <= 0.001D Then
                Dim fraction As Decimal = 0.2D
                If face.StartPoint.Y > face.EndPoint.Y Then fraction = 0.25D
                Return startX + (endX - startX) * fraction
            End If
            If Math.Abs(face.StartPoint.X - horizontal.EndPoint.X) <= 0.001D Then
                Dim fraction As Decimal = 0.8D
                If face.EndPoint.Y > face.StartPoint.Y Then fraction = 0.75D
                Return startX + (endX - startX) * fraction
            End If
        Next
        Return centerX
    End Function

    ''' <summary>Tách cụm K/K3 ở đáy bậc cao Type4 về phía xa dốc, ưu tiên dịch 10 mm trên bản vẽ trong khoảng ngang chung.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Group_Ex_Get_Type4_Bottom_KK3_X(spanIndex As Integer, centerX As Decimal, startX As Decimal, endX As Decimal) As Decimal
        Dim spanId = SYS_ConfigBeam.List_Beam(spanIndex).id
        Dim faces = molRender.List_Segment_Bottom.Where(Function(face) face.region_id = spanId).ToList()
        Dim horizontal = faces.FirstOrDefault(Function(face) Math.Abs(face.StartPoint.Y - face.EndPoint.Y) <= 0.001D AndAlso
            centerX > face.StartPoint.X AndAlso centerX < face.EndPoint.X)
        If horizontal Is Nothing Then Return centerX
        Dim offset = Math.Min(10D * Math.Max(1, SYS_Config_Settings.DrawScale), (endX - startX) / 4D)
        For Each face In faces
            If face.EndPoint.X - face.StartPoint.X <= 0.001D Then Continue For
            If Math.Abs(face.StartPoint.X - horizontal.EndPoint.X) <= 0.001D AndAlso
                Math.Abs(face.StartPoint.Y - horizontal.EndPoint.Y) <= 0.001D AndAlso face.EndPoint.Y < face.StartPoint.Y - 0.001D Then
                Return centerX - offset
            End If
            If Math.Abs(face.EndPoint.X - horizontal.StartPoint.X) <= 0.001D AndAlso
                Math.Abs(face.EndPoint.Y - horizontal.StartPoint.Y) <= 0.001D AndAlso face.StartPoint.Y < face.EndPoint.Y - 0.001D Then
                Return centerX + offset
            End If
        Next
        Return centerX
    End Function

    ''' <summary>Dời mốc giữa đoạn đáy thấp Type4 về phía dốc nối lên bậc 40 mm, giới hạn theo chiều dài thân ngang khả dụng.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Group_Ex_Get_Type4_Bottom_X(spanIndex As Integer, centerX As Decimal, startX As Decimal, endX As Decimal) As Decimal
        Dim spanId As Integer = SYS_ConfigBeam.List_Beam(spanIndex).id
        Dim faces = molRender.List_Segment_Bottom.Where(Function(face) face.region_id = spanId).ToList()
        Dim horizontal = faces.FirstOrDefault(Function(face) Math.Abs(face.StartPoint.Y - face.EndPoint.Y) <= 0.001D AndAlso
            centerX > Math.Min(face.StartPoint.X, face.EndPoint.X) AndAlso centerX < Math.Max(face.StartPoint.X, face.EndPoint.X))
        If horizontal Is Nothing Then Return centerX
        Dim faceY As Decimal = horizontal.StartPoint.Y
        Dim leftX As Decimal = Math.Min(horizontal.StartPoint.X, horizontal.EndPoint.X)
        Dim rightX As Decimal = Math.Max(horizontal.StartPoint.X, horizontal.EndPoint.X)
        For Each face In faces
            If Math.Abs(face.EndPoint.X - face.StartPoint.X) <= 0.001D Then Continue For
            If Math.Min(face.StartPoint.Y, face.EndPoint.Y) <> faceY OrElse Math.Max(face.StartPoint.Y, face.EndPoint.Y) <= faceY + 0.001D Then Continue For
            Dim lowX As Decimal = face.StartPoint.X
            If face.EndPoint.Y < face.StartPoint.Y Then lowX = face.EndPoint.X
            Dim offset As Decimal = Math.Min(40D, (endX - startX) / 4D)
            If Math.Abs(lowX - leftX) <= 0.001D Then Return centerX - offset
            If Math.Abs(lowX - rightX) <= 0.001D Then Return centerX + offset
        Next
        Return centerX
    End Function
#End Region

#Region "03 - Ghi chu K va K3"
    ''' <summary>Dựng K/K3 trên/dưới khi bật ghi chú hoặc thuộc chín mẫu dầm đơn giản; gộp phần chung, ghi riêng phần dư và chỉ công bố khi mọi cụm hợp lệ.</summary>
    Friend Shared Function Draw_KK3_Notes(drawing As KCS_DrawingObjectData, msg_error As List(Of String), Optional editedSpan As Integer? = Nothing) As Boolean
        msg_error.Clear()
        If Not clsRCB_QuickBeamEntry.Requires_Full_Rebar_Notes(SYS_ConfigBeam) AndAlso Not SYS_Config_Settings.Misc.ShowMiddleBarNotes Then
            Return True
        End If
        Dim notes As New KCS_DrawingObjectData()
        Dim dimensionPreviews As New Dictionary(Of cSTR_DrawingObject, KCS_DrawingObjectData)()
        For Each layer As ENUM_Beam_Bar_Layer In New ENUM_Beam_Bar_Layer() {ENUM_Beam_Bar_Layer.TOP, ENUM_Beam_Bar_Layer.BOTTOM}
            Dim currentLayer As ENUM_Beam_Bar_Layer = layer
            Dim matchingBars = SYS_ConfigBeam.Design.Where(Function(bar) bar.Layer_ID = currentLayer AndAlso (bar.Loc_ID = ENUM_Beam_Bar_Loc.K_BAR OrElse bar.Loc_ID = ENUM_Beam_Bar_Loc.K3_BAR))
            Dim bars = matchingBars.OrderBy(Function(bar) bar.id).ToList()
            If bars.Count = 0 Then Continue For
            Dim notePrefix As String = "RCB_TOP_KK3_NOTE"
            If layer = ENUM_Beam_Bar_Layer.BOTTOM Then notePrefix = "RCB_BOTTOM_KK3_NOTE"
            Dim supportByBarId As New Dictionary(Of Integer, Integer)()
            For Each bar In bars
                Dim supportIndex As Integer = Draw_IM_Notes_Ex_Get_Support_Index(bar.id)
                If supportIndex >= 0 Then supportByBarId.Add(bar.id, supportIndex)
            Next
            For spanIndex As Integer = editedSpan.GetValueOrDefault() To editedSpan.GetValueOrDefault(SYS_ConfigBeam.List_Beam.Count - 1)
                Dim intervalsByBarId As Dictionary(Of Integer, List(Of cSTR_Line)) = Nothing
                If Not Draw_Bar_Notes_Ex_Collect_Intervals(bars, spanIndex, intervalsByBarId, msg_error) Then
                    Return False
                End If
                Dim risingStations As List(Of Decimal) = Nothing
                If layer = ENUM_Beam_Bar_Layer.BOTTOM AndAlso clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(SYS_ConfigBeam, spanIndex, risingStations) Then
                    Dim visibleBars = bars.Where(Function(bar) intervalsByBarId.ContainsKey(bar.id)).ToList()
                    If Not Draw_KK3_Notes_Ex_Draw_Rising(drawing, notes, visibleBars, risingStations, notePrefix, msg_error, dimensionPreviews) Then Return False
                End If
                If Not Draw_Bar_Notes_Ex_Draw_Intervals(drawing, notes, bars, intervalsByBarId, supportByBarId, spanIndex, layer, notePrefix, msg_error, dimensionPreviews:=dimensionPreviews) Then
                    Return False
                End If
            Next
        Next
        drawing.AddRange(notes)
        Return True
    End Function

    ''' <summary>Ở nhịp đầu Type3 giật lên, thử gộp các mảnh K/K3 có thân ngang chung trên đáy cao trước, rồi ghi K riêng trên dốc. Các mảnh còn lại đi qua luồng đặt ghi chú thường.</summary>
    Private Shared Function Draw_KK3_Notes_Ex_Draw_Rising(drawing As KCS_DrawingObjectData, notes As KCS_DrawingObjectData, bars As List(Of cSTR_Beam_Bar_Info), stations As List(Of Decimal), notePrefix As String, msg_error As List(Of String), dimensionPreviews As Dictionary(Of cSTR_DrawingObject, KCS_DrawingObjectData)) As Boolean
        Const layer As ENUM_Beam_Bar_Layer = ENUM_Beam_Bar_Layer.BOTTOM
        Dim noted As New HashSet(Of (Integer, Integer))()
        Dim locations As New List(Of ENUM_Beam_Bar_Loc) From {ENUM_Beam_Bar_Loc.K_BAR, ENUM_Beam_Bar_Loc.K3_BAR}
        Dim placementErrors As New List(Of String)()
        For Each candidate In Get_Rising_KK3_Pairs(stations)
            If noted.Contains(candidate.K) OrElse noted.Contains(candidate.K3) Then Continue For
            Dim barIds As New List(Of Integer) From {candidate.K.BarId, candidate.K3.BarId}
            Dim pieceIndexes As New List(Of Integer) From {candidate.K.PieceIndex, candidate.K3.PieceIndex}
            placementErrors.Clear()
            If Not Draw_Bar_Notes_Ex_Draw_Group(drawing, notes, 0, layer, candidate.NoteStartX, candidate.NoteEndX, locations, barIds, notePrefix, "RISING_HIGH", placementErrors, pieceIndexes, dimensionPreviews:=dimensionPreviews, allowPresentationOverlap:=False) Then Continue For
            noted.Add(candidate.K)
            noted.Add(candidate.K3)
        Next
        For Each bar In bars
            If bar.Loc_ID <> ENUM_Beam_Bar_Loc.K_BAR Then Continue For
            Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = bar.id)
            If rendered Is Nothing Then Continue For
            For pieceIndex As Integer = 0 To rendered.Segment_List.Count - 1
                If noted.Contains((bar.id, pieceIndex)) Then Continue For
                Dim hasSlope As Boolean
                If Not Draw_Bar_Notes_Ex_Draw_Rising_Slope(drawing, notes, layer, bar, pieceIndex, stations, notePrefix, msg_error, dimensionPreviews, hasSlope) Then Return False
            Next
        Next
        Return True
    End Function

    ''' <summary>Chọn cặp mảnh K/K3 dưới Type3 giật lên từ thân ngang đã dựng. Ưu tiên khoảng chung dài nhất trong vùng đáy cao; trả mốc đo thực và khoảng đặt chân chỉ đã lùi khỏi đầu thép, theo mm toàn cục.</summary>
    Friend Shared Function Get_Rising_KK3_Pairs(stations As List(Of Decimal)) As List(Of (K As (BarId As Integer, PieceIndex As Integer), K3 As (BarId As Integer, PieceIndex As Integer), StartX As Decimal, EndX As Decimal, FarEndX As Decimal, NoteStartX As Decimal, NoteEndX As Decimal))
        Const layer As ENUM_Beam_Bar_Layer = ENUM_Beam_Bar_Layer.BOTTOM
        Dim highStartX As Decimal = stations(3)
        Dim highEndX As Decimal = stations(4)
        Dim highBottomY As Decimal = Get_Local_Beam_Face((highStartX + highEndX) / 2D, layer, 0)
        Dim kBodies As New List(Of (Piece As (BarId As Integer, PieceIndex As Integer), Body As cSTR_Line))()
        Dim k3Bodies As New List(Of (Piece As (BarId As Integer, PieceIndex As Integer), Body As cSTR_Line))()
        For Each bar In SYS_ConfigBeam.Design
            If bar.Layer_ID <> layer Then Continue For
            If bar.Loc_ID <> ENUM_Beam_Bar_Loc.K_BAR AndAlso bar.Loc_ID <> ENUM_Beam_Bar_Loc.K3_BAR Then Continue For
            Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = bar.id)
            If rendered Is Nothing Then Continue For
            Dim bodyY As Decimal = highBottomY + molRender_Support.RCB_Render_Ex_Anchor_Get_Layer_Cover(bar, forDrawing:=True)
            For pieceIndex As Integer = 0 To rendered.Segment_List.Count - 1
                Dim segments = Get_Piece_Horizontal_Intervals(rendered.Segment_List(pieceIndex), 0D)
                Dim sameHeight = segments.Where(Function(segment) Math.Abs(segment.Y1 - bodyY) <= 0.001D).ToList()
                For Each body In molRender_Span.Merge_Horizontal_Intervals(sameHeight)
                    If body.X2 <= highStartX OrElse body.X1 >= highEndX Then Continue For
                    If bar.Loc_ID = ENUM_Beam_Bar_Loc.K_BAR Then
                        kBodies.Add(((bar.id, pieceIndex), body))
                    Else
                        k3Bodies.Add(((bar.id, pieceIndex), body))
                    End If
                Next
            Next
        Next

        Dim candidates = From k In kBodies
                         From k3 In k3Bodies
                         Let startX = Math.Max(k.Body.X1, k3.Body.X1)
                         Let endX = Math.Min(k.Body.X2, k3.Body.X2)
                         Let noteStartX = Math.Max(highStartX, startX + 0.01D)
                         Let noteEndX = Math.Min(highEndX, endX - 0.01D)
                         Where noteEndX - noteStartX > 0.001D
                         Order By noteEndX - noteStartX Descending, noteStartX, k.Piece.BarId, k.Piece.PieceIndex, k3.Piece.BarId, k3.Piece.PieceIndex
                         Select (K:=k.Piece, K3:=k3.Piece, StartX:=startX, EndX:=endX, FarEndX:=Math.Max(k.Body.X2, k3.Body.X2), NoteStartX:=noteStartX, NoteEndX:=noteEndX)
        Return candidates.ToList()
    End Function

    ''' <summary>Cắt khoảng thân I/M hoặc K/K3 theo bê tông. Với Default chỉ bù cover tại đầu nằm trên gối, không sinh đoạn ghi chú rỗng ở nút trạm nhịp; giữ quy tắc cover của các mẫu profile.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Collect_Intervals(bars As List(Of cSTR_Beam_Bar_Info), spanIndex As Integer, ByRef intervalsByBarId As Dictionary(Of Integer, List(Of cSTR_Line)), msg_error As List(Of String)) As Boolean
        intervalsByBarId = New Dictionary(Of Integer, List(Of cSTR_Line))()
        Dim region = molRender.List_Region_Beam(spanIndex)
        Dim clearStartX As Decimal = region.Min(Function(point) point.X)
        Dim clearEndX As Decimal = region.Max(Function(point) point.X)
        For Each bar In bars
            Dim nodeStartX As Decimal
            Dim nodeEndX As Decimal
            If Not clsFunc_RCB.Try_Get_Bar_Node_X(SYS_ConfigBeam, bar.SNode, nodeStartX) OrElse Not clsFunc_RCB.Try_Get_Bar_Node_X(SYS_ConfigBeam, bar.ENode, nodeEndX) Then
                msg_error.Add("Không xác định được phạm vi nút của thanh " & bar.Loc_ID.ToString().Replace("_BAR", String.Empty) & " " & bar.id.ToString(CultureInfo.InvariantCulture) & ".")
                Return False
            End If
            If nodeEndX <= clearStartX + 0.001D OrElse nodeStartX >= clearEndX - 0.001D Then
                Continue For
            End If
            Dim layerCover As Decimal = molRender_Support.RCB_Render_Ex_Anchor_Get_Layer_Cover(bar, forDrawing:=True)
            Dim startsAtSupport As Boolean = True
            Dim endsAtSupport As Boolean = True
            If SYS_ConfigBeam.List_Beam(spanIndex).Type_Beam = ENUM_TYPE_NHANTHEP.Default Then
                startsAtSupport = molRender_Support.RCB_Render_Ex_Anchor_Node_Is_At_Support(bar.SNode, spanIndex, False)
                endsAtSupport = molRender_Support.RCB_Render_Ex_Anchor_Node_Is_At_Support(bar.ENode, spanIndex + 1, False)
            End If
            Dim bodyIntervals = Get_Bar_Body_Intervals(bar.id)
            Dim clippedIntervals As New List(Of cSTR_Line)()
            For Each interval In bodyIntervals
                Dim startX As Decimal = Math.Max(clearStartX, interval.X1)
                Dim endX As Decimal = Math.Min(clearEndX, interval.X2)
                If endX <= startX + 0.001D Then Continue For
                If startsAtSupport AndAlso startX <= clearStartX + layerCover + 0.001D Then startX = clearStartX
                If endsAtSupport AndAlso endX >= clearEndX - layerCover - 0.001D Then endX = clearEndX
                clippedIntervals.Add(New cSTR_Line(startX, 0D, endX, 0D))
            Next
            If clippedIntervals.Count > 0 Then intervalsByBarId.Add(bar.id, clippedIntervals)
        Next
        Return True
    End Function

    ''' <summary>Chia phạm vi theo đầu mút thân thực và dựng cụm gộp trước; I/M giữ ghi chú ở phần riêng, K/K3 giữ quy tắc bỏ K riêng đã ghi trong cụm gộp. Hai phía gối độc lập.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Intervals(drawing As KCS_DrawingObjectData, notes As KCS_DrawingObjectData, bars As List(Of cSTR_Beam_Bar_Info), intervalsByBarId As Dictionary(Of Integer, List(Of cSTR_Line)), supportByBarId As Dictionary(Of Integer, Integer), spanIndex As Integer, layer As ENUM_Beam_Bar_Layer, notePrefix As String, msg_error As List(Of String), dimensionPreviews As Dictionary(Of cSTR_DrawingObject, KCS_DrawingObjectData), Optional locationsOrder As ENUM_Beam_Bar_Loc() = Nothing) As Boolean
        If locationsOrder Is Nothing Then locationsOrder = {ENUM_Beam_Bar_Loc.K_BAR, ENUM_Beam_Bar_Loc.K3_BAR}
        Dim boundarySet As New SortedSet(Of Decimal)()
        For Each intervals In intervalsByBarId.Values
            For Each interval In intervals
                boundarySet.Add(interval.X1)
                boundarySet.Add(interval.X2)
            Next
        Next
        Dim boundaries As New List(Of Decimal)()
        For Each boundary In boundarySet
            If boundaries.Count = 0 OrElse boundary > boundaries.Last() + 0.001D Then boundaries.Add(boundary)
        Next
        Dim noteIntervals As New List(Of cSTR_Line)()
        Dim noteLocations As New List(Of List(Of ENUM_Beam_Bar_Loc))()
        Dim noteBarIds As New List(Of List(Of Integer))()
        For boundaryIndex As Integer = 0 To boundaries.Count - 2
            Dim startX As Decimal = boundaries(boundaryIndex)
            Dim endX As Decimal = boundaries(boundaryIndex + 1)
            Dim midpoint = New cSTR_Line(startX, 0D, endX, 0D).Get_MidPoint()
            Dim locations As New List(Of ENUM_Beam_Bar_Loc)()
            Dim barIds As New List(Of Integer)()
            For Each location As ENUM_Beam_Bar_Loc In locationsOrder
                For Each bar In bars
                    If bar.Loc_ID <> location Then Continue For
                    Dim intervals As List(Of cSTR_Line) = Nothing
                    If Not intervalsByBarId.TryGetValue(bar.id, intervals) Then Continue For
                    If intervals.Any(Function(interval) interval.X1 <= midpoint.X AndAlso interval.X2 >= midpoint.X) Then
                        locations.Add(location)
                        barIds.Add(bar.id)
                        Exit For
                    End If
                Next
            Next
            If locations.Count = 0 Then Continue For
            If noteIntervals.Count > 0 Then
                Dim previousIndex As Integer = noteIntervals.Count - 1
                Dim previousInterval = noteIntervals(previousIndex)
                Dim hasSameBars As Boolean = noteBarIds(previousIndex).SequenceEqual(barIds)
                If Math.Abs(previousInterval.X2 - startX) <= 0.001D AndAlso hasSameBars Then
                    previousInterval.X2 = endX
                    Continue For
                End If
            End If
            noteIntervals.Add(New cSTR_Line(startX, 0D, endX, 0D))
            noteLocations.Add(locations)
            noteBarIds.Add(barIds)
        Next
        Dim segmentIndexes = Enumerable.Range(0, noteIntervals.Count).ToList()
        Dim orderedSegments = segmentIndexes.OrderByDescending(Function(index) noteLocations(index).Count).ThenBy(Function(index) index).ToList()
        Dim pairedKPieces As New HashSet(Of String)(StringComparer.Ordinal)
        For Each segmentIndex As Integer In orderedSegments
            Dim startX As Decimal = noteIntervals(segmentIndex).X1
            Dim endX As Decimal = noteIntervals(segmentIndex).X2
            Dim locations = noteLocations(segmentIndex)
            Dim barIds = noteBarIds(segmentIndex)
            If locations.Count = 1 AndAlso locations(0) = ENUM_Beam_Bar_Loc.K_BAR Then
                If Draw_Bar_Notes_Ex_Draw_Intervals_Ex_Is_K_Piece_Noted(barIds(0), startX, endX, pairedKPieces) Then Continue For
            End If
            Dim intervalName As String = $"SPAN_{segmentIndex}"
            For Each barId In barIds
                Dim supportIndex As Integer
                If Not supportByBarId.TryGetValue(barId, supportIndex) Then Continue For
                If spanIndex = supportIndex - 1 Then
                    intervalName = $"SUPPORT_{supportIndex}_LEFT_{segmentIndex}"
                    Exit For
                ElseIf spanIndex = supportIndex Then
                    intervalName = $"SUPPORT_{supportIndex}_RIGHT_{segmentIndex}"
                    Exit For
                End If
            Next
            Dim noteStartIndex As Integer = notes.Count
            If Not Draw_Bar_Notes(drawing, notes, spanIndex, layer, startX, endX, locations, barIds, notePrefix, intervalName, msg_error, dimensionPreviews:=dimensionPreviews) Then
                Return False
            End If
            Dim kLocationIndex As Integer = locations.IndexOf(ENUM_Beam_Bar_Loc.K_BAR)
            If kLocationIndex < 0 Then Continue For
            Dim kBarId As Integer = barIds(kLocationIndex)
            Dim addedObjects = notes.Skip(noteStartIndex).ToList()
            Dim kLeaders = addedObjects.OfType(Of cSTR_DrawingPolyline)().Where(Function(item) item.xdata IsNot Nothing AndAlso item.xdata.EndsWith("_K", StringComparison.Ordinal)).ToList()
            For Each leader In kLeaders
                Dim pieceKey As String = Draw_KK3_Notes_Ex_Get_K_Piece_Key(notes, leader.xdata, layer, kBarId)
                If String.IsNullOrEmpty(pieceKey) Then Continue For
                Dim groupIdentity As String = leader.xdata.Substring(0, leader.xdata.Length - 2)
                Dim hasPairedK3 As Boolean = notes.Any(Function(item) item.xdata = groupIdentity & "_K3")
                If hasPairedK3 Then
                    pairedKPieces.Add(pieceKey)
                ElseIf locations.Count = 1 AndAlso pairedKPieces.Contains(pieceKey) Then
                    Dim duplicateObjects = notes.Where(Function(item) item.xdata = leader.xdata).ToList()
                    For Each item In duplicateObjects
                        notes.Remove(item)
                    Next
                End If
            Next
        Next
        Return True
    End Function

    ''' <summary>Nhận khoảng K riêng chỉ khi mọi mảnh ngang giao khoảng đó đã được ghi trong cụm K/K3; loại trùng trước khi thử bố trí để cụm dư không làm hỏng dầm. Không gộp theo số hiệu hoặc bỏ mảnh chưa có ghi chú.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Intervals_Ex_Is_K_Piece_Noted(barId As Integer, startX As Decimal, endX As Decimal, pairedPieces As HashSet(Of String)) As Boolean
        Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = barId)
        If rendered Is Nothing Then Return False
        Dim hasBody As Boolean = False
        For pieceIndex As Integer = 0 To rendered.Segment_List.Count - 1
            Dim piece = rendered.Segment_List(pieceIndex)
            Dim intervals = Get_Piece_Horizontal_Intervals(piece)
            If intervals.Count = 0 AndAlso piece.RenderPoints IsNot Nothing AndAlso piece.RenderPoints.Count >= 2 Then
                If piece.RenderPoints.Max(Function(point) point.X) > startX + 0.001D AndAlso piece.RenderPoints.Min(Function(point) point.X) < endX - 0.001D Then Return False
            End If
            If Not intervals.Any(Function(interval) interval.X2 > startX + 0.001D AndAlso interval.X1 < endX - 0.001D) Then Continue For
            hasBody = True
            Dim key = barId.ToString(CultureInfo.InvariantCulture) & ":" & pieceIndex.ToString(CultureInfo.InvariantCulture)
            If Not pairedPieces.Contains(key) Then Return False
        Next
        Return hasBody
    End Function
    ''' <summary>Lấy khóa ID thanh/mảnh K thực tại chân chỉ bằng cùng phép tìm mảnh, số hiệu và quy cách của hàng ghi chú; không gộp các mảnh khác nhau chỉ vì cùng số hiệu.</summary>
    Private Shared Function Draw_KK3_Notes_Ex_Get_K_Piece_Key(notes As KCS_DrawingObjectData, identity As String, layer As ENUM_Beam_Bar_Layer, barId As Integer) As String
        Dim leader = notes.OfType(Of cSTR_DrawingPolyline)().FirstOrDefault(Function(item) item.xdata = identity AndAlso item.points.Count >= 3)
        Dim rendered = molRender.List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = barId)
        If leader Is Nothing OrElse rendered Is Nothing Then Return String.Empty
        Dim target = leader.points.Last()
        Dim rowTexts = notes.OfType(Of cSTR_DrawingText)().Where(Function(item) item.xdata = identity).ToList()
        Dim hasPieceIdentity As Boolean = identity.Contains("_BAR_")
        For pieceIndex As Integer = 0 To rendered.Segment_List.Count - 1
            Dim pieceIdentity As String = $"_BAR_{barId}_PIECE_{pieceIndex}_K"
            If hasPieceIdentity AndAlso Not identity.EndsWith(pieceIdentity, StringComparison.Ordinal) Then Continue For
            Dim foundTarget As cSTR_Point = Nothing
            Dim info As cSTR_BAR_INFO = Nothing
            Dim mark As String = Nothing
            Dim foundBarId As Integer = -1
            Dim foundPieceIndex As Integer = -1
            If Not Draw_IM_Notes_Ex_Find_Piece(layer, ENUM_Beam_Bar_Loc.K_BAR, target.X, barId, foundTarget, info, mark, foundBarId, False, pieceIndex, foundPieceIndex) Then Continue For
            If Math.Abs(foundTarget.Y - target.Y) > 0.001D Then Continue For
            Dim caption As String = kcs_common.clsFunc.Return_Bar_Notes_N_Fi(info.N, info.Fi)
            Dim hasMark As Boolean = rowTexts.Any(Function(item) item.vAlign = ENUM_TextVAlign.Middle AndAlso item.text_string = mark)
            Dim hasCaption As Boolean = rowTexts.Any(Function(item) item.text_string = caption)
            If hasMark AndAlso hasCaption Then
                Return barId.ToString(CultureInfo.InvariantCulture) & ":" & pieceIndex.ToString(CultureInfo.InvariantCulture)
            End If
        Next
        Return String.Empty
    End Function

#End Region

#Region "04 - Tranh giao voi ghi chu mat cat"
    ''' <summary>Lấy khung chữ/vòng và cạnh đường dẫn theo Y hướng lên; tùy chọn bao trọn một cụm ghi chú để ký hiệu mặt cắt không nằm lọt bên trong. Vật cản mặt cắt vẫn giữ từng đối tượng riêng.</summary>
    Private Shared Function Draw_IM_Notes_Ex_Get_Bounds(drawing As IEnumerable(Of cSTR_DrawingObject), Optional reserveGroupEnvelope As Boolean = False) As List(Of Rect)
        Dim boundsList As New List(Of Rect)()
        For Each item In drawing
            If TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle Then
                Dim bounds = Get_Note_Bounds(item)
                If Not bounds.IsEmpty Then boundsList.Add(bounds)
                Continue For
            End If
            Dim points = Layout_Notes_Ex_Points(item)
            If points Is Nothing Then Continue For
            For pointIndex As Integer = 1 To points.Count - 1
                Dim first = points(pointIndex - 1)
                Dim last = points(pointIndex)
                Dim bounds As New Rect(New Point(first.X, first.Y), New Point(last.X, last.Y))
                bounds.Inflate(0.01, 0.01)
                boundsList.Add(bounds)
            Next
        Next
        If reserveGroupEnvelope AndAlso boundsList.Count > 0 Then
            Dim envelope As Rect = Rect.Empty
            For Each bounds In boundsList
                envelope.Union(bounds)
            Next
            Return New List(Of Rect) From {envelope}
        End If
        Return boundsList
    End Function

    ''' <summary>Đo tổng diện tích giao của các khung thành phần sau một độ dịch X, đơn vị mm²; không đổi khung nguồn, dùng để nhận biết hướng dịch làm mức chồng lấn tăng.</summary>
    Private Shared Function Draw_IM_Notes_Ex_Get_Overlap(boundsList As List(Of Rect), obstacles As List(Of Rect), offsetX As Decimal) As Decimal
        Dim area As Decimal = 0D
        For Each bounds In boundsList
            bounds.Offset(CDbl(offsetX), 0D)
            For Each obstacle In obstacles
                Dim intersection As Rect = Rect.Intersect(bounds, obstacle)
                If Not intersection.IsEmpty Then
                    area += CDec(intersection.Width * intersection.Height)
                End If
            Next
        Next
        Return area
    End Function

    ''' <summary>Đổi thứ tự thử hai hướng khi chữ hoặc vòng số chìa vào cột và hướng ngược lại nằm gọn trong nhịp. Hai hướng dùng cùng chân chỉ.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Draw_Group_Ex_Prefer_Inward(groups As List(Of Lazy(Of KCS_DrawingObjectData)), spanIndex As Integer) As Boolean
        Dim glyphBounds = groups(0).Value.Where(Function(item) Create_Note_Highlights_Ex_Is_Glyph(item)).
            Select(Function(item) Get_Note_Bounds(item)).Where(Function(bounds) Not bounds.IsEmpty).ToList()
        Dim overlapsColumn As Boolean = False
        For supportIndex As Integer = spanIndex To spanIndex + 1
            Dim supportType = SYS_ConfigBeam.List_Support(supportIndex).type
            If supportType <> ENUM_BeamSupportType.COLUMN AndAlso supportType <> ENUM_BeamSupportType.COLUMN_TOP Then Continue For
            Dim support = molRender.List_Region_Support(supportIndex)
            Dim leftX = support.Min(Function(point) point.X)
            Dim rightX = support.Max(Function(point) point.X)
            If glyphBounds.Any(Function(bounds) bounds.Right > leftX AndAlso bounds.Left < rightX) Then
                overlapsColumn = True
                Exit For
            End If
        Next
        If Not overlapsColumn Then Return False

        Dim span = molRender.List_Region_Beam(spanIndex)
        Dim spanLeft = span.Min(Function(point) point.X)
        Dim spanRight = span.Max(Function(point) point.X)
        For Each item In groups(1).Value
            If Not Create_Note_Highlights_Ex_Is_Glyph(item) Then Continue For
            Dim bounds = Get_Note_Bounds(item)
            If Not bounds.IsEmpty AndAlso (bounds.Left < spanLeft OrElse bounds.Right > spanRight) Then Return False
        Next
        Dim original = groups(0)
        groups(0) = groups(1)
        groups(1) = original
        Return True
    End Function

    ''' <summary>Giữ khoảng hở 100 mm, thử hai chiều và bước 50 mm trong đúng mảnh; kiểm tra DIM, ký hiệu mặt cắt, chữ/vòng và đường dẫn đã đặt. Không nhận phương án còn giao chữ; đường dẫn độc lập được giao nhau khi không xuyên chữ.</summary>
    Private Shared Function Draw_IM_Notes_Ex_Place_Group(groups As List(Of Lazy(Of KCS_DrawingObjectData)), occupied As List(Of Rect), sectionBounds As List(Of Rect), minimumShift As Decimal, maximumShift As Decimal, steelStartX As Decimal, steelEndX As Decimal, canMove As Func(Of Decimal, Boolean), layer As ENUM_Beam_Bar_Layer, Optional keepHookTarget As Boolean = False, Optional dimensionBounds As List(Of Rect) = Nothing, Optional occupiedRoutes As List(Of Rect) = Nothing, Optional acceptsCandidate As Func(Of KCS_DrawingObjectData, Boolean) = Nothing, Optional followBodySlope As Boolean = False, Optional nearestFirst As Boolean = False) As KCS_DrawingObjectData
        If dimensionBounds Is Nothing Then dimensionBounds = New List(Of Rect)()
        If occupiedRoutes Is Nothing Then occupiedRoutes = New List(Of Rect)()
        Dim original = Draw_Bar_Notes_Ex_Create_Candidate(groups(0).Value, layer, 0D, keepHookTarget)
        If original Is Nothing Then Return Nothing
        Dim originalBounds = Draw_IM_Notes_Ex_Get_Bounds(original)
        Dim originalSectionOverlap As Decimal = Draw_IM_Notes_Ex_Get_Overlap(Draw_IM_Notes_Ex_Get_Bounds(original, Not keepHookTarget), sectionBounds, 0D) + Draw_IM_Notes_Ex_Get_Overlap(originalBounds, dimensionBounds, 0D)
        Dim originalFits As Boolean = Draw_IM_Notes_Ex_Point_Within_Steel(original, 0D, steelStartX, steelEndX)
        If originalFits Then
            Dim originalGlyphs = original.Where(Function(item) TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle)
            Dim originalRouteOverlap = Draw_IM_Notes_Ex_Get_Overlap(Draw_IM_Notes_Ex_Get_Bounds(originalGlyphs), occupiedRoutes, 0D)
            Dim originalOverlap As Decimal = originalSectionOverlap + Draw_IM_Notes_Ex_Get_Overlap(originalBounds, occupied, 0D) + originalRouteOverlap
            If originalOverlap = 0D AndAlso (acceptsCandidate Is Nothing OrElse acceptsCandidate(original)) Then
                Return original
            End If
        End If
        Dim reversed = Draw_Bar_Notes_Ex_Create_Candidate(groups(1).Value, layer, 0D, keepHookTarget)
        If reversed Is Nothing Then Return Nothing
        Dim reversedBounds = Draw_IM_Notes_Ex_Get_Bounds(reversed)
        If Draw_IM_Notes_Ex_Point_Within_Steel(reversed, 0D, steelStartX, steelEndX) Then
            Dim reversedSectionOverlap As Decimal = Draw_IM_Notes_Ex_Get_Overlap(Draw_IM_Notes_Ex_Get_Bounds(reversed, Not keepHookTarget), sectionBounds, 0D) + Draw_IM_Notes_Ex_Get_Overlap(reversedBounds, dimensionBounds, 0D)
            Dim reversedGlyphs = reversed.Where(Function(item) TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle)
            Dim reversedRouteOverlap = Draw_IM_Notes_Ex_Get_Overlap(Draw_IM_Notes_Ex_Get_Bounds(reversedGlyphs), occupiedRoutes, 0D)
            Dim reversedOverlap As Decimal = reversedSectionOverlap + Draw_IM_Notes_Ex_Get_Overlap(reversedBounds, occupied, 0D) + reversedRouteOverlap
            If reversedOverlap = 0D AndAlso (acceptsCandidate Is Nothing OrElse acceptsCandidate(reversed)) Then
                Return reversed
            End If
        End If
        For Each offsetX In Draw_IM_Notes_Ex_Place_Group_Ex_Get_Offsets(minimumShift, maximumShift, nearestFirst)
            If Not Draw_IM_Notes_Ex_Point_Within_Steel(original, offsetX, steelStartX, steelEndX) OrElse Not canMove(offsetX) Then
                Continue For
            End If
            For Each group In groups
                Dim candidate = Draw_Bar_Notes_Ex_Create_Candidate(group.Value, layer, offsetX, keepHookTarget, followBodySlope:=followBodySlope)
                If candidate Is Nothing Then Continue For
                Dim bounds = Draw_IM_Notes_Ex_Get_Bounds(candidate)
                Dim overlap As Decimal = Draw_IM_Notes_Ex_Get_Overlap(Draw_IM_Notes_Ex_Get_Bounds(candidate, Not keepHookTarget), sectionBounds, 0D) + Draw_IM_Notes_Ex_Get_Overlap(bounds, dimensionBounds, 0D)
                Dim candidateGlyphs = candidate.Where(Function(item) TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle)
                Dim routeOverlap = Draw_IM_Notes_Ex_Get_Overlap(Draw_IM_Notes_Ex_Get_Bounds(candidateGlyphs), occupiedRoutes, 0D)
                Dim totalOverlap As Decimal = overlap + Draw_IM_Notes_Ex_Get_Overlap(bounds, occupied, 0D) + routeOverlap
                If totalOverlap = 0D AndAlso (acceptsCandidate Is Nothing OrElse acceptsCandidate(candidate)) Then
                    Return candidate
                End If
            Next
        Next
        If Not keepHookTarget Then
            Dim edgePlacement = Draw_IM_Notes_Ex_Place_At_Obstacle_Edges(groups, occupied, sectionBounds, dimensionBounds, minimumShift, maximumShift, steelStartX, steelEndX, canMove, layer, occupiedRoutes, acceptsCandidate, followBodySlope)
            If edgePlacement IsNot Nothing Then Return edgePlacement
        End If
        Return Nothing
    End Function

    Private Shared Iterator Function Draw_IM_Notes_Ex_Place_Group_Ex_Get_Offsets(minimumShift As Decimal, maximumShift As Decimal, nearestFirst As Boolean) As IEnumerable(Of Decimal)
        If nearestFirst Then
            For distance As Decimal = 1D To Math.Ceiling(Math.Max(-minimumShift, maximumShift))
                If distance <= -minimumShift Then Yield -distance
                If distance <= maximumShift Then Yield distance
            Next
            Return
        End If
        For Each direction As Decimal In New Decimal() {-1D, 1D}
            Dim offset As Decimal = direction * 50D
            While offset >= minimumShift AndAlso offset <= maximumShift
                Yield offset
                offset += direction * 50D
            End While
        Next
    End Function

    ''' <summary>Thử biên vật cản và trung điểm khoảng hở; khi bounds giao, dùng cùng phép kiểm tra glyph/nét full/chia để phân biệt giao khung với va chạm thật. Giữ mảnh, khoảng 100 mm và vùng dành cho ký hiệu mặt cắt.</summary>
    Private Shared Function Draw_IM_Notes_Ex_Place_At_Obstacle_Edges(groups As List(Of Lazy(Of KCS_DrawingObjectData)), occupied As List(Of Rect), sectionBounds As List(Of Rect), dimensionBounds As List(Of Rect), minimumShift As Decimal, maximumShift As Decimal, steelStartX As Decimal, steelEndX As Decimal, canMove As Func(Of Decimal, Boolean), layer As ENUM_Beam_Bar_Layer, occupiedRoutes As List(Of Rect), Optional acceptsCandidate As Func(Of KCS_DrawingObjectData, Boolean) = Nothing, Optional followBodySlope As Boolean = False) As KCS_DrawingObjectData
        Dim obstacles As New List(Of Rect)(sectionBounds)
        obstacles.AddRange(occupied)
        obstacles.AddRange(dimensionBounds)
        obstacles.AddRange(occupiedRoutes)
        For Each group In groups
            Dim original = Draw_Bar_Notes_Ex_Create_Candidate(group.Value, layer, 0D)
            If original Is Nothing Then Continue For
            Dim envelopeBounds = Draw_IM_Notes_Ex_Get_Bounds(original, True)
            envelopeBounds.AddRange(Draw_IM_Notes_Ex_Get_Bounds(original))
            Dim offsets As New SortedSet(Of Decimal) From {minimumShift, maximumShift}
            If minimumShift <= 0D AndAlso maximumShift >= 0D Then offsets.Add(0D)
            For Each bounds In envelopeBounds
                For Each obstacle In obstacles
                    If bounds.Bottom <= obstacle.Top OrElse bounds.Top >= obstacle.Bottom Then Continue For
                    Dim leftShift As Decimal = CDec(obstacle.Left - bounds.Right) - 0.01D
                    Dim rightShift As Decimal = CDec(obstacle.Right - bounds.Left) + 0.01D
                    If leftShift >= minimumShift AndAlso leftShift <= maximumShift Then offsets.Add(leftShift)
                    If rightShift >= minimumShift AndAlso rightShift <= maximumShift Then offsets.Add(rightShift)
                Next
            Next
            Dim boundaries = offsets.ToList()
            For index As Integer = 1 To boundaries.Count - 1
                offsets.Add((boundaries(index - 1) + boundaries(index)) / 2D)
            Next
            Dim orderedOffsets = offsets.OrderBy(Function(value) Math.Abs(value)).ThenBy(Function(value) value).ToList()
            For Each offsetX In orderedOffsets
                If Not canMove(offsetX) Then Continue For
                Dim candidate = Draw_Bar_Notes_Ex_Create_Candidate(group.Value, layer, offsetX, followBodySlope:=followBodySlope)
                If candidate Is Nothing OrElse Not Draw_IM_Notes_Ex_Point_Within_Steel(candidate, 0D, steelStartX, steelEndX) Then Continue For
                If Draw_IM_Notes_Ex_Get_Overlap(Draw_IM_Notes_Ex_Get_Bounds(candidate, True), sectionBounds, 0D) > 0D Then Continue For
                Dim candidateBounds = Draw_IM_Notes_Ex_Get_Bounds(candidate)
                Dim candidateGlyphs = candidate.Where(Function(item) TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle)
                Dim overlap = Draw_IM_Notes_Ex_Get_Overlap(candidateBounds, dimensionBounds, 0D)
                overlap += Draw_IM_Notes_Ex_Get_Overlap(candidateBounds, occupied, 0D)
                overlap += Draw_IM_Notes_Ex_Get_Overlap(Draw_IM_Notes_Ex_Get_Bounds(candidateGlyphs), occupiedRoutes, 0D)
                If acceptsCandidate IsNot Nothing Then
                    If Not acceptsCandidate(candidate) Then Continue For
                ElseIf overlap > 0D Then
                    Continue For
                End If
                Return candidate
            Next
        Next
        Return Nothing
    End Function

    ''' <summary>Tạo bản sao theo khoảng hở bê tông yêu cầu, mặc định 100 mm; I/M và K trên dốc Type3 cập nhật cao độ chân khi đổi X. Móc M cũ giữ mũi chỉ.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Create_Candidate(group As KCS_DrawingObjectData, layer As ENUM_Beam_Bar_Layer, offsetX As Decimal, Optional keepHookTarget As Boolean = False, Optional clearance As Decimal = 100D, Optional followBodySlope As Boolean = False) As KCS_DrawingObjectData
        Dim isIM As Boolean = group.Any(Function(item) item.xdata IsNot Nothing AndAlso item.xdata.Contains("_IM_NOTE_"))
        If keepHookTarget OrElse ((isIM OrElse followBodySlope) AndAlso offsetX <> 0D) Then
            Dim leader = group.OfType(Of cSTR_DrawingPolyline)().First()
            Dim moved As KCS_DrawingObjectData = Nothing
            Dim positionKey As String = Nothing
            Dim msg_error As New List(Of String)()
            If Try_Place_Note(group, Get_Note_Identity(leader.xdata), leader.points(1).X + offsetX, Nothing, moved, positionKey, msg_error) Then Return moved
            Return Nothing
        End If
        Dim candidate = Copy_Note_Primitives(group)
        clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(candidate, New cSTR_Point(offsetX, 0D))
        Dim offsetY As Decimal = clearance - Draw_Bar_Notes_Ex_Get_Concrete_Clearance(candidate, layer)
        If layer = ENUM_Beam_Bar_Layer.BOTTOM Then offsetY = -offsetY
        For Each item In candidate
            If TypeOf item Is cSTR_DrawingText Then
                DirectCast(item, cSTR_DrawingText).insertPoint.Y += offsetY
            ElseIf TypeOf item Is cSTR_DrawingCircle Then
                DirectCast(item, cSTR_DrawingCircle).center_point.Y += offsetY
            ElseIf TypeOf item Is cSTR_DrawingPolyline OrElse TypeOf item Is cSTR_DrawingLeader Then
                Dim points = Layout_Notes_Ex_Points(item)
                For pointIndex As Integer = 0 To points.Count - 2
                    points(pointIndex).Y += offsetY
                Next
            End If
        Next
        Return candidate
    End Function

    ''' <summary>Sao chép ứng viên ghi chú bằng lõi sao chép primitive của dự án, tách hoàn toàn hình học và metadata.</summary>
    Private Shared Function Copy_Note_Primitives(source As IEnumerable(Of cSTR_DrawingObject)) As KCS_DrawingObjectData
        Return clsRCB_DrawingXData.Copy_Primitives(source)
    End Function

    ''' <summary>Đo khoảng hở đứng của chữ/vòng với biên bê tông, hoặc với tim thép khi cụm I/M Type3 nằm trong thân dầm. Dầm móng tính thêm lớp lót.</summary>
    Private Shared Function Draw_Bar_Notes_Ex_Get_Concrete_Clearance(group As KCS_DrawingObjectData, layer As ENUM_Beam_Bar_Layer) As Decimal
        If layer = ENUM_Beam_Bar_Layer.TOP AndAlso group.Any(Function(item) Get_Note_Identity(item.xdata)?.Contains("_RISING_LOW_IM_") = True) Then
            Dim steelY = group.OfType(Of cSTR_DrawingPolyline)().Max(Function(leader) leader.points.Last().Y)
            Dim glyphs = group.Where(Function(item) TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle)
            Return glyphs.Min(Function(item) CDec(Get_Note_Bounds(item).Top)) - steelY
        End If
        Dim segments = molRender.List_Segment_Top
        If layer = ENUM_Beam_Bar_Layer.BOTTOM Then segments = molRender.List_Segment_Bottom
        segments = New List(Of cSTR_RCB_Segment)(segments)
        For Each region In molRender.List_Region_Support
            For index As Integer = 0 To region.Count - 1
                segments.Add(New cSTR_RCB_Segment With {.StartPoint = region(index), .EndPoint = region((index + 1) Mod region.Count)})
            Next
        Next
        Dim minimumGap As Decimal = Decimal.MaxValue
        For Each item In group
            If Not TypeOf item Is cSTR_DrawingText AndAlso Not TypeOf item Is cSTR_DrawingCircle Then Continue For
            Dim bounds = Get_Note_Bounds(item)
            If bounds.IsEmpty Then Continue For
            Dim hasBoundary As Boolean = False
            For Each segment In segments
                Dim leftX As Decimal = Math.Max(CDec(bounds.Left), Math.Min(segment.StartPoint.X, segment.EndPoint.X))
                Dim rightX As Decimal = Math.Min(CDec(bounds.Right), Math.Max(segment.StartPoint.X, segment.EndPoint.X))
                If rightX < leftX Then Continue For
                Dim line As New cSTR_Line(segment.StartPoint, segment.EndPoint)
                Dim firstY As Decimal = segment.StartPoint.Y
                Dim lastY As Decimal = segment.EndPoint.Y
                If Math.Abs(segment.EndPoint.X - segment.StartPoint.X) > 0.001D Then
                    firstY = line.Get_Y_by_X(leftX)
                    lastY = line.Get_Y_by_X(rightX)
                End If
                Dim gap As Decimal
                If layer = ENUM_Beam_Bar_Layer.TOP Then
                    gap = CDec(bounds.Top) - Math.Max(firstY, lastY)
                Else
                    gap = Math.Min(firstY, lastY) - CDec(bounds.Bottom)
                End If
                minimumGap = Math.Min(minimumGap, gap)
                hasBoundary = True
            Next
            If Not hasBoundary Then
                Dim faceY As Decimal = Get_Local_Beam_Face(CDec(bounds.Left + bounds.Width / 2D), layer)
                If layer = ENUM_Beam_Bar_Layer.TOP Then
                    minimumGap = Math.Min(minimumGap, CDec(bounds.Top) - faceY)
                Else
                    minimumGap = Math.Min(minimumGap, faceY - CDec(bounds.Bottom))
                End If
            End If
        Next
        If layer = ENUM_Beam_Bar_Layer.BOTTOM AndAlso SYS_ConfigBeam IsNot Nothing AndAlso SYS_ConfigBeam.IsFoundationBeam AndAlso minimumGap <> Decimal.MaxValue Then
            minimumGap -= Math.Max(0, kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_LotMong_T1)
        End If
        Return minimumGap
    End Function

    ''' <summary>Chỉ kiểm tra X điểm đặt tại chỗ nối đoạn ngang và đường dẫn thuộc chiều dài mảnh thép, dung sai 0,001 mm. Text/vòng và phần đường dẫn có thể vượt hai đầu thanh; không sửa cụm hoặc hình học thép.</summary>
    Private Shared Function Draw_IM_Notes_Ex_Point_Within_Steel(group As KCS_DrawingObjectData, offsetX As Decimal, steelStartX As Decimal, steelEndX As Decimal) As Boolean
        Dim hasAnchor As Boolean = False
        For Each item As cSTR_DrawingObject In group
            Dim points = Layout_Notes_Ex_Points(item)
            If points Is Nothing OrElse points.Count < 3 Then Continue For
            hasAnchor = True
            Dim anchorX As Decimal = points(1).X + offsetX
            If anchorX < steelStartX - 0.001D OrElse anchorX > steelEndX + 0.001D Then
                Return False
            End If
        Next
        Return hasAnchor
    End Function

    ''' <summary>Chỉ nhận độ dịch X khi chân chỉ của mỗi hàng vẫn nằm trên thân thép cùng Y, thông tin và số hiệu mảnh; không sửa thép hoặc bù Y để ép tránh va chạm.</summary>
    Private Shared Function Draw_IM_Notes_Ex_Can_Move_Group(layer As ENUM_Beam_Bar_Layer, locations As List(Of ENUM_Beam_Bar_Loc), barIds As List(Of Integer), targets As List(Of cSTR_Point), captions As List(Of String), marks As List(Of String), offsetX As Decimal, Optional horizontalOnly As Boolean = False, Optional pieceIndexes As List(Of Integer) = Nothing, Optional allowBodySlope As Boolean = False) As Boolean
        For rowIndex As Integer = 0 To targets.Count - 1
            Dim barId As Integer = barIds(rowIndex)
            Dim target As cSTR_Point = Nothing
            Dim info As cSTR_BAR_INFO = Nothing
            Dim mark As String = Nothing
            Dim foundBarId As Integer = -1
            Dim requiredPiece As Integer = -1
            If pieceIndexes IsNot Nothing Then requiredPiece = pieceIndexes(rowIndex)
            If Not Draw_IM_Notes_Ex_Find_Piece(layer, locations(rowIndex), targets(rowIndex).X + offsetX, barId, target, info, mark, foundBarId, horizontalOnly, requiredPiece) Then
                Return False
            End If
            If (Not allowBodySlope AndAlso Math.Abs(target.Y - targets(rowIndex).Y) > 0.001D) OrElse mark <> marks(rowIndex) Then
                Return False
            End If
            If kcs_common.clsFunc.Return_Bar_Notes_N_Fi(info.N, info.Fi) <> captions(rowIndex) Then
                Return False
            End If
        Next
        Return True
    End Function
#End Region

#Region "05 - Bo tri va tranh va cham"
    ''' <summary>Dời riêng chữ/vạch mặt cắt theo chiều đứng khi va cụm ghi chú; giữ trạm X, cỡ chữ, số mặt cắt và model. Tính lại bounds sau mỗi lần dịch, kể cả với DIM thật và các ký hiệu đã đặt.</summary>
    Friend Shared Function Layout_Section_Labels(drawing As KCS_DrawingObjectData, msg_error As List(Of String), Optional editedSpan As Integer? = Nothing, Optional previous As KCS_DrawingObjectData = Nothing) As Boolean
        Return Layout_Section_Labels_Ex_With_Scale(drawing, SYS_Config_Settings.DrawScale, msg_error, editedSpan, previous)
    End Function

    ''' <summary>Bố trí chữ/vạch mặt cắt bằng cùng lõi sau khi DIM dịch hàng; nhận tỷ lệ tường minh từ pipeline, giữ trạm X, nội dung, cỡ chữ và nguồn model.</summary>
    Friend Shared Function Layout_Section_Labels_Ex_With_Scale(drawing As KCS_DrawingObjectData, scale As Integer, msg_error As List(Of String), Optional editedSpan As Integer? = Nothing, Optional previous As KCS_DrawingObjectData = Nothing) As Boolean
        msg_error.Clear()
        Dim labels = drawing.OfType(Of cSTR_DrawingText)().Where(Function(item) item.xdata IsNot Nothing AndAlso Get_Note_Identity(item.xdata).StartsWith("RCB_SECTION_LABEL_", StringComparison.Ordinal)).ToList()
        Dim fixedObjects As New KCS_DrawingObjectData()
        Dim noteGroups = drawing.Where(Function(item) item.xdata IsNot Nothing AndAlso Get_Note_Identity(item.xdata).Contains("_NOTE_")).GroupBy(Function(item) item.xdata).ToList()
        Dim obstacles As New List(Of Rect)()
        For Each group In noteGroups
            obstacles.AddRange(Draw_IM_Notes_Ex_Get_Bounds(group, True))
        Next
        For Each item In drawing
            Dim identity = Get_Note_Identity(item.xdata)
            If identity Is Nothing Then identity = String.Empty
            If identity.StartsWith("RCB_SECTION_LABEL_", StringComparison.Ordinal) OrElse identity.Contains("_NOTE_") OrElse identity.StartsWith("RCB_AXIS_", StringComparison.Ordinal) Then Continue For
            If TypeOf item Is cSTR_DrawingDIM OrElse TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle Then fixedObjects.Add(item)
        Next
        obstacles.AddRange(Draw_IM_Notes_Ex_Get_Bounds(clsRCB_DrawingXData.Create_Preview_Drawing(fixedObjects)))
        Dim gap As Decimal = Get_TextHeight(scale) * 0.2D
        Dim left As Decimal = Decimal.MinValue
        Dim right As Decimal = Decimal.MaxValue
        If editedSpan.HasValue Then
            left = clsFunc_RCB.Get_Span_Start_X(SYS_ConfigBeam, editedSpan.Value)
            right = left + SYS_ConfigBeam.List_Beam(editedSpan.Value).Length
            labels = labels.OrderBy(Function(item) item.insertPoint.X >= left AndAlso item.insertPoint.X < right).ToList()
        End If
        For Each label In labels
            Dim ticks = drawing.OfType(Of cSTR_DrawingLine)().Where(Function(item) Get_Note_Identity(item.xdata) = Get_Note_Identity(label.xdata) AndAlso Math.Abs(item.start_point.X - label.insertPoint.X - 0.25D * CDec(label.height)) < 0.001D).ToList()
            Dim tick = ticks.OrderBy(Function(item) Math.Abs(item.start_point.Y - label.insertPoint.Y)).FirstOrDefault()
            If tick Is Nothing Then
                msg_error.Add("Thiếu vạch định vị mặt cắt " & label.text_string & ".")
                Return False
            End If
            Dim group As New KCS_DrawingObjectData From {tick, label}
            If editedSpan.HasValue AndAlso (tick.start_point.X < left OrElse tick.start_point.X >= right) Then
                Dim original = previous.OfType(Of cSTR_DrawingText)().FirstOrDefault(
                    Function(item) item.layer = label.layer AndAlso item.vAlign = label.vAlign AndAlso item.insertPoint.X = label.insertPoint.X AndAlso
                        If(Get_Note_Identity(item.xdata), String.Empty).StartsWith("RCB_SECTION_LABEL_", StringComparison.Ordinal))
                If original IsNot Nothing Then
                    clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(group, New cSTR_Point(0D, original.insertPoint.Y - label.insertPoint.Y))
                End If
                obstacles.Add(Draw_IM_Notes_Ex_Get_Bounds(group, True).Single())
                Continue For
            End If
            Dim direction As Decimal = Math.Sign(tick.end_point.Y - tick.start_point.Y)
            For attempt As Integer = 0 To obstacles.Count
                Dim bounds = Draw_IM_Notes_Ex_Get_Bounds(group, True).Single()
                Dim conflicts = obstacles.Where(Function(item) item.IntersectsWith(bounds)).ToList()
                If conflicts.Count = 0 Then
                    obstacles.Add(bounds)
                    Exit For
                End If
                Dim offsetY As Decimal
                If direction > 0D Then
                    offsetY = CDec(conflicts.Max(Function(item) item.Bottom) - bounds.Top) + gap
                Else
                    offsetY = CDec(conflicts.Min(Function(item) item.Top) - bounds.Bottom) - gap
                End If
                clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(group, New cSTR_Point(0D, offsetY))
                If attempt = obstacles.Count Then
                    obstacles.Add(Draw_IM_Notes_Ex_Get_Bounds(group, True).Single())
                    Exit For
                End If
            Next
        Next
        Return True
    End Function

    ''' <summary>Bố trí chống phình khi bật ghi chú hoặc thuộc chín mẫu dầm đơn giản; không sinh thêm nhóm ghi chú khác.</summary>
    Friend Shared Function Layout_Notes(drawing As KCS_DrawingObjectData, msg_error As List(Of String), Optional editedSpan As Integer? = Nothing) As Boolean
        msg_error.Clear()
        If Not clsRCB_QuickBeamEntry.Requires_Full_Rebar_Notes(SYS_ConfigBeam) AndAlso SYS_Config_Settings IsNot Nothing AndAlso SYS_Config_Settings.Misc IsNot Nothing AndAlso Not SYS_Config_Settings.Misc.ShowMiddleBarNotes Then
            Return True
        End If
        Return Layout_Notes_Ex_Try_Layout(drawing, msg_error, editedSpan)
    End Function

    ''' <summary>
    ''' Kiểm tra ghi chú chống phình đã đặt tại trung điểm. Chỉ tìm cột hoặc cao độ khác khi ghi chú vướng.
    ''' </summary>
    Private Shared Function Layout_Notes_Ex_Try_Layout(drawing As KCS_DrawingObjectData, msg_error As List(Of String), editedSpan As Integer?) As Boolean
        msg_error.Clear()
        Dim rows As New List(Of KCS_DrawingObjectData)()
        Dim currentRow As KCS_DrawingObjectData = Nothing
        Dim noteObjects As New HashSet(Of cSTR_DrawingObject)()
        For Each item In drawing
            Dim identity As String = item.xdata
            If String.IsNullOrEmpty(identity) OrElse Not identity.StartsWith("RCB_MIDDLE_BAR_NOTE_", StringComparison.Ordinal) Then
                Continue For
            End If
            If editedSpan.HasValue AndAlso Get_Note_Span(item) <> editedSpan.Value Then Continue For
            Dim points = Layout_Notes_Ex_Points(item)
            If points IsNot Nothing AndAlso points.Count >= 3 Then
                currentRow = New KCS_DrawingObjectData()
                rows.Add(currentRow)
            End If
            If currentRow IsNot Nothing Then
                currentRow.Add(item)
                noteObjects.Add(item)
            End If
        Next
        If rows.Count = 0 Then
            Return True
        End If
        Dim fixedDrawing As New KCS_DrawingObjectData()
        For Each item In drawing
            If noteObjects.Contains(item) Then
                Continue For
            End If
            If Not String.IsNullOrEmpty(item.xdata) AndAlso item.xdata.StartsWith("RCB_SECTION_LABEL_", StringComparison.Ordinal) Then
                Continue For
            End If
            fixedDrawing.Add(item)
        Next
        Dim preview = clsRCB_DrawingXData.Create_Preview_Drawing(fixedDrawing)
        Dim fixedGlyphs As New List(Of Rect)()
        Dim reserved As New List(Of Rect)()
        For Each item In preview
            If TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle Then
                Dim bounds = Get_Note_Bounds(item)
                If Not bounds.IsEmpty Then
                    fixedGlyphs.Add(bounds)
                    reserved.Add(bounds)
                End If
            ElseIf item.layer = ENUM_DrawingObjectLayer.DIM OrElse item.layer = ENUM_DrawingObjectLayer.AXIS OrElse item.layer = ENUM_DrawingObjectLayer.CHI Then
                Dim points = Layout_Notes_Ex_Points(item)
                If points IsNot Nothing Then
                    For index As Integer = 1 To points.Count - 1
                        Dim bounds As New Rect(New Point(points(index - 1).X, points(index - 1).Y), New Point(points(index).X, points(index).Y))
                        bounds.Inflate(0.01, 0.01)
                        reserved.Add(bounds)
                    Next
                End If
            End If
        Next
        Dim placedGlyphs As New List(Of Rect)()
        Dim placedRoutes As New List(Of List(Of cSTR_Point))()
        Dim plannedRoutes As New Dictionary(Of cSTR_DrawingObject, List(Of cSTR_Point))()
        Dim shifts As New Dictionary(Of cSTR_DrawingObject, cSTR_Point)()
        Dim stickShifts As New Dictionary(Of cSTR_DrawingLine, Decimal)()
        Dim steelByIdentity = drawing.OfType(Of cSTR_DrawingLine)().
            Where(Function(line) line.xdata IsNot Nothing AndAlso line.xdata.StartsWith("RCB_MIDDLE_BAR_", StringComparison.Ordinal) AndAlso Not noteObjects.Contains(line)).
            ToLookup(Function(line) line.xdata, StringComparer.Ordinal)
        Dim height As Decimal = Get_TextHeight(SYS_Config_Settings.DrawScale)
        Dim gap As Decimal = 0.2D * height
        For Each direction As Decimal In New Decimal() {1D, -1D}
            Dim sideRows = rows.Where(Function(row) Math.Sign(Layout_Notes_Ex_Points(row(0))(0).Y - Layout_Notes_Ex_Points(row(0)).Last().Y) = direction).ToList()
            Dim orderedRows = sideRows.OrderBy(Function(row) Layout_Notes_Ex_Points(row(0)).Last().X).ThenBy(Function(row) -direction * Layout_Notes_Ex_Points(row(0)).Last().Y).ToList()
            For Each row In orderedRows
                Dim leader = row(0)
                Dim original = Layout_Notes_Ex_Points(leader)
                Dim originalTarget = original.Last()
                Dim circle = row.OfType(Of cSTR_DrawingCircle)().FirstOrDefault()
                Dim caption = row.OfType(Of cSTR_DrawingText)().FirstOrDefault(Function(item) item.vAlign = ENUM_TextVAlign.Bottom OrElse item.vAlign = ENUM_TextVAlign.Baseline)
                If caption Is Nothing Then
                    msg_error.Add("Ghi chú chống phình thiếu nội dung để bố trí: " & leader.xdata)
                    Return False
                End If
                Dim markBounds As Rect = Get_Note_Bounds(caption)
                If circle IsNot Nothing Then
                    markBounds = Get_Note_Bounds(circle)
                End If
                Dim originalGlyphs As New List(Of Rect) From {markBounds, Get_Note_Bounds(caption)}
                If Not Layout_Notes_Ex_Glyph_Collision(originalGlyphs, reserved, gap) AndAlso
                    Not Layout_Notes_Ex_Glyph_Collision(originalGlyphs, placedGlyphs, gap) AndAlso
                    Not placedRoutes.Any(Function(route) Layout_Notes_Ex_Route_Hits_Glyphs(route, originalGlyphs, gap)) AndAlso
                    Not Layout_Notes_Ex_Route_Hits_Glyphs(original, fixedGlyphs, gap) AndAlso
                    Not Layout_Notes_Ex_Route_Hits_Glyphs(original, placedGlyphs, gap) Then
                    placedGlyphs.AddRange(originalGlyphs)
                    placedRoutes.Add(original)
                    Continue For
                End If
                Dim baseY As Decimal = originalTarget.Y + 2D * height
                Dim bestScore As Decimal = Decimal.MaxValue
                Dim bestShift As cSTR_Point = Nothing
                Dim bestRoute As List(Of cSTR_Point) = Nothing
                Dim bestGlyphs As List(Of Rect) = Nothing
                Dim offsets As New List(Of Decimal)()
                Dim steelIdentity = leader.xdata.Replace("RCB_MIDDLE_BAR_NOTE_", "RCB_MIDDLE_BAR_")
                Dim steel = steelByIdentity(steelIdentity).FirstOrDefault(Function(line) line.start_point.Y = originalTarget.Y AndAlso line.end_point.Y = originalTarget.Y)
                offsets.Add(0D)
                If steel IsNot Nothing Then
                    Dim left = Math.Min(steel.start_point.X, steel.end_point.X)
                    Dim width = Math.Abs(steel.end_point.X - steel.start_point.X)
                    Dim fallbackX = left + Math.Min(4D * height, width / 4D)
                    If fallbackX <> originalTarget.X Then offsets.Add(fallbackX - originalTarget.X)
                End If
                For Each offsetX In offsets
                    Dim target As New cSTR_Point(originalTarget.X + offsetX, originalTarget.Y)
                    For band As Integer = 0 To 4
                        Dim shift As New cSTR_Point(offsetX, baseY + direction * band * 0.5D * height - original(0).Y)
                        Dim glyphs As New List(Of Rect)()
                        For Each bounds In originalGlyphs
                            bounds.Offset(shift.X, shift.Y)
                            glyphs.Add(bounds)
                        Next
                        If Layout_Notes_Ex_Glyph_Collision(glyphs, reserved, gap) OrElse Layout_Notes_Ex_Glyph_Collision(glyphs, placedGlyphs, gap) Then
                            Continue For
                        End If
                        If placedRoutes.Any(Function(existingRoute) Layout_Notes_Ex_Route_Hits_Glyphs(existingRoute, glyphs, gap)) Then
                            Continue For
                        End If
                        Dim shelf As New cSTR_Point(original(0).X + offsetX, original(0).Y + shift.Y)
                        If original(1).X > original(0).X Then
                            If target.X < glyphs(1).Right + gap Then
                                Continue For
                            End If
                        ElseIf target.X > glyphs(1).Left - gap Then
                            Continue For
                        End If
                        Dim route As New List(Of cSTR_Point) From {shelf, New cSTR_Point(target.X, shelf.Y), New cSTR_Point(target.X, target.Y)}
                        If Layout_Notes_Ex_Route_Hits_Glyphs(route, fixedGlyphs, gap) OrElse Layout_Notes_Ex_Route_Hits_Glyphs(route, placedGlyphs, gap) Then
                            Continue For
                        End If
                        Dim crossings = Layout_Notes_Ex_Count_Crossings(route, placedRoutes)
                        Dim score As Decimal = crossings * 10000D + band * 10D
                        If score < bestScore Then
                            bestScore = score
                            bestShift = shift
                            bestRoute = route
                            bestGlyphs = glyphs
                        End If
                        If bestScore < 10000D Then Exit For
                    Next
                    If bestScore < 10000D Then Exit For
                Next
                If bestRoute Is Nothing Then
                    placedGlyphs.AddRange(originalGlyphs)
                    placedRoutes.Add(original)
                    Continue For
                End If
                plannedRoutes.Add(leader, bestRoute)
                For Each item In row
                    If TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle Then
                        shifts.Add(item, bestShift)
                    ElseIf TypeOf item Is cSTR_DrawingLine AndAlso bestShift.X <> 0D Then
                        stickShifts.Add(DirectCast(item, cSTR_DrawingLine), bestShift.X)
                    End If
                Next
                placedGlyphs.AddRange(bestGlyphs)
                placedRoutes.Add(bestRoute)
            Next
        Next
        For Each entry In shifts
            If TypeOf entry.Key Is cSTR_DrawingText Then
                Dim text = DirectCast(entry.Key, cSTR_DrawingText)
                text.insertPoint = New cSTR_Point(text.insertPoint.X + entry.Value.X, text.insertPoint.Y + entry.Value.Y)
            Else
                Dim circle = DirectCast(entry.Key, cSTR_DrawingCircle)
                circle.center_point = New cSTR_Point(circle.center_point.X + entry.Value.X, circle.center_point.Y + entry.Value.Y)
            End If
        Next
        For Each entry In stickShifts
            Dim line = entry.Key
            line.start_point = New cSTR_Point(line.start_point.X + entry.Value, line.start_point.Y)
            line.end_point = New cSTR_Point(line.end_point.X + entry.Value, line.end_point.Y)
        Next
        For Each entry In plannedRoutes
            If TypeOf entry.Key Is cSTR_DrawingLeader Then
                DirectCast(entry.Key, cSTR_DrawingLeader).points = entry.Value
            Else
                DirectCast(entry.Key, cSTR_DrawingPolyline).points = entry.Value
            End If
        Next
        Return True
    End Function
#End Region

#Region "06 - Do chu va hinh hoc dung chung"
    ''' <summary>Lấy điểm đường dẫn/nét vẽ hiện có để đo bố cục; không sao chép hoặc chỉnh điểm cấu kiện.</summary>
    Private Shared Function Layout_Notes_Ex_Points(item As cSTR_DrawingObject) As List(Of cSTR_Point)
        If TypeOf item Is cSTR_DrawingLeader Then
            Return DirectCast(item, cSTR_DrawingLeader).points
        End If
        If TypeOf item Is cSTR_DrawingPolyline Then
            Return DirectCast(item, cSTR_DrawingPolyline).points
        End If
        If TypeOf item Is cSTR_DrawingLine Then
            Dim line = DirectCast(item, cSTR_DrawingLine)
            Return New List(Of cSTR_Point) From {line.start_point, line.end_point}
        End If
        Return Nothing
    End Function

    ''' <summary>Kiểm tra các khung chữ/vòng đã đo một lần, có khoảng hở trên giấy; không dựng lại font trong vòng tìm vị trí.</summary>
    Private Shared Function Layout_Notes_Ex_Glyph_Collision(candidates As List(Of Rect), occupied As List(Of Rect), gap As Decimal) As Boolean
        For Each bounds In candidates
            bounds.Inflate(gap, gap)
            If occupied.Any(Function(other) bounds.IntersectsWith(other)) Then
                Return True
            End If
        Next
        Return False
    End Function

    ''' <summary>Kiểm tra từng nhánh vuông góc của đường dẫn với khung chữ/vòng đã đo, không dùng hộp bao toàn tuyến.</summary>
    Private Shared Function Layout_Notes_Ex_Route_Hits_Glyphs(route As List(Of cSTR_Point), glyphs As List(Of Rect), gap As Decimal) As Boolean
        For index As Integer = 1 To route.Count - 1
            Dim bounds As New Rect(New Point(route(index - 1).X, route(index - 1).Y), New Point(route(index).X, route(index).Y))
            bounds.Inflate(gap, gap)
            If glyphs.Any(Function(other) bounds.IntersectsWith(other)) Then
                Return True
            End If
        Next
        Return False
    End Function

    ''' <summary>Chấm giao cắt và trùng nét giữa các tuyến bằng API đoạn thẳng dùng chung; ưu tiên tuyến ít giao cắt mà không làm mất ghi chú.</summary>
    Private Shared Function Layout_Notes_Ex_Count_Crossings(route As List(Of cSTR_Point), previous As List(Of List(Of cSTR_Point))) As Integer
        Dim count As Integer = 0
        For index As Integer = 1 To route.Count - 1
            Dim line As New cSTR_Line(route(index - 1), route(index))
            Dim bounds As New Rect(New Point(line.X1, line.Y1), New Point(line.X2, line.Y2))
            For Each other In previous
                For otherIndex As Integer = 1 To other.Count - 1
                    Dim otherLine As New cSTR_Line(other(otherIndex - 1), other(otherIndex))
                    Dim otherBounds As New Rect(New Point(otherLine.X1, otherLine.Y1), New Point(otherLine.X2, otherLine.Y2))
                    If bounds.IntersectsWith(otherBounds) AndAlso (line.Check_GiaoNhau(otherLine, False) OrElse line.Check_Line_OverLap(otherLine, True)) Then
                        count += 1
                    End If
                Next
            Next
        Next
        Return count
    End Function

    ''' <summary>
    ''' Lấy khung chữ theo hệ Y hướng lên của DrawingVisual; không đổi điểm chèn hay hình học đối tượng.
    ''' </summary>
    Friend Shared Function Get_Note_Bounds(item As cSTR_DrawingObject) As Rect
        Dim bounds = clsRCB_TextMeasure.Get_Bounds(item)
        If TypeOf item Is cSTR_DrawingText Then
            Dim text = DirectCast(item, cSTR_DrawingText)
            If Math.Abs(text.rotate) < 0.001D AndAlso Not bounds.IsEmpty Then
                bounds.Y = 2D * text.insertPoint.Y - bounds.Bottom
            End If
        End If
        Return bounds
    End Function

    ''' <summary>
    ''' Đặt đáy nét chữ thực cách đường ngang một khoảng trên giấy đã quy đổi; dùng đo chữ chung để xử lý cả ký tự có nét thòng.
    ''' </summary>
    Friend Shared Sub Set_Text_Gap(text As cSTR_DrawingText, shelfY As Decimal, gap As Decimal)
        Dim bounds = Get_Note_Bounds(text)
        If Not bounds.IsEmpty Then
            text.insertPoint.Y += shelfY + gap - CDec(bounds.Top)
        End If
    End Sub

    ''' <summary>
    ''' Nội suy cao độ mặt trên hoặc dưới dầm tại vị trí ghi chú; dùng giới hạn vùng dầm nếu không tìm được đoạn biên phù hợp.
    ''' </summary>
    Friend Shared Function Get_Local_Beam_Face(x As Decimal, layer As ENUM_Beam_Bar_Layer, Optional spanIndex As Integer = -1) As Decimal
        Dim segments = molRender.List_Segment_Top
        If layer = ENUM_Beam_Bar_Layer.BOTTOM Then
            segments = molRender.List_Segment_Bottom
        End If
        For Each segment In segments
            If spanIndex >= 0 AndAlso segment.region_id <> SYS_ConfigBeam.List_Beam(spanIndex).id Then
                Continue For
            End If
            Dim first = segment.StartPoint
            Dim last = segment.EndPoint
            If x < Math.Min(first.X, last.X) - 0.001 OrElse x > Math.Max(first.X, last.X) + 0.001 Then
                Continue For
            End If
            If Math.Abs(last.X - first.X) <= 0.001 Then
                Continue For
            End If
            Return first.Y + (x - first.X) * (last.Y - first.Y) / (last.X - first.X)
        Next
        Dim regionPoints As List(Of cSTR_Point)
        If spanIndex >= 0 Then
            regionPoints = molRender.List_Region_Beam(spanIndex)
        Else
            regionPoints = molRender.List_Region_Beam.SelectMany(Function(item) item).ToList()
        End If
        If layer = ENUM_Beam_Bar_Layer.TOP Then
            Return regionPoints.Max(Function(point) point.Y)
        End If
        Return regionPoints.Min(Function(point) point.Y)
    End Function
#End Region

#Region "07 - Ghi chu dai tren DIM lop 2"
    ''' <summary>Dựng một cụm ghi chú cho mỗi vùng đai chính trên DIM lớp 2 khi bật tùy chọn đường khoảng cách; căn giữa vùng, lấy số lượng vật lý và số hiệu đã cấp, không sửa model hoặc DIM.</summary>
    Friend Shared Function Draw_Stirrup_Notes(drawing As KCS_DrawingObjectData, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        If Not SYS_Config_Settings.Misc.StirrupNoteOnDimension Then
            Return True
        End If
        Dim dimensions = drawing.OfType(Of cSTR_DrawingDIM)().Where(Function(item) item.xdata = "RCB_DIM_STIRRUP").ToList()
        If dimensions.Count = 0 Then
            Return True
        End If
        Dim dimensionY As Decimal = dimensions(0).y1 - dimensions(0).dim_foot
        Dim stations = clsRCB_StirrupLayout.Get_Stations(SYS_ConfigBeam, molRender.List_Region_Beam, False)
        Dim notes As New KCS_DrawingObjectData()
        molRender_Span.RCB_Render_Ex_Stirrup_Dimensions_Ex_For_Each_Zone(
            Sub(spanIndex, zoneIndex, zone, startX, endX)
                If zone.Info Is Nothing OrElse zone.Info.Fi <= 0 OrElse zone.Info.A <= 0 OrElse String.IsNullOrWhiteSpace(zone.Info.SH) Then
                    msg_error.Add("Nhịp " & (spanIndex + 1).ToString(CultureInfo.InvariantCulture) & ", vùng đai " & (zoneIndex + 1).ToString(CultureInfo.InvariantCulture) & ": thiếu đường kính, bước hoặc số hiệu đai.")
                    Return
                End If
                Dim zoneStations = stations.Where(Function(station) station.SpanIndex = spanIndex AndAlso Object.ReferenceEquals(station.Zone, zone))
                Dim quantity As Integer = zoneStations.Count()
                Dim caption As String = kcs_common.clsFunc.Return_Bar_Notes_Fi_A(zone.Info.Fi, zone.Info.A)
                If SYS_Config_Settings.Misc.ShowStirrupQuantity Then
                    caption = kcs_common.clsFunc.Return_Bar_Notes_N_Fi_A(quantity, zone.Info.Fi, zone.Info.A)
                End If
                Dim identity As String = "RCB_STIRRUP_NOTE_" & spanIndex.ToString(CultureInfo.InvariantCulture) & "_" & zoneIndex.ToString(CultureInfo.InvariantCulture)
                Dim centerX As Decimal = (startX + endX) / 2D
                notes.AddRange(Draw_Stirrup_Notes_Ex_Draw_Note(zone.Info.SH, caption, centerX, dimensionY, identity))
            End Sub)
        If msg_error.Count > 0 Then
            Return False
        End If
        drawing.AddRange(notes)
        Return True
    End Function

    ''' <summary>Dựng trọn cụm vòng số hiệu và chữ đai, căn giữa theo X vùng; mép trên toàn cụm cách dưới đường DIM 1 mm trên giấy, không có đường dẫn hoặc stick vào thép.</summary>
    Private Shared Function Draw_Stirrup_Notes_Ex_Draw_Note(mark As String, caption As String, centerX As Decimal, dimensionY As Decimal, identity As String) As KCS_DrawingObjectData
        Dim drawScale As Integer = SYS_Config_Settings.DrawScale
        Dim textHeight As Decimal = Get_TextHeight(drawScale)
        Dim notes = molRender.Draw_Rebar_Note(String.Empty, caption, Nothing, New cSTR_Point(0D, 0D), False, False, identity)
        Dim captionBounds As Rect = Get_Note_Bounds(notes(0))
        Dim markRadius As Decimal = molRender.Draw_Rebar_Note_Ex_Get_Mark_Radius(textHeight)
        Dim markX As Decimal = CDec(captionBounds.Left) - 0.4D * textHeight - markRadius
        notes.Add_Circle(markX, 0D, markRadius, ENUM_DrawingObjectLayer.SOTHEP_CIRCLE)
        Dim markText = notes.Add_Text(New cSTR_Point(markX, 0D), mark, textHeight, 0, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.SOTHEP_TEXT)
        markText.width_factor = SYS_KCS_CONFIG_Text_WidthFactor
        Dim bounds As Rect = Rect.Empty
        For Each item As cSTR_DrawingObject In notes
            item.xdata = identity
            item.is_ForSelectObject = False
            bounds.Union(Get_Note_Bounds(item))
        Next
        Dim offsetX As Decimal = centerX - CDec(bounds.Left + bounds.Width / 2D)
        Dim offsetY As Decimal = dimensionY - drawScale - CDec(bounds.Bottom)
        clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(notes, New cSTR_Point(offsetX, offsetY))
        Return notes
    End Function
#End Region

#Region "08 - Tuong tac text va vong so hieu"
    ''' <summary>Tạo vùng nhận click vô hình chỉ trong Designer từ text/vòng đã gắn đúng thanh/mảnh; giữ XData ghi chú và không sửa đối tượng nguồn.</summary>
    Friend Shared Function Create_Note_Pick_Regions(drawing As IEnumerable(Of cSTR_DrawingObject)) As KCS_DrawingObjectData
        Return Create_Note_Highlights_Ex_Build_Regions(drawing, Nothing, True)
    End Function

    ''' <summary>Tạo nền đỏ nhạt với viền trắng nét đứt phía sau text/vòng của đúng thanh/mảnh đang chọn hoặc hover; không bao đường dẫn/stick và không làm đổi màu hay hình học nguồn.</summary>
    Friend Shared Function Create_Note_Highlights(drawing As IEnumerable(Of cSTR_DrawingObject), identities As IEnumerable(Of cSTR_DrawingObject_IndentifyData)) As KCS_DrawingObjectData
        Return Create_Note_Highlights_Ex_Build_Regions(drawing, identities, False)
    End Function

    ''' <summary>Đo và ghép khung bao theo từng dòng ghi chú và mã thanh/mảnh; vùng pick vô hình có metadata, nền đỏ nhạt viền trắng nét đứt không tham gia chọn. Dùng hệ tọa độ mô hình mm.</summary>
    Private Shared Function Create_Note_Highlights_Ex_Build_Regions(drawing As IEnumerable(Of cSTR_DrawingObject), identities As IEnumerable(Of cSTR_DrawingObject_IndentifyData), isPickRegion As Boolean) As KCS_DrawingObjectData
        Dim result As New KCS_DrawingObjectData()
        Dim selectedKeys As New HashSet(Of String)(StringComparer.Ordinal)
        If identities IsNot Nothing Then
            For Each identity In identities
                If identity IsNot Nothing AndAlso identity.object_type = ENUM_ElementType.Slab_Rebar_Top Then
                    selectedKeys.Add(identity.object_id.ToString(CultureInfo.InvariantCulture) & ":" & identity.object_part_id.ToString(CultureInfo.InvariantCulture))
                End If
            Next
        End If
        Dim glyphs = drawing.Where(Function(item) Create_Note_Highlights_Ex_Is_Glyph(item)).ToList()
        Dim rows = glyphs.GroupBy(Function(item) item.xdata & ":" & item.indentify_data.object_id.ToString(CultureInfo.InvariantCulture) & ":" & item.indentify_data.object_part_id.ToString(CultureInfo.InvariantCulture))
        For Each row In rows
            Dim identity = row.First().indentify_data
            Dim key = identity.object_id.ToString(CultureInfo.InvariantCulture) & ":" & identity.object_part_id.ToString(CultureInfo.InvariantCulture)
            If Not isPickRegion AndAlso Not selectedKeys.Contains(key) Then Continue For
            Dim bounds As Rect = Rect.Empty
            For Each glyph In row
                bounds.Union(Get_Note_Bounds(glyph))
            Next
            If bounds.IsEmpty Then Continue For
            Dim padding As Double = 0.1D * Get_TextHeight(SYS_Config_Settings.DrawScale)
            bounds.Inflate(padding, 0D)
            Dim region As New cSTR_DrawingPolygon()
            region.points = New List(Of cSTR_Point) From {
                New cSTR_Point(bounds.Left, bounds.Top), New cSTR_Point(bounds.Right, bounds.Top),
                New cSTR_Point(bounds.Right, bounds.Bottom), New cSTR_Point(bounds.Left, bounds.Bottom)}
            region.layer = ENUM_DrawingObjectLayer.CHI
            region.suppress_stroke = True
            region.is_ForSelectObject = isPickRegion
            If isPickRegion Then
                region.xdata = "RCB_NOTE_PICK_" & row.Key
                region.fill_brush = ENUM_Color.None
                region.indentify_data = JSON_Make_Copy(identity)
                region.order_id = -10
            Else
                region.xdata = "RCB_NOTE_HIGHLIGHT_" & row.Key
                region.fill_brush = ENUM_Color.Red
                region.opacity = 0.12D
                region.suppress_stroke = False
                region.stroke_color = ENUM_Color.White
                region.line_type = ENUM_LineType.Hidden
                region.order_id = -11
            End If
            result.Add(region)
        Next
        Return result
    End Function

    ''' <summary>Chỉ nhận text/vòng của ghi chú thép dọc I/M/K/K3 có metadata thanh/mảnh; bỏ làn, DIM, đường dẫn và các nhóm chưa có luồng chọn thanh.</summary>
    Private Shared Function Create_Note_Highlights_Ex_Is_Glyph(item As cSTR_DrawingObject) As Boolean
        If Not TypeOf item Is cSTR_DrawingText AndAlso Not TypeOf item Is cSTR_DrawingCircle Then Return False
        If item.indentify_data Is Nothing OrElse item.indentify_data.object_type <> ENUM_ElementType.Slab_Rebar_Top Then Return False
        Return Is_Draggable_Note_Identity(item.xdata)
    End Function

    ''' <summary>Nhận định danh hàng ghi chú I/M/K/K3 có thể kéo để tách vector của hàng khỏi nền bản vẽ.</summary>
    Friend Shared Function Is_Draggable_Note_Identity(identity As String) As Boolean
        If String.IsNullOrEmpty(identity) Then Return False
        Return identity.StartsWith("RCB_TOP_IM_NOTE_", StringComparison.Ordinal) OrElse identity.StartsWith("RCB_BOTTOM_IM_NOTE_", StringComparison.Ordinal) OrElse
            identity.StartsWith("RCB_TOP_KK3_NOTE_", StringComparison.Ordinal) OrElse identity.StartsWith("RCB_BOTTOM_KK3_NOTE_", StringComparison.Ordinal)
    End Function
#End Region

#Region "09 - Keo va ghi nho vi tri ghi chu"
    ''' <summary>Phân biệt vị trí kéo đã kiểm tra trên bản vẽ hoàn chỉnh với vị trí thủ công cũ dùng trong bước bố trí.</summary>
    Friend Const Local_Note_Position_Prefix As String = "LOCAL:"

    ''' <summary>Giữ vùng dành cho ký hiệu mặt cắt ngoài bao cụm, kể cả khi ký hiệu nằm giữa các nét mà không chạm trực tiếp.</summary>
    Friend Shared Function Clears_Section_Labels(group As KCS_DrawingObjectData, obstacles As KCS_DrawingObjectData) As Boolean
        Dim labels = obstacles.Where(Function(item)
                                         Dim detail = Get_Note_Identity(item.xdata)
                                         Return detail IsNot Nothing AndAlso detail.StartsWith("RCB_SECTION_LABEL_", StringComparison.Ordinal)
                                     End Function)
        Return Draw_IM_Notes_Ex_Get_Overlap(Draw_IM_Notes_Ex_Get_Bounds(group, True), Draw_IM_Notes_Ex_Get_Bounds(labels), 0D) = 0D
    End Function

    ''' <summary>Lấy các hàng thành viên từ khóa vị trí đã lưu; khóa đầy đủ còn được so lại với ID thanh/mảnh khi dựng.</summary>
    Friend Shared Function Get_Local_Note_Rows(key As String) As IEnumerable(Of String)
        Return key.Substring(Local_Note_Position_Prefix.Length).Split("|"c).Select(Function(row) row.Split("@"c)(0))
    End Function

    ''' <summary>Thay đúng primitive của cụm bằng vị trí mới, giữ thứ tự và ID bản vẽ gốc kể cả khi đảo chiều chữ/vòng.</summary>
    Friend Shared Function Replace_Local_Note_Rows(drawing As KCS_DrawingObjectData, groups As IEnumerable(Of KCS_DrawingObjectData)) As KCS_DrawingObjectData
        Dim rows = groups.SelectMany(Function(group) group).ToLookup(Function(item) Get_Note_Identity(item.xdata))
        Dim originals = drawing.Where(Function(item) rows.Contains(Get_Note_Identity(item.xdata))).ToLookup(Function(item) Get_Note_Identity(item.xdata))
        Dim replacements As New Dictionary(Of cSTR_DrawingObject, cSTR_DrawingObject)()
        For Each row In rows
            Dim available = originals(row.Key).GroupBy(Function(item) item.type).ToDictionary(Function(items) items.Key, Function(items) New Queue(Of cSTR_DrawingObject)(items))
            For Each item In row
                Dim matching As Queue(Of cSTR_DrawingObject) = Nothing
                If Not available.TryGetValue(item.type, matching) OrElse matching.Count = 0 Then Throw New InvalidOperationException("Cụm ghi chú đã đổi cấu trúc.")
                Dim original = matching.Dequeue()
                item.id = original.id
                replacements.Add(original, item)
            Next
            If available.Values.Any(Function(items) items.Count > 0) Then Throw New InvalidOperationException("Cụm ghi chú đã đổi cấu trúc.")
        Next
        Dim result As New KCS_DrawingObjectData()
        For Each item In drawing
            Dim replacement As cSTR_DrawingObject = Nothing
            If Not replacements.TryGetValue(item, replacement) Then replacement = item
            result.Add(replacement)
        Next
        Return result
    End Function

    ''' <summary>Áp lại vị trí kéo sau bố trí toàn dầm và bỏ các hàng đã xóa. Với K/K3 dưới Type3 giật lên, bỏ qua vị trí một hàng cũ nếu hàng đó nay đã thuộc cụm.</summary>
    Friend Shared Function Apply_Manual_Note_Edits(drawing As KCS_DrawingObjectData, cache As clsRCB_DesignerCache, Optional editedSpan As Integer? = Nothing) As KCS_DrawingObjectData
        Dim deletedRows = SYS_ConfigBeam.DeletedRebarNoteRows
        Dim positions = SYS_ConfigBeam.RebarNotePositions
        If positions Is Nothing Then Return Remove_Deleted_Note_Rows(drawing, deletedRows)
        Dim localPositions = positions.Where(Function(entry) entry.Key.StartsWith(Local_Note_Position_Prefix, StringComparison.Ordinal)).ToList()
        If localPositions.Count = 0 Then Return Remove_Deleted_Note_Rows(drawing, deletedRows)
        Dim rows = drawing.Where(Function(item) Is_Draggable_Note_Identity(Get_Note_Identity(item.xdata))).ToLookup(Function(item) Get_Note_Identity(item.xdata))
        Dim candidates As New List(Of KCS_DrawingObjectData)()
        Dim usedRows As New HashSet(Of String)(StringComparer.Ordinal)
        Dim errors As New List(Of String)()
        Dim risingStations As List(Of Decimal) = Nothing
        Dim hasRisingFirstSpan As Boolean = clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(SYS_ConfigBeam, 0, risingStations)
        For Each entry In localPositions
            Dim identities = Get_Local_Note_Rows(entry.Key).ToList()
            If identities.Any(Function(identity) usedRows.Contains(identity)) Then Continue For
            Dim group As New KCS_DrawingObjectData()
            For Each identity In identities
                group.AddRange(rows(identity))
            Next
            If group.Count = 0 OrElse Local_Note_Position_Prefix & Try_Move_Note_Ex_Get_Key(group) <> entry.Key Then Continue For
            If editedSpan.HasValue AndAlso Get_Note_Span(group(0)) <> editedSpan.Value Then Continue For
            If hasRisingFirstSpan AndAlso identities.Count = 1 AndAlso identities(0).StartsWith("RCB_BOTTOM_KK3_NOTE_0_", StringComparison.Ordinal) Then
                Dim currentGroup = Try_Move_Note_Ex_Get_Group(drawing, identities(0))
                If currentGroup.Count > group.Count Then Continue For
            End If
            Dim side As Boolean
            If SYS_ConfigBeam.RebarNoteLeftSides Is Nothing OrElse Not SYS_ConfigBeam.RebarNoteLeftSides.TryGetValue(entry.Key, side) Then Continue For
            Dim requestedSide As Nullable(Of Boolean) = Nothing
            If side <> Is_Note_Left_Side(group) Then requestedSide = side
            Dim moved As KCS_DrawingObjectData = Nothing
            If Not Try_Place_Note_Drag(group, Get_Note_Identity(group(0).xdata), entry.Value, requestedSide, moved, errors) Then Continue For
            For Each row In moved.GroupBy(Function(item) Get_Note_Identity(item.xdata))
                If Not row.Select(Function(item) item.type).OrderBy(Function(type) type).SequenceEqual(rows(row.Key).Select(Function(item) item.type).OrderBy(Function(type) type)) Then
                    moved = Nothing
                    Exit For
                End If
            Next
            If moved Is Nothing Then Continue For
            candidates.Add(moved)
            usedRows.UnionWith(identities)
        Next
        If candidates.Count = 0 Then Return Remove_Deleted_Note_Rows(drawing, deletedRows)
        Dim scale = SYS_Config_Settings.DrawScale
        Dim renderer = If(cache Is Nothing, New clsRCB_PrimitiveClip(scale), cache.Create_Layout_Renderer(scale))
        Dim footprints As New Dictionary(Of cSTR_DrawingObject, Geometry)()
        While candidates.Count > 0
            Dim result = Replace_Local_Note_Rows(drawing, candidates)
            result = Remove_Deleted_Note_Rows(result, deletedRows)
            Dim rejected = candidates.RemoveAll(
                Function(group)
                    Dim visibleRows = Remove_Deleted_Note_Rows(group, deletedRows)
                    If visibleRows.Count = 0 Then Return False
                    Return Not clsRCB_SplitNotes.Fits_Edited_Note(visibleRows, result, scale, renderer, footprints)
                End Function)
            If rejected = 0 Then Return result
        End While
        Return Remove_Deleted_Note_Rows(drawing, deletedRows)
    End Function

    ''' <summary>Chỉ nhận khóa hàng ghi chú có metadata thanh/mảnh từ luồng chọn hiện có.</summary>
    Friend Shared Function Find_Note_Row_Key(drawing As KCS_DrawingObjectData, identity As String) As String
        If Not Is_Draggable_Note_Identity(identity) Then Return Nothing
        Dim glyph = drawing.FirstOrDefault(Function(item) Create_Note_Highlights_Ex_Is_Glyph(item) AndAlso Get_Note_Identity(item.xdata) = identity)
        If glyph Is Nothing Then Return Nothing
        Return Get_Note_Row_Key(glyph)
    End Function

    ''' <summary>Bỏ đúng các primitive của hàng đã xóa, giữ hình học và thứ tự của mọi hàng còn lại.</summary>
    Friend Shared Function Remove_Deleted_Note_Rows(drawing As KCS_DrawingObjectData, deletedRows As HashSet(Of String)) As KCS_DrawingObjectData
        If deletedRows Is Nothing OrElse deletedRows.Count = 0 Then Return drawing
        Dim identities As New HashSet(Of String)(StringComparer.Ordinal)
        For Each glyph In drawing
            If Not Create_Note_Highlights_Ex_Is_Glyph(glyph) Then Continue For
            Dim identity = Get_Note_Identity(glyph.xdata)
            If Not identities.Contains(identity) AndAlso deletedRows.Contains(Get_Note_Row_Key(glyph)) Then identities.Add(identity)
        Next
        If identities.Count = 0 Then Return drawing

        Dim result As New KCS_DrawingObjectData()
        result.AddRange(drawing.Where(Function(item) Not identities.Contains(Get_Note_Identity(item.xdata))))
        Return result
    End Function

    ''' <summary>Lấy phần định danh ghi chú, bỏ thông tin dầm sở hữu do preview ghép thêm; không sửa XData nguồn.</summary>
    Friend Shared Function Get_Note_Identity(xdata As String) As String
        Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
        Dim detail As String = Nothing
        clsRCB_DrawingXData.Try_Read_Beam_Owner(xdata, owner, detail)
        Return detail
    End Function

    ''' <summary>Nhận click vào chữ/vòng hoặc đường dẫn I/M/K/K3 theo mm mô hình; trả hàng và cột X hiện tại, không bắt các làn chọn hoặc ghi chú đai.</summary>
    Friend Shared Function Try_Pick_Note(drawing As KCS_DrawingObjectData, point As cSTR_Point, tolerance As Decimal, ByRef identity As String, ByRef anchorX As Decimal) As Boolean
        Return Try_Pick_Note_Ex_With_Bounds(drawing, point, tolerance, identity, anchorX, Nothing)
    End Function

    ''' <summary>Đo khung chữ/vòng hợp lệ một lần cho một đầu ra render chỉ đọc; caller thay cache khi nhận đầu ra mới, không dùng cho hình học đang kéo.</summary>
    Friend Shared Function Try_Pick_Note_Ex_Measure_Bounds(drawing As KCS_DrawingObjectData) As Dictionary(Of cSTR_DrawingObject, Rect)
        Dim result As New Dictionary(Of cSTR_DrawingObject, Rect)()
        For Each glyph In drawing.Where(Function(item) Create_Note_Highlights_Ex_Is_Glyph(item))
            result.Add(glyph, Get_Note_Bounds(glyph))
        Next
        Return result
    End Function

    ''' <summary>Dùng đúng thứ tự và phép dò glyph/đường dẫn hiện có, ưu tiên khung đã đo của cùng đối tượng nguồn; không đo chữ lại trong click thông thường.</summary>
    Friend Shared Function Try_Pick_Note_Ex_With_Bounds(drawing As KCS_DrawingObjectData, point As cSTR_Point, tolerance As Decimal, ByRef identity As String, ByRef anchorX As Decimal, glyphBounds As IDictionary(Of cSTR_DrawingObject, Rect)) As Boolean
        identity = Nothing
        anchorX = 0D
        Dim glyphs = drawing.Where(Function(item) Create_Note_Highlights_Ex_Is_Glyph(item)).Reverse().ToList()
        For Each glyph In glyphs
            Dim bounds As Rect
            If glyphBounds Is Nothing OrElse Not glyphBounds.TryGetValue(glyph, bounds) Then bounds = Get_Note_Bounds(glyph)
            bounds.Inflate(CDbl(tolerance), CDbl(tolerance))
            If bounds.Contains(CDbl(point.X), CDbl(point.Y)) Then
                identity = Get_Note_Identity(glyph.xdata)
                Exit For
            End If
        Next
        Dim leaders = drawing.OfType(Of cSTR_DrawingPolyline)().Where(Function(item) item.points.Count >= 3).ToList()
        If String.IsNullOrEmpty(identity) Then
            For Each leader In leaders
                Dim detail = Get_Note_Identity(leader.xdata)
                If Not glyphs.Any(Function(item) Get_Note_Identity(item.xdata) = detail) Then Continue For
                For index As Integer = 1 To leader.points.Count - 1
                    Dim segment As New cSTR_Line(leader.points(index - 1), leader.points(index))
                    Dim bounds As New Rect(New Point(segment.X1, segment.Y1), New Point(segment.X2, segment.Y2))
                    bounds.Inflate(CDbl(tolerance), CDbl(tolerance))
                    If bounds.Contains(CDbl(point.X), CDbl(point.Y)) AndAlso Helper_Math.Return_Khoang_Cach_Point_To_Line(point, segment) <= tolerance Then
                        identity = detail
                        Exit For
                    End If
                Next
                If Not String.IsNullOrEmpty(identity) Then Exit For
            Next
        End If
        If String.IsNullOrEmpty(identity) Then Return False
        Dim selectedIdentity As String = identity
        Dim selected = leaders.FirstOrDefault(Function(item) Get_Note_Identity(item.xdata) = selectedIdentity)
        If selected Is Nothing Then Return False
        anchorX = selected.points(1).X
        Return True
    End Function

    ''' <summary>Lấy các hàng thuộc cụm kéo I/M hoặc K/K3 theo khoảng hàng chữ, cùng cột và chân X; nhận cả vòng tiếp xúc từ bản vẽ cũ.</summary>
    Friend Shared Function Try_Move_Note_Ex_Get_Group(drawing As KCS_DrawingObjectData, identity As String) As KCS_DrawingObjectData
        Dim row = drawing.Where(Function(item) Get_Note_Identity(item.xdata) = identity).ToList()
        Dim result As New KCS_DrawingObjectData()
        result.AddRange(row)
        Dim isIM As Boolean = identity.Contains("_IM_NOTE_")
        If Not isIM AndAlso Not identity.Contains("_KK3_NOTE_") Then Return result
        Dim circle = row.OfType(Of cSTR_DrawingCircle)().FirstOrDefault()
        Dim leader = row.OfType(Of cSTR_DrawingPolyline)().FirstOrDefault()
        If circle Is Nothing OrElse leader Is Nothing Then Return result
        Dim prefix As String = "_KK3_NOTE_"
        Dim firstSuffix As String = "_K"
        Dim secondSuffix As String = "_K3"
        If isIM Then
            prefix = "_IM_NOTE_"
            firstSuffix = "_I"
            secondSuffix = "_M"
        End If
        Dim wantsSecond As Boolean = identity.EndsWith(firstSuffix, StringComparison.Ordinal)
        For Each other In drawing.OfType(Of cSTR_DrawingCircle)()
            Dim otherIdentity = Get_Note_Identity(other.xdata)
            If String.IsNullOrEmpty(otherIdentity) OrElse Not otherIdentity.Contains(prefix) Then Continue For
            If wantsSecond AndAlso Not otherIdentity.EndsWith(secondSuffix, StringComparison.Ordinal) Then Continue For
            If Not wantsSecond AndAlso Not otherIdentity.EndsWith(firstSuffix, StringComparison.Ordinal) Then Continue For
            If identity.StartsWith("RCB_TOP_", StringComparison.Ordinal) <> otherIdentity.StartsWith("RCB_TOP_", StringComparison.Ordinal) Then Continue For
            If identity.Split("_"c)(4) <> otherIdentity.Split("_"c)(4) Then Continue For
            If Math.Abs(circle.center_point.X - other.center_point.X) > 0.001D Then Continue For
            Dim otherRow = drawing.Where(Function(item) Get_Note_Identity(item.xdata) = otherIdentity).ToList()
            Dim rowSpacing As Decimal = CDec(circle.radius + other.radius)
            For Each caption In row.Concat(otherRow).OfType(Of cSTR_DrawingText)().Where(Function(item) item.hAlign <> ENUM_TextHAlign.Center)
                Dim shelfY As Decimal = circle.center_point.Y
                If Get_Note_Identity(caption.xdata) = otherIdentity Then shelfY = other.center_point.Y
                Dim captionGap As Decimal = CDec(Get_Note_Bounds(caption).Top) - shelfY
                rowSpacing = Math.Max(rowSpacing, molRender.Draw_Rebar_Note_Ex_Get_Row_Spacing(caption, captionGap))
            Next
            Dim distance As Decimal = Math.Abs(circle.center_point.Y - other.center_point.Y)
            Dim followsTextRows As Boolean = Math.Abs(distance - rowSpacing) <= 0.001D
            Dim hasTouchingCircles As Boolean = Math.Abs(CDbl(distance) - circle.radius - other.radius) <= 0.001D
            If Not followsTextRows AndAlso Not hasTouchingCircles Then Continue For
            Dim otherLeader = drawing.OfType(Of cSTR_DrawingPolyline)().FirstOrDefault(Function(item) Get_Note_Identity(item.xdata) = otherIdentity)
            If otherLeader Is Nothing OrElse Math.Abs(otherLeader.points(1).X - leader.points(1).X) > 0.001D Then Continue For
            If Math.Abs(otherLeader.points.Last().X - leader.points.Last().X) > 0.001D Then Continue For
            result.AddRange(otherRow)
            Exit For
        Next
        Return result
    End Function

    ''' <summary>Tạo khóa lưu vị trí từ định danh từng hàng và ID thanh/mảnh thực; không suy quan hệ chỉ từ số hiệu thép.</summary>
    Private Shared Function Try_Move_Note_Ex_Get_Key(group As KCS_DrawingObjectData) As String
        Dim keys As New List(Of String)()
        For Each row In group.GroupBy(Function(item) Get_Note_Identity(item.xdata))
            Dim glyph = row.FirstOrDefault(Function(item) Create_Note_Highlights_Ex_Is_Glyph(item))
            If glyph Is Nothing Then Return Nothing
            keys.Add(Get_Note_Row_Key(glyph))
        Next
        Return String.Join("|", keys.OrderBy(Function(value) value, StringComparer.Ordinal))
    End Function

    ''' <summary>Ghép định danh hàng với ID thanh/mảnh để phân biệt các ghi chú cùng số hiệu.</summary>
    Private Shared Function Get_Note_Row_Key(glyph As cSTR_DrawingObject) As String
        Dim part = glyph.indentify_data
        Return Get_Note_Identity(glyph.xdata) & "@" & part.object_id.ToString(CultureInfo.InvariantCulture) & ":" & part.object_part_id.ToString(CultureInfo.InvariantCulture)
    End Function

    ''' <summary>Kéo thủ công không kiểm tra chồng; giữ đúng 100 mm và giới hạn thép, không đổi chiều hiện tại.</summary>
    Friend Shared Function Try_Move_Note(drawing As KCS_DrawingObjectData, identity As String, anchorX As Decimal, ByRef moved As KCS_DrawingObjectData, ByRef positionKey As String, msg_error As List(Of String)) As Boolean
        Return Try_Move_Note_Ex_Build(drawing, identity, anchorX, Nothing, moved, positionKey, msg_error)
    End Function

    ''' <summary>Dựng vị trí và chiều thủ công dùng chung cho kéo, Space và khôi phục; không đo hoặc né va chạm ghi chú.</summary>
    Friend Shared Function Try_Place_Note(drawing As KCS_DrawingObjectData, identity As String, anchorX As Decimal, requestedSide As Nullable(Of Boolean), ByRef moved As KCS_DrawingObjectData, ByRef positionKey As String, msg_error As List(Of String)) As Boolean
        Return Try_Move_Note_Ex_Build(drawing, identity, anchorX, requestedSide, moved, positionKey, msg_error)
    End Function

    ''' <summary>Dựng preview từ cụm chỉ đọc đã xác định trong cùng lượt kéo, dùng cùng kiểm tra hình học như khi thả.</summary>
    Friend Shared Function Try_Place_Note_Drag(group As KCS_DrawingObjectData, identity As String, anchorX As Decimal, requestedSide As Nullable(Of Boolean), ByRef moved As KCS_DrawingObjectData, msg_error As List(Of String)) As Boolean
        Dim positionKey As String = Nothing
        Return Try_Move_Note_Ex_Build(Nothing, identity, anchorX, requestedSide, moved, positionKey, msg_error, dragGroup:=group)
    End Function

    ''' <summary>Đặt cụm trên phần thân mảnh còn thấy của đoạn chia; caller chọn các hàng hiện hữu, kiểm tra biên và va chạm. Không ép cụm con giữ lớp I/M đã nằm ngoài đoạn.</summary>
    Friend Shared Function Try_Place_Split_Note(drawing As KCS_DrawingObjectData, identity As String, anchorX As Decimal, isLeft As Boolean, ByRef moved As KCS_DrawingObjectData, msg_error As List(Of String)) As Boolean
        Dim positionKey As String = Nothing
        Return Try_Move_Note_Ex_Build(drawing, identity, anchorX, isLeft, moved, positionKey, msg_error, True)
    End Function

    ''' <summary>Giữ hàng gốc của cụm con khi đổi X qua biên xiên/bậc; dùng cùng phép đo khoảng hở bê tông, không dịch chân chỉ hoặc stick.</summary>
    Friend Shared Function Try_Place_Split_Note_Ex_Keep_Clearance(source As KCS_DrawingObjectData, candidate As KCS_DrawingObjectData) As KCS_DrawingObjectData
        Dim layer = ENUM_Beam_Bar_Layer.TOP
        If Get_Note_Identity(source.First().xdata).StartsWith("RCB_BOTTOM_", StringComparison.Ordinal) Then layer = ENUM_Beam_Bar_Layer.BOTTOM
        Dim clearance = Math.Max(100D, Draw_Bar_Notes_Ex_Get_Concrete_Clearance(source, layer))
        Return Draw_Bar_Notes_Ex_Create_Candidate(candidate, layer, 0D, clearance:=clearance)
    End Function

    ''' <summary>Lấy chiều thực của cụm từ vòng và cột đường dẫn, không suy theo cấu hình mặc định.</summary>
    Friend Shared Function Is_Note_Left_Side(group As KCS_DrawingObjectData) As Boolean
        Dim leader = group.OfType(Of cSTR_DrawingPolyline)().First()
        Dim circle = group.OfType(Of cSTR_DrawingCircle)().First()
        Return circle.center_point.X < leader.points(1).X
    End Function

    ''' <summary>Đảo chữ/vòng tại nguyên cột X, giữ chân, đúng 100 mm và giới hạn thép; không đổi vị trí để tránh chồng.</summary>
    Friend Shared Function Try_Flip_Note(drawing As KCS_DrawingObjectData, identity As String, ByRef moved As KCS_DrawingObjectData, ByRef positionKey As String, ByRef isLeft As Boolean, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        moved = Nothing
        positionKey = Nothing
        Dim source = Try_Move_Note_Ex_Get_Group(drawing, identity)
        Dim leader = source.OfType(Of cSTR_DrawingPolyline)().FirstOrDefault()
        If leader Is Nothing Then
            msg_error.Add("Ghi chú được chọn không còn tồn tại.")
            Return False
        End If
        isLeft = Not Is_Note_Left_Side(source)
        Return Try_Move_Note_Ex_Build(drawing, identity, leader.points(1).X, isLeft, moved, positionKey, msg_error, dragGroup:=source)
    End Function

    ''' <summary>Thử chiều đối diện ngay tại X chuột, kể cả khi chiều cũ đang vượt thép; chỉ nhận chiều mới nếu 100 mm/phạm vi mảnh vẫn hợp lệ.</summary>
    Friend Shared Function Try_Flip_Note_Ex_At_X(drawing As KCS_DrawingObjectData, identity As String, anchorX As Decimal, currentSide As Nullable(Of Boolean), ByRef moved As KCS_DrawingObjectData, ByRef positionKey As String, ByRef isLeft As Boolean, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        moved = Nothing
        positionKey = Nothing
        Dim source = Try_Move_Note_Ex_Get_Group(drawing, identity)
        If source.Count = 0 Then
            msg_error.Add("Không tìm thấy ghi chú để đổi chiều.")
            Return False
        End If
        If currentSide.HasValue Then
            isLeft = Not currentSide.Value
        Else
            isLeft = Not Is_Note_Left_Side(source)
        End If
        Return Try_Move_Note_Ex_Build(drawing, identity, anchorX, isLeft, moved, positionKey, msg_error)
    End Function
    ''' <summary>Dùng builder chung dựng lại mỗi hàng theo chiều yêu cầu, giữ số hiệu/nội dung/chân và metadata; M không có stick.</summary>
    Private Shared Function Try_Move_Note_Ex_Set_Direction(group As KCS_DrawingObjectData, isLeft As Boolean, layer As ENUM_Beam_Bar_Layer, isM As Boolean) As KCS_DrawingObjectData
        Dim result As New KCS_DrawingObjectData()
        For Each row In group.GroupBy(Function(item) Get_Note_Identity(item.xdata))
            Dim leader = row.OfType(Of cSTR_DrawingPolyline)().First()
            Dim texts = row.OfType(Of cSTR_DrawingText)().ToList()
            Dim markText = texts.First(Function(item) item.vAlign = ENUM_TextVAlign.Middle)
            Dim caption = texts.First(Function(item) item.vAlign <> ENUM_TextVAlign.Middle)
            Dim shelf = leader.points(1)
            Dim shelfLength As Decimal = Math.Abs(leader.points(0).X - shelf.X)
            Dim rebuilt = molRender.Draw_Rebar_Note(markText.text_string, caption.text_string, leader.points.Last(), New cSTR_Point(shelf.X, shelf.Y), isLeft, layer = ENUM_Beam_Bar_Layer.TOP, leader.xdata, shelfLength)
            Dim rebuiltLeader = rebuilt.OfType(Of cSTR_DrawingPolyline)().First()
            rebuiltLeader.points(1).X = shelf.X
            For Each item In rebuilt.ToList()
                If isM AndAlso TypeOf item Is cSTR_DrawingLine Then
                    rebuilt.Remove(item)
                ElseIf TypeOf item Is cSTR_DrawingText OrElse TypeOf item Is cSTR_DrawingCircle Then
                    item.indentify_data = JSON_Make_Copy(markText.indentify_data)
                End If
            Next
            result.AddRange(rebuilt)
        Next
        Return result
    End Function

    ''' <summary>Đọc X/chiều của đúng cụm đã chỉnh và tạo ứng viên; caller kiểm tra vùng ký hiệu mặt cắt trước khi nhận. Vị trí không còn hợp lệ theo mảnh thép trả False.</summary>
    Private Shared Function Try_Move_Note_Ex_Get_Saved(drawing As KCS_DrawingObjectData, identity As String, ByRef moved As KCS_DrawingObjectData) As Boolean
        moved = Nothing
        Dim group = Try_Move_Note_Ex_Get_Group(drawing, identity)
        Dim key = Try_Move_Note_Ex_Get_Key(group)
        If String.IsNullOrEmpty(key) Then Return False
        Dim leader = group.OfType(Of cSTR_DrawingPolyline)().FirstOrDefault()
        If leader Is Nothing Then Return False
        Dim anchorX As Decimal = leader.points(1).X
        Dim hasPosition As Boolean = False
        If SYS_ConfigBeam.RebarNotePositions IsNot Nothing Then hasPosition = SYS_ConfigBeam.RebarNotePositions.TryGetValue(key, anchorX)
        If Not hasPosition Then anchorX = leader.points(1).X
        Dim side As Boolean
        Dim hasSide As Boolean = False
        If SYS_ConfigBeam.RebarNoteLeftSides IsNot Nothing Then hasSide = SYS_ConfigBeam.RebarNoteLeftSides.TryGetValue(key, side)
        If Not hasPosition AndAlso Not hasSide Then Return False
        Dim requestedSide As Nullable(Of Boolean) = Nothing
        If hasSide Then requestedSide = side
        Dim resolvedKey As String = Nothing
        Dim msg_error As New List(Of String)()
        Return Try_Place_Note(drawing, identity, anchorX, requestedSide, moved, resolvedKey, msg_error)
    End Function
    ''' <summary>Giữ cụm I/M trong phần thân có đúng các lớp đang ghi khi kéo hoặc khôi phục; dùng cùng khoảng thân cắt theo nhịp của lượt dựng, không sửa dữ liệu lưu.</summary>
    Private Shared Function Try_Move_Note_Ex_Validate_IM_Interval(source As KCS_DrawingObjectData, identity As String, anchorX As Decimal, layer As ENUM_Beam_Bar_Layer, msg_error As List(Of String)) As Boolean
        If Not identity.Contains("_IM_NOTE_") OrElse identity.Contains("_HOOK_BAR_") Then Return True
        Dim parts = identity.Split("_"c)
        Dim spanIndex As Integer
        If parts.Length < 6 OrElse Not Integer.TryParse(parts(4), spanIndex) Then Return True
        If spanIndex < 0 OrElse spanIndex >= SYS_ConfigBeam.List_Beam.Count Then Return True
        Dim matchingBars = SYS_ConfigBeam.Design.Where(Function(bar) bar.Layer_ID = layer AndAlso (bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR OrElse bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR))
        Dim bars = matchingBars.ToList()
        Dim intervalsByBarId As Dictionary(Of Integer, List(Of cSTR_Line)) = Nothing
        If Not Draw_Bar_Notes_Ex_Collect_Intervals(bars, spanIndex, intervalsByBarId, msg_error) Then Return False
        For Each location As ENUM_Beam_Bar_Loc In New ENUM_Beam_Bar_Loc() {ENUM_Beam_Bar_Loc.I_BAR, ENUM_Beam_Bar_Loc.M_BAR}
            Dim suffix As String = "_" & location.ToString().Replace("_BAR", String.Empty)
            Dim hasRow As Boolean = source.Any(Function(item) Get_Note_Identity(item.xdata).EndsWith(suffix, StringComparison.Ordinal))
            Dim hasBody As Boolean = False
            For Each bar In bars
                If bar.Loc_ID <> location Then Continue For
                Dim intervals As List(Of cSTR_Line) = Nothing
                If Not intervalsByBarId.TryGetValue(bar.id, intervals) Then Continue For
                If intervals.Any(Function(interval) anchorX > interval.X1 + 0.001D AndAlso anchorX < interval.X2 - 0.001D) Then hasBody = True
            Next
            If hasRow <> hasBody Then
                msg_error.Add("Vị trí ghi chú phải nằm trong phần thân có đúng lớp I/M của cụm đang chọn.")
                Return False
            End If
        Next
        Return True
    End Function

    ''' <summary>Dựng bản sao tại cột X và chân đúng mảnh; thao tác thường cách bê tông 100 mm, chia giữ tầng gốc của cụm con. Móc M cũ giữ mũi chỉ khi kéo; chia trỏ vào thân còn thấy. Không sửa nguồn.</summary>
    Private Shared Function Try_Move_Note_Ex_Build(drawing As KCS_DrawingObjectData, identity As String, anchorX As Decimal, requestedSide As Nullable(Of Boolean), ByRef moved As KCS_DrawingObjectData, ByRef positionKey As String, msg_error As List(Of String), Optional splitBody As Boolean = False, Optional dragGroup As KCS_DrawingObjectData = Nothing) As Boolean
        msg_error.Clear()
        moved = Nothing
        positionKey = Nothing
        Try
            Dim source = If(dragGroup, Try_Move_Note_Ex_Get_Group(drawing, identity))
            Dim firstLeader = source.OfType(Of cSTR_DrawingPolyline)().FirstOrDefault()
            If firstLeader Is Nothing Then
                msg_error.Add("Không tìm thấy cụm ghi chú để di chuyển.")
                Return False
            End If
            positionKey = Try_Move_Note_Ex_Get_Key(source)
            If String.IsNullOrEmpty(positionKey) Then
                msg_error.Add("Ghi chú chưa có liên kết thanh/mảnh hợp lệ.")
                Return False
            End If
            Dim layer As ENUM_Beam_Bar_Layer = ENUM_Beam_Bar_Layer.TOP
            If identity.StartsWith("RCB_BOTTOM_", StringComparison.Ordinal) Then layer = ENUM_Beam_Bar_Layer.BOTTOM
            If Not splitBody AndAlso Not Try_Move_Note_Ex_Validate_IM_Interval(source, identity, anchorX, layer, msg_error) Then Return False
            Dim offsetX As Decimal = anchorX - firstLeader.points(1).X
            Dim candidate = Copy_Note_Primitives(source)
            clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(candidate, New cSTR_Point(offsetX, 0D))
            Dim steelStart As Decimal = Decimal.MinValue
            Dim steelEnd As Decimal = Decimal.MaxValue
            Dim isM As Boolean = Not splitBody AndAlso identity.Contains("_HOOK_BAR_") AndAlso identity.EndsWith("_M", StringComparison.Ordinal)
            For Each row In candidate.GroupBy(Function(item) Get_Note_Identity(item.xdata))
                Dim leader = row.OfType(Of cSTR_DrawingPolyline)().First()
                Dim glyph = row.First(Function(item) Create_Note_Highlights_Ex_Is_Glyph(item))
                Dim part = glyph.indentify_data
                Dim bar = SYS_ConfigBeam.Design.FirstOrDefault(Function(item) item.id = CInt(part.object_id))
                If bar Is Nothing OrElse part.object_part_id < 1 Then
                    msg_error.Add("Không tìm thấy thanh/mảnh của ghi chú.")
                    Return False
                End If
                Dim rendered = molRender.List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = bar.id)
                Dim pieceIndex As Integer = CInt(part.object_part_id) - 1
                If pieceIndex >= rendered.Segment_List.Count OrElse rendered.Segment_List(pieceIndex).RenderPoints.Count < 2 Then
                    msg_error.Add("Mảnh thép không còn hình học hợp lệ để kéo ghi chú.")
                    Return False
                End If
                Dim piece = rendered.Segment_List(pieceIndex)
                steelStart = Math.Max(steelStart, piece.RenderPoints.Min(Function(point) point.X))
                steelEnd = Math.Min(steelEnd, piece.RenderPoints.Max(Function(point) point.X))
                Dim oldTarget = leader.points.Last()
                Dim target As cSTR_Point = Nothing
                If isM Then
                    target = New cSTR_Point(oldTarget.X - offsetX, oldTarget.Y)
                Else
                    Dim info As cSTR_BAR_INFO = Nothing
                    Dim mark As String = Nothing
                    If Not Draw_IM_Notes_Ex_Find_Piece(layer, bar.Loc_ID, oldTarget.X, bar.id, target, info, mark, -1, False, pieceIndex) Then
                        msg_error.Add("Vị trí kéo phải nằm trên đúng mảnh thép đang ghi chú.")
                        Return False
                    End If
                End If
                Dim targetOffsetY As Decimal = target.Y - oldTarget.Y
                leader.points(leader.points.Count - 1) = New cSTR_Point(target.X, target.Y)
                For Each stick In row.OfType(Of cSTR_DrawingLine)()
                    stick.start_point.Y += targetOffsetY
                    stick.end_point.Y += targetOffsetY
                Next
            Next
            If requestedSide.HasValue Then candidate = Try_Move_Note_Ex_Set_Direction(candidate, requestedSide.Value, layer, isM)
            If splitBody Then
                candidate = Try_Place_Split_Note_Ex_Keep_Clearance(source, candidate)
            Else
                candidate = Draw_Bar_Notes_Ex_Create_Candidate(candidate, layer, 0D)
            End If
            If isM Then
                For Each leader In candidate.OfType(Of cSTR_DrawingPolyline)()
                    Dim target = leader.points.Last()
                    Dim shelf = leader.points(1)
                    Dim direction As Decimal = 1D
                    If layer = ENUM_Beam_Bar_Layer.BOTTOM Then direction = -1D
                    Dim elbowY As Decimal = shelf.Y - direction * (Get_TextHeight(SYS_Config_Settings.DrawScale) + 50D)
                    leader.points = New List(Of cSTR_Point) From {
                        leader.points(0), New cSTR_Point(shelf.X, shelf.Y),
                        New cSTR_Point(shelf.X, elbowY), New cSTR_Point(target.X, elbowY), New cSTR_Point(target.X, target.Y)}
                Next
            End If
            If Not Draw_IM_Notes_Ex_Point_Within_Steel(candidate, 0D, steelStart, steelEnd) Then
                msg_error.Add("Điểm đặt ghi chú phải nằm trong chiều dài mảnh thép; vị trí kéo chưa hợp lệ.")
                Return False
            End If
            moved = candidate
            Return True
        Catch ex As Exception
            moved = Nothing
            msg_error.Add("Không di chuyển được ghi chú: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Áp lại X/chiều đã lưu trên bản sao, kiểm tra cả cụm với hình/DIM/ghi chú/trục trước nhận; ứng viên lỗi giữ kết quả tự động và không xóa vị trí trong model.</summary>
    Friend Shared Sub Apply_Note_Positions(drawing As KCS_DrawingObjectData, Optional editedSpan As Integer? = Nothing)
        Dim hasPositions As Boolean = SYS_ConfigBeam.RebarNotePositions IsNot Nothing AndAlso SYS_ConfigBeam.RebarNotePositions.Keys.Any(Function(key) Not key.StartsWith(Local_Note_Position_Prefix, StringComparison.Ordinal))
        Dim hasSides As Boolean = SYS_ConfigBeam.RebarNoteLeftSides IsNot Nothing AndAlso SYS_ConfigBeam.RebarNoteLeftSides.Keys.Any(Function(key) Not key.StartsWith(Local_Note_Position_Prefix, StringComparison.Ordinal))
        If Not hasPositions AndAlso Not hasSides Then Return
        Dim sectionObjects = drawing.Where(Function(item) Not String.IsNullOrEmpty(item.xdata) AndAlso item.xdata.StartsWith("RCB_SECTION_LABEL_", StringComparison.Ordinal))
        Dim sectionBounds = Draw_IM_Notes_Ex_Get_Bounds(sectionObjects)
        Dim renderer As New clsRCB_PrimitiveClip(SYS_Config_Settings.DrawScale)
        Dim clip As New Rect(-1000000000000D, -1000000000000D, 2000000000000D, 2000000000000D)
        Dim identities = drawing.Where(Function(item) Create_Note_Highlights_Ex_Is_Glyph(item) AndAlso (Not editedSpan.HasValue OrElse Get_Note_Span(item) = editedSpan.Value)).
            Select(Function(item) Get_Note_Identity(item.xdata)).Distinct().ToList()
        Dim handled As New HashSet(Of String)(StringComparer.Ordinal)
        For Each identity In identities
            Dim group = Try_Move_Note_Ex_Get_Group(drawing, identity)
            Dim key = Try_Move_Note_Ex_Get_Key(group)
            If String.IsNullOrEmpty(key) OrElse Not handled.Add(key) Then Continue For
            Dim moved As KCS_DrawingObjectData = Nothing
            If Not Try_Move_Note_Ex_Get_Saved(drawing, identity, moved) Then Continue For
            If Draw_IM_Notes_Ex_Get_Overlap(Draw_IM_Notes_Ex_Get_Bounds(moved, True), sectionBounds, 0D) > 0D Then Continue For
            Dim members = New HashSet(Of String)(moved.Select(Function(item) Get_Note_Identity(item.xdata)), StringComparer.Ordinal)
            Dim candidate As New KCS_DrawingObjectData()
            candidate.AddRange(drawing.Where(Function(value) Not members.Contains(Get_Note_Identity(value.xdata))))
            candidate.AddRange(moved)
            Try
                clsRCB_SplitNotes.Validate_Notes(candidate, clip, SYS_Config_Settings.DrawScale, renderer, editedSpan:=editedSpan)
            Catch ex As InvalidOperationException
                Continue For
            End Try
            For Each item In drawing.Where(Function(value) members.Contains(Get_Note_Identity(value.xdata))).ToList()
                drawing.Remove(item)
            Next
            drawing.AddRange(moved)
        Next
    End Sub
#End Region
End Class




