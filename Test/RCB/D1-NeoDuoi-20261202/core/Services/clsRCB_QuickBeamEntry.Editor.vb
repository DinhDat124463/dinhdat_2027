Imports System.Globalization
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Tạo dữ liệu chín mẫu dầm nhập nhanh; hình học nguồn giữ tương thích Default/Type4/Roof, phần triển khai dùng công thức mẫu RCB_NET trong clsRCB_SimpleBeamLayout.</summary>
Partial Public Class clsRCB_QuickBeamEntry
    ''' <summary>Nạp thông số mẫu theo số Type 01–09 của RCB_Net; dùng DTO hiện có để cả view và bộ render dùng cùng hình học.</summary>
    Public Shared Function Try_Get_Simple_Beam_Input(typeId As Integer, beamName As String, floorLevel As String, ByRef input As cSTR_RCB_QuickBeamInput, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        input = Nothing
        If typeId < 1 OrElse typeId > 9 Then
            msg_error.Add("Loại dầm đơn giản phải từ Type 01 đến Type 09.")
            Return False
        End If
        Dim candidate As cSTR_RCB_QuickBeamInput
        If typeId = 1 OrElse typeId = 2 Then
            candidate = New cSTR_RCB_Type4QuickInput()
            candidate.SlopesDown = typeId = 1
        Else
            candidate = New cSTR_RCB_QuickBeamInput()
            Select Case typeId
                Case 3, 4, 5
                    candidate.IsRoof = True
                    If typeId = 4 Then
                        candidate.PeakPosition = 1500D
                        candidate.LeftRise = 400D
                        candidate.D1 = 1200D
                    ElseIf typeId = 5 Then
                        candidate.PeakPosition = 3500D
                        candidate.LeftRise = 1200D
                        candidate.D1 = 400D
                    End If
                Case 6, 7
                    candidate.SlopesDown = typeId = 7
                Case 8, 9
                    candidate.SlopesDown = typeId = 8
                    candidate.HorizontalLength = 1500D
            End Select
        End If
        candidate.Name = beamName
        Dim level As Decimal
        If floorLevel IsNot Nothing AndAlso Decimal.TryParse(floorLevel.Replace(",", "."), NumberStyles.Float, CultureInfo.InvariantCulture, level) Then
            candidate.Level = level
        End If
        input = candidate
        Return True
    End Function

    ''' <summary>Kiểm tra và tạo dầm mới cùng preview độc lập ở cao độ nhập, chưa áp dụng chênh lệch cao độ tầng.</summary>
    Public Shared Function Try_Create(input As cSTR_RCB_QuickBeamInput, ByRef result As cSTR_Beam, ByRef drawing As KCS_DrawingObjectData, msg_error As List(Of String), Optional type4Details As cSTR_RCB_Type4QuickInput = Nothing) As Boolean
        Return Try_Create(input, result, drawing, msg_error, type4Details, Nothing)
    End Function

    ''' <summary>Kiểm tra và dựng preview dầm nhập nhanh; khi sửa dầm hai mái, giữ Dx đã lưu nếu B giữ nguyên.</summary>
    Friend Shared Function Try_Create(input As cSTR_RCB_QuickBeamInput, ByRef result As cSTR_Beam, ByRef drawing As KCS_DrawingObjectData, msg_error As List(Of String), type4Details As cSTR_RCB_Type4QuickInput, sourceModel As cSTR_RCB_INFO) As Boolean
        msg_error.Clear()
        result = Nothing
        drawing = Nothing
        If input Is Nothing Then
            msg_error.Add("Chưa có thông số nhập nhanh dầm.")
            Return False
        End If
        If String.IsNullOrWhiteSpace(input.Name) Then msg_error.Add("Tên dầm không được để trống.")
        If input.Quantity <= 0 Then msg_error.Add("Số lượng dầm phải lớn hơn 0.")
        If input.Levels Is Nothing Then msg_error.Add("Chưa chọn mốc cao độ A hoặc B.")
        If input.B <= 0D OrElse input.H <= 0D Then msg_error.Add("B và H phải lớn hơn 0.")
        If input.C1 <= 0D OrElse input.C2 <= 0D Then msg_error.Add("C1 và C2 phải lớn hơn 0.")
        If input.L <= input.C1 + input.C2 Then msg_error.Add("L phải lớn hơn tổng bề rộng hai gối C1 + C2.")
        If input.D1 <= 0D Then msg_error.Add("D1 phải lớn hơn 0.")
        If input.IsRoof Then
            If type4Details IsNot Nothing Then msg_error.Add("Mẫu Type4 riêng không dùng đồng thời dạng hai mái.")
            If input.PeakPosition <= input.C1 OrElse input.PeakPosition >= input.L - input.C2 Then msg_error.Add("L1 vị trí đỉnh phải nằm giữa hai mép trong gối.")
            If input.LeftRise <= 0D Then msg_error.Add("D2 từ đỉnh tới đầu trái phải lớn hơn 0.")
        ElseIf type4Details IsNot Nothing Then
            If type4Details.L1 <= 0D OrElse type4Details.L2 <= 0D Then msg_error.Add("L1 và L2 phải lớn hơn 0.")
            If type4Details.L1 + type4Details.L2 >= input.L - input.C1 - input.C2 Then msg_error.Add("L1 + L2 phải chừa một đoạn ngang dương trước gối phải.")
        Else
            If input.HorizontalLength < 0D Then msg_error.Add("L1 không được âm; nhập 0 để giữ dầm xiên thẳng.")
            If input.HorizontalLength > 0D Then
                Dim highSupportWidth As Decimal = input.C2
                Dim lowSupportWidth As Decimal = input.C1
                If input.SlopesDown Then
                    highSupportWidth = input.C1
                    lowSupportWidth = input.C2
                End If
                If input.HorizontalLength <= highSupportWidth OrElse input.HorizontalLength >= input.L - lowSupportWidth Then
                    msg_error.Add("L1 phải lớn hơn bề rộng gối đầu cao và nhỏ hơn L trừ bề rộng gối đầu thấp, để còn đoạn ngang và đoạn xiên trong nhịp.")
                End If
            End If
        End If
        Dim topBar As cSTR_BAR_INFO = Try_Create_Ex_Read_Bar(input.TopBar, "Thép trên", False, msg_error)
        Dim bottomBar As cSTR_BAR_INFO = Try_Create_Ex_Read_Bar(input.BottomBar, "Thép dưới", False, msg_error)
        Dim stirrup As cSTR_BAR_INFO = Try_Create_Ex_Read_Bar(input.Stirrup, "Cốt đai", True, msg_error)
        If msg_error.Count > 0 Then Return False
        Try
            Dim delta As Decimal = input.D1
            If input.SlopesDown Then delta = -delta
            If input.IsRoof Then delta = input.LeftRise - input.D1
            Dim model As New cSTR_RCB_INFO()
            If sourceModel Is Nothing Then
                clsFunc_RCB.Apply_Detached_Bars_Default(model, SYS_Config_Settings)
            Else
                model.LevelLabelOffset = sourceModel.LevelLabelOffset
                model.DrawingScaleOverride = sourceModel.DrawingScaleOverride
                model.SectionDrawingScaleOverride = sourceModel.SectionDrawingScaleOverride
                model.ShowDetachedLongitudinalBars = sourceModel.ShowDetachedLongitudinalBars
                model.LongitudinalPresentationIsManual = sourceModel.LongitudinalPresentationIsManual
            End If
            model.BarCapacity = clsRCB_BarCapacity.GetCapacityByWidth(input.B)
            model.SoNhip = 1
            model.IsRoofBeam = input.IsRoof
            model.StandardRebarStationsVersion = 1
            If input.IsRoof Then
                model.QuickRoofLevels = New cSTR_RCB_QuickBeamLevels With {.ReferenceA = input.Levels.ReferenceA, .ReferenceC = input.Levels.ReferenceC, .ShowA = input.Levels.ShowA, .ShowB = input.Levels.ShowB, .ShowC = input.Levels.ShowC}
            ElseIf type4Details IsNot Nothing Then
                model.QuickType4Levels = New cSTR_RCB_Type4Levels With {.ReferenceA = input.Levels.ReferenceA, .ShowA = input.Levels.ShowA, .ShowB = input.Levels.ShowB}
            Else
                model.QuickSlopeLevels = New cSTR_RCB_QuickBeamLevels With {.ReferenceA = input.Levels.ReferenceA, .ShowA = input.Levels.ShowA, .ShowB = input.Levels.ShowB}
            End If
            Dim referenceOffset As Decimal = Math.Min(0D, delta)
            If input.Levels.ReferenceA Then referenceOffset = Math.Max(0D, delta)
            If input.IsRoof Then
                referenceOffset = delta
                If input.Levels.ReferenceA Then referenceOffset = input.LeftRise
                If input.Levels.ReferenceC Then referenceOffset = 0D
            End If
            Dim leftLevel As Decimal = input.Level - referenceOffset / 1000D
            model.Level = New List(Of String) From {leftLevel.ToString("0.000###", CultureInfo.InvariantCulture)}
            model.LabelAxit = New List(Of String) From {String.Empty, String.Empty}
            model.List_Support.Add(Try_Create_Ex_Create_Support(0, input.C1))
            model.List_Support.Add(Try_Create_Ex_Create_Support(1, input.C2))
            Dim span As New cSTR_RCB_BEAM()
            span.id = 1
            span.Length = input.L - (input.C1 + input.C2) / 2D
            span.Section = New cSTR_RCB_Section_Info With {.B = input.B, .H = input.H, .Dx = input.B / 2D}
            Dim sourceSection = sourceModel?.List_Beam?.FirstOrDefault()?.Section
            If sourceSection IsNot Nothing AndAlso sourceSection.B = input.B Then
                span.Section.Dx = sourceSection.Dx
            End If
            Dim sectionDistance As Decimal = span.Length / 2D
            Dim hasProfile As Boolean = type4Details IsNot Nothing OrElse input.HorizontalLength > 0D
            If input.IsRoof Then
                span.Type_Beam = ENUM_TYPE_NHANTHEP.Roof
                span.StartLevel = 0D
                span.EndLevel = delta
                span.RoofProfile = New cSTR_RCB_RoofProfile With {.PeakDistance = input.PeakPosition - input.C1, .Rise = input.LeftRise}
                sectionDistance = input.C1 / 2D + span.RoofProfile.PeakDistance / 2D
            ElseIf hasProfile Then
                Dim firstStation As Decimal
                Dim lastStation As Decimal
                If type4Details IsNot Nothing Then
                    firstStation = type4Details.L1
                    lastStation = type4Details.L1 + type4Details.L2
                    sectionDistance = input.C1 / 2D + type4Details.L1 / 2D
                Else
                    Dim clearLength As Decimal = input.L - input.C1 - input.C2
                    If input.SlopesDown Then
                        firstStation = input.HorizontalLength - input.C1
                        lastStation = clearLength
                        sectionDistance = input.C1 / 2D + firstStation / 2D
                    Else
                        firstStation = 0D
                        lastStation = clearLength - (input.HorizontalLength - input.C2)
                        sectionDistance = span.Length - input.C2 / 2D - (input.HorizontalLength - input.C2) / 2D
                    End If
                End If
                span.Type_Beam = ENUM_TYPE_NHANTHEP.Type4
                For Each profile As cSTR_RCB_Profile In span.List_Profile
                    profile.StartPoint = firstStation
                    profile.EndPoint = lastStation
                Next
                span.List_Profile(0).Top = delta
                span.List_Profile(1).Bottom = delta
            Else
                span.Type_Beam = ENUM_TYPE_NHANTHEP.Default
                span.StartLevel = 0D
                span.EndLevel = delta
            End If
            span.Slab.Left.IsEnabled = False
            span.Slab.Right.IsEnabled = False
            span.SectionStations.Add(New cSTR_RCB_Section_Station With {.id = 1, .Label = "1-1", .Distance = sectionDistance})
            span.StirrupSettings = New cSTR_RCB_StirrupSettings With {.Enabled = True, .Distribution = ENUM_Beam_Stirrup_PhanBo_Type.PhanBo_Deu, .Fi = stirrup.Fi, .SpacingSupport = stirrup.A, .SpacingMiddle = stirrup.A}
            model.List_Beam.Add(span)
            clsRCB_BarSelection.Ensure_Main_Bars(model)
            For Each bar As cSTR_Beam_Bar_Info In model.Design
                If bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP Then
                    bar.Info = topBar
                Else
                    bar.Info = bottomBar
                End If
            Next
            Dim zones As List(Of cSTR_RCB_Stirrup_Zone) = Nothing
            Dim zoneErrors As List(Of String) = Nothing
            If Not clsRCB_StirrupLayout.TryBuildZones(model, 0, span.StirrupSettings, zones, zoneErrors) Then
                msg_error.AddRange(zoneErrors)
                Return False
            End If
            span.StirrupZones = zones
            Dim candidate As New cSTR_Beam With {.Name = input.Name.Trim(), .Quantity = input.Quantity, .Model = model}
            Dim floor As New cSTR_Floor With {.Name = String.Empty, .Level = model.Level(0)}
            floor.Beams.Add(candidate)
            Dim renderErrors As List(Of String) = Nothing
            Dim rendered As KCS_DrawingObjectData = Nothing
            If Not clsRCB_PreviewRenderer.Try_Render(floor, rendered, renderErrors) Then
                msg_error.AddRange(renderErrors)
                Return False
            End If
            ' Preview dùng bản vẽ thật và bỏ hatch minh họa.
            drawing = New KCS_DrawingObjectData()
            For Each item As cSTR_DrawingObject In rendered
                If TypeOf item Is cSTR_DrawingHatch Then Continue For
                drawing.Add(item)
            Next
            result = candidate
            Return True
        Catch ex As Exception
            result = Nothing
            drawing = Nothing
            msg_error.Add("Không dựng được dầm nhập nhanh: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Đọc lại dầm hai mái của View nhập nhanh vào DTO độc lập; từ chối dữ liệu ngoài các ô nhập để không làm mất cấu tạo khi nhận sửa.</summary>
    Public Shared Function Try_Read_Roof(beam As cSTR_Beam, ByRef input As cSTR_RCB_QuickBeamInput, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        input = Nothing
        If beam Is Nothing OrElse beam.Model Is Nothing Then
            msg_error.Add("Chưa có dầm hai mái để sửa.")
            Return False
        End If
        Dim model As cSTR_RCB_INFO = beam.Model
        If model.List_Beam.Count <> 1 OrElse model.List_Support.Count <> 2 Then
            msg_error.Add("View hai mái chỉ nhận một nhịp với hai gối.")
            Return False
        End If
        Dim span As cSTR_RCB_BEAM = model.List_Beam(0)
        If span.Type_Beam <> ENUM_TYPE_NHANTHEP.Roof OrElse span.RoofProfile Is Nothing Then
            msg_error.Add("Dầm chưa có hình học hai mái.")
            Return False
        End If
        Dim top = model.Design.Where(Function(bar) bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP AndAlso bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR).ToList()
        Dim bottom = model.Design.Where(Function(bar) bar.Layer_ID = ENUM_Beam_Bar_Layer.BOTTOM AndAlso bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR).ToList()
        If model.IsFoundationBeam OrElse span.HasRetainedProfiles OrElse model.Design.Count <> 2 OrElse top.Count <> 1 OrElse bottom.Count <> 1 Then
            msg_error.Add("Dầm hai mái có cấu tạo ngoài phạm vi nhập nhanh; không ghi đè dữ liệu hiện có.")
            Return False
        End If
        For Each support As cSTR_RCB_SUPPORT In model.List_Support
            If support.type <> ENUM_BeamSupportType.COLUMN_TOP OrElse support.section.Dx <> support.section.B / 2D Then msg_error.Add("View hai mái yêu cầu gối cột mái tim giữa.")
        Next
        For Each bar As cSTR_Beam_Bar_Info In model.Design
            If bar.SNode.AnchorByManual OrElse bar.ENode.AnchorByManual OrElse bar.PieceInfos.Count > 0 OrElse bar.PieceAnchors?.Count > 0 OrElse bar.HiddenPieces.Count > 0 Then msg_error.Add("Dầm có neo hoặc mảnh thép chỉnh riêng; không ghi đè bằng View nhập nhanh.")
        Next
        Dim hasEditedNotes As Boolean = model.RebarNotePositions.Count > 0 OrElse model.RebarNoteLeftSides.Count > 0 OrElse model.DeletedRebarNoteRows?.Count > 0
        If hasEditedNotes OrElse span.SubPoints.Count > 0 OrElse span.Slab.Left.IsEnabled OrElse span.Slab.Right.IsEnabled Then msg_error.Add("Dầm có dữ liệu chỉnh riêng ngoài View nhập nhanh.")
        If span.StirrupSettings Is Nothing OrElse Not span.StirrupSettings.Enabled OrElse span.StirrupSettings.UseCustomZones OrElse span.StirrupSettings.HasAdditional OrElse span.StirrupSettings.Distribution <> ENUM_Beam_Stirrup_PhanBo_Type.PhanBo_Deu Then msg_error.Add("View hai mái chỉ nhận đai chính phân bố đều.")
        Dim baseLevel As Decimal
        If model.Level.Count <> 1 OrElse Not Decimal.TryParse(model.Level(0), NumberStyles.Float, CultureInfo.InvariantCulture, baseLevel) Then msg_error.Add("Cao độ dầm hai mái phải là một giá trị số theo mét.")
        If msg_error.Count > 0 Then Return False
        Dim result As New cSTR_RCB_QuickBeamInput()
        result.Name = beam.Name
        result.Quantity = beam.Quantity
        result.IsRoof = True
        result.B = span.Section.B
        result.H = span.Section.H
        result.C1 = model.List_Support(0).section.B
        result.C2 = model.List_Support(1).section.B
        result.L = span.Length + (result.C1 + result.C2) / 2D
        result.PeakPosition = result.C1 + span.RoofProfile.PeakDistance
        result.LeftRise = span.RoofProfile.Rise
        result.D1 = span.StartLevel + result.LeftRise - span.EndLevel
        result.TopBar = top(0).Info.Get_to_ShowText()
        result.BottomBar = bottom(0).Info.Get_to_ShowText()
        Dim stirrupInfo As New cSTR_BAR_INFO With {.Fi = span.StirrupSettings.Fi, .A = span.StirrupSettings.SpacingMiddle}
        result.Stirrup = stirrupInfo.Get_to_ShowText()
        If model.QuickRoofLevels IsNot Nothing Then result.Levels = kcs_common.clsFunc_JSON.JSON_Make_Copy(model.QuickRoofLevels)
        Dim referenceOffset As Decimal = span.EndLevel
        If result.Levels.ReferenceA Then referenceOffset = span.StartLevel + result.LeftRise
        If result.Levels.ReferenceC Then referenceOffset = span.StartLevel
        result.Level = baseLevel + referenceOffset / 1000D
        input = result
        Return True
    End Function

    ''' <summary>Đổi ký hiệu Ø/Φ về D rồi dùng cSTR_BAR_INFO.Set_from_ShowText của thư viện chung; không viết lại bộ phân tích thép.</summary>
    Private Shared Function Try_Create_Ex_Read_Bar(text As String, label As String, isStirrup As Boolean, msg_error As List(Of String)) As cSTR_BAR_INFO
        Dim result As New cSTR_BAR_INFO()
        Dim normalized As String = String.Empty
        If text IsNot Nothing Then normalized = text.Trim().ToUpperInvariant().Replace("Ø", "D").Replace("Φ", "D").Replace(" ", String.Empty)
        result.Set_from_ShowText(normalized)
        Dim valid As Boolean = result.Fi > 0 AndAlso normalized = result.Get_to_ShowText().ToUpperInvariant()
        If isStirrup Then
            valid = valid AndAlso result.A > 0 AndAlso result.N = 0
        Else
            valid = valid AndAlso result.N > 0 AndAlso result.A = 0
        End If
        If Not valid Then msg_error.Add(label & ": nhập dạng 3D18 cho thép dọc hoặc D8a150 cho đai.")
        Return result
    End Function

    ''' <summary>Tạo gối cột tầng mái mặc định với tim giữa bề rộng C, cao 500 mm; dùng quy tắc hình học và neo COLUMN_TOP hiện có.</summary>
    Private Shared Function Try_Create_Ex_Create_Support(id As Integer, width As Decimal) As cSTR_RCB_SUPPORT
        Dim section As New cSTR_RCB_Section_Info With {.B = width, .H = 500D, .Dx = width / 2D}
        Return New cSTR_RCB_SUPPORT With {.id = id, .type = ENUM_BeamSupportType.COLUMN_TOP, .section = section}
    End Function

End Class
