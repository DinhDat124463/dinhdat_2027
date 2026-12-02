Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Chuẩn bị mặt bằng từng thanh tại gối từ hình học thép thật; dùng chung dữ liệu cho preview và thao tác nối.</summary>
Partial Public NotInheritable Class clsRCB_RebarJoin
    ''' <summary>Ngưỡng chênh cao độ (mm) giữa hai đầu thanh. Từ ngưỡng này trở lên, người dùng xác nhận cặp nối trong khung Nối thép.</summary>
    Friend Const AutoJoinLevelOffset As Decimal = 50D
    ''' <summary>Định danh bắt đầu của cặp nối tự động trong kết quả dựng; tách khỏi dải ID của RebarJoins lưu dự án.</summary>
    Friend Const AutoJoinIdBase As Integer = 1000000

    ''' <summary>Gối giữa hai nhịp có tiết diện hợp lệ. Không còn yêu cầu cùng H hoặc khác B; cao độ hai đầu thanh được xét theo từng cặp khi nối.</summary>
    Friend Shared Function Can_Join_At_Support(model As cSTR_RCB_INFO, supportIndex As Integer, Optional regions As List(Of List(Of cSTR_Point)) = Nothing, Optional supportRegions As List(Of List(Of cSTR_Point)) = Nothing) As Boolean
        If model Is Nothing OrElse model.List_Beam Is Nothing OrElse supportIndex <= 0 OrElse supportIndex >= model.List_Beam.Count Then Return False
        Dim left = model.List_Beam(supportIndex - 1)?.Section
        Dim right = model.List_Beam(supportIndex)?.Section
        If left Is Nothing OrElse right Is Nothing Then Return False
        Return left.H > 0D AndAlso right.H > 0D AndAlso left.B > 0D AndAlso right.B > 0D
    End Function

    ''' <summary>Thông báo chung cho yêu cầu mở hoặc nối tại vị trí không phải gối giữa hai nhịp hợp lệ.</summary>
    Private Const JoinSectionMessage As String = "Chỉ nối thép tại gối giữa hai nhịp có tiết diện hợp lệ."

    ''' <summary>Tìm cặp nối theo ID trong RebarJoins của dự án hoặc trong các mảnh tự nối của kết quả dựng.</summary>
    ''' <returns>Cặp nối tương ứng; Nothing khi không tìm thấy.</returns>
    Friend Shared Function Find_Link(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), joinId As Integer) As cSTR_RCB_RebarJoin
        If joinId <= 0 Then Return Nothing
        Dim saved = model?.RebarJoins?.FirstOrDefault(Function(item) item.id = joinId)
        If saved IsNot Nothing OrElse rendered Is Nothing Then Return saved
        For Each group In rendered
            Dim piece = group.Segment_List.FirstOrDefault(Function(item) item.JoinId = joinId AndAlso item.AutoJoin IsNot Nothing)
            If piece IsNot Nothing Then Return piece.AutoJoin
        Next
        Return Nothing
    End Function

    ''' <summary>Gộp cặp nối lưu dự án và cặp tự nối của lượt dựng, theo thứ tự ID.</summary>
    Friend Shared Function Get_All_Links(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info)) As List(Of cSTR_RCB_RebarJoin)
        Dim result As New List(Of cSTR_RCB_RebarJoin)()
        If model?.RebarJoins IsNot Nothing Then result.AddRange(model.RebarJoins)
        If rendered IsNot Nothing Then
            For Each group In rendered
                result.AddRange(group.Segment_List.Where(Function(piece) piece.AutoJoin IsNot Nothing).Select(Function(piece) piece.AutoJoin))
            Next
        End If
        Return result.OrderBy(Function(item) item.id).ToList()
    End Function

    ''' <summary>Kiểm tra cặp chọn và lớp bảo vệ của đoạn nối qua hai mép gối và trả model độc lập để caller dựng thử.</summary>
    Public Shared Function Try_Join(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), preview As cSTR_RCB_JoinPreview, first As cSTR_RCB_JoinBar, second As cSTR_RCB_JoinBar, ByRef result As cSTR_RCB_INFO, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        result = Nothing
        If preview Is Nothing OrElse Not Can_Join_At_Support(model, preview.SupportIndex) Then
            msg_error.Add(JoinSectionMessage)
            Return False
        End If
        Dim link As cSTR_RCB_RebarJoin = Nothing
        If Not Try_Prepare_Link(model, rendered, preview, first, second, link, msg_error) Then Return False
        Dim candidate = clsRCB_Project.Clone_Model(model)
        Append_Link(candidate, link)
        result = candidate
        Return True
    End Function

    ''' <summary>Kiểm tra đủ các cặp được chọn tại gối rồi bỏ trên một bản sao để Designer nhận cả lượt hoặc giữ dữ liệu khi lỗi.</summary>
    Friend Shared Function Try_Unjoin(model As cSTR_RCB_INFO, supportIndex As Integer, joinIds As List(Of Integer), ByRef result As cSTR_RCB_INFO, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        result = Nothing
        Dim links = model?.RebarJoins
        If joinIds IsNot Nothing AndAlso joinIds.Any(Function(id) id >= AutoJoinIdBase) Then
            msg_error.Add("Mối nối tự động (chênh cao độ dưới " & AutoJoinLevelOffset.ToString("0") & " mm) không hủy được.")
            Return False
        End If
        If joinIds Is Nothing OrElse joinIds.Count = 0 OrElse links Is Nothing Then
            msg_error.Add("Chọn các thanh đã nối tại gối để hủy nối.")
            Return False
        End If
        Dim selectedIds As New HashSet(Of Integer)(joinIds)
        Dim existingIds As New HashSet(Of Integer)(links.Where(Function(link) link.SupportIndex = supportIndex).Select(Function(link) link.id))
        If selectedIds.Any(Function(id) id <= 0) OrElse Not selectedIds.IsSubsetOf(existingIds) Then
            msg_error.Add("Không tìm thấy đầy đủ các cặp nối đã chọn tại gối này.")
            Return False
        End If
        result = clsRCB_Project.Clone_Model(model)
        result.RebarJoins.RemoveAll(Function(link) selectedIds.Contains(link.id) AndAlso link.SupportIndex = supportIndex)
        Return True
    End Function

    ''' <summary>Kiểm tra hai đầu chọn và tạo liên kết chưa cấp ID cho cả thao tác đơn và theo lô.</summary>
    Private Shared Function Try_Prepare_Link(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), preview As cSTR_RCB_JoinPreview, first As cSTR_RCB_JoinBar, second As cSTR_RCB_JoinBar, ByRef link As cSTR_RCB_RebarJoin, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        link = Nothing
        Dim left = first
        Dim right = second
        If first IsNot Nothing AndAlso Not first.IsLeft Then
            left = second
            right = first
        End If
        If Not Try_Validate_Pair(model, rendered, preview, left, right, msg_error) Then Return False
        Dim sources = model.Design.Where(Function(bar) bar.Layer_ID = preview.Layer AndAlso bar.Loc_ID = preview.Location)
        If Not sources.Any(Function(bar) bar.id = left.BarId) OrElse Not sources.Any(Function(bar) bar.id = right.BarId) Then
            msg_error.Add("Hai thanh phải thuộc cùng hàng thép và cùng phía tại gối.")
            Return False
        End If
        link = New cSTR_RCB_RebarJoin With {
            .SupportIndex = preview.SupportIndex,
            .LeftBar = Copy_Reference(left), .RightBar = Copy_Reference(right),
            .LeftQuantity = Get_Source_Quantity(rendered, left), .RightQuantity = Get_Source_Quantity(rendered, right)}
        Return True
    End Function

    ''' <summary>Kiểm tra đúng hai đầu tự do theo thứ tự nhịp trước và sau, đường kính, cao độ và lớp bảo vệ.</summary>
    Private Shared Function Try_Validate_Pair(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), preview As cSTR_RCB_JoinPreview, left As cSTR_RCB_JoinBar, right As cSTR_RCB_JoinBar, msg_error As List(Of String), Optional ByRef joinedPath As List(Of cSTR_Point) = Nothing) As Boolean
        msg_error.Clear()
        If left Is Nothing OrElse right Is Nothing OrElse Not left.IsLeft OrElse right.IsLeft OrElse left.JoinId > 0 OrElse right.JoinId > 0 Then
            msg_error.Add("Chọn hai thanh chưa nối, mỗi thanh ở một nhịp của gối.")
            Return False
        End If
        If left.Diameter <> right.Diameter Then
            msg_error.Add("Không Join được: hai thanh khác đường kính.")
            Return False
        End If
        Return Try_Get_Join_Path(model, rendered, preview, left, right, msg_error, joinedPath)
    End Function

    ''' <summary>Cấp ID tiếp theo và thêm một liên kết đã kiểm tra vào bản sao ứng viên.</summary>
    Private Shared Sub Append_Link(candidate As cSTR_RCB_INFO, link As cSTR_RCB_RebarJoin)
        If candidate.RebarJoins Is Nothing Then candidate.RebarJoins = New List(Of cSTR_RCB_RebarJoin)()
        link.id = kcs_common.clsFunc.Get_NewID(candidate.RebarJoins.Cast(Of Object)())
        candidate.RebarJoins.Add(link)
    End Sub

    ''' <summary>Kiểm tra tuyến nối giữa hai mép gối cho một cặp trái/phải; dùng chung cho lệnh Join và trạng thái breakpoint.</summary>
    Private Shared Function Try_Get_Join_Path(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), preview As cSTR_RCB_JoinPreview, left As cSTR_RCB_JoinBar, right As cSTR_RCB_JoinBar, msg_error As List(Of String), Optional ByRef joinedPath As List(Of cSTR_Point) = Nothing) As Boolean
        msg_error.Clear()
        joinedPath = Nothing
        Try
            Dim joined = Join_Physical_Paths(model, preview.SupportIndex, left.Points, right.Points, preview.LeftFace, preview.RightFace, left.Diameter, preview.SupportRegion, preview.SupportRegions, preview.AllowLargeLevelOffset)
            Dim leftPiece = rendered.First(Function(item) item.bar_id = left.BarId).Segment_List(left.PieceIndex)
            Dim rightPiece = rendered.First(Function(item) item.bar_id = right.BarId).Segment_List(right.PieceIndex)
            Join_Paths(Get_Display_Path(leftPiece), Get_Display_Path(rightPiece), preview.LeftFace, preview.RightFace)
            joinedPath = joined
            Return True
        Catch ex As InvalidOperationException
            msg_error.Add("Không nối được thép: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Xét các cặp chưa nối cùng đường kính trong preview, dừng ở cặp có tuyến nối đủ lớp bảo vệ.</summary>
    Public Shared Function Has_Joinable_Pair(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), preview As cSTR_RCB_JoinPreview) As Boolean
        If preview Is Nothing OrElse Not Can_Join_At_Support(model, preview.SupportIndex) Then Return False
        Dim leftBars = preview.Bars.Where(Function(bar) bar.JoinId = 0 AndAlso bar.IsLeft).ToList()
        Dim rightBars = preview.Bars.Where(Function(bar) bar.JoinId = 0 AndAlso Not bar.IsLeft).ToList()
        Dim msg_error As New List(Of String)()
        For Each leftBar As cSTR_RCB_JoinBar In leftBars
            For Each rightBar As cSTR_RCB_JoinBar In rightBars
                If leftBar.Diameter <> rightBar.Diameter Then Continue For
                If Try_Get_Join_Path(model, rendered, preview, leftBar, rightBar, msg_error) Then Return True
            Next
        Next
        Return False
    End Function

    ''' <summary>Cập nhật khả năng nối một lần khi nhận lượt render; dựng các hàng vật lý một lần, không gọi lại pipeline hoặc thay model.</summary>
    Public Shared Function Try_Update_Join_Availability(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), regions As List(Of List(Of cSTR_Point)), supportRegions As List(Of List(Of cSTR_Point)), lanes As List(Of cSTR_RCB_SelectionLane), msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        For Each lane In lanes
            For Each point In lane.Points
                point.CanJoinRebar = False
                point.HasJoinDiameterMismatch = False
            Next
        Next
        If model.List_Beam.Count < 2 Then Return True
        Dim eligibleSupports = Enumerable.Range(1, model.List_Beam.Count - 1).
            Where(Function(index) Can_Join_At_Support(model, index, regions, supportRegions)).ToList()
        If eligibleSupports.Count = 0 Then Return True
        Dim physical As List(Of cSTR_RCB_Rebar3D) = Nothing
        If Not clsRCB_Rebar3D.Try_Build(model, rendered, regions, physical, msg_error) Then Return False
        Dim available As New List(Of cSTR_RCB_SelectionPoint)()
        Dim diameterMismatches As New List(Of cSTR_RCB_SelectionPoint)()
        Try
            For Each supportIndex In eligibleSupports
                Dim x = model.Return_Position_by_Point(supportIndex)
                For Each lane In lanes
                    Dim point = lane.Points.FirstOrDefault(Function(item) item.PointType = ENUM_RCB_SelectionPointType.GeometryBreakpoint AndAlso Math.Abs(item.X - x) < 0.001D)
                    If point Is Nothing Then Continue For
                    Dim preview = Create_Preview_From_Rows(model, rendered, regions, supportRegions, lane, supportIndex, physical)
                    ' Xét cả cặp có chênh cao độ từ 50 mm để đánh dấu những gối có thể nối trong khung Nối thép.
                    preview.AllowLargeLevelOffset = True
                    Dim hasJoinedBar = preview.Bars.Any(Function(bar) bar.JoinId > 0)
                    If hasJoinedBar OrElse Has_Joinable_Pair(model, rendered, preview) Then
                        available.Add(point)
                    Else
                        Dim leftBars = preview.Bars.Where(Function(bar) bar.JoinId = 0 AndAlso bar.IsLeft).ToList()
                        Dim rightBars = preview.Bars.Where(Function(bar) bar.JoinId = 0 AndAlso Not bar.IsLeft).ToList()
                        Dim leftDiameters As New HashSet(Of Integer)(leftBars.Select(Function(bar) bar.Diameter))
                        Dim rightDiameters = rightBars.Select(Function(bar) bar.Diameter)
                        If leftBars.Count > 0 AndAlso rightBars.Count > 0 AndAlso Not leftDiameters.Overlaps(rightDiameters) Then
                            diameterMismatches.Add(point)
                        End If
                    End If
                Next
            Next
            For Each point In available
                point.CanJoinRebar = True
            Next
            For Each point In diameterMismatches
                point.HasJoinDiameterMismatch = True
            Next
            Return True
        Catch ex As Exception
            msg_error.Add("Không xác định được breakpoint nối thép: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Lưu định danh thanh và đường kính, không lưu hình preview hoặc số hiệu cache vào dự án.</summary>
    Private Shared Function Copy_Reference(source As cSTR_RCB_JoinBar) As cSTR_RCB_JoinBar
        Return New cSTR_RCB_JoinBar With {.BarId = source.BarId, .PieceIndex = source.PieceIndex, .RowIndex = source.RowIndex, .IsLeft = source.IsLeft, .Diameter = source.Diameter}
    End Function

    ''' <summary>Lấy số thanh của mảnh trước khi tách các thanh đã nối để phát hiện thay đổi bố trí ngang.</summary>
    Private Shared Function Get_Source_Quantity(rendered As List(Of cSTR_Beam_Bar_Rendered_Info), reference As cSTR_RCB_JoinBar) As Integer
        Dim piece = rendered.First(Function(item) item.bar_id = reference.BarId).Segment_List(reference.PieceIndex)
        If piece.JoinOriginalInfo IsNot Nothing Then Return piece.JoinOriginalInfo.N
        Return piece.Info.N
    End Function

    ''' <summary>Thu đúng số thanh, số hiệu và vị trí ngang của hàng đã nối tại mặt cắt; không dàn lại các thanh còn lại.</summary>
    Public Shared Function Try_Get_Section_Layer(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), layer As ENUM_Beam_Bar_Layer, location As ENUM_Beam_Bar_Loc, x As Decimal, result As cSTR_RBS_RebarLayerInfo, Optional spanIndex As Integer = -1) As Boolean
        If model.RebarJoins Is Nothing OrElse model.RebarJoins.Count = 0 Then Return False
        Dim rows As New List(Of cSTR_RCB_Rebar3D)()
        Dim touched As Boolean = False
        For Each group In rendered
            Dim source = model.Design.First(Function(bar) bar.id = group.bar_id)
            If source.Layer_ID <> layer OrElse source.Loc_ID <> location Then Continue For
            For Each piece In group.Segment_List
                If piece.JoinPhysicalRows Is Nothing Then Continue For
                If piece.RenderPoints.Min(Function(point) point.X) >= x OrElse piece.RenderPoints.Max(Function(point) point.X) <= x Then Continue For
                touched = True
                rows.AddRange(piece.JoinPhysicalRows.Where(Function(row) row.Points.Min(Function(point) point.X) < x AndAlso row.Points.Max(Function(point) point.X) > x))
            Next
        Next
        If Not touched Then Return False
        result.IsEnabled = rows.Count > 0
        result.Quantity = rows.Count
        If rows.Count = 0 Then Return True
        result.Diameter = rows(0).Info.Fi
        Dim orderedRows = rows.Select(Function(row) New With {.Y = Get_Transverse_At_Station(row.Points, x), .Info = row.Info}).OrderBy(Function(item) item.Y).ToList()
        If spanIndex < 0 Then
            spanIndex = 0
            While spanIndex < model.List_Beam.Count - 1 AndAlso x > model.Return_Position_by_Point(spanIndex + 1)
                spanIndex += 1
            End While
        End If
        Dim spanSection = model.List_Beam(spanIndex).Section
        Dim centerY = spanSection.B / 2D - spanSection.Dx
        result.TransverseCoordinates = orderedRows.Select(Function(item) item.Y - centerY).ToList()
        result.TransverseBars = orderedRows.Select(Function(item) New cSTR_BAR_INFO With {.N = 1, .Fi = item.Info.Fi, .SH = item.Info.SH}).ToList()
        result.Labels = result.TransverseBars.Select(Function(item) item.SH).Distinct().ToList()
        result.Label = String.Join(",", result.Labels)
        Return True
    End Function

    ''' <summary>Lấy vị trí ngang thật tại mặt cắt, kể cả đoạn chuyển tiếp trong gối.</summary>
    Private Shared Function Get_Transverse_At_Station(points As List(Of cSTR_Point), x As Decimal) As Decimal
        For index As Integer = 1 To points.Count - 1
            Dim first = points(index - 1)
            Dim last = points(index)
            If Math.Abs(last.X - first.X) < 0.001D OrElse x < Math.Min(first.X, last.X) OrElse x > Math.Max(first.X, last.X) Then Continue For
            Return New cSTR_Line(first, last).Get_Y_by_X(x)
        Next
        Throw New InvalidOperationException("Không tìm được thân thanh tại mặt cắt đã chọn.")
    End Function

    ''' <summary>Kiểm tra toàn tuyến thanh theo bề rộng từng nhịp đến mép cột thật và tiết diện từng cột mà thân hoặc neo đi qua; không gán vùng cột kế bên cho nhịp hẹp.</summary>
    Private Shared Function Has_Cover(model As cSTR_RCB_INFO, points As List(Of cSTR_Point), diameter As Integer, supportRegions As List(Of List(Of cSTR_Point))) As Boolean
        If supportRegions Is Nothing OrElse supportRegions.Count <> model.List_Support.Count Then
            Throw New InvalidOperationException("Chưa có đầy đủ hình học gối để kiểm tra lớp bảo vệ của thanh nối.")
        End If
        Dim coverToCentre As Decimal = A_BV + diameter / 2D
        Dim columnFaces As New Dictionary(Of Integer, (Left As Decimal, Right As Decimal))()
        For supportIndex As Integer = 0 To model.List_Support.Count - 1
            Dim support = model.List_Support(supportIndex)
            Dim checkColumn As Boolean = support.type = ENUM_BeamSupportType.COLUMN OrElse
                support.type = ENUM_BeamSupportType.COLUMN_TOP OrElse support.type = ENUM_BeamSupportType.CONCRETE_SUPPORT
            If Not checkColumn Then Continue For
            Dim region = supportRegions(supportIndex)
            If region Is Nothing OrElse region.Count < 2 Then
                Throw New InvalidOperationException("Chưa có hình học cột tại gối " & (supportIndex + 1).ToString() & " để kiểm tra lớp bảo vệ của thanh nối.")
            End If
            Dim leftFace = region.Min(Function(point) point.X)
            Dim rightFace = region.Max(Function(point) point.X)
            columnFaces.Add(supportIndex, (leftFace, rightFace))
            Dim columnLimit = support.section.H / 2D - coverToCentre
            If Not Has_Cover_Ex_Check_Interval(points, leftFace, rightFace, columnLimit) Then Return False
        Next
        Dim minX = points.Min(Function(point) point.X)
        Dim maxX = points.Max(Function(point) point.X)
        For spanIndex As Integer = 0 To model.List_Beam.Count - 1
            Dim startX = model.Return_Position_by_Point(spanIndex)
            Dim endX = model.Return_Position_by_Point(spanIndex + 1)
            Dim column As (Left As Decimal, Right As Decimal)
            If columnFaces.TryGetValue(spanIndex, column) Then startX = column.Right
            If columnFaces.TryGetValue(spanIndex + 1, column) Then endX = column.Left
            If endX <= minX OrElse startX >= maxX Then Continue For
            Dim span = model.List_Beam(spanIndex)
            Dim stirrupDiameter As Decimal = 0D
            For Each zone In span.StirrupZones
                If zone.Info IsNot Nothing Then stirrupDiameter = Math.Max(stirrupDiameter, zone.Info.Fi)
            Next
            Dim spanLimit = span.Section.B / 2D - coverToCentre - stirrupDiameter
            Dim centerY = span.Section.B / 2D - span.Section.Dx
            If Not Has_Cover_Ex_Check_Interval(points, startX, endX, spanLimit, centerY) Then Return False
        Next
        Return True
    End Function

    ''' <summary>Kiểm tra hai đầu phần giao của từng đoạn thẳng với vùng bê tông theo X, đơn vị mm.</summary>
    Private Shared Function Has_Cover_Ex_Check_Interval(points As List(Of cSTR_Point), startX As Decimal, endX As Decimal, maximumTransverse As Decimal, Optional centerY As Decimal = 0D) As Boolean
        For index As Integer = 1 To points.Count - 1
            Dim first = points(index - 1)
            Dim last = points(index)
            Dim overlapStart = Math.Max(startX, Math.Min(first.X, last.X))
            Dim overlapEnd = Math.Min(endX, Math.Max(first.X, last.X))
            If overlapStart > overlapEnd Then Continue For
            Dim firstY = first.Y
            Dim lastY = last.Y
            If Math.Abs(last.X - first.X) > 0.001D Then
                Dim line As New cSTR_Line(first, last)
                firstY = line.Get_Y_by_X(overlapStart)
                lastY = line.Get_Y_by_X(overlapEnd)
            End If
            If Math.Max(Math.Abs(firstY - centerY), Math.Abs(lastY - centerY)) > maximumTransverse + 0.001D Then Return False
        Next
        Return True
    End Function

    ''' <summary>Áp dụng các cặp nối lên cache render sau cấp số gốc; mọi backend nhận cùng hình, số lượng và đường vật lý. Sau các cặp lưu dự án, tự nối các cặp ghép duy nhất có chênh cao độ dưới 50 mm; cặp tự nối chỉ nằm trong kết quả dựng.</summary>
    ''' <param name="model">Model tạm thuộc lượt render, không truyền trực tiếp model dự án khi bật lọc cặp nối.</param>
    ''' <param name="discardedJoinIds">Nothing giữ RebarJoins và báo lỗi khi có cặp không hợp lệ. Khi sửa Dx, truyền tập rỗng để thu ID và bỏ riêng cặp mất điều kiện trên model tạm; caller chỉ nhận sau khi toàn bộ lượt dựng thành công.</param>
    Public Shared Function Apply_Joins(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), regions As List(Of List(Of cSTR_Point)), supportRegions As List(Of List(Of cSTR_Point)), drawing As KCS_DrawingObjectData, msg_error As List(Of String), Optional discardedJoinIds As ISet(Of Integer) = Nothing) As Boolean
        msg_error.Clear()
        Dim hasSavedLinks = model.RebarJoins IsNot Nothing AndAlso model.RebarJoins.Count > 0
        ' Chỉ dựng thép 3D khi có cặp lưu hoặc có đầu thanh bị cắt tại gối giữa có thể tự nối.
        Dim hasSupportCuts = rendered.Any(Function(group) group.Segment_List.Any(Function(piece) piece.EndCutSupportIndex.GetValueOrDefault() > 0 OrElse piece.StartCutSupportIndex.GetValueOrDefault() > 0))
        If Not hasSavedLinks AndAlso Not hasSupportCuts Then Return True
        Dim physical As List(Of cSTR_RCB_Rebar3D) = Nothing
        If Not clsRCB_Rebar3D.Try_Build(model, rendered, regions, physical, msg_error) Then Return False
        Dim used As New HashSet(Of String)(StringComparer.Ordinal)
        Dim lastSuffix As New Dictionary(Of String, String)(StringComparer.Ordinal)
        Dim shapeMarks As New Dictionary(Of String, String)(StringComparer.Ordinal)
        Try
            If hasSavedLinks Then
                If discardedJoinIds IsNot Nothing Then
                    Dim retainedRows As New HashSet(Of String)(StringComparer.Ordinal)
                    For Each link In model.RebarJoins.OrderBy(Function(item) item.id)
                        Dim trialRows As New HashSet(Of String)(retainedRows, StringComparer.Ordinal)
                        Dim left As cSTR_RCB_Rebar3D = Nothing
                        Dim right As cSTR_RCB_Rebar3D = Nothing
                        Dim display As List(Of cSTR_Point) = Nothing
                        Try
                            Apply_Joins_Ex_Prepare_Link(model, rendered, supportRegions, physical, link, trialRows, left, right, display)
                            retainedRows = trialRows
                        Catch ex As InvalidOperationException
                            discardedJoinIds.Add(link.id)
                        End Try
                    Next
                    ' Chỉ sửa bản sao của lượt dựng thử; service nhận danh sách bỏ sau khi dựng thành công.
                    model.RebarJoins.RemoveAll(Function(link) discardedJoinIds.Contains(link.id))
                End If
                For Each link In model.RebarJoins.OrderBy(Function(item) item.id)
                    Apply_Joins_Ex_Apply_Link(model, rendered, supportRegions, physical, link, used, lastSuffix, shapeMarks, isAuto:=False)
                Next
            End If
            For Each link In Apply_Joins_Ex_Find_Auto_Links(model, rendered, regions, supportRegions, physical, used)
                Apply_Joins_Ex_Apply_Link(model, rendered, supportRegions, physical, link, used, lastSuffix, shapeMarks, isAuto:=True)
            Next
            If lastSuffix.Count = 0 Then Return True
            Apply_Joins_Ex_Keep_Base_Marks(rendered, lastSuffix.Keys, shapeMarks)
            For Each group In rendered
                For pieceIndex As Integer = 0 To group.Segment_List.Count - 1
                    Dim piece = group.Segment_List(pieceIndex)
                    If piece.JoinOriginalInfo Is Nothing AndAlso piece.JoinId = 0 Then Continue For
                    Dim partId = pieceIndex + 1
                    Dim entities = drawing.Where(Function(item) item.indentify_data IsNot Nothing AndAlso item.indentify_data.object_type = ENUM_ElementType.Slab_Rebar_Top AndAlso CInt(item.indentify_data.object_id) = group.bar_id AndAlso item.indentify_data.object_part_id = partId).ToList()
                    For Each entity In entities
                        If piece.Info.N = 0 Then
                            drawing.Remove(entity)
                        Else
                            Dim native = TryCast(entity, cSTR_DrawingStructureElement_Rebar)
                            If native IsNot Nothing Then native.info = piece.Info
                        End If
                    Next
                Next
                Dim marks = group.Segment_List.Where(Function(piece) piece.Info IsNot Nothing AndAlso piece.Info.N > 0).Select(Function(piece) piece.Mark).Distinct().ToList()
                ' Thanh nối lưu hình ở nhóm trái nhưng số hiệu cũng thuộc phần thanh nguồn phía phải.
                For Each link In Get_All_Links(model, rendered).Where(Function(item) item.RightBar.BarId = group.bar_id AndAlso item.LeftBar.BarId <> group.bar_id)
                    Dim owner = rendered.First(Function(item) item.bar_id = link.LeftBar.BarId)
                    Dim joinedMark = owner.Segment_List.First(Function(piece) piece.JoinId = link.id).Mark
                    If Not marks.Contains(joinedMark) Then marks.Add(joinedMark)
                Next
                Dim source = model.Design.First(Function(bar) bar.id = group.bar_id)
                source.Info.SH = String.Join(",", marks)
                model.RenderMarks.BarMarks(group.bar_id) = source.Info.SH
            Next
            model.RenderMarks.SourceKey = clsRCB_RebarMarks.Get_Source_Key(model, SYS_Config_Settings)
            Return True
        Catch ex As Exception
            msg_error.Add("Không nối được thép: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Kiểm tra nguồn và tuyến nối trước khi giảm số lượng hoặc vẽ; dùng chung khi dựng và lọc cặp mất điều kiện sau đổi Dx.</summary>
    Private Shared Function Apply_Joins_Ex_Prepare_Link(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), supportRegions As List(Of List(Of cSTR_Point)), physical As List(Of cSTR_RCB_Rebar3D), link As cSTR_RCB_RebarJoin, used As HashSet(Of String), ByRef left As cSTR_RCB_Rebar3D, ByRef right As cSTR_RCB_Rebar3D, ByRef display As List(Of cSTR_Point)) As List(Of cSTR_Point)
        If link.SupportIndex <= 0 OrElse link.SupportIndex >= model.List_Beam.Count Then Throw New InvalidOperationException("Gối của cặp nối đã thay đổi; hãy hoàn tác thao tác đổi sơ đồ hoặc cặp nối.")
        left = Apply_Joins_Ex_Find_Row(physical, link.LeftBar, used)
        right = Apply_Joins_Ex_Find_Row(physical, link.RightBar, used)
        Dim leftId = left.BarId
        Dim rightId = right.BarId
        Dim leftBar = model.Design.First(Function(item) item.id = leftId)
        Dim rightBar = model.Design.First(Function(item) item.id = rightId)
        If leftBar.Layer_ID <> rightBar.Layer_ID OrElse leftBar.Loc_ID <> rightBar.Loc_ID Then Throw New InvalidOperationException("Không Join được hai thanh khác lớp.")
        If left.Info.Fi <> right.Info.Fi Then Throw New InvalidOperationException("Không Join được: hai thanh khác đường kính.")
        If left.Info.N <> link.LeftQuantity OrElse right.Info.N <> link.RightQuantity Then Throw New InvalidOperationException("Số lượng thanh của cặp nối đã thay đổi; hãy hoàn tác cặp nối trước khi đổi bố trí.")
        Dim leftRendered = rendered.First(Function(item) item.bar_id = leftId)
        Dim rightRendered = rendered.First(Function(item) item.bar_id = rightId)
        Dim leftPiece = leftRendered.Segment_List(left.PieceIndex)
        Dim rightPiece = rightRendered.Segment_List(right.PieceIndex)
        Dim supportRegion = supportRegions(link.SupportIndex)
        Dim leftFace = supportRegion.Min(Function(point) point.X)
        Dim rightFace = supportRegion.Max(Function(point) point.X)
        If left.Points.Min(Function(point) point.X) >= leftFace OrElse left.Points.Max(Function(point) point.X) < leftFace OrElse right.Points.Max(Function(point) point.X) <= rightFace OrElse right.Points.Min(Function(point) point.X) > rightFace Then
            Throw New InvalidOperationException("Hai thanh không còn tiếp giáp đúng gối đã nối.")
        End If
        ' Cặp lưu dự án đã được người dùng chọn nối, kể cả chênh từ 50 mm; vẫn kiểm tra lớp bảo vệ.
        Dim joinedPoints = Join_Physical_Paths(model, link.SupportIndex, left.Points, right.Points, leftFace, rightFace, left.Info.Fi, supportRegion, supportRegions, allowLargeOffset:=True)
        display = Join_Paths(Get_Display_Path(leftPiece), Get_Display_Path(rightPiece), leftFace, rightFace)
        Return joinedPoints
    End Function

    ''' <summary>Dựng một thanh nối từ hai thanh nguồn: tách hai thanh khỏi mảnh gốc, cấp số hiệu theo hình và thêm mảnh nối vào nhóm trái của cache render.</summary>
    ''' <param name="isAuto">True với cặp tự nối của lượt dựng; mảnh nối giữ cặp trong AutoJoin để tra cứu, không ghi RebarJoins.</param>
    Private Shared Sub Apply_Joins_Ex_Apply_Link(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), supportRegions As List(Of List(Of cSTR_Point)), physical As List(Of cSTR_RCB_Rebar3D), link As cSTR_RCB_RebarJoin, used As HashSet(Of String), lastSuffix As Dictionary(Of String, String), shapeMarks As Dictionary(Of String, String), isAuto As Boolean)
        Dim left As cSTR_RCB_Rebar3D = Nothing
        Dim right As cSTR_RCB_Rebar3D = Nothing
        Dim display As List(Of cSTR_Point) = Nothing
        Dim joinedPoints = Apply_Joins_Ex_Prepare_Link(model, rendered, supportRegions, physical, link, used, left, right, display)
        Dim leftBar = model.Design.First(Function(item) item.id = left.BarId)
        Dim leftRendered = rendered.First(Function(item) item.bar_id = left.BarId)
        Dim rightRendered = rendered.First(Function(item) item.bar_id = right.BarId)
        Dim leftPiece = leftRendered.Segment_List(left.PieceIndex)
        Dim rightPiece = rightRendered.Segment_List(right.PieceIndex)
        Dim fabrication = Apply_Joins_Ex_Develop_Path(joinedPoints)
        Dim originalMark = leftPiece.Mark
        Dim shapeKey = originalMark & ":" & Apply_Joins_Ex_Get_Shape_Key(joinedPoints)
        Dim mark As String = Nothing
        If Not shapeMarks.TryGetValue(shapeKey, mark) Then
            Dim suffix As String = Nothing
            If lastSuffix.TryGetValue(originalMark, suffix) Then
                suffix = kcs_common.clsFunc.AutoLabel_Grid(suffix)
            Else
                suffix = "A"
            End If
            lastSuffix(originalMark) = suffix
            mark = originalMark & suffix
            shapeMarks.Add(shapeKey, mark)
        End If
        Apply_Joins_Ex_Remove_Row(leftPiece, left, physical)
        Apply_Joins_Ex_Remove_Row(rightPiece, right, physical)
        Dim joinedInfo As New cSTR_BAR_INFO With {.N = 1, .Fi = left.Info.Fi, .SH = mark}
        Dim joinedIndex = leftRendered.Segment_List.Count
        Dim joinedRow As New cSTR_RCB_Rebar3D With {
            .BarId = left.BarId, .PieceIndex = joinedIndex, .RowIndex = 0, .BarLocation = leftBar.Loc_ID,
            .Info = joinedInfo, .Points = joinedPoints}
        Dim length As Decimal = 0D
        For index As Integer = 1 To joinedPoints.Count - 1
            length += Helper_Math.Return_Khoang_Cach_3D(joinedPoints(index - 1), joinedPoints(index))
        Next
        Dim joined As New cSTR_Beam_Bar_Rendered_Segment With {
            .JoinId = link.id, .Info = joinedInfo, .Mark = mark, .Point_List = display, .RenderPoints = display,
            .FabricationPoints = fabrication, .Length_ORG = length, .Length_CutRebar = length,
            .JoinPhysicalRows = New List(Of cSTR_RCB_Rebar3D) From {joinedRow}}
        If isAuto Then joined.AutoJoin = link
        leftRendered.Segment_List.Add(joined)
        molRender_Span.RCB_Render_Ex_Add_Rebar(display, joinedInfo, left.BarId, joinedIndex + 1)
    End Sub

    ''' <summary>Ghép các đầu thanh cùng đường kính của một hàng tại gối để tự nối. Hai bên cùng số thanh thì ghép thanh thứ i bên trái với thanh thứ i bên phải theo vị trí ngang tại mép gối, để các đoạn nối không cắt chéo. Số thanh khác nhau thì chỉ nhận cặp mà mỗi đầu có đúng một đối tác hợp lệ. Mỗi cặp phải chênh trên 0 và dưới 50 mm và đủ lớp bảo vệ.</summary>
    Private Shared Function Apply_Joins_Ex_Pair_Group(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), preview As cSTR_RCB_JoinPreview, leftBars As List(Of cSTR_RCB_JoinBar), rightBars As List(Of cSTR_RCB_JoinBar), msg_error As List(Of String)) As List(Of (Left As cSTR_RCB_JoinBar, Right As cSTR_RCB_JoinBar))
        Dim result As New List(Of (Left As cSTR_RCB_JoinBar, Right As cSTR_RCB_JoinBar))()
        If leftBars.Count = rightBars.Count Then
            Dim orderedLeft = leftBars.OrderBy(Function(bar) Apply_Joins_Ex_Get_Face_Transverse(bar.Points, preview.LeftFace, True)).ToList()
            Dim orderedRight = rightBars.OrderBy(Function(bar) Apply_Joins_Ex_Get_Face_Transverse(bar.Points, preview.RightFace, False)).ToList()
            For index As Integer = 0 To orderedLeft.Count - 1
                Dim leftBar = orderedLeft(index)
                Dim rightBar = orderedRight(index)
                If Not Apply_Joins_Ex_Is_Auto_Offset(leftBar, rightBar, preview) Then Continue For
                If Not Try_Get_Join_Path(model, rendered, preview, leftBar, rightBar, msg_error) Then Continue For
                result.Add((leftBar, rightBar))
            Next
            Return result
        End If
        Dim valid As New List(Of (Left As cSTR_RCB_JoinBar, Right As cSTR_RCB_JoinBar))()
        For Each leftBar In leftBars
            For Each rightBar In rightBars
                If Not Apply_Joins_Ex_Is_Auto_Offset(leftBar, rightBar, preview) Then Continue For
                If Not Try_Get_Join_Path(model, rendered, preview, leftBar, rightBar, msg_error) Then Continue For
                valid.Add((leftBar, rightBar))
            Next
        Next
        For Each pair In valid
            Dim leftMatches = valid.Where(Function(item) item.Left Is pair.Left).Count()
            Dim rightMatches = valid.Where(Function(item) item.Right Is pair.Right).Count()
            If leftMatches = 1 AndAlso rightMatches = 1 Then result.Add(pair)
        Next
        Return result
    End Function

    ''' <summary>Vị trí ngang (mm) của thanh tại mép gối; đầu không cắt được qua mép thì lấy điểm cuối gần gối của đường thanh.</summary>
    Private Shared Function Apply_Joins_Ex_Get_Face_Transverse(points As List(Of cSTR_Point), face As Decimal, isLeft As Boolean) As Decimal
        Try
            Dim trimmed = Join_Paths_Ex_Trim(points, face, isLeft)
            If isLeft Then Return trimmed.Last().Y
            Return trimmed(0).Y
        Catch ex As InvalidOperationException
            Dim ordered = points.OrderBy(Function(point) point.X).ToList()
            If isLeft Then Return ordered.Last().Y
            Return ordered(0).Y
        End Try
    End Function

    ''' <summary>Tìm các cặp tự nối tại gối giữa theo từng hàng và đường kính; cách ghép theo Apply_Joins_Ex_Pair_Group. Bỏ qua thanh đã thuộc cặp lưu dự án và đường kính có gối quá rộng đã đồng ý tách (`Is_Wide_Support_Split`), vì gối rộng chỉ nối tay.</summary>
    ''' <returns>Các cặp có ID từ AutoJoinIdBase, chưa áp vào cache render.</returns>
    Private Shared Function Apply_Joins_Ex_Find_Auto_Links(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), regions As List(Of List(Of cSTR_Point)), supportRegions As List(Of List(Of cSTR_Point)), physical As List(Of cSTR_RCB_Rebar3D), used As HashSet(Of String)) As List(Of cSTR_RCB_RebarJoin)
        Dim result As New List(Of cSTR_RCB_RebarJoin)()
        Dim nextId = AutoJoinIdBase
        Dim barRows = model.Design.Select(Function(bar) (Layer:=bar.Layer_ID, Location:=bar.Loc_ID)).Distinct().ToList()
        Dim msg_error As New List(Of String)()
        For supportIndex As Integer = 1 To model.List_Beam.Count - 1
            If Not Can_Join_At_Support(model, supportIndex) Then Continue For
            If supportRegions Is Nothing OrElse supportRegions.Count <= supportIndex OrElse supportRegions(supportIndex) Is Nothing OrElse supportRegions(supportIndex).Count < 2 Then Continue For
            Dim currentSupport = supportIndex
            Dim hasCut = rendered.Any(Function(group) group.Segment_List.Any(Function(piece) piece.EndCutSupportIndex.GetValueOrDefault(-1) = currentSupport OrElse piece.StartCutSupportIndex.GetValueOrDefault(-1) = currentSupport))
            If Not hasCut Then Continue For
            For Each barRow In barRows
                Dim lane As New cSTR_RCB_SelectionLane With {.Layer = barRow.Layer, .Location = barRow.Location}
                Dim preview = Create_Preview_From_Rows(model, rendered, regions, supportRegions, lane, supportIndex, physical)
                Dim leftBars = preview.Bars.Where(Function(bar) bar.JoinId = 0 AndAlso bar.IsLeft AndAlso Not used.Contains(Get_Row_Key(bar))).ToList()
                Dim rightBars = preview.Bars.Where(Function(bar) bar.JoinId = 0 AndAlso Not bar.IsLeft AndAlso Not used.Contains(Get_Row_Key(bar))).ToList()
                Dim pairs As New List(Of (Left As cSTR_RCB_JoinBar, Right As cSTR_RCB_JoinBar))()
                Dim isTop As Boolean = barRow.Layer = ENUM_Beam_Bar_Layer.TOP
                For Each diameter In leftBars.Select(Function(bar) bar.Diameter).Distinct()
                    Dim currentDiameter = diameter
                    ' Gối cắt vì quá rộng chỉ được nối tay.
                    If molRender_Support.Is_Wide_Support_Split(model.List_Support(supportIndex), currentDiameter, isTop) Then Continue For
                    Dim leftGroup = leftBars.Where(Function(bar) bar.Diameter = currentDiameter).ToList()
                    Dim rightGroup = rightBars.Where(Function(bar) bar.Diameter = currentDiameter).ToList()
                    If rightGroup.Count = 0 Then Continue For
                    pairs.AddRange(Apply_Joins_Ex_Pair_Group(model, rendered, preview, leftGroup, rightGroup, msg_error))
                Next
                For Each pair In pairs
                    Dim link As New cSTR_RCB_RebarJoin With {
                        .id = nextId, .SupportIndex = supportIndex,
                        .LeftBar = Copy_Reference(pair.Left), .RightBar = Copy_Reference(pair.Right),
                        .LeftQuantity = Get_Source_Quantity(rendered, pair.Left), .RightQuantity = Get_Source_Quantity(rendered, pair.Right)}
                    nextId += 1
                    result.Add(link)
                Next
            Next
        Next
        Return result
    End Function

    ''' <summary>Kiểm tra nhanh trên đường mặt đứng hiển thị xem lượt dựng có hai đầu thanh cắt tại cùng gối giữa, cùng hàng, chênh cao độ trên 0 và dưới 50 mm, bỏ qua thanh có gối quá rộng so với Ø đã đồng ý tách. Renderer dùng kết quả để dựng nối trước DIM như dầm đã có cặp nối; không dựng thép 3D.</summary>
    Friend Shared Function Has_Auto_Join_Candidate(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), supportRegions As List(Of List(Of cSTR_Point))) As Boolean
        If model?.List_Beam Is Nothing OrElse rendered Is Nothing OrElse supportRegions Is Nothing Then Return False
        Dim bars = model.Design.ToDictionary(Function(bar) bar.id)
        For supportIndex As Integer = 1 To model.List_Beam.Count - 1
            If supportRegions.Count <= supportIndex OrElse supportRegions(supportIndex) Is Nothing OrElse supportRegions(supportIndex).Count < 2 Then Continue For
            Dim leftFace = supportRegions(supportIndex).Min(Function(point) point.X)
            Dim rightFace = supportRegions(supportIndex).Max(Function(point) point.X)
            Dim ends As New List(Of (Layer As ENUM_Beam_Bar_Layer, Location As ENUM_Beam_Bar_Loc, Path As List(Of cSTR_Point), IsLeft As Boolean))()
            For Each group In rendered
                Dim bar As cSTR_Beam_Bar_Info = Nothing
                If Not bars.TryGetValue(group.bar_id, bar) Then Continue For
                Dim isTop As Boolean = bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP
                If bar.Info IsNot Nothing AndAlso molRender_Support.Is_Wide_Support_Split(model.List_Support(supportIndex), bar.Info.Fi, isTop) Then Continue For
                For Each piece In group.Segment_List
                    If piece.RenderPoints Is Nothing OrElse piece.RenderPoints.Count < 2 Then Continue For
                    If piece.EndCutSupportIndex.GetValueOrDefault(-1) = supportIndex Then ends.Add((bar.Layer_ID, bar.Loc_ID, Get_Display_Path(piece), True))
                    If piece.StartCutSupportIndex.GetValueOrDefault(-1) = supportIndex Then ends.Add((bar.Layer_ID, bar.Loc_ID, Get_Display_Path(piece), False))
                Next
            Next
            For Each leftEnd In ends.Where(Function(item) item.IsLeft)
                For Each rightEnd In ends.Where(Function(item) Not item.IsLeft AndAlso item.Layer = leftEnd.Layer AndAlso item.Location = leftEnd.Location)
                    Dim offset As Decimal
                    Try
                        offset = Get_Level_Offset_Ex_Elevation(leftEnd.Path, rightEnd.Path, leftFace, rightFace)
                    Catch ex As InvalidOperationException
                        Continue For
                    End Try
                    If offset > 0.001D AndAlso offset < AutoJoinLevelOffset Then Return True
                Next
            Next
        Next
        Return False
    End Function

    ''' <summary>True khi hai đầu thanh chênh cao độ lớn hơn 0 và nhỏ hơn ngưỡng tự nối 50 mm; hai thân khác độ dốc thì không tự nối.</summary>
    Private Shared Function Apply_Joins_Ex_Is_Auto_Offset(leftBar As cSTR_RCB_JoinBar, rightBar As cSTR_RCB_JoinBar, preview As cSTR_RCB_JoinPreview) As Boolean
        Dim offset As Decimal
        Try
            offset = Get_Level_Offset(leftBar.Points, rightBar.Points, preview.LeftFace, preview.RightFace)
        Catch ex As InvalidOperationException
            Return False
        End Try
        Return offset > 0.001D AndAlso offset < AutoJoinLevelOffset
    End Function

    ''' <summary>Giữ số gốc trước hậu tố khi toàn bộ thanh mang số gốc đã được nối, đồng bộ thông số của mảnh và thanh vật lý.</summary>
    Private Shared Sub Apply_Joins_Ex_Keep_Base_Marks(rendered As List(Of cSTR_Beam_Bar_Rendered_Info), originalMarks As IEnumerable(Of String), shapeMarks As Dictionary(Of String, String))
        Dim activePieces = rendered.SelectMany(Function(group) group.Segment_List).Where(Function(piece) piece.Info IsNot Nothing AndAlso piece.Info.N > 0).ToList()
        For Each originalMark In originalMarks
            If activePieces.Any(Function(piece) piece.Mark = originalMark) Then Continue For
            Dim shapePrefix As String = originalMark & ":"
            Dim joinedMarks As New HashSet(Of String)(shapeMarks.Where(Function(shape) shape.Key.StartsWith(shapePrefix, StringComparison.Ordinal)).Select(Function(shape) shape.Value), StringComparer.Ordinal)
            Dim joinedPieces = activePieces.Where(Function(piece) piece.JoinId > 0 AndAlso joinedMarks.Contains(piece.Mark)).OrderBy(Function(piece) piece.JoinId).ToList()
            Dim replacements As New Dictionary(Of String, String)(StringComparer.Ordinal)
            Dim suffix As String = Nothing
            For Each piece In joinedPieces
                If replacements.ContainsKey(piece.Mark) Then Continue For
                Dim mark As String = originalMark
                If replacements.Count > 0 Then
                    If suffix Is Nothing Then
                        suffix = "A"
                    Else
                        suffix = kcs_common.clsFunc.AutoLabel_Grid(suffix)
                    End If
                    mark &= suffix
                End If
                replacements.Add(piece.Mark, mark)
            Next
            For Each piece In joinedPieces
                piece.Mark = replacements(piece.Mark)
                piece.Info.SH = piece.Mark
                For Each row In piece.JoinPhysicalRows
                    row.Info.SH = piece.Mark
                Next
            Next
        Next
    End Sub
    ''' <summary>Tìm thanh riêng theo định danh nguồn và chặn dùng một thanh cho hai cặp nối độc lập.</summary>
    Private Shared Function Apply_Joins_Ex_Find_Row(rows As List(Of cSTR_RCB_Rebar3D), reference As cSTR_RCB_JoinBar, used As HashSet(Of String)) As cSTR_RCB_Rebar3D
        If reference Is Nothing Then Throw New InvalidOperationException("Cặp nối thiếu thanh nguồn.")
        Dim row = rows.FirstOrDefault(Function(item) item.BarId = reference.BarId AndAlso item.PieceIndex = reference.PieceIndex AndAlso item.RowIndex = reference.RowIndex)
        If row Is Nothing Then Throw New InvalidOperationException("Không tìm được thanh nguồn của cặp nối; bố trí đã thay đổi.")
        If Not used.Add(Get_Row_Key(reference)) Then Throw New InvalidOperationException("Thanh đã thuộc một cặp nối khác.")
        Return row
    End Function

    ''' <summary>Nhận diện một thanh nguồn xuyên suốt các lần quét, chọn và dựng lại model.</summary>
    Private Shared Function Get_Row_Key(reference As cSTR_RCB_JoinBar) As String
        Return reference.BarId & ":" & reference.PieceIndex & ":" & reference.RowIndex
    End Function

    ''' <summary>Giữ vị trí từng thanh còn lại khi lấy một thanh ra khỏi nhóm, không dàn lại khoảng cách theo số lượng giảm.</summary>
    Private Shared Sub Apply_Joins_Ex_Remove_Row(piece As cSTR_Beam_Bar_Rendered_Segment, row As cSTR_RCB_Rebar3D, allRows As List(Of cSTR_RCB_Rebar3D))
        If piece.JoinOriginalInfo Is Nothing Then
            piece.JoinOriginalInfo = New cSTR_BAR_INFO With {.N = piece.Info.N, .Fi = piece.Info.Fi, .A = piece.Info.A, .SH = piece.Info.SH}
            piece.JoinPhysicalRows = allRows.Where(Function(item) item.BarId = row.BarId AndAlso item.PieceIndex = row.PieceIndex).ToList()
            piece.Info = New cSTR_BAR_INFO With {.N = piece.Info.N, .Fi = piece.Info.Fi, .A = piece.Info.A, .SH = piece.Info.SH}
        End If
        piece.JoinPhysicalRows.Remove(row)
        piece.Info.N -= 1
    End Sub

    ''' <summary>Lấy đường mặt đứng và bỏ mũi ký hiệu M, giữ neo thật ở đầu ngoài.</summary>
    Private Shared Function Get_Display_Path(piece As cSTR_Beam_Bar_Rendered_Segment) As List(Of cSTR_Point)
        Dim points = piece.RenderPoints.ToList()
        If piece.HasDisplayEndHook Then points.RemoveAt(points.Count - 1)
        If piece.HasDisplayStartHook Then points.RemoveAt(0)
        Return points
    End Function

    ''' <summary>Giữ hai thân ở tọa độ gốc và nối hai giao điểm với mép gối bằng một đoạn thẳng 3D. Khi hai đầu lệch cao độ, đoạn này là đoạn bẻ xiên chạy hết bề rộng gối.</summary>
    ''' <param name="supportRegion">Biên bê tông của gối trên mặt đứng; Nothing thì bỏ qua kiểm tra lớp bảo vệ phương đứng của đoạn xiên.</param>
    ''' <param name="supportRegions">Biên gối đã dựng của toàn tuyến để phân biệt vùng nhịp và cột, kể cả tại neo ngoài cặp nối.</param>
    ''' <param name="allowLargeOffset">True cho phép chênh cao độ từ 50 mm trở lên.</param>
    Private Shared Function Join_Physical_Paths(model As cSTR_RCB_INFO, supportIndex As Integer, left As List(Of cSTR_Point), right As List(Of cSTR_Point), leftFace As Decimal, rightFace As Decimal, diameter As Integer, supportRegion As List(Of cSTR_Point), supportRegions As List(Of List(Of cSTR_Point)), allowLargeOffset As Boolean) As List(Of cSTR_Point)
        If rightFace <= leftFace Then Throw New InvalidOperationException("Hai mép gối phải xác định được một đoạn nối.")
        Dim offset = Get_Level_Offset(left, right, leftFace, rightFace)
        Join_Physical_Paths_Ex_Check_Offset(offset, allowLargeOffset)
        Dim first = Join_Paths_Ex_Trim(left, leftFace, True)
        Dim last = Join_Paths_Ex_Trim(right, rightFace, False)
        first.AddRange(last)
        If Not Has_Cover(model, first, diameter, supportRegions) Then
            Throw New InvalidOperationException("Đoạn thép nối qua hai mép gối không đủ lớp bảo vệ.")
        End If
        If offset > 0.001D AndAlso Not Has_Vertical_Cover(supportRegion, first, leftFace, rightFace, diameter) Then
            Throw New InvalidOperationException("Đoạn bẻ xiên trong gối không đủ lớp bảo vệ theo phương đứng.")
        End If
        Return first
    End Function

    ''' <summary>Kiểm tra điều kiện xác nhận cặp thanh chênh cao độ từ 50 mm trở lên.</summary>
    Private Shared Sub Join_Physical_Paths_Ex_Check_Offset(offset As Decimal, allowLargeOffset As Boolean)
        If offset <= 0.001D Then Return
        If offset >= AutoJoinLevelOffset AndAlso Not allowLargeOffset Then
            Throw New InvalidOperationException("Hai thanh chênh cao độ " & offset.ToString("0") & " mm tại gối. Mở khung Nối thép và xác nhận cặp thanh để nối bẻ xiên.")
        End If
    End Sub

    ''' <summary>Đo chênh cao độ (mm) giữa đầu thân phải tại mép phải gối và đường kéo dài thân trái; báo lỗi khi hai thân khác độ dốc hoặc không có thân dọc tới gối.</summary>
    ''' <param name="left">Đường thanh nhịp trái, X dọc dầm và Z cao độ.</param>
    ''' <param name="right">Đường thanh nhịp phải, X dọc dầm và Z cao độ.</param>
    Friend Shared Function Get_Level_Offset(left As List(Of cSTR_Point), right As List(Of cSTR_Point), leftFace As Decimal, rightFace As Decimal) As Decimal
        Dim leftElevation = left.Select(Function(point) New cSTR_Point(point.X, point.Z)).ToList()
        Dim rightElevation = right.Select(Function(point) New cSTR_Point(point.X, point.Z)).ToList()
        Return Get_Level_Offset_Ex_Elevation(leftElevation, rightElevation, leftFace, rightFace)
    End Function

    ''' <summary>Đo chênh trên đường mặt đứng 2D (X, Y cao độ); dùng chung cho thanh vật lý và đường hiển thị.</summary>
    Private Shared Function Get_Level_Offset_Ex_Elevation(left As List(Of cSTR_Point), right As List(Of cSTR_Point), leftFace As Decimal, rightFace As Decimal) As Decimal
        Dim first = Join_Paths_Ex_Trim(left, leftFace, True)
        Dim last = Join_Paths_Ex_Trim(right, rightFace, False)
        If first.Count < 2 OrElse last.Count < 2 Then Throw New InvalidOperationException("Thiếu đoạn thân ở hai phía gối để nối liền.")
        Dim leftBody As New cSTR_Line(first(first.Count - 2), first.Last())
        Dim rightBody As New cSTR_Line(last(0), last(1))
        If Math.Abs(leftBody.X2 - leftBody.X1) < 0.001D OrElse Math.Abs(rightBody.X2 - rightBody.X1) < 0.001D Then Throw New InvalidOperationException("Đầu thanh ở gối không nằm trên đoạn thân dọc để nối liền.")
        Dim leftSlope = (leftBody.Y2 - leftBody.Y1) / (leftBody.X2 - leftBody.X1)
        Dim rightSlope = (rightBody.Y2 - rightBody.Y1) / (rightBody.X2 - rightBody.X1)
        If Math.Abs(leftSlope - rightSlope) > 0.0001D Then
            Throw New InvalidOperationException("Hai thanh khác độ dốc tại gối, không thể nối liền.")
        End If
        Return Math.Abs(leftBody.Get_Y_by_X(last(0).X) - last(0).Y)
    End Function

    ''' <summary>Kiểm tra đoạn bẻ xiên bên trong gối nằm trong biên bê tông gối, cách mép trên/dưới ít nhất lớp bảo vệ cộng nửa đường kính (mm). Hai đầu tại mép gối đã thuộc thân thanh của nhịp kề nên chỉ xét các trạm bên trong gối.</summary>
    Private Shared Function Has_Vertical_Cover(supportRegion As List(Of cSTR_Point), points As List(Of cSTR_Point), leftFace As Decimal, rightFace As Decimal, diameter As Integer) As Boolean
        If supportRegion Is Nothing OrElse supportRegion.Count < 3 Then Return True
        Dim coverToCentre As Decimal = A_BV + diameter / 2D
        Dim elevation = points.Select(Function(point) New cSTR_Point(point.X, point.Z)).ToList()
        Dim width = rightFace - leftFace
        For Each station In {leftFace + width / 4D, leftFace + width / 2D, leftFace + width * 3D / 4D}
            Dim bottom As Decimal
            Dim top As Decimal
            If Not clsRCB_SectionLayout.Try_Get_Vertical_Bounds(supportRegion, station, bottom, top) Then Continue For
            Dim z As Decimal
            If Not Has_Vertical_Cover_Ex_Get_Z(elevation, station, z) Then Continue For
            If z > top - coverToCentre + 0.001D OrElse z < bottom + coverToCentre - 0.001D Then Return False
        Next
        Return True
    End Function

    ''' <summary>Nội suy cao độ của đường thanh tại trạm X trên đoạn không thẳng đứng đầu tiên chứa trạm đó.</summary>
    Private Shared Function Has_Vertical_Cover_Ex_Get_Z(elevation As List(Of cSTR_Point), x As Decimal, ByRef z As Decimal) As Boolean
        For index As Integer = 1 To elevation.Count - 1
            Dim first = elevation(index - 1)
            Dim last = elevation(index)
            If Math.Abs(last.X - first.X) < 0.001D OrElse x < Math.Min(first.X, last.X) - 0.001D OrElse x > Math.Max(first.X, last.X) + 0.001D Then Continue For
            z = New cSTR_Line(first, last).Get_Y_by_X(x)
            Return True
        Next
        Return False
    End Function

    ''' <summary>Trải tuyến nối thành hình tự do 2D cho CTK, giữ chiều dài cạnh và góc đổi hướng 3D; tọa độ thật vẫn ở JoinPhysicalRows.</summary>
    Private Shared Function Apply_Joins_Ex_Develop_Path(points As List(Of cSTR_Point)) As List(Of cSTR_Point)
        If points.All(Function(point) Math.Abs(point.Y - points(0).Y) < 0.001D) Then
            Return points.Select(Function(point) New cSTR_Point(point.X, point.Z)).ToList()
        End If
        Dim result As New List(Of cSTR_Point) From {New cSTR_Point(points(0).X, points(0).Z)}
        Dim previous As Windows.Media.Media3D.Vector3D
        Dim angle As Double = 0D
        For index As Integer = 1 To points.Count - 1
            Dim first = points(index - 1)
            Dim last = points(index)
            Dim edge As New Windows.Media.Media3D.Vector3D(CDbl(last.X - first.X), CDbl(last.Y - first.Y), CDbl(last.Z - first.Z))
            Dim length = Helper_Math.Return_Khoang_Cach_3D(first, last)
            If length < 0.001D Then Continue For
            If result.Count = 1 Then
                angle = Math.Atan2(edge.Z, edge.X)
            Else
                Dim turn = Windows.Media.Media3D.Vector3D.AngleBetween(previous, edge) * Math.PI / 180D
                Dim signedTurn = previous.X * edge.Y - previous.Y * edge.X
                If Math.Abs(signedTurn) < 0.000001D Then signedTurn = previous.X * edge.Z - previous.Z * edge.X
                If signedTurn < 0D Then turn = -turn
                angle += turn
            End If
            Dim origin = result.Last()
            result.Add(New cSTR_Point(origin.X + length * CDec(Math.Cos(angle)), origin.Y + length * CDec(Math.Sin(angle))))
            previous = edge
        Next
        Return result
    End Function

    ''' <summary>Phân biệt hình nối theo tọa độ 3D tương đối, tránh gộp hai hình không gian chỉ vì hình trải 2D trùng nhau.</summary>
    Private Shared Function Apply_Joins_Ex_Get_Shape_Key(points As List(Of cSTR_Point)) As String
        Dim coordinates As New List(Of String)()
        Dim origin = points(0)
        For Each point In points
            For Each value As Decimal In {point.X - origin.X, point.Y - origin.Y, point.Z - origin.Z}
                coordinates.Add(Math.Round(value, 3).ToString("0.###", Globalization.CultureInfo.InvariantCulture))
            Next
        Next
        Return String.Join(":", coordinates)
    End Function

    ''' <summary>Giữ phần thân/neo ngoài hai nhịp trên mặt đứng, bỏ neo tại gối và nối hai mép gối bằng một đoạn thẳng; đoạn này xiên khi hai thân lệch cao độ. Ngưỡng chênh và độ dốc đã kiểm tra trên thanh vật lý.</summary>
    Private Shared Function Join_Paths(left As List(Of cSTR_Point), right As List(Of cSTR_Point), leftFace As Decimal, rightFace As Decimal) As List(Of cSTR_Point)
        Get_Level_Offset_Ex_Elevation(left, right, leftFace, rightFace)
        Dim first = Join_Paths_Ex_Trim(left, leftFace, True)
        Dim last = Join_Paths_Ex_Trim(right, rightFace, False)
        first.AddRange(last)
        Return first
    End Function

    ''' <summary>Cắt đúng thân qua mặt gối theo thứ tự đường thép, giữ các móc thật ở đầu ngoài.</summary>
    Private Shared Function Join_Paths_Ex_Trim(source As List(Of cSTR_Point), face As Decimal, keepLeft As Boolean) As List(Of cSTR_Point)
        Dim points = source.Select(Function(point) New cSTR_Point(point.X, point.Y, point.Z)).ToList()
        If points.First().X > points.Last().X Then points.Reverse()
        For index As Integer = 1 To points.Count - 1
            Dim first = points(index - 1)
            Dim last = points(index)
            If last.X <= first.X OrElse face < first.X OrElse face > last.X Then Continue For
            Dim ratio = (face - first.X) / (last.X - first.X)
            Dim cut As New cSTR_Point(face, first.Y + ratio * (last.Y - first.Y), first.Z + ratio * (last.Z - first.Z))
            If keepLeft Then
                Dim result = points.Take(index).ToList()
                If Math.Abs(result.Last().X - cut.X) > 0.001D Then result.Add(cut)
                Return result
            Else
                Dim result As New List(Of cSTR_Point) From {cut}
                result.AddRange(points.Skip(index).Where(Function(point) Math.Abs(point.X - cut.X) > 0.001D OrElse Math.Abs(point.Y - cut.Y) > 0.001D))
                Return result
            End If
        Next
        Throw New InvalidOperationException("Không tìm được thân thanh qua mép gối để nối liền.")
    End Function
    ''' <summary>Lấy phần hai nhịp sát gối của hàng thép được chọn; tọa độ mm, không dựng lại hoặc sửa model.</summary>
    Public Shared Function Try_Create_Preview(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), regions As List(Of List(Of cSTR_Point)), supportRegions As List(Of List(Of cSTR_Point)), lane As cSTR_RCB_SelectionLane, supportIndex As Integer, ByRef result As cSTR_RCB_JoinPreview, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        result = Nothing
        Dim previews As List(Of cSTR_RCB_JoinPreview) = Nothing
        If Not Try_Create_Previews(model, rendered, regions, supportRegions, {lane}, supportIndex, previews, msg_error) Then Return False
        result = previews(0)
        Return True
    End Function

    ''' <summary>Dựng thép vật lý một lần rồi tách mặt bằng riêng cho từng hàng được quét tại cùng gối.</summary>
    Friend Shared Function Try_Create_Previews(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), regions As List(Of List(Of cSTR_Point)), supportRegions As List(Of List(Of cSTR_Point)), lanes As IList(Of cSTR_RCB_SelectionLane), supportIndex As Integer, ByRef result As List(Of cSTR_RCB_JoinPreview), msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        result = Nothing
        If lanes Is Nothing OrElse lanes.Count = 0 OrElse lanes.Any(Function(lane) lane Is Nothing) Then
            msg_error.Add("Chọn breakpoint tại gối giữa hai nhịp để xem mặt bằng nối thép.")
            Return False
        End If
        If Not Can_Join_At_Support(model, supportIndex, regions, supportRegions) Then
            msg_error.Add(JoinSectionMessage)
            Return False
        End If
        If supportRegions Is Nothing OrElse supportRegions.Count <= supportIndex OrElse supportRegions(supportIndex).Count < 2 Then
            msg_error.Add("Chưa có hình học gối để xem mặt bằng nối thép.")
            Return False
        End If
        Dim physicalBars As List(Of cSTR_RCB_Rebar3D) = Nothing
        If Not clsRCB_Rebar3D.Try_Build(model, rendered, regions, physicalBars, msg_error) Then Return False
        Dim previews As New List(Of cSTR_RCB_JoinPreview)()
        Try
            For Each lane In lanes
                Dim preview = Create_Preview_From_Rows(model, rendered, regions, supportRegions, lane, supportIndex, physicalBars)
                Prepare_Plan_Annotations(preview, model, rendered)
                previews.Add(preview)
            Next
        Catch ex As Exception
            msg_error.Add("Không dựng được mặt bằng nối thép: " & ex.Message)
            Return False
        End Try
        result = previews
        Return True
    End Function

    ''' <summary>Lọc các thanh vật lý đã dựng cho một hàng tại gối; dùng chung cho preview và tính màu, không dựng lại 3D.</summary>
    Private Shared Function Create_Preview_From_Rows(model As cSTR_RCB_INFO, rendered As List(Of cSTR_Beam_Bar_Rendered_Info), regions As List(Of List(Of cSTR_Point)), supportRegions As List(Of List(Of cSTR_Point)), lane As cSTR_RCB_SelectionLane, supportIndex As Integer, physicalBars As List(Of cSTR_RCB_Rebar3D)) As cSTR_RCB_JoinPreview
        Dim support = supportRegions(supportIndex)
        Dim preview As New cSTR_RCB_JoinPreview With {
            .SupportIndex = supportIndex, .Layer = lane.Layer, .Location = lane.Location, .Label = lane.Label,
            .LeftFace = support.Min(Function(point) point.X), .RightFace = support.Max(Function(point) point.X),
            .LeftWidth = model.List_Beam(supportIndex - 1).Section.B, .RightWidth = model.List_Beam(supportIndex).Section.B,
            .LeftCenter = model.List_Beam(supportIndex - 1).Section.B / 2D - model.List_Beam(supportIndex - 1).Section.Dx,
            .RightCenter = model.List_Beam(supportIndex).Section.B / 2D - model.List_Beam(supportIndex).Section.Dx,
            .SupportRegion = support, .SupportRegions = supportRegions}
        Dim contextLength As Decimal = 1.5D * Math.Max(preview.LeftWidth, preview.RightWidth)
        preview.MinimumX = Math.Max(regions(supportIndex - 1).Min(Function(point) point.X), preview.LeftFace - contextLength)
        preview.MaximumX = Math.Min(regions(supportIndex).Max(Function(point) point.X), preview.RightFace + contextLength)
        For Each physical In physicalBars
            Dim bar = model.Design.First(Function(item) item.id = physical.BarId)
            If bar.Layer_ID <> lane.Layer OrElse bar.Loc_ID <> lane.Location Then Continue For
            Dim minX = physical.Points.Min(Function(point) point.X)
            Dim maxX = physical.Points.Max(Function(point) point.X)
            Dim piece = rendered.First(Function(item) item.bar_id = physical.BarId).Segment_List(physical.PieceIndex)
            If piece.JoinId > 0 Then
                Dim link = Find_Link(model, rendered, piece.JoinId)
                If link Is Nothing Then Throw New InvalidOperationException("Không tìm thấy cặp nối của thanh đã nối.")
                If link.SupportIndex <> supportIndex Then Continue For
            End If
            Dim reachesLeft As Boolean = minX < preview.LeftFace AndAlso maxX >= preview.LeftFace
            Dim reachesRight As Boolean = maxX > preview.RightFace AndAlso minX <= preview.RightFace
            If piece.EndCutSupportIndex = supportIndex Then
                reachesRight = False
            ElseIf piece.StartCutSupportIndex = supportIndex Then
                reachesLeft = False
            ElseIf piece.JoinId = 0 Then
                Dim startX As Decimal
                Dim endX As Decimal
                If clsRCB_BarSelection.Try_Get_Node_X(model, bar.SNode, startX) AndAlso clsRCB_BarSelection.Try_Get_Node_X(model, bar.ENode, endX) Then
                    Dim supportX = model.Return_Position_by_Point(supportIndex)
                    If Math.Abs(endX - supportX) < 0.001D Then reachesRight = False
                    If Math.Abs(startX - supportX) < 0.001D Then reachesLeft = False
                End If
            End If
            ' Thanh đã chạy suốt gối không phải là hai đầu độc lập để Join.
            If reachesLeft = reachesRight AndAlso piece.JoinId = 0 Then Continue For
            preview.Bars.Add(New cSTR_RCB_JoinBar With {
                .JoinId = piece.JoinId,
                .BarId = physical.BarId, .PieceIndex = physical.PieceIndex, .RowIndex = physical.RowIndex,
                .IsLeft = reachesLeft, .Diameter = physical.Info.Fi, .Mark = physical.Info.SH,
                .Points = physical.Points.Select(Function(point) New cSTR_Point(point.X, point.Y, point.Z)).ToList()})
        Next
        Return preview
    End Function

    ''' <summary>Dựng hình mặt bằng cục bộ và màu chọn; không tính lại hình học hoặc sửa các thanh nguồn.</summary>
    Public Shared Function Draw_Preview(preview As cSTR_RCB_JoinPreview, selected As ICollection(Of Integer)) As KCS_DrawingObjectData
        Return Draw_Preview(preview, selected, Nothing)
    End Function

    ''' <summary>Cặp đã xếp cho Space hiện cam, đầu đang chọn thêm trong lượt nhiều hàng hiện vàng.</summary>
    Friend Shared Function Draw_Preview(preview As cSTR_RCB_JoinPreview, selected As ICollection(Of Integer), staged As IList(Of cSTR_RCB_JoinChoice)) As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        If preview Is Nothing Then Return drawing
        Dim width = Math.Max(preview.LeftWidth, preview.RightWidth)
        Draw_Preview_Ex_Outline(drawing, preview.MinimumX, preview.LeftFace, preview.LeftWidth, ENUM_SideValue.TopLeft, centerY:=(-preview.LeftCenter))
        Draw_Preview_Ex_Outline(drawing, preview.RightFace, preview.MaximumX, preview.RightWidth, ENUM_SideValue.BottomRight, centerY:=(-preview.RightCenter))
        Dim supportWidth = preview.ColumnDepth
        If supportWidth <= 0D Then supportWidth = width + 60D
        Draw_Preview_Ex_Outline(drawing, preview.LeftFace, preview.RightFace, supportWidth, leftOpening:=preview.LeftWidth, rightOpening:=preview.RightWidth, leftCenter:=(-preview.LeftCenter), rightCenter:=(-preview.RightCenter))
        Dim stagedBars As New HashSet(Of Integer)()
        If staged IsNot Nothing Then
            For Each pair In staged
                stagedBars.Add(pair.LeftIndex)
                stagedBars.Add(pair.RightIndex)
                drawing.Add(New cSTR_DrawingPolyline With {
                    .points = pair.SupportPath.Select(Function(p) New cSTR_Point(p.X, -p.Y)).ToList(),
                    .stroke_color = ENUM_Color.Orange, .line_thickness = ENUM_LineThickness.Thin_Medium,
                    .line_type = ENUM_LineType.Continuous, .layer = ENUM_DrawingObjectLayer.STEEL,
                    .is_ForSelectObject = False, .is_NotForCAD = True})
            Next
        End If
        For index As Integer = 0 To preview.Bars.Count - 1
            Dim bar = preview.Bars(index)
            Dim clipLeft = preview.MinimumX
            Dim clipRight = preview.MaximumX
            If bar.JoinId = 0 Then
                If bar.IsLeft Then
                    clipRight = preview.LeftFace
                Else
                    clipLeft = preview.RightFace
                End If
            End If
            Dim clipBottom = Math.Min((-preview.LeftCenter) - preview.LeftWidth / 2D, (-preview.RightCenter) - preview.RightWidth / 2D)
            Dim clipTop = Math.Max((-preview.LeftCenter) + preview.LeftWidth / 2D, (-preview.RightCenter) + preview.RightWidth / 2D)
            Dim clip As New Rect(CDbl(clipLeft), CDbl(clipBottom), CDbl(clipRight - clipLeft), CDbl(clipTop - clipBottom))
            Dim line As New cSTR_DrawingPolyline With {
                .points = bar.Points.Select(Function(point) New cSTR_Point(point.X, -point.Y)).ToList(),
                .line_thickness = ENUM_LineThickness.Thin_Medium,
                .line_type = ENUM_LineType.Continuous, .layer = ENUM_DrawingObjectLayer.STEEL,
                .is_ForSelectObject = True, .is_NotForCAD = True,
                .indentify_data = New cSTR_DrawingObject_IndentifyData With {.object_id = index, .object_type = ENUM_ElementType.Slab_Rebar_Top}}
            If stagedBars.Contains(index) Then line.stroke_color = ENUM_Color.Orange
            If selected.Contains(index) Then
                line.stroke_color = ENUM_Color.Orange
                If staged IsNot Nothing Then line.stroke_color = ENUM_Color.Yellow
            End If
            For Each clipped In clsRCB_RebarPolyline.Clip(line, clip)
                clipped.indentify_data = line.indentify_data
                clipped.is_ForSelectObject = True
                clipped.is_NotForCAD = True
                drawing.Add(clipped)
            Next
        Next
        drawing.AddRange(preview.PlanReferences)
        For Each note In preview.PlanNotes
            Dim color = ENUM_Color.White
            If note.BarIndices.Any(Function(index) stagedBars.Contains(index)) Then color = ENUM_Color.Orange
            If note.BarIndices.Any(Function(index) selected.Contains(index)) Then
                color = ENUM_Color.Orange
                If staged IsNot Nothing Then color = ENUM_Color.Yellow
            End If
            If color = ENUM_Color.White Then
                drawing.AddRange(note.Primitives)
            Else
                Dim highlight = clsRCB_DrawingXData.Copy_Primitives(note.Primitives)
                For Each item In highlight
                    item.stroke_color = color
                Next
                drawing.AddRange(highlight)
            End If
        Next
        Return drawing
    End Function

    ''' <summary>Vẽ mép bê tông của phần nhịp/gối trong mặt bằng; không tham gia chọn thanh.</summary>
    Private Shared Sub Draw_Preview_Ex_Outline(drawing As KCS_DrawingObjectData, left As Decimal, right As Decimal, width As Decimal, Optional openSide As ENUM_SideValue? = Nothing, Optional leftOpening As Decimal = 0D, Optional rightOpening As Decimal = 0D, Optional centerY As Decimal = 0D, Optional leftCenter As Decimal = 0D, Optional rightCenter As Decimal = 0D)
        If Not openSide.HasValue Then
            'Vẽ phần biên lộ ra của cả cột và dầm, bỏ phần giao và giữ vai dầm nhô ngoài cột.
            Dim edges As New List(Of List(Of cSTR_Point))()
            For Each direction As Decimal In New Decimal() {-1D, 1D}
                Dim edgeY = direction * width / 2D
                edges.Add(New List(Of cSTR_Point) From {New cSTR_Point(left, edgeY), New cSTR_Point(right, edgeY)})
            Next
            For Each side In {(X:=left, Center:=leftCenter, Opening:=leftOpening), (X:=right, Center:=rightCenter, Opening:=rightOpening)}
                Dim limits = New List(Of Decimal) From {-width / 2D, width / 2D, side.Center - side.Opening / 2D, side.Center + side.Opening / 2D}
                limits.Sort()
                For index As Integer = 0 To 2 Step 2
                    If limits(index + 1) - limits(index) <= 0.001D Then Continue For
                    edges.Add(New List(Of cSTR_Point) From {New cSTR_Point(side.X, limits(index)), New cSTR_Point(side.X, limits(index + 1))})
                Next
            Next
            For Each points In edges
                Dim edge = drawing.Add_Polyline(points, ENUM_DrawingObjectLayer.BORDER)
                edge.line_thickness = ENUM_LineThickness.Thin
                edge.is_ForSelectObject = False
                edge.is_NotForCAD = True
            Next
            Return
        End If
        Dim outline As New cSTR_DrawingPolyline With {
            .points = New List(Of cSTR_Point) From {New cSTR_Point(right, -width / 2D), New cSTR_Point(left, -width / 2D), New cSTR_Point(left, width / 2D), New cSTR_Point(right, width / 2D)},
            .is_closed = True, .layer = ENUM_DrawingObjectLayer.BORDER, .line_type = ENUM_LineType.Continuous,
            .line_thickness = ENUM_LineThickness.Thin, .is_ForSelectObject = False, .is_NotForCAD = True}
        If openSide.HasValue Then
            outline.is_closed = False
            If openSide.Value = ENUM_SideValue.BottomRight Then
                outline.points = New List(Of cSTR_Point) From {
                    New cSTR_Point(left, width / 2D), New cSTR_Point(right, width / 2D),
                    New cSTR_Point(right, -width / 2D), New cSTR_Point(left, -width / 2D)}
            End If
        End If
        For Each point In outline.points
            point.Y += centerY
        Next
        drawing.Add(outline)
    End Sub
End Class
