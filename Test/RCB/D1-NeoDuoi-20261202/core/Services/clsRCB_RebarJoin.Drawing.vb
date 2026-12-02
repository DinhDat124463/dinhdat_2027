Imports System.Globalization
Imports System.Windows
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Partial Public NotInheritable Class clsRCB_RebarJoin
    ''' <summary>Thu các lớp đã nối khi cấu hình truyền vào bật chèn chi tiết. Dựng thanh vật lý một lần cho mọi gối, giữ các đầu chưa ghép của chính lớp đó để đối chiếu.</summary>
    Friend Shared Function Get_Joined_Layers(rendered As cSTR_RCB_RenderResult, Optional settings As cSTR_Config_Settings = Nothing) As List(Of cSTR_RCB_JoinPreview)
        If settings Is Nothing Then settings = SYS_Config_Settings
        If Not settings.Misc.InsertRebarJoinDetails Then Return New List(Of cSTR_RCB_JoinPreview)()
        If rendered.JoinedLayers IsNot Nothing Then Return rendered.JoinedLayers
        Dim result As New List(Of cSTR_RCB_JoinPreview)()
        Dim model = rendered.RenderedModel
        Dim links = Get_All_Links(model, rendered.RenderedBars)
        If model IsNot Nothing AndAlso links.Count > 0 Then
            Dim msg_error As New List(Of String)()
            Dim physical As List(Of cSTR_RCB_Rebar3D) = Nothing
            If Not clsRCB_Rebar3D.Try_Build(model, rendered.RenderedBars, rendered.BeamRegions, physical, msg_error) Then
                Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
            End If
            Dim bars = model.Design.ToDictionary(Function(bar) bar.id)
            For Each support In links.GroupBy(Function(link) link.SupportIndex).OrderBy(Function(item) item.Key)
                Dim joined = support.GroupBy(Function(link)
                                                 Dim bar = bars(link.LeftBar.BarId)
                                                 Return (Layer:=bar.Layer_ID, Location:=bar.Loc_ID)
                                             End Function)
                For Each row In joined.OrderBy(Function(item) item.Key.Layer).ThenBy(Function(item) item.Key.Location)
                    Dim lane As New cSTR_RCB_SelectionLane With {.Layer = row.Key.Layer, .Location = row.Key.Location}
                    Dim preview = Create_Preview_From_Rows(model, rendered.RenderedBars, rendered.BeamRegions, rendered.SupportRegions, lane, support.Key, physical)
                    Dim actual = preview.Bars.Where(Function(bar) bar.JoinId > 0).Select(Function(bar) bar.JoinId)
                    If Not New HashSet(Of Integer)(actual).SetEquals(row.Select(Function(link) link.id)) Then
                        Throw New InvalidOperationException($"Thiếu hình thanh đã nối ở gối {support.Key + 1}.")
                    End If
                    result.Add(preview)
                Next
            Next
        End If
        rendered.JoinedLayers = result
        Return result
    End Function

    ''' <summary>Ghép chi tiết nối tiếp bên phải, cùng hàng mặt cắt của bản vẽ đầy đủ bằng đúng bộ dựng và tỷ lệ dùng khi xếp khung.</summary>
    Friend Shared Sub Append_To_Sheet(drawing As KCS_DrawingObjectData, rendered As cSTR_RCB_RenderResult, beamName As String, settings As cSTR_Config_Settings)
        Dim layers = Get_Joined_Layers(rendered, settings)
        If layers.Count = 0 Then Return
        Dim drawScale = clsFunc_RCB.Get_Draw_Scale(rendered.RenderedModel, settings)
        Dim sectionScale = rendered.RenderedModel.SectionDrawingScaleOverride.GetValueOrDefault(settings.SectionDrawScale)
        Dim bounds = clsRCB_FloorRenderer.Get_Preview_Bounds(drawing)
        Dim gap = 4D * Get_TextHeight(drawScale)
        Dim nextX = CDec(bounds.Left)
        Dim topY = CDec(bounds.Top) - gap
        Dim sectionDrawing As New KCS_DrawingObjectData()
        For Each item In drawing
            If String.IsNullOrEmpty(item.xdata) Then Continue For
            Dim identity = item.xdata.Split("|"c)(0)
            If Not identity.StartsWith("RCB_SECTION_", StringComparison.Ordinal) Then Continue For
            Dim sectionId As Integer
            'Chỉ lấy hình/khung mặt cắt; RCB_SECTION_LABEL là ký hiệu cắt nằm trên hình dọc.
            If Integer.TryParse(identity.Substring("RCB_SECTION_".Length), sectionId) Then
                sectionDrawing.Add(item)
            End If
        Next
        If sectionDrawing.Count > 0 Then
            Dim sectionBounds = clsRCB_FloorRenderer.Get_Preview_Bounds(sectionDrawing)
            If Not sectionBounds.IsEmpty Then
                nextX = CDec(sectionBounds.Right) + gap
                topY = CDec(sectionBounds.Bottom)
            End If
        End If
        Dim sectionFrames = sectionDrawing.OfType(Of cSTR_DrawingPolyline)().Where(
            Function(item) item.layer = ENUM_DrawingObjectLayer.KHONG_IN AndAlso item.xdata.Contains("RCB_NON_PRINT_SECTION_FRAME")).ToList()
        Dim rowBounds As Rect = Rect.Empty
        For Each frame In sectionFrames
            rowBounds.Union(clsRCB_FloorRenderer.Get_Preview_Bounds(New KCS_DrawingObjectData From {frame}))
        Next
        Dim details As New List(Of KCS_DrawingObjectData)()
        Dim padding = 2D * Get_TextHeight(drawScale)
        Dim rowBottom As Decimal = 0D
        If Not rowBounds.IsEmpty Then
            topY = CDec(rowBounds.Bottom)
            rowBottom = CDec(rowBounds.Top)
        End If
        For Each layer In layers
            Dim detail = Draw_Joined_Layer(layer, rendered, beamName, sectionScale, drawScale)
            details.Add(detail)
            If Not rowBounds.IsEmpty Then
                Dim detailBounds = clsRCB_FloorRenderer.Get_Preview_Bounds(detail)
                rowBottom = Math.Min(rowBottom, topY - CDec(detailBounds.Height) - 2D * padding)
            End If
        Next
        'Nếu chi tiết cao hơn ô mặt cắt, nới đáy chung để mọi khung cùng hàng và chứa đủ nội dung.
        If Not rowBounds.IsEmpty Then
            For Each frame In sectionFrames
                For Each point In frame.points
                    If Math.Abs(point.Y - CDec(rowBounds.Top)) < 0.001D Then point.Y = rowBottom
                Next
            Next
        End If
        For index As Integer = 0 To layers.Count - 1
            Dim detail = details(index)
            Dim detailBounds = clsRCB_FloorRenderer.Get_Preview_Bounds(detail)
            Dim inset As Decimal = 0D
            If Not rowBounds.IsEmpty Then inset = padding
            clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(detail, New cSTR_Point(nextX + inset - CDec(detailBounds.Left), topY - inset - CDec(detailBounds.Bottom)))
            Dim identity = Get_Layer_Key(layers(index))
            For Each item In detail
                item.xdata = identity
            Next
            drawing.AddRange(detail)
            Dim cellWidth = CDec(detailBounds.Width) + 2D * inset
            If Not rowBounds.IsEmpty Then
                Dim frame = drawing.Add_Rectangule(nextX, rowBottom, nextX + cellWidth, topY, ENUM_DrawingObjectLayer.KHONG_IN)
                frame.xdata = identity & "|RCB_NON_PRINT_JOIN_FRAME"
                frame.stroke_color = ENUM_Color.Gray
                frame.is_closed = True
                frame.line_thickness = ENUM_LineThickness.Thin
                frame.is_ForSelectObject = False
                frame.is_NotForCAD = True
            End If
            nextX += cellWidth + gap
        Next
    End Sub

    ''' <summary>Khóa tỷ lệ của lớp thép tại một gối, ổn định khi thêm hoặc bớt một cặp trong lớp.</summary>
    Friend Shared Function Get_Layer_Key(layer As cSTR_RCB_JoinPreview) As String
        Return "RCB_JOIN_" & layer.SupportIndex.ToString(CultureInfo.InvariantCulture) & "_" & layer.Layer.ToString() & "_" & layer.Location.ToString()
    End Function

    ''' <summary>Dựng bản in từ cùng mặt bằng và ghi chú của Designer. Cỡ chữ theo khung, hình học và hệ số đo DIM theo tỷ lệ mặt cắt.</summary>
    Friend Shared Function Draw_Joined_Layer(source As cSTR_RCB_JoinPreview, rendered As cSTR_RCB_RenderResult, beamName As String,
                                             sectionScale As Integer, frameScale As Integer) As KCS_DrawingObjectData
        Dim preview = kcs_common.clsFunc_JSON.JSON_Make_Copy(source)
        'Giữ đủ thanh của lớp đang xét trên bản sao để dựng cả thép và ghi chú.
        'Draw_Preview giữ thanh chưa nối riêng từng bên và vẽ thanh đã nối liền qua gối.
        Dim factor = clsFunc_RBS.Get_Section_Scale_Factor(sectionScale)
        preview.LeftFace *= factor
        preview.RightFace *= factor
        preview.MinimumX *= factor
        preview.MaximumX *= factor
        preview.LeftCenter *= factor
        preview.RightCenter *= factor
        preview.LeftWidth *= factor
        preview.RightWidth *= factor
        For Each bar In preview.Bars
            For Each point In bar.Points
                point.X *= factor
                point.Y *= factor
            Next
        Next
        Prepare_Plan_Annotations(preview, rendered.RenderedModel, rendered.RenderedBars, frameScale, factor)
        Dim drawing = Draw_Preview(preview, Array.Empty(Of Integer)())
        For Each item In drawing
            If TypeOf item Is cSTR_DrawingPolyline AndAlso item.layer = ENUM_DrawingObjectLayer.byName Then item.layer = ENUM_DrawingObjectLayer.BORDER
            item.is_NotForCAD = False
            item.is_ForSelectObject = False
            item.indentify_data = Nothing
        Next
        Dim bounds = clsRCB_SplitPresentation.Get_Bounds(drawing)
        Dim side = "dưới"
        If preview.Layer = ENUM_Beam_Bar_Layer.TOP Then side = "trên"
        Dim name = preview.Location.ToString().Replace("_BAR", String.Empty)
        Dim title = $"%%uGối {preview.SupportIndex + 1} (Nối {name} {side})"
        Dim textHeight = Get_TextHeight_MID(frameScale)
        Dim axisX = rendered.RenderedModel.Return_Position_by_Point(preview.SupportIndex) * factor
        Dim anchor As New cSTR_Point(axisX, CDec(bounds.Top) - 2D * textHeight)
        Dim caption = drawing.Add_Text(anchor, title, textHeight, 0, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.TEXT_TMCS)
        caption.text_style_cad = "KCS_BIGTEXT"
        caption.is_ForSelectObject = False
        Return drawing
    End Function
End Class
