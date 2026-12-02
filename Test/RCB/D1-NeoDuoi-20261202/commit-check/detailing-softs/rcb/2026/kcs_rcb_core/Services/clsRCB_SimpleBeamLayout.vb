Imports System.Globalization
Imports System.Linq
Imports kcs_common.clsSYS_TYPE
Imports kcs_common.KCS_CTK_FileService
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Chuyển tám hàm mẫu RCB_NET sang DrawingVisual; Type 05 dùng cùng hàm hai mái Type 04 theo lựa chọn người dùng. Giữ nguyên tọa độ, mảnh thép, đai tượng trưng và công thức thống kê của nguồn cũ.</summary>
Friend Class clsRCB_SimpleBeamLayout
    ''' <summary>Model render tách rời, chỉ nhận cache đầu ra; không giữ model dự án sống.</summary>
    Private ReadOnly _model As cSTR_RCB_INFO
    ''' <summary>Thông số mẫu được chuyển từ model hiện tại, kích thước mm và cao độ m.</summary>
    Private ReadOnly _input As cSTR_RCB_Type4QuickInput
    ''' <summary>Số mẫu 01–09 xác định từ metadata nhập nhanh và hình học hiện tại.</summary>
    Private ReadOnly _typeId As Integer
    ''' <summary>Thông tin thép trên và dưới dùng đúng số lượng/đường kính đã nhập.</summary>
    Private ReadOnly _topBar As cSTR_BAR_INFO
    ''' <summary>Thông tin thép chủ dưới của mẫu hiện tại.</summary>
    Private ReadOnly _bottomBar As cSTR_BAR_INFO
    ''' <summary>Thông tin đai chính theo ô nhập nhanh.</summary>
    Private ReadOnly _stirrup As cSTR_BAR_INFO
    ''' <summary>Đầu ra mặt đứng dùng chung cho preview, Main và CAD.</summary>
    Private ReadOnly _drawing As KCS_DrawingObjectData
    ''' <summary>Các cạnh thép theo số hiệu cũ, thu trước khi ghép thành đường vật lý.</summary>
    Private ReadOnly _barEdges As New Dictionary(Of String, List(Of cSTR_Line))()
    ''' <summary>Các dòng CTK giữ đúng dạng, kích thước và số lượng tính từ hàm mẫu cũ.</summary>
    Private ReadOnly _schedule As New List(Of cSTR_CTK_Info)()
    ''' <summary>Các nét đai tượng trưng và cụm gia cường đúng vị trí của bản cũ.</summary>
    Private ReadOnly _stirrupLines As New List(Of cSTR_Line)()
    ''' <summary>Số đai thường từng miền, lấy từ đúng phép cộng làm tròn Integer của công thức CTK cũ.</summary>
    Private ReadOnly _runCounts As New List(Of Integer)()
    ''' <summary>Các cạnh thân bê tông, theo thứ tự biên trên rồi biên dưới của hàm mẫu.</summary>
    Private ReadOnly _boundary As New List(Of cSTR_Line)()
    ''' <summary>Các cạnh gối phục vụ cache tương tác, không bao gồm thân dầm.</summary>
    Private ReadOnly _supportEdges As New List(Of cSTR_Line)()
    ''' <summary>Vị trí cắt mặt đứng được dùng lại cho mặt cắt RBS.</summary>
    Private ReadOnly _sectionXs As New List(Of Decimal)()
    ''' <summary>Số hiệu nhóm thép đang thu; rỗng trong vùng cốt đai.</summary>
    Private _currentMark As String
    ''' <summary>True trong vùng dựng biên thân của từng hàm mẫu.</summary>
    Private _recordBoundary As Boolean
    ''' <summary>Thứ tự DIM để giữ XData riêng cho từng đối tượng.</summary>
    Private _dimensionIndex As Integer
    ''' <summary>Thứ tự ký hiệu mặt cắt để giữ XData riêng cho từng đối tượng.</summary>
    Private _sectionIndex As Integer
    ''' <summary>Điểm giữa đặt tên cấu kiện lấy trực tiếp từ công thức của mẫu cũ.</summary>
    Private _titlePoint As cSTR_Point
    ''' <summary>Khoảng vươn gối mặc định Config_Space_Y của RCB_NET, mm.</summary>
    Private Const SupportExtension As Decimal = 150D
    ''' <summary>Khoảng từ gối tới gốc DIM mặc định Config_DimSpace của RCB_NET, mm.</summary>
    Private Const DimensionOffset As Decimal = 100D
    ''' <summary>Chân DIM thường mặc định Config_DimFoot_Normal của RCB_NET, mm.</summary>
    Private Const DimensionFoot As Decimal = 200D
    ''' <summary>Chân DIM nhỏ mặc định Config_DimFoot_Small của RCB_NET, mm.</summary>
    Private Const SmallDimensionFoot As Decimal = 150D
    ''' <summary>Khoảng hàng DIM ngoài mặc định Config_DimFoot_withNotes của RCB_NET, mm.</summary>
    Private Const OuterDimensionFoot As Decimal = 300D
    ''' <summary>Chiều ngang ghi chú thép dọc mặc định của mẫu cũ, mm.</summary>
    Private Const BarNoteShelf As Decimal = 300D
    ''' <summary>Chiều ngang ghi chú đai mặc định của mẫu cũ, mm.</summary>
    Private Const StirrupNoteShelf As Decimal = 350D
    ''' <summary>Bước cụm đai gia cường R_Stirrup_GiaCuong_A mặc định trong RCB_NET, mm.</summary>
    Private Const ReinforcementSpacing As Integer = 50

    ''' <summary>Nhận diện đủ chín mẫu trên model một nhịp; model đã sửa sang cấu tạo ngoài mẫu tiếp tục đi qua renderer thông thường.</summary>
    Friend Shared Function Try_Read_Input(model As cSTR_RCB_INFO, ByRef typeId As Integer, ByRef input As cSTR_RCB_Type4QuickInput) As Boolean
        typeId = 0
        input = Nothing
        If Not clsRCB_QuickBeamEntry.Requires_Full_Rebar_Notes(model) OrElse model.IsFoundationBeam Then Return False
        If model.List_Support Is Nothing OrElse model.List_Support.Count <> 2 OrElse model.Design Is Nothing OrElse model.Design.Count <> 2 Then Return False
        For Each bar In model.Design
            If bar Is Nothing OrElse bar.Info Is Nothing OrElse bar.SNode Is Nothing OrElse bar.ENode Is Nothing Then Return False
            If bar.Loc_ID <> ENUM_Beam_Bar_Loc.I_BAR OrElse bar.SNode.AnchorByManual OrElse bar.ENode.AnchorByManual Then Return False
            If bar.PieceInfos?.Count > 0 OrElse bar.PieceAnchors?.Count > 0 OrElse bar.HiddenPieces?.Count > 0 Then Return False
            If bar.SNode.Type <> ENUM_TYPE_STARTEND.Kieu2 OrElse bar.ENode.Type <> ENUM_TYPE_STARTEND.Kieu2 Then Return False
            If bar.SNode.IsSpanStation OrElse bar.ENode.IsSpanStation OrElse bar.SNode.ID <> 0 OrElse bar.ENode.ID <> 1 Then Return False
        Next
        If model.List_Support.Any(Function(support) support Is Nothing OrElse support.type <> ENUM_BeamSupportType.COLUMN_TOP OrElse support.section Is Nothing OrElse support.section.B <= 0D OrElse support.section.Dx <> support.section.B / 2D) Then Return False
        Dim span As cSTR_RCB_BEAM = model.List_Beam(0)
        If span Is Nothing OrElse span.Section Is Nothing OrElse span.SubPoints.Count > 0 OrElse span.HasRetainedProfiles Then Return False
        If span.StirrupSettings Is Nothing Then Return False
        Dim topBars = model.Design.Where(Function(bar) bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP).ToList()
        Dim bottomBars = model.Design.Where(Function(bar) bar.Layer_ID = ENUM_Beam_Bar_Layer.BOTTOM).ToList()
        If topBars.Count <> 1 OrElse bottomBars.Count <> 1 Then Return False
        Dim result As New cSTR_RCB_Type4QuickInput()
        result.B = span.Section.B
        result.H = span.Section.H
        result.C1 = model.List_Support(0).section.B
        result.C2 = model.List_Support(1).section.B
        result.L = span.Length + (result.C1 + result.C2) / 2D
        result.TopBar = topBars(0).Info.Get_to_ShowText()
        result.BottomBar = bottomBars(0).Info.Get_to_ShowText()
        result.Stirrup = "D" & span.StirrupSettings.Fi.ToString(CultureInfo.InvariantCulture) & "a" & span.StirrupSettings.SpacingMiddle.ToString(CultureInfo.InvariantCulture)
        Dim delta As Decimal
        If model.QuickRoofLevels IsNot Nothing AndAlso span.Type_Beam = ENUM_TYPE_NHANTHEP.Roof AndAlso span.RoofProfile IsNot Nothing Then
            result.IsRoof = True
            result.PeakPosition = span.RoofProfile.PeakDistance + result.C1
            result.LeftRise = span.RoofProfile.Rise
            delta = span.EndLevel - span.StartLevel
            result.D1 = result.LeftRise - delta
            result.Levels = kcs_common.clsFunc_JSON.JSON_Make_Copy(model.QuickRoofLevels)
            typeId = 4
            If Math.Abs(result.PeakPosition - result.L / 2D) < 0.001D AndAlso Math.Abs(delta) < 0.001D Then
                typeId = 3
            ElseIf result.PeakPosition > result.L / 2D Then
                typeId = 5
            End If
        ElseIf span.Type_Beam = ENUM_TYPE_NHANTHEP.Type4 AndAlso span.List_Profile IsNot Nothing AndAlso span.List_Profile.Count = 2 Then
            Dim profile = span.List_Profile(0)
            If profile Is Nothing Then Return False
            delta = profile.Top
            result.D1 = Math.Abs(delta)
            result.SlopesDown = delta < 0D
            If model.QuickType4Levels IsNot Nothing Then
                result.L1 = profile.StartPoint
                result.L2 = profile.EndPoint - profile.StartPoint
                result.Levels = kcs_common.clsFunc_JSON.JSON_Make_Copy(model.QuickType4Levels)
                typeId = 2
                If result.SlopesDown Then typeId = 1
            ElseIf model.QuickSlopeLevels IsNot Nothing Then
                result.Levels = kcs_common.clsFunc_JSON.JSON_Make_Copy(model.QuickSlopeLevels)
                If result.SlopesDown Then
                    result.HorizontalLength = profile.StartPoint + result.C1
                    typeId = 8
                Else
                    result.HorizontalLength = result.L - result.C1 - profile.EndPoint
                    typeId = 9
                End If
            Else
                Return False
            End If
        ElseIf model.QuickSlopeLevels IsNot Nothing AndAlso span.Type_Beam = ENUM_TYPE_NHANTHEP.Default Then
            delta = span.EndLevel - span.StartLevel
            result.D1 = Math.Abs(delta)
            result.SlopesDown = delta < 0D
            result.Levels = kcs_common.clsFunc_JSON.JSON_Make_Copy(model.QuickSlopeLevels)
            typeId = 6
            If result.SlopesDown Then typeId = 7
        Else
            Return False
        End If
        If result.D1 <= 0D Then Return False
        input = result
        Return True
    End Function

    ''' <summary>Dựng mẫu trên model render, thu cache thép/số hiệu/thống kê và mặt cắt qua RBS hiện có; chỉ trả lỗi qua danh sách thao tác.</summary>
    Friend Shared Function Try_Render(model As cSTR_RCB_INFO, typeId As Integer, input As cSTR_RCB_Type4QuickInput, noteSettings As cSTR_RBS_NoteSettingsFile, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        Try
            Dim renderer As New clsRCB_SimpleBeamLayout(model, typeId, input)
            renderer.Render(noteSettings)
            Return True
        Catch ex As Exception
            msg_error.Add("Không dựng được mẫu dầm đơn giản " & typeId.ToString("00", CultureInfo.InvariantCulture) & ": " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Giữ bản render cùng dữ liệu mẫu và các thông tin thép nguồn; không thay cấu hình chung.</summary>
    Private Sub New(model As cSTR_RCB_INFO, typeId As Integer, input As cSTR_RCB_Type4QuickInput)
        _model = model
        _typeId = typeId
        _input = input
        _topBar = model.Design.First(Function(bar) bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP).Info
        _bottomBar = model.Design.First(Function(bar) bar.Layer_ID = ENUM_Beam_Bar_Layer.BOTTOM).Info
        _stirrup = New cSTR_BAR_INFO With {.Fi = model.List_Beam(0).StirrupSettings.Fi, .A = model.List_Beam(0).StirrupSettings.SpacingMiddle}
        _drawing = molRender.Data_Object
    End Sub

    ''' <summary>Chọn đúng hàm mẫu cũ trong hệ trục WPF rồi công bố các cache dùng chung.</summary>
    Private Sub Render(noteSettings As cSTR_RBS_NoteSettingsFile)
        Dim originY As Decimal = _model.List_Beam(0).StartLevel
        If _input.IsRoof Then
            originY += _input.LeftRise
        ElseIf Not _input.SlopesDown Then
            originY += _input.D1
        End If
        Dim origin As New cSTR_Point(-_input.C1 / 2D, originY)
        Select Case _typeId
            Case 1
                Render_Ex_Type_01(origin)
            Case 2
                Render_Ex_Type_02(origin)
            Case 3
                Render_Ex_Type_03(origin)
            Case 4, 5
                Render_Ex_Type_04(origin)
            Case 6
                Render_Ex_Type_06(origin)
            Case 7
                Render_Ex_Type_07(origin)
            Case 8
                Render_Ex_Type_08(origin)
            Case 9
                Render_Ex_Type_09(origin)
            Case Else
                Throw New ArgumentException("Số mẫu phải từ 01 đến 09.")
        End Select
        Render_Ex_Publish_Caches()
        Render_Ex_Assign_Marks()
        molFunc_RCB_Section.RCB_Render_Ex_Sections(noteSettings)
        Dim automaticLabels = _drawing.Where(Function(item) item.xdata IsNot Nothing AndAlso item.xdata.StartsWith("RCB_SECTION_LABEL_", StringComparison.Ordinal)).ToList()
        For Each item In automaticLabels
            _drawing.Remove(item)
        Next
    End Sub

    ''' <summary>Chiều cao chữ nhỏ của RCB_NET theo cấu hình chữ KCS và tỷ lệ hiện tại.</summary>
    Private ReadOnly Property SmallTextHeight As Decimal
        Get
            Return kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_TEXT_HEIGHT * SYS_Config_Settings.DrawScale
        End Get
    End Property

#Region "Adapter hinh hoc va primitive DrawingVisual"
    ''' <summary>Chuyển bộ ba điểm và hai độ lệch bên phải của RCB_NET sang phép offset/giao đường hiện có của common.</summary>
    Private Function Render_Ex_Offset_Intersection(x1 As Decimal, y1 As Decimal, x2 As Decimal, y2 As Decimal, x3 As Decimal, y3 As Decimal, firstOffset As Decimal, secondOffset As Decimal) As cSTR_Point
        Dim first = kcs_common.clsFunc_Math.Return_Offset_Line(New cSTR_Point(x1, y1), New cSTR_Point(x2, y2), -firstOffset)
        Dim second = kcs_common.clsFunc_Math.Return_Offset_Line(New cSTR_Point(x2, y2), New cSTR_Point(x3, y3), -secondOffset)
        Return kcs_common.clsFunc_Math.Return_Giao_Diem_Hai_Doan_Thang(first, second)
    End Function

    ''' <summary>Chuyển góc ngang/xiên Type 01 sang giao hai đường offset chung, giữ phía góc của công thức cũ.</summary>
    Private Function Render_Ex_Horizontal_Slope_Intersection(x2 As Decimal, y2 As Decimal, x3 As Decimal, y3 As Decimal, firstOffset As Decimal, secondOffset As Decimal) As cSTR_Point
        Dim slopeX As Decimal = x2 + Math.Abs(x3 - x2)
        Dim slopeY As Decimal = y2 - Math.Abs(y3 - y2)
        Return Render_Ex_Offset_Intersection(x2 - 1000D, y2, x2, y2, slopeX, slopeY, firstOffset, secondOffset)
    End Function

    ''' <summary>Chuyển tọa độ cực của AutoCAD sang điểm common; góc radian, chiều dài mm.</summary>
    Private Function Render_Ex_Polar_Point(x As Decimal, y As Decimal, length As Decimal, angle As Decimal) As cSTR_Point
        Dim point As New cSTR_Point(x + length, y)
        Return kcs_common.clsFunc_Math.Return_Xoay_Diem(point, New cSTR_Point(x, y), angle)
    End Function

    ''' <summary>Dùng phép đo khoảng cách common thay điểm Point3d của AutoCAD.</summary>
    Private Function Render_Ex_Distance(x1 As Decimal, y1 As Decimal, x2 As Decimal, y2 As Decimal) As Decimal
        Return kcs_common.clsFunc_Math.Return_Khoang_Cach(New cSTR_Point(x1, y1), New cSTR_Point(x2, y2))
    End Function

    ''' <summary>Chuyển làm tròn chiều dài từng đoạn của RCB_NET về bước 5 mm, ToEven như nguồn.</summary>
    Private Function Render_Ex_Round_Length(value As Decimal, stepLength As Integer) As Integer
        Return CInt(Math.Round(value / stepLength, MidpointRounding.ToEven) * stepLength)
    End Function

    ''' <summary>Đổi nhóm thu cạnh thép; giữ số hiệu tách mảnh của mẫu cũ.</summary>
    Private Sub Render_Ex_Set_Bar(mark As String)
        _currentMark = mark
        If String.IsNullOrEmpty(mark) Then Return
        If Not _barEdges.ContainsKey(mark) Then _barEdges.Add(mark, New List(Of cSTR_Line)())
    End Sub

    ''' <summary>Xuất nền/biên/trục/chỉ hoặc thu cạnh thép và đai để tạo metadata vật lý sau khi dựng.</summary>
    Private Sub Render_Ex_Add_Line(x1 As Decimal, y1 As Decimal, x2 As Decimal, y2 As Decimal, layer As ENUM_DrawingObjectLayer)
        Dim edge As New cSTR_Line(x1, y1, x2, y2)
        If layer = ENUM_DrawingObjectLayer.STEEL Then
            If String.IsNullOrEmpty(_currentMark) Then
                _stirrupLines.Add(edge)
                molRender.Draw_Rebar(_drawing, New List(Of cSTR_Point) From {edge.Get_P1(), edge.Get_P2()}, _stirrup, ENUM_DrawingObjectType.Line, layer, "RCB_SIMPLE_STIRRUP_" & (_stirrupLines.Count - 1).ToString(CultureInfo.InvariantCulture))
            Else
                _barEdges(_currentMark).Add(edge)
            End If
            Return
        End If
        If layer = ENUM_DrawingObjectLayer.BORDER Then
            If _recordBoundary Then
                _boundary.Add(edge)
            Else
                _supportEdges.Add(edge)
            End If
        End If
        _drawing.Add_Line(x1, y1, x2, y2, layer, "RCB_SIMPLE_" & layer.ToString())
    End Sub

    ''' <summary>Chuyển ký hiệu ngắt cột sang primitive breakline có sẵn.</summary>
    Private Sub Render_Ex_Add_Break(x1 As Decimal, x2 As Decimal, y As Decimal, size As Decimal)
        Dim item As cSTR_DrawingPolyline = _drawing.Add_BreakLine(New cSTR_Point(x1, y), New cSTR_Point(x2, y), CInt(size))
        item.layer = ENUM_DrawingObjectLayer.BORDER
        item.xdata = "RCB_SIMPLE_SUPPORT_BREAK"
    End Sub

    ''' <summary>Dựng DIM ngang từ trái sang phải để dấu chân luôn chọn đúng phía trên/dưới, giữ mốc đo và giá trị mm của mẫu.</summary>
    Private Sub Render_Ex_Add_Dimension_X(x1 As Decimal, x2 As Decimal, y As Decimal, foot As Decimal)
        _dimensionIndex += 1
        Dim side As ENUM_SideValue = ENUM_SideValue.TopLeft
        If foot < 0D Then side = ENUM_SideValue.BottomRight
        _drawing.Add_DIM_X(Math.Min(x1, x2), Math.Max(x1, x2), y, Math.Abs(foot), side, SYS_Config_Settings.DrawScale)
        Dim item As cSTR_DrawingDIM = DirectCast(_drawing.Last(), cSTR_DrawingDIM)
        item.dim_linear_factor = 1D
        item.text_string = Math.Abs(x2 - x1).ToString("0.##", CultureInfo.InvariantCulture)
        item.xdata = "RCB_SIMPLE_DIM_X_" & _dimensionIndex.ToString(CultureInfo.InvariantCulture)
        _drawing.Add(item)
    End Sub

    ''' <summary>Dựng DIM đứng từ dưới lên như dầm full để dấu chân luôn chọn đúng phía phải/trái, giữ mốc đo và giá trị mm của mẫu.</summary>
    Private Sub Render_Ex_Add_Dimension_Y(x As Decimal, y1 As Decimal, y2 As Decimal, foot As Decimal)
        _dimensionIndex += 1
        Dim side As ENUM_SideValue = ENUM_SideValue.BottomRight
        If foot < 0D Then side = ENUM_SideValue.TopLeft
        _drawing.Add_DIM_Y(x, Math.Min(y1, y2), Math.Max(y1, y2), Math.Abs(foot), side, SYS_Config_Settings.DrawScale)
        Dim item As cSTR_DrawingDIM = DirectCast(_drawing.Last(), cSTR_DrawingDIM)
        item.dim_linear_factor = 1D
        item.text_string = Math.Abs(y2 - y1).ToString("0.##", CultureInfo.InvariantCulture)
        item.xdata = "RCB_SIMPLE_DIM_Y_" & _dimensionIndex.ToString(CultureInfo.InvariantCulture)
        _drawing.Add(item)
    End Sub

    ''' <summary>Thu móc L đầu trái thành hai cạnh danh nghĩa; primitive thép chung xử lý bo góc.</summary>
    Private Sub Render_Ex_Add_Left_L(x1 As Decimal, y1 As Decimal, x2 As Decimal, y2 As Decimal)
        Render_Ex_Add_Line(x1, y1, x1, y2, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Add_Line(x1, y2, x2, y2, ENUM_DrawingObjectLayer.STEEL)
    End Sub

    ''' <summary>Thu móc L đầu phải thành hai cạnh danh nghĩa cùng cách dựng của bản cũ.</summary>
    Private Sub Render_Ex_Add_Right_L(x1 As Decimal, y1 As Decimal, x2 As Decimal, y2 As Decimal)
        Render_Ex_Add_Line(x2, y1, x2, y2, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Add_Line(x2, y2, x1, y2, ENUM_DrawingObjectLayer.STEEL)
    End Sub

    ''' <summary>Đặt đủ một hoặc năm đai theo đầu mốc, hướng, khoảng lùi 50 và bước cụm của RCB_NET; đai xiên vuông góc thân.</summary>
    Private Function Render_Ex_Stirrup_Group(start As cSTR_Point, angle As Decimal, firstDistance As Integer, spacing As Integer, height As Decimal, count As Integer) As List(Of cSTR_Line)
        Dim result As New List(Of cSTR_Line)()
        For index As Integer = 0 To count - 1
            Dim first = Render_Ex_Polar_Point(start.X, start.Y, firstDistance + index * spacing, angle)
            Dim last = Render_Ex_Polar_Point(first.X, first.Y, height, angle + CDec(Math.PI / 2D))
            result.Add(New cSTR_Line(first, last))
        Next
        Return result
    End Function

    ''' <summary>Xuất từng nét trong cụm đai, giữ đường điểm đúng theo hướng thân.</summary>
    Private Sub Render_Ex_Draw_Stirrup_Group(lines As List(Of cSTR_Line))
        For Each edge In lines
            Render_Ex_Add_Line(edge.X1, edge.Y1, edge.X2, edge.Y2, ENUM_DrawingObjectLayer.STEEL)
        Next
    End Sub

    ''' <summary>Vẽ cụm số hiệu và quy cách đai tại tâm mẫu; bán kính vòng bằng chiều cao chữ nhỏ.</summary>
    Private Sub Render_Ex_Add_Stirrup_Mark(x As Decimal, y As Decimal, mark As String)
        Dim identity As String = "RCB_SIMPLE_STIRRUP_NOTE_" & mark
        Dim markRadius As Decimal = molRender.Draw_Rebar_Note_Ex_Get_Mark_Radius(SmallTextHeight)
        _drawing.Add_Circle(x, y, markRadius, ENUM_DrawingObjectLayer.SOTHEP_CIRCLE).xdata = identity
        Render_Ex_Add_Text(x, y, mark, SmallTextHeight, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.SOTHEP_TEXT, identity)
        Dim caption = kcs_common.clsFunc.Return_Bar_Notes_Fi_A(_stirrup.Fi, _stirrup.A)
        Dim captionX = x + markRadius + SYS_Config_Settings.DrawScale
        Render_Ex_Add_Text(captionX, y, caption, SmallTextHeight, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Left, ENUM_DrawingObjectLayer.TEXT, identity)
    End Sub

    ''' <summary>Thu điểm căn giữa tên từ mẫu RCB_NET; Main cung cấp tên wrapper khi ghép bản vẽ nên không lặp tên trong model dầm.</summary>
    Private Sub Render_Ex_Record_Title(x As Decimal, y As Decimal)
        _titlePoint = New cSTR_Point(x, y)
    End Sub

    ''' <summary>Vẽ chữ bằng common với font/hệ số rộng đang dùng; không tạo Style hoặc TextTemplate riêng.</summary>
    Private Sub Render_Ex_Add_Text(x As Decimal, y As Decimal, caption As String, height As Decimal, vertical As ENUM_TextVAlign, horizontal As ENUM_TextHAlign, layer As ENUM_DrawingObjectLayer, identity As String, Optional angle As Decimal = 0D)
        Dim item = _drawing.Add_Text(New cSTR_Point(x, y), caption, height, angle, vertical, horizontal, layer)
        item.width_factor = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Text_WidthFactor
        item.xdata = identity
    End Sub

    ''' <summary>Chuyển ghi chú RCB_NET sang cụm số/vòng, đường dẫn hai đoạn, stick tùy chọn và chữ; không chạy lại né ghi chú của dầm nhiều nhịp.</summary>
    Private Sub Render_Ex_Add_Bar_Note(mark As String, caption As String, x As Decimal, shelf As Decimal, y As Decimal, targetY As Decimal, withStick As Boolean)
        Dim identity As String = Render_Ex_Get_Bar_Note_Tag(mark)
        If caption.Contains("@") OrElse caption.Contains("a") Then identity = "RCB_SIMPLE_STIRRUP_NOTE_" & mark & "_I"
        Dim circleX As Decimal = x + shelf
        Dim markRadius As Decimal = molRender.Draw_Rebar_Note_Ex_Get_Mark_Radius(SmallTextHeight)
        _drawing.Add_Circle(circleX, y, markRadius, ENUM_DrawingObjectLayer.SOTHEP_CIRCLE).xdata = identity
        Render_Ex_Add_Text(circleX, y, mark, SmallTextHeight, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.SOTHEP_TEXT, identity)
        Dim direction As Decimal = -1D
        Dim horizontal As ENUM_TextHAlign = ENUM_TextHAlign.Right
        Dim textX As Decimal = circleX - markRadius - SYS_Config_Settings.DrawScale
        If shelf < 0D Then
            direction = 1D
            horizontal = ENUM_TextHAlign.Left
            textX = circleX + markRadius + SYS_Config_Settings.DrawScale
        End If
        _drawing.Add_Polyline(New List(Of cSTR_Point) From {New cSTR_Point(circleX + direction * markRadius, y), New cSTR_Point(x, y), New cSTR_Point(x, targetY)}, ENUM_DrawingObjectLayer.CHI, identity)
        If withStick Then Render_Ex_Add_Stick(x, targetY, identity)
        Render_Ex_Add_Text(textX, y + SYS_Config_Settings.DrawScale, caption, SmallTextHeight, ENUM_TextVAlign.Bottom, horizontal, ENUM_DrawingObjectLayer.TEXT, identity)
    End Sub

    ''' <summary>Lấy khóa nhóm ghi chú theo số hiệu gốc của mẫu, trước khi đánh lại số hiển thị.</summary>
    Private Function Render_Ex_Get_Bar_Note_Tag(mark As String) As String
        Dim prefix As String = "RCB_BOTTOM_IM_NOTE_0_SIMPLE_"
        If Render_Ex_Is_Top_Mark(mark) Then prefix = "RCB_TOP_IM_NOTE_0_SIMPLE_"
        Return prefix & mark & "_I"
    End Function

    ''' <summary>Chuyển ghi chú chỉ có đường ngang của cụm đai sang cùng bộ dựng, giữ nguyên cao độ và stick đã chọn trong source.</summary>
    Private Sub Render_Ex_Add_Horizontal_Note(mark As String, caption As String, x As Decimal, shelf As Decimal, y As Decimal, withStick As Boolean)
        Render_Ex_Add_Bar_Note(mark, caption, x, shelf, y, y, withStick)
    End Sub

    ''' <summary>Vẽ stick chéo tại chân chỉ bằng kích thước tỷ lệ của bộ dựng KCS.</summary>
    Private Sub Render_Ex_Add_Stick(x As Decimal, y As Decimal, Optional identity As String = "RCB_SIMPLE_NOTE_STICK")
        Dim half As Decimal = 0.75D * SYS_Config_Settings.DrawScale
        _drawing.Add_Line(x - half, y - half, x + half, y + half, ENUM_DrawingObjectLayer.CHI, identity)
    End Sub

    ''' <summary>Giữ vạch/tên cắt thẳng của các mẫu có thân ngang và thu X để mặt cắt tra đúng mảnh.</summary>
    Private Sub Render_Ex_Add_Section_Y(x As Decimal, bottom As Decimal, top As Decimal, label As String)
        Render_Ex_Add_Section_Angle(x, bottom - 1.5D * SmallTextHeight * 1.6D, 0D, label)
        Render_Ex_Add_Section_Angle(x, top + 1.5D * SmallTextHeight * 1.6D, 0D, label)
    End Sub

    ''' <summary>Giữ hướng và vị trí ký hiệu cắt của thân xiên như RCB_NET; dữ liệu mặt cắt dùng lại cùng X hợp lệ.</summary>
    Private Sub Render_Ex_Add_Section_Angle(x As Decimal, y As Decimal, angle As Decimal, label As String)
        _sectionIndex += 1
        Dim identity As String = "RCB_SIMPLE_SECTION_" & _sectionIndex.ToString(CultureInfo.InvariantCulture)
        Dim height As Decimal = SmallTextHeight * 1.6D
        Dim first = Render_Ex_Polar_Point(x, y, 0.75D * height, angle - CDec(Math.PI / 2D))
        Dim last = Render_Ex_Polar_Point(x, y, 0.75D * height, angle + CDec(Math.PI / 2D))
        _drawing.Add_Line(first, last, ENUM_DrawingObjectLayer.TEXT_TMC, identity)
        Dim text = Render_Ex_Polar_Point(x, y, -25D, angle)
        Render_Ex_Add_Text(text.X, text.Y, label, height, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Right, ENUM_DrawingObjectLayer.TEXT_TMC, identity, angle)
        If Not _sectionXs.Any(Function(value) Math.Abs(value - x) < 1D) Then _sectionXs.Add(x)
    End Sub

    ''' <summary>Đọc cao độ mốc A/B/C từ cao độ đầu trái model, không thay cao độ hoặc lựa chọn đã lưu.</summary>
    Private Function Render_Ex_Level(reference As String) As Decimal
        Dim leftLevel As Decimal = 0D
        If _model.Level.Count > 0 Then Decimal.TryParse(_model.Level(0), NumberStyles.Float, CultureInfo.InvariantCulture, leftLevel)
        Dim delta As Decimal = _input.D1
        If _input.SlopesDown Then delta = -delta
        If _input.IsRoof Then
            If reference = "A" Then Return leftLevel * 1000D + _input.LeftRise
            If reference = "C" Then Return leftLevel * 1000D
            Return leftLevel * 1000D + _input.LeftRise - _input.D1
        End If
        If reference = "A" Then Return leftLevel * 1000D + Math.Max(0D, delta)
        Return leftLevel * 1000D + Math.Min(0D, delta)
    End Function

    ''' <summary>Vẽ block COS_CD, đường dẫn và chữ cao độ bằng cùng bộ dựng của dầm full cho CAD và preview.</summary>
    Private Sub Render_Ex_Add_Level(x As Decimal, y As Decimal, level As Decimal)
        Dim labels As List(Of String) = Nothing
        Dim msg_error As New List(Of String)()
        If Not clsRCB_Elevation.Try_Format_End_Levels(level.ToString(CultureInfo.InvariantCulture), labels, msg_error) Then Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        Dim symbol As cSTR_DrawingBlock = _drawing.Add_Block("COS_CD", CDbl(x), CDbl(y), ENUM_DrawingObjectLayer.CHI)
        symbol.scale = SYS_Config_Settings.DrawScale / 25D
        symbol.xdata = "RCB_SIMPLE_LEVEL_SYMBOL"
        symbol.is_ForSelectObject = False
        molRender.Draw_End_Annotation_Ex_Add_Labels(_drawing, x, y, labels, SmallTextHeight, SYS_Config_Settings.DrawScale)
    End Sub

    ''' <summary>Thu dòng CTK bằng kiểu dùng chung; giữ nguyên làm tròn và số lượng của source cũ, không tự gộp số hiệu.</summary>
    Private Sub Render_Ex_Add_Schedule(shape As Integer, mark As String, diameter As Decimal, quantity As Decimal, ParamArray lengths As Decimal())
        Dim record As New cSTR_CTK_Info With {.DataType = ENUM_ThongKe_DataType.Thong_Ke, .Type_ID = shape, .label = mark, .Fi = CInt(diameter), .SL = CInt(quantity), .xData = "RCB_SIMPLE_BEAM"}
        If lengths.Length > 0 Then record.L1 = CInt(lengths(0))
        If lengths.Length > 1 Then record.L2 = CInt(lengths(1))
        If lengths.Length > 2 Then record.L3 = CInt(lengths(2))
        If lengths.Length > 3 Then record.L4 = CInt(lengths(3))
        If shape = 13 Then record.M = record.Cal_M()
        _schedule.Add(record)
    End Sub
#End Region

#Region "Cong thuc tung mau RCB_NET"
    ''' <summary>Chuyển nguyên các mốc và công thức Draw_Beam_Single_Type_01 của RCB_NET sang các adapter DrawingVisual dùng chung.</summary>
    Private Sub Render_Ex_Type_01(P1 As cSTR_Point)
        Dim SYS_Draw_Scale As Decimal = SYS_Config_Settings.DrawScale
        Dim L As Decimal = _input.L
        Dim L1 As Decimal = _input.L1
        Dim L2 As Decimal = _input.L2
        Dim C1 As Decimal = _input.C1
        Dim C2 As Decimal = _input.C2
        Dim D As Decimal = _input.D1
        Dim B As Decimal = _input.B
        Dim H As Decimal = _input.H

        Dim Xo As Decimal = P1.X
        Dim Yo As Decimal = P1.Y
        Dim X1 As Decimal = Xo
        Dim X2 As Decimal = X1 + C1
        Dim X3 As Decimal = X2 + L1
        Dim X4 As Decimal = X3 + L2
        Dim X5 As Decimal = X1 + L - C2
        Dim X6 As Decimal = X5 + C2
        Dim X7 As Decimal = X2
        Dim X10 As Decimal = X5
        Dim Y1 As Decimal = Yo
        Dim Y2 As Decimal = Y1
        Dim Y3 As Decimal = Y1
        Dim Y4 As Decimal = Y1 - D
        Dim Y5 As Decimal = Y4
        Dim Y6 As Decimal = Y5
        Dim Y7 As Decimal = Y2 - H
        Dim Y8 As Decimal = Y7
        Dim Y9 As Decimal = Y4 - H
        Dim Y10 As Decimal = Y9
        Dim Anfa As Decimal = Math.Atan2(Y4 - Y3, X4 - X3)
        Dim Dx As Decimal = H * (1 - Math.Cos(Anfa)) / Math.Sin(-Anfa)
        Dim X8 As Decimal = X3 - Dx
        Dim X9 As Decimal = X4 - Dx
        Dim Ymin As Decimal = Y10 - SupportExtension
        Dim Ymax As Decimal = Y1 + SupportExtension
        Dim Ydmin As Decimal = Ymin - DimensionOffset
        Dim Ydmax As Decimal = Ymax + DimensionOffset
        Dim Xdmin As Decimal = X1 - DimensionOffset
        Dim Xdmax As Decimal = X6 + DimensionOffset
        'AXIS
        Render_Ex_Add_Line(Xdmin, Y3, Xdmax, Y3, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(Xdmin, Y5, Xdmax, Y5, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(X1, Ydmin, X1, Ydmax, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(X6, Ydmin, X6, Ydmax, ENUM_DrawingObjectLayer.AXIS)
        'Goi ben trai
        Render_Ex_Add_Line(X1, Ymin, X1, Ymax, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X2, Ymin, X2, Y7, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X2, Y2, X2, Ymax, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X1, X2, Ymin, 25)
        Render_Ex_Add_Break(X1, X2, Ymax, 25)
        'Goi ben phai
        Render_Ex_Add_Line(X6, Ymin, X6, Ymax, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X5, Ymin, X5, Y10, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X5, Y5, X5, Ymax, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X5, X6, Ymin, 25)
        Render_Ex_Add_Break(X5, X6, Ymax, 25)
        _recordBoundary = True
        'Dam
        Render_Ex_Add_Line(X2, Y2, X3, Y3, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X3, Y3, X4, Y4, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X4, Y4, X5, Y5, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X7, Y7, X8, Y8, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X8, Y8, X9, Y9, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X9, Y9, X10, Y10, ENUM_DrawingObjectLayer.BORDER)
        _recordBoundary = False
        'DIM X Bottom
        Dim DimFoot As Decimal = DimensionFoot
        Dim DimFoot1 As Decimal = OuterDimensionFoot
        Dim DimFoot2 As Decimal = SmallDimensionFoot
        Render_Ex_Add_Dimension_X(X1, X2, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X2, X5, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X5, X6, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X1, X6, Ydmin, -DimFoot - DimFoot1)
        Render_Ex_Record_Title(X1 / 2 + X6 / 2, Ydmin - DimFoot - DimFoot1 - 2.5 * (2D * SmallTextHeight))
        'Ghi chu cot dai
        Render_Ex_Add_Stirrup_Mark(X7 / 2 + X10 / 2 - 2 * SmallTextHeight, Ydmin - DimFoot - 1.2 * SmallTextHeight, "5")
        'DIM X Top
        Render_Ex_Add_Dimension_X(X1, X2, Ydmax, DimFoot)
        Render_Ex_Add_Dimension_X(X2, X3, Ydmax, DimFoot)
        Render_Ex_Add_Dimension_X(X3, X4, Ydmax, DimFoot)
        Render_Ex_Add_Dimension_X(X4, X5, Ydmax, DimFoot)
        Render_Ex_Add_Dimension_X(X5, X6, Ydmax, DimFoot)
        'DIM Y
        Render_Ex_Add_Dimension_Y(Xdmax, Y3, Y5, DimFoot)
        Render_Ex_Add_Dimension_Y(Xdmax, Y5, Y10, DimFoot)
        'LEVEL
        If _input.Levels.ShowA = True Then Render_Ex_Add_Level(Xdmax + DimFoot + SYS_Draw_Scale, Y1, Render_Ex_Level("A") / 1000)
        If _input.Levels.ShowB = True Then Render_Ex_Add_Level(Xdmax + DimFoot + SYS_Draw_Scale, Y6, Render_Ex_Level("B") / 1000)
        Render_Ex_Set_Bar("3")
        'THEP
        Dim Ao As Decimal = (30D * SYS_Config_Settings.DrawScale / 25D)
        Dim Xt1 As Decimal = X1 + Ao
        Dim Yt1 As Decimal = Y1 - Ao
        Dim Xt1A As Decimal = Xt1
        Dim Yt1A As Decimal = Y7 + Ao
        Dim xPoint3 As cSTR_Point = Render_Ex_Horizontal_Slope_Intersection(X3, Y3, X4, Y4, Ao, Ao)
        Dim Xt3 As Decimal = xPoint3.X
        Dim Yt3 As Decimal = xPoint3.Y
        Render_Ex_Add_Left_L(Xt1A, Yt1A, Xt3, Yt3)
        Dim xPoint4A As cSTR_Point = Render_Ex_Horizontal_Slope_Intersection(X4, Y4, X3, Y3, H - 2 * Ao, Ao)
        Dim Xt4A As Decimal = xPoint4A.X
        Dim Yt4A As Decimal = xPoint4A.Y
        Render_Ex_Add_Line(Xt3, Yt3, Xt4A, Yt4A, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar("4")
        Dim xPoint4B As cSTR_Point = Render_Ex_Horizontal_Slope_Intersection(X4, Y4, X3, Y3, Ao, H - 2 * Ao)
        Dim Xt4B As Decimal = xPoint4B.X
        Dim Yt4B As Decimal = xPoint4B.Y
        Dim Xt6 As Decimal = X6 - Ao
        Dim Yt6 As Decimal = Y6 - Ao
        Dim Xt6A As Decimal = X6
        Dim Yt6A As Decimal = Y10 + Ao
        Render_Ex_Add_Right_L(Xt4B, Yt6A, Xt6, Yt6)
        Render_Ex_Set_Bar("1")
        Dim Xt7 As Decimal = X1 + 2 * Ao
        Dim Yt7 As Decimal = Y7 + Ao
        Dim xPoint8A As cSTR_Point = Render_Ex_Horizontal_Slope_Intersection(X3, Y3, X4, Y4, H - Ao, 2 * Ao)
        Dim Xt8A As Decimal = xPoint8A.X
        Dim Yt8A As Decimal = xPoint8A.Y
        Render_Ex_Add_Line(Xt7, Yt7, Xt8A, Yt8A, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar("2")
        Dim xPoint8B As cSTR_Point = Render_Ex_Horizontal_Slope_Intersection(X3, Y3, X4, Y4, 2 * Ao, H - Ao)
        Dim Xt8B As Decimal = xPoint8B.X
        Dim Yt8B As Decimal = xPoint8B.Y
        Dim xPoint9 As cSTR_Point = Render_Ex_Horizontal_Slope_Intersection(X4, Y4, X3, Y3, H - Ao, H - Ao)
        Dim Xt9 As Decimal = xPoint9.X
        Dim Yt9 As Decimal = xPoint9.Y
        Render_Ex_Add_Line(Xt8B, Yt8B, Xt9, Yt9, ENUM_DrawingObjectLayer.STEEL)
        Dim Xt10 As Decimal = X6 - 2 * Ao
        Dim Yt10 As Decimal = Y10 + Ao
        Render_Ex_Add_Line(Xt9, Yt9, Xt10, Yt10, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar(Nothing)
        'COT DAI
        Dim Agc As Decimal = ReinforcementSpacing  ' SYS_Beam_Single_Info.Rebar_Stirrup_GiaCuong.A
        Render_Ex_Add_Line(X2 + 50, Yt1, X2 + 50, Yt7, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Add_Line(X5 - 50, Yt6, X5 - 50, Yt10, ENUM_DrawingObjectLayer.STEEL)
        Dim xPoint8 As cSTR_Point = Render_Ex_Horizontal_Slope_Intersection(X3, Y3, X4, Y4, H - Ao, H - Ao)
        Dim Array_DaiGiaCuong As List(Of cSTR_Line) = Render_Ex_Stirrup_Group(xPoint8, Anfa, 50, Agc, H - 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint8, 0, -50, -Agc, H - 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Dim xPoint4 As cSTR_Point = Render_Ex_Horizontal_Slope_Intersection(X4, Y4, X3, Y3, Ao, Ao)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint4, 0, 50, Agc, -H + 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint4, Anfa, -50, -Agc, -H + 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)

        'Bar Notes
        Dim xSpace As Decimal = BarNoteShelf
        Dim xSpace1 As Decimal = StirrupNoteShelf
        Dim Xn1 As Decimal = Math.Max(X2 + xSpace + 150, X1 / 2 + X3 / 2)
        Dim Yn1 As Decimal = Y7 - (6D * SYS_Config_Settings.DrawScale)
        Dim Xn2 As Decimal = Math.Min(X5 - 200, X9 / 2 + X10 / 2)
        Dim Yn2 As Decimal = Y10 - (6D * SYS_Config_Settings.DrawScale)
        Dim Xn3 As Decimal = Xn1
        Dim Yn3 As Decimal = Y2 + (4D * SYS_Config_Settings.DrawScale)
        Dim Xn4 As Decimal = Xn2
        Dim Yn4 As Decimal = Y5 + (4D * SYS_Config_Settings.DrawScale)
        Dim Xn5 As Decimal = xPoint4.X + 50 + 2.5 * Agc
        Dim Yn5 As Decimal = Yn2
        Dim Yn5A As Decimal = Y9 + H / 2
        Render_Ex_Add_Bar_Note("1", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_bottomBar.N, _bottomBar.Fi), Xn1, -xSpace, Yn1, Yt7, True)
        Render_Ex_Add_Bar_Note("2", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_bottomBar.N, _bottomBar.Fi), Xn2, -xSpace, Yn2, Yt10, True)
        Render_Ex_Add_Bar_Note("3", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_topBar.N, _topBar.Fi), Xn3, -xSpace, Yn3, Yt1, True)
        Render_Ex_Add_Bar_Note("4", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_topBar.N, _topBar.Fi), Xn4, -xSpace, Yn4, Yt6, True)
        Render_Ex_Add_Section_Y(Xn1 + 100, Y7, Y2, "1")
        Render_Ex_Add_Section_Y(Xn2 + 100, Y10, Y5, "1")
        'Ghi chú đai gia cường
        Render_Ex_Add_Line(xPoint4.X + 50, Yn5A, xPoint4.X + 50 + 4 * Agc, Yn5A, ENUM_DrawingObjectLayer.CHI)
        Render_Ex_Add_Stick(xPoint4.X + 50, Yn5A)
        Render_Ex_Add_Stick(xPoint4.X + 50 + 4 * Agc, Yn5A)
        Render_Ex_Add_Bar_Note("5", kcs_common.clsFunc.Return_Bar_Notes_Fi_A(_stirrup.Fi, Agc), Xn5, -xSpace1, Yn5, Yn5A, False)
        'Thong ke
        'With TK_List(TK_Num)
        '    .A_Symbol = 1
        '    .B_Name = SYS_Beam_Single_Info.GEI_Label
        '    .E_SL = SYS_Beam_Single_Info.GEI_Quantity
        '    '.D_Fi = Full_Beam_Concrete_Volumn()
        'End With
        Dim Ls1, Ls2, Ls3 As Decimal
        Dim Fi1 As Decimal = _bottomBar.Fi
        Dim N1 As Decimal = _bottomBar.N
        Dim Fi2 As Decimal = _topBar.Fi
        Dim N2 As Decimal = _topBar.N
        Dim Fi3 As Decimal = _stirrup.Fi
        Dim A3 As Decimal = _stirrup.A
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt7, Yt7, Xt8A, Yt8A), 5)
        Render_Ex_Schedule_Straight(1, "1", Fi1, N1, Ls2)
        Ls1 = Render_Ex_Round_Length(Render_Ex_Distance(Xt8B, Yt8B, Xt9, Yt9), 5)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt9, Yt9, Xt10, Yt10), 5)
        Render_Ex_Add_Schedule(17, "2", Fi1, N1, Ls1, Ls2)
        Ls1 = Render_Ex_Round_Length(Render_Ex_Distance(Xt1A, Yt1A, Xt1, Yt1), 5)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt1, Yt1, Xt3, Yt3), 5)
        Ls3 = Render_Ex_Round_Length(Render_Ex_Distance(Xt3, Yt3, Xt4A, Yt4A), 5)
        Render_Ex_Add_Schedule(16, "3", Fi2, N2, Ls1, Ls2, Ls3)
        Ls1 = Render_Ex_Round_Length(Render_Ex_Distance(Xt6, Yt6, Xt6A, Yt6A), 5)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt4B, Yt4B, Xt6, Yt6), 5)
        Render_Ex_Add_Schedule(5, "4", Fi2, N2, Ls1, Ls2)
        Ls1 = B - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Ls2 = H - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Dim N3 As Integer = 20
        Dim previousRunCount1 As Integer = N3
        N3 += (Render_Ex_Distance(X7, Y7, X8, Y8) - 4 * Agc - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount1)
        Dim previousRunCount2 As Integer = N3
        N3 += (Render_Ex_Distance(X8, Y8, X9, Y9) - 8 * Agc - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount2)
        Dim previousRunCount3 As Integer = N3
        N3 += (Render_Ex_Distance(X4, Y4, X5, Y5) - 4 * Agc - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount3)
        Render_Ex_Add_Schedule(13, "5", Fi3, N3, Ls1, Ls2)

    End Sub

    ''' <summary>Chuyển nguyên các mốc và công thức Draw_Beam_Single_Type_02 của RCB_NET sang các adapter DrawingVisual dùng chung.</summary>
    Private Sub Render_Ex_Type_02(P1 As cSTR_Point)
        Dim SYS_Draw_Scale As Decimal = SYS_Config_Settings.DrawScale
        Dim L As Decimal = _input.L
        Dim L1 As Decimal = _input.L1
        Dim L2 As Decimal = _input.L2
        Dim C1 As Decimal = _input.C1
        Dim C2 As Decimal = _input.C2
        Dim D As Decimal = _input.D1
        Dim B As Decimal = _input.B
        Dim H As Decimal = _input.H

        Dim Xo As Decimal = P1.X
        Dim Yo As Decimal = P1.Y
        Dim X1 As Decimal = Xo
        Dim X2 As Decimal = X1 + C1
        Dim X3 As Decimal = X2 + L1
        Dim X4 As Decimal = X3 + L2
        Dim X5 As Decimal = X1 + L - C2
        Dim X6 As Decimal = X5 + C2
        Dim X7 As Decimal = X2
        Dim X10 As Decimal = X5
        Dim Y1 As Decimal = Yo - D
        Dim Y2 As Decimal = Y1
        Dim Y3 As Decimal = Y1
        Dim Y4 As Decimal = Y1 + D
        Dim Y5 As Decimal = Y4
        Dim Y6 As Decimal = Y5
        Dim Y7 As Decimal = Y2 - H
        Dim Y8 As Decimal = Y7
        Dim Y9 As Decimal = Y4 - H
        Dim Y10 As Decimal = Y9
        Dim X8 As Decimal = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X4, Y4, H, H).X
        Dim X9 As Decimal = Render_Ex_Offset_Intersection(X3, Y3, X4, Y4, X5, Y5, H, H).X

        Dim Ymin As Decimal = Y7 - SupportExtension
        Dim Ymax As Decimal = Y5 + SupportExtension

        'Goi ben trai
        Render_Ex_Add_Line(X1, Ymin, X1, Ymax, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X2, Ymin, X2, Y7, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X2, Y2, X2, Ymax, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X1, X2, Ymin, 25)
        Render_Ex_Add_Break(X1, X2, Ymax, 25)
        'Goi ben phai
        Render_Ex_Add_Line(X6, Ymin, X6, Ymax, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X5, Ymin, X5, Y10, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X5, Y5, X5, Ymax, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X5, X6, Ymin, 25)
        Render_Ex_Add_Break(X5, X6, Ymax, 25)
        _recordBoundary = True
        'Dam
        Render_Ex_Add_Line(X2, Y2, X3, Y3, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X3, Y3, X4, Y4, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X4, Y4, X5, Y5, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X7, Y7, X8, Y8, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X8, Y8, X9, Y9, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X9, Y9, X10, Y10, ENUM_DrawingObjectLayer.BORDER)
        _recordBoundary = False
        'DIM X Bottom
        Dim DimFoot As Decimal = DimensionFoot
        Dim DimFoot1 As Decimal = OuterDimensionFoot
        Dim DimFoot2 As Decimal = SmallDimensionFoot
        Dim Ydmin As Decimal = Ymin - DimensionOffset
        Render_Ex_Add_Dimension_X(X1, X2, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X2, X5, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X5, X6, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X1, X6, Ydmin, -DimFoot - DimFoot1)
        Render_Ex_Record_Title(X1 / 2 + X6 / 2, Ydmin - DimFoot - DimFoot1 - 2.5 * (2D * SmallTextHeight))
        'Ghi chu cot dai
        Render_Ex_Add_Stirrup_Mark(X7 / 2 + X10 / 2 - 2 * SmallTextHeight, Ydmin - DimFoot - 1.2 * SmallTextHeight, "5")
        'DIM X Top
        Dim Ydmax As Decimal = Ymax + DimensionOffset
        Render_Ex_Add_Dimension_X(X1, X2, Ydmax, DimFoot)
        Render_Ex_Add_Dimension_X(X2, X3, Ydmax, DimFoot)
        Render_Ex_Add_Dimension_X(X3, X4, Ydmax, DimFoot)
        Render_Ex_Add_Dimension_X(X4, X5, Ydmax, DimFoot)
        Render_Ex_Add_Dimension_X(X5, X6, Ydmax, DimFoot)
        'DIM Y
        Dim Xdim As Decimal = X6 + DimensionOffset
        Render_Ex_Add_Dimension_Y(X3 - SYS_Draw_Scale, Y3, Y5, -DimFoot2)
        Render_Ex_Add_Line(X3 - SYS_Draw_Scale, Y4, X4 - 2 * SYS_Draw_Scale, Y4, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Dimension_Y(Xdim, Y5, Y10, DimFoot)
        'LEVEL
        If _input.Levels.ShowA = True Then Render_Ex_Add_Level(Xdim + DimFoot + SYS_Draw_Scale, Y6, Render_Ex_Level("A") / 1000)
        If _input.Levels.ShowB = True Then
            Render_Ex_Add_Level(Xdim + DimFoot + SYS_Draw_Scale, Y1, Render_Ex_Level("B") / 1000)
            Render_Ex_Add_Line(X3 + 2 * SYS_Draw_Scale, Y3, Xdim + DimFoot + SYS_Draw_Scale, Y3, ENUM_DrawingObjectLayer.AXIS)
        End If
        Render_Ex_Set_Bar("3")
        'THEP
        Dim Ao As Decimal = (30D * SYS_Config_Settings.DrawScale / 25D)
        Dim Xt1 As Decimal = X1 + Ao
        Dim Yt1 As Decimal = Y1 - Ao
        Dim Xt1A As Decimal = Xt1
        Dim Yt1A As Decimal = Y7 + Ao
        Dim xPoint3A As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X4, Y4, Ao, H - 2 * Ao)
        Dim Xt3A As Decimal = xPoint3A.X
        Dim Yt3A As Decimal = xPoint3A.Y
        Render_Ex_Add_Left_L(Xt1A, Yt1A, Xt3A, Yt3A)
        Render_Ex_Set_Bar("4")
        Dim xPoint3B As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X4, Y4, H - 2 * Ao, Ao)
        Dim Xt3B As Decimal = xPoint3B.X
        Dim Yt3B As Decimal = xPoint3B.Y
        Dim xPoint4 As cSTR_Point = Render_Ex_Offset_Intersection(X3, Y3, X4, Y4, X5, Y5, Ao, Ao)
        Dim Xt4 As Decimal = xPoint4.X
        Dim Yt4 As Decimal = xPoint4.Y
        Render_Ex_Add_Line(Xt3B, Yt3B, Xt4, Yt4, ENUM_DrawingObjectLayer.STEEL)
        Dim Xt6 As Decimal = X6 - Ao
        Dim Yt6 As Decimal = Y6 - Ao
        Dim Xt6A As Decimal = X6
        Dim Yt6A As Decimal = Y10 + Ao
        Render_Ex_Add_Right_L(Xt4, Yt6A, Xt6, Yt6)
        Render_Ex_Set_Bar("1")
        Dim Xt7 As Decimal = X1 + 2 * Ao
        Dim Yt7 As Decimal = Y7 + Ao
        Dim xPoint8 As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X4, Y4, H - Ao, H - Ao)
        Dim Xt8 As Decimal = xPoint8.X
        Dim Yt8 As Decimal = xPoint8.Y
        Render_Ex_Add_Line(Xt7, Yt7, Xt8, Yt8, ENUM_DrawingObjectLayer.STEEL)
        Dim xPoint9A As cSTR_Point = Render_Ex_Offset_Intersection(X3, Y3, X4, Y4, X5, Y5, H - Ao, 2 * Ao)
        Dim Xt9A As Decimal = xPoint9A.X
        Dim Yt9A As Decimal = xPoint9A.Y
        Render_Ex_Add_Line(Xt8, Yt8, Xt9A, Yt9A, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar("2")
        Dim xPoint9B As cSTR_Point = Render_Ex_Offset_Intersection(X3, Y3, X4, Y4, X5, Y5, 2 * Ao, H - Ao)
        Dim Xt9B As Decimal = xPoint9B.X
        Dim Yt9B As Decimal = xPoint9B.Y
        Dim Xt10 As Decimal = X6 - 2 * Ao
        Dim Yt10 As Decimal = Y10 + Ao
        Render_Ex_Add_Line(Xt9B, Yt9B, Xt10, Yt10, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar(Nothing)
        'THEP DAI
        Dim Anfa As Decimal = Math.Atan2(Y4 - Y3, X4 - X3)
        Dim Agc As Decimal = ReinforcementSpacing  ' SYS_Beam_Single_Info.Rebar_Stirrup_GiaCuong.A
        Render_Ex_Add_Line(X2 + 50, Yt1, X2 + 50, Yt7, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Add_Line(X5 - 50, Yt6, X5 - 50, Yt10, ENUM_DrawingObjectLayer.STEEL)
        Dim xPoint3 As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X4, Y4, Ao, Ao)
        Dim Array_DaiGiaCuong As List(Of cSTR_Line) = Render_Ex_Stirrup_Group(xPoint3, Anfa, 50, Agc, -H + 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint3, 0, -50, -Agc, -H + 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Dim xPoint9 As cSTR_Point = Render_Ex_Offset_Intersection(X3, Y3, X4, Y4, X5, Y5, H - Ao, H - Ao)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint9, 0, 50, Agc, H - 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint9, Anfa, -50, -Agc, H - 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)

        'Bar Notes
        Dim xSpace As Decimal = BarNoteShelf
        Dim xSpace1 As Decimal = StirrupNoteShelf
        Dim Xn1 As Decimal = Math.Max(X2 + xSpace + 150, X1 / 2 + X3 / 2)
        Dim Yn1 As Decimal = Y7 - (6D * SYS_Config_Settings.DrawScale)
        Dim Xn2 As Decimal = Math.Min(X5 - 200, X9 / 2 + X10 / 2)
        Dim Yn2 As Decimal = Y10 - (6D * SYS_Config_Settings.DrawScale)
        Dim Xn3 As Decimal = Xn1
        Dim Yn3 As Decimal = Y2 + (4D * SYS_Config_Settings.DrawScale)
        Dim Xn4 As Decimal = Xn2
        Dim Yn4 As Decimal = Y5 + (4D * SYS_Config_Settings.DrawScale)
        Dim Xn5 As Decimal = xPoint3.X - 50 - 1.5 * Agc
        Dim Yn5 As Decimal = Yn1
        Dim Yn5A As Decimal = Y8 + H / 2
        Render_Ex_Add_Bar_Note("1", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_bottomBar.N, _bottomBar.Fi), Xn1, -xSpace, Yn1, Yt7, True)
        Render_Ex_Add_Bar_Note("2", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_bottomBar.N, _bottomBar.Fi), Xn2, -xSpace, Yn2, Yt10, True)
        Render_Ex_Add_Bar_Note("3", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_topBar.N, _topBar.Fi), Xn3, -xSpace, Yn3, Yt1, True)
        Render_Ex_Add_Bar_Note("4", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_topBar.N, _topBar.Fi), Xn4, -xSpace, Yn4, Yt6, True)
        Render_Ex_Add_Section_Y(Xn1 + 100, Y7, Y2, "1")
        Render_Ex_Add_Section_Y(Xn2 + 100, Y10, Y5, "1")
        'Ghi chú đai gia cường
        Render_Ex_Add_Line(xPoint3.X - 50, Yn5A, xPoint3.X - 50 - 4 * Agc, Yn5A, ENUM_DrawingObjectLayer.CHI)
        Render_Ex_Add_Stick(xPoint3.X - 50, Yn5A)
        Render_Ex_Add_Stick(xPoint3.X - 50 - 4 * Agc, Yn5A)
        Render_Ex_Add_Bar_Note("5", kcs_common.clsFunc.Return_Bar_Notes_Fi_A(_stirrup.Fi, Agc), Xn5, -xSpace1, Yn5, Yn5A, False)
        'Thong ke
        Dim Ls1, Ls2, Ls3 As Decimal
        Dim Fi1 As Decimal = _bottomBar.Fi
        Dim N1 As Decimal = _bottomBar.N
        Dim Fi2 As Decimal = _topBar.Fi
        Dim N2 As Decimal = _topBar.N
        Dim Fi3 As Decimal = _stirrup.Fi
        Dim A3 As Decimal = _stirrup.A
        Ls1 = Render_Ex_Round_Length(Render_Ex_Distance(Xt7, Yt7, Xt8, Yt8), 5)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt8, Yt8, Xt9A, Yt9A), 5)
        Render_Ex_Add_Schedule(17, "1", Fi1, N1, Ls1, Ls2)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt9B, Yt9B, Xt10, Yt10), 5)
        Render_Ex_Schedule_Straight(1, "2", Fi1, N1, Ls2)
        Ls1 = Render_Ex_Round_Length(Render_Ex_Distance(Xt1A, Yt1A, Xt1, Yt1), 5)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt1, Yt1, Xt3A, Yt3A), 5)
        Render_Ex_Add_Schedule(5, "3", Fi2, N2, Ls1, Ls2)
        Ls1 = Render_Ex_Round_Length(Render_Ex_Distance(Xt3B, Yt3B, Xt4, Yt4), 5)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt4, Yt4, Xt6, Yt6), 5)
        Ls3 = Render_Ex_Round_Length(Render_Ex_Distance(Xt6, Yt6, Xt6A, Yt6A), 5)
        Render_Ex_Add_Schedule(16, "4", Fi2, N2, Ls3, Ls2, Ls1)
        Ls1 = B - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Ls2 = H - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Dim N3 As Integer = 20
        Dim previousRunCount1 As Integer = N3
        N3 += (Render_Ex_Distance(X2, Y2, X3, Y3) - 4 * Agc - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount1)
        Dim previousRunCount2 As Integer = N3
        N3 += (Render_Ex_Distance(X8, Y8, X9, Y9) - 8 * Agc - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount2)
        Dim previousRunCount3 As Integer = N3
        N3 += (Render_Ex_Distance(X9, Y9, X10, Y10) - 4 * Agc - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount3)
        Render_Ex_Add_Schedule(13, "5", Fi3, N3, Ls1, Ls2)

    End Sub

    ''' <summary>Chuyển nguyên các mốc và công thức Draw_Beam_Single_Type_03 của RCB_NET sang các adapter DrawingVisual dùng chung.</summary>
    Private Sub Render_Ex_Type_03(P1 As cSTR_Point)
        Dim SYS_Draw_Scale As Decimal = SYS_Config_Settings.DrawScale
        Dim L As Decimal = _input.L
        Dim C1 As Decimal = _input.C1
        Dim C2 As Decimal = _input.C2
        Dim D As Decimal = _input.D1
        Dim B As Decimal = _input.B
        Dim H As Decimal = _input.H
        Dim Bar_Lap As Integer = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_ChieuDaiNeo * _topBar.Fi

        Dim Xo As Decimal = P1.X
        Dim Yo As Decimal = P1.Y
        Dim X1 As Decimal = Xo
        Dim X2 As Decimal = X1 + L / 2
        Dim X3 As Decimal = X1 + L
        Dim X4 As Decimal = X1 + C1
        Dim X5 As Decimal = X2
        Dim X6 As Decimal = X3 - C2
        Dim Y1 As Decimal = Yo - D
        Dim Y2 As Decimal = Y1 + D
        Dim Y3 As Decimal = Y1
        Dim Y4 As Decimal = Render_Ex_Offset_Intersection(X1, Y1 - 1000, X1, Y1, X2, Y2, C1, H).Y
        Dim Y5 As Decimal = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, H, H).Y
        Dim Y6 As Decimal = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X3, Y3 - 1000, H, C2).Y
        Dim Ymin As Decimal = Y1 - Bar_Lap - SupportExtension
        Dim Ymax As Decimal = Y2 + SupportExtension
        Dim Ydmin As Decimal = Ymin - DimensionOffset
        Dim Ydmax As Decimal = Ymax + DimensionOffset
        Dim Xdmin As Decimal = X1 - DimensionOffset
        Dim Xdmax As Decimal = X3 + DimensionOffset
        'AXIS
        Render_Ex_Add_Line(Xdmin, Y2, Xdmax, Y2, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(X1, Ydmin, X1, Ydmax, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(X3, Ydmin, X3, Ydmax, ENUM_DrawingObjectLayer.AXIS)
        'Goi ben trai
        Render_Ex_Add_Line(X1, Ymin, X1, Y1, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X4, Ymin, X4, Y4, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X1, X4, Ymin, 25)
        'Goi ben phai
        Render_Ex_Add_Line(X6, Ymin, X6, Y6, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X3, Ymin, X3, Y3, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X3, X6, Ymin, 25)
        _recordBoundary = True
        'Dam
        Render_Ex_Add_Line(X1, Y1, X2, Y2, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X2, Y2, X3, Y3, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X4, Y4, X5, Y5, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X5, Y5, X6, Y6, ENUM_DrawingObjectLayer.BORDER)
        _recordBoundary = False
        'DIM X Bottom
        Dim DimFoot As Decimal = DimensionFoot
        Dim DimFoot1 As Decimal = OuterDimensionFoot
        Dim DimFoot2 As Decimal = SmallDimensionFoot
        Render_Ex_Add_Dimension_X(X1, X4, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X4, X6, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X6, X3, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X1, X3, Ydmin, -DimFoot - DimFoot1)
        Render_Ex_Record_Title(X1 / 2 + X3 / 2, Ydmin - DimFoot - DimFoot1 - 2.5 * (2D * SmallTextHeight))
        'Ghi chu cot dai
        Render_Ex_Add_Stirrup_Mark(X4 / 2 + X6 / 2 - 2 * SmallTextHeight, Ydmin - DimFoot - 1.2 * SmallTextHeight, "5")
        'DIM X Top
        Render_Ex_Add_Dimension_X(X1, X2, Ydmax, DimFoot)
        Render_Ex_Add_Dimension_X(X2, X3, Ydmax, DimFoot)
        'DIM Y
        Render_Ex_Add_Dimension_Y(Xdmax, Y3, Y2, DimFoot)
        'LEVEL
        If _input.Levels.ShowA = True Then Render_Ex_Add_Level(Xdmax + DimFoot + SYS_Draw_Scale, Y2, Render_Ex_Level("A") / 1000)
        If _input.Levels.ShowB = True Then Render_Ex_Add_Level(Xdmax + DimFoot + SYS_Draw_Scale, Y3, Render_Ex_Level("B") / 1000)
        Render_Ex_Set_Bar("3")
        'THEP
        Dim Ao As Decimal = (30D * SYS_Config_Settings.DrawScale / 25D)
        Dim xPoint1 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, Ao, Ao)
        Dim Xt1 As Decimal = xPoint1.X
        Dim Yt1 As Decimal = xPoint1.Y
        Dim Xt1A As Decimal = Xt1
        Dim Yt1A As Decimal = Yt1 - Bar_Lap
        Render_Ex_Add_Line(Xt1A, Yt1A, Xt1, Yt1, ENUM_DrawingObjectLayer.STEEL)
        Dim xPoint2 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, Ao, Ao)
        Dim Xt2 As Decimal = xPoint2.X
        Dim Yt2 As Decimal = xPoint2.Y
        Render_Ex_Add_Line(Xt1, Yt1, Xt2, Yt2, ENUM_DrawingObjectLayer.STEEL)
        Dim xPoint3 As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X3, Ymin, Ao, Ao)
        Dim Xt3 As Decimal = xPoint3.X
        Dim Yt3 As Decimal = xPoint3.Y
        Dim Xt3A As Decimal = Xt3
        Dim Yt3A As Decimal = Yt3 - Bar_Lap
        Render_Ex_Add_Line(Xt2, Yt2, Xt3, Yt3, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Add_Line(Xt3, Yt3, Xt3A, Yt3A, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar("1")
        Dim xPoint4 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, 2 * Ao, H - Ao)
        Dim Xt4 As Decimal = xPoint4.X
        Dim Yt4 As Decimal = xPoint4.Y
        Dim xPoint5A As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, H - Ao, 2 * Ao)
        Dim Xt5A As Decimal = xPoint5A.X
        Dim Yt5A As Decimal = xPoint5A.Y
        Render_Ex_Add_Line(Xt4, Yt4, Xt5A, Yt5A, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar("2")
        Dim xPoint5B As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, 2 * Ao, H - Ao)
        Dim Xt5B As Decimal = xPoint5B.X
        Dim Yt5B As Decimal = xPoint5B.Y
        Dim xPoint6 As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X3, Ymin, H - Ao, 2 * Ao)
        Dim Xt6 As Decimal = xPoint6.X
        Dim Yt6 As Decimal = xPoint6.Y
        Render_Ex_Add_Line(Xt5B, Yt5B, Xt6, Yt6, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar(Nothing)
        'THEP DAI
        Dim Anfa1 As Decimal = Math.Atan2(Y2 - Y1, X2 - X1)
        Dim Anfa2 As Decimal = Math.Atan2(Y3 - Y2, X3 - X2)
        Dim Agc As Decimal = ReinforcementSpacing  ' SYS_Beam_Single_Info.Rebar_Stirrup_GiaCuong.A
        Dim xPoint4gc As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, C1, H - Ao)
        Dim Array_DaiGiaCuong As List(Of cSTR_Line) = Render_Ex_Stirrup_Group(xPoint4gc, Anfa1, 50, Agc, H - 2 * Ao, 1)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Dim xPoint6gc As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X3, Ymin, H - Ao, C2)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint6gc, Anfa2, -50, Agc, H - 2 * Ao, 1)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Dim xPoint5 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, H - Ao, H - Ao)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint5, Anfa1, -50, -Agc, H - 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint5, Anfa2, 50, Agc, H - 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        'Bar Notes
        Dim xSpace As Decimal = BarNoteShelf
        Dim xSpace1 As Decimal = StirrupNoteShelf
        Dim PointN1 As cSTR_Point = Render_Ex_Polar_Point(Xt4 / 2 + xPoint5.X / 2, Yt4 / 2 + xPoint5.Y / 2, -xSpace, Anfa1)
        Dim Xn1 As Decimal = PointN1.X  'Xt4 / 2 + Xt5a / 2
        Dim Yn1 As Decimal = PointN1.Y  ' Yt4 / 2 + Yt5A / 2
        Dim Yn1A As Decimal = Yn1 - Ao - (6D * SYS_Config_Settings.DrawScale)
        Dim Xn2 As Decimal = Xt5B / 2 + Xt6 / 2
        Dim Yn2 As Decimal = Yt5B / 2 + Yt6 / 2
        Dim Yn2A As Decimal = Yn2 - Ao - (6D * SYS_Config_Settings.DrawScale)
        Dim Xn3 As Decimal = Xt1 / 2 + Xt2 / 2
        Dim Yn3 As Decimal = Yt1 / 2 + Yt2 / 2
        Dim Yn3A As Decimal = Yn3 + Ao + (6D * SYS_Config_Settings.DrawScale)
        Dim Xn4_1 As Decimal = Render_Ex_Polar_Point(xPoint5.X, xPoint5.Y, -50, Anfa1).X
        Dim Yn4_1 As Decimal = Render_Ex_Polar_Point(xPoint5.X, xPoint5.Y, -50, Anfa1).Y
        Dim Xn4_2 As Decimal = Render_Ex_Polar_Point(Xn4_1, Yn4_1, H / 2 - Ao, Anfa1 + Math.PI / 2).X
        Dim Yn4_2 As Decimal = Render_Ex_Polar_Point(Xn4_1, Yn4_1, H / 2 - Ao, Anfa1 + Math.PI / 2).Y
        Dim Xn4_3 As Decimal = Render_Ex_Polar_Point(Xn4_2, Yn4_2, -4 * Agc, Anfa1).X
        Dim Yn4_3 As Decimal = Render_Ex_Polar_Point(Xn4_2, Yn4_2, -4 * Agc, Anfa1).Y
        Dim Xn4 As Decimal = Render_Ex_Polar_Point(Xn4_2, Yn4_2, -1.5 * Agc, Anfa1).X
        Dim Yn4 As Decimal = Render_Ex_Polar_Point(Xn4_2, Yn4_2, -1.5 * Agc, Anfa1).Y
        Dim Xn4A As Decimal = Render_Ex_Polar_Point(Xn4, Yn4, H / 2 + (6D * SYS_Config_Settings.DrawScale), Anfa1 + Math.PI / 2).X
        Dim Yn4A As Decimal = Render_Ex_Polar_Point(Xn4, Yn4, H / 2 + (6D * SYS_Config_Settings.DrawScale), Anfa1 + Math.PI / 2).Y

        Render_Ex_Add_Bar_Note("1", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_bottomBar.N, _bottomBar.Fi), Xn1, xSpace, Yn1A, Yn1, True)
        Render_Ex_Add_Bar_Note("2", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_bottomBar.N, _bottomBar.Fi), Xn2, -xSpace, Yn2A, Yn2, True)
        Render_Ex_Add_Bar_Note("3", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_topBar.N, _topBar.Fi), Xn3, -xSpace, Yn3A, Yn3, True)
        Dim PSec_1 As cSTR_Point = Render_Ex_Polar_Point(Xn3, Yn3, 3 * SmallTextHeight, Anfa1)
        Dim PSec1 As cSTR_Point = Render_Ex_Polar_Point(PSec_1.X, PSec_1.Y, Ao + 1.5 * (1.6D * SmallTextHeight), Anfa1 + Math.PI / 2)
        Dim PSec2 As cSTR_Point = Render_Ex_Polar_Point(PSec1.X, PSec1.Y, H + 3 * (1.6D * SmallTextHeight), Anfa1 - Math.PI / 2)
        Render_Ex_Add_Section_Angle(PSec1.X, PSec1.Y, Anfa1, "1")
        Render_Ex_Add_Section_Angle(PSec2.X, PSec2.Y, Anfa1, "1")
        'Ghi chú đai gia cường
        Render_Ex_Add_Line(Xn4_2, Yn4_2, Xn4_3, Yn4_3, ENUM_DrawingObjectLayer.CHI)
        Render_Ex_Add_Stick(Xn4_2, Yn4_2)
        Render_Ex_Add_Stick(Xn4_3, Yn4_3)
        Render_Ex_Add_Horizontal_Note("5", kcs_common.clsFunc.Return_Bar_Notes_Fi_A(_stirrup.Fi, Agc), Xn4A, -xSpace1, Yn4A, False)
        Render_Ex_Add_Line(Xn4, Yn4, Xn4A, Yn4A, ENUM_DrawingObjectLayer.CHI)
        'Thong ke
        Dim Ls1, Ls2 As Decimal
        Dim Fi1 As Decimal = _bottomBar.Fi
        Dim N1 As Decimal = _bottomBar.N
        Dim Fi2 As Decimal = _topBar.Fi
        Dim N2 As Decimal = _topBar.N
        Dim Fi3 As Decimal = _stirrup.Fi
        Dim A3 As Decimal = _stirrup.A
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt4, Yt4, Xt5A, Yt5A), 5)
        Render_Ex_Schedule_Straight(1, "1", Fi1, N1, Ls2)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt5B, Yt5B, Xt6, Yt6), 5)
        Render_Ex_Schedule_Straight(1, "2", Fi1, N1, Ls2)
        Ls1 = Bar_Lap 'Render_Ex_Round_Length(Render_Ex_Distance(Xt1A, Yt1A, Xt1, Yt1), 5)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt1, Yt1, Xt2, Yt2), 5)
        Render_Ex_Add_Schedule(23, "3", Fi2, N2, Ls1, Ls2, Ls2, Ls1)
        'Stirrup
        Ls1 = B - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Ls2 = H - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Dim N3 As Integer = 10
        Dim previousRunCount1 As Integer = N3
        N3 += (Render_Ex_Distance(X4, Y4, X5, Y5) - 4 * Agc - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount1)
        Dim previousRunCount2 As Integer = N3
        N3 += (Render_Ex_Distance(X5, Y5, X6, Y6) - 4 * Agc - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount2)
        Render_Ex_Add_Schedule(13, "5", Fi3, N3, Ls1, Ls2)

    End Sub

    ''' <summary>Chuyển nguyên các mốc và công thức Draw_Beam_Single_Type_04 của RCB_NET sang các adapter DrawingVisual dùng chung.</summary>
    Private Sub Render_Ex_Type_04(P1 As cSTR_Point)
        Dim SYS_Draw_Scale As Decimal = SYS_Config_Settings.DrawScale
        Dim L As Decimal = _input.L
        Dim L1 As Decimal = _input.PeakPosition
        Dim C1 As Decimal = _input.C1
        Dim C2 As Decimal = _input.C2
        Dim D1 As Decimal = _input.D1
        Dim D2 As Decimal = _input.LeftRise
        Dim B As Decimal = _input.B
        Dim H As Decimal = _input.H
        Dim Bar_Lap As Integer = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_ChieuDaiNeo * _topBar.Fi

        Dim Xo As Decimal = P1.X
        Dim Yo As Decimal = P1.Y
        Dim X1 As Decimal = Xo
        Dim X2 As Decimal = X1 + L1
        Dim X3 As Decimal = X1 + L
        Dim X4 As Decimal = X1 + C1
        Dim X6 As Decimal = X3 - C2
        Dim Y1 As Decimal = Yo - D2
        Dim Y2 As Decimal = Y1 + D2
        Dim Y3 As Decimal = Y2 - D1
        Dim Y4 As Decimal = Render_Ex_Offset_Intersection(X1, Y1 - 1000, X1, Y1, X2, Y2, C1, H).Y
        Dim Y5 As Decimal = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, H, H).Y
        Dim Y6 As Decimal = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X3, Y3 - 1000, H, C2).Y
        Dim X5 As Decimal = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, H, H).X
        Dim Ymin As Decimal = Math.Min(Y1, Y3) - Bar_Lap - SupportExtension
        Dim Ymax As Decimal = Y2 + SupportExtension
        Dim Ydmin As Decimal = Ymin - DimensionOffset
        Dim Ydmax As Decimal = Ymax + DimensionOffset
        Dim Xdmin As Decimal = X1 - DimensionOffset
        Dim Xdmax As Decimal = X3 + DimensionOffset
        'AXIS
        Render_Ex_Add_Line(Xdmin, Y2, Xdmax, Y2, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(X1, Ydmin, X1, Ydmax, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(X3, Ydmin, X3, Ydmax, ENUM_DrawingObjectLayer.AXIS)
        'Goi ben trai
        Render_Ex_Add_Line(X1, Ymin, X1, Y1, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X4, Ymin, X4, Y4, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X1, X4, Ymin, 25)
        'Goi ben phai
        Render_Ex_Add_Line(X6, Ymin, X6, Y6, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X3, Ymin, X3, Y3, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X3, X6, Ymin, 25)
        _recordBoundary = True
        'Dam
        Render_Ex_Add_Line(X1, Y1, X2, Y2, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X2, Y2, X3, Y3, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X4, Y4, X5, Y5, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X5, Y5, X6, Y6, ENUM_DrawingObjectLayer.BORDER)
        _recordBoundary = False
        'DIM X Bottom
        Dim DimFoot As Decimal = DimensionFoot
        Dim DimFoot1 As Decimal = OuterDimensionFoot
        Dim DimFoot2 As Decimal = SmallDimensionFoot
        Render_Ex_Add_Dimension_X(X1, X4, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X4, X6, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X6, X3, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X1, X3, Ydmin, -DimFoot - DimFoot1)
        Render_Ex_Record_Title(X1 / 2 + X3 / 2, Ydmin - DimFoot - DimFoot1 - 2.5 * (2D * SmallTextHeight))
        'Ghi chu cot dai
        Render_Ex_Add_Stirrup_Mark(X4 / 2 + X6 / 2 - 2 * SmallTextHeight, Ydmin - DimFoot - 1.2 * SmallTextHeight, "5")
        'DIM X Top
        Render_Ex_Add_Dimension_X(X1, X2, Ydmax, DimFoot)
        Render_Ex_Add_Dimension_X(X2, X3, Ydmax, DimFoot)
        'DIM Y
        Render_Ex_Add_Dimension_Y(Xdmax, Y3, Y2, DimFoot)
        Render_Ex_Add_Dimension_Y(X1 - 2 * SYS_Draw_Scale, Y1, Y2, -DimFoot2)
        'LEVEL
        If _input.Levels.ShowA = True Then Render_Ex_Add_Level(Xdmax + DimFoot + SYS_Draw_Scale, Y2, Render_Ex_Level("A") / 1000)
        If _input.Levels.ShowB = True Then Render_Ex_Add_Level(Xdmax + DimFoot + SYS_Draw_Scale, Y3, Render_Ex_Level("B") / 1000)
        If _input.Levels.ShowC = True And D1 <> D2 Then
            Render_Ex_Add_Line(X1 - 2 * SYS_Draw_Scale, Y1, Xdmax + DimFoot + SYS_Draw_Scale, Y1, ENUM_DrawingObjectLayer.AXIS)
            Render_Ex_Add_Level(Xdmax + DimFoot + SYS_Draw_Scale, Y1, Render_Ex_Level("C") / 1000)
        End If
        Render_Ex_Set_Bar("3")
        'THEP
        Dim Ao As Decimal = (30D * SYS_Config_Settings.DrawScale / 25D)
        Dim xPoint1 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, Ao, Ao)
        Dim Xt1 As Decimal = xPoint1.X
        Dim Yt1 As Decimal = xPoint1.Y
        Dim Xt1A As Decimal = Xt1
        Dim Yt1A As Decimal = Yt1 - Bar_Lap
        Render_Ex_Add_Line(Xt1A, Yt1A, Xt1, Yt1, ENUM_DrawingObjectLayer.STEEL)
        Dim xPoint2 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, Ao, Ao)
        Dim Xt2 As Decimal = xPoint2.X
        Dim Yt2 As Decimal = xPoint2.Y
        Render_Ex_Add_Line(Xt1, Yt1, Xt2, Yt2, ENUM_DrawingObjectLayer.STEEL)
        Dim xPoint3 As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X3, Ymin, Ao, Ao)
        Dim Xt3 As Decimal = xPoint3.X
        Dim Yt3 As Decimal = xPoint3.Y
        Dim Xt3A As Decimal = Xt3
        Dim Yt3A As Decimal = Yt3 - Bar_Lap
        Render_Ex_Add_Line(Xt2, Yt2, Xt3, Yt3, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Add_Line(Xt3, Yt3, Xt3A, Yt3A, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar("1")
        Dim xPoint4 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, 2 * Ao, H - Ao)
        Dim Xt4 As Decimal = xPoint4.X
        Dim Yt4 As Decimal = xPoint4.Y
        Dim xPoint5A As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, H - Ao, 2 * Ao)
        Dim Xt5A As Decimal = xPoint5A.X
        Dim Yt5A As Decimal = xPoint5A.Y
        Render_Ex_Add_Line(Xt4, Yt4, Xt5A, Yt5A, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar("2")
        Dim xPoint5B As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, 2 * Ao, H - Ao)
        Dim Xt5B As Decimal = xPoint5B.X
        Dim Yt5B As Decimal = xPoint5B.Y
        Dim xPoint6 As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X3, Ymin, H - Ao, 2 * Ao)
        Dim Xt6 As Decimal = xPoint6.X
        Dim Yt6 As Decimal = xPoint6.Y
        Render_Ex_Add_Line(Xt5B, Yt5B, Xt6, Yt6, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar(Nothing)
        'THEP DAI
        Dim Anfa1 As Decimal = Math.Atan2(Y2 - Y1, X2 - X1)
        Dim Anfa2 As Decimal = Math.Atan2(Y3 - Y2, X3 - X2)
        Dim Agc As Decimal = ReinforcementSpacing  ' SYS_Beam_Single_Info.Rebar_Stirrup_GiaCuong.A
        Dim xPoint4gc As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, C1, H - Ao)
        Dim Array_DaiGiaCuong As List(Of cSTR_Line) = Render_Ex_Stirrup_Group(xPoint4gc, Anfa1, 50, Agc, H - 2 * Ao, 1)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Dim xPoint6gc As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X3, Ymin, H - Ao, C2)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint6gc, Anfa2, -50, Agc, H - 2 * Ao, 1)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Dim xPoint5 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, H - Ao, H - Ao)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint5, Anfa1, -50, -Agc, H - 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint5, Anfa2, 50, Agc, H - 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        'Bar Notes
        Dim xSpace As Decimal = BarNoteShelf
        Dim xSpace1 As Decimal = StirrupNoteShelf
        Dim PointN1 As cSTR_Point = Render_Ex_Polar_Point(Xt4 / 2 + xPoint5.X / 2, Yt4 / 2 + xPoint5.Y / 2, -xSpace, Anfa1)
        Dim Xn1 As Decimal = PointN1.X  'Xt4 / 2 + Xt5a / 2
        Dim Yn1 As Decimal = PointN1.Y  ' Yt4 / 2 + Yt5A / 2
        Dim Yn1A As Decimal = Yn1 - (6D * SYS_Config_Settings.DrawScale)
        Dim Xn2 As Decimal = Xt5B / 2 + Xt6 / 2
        Dim Yn2 As Decimal = Yt5B / 2 + Yt6 / 2
        Dim Yn2A As Decimal = Yn2 - Ao - (6D * SYS_Config_Settings.DrawScale)
        Dim Xn3 As Decimal = Xt1 / 2 + Xt2 / 2
        Dim Yn3 As Decimal = Yt1 / 2 + Yt2 / 2
        Dim Yn3A As Decimal = Yn3 + Ao + (6D * SYS_Config_Settings.DrawScale)
        Dim Xn4_1 As Decimal = Render_Ex_Polar_Point(xPoint5.X, xPoint5.Y, -50, Anfa1).X
        Dim Yn4_1 As Decimal = Render_Ex_Polar_Point(xPoint5.X, xPoint5.Y, -50, Anfa1).Y
        Dim Xn4_2 As Decimal = Render_Ex_Polar_Point(Xn4_1, Yn4_1, H / 2 - Ao, Anfa1 + Math.PI / 2).X
        Dim Yn4_2 As Decimal = Render_Ex_Polar_Point(Xn4_1, Yn4_1, H / 2 - Ao, Anfa1 + Math.PI / 2).Y
        Dim Xn4_3 As Decimal = Render_Ex_Polar_Point(Xn4_2, Yn4_2, -4 * Agc, Anfa1).X
        Dim Yn4_3 As Decimal = Render_Ex_Polar_Point(Xn4_2, Yn4_2, -4 * Agc, Anfa1).Y
        Dim Xn4 As Decimal = Render_Ex_Polar_Point(Xn4_2, Yn4_2, -1.5 * Agc, Anfa1).X
        Dim Yn4 As Decimal = Render_Ex_Polar_Point(Xn4_2, Yn4_2, -1.5 * Agc, Anfa1).Y
        Dim Xn4A As Decimal = Render_Ex_Polar_Point(Xn4, Yn4, H / 2 + (6D * SYS_Config_Settings.DrawScale), Anfa1 + Math.PI / 2).X
        Dim Yn4A As Decimal = Render_Ex_Polar_Point(Xn4, Yn4, H / 2 + (6D * SYS_Config_Settings.DrawScale), Anfa1 + Math.PI / 2).Y

        Render_Ex_Add_Bar_Note("1", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_bottomBar.N, _bottomBar.Fi), Xn1, xSpace, Yn1A, Yn1, True)
        Render_Ex_Add_Bar_Note("2", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_bottomBar.N, _bottomBar.Fi), Xn2, -xSpace, Yn2A, Yn2, True)
        Render_Ex_Add_Bar_Note("3", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_topBar.N, _topBar.Fi), Xn3, -xSpace, Yn3A, Yn3, True)
        Dim PSec_1 As cSTR_Point = Render_Ex_Polar_Point(Xn3, Yn3, 3 * SmallTextHeight, Anfa1)
        Dim PSec1 As cSTR_Point = Render_Ex_Polar_Point(PSec_1.X, PSec_1.Y, Ao + 1.5 * (1.6D * SmallTextHeight), Anfa1 + Math.PI / 2)
        Dim PSec2 As cSTR_Point = Render_Ex_Polar_Point(PSec1.X, PSec1.Y, H + 3 * (1.6D * SmallTextHeight), Anfa1 - Math.PI / 2)
        Render_Ex_Add_Section_Angle(PSec1.X, PSec1.Y, Anfa1, "1")
        Render_Ex_Add_Section_Angle(PSec2.X, PSec2.Y, Anfa1, "1")
        'Ghi chú đai gia cường
        Render_Ex_Add_Line(Xn4_2, Yn4_2, Xn4_3, Yn4_3, ENUM_DrawingObjectLayer.CHI)
        Render_Ex_Add_Stick(Xn4_2, Yn4_2)
        Render_Ex_Add_Stick(Xn4_3, Yn4_3)
        Render_Ex_Add_Horizontal_Note("5", kcs_common.clsFunc.Return_Bar_Notes_Fi_A(_stirrup.Fi, Agc), Xn4A, -xSpace1, Yn4A, False)
        Render_Ex_Add_Line(Xn4, Yn4, Xn4A, Yn4A, ENUM_DrawingObjectLayer.CHI)
        'Thong ke
        Dim Ls1, Ls2 As Decimal
        Dim Fi1 As Decimal = _bottomBar.Fi
        Dim N1 As Decimal = _bottomBar.N
        Dim Fi2 As Decimal = _topBar.Fi
        Dim N2 As Decimal = _topBar.N
        Dim Fi3 As Decimal = _stirrup.Fi
        Dim A3 As Decimal = _stirrup.A
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt4, Yt4, Xt5A, Yt5A), 5)
        Render_Ex_Schedule_Straight(1, "1", Fi1, N1, Ls2)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt5B, Yt5B, Xt6, Yt6), 5)
        Render_Ex_Schedule_Straight(1, "2", Fi1, N1, Ls2)
        Ls1 = Bar_Lap 'Render_Ex_Round_Length(Render_Ex_Distance(Xt1A, Yt1A, Xt1, Yt1), 5)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt1, Yt1, Xt2, Yt2), 5)
        Render_Ex_Add_Schedule(23, "3", Fi2, N2, Ls1, Ls2, Ls2, Ls1)
        'Stirrup
        Ls1 = B - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Ls2 = H - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Dim N3 As Integer = 10
        Dim previousRunCount1 As Integer = N3
        N3 += (Render_Ex_Distance(X4, Y4, X5, Y5) - 4 * Agc - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount1)
        Dim previousRunCount2 As Integer = N3
        N3 += (Render_Ex_Distance(X5, Y5, X6, Y6) - 4 * Agc - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount2)
        Render_Ex_Add_Schedule(13, "5", Fi3, N3, Ls1, Ls2)
    End Sub

    ''' <summary>Chuyển nguyên các mốc và công thức Draw_Beam_Single_Type_06 của RCB_NET sang các adapter DrawingVisual dùng chung.</summary>
    Private Sub Render_Ex_Type_06(P1 As cSTR_Point)
        Dim SYS_Draw_Scale As Decimal = SYS_Config_Settings.DrawScale
        Dim L As Decimal = _input.L
        Dim C1 As Decimal = _input.C1
        Dim C2 As Decimal = _input.C2
        Dim D1 As Decimal = _input.D1
        Dim B As Decimal = _input.B
        Dim H As Decimal = _input.H
        Dim Bar_Lap As Integer = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_ChieuDaiNeo * _topBar.Fi

        Dim Xo As Decimal = P1.X
        Dim Yo As Decimal = P1.Y
        Dim X1 As Decimal = Xo
        Dim X2 As Decimal = X1 + L
        Dim X3 As Decimal = X1 + C1
        Dim X4 As Decimal = X2 - C2
        Dim Y1 As Decimal = Yo - D1
        Dim Y2 As Decimal = Y1 + D1
        Dim Y3 As Decimal = Render_Ex_Offset_Intersection(X1, Y1 - 1000, X1, Y1, X2, Y2, C1, H).Y
        Dim Y4 As Decimal = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X2, Y2 - 1000, H, C2).Y
        Dim Ymin As Decimal = Math.Min(Y1, Y2) - Bar_Lap - SupportExtension
        Dim Ymax As Decimal = Math.Max(Y1, Y2) + SupportExtension
        Dim Ydmin As Decimal = Ymin - DimensionOffset
        Dim Ydmax As Decimal = Ymax + DimensionOffset
        Dim Xdmin As Decimal = X1 - DimensionOffset
        Dim Xdmax As Decimal = X2 + DimensionOffset
        'AXIS
        Render_Ex_Add_Line(Xdmin, Y1, Xdmax, Y1, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(Xdmin, Y2, Xdmax, Y2, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(X1, Ydmin, X1, Ydmax, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(X2, Ydmin, X2, Ydmax, ENUM_DrawingObjectLayer.AXIS)
        'Goi ben trai
        Render_Ex_Add_Line(X1, Ymin, X1, Y1, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X3, Ymin, X3, Y3, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X1, X3, Ymin, 25)
        'Goi ben phai
        Render_Ex_Add_Line(X2, Ymin, X2, Y2, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X4, Ymin, X4, Y4, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X2, X4, Ymin, 25)
        _recordBoundary = True
        'Dam
        Render_Ex_Add_Line(X1, Y1, X2, Y2, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X3, Y3, X4, Y4, ENUM_DrawingObjectLayer.BORDER)
        _recordBoundary = False
        'DIM X Bottom
        Dim DimFoot As Decimal = DimensionFoot
        Dim DimFoot1 As Decimal = OuterDimensionFoot
        Dim DimFoot2 As Decimal = SmallDimensionFoot
        Render_Ex_Add_Dimension_X(X1, X3, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X3, X4, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X4, X2, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X1, X2, Ydmin, -DimFoot - DimFoot1)
        Render_Ex_Record_Title(X1 / 2 + X2 / 2, Ydmin - DimFoot - DimFoot1 - 2.5 * (2D * SmallTextHeight))
        'Ghi chu cot dai
        Render_Ex_Add_Stirrup_Mark(X3 / 2 + X4 / 2 - 2 * SmallTextHeight, Ydmin - DimFoot - 1.2 * SmallTextHeight, "3")
        'DIM Y
        Render_Ex_Add_Dimension_Y(Xdmax, Y1, Y2, DimFoot)
        'LEVEL
        If _input.Levels.ShowA = True Then Render_Ex_Add_Level(Xdmax + DimFoot + SYS_Draw_Scale, Y2, Render_Ex_Level("A") / 1000)
        If _input.Levels.ShowB = True Then Render_Ex_Add_Level(Xdmax + DimFoot + SYS_Draw_Scale, Y1, Render_Ex_Level("B") / 1000)
        Render_Ex_Set_Bar("2")
        'THEP
        Dim Ao As Decimal = (30D * SYS_Config_Settings.DrawScale / 25D)
        Dim xPoint1 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, Ao, Ao)
        Dim Xt1 As Decimal = xPoint1.X
        Dim Yt1 As Decimal = xPoint1.Y
        Dim Xt1A As Decimal = Xt1
        Dim Yt1A As Decimal = Yt1 - Bar_Lap
        Render_Ex_Add_Line(Xt1A, Yt1A, Xt1, Yt1, ENUM_DrawingObjectLayer.STEEL)
        Dim xPoint2 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X2, Ymin, Ao, Ao)
        Dim Xt2 As Decimal = xPoint2.X
        Dim Yt2 As Decimal = xPoint2.Y
        Render_Ex_Add_Line(Xt1, Yt1, Xt2, Yt2, ENUM_DrawingObjectLayer.STEEL)
        Dim Xt2A As Decimal = Xt2
        Dim Yt2A As Decimal = Yt2 - Bar_Lap
        Render_Ex_Add_Line(Xt2, Yt2, Xt2A, Yt2A, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar("1")
        Dim xPoint3 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, 2 * Ao, H - Ao)
        Dim Xt3 As Decimal = xPoint3.X
        Dim Yt3 As Decimal = xPoint3.Y
        Dim xPoint4 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X2, Ymin, H - Ao, 2 * Ao)
        Dim Xt4 As Decimal = xPoint4.X
        Dim Yt4 As Decimal = xPoint4.Y
        Render_Ex_Add_Line(Xt3, Yt3, Xt4, Yt4, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar(Nothing)
        'THEP DAI
        Dim Anfa1 As Decimal = Math.Atan2(Y2 - Y1, X2 - X1)
        Dim Agc As Decimal = ReinforcementSpacing  ' SYS_Beam_Single_Info.Rebar_Stirrup_GiaCuong.A
        Dim xPoint3gc As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, C1, H - Ao)
        Dim Array_DaiGiaCuong As List(Of cSTR_Line) = Render_Ex_Stirrup_Group(xPoint3gc, Anfa1, 50, Agc, H - 2 * Ao, 1)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Dim xPoint4gc As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X2, Ymin, H - Ao, C2)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint4gc, Anfa1, -50, -Agc, H - 2 * Ao, 1)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        'Bar Notes
        Dim xSpace As Decimal = BarNoteShelf
        Dim xSpace1 As Decimal = StirrupNoteShelf
        Dim PointN1 As cSTR_Point = Render_Ex_Polar_Point(Xt3 / 2 + Xt4 / 2, Yt3 / 2 + Yt4 / 2, -xSpace, Anfa1)
        Dim Xn1 As Decimal = PointN1.X 'Xt3 / 2 + Xt4 / 2
        Dim Yn1 As Decimal = PointN1.Y ' Yt3 / 2 + Yt4 / 2
        Dim Yn1A As Decimal = Yn1 - Ao - (6D * SYS_Config_Settings.DrawScale)
        Dim Xn2 As Decimal = Xt1 / 2 + Xt2 / 2
        Dim Yn2 As Decimal = Yt1 / 2 + Yt2 / 2
        Dim Yn2A As Decimal = Yn2 + Ao + (6D * SYS_Config_Settings.DrawScale)
        Render_Ex_Add_Bar_Note("1", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_bottomBar.N, _bottomBar.Fi), Xn1, xSpace, Yn1A, Yn1, True)
        Render_Ex_Add_Bar_Note("2", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_topBar.N, _topBar.Fi), Xn2, -xSpace, Yn2A, Yn2, True)
        Dim PSec_1 As cSTR_Point = Render_Ex_Polar_Point(Xn2, Yn2, 3 * SmallTextHeight, Anfa1)
        Dim PSec1 As cSTR_Point = Render_Ex_Polar_Point(PSec_1.X, PSec_1.Y, Ao + 1.5 * (1.6D * SmallTextHeight), Anfa1 + Math.PI / 2)
        Dim PSec2 As cSTR_Point = Render_Ex_Polar_Point(PSec1.X, PSec1.Y, H + 3 * (1.6D * SmallTextHeight), Anfa1 - Math.PI / 2)
        Render_Ex_Add_Section_Angle(PSec1.X, PSec1.Y, Anfa1, "1")
        Render_Ex_Add_Section_Angle(PSec2.X, PSec2.Y, Anfa1, "1")
        'Thong ke
        Dim Ls1, Ls2 As Decimal
        Dim Fi1 As Decimal = _bottomBar.Fi
        Dim N1 As Decimal = _bottomBar.N
        Dim Fi2 As Decimal = _topBar.Fi
        Dim N2 As Decimal = _topBar.N
        Dim Fi3 As Decimal = _stirrup.Fi
        Dim A3 As Decimal = _stirrup.A
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt3, Yt3, Xt4, Yt4), 5)
        Render_Ex_Schedule_Straight(1, "1", Fi1, N1, Ls2)
        Ls1 = Bar_Lap 'Render_Ex_Round_Length(Render_Ex_Distance(Xt1A, Yt1A, Xt1, Yt1), 5)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt1, Yt1, Xt2, Yt2), 5)
        Render_Ex_Add_Schedule(8, "2", Fi2, N2, Ls1, Ls2, Ls1)
        'Stirrup
        Ls1 = B - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Ls2 = H - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Dim N3 As Integer = 0
        Dim previousRunCount1 As Integer = N3
        N3 += (Render_Ex_Distance(X3, Y3, X4, Y4) - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount1)
        Render_Ex_Add_Schedule(13, "3", Fi3, N3, Ls1, Ls2)
    End Sub

    ''' <summary>Chuyển nguyên các mốc và công thức Draw_Beam_Single_Type_07 của RCB_NET sang các adapter DrawingVisual dùng chung.</summary>
    Private Sub Render_Ex_Type_07(P1 As cSTR_Point)
        Dim SYS_Draw_Scale As Decimal = SYS_Config_Settings.DrawScale
        Dim L As Decimal = _input.L
        Dim C1 As Decimal = _input.C1
        Dim C2 As Decimal = _input.C2
        Dim D1 As Decimal = _input.D1
        Dim B As Decimal = _input.B
        Dim H As Decimal = _input.H
        Dim Bar_Lap As Integer = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_ChieuDaiNeo * _topBar.Fi

        Dim Xo As Decimal = P1.X
        Dim Yo As Decimal = P1.Y
        Dim X1 As Decimal = Xo
        Dim X2 As Decimal = X1 + L
        Dim X3 As Decimal = X1 + C1
        Dim X4 As Decimal = X2 - C2
        Dim Y1 As Decimal = Yo
        Dim Y2 As Decimal = Y1 - D1
        Dim Y3 As Decimal = Render_Ex_Offset_Intersection(X1, Y1 - 1000, X1, Y1, X2, Y2, C1, H).Y
        Dim Y4 As Decimal = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X2, Y2 - 1000, H, C2).Y
        Dim Ymin As Decimal = Math.Min(Y1, Y2) - Bar_Lap - SupportExtension
        Dim Ymax As Decimal = Math.Max(Y1, Y2) + SupportExtension
        Dim Ydmin As Decimal = Ymin - DimensionOffset
        Dim Ydmax As Decimal = Ymax + DimensionOffset
        Dim Xdmin As Decimal = X1 - DimensionOffset
        Dim Xdmax As Decimal = X2 + DimensionOffset
        'AXIS
        Render_Ex_Add_Line(Xdmin, Y1, Xdmax, Y1, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(Xdmin, Y2, Xdmax, Y2, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(X1, Ydmin, X1, Ydmax, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(X2, Ydmin, X2, Ydmax, ENUM_DrawingObjectLayer.AXIS)
        'Goi ben trai
        Render_Ex_Add_Line(X1, Ymin, X1, Y1, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X3, Ymin, X3, Y3, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X1, X3, Ymin, 25)
        'Goi ben phai
        Render_Ex_Add_Line(X2, Ymin, X2, Y2, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X4, Ymin, X4, Y4, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X2, X4, Ymin, 25)
        _recordBoundary = True
        'Dam
        Render_Ex_Add_Line(X1, Y1, X2, Y2, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X3, Y3, X4, Y4, ENUM_DrawingObjectLayer.BORDER)
        _recordBoundary = False
        'DIM X Bottom
        Dim DimFoot As Decimal = DimensionFoot
        Dim DimFoot1 As Decimal = OuterDimensionFoot
        Dim DimFoot2 As Decimal = SmallDimensionFoot
        Render_Ex_Add_Dimension_X(X1, X3, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X3, X4, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X4, X2, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X1, X2, Ydmin, -DimFoot - DimFoot1)
        Render_Ex_Record_Title(X1 / 2 + X2 / 2, Ydmin - DimFoot - DimFoot1 - 2.5 * (2D * SmallTextHeight))
        'Ghi chu cot dai
        Render_Ex_Add_Stirrup_Mark(X3 / 2 + X4 / 2 - 2 * SmallTextHeight, Ydmin - DimFoot - 1.2 * SmallTextHeight, "3")
        'DIM Y
        Render_Ex_Add_Dimension_Y(Xdmax, Y1, Y2, DimFoot)
        'LEVEL
        If _input.Levels.ShowA = True Then Render_Ex_Add_Level(Xdmax + DimFoot + SYS_Draw_Scale, Y1, Render_Ex_Level("A") / 1000)
        If _input.Levels.ShowB = True Then Render_Ex_Add_Level(Xdmax + DimFoot + SYS_Draw_Scale, Y2, Render_Ex_Level("B") / 1000)
        Render_Ex_Set_Bar("2")
        'THEP
        Dim Ao As Decimal = (30D * SYS_Config_Settings.DrawScale / 25D)
        Dim xPoint1 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, Ao, Ao)
        Dim Xt1 As Decimal = xPoint1.X
        Dim Yt1 As Decimal = xPoint1.Y
        Dim Xt1A As Decimal = Xt1
        Dim Yt1A As Decimal = Yt1 - Bar_Lap
        Render_Ex_Add_Line(Xt1A, Yt1A, Xt1, Yt1, ENUM_DrawingObjectLayer.STEEL)
        Dim xPoint2 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X2, Ymin, Ao, Ao)
        Dim Xt2 As Decimal = xPoint2.X
        Dim Yt2 As Decimal = xPoint2.Y
        Render_Ex_Add_Line(Xt1, Yt1, Xt2, Yt2, ENUM_DrawingObjectLayer.STEEL)
        Dim Xt2A As Decimal = Xt2
        Dim Yt2A As Decimal = Yt2 - Bar_Lap
        Render_Ex_Add_Line(Xt2, Yt2, Xt2A, Yt2A, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar("1")
        Dim xPoint3 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, 2 * Ao, H - Ao)
        Dim Xt3 As Decimal = xPoint3.X
        Dim Yt3 As Decimal = xPoint3.Y
        Dim xPoint4 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X2, Ymin, H - Ao, 2 * Ao)
        Dim Xt4 As Decimal = xPoint4.X
        Dim Yt4 As Decimal = xPoint4.Y
        Render_Ex_Add_Line(Xt3, Yt3, Xt4, Yt4, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar(Nothing)
        'THEP DAI
        Dim Anfa1 As Decimal = Math.Atan2(Y2 - Y1, X2 - X1)
        Dim Agc As Decimal = ReinforcementSpacing  ' SYS_Beam_Single_Info.Rebar_Stirrup_GiaCuong.A
        Dim xPoint3gc As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, C1, H - Ao)
        Dim Array_DaiGiaCuong As List(Of cSTR_Line) = Render_Ex_Stirrup_Group(xPoint3gc, Anfa1, 50, Agc, H - 2 * Ao, 1)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Dim xPoint4gc As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X2, Ymin, H - Ao, C2)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint4gc, Anfa1, -50, -Agc, H - 2 * Ao, 1)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        'Bar Notes
        Dim xSpace As Decimal = BarNoteShelf
        Dim xSpace1 As Decimal = StirrupNoteShelf

        Dim Xn1 As Decimal = Xt3 / 2 + Xt4 / 2
        Dim Yn1 As Decimal = Yt3 / 2 + Yt4 / 2
        Dim Yn1A As Decimal = Yn1 - (6D * SYS_Config_Settings.DrawScale)
        Dim PointN2 As cSTR_Point = Render_Ex_Polar_Point(Xt1 / 2 + Xt2 / 2, Yt1 / 2 + Yt2 / 2, -xSpace, Anfa1)
        Dim Xn2 As Decimal = PointN2.X ' Xt1 / 2 + Xt2 / 2
        Dim Yn2 As Decimal = PointN2.Y ' Yt1 / 2 + Yt2 / 2
        Dim Yn2A As Decimal = Yn2 + (6D * SYS_Config_Settings.DrawScale)
        Render_Ex_Add_Bar_Note("1", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_bottomBar.N, _bottomBar.Fi), Xn1, -xSpace, Yn1A, Yn1, True)
        Render_Ex_Add_Bar_Note("2", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_topBar.N, _topBar.Fi), Xn2, xSpace, Yn2A, Yn2, True)
        Dim PSec_1 As cSTR_Point = Render_Ex_Polar_Point(Xn2, Yn2, xSpace + 3 * SmallTextHeight, Anfa1)
        Dim PSec1 As cSTR_Point = Render_Ex_Polar_Point(PSec_1.X, PSec_1.Y, Ao + 1.5 * (1.6D * SmallTextHeight), Anfa1 + Math.PI / 2)
        Dim PSec2 As cSTR_Point = Render_Ex_Polar_Point(PSec1.X, PSec1.Y, H + 3 * (1.6D * SmallTextHeight), Anfa1 - Math.PI / 2)
        Render_Ex_Add_Section_Angle(PSec1.X, PSec1.Y, Anfa1, "1")
        Render_Ex_Add_Section_Angle(PSec2.X, PSec2.Y, Anfa1, "1")
        'Thong ke
        Dim Ls1, Ls2 As Decimal
        Dim Fi1 As Decimal = _bottomBar.Fi
        Dim N1 As Decimal = _bottomBar.N
        Dim Fi2 As Decimal = _topBar.Fi
        Dim N2 As Decimal = _topBar.N
        Dim Fi3 As Decimal = _stirrup.Fi
        Dim A3 As Decimal = _stirrup.A
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt3, Yt3, Xt4, Yt4), 5)
        Render_Ex_Schedule_Straight(1, "1", Fi1, N1, Ls2)
        Ls1 = Bar_Lap 'Render_Ex_Round_Length(Render_Ex_Distance(Xt1A, Yt1A, Xt1, Yt1), 5)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt1, Yt1, Xt2, Yt2), 5)
        Render_Ex_Add_Schedule(8, "2", Fi2, N2, Ls1, Ls2, Ls1)
        'Stirrup
        Ls1 = B - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Ls2 = H - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Dim N3 As Integer = 0
        Dim previousRunCount1 As Integer = N3
        N3 += (Render_Ex_Distance(X3, Y3, X4, Y4) - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount1)
        Render_Ex_Add_Schedule(13, "3", Fi3, N3, Ls1, Ls2)
    End Sub

    ''' <summary>Chuyển nguyên các mốc và công thức Draw_Beam_Single_Type_08 của RCB_NET sang các adapter DrawingVisual dùng chung.</summary>
    Private Sub Render_Ex_Type_08(P1 As cSTR_Point)
        Dim SYS_Draw_Scale As Decimal = SYS_Config_Settings.DrawScale
        Dim L As Decimal = _input.L
        Dim L1 As Decimal = _input.HorizontalLength
        Dim C1 As Decimal = _input.C1
        Dim C2 As Decimal = _input.C2
        Dim D1 As Decimal = _input.D1
        Dim B As Decimal = _input.B
        Dim H As Decimal = _input.H
        Dim Bar_Lap As Integer = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_ChieuDaiNeo * _topBar.Fi

        Dim Xo As Decimal = P1.X
        Dim Yo As Decimal = P1.Y
        Dim X1 As Decimal = Xo
        Dim X2 As Decimal = X1 + L1
        Dim X3 As Decimal = X1 + L
        Dim X4 As Decimal = X1 + C1
        Dim X6 As Decimal = X3 - C2
        Dim Y1 As Decimal = Yo
        Dim Y2 As Decimal = Y1
        Dim Y3 As Decimal = Y2 - D1
        Dim Y4 As Decimal = Y1 - H
        Dim Y5 As Decimal = Y4
        Dim Y6 As Decimal = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X3, Y3 - 1000, H, C2).Y
        Dim X5 As Decimal = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, H, H).X
        Dim Ymin As Decimal = Math.Min(Y1, Y3) - Bar_Lap - SupportExtension
        Dim Ymax As Decimal = Math.Max(Y1, Y3) + SupportExtension
        Dim Ydmin As Decimal = Ymin - DimensionOffset
        Dim Ydmax As Decimal = Ymax + DimensionOffset
        Dim Xdim As Decimal = X3 + DimensionOffset
        Dim Anfa1 As Decimal = Math.Atan2(Y2 - Y1, X2 - X1)
        Dim Anfa2 As Decimal = Math.Atan2(Y3 - Y2, X3 - X2)
        'Axis
        Render_Ex_Add_Line(X1 - 2 * SYS_Draw_Scale, Y2, Xdim, Y2, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(X1, Ydmin, X1, Ydmax, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(X3, Ydmin, X3, Ydmax, ENUM_DrawingObjectLayer.AXIS)
        'Goi ben trai
        Render_Ex_Add_Line(X1, Ymin, X1, Y1, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X4, Ymin, X4, Y4, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X1, X4, Ymin, 25)
        'Goi ben phai
        Render_Ex_Add_Line(X6, Ymin, X6, Y6, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X3, Ymin, X3, Y3, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X3, X6, Ymin, 25)
        _recordBoundary = True
        'Dam
        Render_Ex_Add_Line(X1, Y1, X2, Y2, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X2, Y2, X3, Y3, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X4, Y4, X5, Y5, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X5, Y5, X6, Y6, ENUM_DrawingObjectLayer.BORDER)
        _recordBoundary = False
        'DIM X Bottom
        Dim DimFoot As Decimal = DimensionFoot
        Dim DimFoot1 As Decimal = OuterDimensionFoot
        Dim DimFoot2 As Decimal = SmallDimensionFoot
        Render_Ex_Add_Dimension_X(X1, X4, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X4, X6, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X6, X3, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X1, X3, Ydmin, -DimFoot - DimFoot1)
        Render_Ex_Record_Title(X1 / 2 + X3 / 2, Ydmin - DimFoot - DimFoot1 - 2.5 * (2D * SmallTextHeight))
        'Ghi chu cot dai
        Render_Ex_Add_Stirrup_Mark(X4 / 2 + X6 / 2 - 2 * SmallTextHeight, Ydmin - DimFoot - 1.2 * SmallTextHeight, "4")
        'DIM X Top
        Render_Ex_Add_Dimension_X(X1, X2, Ydmax, DimFoot)
        Render_Ex_Add_Dimension_X(X2, X3, Ydmax, DimFoot)
        'DIM Y
        Render_Ex_Add_Dimension_Y(Xdim, Y3, Y2, DimFoot)

        'LEVEL
        If _input.Levels.ShowA = True Then Render_Ex_Add_Level(Xdim + DimFoot + SYS_Draw_Scale, Y2, Render_Ex_Level("A") / 1000)
        If _input.Levels.ShowB = True Then Render_Ex_Add_Level(Xdim + DimFoot + SYS_Draw_Scale, Y3, Render_Ex_Level("B") / 1000)
        Render_Ex_Set_Bar("3")
        'THEP
        Dim Ao As Decimal = (30D * SYS_Config_Settings.DrawScale / 25D)
        ' Dim xPoint1 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, Ao, Ao)
        Dim Xt1 As Decimal = X1 + Ao
        Dim Yt1 As Decimal = Y1 - Ao
        Dim Xt1A As Decimal = Xt1
        Dim Yt1A As Decimal = Yt1 - Bar_Lap
        Render_Ex_Add_Line(Xt1A, Yt1A, Xt1, Yt1, ENUM_DrawingObjectLayer.STEEL)
        Dim xPoint2 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, Ao, Ao)
        Dim Xt2 As Decimal = xPoint2.X
        Dim Yt2 As Decimal = xPoint2.Y
        Render_Ex_Add_Line(Xt1, Yt1, Xt2, Yt2, ENUM_DrawingObjectLayer.STEEL)
        Dim xPoint3 As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X3, Ymin, Ao, Ao)
        Dim Xt3 As Decimal = xPoint3.X
        Dim Yt3 As Decimal = xPoint3.Y
        Dim Xt3A As Decimal = Xt3
        Dim Yt3A As Decimal = Yt3 - Bar_Lap
        Render_Ex_Add_Line(Xt2, Yt2, Xt3, Yt3, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Add_Line(Xt3, Yt3, Xt3A, Yt3A, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar("1")
        Dim xPoint4 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, 2 * Ao, H - Ao)
        Dim Xt4 As Decimal = xPoint4.X
        Dim Yt4 As Decimal = xPoint4.Y
        Dim xPoint5 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, H - Ao, H - Ao)
        Dim xPoint5A As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, H - Ao, 2 * Ao)
        Dim Xt5A As Decimal = xPoint5A.X
        Dim Yt5A As Decimal = xPoint5A.Y
        If Render_Ex_Distance(xPoint5.X, xPoint5.Y, xPoint5A.X, xPoint5A.Y) > Bar_Lap Then
            Xt5A = xPoint5.X + Bar_Lap
        End If
        Render_Ex_Add_Line(Xt4, Yt4, Xt5A, Yt5A, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar("2")
        Dim xPoint5B As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, 2 * Ao, H - Ao)
        Dim Xt5B As Decimal = xPoint5B.X
        Dim Yt5B As Decimal = xPoint5B.Y
        If Render_Ex_Distance(xPoint5.X, xPoint5.Y, xPoint5B.X, xPoint5B.Y) > Bar_Lap Then
            xPoint5B = Render_Ex_Polar_Point(xPoint5.X, xPoint5.Y, -Bar_Lap, Anfa2)
        Xt5B = xPoint5B.X
        Yt5B = xPoint5B.Y
        End If
        Dim xPoint6 As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X3, Ymin, H - Ao, 2 * Ao)
        Dim Xt6 As Decimal = xPoint6.X
        Dim Yt6 As Decimal = xPoint6.Y
        Render_Ex_Add_Line(Xt5B, Yt5B, Xt6, Yt6, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar(Nothing)
        'THEP DAI
        Dim Agc As Decimal = ReinforcementSpacing  ' SYS_Beam_Single_Info.Rebar_Stirrup_GiaCuong.A
        Dim xPoint4gc As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, C1, H - Ao)
        Dim Array_DaiGiaCuong As List(Of cSTR_Line) = Render_Ex_Stirrup_Group(xPoint4gc, Anfa1, 50, Agc, H - 2 * Ao, 1)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Dim xPoint6gc As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X3, Ymin, H - Ao, C2)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint6gc, Anfa2, -50, -Agc, H - 2 * Ao, 1)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint5, Anfa1, -50, -Agc, H - 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint5, Anfa2, 50, Agc, H - 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        'Bar Notes
        Dim xSpace As Decimal = BarNoteShelf
        Dim xSpace1 As Decimal = StirrupNoteShelf
        'Dim PointN1 As cSTR_Point = Render_Ex_Polar_Point(Xt4 / 2 + xPoint5.X / 2, Yt4 / 2 + xPoint5.Y / 2, -xSpace, Anfa1)
        Dim Xn1 As Decimal = Xt1 / 2 + Xt2 / 2
        Dim Yn1 As Decimal = Yt4 'Yt1 / 2 + Yt2 / 2
        Dim Yn1A As Decimal = Yn1 - (6D * SYS_Config_Settings.DrawScale)
        Dim Xn2 As Decimal = Xt5B / 2 + Xt6 / 2
        Dim Yn2 As Decimal = Yt5B / 2 + Yt6 / 2
        Dim Yn2A As Decimal = Yn2 - Ao - (6D * SYS_Config_Settings.DrawScale)
        Dim Xn3 As Decimal = Xn1 ' Xt1 / 2 + Xt2 / 2
        Dim Yn3 As Decimal = Yt1 / 2 + Yt2 / 2
        Dim Yn3A As Decimal = Y1 + (4D * SYS_Config_Settings.DrawScale)
        Dim Xn4 As Decimal = xPoint5.X - 50 - 1.5 * Agc
        Dim Yn4 As Decimal = Y1 - H / 2 'Render_Ex_Polar_Point(Xn4_2, Yn4_2, -1.5 * Agc, Anfa1).Y
        Dim Yn4A As Decimal = Y1 + (4D * SYS_Config_Settings.DrawScale) 'Render_Ex_Polar_Point(Xn4, Yn4, H / 2 + (6D * SYS_Config_Settings.DrawScale), Anfa1 + Math.PI / 2).Y
        Render_Ex_Add_Bar_Note("1", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_bottomBar.N, _bottomBar.Fi), Xn1, -xSpace, Yn1A, Yn1, True)
        Render_Ex_Add_Bar_Note("2", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_bottomBar.N, _bottomBar.Fi), Xn2, -xSpace, Yn2A, Yn2, True)
        Render_Ex_Add_Bar_Note("3", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_topBar.N, _topBar.Fi), Xn3, -xSpace, Yn3A, Yn3, True)
        Dim PSec_1 As cSTR_Point = Render_Ex_Polar_Point(Xn3, Yn3, 3 * SmallTextHeight, Anfa1)
        Dim PSec1 As cSTR_Point = Render_Ex_Polar_Point(PSec_1.X, PSec_1.Y, Ao + 1.5 * (1.6D * SmallTextHeight), Anfa1 + Math.PI / 2)
        Dim PSec2 As cSTR_Point = Render_Ex_Polar_Point(PSec1.X, PSec1.Y, H + 3 * (1.6D * SmallTextHeight), Anfa1 - Math.PI / 2)
        Render_Ex_Add_Section_Angle(PSec1.X, PSec1.Y, Anfa1, "1")
        Render_Ex_Add_Section_Angle(PSec2.X, PSec2.Y, Anfa1, "1")
        'Ghi chú đai gia cường
        Render_Ex_Add_Bar_Note("4", kcs_common.clsFunc.Return_Bar_Notes_Fi_A(_stirrup.Fi, Agc), Xn4, xSpace1, Yn4A, Yn4, False)
        Render_Ex_Add_Line(Xn4 - 2.5 * Agc, Yn4, Xn4 + 1.5 * Agc, Yn4, ENUM_DrawingObjectLayer.CHI)
        Render_Ex_Add_Stick(Xn4 - 2.5 * Agc, Yn4)
        Render_Ex_Add_Stick(Xn4 + 1.5 * Agc, Yn4)
        'Thong ke
        Dim Ls1, Ls2, Ls3 As Decimal
        Dim Fi1 As Decimal = _bottomBar.Fi
        Dim N1 As Decimal = _bottomBar.N
        Dim Fi2 As Decimal = _topBar.Fi
        Dim N2 As Decimal = _topBar.N
        Dim Fi3 As Decimal = _stirrup.Fi
        Dim A3 As Decimal = _stirrup.A
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt4, Yt4, Xt5A, Yt5A), 5)
        Render_Ex_Schedule_Straight(1, "1", Fi1, N1, Ls2)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt5B, Yt5B, Xt6, Yt6), 5)
        Render_Ex_Schedule_Straight(1, "2", Fi1, N1, Ls2)
        Ls1 = Bar_Lap 'Render_Ex_Round_Length(Render_Ex_Distance(Xt1A, Yt1A, Xt1, Yt1), 5)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt1, Yt1, Xt2, Yt2), 5)
        Ls3 = Render_Ex_Round_Length(Render_Ex_Distance(Xt2, Yt2, Xt3, Yt3), 5)
        Render_Ex_Add_Schedule(23, "3", Fi2, N2, Ls1, Ls2, Ls3, Ls1)
        'Stirrup
        Ls1 = B - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Ls2 = H - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Dim N3 As Integer = 10
        Dim previousRunCount1 As Integer = N3
        N3 += (Render_Ex_Distance(X4, Y4, X5, Y5) - 4 * Agc - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount1)
        Dim previousRunCount2 As Integer = N3
        N3 += (Render_Ex_Distance(X5, Y5, X6, Y6) - 4 * Agc - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount2)
        Render_Ex_Add_Schedule(13, "5", Fi3, N3, Ls1, Ls2)
    End Sub

    ''' <summary>Chuyển nguyên các mốc và công thức Draw_Beam_Single_Type_09 của RCB_NET sang các adapter DrawingVisual dùng chung.</summary>
    Private Sub Render_Ex_Type_09(P1 As cSTR_Point)
        Dim SYS_Draw_Scale As Decimal = SYS_Config_Settings.DrawScale
        Dim L As Decimal = _input.L
        Dim L1 As Decimal = _input.HorizontalLength
        Dim C1 As Decimal = _input.C1
        Dim C2 As Decimal = _input.C2
        Dim D1 As Decimal = _input.D1
        Dim B As Decimal = _input.B
        Dim H As Decimal = _input.H
        Dim Bar_Lap As Integer = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_ChieuDaiNeo * _topBar.Fi

        Dim Xo As Decimal = P1.X
        Dim Yo As Decimal = P1.Y
        Dim X1 As Decimal = Xo
        Dim X2 As Decimal = X1 + L - L1
        Dim X3 As Decimal = X1 + L
        Dim X4 As Decimal = X1 + C1
        Dim X6 As Decimal = X3 - C2
        Dim Y1 As Decimal = Yo - D1
        Dim Y2 As Decimal = Y1 + D1
        Dim Y3 As Decimal = Y2
        Dim Y4 As Decimal = Render_Ex_Offset_Intersection(X1, Y1 - 1000, X1, Y1, X2, Y2, C1, H).Y
        Dim Y5 As Decimal = Y2 - H
        Dim Y6 As Decimal = Y5
        Dim X5 As Decimal = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, H, H).X
        Dim Ymin As Decimal = Math.Min(Y1, Y3) - Bar_Lap - SupportExtension
        Dim Ymax As Decimal = Math.Max(Y1, Y3) + SupportExtension
        Dim Ydmin As Decimal = Ymin - DimensionOffset
        Dim Ydmax As Decimal = Ymax + DimensionOffset
        Dim Xdmax As Decimal = X3 + DimensionOffset
        Dim Xdmin As Decimal = X1 - DimensionOffset
        Dim Anfa1 As Decimal = Math.Atan2(Y2 - Y1, X2 - X1)
        Dim Anfa2 As Decimal = Math.Atan2(Y3 - Y2, X3 - X2)
        'Axis
        Render_Ex_Add_Line(Xdmin, Y1, Xdmax, Y1, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(Xdmin, Y2, Xdmax, Y2, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(X1, Ydmin, X1, Ydmax, ENUM_DrawingObjectLayer.AXIS)
        Render_Ex_Add_Line(X3, Ydmin, X3, Ydmax, ENUM_DrawingObjectLayer.AXIS)
        'Goi ben trai
        Render_Ex_Add_Line(X1, Ymin, X1, Y1, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X4, Ymin, X4, Y4, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X1, X4, Ymin, 25)
        'Goi ben phai
        Render_Ex_Add_Line(X6, Ymin, X6, Y6, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X3, Ymin, X3, Y3, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Break(X3, X6, Ymin, 25)
        _recordBoundary = True
        'Dam
        Render_Ex_Add_Line(X1, Y1, X2, Y2, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X2, Y2, X3, Y3, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X4, Y4, X5, Y5, ENUM_DrawingObjectLayer.BORDER)
        Render_Ex_Add_Line(X5, Y5, X6, Y6, ENUM_DrawingObjectLayer.BORDER)
        _recordBoundary = False
        'DIM X Bottom
        Dim DimFoot As Decimal = DimensionFoot
        Dim DimFoot1 As Decimal = OuterDimensionFoot
        Dim DimFoot2 As Decimal = SmallDimensionFoot
        Render_Ex_Add_Dimension_X(X1, X4, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X4, X6, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X6, X3, Ydmin, -DimFoot)
        Render_Ex_Add_Dimension_X(X1, X3, Ydmin, -DimFoot - DimFoot1)
        Render_Ex_Record_Title(X1 / 2 + X3 / 2, Ydmin - DimFoot - DimFoot1 - 2.5 * (2D * SmallTextHeight))
        'Ghi chu cot dai
        Render_Ex_Add_Stirrup_Mark(X4 / 2 + X6 / 2 - 2 * SmallTextHeight, Ydmin - DimFoot - 1.2 * SmallTextHeight, "4")
        'DIM X Top
        Render_Ex_Add_Dimension_X(X1, X2, Ydmax, DimFoot)
        Render_Ex_Add_Dimension_X(X2, X3, Ydmax, DimFoot)
        'DIM Y
        Render_Ex_Add_Dimension_Y(Xdmax, Y1, Y2, DimFoot)
        'LEVEL
        If _input.Levels.ShowA = True Then Render_Ex_Add_Level(Xdmax + DimFoot + SYS_Draw_Scale, Y2, Render_Ex_Level("A") / 1000)
        If _input.Levels.ShowB = True Then Render_Ex_Add_Level(Xdmax + DimFoot + SYS_Draw_Scale, Y3, Render_Ex_Level("B") / 1000)
        Render_Ex_Set_Bar("3")
        'THEP
        Dim Ao As Decimal = (30D * SYS_Config_Settings.DrawScale / 25D)
        Dim xPoint1 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, Ao, Ao)
        Dim Xt1 As Decimal = xPoint1.X ' X1 + Ao
        Dim Yt1 As Decimal = xPoint1.Y ' Y1 - Ao
        Dim Xt1A As Decimal = Xt1
        Dim Yt1A As Decimal = Yt1 - Bar_Lap
        Render_Ex_Add_Line(Xt1A, Yt1A, Xt1, Yt1, ENUM_DrawingObjectLayer.STEEL)
        Dim xPoint2 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, Ao, Ao)
        Dim Xt2 As Decimal = xPoint2.X
        Dim Yt2 As Decimal = xPoint2.Y
        Render_Ex_Add_Line(Xt1, Yt1, Xt2, Yt2, ENUM_DrawingObjectLayer.STEEL)
        Dim xPoint3 As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X3, Ymin, Ao, Ao)
        Dim Xt3 As Decimal = xPoint3.X
        Dim Yt3 As Decimal = xPoint3.Y
        Dim Xt3A As Decimal = Xt3
        Dim Yt3A As Decimal = Yt3 - Bar_Lap
        Render_Ex_Add_Line(Xt2, Yt2, Xt3, Yt3, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Add_Line(Xt3, Yt3, Xt3A, Yt3A, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar("1")
        Dim xPoint4 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, 2 * Ao, H - Ao)
        Dim Xt4 As Decimal = xPoint4.X
        Dim Yt4 As Decimal = xPoint4.Y
        Dim xPoint5 As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, H - Ao, H - Ao)
        Dim xPoint5A As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, H - Ao, 2 * Ao)
        Dim Xt5A As Decimal = xPoint5A.X
        Dim Yt5A As Decimal = xPoint5A.Y
        If Render_Ex_Distance(xPoint5.X, xPoint5.Y, xPoint5A.X, xPoint5A.Y) > Bar_Lap Then
            xPoint5A = Render_Ex_Polar_Point(xPoint5.X, xPoint5.Y, Bar_Lap, Anfa1)
        Xt5A = xPoint5A.X
        Yt5A = xPoint5A.Y
        End If
        Render_Ex_Add_Line(Xt4, Yt4, Xt5A, Yt5A, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar("2")
        Dim xPoint5B As cSTR_Point = Render_Ex_Offset_Intersection(X1, Y1, X2, Y2, X3, Y3, 2 * Ao, H - Ao)
        Dim Xt5B As Decimal = xPoint5B.X
        Dim Yt5B As Decimal = xPoint5B.Y
        If Render_Ex_Distance(xPoint5.X, xPoint5.Y, xPoint5B.X, xPoint5B.Y) > Bar_Lap Then
            xPoint5B = Render_Ex_Polar_Point(xPoint5.X, xPoint5.Y, -Bar_Lap, Anfa2)
        Xt5B = xPoint5B.X
        Yt5B = xPoint5B.Y
        End If
        Dim xPoint6 As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X3, Ymin, H - Ao, 2 * Ao)
        Dim Xt6 As Decimal = xPoint6.X
        Dim Yt6 As Decimal = xPoint6.Y
        Render_Ex_Add_Line(Xt5B, Yt5B, Xt6, Yt6, ENUM_DrawingObjectLayer.STEEL)
        Render_Ex_Set_Bar(Nothing)
        'THEP DAI
        Dim Agc As Decimal = ReinforcementSpacing  ' SYS_Beam_Single_Info.Rebar_Stirrup_GiaCuong.A
        Dim xPoint4gc As cSTR_Point = Render_Ex_Offset_Intersection(X1, Ymin, X1, Y1, X2, Y2, C1, H - Ao)
        Dim Array_DaiGiaCuong As List(Of cSTR_Line) = Render_Ex_Stirrup_Group(xPoint4gc, Anfa1, 50, Agc, H - 2 * Ao, 1)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Dim xPoint6gc As cSTR_Point = Render_Ex_Offset_Intersection(X2, Y2, X3, Y3, X3, Ymin, H - Ao, C2)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint6gc, Anfa2, -50, -Agc, H - 2 * Ao, 1)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint5, Anfa1, -50, -Agc, H - 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        Array_DaiGiaCuong = Render_Ex_Stirrup_Group(xPoint5, Anfa2, 50, Agc, H - 2 * Ao, 5)
        Render_Ex_Draw_Stirrup_Group(Array_DaiGiaCuong)
        'Bar Notes
        Dim xSpace As Decimal = BarNoteShelf
        Dim xSpace1 As Decimal = StirrupNoteShelf
        'Dim PointN1 As cSTR_Point = Render_Ex_Polar_Point(Xt4 / 2 + xPoint5.X / 2, Yt4 / 2 + xPoint5.Y / 2, -xSpace, Anfa1)
        Dim Xn1 As Decimal = Xt4 / 2 + xPoint5.X / 2
        Dim Yn1 As Decimal = Yt4 / 2 + xPoint5.Y / 2
        Dim Yn1A As Decimal = Yn1 - Ao - (6D * SYS_Config_Settings.DrawScale)
        Dim Xn2 As Decimal = Xt2 / 2 + Xt3 / 2 'Xt5B / 2 + Xt6 / 2
        Dim Yn2 As Decimal = Yt6 'Yt5B / 2 + Yt6 / 2
        Dim Yn2A As Decimal = Yn2 - Ao - (6D * SYS_Config_Settings.DrawScale)
        Dim Xn3 As Decimal = Xn2 'Xn1 ' Xt1 / 2 + Xt2 / 2
        Dim Yn3 As Decimal = Yt2 'Yt1 / 2 + Yt2 / 2
        Dim Yn3A As Decimal = Yn3 + Ao + (4D * SYS_Config_Settings.DrawScale)
        Dim Xn4 As Decimal = xPoint5.X + 50 + 1.5 * Agc
        Dim Yn4 As Decimal = Y2 - H / 2 'Render_Ex_Polar_Point(Xn4_2, Yn4_2, -1.5 * Agc, Anfa1).Y
        Dim Yn4A As Decimal = Y2 + (4D * SYS_Config_Settings.DrawScale) 'Render_Ex_Polar_Point(Xn4, Yn4, H / 2 + (6D * SYS_Config_Settings.DrawScale), Anfa1 + Math.PI / 2).Y
        Render_Ex_Add_Bar_Note("1", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_bottomBar.N, _bottomBar.Fi), Xn1, xSpace, Yn1A, Yn1, True)
        Render_Ex_Add_Bar_Note("2", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_bottomBar.N, _bottomBar.Fi), Xn2, xSpace, Yn2A, Yn2, True)
        Render_Ex_Add_Bar_Note("3", kcs_common.clsFunc.Return_Bar_Notes_N_Fi(_topBar.N, _topBar.Fi), Xn3, xSpace, Yn3A, Yn3, True)
        Dim PSec_1 As cSTR_Point = Render_Ex_Polar_Point(Xn1, Yn1, xSpace + 3 * SmallTextHeight, Anfa1)
        Dim PSec1 As cSTR_Point = Render_Ex_Polar_Point(PSec_1.X, PSec_1.Y, Ao + 1.5 * (1.6D * SmallTextHeight), Anfa1 - Math.PI / 2)
        Dim PSec2 As cSTR_Point = Render_Ex_Polar_Point(PSec1.X, PSec1.Y, H + 3 * (1.6D * SmallTextHeight), Anfa1 + Math.PI / 2)
        Render_Ex_Add_Section_Angle(PSec1.X, PSec1.Y, Anfa1, "1")
        Render_Ex_Add_Section_Angle(PSec2.X, PSec2.Y, Anfa1, "1")
        'Ghi chú đai gia cường
        Render_Ex_Add_Bar_Note("4", kcs_common.clsFunc.Return_Bar_Notes_Fi_A(_stirrup.Fi, Agc), Xn4, xSpace1, Yn4A, Yn4, False)
        Render_Ex_Add_Line(Xn4 - 1.5 * Agc, Yn4, Xn4 + 2.5 * Agc, Yn4, ENUM_DrawingObjectLayer.CHI)
        Render_Ex_Add_Stick(Xn4 - 1.5 * Agc, Yn4)
        Render_Ex_Add_Stick(Xn4 + 2.5 * Agc, Yn4)
        'Thong ke
        Dim Ls1, Ls2, Ls3 As Decimal
        Dim Fi1 As Decimal = _bottomBar.Fi
        Dim N1 As Decimal = _bottomBar.N
        Dim Fi2 As Decimal = _topBar.Fi
        Dim N2 As Decimal = _topBar.N
        Dim Fi3 As Decimal = _stirrup.Fi
        Dim A3 As Decimal = _stirrup.A
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt4, Yt4, Xt5A, Yt5A), 5)
        Render_Ex_Schedule_Straight(1, "1", Fi1, N1, Ls2)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt5B, Yt5B, Xt6, Yt6), 5)
        Render_Ex_Schedule_Straight(1, "2", Fi1, N1, Ls2)
        Ls1 = Bar_Lap 'Render_Ex_Round_Length(Render_Ex_Distance(Xt1A, Yt1A, Xt1, Yt1), 5)
        Ls2 = Render_Ex_Round_Length(Render_Ex_Distance(Xt1, Yt1, Xt2, Yt2), 5)
        Ls3 = Render_Ex_Round_Length(Render_Ex_Distance(Xt2, Yt2, Xt3, Yt3), 5)
        Render_Ex_Add_Schedule(23, "3", Fi2, N2, Ls1, Ls2, Ls3, Ls1)
        'Stirrup
        Ls1 = B - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Ls2 = H - 2 * kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_Cover_PhanThan
        Dim N3 As Integer = 10
        Dim previousRunCount1 As Integer = N3
        N3 += (Render_Ex_Distance(X4, Y4, X5, Y5) - 4 * Agc - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount1)
        Dim previousRunCount2 As Integer = N3
        N3 += (Render_Ex_Distance(X5, Y5, X6, Y6) - 4 * Agc - 2 * 50 - A3) / A3
        _runCounts.Add(N3 - previousRunCount2)
        Render_Ex_Add_Schedule(13, "5", Fi3, N3, Ls1, Ls2)
    End Sub
#End Region

#Region "Cache thep, mat cat va thong ke cua mau"
    ''' <summary>Đổi mã mảnh của mẫu cũ sang số từ lõi chung rồi đồng bộ hình dọc, cache, đai và CTK trước khi dựng mặt cắt.</summary>
    Private Sub Render_Ex_Assign_Marks()
        Dim candidates As New List(Of cSTR_RebarMarkCandidate)()
        Dim marks As New Dictionary(Of String, String)(StringComparer.Ordinal)
        For Each bar In _model.Design
            Dim rendered = molRender.List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = bar.id)
            For Each piece In rendered.Segment_List
                Dim sourceMark As String = piece.Mark
                Dim row = _schedule.First(Function(item) item.label = sourceMark)
                Dim shape = CTK.clsCTK_Shape.Get_Shape_Key(CTK.clsCTK_Shape.Get_Piece_Points(piece))
                Dim dimensions = String.Join(":", New Decimal() {row.Type_ID, row.Fi, row.L1, row.L2, row.L3, row.L4, row.M}.Select(Function(value) value.ToString(CultureInfo.InvariantCulture)))
                candidates.Add(New cSTR_RebarMarkCandidate With {
                    .Group = clsRebarMarks.Get_Longitudinal_Group(bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP, True),
                    .StartX = piece.RenderPoints.Min(Function(point) point.X), .SourceOrder = bar.id,
                    .ShapeKey = dimensions & ":" & shape,
                    .ApplyMark = Sub(mark)
                                     marks(sourceMark) = mark
                                     piece.Mark = mark
                                     piece.Info.SH = mark
                                 End Sub})
            Next
        Next
        Dim stirrupRow = _schedule.First(Function(row) row.Type_ID = 13)
        Dim stirrupSource As String = stirrupRow.label
        candidates.Add(New cSTR_RebarMarkCandidate With {
            .Group = ENUM_RebarMarkGroup.Stirrup, .ShapeKey = "SIMPLE_STIRRUP",
            .ApplyMark = Sub(mark) marks(stirrupSource) = mark})
        clsRebarMarks.Assign_Marks(candidates)
        For Each noteText As cSTR_DrawingText In _drawing.OfType(Of cSTR_DrawingText)()
            If noteText.layer <> ENUM_DrawingObjectLayer.SOTHEP_TEXT Then Continue For
            Dim mark As String = Nothing
            If marks.TryGetValue(noteText.text_string, mark) Then noteText.text_string = mark
        Next
        For Each row In _schedule
            row.label = marks(row.label)
        Next
        Dim scheduleGroups = _schedule.GroupBy(Function(row) row.label).ToList()
        Dim mergedSchedule As New List(Of cSTR_CTK_Info)()
        For Each group In scheduleGroups
            Dim row = group.First()
            row.SL = group.Sum(Function(item) item.SL)
            mergedSchedule.Add(row)
        Next
        _schedule.Clear()
        _schedule.AddRange(mergedSchedule)
        For Each bar In _model.Design
            Dim rendered = molRender.List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = bar.id)
            bar.Info.SH = String.Join(",", rendered.Segment_List.Select(Function(piece) piece.Mark).Distinct())
            rendered.Info.SH = bar.Info.SH
            _model.RenderMarks.BarMarks(bar.id) = bar.Info.SH
        Next
        For Each zone In _model.List_Beam(0).StirrupZones
            zone.Info.SH = marks(stirrupSource)
            Dim zoneKey As String = "0:" & zone.id.ToString(CultureInfo.InvariantCulture)
            _model.RenderMarks.StirrupMarks(zoneKey) = zone.Info.SH
        Next
        _model.RenderMarks.SourceKey = clsRCB_RebarMarks.Get_Source_Key(_model, SYS_Config_Settings)
    End Sub

    ''' <summary>Ghép cạnh của một mảnh theo liên kết đầu mút; các đầu rời do nối chồng vẫn thuộc các số hiệu riêng, không tự nối qua khoảng trống.</summary>
    Private Function Render_Ex_Bar_Path(edges As List(Of cSTR_Line)) As List(Of cSTR_Point)
        Dim endpoints = edges.SelectMany(Function(edge) New cSTR_Point() {edge.Get_P1(), edge.Get_P2()}).ToList()
        Dim starts As New List(Of cSTR_Point)()
        For Each point In endpoints
            Dim matching = endpoints.Where(Function(other) Render_Ex_Same_Point(point, other)).ToList()
            If matching.Count = 1 Then starts.Add(point)
        Next
        If starts.Count <> 2 Then Throw New InvalidOperationException("Mảnh thép không có đúng hai đầu vật lý.")
        Dim current = starts.OrderBy(Function(point) point.X).ThenBy(Function(point) point.Y).First()
        Dim remaining As New List(Of cSTR_Line)(edges)
        Dim result As New List(Of cSTR_Point) From {New cSTR_Point(current.X, current.Y)}
        While remaining.Count > 0
            Dim connected = remaining.FirstOrDefault(Function(edge) Render_Ex_Same_Point(edge.Get_P1(), current) OrElse Render_Ex_Same_Point(edge.Get_P2(), current))
            If connected Is Nothing Then Throw New InvalidOperationException("Các cạnh của cùng số hiệu thép bị rời nhau.")
            Dim nextPoint = connected.Get_P2()
            If Render_Ex_Same_Point(nextPoint, current) Then nextPoint = connected.Get_P1()
            result.Add(New cSTR_Point(nextPoint.X, nextPoint.Y))
            current = nextPoint
            remaining.Remove(connected)
        End While
        Return result
    End Function

    ''' <summary>So hai đầu mút mm với dung sai 0,001 để nhận sai số chuyển adapter hình học.</summary>
    Private Function Render_Ex_Same_Point(first As cSTR_Point, last As cSTR_Point) As Boolean
        Return Math.Abs(first.X - last.X) <= 0.001D AndAlso Math.Abs(first.Y - last.Y) <= 0.001D
    End Function

    ''' <summary>Công bố biên bê tông, gối và các mảnh thép vào cache renderer hiện có; giữ nguyên model thiết kế và cấu hình.</summary>
    Private Sub Render_Ex_Publish_Caches()
        Dim edgeCount As Integer = _boundary.Count \ 2
        If edgeCount < 1 OrElse edgeCount * 2 <> _boundary.Count Then Throw New InvalidOperationException("Thiếu hai biên bê tông của mẫu dầm.")
        Dim topEdges = _boundary.Take(edgeCount).ToList()
        Dim bottomEdges = _boundary.Skip(edgeCount).ToList()
        Dim top As New List(Of cSTR_Point) From {topEdges(0).Get_P1()}
        top.AddRange(topEdges.Select(Function(edge) edge.Get_P2()))
        Dim bottom As New List(Of cSTR_Point) From {bottomEdges(0).Get_P1()}
        bottom.AddRange(bottomEdges.Select(Function(edge) edge.Get_P2()))
        Dim region As New List(Of cSTR_Point)(top)
        region.AddRange(bottom.AsEnumerable().Reverse())
        region.Add(New cSTR_Point(region(0).X, region(0).Y))
        molRender.List_Region_Beam.Add(region)
        For Each edge In topEdges
            molRender.List_Segment_Top.Add(New cSTR_RCB_Segment With {.StartPoint = edge.Get_P1(), .EndPoint = edge.Get_P2(), .region_id = _model.List_Beam(0).id})
        Next
        For Each edge In bottomEdges
            molRender.List_Segment_Bottom.Add(New cSTR_RCB_Segment With {.StartPoint = edge.Get_P1(), .EndPoint = edge.Get_P2(), .region_id = _model.List_Beam(0).id})
        Next
        For supportIndex As Integer = 0 To 1
            Dim left As Decimal = -_input.C1 / 2D
            Dim right As Decimal = _input.C1 / 2D
            If supportIndex = 1 Then
                right = _input.L - _input.C1 / 2D
                left = right - _input.C2
            End If
            Dim edges = _supportEdges.Where(Function(edge) Math.Min(edge.X1, edge.X2) >= left - 0.001D AndAlso Math.Max(edge.X1, edge.X2) <= right + 0.001D).ToList()
            Dim low As Decimal = edges.Min(Function(edge) Math.Min(edge.Y1, edge.Y2))
            Dim high As Decimal = edges.Max(Function(edge) Math.Max(edge.Y1, edge.Y2))
            molRender.List_Region_Support.Add(New List(Of cSTR_Point) From {New cSTR_Point(left, low), New cSTR_Point(right, low), New cSTR_Point(right, high), New cSTR_Point(left, high), New cSTR_Point(left, low)})
        Next
        Dim plan As New cSTR_RCB_RebarMarkPlan With {.SimpleBeamTypeId = _typeId, .SimpleBeamTitlePoint = _titlePoint, .SimpleBeamSchedule = _schedule}
        _model.RenderMarks = plan
        For Each bar As cSTR_Beam_Bar_Info In _model.Design
            Dim isTop As Boolean = bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP
            Dim rendered As New cSTR_Beam_Bar_Rendered_Info With {.id = bar.id, .bar_id = bar.id, .Info = kcs_common.clsFunc_JSON.JSON_Make_Copy(bar.Info)}
            Dim marks = _barEdges.Keys.Where(Function(mark) Render_Ex_Is_Top_Mark(mark) = isTop).OrderBy(Function(mark) Integer.Parse(mark, CultureInfo.InvariantCulture)).ToList()
            For Each mark In marks
                Dim points As List(Of cSTR_Point) = Render_Ex_Bar_Path(_barEdges(mark))
                Dim info As New cSTR_BAR_INFO With {.N = bar.Info.N, .Fi = bar.Info.Fi, .SH = mark}
                Dim schedule = _schedule.First(Function(record) record.label = mark)
                Dim physicalLength As Decimal = 0D
                For pointIndex As Integer = 1 To points.Count - 1
                    physicalLength += kcs_common.clsFunc_Math.Return_Khoang_Cach(points(pointIndex - 1), points(pointIndex))
                Next
                Dim piece As New cSTR_Beam_Bar_Rendered_Segment With {.id = rendered.Segment_List.Count, .Info = info, .Mark = mark, .Point_List = points, .RenderPoints = points.Select(Function(point) New cSTR_Point(point.X, point.Y)).ToList(), .Length_ORG = physicalLength, .Length_CutRebar = schedule.Get_SicmaL()}
                rendered.Segment_List.Add(piece)
                If _input.IsRoof Then Render_Ex_Publish_Caches_Ex_Link_Roof_Note(mark, rendered.bar_id, piece.id + 1)
                Render_Ex_Draw_Piece(points, info, bar.id, piece.id, isTop)
            Next
            bar.Length_ORG = rendered.Segment_List.Sum(Function(piece) piece.Length_ORG)
            bar.Length_CutRebar = rendered.Segment_List.Sum(Function(piece) piece.Length_CutRebar)
            bar.Info.SH = String.Join(",", marks)
            rendered.Info.SH = bar.Info.SH
            plan.BarMarks(bar.id) = bar.Info.SH
            molRender.List_Beam_Rebar_Rendered.Add(rendered)
        Next
        Dim stirrupSchedule = _schedule.First(Function(record) record.Type_ID = 13)
        For Each zone In _model.List_Beam(0).StirrupZones
            zone.Info.SH = stirrupSchedule.label
        Next
        plan.SimpleBeamStirrups = Render_Ex_Physical_Stirrups(bottomEdges, stirrupSchedule.SL)
        plan.SourceKey = clsRCB_RebarMarks.Get_Source_Key(_model, SYS_Config_Settings)
    End Sub

    ''' <summary>Gắn ID thanh và số mảnh 1-based của cache vào mọi nét/chữ cùng ghi chú thép dọc dầm mái.</summary>
    Private Sub Render_Ex_Publish_Caches_Ex_Link_Roof_Note(mark As String, barId As Integer, partId As Integer)
        Dim tag As String = Render_Ex_Get_Bar_Note_Tag(mark)
        Dim identity As New cSTR_DrawingObject_IndentifyData With {
            .object_type = ENUM_ElementType.Slab_Rebar_Top, .object_id = barId, .object_part_id = partId}
        For Each item In _drawing
            If String.Equals(item.xdata, tag, StringComparison.Ordinal) Then item.indentify_data = identity
        Next
    End Sub

    ''' <summary>Giữ bo góc riêng tại hai móc L của Type 01/02; các đoạn vẽ Line ở source cũ giữ góc gãy, không tự bo đỉnh mái hoặc đầu neo thẳng.</summary>
    Private Sub Render_Ex_Draw_Piece(points As List(Of cSTR_Point), info As cSTR_BAR_INFO, barId As Integer, pieceIndex As Integer, isTop As Boolean)
        If isTop AndAlso (_typeId = 1 OrElse _typeId = 2) Then
            If Math.Abs(points(0).X - points(1).X) < 0.001D Then
                Render_Ex_Draw_Piece_Ex_Chunk(points.Take(3).ToList(), info, barId, pieceIndex, True)
                If points.Count > 3 Then Render_Ex_Draw_Piece_Ex_Chunk(points.Skip(2).ToList(), info, barId, pieceIndex, False)
                Return
            End If
            If Math.Abs(points(points.Count - 1).X - points(points.Count - 2).X) < 0.001D Then
                If points.Count > 3 Then Render_Ex_Draw_Piece_Ex_Chunk(points.Take(points.Count - 2).ToList(), info, barId, pieceIndex, False)
                Render_Ex_Draw_Piece_Ex_Chunk(points.Skip(points.Count - 3).ToList(), info, barId, pieceIndex, True)
                Return
            End If
        End If
        Render_Ex_Draw_Piece_Ex_Chunk(points, info, barId, pieceIndex, False)
    End Sub

    ''' <summary>Xuất một primitive của mảnh qua hàm thép chung; các primitive cùng mảnh giữ chung ID/part để chọn đồng bộ trong Designer.</summary>
    Private Sub Render_Ex_Draw_Piece_Ex_Chunk(points As List(Of cSTR_Point), info As cSTR_BAR_INFO, barId As Integer, pieceIndex As Integer, withBending As Boolean)
        If info.Fi <= 8 Then
            ' Primitive Rebar của common tự thêm móc chữ C cho Fi ≤ 8; thép dọc mẫu cũ phải giữ đường đã tính, nên chuyển sang Polyline cùng metadata.
            Dim identity As New cSTR_DrawingObject_IndentifyData With {.object_id = barId, .object_part_id = pieceIndex + 1, .object_type = ENUM_ElementType.Slab_Rebar_Top, .order_id = barId}
            molRender.Draw_Rebar(_drawing, points, info, ENUM_DrawingObjectType.Polyline, ENUM_DrawingObjectLayer.STEEL, "RCB_BAR_" & barId.ToString(CultureInfo.InvariantCulture), identity, True, barId)
            Return
        End If
        molRender_Span.RCB_Render_Ex_Add_Rebar(points, info, barId, pieceIndex + 1)
        Dim item = DirectCast(_drawing.Last(), cSTR_DrawingStructureElement_Rebar)
        item.isWith_RoundCorner = withBending
    End Sub

    ''' <summary>Xác định nhóm trên theo số hiệu vật lý đã cố định trong từng hàm mẫu cũ.</summary>
    Private Function Render_Ex_Is_Top_Mark(mark As String) As Boolean
        If _typeId = 6 OrElse _typeId = 7 Then Return mark = "2"
        Return mark = "3" OrElse mark = "4"
    End Function

    ''' <summary>Giữ các trạm gia cường đúng hình mẫu và điền đai thường trong các khoảng còn lại; tổng số vòng dùng đúng kết quả CTK của hàm cũ, không phụ thuộc chế độ đai tượng trưng.</summary>
    Private Function Render_Ex_Physical_Stirrups(bottomEdges As List(Of cSTR_Line), quantity As Integer) As List(Of cSTR_Line)
        Dim result As New List(Of cSTR_Line)(_stirrupLines)
        If quantity < result.Count Then Throw New InvalidOperationException("Chiều dài các đoạn không đủ cho các cụm đai cố định của mẫu cũ.")
        If _runCounts.Count <> bottomEdges.Count Then Throw New InvalidOperationException("Thiếu miền phân bố đai trong công thức mẫu cũ.")
        For edgeIndex As Integer = 0 To bottomEdges.Count - 1
            Dim edge = bottomEdges(edgeIndex)
            Dim count As Integer = _runCounts(edgeIndex)
            If edgeIndex = 0 Then count -= 1
            If edgeIndex = bottomEdges.Count - 1 Then count -= 1
            If count < 0 Then Throw New InvalidOperationException("Miền đai quá ngắn so với bố trí cố định của mẫu cũ.")
            Dim angle As Decimal = edge.Get_Anfa(False)
            Dim reference As cSTR_Line
            Dim direction As Decimal = 1D
            If edgeIndex = 0 Then
                reference = _stirrupLines(0)
            ElseIf edgeIndex = bottomEdges.Count - 1 Then
                reference = _stirrupLines(1)
                direction = -1D
            Else
                reference = _stirrupLines(6)
            End If
            For index As Integer = 1 To count
                Dim distance As Decimal = direction * index * _stirrup.A
                Dim first = Render_Ex_Polar_Point(reference.X1, reference.Y1, distance, angle)
                Dim last = Render_Ex_Polar_Point(reference.X2, reference.Y2, distance, angle)
                result.Add(New cSTR_Line(first, last))
            Next
        Next
        If result.Count <> quantity Then Throw New InvalidOperationException("Số vòng đai dựng không khớp thống kê mẫu cũ.")
        Return result
    End Function

    ''' <summary>Chuyển dòng thống kê thanh thẳng sang vị trí L2 đúng quy ước CTK dùng chung.</summary>
    Private Sub Render_Ex_Schedule_Straight(shape As Integer, mark As String, diameter As Decimal, quantity As Decimal, length As Decimal)
        Render_Ex_Add_Schedule(shape, mark, diameter, quantity, 0D, length)
    End Sub

#End Region

End Class
