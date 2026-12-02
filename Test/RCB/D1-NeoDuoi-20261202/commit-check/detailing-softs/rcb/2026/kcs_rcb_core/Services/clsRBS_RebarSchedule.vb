Imports System.Globalization
Imports System.Linq
Imports kcs_common.KCS_CTK_FileService
Imports kcs_common.clsSYS_TYPE

''' <summary>Thu CTK RBS từ đúng các mặt cắt đã cấp số; giữ công thức RCB Net cũ, K3 dùng chung công thức K, không sửa đầu vào.</summary>
Public NotInheritable Class clsRBS_RebarSchedule
    ''' <summary>Chiều dài nối hai đầu thép cấu tạo trên theo mặc định RCB Net, mm mỗi đầu.</summary>
    Private Const TypicalTopOverlap As Decimal = 400D
    ''' <summary>Chiều dài tối thiểu khi làm tròn thanh tăng cường, đúng mặc định Round_50 cũ, mm.</summary>
    Private Const MinimumAdditionalLength As Decimal = 150D
    ''' <summary>Thu mỗi nhóm nguồn một lần cho cả cấu kiện; số thanh là SL/CK, chiều dài mm chưa nhân hệ số render.</summary>
    Public Shared Function Try_Collect(sections As List(Of cSTR_RBS_Section_Info), ByRef rows As List(Of cSTR_CTK_Info), msg_error As List(Of String)) As Boolean
        SyncLock clsFunc_RCB.Render_Lock
            Return Try_Collect_Ex_Rows(sections, rows, msg_error)
        End SyncLock
    End Function

    ''' <summary>Thực hiện thu dữ liệu trong khóa render chung vì adapter vị trí đai dùng ngữ cảnh mặt cắt tạm.</summary>
    Private Shared Function Try_Collect_Ex_Rows(sections As List(Of cSTR_RBS_Section_Info), ByRef rows As List(Of cSTR_CTK_Info), msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        rows = Nothing
        If sections Is Nothing OrElse sections.Count = 0 Then
            msg_error.Add("Chưa có mặt cắt đã cấp số để thống kê RBS.")
            Return False
        End If
        Try
            Dim candidate As New List(Of cSTR_CTK_Info)()
            Dim seen As New HashSet(Of String)(StringComparer.Ordinal)
            Dim first = sections(0)
            If first.Length <= 2D * first.DrawingConfig.ConcreteCover OrElse first.Quantity <= 0 Then
                Throw New InvalidOperationException("Chiều dài dầm phải lớn hơn hai lớp bảo vệ và số lượng cấu kiện phải dương.")
            End If
            For Each section In sections
                For Each isTop In New Boolean() {False, True}
                    Dim layers = section.Rebar.BottomLayers
                    Dim middle = section.Rebar.BottomM
                    If isTop Then
                        layers = section.Rebar.TopLayers
                        middle = section.Rebar.TopM
                    End If
                    For index As Integer = 0 To layers.Count - 1
                        Try_Collect_Ex_Longitudinal(section, layers(index), isTop, index, seen, candidate)
                    Next
                    Try_Collect_Ex_Longitudinal(section, middle, isTop, -1, seen, candidate)
                Next
                Dim typicalMark = section.DrawingConfig.TypicalTopLabel
                If Not String.IsNullOrWhiteSpace(typicalMark) AndAlso seen.Add(typicalMark) Then
                    Dim length As Decimal = section.Length - 2D * Try_Collect_Ex_Round_50(section.Length / 3D) + 2D * TypicalTopOverlap
                    Try_Collect_Ex_Add(candidate, typicalMark, 1, section.DrawingConfig.TypicalTopDiameter, 2, 0, length)
                End If
            Next
            Try_Collect_Ex_Stirrups(first, candidate, msg_error)
            If msg_error.Count > 0 Then Return False
            Dim sideCount = molFunc_RBS.Get_Middle_Bar_Count(first)
            If sideCount > 0 Then
                Dim config = first.DrawingConfig
                Try_Collect_Ex_Add(candidate, config.MiddleBarLabel, 1, config.MiddleBarDiameter, 2 * sideCount, 0, first.Length - 100D)
                Dim count As Integer = sideCount * (CInt(Math.Floor(first.Length / config.MiddleStirrupSpacing)) + 1)
                Try_Collect_Ex_Add(candidate, config.MiddleStirrupLabel, 3, config.MiddleStirrupDiameter, count, 0, first.Section.B - 2D * config.ConcreteCover)
            End If
            Dim conkeCount As Integer = 0
            Dim conkeMark As String = Nothing
            For Each isTop In New Boolean() {True, False}
                For Each section In sections
                    Dim config = section.DrawingConfig
                    If String.IsNullOrWhiteSpace(config.HungBarLabel) Then Continue For
                    Dim roles = molFunc_RBS.Collect_Visible_Mark_Groups(section)
                    Dim role As Integer = RBS_NoteGroup_HungBarBottom
                    If isTop Then role = RBS_NoteGroup_HungBarTop
                    If Not roles.Contains(role) Then Continue For
                    Dim occupiedLength As Decimal = section.Length
                    If isTop Then occupiedLength /= 3D
                    conkeCount += CInt(Math.Floor(occupiedLength / config.HungBarSpacing)) + 1
                    conkeMark = config.HungBarLabel
                    Exit For
                Next
            Next
            If conkeCount > 0 Then
                Dim shape As Integer = 1
                If first.DrawingConfig.HungBarAsStirrup Then shape = 3
                Try_Collect_Ex_Add(candidate, conkeMark, shape, first.DrawingConfig.HungBarDiameter, conkeCount, 0, first.Section.B - 2D * first.DrawingConfig.ConcreteCover)
            End If
            rows = candidate.OrderBy(Function(row) Integer.Parse(row.label, CultureInfo.InvariantCulture)).ToList()
            Return True
        Catch ex As Exception
            msg_error.Add("Không thu được thống kê RBS: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Tính thép chính/M/K/K3 từ nhãn thực; K và K3 đi cùng nhánh, giữ đường kính và số thanh riêng của lớp.</summary>
    Private Shared Sub Try_Collect_Ex_Longitudinal(info As cSTR_RBS_Section_Info, layer As cSTR_RBS_RebarLayerInfo, isTop As Boolean, index As Integer, seen As HashSet(Of String), rows As List(Of cSTR_CTK_Info))
        If layer Is Nothing OrElse String.IsNullOrWhiteSpace(layer.Label) Then Return
        If Not seen.Add(layer.Label) Then Return
        Dim cover = info.DrawingConfig.ConcreteCover
        Dim leg As Decimal = info.Section.H - 2D * cover
        Dim length As Decimal = info.Length - 2D * cover
        Dim count As Integer = layer.Quantity
        Dim shape As Integer = 1
        If isTop Then
            If index = 0 OrElse info.SectionCount = 1 Then
                shape = 8
            Else
                shape = 5
                count *= 2
                Dim divisor As Decimal = 3D
                If index > 0 AndAlso info.Rebar.TopM IsNot Nothing AndAlso info.Rebar.TopM.IsEnabled AndAlso info.Rebar.TopM.Quantity > 0 Then divisor = 4D
                length = Try_Collect_Ex_Round_50(info.Length / divisor)
            End If
        ElseIf index = 0 Then
            If info.IsFoundationBeam Then shape = 8
        ElseIf info.SectionCount = 1 Then
            ' Nhánh K một mặt cắt của RCB Net dùng neo móc bằng chiều cao dầm mặc định, kể cả khi không bật dầm móng.
            shape = 8
        Else
            Dim divisor As Decimal = 7D
            If index = -1 Then divisor = 8D
            length = Try_Collect_Ex_Round_50(info.Length * (1D - 2D / divisor))
        End If
        Dim firstLeg As Decimal = 0D
        Dim lastLeg As Decimal = 0D
        If shape = 5 OrElse shape = 8 Then firstLeg = leg
        If shape = 8 Then lastLeg = leg
        Try_Collect_Ex_Add(rows, layer.Label, shape, layer.Diameter, count, firstLeg, length, lastLeg)
    End Sub

    ''' <summary>Làm tròn 50 mm theo Math.Round và chiều dài tối thiểu 150 mm, đúng mặc định Round_50 của RCB Net.</summary>
    Private Shared Function Try_Collect_Ex_Round_50(length As Decimal) As Decimal
        Return Math.Max(MinimumAdditionalLength, Math.Round(length / 50D, 0, MidpointRounding.ToEven) * 50D)
    End Function

    ''' <summary>Thu đai theo quy ước số lượng cũ; kích thước đai kép/lồng lấy vị trí từ lõi mặt cắt hiện có, không tính lại thuật toán chọn thanh.</summary>
    Private Shared Sub Try_Collect_Ex_Stirrups(info As cSTR_RBS_Section_Info, rows As List(Of cSTR_CTK_Info), msg_error As List(Of String))
        Dim cover = info.DrawingConfig.ConcreteCover
        Dim width As Decimal = info.Section.B - 2D * cover
        Dim height As Decimal = info.Section.H - 2D * cover
        Dim main = info.Stirrup.Main
        If main.Spacing1 <= 0 OrElse main.Spacing2 <= 0 Then Throw New InvalidOperationException("Bước đai chính phải dương.")
        Dim stationCount As Integer = CInt(Math.Round(info.Length / main.Spacing1))
        If info.SectionCount = 2 Then stationCount = CInt(2D * Math.Round(info.Length / 4D / main.Spacing1) + Math.Round(info.Length / 2D / main.Spacing2))
        Dim mainCount As Integer = stationCount
        Dim mainWidth As Decimal = width
        If main.Type = ENUM_Beam_Stirrup_Shape_Type.Dai_Kep Then
            Dim overlap = molFunc_RBS.Get_Stirrup_Overlap_Positions(info, msg_error)
            If msg_error.Count > 0 Then Return
            mainWidth = Math.Round(width * overlap(1) / 10D, 0, MidpointRounding.ToEven) * 10D + 20D
            mainCount *= 2
        End If
        Dim mainShape As Integer = 13
        If main.Type = ENUM_Beam_Stirrup_Shape_Type.Dai_Moc OrElse main.Type = ENUM_Beam_Stirrup_Shape_Type.Dai_1Nhanh Then mainShape = 3
        If mainShape = 3 Then mainWidth = 0D
        Try_Collect_Ex_Add(rows, main.Label, mainShape, main.Diameter, mainCount, mainWidth, height)
        If Not info.Stirrup.HasAdditional Then Return
        Dim additional = info.Stirrup.Additional
        If additional.Spacing1 <= 0 Then Throw New InvalidOperationException("Bước đai bổ sung phải dương.")
        Dim followsMain As Boolean = additional.Spacing1 = main.Spacing1 AndAlso additional.Spacing2 = main.Spacing2
        If info.Stirrup.AdditionalFollowsMain.HasValue Then followsMain = info.Stirrup.AdditionalFollowsMain.Value
        Dim count As Integer = CInt(Math.Round(info.Length / additional.Spacing1))
        If followsMain Then count = mainCount
        Dim factor As Integer = 1
        If info.BarCapacity = ENUM_Beam_BarCapacity.BarCapacity_Free Then
            factor = additional.Quantity
        ElseIf info.BarCapacity <> ENUM_Beam_BarCapacity.BarCapacity_5Thanh_Loai2 AndAlso additional.Type = ENUM_Beam_Stirrup_Shape_Type.Dai_Moc Then
            factor = 2
        End If
        If additional.Type = ENUM_Beam_Stirrup_Shape_Type.Dai_Kep Then factor *= 2
        count *= factor
        Dim shape As Integer = 13
        Dim additionalWidth As Decimal = 0D
        If additional.Type = ENUM_Beam_Stirrup_Shape_Type.Dai_Moc OrElse additional.Type = ENUM_Beam_Stirrup_Shape_Type.Dai_1Nhanh Then
            shape = 3
        Else
            Dim positions = molFunc_RBS.Get_Additional_Stirrup_Positions(info, additional.Quantity, additional.Type = ENUM_Beam_Stirrup_Shape_Type.Dai_Kep, msg_error)
            If msg_error.Count > 0 Then Return
            Dim selected = positions(0)
            additionalWidth = Math.Round(width * (selected(1) - selected(0)) / 10D, 0, MidpointRounding.ToEven) * 10D + 20D
            If additional.Type = ENUM_Beam_Stirrup_Shape_Type.Dai_LongChuU Then shape = 12
        End If
        Try_Collect_Ex_Add(rows, additional.Label, shape, additional.Diameter, count, additionalWidth, height)
    End Sub

    ''' <summary>Tạo dòng CTK chuẩn, tính móc bằng API dùng chung và từ chối dữ liệu thiếu/không dương; không tự cấp số hoặc gộp K với K3.</summary>
    Private Shared Sub Try_Collect_Ex_Add(rows As List(Of cSTR_CTK_Info), mark As String, shape As Integer, diameter As Integer, count As Integer, firstLeg As Decimal, length As Decimal, Optional lastLeg As Decimal = 0D)
        Dim row As New cSTR_CTK_Info With {.DataType = ENUM_ThongKe_DataType.Thong_Ke, .label = mark, .Type_ID = shape, .Fi = diameter, .SL = count, .L1 = CInt(firstLeg), .L2 = CInt(length), .L3 = CInt(lastLeg), .xData = "RBS_LEGACY_SCHEDULE"}
        If shape = 3 OrElse shape = 12 OrElse shape = 13 Then row.M = row.Cal_M()
        If String.IsNullOrWhiteSpace(mark) OrElse count <= 0 OrElse diameter <= 0 OrElse length <= 0 OrElse firstLeg < 0 OrElse lastLeg < 0 OrElse row.Get_SicmaL() <= 0 Then
            Throw New InvalidOperationException("Dòng CTK số " & mark & " có số lượng, đường kính hoặc chiều dài không hợp lệ.")
        End If
        row.id = rows.Count + 1
        rows.Add(row)
    End Sub
End Class
