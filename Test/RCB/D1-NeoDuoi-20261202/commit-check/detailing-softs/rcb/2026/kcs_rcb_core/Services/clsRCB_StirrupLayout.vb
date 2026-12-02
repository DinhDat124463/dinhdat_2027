Imports System.Globalization
Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Public Class clsRCB_StirrupLayout
#Region "Tram dai dung chung cho 2D va 3D"
    ''' <summary>Thu trạm đai theo vùng nguồn, kẹp vào biên dầm thực và lùi ABV tại gối bê tông; giữ thứ tự, trạm cuối và loại trùng trong từng nhóm đai chính/bổ sung.</summary>
    ''' <param name="onlyEndpoints">True thu đầu/cuối từng vùng như mặt đứng tượng trưng; False thu đủ bước A cho hình học vật lý 3D.</param>
    ''' <returns>Danh sách dựng tạm với giới hạn bê tông chưa trừ lớp bảo vệ; không sửa model, vùng đai hoặc trạng thái render.</returns>
    Public Shared Function Get_Stations(model As cSTR_RCB_INFO, regions As List(Of List(Of cSTR_Point)), onlyEndpoints As Boolean) As List(Of cSTR_RCB_StirrupStation)
        Dim result As New List(Of cSTR_RCB_StirrupStation)()
        Dim spanStartX As Decimal = 0D
        For spanIndex As Integer = 0 To model.List_Beam.Count - 1
            Dim span As cSTR_RCB_BEAM = model.List_Beam(spanIndex)
            If span.StirrupZones Is Nothing OrElse span.StirrupZones.Count = 0 Then
                spanStartX += span.Length
                Continue For
            End If
            If spanIndex >= regions.Count Then Exit For

            Dim region As List(Of cSTR_Point) = regions(spanIndex)
            Dim regionMinX As Decimal = region.Min(Function(point) point.X)
            Dim regionMaxX As Decimal = region.Max(Function(point) point.X)
            If model.List_Support(spanIndex).type = ENUM_BeamSupportType.CONCRETE_SUPPORT Then
                regionMinX += A_BV
            End If
            If model.List_Support(spanIndex + 1).type = ENUM_BeamSupportType.CONCRETE_SUPPORT Then
                regionMaxX -= A_BV
            End If
            Dim collectedStations As New HashSet(Of String)()
            For Each zone As cSTR_RCB_Stirrup_Zone In span.StirrupZones
                If zone.Info Is Nothing OrElse zone.Info.A <= 0 Then Continue For
                Dim firstX As Decimal = Math.Max(regionMinX, spanStartX + zone.StartDistance)
                Dim lastX As Decimal = Math.Min(regionMaxX, spanStartX + zone.EndDistance)
                Dim x As Decimal = firstX
                Dim lastDrawnX As Decimal = Decimal.MinValue
                While x <= lastX + 0.001
                    Dim yMin As Decimal
                    Dim yMax As Decimal
                    If molRender_Span.RCB_Render_Ex_Try_Get_Vertical_Limits(region, x, yMin, yMax) Then
                        Get_Stations_Ex_Add(result, collectedStations, spanIndex, zone, x, yMin, yMax)
                        lastDrawnX = x
                    End If
                    If onlyEndpoints Then Exit While
                    x += zone.Info.A
                End While
                If firstX <= lastX AndAlso Not lastDrawnX.KCS_Equals(lastX, 0.001) Then
                    Dim yMin As Decimal
                    Dim yMax As Decimal
                    If molRender_Span.RCB_Render_Ex_Try_Get_Vertical_Limits(region, lastX, yMin, yMax) Then
                        Get_Stations_Ex_Add(result, collectedStations, spanIndex, zone, lastX, yMin, yMax)
                    End If
                End If
            Next
            spanStartX += span.Length
        Next
        Return result
    End Function

    ''' <summary>Thêm một trạm khi khóa nhóm đai và X chưa có trong nhịp; dùng cùng độ chính xác năm số lẻ của mặt đứng hiện có.</summary>
    Private Shared Sub Get_Stations_Ex_Add(result As List(Of cSTR_RCB_StirrupStation), collectedStations As HashSet(Of String), spanIndex As Integer, zone As cSTR_RCB_Stirrup_Zone, x As Decimal, bottomY As Decimal, topY As Decimal)
        Dim key As String = zone.IsAdditional.ToString() & "_" & x.ToString("0.#####", CultureInfo.InvariantCulture)
        If Not collectedStations.Add(key) Then Return
        Dim station As New cSTR_RCB_StirrupStation With {.SpanIndex = spanIndex, .Zone = zone, .X = x, .BottomY = bottomY, .TopY = topY}
        result.Add(station)
    End Sub
#End Region

#Region "Du lieu cot treo theo dam"
    ''' <summary>Chiều neo ngang mỗi đầu cốt treo theo cấu hình mặc định RCB Net cũ.</summary>
    Public Const HangerBarAnchorLength As Integer = 200

    ''' <summary>Dựng đường tâm cốt treo 5 đoạn, mm, dùng chung mặt đứng, thống kê và 3D; neo ngang 200 mm, cạnh xiên chạy ngang bằng nửa chênh cao sau ABV.</summary>
    Friend Shared Function Build_Hanger_Path(leftX As Decimal, rightX As Decimal, topY As Decimal, bottomY As Decimal) As List(Of cSTR_Point)
        Dim coveredTop As Decimal = topY - A_BV
        Dim coveredBottom As Decimal = bottomY + A_BV
        Dim run As Decimal = (coveredTop - coveredBottom) / 2D
        Dim lowerLeft As Decimal = leftX - A_BV
        Dim lowerRight As Decimal = rightX + A_BV
        Return New List(Of cSTR_Point) From {
            New cSTR_Point(lowerLeft - run - HangerBarAnchorLength, coveredTop),
            New cSTR_Point(lowerLeft - run, coveredTop),
            New cSTR_Point(lowerLeft, coveredBottom),
            New cSTR_Point(lowerRight, coveredBottom),
            New cSTR_Point(lowerRight + run, coveredTop),
            New cSTR_Point(lowerRight + run + HangerBarAnchorLength, coveredTop)
        }
    End Function


    ''' <summary>Thu cốt treo Type 27 với số hiệu từ cùng bộ cấp số bản vẽ; trả bản sao dữ liệu và khôi phục cache render, không sửa JSON model.</summary>
    Public Shared Function Collect_Hanger_Bars(model As cSTR_RCB_INFO, settings As cSTR_Config_Settings, msg_error As List(Of String), Optional pendingMiddleStirrups As List(Of cSTR_RCB_MiddleStirrup) = Nothing) As List(Of cSTR_RCB_HangerBar)
        Dim plan = clsRCB_RebarMarks.Collect(model, settings, msg_error)
        If plan Is Nothing Then Return New List(Of cSTR_RCB_HangerBar)()
        Return Newtonsoft.Json.JsonConvert.DeserializeObject(Of List(Of cSTR_RCB_HangerBar))(Newtonsoft.Json.JsonConvert.SerializeObject(plan.HangerBars))
    End Function

    ''' <summary>Thu hình học cốt treo để cấp số trong lượt dựng; không gọi ngược bộ cấp số.</summary>
    Friend Shared Function Collect_Hanger_Bars_Ex_Collect_Shapes(model As cSTR_RCB_INFO, settings As cSTR_Config_Settings, msg_error As List(Of String), Optional pendingMiddleStirrups As List(Of cSTR_RCB_MiddleStirrup) = Nothing) As List(Of cSTR_RCB_HangerBar)
        msg_error.Clear()
        Dim result As New List(Of cSTR_RCB_HangerBar)()
        If model Is Nothing OrElse model.List_Beam Is Nothing Then
            msg_error.Add("Chưa có dầm để thu dữ liệu cốt treo.")
            Return result
        End If
        model = clsRCB_EditService.Create_Render_Model(model)
        Dim previousObjectId As Integer = id_object
        Try
            Dim axisX As Decimal = 0D
            For spanIndex As Integer = 0 To model.List_Beam.Count - 1
                Dim span = model.List_Beam(spanIndex)
                Dim first As cSTR_Point = Nothing
                Dim last As cSTR_Point = Nothing
                If Not molRender_Span.RCB_Render_Ex_Get_Beam_Start_End(axisX, 0D, span, model.List_Support(spanIndex), model.List_Support(spanIndex + 1), model.IsFoundationBeam, first, last) Then
                    msg_error.Add($"Nhịp {spanIndex + 1}: không còn khoảng thông thủy để bố trí cốt treo.")
                    Return New List(Of cSTR_RCB_HangerBar)()
                End If
                Dim top = molRender_Span.RCB_Render_Ex_Create_Beam_TopLine(first, last, span)
                Dim bottom = molRender_Span.RCB_Render_Ex_Create_Beam_BottomLine(first, last, span)
                If span.SubPoints IsNot Nothing Then
                    For Each subPoint In span.SubPoints
                        If subPoint Is Nothing OrElse Not subPoint.HasShearReinforcement OrElse subPoint.ReinforcementType <> ENUM_RCB_SubPoint_Reinforcement_Type.HangerBar Then
                            Continue For
                        End If
                        Dim schedule As kcs_common.KCS_CTK_FileService.cSTR_CTK_Info = Nothing
                        If Not Collect_Hanger_Bars_Ex_Create_Schedule(spanIndex, axisX, span, subPoint, top, bottom, schedule, msg_error) Then
                            Return New List(Of cSTR_RCB_HangerBar)()
                        End If
                        Dim group = result.FirstOrDefault(Function(item) item.Schedule.Fi = schedule.Fi AndAlso item.Schedule.L1 = schedule.L1 AndAlso item.Schedule.L2 = schedule.L2 AndAlso item.Schedule.L3 = schedule.L3)
                        If group Is Nothing Then
                            group = New cSTR_RCB_HangerBar()
                            group.Schedule = schedule
                            result.Add(group)
                        End If
                        group.Schedule.SL += subPoint.BarCount
                        group.Locations.Add(New cSTR_RCB_HangerBarLocation With {.SpanIndex = spanIndex, .SubPointId = subPoint.id})
                    Next
                End If
                axisX += span.Length
            Next
            For index As Integer = 0 To result.Count - 1
                result(index).Schedule.label = (index + 1).ToString(CultureInfo.InvariantCulture)
            Next
            Return result
        Catch ex As Exception
            msg_error.Add("Không thu được dữ liệu cốt treo: " & ex.Message)
            Return New List(Of cSTR_RCB_HangerBar)()
        Finally
            id_object = previousObjectId
        End Try
    End Function

    ''' <summary>Lập kích thước Type 27 từ biên thực sau ABV và kiểm tra đủ chỗ cho hai neo ngang cùng hai cạnh xiên.</summary>
    Private Shared Function Collect_Hanger_Bars_Ex_Create_Schedule(spanIndex As Integer, axisX As Decimal, span As cSTR_RCB_BEAM, subPoint As cSTR_RCB_SubPoint, top As List(Of cSTR_RCB_Segment), bottom As List(Of cSTR_RCB_Segment), ByRef schedule As kcs_common.KCS_CTK_FileService.cSTR_CTK_Info, msg_error As List(Of String)) As Boolean
        schedule = Nothing
        Dim centerX As Decimal = axisX + subPoint.X
        Dim topY As Decimal
        Dim bottomY As Decimal
        If Not Collect_Hanger_Bars_Ex_Try_Get_Boundary_Y(top, centerX, topY) OrElse Not Collect_Hanger_Bars_Ex_Try_Get_Boundary_Y(bottom, centerX, bottomY) Then
            msg_error.Add($"Nhịp {spanIndex + 1}: không xác định được biên bê tông tại cốt treo của dầm phụ.")
            Return False
        End If
        Dim coveredTop As Decimal = topY - A_BV
        Dim coveredBottom As Decimal = bottomY + A_BV
        Dim rise As Decimal = coveredTop - coveredBottom
        If rise <= 0 Then
            msg_error.Add($"Nhịp {spanIndex + 1}: chiều cao sau khi trừ ABV không đủ bố trí cốt treo.")
            Return False
        End If
        Dim lowerLeft As Decimal = centerX - subPoint.Section.Dx - A_BV
        Dim lowerRight As Decimal = lowerLeft + subPoint.Section.B + 2D * A_BV
        Dim run As Decimal = rise / 2D
        Dim points = Build_Hanger_Path(lowerLeft + A_BV, lowerRight - A_BV, topY, bottomY)
        If Not Collect_Hanger_Bars_Ex_Is_Covered(points, top, bottom) Then
            msg_error.Add($"Nhịp {spanIndex + 1}: cốt treo tại dầm phụ không đủ vùng bê tông sau khi trừ ABV cho cạnh xiên và neo {HangerBarAnchorLength} mm.")
            Return False
        End If
        schedule = New kcs_common.KCS_CTK_FileService.cSTR_CTK_Info()
        schedule.DataType = ENUM_ThongKe_DataType.Thong_Ke
        schedule.Type_ID = 27
        schedule.Fi = subPoint.BarFi
        schedule.L1 = HangerBarAnchorLength
        schedule.L2 = CInt(Math.Round(Math.Sqrt(CDbl(rise * rise + run * run)) / 10D, 0, MidpointRounding.AwayFromZero) * 10D)
        schedule.L3 = CInt(Math.Round((lowerRight - lowerLeft) / 10D, 0, MidpointRounding.AwayFromZero) * 10D)
        schedule.xData = "RCB_SUBPOINT_HANGER"
        Return True
    End Function

    ''' <summary>Kiểm tra toàn bộ 5 đoạn nằm giữa hai biên bê tông đã lùi ABV.</summary>
    Private Shared Function Collect_Hanger_Bars_Ex_Is_Covered(points As List(Of cSTR_Point), top As List(Of cSTR_RCB_Segment), bottom As List(Of cSTR_RCB_Segment)) As Boolean
        For index As Integer = 1 To points.Count - 1
            For sampleIndex As Integer = 0 To 10
                Dim ratio As Decimal = sampleIndex / 10D
                Dim x As Decimal = points(index - 1).X + ratio * (points(index).X - points(index - 1).X)
                Dim y As Decimal = points(index - 1).Y + ratio * (points(index).Y - points(index - 1).Y)
                Dim topY As Decimal
                Dim bottomY As Decimal
                If Not Collect_Hanger_Bars_Ex_Try_Get_Boundary_Y(top, x, topY) OrElse Not Collect_Hanger_Bars_Ex_Try_Get_Boundary_Y(bottom, x, bottomY) Then
                    Return False
                End If
                If y > topY - A_BV + 0.001D OrElse y < bottomY + A_BV - 0.001D Then
                    Return False
                End If
            Next
        Next
        Return True
    End Function

    ''' <summary>Nội suy cao độ trên danh sách đoạn biên tại một hoành độ.</summary>
    Private Shared Function Collect_Hanger_Bars_Ex_Try_Get_Boundary_Y(segments As List(Of cSTR_RCB_Segment), x As Decimal, ByRef y As Decimal) As Boolean
        For Each segment In segments
            Dim minimumX As Decimal = Math.Min(segment.StartPoint.X, segment.EndPoint.X)
            Dim maximumX As Decimal = Math.Max(segment.StartPoint.X, segment.EndPoint.X)
            If x < minimumX - 0.001D OrElse x > maximumX + 0.001D Then Continue For
            If Math.Abs(segment.EndPoint.X - segment.StartPoint.X) <= 0.001D Then
                y = segment.StartPoint.Y
            Else
                Dim ratio As Decimal = (x - segment.StartPoint.X) / (segment.EndPoint.X - segment.StartPoint.X)
                y = segment.StartPoint.Y + ratio * (segment.EndPoint.Y - segment.StartPoint.Y)
            End If
            Return True
        Next
        Return False
    End Function



    ''' <summary>Cập nhật bản chụp cốt treo; lỗi giữ nguyên danh sách đã chấp nhận.</summary>
    Public Shared Function Refresh_Hanger_Bars(model As cSTR_RCB_INFO, settings As cSTR_Config_Settings, msg_error As List(Of String)) As Boolean
        Dim records = Collect_Hanger_Bars(model, settings, msg_error)
        If msg_error.Count > 0 Then Return False
        model.HangerBars = records
        Return True
    End Function
#End Region

#Region "Du lieu dai chong phinh theo dam"
    ''' <summary>Thu đai móc chống phình và số hiệu sau thép hông từ cùng bộ cấp số bản vẽ; trả bản sao cho ghi chú/thống kê, không sửa JSON model hoặc cache render.</summary>
    Public Shared Function Collect_Middle_Stirrups(model As cSTR_RCB_INFO, settings As cSTR_Config_Settings, msg_error As List(Of String)) As List(Of cSTR_RCB_MiddleStirrup)
        Dim plan = clsRCB_RebarMarks.Collect(model, settings, msg_error)
        If plan Is Nothing Then Return New List(Of cSTR_RCB_MiddleStirrup)()
        Return Newtonsoft.Json.JsonConvert.DeserializeObject(Of List(Of cSTR_RCB_MiddleStirrup))(Newtonsoft.Json.JsonConvert.SerializeObject(plan.MiddleStirrups))
    End Function

    ''' <summary>Thu hình học đai chống phình để cấp số trong lượt dựng; không gọi ngược bộ cấp số.</summary>
    Friend Shared Function Collect_Middle_Stirrups_Ex_Collect_Shapes(model As cSTR_RCB_INFO, settings As cSTR_Config_Settings, msg_error As List(Of String)) As List(Of cSTR_RCB_MiddleStirrup)
        msg_error.Clear()
        Dim result As New List(Of cSTR_RCB_MiddleStirrup)()
        If model Is Nothing Then
            msg_error.Add("Chưa có dầm để thu dữ liệu đai chống phình.")
            Return result
        End If
        Dim validation = clsFunc_RCB.Validate_Input(model)
        If Not validation.IsValid Then
            msg_error.AddRange(validation.Errors)
            Return result
        End If
        Dim simpleTypeId As Integer
        Dim simpleInput As cSTR_RCB_Type4QuickInput = Nothing
        If clsRCB_SimpleBeamLayout.Try_Read_Input(model, simpleTypeId, simpleInput) Then Return result
        model = clsRCB_EditService.Create_Render_Model(model)
        Dim defaults As New cSTR_Config_Settings()
        defaults.Set_Default()
        If settings Is Nothing Then
            settings = defaults
        End If
        Dim middleSettings As cSTR_Config_Settings = settings
        If settings.Typical_Mid_Fi <= 0 OrElse settings.Typical_Mid_A <= 0 OrElse settings.Typical_Mid_Hd < 0 Then
            middleSettings = defaults
        End If
        Dim tieInfo As cSTR_BAR_INFO = settings.Typical_Mid_Stirrup
        If tieInfo Is Nothing OrElse tieInfo.Fi <= 0 OrElse tieInfo.A <= 0 Then
            tieInfo = defaults.Typical_Mid_Stirrup
        End If
        Dim previousObjectId As Integer = id_object
        Try
            Dim axisX As Decimal = 0D
            For spanIndex As Integer = 0 To model.List_Beam.Count - 1
                Dim span = model.List_Beam(spanIndex)
                Dim first As cSTR_Point = Nothing
                Dim last As cSTR_Point = Nothing
                If Not molRender_Span.RCB_Render_Ex_Get_Beam_Start_End(axisX, 0D, span, model.List_Support(spanIndex), model.List_Support(spanIndex + 1), model.IsFoundationBeam, first, last) Then
                    msg_error.Add($"Nhịp {spanIndex + 1}: không còn khoảng thông thủy để bố trí đai chống phình.")
                    Return New List(Of cSTR_RCB_MiddleStirrup)()
                End If
                Dim top = molRender_Span.RCB_Render_Ex_Create_Beam_TopLine(first, last, span)
                Dim bottom = molRender_Span.RCB_Render_Ex_Create_Beam_BottomLine(first, last, span)
                Dim region = molRender_Span.RCB_Render_Ex_Join_Beam_Polygon(top, bottom)
                Dim boundaryXs = region.Select(Function(point) point.X).Distinct().OrderBy(Function(value) value).ToList()
                Dim maximumRows As Integer = 0
                For Each x In boundaryXs
                    Dim height = clsRCB_SectionLayout.GetEffectiveHeight(region, x)
                    maximumRows = Math.Max(maximumRows, middleSettings.Return_Bar_Mid_Typical_Num(height))
                Next
                If maximumRows > 0 Then
                    ' Dạng CTK 3, L2 = B - 2 ABV như RCB cũ; không lấy bán kính ký họa phụ thuộc tỷ lệ làm kích thước gia công.
                    Dim width As Integer = CInt(span.Section.B - 2D * A_BV)
                    If width <= 0 Then
                        msg_error.Add($"Nhịp {spanIndex + 1}: bề rộng đai chống phình sau khi trừ ABV phải lớn hơn 0.")
                        Return New List(Of cSTR_RCB_MiddleStirrup)()
                    End If
                    Dim group = result.FirstOrDefault(Function(item) item.Schedule.L2 = width)
                    If group Is Nothing Then
                        group = New cSTR_RCB_MiddleStirrup()
                        group.Spacing = tieInfo.A
                        group.Schedule.DataType = ENUM_ThongKe_DataType.Thong_Ke
                        group.Schedule.Type_ID = 3
                        group.Schedule.Fi = tieInfo.Fi
                        group.Schedule.L2 = width
                        group.Schedule.M = group.Schedule.Cal_M()
                        group.Schedule.xData = "RCB_MIDDLE_STIRRUP"
                        result.Add(group)
                    End If
                    group.SpanIndices.Add(spanIndex)
                    ' Trạm nằm trong thông thủy và lùi ABV ở cả hai đầu, không sinh thêm nét vẽ trên mặt đứng.
                    Dim stationX As Decimal = first.X + A_BV
                    Dim endX As Decimal = last.X - A_BV
                    While stationX <= endX
                        Dim height = clsRCB_SectionLayout.GetEffectiveHeight(region, stationX)
                        Dim rows = middleSettings.Return_Bar_Mid_Typical_Num(height)
                        If rows > 0 Then
                            group.Stations.Add(New cSTR_RCB_MiddleStirrupStation With {.SpanIndex = spanIndex, .Distance = stationX - axisX, .RowCount = rows})
                            group.Schedule.SL += rows
                        End If
                        stationX += tieInfo.A
                    End While
                End If
                axisX += span.Length
            Next
            For index As Integer = 0 To result.Count - 1
                result(index).Schedule.label = (index + 1).ToString(CultureInfo.InvariantCulture)
            Next
            Return result
        Catch ex As Exception
            msg_error.Add("Không thu được dữ liệu đai chống phình: " & ex.Message)
            Return New List(Of cSTR_RCB_MiddleStirrup)()
        Finally
            ' Constructor đoạn biên dùng bộ đếm render chung; lượt thu dữ liệu không được tiêu thụ định danh của bản vẽ.
            id_object = previousObjectId
        End Try
    End Function



    ''' <summary>Cập nhật nguyên bộ dữ liệu đai chống phình trên model ứng viên khi thu thập thành công; lỗi giữ nguyên bản chụp trước.</summary>
    Public Shared Function Refresh_Middle_Stirrups(model As cSTR_RCB_INFO, settings As cSTR_Config_Settings, msg_error As List(Of String)) As Boolean
        Dim records = Collect_Middle_Stirrups(model, settings, msg_error)
        If msg_error.Count > 0 Then
            Return False
        End If
        model.MiddleStirrups = records
        Return True
    End Function
#End Region

#Region "Helper"
    ''' <summary>
    ''' Sao chép độc lập thiết lập đai chính và bổ sung để chỉnh sửa phương án mà không dùng chung đối tượng nguồn.
    ''' </summary>
    Public Shared Function CopySettings(source As cSTR_RCB_StirrupSettings) As cSTR_RCB_StirrupSettings
        Dim result As New cSTR_RCB_StirrupSettings()
        If source Is Nothing Then
            Return result
        End If
        result.Enabled = source.Enabled
        result.UseCustomZones = source.UseCustomZones
        result.Distribution = source.Distribution
        result.Fi = source.Fi
        result.SpacingSupport = source.SpacingSupport
        result.SpacingMiddle = source.SpacingMiddle
        result.Shape = source.Shape
        result.HasAdditional = source.HasAdditional
        result.AdditionalLikeMain = source.AdditionalLikeMain
        result.AdditionalFi = source.AdditionalFi
        result.AdditionalSpacing = source.AdditionalSpacing
        result.AdditionalShape = source.AdditionalShape
        Return result
    End Function

    ''' <summary>
    ''' Sao chép phạm vi, loại, số nhánh và thông tin thép của một vùng đai sang đối tượng độc lập.
    ''' </summary>
    Public Shared Function CopyZone(source As cSTR_RCB_Stirrup_Zone) As cSTR_RCB_Stirrup_Zone
        Dim result As New cSTR_RCB_Stirrup_Zone()
        result.id = source.id
        result.StartDistance = source.StartDistance
        result.EndDistance = source.EndDistance
        result.LegCount = source.LegCount
        result.Type = source.Type
        result.IsAdditional = source.IsAdditional
        If source.Info IsNot Nothing Then
            result.Info.N = source.Info.N
            result.Info.Fi = source.Info.Fi
            result.Info.A = source.Info.A
            result.Info.SH = source.Info.SH
        End If
        Return result
    End Function

    ''' <summary>
    ''' Suy ra phương án nhập đai từ các vùng đã có, gồm đường kính, bước ở gối và giữa nhịp cùng thông tin đai bổ sung.
    ''' </summary>
    Public Shared Function InferSettings(span As cSTR_RCB_BEAM) As cSTR_RCB_StirrupSettings
        Dim settings As New cSTR_RCB_StirrupSettings()
        If span Is Nothing OrElse span.StirrupZones Is Nothing Then
            Return settings
        End If
        Dim zones As List(Of cSTR_RCB_Stirrup_Zone) = span.StirrupZones.Where(Function(zone) zone IsNot Nothing AndAlso zone.Info IsNot Nothing).ToList()
        settings.Enabled = zones.Count > 0
        settings.UseCustomZones = False
        Dim mainZones As List(Of cSTR_RCB_Stirrup_Zone) = zones.Where(Function(zone) Not zone.IsAdditional).OrderBy(Function(zone) zone.StartDistance).ToList()
        If mainZones.Count > 0 Then
            settings.Fi = mainZones(0).Info.Fi
            settings.SpacingSupport = mainZones(0).Info.A
            settings.SpacingMiddle = mainZones(mainZones.Count \ 2).Info.A
            settings.Shape = GetShape(mainZones(0).Type, mainZones(0).LegCount)
            If mainZones.Count = 1 Then
                settings.Distribution = ENUM_Beam_Stirrup_PhanBo_Type.PhanBo_Deu
            End If
        End If
        Dim additional As cSTR_RCB_Stirrup_Zone = zones.FirstOrDefault(Function(zone) zone.IsAdditional)
        If additional IsNot Nothing Then
            settings.HasAdditional = True
            settings.AdditionalFi = additional.Info.Fi
            settings.AdditionalSpacing = additional.Info.A
            settings.AdditionalShape = GetShape(additional.Type, additional.LegCount)
        End If
        Return settings
    End Function

    ''' <summary>
    ''' Tạo đai mặc định cho nhịp chưa có dữ liệu khi dầm đã có thép chính lớp 1 trên và dưới.
    ''' Chọn đai đều cho nhịp biên có gối ngoài và L nhỏ hơn 2000 mm; giữ nguyên thiết lập hoặc vùng đai đã tồn tại.
    ''' </summary>
    Public Shared Function TryEnsureDefaultStirrups(beam As cSTR_RCB_INFO, ByRef messages As List(Of String)) As Boolean
        messages = New List(Of String)()
        If beam Is Nothing OrElse beam.Design Is Nothing OrElse beam.List_Beam Is Nothing Then
            Return True
        End If
        Dim hasMainTop As Boolean = HasMainBar(beam, ENUM_Beam_Bar_Layer.TOP)
        Dim hasMainBottom As Boolean = HasMainBar(beam, ENUM_Beam_Bar_Layer.BOTTOM)
        If Not hasMainTop OrElse Not hasMainBottom Then
            Return True
        End If

        Dim pendingSettings As New Dictionary(Of Integer, cSTR_RCB_StirrupSettings)()
        Dim pendingZones As New Dictionary(Of Integer, List(Of cSTR_RCB_Stirrup_Zone))()
        For spanIndex As Integer = 0 To beam.List_Beam.Count - 1
            Dim span As cSTR_RCB_BEAM = beam.List_Beam(spanIndex)
            If span Is Nothing Then
                Continue For
            End If
            Dim hasExistingZones As Boolean = span.StirrupZones IsNot Nothing AndAlso span.StirrupZones.Count > 0
            If span.StirrupSettings IsNot Nothing OrElse hasExistingZones Then
                Continue For
            End If

            Dim settings As New cSTR_RCB_StirrupSettings()
            settings.Enabled = True
            If span.Length < 2000D AndAlso
                (TryEnsureDefaultStirrups_Ex_Has_Outer_Support(beam, spanIndex) OrElse
                 TryEnsureDefaultStirrups_Ex_Has_Outer_Support(beam, spanIndex + 1)) Then
                settings.Distribution = ENUM_Beam_Stirrup_PhanBo_Type.PhanBo_Deu
            End If
            Dim zones As List(Of cSTR_RCB_Stirrup_Zone) = Nothing
            Dim zoneMessages As List(Of String) = Nothing
            If Not TryBuildZones(beam, spanIndex, settings, zones, zoneMessages) Then
                If zoneMessages IsNot Nothing Then
                    messages.AddRange(zoneMessages)
                End If
                Return False
            End If
            pendingSettings.Add(spanIndex, settings)
            pendingZones.Add(spanIndex, zones)
        Next

        For Each spanIndex As Integer In pendingSettings.Keys
            Dim span As cSTR_RCB_BEAM = beam.List_Beam(spanIndex)
            span.StirrupSettings = pendingSettings(spanIndex)
            span.StirrupZones = pendingZones(spanIndex)
        Next
        Return True
    End Function

    ''' <summary>Kiểm tra đầu đang xét có gối đỡ ở ngoài cùng tuyến dầm; bỏ qua đầu tự do và vị trí nối không có gối.</summary>
    Private Shared Function TryEnsureDefaultStirrups_Ex_Has_Outer_Support(beam As cSTR_RCB_INFO, supportIndex As Integer) As Boolean
        If Not clsFunc_RCB.Can_Use_End_Only_Support(beam, supportIndex) Then Return False
        Dim support As cSTR_RCB_SUPPORT = beam.List_Support(supportIndex)
        If support Is Nothing Then Return False
        Return support.type <> ENUM_BeamSupportType.FREE AndAlso support.type <> ENUM_BeamSupportType.NONE
    End Function

    ''' <summary>
    ''' Kiểm tra dầm có thanh thép chính lớp 1 hợp lệ tại lớp trên hoặc dưới được yêu cầu hay không.
    ''' </summary>
    Private Shared Function HasMainBar(beam As cSTR_RCB_INFO, layer As ENUM_Beam_Bar_Layer) As Boolean
        Return beam.Design.Any(Function(bar) bar IsNot Nothing AndAlso bar.Info IsNot Nothing AndAlso bar.Info.N > 0 AndAlso bar.Info.Fi > 0 AndAlso bar.Layer_ID = layer AndAlso bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR)
    End Function

    ''' <summary>Dựng lại các vùng đai tự động bằng thuật toán hiện có sau đổi hình học/sơ đồ; giữ nguyên vùng tùy chỉnh, thao tác trên model ứng viên.</summary>
    Friend Shared Function Try_Rebuild_Automatic_Zones(model As cSTR_RCB_INFO, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        For spanIndex As Integer = 0 To model.List_Beam.Count - 1
            Dim span = model.List_Beam(spanIndex)
            If span Is Nothing OrElse span.StirrupSettings Is Nothing OrElse span.StirrupSettings.UseCustomZones Then
                Continue For
            End If
            Dim zones As List(Of cSTR_RCB_Stirrup_Zone) = Nothing
            If Not TryBuildZones(model, spanIndex, span.StirrupSettings, zones, msg_error) Then
                Return False
            End If
            span.StirrupZones = zones
        Next
        Return True
    End Function

    ''' <summary>
    ''' Kiểm tra và tạo vùng đai theo thiết lập; Type3 giật lên có gối kê trái chia theo bậc trên/cuối xiên, các trường hợp khác giữ phân bố đều/phần tư; tạo đai bổ sung theo lựa chọn.
    ''' </summary>
    Public Shared Function TryBuildZones(beam As cSTR_RCB_INFO, beamIndex As Integer, settings As cSTR_RCB_StirrupSettings, ByRef zones As List(Of cSTR_RCB_Stirrup_Zone), ByRef messages As List(Of String)) As Boolean
        zones = New List(Of cSTR_RCB_Stirrup_Zone)()
        messages = New List(Of String)()
        If beam Is Nothing OrElse beam.List_Beam Is Nothing OrElse beamIndex < 0 OrElse beamIndex >= beam.List_Beam.Count Then
            messages.Add("Hãy chọn nhịp dầm cần bố trí cốt đai.")
            Return False
        End If
        If settings Is Nothing Then
            messages.Add("Thiết lập cốt đai không được để trống.")
            Return False
        End If
        If Not settings.Enabled Then
            Return True
        End If
        If settings.Fi <= 0 OrElse settings.SpacingSupport <= 0 Then
            messages.Add("Đường kính và bước đai chính phải lớn hơn 0.")
        End If
        If settings.Distribution = ENUM_Beam_Stirrup_PhanBo_Type.PhanBo_14 AndAlso settings.SpacingMiddle <= 0 Then
            messages.Add("Bước đai giữa nhịp phải lớn hơn 0.")
        End If
        If settings.HasAdditional AndAlso (settings.AdditionalFi <= 0 OrElse settings.AdditionalSpacing <= 0) Then
            messages.Add("Đường kính và bước đai bổ sung phải lớn hơn 0.")
        End If
        If beam.List_Support Is Nothing OrElse beam.List_Support.Count <= beamIndex + 1 Then
            messages.Add("Nhịp dầm chưa có đủ hai gối để tính chiều dài thông thủy.")
        End If
        If messages.Count > 0 Then
            Return False
        End If
        Dim span As cSTR_RCB_BEAM = beam.List_Beam(beamIndex)
        Dim left As cSTR_RCB_SUPPORT = beam.List_Support(beamIndex)
        Dim right As cSTR_RCB_SUPPORT = beam.List_Support(beamIndex + 1)
        If span Is Nothing OrElse left Is Nothing OrElse right Is Nothing OrElse left.section Is Nothing OrElse right.section Is Nothing Then
            messages.Add("Tiết diện gối hoặc dữ liệu nhịp dầm chưa đầy đủ.")
            Return False
        End If
        Dim leftFace As Decimal = left.section.B - left.section.Dx
        Dim rightFace As Decimal = span.Length - right.section.Dx
        If left.type = ENUM_BeamSupportType.END_BEARING Then
            leftFace = -left.section.Dx
        End If
        If right.type = ENUM_BeamSupportType.END_BEARING Then
            rightFace = span.Length + right.section.B - right.section.Dx
        End If
        If left.type = ENUM_BeamSupportType.FREE OrElse left.type = ENUM_BeamSupportType.NONE Then
            leftFace = 0
        End If
        If right.type = ENUM_BeamSupportType.FREE OrElse right.type = ENUM_BeamSupportType.NONE Then
            rightFace = span.Length
        End If
        Dim clearLength As Decimal = rightFace - leftFace
        Dim first As Decimal = leftFace + 50
        Dim last As Decimal = rightFace - 50
        If first >= last Then
            messages.Add("Chiều dài thông thủy của nhịp phải lớn hơn 100 mm để bố trí cốt đai.")
            Return False
        End If
        Dim type3Stations As List(Of Decimal) = Nothing
        If Try_Get_Type3_Rising_Stations(beam, beamIndex, type3Stations) Then
            Dim firstBoundary As Decimal = type3Stations(1)
            Dim lastBoundary As Decimal = type3Stations(3)
            If firstBoundary <= first OrElse lastBoundary >= last OrElse firstBoundary >= lastBoundary Then
                messages.Add("Type3 giật cấp lên: ba vùng hình học không còn chiều dài dương sau khi lùi trạm đai đầu/cuối 50 mm.")
                Return False
            End If
            Dim middleSpacing As Integer = settings.SpacingSupport
            If settings.Distribution <> ENUM_Beam_Stirrup_PhanBo_Type.PhanBo_Deu Then
                middleSpacing = settings.SpacingMiddle
            End If
            zones.Add(CreateZone(1, first, firstBoundary, settings.Fi, settings.SpacingSupport, settings.Shape, False))
            zones.Add(CreateZone(2, firstBoundary, lastBoundary, settings.Fi, middleSpacing, settings.Shape, False))
            zones.Add(CreateZone(3, lastBoundary, last, settings.Fi, settings.SpacingSupport, settings.Shape, False))
        ElseIf settings.Distribution = ENUM_Beam_Stirrup_PhanBo_Type.PhanBo_Deu Then
            zones.Add(CreateZone(1, first, last, settings.Fi, settings.SpacingSupport, settings.Shape, False))
        Else
            Dim quarterLength As Decimal = 50 + Math.Round((clearLength - 100) / 4 / settings.SpacingSupport) * settings.SpacingSupport
            Dim leftBoundary As Decimal = leftFace + quarterLength
            Dim rightBoundary As Decimal = rightFace - quarterLength
            If leftBoundary <= first OrElse rightBoundary >= last OrElse leftBoundary >= rightBoundary Then
                messages.Add("Nhịp quá ngắn để bố trí đai 1/4 với bước đai đã nhập.")
                Return False
            End If
            zones.Add(CreateZone(1, first, leftBoundary, settings.Fi, settings.SpacingSupport, settings.Shape, False))
            ' Các vùng dùng chung biên; renderer loại đai trùng tại biên chung.
            zones.Add(CreateZone(2, leftBoundary, rightBoundary, settings.Fi, settings.SpacingMiddle, settings.Shape, False))
            zones.Add(CreateZone(zones.Count + 1, rightBoundary, last, settings.Fi, settings.SpacingSupport, settings.Shape, False))
        End If
        If settings.HasAdditional Then
            If settings.AdditionalLikeMain Then
                Dim mainZones As New List(Of cSTR_RCB_Stirrup_Zone)(zones)
                For Each mainZone As cSTR_RCB_Stirrup_Zone In mainZones
                    zones.Add(CreateZone(zones.Count + 1, mainZone.StartDistance, mainZone.EndDistance, settings.AdditionalFi, mainZone.Info.A, settings.AdditionalShape, True))
                Next
            Else
                zones.Add(CreateZone(zones.Count + 1, first, last, settings.AdditionalFi, settings.AdditionalSpacing, settings.AdditionalShape, True))
            End If
        End If
        Return True
    End Function

    ''' <summary>
    ''' Nhận diện Type3 giật lên với gối kê đầu trái và hai thân ngang; trả năm mốc X cục bộ theo tim đầu nhịp: mép trái, bậc trên, đầu xiên, cuối xiên, mép phải (mm).
    ''' Dùng chung cho chia vùng đai và DIM; không áp dụng dầm móng, profile giữ lại, nhịp nghiêng hoặc nhấn khác, không sửa model.
    ''' </summary>
    Friend Shared Function Try_Get_Type3_Rising_Stations(model As cSTR_RCB_INFO, spanIndex As Integer, ByRef stations As List(Of Decimal)) As Boolean
        stations = Nothing
        If model Is Nothing OrElse model.IsFoundationBeam OrElse model.List_Beam Is Nothing OrElse model.List_Support Is Nothing Then
            Return False
        End If
        If spanIndex <> 0 OrElse model.List_Beam.Count = 0 OrElse model.List_Support.Count < 2 Then
            Return False
        End If
        Dim span As cSTR_RCB_BEAM = model.List_Beam(spanIndex)
        Dim left As cSTR_RCB_SUPPORT = model.List_Support(spanIndex)
        Dim right As cSTR_RCB_SUPPORT = model.List_Support(spanIndex + 1)
        If span Is Nothing OrElse left Is Nothing OrElse right Is Nothing OrElse left.section Is Nothing OrElse right.section Is Nothing Then
            Return False
        End If
        If span.Type_Beam <> ENUM_TYPE_NHANTHEP.Type3 OrElse span.HasRetainedProfiles OrElse left.type <> ENUM_BeamSupportType.END_BEARING Then
            Return False
        End If
        If Math.Abs(span.StartLevel - span.EndLevel) > 0.001D OrElse span.List_Profile Is Nothing OrElse span.List_Profile.Count <> 2 Then
            Return False
        End If
        Dim top = span.List_Profile(0)
        Dim bottom = span.List_Profile(1)
        If top Is Nothing OrElse bottom Is Nothing OrElse top.IsType1Recess OrElse bottom.IsType1Recess Then
            Return False
        End If
        If top.Top <= 0.001D OrElse bottom.Bottom <= 0.001D OrElse Math.Abs(top.Bottom) > 0.001D OrElse Math.Abs(bottom.Top) > 0.001D Then
            Return False
        End If
        If Math.Abs(top.StartPoint - top.EndPoint) > 0.001D Then
            Return False
        End If
        Dim first As cSTR_Point = Nothing
        Dim last As cSTR_Point = Nothing
        If Not molRender_Span.RCB_Render_Ex_Get_Beam_Start_End(0D, 0D, span, left, right, model.IsFoundationBeam, first, last) Then
            Return False
        End If
        Dim stepX As Decimal = first.X + top.StartPoint
        Dim slopeStartX As Decimal = first.X + bottom.StartPoint
        Dim slopeEndX As Decimal = first.X + bottom.EndPoint
        Dim supportRightX As Decimal = left.section.B - left.section.Dx
        If stepX <= first.X + 0.001D OrElse slopeStartX < stepX - 0.001D OrElse slopeEndX <= slopeStartX + 0.001D OrElse slopeEndX >= last.X - 0.001D Then
            Return False
        End If
        If slopeStartX <= supportRightX + 0.001D Then
            Return False
        End If
        stations = New List(Of Decimal) From {first.X, stepX, slopeStartX, slopeEndX, last.X}
        Return True
    End Function

    ''' <summary>
    ''' Tạo vùng đai với phạm vi, số hiệu và thông số thép, đồng thời chuyển dạng đai được chọn thành loại cùng số nhánh lưu trong mô hình.
    ''' </summary>
    Public Shared Function CreateZone(id As Integer, startDistance As Decimal, endDistance As Decimal, diameter As Integer, spacing As Integer, shape As ENUM_Beam_Stirrup_Shape_Type, isAdditional As Boolean) As cSTR_RCB_Stirrup_Zone
        Dim zone As New cSTR_RCB_Stirrup_Zone()
        zone.id = id
        zone.StartDistance = startDistance
        zone.EndDistance = endDistance
        zone.Info.Fi = diameter
        zone.Info.A = spacing
        zone.Info.N = 0
        zone.Info.SH = id.ToString(CultureInfo.InvariantCulture)
        zone.IsAdditional = isAdditional
        zone.LegCount = 2
        Select Case shape
            Case ENUM_Beam_Stirrup_Shape_Type.Dai_Kep
                zone.Type = ENUM_RCB_Stirrup_Type.DoubleClosed
                zone.LegCount = 4
            Case ENUM_Beam_Stirrup_Shape_Type.Dai_LongChuU
                zone.Type = ENUM_RCB_Stirrup_Type.CShape
            Case ENUM_Beam_Stirrup_Shape_Type.Dai_1Nhanh, ENUM_Beam_Stirrup_Shape_Type.Dai_Moc
                zone.Type = ENUM_RCB_Stirrup_Type.Hook
                zone.LegCount = 1
            Case Else
                zone.Type = ENUM_RCB_Stirrup_Type.Closed
        End Select
        Return zone
    End Function

    ''' <summary>
    ''' Chuyển loại vùng đai và số nhánh thành dạng đai dùng trong trình nhập phương án cốt đai.
    ''' </summary>
    Private Shared Function GetShape(zoneType As ENUM_RCB_Stirrup_Type, legCount As Integer) As ENUM_Beam_Stirrup_Shape_Type
        Select Case zoneType
            Case ENUM_RCB_Stirrup_Type.DoubleClosed
                Return ENUM_Beam_Stirrup_Shape_Type.Dai_Kep
            Case ENUM_RCB_Stirrup_Type.CShape
                Return ENUM_Beam_Stirrup_Shape_Type.Dai_LongChuU
            Case ENUM_RCB_Stirrup_Type.Hook
                If legCount = 1 Then
                    Return ENUM_Beam_Stirrup_Shape_Type.Dai_1Nhanh
                End If
                Return ENUM_Beam_Stirrup_Shape_Type.Dai_Moc
            Case Else
                Return ENUM_Beam_Stirrup_Shape_Type.Dai_Don
        End Select
    End Function
#End Region
End Class
