Imports System.Globalization
Imports System.IO
Imports System.Windows
Imports kcs_common
Imports kcs_common.clsSYS_DATA_Tag
Imports kcs_common.clsSYS_VAR
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

''' <summary>Giữ kết quả dựng Main theo từng dầm và bản ghép tầng trong phiên hiện tại; phát hiện cả thay đổi tại chỗ của model và chỉ công bố một lượt cache khi dựng thành công.</summary>
Public NotInheritable Class clsRCB_PreviewCache
    ''' <summary>Mẫu số khung tên của dự án đang xem. Giá trị 0 dùng thiết lập chia dầm hiện hành.</summary>
    Friend Property TitleFrameScale As Integer

    ''' <summary>Cache nội dung dầm trước khi dịch theo hàng tầng, khóa ID tầng:ID dầm; chỉ giữ phiên bản được dựng thành công gần nhất.</summary>
    Private ReadOnly _beamDrawings As New Dictionary(Of String, cSTR_RCB_PreviewCacheEntry)(StringComparer.Ordinal)
    ''' <summary>Cache bản ghép toàn tầng hoặc một dầm kèm đầu tầng; khóa chế độ cố định để thay thứ tự/số dầm không tích lũy bản ghép cũ.</summary>
    Private ReadOnly _floorDrawings As New Dictionary(Of String, cSTR_RCB_PreviewCacheEntry)(StringComparer.Ordinal)
    ''' <summary>Tra primitive/bounds bằng chính tham chiếu bản vẽ đã nhận, không đo hoặc khai triển DIM lại khi chuyển preview.</summary>
    Private ReadOnly _drawingEntries As New Dictionary(Of KCS_DrawingObjectData, cSTR_RCB_PreviewCacheEntry)()

    ''' <summary>Xóa toàn bộ bản chụp khi Main thay dự án hoặc kết thúc phiên; không thay model hay dữ liệu renderer dùng chung.</summary>
    Public Sub Clear()
        _beamDrawings.Clear()
        _floorDrawings.Clear()
        _drawingEntries.Clear()
    End Sub

    ''' <summary>Tạo cache để chuẩn bị một lô riêng. Các bản dựng đã nhận được chia sẻ chỉ đọc, còn các bảng tra được cập nhật độc lập.</summary>
    Friend Function Create_Staging_Copy() As clsRCB_PreviewCache
        Dim staged As New clsRCB_PreviewCache With {.TitleFrameScale = TitleFrameScale}
        For Each entry In _beamDrawings
            staged._beamDrawings.Add(entry.Key, entry.Value)
        Next
        For Each entry In _floorDrawings
            staged._floorDrawings.Add(entry.Key, entry.Value)
        Next
        For Each entry In _drawingEntries
            staged._drawingEntries.Add(entry.Key, entry.Value)
        Next
        Return staged
    End Function

    ''' <summary>Lấy snapshot Designer còn hợp lệ cho dầm đầy đủ chỉ đổi tên/SL; dầm thiếu snapshot hoặc RBS đổi thông tin cần dựng lại.</summary>
    Friend Function Try_Get_Metadata_Edit_Preview_Sources(source As cSTR_Floor, candidate As cSTR_Floor, ByRef prepared As Dictionary(Of cSTR_Beam, cSTR_RCB_RenderResult), ByRef missing As List(Of cSTR_Beam), msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        missing = Nothing
        prepared = Nothing
        Dim sourceKeys As Dictionary(Of cSTR_Beam, String) = Nothing
        Dim candidateKeys As Dictionary(Of cSTR_Beam, String) = Nothing
        Dim cacheKey As String = Nothing
        If Try_Render_Ex_Get_Request_Key(source, sourceKeys, cacheKey, msg_error) Is Nothing Then Return False
        If Try_Render_Ex_Get_Request_Key(candidate, candidateKeys, cacheKey, msg_error) Is Nothing Then Return False
        missing = New List(Of cSTR_Beam)()
        prepared = New Dictionary(Of cSTR_Beam, cSTR_RCB_RenderResult)()
        Dim originalBeams = source.Beams.ToDictionary(Function(beam) beam.id)
        For Each beam In candidate.Beams
            Dim entry As cSTR_RCB_PreviewCacheEntry = Nothing
            If Try_Render_Ex_Get_Beam(candidate.id, beam.id, candidateKeys(beam), entry) Then Continue For
            Dim original As cSTR_Beam = Nothing
            If beam.RBSInput Is Nothing AndAlso originalBeams.TryGetValue(beam.id, original) AndAlso original.RBSInput Is Nothing AndAlso original.Model Is beam.Model AndAlso
                Try_Render_Ex_Get_Beam(source.id, original.id, sourceKeys(original), entry) AndAlso entry.DesignerResult IsNot Nothing Then
                prepared.Add(beam, entry.DesignerResult)
            Else
                missing.Add(beam)
            End If
        Next
        Return True
    End Function

    ''' <summary>Trả bản ghép đã có nếu toàn bộ chữ ký khớp; nếu thay dữ liệu chỉ dựng các dầm thiếu/hết hiệu lực rồi ghép lại. Lỗi không thay cache đã nhận trước đó.</summary>
    Public Function Try_Render(floor As cSTR_Floor, ByRef result As KCS_DrawingObjectData, ByRef msg_error As List(Of String), Optional progressCallback As Action(Of String, Integer, Integer) = Nothing) As Boolean
        Return Try_Render_Preview(floor, result, msg_error, progressCallback, Nothing)
    End Function

    ''' <summary>Trả phần hình lỗi qua callback chỉ dành cho View hoặc worker preview; cache và kết quả hợp lệ giữ đường nhận riêng.</summary>
    Public Function Try_Render_Preview(floor As cSTR_Floor, ByRef result As KCS_DrawingObjectData, ByRef msg_error As List(Of String), progressCallback As Action(Of String, Integer, Integer), captureDiagnostic As Action(Of KCS_DrawingObjectData)) As Boolean
        Return Try_Render_Preview_Ex_With_Prepared(floor, result, msg_error, progressCallback, captureDiagnostic, Nothing)
    End Function

    ''' <summary>Ghép cả tầng từ cache còn hợp lệ, snapshot Designer và dầm đã dựng lại; cập nhật cache sau khi ghép thành công.</summary>
    Friend Function Try_Render_With_Prepared(floor As cSTR_Floor, prepared As Dictionary(Of cSTR_Beam, cSTR_RCB_RenderResult), ByRef result As KCS_DrawingObjectData, ByRef msg_error As List(Of String)) As Boolean
        Return Try_Render_Preview_Ex_With_Prepared(floor, result, msg_error, Nothing, Nothing, prepared)
    End Function

    ''' <summary>Dùng cùng đường ghép và tạo cache cho preview thường, chẩn đoán và bản dựng đã chuẩn bị.</summary>
    Private Function Try_Render_Preview_Ex_With_Prepared(floor As cSTR_Floor, ByRef result As KCS_DrawingObjectData, ByRef msg_error As List(Of String), progressCallback As Action(Of String, Integer, Integer), captureDiagnostic As Action(Of KCS_DrawingObjectData), prepared As Dictionary(Of cSTR_Beam, cSTR_RCB_RenderResult)) As Boolean
        result = New KCS_DrawingObjectData()
        msg_error = New List(Of String)()
        Try
            Dim beamKeys As Dictionary(Of cSTR_Beam, String) = Nothing
            Dim cacheKey As String = Nothing
            Dim sourceKey As String = Try_Render_Ex_Get_Request_Key(floor, beamKeys, cacheKey, msg_error)
            If sourceKey Is Nothing Then Return False
            Dim accepted As cSTR_RCB_PreviewCacheEntry = Nothing
            If _floorDrawings.TryGetValue(cacheKey, accepted) AndAlso accepted.SourceKey = sourceKey Then
                result = accepted.Drawing
                Return True
            End If
            Dim pending As New Dictionary(Of String, cSTR_RCB_PreviewCacheEntry)(StringComparer.Ordinal)
            Dim drawing As KCS_DrawingObjectData = Nothing
            If prepared Is Nothing OrElse prepared.Count = 0 Then
                If Not clsRCB_PreviewRenderer.Try_Render_Ex_With_Cache(floor, drawing, msg_error, progressCallback, Me, beamKeys, pending, captureDiagnostic) Then Return False
            Else
                If Not clsRCB_PreviewRenderer.Try_Render_Ex_With_Prepared(floor, drawing, msg_error, progressCallback, Me, beamKeys, pending, prepared) Then Return False
            End If
            Dim entry = Try_Render_Ex_Create_Entry(sourceKey, drawing)
            Try_Render_Ex_Store_Entry(cacheKey, entry, pending)
            result = entry.Drawing
            Return True
        Catch ex As Exception
            msg_error.Add("Không dựng được bản xem trước: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Chuẩn bị đầy đủ primitive, bounds chữ/DIM và vùng chọn từ cùng bản ghép; chỉ đo trong lượt tạo cache mới.</summary>
    Private Function Try_Render_Ex_Create_Entry(sourceKey As String, drawing As KCS_DrawingObjectData) As cSTR_RCB_PreviewCacheEntry
        Dim preview = clsRCB_DrawingXData.Create_Preview_Drawing(drawing)
        Return New cSTR_RCB_PreviewCacheEntry With {
            .SourceKey = sourceKey, .Drawing = drawing, .PreviewDrawing = preview,
            .Bounds = clsRCB_PreviewRenderer.Get_Preview_Bounds(preview),
            .PrimitiveBounds = preview.Select(Function(item) clsRCB_TextMeasure.Get_Bounds(item)).ToList(),
            .Regions = Get_Region_Bounds_Ex_Collect(preview)}
    End Function

    ''' <summary>Thay bản ghép và các dầm cục bộ sau khi toàn bộ bước dựng/đo thành công; bỏ tra cứu bản ghép cũ.</summary>
    Private Sub Try_Render_Ex_Store_Entry(cacheKey As String, entry As cSTR_RCB_PreviewCacheEntry, pending As IDictionary(Of String, cSTR_RCB_PreviewCacheEntry))
        Dim previous As cSTR_RCB_PreviewCacheEntry = Nothing
        If _floorDrawings.TryGetValue(cacheKey, previous) Then _drawingEntries.Remove(previous.Drawing)
        If pending IsNot Nothing Then
            For Each beam In pending
                _beamDrawings(beam.Key) = beam.Value
            Next
        End If
        _floorDrawings(cacheKey) = entry
        _drawingEntries(entry.Drawing) = entry
    End Sub

    ''' <summary>Kiểm tra bản ghép hiện tại đã có đúng nguồn/thiết lập để Main bỏ trạng thái chờ thừa; không dựng bản vẽ hoặc thay cache.</summary>
    Public Function Is_Cached(floor As cSTR_Floor) As Boolean
        Dim msg_error As New List(Of String)()
        Try
            Dim beamKeys As Dictionary(Of cSTR_Beam, String) = Nothing
            Dim cacheKey As String = Nothing
            Dim sourceKey As String = Try_Render_Ex_Get_Request_Key(floor, beamKeys, cacheKey, msg_error)
            If sourceKey Is Nothing Then Return False
            Dim entry As cSTR_RCB_PreviewCacheEntry = Nothing
            Return _floorDrawings.TryGetValue(cacheKey, entry) AndAlso entry.SourceKey = sourceKey
        Catch
            Return False
        End Try
    End Function

    ''' <summary>Lấy bản sao kết quả Designer khi model, thiết lập và môi trường còn khớp chữ ký preview; miss không dựng hoặc sửa cache.</summary>
    Public Function Try_Get_Designer_Result(floorId As Integer, beam As cSTR_Beam, ByRef result As cSTR_RCB_RenderResult) As Boolean
        result = Nothing
        Try
            If beam Is Nothing OrElse beam.Model Is Nothing OrElse beam.RBSInput IsNot Nothing Then Return False
            Dim floor As New cSTR_Floor With {.id = floorId}
            floor.Beams.Add(beam)
            Dim beamKeys As Dictionary(Of cSTR_Beam, String) = Nothing
            Dim cacheKey As String = Nothing
            Dim msg_error As New List(Of String)()
            If Try_Render_Ex_Get_Request_Key(floor, beamKeys, cacheKey, msg_error) Is Nothing Then Return False
            Dim entry As cSTR_RCB_PreviewCacheEntry = Nothing
            If Not Try_Render_Ex_Get_Beam(floorId, beam.id, beamKeys(beam), entry) Then Return False
            Dim source = entry.DesignerResult
            If source Is Nothing OrElse source.Drawing Is Nothing OrElse source.Sections Is Nothing OrElse source.RenderedModel Is Nothing Then Return False
            result = New cSTR_RCB_RenderResult With {
                .Drawing = clsRCB_FloorRenderer.RCB_Render_Ex_Copy_Drawing(source.Drawing),
                .Sections = clsRCB_FloorRenderer.RCB_Render_Ex_Copy_Drawing(source.Sections),
                .RenderedModel = clsRCB_Project.Clone_Model(source.RenderedModel),
                .RenderedBars = kcs_common.clsFunc_JSON.JSON_Make_Copy(source.RenderedBars),
                .BeamRegions = kcs_common.clsFunc_JSON.JSON_Make_Copy(source.BeamRegions),
                .SupportRegions = kcs_common.clsFunc_JSON.JSON_Make_Copy(source.SupportRegions),
                .TopSegments = kcs_common.clsFunc_JSON.JSON_Make_Copy(source.TopSegments),
                .BottomSegments = kcs_common.clsFunc_JSON.JSON_Make_Copy(source.BottomSegments),
                .RenderMarks = kcs_common.clsFunc_JSON.JSON_Make_Copy(source.RenderMarks)}
            Return True
        Catch
            result = Nothing
            Return False
        End Try
    End Function

    ''' <summary>Kiểm tra đủ bản dựng cục bộ còn hợp lệ để ghép vùng chọn ngay trên UI, không tính lại thép hoặc ghi chú.</summary>
    Public Function Has_Cached_Beams(floor As cSTR_Floor) As Boolean
        Dim msg_error As New List(Of String)()
        msg_error.Clear()
        Try
            Dim beamKeys As Dictionary(Of cSTR_Beam, String) = Nothing
            Dim cacheKey As String = Nothing
            If Try_Render_Ex_Get_Request_Key(floor, beamKeys, cacheKey, msg_error) Is Nothing Then Return False
            For Each beam In beamKeys
                Dim entry As cSTR_RCB_PreviewCacheEntry = Nothing
                If Not Try_Render_Ex_Get_Beam(floor.id, beam.Key.id, beam.Value, entry) Then Return False
            Next
            Return True
        Catch
            Return False
        End Try
    End Function

    ''' <summary>Dùng cùng chữ ký cho kiểm tra/cache dựng; giữ thứ tự, metadata và dữ liệu thiết kế, chỉ bỏ bản chụp MiddleStirrups/HangerBars được sinh lại khi lưu và không làm đầu vào render. Chỉ sửa token độc lập, giữ nguyên model/JSON dự án.</summary>
    Private Function Try_Render_Ex_Get_Request_Key(floor As cSTR_Floor, ByRef beamKeys As Dictionary(Of cSTR_Beam, String), ByRef cacheKey As String, msg_error As List(Of String)) As String
        beamKeys = New Dictionary(Of cSTR_Beam, String)()
        cacheKey = Nothing
        If floor Is Nothing OrElse floor.Beams Is Nothing Then
            msg_error.Add("Chưa có tầng để dựng toàn bộ dầm.")
            Return Nothing
        End If
        Dim environmentKey As String = Try_Render_Ex_Get_Environment_Key()
        Dim orderedKeys As New List(Of String)()
        For Each beam In floor.Beams
            If beam Is Nothing OrElse (beam.Model Is Nothing AndAlso beam.RBSInput Is Nothing) Then
                msg_error.Add("Tầng có dầm chưa có dữ liệu hình học và cốt thép.")
                Return Nothing
            End If
            Dim beamSource As JObject = JObject.FromObject(New With {beam.id, beam.Name, beam.Quantity, beam.Model, beam.RBSInput})
            beamSource.Property(NameOf(beam.RBSInput)).Replace(New JProperty("RbsInput", beamSource(NameOf(beam.RBSInput)).DeepClone()))
            Dim sourceModel As JObject = TryCast(beamSource("Model"), JObject)
            If sourceModel IsNot Nothing Then
                sourceModel.Remove("MiddleStirrups")
                sourceModel.Remove("HangerBars")
                sourceModel.Remove(NameOf(cSTR_RCB_INFO.LongitudinalPresentationIsManual))
            End If
            Dim beamKey As String = kcs_common.clsFunc.md5(environmentKey & beamSource.ToString(Newtonsoft.Json.Formatting.None))
            beamKeys(beam) = beamKey
            orderedKeys.Add(beamKey)
        Next
        Dim floorKeyParts As New List(Of String) From {environmentKey, floor.id.ToString(CultureInfo.InvariantCulture), floor.Name, floor.Level}
        floorKeyParts.AddRange(orderedKeys)
        cacheKey = floor.id.ToString(CultureInfo.InvariantCulture) & ":all"
        If floor.Beams.Count = 1 Then cacheKey = floor.id.ToString(CultureInfo.InvariantCulture) & ":" & floor.Beams(0).id.ToString(CultureInfo.InvariantCulture)
        Return kcs_common.clsFunc.md5(JsonConvert.SerializeObject(floorKeyParts))
    End Function

    ''' <summary>Lấy dầm cục bộ đã dựng đúng chữ ký; chỉ đọc nội dung để caller sao chép trước khi xếp tầng.</summary>
    Friend Function Try_Render_Ex_Get_Beam(floorId As Integer, beamId As Integer, sourceKey As String, ByRef entry As cSTR_RCB_PreviewCacheEntry) As Boolean
        entry = Nothing
        Dim key As String = floorId.ToString(CultureInfo.InvariantCulture) & ":" & beamId.ToString(CultureInfo.InvariantCulture)
        If Not _beamDrawings.TryGetValue(key, entry) Then Return False
        Return entry.SourceKey = sourceKey
    End Function

    ''' <summary>Trả primitive đã khai triển cho bản vẽ được cache; dữ liệu ngoài cache vẫn đi qua adapter hiện có mà không thay đối tượng nguồn.</summary>
    Public Function Get_Preview_Drawing(drawing As KCS_DrawingObjectData) As KCS_DrawingObjectData
        Dim entry As cSTR_RCB_PreviewCacheEntry = Nothing
        If drawing IsNot Nothing AndAlso _drawingEntries.TryGetValue(drawing, entry) Then Return entry.PreviewDrawing
        Return clsRCB_DrawingXData.Create_Preview_Drawing(drawing)
    End Function

    ''' <summary>Trả bounds đã đo của đúng bản vẽ; bản vẽ ngoài cache dùng phép đo cũ để bảo đảm đủ DIM/chữ.</summary>
    Public Function Get_Preview_Bounds(drawing As KCS_DrawingObjectData) As Rect
        Dim entry As cSTR_RCB_PreviewCacheEntry = Nothing
        If drawing IsNot Nothing AndAlso _drawingEntries.TryGetValue(drawing, entry) Then Return entry.Bounds
        Return clsRCB_PreviewRenderer.Get_Preview_Bounds(drawing)
    End Function

    ''' <summary>Lấy chữ ký đầy đủ của yêu cầu nền; không dựng hình, sửa model hoặc công bố cache.</summary>
    Public Function Get_Source_Key(floor As cSTR_Floor, msg_error As List(Of String)) As String
        msg_error.Clear()
        Dim beamKeys As Dictionary(Of cSTR_Beam, String) = Nothing
        Dim cacheKey As String = Nothing
        Return Try_Render_Ex_Get_Request_Key(floor, beamKeys, cacheKey, msg_error)
    End Function

    ''' <summary>Đo vùng thao tác bằng renderer hiện có đúng một lần cho mỗi bản vẽ cache; bản ngoài cache vẫn đo trực tiếp và giữ metadata nguồn.</summary>
    Public Function Get_Region_Bounds(drawing As KCS_DrawingObjectData) As List(Of Tuple(Of Integer, Boolean, Rect))
        Dim entry As cSTR_RCB_PreviewCacheEntry = Nothing
        If drawing IsNot Nothing AndAlso _drawingEntries.TryGetValue(drawing, entry) AndAlso entry.Regions IsNot Nothing Then Return entry.Regions
        Dim regions = Get_Region_Bounds_Ex_Collect(Get_Preview_Drawing(drawing))
        If entry IsNot Nothing Then entry.Regions = regions
        Return regions
    End Function

    ''' <summary>Gom footprint native theo chủ dầm/vùng từ primitive đã khai triển, dùng chung khi tạo cache và đọc bản vẽ ngoài cache.</summary>
    Private Function Get_Region_Bounds_Ex_Collect(preview As KCS_DrawingObjectData) As List(Of Tuple(Of Integer, Boolean, Rect))
        Dim grouped As New Dictionary(Of Tuple(Of Integer, Boolean), KCS_DrawingObjectData)()
        For Each item In preview
            Dim owner As cSTR_RCB_DrawingBeamOwner = Nothing
            Dim detail As String = Nothing
            If Not clsRCB_DrawingXData.Try_Read_Beam_Owner(item.xdata, owner, detail) Then Continue For
            Dim key = Tuple.Create(owner.BeamId, owner.IsSection)
            If Not grouped.ContainsKey(key) Then grouped.Add(key, New KCS_DrawingObjectData())
            grouped(key).Add(item)
        Next
        Dim regions As New List(Of Tuple(Of Integer, Boolean, Rect))()
        For Each group In grouped
            Dim bounds = clsRCB_PreviewRenderer.Get_Preview_Bounds(group.Value)
            If Not bounds.IsEmpty Then regions.Add(Tuple.Create(group.Key.Item1, group.Key.Item2, bounds))
        Next
        Return regions
    End Function

    ''' <summary>Lấy bounds native của từng primitive theo đúng thứ tự để Main không đo glyph lần nữa khi nhận kết quả nền.</summary>
    Public Function Get_Primitive_Bounds(drawing As KCS_DrawingObjectData) As List(Of Rect)
        Dim entry As cSTR_RCB_PreviewCacheEntry = Nothing
        If _drawingEntries.TryGetValue(drawing, entry) AndAlso entry.PrimitiveBounds IsNot Nothing Then Return entry.PrimitiveBounds
        Return Get_Preview_Drawing(drawing).Select(Function(item) clsRCB_TextMeasure.Get_Bounds(item)).ToList()
    End Function

    ''' <summary>Nạp lại bounds đã đo ngay sau khi caller xác thực cache bằng Try_Render; không dùng cho nguồn hoặc môi trường chưa được kiểm tra.</summary>
    Public Sub Prime_Preview_Bounds(drawing As KCS_DrawingObjectData)
        Dim entry As cSTR_RCB_PreviewCacheEntry = Nothing
        If _drawingEntries.TryGetValue(drawing, entry) AndAlso entry.PrimitiveBounds IsNot Nothing Then clsRCB_TextMeasure.Prime_Bounds(entry.PreviewDrawing, entry.PrimitiveBounds)
    End Sub

    ''' <summary>Chuẩn bị cả hình cục bộ và khung xem riêng đầy đủ từ snapshot của dầm vừa mở; không dựng lại hình học/ghi chú khi chọn dòng.</summary>
    Public Function Try_Prepare_Beam(floor As cSTR_Floor, beam As cSTR_Beam, rendered As cSTR_RCB_RenderResult, msg_error As List(Of String)) As Boolean
        Dim preview As cSTR_RCB_PreviewCacheEntry = Nothing
        Return Try_Prepare_Beam_With_Preview(floor, beam, rendered, preview, msg_error)
    End Function

    ''' <summary>Trả luôn khung xem riêng được tạo trong lúc nhận native đã dựng, tránh ghép lại khung sau đó.</summary>
    Friend Function Try_Prepare_Beam_With_Preview(floor As cSTR_Floor, beam As cSTR_Beam, rendered As cSTR_RCB_RenderResult, ByRef preview As cSTR_RCB_PreviewCacheEntry, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        preview = Nothing
        Try
            Dim singleFloor As New cSTR_Floor With {.id = floor.id, .Name = floor.Name, .Level = floor.Level}
            singleFloor.Beams.Add(beam)
            Dim beamKeys As Dictionary(Of cSTR_Beam, String) = Nothing
            Dim cacheKey As String = Nothing
            Dim sourceKey = Try_Render_Ex_Get_Request_Key(singleFloor, beamKeys, cacheKey, msg_error)
            If sourceKey Is Nothing Then Return False
            Dim pending As New Dictionary(Of String, cSTR_RCB_PreviewCacheEntry)(StringComparer.Ordinal)
            Dim prepared As New Dictionary(Of cSTR_Beam, cSTR_RCB_RenderResult) From {{beam, rendered}}
            Dim drawing As KCS_DrawingObjectData = Nothing
            Dim renderErrors As List(Of String) = Nothing
            If Not clsRCB_PreviewRenderer.Try_Render_Ex_With_Prepared(singleFloor, drawing, renderErrors, Nothing, Me, beamKeys, pending, prepared) Then
                If renderErrors IsNot Nothing Then msg_error.AddRange(renderErrors)
                Return False
            End If
            Dim entry = Try_Render_Ex_Create_Entry(sourceKey, drawing)
            Try_Render_Ex_Store_Entry(cacheKey, entry, pending)
            preview = entry
            Return True
        Catch ex As Exception
            msg_error.Add("Không chuẩn bị được preview từ bản dựng dầm: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Lấy bản chụp vừa ghép theo tham chiếu drawing để worker trả cả primitive và bounds đã chuẩn bị.</summary>
    Friend Function Get_Drawing_Entry(drawing As KCS_DrawingObjectData) As cSTR_RCB_PreviewCacheEntry
        Return _drawingEntries(drawing)
    End Function

    ''' <summary>Nhận khung cục bộ đã kiểm tra chữ ký bởi dịch vụ snapshot; không chạy lại bố trí ghi chú/va chạm, chỉ gắn khóa cache phiên mới.</summary>
    Public Function Try_Restore_Beam(floor As cSTR_Floor, beam As cSTR_Beam, entry As cSTR_RCB_PreviewCacheEntry, msg_error As List(Of String)) As Boolean
        Return Try_Restore_Beam_With_Preview(floor, beam, entry, Nothing, msg_error)
    End Function

    ''' <summary>Gắn lại khóa của hình cục bộ và khung xem riêng, giữ primitive, bounds và vùng chọn đã chuẩn bị ở worker.</summary>
    Public Function Try_Restore_Beam_With_Preview(floor As cSTR_Floor, beam As cSTR_Beam, entry As cSTR_RCB_PreviewCacheEntry, singlePreview As cSTR_RCB_PreviewCacheEntry, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        If entry Is Nothing OrElse entry.Drawing Is Nothing OrElse entry.Bounds.IsEmpty OrElse (beam.RBSInput Is Nothing AndAlso entry.DesignerResult Is Nothing) Then
            msg_error.Add("Snapshot chưa có đủ bản vẽ đã bố trí.")
            Return False
        End If
        Dim singleFloor As New cSTR_Floor With {.id = floor.id, .Name = floor.Name, .Level = floor.Level}
        singleFloor.Beams.Add(beam)
        Dim beamKeys As Dictionary(Of cSTR_Beam, String) = Nothing
        Dim cacheKey As String = Nothing
        Dim sourceKey = Try_Render_Ex_Get_Request_Key(singleFloor, beamKeys, cacheKey, msg_error)
        If sourceKey Is Nothing Then Return False
        If singlePreview IsNot Nothing Then
            If singlePreview.Drawing Is Nothing OrElse singlePreview.PreviewDrawing Is Nothing OrElse singlePreview.Bounds.IsEmpty OrElse
                singlePreview.Regions Is Nothing OrElse singlePreview.PrimitiveBounds Is Nothing OrElse singlePreview.PrimitiveBounds.Count <> singlePreview.PreviewDrawing.Count Then
                msg_error.Add("Khung xem riêng trả về từ worker chưa đầy đủ.")
                Return False
            End If
            singlePreview.SourceKey = sourceKey
            Try_Render_Ex_Store_Entry(cacheKey, singlePreview, Nothing)
        End If
        entry.SourceKey = beamKeys(beam)
        _beamDrawings(cacheKey) = entry
        Return True
    End Function

    ''' <summary>Xuất các dầm cục bộ hiện hành để chuyển qua pipe riêng của app; caller chỉ đọc và không gắn các bản chụp vào model.</summary>
    Public Function Get_Beam_Entries(floor As cSTR_Floor) As Dictionary(Of String, cSTR_RCB_PreviewCacheEntry)
        Dim entries As New Dictionary(Of String, cSTR_RCB_PreviewCacheEntry)(StringComparer.Ordinal)
        For Each beam In floor.Beams
            Dim key = floor.id.ToString(CultureInfo.InvariantCulture) & ":" & beam.id.ToString(CultureInfo.InvariantCulture)
            Dim entry As cSTR_RCB_PreviewCacheEntry = Nothing
            If _beamDrawings.TryGetValue(key, entry) Then entries.Add(key, entry)
        Next
        Return entries
    End Function

    ''' <summary>Nhận nguyên tử bản vẽ nền sau khi đối chiếu lại mọi đầu vào; yêu cầu cũ hoặc lỗi không thay cache đã nhận. Không sửa dữ liệu dự án.</summary>
    Public Function Try_Accept(floor As cSTR_Floor, sourceKey As String, drawing As KCS_DrawingObjectData, bounds As Rect, regions As List(Of Tuple(Of Integer, Boolean, Rect)), primitiveBounds As List(Of Rect), beams As Dictionary(Of String, cSTR_RCB_PreviewCacheEntry), msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        Try
            Dim beamKeys As Dictionary(Of cSTR_Beam, String) = Nothing
            Dim cacheKey As String = Nothing
            Dim currentKey = Try_Render_Ex_Get_Request_Key(floor, beamKeys, cacheKey, msg_error)
            If currentKey Is Nothing OrElse currentKey <> sourceKey Then Return False
            If drawing Is Nothing OrElse bounds.IsEmpty OrElse regions Is Nothing Then Throw New InvalidOperationException("Kết quả preview nền chưa đầy đủ.")
            For Each beam In floor.Beams
                Dim key = floor.id.ToString(CultureInfo.InvariantCulture) & ":" & beam.id.ToString(CultureInfo.InvariantCulture)
                If Not beams.ContainsKey(key) OrElse beams(key).SourceKey <> beamKeys(beam) Then Throw New InvalidOperationException("Dữ liệu dầm của preview nền không còn khớp yêu cầu.")
            Next
            Dim preview = clsRCB_DrawingXData.Create_Preview_Drawing(drawing)
            clsRCB_TextMeasure.Prime_Bounds(preview, primitiveBounds)
            Dim entry As New cSTR_RCB_PreviewCacheEntry With {.SourceKey = sourceKey, .Drawing = drawing, .PreviewDrawing = preview, .Bounds = bounds, .Regions = regions, .PrimitiveBounds = primitiveBounds}
            Dim previous As cSTR_RCB_PreviewCacheEntry = Nothing
            If _floorDrawings.TryGetValue(cacheKey, previous) Then _drawingEntries.Remove(previous.Drawing)
            For Each beam In beams
                _beamDrawings(beam.Key) = beam.Value
            Next
            _floorDrawings(cacheKey) = entry
            _drawingEntries(drawing) = entry
            Return True
        Catch ex As Exception
            msg_error.Add("Không nhận được preview nền: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Tạo chữ ký cấu hình ảnh hưởng bản vẽ, gồm tệp ghi chú mặt cắt và biến chung lớp lót/chữ/DIM; bỏ hai lựa chọn giao diện không làm đổi hình học Main.</summary>
    Private Function Try_Render_Ex_Get_Environment_Key() As String
        Dim settings As JObject = JObject.FromObject(clsRCB_TitleBlockLayout.Get_Render_Settings(SYS_Config_Settings, TitleFrameScale))
        settings.Remove("ShowSectionPreview")
        Dim misc As JObject = TryCast(settings("Misc"), JObject)
        If misc IsNot Nothing Then misc.Remove("UseDarkTheme")
        Dim source As New List(Of Object) From {
            settings, Get_Common_Config_Key(), SYS_CAD_TextWF,
            SYS_KCS_CONFIG_Bar_BendingRadius, SYS_KCS_CONFIG_Bar_Offset, SYS_KCS_CONFIG_SectionSymbol_Lenght,
            kcs_common.clsSYS_TYPE.SYS_Detailing_Config.DrawScale_Plan, kcs_common.clsSYS_TYPE.SYS_DrawScale, CultureInfo.CurrentCulture.Name}
        Dim noteSettingsPath As String = clsRBS_NoteSettingsStore.GetFilePath()
        source.Add(noteSettingsPath)
        If File.Exists(noteSettingsPath) Then
            source.Add(File.ReadAllText(noteSettingsPath))
        Else
            source.Add(Nothing)
        End If
        Return kcs_common.clsFunc.md5(JsonConvert.SerializeObject(source))
    End Function

    ''' <summary>Đọc cấu hình KCS qua API xuất chuỗi hiện có, giữ layer/text style/hatch và cấu tạo; loại ba giá trị dẫn xuất mà phép đo DIM tự tính lại từ chiều cao chữ.</summary>
    Public Shared Function Get_Common_Config_Key(Optional exported As String = Nothing) As SortedDictionary(Of String, String)
        Dim result As New SortedDictionary(Of String, String)(StringComparer.Ordinal)
        result("RCB.BeamBarCapacity") = JsonConvert.SerializeObject(New Object() {
            kcs_common.clsSYS_TYPE.SYS_Design_Config.BeamDesign_Config,
            kcs_common.clsSYS_TYPE.Data_Bar_Capacity.ToList()})
        If exported Is Nothing Then exported = kcs_common.clsKCS_Config.KCS_Config_Get_to_String()
        For Each group As STR_DATA_TAG In exported.KCS_StringToArray_DataTag()
            If group.data_tag <> "CONFIG" Then
                result(group.data_tag) = group.data_value
                Continue For
            End If
            For Each item As STR_DATA_TAG In group.data_value.KCS_StringToArray_DataTag()
                Select Case item.data_tag
                    Case "SYS_KCS_CONFIG_Text_Space", "SYS_KCS_CONFIG_DIM_Foot", "SYS_KCS_CONFIG_DIM_Foot2"
                        Continue For
                End Select
                result("CONFIG." & item.data_tag) = item.data_value
            Next
        Next
        Return result
    End Function
End Class

