Imports System.Collections.Generic
Imports System.Globalization
Imports System.Linq
Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Public Class clsRCB_SectionLayout
    Private Const CoordinateTolerance As Decimal = 0.001

    ''' <summary>
    ''' Thu các vị trí cắt của tuyến dầm, tạo dữ liệu mặt cắt và gộp những mặt cắt có cùng cấu tạo, giữ số hiệu thép cùng vị trí cắt liên quan.
    ''' </summary>
    Public Shared Function Collect(model As cSTR_RCB_INFO, renderedBars As List(Of cSTR_Beam_Bar_Rendered_Info), beamRegions As List(Of List(Of cSTR_Point)), ByRef messages As List(Of String)) As List(Of cSTR_RCB_Section_Group)
        messages = New List(Of String)()
        Dim groups As New List(Of cSTR_RCB_Section_Group)()
        If model Is Nothing OrElse model.List_Beam Is Nothing OrElse model.List_Beam.Count = 0 Then
            messages.Add("Chưa có dữ liệu nhịp để tạo mặt cắt dầm.")
            Return groups
        End If
        If renderedBars Is Nothing Then
            renderedBars = New List(Of cSTR_Beam_Bar_Rendered_Info)()
        End If
        If beamRegions Is Nothing Then
            beamRegions = New List(Of List(Of cSTR_Point))()
        End If

        Dim msg_error As New List(Of String)()
        Dim middleStirrups = clsRCB_StirrupLayout.Collect_Middle_Stirrups(model, SYS_Config_Settings, msg_error)
        If msg_error.Count > 0 Then
            messages.AddRange(msg_error)
            Return groups
        End If

        For spanIndex As Integer = 0 To model.List_Beam.Count - 1
            Dim currentSpanIndex As Integer = spanIndex
            Dim cuts As List(Of cSTR_RCB_Section_Cut) = GetCutsForSpan(model, spanIndex, messages)
            For Each cut As cSTR_RCB_Section_Cut In cuts
                Dim drawingInfo As cSTR_RBS_Section_Info = BuildDrawingInfo(model, spanIndex, cut, renderedBars, beamRegions, messages)
                If drawingInfo Is Nothing Then
                    Continue For
                End If
                Dim middleStirrup = middleStirrups.FirstOrDefault(Function(item) item.SpanIndices.Contains(currentSpanIndex))
                If middleStirrup IsNot Nothing AndAlso drawingInfo.DrawingConfig.MiddleBarCountOverride > 0 Then
                    drawingInfo.DrawingConfig.MiddleStirrupLabel = middleStirrup.Schedule.label
                    drawingInfo.DrawingConfig.MiddleStirrupDiameter = middleStirrup.Schedule.Fi
                    drawingInfo.DrawingConfig.MiddleStirrupSpacing = middleStirrup.Spacing
                End If
                Dim key As String = BuildGroupKey(model, spanIndex, drawingInfo)
                Dim group As cSTR_RCB_Section_Group = groups.FirstOrDefault(Function(item) item.Key = key)
                If group Is Nothing Then
                    group = New cSTR_RCB_Section_Group()
                    group.Id = groups.Count + 1
                    group.Key = key
                    group.DrawingInfo = drawingInfo
                    group.HasMainStirrup = HasMainStirrupAtCut(model.List_Beam(spanIndex), cut.LocalDistance)
                    groups.Add(group)
                Else
                    MergeDrawingInfo(group.DrawingInfo, drawingInfo)
                End If
                cut.SectionId = group.Id
                group.Cuts.Add(cut)
            Next
        Next
        Return groups
    End Function

#Region "Helper"
    ''' <summary>
    ''' Tạo vị trí cắt cố định trong khoảng thông thủy: ba vị trí cho nhịp dài hơn 1500 mm và một vị trí giữa nhịp cho nhịp từ 1500 mm trở xuống.
    ''' </summary>
    Private Shared Function GetCutsForSpan(model As cSTR_RCB_INFO, spanIndex As Integer, messages As List(Of String)) As List(Of cSTR_RCB_Section_Cut)
        Dim result As New List(Of cSTR_RCB_Section_Cut)()
        Dim span As cSTR_RCB_BEAM = model.List_Beam(spanIndex)
        If span Is Nothing OrElse span.Length <= 0 Then
            messages.Add("Nhịp " & (spanIndex + 1) & " không có chiều dài hợp lệ để tạo mặt cắt.")
            Return result
        End If
        Dim leftClear As Decimal = GetLeftClearDistance(model, spanIndex)
        Dim rightClear As Decimal = GetRightClearDistance(model, spanIndex)
        Dim clearLength As Decimal = rightClear - leftClear
        If clearLength <= 0 Then
            messages.Add("Nhịp " & (spanIndex + 1) & " không còn khoảng thông thủy để tạo mặt cắt.")
            Return result
        End If
        If span.Length > 1500 Then
            AddCutIfMissing(result, model, spanIndex, leftClear + clearLength / 9)
            AddCutIfMissing(result, model, spanIndex, leftClear + clearLength / 2)
            AddCutIfMissing(result, model, spanIndex, rightClear - clearLength / 9)
        Else
            AddCutIfMissing(result, model, spanIndex, leftClear + clearLength / 2)
        End If
        Return result.OrderBy(Function(item) item.LocalDistance).ToList()
    End Function

    ''' <summary>
    ''' Thêm vị trí cắt chưa có trong sai số cho phép, đồng thời tính tọa độ chung của nó theo đầu nhịp.
    ''' </summary>
    Private Shared Sub AddCutIfMissing(cuts As List(Of cSTR_RCB_Section_Cut), model As cSTR_RCB_INFO, spanIndex As Integer, localDistance As Decimal)
        If cuts.Any(Function(item) Math.Abs(item.LocalDistance - localDistance) <= CoordinateTolerance) Then
            Return
        End If
        Dim cut As New cSTR_RCB_Section_Cut()
        cut.SpanIndex = spanIndex
        cut.LocalDistance = localDistance
        cut.GlobalX = clsFunc_RCB.Get_Span_Start_X(model, spanIndex) + localDistance
        cuts.Add(cut)
    End Sub

    ''' <summary>
    ''' Tính vị trí mặt gối trái trong nhịp, dùng 0 khi không có gối cần trừ vào chiều dài thông thủy.
    ''' </summary>
    Public Shared Function GetLeftClearDistance(model As cSTR_RCB_INFO, spanIndex As Integer) As Decimal
        If model.List_Support Is Nothing OrElse spanIndex >= model.List_Support.Count Then
            Return 0
        End If
        Dim support As cSTR_RCB_SUPPORT = model.List_Support(spanIndex)
        If DoesSupportTrimSpan(support) Then
            Return support.section.B - support.section.Dx
        End If
        Return 0
    End Function

    ''' <summary>
    ''' Tính vị trí mặt gối phải trong nhịp, dùng toàn bộ chiều dài nhịp khi không có gối cần cắt phần thông thủy.
    ''' </summary>
    Public Shared Function GetRightClearDistance(model As cSTR_RCB_INFO, spanIndex As Integer) As Decimal
        Dim span As cSTR_RCB_BEAM = model.List_Beam(spanIndex)
        If model.List_Support Is Nothing OrElse spanIndex + 1 >= model.List_Support.Count Then
            Return span.Length
        End If
        Dim support As cSTR_RCB_SUPPORT = model.List_Support(spanIndex + 1)
        If DoesSupportTrimSpan(support) Then
            Return span.Length - support.section.Dx
        End If
        Return span.Length
    End Function

    ''' <summary>
    ''' Kiểm tra loại gối có thực sự làm giảm khoảng thông thủy của nhịp hay chỉ là đầu tự do hoặc không có gối.
    ''' </summary>
    Private Shared Function DoesSupportTrimSpan(support As cSTR_RCB_SUPPORT) As Boolean
        If support Is Nothing OrElse support.section Is Nothing Then
            Return False
        End If
        Return support.type <> ENUM_BeamSupportType.NONE AndAlso support.type <> ENUM_BeamSupportType.FREE
    End Function

    ''' <summary>
    ''' Tạo dữ liệu RBS tại vị trí cắt từ chiều cao hình dầm thực tế, các thanh đi qua, cốt đai và cấu hình cấu tạo; báo thiếu thép chủ khi cần.
    ''' </summary>
    Friend Shared Function BuildDrawingInfo(model As cSTR_RCB_INFO, spanIndex As Integer, cut As cSTR_RCB_Section_Cut, renderedBars As List(Of cSTR_Beam_Bar_Rendered_Info), beamRegions As List(Of List(Of cSTR_Point)), messages As List(Of String)) As cSTR_RBS_Section_Info
        Dim span As cSTR_RCB_BEAM = model.List_Beam(spanIndex)
        If span.Section Is Nothing OrElse span.Section.B <= 0 OrElse span.Section.H <= 0 Then
            messages.Add("Nhịp " & (spanIndex + 1) & " thiếu kích thước tiết diện để tạo mặt cắt.")
            Return Nothing
        End If

        Dim sectionHeight As Decimal = span.Section.H
        Dim simpleTypeId As Integer
        Dim simpleInput As cSTR_RCB_Type4QuickInput = Nothing
        Dim isSimpleBeam As Boolean = clsRCB_SimpleBeamLayout.Try_Read_Input(model, simpleTypeId, simpleInput)
        If Not isSimpleBeam AndAlso spanIndex < beamRegions.Count Then
            Dim effectiveHeight As Decimal = GetEffectiveHeight(beamRegions(spanIndex), cut.GlobalX)
            If effectiveHeight > 0 Then
                sectionHeight = effectiveHeight
            End If
        End If

        Dim info As New cSTR_RBS_Section_Info()
        info.SectionCount = 2
        info.IsEndSection = True
        If isSimpleBeam Then
            info.BarCapacity = ENUM_Beam_BarCapacity.BarCapacity_Free
        ElseIf clsRCB_BarCapacity.GetCapacityByWidth(span.Section.B) = ENUM_Beam_BarCapacity.BarCapacity_Free Then
            info.BarCapacity = ENUM_Beam_BarCapacity.BarCapacity_Free
        Else
            info.BarCapacity = span.BarCapacity.GetValueOrDefault(model.BarCapacity)
        End If
        info.Label = "Mặt cắt"
        info.Quantity = 1
        info.Length = model.Return_Length_Total()
        info.IsFoundationBeam = model.IsFoundationBeam

        info.Section.B = span.Section.B
        info.Section.H = sectionHeight
        info.Section.Dx = span.Section.Dx
        If span.Slab IsNot Nothing Then
            If span.Slab.Left IsNot Nothing Then
                info.Slab.Left.IsEnabled = span.Slab.Left.IsEnabled
                info.Slab.Left.Thickness = span.Slab.Left.Thickness
                info.Slab.Left.OffsetFromBeamTop = span.Slab.Left.OffsetFromBeamTop
            End If
            If span.Slab.Right IsNot Nothing Then
                info.Slab.Right.IsEnabled = span.Slab.Right.IsEnabled
                info.Slab.Right.Thickness = span.Slab.Right.Thickness
                info.Slab.Right.OffsetFromBeamTop = span.Slab.Right.OffsetFromBeamTop
            End If
        End If
        info.AxisLabel.Text = If(model.SectionAxisLabel, String.Empty).Trim()
        info.AxisLabel.IsEnabled = info.AxisLabel.Text <> String.Empty
        info.DrawingConfig.DrawScale = clsFunc_RCB.Get_Draw_Scale(model, SYS_Config_Settings)
        Dim sectionScale = model.SectionDrawingScaleOverride.GetValueOrDefault(SYS_Config_Settings.SectionDrawScale)
        If sectionScale <= 0 Then sectionScale = info.DrawingConfig.DrawScale
        info.ScaleFactor = clsFunc_RBS.Get_Section_Scale_Factor(sectionScale)
        info.DrawingConfig.OnlyShowAxisWhenNamed = True
        Apply_Typical_Rebar_Config(info)
        If isSimpleBeam Then
            info.DrawingConfig.MiddleBarCountOverride = 0
            info.DrawingConfig.MiddleBarLabel = String.Empty
            info.DrawingConfig.MiddleStirrupLabel = String.Empty
            info.DrawingConfig.HungBarLabel = String.Empty
            info.Slab.Left.IsEnabled = True
            info.Slab.Left.Thickness = 120D
            info.Slab.Right.IsEnabled = True
            info.Slab.Right.Thickness = 120D
        End If

        Dim topMain As cSTR_RBS_RebarLayerInfo = CreateLayer(model, renderedBars, ENUM_Beam_Bar_Layer.TOP, ENUM_Beam_Bar_Loc.I_BAR, cut.GlobalX, cut.SpanIndex)
        Dim topK As cSTR_RBS_RebarLayerInfo = CreateLayer(model, renderedBars, ENUM_Beam_Bar_Layer.TOP, ENUM_Beam_Bar_Loc.K_BAR, cut.GlobalX, cut.SpanIndex)
        Dim topK3 As cSTR_RBS_RebarLayerInfo = CreateLayer(model, renderedBars, ENUM_Beam_Bar_Layer.TOP, ENUM_Beam_Bar_Loc.K3_BAR, cut.GlobalX, cut.SpanIndex)
        Dim bottomMain As cSTR_RBS_RebarLayerInfo = CreateLayer(model, renderedBars, ENUM_Beam_Bar_Layer.BOTTOM, ENUM_Beam_Bar_Loc.I_BAR, cut.GlobalX, cut.SpanIndex)
        Dim bottomK As cSTR_RBS_RebarLayerInfo = CreateLayer(model, renderedBars, ENUM_Beam_Bar_Layer.BOTTOM, ENUM_Beam_Bar_Loc.K_BAR, cut.GlobalX, cut.SpanIndex)
        Dim bottomK3 As cSTR_RBS_RebarLayerInfo = CreateLayer(model, renderedBars, ENUM_Beam_Bar_Layer.BOTTOM, ENUM_Beam_Bar_Loc.K3_BAR, cut.GlobalX, cut.SpanIndex)
        info.Rebar.TopLayers.Add(topMain)
        info.Rebar.TopLayers.Add(topK)
        info.Rebar.TopLayers.Add(topK3)
        info.Rebar.BottomLayers.Add(bottomMain)
        info.Rebar.BottomLayers.Add(bottomK)
        info.Rebar.BottomLayers.Add(bottomK3)
        info.Rebar.TopM = CreateLayer(model, renderedBars, ENUM_Beam_Bar_Layer.TOP, ENUM_Beam_Bar_Loc.M_BAR, cut.GlobalX, cut.SpanIndex)
        info.Rebar.BottomM = CreateLayer(model, renderedBars, ENUM_Beam_Bar_Layer.BOTTOM, ENUM_Beam_Bar_Loc.M_BAR, cut.GlobalX, cut.SpanIndex)
        info.MainBottomBarQuantity = If(info.Rebar.BottomM.IsEnabled, info.Rebar.BottomM.Quantity, 0)

        If Not topMain.IsEnabled OrElse Not bottomMain.IsEnabled Then
            messages.Add("Mặt cắt tại nhịp " & (spanIndex + 1) & " không tìm thấy đủ thép chủ trên và dưới.")
            Return Nothing
        End If

        If model.RenderMarks IsNot Nothing Then
            Dim activeMiddle = model.RenderMarks.MiddleBars.Where(Function(bar) bar.StartX <= cut.GlobalX + CoordinateTolerance AndAlso bar.EndX >= cut.GlobalX - CoordinateTolerance)
            info.DrawingConfig.MiddleBarLabel = String.Join(",", activeMiddle.Select(Function(bar) bar.Mark).Distinct())
            info.DrawingConfig.HungBarLabel = clsRCB_RebarMarks.Get_Conke_Mark(model.RenderMarks, span.Section.B)
        End If
        ApplyStirrupInfo(span, cut.LocalDistance, info)
        Return info
    End Function

    ''' <summary>
    ''' Ánh xạ cấu hình thép hông, chống phình và con kê của RCB sang mặt cắt; giữ số hiệu thực, dùng mặc định tách rời khi thông số thiếu hoặc không hợp lệ.
    ''' </summary>
    Public Shared Sub Apply_Typical_Rebar_Config(info As cSTR_RBS_Section_Info)
        Dim defaults As New cSTR_Config_Settings()
        defaults.Set_Default()
        Dim settings As cSTR_Config_Settings = SYS_Config_Settings
        If settings Is Nothing Then
            settings = defaults
        End If
        Dim config As cSTR_RBS_DrawingConfig = info.DrawingConfig
        Dim middleSettings As cSTR_Config_Settings = settings
        If settings.Typical_Mid_Fi <= 0 OrElse settings.Typical_Mid_A <= 0 OrElse settings.Typical_Mid_Hd < 0 Then
            middleSettings = defaults
        End If
        config.MiddleBarHeightLimit = middleSettings.Typical_Mid_Hd
        config.MiddleBarSpacing = middleSettings.Typical_Mid_A
        config.MiddleBarCountOverride = middleSettings.Return_Bar_Mid_Typical_Num(info.Section.H)
        config.MiddleBarDiameter = middleSettings.Typical_Mid_Fi
        config.MiddleStirrupLabel = String.Empty
        Dim middleStirrup As cSTR_BAR_INFO = settings.Typical_Mid_Stirrup
        If middleStirrup Is Nothing OrElse middleStirrup.Fi <= 0 OrElse middleStirrup.A <= 0 Then
            middleStirrup = defaults.Typical_Mid_Stirrup
        End If
        config.MiddleStirrupDiameter = middleStirrup.Fi
        config.MiddleStirrupSpacing = middleStirrup.A
        config.HungBarAsStirrup = settings.Typical_Hungbar_Rebar = ENUM_Typical_Hungbar_Rebar.Daimoc
        config.HungBarLabel = String.Empty
        Dim hungBar As cSTR_BAR_INFO = settings.Typical_Hungbar_Info_Cotthep
        Dim defaultHungBar As cSTR_BAR_INFO = defaults.Typical_Hungbar_Info_Cotthep
        If config.HungBarAsStirrup Then
            hungBar = settings.Typical_Hungbar_Info_Daimoc
            defaultHungBar = defaults.Typical_Hungbar_Info_Daimoc
        End If
        If hungBar IsNot Nothing Then
            config.HungBarLabel = If(hungBar.SH, String.Empty).Trim()
        End If
        If hungBar Is Nothing OrElse hungBar.Fi <= 0 OrElse hungBar.A <= 0 Then
            hungBar = defaultHungBar
        End If
        config.HungBarDiameter = hungBar.Fi
        config.HungBarSpacing = hungBar.A
    End Sub

    ''' <summary>
    ''' Chuyển thanh đang đi qua vị trí cắt thành lớp thép mặt cắt với số lượng, đường kính và số hiệu thực; trả lớp tắt nếu không có thanh.
    ''' </summary>
    Private Shared Function CreateLayer(model As cSTR_RCB_INFO, renderedBars As List(Of cSTR_Beam_Bar_Rendered_Info), layer As ENUM_Beam_Bar_Layer, location As ENUM_Beam_Bar_Loc, x As Decimal, spanIndex As Integer) As cSTR_RBS_RebarLayerInfo
        Dim result As New cSTR_RBS_RebarLayerInfo()
        If clsRCB_RebarJoin.Try_Get_Section_Layer(model, renderedBars, layer, location, x, result, spanIndex) Then Return result
        Dim bar As cSTR_Beam_Bar_Info = GetActiveBar(model, renderedBars, layer, location, x)
        If bar Is Nothing OrElse bar.Info Is Nothing Then
            Return result
        End If
        result.IsEnabled = True
        result.Quantity = bar.Info.N
        result.Diameter = bar.Info.Fi
        result.Label = clsRCB_RebarMarks.Get_Bar_Mark(renderedBars, bar, x)
        If Not String.IsNullOrWhiteSpace(result.Label) Then
            result.Labels.AddRange(result.Label.Split(","c))
        End If
        Return result
    End Function

    ''' <summary>
    ''' Tìm thanh đầu tiên theo mã, đúng lớp và vị trí gia cường, có đoạn hình đã dựng đi qua tọa độ cắt.
    ''' </summary>
    Private Shared Function GetActiveBar(model As cSTR_RCB_INFO, renderedBars As List(Of cSTR_Beam_Bar_Rendered_Info), layer As ENUM_Beam_Bar_Layer, location As ENUM_Beam_Bar_Loc, x As Decimal) As cSTR_Beam_Bar_Info
        If model.Design Is Nothing Then
            Return Nothing
        End If
        Dim matchingBars As IEnumerable(Of cSTR_Beam_Bar_Info) = model.Design.Where(
            Function(item)
                Return item IsNot Nothing AndAlso
                       item.Layer_ID = layer AndAlso
                       item.Loc_ID = location
            End Function)
        matchingBars = matchingBars.OrderBy(Function(item) item.id)
        Dim atRoofPeak As Boolean = False
        For spanIndex As Integer = 0 To model.List_Beam.Count - 1
            Dim span As cSTR_RCB_BEAM = model.List_Beam(spanIndex)
            If span.Type_Beam <> ENUM_TYPE_NHANTHEP.Roof OrElse span.RoofProfile Is Nothing Then Continue For
            Dim peakX As Decimal = clsFunc_RCB.Get_Span_Start_X(model, spanIndex) + GetLeftClearDistance(model, spanIndex) + span.RoofProfile.PeakDistance
            If Math.Abs(x - peakX) <= CoordinateTolerance Then atRoofPeak = True
        Next
        For Each bar As cSTR_Beam_Bar_Info In matchingBars
            Dim rendered As cSTR_Beam_Bar_Rendered_Info = renderedBars.FirstOrDefault(Function(item) item.bar_id = bar.id)
            If RenderedBarCrossesX(rendered, x, atRoofPeak) Then
                Dim pieceIndex = rendered.Segment_List.FindIndex(Function(piece) piece.RenderPoints.Count > 1 AndAlso piece.RenderPoints.Min(Function(point) point.X) < x AndAlso piece.RenderPoints.Max(Function(point) point.X) > x)
                Return clsRCB_BarSelection.Get_Piece_Bar(bar, pieceIndex)
            End If
        Next
        Return Nothing
    End Function

    ''' <summary>
    ''' Kiểm tra mặt cắt đi qua cạnh thép; tại đỉnh hai mái nhận cả đỉnh nội bộ nối hai cạnh liên tục, không nhận đầu mút thanh.
    ''' </summary>
    Private Shared Function RenderedBarCrossesX(rendered As cSTR_Beam_Bar_Rendered_Info, x As Decimal, Optional includeRoofVertex As Boolean = False) As Boolean
        If rendered Is Nothing OrElse rendered.Segment_List Is Nothing Then
            Return False
        End If
        For Each segment As cSTR_Beam_Bar_Rendered_Segment In rendered.Segment_List
            If segment Is Nothing OrElse segment.RenderPoints Is Nothing OrElse segment.RenderPoints.Count < 2 Then
                Continue For
            End If
            For pointIndex As Integer = 1 To segment.RenderPoints.Count - 1
                Dim firstPoint As cSTR_Point = segment.RenderPoints(pointIndex - 1)
                Dim secondPoint As cSTR_Point = segment.RenderPoints(pointIndex)
                Dim minimumX As Decimal = Math.Min(firstPoint.X, secondPoint.X)
                Dim maximumX As Decimal = Math.Max(firstPoint.X, secondPoint.X)
                If minimumX < x - CoordinateTolerance AndAlso maximumX > x + CoordinateTolerance Then
                    Return True
                End If
            Next
            If includeRoofVertex Then
                For pointIndex As Integer = 1 To segment.RenderPoints.Count - 2
                    Dim previous As cSTR_Point = segment.RenderPoints(pointIndex - 1)
                    Dim point As cSTR_Point = segment.RenderPoints(pointIndex)
                    Dim following As cSTR_Point = segment.RenderPoints(pointIndex + 1)
                    If Math.Abs(point.X - x) <= CoordinateTolerance AndAlso previous.X < x - CoordinateTolerance AndAlso following.X > x + CoordinateTolerance Then Return True
                Next
            End If
        Next
        Return False
    End Function



    ''' <summary>
    ''' Lấy vùng đai chính và bổ sung tại vị trí cắt rồi chép thông tin vào mặt cắt, tắt đai bổ sung nếu không có vùng tương ứng.
    ''' </summary>
    Private Shared Sub ApplyStirrupInfo(span As cSTR_RCB_BEAM, localDistance As Decimal, info As cSTR_RBS_Section_Info)
        Dim mainZone As cSTR_RCB_Stirrup_Zone = GetActiveStirrupZone(span, localDistance, False)
        Dim additionalZone As cSTR_RCB_Stirrup_Zone = GetActiveStirrupZone(span, localDistance, True)
        If mainZone IsNot Nothing AndAlso mainZone.Info IsNot Nothing Then
            CopyStirrup(mainZone, info.Stirrup.Main)
        End If
        If additionalZone IsNot Nothing AndAlso additionalZone.Info IsNot Nothing Then
            info.Stirrup.HasAdditional = True
            CopyStirrup(additionalZone, info.Stirrup.Additional)
        Else
            info.Stirrup.HasAdditional = False
        End If
    End Sub

    ''' <summary>
    ''' Tìm vùng đai đúng loại bao phủ vị trí cắt, ưu tiên vùng ngắn hơn khi các ranh giới cùng khớp.
    ''' </summary>
    Private Shared Function GetActiveStirrupZone(span As cSTR_RCB_BEAM, localDistance As Decimal, isAdditional As Boolean) As cSTR_RCB_Stirrup_Zone
        If span.StirrupZones Is Nothing Then
            Return Nothing
        End If
        Dim matchingZones As IEnumerable(Of cSTR_RCB_Stirrup_Zone) = span.StirrupZones.Where(
            Function(zone)
                Return zone IsNot Nothing AndAlso
                       zone.IsAdditional = isAdditional AndAlso
                       zone.StartDistance - CoordinateTolerance <= localDistance AndAlso
                       zone.EndDistance + CoordinateTolerance >= localDistance
            End Function)
        matchingZones = matchingZones.OrderBy(Function(zone) zone.EndDistance - zone.StartDistance)
        Return matchingZones.FirstOrDefault()
    End Function

    ''' <summary>
    ''' Xác định tại vị trí cắt có vùng đai chính hay không để quyết định mặt cắt cần vẽ đai chính.
    ''' </summary>
    Private Shared Function HasMainStirrupAtCut(span As cSTR_RCB_BEAM, localDistance As Decimal) As Boolean
        Return GetActiveStirrupZone(span, localDistance, False) IsNot Nothing
    End Function

    ''' <summary>
    ''' Chép số hiệu thực, đường kính, bước và dạng đai từ vùng RCB sang mặt cắt; lưu bước đai để có thể gộp ghi chú.
    ''' </summary>
    Private Shared Sub CopyStirrup(source As cSTR_RCB_Stirrup_Zone, target As cSTR_RBS_StirrupInfo)
        target.Label = String.Empty
        If source.Info IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(source.Info.SH) Then
            target.Label = source.Info.SH.Trim()
            target.Labels.Add(target.Label)
        End If
        target.Diameter = source.Info.Fi
        target.Spacing1 = source.Info.A
        target.Spacing2 = source.Info.A
        target.Quantity = 1
        target.Type = MapStirrupType(source)
        If source.Info.A > 0 Then
            target.DisplaySpacings.Add(source.Info.A)
        End If
    End Sub

    ''' <summary>
    ''' Ánh xạ dạng vùng đai RCB và số nhánh sang kiểu hình đai mà renderer mặt cắt sử dụng.
    ''' </summary>
    Private Shared Function MapStirrupType(zone As cSTR_RCB_Stirrup_Zone) As ENUM_Beam_Stirrup_Shape_Type
        Select Case zone.Type
            Case ENUM_RCB_Stirrup_Type.DoubleClosed
                Return ENUM_Beam_Stirrup_Shape_Type.Dai_Kep
            Case ENUM_RCB_Stirrup_Type.CShape
                Return ENUM_Beam_Stirrup_Shape_Type.Dai_LongChuU
            Case ENUM_RCB_Stirrup_Type.Hook
                If zone.LegCount = 1 Then
                    Return ENUM_Beam_Stirrup_Shape_Type.Dai_1Nhanh
                End If
                Return ENUM_Beam_Stirrup_Shape_Type.Dai_Moc
            Case Else
                Return ENUM_Beam_Stirrup_Shape_Type.Dai_Don
        End Select
    End Function

    ''' <summary>
    ''' Nội suy giao điểm của đường cắt đứng với biên vùng dầm để tính chiều cao thực tại vị trí có nhấn hoặc thay đổi cao độ.
    ''' </summary>
    Friend Shared Function GetEffectiveHeight(region As List(Of cSTR_Point), x As Decimal) As Decimal
        Dim bottom As Decimal
        Dim top As Decimal
        If Not Try_Get_Vertical_Bounds(region, x, bottom, top) Then Return 0D
        Return top - bottom
    End Function

    ''' <summary>Lấy hai cao độ biên ngoài tại đúng trạm cắt. Tại bậc đứng, đáy lấy theo mép thấp hơn.</summary>
    Friend Shared Function Try_Get_Vertical_Bounds(region As List(Of cSTR_Point), x As Decimal, ByRef bottom As Decimal, ByRef top As Decimal) As Boolean
        If region Is Nothing OrElse region.Count < 3 Then
            Return False
        End If
        Dim intersections As New List(Of Decimal)()
        For pointIndex As Integer = 1 To region.Count - 1
            Dim firstPoint As cSTR_Point = region(pointIndex - 1)
            Dim secondPoint As cSTR_Point = region(pointIndex)
            Dim minimumX As Decimal = Math.Min(firstPoint.X, secondPoint.X)
            Dim maximumX As Decimal = Math.Max(firstPoint.X, secondPoint.X)
            If x < minimumX - CoordinateTolerance OrElse x > maximumX + CoordinateTolerance Then
                Continue For
            End If
            If Math.Abs(secondPoint.X - firstPoint.X) <= CoordinateTolerance Then
                Continue For
            End If
            Dim ratio As Decimal = (x - firstPoint.X) / (secondPoint.X - firstPoint.X)
            If ratio >= 0 AndAlso ratio <= 1 Then
                intersections.Add(firstPoint.Y + ratio * (secondPoint.Y - firstPoint.Y))
            End If
        Next
        If intersections.Count < 2 Then
            Return False
        End If
        bottom = intersections.Min()
        top = intersections.Max()
        Return True
    End Function

    ''' <summary>
    ''' Tạo khóa theo tiết diện, bố trí thanh và dạng đai để gộp các mặt cắt có cùng hình học mà vẫn cho phép giữ nhiều số hiệu hoặc bước đai.
    ''' </summary>
    Private Shared Function BuildGroupKey(model As cSTR_RCB_INFO, spanIndex As Integer, info As cSTR_RBS_Section_Info) As String
        Dim values As New List(Of String)()
        AddKeyValue(values, info.Section.B)
        AddKeyValue(values, info.Section.H)
        AddKeyValue(values, info.Section.Dx)
        AddKeyValue(values, model.List_Beam(spanIndex).Section.Dy)
        values.Add(info.Slab.Left.IsEnabled.ToString())
        AddKeyValue(values, info.Slab.Left.Thickness)
        AddKeyValue(values, info.Slab.Left.OffsetFromBeamTop)
        values.Add(info.Slab.Right.IsEnabled.ToString())
        AddKeyValue(values, info.Slab.Right.Thickness)
        AddKeyValue(values, info.Slab.Right.OffsetFromBeamTop)
        values.Add(CInt(info.BarCapacity).ToString(CultureInfo.InvariantCulture))
        values.Add(info.IsFoundationBeam.ToString())
        values.Add(info.DrawingConfig.MiddleBarLabel)
        values.Add(info.DrawingConfig.HungBarLabel)
        values.Add(info.DrawingConfig.MiddleStirrupLabel)
        AddLayerKey(values, info.Rebar.TopLayers(0))
        AddLayerKey(values, info.Rebar.TopM)
        AddLayerKey(values, info.Rebar.TopLayers(1))
        AddLayerKey(values, info.Rebar.TopLayers(2))
        AddLayerKey(values, info.Rebar.BottomLayers(0))
        AddLayerKey(values, info.Rebar.BottomM)
        AddLayerKey(values, info.Rebar.BottomLayers(1))
        AddLayerKey(values, info.Rebar.BottomLayers(2))
        Dim hasMain As Boolean = info.Stirrup.Main.DisplaySpacings.Count > 0
        values.Add(hasMain.ToString())
        If hasMain Then
            values.Add(CInt(info.Stirrup.Main.Type).ToString(CultureInfo.InvariantCulture))
            values.Add(info.Stirrup.Main.Diameter.ToString(CultureInfo.InvariantCulture))
        End If
        values.Add(info.Stirrup.HasAdditional.ToString())
        If info.Stirrup.HasAdditional Then
            values.Add(CInt(info.Stirrup.Additional.Type).ToString(CultureInfo.InvariantCulture))
            values.Add(info.Stirrup.Additional.Diameter.ToString(CultureInfo.InvariantCulture))
            values.Add(info.Stirrup.Additional.Quantity.ToString(CultureInfo.InvariantCulture))
        End If
        Return String.Join("|", values)
    End Function

    ''' <summary>
    ''' Định dạng số thập phân theo quy ước thống nhất trước khi thêm vào khóa gộp mặt cắt.
    ''' </summary>
    Private Shared Sub AddKeyValue(values As List(Of String), value As Decimal)
        values.Add(value.ToString("0.###", CultureInfo.InvariantCulture))
    End Sub

    ''' <summary>
    ''' Thêm trạng thái bật, số lượng và đường kính lớp thép vào khóa để chỉ gộp các mặt cắt có cùng cấu tạo thanh.
    ''' </summary>
    Private Shared Sub AddLayerKey(values As List(Of String), layer As cSTR_RBS_RebarLayerInfo)
        values.Add(layer.IsEnabled.ToString())
        values.Add(layer.Quantity.ToString(CultureInfo.InvariantCulture))
        values.Add(layer.Diameter.ToString(CultureInfo.InvariantCulture))
        If layer.TransverseCoordinates IsNot Nothing Then
            For Each coordinate In layer.TransverseCoordinates
                values.Add(coordinate.ToString("0.###", CultureInfo.InvariantCulture))
            Next
        End If
        If layer.TransverseBars IsNot Nothing Then
            For Each bar In layer.TransverseBars
                values.Add(bar.SH & ":" & bar.Fi.ToString(CultureInfo.InvariantCulture))
            Next
        End If
    End Sub

    ''' <summary>
    ''' Gộp danh sách số hiệu của từng lớp và thông tin bước đai từ mặt cắt tương đương vào nhóm đang có.
    ''' </summary>
    Private Shared Sub MergeDrawingInfo(target As cSTR_RBS_Section_Info, source As cSTR_RBS_Section_Info)
        MergeLayer(target.Rebar.TopLayers(0), source.Rebar.TopLayers(0))
        MergeLayer(target.Rebar.TopM, source.Rebar.TopM)
        MergeLayer(target.Rebar.TopLayers(1), source.Rebar.TopLayers(1))
        MergeLayer(target.Rebar.TopLayers(2), source.Rebar.TopLayers(2))
        MergeLayer(target.Rebar.BottomLayers(0), source.Rebar.BottomLayers(0))
        MergeLayer(target.Rebar.BottomM, source.Rebar.BottomM)
        MergeLayer(target.Rebar.BottomLayers(1), source.Rebar.BottomLayers(1))
        MergeLayer(target.Rebar.BottomLayers(2), source.Rebar.BottomLayers(2))
        MergeSpacings(target.Stirrup.Main, source.Stirrup.Main)
        If target.Stirrup.HasAdditional AndAlso source.Stirrup.HasAdditional Then
            MergeSpacings(target.Stirrup.Additional, source.Stirrup.Additional)
        End If
    End Sub

    ''' <summary>
    ''' Bổ sung các số hiệu không rỗng và chưa có của lớp thép nguồn vào lớp đại diện của nhóm mặt cắt.
    ''' </summary>
    Private Shared Sub MergeLayer(target As cSTR_RBS_RebarLayerInfo, source As cSTR_RBS_RebarLayerInfo)
        If target Is Nothing OrElse source Is Nothing OrElse source.Labels Is Nothing Then
            Return
        End If
        For Each label As String In source.Labels
            If Not String.IsNullOrWhiteSpace(label) AndAlso Not target.Labels.Contains(label) Then
                target.Labels.Add(label)
            End If
        Next
    End Sub

    ''' <summary>
    ''' Gộp các bước đai dương và số hiệu không trùng, rồi đồng bộ hai bước đại diện dùng khi vẽ mặt cắt.
    ''' </summary>
    Private Shared Sub MergeSpacings(target As cSTR_RBS_StirrupInfo, source As cSTR_RBS_StirrupInfo)
        If target Is Nothing OrElse source Is Nothing OrElse source.DisplaySpacings Is Nothing Then
            Return
        End If
        For Each spacing As Integer In source.DisplaySpacings
            If spacing > 0 AndAlso Not target.DisplaySpacings.Contains(spacing) Then
                target.DisplaySpacings.Add(spacing)
            End If
        Next
        If source.Labels IsNot Nothing Then
            For Each label As String In source.Labels
                If Not String.IsNullOrWhiteSpace(label) AndAlso Not target.Labels.Contains(label) Then
                    target.Labels.Add(label)
                End If
            Next
        End If
        If target.DisplaySpacings.Count > 0 Then
            target.Spacing1 = target.DisplaySpacings(0)
            target.Spacing2 = target.DisplaySpacings(Math.Min(1, target.DisplaySpacings.Count - 1))
        End If
    End Sub

#End Region
End Class

