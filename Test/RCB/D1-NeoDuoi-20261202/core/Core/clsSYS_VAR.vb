Imports kcs_common.clsSYS_TYPE
Imports kcs_common.clsSYS_VAR
Imports Newtonsoft.Json
Imports kcs_drawingvisual.clsSYS_TYPE

''' <summary>Tập hợp model miền RCB, thiết lập và dữ liệu đầu vào/đầu ra của lõi dựng bản vẽ; không chứa trạng thái tương tác của View.</summary>
Partial Public Class clsSYS_VAR
    ''' <summary>Chiều dày lớp bê tông bảo vệ mặc định dùng khi dựng cốt thép, đơn vị mm.</summary>
    Public Const A_BV As Decimal = 30
    ''' <summary>Dấu phân cách phần thông tin dầm sở hữu, nối sau XData chi tiết; dữ liệu phiên bản 1 là JSON UTF-8 mã hóa Base64.</summary>
    Public Const BeamOwnerXDataMarker As String = "|RCB_OWNER_V1:"

    ''' <summary>Model tuyến dầm hiện hành được các trình chỉnh sửa và renderer RCB cùng sử dụng.</summary>
    Public Shared SYS_ConfigBeam As cSTR_RCB_INFO
    ''' <summary>Cấu hình RCB dùng chung hiện hành, gồm tỷ lệ, neo thép và tùy chọn thể hiện.</summary>
    Public Shared SYS_Config_Settings As New cSTR_Config_Settings

    ''' <summary>Bộ đếm định danh tạm cho các đối tượng hình học được tạo trong phiên làm việc.</summary>
    Public Shared id_object As Integer = 1

    ''' <summary>Biểu diễn toàn bộ một tuyến dầm gồm các nhịp, gối, trục, cốt thép và thuộc tính hình học dùng để chỉnh sửa và render.</summary>
    Public Class cSTR_RCB_INFO
        ''' <summary>False giữ thép dọc trong bê tông; True tách hình thép trên/dưới. Chỉ đổi trình bày, lưu riêng theo dầm.</summary>
        Public Property ShowDetachedLongitudinalBars As Boolean
        ''' <summary>Người dùng đã chọn cách thể hiện thép dọc cho dầm. Dữ liệu cũ mặc định dùng quy tắc tự tách theo tỷ lệ.</summary>
        <JsonProperty(DefaultValueHandling:=DefaultValueHandling.Ignore)>
        Public Property LongitudinalPresentationIsManual As Boolean
        ''' <summary>Tỷ lệ hình dọc riêng, Nothing dùng mặc định chung; độc lập với SectionDrawingScaleOverride. Giữ kích thước vật lý và lưu cùng model.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property DrawingScaleOverride As Nullable(Of Integer)
        ''' <summary>Tỷ lệ hàng mặt cắt riêng của dầm, độc lập hình dọc; Nothing dùng thiết lập mặt cắt chung. Lưu cùng model và dùng chung cho Main, bản chia, CAD.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property SectionDrawingScaleOverride As Nullable(Of Integer)
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property id As Integer
        ''' <summary>Cho biết tuyến dầm hiện hành là dầm móng.</summary>
        Public Property IsFoundationBeam As Boolean
        ''' <summary>Cho biết tuyến dầm hiện hành là dầm mái.</summary>
        Public Property IsRoofBeam As Boolean
        ''' <summary>Tổng số nhịp của tuyến dầm.</summary>
        Public Property SoNhip As Integer
        ''' <summary>Cao độ tầng hoặc danh sách nhãn cao độ theo ngữ cảnh model.</summary>
        Public Property Level As List(Of String)
        ''' <summary>Mức chênh cao độ tầng tích lũy, đơn vị mét; chỉ cộng vào chữ của block cao độ sau khi bố trí. Dữ liệu cũ mặc định 0.</summary>
        <JsonProperty(DefaultValueHandling:=DefaultValueHandling.Ignore)>
        Public Property LevelLabelOffset As Decimal
        ''' <summary>Danh sách tên trục tương ứng với các gối dầm.</summary>
        Public Property LabelAxit As List(Of String)
        ''' <summary>Tên trục định vị dùng chung cho các mặt cắt ngang của dầm; rỗng khi chưa đặt tên.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property SectionAxisLabel As String
        ''' <summary>Danh sách gối theo thứ tự từ trái sang phải trên tuyến dầm.</summary>
        Public Property List_Support As New List(Of cSTR_RCB_SUPPORT)
        ''' <summary>Danh sách nhịp theo thứ tự từ trái sang phải trên tuyến dầm.</summary>
        Public Property List_Beam As New List(Of cSTR_RCB_BEAM)
        ''' <summary>Thông số cốt thép mặc định của đối tượng.</summary>
        Public Property Bar_Info As New cSTR_BAR_INFO
        ''' <summary>Danh sách các nhóm thép dọc đã thiết kế cho tuyến dầm.</summary>
        Public Property Design As List(Of cSTR_Beam_Bar_Info)
        ''' <summary>Các cặp thanh nối liền tại gối khác bề rộng; lưu cùng dự án và lịch sử Undo/Redo.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property RebarJoins As List(Of cSTR_RCB_RebarJoin)
        ''' <summary>Phiên bản chuẩn hóa mốc gia cường: 1 là theo mép thông thủy và làm tròn 50 mm; chỉ chuẩn hóa nguồn tự động tường minh, không suy diễn hoặc chuyển mốc cũ thiếu StationOrigin.</summary>
        <JsonProperty(DefaultValueHandling:=DefaultValueHandling.Ignore)>
        Public Property StandardRebarStationsVersion As Integer
        ''' <summary>Lựa chọn mốc nhập và nhãn cao độ của View nhập nhanh Type4; Nothing giữ cách ghi cao độ hiện hành.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property QuickType4Levels As cSTR_RCB_Type4Levels
        ''' <summary>Lựa chọn mốc nhập và nhãn A/B của dầm xiên nhập nhanh; Nothing giữ hành vi cao độ cũ.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property QuickSlopeLevels As cSTR_RCB_QuickBeamLevels
        ''' <summary>Mốc nhập và các nhãn A/B/C của mẫu dầm hai mái; A là đỉnh, B đầu phải, C đầu trái.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property QuickRoofLevels As cSTR_RCB_QuickBeamLevels
        ''' <summary>Vị trí X tuyệt đối của cột chữ/vòng ghi chú do người dùng kéo, đơn vị mm mô hình; khóa chứa cụm và ID thanh/mảnh, tự lưu cùng dự án và Undo/Redo.</summary>
        Public Property RebarNotePositions As New Dictionary(Of String, Decimal)(StringComparer.Ordinal)
        ''' <summary>Chiều chữ/vòng của cụm ghi chú chỉnh thủ công theo cùng khóa vị trí; True là bên trái, False là bên phải, lưu cùng dự án và Undo/Redo.</summary>
        Public Property RebarNoteLeftSides As New Dictionary(Of String, Boolean)(StringComparer.Ordinal)
        ''' <summary>Khóa từng hàng ghi chú thép dọc đã xóa trong Design. Nothing giữ đủ ghi chú tự động.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property DeletedRebarNoteRows As HashSet(Of String)
        ''' <summary>Bản chụp dữ liệu đai chống phình của riêng tuyến dầm; dịch vụ cập nhật khi xác nhận/lưu, ghi chú dùng cùng bộ thu thập dữ liệu.</summary>
        Public Property MiddleStirrups As New List(Of cSTR_RCB_MiddleStirrup)()
        ''' <summary>Bản chụp các nhóm cốt treo Type 27; ghi chú mặt đứng và thống kê dùng chung số hiệu tại Schedule.label.</summary>
        Public Property HangerBars As New List(Of cSTR_RCB_HangerBar)()
        ''' <summary>Cache số hiệu tính từ hình học cuối, không ghi vào JSON dự án.</summary>
        <JsonIgnore>
        Public Property RenderMarks As cSTR_RCB_RebarMarkPlan
        ''' <summary>Ghi đè cách hiển thị đai cho dữ liệu kiểm tra; Nothing tiếp tục dùng thiết lập chung.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property SymbolicStirrupDisplayOverride As Nullable(Of Boolean)
        ''' <summary>Phương án sức chứa hoặc số lượng thanh thép của dầm.</summary>
        Public Property BarCapacity As ENUM_Beam_BarCapacity
        ''' <summary>
        ''' Lấy chiều cao tiết diện lớn nhất của tuyến dầm; trả 0 khi chưa có nhịp.
        ''' </summary>
        Function Return_Section_With_H_Max() As Decimal
            If List_Beam.Count <= 0 Then
                Return 0
            End If
            Return List_Beam.Max(Function(x) x.Section.H)
        End Function
        ''' <summary>
        ''' Cộng chiều dài các nhịp theo số nhịp hiện hành để trả tổng chiều dài tuyến dầm.
        ''' </summary>
        Function Return_Length_Total() As Decimal
            Dim xValue As Decimal = 0
            For i = 0 To SoNhip - 1
                Dim span = List_Beam(i)
                xValue += span.Length
            Next
            Return xValue
        End Function

        ''' <summary>
        ''' Tính tọa độ dọc tại gối được chỉ định bằng tổng chiều dài các nhịp đứng trước gối đó.
        ''' </summary>
        Function Return_Position_by_Point(Point As Integer) As Decimal
            Dim xValue As Decimal = 0
            For i = 0 To Point - 1
                Dim span = List_Beam(i)
                xValue += span.Length
            Next
            Return xValue
        End Function
    End Class

    ''' <summary>Bộ số hiệu tạm của một dầm, dùng chung giữa bản vẽ, mặt cắt và bộ thu thống kê.</summary>
    Public Class cSTR_RCB_RebarMarkPlan
        ''' <summary>Số mẫu RCB_NET 01–09 khi cache thuộc dầm nhập nhanh; 0 dùng quy tắc dầm thông thường.</summary>
        Public Property SimpleBeamTypeId As Integer
        ''' <summary>Điểm căn giữa tên dầm ở hàng dưới theo đúng hàm mẫu cũ; Main bổ sung tên wrapper tại đây, không lưu trùng tên vào model.</summary>
        Public Property SimpleBeamTitlePoint As cSTR_Point
        ''' <summary>Các dòng CTK của mẫu cũ, gồm dạng thanh, từng kích thước và số lượng một dầm; chỉ thuộc cache render.</summary>
        Public Property SimpleBeamSchedule As New List(Of kcs_common.KCS_CTK_FileService.cSTR_CTK_Info)()
        ''' <summary>Đường hai cạnh dọc của từng vòng đai vật lý, giữ hướng vuông góc thân xiên và cụm gia cường của mẫu cũ; dùng chung cho 3D.</summary>
        Public Property SimpleBeamStirrups As New List(Of cSTR_Line)()
        ''' <summary>Danh sách số hiệu mảnh theo ID thanh thiết kế để editor hiển thị cùng kết quả bản vẽ.</summary>
        Public Property BarMarks As New Dictionary(Of Integer, String)()
        ''' <summary>Số hiệu đai theo chỉ số nhịp và ID vùng trong model render; dùng lại khi thu thống kê trên bản sao.</summary>
        Public Property StirrupMarks As New Dictionary(Of String, String)(StringComparer.Ordinal)
        ''' <summary>Chữ ký JSON mô hình và thiết lập dùng để xác định cache còn hiệu lực.</summary>
        Public Property SourceKey As String
        ''' <summary>Cốt treo đã cấp số theo hình dạng và đường kính, không chứa tham chiếu model nguồn.</summary>
        Public Property HangerBars As New List(Of cSTR_RCB_HangerBar)()
        ''' <summary>Đai chống phình đã cấp số sau thép hông.</summary>
        Public Property MiddleStirrups As New List(Of cSTR_RCB_MiddleStirrup)()
        ''' <summary>Khoảng dọc dầm và số hiệu của các thanh hông thực tế.</summary>
        Public Property MiddleBars As New List(Of cSTR_RCB_MarkedMiddleBar)()
        ''' <summary>Số con kê theo bề rộng gia công, tách nhóm với các loại thép khác.</summary>
        Public Property ConkeMarks As New Dictionary(Of String, String)(StringComparer.Ordinal)
    End Class

    ''' <summary>Vùng thân ngang dùng tạm để chia hàng chống phình Type3; không thêm vào model dự án hoặc dữ liệu lưu.</summary>
    Public Class cSTR_RCB_MiddleBarZone
        ''' <summary>Hoành độ đầu vùng thân ổn định, mm theo hệ dầm.</summary>
        Public Property StartX As Decimal
        ''' <summary>Hoành độ cuối vùng thân ổn định, mm theo hệ dầm.</summary>
        Public Property EndX As Decimal
        ''' <summary>Cao độ biên dưới thực của vùng thân, mm.</summary>
        Public Property BottomY As Decimal
        ''' <summary>Cao độ biên trên thực của vùng thân, mm.</summary>
        Public Property TopY As Decimal
        ''' <summary>Giới hạn chạy về trái trong vùng chuyển tiếp; MinValue cho phép tới biên ABV của nhịp.</summary>
        Public Property ClipStartX As Decimal
        ''' <summary>Giới hạn chạy về phải trong vùng chuyển tiếp; MaxValue cho phép tới biên ABV của nhịp.</summary>
        Public Property ClipEndX As Decimal
    End Class

    ''' <summary>Liên kết số hiệu thép hông với khoảng vật lý để ghi đúng số tại mặt cắt.</summary>
    Public Class cSTR_RCB_MarkedMiddleBar
        ''' <summary>Hoành độ đầu thanh hông theo tọa độ dầm, mm.</summary>
        Public Property StartX As Decimal
        ''' <summary>Hoành độ cuối thanh hông theo tọa độ dầm, mm.</summary>
        Public Property EndX As Decimal
        ''' <summary>Số hiệu trong lượt dựng dầm hiện hành.</summary>
        Public Property Mark As String
    End Class

    ''' <summary>Một nhóm đai chống phình cùng hình dạng/kích thước trong một dầm, dùng chung số hiệu ghi chú và thống kê.</summary>
    Public Class cSTR_RCB_MiddleStirrup
        ''' <summary>Dữ liệu CTK dùng chung: label là số hiệu, Type_ID là dạng móc, Fi, L2, M và SL là số lượng trong một dầm.</summary>
        Public Property Schedule As New kcs_common.KCS_CTK_FileService.cSTR_CTK_Info()
        ''' <summary>Bước phân bố dọc dầm theo cấu hình đai chống phình.</summary>
        Public Property Spacing As Integer
        ''' <summary>Các chỉ số nhịp dùng nhóm đai này, bắt đầu từ 0.</summary>
        Public Property SpanIndices As New List(Of Integer)()
        ''' <summary>Các trạm và số hàng thực tế dùng cộng số lượng, không phải đối tượng đồ họa.</summary>
        Public Property Stations As New List(Of cSTR_RCB_MiddleStirrupStation)()
    End Class

    ''' <summary>Một nhóm cốt treo có cùng đường kính và hình dạng gia công trong một dầm.</summary>
    Public Class cSTR_RCB_HangerBar
        ''' <summary>Dữ liệu CTK Type 27: L1 neo ngang mỗi đầu, L2 cạnh xiên, L3 đoạn ngang dưới.</summary>
        Public Property Schedule As New kcs_common.KCS_CTK_FileService.cSTR_CTK_Info()
        ''' <summary>Các vị trí dầm phụ dùng nhóm này để renderer lấy đúng số hiệu.</summary>
        Public Property Locations As New List(Of cSTR_RCB_HangerBarLocation)()
    End Class

    ''' <summary>Liên kết một cốt treo thống kê với dầm phụ nguồn.</summary>
    Public Class cSTR_RCB_HangerBarLocation
        Public Property SpanIndex As Integer
        Public Property SubPointId As Integer
    End Class

    ''' <summary>Vị trí phân bố đai chống phình trong một nhịp; số lượng tại trạm bằng số hàng thép hông.</summary>
    Public Class cSTR_RCB_MiddleStirrupStation
        ''' <summary>Chỉ số nhịp sở hữu, bắt đầu từ 0.</summary>
        Public Property SpanIndex As Integer
        ''' <summary>Khoảng cách dọc từ trục đầu nhịp đến trạm đai.</summary>
        Public Property Distance As Decimal
        ''' <summary>Số đai tại trạm theo chiều cao bê tông thực tế.</summary>
        Public Property RowCount As Integer
    End Class

    ''' <summary>Biểu diễn một nhịp dầm với chiều dài, cao độ, tiết diện, bản sàn, vùng cốt đai, đoạn nhấn và các điểm giao dầm phụ/trụ.</summary>
    Public Class cSTR_RCB_BEAM
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property id As Integer
        ''' <summary>Chiều dài hình học của đối tượng, đơn vị mm.</summary>
        Public Property Length As Decimal
        ''' <summary>Thông tin tiết diện được gán cho đối tượng.</summary>
        Public Property Section As cSTR_RCB_Section_Info
        ''' <summary>Kiểu bố trí thép riêng của nhịp; khi thiếu, mặt cắt dùng kiểu bố trí chung của tuyến.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property BarCapacity As Nullable(Of ENUM_Beam_BarCapacity)
        ''' <summary>Cao độ tương đối của mặt trên đầu trái dầm thường, đơn vị mm; khi dựng dầm móng dùng đáy cốt 0.</summary>
        Public Property StartLevel As Decimal
        ''' <summary>Cao độ tương đối của mặt trên đầu phải dầm thường, đơn vị mm; khi dựng dầm móng dùng đáy cốt 0.</summary>
        Public Property EndLevel As Decimal
        ''' <summary>Danh sách các vùng phân bố cốt đai trong nhịp.</summary>
        Public Property StirrupZones As New List(Of cSTR_RCB_Stirrup_Zone)
        ''' <summary>Thiết lập sinh và thể hiện cốt đai của nhịp.</summary>
        Public Property StirrupSettings As cSTR_RCB_StirrupSettings
        ''' <summary>Danh sách vị trí lấy mặt cắt trên nhịp.</summary>
        Public Property SectionStations As New List(Of cSTR_RCB_Section_Station)
        ''' <summary>Danh sách dầm phụ và trụ giao với nhịp chính.</summary>
        Public Property SubPoints As New List(Of cSTR_RCB_SubPoint)
        ''' <summary>Thông tin bản sàn ở hai phía của nhịp.</summary>
        Public Property Slab As New cSTR_RCB_SlabSerialInfo()
        ''' <summary>Biến lưu kiểu hình học nhấn của nhịp trước khi property công khai cập nhật profile.</summary>
        Private _TypeBeam As ENUM_TYPE_NHANTHEP
        ''' <summary>Danh sách đoạn thay đổi biên trên hoặc dưới của nhịp.</summary>
        Public Property List_Profile As New List(Of cSTR_RCB_Profile)
        ''' <summary>Hình học đỉnh của mẫu hai mái, chỉ có hiệu lực khi Type_Beam = Roof; không tạo gối hoặc nhịp ở đỉnh.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property RoofProfile As cSTR_RCB_RoofProfile
        ''' <summary>Cho biết nhịp đang được chọn trong giao diện chỉnh sửa.</summary>
        Public Property Selected_Object As Boolean
        ''' <summary>Kiểu hình học nhấn của nhịp; khi thay đổi sẽ tạo lại danh sách profile.</summary>
        Public Property Type_Beam As ENUM_TYPE_NHANTHEP
            Get
                Return _TypeBeam
            End Get
            Set(value As ENUM_TYPE_NHANTHEP)
                Set_Beam_Type(value)
            End Set
        End Property
        ''' <summary>Giữ profile phức tạp hoặc cấu tạo mảnh từ tệp cũ; ô theo mẫu không ghi đè, người dùng chủ động đổi loại để khởi tạo lại.</summary>
        <JsonProperty("HasCustomProfilePoints")>
        Public Property HasRetainedProfiles As Boolean

        ''' <summary>Đổi loại và khởi tạo profile khi khác loại hiện tại; các mốc Type3 tính theo chiều dài nhịp Length và làm tròn 100 mm như mẫu cũ.</summary>
        Public Sub Set_Beam_Type(value As ENUM_TYPE_NHANTHEP, Optional profileLength As Nullable(Of Decimal) = Nothing)
            If _TypeBeam = value Then Return
            _TypeBeam = value
            HasRetainedProfiles = False
            Update_Profile(profileLength)
        End Sub

        ''' <summary>
        ''' Tạo profile theo loại khi đổi hình học; Type3 đặt bậc trên tại Length/3, đoạn xiên dưới từ 0,7*Length/3 đến Length/3, làm tròn mốc 100 mm và H1/H2 = -100 mm.
        ''' </summary>
        Private Sub Update_Profile(Optional profileLength As Nullable(Of Decimal) = Nothing)
            List_Profile.Clear()

            Select Case Type_Beam
                Case ENUM_TYPE_NHANTHEP.Roof
                    If RoofProfile Is Nothing Then
                        RoofProfile = New cSTR_RCB_RoofProfile With {.PeakDistance = Length / 2D, .Rise = 400D}
                    End If
                Case ENUM_TYPE_NHANTHEP.Default
                    List_Profile = New List(Of cSTR_RCB_Profile)

                Case ENUM_TYPE_NHANTHEP.Type1
                    Dim first As Decimal = Math.Round(Length / 3 / 100) * 100
                    Dim last As Decimal = Math.Round(2 * Length / 3 / 100) * 100
                    List_Profile.Add(New cSTR_RCB_Profile With {.id = 0, .StartPoint = first, .EndPoint = last, .Top = -50D, .IsType1Recess = True, .UseChamfer45 = False})
                Case ENUM_TYPE_NHANTHEP.Type2
                    Dim DivideLength As Decimal = Math.Round(Length / 3 / 100) * 100

                    Dim xProfile As New cSTR_RCB_Profile
                    xProfile.id = 0
                    xProfile.StartPoint = DivideLength
                    xProfile.EndPoint = DivideLength
                    xProfile.Top = -100
                    xProfile.Bottom = 0

                    List_Profile.Add(xProfile)
                Case ENUM_TYPE_NHANTHEP.Type3
                    Dim DivideLength As Decimal = Math.Round(Length / 3 / 100) * 100
                    Dim xProfile As New cSTR_RCB_Profile
                    xProfile.id = 0
                    xProfile.StartPoint = DivideLength
                    xProfile.EndPoint = DivideLength
                    xProfile.Top = -100
                    xProfile.Bottom = 0
                    List_Profile.Add(xProfile)

                    DivideLength = Math.Round(0.5 * Length / 3 / 100) * 100
                    xProfile = New cSTR_RCB_Profile
                    xProfile.id = 1
                    xProfile.StartPoint = DivideLength
                    DivideLength = Math.Round(Length / 4.5 / 100) * 100
                    xProfile.EndPoint = DivideLength
                    xProfile.Top = 0
                    xProfile.Bottom = -100
                    List_Profile.Add(xProfile)

                Case ENUM_TYPE_NHANTHEP.Type4
                    Dim DivideLength As Decimal = Math.Round(Length / 3 / 100) * 100
                    Dim xProfile As New cSTR_RCB_Profile
                    xProfile.id = 0
                    xProfile.StartPoint = DivideLength
                    DivideLength = Math.Round(1.2 * Length / 3 / 100) * 100
                    xProfile.EndPoint = DivideLength
                    xProfile.Top = -150
                    xProfile.Bottom = 0
                    List_Profile.Add(xProfile)

                    DivideLength = Math.Round(Length / 3 / 100) * 100
                    xProfile = New cSTR_RCB_Profile
                    xProfile.id = 1
                    xProfile.StartPoint = DivideLength
                    DivideLength = Math.Round(1.2 * Length / 3 / 100) * 100
                    xProfile.EndPoint = DivideLength
                    xProfile.Top = 0
                    xProfile.Bottom = -150
                    List_Profile.Add(xProfile)
            End Select
        End Sub

    End Class

    Public Enum ENUM_RCB_SubPoint_Type
        Beam = 1
        Pillar = 2
    End Enum

    Public Enum ENUM_RCB_SubPoint_Reinforcement_Type
        Stirrup = 1
        HangerBar = 2
    End Enum

    Public Enum ENUM_RCB_SubPoint_Display_Mode
        Detailed = 1
        DetailCallout = 2
    End Enum

    Public Enum ENUM_RCB_SectionLabelPlacement
        ''' <summary>Hiển thị số hiệu mặt cắt ở cả phía trên và phía dưới mặt đứng dầm.</summary>
        Both = 1
        ''' <summary>Chỉ hiển thị số hiệu mặt cắt ở phía trên mặt đứng dầm.</summary>
        TopOnly = 2
        ''' <summary>Chỉ hiển thị số hiệu mặt cắt ở phía dưới mặt đứng dầm.</summary>
        BottomOnly = 3
    End Enum

    ''' <summary>Lưu một dầm phụ hoặc trụ giao với nhịp chính, kèm tiết diện, vị trí và phương án gia cường chống cắt.</summary>
    Public Class cSTR_RCB_SubPoint
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property id As Integer
        ''' <summary>Loại của đối tượng theo enum tương ứng với model đang chứa property.</summary>
        Public Property Type As ENUM_RCB_SubPoint_Type = ENUM_RCB_SubPoint_Type.Beam
        ''' <summary>Tọa độ theo phương dọc dầm, đơn vị mm.</summary>
        Public Property X As Decimal
        ''' <summary>Thông tin tiết diện được gán cho đối tượng.</summary>
        Public Property Section As New cSTR_RCB_Section_Info()
        ''' <summary>Cho biết vị trí giao có bố trí gia cường chống cắt.</summary>
        Public Property HasShearReinforcement As Boolean
        ''' <summary>Loại gia cường chống cắt: cốt đai hoặc cốt treo.</summary>
        Public Property ReinforcementType As ENUM_RCB_SubPoint_Reinforcement_Type = ENUM_RCB_SubPoint_Reinforcement_Type.Stirrup
        ''' <summary>Số lượng thanh hoặc đai gia cường ở mỗi bên vị trí giao.</summary>
        Public Property BarCount As Integer = 5
        ''' <summary>Đường kính danh nghĩa của thép gia cường, đơn vị mm.</summary>
        Public Property BarFi As Integer = 16
        ''' <summary>Cách thể hiện vị trí giao: dựng chi tiết hoặc khoanh vùng kèm ghi chú.</summary>
        Public Property DisplayMode As ENUM_RCB_SubPoint_Display_Mode = ENUM_RCB_SubPoint_Display_Mode.Detailed
    End Class

    ''' <summary>Mô tả bản sàn ở một phía dầm gồm trạng thái sử dụng, chiều dày và cao độ tương đối so với đỉnh dầm.</summary>
    Public Class cSTR_RCB_SlabInfo
        ''' <summary>Cho biết chức năng hoặc thành phần tương ứng đang được sử dụng.</summary>
        Public Property IsEnabled As Boolean = True
        ''' <summary>Chiều dày bản sàn, đơn vị mm.</summary>
        Public Property Thickness As Decimal = 120D
        ''' <summary>Cao độ tương đối của mặt trên bản sàn so với đỉnh dầm, đơn vị mm.</summary>
        Public Property OffsetFromBeamTop As Decimal
    End Class

    ''' <summary>Ghép thông tin bản sàn bên trái và bên phải của một nhịp dầm.</summary>
    Public Class cSTR_RCB_SlabSerialInfo
        ''' <summary>Thông tin bản sàn ở phía trái tiết diện dầm.</summary>
        Public Property Left As New cSTR_RCB_SlabInfo()
        ''' <summary>Thông tin bản sàn ở phía phải tiết diện dầm.</summary>
        Public Property Right As New cSTR_RCB_SlabInfo()
    End Class

    ''' <summary>Mô tả một đoạn thay đổi biên trên hoặc dưới của nhịp theo tọa độ cục bộ dọc dầm.</summary>
    Public Class cSTR_RCB_Profile
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property id As Integer
        ''' <summary>Mốc định vị của điểm nhấn tính từ mép bê tông trái; chỉ lưu tham chiếu nhập liệu, không làm dịch biên.</summary>
        Public Property ReferencePoint As Decimal
        ''' <summary>Vùng nhấn hoàn trả Type1 dùng thép liên tục 1:6; giữ khóa JSON IsLocalRecess để đọc hình học tùy chỉnh cũ. False là các profile chuyển tiếp khác.</summary>
        <JsonProperty("IsLocalRecess")>
        Public Property IsType1Recess As Boolean
        ''' <summary>True dùng vát bê tông 45°, False dùng bậc 90°; dữ liệu vùng tùy chỉnh cũ thiếu trường này giữ 45°, Type1 mới khởi tạo 90°.</summary>
        Public Property UseChamfer45 As Boolean = True
        ''' <summary>Điểm hoặc khoảng cách bắt đầu của đối tượng theo hệ tọa độ đang dùng.</summary>
        Public Property StartPoint As Decimal
        ''' <summary>Với vùng Type1: mốc kết thúc chưa cộng hai vát nếu UseChamfer45=True; chiều dài thực vùng bằng EndPoint-StartPoint cộng hai vát. Các loại khác giữ nghĩa profile cũ.</summary>
        Public Property EndPoint As Decimal
        ''' <summary>Độ dịch biên trên của profile so với tiết diện chuẩn, đơn vị mm.</summary>
        Public Property Top As Decimal
        ''' <summary>Độ dịch biên dưới của profile so với tiết diện chuẩn, đơn vị mm.</summary>
        Public Property Bottom As Decimal
    End Class

    ''' <summary>Mô tả một gối dầm, loại gối và tiết diện vật lý được dùng để dựng hình và tính neo thép.</summary>
    Public Class cSTR_RCB_SUPPORT
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property id As Integer
        ''' <summary>Loại của đối tượng theo enum tương ứng với model đang chứa property.</summary>
        Public Property type As ENUM_BeamSupportType
        ''' <summary>Thông tin tiết diện được gán cho đối tượng.</summary>
        Public Property section As cSTR_RCB_Section_Info
        ''' <summary>Quyết định của người dùng khi gối giữa quá rộng so với chiều dài neo: Nothing là chưa hỏi (không tách), True là tách thép và neo hai bên, False là giữ thép liền. Xóa về Nothing khi đổi loại gối hoặc B gối.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property SplitWideSupport As Boolean?
    End Class

    ''' <summary>Lưu kích thước tiết diện chữ nhật và độ lệch tim theo hai phương, đơn vị milimét.</summary>
    Public Class cSTR_RCB_Section_Info
        ''' <summary>Bề rộng tiết diện, đơn vị mm.</summary>
        Public Property B As Decimal
        ''' <summary>Chiều cao tiết diện, đơn vị mm.</summary>
        Public Property H As Decimal
        ''' <summary>Độ lệch tim tiết diện theo phương X, đơn vị mm.</summary>
        Public Property Dx As Decimal
        ''' <summary>Độ lệch tim tiết diện theo phương Y, đơn vị mm.</summary>
        Public Property Dy As Decimal
    End Class

    ''' <summary>Mô tả một vùng bố trí cốt đai theo khoảng cách cục bộ trong nhịp, thông số thép, số nhánh và loại đai.</summary>
    Public Class cSTR_RCB_Stirrup_Zone
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property id As Integer
        ''' <summary>Khoảng cách từ đầu nhịp đến đầu vùng cốt đai, đơn vị mm.</summary>
        Public Property StartDistance As Decimal
        ''' <summary>Khoảng cách từ đầu nhịp đến cuối vùng cốt đai, đơn vị mm.</summary>
        Public Property EndDistance As Decimal
        ''' <summary>Thông số số lượng, đường kính và bước thép của đối tượng.</summary>
        Public Property Info As New cSTR_BAR_INFO
        ''' <summary>Số nhánh của cốt đai.</summary>
        Public Property LegCount As Integer = 2
        ''' <summary>Loại của đối tượng theo enum tương ứng với model đang chứa property.</summary>
        Public Property Type As ENUM_RCB_Stirrup_Type = ENUM_RCB_Stirrup_Type.Closed
        ''' <summary>Cho biết đây là vùng cốt đai bổ sung.</summary>
        Public Property IsAdditional As Boolean
    End Class

    ''' <summary>Trạm đai dựng tạm từ vùng đã chấp nhận và biên bê tông thực; không lưu vào model dự án hoặc thay đổi vùng nguồn.</summary>
    Public Class cSTR_RCB_StirrupStation
        ''' <summary>Chỉ số nhịp chứa trạm đai, bắt đầu từ 0.</summary>
        Public Property SpanIndex As Integer
        ''' <summary>Vùng đai nguồn cung cấp dạng, số hiệu, đường kính và bước; renderer chỉ đọc tham chiếu này.</summary>
        Public Property Zone As cSTR_RCB_Stirrup_Zone
        ''' <summary>Hoành độ toàn tuyến của trạm đai, đơn vị mm.</summary>
        Public Property X As Decimal
        ''' <summary>Cao độ biên bê tông dưới tại trạm, chưa trừ lớp bảo vệ, đơn vị mm.</summary>
        Public Property BottomY As Decimal
        ''' <summary>Cao độ biên bê tông trên tại trạm, chưa trừ lớp bảo vệ, đơn vị mm.</summary>
        Public Property TopY As Decimal
    End Class

    ''' <summary>Lưu vị trí yêu cầu lấy mặt cắt trên một nhịp cùng nhãn và mốc tham chiếu của khoảng cách.</summary>
    Public Class cSTR_RCB_Section_Station
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property id As Integer
        ''' <summary>Nhãn hiển thị của đối tượng trên giao diện hoặc bản vẽ.</summary>
        Public Property Label As String = ""
        ''' <summary>Khoảng cách cục bộ tính từ mốc tham chiếu, đơn vị mm.</summary>
        Public Property Distance As Decimal
        ''' <summary>Mốc đầu hoặc cuối nhịp dùng để đo khoảng cách vị trí mặt cắt.</summary>
        Public Property Reference As ENUM_RCB_Station_Reference = ENUM_RCB_Station_Reference.FromStart
        ''' <summary>Cho biết đối tượng được phép hiển thị trên bản vẽ.</summary>
        Public Property IsVisible As Boolean = True
    End Class

    ''' <summary>Biểu diễn vị trí mặt cắt đã quy đổi sang tọa độ toàn cục để renderer dựng vạch và số hiệu trên mặt đứng.</summary>
    Public Class cSTR_RCB_Section_Cut
        ''' <summary>Chỉ số nhịp chứa đối tượng, bắt đầu từ 0.</summary>
        Public Property SpanIndex As Integer
        ''' <summary>Khoảng cách cục bộ từ đầu nhịp đến mặt cắt, đơn vị mm.</summary>
        Public Property LocalDistance As Decimal
        ''' <summary>Tọa độ X của mặt cắt trên toàn tuyến dầm, đơn vị mm.</summary>
        Public Property GlobalX As Decimal
        ''' <summary>Định danh nhóm mặt cắt mà vị trí này tham chiếu.</summary>
        Public Property SectionId As Integer
        ''' <summary>Cho biết số hiệu mặt cắt được hiển thị tại vị trí này.</summary>
        Public Property IsLabelVisible As Boolean = True
    End Class

    ''' <summary>Gom các vị trí mặt cắt tương đương dùng chung một hình mặt cắt và thông tin cốt thép khi render.</summary>
    Public Class cSTR_RCB_Section_Group
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property Id As Integer
        ''' <summary>Khóa nhận diện các mặt cắt có cùng hình học và cấu tạo.</summary>
        Public Property Key As String = ""
        ''' <summary>Dữ liệu hình học và cốt thép dùng để dựng hình mặt cắt.</summary>
        Public Property DrawingInfo As cSTR_RBS_Section_Info
        ''' <summary>Cho biết mặt cắt có cốt đai chính để thể hiện.</summary>
        Public Property HasMainStirrup As Boolean
        ''' <summary>Danh sách vị trí cắt cùng dùng chung hình mặt cắt này.</summary>
        Public Property Cuts As New List(Of cSTR_RCB_Section_Cut)()
    End Class

    ''' <summary>Chứa danh sách lỗi, cảnh báo và trạng thái hợp lệ sau khi kiểm tra model RCB.</summary>
    Public Class cSTR_RCB_Validation_Result
        ''' <summary>Danh sách lỗi làm model không hợp lệ.</summary>
        Public Property Errors As New List(Of String)
        ''' <summary>Danh sách cảnh báo không ngăn việc tiếp tục xử lý model.</summary>
        Public Property Warnings As New List(Of String)

        ''' <summary>Cho biết kết quả kiểm tra không chứa lỗi.</summary>
        Public ReadOnly Property IsValid As Boolean
            Get
                Return Errors.Count = 0
            End Get
        End Property
    End Class
    ''' <summary>Mô tả một nhóm thép dọc của dầm gồm lớp, vị trí, hai đầu thanh, thông số thép và dữ liệu chiều dài.</summary>
    Public Class cSTR_Beam_Bar_Info
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property id As Integer
        ''' <summary>Thông số số lượng, đường kính và bước thép của đối tượng.</summary>
        Public Property Info As cSTR_BAR_INFO
        ''' <summary>Thông số riêng theo chỉ số mảnh vật lý sau chia; không thay tuyến thép chủ hoặc điểm đầu/cuối nguồn.</summary>
        Public Property PieceInfos As New Dictionary(Of Integer, cSTR_BAR_INFO)()
        ''' <summary>Neo nhập riêng tại các đầu sinh ra khi chia thanh.</summary>
        Public Property PieceAnchors As New Dictionary(Of Integer, cSTR_Beam_Bar_Piece_Anchors)()
        ''' <summary>Chỉ số mảnh gia cường đã bỏ riêng; thép chủ I không được có mảnh bị bỏ.</summary>
        Public Property HiddenPieces As New List(Of Integer)()
        ''' <summary>Lớp thép trên hoặc dưới của nhóm thanh.</summary>
        Public Property Layer_ID As ENUM_Beam_Bar_Layer
        ''' <summary>Vị trí cấu tạo của nhóm thanh trong lớp thép.</summary>
        Public Property Loc_ID As ENUM_Beam_Bar_Loc
        ''' <summary>Thông tin điểm đầu và kiểu neo đầu thanh.</summary>
        Public Property SNode As cSTR_Beam_Bar_Node
        ''' <summary>Thông tin điểm cuối và kiểu neo cuối thanh.</summary>
        Public Property ENode As cSTR_Beam_Bar_Node
        ''' <summary>Cho biết thanh được phép tối ưu bằng chiều dài cắt tiêu chuẩn.</summary>
        Public Property Cut_Rebar As Boolean
        ''' <summary>Chiều dài hình học ban đầu của thanh, đơn vị mm.</summary>
        Public Property Length_ORG As Decimal
        ''' <summary>Chiều dài cắt đã chọn cho thanh, đơn vị mm.</summary>
        Public Property Length_CutRebar As Decimal
        ''' <summary>
        ''' Khởi tạo thông tin thanh cùng hai nút đầu cuối độc lập để có thể nhập số lượng, đường kính và neo.
        ''' </summary>
        Sub New()
            Info = New cSTR_BAR_INFO
            SNode = New cSTR_Beam_Bar_Node
            ENode = New cSTR_Beam_Bar_Node
        End Sub

        ''' <summary>
        ''' Tính chiều dài gia cường từ chiều dài nhịp và hệ số chia nhịp cấu hình cho lớp thép trên hoặc dưới.
        ''' </summary>
        Function Return_ChieuDaiThepGiaCuong(X As Integer, xList_Region_Beam As List(Of List(Of cSTR_Point))) As Decimal
            Dim xValue As Decimal
            Dim ChieuDaiNhip As Decimal = RCB_Render_Ex_Return_ChieuDaiNhip(X, xList_Region_Beam)
            Select Case Layer_ID
                Case ENUM_Beam_Bar_Layer.TOP
                    Select Case Loc_ID
                        Case ENUM_Beam_Bar_Loc.I_BAR
                            xValue = ChieuDaiNhip / SYS_Config_Settings.MainTop
                        Case ENUM_Beam_Bar_Loc.M_BAR
                            xValue = ChieuDaiNhip / SYS_Config_Settings.MainTop
                        Case ENUM_Beam_Bar_Loc.K_BAR
                            xValue = ChieuDaiNhip / SYS_Config_Settings.MainTop_2
                        Case ENUM_Beam_Bar_Loc.K3_BAR
                            xValue = ChieuDaiNhip / SYS_Config_Settings.MainTop_3
                    End Select

                Case ENUM_Beam_Bar_Layer.BOTTOM
                    Select Case Loc_ID
                        Case ENUM_Beam_Bar_Loc.I_BAR
                            xValue = ChieuDaiNhip / SYS_Config_Settings.MainBottom
                        Case ENUM_Beam_Bar_Loc.M_BAR
                            xValue = ChieuDaiNhip / SYS_Config_Settings.MainBottom
                        Case ENUM_Beam_Bar_Loc.K_BAR
                            xValue = ChieuDaiNhip / SYS_Config_Settings.MainBottom_2
                        Case ENUM_Beam_Bar_Loc.K3_BAR
                            xValue = ChieuDaiNhip / SYS_Config_Settings.MainBottom_3
                    End Select
            End Select
            Return xValue
        End Function

    End Class

    ''' <summary>Thông số neo nhập riêng cho hai đầu sinh ra khi chia một mảnh thép.</summary>
    Public Class cSTR_Beam_Bar_Piece_Anchors
        Public Property Start As cSTR_Beam_Bar_Node
        Public Property Finish As cSTR_Beam_Bar_Node
    End Class

    ''' <summary>Mô tả đầu thanh theo gối hoặc trạm nhịp và kích thước neo nhập tay.</summary>
    Public Class cSTR_Beam_Bar_Node
        ''' <summary>Cho biết nút thép được xác định theo vị trí trong nhịp thay vì theo gối.</summary>
        Public Property IsSpanStation As Boolean
        ''' <summary>Chỉ số nhịp chứa đối tượng, bắt đầu từ 0.</summary>
        Public Property SpanIndex As Integer = -1
        ''' <summary>Khoảng cách cục bộ tính từ mốc tham chiếu, đơn vị mm.</summary>
        Public Property Distance As Decimal
        ''' <summary>Nguồn xác định trạm được lưu cùng model; dữ liệu cũ thiếu thông tin giữ Unknown và không tự dịch khi đổi thiết lập.</summary>
        Public Property StationOrigin As ENUM_RCB_StationOrigin = ENUM_RCB_StationOrigin.Unknown
        ''' <summary>Cho biết kích thước neo tại nút do người dùng nhập thủ công.</summary>
        Public Property AnchorByManual As Boolean
        ''' <summary>Giữ L1/L2 mới nhập theo kích thước thực sau offset; dữ liệu cũ dùng cách dựng đã lưu.</summary>
        Public Property PreserveManualAnchorDimensions As Boolean
        ''' <summary>Loại của đối tượng theo enum tương ứng với model đang chứa property.</summary>
        Public Property Type As ENUM_TYPE_STARTEND
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property ID As Integer
        ''' <summary>Kích thước neo hoặc móc thứ nhất do người dùng nhập, đơn vị mm.</summary>
        Public Property L1_User As Decimal
        ''' <summary>Kích thước neo hoặc móc thứ hai do người dùng nhập, đơn vị mm.</summary>
        Public Property L2_User As Decimal
        ''' <summary>Tọa độ hình học đã quy đổi của nút thép.</summary>
        Public Property xPoint As cSTR_Point
    End Class

    ''' <summary>Lưu kết quả render của một thanh thép và danh sách các đoạn vật lý đã được tách để tính chiều dài.</summary>
    Public Class cSTR_Beam_Bar_Rendered_Info
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property id As Integer
        ''' <summary>Định danh nhóm thép thiết kế nguồn của đối tượng render.</summary>
        Public Property bar_id As Integer
        ''' <summary>Thông số số lượng, đường kính và bước thép của đối tượng.</summary>
        Public Property Info As cSTR_BAR_INFO
        ''' <summary>Mã kiểu hình học render của thanh thép.</summary>
        Public Property type_id As Integer
        ''' <summary>Danh sách đoạn hình học liên tục tạo thành thanh thép render.</summary>
        Public Property Segment_List As New List(Of cSTR_Beam_Bar_Rendered_Segment)
    End Class

    ''' <summary>Lưu hình học và chiều dài của một đoạn thép vật lý sau khi neo, offset, chia cắt và tối ưu chiều dài.</summary>
    Public Class cSTR_Beam_Bar_Rendered_Segment
        ''' <summary>Định danh cặp nối sinh mảnh này; 0 là mảnh nguồn thông thường.</summary>
        Public Property JoinId As Integer
        ''' <summary>Thông số nguồn trước khi bớt các thanh đã nối; dùng giữ số lượng trên mặt cắt.</summary>
        Public Property JoinOriginalInfo As cSTR_BAR_INFO
        ''' <summary>Các thanh riêng sau nối hoặc sau khi lấy bớt thanh khỏi nhóm; Nothing dùng bố trí ngang thông thường.</summary>
        Public Property JoinPhysicalRows As List(Of cSTR_RCB_Rebar3D)
        ''' <summary>Cặp nối do renderer tự tạo khi hai đầu thanh chênh cao độ dưới 50 mm; chỉ tồn tại trong kết quả dựng, không ghi vào RebarJoins của dự án.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property AutoJoin As cSTR_RCB_RebarJoin
        ''' <summary>Thông số thực của mảnh sau áp dụng chỉnh riêng; chỉ thuộc cache render.</summary>
        Public Property Info As cSTR_BAR_INFO
        ''' <summary>Số hiệu riêng của mảnh vật lý sau chia và làm tròn, chỉ thuộc cache render.</summary>
        Public Property Mark As String = String.Empty
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property id As Integer
        ''' <summary>Danh sách điểm gãy theo thứ tự của đoạn thép.</summary>
        Public Property Point_List As New List(Of cSTR_Point)
        ''' <summary>Đường điểm cuối cùng được truyền trực tiếp sang bộ xuất thép 2D, đơn vị mm; chỉ thuộc cache render, không thay Point_List dùng bởi nghiệp vụ cũ.</summary>
        Public Property RenderPoints As New List(Of cSTR_Point)
        ''' <summary>Hình gia công thép dọc theo ABV thực, giữ cùng cờ mũi ký hiệu với RenderPoints.</summary>
        Public Property FabricationPoints As List(Of cSTR_Point)
        ''' <summary>True khi điểm đầu RenderPoints là mũi ký hiệu M tự động, không phải đoạn thép vật lý trong 3D.</summary>
        Public Property HasDisplayStartHook As Boolean
        ''' <summary>True khi điểm cuối RenderPoints là mũi ký hiệu M tự động, không phải đoạn thép vật lý trong 3D.</summary>
        Public Property HasDisplayEndHook As Boolean
        ''' <summary>Các thành phần chiều dài được ghi kích thước trên đoạn thép.</summary>
        Public Property L_List As New cSTR_List_Length
        ''' <summary>Chiều dài hình học ban đầu của thanh, đơn vị mm.</summary>
        Public Property Length_ORG As Decimal
        ''' <summary>Chiều dài cắt đã chọn cho thanh, đơn vị mm.</summary>
        Public Property Length_CutRebar As Decimal
        ''' <summary>Cho biết chiều dài thanh đã được thay bằng một chiều dài cắt tiêu chuẩn.</summary>
        Public Property IsLengthOptimized As Boolean
        ''' <summary>
        ''' Giữ nguyên điểm cuối đã bị giới hạn bởi biên dầm hoặc lớp thép đối diện, không cho bước làm tròn kéo dài điểm này.
        ''' </summary>
        Public Property IsLastEndpointLimited As Boolean
        ''' <summary>Giữ mốc hai mép gối đã chọn làm hai đầu mảnh M trong lượt render.</summary>
        Public Property KeepSelectedSupportEnds As Boolean
        ''' <summary>Giữ chiều dài hình học khi một đầu M tại mép gối đã được dựng đủ neo tự động.</summary>
        Friend Property HasSelectedSupportAnchorage As Boolean
        ''' <summary>Chiều dài neo đầu từ breakpoint đã thống nhất với các thanh cùng nhóm, đơn vị mm; 0 khi không thuộc nhóm cần giữ thẳng hàng.</summary>
        Public Property AlignedStartAnchorage As Decimal
        ''' <summary>Chiều dài neo cuối từ breakpoint đã thống nhất với các thanh cùng nhóm, đơn vị mm; 0 khi không thuộc nhóm cần giữ thẳng hàng.</summary>
        Public Property AlignedEndAnchorage As Decimal
        ''' <summary>True khi nhóm neo đầu đã phải chọn tuyến dự phòng qua góc biên để đủ neo và căn hàng; chỉ là cache của lượt render.</summary>
        Public Property UseStartBoundaryAnchorage As Boolean
        ''' <summary>True khi nhóm neo cuối đã phải chọn tuyến dự phòng qua góc biên để đủ neo và căn hàng; chỉ là cache của lượt render.</summary>
        Public Property UseEndBoundaryAnchorage As Boolean
        ''' <summary>Chỉ số gối đổ bê tông tại đầu mảnh; -1 khi không có. Chỉ dùng trong cache render.</summary>
        Public Property ConcreteStartSupportIndex As Integer = -1
        ''' <summary>Chỉ số gối đổ bê tông tại cuối mảnh; -1 khi không có. Chỉ dùng trong cache render.</summary>
        Public Property ConcreteEndSupportIndex As Integer = -1
        Public Property StartCutFaceX As Decimal?
        Public Property EndCutFaceX As Decimal?
        ''' <summary>Chỉ số gối sinh đầu cắt. Điểm cắt do profile không có chỉ số gối.</summary>
        Public Property StartCutSupportIndex As Integer?
        Public Property EndCutSupportIndex As Integer?
        Friend Property HasManualPieceStart As Boolean
        Friend Property HasManualPieceEnd As Boolean
        Friend Property StartType2Drop As cSTR_RCB_Segment
        Friend Property EndType2Drop As cSTR_RCB_Segment
        ''' <summary>Phần L1 chuyển sang L2 ở đầu mảnh trong lượt dựng, đơn vị mm.</summary>
        <JsonProperty(DefaultValueHandling:=DefaultValueHandling.Ignore)>
        Public Property StartAnchorTransfer As Decimal
        ''' <summary>Phần L1 chuyển sang L2 ở cuối mảnh trong lượt dựng, đơn vị mm.</summary>
        <JsonProperty(DefaultValueHandling:=DefaultValueHandling.Ignore)>
        Public Property EndAnchorTransfer As Decimal
    End Class

    ''' <summary>Lưu ứng viên neo sau offset để thống nhất mặt phẳng đầu neo trước khi làm tròn; chỉ dùng trong một lượt render, không thuộc model dự án.</summary>
    Public Class cSTR_RCB_ProfileAnchorAlignment
        ''' <summary>Thanh nguồn dùng để phân nhóm theo đường kính và nhận diện lỗi.</summary>
        Public Property Bar As cSTR_Beam_Bar_Info
        ''' <summary>Mảnh thép nhận kết quả chiều dài neo đã căn hàng.</summary>
        Public Property Piece As cSTR_Beam_Bar_Rendered_Segment
        ''' <summary>Cặp mũi/thân móc M nguồn để thử dựng mảnh trên bản sao mà không tính móc hiển thị vào chiều dài.</summary>
        Public Property OriginalHooks As List(Of cSTR_Point)
        ''' <summary>True nếu đây là mảnh vật lý đầu tiên, cần tôn trọng đầu thanh nhập tay.</summary>
        Public Property IsFirstPiece As Boolean
        ''' <summary>True nếu đây là mảnh vật lý cuối cùng, cần tôn trọng cuối thanh nhập tay.</summary>
        Public Property IsLastPiece As Boolean
        ''' <summary>Đoạn profile xác định breakpoint của nhóm neo.</summary>
        Public Property Profile As cSTR_RCB_Segment
        ''' <summary>Điểm thân nguồn trước khi offset lớp bảo vệ.</summary>
        Public Property SourcePoint As cSTR_Point
        ''' <summary>Điểm cuối thân đã offset trước khi nối vào neo.</summary>
        Public Property BodyPoint As cSTR_Point
        ''' <summary>Điểm thân kề đầu neo dùng xác định hướng đi ra khỏi thân.</summary>
        Public Property AdjacentPoint As cSTR_Point
        ''' <summary>Lớp bảo vệ tương ứng I/M, K hoặc K3, đơn vị mm.</summary>
        Public Property Cover As Decimal
        ''' <summary>True khi xử lý thép trên.</summary>
        Public Property IsTop As Boolean
        ''' <summary>True khi neo nằm ở đầu mảnh; False khi nằm ở cuối mảnh.</summary>
        Public Property IsStart As Boolean
        ''' <summary>Neo tối thiểu tính từ breakpoint theo đường kính và hệ số, đơn vị mm.</summary>
        Public Property RequiredLength As Decimal
        ''' <summary>Điểm nối thân và đường neo tối thiểu để xác định hướng và mặt phẳng căn hàng.</summary>
        Public Property AnchorPoints As List(Of cSTR_Point)
        ''' <summary>Chiều dài neo đủ yêu cầu và đạt mặt phẳng chung, chỉ ghi vào mảnh sau khi cả nhóm hợp lệ.</summary>
        Public Property AlignedLength As Decimal
        ''' <summary>True khi ứng viên của nhóm dùng tuyến dự phòng; False giữ ưu tiên tuyến thẳng. Khôi phục cùng chiều dài khi thử căn hàng hoặc làm tròn thất bại.</summary>
        Public Property UseBoundaryRoute As Boolean
    End Class

    ''' <summary>Liên kết một điểm trên đường thép với đoạn biên dầm làm nguồn khi nội suy hình học.</summary>
    Public Class cSTR_Beam_Bar_Point
        ''' <summary>Tọa độ điểm trên đường hình học thanh thép.</summary>
        Public Property Point As cSTR_Point
        ''' <summary>Đoạn RCB chứa điểm hoặc đối tượng đang xét.</summary>
        Public Property Segment As cSTR_RCB_Segment
    End Class

    ''' <summary>Lưu các thành phần chiều dài móc, đoạn thẳng và phần giữa để tính tổng chiều dài thanh thép.</summary>
    Public Class cSTR_List_Length
        ''' <summary>Thành phần chiều dài thứ nhất, đơn vị mm.</summary>
        Public Property L1 As Decimal
        ''' <summary>Thành phần chiều dài thứ hai, đơn vị mm.</summary>
        Public Property L2 As Decimal
        ''' <summary>Thành phần chiều dài thứ ba, đơn vị mm.</summary>
        Public Property L3 As Decimal
        ''' <summary>Chiều dài móc hoặc đoạn giữa tùy cấu tạo thanh, đơn vị mm.</summary>
        Public Property M As Decimal

        ''' <summary>
        ''' Gán chiều dài móc M bằng mười lần đường kính thanh được truyền vào.
        ''' </summary>
        Sub Set_from_M(Fi As Decimal)
            M = 10 * Fi
        End Sub

        ''' <summary>
        ''' Cộng các đoạn L1, L2, L3 và móc M để trả tổng chiều dài của thanh.
        ''' </summary>
        Function Get_SUM() As Decimal
            Return L1 + L2 + L3 + M
        End Function
    End Class

    ''' <summary>Biểu diễn một đoạn biên dầm có thứ tự, vùng sở hữu và đoạn nhấn tùy chọn.</summary>
    Public Class cSTR_RCB_Segment
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property id As Integer
        ''' <summary>Định danh vùng hình học chứa đoạn.</summary>
        Public Property region_id As Integer
        ''' <summary>Điểm hoặc khoảng cách bắt đầu của đối tượng theo hệ tọa độ đang dùng.</summary>
        Public Property StartPoint As cSTR_Point
        ''' <summary>Điểm hoặc khoảng cách kết thúc của đối tượng theo hệ tọa độ đang dùng.</summary>
        Public Property EndPoint As cSTR_Point
        ''' <summary>Profile thay đổi tiết diện gắn với đoạn hình học.</summary>
        Public Property Profile As cSTR_RCB_Profile
        ''' <summary>Chiều dài hình học của đối tượng, đơn vị mm.</summary>
        Public ReadOnly Property Length As Decimal
            Get
                Return Return_Khoang_Cach(StartPoint, EndPoint)
            End Get
        End Property
        ''' <summary>Cho biết đoạn này được sinh từ một profile thay đổi tiết diện.</summary>
        Public ReadOnly Property IsProfileSegment As Boolean
            Get
                Return Profile IsNot Nothing
            End Get
        End Property

        ''' <summary>
        ''' Tạo đoạn hình học rỗng để các điểm và vùng dầm được gán sau khi khởi tạo.
        ''' </summary>
        Public Sub New()
        End Sub

        ''' <summary>
        ''' Tạo đoạn hình học với hai đầu, vùng dầm và đoạn nhấn tùy chọn; cấp mã đối tượng từ bộ đếm dựng hình chung.
        ''' </summary>
        Public Sub New(StartPoint As cSTR_Point, EndPoint As cSTR_Point, id_region As Integer, Optional Profile As cSTR_RCB_Profile = Nothing)
            Me.id = RCB_Render_Ex_Get_Next_Object_ID()
            Me.region_id = id_region
            Me.StartPoint = StartPoint
            Me.EndPoint = EndPoint
            Me.Profile = Profile
        End Sub
    End Class

    ''' <summary>Thiết lập RCB do ứng dụng truyền vào lõi, gồm neo, cắt thép, tỷ lệ, chiều dài gia cường, chống phình, con kê và hiển thị; không tự đọc hoặc ghi cấu hình máy.</summary>
    Public Class cSTR_Config_Settings
        ''' <summary>Thiết lập chia bản vẽ trên DrawingVisual, lưu cùng cấu hình RCB.</summary>
        Public Property SplitDrawing As clsRCB_SplitData.SplitSettings = clsRCB_SplitData.SplitSettings.Create_Drawing_Space_Default()
        ''' <summary>Cấu hình các chiều dài cắt tiêu chuẩn dùng để tối ưu thanh thép.</summary>
        Public Property RebarLength As New cSTR_RCB_RebarLengthSettings()
        ''' <summary>Cấu hình quy tắc và hệ số tính chiều dài neo.</summary>
        Public Property Anchor As New cSTR_RCB_AnchorSettings()
        ''' <summary>Nhóm tùy chọn thể hiện chung của bản vẽ RCB.</summary>
        Public Property Misc As New cSTR_RCB_MiscSettings()
        ''' <summary>Cho biết hình xem trước mặt cắt được hiển thị trong trình chỉnh sửa.</summary>
        Public Property ShowSectionPreview As Boolean = True
        ''' <summary>Mẫu số tỷ lệ mặt đứng mặc định; dầm có DrawingScaleOverride dùng giá trị riêng, mặt cắt ngang dùng SectionDrawScale.</summary>
        Public Property DrawScale As Integer
        ''' <summary>Tỷ lệ mặt cắt ngang độc lập; 0 ở dữ liệu cũ tiếp nhận tỷ lệ DrawScale khi chuẩn hóa.</summary>
        Public Property SectionDrawScale As Integer
        ''' <summary>Tự tách thép dọc khi tạo dầm có mẫu số tỷ lệ mặt đứng đạt ngưỡng hoặc khi dầm vừa tăng từ dưới ngưỡng lên đến ngưỡng trở lên. Giữ khóa JSON để đọc trạng thái đã lưu.</summary>
        <JsonProperty("DetachLongitudinalBarsAtScale50")>
        Public Property UseDetachedLongitudinalBarsDefault As Boolean = True
        ''' <summary>Mẫu số mặc định khi chưa có thiết lập tỷ lệ tách thép hoặc khi giá trị lưu không hợp lệ.</summary>
        Private Const DefaultDetachedLongitudinalBarsScale As Integer = 50
        ''' <summary>Mẫu số tỷ lệ mặt đứng nhỏ nhất kích hoạt mặc định tách thép.</summary>
        Public Property DetachedLongitudinalBarsScale As Integer = DefaultDetachedLongitudinalBarsScale
        ''' <summary>Cho biết renderer sử dụng chế độ thể hiện chi tiết.</summary>
        Public Property Detail As Boolean
        ''' <summary>Cho biết tỷ lệ bản vẽ được thêm vào nội dung ghi chú.</summary>
        Public Property Add_DrawScale As Boolean
        ''' <summary>Chiều dài neo mặc định vào cột, đơn vị mm.</summary>
        Public Property Lneo_Column As Decimal
        ''' <summary>Hệ số chia chiều dài nhịp để xác định thép lớp trên vị trí chính.</summary>
        Public Property MainTop As Integer
        ''' <summary>Hệ số chia chiều dài nhịp cho nhóm thép tăng cường trên thứ hai.</summary>
        Public Property MainTop_2 As Integer
        ''' <summary>Hệ số chia chiều dài nhịp cho nhóm thép tăng cường trên thứ ba.</summary>
        Public Property MainTop_3 As Integer
        ''' <summary>Hệ số chia chiều dài nhịp để xác định thép lớp dưới vị trí chính.</summary>
        Public Property MainBottom As Integer
        ''' <summary>Hệ số chia chiều dài nhịp cho nhóm thép tăng cường dưới thứ hai.</summary>
        Public Property MainBottom_2 As Integer
        ''' <summary>Hệ số chia chiều dài nhịp cho nhóm thép tăng cường dưới thứ ba.</summary>
        Public Property MainBottom_3 As Integer
        ''' <summary>Loại của đối tượng theo enum tương ứng với model đang chứa property.</summary>
        Public Property Type As ENUM_CHIEUDAINEO
        ''' <summary>Đường kính thép hông cấu tạo mặc định, đơn vị mm.</summary>
        Public Property Typical_Mid_Fi As Integer
        ''' <summary>Thông số đai giữ thép hông cấu tạo.</summary>
        Public Property Typical_Mid_Stirrup As cSTR_BAR_INFO
        ''' <summary>Quy tắc kéo liên tục hoặc ngắt thép hông tại cột.</summary>
        Public Property Typical_Mid_Mode As ENUM_MidBarMode
        ''' <summary>Chiều cao dầm tối thiểu bắt đầu bố trí thép hông, đơn vị mm.</summary>
        Public Property Typical_Mid_Hd As Integer
        ''' <summary>Khoảng cách đứng mục tiêu giữa các hàng thép hông, đơn vị mm.</summary>
        Public Property Typical_Mid_A As Integer
        ''' <summary>Chiều dài thép hông ăn vào cột, đơn vị mm; cho phép 0, mặc định 100 khi cấu hình chưa có trường này.</summary>
        Public Property Typical_Mid_Len As Integer = 100

        ''' <summary>Loại cấu tạo thép treo dùng cốt thép dọc hoặc đai móc.</summary>
        Public Property Typical_Hungbar_Rebar As ENUM_Typical_Hungbar_Rebar
        ''' <summary>Thông số thép treo khi dùng thanh cốt thép.</summary>
        Public Property Typical_Hungbar_Info_Cotthep As cSTR_BAR_INFO
        ''' <summary>Thông số thép treo khi dùng đai móc.</summary>
        Public Property Typical_Hungbar_Info_Daimoc As cSTR_BAR_INFO

        ''' <summary>
        ''' Khôi phục các giá trị mặc định cho tỷ lệ, chiều dài gia cường, neo, thép hông, con kê và thiết lập cắt thép.
        ''' </summary>
        Sub Set_Default()
            RebarLength = New cSTR_RCB_RebarLengthSettings()
            Anchor = New cSTR_RCB_AnchorSettings()
            Anchor.Set_Default()
            Misc = New cSTR_RCB_MiscSettings()
            ShowSectionPreview = True
            DrawScale = 25
            SectionDrawScale = 25
            UseDetachedLongitudinalBarsDefault = True
            DetachedLongitudinalBarsScale = DefaultDetachedLongitudinalBarsScale
            Detail = False
            Add_DrawScale = False
            Lneo_Column = 30
            MainTop = 3
            MainTop_2 = 4
            MainTop_3 = 5
            MainBottom = 8
            MainBottom_2 = 8
            MainBottom_3 = 8
            Type = ENUM_CHIEUDAINEO.BeamHeight

            Typical_Mid_Fi = 14
            Typical_Mid_Hd = 700
            Typical_Mid_Mode = ENUM_MidBarMode.KeoDaiQuaCot
            Typical_Mid_Stirrup = New cSTR_BAR_INFO()
            Typical_Mid_Stirrup.N = 0
            Typical_Mid_Stirrup.A = 600
            Typical_Mid_Stirrup.Fi = 8
            Typical_Mid_Len = 100
            Typical_Mid_A = 400

            Typical_Hungbar_Rebar = ENUM_Typical_Hungbar_Rebar.Cotthep
            Typical_Hungbar_Info_Cotthep = New cSTR_BAR_INFO()
            Typical_Hungbar_Info_Cotthep.A = 2000
            Typical_Hungbar_Info_Cotthep.Fi = 25

            Typical_Hungbar_Info_Daimoc = New cSTR_BAR_INFO()
            Typical_Hungbar_Info_Daimoc.A = 200
            Typical_Hungbar_Info_Daimoc.Fi = 8
        End Sub

        ''' <summary>
        ''' Bổ sung cấu hình còn thiếu và chuẩn hóa neo, chiều dài gia cường, thép chống phình cùng con kê.
        ''' </summary>
        Public Sub Normalize()
            If SectionDrawScale <= 0 Then SectionDrawScale = DrawScale
            If DetachedLongitudinalBarsScale <= 0 Then DetachedLongitudinalBarsScale = DefaultDetachedLongitudinalBarsScale
            If SplitDrawing Is Nothing Then SplitDrawing = clsRCB_SplitData.SplitSettings.Create_Drawing_Space_Default()
            SplitDrawing.Scale = SplitDrawing.Get_Drawing_Space_Scale(DrawScale)
            If RebarLength Is Nothing Then
                RebarLength = New cSTR_RCB_RebarLengthSettings()
            End If
            If Anchor Is Nothing Then
                Anchor = New cSTR_RCB_AnchorSettings()
            End If
            Anchor.Normalize()
            If Misc Is Nothing Then
                Misc = New cSTR_RCB_MiscSettings()
            End If
            Misc.Normalize()
            If MainTop <= 0 Then
                MainTop = 3
            End If
            If MainTop_2 <= 0 Then
                MainTop_2 = 4
            End If
            If MainTop_3 <= 0 Then
                MainTop_3 = 5
            End If
            If MainBottom <= 0 Then
                MainBottom = 8
            End If
            If MainBottom_2 <= 0 Then
                MainBottom_2 = 8
            End If
            If MainBottom_3 <= 0 Then
                MainBottom_3 = 8
            End If
            If Typical_Mid_Hd <= 0 Then
                Typical_Mid_Hd = 700
            End If
            If Typical_Mid_Fi <= 0 Then
                Typical_Mid_Fi = 14
            End If
            If Typical_Mid_A <= 0 Then
                Typical_Mid_A = 400
            End If
            If Typical_Mid_Len < 0 Then
                Typical_Mid_Len = 100
            End If
            If Not System.Enum.IsDefined(GetType(ENUM_MidBarMode), Typical_Mid_Mode) Then
                Typical_Mid_Mode = ENUM_MidBarMode.KeoDaiQuaCot
            End If
            If Typical_Mid_Stirrup Is Nothing Then
                Typical_Mid_Stirrup = New cSTR_BAR_INFO()
            End If
            If Typical_Mid_Stirrup.Fi <= 0 Then
                Typical_Mid_Stirrup.Fi = 8
            End If
            If Typical_Mid_Stirrup.A <= 0 Then
                Typical_Mid_Stirrup.A = 600
            End If
            If Not System.Enum.IsDefined(GetType(ENUM_Typical_Hungbar_Rebar), Typical_Hungbar_Rebar) Then
                Typical_Hungbar_Rebar = ENUM_Typical_Hungbar_Rebar.Cotthep
            End If
            If Typical_Hungbar_Info_Cotthep Is Nothing Then
                Typical_Hungbar_Info_Cotthep = New cSTR_BAR_INFO()
            End If
            If Typical_Hungbar_Info_Cotthep.Fi <= 0 Then
                Typical_Hungbar_Info_Cotthep.Fi = 25
            End If
            If Typical_Hungbar_Info_Cotthep.A <= 0 Then
                Typical_Hungbar_Info_Cotthep.A = 2000
            End If
            If Typical_Hungbar_Info_Daimoc Is Nothing Then
                Typical_Hungbar_Info_Daimoc = New cSTR_BAR_INFO()
            End If
            If Typical_Hungbar_Info_Daimoc.Fi <= 0 Then
                Typical_Hungbar_Info_Daimoc.Fi = 8
            End If
            If Typical_Hungbar_Info_Daimoc.A <= 0 Then
                Typical_Hungbar_Info_Daimoc.A = 200
            End If
        End Sub
        ''' <summary>
        ''' Xác định số hàng thép hông theo chiều cao dầm, ngưỡng xuất hiện và khoảng cách cấu tạo đã thiết lập.
        ''' </summary>
        Function Return_Bar_Mid_Typical_Num(ByVal H As Decimal) As Integer
            If H < Typical_Mid_Hd Then
                Return 0
            End If
            Dim n As Integer
            For i = 1 To 50
                If i * Typical_Mid_A < H And (i + 1) * Typical_Mid_A >= H Then
                    n = i
                    Exit For
                End If
            Next
            Return n
        End Function
        ''' <summary>
        ''' Diễn giải quy tắc chiều dài neo theo bội đường kính hoặc chiều cao lớn nhất của tuyến dầm thành nội dung hiển thị.
        ''' </summary>
        Function Return_Content(Optional xFi As Integer = 22) As String
            Dim xValue As String = ""
            Select Case Type
                Case ENUM_CHIEUDAINEO.FixedLength

                Case ENUM_CHIEUDAINEO.DiameterMultiple
                    xValue = $"Chiều dài neo bằng {SYS_KCS_CONFIG_Detail_ChieuDaiNeo} x {xFi} = {SYS_KCS_CONFIG_Detail_ChieuDaiNeo * xFi} mm"
                Case ENUM_CHIEUDAINEO.BeamHeight
                    xValue = $"Chiều dài neo bằng chiều cao dầm = {SYS_ConfigBeam.Return_Section_With_H_Max} mm"
            End Select
            Return xValue
        End Function

        ''' <summary>
        ''' Tính chiều dài neo theo quy tắc bội đường kính hoặc chiều cao dầm trong cấu hình hiện hành.
        ''' </summary>
        Function Return_LNeo(Optional xFi As Integer = 22) As Decimal
            Dim xValue As Decimal
            Select Case Type
                Case ENUM_CHIEUDAINEO.FixedLength

                Case ENUM_CHIEUDAINEO.DiameterMultiple
                    xValue = SYS_KCS_CONFIG_Detail_ChieuDaiNeo * xFi
                Case ENUM_CHIEUDAINEO.BeamHeight
                    xValue = SYS_ConfigBeam.Return_Section_With_H_Max
            End Select
            Return xValue
        End Function
    End Class

    ''' <summary>Nhóm cấu hình hiển thị mặt đứng dầm, ghi chú cốt đai, DIM gối/chiều cao bê tông, trục và số hiệu mặt cắt.</summary>
    Public Class cSTR_RCB_MiscSettings
        ''' <summary>Chèn mặt bằng chi tiết các lớp thép đã nối tại gối vào bản vẽ; mặc định tắt với cấu hình mới và cấu hình cũ chưa có trường này.</summary>
        Public Property InsertRebarJoinDetails As Boolean = False
        ''' <summary>Hiện ghi chú I riêng của mảnh đã có trong cụm I/M trên mặt đứng.</summary>
        Public Property ShowRepeatedLongitudinalINotes As Boolean
        ''' <summary>Giữ bố trí I/M khi chuyển ghi chú K/K3 sang cột phải của mặt cắt RBS.</summary>
        Public Property UseCompactRBSSectionNotes As Boolean = True
        ''' <summary>Trường cấu hình tương thích tệp cũ; khi chuẩn hóa luôn trở về False.</summary>
        Public Property UseDarkTheme As Boolean = False
        ''' <summary>Khóa Light đại diện cho bảng màu KetcauSoft trong cấu hình đã lưu.</summary>
        Public Property PreviewColorScheme As String = "Light"
        ''' <summary>Cho biết ghi chú cốt đai bám DIM lớp 2 phía dưới dầm thay vì trên mặt đứng; không có lựa chọn bám hàng DIM phía trên dầm.</summary>
        Public Property StirrupNoteOnDimension As Boolean
        ''' <summary>Cho biết ghi chú cốt đai có kèm tổng số trạm đai của từng vùng.</summary>
        Public Property ShowStirrupQuantity As Boolean = True
        ''' <summary>Mặc định vẽ tượng trưng bằng nét đai đầu/cuối mỗi vùng; False vẽ đầy đủ. Giữ vùng đai, số lượng, DIM và ghi chú.</summary>
        Public Property ShowSymbolicStirrups As Boolean = True
        ''' <summary>Điều khiển hiển thị toàn bộ ghi chú thép dọc và thép chống phình trên mặt đứng; mặc định tắt.</summary>
        Public Property ShowMiddleBarNotes As Boolean = False
        ''' <summary>Cho biết tên cấu kiện và thống kê có hiển thị số lượng cấu kiện.</summary>
        Public Property ShowElementQuantity As Boolean = True
        ''' <summary>Cho biết tên cấu kiện có hiển thị tổng chiều dài dầm.</summary>
        Public Property ShowElementLength As Boolean = True
        ''' <summary>Cho biết tên cấu kiện có hiển thị tỷ lệ bản vẽ mặt đứng.</summary>
        Public Property ShowElementScale As Boolean
        ''' <summary>Cho biết tên mặt cắt có hiển thị tỷ lệ bản vẽ mặt cắt.</summary>
        Public Property ShowSectionScale As Boolean
        ''' <summary>Cho biết mặt đứng chỉ dựng những trục đã được gán tên.</summary>
        Public Property OnlyShowNamedAxes As Boolean = True
        ''' <summary>Cho phép vẽ trục định vị và kích thước đo tới trục ở mặt cắt ngang.</summary>
        Public Property ShowSectionAxes As Boolean = True
        ''' <summary>Giới hạn mặt cắt ngang ở trục có tên. Khi chưa lưu tùy chọn, dùng quy tắc sẵn có của mặt cắt.</summary>
        Public Property OnlyShowNamedSectionAxes As Boolean?
        ''' <summary>Cho biết chuỗi DIM từ mép gối đến tim trục và từ tim đến mép đối diện được hiển thị.</summary>
        Public Property ShowSupportDimensions As Boolean = True
        ''' <summary>Cho biết mặt đứng hiển thị DIM chiều cao bê tông thực tế tại các đoạn nhấn/vát; mặc định tắt, không trừ lớp bảo vệ.</summary>
        Public Property ShowBeamHeightDimensions As Boolean = False
        ''' <summary>Quy định phía hiển thị số hiệu mặt cắt trên mặt đứng dầm.</summary>
        Public Property SectionLabelPlacement As ENUM_RCB_SectionLabelPlacement = ENUM_RCB_SectionLabelPlacement.Both
        ''' <summary>St: độ lệch Y cố định từ biên trên đến điểm đặt số hiệu, nhân tỷ lệ vẽ; dương lên, âm xuống, không tự tránh chồng.</summary>
        Public Property SectionLabelTopOffset As Decimal = 2D
        ''' <summary>Sb: độ lệch Y cố định từ biên dưới đến điểm đặt số hiệu, nhân tỷ lệ vẽ; dương lên, âm xuống, không tự tránh chồng.</summary>
        Public Property SectionLabelBottomOffset As Decimal = -2D

        ''' <summary>
        ''' Chuẩn hóa phối màu KetcauSoft và vị trí tên mặt cắt khi đọc cấu hình.
        ''' </summary>
        Public Sub Normalize()
            UseDarkTheme = False
            PreviewColorScheme = "Light"
            If Not System.Enum.IsDefined(GetType(ENUM_RCB_SectionLabelPlacement), SectionLabelPlacement) Then
                SectionLabelPlacement = ENUM_RCB_SectionLabelPlacement.Both
            End If
        End Sub
    End Class

    ''' <summary>Chọn mốc bắt đầu đo chiều dài neo tự động của thép trên tại gối cột tầng mái.</summary>
    Public Enum ENUM_RCB_RoofColumnAnchorOrigin
        ''' <summary>Đo từ mép trong gối, gồm phần ngang trong gối và phần móc đứng.</summary>
        InnerSupportFace = 0
        ''' <summary>Đo phần móc đứng từ góc bẻ phía trên của thanh thép.</summary>
        UpperBend = 1
        ''' <summary>Đo từ đáy bê tông dầm xuống đầu mút móc đứng.</summary>
        BeamConcreteBottom = 2
    End Enum

    ''' <summary>Chứa hệ số neo, mốc tính neo cột mái, chiều dài móc tối thiểu và quy tắc bẻ mỏ thép công xôn.</summary>
    Public Class cSTR_RCB_AnchorSettings
        ''' <summary>Hệ số chiều dài neo tại breakpoint nhấn dầm, nhân với đường kính thực của thanh để được tổng chiều dài đoạn neo, đơn vị mm.</summary>
        Public Property ProfileFactor As Decimal = 30
        ''' <summary>Cho biết chiều dài neo được tính theo loại gối và lớp thép.</summary>
        Public Property UseRuleBasedAnchorage As Boolean = True
        ''' <summary>Hệ số neo thép lớp trên vào tường, tính theo bội đường kính thanh.</summary>
        Public Property WallTopFactor As Decimal = 30
        ''' <summary>Hệ số neo thép lớp dưới vào tường, tính theo bội đường kính thanh.</summary>
        Public Property WallBottomFactor As Decimal = 30
        ''' <summary>Hệ số neo thép lớp trên vào cột, tính theo bội đường kính thanh.</summary>
        Public Property ColumnTopFactor As Decimal = 30
        ''' <summary>Hệ số neo thép lớp dưới vào cột, tính theo bội đường kính thanh.</summary>
        Public Property ColumnBottomFactor As Decimal = 20
        ''' <summary>Mốc đo neo thép trên tại COLUMN_TOP; mặc định từ đáy bê tông dầm, không dùng tim thép dưới.</summary>
        Public Property RoofColumnAnchorOrigin As ENUM_RCB_RoofColumnAnchorOrigin = ENUM_RCB_RoofColumnAnchorOrigin.BeamConcreteBottom
        ''' <summary>Hệ số neo thép lớp trên vào dầm đỡ, tính theo bội đường kính thanh.</summary>
        Public Property SupportBeamTopFactor As Decimal = 30
        ''' <summary>Hệ số neo thép lớp dưới vào dầm đỡ, tính theo bội đường kính thanh.</summary>
        Public Property SupportBeamBottomFactor As Decimal = 20
        ''' <summary>Hệ số chiều dài neo bổ sung, tính theo bội đường kính thanh.</summary>
        Public Property AdditionalFactor As Decimal = 10
        ''' <summary>Chiều dài móc neo tối thiểu, đơn vị mm.</summary>
        Public Property MinimumHookLength As Decimal = 150
        ''' <summary>Cho biết dầm công xôn chỉ áp dụng quy tắc neo cho lớp thép thứ nhất.</summary>
        Public Property CantileverOnlyLayerOne As Boolean = True

        ''' <summary>
        ''' Đặt lại hệ số neo, mốc neo cột mái từ đáy bê tông, chiều dài móc tối thiểu và quy tắc neo công xôn.
        ''' </summary>
        Public Sub Set_Default()
            ProfileFactor = 30
            UseRuleBasedAnchorage = True
            WallTopFactor = 30
            WallBottomFactor = 30
            ColumnTopFactor = 30
            ColumnBottomFactor = 20
            RoofColumnAnchorOrigin = ENUM_RCB_RoofColumnAnchorOrigin.BeamConcreteBottom
            SupportBeamTopFactor = 30
            SupportBeamBottomFactor = 20
            AdditionalFactor = 10
            MinimumHookLength = 150
            CantileverOnlyLayerOne = True
        End Sub

        ''' <summary>
        ''' Thay mốc đo, hệ số neo và chiều dài móc không hợp lệ bằng mặc định, đồng thời giữ hệ số bổ sung không âm.
        ''' </summary>
        Public Sub Normalize()
            If Not [Enum].IsDefined(GetType(ENUM_RCB_RoofColumnAnchorOrigin), RoofColumnAnchorOrigin) Then
                RoofColumnAnchorOrigin = ENUM_RCB_RoofColumnAnchorOrigin.BeamConcreteBottom
            End If
            If ProfileFactor <= 0 Then
                ProfileFactor = 30
            End If
            If WallTopFactor <= 0 Then
                WallTopFactor = 30
            End If
            If WallBottomFactor <= 0 Then
                WallBottomFactor = 30
            End If
            If ColumnTopFactor <= 0 Then
                ColumnTopFactor = 30
            End If
            If ColumnBottomFactor <= 0 Then
                ColumnBottomFactor = 20
            End If
            If SupportBeamTopFactor <= 0 Then
                SupportBeamTopFactor = 30
            End If
            If SupportBeamBottomFactor <= 0 Then
                SupportBeamBottomFactor = 20
            End If
            If AdditionalFactor < 0 Then
                AdditionalFactor = 10
            End If
            If MinimumHookLength <= 0 Then
                MinimumHookLength = 150
            End If
        End Sub

        ''' <summary>
        ''' Chọn hệ số neo theo loại gối; gối đổ bê tông dùng cùng hệ số thép trên/dưới của cột.
        ''' </summary>
        Public Function GetFactor(supportType As ENUM_BeamSupportType, isTop As Boolean) As Decimal
            Select Case supportType
                Case ENUM_BeamSupportType.WALL
                    If isTop Then
                        Return WallTopFactor
                    End If
                    Return WallBottomFactor
                Case ENUM_BeamSupportType.BEAM
                    If isTop Then
                        Return SupportBeamTopFactor
                    End If
                    Return SupportBeamBottomFactor
                Case ENUM_BeamSupportType.COLUMN, ENUM_BeamSupportType.COLUMN_TOP, ENUM_BeamSupportType.CONCRETE_SUPPORT
                    If isTop Then
                        Return ColumnTopFactor
                    End If
                    Return ColumnBottomFactor
                Case Else
                    Return 0
            End Select
        End Function
    End Class

    Public Enum ENUM_Typical_Hungbar_Rebar
        Cotthep
        Daimoc
    End Enum

    Public Enum ENUM_MidBarMode
        KeoDaiQuaCot
        NgatTaiCot
    End Enum

    Public Enum ENUM_CHIEUDAINEO
        FixedLength
        DiameterMultiple
        BeamHeight
    End Enum

    Public Enum ENUM_GIAODIEM
        GIAODIEM_Left
        GIAODIEM_Right
        GIAODIEM_Center
    End Enum

    ''' <summary>Phân biệt trạm nhập tay với hai vai trò mốc gia cường tự động; không suy diễn nguồn trạm từ tọa độ đã lưu.</summary>
    Public Enum ENUM_RCB_StationOrigin
        ''' <summary>Dữ liệu chưa xác định nguồn, gồm tệp cũ thiếu metadata; giữ nguyên khoảng cách đã lưu.</summary>
        Unknown = 0
        ''' <summary>Trạm do người dùng chọn hoặc nhập riêng; giữ nguyên khi đổi hệ số gia cường.</summary>
        Manual = 1
        ''' <summary>Mốc gia cường tự động tính từ mép thông thủy trái theo thiết lập.</summary>
        AutoLeft = 2
        ''' <summary>Mốc gia cường tự động tính từ mép thông thủy phải theo thiết lập.</summary>
        AutoRight = 3
    End Enum

    Public Enum ENUM_TYPE_STARTEND
        ''' <summary>Tính vị trí đầu thanh từ trục gối theo ID rồi cộng thêm một đoạn thép cấu tạo.</summary>
        Kieu1
        ''' <summary>Tính từ mép dầm rồi neo vào gối hoặc cột theo Lneo tự động hay L1/L2 do người dùng nhập.</summary>
        Kieu2
        ''' <summary>Tính từ mép dầm và lùi vào trong nhịp theo Lneo tự động hay L1/L2 do người dùng nhập.</summary>
        Kieu3
    End Enum

    Public Enum ENUM_Cut_Point_Position
        Left
        Right
    End Enum

    ''' <summary>Lựa chọn cao độ riêng của dầm nhập nhanh; A là đỉnh cao, B là đỉnh thấp, không chứa hình học sao chép.</summary>
    Public Class cSTR_RCB_QuickBeamLevels
        ''' <summary>True chọn cao độ đầu trái C của dầm hai mái; False dùng lựa chọn A/B hiện có.</summary>
        Public Property ReferenceC As Boolean
        ''' <summary>Cho biết cần thể hiện nhãn C, chỉ dùng cho dầm hai mái.</summary>
        Public Property ShowC As Boolean
        ''' <summary>True khi người dùng nhập cao độ tại A, False khi nhập tại B.</summary>
        Public Property ReferenceA As Boolean = True
        ''' <summary>Cho biết cần ghi ký hiệu cao độ A trên bản vẽ.</summary>
        Public Property ShowA As Boolean = True
        ''' <summary>Cho biết cần ghi ký hiệu cao độ B trên bản vẽ.</summary>
        Public Property ShowB As Boolean
    End Class

    ''' <summary>Dữ liệu dùng chung khi nhập nhanh dầm; kích thước mm, cao độ m, L phủ bì hai gối.</summary>
    Public Class cSTR_RCB_QuickBeamInput
        ''' <summary>True tạo mẫu hai mái; False giữ các mẫu xiên hiện có.</summary>
        Public Property IsRoof As Boolean
        ''' <summary>L1 từ mép ngoài gối trái tới đỉnh hai mái, mm.</summary>
        Public Property PeakPosition As Decimal = 2500D
        ''' <summary>D2 là độ cao đỉnh so với đầu trái, mm; D1 hiện có là độ cao đỉnh so với đầu phải.</summary>
        Public Property LeftRise As Decimal = 400D
        ''' <summary>L1 đoạn ngang tại đầu cao của dầm xiên, tính từ mép ngoài gối, mm; 0 giữ dầm xiên thẳng. Không dùng cho DTO Type4 riêng.</summary>
        Public Property HorizontalLength As Decimal
        ''' <summary>Tên dầm nhận khi hoàn thành.</summary>
        Public Property Name As String
        ''' <summary>Số cấu kiện cùng quy cách.</summary>
        Public Property Quantity As Integer = 1
        ''' <summary>Bề rộng tiết diện, mm.</summary>
        Public Property B As Decimal = 220D
        ''' <summary>Chiều cao thân ngang hoặc chiều dày vuông góc thân xiên của mẫu RCB_NET, mm; model giữ H danh nghĩa, renderer mẫu dựng đúng biên offset.</summary>
        Public Property H As Decimal = 300D
        ''' <summary>Chiều dài phủ bì hai gối, mm.</summary>
        Public Property L As Decimal = 5000D
        ''' <summary>Bề rộng gối trái, mm.</summary>
        Public Property C1 As Decimal = 220D
        ''' <summary>Bề rộng gối phải, mm.</summary>
        Public Property C2 As Decimal = 220D
        ''' <summary>Độ chênh cao dương giữa A và B, mm.</summary>
        Public Property D1 As Decimal = 400D
        ''' <summary>True khi thân dầm chuyển xuống từ trái sang phải.</summary>
        Public Property SlopesDown As Boolean = True
        ''' <summary>Ký hiệu thép trên theo bộ phân tích chung, ví dụ 3D18.</summary>
        Public Property TopBar As String = "3D18"
        ''' <summary>Ký hiệu thép dưới, ví dụ 3D18.</summary>
        Public Property BottomBar As String = "3D18"
        ''' <summary>Ký hiệu đai phân bố đều, ví dụ D8a150.</summary>
        Public Property Stirrup As String = "D8a150"
        ''' <summary>Cao độ tại mốc được chọn, đơn vị m.</summary>
        Public Property Level As Decimal = 3.6D
        ''' <summary>Lựa chọn mốc nhập và nhãn cần hiển thị.</summary>
        Public Property Levels As New cSTR_RCB_QuickBeamLevels()
    End Class

    ''' <summary>Giữ tên kiểu dữ liệu cao độ Type4 để tương thích caller và JSON hiện có.</summary>
    Public Class cSTR_RCB_Type4Levels
        Inherits cSTR_RCB_QuickBeamLevels
    End Class

    ''' <summary>Thông số riêng của dầm Type4 có đoạn ngang hai đầu; các thông số chung lấy từ DTO nhập nhanh.</summary>
    Public Class cSTR_RCB_Type4QuickInput
        Inherits cSTR_RCB_QuickBeamInput
        ''' <summary>Chiều dài đoạn ngang từ mép trong gối trái đến đầu xiên, mm.</summary>
        Public Property L1 As Decimal = 1500D
        ''' <summary>Chiều dài chiếu ngang đoạn xiên, mm.</summary>
        Public Property L2 As Decimal = 800D
    End Class
    ''' <summary>Định vị đỉnh hai mái trong phần thông thủy, không chứa bản sao cao độ hai đầu.</summary>
    Public Class cSTR_RCB_RoofProfile
        ''' <summary>Khoảng ngang từ mép bê tông trái tới đỉnh, mm.</summary>
        Public Property PeakDistance As Decimal
        ''' <summary>Đỉnh cao hơn mặt trên đầu trái bao nhiêu mm; chênh tới đầu phải suy từ StartLevel/EndLevel.</summary>
        Public Property Rise As Decimal
    End Class

    Public Enum ENUM_TYPE_NHANTHEP
        [Default]
        Type1
        Type2
        Type3
        Type4
        Roof = 5
    End Enum

    Public Enum ENUM_RCB_Station_Reference
        FromStart
        FromEnd
    End Enum

    Public Enum ENUM_RCB_Stirrup_Type
        Closed
        CShape
        DoubleClosed
        Hook
    End Enum

    ''' <summary>Model gốc của dự án RCB, quản lý phiên bản, danh sách tầng và lựa chọn hiện hành.</summary>
    Public Class cSTR_Project
        ''' <summary>Định danh bền vững của dự án để liên kết với các lần triển khai trong DWG.</summary>
        Public Property ProjectId As String = Guid.NewGuid().ToString("D")
        ''' <summary>Khung tên và các vùng được xác nhận cho dự án; Nothing giữ tương thích dự án chưa có khung tên.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property TitleBlock As cSTR_RCB_TitleBlockData
        ''' <summary>Thiết lập RCB được chụp khi lưu JSON để các ứng dụng dùng chung cùng đầu vào dựng hình; Nothing với tệp cũ.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property RenderSettings As cSTR_Config_Settings
        ''' <summary>Mẫu ghi chú mặt cắt đã dùng khi lưu; dữ liệu thuần, không chứa đường dẫn hoặc bộ đệm giao diện.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property SectionNoteSettings As cSTR_RBS_NoteSettingsFile
        ''' <summary>Chuỗi cấu hình đồ họa KCS gồm nét, layer, chữ và hatch do API chung xuất; không chứa bản vẽ render.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property CommonDrawingConfig As String
        ''' <summary>Phiên bản cấu trúc dữ liệu của tệp dự án.</summary>
        Public Property Version As Integer = 1
        ''' <summary>Tên hiển thị của dự án, tầng hoặc dầm.</summary>
        Public Property Name As String = "Dự án dầm"
        ''' <summary>Danh sách các tầng thuộc dự án.</summary>
        Public Property Floors As New List(Of cSTR_Floor)()
        ''' <summary>Định danh tầng đang được chọn trong dự án.</summary>
        Public Property SelectedFloorId As Integer
        ''' <summary>Định danh dầm đang được chọn trong dự án.</summary>
        Public Property SelectedBeamId As Integer
    End Class

    ''' <summary>Mô tả một tầng trong dự án gồm tên, cao độ và danh sách các dầm thuộc tầng.</summary>
    Public Class cSTR_Floor
        ''' <summary>Lỗi chia gần nhất theo ID dầm trong tầng; lưu cùng dự án để Main khôi phục viền đỏ khi mở lại.</summary>
        Public Property SplitErrors As New Dictionary(Of Integer, String)()
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property SavedSplitDrawing As clsRCB_SplitData.SavedFloorSplit
        <JsonIgnore>
        Friend Property SplitDrawing As clsRCB_SplitData.SplitResult
        <JsonIgnore>
        Friend Property SplitDrawingSourceKey As String
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property id As Integer
        ''' <summary>Tên hiển thị của dự án, tầng hoặc dầm.</summary>
        Public Property Name As String = String.Empty
        ''' <summary>Nhãn cao độ tầng, cho phép số theo đơn vị mét hoặc văn bản tùy nhập.</summary>
        Public Property Level As String = "0"
        ''' <summary>Danh sách dầm thuộc tầng.</summary>
        Public Property Beams As New List(Of cSTR_Beam)()
        ''' <summary>Khóa lưu mặt bằng của tầng mới, tránh nhận bản quét cũ nếu số ID tầng được tái sử dụng.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property PlanCadKey As String

        ''' <summary>
        ''' Trả tên tầng để các danh sách và điều khiển chọn tầng hiển thị đúng nhãn của đối tượng.
        ''' </summary>
        Public Overrides Function ToString() As String
            Return Name
        End Function
    End Class

    ''' <summary>Thông tin dầm sở hữu đối tượng bản vẽ; không thay thế định danh chi tiết phục vụ chọn thanh, nhịp hoặc gối.</summary>
    Public Class cSTR_RCB_DrawingBeamOwner
        ''' <summary>True cho hàng mặt cắt, False cho hình dọc; đi theo primitive preview để chọn vùng và tỷ lệ độc lập trên Main.</summary>
        <JsonProperty(DefaultValueHandling:=DefaultValueHandling.Ignore)>
        Public Property IsSection As Boolean
        ''' <summary>ID wrapper dầm trong tầng; giữ nguyên ID của bản nháp trước khi dầm mới được xác nhận vào dự án.</summary>
        <JsonProperty(Required:=Required.Always)>
        Public Property BeamId As Integer
        ''' <summary>Tên dầm đang hiển thị hoặc đang nhập trong phiên thiết kế.</summary>
        <JsonProperty(Required:=Required.Always)>
        Public Property BeamName As String = String.Empty
        ''' <summary>ID tầng chứa dầm; không ghi trường này khi Designer mở độc lập và chưa có ngữ cảnh tầng.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property FloorId As Nullable(Of Integer)
        ''' <summary>Gốc renderer của dầm trong hệ tọa độ bản vẽ hiện tại, đơn vị mm; dùng đặt mốc khi xuất CAD.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property RenderOrigin As cSTR_Point
    End Class

    ''' <summary>Wrapper dự án của một dầm, giữ định danh, tên, số lượng và model tuyến dầm độc lập.</summary>
    Public Class cSTR_Beam
        ''' <summary>Snapshot native đã kiểm tra khi lưu; chỉ dùng lại khi chữ ký dữ liệu/môi trường và phiên bản renderer còn khớp.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property SavedDrawing As cSTR_RCB_SavedDrawing
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property id As Integer
        ''' <summary>Tên hiển thị của dự án, tầng hoặc dầm.</summary>
        Public Property Name As String = String.Empty
        ''' <summary>Số lượng cấu kiện giống nhau dùng khi ghi tên và thống kê.</summary>
        Public Property Quantity As Integer = 1
        ''' <summary>Giá trị tương thích mã cũ, không còn dùng hoặc ghi vào JSON; khung chia chỉ theo thiết lập và tỷ lệ bản vẽ.</summary>
        <Newtonsoft.Json.JsonIgnore>
        Public Property SplitFrameScale As Decimal = 1D
        ''' <summary>Map mẫu số hiệu lực cũ của khung theo chỉ số vùng, chỉ đọc tương thích; thao tác mới ghi SplitSpaceFactors. Decimal nhận cả dữ liệu nguyên cũ và mẫu số hiệu lực lẻ mà không đổi tỷ lệ nội dung.</summary>
        Public Property SplitSpaceScales As New Dictionary(Of Integer, Decimal)()
        Public Property FramedElevationScale As Integer?
        Public Property FramedSectionScales As New Dictionary(Of String, Integer)(StringComparer.Ordinal)
        ''' <summary>Tỷ lệ mặt cắt riêng theo thứ tự khung chứa mặt cắt của dầm; giá trị trong khung ưu tiên hơn map nguồn cũ.</summary>
        Public Property FramedSectionFrameScales As New Dictionary(Of Integer, Dictionary(Of String, Integer))()
        ''' <summary>Hệ số khung tuyệt đối theo chỉ số vùng, mặc định 1; nhân với B/H gốc và tỷ lệ triển khai hiện hành. Ưu tiên khóa mới này khi cùng tồn tại mẫu số khung cũ.</summary>
        Public Property SplitSpaceFactors As New Dictionary(Of Integer, Decimal)()
        ''' <summary>Model RCB độc lập chứa toàn bộ dữ liệu hình học và cốt thép của dầm.</summary>
        Public Property Model As cSTR_RCB_INFO

        ''' <summary>Thống kê đã dựng riêng của dầm; chỉ dùng khi chữ ký khớp đầu vào hiện hành, lưu cùng tệp dự án.</summary>
        <JsonProperty(NullValueHandling:=NullValueHandling.Ignore)>
        Public Property Schedule As cSTR_RCB_BeamSchedule

        ''' <summary>Dữ liệu gốc của dầm chỉ vẽ mặt cắt; Nothing đối với dầm đầy đủ.</summary>
        <JsonProperty("RbsInput", NullValueHandling:=NullValueHandling.Ignore)>
        Public Property RBSInput As cSTR_RBS_Section_Info

        ''' <summary>Nội dung cột nhịp của Main; phân biệt mặt cắt độc lập với số nhịp dầm đầy đủ.</summary>
        <JsonIgnore>
        Public ReadOnly Property SpanText As String
            Get
                If RBSInput IsNot Nothing Then Return "MC " & RBSInput.SectionCount.ToString()
                If Model Is Nothing OrElse Model.List_Beam Is Nothing Then Return String.Empty
                Return Model.List_Beam.Count.ToString()
            End Get
        End Property

        ''' <summary>Loại dầm móng của đúng nguồn dữ liệu, phục vụ danh sách quản lý.</summary>
        <JsonIgnore>
        Public ReadOnly Property IsFoundationBeam As Boolean
            Get
                If RBSInput IsNot Nothing Then Return RBSInput.IsFoundationBeam
                Return Model IsNot Nothing AndAlso Model.IsFoundationBeam
            End Get
        End Property

        ''' <summary>Cao độ mét của mặt cắt hoặc nhịp đầu dầm đầy đủ.</summary>
        <JsonIgnore>
        Public ReadOnly Property Level As String
            Get
                If RBSInput IsNot Nothing Then Return RBSInput.Elevation
                If Model Is Nothing OrElse Model.Level Is Nothing OrElse Model.Level.Count = 0 Then Return String.Empty
                Return Model.Level(0)
            End Get
        End Property

        ''' <summary>
        ''' Trả tên dầm để các danh sách và điều khiển chọn dầm hiển thị đúng nhãn của đối tượng.
        ''' </summary>
        Public Overrides Function ToString() As String
            Return Name
        End Function
    End Class

    ''' <summary>Thiết lập chỉnh sửa cốt đai của một nhịp trước khi dịch vụ sinh các vùng đai chính và bổ sung.</summary>
    Public Class cSTR_RCB_StirrupSettings
        ''' <summary>Cho biết chức năng bố trí cốt đai đang bật cho nhịp.</summary>
        Public Property Enabled As Boolean
        ''' <summary>Cho biết người dùng tự khai báo vùng đai thay vì sinh theo quy tắc.</summary>
        Public Property UseCustomZones As Boolean
        ''' <summary>Kiểu phân chia chiều dài nhịp thành các vùng cốt đai.</summary>
        Public Property Distribution As ENUM_Beam_Stirrup_PhanBo_Type = ENUM_Beam_Stirrup_PhanBo_Type.PhanBo_14
        ''' <summary>Đường kính cốt đai chính, đơn vị mm.</summary>
        Public Property Fi As Integer = 8
        ''' <summary>Bước cốt đai tại vùng gần gối, đơn vị mm.</summary>
        Public Property SpacingSupport As Integer = 150
        ''' <summary>Bước cốt đai tại vùng giữa nhịp, đơn vị mm.</summary>
        Public Property SpacingMiddle As Integer = 200
        ''' <summary>Kiểu hình học của cốt đai chính.</summary>
        Public Property Shape As ENUM_Beam_Stirrup_Shape_Type = ENUM_Beam_Stirrup_Shape_Type.Dai_Don
        ''' <summary>Cho biết nhịp có bố trí thêm cốt đai bổ sung.</summary>
        Public Property HasAdditional As Boolean
        ''' <summary>Cho biết cốt đai bổ sung dùng cùng thông số với cốt đai chính.</summary>
        Public Property AdditionalLikeMain As Boolean
        ''' <summary>Đường kính cốt đai bổ sung, đơn vị mm.</summary>
        Public Property AdditionalFi As Integer = 8
        ''' <summary>Bước cốt đai bổ sung, đơn vị mm.</summary>
        Public Property AdditionalSpacing As Integer = 600
        ''' <summary>Kiểu hình học của cốt đai bổ sung.</summary>
        Public Property AdditionalShape As ENUM_Beam_Stirrup_Shape_Type = ENUM_Beam_Stirrup_Shape_Type.Dai_Moc
    End Class

    ''' <summary>Cấu hình tối ưu chiều dài thép theo cây tiêu chuẩn, số lần chia, dung sai và các chiều dài bổ sung.</summary>
    Public Class cSTR_RCB_RebarLengthSettings
        ''' <summary>Chiều dài cây thép tiêu chuẩn, đơn vị mm.</summary>
        Public Property StockLength As Integer = 11700
        ''' <summary>Số phần chia lớn nhất dùng để sinh các chiều dài cắt ứng viên.</summary>
        Public Property MaxDivisor As Integer = 6
        ''' <summary>Sai lệch chiều dài tối đa cho phép khi chọn chiều dài cắt, đơn vị mm.</summary>
        Public Property Tolerance As Integer = 300
        ''' <summary>Danh sách chiều dài cắt bổ sung do người dùng khai báo, đơn vị mm.</summary>
        Public Property CustomLengths As New List(Of Integer)()

        ''' <summary>
        ''' Tạo danh sách chiều dài cắt từ các phần chia cây thép và chiều dài bổ sung; loại giá trị trùng, không dương rồi sắp giảm dần.
        ''' </summary>
        Public Function Get_List_Length() As List(Of Integer)
            Dim lengths As New HashSet(Of Integer)()
            If StockLength > 0 Then
                For divisor = 2 To MaxDivisor
                    Dim length = CInt(CDec(StockLength) / divisor)
                    If length > 0 Then
                        lengths.Add(length)
                    End If
                Next
            End If

            If CustomLengths IsNot Nothing Then
                For Each length In CustomLengths
                    If length > 0 Then
                        lengths.Add(length)
                    End If
                Next
            End If
            Return lengths.OrderByDescending(Function(length) length).ToList()
        End Function

        ''' <summary>
        ''' Chọn chiều dài cắt lớn nhất không vượt chiều dài thực và nằm trong dung sai cho phép; trả 0 nếu không có phương án phù hợp.
        ''' </summary>
        Public Function Get_Near_Smaller_Length(actualLength As Decimal) As Integer
            If actualLength <= 0 OrElse Tolerance < 0 Then
                Return 0
            End If
            For Each length In Get_List_Length()
                If length > actualLength Then
                    Continue For
                End If
                If actualLength - length <= Tolerance Then
                    Return length
                End If
            Next
            Return 0
        End Function
    End Class

    ''' <summary>Dữ liệu bảng CTK riêng của một dầm phục vụ Draw_CTK; không chứa các primitive bảng preview.</summary>
    Public Class cSTR_RCB_CTKSchedule
        ''' <summary>ID tầng sở hữu bảng CTK.</summary>
        Public Property FloorId As Integer
        ''' <summary>ID dầm sở hữu bảng CTK.</summary>
        Public Property BeamId As Integer
        ''' <summary>Tên cấu kiện ghi vào header CTK.</summary>
        Public Property Name As String
        ''' <summary>Số lượng cấu kiện, tách khỏi số thanh trong một cấu kiện.</summary>
        Public Property Quantity As Integer
        ''' <summary>Bounds hình dầm trong tọa độ bản vẽ nguồn, dùng đặt bảng bên trái.</summary>
        Public Property Bounds As System.Windows.Rect
        ''' <summary>Dòng CTK có Type và toàn bộ kích thước gốc; không chứa header cấu kiện.</summary>
        Public Property Rows As New List(Of kcs_common.KCS_CTK_FileService.cSTR_CTK_Info)()
    End Class

    ''' <summary>Bản vẽ lưu trong dự án dưới dạng payload native có whitelist; không thay thế model chỉnh sửa và không chứa control WPF.</summary>
    Public Class cSTR_RCB_SavedDrawing
        ''' <summary>Phiên bản schema và định danh các assembly tạo kết quả, thay đổi thì dựng lại.</summary>
        Public Property RendererVersion As String
        ''' <summary>Chữ ký model, metadata và môi trường ảnh hưởng bản vẽ.</summary>
        Public Property SourceKey As String
        ''' <summary>Chữ ký phát hiện payload bị thiếu hoặc thay đổi.</summary>
        Public Property PayloadHash As String
        ''' <summary>JSON native giữ primitive DIM/thép và quan hệ tham chiếu của snapshot hợp lệ.</summary>
        Public Property Payload As String
    End Class

    ''' <summary>Cache giao dịch cho một phía thép dọc của Designer; chỉ chứa đầu ra trước số hiệu/DIM/ghi chú để các bước phụ thuộc tiếp tục kiểm tra lại.</summary>
    Friend Class cSTR_RCB_RebarLayerCache
        ''' <summary>Đầy đủ đầu vào hình học, cấu hình và thép cùng phía, bỏ riêng chiều dài kết quả; số hiệu/DIM tiếp tục tính lại sau nhận cache.</summary>
        Public Property Key As String
        ''' <summary>Nét thép do renderer hiện có tạo, độc lập với drawing đang hiển thị.</summary>
        Public Property Drawing As KCS_DrawingObjectData
        ''' <summary>Các mảnh vật lý sau neo/cắt/offset, chưa gán số hiệu ở bước tiếp theo.</summary>
        Public Property RenderedBars As List(Of cSTR_Beam_Bar_Rendered_Info)
        ''' <summary>Chiều dài gốc/cắt theo ID thanh, mm; phục hồi đúng dữ liệu dẫn xuất của lượt dựng không cache.</summary>
        Public Property Lengths As Dictionary(Of Integer, Tuple(Of Decimal, Decimal))
        ''' <summary>Bộ đếm đối tượng ở cuối bước dựng phía thép này.</summary>
        Public Property ObjectId As Integer
    End Class

    ''' <summary>Kết quả dựng dầm và các bảng CTK riêng phục vụ host KSD.</summary>
    Public Class cSTR_RCB_RenderResult
        ''' <summary>Các bảng CTK riêng gửi qua tệp trao đổi và Draw_CTK; không nằm trong Drawing.</summary>
        <JsonProperty("CtkSchedules")>
        Public Property CTKSchedules As New List(Of cSTR_RCB_CTKSchedule)()
        ''' <summary>Dấu dữ liệu nguồn theo khóa tầng:dầm, dùng lưu phiên bản liên kết CAD.</summary>
        Public Property SourceSignatures As New Dictionary(Of String, String)()
        ''' <summary>Dòng CTK của cấu kiện RBS độc lập; Nothing với dầm RCB để collector tiếp tục dùng hình học dọc.</summary>
        <JsonProperty("RbsSchedule")>
        Public Property RBSSchedule As List(Of kcs_common.KCS_CTK_FileService.cSTR_CTK_Info)
        ''' <summary>Bản sao model của lần dựng chứa cache chiều dài và số hiệu; caller có thể đọc cache mà không làm thay đổi đầu vào.</summary>
        Public Property RenderedModel As cSTR_RCB_INFO
        ''' <summary>Bản vẽ mặt đứng trong hệ tọa độ mô hình, đơn vị mm, giữ đối tượng chữ, DIM và metadata gốc.</summary>
        Public Property Drawing As New KCS_DrawingObjectData()
        ''' <summary>Bản vẽ các mặt cắt được dựng cùng lần với mặt đứng, đơn vị mm.</summary>
        Public Property Sections As New KCS_DrawingObjectData()
        ''' <summary>Primitive mặt đứng cho WPF, đã khai triển DIM và các đối tượng tổng hợp trong đúng ngữ cảnh cấu hình của lần dựng; Drawing giữ đối tượng gốc cho CAD.</summary>
        Public Property PreviewDrawing As New KCS_DrawingObjectData()
        ''' <summary>Primitive mặt cắt cho WPF, đã khai triển trong đúng ngữ cảnh cấu hình của lần dựng; Sections giữ đối tượng gốc cho CAD.</summary>
        Public Property SectionPreviewDrawing As New KCS_DrawingObjectData()
        ''' <summary>Nhóm mặt cắt và các vị trí X gốc của lượt dựng phục vụ chèn mặt cắt theo vùng; chỉ được thu khi caller yêu cầu dữ liệu chia dầm.</summary>
        Public Property SectionGroups As New List(Of cSTR_RCB_Section_Group)()
        ''' <summary>Mặt bằng vật lý của những lớp đã nối, dùng lại khi thử bố cục và tỷ lệ trong cùng lần dựng.</summary>
        Friend Property JoinedLayers As List(Of cSTR_RCB_JoinPreview)
        ''' <summary>Các thanh và mảnh thép vật lý sau neo, chia mảnh và xử lý chiều dài.</summary>
        Public Property RenderedBars As New List(Of cSTR_Beam_Bar_Rendered_Info)()
        ''' <summary>Các vùng bê tông dầm dùng để đối chiếu, chọn hoặc dựng đầu ra khác, đơn vị mm.</summary>
        Public Property BeamRegions As New List(Of List(Of cSTR_Point))()
        ''' <summary>Các vùng bê tông gối trong lần dựng, đơn vị mm.</summary>
        Public Property SupportRegions As New List(Of List(Of cSTR_Point))()
        ''' <summary>Các đoạn biên trên đã dựng của tuyến dầm, đơn vị mm.</summary>
        Public Property TopSegments As New List(Of cSTR_RCB_Segment)()
        ''' <summary>Các đoạn biên dưới đã dựng của tuyến dầm, đơn vị mm.</summary>
        Public Property BottomSegments As New List(Of cSTR_RCB_Segment)()
        ''' <summary>Kế hoạch số hiệu từ hình học thép cuối cùng, tách khỏi model do caller sở hữu.</summary>
        Public Property RenderMarks As cSTR_RCB_RebarMarkPlan
        ''' <summary>Khung bao đầy đủ của bản vẽ đã ghép, đơn vị mm; Empty khi chưa tính hoặc không có đối tượng.</summary>
        Public Property Bounds As System.Windows.Rect = System.Windows.Rect.Empty
    End Class
End Class



