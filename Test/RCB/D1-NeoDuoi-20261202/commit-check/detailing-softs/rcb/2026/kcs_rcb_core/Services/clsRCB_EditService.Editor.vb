Imports System.Collections.Generic
Imports System.Globalization
Imports System.Linq
Imports System.Windows.Media
Imports kcs_common.clsFunc_JSON
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Partial Public Class clsRCB_EditService
    ''' <summary>Tính Dx nhịp theo mép trái, tim hoặc mép phải của gối đầu trên mặt bằng, đơn vị mm; chỉ đọc dữ liệu và trả lỗi qua msg_error.</summary>
    Friend Shared Function Try_Get_Beam_Alignment_Dx(model As cSTR_RCB_INFO, spanIndex As Integer, beamWidth As Decimal, alignment As HorizontalAlignment, ByRef axisOffset As Decimal, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        axisOffset = 0D
        If model Is Nothing OrElse model.List_Beam Is Nothing OrElse spanIndex < 0 OrElse spanIndex >= model.List_Beam.Count Then
            msg_error.Add("Hãy chọn một nhịp để căn theo gối đầu.")
            Return False
        End If
        If beamWidth <= 0D Then
            msg_error.Add("B của dầm phải lớn hơn 0 trước khi căn theo gối đầu.")
            Return False
        End If
        If alignment = HorizontalAlignment.Center Then
            axisOffset = beamWidth / 2D
            Return True
        End If
        If alignment <> HorizontalAlignment.Left AndAlso alignment <> HorizontalAlignment.Right Then
            msg_error.Add("Hãy chọn căn trái, căn giữa hoặc căn phải.")
            Return False
        End If
        If Not Can_Align_Beam_To_Support_Edge(model, spanIndex, msg_error) Then Return False
        Dim support = model.List_Support(spanIndex)
        Dim supportWidth As Decimal
        If support.type = ENUM_BeamSupportType.END_BEARING Then
            supportWidth = beamWidth
        Else
            supportWidth = support.section.H
        End If
        If supportWidth <= 0D Then
            msg_error.Add("H mặt bằng của gối đầu nhịp phải lớn hơn 0 để căn mép.")
            Return False
        End If
        If alignment = HorizontalAlignment.Left Then
            axisOffset = supportWidth / 2D
        Else
            axisOffset = beamWidth - supportWidth / 2D
        End If
        Return True
    End Function

    ''' <summary>
    ''' Kiểm tra gối đầu nhịp có mép ngang mặt bằng để căn mép trái/phải của nhịp hay không. Chỉ Cột, Cột tầng mái, Gối đổ bê tông (H mặt bằng) và Gối kê đầu dầm (bề rộng dầm) có mép căn; loại khác chỉ căn được theo tim.
    ''' </summary>
    ''' <param name="model">Dầm đang sửa; chỉ đọc.</param>
    ''' <param name="spanIndex">Chỉ số nhịp; gối đầu nhịp là gối cùng chỉ số.</param>
    ''' <param name="msg_error">Danh sách nhận thêm lý do khi không căn mép được; hàm không xóa danh sách.</param>
    ''' <returns>True khi gối đầu nhịp hỗ trợ căn mép.</returns>
    Friend Shared Function Can_Align_Beam_To_Support_Edge(model As cSTR_RCB_INFO, spanIndex As Integer, msg_error As List(Of String)) As Boolean
        If model Is Nothing OrElse model.List_Beam Is Nothing OrElse spanIndex < 0 OrElse spanIndex >= model.List_Beam.Count Then
            msg_error.Add("Hãy chọn một nhịp để căn theo gối đầu.")
            Return False
        End If
        If model.List_Support Is Nothing OrElse spanIndex >= model.List_Support.Count Then
            msg_error.Add("Chưa có gối đầu của nhịp để xác định mép căn.")
            Return False
        End If
        Dim support = model.List_Support(spanIndex)
        If support Is Nothing OrElse support.section Is Nothing Then
            msg_error.Add("Gối đầu của nhịp chưa có dữ liệu tiết diện.")
            Return False
        End If
        Select Case support.type
            Case ENUM_BeamSupportType.COLUMN, ENUM_BeamSupportType.COLUMN_TOP, ENUM_BeamSupportType.CONCRETE_SUPPORT, ENUM_BeamSupportType.END_BEARING
                Return True
        End Select
        Dim supportName As String = kcs_common.clsSYS_TYPE.Return_BeamSupportType_Text_by_ID(support.type)
        If String.IsNullOrEmpty(supportName) Then
            supportName = "Không có gối"
        End If
        msg_error.Add("Gối đầu nhịp là " & supportName & " nên không có mép ngang mặt bằng; chỉ căn được theo tim (Giữa).")
        Return False
    End Function

    ''' <summary>Chuẩn bị thay đổi trên bản sao của dầm, chỉ xóa hàng ghi chú đã chọn khỏi bản vẽ.</summary>
    Friend Shared Function Try_Delete_Rebar_Note(model As cSTR_RCB_INFO, drawing As KCS_DrawingObjectData, identity As String, ByRef updated As cSTR_RCB_INFO, ByRef updatedDrawing As KCS_DrawingObjectData, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        updated = Nothing
        updatedDrawing = Nothing
        Dim key = clsRCB_RebarNotes.Find_Note_Row_Key(drawing, identity)
        If key Is Nothing Then
            msg_error.Add("Không tìm thấy hàng ghi chú thép đã chọn.")
            Return False
        End If

        Try
            Dim candidate = clsRCB_Project.Clone_Model_Ex_Copy(model)
            If candidate.DeletedRebarNoteRows Is Nothing Then candidate.DeletedRebarNoteRows = New HashSet(Of String)(StringComparer.Ordinal)
            candidate.DeletedRebarNoteRows.Add(key)
            updatedDrawing = clsRCB_RebarNotes.Remove_Deleted_Note_Rows(drawing, candidate.DeletedRebarNoteRows)
            updated = candidate
            Return True
        Catch ex As Exception
            msg_error.Add("Không xóa được hàng ghi chú đã chọn: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Kiểm tra và chuẩn bị bản vẽ chỉ đổi cụm ghi chú. Khi có X, đặt cụm tại vị trí thả; khi thiếu X, đảo chiều tại cột hiện tại.</summary>
    Friend Shared Function Try_Edit_Rebar_Note(model As cSTR_RCB_INFO, drawing As KCS_DrawingObjectData, identity As String, anchorX As Nullable(Of Decimal), requestedSide As Nullable(Of Boolean), cache As clsRCB_DesignerCache, ByRef updated As cSTR_RCB_INFO, ByRef updatedDrawing As KCS_DrawingObjectData, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        updated = Nothing
        updatedDrawing = Nothing
        SyncLock clsFunc_RCB.Render_Lock
            Dim previousScale = SYS_Config_Settings.DrawScale
            Try
                Dim scale = clsFunc_RCB.Get_Draw_Scale(model, SYS_Config_Settings)
                SYS_Config_Settings.DrawScale = scale
                Dim moved As KCS_DrawingObjectData = Nothing
                Dim key As String = Nothing
                Dim placementX As Decimal
                If anchorX.HasValue Then
                    placementX = anchorX.Value
                    If Not clsRCB_RebarNotes.Try_Place_Note(drawing, identity, placementX, requestedSide, moved, key, msg_error) Then Return False
                Else
                    Dim isLeft As Boolean
                    If Not clsRCB_RebarNotes.Try_Flip_Note(drawing, identity, moved, key, isLeft, msg_error) Then Return False
                    placementX = moved.OfType(Of cSTR_DrawingPolyline)().First().points(1).X
                End If
                Dim renderer = cache.Create_Layout_Renderer(scale)
                Dim footprints As New Dictionary(Of cSTR_DrawingObject, Geometry)()
                If Not clsRCB_SplitNotes.Fits_Edited_Note(moved, drawing, scale, renderer, footprints) Then
                    If anchorX.HasValue Then
                        msg_error.Add("Vị trí ghi chú mới bị vướng. Cụm ghi chú trở về vị trí trước khi kéo.")
                    Else
                        msg_error.Add("Chiều ghi chú mới bị vướng. Cụm ghi chú giữ nguyên chiều cũ.")
                    End If
                    Return False
                End If
                Dim candidate = clsRCB_Project.Clone_Model(model)
                If candidate.RebarNotePositions Is Nothing Then candidate.RebarNotePositions = New Dictionary(Of String, Decimal)(StringComparer.Ordinal)
                If candidate.RebarNoteLeftSides Is Nothing Then candidate.RebarNoteLeftSides = New Dictionary(Of String, Boolean)(StringComparer.Ordinal)
                Dim prefix = clsRCB_RebarNotes.Local_Note_Position_Prefix
                Dim localKey = prefix & key
                Dim rows As New HashSet(Of String)(clsRCB_RebarNotes.Get_Local_Note_Rows(localKey), StringComparer.Ordinal)
                Dim replacedKeys = candidate.RebarNotePositions.Keys.Where(Function(value) value.StartsWith(prefix, StringComparison.Ordinal) AndAlso clsRCB_RebarNotes.Get_Local_Note_Rows(value).Any(Function(row) rows.Contains(row))).ToList()
                For Each replacedKey In replacedKeys
                    candidate.RebarNotePositions.Remove(replacedKey)
                    candidate.RebarNoteLeftSides.Remove(replacedKey)
                Next
                candidate.RebarNotePositions(localKey) = placementX
                candidate.RebarNoteLeftSides(localKey) = clsRCB_RebarNotes.Is_Note_Left_Side(moved)
                updatedDrawing = clsRCB_RebarNotes.Replace_Local_Note_Rows(drawing, {moved})
                updated = candidate
                Return True
            Catch ex As Exception
                msg_error.Add("Không nhận được vị trí hoặc chiều ghi chú mới: " & ex.Message)
                Return False
            Finally
                SYS_Config_Settings.DrawScale = previousScale
            End Try
        End SyncLock
    End Function

    ''' <summary>
    ''' Áp dụng thông số bản sàn cho nhịp hiện tại, các nhịp phía sau hoặc toàn tuyến trên bản sao rồi kiểm tra và dựng thử trước khi trả model mới.
    ''' </summary>
    Public Shared Function Try_Update_Slab(model As cSTR_RCB_INFO, change As cSTR_RCB_SlabChange, ByRef updated As cSTR_RCB_INFO, ByRef messages As List(Of String)) As Boolean
        updated = Nothing
        messages = New List(Of String)()
        If model Is Nothing OrElse change Is Nothing OrElse change.Slab Is Nothing OrElse change.BeamIndex < 0 OrElse change.BeamIndex >= model.List_Beam.Count Then
            messages.Add("Nhịp hoặc thông số bản sàn cần cập nhật không hợp lệ.")
            Return False
        End If
        Try
            Dim candidate As cSTR_RCB_INFO = clsRCB_Project.Clone_Model(model)
            Dim firstSpanIndex As Integer = change.BeamIndex
            Dim lastSpanIndex As Integer = change.BeamIndex
            If change.ApplyToAll Then
                firstSpanIndex = 0
                lastSpanIndex = candidate.List_Beam.Count - 1
            ElseIf change.ApplyToFollowing Then
                lastSpanIndex = candidate.List_Beam.Count - 1
            End If
            For spanIndex As Integer = firstSpanIndex To lastSpanIndex
                candidate.List_Beam(spanIndex).Slab = JSON_Make_Copy(change.Slab)
            Next
            If Not Try_Validate_Render(candidate, messages) Then
                Return False
            End If
            updated = candidate
            Return True
        Catch ex As Exception
            messages.Add("Không cập nhật được thông số bản sàn: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Thay danh sách dầm phụ và trụ của một nhịp trên bản sao, sắp xếp theo vị trí rồi kiểm tra và dựng thử trước khi trả model mới.
    ''' </summary>
    Public Shared Function Try_Update_SubPoints(model As cSTR_RCB_INFO, change As cSTR_RCB_SubPointChange, ByRef updated As cSTR_RCB_INFO, ByRef messages As List(Of String)) As Boolean
        updated = Nothing
        messages = New List(Of String)()
        If model Is Nothing OrElse change Is Nothing OrElse change.BeamIndex < 0 OrElse change.BeamIndex >= model.List_Beam.Count Then
            messages.Add("Nhịp cần cập nhật dầm phụ hoặc trụ không hợp lệ.")
            Return False
        End If
        Try
            Dim candidate As cSTR_RCB_INFO = clsRCB_Project.Clone_Model(model)
            Dim items As New List(Of cSTR_RCB_SubPoint)()
            If change.Items IsNot Nothing Then
                For Each item In change.Items.OrderBy(Function(value) value.X)
                    items.Add(JSON_Make_Copy(item))
                Next
            End If
            candidate.List_Beam(change.BeamIndex).SubPoints = items
            If Not Try_Validate_Render(candidate, messages) Then
                Return False
            End If
            updated = candidate
            Return True
        Catch ex As Exception
            messages.Add("Không cập nhật được dầm phụ và trụ trên dầm: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Áp dụng lựa chọn nhanh dầm móng/dầm mái và đồng bộ các gối dạng cột; giữ nguyên cao độ/profile gốc, vách, dầm đỡ, console và đầu tự do.
    ''' Dầm móng được ưu tiên nếu dữ liệu đầu vào đồng thời bật cả hai trạng thái.
    ''' </summary>
    Public Shared Sub Apply_Quick_Beam_Type(model As cSTR_RCB_INFO, isFoundationBeam As Boolean, isRoofBeam As Boolean)
        If model Is Nothing Then
            Return
        End If
        If isFoundationBeam AndAlso isRoofBeam Then
            isRoofBeam = False
        End If

        model.IsFoundationBeam = isFoundationBeam
        model.IsRoofBeam = isRoofBeam
        If model.List_Support Is Nothing Then
            Return
        End If

        Dim targetColumnType As ENUM_BeamSupportType = ENUM_BeamSupportType.COLUMN
        If isRoofBeam Then
            targetColumnType = ENUM_BeamSupportType.COLUMN_TOP
        End If
        For Each support As cSTR_RCB_SUPPORT In model.List_Support
            If support Is Nothing Then
                Continue For
            End If
            If support.type = ENUM_BeamSupportType.COLUMN OrElse support.type = ENUM_BeamSupportType.COLUMN_TOP Then
                support.type = targetColumnType
            End If
        Next
    End Sub

    ''' <summary>
    ''' Áp dụng thay đổi gối hoặc nhịp lên bản sao độc lập, tính lại vùng đai tự động và chỉ trả mô hình sau khi dựng thử thành công.
    ''' </summary>
    Public Shared Function Try_Update_Geometry(model As cSTR_RCB_INFO, change As cSTR_RCB_GeometryChange, ByRef updated As cSTR_RCB_INFO, ByRef messages As List(Of String)) As Boolean
        Dim rendered As cSTR_RCB_RenderResult = Nothing
        Return Try_Update_Geometry_Ex_Render(model, change, updated, messages, Nothing, Nothing, rendered)
    End Function

    ''' <summary>Áp dụng thay đổi trên bản sao; khi có cache Designer, trả cả kết quả dựng đã kiểm tra để cập nhật preview trong cùng thao tác.</summary>
    Friend Shared Function Try_Update_Geometry_Ex_Render(model As cSTR_RCB_INFO, change As cSTR_RCB_GeometryChange, ByRef updated As cSTR_RCB_INFO, ByRef messages As List(Of String), settings As cSTR_Config_Settings, cache As clsRCB_DesignerCache, ByRef rendered As cSTR_RCB_RenderResult) As Boolean
        updated = Nothing
        rendered = Nothing
        messages = New List(Of String)()
        If model Is Nothing OrElse change Is Nothing OrElse change.Section Is Nothing Then
            messages.Add("Chưa có dữ liệu hình học cần cập nhật.")
            Return False
        End If
        Try
            Dim candidate As cSTR_RCB_INFO = Nothing
            If Not Try_Update_Geometry_Ex_Create_Candidate(model, change, candidate, messages) Then Return False
            If Not clsRCB_StirrupLayout.Try_Rebuild_Automatic_Zones(candidate, messages) Then
                Return False
            End If
            If cache Is Nothing Then
                If Not Try_Validate_Render(candidate, messages) Then Return False
            Else
                If Not clsRCB_Type1Profiles.Validate_Profiles(candidate, messages) Then Return False
                If Not clsRCB_DesignerRender.Try_Prepare_Model(candidate, messages) Then Return False
                Dim localTypeEdit = change.Target = ENUM_RCB_GeometryTarget.Beam AndAlso Not change.ApplyToAll AndAlso Not change.ApplyToFollowing AndAlso
                    settings?.Misc?.ShowRepeatedLongitudinalINotes = True AndAlso
                    candidate.List_Beam.Count > 1 AndAlso Not candidate.ShowDetachedLongitudinalBars AndAlso
                    model.List_Beam(change.Index).Type_Beam <> candidate.List_Beam(change.Index).Type_Beam AndAlso molRender.Data_Object.Count > 0 AndAlso
                    molRender.List_Region_Beam.Count = model.List_Beam.Count AndAlso molRender.List_Region_Support.Count = model.List_Support.Count
                If localTypeEdit Then
                    cache.Type_Edit_Span = change.Index
                    cache.Type_Edit_Source = New cSTR_RCB_RenderResult With {
                        .Drawing = molRender.Data_Object, .BeamRegions = molRender.List_Region_Beam,
                        .SupportRegions = molRender.List_Region_Support, .TopSegments = molRender.List_Segment_Top,
                        .BottomSegments = molRender.List_Segment_Bottom, .RenderedBars = molRender.List_Beam_Rebar_Rendered}
                End If
                Try
                    Using clsRCB_DesignerPerformance.Measure_Step("Render.Total")
                        If Not clsRCB_DesignerRender.Try_RCB_Render_Ex_Snapshot(candidate, settings, rendered, messages, cache) Then Return False
                    End Using
                Finally
                    cache.Type_Edit_Span = Nothing
                    cache.Type_Edit_Source = Nothing
                End Try
            End If
            updated = candidate
            Return True
        Catch ex As Exception
            messages.Add("Không cập nhật được hình học dầm: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Áp dụng đúng lõi sửa hình học lên bản sao; cho phép editor mặt bằng bổ sung từng trường trước khi đủ dữ liệu dựng.</summary>
    Public Shared Function Try_Update_Geometry_Ex_Create_Candidate(model As cSTR_RCB_INFO, change As cSTR_RCB_GeometryChange, ByRef updated As cSTR_RCB_INFO, ByRef msg_error As List(Of String)) As Boolean
        updated = Nothing
        If msg_error Is Nothing Then msg_error = New List(Of String)()
        msg_error.Clear()
        If model Is Nothing OrElse change Is Nothing OrElse change.Section Is Nothing Then
            msg_error.Add("Chưa có dữ liệu hình học cần cập nhật.")
            Return False
        End If
        Try
            Dim candidate = clsRCB_Project.Clone_Model(model)
            If candidate Is Nothing Then
                msg_error.Add("Không sao chép được dữ liệu dầm cần cập nhật hình học.")
                Return False
            End If
            If change.Target = ENUM_RCB_GeometryTarget.Support Then
                If change.Index < 0 OrElse change.Index >= candidate.List_Support.Count Then
                    msg_error.Add("Gối cần sửa không thuộc dầm hiện tại.")
                    Return False
                End If
                Dim support = candidate.List_Support(change.Index)
                If support Is Nothing Then
                    msg_error.Add("Gối cần sửa chưa có dữ liệu hình học.")
                    Return False
                End If
                If (change.SupportType = ENUM_BeamSupportType.CONSOLE OrElse change.SupportType = ENUM_BeamSupportType.FREE OrElse change.SupportType = ENUM_BeamSupportType.END_BEARING) AndAlso Not clsFunc_RCB.Can_Use_End_Only_Support(candidate, change.Index) Then
                    msg_error.Add($"Gối {change.Index + 1}: Công xôn, đầu tự do và gối kê đầu dầm chỉ được đặt tại gối đầu hoặc cuối toàn tuyến dầm.")
                    Return False
                End If
                support.section = JSON_Make_Copy(change.Section)
                support.type = change.SupportType
            Else
                If change.Index < 0 OrElse change.Index >= candidate.List_Beam.Count Then
                    msg_error.Add("Nhịp cần sửa không thuộc dầm hiện tại.")
                    Return False
                End If
                Dim firstSpanIndex As Integer = change.Index
                Dim lastSpanIndex As Integer = change.Index
                If change.ApplyToAll Then
                    firstSpanIndex = 0
                    lastSpanIndex = candidate.List_Beam.Count - 1
                ElseIf change.ApplyToFollowing Then
                    lastSpanIndex = candidate.List_Beam.Count - 1
                End If
                For spanIndex As Integer = firstSpanIndex To lastSpanIndex
                    Dim span = candidate.List_Beam(spanIndex)
                    If span Is Nothing Then
                        msg_error.Add($"Nhịp {spanIndex + 1} chưa có dữ liệu hình học.")
                        Return False
                    End If
                    Dim previousSection = span.Section
                    span.Section = JSON_Make_Copy(change.Section)
                    If spanIndex <> change.Index Then
                        If previousSection IsNot Nothing AndAlso previousSection.B = span.Section.B Then
                            span.Section.Dx = previousSection.Dx
                        Else
                            span.Section.Dx = span.Section.B / 2D
                        End If
                    End If
                    If Not change.PreserveSpanLevels Then
                        span.StartLevel = change.StartLevel
                        span.EndLevel = change.EndLevel
                    End If
                    If span.Type_Beam <> change.BeamType Then
                        Dim profileLength As Decimal = span.Length
                        If change.BeamType = ENUM_TYPE_NHANTHEP.Type3 Then
                            Dim first As cSTR_Point = Nothing
                            Dim last As cSTR_Point = Nothing
                            If Not molRender_Span.RCB_Render_Ex_Get_Beam_Start_End(0D, 0D, span, candidate.List_Support(spanIndex), candidate.List_Support(spanIndex + 1), candidate.IsFoundationBeam, first, last) Then
                                msg_error.Add($"Nhịp {spanIndex + 1} không còn chiều dài giữa hai mép bê tông để khởi tạo kiểu nhấn.")
                                Return False
                            End If
                            profileLength = last.X - first.X
                        End If
                        span.Set_Beam_Type(change.BeamType, profileLength)
                    End If
                    If change.Profiles IsNot Nothing Then
                        span.List_Profile = New List(Of cSTR_RCB_Profile)()
                        For Each profile In change.Profiles
                            span.List_Profile.Add(JSON_Make_Copy(profile))
                        Next
                        If change.HasRetainedProfiles.HasValue Then
                            span.HasRetainedProfiles = change.HasRetainedProfiles.Value
                        End If
                    End If
                Next
            End If
            clsFunc_RCB.Sync_Support_Heights(candidate)
            updated = candidate
            Return True
        Catch ex As Exception
            msg_error.Add("Không cập nhật được hình học dầm: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Sao chép mô hình, áp dụng phương án đai cho nhịp hiện tại, các nhịp phía sau hoặc toàn bộ dầm, rồi dựng thử trước khi trả kết quả.
    ''' </summary>
    Public Shared Function Try_Update_Stirrups(model As cSTR_RCB_INFO, change As cSTR_RCB_StirrupChange, ByRef updated As cSTR_RCB_INFO, ByRef messages As List(Of String)) As Boolean
        Dim rendered As cSTR_RCB_RenderResult = Nothing
        Return Try_Update_Stirrups_Ex_Render(model, change, updated, messages, Nothing, Nothing, rendered)
    End Function

    ''' <summary>Trả kết quả dựng đã kiểm tra cho Designer khi thay đổi cốt đai chỉ áp dụng cho một nhịp.</summary>
    Friend Shared Function Try_Update_Stirrups_Ex_Render(model As cSTR_RCB_INFO, change As cSTR_RCB_StirrupChange, ByRef updated As cSTR_RCB_INFO, ByRef messages As List(Of String), renderSettings As cSTR_Config_Settings, cache As clsRCB_DesignerCache, ByRef rendered As cSTR_RCB_RenderResult) As Boolean
        updated = Nothing
        rendered = Nothing
        messages = New List(Of String)()
        If model Is Nothing OrElse change Is Nothing OrElse change.Settings Is Nothing Then
            messages.Add("Chưa có phương án cốt đai cần cập nhật.")
            Return False
        End If
        Try
            Dim candidate = clsRCB_Project.Clone_Model(model)
            If candidate Is Nothing Then
                messages.Add("Không sao chép được dữ liệu dầm cần cập nhật cốt đai.")
                Return False
            End If
            If change.BeamIndex < 0 OrElse change.BeamIndex >= candidate.List_Beam.Count Then
                messages.Add("Nhịp cần bố trí cốt đai không thuộc dầm hiện tại.")
                Return False
            End If
            Dim firstSpanIndex As Integer = change.BeamIndex
            Dim lastSpanIndex As Integer = change.BeamIndex
            If change.ApplyToAll Then
                firstSpanIndex = 0
                lastSpanIndex = candidate.List_Beam.Count - 1
            ElseIf change.ApplyToFollowing Then
                lastSpanIndex = candidate.List_Beam.Count - 1
            End If
            For spanIndex As Integer = firstSpanIndex To lastSpanIndex
                Dim span As cSTR_RCB_BEAM = candidate.List_Beam(spanIndex)
                If span Is Nothing Then
                    messages.Add($"Nhịp {spanIndex + 1} chưa có dữ liệu hình học để bố trí cốt đai.")
                    Return False
                End If
                Dim settings As cSTR_RCB_StirrupSettings = clsRCB_StirrupLayout.CopySettings(change.Settings)
                Dim zones As New List(Of cSTR_RCB_Stirrup_Zone)()
                If settings.Enabled Then
                    If spanIndex = change.BeamIndex AndAlso change.Zones IsNot Nothing Then
                        For Each zone As cSTR_RCB_Stirrup_Zone In change.Zones
                            zones.Add(clsRCB_StirrupLayout.CopyZone(zone))
                        Next
                    ElseIf Not clsRCB_StirrupLayout.TryBuildZones(candidate, spanIndex, settings, zones, messages) Then
                        Return False
                    End If
                End If
                span.StirrupSettings = settings
                span.StirrupZones = zones
            Next
            If cache IsNot Nothing AndAlso firstSpanIndex = lastSpanIndex Then
                If Not clsRCB_Type1Profiles.Validate_Profiles(candidate, messages) Then Return False
                If Not clsRCB_DesignerRender.Try_Prepare_Model(candidate, messages) Then Return False
                Using clsRCB_DesignerPerformance.Measure_Step("Render.Total")
                    If Not clsRCB_DesignerRender.Try_RCB_Render_Ex_Snapshot(candidate, renderSettings, rendered, messages, cache) Then Return False
                End Using
            ElseIf Not Try_Validate_Render(candidate, messages) Then
                Return False
            End If
            updated = candidate
            Return True
        Catch ex As Exception
            messages.Add("Không cập nhật được cốt đai dầm: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Tính một chiều dài theo mm bằng các phép cộng, trừ, nhân, chia và ngoặc tròn; nhận dấu chấm hoặc phẩy thập phân, trả lỗi và giữ nguyên value khi biểu thức không hợp lệ.
    ''' </summary>
    Public Shared Function Try_Calculate_Length(expression As String, ByRef value As Decimal, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        Dim input As String = String.Empty
        If expression IsNot Nothing Then
            input = expression.Trim().Replace(",", ".")
        End If
        If input.Length = 0 Then
            msg_error.Add("Hãy nhập chiều dài hoặc biểu thức tính chiều dài.")
            Return False
        End If
        For Each character As Char In input
            Dim isDigit As Boolean = character >= "0"c AndAlso character <= "9"c
            Dim isMathCharacter As Boolean = "+-*/().".IndexOf(character) >= 0
            If Not isDigit AndAlso Not Char.IsWhiteSpace(character) AndAlso Not isMathCharacter Then
                msg_error.Add("Biểu thức chiều dài chỉ được dùng số, dấu thập phân, +, -, *, / và ngoặc tròn.")
                Return False
            End If
        Next
        Dim calculatedValue As Decimal
        Dim numericStyle As NumberStyles = NumberStyles.AllowLeadingSign Or NumberStyles.AllowDecimalPoint
        If Decimal.TryParse(input, numericStyle, CultureInfo.InvariantCulture, calculatedValue) Then
            value = calculatedValue
            Return True
        End If
        Try
            Dim numericPattern As String = "[0-9]+(?:\.[0-9]*)?|\.[0-9]+"
            Dim decimalExpression As String = System.Text.RegularExpressions.Regex.Replace(input, numericPattern,
                Function(match)
                    Dim numericValue As Decimal
                    If Not Decimal.TryParse(match.Value, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, numericValue) Then
                        Throw New OverflowException()
                    End If
                    Dim numericText As String = numericValue.ToString("0.############################", CultureInfo.InvariantCulture)
                    If numericText.IndexOf("."c) < 0 Then
                        numericText &= ".0"
                    End If
                    Return numericText
                End Function)
            Using calculator As New System.Data.DataTable()
                calculator.Locale = CultureInfo.InvariantCulture
                Dim result As Object = calculator.Compute(decimalExpression, String.Empty)
                If result Is Nothing OrElse Convert.IsDBNull(result) Then
                    msg_error.Add("Biểu thức chiều dài không đúng cú pháp.")
                    Return False
                End If
                Dim finiteResult As Double = Convert.ToDouble(result, CultureInfo.InvariantCulture)
                If Double.IsNaN(finiteResult) OrElse Double.IsInfinity(finiteResult) Then
                    msg_error.Add("Biểu thức chiều dài không cho kết quả số hữu hạn.")
                    Return False
                End If
                calculatedValue = Convert.ToDecimal(result, CultureInfo.InvariantCulture)
            End Using
        Catch ex As DivideByZeroException
            msg_error.Add("Biểu thức chiều dài không được chia cho 0.")
            Return False
        Catch ex As OverflowException
            msg_error.Add("Biểu thức chiều dài vượt phạm vi số thập phân.")
            Return False
        Catch ex As Exception
            msg_error.Add("Biểu thức chiều dài không đúng cú pháp.")
            Return False
        End Try
        value = calculatedValue
        Return True
    End Function

    ''' <summary>
    ''' Phân tích biểu thức cộng chiều dài và dạng số nhịp nhân chiều dài; trả danh sách nhịp cùng lỗi cú pháp hoặc giới hạn số nhịp.
    ''' </summary>
    Public Shared Function Try_Parse_Span_Diagram(expression As String, ByRef lengths As List(Of Decimal), ByRef messages As List(Of String)) As Boolean
        lengths = New List(Of Decimal)()
        messages = New List(Of String)()
        Dim input As String = If(expression, "").Replace(" ", "")
        If input = "" Then
            messages.Add("Hãy nhập sơ đồ nhịp, ví dụ 4000+5000+3*4000.")
            Return False
        End If
        For Each token As String In input.Split("+"c)
            If token = "" Then
                messages.Add("Sơ đồ nhịp có dấu + không hợp lệ.")
                Continue For
            End If
            Dim factors As String() = token.Split("*"c)
            If factors.Length = 1 Then
                AddParsedLengths(1, factors(0), lengths, messages)
            ElseIf factors.Length = 2 Then
                Dim count As Integer
                If Not Integer.TryParse(factors(0), NumberStyles.Integer, CultureInfo.InvariantCulture, count) OrElse count <= 0 Then
                    messages.Add("Số lượng nhịp trong '" & token & "' phải là số nguyên lớn hơn 0.")
                    Continue For
                End If
                AddParsedLengths(count, factors(1), lengths, messages)
            Else
                messages.Add("Thành phần '" & token & "' không đúng cú pháp n*L.")
            End If
            If lengths.Count > 100 Then
                messages.Add("Sơ đồ nhịp không được vượt quá 100 nhịp.")
                Return False
            End If
        Next
        Return messages.Count = 0 AndAlso lengths.Count > 0
    End Function

    ''' <summary>
    ''' Đổi sơ đồ trên bản sao, đặt Dx nhịp bổ sung ở giữa tiết diện, đồng bộ gối/cao độ/trục/nút thép và dựng lại đai tự động theo mép gối mới; chỉ trả kết quả khi dựng thử hợp lệ.
    ''' </summary>
    Public Shared Function Try_Update_Span_Diagram(model As cSTR_RCB_INFO, change As cSTR_RCB_SpanDiagramChange, ByRef updated As cSTR_RCB_INFO, ByRef messages As List(Of String)) As Boolean
        updated = Nothing
        messages = New List(Of String)()
        If model Is Nothing OrElse change Is Nothing OrElse change.Lengths Is Nothing OrElse change.Lengths.Count = 0 Then
            messages.Add("Sơ đồ dầm phải có ít nhất một nhịp.")
            Return False
        End If
        If change.Lengths.Any(Function(length) length <= 0) Then
            messages.Add("Chiều dài các nhịp phải lớn hơn 0.")
            Return False
        End If
        Try
            Dim candidate As cSTR_RCB_INFO = clsRCB_Project.Clone_Model(model)
            If candidate Is Nothing OrElse candidate.List_Beam Is Nothing OrElse candidate.List_Beam.Count = 0 Then
                messages.Add("Không có dữ liệu nhịp mẫu để cập nhật sơ đồ.")
                Return False
            End If
            Dim originalCount As Integer = candidate.List_Beam.Count
            Dim commonCount As Integer = Math.Min(originalCount, change.Lengths.Count)
            For index As Integer = 0 To commonCount - 1
                Dim oldLength As Decimal = candidate.List_Beam(index).Length
                ResizeSpan(candidate.List_Beam(index), change.Lengths(index))
                ResizeBarStations(candidate, index, oldLength, change.Lengths(index))
            Next
            If change.Lengths.Count > originalCount Then
                Dim template As cSTR_RCB_BEAM = candidate.List_Beam(candidate.List_Beam.Count - 1)
                For index As Integer = originalCount To change.Lengths.Count - 1
                    Dim span As cSTR_RCB_BEAM = JSON_Make_Copy(template)
                    span.id = GetNextSpanId(candidate.List_Beam)
                    If span.Section IsNot Nothing Then
                        span.Section.Dx = span.Section.B / 2D
                    End If
                    ResizeSpan(span, change.Lengths(index))
                    candidate.List_Beam.Add(span)
                Next
            ElseIf change.Lengths.Count < originalCount Then
                candidate.List_Beam.RemoveRange(change.Lengths.Count, originalCount - change.Lengths.Count)
            End If
            ResizeSupports(candidate, change.Lengths.Count + 1)
            Dim supportPositionErrors = clsFunc_RCB.Validate_End_Only_Support_Positions(candidate)
            If supportPositionErrors.Count > 0 Then
                messages.AddRange(supportPositionErrors)
                messages.Add("Chưa thay đổi sơ đồ nhịp. Hãy đổi loại gối công xôn sẽ trở thành gối giữa rồi thử lại.")
                Return False
            End If
            ResizeLevels(candidate, change.Lengths.Count)
            ResizeAxisLabels(candidate, change.Lengths.Count + 1)
            clsRCB_BarSelection.Ensure_Main_Bars(candidate)
            RemoveInvalidBars(candidate)
            clsFunc_RCB.Normalize_Input(candidate)
            If Not clsRCB_StirrupLayout.Try_Rebuild_Automatic_Zones(candidate, messages) Then
                Return False
            End If
            If Not Try_Validate_Render(candidate, messages) Then
                Return False
            End If
            updated = candidate
            Return True
        Catch ex As Exception
            messages.Add("Không cập nhật được sơ đồ nhịp: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Ghi danh sách tên trục vào bản sao của mô hình, kiểm tra bằng dựng thử và chỉ trả mô hình khi số tên khớp số gối.
    ''' </summary>
    Public Shared Function Try_Update_Axis_Labels(model As cSTR_RCB_INFO, change As cSTR_RCB_AxisLabelsChange, ByRef updated As cSTR_RCB_INFO, ByRef msg_error As List(Of String)) As Boolean
        updated = Nothing
        msg_error = New List(Of String)()
        msg_error.Clear()
        If model Is Nothing OrElse model.List_Support Is Nothing Then
            msg_error.Add("Chưa có dữ liệu dầm để cập nhật tên trục.")
            Return False
        End If
        If change Is Nothing OrElse change.Labels Is Nothing Then
            msg_error.Add("Chưa có danh sách tên trục cần cập nhật.")
            Return False
        End If
        If change.Labels.Count <> model.List_Support.Count Then
            msg_error.Add("Số tên trục phải bằng số gối của dầm.")
            Return False
        End If
        Try
            Dim candidate As cSTR_RCB_INFO = clsRCB_Project.Clone_Model(model)
            If candidate Is Nothing Then
                msg_error.Add("Không sao chép được dữ liệu dầm cần cập nhật tên trục.")
                Return False
            End If
            candidate.LabelAxit = New List(Of String)()
            For Each label As String In change.Labels
                candidate.LabelAxit.Add(If(label, String.Empty).Trim())
            Next
            If Not Try_Validate_Render(candidate, msg_error) Then
                Return False
            End If
            updated = candidate
            Return True
        Catch ex As Exception
            msg_error.Add("Không cập nhật được tên trục: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Đọc một chiều dài dương theo định dạng số hỗ trợ và thêm số lần được yêu cầu vào sơ đồ nhịp; ghi lỗi nếu không đọc được.
    ''' </summary>
    Private Shared Sub AddParsedLengths(count As Integer, text As String, lengths As List(Of Decimal), messages As List(Of String))
        Dim length As Decimal
        Dim parsed As Boolean = Decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, length)
        If Not parsed Then
            parsed = Decimal.TryParse(text, NumberStyles.Number, CultureInfo.CurrentCulture, length)
        End If
        If Not parsed OrElse length <= 0 Then
            messages.Add("Chiều dài nhịp '" & text & "' phải là số lớn hơn 0.")
            Return
        End If
        For index As Integer = 1 To count
            lengths.Add(length)
        Next
    End Sub

    ''' <summary>
    ''' Đổi chiều dài nhịp và co giãn theo tỷ lệ mốc định vị, các đoạn nhấn, vị trí mặt cắt cùng phạm vi vùng đai.
    ''' </summary>
    Friend Shared Sub ResizeSpan(span As cSTR_RCB_BEAM, newLength As Decimal)
        Dim oldLength As Decimal = span.Length
        Dim ratio As Decimal = 1
        If oldLength > 0 Then
            ratio = newLength / oldLength
        End If
        span.Length = newLength
        If span.RoofProfile IsNot Nothing Then span.RoofProfile.PeakDistance *= ratio
        If span.List_Profile IsNot Nothing Then
            For Each profile As cSTR_RCB_Profile In span.List_Profile
                profile.ReferencePoint *= ratio
                profile.StartPoint *= ratio
                profile.EndPoint *= ratio
            Next
        End If
        If span.SectionStations IsNot Nothing Then
            For Each station As cSTR_RCB_Section_Station In span.SectionStations
                station.Distance *= ratio
            Next
        End If
        If span.SubPoints IsNot Nothing Then
            For Each subPoint As cSTR_RCB_SubPoint In span.SubPoints
                subPoint.X *= ratio
            Next
        End If
        If span.StirrupZones IsNot Nothing Then
            For Each zone As cSTR_RCB_Stirrup_Zone In span.StirrupZones
                zone.StartDistance *= ratio
                zone.EndDistance *= ratio
            Next
        End If
    End Sub

    ''' <summary>
    ''' Co giãn khoảng cách của các nút thép nằm trong nhịp đang thay đổi chiều dài.
    ''' </summary>
    Private Shared Sub ResizeBarStations(candidate As cSTR_RCB_INFO, spanIndex As Integer, oldLength As Decimal, newLength As Decimal)
        If candidate.Design Is Nothing OrElse oldLength <= 0 Then
            Return
        End If
        Dim ratio As Decimal = newLength / oldLength
        For Each bar As cSTR_Beam_Bar_Info In candidate.Design
            ResizeBarNode(bar.SNode, spanIndex, ratio)
            ResizeBarNode(bar.ENode, spanIndex, ratio)
        Next
    End Sub

    ''' <summary>
    ''' Nhân khoảng cách của nút với tỷ lệ chiều dài khi nút được xác định bằng vị trí trong nhịp đang sửa.
    ''' </summary>
    Private Shared Sub ResizeBarNode(node As cSTR_Beam_Bar_Node, spanIndex As Integer, ratio As Decimal)
        If node Is Nothing OrElse Not node.IsSpanStation OrElse node.SpanIndex <> spanIndex Then
            Return
        End If
        node.Distance *= ratio
    End Sub

    ''' <summary>
    ''' Lấy mã nhịp mới lớn hơn mã lớn nhất hiện có để bổ sung nhịp mà không trùng định danh.
    ''' </summary>
    Private Shared Function GetNextSpanId(spans As List(Of cSTR_RCB_BEAM)) As Integer
        Return spans.Max(Function(span) span.id) + 1
    End Function

    ''' <summary>
    ''' Đồng bộ số gối với số nhịp, tạo gối mẫu khi cần và sao chép gối cuối để bổ sung các gối mới.
    ''' </summary>
    Private Shared Sub ResizeSupports(candidate As cSTR_RCB_INFO, requiredCount As Integer)
        If candidate.List_Support Is Nothing Then
            candidate.List_Support = New List(Of cSTR_RCB_SUPPORT)()
        End If
        If candidate.List_Support.Count = 0 Then
            Dim support As New cSTR_RCB_SUPPORT()
            support.id = 0
            support.type = ENUM_BeamSupportType.COLUMN
            support.section = New cSTR_RCB_Section_Info()
            support.section.B = 300
            support.section.H = 900
            support.section.Dx = 150
            candidate.List_Support.Add(support)
        End If
        While candidate.List_Support.Count < requiredCount
            Dim support As cSTR_RCB_SUPPORT = JSON_Make_Copy(candidate.List_Support(candidate.List_Support.Count - 1))
            support.id = candidate.List_Support.Max(Function(item) item.id) + 1
            candidate.List_Support.Add(support)
        End While
        If candidate.List_Support.Count > requiredCount Then
            candidate.List_Support.RemoveRange(requiredCount, candidate.List_Support.Count - requiredCount)
        End If
    End Sub

    ''' <summary>
    ''' Bổ sung hoặc cắt danh sách cao độ theo số nhịp, dùng cao độ cuối hiện có cho các nhịp mới.
    ''' </summary>
    Private Shared Sub ResizeLevels(candidate As cSTR_RCB_INFO, requiredCount As Integer)
        If candidate.Level Is Nothing Then
            candidate.Level = New List(Of String)()
        End If
        Dim defaultLevel As String = "+0.000"
        If candidate.Level.Count > 0 Then
            defaultLevel = candidate.Level(candidate.Level.Count - 1)
        End If
        While candidate.Level.Count < requiredCount
            candidate.Level.Add(defaultLevel)
        End While
        If candidate.Level.Count > requiredCount Then
            candidate.Level.RemoveRange(requiredCount, candidate.Level.Count - requiredCount)
        End If
    End Sub

    ''' <summary>
    ''' Đồng bộ số Tên trục với số gối; trục mới để trống để không dùng ID trục làm Tên trục.
    ''' </summary>
    Private Shared Sub ResizeAxisLabels(candidate As cSTR_RCB_INFO, requiredCount As Integer)
        If candidate.LabelAxit Is Nothing Then
            candidate.LabelAxit = New List(Of String)()
        End If
        While candidate.LabelAxit.Count < requiredCount
            candidate.LabelAxit.Add(String.Empty)
        End While
        If candidate.LabelAxit.Count > requiredCount Then
            candidate.LabelAxit.RemoveRange(requiredCount, candidate.LabelAxit.Count - requiredCount)
        End If
    End Sub

    ''' <summary>
    ''' Loại các thanh có nút không còn thuộc phạm vi nhịp hoặc gối sau khi thay đổi số nhịp của dầm.
    ''' </summary>
    Private Shared Sub RemoveInvalidBars(candidate As cSTR_RCB_INFO)
        If candidate.Design Is Nothing Then
            candidate.Design = New List(Of cSTR_Beam_Bar_Info)()
            Return
        End If
        Dim spanCount As Integer = candidate.List_Beam.Count
        candidate.Design.RemoveAll(Function(bar) Not IsBarNodeValid(bar.SNode, spanCount) OrElse Not IsBarNodeValid(bar.ENode, spanCount))
    End Sub

    ''' <summary>
    ''' Kiểm tra nút còn tham chiếu tới nhịp hoặc gối thuộc sơ đồ hiện tại hay không.
    ''' </summary>
    Private Shared Function IsBarNodeValid(node As cSTR_Beam_Bar_Node, spanCount As Integer) As Boolean
        If node Is Nothing Then
            Return False
        End If
        If node.IsSpanStation Then
            Return node.SpanIndex >= 0 AndAlso node.SpanIndex < spanCount
        End If
        Return node.ID >= 0 AndAlso node.ID <= spanCount
    End Function

    ''' <summary>
    ''' Kiểm tra biên profile tùy chỉnh rồi dựng thử ứng viên, thu lỗi và khôi phục ngữ cảnh dựng hình chung trong khối kết thúc.
    ''' </summary>
    Private Shared Function Try_Validate_Render(candidate As cSTR_RCB_INFO, ByRef messages As List(Of String)) As Boolean
        If Not clsRCB_Type1Profiles.Validate_Profiles(candidate, messages) Then
            Return False
        End If
        Dim previousBeam = SYS_ConfigBeam
        Dim previousDrawing = molRender.Data_Object
        Dim previousSectionDrawing = molRender.Section_Data_Object
        Dim previousBeamRegions = molRender.List_Region_Beam
        Dim previousSupportRegions = molRender.List_Region_Support
        Dim previousTopSegments = molRender.List_Segment_Top
        Dim previousBottomSegments = molRender.List_Segment_Bottom
        Dim previousRenderedBars = molRender.List_Beam_Rebar_Rendered
        Dim previousTextHeight = molRender.TextHeight_MID
        Dim previousObjectId = id_object
        Try
            molRender.Data_Object = New KCS_DrawingObjectData()
            molRender.Section_Data_Object = New KCS_DrawingObjectData()
            molRender.List_Region_Beam = New List(Of List(Of cSTR_Point))()
            molRender.List_Region_Support = New List(Of List(Of cSTR_Point))()
            molRender.List_Segment_Top = New List(Of cSTR_RCB_Segment)()
            molRender.List_Segment_Bottom = New List(Of cSTR_RCB_Segment)()
            molRender.List_Beam_Rebar_Rendered = New List(Of cSTR_Beam_Bar_Rendered_Info)()
            Dim drawing As KCS_DrawingObjectData = Nothing
            Return clsRCB_DesignerRender.Try_RCB_Render(candidate, drawing, messages)
        Finally
            SYS_ConfigBeam = previousBeam
            molRender.Data_Object = previousDrawing
            molRender.Section_Data_Object = previousSectionDrawing
            molRender.List_Region_Beam = previousBeamRegions
            molRender.List_Region_Support = previousSupportRegions
            molRender.List_Segment_Top = previousTopSegments
            molRender.List_Segment_Bottom = previousBottomSegments
            molRender.List_Beam_Rebar_Rendered = previousRenderedBars
            molRender.TextHeight_MID = previousTextHeight
            id_object = previousObjectId
        End Try
    End Function

End Class
