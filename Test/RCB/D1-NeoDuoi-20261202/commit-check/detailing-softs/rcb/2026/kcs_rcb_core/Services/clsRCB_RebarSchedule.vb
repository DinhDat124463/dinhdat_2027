Imports System.Globalization
Imports Newtonsoft.Json
Imports kcs_common.KCS_CTK_FileService
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Thu thống kê theo số hiệu cuối của RCB và chuyển bảng CTK cũ thành primitive DrawingVisual; không ghi tệp hoặc thay dữ liệu nguồn.</summary>
Partial Public NotInheritable Class clsRCB_RebarSchedule
    ''' <summary>Trả chiều dài một thanh theo cột L, tính bằng mm và gồm phần nối chồng theo cấu hình CTK.</summary>
    Friend Shared Function Get_Schedule_Length(row As cSTR_CTK_Info) As Decimal
        Const stockLength As Decimal = 11700D
        Dim length As Decimal = row.Get_SicmaL()
        If length <= stockLength OrElse row.Fi < 10 Then Return length

        Dim overlap As Decimal = SYS_KCS_CONFIG_Detail_ChieuDaiNoiChong * row.Fi
        If overlap >= stockLength Then Throw New InvalidOperationException("Chiều dài nối chồng phải nhỏ hơn cây thép 11700 mm.")
        Dim jointCount As Decimal = Math.Floor((length - overlap - 1D) / (stockLength - overlap))
        Return length + overlap * jointCount
    End Function

    ''' <summary>Thu dòng CTK của dầm RCB hoặc RBS theo cấu hình dự án, dùng số hiệu từ cùng lượt dựng nguồn và không dựng bảng.</summary>
    Public Shared Function Try_Collect_Beam(beam As cSTR_Beam, settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile,
                                            commonConfig As String, ByRef rows As List(Of cSTR_CTK_Info), msg_error As List(Of String),
                                            Optional prepared As cSTR_RCB_RenderResult = Nothing) As Boolean
        msg_error.Clear()
        rows = Nothing
        SyncLock clsFunc_RCB.Render_Lock
            Try
                Using context As New clsRCB_RenderContext(settings, notes, commonConfig)
                    Dim rendered = prepared
                    If rendered Is Nothing Then
                        clsRCB_SavedDrawing.Try_Read(beam, settings, notes, rendered)
                        If rendered Is Nothing AndAlso Not Try_Render_Floor_Ex_Render_Beam(beam, notes, rendered, msg_error) Then Return False
                    End If
                    Return Try_Collect(rendered, settings, rows, msg_error)
                End Using
            Catch ex As Exception
                msg_error.Add("Không lập được dữ liệu CTK: " & ex.Message)
                Return False
            End Try
        End SyncLock
    End Function

    ''' <summary>Thu các dòng CTK của một dầm đã render; SL là số thanh trong một cấu kiện, kích thước theo mm.</summary>
    Public Shared Function Try_Collect(rendered As cSTR_RCB_RenderResult, settings As cSTR_Config_Settings, ByRef rows As List(Of cSTR_CTK_Info), msg_error As List(Of String)) As Boolean
        Dim paths As New Dictionary(Of cSTR_CTK_Info, List(Of cSTR_Point))()
        SyncLock clsFunc_RCB.Render_Lock
            Return Try_Collect_Ex_Rows(rendered, settings, rows, paths, msg_error)
        End SyncLock
    End Function

    ''' <summary>Thu hình thanh và dữ liệu từ cùng lượt render; chỉ công bố kết quả sau khi thu đủ mọi nhóm thép.</summary>
    Private Shared Function Try_Collect_Ex_Rows(rendered As cSTR_RCB_RenderResult, settings As cSTR_Config_Settings, ByRef rows As List(Of cSTR_CTK_Info), paths As Dictionary(Of cSTR_CTK_Info, List(Of cSTR_Point)), msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        rows = Nothing
        paths.Clear()
        If rendered IsNot Nothing AndAlso rendered.RBSSchedule IsNot Nothing AndAlso settings IsNot Nothing Then
            Try
                Dim candidate As New List(Of cSTR_CTK_Info)()
                For Each source In rendered.RBSSchedule
                    Dim row = JsonConvert.DeserializeObject(Of cSTR_CTK_Info)(JsonConvert.SerializeObject(source))
                    Try_Collect_Ex_Add(candidate, paths, row, Nothing)
                Next
                If candidate.Count = 0 Then Throw New InvalidOperationException("Mặt cắt chưa có dữ liệu thống kê.")
                rows = candidate.OrderBy(Function(row) Integer.Parse(row.label, CultureInfo.InvariantCulture)).ToList()
                Return True
            Catch ex As Exception
                paths.Clear()
                msg_error.Add("Không thu được thống kê RBS: " & ex.Message)
                Return False
            End Try
        End If
        If rendered Is Nothing OrElse rendered.RenderedModel Is Nothing OrElse settings Is Nothing Then
            msg_error.Add("Chưa có dữ liệu và số hiệu từ lượt dựng dầm để thống kê.")
            Return False
        End If
        Dim model = rendered.RenderedModel
        Dim plan = If(model.RenderMarks, rendered.RenderMarks)
        If plan Is Nothing Then
            msg_error.Add("Chưa có dữ liệu và số hiệu từ lượt dựng dầm để thống kê.")
            Return False
        End If
        Dim previousSettings = SYS_Config_Settings
        Dim previousModel = SYS_ConfigBeam
        Dim previousObjectId = id_object
        Try
            SYS_Config_Settings = JsonConvert.DeserializeObject(Of cSTR_Config_Settings)(JsonConvert.SerializeObject(settings))
            SYS_Config_Settings.Normalize()
            SYS_ConfigBeam = rendered.RenderedModel
            Dim candidate As New List(Of cSTR_CTK_Info)()
            If plan.SimpleBeamTypeId > 0 Then
                For Each source In plan.SimpleBeamSchedule
                    Dim row = JsonConvert.DeserializeObject(Of cSTR_CTK_Info)(JsonConvert.SerializeObject(source))
                    Dim piece = rendered.RenderedBars.SelectMany(Function(bar) bar.Segment_List).FirstOrDefault(Function(item) item.Mark = row.label)
                    Dim points As List(Of cSTR_Point) = Nothing
                    If piece IsNot Nothing Then points = piece.RenderPoints.ToList()
                    Try_Collect_Ex_Add(candidate, paths, row, points)
                Next
            Else
                For Each bar In rendered.RenderedBars
                    Dim source = model.Design.First(Function(item) item.id = bar.bar_id)
                    For index As Integer = 0 To bar.Segment_List.Count - 1
                        If source.HiddenPieces IsNot Nothing AndAlso source.HiddenPieces.Contains(index) Then Continue For
                        Dim piece = bar.Segment_List(index)
                        Dim points = CTK.clsCTK_Shape.Get_Piece_Points(piece)
                        Dim row = CTK.clsCTK_Shape.Get_Piece_Shape(piece)
                        Try_Collect_Ex_Add(candidate, paths, row, points)
                    Next
                Next
                Dim renderModel = clsRCB_Project.Clone_Model(model)
                renderModel = clsRCB_EditService.Create_Render_Model(renderModel)
                renderModel.RenderMarks = plan
                For spanIndex As Integer = 0 To renderModel.List_Beam.Count - 1
                    For Each zone In renderModel.List_Beam(spanIndex).StirrupZones
                        Dim zoneKey = spanIndex.ToString(CultureInfo.InvariantCulture) & ":" & zone.id.ToString(CultureInfo.InvariantCulture)
                        If Not plan.StirrupMarks.TryGetValue(zoneKey, zone.Info.SH) Then Throw New InvalidOperationException("Thiếu số hiệu vùng đai " & zoneKey & ".")
                    Next
                Next
                Dim longitudinal As List(Of cSTR_RCB_Rebar3D) = Nothing
                Dim stirrups As List(Of cSTR_RCB_Rebar3D) = Nothing
                If Not clsRCB_Rebar3D.Try_Build(renderModel, rendered.RenderedBars, rendered.BeamRegions, longitudinal, msg_error) Then Return False
                If Not clsRCB_Rebar3D.Try_Build_Stirrups_From_Steel(renderModel, rendered.RenderedBars, rendered.BeamRegions, longitudinal, stirrups, msg_error) Then Return False
                For Each stirrup In stirrups
                    Dim identity = stirrup.StirrupIdentity.Split("_"c)
                    Dim spanIndex = Integer.Parse(identity(3), CultureInfo.InvariantCulture)
                    Dim zoneId = Integer.Parse(identity(5), CultureInfo.InvariantCulture)
                    Dim zone = renderModel.List_Beam(spanIndex).StirrupZones.First(Function(item) item.id = zoneId)
                    Dim zoneKey = spanIndex.ToString(CultureInfo.InvariantCulture) & ":" & zoneId.ToString(CultureInfo.InvariantCulture)
                    Dim row As New cSTR_CTK_Info With {.label = plan.StirrupMarks(zoneKey), .Fi = stirrup.Info.Fi, .SL = 1}
                    row.L1 = CInt(Math.Round(stirrup.Points.Max(Function(point) point.Y) - stirrup.Points.Min(Function(point) point.Y) + row.Fi))
                    row.L2 = CInt(Math.Round(stirrup.Points.Max(Function(point) point.Z) - stirrup.Points.Min(Function(point) point.Z)))
                    Select Case zone.Type
                        Case ENUM_RCB_Stirrup_Type.Hook
                            row.Type_ID = 3
                            row.L1 = 0
                        Case ENUM_RCB_Stirrup_Type.CShape
                            row.Type_ID = 12
                        Case Else
                            row.Type_ID = 13
                    End Select
                    row.M = row.Cal_M()
                    Try_Collect_Ex_Add(candidate, paths, row, Nothing)
                Next
                For Each group In plan.HangerBars
                    Dim row = JsonConvert.DeserializeObject(Of cSTR_CTK_Info)(JsonConvert.SerializeObject(group.Schedule))
                    Try_Collect_Ex_Add(candidate, paths, row, Nothing)
                Next
                For Each middle In plan.MiddleBars
                    Dim row As New cSTR_CTK_Info With {.label = middle.Mark, .Type_ID = 1, .Fi = settings.Typical_Mid_Fi, .SL = 2, .L2 = CInt(Math.Round(middle.EndX - middle.StartX))}
                    Try_Collect_Ex_Add(candidate, paths, row, Nothing)
                Next
                For Each group In plan.MiddleStirrups
                    Dim row = JsonConvert.DeserializeObject(Of cSTR_CTK_Info)(JsonConvert.SerializeObject(group.Schedule))
                    Try_Collect_Ex_Add(candidate, paths, row, Nothing)
                Next
                Try_Collect_Ex_Conke(rendered, settings, candidate, paths)
            End If
            ' Chỉ đổi đường minh họa sau khi đã gộp theo hình học thật; dòng CTK giữ chiều dài và khối lượng thực.
            Dim joinedPieces = rendered.RenderedBars.SelectMany(Function(bar) bar.Segment_List)
            Dim activeJoins = joinedPieces.Where(Function(piece) piece.JoinId > 0 AndAlso piece.Info IsNot Nothing AndAlso piece.Info.N > 0)
            Dim joinedByMark = activeJoins.GroupBy(Function(piece) piece.Mark).ToDictionary(Function(group) group.Key, Function(group) group.First(), StringComparer.Ordinal)
            For Each row In candidate
                Dim piece As cSTR_Beam_Bar_Rendered_Segment = Nothing
                If joinedByMark.TryGetValue(row.label, piece) Then
                    paths(row) = CTK.clsCTK_Shape.Get_Shape_Points(piece.RenderPoints)
                End If
            Next
            If candidate.Count = 0 Then Throw New InvalidOperationException("Dầm chưa có thanh thép để thống kê.")
            Dim byNumber = candidate.OrderBy(Function(row) Decimal.Parse(New String(row.label.TakeWhile(Function(character) Char.IsDigit(character)).ToArray()), CultureInfo.InvariantCulture))
            rows = byNumber.ThenBy(Function(row) row.label.Length).ThenBy(Function(row) row.label, StringComparer.Ordinal).ToList()
            Return True
        Catch ex As Exception
            paths.Clear()
            msg_error.Add("Không thu được thống kê cốt thép: " & ex.Message)
            Return False
        Finally
            SYS_Config_Settings = previousSettings
            SYS_ConfigBeam = previousModel
            id_object = previousObjectId
        End Try
    End Function

    ''' <summary>Nhận dạng từ góc uốn, hướng gập và ánh xạ kích thước của mẫu TK; giữ nguyên hình tự do nếu không có mẫu tương thích.</summary>
    Private Shared Function Try_Collect_Ex_From_Path(mark As String, diameter As Integer, quantity As Integer, points As List(Of cSTR_Point)) As cSTR_CTK_Info
        Dim row = CTK.clsCTK_Shape.Get_Shape(points)
        row.label = mark
        row.Fi = diameter
        row.SL = quantity
        Return row
    End Function

    ''' <summary>Gộp mảnh theo số hiệu/đường kính và hình học thực kể cả khi xoay; các nhóm CTK không có đường thực vẫn phải khớp Type/toàn bộ tag, không trộn biến thể đai.</summary>
    Private Shared Sub Try_Collect_Ex_Add(rows As List(Of cSTR_CTK_Info), paths As Dictionary(Of cSTR_CTK_Info, List(Of cSTR_Point)), row As cSTR_CTK_Info, points As List(Of cSTR_Point))
        If row.SL = 0 Then Return
        If String.IsNullOrWhiteSpace(row.label) OrElse row.SL < 0 OrElse row.Fi <= 0 OrElse row.Get_SicmaL() <= 0 Then Throw New InvalidOperationException("Dòng thống kê thiếu số hiệu, đường kính, số lượng hoặc chiều dài hợp lệ.")
        row.DataType = ENUM_ThongKe_DataType.Thong_Ke
        Dim matchingMarks = rows.Where(Function(item) item.label = row.label AndAlso item.Fi = row.Fi).ToList()
        Dim dimensions As Integer() = {row.L1, row.L2, row.L3, row.L4, row.L5, row.L6, row.L7, row.M, row.R, row.D, row.H}
        Dim existing As cSTR_CTK_Info = Nothing
        For Each item In matchingMarks
            If points IsNot Nothing AndAlso paths(item) IsNot Nothing Then
                Dim shapeKey = CTK.clsCTK_Shape.Get_Shape_Key(points)
                Dim existingShapeKey = CTK.clsCTK_Shape.Get_Shape_Key(paths(item))
                If shapeKey <> existingShapeKey Then Continue For
                If item.Type_ID = 0 AndAlso row.Type_ID > 0 Then
                    item.Set_from_Value(row.Type_ID, row.Fi, item.SL, row.L1, row.L2, row.L3, row.L4, row.L5, row.L6, row.L7, row.M, row.D, row.R, row.H)
                    paths(item) = points
                End If
                existing = item
                Exit For
            End If
            If row.Type_ID <> item.Type_ID Then Continue For
            Dim candidateDimensions As Integer() = {item.L1, item.L2, item.L3, item.L4, item.L5, item.L6, item.L7, item.M, item.R, item.D, item.H}
            If dimensions.SequenceEqual(candidateDimensions) Then
                existing = item
                Exit For
            End If
            If row.Type_ID = 8 AndAlso row.L1 = item.L3 AndAlso row.L2 = item.L2 AndAlso row.L3 = item.L1 Then
                existing = item
                Exit For
            End If
        Next
        If existing IsNot Nothing Then
            existing.SL += row.SL
            Return
        End If
        row.id = rows.Count + 1
        rows.Add(row)
        paths(row) = points
    End Sub

    ''' <summary>Thu con kê trên phần K có trên hai thanh; dùng bước cấu tạo hiện có, gộp các khoảng giao nhau của cùng lớp để tránh đếm vùng nối chồng hai lần.</summary>
    Private Shared Sub Try_Collect_Ex_Conke(rendered As cSTR_RCB_RenderResult, settings As cSTR_Config_Settings, rows As List(Of cSTR_CTK_Info), paths As Dictionary(Of cSTR_CTK_Info, List(Of cSTR_Point)))
        Dim model = rendered.RenderedModel
        Dim info = settings.Typical_Hungbar_Info_Cotthep
        Dim shape As Integer = 1
        If settings.Typical_Hungbar_Rebar = ENUM_Typical_Hungbar_Rebar.Daimoc Then
            info = settings.Typical_Hungbar_Info_Daimoc
            shape = 3
        End If
        If info Is Nothing OrElse info.A <= 0 Then Throw New InvalidOperationException("Bước con kê phải lớn hơn 0.")
        For spanIndex As Integer = 0 To model.List_Beam.Count - 1
            Dim span = model.List_Beam(spanIndex)
            Dim mark = clsRCB_RebarMarks.Get_Conke_Mark(model.RenderMarks, span.Section.B)
            If String.IsNullOrEmpty(mark) Then Continue For
            Dim region = rendered.BeamRegions(spanIndex)
            For Each layer In New ENUM_Beam_Bar_Layer() {ENUM_Beam_Bar_Layer.BOTTOM, ENUM_Beam_Bar_Layer.TOP}
                Dim intervals As New List(Of cSTR_Line)()
                For Each bar In rendered.RenderedBars
                    Dim source = model.Design.First(Function(item) item.id = bar.bar_id)
                    If source.Layer_ID <> layer OrElse source.Loc_ID <> ENUM_Beam_Bar_Loc.K_BAR Then Continue For
                    For index As Integer = 0 To bar.Segment_List.Count - 1
                        If source.HiddenPieces IsNot Nothing AndAlso source.HiddenPieces.Contains(index) Then Continue For
                        If clsRCB_BarSelection.Get_Piece_Bar(source, index).Info.N <= 2 Then Continue For
                        Dim piece = bar.Segment_List(index)
                        Dim points = If(piece.FabricationPoints, piece.RenderPoints)
                        Dim left = Math.Max(region.Min(Function(point) point.X), points.Min(Function(point) point.X))
                        Dim right = Math.Min(region.Max(Function(point) point.X), points.Max(Function(point) point.X))
                        If right > left Then intervals.Add(New cSTR_Line With {.X1 = left, .X2 = right})
                    Next
                Next
                Dim endX As Decimal = Decimal.MinValue
                Dim occupiedLength As Decimal = 0D
                For Each interval In intervals.OrderBy(Function(item) item.X1)
                    occupiedLength += Math.Max(0D, interval.X2 - Math.Max(interval.X1, endX))
                    endX = Math.Max(endX, interval.X2)
                Next
                If occupiedLength <= 0D Then Continue For
                Dim row As New cSTR_CTK_Info With {.label = mark, .Type_ID = shape, .Fi = info.Fi, .L2 = CInt(span.Section.B - 2D * A_BV), .SL = CInt(Math.Round(occupiedLength / info.A)) + 1}
                If shape = 3 Then row.M = row.Cal_M()
                Try_Collect_Ex_Add(rows, paths, row, Nothing)
            Next
        Next
    End Sub

    ''' <summary>Dựng bảng CTK của một cấu kiện tại góc trái trên chỉ định; đủ cột số hiệu/hình dạng/đường kính/chiều dài/SL/tổng dài/khối lượng và tổng hợp theo cấu hình KCS.</summary>
    Public Shared Function Try_Render(rendered As cSTR_RCB_RenderResult, name As String, quantity As Integer, settings As cSTR_Config_Settings, insertPoint As cSTR_Point, ByRef result As KCS_DrawingObjectData, msg_error As List(Of String)) As Boolean
        SyncLock clsFunc_RCB.Render_Lock
            Dim nextTop As Decimal
            Return Try_Render_Ex_Table(rendered, name, quantity, settings, insertPoint, result, msg_error, nextTop, True)
        End SyncLock
    End Function

    ''' <summary>Gộp các dầm theo thứ tự tầng thành bảng CTK có một header, báo tiến trình dựng/thu thống kê từng dầm nếu được yêu cầu; không sửa dữ liệu hoặc bản vẽ chính.</summary>
    Public Shared Function Try_Render_Floor(floor As cSTR_Floor, settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, ByRef result As KCS_DrawingObjectData, msg_error As List(Of String), Optional progressCallback As Action(Of String, Integer, Integer) = Nothing) As Boolean
        result = Nothing
        msg_error.Clear()
        If floor Is Nothing OrElse settings Is Nothing OrElse notes Is Nothing Then
            msg_error.Add("Chưa có tầng, thiết lập hoặc mẫu ghi chú để dựng thống kê.")
            Return False
        End If
        SyncLock clsFunc_RCB.Render_Lock
            Try
                Using context As New clsRCB_RenderContext(settings, notes)
                    Dim candidate As New KCS_DrawingObjectData()
                    Dim nextTop As Decimal = 0D
                    Dim completedBeams As Integer = 0
                    For Each beam In floor.Beams
                        If beam Is Nothing OrElse (beam.Model Is Nothing AndAlso beam.RBSInput Is Nothing) Then
                            msg_error.Add("Chưa có dữ liệu dầm để thống kê.")
                            Return False
                        End If
                        If progressCallback IsNot Nothing Then progressCallback("Đang dựng dữ liệu thống kê dầm " & beam.Name & "...", completedBeams, floor.Beams.Count)
                        Dim rendered As cSTR_RCB_RenderResult = Nothing
                        If Not Try_Render_Floor_Ex_Render_Beam(beam, notes, rendered, msg_error) Then Return False
                        If progressCallback IsNot Nothing Then progressCallback("Đang lập bảng thống kê dầm " & beam.Name & "...", completedBeams, floor.Beams.Count)
                        Dim group As KCS_DrawingObjectData = Nothing
                        Dim groupErrors As New List(Of String)()
                        Dim includeHeader = candidate.Count = 0
                        If Not Try_Render_Ex_Table(rendered, beam.Name, beam.Quantity, settings, New cSTR_Point(0, nextTop), group, groupErrors, nextTop, includeHeader) Then
                            msg_error.Add("Dầm " & beam.Name & ": " & String.Join(Environment.NewLine, groupErrors))
                            Return False
                        End If
                        clsRCB_DrawingXData.Set_Beam_Owner(group, beam.id, beam.Name, floor.id)
                        candidate.AddRange(group)
                        completedBeams += 1
                        If progressCallback IsNot Nothing Then progressCallback("Đã lập thống kê dầm " & beam.Name, completedBeams, floor.Beams.Count)
                    Next
                    result = candidate
                    Return True
                End Using
            Catch ex As Exception
                msg_error.Add("Không dựng được bảng thống kê: " & ex.Message)
                Return False
            End Try
        End SyncLock
    End Function

    ''' <summary>Dựng bảng bằng lõi CTK, tái dùng dòng/đường thanh đã thu; bản xem Main bỏ tiêu đề/cột cấu kiện, các caller xuất giữ bố cục đầy đủ mặc định.</summary>
    Private Shared Function Try_Render_Ex_Table(rendered As cSTR_RCB_RenderResult, name As String, quantity As Integer, settings As cSTR_Config_Settings, insertPoint As cSTR_Point, ByRef result As KCS_DrawingObjectData, msg_error As List(Of String), ByRef nextTop As Decimal, includeHeader As Boolean, Optional preparedRows As List(Of cSTR_CTK_Info) = Nothing, Optional preparedPaths As Dictionary(Of cSTR_CTK_Info, List(Of cSTR_Point)) = Nothing, Optional itemProgress As Action(Of String, String, String) = Nothing, Optional mainPreview As Boolean = False) As Boolean
        result = Nothing
        msg_error.Clear()
        If settings Is Nothing OrElse settings.DrawScale <= 0 OrElse insertPoint Is Nothing OrElse quantity <= 0 Then
            msg_error.Add("Thiết lập, điểm chèn hoặc số lượng cấu kiện thống kê không hợp lệ.")
            Return False
        End If
        Dim rows As List(Of cSTR_CTK_Info) = preparedRows
        Dim paths As Dictionary(Of cSTR_CTK_Info, List(Of cSTR_Point)) = preparedPaths
        If rows Is Nothing Then
            paths = New Dictionary(Of cSTR_CTK_Info, List(Of cSTR_Point))()
            If Not Try_Collect_Ex_Rows(rendered, settings, rows, paths, msg_error) Then Return False
        End If
        Try
            Dim drawing As New KCS_DrawingObjectData()
            Dim scale As Decimal = settings.DrawScale
            Dim columns As Decimal() = {0, 15, 25, 85.5D, 98, 120, 132.5D, 145, 167, 189}
            Dim top As Decimal = insertPoint.Y
            Dim x As Decimal = insertPoint.X
            Dim bodyTop As Decimal = top
            Dim columnTop As Decimal = top
            Dim firstColumn As Integer = 0
            If mainPreview Then firstColumn = 1
            Dim left As Decimal = x + columns(firstColumn) * scale
            If includeHeader Then
                Dim headingY As Decimal = top - 25D * scale
                If mainPreview Then
                    headingY = top - 10D * scale
                    bodyTop = top - 20D * scale
                    columnTop = top
                Else
                    Try_Render_Ex_Text(drawing, x + 94.5D * scale, top - 7D * scale, "BẢNG THỐNG KÊ CỐT THÉP", 3.5D * scale)
                    drawing.Add_Line(x, top, x + 189D * scale, top, ENUM_DrawingObjectLayer.THONGKE)
                    drawing.Add_Line(x, top, x, top - 15D * scale, ENUM_DrawingObjectLayer.THONGKE)
                    drawing.Add_Line(x + 189D * scale, top, x + 189D * scale, top - 15D * scale, ENUM_DrawingObjectLayer.THONGKE)
                    bodyTop = top - 35D * scale
                    columnTop = top - 15D * scale
                End If
                Dim headings As String() = {"Cấu kiện", "Số hiệu", "Hình dạng, kích thước (mm)", "Φ", "Dài (mm)", "SL/CK", "Tổng SL", "Tổng dài (m)", "KL (kg)"}
                For index As Integer = firstColumn To headings.Length - 1
                    Try_Render_Ex_Text(drawing, x + (columns(index) + columns(index + 1)) / 2D * scale, headingY, headings(index), 2D * scale)
                Next
                drawing.Add_Line(left, columnTop, x + 189D * scale, columnTop, ENUM_DrawingObjectLayer.THONGKE)
                drawing.Add_Line(left, bodyTop, x + 189D * scale, bodyTop, ENUM_DrawingObjectLayer.THONGKE)
            End If
            Dim rowTop As Decimal = bodyTop
            Dim masses As New SortedDictionary(Of Integer, Decimal)()
            Dim rowIndex As Integer = 0
            For Each row In rows
                If itemProgress IsNot Nothing Then
                    Dim previousLabel As String = String.Empty
                    Dim nextLabel As String = String.Empty
                    If rowIndex > 0 Then previousLabel = rows(rowIndex - 1).label
                    If rowIndex + 1 < rows.Count Then nextLabel = rows(rowIndex + 1).label
                    itemProgress(previousLabel, row.label, nextLabel)
                End If
                rowIndex += 1
                Dim height As Decimal = CTK.clsCTK_Render.Get_Row_Height(row.Type_ID) * scale
                If row.Type_ID = 0 AndAlso paths(row) IsNot Nothing AndAlso paths(row).Count > 4 Then height = 18D * scale
                Dim y As Decimal = rowTop - height / 2D
                Dim length = Get_Schedule_Length(row)
                Dim totalQuantity As Long = CLng(row.SL) * quantity
                Dim totalLength As Decimal = length * totalQuantity / 1000D
                Dim mass As Decimal = row.Fi * row.Fi * 0.006165376D * totalLength
                If Not masses.ContainsKey(row.Fi) Then masses(row.Fi) = 0D
                masses(row.Fi) += mass
                Dim values As String() = {row.label, row.Fi.ToString(), length.ToString("0"), row.SL.ToString(), totalQuantity.ToString(), Math.Round(totalLength, SYS_KCS_CONFIG_THONGKE_Lamtron_TK).ToString(), Math.Round(mass, SYS_KCS_CONFIG_THONGKE_Lamtron_TK).ToString()}
                Dim valueColumns As Integer() = {1, 3, 4, 5, 6, 7, 8}
                For index As Integer = 0 To values.Length - 1
                    Dim columnIndex = valueColumns(index)
                    Dim text = Try_Render_Ex_Text(drawing, x + (columns(columnIndex) + columns(columnIndex + 1)) / 2D * scale, y, values(index), 2.2D * scale)
                    text.xdata = "RCB_SCHEDULE_" & row.label & "_" & columnIndex.ToString()
                Next
                Dim shapeOrigin As New cSTR_Point(x + 15D * scale, rowTop - height)
                Try_Render_Ex_Shape(drawing, row, paths(row), shapeOrigin, height, scale)
                rowTop -= height
                drawing.Add_Line(x + 15D * scale, rowTop, x + 189D * scale, rowTop, ENUM_DrawingObjectLayer.THONGKE)
            Next
            For index As Integer = firstColumn To columns.Length - 1
                drawing.Add_Line(x + columns(index) * scale, columnTop, x + columns(index) * scale, rowTop, ENUM_DrawingObjectLayer.THONGKE)
            Next
            If SYS_KCS_CONFIG_THONGKE_TongHopTungCauKien Then
                Dim summary As String
                If SYS_KCS_CONFIG_THONGKE_TongHopCotThep_Type = SYS_ID_KCS_CONFIG_TongHopCotThep_01_TheoNhomDuongKinh Then
                    Dim small = masses.Where(Function(item) item.Key <= 10).Sum(Function(item) item.Value)
                    Dim medium = masses.Where(Function(item) item.Key > 10 AndAlso item.Key <= 18).Sum(Function(item) item.Value)
                    Dim large = masses.Where(Function(item) item.Key > 18).Sum(Function(item) item.Value)
                    summary = "Φ≤10: " & Math.Round(small, SYS_KCS_CONFIG_THONGKE_Lamtron_THT).ToString() & "    10<Φ≤18: " & Math.Round(medium, SYS_KCS_CONFIG_THONGKE_Lamtron_THT).ToString() & "    Φ>18: " & Math.Round(large, SYS_KCS_CONFIG_THONGKE_Lamtron_THT).ToString()
                Else
                    Dim parts = masses.Select(Function(item) "Φ" & item.Key.ToString() & ": " & Math.Round(item.Value, SYS_KCS_CONFIG_THONGKE_Lamtron_THT).ToString()).ToList()
                    summary = String.Join("    ", parts)
                End If
                Dim summaryText = Try_Render_Ex_Text(drawing, x + 17D * scale, rowTop - 4.5D * scale, "Tổng hợp (kg): " & summary, 2.2D * scale)
                summaryText.hAlign = ENUM_TextHAlign.Left
                drawing.Add_Line(x + 15D * scale, rowTop, x + 15D * scale, rowTop - 9D * scale, ENUM_DrawingObjectLayer.THONGKE)
                drawing.Add_Line(x + 189D * scale, rowTop, x + 189D * scale, rowTop - 9D * scale, ENUM_DrawingObjectLayer.THONGKE)
                rowTop -= 9D * scale
            End If
            If Not mainPreview Then
                Dim nameText = Try_Render_Ex_Text(drawing, x + 6D * scale, (bodyTop + rowTop) / 2D, name, 3D * scale)
                nameText.rotate = Math.PI / 2D
                Dim quantityText = Try_Render_Ex_Text(drawing, x + 11D * scale, nameText.insertPoint.Y, "(SL: " & quantity.ToString() & ")", 2.5D * scale)
                quantityText.rotate = Math.PI / 2D
                drawing.Add_Line(x, bodyTop, x, rowTop, ENUM_DrawingObjectLayer.THONGKE)
            End If
            drawing.Add_Line(left, rowTop, x + 189D * scale, rowTop, ENUM_DrawingObjectLayer.THONGKE)
            For Each item In drawing
                item.is_ForSelectObject = False
                If String.IsNullOrEmpty(item.xdata) Then item.xdata = "RCB_SCHEDULE"
            Next
            result = drawing
            nextTop = rowTop
            Return True
        Catch ex As Exception
            msg_error.Add("Không dựng được bảng thống kê: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Thêm chữ CTK căn giữa bằng primitive chung; hệ số bề rộng giữ bảng gọn như block cũ.</summary>
    Private Shared Function Try_Render_Ex_Text(drawing As KCS_DrawingObjectData, x As Decimal, y As Decimal, value As String, height As Decimal) As cSTR_DrawingText
        Dim text As cSTR_DrawingText = drawing.Add_Text(New cSTR_Point(x, y), value, CDbl(height), 0, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.THONGKE)
        text.width_factor = 0.7D
        Return text
    End Function

    ''' <summary>Dùng hình và điểm căn kích thước từ block CTK nhúng; chỉ hình tự do Type 0 dùng đường mảnh thật vì block nguồn rỗng.</summary>
    Private Shared Sub Try_Render_Ex_Shape(drawing As KCS_DrawingObjectData, row As cSTR_CTK_Info, source As List(Of cSTR_Point), insertPoint As cSTR_Point, height As Decimal, scale As Decimal)
        ' Mẫu minh họa có thể thẳng hơn hình gia công Join; tuyệt đối không sửa dòng thống kê nguồn.
        Dim displayRow As cSTR_CTK_Info = row
        If row.Type_ID = 0 AndAlso source IsNot Nothing AndAlso source.Count >= 2 Then
            Dim projectedShape = CTK.clsCTK_Shape.Get_Shape(source)
            If projectedShape.Type_ID > 0 Then
                projectedShape.label = row.label
                projectedShape.Fi = row.Fi
                projectedShape.SL = row.SL
                displayRow = projectedShape
            End If
        End If
        If displayRow.Type_ID = 0 AndAlso source IsNot Nothing Then
            ' TK_1 là ô hình tự do rỗng; chỉ trường hợp này tiếp tục dùng đường mảnh vật lý.
            Dim minX = source.Min(Function(point) point.X)
            Dim minY = source.Min(Function(point) point.Y)
            Dim spanX = Math.Max(1D, source.Max(Function(point) point.X) - minX)
            Dim spanY = Math.Max(1D, source.Max(Function(point) point.Y) - minY)
            Dim availableWidth = 50D * scale
            Dim availableHeight = height - 6D * scale
            Dim shapeScale = Math.Min(availableWidth / spanX, availableHeight / spanY)
            Dim offsetX = insertPoint.X + 15D * scale + (availableWidth - spanX * shapeScale) / 2D
            Dim offsetY = insertPoint.Y + 2D * scale + (availableHeight - spanY * shapeScale) / 2D
            Dim points As New List(Of cSTR_Point)()
            For Each point In source
                points.Add(New cSTR_Point(offsetX + (point.X - minX) * shapeScale, offsetY + (point.Y - minY) * shapeScale))
            Next
            For index As Integer = 1 To points.Count - 1
                Dim line As cSTR_DrawingLine = drawing.Add_Line(points(index - 1), points(index), ENUM_DrawingObjectLayer.THONGKE)
                line.stroke_color = ENUM_Color.byInput
                line.stroke_color_byInput = System.Windows.Media.Colors.Cyan
                line.color_index_cad = 4
                line.layer_cad = "KCS_STEEL"
                line.xdata = "RCB_CTK_FREE"
            Next
            Dim dimensions As New List(Of String)()
            For index As Integer = 1 To source.Count - 1
                dimensions.Add(CInt(Math.Round(kcs_common.clsFunc_Math.Return_Khoang_Cach(source(index - 1), source(index)))).ToString())
            Next
            Dim dimensionsText = Try_Render_Ex_Text(drawing, insertPoint.X + 40.25D * scale, insertPoint.Y + height - 1.6D * scale, String.Join(" × ", dimensions), 1.8D * scale)
            dimensionsText.stroke_color = ENUM_Color.Yellow
            dimensionsText.color_index_cad = 2
            dimensionsText.layer_cad = "KCS_THONGKE"
            dimensionsText.xdata = "RCB_CTK_FREE_DIMENSIONS"
            Return
        End If
        Dim shape As KCS_DrawingObjectData = Nothing
        Dim msg_error As New List(Of String)()
        If Not CTK.clsCTK_Render.Try_Render(displayRow, insertPoint, scale, shape, msg_error) Then Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        drawing.AddRange(shape)
    End Sub

    ''' <summary>Ghép bảng vào bên trái bản vẽ đầy đủ, cách hình dầm 10 mm nhân tỷ lệ; không dùng trong nguồn chia hình dọc.</summary>
    Friend Shared Sub Append_To_Sheet(drawing As KCS_DrawingObjectData, model As cSTR_RCB_INFO, name As String, quantity As Integer, bars As List(Of cSTR_Beam_Bar_Rendered_Info), regions As List(Of List(Of cSTR_Point)))
        Dim source As New cSTR_RCB_RenderResult With {.RenderedModel = model, .RenderedBars = bars, .BeamRegions = regions}
        Append_To_Sheet(drawing, source, name, quantity, SYS_Config_Settings)
    End Sub

    ''' <summary>Ghép CTK RCB hoặc RBS vào bên trái bounds render thật, giữ khe 10 mm theo tỷ lệ; mọi backend dùng cùng bảng.</summary>
    Friend Shared Sub Append_To_Sheet(drawing As KCS_DrawingObjectData, source As cSTR_RCB_RenderResult, name As String, quantity As Integer, settings As cSTR_Config_Settings)
        Dim bounds = clsRCB_FloorRenderer.Get_Preview_Bounds(drawing)
        Dim insertPoint As New cSTR_Point(CDec(bounds.Left) - 199D * settings.DrawScale, CDec(bounds.Bottom))
        Dim schedule As KCS_DrawingObjectData = Nothing
        Dim msg_error As New List(Of String)()
        If Not Try_Render(source, name, quantity, settings, insertPoint, schedule, msg_error) Then Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        drawing.AddRange(schedule)
    End Sub
End Class
