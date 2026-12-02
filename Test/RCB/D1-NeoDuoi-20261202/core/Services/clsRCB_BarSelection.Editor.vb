Imports System.Collections.Generic
Imports System.Globalization
Imports System.Linq
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Partial Public Class clsRCB_BarSelection
    ''' <summary>Tạo nút theo điểm chọn và nguồn gốc mốc; breakpoint tại tim gối dùng nút gối để neo theo phía nhịp chứa thân thanh.</summary>
    Public Shared Function Try_Create_Station_Node(input As cSTR_RCB_INFO, point As cSTR_RCB_SelectionPoint, isStart As Boolean, ByRef node As cSTR_Beam_Bar_Node, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        node = Nothing
        If input Is Nothing OrElse input.List_Beam Is Nothing OrElse input.List_Beam.Count = 0 OrElse point Is Nothing Then
            msg_error.Add("Chưa có tuyến dầm hoặc điểm chọn để tạo mốc thép.")
            Return False
        End If
        If input.List_Beam.Any(Function(span) span Is Nothing OrElse span.Length <= 0D) Then
            msg_error.Add("Tuyến dầm có nhịp không hợp lệ để tạo mốc thép.")
            Return False
        End If
        Dim totalLength = input.List_Beam.Sum(Function(span) span.Length)
        If point.X < -0.001D OrElse point.X > totalLength + 0.001D Then
            msg_error.Add("Điểm chọn mốc thép nằm ngoài tuyến dầm.")
            Return False
        End If
        Dim spanStartX As Decimal = 0D
        Dim spanIndex As Integer = input.List_Beam.Count - 1
        For index As Integer = 0 To input.List_Beam.Count - 1
            Dim spanEndX As Decimal = spanStartX + input.List_Beam(index).Length
            If point.X < spanEndX - 0.001D OrElse (Not isStart AndAlso point.X <= spanEndX + 0.001D) Then
                spanIndex = index
                Exit For
            End If
            If index < input.List_Beam.Count - 1 Then spanStartX = spanEndX
        Next
        node = New cSTR_Beam_Bar_Node()
        node.ID = spanIndex
        If Not isStart Then node.ID += 1
        node.IsSpanStation = True
        node.SpanIndex = spanIndex
        node.Distance = point.X - spanStartX
        node.StationOrigin = point.StationOrigin
        If point.PointType = ENUM_RCB_SelectionPointType.GeometryBreakpoint Then node.StationOrigin = ENUM_RCB_StationOrigin.Manual
        node.Type = ENUM_TYPE_STARTEND.Kieu2
        If point.PointType = ENUM_RCB_SelectionPointType.GeometryBreakpoint Then
            Dim supportIndex As Integer = spanIndex
            Dim supportX As Decimal = spanStartX
            If Not isStart Then
                supportIndex += 1
                supportX += input.List_Beam(spanIndex).Length
            End If
            If supportIndex > 0 AndAlso supportIndex < input.List_Beam.Count AndAlso point.X.KCS_Equals(supportX, 0.001D) Then
                node.IsSpanStation = False
                node.ID = supportIndex
            End If
        End If
        Return True
    End Function

    ''' <summary>Sửa tổng số thanh của lớp tại các mảnh chọn, kể cả thanh đã nối; đồng bộ đường kính qua các cặp nối và chỉ bỏ cặp có thanh nguồn bị giảm mất.</summary>
    Public Shared Function Update_Pieces(model As cSTR_RCB_INFO, selected As Dictionary(Of Integer, List(Of Integer)), rendered As List(Of cSTR_Beam_Bar_Rendered_Info), quantity As Integer, diameter As Integer, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        If quantity <= 0 OrElse diameter <= 0 Then
            msg_error.Add("Số lượng và đường kính của mảnh thép phải lớn hơn 0; không được bỏ thép chủ lớp 1.")
            Return False
        End If
        Dim updates As New Dictionary(Of (BarId As Integer, PieceIndex As Integer), cSTR_BAR_INFO)()
        For Each entry In selected
            Dim bar = model.Design.FirstOrDefault(Function(item) item.id = entry.Key)
            Dim cache = rendered.FirstOrDefault(Function(item) item.bar_id = entry.Key)
            If bar Is Nothing OrElse cache Is Nothing OrElse entry.Value.Count = 0 Then
                msg_error.Add("Không tìm được thanh hoặc mảnh thép đang chỉnh; hãy chọn lại trên bản vẽ.")
                Continue For
            End If
            For Each pieceIndex In entry.Value
                If pieceIndex < 0 OrElse pieceIndex >= cache.Segment_List.Count Then
                    msg_error.Add("Mảnh thép không còn tồn tại; hãy chọn lại trên bản vẽ.")
                    Continue For
                End If
                If cache.Segment_List(pieceIndex).JoinId > 0 Then
                    msg_error.Add("Hãy chọn lớp thép nguồn để thay đổi số lượng và đường kính.")
                    Continue For
                End If
                Dim candidate = Get_Piece_Bar(bar, pieceIndex)
                Dim message As String = String.Empty
                If Not clsRCB_BarCapacity.TryValidateQuantity(model, candidate, quantity, message) Then
                    msg_error.Add(message)
                End If
                Dim conflicts = clsRCB_BarCapacity.GetMiddleBarsToRemoveAtMaximum(model, New List(Of cSTR_Beam_Bar_Info) From {candidate}, quantity)
                If conflicts.Count > 0 Then
                    msg_error.Add("Số lượng mảnh thép chủ này chiếm hết vị trí của thép gia cường lớp 1. Hãy điều chỉnh số lượng; không tự xóa thép khác.")
                End If
                candidate.Info.N = quantity
                candidate.Info.Fi = diameter
                updates((bar.id, pieceIndex)) = candidate.Info
            Next
        Next
        If msg_error.Count > 0 Then Return False
        If Not Update_Pieces_Ex_Include_Joined_Layers(model, rendered, updates, msg_error) Then Return False
        Dim links = kcs_common.clsFunc_JSON.JSON_Make_Copy(model.RebarJoins)
        If links IsNot Nothing Then
            For index As Integer = links.Count - 1 To 0 Step -1
                Dim link = links(index)
                Dim leftInfo As cSTR_BAR_INFO = Nothing
                Dim rightInfo As cSTR_BAR_INFO = Nothing
                updates.TryGetValue((link.LeftBar.BarId, link.LeftBar.PieceIndex), leftInfo)
                updates.TryGetValue((link.RightBar.BarId, link.RightBar.PieceIndex), rightInfo)
                If Not Update_Pieces_Ex_Has_Source_Rows(link, updates) Then
                    links.RemoveAt(index)
                    Continue For
                End If
                If leftInfo IsNot Nothing Then
                    link.LeftQuantity = leftInfo.N
                    link.LeftBar.Diameter = leftInfo.Fi
                End If
                If rightInfo IsNot Nothing Then
                    link.RightQuantity = rightInfo.N
                    link.RightBar.Diameter = rightInfo.Fi
                End If
            Next
        End If
        For Each entry In updates
            Dim bar = model.Design.First(Function(item) item.id = entry.Key.BarId)
            If bar.PieceInfos Is Nothing Then bar.PieceInfos = New Dictionary(Of Integer, cSTR_BAR_INFO)()
            bar.PieceInfos(entry.Key.PieceIndex) = entry.Value
        Next
        model.RebarJoins = links
        Return True
    End Function

    ''' <summary>Kiểm tra hai chỉ số thanh của cặp nối còn tồn tại sau số lượng người dùng vừa nhập; các lớp không đổi giữ nguyên.</summary>
    Private Shared Function Update_Pieces_Ex_Has_Source_Rows(link As cSTR_RCB_RebarJoin, updates As Dictionary(Of (BarId As Integer, PieceIndex As Integer), cSTR_BAR_INFO)) As Boolean
        Dim info As cSTR_BAR_INFO = Nothing
        If updates.TryGetValue((link.LeftBar.BarId, link.LeftBar.PieceIndex), info) AndAlso link.LeftBar.RowIndex >= info.N Then Return False
        If updates.TryGetValue((link.RightBar.BarId, link.RightBar.PieceIndex), info) AndAlso link.RightBar.RowIndex >= info.N Then Return False
        Return True
    End Function

    ''' <summary>Lan truyền đường kính mới qua các lớp có thanh nối liền; giữ số lượng của lớp không được chọn và không thay model khi thiếu nguồn.</summary>
    Private Shared Function Update_Pieces_Ex_Include_Joined_Layers(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), updates As Dictionary(Of (BarId As Integer, PieceIndex As Integer), cSTR_BAR_INFO), msg_error As List(Of String)) As Boolean
        If model.RebarJoins Is Nothing Then Return True
        Dim pending As New Queue(Of (BarId As Integer, PieceIndex As Integer))(updates.Keys)
        While pending.Count > 0
            Dim source = pending.Dequeue()
            Dim diameter = updates(source).Fi
            For Each link In model.RebarJoins
                If Not Update_Pieces_Ex_Has_Source_Rows(link, updates) Then Continue For
                Dim target As cSTR_RCB_JoinBar = Nothing
                If link.LeftBar.BarId = source.BarId AndAlso link.LeftBar.PieceIndex = source.PieceIndex Then
                    target = link.RightBar
                ElseIf link.RightBar.BarId = source.BarId AndAlso link.RightBar.PieceIndex = source.PieceIndex Then
                    target = link.LeftBar
                Else
                    Continue For
                End If
                Dim key = (BarId:=target.BarId, PieceIndex:=target.PieceIndex)
                If updates.ContainsKey(key) Then Continue For
                Dim bar = model.Design.FirstOrDefault(Function(item) item.id = target.BarId)
                Dim cache = rendered.FirstOrDefault(Function(item) item.bar_id = target.BarId)
                If bar Is Nothing OrElse cache Is Nothing OrElse target.PieceIndex < 0 OrElse target.PieceIndex >= cache.Segment_List.Count Then
                    msg_error.Add("Không tìm được lớp thép nguồn của cặp nối; hãy chọn lại trên bản vẽ.")
                    Return False
                End If
                If cache.Segment_List(target.PieceIndex).JoinId > 0 Then
                    msg_error.Add("Cặp nối không còn trỏ tới lớp thép nguồn; hãy chọn lại trên bản vẽ.")
                    Return False
                End If
                Dim info = Get_Piece_Bar(bar, target.PieceIndex).Info
                If info.Fi = diameter Then Continue For
                info.Fi = diameter
                updates.Add(key, info)
                pending.Enqueue(key)
            Next
        End While
        Return True
    End Function

    ''' <summary>Bỏ đúng các mảnh gia cường đã chọn; từ chối mọi yêu cầu xóa thép chủ trước khi thay đổi model.</summary>
    Public Shared Function Delete_Pieces(model As cSTR_RCB_INFO, selected As Dictionary(Of Integer, List(Of Integer)), rendered As List(Of cSTR_Beam_Bar_Rendered_Info), msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        For Each entry In selected
            Dim bar = model.Design.FirstOrDefault(Function(item) item.id = entry.Key)
            Dim cache = rendered.FirstOrDefault(Function(item) item.bar_id = entry.Key)
            If bar Is Nothing OrElse cache Is Nothing Then
                msg_error.Add("Không tìm được mảnh thép cần xóa.")
            ElseIf bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR Then
                msg_error.Add("Không thể xóa mảnh thép chủ lớp 1; phải giữ thép chạy suốt tuyến dầm.")
            ElseIf entry.Value.Any(Function(index) index < 0 OrElse index >= cache.Segment_List.Count) Then
                msg_error.Add("Mảnh thép đã thay đổi, hãy chọn lại trên bản vẽ.")
            End If
        Next
        If msg_error.Count > 0 Then Return False
        For Each entry In selected
            Dim bar = model.Design.First(Function(item) item.id = entry.Key)
            If bar.HiddenPieces Is Nothing Then bar.HiddenPieces = New List(Of Integer)()
            For Each index In entry.Value
                If Not bar.HiddenPieces.Contains(index) Then bar.HiddenPieces.Add(index)
            Next
            Dim cache = rendered.First(Function(item) item.bar_id = entry.Key)
            If bar.HiddenPieces.Count = cache.Segment_List.Count Then model.Design.Remove(bar)
        Next
        Return True
    End Function

    ''' <summary>
    ''' Bổ sung thép chủ trên/dưới còn thiếu; mặc định kéo hai đầu tới gối ngoài và chuẩn hóa sức chứa. preserveExisting giữ nguyên các đoạn và số lượng đã nhập khi mở Designer.
    ''' </summary>
    Public Shared Sub Ensure_Main_Bars(model As cSTR_RCB_INFO)
        Ensure_Main_Bars(model, False)
    End Sub

    ''' <summary>Bổ sung lớp thép chủ còn thiếu; preserveExisting giữ nguyên phân đoạn và thông số hiện có khi mở Designer, không chuẩn hóa lại thép nhập.</summary>
    Public Shared Sub Ensure_Main_Bars(model As cSTR_RCB_INFO, preserveExisting As Boolean)
        If model.Design Is Nothing Then
            model.Design = New List(Of cSTR_Beam_Bar_Info)()
        End If
        For Each layer As ENUM_Beam_Bar_Layer In {ENUM_Beam_Bar_Layer.TOP, ENUM_Beam_Bar_Layer.BOTTOM}
            Dim bar As cSTR_Beam_Bar_Info = model.Design.FirstOrDefault(Function(item) item.Layer_ID = layer AndAlso item.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR)
            If preserveExisting AndAlso bar IsNot Nothing Then Continue For
            If bar Is Nothing Then
                bar = New cSTR_Beam_Bar_Info()
                bar.id = kcs_common.clsFunc.Get_NewID(model.Design.Cast(Of Object)())
                bar.Layer_ID = layer
                bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR
                bar.Info.N = 2
                bar.Info.Fi = 18
                bar.Info.SH = bar.id.ToString(CultureInfo.InvariantCulture)
                bar.SNode.Type = ENUM_TYPE_STARTEND.Kieu2
                bar.ENode.Type = ENUM_TYPE_STARTEND.Kieu2
                model.Design.Add(bar)
            End If
            If bar.SNode Is Nothing Then
                bar.SNode = New cSTR_Beam_Bar_Node()
            End If
            If bar.ENode Is Nothing Then
                bar.ENode = New cSTR_Beam_Bar_Node()
            End If
            SetMainBarNode(bar.SNode, 0)
            SetMainBarNode(bar.ENode, model.List_Beam.Count)
        Next
        If Not preserveExisting Then clsRCB_BarCapacity.NormalizeMainBars(model)
    End Sub

    ''' <summary>
    ''' Tự động nối các thanh gia cường kề nhau có cùng lớp, vị trí và thông số thành một thanh liên tục.
    ''' Hai đầu neo thủ công tại điểm tiếp giáp được giữ nguyên bằng cách không nối cặp thanh đó.
    ''' </summary>
    Public Shared Function Merge_Continuous_Bars(model As cSTR_RCB_INFO) As Integer
        Return Merge_Continuous_Bars_Ex_Run(model, Nothing)
    End Function

    ''' <summary>Nối riêng cặp M qua hai mép gối đổi cốt bằng biên bê tông đã dựng.</summary>
    Friend Shared Sub Merge_Support_M_Bars(model As cSTR_RCB_INFO, topSegments As List(Of cSTR_RCB_Segment), bottomSegments As List(Of cSTR_RCB_Segment))
        Dim supportFaces = New Dictionary(Of ENUM_Beam_Bar_Layer, List(Of (SupportIndex As Integer, LeftPoint As cSTR_Point, RightPoint As cSTR_Point))) From {
            {ENUM_Beam_Bar_Layer.TOP, molRender_Support.Get_Support_Cut_Faces(model.List_Beam, topSegments).ToList()},
            {ENUM_Beam_Bar_Layer.BOTTOM, molRender_Support.Get_Support_Cut_Faces(model.List_Beam, bottomSegments).ToList()}}
        If supportFaces.Values.All(Function(faces) faces.Count = 0) Then Return
        Merge_Continuous_Bars_Ex_Run(model, supportFaces)
    End Sub

    Private Shared Function Merge_Continuous_Bars_Ex_Run(model As cSTR_RCB_INFO, supportFaces As Dictionary(Of ENUM_Beam_Bar_Layer, List(Of (SupportIndex As Integer, LeftPoint As cSTR_Point, RightPoint As cSTR_Point)))) As Integer
        If model Is Nothing OrElse model.Design Is Nothing OrElse model.Design.Count < 2 Then
            Return 0
        End If

        Dim mergedCount As Integer = 0
        Dim mergedInPass As Boolean = True
        Do While mergedInPass
            mergedInPass = False
            Dim reinforcement = model.Design.Where(Function(bar) bar IsNot Nothing AndAlso bar.Loc_ID <> ENUM_Beam_Bar_Loc.I_BAR)
            If supportFaces IsNot Nothing Then reinforcement = reinforcement.Where(Function(bar) bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR)
            Dim orderedBars As List(Of cSTR_Beam_Bar_Info) = reinforcement.
                OrderBy(Function(bar) Merge_Continuous_Bars_ex_get_start_x(model, bar)).
                ThenBy(Function(bar) bar.id).
                ToList()

            For leftIndex As Integer = 0 To orderedBars.Count - 2
                Dim leftBar As cSTR_Beam_Bar_Info = orderedBars(leftIndex)
                For rightIndex As Integer = leftIndex + 1 To orderedBars.Count - 1
                    Dim rightBar As cSTR_Beam_Bar_Info = orderedBars(rightIndex)
                    If Not Merge_Continuous_Bars_ex_can_merge(model, leftBar, rightBar, supportFaces) Then
                        Continue For
                    End If

                    Dim mergedBar As cSTR_Beam_Bar_Info = Merge_Continuous_Bars_ex_create_bar(leftBar, rightBar)
                    Dim leftModelIndex As Integer = model.Design.IndexOf(leftBar)
                    Dim rightModelIndex As Integer = model.Design.IndexOf(rightBar)
                    Dim insertIndex As Integer = Math.Min(leftModelIndex, rightModelIndex)
                    model.Design.Remove(leftBar)
                    model.Design.Remove(rightBar)
                    model.Design.Insert(Math.Min(insertIndex, model.Design.Count), mergedBar)
                    mergedCount += 1
                    mergedInPass = True
                    Exit For
                Next
                If mergedInPass Then
                    Exit For
                End If
            Next
        Loop
        Return mergedCount
    End Function

    ''' <summary>
    ''' Tạo các hàng chọn thép I, M, K và K3 theo đúng hình học đang dựng, gồm đáy ngang của dầm móng, kèm những vị trí đầu cuối có thể chọn.
    ''' </summary>
    Public Shared Function CreateLanes(input As cSTR_RCB_INFO, textHeight As Decimal) As List(Of cSTR_RCB_SelectionLane)
        Return CreateLanes(input, textHeight, Nothing, Nothing)
    End Function

    ''' <summary>Tạo hàng chọn từ biên đã dựng, gồm breakpoint tim gối khi đổi cao độ hoặc bề rộng nhịp.</summary>
    Friend Shared Function CreateLanes(input As cSTR_RCB_INFO, textHeight As Decimal, topSegments As List(Of cSTR_RCB_Segment), bottomSegments As List(Of cSTR_RCB_Segment)) As List(Of cSTR_RCB_SelectionLane)
        Dim lanes As New List(Of cSTR_RCB_SelectionLane)()
        If input Is Nothing OrElse input.List_Beam Is Nothing Then
            Return lanes
        End If
        If Not input.List_Beam.Any(Function(span) span IsNot Nothing AndAlso span.Length > 0) Then
            Return lanes
        End If

        input = clsRCB_EditService.Create_Render_Model(input)
        Dim height As Decimal = GetTextHeight(textHeight)
        Dim minimumY As Decimal
        Dim maximumY As Decimal
        GetBeamVerticalLimits(input, minimumY, maximumY)
        Dim beamHeight As Decimal = maximumY - minimumY
        Dim topAxisY As Decimal = maximumY + 500
        Dim bottomAxisY As Decimal = minimumY - beamHeight

        Dim locations As New List(Of ENUM_Beam_Bar_Loc) From {ENUM_Beam_Bar_Loc.I_BAR, ENUM_Beam_Bar_Loc.M_BAR, ENUM_Beam_Bar_Loc.K_BAR, ENUM_Beam_Bar_Loc.K3_BAR}
        For Each layer As ENUM_Beam_Bar_Layer In New ENUM_Beam_Bar_Layer() {ENUM_Beam_Bar_Layer.TOP, ENUM_Beam_Bar_Layer.BOTTOM}
            Dim boundarySegments = bottomSegments
            If layer = ENUM_Beam_Bar_Layer.TOP Then boundarySegments = topSegments
            Dim breakpointSources = AddLanePoints_ex_collect_breakpoints(input, layer)
            CreateLanes_Ex_Add_Support_Breakpoints(input, layer, boundarySegments, breakpointSources)

            For locationIndex As Integer = 0 To locations.Count - 1
                Dim lane As New cSTR_RCB_SelectionLane()
                lane.Id = lanes.Count + 1
                lane.Layer = layer
                lane.Location = locations(locationIndex)
                lane.Label = GetLaneLabel(lane.Location)
                If layer = ENUM_Beam_Bar_Layer.TOP Then
                    lane.Y = topAxisY + (2 + 2 * locationIndex) * height
                Else
                    lane.Y = bottomAxisY - (2 + 2 * locationIndex) * height
                End If

                AddLanePoints(lane, input, breakpointSources)
                lanes.Add(lane)
            Next
        Next
        Return lanes
    End Function

    ''' <summary>Thêm một mốc tại tim gối giữa khi lớp biên chênh trên 50 mm, hai nhịp khác bề rộng, lệch tâm dầm (B/2 − Dx) trên mặt bằng hoặc gối quá rộng so với Ø thép của lớp.</summary>
    Private Shared Sub CreateLanes_Ex_Add_Support_Breakpoints(input As cSTR_RCB_INFO, layer As ENUM_Beam_Bar_Layer, boundarySegments As List(Of cSTR_RCB_Segment), breakpointSources As Dictionary(Of Decimal, List(Of String)))
        Dim totalLength As Decimal = input.List_Beam.Where(Function(span) span IsNot Nothing AndAlso span.Length > 0D).Sum(Function(span) span.Length)
        Dim boundaryName As String = AddLanePoints_ex_get_boundary_name(layer)
        For Each faces In molRender_Support.Get_Support_Cut_Faces(input.List_Beam, boundarySegments)
            Dim supportLabel As String = "Gối " & (faces.SupportIndex + 1).ToString(CultureInfo.InvariantCulture)
            Dim supportX As Decimal = input.Return_Position_by_Point(faces.SupportIndex)
            AddLanePoints_ex_add_breakpoint(breakpointSources, supportX, totalLength, supportLabel & " · chênh " & boundaryName)
        Next
        For supportIndex As Integer = 1 To input.List_Beam.Count - 1
            Dim leftSpan = input.List_Beam(supportIndex - 1)
            Dim rightSpan = input.List_Beam(supportIndex)
            If leftSpan Is Nothing OrElse rightSpan Is Nothing OrElse leftSpan.Section Is Nothing OrElse rightSpan.Section Is Nothing Then Continue For
            If Not molRender_Support.Is_Span_Plan_Changed(leftSpan, rightSpan) Then Continue For

            Dim supportLabel As String = "Gối " & (supportIndex + 1).ToString(CultureInfo.InvariantCulture)
            Dim supportX As Decimal = input.Return_Position_by_Point(supportIndex)
            Dim reason As String = " · đổi bề rộng nhịp"
            If leftSpan.Section.B = rightSpan.Section.B Then reason = " · lệch trục nhịp"
            AddLanePoints_ex_add_breakpoint(breakpointSources, supportX, totalLength, supportLabel & reason)
        Next
        CreateLanes_Ex_Add_Wide_Support_Breakpoints(input, layer, totalLength, breakpointSources)
    End Sub

    ''' <summary>Thêm mốc tại tim gối giữa quá rộng đã được đồng ý tách khi có ít nhất một thanh của lớp bị renderer cắt tại gối đó theo `molRender_Support.Is_Wide_Support_Split`.</summary>
    Private Shared Sub CreateLanes_Ex_Add_Wide_Support_Breakpoints(input As cSTR_RCB_INFO, layer As ENUM_Beam_Bar_Layer, totalLength As Decimal, breakpointSources As Dictionary(Of Decimal, List(Of String)))
        If input.Design Is Nothing OrElse input.List_Support Is Nothing Then Return
        Dim isTop As Boolean = layer = ENUM_Beam_Bar_Layer.TOP
        Dim layerBars = input.Design.Where(Function(bar) bar IsNot Nothing AndAlso bar.Layer_ID = layer AndAlso bar.Info IsNot Nothing AndAlso bar.Info.Fi > 0)
        Dim diameters As List(Of Decimal) = layerBars.Select(Function(bar) CDec(bar.Info.Fi)).Distinct().ToList()
        If diameters.Count = 0 Then Return
        Dim lastSupportIndex As Integer = Math.Min(input.List_Beam.Count - 1, input.List_Support.Count - 1)
        For supportIndex As Integer = 1 To lastSupportIndex
            Dim support As cSTR_RCB_SUPPORT = input.List_Support(supportIndex)
            Dim isWide As Boolean = diameters.Any(Function(diameter) molRender_Support.Is_Wide_Support_Split(support, diameter, isTop))
            If Not isWide Then Continue For
            Dim supportLabel As String = "Gối " & (supportIndex + 1).ToString(CultureInfo.InvariantCulture)
            Dim supportX As Decimal = input.Return_Position_by_Point(supportIndex)
            AddLanePoints_ex_add_breakpoint(breakpointSources, supportX, totalLength, supportLabel & " · gối rộng")
        Next
    End Sub

    ''' <summary>Đặt làn ngoài vòng/tên trục; bản vẽ thép tách rời lấy toàn bộ footprint thật để làn không đè hình/DIM mới. Chỉ dịch Y của làn, giữ ID, điểm chọn và dữ liệu dầm.</summary>
    Public Shared Sub Place_Lanes(lanes As List(Of cSTR_RCB_SelectionLane), drawing As KCS_DrawingObjectData, textHeight As Decimal)
        If lanes Is Nothing OrElse lanes.Count = 0 OrElse drawing Is Nothing Then
            Return
        End If
        Dim axisBounds As System.Windows.Rect = System.Windows.Rect.Empty
        Dim hasDetached As Boolean = drawing.Any(Function(item) item.xdata IsNot Nothing AndAlso item.xdata.StartsWith("RCB_DETACHED_", StringComparison.Ordinal))
        If hasDetached Then
            Dim renderer As New clsRCB_PrimitiveClip(SYS_Config_Settings.DrawScale)
            axisBounds = clsRCB_DetachedBars.Get_Render_Bounds(drawing, renderer)
        Else
            For Each item As cSTR_DrawingObject In drawing
                If item.layer <> ENUM_DrawingObjectLayer.AXIS_CIRCLE AndAlso item.layer <> ENUM_DrawingObjectLayer.AXIS_LABEL Then Continue For
                If String.IsNullOrEmpty(item.xdata) OrElse Not item.xdata.StartsWith("RCB_AXIS_", StringComparison.Ordinal) Then Continue For
                axisBounds.Union(item.Get_Bounds())
            Next
        End If
        If axisBounds.IsEmpty Then
            Return
        End If
        Dim clearance As Decimal = 3D * GetTextHeight(textHeight)
        For Each layer As ENUM_Beam_Bar_Layer In {ENUM_Beam_Bar_Layer.TOP, ENUM_Beam_Bar_Layer.BOTTOM}
            Dim layerLanes As List(Of cSTR_RCB_SelectionLane) = lanes.Where(Function(lane) lane.Layer = layer).ToList()
            If layerLanes.Count = 0 Then
                Continue For
            End If
            Dim offsetY As Decimal
            If layer = ENUM_Beam_Bar_Layer.TOP Then
                Dim nearestLaneY As Decimal = layerLanes.Min(Function(lane) lane.Y)
                offsetY = Math.Max(0D, CDec(axisBounds.Bottom) + clearance - nearestLaneY)
            Else
                Dim nearestLaneY As Decimal = layerLanes.Max(Function(lane) lane.Y)
                offsetY = Math.Min(0D, CDec(axisBounds.Top) - clearance - nearestLaneY)
            End If
            For Each lane As cSTR_RCB_SelectionLane In layerLanes
                lane.Y += offsetY
            Next
        Next
    End Sub

    ''' <summary>
    ''' Dựng khoảng sơ đồ M/K/K3 vùng A và C theo hai mốc chọn nguồn ở hai đầu ngoài; mảnh giữa giữ phạm vi thực để không lấp khoảng tách.
    ''' Làn I giữ quy tắc thép chủ hiện có; không sửa hình học, neo, chiều dài hay dữ liệu nguồn.
    ''' </summary>
    Public Shared Function Create_Assigned_Piece_Ranges(input As cSTR_RCB_INFO, lane As cSTR_RCB_SelectionLane, bar As cSTR_Beam_Bar_Info, rendered As cSTR_Beam_Bar_Rendered_Info) As List(Of cSTR_RCB_SelectionSegment)
        If lane Is Nothing OrElse (lane.Layer <> ENUM_Beam_Bar_Layer.TOP AndAlso lane.Layer <> ENUM_Beam_Bar_Layer.BOTTOM) Then
            Return Create_Assigned_Main_Piece_Ranges(input, lane, rendered)
        End If
        Select Case lane.Location
            Case ENUM_Beam_Bar_Loc.M_BAR, ENUM_Beam_Bar_Loc.K_BAR, ENUM_Beam_Bar_Loc.K3_BAR
                ' Các làn gia cường cùng dùng mốc đã chọn, độc lập với tuyến neo đã render.
            Case Else
                Return Create_Assigned_Main_Piece_Ranges(input, lane, rendered)
        End Select
        Dim result As New List(Of cSTR_RCB_SelectionSegment)()
        If bar Is Nothing OrElse rendered Is Nothing OrElse rendered.Segment_List.Count = 0 Then
            Return result
        End If
        Dim selectedStartX As Decimal
        Dim selectedEndX As Decimal
        If Not Try_Get_Node_X(input, bar.SNode, selectedStartX) OrElse Not Try_Get_Node_X(input, bar.ENode, selectedEndX) OrElse selectedEndX <= selectedStartX Then
            Return result
        End If
        For pieceIndex As Integer = 0 To rendered.Segment_List.Count - 1
            Dim piece = rendered.Segment_List(pieceIndex)
            If piece.RenderPoints Is Nothing OrElse piece.RenderPoints.Count < 2 Then
                result.Add(Nothing)
                Continue For
            End If
            Dim startX As Decimal = piece.RenderPoints.Min(Function(point) point.X)
            Dim endX As Decimal = piece.RenderPoints.Max(Function(point) point.X)
            If pieceIndex = 0 Then
                startX = selectedStartX
            End If
            If pieceIndex = rendered.Segment_List.Count - 1 Then
                endX = selectedEndX
            End If
            If endX <= startX Then
                Return New List(Of cSTR_RCB_SelectionSegment)()
            End If
            Dim startPoint As New cSTR_RCB_SelectionPoint With {.LaneId = lane.Id, .X = startX}
            AddLanePoints_ex_resolve_station(input, startX, startPoint.SpanIndex, startPoint.Distance)
            Dim endPoint As New cSTR_RCB_SelectionPoint With {.LaneId = lane.Id, .X = endX}
            AddLanePoints_ex_resolve_station(input, endX, endPoint.SpanIndex, endPoint.Distance)
            result.Add(New cSTR_RCB_SelectionSegment With {.Id = pieceIndex + 1, .LaneId = lane.Id, .StartPoint = startPoint, .EndPoint = endPoint})
        Next
        Return result
    End Function

    ''' <summary>
    ''' Quy đổi mảnh thép chủ thành khoảng sơ đồ trên làn chọn: đầu gắn gối lấy tim trục, đầu cắt profile lấy đúng breakpoint, mỗi đầu lùi 100 mm.
    ''' Không đổi hình thép, neo hoặc chiều dài thực; Id của khoảng bằng chỉ số mảnh cộng 1. Làn gia cường trả danh sách rỗng.
    ''' </summary>
    Public Shared Function Create_Assigned_Main_Piece_Ranges(input As cSTR_RCB_INFO, lane As cSTR_RCB_SelectionLane, rendered As cSTR_Beam_Bar_Rendered_Info) As List(Of cSTR_RCB_SelectionSegment)
        Dim result As New List(Of cSTR_RCB_SelectionSegment)()
        If input Is Nothing OrElse input.List_Beam Is Nothing OrElse lane Is Nothing OrElse lane.Location <> ENUM_Beam_Bar_Loc.I_BAR OrElse rendered Is Nothing OrElse rendered.Segment_List.Count = 0 Then
            Return result
        End If
        Dim pieces = rendered.Segment_List
        If pieces.Any(Function(piece) piece.RenderPoints Is Nothing OrElse piece.RenderPoints.Count < 2) Then
            Return result
        End If
        Dim totalLength As Decimal = input.Return_Position_by_Point(input.List_Beam.Count)
        If totalLength <= 0 Then
            Return result
        End If
        Dim stations As New List(Of Decimal)()
        For supportIndex As Integer = 1 To input.List_Beam.Count - 1
            stations.Add(input.Return_Position_by_Point(supportIndex))
        Next
        stations.AddRange(lane.Points.Where(Function(point) point.PointType = ENUM_RCB_SelectionPointType.GeometryBreakpoint AndAlso point.X > 0D AndAlso point.X < totalLength).Select(Function(point) point.X))
        stations = stations.Distinct().OrderBy(Function(x) x).ToList()
        Dim boundaries As New List(Of Decimal) From {0D}
        Dim minimumInterval As Decimal = Math.Min(200D, totalLength / pieces.Count / 2D)
        For pieceIndex As Integer = 1 To pieces.Count - 1
            Dim leftEndX As Decimal = pieces(pieceIndex - 1).RenderPoints.Max(Function(point) point.X)
            Dim rightStartX As Decimal = pieces(pieceIndex).RenderPoints.Min(Function(point) point.X)
            Dim joinX As Decimal = (leftEndX + rightStartX) / 2D
            Dim boundaryX As Decimal = joinX
            If stations.Count > 0 Then
                boundaryX = stations.OrderBy(Function(x) Math.Abs(x - joinX)).First()
            End If
            Dim minimumX As Decimal = boundaries.Last() + minimumInterval
            Dim maximumX As Decimal = totalLength - (pieces.Count - pieceIndex) * minimumInterval
            If boundaryX < minimumX OrElse boundaryX > maximumX Then
                boundaryX = Math.Max(minimumX, Math.Min(maximumX, joinX))
            End If
            boundaries.Add(boundaryX)
        Next
        boundaries.Add(totalLength)
        Dim sourceBar = input.Design.FirstOrDefault(Function(bar) bar.id = rendered.bar_id)
        Dim firstStation As Decimal = 0D
        Dim lastStation As Decimal = totalLength
        If sourceBar IsNot Nothing Then
            If Not Try_Get_Node_X(input, sourceBar.SNode, firstStation) Then firstStation = 0D
            If Not Try_Get_Node_X(input, sourceBar.ENode, lastStation) Then lastStation = totalLength
        End If
        boundaries(0) = firstStation
        boundaries(boundaries.Count - 1) = lastStation
        For pieceIndex As Integer = 0 To pieces.Count - 1
            Dim piece = pieces(pieceIndex)
            Dim startX = Create_Assigned_Main_Piece_Ranges_Ex_Get_Datum(input, piece.StartCutSupportIndex, piece.ConcreteStartSupportIndex, piece.StartCutFaceX, boundaries(pieceIndex))
            Dim endX = Create_Assigned_Main_Piece_Ranges_Ex_Get_Datum(input, piece.EndCutSupportIndex, piece.ConcreteEndSupportIndex, piece.EndCutFaceX, boundaries(pieceIndex + 1))
            Dim interval As Decimal = endX - startX
            If interval <= 0D Then
                result.Add(Nothing)
                Continue For
            End If
            Dim inset As Decimal = 100D
            If interval <= 200D Then
                inset = interval / 4D
            End If
            Dim startPoint As New cSTR_RCB_SelectionPoint With {.LaneId = lane.Id, .X = startX + inset}
            AddLanePoints_ex_resolve_station(input, startPoint.X, startPoint.SpanIndex, startPoint.Distance)
            Dim endPoint As New cSTR_RCB_SelectionPoint With {.LaneId = lane.Id, .X = endX - inset}
            AddLanePoints_ex_resolve_station(input, endPoint.X, endPoint.SpanIndex, endPoint.Distance)
            result.Add(New cSTR_RCB_SelectionSegment With {.Id = pieceIndex + 1, .LaneId = lane.Id, .StartPoint = startPoint, .EndPoint = endPoint})
        Next
        Return result
    End Function

    ''' <summary>Lấy trục gối của đầu neo hoặc hoành độ breakpoint của đầu cắt trên làn I.</summary>
    Private Shared Function Create_Assigned_Main_Piece_Ranges_Ex_Get_Datum(input As cSTR_RCB_INFO, cutSupportIndex As Integer?, concreteSupportIndex As Integer, cutFaceX As Decimal?, fallbackX As Decimal) As Decimal
        Dim supportIndex As Integer = cutSupportIndex.GetValueOrDefault(concreteSupportIndex)
        If supportIndex >= 0 Then Return input.Return_Position_by_Point(supportIndex)
        Return cutFaceX.GetValueOrDefault(fallbackX)
    End Function

    ''' <summary>
    ''' Chia mỗi hàng chọn thành các đoạn giữa hai điểm liên tiếp và cấp mã ổn định để nhận diện khi người dùng pick.
    ''' </summary>
    Public Shared Function CreateSegments(lanes As List(Of cSTR_RCB_SelectionLane)) As List(Of cSTR_RCB_SelectionSegment)
        Dim segments As New List(Of cSTR_RCB_SelectionSegment)()
        If lanes Is Nothing Then
            Return segments
        End If

        For Each lane As cSTR_RCB_SelectionLane In lanes
            If lane Is Nothing OrElse lane.Points Is Nothing OrElse lane.Points.Count < 2 Then
                Continue For
            End If

            For pointIndex As Integer = 0 To lane.Points.Count - 2
                Dim startPoint As cSTR_RCB_SelectionPoint = lane.Points(pointIndex)
                Dim endPoint As cSTR_RCB_SelectionPoint = lane.Points(pointIndex + 1)
                If startPoint Is Nothing OrElse endPoint Is Nothing Then
                    Continue For
                End If
                If endPoint.X <= startPoint.X Then
                    Continue For
                End If

                Dim segment As New cSTR_RCB_SelectionSegment()
                segment.Id = lane.Id * 100000 + pointIndex + 1
                segment.LaneId = lane.Id
                segment.StartPoint = startPoint
                segment.EndPoint = endPoint
                segments.Add(segment)
            Next
        Next
        Return segments
    End Function

    ''' <summary>
    ''' Dựng các hàng chọn thép cùng đường trục, kích thước nhịp, nhãn lớp và ký hiệu hình học breakpoint không kèm tên để hỗ trợ thao tác trong cửa sổ thiết kế.
    ''' </summary>
    Public Shared Function DrawLanes(lanes As List(Of cSTR_RCB_SelectionLane), input As cSTR_RCB_INFO, textHeight As Decimal, Optional selectedJoinLane As Integer = -1, Optional selectedJoinX As Decimal? = Nothing) As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        If input Is Nothing OrElse input.List_Beam Is Nothing Then
            Return drawing
        End If
        If lanes Is Nothing OrElse lanes.Count = 0 Then
            Return drawing
        End If

        Dim height As Decimal = GetTextHeight(textHeight)
        Dim minimumY As Decimal = lanes.Min(Function(lane) lane.Y)
        Dim maximumY As Decimal = lanes.Max(Function(lane) lane.Y)
        Dim bottomLane As cSTR_RCB_SelectionLane = lanes.FirstOrDefault(Function(lane) lane.Layer = ENUM_Beam_Bar_Layer.BOTTOM)
        Dim segments As List(Of cSTR_RCB_SelectionSegment) = CreateSegments(lanes)
        AddAxisGuides(drawing, input, minimumY - height, maximumY + 5 * height)
        AddSpanDimensions(drawing, input, maximumY + 2.5 * height, height)
        AddSelectionText(drawing, -2 * height, maximumY + 1.5 * height, "THÉP TRÊN", 0.9 * height, ENUM_TextHAlign.Right, ENUM_Color.White)
        If bottomLane IsNot Nothing Then
            AddSelectionText(drawing, -2 * height, bottomLane.Y + 1.5 * height, "THÉP DƯỚI", 0.9 * height, ENUM_TextHAlign.Right, ENUM_Color.White)
        End If

        For Each lane As cSTR_RCB_SelectionLane In lanes
            If lane.Points Is Nothing OrElse lane.Points.Count = 0 Then
                Continue For
            End If

            For Each segment As cSTR_RCB_SelectionSegment In segments.Where(Function(item) item.LaneId = lane.Id)
                AddSelectionSegment(drawing, lane, segment)
            Next
            AddSelectionText(drawing, -2 * height, lane.Y, lane.Label, 0.7 * height, ENUM_TextHAlign.Right, ENUM_Color.White)

            For Each selectionPoint As cSTR_RCB_SelectionPoint In lane.Points
                If selectionPoint.PointType = ENUM_RCB_SelectionPointType.GeometryBreakpoint Then
                    Dim color = System.Windows.Media.Color.FromRgb(255, 179, 0)
                    If selectionPoint.CanJoinRebar Then
                        color = System.Windows.Media.Colors.Red
                    ElseIf selectionPoint.HasJoinDiameterMismatch Then
                        color = System.Windows.Media.Colors.MediumPurple
                    End If
                    Dim identity As cSTR_DrawingObject_IndentifyData = Nothing
                    If selectionPoint.CanJoinRebar AndAlso selectionPoint.X > 0D AndAlso selectionPoint.X < input.Return_Length_Total() Then
                        identity = New cSTR_DrawingObject_IndentifyData With {
                            .object_type = ENUM_ElementType.Model_Joint, .object_id = lane.Id,
                            .object_part_id = lane.Points.IndexOf(selectionPoint), .order_id = 3}
                    End If
                    AddSelectionDiamond(drawing, selectionPoint.X, lane.Y, 0.26 * height, color, 3, identity)
                ElseIf lane.Location <> ENUM_Beam_Bar_Loc.I_BAR Then
                    AddSelectionCircle(drawing, selectionPoint.X, lane.Y, 0.18 * height, ENUM_Color.White, ENUM_Color.White, 3)
                End If
            Next
        Next
        Return drawing
    End Function

    ''' <summary>
    ''' Trả tọa độ đầu thanh để sắp xếp các thanh từ trái sang phải; dữ liệu nút lỗi được đẩy xuống cuối danh sách.
    ''' </summary>
    Private Shared Function Merge_Continuous_Bars_ex_get_start_x(model As cSTR_RCB_INFO, bar As cSTR_Beam_Bar_Info) As Decimal
        Dim startX As Decimal
        If bar Is Nothing OrElse Not Try_Get_Node_X(model, bar.SNode, startX) Then
            Return Decimal.MaxValue
        End If
        Return startX
    End Function

    ''' <summary>
    ''' Kiểm tra hai thanh có chạm đầu-cuối và tương thích để nối; giữ breakpoint, đầu neo tay và trạm riêng/không rõ nguồn để không xóa mốc người dùng đã giữ cố định.
    ''' </summary>
    Private Shared Function Merge_Continuous_Bars_ex_can_merge(model As cSTR_RCB_INFO, leftBar As cSTR_Beam_Bar_Info, rightBar As cSTR_Beam_Bar_Info, supportFaces As Dictionary(Of ENUM_Beam_Bar_Layer, List(Of (SupportIndex As Integer, LeftPoint As cSTR_Point, RightPoint As cSTR_Point)))) As Boolean
        If leftBar Is Nothing OrElse rightBar Is Nothing OrElse leftBar Is rightBar Then
            Return False
        End If
        If leftBar.Info Is Nothing OrElse rightBar.Info Is Nothing Then
            Return False
        End If
        If leftBar.SNode Is Nothing OrElse leftBar.ENode Is Nothing OrElse rightBar.SNode Is Nothing OrElse rightBar.ENode Is Nothing Then
            Return False
        End If
        If (leftBar.PieceInfos IsNot Nothing AndAlso leftBar.PieceInfos.Count > 0) OrElse (rightBar.PieceInfos IsNot Nothing AndAlso rightBar.PieceInfos.Count > 0) Then Return False
        If leftBar.PieceAnchors?.Count > 0 OrElse rightBar.PieceAnchors?.Count > 0 Then Return False
        If (leftBar.HiddenPieces IsNot Nothing AndAlso leftBar.HiddenPieces.Count > 0) OrElse (rightBar.HiddenPieces IsNot Nothing AndAlso rightBar.HiddenPieces.Count > 0) Then Return False
        If leftBar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR OrElse rightBar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR Then
            Return False
        End If
        If leftBar.Layer_ID <> rightBar.Layer_ID OrElse leftBar.Loc_ID <> rightBar.Loc_ID Then
            Return False
        End If
        If leftBar.Info.N <> rightBar.Info.N OrElse leftBar.Info.Fi <> rightBar.Info.Fi OrElse leftBar.Info.A <> rightBar.Info.A Then
            Return False
        End If
        If leftBar.Cut_Rebar <> rightBar.Cut_Rebar Then
            Return False
        End If
        If leftBar.ENode.AnchorByManual OrElse rightBar.SNode.AnchorByManual Then
            Return False
        End If
        Dim leftJoint = leftBar.ENode
        Dim rightJoint = rightBar.SNode
        Dim leftStartX As Decimal
        Dim leftEndX As Decimal
        Dim rightStartX As Decimal
        Dim rightEndX As Decimal
        If Not Try_Get_Node_X(model, leftBar.SNode, leftStartX) Then
            Return False
        End If
        If Not Try_Get_Node_X(model, leftBar.ENode, leftEndX) Then
            Return False
        End If
        If Not Try_Get_Node_X(model, rightBar.SNode, rightStartX) Then
            Return False
        End If
        If Not Try_Get_Node_X(model, rightBar.ENode, rightEndX) Then
            Return False
        End If
        If leftEndX <= leftStartX OrElse rightEndX <= rightStartX Then
            Return False
        End If
        If Not leftEndX.KCS_Equals(rightStartX, 0.001) Then
            Return False
        End If
        If supportFaces IsNot Nothing Then
            Return Merge_Continuous_Bars_Ex_Meets_Support_Faces(model, leftBar, rightBar, supportFaces(leftBar.Layer_ID), leftStartX, leftEndX, rightEndX)
        End If
        If leftJoint.StationOrigin = ENUM_RCB_StationOrigin.Manual OrElse rightJoint.StationOrigin = ENUM_RCB_StationOrigin.Manual Then Return False
        If leftJoint.IsSpanStation AndAlso leftJoint.StationOrigin <> ENUM_RCB_StationOrigin.AutoLeft AndAlso leftJoint.StationOrigin <> ENUM_RCB_StationOrigin.AutoRight Then Return False
        If rightJoint.IsSpanStation AndAlso rightJoint.StationOrigin <> ENUM_RCB_StationOrigin.AutoLeft AndAlso rightJoint.StationOrigin <> ENUM_RCB_StationOrigin.AutoRight Then Return False
        Dim normalizedJointX As Decimal = Math.Round(leftEndX, 3, MidpointRounding.AwayFromZero)
        Dim breakpointSources As Dictionary(Of Decimal, List(Of String)) = AddLanePoints_ex_collect_breakpoints(model, leftBar.Layer_ID)
        If breakpointSources.ContainsKey(normalizedJointX) Then
            Return False
        End If
        Return True
    End Function

    ''' <summary>Chỉ bỏ mốc nối khi một thanh phủ đúng hai mép gối và thanh còn lại đi vào nhịp tiếp giáp.</summary>
    Private Shared Function Merge_Continuous_Bars_Ex_Meets_Support_Faces(model As cSTR_RCB_INFO, leftBar As cSTR_Beam_Bar_Info, rightBar As cSTR_Beam_Bar_Info, facesList As List(Of (SupportIndex As Integer, LeftPoint As cSTR_Point, RightPoint As cSTR_Point)), startX As Decimal, jointX As Decimal, endX As Decimal) As Boolean
        If Not leftBar.ENode.IsSpanStation OrElse Not rightBar.SNode.IsSpanStation Then Return False
        If leftBar.ENode.StationOrigin <> ENUM_RCB_StationOrigin.Manual OrElse rightBar.SNode.StationOrigin <> ENUM_RCB_StationOrigin.Manual Then Return False
        For Each faces In facesList
            Dim supportType = model.List_Support(faces.SupportIndex).type
            If supportType = ENUM_BeamSupportType.CONCRETE_SUPPORT OrElse supportType = ENUM_BeamSupportType.NONE OrElse supportType = ENUM_BeamSupportType.FREE Then Continue For
            Dim leftX As Decimal = faces.LeftPoint.X
            Dim rightX As Decimal = faces.RightPoint.X
            If rightX <= leftX Then Continue For
            Dim leftSpan As Integer = faces.SupportIndex - 1
            Dim rightSpan As Integer = faces.SupportIndex
            If jointX.KCS_Equals(rightX, 0.001D) AndAlso startX.KCS_Equals(leftX, 0.001D) Then
                Dim outer = leftBar.SNode
                If outer.IsSpanStation AndAlso outer.SpanIndex = leftSpan AndAlso outer.StationOrigin = ENUM_RCB_StationOrigin.Manual AndAlso Not outer.AnchorByManual AndAlso
                   leftBar.ENode.SpanIndex = rightSpan AndAlso rightBar.SNode.SpanIndex = rightSpan Then Return True
            End If
            If jointX.KCS_Equals(leftX, 0.001D) AndAlso endX.KCS_Equals(rightX, 0.001D) Then
                Dim outer = rightBar.ENode
                If outer.IsSpanStation AndAlso outer.SpanIndex = rightSpan AndAlso outer.StationOrigin = ENUM_RCB_StationOrigin.Manual AndAlso Not outer.AnchorByManual AndAlso
                   leftBar.ENode.SpanIndex = leftSpan AndAlso rightBar.SNode.SpanIndex = leftSpan Then Return True
            End If
        Next
        Return False
    End Function

    ''' <summary>
    ''' Tạo thanh nối mới với đầu ngoài của hai thanh nguồn và giữ ID/số hiệu cũ nhỏ hơn để ổn định chú thích.
    ''' </summary>
    Private Shared Function Merge_Continuous_Bars_ex_create_bar(leftBar As cSTR_Beam_Bar_Info, rightBar As cSTR_Beam_Bar_Info) As cSTR_Beam_Bar_Info
        Dim identityBar As cSTR_Beam_Bar_Info = leftBar
        If rightBar.id < leftBar.id Then
            identityBar = rightBar
        End If

        Dim mergedBar As New cSTR_Beam_Bar_Info()
        mergedBar.id = identityBar.id
        mergedBar.Info.N = identityBar.Info.N
        mergedBar.Info.Fi = identityBar.Info.Fi
        mergedBar.Info.A = identityBar.Info.A
        mergedBar.Info.SH = identityBar.Info.SH
        mergedBar.Layer_ID = leftBar.Layer_ID
        mergedBar.Loc_ID = leftBar.Loc_ID
        mergedBar.SNode = Merge_Continuous_Bars_ex_clone_node(leftBar.SNode)
        mergedBar.ENode = Merge_Continuous_Bars_ex_clone_node(rightBar.ENode)
        mergedBar.Cut_Rebar = leftBar.Cut_Rebar
        Return mergedBar
    End Function

    ''' <summary>
    ''' Sao chép độc lập một nút thép để thanh nối không thay đổi dữ liệu của hai thanh nguồn khi cần hoàn tác.
    ''' </summary>
    Private Shared Function Merge_Continuous_Bars_ex_clone_node(source As cSTR_Beam_Bar_Node) As cSTR_Beam_Bar_Node
        Dim clone As New cSTR_Beam_Bar_Node()
        clone.IsSpanStation = source.IsSpanStation
        clone.SpanIndex = source.SpanIndex
        clone.Distance = source.Distance
        clone.StationOrigin = source.StationOrigin
        clone.AnchorByManual = source.AnchorByManual
        clone.PreserveManualAnchorDimensions = source.PreserveManualAnchorDimensions
        clone.Type = source.Type
        clone.ID = source.ID
        clone.L1_User = source.L1_User
        clone.L2_User = source.L2_User
        If source.xPoint IsNot Nothing Then
            clone.xPoint = New cSTR_Point(source.xPoint.X, source.xPoint.Y)
        End If
        Return clone
    End Function

    ''' <summary>
    ''' Đặt nút thép chủ theo chỉ số gối và xóa thông tin vị trí trong nhịp cùng tọa độ dựng hình cũ.
    ''' </summary>
    Private Shared Sub SetMainBarNode(node As cSTR_Beam_Bar_Node, supportIndex As Integer)
        node.IsSpanStation = False
        node.SpanIndex = -1
        node.Distance = 0
        node.StationOrigin = ENUM_RCB_StationOrigin.Unknown
        node.ID = supportIndex
        node.xPoint = Nothing
    End Sub

    ''' <summary>
    ''' Giữ chiều cao chữ dương đã truyền vào hoặc dùng giá trị dự phòng để các hàng chọn vẫn hiển thị được.
    ''' </summary>
    Private Shared Function GetTextHeight(textHeight As Decimal) As Decimal
        If textHeight > 0 Then
            Return textHeight
        End If
        Return 50
    End Function

    ''' <summary>
    ''' Tính giới hạn cao nhất và thấp nhất của tuyến dầm từ cao độ hai đầu, chiều cao tiết diện và các đoạn nhấn.
    ''' </summary>
    Private Shared Sub GetBeamVerticalLimits(input As cSTR_RCB_INFO, ByRef minimumY As Decimal, ByRef maximumY As Decimal)
        minimumY = 0
        maximumY = 0
        Dim hasLimits As Boolean = False
        For Each span As cSTR_RCB_BEAM In input.List_Beam
            If span Is Nothing OrElse span.Section Is Nothing Then
                Continue For
            End If

            Dim referenceY As Decimal = molRender_Span.Get_Beam_Top_Datum(span.Section.H, input.IsFoundationBeam)
            Dim upperLimit = referenceY + Math.Max(span.StartLevel, span.EndLevel)
            Dim lowerLimit = referenceY + Math.Min(span.StartLevel, span.EndLevel) - span.Section.H
            If span.List_Profile IsNot Nothing Then
                For Each profile As cSTR_RCB_Profile In span.List_Profile
                    If profile Is Nothing Then
                        Continue For
                    End If
                    upperLimit += Math.Max(0, profile.Top)
                    lowerLimit += Math.Min(0, profile.Bottom)
                Next
            End If
            If hasLimits Then
                maximumY = Math.Max(maximumY, upperLimit)
                minimumY = Math.Min(minimumY, lowerLimit)
            Else
                maximumY = upperLimit
                minimumY = lowerLimit
                hasLimits = True
            End If
        Next
    End Sub

    ''' <summary>
    ''' Trả tên hiển thị của hàng chọn theo vị trí thép chủ I hoặc gia cường M, K và K3.
    ''' </summary>
    Private Shared Function GetLaneLabel(location As ENUM_Beam_Bar_Loc) As String
        Select Case location
            Case ENUM_Beam_Bar_Loc.I_BAR
                Return "Lớp 1 · I — Thép chủ"
            Case ENUM_Beam_Bar_Loc.M_BAR
                Return "Lớp 1 · M — Gia cường"
            Case ENUM_Beam_Bar_Loc.K_BAR
                Return "Lớp 2 · K"
            Case ENUM_Beam_Bar_Loc.K3_BAR
                Return "Lớp 3 · K3"
            Case Else
                Return String.Empty
        End Select
    End Function

    ''' <summary>
    ''' Tạo điểm chọn tại tim gối, hai mốc gia cường từ mép thông thủy đã làm tròn 50 mm và breakpoint hình học; giữ L/n theo tim cho làn I, gộp điểm trùng rồi sắp theo X.
    ''' </summary>
    Private Shared Sub AddLanePoints(lane As cSTR_RCB_SelectionLane, input As cSTR_RCB_INFO, breakpointSources As Dictionary(Of Decimal, List(Of String)))
        Dim divisor As Integer = GetSpanDivisor(lane.Layer, lane.Location)
        Dim pointByX As New Dictionary(Of Decimal, cSTR_RCB_SelectionPoint)()
        Dim spanStartX As Decimal = 0
        For spanIndex As Integer = 0 To input.List_Beam.Count - 1
            Dim span As cSTR_RCB_BEAM = input.List_Beam(spanIndex)
            If span Is Nothing OrElse span.Length <= 0 Then
                Continue For
            End If

            AddLanePoints_ex_add_point(pointByX, lane.Id, spanIndex, 0, spanStartX, "Gối " & (spanIndex + 1).ToString(), ENUM_RCB_SelectionPointType.Standard, 0)
            AddLanePoints_ex_add_point(pointByX, lane.Id, spanIndex, span.Length, spanStartX + span.Length, "Gối " & (spanIndex + 2).ToString(), ENUM_RCB_SelectionPointType.Standard, 0)
            Dim fractionDistance As Decimal = span.Length / divisor
            Dim leftDistance As Decimal = fractionDistance
            Dim rightDistance As Decimal = span.Length - fractionDistance
            If lane.Location <> ENUM_Beam_Bar_Loc.I_BAR Then
                If Not Try_Get_Standard_Stations(input, spanIndex, lane.Layer, lane.Location, leftDistance, rightDistance) Then
                    spanStartX += span.Length
                    Continue For
                End If
            End If
            Dim spanLabel As String = "Nhịp " & (spanIndex + 1).ToString() & " · "
            Dim leftOrigin = ENUM_RCB_StationOrigin.Manual
            Dim rightOrigin = ENUM_RCB_StationOrigin.Manual
            If lane.Location <> ENUM_Beam_Bar_Loc.I_BAR Then
                leftOrigin = ENUM_RCB_StationOrigin.AutoLeft
                rightOrigin = ENUM_RCB_StationOrigin.AutoRight
            End If
            AddLanePoints_ex_add_point(pointByX, lane.Id, spanIndex, leftDistance, spanStartX + leftDistance, spanLabel & "L/" & divisor.ToString(), ENUM_RCB_SelectionPointType.Standard, 0, leftOrigin)
            AddLanePoints_ex_add_point(pointByX, lane.Id, spanIndex, rightDistance, spanStartX + rightDistance, spanLabel & "L − L/" & divisor.ToString(), ENUM_RCB_SelectionPointType.Standard, 0, rightOrigin)
            spanStartX += span.Length
        Next

        Dim breakpointIndex As Integer = 1
        For Each item As KeyValuePair(Of Decimal, List(Of String)) In breakpointSources.OrderBy(Function(pair) pair.Key)
            Dim spanIndex As Integer
            Dim distance As Decimal
            AddLanePoints_ex_resolve_station(input, item.Key, spanIndex, distance)
            Dim sourceLabel As String = String.Join(" + ", item.Value.Distinct())
            Dim breakpointLabel As String = "B" & breakpointIndex.ToString(CultureInfo.InvariantCulture) & " · " & sourceLabel
            AddLanePoints_ex_add_point(pointByX, lane.Id, spanIndex, distance, item.Key, breakpointLabel, ENUM_RCB_SelectionPointType.GeometryBreakpoint, breakpointIndex)
            breakpointIndex += 1
        Next
        lane.Points = pointByX.Values.OrderBy(Function(selectionPoint) selectionPoint.X).ToList()
    End Sub

    ''' <summary>
    ''' Xác định nhịp chứa tọa độ toàn tuyến để lưu khoảng cách cục bộ cho điểm chọn breakpoint.
    ''' </summary>
    Private Shared Sub AddLanePoints_ex_resolve_station(input As cSTR_RCB_INFO, x As Decimal, ByRef spanIndex As Integer, ByRef distance As Decimal)
        spanIndex = Math.Max(0, input.List_Beam.Count - 1)
        distance = 0
        Dim spanStartX As Decimal = 0
        For index As Integer = 0 To input.List_Beam.Count - 1
            Dim span As cSTR_RCB_BEAM = input.List_Beam(index)
            If span Is Nothing OrElse span.Length <= 0 Then
                Continue For
            End If
            Dim spanEndX As Decimal = spanStartX + span.Length
            If x <= spanEndX + 0.001 Then
                spanIndex = index
                distance = Math.Max(0, Math.Min(span.Length, x - spanStartX))
                Return
            End If
            spanStartX = spanEndX
        Next
        If input.List_Beam.Count > 0 Then
            distance = input.List_Beam(spanIndex).Length
        End If
    End Sub

    ''' <summary>
    ''' Thêm điểm chọn cùng nguồn gốc; khi trùng tọa độ giữ điểm/nhãn xuất hiện trước, riêng breakpoint được ưu tiên và giữ cố định.
    ''' </summary>
    Private Shared Sub AddLanePoints_ex_add_point(pointByX As Dictionary(Of Decimal, cSTR_RCB_SelectionPoint), laneId As Integer, spanIndex As Integer, distance As Decimal, x As Decimal, label As String, pointType As ENUM_RCB_SelectionPointType, breakpointIndex As Integer, Optional stationOrigin As ENUM_RCB_StationOrigin = ENUM_RCB_StationOrigin.Manual)
        Dim normalizedX As Decimal = Math.Round(x, 3, MidpointRounding.AwayFromZero)
        If pointByX.ContainsKey(normalizedX) Then
            Dim existingPoint As cSTR_RCB_SelectionPoint = pointByX(normalizedX)
            If pointType = ENUM_RCB_SelectionPointType.GeometryBreakpoint Then
                existingPoint.PointType = pointType
                existingPoint.BreakpointIndex = breakpointIndex
                existingPoint.StationOrigin = ENUM_RCB_StationOrigin.Manual
                existingPoint.Label &= " · " & label
            End If
            Return
        End If

        Dim selectionPoint As New cSTR_RCB_SelectionPoint()
        selectionPoint.LaneId = laneId
        selectionPoint.SpanIndex = spanIndex
        selectionPoint.Distance = distance
        selectionPoint.StationOrigin = stationOrigin
        selectionPoint.X = normalizedX
        selectionPoint.Label = label
        selectionPoint.PointType = pointType
        selectionPoint.BreakpointIndex = breakpointIndex
        pointByX.Add(normalizedX, selectionPoint)
    End Sub

    ''' <summary>
    ''' Vẽ các đường trục đứt nét qua vị trí gối để căn các hàng chọn thép với sơ đồ nhịp.
    ''' </summary>
    Private Shared Sub AddAxisGuides(drawing As KCS_DrawingObjectData, input As cSTR_RCB_INFO, minimumY As Decimal, maximumY As Decimal)
        Dim axisPositions As New List(Of Decimal) From {0}
        Dim spanStartX As Decimal = 0
        For Each span As cSTR_RCB_BEAM In input.List_Beam
            If span Is Nothing OrElse span.Length <= 0 Then
                Continue For
            End If
            spanStartX += span.Length
            axisPositions.Add(spanStartX)
        Next

        For Each axisX As Decimal In axisPositions
            Dim linePoints As New List(Of cSTR_Point)()
            linePoints.Add(New cSTR_Point(axisX, minimumY))
            linePoints.Add(New cSTR_Point(axisX, maximumY))
            AddSelectionPolyline(drawing, linePoints, ENUM_Color.DimGray, ENUM_LineType.Dash, ENUM_LineThickness.Thin, -10)
        Next
    End Sub

    ''' <summary>
    ''' Bổ sung kích thước chiều dài bằng Add_DIM_X dùng chung và tên nhịp cho sơ đồ chọn thép, với tỷ lệ chữ thích hợp cho bản xem trước.
    ''' </summary>
    Private Shared Sub AddSpanDimensions(drawing As KCS_DrawingObjectData, input As cSTR_RCB_INFO, y As Decimal, textHeight As Decimal)
        Dim baseTextHeight As Decimal = Get_TextHeight(1)
        Dim drawScale As Integer = 1
        If baseTextHeight > 0 Then
            Dim requiredScale As Decimal = 0.65 * textHeight / baseTextHeight
            drawScale = Math.Max(1, CInt(Math.Ceiling(requiredScale)))
        End If

        Dim spanStartX As Decimal = 0
        For spanIndex As Integer = 0 To input.List_Beam.Count - 1
            Dim span As cSTR_RCB_BEAM = input.List_Beam(spanIndex)
            If span Is Nothing OrElse span.Length <= 0 Then
                Continue For
            End If

            drawing.Add_DIM_X(spanStartX, spanStartX + span.Length, y, 0.8D * textHeight, ENUM_SideValue.TopLeft, drawScale)
            Dim dimension As cSTR_DrawingDIM = DirectCast(drawing.Last(), cSTR_DrawingDIM)
            dimension.dim_linear_factor = 1
            dimension.text_string = span.Length.ToString("0.##", CultureInfo.InvariantCulture)
            dimension.stroke_color = ENUM_Color.Gray
            dimension.is_ForSelectObject = False
            dimension.is_NotForCAD = True

            Dim spanCentreX As Decimal = spanStartX + span.Length / 2
            Dim lengthTextY As Decimal = y + dimension.dim_foot + Get_TextSpace(drawScale)
            Dim lengthText As cSTR_DrawingText = AddSelectionText(drawing, spanCentreX, lengthTextY, dimension.text_string, Get_TextHeight(drawScale), ENUM_TextHAlign.Center, ENUM_Color.White)
            lengthText.vAlign = ENUM_TextVAlign.Baseline
            lengthText.xdata = "RCB_SPAN_LENGTH_" & spanIndex.ToString(CultureInfo.InvariantCulture)
            lengthText.indentify_data = New cSTR_DrawingObject_IndentifyData() With {
                .object_id = spanIndex,
                .object_part_id = spanIndex,
                .object_type = ENUM_ElementType.Text,
                .order_id = 2000000 + spanIndex
            }
            lengthText.is_ForSelectObject = True
            AddSelectionText(drawing, spanCentreX, y + 3 * textHeight, "Nhịp " & (spanIndex + 1).ToString(), 0.7 * textHeight, ENUM_TextHAlign.Center, ENUM_Color.Gray)
            spanStartX += span.Length
        Next
    End Sub

    ''' <summary>
    ''' Thêm đường đa đoạn phụ trợ chỉ dùng trong giao diện chọn, với màu và kiểu nét đã chỉ định, không xuất sang CAD.
    ''' </summary>
    Private Shared Function AddSelectionPolyline(drawing As KCS_DrawingObjectData, points As List(Of cSTR_Point), color As ENUM_Color, lineType As ENUM_LineType, thickness As ENUM_LineThickness, orderId As Integer) As cSTR_DrawingPolyline
        Dim polyline As New cSTR_DrawingPolyline()
        polyline.layer = ENUM_DrawingObjectLayer.KHONG_IN
        polyline.points = points
        polyline.stroke_color = color
        polyline.line_type = lineType
        polyline.line_thickness = thickness
        polyline.order_id = orderId
        polyline.is_ForSelectObject = False
        polyline.is_NotForCAD = True
        drawing.Add(polyline)
        Return polyline
    End Function

    ''' <summary>
    ''' Vẽ một đoạn có thể pick trên hàng thép và gán mã đoạn, mã hàng cùng XData để ánh xạ lựa chọn.
    ''' </summary>
    Private Shared Sub AddSelectionSegment(drawing As KCS_DrawingObjectData, lane As cSTR_RCB_SelectionLane, segment As cSTR_RCB_SelectionSegment)
        Dim points As New List(Of cSTR_Point)()
        points.Add(New cSTR_Point(segment.StartPoint.X, lane.Y))
        points.Add(New cSTR_Point(segment.EndPoint.X, lane.Y))

        Dim identifyData As New cSTR_DrawingObject_IndentifyData()
        identifyData.object_id = segment.Id
        identifyData.object_type = ENUM_ElementType.Model_Line
        identifyData.object_part_id = lane.Id
        identifyData.order_id = segment.Id

        Dim polyline As cSTR_DrawingPolyline = AddSelectionPolyline(drawing, points, ENUM_Color.Gray, ENUM_LineType.Continuous, ENUM_LineThickness.Thin, 1)
        polyline.indentify_data = identifyData
        polyline.xdata = "RCB_GUIDE_" & segment.Id.ToString(CultureInfo.InvariantCulture)
        polyline.is_ForSelectObject = True
    End Sub

    ''' <summary>
    ''' Vẽ chấm đánh dấu vị trí chọn trên hàng thép, chỉ phục vụ giao diện và không tham gia xuất CAD.
    ''' </summary>
    Private Shared Sub AddSelectionCircle(drawing As KCS_DrawingObjectData, x As Decimal, y As Decimal, radius As Decimal, color As ENUM_Color, fillColor As ENUM_Color, orderId As Integer)
        Dim circle As New cSTR_DrawingCircle()
        circle.layer = ENUM_DrawingObjectLayer.KHONG_IN
        circle.center_point = New cSTR_Point(x, y)
        circle.radius = radius
        circle.stroke_color = color
        circle.fill_brush = fillColor
        circle.order_id = orderId
        circle.is_ForSelectObject = False
        circle.is_NotForCAD = True
        drawing.Add(circle)
    End Sub

    ''' <summary>
    ''' Vẽ breakpoint bằng hình thoi màu RGB; định danh làn/điểm cho phép quét gối giữa, chỉ dùng trong giao diện.
    ''' </summary>
    Private Shared Sub AddSelectionDiamond(drawing As KCS_DrawingObjectData, x As Decimal, y As Decimal, radius As Decimal, color As System.Windows.Media.Color, orderId As Integer, identity As cSTR_DrawingObject_IndentifyData)
        Dim diamond As New cSTR_DrawingPolygon()
        diamond.layer = ENUM_DrawingObjectLayer.KHONG_IN
        diamond.points = New List(Of cSTR_Point) From {
            New cSTR_Point(x, y + radius),
            New cSTR_Point(x + radius, y),
            New cSTR_Point(x, y - radius),
            New cSTR_Point(x - radius, y)
        }
        diamond.fill_brush = ENUM_Color.byInput
        diamond.fill_brush_byInput = color
        diamond.stroke_color = ENUM_Color.byInput
        diamond.stroke_color_byInput = color
        diamond.opacity = 1D
        diamond.line_type = ENUM_LineType.Continuous
        diamond.line_thickness = ENUM_LineThickness.Thin
        diamond.order_id = orderId
        diamond.indentify_data = identity
        diamond.is_ForSelectObject = identity IsNot Nothing
        diamond.is_NotForCAD = True
        diamond.xdata = "RCB_JOIN_BREAKPOINT"
        drawing.Add(diamond)
    End Sub

    ''' <summary>
    ''' Thêm nhãn cho sơ đồ chọn thép với chiều cao, căn lề và màu yêu cầu; đánh dấu chữ chỉ dùng trong giao diện.
    ''' </summary>
    Private Shared Function AddSelectionText(drawing As KCS_DrawingObjectData, x As Decimal, y As Decimal, value As String, height As Decimal, alignment As ENUM_TextHAlign, color As ENUM_Color) As cSTR_DrawingText
        Dim text As New cSTR_DrawingText()
        text.layer = ENUM_DrawingObjectLayer.KHONG_IN
        text.insertPoint = New cSTR_Point(x, y)
        text.text_string = value
        text.height = height
        text.hAlign = alignment
        text.vAlign = ENUM_TextVAlign.Middle
        text.width_factor = 0.7
        text.stroke_color = color
        text.order_id = 4
        text.is_ForSelectObject = False
        text.is_NotForCAD = True
        drawing.Add(text)
        Return text
    End Function

End Class
