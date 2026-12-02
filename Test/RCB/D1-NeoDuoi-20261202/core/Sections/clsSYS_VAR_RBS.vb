Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE

''' <summary>Ngữ cảnh tạm của bộ dựng mặt cắt RBS; caller phải khôi phục trạng thái sau mỗi lần dựng.</summary>
Public Module molSYS_VAR_RBS
    ''' <summary>Mã nhóm ghi chú con kê phía trên.</summary>
    Public Const RBS_NoteGroup_HungBarTop As Integer = 14
    ''' <summary>Mã nhóm ghi chú con kê phía dưới.</summary>
    Public Const RBS_NoteGroup_HungBarBottom As Integer = 15
    ''' <summary>Dữ liệu mặt cắt hiệu lực trong lần dựng hiện tại.</summary>
    Public SYS_RBS_Section_Info As New cSTR_RBS_Section_Info()
    ''' <summary>Bản sao vị trí ghi chú đang áp dụng theo mã nhóm thép.</summary>
    Public SYS_RBS_Note_Placements As New Dictionary(Of Integer, cSTR_RBS_NotePlacement)()
    ''' <summary>Giữ nguyên vị trí mẫu khi dựng view chỉnh tay; cờ theo phạm vi render, được khôi phục trong Finally và không lưu cấu hình.</summary>
    Friend SYS_RBS_Keep_Note_Template_Positions As Boolean
    ''' <summary>Danh sách lỗi nghiệp vụ từ các hàm dựng mặt cắt.</summary>
    Public msg_error As New List(Of String)()
End Module

''' <summary>Phía đặt cột ghi chú so với tiết diện dầm.</summary>
Public Enum ENUM_RBS_NoteSide
    Left
    Right
End Enum

''' <summary>Vùng làm mốc hàng ghi chú trong mặt cắt.</summary>
Public Enum ENUM_RBS_NoteZone
    Top
    Middle
    Bottom
End Enum

''' <summary>Vị trí ghi chú của một nhóm thép theo phía, vùng và hàng trong mặt cắt.</summary>
Public Class cSTR_RBS_NotePlacement
    ''' <summary>Phía trái hoặc phải của cột ghi chú mặt cắt.</summary>
    Public Property Side As ENUM_RBS_NoteSide
    ''' <summary>Vùng trên, giữa hoặc dưới dùng làm mốc đặt ghi chú.</summary>
    Public Property Zone As ENUM_RBS_NoteZone
    ''' <summary>Chỉ số hàng ghi chú tính theo bước chiều cao chữ.</summary>
    Public Property RowIndex As Integer
    ''' <summary>Hệ số khoảng cách ngang từ tiết diện đến cột ghi chú.</summary>
    Public Property ColumnDistanceFactor As Decimal = 7
End Class

''' <summary>Kết quả dựng mặt cắt RBS độc lập, giữ đối tượng gốc cho CAD và primitive đã khai triển theo cấu hình của lần dựng cho WPF.</summary>
Public Class cSTR_RBS_RenderResult
    ''' <summary>Các dòng CTK tính theo quy tắc RBS cũ và cùng bộ số với hình mặt cắt; số lượng cho một cấu kiện.</summary>
    Public Property ScheduleRows As New List(Of kcs_common.KCS_CTK_FileService.cSTR_CTK_Info)()
    ''' <summary>Bản vẽ mặt cắt theo mm với đối tượng chữ, DIM và metadata gốc để triển khai CAD.</summary>
    Public Property Drawing As New kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData()
    ''' <summary>Primitive mặt cắt cho WPF, được khai triển bên trong ngữ cảnh cấu hình của lần dựng và độc lập với cấu hình dùng sau đó.</summary>
    Public Property PreviewDrawing As New kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData()
    ''' <summary>Khung bao của các primitive đã khai triển, đơn vị mm; Empty khi chưa có đối tượng.</summary>
    Public Property Bounds As System.Windows.Rect = System.Windows.Rect.Empty
End Class

''' <summary>Đầu vào đầy đủ của một mặt cắt dầm, gồm bê tông, sàn, thép, đai và thiết lập thể hiện.</summary>
Public Class cSTR_RBS_Section_Info
    ''' <summary>Đường kính biểu diễn chấm thép ở tỷ lệ tham chiếu 1:25, đơn vị mm.</summary>
    Friend Property SteelNodeDisplayDiameter As Decimal = molFunc_RBS.KCS_SNODE_DIAMETER
    ''' <summary>Cao độ dầm theo mét hoặc nhãn cao độ người dùng nhập; không làm đổi tọa độ mặt cắt cục bộ.</summary>
    Public Property Elevation As String = "3"
    ''' <summary>Số mặt cắt hoặc kiểu ghép mà bộ dựng dùng để chọn phần thể hiện.</summary>
    Public Property SectionCount As Integer = 1
    ''' <summary>Cho biết mặt cắt thuộc vùng đầu dầm để chọn lớp thép thể hiện.</summary>
    Public Property IsEndSection As Boolean = True
    ''' <summary>Kiểu sức chứa thép theo enum và quy tắc dùng chung.</summary>
    Public Property BarCapacity As ENUM_Beam_BarCapacity = ENUM_Beam_BarCapacity.BarCapacity_Free
    ''' <summary>Nhãn hoặc số hiệu được thể hiện nguyên trạng trên bản vẽ.</summary>
    Public Property Label As String = "D-1"
    ''' <summary>Số lượng cấu kiện hoặc thanh thép của nhóm dữ liệu.</summary>
    Public Property Quantity As Integer = 1
    ''' <summary>Chiều dài cấu kiện dùng khi ghi tiêu đề, đơn vị mm.</summary>
    Public Property Length As Decimal = 5000
    ''' <summary>Kích thước tiết diện bê tông của mặt cắt.</summary>
    Public Property Section As New cSTR_RBS_BeamSection()
    ''' <summary>Thông tin sàn bên trái và bên phải dầm.</summary>
    Public Property Slab As New cSTR_RBS_SlabSerialInfo()
    ''' <summary>Nhãn trục định vị thể hiện ở mặt cắt.</summary>
    Public Property AxisLabel As New cSTR_RBS_AxisLabelInfo()
    ''' <summary>Thông số đai chính và đai bổ sung của mặt cắt.</summary>
    Public Property Stirrup As New cSTR_RBS_StirrupSerialInfo()
    ''' <summary>Các lớp cốt thép dọc trên và dưới mặt cắt.</summary>
    Public Property Rebar As New cSTR_RBS_RebarSerialInfo()
    ''' <summary>Thiết lập tỷ lệ, cấu tạo và hình thức thể hiện mặt cắt.</summary>
    Public Property DrawingConfig As New cSTR_RBS_DrawingConfig()
    ''' <summary>Cho biết mặt cắt thuộc dầm móng.</summary>
    Public Property IsFoundationBeam As Boolean
    ''' <summary>Số thanh lớp dưới dùng để chọn cấu tạo tại đáy mặt cắt.</summary>
    Public Property MainBottomBarQuantity As Integer
    ''' <summary>Hệ số hình học mặt cắt, được tính lại bằng DrawScale/25 trên bản sao render; giữ property để tương thích dữ liệu đã lưu.</summary>
    Public Property ScaleFactor As Decimal = 1
    ''' <summary>Chiều dày bê tông lót, đơn vị mm.</summary>
    Public Property BlindingThickness As Decimal = 100
    ''' <summary>Phần bê tông lót nhô ra ngoài dầm, đơn vị mm.</summary>
    Public Property BlindingProjection As Decimal = 100
End Class

''' <summary>Các nhóm thép dọc và thép M được thể hiện trên mặt cắt.</summary>
Public Class cSTR_RBS_RebarSerialInfo
    ''' <summary>Danh sách các lớp thép phía trên theo thứ tự thể hiện.</summary>
    Public Property TopLayers As New List(Of cSTR_RBS_RebarLayerInfo)()
    ''' <summary>Danh sách các lớp thép phía dưới theo thứ tự thể hiện.</summary>
    Public Property BottomLayers As New List(Of cSTR_RBS_RebarLayerInfo)()
    ''' <summary>Thông số lớp thép M phía trên.</summary>
    Public Property TopM As New cSTR_RBS_RebarLayerInfo()
    ''' <summary>Thông số lớp thép M phía dưới.</summary>
    Public Property BottomM As New cSTR_RBS_RebarLayerInfo()
End Class

''' <summary>Thông số và số hiệu của một lớp thép dọc trong mặt cắt.</summary>
Public Class cSTR_RBS_RebarLayerInfo
    ''' <summary>Vị trí tâm ngang thực theo mm tính từ tim dầm, dùng cho hàng có thanh Join; Nothing giữ bố trí RBS mặc định.</summary>
    Public Property TransverseCoordinates As List(Of Decimal)
    ''' <summary>Thông tin của từng thanh cắt qua lớp đã nối, cùng thứ tự với TransverseCoordinates để đặt đúng chân chỉ.</summary>
    Public Property TransverseBars As List(Of cSTR_BAR_INFO)
    ''' <summary>Nhãn hoặc số hiệu được thể hiện nguyên trạng trên bản vẽ.</summary>
    Public Property Label As String = ""
    ''' <summary>Danh sách các số hiệu riêng của các nhóm được gộp trong mặt cắt.</summary>
    Public Property Labels As New List(Of String)()
    ''' <summary>Cho biết thành phần được bật để dựng trong mặt cắt.</summary>
    Public Property IsEnabled As Boolean
    ''' <summary>Số lượng cấu kiện hoặc thanh thép của nhóm dữ liệu.</summary>
    Public Property Quantity As Integer
    ''' <summary>Đường kính thanh thép, đơn vị mm.</summary>
    Public Property Diameter As Integer
End Class

''' <summary>Thông tin đai chính và đai bổ sung của mặt cắt.</summary>
Public Class cSTR_RBS_StirrupSerialInfo
    ''' <summary>Giữ lựa chọn phân bố đai bổ sung giống đai chính từ View; Nothing với dữ liệu cũ thì suy ra theo hai bước đai.</summary>
    Public Property AdditionalFollowsMain As Boolean?
    ''' <summary>Thông số đai chính trong mặt cắt.</summary>
    Public Property Main As New cSTR_RBS_StirrupInfo()
    ''' <summary>Cho biết mặt cắt có đai bổ sung.</summary>
    Public Property HasAdditional As Boolean
    ''' <summary>Thông số đai bổ sung trong mặt cắt.</summary>
    Public Property Additional As New cSTR_RBS_StirrupInfo()
End Class

''' <summary>Dạng đai, số lượng, đường kính và các bước cần thể hiện trong mặt cắt.</summary>
Public Class cSTR_RBS_StirrupInfo
    ''' <summary>Nhãn hoặc số hiệu được thể hiện nguyên trạng trên bản vẽ.</summary>
    Public Property Label As String = ""
    ''' <summary>Danh sách các số hiệu riêng của các nhóm được gộp trong mặt cắt.</summary>
    Public Property Labels As New List(Of String)()
    ''' <summary>Các bước đai khác nhau cần ghi chú, đơn vị mm.</summary>
    Public Property DisplaySpacings As New List(Of Integer)()
    ''' <summary>Đường kính thanh thép, đơn vị mm.</summary>
    Public Property Diameter As Integer = 8
    ''' <summary>Bước đai thứ nhất dùng trong ghi chú, đơn vị mm.</summary>
    Public Property Spacing1 As Integer = 150
    ''' <summary>Bước đai thứ hai dùng trong ghi chú, đơn vị mm.</summary>
    Public Property Spacing2 As Integer = 200
    ''' <summary>Kiểu hình học cốt đai theo enum dùng chung.</summary>
    Public Property Type As ENUM_Beam_Stirrup_Shape_Type = ENUM_Beam_Stirrup_Shape_Type.Dai_Don
    ''' <summary>Số lượng cấu kiện hoặc thanh thép của nhóm dữ liệu.</summary>
    Public Property Quantity As Integer = 1
End Class

''' <summary>Kích thước và độ lệch trục của tiết diện bê tông, đơn vị mm.</summary>
Public Class cSTR_RBS_BeamSection
    ''' <summary>Bề rộng tiết diện bê tông, đơn vị mm.</summary>
    Public Property B As Decimal = 220
    ''' <summary>Chiều cao tiết diện bê tông, đơn vị mm.</summary>
    Public Property H As Decimal = 500
    ''' <summary>Khoảng lệch ngang từ mốc đến mép tiết diện, đơn vị mm.</summary>
    Public Property Dx As Decimal
End Class

''' <summary>Thông tin hai phía sàn tiếp giáp tiết diện dầm.</summary>
Public Class cSTR_RBS_SlabSerialInfo
    ''' <summary>Thông tin sàn ở bên trái tiết diện dầm.</summary>
    Public Property Left As New cSTR_RBS_SlabInfo()
    ''' <summary>Thông tin sàn ở bên phải tiết diện dầm.</summary>
    Public Property Right As New cSTR_RBS_SlabInfo()
End Class

''' <summary>Trạng thái, chiều dày và cao độ tương đối của một phía sàn.</summary>
Public Class cSTR_RBS_SlabInfo
    ''' <summary>Cho biết thành phần được bật để dựng trong mặt cắt.</summary>
    Public Property IsEnabled As Boolean
    ''' <summary>Chiều dày sàn, đơn vị mm.</summary>
    Public Property Thickness As Decimal
    ''' <summary>Độ lệch cao độ sàn so với đỉnh dầm, đơn vị mm.</summary>
    Public Property OffsetFromBeamTop As Decimal
End Class

''' <summary>Nội dung và trạng thái hiển thị nhãn trục của mặt cắt.</summary>
Public Class cSTR_RBS_AxisLabelInfo
    ''' <summary>Nội dung nhãn trục định vị.</summary>
    Public Property Text As String = "A"
    ''' <summary>Cho biết thành phần được bật để dựng trong mặt cắt.</summary>
    Public Property IsEnabled As Boolean = True
End Class

''' <summary>Thông số dựng và ghi chú mặt cắt do caller cung cấp.</summary>
Public Class cSTR_RBS_DrawingConfig
    ''' <summary>Mẫu số tỷ lệ bản vẽ.</summary>
    Public Property DrawScale As Integer = 25
    ''' <summary>Cho biết cần dựng khung chỉ phục vụ hiển thị.</summary>
    Public Property ShowNonPrintingFrame As Boolean
    ''' <summary>Chỉ dựng trục khi có nhãn trục hợp lệ.</summary>
    Public Property OnlyShowAxisWhenNamed As Boolean = True
    ''' <summary>Chiều cao dầm bắt đầu có thép hông, đơn vị mm.</summary>
    Public Property MiddleBarHeightLimit As Decimal = 700
    ''' <summary>Khoảng cách bố trí các hàng thép hông, đơn vị mm.</summary>
    Public Property MiddleBarSpacing As Decimal = 300
    ''' <summary>Số thanh thép hông ghi đè; giá trị âm dùng quy tắc hiện có.</summary>
    Public Property MiddleBarCountOverride As Integer = -1
    ''' <summary>Cho biết tiêu đề có ghi số lượng cấu kiện.</summary>
    Public Property ShowElementQuantity As Boolean = True
    ''' <summary>Cho biết tiêu đề có ghi chiều dài cấu kiện.</summary>
    Public Property ShowElementLength As Boolean = True
    ''' <summary>Cho biết tiêu đề có ghi tỷ lệ bản vẽ.</summary>
    Public Property ShowElementScale As Boolean
    ''' <summary>Chiều dày lớp bê tông bảo vệ, đơn vị mm.</summary>
    Public Property ConcreteCover As Decimal = 25
    ''' <summary>Giá trị tương thích dữ liệu RBS đã lưu trước khi dùng bước lớp theo RCB_NET.</summary>
    Public Property RebarLayerSpacing As Decimal = 35
    ''' <summary>Đường kính thép trên dùng cho cấu tạo mặc định, đơn vị mm.</summary>
    Public Property TypicalTopDiameter As Integer = 12
    ''' <summary>Số hiệu thép cấu tạo trên phát sinh tại mặt cắt giữa nhịp, do bộ đánh số chung cấp.</summary>
    Public Property TypicalTopLabel As String = ""
    ''' <summary>Số hiệu thép hông do bộ đánh số cấu kiện cung cấp.</summary>
    Public Property MiddleBarLabel As String = ""
    ''' <summary>Đường kính thép hông, đơn vị mm.</summary>
    Public Property MiddleBarDiameter As Integer = 12
    ''' <summary>Đường kính đai chống phình, đơn vị mm.</summary>
    Public Property MiddleStirrupDiameter As Integer = 6
    ''' <summary>Bước đai chống phình, đơn vị mm.</summary>
    Public Property MiddleStirrupSpacing As Integer = 300
    ''' <summary>Số hiệu đai chống phình được thể hiện trong mặt cắt.</summary>
    Public Property MiddleStirrupLabel As String = ""
    ''' <summary>Đường kính con kê hoặc thép treo, đơn vị mm.</summary>
    Public Property HungBarDiameter As Integer = 25
    ''' <summary>Bước con kê hoặc thép treo, đơn vị mm.</summary>
    Public Property HungBarSpacing As Integer = 1000
    ''' <summary>Cho biết con kê dùng dạng đai móc thay cho cốt thép dọc.</summary>
    Public Property HungBarAsStirrup As Boolean
    ''' <summary>Số hiệu con kê do bộ dựng hoặc caller cung cấp.</summary>
    Public Property HungBarLabel As String = ""
End Class


''' <summary>Dữ liệu làm việc của một cụm ghi chú trong lượt dựng, chỉ giữ tham chiếu tới đối tượng bản vẽ tạm.</summary>
Friend Class cSTR_RBS_NoteLayoutGroup
    ''' <summary>Mã vai trò nhóm do renderer gán, độc lập với chữ số hiệu.</summary>
    Public Property Id As Integer
    ''' <summary>Các đối tượng thuộc ghi chú, không chứa hình học thép.</summary>
    Public Property Items As New KCS_DrawingObjectData()
    ''' <summary>Các vòng số hiệu trong cùng hàng.</summary>
    Public Property Circles As New List(Of cSTR_DrawingCircle)()
    ''' <summary>Các điểm chỉ theo mm; nhóm đai cập nhật giao điểm theo cao độ vòng sau khi xếp hàng.</summary>
    Public Property Targets As New List(Of cSTR_Point)()
    ''' <summary>Đường bao đã dựng của từng vòng đai mà nhóm ghi chú chỉ tới; giữ riêng từng đai đơn/kép.</summary>
    Public Property StirrupContours As New List(Of List(Of List(Of cSTR_Point)))()
    ''' <summary>Cao độ thấp nhất cùng giao được các đường bao đai của nhóm, đơn vị mm.</summary>
    Public Property StirrupMinY As Decimal
    ''' <summary>Cao độ cao nhất cùng giao được các đường bao đai của nhóm, đơn vị mm.</summary>
    Public Property StirrupMaxY As Decimal
    ''' <summary>Nhận diện đai chính hoặc bổ sung theo mã vai trò renderer.</summary>
    Public ReadOnly Property IsStirrup As Boolean
        Get
            Return Id = 1 OrElse Id = 2
        End Get
    End Property
    ''' <summary>Các đường dẫn sẽ được thay bằng đường dẫn mới sau khi xếp hàng.</summary>
    Public Property Routes As New List(Of cSTR_DrawingPolyline)()
    ''' <summary>Vòng gần nội dung chữ nhất, làm mốc căn cột.</summary>
    Public Property Anchor As cSTR_DrawingCircle
    ''' <summary>Cao độ mong muốn theo hình học, đơn vị mm.</summary>
    Public Property DesiredY As Double
    ''' <summary>Độ sâu lớp tính từ biên trên hoặc dưới tương ứng, đơn vị mm.</summary>
    Public Property Depth As Double
    ''' <summary>Nhóm thuộc phía trên theo vai trò hoặc điểm chỉ.</summary>
    Public Property IsTop As Boolean
    ''' <summary>Nhóm thuộc cột phải của tiết diện.</summary>
    Public Property IsRight As Boolean
    ''' <summary>Nhóm ưu tiên chiếm vùng giữa trước các lớp bổ sung.</summary>
    Public Property IsMiddle As Boolean
    ''' <summary>Lớp bên trong được thử vùng giữa theo thứ tự sâu nhất trước.</summary>
    Public Property IsInner As Boolean
End Class



