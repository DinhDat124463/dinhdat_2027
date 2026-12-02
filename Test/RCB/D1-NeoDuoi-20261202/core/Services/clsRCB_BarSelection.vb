Imports System.Collections.Generic
Imports System.Globalization
Imports System.Linq
Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Cung cấp dữ liệu từng mảnh và chuyển mốc thép cũ bằng các quy tắc hiện có; không chứa làn chọn hoặc thao tác chỉnh sửa giao diện.</summary>
Partial Public Class clsRCB_BarSelection
    ''' <summary>Tạo bản sao thanh dùng thông số của một mảnh; không sửa hình học hoặc thông số thanh nguồn.</summary>
    Public Shared Function Get_Piece_Bar(bar As cSTR_Beam_Bar_Info, pieceIndex As Integer) As cSTR_Beam_Bar_Info
        Dim result = kcs_common.clsFunc_JSON.JSON_Make_Copy(bar)
        If bar.PieceInfos IsNot Nothing AndAlso bar.PieceInfos.ContainsKey(pieceIndex) Then
            result.Info = kcs_common.clsFunc_JSON.JSON_Make_Copy(bar.PieceInfos(pieceIndex))
        End If
        Return result
    End Function

    ''' <summary>Trả thiết lập neo tại đầu mảnh đang chọn, kể cả đầu sinh ra trong bộ dựng.</summary>
    Friend Shared Function Get_Piece_Endpoint(bar As cSTR_Beam_Bar_Info, rendered As cSTR_Beam_Bar_Rendered_Info, index As Integer, isStart As Boolean) As cSTR_Beam_Bar_Node
        If Is_Piece_Source_Endpoint(rendered, index, isStart) Then
            Return If(isStart, bar.SNode, bar.ENode)
        End If
        Dim anchors As cSTR_Beam_Bar_Piece_Anchors = Nothing
        If bar.PieceAnchors IsNot Nothing AndAlso bar.PieceAnchors.TryGetValue(index, anchors) AndAlso anchors IsNot Nothing Then
            Dim node = If(isStart, anchors.Start, anchors.Finish)
            If node IsNot Nothing Then Return node
        End If
        Return New cSTR_Beam_Bar_Node()
    End Function

    Friend Shared Function Is_Piece_Source_Endpoint(rendered As cSTR_Beam_Bar_Rendered_Info, index As Integer, isStart As Boolean) As Boolean
        Dim piece = rendered.Segment_List(index)
        If isStart Then Return index = 0 AndAlso Not piece.StartCutFaceX.HasValue AndAlso piece.ConcreteStartSupportIndex < 0
        Return index = rendered.Segment_List.Count - 1 AndAlso Not piece.EndCutFaceX.HasValue AndAlso piece.ConcreteEndSupportIndex < 0
    End Function

    ''' <summary>
    ''' Đổi nút theo trạm hoặc gối sang tọa độ dọc toàn tuyến, dùng chung để nối thanh và giữ mốc chọn trên sơ đồ; không lấy điểm neo đã render.
    ''' </summary>
    Friend Shared Function Try_Get_Node_X(model As cSTR_RCB_INFO, node As cSTR_Beam_Bar_Node, ByRef x As Decimal) As Boolean
        x = 0
        If model Is Nothing OrElse node Is Nothing OrElse model.List_Beam Is Nothing Then
            Return False
        End If
        If node.IsSpanStation Then
            If node.SpanIndex < 0 OrElse node.SpanIndex >= model.List_Beam.Count Then
                Return False
            End If
            x = model.Return_Position_by_Point(node.SpanIndex) + node.Distance
            Return True
        End If
        If node.ID < 0 OrElse node.ID > model.List_Beam.Count Then
            Return False
        End If
        x = model.Return_Position_by_Point(node.ID)
        Return True
    End Function

    ''' <summary>
    ''' Lấy hệ số chia nhịp cho lớp và vị trí thép từ thiết lập truyền vào hoặc cấu hình hiện hành; dùng hệ số mặc định nếu thiết lập thiếu hoặc không dương.
    ''' </summary>
    Friend Shared Function GetSpanDivisor(layer As ENUM_Beam_Bar_Layer, location As ENUM_Beam_Bar_Loc, Optional settings As cSTR_Config_Settings = Nothing) As Integer
        If settings Is Nothing Then
            settings = SYS_Config_Settings
        End If
        Dim divisor As Integer
        Dim defaultDivisor As Integer
        If layer = ENUM_Beam_Bar_Layer.TOP Then
            Select Case location
                Case ENUM_Beam_Bar_Loc.K_BAR
                    defaultDivisor = 4
                    If settings IsNot Nothing Then
                        divisor = settings.MainTop_2
                    End If
                Case ENUM_Beam_Bar_Loc.K3_BAR
                    defaultDivisor = 5
                    If settings IsNot Nothing Then
                        divisor = settings.MainTop_3
                    End If
                Case Else
                    defaultDivisor = 3
                    If settings IsNot Nothing Then
                        divisor = settings.MainTop
                    End If
            End Select
        Else
            Select Case location
                Case ENUM_Beam_Bar_Loc.K_BAR
                    defaultDivisor = 8
                    If settings IsNot Nothing Then
                        divisor = settings.MainBottom_2
                    End If
                Case ENUM_Beam_Bar_Loc.K3_BAR
                    defaultDivisor = 8
                    If settings IsNot Nothing Then
                        divisor = settings.MainBottom_3
                    End If
                Case Else
                    defaultDivisor = 8
                    If settings IsNot Nothing Then
                        divisor = settings.MainBottom
                    End If
            End Select
        End If
        If divisor > 0 Then
            Return divisor
        End If
        Return defaultDivisor
    End Function

    ''' <summary>
    ''' Tính hai trạm gia cường M/K/K3 từ mép thông thủy và Round_50 của RCB_NET theo thiết lập truyền vào hoặc cấu hình hiện hành; trả False khi đoạn chia không nằm trong nhịp hợp lệ. Đơn vị mm, không sửa model.
    ''' </summary>
    Public Shared Function Try_Get_Standard_Stations(input As cSTR_RCB_INFO, spanIndex As Integer, layer As ENUM_Beam_Bar_Layer, location As ENUM_Beam_Bar_Loc, ByRef leftDistance As Decimal, ByRef rightDistance As Decimal, Optional settings As cSTR_Config_Settings = Nothing) As Boolean
        leftDistance = 0D
        rightDistance = 0D
        If input Is Nothing OrElse input.List_Beam Is Nothing OrElse spanIndex < 0 OrElse spanIndex >= input.List_Beam.Count Then
            Return False
        End If
        Select Case location
            Case ENUM_Beam_Bar_Loc.M_BAR, ENUM_Beam_Bar_Loc.K_BAR, ENUM_Beam_Bar_Loc.K3_BAR
            Case Else
                Return False
        End Select
        Dim span = input.List_Beam(spanIndex)
        If span Is Nothing OrElse span.Length <= 0D Then
            Return False
        End If
        Dim leftClear As Decimal = clsRCB_SectionLayout.GetLeftClearDistance(input, spanIndex)
        Dim rightClear As Decimal = clsRCB_SectionLayout.GetRightClearDistance(input, spanIndex)
        Dim clearLength As Decimal = rightClear - leftClear
        If clearLength <= 0D Then
            Return False
        End If
        If settings Is Nothing Then
            settings = SYS_Config_Settings
        End If
        Dim anchorSettings As New cSTR_RCB_AnchorSettings()
        If settings IsNot Nothing AndAlso settings.Anchor IsNot Nothing Then
            anchorSettings = settings.Anchor
        End If
        Dim divisor As Integer = GetSpanDivisor(layer, location, settings)
        Dim edgeDistance As Decimal = clsRCB_RebarLength.Round_Detail_Length(clearLength / divisor, anchorSettings.MinimumHookLength)
        If edgeDistance > clearLength Then
            Return False
        End If
        leftDistance = leftClear + edgeDistance
        rightDistance = rightClear - edgeDistance
        Return True
    End Function

    ''' <summary>
    ''' Áp dụng thiết lập mới cho trạm đã lưu vai trò AutoLeft/AutoRight trên model nháp; giữ gối, trạm thủ công hoặc chưa rõ nguồn, breakpoint, neo tay và thanh đã chỉnh mảnh. Chỉ ghi khoảng cách sau khi mọi thanh vẫn có đầu cuối hợp lệ.
    ''' </summary>
    ''' <remarks>Không suy diễn trạm tự động từ tọa độ. Dữ liệu cũ thiếu StationOrigin giữ nguyên kể cả trùng mốc chuẩn; previousSettings được giữ trong hợp đồng thao tác và không dùng để nhận diện nguồn trạm. Hàm không đổi phiên bản chuyển dữ liệu hoặc sửa thiết lập.</remarks>
    Public Shared Function Try_Apply_Standard_Stations(input As cSTR_RCB_INFO, previousSettings As cSTR_Config_Settings, settings As cSTR_Config_Settings, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        If input Is Nothing OrElse previousSettings Is Nothing OrElse settings Is Nothing Then
            msg_error.Add("Chưa đủ mô hình dầm và thiết lập trước/sau để cập nhật mốc gia cường.")
            Return False
        End If
        If input.Design Is Nothing OrElse input.Design.Count = 0 Then
            Return True
        End If
        Try
            Dim topBreakpoints = AddLanePoints_ex_collect_breakpoints(input, ENUM_Beam_Bar_Layer.TOP)
            Dim bottomBreakpoints = AddLanePoints_ex_collect_breakpoints(input, ENUM_Beam_Bar_Layer.BOTTOM)
            Dim distances As New Dictionary(Of cSTR_Beam_Bar_Node, Decimal)()
            For Each bar As cSTR_Beam_Bar_Info In input.Design
                If bar Is Nothing OrElse bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR Then Continue For
                If bar.PieceInfos IsNot Nothing AndAlso bar.PieceInfos.Count > 0 Then Continue For
                If bar.PieceAnchors?.Count > 0 Then Continue For
                If bar.HiddenPieces IsNot Nothing AndAlso bar.HiddenPieces.Count > 0 Then Continue For
                If bar.SNode Is Nothing OrElse bar.ENode Is Nothing Then Continue For
                Dim breakpoints = bottomBreakpoints
                If bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP Then
                    breakpoints = topBreakpoints
                End If
                Dim startDistance As Decimal
                Dim endDistance As Decimal
                Dim startValid = Try_Apply_Standard_Stations_Ex_Get_Distance(input, bar, bar.SNode, settings, breakpoints, startDistance, msg_error)
                Dim endValid = Try_Apply_Standard_Stations_Ex_Get_Distance(input, bar, bar.ENode, settings, breakpoints, endDistance, msg_error)
                If Not startValid OrElse Not endValid Then Continue For
                If startDistance = bar.SNode.Distance AndAlso endDistance = bar.ENode.Distance Then Continue For
                Dim startX As Decimal
                Dim endX As Decimal
                If Not Try_Get_Node_X(input, bar.SNode, startX) OrElse Not Try_Get_Node_X(input, bar.ENode, endX) Then
                    msg_error.Add($"Thanh thép {bar.id}: không xác định được đầu cuối để cập nhật mốc gia cường.")
                    Continue For
                End If
                If bar.SNode.IsSpanStation Then
                    startX += startDistance - bar.SNode.Distance
                End If
                If bar.ENode.IsSpanStation Then
                    endX += endDistance - bar.ENode.Distance
                End If
                If endX <= startX + 0.001D Then
                    msg_error.Add($"Thanh thép {bar.id}: thiết lập gia cường mới làm điểm cuối trùng hoặc nằm trước điểm đầu.")
                    Continue For
                End If
                distances(bar.SNode) = startDistance
                distances(bar.ENode) = endDistance
            Next
            If msg_error.Count > 0 Then
                Return False
            End If
            For Each item In distances
                item.Key.Distance = item.Value
            Next
            Return True
        Catch ex As Exception
            msg_error.Add("Không cập nhật được mốc gia cường theo thiết lập mới: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Tính trạm mới theo vai trò AutoLeft/AutoRight đã lưu bằng thuật toán thông thủy; không sửa node, giữ nguồn khác, breakpoint và neo nhập tay.</summary>
    Private Shared Function Try_Apply_Standard_Stations_Ex_Get_Distance(input As cSTR_RCB_INFO, bar As cSTR_Beam_Bar_Info, node As cSTR_Beam_Bar_Node, settings As cSTR_Config_Settings, breakpoints As Dictionary(Of Decimal, List(Of String)), ByRef distance As Decimal, msg_error As List(Of String)) As Boolean
        distance = node.Distance
        If Not node.IsSpanStation OrElse node.AnchorByManual OrElse node.L1_User > 0D OrElse node.L2_User > 0D Then
            Return True
        End If
        Select Case node.StationOrigin
            Case ENUM_RCB_StationOrigin.AutoLeft, ENUM_RCB_StationOrigin.AutoRight
            Case Else
                Return True
        End Select
        If node.SpanIndex < 0 OrElse node.SpanIndex >= input.List_Beam.Count Then
            Return True
        End If
        Dim span = input.List_Beam(node.SpanIndex)
        If span Is Nothing OrElse span.Length <= 0D Then
            Return True
        End If
        Dim globalX As Decimal = input.Return_Position_by_Point(node.SpanIndex) + node.Distance
        If breakpoints.Keys.Any(Function(value) Math.Abs(value - globalX) <= 0.001D) Then
            Return True
        End If
        Dim newLeft As Decimal
        Dim newRight As Decimal
        If Not Try_Get_Standard_Stations(input, node.SpanIndex, bar.Layer_ID, bar.Loc_ID, newLeft, newRight, settings) Then
            msg_error.Add($"Thanh thép {bar.id}: mốc gia cường mới không nằm trong nhịp {node.SpanIndex + 1}.")
            Return False
        End If
        If node.StationOrigin = ENUM_RCB_StationOrigin.AutoLeft Then
            distance = newLeft
        Else
            distance = newRight
        End If
        Return True
    End Function

    ''' <summary>Chuẩn hóa một lần mốc có nguồn AutoLeft/AutoRight trên bản sao/model nạp tạm; giữ dữ liệu cũ chưa rõ nguồn, trạm thủ công, gối, neo tay, breakpoint và thanh đã chỉnh mảnh. Giữ nguyên thanh nếu hai mốc mới làm đảo/trùng đầu cuối.</summary>
    Friend Shared Sub Normalize_Standard_Stations(input As cSTR_RCB_INFO)
        If input Is Nothing OrElse input.StandardRebarStationsVersion >= 1 OrElse input.List_Beam Is Nothing OrElse input.Design Is Nothing Then
            Return
        End If
        Dim topBreakpoints = AddLanePoints_ex_collect_breakpoints(input, ENUM_Beam_Bar_Layer.TOP)
        Dim bottomBreakpoints = AddLanePoints_ex_collect_breakpoints(input, ENUM_Beam_Bar_Layer.BOTTOM)
        For Each bar As cSTR_Beam_Bar_Info In input.Design
            If bar Is Nothing OrElse bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR Then Continue For
            If bar.PieceInfos IsNot Nothing AndAlso bar.PieceInfos.Count > 0 Then Continue For
            If bar.PieceAnchors?.Count > 0 Then Continue For
            If bar.HiddenPieces IsNot Nothing AndAlso bar.HiddenPieces.Count > 0 Then Continue For
            If bar.SNode Is Nothing OrElse bar.ENode Is Nothing Then Continue For
            Dim originalStartDistance As Decimal = bar.SNode.Distance
            Dim originalEndDistance As Decimal = bar.ENode.Distance
            Dim breakpoints = bottomBreakpoints
            If bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP Then
                breakpoints = topBreakpoints
            End If
            Normalize_Standard_Stations_Ex_Node(input, bar.SNode, bar.Layer_ID, bar.Loc_ID, breakpoints)
            Normalize_Standard_Stations_Ex_Node(input, bar.ENode, bar.Layer_ID, bar.Loc_ID, breakpoints)
            Dim startX As Decimal
            Dim endX As Decimal
            If Try_Get_Node_X(input, bar.SNode, startX) AndAlso Try_Get_Node_X(input, bar.ENode, endX) Then
                If endX <= startX + 0.001D Then
                    bar.SNode.Distance = originalStartDistance
                    bar.ENode.Distance = originalEndDistance
                End If
            End If
        Next
        input.StandardRebarStationsVersion = 1
    End Sub

    ''' <summary>Đổi trạm có nguồn AutoLeft/AutoRight sang mốc thông thủy đúng vai trò đã lưu; không suy diễn nguồn từ khoảng cách, không thay kiểu neo hoặc thông số nút.</summary>
    Friend Shared Sub Normalize_Standard_Stations_Ex_Node(input As cSTR_RCB_INFO, node As cSTR_Beam_Bar_Node, layer As ENUM_Beam_Bar_Layer, location As ENUM_Beam_Bar_Loc, breakpoints As Dictionary(Of Decimal, List(Of String)))
        If node Is Nothing OrElse Not node.IsSpanStation OrElse node.AnchorByManual OrElse node.L1_User > 0D OrElse node.L2_User > 0D Then
            Return
        End If
        Select Case node.StationOrigin
            Case ENUM_RCB_StationOrigin.AutoLeft, ENUM_RCB_StationOrigin.AutoRight
            Case Else
                Return
        End Select
        If node.SpanIndex < 0 OrElse node.SpanIndex >= input.List_Beam.Count Then
            Return
        End If
        Dim span = input.List_Beam(node.SpanIndex)
        If span Is Nothing OrElse span.Length <= 0D Then
            Return
        End If
        Dim globalX As Decimal = input.Return_Position_by_Point(node.SpanIndex) + node.Distance
        If breakpoints.Keys.Any(Function(value) Math.Abs(value - globalX) <= 0.001D) Then
            Return
        End If
        Dim leftDistance As Decimal
        Dim rightDistance As Decimal
        If Not Try_Get_Standard_Stations(input, node.SpanIndex, layer, location, leftDistance, rightDistance) Then
            Return
        End If
        If node.StationOrigin = ENUM_RCB_StationOrigin.AutoLeft Then
            node.Distance = leftDistance
        Else
            node.Distance = rightDistance
        End If
    End Sub

    ''' <summary>
    ''' Thu thập các vị trí profile đang được dựng mà đúng lớp thép không thể tiếp tục kéo dài; dầm móng không tạo breakpoint từ nhấn đáy đã tạm bỏ, gộp nguồn trùng tọa độ.
    ''' </summary>
    Friend Shared Function AddLanePoints_ex_collect_breakpoints(input As cSTR_RCB_INFO, layer As ENUM_Beam_Bar_Layer) As Dictionary(Of Decimal, List(Of String))
        Dim breakpointSources As New Dictionary(Of Decimal, List(Of String))()
        If input Is Nothing OrElse input.List_Beam Is Nothing OrElse input.List_Beam.Count = 0 Then
            Return breakpointSources
        End If

        input = clsRCB_EditService.Create_Render_Model(input)
        Dim totalLength As Decimal = input.List_Beam.Where(Function(span) span IsNot Nothing AndAlso span.Length > 0).Sum(Function(span) span.Length)
        AddLanePoints_ex_add_breakpoint(breakpointSources, 0, totalLength, "Đầu dầm")
        AddLanePoints_ex_add_breakpoint(breakpointSources, totalLength, totalLength, "Cuối dầm")
        AddLanePoints_ex_collect_profile_breakpoints(input, totalLength, breakpointSources, layer)
        Return breakpointSources
    End Function

    ''' <summary>
    ''' Bổ sung breakpoint tại bước đứng và đầu chặn của đoạn vát thuộc đúng biên lớp thép.
    ''' Riêng Type4, lớp trên lấy đầu thấp và lớp dưới lấy đầu cao; khi H1 đổi dấu, hai breakpoint tự đổi đầu.
    ''' </summary>
    Friend Shared Sub AddLanePoints_ex_collect_profile_breakpoints(input As cSTR_RCB_INFO, totalLength As Decimal, breakpointSources As Dictionary(Of Decimal, List(Of String)), layer As ENUM_Beam_Bar_Layer)
        Dim spanStartX As Decimal = 0
        For spanIndex As Integer = 0 To input.List_Beam.Count - 1
            Dim span As cSTR_RCB_BEAM = input.List_Beam(spanIndex)
            If span Is Nothing OrElse span.Length <= 0 Then
                Continue For
            End If
            Dim beamStartX As Decimal = AddLanePoints_ex_get_beam_start_x(input, spanIndex, spanStartX)
            If span.List_Profile IsNot Nothing Then
                For Each profile As cSTR_RCB_Profile In span.List_Profile
                    If profile Is Nothing Then
                        Continue For
                    End If
                    Dim profileValue As Decimal = If(layer = ENUM_Beam_Bar_Layer.TOP, profile.Top, profile.Bottom)
                    If profileValue = 0 Then
                        Continue For
                    End If
                    Dim boundaryName As String = AddLanePoints_ex_get_boundary_name(layer)
                    Dim spanName As String = "Nhịp " & (spanIndex + 1).ToString(CultureInfo.InvariantCulture) & " · "
                    If profile.IsType1Recess Then
                        Continue For
                    End If
                    If profile.StartPoint.KCS_Equals(profile.EndPoint, 0.001) Then
                        AddLanePoints_ex_add_breakpoint(breakpointSources, beamStartX + profile.StartPoint, totalLength, spanName & "bước đứng chặn " & boundaryName)
                    Else
                        Dim breakpointDistance As Decimal = profile.StartPoint
                        Dim breakpointDescription As String = "đầu cao đoạn vát chặn " & boundaryName
                        If span.Type_Beam = ENUM_TYPE_NHANTHEP.Type4 Then
                            breakpointDescription = "đầu thấp đoạn vát chặn " & boundaryName
                            If layer = ENUM_Beam_Bar_Layer.TOP Then
                                If profileValue < 0 Then
                                    breakpointDistance = profile.EndPoint
                                End If
                            Else
                                breakpointDescription = "đầu cao đoạn vát chặn " & boundaryName
                                If profileValue > 0 Then
                                    breakpointDistance = profile.EndPoint
                                End If
                            End If
                        Else
                            Dim startLevel As Decimal = AddLanePoints_ex_get_boundary_level(span, profile.StartPoint, layer, input.IsFoundationBeam)
                            Dim endLevel As Decimal = AddLanePoints_ex_get_boundary_level(span, profile.EndPoint, layer, input.IsFoundationBeam)
                            If endLevel > startLevel Then
                                breakpointDistance = profile.EndPoint
                            End If
                        End If
                        AddLanePoints_ex_add_breakpoint(breakpointSources, beamStartX + breakpointDistance, totalLength, spanName & breakpointDescription)
                    End If
                Next
            End If
            spanStartX += span.Length
        Next
    End Sub

    ''' <summary>
    ''' Tính cao độ biên trên hoặc dưới tại một khoảng cách cục bộ, gồm cao độ dầm và toàn bộ profile đã tác động đến vị trí đó.
    ''' </summary>
    Friend Shared Function AddLanePoints_ex_get_boundary_level(span As cSTR_RCB_BEAM, localDistance As Decimal, layer As ENUM_Beam_Bar_Layer, isFoundationBeam As Boolean) As Decimal
        Dim normalizedDistance As Decimal = Math.Max(0, Math.Min(span.Length, localDistance))
        Dim levelRatio As Decimal = 0
        If span.Length > 0 Then
            levelRatio = normalizedDistance / span.Length
        End If
        Dim boundaryLevel As Decimal = span.StartLevel + (span.EndLevel - span.StartLevel) * levelRatio
        If span.Section IsNot Nothing Then
            boundaryLevel += molRender_Span.Get_Beam_Top_Datum(span.Section.H, isFoundationBeam)
            If layer = ENUM_Beam_Bar_Layer.BOTTOM Then boundaryLevel -= span.Section.H
        End If
        If span.List_Profile Is Nothing Then
            Return boundaryLevel
        End If

        For Each profile As cSTR_RCB_Profile In span.List_Profile
            If profile Is Nothing Then
                Continue For
            End If
            Dim profileOffset As Decimal
            If layer = ENUM_Beam_Bar_Layer.TOP Then
                profileOffset = profile.Top
            Else
                profileOffset = profile.Bottom
            End If
            If profileOffset = 0 Then
                Continue For
            End If
            If profile.IsType1Recess Then
                Dim run As Decimal = 0D
                If profile.UseChamfer45 Then run = Math.Abs(profileOffset)
                Dim plateauStart As Decimal = profile.StartPoint + run
                Dim plateauEnd As Decimal = profile.EndPoint + run
                Dim returnEnd As Decimal = plateauEnd + run
                If normalizedDistance > profile.StartPoint AndAlso normalizedDistance < plateauStart Then
                    boundaryLevel += profileOffset * (normalizedDistance - profile.StartPoint) / run
                ElseIf normalizedDistance >= plateauStart AndAlso normalizedDistance <= plateauEnd Then
                    boundaryLevel += profileOffset
                ElseIf normalizedDistance > plateauEnd AndAlso normalizedDistance < returnEnd Then
                    boundaryLevel += profileOffset * (returnEnd - normalizedDistance) / run
                End If
                Continue For
            End If
            If profile.StartPoint.KCS_Equals(profile.EndPoint, 0.001D) Then
                If normalizedDistance >= profile.StartPoint Then
                    boundaryLevel += profileOffset
                End If
                Continue For
            End If
            If normalizedDistance <= profile.StartPoint Then
                Continue For
            End If
            If normalizedDistance >= profile.EndPoint Then
                boundaryLevel += profileOffset
                Continue For
            End If
            Dim profileRatio As Decimal = (normalizedDistance - profile.StartPoint) / (profile.EndPoint - profile.StartPoint)
            boundaryLevel += profileOffset * profileRatio
        Next
        Return boundaryLevel
    End Function

    ''' <summary>Trả tên biên hình học tương ứng với lớp thép để mô tả nguyên nhân tạo breakpoint.</summary>
    Friend Shared Function AddLanePoints_ex_get_boundary_name(layer As ENUM_Beam_Bar_Layer) As String
        If layer = ENUM_Beam_Bar_Layer.TOP Then
            Return "biên trên"
        End If
        Return "biên dưới"
    End Function

    ''' <summary>
    ''' Trả tọa độ mép bắt đầu phần bê tông của nhịp, dùng cùng quy tắc B - Dx như renderer;
    ''' đầu tự do và gối NONE bắt đầu ngay tại trục đầu nhịp.
    ''' </summary>
    Friend Shared Function AddLanePoints_ex_get_beam_start_x(input As cSTR_RCB_INFO, spanIndex As Integer, spanStartX As Decimal) As Decimal
        If input.List_Support Is Nothing OrElse spanIndex < 0 OrElse spanIndex >= input.List_Support.Count Then
            Return spanStartX
        End If

        Dim support As cSTR_RCB_SUPPORT = input.List_Support(spanIndex)
        If support Is Nothing OrElse support.section Is Nothing Then
            Return spanStartX
        End If
        If support.type = ENUM_BeamSupportType.FREE OrElse support.type = ENUM_BeamSupportType.NONE Then
            Return spanStartX
        End If
        If support.type = ENUM_BeamSupportType.END_BEARING Then
            Return spanStartX - support.section.Dx
        End If
        Return spanStartX + support.section.B - support.section.Dx
    End Function

    ''' <summary>
    ''' Chuẩn hóa tọa độ breakpoint trong phạm vi từ đầu đến cuối dầm, sau đó gộp các mô tả không trùng tại cùng vị trí.
    ''' </summary>
    Friend Shared Sub AddLanePoints_ex_add_breakpoint(breakpointSources As Dictionary(Of Decimal, List(Of String)), x As Decimal, totalLength As Decimal, source As String)
        If totalLength <= 0 Then
            Return
        End If
        If x < -0.001D OrElse x > totalLength + 0.001D Then
            Return
        End If
        Dim normalizedX As Decimal = Math.Round(Math.Max(0, Math.Min(totalLength, x)), 3, MidpointRounding.AwayFromZero)
        If Not breakpointSources.ContainsKey(normalizedX) Then
            breakpointSources.Add(normalizedX, New List(Of String)())
        End If
        If Not breakpointSources(normalizedX).Contains(source) Then
            breakpointSources(normalizedX).Add(source)
        End If
    End Sub
End Class
