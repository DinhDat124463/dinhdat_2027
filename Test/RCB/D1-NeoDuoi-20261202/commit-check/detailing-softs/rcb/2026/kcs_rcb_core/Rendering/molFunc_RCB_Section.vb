Imports System.Collections.Generic
Imports System.Globalization
Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Module molFunc_RCB_Section
    ''' <summary>
    ''' Thu gom mặt cắt, căn ký hiệu cắt riêng từng nhịp, dựng và bố trí ghi chú/DIM/tên bằng lõi RBS dùng chung; phục hồi trạng thái tạm.
    ''' </summary>
    Public Sub RCB_Render_Ex_Sections(noteSettings As cSTR_RBS_NoteSettingsFile, Optional cache As clsRCB_DesignerCache = Nothing)
        Dim collectMessages As List(Of String) = Nothing
        Dim groups As List(Of cSTR_RCB_Section_Group) = clsRCB_SectionLayout.Collect(SYS_ConfigBeam, molRender.List_Beam_Rebar_Rendered, molRender.List_Region_Beam, collectMessages)
        If collectMessages IsNot Nothing AndAlso collectMessages.Count > 0 Then
            Throw New InvalidOperationException(String.Join(vbCrLf, collectMessages))
        End If
        If groups.Count = 0 Then
            Return
        End If

        Dim elevationTextHeight As Decimal = Get_TextHeight_MID(SYS_Config_Settings.DrawScale)
        Dim misc As cSTR_RCB_MiscSettings = SYS_Config_Settings.Misc
        If misc.SectionLabelPlacement = ENUM_RCB_SectionLabelPlacement.Both OrElse misc.SectionLabelPlacement = ENUM_RCB_SectionLabelPlacement.TopOnly Then
            RCB_Render_Ex_Add_Section_Labels(groups, True, misc.SectionLabelTopOffset, elevationTextHeight)
        End If
        If misc.SectionLabelPlacement = ENUM_RCB_SectionLabelPlacement.Both OrElse misc.SectionLabelPlacement = ENUM_RCB_SectionLabelPlacement.BottomOnly Then
            RCB_Render_Ex_Add_Section_Labels(groups, False, misc.SectionLabelBottomOffset, elevationTextHeight)
        End If

        Dim sectionTopY As Decimal = 0
        Dim elevationScale = SYS_Config_Settings.DrawScale
        Dim firstSectionTextHeight As Decimal = Get_TextHeight_BIG(elevationScale)
        Dim firstSection = groups(0).DrawingInfo
        Dim sectionX As Decimal = firstSection.Section.B * firstSection.ScaleFactor / 2D + 10D * firstSectionTextHeight
        Dim previousSectionInfo As cSTR_RBS_Section_Info = SYS_RBS_Section_Info
        Dim previousMessages As List(Of String) = msg_error
        Dim previousPlacements As Dictionary(Of Integer, cSTR_RBS_NotePlacement) = clsRBS_NoteSettingsStore.ClonePlacements(SYS_RBS_Note_Placements)
        Dim sectionDrawings As New List(Of KCS_DrawingObjectData)()
        Try
            msg_error = New List(Of String)()
            For Each group As cSTR_RCB_Section_Group In groups
                SYS_RBS_Section_Info = group.DrawingInfo
                RCB_Render_Ex_Load_Section_Note_Placements(noteSettings, group.DrawingInfo.Section.B, group.DrawingInfo.Section.H)
                Dim textHeight As Decimal = Get_TextHeight_BIG(group.DrawingInfo.DrawingConfig.DrawScale)
                Dim groupDrawing As KCS_DrawingObjectData
                If cache Is Nothing Then
                    groupDrawing = RCB_Render_Ex_Draw_Section_Group(group, 0D, 0D, textHeight)
                Else
                    groupDrawing = cache.Draw_Section(group, 0D, 0D, Function() RCB_Render_Ex_Draw_Section_Group(group, 0D, 0D, textHeight))
                End If
                clsRCB_FloorRenderer.RCB_Render_Ex_Translate_Drawing(groupDrawing, New cSTR_Point(sectionX, sectionTopY))
                RCB_Render_Ex_Set_Section_Identity(groupDrawing, group.Id)
                sectionDrawings.Add(groupDrawing)
                molRender.Section_Data_Object.AddRange(groupDrawing)
                Dim minimumWidth As Decimal = group.DrawingInfo.Section.B * group.DrawingInfo.ScaleFactor + 24D * firstSectionTextHeight
                sectionX += Math.Max(2000, minimumWidth)
            Next
            If Not clsRBS_NoteLayout.Align_Row(sectionDrawings, Get_TextHeight(elevationScale), msg_error) Then
                Throw New InvalidOperationException(String.Join(vbCrLf, msg_error))
            End If
        Finally
            SYS_RBS_Section_Info = previousSectionInfo
            msg_error = previousMessages
            RCB_Render_Ex_Replace_Note_Placements(previousPlacements)
        End Try
    End Sub

#Region "Helper"
    ''' <summary>Dựng hình theo hệ số mặt cắt tính từ mốc 25, dựng chữ và kiểu DIM theo tỷ lệ in của khung.</summary>
    Friend Function Draw_Section_For_Frame(group As cSTR_RCB_Section_Group, sectionScale As Integer, frameScale As Integer, settings As cSTR_Config_Settings, notes As cSTR_RBS_NoteSettingsFile) As KCS_DrawingObjectData
        SyncLock clsFunc_RCB.Render_Lock
            Using context As New clsRCB_RenderContext(settings, notes, framedDrawing:=True)
                Dim copy = kcs_common.clsFunc_JSON.JSON_Make_Copy(group)
                copy.DrawingInfo.DrawingConfig.DrawScale = frameScale
                copy.DrawingInfo.ScaleFactor = clsFunc_RBS.Get_Section_Scale_Factor(sectionScale)
                SYS_RBS_Section_Info = copy.DrawingInfo
                msg_error = New List(Of String)()
                RCB_Render_Ex_Load_Section_Note_Placements(notes, copy.DrawingInfo.Section.B, copy.DrawingInfo.Section.H)
                Dim drawing = RCB_Render_Ex_Draw_Section_Group(copy, 0D, 0D, Get_TextHeight_BIG(frameScale))
                clsRCB_DimensionLayout.Set_Framed_Text_Height(drawing)
                RCB_Render_Ex_Set_Section_Identity(drawing, group.Id)
                Return drawing
            End Using
        End SyncLock
    End Function

    ''' <summary>
    ''' Nạp bản sao các vị trí ghi chú phù hợp tiết diện, để trống khi không có cấu hình tương ứng.
    ''' </summary>
    Private Sub RCB_Render_Ex_Load_Section_Note_Placements(noteSettings As cSTR_RBS_NoteSettingsFile, sectionWidth As Decimal, sectionHeight As Decimal)
        Dim placements As Dictionary(Of Integer, cSTR_RBS_NotePlacement) = Nothing
        Dim profileName As String = String.Empty
        Dim hasMatchingProfile As Boolean = clsRBS_NoteSettingsStore.TryGetPlacementsForSection(noteSettings, sectionWidth, sectionHeight, placements, profileName)
        SYS_RBS_Note_Placements.Clear()
        If Not hasMatchingProfile Then
            Return
        End If
        For Each item As KeyValuePair(Of Integer, cSTR_RBS_NotePlacement) In placements
            SYS_RBS_Note_Placements.Add(item.Key, item.Value)
        Next
    End Sub

    ''' <summary>
    ''' Phục hồi danh sách vị trí ghi chú từ bản sao trạng thái trước khi vẽ mặt cắt.
    ''' </summary>
    Private Sub RCB_Render_Ex_Replace_Note_Placements(placements As Dictionary(Of Integer, cSTR_RBS_NotePlacement))
        SYS_RBS_Note_Placements.Clear()
        For Each item As KeyValuePair(Of Integer, cSTR_RBS_NotePlacement) In placements
            SYS_RBS_Note_Placements.Add(item.Key, item.Value)
        Next
    End Sub

    ''' <summary>
    ''' Ghép hình học và toàn bộ nhóm thép của một mặt cắt rồi xếp ghi chú theo vai trò/độ sâu, giữ các điểm chỉ thực và trả lỗi khi không bố trí được.
    ''' </summary>
    Private Function RCB_Render_Ex_Draw_Section_Group(group As cSTR_RCB_Section_Group, sectionX As Decimal, sectionTopY As Decimal, textHeight As Decimal) As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        Dim info As cSTR_RBS_Section_Info = group.DrawingInfo
        info.SteelNodeDisplayDiameter = molFunc_RBS.FULL_BEAM_STEEL_NODE_DISPLAY_DIAMETER
        info.SectionCount = 2
        info.IsEndSection = True
        info.MainBottomBarQuantity = If(info.Rebar.BottomM IsNot Nothing AndAlso info.Rebar.BottomM.IsEnabled, info.Rebar.BottomM.Quantity, 0)

        RCB_Render_Ex_Add_Section_Part(drawing, RCB_Draw_Section_Ex_Border(sectionX, sectionTopY), group.Id)
        If group.HasMainStirrup Then
            RCB_Render_Ex_Add_Section_Part(drawing, RCB_Draw_Section_Ex_Stirrup(sectionX, sectionTopY), group.Id)
        End If
        RCB_Render_Ex_Add_Section_Part(drawing, RCB_Draw_Section_Ex_Main_Top_Bar(sectionX, sectionTopY, drawing), group.Id)
        RCB_Render_Ex_Add_Section_Part(drawing, RCB_Draw_Section_Ex_Add_Top_M_Bar(sectionX, sectionTopY, drawing), group.Id)
        RCB_Render_Ex_Add_Section_Part(drawing, RCB_Draw_Section_Ex_Add_Top_K_Bar(sectionX, sectionTopY, drawing), group.Id)
        RCB_Render_Ex_Add_Section_Part(drawing, RCB_Draw_Section_Ex_Add_Top_K3_Bar(sectionX, sectionTopY, drawing), group.Id)
        RCB_Render_Ex_Add_Section_Part(drawing, RCB_Draw_Section_Ex_Mid_Typical(sectionX, sectionTopY, drawing), group.Id)
        RCB_Render_Ex_Add_Section_Part(drawing, RCB_Draw_Section_Ex_CONKE(sectionX, sectionTopY, drawing), group.Id)

        info.IsEndSection = False
        RCB_Render_Ex_Add_Section_Part(drawing, RCB_Draw_Section_Ex_Main_Bottom_Bar(sectionX, sectionTopY, drawing), group.Id)
        RCB_Render_Ex_Add_Section_Part(drawing, RCB_Draw_Section_Ex_Add_Bottom_M_Bar(sectionX, sectionTopY, drawing), group.Id)
        RCB_Render_Ex_Add_Section_Part(drawing, RCB_Draw_Section_Ex_Add_Bottom_K_Bar(sectionX, sectionTopY, drawing), group.Id)
        RCB_Render_Ex_Add_Section_Part(drawing, RCB_Draw_Section_Ex_Add_Bottom_K3_Bar(sectionX, sectionTopY, drawing), group.Id)
        RCB_Render_Ex_Add_Section_Part(drawing, RCB_Draw_Section_Ex_CONKE(sectionX, sectionTopY, drawing), group.Id)

        Dim useCompactNotes As Boolean = SYS_Config_Settings.Misc.UseCompactRBSSectionNotes
        If Not clsRBS_NoteLayout.Arrange_Notes(drawing, info, sectionX, sectionTopY, msg_error, useCompactNotes) Then
            Throw New InvalidOperationException(String.Join(vbCrLf, msg_error))
        End If
        If Not useCompactNotes Then
            RCB_Draw_Section_Ex_Reserve_Right_Dimension_Space(drawing, sectionX, textHeight)
        End If
        Dim bounds As Rect = RCB_Render_Ex_Get_Drawing_Bounds(drawing)
        Dim captionY As Decimal = sectionTopY - info.Section.H * info.ScaleFactor - 10 * textHeight
        If Not bounds.IsEmpty Then
            captionY = CDec(bounds.Top) - 2 * textHeight
        End If
        Dim sectionNumber As String = group.Id.ToString(CultureInfo.InvariantCulture)
        Dim captionText As String = "%%u" & sectionNumber & "-" & sectionNumber
        If SYS_Config_Settings.Misc.ShowSectionScale Then
            Dim printedScale = info.DrawingConfig.DrawScale / info.ScaleFactor
            captionText &= " (TL 1:" & printedScale.ToString("0.##", CultureInfo.CurrentCulture) & ")"
        End If
        Dim captionPoint As New cSTR_Point(sectionX, captionY)
        Dim caption As cSTR_DrawingText = drawing.Add_Text(captionPoint, captionText, Get_TextHeight_MID(info.DrawingConfig.DrawScale), 0, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.TEXT_TMCS)
        caption.text_style_cad = "KCS_BIGTEXT"
        caption.is_ForSelectObject = False
        info.IsEndSection = True
        Return drawing
    End Function

    ''' <summary>
    ''' Kiểm tra lỗi của phần mặt cắt trước khi ghép vào bản vẽ nhóm.
    ''' </summary>
    Private Sub RCB_Render_Ex_Add_Section_Part(target As KCS_DrawingObjectData, part As KCS_DrawingObjectData, sectionId As Integer)
        If msg_error IsNot Nothing AndAlso msg_error.Count > 0 Then
            Throw New InvalidOperationException("Mặt cắt " & sectionId & ": " & String.Join(vbCrLf, msg_error))
        End If
        If part IsNot Nothing Then
            target.AddRange(part)
        End If
    End Sub

    ''' <summary>
    ''' Đặt chữ/vạch phía dưới theo đáy tại trạm cắt, tính cả lớp lót dầm móng và offset theo tỷ lệ. Phía trên lấy hàng của nhịp.
    ''' </summary>
    Private Sub RCB_Render_Ex_Add_Section_Labels(groups As List(Of cSTR_RCB_Section_Group), isTop As Boolean, configuredOffset As Decimal, textHeight As Decimal)
        Dim fixedOffset As Decimal = configuredOffset * SYS_Config_Settings.DrawScale
        For Each group As cSTR_RCB_Section_Group In groups
            For Each cut As cSTR_RCB_Section_Cut In group.Cuts
                If Not cut.IsLabelVisible Then
                    Continue For
                End If
                Dim spanRegion = molRender.List_Region_Beam(cut.SpanIndex)
                Dim faceY As Decimal
                If isTop Then
                    faceY = spanRegion.Max(Function(point) point.Y)
                Else
                    Dim sectionTop As Decimal
                    If Not clsRCB_SectionLayout.Try_Get_Vertical_Bounds(spanRegion, cut.GlobalX, faceY, sectionTop) Then
                        faceY = spanRegion.Min(Function(point) point.Y)
                    End If
                    If SYS_ConfigBeam.IsFoundationBeam AndAlso kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_LotMong_T1 > 0 Then
                        faceY -= kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_LotMong_T1
                    End If
                End If
                Dim labelY As Decimal = faceY + fixedOffset
                Dim identity As String = "RCB_SECTION_LABEL_" & group.Id.ToString(CultureInfo.InvariantCulture)
                Dim tickEndY As Decimal = labelY + textHeight
                If Not isTop Then
                    tickEndY = labelY - textHeight
                End If
                Dim tick As cSTR_DrawingLine = molRender.Data_Object.Add_Line(cut.GlobalX, labelY, cut.GlobalX, tickEndY, ENUM_DrawingObjectLayer.DIM)
                tick.is_ForSelectObject = False
                tick.xdata = identity

                Dim label As New cSTR_DrawingText()
                label.layer = ENUM_DrawingObjectLayer.TEXT_TMC
                label.text_string = group.Id.ToString(CultureInfo.InvariantCulture)
                label.height = textHeight
                If isTop Then
                    label.vAlign = ENUM_TextVAlign.Bottom
                Else
                    label.vAlign = ENUM_TextVAlign.Top
                End If
                label.hAlign = ENUM_TextHAlign.Right
                label.insertPoint = New cSTR_Point(cut.GlobalX - 0.25D * textHeight, labelY)
                Dim formattedText = label.Get_FormattedText()
                Dim glyphBounds = formattedText.BuildGeometry(New System.Windows.Point(0, 0)).Bounds
                If Not glyphBounds.IsEmpty Then
                    If isTop Then
                        Dim bottomFontSpace As Double = formattedText.Height - glyphBounds.Bottom
                        label.insertPoint.Y -= CDec(bottomFontSpace)
                    Else
                        label.insertPoint.Y += CDec(glyphBounds.Top)
                    End If
                End If
                label.is_ForSelectObject = False
                label.xdata = identity
                molRender.Data_Object.Add(label)
            Next
        Next
    End Sub

    ''' <summary>
    ''' Thu gom phạm vi hình học của các đối tượng đã dựng để sắp xếp mặt cắt và ghi chú.
    ''' </summary>
    Private Function RCB_Render_Ex_Get_Drawing_Bounds(drawing As KCS_DrawingObjectData) As Rect
        Dim bounds As Rect = Rect.Empty
        If drawing Is Nothing Then
            Return bounds
        End If
        For Each item As cSTR_DrawingObject In drawing
            bounds.Union(clsRCB_TextMeasure.Get_Bounds(item))
        Next
        Return bounds
    End Function

    ''' <summary>
    ''' Gán mã nhóm mặt cắt cho các đối tượng preview và xóa trạng thái chọn còn lại.
    ''' </summary>
    Private Sub RCB_Render_Ex_Set_Section_Identity(drawing As KCS_DrawingObjectData, sectionId As Integer)
        Dim identity As String = "RCB_SECTION_" & sectionId.ToString(CultureInfo.InvariantCulture)
        For Each item As cSTR_DrawingObject In drawing
            item.is_ForSelectObject = False
            item.selection_status = ENUM_Selection_Status.None
            item.xdata = identity
        Next
    End Sub
#End Region
End Module
