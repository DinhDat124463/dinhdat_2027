Imports kcs_common.clsSYS_TYPE
Imports Newtonsoft.Json

Partial Public Class clsSYS_VAR
    ''' <summary>Kết quả bắt điểm độc lập với đối tượng vẽ nguồn; không mang nhận diện hoặc trạng thái chọn của đối tượng.</summary>
    Public Class cSTR_RCB_SnapResult
        ''' <summary>Tọa độ điểm bắt trong hệ tọa độ bản vẽ dầm, được sao chép độc lập khi trả về View.</summary>
        Public Property Point As cSTR_Point
        ''' <summary>Kiểu bắt điểm đã tạo ra kết quả này.</summary>
        Public Property Mode As ENUM_RCB_SnapModes
        ''' <summary>Kiểu dấu bắt điểm tương ứng mà DrawingVisual dùng chung hỗ trợ.</summary>
        Public ReadOnly Property DrawingMode As ENUM_SnapMode
            Get
                Return ENUM_SnapMode.LinePerpendicular
            End Get
        End Property
    End Class

    ''' <summary>Bộ đệm hình học chỉ đọc theo quy ước cho một lần dựng dầm; tất cả điểm và đoạn đều tách khỏi drawing nguồn.</summary>
    Public Class cSTR_RCB_SnapGeometry
        ''' <summary>Các đoạn thẳng vật lý đã sao chép, sắp theo X nhỏ nhất; dùng tìm chân vuông góc mà không dựng lại hình.</summary>
        Public Property Segments As New List(Of cSTR_Line)()
    End Class

    ''' <summary>DTO chuyển danh sách dầm phụ/trụ đã chỉnh sửa về đúng nhịp để dịch vụ cập nhật model.</summary>
    Public Class cSTR_RCB_SubPointChange
        ''' <summary>Chỉ số nhịp nhận dữ liệu thay đổi, bắt đầu từ 0.</summary>
        Public Property BeamIndex As Integer
        ''' <summary>Danh sách dầm phụ và trụ sau khi người dùng chỉnh sửa.</summary>
        Public Property Items As New List(Of cSTR_RCB_SubPoint)()
    End Class

    ''' <summary>DTO thay đổi bản sàn của một nhịp và phạm vi áp dụng cho các nhịp phía sau hoặc toàn bộ dầm.</summary>
    Public Class cSTR_RCB_SlabChange
        ''' <summary>Chỉ số nhịp nhận dữ liệu thay đổi, bắt đầu từ 0.</summary>
        Public Property BeamIndex As Integer
        ''' <summary>Thông tin bản sàn ở hai phía của nhịp.</summary>
        Public Property Slab As New cSTR_RCB_SlabSerialInfo()
        ''' <summary>Cho biết thay đổi được áp dụng cho nhịp hiện tại và các nhịp phía sau.</summary>
        Public Property ApplyToFollowing As Boolean
        ''' <summary>Cho biết thay đổi được áp dụng cho toàn bộ các nhịp của dầm.</summary>
        Public Property ApplyToAll As Boolean
    End Class

    ''' <summary>DTO một dòng chiều dài nhịp dùng trong bảng chỉnh sửa sơ đồ nhịp.</summary>
    Public Class cSTR_RCB_SpanRow
        ''' <summary>Số thứ tự hiển thị của dòng dữ liệu.</summary>
        Public Property Number As Integer
        ''' <summary>Chiều dài hình học của đối tượng, đơn vị mm.</summary>
        Public Property Length As Decimal
    End Class

    ''' <summary>DTO chứa toàn bộ chiều dài nhịp mới khi người dùng cập nhật sơ đồ tuyến dầm.</summary>
    Public Class cSTR_RCB_SpanDiagramChange
        ''' <summary>Danh sách chiều dài nhịp mới theo thứ tự từ trái sang phải, đơn vị mm.</summary>
        Public Property Lengths As New List(Of Decimal)()
    End Class

    ''' <summary>DTO một dòng số thứ tự và tên trục dùng trong trình quản lý tên trục.</summary>
    Public Class cSTR_RCB_AxisLabelRow
        ''' <summary>Số thứ tự hiển thị của dòng dữ liệu.</summary>
        Public Property Number As Integer
        ''' <summary>Nhãn hiển thị của đối tượng trên giao diện hoặc bản vẽ.</summary>
        Public Property Label As String = ""
    End Class

    ''' <summary>DTO chứa danh sách tên trục mới để cập nhật đồng bộ cho toàn tuyến dầm.</summary>
    Public Class cSTR_RCB_AxisLabelsChange
        ''' <summary>Danh sách tên trục mới theo thứ tự các gối dầm.</summary>
        Public Property Labels As New List(Of String)()
    End Class

    ''' <summary>Một thanh vật lý 3D tách rời từ đường thép dọc, cốt treo hoặc trạm đai; không lưu vào model dự án.</summary>
    Public Class cSTR_RCB_Rebar3D
        ''' <summary>Đường tâm 3D theo thứ tự X dọc dầm, Y ngang tiết diện, Z cao độ, đơn vị mm.</summary>
        Public Property Points As New List(Of cSTR_Point)
        ''' <summary>Bản sao số lượng, đường kính, bước và số hiệu nhóm thép nguồn; một đối tượng này chỉ biểu diễn một thanh.</summary>
        Public Property Info As cSTR_BAR_INFO
        ''' <summary>Mã thanh thiết kế nguồn, dùng liên kết với 2D.</summary>
        Public Property BarId As Integer
        ''' <summary>Chỉ số mảnh vật lý trong cache thanh nguồn, bắt đầu từ 0.</summary>
        Public Property PieceIndex As Integer
        ''' <summary>Chỉ số thanh ngang trong nhóm, bắt đầu từ 0.</summary>
        Public Property RowIndex As Integer
        ''' <summary>Định danh của vòng đai theo nhịp/vùng/trạm; để trống đối với thép dọc hiện có.</summary>
        Public Property StirrupIdentity As String = String.Empty
        ''' <summary>Định danh hàng chống phình từ mặt đứng cùng phía ngang; chỉ dùng cho đầu ra 3D.</summary>
        Public Property MiddleBarIdentity As String = String.Empty
        ''' <summary>Định danh cốt treo theo nhịp, vị trí dầm phụ và thanh ngang; chỉ dùng trong đầu ra 3D.</summary>
        Public Property HangerBarIdentity As String = String.Empty
        ''' <summary>Nhóm I/M/K/K3 của thanh nguồn để tô màu 3D; Nothing cho dữ liệu không thuộc thép dọc, không lưu vào dự án.</summary>
        Public Property BarLocation As Nullable(Of ENUM_Beam_Bar_Loc)
        ''' <summary>Định danh thép dọc, cốt treo hoặc đai, độc lập với số hiệu và không lưu vào model nguồn.</summary>
        Public ReadOnly Property Identity As String
            Get
                If Not String.IsNullOrEmpty(HangerBarIdentity) Then
                    Return HangerBarIdentity
                End If
                If Not String.IsNullOrEmpty(MiddleBarIdentity) Then
                    Return MiddleBarIdentity
                End If
                If Not String.IsNullOrEmpty(StirrupIdentity) Then
                    Return StirrupIdentity
                End If
                Return $"RCB_BAR_{BarId}_PIECE_{PieceIndex}_ROW_{RowIndex}"
            End Get
        End Property
    End Class

    ''' <summary>Bản chụp tạm cho Undo của Designer; giữ model độc lập và cả chuỗi tên/số lượng chưa xác nhận, không lưu vào dự án.</summary>
    Public Class cSTR_RCB_DesignerState
        ''' <summary>Dầm bản nháp tại thời điểm ghi lịch sử, gồm toàn bộ hình học và cấu tạo thép.</summary>
        Public Property Beam As cSTR_Beam
        ''' <summary>Nguyên văn tên dầm trong ô nhập.</summary>
        Public Property NameText As String
        ''' <summary>Nguyên văn số lượng trong ô nhập, kể cả khi đang nhập chưa thành số hợp lệ.</summary>
        Public Property QuantityText As String
    End Class

    ''' <summary>Mô tả một điểm có thể chọn trên làn nhập thép theo nhịp, khoảng cách và loại điểm neo/cắt.</summary>
    Public Class cSTR_RCB_SelectionPoint
        ''' <summary>Định danh làn chọn thép chứa điểm hoặc đoạn.</summary>
        Public Property LaneId As Integer
        ''' <summary>Chỉ số nhịp chứa đối tượng, bắt đầu từ 0.</summary>
        Public Property SpanIndex As Integer
        ''' <summary>Khoảng cách cục bộ tính từ mốc tham chiếu, đơn vị mm.</summary>
        Public Property Distance As Decimal
        ''' <summary>Nguồn gốc của điểm chọn; mốc L/n mang vai trò trái/phải tường minh, các điểm chọn riêng mặc định giữ cố định.</summary>
        Public Property StationOrigin As ENUM_RCB_StationOrigin = ENUM_RCB_StationOrigin.Manual
        ''' <summary>Tọa độ theo phương dọc dầm, đơn vị mm.</summary>
        Public Property X As Decimal
        ''' <summary>Nhãn hiển thị của đối tượng trên giao diện hoặc bản vẽ.</summary>
        Public Property Label As String = String.Empty
        ''' <summary>Loại điểm chọn tiêu chuẩn hoặc điểm gãy hình học.</summary>
        Public Property PointType As ENUM_RCB_SelectionPointType = ENUM_RCB_SelectionPointType.Standard
        ''' <summary>Chỉ số điểm gãy hình học liên quan; bắt đầu từ 0.</summary>
        Public Property BreakpointIndex As Integer
        ''' <summary>Tô đỏ gối của hàng khi còn cặp đủ điều kiện hoặc đã có thanh nối qua gối trong lượt dựng hiện tại.</summary>
        Public Property CanJoinRebar As Boolean
        ''' <summary>Tô tím khi hai phía có đầu thanh tự do nhưng không có đường kính chung tại gối trong lượt dựng hiện tại.</summary>
        Public Property HasJoinDiameterMismatch As Boolean
    End Class

    ''' <summary>Mô tả một làn chọn thép theo lớp và vị trí, gồm cao độ hiển thị cùng các điểm có thể chọn.</summary>
    Public Class cSTR_RCB_SelectionLane
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property Id As Integer
        ''' <summary>Lớp thép trên hoặc dưới mà làn đại diện.</summary>
        Public Property Layer As ENUM_Beam_Bar_Layer
        ''' <summary>Vị trí cấu tạo của nhóm thép mà làn đại diện.</summary>
        Public Property Location As ENUM_Beam_Bar_Loc
        ''' <summary>Tọa độ Y dùng để bố trí làn chọn trên giao diện, đơn vị hiển thị.</summary>
        Public Property Y As Decimal
        ''' <summary>Nhãn hiển thị của đối tượng trên giao diện hoặc bản vẽ.</summary>
        Public Property Label As String = String.Empty
        ''' <summary>Danh sách điểm hình học hoặc điểm chọn thuộc đối tượng.</summary>
        Public Property Points As New List(Of cSTR_RCB_SelectionPoint)()
    End Class

    ''' <summary>Nối hai điểm liên tiếp trên cùng làn chọn để người dùng quét và tạo phạm vi thanh thép.</summary>
    Public Class cSTR_RCB_SelectionSegment
        ''' <summary>Định danh của đối tượng trong phạm vi model chứa nó.</summary>
        Public Property Id As Integer
        ''' <summary>Định danh làn chọn thép chứa điểm hoặc đoạn.</summary>
        Public Property LaneId As Integer
        ''' <summary>Điểm hoặc khoảng cách bắt đầu của đối tượng theo hệ tọa độ đang dùng.</summary>
        Public Property StartPoint As cSTR_RCB_SelectionPoint
        ''' <summary>Điểm hoặc khoảng cách kết thúc của đối tượng theo hệ tọa độ đang dùng.</summary>
        Public Property EndPoint As cSTR_RCB_SelectionPoint
    End Class

    ''' <summary>DTO cập nhật thiết lập và các vùng cốt đai của một nhịp với phạm vi áp dụng được người dùng chọn.</summary>
    Public Class cSTR_RCB_StirrupChange
        ''' <summary>Chỉ số nhịp nhận dữ liệu thay đổi, bắt đầu từ 0.</summary>
        Public Property BeamIndex As Integer
        ''' <summary>Thiết lập cốt đai sau khi người dùng chỉnh sửa.</summary>
        Public Property Settings As cSTR_RCB_StirrupSettings
        ''' <summary>Danh sách vùng cốt đai sau khi người dùng chỉnh sửa.</summary>
        Public Property Zones As New List(Of cSTR_RCB_Stirrup_Zone)()
        ''' <summary>Cho biết thay đổi được áp dụng cho nhịp hiện tại và các nhịp phía sau.</summary>
        Public Property ApplyToFollowing As Boolean
        ''' <summary>Cho biết thay đổi được áp dụng cho toàn bộ các nhịp của dầm.</summary>
        Public Property ApplyToAll As Boolean
    End Class

    ''' <summary>Mô tả vùng hình học dầm hoặc gối dùng cho hit-test và ánh xạ lựa chọn về model.</summary>
    Public Class cSTR_RCB_GeometryTarget
        ''' <summary>Loại đối tượng hình học được chọn hoặc cần cập nhật.</summary>
        Public Property Target As ENUM_RCB_GeometryTarget
        ''' <summary>Chỉ số đối tượng trong danh sách tương ứng, bắt đầu từ 0.</summary>
        Public Property Index As Integer
        ''' <summary>Danh sách điểm hình học hoặc điểm chọn thuộc đối tượng.</summary>
        Public Property Points As New List(Of cSTR_Point)()
    End Class

    ''' <summary>DTO thay đổi hình học nhịp hoặc gối, gồm tiết diện, loại cấu kiện, cao độ, đoạn nhấn và phạm vi áp dụng.</summary>
    Public Class cSTR_RCB_GeometryChange
        ''' <summary>Loại đối tượng hình học được chọn hoặc cần cập nhật.</summary>
        Public Property Target As ENUM_RCB_GeometryTarget
        ''' <summary>Chỉ số đối tượng trong danh sách tương ứng, bắt đầu từ 0.</summary>
        Public Property Index As Integer
        ''' <summary>Thông tin tiết diện được gán cho đối tượng.</summary>
        Public Property Section As cSTR_RCB_Section_Info
        ''' <summary>Loại gối áp dụng cho thay đổi hình học.</summary>
        Public Property SupportType As ENUM_BeamSupportType
        ''' <summary>Kiểu hình học nhấn áp dụng cho nhịp.</summary>
        Public Property BeamType As ENUM_TYPE_NHANTHEP
        ''' <summary>Cao độ tương đối tại đầu trái của nhịp, đơn vị mm.</summary>
        Public Property StartLevel As Decimal
        ''' <summary>Cao độ tương đối tại đầu phải của nhịp, đơn vị mm.</summary>
        Public Property EndLevel As Decimal
        ''' <summary>Giữ cao độ hai đầu riêng của từng nhịp khi sửa tiết diện mà không sửa cốt.</summary>
        Friend Property PreserveSpanLevels As Boolean
        ''' <summary>Giới hạn thao tác xác nhận ô Dx vào nhịp đang chọn.</summary>
        Friend Property ApplyToSelectedSpanOnly As Boolean
        ''' <summary>Danh sách profile mới áp dụng cho nhịp.</summary>
        Public Property Profiles As List(Of cSTR_RCB_Profile)
        ''' <summary>Trạng thái sửa độc lập từng biên đi cùng Profiles; Nothing giữ trạng thái hiện hành.</summary>
        Public Property HasRetainedProfiles As Nullable(Of Boolean)
        ''' <summary>Cho biết thay đổi được áp dụng cho nhịp hiện tại và các nhịp phía sau.</summary>
        Public Property ApplyToFollowing As Boolean
        ''' <summary>Cho biết thay đổi được áp dụng cho toàn bộ các nhịp của dầm.</summary>
        Public Property ApplyToAll As Boolean
    End Class

    ''' <summary>Trạng thái bắt vuông góc trong Thiết kế dầm; không còn các chế độ snap khác.</summary>
    Public Enum ENUM_RCB_SnapModes
        ''' <summary>Không tìm điểm bắt.</summary>
        None = 0
        ''' <summary>Bắt chân vuông góc từ điểm gốc đã chọn đến đoạn thẳng hữu hạn.</summary>
        Perpendicular = 8
    End Enum

    Public Enum ENUM_RCB_SelectionPointType
        Standard
        GeometryBreakpoint
    End Enum

    Public Enum ENUM_RCB_GeometryTarget
        Support
        Beam
    End Enum

    ''' <summary>Bản chụp preview chỉ tồn tại trong phiên Main, dùng chung cho bản vẽ dầm cục bộ và bản ghép tầng; không được gắn vào model dự án hoặc ghi JSON.</summary>
    Public Class cSTR_RCB_PreviewCacheEntry
        ''' <summary>Kết quả Designer cục bộ đã kiểm tra, trước khi Main thêm tiêu đề/dịch mặt cắt; chỉ dùng trong phiên, không ghi dự án.</summary>
        Public Property DesignerResult As cSTR_RCB_RenderResult
        ''' <summary>Chữ ký của dữ liệu nguồn, thiết lập và môi trường dựng bản vẽ đã tạo bản chụp.</summary>
        Public Property SourceKey As String = String.Empty
        ''' <summary>Bản vẽ hoàn chỉnh theo tọa độ cục bộ hoặc tọa độ ghép tầng; caller chỉ đọc, sao chép trước khi dịch hoặc chỉnh màu.</summary>
        Public Property Drawing As kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData
        ''' <summary>Khung bao đầy đủ theo mm mô hình, kể cả nét/chữ khai triển từ DIM.</summary>
        Public Property Bounds As System.Windows.Rect = System.Windows.Rect.Empty
        ''' <summary>Primitive đã khai triển của bản ghép tầng; Nothing với cache dầm cục bộ chưa cần nạp vào viewport.</summary>
        Public Property PreviewDrawing As kcs_drawingvisual.clsSYS_TYPE.KCS_DrawingObjectData
        ''' <summary>Bounds vùng hình dọc/mặt cắt đã đo từ primitive thật; chỉ tồn tại trong cache, không ghi model dự án.</summary>
        Public Property Regions As List(Of Tuple(Of Integer, Boolean, System.Windows.Rect))
        ''' <summary>Bounds native của từng primitive đúng thứ tự, phục vụ nạp lại viewport mà không đo glyph lần nữa.</summary>
        Public Property PrimitiveBounds As List(Of System.Windows.Rect)
    End Class
End Class
