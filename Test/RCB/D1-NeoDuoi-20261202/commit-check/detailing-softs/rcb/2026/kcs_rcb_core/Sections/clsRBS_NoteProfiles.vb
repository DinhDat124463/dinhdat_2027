Imports System.Globalization
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE

''' <summary>
''' Quản lý bộ kích thước ghi chú và quy tắc bố trí ghi chú mặt cắt trên dữ liệu bản vẽ độc lập.
''' </summary>
Public Class clsRBS_NoteProfiles
    ''' <summary>Phiên bản cấu hình theo chiều cao H, dùng B giả lập 300 mm.</summary>
    Public Const Preset_Set_Version As Integer = 3

    ''' <summary>Bề rộng giả lập để dựng mẫu và tra cấu hình theo H, đơn vị mm.</summary>
    Public Const Preview_Width As Decimal = 300D

    ''' <summary>Trả duy nhất bề rộng giả lập 300 mm của mẫu ghi chú.</summary>
    Public Shared Function Get_Widths() As List(Of Decimal)
        Return New List(Of Decimal) From {Preview_Width}
    End Function

    ''' <summary>Trả các chiều cao dầm được thiết lập ghi chú riêng, đơn vị mm.</summary>
    Public Shared Function Get_Heights() As List(Of Decimal)
        Return New List(Of Decimal) From {220D, 300D, 350D, 400D, 450D, 500D, 550D, 600D, 650D, 700D, 750D, 800D, 850D, 900D, 950D, 1000D}
    End Function

    ''' <summary>Tạo tên ổn định cho cặp bề rộng và chiều cao, không phụ thuộc ngôn ngữ hệ điều hành.</summary>
    Public Shared Function Get_Profile_Name(width As Decimal, height As Decimal) As String
        Return "B" & width.ToString("0", CultureInfo.InvariantCulture) & " × H" & height.ToString("0", CultureInfo.InvariantCulture)
    End Function

    ''' <summary>
    ''' Tạo cấu hình theo H tại B giả lập 300; tiếp nhận bố trí cũ cùng B/H trong bộ nhớ, chỉ lưu khi xác nhận.
    ''' </summary>
    Public Shared Function Prepare_Settings(source As cSTR_RBS_NoteSettingsFile) As cSTR_RBS_NoteSettingsFile
        Dim result As New cSTR_RBS_NoteSettingsFile()
        result.PresetSetVersion = Preset_Set_Version
        Dim allowLegacyRanges As Boolean = source.PresetSetVersion < 2
        For Each width As Decimal In Get_Widths()
            For Each height As Decimal In Get_Heights()
                Dim profile As New cSTR_RBS_NoteProfileData()
                profile.Name = Get_Profile_Name(width, height)
                profile.BMin = width
                profile.BMax = width
                profile.HMin = height
                profile.HMax = height
                Dim previous As cSTR_RBS_NoteProfileData = clsRBS_NoteSettingsStore.TryGetPlacementsForSection_Ex_Find_Profile(source, width, height, allowLegacyRanges)
                If previous IsNot Nothing Then
                    profile.Placements = clsRBS_NoteSettingsStore.ClonePlacements(previous.Placements)
                    If String.IsNullOrEmpty(result.SelectedProfileName) AndAlso previous.Name = source.SelectedProfileName Then
                        result.SelectedProfileName = profile.Name
                    End If
                End If
                result.Profiles.Add(profile)
            Next
        Next
        If String.IsNullOrEmpty(result.SelectedProfileName) Then
            result.SelectedProfileName = result.Profiles(0).Name
        End If
        Return result
    End Function

    ''' <summary>
    ''' Xếp các vòng liền kề sát nhau (tâm cách 2h), kiểm tra riêng khung chữ/vòng; trả True khi cần dựng lại đường dẫn.
    ''' Chỉ tự bố trí khi không chỉnh tay (fixedGroupId âm). Khi chỉnh tay, giữ nguyên các vị trí sau Shift_Note_Chain, không đẩy nhóm khác.
    ''' </summary>
    Public Shared Function Arrange_Notes(drawing As KCS_DrawingObjectData, placements As Dictionary(Of Integer, cSTR_RBS_NotePlacement), textHeight As Decimal, sectionHeight As Decimal, Optional fixedGroupId As Integer = -1, Optional reserveStirrups As Boolean = False) As Boolean
        If fixedGroupId >= 0 Then
            Return False
        End If
        Dim boundsByGroup As New Dictionary(Of Integer, System.Windows.Rect)()
        Dim glyphsByGroup As New Dictionary(Of Integer, List(Of System.Windows.Rect))()
        Dim circlesByGroup As New Dictionary(Of Integer, System.Windows.Rect)()
        For Each item As cSTR_DrawingObject In drawing
            If item.indentify_data Is Nothing Then
                Continue For
            End If
            Dim groupId As Integer = item.indentify_data.object_part_id
            If Not placements.ContainsKey(groupId) Then
                Continue For
            End If
            Dim isGlyph As Boolean = TypeOf item Is cSTR_DrawingCircle AndAlso item.layer = ENUM_DrawingObjectLayer.SOTHEP_CIRCLE
            If TypeOf item Is cSTR_DrawingText AndAlso item.layer = ENUM_DrawingObjectLayer.SOTHEP_TEXT Then
                isGlyph = DirectCast(item, cSTR_DrawingText).vAlign = ENUM_TextVAlign.Baseline
            End If
            If Not isGlyph Then
                Continue For
            End If
            Dim bounds As System.Windows.Rect = item.Get_Bounds()
            If bounds.IsEmpty Then
                Continue For
            End If
            If Not glyphsByGroup.ContainsKey(groupId) Then
                glyphsByGroup.Add(groupId, New List(Of System.Windows.Rect)())
            End If
            glyphsByGroup(groupId).Add(bounds)
            If TypeOf item Is cSTR_DrawingCircle Then
                circlesByGroup(groupId) = bounds
            End If
            If boundsByGroup.ContainsKey(groupId) Then
                bounds.Union(boundsByGroup(groupId))
            End If
            boundsByGroup(groupId) = bounds
        Next

        Dim prioritizedGroups = boundsByGroup.OrderByDescending(Function(item) item.Key = fixedGroupId)
        Dim stirrupPriority = prioritizedGroups.ThenByDescending(Function(item) reserveStirrups AndAlso (item.Key = 1 OrElse item.Key = 2))
        Dim orderedGroups = stirrupPriority.ThenByDescending(Function(item) item.Value.Bottom).ThenBy(Function(item) item.Key).ToList()
        Dim reserved As New List(Of System.Windows.Rect)()
        Dim changed As Boolean = False
        Dim lastOriginalCircles As New Dictionary(Of Double, System.Windows.Rect)()
        Dim lastPlacedCircles As New Dictionary(Of Double, System.Windows.Rect)()
        Dim middleRowCount As Integer = Math.Max(1, CInt(Math.Floor(sectionHeight / textHeight)))
        For Each group In orderedGroups
            Dim glyphs As List(Of System.Windows.Rect) = glyphsByGroup(group.Key)
            Dim shiftRows As Integer = 0
            Dim circle As System.Windows.Rect = System.Windows.Rect.Empty
            If circlesByGroup.ContainsKey(group.Key) Then
                circle = circlesByGroup(group.Key)
            End If
            If fixedGroupId < 0 AndAlso Not (reserveStirrups AndAlso (group.Key = 1 OrElse group.Key = 2)) AndAlso Not circle.IsEmpty AndAlso lastOriginalCircles.ContainsKey(circle.X) Then
                Dim previousOriginal As System.Windows.Rect = lastOriginalCircles(circle.X)
                Dim originalDistance As Double = previousOriginal.Y - circle.Y
                If originalDistance > 0 AndAlso originalDistance <= 3.01D * textHeight Then
                    Dim previousPlaced As System.Windows.Rect = lastPlacedCircles(circle.X)
                    Dim desiredY As Double = previousPlaced.Y - 2D * textHeight
                    shiftRows = CInt(Math.Round((circle.Y - desiredY) / CDbl(textHeight)))
                End If
            End If
            For Each occupied As System.Windows.Rect In reserved.OrderByDescending(Function(item) item.Bottom)
                For Each originalGlyph As System.Windows.Rect In glyphs
                    Dim candidate As System.Windows.Rect = originalGlyph
                    candidate.Offset(0, -shiftRows * CDbl(textHeight))
                    If candidate.Right <= occupied.Left OrElse candidate.Left >= occupied.Right Then
                        Continue For
                    End If
                    Dim intersection As System.Windows.Rect = System.Windows.Rect.Intersect(candidate, occupied)
                    If intersection.IsEmpty OrElse intersection.Width <= 0.001 OrElse intersection.Height <= 0.001 Then
                        Continue For
                    End If
                    Dim requiredRows As Integer = CInt(Math.Ceiling((candidate.Bottom - occupied.Top - 0.001) / CDbl(textHeight)))
                    shiftRows += requiredRows
                Next
            Next
            For Each originalGlyph As System.Windows.Rect In glyphs
                Dim placedGlyph As System.Windows.Rect = originalGlyph
                placedGlyph.Offset(0, -shiftRows * CDbl(textHeight))
                reserved.Add(placedGlyph)
            Next
            If Not circle.IsEmpty Then
                lastOriginalCircles(circle.X) = circle
                Dim placedCircle As System.Windows.Rect = circle
                placedCircle.Offset(0, -shiftRows * CDbl(textHeight))
                lastPlacedCircles(circle.X) = placedCircle
            End If
            If shiftRows = 0 Then
                Continue For
            End If
            Dim placement As cSTR_RBS_NotePlacement = placements(group.Key)
            Dim globalRow As Integer = placement.RowIndex
            If placement.Zone = ENUM_RBS_NoteZone.Middle Then
                globalRow += 9
            ElseIf placement.Zone = ENUM_RBS_NoteZone.Bottom Then
                globalRow += 9 + middleRowCount
            End If
            globalRow += shiftRows
            If globalRow <= 9 Then
                placement.Zone = ENUM_RBS_NoteZone.Top
                placement.RowIndex = globalRow
            ElseIf globalRow <= 9 + middleRowCount Then
                placement.Zone = ENUM_RBS_NoteZone.Middle
                placement.RowIndex = globalRow - 9
            Else
                placement.Zone = ENUM_RBS_NoteZone.Bottom
                placement.RowIndex = globalRow - 9 - middleRowCount
            End If
            changed = True
        Next
        Return changed
    End Function

    ''' <summary>
    ''' Chỉ dịch chuỗi các lớp thép chính (nhóm 3–10) cùng phía và hướng đường dẫn; đai, chống phình và con kê di chuyển độc lập.
    ''' Chỉ nối các vòng sát nhau (tâm cách tối đa 2h) cùng cột và hướng; ngắt chuỗi tại khoảng trống/đổi hướng, không ghép ghi chú vừa đổi hướng.
    ''' </summary>
    Public Shared Sub Shift_Note_Chain(drawing As KCS_DrawingObjectData, placements As Dictionary(Of Integer, cSTR_RBS_NotePlacement), selectedId As Integer, previousPlacement As cSTR_RBS_NotePlacement, sectionHeight As Decimal, textHeight As Decimal)
        If selectedId < 3 OrElse selectedId > 10 OrElse Not placements.ContainsKey(selectedId) Then
            Return
        End If
        Dim currentPlacement As cSTR_RBS_NotePlacement = placements(selectedId)
        If currentPlacement.Side <> previousPlacement.Side OrElse currentPlacement.ColumnDistanceFactor <> previousPlacement.ColumnDistanceFactor Then
            Return
        End If
        Dim middleRows As Integer = Math.Max(1, CInt(Math.Floor(sectionHeight / textHeight)))
        Dim previousRow As Integer = Shift_Note_Chain_Ex_Global_Row(previousPlacement, middleRows)
        Dim currentRow As Integer = Shift_Note_Chain_Ex_Global_Row(currentPlacement, middleRows)
        Dim deltaRows As Integer = currentRow - previousRow
        If deltaRows = 0 Then
            Return
        End If
        Dim centres As New Dictionary(Of Integer, Decimal)()
        For Each item As cSTR_DrawingObject In drawing
            If TypeOf item Is cSTR_DrawingCircle AndAlso item.layer = ENUM_DrawingObjectLayer.SOTHEP_CIRCLE AndAlso item.indentify_data IsNot Nothing Then
                Dim bounds As System.Windows.Rect = item.Get_Bounds()
                centres(item.indentify_data.object_part_id) = CDec(bounds.Y + bounds.Height / 2D)
            End If
        Next
        If Not centres.ContainsKey(selectedId) Then
            Return
        End If
        Dim direction As Integer = Shift_Note_Chain_Ex_Direction(drawing, selectedId, centres(selectedId))
        If direction = 0 Then
            Return
        End If
        Dim verticalOffset As Decimal = -deltaRows * textHeight
        If Shift_Note_Chain_Ex_Direction(drawing, selectedId, centres(selectedId), verticalOffset) <> direction Then
            Return
        End If
        Dim previousY As Decimal = centres(selectedId)
        Dim orderedCentres = centres.OrderBy(Function(item) Math.Abs(item.Value - centres(selectedId))).ThenBy(Function(item) item.Key).ToList()
        For Each entry In orderedCentres
            If entry.Key < 3 OrElse entry.Key > 10 OrElse entry.Key = selectedId OrElse Not placements.ContainsKey(entry.Key) Then
                Continue For
            End If
            Dim placement As cSTR_RBS_NotePlacement = placements(entry.Key)
            If placement.Side <> previousPlacement.Side OrElse placement.ColumnDistanceFactor <> previousPlacement.ColumnDistanceFactor Then
                Continue For
            End If
            If (entry.Value - centres(selectedId)) * direction <= 0.001D Then
                Continue For
            End If
            If Math.Abs(entry.Value - previousY) > 2D * textHeight + 0.001D Then
                Exit For
            End If
            If Shift_Note_Chain_Ex_Direction(drawing, entry.Key, entry.Value) <> direction Then
                Exit For
            End If
            If Shift_Note_Chain_Ex_Direction(drawing, entry.Key, entry.Value, verticalOffset) <> direction Then
                Exit For
            End If
            previousY = entry.Value
            Dim movedRow As Integer = Math.Max(1, Shift_Note_Chain_Ex_Global_Row(placement, middleRows) + deltaRows)
            If movedRow <= 9 Then
                placement.Zone = ENUM_RBS_NoteZone.Top
                placement.RowIndex = movedRow
            ElseIf movedRow <= 9 + middleRows Then
                placement.Zone = ENUM_RBS_NoteZone.Middle
                placement.RowIndex = movedRow - 9
            Else
                placement.Zone = ENUM_RBS_NoteZone.Bottom
                placement.RowIndex = movedRow - 9 - middleRows
            End If
        Next
    End Sub

    ''' <summary>Đổi vùng/dòng của vị trí ghi chú thành dòng liên tục để tính cùng một lượng dịch.</summary>
    Friend Shared Function Shift_Note_Chain_Ex_Global_Row(placement As cSTR_RBS_NotePlacement, middleRows As Integer) As Integer
        If placement.Zone = ENUM_RBS_NoteZone.Top Then
            Return placement.RowIndex
        End If
        If placement.Zone = ENUM_RBS_NoteZone.Middle Then
            Return 9 + placement.RowIndex
        End If
        Return 9 + middleRows + placement.RowIndex
    End Function

    ''' <summary>Đọc hướng lên/xuống của nhánh chỉ kết thúc tại dòng ghi chú; đường ngang có hướng 0.</summary>
    Friend Shared Function Shift_Note_Chain_Ex_Direction(drawing As KCS_DrawingObjectData, groupId As Integer, noteY As Decimal, Optional verticalOffset As Decimal = 0D) As Integer
        For Each item As cSTR_DrawingObject In drawing
            If item.indentify_data Is Nothing OrElse item.indentify_data.object_part_id <> groupId OrElse Not TypeOf item Is cSTR_DrawingPolyline Then
                Continue For
            End If
            Dim points As List(Of cSTR_Point) = DirectCast(item, cSTR_DrawingPolyline).points
            If points.Count < 2 OrElse Math.Abs(points.Last().Y - noteY) > 0.001D Then
                Continue For
            End If
            Dim difference As Decimal = noteY - points(0).Y
            If Math.Abs(difference) > 0.001D Then
                Return Math.Sign(difference + verticalOffset)
            End If
        Next
        Return 0
    End Function

    ''' <summary>Đặt cặp ghi chú đai về giữa H khi mở view, giữ phía đặt và khoảng cách ngang; tâm cặp theo dòng gần nhất.</summary>
    Public Shared Sub Center_Stirrup_Notes(placements As Dictionary(Of Integer, cSTR_RBS_NotePlacement), height As Decimal, textHeight As Decimal)
        Dim firstRow As Integer = Math.Max(1, CInt(Math.Round(height / (2D * textHeight) + 0.2D)))
        For Each groupId As Integer In New Integer() {1, 2}
            If Not placements.ContainsKey(groupId) Then
                Continue For
            End If
            Dim placement As cSTR_RBS_NotePlacement = placements(groupId)
            placement.Zone = ENUM_RBS_NoteZone.Middle
            placement.RowIndex = firstRow
            If groupId = 2 Then
                placement.RowIndex += 2
            End If
        Next
    End Sub

    ''' <summary>Dựng mặt cắt mẫu cho View thiết lập ghi chú RBS.</summary>
    Public Shared Function Create_Preview_Section(width As Decimal, height As Decimal) As cSTR_RBS_Section_Info
        Dim model As New cSTR_RCB_INFO()
        Dim span As New cSTR_RCB_BEAM()
        span.Length = 1000D
        span.Section = New cSTR_RCB_Section_Info()
        span.Section.B = width
        span.Section.H = height
        model.List_Beam.Add(span)

        Dim info As New cSTR_RBS_Section_Info()
        info.SectionCount = 2
        info.Section.B = width
        info.Section.H = height
        info.Section.Dx = width / 2D
        info.BarCapacity = clsRCB_BarCapacity.GetCapacityByWidth(width)
        info.DrawingConfig.DrawScale = 25D
        clsRCB_SectionLayout.Apply_Typical_Rebar_Config(info)
        info.Stirrup.HasAdditional = True
        info.Stirrup.Additional.Spacing1 = 600
        info.Stirrup.Additional.Spacing2 = 600
        info.Slab.Left.IsEnabled = True
        info.Slab.Left.Thickness = 120D
        info.Slab.Right.IsEnabled = True
        info.Slab.Right.Thickness = 120D

        info.Rebar.TopLayers.Add(Create_Preview_Section_Ex_Layer(model, ENUM_Beam_Bar_Layer.TOP, ENUM_Beam_Bar_Loc.I_BAR, 18))
        info.Rebar.TopLayers.Add(Create_Preview_Section_Ex_Layer(model, ENUM_Beam_Bar_Layer.TOP, ENUM_Beam_Bar_Loc.K_BAR, 16))
        info.Rebar.TopLayers.Add(Create_Preview_Section_Ex_Layer(model, ENUM_Beam_Bar_Layer.TOP, ENUM_Beam_Bar_Loc.K3_BAR, 14))
        info.Rebar.BottomLayers.Add(Create_Preview_Section_Ex_Layer(model, ENUM_Beam_Bar_Layer.BOTTOM, ENUM_Beam_Bar_Loc.I_BAR, 18))
        info.Rebar.BottomLayers.Add(Create_Preview_Section_Ex_Layer(model, ENUM_Beam_Bar_Layer.BOTTOM, ENUM_Beam_Bar_Loc.K_BAR, 16))
        info.Rebar.BottomLayers.Add(Create_Preview_Section_Ex_Layer(model, ENUM_Beam_Bar_Layer.BOTTOM, ENUM_Beam_Bar_Loc.K3_BAR, 14))
        info.Rebar.TopM = Create_Preview_Section_Ex_Layer(model, ENUM_Beam_Bar_Layer.TOP, ENUM_Beam_Bar_Loc.M_BAR, 16)
        info.Rebar.BottomM = Create_Preview_Section_Ex_Layer(model, ENUM_Beam_Bar_Layer.BOTTOM, ENUM_Beam_Bar_Loc.M_BAR, 16)
        For layerIndex As Integer = 1 To 2
            If Not Can_Place_Bar_Layer(info, layerIndex) Then
                info.Rebar.TopLayers(layerIndex).IsEnabled = False
                info.Rebar.BottomLayers(layerIndex).IsEnabled = False
            End If
        Next
        info.MainBottomBarQuantity = info.Rebar.BottomM.Quantity
        Return info
    End Function

    ''' <summary>
    ''' Tra số thanh nhỏ nhất được phép của từng lớp từ dịch vụ sức chứa; tắt lớp không có lựa chọn hợp lệ.
    ''' </summary>
    Private Shared Function Create_Preview_Section_Ex_Layer(model As cSTR_RCB_INFO, layer As ENUM_Beam_Bar_Layer, location As ENUM_Beam_Bar_Loc, diameter As Integer) As cSTR_RBS_RebarLayerInfo
        Dim bar As New cSTR_Beam_Bar_Info()
        bar.Layer_ID = layer
        bar.Loc_ID = location
        Dim quantities As List(Of Integer) = clsRCB_BarCapacity.GetQuantityChoices(model, bar)
        Dim result As New cSTR_RBS_RebarLayerInfo()
        result.Diameter = diameter
        If quantities.Count > 0 Then
            result.IsEnabled = True
            result.Quantity = quantities(0)
        End If
        Return result
    End Function
End Class
