Imports System
Imports System.Collections.Generic
Imports System.Globalization
Imports kcs_common.clsSYS_VAR
Imports kcs_common.clsSYS_TYPE
Imports kcs_common.Helper_KCSConfig
Imports kcs_common.Helper_Math
Imports kcs_drawingvisual.clsSYS_TYPE

Public Module molFunc_RBS
    Friend Const KCS_SNODE_DIAMETER As Decimal = 20D
    Friend Const FULL_BEAM_STEEL_NODE_DISPLAY_DIAMETER As Decimal = 22D

    ''' <summary>Tính ô mặt cắt theo công thức RCB_NET đang dùng ở RBS; tại 1:25 rộng Max(2000,B+1400), cao Max(2800,H+1800), đỉnh ô cao hơn đỉnh bê tông 700 mm. Hàm thuần chỉ trả bounds theo mm, không đọc/ghi trạng thái render.</summary>
    Public Function Get_Section_Frame_Bounds(section As cSTR_RBS_BeamSection, scaleFactor As Decimal, centerX As Decimal, topY As Decimal) As System.Windows.Rect
        Dim width As Decimal = section.B * scaleFactor
        Dim height As Decimal = section.H * scaleFactor
        Dim frameWidth As Decimal = Math.Max((width + 1400D) * scaleFactor, 2000D)
        Dim frameHeight As Decimal = Math.Max(2800D * scaleFactor, 1800D + height)
        Dim frameTopY As Decimal = topY + 700D * scaleFactor
        Return New System.Windows.Rect(CDbl(centerX - frameWidth / 2D), CDbl(frameTopY - frameHeight), CDbl(frameWidth), CDbl(frameHeight))
    End Function
    ''' <summary>
    ''' Kiểm tra hình học rồi dựng đường bao, sàn, trục, kích thước và phần móng của mặt cắt.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_Border(Xo As Decimal, Yo As Decimal) As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        msg_error.Clear()
        If SYS_RBS_Section_Info Is Nothing Then
            msg_error.Add("Chưa có dữ liệu mặt cắt RBS.")
            Return drawing
        End If

        Dim tSection As cSTR_RBS_BeamSection = SYS_RBS_Section_Info.Section
        Dim tSlab As cSTR_RBS_SlabSerialInfo = SYS_RBS_Section_Info.Slab
        Dim tAxis_Label As cSTR_RBS_AxisLabelInfo = SYS_RBS_Section_Info.AxisLabel
        Dim config As cSTR_RBS_DrawingConfig = SYS_RBS_Section_Info.DrawingConfig
        Dim isFoundationBeam As Boolean = SYS_RBS_Section_Info.IsFoundationBeam
        Dim MBar_Bottom_Num As Integer = SYS_RBS_Section_Info.MainBottomBarQuantity
        Dim scaleFactor As Decimal = SYS_RBS_Section_Info.ScaleFactor
        Dim blindingThickness As Decimal = SYS_KCS_CONFIG_Detail_LotMong_T1
        Dim blindingProjection As Decimal = SYS_KCS_CONFIG_Detail_LotMong_T2
        If tSection Is Nothing Then
            msg_error.Add("Chưa có kích thước tiết diện dầm.")
        End If
        If tSlab Is Nothing Then
            msg_error.Add("Chưa có dữ liệu sàn.")
        End If
        If tAxis_Label Is Nothing Then
            msg_error.Add("Chưa có dữ liệu trục định vị.")
        End If
        If config Is Nothing Then
            msg_error.Add("Chưa có cấu hình bản vẽ RBS.")
        End If
        If msg_error.Count > 0 Then
            Return drawing
        End If
        If tSection.B <= 0 Then
            msg_error.Add("Chiều rộng B phải lớn hơn 0.")
        End If
        If tSection.H <= 0 Then
            msg_error.Add("Chiều cao H phải lớn hơn 0.")
        End If
        If scaleFactor <= 0 Then
            msg_error.Add("Hệ số tỷ lệ hình học phải lớn hơn 0.")
        End If
        If config.DrawScale <= 0 Then
            msg_error.Add("Tỷ lệ bản vẽ phải lớn hơn 0.")
        End If
        If config.MiddleBarHeightLimit < 0 Then
            msg_error.Add("Giới hạn chiều cao bố trí thép hông không được nhỏ hơn 0.")
        End If
        If config.MiddleBarSpacing <= 0 Then
            msg_error.Add("Khoảng cách thép hông phải lớn hơn 0.")
        End If
        If blindingThickness < 0 Then
            msg_error.Add("Chiều dày bê tông lót không được nhỏ hơn 0.")
        End If
        If blindingProjection < 0 Then
            msg_error.Add("Phần nhô bê tông lót không được nhỏ hơn 0.")
        End If
        If MBar_Bottom_Num < 0 Then
            msg_error.Add("Số lượng thép lớp dưới không được nhỏ hơn 0.")
        End If
        If msg_error.Count > 0 Then
            Return drawing
        End If

        Dim drawScale As Integer = config.DrawScale
        Dim textSmall As Decimal = Get_TextHeight(drawScale)
        Dim textMedium As Decimal = Get_TextHeight_MID(drawScale)
        Dim dimFoot1 As Decimal = Get_DimFoot(drawScale)
        Dim dimFoot2 As Decimal = Get_DimFoot2(drawScale)
        Dim isWithFrameKhongIn As Boolean = config.ShowNonPrintingFrame

        Dim B As Decimal = tSection.B * scaleFactor
        Dim H As Decimal = tSection.H * scaleFactor
        Dim Dx As Decimal = tSection.Dx * scaleFactor
        Dim frameBounds = Get_Section_Frame_Bounds(tSection, scaleFactor, Xo, Yo)
        Dim GM_T1 As Decimal = blindingThickness * scaleFactor
        Dim GM_T2 As Decimal = blindingProjection * scaleFactor


        Dim X1, X2, X3, X4, X5, Y1, Y2, Y3, Y4, Y5, Y6, Y7, Y8 As Decimal
        X1 = Xo - B / 2
        X2 = Xo + B / 2
        X3 = X1 - textSmall / 1.25
        X4 = X2 + textSmall / 1.25
        X5 = X1 + Dx
        Y1 = Yo
        Y2 = Yo - H
        Y3 = Y1 - tSlab.Left.OffsetFromBeamTop * scaleFactor
        Y4 = Y3 - tSlab.Left.Thickness * scaleFactor
        Y5 = Y1 - tSlab.Right.OffsetFromBeamTop * scaleFactor
        Y6 = Y5 - tSlab.Right.Thickness * scaleFactor
        Y7 = Y1 + 2.7 * textSmall
        If MBar_Bottom_Num > 0 Then
            Y8 = Y2 - 4.2 * textSmall
        Else
            Y8 = Y2 - 2.2 * textSmall
        End If
        If isFoundationBeam Then
            Y8 -= GM_T1
        End If

        Dim misc = clsSYS_VAR.SYS_Config_Settings?.Misc
        Dim drawAxis As Boolean = True
        Dim onlyNamedAxes As Boolean = config.OnlyShowAxisWhenNamed
        If misc IsNot Nothing Then
            drawAxis = misc.ShowSectionAxes
            onlyNamedAxes = misc.OnlyShowNamedSectionAxes.GetValueOrDefault(onlyNamedAxes)
        End If
        Dim showAxis As Boolean = drawAxis AndAlso (Not onlyNamedAxes OrElse tAxis_Label.IsEnabled)
        If showAxis Then
            drawing.Add_Line(X5, Y7, X5, Y8, ENUM_DrawingObjectLayer.AXIS)
        End If

        AddSectionBorder(drawing, X1, X2, X3, X4, Y1, Y2, Y3, Y4, Y5, Y6, tSlab.Left.IsEnabled, tSlab.Right.IsEnabled, isFoundationBeam, GM_T1, GM_T2)
        Dim beamRegion As New List(Of cSTR_Point) From {
            New cSTR_Point(X1, Y2), New cSTR_Point(X2, Y2),
            New cSTR_Point(X2, Y1), New cSTR_Point(X1, Y1)}
        RCB_Draw_Section_Ex_Border_Ex_Add_Concrete_Region(drawing, beamRegion)
        If isFoundationBeam = True Then
            AddBlindingHatch(drawing, X1 - GM_T2, Y2, X2 + GM_T2, Y2 - GM_T1, drawScale * 0.8)
        End If
        If tSlab.Left.IsEnabled = True Then
            RCB_Draw_Section_Ex_Border_Ex_Add_Slab_End(drawing, X3, X1, Y3, Y4, drawScale)
        End If
        If tSlab.Right.IsEnabled = True Then
            RCB_Draw_Section_Ex_Border_Ex_Add_Slab_End(drawing, X4, X2, Y5, Y6, drawScale)
        End If

        If showAxis Then
            If X1 <= X5 And X2 >= X5 Then
                AddDimX(drawing, drawScale, scaleFactor, X1, X5, Y8, -dimFoot1)
                AddDimX(drawing, drawScale, scaleFactor, X2, X5, Y8, -dimFoot1)
                If X1 <> X5 And X2 <> X5 Then
                    AddDimX(drawing, drawScale, scaleFactor, X1, X2, Y8, -2 * dimFoot1)
                End If
                If isFoundationBeam = True Then
                    AddDimX(drawing, drawScale, scaleFactor, X1, X1 - GM_T2, Y8, -dimFoot1)
                    AddDimX(drawing, drawScale, scaleFactor, X2, X2 + GM_T2, Y8, -dimFoot1)
                End If
                AddAxisBubble(drawing, textSmall, textMedium, X5, Y8 - 2 * dimFoot1 - 0.64 * textSmall - textMedium, tAxis_Label, True)
            Else
                If X1 > X5 Then
                    AddDimX(drawing, drawScale, scaleFactor, X1, X5, Y8, -dimFoot1)
                    If isFoundationBeam = True Then
                        AddDimX(drawing, drawScale, scaleFactor, X2, X2 + GM_T2, Y8, -dimFoot1)
                    End If
                Else
                    AddDimX(drawing, drawScale, scaleFactor, X2, X5, Y8, -dimFoot1)
                    If isFoundationBeam = True Then
                        AddDimX(drawing, drawScale, scaleFactor, X1, X1 - GM_T2, Y8, -dimFoot1)
                    End If
                End If
                AddDimX(drawing, drawScale, scaleFactor, X1, X2, Y8, -dimFoot1)
                AddAxisBubble(drawing, textSmall, textMedium, X5, Y8 - dimFoot1 - 0.64 * textSmall - textMedium, tAxis_Label, False)
            End If
        Else
            AddDimX(drawing, drawScale, scaleFactor, X1, X2, Y8, -dimFoot1)
            If isFoundationBeam = True Then
                AddDimX(drawing, drawScale, scaleFactor, X1, X1 - GM_T2, Y8, -dimFoot1)
                AddDimX(drawing, drawScale, scaleFactor, X2, X2 + GM_T2, Y8, -dimFoot1)
            End If
        End If


        Dim n As Integer = GetMiddleBarCount(tSection.H, config)
        Dim n2 As Integer = Int(n / 2)
        Dim d2 As Integer = n - 2 * n2
        Dim Delta_Y As Decimal = Math.Floor(H / (n + 1) / 10) * 10
        Dim Xdim As Decimal = X4 + 0.8 * textSmall
        If isFoundationBeam = True Then
            Xdim = Math.Max(X4 + 0.8 * textSmall, X2 + blindingProjection * scaleFactor + drawScale)
        End If
        If n = 0 Then
            AddDimY(drawing, drawScale, scaleFactor, Xdim, Y1, Y2, dimFoot2)
            If isFoundationBeam = True Then
                AddDimY(drawing, drawScale, scaleFactor, Xdim, Y2, Y2 - blindingThickness * scaleFactor, dimFoot2)
                AddDimY(drawing, drawScale, scaleFactor, Xdim, Y1, Y2 - blindingThickness * scaleFactor, dimFoot2 + dimFoot1)
            End If
        Else
            Dim tY As Decimal = (Y1 + Y2) / 2
            If d2 = 1 Then
                For i = 1 To n2
                    AddDimY(drawing, drawScale, scaleFactor, Xdim, tY + (i - 1) * Delta_Y, tY + i * Delta_Y, dimFoot2)
                    AddDimY(drawing, drawScale, scaleFactor, Xdim, tY - (i - 1) * Delta_Y, tY - i * Delta_Y, dimFoot2)
                Next
                AddDimY(drawing, drawScale, scaleFactor, Xdim, Y1, tY + n2 * Delta_Y, dimFoot2)
                AddDimY(drawing, drawScale, scaleFactor, Xdim, Y2, tY - n2 * Delta_Y, dimFoot2)
            Else
                AddDimY(drawing, drawScale, scaleFactor, Xdim, tY - 0.5 * Delta_Y, tY + 0.5 * Delta_Y, dimFoot2)
                For i = 2 To n2
                    AddDimY(drawing, drawScale, scaleFactor, Xdim, tY + (i - 1.5) * Delta_Y, tY + (i - 0.5) * Delta_Y, dimFoot2)
                    AddDimY(drawing, drawScale, scaleFactor, Xdim, tY - (i - 1.5) * Delta_Y, tY - (i - 0.5) * Delta_Y, dimFoot2)
                Next
                AddDimY(drawing, drawScale, scaleFactor, Xdim, Y1, tY + (n2 - 0.5) * Delta_Y, dimFoot2)
                AddDimY(drawing, drawScale, scaleFactor, Xdim, Y2, tY - (n2 - 0.5) * Delta_Y, dimFoot2)
            End If
            If isFoundationBeam = True Then
                AddDimY(drawing, drawScale, scaleFactor, Xdim, Y2, Y2 - blindingThickness * scaleFactor, dimFoot2)
                AddDimY(drawing, drawScale, scaleFactor, Xdim, Y1, Y2 - blindingThickness * scaleFactor, dimFoot2 + dimFoot1)
            Else
                AddDimY(drawing, drawScale, scaleFactor, Xdim, Y1, Y2, dimFoot2 + dimFoot1)
            End If
        End If

        Dim Point_Array As New List(Of cSTR_Point)()
        Point_Array.Add(New cSTR_Point(frameBounds.Left, frameBounds.Bottom))
        Point_Array.Add(New cSTR_Point(frameBounds.Right, frameBounds.Bottom))
        Point_Array.Add(New cSTR_Point(frameBounds.Right, frameBounds.Top))
        Point_Array.Add(New cSTR_Point(frameBounds.Left, frameBounds.Top))
        Point_Array.Add(New cSTR_Point(frameBounds.Left, frameBounds.Bottom))
        If isWithFrameKhongIn = True Then
            drawing.Add_Polyline(Point_Array, ENUM_DrawingObjectLayer.KHONG_IN)
        End If
        Return drawing
    End Function

    ''' <summary>
    ''' Dựng tên dầm cùng số lượng, chiều dài và tỷ lệ hiển thị theo cấu hình ghi chú.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_TCK(Xo As Decimal, Yo As Decimal) As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        msg_error.Clear()
        If SYS_RBS_Section_Info Is Nothing Then
            msg_error.Add("Chưa có dữ liệu mặt cắt RBS.")
            Return drawing
        End If

        Dim sectionInfo As cSTR_RBS_Section_Info = SYS_RBS_Section_Info
        Dim section As cSTR_RBS_BeamSection = sectionInfo.Section
        Dim config As cSTR_RBS_DrawingConfig = sectionInfo.DrawingConfig
        If section Is Nothing Then
            msg_error.Add("Chưa có kích thước tiết diện dầm.")
        End If
        If config Is Nothing Then
            msg_error.Add("Chưa có cấu hình bản vẽ RBS.")
        End If
        If String.IsNullOrWhiteSpace(sectionInfo.Label) Then
            msg_error.Add("Tên dầm không được để trống.")
        End If
        If sectionInfo.Quantity <= 0 Then
            msg_error.Add("Số lượng dầm phải lớn hơn 0.")
        End If
        If sectionInfo.Length <= 0 Then
            msg_error.Add("Chiều dài dầm phải lớn hơn 0.")
        End If
        If section IsNot Nothing AndAlso section.H <= 0 Then
            msg_error.Add("Chiều cao H phải lớn hơn 0.")
        End If
        If config IsNot Nothing AndAlso config.DrawScale <= 0 Then
            msg_error.Add("Tỷ lệ bản vẽ phải lớn hơn 0.")
        End If
        If sectionInfo.ScaleFactor <= 0 Then
            msg_error.Add("Hệ số tỷ lệ hình học phải lớn hơn 0.")
        End If
        If msg_error.Count > 0 Then
            Return drawing
        End If

        Dim labelText As String = "%%uDẦM " & sectionInfo.Label.Trim()
        Dim labelDetails As New List(Of String)()
        If config.ShowElementQuantity Then
            labelDetails.Add("SL= " & sectionInfo.Quantity)
        End If
        If config.ShowElementLength Then
            labelDetails.Add("L= " & Math.Round(sectionInfo.Length / 1000, 3) & "m")
        End If
        If labelDetails.Count > 0 Then
            labelText &= " (" & String.Join(", ", labelDetails) & ")"
        End If
        If config.ShowElementScale Then
            labelText &= " - TL:1/" & config.DrawScale
        End If

        Dim textHeight As Decimal = Get_TextHeight_BIG(config.DrawScale)
        Dim dimensionFoot As Decimal = Get_DimFoot(config.DrawScale)
        Dim textSmall As Decimal = Get_TextHeight(config.DrawScale)
        Dim labelX As Decimal = Xo
        Dim sectionBottom As Decimal = Yo - section.H * sectionInfo.ScaleFactor
        Dim labelY As Decimal
        If sectionInfo.AxisLabel IsNot Nothing AndAlso sectionInfo.AxisLabel.IsEnabled Then
            labelY = sectionBottom - dimensionFoot - 2 * textSmall - 6 * textHeight
        Else
            labelY = sectionBottom - 2 * dimensionFoot - 4 * textHeight
        End If
        labelY -= 4 * config.DrawScale
        Dim labelPoint As New cSTR_Point(labelX, labelY)
        Dim labelObject As New cSTR_DrawingText()
        labelObject.insertPoint = labelPoint
        labelObject.text_string = labelText
        labelObject.height = textHeight
        labelObject.width_factor = 0.7
        labelObject.rotate = 0
        labelObject.vAlign = ENUM_TextVAlign.Baseline
        labelObject.hAlign = ENUM_TextHAlign.Center
        labelObject.layer = ENUM_DrawingObjectLayer.TEXT_TCK
        drawing.Add(labelObject)
        Return drawing
    End Function

    ''' <summary>
    ''' Dựng đai chính, đai bổ sung và ghi chú trỏ vào các đường đai thực tế của mặt cắt.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_Stirrup(Xo As Decimal, Yo As Decimal) As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        msg_error.Clear()
        If SYS_RBS_Section_Info Is Nothing Then
            msg_error.Add("Chưa có dữ liệu mặt cắt RBS.")
            Return drawing
        End If

        Dim sectionInfo As cSTR_RBS_Section_Info = SYS_RBS_Section_Info
        Dim section As cSTR_RBS_BeamSection = sectionInfo.Section
        Dim stirrupSerial As cSTR_RBS_StirrupSerialInfo = sectionInfo.Stirrup
        Dim config As cSTR_RBS_DrawingConfig = sectionInfo.DrawingConfig
        If section Is Nothing Then
            msg_error.Add("Chưa có kích thước tiết diện dầm.")
        End If
        If stirrupSerial Is Nothing Then
            msg_error.Add("Chưa có dữ liệu cốt đai.")
        End If
        If config Is Nothing Then
            msg_error.Add("Chưa có cấu hình bản vẽ RBS.")
        End If
        If msg_error.Count > 0 Then
            Return drawing
        End If

        Dim mainStirrup As cSTR_RBS_StirrupInfo = stirrupSerial.Main
        Dim additionalStirrup As cSTR_RBS_StirrupInfo = stirrupSerial.Additional
        If mainStirrup Is Nothing Then
            msg_error.Add("Chưa có dữ liệu cốt đai chính.")
        End If
        If section.B <= 0 Then
            msg_error.Add("Chiều rộng B phải lớn hơn 0.")
        End If
        If section.H <= 0 Then
            msg_error.Add("Chiều cao H phải lớn hơn 0.")
        End If
        If sectionInfo.ScaleFactor <= 0 Then
            msg_error.Add("Hệ số tỷ lệ hình học phải lớn hơn 0.")
        End If
        If config.DrawScale <= 0 Then
            msg_error.Add("Tỷ lệ bản vẽ phải lớn hơn 0.")
        End If
        If config.ConcreteCover < 0 Then
            msg_error.Add("Lớp bê tông bảo vệ không được nhỏ hơn 0.")
        End If
        If mainStirrup IsNot Nothing Then
            If mainStirrup.Diameter <= 0 Then
                msg_error.Add("Đường kính cốt đai chính phải lớn hơn 0.")
            End If
            If mainStirrup.Spacing1 <= 0 Then
                msg_error.Add("Khoảng cách A1 của cốt đai chính phải lớn hơn 0.")
            End If
            If mainStirrup.Spacing2 <= 0 Then
                msg_error.Add("Khoảng cách A2 của cốt đai chính phải lớn hơn 0.")
            End If
        End If
        If stirrupSerial.HasAdditional Then
            If additionalStirrup Is Nothing Then
                msg_error.Add("Chưa có dữ liệu cốt đai bổ sung.")
            Else
                If additionalStirrup.Diameter <= 0 Then
                    msg_error.Add("Đường kính cốt đai bổ sung phải lớn hơn 0.")
                End If
                If additionalStirrup.Spacing1 <= 0 Then
                    msg_error.Add("Khoảng cách cốt đai bổ sung phải lớn hơn 0.")
                End If
                If additionalStirrup.Quantity <= 0 Then
                    msg_error.Add("Số lượng cốt đai bổ sung phải lớn hơn 0.")
                End If
            End If
        End If
        If msg_error.Count > 0 Then
            Return drawing
        End If

        Dim scaleFactor As Decimal = sectionInfo.ScaleFactor
        Dim beamWidth As Decimal = section.B * scaleFactor
        Dim beamHeight As Decimal = section.H * scaleFactor
        Dim cover As Decimal = config.ConcreteCover * scaleFactor
        Dim mainBarRadius As Decimal = mainStirrup.Diameter * scaleFactor / 2
        Dim inset As Decimal = cover + mainBarRadius
        Dim left As Decimal = Xo - beamWidth / 2 + inset
        Dim right As Decimal = Xo + beamWidth / 2 - inset
        Dim top As Decimal = Yo - inset
        Dim bottom As Decimal = Yo - beamHeight + inset
        If left >= right OrElse bottom >= top Then
            msg_error.Add("Kích thước tiết diện không đủ để bố trí cốt đai với lớp bảo vệ hiện tại.")
            Return drawing
        End If

        Dim mainBarInfo As New cSTR_BAR_INFO()
        mainBarInfo.N = 0
        mainBarInfo.Fi = mainStirrup.Diameter
        If sectionInfo.IsEndSection Then
            mainBarInfo.A = mainStirrup.Spacing1
        Else
            mainBarInfo.A = mainStirrup.Spacing2
        End If
        mainBarInfo.SH = mainStirrup.Label
        If mainStirrup.Type = ENUM_Beam_Stirrup_Shape_Type.Dai_Kep Then
            Dim overlapPositions As List(Of Decimal) = GetStirrupOverlapPositions()
            If msg_error.Count > 0 Then
                Return drawing
            End If
            Dim nodeLeft As Decimal = Xo - beamWidth / 2 + GetBarInset()
            Dim nodeSpan As Decimal = beamWidth - 2 * GetBarInset()
            Dim hookOffset As Decimal = GetBarInset() - inset
            Dim innerLeft As Decimal = nodeLeft + overlapPositions(0) * nodeSpan - hookOffset
            Dim innerRight As Decimal = nodeLeft + overlapPositions(1) * nodeSpan + hookOffset
            drawing.Add_Stirrup_Round(left, top, innerRight, bottom, mainBarInfo, True)
            drawing.Add_Stirrup_Round(innerLeft, top, right, bottom, mainBarInfo, True)
        Else
            drawing.Add_Stirrup_Round(left, top, right, bottom, mainBarInfo, True)
        End If

        Dim textHeight As Decimal = Get_TextHeight(config.DrawScale)
        Dim mainNotePrefix As String = String.Empty
        If mainStirrup.Type = ENUM_Beam_Stirrup_Shape_Type.Dai_Kep Then
            mainNotePrefix = "2"
        End If
        Dim mainNote As String = BuildStirrupNote(mainNotePrefix, mainStirrup, mainBarInfo.A)
        Dim stirrupColumnPlacement As cSTR_RBS_NotePlacement = GetNotePlacement(1)
        If Not SYS_RBS_Note_Placements.ContainsKey(1) AndAlso SYS_RBS_Note_Placements.ContainsKey(2) Then
            stirrupColumnPlacement = SYS_RBS_Note_Placements(2)
        End If
        Dim mainHoops = drawing.OfType(Of cSTR_DrawingStructureElement_Stirrup_Round)().Where(Function(hoop) hoop.info Is mainBarInfo).ToList()
        AddStirrupNote(drawing, Xo, Yo, mainHoops, textHeight, mainStirrup.Label, mainNote, 1, stirrupColumnPlacement, mainStirrup.Labels)

        If stirrupSerial.HasAdditional Then
            Dim additionalBarInfo As New cSTR_BAR_INFO()
            additionalBarInfo.N = additionalStirrup.Quantity
            additionalBarInfo.Fi = additionalStirrup.Diameter
            If sectionInfo.IsEndSection Then
                additionalBarInfo.A = additionalStirrup.Spacing1
            Else
                additionalBarInfo.A = additionalStirrup.Spacing2
            End If
            additionalBarInfo.SH = additionalStirrup.Label
            Dim isDouble As Boolean = additionalStirrup.Type = ENUM_Beam_Stirrup_Shape_Type.Dai_Kep
            Dim selectedGroups As List(Of List(Of Decimal)) = GetAdditionalStirrupPositions(additionalStirrup.Quantity, isDouble)
            If msg_error.Count > 0 Then
                Return drawing
            End If
            Dim nodeLeft As Decimal = Xo - beamWidth / 2 + GetBarInset()
            Dim nodeSpan As Decimal = beamWidth - 2 * GetBarInset()
            For Each normalizedPositions As List(Of Decimal) In selectedGroups
                Dim selectedPositions As New List(Of Decimal)()
                For Each position As Decimal In normalizedPositions
                    selectedPositions.Add(nodeLeft + position * nodeSpan)
                Next
                If additionalStirrup.Type = ENUM_Beam_Stirrup_Shape_Type.Dai_Kep Then
                    drawing.Add_Stirrup_Round(selectedPositions(0) - mainBarRadius, top, selectedPositions(2) + mainBarRadius, bottom, additionalBarInfo, True)
                    drawing.Add_Stirrup_Round(selectedPositions(1) - mainBarRadius, top, selectedPositions(3) + mainBarRadius, bottom, additionalBarInfo, True)
                Else
                    drawing.Add_Stirrup_Round(selectedPositions(0) - mainBarRadius, top, selectedPositions(1) + mainBarRadius, bottom, additionalBarInfo, True)
                End If
            Next
            Dim stirrupShapeMultiplier As Integer = 1
            If additionalStirrup.Type = ENUM_Beam_Stirrup_Shape_Type.Dai_Kep Then
                stirrupShapeMultiplier = 2
            End If
            Dim drawnQuantity As Integer = additionalStirrup.Quantity * stirrupShapeMultiplier
            Dim additionalPrefix As String = String.Empty
            If drawnQuantity > 1 Then
                additionalPrefix = drawnQuantity.ToString(CultureInfo.InvariantCulture)
            End If
            Dim additionalNote As String = BuildStirrupNote(additionalPrefix, additionalStirrup, additionalBarInfo.A)
            Dim additionalHoops = drawing.OfType(Of cSTR_DrawingStructureElement_Stirrup_Round)().Where(Function(hoop) hoop.info Is additionalBarInfo).ToList()
            AddStirrupNote(drawing, Xo, Yo, additionalHoops, textHeight, additionalStirrup.Label, additionalNote, 2, stirrupColumnPlacement, additionalStirrup.Labels)
        End If
        Return drawing
    End Function

    ''' <summary>
    ''' Dựng các chấm thép chủ lớp trên và cụm ghi chú tương ứng.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_Main_Top_Bar(Xo As Decimal, Yo As Decimal, Optional previousNotes As KCS_DrawingObjectData = Nothing) As KCS_DrawingObjectData
        Return DrawRebarGroup(Xo, Yo, True, 0, previousNotes)
    End Function

    ''' <summary>
    ''' Dựng các chấm thép chủ lớp dưới và cụm ghi chú tương ứng.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_Main_Bottom_Bar(Xo As Decimal, Yo As Decimal, Optional previousNotes As KCS_DrawingObjectData = Nothing) As KCS_DrawingObjectData
        Return DrawRebarGroup(Xo, Yo, False, 0, previousNotes)
    End Function

    ''' <summary>
    ''' Dựng thép gia cường M phía trên khi loại mặt cắt cho phép hiển thị.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_Add_Top_M_Bar(Xo As Decimal, Yo As Decimal, Optional previousNotes As KCS_DrawingObjectData = Nothing) As KCS_DrawingObjectData
        Return DrawRebarGroup(Xo, Yo, True, -1, previousNotes)
    End Function

    ''' <summary>
    ''' Dựng thép gia cường M phía dưới khi loại mặt cắt cho phép hiển thị.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_Add_Bottom_M_Bar(Xo As Decimal, Yo As Decimal, Optional previousNotes As KCS_DrawingObjectData = Nothing) As KCS_DrawingObjectData
        Return DrawRebarGroup(Xo, Yo, False, -1, previousNotes)
    End Function

    ''' <summary>
    ''' Dựng thép K lớp hai phía trên và ghi chú chỉ vào từng thanh.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_Add_Top_K_Bar(Xo As Decimal, Yo As Decimal, Optional previousNotes As KCS_DrawingObjectData = Nothing) As KCS_DrawingObjectData
        Return DrawRebarGroup(Xo, Yo, True, 1, previousNotes)
    End Function

    ''' <summary>
    ''' Dựng thép K lớp hai phía dưới và ghi chú chỉ vào từng thanh.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_Add_Bottom_K_Bar(Xo As Decimal, Yo As Decimal, Optional previousNotes As KCS_DrawingObjectData = Nothing) As KCS_DrawingObjectData
        Return DrawRebarGroup(Xo, Yo, False, 1, previousNotes)
    End Function

    ''' <summary>
    ''' Dựng thép K3 lớp ba phía trên và ghi chú chỉ vào từng thanh.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_Add_Top_K3_Bar(Xo As Decimal, Yo As Decimal, Optional previousNotes As KCS_DrawingObjectData = Nothing) As KCS_DrawingObjectData
        Return DrawRebarGroup(Xo, Yo, True, 2, previousNotes)
    End Function

    ''' <summary>
    ''' Dựng thép K3 lớp ba phía dưới và ghi chú chỉ vào từng thanh.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_Add_Bottom_K3_Bar(Xo As Decimal, Yo As Decimal, Optional previousNotes As KCS_DrawingObjectData = Nothing) As KCS_DrawingObjectData
        Return DrawRebarGroup(Xo, Yo, False, 2, previousNotes)
    End Function

    ''' <summary>
    ''' Kiểm tra bố trí rồi dựng toàn bộ các nhóm thép dọc hiện được phép hiển thị.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_Rebar_Node(Xo As Decimal, Yo As Decimal, Optional previousNotes As KCS_DrawingObjectData = Nothing) As KCS_DrawingObjectData
        Return RCB_Draw_Section_Ex_Rebar_Node_Ex_Draw(Xo, Yo, previousNotes, False)
    End Function

    ''' <summary>Dựng các lớp theo thứ tự hiện có; khi xem chẩn đoán giữ phần đã đặt trước lớp phát sinh lỗi.</summary>
    Private Function RCB_Draw_Section_Ex_Rebar_Node_Ex_Draw(Xo As Decimal, Yo As Decimal, previousNotes As KCS_DrawingObjectData, keepPartial As Boolean) As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        msg_error.Clear()
        If Not ValidateSectionRebar() Then
            Return drawing
        End If
        For Each isTop As Boolean In New Boolean() {True, False}
            For groupIndex As Integer = -1 To 2
                AddLongitudinalBars(drawing, Xo, Yo, isTop, groupIndex, previousNotes)
                If msg_error.Count > 0 Then
                    If keepPartial Then Return drawing
                    Return New KCS_DrawingObjectData()
                End If
            Next
        Next
        Return drawing
    End Function

    ''' <summary>
    ''' Dựng con kê phía trên và phía dưới cùng các ghi chú riêng của từng nhóm.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_CONKE(Xo As Decimal, Yo As Decimal, Optional previousNotes As KCS_DrawingObjectData = Nothing) As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        msg_error.Clear()
        If Not ValidateSectionRebar() Then
            Return drawing
        End If
        AddHungBars(drawing, Xo, Yo, True, previousNotes)
        AddHungBars(drawing, Xo, Yo, False, previousNotes)
        Return drawing
    End Function

    ''' <summary>
    ''' Dựng thép hông và đai chống phình theo số lớp hoặc quy tắc chiều cao hiện hành.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_Mid_Typical(Xo As Decimal, Yo As Decimal, Optional previousNotes As KCS_DrawingObjectData = Nothing) As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        msg_error.Clear()
        If Not ValidateSectionRebar() Then
            Return drawing
        End If
        AddMiddleBars(drawing, Xo, Yo, previousNotes)
        Return drawing
    End Function

    ''' <summary>
    ''' Ghép một hoặc hai mặt cắt trên bản vẽ tạm, bố trí ghi chú theo hình học và căn DIM/tên bằng lõi dùng chung; phục hồi ngữ cảnh sau khi dựng.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_Beam(Xo As Decimal, Yo As Decimal) As KCS_DrawingObjectData
        Dim numberedSections As List(Of cSTR_RBS_Section_Info) = Nothing
        Return RCB_Draw_Section_Ex_Beam(Xo, Yo, numberedSections)
    End Function

    ''' <summary>Adapter giữ lại các mặt cắt đã cấp số của chính lượt dựng để collector CTK dùng chung bảng số; giữ điểm gọi hai tham số cũ.</summary>
    Friend Function RCB_Draw_Section_Ex_Beam(Xo As Decimal, Yo As Decimal, ByRef numberedSections As List(Of cSTR_RBS_Section_Info), Optional captureDiagnostic As Action(Of KCS_DrawingObjectData) = Nothing) As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        msg_error.Clear()
        If Not ValidateSectionRebar() Then
            Return drawing
        End If
        Dim sectionInfo As cSTR_RBS_Section_Info = SYS_RBS_Section_Info
        Dim originalInfo As cSTR_RBS_Section_Info = sectionInfo
        numberedSections = clsRBS_RebarMarks.Create_Numbered_Sections(sectionInfo)
        Dim sections As New List(Of KCS_DrawingObjectData)()
        Dim isComplete As Boolean = False
        Dim sectionDistance As Decimal = Math.Max(2000 * sectionInfo.ScaleFactor, sectionInfo.Section.B * sectionInfo.ScaleFactor + 20 * Get_TextHeight(sectionInfo.DrawingConfig.DrawScale))
        Try
            For sectionIndex As Integer = 0 To sectionInfo.SectionCount - 1
                sectionInfo = numberedSections(sectionIndex)
                SYS_RBS_Section_Info = sectionInfo
                Dim sectionX As Decimal = Xo + sectionIndex * sectionDistance
                Dim sectionDrawing As New KCS_DrawingObjectData()
                sections.Add(sectionDrawing)
                Dim border As KCS_DrawingObjectData = RCB_Draw_Section_Ex_Border(sectionX, Yo)
                sectionDrawing.AddRange(border)
                If msg_error.Count > 0 Then
                    Return New KCS_DrawingObjectData()
                End If
                Dim stirrups As KCS_DrawingObjectData = RCB_Draw_Section_Ex_Stirrup(sectionX, Yo)
                sectionDrawing.AddRange(stirrups)
                If msg_error.Count > 0 Then
                    Return New KCS_DrawingObjectData()
                End If
                Dim useCompactNotes As Boolean = If(SYS_Config_Settings?.Misc?.UseCompactRBSSectionNotes, False)
                Dim bars = RCB_Draw_Section_Ex_Rebar_Node_Ex_Draw(sectionX, Yo, sectionDrawing, captureDiagnostic IsNot Nothing)
                sectionDrawing.AddRange(bars)
                If msg_error.Count > 0 Then
                    Return New KCS_DrawingObjectData()
                End If
                AddHungBars(sectionDrawing, sectionX, Yo, True)
                AddHungBars(sectionDrawing, sectionX, Yo, False)
                AddMiddleBars(sectionDrawing, sectionX, Yo)
                If msg_error.Count > 0 Then
                    Return New KCS_DrawingObjectData()
                End If
                If Not clsRBS_NoteLayout.Arrange_Notes(sectionDrawing, sectionInfo, sectionX, Yo, msg_error, useCompactNotes) Then Return New KCS_DrawingObjectData()
                If sectionInfo.SectionCount = 2 Then
                    Dim caption As String
                    If sectionInfo.IsEndSection Then
                        caption = "MẶT CẮT ĐẦU GỐI"
                    Else
                        caption = "MẶT CẮT GIỮA NHỊP"
                    End If
                    Dim noteHeight As Decimal = Get_TextHeight(sectionInfo.DrawingConfig.DrawScale)
                    Dim noteGlyphs = sectionDrawing.Where(Function(item) item.layer = ENUM_DrawingObjectLayer.SOTHEP_CIRCLE OrElse item.layer = ENUM_DrawingObjectLayer.SOTHEP_TEXT).ToList()
                    Dim captionY As Decimal = Yo + 2D * noteHeight
                    If noteGlyphs.Count > 0 Then captionY = CDec(noteGlyphs.Max(Function(item) clsRCB_TextMeasure.Get_Bounds(item).Bottom)) + 2D * noteHeight
                    AddSteelText(sectionDrawing, sectionX, captionY, caption, noteHeight, ENUM_TextHAlign.Center)
                End If
                If Not useCompactNotes Then
                    RCB_Draw_Section_Ex_Reserve_Right_Dimension_Space(sectionDrawing, sectionX, Get_TextHeight(sectionInfo.DrawingConfig.DrawScale))
                End If
            Next
            If Not clsRBS_NoteLayout.Align_Row(sections, Get_TextHeight(sectionInfo.DrawingConfig.DrawScale), msg_error) Then Return New KCS_DrawingObjectData()
            For Each sectionDrawing In sections
                drawing.AddRange(sectionDrawing)
            Next
            Dim titleX As Decimal = Xo + (sectionInfo.SectionCount - 1) * sectionDistance / 2
            Dim title As KCS_DrawingObjectData = RCB_Draw_Section_Ex_TCK(titleX, Yo)
            If msg_error.Count > 0 Then
                Return New KCS_DrawingObjectData()
            End If
            drawing.AddRange(title)
            clsRBS_NoteLayout.Place_Title(drawing, Get_TextHeight(sectionInfo.DrawingConfig.DrawScale))
            If Not clsRBS_NoteLayout.Validate_Drawing(drawing, msg_error) Then msg_error.Clear()
            isComplete = True
        Finally
            SYS_RBS_Section_Info = originalInfo
            If Not isComplete AndAlso captureDiagnostic IsNot Nothing Then
                If drawing.Count = 0 Then
                    For Each sectionDrawing In sections
                        drawing.AddRange(sectionDrawing)
                    Next
                End If
                If drawing.Count > 0 Then captureDiagnostic(drawing)
            End If
        End Try
        Return drawing
    End Function


#Region "Helper"

    ''' <summary>
    ''' Giới hạn tỷ lệ bố trí ghi chú để chiều cao chữ không vượt mức cho phép.
    ''' </summary>
    Public Function RCB_Draw_Section_Ex_Get_Note_Layout_Scale(requestedScale As Integer) As Integer
        Dim layoutScale As Integer = Math.Max(1, Math.Min(10, requestedScale))
        Dim baseTextHeight As Decimal = Get_TextHeight(1)
        If baseTextHeight > 0D Then
            Dim maximumTextScale As Integer = Math.Max(1, CInt(Math.Floor(25D / baseTextHeight)))
            layoutScale = Math.Min(layoutScale, maximumTextScale)
        End If
        Return layoutScale
    End Function

    ''' <summary>
    ''' Dịch các kích thước đứng bên phải ra ngoài phạm vi ghi chú, giữ nguyên cao độ và giá trị đo.
    ''' </summary>
    Public Sub RCB_Draw_Section_Ex_Reserve_Right_Dimension_Space(drawing As KCS_DrawingObjectData, sectionCentreX As Decimal, textHeight As Decimal)
        If drawing Is Nothing OrElse SYS_RBS_Section_Info Is Nothing OrElse SYS_RBS_Section_Info.Section Is Nothing Then
            Return
        End If
        Dim sectionRight = sectionCentreX + SYS_RBS_Section_Info.Section.B * SYS_RBS_Section_Info.ScaleFactor / 2D
        Dim rightmostGlyph = sectionRight
        For Each item In drawing
            Dim isNoteGlyph = TypeOf item Is cSTR_DrawingText AndAlso item.layer = ENUM_DrawingObjectLayer.SOTHEP_TEXT
            If TypeOf item Is cSTR_DrawingCircle AndAlso item.layer = ENUM_DrawingObjectLayer.SOTHEP_CIRCLE Then
                isNoteGlyph = True
            End If
            If Not isNoteGlyph Then
                Continue For
            End If
            Dim bounds = clsRCB_TextMeasure.Get_Bounds(item)
            If Not bounds.IsEmpty AndAlso bounds.Right > sectionRight Then
                rightmostGlyph = Math.Max(rightmostGlyph, CDec(bounds.Right))
            End If
        Next
        If rightmostGlyph <= sectionRight Then
            Return
        End If
        Dim dimensions = drawing.OfType(Of cSTR_DrawingDIM)().Where(Function(item) item.dim_direction = ENUM_Direction.Y AndAlso item.dim_side = ENUM_SideValue.BottomRight AndAlso item.x1 >= sectionRight).ToList()
        If dimensions.Count = 0 Then
            Return
        End If
        Dim minimumBaseX = dimensions.Min(Function(item) item.x1)
        Dim offsetX = Math.Max(0D, rightmostGlyph + 2D * textHeight - minimumBaseX)
        For Each dimension In dimensions
            dimension.x1 += offsetX
            dimension.x2 += offsetX
        Next
    End Sub

    ''' <summary>
    ''' Xác định hai vị trí chồng đai kép từ kiểu bố trí và vị trí thép chủ dưới.
    ''' </summary>
    Private Function GetStirrupOverlapPositions() As List(Of Decimal)
        Dim positions As List(Of Decimal) = GetBarPositions(False, 0)
        Dim slots As Integer = GetCapacitySlots()
        If slots > 0 Then
            Select Case SYS_RBS_Section_Info.BarCapacity
                Case ENUM_Beam_BarCapacity.BarCapacity_4Thanh_Loai2
                    Return New List(Of Decimal) From {1 / 3, 2 / 3}
                Case ENUM_Beam_BarCapacity.BarCapacity_5Thanh_Loai1
                    Return New List(Of Decimal) From {0.25, 0.75}
                Case ENUM_Beam_BarCapacity.BarCapacity_6Thanh
                    Return New List(Of Decimal) From {0.4, 0.6}
                Case ENUM_Beam_BarCapacity.BarCapacity_7Thanh
                    Return New List(Of Decimal) From {1 / 3, 2 / 3}
                Case ENUM_Beam_BarCapacity.BarCapacity_9Thanh
                    Return New List(Of Decimal) From {0.375, 0.625}
            End Select
        End If
        Dim split As Integer = 0
        For index As Integer = 2 To positions.Count \ 2
            split = index
            If index - 1 > positions.Count - 2 * (index - 1) Then
                split = index - 1
                Exit For
            End If
        Next
        If split = 0 Then
            msg_error.Add("Đai kép cần ít nhất bốn vị trí thép chủ dưới hoặc kiểu bố trí đai kép phù hợp.")
            Return New List(Of Decimal)()
        End If
        Return New List(Of Decimal) From {positions(split - 1), positions(positions.Count - split)}
    End Function

    ''' <summary>Chọn các vị trí thép chủ dưới chuẩn hóa 0..1 để bố trí từng đai bổ sung; giữ phép làm tròn, thứ tự chỉ số và kiểm tra thiếu vị trí của mặt cắt.</summary>
    Private Function GetAdditionalStirrupPositions(quantity As Integer, isDouble As Boolean) As List(Of List(Of Decimal))
        Dim result As New List(Of List(Of Decimal))()
        Dim mainPositions As List(Of Decimal) = GetBarPositions(False, 0)
        If msg_error.Count > 0 Then Return result
        Dim positionsPerStirrup As Integer = 2
        If isDouble Then positionsPerStirrup = 4
        Dim totalPositions As Integer = positionsPerStirrup * quantity
        Dim previousIndex As Integer = -1
        For index As Integer = 0 To quantity - 1
            Dim selectedPositions As New List(Of Decimal)()
            For positionIndex As Integer = 1 To positionsPerStirrup
                Dim barIndex As Integer = CInt(Math.Round(CDec(positionsPerStirrup * index + positionIndex) * (mainPositions.Count - 1) / (totalPositions + 1)))
                If barIndex <= previousIndex Then
                    msg_error.Add("Không đủ vị trí thép chủ dưới để bố trí số đai bổ sung đã chọn.")
                    Return result
                End If
                selectedPositions.Add(mainPositions(barIndex))
                previousIndex = barIndex
            Next
            result.Add(selectedPositions)
        Next
        Return result
    End Function

    ''' <summary>Adapter trả các nhóm vị trí đai bổ sung chuẩn hóa 0..1 để đổi sang hệ 3D; giữ thuật toán chọn thanh của RBS và khôi phục ngữ cảnh sau khi tra.</summary>
    Friend Function Get_Additional_Stirrup_Positions(info As cSTR_RBS_Section_Info, quantity As Integer, isDouble As Boolean, msg_error As List(Of String)) As List(Of List(Of Decimal))
        Dim previousInfo As cSTR_RBS_Section_Info = molSYS_VAR_RBS.SYS_RBS_Section_Info
        Dim previousErrors As List(Of String) = molSYS_VAR_RBS.msg_error
        Try
            molSYS_VAR_RBS.SYS_RBS_Section_Info = info
            molSYS_VAR_RBS.msg_error = New List(Of String)()
            Dim positions As List(Of List(Of Decimal)) = GetAdditionalStirrupPositions(quantity, isDouble)
            msg_error.AddRange(molSYS_VAR_RBS.msg_error)
            Return positions
        Finally
            molSYS_VAR_RBS.SYS_RBS_Section_Info = previousInfo
            molSYS_VAR_RBS.msg_error = previousErrors
        End Try
    End Function

    ''' <summary>Adapter trả vị trí chồng đai kép chuẩn hóa 0..1 bằng thuật toán mặt cắt; khôi phục toàn bộ ngữ cảnh RBS khi kết thúc.</summary>
    Friend Function Get_Stirrup_Overlap_Positions(info As cSTR_RBS_Section_Info, msg_error As List(Of String)) As List(Of Decimal)
        Dim previousInfo As cSTR_RBS_Section_Info = molSYS_VAR_RBS.SYS_RBS_Section_Info
        Dim previousErrors As List(Of String) = molSYS_VAR_RBS.msg_error
        Try
            molSYS_VAR_RBS.SYS_RBS_Section_Info = info
            molSYS_VAR_RBS.msg_error = New List(Of String)()
            Dim positions As List(Of Decimal) = GetStirrupOverlapPositions()
            msg_error.AddRange(molSYS_VAR_RBS.msg_error)
            Return positions
        Finally
            molSYS_VAR_RBS.SYS_RBS_Section_Info = previousInfo
            molSYS_VAR_RBS.msg_error = previousErrors
        End Try
    End Function

    ''' <summary>
    ''' Kiểm tra số lượng và đường kính các lớp thép đang bật, đồng thời ghi nhận lỗi nhập liệu.
    ''' </summary>
    Private Sub ValidateRebarLayers(layers As List(Of cSTR_RBS_RebarLayerInfo), positionName As String)
        If layers Is Nothing OrElse layers.Count = 0 Then
            msg_error.Add("Chưa có dữ liệu các lớp thép " & positionName & ".")
            Return
        End If
        For layerIndex As Integer = 0 To layers.Count - 1
            Dim layer As cSTR_RBS_RebarLayerInfo = layers(layerIndex)
            If layer Is Nothing OrElse layer.IsEnabled = False Then
                Continue For
            End If
            If layer.Quantity <= 0 Then
                msg_error.Add("Số lượng thép " & positionName & " lớp " & (layerIndex + 1) & " phải lớn hơn 0.")
            End If
            If layer.Diameter <= 0 Then
                msg_error.Add("Đường kính thép " & positionName & " lớp " & (layerIndex + 1) & " phải lớn hơn 0.")
            End If
        Next
    End Sub

    ''' <summary>
    ''' Trả số lượng của nhóm thép đang bật, hoặc không thanh khi nhóm không được sử dụng.
    ''' </summary>
    Private Function EnabledQuantity(bar As cSTR_RBS_RebarLayerInfo) As Integer
        If bar Is Nothing OrElse Not bar.IsEnabled Then
            Return 0
        End If
        Return bar.Quantity
    End Function

    ''' <summary>
    ''' Lấy nhóm thép I, M, K hoặc K3 theo phía trên/dưới và chỉ số lớp.
    ''' </summary>
    Private Function GetSteelLayer(isTop As Boolean, groupIndex As Integer, Optional info As cSTR_RBS_Section_Info = Nothing) As cSTR_RBS_RebarLayerInfo
        If info Is Nothing Then info = SYS_RBS_Section_Info
        Dim rebar As cSTR_RBS_RebarSerialInfo = info.Rebar
        If rebar Is Nothing Then
            Return Nothing
        End If
        If groupIndex = -1 Then
            If isTop Then
                Return rebar.TopM
            End If
            Return rebar.BottomM
        End If
        Dim layers As List(Of cSTR_RBS_RebarLayerInfo)
        If isTop Then
            layers = rebar.TopLayers
        Else
            layers = rebar.BottomLayers
        End If
        If layers Is Nothing OrElse groupIndex >= layers.Count Then
            Return Nothing
        End If
        Return layers(groupIndex)
    End Function

    ''' <summary>
    ''' Kiểm tra dữ liệu tiết diện, cấu hình và khả năng bố trí cốt thép trước khi dựng hình.
    ''' </summary>
    Private Function ValidateSectionRebar() As Boolean
        Dim info As cSTR_RBS_Section_Info = SYS_RBS_Section_Info
        If info Is Nothing Then
            msg_error.Add("Chưa có dữ liệu mặt cắt RBS.")
            Return False
        End If
        If info.Section Is Nothing OrElse info.Rebar Is Nothing OrElse info.DrawingConfig Is Nothing OrElse info.Stirrup Is Nothing Then
            msg_error.Add("Thiếu dữ liệu tiết diện, thép hoặc cấu hình bản vẽ.")
            Return False
        End If
        If info.Stirrup.Main Is Nothing Then
            msg_error.Add("Chưa có dữ liệu cốt đai chính.")
            Return False
        End If
        If info.Section.B <= 0 OrElse info.Section.H <= 0 Then
            msg_error.Add("Kích thước B, H phải lớn hơn 0.")
        End If
        If info.ScaleFactor <= 0 OrElse info.DrawingConfig.DrawScale <= 0 Then
            msg_error.Add("Tỷ lệ bản vẽ phải lớn hơn 0.")
        End If
        If info.SectionCount < 1 OrElse info.SectionCount > 2 Then
            msg_error.Add("Số mặt cắt phải là 1 hoặc 2.")
        End If
        If Not [Enum].IsDefined(GetType(ENUM_Beam_BarCapacity), info.BarCapacity) Then
            msg_error.Add("Kiểu bố trí cốt thép không hợp lệ.")
        End If
        If info.DrawingConfig.ConcreteCover < 0 Then
            msg_error.Add("Lớp bê tông bảo vệ không hợp lệ.")
        End If
        If info.DrawingConfig.MiddleBarSpacing <= 0 OrElse info.DrawingConfig.MiddleBarDiameter <= 0 OrElse info.DrawingConfig.MiddleStirrupDiameter <= 0 OrElse info.DrawingConfig.MiddleStirrupSpacing <= 0 Then
            msg_error.Add("Cấu hình thép hông không hợp lệ.")
        End If
        If info.DrawingConfig.HungBarDiameter <= 0 OrElse info.DrawingConfig.HungBarSpacing <= 0 OrElse info.DrawingConfig.TypicalTopDiameter <= 0 Then
            msg_error.Add("Cấu hình thép cấu tạo hoặc con kê không hợp lệ.")
        End If
        ValidateRebarLayers(info.Rebar.TopLayers, "trên")
        ValidateRebarLayers(info.Rebar.BottomLayers, "dưới")
        For Each isTop As Boolean In New Boolean() {True, False}
            Dim layers As List(Of cSTR_RBS_RebarLayerInfo)
            If isTop Then
                layers = info.Rebar.TopLayers
            Else
                layers = info.Rebar.BottomLayers
            End If
            If layers Is Nothing OrElse layers.Count = 0 Then
                Continue For
            End If
            If EnabledQuantity(layers(0)) = 0 Then
                msg_error.Add("Phải có thép chủ ở cả phía trên và phía dưới.")
            End If
            Dim additional As cSTR_RBS_RebarLayerInfo
            If isTop Then
                additional = info.Rebar.TopM
            Else
                additional = info.Rebar.BottomM
            End If
            If additional IsNot Nothing AndAlso additional.IsEnabled Then
                If additional.Quantity <= 0 OrElse additional.Diameter <= 0 Then
                    msg_error.Add("Số lượng và đường kính thép M phải lớn hơn 0.")
                End If
                If EnabledQuantity(layers(0)) < 2 Then
                    msg_error.Add("Bố trí thép M cần ít nhất hai thanh thép chủ.")
                End If
            End If
        Next
        Return msg_error.Count = 0
    End Function

    ''' <summary>
    ''' Dựng một nhóm thép dọc sau khi kiểm tra dữ liệu đầu vào của mặt cắt.
    ''' </summary>
    Private Function DrawRebarGroup(Xo As Decimal, Yo As Decimal, isTop As Boolean, groupIndex As Integer, Optional previousNotes As KCS_DrawingObjectData = Nothing) As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        msg_error.Clear()
        If Not ValidateSectionRebar() Then
            Return drawing
        End If
        AddLongitudinalBars(drawing, Xo, Yo, isTop, groupIndex, previousNotes)
        If msg_error.Count > 0 Then
            Return New KCS_DrawingObjectData()
        End If
        Return drawing
    End Function

    ''' <summary>
    ''' Xác định nhóm thép có được thể hiện tại mặt cắt đầu gối hoặc giữa nhịp hay không.
    ''' </summary>
    Private Function IsSteelGroupVisible(isTop As Boolean, groupIndex As Integer) As Boolean
        Dim info As cSTR_RBS_Section_Info = SYS_RBS_Section_Info
        If groupIndex = 0 Then
            Return True
        End If
        If groupIndex = -1 Then
            If info.SectionCount = 1 Then
                Return False
            End If
            Return isTop OrElse Not info.IsEndSection
        End If
        If isTop Then
            Return info.IsEndSection
        End If
        Return info.SectionCount = 1 OrElse Not info.IsEndSection
    End Function

    ''' <summary>
    ''' Lấy số vị trí thanh của kiểu bố trí cố định; kiểu tự do không dùng giới hạn này.
    ''' </summary>
    Private Function GetCapacitySlots() As Integer
        Dim capacity As ENUM_Beam_BarCapacity = SYS_RBS_Section_Info.BarCapacity
        If capacity = ENUM_Beam_BarCapacity.BarCapacity_Free Then
            Return 0
        End If
        Dim rules As Bar_Capacity_Info = Bar_Capacity(capacity)
        Return CInt(rules.Capacity)
    End Function

    ''' <summary>
    ''' Lấy các vị trí được phép cho số lượng thép chủ hoặc thép M trong kiểu bố trí cố định.
    ''' </summary>
    Private Function GetFixedBarSlots(slots As Integer, quantity As Integer, isM As Boolean) As List(Of Integer)
        Dim positions As New List(Of Integer)()
        If quantity <= 0 Then
            Return positions
        End If
        If isM Then
            Select Case slots
                Case 3
                    If quantity = 1 Then
                        positions.Add(1)
                    End If
                Case 4
                    If quantity = 2 Then
                        positions.AddRange(New Integer() {1, 2})
                    End If
                Case 5
                    If quantity = 2 Then
                        positions.AddRange(New Integer() {1, 3})
                    End If
                    If quantity = 3 Then
                        positions.AddRange(New Integer() {1, 2, 3})
                    End If
                Case 6
                    If quantity = 2 Then
                        positions.AddRange(New Integer() {1, 4})
                    End If
                Case 7
                    If quantity = 2 Then
                        positions.AddRange(New Integer() {1, 5})
                    End If
                    If quantity = 3 Then
                        positions.AddRange(New Integer() {1, 3, 5})
                    End If
                Case 9
                    If quantity = 2 Then
                        positions.AddRange(New Integer() {1, 7})
                    End If
                    If quantity = 3 Then
                        positions.AddRange(New Integer() {1, 4, 7})
                    End If
                    If quantity = 4 Then
                        positions.AddRange(New Integer() {1, 2, 6, 7})
                    End If
                    If quantity = 5 Then
                        positions.AddRange(New Integer() {1, 2, 4, 6, 7})
                    End If
                Case 10
                    If quantity = 6 Then
                        positions.AddRange(New Integer() {1, 2, 4, 5, 7, 8})
                    End If
            End Select
        Else
            If quantity = 1 Then
                Return New List(Of Integer) From {0}
            End If
            positions.Add(0)
            If quantity = slots Then
                For index As Integer = 1 To slots - 2
                    positions.Add(index)
                Next
            Else
                Select Case slots
                    Case 5
                        If quantity = 3 Then
                            positions.Add(2)
                        End If
                        If quantity = 4 Then
                            positions.AddRange(New Integer() {1, 3})
                        End If
                    Case 6
                        If quantity = 4 Then
                            positions.AddRange(New Integer() {2, 3})
                        End If
                    Case 7
                        If quantity = 4 Then
                            positions.AddRange(New Integer() {2, 4})
                        End If
                    Case 9
                        If quantity = 4 Then
                            positions.AddRange(New Integer() {3, 5})
                        End If
                    Case 10
                        If quantity = 4 Then
                            positions.AddRange(New Integer() {3, 6})
                        End If
                End Select
            End If
            positions.Add(slots - 1)
        End If
        If positions.Count <> quantity Then
            Dim groupSuffix As String = "."
            If isM Then
                groupSuffix = " M."
            End If
            msg_error.Add("Kiểu bố trí " & SYS_RBS_Section_Info.BarCapacity.ToString() & " không hỗ trợ nhóm " & quantity & " thanh" & groupSuffix)
            positions.Clear()
        End If
        Return positions
    End Function

    ''' <summary>
    ''' Phân bố đối xứng vị trí thép chủ và khoảng trống dành cho M trong chế độ tự do.
    ''' </summary>
    Private Function GetFreeMainPattern(total As Integer, main As Integer) As List(Of Boolean)
        Dim pattern As New List(Of Boolean)()
        If main = 1 AndAlso total = 1 Then
            Return New List(Of Boolean) From {True}
        End If
        If main < 2 OrElse total < main Then
            msg_error.Add("Không thể phân bố thép chủ và thép M với số lượng hiện tại.")
            Return pattern
        End If
        Dim half As Integer = main \ 2
        Dim odd As Boolean = main Mod 2 = 1
        Dim gaps(half) As Integer
        Dim count As Integer = main
        Dim finished As Boolean = False
        While Not finished
            For index As Integer = 1 To half
                Dim increment As Integer = 2
                If index = half AndAlso Not odd Then
                    increment = 1
                End If
                If count + increment > total Then
                    finished = True
                Else
                    gaps(index) += 1
                    count += increment
                End If
            Next
        End While
        For index As Integer = 1 To half
            pattern.Add(True)
            For gap As Integer = 1 To gaps(index)
                pattern.Add(False)
            Next
        Next
        If count < total Then
            pattern.Add(False)
        End If
        pattern.Add(True)
        Dim reverseStart As Integer = half - 1
        If odd Then
            reverseStart = half
        End If
        For index As Integer = reverseStart To 1 Step -1
            For gap As Integer = 1 To gaps(index)
                pattern.Add(False)
            Next
            pattern.Add(True)
        Next
        Return pattern
    End Function

    ''' <summary>
    ''' Tính các vị trí tương đối của nhóm thép theo kiểu bố trí, số lượng và quan hệ với thép chủ.
    ''' </summary>
    Private Function GetBarPositions(isTop As Boolean, groupIndex As Integer) As List(Of Decimal)
        Dim positions As New List(Of Decimal)()
        Dim bar As cSTR_RBS_RebarLayerInfo = GetSteelLayer(isTop, groupIndex)
        Dim quantity As Integer = EnabledQuantity(bar)
        If quantity = 0 Then
            Return positions
        End If
        If bar.TransverseCoordinates IsNot Nothing Then
            Dim info = SYS_RBS_Section_Info
            Dim inset = GetBarInset() / info.ScaleFactor
            Dim availableWidth = info.Section.B - 2D * inset
            If availableWidth <= 0D Then Return positions
            Return bar.TransverseCoordinates.Select(Function(value) (value + info.Section.B / 2D - inset) / availableWidth).ToList()
        End If
        Dim mainCount As Integer = EnabledQuantity(GetSteelLayer(isTop, 0))
        Dim mCount As Integer = EnabledQuantity(GetSteelLayer(isTop, -1))
        If SYS_RBS_Section_Info.SectionCount = 1 Then
            mCount = 0
        End If
        Dim slots As Integer = GetCapacitySlots()
        If SYS_RBS_Section_Info.BarCapacity = ENUM_Beam_BarCapacity.BarCapacity_3_4_Thanh_HonHop Then
            If groupIndex > 0 Then
                For index As Integer = 0 To quantity - 1
                    Dim normalizedPosition As Decimal = CDec(index) / Math.Max(1, quantity - 1)
                    If quantity = 1 Then
                        normalizedPosition = 0.5
                    End If
                    positions.Add(normalizedPosition)
                Next
                Return positions
            End If
            slots = 4
            If mainCount = 3 OrElse mCount = 1 Then
                slots = 3
            End If
        End If
        If slots > 0 Then
            If groupIndex = -1 AndAlso Not isTop AndAlso slots = 5 AndAlso quantity = 1 Then
                Return New List(Of Decimal) From {0.5}
            End If
            Dim indices As List(Of Integer) = GetFixedBarSlots(slots, quantity, groupIndex = -1)
            For Each index As Integer In indices
                Dim normalizedPosition As Decimal = CDec(index) / Math.Max(1, slots - 1)
                If quantity = 1 AndAlso groupIndex <> -1 Then
                    normalizedPosition = 0.5
                End If
                positions.Add(normalizedPosition)
            Next
            Return positions
        End If
        slots = mainCount + mCount
        Dim pattern As List(Of Boolean) = GetFreeMainPattern(slots, mainCount)
        If msg_error.Count > 0 Then
            Return positions
        End If
        If groupIndex <= 0 Then
            For index As Integer = 0 To pattern.Count - 1
                If pattern(index) = (groupIndex = 0) Then
                    Dim normalizedPosition As Decimal = CDec(index) / Math.Max(1, slots - 1)
                    If slots = 1 Then
                        normalizedPosition = 0.5
                    End If
                    positions.Add(normalizedPosition)
                End If
            Next
        ElseIf quantity = 1 Then
            positions.Add(0.5)
        Else
            If quantity > slots Then
                For index As Integer = 0 To quantity - 1
                    positions.Add(CDec(index) / (quantity - 1))
                Next
                Return positions
            End If
            For index As Integer = 0 To quantity - 1
                Dim slotIndex As Integer = CInt(Math.Round(CDec(index) * (slots - 1) / (quantity - 1)))
                positions.Add(CDec(slotIndex) / (slots - 1))
            Next
        End If
        Return positions
    End Function

    ''' <summary>Adapter đọc vị trí ngang chuẩn hóa 0..1 bằng đúng thuật toán mặt cắt hiện có; cô lập và hoàn trả ngữ cảnh RBS kể cả khi lỗi, không lấy khoảng nới chữ hoặc tỷ lệ vẽ.</summary>
    Friend Function Get_Bar_Positions(info As cSTR_RBS_Section_Info, isTop As Boolean, groupIndex As Integer, msg_error As List(Of String)) As List(Of Decimal)
        If info Is Nothing Then Throw New ArgumentNullException(NameOf(info))
        Dim previousInfo As cSTR_RBS_Section_Info = molSYS_VAR_RBS.SYS_RBS_Section_Info
        Dim previousErrors As List(Of String) = molSYS_VAR_RBS.msg_error
        Try
            molSYS_VAR_RBS.SYS_RBS_Section_Info = info
            molSYS_VAR_RBS.msg_error = New List(Of String)()
            Dim positions As List(Of Decimal) = GetBarPositions(isTop, groupIndex)
            msg_error.AddRange(molSYS_VAR_RBS.msg_error)
            Return positions
        Finally
            molSYS_VAR_RBS.SYS_RBS_Section_Info = previousInfo
            molSYS_VAR_RBS.msg_error = previousErrors
        End Try
    End Function

    ''' <summary>
    ''' Xác định khoảng lùi tâm thép từ mép tiết diện theo lớp bảo vệ, đường kính và quy ước cũ.
    ''' </summary>
    Private Function GetBarInset() As Decimal
        Dim info As cSTR_RBS_Section_Info = SYS_RBS_Section_Info
        Dim maximumDiameter As Integer = 0
        For Each isTop As Boolean In New Boolean() {True, False}
            For groupIndex As Integer = -1 To 2
                Dim bar As cSTR_RBS_RebarLayerInfo = GetSteelLayer(isTop, groupIndex)
                If EnabledQuantity(bar) > 0 Then
                    maximumDiameter = Math.Max(maximumDiameter, bar.Diameter)
                End If
            Next
        Next
        Dim physicalInset As Decimal = (info.DrawingConfig.ConcreteCover + info.Stirrup.Main.Diameter + maximumDiameter / 2) * info.ScaleFactor
        Dim legacyInset As Decimal = 52D * info.ScaleFactor
        Return Math.Max(physicalInset, legacyInset)
    End Function

    ''' <summary>
    ''' Lấy bước tim lớp thép theo chiều cao chữ của RCB_NET.
    ''' </summary>
    Private Function GetBarLayerStep() As Decimal
        Dim info As cSTR_RBS_Section_Info = SYS_RBS_Section_Info
        Return 0.8D * Get_TextHeight(25) * info.ScaleFactor
    End Function

    ''' <summary>
    ''' Kiểm tra chỗ cho một lớp bằng cùng lớp bảo vệ, bước lớp và bán kính của renderer; hoàn trả ngữ cảnh sau khi tra.
    ''' </summary>
    Friend Function Can_Place_Bar_Layer(info As cSTR_RBS_Section_Info, groupIndex As Integer) As Boolean
        Dim previousInfo As cSTR_RBS_Section_Info = SYS_RBS_Section_Info
        Try
            SYS_RBS_Section_Info = info
            Dim inset As Decimal = GetBarInset()
            Dim depth As Decimal = inset + Math.Max(0, groupIndex) * GetBarLayerStep()
            Dim radius As Decimal = GetSteelNodeRadius(info)
            Dim width As Decimal = info.Section.B * info.ScaleFactor
            Dim height As Decimal = info.Section.H * info.ScaleFactor
            Return width > 2D * inset AndAlso depth + radius < height / 2D
        Finally
            SYS_RBS_Section_Info = previousInfo
        End Try
    End Function

    ''' <summary>
    ''' Dựng các chấm thép tại vị trí đã tính và ghi chú đúng số hiệu, số lượng, đường kính.
    ''' </summary>
    Private Sub AddLongitudinalBars(drawing As KCS_DrawingObjectData, Xo As Decimal, Yo As Decimal, isTop As Boolean, groupIndex As Integer, Optional previousNotes As KCS_DrawingObjectData = Nothing)
        If Not IsSteelGroupVisible(isTop, groupIndex) Then
            Return
        End If
        Dim info As cSTR_RBS_Section_Info = SYS_RBS_Section_Info
        Dim bar As cSTR_RBS_RebarLayerInfo = GetSteelLayer(isTop, groupIndex)
        If EnabledQuantity(bar) = 0 Then
            Return
        End If
        Dim positions As List(Of Decimal) = GetBarPositions(isTop, groupIndex)
        Dim label As String = bar.Label
        Dim diameter As Integer = bar.Diameter
        Dim quantity As Integer = bar.Quantity
        If groupIndex = -1 AndAlso isTop AndAlso Not info.IsEndSection AndAlso bar.TransverseBars Is Nothing Then
            positions.Clear()
            If info.BarCapacity = ENUM_Beam_BarCapacity.BarCapacity_4Thanh_Loai2 AndAlso EnabledQuantity(GetSteelLayer(True, 0)) < 4 Then
                positions.AddRange(New Decimal() {1 / 3, 2 / 3})
            End If
            If info.BarCapacity = ENUM_Beam_BarCapacity.BarCapacity_5Thanh_Loai1 AndAlso EnabledQuantity(GetSteelLayer(True, 0)) < 5 Then
                positions.AddRange(New Decimal() {0.25, 0.75})
            End If
            If positions.Count = 0 Then
                Return
            End If
            diameter = info.DrawingConfig.TypicalTopDiameter
            quantity = 2
            label = info.DrawingConfig.TypicalTopLabel
        End If
        If msg_error.Count > 0 OrElse positions.Count = 0 Then
            Return
        End If
        Dim inset As Decimal = GetBarInset()
        Dim width As Decimal = info.Section.B * info.ScaleFactor
        Dim height As Decimal = info.Section.H * info.ScaleFactor
        Dim textHeight As Decimal = Get_TextHeight(info.DrawingConfig.DrawScale)
        Dim depth As Decimal = inset + Math.Max(0, groupIndex) * GetBarLayerStep()
        Dim radius As Decimal = GetSteelNodeRadius(info)
        If Not Can_Place_Bar_Layer(info, groupIndex) Then
            Dim sideName As String = "dưới"
            If isTop Then
                sideName = "trên"
            End If
            Dim groupName As String = "lớp " & (groupIndex + 1)
            If groupIndex = -1 Then
                groupName = "M"
            End If
            msg_error.Add("Tiết diện không đủ chỗ cho thép " & sideName & " " & groupName & ".")
            Return
        End If
        Dim direction As Decimal = -1
        Dim y As Decimal = Yo - height + depth
        If isTop Then
            direction = 1
            y = Yo - depth
        End If
        Dim leaderOffset As Decimal
        If groupIndex <= 0 Then
            Dim textOffsetFactor As Decimal = 1.2
            If groupIndex = -1 Then
                textOffsetFactor = 3.2
            End If
            leaderOffset = direction * (inset + textOffsetFactor * textHeight)
        Else
            leaderOffset = -direction * 0.8 * textHeight
            If groupIndex = 1 AndAlso EnabledQuantity(GetSteelLayer(isTop, 2)) > 0 Then
                Dim outerOffsetFactor As Decimal = 3.2D
                If EnabledQuantity(GetSteelLayer(isTop, -1)) > 0 Then
                    outerOffsetFactor += 2D
                End If
                leaderOffset = direction * (depth + outerOffsetFactor * textHeight)
            ElseIf groupIndex = 2 Then
                leaderOffset = 0.8D * textHeight
            End If
        End If
        Dim targets As New List(Of cSTR_Point)()
        For Each position As Decimal In positions
            Dim x As Decimal = Xo - width / 2 + inset + position * (width - 2 * inset)
            targets.Add(New cSTR_Point(x, y))
        Next
        If info.BarCapacity <> ENUM_Beam_BarCapacity.BarCapacity_Free Then
            For index As Integer = 1 To targets.Count - 1
                If targets(index).X - targets(index - 1).X < 2 * radius Then
                    msg_error.Add("Các thanh thép trong cùng hàng bị chồng lên nhau.")
                    Return
                End If
            Next
            If groupIndex = -1 AndAlso (Not isTop OrElse info.IsEndSection) Then
                Dim mainPositions As List(Of Decimal) = GetBarPositions(isTop, 0)
                Dim mainRadius As Decimal = GetSteelNodeRadius(info)
                For Each mPosition As Decimal In positions
                    For Each mainPosition As Decimal In mainPositions
                        If Math.Abs(mPosition - mainPosition) * (width - 2 * inset) < radius + mainRadius Then
                            msg_error.Add("Thép M trùng vị trí thép chủ; kiểm tra kiểu bố trí và số lượng thanh.")
                        End If
                    Next
                Next
                If msg_error.Count > 0 Then
                    Return
                End If
            End If
        End If
        For Each target As cSTR_Point In targets
            AddSteelNode(drawing, target, radius)
        Next
        Dim labels As List(Of String) = GetBarNoteLabels(bar, label)
        Dim noteGroupId As Integer = GetLongitudinalNoteGroupId(isTop, groupIndex)
        If bar.TransverseBars IsNot Nothing Then
            If bar.TransverseBars.Count <> targets.Count Then
                msg_error.Add("Số thanh tại mặt cắt không khớp với số điểm chỉ của lớp thép.")
                Return
            End If
            Dim groups = Enumerable.Range(0, targets.Count).GroupBy(Function(index) New With {
                Key .Mark = bar.TransverseBars(index).SH, Key .Diameter = bar.TransverseBars(index).Fi}).ToList()
            If groups.Count > 1 Then
                For index As Integer = 0 To groups.Count - 1
                    Dim group = groups(index)
                    Dim points = group.Select(Function(i) targets(i)).ToList()
                    Dim content = kcs_common.clsFunc.Return_Bar_Notes_N_Fi(points.Count, group.Key.Diameter)
                    Dim side = ENUM_RBS_NoteSide.Left
                    If points.Average(Function(point) point.X) > Xo Then side = ENUM_RBS_NoteSide.Right
                    AddBarGroupNote(drawing, Xo, Yo, Xo, points, y + leaderOffset, textHeight, group.Key.Mark, content, noteGroupId,
                                    previousNotes:=previousNotes, subgroup:=index + 1, subgroupSide:=side)
                Next
                Return
            End If
        End If
        Dim noteText As String = kcs_common.clsFunc.Return_Bar_Notes_N_Fi(quantity, diameter)
        AddBarGroupNote(drawing, Xo, Yo, Xo - width / 2 - 7 * textHeight, targets, y + leaderOffset, textHeight, label, noteText, noteGroupId, labels, previousNotes:=previousNotes)
    End Sub

    ''' <summary>
    ''' Ánh xạ phía và lớp thép sang mã nhóm ghi chú độc lập với số hiệu thanh.
    ''' </summary>
    Private Function GetLongitudinalNoteGroupId(isTop As Boolean, groupIndex As Integer) As Integer
        Select Case groupIndex
            Case 0
                If isTop Then
                    Return 3
                End If
                Return 4
            Case -1
                If isTop Then
                    Return 5
                End If
                Return 6
            Case 1
                If isTop Then
                    Return 7
                End If
                Return 8
            Case 2
                If isTop Then
                    Return 9
                End If
                Return 10
            Case Else
                Throw New ArgumentOutOfRangeException(NameOf(groupIndex))
        End Select
    End Function

    ''' <summary>
    ''' Trả về bán kính hiển thị cố định của chấm thép mặt cắt.
    ''' </summary>
    Private Function GetSteelNodeRadius(info As cSTR_RBS_Section_Info) As Decimal
        Return info.SteelNodeDisplayDiameter * info.ScaleFactor / 2D
    End Function

    ''' <summary>
    ''' Thêm chấm thép mặt cắt với màu tô và viền của thép dọc.
    ''' </summary>
    Private Sub AddSteelNode(drawing As KCS_DrawingObjectData, point As cSTR_Point, radius As Decimal)
        Dim node As New cSTR_DrawingCircle()
        node.center_point = point
        node.radius = radius
        Dim steelColor As ENUM_Color = Get_ColorIndex_byLayer(ENUM_DrawingObjectLayer.STEEL)
        node.fill_brush = steelColor
        node.stroke_color = steelColor
        node.opacity = 1D
        node.layer = ENUM_DrawingObjectLayer.STEEL_SNODE
        drawing.Add(node)
    End Sub

    ''' <summary>
    ''' Thêm nội dung ghi chú thép với căn lề và đường cơ sở chữ thống nhất.
    ''' </summary>
    Private Sub AddSteelText(drawing As KCS_DrawingObjectData, x As Decimal, y As Decimal, value As String, height As Decimal, alignment As ENUM_TextHAlign)
        Dim note As New cSTR_DrawingText()
        note.insertPoint = New cSTR_Point(x, y)
        note.text_string = value
        note.height = height
        note.width_factor = 0.65
        note.hAlign = alignment
        note.vAlign = ENUM_TextVAlign.Baseline
        note.layer = ENUM_DrawingObjectLayer.SOTHEP_TEXT
        drawing.Add(note)
    End Sub

    ''' <summary>
    ''' Kiểm tra mã nhóm có thuộc cụm ghi chú các lớp thép trên hoặc dưới hay không.
    ''' </summary>
    Private Function IsLongitudinalNoteGroup(noteGroupId As Integer) As Boolean
        Return noteGroupId >= 3 AndAlso noteGroupId <= 10
    End Function

    ''' <summary>
    ''' Kiểm tra nhóm ghi chú có thuộc phía thép trên hay không.
    ''' </summary>
    Private Function IsTopLongitudinalNoteGroup(noteGroupId As Integer) As Boolean
        Return noteGroupId = 3 OrElse noteGroupId = 5 OrElse noteGroupId = 7 OrElse noteGroupId = 9
    End Function

    ''' <summary>
    ''' Kiểm tra một lớp thép có thực sự được vẽ và có ghi chú trên mặt cắt hay không.
    ''' </summary>
    Private Function IsLongitudinalLayerNoteVisible(isTop As Boolean, groupIndex As Integer) As Boolean
        If Not IsSteelGroupVisible(isTop, groupIndex) Then
            Return False
        End If
        Dim bar As cSTR_RBS_RebarLayerInfo = GetSteelLayer(isTop, groupIndex)
        If EnabledQuantity(bar) = 0 Then
            Return False
        End If
        If groupIndex = -1 AndAlso isTop AndAlso Not SYS_RBS_Section_Info.IsEndSection Then
            Dim mainQuantity As Integer = EnabledQuantity(GetSteelLayer(True, 0))
            Dim usesFourBarLayout As Boolean = SYS_RBS_Section_Info.BarCapacity = ENUM_Beam_BarCapacity.BarCapacity_4Thanh_Loai2 AndAlso mainQuantity < 4
            Dim usesFiveBarLayout As Boolean = SYS_RBS_Section_Info.BarCapacity = ENUM_Beam_BarCapacity.BarCapacity_5Thanh_Loai1 AndAlso mainQuantity < 5
            Return usesFourBarLayout OrElse usesFiveBarLayout
        End If
        Return GetBarPositions(isTop, groupIndex).Count > 0
    End Function

    ''' <summary>
    ''' Kiểm tra nhóm con kê trên hoặc dưới có được vẽ và ghi chú hay không.
    ''' </summary>
    Private Function IsHungBarNoteVisible(isTop As Boolean) As Boolean
        Return IsSteelGroupVisible(isTop, 1) AndAlso EnabledQuantity(GetSteelLayer(isTop, 1)) >= 3
    End Function

    ''' <summary>Adapter thu vai trò thực sự có hình và ghi chú bằng chính quy tắc hiển thị của renderer; hoàn trả ngữ cảnh kể cả khi lỗi.</summary>
    Friend Function Collect_Visible_Mark_Groups(info As cSTR_RBS_Section_Info) As List(Of Integer)
        Dim previousInfo = SYS_RBS_Section_Info
        Dim previousErrors = msg_error
        Try
            SYS_RBS_Section_Info = info
            msg_error = New List(Of String)()
            Dim roles As New List(Of Integer) From {1}
            If info.Stirrup.HasAdditional Then roles.Add(2)
            For Each isTop In New Boolean() {False, True}
                roles.AddRange(GetVisibleLongitudinalNoteGroups(isTop))
                If IsHungBarNoteVisible(isTop) Then
                    If isTop Then
                        roles.Add(RBS_NoteGroup_HungBarTop)
                    Else
                        roles.Add(RBS_NoteGroup_HungBarBottom)
                    End If
                End If
            Next
            If GetMiddleBarCount(info.Section.H, info.DrawingConfig) > 0 Then
                roles.Add(12)
                roles.Add(13)
            End If
            If msg_error.Count > 0 Then
                Throw New InvalidOperationException(String.Join(vbCrLf, msg_error))
            End If
            Return roles
        Finally
            SYS_RBS_Section_Info = previousInfo
            msg_error = previousErrors
        End Try
    End Function

    ''' <summary>
    ''' Lấy các nhóm ghi chú thép đang hiển thị theo thứ tự từ gần tiết diện ra ngoài.
    ''' </summary>
    Private Function GetVisibleLongitudinalNoteGroups(isTop As Boolean) As List(Of Integer)
        Dim groupIds As List(Of Integer)
        If isTop Then
            groupIds = New List(Of Integer) From {3, 5, 7, 9}
        Else
            groupIds = New List(Of Integer) From {4, 6, 8, 10}
        End If
        Dim result As New List(Of Integer)()
        For Each groupId As Integer In groupIds
            Dim isVisible As Boolean
            Select Case groupId
                Case 3
                    isVisible = IsLongitudinalLayerNoteVisible(True, 0)
                Case 4
                    isVisible = IsLongitudinalLayerNoteVisible(False, 0)
                Case 5
                    isVisible = IsLongitudinalLayerNoteVisible(True, -1)
                Case 6
                    isVisible = IsLongitudinalLayerNoteVisible(False, -1)
                Case 7
                    isVisible = IsLongitudinalLayerNoteVisible(True, 1)
                Case 8
                    isVisible = IsLongitudinalLayerNoteVisible(False, 1)
                Case 9
                    isVisible = IsLongitudinalLayerNoteVisible(True, 2)
                Case 10
                    isVisible = IsLongitudinalLayerNoteVisible(False, 2)
            End Select
            If isVisible Then
                result.Add(groupId)
            End If
        Next
        Return result
    End Function

    ''' <summary>
    ''' Thu nhóm 3–10 vào các vị trí mẫu còn trống khi thiếu lớp, riêng từng phía/cột/vùng; trả bản sao, giữ cấu hình và bỏ qua view chỉnh tay.
    ''' </summary>
    Private Function GetCompactedLongitudinalNotePlacement(noteGroupId As Integer, source As cSTR_RBS_NotePlacement) As cSTR_RBS_NotePlacement
        Dim result As New cSTR_RBS_NotePlacement()
        result.Side = source.Side
        result.Zone = source.Zone
        result.RowIndex = source.RowIndex
        result.ColumnDistanceFactor = source.ColumnDistanceFactor
        If SYS_RBS_Keep_Note_Template_Positions OrElse Not IsLongitudinalNoteGroup(noteGroupId) Then
            Return result
        End If

        Dim isTop As Boolean = IsTopLongitudinalNoteGroup(noteGroupId)
        Dim visibleGroups = GetVisibleLongitudinalNoteGroups(isTop)
        Dim templateSlots As New List(Of KeyValuePair(Of Integer, Integer))()
        Dim candidates As New List(Of KeyValuePair(Of Integer, Integer))()
        Dim firstGroupId As Integer = 4
        If isTop Then firstGroupId = 3
        For groupId As Integer = firstGroupId To 10 Step 2
            Dim placement As cSTR_RBS_NotePlacement = GetNotePlacement(groupId)
            If placement.Side = source.Side AndAlso placement.Zone = source.Zone AndAlso placement.ColumnDistanceFactor = source.ColumnDistanceFactor Then
                Dim entry As New KeyValuePair(Of Integer, Integer)(groupId, placement.RowIndex)
                templateSlots.Add(entry)
                If visibleGroups.Contains(groupId) Then candidates.Add(entry)
            End If
        Next
        If candidates.Count = 0 Then
            Return result
        End If

        Dim rowsIncreaseAway As Boolean = source.Zone = ENUM_RBS_NoteZone.Bottom
        If source.Zone = ENUM_RBS_NoteZone.Middle Then rowsIncreaseAway = isTop
        Dim ordered As List(Of KeyValuePair(Of Integer, Integer))
        Dim orderedSlots As List(Of KeyValuePair(Of Integer, Integer))
        If rowsIncreaseAway Then
            ordered = candidates.OrderBy(Function(item) item.Value).ToList()
            orderedSlots = templateSlots.OrderBy(Function(item) item.Value).ToList()
        Else
            ordered = candidates.OrderByDescending(Function(item) item.Value).ToList()
            orderedSlots = templateSlots.OrderByDescending(Function(item) item.Value).ToList()
        End If
        Dim compactIndex As Integer = ordered.FindIndex(Function(item) item.Key = noteGroupId)
        If compactIndex < 0 Then
            Return result
        End If
        result.RowIndex = orderedSlots(compactIndex).Value
        Return result
    End Function

    ''' <summary>
    ''' Dựng các nhánh chỉ thép và một đường ngang chung, ưu tiên vị trí người dùng đã lưu.
    ''' </summary>
    Private Sub AddBarGroupNote(drawing As KCS_DrawingObjectData, sectionCentreX As Decimal, sectionTopY As Decimal, labelX As Decimal, targets As List(Of cSTR_Point), noteY As Decimal, textHeight As Decimal, label As String, note As String, noteGroupId As Integer, Optional labels As List(Of String) = Nothing, Optional fallbackAttempt As Integer = 0, Optional previousNotes As KCS_DrawingObjectData = Nothing, Optional subgroup As Integer = 0, Optional subgroupSide As ENUM_RBS_NoteSide = ENUM_RBS_NoteSide.Left)
        If targets.Count = 0 Then
            Return
        End If
        Dim noteStartIndex As Integer = drawing.Count
        Dim groupId As Integer = noteGroupId
        Dim placement As cSTR_RBS_NotePlacement = Nothing
        Dim hasSavedPlacement = SYS_RBS_Note_Placements.TryGetValue(groupId, placement)
        If hasSavedPlacement Then
            If IsLongitudinalNoteGroup(groupId) Then
                placement = GetCompactedLongitudinalNotePlacement(groupId, placement)
            End If
            If subgroup = 0 OrElse fallbackAttempt = 0 Then
                SetNotePosition(sectionCentreX, sectionTopY, textHeight, placement, labelX, noteY)
            End If
        ElseIf IsLongitudinalNoteGroup(groupId) Then
            placement = GetCompactedLongitudinalNotePlacement(groupId, GetNotePlacement(groupId))
            If fallbackAttempt = 0 Then
                SetNotePosition(sectionCentreX, sectionTopY, textHeight, placement, labelX, noteY)
            End If
        Else
            placement = New cSTR_RBS_NotePlacement()
            placement.Side = ENUM_RBS_NoteSide.Left
        End If
        If subgroup > 0 Then
            Dim distance = Math.Abs(labelX - sectionCentreX)
            If fallbackAttempt = 0 Then
                If subgroupSide = ENUM_RBS_NoteSide.Left Then
                    labelX = sectionCentreX - distance
                Else
                    labelX = sectionCentreX + distance
                End If
            End If
            placement = New cSTR_RBS_NotePlacement With {.Side = subgroupSide}
        End If
        Dim noteTargets = targets.Select(Function(point) New cSTR_Point(point.X, point.Y)).ToList()
        If groupId = 13 Then
            Dim orderedTargets = noteTargets.OrderBy(Function(point) point.Y).ToList()
            Dim collector = New List(Of cSTR_Point) From {New cSTR_Point(orderedTargets.First().X, orderedTargets.First().Y), New cSTR_Point(orderedTargets.Last().X, orderedTargets.Last().Y)}
            drawing.Add_Polyline(collector, ENUM_DrawingObjectLayer.CHI)
            RCB_Draw_Section_Ex_Add_Note_Tick(drawing, orderedTargets.First(), textHeight)
            If orderedTargets.Count > 1 Then
                RCB_Draw_Section_Ex_Add_Note_Tick(drawing, orderedTargets.Last(), textHeight)
            End If
            Dim junctionY = Math.Max(orderedTargets.First().Y, Math.Min(orderedTargets.Last().Y, noteY))
            noteTargets = New List(Of cSTR_Point) From {New cSTR_Point(orderedTargets.First().X, junctionY)}
        End If
        Dim elbowPoints As New List(Of cSTR_Point)()
        For Each target As cSTR_Point In noteTargets
            Dim direction As Decimal = -1
            If placement.Side = ENUM_RBS_NoteSide.Right Then
                direction = 1
            End If
            Dim elbowX As Decimal = target.X + direction * 0.5 * Math.Abs(noteY - target.Y)
            If placement.Side = ENUM_RBS_NoteSide.Left Then
                Dim minimumElbowX = Math.Min(target.X, labelX + 0.8D * textHeight)
                elbowX = Math.Max(minimumElbowX, Math.Min(target.X, elbowX))
            Else
                Dim maximumElbowX = Math.Max(target.X, labelX - 0.8D * textHeight)
                elbowX = Math.Min(maximumElbowX, Math.Max(target.X, elbowX))
            End If
            Dim elbow As New cSTR_Point(elbowX, noteY)
            elbowPoints.Add(elbow)
            Dim leader As New List(Of cSTR_Point) From {New cSTR_Point(target.X, target.Y), New cSTR_Point(elbow.X, elbow.Y)}
            drawing.Add_Polyline(leader, ENUM_DrawingObjectLayer.CHI)
        Next
        Dim shelfEndX = elbowPoints.Max(Function(point) point.X)
        If placement.Side = ENUM_RBS_NoteSide.Right Then
            shelfEndX = elbowPoints.Min(Function(point) point.X)
        End If
        drawing.Add_Polyline(New List(Of cSTR_Point) From {New cSTR_Point(labelX, noteY), New cSTR_Point(shelfEndX, noteY)}, ENUM_DrawingObjectLayer.CHI)
        Dim markRadius As Decimal = molRender.Draw_Rebar_Note_Ex_Get_Mark_Radius(textHeight)
        Dim circleX As Decimal = labelX - markRadius
        Dim noteTextX As Decimal = labelX + 0.4 * textHeight
        Dim noteTextAlignment As ENUM_TextHAlign = ENUM_TextHAlign.Left
        If placement.Side = ENUM_RBS_NoteSide.Right Then
            circleX = labelX + markRadius
            noteTextX = labelX - 0.4 * textHeight
            noteTextAlignment = ENUM_TextHAlign.Right
        End If
        Dim noteLabels As New List(Of String)()
        If labels IsNot Nothing Then
            For Each item As String In labels
                If Not String.IsNullOrWhiteSpace(item) AndAlso Not noteLabels.Contains(item) Then
                    noteLabels.Add(item)
                End If
            Next
        End If
        If noteLabels.Count = 0 AndAlso Not String.IsNullOrWhiteSpace(label) Then
            noteLabels.Add(label)
        End If
        Dim labelDirection As Decimal = -1
        If placement.Side = ENUM_RBS_NoteSide.Right Then
            labelDirection = 1
        End If
        For labelIndex As Integer = 0 To noteLabels.Count - 1
            Dim currentCircleX As Decimal = circleX + labelDirection * labelIndex * 2D * markRadius
            drawing.Add_Circle(currentCircleX, noteY, markRadius, ENUM_DrawingObjectLayer.SOTHEP_CIRCLE)
            Dim mark As New cSTR_DrawingText()
            mark.insertPoint = New cSTR_Point(currentCircleX, noteY)
            mark.text_string = noteLabels(labelIndex)
            mark.height = textHeight
            mark.width_factor = 0.7
            mark.hAlign = ENUM_TextHAlign.Center
            mark.vAlign = ENUM_TextVAlign.Middle
            mark.layer = ENUM_DrawingObjectLayer.SOTHEP_TEXT
            drawing.Add(mark)
        Next
        AddSteelText(drawing, noteTextX, noteY + 0.32 * textHeight, note, textHeight, noteTextAlignment)
        SetNoteGroupIdentity(drawing, noteStartIndex, groupId, subgroup)
        If SYS_RBS_Keep_Note_Template_Positions AndAlso (Not hasSavedPlacement OrElse subgroup > 0) AndAlso fallbackAttempt < 64 AndAlso RCB_Draw_Section_Ex_Has_Note_Glyph_Collision(drawing, noteStartIndex, previousNotes) Then
            For index = drawing.Count - 1 To noteStartIndex Step -1
                drawing.RemoveAt(index)
            Next
            Dim verticalDirection As Decimal = -1D
            If groupId = 3 OrElse groupId = 5 OrElse groupId = 7 OrElse groupId = 9 OrElse groupId = RBS_NoteGroup_HungBarTop Then
                verticalDirection = 1D
            End If
            Dim retryY = noteY + verticalDirection * 2D * textHeight
            AddBarGroupNote(drawing, sectionCentreX, sectionTopY, labelX, targets, retryY, textHeight, label, note, noteGroupId, labels, fallbackAttempt + 1, previousNotes, subgroup, subgroupSide)
        End If
    End Sub

    ''' <summary>
    ''' Lấy danh sách số hiệu thực không trùng của nhóm thép, dùng số hiệu nguồn khi danh sách rỗng.
    ''' </summary>
    Private Function GetBarNoteLabels(bar As cSTR_RBS_RebarLayerInfo, fallbackLabel As String) As List(Of String)
        Dim result As New List(Of String)()
        If bar IsNot Nothing AndAlso bar.Labels IsNot Nothing Then
            For Each item As String In bar.Labels
                If Not String.IsNullOrWhiteSpace(item) AndAlso Not result.Contains(item) Then
                    result.Add(item)
                End If
            Next
        End If
        If result.Count = 0 AndAlso Not String.IsNullOrWhiteSpace(fallbackLabel) Then
            result.Add(fallbackLabel)
        End If
        Return result
    End Function

    ''' <summary>
    ''' Tạo ghi chú đai bằng ký hiệu chung và thể hiện các bước đai khác nhau của nhóm mặt cắt.
    ''' </summary>
    Private Function BuildStirrupNote(prefix As String, stirrup As cSTR_RBS_StirrupInfo, activeSpacing As Integer) As String
        Dim spacings As New List(Of Integer)()
        If stirrup IsNot Nothing AndAlso stirrup.DisplaySpacings IsNot Nothing Then
            For Each spacing As Integer In stirrup.DisplaySpacings
                If spacing > 0 AndAlso Not spacings.Contains(spacing) Then
                    spacings.Add(spacing)
                End If
            Next
        End If
        If activeSpacing > 0 AndAlso Not spacings.Contains(activeSpacing) Then
            spacings.Insert(0, activeSpacing)
        End If
        If spacings.Count = 0 Then
            spacings.Add(activeSpacing)
        End If
        Dim result As String = kcs_common.clsFunc.Return_Bar_Notes_Fi_A(stirrup.Diameter, spacings(0))
        Dim quantity As Integer
        If Integer.TryParse(prefix, quantity) Then
            result = kcs_common.clsFunc.Return_Bar_Notes_N_Fi_A(quantity, stirrup.Diameter, spacings(0))
        End If
        If spacings.Count > 1 Then
            Dim remainingSpacings As IEnumerable(Of String) = spacings.Skip(1).Select(Function(value) value.ToString(CultureInfo.InvariantCulture))
            result &= " (" & String.Join(", ", remainingSpacings) & ")"
        End If
        Return result
    End Function

    ''' <summary>
    ''' Dựng con kê hoặc đai kê và cho ghi chú trỏ vào đường hình học thực tế.
    ''' </summary>
    Private Sub AddHungBars(drawing As KCS_DrawingObjectData, Xo As Decimal, Yo As Decimal, isTop As Boolean, Optional previousNotes As KCS_DrawingObjectData = Nothing)
        If Not IsSteelGroupVisible(isTop, 1) Then
            Return
        End If
        If EnabledQuantity(GetSteelLayer(isTop, 1)) < 3 Then
            Return
        End If
        Dim info As cSTR_RBS_Section_Info = SYS_RBS_Section_Info
        Dim config As cSTR_RBS_DrawingConfig = info.DrawingConfig
        Dim textHeight As Decimal = Get_TextHeight(config.DrawScale)
        Dim width As Decimal = info.Section.B * info.ScaleFactor
        Dim inset As Decimal = GetBarInset()
        Dim y As Decimal = Yo - info.Section.H * info.ScaleFactor + inset
        Dim direction As Decimal = 1
        If isTop Then
            y = Yo - inset
            direction = -1
        End If
        Dim left As Decimal = Xo - width / 2 + inset
        Dim right As Decimal = Xo + width / 2 - inset
        Dim target As cSTR_Point
        If config.HungBarAsStirrup Then
            Dim tieY = y + direction * GetBarLayerStep()
            AddHorizontalTie(drawing, left, right, tieY, config.HungBarDiameter, isTop)
            Dim tie = DirectCast(drawing.Last(), cSTR_DrawingPolyline)
            target = RCB_Draw_Section_Ex_Get_Nearest_Contour_Point(New List(Of List(Of cSTR_Point)) From {tie.points}, New cSTR_Point(Xo, tieY))
        Else
            AddRectanglePolyline(drawing, left - 0.16 * textHeight, y + direction * 0.28 * textHeight, right + 0.16 * textHeight, y + direction * 0.52 * textHeight, ENUM_DrawingObjectLayer.STIRRUP)
            target = New cSTR_Point(Xo, y + direction * 0.28D * textHeight)
        End If
        Dim hasM As Boolean = EnabledQuantity(GetSteelLayer(isTop, -1)) > 0 AndAlso info.SectionCount = 2
        Dim noteOffsetFactor As Decimal = 3.2
        If hasM Then
            noteOffsetFactor = 5.2
        End If
        If EnabledQuantity(GetSteelLayer(isTop, 2)) > 0 Then
            noteOffsetFactor += 2D
        End If
        Dim noteOffset As Decimal = inset + noteOffsetFactor * textHeight
        Dim targets As New List(Of cSTR_Point)()
        targets.Add(target)
        Dim noteGroupId As Integer = RBS_NoteGroup_HungBarBottom
        If isTop Then
            noteGroupId = RBS_NoteGroup_HungBarTop
        End If
        Dim noteText As String = kcs_common.clsFunc.Return_Bar_Notes_Fi_A(config.HungBarDiameter, config.HungBarSpacing)
        AddBarGroupNote(drawing, Xo, Yo, Xo - width / 2 - 7 * textHeight, targets, y - direction * noteOffset, textHeight, config.HungBarLabel, noteText, noteGroupId, previousNotes:=previousNotes)
    End Sub

    ''' <summary>
    ''' Dựng các lớp thép hông, đai chống phình và đường thu gom ghi chú các lớp đai.
    ''' </summary>
    Private Sub AddMiddleBars(drawing As KCS_DrawingObjectData, Xo As Decimal, Yo As Decimal, Optional previousNotes As KCS_DrawingObjectData = Nothing)
        Dim info As cSTR_RBS_Section_Info = SYS_RBS_Section_Info
        Dim config As cSTR_RBS_DrawingConfig = info.DrawingConfig
        Dim count As Integer = GetMiddleBarCount(info.Section.H, config)
        If count = 0 Then
            Return
        End If
        Dim height As Decimal = info.Section.H * info.ScaleFactor
        Dim width As Decimal = info.Section.B * info.ScaleFactor
        Dim left As Decimal = Xo - width / 2 + GetBarInset()
        Dim right As Decimal = Xo + width / 2 - GetBarInset()
        Dim stepY As Decimal = Math.Floor(height / (count + 1) / 10) * 10
        Dim centreY As Decimal = Yo - height / 2
        Dim textHeight As Decimal = Get_TextHeight(config.DrawScale)
        Dim nodeRadius As Decimal = GetSteelNodeRadius(info)
        Dim tieTargets As New List(Of cSTR_Point)()
        For index As Integer = 0 To count - 1
            Dim y As Decimal = centreY + (index - (count - 1) / 2) * stepY
            AddSteelNode(drawing, New cSTR_Point(left, y), nodeRadius)
            AddSteelNode(drawing, New cSTR_Point(right, y), nodeRadius)
            AddHorizontalTie(drawing, left, right, y, config.MiddleStirrupDiameter, False)
            Dim tie = DirectCast(drawing.Last(), cSTR_DrawingPolyline)
            Dim tieTarget = RCB_Draw_Section_Ex_Get_Nearest_Contour_Point(New List(Of List(Of cSTR_Point)) From {tie.points}, New cSTR_Point(Xo, y + 22D * info.ScaleFactor))
            tieTargets.Add(tieTarget)
        Next
        Dim referenceY As Decimal = centreY
        If count Mod 2 = 0 Then
            referenceY -= stepY / 2
        End If
        Dim targets As New List(Of cSTR_Point)()
        targets.Add(New cSTR_Point(left, referenceY))
        targets.Add(New cSTR_Point(right, referenceY))
        Dim middleBarNote As String = kcs_common.clsFunc.Return_Bar_Notes_N_Fi(2, config.MiddleBarDiameter)
        Dim middleBarLabels = config.MiddleBarLabel.Split(","c).ToList()
        AddBarGroupNote(drawing, Xo, Yo, Xo - width / 2 - 7 * textHeight, targets, referenceY - 0.8 * textHeight, textHeight, config.MiddleBarLabel, middleBarNote, 12, labels:=middleBarLabels, previousNotes:=previousNotes)
        Dim middleTieNote As String = kcs_common.clsFunc.Return_Bar_Notes_Fi_A(config.MiddleStirrupDiameter, config.MiddleStirrupSpacing)
        If count > 1 Then
            middleTieNote = kcs_common.clsFunc.Return_Bar_Notes_N_Fi_A(count, config.MiddleStirrupDiameter, config.MiddleStirrupSpacing)
        End If
        AddBarGroupNote(drawing, Xo, Yo, Xo - width / 2 - 7 * textHeight, tieTargets, referenceY + 1.2 * textHeight, textHeight, config.MiddleStirrupLabel, middleTieNote, 13, previousNotes:=previousNotes)
    End Sub

    ''' <summary>
    ''' Dựng hình đai ngang chống phình hoặc con kê với hai đầu uốn theo hướng yêu cầu.
    ''' </summary>
    Private Sub AddHorizontalTie(drawing As KCS_DrawingObjectData, left As Decimal, right As Decimal, y As Decimal, diameter As Integer, flip As Boolean)
        Dim radius As Decimal = 22D * SYS_RBS_Section_Info.ScaleFactor
        Dim direction As Decimal = 1
        If flip Then
            direction = -1
        End If

        Const arcSegmentCount As Integer = 16
        Dim points As New List(Of cSTR_Point)()
        points.Add(New cSTR_Point(left + radius, y - direction * radius))
        points.Add(New cSTR_Point(left, y - direction * radius))

        For segmentIndex As Integer = 1 To arcSegmentCount - 1
            Dim angle As Double = -Math.PI / 2 - segmentIndex * Math.PI / arcSegmentCount
            Dim pointX As Decimal = left + radius * CDec(Math.Cos(angle))
            Dim pointY As Decimal = y + direction * radius * CDec(Math.Sin(angle))
            points.Add(New cSTR_Point(pointX, pointY))
        Next

        points.Add(New cSTR_Point(left, y + direction * radius))
        points.Add(New cSTR_Point(right, y + direction * radius))

        For segmentIndex As Integer = 1 To arcSegmentCount - 1
            Dim angle As Double = Math.PI / 2 - segmentIndex * Math.PI / arcSegmentCount
            Dim pointX As Decimal = right + radius * CDec(Math.Cos(angle))
            Dim pointY As Decimal = y + direction * radius * CDec(Math.Sin(angle))
            points.Add(New cSTR_Point(pointX, pointY))
        Next

        points.Add(New cSTR_Point(right, y - direction * radius))
        points.Add(New cSTR_Point(right - radius, y - direction * radius))
        drawing.Add_Polyline(points, ENUM_DrawingObjectLayer.STIRRUP)
    End Sub


    ''' <summary>
    ''' Dựng ghi chú đai thẳng hàng; nối tới đường đai thật khi dòng đã lưu nằm ngoài phạm vi đai.
    ''' </summary>
    Private Sub AddStirrupNote(drawing As KCS_DrawingObjectData, sectionCentreX As Decimal, sectionTopY As Decimal, hoops As List(Of cSTR_DrawingStructureElement_Stirrup_Round), textHeight As Decimal, barLabel As String, noteText As String, noteGroupId As Integer, columnPlacement As cSTR_RBS_NotePlacement, Optional barLabels As List(Of String) = Nothing, Optional fallbackAttempt As Integer = 0)
        If hoops.Count = 0 Then
            Return
        End If
        Dim noteStartIndex As Integer = drawing.Count
        Dim placement As cSTR_RBS_NotePlacement = Nothing
        Dim hasSavedPlacement = SYS_RBS_Note_Placements.TryGetValue(noteGroupId, placement)
        Dim effectivePlacement As New cSTR_RBS_NotePlacement()
        effectivePlacement.Side = columnPlacement.Side
        effectivePlacement.ColumnDistanceFactor = columnPlacement.ColumnDistanceFactor
        Dim noteY = RCB_Draw_Section_Ex_Get_Stirrup_Note_Y(SYS_RBS_Section_Info, sectionTopY, textHeight, noteGroupId)
        If Not hasSavedPlacement Then
            noteY -= fallbackAttempt * 2D * textHeight
        End If
        Dim sectionHalfWidth = SYS_RBS_Section_Info.Section.B * SYS_RBS_Section_Info.ScaleFactor / 2D
        Dim leaderStartX = sectionCentreX - sectionHalfWidth - effectivePlacement.ColumnDistanceFactor * textHeight
        If effectivePlacement.Side = ENUM_RBS_NoteSide.Right Then
            leaderStartX = sectionCentreX + sectionHalfWidth + effectivePlacement.ColumnDistanceFactor * textHeight
        End If
        Dim targets = RCB_Draw_Section_Ex_Get_Stirrup_Note_Targets(hoops, noteY, effectivePlacement.Side)
        Dim shelfEndX = targets.Max(Function(point) point.X)
        If effectivePlacement.Side = ENUM_RBS_NoteSide.Right Then
            shelfEndX = targets.Min(Function(point) point.X)
        End If
        drawing.Add_Polyline(New List(Of cSTR_Point) From {New cSTR_Point(leaderStartX, noteY), New cSTR_Point(shelfEndX, noteY)}, ENUM_DrawingObjectLayer.CHI)
        For Each target In targets
            If Math.Abs(target.Y - noteY) > 0.001D Then
                Dim branch As New List(Of cSTR_Point) From {New cSTR_Point(target.X, target.Y), New cSTR_Point(target.X, noteY)}
                drawing.Add_Polyline(branch, ENUM_DrawingObjectLayer.CHI)
            End If
            RCB_Draw_Section_Ex_Add_Note_Tick(drawing, target, textHeight)
        Next

        Dim barCircleRadius As Decimal = molRender.Draw_Rebar_Note_Ex_Get_Mark_Radius(textHeight)
        Dim barCircleX As Decimal = leaderStartX - barCircleRadius
        Dim noteTextX As Decimal = leaderStartX + 0.4 * textHeight
        Dim noteTextAlignment As ENUM_TextHAlign = ENUM_TextHAlign.Left
        If effectivePlacement.Side = ENUM_RBS_NoteSide.Right Then
            barCircleX = leaderStartX + barCircleRadius
            noteTextX = leaderStartX - 0.4 * textHeight
            noteTextAlignment = ENUM_TextHAlign.Right
        End If
        Dim noteLabels As New List(Of String)()
        If barLabels IsNot Nothing Then
            For Each label As String In barLabels
                If Not String.IsNullOrWhiteSpace(label) AndAlso Not noteLabels.Contains(label) Then
                    noteLabels.Add(label)
                End If
            Next
        End If
        If noteLabels.Count = 0 AndAlso Not String.IsNullOrWhiteSpace(barLabel) Then
            noteLabels.Add(barLabel)
        End If
        Dim labelDirection As Decimal = -1D
        If effectivePlacement.Side = ENUM_RBS_NoteSide.Right Then
            labelDirection = 1D
        End If
        For labelIndex As Integer = 0 To noteLabels.Count - 1
            Dim currentCircleX As Decimal = barCircleX + labelDirection * labelIndex * 2D * barCircleRadius
            drawing.Add_Circle(currentCircleX, noteY, barCircleRadius, ENUM_DrawingObjectLayer.SOTHEP_CIRCLE)

            Dim barLabelObject As New cSTR_DrawingText()
            barLabelObject.insertPoint = New cSTR_Point(currentCircleX, noteY)
            barLabelObject.text_string = noteLabels(labelIndex)
            barLabelObject.height = textHeight
            barLabelObject.width_factor = 0.7
            barLabelObject.rotate = 0
            barLabelObject.vAlign = ENUM_TextVAlign.Middle
            barLabelObject.hAlign = ENUM_TextHAlign.Center
            barLabelObject.layer = ENUM_DrawingObjectLayer.SOTHEP_TEXT
            drawing.Add(barLabelObject)
        Next

        Dim noteObject As New cSTR_DrawingText()
        noteObject.insertPoint = New cSTR_Point(noteTextX, noteY + 0.32 * textHeight)
        noteObject.text_string = noteText
        noteObject.height = textHeight
        noteObject.width_factor = 0.65
        noteObject.rotate = 0
        noteObject.vAlign = ENUM_TextVAlign.Baseline
        noteObject.hAlign = noteTextAlignment
        noteObject.layer = ENUM_DrawingObjectLayer.SOTHEP_TEXT
        drawing.Add(noteObject)
        SetNoteGroupIdentity(drawing, noteStartIndex, noteGroupId)
        If SYS_RBS_Keep_Note_Template_Positions AndAlso Not hasSavedPlacement AndAlso fallbackAttempt < 64 AndAlso RCB_Draw_Section_Ex_Has_Note_Glyph_Collision(drawing, noteStartIndex, Nothing) Then
            For index = drawing.Count - 1 To noteStartIndex Step -1
                drawing.RemoveAt(index)
            Next
            AddStirrupNote(drawing, sectionCentreX, sectionTopY, hoops, textHeight, barLabel, noteText, noteGroupId, columnPlacement, barLabels, fallbackAttempt + 1)
        End If
    End Sub

    ''' <summary>
    ''' Kiểm tra ghi chú mới có chồng vòng tròn hoặc nội dung của các ghi chú đã vẽ trước đó hay không.
    ''' </summary>
    Private Function RCB_Draw_Section_Ex_Has_Note_Glyph_Collision(drawing As KCS_DrawingObjectData, startIndex As Integer, previousNotes As KCS_DrawingObjectData) As Boolean
        Dim candidateBounds As New List(Of System.Windows.Rect)()
        Dim occupiedBounds As New List(Of System.Windows.Rect)()
        For index = 0 To drawing.Count - 1
            Dim item = drawing(index)
            Dim isGlyph = TypeOf item Is cSTR_DrawingCircle AndAlso item.layer = ENUM_DrawingObjectLayer.SOTHEP_CIRCLE
            If TypeOf item Is cSTR_DrawingText AndAlso item.layer = ENUM_DrawingObjectLayer.SOTHEP_TEXT Then
                isGlyph = DirectCast(item, cSTR_DrawingText).vAlign = ENUM_TextVAlign.Baseline
            End If
            If Not isGlyph Then
                Continue For
            End If
            If index >= startIndex Then
                candidateBounds.Add(clsRCB_TextMeasure.Get_Bounds(item))
            Else
                occupiedBounds.Add(clsRCB_TextMeasure.Get_Bounds(item))
            End If
        Next
        If previousNotes IsNot Nothing AndAlso Not Object.ReferenceEquals(previousNotes, drawing) Then
            For Each item In previousNotes
                Dim isGlyph = TypeOf item Is cSTR_DrawingCircle AndAlso item.layer = ENUM_DrawingObjectLayer.SOTHEP_CIRCLE
                If TypeOf item Is cSTR_DrawingText AndAlso item.layer = ENUM_DrawingObjectLayer.SOTHEP_TEXT Then
                    isGlyph = DirectCast(item, cSTR_DrawingText).vAlign = ENUM_TextVAlign.Baseline
                End If
                If isGlyph Then
                    occupiedBounds.Add(clsRCB_TextMeasure.Get_Bounds(item))
                End If
            Next
        End If
        For Each candidate In candidateBounds
            For Each occupied In occupiedBounds
                Dim intersection = System.Windows.Rect.Intersect(candidate, occupied)
                If Not intersection.IsEmpty AndAlso intersection.Width > 0.001 AndAlso intersection.Height > 0.001 Then
                    Return True
                End If
            Next
        Next
        Return False
    End Function

    ''' <summary>
    ''' Lấy cao độ hàng gốc theo thép K, thép hông và hàng đã lưu; dùng cùng mốc khi dựng lần đầu hoặc bố trí lại tick.
    ''' </summary>
    Friend Function RCB_Draw_Section_Ex_Get_Stirrup_Note_Y(info As cSTR_RBS_Section_Info, sectionTopY As Decimal, textHeight As Decimal, noteGroupId As Integer) As Decimal
        Dim height = info.Section.H * info.ScaleFactor
        Dim result = sectionTopY - height / 2D
        Dim count = GetMiddleBarCount(info.Section.H, info.DrawingConfig)
        If count = 0 Then
            Dim inset = (info.DrawingConfig.ConcreteCover + info.Stirrup.Main.Diameter / 2D) * info.ScaleFactor
            Dim hasTopK = EnabledQuantity(GetSteelLayer(True, 1, info)) > 0
            Dim hasBottomK = EnabledQuantity(GetSteelLayer(False, 1, info)) > 0
            If hasTopK AndAlso Not hasBottomK Then
                result -= inset / 2D + 1.4D * textHeight
            ElseIf hasBottomK AndAlso Not hasTopK Then
                result += inset / 2D + 1.4D * textHeight
            End If
        ElseIf count = 1 Then
            result -= 2.8D * textHeight
        ElseIf count Mod 2 = 1 Then
            result += 3.2D * textHeight
        Else
            Dim stepY = Math.Floor(height / (count + 1) / 10D) * 10D
            result += 3.2D * textHeight - stepY / 2D
        End If
        If info.Stirrup.HasAdditional Then
            result += 2D * textHeight
        End If
        If noteGroupId = 2 Then result -= 2D * textHeight
        Dim placement As cSTR_RBS_NotePlacement = Nothing
        If SYS_RBS_Note_Placements.TryGetValue(noteGroupId, placement) Then
            Dim unusedX As Decimal
            SetNotePosition(0D, sectionTopY, textHeight, placement, unusedX, result, info)
        End If
        Return result
    End Function

    ''' <summary>
    ''' Tìm điểm chỉ đai trên từng đường đai thực theo phía đặt và cao độ ghi chú.
    ''' </summary>
    Private Function RCB_Draw_Section_Ex_Get_Stirrup_Note_Targets(hoops As List(Of cSTR_DrawingStructureElement_Stirrup_Round), noteY As Decimal, side As ENUM_RBS_NoteSide) As List(Of cSTR_Point)
        Dim targets As New List(Of cSTR_Point)()
        For Each hoop In hoops
            Dim contours = RCB_Draw_Section_Ex_Get_Stirrup_Contour(hoop, SYS_RBS_Section_Info.DrawingConfig.DrawScale)
            Dim target = RCB_Draw_Section_Ex_Get_Stirrup_Intersection(contours, noteY, side)
            If target Is Nothing Then
                Dim bounds = hoop.Get_Bounds()
                Dim referenceX = CDec(bounds.Left)
                If side = ENUM_RBS_NoteSide.Right Then
                    referenceX = CDec(bounds.Right)
                End If
                target = RCB_Draw_Section_Ex_Get_Nearest_Contour_Point(contours, New cSTR_Point(referenceX, noteY))
            End If
            If Not targets.Any(Function(point) Math.Abs(point.X - target.X) <= 0.001D AndAlso Math.Abs(point.Y - target.Y) <= 0.001D) Then
                targets.Add(New cSTR_Point(target.X, target.Y))
            End If
        Next
        Return targets
    End Function

    ''' <summary>Lấy giao điểm ngoài cùng phía ghi chú của một đường bao đai tại cao độ Y, đơn vị mm; trả Nothing nếu hàng không cắt đai.</summary>
    Friend Function RCB_Draw_Section_Ex_Get_Stirrup_Intersection(contours As List(Of List(Of cSTR_Point)), noteY As Decimal, side As ENUM_RBS_NoteSide) As cSTR_Point
        Dim target As cSTR_Point = Nothing
        For Each contour In contours
            For index = 1 To contour.Count - 1
                Dim first = contour(index - 1)
                Dim last = contour(index)
                If noteY < Math.Min(first.Y, last.Y) OrElse noteY > Math.Max(first.Y, last.Y) Then Continue For
                Dim x As Decimal
                If first.Y = last.Y Then
                    x = Math.Min(first.X, last.X)
                    If side = ENUM_RBS_NoteSide.Right Then x = Math.Max(first.X, last.X)
                Else
                    x = first.X + (noteY - first.Y) * (last.X - first.X) / (last.Y - first.Y)
                End If
                If target Is Nothing OrElse (side = ENUM_RBS_NoteSide.Left AndAlso x < target.X) OrElse (side = ENUM_RBS_NoteSide.Right AndAlso x > target.X) Then
                    target = New cSTR_Point(x, noteY)
                End If
            Next
        Next
        Return target
    End Function

    ''' <summary>
    ''' Lấy đường bao đai từ bộ vẽ chung để giữ đúng hình uốn và bán kính góc.
    ''' </summary>
    Friend Function RCB_Draw_Section_Ex_Get_Stirrup_Contour(hoop As cSTR_DrawingStructureElement_Stirrup_Round, drawScale As Integer) As List(Of List(Of cSTR_Point))
        Dim viewport As New kcs_drawingvisual.KCS_Viewport2D()
        viewport.DrawingScale = drawScale
        Dim visual As New kcs_drawingvisual.KCS_DrawingVisual(viewport)
        visual.Draw(New List(Of cSTR_DrawingObject) From {hoop})
        Dim result As New List(Of List(Of cSTR_Point))()
        RCB_Draw_Section_Ex_Collect_Contour_Geometry(visual.Drawing, result)
        Return result
    End Function

    ''' <summary>
    ''' Duyệt các nhóm hình đã render và thu gom đường hình học dùng để xác định điểm chỉ đai.
    ''' </summary>
    Private Sub RCB_Draw_Section_Ex_Collect_Contour_Geometry(rendered As System.Windows.Media.DrawingGroup, result As List(Of List(Of cSTR_Point)))
        For Each item As System.Windows.Media.Drawing In rendered.Children
            If TypeOf item Is System.Windows.Media.DrawingGroup Then
                RCB_Draw_Section_Ex_Collect_Contour_Geometry(DirectCast(item, System.Windows.Media.DrawingGroup), result)
            ElseIf TypeOf item Is System.Windows.Media.GeometryDrawing Then
                Dim geometryDrawing = DirectCast(item, System.Windows.Media.GeometryDrawing)
                RCB_Draw_Section_Ex_Collect_Flattened_Contour(geometryDrawing.Geometry, result)
            End If
        Next
    End Sub

    ''' <summary>
    ''' Chuyển đường hình học có cung uốn thành các đoạn nhỏ để tìm giao điểm và điểm gần nhất.
    ''' </summary>
    Private Sub RCB_Draw_Section_Ex_Collect_Flattened_Contour(geometry As System.Windows.Media.Geometry, result As List(Of List(Of cSTR_Point)))
        Dim pathCopy = System.Windows.Media.PathGeometry.CreateFromGeometry(geometry).Clone()
        For Each sourceFigure In pathCopy.Figures
            sourceFigure.IsFilled = True
        Next
        Dim flattened = pathCopy.GetFlattenedPathGeometry(0.001, System.Windows.Media.ToleranceType.Absolute)
        For Each figure In flattened.Figures
            Dim points As New List(Of cSTR_Point) From {New cSTR_Point(CDec(figure.StartPoint.X), CDec(figure.StartPoint.Y))}
            For Each segment In figure.Segments
                If TypeOf segment Is System.Windows.Media.PolyLineSegment Then
                    For Each point In DirectCast(segment, System.Windows.Media.PolyLineSegment).Points
                        points.Add(New cSTR_Point(CDec(point.X), CDec(point.Y)))
                    Next
                ElseIf TypeOf segment Is System.Windows.Media.LineSegment Then
                    Dim point = DirectCast(segment, System.Windows.Media.LineSegment).Point
                    points.Add(New cSTR_Point(CDec(point.X), CDec(point.Y)))
                End If
            Next
            If figure.IsClosed Then
                points.Add(New cSTR_Point(points(0).X, points(0).Y))
            End If
            result.Add(points)
        Next
    End Sub

    ''' <summary>
    ''' Chiếu điểm tham chiếu lên các đoạn đường bao và trả vị trí gần nhất.
    ''' </summary>
    Private Function RCB_Draw_Section_Ex_Get_Nearest_Contour_Point(contours As List(Of List(Of cSTR_Point)), reference As cSTR_Point) As cSTR_Point
        Dim result As cSTR_Point = Nothing
        Dim minimumDistance = Decimal.MaxValue
        For Each contour In contours
            For index = 1 To contour.Count - 1
                Dim first = contour(index - 1)
                Dim last = contour(index)
                Dim dx = last.X - first.X
                Dim dy = last.Y - first.Y
                Dim lengthSquared = dx * dx + dy * dy
                Dim ratio As Decimal = 0
                If lengthSquared > 0 Then
                    ratio = ((reference.X - first.X) * dx + (reference.Y - first.Y) * dy) / lengthSquared
                    ratio = Math.Max(0D, Math.Min(1D, ratio))
                End If
                Dim x = first.X + ratio * dx
                Dim y = first.Y + ratio * dy
                Dim distance = (reference.X - x) * (reference.X - x) + (reference.Y - y) * (reference.Y - y)
                If distance < minimumDistance Then
                    result = New cSTR_Point(x, y)
                    minimumDistance = distance
                End If
            Next
        Next
        Return result
    End Function

    ''' <summary>
    ''' Thêm vạch chỉ xiên 45 độ tại điểm đai hoặc điểm thu gom ghi chú.
    ''' </summary>
    Friend Sub RCB_Draw_Section_Ex_Add_Note_Tick(drawing As KCS_DrawingObjectData, target As cSTR_Point, textHeight As Decimal)
        Dim offset = 0.32D * textHeight
        drawing.Add_Line(target.X - offset, target.Y - offset, target.X + offset, target.Y + offset, ENUM_DrawingObjectLayer.CHI)
    End Sub

    ''' <summary>
    ''' Lấy vị trí đã lưu hoặc trả giá trị xem trước mặc định mà không ghi thêm vào cấu hình.
    ''' </summary>
    Friend Function GetNotePlacement(labelNumber As Integer) As cSTR_RBS_NotePlacement
        If SYS_RBS_Note_Placements.ContainsKey(labelNumber) Then
            Return SYS_RBS_Note_Placements(labelNumber)
        End If
        Dim placement As New cSTR_RBS_NotePlacement()
        placement.Side = ENUM_RBS_NoteSide.Left
        placement.RowIndex = 0
        placement.ColumnDistanceFactor = 7
        If labelNumber = 3 OrElse labelNumber = 5 OrElse labelNumber = 7 OrElse labelNumber = 9 OrElse labelNumber = RBS_NoteGroup_HungBarTop Then
            placement.Zone = ENUM_RBS_NoteZone.Top
            placement.RowIndex = GetDefaultNoteRow(labelNumber)
        ElseIf labelNumber = 4 OrElse labelNumber = 6 OrElse labelNumber = 8 OrElse labelNumber = 10 OrElse labelNumber = RBS_NoteGroup_HungBarBottom Then
            placement.Zone = ENUM_RBS_NoteZone.Bottom
            placement.RowIndex = GetDefaultNoteRow(labelNumber)
        Else
            placement.Zone = ENUM_RBS_NoteZone.Middle
            placement.RowIndex = GetDefaultNoteRow(labelNumber)
        End If
        Return placement
    End Function

    ''' <summary>
    ''' Trả thứ tự dòng mặc định của từng nhóm ghi chú trong lưới chỉnh sửa.
    ''' </summary>
    Private Function GetDefaultNoteRow(labelNumber As Integer) As Integer
        Select Case labelNumber
            Case 9, 4, 1
                Return 1
            Case 7, 6, 2
                Return 3
            Case 5, 8, 12
                Return 5
            Case 3, 10, 13
                Return 7
            Case RBS_NoteGroup_HungBarTop, RBS_NoteGroup_HungBarBottom
                Return 9
            Case Else
                Return 1
        End Select
    End Function

    ''' <summary>
    ''' Chuyển phía đặt, vùng và dòng đã chọn thành tọa độ ghi chú trên mặt cắt.
    ''' </summary>
    Private Sub SetNotePosition(sectionCentreX As Decimal, sectionTopY As Decimal, textHeight As Decimal, placement As cSTR_RBS_NotePlacement, ByRef labelX As Decimal, ByRef noteY As Decimal, Optional info As cSTR_RBS_Section_Info = Nothing)
        If info Is Nothing Then info = SYS_RBS_Section_Info
        Dim sectionWidth As Decimal = info.Section.B * info.ScaleFactor
        Dim sectionHeight As Decimal = info.Section.H * info.ScaleFactor
        Dim rowSpacing As Decimal = textHeight
        Dim columnDistance As Decimal = placement.ColumnDistanceFactor * textHeight
        If placement.Side = ENUM_RBS_NoteSide.Left Then
            labelX = sectionCentreX - sectionWidth / 2 - columnDistance
        Else
            labelX = sectionCentreX + sectionWidth / 2 + columnDistance
        End If
        Dim middleRowCount As Integer = Math.Max(1, CInt(Math.Floor(sectionHeight / textHeight)))
        Dim globalRow As Integer = placement.RowIndex
        If placement.Zone = ENUM_RBS_NoteZone.Middle Then
            globalRow = 9 + placement.RowIndex
        ElseIf placement.Zone = ENUM_RBS_NoteZone.Bottom Then
            globalRow = 9 + middleRowCount + placement.RowIndex
        End If
        Dim firstRowY As Decimal = sectionTopY + 9.2 * textHeight
        noteY = firstRowY - (globalRow - 1) * rowSpacing
        If placement.Zone = ENUM_RBS_NoteZone.Bottom AndAlso info.IsFoundationBeam Then
            Dim blindingThickness As Decimal = SYS_KCS_CONFIG_Detail_LotMong_T1 * info.ScaleFactor
            Dim blindingBottomY As Decimal = sectionTopY - sectionHeight - blindingThickness
            Dim bottomNoteY As Decimal = blindingBottomY - placement.RowIndex * rowSpacing
            noteY = Math.Min(noteY, bottomNoteY)
        End If
    End Sub

    ''' <summary>
    ''' Gán mã nhóm chung cho các phần của ghi chú để có thể chọn cả cụm trên bản vẽ.
    ''' </summary>
    Private Sub SetNoteGroupIdentity(drawing As KCS_DrawingObjectData, startIndex As Integer, labelNumber As Integer, Optional subgroup As Integer = 0)
        Dim identity As New cSTR_DrawingObject_IndentifyData()
        identity.object_id = labelNumber
        identity.object_type = ENUM_ElementType.Beam
        identity.object_part_id = labelNumber + 100 * subgroup
        identity.order_id = 1000 + labelNumber
        For index As Integer = startIndex To drawing.Count - 1
            drawing(index).indentify_data = identity
            drawing(index).is_ForSelectObject = True
        Next
    End Sub

    ''' <summary>Thêm đa giác bê tông thân dầm hoặc tai sàn để palette Revit tô nền và xén hatch. Vùng này dành riêng cho preview.</summary>
    Private Sub RCB_Draw_Section_Ex_Border_Ex_Add_Concrete_Region(drawing As KCS_DrawingObjectData, points As List(Of cSTR_Point))
        Dim region As New cSTR_DrawingPolygon With {
            .points = points, .layer = ENUM_DrawingObjectLayer.Concrete_Region,
            .fill_brush = ENUM_Color.None, .stroke_color = ENUM_Color.None,
            .suppress_stroke = True, .is_NotForCAD = True, .is_ForSelectObject = False,
            .order_id = -2, .indentify_data = New cSTR_DrawingObject_IndentifyData With {.object_type = ENUM_ElementType.Beam}}
        drawing.Add(region)
    End Sub

    ''' <summary>
    ''' Dựng đường bao tiết diện với sàn hai phía hoặc lớp bê tông lót cho dầm móng.
    ''' </summary>
    Private Sub AddSectionBorder(drawing As KCS_DrawingObjectData, x1 As Decimal, x2 As Decimal, x3 As Decimal, x4 As Decimal, y1 As Decimal, y2 As Decimal, y3 As Decimal, y4 As Decimal, y5 As Decimal, y6 As Decimal, hasLeftSlab As Boolean, hasRightSlab As Boolean, isFoundationBeam As Boolean, blindingThickness As Decimal, blindingProjection As Decimal)
        If isFoundationBeam Then
            AddFoundationBeamBorder(drawing, x1, x2, x3, x4, y1, y2, y3, y4, y5, y6, hasLeftSlab, hasRightSlab)
            AddRectanglePolyline(drawing, x1 - blindingProjection, y2, x2 + blindingProjection, y2 - blindingThickness, ENUM_DrawingObjectLayer.BORDER)
            Return
        End If

        If hasLeftSlab AndAlso hasRightSlab Then
            Dim topPoints As New List(Of cSTR_Point)()
            topPoints.Add(New cSTR_Point(x3, y3))
            topPoints.Add(New cSTR_Point(x1, y3))
            topPoints.Add(New cSTR_Point(x1, y1))
            topPoints.Add(New cSTR_Point(x2, y1))
            topPoints.Add(New cSTR_Point(x2, y5))
            topPoints.Add(New cSTR_Point(x4, y5))
            drawing.Add_Polyline(topPoints, ENUM_DrawingObjectLayer.BORDER)

            Dim bottomPoints As New List(Of cSTR_Point)()
            bottomPoints.Add(New cSTR_Point(x3, y4))
            bottomPoints.Add(New cSTR_Point(x1, y4))
            bottomPoints.Add(New cSTR_Point(x1, y2))
            bottomPoints.Add(New cSTR_Point(x2, y2))
            bottomPoints.Add(New cSTR_Point(x2, y6))
            bottomPoints.Add(New cSTR_Point(x4, y6))
            drawing.Add_Polyline(bottomPoints, ENUM_DrawingObjectLayer.BORDER)
            Return
        End If

        If hasLeftSlab Then
            Dim borderPoints As New List(Of cSTR_Point)()
            borderPoints.Add(New cSTR_Point(x3, y3))
            borderPoints.Add(New cSTR_Point(x1, y3))
            borderPoints.Add(New cSTR_Point(x1, y1))
            borderPoints.Add(New cSTR_Point(x2, y1))
            borderPoints.Add(New cSTR_Point(x2, y2))
            borderPoints.Add(New cSTR_Point(x1, y2))
            borderPoints.Add(New cSTR_Point(x1, y4))
            borderPoints.Add(New cSTR_Point(x3, y4))
            drawing.Add_Polyline(borderPoints, ENUM_DrawingObjectLayer.BORDER)
            Return
        End If

        If hasRightSlab Then
            Dim borderPoints As New List(Of cSTR_Point)()
            borderPoints.Add(New cSTR_Point(x4, y5))
            borderPoints.Add(New cSTR_Point(x2, y5))
            borderPoints.Add(New cSTR_Point(x2, y1))
            borderPoints.Add(New cSTR_Point(x1, y1))
            borderPoints.Add(New cSTR_Point(x1, y2))
            borderPoints.Add(New cSTR_Point(x2, y2))
            borderPoints.Add(New cSTR_Point(x2, y6))
            borderPoints.Add(New cSTR_Point(x4, y6))
            drawing.Add_Polyline(borderPoints, ENUM_DrawingObjectLayer.BORDER)
            Return
        End If

        AddRectanglePolyline(drawing, x1, y1, x2, y2, ENUM_DrawingObjectLayer.BORDER)
    End Sub

    ''' <summary>
    ''' Dựng đường bao dầm móng theo trạng thái sàn và các mép hình học đã tính.
    ''' </summary>
    Private Sub AddFoundationBeamBorder(drawing As KCS_DrawingObjectData, x1 As Decimal, x2 As Decimal, x3 As Decimal, x4 As Decimal, y1 As Decimal, y2 As Decimal, y3 As Decimal, y4 As Decimal, y5 As Decimal, y6 As Decimal, hasLeftSlab As Boolean, hasRightSlab As Boolean)
        Dim topPoints As New List(Of cSTR_Point)()
        If hasLeftSlab Then
            topPoints.Add(New cSTR_Point(x3, y3))
            topPoints.Add(New cSTR_Point(x1, y3))
        Else
            topPoints.Add(New cSTR_Point(x1, y2))
        End If
        topPoints.Add(New cSTR_Point(x1, y1))
        topPoints.Add(New cSTR_Point(x2, y1))
        If hasRightSlab Then
            topPoints.Add(New cSTR_Point(x2, y5))
            topPoints.Add(New cSTR_Point(x4, y5))
        Else
            topPoints.Add(New cSTR_Point(x2, y2))
        End If
        drawing.Add_Polyline(topPoints, ENUM_DrawingObjectLayer.BORDER)

        If hasLeftSlab Then
            Dim leftBottomPoints As New List(Of cSTR_Point)()
            leftBottomPoints.Add(New cSTR_Point(x3, y4))
            leftBottomPoints.Add(New cSTR_Point(x1, y4))
            leftBottomPoints.Add(New cSTR_Point(x1, y2))
            drawing.Add_Polyline(leftBottomPoints, ENUM_DrawingObjectLayer.BORDER)
        End If

        If hasRightSlab Then
            Dim rightBottomPoints As New List(Of cSTR_Point)()
            rightBottomPoints.Add(New cSTR_Point(x2, y2))
            rightBottomPoints.Add(New cSTR_Point(x2, y6))
            rightBottomPoints.Add(New cSTR_Point(x4, y6))
            drawing.Add_Polyline(rightBottomPoints, ENUM_DrawingObjectLayer.BORDER)
        End If
    End Sub

    ''' <summary>
    ''' Thêm đường bao hình chữ nhật đóng kín vào lớp bản vẽ được chỉ định.
    ''' </summary>
    Private Sub AddRectanglePolyline(drawing As KCS_DrawingObjectData, x1 As Decimal, y1 As Decimal, x2 As Decimal, y2 As Decimal, layer As ENUM_DrawingObjectLayer)
        Dim points As List(Of cSTR_Point) = Convert_REC_to_Point_List(x1, y1, x2, y2)
        drawing.Add_Polyline(points, layer, is_closed:=True)
    End Sub

    ''' <summary>
    ''' Thêm kích thước ngang giữa hai tọa độ khác nhau theo tỷ lệ hình học hiện tại.
    ''' </summary>
    Private Sub AddDimX(drawing As KCS_DrawingObjectData, drawScale As Integer, scaleFactor As Decimal, x1 As Decimal, x2 As Decimal, y As Decimal, offset As Decimal)
        If x1 = x2 Then
            Return
        End If
        Dim dimensionStartX As Decimal = Math.Min(x1, x2)
        Dim dimensionEndX As Decimal = Math.Max(x1, x2)
        AddDimension(drawing, drawScale, scaleFactor, dimensionStartX, y, dimensionEndX, y, offset, ENUM_Direction.X)
    End Sub

    ''' <summary>
    ''' Thêm kích thước đứng giữa hai cao độ khác nhau theo tỷ lệ hình học hiện tại.
    ''' </summary>
    Private Sub AddDimY(drawing As KCS_DrawingObjectData, drawScale As Integer, scaleFactor As Decimal, x As Decimal, y1 As Decimal, y2 As Decimal, offset As Decimal)
        If y1 = y2 Then
            Return
        End If
        Dim dimensionStartY As Decimal = Math.Min(y1, y2)
        Dim dimensionEndY As Decimal = Math.Max(y1, y2)
        Dim dimensionOffset As Decimal = -offset
        AddDimension(drawing, drawScale, scaleFactor, x, dimensionStartY, x, dimensionEndY, dimensionOffset, ENUM_Direction.Y)
    End Sub

    ''' <summary>
    ''' Tạo kích thước qua Add_DIM_X/Add_DIM_Y dùng chung, giữ phía chân kích thước và hệ số quy đổi giá trị thực của tiết diện.
    ''' </summary>
    Private Sub AddDimension(drawing As KCS_DrawingObjectData, drawScale As Integer, scaleFactor As Decimal, x1 As Decimal, y1 As Decimal, x2 As Decimal, y2 As Decimal, offset As Decimal, direction As ENUM_Direction)
        Dim dimensionLength As Decimal
        If direction = ENUM_Direction.X Then
            dimensionLength = x2 - x1
        Else
            dimensionLength = y2 - y1
        End If

        Dim dimensionSide As ENUM_SideValue
        If offset >= 0 Then
            dimensionSide = ENUM_SideValue.TopLeft
        Else
            dimensionSide = ENUM_SideValue.BottomRight
        End If

        Dim dimensionValue As Decimal = dimensionLength / scaleFactor
        If direction = ENUM_Direction.X Then
            drawing.Add_DIM_X(x1, x2, y1, Math.Abs(offset), dimensionSide, drawScale)
        Else
            drawing.Add_DIM_Y(x1, y1, y2, Math.Abs(offset), dimensionSide, drawScale)
        End If
        Dim dimension As cSTR_DrawingDIM = DirectCast(drawing.Last(), cSTR_DrawingDIM)
        dimension.dim_linear_factor = 1 / scaleFactor
        dimension.text_string = dimensionValue.ToString("0.########", CultureInfo.InvariantCulture)
    End Sub

    ''' <summary>
    ''' Dựng nét ngắt ở mép tai sàn và dùng phần zíc zắc giữa hai mặt sàn làm biên đa giác bê tông.
    ''' Hai đầu nét ngắt nhô ra một khoảng bằng tỷ lệ bản vẽ trong hệ tọa độ bản vẽ.
    ''' </summary>
    Private Sub RCB_Draw_Section_Ex_Border_Ex_Add_Slab_End(drawing As KCS_DrawingObjectData, edgeX As Decimal, beamFaceX As Decimal, top As Decimal, bottom As Decimal, scale As Decimal)
        Dim middle As Decimal = (bottom + top) / 2D
        Dim zigzagHalfHeight As Decimal = 1.25D * scale
        Dim zigzagWidth As Decimal = scale
        Dim slabHeight As Decimal = top - bottom
        Dim slabWidth As Decimal = Math.Abs(beamFaceX - edgeX)
        If slabHeight > 0D AndAlso slabHeight <= 2D * zigzagHalfHeight Then
            zigzagHalfHeight = slabHeight / 3D
        End If
        If slabWidth > 0D AndAlso slabWidth <= zigzagWidth Then
            zigzagWidth = slabWidth / 2D
        End If

        Dim breakPoints As New List(Of cSTR_Point) From {
            New cSTR_Point(edgeX, Math.Min(bottom, top) - scale),
            New cSTR_Point(edgeX, middle - zigzagHalfHeight),
            New cSTR_Point(edgeX - zigzagWidth, middle - zigzagHalfHeight),
            New cSTR_Point(edgeX + zigzagWidth, middle + zigzagHalfHeight),
            New cSTR_Point(edgeX, middle + zigzagHalfHeight),
            New cSTR_Point(edgeX, Math.Max(bottom, top) + scale)}
        drawing.Add_Polyline(breakPoints, ENUM_DrawingObjectLayer.CHI)

        If slabHeight <= 0D OrElse slabWidth <= 0D Then Return
        Dim regionPoints As New List(Of cSTR_Point) From {New cSTR_Point(edgeX, bottom)}
        For index As Integer = 1 To breakPoints.Count - 2
            regionPoints.Add(breakPoints(index).Copy(0D, 0D, 0D))
        Next
        regionPoints.Add(New cSTR_Point(edgeX, top))
        regionPoints.Add(New cSTR_Point(beamFaceX, top))
        regionPoints.Add(New cSTR_Point(beamFaceX, bottom))
        If edgeX < beamFaceX Then regionPoints.Reverse()
        RCB_Draw_Section_Ex_Border_Ex_Add_Concrete_Region(drawing, regionPoints)
    End Sub

    ''' <summary>
    ''' Dựng các vòng tròn tên trục và nét nối khi cấu hình cho phép hiển thị trục.
    ''' </summary>
    Private Sub AddAxisBubble(drawing As KCS_DrawingObjectData, textSmall As Decimal, textMedium As Decimal, x As Decimal, y As Decimal, label As cSTR_RBS_AxisLabelInfo, haveLeg As Boolean)
        If Not label.IsEnabled Then
            Return
        End If
        Dim axisLabelText As String = label.Text
        If axisLabelText Is Nothing Then
            axisLabelText = String.Empty
        End If
        Dim labels() As String = axisLabelText.Split(","c)
        For i As Integer = 0 To labels.Length - 1
            Dim xi As Decimal = x + i * textMedium * 2
            drawing.Add_Circle(xi, y, textMedium, ENUM_DrawingObjectLayer.AXIS_CIRCLE)
            drawing.Add_Text(New cSTR_Point(xi, y), labels(i).Trim(), textMedium, 0, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.AXIS_LABEL)
        Next
        If haveLeg Then
            Dim legStartY As Decimal = y + textMedium
            Dim legEndY As Decimal = legStartY + 0.64 * textSmall
            drawing.Add_Line(x, legStartY, x, legEndY, ENUM_DrawingObjectLayer.AXIS_CIRCLE)
        End If
    End Sub

    ''' <summary>
    ''' Thêm hatch bê tông lót trong hình chữ nhật với tỷ lệ yêu cầu.
    ''' </summary>
    Private Sub AddBlindingHatch(drawing As KCS_DrawingObjectData, x1 As Decimal, y1 As Decimal, x2 As Decimal, y2 As Decimal, hatchScale As Decimal)
        Dim points As New List(Of cSTR_Point)()
        points.Add(New cSTR_Point(x1, y1))
        points.Add(New cSTR_Point(x2, y1))
        points.Add(New cSTR_Point(x2, y2))
        points.Add(New cSTR_Point(x1, y2))
        points.Add(New cSTR_Point(x1, y1))

        Dim hatch As New cSTR_DrawingHatch()
        hatch.points = points
        hatch.PatternName = "AR-CONC"
        hatch.scale = hatchScale
        hatch.pattern_scale = hatchScale
        hatch.render_pattern = True
        hatch.layer = ENUM_DrawingObjectLayer.HATCH
        drawing.Add(hatch)
    End Sub

    ''' <summary>
    ''' Lấy số lớp thép hông được chỉ định hoặc tính theo giới hạn chiều cao và khoảng cách cấu hình.
    ''' </summary>
    Private Function GetMiddleBarCount(height As Decimal, config As cSTR_RBS_DrawingConfig) As Integer
        If config.MiddleBarCountOverride >= 0 Then
            Return config.MiddleBarCountOverride
        End If
        If height < config.MiddleBarHeightLimit Then
            Return 0
        End If
        Dim spacing As Decimal = config.MiddleBarSpacing
        For i As Integer = 1 To 50
            Dim lowerLimit As Decimal = i * spacing
            Dim upperLimit As Decimal = (i + 1) * spacing
            If lowerLimit < height AndAlso upperLimit >= height Then
                Return i
            End If
        Next
        Return 0
    End Function

    ''' <summary>Adapter cho thống kê lấy đúng số hàng thép hông của renderer, theo kích thước vật lý và cấu hình ghi đè.</summary>
    Friend Function Get_Middle_Bar_Count(info As cSTR_RBS_Section_Info) As Integer
        Return GetMiddleBarCount(info.Section.H, info.DrawingConfig)
    End Function
#End Region
End Module



