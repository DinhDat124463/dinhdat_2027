Imports System.Globalization
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR
Imports Newtonsoft.Json.Linq

''' <summary>Lưu/khôi phục bản dựng hợp lệ bằng serializer native hiện có; cache lỗi hoặc không khớp chỉ làm mất hit, không thay model.</summary>
Public NotInheritable Class clsRCB_SavedDrawing
    ''' <summary>Đóng gói nguồn native đã kiểm tra, bỏ preview khai triển để tránh lưu trùng; lỗi trả qua msg_error trước khi ghi tệp dự án.</summary>
    Public Shared Function Try_Create(beam As cSTR_Beam, settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, rendered As cSTR_RCB_RenderResult, ByRef saved As cSTR_RCB_SavedDrawing, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        saved = Nothing
        Try
            If rendered Is Nothing OrElse rendered.Drawing Is Nothing OrElse rendered.Drawing.Count = 0 OrElse rendered.RenderedModel Is Nothing OrElse rendered.RenderMarks Is Nothing Then Throw New InvalidOperationException("Bản dựng dầm chưa đầy đủ để lưu snapshot.")
            Dim native As New cSTR_RCB_RenderResult With {
                .Drawing = rendered.Drawing, .Sections = rendered.Sections, .RenderedModel = rendered.RenderedModel,
                .RenderedBars = rendered.RenderedBars, .BeamRegions = rendered.BeamRegions, .SupportRegions = rendered.SupportRegions,
                .TopSegments = rendered.TopSegments, .BottomSegments = rendered.BottomSegments, .RenderMarks = rendered.RenderMarks}
            Dim cache As New clsRCB_PreviewCache()
            Dim floor As New cSTR_Floor With {.id = 0}
            floor.Beams.Add(beam)
            SyncLock clsFunc_RCB.Render_Lock
                Using context As New clsRCB_RenderContext(settings, notes)
                    If Not cache.Try_Prepare_Beam(floor, beam, native, msg_error) Then Return False
                End Using
            End SyncLock
            Dim entry = cache.Get_Beam_Entries(floor)("0:" & beam.id.ToString(CultureInfo.InvariantCulture))
            Dim payload = clsRCB_SplitWire.Write(entry)
            saved = New cSTR_RCB_SavedDrawing With {.RendererVersion = Get_Renderer_Version(), .SourceKey = Get_Source_Key(beam, settings, notes), .Payload = payload, .PayloadHash = kcs_common.clsFunc.md5(payload)}
            Return True
        Catch ex As Exception
            msg_error.Add("Không lưu được snapshot bản vẽ: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Chỉ nhận snapshot đầy đủ còn khớp; file cũ, cache hỏng hoặc môi trường khác trả False để caller dựng và kiểm tra lại.</summary>
    Public Shared Function Try_Read(beam As cSTR_Beam, settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile, ByRef rendered As cSTR_RCB_RenderResult, Optional ByRef entry As cSTR_RCB_PreviewCacheEntry = Nothing) As Boolean
        rendered = Nothing
        entry = Nothing
        Try
            Dim saved = beam.SavedDrawing
            If saved Is Nothing OrElse saved.RendererVersion <> Get_Renderer_Version() Then Return False
            If saved.SourceKey <> Get_Source_Key(beam, settings, notes) Then Return False
            If String.IsNullOrEmpty(saved.Payload) OrElse saved.PayloadHash <> kcs_common.clsFunc.md5(saved.Payload) Then Return False
            Dim restored = clsRCB_SplitWire.Read(Of cSTR_RCB_PreviewCacheEntry)(saved.Payload)
            If restored Is Nothing OrElse restored.Drawing Is Nothing OrElse restored.Drawing.Count = 0 OrElse restored.Bounds.IsEmpty Then Return False
            Dim candidate = restored.DesignerResult
            If candidate Is Nothing OrElse candidate.Drawing Is Nothing OrElse candidate.Drawing.Count = 0 OrElse candidate.Sections Is Nothing OrElse candidate.RenderedModel Is Nothing OrElse candidate.RenderMarks Is Nothing Then Return False
            rendered = candidate
            entry = restored
            Return True
        Catch
            Return False
        End Try
    End Function

    ''' <summary>Chữ ký ổn định của các DLL renderer; không phụ thuộc đường dẫn cài đặt hoặc thời gian tệp.</summary>
    Private Shared Function Get_Renderer_Version() As String
        Return "1|" & GetType(clsRCB_SavedDrawing).Assembly.ManifestModule.ModuleVersionId.ToString() & "|" & GetType(KCS_DrawingObjectData).Assembly.ManifestModule.ModuleVersionId.ToString() & "|" & GetType(cSTR_Point).Assembly.ManifestModule.ModuleVersionId.ToString()
    End Function

    ''' <summary>Dùng API cấu hình hiện có, bỏ cache cấu tạo phụ được sinh khi lưu; không đưa snapshot hoặc trạng thái chọn/viewport vào khóa.</summary>
    Private Shared Function Get_Source_Key(beam As cSTR_Beam, settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile) As String
        Dim model = JObject.FromObject(beam.Model)
        model.Remove("MiddleStirrups")
        model.Remove("HangerBars")
        model.Remove(NameOf(cSTR_RCB_INFO.LongitudinalPresentationIsManual))
        Dim normalizedSettings = kcs_common.clsFunc_JSON.JSON_Make_Copy(settings)
        normalizedSettings.Normalize()
        Dim configuration = JObject.FromObject(normalizedSettings)
        configuration.Remove("ShowSectionPreview")
        Dim misc = TryCast(configuration("Misc"), JObject)
        If misc IsNot Nothing Then misc.Remove("UseDarkTheme")
        Dim source As New JObject From {
            {"Id", beam.id}, {"Name", beam.Name}, {"Quantity", beam.Quantity}, {"Model", model},
            {"Settings", configuration}, {"Notes", JObject.FromObject(notes)},
            {"Common", JObject.FromObject(clsRCB_PreviewCache.Get_Common_Config_Key())},
            {"Culture", CultureInfo.CurrentCulture.Name}, {"NumberFormat", JObject.FromObject(CultureInfo.CurrentCulture.NumberFormat)},
            {"UICulture", CultureInfo.CurrentUICulture.Name}, {"Language", CInt(kcs_common.clsSYS_VAR.SYS_Language)},
            {"TextWidth", kcs_common.clsSYS_VAR.SYS_CAD_TextWF},
            {"BendingRadius", kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_BendingRadius},
            {"BarOffset", kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Bar_Offset},
            {"SectionSymbolLength", kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_SectionSymbol_Lenght},
            {"PlanScale", kcs_common.clsSYS_TYPE.SYS_Detailing_Config.DrawScale_Plan}}
        Return kcs_common.clsFunc.md5(source.ToString(Newtonsoft.Json.Formatting.None))
    End Function
End Class
