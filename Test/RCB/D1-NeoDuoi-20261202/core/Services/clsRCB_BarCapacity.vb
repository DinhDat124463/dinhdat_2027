Imports System.Globalization
Imports System.Linq
Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Public Class clsRCB_BarCapacity
    ''' <summary>Đánh dấu cấu hình số lượng thép đã được nạp trong tiến trình hiện hành.</summary>
    Private Shared _isSharedConfigurationLoaded As Boolean

    ''' <summary>
    ''' Nạp lại cấu hình khoảng cách thanh và bảng sức chứa thép từ thư viện dùng chung, rồi đánh dấu cấu hình đã sẵn sàng.
    ''' </summary>
    Public Shared Sub RefreshSharedConfiguration()
        Dim savedConfig As New STR_Design_Config()
        savedConfig.Load()
        SYS_Design_Config.BeamDesign_Config.BarCapacity_isFreeMode = savedConfig.BeamDesign_Config.BarCapacity_isFreeMode
        SYS_Design_Config.BeamDesign_Config.Bar_Spacing_Min = savedConfig.BeamDesign_Config.Bar_Spacing_Min
        SYS_Design_Config.BeamDesign_Config.Bar_Spacing_Max = savedConfig.BeamDesign_Config.Bar_Spacing_Max
        Load_Config_Bar_Capacity()
        _isSharedConfigurationLoaded = True
    End Sub

    ''' <summary>
    ''' Tra kiểu bố trí thép phù hợp với bề rộng dầm sau khi bảo đảm bảng cấu hình dùng chung đã được nạp.
    ''' </summary>
    Public Shared Function GetCapacityByWidth(width As Decimal) As ENUM_Beam_BarCapacity
        EnsureSharedConfiguration()
        Return Return_BarCapacity_ID_by_B(width)
    End Function

    ''' <summary>
    ''' Lấy bề rộng nhỏ nhất trong các nhịp mà thanh đi qua; dùng bề rộng nhỏ nhất tuyến dầm nếu không xác định được phạm vi thanh.
    ''' </summary>
    Public Shared Function GetControllingWidth(model As cSTR_RCB_INFO, bar As cSTR_Beam_Bar_Info) As Decimal
        If model Is Nothing OrElse model.List_Beam Is Nothing OrElse model.List_Beam.Count = 0 Then
            Return 0
        End If
        If bar Is Nothing OrElse bar.SNode Is Nothing OrElse bar.ENode Is Nothing Then
            Return GetMinimumBeamWidth(model)
        End If

        Dim startX As Decimal
        Dim endX As Decimal
        If Not TryGetNodeX(model, bar.SNode, startX) OrElse Not TryGetNodeX(model, bar.ENode, endX) Then
            Return GetMinimumBeamWidth(model)
        End If
        Dim minimumX As Decimal = Math.Min(startX, endX)
        Dim maximumX As Decimal = Math.Max(startX, endX)
        Dim widths As New List(Of Decimal)()
        Dim spanStartX As Decimal = 0
        For Each span As cSTR_RCB_BEAM In model.List_Beam
            If span Is Nothing Then
                Continue For
            End If
            Dim spanEndX As Decimal = spanStartX + span.Length
            Dim overlapLength As Decimal = Math.Min(maximumX, spanEndX) - Math.Max(minimumX, spanStartX)
            If overlapLength > 0.001 AndAlso span.Section IsNot Nothing AndAlso span.Section.B > 0 Then
                widths.Add(span.Section.B)
            End If
            spanStartX = spanEndX
        Next
        If widths.Count = 0 Then
            Return GetMinimumBeamWidth(model)
        End If
        Return widths.Min()
    End Function

    ''' <summary>
    ''' Tra các số lượng thanh hợp lệ theo bề rộng khống chế, lớp trên hoặc dưới và vị trí thép chủ hay gia cường.
    ''' </summary>
    Public Shared Function GetQuantityChoices(model As cSTR_RCB_INFO, bar As cSTR_Beam_Bar_Info) As List(Of Integer)
        Dim width As Decimal = GetControllingWidth(model, bar)
        If width <= 0 Then
            Return New List(Of Integer) From {1}
        End If
        Dim capacityId As ENUM_Beam_BarCapacity = GetCapacityByWidth(width)
        Dim capacityInfo As Bar_Capacity_Info
        If capacityId = ENUM_Beam_BarCapacity.BarCapacity_Free Then
            capacityInfo = Bar_Capacity_Free(CInt(Math.Floor(width)))
        Else
            capacityInfo = Bar_Capacity(capacityId)
        End If

        Dim source As IEnumerable(Of Integer)
        If bar Is Nothing Then
            source = capacityInfo.Main_Top_Quantity
        ElseIf bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP Then
            source = GetTopQuantitySource(capacityInfo, bar.Loc_ID)
        Else
            source = GetBottomQuantitySource(capacityInfo, bar.Loc_ID)
        End If
        Return source.Where(Function(value) value > 0).Distinct().OrderBy(Function(value) value).ToList()
    End Function

    ''' <summary>
    ''' Lấy giao các số lượng hợp lệ của nhiều thanh để trả những lựa chọn có thể áp dụng đồng thời cho cả nhóm.
    ''' </summary>
    Public Shared Function GetQuantityChoices(model As cSTR_RCB_INFO, bars As IEnumerable(Of cSTR_Beam_Bar_Info)) As List(Of Integer)
        If bars Is Nothing Then
            Return New List(Of Integer)()
        End If
        Dim result As List(Of Integer) = Nothing
        For Each bar As cSTR_Beam_Bar_Info In bars
            Dim barChoices As List(Of Integer) = GetQuantityChoices(model, bar)
            If result Is Nothing Then
                result = New List(Of Integer)(barChoices)
            Else
                result = result.Intersect(barChoices).OrderBy(Function(value) value).ToList()
            End If
        Next
        If result Is Nothing Then
            Return New List(Of Integer)()
        End If
        Return result
    End Function

    ''' <summary>
    ''' Kiểm tra số lượng theo bảng thiết lập sẵn; chế độ tùy chỉnh chấp nhận mọi số nguyên dương, không giới hạn theo bề rộng hoặc sức chứa.
    ''' </summary>
    Public Shared Function TryValidateQuantity(model As cSTR_RCB_INFO, bar As cSTR_Beam_Bar_Info, quantity As Integer, ByRef message As String) As Boolean
        message = ""
        Dim width As Decimal = GetControllingWidth(model, bar)
        If GetCapacityByWidth(width) = ENUM_Beam_BarCapacity.BarCapacity_Free Then
            If quantity > 0 Then Return True
            message = "Số lượng thép phải là số nguyên lớn hơn 0."
            Return False
        End If
        Dim choices As List(Of Integer) = GetQuantityChoices(model, bar)
        If choices.Contains(quantity) Then
            Return True
        End If
        Dim allowedText As String = If(choices.Count = 0, "không có", String.Join(", ", choices))
        message = "Số lượng " & quantity.ToString(CultureInfo.InvariantCulture)
        message &= " không phù hợp với bề rộng khống chế " & width.ToString("0.##", CultureInfo.InvariantCulture)
        message &= " mm. Số lượng hợp lệ: " & allowedText & "."
        Return False
    End Function

    ''' <summary>
    ''' Sửa số lượng thép chủ không phù hợp về lựa chọn nhỏ nhất và cập nhật kiểu bố trí theo bề rộng nhỏ nhất của dầm.
    ''' </summary>
    Public Shared Function NormalizeMainBars(model As cSTR_RCB_INFO) As Integer
        If model Is Nothing OrElse model.Design Is Nothing Then
            Return 0
        End If
        Dim changedCount As Integer = 0
        For Each bar As cSTR_Beam_Bar_Info In model.Design
            If bar Is Nothing OrElse bar.Loc_ID <> ENUM_Beam_Bar_Loc.I_BAR Then
                Continue For
            End If
            Dim choices As List(Of Integer) = GetQuantityChoices(model, bar)
            Dim quantityMessage As String = String.Empty
            If choices.Count = 0 OrElse TryValidateQuantity(model, bar, bar.Info.N, quantityMessage) Then
                Continue For
            End If
            bar.Info.N = choices.First()
            changedCount += 1
        Next
        Dim minimumWidth As Decimal = GetMinimumBeamWidth(model)
        If minimumWidth > 0 Then
            model.BarCapacity = GetCapacityByWidth(minimumWidth)
        End If
        Return changedCount
    End Function

    ''' <summary>
    ''' Chuẩn bị bản sao toàn dầm theo bảng số lượng mới: giữ số lượng hợp lệ, sửa số không hợp lệ về gợi ý đầu và giữ các mảnh đã bỏ.
    ''' Chỉ trả model khi mọi nhóm thép đều có lựa chọn phù hợp; không thay đổi dầm nguồn.
    ''' </summary>
    Public Shared Function Try_Apply_Quantity_Settings(model As cSTR_RCB_INFO, ByRef updated As cSTR_RCB_INFO, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        updated = Nothing
        If model Is Nothing OrElse model.List_Beam Is Nothing OrElse model.Design Is Nothing Then
            msg_error.Add("Không có dữ liệu dầm để áp dụng thiết lập số lượng cốt thép.")
            Return False
        End If

        Try
            Dim candidate = clsRCB_Project.Clone_Model(model)
            For Each bar As cSTR_Beam_Bar_Info In candidate.Design
                If bar IsNot Nothing AndAlso bar.Info Is Nothing Then
                    msg_error.Add("Thanh " & bar.id.ToString(CultureInfo.InvariantCulture) & " chưa có thông tin cốt thép.")
                End If
            Next
            If msg_error.Count > 0 Then Return False
            NormalizeMainBars(candidate)
            For Each span As cSTR_RCB_BEAM In candidate.List_Beam
                If span IsNot Nothing AndAlso span.Section IsNot Nothing AndAlso span.BarCapacity.HasValue Then
                    span.BarCapacity = GetCapacityByWidth(span.Section.B)
                End If
            Next
            For Each bar As cSTR_Beam_Bar_Info In candidate.Design
                If bar Is Nothing Then Continue For
                Dim choices = GetQuantityChoices(candidate, bar)
                If choices.Count = 0 Then
                    msg_error.Add("Thanh " & bar.id.ToString(CultureInfo.InvariantCulture) & " không có số lượng phù hợp trong thiết lập mới.")
                    Continue For
                End If
                Dim quantityMessage As String = String.Empty
                If Not TryValidateQuantity(candidate, bar, bar.Info.N, quantityMessage) Then
                    bar.Info.N = choices.First()
                End If
                If bar.PieceInfos Is Nothing Then Continue For
                For Each pieceInfo In bar.PieceInfos.Values
                    If pieceInfo Is Nothing OrElse pieceInfo.N = 0 Then Continue For
                    If Not TryValidateQuantity(candidate, bar, pieceInfo.N, quantityMessage) Then
                        pieceInfo.N = choices.First()
                    End If
                Next
            Next
            If msg_error.Count > 0 Then Return False
            updated = candidate
            Return True
        Catch ex As Exception
            msg_error.Add("Không áp dụng được thiết lập số lượng cốt thép: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Đếm các thanh gia cường có số lượng không phù hợp với bề rộng và quy tắc sức chứa hiện hành.
    ''' </summary>
    Public Shared Function CountInvalidAdditionalBars(model As cSTR_RCB_INFO) As Integer
        If model Is Nothing OrElse model.Design Is Nothing Then
            Return 0
        End If
        Dim invalidCount As Integer = 0
        For Each bar As cSTR_Beam_Bar_Info In model.Design
            If bar Is Nothing OrElse bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR Then
                Continue For
            End If
            Dim quantityMessage As String = String.Empty
            If Not TryValidateQuantity(model, bar, bar.Info.N, quantityMessage) Then
                invalidCount += 1
            End If
        Next
        Return invalidCount
    End Function

    ''' <summary>
    ''' Kiểm tra các thanh nháp M có còn sức chứa tại phạm vi bố trí hay không. Trả False và thông báo khi thép chủ I cùng lớp đã đạt số lượng tối đa theo bề rộng khống chế.
    ''' </summary>
    Public Shared Function TryValidateNewMiddleBars(model As cSTR_RCB_INFO, bars As IEnumerable(Of cSTR_Beam_Bar_Info), ByRef message As String) As Boolean
        message = ""
        If model Is Nothing OrElse model.Design Is Nothing OrElse bars Is Nothing Then
            Return True
        End If
        For Each bar As cSTR_Beam_Bar_Info In bars
            If bar Is Nothing OrElse bar.Loc_ID <> ENUM_Beam_Bar_Loc.M_BAR Then
                Continue For
            End If
            If IsMainBarCapacityFull(model, bar) Then
                message = "Đã đủ thép rồi và không bố trí thêm được thép tại vị trí này."
                Return False
            End If
        Next
        Return True
    End Function

    ''' <summary>
    ''' Tìm các thanh gia cường M lớp 1 cùng phía và giao với thép chủ I đang được đổi lên số lượng tối đa.
    ''' Chỉ trả kết quả khi số lượng mới khác số lượng hiện tại và bằng đúng mức tối đa của từng thanh chủ.
    ''' </summary>
    Public Shared Function GetMiddleBarsToRemoveAtMaximum(model As cSTR_RCB_INFO, mainBars As IEnumerable(Of cSTR_Beam_Bar_Info), newQuantity As Integer) As List(Of cSTR_Beam_Bar_Info)
        Dim result As New List(Of cSTR_Beam_Bar_Info)()
        If model Is Nothing OrElse model.Design Is Nothing OrElse mainBars Is Nothing OrElse newQuantity <= 0 Then
            Return result
        End If
        For Each mainBar As cSTR_Beam_Bar_Info In mainBars
            If mainBar Is Nothing OrElse mainBar.Info Is Nothing OrElse mainBar.Loc_ID <> ENUM_Beam_Bar_Loc.I_BAR OrElse mainBar.Info.N = newQuantity Then
                Continue For
            End If
            Dim choices As List(Of Integer) = GetQuantityChoices(model, mainBar)
            If choices.Count = 0 Then Continue For
            Dim maximumQuantity = choices.Max()
            Dim width = GetControllingWidth(model, mainBar)
            If GetCapacityByWidth(width) = ENUM_Beam_BarCapacity.BarCapacity_Free Then
                Continue For
            End If
            If newQuantity <> maximumQuantity Then
                Continue For
            End If
            For Each middleBar As cSTR_Beam_Bar_Info In model.Design
                If middleBar Is Nothing OrElse middleBar.Loc_ID <> ENUM_Beam_Bar_Loc.M_BAR OrElse middleBar.Layer_ID <> mainBar.Layer_ID Then
                    Continue For
                End If
                If BarsOverlap(model, mainBar, middleBar) AndAlso Not result.Contains(middleBar) Then
                    result.Add(middleBar)
                End If
            Next
        Next
        Return result
    End Function

#Region "Helper"
    ''' <summary>
    ''' Xác định thép chủ I cùng lớp giao với phạm vi thanh M đã đạt số lượng tối đa; vẫn cho phép thanh M khi chính bảng sức chứa lớp trên/dưới có khai báo số lượng M đang yêu cầu.
    ''' </summary>
    Private Shared Function IsMainBarCapacityFull(model As cSTR_RCB_INFO, middleBar As cSTR_Beam_Bar_Info) As Boolean
        Dim width As Decimal = GetControllingWidth(model, middleBar)
        If width <= 0 Then
            Return False
        End If
        Dim capacityInfo As Bar_Capacity_Info = GetCapacityInfo(width)
        Dim maximumQuantity As Integer
        If GetCapacityByWidth(width) = ENUM_Beam_BarCapacity.BarCapacity_Free Then
            Return False
        Else
            Dim middleQuantities As IEnumerable(Of Integer)
            If middleBar.Layer_ID = ENUM_Beam_Bar_Layer.TOP Then
                middleQuantities = capacityInfo.Add_Top_Loc1_Quantity
            Else
                middleQuantities = capacityInfo.Add_Bottom_Loc1_Quantity
            End If
            If middleBar.Info IsNot Nothing AndAlso middleQuantities IsNot Nothing AndAlso middleQuantities.Any(Function(value) value > 0 AndAlso value = middleBar.Info.N) Then
                Return False
            End If
            Dim mainQuantities As IEnumerable(Of Integer)
            If middleBar.Layer_ID = ENUM_Beam_Bar_Layer.TOP Then
                mainQuantities = capacityInfo.Main_Top_Quantity
            Else
                mainQuantities = capacityInfo.Main_Bottom_Quantity
            End If
            Dim validQuantities As List(Of Integer) = mainQuantities.Where(Function(value) value > 0).ToList()
            If validQuantities.Count = 0 Then Return False
            maximumQuantity = validQuantities.Max()
        End If
        For Each mainBar As cSTR_Beam_Bar_Info In model.Design
            If mainBar Is Nothing OrElse mainBar.Info Is Nothing OrElse mainBar.Layer_ID <> middleBar.Layer_ID OrElse mainBar.Loc_ID <> ENUM_Beam_Bar_Loc.I_BAR Then
                Continue For
            End If
            If BarsOverlap(model, mainBar, middleBar) AndAlso mainBar.Info.N >= maximumQuantity Then
                Return True
            End If
        Next
        Return False
    End Function

    ''' <summary>
    ''' Lấy cấu hình sức chứa theo bề rộng, dùng cấu hình tự do khi bề rộng được ánh xạ sang chế độ tùy chỉnh.
    ''' </summary>
    Private Shared Function GetCapacityInfo(width As Decimal) As Bar_Capacity_Info
        Dim capacityId As ENUM_Beam_BarCapacity = GetCapacityByWidth(width)
        If capacityId = ENUM_Beam_BarCapacity.BarCapacity_Free Then
            Return Bar_Capacity_Free(CInt(Math.Floor(width)))
        End If
        Return Bar_Capacity(capacityId)
    End Function

    ''' <summary>
    ''' Kiểm tra hai thanh có phạm vi dọc giao nhau; coi là giao nhau khi không đọc được tọa độ để tránh bỏ lọt thanh chủ khống chế.
    ''' </summary>
    Private Shared Function BarsOverlap(model As cSTR_RCB_INFO, firstBar As cSTR_Beam_Bar_Info, secondBar As cSTR_Beam_Bar_Info) As Boolean
        Dim firstStart As Decimal
        Dim firstEnd As Decimal
        Dim secondStart As Decimal
        Dim secondEnd As Decimal
        If Not TryGetNodeX(model, firstBar.SNode, firstStart) OrElse Not TryGetNodeX(model, firstBar.ENode, firstEnd) Then
            Return True
        End If
        If Not TryGetNodeX(model, secondBar.SNode, secondStart) OrElse Not TryGetNodeX(model, secondBar.ENode, secondEnd) Then
            Return True
        End If
        Dim overlapLength As Decimal = Math.Min(Math.Max(firstStart, firstEnd), Math.Max(secondStart, secondEnd)) - Math.Max(Math.Min(firstStart, firstEnd), Math.Min(secondStart, secondEnd))
        Return overlapLength > 0.001
    End Function

    ''' <summary>
    ''' Nạp cấu hình sức chứa một lần trước khi tra cứu nếu dữ liệu dùng chung chưa được khởi tạo.
    ''' </summary>
    Private Shared Sub EnsureSharedConfiguration()
        If _isSharedConfigurationLoaded Then
            Return
        End If
        RefreshSharedConfiguration()
    End Sub

    ''' <summary>
    ''' Chọn bảng số lượng thép trên cho thép chủ, gia cường M hoặc các lớp K và K3.
    ''' </summary>
    Private Shared Function GetTopQuantitySource(capacityInfo As Bar_Capacity_Info, location As ENUM_Beam_Bar_Loc) As IEnumerable(Of Integer)
        Select Case location
            Case ENUM_Beam_Bar_Loc.I_BAR
                Return capacityInfo.Main_Top_Quantity
            Case ENUM_Beam_Bar_Loc.M_BAR
                Return capacityInfo.Add_Top_Loc1_Quantity
            Case Else
                Return capacityInfo.Add_Top_Loc2_Quantity
        End Select
    End Function

    ''' <summary>
    ''' Chọn bảng số lượng thép dưới cho thép chủ, gia cường M hoặc các lớp K và K3.
    ''' </summary>
    Private Shared Function GetBottomQuantitySource(capacityInfo As Bar_Capacity_Info, location As ENUM_Beam_Bar_Loc) As IEnumerable(Of Integer)
        Select Case location
            Case ENUM_Beam_Bar_Loc.I_BAR
                Return capacityInfo.Main_Bottom_Quantity
            Case ENUM_Beam_Bar_Loc.M_BAR
                Return capacityInfo.Add_Bottom_Loc1_Quantity
            Case Else
                Return capacityInfo.Add_Bottom_Loc2_Quantity
        End Select
    End Function

    ''' <summary>
    ''' Tìm bề rộng tiết diện dương nhỏ nhất trong tuyến dầm; trả 0 khi không có tiết diện hợp lệ.
    ''' </summary>
    Private Shared Function GetMinimumBeamWidth(model As cSTR_RCB_INFO) As Decimal
        If model Is Nothing OrElse model.List_Beam Is Nothing Then
            Return 0
        End If
        Dim widths As List(Of Decimal) = model.List_Beam.
            Where(Function(span) span IsNot Nothing AndAlso span.Section IsNot Nothing AndAlso span.Section.B > 0).
            Select(Function(span) span.Section.B).
            ToList()
        If widths.Count = 0 Then
            Return 0
        End If
        Return widths.Min()
    End Function

    ''' <summary>
    ''' Đổi nút gối hoặc vị trí trong nhịp thành tọa độ dọc; trả thất bại nếu mô hình hay chỉ số nút không hợp lệ.
    ''' </summary>
    Private Shared Function TryGetNodeX(model As cSTR_RCB_INFO, node As cSTR_Beam_Bar_Node, ByRef x As Decimal) As Boolean
        x = 0
        If model Is Nothing OrElse node Is Nothing OrElse model.List_Beam Is Nothing Then
            Return False
        End If
        If node.IsSpanStation Then
            If node.SpanIndex < 0 OrElse node.SpanIndex >= model.List_Beam.Count Then
                Return False
            End If
            x = clsFunc_RCB.Get_Span_Start_X(model, node.SpanIndex) + node.Distance
            Return True
        End If
        If node.ID < 0 OrElse node.ID > model.List_Beam.Count Then
            Return False
        End If
        x = model.Return_Position_by_Point(node.ID)
        Return True
    End Function
#End Region
End Class
