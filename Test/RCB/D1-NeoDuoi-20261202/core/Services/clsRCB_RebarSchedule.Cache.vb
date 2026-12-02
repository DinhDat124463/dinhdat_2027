Imports System.Globalization
Imports kcs_common.clsSYS_TYPE
Imports kcs_common.KCS_CTK_FileService
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

Partial Public NotInheritable Class clsRCB_RebarSchedule
    ''' <summary>Chữ ký đầu vào thống kê; loại bản thống kê, màu giao diện và bản chụp thép dẫn xuất để không tự vô hiệu hóa sau lưu.</summary>
    Public Shared Function Get_Schedule_Key(beam As cSTR_Beam, settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, commonConfig As String) As String
        Dim source = JObject.FromObject(New With {beam.id, beam.Name, beam.Quantity, beam.Model, beam.RBSInput})
        source.Property(NameOf(beam.RBSInput)).Replace(New JProperty("RbsInput", source(NameOf(beam.RBSInput)).DeepClone()))
        Dim model = TryCast(source("Model"), JObject)
        If model IsNot Nothing Then
            model.Remove("MiddleStirrups")
            model.Remove("HangerBars")
            model.Remove(NameOf(cSTR_RCB_INFO.LongitudinalPresentationIsManual))
        End If
        Dim config = JObject.FromObject(settings)
        config.Remove("ShowSectionPreview")
        Dim misc = TryCast(config("Misc"), JObject)
        If misc IsNot Nothing Then misc.Remove("UseDarkTheme")
        Dim normalizedCommon = clsRCB_PreviewCache.Get_Common_Config_Key(commonConfig)
        Dim environment As New cSTR_RCB_ScheduleRequest()
        Return kcs_common.clsFunc.md5(JsonConvert.SerializeObject(New Object() {
            2, source, config, notes, normalizedCommon, CultureInfo.CurrentCulture.Name,
            environment.TextWidthFactor, environment.BarBendingRadius, environment.BarOffset,
            environment.SectionSymbolLength, environment.PlanDrawScale, environment.DrawingScale}))
    End Function

    ''' <summary>Kiểm tra bản thống kê đã lưu khớp đầu vào, đủ dữ liệu hình và phiên bản hiện hành.</summary>
    Public Shared Function Has_Schedule(beam As cSTR_Beam, sourceKey As String) As Boolean
        Dim cache = beam.Schedule
        Return cache IsNot Nothing AndAlso cache.Version = 1 AndAlso cache.SourceKey = sourceKey AndAlso cache.Rows IsNot Nothing AndAlso cache.Rows.Count > 0 AndAlso cache.Drawing IsNot Nothing AndAlso cache.Drawing.Count > 0 AndAlso cache.BodyDrawing IsNot Nothing AndAlso cache.BodyDrawing.Count > 0
    End Function

    ''' <summary>Thu dữ liệu và dựng hai dạng bảng từ một lượt render; chỉ trả kết quả hoàn chỉnh, không sửa dầm hoặc cấu hình caller.</summary>
    Public Shared Function Build_Schedule(request As cSTR_RCB_ScheduleRequest, Optional itemProgress As Action(Of String, String, String) = Nothing) As cSTR_RCB_ScheduleResponse
        Dim response As New cSTR_RCB_ScheduleResponse()
        If request Is Nothing OrElse request.Beam Is Nothing OrElse request.Settings Is Nothing OrElse request.Notes Is Nothing Then
            response.msg_error.Add("Chưa đủ dữ liệu để lập thống kê dầm.")
            Return response
        End If
        SyncLock clsFunc_RCB.Render_Lock
            Try
                Using context As New clsRCB_RenderContext(request.Settings, request.Notes, request.CommonConfig, request)
                    Dim rendered As cSTR_RCB_RenderResult = Nothing
                    If Not Try_Render_Floor_Ex_Render_Beam(request.Beam, request.Notes, rendered, response.msg_error) Then Return response
                    Dim cache As New cSTR_RCB_BeamSchedule With {.SourceKey = request.SourceKey}
                    Dim paths As New Dictionary(Of cSTR_CTK_Info, List(Of cSTR_Point))()
                    Dim rows As List(Of cSTR_CTK_Info) = Nothing
                    If Not Try_Collect_Ex_Rows(rendered, request.Settings, rows, paths, response.msg_error) Then Return response
                    cache.Rows = rows
                    For Each row In rows
                        cache.Paths.Add(paths(row))
                    Next
                    Dim drawing As KCS_DrawingObjectData = Nothing
                    Dim nextTop As Decimal
                    If Not Try_Render_Ex_Table(rendered, request.Beam.Name, request.Beam.Quantity, request.Settings, New cSTR_Point(0, 0), drawing, response.msg_error, nextTop, True, rows, paths, itemProgress) Then Return response
                    If itemProgress IsNot Nothing Then itemProgress(rows.Last().label, String.Empty, String.Empty)
                    cache.Drawing = Write_Schedule_Drawing(drawing)
                    cache.NextTop = nextTop
                    If Not Try_Render_Ex_Table(rendered, request.Beam.Name, request.Beam.Quantity, request.Settings, New cSTR_Point(0, 0), drawing, response.msg_error, nextTop, False, rows, paths) Then Return response
                    cache.BodyDrawing = Write_Schedule_Drawing(drawing)
                    cache.BodyNextTop = nextTop
                    response.Schedule = cache
                End Using
            Catch ex As Exception
                response.msg_error.Add("Không lập được thống kê dầm: " & ex.Message)
                response.Schedule = Nothing
            End Try
        End SyncLock
        Return response
    End Function

    ''' <summary>Dựng nguồn dầm RCB/RBS bằng đúng lõi hiện có cho cả bảng trực tiếp và bảng lưu; dữ liệu render chỉ sống trong ngữ cảnh caller.</summary>
    Private Shared Function Try_Render_Floor_Ex_Render_Beam(beam As cSTR_Beam, notes As cSTR_RBS_NoteSettingsFile, ByRef rendered As cSTR_RCB_RenderResult, msg_error As List(Of String)) As Boolean
        rendered = Nothing
        If beam Is Nothing OrElse (beam.Model Is Nothing AndAlso beam.RBSInput Is Nothing) Then
            msg_error.Add("Chưa có dữ liệu dầm để thống kê.")
            Return False
        End If
        If beam.RBSInput IsNot Nothing Then
            Dim input = JsonConvert.DeserializeObject(Of cSTR_RBS_Section_Info)(JsonConvert.SerializeObject(beam.RBSInput))
            input.Label = beam.Name
            input.Quantity = beam.Quantity
            Dim sectionResult As cSTR_RBS_RenderResult = Nothing
            Dim sectionErrors As New List(Of String)()
            If Not clsFunc_RBS.Try_Render(input, notes, sectionResult, sectionErrors) Then
                msg_error.Add("Dầm " & beam.Name & ": " & String.Join(Environment.NewLine, sectionErrors))
                Return False
            End If
            rendered = New cSTR_RCB_RenderResult With {.RBSSchedule = sectionResult.ScheduleRows}
        Else
            Dim model = clsRCB_Project.Clone_Model(beam.Model)
            Dim drawing As KCS_DrawingObjectData = Nothing
            Dim beamErrors As List(Of String) = Nothing
            If Not clsFunc_RCB.Try_RCB_Render(model, drawing, beamErrors) Then
                msg_error.Add("Dầm " & beam.Name & ": " & String.Join(Environment.NewLine, beamErrors))
                Return False
            End If
            rendered = New cSTR_RCB_RenderResult With {.RenderedModel = model, .RenderedBars = molRender.List_Beam_Rebar_Rendered, .BeamRegions = molRender.List_Region_Beam}
        End If
        Return True
    End Function

    ''' <summary>Ghi primitive thuần dữ liệu với nhãn loại đóng; không dùng TypeNameHandling từ tệp dự án.</summary>
    Private Shared Function Write_Schedule_Drawing(drawing As KCS_DrawingObjectData) As JArray
        Dim result As New JArray()
        For Each item In drawing
            Dim kind As String
            If TypeOf item Is cSTR_DrawingLine Then
                kind = "Line"
            ElseIf TypeOf item Is cSTR_DrawingText Then
                kind = "Text"
            ElseIf TypeOf item Is cSTR_DrawingPolyline Then
                kind = "Polyline"
            Else
                Throw New InvalidOperationException("Primitive thống kê chưa hỗ trợ lưu: " & item.GetType().Name)
            End If
            result.Add(New JObject(New JProperty("Kind", kind), New JProperty("Data", JObject.FromObject(item))))
        Next
        Return result
    End Function

    ''' <summary>Đọc bảng theo ba kiểu primitive được cho phép; dữ liệu lỗi báo cho caller, không trả bản vẽ một phần.</summary>
    Private Shared Function Read_Schedule_Drawing(source As JArray) As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        For Each token As JObject In source
            Select Case token.Value(Of String)("Kind")
                Case "Line"
                    drawing.Add(token("Data").ToObject(Of cSTR_DrawingLine)())
                Case "Text"
                    drawing.Add(token("Data").ToObject(Of cSTR_DrawingText)())
                Case "Polyline"
                    drawing.Add(token("Data").ToObject(Of cSTR_DrawingPolyline)())
                Case Else
                    Throw New InvalidOperationException("Bảng lưu chứa primitive không được hỗ trợ.")
            End Select
        Next
        Return drawing
    End Function

    ''' <summary>Ghép bảng lưu đầy đủ tên cấu kiện và tiêu đề; giữ chữ ký công khai cho các caller xuất bản vẽ hiện có.</summary>
    Public Shared Function Try_Combine_Schedules(floor As cSTR_Floor, keys As IDictionary(Of cSTR_Beam, String), ByRef result As KCS_DrawingObjectData, msg_error As List(Of String)) As Boolean
        Return Try_Combine_Schedules(floor, keys, result, msg_error, Nothing)
    End Function

    ''' <summary>Ghép bảng lưu với một header chung; Main truyền thiết lập để dựng bản xem bỏ tiêu đề/cột cấu kiện từ bản sao các dòng đã thu, không sửa cache hoặc bảng xuất.</summary>
    Public Shared Function Try_Combine_Schedules(floor As cSTR_Floor, keys As IDictionary(Of cSTR_Beam, String), ByRef result As KCS_DrawingObjectData, msg_error As List(Of String), mainPreviewSettings As cSTR_Config_Settings) As Boolean
        result = Nothing
        msg_error.Clear()
        Try
            Dim candidate As New KCS_DrawingObjectData()
            Dim nextTop As Decimal = 0D
            For Each beam In floor.Beams
                If Not keys.ContainsKey(beam) OrElse Not Has_Schedule(beam, keys(beam)) Then
                    msg_error.Add("Đang chờ cập nhật thống kê dầm " & beam.Name & ".")
                    Return False
                End If
                Dim cache = beam.Schedule
                Dim group As KCS_DrawingObjectData = Nothing
                Dim bottom As Decimal = 0D
                If mainPreviewSettings IsNot Nothing Then
                    Dim rows = JsonConvert.DeserializeObject(Of List(Of cSTR_CTK_Info))(JsonConvert.SerializeObject(cache.Rows))
                    If cache.Paths Is Nothing OrElse cache.Paths.Count <> rows.Count Then Throw New InvalidOperationException("Dữ liệu hình thanh thống kê không khớp các dòng đã lưu.")
                    Dim paths As New Dictionary(Of cSTR_CTK_Info, List(Of cSTR_Point))()
                    For index As Integer = 0 To rows.Count - 1
                        paths.Add(rows(index), cache.Paths(index))
                    Next
                    SyncLock clsFunc_RCB.Render_Lock
                        If Not Try_Render_Ex_Table(Nothing, beam.Name, beam.Quantity, mainPreviewSettings, New cSTR_Point(0, 0), group, msg_error, bottom, candidate.Count = 0, rows, paths, mainPreview:=True) Then Return False
                    End SyncLock
                ElseIf candidate.Count = 0 Then
                    group = Read_Schedule_Drawing(cache.Drawing)
                    bottom = cache.NextTop
                Else
                    group = Read_Schedule_Drawing(cache.BodyDrawing)
                    bottom = cache.BodyNextTop
                End If
                group = clsRCB_DrawingXData.Copy_Drawing(group, New cSTR_Point(0, nextTop))
                clsRCB_DrawingXData.Set_Beam_Owner(group, beam.id, beam.Name, floor.id)
                candidate.AddRange(group)
                nextTop += bottom
            Next
            result = candidate
            Return True
        Catch ex As Exception
            msg_error.Add("Không đọc được bảng thống kê đã lưu: " & ex.Message)
            Return False
        End Try
    End Function
End Class
