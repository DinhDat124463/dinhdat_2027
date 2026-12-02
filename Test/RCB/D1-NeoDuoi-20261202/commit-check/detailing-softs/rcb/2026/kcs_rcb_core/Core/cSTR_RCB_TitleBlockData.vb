Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE

''' <summary>Khung tên RCB: nguồn CAD giữ nguyên WCS; các vùng cấu hình và contour dùng mm giấy.</summary>
Public Class cSTR_RCB_TitleBlockData
    ''' <summary>DWG độc lập với gốc tại góc dưới trái của khung ngoài. Dự án cũ chỉ lưu hình học WCS.</summary>
    <Newtonsoft.Json.JsonProperty(NullValueHandling:=Newtonsoft.Json.NullValueHandling.Ignore)>
    Public Property EmbeddedDwg As Byte()
    ''' <summary>DWG ngoài có thể dùng khi xuất XREF; mẫu nhúng vẫn độc lập với đường dẫn này.</summary>
    <Newtonsoft.Json.JsonProperty(NullValueHandling:=Newtonsoft.Json.NullValueHandling.Ignore)>
    Public Property ExternalSource As cSTR_RCB_TitleBlockSource
    ''' <summary>DWG riêng đã lưu theo đường dẫn người dùng chọn khi liên kết khung tên.</summary>
    <Newtonsoft.Json.JsonProperty(NullValueHandling:=Newtonsoft.Json.NullValueHandling.Ignore)>
    Public Property SavedXrefPath As String
    ''' <summary>Định nghĩa tương ứng với bản DWG riêng, kể cả vùng chữ cần thay.</summary>
    <Newtonsoft.Json.JsonProperty(NullValueHandling:=Newtonsoft.Json.NullValueHandling.Ignore)>
    Public Property SavedXrefDefinition As String
    ''' <summary>Native drawing qua serializer RCB có whitelist; không chuyển dữ liệu nguồn sang primitive preview.</summary>
    Public Property SourceDrawingJson As String = ""
    ''' <summary>Tên nguồn để người dùng nhận biết DWG hoặc vùng chọn KSD.</summary>
    Public Property SourceName As String = ""
    Public Const Default_Drawing_Name As String = "CHI TIẾT DẦM"
    ''' <summary>Tên bản vẽ dùng chung cho toàn bộ khung của dự án.</summary>
    Public Property DrawingName As String = ""
    ''' <summary>Số nguyên dương của khung đầu tiên; các tầng tiếp theo đánh nối tiếp theo thứ tự dự án.</summary>
    Public Property DrawingStartNumber As Integer = 1
    ''' <summary>Tiền tố hiển thị trước số thứ tự của từng khung.</summary>
    Public Property DrawingNumberPrefix As String = ""
    ''' <summary>Mẫu số tỷ lệ khung của riêng dự án; 0 ở dữ liệu cũ lấy tỷ lệ khung hiện hành.</summary>
    Public Property FrameScale As Integer
    ''' <summary>Hai góc bound nguồn theo WCS, dùng ánh xạ điểm pick và preview về mm giấy.</summary>
    Public Property SourceBounds As cSTR_Line
    ''' <summary>Khổ giấy và các vùng hình chữ nhật theo mm giấy, gốc tại góc dưới trái của khung ngoài.</summary>
    Public Property Config As New cSTR_GetKhungTen_Config()
    ''' <summary>Lưu lựa chọn đường chéo xác định vùng in; đường hiển thị trong preview không xuất trực tiếp sang CAD.</summary>
    Public Property DrawPlotterDiagonal As Boolean
    ''' <summary>Dùng ATT để gán tên và số nếu nguồn có đúng một block chứa attribute.</summary>
    Public Property UseDrawingTags As Boolean = True
    ''' <summary>Tag attribute được chọn cho tên bản vẽ, giữ nguyên tên tag nguồn.</summary>
    Public Property DrawingNameTag As String = ""
    ''' <summary>Tag attribute được chọn cho số bản vẽ, khác tag dùng cho tên.</summary>
    Public Property DrawingNumberTag As String = ""
    ''' <summary>Điểm căn chữ ATTRIB trong DWG nhúng, theo tag và gốc khung. P2 là điểm ODA trích, P1 trùng P2 trừ khi chữ được căn theo hai điểm.</summary>
    <Newtonsoft.Json.JsonProperty(NullValueHandling:=Newtonsoft.Json.NullValueHandling.Ignore)>
    Public Property AttributeBaselines As Dictionary(Of String, cSTR_Line)
    ''' <summary>Contour REC hoặc đa giác của vùng vẽ theo mm giấy; rỗng nghĩa là dùng ô kín trong Config.</summary>
    Public Property DrawingSpaceContour As New List(Of cSTR_Point)()
    ''' <summary>Contour vùng tên bản vẽ theo mm giấy, không thay bằng hộp bao đối với đa giác lõm.</summary>
    Public Property DrawingNameContour As New List(Of cSTR_Point)()
    ''' <summary>Contour vùng số bản vẽ theo mm giấy; nguồn CAD và hình học gốc được giữ độc lập.</summary>
    Public Property DrawingNumberContour As New List(Of cSTR_Point)()
End Class

''' <summary>Nguồn ngoài của khung tên. File đọc trực tiếp dùng hệ tọa độ của DWG nguồn.</summary>
Public NotInheritable Class cSTR_RCB_TitleBlockSource
    ''' <summary>Đường dẫn đầy đủ tới riêng DWG khung tên.</summary>
    Public Property FilePath As String
    ''' <summary>Điểm chèn của XREF được pick so với góc trái dưới của khung, theo đơn vị nguồn.</summary>
    Public Property InsertOffset As cSTR_Point
    ''' <summary>Tỷ lệ của XREF được pick trong bản vẽ nguồn.</summary>
    Public Property Scale As Double = 1
    ''' <summary>Góc xoay của XREF được pick, tính bằng radian.</summary>
    Public Property Rotation As Double
    ''' <summary>Trạng thái đối xứng của tham chiếu được pick trong KSD.</summary>
    Public Property Mirrored As Boolean
    ''' <summary>Vùng cắt native của tham chiếu đã chọn được lưu trong mẫu DWG nhúng.</summary>
    Public Property HasClip As Boolean
End Class

''' <summary>Kết quả đọc CAD của một lượt chọn, gồm hình phục vụ pick và chính mẫu DWG để chèn lại.</summary>
Public NotInheritable Class cSTR_RCB_TitleBlockDrawing
    Inherits KCS_DrawingObjectData

    ''' <summary>Nội dung DWG đã chuẩn hóa để chèn như Block hoặc lưu thành file riêng.</summary>
    Public ReadOnly Property EmbeddedDwg As Byte()
    ''' <summary>Nguồn DWG độc lập và phép đặt của XREF nếu được chọn trực tiếp trong KSD.</summary>
    Public Property ExternalSource As cSTR_RCB_TitleBlockSource

    ''' <summary>Bản vẽ đang mở lúc chọn khung, để bảo vệ file nguồn khi lưu mẫu riêng.</summary>
    Public Property SelectionDocumentPath As String

    Public Sub New(objects As IEnumerable(Of cSTR_DrawingObject), dwg As Byte())
        AddRange(objects)
        EmbeddedDwg = dwg
    End Sub
End Class