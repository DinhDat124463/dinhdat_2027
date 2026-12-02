Imports System.Globalization
Imports System.IO
Imports kcs_common.clsSYS_TYPE
Imports kcs_common.KCS_CTK_FileService
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR
Imports kcs_rcb_core.clsRCB_SplitData

''' <summary>Chuẩn bị/đọc native để chèn đúng bản full hoặc bản chia Main đã nhận; không gọi thuật toán chia khi xuất.</summary>
Public NotInheritable Class clsRCB_ExportDrawing
    ''' <summary>Lấy nguồn full từ cache và các đoạn đã nhận của đúng ID, giữ tọa độ/tỷ lệ/khung; chỉ gán payload sau khi chuẩn bị đầy đủ, không sửa nguồn hoặc snapshot.</summary>
    Public Shared Function Try_Prepare(request As clsRCB_ExportRequest, floor As cSTR_Floor, cache As clsRCB_PreviewCache, split As SplitResult, settings As cSTR_Config_Settings, msg_error As List(Of String), Optional progress As Action(Of String, Integer, Integer) = Nothing, Optional compactSingleBeam As Boolean = True) As Boolean
        Return Try_Prepare(request, floor, cache, split, settings, msg_error, progress, compactSingleBeam, Nothing)
    End Function

    Public Shared Function Try_Prepare(request As clsRCB_ExportRequest, floor As cSTR_Floor, cache As clsRCB_PreviewCache, split As SplitResult,
                                       settings As cSTR_Config_Settings, msg_error As List(Of String), progress As Action(Of String, Integer, Integer),
                                       compactSingleBeam As Boolean, titleBlock As cSTR_RCB_TitleBlockData,
                                       Optional titleNumbers As Dictionary(Of Tuple(Of Integer, Integer), Integer) = Nothing) As Boolean
        msg_error.Clear()
        Try
            If request Is Nothing OrElse floor Is Nothing OrElse cache Is Nothing OrElse request.FloorId <> floor.id Then Throw New InvalidOperationException("Chưa có tầng/cache để chuẩn bị bản vẽ xuất.")
            If request.BeamIds Is Nothing OrElse request.BeamIds.Count = 0 Then Throw New InvalidOperationException("Chưa chọn dầm để xuất.")
            If request.FramesOnly = True AndAlso Not clsRCB_TitleBlockLayout.Validate_Fields(titleBlock, msg_error) Then Return False
            Dim selected As New HashSet(Of Integer)(request.BeamIds)
            Dim selection As New cSTR_Floor With {.id = floor.id, .Name = floor.Name, .Level = floor.Level}
            selection.Beams.AddRange(floor.Beams.Where(Function(beam) selected.Contains(beam.id)))
            If selection.Beams.Count <> selected.Count Then Throw New InvalidOperationException("Danh sách dầm xuất không còn khớp tầng đang mở.")
            Dim drawing As KCS_DrawingObjectData = Nothing
            Dim renderErrors As List(Of String) = Nothing
            Dim sourceFloor = selection
            If cache.Is_Cached(floor) Then sourceFloor = floor
            If Not cache.Try_Render(sourceFloor, drawing, renderErrors, progress) Then
                msg_error.AddRange(renderErrors)
                Return False
            End If
            Dim original As New KCS_DrawingObjectData()
            For Each item In drawing
                Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
                Dim detail As String = Nothing
                If clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail) AndAlso Not selected.Contains(owner.BeamId) Then Continue For
                original.Add(item)
            Next
            original = clsRCB_SplitCad.Try_Render_Ex_Remove_Schedule_Primitives(original)
            Dim native As KCS_DrawingObjectData
            If request.FramesOnly = True Then
                If split Is Nothing OrElse clsRCB_SplitDrawing.Get_Space_Regions(split).Count = 0 OrElse
                    Not selected.SetEquals(split.BeamLayouts.Select(Function(group) group.BeamId)) Then
                    Throw New InvalidOperationException("Danh sách dầm không khớp các khung đã sắp xếp của mặt bằng.")
                End If
                If progress IsNot Nothing Then progress("Đang chuẩn bị các khung đã sắp xếp...", 0, 0)
                native = clsRCB_SplitCad.Create_Accepted_Drawing(split, selection, settings.DrawScale, New KCS_DrawingObjectData(), compactSingleBeam:=False)
                If titleBlock IsNot Nothing Then
                    molFunc_RCB_TitleBlock.Add_Title_Block_References(native, split, titleBlock, titleNumbers, request.LinkTitleBlock)
                End If
            ElseIf Not request.FramesOnly.HasValue AndAlso split IsNot Nothing AndAlso
                   split.BeamLayouts.Any(Function(group) selected.Contains(group.BeamId)) Then
                If progress IsNot Nothing Then progress("Đang lấy đúng bản chia đã nhận trên Main...", 0, 0)
                native = clsRCB_SplitCad.Create_Accepted_Drawing(split, selection, settings.DrawScale, original, compactSingleBeam)
            Else
                If progress IsNot Nothing Then progress("Đang chuẩn bị bản full chưa chia...", 0, 0)
                native = clsRCB_SplitCad.Create_Drawing(New SplitResult(), selection, settings.DrawScale, original)
            End If
            If native.Count = 0 Then Throw New InvalidOperationException("Bản vẽ xuất chưa có nội dung.")
            Dim shopXData = Try_Prepare_Ex_Collect_Shop_XData(native, selection, cache, settings)
            Dim CTKRows As Dictionary(Of Integer, List(Of cSTR_CTK_Info)) = Nothing
            If Not Try_Prepare_Ex_Collect_CTK(selection, cache, settings, CTKRows, msg_error, progress) Then Return False
            Dim payload = clsRCB_SplitWire.Write(native)
            request.DrawingChecksum = kcs_common.clsFunc.md5(payload)
            request.ProjectChecksum = kcs_common.clsFunc.md5(File.ReadAllText(request.Filename))
            request.RendererId = GetType(clsRCB_ExportDrawing).Assembly.ManifestModule.ModuleVersionId.ToString()
            request.ShopXData = shopXData
            request.CTKRows = CTKRows
            request.DrawingPayload = payload
            Return True
        Catch ex As Exception
            msg_error.Add("Không chuẩn bị được bản vẽ Main để chèn: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Thu dòng CTK theo số hiệu của bản dựng nguồn đã nhận, hoặc dùng lõi RBS với cấu hình hiện hành.</summary>
    Private Shared Function Try_Prepare_Ex_Collect_CTK(selection As cSTR_Floor, cache As clsRCB_PreviewCache, settings As cSTR_Config_Settings,
                                                       ByRef rowsByBeam As Dictionary(Of Integer, List(Of cSTR_CTK_Info)), msg_error As List(Of String),
                                                       progress As Action(Of String, Integer, Integer)) As Boolean
        msg_error.Clear()
        rowsByBeam = Nothing
        Dim notes As cSTR_RBS_NoteSettingsFile = Nothing
        Dim noteError As String = Nothing
        If Not clsRBS_NoteSettingsStore.TryLoad(clsRBS_NoteSettingsStore.GetFilePath(), notes, noteError) Then
            msg_error.Add(noteError)
            Return False
        End If
        Dim config = kcs_common.clsKCS_Config.KCS_Config_Get_to_String()
        Dim candidate As New Dictionary(Of Integer, List(Of cSTR_CTK_Info))()
        For Each beam In selection.Beams
            If progress IsNot Nothing Then progress("Đang thu dữ liệu thống kê dầm " & beam.Name & "...", 0, 0)
            Dim prepared As cSTR_RCB_RenderResult = Nothing
            cache.Try_Get_Designer_Result(selection.id, beam, prepared)
            Dim rows As List(Of cSTR_CTK_Info) = Nothing
            If Not clsRCB_RebarSchedule.Try_Collect_Beam(beam, settings, notes, config, rows, msg_error, prepared) Then
                msg_error.Insert(0, "Không thu được dữ liệu CTK của dầm " & beam.Name & ".")
                Return False
            End If
            candidate.Add(beam.id, rows)
        Next
        rowsByBeam = candidate
        Return True
    End Function

    Private Shared Function Try_Prepare_Ex_Collect_Shop_XData(drawing As KCS_DrawingObjectData, floor As cSTR_Floor, cache As clsRCB_PreviewCache, settings As cSTR_Config_Settings) As Dictionary(Of Integer, KeyValuePair(Of String, Short))
        Dim result As New Dictionary(Of Integer, KeyValuePair(Of String, Short))()
        Dim indexedDrawing = drawing.Select(Function(item, index) New With {.Item = item, .Index = index})
        Dim candidates = indexedDrawing.Where(Function(entry) Not entry.Item.is_NotForCAD AndAlso
            (entry.Item.layer = ENUM_DrawingObjectLayer.AXIS OrElse entry.Item.layer = ENUM_DrawingObjectLayer.STEEL))
        Dim modelBeams = floor.Beams.Where(Function(beam) beam.Model IsNot Nothing AndAlso beam.RBSInput Is Nothing)
        Dim fullBeams = modelBeams.Where(Function(beam) Not clsRCB_SimpleBeamLayout.Try_Read_Input(beam.Model, Nothing, Nothing))
        Dim beams = fullBeams.ToDictionary(Function(beam) beam.id)
        Dim designs As New Dictionary(Of Integer, cSTR_RCB_RenderResult)()
        For Each entry In candidates
            Dim item = entry.Item
            Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
            Dim detail As String = Nothing
            If Not clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail) OrElse owner.IsSection Then Continue For
            Dim beam As cSTR_Beam = Nothing
            If Not beams.TryGetValue(owner.BeamId, beam) Then Continue For
            Dim identity = If(detail, String.Empty)
            If identity.StartsWith("RCB_FLOOR_", StringComparison.Ordinal) Then
                identity = identity.Substring(identity.IndexOf("|"c) + 1)
            End If
            Dim axisIndex As Integer
            If item.layer = ENUM_DrawingObjectLayer.AXIS AndAlso TypeOf item Is cSTR_DrawingLine AndAlso
                identity.StartsWith("RCB_AXIS_", StringComparison.Ordinal) AndAlso Integer.TryParse(identity.Substring("RCB_AXIS_".Length), axisIndex) Then
                Dim axis = Try_Prepare_Ex_Format_Shop_Axis(beam.Model, axisIndex)
                result.Add(entry.Index, New KeyValuePair(Of String, Short)(axis, 0))
                Continue For
            End If
            If item.layer <> ENUM_DrawingObjectLayer.STEEL Then Continue For
            Dim isMiddle = identity.StartsWith("RCB_MIDDLE_BAR_", StringComparison.Ordinal)
            Dim isLongitudinal = identity.StartsWith("RCB_BAR_", StringComparison.Ordinal) AndAlso
                (TypeOf item Is cSTR_DrawingStructureElement_Rebar OrElse TypeOf item Is cSTR_DrawingPolyline)
            If Not isMiddle AndAlso Not isLongitudinal Then Continue For
            Dim design As cSTR_RCB_RenderResult = Nothing
            If Not designs.TryGetValue(beam.id, design) Then
                If Not cache.Try_Get_Designer_Result(floor.id, beam, design) Then Throw New InvalidOperationException("Thiếu dữ liệu số hiệu thép của dầm " & beam.Name & ".")
                designs.Add(beam.id, design)
            End If
            If isMiddle Then
                Dim source = design.Drawing.OfType(Of cSTR_DrawingLine)().FirstOrDefault(Function(line) line.xdata = identity)
                If source Is Nothing OrElse design.RenderMarks Is Nothing Then Throw New InvalidOperationException("Thiếu thông tin thép chống phình của dầm " & beam.Name & ".")
                Dim startX = Math.Min(source.start_point.X, source.end_point.X)
                Dim endX = Math.Max(source.start_point.X, source.end_point.X)
                Dim middle = design.RenderMarks.MiddleBars.FirstOrDefault(Function(bar) bar.StartX = startX AndAlso bar.EndX = endX)
                If middle Is Nothing Then Throw New InvalidOperationException("Thiếu số hiệu thép chống phình của dầm " & beam.Name & ".")
                Dim payload = Try_Prepare_Ex_Format_Shop_Bar(2, settings.Typical_Mid_Fi, middle.Mark)
                result.Add(entry.Index, New KeyValuePair(Of String, Short)(payload, 91))
                Continue For
            End If
            'Main thay object_part_id khi ghép tầng. Tra primitive gốc để giữ đúng mảnh và loại nét.
            Dim sourceBar = design.Drawing.FirstOrDefault(Function(primitive) primitive.id = item.id AndAlso primitive.xdata = identity)
            If TypeOf sourceBar Is cSTR_DrawingLine Then Continue For
            Dim barIdentity = sourceBar?.indentify_data
            If barIdentity Is Nothing Then Throw New InvalidOperationException("Thiếu định danh thanh thép của dầm " & beam.Name & ".")
            Dim definition = beam.Model.Design.FirstOrDefault(Function(bar) bar.id = barIdentity.object_id)
            Dim rendered = design.RenderedBars.FirstOrDefault(Function(bar) bar.bar_id = barIdentity.object_id)
            Dim pieceIndex = barIdentity.object_part_id - 1
            If definition Is Nothing OrElse rendered Is Nothing OrElse pieceIndex < 0 OrElse pieceIndex >= rendered.Segment_List.Count Then
                Throw New InvalidOperationException("Không tìm được mảnh thép đã dựng của dầm " & beam.Name & ".")
            End If
            Dim piece = rendered.Segment_List(pieceIndex)
            Dim position As Integer = 11
            If definition.Layer_ID = ENUM_Beam_Bar_Layer.BOTTOM Then position = 21
            position += CInt(definition.Loc_ID)
            Dim barPayload = Try_Prepare_Ex_Format_Shop_Bar(piece.Info.N, piece.Info.Fi, piece.Mark)
            result.Add(entry.Index, New KeyValuePair(Of String, Short)(barPayload, CShort(position)))
        Next
        Return result
    End Function

    Private Shared Function Try_Prepare_Ex_Format_Shop_Bar(quantity As Integer, diameter As Decimal, mark As String) As String
        If String.IsNullOrWhiteSpace(mark) Then Throw New InvalidOperationException("Mảnh thép đã dựng thiếu số hiệu để xuất ShopDrawing.")
        Return String.Join(kcs_common.clsSYS_VAR.SYS_SYMBOL_SEPARATOR,
                           quantity.ToString(CultureInfo.InvariantCulture), diameter.ToString(CultureInfo.InvariantCulture), mark)
    End Function

    ''' <summary>Phần định vị gối theo thứ tự RCB cũ mà Neo/Nối đọc từ trục.</summary>
    Private Shared Function Try_Prepare_Ex_Format_Shop_Axis(model As cSTR_RCB_INFO, index As Integer) As String
        Dim support = model.List_Support(index)
        Dim supportType As Integer
        Select Case support.type
            Case ENUM_BeamSupportType.COLUMN, ENUM_BeamSupportType.CONCRETE_SUPPORT, ENUM_BeamSupportType.END_BEARING
                supportType = 1
            Case ENUM_BeamSupportType.WALL
                supportType = 2
            Case ENUM_BeamSupportType.BEAM
                supportType = 4
            Case ENUM_BeamSupportType.CONSOLE
                supportType = 5
            Case ENUM_BeamSupportType.FREE
                supportType = 6
            Case ENUM_BeamSupportType.COLUMN_TOP
                supportType = 7
        End Select
        Dim section = support.section
        If section Is Nothing Then section = New cSTR_RCB_Section_Info()
        Dim dimensions = String.Join(kcs_common.clsSYS_VAR.SYS_SYMBOL_SEPARATOR2,
                                     section.B.ToString(CultureInfo.InvariantCulture), section.H.ToString(CultureInfo.InvariantCulture),
                                     section.Dx.ToString(CultureInfo.InvariantCulture), section.Dy.ToString(CultureInfo.InvariantCulture))
        Return String.Join(kcs_common.clsSYS_VAR.SYS_SYMBOL_SEPARATOR,
                           index.ToString(CultureInfo.InvariantCulture), supportType.ToString(CultureInfo.InvariantCulture), dimensions)
    End Function

    ''' <summary>Kiểm tra tệp/renderer/checksum và quyền sở hữu native trước khi hỏi điểm; không dựng, bố trí DIM hoặc chia lại payload.</summary>
    Public Shared Function Try_Read(request As clsRCB_ExportRequest, floor As cSTR_Floor, ByRef result As cSTR_RCB_RenderResult, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        result = Nothing
        Try
            If request Is Nothing OrElse String.IsNullOrWhiteSpace(request.DrawingPayload) Then Throw New InvalidOperationException("Chưa có bản vẽ native từ Main.")
            If request.RendererId <> GetType(clsRCB_ExportDrawing).Assembly.ManifestModule.ModuleVersionId.ToString() Then Throw New InvalidOperationException("Bản core trong đầu nhận khác bản dựng Main. Hãy nạp cùng bộ DLL RCB mới.")
            If request.DrawingChecksum <> kcs_common.clsFunc.md5(request.DrawingPayload) Then Throw New InvalidOperationException("Nội dung bản vẽ gửi từ Main không còn nguyên vẹn.")
            If request.ProjectChecksum <> kcs_common.clsFunc.md5(File.ReadAllText(request.Filename)) Then Throw New InvalidOperationException("Tệp dự án đã thay đổi sau khi chuẩn bị bản vẽ. Hãy lưu và xuất lại.")
            If floor Is Nothing OrElse floor.id <> request.FloorId OrElse request.BeamIds Is Nothing OrElse request.BeamIds.Count = 0 Then Throw New InvalidOperationException("Tầng/dầm của bản vẽ xuất không hợp lệ.")
            Dim selected As New HashSet(Of Integer)(request.BeamIds)
            If selected.Any(Function(id) Not floor.Beams.Any(Function(beam) beam.id = id)) Then Throw New InvalidOperationException("Dầm xuất không thuộc tầng đã lưu.")
            Dim drawing = clsRCB_SplitWire.Read(Of KCS_DrawingObjectData)(request.DrawingPayload)
            Dim found As New HashSet(Of Integer)()
            For Each item In drawing
                Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
                Dim detail As String = Nothing
                If Not clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail) Then Continue For
                If Not selected.Contains(owner.BeamId) OrElse (owner.FloorId.HasValue AndAlso owner.FloorId.Value <> floor.id) Then Throw New InvalidOperationException("Native chứa đối tượng của dầm/tầng ngoài phạm vi xuất.")
                found.Add(owner.BeamId)
            Next
            If drawing.Count = 0 OrElse Not found.SetEquals(selected) Then Throw New InvalidOperationException("Native chưa chứa đủ các dầm đã chọn.")
            result = New cSTR_RCB_RenderResult With {.Drawing = drawing}
            Return True
        Catch ex As Exception
            msg_error.Add("Không nhận được bản vẽ Main: " & ex.Message)
            Return False
        End Try
    End Function
End Class
