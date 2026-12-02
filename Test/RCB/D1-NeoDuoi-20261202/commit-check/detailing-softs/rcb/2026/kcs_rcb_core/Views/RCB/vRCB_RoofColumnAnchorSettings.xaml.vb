Imports System.Windows
Imports System.Windows.Input
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Chỉnh mốc đo neo thép trên tại cột tầng mái trên bản nháp, trả lựa chọn khi hoàn thành.</summary>
Public Class vRCB_RoofColumnAnchorSettings
    ''' <summary>Caller cung cấp palette preview; core tự nạp primitive khi chạy độc lập.</summary>
    Public Shared Property Draw_Preview_Handler As Action(Of kcs_drawingvisual.ctrDrawingVisual, KCS_DrawingObjectData)
    ''' <summary>Mốc đã được nhận, độc lập với lựa chọn chưa hoàn thành trên giao diện.</summary>
    Private _selectedOrigin As ENUM_RCB_RoofColumnAnchorOrigin
    ''' <summary>Cho biết các control đã tạo xong để cập nhật sơ đồ khi đổi lựa chọn.</summary>
    Private _isReady As Boolean

    ''' <summary>Mốc đo được trả về View cha sau khi người dùng hoàn thành.</summary>
    Public ReadOnly Property SelectedOrigin As ENUM_RCB_RoofColumnAnchorOrigin
        Get
            Return _selectedOrigin
        End Get
    End Property

    ''' <summary>Nạp mốc đo từ bản nháp của View cha và gắn cơ chế ghi nhớ kích thước cửa sổ hiện có.</summary>
    Public Sub New(origin As ENUM_RCB_RoofColumnAnchorOrigin)
        InitializeComponent()
        clsRCB_WindowSize.Attach(Me)
        Dim settings As New cSTR_RCB_AnchorSettings()
        settings.RoofColumnAnchorOrigin = origin
        settings.Normalize()
        _selectedOrigin = settings.RoofColumnAnchorOrigin
        Select Case _selectedOrigin
            Case ENUM_RCB_RoofColumnAnchorOrigin.InnerSupportFace
                rdbInnerSupportFace.IsChecked = True
            Case ENUM_RCB_RoofColumnAnchorOrigin.UpperBend
                rdbUpperBend.IsChecked = True
            Case Else
                rdbBeamConcreteBottom.IsChecked = True
        End Select
        _isReady = True
        Draw_Origin()
    End Sub

    ''' <summary>Đọc lựa chọn hiện tại mà chưa nhận vào kết quả trả cho View cha.</summary>
    Private Function Read_Origin() As ENUM_RCB_RoofColumnAnchorOrigin
        If rdbInnerSupportFace.IsChecked.GetValueOrDefault() Then
            Return ENUM_RCB_RoofColumnAnchorOrigin.InnerSupportFace
        End If
        If rdbUpperBend.IsChecked.GetValueOrDefault() Then
            Return ENUM_RCB_RoofColumnAnchorOrigin.UpperBend
        End If
        Return ENUM_RCB_RoofColumnAnchorOrigin.BeamConcreteBottom
    End Function

    ''' <summary>Cập nhật hình minh họa khi chọn mốc đo; không tính hoặc sửa hình học neo của dự án.</summary>
    Private Sub Origin_Checked(sender As Object, e As RoutedEventArgs)
        If _isReady Then
            Draw_Origin()
        End If
    End Sub

    ''' <summary>Dựng toàn bộ sơ đồ bằng primitive DrawingVisual cục bộ; khoanh đúng mốc đang chọn và tô tuyến tính neo, không sửa model hoặc cache render dự án.</summary>
    Private Sub Draw_Origin()
        Dim drawing As New KCS_DrawingObjectData()
        Draw_Origin_Ex_Add_Line(drawing, 10, 44, 225, 44, ENUM_Color.White)
        Draw_Origin_Ex_Add_Line(drawing, 225, 44, 225, 237, ENUM_Color.White)
        Draw_Origin_Ex_Add_Line(drawing, 10, 115, 146, 115, ENUM_Color.White)
        Draw_Origin_Ex_Add_Line(drawing, 146, 115, 146, 237, ENUM_Color.White)
        Draw_Origin_Ex_Add_Line(drawing, 146, 44, 146, 115, ENUM_Color.White)
        Draw_Origin_Ex_Add_Line(drawing, 10, 55, 211, 55, ENUM_Color.Lime)
        Draw_Origin_Ex_Add_Line(drawing, 211, 55, 211, 222, ENUM_Color.Lime)
        Draw_Origin_Ex_Add_Line(drawing, 10, 104, 198, 104, ENUM_Color.Lime)
        Draw_Origin_Ex_Add_Line(drawing, 198, 104, 198, 82, ENUM_Color.Lime)

        Dim origin As ENUM_RCB_RoofColumnAnchorOrigin = Read_Origin()
        Dim originX As Decimal = 211D
        Dim originY As Decimal = 115D
        Dim number As String = "3"
        Dim measuredPoints As New List(Of cSTR_Point)()
        Select Case origin
            Case ENUM_RCB_RoofColumnAnchorOrigin.InnerSupportFace
                originX = 146D
                originY = 55D
                number = "1"
                measuredPoints.Add(New cSTR_Point(originX, -originY))
                measuredPoints.Add(New cSTR_Point(211D, -55D))
                txtMeasurement.Text = "Tính cả đoạn ngang trong gối và đoạn móc đứng."
            Case ENUM_RCB_RoofColumnAnchorOrigin.UpperBend
                originY = 55D
                number = "2"
                measuredPoints.Add(New cSTR_Point(originX, -originY))
                txtMeasurement.Text = "Tính đoạn đứng từ góc bẻ phía trên đến đầu mút móc."
            Case Else
                measuredPoints.Add(New cSTR_Point(originX, -originY))
                txtMeasurement.Text = "Tính từ đáy bê tông dầm xuống đầu mút móc, không tính đoạn đứng nằm trong chiều cao dầm."
        End Select
        measuredPoints.Add(New cSTR_Point(211D, -222D))
        Dim measured As cSTR_DrawingPolyline = drawing.Add_Polyline(measuredPoints, ENUM_DrawingObjectLayer.STEEL, "ROOF_ANCHOR_MEASURED")
        measured.stroke_color = ENUM_Color.Orange
        measured.display_stroke_multiplier = 2.5D
        Draw_Origin_Ex_Add_Line(drawing, originX + 12D, originY, 267D, originY, ENUM_Color.Orange)
        Draw_Origin_Ex_Add_Line(drawing, 216D, 222D, 267D, 222D, ENUM_Color.Orange)
        Draw_Origin_Ex_Add_Line(drawing, 260D, originY, 260D, 222D, ENUM_Color.Orange)
        Draw_Origin_Ex_Add_Line(drawing, 256D, originY + 4D, 264D, originY - 4D, ENUM_Color.Orange)
        Draw_Origin_Ex_Add_Line(drawing, 256D, 226D, 264D, 218D, ENUM_Color.Orange)
        Draw_Origin_Ex_Add_Text(drawing, 277D, (originY + 222D) / 2D, "Lneo", 11D, ENUM_Color.Orange)

        Dim marker As cSTR_DrawingCircle = drawing.Add_Circle(originX, -originY, 10D, ENUM_DrawingObjectLayer.CHI)
        marker.stroke_color = ENUM_Color.Orange
        marker.display_stroke_multiplier = 2.5D
        marker.xdata = "ROOF_ANCHOR_ORIGIN"
        marker.order_id = 10
        Draw_Origin_Ex_Add_Text(drawing, originX - 17D, originY - 17D, number, 12D, ENUM_Color.Orange)
        Draw_Origin_Ex_Add_Text(drawing, 70D, 25D, "DẦM", 10D, ENUM_Color.White)
        Draw_Origin_Ex_Add_Text(drawing, 183D, 244D, "CỘT MÁI", 10D, ENUM_Color.White)
        For Each item As cSTR_DrawingObject In drawing
            item.is_ForSelectObject = False
            item.is_NotForCAD = True
        Next
        previewDrawing.Mouse_Event = ENUM_MouseEvent.None
        previewDrawing.isMouseMovePreview = False
        previewDrawing.isShow_Coordinate = False
        previewDrawing.SnapMode_On = False
        previewDrawing.config_DrawingScale = 1
        previewDrawing.config_isWithThickness = False
        If Draw_Preview_Handler IsNot Nothing Then
            Draw_Preview_Handler.Invoke(previewDrawing, drawing)
        Else
            previewDrawing.Set_DrawingObjectData(clsRCB_DrawingXData.Create_Preview_Drawing(drawing))
        End If
        Draw_Origin_Ex_Fit_Preview()
    End Sub

    ''' <summary>Thêm nét sơ đồ bằng API dùng chung, đổi tọa độ Y của hình minh họa sang hệ Y hướng lên của DrawingVisual.</summary>
    Private Sub Draw_Origin_Ex_Add_Line(drawing As KCS_DrawingObjectData, x1 As Decimal, y1 As Decimal, x2 As Decimal, y2 As Decimal, color As ENUM_Color)
        Dim line As cSTR_DrawingLine = drawing.Add_Line(x1, -y1, x2, -y2, ENUM_DrawingObjectLayer.CHI)
        line.stroke_color = color
    End Sub

    ''' <summary>Thêm chữ minh họa căn giữa bằng primitive chữ sẵn có, tọa độ đầu vào theo sơ đồ Y hướng xuống.</summary>
    Private Sub Draw_Origin_Ex_Add_Text(drawing As KCS_DrawingObjectData, x As Decimal, y As Decimal, caption As String, height As Decimal, color As ENUM_Color)
        Dim text As cSTR_DrawingText = drawing.Add_Text(New cSTR_Point(x, -y), caption, height, 0D, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.TEXT)
        text.stroke_color = color
    End Sub

    ''' <summary>Giữ cùng khung nhìn cho ba lựa chọn; co sơ đồ vừa vùng preview khi mở hoặc đổi kích thước form.</summary>
    Private Sub Draw_Origin_Ex_Fit_Preview()
        If previewDrawing.ActualWidth <= 0D OrElse previewDrawing.ActualHeight <= 0D Then Return
        previewDrawing.SYS_Viewport.ZoomToWorldRect(New Rect(0D, -260D, 300D, 260D), 16D)
        previewDrawing.Draw(False)
    End Sub

    ''' <summary>Hiển thị sơ đồ đã dựng khi DrawingVisual có kích thước thật.</summary>
    Private Sub previewDrawing_Loaded(sender As Object, e As RoutedEventArgs)
        If _isReady Then Draw_Origin_Ex_Fit_Preview()
    End Sub

    ''' <summary>Co sơ đồ theo kích thước vùng vẽ mà không thay đổi mốc hoặc dữ liệu hình học.</summary>
    Private Sub previewDrawing_SizeChanged(sender As Object, e As SizeChangedEventArgs)
        If _isReady Then Draw_Origin_Ex_Fit_Preview()
    End Sub

    ''' <summary>Nhận lựa chọn hiện tại rồi đóng View với kết quả hoàn thành; không tự lưu cấu hình.</summary>
    Private Sub btnApply_Click(sender As Object, e As RoutedEventArgs)
        _selectedOrigin = Read_Origin()
        DialogResult = True
        Close()
    End Sub

    ''' <summary>Đóng View với kết quả hủy, giữ nguyên mốc được nhận ban đầu.</summary>
    Private Sub Cancel_View(sender As Object, e As RoutedEventArgs)
        DialogResult = False
        Close()
    End Sub

    ''' <summary>Hủy View bằng Escape mà không nhận lựa chọn đang sửa.</summary>
    Private Sub vRCB_RoofColumnAnchorSettings_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key = Key.Escape Then
            e.Handled = True
            Cancel_View(sender, e)
        End If
    End Sub

    ''' <summary>Kéo cửa sổ bằng thanh tiêu đề khi đang giữ nút chuột trái.</summary>
    Private Sub borHeader_MouseDown(sender As Object, e As MouseButtonEventArgs)
        If e.LeftButton = MouseButtonState.Pressed Then
            DragMove()
        End If
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnCancel qua luồng xử lý chung hiện có.</summary>
    Private Sub btnCancel_Click(sender As Object, e As RoutedEventArgs)
        Cancel_View(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Click của btnClose qua luồng xử lý chung hiện có.</summary>
    Private Sub btnClose_Click(sender As Object, e As RoutedEventArgs)
        Cancel_View(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của rdbBeamConcreteBottom qua luồng xử lý chung hiện có.</summary>
    Private Sub rdbBeamConcreteBottom_Checked(sender As Object, e As RoutedEventArgs)
        Origin_Checked(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của rdbInnerSupportFace qua luồng xử lý chung hiện có.</summary>
    Private Sub rdbInnerSupportFace_Checked(sender As Object, e As RoutedEventArgs)
        Origin_Checked(sender, e)
    End Sub
    ''' <summary>Xử lý sự kiện Checked của rdbUpperBend qua luồng xử lý chung hiện có.</summary>
    Private Sub rdbUpperBend_Checked(sender As Object, e As RoutedEventArgs)
        Origin_Checked(sender, e)
    End Sub
End Class
