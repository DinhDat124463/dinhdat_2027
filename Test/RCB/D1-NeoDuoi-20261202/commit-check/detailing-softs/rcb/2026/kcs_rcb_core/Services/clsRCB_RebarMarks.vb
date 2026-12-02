Imports System.Globalization
Imports System.Linq
Imports Newtonsoft.Json
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Adapter thu cấu tạo RCB trên hình học cuối cho lõi đánh số chung; mọi nhóm, kể cả thép chính, đều xét đường kính.</summary>
Public NotInheritable Class clsRCB_RebarMarks
    ''' <summary>Cấp lại từ 1 cho mỗi dầm trên bản sao render; không đổi điểm, ID hoặc dữ liệu dự án nguồn.</summary>
    Public Shared Sub Assign_Render_Marks(model As cSTR_RCB_INFO, settings As cSTR_Config_Settings, drawing As KCS_DrawingObjectData, renderedBars As List(Of cSTR_Beam_Bar_Rendered_Info))
        Dim plan As New cSTR_RCB_RebarMarkPlan()
        Dim candidates As New List(Of cSTR_RebarMarkCandidate)()
        For Each bar In model.Design
            Dim rendered = renderedBars.FirstOrDefault(Function(item) item.bar_id = bar.id)
            If rendered Is Nothing Then Continue For
            For Each piece In rendered.Segment_List.Where(Function(item) item.RenderPoints.Count > 1)
                Dim points = CTK.clsCTK_Shape.Get_Piece_Points(piece)
                Dim effectiveInfo = piece.Info
                If effectiveInfo Is Nothing Then effectiveInfo = bar.Info
                Dim key = Assign_Render_Marks_Ex_Number(effectiveInfo.Fi) & ":" & Assign_Render_Marks_Ex_Shape(points)
                Dim candidate As New cSTR_RebarMarkCandidate With {
                    .Group = clsRebarMarks.Get_Longitudinal_Group(bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP, bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR),
                    .StartX = Assign_Render_Marks_Ex_Start_X(renderedBars, bar.id),
                    .LayerOrder = clsRebarMarks.Get_Layer_Order(bar.Loc_ID), .SourceOrder = bar.id,
                    .PieceX = points.Min(Function(point) point.X), .ShapeKey = key}
                candidate.ApplyMark = Sub(mark)
                                          piece.Mark = mark
                                          piece.Info = New cSTR_BAR_INFO With {.N = effectiveInfo.N, .Fi = effectiveInfo.Fi, .A = effectiveInfo.A, .SH = mark}
                                          For Each entity In drawing.OfType(Of cSTR_DrawingStructureElement_Rebar)()
                                              If Object.ReferenceEquals(entity.points, piece.RenderPoints) Then
                                                  entity.info = piece.Info
                                              End If
                                          Next
                                      End Sub
                candidates.Add(candidate)
            Next
        Next
        For Each span In model.List_Beam
            For Each zone In span.StirrupZones
                Dim key = String.Join(":", {zone.IsAdditional.ToString(), Assign_Render_Marks_Ex_Number(zone.Info.Fi), CInt(zone.Type).ToString(CultureInfo.InvariantCulture), zone.LegCount.ToString(CultureInfo.InvariantCulture), Assign_Render_Marks_Ex_Number(span.Section.B - 2D * A_BV), Assign_Render_Marks_Ex_Number(span.Section.H - 2D * A_BV)})
                Dim zoneKey = model.List_Beam.IndexOf(span).ToString(CultureInfo.InvariantCulture) & ":" & zone.id.ToString(CultureInfo.InvariantCulture)
                Dim layerOrder As Integer = 0
                If zone.IsAdditional Then layerOrder = 1
                candidates.Add(New cSTR_RebarMarkCandidate With {
                    .Group = ENUM_RebarMarkGroup.Stirrup, .SpanOrder = model.List_Beam.IndexOf(span),
                    .StartX = zone.StartDistance, .LayerOrder = layerOrder, .ShapeKey = key,
                    .ApplyMark = Sub(mark)
                                     zone.Info.SH = mark
                                     plan.StirrupMarks(zoneKey) = mark
                                 End Sub})
            Next
        Next
        Dim msg_error As New List(Of String)()
        plan.HangerBars = clsRCB_StirrupLayout.Collect_Hanger_Bars_Ex_Collect_Shapes(model, settings, msg_error)
        If msg_error.Count > 0 Then Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        For Each group In plan.HangerBars
            candidates.Add(New cSTR_RebarMarkCandidate With {
                .Group = ENUM_RebarMarkGroup.Hanger, .SourceOrder = plan.HangerBars.IndexOf(group),
                .ShapeKey = plan.HangerBars.IndexOf(group).ToString(CultureInfo.InvariantCulture),
                .ApplyMark = Sub(mark)
                                 group.Schedule.label = mark
                                 For Each location In group.Locations
                                     Dim identity = $"RCB_SUBPOINT_HANGER_NOTE_{location.SpanIndex}_{location.SubPointId}"
                                     Assign_Render_Marks_Ex_Note(drawing, identity, mark)
                                 Next
                             End Sub})
        Next
        Dim middleBarLines = drawing.OfType(Of cSTR_DrawingLine)().Where(Function(item) item.layer = ENUM_DrawingObjectLayer.STEEL).ToList()
        For Each line In middleBarLines.Where(Function(item) If(item.xdata, String.Empty).StartsWith("RCB_MIDDLE_BAR_", StringComparison.Ordinal))
            Dim key = Assign_Render_Marks_Ex_Number(settings.Typical_Mid_Fi) & ":" & Assign_Render_Marks_Ex_Number(kcs_common.clsFunc_Math.Return_Khoang_Cach(line.start_point, line.end_point))
            candidates.Add(New cSTR_RebarMarkCandidate With {
                .Group = ENUM_RebarMarkGroup.SideBar, .StartX = Math.Min(line.start_point.X, line.end_point.X), .ShapeKey = key,
                .ApplyMark = Sub(mark)
                                 plan.MiddleBars.Add(New cSTR_RCB_MarkedMiddleBar With {.StartX = Math.Min(line.start_point.X, line.end_point.X), .EndX = Math.Max(line.start_point.X, line.end_point.X), .Mark = mark})
                                 Assign_Render_Marks_Ex_Note(drawing, line.xdata.Replace("RCB_MIDDLE_BAR_", "RCB_MIDDLE_BAR_NOTE_"), mark)
                             End Sub})
        Next
        plan.MiddleStirrups = clsRCB_StirrupLayout.Collect_Middle_Stirrups_Ex_Collect_Shapes(model, settings, msg_error)
        If msg_error.Count > 0 Then Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        For Each group In plan.MiddleStirrups
            candidates.Add(New cSTR_RebarMarkCandidate With {
                .Group = ENUM_RebarMarkGroup.SideTie, .SourceOrder = plan.MiddleStirrups.IndexOf(group),
                .ShapeKey = plan.MiddleStirrups.IndexOf(group).ToString(CultureInfo.InvariantCulture),
                .ApplyMark = Sub(mark) group.Schedule.label = mark})
        Next
        For spanIndex As Integer = 0 To model.List_Beam.Count - 1
            Dim span = model.List_Beam(spanIndex)
            Dim left = clsFunc_RCB.Get_Span_Start_X(model, spanIndex)
            Dim right = left + span.Length
            If Assign_Render_Marks_Ex_Has_Conke(model, renderedBars, left, right) Then
                Dim key = Assign_Render_Marks_Ex_Number(span.Section.B - 2D * A_BV)
                candidates.Add(New cSTR_RebarMarkCandidate With {
                    .Group = ENUM_RebarMarkGroup.Conke, .SpanOrder = spanIndex, .ShapeKey = key,
                    .ApplyMark = Sub(mark) plan.ConkeMarks(key) = mark})
            End If
        Next
        clsRebarMarks.Assign_Marks(candidates)
        For Each bar In model.Design
            Dim rendered = renderedBars.FirstOrDefault(Function(item) item.bar_id = bar.id)
            If rendered Is Nothing Then Continue For
            Dim marks = rendered.Segment_List.Select(Function(piece) piece.Mark).Distinct().ToList()
            bar.Info.SH = String.Join(",", marks)
            plan.BarMarks(bar.id) = bar.Info.SH
            rendered.Info = New cSTR_BAR_INFO With {.N = bar.Info.N, .Fi = bar.Info.Fi, .A = bar.Info.A, .SH = bar.Info.SH}
        Next
        model.RenderMarks = plan
        plan.SourceKey = Get_Source_Key(model, settings)
    End Sub

    ''' <summary>Lấy các số hiệu mảnh của thanh từ lượt dựng gần nhất cho editor, không ghi đè SH lưu trong model.</summary>
    Public Shared Function Get_Bar_Marks(model As cSTR_RCB_INFO, bar As cSTR_Beam_Bar_Info) As String
        Dim marks As String = Nothing
        If model IsNot Nothing AndAlso model.RenderMarks IsNot Nothing AndAlso model.RenderMarks.BarMarks.TryGetValue(bar.id, marks) Then Return marks
        Return If(bar.Info.SH, String.Empty)
    End Function

    ''' <summary>Tìm đầu vật lý trái của thanh để sắp thứ tự cấp số; thanh không có hình được đặt sau các thanh hợp lệ.</summary>
    Private Shared Function Assign_Render_Marks_Ex_Start_X(renderedBars As List(Of cSTR_Beam_Bar_Rendered_Info), barId As Integer) As Decimal
        Dim rendered = renderedBars.FirstOrDefault(Function(item) item.bar_id = barId)
        If rendered Is Nothing OrElse rendered.Segment_List.Count = 0 Then Return Decimal.MaxValue
        Return rendered.Segment_List.Where(Function(piece) piece.RenderPoints.Count > 1).Min(Function(piece) CTK.clsCTK_Shape.Get_Piece_Points(piece).Min(Function(point) point.X))
    End Function

    ''' <summary>Kiểm tra lớp K có trên hai thanh vật lý đi qua nhịp để chỉ cấp số con kê khi có cấu tạo này.</summary>
    Private Shared Function Assign_Render_Marks_Ex_Has_Conke(model As cSTR_RCB_INFO, renderedBars As List(Of cSTR_Beam_Bar_Rendered_Info), left As Decimal, right As Decimal) As Boolean
        For Each bar In model.Design
            If bar.Info.N <= 2 OrElse bar.Loc_ID <> ENUM_Beam_Bar_Loc.K_BAR Then Continue For
            Dim rendered = renderedBars.FirstOrDefault(Function(item) item.bar_id = bar.id)
            If rendered Is Nothing Then Continue For
            For Each piece In rendered.Segment_List
                If piece.RenderPoints.Count < 2 Then Continue For
                Dim points = If(piece.FabricationPoints, piece.RenderPoints)
                Dim minimumX = points.Min(Function(point) point.X)
                Dim maximumX = points.Max(Function(point) point.X)
                If minimumX < right AndAlso maximumX > left Then Return True
            Next
        Next
        Return False
    End Function

    ''' <summary>Lấy số đúng mảnh vật lý đi qua vị trí ghi chú hoặc mặt cắt, không dùng ID thay số hiệu.</summary>
    Public Shared Function Get_Bar_Mark(renderedBars As List(Of cSTR_Beam_Bar_Rendered_Info), bar As cSTR_Beam_Bar_Info, x As Decimal) As String
        Dim rendered = renderedBars.FirstOrDefault(Function(item) item.bar_id = bar.id)
        If rendered IsNot Nothing Then
            Dim pieces = rendered.Segment_List.Where(Function(item) item.RenderPoints.Count > 1 AndAlso item.RenderPoints.Min(Function(point) point.X) <= x + 0.001D AndAlso item.RenderPoints.Max(Function(point) point.X) >= x - 0.001D)
            Dim marks = pieces.Select(Function(piece) piece.Mark).Where(Function(mark) Not String.IsNullOrEmpty(mark)).Distinct().ToList()
            If marks.Count > 0 Then Return String.Join(",", marks)
        End If
        Return If(bar.Info.SH, String.Empty).Trim()
    End Function

    ''' <summary>Lấy số mảnh chứa đúng điểm chỉ 2D; tránh lấy nhầm mảnh chỉ có cùng khoảng X trong vùng nối chồng.</summary>
    Public Shared Function Get_Bar_Mark_At_Point(renderedBars As List(Of cSTR_Beam_Bar_Rendered_Info), bar As cSTR_Beam_Bar_Info, target As cSTR_Point) As String
        Dim rendered = renderedBars.FirstOrDefault(Function(item) item.bar_id = bar.id)
        If rendered IsNot Nothing Then
            For Each piece In rendered.Segment_List
                For index As Integer = 1 To piece.RenderPoints.Count - 1
                    Dim first = piece.RenderPoints(index - 1)
                    Dim last = piece.RenderPoints(index)
                    If target.X < Math.Min(first.X, last.X) - 0.001D OrElse target.X > Math.Max(first.X, last.X) + 0.001D Then Continue For
                    If target.Y < Math.Min(first.Y, last.Y) - 0.001D OrElse target.Y > Math.Max(first.Y, last.Y) + 0.001D Then Continue For
                    If kcs_common.clsFunc_Math.Return_Khoang_Cach(first, last) <= 0.001D Then Continue For
                    Dim distance = kcs_common.clsFunc_Math.Return_Khoang_Cach_Point_To_Line(target.X, target.Y, first.X, first.Y, last.X, last.Y)
                    If distance <= 0.001D Then Return piece.Mark
                Next
            Next
        End If
        Throw New InvalidOperationException("Điểm chỉ ghi chú không nằm trên mảnh thép " & bar.id.ToString(CultureInfo.InvariantCulture) & ".")
    End Function

    ''' <summary>Chữ ký phát hiện mọi thay đổi mô hình hoặc thiết lập làm cache số hiệu hết hiệu lực; không chứa cache JsonIgnore.</summary>
    Public Shared Function Get_Source_Key(model As cSTR_RCB_INFO, settings As cSTR_Config_Settings) As String
        Return kcs_common.clsFunc.md5(JsonConvert.SerializeObject(New Object() {model, settings,
            kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan,
            kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanMong}))
    End Function

    ''' <summary>Lấy bộ số hiệu từ cùng lượt dựng bản vẽ trên bản sao; khôi phục toàn bộ cache render sau khi thu dữ liệu cho lưu/thống kê.</summary>
    Public Shared Function Collect(model As cSTR_RCB_INFO, settings As cSTR_Config_Settings, msg_error As List(Of String)) As cSTR_RCB_RebarMarkPlan
        msg_error.Clear()
        If model Is Nothing Then
            msg_error.Add("Chưa có dữ liệu dầm để cấp số hiệu thép.")
            Return Nothing
        End If
        If settings Is Nothing Then
            settings = New cSTR_Config_Settings()
            settings.Set_Default()
        End If
        Dim sourceKey = Get_Source_Key(model, settings)
        If model.RenderMarks IsNot Nothing AndAlso model.RenderMarks.SourceKey = sourceKey Then Return model.RenderMarks
        Dim previousBeam = SYS_ConfigBeam
        Dim previousSettings = SYS_Config_Settings
        Dim previousDrawing = molRender.Data_Object
        Dim previousSections = molRender.Section_Data_Object
        Dim previousRegions = molRender.List_Region_Beam
        Dim previousSupports = molRender.List_Region_Support
        Dim previousTop = molRender.List_Segment_Top
        Dim previousBottom = molRender.List_Segment_Bottom
        Dim previousBars = molRender.List_Beam_Rebar_Rendered
        Dim previousHeight = molRender.TextHeight_MID
        Dim previousId = id_object
        Try
            SYS_Config_Settings = settings
            molRender.Data_Object = New KCS_DrawingObjectData()
            molRender.Section_Data_Object = New KCS_DrawingObjectData()
            molRender.List_Region_Beam = New List(Of List(Of cSTR_Point))()
            molRender.List_Region_Support = New List(Of List(Of cSTR_Point))()
            molRender.List_Segment_Top = New List(Of cSTR_RCB_Segment)()
            molRender.List_Segment_Bottom = New List(Of cSTR_RCB_Segment)()
            molRender.List_Beam_Rebar_Rendered = New List(Of cSTR_Beam_Bar_Rendered_Info)()
            Dim candidate = clsRCB_Project.Clone_Model(model)
            Dim drawing As KCS_DrawingObjectData = Nothing
            Dim errors As List(Of String) = Nothing
            If Not clsFunc_RCB.Try_RCB_Render(candidate, drawing, errors) Then
                msg_error.AddRange(errors)
                Return Nothing
            End If
            Dim plan = candidate.RenderMarks
            plan.SourceKey = sourceKey
            model.RenderMarks = plan
            Return plan
        Finally
            SYS_ConfigBeam = previousBeam
            SYS_Config_Settings = previousSettings
            molRender.Data_Object = previousDrawing
            molRender.Section_Data_Object = previousSections
            molRender.List_Region_Beam = previousRegions
            molRender.List_Region_Support = previousSupports
            molRender.List_Segment_Top = previousTop
            molRender.List_Segment_Bottom = previousBottom
            molRender.List_Beam_Rebar_Rendered = previousBars
            molRender.TextHeight_MID = previousHeight
            id_object = previousId
        End Try
    End Function

    ''' <summary>Lấy số con kê theo bề rộng gia công trong lượt dựng hiện hành.</summary>
    Public Shared Function Get_Conke_Mark(plan As cSTR_RCB_RebarMarkPlan, width As Decimal) As String
        If plan Is Nothing Then Return String.Empty
        Dim mark As String = String.Empty
        plan.ConkeMarks.TryGetValue(Assign_Render_Marks_Ex_Number(width - 2D * A_BV), mark)
        Return mark
    End Function

    ''' <summary>Chuẩn hóa kích thước mm tới 0,001, độc lập thiết lập dấu thập phân Windows.</summary>
    Private Shared Function Assign_Render_Marks_Ex_Number(value As Decimal) As String
        Return Math.Round(value, 3).ToString("0.###", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>Dùng cùng lõi CTK với bảng thống kê để phân biệt hướng gập, góc uốn và kích thước từng đoạn khi cấp số.</summary>
    Private Shared Function Assign_Render_Marks_Ex_Shape(source As List(Of cSTR_Point)) As String
        Return CTK.clsCTK_Shape.Get_Shape_Key(source)
    End Function

    ''' <summary>Thay riêng chữ số trong vòng có cùng định danh, giữ nguyên đường dẫn và điểm chỉ thép.</summary>
    Private Shared Sub Assign_Render_Marks_Ex_Note(drawing As KCS_DrawingObjectData, identity As String, mark As String)
        For Each noteText As cSTR_DrawingText In drawing.OfType(Of cSTR_DrawingText)().Where(Function(item) item.xdata = identity AndAlso item.layer = ENUM_DrawingObjectLayer.SOTHEP_TEXT)
            noteText.text_string = mark
        Next
    End Sub
End Class
