Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Điều phối lượt dựng và giữ cache bản vẽ dùng chung; nghiệp vụ gối và nhịp nằm trong hai module tương ứng.</summary>
Module molRender
    ''' <summary>Các vùng bê tông dầm đã dựng trong lượt hiện hành, tọa độ mm.</summary>
    Public List_Region_Beam As New List(Of List(Of cSTR_Point))
    ''' <summary>Các vùng gối đã dựng trong lượt hiện hành, tọa độ mm.</summary>
    Public List_Region_Support As New List(Of List(Of cSTR_Point))
    ''' <summary>Các thanh và mảnh thép vật lý sau khi tính neo, chia mảnh và chiều dài.</summary>
    Public List_Beam_Rebar_Rendered As New List(Of cSTR_Beam_Bar_Rendered_Info)
    ''' <summary>Tuyến gia công thép dưới dùng khi dựng neo trên tại bậc Type3 trong lượt hiện hành.</summary>
    Private _type3LowerRebar As List(Of cSTR_Beam_Bar_Rendered_Info)
    ''' <summary>Các đoạn biên trên dùng chung khi bố trí thép và mặt cắt.</summary>
    Public List_Segment_Top As New List(Of cSTR_RCB_Segment)
    ''' <summary>Các đoạn biên dưới dùng chung khi bố trí thép và mặt cắt.</summary>
    Public List_Segment_Bottom As New List(Of cSTR_RCB_Segment)
    ''' <summary>Đầu ra mặt đứng của lượt dựng hiện hành.</summary>
    Public Data_Object As New KCS_DrawingObjectData
    ''' <summary>Đầu ra mặt cắt của lượt dựng hiện hành.</summary>
    Public Section_Data_Object As New KCS_DrawingObjectData
    ''' <summary>Chiều cao chữ trung bình theo tỷ lệ của lượt dựng, mm.</summary>
    Public TextHeight_MID As Decimal
    ''' <summary>Chiều dài mặc định của móc chéo hiển thị, mm.</summary>
    Public SYS_L_Cheo As Decimal = 50
    ''' <summary>Chiều cao mặc định của móc chéo hiển thị, mm.</summary>
    Public SYS_H_Cheo As Decimal = 50

#Region "Helper"

#Region "Dieu phoi va ham dung chung"

    ''' <summary>Xuất đường thép đã tính xong bằng primitive DrawingVisual hiện có; giữ điểm/thứ tự, layer, XData, nhận diện và lựa chọn do caller cung cấp, không tính neo/offset/chia thanh/chiều dài.</summary>
    ''' <param name="drawing">Đầu ra nhận đúng một đối tượng khi thành công; đầu vào không hợp lệ bị từ chối trước khi thêm đối tượng.</param>
    ''' <param name="points">Đường thanh theo thứ tự, đơn vị mô hình mm; Line cần đúng hai điểm. Không sắp xếp, dịch, đóng kín hoặc sửa danh sách.</param>
    ''' <param name="info">Thông tin thép được giữ cùng tham chiếu trên Rebar_Type1; Line/Polyline giữ nguyên kiểu cũ không có property info.</param>
    ''' <param name="primitiveType">Rebar_Type1, Line hoặc Polyline theo caller cũ; không tự chuyển loại để tránh đổi bo góc và khả năng chọn.</param>
    ''' <param name="orderId">Nothing giữ thứ tự mặc định của primitive chung; giá trị có mặt giữ order_id của caller.</param>
    ''' <remarks>Giữ hợp đồng tham chiếu points/info của backend hiện có nhưng không sửa chúng; không đọc model/UI, cấp ID, đổi cache chiều dài hay thêm đối tượng ghi chú.</remarks>
    Friend Function Draw_Rebar(drawing As KCS_DrawingObjectData, points As List(Of cSTR_Point), info As cSTR_BAR_INFO, primitiveType As ENUM_DrawingObjectType, layer As ENUM_DrawingObjectLayer, Optional xdata As String = Nothing, Optional identity As cSTR_DrawingObject_IndentifyData = Nothing, Optional isSelectable As Boolean = False, Optional orderId As Nullable(Of Integer) = Nothing, Optional lineType As ENUM_LineType = ENUM_LineType.byLayer, Optional isWithRoundCorner As Boolean = True) As cSTR_DrawingObject
        If drawing Is Nothing Then Throw New ArgumentNullException(NameOf(drawing))
        If points Is Nothing OrElse points.Count < 2 OrElse points.Any(Function(point) point Is Nothing) Then Throw New ArgumentException("Đường thép cần ít nhất hai điểm hợp lệ.", NameOf(points))
        If primitiveType <> ENUM_DrawingObjectType.Rebar_Type1 AndAlso primitiveType <> ENUM_DrawingObjectType.Line AndAlso primitiveType <> ENUM_DrawingObjectType.Polyline Then Throw New ArgumentException("Chỉ xuất thép bằng Rebar_Type1, Line hoặc Polyline.", NameOf(primitiveType))
        If primitiveType = ENUM_DrawingObjectType.Line AndAlso points.Count <> 2 Then Throw New ArgumentException("Nét thép Line cần đúng hai điểm, không tự bỏ điểm gãy.", NameOf(points))
        If primitiveType = ENUM_DrawingObjectType.Rebar_Type1 AndAlso info Is Nothing Then Throw New ArgumentNullException(NameOf(info))
        Dim item As cSTR_DrawingObject
        Select Case primitiveType
            Case ENUM_DrawingObjectType.Rebar_Type1
                item = DirectCast(drawing.Add_Rebar(points, info, layer, xdata, isWith_RoundCorner:=isWithRoundCorner), cSTR_DrawingObject)
            Case ENUM_DrawingObjectType.Line
                item = DirectCast(drawing.Add_Line(points(0), points(1), layer, xdata, identity), cSTR_DrawingObject)
            Case Else
                item = drawing.Add_Polyline(points, layer, xdata, identity)
        End Select
        item.indentify_data = identity
        item.is_ForSelectObject = isSelectable
        item.line_type = lineType
        If orderId.HasValue Then item.order_id = orderId.Value
        Return item
    End Function

    ''' <summary>Dựng độc lập cụm ghi chú WEFLY gồm đường dẫn, stick, vòng/số hiệu và chữ thép; target rỗng giữ dạng chỉ chữ của đai. Không chọn vị trí, tránh va chạm hoặc sửa điểm đầu vào.</summary>
    ''' <param name="notePoint">Điểm tham chiếu đoạn ngang, đơn vị mô hình mm; khoảng cách Y tới target lấy trị tuyệt đối rồi áp hướng isAbove.</param>
    ''' <param name="isLeft">True đặt vòng/chữ bên trái điểm tham chiếu; False đặt bên phải.</param>
    ''' <param name="isAbove">True đặt đoạn ngang phía trên target; False đặt phía dưới. Chữ nội dung vẫn cách phía trên đường ngang 1 mm nhân tỷ lệ theo WEFLY.</param>
    ''' <param name="shelfLength">Chiều dài tối thiểu đoạn ngang theo phương X, mm; luôn đo chữ và chừa khoảng hở để không chạm vòng số hiệu.</param>
    ''' <param name="leaderType">Giữ primitive Leader hoặc Polyline của bản vẽ hiện có, không thay loại đối tượng khi gom hàm.</param>
    ''' <param name="reverseLeader">Giữ thứ tự điểm từ target tới vòng của cốt treo; các ghi chú khác đi từ vòng tới target.</param>
    ''' <param name="markTextLayer">Giữ layer số hiệu của từng caller cũ; không ảnh hưởng hình thức WEFLY.</param>
    Friend Function Draw_Rebar_Note(mark As String, caption As String, target As cSTR_Point, notePoint As cSTR_Point, isLeft As Boolean, isAbove As Boolean, identity As String, Optional shelfLength As Decimal = 0D, Optional leaderType As ENUM_DrawingObjectType = ENUM_DrawingObjectType.Polyline, Optional reverseLeader As Boolean = False, Optional markTextLayer As ENUM_DrawingObjectLayer = ENUM_DrawingObjectLayer.SOTHEP_TEXT) As KCS_DrawingObjectData
        Return Draw_Rebar_Note_Ex_Create(mark, caption, target, notePoint, isLeft, isAbove, identity, True, shelfLength, leaderType, reverseLeader, markTextLayer)
    End Function

    ''' <summary>Dựng cùng cụm WEFLY. Bộ dò chống phình có thể hoãn căn đáy chữ tới khi các nét khác của ứng viên đã đạt.</summary>
    Friend Function Draw_Rebar_Note_Ex_Create(mark As String, caption As String, target As cSTR_Point, notePoint As cSTR_Point, isLeft As Boolean, isAbove As Boolean, identity As String, alignCaption As Boolean, Optional shelfLength As Decimal = 0D, Optional leaderType As ENUM_DrawingObjectType = ENUM_DrawingObjectType.Polyline, Optional reverseLeader As Boolean = False, Optional markTextLayer As ENUM_DrawingObjectLayer = ENUM_DrawingObjectLayer.SOTHEP_TEXT) As KCS_DrawingObjectData
        If SYS_Config_Settings Is Nothing Then Throw New InvalidOperationException("Chưa có thiết lập tỷ lệ ghi chú thép.")
        Return Draw_Rebar_Note_Ex_At_Scale(mark, caption, target, notePoint, isLeft, isAbove, identity, SYS_Config_Settings.DrawScale, alignCaption, shelfLength, leaderType, reverseLeader, markTextLayer)
    End Function

    ''' <summary>Dựng cụm WEFLY ở tỷ lệ của bản vẽ hoặc khung xem trước, không đổi thiết lập dùng chung.</summary>
    Friend Function Draw_Rebar_Note_Ex_At_Scale(mark As String, caption As String, target As cSTR_Point, notePoint As cSTR_Point, isLeft As Boolean, isAbove As Boolean, identity As String, drawScale As Integer, Optional alignCaption As Boolean = True, Optional shelfLength As Decimal = 0D, Optional leaderType As ENUM_DrawingObjectType = ENUM_DrawingObjectType.Polyline, Optional reverseLeader As Boolean = False, Optional markTextLayer As ENUM_DrawingObjectLayer = ENUM_DrawingObjectLayer.SOTHEP_TEXT) As KCS_DrawingObjectData
        If notePoint Is Nothing Then Throw New ArgumentNullException(NameOf(notePoint))
        Dim textHeight As Decimal = Get_TextHeight(drawScale)
        If textHeight <= 0D Then Throw New ArgumentException("Chiều cao chữ ghi chú thép sau tỷ lệ phải lớn hơn 0.")
        If shelfLength < 0D Then Throw New ArgumentOutOfRangeException(NameOf(shelfLength))
        If leaderType <> ENUM_DrawingObjectType.Leader AndAlso leaderType <> ENUM_DrawingObjectType.Polyline Then Throw New ArgumentException("Ghi chú thép chỉ nhận đường dẫn Leader hoặc Polyline.", NameOf(leaderType))
        Dim result As New KCS_DrawingObjectData()
        If target Is Nothing Then
            If Not String.IsNullOrWhiteSpace(mark) Then Throw New ArgumentException("Ghi chú có số hiệu cần điểm chỉ vào thanh thép.", NameOf(target))
            Dim text = result.Add_Text(New cSTR_Point(notePoint.X, notePoint.Y), caption, textHeight, 0, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.TEXT)
            text.width_factor = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Text_WidthFactor
        Else
            Dim direction As Decimal = 1D
            If isLeft Then direction = -1D
            Dim shelfY As Decimal = notePoint.Y
            If isAbove Then
                If shelfY < target.Y Then shelfY = target.Y + Math.Abs(notePoint.Y - target.Y)
            Else
                If shelfY > target.Y Then shelfY = target.Y - Math.Abs(notePoint.Y - target.Y)
            End If
            Dim captionPadding As Decimal = 0.4D * textHeight
            shelfLength = Draw_Rebar_Note_Ex_Get_Shelf_Length(caption, textHeight, shelfLength)
            Dim shelfEndX As Decimal = notePoint.X + direction * shelfLength
            Dim leaderPoints As New List(Of cSTR_Point) From {New cSTR_Point(shelfEndX, shelfY), New cSTR_Point(target.X, shelfY), New cSTR_Point(target.X, target.Y)}
            If reverseLeader Then leaderPoints.Reverse()
            Dim leader As cSTR_DrawingObject
            If leaderType = ENUM_DrawingObjectType.Leader Then
                leader = result.Add_Leader(leaderPoints, drawScale, ENUM_LeaderHeadType.None, identity)
                leader.layer = ENUM_DrawingObjectLayer.CHI
            Else
                leader = result.Add_Polyline(leaderPoints, ENUM_DrawingObjectLayer.CHI)
            End If
            Dim stickHalfProjection As Decimal = 0.75D * drawScale
            result.Add_Line(target.X - stickHalfProjection, target.Y - stickHalfProjection, target.X + stickHalfProjection, target.Y + stickHalfProjection, ENUM_DrawingObjectLayer.CHI)
            If Not String.IsNullOrWhiteSpace(mark) Then
                Dim markRadius As Decimal = Draw_Rebar_Note_Ex_Get_Mark_Radius(textHeight)
                Dim markX As Decimal = shelfEndX + direction * markRadius
                result.Add_Circle(markX, shelfY, markRadius, ENUM_DrawingObjectLayer.SOTHEP_CIRCLE)
                Dim markText = result.Add_Text(New cSTR_Point(markX, shelfY), mark.Trim(), textHeight, 0, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, markTextLayer)
                markText.width_factor = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Text_WidthFactor
            End If
            Dim captionX As Decimal = notePoint.X + direction * captionPadding
            Dim captionAlignment As ENUM_TextHAlign = ENUM_TextHAlign.Left
            If isLeft Then
                captionAlignment = ENUM_TextHAlign.Right
            End If
            Dim noteText = result.Add_Text(New cSTR_Point(captionX, shelfY), caption, textHeight, 0, ENUM_TextVAlign.Bottom, captionAlignment, ENUM_DrawingObjectLayer.TEXT)
            noteText.width_factor = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Text_WidthFactor
            If alignCaption Then clsRCB_RebarNotes.Set_Text_Gap(noteText, shelfY, drawScale)
        End If
        If Not String.IsNullOrEmpty(identity) Then
            For Each item As cSTR_DrawingObject In result
                item.xdata = identity
                item.is_ForSelectObject = False
            Next
        End If
        Return result
    End Function

    ''' <summary>Lấy bán kính vòng số hiệu bằng chiều cao chữ đã nhân tỷ lệ, đơn vị mm mô hình.</summary>
    Friend Function Draw_Rebar_Note_Ex_Get_Mark_Radius(textHeight As Decimal) As Decimal
        Return textHeight
    End Function

    ''' <summary>Chừa đủ đường kính vòng, chiều cao glyph và khe trên kệ trước hàng kế tiếp.</summary>
    Friend Function Draw_Rebar_Note_Ex_Get_Row_Spacing(caption As cSTR_DrawingText, captionGap As Decimal) As Decimal
        Dim bounds = clsRCB_TextMeasure.Get_Bounds(caption)
        Dim markDiameter As Decimal = 2D * Draw_Rebar_Note_Ex_Get_Mark_Radius(caption.height)
        Dim textSpacing As Decimal = CDec(bounds.Height) + Math.Max(0D, captionGap) + 0.2D * caption.height
        Return Math.Max(markDiameter, textSpacing)
    End Function

    ''' <summary>Đo chiều dài ngang ghi chú bằng cùng glyph/font/tỷ lệ của hàm dựng, gồm hai khoảng đệm 0,4h; không dựng leader, vòng hoặc chữ nháp chỉ để lấy số đo.</summary>
    Friend Function Draw_Rebar_Note_Ex_Get_Shelf_Length(caption As String, textHeight As Decimal, Optional minimumLength As Decimal = 0D) As Decimal
        If textHeight <= 0D Then Throw New ArgumentException("Chiều cao chữ ghi chú thép sau tỷ lệ phải lớn hơn 0.")
        If minimumLength < 0D Then Throw New ArgumentOutOfRangeException(NameOf(minimumLength))
        Dim measure As New cSTR_DrawingText With {
            .text_string = caption, .insertPoint = New cSTR_Point(0, 0), .height = textHeight,
            .width_factor = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Text_WidthFactor}
        Dim captionPadding As Decimal = 0.4D * textHeight
        Dim requiredLength As Decimal = CDec(clsRCB_TextMeasure.Get_Bounds(measure).Width) + 2D * captionPadding
        Return Math.Max(minimumLength, requiredLength)
    End Function

    ''' <summary>
    ''' Dựng thép, đai, ghi chú và mặt cắt dùng chung bộ số; bố trí DIM/trục/lớp lót và kiểm tra trước khi nhận cache cho mọi caller.
    ''' </summary>
    ''' <param name="discardedJoinIds">Chỉ truyền khi dựng thử sửa Dx để thu các cặp nối mất điều kiện trên SYS_ConfigBeam tạm; Nothing giữ kiểm tra nối thông thường.</param>
    Sub RCB_Render(noteSettings As cSTR_RBS_NoteSettingsFile, Optional cache As clsRCB_DesignerCache = Nothing, Optional captureDiagnostic As Action(Of KCS_DrawingObjectData) = Nothing, Optional useLocalLowerOrigins As Boolean = False, Optional geometryOnly As Boolean = False, Optional discardedJoinIds As ISet(Of Integer) = Nothing)
        Dim insert_point As New cSTR_Point(0, 0)
        RCB_Render_Ex_Get_Config_Text()
        RCB_Render_Ex_Clear_Data()
        Dim simpleTypeId As Integer
        Dim simpleInput As cSTR_RCB_Type4QuickInput = Nothing
        If Not geometryOnly AndAlso clsRCB_SimpleBeamLayout.Try_Read_Input(SYS_ConfigBeam, simpleTypeId, simpleInput) Then
            Dim simpleErrors As New List(Of String)()
            If Not clsRCB_SimpleBeamLayout.Try_Render(SYS_ConfigBeam, simpleTypeId, simpleInput, noteSettings, simpleErrors) Then
                Throw New InvalidOperationException(String.Join(Environment.NewLine, simpleErrors))
            End If
            RCB_Render_Ex_Detach_Bars()
            RCB_Render_Ex_Arrange_Dimensions_Ex_Cached(Nothing, captureDiagnostic)
            Data_Object = clsRCB_RebarNotes.Apply_Manual_Note_Edits(Data_Object, Nothing)
            Return
        End If
        If cache IsNot Nothing Then cache.Begin_Render(noteSettings)
        Dim editedSpan As Integer? = cache?.Type_Edit_Span
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Concrete")
            If cache Is Nothing Then
                RCB_Render_Ex_Draw_Concrete(insert_point)
            Else
                cache.Draw_Concrete(Sub() RCB_Render_Ex_Draw_Concrete(insert_point, editedSpan, cache.Type_Edit_Source))
            End If
        End Using
        If geometryOnly Then
            Dim geometryErrors As New List(Of String)()
            RCB_Render_Ex_Dimensions(useLocalLowerOrigins, geometryOnly:=True)
            If Not Draw_End_Annotation(insert_point, geometryErrors) Then
                Throw New InvalidOperationException(String.Join(Environment.NewLine, geometryErrors))
            End If
            RCB_Render_Ex_Arrange_Dimensions_Ex_Cached(cache, captureDiagnostic, preserveLowerOrigins:=Not useLocalLowerOrigins)
            If cache IsNot Nothing Then cache.Accept_Render()
            Return
        End If
        clsRCB_BarSelection.Merge_Support_M_Bars(SYS_ConfigBeam, List_Segment_Top, List_Segment_Bottom)
        Using clsRCB_DesignerPerformance.Measure_Step("Render.TopBars")
            If cache Is Nothing Then
                RCB_Render_Ex_Draw_Top_Bars()
            Else
                cache.Draw_Bar_Layer(ENUM_Beam_Bar_Layer.TOP, AddressOf RCB_Render_Ex_Draw_Top_Bars)
            End If
        End Using
        Using clsRCB_DesignerPerformance.Measure_Step("Render.BottomBars")
            If cache Is Nothing Then
                RCB_Render_Ex_Rebar_Bottom()
            Else
                cache.Draw_Bar_Layer(ENUM_Beam_Bar_Layer.BOTTOM, Sub() RCB_Render_Ex_Rebar_Bottom())
            End If
        End Using
        Dim msg_error As New List(Of String)()
        Dim hasRebarJoins As Boolean = SYS_ConfigBeam.RebarJoins IsNot Nothing AndAlso SYS_ConfigBeam.RebarJoins.Count > 0
        ' Cặp tự nối (chênh cao độ dưới 50 mm) cũng dựng trước DIM như cặp nối lưu dự án.
        If Not hasRebarJoins Then hasRebarJoins = clsRCB_RebarJoin.Has_Auto_Join_Candidate(SYS_ConfigBeam, List_Beam_Rebar_Rendered, List_Region_Support)
        If hasRebarJoins Then RCB_Render_Ex_Marks_And_Joins(discardedJoinIds)
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Dimensions")
            RCB_Render_Ex_Dimensions(useLocalLowerOrigins)
            If Not Draw_End_Annotation(insert_point, msg_error) Then
                Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
            End If
        End Using
        Using clsRCB_DesignerPerformance.Measure_Step("Render.MarksAndStirrups")
            If Not hasRebarJoins Then RCB_Render_Ex_Marks_And_Joins(discardedJoinIds)
            RCB_Render_Ex_Stirrups()
        End Using
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Sections")
            RCB_Render_Ex_Sections(noteSettings, cache)
        End Using
        Dim repairAfterDimensions As Func(Of Boolean) = Nothing
        Dim drawLongitudinalNotes As Boolean = clsRCB_QuickBeamEntry.Requires_Full_Rebar_Notes(SYS_ConfigBeam) OrElse SYS_Config_Settings.Misc.ShowMiddleBarNotes
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Notes")
            If editedSpan.HasValue Then
                If Not clsRCB_RebarNotes.Draw_Stirrup_Notes(Data_Object, msg_error) Then Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
                clsRCB_RebarNotes.Keep_Span_Notes(Data_Object, cache.Type_Edit_Source, editedSpan.Value)
            End If
            Using clsRCB_DesignerPerformance.Measure_Step("Render.Notes.Stirrups")
                If Not editedSpan.HasValue AndAlso Not clsRCB_RebarNotes.Draw_Stirrup_Notes(Data_Object, msg_error) Then
                    Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
                End If
            End Using
            If Not SYS_ConfigBeam.ShowDetachedLongitudinalBars AndAlso drawLongitudinalNotes Then
                If Not clsRCB_RebarNotes.Draw_Longitudinal_Notes(Data_Object, msg_error, editedSpan, repairAfterDimensions) Then Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
                clsRCB_RebarNotes.Apply_Note_Positions(Data_Object, editedSpan)
                Using clsRCB_DesignerPerformance.Measure_Step("Render.Notes.Layout")
                    If Not clsRCB_RebarNotes.Layout_Notes(Data_Object, msg_error, editedSpan) Then
                        Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
                    End If
                End Using
            End If
            If Not clsRCB_RebarNotes.Layout_Section_Labels(Data_Object, msg_error, editedSpan, cache?.Type_Edit_Source?.Drawing) Then
                Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
            End If
        End Using
        RCB_Render_Ex_Detach_Bars(preserveLowerOrigins:=Not useLocalLowerOrigins)
        RCB_Render_Ex_Arrange_Dimensions_Ex_Cached(cache, captureDiagnostic, preserveLowerOrigins:=Not useLocalLowerOrigins, repairAfterDimensions:=repairAfterDimensions)
        If Not SYS_ConfigBeam.ShowDetachedLongitudinalBars AndAlso drawLongitudinalNotes Then
            Data_Object = clsRCB_RebarNotes.Repair_Type3_Note_Collisions(Data_Object, editedSpan)
        End If
        Data_Object = clsRCB_RebarNotes.Apply_Manual_Note_Edits(Data_Object, cache, editedSpan)
        If cache IsNot Nothing Then cache.Accept_Render()
    End Sub

    ''' <summary>Cấp số nguồn rồi dựng các thanh Join trước DIM; khi sửa Dx, chuyển danh sách nhận ID bị loại cho cùng bộ kiểm tra nối. Dầm chưa nối giữ thứ tự pipeline cũ.</summary>
    Private Sub RCB_Render_Ex_Marks_And_Joins(discardedJoinIds As ISet(Of Integer))
        RCB_Render_Ex_Middle_Bars()
        clsRCB_RebarMarks.Assign_Render_Marks(SYS_ConfigBeam, SYS_Config_Settings, Data_Object, List_Beam_Rebar_Rendered)
        Dim msg_error As New List(Of String)()
        If Not clsRCB_RebarJoin.Apply_Joins(SYS_ConfigBeam, List_Beam_Rebar_Rendered, List_Region_Beam, List_Region_Support, Data_Object, msg_error, discardedJoinIds) Then
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
    End Sub

    ''' <summary>Dùng cùng lõi bố trí và kiểm tra. Hình tách rời đã qua kiểm tra trong bộ tách, chỉ kiểm tra lại nếu vừa thêm lớp lót.</summary>
    Private Sub RCB_Render_Ex_Arrange_Dimensions_Ex_Cached(cache As clsRCB_DesignerCache, captureDiagnostic As Action(Of KCS_DrawingObjectData), Optional preserveLowerOrigins As Boolean = False, Optional repairAfterDimensions As Func(Of Boolean) = Nothing)
        Dim objectCountBeforeFoundation = Data_Object.Count
        If SYS_ConfigBeam.IsFoundationBeam AndAlso Not Data_Object.Any(Function(item) item.xdata = "RCB_FOUNDATION") Then
            clsRCB_FloorRenderer.RCB_Render_Ex_Add_Foundation(Data_Object, SYS_ConfigBeam)
        End If
        If SYS_ConfigBeam.ShowDetachedLongitudinalBars AndAlso Data_Object.Any(Function(item) item.xdata IsNot Nothing AndAlso item.xdata.StartsWith("RCB_DETACHED_", StringComparison.Ordinal)) Then
            If Data_Object.Count <> objectCountBeforeFoundation Then
                Using clsRCB_DesignerPerformance.Measure_Step("Render.Detached.Validate")
                    clsRCB_SplitPresentation.Validate_Render_Layout(Data_Object, SYS_Config_Settings.DrawScale)
                End Using
            End If
            Return
        End If
        Dim arranged As KCS_DrawingObjectData = Nothing
        Dim msg_error As New List(Of String)()
        Using clsRCB_DesignerPerformance.Measure_Step("Render.Dimensions.Layout")
            If cache IsNot Nothing AndAlso cache.Type_Edit_Span.HasValue Then
                If Not clsRCB_SplitPresentation.Try_Arrange_Edited_Span(Data_Object, cache.Type_Edit_Source, cache.Type_Edit_Span.Value, SYS_Config_Settings.DrawScale, cache, arranged, msg_error, captureDiagnostic, preserveLowerOrigins) Then Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
            Else
                If Not clsRCB_SplitPresentation.Try_Arrange_Source_Ex_Cached(Data_Object, SYS_Config_Settings.DrawScale, arranged, msg_error, cache, captureDiagnostic, preserveLowerOrigins, repairAfterDimensions:=repairAfterDimensions) Then Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
            End If
        End Using
        Data_Object = arranged
    End Sub

    ''' <summary>Gom thép qua lõi tách, bố trí DIM và nhận hình sau khi bộ tách kiểm tra toàn cảnh. Lỗi không đưa hình vào cache.</summary>
    Private Sub RCB_Render_Ex_Detach_Bars(Optional preserveLowerOrigins As Boolean = False)
        If Not SYS_ConfigBeam.ShowDetachedLongitudinalBars Then Return
        Dim detached As KCS_DrawingObjectData = Nothing
        Dim msg_error As New List(Of String)()
        If Not clsRCB_DetachedBars.Try_Arrange(Data_Object, detached, msg_error, preserveLowerOrigins) Then Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        Data_Object = detached
    End Sub

    ''' <summary>Dựng phần bê tông/trục/gối/dầm phụ trước thép bằng pipeline hiện có; là ranh giới cache hình học của Designer.</summary>
    Private Sub RCB_Render_Ex_Draw_Concrete(origin As cSTR_Point, Optional editedSpan As Integer? = Nothing, Optional previous As cSTR_RCB_RenderResult = Nothing)
        RCB_Render_Ex_Beam(origin, editedSpan, previous)
        RCB_Render_Ex_Axis(origin)
        RCB_Render_Ex_Support(origin)
        RCB_Render_Ex_Trim_Column_And_Beam()
        RCB_Render_Ex_SubPoints()
    End Sub

    ''' <summary>Dựng DIM chiều cao và cao độ theo tiết diện thực tại đầu cuối dầm. Giữ các trường hợp Type3 dùng mốc riêng hoặc ẩn cụm.</summary>
    Friend Function Draw_End_Annotation(origin As cSTR_Point, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        Dim lastSpanIndex As Integer = SYS_ConfigBeam.List_Beam.Count - 1
        Dim span As cSTR_RCB_BEAM = SYS_ConfigBeam.List_Beam(lastSpanIndex)
        Dim support As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(lastSpanIndex + 1)
        Dim labels As List(Of String) = Nothing
        Dim levelText As String = String.Empty
        If SYS_ConfigBeam.Level IsNot Nothing AndAlso SYS_ConfigBeam.Level.Count > 0 Then levelText = SYS_ConfigBeam.Level.Last()
        If Not clsRCB_Elevation.Try_Format_End_Levels(levelText, labels, msg_error) Then Return False
        Dim rightFace As Decimal = origin.X + SYS_ConfigBeam.Return_Position_by_Point(lastSpanIndex) + clsRCB_SectionLayout.GetRightClearDistance(SYS_ConfigBeam, lastSpanIndex)
        If support.type <> ENUM_BeamSupportType.FREE AndAlso support.type <> ENUM_BeamSupportType.NONE Then
            rightFace += support.section.B
        End If
        Dim drawScale As Integer = Math.Max(1, SYS_Config_Settings.DrawScale)
        Dim height As Decimal = Get_TextHeight(drawScale)
        Dim foot As Decimal = 2.4D * height
        Dim dimensionX As Decimal = rightFace + 6.4D * height
        If support.type = ENUM_BeamSupportType.COLUMN OrElse support.type = ENUM_BeamSupportType.COLUMN_TOP Then
            dimensionX = rightFace + foot
        End If
        Dim referenceY As Decimal = origin.Y + molRender_Span.Get_Beam_Top_Datum(span.Section.H, SYS_ConfigBeam.IsFoundationBeam)
        Dim topY As Decimal = referenceY
        Dim bottomY As Decimal = referenceY
        Dim drawing As New KCS_DrawingObjectData()
        Dim risingStations As List(Of Decimal) = Nothing
        Dim omitFirstSpanLevel As Boolean = clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(SYS_ConfigBeam, 0, risingStations)
        Dim omitFinalDimensions As Boolean = lastSpanIndex = 0 AndAlso omitFirstSpanLevel
        Dim placedOnFinalSpan As Boolean = False
        If Not omitFinalDimensions AndAlso lastSpanIndex < List_Region_Beam.Count Then
            placedOnFinalSpan = Draw_End_Annotation_Ex_Add_Type3_Level(drawing, span, List_Region_Beam(lastSpanIndex), labels, height, drawScale)
            omitFinalDimensions = placedOnFinalSpan
        End If
        If Not omitFinalDimensions Then
            If lastSpanIndex >= List_Region_Beam.Count OrElse List_Region_Beam(lastSpanIndex).Count < 3 Then
                msg_error.Add("Thiếu biên bê tông để xác định tiết diện cuối dầm.")
                Return False
            End If
            Dim region = List_Region_Beam(lastSpanIndex)
            Dim endX As Decimal = region.Max(Function(point) point.X)
            If Not RCB_Render_Ex_Try_Get_Vertical_Limits(region, endX, bottomY, topY) Then
                msg_error.Add("Không xác định được mặt trên và đáy bê tông tại đầu cuối dầm.")
                Return False
            End If
            Draw_End_Annotation_Ex_Add_Dimension(drawing, dimensionX, topY, bottomY, foot, drawScale, "HEIGHT")
        End If
        Dim symbolX As Decimal = dimensionX + foot + 0.48D * height
        Dim quickLevels As cSTR_RCB_QuickBeamLevels = Nothing
        If lastSpanIndex = 0 Then
            If span.Type_Beam = ENUM_TYPE_NHANTHEP.Roof Then
                quickLevels = SYS_ConfigBeam.QuickRoofLevels
            ElseIf SYS_ConfigBeam.QuickSlopeLevels IsNot Nothing AndAlso (span.Type_Beam = ENUM_TYPE_NHANTHEP.Default OrElse span.Type_Beam = ENUM_TYPE_NHANTHEP.Type4) Then
                quickLevels = SYS_ConfigBeam.QuickSlopeLevels
            ElseIf span.Type_Beam = ENUM_TYPE_NHANTHEP.Type4 Then
                quickLevels = SYS_ConfigBeam.QuickType4Levels
            End If
        End If
        Dim baseLevel As Decimal
        Dim useQuickLevels As Boolean = quickLevels IsNot Nothing
        useQuickLevels = useQuickLevels AndAlso Decimal.TryParse(levelText, Globalization.NumberStyles.Float, Globalization.CultureInfo.InvariantCulture, baseLevel)
        Dim endOffset As Decimal = topY - referenceY
        If useQuickLevels Then
            If span.Type_Beam = ENUM_TYPE_NHANTHEP.Roof Then
                If Not Draw_End_Annotation_Ex_Add_Roof_Levels(drawing, symbolX, referenceY, endOffset, baseLevel, span, quickLevels, height, drawScale, msg_error) Then Return False
            Else
                If Not Draw_End_Annotation_Ex_Add_Quick_Levels(drawing, symbolX, referenceY, endOffset, baseLevel, span, quickLevels, height, drawScale, msg_error) Then Return False
            End If
        Else
            If Not placedOnFinalSpan AndAlso Not omitFirstSpanLevel Then
                If endOffset <> 0D AndAlso Not clsRCB_Elevation.Try_Format_End_Levels(levelText, labels, msg_error, endOffset / 1000D) Then Return False
                Dim symbol As cSTR_DrawingBlock = drawing.Add_Block("COS_CD", symbolX, topY, ENUM_DrawingObjectLayer.CHI)
                symbol.scale = drawScale / 25D
                symbol.xdata = "RCB_END_LEVEL_SYMBOL"
                symbol.is_ForSelectObject = False
                Draw_End_Annotation_Ex_Add_Labels(drawing, symbolX, topY, labels, height, drawScale)
            End If
        End If
        Data_Object.AddRange(drawing)
        Return True
    End Function

    ''' <summary>Đặt chân block cao độ tại đầu ngoài mặt trên thân thấp Type3: đầu trái khi thân trái thấp, đầu phải khi thân phải thấp. Giữ nhãn, tỷ lệ và chiều chữ; trả False để caller giữ cách cũ khi không nhận diện được hai thân.</summary>
    Private Function Draw_End_Annotation_Ex_Add_Type3_Level(drawing As KCS_DrawingObjectData, span As cSTR_RCB_BEAM, region As List(Of cSTR_Point), labels As List(Of String), height As Decimal, drawScale As Integer) As Boolean
        Dim zones = clsRCB_MiddleBarLayout.Get_Type3_Zones(span, region)
        If zones.Count <> 2 Then Return False
        If Math.Abs(zones(0).TopY - zones(1).TopY) <= 0.001D Then Return False
        Dim lowBody = zones(0)
        If zones(1).TopY < lowBody.TopY Then lowBody = zones(1)
        Dim symbolCenterX As Decimal = lowBody.StartX
        If Object.ReferenceEquals(lowBody, zones(1)) Then symbolCenterX = lowBody.EndX
        Dim symbolX As Decimal = symbolCenterX - 3.5D * drawScale
        Dim symbol As cSTR_DrawingBlock = drawing.Add_Block("COS_CD", symbolX, lowBody.TopY, ENUM_DrawingObjectLayer.CHI)
        symbol.scale = drawScale / 25D
        symbol.xdata = "RCB_END_LEVEL_SYMBOL"
        symbol.is_ForSelectObject = False
        Draw_End_Annotation_Ex_Add_Labels(drawing, symbolX, lowBody.TopY, labels, height, drawScale)
        Return True
    End Function

    ''' <summary>Ghi A ở đỉnh, B ở đầu phải, C ở đầu trái của hai mái bằng block và bộ chữ cao độ hiện có.</summary>
    Private Function Draw_End_Annotation_Ex_Add_Roof_Levels(drawing As KCS_DrawingObjectData, x As Decimal, referenceY As Decimal, endOffset As Decimal, baseLevel As Decimal, span As cSTR_RCB_BEAM, options As cSTR_RCB_QuickBeamLevels, height As Decimal, drawScale As Integer, msg_error As List(Of String)) As Boolean
        For index As Integer = 0 To 2
            Dim offset As Decimal
            Dim name As String
            Select Case index
                Case 0
                    If Not options.ShowA Then Continue For
                    offset = span.StartLevel + span.RoofProfile.Rise
                    name = "A"
                Case 1
                    If Not options.ShowB Then Continue For
                    offset = endOffset
                    name = "B"
                Case Else
                    If Not options.ShowC Then Continue For
                    offset = span.StartLevel
                    name = "C"
            End Select
            Dim level As Decimal = baseLevel + offset / 1000D
            Dim labels As List(Of String) = Nothing
            If Not clsRCB_Elevation.Try_Format_End_Levels(level.ToString("0.000###", Globalization.CultureInfo.InvariantCulture), labels, msg_error) Then Return False
            For labelIndex As Integer = 0 To labels.Count - 1
                labels(labelIndex) = name & " " & labels(labelIndex)
            Next
            Dim symbolX As Decimal = x
            If index = 2 AndAlso Math.Abs(span.StartLevel - endOffset) < 2D * height Then symbolX += 8D * height
            Dim y As Decimal = referenceY + offset
            Dim symbol As cSTR_DrawingBlock = drawing.Add_Block("COS_CD", symbolX, y, ENUM_DrawingObjectLayer.CHI)
            symbol.scale = drawScale / 25D
            symbol.xdata = "RCB_QUICK_ROOF_LEVEL_" & name
            symbol.is_ForSelectObject = False
            Draw_End_Annotation_Ex_Add_Labels(drawing, symbolX, y, labels, height, drawScale)
        Next
        Return True
    End Function

    ''' <summary>Ghi mốc A tại đỉnh cao và B tại đỉnh thấp của dầm nhập nhanh bằng block/đường dẫn chung; không thay DIM hoặc hình học nhịp.</summary>
    Private Function Draw_End_Annotation_Ex_Add_Quick_Levels(drawing As KCS_DrawingObjectData, x As Decimal, referenceY As Decimal, endOffset As Decimal, baseLevel As Decimal, span As cSTR_RCB_BEAM, options As cSTR_RCB_QuickBeamLevels, height As Decimal, drawScale As Integer, msg_error As List(Of String)) As Boolean
        Dim startOffset As Decimal = span.StartLevel
        Dim identityPrefix As String = "RCB_QUICK_SLOPE_LEVEL_"
        If span.Type_Beam = ENUM_TYPE_NHANTHEP.Type4 Then
            If SYS_ConfigBeam.QuickSlopeLevels Is Nothing Then identityPrefix = "RCB_QUICK_TYPE4_LEVEL_"
        End If
        For index As Integer = 0 To 1
            Dim offset As Decimal
            Dim name As String
            If index = 0 Then
                If Not options.ShowA Then Continue For
                offset = Math.Max(startOffset, endOffset)
                name = "A"
            Else
                If Not options.ShowB Then Continue For
                offset = Math.Min(startOffset, endOffset)
                name = "B"
            End If
            Dim level As Decimal = baseLevel + offset / 1000D
            Dim labels As List(Of String) = Nothing
            If Not clsRCB_Elevation.Try_Format_End_Levels(level.ToString("0.000###", Globalization.CultureInfo.InvariantCulture), labels, msg_error) Then Return False
            For labelIndex As Integer = 0 To labels.Count - 1
                labels(labelIndex) = name & " " & labels(labelIndex)
            Next
            Dim y As Decimal = referenceY + offset
            Dim symbol As cSTR_DrawingBlock = drawing.Add_Block("COS_CD", x, y, ENUM_DrawingObjectLayer.CHI)
            symbol.scale = drawScale / 25D
            symbol.xdata = identityPrefix & name
            symbol.is_ForSelectObject = False
            Draw_End_Annotation_Ex_Add_Labels(drawing, x, y, labels, height, drawScale)
        Next
        Return True
    End Function

    ''' <summary>Thêm DIM Y mm bằng API chung về bên phải theo cặp mốc trên/dưới đã chuẩn bị, bỏ khoảng đo bằng 0.</summary>
    Private Sub Draw_End_Annotation_Ex_Add_Dimension(drawing As KCS_DrawingObjectData, x As Decimal, firstY As Decimal, lastY As Decimal, foot As Decimal, drawScale As Integer, identity As String)
        If firstY.KCS_Equals(lastY, 0.001D) Then Return
        drawing.Add_DIM_Y(x, Math.Min(firstY, lastY), Math.Max(firstY, lastY), foot, ENUM_SideValue.BottomRight, drawScale)
        Dim dimension As cSTR_DrawingDIM = DirectCast(drawing.Last(), cSTR_DrawingDIM)
        dimension.dim_linear_factor = 1D
        dimension.text_string = Math.Abs(lastY - firstY).ToString("0.##", Globalization.CultureInfo.InvariantCulture)
        dimension.xdata = "RCB_DIM_END_" & identity
        dimension.is_ForSelectObject = False
    End Sub

    ''' <summary>Dựng đường dẫn và chữ cao độ theo hệ số RCB_NET; giữ chân block, cỡ chữ và giá trị, kéo dài kệ sang phải khi chữ giao trục thật.</summary>
    Friend Sub Draw_End_Annotation_Ex_Add_Labels(drawing As KCS_DrawingObjectData, x As Decimal, y As Decimal, labels As List(Of String), height As Decimal, drawScale As Integer)
        Dim stemX As Decimal = x + 1.4D * 2.5D * drawScale
        Dim shelfLeft As Decimal = stemX - 1.2D * 2.5D * drawScale
        Dim shelfRight As Decimal = shelfLeft + 5.36D * 2.5D * drawScale
        Dim shelfY As Decimal = y + 1.84D * 2.5D * drawScale
        Dim stem As cSTR_DrawingLine = drawing.Add_Line(stemX, y, stemX, y + 4D * 2.5D * drawScale, ENUM_DrawingObjectLayer.CHI)
        stem.xdata = "RCB_END_LEVEL_LEADER"
        Dim shelf As cSTR_DrawingLine = drawing.Add_Line(shelfLeft, shelfY, shelfRight, shelfY, ENUM_DrawingObjectLayer.CHI)
        shelf.xdata = "RCB_END_LEVEL_LEADER"
        Dim levelLabels As New KCS_DrawingObjectData()
        For index As Integer = 0 To labels.Count - 1
            Dim textY As Decimal = shelfY + 0.4D * height + index * 1.4D * height
            Dim text = drawing.Add_Text(New cSTR_Point(shelfRight, textY), labels(index), height, 0D, ENUM_TextVAlign.Baseline, ENUM_TextHAlign.Right, ENUM_DrawingObjectLayer.TEXT)
            text.width_factor = 0.6D
            text.xdata = "RCB_END_LEVEL_TEXT_" & index.ToString(Globalization.CultureInfo.InvariantCulture)
            text.is_ForSelectObject = False
            levelLabels.Add(text)
        Next
        Dim axes = Data_Object.Where(Function(item) item.xdata IsNot Nothing AndAlso item.xdata.StartsWith("RCB_AXIS_", StringComparison.Ordinal)).ToList()
        Dim gap As Decimal = 0.2D * height
        For attempt As Integer = 0 To axes.Count
            Dim offsetX As Decimal = 0D
            For Each label In levelLabels
                Dim bounds = clsRCB_RebarNotes.Get_Note_Bounds(label)
                For Each axis In axes
                    Dim obstacle = clsRCB_RebarNotes.Get_Note_Bounds(axis)
                    obstacle.Inflate(CDbl(gap), CDbl(gap))
                    If bounds.IntersectsWith(obstacle) Then offsetX = Math.Max(offsetX, CDec(obstacle.Right - bounds.Left) + gap)
                Next
            Next
            If offsetX <= 0D Then Exit For
            clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(levelLabels, New cSTR_Point(offsetX, 0D))
            shelf.end_point.X += offsetX
        Next
    End Sub

    ''' <summary>
    ''' Dựng DIM gối, đai, trục và biên bê tông. Bản gốc dùng mốc chân chung thấp nhất cho ba nhóm DIM dưới; nguồn chia giữ mốc chân gối cục bộ. Nâng cả hàng DIM gia cường trên và đầu đường gióng 75 mm khi thép nằm trong thân dầm.
    ''' </summary>
    Private Sub RCB_Render_Ex_Dimensions(useLocalLowerOrigins As Boolean, Optional geometryOnly As Boolean = False)
        If SYS_ConfigBeam Is Nothing OrElse SYS_ConfigBeam.List_Beam Is Nothing OrElse SYS_ConfigBeam.List_Beam.Count = 0 OrElse List_Region_Beam.Count = 0 Then
            Return
        End If
        Dim minimumY As Decimal = List_Region_Beam.SelectMany(Function(region) region).Min(Function(point) point.Y)
        Dim maximumY As Decimal = List_Region_Beam.SelectMany(Function(region) region).Max(Function(point) point.Y)
        Dim lowestDrawnSupportY As Decimal = Decimal.MaxValue
        For supportIndex As Integer = 0 To SYS_ConfigBeam.List_Support.Count - 1
            Dim support As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(supportIndex)
            If support.type = ENUM_BeamSupportType.NONE OrElse supportIndex >= List_Region_Support.Count OrElse List_Region_Support(supportIndex).Count = 0 Then Continue For
            Dim supportPoints = List_Region_Support(supportIndex)
            Dim bottomY = supportPoints.Min(Function(point) point.Y)
            lowestDrawnSupportY = Math.Min(lowestDrawnSupportY, bottomY)
            Select Case support.type
                Case ENUM_BeamSupportType.BEAM, ENUM_BeamSupportType.CONSOLE, ENUM_BeamSupportType.END_BEARING
                    minimumY = Math.Min(minimumY, bottomY)
                    maximumY = Math.Max(maximumY, supportPoints.Max(Function(point) point.Y))
            End Select
        Next
        If SYS_ConfigBeam.IsFoundationBeam Then
            minimumY -= Math.Max(0, kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_LotMong_T1)
        End If
        Dim drawScale As Decimal = Math.Max(1, SYS_Config_Settings.DrawScale)
        Dim textHeight As Decimal = Get_TextHeight(CInt(drawScale))
        Dim normalFoot As Decimal = 3.2D * textHeight
        Dim smallFoot As Decimal = 2.4D * textHeight
        Dim dimensionOriginY As Decimal = minimumY - 6D * drawScale - 4D * drawScale
        Dim supportBottomY = minimumY
        If List_Region_Support.Count > 0 Then
            supportBottomY = List_Region_Support.SelectMany(Function(region) region).Min(Function(point) point.Y)
            dimensionOriginY = Math.Min(dimensionOriginY, supportBottomY)
        End If
        Dim stirrupFoot As Decimal = normalFoot
        If SYS_Config_Settings.Misc IsNot Nothing AndAlso SYS_Config_Settings.Misc.StirrupNoteOnDimension Then
            stirrupFoot = smallFoot
        End If
        Dim axisFoot As Decimal = 2D * normalFoot
        Dim lowerBottomY = supportBottomY
        Dim commonSupportBottomY As Decimal? = Nothing
        If Not useLocalLowerOrigins Then
            lowerBottomY = Math.Min(minimumY, lowestDrawnSupportY)
            commonSupportBottomY = lowerBottomY
            Dim lowerOriginY = clsRCB_DimensionLayout.Get_Lower_Origin_Y(CDbl(lowerBottomY), CInt(drawScale))
            dimensionOriginY = Math.Min(dimensionOriginY, CDec(lowerOriginY))
        End If
        RCB_Render_Ex_Support_Dimensions(dimensionOriginY, stirrupFoot, commonSupportBottomY)
        If Not geometryOnly Then RCB_Render_Ex_Stirrup_Dimensions(dimensionOriginY, stirrupFoot)
        RCB_Render_Ex_Axis_Dimensions(dimensionOriginY, axisFoot)
        For Each dimension In Data_Object.OfType(Of cSTR_DrawingDIM)()
            If dimension.xdata <> "RCB_DIM_STIRRUP" AndAlso dimension.xdata <> "RCB_DIM_AXIS" Then Continue For
            If dimension.dim_side <> ENUM_SideValue.BottomRight OrElse Math.Abs(dimension.y1 - dimension.y2) > 0.001 Then Continue For
            clsRCB_DimensionLayout.Set_Lower_Origin(dimension, CDbl(lowerBottomY))
        Next
        Dim upperOriginY As Decimal = maximumY + 10D * drawScale
        If Not SYS_ConfigBeam.ShowDetachedLongitudinalBars Then upperOriginY += 75D
        If Not geometryOnly Then
            Draw_Reinforcement_Dimensions(upperOriginY, smallFoot)
            If Not SYS_ConfigBeam.ShowDetachedLongitudinalBars Then Draw_Bottom_Dimensions()
        End If
        RCB_Render_Ex_Profile_Dimensions()
        RCB_Render_Ex_Profile_Dimensions_Ex_Type3_Rising(stirrupFoot)
        RCB_Render_Ex_Beam_Height_Dimensions()
    End Sub

    ''' <summary>
    ''' Thêm DIM ngang theo mm qua Add_DIM_X dùng chung, dùng cùng DIM style cho lớp trên/dưới; trả đối tượng để đặt lại gốc đo mà vẫn giữ hàng DIM và giá trị.
    ''' </summary>
    Friend Function RCB_Render_Ex_Add_Dimension_X(x1 As Decimal, x2 As Decimal, originY As Decimal, dimensionFoot As Decimal, identity As String, Optional side As ENUM_SideValue = ENUM_SideValue.BottomRight) As cSTR_DrawingDIM
        If x2 <= x1 Then
            Return Nothing
        End If
        Data_Object.Add_DIM_X(x1, x2, originY, dimensionFoot, side, Math.Max(1, SYS_Config_Settings.DrawScale))
        Dim dimension As cSTR_DrawingDIM = DirectCast(Data_Object.Last(), cSTR_DrawingDIM)
        dimension.dim_style_name = Get_DimStyle(dimension.dim_scale)
        dimension.dim_linear_factor = 1D
        dimension.text_string = (x2 - x1).ToString("0.##", Globalization.CultureInfo.InvariantCulture)
        dimension.xdata = identity
        dimension.is_ForSelectObject = False
        Return dimension
    End Function



    ''' <summary>
    ''' Cập nhật TextHeight_MID bằng chiều cao chữ chung tương ứng với tỷ lệ duy nhất trong cấu hình RCB hiện hành.
    ''' </summary>
    Sub RCB_Render_Ex_Get_Config_Text()
        TextHeight_MID = Get_TextHeight_MID(SYS_Config_Settings.DrawScale)
    End Sub

    ''' <summary>
    ''' Xóa bản vẽ mặt đứng, mặt cắt, các vùng hình học, đoạn biên và thép đã dựng để chuẩn bị một lượt render mới.
    ''' </summary>
    Sub RCB_Render_Ex_Clear_Data()
        Data_Object.Clear()
        Section_Data_Object.Clear()
        List_Region_Beam.Clear()
        List_Region_Support.Clear()
        List_Segment_Top.Clear()
        List_Segment_Bottom.Clear()
        List_Beam_Rebar_Rendered.Clear()
        _type3LowerRebar = Nothing
    End Sub

    Private Sub RCB_Render_Ex_Draw_Top_Bars()
        Try
            RCB_Render_Ex_Rebar_Top()
        Finally
            _type3LowerRebar = Nothing
        End Try
    End Sub

    ''' <summary>Dựng trước tuyến dưới khi có neo Type3 cần cao độ thực. Lượt dựng dưới chính thức vẫn xét tránh móc trên ở gối.</summary>
    Friend Function RCB_Render_Ex_Get_Type3_Lower_Rebar() As List(Of cSTR_Beam_Bar_Rendered_Info)
        If _type3LowerRebar Is Nothing Then
            Dim drawing = Data_Object
            Dim rendered = List_Beam_Rebar_Rendered
            Dim objectId = id_object
            Dim lowerBars = SYS_ConfigBeam.Design.Where(Function(bar) bar.Layer_ID = ENUM_Beam_Bar_Layer.BOTTOM).
                Select(Function(bar) New With {.Bar = bar, .Original = bar.Length_ORG, .Cut = bar.Length_CutRebar}).ToList()
            Try
                Data_Object = New KCS_DrawingObjectData()
                List_Beam_Rebar_Rendered = New List(Of cSTR_Beam_Bar_Rendered_Info)()
                RCB_Render_Ex_Rebar_Bottom()
                _type3LowerRebar = List_Beam_Rebar_Rendered
            Finally
                Data_Object = drawing
                List_Beam_Rebar_Rendered = rendered
                id_object = objectId
                For Each item In lowerBars
                    item.Bar.Length_ORG = item.Original
                    item.Bar.Length_CutRebar = item.Cut
                Next
            End Try
        End If
        Return _type3LowerRebar
    End Function

    ''' <summary>
    ''' Tăng bộ đếm đối tượng vẽ dùng chung id_object và trả ID mới để gán cho đối tượng được tạo trong lượt render.
    ''' </summary>
    Function RCB_Render_Ex_Get_Next_Object_ID() As Integer
        id_object += 1
        Return id_object
    End Function

#End Region

#End Region
End Module

