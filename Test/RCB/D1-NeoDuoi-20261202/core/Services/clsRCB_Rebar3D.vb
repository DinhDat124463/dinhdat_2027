' Imports System.Windows.Media
' Imports System.Windows.Media.Media3D
' Imports HelixToolkit.Wpf
Imports kcs_common.clsSYS_TYPE
' Imports kcs_common_helix3D_v2
Imports kcs_rcb_core.clsSYS_VAR
Imports kcs_drawingvisual.clsSYS_TYPE

''' <summary>Dựng thép dọc từ đường cuối 2D, cốt treo từ đường tâm chung và đai từ trạm dùng chung; không thay neo, offset, chia thanh, chiều dài hoặc model nguồn.</summary>
Public NotInheritable Class clsRCB_Rebar3D
    ''' <summary>Thu đủ N thanh cho từng mảnh I/M/K/K3 từ RenderPoints dùng trực tiếp bởi 2D; chỉ tạo đầu ra tách rời, lỗi không trả hình dở dang.</summary>
    ''' <remarks>Giữ nguyên X/cao độ của đường 2D, bỏ đúng mũi M được đánh dấu chỉ dùng hiển thị. Bề rộng nhỏ nhất mà mảnh đi qua giữ đường ngang ổn định, không phát sinh uốn ngang hoặc tăng chiều dài. Không dùng độ nới chữ/tỷ lệ của mặt cắt.</remarks>
    Public Shared Function Try_Build(model As cSTR_RCB_INFO, renderedBars As List(Of cSTR_Beam_Bar_Rendered_Info), regions As List(Of List(Of cSTR_Point)), ByRef result As List(Of cSTR_RCB_Rebar3D), msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        result = New List(Of cSTR_RCB_Rebar3D)()
        If model Is Nothing OrElse model.Design Is Nothing OrElse model.List_Beam Is Nothing OrElse renderedBars Is Nothing OrElse regions Is Nothing OrElse regions.Count <> model.List_Beam.Count Then
            msg_error.Add("Chưa có đủ đường thép và biên dầm 2D để dựng thép dọc 3D.")
            Return False
        End If
        Dim candidate As New List(Of cSTR_RCB_Rebar3D)()
        Try
            For Each rendered As cSTR_Beam_Bar_Rendered_Info In renderedBars
                Dim bar As cSTR_Beam_Bar_Info = model.Design.FirstOrDefault(Function(item) item.id = rendered.bar_id)
                If bar Is Nothing OrElse rendered.Info Is Nothing OrElse rendered.Info.N <= 0 OrElse rendered.Info.Fi <= 0 Then Throw New InvalidOperationException("Thiếu thông tin thanh nguồn " & rendered.bar_id & " khi dựng 3D.")
                For pieceIndex As Integer = 0 To rendered.Segment_List.Count - 1
                    Dim piece As cSTR_Beam_Bar_Rendered_Segment = rendered.Segment_List(pieceIndex)
                    If piece.JoinPhysicalRows IsNot Nothing Then
                        For Each sourceRow In piece.JoinPhysicalRows
                            Dim physicalInfo As New cSTR_BAR_INFO With {.N = piece.Info.N, .Fi = piece.Info.Fi, .A = piece.Info.A, .SH = piece.Mark}
                            candidate.Add(New cSTR_RCB_Rebar3D With {
                                .BarId = rendered.bar_id, .PieceIndex = pieceIndex, .RowIndex = sourceRow.RowIndex,
                                .BarLocation = bar.Loc_ID, .Info = physicalInfo,
                                .Points = sourceRow.Points.Select(Function(point) New cSTR_Point(point.X, point.Y, point.Z)).ToList()})
                        Next
                        Continue For
                    End If
                    If bar.HiddenPieces IsNot Nothing AndAlso bar.HiddenPieces.Contains(pieceIndex) Then Continue For
                    If piece.RenderPoints Is Nothing OrElse piece.RenderPoints.Count < 2 Then Throw New InvalidOperationException("Thanh " & bar.id & " chưa có đường điểm cuối dùng bởi 2D; cần dựng lại bản vẽ trước khi mở 3D.")
                    Dim skipStart As Integer = 0
                    Dim skipEnd As Integer = 0
                    If piece.HasDisplayStartHook Then skipStart = 1
                    If piece.HasDisplayEndHook Then skipEnd = 1
                    Dim sourcePoints = If(piece.FabricationPoints, piece.RenderPoints)
                    Dim points As List(Of cSTR_Point) = sourcePoints.Skip(skipStart).Take(sourcePoints.Count - skipStart - skipEnd).ToList()
                    If points.Count < 2 Then Throw New InvalidOperationException("Thanh " & bar.id & " không còn đường vật lý sau khi bỏ ký hiệu 2D.")
                    Dim pieceInfo = clsRCB_BarSelection.Get_Piece_Bar(bar, pieceIndex).Info
                    If Not String.IsNullOrEmpty(piece.Mark) Then pieceInfo.SH = piece.Mark
                    If Not Try_Build_Ex_Add_Piece(model, renderedBars, regions, bar, pieceInfo, points, pieceIndex, piece.KeepSelectedSupportEnds, candidate, msg_error) Then Return False
                Next
            Next
            result = candidate
            Return True
        Catch ex As Exception
            msg_error.Add("Không dựng được thép dọc 3D: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Đặt từng thanh vào ô ngang lấy từ bộ bố trí mặt cắt hiện có; giữ đường dọc ở đúng cao độ render, sao chép điểm và thông tin thép nguồn.</summary>
    Private Shared Function Try_Build_Ex_Add_Piece(model As cSTR_RCB_INFO, renderedBars As List(Of cSTR_Beam_Bar_Rendered_Info), regions As List(Of List(Of cSTR_Point)), bar As cSTR_Beam_Bar_Info, info As cSTR_BAR_INFO, points As List(Of cSTR_Point), pieceIndex As Integer, keepSelectedSupportEnds As Boolean, output As List(Of cSTR_RCB_Rebar3D), msg_error As List(Of String)) As Boolean
        Dim minimumX As Decimal = points.Min(Function(point) point.X)
        Dim maximumX As Decimal = points.Max(Function(point) point.X)
        Dim renderedSource = renderedBars.First(Function(item) item.bar_id = bar.id).Segment_List(pieceIndex)
        ' Bố trí ngang theo thân của mảnh đã chia, không lấy phần neo vượt sang nhịp kề làm bề rộng thân.
        If renderedSource.StartCutFaceX.HasValue Then minimumX = Math.Max(minimumX, renderedSource.StartCutFaceX.Value)
        If renderedSource.EndCutFaceX.HasValue Then maximumX = Math.Min(maximumX, renderedSource.EndCutFaceX.Value)
        Dim width As Decimal = Decimal.MaxValue
        Dim referenceSpan As Integer = -1
        Dim referenceX As Decimal = 0D
        Dim longestOverlap As Decimal = -1D
        Dim stirrupDiameter As Decimal = 0D
        For spanIndex As Integer = 0 To regions.Count - 1
            Dim region As List(Of cSTR_Point) = regions(spanIndex)
            Dim left As Decimal = Math.Max(minimumX, region.Min(Function(point) point.X))
            Dim right As Decimal = Math.Min(maximumX, region.Max(Function(point) point.X))
            If right <= left Then Continue For
            Dim span As cSTR_RCB_BEAM = model.List_Beam(spanIndex)
            width = Math.Min(width, span.Section.B)
            For Each zone As cSTR_RCB_Stirrup_Zone In span.StirrupZones
                If zone.Info IsNot Nothing Then stirrupDiameter = Math.Max(stirrupDiameter, zone.Info.Fi)
            Next
            For pointIndex As Integer = 1 To points.Count - 1
                Dim edgeLeft As Decimal = Math.Max(left, Math.Min(points(pointIndex - 1).X, points(pointIndex).X))
                Dim edgeRight As Decimal = Math.Min(right, Math.Max(points(pointIndex - 1).X, points(pointIndex).X))
                If edgeRight - edgeLeft > longestOverlap Then
                    longestOverlap = edgeRight - edgeLeft
                    referenceSpan = spanIndex
                    referenceX = (edgeLeft + edgeRight) / 2D
                End If
            Next
        Next
        Dim useSupportFaces As Boolean = referenceSpan < 0 OrElse longestOverlap <= 0D
        If useSupportFaces Then
            If Not keepSelectedSupportEnds Then
                msg_error.Add("Thanh " & bar.id & " không có thân nằm trong nhịp để xác định vị trí ngang 3D.")
                Return False
            End If
            referenceSpan = bar.SNode.SpanIndex
            Dim referenceRegion = regions(referenceSpan)
            referenceX = (referenceRegion.Min(Function(point) point.X) + referenceRegion.Max(Function(point) point.X)) / 2D
            For spanIndex As Integer = referenceSpan To bar.ENode.SpanIndex
                Dim span = model.List_Beam(spanIndex)
                width = Math.Min(width, span.Section.B)
                For Each zone In span.StirrupZones
                    If zone.Info IsNot Nothing Then stirrupDiameter = Math.Max(stirrupDiameter, zone.Info.Fi)
                Next
            Next
        End If
        Dim cut As New cSTR_RCB_Section_Cut With {.SpanIndex = referenceSpan, .GlobalX = referenceX, .LocalDistance = referenceX - clsFunc_RCB.Get_Span_Start_X(model, referenceSpan)}
        Dim section As cSTR_RBS_Section_Info = clsRCB_SectionLayout.BuildDrawingInfo(model, referenceSpan, cut, renderedBars, regions, msg_error)
        If section Is Nothing OrElse msg_error.Count > 0 Then Return False
        Dim groupIndex As Integer = 0
        Select Case bar.Loc_ID
            Case ENUM_Beam_Bar_Loc.M_BAR
                groupIndex = -1
            Case ENUM_Beam_Bar_Loc.K_BAR
                groupIndex = 1
            Case ENUM_Beam_Bar_Loc.K3_BAR
                groupIndex = 2
        End Select
        Dim isTop As Boolean = bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP
        If useSupportFaces Then
            Dim layer = If(isTop, section.Rebar.TopM, section.Rebar.BottomM)
            layer.IsEnabled = True
            layer.Quantity = info.N
            layer.Diameter = info.Fi
        End If
        Dim positions As List(Of Decimal) = molFunc_RBS.Get_Bar_Positions(section, isTop, groupIndex, msg_error)
        If msg_error.Count > 0 Then Return False
        If positions.Count <> info.N Then
            msg_error.Add("Thanh " & bar.id & ": số vị trí ngang từ mặt cắt không khớp số lượng thép nguồn.")
            Return False
        End If
        Dim maximumDiameter As Integer = renderedBars.SelectMany(Function(item) item.Segment_List).Where(Function(piece) piece.Info IsNot Nothing AndAlso piece.RenderPoints.Count > 1).Max(Function(piece) piece.Info.Fi)
        Dim inset As Decimal = A_BV + stirrupDiameter + maximumDiameter / 2D
        If width <= 2D * inset Then
            msg_error.Add("Thanh " & bar.id & ": bề rộng dầm không đủ bố trí thép 3D theo lớp bảo vệ và đường kính.")
            Return False
        End If
        Dim transversePositions As New List(Of Decimal)()
        For Each position As Decimal In positions
            transversePositions.Add(model.List_Beam(referenceSpan).Section.B / 2D - model.List_Beam(referenceSpan).Section.Dx - width / 2D + inset + position * (width - 2D * inset))
        Next
        For index As Integer = 1 To transversePositions.Count - 1
            If transversePositions(index) - transversePositions(index - 1) < info.Fi Then
                msg_error.Add("Thanh " & bar.id & ": các thanh cùng hàng bị chồng lên nhau trong 3D.")
                Return False
            End If
        Next
        For rowIndex As Integer = 0 To transversePositions.Count - 1
            Dim instance As New cSTR_RCB_Rebar3D With {.BarId = bar.id, .PieceIndex = pieceIndex, .RowIndex = rowIndex, .BarLocation = bar.Loc_ID}
            instance.Info = New cSTR_BAR_INFO With {.N = info.N, .Fi = info.Fi, .A = info.A, .SH = info.SH}
            For Each point As cSTR_Point In points
                instance.Points.Add(New cSTR_Point(point.X, transversePositions(rowIndex), point.Y))
            Next
            output.Add(instance)
        Next
        Return True
    End Function

#Region "Thep chong phinh 3D"
#If False Then ' Hiển thị 3D tạm ngưng.
    ''' <summary>Trả màu hiển thị riêng cho I/M/K/K3 và chống phình, không phân biệt trên/dưới; giữ màu caller cho dữ liệu chưa có nhóm. Không sửa vật liệu hoặc độ đậm.</summary>
    Public Shared Function Get_Bar_Color(bar As cSTR_RCB_Rebar3D, fallback As Color) As Color
        If Not String.IsNullOrEmpty(bar.MiddleBarIdentity) Then
            Return Color.FromRgb(&HF4, &H8F, &HB1)
        End If
        If bar.BarLocation.HasValue Then
            Select Case bar.BarLocation.Value
                Case ENUM_Beam_Bar_Loc.I_BAR
                    Return Color.FromRgb(&H55, &HD6, &HA0)
                Case ENUM_Beam_Bar_Loc.M_BAR
                    Return Color.FromRgb(&H4D, &HD0, &HE1)
                Case ENUM_Beam_Bar_Loc.K_BAR
                    Return Color.FromRgb(&H64, &HB5, &HF6)
                Case ENUM_Beam_Bar_Loc.K3_BAR
                    Return Color.FromRgb(&HB3, &H88, &HFF)
            End Select
        End If
        Return fallback
    End Function
#End If

    ''' <summary>Dựng hai thanh hông từ mỗi đoạn chống phình cuối của mặt đứng, đơn vị mm: (X,Y) 2D thành (X,ngang,Z=Y). Không tính lại hàng, cắt biên hoặc sửa điểm nguồn.</summary>
    ''' <remarks>Bề rộng lấy nhỏ nhất trên các nhịp đoạn đi qua; tâm thanh lùi ABV + đường kính đai + nửa đường kính thanh. Không nối các hàng khác cao độ. Chỉ công bố kết quả khi mọi đoạn hợp lệ.</remarks>
    Public Shared Function Try_Build_Middle_Bars(model As cSTR_RCB_INFO, drawing As KCS_DrawingObjectData, regions As List(Of List(Of cSTR_Point)), diameter As Integer, ByRef result As List(Of cSTR_RCB_Rebar3D), msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        result = New List(Of cSTR_RCB_Rebar3D)()
        If model Is Nothing OrElse model.List_Beam Is Nothing OrElse drawing Is Nothing OrElse regions Is Nothing OrElse regions.Count <> model.List_Beam.Count Then
            msg_error.Add("Chưa có đủ đường chống phình và biên dầm 2D để dựng 3D.")
            Return False
        End If
        Dim candidate As New List(Of cSTR_RCB_Rebar3D)()
        Try
            For Each line As cSTR_DrawingLine In drawing.OfType(Of cSTR_DrawingLine)()
                If String.IsNullOrEmpty(line.xdata) Then Continue For
                Dim identity As String = line.xdata.Split("|"c)(0)
                If Not System.Text.RegularExpressions.Regex.IsMatch(identity, "^RCB_MIDDLE_BAR_\d+_\d+$") Then Continue For
                If diameter <= 0 OrElse line.start_point Is Nothing OrElse line.end_point Is Nothing Then
                    Throw New InvalidOperationException("Thiếu đường kính hoặc điểm chống phình 2D: " & identity)
                End If
                Dim startX As Decimal = Math.Min(line.start_point.X, line.end_point.X)
                Dim endX As Decimal = Math.Max(line.start_point.X, line.end_point.X)
                If endX <= startX OrElse Math.Abs(line.start_point.Y - line.end_point.Y) > 0.001D Then
                    Throw New InvalidOperationException("Đoạn chống phình 2D phải nằm ngang và có chiều dài: " & identity)
                End If
                Dim width As Decimal = Decimal.MaxValue
                Dim centerY As Decimal = 0D
                Dim hasCenter As Boolean = False
                Dim stirrupDiameter As Decimal = 0D
                For spanIndex As Integer = 0 To regions.Count - 1
                    Dim region = regions(spanIndex)
                    If Math.Min(endX, region.Max(Function(point) point.X)) <= Math.Max(startX, region.Min(Function(point) point.X)) Then Continue For
                    Dim span = model.List_Beam(spanIndex)
                    If Not hasCenter Then
                        centerY = span.Section.B / 2D - span.Section.Dx
                        hasCenter = True
                    End If
                    width = Math.Min(width, span.Section.B)
                    For Each zone In span.StirrupZones
                        If zone.Info IsNot Nothing Then stirrupDiameter = Math.Max(stirrupDiameter, zone.Info.Fi)
                    Next
                Next
                Dim inset As Decimal = A_BV + stirrupDiameter + diameter / 2D
                If width = Decimal.MaxValue OrElse width - 2D * inset < diameter Then
                    Throw New InvalidOperationException("Bề rộng dầm không đủ đặt hai thanh chống phình 3D: " & identity)
                End If
                Dim mark As String = String.Empty
                If model.RenderMarks IsNot Nothing Then
                    Dim marked = model.RenderMarks.MiddleBars.FirstOrDefault(Function(item) Math.Abs(item.StartX - startX) <= 0.001D AndAlso Math.Abs(item.EndX - endX) <= 0.001D)
                    If marked IsNot Nothing Then mark = marked.Mark
                End If
                For sideIndex As Integer = 0 To 1
                    Dim transverse As Decimal = centerY - width / 2D + inset
                    If sideIndex = 1 Then transverse = centerY + width / 2D - inset
                    Dim instance As New cSTR_RCB_Rebar3D With {.MiddleBarIdentity = identity & "_SIDE_" & sideIndex, .RowIndex = sideIndex}
                    instance.Info = New cSTR_BAR_INFO With {.N = 2, .Fi = diameter, .SH = mark}
                    instance.Points.Add(New cSTR_Point(line.start_point.X, transverse, line.start_point.Y))
                    instance.Points.Add(New cSTR_Point(line.end_point.X, transverse, line.end_point.Y))
                    candidate.Add(instance)
                Next
            Next
            result = candidate
            Return True
        Catch ex As Exception
            msg_error.Add("Không dựng được thép chống phình 3D: " & ex.Message)
            Return False
        End Try
    End Function
#End Region

#Region "Cot treo 3D"
    ''' <summary>Dựng đủ N cốt treo theo đường tâm dùng chung 2D, kể cả vị trí khoanh chi tiết; X/Z giữ nguyên, các thanh song song phân bố đều theo bề rộng dầm chính.</summary>
    ''' <remarks>Tâm thanh ngang lùi ABV + đường kính đai + nửa Fi. Dùng bề rộng nhỏ nhất trên đường thanh; một thanh nằm giữa. Không sửa model/biên nguồn và chỉ trả kết quả khi toàn bộ hợp lệ.</remarks>
    Public Shared Function Try_Build_Hanger_Bars(model As cSTR_RCB_INFO, regions As List(Of List(Of cSTR_Point)), ByRef result As List(Of cSTR_RCB_Rebar3D), msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        result = New List(Of cSTR_RCB_Rebar3D)()
        If model Is Nothing OrElse model.List_Beam Is Nothing OrElse regions Is Nothing OrElse regions.Count <> model.List_Beam.Count Then
            msg_error.Add("Chưa có đủ biên dầm 2D để dựng cốt treo 3D.")
            Return False
        End If
        Dim candidate As New List(Of cSTR_RCB_Rebar3D)()
        Try
            For spanIndex As Integer = 0 To model.List_Beam.Count - 1
                Dim span = model.List_Beam(spanIndex)
                If span.SubPoints Is Nothing Then Continue For
                For Each subPoint In span.SubPoints
                    If subPoint Is Nothing OrElse Not subPoint.HasShearReinforcement OrElse subPoint.ReinforcementType <> ENUM_RCB_SubPoint_Reinforcement_Type.HangerBar Then Continue For
                    If subPoint.Section Is Nothing OrElse subPoint.Section.B <= 0D OrElse subPoint.BarCount <= 0 OrElse subPoint.BarFi <= 0 Then Throw New InvalidOperationException("Cốt treo thiếu tiết diện, số lượng hoặc đường kính hợp lệ.")
                    Dim centerX As Decimal = clsFunc_RCB.Get_Span_Start_X(model, spanIndex) + subPoint.X
                    Dim bottom As Decimal
                    Dim top As Decimal
                    If Not molRender_Span.RCB_Render_Ex_Try_Get_Vertical_Limits(regions(spanIndex), centerX, bottom, top) OrElse top - bottom <= 2D * A_BV Then Throw New InvalidOperationException("Không xác định được chiều cao cốt treo trong biên dầm 2D.")
                    Dim leftX As Decimal = centerX - subPoint.Section.Dx
                    Dim points = clsRCB_StirrupLayout.Build_Hanger_Path(leftX, leftX + subPoint.Section.B, top, bottom)
                    Dim minimumX As Decimal = points.Min(Function(point) point.X)
                    Dim maximumX As Decimal = points.Max(Function(point) point.X)
                    Dim width As Decimal = Decimal.MaxValue
                    Dim stirrupDiameter As Decimal = 0D
                    For regionIndex As Integer = 0 To regions.Count - 1
                        Dim region = regions(regionIndex)
                        If Math.Min(maximumX, region.Max(Function(point) point.X)) <= Math.Max(minimumX, region.Min(Function(point) point.X)) Then Continue For
                        Dim crossedSpan = model.List_Beam(regionIndex)
                        width = Math.Min(width, crossedSpan.Section.B)
                        For Each zone In crossedSpan.StirrupZones
                            If zone.Info IsNot Nothing Then stirrupDiameter = Math.Max(stirrupDiameter, zone.Info.Fi)
                        Next
                    Next
                    Dim inset As Decimal = A_BV + stirrupDiameter + subPoint.BarFi / 2D
                    Dim availableWidth As Decimal = width - 2D * inset
                    If width = Decimal.MaxValue OrElse availableWidth < 0D Then Throw New InvalidOperationException("Bề rộng dầm không đủ đặt cốt treo 3D trong đai sau lớp bảo vệ.")
                    If subPoint.BarCount > 1 AndAlso availableWidth / (subPoint.BarCount - 1) < subPoint.BarFi Then Throw New InvalidOperationException("Các cốt treo cùng hàng bị chồng lên nhau trong 3D.")
                    Dim mark As String = String.Empty
                    If model.RenderMarks IsNot Nothing Then
                        Dim currentSpanIndex As Integer = spanIndex
                        Dim marked = model.RenderMarks.HangerBars.FirstOrDefault(Function(group) group.Locations.Any(Function(location) location.SpanIndex = currentSpanIndex AndAlso location.SubPointId = subPoint.id))
                        If marked IsNot Nothing Then mark = marked.Schedule.label
                    End If
                    For rowIndex As Integer = 0 To subPoint.BarCount - 1
                        Dim transverse As Decimal = span.Section.B / 2D - span.Section.Dx
                        If subPoint.BarCount > 1 Then transverse += -availableWidth / 2D + rowIndex * availableWidth / (subPoint.BarCount - 1)
                        Dim instance As New cSTR_RCB_Rebar3D With {.HangerBarIdentity = $"RCB_HANGER_SPAN_{spanIndex}_SUBPOINT_{subPoint.id}_ROW_{rowIndex}", .RowIndex = rowIndex}
                        instance.Info = New cSTR_BAR_INFO With {.N = subPoint.BarCount, .Fi = subPoint.BarFi, .SH = mark}
                        For Each point In points
                            instance.Points.Add(New cSTR_Point(point.X, transverse, point.Y))
                        Next
                        candidate.Add(instance)
                    Next
                Next
            Next
            result = candidate
            Return True
        Catch ex As Exception
            msg_error.Add("Không dựng được cốt treo 3D: " & ex.Message)
            Return False
        End Try
    End Function
#End Region
#Region "Cot dai 3D"
    ''' <summary>Dựng đủ đai chính/bổ sung từ trạm dùng chung với mặt đứng; vòng nằm trong mặt phẳng Y/Z tại X thực, không phụ thuộc chế độ tượng trưng hoặc tỷ lệ chữ 2D.</summary>
    ''' <remarks>Cao độ tâm cạnh trên/dưới của vòng đai trùng hai đầu nét đai đầy đủ 2D; không cộng bán kính hoặc nới bao thép riêng ở 3D. Chỉ công bố toàn bộ kết quả khi thành công.</remarks>
    Public Shared Function Try_Build_Stirrups(model As cSTR_RCB_INFO, renderedBars As List(Of cSTR_Beam_Bar_Rendered_Info), regions As List(Of List(Of cSTR_Point)), ByRef result As List(Of cSTR_RCB_Rebar3D), msg_error As List(Of String)) As Boolean
        result = New List(Of cSTR_RCB_Rebar3D)()
        Dim longitudinal As List(Of cSTR_RCB_Rebar3D) = Nothing
        If Not Try_Build(model, renderedBars, regions, longitudinal, msg_error) Then Return False
        Return Try_Build_Stirrups_From_Steel(model, renderedBars, regions, longitudinal, result, msg_error)
    End Function

    ''' <summary>Dùng các thanh dọc đã dựng trong cùng lượt để bố trí đai; tránh tính lại thép dọc, không sửa danh sách hoặc các điểm đầu vào.</summary>
    Public Shared Function Try_Build_Stirrups_From_Steel(model As cSTR_RCB_INFO, renderedBars As List(Of cSTR_Beam_Bar_Rendered_Info), regions As List(Of List(Of cSTR_Point)), longitudinal As List(Of cSTR_RCB_Rebar3D), ByRef result As List(Of cSTR_RCB_Rebar3D), msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        result = New List(Of cSTR_RCB_Rebar3D)()
        If model Is Nothing OrElse model.List_Beam Is Nothing OrElse regions Is Nothing OrElse longitudinal Is Nothing OrElse regions.Count <> model.List_Beam.Count Then
            msg_error.Add("Chưa có đủ biên dầm để bố trí cốt đai 3D.")
            Return False
        End If
        If model.RenderMarks IsNot Nothing AndAlso model.RenderMarks.SimpleBeamTypeId > 0 Then
            Return Try_Build_Stirrups_Ex_Simple_Beam(model, result, msg_error)
        End If
        Dim previousModel As cSTR_RCB_INFO = SYS_ConfigBeam
        Dim candidate As New List(Of cSTR_RCB_Rebar3D)()
        Try
            Dim renderModel As cSTR_RCB_INFO = clsRCB_EditService.Create_Render_Model(model)
            SYS_ConfigBeam = renderModel
            Dim stations As List(Of cSTR_RCB_StirrupStation) = clsRCB_StirrupLayout.Get_Stations(renderModel, regions, False)
            Dim sectionLayouts As New Dictionary(Of Integer, cSTR_RBS_Section_Info)()
            For stationIndex As Integer = 0 To stations.Count - 1
                Dim station As cSTR_RCB_StirrupStation = stations(stationIndex)
                Dim span As cSTR_RCB_BEAM = renderModel.List_Beam(station.SpanIndex)
                Dim zone As cSTR_RCB_Stirrup_Zone = station.Zone
                If zone.Info.Fi <= 0 Then Throw New InvalidOperationException("Đường kính đai phải lớn hơn 0.")
                Dim inset As Decimal = A_BV + zone.Info.Fi / 2D
                Dim left As Decimal = -span.Section.Dx + inset
                Dim right As Decimal = span.Section.B - span.Section.Dx - inset
                Dim bottom As Decimal
                Dim top As Decimal
                If Not molRender_Span.RCB_Render_Ex_Get_Stirrup_Limits(span, station.X, station.BottomY, station.TopY, A_BV, True, bottom, top) Then Continue For
                If left >= right Then Throw New InvalidOperationException("Bề rộng nhịp " & (station.SpanIndex + 1) & " không đủ chỗ bố trí đai sau lớp bảo vệ.")
                Dim paths As New List(Of List(Of cSTR_Point))()
                If zone.IsAdditional OrElse zone.Type = ENUM_RCB_Stirrup_Type.DoubleClosed Then
                    ' Chỉ tra quy tắc ô ngang tại thân nhịp, tránh mặt cắt trùng đầu/đỉnh thanh; cao độ và X vòng đai vẫn theo trạm thực.
                    Dim region As List(Of cSTR_Point) = regions(station.SpanIndex)
                    Dim referenceX As Decimal = (region.Min(Function(point) point.X) + region.Max(Function(point) point.X)) / 2D + 0.01D
                    Dim section As cSTR_RBS_Section_Info = Nothing
                    If sectionLayouts.ContainsKey(station.SpanIndex) Then
                        section = sectionLayouts(station.SpanIndex)
                    Else
                        Dim cut As New cSTR_RCB_Section_Cut With {.SpanIndex = station.SpanIndex, .GlobalX = referenceX, .LocalDistance = referenceX - clsFunc_RCB.Get_Span_Start_X(renderModel, station.SpanIndex)}
                        section = clsRCB_SectionLayout.BuildDrawingInfo(renderModel, station.SpanIndex, cut, renderedBars, regions, msg_error)
                        If section Is Nothing OrElse msg_error.Count > 0 Then Return False
                        sectionLayouts.Add(station.SpanIndex, section)
                    End If
                    Dim nodePositions As List(Of Decimal) = Try_Build_Stirrups_Ex_Main_Positions(renderModel, longitudinal, station.X)
                    If nodePositions.Count < 2 Then
                        nodePositions = Try_Build_Stirrups_Ex_Main_Positions(renderModel, longitudinal, referenceX)
                    End If
                    If nodePositions.Count < 2 Then Throw New InvalidOperationException("Không tìm thấy các thanh chủ dưới để đặt nhánh đai 3D.")
                    Dim nodeLeft As Decimal = nodePositions.First()
                    Dim nodeSpan As Decimal = nodePositions.Last() - nodeLeft
                    Dim maximumBarRadius As Decimal = longitudinal.Max(Function(bar) bar.Info.Fi) / 2D
                    Dim wrap As Decimal = maximumBarRadius + zone.Info.Fi / 2D
                    If zone.IsAdditional Then
                        Dim groups As List(Of List(Of Decimal)) = molFunc_RBS.Get_Additional_Stirrup_Positions(section, 1, zone.Type = ENUM_RCB_Stirrup_Type.DoubleClosed, msg_error)
                        If msg_error.Count > 0 Then Return False
                        Dim selected As List(Of Decimal) = groups(0).Select(Function(position) nodeLeft + position * nodeSpan).ToList()
                        If zone.Type = ENUM_RCB_Stirrup_Type.DoubleClosed Then
                            paths.Add(Try_Build_Stirrups_Ex_Path(station.X, selected(0) - wrap, selected(2) + wrap, bottom, top, ENUM_RCB_Stirrup_Type.Closed, zone.Info.Fi))
                            paths.Add(Try_Build_Stirrups_Ex_Path(station.X, selected(1) - wrap, selected(3) + wrap, bottom, top, ENUM_RCB_Stirrup_Type.Closed, zone.Info.Fi))
                        Else
                            paths.Add(Try_Build_Stirrups_Ex_Path(station.X, selected(0) - wrap, selected(1) + wrap, bottom, top, zone.Type, zone.Info.Fi))
                        End If
                    Else
                        Dim positions As List(Of Decimal) = molFunc_RBS.Get_Stirrup_Overlap_Positions(section, msg_error)
                        If msg_error.Count > 0 Then Return False
                        Dim innerLeft As Decimal = nodeLeft + positions(0) * nodeSpan - wrap
                        Dim innerRight As Decimal = nodeLeft + positions(1) * nodeSpan + wrap
                        paths.Add(Try_Build_Stirrups_Ex_Path(station.X, left, innerRight, bottom, top, ENUM_RCB_Stirrup_Type.Closed, zone.Info.Fi))
                        paths.Add(Try_Build_Stirrups_Ex_Path(station.X, innerLeft, right, bottom, top, ENUM_RCB_Stirrup_Type.Closed, zone.Info.Fi))
                    End If
                Else
                    paths.Add(Try_Build_Stirrups_Ex_Path(station.X, left, right, bottom, top, zone.Type, zone.Info.Fi))
                End If
                For pathIndex As Integer = 0 To paths.Count - 1
                    Dim instance As New cSTR_RCB_Rebar3D()
                    instance.StirrupIdentity = $"RCB_STIRRUP_SPAN_{station.SpanIndex}_ZONE_{zone.id}_STATION_{stationIndex}_LOOP_{pathIndex}"
                    instance.BarId = zone.id
                    instance.PieceIndex = stationIndex
                    instance.RowIndex = pathIndex
                    instance.Info = New cSTR_BAR_INFO With {.N = 1, .Fi = zone.Info.Fi, .A = zone.Info.A, .SH = zone.Info.SH}
                    instance.Points = paths(pathIndex)
                    candidate.Add(instance)
                Next
            Next
            result = candidate
            Return True
        Catch ex As Exception
            msg_error.Add("Không bố trí được cốt đai 3D: " & ex.Message)
            Return False
        Finally
            SYS_ConfigBeam = previousModel
        End Try
    End Function

    ''' <summary>Chuyển các vòng đai RCB_NET đã thu trong cache 2D sang mặt phẳng 3D; giữ đúng cụm năm đai, bước A, số lượng CTK và hướng vuông góc thân xiên.</summary>
    Private Shared Function Try_Build_Stirrups_Ex_Simple_Beam(model As cSTR_RCB_INFO, ByRef result As List(Of cSTR_RCB_Rebar3D), msg_error As List(Of String)) As Boolean
        Dim plan = model.RenderMarks
        Dim schedule = plan.SimpleBeamSchedule.FirstOrDefault(Function(record) record.Type_ID = 13)
        If schedule Is Nothing OrElse plan.SimpleBeamStirrups.Count <> schedule.SL Then
            msg_error.Add("Chưa có đủ trạm đai của mẫu RCB_NET; cần dựng lại bản vẽ trước khi mở 3D.")
            Return False
        End If
        Dim candidate As New List(Of cSTR_RCB_Rebar3D)()
        For index As Integer = 0 To plan.SimpleBeamStirrups.Count - 1
            Dim route = plan.SimpleBeamStirrups(index)
            Dim first = route.Get_P1()
            Dim last = route.Get_P2()
            If first.Y > last.Y Then
                first = route.Get_P2()
                last = route.Get_P1()
            End If
            Dim height As Decimal = kcs_common.clsFunc_Math.Return_Khoang_Cach(first, last)
            If height <= 0D Then
                msg_error.Add("Đai của mẫu RCB_NET có chiều cao không hợp lệ.")
                Return False
            End If
            Dim width As Decimal = schedule.L1
            Dim path = Try_Build_Stirrups_Ex_Path(0D, -width / 2D, width / 2D, 0D, height, ENUM_RCB_Stirrup_Type.Closed, schedule.Fi)
            Dim points As New List(Of cSTR_Point)()
            For Each point In path
                Dim ratio As Decimal = point.Z / height
                points.Add(New cSTR_Point(first.X + ratio * (last.X - first.X), point.Y, first.Y + ratio * (last.Y - first.Y)))
            Next
            Dim info As New cSTR_BAR_INFO With {.N = 1, .Fi = schedule.Fi, .A = model.List_Beam(0).StirrupSettings.SpacingMiddle, .SH = schedule.label}
            candidate.Add(New cSTR_RCB_Rebar3D With {.BarId = 1, .PieceIndex = index, .RowIndex = 0, .Info = info, .Points = points, .StirrupIdentity = "RCB_SIMPLE_STIRRUP_3D_" & index.ToString(Globalization.CultureInfo.InvariantCulture)})
        Next
        result = candidate
        Return True
    End Function

    ''' <summary>Lấy các làn vật lý của thép chủ dưới tại trạm, giữ cả quy tắc làn liên tục qua nhịp có bề rộng khác nhau.</summary>
    Private Shared Function Try_Build_Stirrups_Ex_Main_Positions(model As cSTR_RCB_INFO, steel As List(Of cSTR_RCB_Rebar3D), x As Decimal) As List(Of Decimal)
        Dim sourceIds As New HashSet(Of Integer)(model.Design.Where(Function(bar) bar.Layer_ID = ENUM_Beam_Bar_Layer.BOTTOM AndAlso bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR).Select(Function(bar) bar.id))
        Dim positions As New List(Of Decimal)()
        For Each bar As cSTR_RCB_Rebar3D In steel
            If Not sourceIds.Contains(bar.BarId) Then Continue For
            If x < bar.Points.Min(Function(point) point.X) - 0.001D OrElse x > bar.Points.Max(Function(point) point.X) + 0.001D Then Continue For
            positions.Add(bar.Points(0).Y)
        Next
        Return positions.Distinct().OrderBy(Function(position) position).ToList()
    End Function

    ''' <summary>Chuyển khung tâm đai mm thành đường trong mặt phẳng tiết diện; giữ kín đai thường, mở miệng U và móc một nhánh theo loại nguồn.</summary>
    Private Shared Function Try_Build_Stirrups_Ex_Path(x As Decimal, left As Decimal, right As Decimal, bottom As Decimal, top As Decimal, shape As ENUM_RCB_Stirrup_Type, diameter As Integer) As List(Of cSTR_Point)
        If shape = ENUM_RCB_Stirrup_Type.Hook Then
            Dim schedule As New kcs_common.KCS_CTK_FileService.cSTR_CTK_Info With {.Fi = diameter}
            Dim hookLength As Decimal = schedule.Cal_M()
            If hookLength <= 0D Then Throw New InvalidOperationException("Chưa có chiều dài bẻ móc đai trong cấu hình chung.")
            Dim offset As Decimal = hookLength / CDec(Math.Sqrt(2D))
            Dim center As Decimal = (left + right) / 2D
            If offset >= (right - left) / 2D OrElse 2D * offset >= top - bottom Then Throw New InvalidOperationException("Tiết diện không đủ chỗ bố trí móc đai theo cấu hình.")
            Return New List(Of cSTR_Point) From {New cSTR_Point(x, center + offset, top - offset), New cSTR_Point(x, center, top), New cSTR_Point(x, center, bottom), New cSTR_Point(x, center - offset, bottom + offset)}
        End If
        Dim points As New List(Of cSTR_Point) From {New cSTR_Point(x, left, top), New cSTR_Point(x, left, bottom), New cSTR_Point(x, right, bottom), New cSTR_Point(x, right, top)}
        If shape = ENUM_RCB_Stirrup_Type.Closed Then
            points.Add(New cSTR_Point(x, left, top))
        End If
        Return points
    End Function
#End Region

#If False Then ' Hiển thị 3D tạm ngưng.
    ''' <summary>Hàm dựng khối thép 3D dùng chung từ một đường tâm, thông tin thép, màu và định danh; trả đúng một visual, không đọc UI/model, không bố trí lại N thanh hoặc sửa đầu vào.</summary>
    ''' <param name="points">Điểm 3D theo thứ tự, mm; chỉ loại điểm trùng liên tiếp trên bản sao để tránh mesh suy biến.</param>
    ''' <param name="info">Dùng Fi làm đường kính khối thực; N/SH là thông tin nhóm nguồn, việc nhân N thanh do bộ bố trí bên ngoài thực hiện.</param>
    ''' <param name="color">Màu RGBA của thanh do caller cung cấp; thanh kéo độ đậm được áp riêng lên material hiển thị.</param>
    Public Shared Function Draw_Rebar_3D(points As List(Of cSTR_Point), info As cSTR_BAR_INFO, color As Color, identity As String) As KCS_ModelVisual3D
        Dim builder As New MeshBuilder(True, False)
        Draw_Rebar_3D_Ex_Add_Path(builder, points, info)
        Return Draw_Rebar_3D_Ex_Create_Visual(builder, color, identity)
    End Function

    ''' <summary>Gom nhiều đường đai cùng màu thành các mesh giới hạn khoảng 16.000 đỉnh; giữ đủ đường, đường kính và 12 cạnh tiết diện như từng thanh riêng.</summary>
    Public Shared Function Draw_Stirrups_3D(bars As List(Of cSTR_RCB_Rebar3D), color As Color) As List(Of KCS_ModelVisual3D)
        Dim result As New List(Of KCS_ModelVisual3D)()
        Dim builder As New MeshBuilder(True, False)
        For Each bar As cSTR_RCB_Rebar3D In bars
            ' Dựng từng ống trước khi ghép để nắp đầu của đai mở không tham chiếu nhầm đỉnh từ ống trước trong MeshBuilder.
            Dim pathBuilder As New MeshBuilder(True, False)
            Draw_Rebar_3D_Ex_Add_Path(pathBuilder, bar.Points, bar.Info)
            builder.Append(pathBuilder)
            If builder.Positions.Count >= 16000 Then
                result.Add(Draw_Rebar_3D_Ex_Create_Visual(builder, color, "RCB_STIRRUP_BATCH_" & result.Count))
                builder = New MeshBuilder(True, False)
            End If
        Next
        If builder.Positions.Count > 0 Then
            result.Add(Draw_Rebar_3D_Ex_Create_Visual(builder, color, "RCB_STIRRUP_BATCH_" & result.Count))
        End If
        Return result
    End Function

    ''' <summary>Thêm một ống thép vào MeshBuilder chung; dùng duy nhất phép dựng đường/tiết diện cho thanh riêng và khối đai gộp.</summary>
    Private Shared Sub Draw_Rebar_3D_Ex_Add_Path(builder As MeshBuilder, points As List(Of cSTR_Point), info As cSTR_BAR_INFO)
        If points Is Nothing OrElse points.Count < 2 OrElse points.Any(Function(point) point Is Nothing) Then Throw New ArgumentException("Đường thép 3D cần ít nhất hai điểm hợp lệ.", NameOf(points))
        If info Is Nothing OrElse info.Fi <= 0 Then Throw New ArgumentException("Đường kính thép 3D phải lớn hơn 0.", NameOf(info))
        Dim path As New List(Of Point3D)()
        For Each point As cSTR_Point In points
            Dim current As New Point3D(CDbl(point.X), CDbl(point.Y), CDbl(point.Z))
            If path.Count = 0 OrElse current <> path(path.Count - 1) Then path.Add(current)
        Next
        If path.Count < 2 Then Throw New ArgumentException("Đường thép 3D không có chiều dài.", NameOf(points))
        Dim isClosed As Boolean = path.Count > 2 AndAlso path(0) = path(path.Count - 1)
        If isClosed Then path.RemoveAt(path.Count - 1)
        builder.AddTube(path, CDbl(info.Fi), 12, isClosed, Not isClosed, Not isClosed)
    End Sub

    ''' <summary>Chốt mesh chỉ đọc và tạo visual/vật liệu có thể chỉnh độ đậm; không giữ tham chiếu đến điểm nguồn.</summary>
    Private Shared Function Draw_Rebar_3D_Ex_Create_Visual(builder As MeshBuilder, color As Color, identity As String) As KCS_ModelVisual3D
        Dim mesh As MeshGeometry3D = builder.ToMesh()
        mesh.Freeze()
        Dim brush As New SolidColorBrush(color)
        Dim material As New MaterialGroup()
        material.Children.Add(New DiffuseMaterial(brush))
        Dim ambientBrush As New SolidColorBrush(color) With {.Opacity = 0.3D}
        material.Children.Add(New EmissiveMaterial(ambientBrush))
        Dim geometry As New GeometryModel3D(mesh, material) With {.BackMaterial = material}
        Dim visual As New KCS_ModelVisual3D With {.Content = geometry, .Bounds = mesh.Bounds}
        visual.Tag = identity
        Return visual
    End Function
#End If
End Class
