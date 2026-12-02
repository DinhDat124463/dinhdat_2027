Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Tập trung hình học nhịp, điểm nhấn, thép dọc, neo breakpoint, cốt đai và ghi chú; chỉ dựng từ dữ liệu hiện có.</summary>
Module molRender_Span
    ''' <summary>Chênh cao biên tối đa để gom chống phình theo quy tắc cũ, mm; nhánh hai thân Type3 xét cao độ từng hàng riêng.</summary>
    Private Const MAX_MIDDLE_BAR_LEVEL_DIFFERENCE As Decimal = 50

#Region "01 - Hinh hoc nhip va bien san"

    ''' <summary>
    ''' Dựng từng nhịp từ mép gối, cao độ và profile; cập nhật cache đoạn biên/vùng dầm và dừng nếu khoảng thông thủy không hợp lệ.
    ''' </summary>
    Sub RCB_Render_Ex_Beam(Po As cSTR_Point, Optional editedSpan As Integer? = Nothing, Optional previous As cSTR_RCB_RenderResult = Nothing)
        Dim CurrentX As Decimal = Po.X
        Dim previousBeam As cSTR_RCB_BEAM = Nothing
        Dim previousTopLine As List(Of cSTR_RCB_Segment) = Nothing
        For i = 0 To SYS_ConfigBeam.List_Beam.Count - 1
            Dim Beam = SYS_ConfigBeam.List_Beam(i)
            Dim ColumnBefore = SYS_ConfigBeam.List_Support(i)
            Dim ColumnAfter = SYS_ConfigBeam.List_Support(i + 1)

            Dim BeamStart As cSTR_Point = Nothing
            Dim BeamEnd As cSTR_Point = Nothing

            If Not RCB_Render_Ex_Get_Beam_Start_End(CurrentX, Po.Y, Beam, ColumnBefore, ColumnAfter, SYS_ConfigBeam.IsFoundationBeam, BeamStart, BeamEnd) Then
                Exit Sub
            End If

            Dim TopLine As List(Of cSTR_RCB_Segment) = Nothing
            Dim BottomLine As List(Of cSTR_RCB_Segment) = Nothing
            Dim reusedBorder As Boolean = editedSpan.HasValue AndAlso i <> editedSpan.Value AndAlso
                RCB_Render_Ex_Beam_Ex_Try_Copy_Borders(previous, Beam, TopLine, BottomLine)
            If Not reusedBorder Then
                TopLine = RCB_Render_Ex_Create_Beam_TopLine(BeamStart, BeamEnd, Beam)
                BottomLine = RCB_Render_Ex_Create_Beam_BottomLine(BeamStart, BeamEnd, Beam)
            End If
            List_Segment_Top.AddRange(TopLine)
            List_Segment_Bottom.AddRange(BottomLine)

            Dim BeamRegion = RCB_Render_Ex_Join_Beam_Polygon(TopLine, BottomLine)
            List_Region_Beam.Add(BeamRegion)
            RCB_Render_Ex_Add_Beam(i + 1, TopLine, BottomLine, CurrentX)
            RCB_Render_Ex_Add_Slab_Hidden_Lines(i, CurrentX, Beam, TopLine, BottomLine)
            If previousBeam IsNot Nothing AndAlso previousTopLine IsNot Nothing AndAlso ColumnBefore.type <> ENUM_BeamSupportType.COLUMN Then
                RCB_Render_Ex_Connect_Slab_Hidden_Lines(i - 1, previousBeam, previousTopLine, Beam, TopLine)
            End If
            previousBeam = Beam
            previousTopLine = TopLine
            CurrentX += Beam.Length
        Next
    End Sub

    ''' <summary>Dùng lại biên nhịp ngoài phạm vi đổi Type trên điểm độc lập, gắn profile vào nhịp hiện tại rồi cấp ID theo lượt mới. Trả False để dựng lại nếu thiếu biên hoặc không khớp profile.</summary>
    Private Function RCB_Render_Ex_Beam_Ex_Try_Copy_Borders(previous As cSTR_RCB_RenderResult, beam As cSTR_RCB_BEAM, ByRef top As List(Of cSTR_RCB_Segment), ByRef bottom As List(Of cSTR_RCB_Segment)) As Boolean
        If previous Is Nothing OrElse previous.TopSegments Is Nothing OrElse previous.BottomSegments Is Nothing Then Return False
        Dim previousTop = previous.TopSegments.Where(Function(segment) segment.region_id = beam.id).ToList()
        Dim previousBottom = previous.BottomSegments.Where(Function(segment) segment.region_id = beam.id).ToList()
        If previousTop.Count = 0 OrElse previousBottom.Count = 0 Then Return False
        top = kcs_common.clsFunc_JSON.JSON_Make_Copy(previousTop)
        bottom = kcs_common.clsFunc_JSON.JSON_Make_Copy(previousBottom)
        Dim segments = top.Concat(bottom)
        If Not RCB_Render_Ex_Try_Rebind_Border_Profiles(segments, {beam}) Then Return False
        For Each segment In segments
            segment.id = RCB_Render_Ex_Get_Next_Object_ID()
        Next
        Return True
    End Function

    ''' <summary>Khôi phục tham chiếu profile trên bản sao biên theo nhịp và toàn bộ giá trị profile đã lưu. Các cạnh cùng vùng nhấn phải trỏ cùng đối tượng của model dựng hiện tại. Trả False nếu không khớp duy nhất.</summary>
    Friend Function RCB_Render_Ex_Try_Rebind_Border_Profiles(segments As IEnumerable(Of cSTR_RCB_Segment), spans As IEnumerable(Of cSTR_RCB_BEAM)) As Boolean
        Dim spansById = spans.ToLookup(Function(span) span.id)
        For Each segment In segments
            Dim savedProfile = segment.Profile
            If savedProfile Is Nothing Then Continue For
            Dim profiles = spansById(segment.region_id).SelectMany(Function(span) span.List_Profile)
            Dim matches = profiles.Where(
                Function(profile) profile.id = savedProfile.id AndAlso profile.ReferencePoint = savedProfile.ReferencePoint AndAlso
                    profile.IsType1Recess = savedProfile.IsType1Recess AndAlso profile.UseChamfer45 = savedProfile.UseChamfer45 AndAlso
                    profile.StartPoint = savedProfile.StartPoint AndAlso profile.EndPoint = savedProfile.EndPoint AndAlso
                    profile.Top = savedProfile.Top AndAlso profile.Bottom = savedProfile.Bottom).Take(2).ToList()
            If matches.Count <> 1 Then Return False
            segment.Profile = matches(0)
        Next
        Return True
    End Function

    ''' <summary>
    ''' Nối các mặt sàn tương ứng giữa hai nhịp khi gối không phải cột.
    ''' </summary>
    Private Sub RCB_Render_Ex_Connect_Slab_Hidden_Lines(leftSpanIndex As Integer, leftBeam As cSTR_RCB_BEAM, leftTopLine As List(Of cSTR_RCB_Segment), rightBeam As cSTR_RCB_BEAM, rightTopLine As List(Of cSTR_RCB_Segment))
        If leftTopLine.Count = 0 OrElse rightTopLine.Count = 0 Then
            Return
        End If

        Dim leftOffsets As HashSet(Of Decimal) = RCB_Render_Ex_Get_Slab_Hidden_Offsets(leftBeam)
        Dim rightOffsets As HashSet(Of Decimal) = RCB_Render_Ex_Get_Slab_Hidden_Offsets(rightBeam)
        Dim leftPoint As cSTR_Point = leftTopLine.Last().EndPoint
        Dim rightPoint As cSTR_Point = rightTopLine.First().StartPoint

        For Each offset As Decimal In leftOffsets
            If Not rightOffsets.Any(Function(value) value.KCS_Equals(offset, 0.001D)) Then
                Continue For
            End If
            Dim connector = Data_Object.Add_Line(leftPoint.X, leftPoint.Y - offset, rightPoint.X, rightPoint.Y - offset, ENUM_DrawingObjectLayer.HIDDEN, $"RCB_SLAB_CONNECT_{leftSpanIndex}")
            connector.is_ForSelectObject = False
        Next
    End Sub

    ''' <summary>
    ''' Trả danh sách độ lệch từ biên trên dầm đến các mặt sàn thực sự được vẽ bằng nét khuất, đã loại trùng và loại mặt trùng biên dầm.
    ''' </summary>
    Private Function RCB_Render_Ex_Get_Slab_Hidden_Offsets(beam As cSTR_RCB_BEAM) As HashSet(Of Decimal)
        Dim result As New HashSet(Of Decimal)()
        If beam Is Nothing OrElse beam.Section Is Nothing OrElse beam.Slab Is Nothing Then
            Return result
        End If

        For Each slab As cSTR_RCB_SlabInfo In New cSTR_RCB_SlabInfo() {beam.Slab.Left, beam.Slab.Right}
            If slab Is Nothing OrElse Not slab.IsEnabled OrElse slab.Thickness <= 0D Then
                Continue For
            End If
            If slab.OffsetFromBeamTop > 0D Then
                result.Add(slab.OffsetFromBeamTop)
            End If
            Dim bottomOffset As Decimal = slab.OffsetFromBeamTop + slab.Thickness
            If Not bottomOffset.KCS_Equals(beam.Section.H, 0.001D) Then
                result.Add(bottomOffset)
            End If
        Next
        Return result
    End Function

    ''' <summary>
    ''' Dựng các nét khuất thể hiện mặt trên và mặt dưới bản sàn trên mặt đứng; bỏ qua nét trùng biên dầm và không vẽ lặp khi hai phía sàn có cùng thông số.
    ''' </summary>
    Private Sub RCB_Render_Ex_Add_Slab_Hidden_Lines(spanIndex As Integer, spanStartX As Decimal, beam As cSTR_RCB_BEAM, topLine As List(Of cSTR_RCB_Segment), bottomLine As List(Of cSTR_RCB_Segment))
        If beam Is Nothing OrElse beam.Slab Is Nothing OrElse topLine Is Nothing OrElse topLine.Count = 0 Then
            Return
        End If

        Dim topOffsets As New HashSet(Of Decimal)()
        Dim bottomOffsets As New HashSet(Of Decimal)()
        Dim startsAtColumn As Boolean = SYS_ConfigBeam.List_Support(spanIndex).type = ENUM_BeamSupportType.COLUMN
        Dim endsAtColumn As Boolean = SYS_ConfigBeam.List_Support(spanIndex + 1).type = ENUM_BeamSupportType.COLUMN
        Dim secondaryBeamOpenings As List(Of (LeftX As Decimal, RightX As Decimal)) = Get_Detailed_Secondary_Beam_Openings(spanIndex, spanStartX, False)
        For Each slab As cSTR_RCB_SlabInfo In New cSTR_RCB_SlabInfo() {beam.Slab.Left, beam.Slab.Right}
            If slab Is Nothing OrElse Not slab.IsEnabled OrElse slab.Thickness <= 0D Then
                Continue For
            End If

            Dim openings As List(Of (LeftX As Decimal, RightX As Decimal)) = Nothing
            If slab Is beam.Slab.Left Then openings = secondaryBeamOpenings
            If slab.OffsetFromBeamTop > 0D AndAlso topOffsets.Add(slab.OffsetFromBeamTop) Then
                RCB_Render_Ex_Add_Slab_Hidden_Line(spanIndex, topLine, slab.OffsetFromBeamTop, "TOP", openings)
            End If

            Dim slabBottomOffset As Decimal = slab.OffsetFromBeamTop + slab.Thickness
            If Not slabBottomOffset.KCS_Equals(beam.Section.H, 0.001D) AndAlso bottomOffsets.Add(slabBottomOffset) Then
                RCB_Render_Ex_Add_Slab_Hidden_Line(spanIndex, topLine, slabBottomOffset, "BOTTOM", openings)
                If startsAtColumn Then
                    RCB_Render_Ex_Add_Slab_Hidden_Lines_Ex_Draw_Return(spanIndex, topLine.First().StartPoint, bottomLine.First().StartPoint, slabBottomOffset)
                End If
                If endsAtColumn Then
                    RCB_Render_Ex_Add_Slab_Hidden_Lines_Ex_Draw_Return(spanIndex, topLine.Last().EndPoint, bottomLine.Last().EndPoint, slabBottomOffset)
                End If
            End If
        Next
    End Sub

    ''' <summary>Gập nét khuất đáy sàn xuống biên dưới thực của nhịp tại cùng mép cột.</summary>
    Private Sub RCB_Render_Ex_Add_Slab_Hidden_Lines_Ex_Draw_Return(spanIndex As Integer, beamTop As cSTR_Point, beamBottom As cSTR_Point, slabBottomOffset As Decimal)
        Dim slabBottom As Decimal = beamTop.Y - slabBottomOffset
        If slabBottom <= beamBottom.Y OrElse slabBottom.KCS_Equals(beamBottom.Y, 0.001D) Then Return
        Dim hiddenLine = Data_Object.Add_Line(beamTop.X, slabBottom, beamTop.X, beamBottom.Y, ENUM_DrawingObjectLayer.HIDDEN, $"RCB_SLAB_{spanIndex}_BOTTOM")
        hiddenLine.is_ForSelectObject = False
    End Sub

    ''' <summary>
    ''' Sao chép toàn bộ các đoạn biên trên dầm xuống cao độ mặt sàn và thêm vào lớp nét khuất, gồm cả đoạn đứng tại vị trí đổi tiết diện để đường sàn luôn liên tục.
    ''' </summary>
    Private Sub RCB_Render_Ex_Add_Slab_Hidden_Line(spanIndex As Integer, topLine As List(Of cSTR_RCB_Segment), offsetFromBeamTop As Decimal, faceName As String, openings As List(Of (LeftX As Decimal, RightX As Decimal)))
        For Each segment As cSTR_RCB_Segment In topLine
            If segment Is Nothing Then
                Continue For
            End If

            If openings Is Nothing OrElse openings.Count = 0 Then
                Data_Object.Add_Line(segment.StartPoint.X, segment.StartPoint.Y - offsetFromBeamTop, segment.EndPoint.X, segment.EndPoint.Y - offsetFromBeamTop, ENUM_DrawingObjectLayer.HIDDEN, $"RCB_SLAB_{spanIndex}_{faceName}")
                Continue For
            End If
            For Each part In Get_Visible_Border_Parts(segment, openings)
                Data_Object.Add_Line(part.First.X, part.First.Y - offsetFromBeamTop, part.Last.X, part.Last.Y - offsetFromBeamTop, ENUM_DrawingObjectLayer.HIDDEN, $"RCB_SLAB_{spanIndex}_{faceName}")
            Next
        Next
    End Sub

    ''' <summary>Độ lệch từ gốc dựng tới mặt trên ở cốt chuẩn. Dầm thường lấy mặt trên làm gốc, dầm móng lấy đáy làm gốc.</summary>
    Friend Function Get_Beam_Top_Datum(height As Decimal, isFoundationBeam As Boolean) As Decimal
        If isFoundationBeam Then Return height
        Return 0D
    End Function

    ''' <summary>
    ''' Tính hai điểm biên trên tại mép gối hoặc đầu tự do từ chiều dài nhịp và cao độ; trả False khi điểm cuối không nằm sau điểm đầu.
    ''' </summary>
    Function RCB_Render_Ex_Get_Beam_Start_End(CurrentX As Decimal, BaseY As Decimal, Beam As cSTR_RCB_BEAM, ColumnBefore As cSTR_RCB_SUPPORT, ColumnAfter As cSTR_RCB_SUPPORT, isFoundationBeam As Boolean, ByRef BeamStart As cSTR_Point, ByRef BeamEnd As cSTR_Point) As Boolean
        Dim startX = CurrentX + ColumnBefore.section.B - ColumnBefore.section.Dx
        Dim endX = CurrentX + Beam.Length - ColumnAfter.section.Dx
        If ColumnBefore.type = ENUM_BeamSupportType.END_BEARING Then
            startX = CurrentX - ColumnBefore.section.Dx
        End If
        If ColumnAfter.type = ENUM_BeamSupportType.END_BEARING Then
            endX = CurrentX + Beam.Length + ColumnAfter.section.B - ColumnAfter.section.Dx
        End If
        If ColumnBefore.type = ENUM_BeamSupportType.FREE OrElse ColumnBefore.type = ENUM_BeamSupportType.NONE Then
            startX = CurrentX
        End If
        If ColumnAfter.type = ENUM_BeamSupportType.FREE OrElse ColumnAfter.type = ENUM_BeamSupportType.NONE Then
            endX = CurrentX + Beam.Length
        End If
        If endX <= startX Then
            Return False
        End If
        Dim referenceY As Decimal = BaseY + Get_Beam_Top_Datum(Beam.Section.H, isFoundationBeam)
        BeamStart = New cSTR_Point(startX, referenceY + Beam.StartLevel)
        BeamEnd = New cSTR_Point(endX, referenceY + Beam.EndLevel)
        Return True
    End Function

    ''' <summary>
    ''' Tạo đoạn biên trên của nhịp rồi chèn các thay đổi cao độ profile phía trên, giữ mã vùng nhịp trên từng đoạn.
    ''' </summary>
    Function RCB_Render_Ex_Create_Beam_TopLine(BeamStart As cSTR_Point, BeamEnd As cSTR_Point, Beam As cSTR_RCB_BEAM) As List(Of cSTR_RCB_Segment)
        Dim Result As New List(Of cSTR_RCB_Segment)
        If Beam.Type_Beam = ENUM_TYPE_NHANTHEP.Roof Then
            Dim peak As New cSTR_Point(BeamStart.X + Beam.RoofProfile.PeakDistance, BeamStart.Y + Beam.RoofProfile.Rise)
            Result.Add(New cSTR_RCB_Segment(BeamStart, peak, Beam.id))
            Result.Add(New cSTR_RCB_Segment(peak, BeamEnd, Beam.id))
            Return Result
        End If
        Result.Add(New cSTR_RCB_Segment(BeamStart, BeamEnd, Beam.id))
        RCB_Render_Ex_Insert_Profile_Point(Result, Beam.List_Profile, BeamStart.X, True, Beam.id)
        Return Result
    End Function

    ''' <summary>
    ''' Tạo biên dưới bằng cách hạ biên trên theo chiều cao tiết diện rồi chèn profile phía dưới với mã vùng nhịp.
    ''' </summary>
    Function RCB_Render_Ex_Create_Beam_BottomLine(BeamStart As cSTR_Point, BeamEnd As cSTR_Point, Beam As cSTR_RCB_BEAM) As List(Of cSTR_RCB_Segment)
        Dim Result As New List(Of cSTR_RCB_Segment)
        If Beam.Type_Beam = ENUM_TYPE_NHANTHEP.Roof Then
            For Each top In RCB_Render_Ex_Create_Beam_TopLine(BeamStart, BeamEnd, Beam)
                Dim first As New cSTR_Point(top.StartPoint.X, top.StartPoint.Y - Beam.Section.H)
                Dim last As New cSTR_Point(top.EndPoint.X, top.EndPoint.Y - Beam.Section.H)
                Result.Add(New cSTR_RCB_Segment(first, last, Beam.id))
            Next
            Return Result
        End If
        Result.Add(New cSTR_RCB_Segment(New cSTR_Point(BeamStart.X, BeamStart.Y - Beam.Section.H), New cSTR_Point(BeamEnd.X, BeamEnd.Y - Beam.Section.H), Beam.id))
        RCB_Render_Ex_Insert_Profile_Point(Result, Beam.List_Profile, BeamStart.X, False, Beam.id)
        Return Result
    End Function

    ''' <summary>
    ''' Ghép biên trên theo chiều tiến và biên dưới theo chiều ngược thành đa giác dầm khép kín; trả danh sách rỗng khi thiếu một biên.
    ''' </summary>
    Function RCB_Render_Ex_Join_Beam_Polygon(TopLine As List(Of cSTR_RCB_Segment), BottomLine As List(Of cSTR_RCB_Segment)) As List(Of cSTR_Point)
        Dim Result As New List(Of cSTR_Point)
        If TopLine.Count = 0 OrElse BottomLine.Count = 0 Then
            Return Result
        End If
        Result.AddRange(TopLine.Select(Function(x) x.StartPoint))
        Result.Add(TopLine.Last.EndPoint)
        Result.Add(BottomLine.Last.EndPoint)
        For i = BottomLine.Count - 1 To 0 Step -1
            Result.Add(BottomLine(i).StartPoint)
        Next
        Result.Add(Result.First)
        Return Result
    End Function

    ''' <summary>
    ''' Thay danh sách đoạn biên bằng các đoạn đã tách tại profile đứng hoặc xiên, nội suy cao độ gốc và áp dụng độ lệch theo phía trên/dưới.
    ''' </summary>
    Private Sub RCB_Render_Ex_Insert_Profile_Point(Line As List(Of cSTR_RCB_Segment), List_Profile As List(Of cSTR_RCB_Profile), CurrentX As Decimal, IsTop As Boolean, id_region As Integer)
        If List_Profile Is Nothing OrElse List_Profile.Count = 0 Then
            Return
        End If
        Dim ProfileList = List_Profile.Where(Function(x) If(IsTop, x.Top <> 0, x.Bottom <> 0)).ToList
        For Each Profile In ProfileList
            Dim Offset = If(IsTop, Profile.Top, Profile.Bottom)
            If Profile.IsType1Recess Then
                RCB_Render_Ex_Insert_Profile_Point_Ex_Type1_Recess(Line, Profile, CurrentX, Offset, id_region)
                Continue For
            End If
            Dim NewSegments As New List(Of cSTR_RCB_Segment)
            For Each Segment In Line
                Dim StartX = CurrentX + Profile.StartPoint
                Dim EndX = CurrentX + Profile.EndPoint

                If EndX < Segment.StartPoint.X OrElse StartX > Segment.EndPoint.X Then
                    NewSegments.Add(Segment)
                    Continue For
                End If

                If Math.Abs(Profile.StartPoint - Profile.EndPoint) < 0.001 Then

                    Dim baseY = RCB_Render_Ex_Interpolate_Segment_Y(Segment, StartX)
                    Dim P1 As New cSTR_Point(StartX, baseY)
                    Dim P2 As New cSTR_Point(StartX, baseY + Offset)

                    If P1.X > Segment.StartPoint.X Then
                        NewSegments.Add(New cSTR_RCB_Segment(Segment.StartPoint, P1, id_region))
                    End If

                    NewSegments.Add(New cSTR_RCB_Segment(P1, P2, id_region, Profile))

                    If P2.X < Segment.EndPoint.X Then
                        Dim P3 As New cSTR_Point(Segment.EndPoint.X, Segment.EndPoint.Y + Offset)
                        NewSegments.Add(New cSTR_RCB_Segment(P2, P3, id_region))
                    End If

                Else

                    Dim P1 As New cSTR_Point(StartX, RCB_Render_Ex_Interpolate_Segment_Y(Segment, StartX))
                    Dim P2 As New cSTR_Point(EndX, RCB_Render_Ex_Interpolate_Segment_Y(Segment, EndX) + Offset)

                    If P1.X > Segment.StartPoint.X Then
                        NewSegments.Add(New cSTR_RCB_Segment(Segment.StartPoint, P1, id_region))
                    End If

                    NewSegments.Add(New cSTR_RCB_Segment(P1, P2, id_region, Profile))

                    If P2.X < Segment.EndPoint.X Then
                        Dim P3 As New cSTR_Point(Segment.EndPoint.X, Segment.EndPoint.Y + Offset)
                        NewSegments.Add(New cSTR_RCB_Segment(P2, P3, id_region))
                    End If

                End If
            Next
            Line.Clear()
            Line.AddRange(NewSegments)
        Next
    End Sub

    ''' <summary>Dựng vùng Type1 hoàn trả với vát 45° hoặc bậc 90°; tag hai cạnh chuyển tiếp cho đường thép liên tục, không tạo breakpoint.</summary>
    Private Sub RCB_Render_Ex_Insert_Profile_Point_Ex_Type1_Recess(segments As List(Of cSTR_RCB_Segment), profile As cSTR_RCB_Profile, originX As Decimal, height As Decimal, regionId As Integer)
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        Dim startX As Decimal = originX + profile.StartPoint
        Dim chamferRun As Decimal = 0D
        If profile.UseChamfer45 Then chamferRun = Math.Abs(height)
        Dim endX As Decimal = originX + profile.EndPoint + 2D * chamferRun
        Dim source = segments.FirstOrDefault(Function(segment) segment.Profile Is Nothing AndAlso segment.StartPoint.X <= startX AndAlso segment.EndPoint.X >= endX AndAlso segment.EndPoint.X > segment.StartPoint.X)
        If endX <= startX OrElse source Is Nothing Then
            msg_error.Add("Vùng nhấn Type1 phải nằm trên một đoạn biên bê tông liên tục và còn đoạn ngang dương giữa hai góc.")
        ElseIf Not source.StartPoint.Y.KCS_Equals(source.EndPoint.Y, 0.001D) Then
            msg_error.Add("Vùng nhấn Type1 cần biên ngang để bố trí đoạn ngang bê tông và thép chuyển tiếp đúng 1:6.")
        End If
        If msg_error.Count > 0 Then
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        Dim baseY As Decimal = source.StartPoint.Y
        Dim first As New cSTR_Point(startX, baseY)
        Dim loweredFirst As New cSTR_Point(startX + chamferRun, baseY + height)
        Dim loweredLast As New cSTR_Point(endX - chamferRun, baseY + height)
        Dim last As New cSTR_Point(endX, baseY)
        Dim replacement As New List(Of cSTR_RCB_Segment)
        If source.StartPoint.X < startX Then
            replacement.Add(New cSTR_RCB_Segment(source.StartPoint, first, regionId))
        End If
        replacement.Add(New cSTR_RCB_Segment(first, loweredFirst, regionId, profile))
        replacement.Add(New cSTR_RCB_Segment(loweredFirst, loweredLast, regionId))
        replacement.Add(New cSTR_RCB_Segment(loweredLast, last, regionId, profile))
        If endX < source.EndPoint.X Then
            replacement.Add(New cSTR_RCB_Segment(last, source.EndPoint, regionId))
        End If
        Dim index As Integer = segments.IndexOf(source)
        segments.RemoveAt(index)
        segments.InsertRange(index, replacement)
    End Sub

    ''' <summary>
    ''' Vẽ biên mặt đứng và ngắt nét tại trụ hoặc dầm phụ nhô xuống theo phạm vi giao. Giữ vùng hình học dùng cho chọn, thép và DIM.
    ''' </summary>
    Sub RCB_Render_Ex_Add_Beam(ID_Beam As Integer, TopLine As List(Of cSTR_RCB_Segment), BottomLine As List(Of cSTR_RCB_Segment), Optional spanStartX As Decimal = 0D)

        Dim BeamRegion = RCB_Render_Ex_Join_Beam_Polygon(TopLine, BottomLine)

        Dim BeamIdentify_Region As New cSTR_DrawingObject_IndentifyData()
        BeamIdentify_Region.object_id = ID_Beam
        BeamIdentify_Region.object_type = ENUM_ElementType.Beam
        Dim topOpenings = RCB_Render_Ex_Add_Beam_Ex_Get_Pillar_Openings(ID_Beam - 1, spanStartX)
        Dim bottomOpenings = Get_Detailed_Secondary_Beam_Openings(ID_Beam - 1, spanStartX, True)
        RCB_Render_Ex_Add_Beam_Ex_Draw_Border(TopLine, topOpenings, BeamIdentify_Region)
        RCB_Render_Ex_Add_Beam_Ex_Draw_Border(BottomLine, bottomOpenings, BeamIdentify_Region)

        Dim Poly As New cSTR_DrawingPolygon
        Poly.points = BeamRegion
        Poly.fill_brush = ENUM_Color.None
        Poly.stroke_color = ENUM_Color.None
        Poly.suppress_stroke = True
        Poly.indentify_data = BeamIdentify_Region
        Poly.is_ForSelectObject = False
        Poly.is_NotForCAD = True
        Data_Object.Add(Poly)
    End Sub

    ''' <summary>Lấy khoảng bề rộng của các trụ hiện chi tiết để ngắt nét biên trên.</summary>
    Private Function RCB_Render_Ex_Add_Beam_Ex_Get_Pillar_Openings(spanIndex As Integer, spanStartX As Decimal) As List(Of (LeftX As Decimal, RightX As Decimal))
        Dim span As cSTR_RCB_BEAM = SYS_ConfigBeam.List_Beam(spanIndex)
        Dim openings As New List(Of (LeftX As Decimal, RightX As Decimal))()
        If span.SubPoints IsNot Nothing Then
            For Each subPoint As cSTR_RCB_SubPoint In span.SubPoints
                If subPoint Is Nothing OrElse subPoint.Section Is Nothing Then Continue For
                If subPoint.Type <> ENUM_RCB_SubPoint_Type.Pillar Then Continue For
                If subPoint.DisplayMode <> ENUM_RCB_SubPoint_Display_Mode.Detailed Then Continue For
                If subPoint.Section.B <= 0D OrElse subPoint.Section.H <= 0D Then Continue For
                Dim leftX As Decimal = spanStartX + subPoint.X - subPoint.Section.Dx
                openings.Add((leftX, leftX + subPoint.Section.B))
            Next
        End If
        Return openings
    End Function

    ''' <summary>Lấy khoảng bề rộng dầm phụ hiện chi tiết. Biên đáy chỉ ngắt tại dầm phụ nhô xuống theo cao độ tại tim giao.</summary>
    Private Function Get_Detailed_Secondary_Beam_Openings(spanIndex As Integer, spanStartX As Decimal, belowBeamOnly As Boolean) As List(Of (LeftX As Decimal, RightX As Decimal))
        Dim openings As New List(Of (LeftX As Decimal, RightX As Decimal))()
        Dim span As cSTR_RCB_BEAM = SYS_ConfigBeam.List_Beam(spanIndex)
        If span.SubPoints Is Nothing Then Return openings
        For Each subPoint As cSTR_RCB_SubPoint In span.SubPoints
            If subPoint Is Nothing OrElse subPoint.Section Is Nothing Then Continue For
            If subPoint.Type <> ENUM_RCB_SubPoint_Type.Beam OrElse subPoint.DisplayMode <> ENUM_RCB_SubPoint_Display_Mode.Detailed Then Continue For
            If subPoint.Section.B <= 0D OrElse subPoint.Section.H <= 0D Then Continue For
            Dim axisX As Decimal = spanStartX + subPoint.X
            If belowBeamOnly Then
                Dim topY As Decimal = RCB_Render_Ex_SubPoint_Get_Boundary_Y(spanIndex, axisX, True)
                Dim bottomY As Decimal = RCB_Render_Ex_SubPoint_Get_Boundary_Y(spanIndex, axisX, False)
                If topY - subPoint.Section.H >= bottomY Then Continue For
            End If
            Dim leftX As Decimal = axisX - subPoint.Section.Dx
            openings.Add((leftX, leftX + subPoint.Section.B))
        Next
        Return openings
    End Function

    ''' <summary>Vẽ các phần biên còn thấy sau khi ngắt qua vùng giao, dùng polyline gốc khi không có khoảng ngắt.</summary>
    Private Sub RCB_Render_Ex_Add_Beam_Ex_Draw_Border(segments As List(Of cSTR_RCB_Segment), openings As List(Of (LeftX As Decimal, RightX As Decimal)), beamIdentity As cSTR_DrawingObject_IndentifyData)
        If openings.Count = 0 Then
            Dim border As New cSTR_DrawingPolyline()
            border.points = segments.SelectMany(Function(segment) {segment.StartPoint, segment.EndPoint}).Distinct().ToList()
            border.layer = ENUM_DrawingObjectLayer.BORDER
            border.indentify_data = beamIdentity
            border.is_ForSelectObject = False
            Data_Object.Add(border)
            Return
        End If
        For Each segment As cSTR_RCB_Segment In segments
            For Each part In Get_Visible_Border_Parts(segment, openings)
                Dim border As New cSTR_DrawingPolyline()
                border.points = New List(Of cSTR_Point) From {part.First, part.Last}
                border.layer = ENUM_DrawingObjectLayer.BORDER
                border.indentify_data = beamIdentity
                border.is_ForSelectObject = False
                Data_Object.Add(border)
            Next
        Next
    End Sub

    ''' <summary>Loại các khoảng giao khỏi đoạn và nội suy điểm cắt trên biên thật.</summary>
    Private Iterator Function Get_Visible_Border_Parts(segment As cSTR_RCB_Segment, openings As List(Of (LeftX As Decimal, RightX As Decimal))) As IEnumerable(Of (First As cSTR_Point, Last As cSTR_Point))
        Dim minimumX As Decimal = Math.Min(segment.StartPoint.X, segment.EndPoint.X)
        Dim maximumX As Decimal = Math.Max(segment.StartPoint.X, segment.EndPoint.X)
        Dim isVertical As Boolean = maximumX - minimumX <= 0.001D
        Dim visibleIntervals As New List(Of Tuple(Of Decimal, Decimal)) From {Tuple.Create(minimumX, maximumX)}
        For Each opening In openings
            Dim leftX As Decimal = opening.LeftX
            Dim rightX As Decimal = opening.RightX
            Dim remaining As New List(Of Tuple(Of Decimal, Decimal))()
            For Each interval In visibleIntervals
                If isVertical Then
                    If minimumX <= leftX + 0.001D OrElse minimumX >= rightX - 0.001D Then remaining.Add(interval)
                    Continue For
                End If
                Dim cutStart As Decimal = Math.Max(interval.Item1, leftX)
                Dim cutEnd As Decimal = Math.Min(interval.Item2, rightX)
                If cutEnd - cutStart <= 0.001D Then
                    remaining.Add(interval)
                    Continue For
                End If
                If cutStart - interval.Item1 > 0.001D Then remaining.Add(Tuple.Create(interval.Item1, cutStart))
                If interval.Item2 - cutEnd > 0.001D Then remaining.Add(Tuple.Create(cutEnd, interval.Item2))
            Next
            visibleIntervals = remaining
        Next
        For Each interval In visibleIntervals
            Dim first As cSTR_Point
            Dim last As cSTR_Point
            If isVertical Then
                first = segment.StartPoint
                last = segment.EndPoint
            Else
                first = New cSTR_Point(interval.Item1, RCB_Render_Ex_Interpolate_Segment_Y(segment, interval.Item1))
                last = New cSTR_Point(interval.Item2, RCB_Render_Ex_Interpolate_Segment_Y(segment, interval.Item2))
            End If
            If first.Check_Equals(last, 0.001D) Then Continue For
            Yield (first, last)
        Next
    End Function

#End Region

#Region "02 - Thep doc tren va duoi"

    ''' <summary>
    ''' Dựng đường thép trên theo đầu neo hoặc trạm nhịp, xử lý profile/gối rồi offset theo lớp; cập nhật cache đoạn thép, chiều dài và đối tượng bản vẽ.
    ''' </summary>
    Friend Sub RCB_Render_Ex_Rebar_Top()
        If SYS_ConfigBeam.Design Is Nothing OrElse SYS_ConfigBeam.Design.Count = 0 Then
            Exit Sub
        End If
        Dim List_bar As List(Of cSTR_Beam_Bar_Info) = SYS_ConfigBeam.Design.Where(Function(x) x.Layer_ID = ENUM_Beam_Bar_Layer.TOP).ToList
        Dim automaticHooksByBar As New Dictionary(Of Integer, List(Of cSTR_Point))()
        For Each xobject As cSTR_Beam_Bar_Info In List_bar
            xobject.Length_ORG = 0
            xobject.Length_CutRebar = 0
            Dim xList As List(Of cSTR_Point)
            If xobject.SNode.IsSpanStation OrElse xobject.ENode.IsSpanStation Then
                xList = RCB_Render_Ex_Build_Station_RebarPath(xobject, True)
            Else
                xList = RCB_Render_Ex_Build_Legacy_RebarPath(xobject, True)
            End If
            RCB_Render_Ex_Apply_Layer_One_Reinforcement_Hooks(xobject, xList, True)
            If xobject.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR AndAlso xList IsNot Nothing AndAlso xList.Count >= 4 Then
                automaticHooksByBar(xobject.id) = RCB_Render_Ex_Capture_Automatic_M_Hooks(xList)
            End If
            Dim BarPoint_List As List(Of cSTR_Beam_Bar_Point) = RCB_Render_Ex_Insert_Rebar_With_Profile(xList, RCB_Render_Ex_Create_Rebar_Boundary(xobject, True), xobject)
            Dim rendered As New cSTR_Beam_Bar_Rendered_Info
            rendered.id = xobject.id
            rendered.bar_id = xobject.id
            rendered.Info = xobject.Info
            rendered.type_id = 1
            Dim splitHooks As List(Of cSTR_Point) = Nothing
            automaticHooksByBar.TryGetValue(xobject.id, splitHooks)
            Dim List_Segment As List(Of cSTR_Beam_Bar_Rendered_Segment) = RCB_Render_Ex_Xu_Ly_Nhan_Thep(BarPoint_List, True, splitHooks)
            rendered.Segment_List.AddRange(List_Segment)
            List_Beam_Rebar_Rendered.Add(rendered)
        Next
        RCB_Render_Ex_Xu_Ly_Thep_Cot(True)
        Split_Concrete_Supports(List_bar, automaticHooksByBar)
        RCB_Render_Ex_Add_Cut_Anchors(List_bar, True)
        RCB_Render_Ex_Add_Selected_M_Anchors(List_bar, True, automaticHooksByBar)
        RCB_Render_Ex_Prepare_Profile_Alignment(List_bar, automaticHooksByBar, True)

        For Each xobject As cSTR_Beam_Bar_Rendered_Info In RCB_Render_Ex_Order_M_After_Main(List_bar)
            Dim sourceBar As cSTR_Beam_Bar_Info = List_bar.FirstOrDefault(Function(x) x.id = xobject.bar_id)
            If sourceBar Is Nothing Then
                Continue For
            End If
            If sourceBar.Layer_ID = ENUM_Beam_Bar_Layer.BOTTOM Then
                Continue For
            End If
            Dim originalHooks As List(Of cSTR_Point) = Nothing
            automaticHooksByBar.TryGetValue(sourceBar.id, originalHooks)
            Dim physicalPieces = xobject.Segment_List.Where(Function(piece) piece.Point_List IsNot Nothing AndAlso piece.Point_List.Count >= 2).ToList()
            For pieceIndex As Integer = 0 To physicalPieces.Count - 1
                Dim xSegment As cSTR_Beam_Bar_Rendered_Segment = physicalPieces(pieceIndex)
                Dim Rebar As cSTR_Beam_Bar_Info = clsRCB_BarSelection.Get_Piece_Bar(sourceBar, pieceIndex)
                xSegment.Info = kcs_common.clsFunc_JSON.JSON_Make_Copy(Rebar.Info)
                If sourceBar.HiddenPieces IsNot Nothing AndAlso sourceBar.HiddenPieces.Contains(pieceIndex) Then Continue For
                Dim hasAutomaticStart As Boolean = pieceIndex = 0 AndAlso RCB_Render_Ex_Matches_Automatic_M_Hook(xSegment.Point_List, originalHooks, True)
                Dim hasAutomaticEnd As Boolean = pieceIndex = physicalPieces.Count - 1 AndAlso RCB_Render_Ex_Matches_Automatic_M_Hook(xSegment.Point_List, originalHooks, False)
                Dim cover = RCB_Render_Ex_Anchor_Get_Layer_Cover(Rebar)
                Dim RenderPoint_List = RCB_Render_Ex_Offset_Rebar_Piece(xSegment.Point_List, -cover, True, Rebar.id, originalHooks, hasAutomaticStart, hasAutomaticEnd, xSegment.KeepSelectedSupportEnds)
                Dim isFirstPiece As Boolean = pieceIndex = 0
                Dim isLastPiece As Boolean = pieceIndex = physicalPieces.Count - 1
                Dim startDatum = RenderPoint_List(If(hasAutomaticStart, 1, 0)).X
                Dim endDatum = RenderPoint_List(RenderPoint_List.Count - 1 - If(hasAutomaticEnd, 1, 0)).X
                Dim roundingCandidates As New List(Of Func(Of Decimal, List(Of cSTR_Point)))
                Dim hasProfileAnchorage As Boolean = RCB_Render_Ex_Apply_Profile_Anchorage(Rebar, xSegment, RenderPoint_List, True, hasAutomaticStart, hasAutomaticEnd, isFirstPiece, isLastPiece, roundingCandidates)
                Dim hasConcreteAnchorage As Boolean = Apply_Concrete_Support_Anchorage(Rebar, xSegment, RenderPoint_List, True, hasAutomaticStart, hasAutomaticEnd, roundingCandidates)
                hasProfileAnchorage = hasProfileAnchorage OrElse hasConcreteAnchorage
                RCB_Render_Ex_Apply_Piece_Anchors(Rebar, xSegment, pieceIndex, RenderPoint_List, startDatum, endDatum, isFirstPiece, isLastPiece, True, hasAutomaticStart, hasAutomaticEnd)
                isFirstPiece = isFirstPiece AndAlso Not xSegment.HasManualPieceStart
                isLastPiece = isLastPiece AndAlso Not xSegment.HasManualPieceEnd
                hasProfileAnchorage = RCB_Render_Ex_Prepare_Anchorage_Rounding(Rebar, xSegment, RenderPoint_List, hasAutomaticStart, hasAutomaticEnd, isFirstPiece, isLastPiece, hasProfileAnchorage, roundingCandidates)
                If Not hasProfileAnchorage Then RCB_Render_Ex_Align_M_Main_Ends(Rebar, RenderPoint_List, hasAutomaticStart, hasAutomaticEnd, isFirstPiece, isLastPiece)
                clsRCB_RebarLength.Process_Piece(Rebar, xSegment, RenderPoint_List, SYS_Config_Settings.RebarLength, hasAutomaticStart, hasAutomaticEnd, hasProfileAnchorage, roundingCandidates)
                If Not hasProfileAnchorage AndAlso RCB_Render_Ex_Align_M_Main_Ends(Rebar, RenderPoint_List, hasAutomaticStart, hasAutomaticEnd, isFirstPiece, isLastPiece) Then
                    xSegment.Length_CutRebar = clsRCB_RebarLength.Get_Length(RenderPoint_List, hasAutomaticStart, hasAutomaticEnd)
                    xSegment.IsLengthOptimized = False
                End If
                sourceBar.Length_ORG += xSegment.Length_ORG
                sourceBar.Length_CutRebar += xSegment.Length_CutRebar
                RCB_Render_Ex_Validate_Type1_Recess_Cover(Rebar, RenderPoint_List, hasAutomaticStart, hasAutomaticEnd)
                RCB_Render_Ex_Normalize_Automatic_M_Hook_Length(RenderPoint_List, hasAutomaticStart, hasAutomaticEnd)
                RCB_Render_Ex_Validate_Automatic_M_Joints(RenderPoint_List, hasAutomaticStart, hasAutomaticEnd, Rebar.id)
                Validate_Concrete_Support_Clearance(Rebar, RenderPoint_List)
                If hasProfileAnchorage Then
                    xSegment.Point_List = RenderPoint_List
                End If
                If Not hasAutomaticStart AndAlso RCB_Render_Ex_Apply_M_Display_Ends_Ex_Is_Type2_Low_Start(Rebar, xSegment, RenderPoint_List) Then
                    RenderPoint_List = New List(Of cSTR_Point)(RenderPoint_List)
                    RenderPoint_List.Insert(0, RenderPoint_List(0))
                    hasAutomaticStart = True
                End If
                RCB_Render_Ex_Apply_M_Display_Ends(Rebar, RenderPoint_List, hasAutomaticStart, hasAutomaticEnd)
                xSegment.FabricationPoints = RenderPoint_List
                xSegment.RenderPoints = RCB_Render_Ex_Project_Rebar_Piece(Rebar, xSegment, True, cover, hasAutomaticStart, hasAutomaticEnd)
                xSegment.HasDisplayStartHook = hasAutomaticStart
                xSegment.HasDisplayEndHook = hasAutomaticEnd
                RCB_Render_Ex_Add_Rebar(xSegment.RenderPoints, xSegment.Info, Rebar.id, pieceIndex + 1, hasAutomaticStart, hasAutomaticEnd)
            Next
        Next
    End Sub

    ''' <summary>
    ''' Dựng đường thép dưới, xử lý profile và gối rồi offset theo lớp I/M/K/K3; cập nhật cache thép, chiều dài cắt và bản vẽ mặt đứng.
    ''' </summary>
    Sub RCB_Render_Ex_Rebar_Bottom()
        If SYS_ConfigBeam.Design Is Nothing OrElse SYS_ConfigBeam.Design.Count = 0 Then
            Exit Sub
        End If
        Dim List_Bar As List(Of cSTR_Beam_Bar_Info) = SYS_ConfigBeam.Design.Where(Function(x) x.Layer_ID = ENUM_Beam_Bar_Layer.BOTTOM).ToList
        If List_Bar.Count = 0 Then
            Exit Sub
        End If
        Dim automaticHooksByBar As New Dictionary(Of Integer, List(Of cSTR_Point))()
        For Each xobject As cSTR_Beam_Bar_Info In List_Bar
            xobject.Length_ORG = 0
            xobject.Length_CutRebar = 0
            Dim xList As List(Of cSTR_Point)
            If xobject.SNode.IsSpanStation OrElse xobject.ENode.IsSpanStation Then
                xList = RCB_Render_Ex_Build_Station_RebarPath(xobject, False)
            Else
                xList = RCB_Render_Ex_Build_Legacy_RebarPath(xobject, False)
            End If
            RCB_Render_Ex_Apply_Layer_One_Reinforcement_Hooks(xobject, xList, False)
            If xobject.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR AndAlso xList IsNot Nothing AndAlso xList.Count >= 4 Then
                automaticHooksByBar(xobject.id) = RCB_Render_Ex_Capture_Automatic_M_Hooks(xList)
            End If
            Dim BarPoint_List As List(Of cSTR_Beam_Bar_Point) = RCB_Render_Ex_Insert_Rebar_With_Profile(xList, RCB_Render_Ex_Create_Rebar_Boundary(xobject, False), xobject)
            Dim rendered As New cSTR_Beam_Bar_Rendered_Info
            rendered.id = xobject.id
            rendered.bar_id = xobject.id
            rendered.Info = xobject.Info
            rendered.type_id = 1
            Dim splitHooks As List(Of cSTR_Point) = Nothing
            automaticHooksByBar.TryGetValue(xobject.id, splitHooks)
            Dim List_Segment As List(Of cSTR_Beam_Bar_Rendered_Segment) = RCB_Render_Ex_Xu_Ly_Nhan_Thep(BarPoint_List, False, splitHooks)
            rendered.Segment_List.AddRange(List_Segment)
            List_Beam_Rebar_Rendered.Add(rendered)
        Next
        RCB_Render_Ex_Xu_Ly_Thep_Cot(False)
        Split_Concrete_Supports(List_Bar, automaticHooksByBar)
        RCB_Render_Ex_Add_Cut_Anchors(List_Bar, False)
        RCB_Render_Ex_Add_Selected_M_Anchors(List_Bar, False, automaticHooksByBar)
        RCB_Render_Ex_Prepare_Profile_Alignment(List_Bar, automaticHooksByBar, False)

        For Each xobject As cSTR_Beam_Bar_Rendered_Info In RCB_Render_Ex_Order_M_After_Main(List_Bar)
            Dim sourceBar As cSTR_Beam_Bar_Info = List_Bar.FirstOrDefault(Function(x) x.id = xobject.bar_id)
            If sourceBar Is Nothing Then
                Continue For
            End If
            If sourceBar.Layer_ID = ENUM_Beam_Bar_Layer.TOP Then
                Continue For
            End If
            Dim originalHooks As List(Of cSTR_Point) = Nothing
            automaticHooksByBar.TryGetValue(sourceBar.id, originalHooks)
            Dim physicalPieces = xobject.Segment_List.Where(Function(piece) piece.Point_List IsNot Nothing AndAlso piece.Point_List.Count >= 2).ToList()
            For pieceIndex As Integer = 0 To physicalPieces.Count - 1
                Dim xSegment As cSTR_Beam_Bar_Rendered_Segment = physicalPieces(pieceIndex)
                Dim Rebar As cSTR_Beam_Bar_Info = clsRCB_BarSelection.Get_Piece_Bar(sourceBar, pieceIndex)
                xSegment.Info = kcs_common.clsFunc_JSON.JSON_Make_Copy(Rebar.Info)
                If sourceBar.HiddenPieces IsNot Nothing AndAlso sourceBar.HiddenPieces.Contains(pieceIndex) Then Continue For
                Dim hasAutomaticStart As Boolean = pieceIndex = 0 AndAlso RCB_Render_Ex_Matches_Automatic_M_Hook(xSegment.Point_List, originalHooks, True)
                Dim hasAutomaticEnd As Boolean = pieceIndex = physicalPieces.Count - 1 AndAlso RCB_Render_Ex_Matches_Automatic_M_Hook(xSegment.Point_List, originalHooks, False)
                Dim cover = RCB_Render_Ex_Anchor_Get_Layer_Cover(Rebar)
                Dim RenderPoint_List = RCB_Render_Ex_Offset_Rebar_Piece(xSegment.Point_List, -cover, False, Rebar.id, originalHooks, hasAutomaticStart, hasAutomaticEnd, xSegment.KeepSelectedSupportEnds)
                Dim isFirstPiece As Boolean = pieceIndex = 0
                Dim isLastPiece As Boolean = pieceIndex = physicalPieces.Count - 1
                Dim startDatum = RenderPoint_List(If(hasAutomaticStart, 1, 0)).X
                Dim endDatum = RenderPoint_List(RenderPoint_List.Count - 1 - If(hasAutomaticEnd, 1, 0)).X
                Dim roundingCandidates As New List(Of Func(Of Decimal, List(Of cSTR_Point)))
                Dim hasProfileAnchorage As Boolean = RCB_Render_Ex_Apply_Profile_Anchorage(Rebar, xSegment, RenderPoint_List, False, hasAutomaticStart, hasAutomaticEnd, isFirstPiece, isLastPiece, roundingCandidates)
                Dim hasConcreteAnchorage As Boolean = Apply_Concrete_Support_Anchorage(Rebar, xSegment, RenderPoint_List, False, hasAutomaticStart, hasAutomaticEnd, roundingCandidates)
                hasProfileAnchorage = hasProfileAnchorage OrElse hasConcreteAnchorage
                RCB_Render_Ex_Apply_Piece_Anchors(Rebar, xSegment, pieceIndex, RenderPoint_List, startDatum, endDatum, isFirstPiece, isLastPiece, False, hasAutomaticStart, hasAutomaticEnd)
                isFirstPiece = isFirstPiece AndAlso Not xSegment.HasManualPieceStart
                isLastPiece = isLastPiece AndAlso Not xSegment.HasManualPieceEnd
                hasProfileAnchorage = RCB_Render_Ex_Prepare_Anchorage_Rounding(Rebar, xSegment, RenderPoint_List, hasAutomaticStart, hasAutomaticEnd, isFirstPiece, isLastPiece, hasProfileAnchorage, roundingCandidates)
                If Not hasProfileAnchorage Then RCB_Render_Ex_Align_M_Main_Ends(Rebar, RenderPoint_List, hasAutomaticStart, hasAutomaticEnd, isFirstPiece, isLastPiece)
                Process_Bottom_Anchorage(Rebar, xSegment, RenderPoint_List, hasAutomaticStart, hasAutomaticEnd, hasProfileAnchorage, roundingCandidates, isFirstPiece, isLastPiece)
                If Not hasProfileAnchorage AndAlso RCB_Render_Ex_Align_M_Main_Ends(Rebar, RenderPoint_List, hasAutomaticStart, hasAutomaticEnd, isFirstPiece, isLastPiece) Then
                    xSegment.Length_CutRebar = clsRCB_RebarLength.Get_Length(RenderPoint_List, hasAutomaticStart, hasAutomaticEnd)
                    xSegment.IsLengthOptimized = False
                End If
                sourceBar.Length_ORG += xSegment.Length_ORG
                sourceBar.Length_CutRebar += xSegment.Length_CutRebar
                RCB_Render_Ex_Validate_Type1_Recess_Cover(Rebar, RenderPoint_List, hasAutomaticStart, hasAutomaticEnd)
                RCB_Render_Ex_Normalize_Automatic_M_Hook_Length(RenderPoint_List, hasAutomaticStart, hasAutomaticEnd)
                RCB_Render_Ex_Validate_Automatic_M_Joints(RenderPoint_List, hasAutomaticStart, hasAutomaticEnd, Rebar.id)
                Validate_Concrete_Support_Clearance(Rebar, RenderPoint_List)
                If hasProfileAnchorage Then
                    xSegment.Point_List = RenderPoint_List
                End If
                RCB_Render_Ex_Apply_M_Display_Ends(Rebar, RenderPoint_List, hasAutomaticStart, hasAutomaticEnd)
                xSegment.FabricationPoints = RenderPoint_List
                xSegment.RenderPoints = RCB_Render_Ex_Project_Rebar_Piece(Rebar, xSegment, False, cover, hasAutomaticStart, hasAutomaticEnd)
                xSegment.HasDisplayStartHook = hasAutomaticStart
                xSegment.HasDisplayEndHook = hasAutomaticEnd
                RCB_Render_Ex_Add_Rebar(xSegment.RenderPoints, xSegment.Info, Rebar.id, pieceIndex + 1, hasAutomaticStart, hasAutomaticEnd)
            Next
        Next
    End Sub

    Private Function RCB_Render_Ex_Project_Rebar_Piece(bar As cSTR_Beam_Bar_Info, piece As cSTR_Beam_Bar_Rendered_Segment, isTop As Boolean, fabricationCover As Decimal, hasStartSymbol As Boolean, hasEndSymbol As Boolean) As List(Of cSTR_Point)
        Dim points = piece.FabricationPoints
        Dim displayCover = RCB_Render_Ex_Anchor_Get_Layer_Cover(bar, forDrawing:=True)
        Dim offset As Decimal = fabricationCover - displayCover
        If offset = 0D Then Return points

        Dim firstIndex As Integer = If(hasStartSymbol, 1, 0)
        Dim lastIndex As Integer = points.Count - 1 - If(hasEndSymbol, 1, 0)
        Dim body = points.GetRange(firstIndex, lastIndex - firstIndex + 1)
        Dim projected = RCB_Render_Ex_Offset_Polyline(body, offset, isTop)
        If piece.KeepSelectedSupportEnds OrElse piece.HasManualPieceStart Then
            RCB_Render_Ex_Offset_Rebar_Piece_Ex_Keep_Endpoint_X(projected, 0, 1, body.First().X)
        End If
        If piece.KeepSelectedSupportEnds OrElse piece.HasManualPieceEnd Then
            RCB_Render_Ex_Offset_Rebar_Piece_Ex_Keep_Endpoint_X(projected, projected.Count - 1, projected.Count - 2, body.Last().X)
        End If

        If piece.StartType2Drop IsNot Nothing AndAlso Not piece.HasManualPieceStart Then
            RCB_Render_Ex_Project_Rebar_Piece_Ex_Set_Type2_Hook(piece.StartType2Drop, body, projected, 0, 1, 2)
        End If
        If piece.EndType2Drop IsNot Nothing AndAlso Not piece.HasManualPieceEnd Then
            Dim tip As Integer = body.Count - 1
            RCB_Render_Ex_Project_Rebar_Piece_Ex_Set_Type2_Hook(piece.EndType2Drop, body, projected, tip, tip - 1, tip - 2)
        End If

        If hasStartSymbol Then
            Dim tip = points.First()
            projected.Insert(0, New cSTR_Point(projected.First().X + tip.X - body.First().X, projected.First().Y + tip.Y - body.First().Y))
        End If
        If hasEndSymbol Then
            Dim tip = points.Last()
            projected.Add(New cSTR_Point(projected.Last().X + tip.X - body.Last().X, projected.Last().Y + tip.Y - body.Last().Y))
        End If
        Return projected
    End Function

    Private Sub RCB_Render_Ex_Project_Rebar_Piece_Ex_Set_Type2_Hook(profile As cSTR_RCB_Segment, body As List(Of cSTR_Point), projected As List(Of cSTR_Point), tip As Integer, bend As Integer, joint As Integer)
        If body.Count < 4 OrElse projected.Count <> body.Count Then Return
        If Not body(tip).Y.KCS_Equals(body(bend).Y, 0.001D) OrElse Not body(bend).X.KCS_Equals(body(joint).X, 0.001D) Then Return
        If body(bend).Y >= body(joint).Y - 0.001D Then Return
        Dim hookY = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Type2_Hook_Y(profile, projected(bend).X, forDrawing:=True)
        If Not hookY.HasValue Then Return
        projected(bend) = New cSTR_Point(projected(bend).X, hookY.Value)
        projected(tip) = New cSTR_Point(projected(tip).X, hookY.Value)
    End Sub

    ''' <summary>Dựng lại đầu neo đã nhập của mảnh từ mốc thân sau khi bộ dựng xác định tuyến tự động.</summary>
    Private Sub RCB_Render_Ex_Apply_Piece_Anchors(bar As cSTR_Beam_Bar_Info, piece As cSTR_Beam_Bar_Rendered_Segment, index As Integer, points As List(Of cSTR_Point), startDatum As Decimal, endDatum As Decimal, isFirstPiece As Boolean, isLastPiece As Boolean, isTop As Boolean, ByRef hasStart As Boolean, ByRef hasEnd As Boolean)
        Dim anchors As cSTR_Beam_Bar_Piece_Anchors = Nothing
        If bar.PieceAnchors IsNot Nothing Then bar.PieceAnchors.TryGetValue(index, anchors)
        Dim startNode = anchors?.Start
        Dim endNode = anchors?.Finish
        If isFirstPiece AndAlso Not piece.StartCutFaceX.HasValue AndAlso piece.ConcreteStartSupportIndex < 0 AndAlso bar.SNode.AnchorByManual AndAlso bar.SNode.PreserveManualAnchorDimensions Then
            startNode = bar.SNode
            startDatum = RCB_Render_Ex_Resolve_Station_Point(startNode, True, isTop).X
        End If
        If isLastPiece AndAlso Not piece.EndCutFaceX.HasValue AndAlso piece.ConcreteEndSupportIndex < 0 AndAlso bar.ENode.AnchorByManual AndAlso bar.ENode.PreserveManualAnchorDimensions Then
            endNode = bar.ENode
            endDatum = RCB_Render_Ex_Resolve_Station_Point(endNode, False, isTop).X
        End If
        If startNode IsNot Nothing AndAlso startNode.AnchorByManual Then
            Dim face As Decimal = piece.StartCutFaceX.GetValueOrDefault(startDatum)
            If piece.ConcreteStartSupportIndex >= 0 Then
                face = List_Region_Support(piece.ConcreteStartSupportIndex).Max(Function(point) point.X) + RCB_Render_Ex_Anchor_Get_Layer_Cover(bar)
            End If
            piece.StartAnchorTransfer = RCB_Render_Ex_Apply_Piece_Anchors_Ex_Replace(points, startNode, face, True, isTop, hasStart, bar, piece.StartCutFaceX.HasValue)
            piece.HasManualPieceStart = True
        End If
        If endNode IsNot Nothing AndAlso endNode.AnchorByManual Then
            Dim face As Decimal = piece.EndCutFaceX.GetValueOrDefault(endDatum)
            If piece.ConcreteEndSupportIndex >= 0 Then
                face = List_Region_Support(piece.ConcreteEndSupportIndex).Min(Function(point) point.X) - RCB_Render_Ex_Anchor_Get_Layer_Cover(bar)
            End If
            piece.EndAnchorTransfer = RCB_Render_Ex_Apply_Piece_Anchors_Ex_Replace(points, endNode, face, False, isTop, hasEnd, bar, piece.EndCutFaceX.HasValue)
            piece.HasManualPieceEnd = True
        End If
    End Sub

    ''' <summary>Thay neo tại mốc thân và trả phần L1 đã chuyển sang L2, không sửa nút nhập tay.</summary>
    Private Function RCB_Render_Ex_Apply_Piece_Anchors_Ex_Replace(points As List(Of cSTR_Point), node As cSTR_Beam_Bar_Node, face As Decimal, isStart As Boolean, isTop As Boolean, ByRef hasMarker As Boolean, bar As cSTR_Beam_Bar_Info, isCutEnd As Boolean) As Decimal
        If Not isStart Then points.Reverse()
        If hasMarker Then points.RemoveAt(0)
        hasMarker = False
        Dim direction As Integer = If(isStart, 1, -1)
        Dim nextIndex As Integer = points.FindIndex(Function(point) direction * (point.X - face) > 0.001D)
        If nextIndex < 0 Then Throw New InvalidOperationException($"Thanh {bar.id}: không xác định được thân mảnh tại mốc neo nhập tay.")
        Dim joint As cSTR_Point = points(0)
        If nextIndex > 0 Then
            Dim previous = points(nextIndex - 1)
            Dim following = points(nextIndex)
            Dim y = previous.Y + (face - previous.X) * (following.Y - previous.Y) / (following.X - previous.X)
            joint = New cSTR_Point(face, y)
            points.RemoveRange(0, nextIndex)
        ElseIf points.Count > 1 AndAlso Not points(1).X.KCS_Equals(joint.X, 0.001D) Then
            Dim following = points(1)
            Dim y = joint.Y + (face - joint.X) * (following.Y - joint.Y) / (following.X - joint.X)
            joint = New cSTR_Point(face, y)
        End If
        Dim transfer As Decimal = 0D
        If isCutEnd AndAlso bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
            transfer = RCB_Render_Ex_Apply_Piece_Anchors_Ex_Get_Hook_Transfer(bar, node, joint, isStart, isTop)
        End If
        Dim anchorNode = node
        If transfer > 0D Then
            anchorNode = New cSTR_Beam_Bar_Node With {
                .L1_User = node.L1_User - transfer,
                .L2_User = node.L2_User + transfer}
        End If
        Dim anchor = RCB_Render_Ex_Build_Manual_Station_Endpoint(anchorNode, joint, isStart, isTop)
        If Not isStart Then anchor.Reverse()
        If points(0).Check_Equals(joint, 0.001D) Then anchor.RemoveAt(anchor.Count - 1)
        points.InsertRange(0, anchor)
        If Not isStart Then points.Reverse()
        Return transfer
    End Function

    ''' <summary>Tính phần neo ngang M cần chuyển sang móc khi hành lang thẳng qua gối không đủ chỗ.</summary>
    Private Function RCB_Render_Ex_Apply_Piece_Anchors_Ex_Get_Hook_Transfer(bar As cSTR_Beam_Bar_Info, node As cSTR_Beam_Bar_Node, joint As cSTR_Point, isStart As Boolean, isTop As Boolean) As Decimal
        Const tolerance As Decimal = 0.001D
        For supportIndex As Integer = 1 To List_Region_Support.Count - 2
            Select Case SYS_ConfigBeam.List_Support(supportIndex).type
                Case ENUM_BeamSupportType.COLUMN, ENUM_BeamSupportType.COLUMN_TOP, ENUM_BeamSupportType.WALL
                Case Else
                    Continue For
            End Select
            Dim region = List_Region_Support(supportIndex)
            If region Is Nothing OrElse region.Count = 0 Then Continue For
            Dim left As Decimal = region.Min(Function(point) point.X)
            Dim right As Decimal = region.Max(Function(point) point.X)
            Dim nearFace As Decimal = If(isStart, right, left)
            If Not joint.X.KCS_Equals(nearFace, tolerance) Then Continue For
            Dim cover = RCB_Render_Ex_Anchor_Get_Layer_Cover(bar)
            Dim horizontal As Decimal = right - left - cover
            If node.L1_User <= Math.Max(0D, horizontal) + tolerance Then Return 0D
            If RCB_Render_Ex_Anchor_Can_Extend_Straight(supportIndex, Not isStart, joint.Y, node.L1_User, cover) Then Return 0D

            Dim transfer As Decimal = node.L1_User - horizontal
            Dim bendX As Decimal = If(isStart, left + cover, right - cover)
            Dim hookLength As Decimal = node.L2_User + transfer
            Dim hookY As Decimal = joint.Y + If(isTop, -hookLength, hookLength)
            If horizontal > tolerance AndAlso
                bendX - cover >= left - tolerance AndAlso bendX + cover <= right + tolerance AndAlso
                Math.Min(joint.Y, hookY) - cover >= region.Min(Function(point) point.Y) - tolerance AndAlso
                Math.Max(joint.Y, hookY) + cover <= region.Max(Function(point) point.Y) + tolerance Then
                Return transfer
            End If
            Dim endpoint As String = If(isStart, "đầu", "cuối")
            Throw New InvalidOperationException($"Thanh {bar.id}: gối {supportIndex + 1} không đủ chỗ bẻ phần L1 vượt gối vào L2 tại {endpoint} mảnh.")
        Next
        Return 0D
    End Function

    ''' <summary>
    ''' Ghép đầu neo legacy và các điểm biên nhịp nằm giữa hai điểm nối thành đường thép liên tục, bỏ các điểm kề trùng nhau.
    ''' </summary>
    Private Function RCB_Render_Ex_Build_Legacy_RebarPath(bar As cSTR_Beam_Bar_Info, isTop As Boolean) As List(Of cSTR_Point)
        Dim points As New List(Of cSTR_Point)
        Dim barBoundary = RCB_Render_Ex_Create_Rebar_Boundary(bar, isTop)
        Dim startPoints = RCB_Render_Ex_Build_Legacy_Endpoint(bar, True, isTop)
        Dim endPoints = RCB_Render_Ex_Build_Legacy_Endpoint(bar, False, isTop)
        points.AddRange(startPoints)
        Dim startConnectionX As Decimal = startPoints.Last().X
        Dim endConnectionX As Decimal = endPoints.First().X

        For regionIndex = 0 To List_Region_Beam.Count - 1
            If regionIndex < bar.SNode.ID OrElse regionIndex >= bar.ENode.ID Then
                Continue For
            End If

            Dim spanId = SYS_ConfigBeam.List_Beam(regionIndex).id
            Dim segments = barBoundary.Where(Function(segment) segment.region_id = spanId).ToList()
            RCB_Render_Ex_Append_Interior_RebarPoint(points, segments.First().StartPoint, startConnectionX, endConnectionX)
            If SYS_ConfigBeam.List_Beam(regionIndex).List_Profile.Any(Function(profile) profile.IsType1Recess) Then
                For Each segment In segments
                    RCB_Render_Ex_Append_Interior_RebarPoint(points, segment.StartPoint, startConnectionX, endConnectionX)
                    RCB_Render_Ex_Append_Interior_RebarPoint(points, segment.EndPoint, startConnectionX, endConnectionX)
                Next
            End If
            RCB_Render_Ex_Append_Interior_RebarPoint(points, segments.Last().EndPoint, startConnectionX, endConnectionX)
        Next

        For Each point As cSTR_Point In endPoints
            RCB_Render_Ex_Append_RebarPoint(points, point)
        Next
        Return points
    End Function

    ''' <summary>
    ''' Ghép đầu thanh theo trạm và các điểm biên/profile trong phạm vi nối thành đường thép; báo lỗi nếu điểm cuối không nằm sau điểm đầu.
    ''' </summary>
    Private Function RCB_Render_Ex_Build_Station_RebarPath(bar As cSTR_Beam_Bar_Info, isTop As Boolean) As List(Of cSTR_Point)
        Dim startPoint = RCB_Render_Ex_Resolve_Station_Point(bar.SNode, True, isTop)
        Dim endPoint = RCB_Render_Ex_Resolve_Station_Point(bar.ENode, False, isTop)
        Dim segments = RCB_Render_Ex_Create_Rebar_Boundary(bar, isTop)
        startPoint = RCB_Render_Ex_Create_Rebar_Boundary_Ex_Station(startPoint, segments, bar.SNode, True)
        endPoint = RCB_Render_Ex_Create_Rebar_Boundary_Ex_Station(endPoint, segments, bar.ENode, False)
        If endPoint.X <= startPoint.X Then
            Throw New InvalidOperationException($"Thanh thép {bar.id} phải có điểm cuối nằm sau điểm đầu.")
        End If

        Dim points As New List(Of cSTR_Point)
        Dim startPoints = RCB_Render_Ex_Build_Station_Endpoint(bar, True, isTop, startPoint)
        Dim endPoints = RCB_Render_Ex_Build_Station_Endpoint(bar, False, isTop, endPoint)
        For Each point In startPoints
            RCB_Render_Ex_Append_RebarPoint(points, point)
        Next
        Dim startConnectionX As Decimal = Math.Max(startPoint.X, startPoints.Last().X)
        Dim endConnectionX As Decimal = Math.Min(endPoint.X, endPoints.First().X)
        If startPoint.X >= startConnectionX Then
            RCB_Render_Ex_Append_RebarPoint(points, startPoint)
        End If

        Dim firstSpan = RCB_Render_Ex_Get_Node_SpanIndex(bar.SNode, True)
        Dim lastSpan = RCB_Render_Ex_Get_Node_SpanIndex(bar.ENode, False)
        For spanIndex = firstSpan To lastSpan
            Dim region = List_Region_Beam(spanIndex)
            Dim leftX = region.Min(Function(point) point.X)
            Dim rightX = region.Max(Function(point) point.X)
            Dim hasLocalRecess As Boolean = SYS_ConfigBeam.List_Beam(spanIndex).List_Profile.Any(Function(profile) profile.IsType1Recess)
            If Not hasLocalRecess AndAlso leftX > startConnectionX AndAlso leftX < endConnectionX Then
                RCB_Render_Ex_Append_RebarPoint(points, RCB_Render_Ex_Resolve_Beam_Point(spanIndex, leftX, isTop))
            End If

            Dim spanId As Integer = SYS_ConfigBeam.List_Beam(spanIndex).id
            Dim spanSegments = segments.Where(Function(segment) segment.region_id = spanId).ToList()
            For Each segment In spanSegments
                RCB_Render_Ex_Append_Interior_RebarPoint(points, segment.StartPoint, startConnectionX, endConnectionX)
                RCB_Render_Ex_Append_Interior_RebarPoint(points, segment.EndPoint, startConnectionX, endConnectionX)
            Next

            If Not hasLocalRecess AndAlso rightX > startConnectionX AndAlso rightX < endConnectionX Then
                RCB_Render_Ex_Append_RebarPoint(points, RCB_Render_Ex_Resolve_Beam_Point(spanIndex, rightX, isTop))
            End If
        Next

        If endPoint.X <= endConnectionX Then
            RCB_Render_Ex_Append_RebarPoint(points, endPoint)
        End If
        For Each point In endPoints
            RCB_Render_Ex_Append_RebarPoint(points, point)
        Next
        Return points
    End Function

    ''' <summary>Dựng riêng tuyến thân thép 1:6 cho vùng nhấn cục bộ; không đổi biên bê tông, không tách thanh tại hai góc, giữ profile cũ nguyên trạng.</summary>
    Private Function RCB_Render_Ex_Create_Rebar_Boundary(bar As cSTR_Beam_Bar_Info, isTop As Boolean) As List(Of cSTR_RCB_Segment)
        Dim source As List(Of cSTR_RCB_Segment) = List_Segment_Bottom
        If isTop Then
            source = List_Segment_Top
        End If
        Dim result As New List(Of cSTR_RCB_Segment)(source)
        Dim cover As Decimal = RCB_Render_Ex_Anchor_Get_Layer_Cover(bar)
        Dim firstSpan As Integer = RCB_Render_Ex_Get_Node_SpanIndex(bar.SNode, True)
        Dim lastSpan As Integer = RCB_Render_Ex_Get_Node_SpanIndex(bar.ENode, False)
        For spanIndex As Integer = firstSpan To lastSpan
            Dim span = SYS_ConfigBeam.List_Beam(spanIndex)
            Dim spanSegments = source.Where(Function(segment) segment.region_id = span.id).ToList()
            Dim localProfiles = span.List_Profile.Where(Function(profile) profile.IsType1Recess).ToList()
            Dim previousEnd As Decimal = Decimal.MinValue
            For Each profile In localProfiles
                Dim height As Decimal = profile.Bottom
                If isTop Then
                    height = profile.Top
                End If
                If height = 0 Then
                    Continue For
                End If
                Dim joints = spanSegments.Where(Function(segment) Object.ReferenceEquals(segment.Profile, profile)).ToList()
                Dim msg_error As New List(Of String)
                msg_error.Clear()
                If joints.Count <> 2 Then
                    msg_error.Add($"Nhịp {spanIndex + 1}: không tìm đủ hai đoạn chuyển tiếp của vùng nhấn Type1.")
                    Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
                End If
                Dim startX As Decimal = joints(0).StartPoint.X
                Dim endX As Decimal = joints(1).EndPoint.X
                Dim baseY As Decimal = joints(0).StartPoint.Y
                Dim run As Decimal = 6D * Math.Abs(height)
                Dim rampStart As Decimal = startX + cover
                Dim flatStart As Decimal = rampStart + run
                Dim rampEnd As Decimal = endX - cover
                Dim flatEnd As Decimal = rampEnd - run
                Dim goesIntoBeam As Boolean = (isTop AndAlso height < 0D) OrElse (Not isTop AndAlso height > 0D)
                If goesIntoBeam Then
                    flatStart = joints(0).EndPoint.X - cover
                    rampStart = flatStart - run
                    flatEnd = joints(1).StartPoint.X + cover
                    rampEnd = flatEnd + run
                End If
                Dim atLeftFace As Boolean = startX.KCS_Equals(spanSegments.First().StartPoint.X, 0.001D)
                Dim atRightFace As Boolean = endX.KCS_Equals(spanSegments.Last().EndPoint.X, 0.001D)
                Dim startsAtLoweredFace As Boolean = goesIntoBeam AndAlso atLeftFace AndAlso (firstSpan = spanIndex OrElse SYS_ConfigBeam.List_Support(spanIndex).type = ENUM_BeamSupportType.CONCRETE_SUPPORT)
                Dim endsAtLoweredFace As Boolean = goesIntoBeam AndAlso atRightFace AndAlso (lastSpan = spanIndex OrElse SYS_ConfigBeam.List_Support(spanIndex + 1).type = ENUM_BeamSupportType.CONCRETE_SUPPORT)
                Dim minimumX As Decimal = spanSegments.First().StartPoint.X
                Dim maximumX As Decimal = spanSegments.Last().EndPoint.X
                If startsAtLoweredFace Then
                    rampStart = startX
                    flatStart = startX
                ElseIf atLeftFace AndAlso goesIntoBeam Then
                    minimumX = RCB_Render_Ex_Type1_Recess_Support_Limit(bar, spanIndex, True, isTop, baseY, cover)
                End If
                If endsAtLoweredFace Then
                    rampEnd = endX
                    flatEnd = endX
                ElseIf atRightFace AndAlso goesIntoBeam Then
                    maximumX = RCB_Render_Ex_Type1_Recess_Support_Limit(bar, spanIndex, False, isTop, baseY, cover)
                End If
                If flatEnd < flatStart OrElse rampStart < minimumX OrElse rampEnd > maximumX OrElse rampStart <= previousEnd Then
                    If (atLeftFace AndAlso Not startsAtLoweredFace AndAlso rampStart < minimumX) OrElse (atRightFace AndAlso Not endsAtLoweredFace AndAlso rampEnd > maximumX) Then
                        msg_error.Add($"Thanh thép {bar.id}, nhịp {spanIndex + 1}: gối kề không đủ chỗ cho tuyến xuyên gối dài ngang {run} mm và ABV {cover}; không tự kéo đoạn xiên sang nhịp khác hoặc rút ngắn neo.")
                    Else
                        msg_error.Add($"Thanh thép {bar.id}, nhịp {spanIndex + 1}: không đủ chỗ cho các đoạn xiên 6×|H1| còn lại và ABV {cover}; hãy đổi L1/L2 hoặc giảm |L3|.")
                    End If
                End If
                If spanSegments.Any(Function(segment) segment.Profile IsNot Nothing AndAlso Not Object.ReferenceEquals(segment.Profile, profile) AndAlso segment.EndPoint.X >= rampStart AndAlso segment.StartPoint.X <= rampEnd) Then
                    msg_error.Add($"Thanh thép {bar.id}: đoạn xiên vùng nhấn chồng vào một chuyển tiếp bê tông khác.")
                End If
                If msg_error.Count > 0 Then
                    Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
                End If
                Dim replaceStart As Decimal = Math.Min(startX, rampStart)
                Dim replaceEnd As Decimal = Math.Max(endX, rampEnd)
                Dim vertices As New List(Of cSTR_Point) From {
                    New cSTR_Point(replaceStart, baseY),
                    New cSTR_Point(rampStart, baseY),
                    New cSTR_Point(flatStart, baseY + height),
                    New cSTR_Point(flatEnd, baseY + height),
                    New cSTR_Point(rampEnd, baseY),
                    New cSTR_Point(replaceEnd, baseY)
                }
                If startsAtLoweredFace Then
                    vertices.RemoveRange(0, 2)
                End If
                If endsAtLoweredFace Then
                    vertices.RemoveRange(vertices.Count - 2, 2)
                End If
                Dim replaced As New List(Of cSTR_RCB_Segment)
                For Each segment In result
                    If Object.ReferenceEquals(segment.Profile, profile) Then
                        Continue For
                    End If
                    If segment.region_id <> span.id OrElse segment.EndPoint.X <= replaceStart OrElse segment.StartPoint.X >= replaceEnd Then
                        replaced.Add(segment)
                        Continue For
                    End If
                    If segment.StartPoint.X < replaceStart Then
                        replaced.Add(New cSTR_RCB_Segment(segment.StartPoint, vertices.First(), span.id))
                    End If
                    If segment.EndPoint.X > replaceEnd Then
                        replaced.Add(New cSTR_RCB_Segment(vertices.Last(), segment.EndPoint, span.id))
                    End If
                Next
                For index As Integer = 1 To vertices.Count - 1
                    If Not vertices(index - 1).Check_Equals(vertices(index), 0.001D) Then
                        replaced.Add(New cSTR_RCB_Segment(vertices(index - 1), vertices(index), span.id))
                    End If
                Next
                result = replaced.OrderBy(Function(segment) segment.StartPoint.X).ToList()
                previousEnd = rampEnd
            Next
        Next
        Return result
    End Function

    ''' <summary>Lấy cao độ vùng hạ cốt sát gối để đặt đầu thép; giữ X tại mặt gối, không dời mốc sang cuối vát 45° hoặc sửa bê tông.</summary>
    Friend Function RCB_Render_Ex_Type1_Recess_Face_Point(segments As List(Of cSTR_RCB_Segment), isStart As Boolean) As cSTR_Point
        Dim edge As cSTR_RCB_Segment = segments.Last()
        If isStart Then
            edge = segments.First()
        End If
        If edge.Profile IsNot Nothing AndAlso edge.Profile.IsType1Recess AndAlso (edge.Profile.Top < 0D OrElse edge.Profile.Bottom > 0D) Then
            If isStart Then
                Return New cSTR_Point(edge.StartPoint.X, edge.EndPoint.Y)
            End If
            Return New cSTR_Point(edge.EndPoint.X, edge.StartPoint.Y)
        End If
        If isStart Then
            Return edge.StartPoint
        End If
        Return edge.EndPoint
    End Function

    ''' <summary>Đặt đầu thân ở trạm lên tuyến thép cục bộ trước khi dựng neo; dữ liệu trạm và breakpoint vẫn giữ nguyên X.</summary>
    Private Function RCB_Render_Ex_Create_Rebar_Boundary_Ex_Station(point As cSTR_Point, segments As List(Of cSTR_RCB_Segment), node As cSTR_Beam_Bar_Node, isStart As Boolean) As cSTR_Point
        Dim spanIndex As Integer = RCB_Render_Ex_Get_Node_SpanIndex(node, isStart)
        Dim span = SYS_ConfigBeam.List_Beam(spanIndex)
        If Not span.List_Profile.Any(Function(profile) profile.IsType1Recess) Then
            Return point
        End If
        Dim segment = segments.FirstOrDefault(Function(item) item.region_id = span.id AndAlso item.StartPoint.X <= point.X AndAlso item.EndPoint.X >= point.X AndAlso item.EndPoint.X > item.StartPoint.X)
        If segment Is Nothing Then
            Return point
        End If
        Return New cSTR_Point(point.X, RCB_Render_Ex_Interpolate_Segment_Y(segment, point.X))
    End Function

    ''' <summary>Bảo vệ chiều dài neo qua gối và vùng nhấn khi làm tròn; chỉ bù ở đầu tự động còn trống và còn đủ lớp bảo vệ.</summary>
    Private Function RCB_Render_Ex_Prepare_Anchorage_Rounding(bar As cSTR_Beam_Bar_Info, piece As cSTR_Beam_Bar_Rendered_Segment, points As List(Of cSTR_Point), hasStartHook As Boolean, hasEndHook As Boolean, isFirstPiece As Boolean, isLastPiece As Boolean, hasAnchorage As Boolean, candidates As List(Of Func(Of Decimal, List(Of cSTR_Point)))) As Boolean
        Dim minimumPieceX As Decimal = points.Min(Function(point) point.X)
        Dim maximumPieceX As Decimal = points.Max(Function(point) point.X)
        Dim touchesLocalSpan As Boolean = False
        For Each span In SYS_ConfigBeam.List_Beam
            If Not span.List_Profile.Any(Function(profile) profile.IsType1Recess) Then
                Continue For
            End If
            Dim boundary = List_Segment_Top.Where(Function(segment) segment.region_id = span.id).ToList()
            If maximumPieceX > boundary.First().StartPoint.X AndAlso minimumPieceX < boundary.Last().EndPoint.X Then
                touchesLocalSpan = True
                Exit For
            End If
        Next
        Dim cover As Decimal = RCB_Render_Ex_Anchor_Get_Layer_Cover(bar)
        Dim endSupport As Integer = RCB_Render_Ex_Prepare_Anchorage_Rounding_Ex_Find_Straight_Anchor(bar, points, False, hasEndHook, isLastPiece, cover)
        Dim startSupport As Integer = RCB_Render_Ex_Prepare_Anchorage_Rounding_Ex_Find_Straight_Anchor(bar, points, True, hasStartHook, isFirstPiece, cover)
        If Not touchesLocalSpan AndAlso endSupport < 0 AndAlso startSupport < 0 Then
            Return hasAnchorage
        End If
        If touchesLocalSpan Then
            RCB_Render_Ex_Validate_Type1_Recess_Cover(bar, points, hasStartHook, hasEndHook)
        End If
        If endSupport >= 0 Then
            candidates.Add(Function(extension) RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Extend_Opposite_End(points, extension, cover, False, hasEndHook, bar.id, endSupport))
        End If
        If startSupport >= 0 Then
            candidates.Add(Function(extension) RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Extend_Opposite_End(points, extension, cover, True, hasStartHook, bar.id, startSupport))
        End If
        If Not hasAnchorage Then
            If endSupport < 0 AndAlso piece.AlignedEndAnchorage <= 0D AndAlso piece.ConcreteEndSupportIndex < 0 AndAlso Not (isLastPiece AndAlso bar.ENode.AnchorByManual) Then
                candidates.Add(Function(extension) RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Extend_Opposite_End(points, extension, cover, False, hasEndHook, bar.id))
            End If
            If startSupport < 0 AndAlso piece.AlignedStartAnchorage <= 0D AndAlso piece.ConcreteStartSupportIndex < 0 AndAlso Not (isFirstPiece AndAlso bar.SNode.AnchorByManual) Then
                candidates.Add(Function(extension) RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Extend_Opposite_End(points, extension, cover, True, hasStartHook, bar.id))
            End If
        End If
        Return True
    End Function

    ''' <summary>Nhận diện đầu neo thẳng đã offset cần bê tông nhịp kề, kể cả đầu mảnh do CUT; trả chỉ số gối để kiểm tra lại khi bù chiều dài.</summary>
    Private Function RCB_Render_Ex_Prepare_Anchorage_Rounding_Ex_Find_Straight_Anchor(bar As cSTR_Beam_Bar_Info, points As List(Of cSTR_Point), isStart As Boolean, hasDisplayHook As Boolean, isSourceEnd As Boolean, cover As Decimal) As Integer
        If Not SYS_Config_Settings.Anchor.UseRuleBasedAnchorage OrElse SYS_ConfigBeam.List_Beam.Count < 2 Then Return -1
        If points.Count < If(hasDisplayHook, 3, 2) Then Return -1
        Dim direction As Integer = If(isStart, -1, 1)
        Dim tipIndex As Integer = If(isStart, 0, points.Count - 1)
        If hasDisplayHook Then tipIndex -= direction
        Dim tip = points(tipIndex)
        Dim adjacent = points(tipIndex - direction)
        If Not tip.Y.KCS_Equals(adjacent.Y, 0.001D) OrElse direction * (tip.X - adjacent.X) <= 0.001D Then Return -1

        Dim firstSupport As Integer = 1
        Dim lastSupport As Integer = SYS_ConfigBeam.List_Support.Count - 2
        If isSourceEnd Then
            Dim node = If(isStart, bar.SNode, bar.ENode)
            If node.AnchorByManual OrElse node.IsSpanStation OrElse node.Type <> ENUM_TYPE_STARTEND.Kieu2 Then Return -1
            If node.ID < firstSupport OrElse node.ID > lastSupport Then Return -1
            firstSupport = node.ID
            lastSupport = node.ID
        End If
        For supportIndex As Integer = firstSupport To lastSupport
            Dim region = List_Region_Support(supportIndex)
            If region Is Nothing OrElse region.Count < 4 Then Continue For
            Dim nearFaceX As Decimal = If(isStart, region.Max(Function(point) point.X), region.Min(Function(point) point.X))
            If direction * (nearFaceX - adjacent.X) < -0.001D Then Continue For
            Dim length As Decimal = direction * (tip.X - nearFaceX)
            Dim isTop As Boolean = bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP
            Dim required As Decimal = RCB_Render_Ex_Anchor_Get_Required_Length(bar, supportIndex, isTop)
            If Not length.KCS_Equals(required, 0.001D) Then Continue For
            If RCB_Render_Ex_Anchor_Can_Extend_Straight(supportIndex, Not isStart, tip.Y, length, cover) Then Return supportIndex
        Next
        Return -1
    End Function

    ''' <summary>Kiểm tra mọi khoảng của thân thép qua nhịp có nhấn trong miền bê tông đã trừ ABV; bỏ mũi M thể hiện, giữ nguyên hình khi đường thép không hợp lệ.</summary>
    Private Sub RCB_Render_Ex_Validate_Type1_Recess_Cover(bar As cSTR_Beam_Bar_Info, points As List(Of cSTR_Point), hasStartHook As Boolean, hasEndHook As Boolean)
        Dim cover As Decimal = RCB_Render_Ex_Anchor_Get_Layer_Cover(bar)
        RCB_Render_Ex_Validate_Type1_Recess_Support_Cover(bar, points, cover, hasStartHook, hasEndHook)
        Dim firstEdge As Integer = 1
        Dim lastEdge As Integer = points.Count - 1
        If hasStartHook Then
            firstEdge += 1
        End If
        If hasEndHook Then
            lastEdge -= 1
        End If
        For Each span In SYS_ConfigBeam.List_Beam
            If Not span.List_Profile.Any(Function(profile) profile.IsType1Recess) Then
                Continue For
            End If
            Dim regionProfile = List_Segment_Top.First(Function(segment) segment.region_id = span.id)
            Dim region = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Covered_Region(regionProfile, cover)
            Dim spanBoundary = List_Segment_Top.Where(Function(segment) segment.region_id = span.id).ToList()
            Dim minimumX As Decimal = spanBoundary.First().StartPoint.X + cover
            Dim maximumX As Decimal = spanBoundary.Last().EndPoint.X - cover
            For index As Integer = firstEdge To lastEdge
                Dim edge As New cSTR_Line(points(index - 1), points(index))
                Dim left As Decimal = Math.Max(minimumX, Math.Min(edge.X1, edge.X2))
                Dim right As Decimal = Math.Min(maximumX, Math.Max(edge.X1, edge.X2))
                If left > right Then
                    Continue For
                End If
                Dim first As cSTR_Point = edge.Get_P1
                Dim last As cSTR_Point = edge.Get_P2
                If edge.X1 <> edge.X2 Then
                    first = New cSTR_Point(left, edge.Get_Y_by_X(left))
                    last = New cSTR_Point(right, edge.Get_Y_by_X(right))
                End If
                If Not RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_Inside_Cover(first, region) OrElse RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_First_Exit(first, last, region) IsNot Nothing Then
                    Dim msg_error As New List(Of String)
                    msg_error.Clear()
                    msg_error.Add($"Thanh thép {bar.id}: đường thép tại vùng nhấn vượt lớp bảo vệ {cover} mm trên đoạn ({first.X:0.###}; {first.Y:0.###})–({last.X:0.###}; {last.Y:0.###}); không thay đổi bê tông hoặc rút ngắn neo.")
                    Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
                End If
            Next
        Next
    End Sub

    ''' <summary>
    ''' Xuất thân và móc thật bằng Rebar_Type1; xuất nét nhận diện M bằng Line với cùng ID mảnh và XData.
    ''' </summary>
    Sub RCB_Render_Ex_Add_Rebar(listpoint As List(Of cSTR_Point), info As cSTR_BAR_INFO, Optional barId As Integer = 0, Optional piecePart As Integer = 0, Optional hasDisplayStart As Boolean = False, Optional hasDisplayEnd As Boolean = False)
        If listpoint Is Nothing OrElse listpoint.Count < 2 OrElse info Is Nothing Then
            Return
        End If
        Dim objectId As Integer = barId
        If objectId <= 0 Then
            objectId = RCB_Render_Ex_Get_Next_Object_ID()
        End If
        Dim inden As New cSTR_DrawingObject_IndentifyData()
        inden.object_id = objectId
        inden.object_part_id = piecePart
        inden.object_type = ENUM_ElementType.Slab_Rebar_Top
        inden.order_id = objectId
        Dim xdata As String = Nothing
        If barId > 0 Then
            xdata = "RCB_BAR_" & barId
        End If
        Dim body As List(Of cSTR_Point) = listpoint
        If hasDisplayStart OrElse hasDisplayEnd Then
            body = listpoint.ToList()
            If hasDisplayEnd Then body.RemoveAt(body.Count - 1)
            If hasDisplayStart Then body.RemoveAt(0)
        End If
        Draw_Rebar(Data_Object, body, info, ENUM_DrawingObjectType.Rebar_Type1, ENUM_DrawingObjectLayer.STEEL, xdata, inden, True, objectId)
        If hasDisplayStart Then
            Draw_Rebar(Data_Object, New List(Of cSTR_Point) From {listpoint(0), listpoint(1)}, info, ENUM_DrawingObjectType.Line, ENUM_DrawingObjectLayer.STEEL, xdata, inden, True, objectId)
        End If
        If hasDisplayEnd Then
            Draw_Rebar(Data_Object, New List(Of cSTR_Point) From {listpoint(listpoint.Count - 2), listpoint.Last()}, info, ENUM_DrawingObjectType.Line, ENUM_DrawingObjectLayer.STEEL, xdata, inden, True, objectId)
        End If
    End Sub

    ''' <summary>Dựng neo dưới theo I, K, K3 rồi M lấy đầu chung từ I; dùng ID để thứ tự không phụ thuộc cách lưu danh sách model.</summary>
    Private Function RCB_Render_Ex_Order_M_After_Main(bars As List(Of cSTR_Beam_Bar_Info)) As List(Of cSTR_Beam_Bar_Rendered_Info)
        Dim locations = bars.ToDictionary(Function(bar) bar.id, Function(bar) bar.Loc_ID)
        Dim layerBars = List_Beam_Rebar_Rendered.Where(Function(bar) locations.ContainsKey(bar.bar_id))
        Dim priorities As New Dictionary(Of Integer, Integer)()
        For Each bar In bars
            Dim priority As Integer = CInt(bar.Loc_ID)
            If bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR Then
                priority = CInt(ENUM_Beam_Bar_Loc.K3_BAR) + 1
            End If
            priorities(bar.id) = priority
        Next
        Return layerBars.OrderBy(Function(bar) priorities(bar.bar_id)).ThenBy(Function(bar) bar.bar_id).ToList()
    End Function

    ''' <summary>Đồng bộ đầu neo M với hình I sau offset, kể cả móc dưới đã đổi làn. Chỉ áp dụng tại đầu gốc của thanh.</summary>
    Private Function RCB_Render_Ex_Align_M_Main_Ends(bar As cSTR_Beam_Bar_Info, points As List(Of cSTR_Point), hasStart As Boolean, hasEnd As Boolean, isFirstPiece As Boolean, isLastPiece As Boolean) As Boolean
        If bar.Loc_ID <> ENUM_Beam_Bar_Loc.M_BAR Then Return False
        Dim startChanged As Boolean = isFirstPiece AndAlso RCB_Render_Ex_Align_M_Main_Ends_Ex_Copy(bar, points, True, hasStart)
        Dim endChanged As Boolean = isLastPiece AndAlso RCB_Render_Ex_Align_M_Main_Ends_Ex_Copy(bar, points, False, hasEnd)
        Return startChanged OrElse endChanged
    End Function

    Private Function RCB_Render_Ex_Align_M_Main_Ends_Ex_Copy(bar As cSTR_Beam_Bar_Info, points As List(Of cSTR_Point), isStart As Boolean, hasSymbol As Boolean) As Boolean
        Dim main = RCB_Render_Ex_Get_M_Main_End(bar, isStart)
        If main Is Nothing Then Return False
        Dim mainPoints = RCB_Render_Ex_Get_M_Main_Render_Points(main.id, isStart)
        If mainPoints Is Nothing Then Return False

        Dim index As Integer = 0
        Dim mainIndex As Integer = 0
        Dim direction As Integer = 1
        If Not isStart Then
            index = points.Count - 1
            mainIndex = mainPoints.Count - 1
            direction = -1
        End If
        Dim oldIndex As Integer = index
        If hasSymbol AndAlso isStart Then oldIndex += 1
        If hasSymbol AndAlso Not isStart Then oldIndex -= 1
        Dim oldTip = points(oldIndex)
        Dim oldNext = points(oldIndex + direction)
        Dim mainTip = mainPoints(mainIndex)
        Dim mainNext = mainPoints(mainIndex + direction)
        Dim hasMainHook As Boolean = mainTip.X.KCS_Equals(mainNext.X, 0.001D) AndAlso Not mainTip.Y.KCS_Equals(mainNext.Y, 0.001D)
        Dim hasOldHook As Boolean = oldTip.X.KCS_Equals(oldNext.X, 0.001D) AndAlso Not oldTip.Y.KCS_Equals(oldNext.Y, 0.001D)
        If oldTip.X.KCS_Equals(mainTip.X, 0.001D) AndAlso oldTip.Y.KCS_Equals(mainTip.Y, 0.001D) AndAlso hasOldHook = hasMainHook Then
            If Not hasMainHook OrElse oldNext.Y.KCS_Equals(mainNext.Y, 0.001D) Then Return False
        End If
        Dim symbol As cSTR_Point = Nothing
        If hasSymbol Then
            symbol = points(index)
            points.RemoveAt(index)
            If Not isStart Then index -= 1
        End If
        If points.Count > 2 AndAlso hasOldHook Then
            points.RemoveAt(index)
            If Not isStart Then index -= 1
        End If

        If hasMainHook Then
            points(index) = New cSTR_Point(mainNext.X, mainNext.Y)
            If Not isStart Then index += 1
            points.Insert(index, New cSTR_Point(mainTip.X, mainTip.Y))
        Else
            points(index) = New cSTR_Point(mainTip.X, mainTip.Y)
        End If
        If symbol IsNot Nothing Then
            Dim tip = points(index)
            Dim symbolPoint As New cSTR_Point(tip.X + symbol.X - oldTip.X, tip.Y + symbol.Y - oldTip.Y)
            If Not isStart Then index += 1
            points.Insert(index, symbolPoint)
        End If
        Return True
    End Function

    ''' <summary>Áp dụng công thức nét nhận diện RCB_NET ở đầu thẳng; đầu có neo đứng hoặc dùng chung đầu I không vẽ thêm nét xiên.</summary>
    Private Sub RCB_Render_Ex_Apply_M_Display_Ends(bar As cSTR_Beam_Bar_Info, points As List(Of cSTR_Point), ByRef hasStart As Boolean, ByRef hasEnd As Boolean)
        Dim scale As Integer = SYS_Config_Settings.DrawScale
        Dim dx As Decimal = 0.8D * Get_TextHeight(scale)
        Dim dy As Decimal = 30D * scale / 25D
        If bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP Then dy = -dy
        If hasEnd Then hasEnd = RCB_Render_Ex_Apply_M_Display_Ends_Ex_Set(bar, points, False, -dx, dy)
        If hasStart Then hasStart = RCB_Render_Ex_Apply_M_Display_Ends_Ex_Set(bar, points, True, dx, dy)
    End Sub

    ''' <summary>Nhận đầu thẳng của mảnh M trên sinh ở chân bậc đứng Type2.</summary>
    Private Function RCB_Render_Ex_Apply_M_Display_Ends_Ex_Is_Type2_Low_Start(bar As cSTR_Beam_Bar_Info, piece As cSTR_Beam_Bar_Rendered_Segment, points As List(Of cSTR_Point)) As Boolean
        If bar.Loc_ID <> ENUM_Beam_Bar_Loc.M_BAR OrElse Not piece.StartCutFaceX.HasValue OrElse
            piece.StartCutSupportIndex.HasValue OrElse piece.HasManualPieceStart OrElse points.Count < 3 Then Return False
        If points(1).X <= points(0).X OrElse Not points(1).Y.KCS_Equals(points(0).Y, 0.001D) Then Return False
        For Each face In List_Segment_Top
            If face.Profile Is Nothing OrElse Not RCB_Render_Ex_IsVerticalSegment(face) OrElse face.StartPoint.Y <= face.EndPoint.Y OrElse
                Not face.EndPoint.X.KCS_Equals(piece.StartCutFaceX.Value, 0.001D) Then Continue For
            Dim beamType As ENUM_TYPE_NHANTHEP
            If RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Try_Get_Beam_Type(face, beamType) AndAlso beamType = ENUM_TYPE_NHANTHEP.Type2 Then Return True
        Next
        Return False
    End Function

    Private Function RCB_Render_Ex_Apply_M_Display_Ends_Ex_Set(bar As cSTR_Beam_Bar_Info, points As List(Of cSTR_Point), isStart As Boolean, dx As Decimal, dy As Decimal) As Boolean
        Dim index As Integer = 0
        Dim direction As Integer = 1
        If Not isStart Then
            index = points.Count - 1
            direction = -1
        End If
        Dim tip = points(index + direction)
        Dim adjacent = points(index + 2 * direction)
        Dim main = RCB_Render_Ex_Get_M_Main_End(bar, isStart)
        Dim sharesMainEnd As Boolean = False
        If main IsNot Nothing Then
            Dim mainPoints = RCB_Render_Ex_Get_M_Main_Render_Points(main.id, isStart)
            If mainPoints IsNot Nothing Then
                Dim mainTip = If(isStart, mainPoints.First(), mainPoints.Last())
                sharesMainEnd = tip.X.KCS_Equals(mainTip.X, 0.001D) AndAlso tip.Y.KCS_Equals(mainTip.Y, 0.001D)
            End If
        End If
        If tip.X.KCS_Equals(adjacent.X, 0.001D) OrElse sharesMainEnd Then
            points.RemoveAt(index)
            Return False
        End If
        points(index) = New cSTR_Point(tip.X + dx, tip.Y + dy)
        Return True
    End Function

    ''' <summary>Lấy đúng mảnh đầu/cuối của thanh I đã dựng, gồm cả trường hợp mảnh ở đầu đó bị ẩn.</summary>
    Private Function RCB_Render_Ex_Get_M_Main_Render_Points(mainId As Integer, isStart As Boolean) As List(Of cSTR_Point)
        Dim rendered = List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = mainId)
        If rendered Is Nothing OrElse rendered.Segment_List.Count = 0 Then Return Nothing
        Dim piece = If(isStart, rendered.Segment_List.First(), rendered.Segment_List.Last())
        Dim points = If(piece.FabricationPoints, piece.RenderPoints)
        If points Is Nothing OrElse points.Count < 2 Then Return Nothing
        Return points
    End Function

#End Region

#Region "03 - Tram thep, diem noi va abv"

    ''' <summary>
    ''' Cắt đa giác dầm tại hoành độ yêu cầu để trả cao độ biên dưới/trên qua tham số ByRef; trả False khi không có khoảng chiều cao hợp lệ.
    ''' </summary>
    Friend Function RCB_Render_Ex_Try_Get_Vertical_Limits(region As List(Of cSTR_Point), x As Decimal, ByRef yMin As Decimal, ByRef yMax As Decimal) As Boolean
        Dim intersections As New List(Of Decimal)
        For i = 0 To region.Count - 2
            Dim p1 = region(i)
            Dim p2 = region(i + 1)
            Dim minX = Math.Min(p1.X, p2.X)
            Dim maxX = Math.Max(p1.X, p2.X)
            If x < minX - 0.001 OrElse x > maxX + 0.001 Then
                Continue For
            End If

            If Math.Abs(p2.X - p1.X) < 0.001 Then
                If Math.Abs(x - p1.X) < 0.001 Then
                    intersections.Add(p1.Y)
                    intersections.Add(p2.Y)
                End If
            Else
                Dim ratio = (x - p1.X) / (p2.X - p1.X)
                If ratio >= 0 AndAlso ratio <= 1 Then
                    intersections.Add(p1.Y + ratio * (p2.Y - p1.Y))
                End If
            End If
        Next

        If intersections.Count < 2 Then
            Return False
        End If
        yMin = intersections.Min()
        yMax = intersections.Max()
        Return yMax > yMin
    End Function

    ''' <summary>
    ''' Lấy các vùng dầm giữa chỉ số gối đầu và cuối của thanh; trả danh sách rỗng khi thanh thiếu hoặc không phủ nhịp nào.
    ''' </summary>
    Friend Function RCB_Render_Ex_Get_Beam_Region_List(xBar As cSTR_Beam_Bar_Info, xList_Region_Beam As List(Of List(Of cSTR_Point))) As List(Of List(Of cSTR_Point))
        If xBar Is Nothing Then
            Return New List(Of List(Of cSTR_Point))
        End If
        Dim StartIndex As Integer = Math.Min(xBar.SNode.ID, xBar.ENode.ID)
        Dim Count As Integer = Math.Abs(xBar.ENode.ID - xBar.SNode.ID)
        If Count <= 0 Then
            Return New List(Of List(Of cSTR_Point))
        End If
        Return xList_Region_Beam.Skip(StartIndex).Take(Count).ToList()
    End Function

    ''' <summary>
    ''' Gắn metadata profile vào điểm thân có sẵn hoặc chèn theo thứ tự đường thanh; giữ nguyên thứ tự móc M và không thêm lại các đỉnh profile của đường station.
    ''' </summary>
    Private Function RCB_Render_Ex_Insert_Rebar_With_Profile(Point_List As List(Of cSTR_Point), Segment_List As List(Of cSTR_RCB_Segment), bar As cSTR_Beam_Bar_Info) As List(Of cSTR_Beam_Bar_Point)
        Dim result As New List(Of cSTR_Beam_Bar_Point)()
        If Point_List Is Nothing OrElse Point_List.Count < 2 Then
            Return result
        End If
        For Each point In Point_List
            Dim barPoint As New cSTR_Beam_Bar_Point()
            barPoint.Point = New cSTR_Point(point.X, point.Y)
            result.Add(barPoint)
        Next
        Dim bodyStartIndex As Integer = 0
        Dim bodyEndIndex As Integer = result.Count - 1
        If bar IsNot Nothing AndAlso bar.Loc_ID = ENUM_Beam_Bar_Loc.M_BAR AndAlso result.Count >= 4 Then
            bodyStartIndex = 1
            bodyEndIndex -= 1
        End If
        Dim bodyStart As cSTR_Point = result(bodyStartIndex).Point
        Dim bodyEnd As cSTR_Point = result(bodyEndIndex).Point
        If bodyEnd.X < bodyStart.X Then
            Throw New InvalidOperationException("Thứ tự hai đầu thân thép không hợp lệ khi chèn profile.")
        End If
        If Segment_List Is Nothing Then
            Return result
        End If
        For Each span As cSTR_RCB_BEAM In SYS_ConfigBeam.List_Beam
            If span.Type_Beam <> ENUM_TYPE_NHANTHEP.Roof Then Continue For
            Dim segments = Segment_List.Where(Function(segment) segment.region_id = span.id).ToList()
            If segments.Count <> 2 Then Continue For
            Dim peak As cSTR_Point = segments(0).EndPoint
            If peak.X > bodyStart.X + 0.001D AndAlso peak.X < bodyEnd.X - 0.001D Then
                RCB_Render_Ex_Insert_Ordered_Profile_Point(result, peak, bodyStartIndex, bodyEndIndex)
            End If
        Next
        For Each segment In Segment_List
            If segment Is Nothing OrElse segment.Profile Is Nothing Then
                Continue For
            End If
            If segment.StartPoint.X < bodyStart.X OrElse segment.EndPoint.X > bodyEnd.X Then
                Continue For
            End If
            Dim keepContinuous As Boolean = RCB_Render_Ex_Insert_Rebar_With_Profile_Ex_Ends_At_Roof(segment, bar)
            ' Thanh bắt đầu sau hoặc kết thúc trước một chuyển tiếp tại đúng đầu thân.
            If bodyStart.Check_Equals(segment.EndPoint, 0.001) OrElse bodyEnd.Check_Equals(segment.StartPoint, 0.001) Then
                Continue For
            End If
            Dim startIndex As Integer = RCB_Render_Ex_Insert_Ordered_Profile_Point(result, segment.StartPoint, bodyStartIndex, bodyEndIndex)
            If result(startIndex).Segment IsNot Nothing AndAlso Not Object.ReferenceEquals(result(startIndex).Segment, segment) Then
                startIndex += 1
                Dim segmentStartPoint As New cSTR_Beam_Bar_Point()
                segmentStartPoint.Point = New cSTR_Point(segment.StartPoint.X, segment.StartPoint.Y)
                result.Insert(startIndex, segmentStartPoint)
                bodyEndIndex += 1
            End If
            If Not keepContinuous Then result(startIndex).Segment = segment
            Dim endIndex As Integer = RCB_Render_Ex_Insert_Ordered_Profile_Point(result, segment.EndPoint, startIndex + 1, bodyEndIndex)
            If result(endIndex).Segment IsNot Nothing AndAlso Not Object.ReferenceEquals(result(endIndex).Segment, segment) Then
                Dim segmentEndPoint As New cSTR_Beam_Bar_Point()
                segmentEndPoint.Point = New cSTR_Point(segment.EndPoint.X, segment.EndPoint.Y)
                result.Insert(endIndex, segmentEndPoint)
                bodyEndIndex += 1
            End If
            If Not keepContinuous Then result(endIndex).Segment = segment
        Next
        Return result
    End Function

    ''' <summary>Giữ nguyên các điểm thân nhưng không tách profile Type4 chạm gối mái ở đầu tuyến khi thanh đã neo tự động vào đúng gối đó; neo gối hiện có sở hữu đầu thanh.</summary>
    Private Function RCB_Render_Ex_Insert_Rebar_With_Profile_Ex_Ends_At_Roof(segment As cSTR_RCB_Segment, bar As cSTR_Beam_Bar_Info) As Boolean
        If bar Is Nothing Then Return False
        Dim spanIndex As Integer = SYS_ConfigBeam.List_Beam.FindIndex(Function(span) span.id = segment.region_id)
        If spanIndex < 0 OrElse SYS_ConfigBeam.List_Beam(spanIndex).Type_Beam <> ENUM_TYPE_NHANTHEP.Type4 Then Return False
        If SYS_ConfigBeam.List_Beam(spanIndex).HasRetainedProfiles Then Return False
        Dim spanStart As Decimal = clsFunc_RCB.Get_Span_Start_X(SYS_ConfigBeam, spanIndex)
        If spanIndex = 0 AndAlso SYS_ConfigBeam.List_Support(0).type = ENUM_BeamSupportType.COLUMN_TOP Then
            Dim leftFace As Decimal = spanStart + clsRCB_SectionLayout.GetLeftClearDistance(SYS_ConfigBeam, spanIndex)
            If Math.Abs(segment.StartPoint.X - leftFace) <= 0.001D AndAlso Not bar.SNode.AnchorByManual Then
                If RCB_Render_Ex_Anchor_Node_Is_At_Support(bar.SNode, 0) Then Return True
            End If
        End If
        Dim lastSupport As Integer = SYS_ConfigBeam.List_Support.Count - 1
        If spanIndex = SYS_ConfigBeam.List_Beam.Count - 1 AndAlso SYS_ConfigBeam.List_Support(lastSupport).type = ENUM_BeamSupportType.COLUMN_TOP Then
            Dim rightFace As Decimal = spanStart + clsRCB_SectionLayout.GetRightClearDistance(SYS_ConfigBeam, spanIndex)
            If Math.Abs(segment.EndPoint.X - rightFace) <= 0.001D AndAlso Not bar.ENode.AnchorByManual Then
                If RCB_Render_Ex_Anchor_Node_Is_At_Support(bar.ENode, lastSupport) Then Return True
            End If
        End If
        Return False
    End Function

    ''' <summary>
    ''' Tái dùng điểm profile có sẵn trong thứ tự đường thanh hoặc chèn vào cạnh đi tiến theo X; giữ nguyên móc đầu/cuối và báo lỗi khi không tìm được vị trí hợp lệ.
    ''' </summary>
    Private Function RCB_Render_Ex_Insert_Ordered_Profile_Point(points As List(Of cSTR_Beam_Bar_Point), point As cSTR_Point, firstIndex As Integer, ByRef lastIndex As Integer) As Integer
        For index As Integer = firstIndex To lastIndex
            If points(index).Point.Check_Equals(point, 0.001) Then
                Return index
            End If
        Next
        For index As Integer = Math.Max(0, firstIndex - 1) To lastIndex - 1
            Dim first = points(index).Point
            Dim last = points(index + 1).Point
            If last.X < first.X Then
                Continue For
            End If
            If point.X >= first.X AndAlso point.X <= last.X Then
                Dim insertionIndex As Integer = index + 1
                Dim insertedPoint As New cSTR_Beam_Bar_Point()
                insertedPoint.Point = New cSTR_Point(point.X, point.Y)
                points.Insert(insertionIndex, insertedPoint)
                lastIndex += 1
                Return insertionIndex
            End If
        Next
        If firstIndex = lastIndex + 1 AndAlso points(lastIndex).Point.X.KCS_Equals(point.X, 0.001) Then
            Dim appendedPoint As New cSTR_Beam_Bar_Point()
            appendedPoint.Point = New cSTR_Point(point.X, point.Y)
            points.Insert(firstIndex, appendedPoint)
            lastIndex += 1
            Return firstIndex
        End If
        Throw New InvalidOperationException("Không tìm được vị trí chèn điểm profile trong thân thép.")
    End Function

    ''' <summary>
    ''' Trả hoành độ mép trái, mép phải hoặc tâm của vùng gối theo lựa chọn giao điểm; trả 0 khi vùng không đủ điểm hoặc lựa chọn không được xử lý.
    ''' </summary>
    Function RCB_Render_Ex_Return_X_by_Point(xPoint_ID As Integer, xList_Region As List(Of cSTR_Point), xGiaoDiem As ENUM_GIAODIEM) As Decimal
        Dim listX As New List(Of Decimal)
        Dim xPoint As Decimal = SYS_ConfigBeam.Return_Position_by_Point(xPoint_ID)
        If xList_Region Is Nothing OrElse xList_Region.Count < 2 Then
            Return 0
        End If

        Dim xList_PointX As List(Of Decimal) = xList_Region.Select(Function(x) x.X).ToList()

        Dim xMax = xList_PointX.OrderByDescending(Function(x) x).FirstOrDefault()
        Dim xMin = xList_PointX.OrderBy(Function(x) x).FirstOrDefault()

        Select Case xGiaoDiem
            Case ENUM_GIAODIEM.GIAODIEM_Left
                Return xMin
            Case ENUM_GIAODIEM.GIAODIEM_Right
                Return xMax
            Case ENUM_GIAODIEM.GIAODIEM_Center
                Return New cSTR_Line(New cSTR_Point(xMin, 0), New cSTR_Point(xMax, 0)).Get_MidPoint.X
        End Select
        Return 0
    End Function

    ''' <summary>
    ''' Chụp riêng hai cặp mũi móc và điểm thân ngay sau khi dựng móc M tự động, để nhận diện đúng nguồn gốc móc sau khi chèn profile và chia mảnh.
    ''' </summary>
    Private Function RCB_Render_Ex_Capture_Automatic_M_Hooks(points As List(Of cSTR_Point)) As List(Of cSTR_Point)
        Dim result As New List(Of cSTR_Point)()
        result.Add(New cSTR_Point(points(0).X, points(0).Y))
        result.Add(New cSTR_Point(points(1).X, points(1).Y))
        result.Add(New cSTR_Point(points(points.Count - 2).X, points(points.Count - 2).Y))
        result.Add(New cSTR_Point(points.Last().X, points.Last().Y))
        Return result
    End Function

    ''' <summary>
    ''' So cặp điểm tại đầu hoặc cuối mảnh với bản chụp móc M tự động; không suy đoán móc từ kích thước hay độ xiên của cạnh.
    ''' </summary>
    Friend Function RCB_Render_Ex_Matches_Automatic_M_Hook(points As List(Of cSTR_Point), originalHooks As List(Of cSTR_Point), isStart As Boolean) As Boolean
        If points Is Nothing OrElse points.Count < 2 OrElse originalHooks Is Nothing OrElse originalHooks.Count <> 4 Then
            Return False
        End If
        If isStart Then
            Return points(0).Check_Equals(originalHooks(0), 0.001) AndAlso points(1).Check_Equals(originalHooks(1), 0.001)
        End If
        Return points(points.Count - 2).Check_Equals(originalHooks(2), 0.001) AndAlso points.Last().Check_Equals(originalHooks(3), 0.001)
    End Function

    ''' <summary>
    ''' Offset phần thân của mảnh thép rồi dựng lại đúng vectơ mũi móc M đã xác minh; giữ các chân neo thủ công trong thân và báo lỗi khi offset làm đảo hoặc mất cạnh.
    ''' </summary>
    Friend Function RCB_Render_Ex_Offset_Rebar_Piece(points As List(Of cSTR_Point), offset As Decimal, isLeft As Boolean, barId As Integer, originalHooks As List(Of cSTR_Point), hasAutomaticStart As Boolean, hasAutomaticEnd As Boolean, Optional keepEndpointX As Boolean = False) As List(Of cSTR_Point)
        RCB_Render_Ex_Validate_Automatic_M_Joints(points, hasAutomaticStart, hasAutomaticEnd, barId)
        Dim bodyPoints As List(Of cSTR_Point) = points.Select(Function(point) New cSTR_Point(point.X, point.Y)).ToList()
        If hasAutomaticEnd Then
            bodyPoints.RemoveAt(bodyPoints.Count - 1)
        End If
        If hasAutomaticStart Then
            bodyPoints.RemoveAt(0)
        End If
        If bodyPoints.Count < 2 Then
            Throw New InvalidOperationException($"Thanh thép {barId} không còn đủ hai điểm thân sau khi tách móc M tự động.")
        End If

        Dim result As List(Of cSTR_Point) = RCB_Render_Ex_Offset_Polyline(bodyPoints, offset, isLeft)
        If keepEndpointX Then
            RCB_Render_Ex_Offset_Rebar_Piece_Ex_Keep_Endpoint_X(result, 0, 1, bodyPoints.First().X)
            RCB_Render_Ex_Offset_Rebar_Piece_Ex_Keep_Endpoint_X(result, result.Count - 1, result.Count - 2, bodyPoints.Last().X)
        End If
        RCB_Render_Ex_Validate_Offset_Directions(bodyPoints, result, barId)
        If hasAutomaticStart Then
            Dim firstBody As cSTR_Point = result.First()
            Dim tipX As Decimal = firstBody.X + originalHooks(0).X - originalHooks(1).X
            Dim tipY As Decimal = firstBody.Y + originalHooks(0).Y - originalHooks(1).Y
            result.Insert(0, New cSTR_Point(tipX, tipY))
        End If
        If hasAutomaticEnd Then
            Dim lastBody As cSTR_Point = result.Last()
            Dim tipX As Decimal = lastBody.X + originalHooks(3).X - originalHooks(2).X
            Dim tipY As Decimal = lastBody.Y + originalHooks(3).Y - originalHooks(2).Y
            result.Add(New cSTR_Point(tipX, tipY))
        End If
        RCB_Render_Ex_Validate_Automatic_M_Joints(result, hasAutomaticStart, hasAutomaticEnd, barId)
        Return result
    End Function

    ''' <summary>Giao cạnh thân đã offset với đường đứng tại mốc đầu thanh đã chọn.</summary>
    Private Sub RCB_Render_Ex_Offset_Rebar_Piece_Ex_Keep_Endpoint_X(points As List(Of cSTR_Point), index As Integer, adjacentIndex As Integer, x As Decimal)
        Dim tip = points(index)
        Dim adjacent = points(adjacentIndex)
        Dim dx As Decimal = adjacent.X - tip.X
        If dx.KCS_Equals(0D, 0.001D) Then Return
        Dim y As Decimal = tip.Y + (x - tip.X) * (adjacent.Y - tip.Y) / dx
        points(index) = New cSTR_Point(x, y)
    End Sub

    ''' <summary>
    ''' Đối chiếu từng cạnh thân với cạnh offset hoặc điểm nối neo sau offset; báo mã thanh khi số điểm sai hoặc tích vô hướng không dương, tránh vẽ cạnh đảo chiều hay co về không.
    ''' </summary>
    Friend Sub RCB_Render_Ex_Validate_Offset_Directions(source As List(Of cSTR_Point), rendered As List(Of cSTR_Point), barId As Integer)
        Dim sourceEdges As New List(Of cSTR_Line)()
        For index As Integer = 0 To source.Count - 2
            Dim dx As Decimal = source(index + 1).X - source(index).X
            Dim dy As Decimal = source(index + 1).Y - source(index).Y
            If dx = 0 AndAlso dy = 0 Then
                Continue For
            End If
            sourceEdges.Add(New cSTR_Line(source(index), source(index + 1)))
        Next
        If sourceEdges.Count = 0 OrElse rendered Is Nothing OrElse rendered.Count <> sourceEdges.Count + 1 Then
            Throw New InvalidOperationException($"Thanh thép {barId} có số điểm offset không khớp với số cạnh thân.")
        End If
        For index As Integer = 0 To sourceEdges.Count - 1
            Dim sourceDx As Decimal = sourceEdges(index).X2 - sourceEdges(index).X1
            Dim sourceDy As Decimal = sourceEdges(index).Y2 - sourceEdges(index).Y1
            Dim renderedDx As Decimal = rendered(index + 1).X - rendered(index).X
            Dim renderedDy As Decimal = rendered(index + 1).Y - rendered(index).Y
            Dim directionDot As Decimal = sourceDx * renderedDx + sourceDy * renderedDy
            If directionDot <= 0 Then
                Throw New InvalidOperationException($"Thanh thép {barId} có cạnh thân số {index + 1} bị đảo chiều hoặc co về không sau offset.")
            End If
        Next
    End Sub

    ''' <summary>
    ''' Kiểm tra riêng khớp nối của các móc M tự động đã xác minh, trước hoặc sau offset và xử lý chiều dài; không áp dụng cho móc neo profile hay chân neo thủ công.
    ''' </summary>
    Friend Sub RCB_Render_Ex_Validate_Automatic_M_Joints(points As List(Of cSTR_Point), hasAutomaticStart As Boolean, hasAutomaticEnd As Boolean, barId As Integer)
        If Not hasAutomaticStart AndAlso Not hasAutomaticEnd Then
            Return
        End If
        If points Is Nothing OrElse points.Count < 3 Then
            Throw New InvalidOperationException($"Thanh thép {barId} thiếu điểm tại khớp móc M tự động.")
        End If
        If hasAutomaticStart Then
            RCB_Render_Ex_Validate_Automatic_M_Joint(points(0), points(1), points(2), barId, "đầu")
        End If
        If hasAutomaticEnd Then
            Dim lastIndex As Integer = points.Count - 1
            RCB_Render_Ex_Validate_Automatic_M_Joint(points(lastIndex - 2), points(lastIndex - 1), points(lastIndex), barId, "cuối")
        End If
    End Sub

    ''' <summary>
    ''' Báo lỗi khi hai cạnh tại một khớp móc M tự động gần thẳng hàng nhưng đi ngược nhau; dung sai tích chéo được chuẩn hóa theo tích chiều dài hai cạnh.
    ''' </summary>
    Private Sub RCB_Render_Ex_Validate_Automatic_M_Joint(first As cSTR_Point, joint As cSTR_Point, last As cSTR_Point, barId As Integer, endpointName As String)
        Dim firstDx As Decimal = joint.X - first.X
        Dim firstDy As Decimal = joint.Y - first.Y
        Dim lastDx As Decimal = last.X - joint.X
        Dim lastDy As Decimal = last.Y - joint.Y
        Dim directionDot As Decimal = firstDx * lastDx + firstDy * lastDy
        Dim directionCross As Decimal = firstDx * lastDy - firstDy * lastDx
        Dim lengthProduct As Decimal = CDec(Math.Sqrt(CDbl((firstDx * firstDx + firstDy * firstDy) * (lastDx * lastDx + lastDy * lastDy))))
        If directionDot < 0 AndAlso Math.Abs(directionCross) <= 0.000001 * lengthProduct Then
            Throw New InvalidOperationException($"Thanh thép {barId} có móc M tự động tại {endpointName} chồng ngược lên cạnh thân.")
        End If
    End Sub

    ''' <summary>
    ''' Offset từng đoạn đường thép theo pháp tuyến rồi nối tại giao điểm các đoạn kề; bỏ đoạn dài bằng 0 và giữ đầu vào khi không tạo được đường offset.
    ''' </summary>
    Friend Function RCB_Render_Ex_Offset_Polyline(Point_List As List(Of cSTR_Point), Offset As Decimal, Optional IsLeft As Boolean = True) As List(Of cSTR_Point)
        If Point_List Is Nothing OrElse Point_List.Count < 2 Then
            Return Point_List
        End If
        Dim OffsetLines As New List(Of cSTR_Line)
        For i = 0 To Point_List.Count - 2
            Dim P1 = Point_List(i)
            Dim P2 = Point_List(i + 1)
            Dim Dx = P2.X - P1.X
            Dim Dy = P2.Y - P1.Y
            Dim Length = CDec(Math.Sqrt(CDbl(Dx * Dx + Dy * Dy)))
            If Length = 0 Then
                Continue For
            End If

            Dim Sign As Decimal = If(IsLeft, 1, -1)
            Dim Nx = -Dy / Length * Sign
            Dim Ny = Dx / Length * Sign
            Dim OP1 As New cSTR_Point(P1.X + Nx * Offset, P1.Y + Ny * Offset)
            Dim OP2 As New cSTR_Point(P2.X + Nx * Offset, P2.Y + Ny * Offset)
            OffsetLines.Add(New cSTR_Line(OP1, OP2))
        Next
        If OffsetLines.Count = 0 Then
            Return Point_List
        End If
        Dim Result As New List(Of cSTR_Point)
        Result.Add(OffsetLines.First.Get_P1)
        For i = 0 To OffsetLines.Count - 2
            Dim P = Return_Giao_Diem_Hai_Doan_Thang(OffsetLines(i), OffsetLines(i + 1))
            If P Is Nothing Then
                Result.Add(OffsetLines(i).Get_P2)
            Else
                Result.Add(P)
            End If
        Next
        Result.Add(OffsetLines.Last.Get_P2)
        Return Result
    End Function

    ''' <summary>
    ''' Tìm vùng chứa hoặc có cạnh đi qua hoành độ khảo sát và trả bề rộng theo X; trả 0 khi không tìm được vùng phù hợp.
    ''' </summary>
    Function RCB_Render_Ex_Return_ChieuDaiNhip(X As Decimal, xList_Region As List(Of List(Of cSTR_Point))) As Decimal
        If xList_Region Is Nothing OrElse xList_Region.Count = 0 Then
            Return 0
        End If
        Dim Y_temp As Decimal = xList_Region.SelectMany(Function(region) region.Select(Function(p) p.Y)).Min()
        Dim testPoint As New cSTR_Point(X, Y_temp)
        For Each region As List(Of cSTR_Point) In xList_Region
            If region Is Nothing OrElse region.Count < 3 Then
                Continue For
            End If
            Dim isInside As Boolean = Check_Point_in_Region(testPoint, region)
            Dim isOnEdge As Boolean = False
            For i As Integer = 0 To region.Count - 1
                Dim p1 = region(i)
                Dim p2 = region((i + 1) Mod region.Count)

                If Check_Point_In_Line(testPoint, p1, p2, True) Then
                    isOnEdge = True
                    Exit For
                End If
            Next

            If isInside OrElse isOnEdge Then
                Dim xList_PointX As List(Of Decimal) = region.Select(Function(p) p.X).ToList()
                Dim xLarge As Decimal = xList_PointX.Max()
                Dim xSmall As Decimal = xList_PointX.Min()
                Return Math.Abs(xLarge - xSmall)
            End If
        Next

        Return 0
    End Function

    ''' <summary>
    ''' Nội suy cao độ trên đoạn biên tại hoành độ yêu cầu; đoạn đứng trả cao độ điểm đầu để tránh chia cho 0.
    ''' </summary>
    Private Function RCB_Render_Ex_Interpolate_Segment_Y(segment As cSTR_RCB_Segment, x As Decimal) As Decimal
        Dim width = segment.EndPoint.X - segment.StartPoint.X
        If width = 0 Then
            Return segment.StartPoint.Y
        End If
        Dim ratio = (x - segment.StartPoint.X) / width
        Return segment.StartPoint.Y + ratio * (segment.EndPoint.Y - segment.StartPoint.Y)
    End Function

    ''' <summary>
    ''' Bổ sung hoặc chuẩn hóa móc xiên 45 độ ở hai đầu thanh lớp M theo quy ước RCB cũ. Phần thân vẫn giữ đường chạy ngang qua gối khi không gặp vật cản; neo đứng chỉ do bộ dựng đầu thanh quyết định.
    ''' </summary>
    Private Sub RCB_Render_Ex_Apply_Layer_One_Reinforcement_Hooks(bar As cSTR_Beam_Bar_Info, points As List(Of cSTR_Point), isTop As Boolean)
        If bar Is Nothing Then
            Return
        End If
        If bar.Loc_ID <> ENUM_Beam_Bar_Loc.M_BAR Then
            Return
        End If
        If points Is Nothing OrElse points.Count < 2 Then
            Return
        End If

        Dim verticalDirection As Decimal = 1
        If isTop Then
            verticalDirection = -1
        End If

        RCB_Render_Ex_Apply_Layer_One_Start_Hook(points, verticalDirection)
        RCB_Render_Ex_Apply_Layer_One_End_Hook(points, verticalDirection)
    End Sub

    ''' <summary>
    ''' Thay móc xiên có sẵn hoặc chèn móc 45 độ tại đầu thép M. Khi đã có neo đứng ở đầu dầm, móc được nối từ chân neo quay vào trong và hướng trở lại lớp thép.
    ''' </summary>
    Private Sub RCB_Render_Ex_Apply_Layer_One_Start_Hook(points As List(Of cSTR_Point), verticalDirection As Decimal)
        Dim bodyPoint As cSTR_Point = points(0)
        If RCB_Render_Ex_Is_Diagonal_Hook(points(0), points(1), True, verticalDirection) Then
            bodyPoint = points(1)
            points(0) = RCB_Render_Ex_Create_Layer_One_Hook_Point(bodyPoint, 1, verticalDirection)
            Return
        End If

        If points(0).X.KCS_Equals(points(1).X, 0.001) Then
            Dim anchoredTip As cSTR_Point = points(0)
            Dim inwardHook As cSTR_Point = RCB_Render_Ex_Create_Layer_One_Hook_Point(anchoredTip, 1, -verticalDirection)
            points.Insert(0, inwardHook)
            Return
        End If
        Dim hookPoint = RCB_Render_Ex_Create_Layer_One_Hook_Point(bodyPoint, 1, verticalDirection)
        points.Insert(0, hookPoint)
    End Sub

    ''' <summary>
    ''' Thay móc xiên có sẵn hoặc thêm móc 45 độ tại cuối thép M. Khi đã có neo đứng ở cuối dầm, móc được nối từ chân neo quay vào trong và hướng trở lại lớp thép.
    ''' </summary>
    Private Sub RCB_Render_Ex_Apply_Layer_One_End_Hook(points As List(Of cSTR_Point), verticalDirection As Decimal)
        Dim lastIndex As Integer = points.Count - 1
        Dim bodyPoint As cSTR_Point = points(lastIndex)
        If RCB_Render_Ex_Is_Diagonal_Hook(points(lastIndex - 1), points(lastIndex), False, verticalDirection) Then
            bodyPoint = points(lastIndex - 1)
            points(lastIndex) = RCB_Render_Ex_Create_Layer_One_Hook_Point(bodyPoint, -1, verticalDirection)
            Return
        End If

        If points(lastIndex - 1).X.KCS_Equals(points(lastIndex).X, 0.001) Then
            Dim anchoredTip As cSTR_Point = points(lastIndex)
            Dim inwardHook As cSTR_Point = RCB_Render_Ex_Create_Layer_One_Hook_Point(anchoredTip, -1, -verticalDirection)
            points.Add(inwardHook)
            Return
        End If
        Dim hookPoint = RCB_Render_Ex_Create_Layer_One_Hook_Point(bodyPoint, -1, verticalDirection)
        points.Add(hookPoint)
    End Sub

    ''' <summary>
    ''' Tạo điểm nhận diện tạm cho các bước tách mảnh và offset. Hình nét cuối được đặt theo tỷ lệ ở bước xuất.
    ''' </summary>
    Private Function RCB_Render_Ex_Create_Layer_One_Hook_Point(bodyPoint As cSTR_Point, horizontalDirection As Decimal, verticalDirection As Decimal) As cSTR_Point
        Dim hookOffset As Decimal = RCB_Render_Ex_Get_Layer_One_Hook_Component()
        Dim hookX As Decimal = bodyPoint.X + horizontalDirection * hookOffset
        Dim hookY As Decimal = bodyPoint.Y + verticalDirection * hookOffset
        Return New cSTR_Point(hookX, hookY)
    End Function

    ''' <summary>
    ''' Quy đổi chiều dài thực của móc M 45 độ thành hình chiếu bằng nhau trên hai trục để bảo đảm tổng chiều dài đoạn xiên đúng 50 mm.
    ''' </summary>
    Private Function RCB_Render_Ex_Get_Layer_One_Hook_Component() As Decimal
        Return CDec(Math.Abs(CDbl(SYS_L_Cheo)) / Math.Sqrt(2.0))
    End Function

    ''' <summary>
    ''' Đưa cạnh nhận diện tạm về kích thước chuẩn mà bộ kiểm tra sau offset và cắt chẵn nhận biết.
    ''' </summary>
    Friend Sub RCB_Render_Ex_Normalize_Automatic_M_Hook_Length(points As List(Of cSTR_Point), hasAutomaticStart As Boolean, hasAutomaticEnd As Boolean)
        If points Is Nothing OrElse points.Count < 2 Then
            Return
        End If
        Dim component As Decimal = RCB_Render_Ex_Get_Layer_One_Hook_Component()
        If component <= 0 Then
            Return
        End If
        If hasAutomaticStart Then
            RCB_Render_Ex_Normalize_Automatic_M_Hook(points, 0, 1, component)
        End If
        If hasAutomaticEnd Then
            RCB_Render_Ex_Normalize_Automatic_M_Hook(points, points.Count - 1, points.Count - 2, component)
        End If
    End Sub

    ''' <summary>
    ''' Đặt lại một đầu móc quanh điểm thân theo dấu hướng hiện có, dùng hai hình chiếu bằng nhau để giữ đúng góc 45 độ và chiều dài yêu cầu.
    ''' </summary>
    Private Sub RCB_Render_Ex_Normalize_Automatic_M_Hook(points As List(Of cSTR_Point), hookIndex As Integer, bodyIndex As Integer, component As Decimal)
        Dim hookPoint As cSTR_Point = points(hookIndex)
        Dim bodyPoint As cSTR_Point = points(bodyIndex)
        Dim horizontalDirection As Decimal = Math.Sign(hookPoint.X - bodyPoint.X)
        Dim verticalDirection As Decimal = Math.Sign(hookPoint.Y - bodyPoint.Y)
        If horizontalDirection = 0 OrElse verticalDirection = 0 Then
            Return
        End If
        points(hookIndex) = New cSTR_Point(bodyPoint.X + horizontalDirection * component, bodyPoint.Y + verticalDirection * component)
    End Sub

    ''' <summary>
    ''' Nhận diện móc M 45 độ theo kích thước chuẩn hiện tại hoặc cặp hình chiếu 50×50 legacy để chuẩn hóa về chiều dài thực 50 mm.
    ''' </summary>
    Private Function RCB_Render_Ex_Is_Diagonal_Hook(firstPoint As cSTR_Point, secondPoint As cSTR_Point, isStart As Boolean, verticalDirection As Decimal) As Boolean
        Dim bodyPoint As cSTR_Point = If(isStart, secondPoint, firstPoint)
        Dim hookPoint As cSTR_Point = If(isStart, firstPoint, secondPoint)
        Dim hookComponent As Decimal = RCB_Render_Ex_Get_Layer_One_Hook_Component()
        Dim legacyHorizontal As Decimal = Math.Abs(SYS_L_Cheo)
        Dim legacyVertical As Decimal = Math.Abs(SYS_H_Cheo)
        If hookComponent <= 0 Then
            Return False
        End If
        Dim expectedDirection As Decimal = If(isStart, 1, -1)
        Dim deltaX As Decimal = hookPoint.X - bodyPoint.X
        Dim deltaY As Decimal = hookPoint.Y - bodyPoint.Y
        Dim matchesCurrent As Boolean = deltaX.KCS_Equals(expectedDirection * hookComponent, 0.001) AndAlso deltaY.KCS_Equals(verticalDirection * hookComponent, 0.001)
        Dim matchesLegacy As Boolean = deltaX.KCS_Equals(expectedDirection * legacyHorizontal, 0.001) AndAlso deltaY.KCS_Equals(verticalDirection * legacyVertical, 0.001)
        Return matchesCurrent OrElse matchesLegacy
    End Function

    ''' <summary>
    ''' Đổi nút theo trạm hoặc gối sang điểm biên dầm trên/dưới, giới hạn hoành độ trạm trong phạm vi vùng bê tông thực của nhịp.
    ''' </summary>
    Friend Function RCB_Render_Ex_Resolve_Station_Point(node As cSTR_Beam_Bar_Node, isStart As Boolean, isTop As Boolean) As cSTR_Point
        Dim spanIndex = RCB_Render_Ex_Get_Node_SpanIndex(node, isStart)
        Dim region = List_Region_Beam(spanIndex)
        Dim leftX = region.Min(Function(point) point.X)
        Dim rightX = region.Max(Function(point) point.X)
        Dim x As Decimal
        If node.IsSpanStation Then
            x = clsFunc_RCB.Get_Span_Start_X(SYS_ConfigBeam, node.SpanIndex) + node.Distance
            x = Math.Max(leftX, Math.Min(rightX, x))
        ElseIf isStart Then
            x = leftX
        Else
            x = rightX
        End If
        Return RCB_Render_Ex_Resolve_Beam_Point(spanIndex, x, isTop)
    End Function

    ''' <summary>
    ''' Trả điểm biên trên hoặc dưới dầm tại X từ giao tuyến đứng với vùng nhịp; ném lỗi nếu không xác định được biên tại vị trí yêu cầu.
    ''' </summary>
    Private Function RCB_Render_Ex_Resolve_Beam_Point(spanIndex As Integer, x As Decimal, isTop As Boolean) As cSTR_Point
        Dim yMin As Decimal
        Dim yMax As Decimal
        If Not RCB_Render_Ex_Try_Get_Vertical_Limits(List_Region_Beam(spanIndex), x, yMin, yMax) Then
            Throw New InvalidOperationException($"Không tìm được biên dầm tại vị trí {x} của nhịp {spanIndex + 1}.")
        End If
        If isTop Then
            Return New cSTR_Point(x, yMax)
        End If
        Return New cSTR_Point(x, yMin)
    End Function

    ''' <summary>
    ''' Trả nhịp chứa đầu thân. Gối lệch tim có thể đặt mép cuối nhịp trái sang phía nhịp phải trong hệ trạm.
    ''' </summary>
    Private Function RCB_Render_Ex_Get_Node_SpanIndex(node As cSTR_Beam_Bar_Node, isStart As Boolean) As Integer
        If node.IsSpanStation Then
            If Not isStart AndAlso node.StationOrigin = ENUM_RCB_StationOrigin.Manual AndAlso node.SpanIndex > 0 AndAlso node.Distance > 0.001D Then
                Dim stationX As Decimal = clsFunc_RCB.Get_Span_Start_X(SYS_ConfigBeam, node.SpanIndex) + node.Distance
                Dim previousRegion = List_Region_Beam(node.SpanIndex - 1)
                Dim previousEndX As Decimal = previousRegion.Max(Function(point) point.X)
                If stationX.KCS_Equals(previousEndX, 0.001D) Then Return node.SpanIndex - 1
            End If
            Return node.SpanIndex
        End If
        If isStart Then
            Return node.ID
        End If
        Return node.ID - 1
    End Function

    ''' <summary>
    ''' Chỉ thêm bản sao điểm biên có X nằm hẳn giữa hai điểm nối của thanh; bỏ điểm ngoài phạm vi hoặc đúng tại đầu nối.
    ''' </summary>
    Private Sub RCB_Render_Ex_Append_Interior_RebarPoint(points As List(Of cSTR_Point), point As cSTR_Point, startX As Decimal, endX As Decimal)
        If point.X <= startX OrElse point.X >= endX Then
            Return
        End If
        RCB_Render_Ex_Append_RebarPoint(points, New cSTR_Point(point.X, point.Y))
    End Sub

    ''' <summary>
    ''' Thêm điểm vào đường thép nếu không trùng điểm cuối hiện có trong dung sai 0,001 để tránh đoạn liên tiếp dài bằng 0.
    ''' </summary>
    Friend Sub RCB_Render_Ex_Append_RebarPoint(points As List(Of cSTR_Point), point As cSTR_Point)
        If points.Count > 0 Then
            Dim previousPoint = points.Last()
            If previousPoint.Check_Equals(point, 0.001) Then
                Return
            End If
        End If
        points.Add(point)
    End Sub

#End Region

#Region "04 - Neo tai breakpoint"

    ''' <summary>
    ''' Dựng neo tại breakpoint trên bản sao sau offset, giữ neo đã căn hàng và đầu thủ công; mặt gối đổ bê tông giao cho bộ neo riêng. Thử bù tại đầu không bị khóa, kể cả đầu đối diện của neo chưa lập nhóm, và chỉ ghi tuyến hợp lệ.
    ''' </summary>
    Public Function RCB_Render_Ex_Apply_Profile_Anchorage(bar As cSTR_Beam_Bar_Info, sourceSegment As cSTR_Beam_Bar_Rendered_Segment, points As List(Of cSTR_Point), isTop As Boolean, ByRef hasDisplayStartHook As Boolean, ByRef hasDisplayEndHook As Boolean, Optional isFirstPiece As Boolean = False, Optional isLastPiece As Boolean = False, Optional roundingCandidates As List(Of Func(Of Decimal, List(Of cSTR_Point))) = Nothing) As Boolean
        If bar Is Nothing OrElse sourceSegment Is Nothing OrElse points Is Nothing OrElse points.Count < 2 Then
            Return False
        End If
        Dim sourcePoints As List(Of cSTR_Point) = sourceSegment.Point_List
        If sourcePoints Is Nothing OrElse sourcePoints.Count < 2 Then
            Return False
        End If

        Dim firstBodyIndex As Integer = 0
        Dim lastBodyIndex As Integer = sourcePoints.Count - 1
        If hasDisplayStartHook Then
            firstBodyIndex += 1
        End If
        If hasDisplayEndHook Then
            lastBodyIndex -= 1
        End If
        Dim profiles As List(Of cSTR_RCB_Segment) = List_Segment_Bottom
        If isTop Then
            profiles = List_Segment_Top
        End If
        Dim firstProfile As cSTR_RCB_Segment = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_Profile(profiles, sourcePoints(firstBodyIndex), isTop)
        Dim lastProfile As cSTR_RCB_Segment = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_Profile(profiles, sourcePoints(lastBodyIndex), isTop)
        If sourceSegment.ConcreteStartSupportIndex >= 0 OrElse sourceSegment.HasManualPieceStart Then
            firstProfile = Nothing
        End If
        If sourceSegment.ConcreteEndSupportIndex >= 0 OrElse sourceSegment.HasManualPieceEnd Then
            lastProfile = Nothing
        End If
        If isFirstPiece AndAlso bar.SNode.AnchorByManual Then
            firstProfile = Nothing
        End If
        If isLastPiece AndAlso bar.ENode.AnchorByManual Then
            lastProfile = Nothing
        End If
        If firstProfile Is Nothing AndAlso lastProfile Is Nothing Then
            Return False
        End If

        Dim originalPoints As List(Of cSTR_Point) = points
        Dim originalStartHook As Boolean = hasDisplayStartHook
        Dim originalEndHook As Boolean = hasDisplayEndHook
        Dim originalEndpointLimited As Boolean = sourceSegment.IsLastEndpointLimited
        points = New List(Of cSTR_Point)(originalPoints)
        Try
            Dim anchorageLength As Decimal = SYS_Config_Settings.Anchor.ProfileFactor * bar.Info.Fi
            Dim cover As Decimal = RCB_Render_Ex_Anchor_Get_Layer_Cover(bar)
            Dim firstAnchorageLength As Decimal = Math.Max(anchorageLength, sourceSegment.AlignedStartAnchorage)
            Dim lastAnchorageLength As Decimal = Math.Max(anchorageLength, sourceSegment.AlignedEndAnchorage)
            Dim hasConfiguredAnchorage As Boolean = False
            If firstProfile IsNot Nothing Then
                If hasDisplayStartHook Then
                    points.RemoveAt(0)
                    hasDisplayStartHook = False
                End If
                Dim preserveFirstAnchor As Boolean = False
                Dim firstBodyPoint As cSTR_Point = points.First()
                Dim firstAdjacentPoint As cSTR_Point = points(1)
                Dim firstAnchor As List(Of cSTR_Point) = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Create_Endpoint(firstProfile, sourcePoints(firstBodyIndex), firstBodyPoint, firstAdjacentPoint, firstAnchorageLength, cover, isTop, -1D, bar.id, preserveFirstAnchor, sourceSegment.UseStartBoundaryAnchorage, sourceSegment.StartType2Drop)
                points(0) = firstBodyPoint
                hasConfiguredAnchorage = preserveFirstAnchor
                If preserveFirstAnchor AndAlso sourceSegment.AlignedStartAnchorage <= 0D AndAlso roundingCandidates IsNot Nothing Then
                    Dim firstAnchorCount As Integer = firstAnchor.Count
                    roundingCandidates.Add(Function(extension) RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Extend_Endpoint(points, firstProfile, sourcePoints(firstBodyIndex), firstBodyPoint, firstAdjacentPoint, anchorageLength + extension, cover, isTop, True, firstAnchorCount, bar.id))
                End If
                firstAnchor.Reverse()
                points.InsertRange(0, firstAnchor)
            End If
            If lastProfile IsNot Nothing Then
                If hasDisplayEndHook Then
                    points.RemoveAt(points.Count - 1)
                    hasDisplayEndHook = False
                End If
                Dim preserveLastAnchor As Boolean = False
                Dim lastBodyPoint As cSTR_Point = points.Last()
                Dim lastAdjacentPoint As cSTR_Point = points(points.Count - 2)
                Dim lastAnchor As List(Of cSTR_Point) = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Create_Endpoint(lastProfile, sourcePoints(lastBodyIndex), lastBodyPoint, lastAdjacentPoint, lastAnchorageLength, cover, isTop, 1D, bar.id, preserveLastAnchor, sourceSegment.UseEndBoundaryAnchorage, sourceSegment.EndType2Drop)
                points(points.Count - 1) = lastBodyPoint
                hasConfiguredAnchorage = hasConfiguredAnchorage OrElse preserveLastAnchor
                points.AddRange(lastAnchor)
                If preserveLastAnchor Then
                    sourceSegment.IsLastEndpointLimited = True
                    If sourceSegment.AlignedEndAnchorage <= 0D AndAlso roundingCandidates IsNot Nothing Then
                        Dim lastAnchorCount As Integer = lastAnchor.Count
                        roundingCandidates.Insert(0, Function(extension) RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Extend_Endpoint(points, lastProfile, sourcePoints(lastBodyIndex), lastBodyPoint, lastAdjacentPoint, anchorageLength + extension, cover, isTop, False, lastAnchorCount, bar.id))
                    End If
                End If
            End If
            If roundingCandidates IsNot Nothing Then
                Dim startIsLocked As Boolean = sourceSegment.AlignedStartAnchorage > 0D OrElse sourceSegment.ConcreteStartSupportIndex >= 0
                Dim endIsLocked As Boolean = sourceSegment.AlignedEndAnchorage > 0D OrElse sourceSegment.ConcreteEndSupportIndex >= 0
                If isFirstPiece AndAlso bar.SNode.AnchorByManual Then
                    startIsLocked = True
                End If
                If isLastPiece AndAlso bar.ENode.AnchorByManual Then
                    endIsLocked = True
                End If
                If lastProfile IsNot Nothing AndAlso firstProfile Is Nothing AndAlso Not startIsLocked Then
                    Dim startHasDisplayHook As Boolean = hasDisplayStartHook
                    roundingCandidates.Add(Function(extension) RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Extend_Opposite_End(points, extension, cover, True, startHasDisplayHook, bar.id))
                End If
                If firstProfile IsNot Nothing AndAlso lastProfile Is Nothing AndAlso Not endIsLocked Then
                    Dim endHasDisplayHook As Boolean = hasDisplayEndHook
                    roundingCandidates.Add(Function(extension) RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Extend_Opposite_End(points, extension, cover, False, endHasDisplayHook, bar.id))
                End If
            End If
            originalPoints.Clear()
            originalPoints.AddRange(points)
            points = originalPoints
            sourceSegment.Point_List = points
            Return hasConfiguredAnchorage
        Catch
            hasDisplayStartHook = originalStartHook
            hasDisplayEndHook = originalEndHook
            sourceSegment.IsLastEndpointLimited = originalEndpointLimited
            Throw
        End Try
    End Function

    ''' <summary>
    ''' Tăng chiều dài ở đầu đối diện neo đã căn hàng theo hướng cạnh cuối hiện có; dịch kèm mũi M nhưng không tính mũi hiển thị vào chiều dài. Chỉ nhận đoạn bù nằm trọn trong một miền bê tông đã trừ abv.
    ''' </summary>
    Friend Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Extend_Opposite_End(points As List(Of cSTR_Point), extension As Decimal, cover As Decimal, isStart As Boolean, hasDisplayHook As Boolean, barId As Integer, Optional straightSupportIndex As Integer = -1) As List(Of cSTR_Point)
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        Dim bodyIndex As Integer = points.Count - 1
        Dim adjacentIndex As Integer = bodyIndex - 1
        If isStart Then
            bodyIndex = 0
            If hasDisplayHook Then
                bodyIndex = 1
            End If
            adjacentIndex = bodyIndex + 1
        ElseIf hasDisplayHook Then
            bodyIndex -= 1
            adjacentIndex = bodyIndex - 1
        End If
        Dim body As cSTR_Point = points(bodyIndex)
        Dim adjacent As cSTR_Point = points(adjacentIndex)
        Dim legLength As Decimal = Return_Khoang_Cach(adjacent, body)
        If legLength <= 0.001D Then
            msg_error.Add($"Thanh thép {barId}: đầu đối diện không có cạnh hợp lệ để bù làm tròn.")
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        Dim dx As Decimal = (body.X - adjacent.X) * extension / legLength
        Dim dy As Decimal = (body.Y - adjacent.Y) * extension / legLength
        Dim extended As New cSTR_Point(body.X + dx, body.Y + dy)
        If straightSupportIndex >= 0 Then
            Dim support = List_Region_Support(straightSupportIndex)
            Dim nearFaceX As Decimal = If(isStart, support.Max(Function(point) point.X), support.Min(Function(point) point.X))
            Dim length As Decimal = Math.Abs(extended.X - nearFaceX)
            If Not RCB_Render_Ex_Anchor_Can_Extend_Straight(straightSupportIndex, Not isStart, extended.Y, length, cover) Then
                msg_error.Add($"Thanh thép {barId}: đầu neo thẳng tại gối {straightSupportIndex + 1} không đủ chỗ bù thêm {extension} mm trong lớp bảo vệ.")
                Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
            End If
        Else
            Dim regions As New List(Of List(Of cSTR_Point))
            For Each spanGroup In List_Segment_Top.GroupBy(Function(segment) segment.region_id)
                regions.Add(RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Covered_Region(spanGroup.First(), cover))
            Next
            For supportIndex As Integer = 0 To List_Region_Support.Count - 1
                If supportIndex >= SYS_ConfigBeam.List_Support.Count Then
                    Continue For
                End If
                Dim supportType As ENUM_BeamSupportType = SYS_ConfigBeam.List_Support(supportIndex).type
                If supportType = ENUM_BeamSupportType.NONE OrElse supportType = ENUM_BeamSupportType.FREE OrElse supportType = ENUM_BeamSupportType.CONCRETE_SUPPORT Then
                    Continue For
                End If
                Dim support As List(Of cSTR_Point) = List_Region_Support(supportIndex)
                If support Is Nothing OrElse support.Count < 4 Then
                    Continue For
                End If
                Dim minimumX As Decimal = support.Min(Function(point) point.X) + cover
                Dim maximumX As Decimal = support.Max(Function(point) point.X) - cover
                Dim minimumY As Decimal = support.Min(Function(point) point.Y) + cover
                Dim maximumY As Decimal = support.Max(Function(point) point.Y) - cover
                If maximumX > minimumX AndAlso maximumY > minimumY Then
                    regions.Add(New List(Of cSTR_Point) From {New cSTR_Point(minimumX, minimumY), New cSTR_Point(maximumX, minimumY), New cSTR_Point(maximumX, maximumY), New cSTR_Point(minimumX, maximumY)})
                End If
            Next
            Dim fitsCover As Boolean = False
            For Each region As List(Of cSTR_Point) In regions
                If RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_Inside_Cover(body, region) AndAlso RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_Inside_Cover(extended, region) Then
                    If RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_First_Exit(body, extended, region) Is Nothing Then
                        fitsCover = True
                        Exit For
                    End If
                End If
            Next
            If Not fitsCover Then
                msg_error.Add($"Thanh thép {barId}: đầu đối diện không đủ chỗ bù thêm {extension} mm trong lớp bảo vệ; giữ nguyên đầu neo đã căn hàng.")
                Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
            End If
        End If
        Dim candidate As List(Of cSTR_Point) = points.Select(Function(point) New cSTR_Point(point.X, point.Y)).ToList()
        candidate(bodyIndex) = extended
        If hasDisplayHook Then
            Dim tipIndex As Integer = points.Count - 1
            If isStart Then
                tipIndex = 0
            End If
            candidate(tipIndex) = New cSTR_Point(points(tipIndex).X + dx, points(tipIndex).Y + dy)
        End If
        Return candidate
    End Function

    ''' <summary>
    ''' Dựng lại duy nhất một đầu neo với chiều dài tăng thêm bằng bộ dựng neo hiện có; giữ breakpoint, cover và đầu đối diện. Chỉ trả bản sao ứng viên sau kiểm tra biên, không sửa đường thanh đang hiển thị khi thất bại.
    ''' </summary>
    Private Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Extend_Endpoint(points As List(Of cSTR_Point), profile As cSTR_RCB_Segment, sourcePoint As cSTR_Point, bodyPoint As cSTR_Point, adjacentPoint As cSTR_Point, anchorageLength As Decimal, cover As Decimal, isTop As Boolean, isStart As Boolean, anchorPointCount As Integer, barId As Integer) As List(Of cSTR_Point)
        Dim candidateBody As New cSTR_Point(bodyPoint.X, bodyPoint.Y)
        Dim horizontalDirection As Decimal = 1D
        If isStart Then
            horizontalDirection = -1D
        End If
        Dim preserveAnchorage As Boolean = False
        Dim anchor As List(Of cSTR_Point) = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Create_Endpoint(profile, sourcePoint, candidateBody, adjacentPoint, anchorageLength, cover, isTop, horizontalDirection, barId, preserveAnchorage)
        Dim candidate As New List(Of cSTR_Point)
        If isStart Then
            anchor.Reverse()
            candidate.AddRange(anchor)
            candidate.Add(candidateBody)
            For index As Integer = anchorPointCount + 1 To points.Count - 1
                candidate.Add(New cSTR_Point(points(index).X, points(index).Y))
            Next
        Else
            For index As Integer = 0 To points.Count - anchorPointCount - 2
                candidate.Add(New cSTR_Point(points(index).X, points(index).Y))
            Next
            candidate.Add(candidateBody)
            candidate.AddRange(anchor)
        End If
        Return candidate
    End Function

    ''' <summary>
    ''' Tìm breakpoint dùng neo sau offset trùng điểm thân nguồn, gồm đầu đáy thấp của đoạn vát nhãn 3.
    ''' </summary>
    Private Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_Profile(profiles As List(Of cSTR_RCB_Segment), sourcePoint As cSTR_Point, isTop As Boolean) As cSTR_RCB_Segment
        For Each profile As cSTR_RCB_Segment In profiles
            If profile.Profile Is Nothing OrElse profile.Profile.IsType1Recess Then
                Continue For
            End If
            If Math.Abs(profile.StartPoint.Y - profile.EndPoint.Y) <= 0.001D Then
                Continue For
            End If
            If Not RCB_Render_Ex_Xu_Ly_Nhan_Thep_Ex_Uses_Profile_Anchorage(profile, isTop, sourcePoint) Then
                Continue For
            End If
            Dim profileLine As New cSTR_Line(profile.StartPoint, profile.EndPoint)
            If profileLine.Check_EndPoint(sourcePoint, 0.001D) Then
                Return profile
            End If
        Next
        Return Nothing
    End Function

    ''' <summary>
    ''' Dựng neo từ breakpoint trong miền đã trừ abv: giữ tuyến thẳng nếu đủ chỗ, chỉ thử tuyến qua các góc biên khi tuyến ưu tiên thất bại. Đo lại neo theo tuyến thực, kể cả phần bù, rồi mới ghi điểm thân.
    ''' </summary>
    Private Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Create_Endpoint(profile As cSTR_RCB_Segment, sourcePoint As cSTR_Point, ByRef bodyPoint As cSTR_Point, adjacentBodyPoint As cSTR_Point, anchorageLength As Decimal, cover As Decimal, isTop As Boolean, horizontalDirection As Decimal, barId As Integer, ByRef preserveAnchorage As Boolean, Optional useBoundaryRoute As Boolean = False, Optional ByRef type2Drop As cSTR_RCB_Segment = Nothing) As List(Of cSTR_Point)
        preserveAnchorage = False
        type2Drop = Nothing
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        Dim coveredRegion As List(Of cSTR_Point) = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Covered_Region(profile, cover)
        Dim candidateBody As New cSTR_Point(bodyPoint.X, bodyPoint.Y)
        Dim direction As New cSTR_Point(bodyPoint.X - adjacentBodyPoint.X, bodyPoint.Y - adjacentBodyPoint.Y)
        Dim highPoint As cSTR_Point = profile.StartPoint
        Dim lowPoint As cSTR_Point = profile.EndPoint
        If profile.EndPoint.Y > profile.StartPoint.Y Then
            highPoint = profile.EndPoint
            lowPoint = profile.StartPoint
        End If
        Dim breakpointX As Decimal = highPoint.X
        If isTop Then
            breakpointX = lowPoint.X
        End If
        Dim startsAtBlockedFace As Boolean = Not RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_Inside_Cover(candidateBody, coveredRegion)
        If Not startsAtBlockedFace Then
            Dim forwardPoint As New cSTR_Point(candidateBody.X + direction.X, candidateBody.Y + direction.Y)
            Dim probe As cSTR_Point = RCB_Render_Ex_Offset_Point_By_Direction(candidateBody, forwardPoint, 0.01D)
            Dim immediateExit As cSTR_Point = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_First_Exit(candidateBody, probe, coveredRegion)
            startsAtBlockedFace = immediateExit IsNot Nothing AndAlso candidateBody.Check_Equals(immediateExit, 0.001D)
        End If
        If startsAtBlockedFace Then
            candidateBody = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Covered_Joint(profile, bodyPoint, adjacentBodyPoint, cover, isTop, barId)
            direction = New cSTR_Point(highPoint.X - lowPoint.X, highPoint.Y - lowPoint.Y)
            If isTop Then
                direction = New cSTR_Point(lowPoint.X - highPoint.X, lowPoint.Y - highPoint.Y)
            End If
        End If
        If Not RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_Inside_Cover(candidateBody, coveredRegion) Then
            msg_error.Add($"Thanh thép {barId}: điểm nối neo không nằm trong lớp bảo vệ.")
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        If direction.X * horizontalDirection < -0.001D Then
            msg_error.Add($"Thanh thép {barId}: hướng neo tại breakpoint quay ngược vào thân thanh.")
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If

        Dim lengthBeforeBreakpoint As Decimal = 0D
        If Math.Abs(profile.StartPoint.X - profile.EndPoint.X) > 0.001D AndAlso Math.Abs(direction.X) > 0.001D Then
            Dim ratioToBreakpoint As Decimal = (breakpointX - candidateBody.X) / direction.X
            If ratioToBreakpoint <> 0D Then
                Dim breakpointOnSteel As New cSTR_Point(breakpointX, candidateBody.Y + ratioToBreakpoint * direction.Y)
                lengthBeforeBreakpoint = Math.Sign(ratioToBreakpoint) * Return_Khoang_Cach(candidateBody, breakpointOnSteel)
            End If
        End If
        Dim extensionLength As Decimal = lengthBeforeBreakpoint + anchorageLength
        Dim beamType As ENUM_TYPE_NHANTHEP
        If isTop AndAlso RCB_Render_Ex_IsVerticalSegment(profile) AndAlso
            Math.Abs(direction.X) <= 0.001D AndAlso direction.Y < 0D AndAlso
            RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Try_Get_Beam_Type(profile, beamType) Then
            Dim anchor As List(Of cSTR_Point) = Nothing
            Select Case beamType
                Case ENUM_TYPE_NHANTHEP.Type2
                    anchor = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Create_Endpoint_Ex_Type2_Drop(profile, candidateBody, extensionLength, horizontalDirection, coveredRegion, barId)
                    If anchor IsNot Nothing Then
                        RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Validate_Horizontal_Limit(profile, anchor, cover, anchorageLength, barId)
                        type2Drop = profile
                    End If
                Case ENUM_TYPE_NHANTHEP.Type3
                    anchor = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Create_Endpoint_Ex_Type3_Drop(profile, candidateBody, extensionLength, cover, horizontalDirection, coveredRegion, barId)
            End Select
            If anchor IsNot Nothing Then
                RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Validate_Breakpoint_Length(profile, candidateBody, adjacentBodyPoint, anchor, breakpointX, anchorageLength, barId)
                bodyPoint = candidateBody
                preserveAnchorage = True
                Return anchor
            End If
        End If
        Dim result As List(Of cSTR_Point) = Nothing
        If Not useBoundaryRoute Then
            Try
                result = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Follow_Cover(candidateBody, direction, extensionLength, coveredRegion, isTop, horizontalDirection, barId)
                RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Validate_Breakpoint_Length(profile, candidateBody, adjacentBodyPoint, result, breakpointX, anchorageLength, barId)
                RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Validate_Horizontal_Limit(profile, result, cover, anchorageLength, barId)
            Catch ex As InvalidOperationException
                result = Nothing
            End Try
        End If
        If result Is Nothing Then
            result = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Create_Boundary_Endpoint(profile, candidateBody, adjacentBodyPoint, direction, coveredRegion, breakpointX, anchorageLength, isTop, horizontalDirection, barId)
            If result Is Nothing Then
                msg_error.Add($"Thanh thép {barId}: không bố trí được neo tối thiểu {anchorageLength:0.##} mm tính từ breakpoint sau khi thử tuyến ưu tiên và tuyến dự phòng trong abv.")
                Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
            End If
            RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Validate_Breakpoint_Length(profile, candidateBody, adjacentBodyPoint, result, breakpointX, anchorageLength, barId)
            RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Validate_Horizontal_Limit(profile, result, cover, anchorageLength, barId)
        End If
        bodyPoint = candidateBody
        preserveAnchorage = True
        Return result
    End Function

    Private Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Create_Endpoint_Ex_Type2_Drop(profile As cSTR_RCB_Segment, joint As cSTR_Point, length As Decimal, horizontalDirection As Decimal, region As List(Of cSTR_Point), barId As Integer) As List(Of cSTR_Point)
        Dim hookY = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Type2_Hook_Y(profile, joint.X)
        Dim straight As New cSTR_Point(joint.X, joint.Y - length)
        If (Not hookY.HasValue OrElse straight.Y >= hookY.Value - 0.001D) AndAlso
            RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_First_Exit(joint, straight, region) Is Nothing Then
            Return New List(Of cSTR_Point) From {straight}
        End If
        If Not hookY.HasValue Then Return Nothing

        Dim bend As New cSTR_Point(joint.X, hookY.Value)
        Dim remaining As Decimal = length - (joint.Y - bend.Y)
        Dim tip As New cSTR_Point(bend.X + horizontalDirection * remaining, bend.Y)
        If bend.Y >= joint.Y - 0.001D OrElse remaining <= 0.001D OrElse
            RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_First_Exit(joint, bend, region) IsNot Nothing OrElse
            RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_First_Exit(bend, tip, region) IsNot Nothing Then
            Dim msg_error As New List(Of String) From {$"Thanh thép {barId}: không đủ chỗ neo {length:0.##} mm tại bậc Type2 phía trên lớp thép dưới."}
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        Return New List(Of cSTR_Point) From {bend, tip}
    End Function

    Private Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Type2_Hook_Y(profile As cSTR_RCB_Segment, x As Decimal, Optional forDrawing As Boolean = False) As Decimal?
        Dim bottomY As Decimal? = Nothing
        For Each segment In List_Segment_Bottom
            If segment.region_id <> profile.region_id OrElse segment.StartPoint.X = segment.EndPoint.X Then Continue For
            If x < segment.StartPoint.X - 0.001D OrElse x > segment.EndPoint.X + 0.001D Then Continue For
            Dim edge As New cSTR_Line(segment.StartPoint, segment.EndPoint)
            Dim y As Decimal = edge.Get_Y_by_X(x)
            If Not bottomY.HasValue OrElse y > bottomY.Value Then bottomY = y
        Next
        If Not bottomY.HasValue Then Return Nothing

        Dim highestCover As Decimal = 0D
        For Each bar In SYS_ConfigBeam.Design
            If bar.Layer_ID <> ENUM_Beam_Bar_Layer.BOTTOM Then Continue For
            Dim startX As Decimal = RCB_Render_Ex_Resolve_Station_Point(bar.SNode, True, False).X
            Dim endX As Decimal = RCB_Render_Ex_Resolve_Station_Point(bar.ENode, False, False).X
            If x < startX - 0.001D OrElse x > endX + 0.001D Then Continue For
            highestCover = Math.Max(highestCover, RCB_Render_Ex_Anchor_Get_Layer_Cover(bar, forDrawing))
        Next
        If highestCover <= 0D Then Return Nothing
        Dim stepSize As Decimal = Get_Rebar_Fabrication_Cover()
        If forDrawing Then stepSize = SYS_Config_Settings.DrawScale
        Return bottomY.Value + highestCover + stepSize
    End Function

    ''' <summary>Ưu tiên neo đứng tại bậc Type3. Đoạn ngang, nếu cần, nằm trên lớp thép dưới cao nhất dọc theo tuyến.</summary>
    Private Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Create_Endpoint_Ex_Type3_Drop(profile As cSTR_RCB_Segment, joint As cSTR_Point, length As Decimal, cover As Decimal, horizontalDirection As Decimal, region As List(Of cSTR_Point), barId As Integer) As List(Of cSTR_Point)
        Dim clearance = Get_Rebar_Fabrication_Cover()
        Dim bottom = List_Segment_Bottom.Where(Function(segment) segment.region_id = profile.region_id).
            Select(Function(segment) New cSTR_Line(segment.StartPoint, segment.EndPoint)).ToList()
        Dim lower As New List(Of cSTR_Line)()
        For Each bar In RCB_Render_Ex_Get_Type3_Lower_Rebar()
            For Each piece In bar.Segment_List
                Dim points = piece.FabricationPoints
                If points Is Nothing Then Continue For
                Dim firstIndex As Integer = 0
                Dim lastIndex = points.Count - 1
                If piece.HasDisplayStartHook Then firstIndex += 1
                If piece.HasDisplayEndHook Then lastIndex -= 1
                For index As Integer = firstIndex + 1 To lastIndex
                    lower.Add(New cSTR_Line(points(index - 1), points(index)))
                Next
            Next
        Next
        Dim bendY = joint.Y - length
        Dim tipX = joint.X
        Dim settled As Boolean = False
        For attempt As Integer = 1 To 64
            Dim previousBendY = bendY
            Dim leftX = Math.Min(joint.X, tipX)
            Dim rightX = Math.Max(joint.X, tipX)
            bendY = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Create_Endpoint_Ex_Type3_Drop_Ex_Raise_To_Clearance(bottom, leftX, rightX, cover, bendY)
            bendY = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Create_Endpoint_Ex_Type3_Drop_Ex_Raise_To_Clearance(lower, leftX, rightX, clearance, bendY)
            Dim remaining = length - (joint.Y - bendY)
            tipX = joint.X + horizontalDirection * remaining
            If bendY - previousBendY <= 0.001D Then
                settled = True
                Exit For
            End If
            If bendY >= joint.Y - 0.001D Then Exit For
        Next

        Dim bend As New cSTR_Point(joint.X, bendY)
        Dim tip As New cSTR_Point(tipX, bendY)
        If Not settled OrElse bendY >= joint.Y - 0.001D OrElse
            RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_First_Exit(joint, bend, region) IsNot Nothing OrElse
            (Not bend.Check_Equals(tip, 0.001D) AndAlso RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_First_Exit(bend, tip, region) IsNot Nothing) Then
            Dim msg_error As New List(Of String)()
            msg_error.Clear()
            msg_error.Add($"Thanh thép {barId}: không đủ chỗ neo {length:0.##} mm tại bậc Type3 phía trên lớp thép dưới.")
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        Dim result As New List(Of cSTR_Point) From {bend}
        If Not bend.Check_Equals(tip, 0.001D) Then result.Add(tip)
        Return result
    End Function

    ''' <summary>Lấy cao độ lớn nhất trong khoảng X của đoạn neo, kể cả đoạn đáy xiên và móc thép dưới.</summary>
    Private Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Create_Endpoint_Ex_Type3_Drop_Ex_Raise_To_Clearance(lines As List(Of cSTR_Line), leftX As Decimal, rightX As Decimal, clearance As Decimal, bendY As Decimal) As Decimal
        For Each line In lines
            Dim left = Math.Max(leftX, Math.Min(line.X1, line.X2))
            Dim right = Math.Min(rightX, Math.Max(line.X1, line.X2))
            If left > right Then Continue For
            Dim highestY As Decimal
            If line.X1 = line.X2 Then
                highestY = Math.Max(line.Y1, line.Y2)
            Else
                highestY = Math.Max(line.Get_Y_by_X(left), line.Get_Y_by_X(right))
            End If
            bendY = Math.Max(bendY, highestY + clearance)
        Next
        Return bendY
    End Function

    ''' <summary>
    ''' Thử tuyến dự phòng qua các đỉnh miền abv theo hướng ra khỏi thân, không quay vòng. Cắt tuyến theo chiều dài đo từ breakpoint thực trên tuyến mới, không dùng lại đoạn dẫn xiên của tuyến cũ.
    ''' </summary>
    Private Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Create_Boundary_Endpoint(profile As cSTR_RCB_Segment, bodyPoint As cSTR_Point, adjacentBodyPoint As cSTR_Point, direction As cSTR_Point, region As List(Of cSTR_Point), breakpointX As Decimal, anchorageLength As Decimal, isTop As Boolean, horizontalDirection As Decimal, barId As Integer) As List(Of cSTR_Point)
        Dim perimeter As Decimal = 0D
        For Each edge As cSTR_Line In Get_BoundLines_of_Regions(region)
            perimeter += Return_Khoang_Cach(edge.Get_P1, edge.Get_P2)
        Next
        Dim boundaryPath As List(Of cSTR_Point) = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Follow_Cover(bodyPoint, direction, perimeter, region, isTop, horizontalDirection, barId, True)
        Dim availableNeo As Decimal = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Breakpoint_Length(profile, bodyPoint, adjacentBodyPoint, boundaryPath, breakpointX)
        If availableNeo < anchorageLength - 0.001D Then
            Return Nothing
        End If
        Dim pathLength As Decimal = 0D
        Dim previousPoint As cSTR_Point = bodyPoint
        For Each point As cSTR_Point In boundaryPath
            pathLength += Return_Khoang_Cach(previousPoint, point)
            previousPoint = point
        Next
        Dim remainingLength As Decimal = pathLength - availableNeo + anchorageLength
        If remainingLength <= 0.001D Then
            Return Nothing
        End If
        Dim result As New List(Of cSTR_Point)
        previousPoint = bodyPoint
        For Each point As cSTR_Point In boundaryPath
            Dim edgeLength As Decimal = Return_Khoang_Cach(previousPoint, point)
            If remainingLength <= edgeLength + 0.001D Then
                Dim endpoint As cSTR_Point = RCB_Render_Ex_Offset_Point_By_Direction(previousPoint, point, Math.Min(remainingLength, edgeLength))
                result.Add(endpoint)
                Return result
            End If
            result.Add(point)
            remainingLength -= edgeLength
            previousPoint = point
        Next
        Return Nothing
    End Function

    ''' <summary>
    ''' Dùng offset và giao tuyến của thư viện chung để nối thân đã offset với mặt đứng hoặc vát cách biên đúng cover; kiểm tra cạnh thân không bị co mất hoặc đảo chiều, không sửa điểm bê tông hay đầu vào.
    ''' </summary>
    Private Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Covered_Joint(profile As cSTR_RCB_Segment, bodyPoint As cSTR_Point, adjacentBodyPoint As cSTR_Point, cover As Decimal, isTop As Boolean, barId As Integer) As cSTR_Point
        Dim signedCover As Decimal = cover
        If isTop Then
            signedCover = -cover
        End If
        Dim coveredProfile As cSTR_Line = Return_Offset_Line(profile.StartPoint, profile.EndPoint, signedCover)
        Dim bodyLine As New cSTR_Line(adjacentBodyPoint, bodyPoint)
        Dim coveredJoint As cSTR_Point = Return_Giao_Diem_Hai_Doan_Thang(bodyLine, coveredProfile)
        Dim sourceBody As New List(Of cSTR_Point) From {adjacentBodyPoint, bodyPoint}
        Dim coveredBody As List(Of cSTR_Point) = Nothing
        If coveredJoint IsNot Nothing Then
            coveredBody = New List(Of cSTR_Point) From {adjacentBodyPoint, coveredJoint}
        End If
        RCB_Render_Ex_Validate_Offset_Directions(sourceBody, coveredBody, barId)
        Return coveredJoint
    End Function

    ''' <summary>
    ''' Ghép hai biên nhịp đã offset đúng lớp thành miền kiểm tra; cho phép truyền giới hạn X đã xác minh để bố trí thép hông qua gối thường. Chỉ đổi miền kiểm tra, không đổi biên bê tông.
    ''' </summary>
    Friend Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Covered_Region(profile As cSTR_RCB_Segment, cover As Decimal, Optional minimumX As Decimal? = Nothing, Optional maximumX As Decimal? = Nothing) As List(Of cSTR_Point)
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        Dim result As New List(Of cSTR_Point)
        Dim rawMinimumX As Decimal
        Dim rawMaximumX As Decimal
        RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Horizontal_Limits(profile, cover, rawMinimumX, rawMaximumX)
        If minimumX.HasValue Then rawMinimumX = minimumX.Value
        If maximumX.HasValue Then rawMaximumX = maximumX.Value
        For Each isTop As Boolean In New Boolean() {True, False}
            Dim segments As List(Of cSTR_RCB_Segment) = List_Segment_Top
            If Not isTop Then
                segments = List_Segment_Bottom
            End If
            Dim spanSegments As List(Of cSTR_RCB_Segment) = segments.Where(Function(segment) segment.region_id = profile.region_id).OrderBy(Function(segment) segment.StartPoint.X).ToList()
            If spanSegments.Count = 0 Then
                msg_error.Add("Không tìm thấy biên bê tông để kiểm tra neo tại breakpoint.")
                Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
            End If
            Dim rawPoints As New List(Of cSTR_Point) From {spanSegments.First().StartPoint}
            For Each segment As cSTR_RCB_Segment In spanSegments
                rawPoints.Add(segment.EndPoint)
            Next
            If rawMinimumX < rawPoints.First().X Then
                rawPoints.Insert(0, New cSTR_Point(rawMinimumX, rawPoints.First().Y))
            End If
            If rawMaximumX > rawPoints.Last().X Then
                rawPoints.Add(New cSTR_Point(rawMaximumX, rawPoints.Last().Y))
            End If
            Dim coveredPoints As List(Of cSTR_Point) = RCB_Render_Ex_Offset_Polyline(rawPoints, -cover, isTop)
            Dim coveredMinimumX As Decimal = rawPoints.First().X + cover
            Dim coveredMaximumX As Decimal = rawPoints.Last().X - cover
            Dim trimmedPoints As New List(Of cSTR_Point)
            For index As Integer = 1 To coveredPoints.Count - 1
                Dim edge As New cSTR_Line(coveredPoints(index - 1), coveredPoints(index))
                If edge.X1 < coveredMinimumX AndAlso edge.X2 >= coveredMinimumX Then
                    trimmedPoints.Add(Return_Giao_Diem_Hai_Doan_Thang(edge, New cSTR_Line(coveredMinimumX, 0D, coveredMinimumX, 1D)))
                ElseIf edge.X1 >= coveredMinimumX AndAlso edge.X1 <= coveredMaximumX Then
                    trimmedPoints.Add(edge.Get_P1)
                End If
                If edge.X1 <= coveredMaximumX AndAlso edge.X2 > coveredMaximumX Then
                    trimmedPoints.Add(Return_Giao_Diem_Hai_Doan_Thang(edge, New cSTR_Line(coveredMaximumX, 0D, coveredMaximumX, 1D)))
                End If
            Next
            If coveredPoints.Last().X <= coveredMaximumX Then
                trimmedPoints.Add(coveredPoints.Last())
            End If
            If Not isTop Then
                trimmedPoints.Reverse()
            End If
            result.AddRange(trimmedPoints)
        Next
        Return result
    End Function

    ''' <summary>
    ''' Lấy giới hạn nhịp cho neo; chỉ nối miền kiểm tra sang gối cột/tường kề khi điểm nhấn tự chọn sát mép và toàn hành lang cao bằng dầm nằm trong bê tông gối. Không mở miền vào gối đổ bê tông hay đầu tự do.
    ''' </summary>
    Private Sub RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Horizontal_Limits(profile As cSTR_RCB_Segment, cover As Decimal, ByRef minimumX As Decimal, ByRef maximumX As Decimal)
        Dim spanTopSegments = List_Segment_Top.Where(Function(segment) segment.region_id = profile.region_id)
        Dim topSegments = spanTopSegments.OrderBy(Function(segment) segment.StartPoint.X).ToList()
        If topSegments.Count = 0 Then
            Dim msg_error As New List(Of String)
            msg_error.Clear()
            msg_error.Add("Không tìm thấy biên bê tông để kiểm tra neo tại breakpoint.")
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        minimumX = topSegments.First().StartPoint.X
        maximumX = topSegments.Last().EndPoint.X
        If profile.StartPoint Is Nothing OrElse profile.EndPoint Is Nothing Then
            ' Miền neo trong dầm tại gối đổ bê tông chỉ truyền region_id, không có breakpoint để mở rộng qua gối.
            Return
        End If
        Dim beamIndex As Integer = SYS_ConfigBeam.List_Beam.FindIndex(Function(beam) beam.id = profile.region_id)
        If beamIndex < 0 OrElse Not SYS_ConfigBeam.List_Beam(beamIndex).HasRetainedProfiles Then
            Return
        End If
        Dim spanBottomSegments = List_Segment_Bottom.Where(Function(segment) segment.region_id = profile.region_id)
        Dim bottomSegments = spanBottomSegments.OrderBy(Function(segment) segment.StartPoint.X).ToList()
        If bottomSegments.Count = 0 Then
            Return
        End If
        For Each isStart As Boolean In New Boolean() {True, False}
            Dim supportIndex As Integer = beamIndex + 1
            Dim nearFace As Decimal = maximumX
            Dim topY As Decimal = topSegments.Last().EndPoint.Y
            Dim bottomY As Decimal = bottomSegments.Last().EndPoint.Y
            Dim profileDistance As Decimal = maximumX - Math.Max(profile.StartPoint.X, profile.EndPoint.X)
            If isStart Then
                supportIndex = beamIndex
                nearFace = minimumX
                topY = topSegments.First().StartPoint.Y
                bottomY = bottomSegments.First().StartPoint.Y
                profileDistance = Math.Min(profile.StartPoint.X, profile.EndPoint.X) - minimumX
            End If
            If profileDistance > cover + 0.001D OrElse supportIndex >= List_Region_Support.Count Then
                Continue For
            End If
            Select Case SYS_ConfigBeam.List_Support(supportIndex).type
                Case ENUM_BeamSupportType.COLUMN, ENUM_BeamSupportType.COLUMN_TOP, ENUM_BeamSupportType.WALL
                Case Else
                    Continue For
            End Select
            Dim supportRegion As List(Of cSTR_Point) = List_Region_Support(supportIndex)
            If supportRegion Is Nothing OrElse supportRegion.Count < 4 Then
                Continue For
            End If
            Dim supportLeft As Decimal = supportRegion.Min(Function(point) point.X)
            Dim supportRight As Decimal = supportRegion.Max(Function(point) point.X)
            Dim touchesSpan As Boolean = Math.Abs(supportLeft - nearFace) <= 0.001D
            If isStart Then
                touchesSpan = Math.Abs(supportRight - nearFace) <= 0.001D
            End If
            If Not touchesSpan OrElse Not RCB_Render_Ex_Anchor_Cut_Region_Contains_Rectangle(supportRegion, supportLeft, supportRight, bottomY, topY) Then
                Continue For
            End If
            If isStart Then
                minimumX = supportLeft
            Else
                maximumX = supportRight
            End If
        Next
    End Sub

    ''' <summary>
    ''' Đổi miền cSTR_Point từ mm sang micromet quanh điểm kiểm tra để tránh dung sai hit-test WPF; chỉ cho phép sai số 0,001 mm trên cạnh, không dùng dung sai góc của Check_Point_In_Line cho abv.
    ''' </summary>
    Friend Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_Inside_Cover(point As cSTR_Point, region As List(Of cSTR_Point)) As Boolean
        For Each edge As cSTR_Line In Get_BoundLines_of_Regions(region)
            If RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_On_Cover_Edge(point, edge) Then
                Return True
            End If
        Next
        Dim geometry As New System.Windows.Media.StreamGeometry
        Using context As System.Windows.Media.StreamGeometryContext = geometry.Open()
            context.BeginFigure(New System.Windows.Point(CDbl((region(0).X - point.X) * 1000D), CDbl((region(0).Y - point.Y) * 1000D)), True, True)
            For index As Integer = 1 To region.Count - 1
                context.LineTo(New System.Windows.Point(CDbl((region(index).X - point.X) * 1000D), CDbl((region(index).Y - point.Y) * 1000D)), True, False)
            Next
        End Using
        geometry.Freeze()
        Return geometry.FillContains(New System.Windows.Point(0, 0), 0.0001, System.Windows.Media.ToleranceType.Absolute)
    End Function

    ''' <summary>
    ''' Ghép phép đo khoảng cách đường thẳng của thư viện chung với giới hạn đoạn để nhận điểm chạm biên, không chấp nhận phần kéo dài ngoài cạnh.
    ''' </summary>
    Private Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_On_Cover_Edge(point As cSTR_Point, edge As cSTR_Line) As Boolean
        If point.X < Math.Min(edge.X1, edge.X2) - 0.001D OrElse point.X > Math.Max(edge.X1, edge.X2) + 0.001D Then
            Return False
        End If
        If point.Y < Math.Min(edge.Y1, edge.Y2) - 0.001D OrElse point.Y > Math.Max(edge.Y1, edge.Y2) + 0.001D Then
            Return False
        End If
        Return point.Get_KhoangCach_to_Line(edge) <= 0.001D
    End Function

    ''' <summary>
    ''' Tách tia hữu hạn tại mọi giao biên bằng hàm chung và kiểm tra từng khoảng trong miền abv; xử lý các cạnh song song tới sai số 1e-9 mm trước khi gọi giao tuyến để tránh tràn Decimal, không dùng dung sai góc rộng.
    ''' </summary>
    Friend Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_First_Exit(startPoint As cSTR_Point, endPoint As cSTR_Point, region As List(Of cSTR_Point)) As cSTR_Point
        Dim ray As New cSTR_Line(startPoint, endPoint)
        Dim stations As New List(Of cSTR_Point) From {startPoint, endPoint}
        Dim rayLength As Decimal = Return_Khoang_Cach(startPoint, endPoint)
        For Each edge As cSTR_Line In Get_BoundLines_of_Regions(region)
            Dim edgeLength As Decimal = Return_Khoang_Cach(edge.Get_P1, edge.Get_P2)
            Dim directionCross As Decimal = (ray.X2 - ray.X1) * (edge.Y2 - edge.Y1) - (ray.Y2 - ray.Y1) * (edge.X2 - edge.X1)
            If Math.Abs(directionCross) <= 0.000000001D * Math.Max(rayLength, edgeLength) Then
                For Each edgeEndpoint As cSTR_Point In New cSTR_Point() {edge.Get_P1, edge.Get_P2}
                    If RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_On_Cover_Edge(edgeEndpoint, ray) Then
                        stations.Add(edgeEndpoint)
                    End If
                Next
                Continue For
            End If
            Dim intersection As cSTR_Point = Return_Giao_Diem_Hai_Doan_Thang(ray, edge)
            If intersection IsNot Nothing Then
                If RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_On_Cover_Edge(intersection, ray) AndAlso RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_On_Cover_Edge(intersection, edge) Then
                    stations.Add(intersection)
                End If
            End If
        Next
        stations = stations.OrderBy(Function(point) Return_Khoang_Cach(startPoint, point)).ToList()
        For index As Integer = 1 To stations.Count - 1
            If stations(index - 1).Check_Equals(stations(index), 0.001D) Then
                Continue For
            End If
            Dim interval As New cSTR_Line(stations(index - 1), stations(index))
            If Not RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_Inside_Cover(interval.Get_MidPoint, region) Then
                Return stations(index - 1)
            End If
        Next
        If Not RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_Inside_Cover(endPoint, region) Then
            Return stations(stations.Count - 2)
        End If
        Return Nothing
    End Function

    ''' <summary>
    ''' Tuyến ưu tiên đi thẳng tới biên cản. Tuyến dự phòng đi qua góc cạnh hữu hạn và trả phần đường còn chứa được để bên gọi đo lại neo; tùy chọn preventReverse chặn quay lại cạnh vừa đi cho neo gối đổ bê tông, không sửa miền abv.
    ''' </summary>
    Friend Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Follow_Cover(startPoint As cSTR_Point, direction As cSTR_Point, requiredLength As Decimal, region As List(Of cSTR_Point), isTop As Boolean, horizontalDirection As Decimal, barId As Integer, Optional followBoundary As Boolean = False, Optional preventReverse As Boolean = False) As List(Of cSTR_Point)
        Dim result As New List(Of cSTR_Point)
        Dim currentPoint As cSTR_Point = startPoint
        Dim remainingLength As Decimal = requiredLength
        For turnIndex As Integer = 0 To region.Count
            Dim directionPoint As New cSTR_Point(currentPoint.X + direction.X, currentPoint.Y + direction.Y)
            Dim endpoint As cSTR_Point = RCB_Render_Ex_Offset_Point_By_Direction(currentPoint, directionPoint, remainingLength)
            Dim hitPoint As cSTR_Point = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_First_Exit(currentPoint, endpoint, region)
            If followBoundary Then
                Dim ray As New cSTR_Line(currentPoint, endpoint)
                Dim nearestDistance As Decimal = remainingLength
                If hitPoint IsNot Nothing Then
                    nearestDistance = Return_Khoang_Cach(currentPoint, hitPoint)
                End If
                For Each edge As cSTR_Line In Get_BoundLines_of_Regions(region)
                    If Not RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_On_Cover_Edge(currentPoint, edge) Then
                        Continue For
                    End If
                    For Each corner As cSTR_Point In New cSTR_Point() {edge.Get_P1, edge.Get_P2}
                        Dim cornerDistance As Decimal = Return_Khoang_Cach(currentPoint, corner)
                        If cornerDistance > 0.001D AndAlso cornerDistance < nearestDistance AndAlso RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_On_Cover_Edge(corner, ray) Then
                            hitPoint = corner
                            nearestDistance = cornerDistance
                        End If
                    Next
                Next
            End If
            If hitPoint Is Nothing Then
                result.Add(endpoint)
                Return result
            End If
            Dim travelledLength As Decimal = Return_Khoang_Cach(currentPoint, hitPoint)
            If travelledLength > 0.001D Then
                If followBoundary AndAlso result.Any(Function(point) point.Check_Equals(hitPoint, 0.001D)) Then
                    Exit For
                End If
                result.Add(hitPoint)
                remainingLength -= travelledLength
            End If
            Dim nextDirection As cSTR_Point = Nothing
            For Each edge As cSTR_Line In Get_BoundLines_of_Regions(region)
                If Not RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_On_Cover_Edge(hitPoint, edge) Then
                    Continue For
                End If
                Dim dx As Decimal = edge.X2 - edge.X1
                Dim dy As Decimal = edge.Y2 - edge.Y1
                If Math.Abs(dx) > 0.001D Then
                    If Math.Sign(dx) <> Math.Sign(horizontalDirection) Then
                        dx = -dx
                        dy = -dy
                    End If
                Else
                    dy = Math.Abs(dy)
                    If isTop Then
                        dy = -dy
                    End If
                    For Each edgeY As Decimal In New Decimal() {edge.Y1, edge.Y2}
                        Dim forwardAtCorner As New cSTR_Point(hitPoint.X + horizontalDirection * 0.01D, edgeY)
                        If Math.Abs(edgeY - hitPoint.Y) > 0.001D AndAlso RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_Inside_Cover(forwardAtCorner, region) Then
                            dy = edgeY - hitPoint.Y
                            Exit For
                        End If
                    Next
                End If
                If preventReverse Then
                    Dim crossProduct As Decimal = direction.X * dy - direction.Y * dx
                    Dim dotProduct As Decimal = direction.X * dx + direction.Y * dy
                    If Math.Abs(crossProduct) <= 0.001D AndAlso dotProduct < 0D Then
                        Continue For
                    End If
                End If
                Dim probeDirection As New cSTR_Point(hitPoint.X + dx, hitPoint.Y + dy)
                Dim probe As cSTR_Point = RCB_Render_Ex_Offset_Point_By_Direction(hitPoint, probeDirection, Math.Min(1D, remainingLength))
                If followBoundary AndAlso Not RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_On_Cover_Edge(probe, edge) Then
                    Continue For
                End If
                If RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_First_Exit(hitPoint, probe, region) Is Nothing Then
                    nextDirection = New cSTR_Point(dx, dy)
                    Exit For
                End If
            Next
            If nextDirection Is Nothing Then
                Exit For
            End If
            currentPoint = hitPoint
            direction = nextDirection
        Next
        If followBoundary Then
            Return result
        End If
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        msg_error.Add($"Thanh thép {barId}: tuyến ưu tiên không chứa được tổng đường dẫn và neo {requiredLength:0.##} mm trong abv.")
        Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
    End Function

    ''' <summary>
    ''' Đo lại chiều dài đường neo sau khi đã qua hoành độ breakpoint; mặt đứng dùng điểm bẻ đã trừ abv. Chặn đường không qua breakpoint hoặc thiếu neo trước khi ghi hình học.
    ''' </summary>
    Private Sub RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Validate_Breakpoint_Length(profile As cSTR_RCB_Segment, bodyPoint As cSTR_Point, adjacentBodyPoint As cSTR_Point, points As List(Of cSTR_Point), breakpointX As Decimal, requiredLength As Decimal, barId As Integer)
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        Dim actualLength As Decimal = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Breakpoint_Length(profile, bodyPoint, adjacentBodyPoint, points, breakpointX)
        If actualLength < requiredLength - 0.001D Then
            msg_error.Add($"Thanh thép {barId}: neo sau breakpoint chỉ đạt {Math.Max(0D, actualLength):0.##} mm, yêu cầu ít nhất {requiredLength:0.##} mm.")
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
    End Sub

    ''' <summary>
    ''' Đo phần đường sau breakpoint trên thân và tuyến neo thực tế; trả -1 khi chưa qua breakpoint. Dùng chung cho kiểm tra neo tối thiểu và cắt tuyến dự phòng, không đổi điểm nguồn.
    ''' </summary>
    Private Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Breakpoint_Length(profile As cSTR_RCB_Segment, bodyPoint As cSTR_Point, adjacentBodyPoint As cSTR_Point, points As List(Of cSTR_Point), breakpointX As Decimal) As Decimal
        Dim hasReachedBreakpoint As Boolean = Math.Abs(profile.StartPoint.X - profile.EndPoint.X) <= 0.001D OrElse Math.Abs(bodyPoint.X - breakpointX) <= 0.001D
        Dim previousPoint As cSTR_Point = bodyPoint
        Dim actualLength As Decimal = 0D
        If Not hasReachedBreakpoint AndAlso Math.Abs(bodyPoint.X - adjacentBodyPoint.X) > 0.001D Then
            Dim bodyRatio As Decimal = (breakpointX - adjacentBodyPoint.X) / (bodyPoint.X - adjacentBodyPoint.X)
            If bodyRatio >= 0D AndAlso bodyRatio <= 1D Then
                Dim breakpointOnBody As New cSTR_Point(breakpointX, adjacentBodyPoint.Y + bodyRatio * (bodyPoint.Y - adjacentBodyPoint.Y))
                actualLength = Return_Khoang_Cach(breakpointOnBody, bodyPoint)
                hasReachedBreakpoint = True
            End If
        End If
        For Each point As cSTR_Point In points
            If Not hasReachedBreakpoint AndAlso Math.Abs(point.X - previousPoint.X) > 0.001D Then
                Dim ratio As Decimal = (breakpointX - previousPoint.X) / (point.X - previousPoint.X)
                If ratio >= 0D AndAlso ratio <= 1D Then
                    previousPoint = New cSTR_Point(breakpointX, previousPoint.Y + ratio * (point.Y - previousPoint.Y))
                    hasReachedBreakpoint = True
                End If
            End If
            If hasReachedBreakpoint Then
                actualLength += Return_Khoang_Cach(previousPoint, point)
            End If
            previousPoint = point
        Next
        If Not hasReachedBreakpoint Then
            Return -1D
        End If
        Return actualLength
    End Function

    ''' <summary>
    ''' Kiểm tra điểm neo trong giới hạn miền bê tông đã xác minh, trừ abv hai đầu; cùng giới hạn với bộ dựng tuyến và không dịch breakpoint.
    ''' </summary>
    Private Sub RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Validate_Horizontal_Limit(profile As cSTR_RCB_Segment, points As List(Of cSTR_Point), cover As Decimal, anchorageLength As Decimal, barId As Integer)
        Dim beamSegments As List(Of cSTR_RCB_Segment) = List_Segment_Top.Where(Function(segment) segment.region_id = profile.region_id).ToList()
        If beamSegments.Count = 0 Then
            Return
        End If
        Dim minimumX As Decimal
        Dim maximumX As Decimal
        RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Horizontal_Limits(profile, cover, minimumX, maximumX)
        minimumX += cover
        maximumX -= cover
        If points.Any(Function(point) point.X < minimumX - 0.001D OrElse point.X > maximumX + 0.001D) Then
            Throw New InvalidOperationException($"Thanh thép {barId}: không đủ chiều dài trong nhịp để bố trí neo tại điểm nhấn bằng {anchorageLength} mm.")
        End If
    End Sub

    ''' <summary>
    ''' Lấy loại nhấn dầm theo region của đoạn profile.
    ''' </summary>
    Private Function RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Try_Get_Beam_Type(segment As cSTR_RCB_Segment, ByRef beamType As ENUM_TYPE_NHANTHEP) As Boolean
        If segment Is Nothing OrElse SYS_ConfigBeam Is Nothing OrElse SYS_ConfigBeam.List_Beam Is Nothing Then
            Return False
        End If
        Dim beam As cSTR_RCB_BEAM = SYS_ConfigBeam.List_Beam.FirstOrDefault(Function(item) item IsNot Nothing AndAlso item.id = segment.region_id)
        If beam Is Nothing Then
            Return False
        End If
        beamType = beam.Type_Beam
        Return True
    End Function

#End Region

#Region "05 - Can hang dau neo va bu lam tron"

    ''' <summary>
    ''' Căn các neo tự động cùng breakpoint, phía neo, đường kính và hệ số; thử làm tròn trên bản sao và bù đồng bộ nhóm khi đầu đối diện không dùng được. Không sửa đầu nhập tay, đường nguồn hoặc tổng chiều dài khi thử phương án.
    ''' </summary>
    Friend Sub RCB_Render_Ex_Prepare_Profile_Alignment(bars As List(Of cSTR_Beam_Bar_Info), automaticHooksByBar As Dictionary(Of Integer, List(Of cSTR_Point)), isTop As Boolean)
        Dim anchors As New List(Of cSTR_RCB_ProfileAnchorAlignment)
        Dim profiles As List(Of cSTR_RCB_Segment) = List_Segment_Bottom
        If isTop Then
            profiles = List_Segment_Top
        End If
        For Each rendered As cSTR_Beam_Bar_Rendered_Info In List_Beam_Rebar_Rendered.OrderBy(Function(item) item.bar_id)
            Dim bar As cSTR_Beam_Bar_Info = bars.FirstOrDefault(Function(item) item.id = rendered.bar_id)
            If bar Is Nothing Then
                Continue For
            End If
            Dim originalHooks As List(Of cSTR_Point) = Nothing
            automaticHooksByBar.TryGetValue(bar.id, originalHooks)
            Dim pieces As List(Of cSTR_Beam_Bar_Rendered_Segment) = rendered.Segment_List.Where(Function(piece) piece.Point_List IsNot Nothing AndAlso piece.Point_List.Count >= 2).ToList()
            For pieceIndex As Integer = 0 To pieces.Count - 1
                Dim piece As cSTR_Beam_Bar_Rendered_Segment = pieces(pieceIndex)
                Dim editedAnchors As cSTR_Beam_Bar_Piece_Anchors = Nothing
                If bar.PieceAnchors IsNot Nothing AndAlso bar.PieceAnchors.TryGetValue(pieceIndex, editedAnchors) AndAlso editedAnchors IsNot Nothing Then
                    piece.HasManualPieceStart = editedAnchors.Start IsNot Nothing AndAlso editedAnchors.Start.AnchorByManual
                    piece.HasManualPieceEnd = editedAnchors.Finish IsNot Nothing AndAlso editedAnchors.Finish.AnchorByManual
                End If
                piece.AlignedStartAnchorage = 0D
                piece.AlignedEndAnchorage = 0D
                piece.UseStartBoundaryAnchorage = False
                piece.UseEndBoundaryAnchorage = False
                Dim hasStartHook As Boolean = pieceIndex = 0 AndAlso RCB_Render_Ex_Matches_Automatic_M_Hook(piece.Point_List, originalHooks, True)
                Dim hasEndHook As Boolean = pieceIndex = pieces.Count - 1 AndAlso RCB_Render_Ex_Matches_Automatic_M_Hook(piece.Point_List, originalHooks, False)
                Dim cover As Decimal = RCB_Render_Ex_Anchor_Get_Layer_Cover(bar)
                Dim coveredPoints As List(Of cSTR_Point) = Nothing
                For Each isStart As Boolean In New Boolean() {True, False}
                    If If(isStart, piece.HasManualPieceStart, piece.HasManualPieceEnd) Then Continue For
                    If isStart AndAlso piece.ConcreteStartSupportIndex >= 0 Then
                        Continue For
                    End If
                    If Not isStart AndAlso piece.ConcreteEndSupportIndex >= 0 Then
                        Continue For
                    End If
                    Dim bodyIndex As Integer = piece.Point_List.Count - 1
                    Dim adjacentIndex As Integer = bodyIndex - 1
                    Dim manualEndpoint As Boolean = pieceIndex = pieces.Count - 1 AndAlso bar.ENode.AnchorByManual
                    If isStart Then
                        bodyIndex = 0
                        If hasStartHook Then
                            bodyIndex = 1
                        End If
                        adjacentIndex = bodyIndex + 1
                        manualEndpoint = pieceIndex = 0 AndAlso bar.SNode.AnchorByManual
                    ElseIf hasEndHook Then
                        bodyIndex -= 1
                        adjacentIndex = bodyIndex - 1
                    End If
                    If manualEndpoint Then
                        Continue For
                    End If
                    Dim profile As cSTR_RCB_Segment = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Find_Profile(profiles, piece.Point_List(bodyIndex), isTop)
                    If profile Is Nothing Then
                        Continue For
                    End If
                    If coveredPoints Is Nothing Then
                        coveredPoints = RCB_Render_Ex_Offset_Rebar_Piece(piece.Point_List, -cover, isTop, bar.id, originalHooks, hasStartHook, hasEndHook)
                    End If
                    Dim item As New cSTR_RCB_ProfileAnchorAlignment
                    item.Bar = bar
                    item.Piece = piece
                    item.OriginalHooks = originalHooks
                    item.IsFirstPiece = pieceIndex = 0
                    item.IsLastPiece = pieceIndex = pieces.Count - 1
                    item.Profile = profile
                    item.SourcePoint = piece.Point_List(bodyIndex)
                    item.BodyPoint = coveredPoints(bodyIndex)
                    item.AdjacentPoint = coveredPoints(adjacentIndex)
                    item.Cover = cover
                    item.IsTop = isTop
                    item.IsStart = isStart
                    item.RequiredLength = SYS_Config_Settings.Anchor.ProfileFactor * bar.Info.Fi
                    anchors.Add(item)
                Next
            Next
        Next
        Dim groups = anchors.GroupBy(Function(item) New With {Key .Profile = item.Profile, Key .IsStart = item.IsStart, Key .Diameter = item.Bar.Info.Fi, Key .RequiredLength = item.RequiredLength})
        Dim alignedGroups As New List(Of List(Of cSTR_RCB_ProfileAnchorAlignment))
        For Each group In groups
            If group.Select(Function(item) item.Bar.id).Distinct().Count() < 2 Then
                Continue For
            End If
            Dim alignedGroup As List(Of cSTR_RCB_ProfileAnchorAlignment) = group.ToList()
            RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Align_Group(alignedGroup)
            alignedGroups.Add(alignedGroup)
        Next
        RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Round_Groups(alignedGroups)
    End Sub

    ''' <summary>
    ''' Ưu tiên căn nhóm bằng tuyến đang chọn; nếu thiếu chỗ mới thử tuyến biên cho cả nhóm. Dùng hướng chân cuối chung để căn neo đã bẻ, khôi phục chiều dài và lựa chọn tuyến khi thử thất bại.
    ''' </summary>
    Private Sub RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Align_Group(group As List(Of cSTR_RCB_ProfileAnchorAlignment), Optional anchorToExtend As cSTR_RCB_ProfileAnchorAlignment = Nothing, Optional extension As Decimal = 0D)
        Dim previousLengths As List(Of Decimal) = group.Select(Function(item) item.AlignedLength).ToList()
        Dim previousRoutes As List(Of Boolean) = group.Select(Function(item) item.UseBoundaryRoute).ToList()
        Dim accepted As Boolean = False
        Try
            Try
                RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Align_Group_Ex_Apply_Route(group, anchorToExtend, extension)
            Catch ex As InvalidOperationException
                If group.All(Function(item) item.UseBoundaryRoute) Then
                    Throw
                End If
                RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Restore_Lengths(group, previousLengths, previousRoutes)
                For Each item As cSTR_RCB_ProfileAnchorAlignment In group
                    item.UseBoundaryRoute = True
                Next
                RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Align_Group_Ex_Apply_Route(group, anchorToExtend, extension)
            End Try
            accepted = True
        Finally
            If Not accepted Then
                RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Restore_Lengths(group, previousLengths, previousRoutes)
            End If
        End Try
    End Sub

    ''' <summary>
    ''' Thử một lựa chọn tuyến thống nhất cho nhóm, tăng neo tới mặt phẳng chung và chỉ ghi cache khi mọi thanh hợp lệ; bên gọi khôi phục cả chiều dài và lựa chọn tuyến nếu thất bại.
    ''' </summary>
    Private Sub RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Align_Group_Ex_Apply_Route(group As List(Of cSTR_RCB_ProfileAnchorAlignment), anchorToExtend As cSTR_RCB_ProfileAnchorAlignment, extension As Decimal)
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        Dim direction As cSTR_Point = Nothing
        Dim targetProjection As Decimal = Decimal.MinValue
        For Each item As cSTR_RCB_ProfileAnchorAlignment In group
            Dim minimumLength As Decimal = item.RequiredLength
            If anchorToExtend IsNot Nothing Then
                minimumLength = Math.Max(minimumLength, item.AlignedLength)
                If item Is anchorToExtend Then
                    minimumLength += extension
                End If
            End If
            item.AlignedLength = minimumLength
            item.AnchorPoints = RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Create_Anchor(item, minimumLength)
            Dim firstLegStart As cSTR_Point = item.AnchorPoints(0)
            Dim firstLegEnd As cSTR_Point = item.AnchorPoints(1)
            Dim tip As cSTR_Point = item.AnchorPoints.Last()
            Dim legLength As Decimal = Return_Khoang_Cach(firstLegStart, firstLegEnd)
            If legLength <= 0.001D Then
                msg_error.Add($"Thanh thép {item.Bar.id}: chân neo quá ngắn để xác định hướng căn hàng.")
                Continue For
            End If
            Dim currentDirection As New cSTR_Point((firstLegEnd.X - firstLegStart.X) / legLength, (firstLegEnd.Y - firstLegStart.Y) / legLength)
            If direction Is Nothing Then
                direction = currentDirection
            ElseIf Not direction.Check_Equals(currentDirection, 0.000001D) Then
                msg_error.Add($"Thanh thép {item.Bar.id}: biên bê tông làm các đầu neo cùng breakpoint khác hướng, không thể căn hàng bằng cách tăng chân neo cuối.")
                Continue For
            End If
            targetProjection = Math.Max(targetProjection, tip.X * direction.X + tip.Y * direction.Y)
        Next
        If msg_error.Count > 0 Then
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        Dim terminalDirection As cSTR_Point = Nothing
        Dim sameTerminalDirection As Boolean = True
        For Each item As cSTR_RCB_ProfileAnchorAlignment In group
            Dim tip As cSTR_Point = item.AnchorPoints.Last()
            Dim previousPoint As cSTR_Point = item.AnchorPoints(item.AnchorPoints.Count - 2)
            Dim terminalLength As Decimal = Return_Khoang_Cach(previousPoint, tip)
            If terminalLength <= 0.001D Then
                sameTerminalDirection = False
                Exit For
            End If
            Dim currentDirection As New cSTR_Point((tip.X - previousPoint.X) / terminalLength, (tip.Y - previousPoint.Y) / terminalLength)
            If terminalDirection Is Nothing Then
                terminalDirection = currentDirection
            ElseIf Not terminalDirection.Check_Equals(currentDirection, 0.000001D) Then
                sameTerminalDirection = False
                Exit For
            End If
        Next
        If sameTerminalDirection AndAlso terminalDirection IsNot Nothing Then
            direction = terminalDirection
            targetProjection = group.Max(Function(item) item.AnchorPoints.Last().X * direction.X + item.AnchorPoints.Last().Y * direction.Y)
        End If
        For Each item As cSTR_RCB_ProfileAnchorAlignment In group
            Dim alignedAnchor As List(Of cSTR_Point) = item.AnchorPoints
            Dim aligned As Boolean = False
            For attempt As Integer = 0 To 16
                Dim alignedTip As cSTR_Point = alignedAnchor.Last()
                Dim alignedProjection As Decimal = alignedTip.X * direction.X + alignedTip.Y * direction.Y
                Dim remainingProjection As Decimal = targetProjection - alignedProjection
                If Math.Abs(remainingProjection) <= 0.001D Then
                    aligned = True
                    Exit For
                End If
                Dim previousPoint As cSTR_Point = alignedAnchor(alignedAnchor.Count - 2)
                Dim lastLegLength As Decimal = Return_Khoang_Cach(previousPoint, alignedTip)
                If lastLegLength <= 0.001D Then
                    Exit For
                End If
                Dim projectedDirection As Decimal = ((alignedTip.X - previousPoint.X) * direction.X + (alignedTip.Y - previousPoint.Y) * direction.Y) / lastLegLength
                If remainingProjection < 0D OrElse projectedDirection <= 0.000001D Then
                    Exit For
                End If
                item.AlignedLength += remainingProjection / projectedDirection
                alignedAnchor = RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Create_Anchor(item, item.AlignedLength)
            Next
            If Not aligned Then
                msg_error.Add($"Thanh thép {item.Bar.id}: không đủ chỗ để căn đầu neo tại breakpoint mà vẫn giữ lớp bảo vệ.")
            End If
            item.AnchorPoints = alignedAnchor
        Next
        If msg_error.Count > 0 Then
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        For Each item As cSTR_RCB_ProfileAnchorAlignment In group
            If item.IsStart Then
                item.Piece.AlignedStartAnchorage = item.AlignedLength
                item.Piece.UseStartBoundaryAnchorage = item.UseBoundaryRoute
            Else
                item.Piece.AlignedEndAnchorage = item.AlignedLength
                item.Piece.UseEndBoundaryAnchorage = item.UseBoundaryRoute
            End If
        Next
    End Sub

    ''' <summary>
    ''' Kiểm tra đồng thời mọi mảnh thuộc nhóm neo trước bước render; ưu tiên giữ nhóm cũ nếu đầu tự do bù được. Khi không có nghiệm, khôi phục neo đã căn hàng để bước dựng mảnh tiếp tục kiểm tra hình thực.
    ''' </summary>
    Private Sub RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Round_Groups(groups As List(Of List(Of cSTR_RCB_ProfileAnchorAlignment)))
        If groups.Count = 0 Then
            Return
        End If
        Dim anchors As List(Of cSTR_RCB_ProfileAnchorAlignment) = groups.SelectMany(Function(group) group).ToList()
        Dim pieceGroups = anchors.GroupBy(Function(item) item.Piece)
        Dim uniquePieces = pieceGroups.Select(Function(group) group.First())
        Dim pieces As List(Of cSTR_RCB_ProfileAnchorAlignment) = uniquePieces.OrderBy(Function(item) item.Bar.id).ThenBy(Function(item) item.Piece.id).ToList()
        Dim originalLengths As List(Of Decimal) = anchors.Select(Function(item) item.AlignedLength).ToList()
        Dim originalRoutes As List(Of Boolean) = anchors.Select(Function(item) item.UseBoundaryRoute).ToList()
        Dim changedGroups As New HashSet(Of List(Of cSTR_RCB_ProfileAnchorAlignment))
        Dim attempts As Integer = 0
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        Dim succeeded As Boolean = False
        Try
            succeeded = RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Try_Round_Groups(groups, pieces, changedGroups, attempts, msg_error)
        Finally
            If Not succeeded Then
                RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Restore_Lengths(anchors, originalLengths, originalRoutes)
            End If
        End Try
    End Sub

    ''' <summary>
    ''' Thử bù ở nhóm cuối rồi nhóm đầu của mảnh chưa làm tròn được, kiểm tra lại tất cả mảnh liên quan và quay lui nếu ảnh hưởng nhóm khác. Mỗi nhóm chỉ được chọn một lần trên một nhánh để không đẩy neo tăng vô hạn.
    ''' </summary>
    Private Function RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Try_Round_Groups(groups As List(Of List(Of cSTR_RCB_ProfileAnchorAlignment)), pieces As List(Of cSTR_RCB_ProfileAnchorAlignment), changedGroups As HashSet(Of List(Of cSTR_RCB_ProfileAnchorAlignment)), ByRef attempts As Integer, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        attempts += 1
        If attempts > 256 Then
            msg_error.Add("Đã đạt giới hạn thử phối hợp nhóm neo; chưa tìm được phương án hợp lệ.")
            Return False
        End If
        Dim failedPiece As cSTR_RCB_ProfileAnchorAlignment = Nothing
        Dim extension As Decimal = 0D
        For Each item As cSTR_RCB_ProfileAnchorAlignment In pieces
            If Not RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Try_Piece(item, extension, msg_error) Then
                failedPiece = item
                Exit For
            End If
        Next
        If failedPiece Is Nothing Then
            Return True
        End If
        If extension <= 0.001D Then
            Return False
        End If
        Dim candidateGroups = groups.Where(Function(group) Not changedGroups.Contains(group) AndAlso group.Any(Function(item) item.Piece Is failedPiece.Piece)).ToList()
        candidateGroups = candidateGroups.OrderBy(Function(group) group.First(Function(item) item.Piece Is failedPiece.Piece).IsStart).ToList()
        For Each group As List(Of cSTR_RCB_ProfileAnchorAlignment) In candidateGroups
            Dim anchorToExtend As cSTR_RCB_ProfileAnchorAlignment = group.First(Function(item) item.Piece Is failedPiece.Piece)
            Dim previousLengths As List(Of Decimal) = group.Select(Function(item) item.AlignedLength).ToList()
            Dim previousRoutes As List(Of Boolean) = group.Select(Function(item) item.UseBoundaryRoute).ToList()
            Dim candidateErrors As New List(Of String)
            candidateErrors.Clear()
            Dim accepted As Boolean = False
            Try
                RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Align_Group(group, anchorToExtend, extension)
                changedGroups.Add(group)
                accepted = RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Try_Round_Groups(groups, pieces, changedGroups, attempts, candidateErrors)
                If accepted Then
                    Return True
                End If
            Catch ex As InvalidOperationException
                candidateErrors.Add(ex.Message)
            Finally
                changedGroups.Remove(group)
                If Not accepted Then
                    RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Restore_Lengths(group, previousLengths, previousRoutes)
                End If
            End Try
            For Each message As String In candidateErrors
                If Not msg_error.Contains(message) Then
                    msg_error.Add(message)
                End If
            Next
        Next
        Return False
    End Function

    ''' <summary>
    ''' Dựng thử một mảnh bằng đúng bộ offset, neo, làm tròn và kiểm tra móc hiện có trên bản sao. Trả phần bù còn thiếu khi bước làm tròn thất bại; không cộng vào tổng thanh nguồn hay đổi điểm nguồn.
    ''' </summary>
    Private Function RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Try_Piece(item As cSTR_RCB_ProfileAnchorAlignment, ByRef extension As Decimal, msg_error As List(Of String)) As Boolean
        extension = 0D
        msg_error.Clear()
        Dim sourceBar As cSTR_Beam_Bar_Info = item.Bar
        Dim trialBar As New cSTR_Beam_Bar_Info With {
            .id = sourceBar.id,
            .Info = sourceBar.Info,
            .Layer_ID = sourceBar.Layer_ID,
            .Loc_ID = sourceBar.Loc_ID,
            .SNode = sourceBar.SNode,
            .ENode = sourceBar.ENode,
            .Cut_Rebar = sourceBar.Cut_Rebar
        }
        Dim trialPiece As New cSTR_Beam_Bar_Rendered_Segment With {
            .id = item.Piece.id,
            .Point_List = item.Piece.Point_List.Select(Function(point) New cSTR_Point(point.X, point.Y)).ToList(),
            .AlignedStartAnchorage = item.Piece.AlignedStartAnchorage,
            .AlignedEndAnchorage = item.Piece.AlignedEndAnchorage,
            .UseStartBoundaryAnchorage = item.Piece.UseStartBoundaryAnchorage,
            .UseEndBoundaryAnchorage = item.Piece.UseEndBoundaryAnchorage,
            .ConcreteStartSupportIndex = item.Piece.ConcreteStartSupportIndex,
            .ConcreteEndSupportIndex = item.Piece.ConcreteEndSupportIndex,
            .IsLastEndpointLimited = item.Piece.IsLastEndpointLimited,
            .KeepSelectedSupportEnds = item.Piece.KeepSelectedSupportEnds,
            .HasManualPieceStart = item.Piece.HasManualPieceStart,
            .HasManualPieceEnd = item.Piece.HasManualPieceEnd
        }
        Dim roundingSucceeded As Boolean = False
        Try
            Dim hasStartHook As Boolean = item.IsFirstPiece AndAlso RCB_Render_Ex_Matches_Automatic_M_Hook(trialPiece.Point_List, item.OriginalHooks, True)
            Dim hasEndHook As Boolean = item.IsLastPiece AndAlso RCB_Render_Ex_Matches_Automatic_M_Hook(trialPiece.Point_List, item.OriginalHooks, False)
            Dim points As List(Of cSTR_Point) = RCB_Render_Ex_Offset_Rebar_Piece(trialPiece.Point_List, -item.Cover, item.IsTop, trialBar.id, item.OriginalHooks, hasStartHook, hasEndHook, trialPiece.KeepSelectedSupportEnds)
            Dim roundingCandidates As New List(Of Func(Of Decimal, List(Of cSTR_Point)))
            Dim hasProfileAnchorage As Boolean = RCB_Render_Ex_Apply_Profile_Anchorage(trialBar, trialPiece, points, item.IsTop, hasStartHook, hasEndHook, item.IsFirstPiece, item.IsLastPiece, roundingCandidates)
            Dim hasConcreteAnchorage As Boolean = Apply_Concrete_Support_Anchorage(trialBar, trialPiece, points, item.IsTop, hasStartHook, hasEndHook, roundingCandidates)
            hasProfileAnchorage = hasProfileAnchorage OrElse hasConcreteAnchorage
            hasProfileAnchorage = RCB_Render_Ex_Prepare_Anchorage_Rounding(trialBar, trialPiece, points, hasStartHook, hasEndHook, item.IsFirstPiece, item.IsLastPiece, hasProfileAnchorage, roundingCandidates)
            clsRCB_RebarLength.Process_Piece(trialBar, trialPiece, points, SYS_Config_Settings.RebarLength, hasStartHook, hasEndHook, hasProfileAnchorage, roundingCandidates, requireRoundedLength:=True)
            RCB_Render_Ex_Validate_Type1_Recess_Cover(trialBar, points, hasStartHook, hasEndHook)
            roundingSucceeded = True
            RCB_Render_Ex_Normalize_Automatic_M_Hook_Length(points, hasStartHook, hasEndHook)
            RCB_Render_Ex_Validate_Automatic_M_Joints(points, hasStartHook, hasEndHook, trialBar.id)
            Return True
        Catch ex As InvalidOperationException
            If Not roundingSucceeded AndAlso trialPiece.Length_ORG > 0D Then
                extension = trialPiece.Length_ORG.KCS_Round_withStep(50) - trialPiece.Length_ORG
            End If
            msg_error.Add(ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Khôi phục chiều dài và lựa chọn tuyến neo của ứng viên cùng cache mảnh sau nhánh không hợp lệ; không thay đổi điểm hoặc tổng chiều dài thanh đã nhận.
    ''' </summary>
    Private Sub RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Restore_Lengths(anchors As List(Of cSTR_RCB_ProfileAnchorAlignment), lengths As List(Of Decimal), routes As List(Of Boolean))
        For index As Integer = 0 To anchors.Count - 1
            Dim item As cSTR_RCB_ProfileAnchorAlignment = anchors(index)
            item.AlignedLength = lengths(index)
            item.UseBoundaryRoute = routes(index)
            If item.IsStart Then
                item.Piece.AlignedStartAnchorage = item.AlignedLength
                item.Piece.UseStartBoundaryAnchorage = item.UseBoundaryRoute
            Else
                item.Piece.AlignedEndAnchorage = item.AlignedLength
                item.Piece.UseEndBoundaryAnchorage = item.UseBoundaryRoute
            End If
        Next
    End Sub

    ''' <summary>
    ''' Dùng nguyên bộ dựng neo breakpoint trên điểm thân sao chép để thử chiều dài căn hàng; trả cả điểm nối thân và neo theo chiều đi ra ngoài, không thay đổi mảnh nguồn.
    ''' </summary>
    Private Function RCB_Render_Ex_Prepare_Profile_Alignment_Ex_Create_Anchor(item As cSTR_RCB_ProfileAnchorAlignment, length As Decimal) As List(Of cSTR_Point)
        Dim body As New cSTR_Point(item.BodyPoint.X, item.BodyPoint.Y)
        Dim horizontalDirection As Decimal = 1D
        If item.IsStart Then
            horizontalDirection = -1D
        End If
        Dim preserve As Boolean = False
        Dim result As List(Of cSTR_Point) = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Create_Endpoint(item.Profile, item.SourcePoint, body, item.AdjacentPoint, length, item.Cover, item.IsTop, horizontalDirection, item.Bar.id, preserve, item.UseBoundaryRoute)
        result.Insert(0, body)
        Return result
    End Function

#End Region

#Region "06 - Tach thep tai diem nhan"

    ''' <summary>
    ''' Chia thân thép tại profile trên/dưới; không tạo mảnh vật lý chỉ gồm cặp mũi móc M tự động khi đầu hoặc cuối trùng breakpoint. Neo tại đó do bộ dựng neo của mảnh có thân xử lý; giữ đoạn ngắn và neo thủ công không trùng cặp móc đã xác minh.
    ''' </summary>
    Function RCB_Render_Ex_Xu_Ly_Nhan_Thep(BarPoint_List As List(Of cSTR_Beam_Bar_Point), Optional isTop As Boolean = True, Optional automaticHooks As List(Of cSTR_Point) = Nothing) As List(Of cSTR_Beam_Bar_Rendered_Segment)
        Dim Result As New List(Of cSTR_Beam_Bar_Rendered_Segment)
        If BarPoint_List Is Nothing OrElse BarPoint_List.Count < 2 Then
            Return Result
        End If

        Dim CurrentPoint_List As New List(Of cSTR_Point)
        Dim startCutFace As Decimal? = Nothing
        Dim i As Integer = 0
        While i < BarPoint_List.Count
            Dim CurrentPoint = BarPoint_List(i)

            If CurrentPoint_List.Count = 0 Then
                CurrentPoint_List.Add(CurrentPoint.Point)
            ElseIf Return_Khoang_Cach(CurrentPoint_List.Last, CurrentPoint.Point) > 0 Then
                CurrentPoint_List.Add(CurrentPoint.Point)
            End If

            If CurrentPoint.Segment Is Nothing Then
                i += 1
                Continue While
            End If

            If CurrentPoint.Segment.Profile Is Nothing Then
                i += 1
                Continue While
            End If

            If Return_Khoang_Cach(CurrentPoint.Point, CurrentPoint.Segment.StartPoint) < 0.001 Then

                Dim LeftPoint_List As New List(Of cSTR_Point)(CurrentPoint_List)
                LeftPoint_List(LeftPoint_List.Count - 1) = CurrentPoint.Segment.StartPoint

                Dim onlyStartDisplayHook As Boolean = Result.Count = 0 AndAlso LeftPoint_List.Count = 2 AndAlso RCB_Render_Ex_Matches_Automatic_M_Hook(LeftPoint_List, automaticHooks, True)
                If Not onlyStartDisplayHook Then
                    Dim xobject As New cSTR_Beam_Bar_Rendered_Segment
                    xobject.id = Result.Count + 1
                    xobject.Point_List = LeftPoint_List
                    xobject.StartCutFaceX = startCutFace
                    xobject.EndCutFaceX = CurrentPoint.Segment.StartPoint.X
                    Result.Add(xobject)
                End If

                While i < BarPoint_List.Count
                    If Return_Khoang_Cach(BarPoint_List(i).Point, CurrentPoint.Segment.EndPoint) < 0.001 Then
                        Exit While
                    End If
                    i += 1
                End While

                CurrentPoint_List.Clear()
                startCutFace = CurrentPoint.Segment.EndPoint.X
                Dim RightPoint_List As New List(Of cSTR_Point)
                RightPoint_List.Add(CurrentPoint.Segment.EndPoint)
                RightPoint_List.Add(BarPoint_List.Last.Point)
                CurrentPoint_List.Add(CurrentPoint.Segment.EndPoint)
            End If
            i += 1
        End While

        If CurrentPoint_List.Count >= 2 Then
            Dim onlyEndDisplayHook As Boolean = CurrentPoint_List.Count = 2 AndAlso RCB_Render_Ex_Matches_Automatic_M_Hook(CurrentPoint_List, automaticHooks, False)
            If Not onlyEndDisplayHook Then
                Dim xobject As New cSTR_Beam_Bar_Rendered_Segment
                xobject.id = Result.Count + 1
                xobject.Point_List = CurrentPoint_List
                xobject.StartCutFaceX = startCutFace
                Result.Add(xobject)
            End If
        End If
        If automaticHooks IsNot Nothing AndAlso Not Result.Any(Function(piece) piece.Point_List.Count >= 2) Then
            Dim msg_error As New List(Of String)
            msg_error.Clear()
            msg_error.Add("Thanh thép M không còn đoạn thân tại breakpoint; không thể dùng móc hiển thị làm một mảnh thép riêng.")
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        If isTop Then
            RCB_Render_Ex_Xu_Ly_Cat_Dau_Duoi_Top(Result)
        Else
            RCB_Render_Ex_Xu_Ly_Cat_Dau_Duoi_Bottom(Result)
        End If

        Return Result
    End Function

#End Region

#Region "07 - Moc nhan legacy tren va duoi"

    ''' <summary>
    ''' Tạo điểm neo cho đầu và cuối từng đoạn thép trên từ đường điểm gốc, rồi chèn các điểm neo tìm được vào Point_List của chính các đoạn kết quả.
    ''' </summary>
    Private Sub RCB_Render_Ex_Xu_Ly_Cat_Dau_Duoi_Top(Result As List(Of cSTR_Beam_Bar_Rendered_Segment))
        For Each Segment In Result
            If Segment.Point_List.Count < 2 Then
                Continue For
            End If
            Dim OriginalPoint_List = New List(Of cSTR_Point)(Segment.Point_List)
            Dim IsFirstHookLimited As Boolean
            Dim FirstHook As List(Of cSTR_Point) = RCB_Render_Ex_Create_Hook_Point_List_Top(OriginalPoint_List, OriginalPoint_List.First, IsFirstHookLimited)
            If FirstHook IsNot Nothing Then
                Segment.Point_List.InsertRange(0, FirstHook)
            End If
            Dim IsLastHookLimited As Boolean
            Dim LastHook As List(Of cSTR_Point) = RCB_Render_Ex_Create_Hook_Point_List_Top(OriginalPoint_List, OriginalPoint_List.Last, IsLastHookLimited)
            If LastHook IsNot Nothing Then
                Segment.Point_List.AddRange(LastHook)
                Segment.IsLastEndpointLimited = IsLastHookLimited
            End If
        Next
    End Sub

    ''' <summary>
    ''' Tìm profile trên có độ nhấn lớn hơn 50 chứa điểm cắt rồi chọn neo đứng hoặc xiên; không thêm neo 900 cho đầu nằm trên profile nhỏ đang nối liên tục.
    ''' </summary>
    Private Function RCB_Render_Ex_Create_Hook_Point_List_Top(RebarPoint_List As List(Of cSTR_Point), CutPoint As cSTR_Point, ByRef IsEndpointLimited As Boolean) As List(Of cSTR_Point)
        IsEndpointLimited = False
        If RebarPoint_List Is Nothing OrElse RebarPoint_List.Count < 2 Then
            Return Nothing
        End If
        Dim HitSegment As New cSTR_RCB_Segment
        HitSegment = List_Segment_Top.FirstOrDefault(Function(x) x.Profile IsNot Nothing AndAlso Math.Abs(x.Profile.Top) > 0.001D AndAlso Check_Point_In_Line(CutPoint, New cSTR_Line(x.StartPoint, x.EndPoint)))
        If HitSegment Is Nothing Then
            Return Nothing
        End If

        If RCB_Render_Ex_Xu_Ly_Nhan_Thep_Ex_Uses_Profile_Anchorage(HitSegment, True, CutPoint) Then
            Return Nothing
        End If

        If RCB_Render_Ex_IsVerticalSegment(HitSegment) Then
            Return RCB_Render_Ex_Create_Hook_Point_List_Vertical_Top(HitSegment, RebarPoint_List, CutPoint, IsEndpointLimited)
        Else
            Return RCB_Render_Ex_Create_Hook_Point_List_Slope_Top(HitSegment, RebarPoint_List, CutPoint, IsEndpointLimited)
        End If
    End Function

    ''' <summary>
    ''' Chọn gốc và hướng neo của thép trên tại profile đứng. Khi neo chạm lớp thép đáy, bẻ ngang phần chiều dài còn lại về phía nhịp thấp.
    ''' </summary>
    Private Function RCB_Render_Ex_Create_Hook_Point_List_Vertical_Top(HitSegment As cSTR_RCB_Segment, RebarPoint_List As List(Of cSTR_Point), CutPoint As cSTR_Point, ByRef IsEndpointLimited As Boolean) As List(Of cSTR_Point)

        Dim Result As New List(Of cSTR_Point)
        Dim HookLength = RCB_Render_Ex_Get_L_neo()
        IsEndpointLimited = False

        Dim HookBasePoint As New cSTR_Point
        Dim ExtendPoint As New cSTR_Point

        If Return_Khoang_Cach(CutPoint, RebarPoint_List.First) <= Return_Khoang_Cach(CutPoint, RebarPoint_List.Last) Then
            If RCB_Render_Ex_IsSegmentGoUp(HitSegment) Then
                HookBasePoint = HitSegment.EndPoint
                ExtendPoint = New cSTR_Point(HookBasePoint.X, HookBasePoint.Y - HookLength)
            Else
                HookBasePoint = HitSegment.EndPoint
                ExtendPoint = New cSTR_Point(HookBasePoint.X - HookLength, HookBasePoint.Y)
            End If
        Else
            If RCB_Render_Ex_IsSegmentGoUp(HitSegment) Then
                HookBasePoint = HitSegment.StartPoint
                ExtendPoint = New cSTR_Point(HookBasePoint.X + HookLength, HookBasePoint.Y)
            Else
                HookBasePoint = HitSegment.EndPoint
                ExtendPoint = New cSTR_Point(HookBasePoint.X, HookBasePoint.Y - HookLength)
            End If
        End If

        Dim ExtendLine As New cSTR_Line(HookBasePoint, ExtendPoint)
        Dim nearestBottomPoint As cSTR_Point = Nothing
        Dim nearestBottomDistance As Decimal = Decimal.MaxValue
        For Each bottomSegment As cSTR_RCB_Segment In List_Segment_Bottom
            Dim bottomLine As New cSTR_Line(bottomSegment.StartPoint, bottomSegment.EndPoint)
            If Not ExtendLine.Check_GiaoNhau(bottomLine) Then
                Continue For
            End If
            Dim intersectionPoint As cSTR_Point = Return_Giao_Diem_Hai_Doan_Thang(ExtendLine, bottomLine)
            If intersectionPoint Is Nothing Then
                Continue For
            End If
            Dim intersectionDistance As Decimal = Return_Khoang_Cach(HookBasePoint, intersectionPoint)
            If intersectionDistance < nearestBottomDistance Then
                nearestBottomPoint = intersectionPoint
                nearestBottomDistance = intersectionDistance
            End If
        Next

        If nearestBottomPoint IsNot Nothing Then
            Dim BottomBarY As Decimal = nearestBottomPoint.Y + A_BV
            Dim LimitedY As Decimal = BottomBarY + A_BV
            Dim limitedPoint As New cSTR_Point(nearestBottomPoint.X, LimitedY)
            Dim usedLength As Decimal = Return_Khoang_Cach(HookBasePoint, limitedPoint)
            Dim remainingLength As Decimal = Math.Max(0, HookLength - usedLength)
            Dim distanceToFirstPoint As Decimal = Return_Khoang_Cach(CutPoint, RebarPoint_List.First)
            Dim distanceToLastPoint As Decimal = Return_Khoang_Cach(CutPoint, RebarPoint_List.Last)
            Dim cutAtFirstPoint As Boolean = distanceToFirstPoint <= distanceToLastPoint
            Dim horizontalDirection As Decimal = 1
            If cutAtFirstPoint Then
                horizontalDirection = -1
            End If
            Dim horizontalEndpoint As New cSTR_Point(limitedPoint.X + horizontalDirection * remainingLength, limitedPoint.Y)
            If cutAtFirstPoint Then
                Result.Add(horizontalEndpoint)
                Result.Add(limitedPoint)
            Else
                Result.Add(limitedPoint)
                Result.Add(horizontalEndpoint)
            End If
            IsEndpointLimited = True
        Else
            Result.Add(ExtendPoint)
        End If

        Return Result

    End Function

    ''' <summary>
    ''' Tạo hình thanh thép trên tại breakpoint của đoạn thay đổi cao độ: đầu thấp kéo ngang tới breakpoint; đầu cao neo xiên tới lớp thép đáy rồi bẻ ngang phần chiều dài neo còn lại nếu vượt tiết diện.
    ''' </summary>
    Private Function RCB_Render_Ex_Create_Hook_Point_List_Slope_Top(HitSegment As cSTR_RCB_Segment, RebarPoint_List As List(Of cSTR_Point), CutPoint As cSTR_Point, ByRef IsEndpointLimited As Boolean) As List(Of cSTR_Point)
        Return RCB_Render_Ex_Xu_Ly_Nhan_Thep_ex_create_default_slope_top_hook(HitSegment, RebarPoint_List, CutPoint, IsEndpointLimited)
    End Function

    ''' <summary>
    ''' Giữ nguyên quy tắc dựng neo xiên đang dùng cho các loại dầm chưa được tách thuật toán riêng.
    ''' </summary>
    Private Function RCB_Render_Ex_Xu_Ly_Nhan_Thep_ex_create_default_slope_top_hook(HitSegment As cSTR_RCB_Segment, RebarPoint_List As List(Of cSTR_Point), CutPoint As cSTR_Point, ByRef IsEndpointLimited As Boolean) As List(Of cSTR_Point)
        If RebarPoint_List Is Nothing OrElse RebarPoint_List.Count < 2 Then
            Return Nothing
        End If
        IsEndpointLimited = False
        Dim highPoint As cSTR_Point = HitSegment.StartPoint
        Dim lowPoint As cSTR_Point = HitSegment.EndPoint
        If HitSegment.EndPoint.Y > HitSegment.StartPoint.Y Then
            highPoint = HitSegment.EndPoint
            lowPoint = HitSegment.StartPoint
        End If
        If CutPoint.Check_Equals(lowPoint) Then
            Dim projectedBreakpoint As New cSTR_Point(highPoint.X, lowPoint.Y)
            Return New List(Of cSTR_Point) From {projectedBreakpoint}
        End If
        If CutPoint.Check_Equals(highPoint) Then
            Dim anchorageLength As Decimal = RCB_Render_Ex_Get_L_neo()
            Dim extendToRight As Boolean = lowPoint.X > highPoint.X
            Return RCB_Render_Ex_Create_Hook_By_Bottom(highPoint, lowPoint, anchorageLength, extendToRight, IsEndpointLimited)
        End If
        Return Nothing
    End Function

    ''' <summary>
    ''' Tạo neo ngang nếu điểm kéo dài còn nằm trong vùng dầm; nếu vượt vùng, kéo theo hướng biên và tìm giao gần nhất với biên dưới. Dịch điểm giao qua lớp thép dưới và thêm một khoảng bảo vệ, nối phần chiều dài neo còn lại theo phương ngang và trả điểm theo thứ tự X khi có đoạn nối.
    ''' </summary>
    Private Function RCB_Render_Ex_Create_Hook_By_Bottom(HookBasePoint As cSTR_Point, SegmentDirectionPoint As cSTR_Point, HookLength As Decimal, ExtendToRight As Boolean, ByRef IsEndpointLimited As Boolean) As List(Of cSTR_Point)

        Dim Result As New List(Of cSTR_Point)
        IsEndpointLimited = False

        Dim HorizontalPoint As New cSTR_Point

        If ExtendToRight Then
            HorizontalPoint = New cSTR_Point(HookBasePoint.X + HookLength, HookBasePoint.Y)
        Else
            HorizontalPoint = New cSTR_Point(HookBasePoint.X - HookLength, HookBasePoint.Y)
        End If

        If List_Region_Beam.Any(Function(x) Check_Point_in_Region(HorizontalPoint, x, False)) Then
            Result.Add(HorizontalPoint)
            Return Result
        End If

        Dim AnchoragePoint As cSTR_Point = RCB_Render_Ex_Offset_Point_By_Direction(HookBasePoint, SegmentDirectionPoint, HookLength)
        Dim IntersectionSearchLength As Decimal = HookLength
        For Each BottomSegment As cSTR_RCB_Segment In List_Segment_Bottom
            Dim DistanceToStartPoint As Decimal = Return_Khoang_Cach(HookBasePoint, BottomSegment.StartPoint)
            Dim DistanceToEndPoint As Decimal = Return_Khoang_Cach(HookBasePoint, BottomSegment.EndPoint)
            IntersectionSearchLength = Math.Max(IntersectionSearchLength, DistanceToStartPoint + HookLength)
            IntersectionSearchLength = Math.Max(IntersectionSearchLength, DistanceToEndPoint + HookLength)
        Next

        Dim IntersectionSearchPoint As cSTR_Point = RCB_Render_Ex_Offset_Point_By_Direction(HookBasePoint, SegmentDirectionPoint, IntersectionSearchLength)
        Dim IntersectionSearchLine As New cSTR_Line(HookBasePoint, IntersectionSearchPoint)

        Dim HitBottomSegment As cSTR_RCB_Segment = Nothing
        Dim IntersectPoint As cSTR_Point = Nothing
        Dim MinDistance As Decimal = Decimal.MaxValue

        For Each BottomSegment In List_Segment_Bottom
            Dim BottomLine As New cSTR_Line(BottomSegment.StartPoint, BottomSegment.EndPoint)
            If Not IntersectionSearchLine.Check_GiaoNhau(BottomLine) Then
                Continue For
            End If
            Dim CurrentIntersectPoint = Return_Giao_Diem_Hai_Doan_Thang(IntersectionSearchLine, BottomLine)
            If CurrentIntersectPoint Is Nothing Then
                Continue For
            End If
            Dim CurrentDistance = Return_Khoang_Cach(HookBasePoint, CurrentIntersectPoint)

            If CurrentDistance < MinDistance Then
                MinDistance = CurrentDistance
                HitBottomSegment = BottomSegment
                Dim BottomBarY As Decimal = CurrentIntersectPoint.Y + A_BV
                Dim LimitedY As Decimal = BottomBarY + A_BV
                IntersectPoint = New cSTR_Point(CurrentIntersectPoint.X, LimitedY)
            End If
        Next

        If HitBottomSegment Is Nothing Then
            Result.Add(AnchoragePoint)
            Return Result
        End If

        Dim UsedLength As Decimal = Return_Khoang_Cach(HookBasePoint, IntersectPoint)
        Dim RemainingLength As Decimal = Math.Max(SYS_Config_Settings.Anchor.MinimumHookLength, HookLength - UsedLength)
        IsEndpointLimited = True

        Result.Add(IntersectPoint)

        If RemainingLength <= 0 Then
            Return Result
        End If

        Dim HookPoint As cSTR_Point

        If ExtendToRight Then
            HookPoint = New cSTR_Point(IntersectPoint.X + RemainingLength, IntersectPoint.Y)
        Else
            HookPoint = New cSTR_Point(IntersectPoint.X - RemainingLength, IntersectPoint.Y)
        End If

        Result.Add(HookPoint)

        Return Result.OrderBy(Function(x) x.X).ToList
    End Function

    ''' <summary>
    ''' Tạo điểm neo cho đầu và cuối từng đoạn thép dưới từ đường điểm gốc, rồi chèn các điểm neo tìm được vào Point_List của chính các đoạn kết quả.
    ''' </summary>
    Private Sub RCB_Render_Ex_Xu_Ly_Cat_Dau_Duoi_Bottom(Result As List(Of cSTR_Beam_Bar_Rendered_Segment))
        For Each Segment In Result
            If Segment.Point_List.Count < 2 Then
                Continue For
            End If
            Dim OriginalPoint_List = New List(Of cSTR_Point)(Segment.Point_List)
            Dim FirstHook As List(Of cSTR_Point) = RCB_Render_Ex_Create_Hook_Point_List_Bottom(OriginalPoint_List, OriginalPoint_List.First)
            If FirstHook IsNot Nothing Then
                Segment.Point_List.InsertRange(0, FirstHook)
            End If
            Dim LastHook As List(Of cSTR_Point) = RCB_Render_Ex_Create_Hook_Point_List_Bottom(OriginalPoint_List, OriginalPoint_List.Last)
            If LastHook IsNot Nothing Then
                Segment.Point_List.AddRange(LastHook)
            End If
        Next
    End Sub

    ''' <summary>
    ''' Tìm profile dưới chứa điểm cắt; các type có profile dựng neo sau offset để quyết định đi thẳng hay bẻ theo biên abv, các dạng còn lại dùng nhánh tương thích.
    ''' </summary>
    Private Function RCB_Render_Ex_Create_Hook_Point_List_Bottom(RebarPoint_List As List(Of cSTR_Point), CutPoint As cSTR_Point) As List(Of cSTR_Point)
        If RebarPoint_List Is Nothing OrElse RebarPoint_List.Count < 2 Then
            Return Nothing
        End If
        Dim HitSegment As New cSTR_RCB_Segment
        HitSegment = List_Segment_Bottom.FirstOrDefault(Function(x) x.Profile IsNot Nothing AndAlso Math.Abs(x.Profile.Bottom) > 0.001D AndAlso Check_Point_In_Line(CutPoint, New cSTR_Line(x.StartPoint, x.EndPoint)))
        If HitSegment Is Nothing Then
            Return Nothing
        End If

        If RCB_Render_Ex_Xu_Ly_Nhan_Thep_Ex_Uses_Profile_Anchorage(HitSegment, False, CutPoint) Then
            Return Nothing
        End If

        If RCB_Render_Ex_IsVerticalSegment(HitSegment) Then
            Return RCB_Render_Ex_Create_Hook_Point_List_Vertical_Bottom(HitSegment, RebarPoint_List, CutPoint)
        Else
            Return RCB_Render_Ex_Create_Hook_Point_List_Slope_Bottom(HitSegment, RebarPoint_List, CutPoint)
        End If
    End Function

    ''' <summary>
    ''' Chọn gốc và hướng neo tại profile đứng của thép dưới theo đầu thanh và chiều lên xuống của biên. Tìm giao gần nhất của đoạn kéo dài với List_Segment_Bottom để giới hạn điểm neo, hoặc trả điểm kéo dài nếu chưa có giao.
    ''' </summary>
    Private Function RCB_Render_Ex_Create_Hook_Point_List_Vertical_Bottom(HitSegment As cSTR_RCB_Segment, RebarPoint_List As List(Of cSTR_Point), CutPoint As cSTR_Point) As List(Of cSTR_Point)

        Dim Result As New List(Of cSTR_Point)
        Dim HookLength = RCB_Render_Ex_Get_L_neo()

        Dim HookBasePoint As New cSTR_Point
        Dim ExtendPoint As New cSTR_Point

        If Return_Khoang_Cach(CutPoint, RebarPoint_List.First) <= Return_Khoang_Cach(CutPoint, RebarPoint_List.Last) Then
            If RCB_Render_Ex_IsSegmentGoUp(HitSegment) Then
                HookBasePoint = HitSegment.EndPoint
                ExtendPoint = New cSTR_Point(HookBasePoint.X, HookBasePoint.Y - HookLength)
            Else
                HookBasePoint = HitSegment.EndPoint
                ExtendPoint = New cSTR_Point(HookBasePoint.X - HookLength, HookBasePoint.Y)
            End If
        Else
            If RCB_Render_Ex_IsSegmentGoUp(HitSegment) Then
                HookBasePoint = HitSegment.StartPoint
                ExtendPoint = New cSTR_Point(HookBasePoint.X + HookLength, HookBasePoint.Y)
            Else
                HookBasePoint = HitSegment.EndPoint
                ExtendPoint = New cSTR_Point(HookBasePoint.X, HookBasePoint.Y - HookLength)
            End If
        End If

        Dim ExtendLine As New cSTR_Line(HookBasePoint, ExtendPoint)
        Dim nearestBottomPoint As cSTR_Point = Nothing
        Dim nearestBottomDistance As Decimal = Decimal.MaxValue
        For Each bottomSegment As cSTR_RCB_Segment In List_Segment_Bottom
            Dim bottomLine As New cSTR_Line(bottomSegment.StartPoint, bottomSegment.EndPoint)
            If Not ExtendLine.Check_GiaoNhau(bottomLine) Then
                Continue For
            End If
            Dim intersectionPoint As cSTR_Point = Return_Giao_Diem_Hai_Doan_Thang(ExtendLine, bottomLine)
            If intersectionPoint Is Nothing Then
                Continue For
            End If
            Dim intersectionDistance As Decimal = Return_Khoang_Cach(HookBasePoint, intersectionPoint)
            If intersectionDistance < nearestBottomDistance Then
                nearestBottomPoint = intersectionPoint
                nearestBottomDistance = intersectionDistance
            End If
        Next

        If nearestBottomPoint IsNot Nothing Then
            Result.Add(nearestBottomPoint)
        Else
            Result.Add(ExtendPoint)
        End If

        Return Result

    End Function

    ''' <summary>
    ''' Tạo hình thanh thép dưới tại breakpoint của đoạn thay đổi cao độ: đầu thấp kéo ngang tới breakpoint; đầu cao neo xiên tới đáy nhịp thấp rồi bẻ ngang phần chiều dài neo còn lại.
    ''' </summary>
    Private Function RCB_Render_Ex_Create_Hook_Point_List_Slope_Bottom(HitSegment As cSTR_RCB_Segment, RebarPoint_List As List(Of cSTR_Point), CutPoint As cSTR_Point) As List(Of cSTR_Point)
        Return RCB_Render_Ex_Xu_Ly_Nhan_Thep_ex_create_default_slope_bottom_hook(HitSegment, RebarPoint_List, CutPoint)
    End Function

    ''' <summary>
    ''' Giữ nguyên quy tắc dựng neo xiên phía dưới đang dùng cho các loại dầm chưa được tách thuật toán riêng.
    ''' </summary>
    Private Function RCB_Render_Ex_Xu_Ly_Nhan_Thep_ex_create_default_slope_bottom_hook(HitSegment As cSTR_RCB_Segment, RebarPoint_List As List(Of cSTR_Point), CutPoint As cSTR_Point) As List(Of cSTR_Point)
        If RebarPoint_List Is Nothing OrElse RebarPoint_List.Count < 2 Then
            Return Nothing
        End If
        Dim highPoint As cSTR_Point = HitSegment.StartPoint
        Dim lowPoint As cSTR_Point = HitSegment.EndPoint
        If HitSegment.EndPoint.Y > HitSegment.StartPoint.Y Then
            highPoint = HitSegment.EndPoint
            lowPoint = HitSegment.StartPoint
        End If
        If CutPoint.Check_Equals(lowPoint) Then
            Dim projectedBreakpoint As New cSTR_Point(highPoint.X, lowPoint.Y)
            Return New List(Of cSTR_Point) From {projectedBreakpoint}
        End If
        If CutPoint.Check_Equals(highPoint) Then
            Dim anchorageLength As Decimal = RCB_Render_Ex_Get_L_neo()
            Dim slopeLength As Decimal = Return_Khoang_Cach(highPoint, lowPoint)
            If anchorageLength > slopeLength Then
                Dim remainingLength As Decimal = anchorageLength - slopeLength
                Dim horizontalDirection As Decimal = 1
                If lowPoint.X < highPoint.X Then
                    horizontalDirection = -1
                End If
                Dim horizontalEndpoint As New cSTR_Point(lowPoint.X + horizontalDirection * remainingLength, lowPoint.Y)
                Dim distanceToFirstPoint As Decimal = Return_Khoang_Cach(CutPoint, RebarPoint_List.First)
                Dim distanceToLastPoint As Decimal = Return_Khoang_Cach(CutPoint, RebarPoint_List.Last)
                Dim cutAtFirstPoint As Boolean = distanceToFirstPoint <= distanceToLastPoint
                If cutAtFirstPoint Then
                    Return New List(Of cSTR_Point) From {horizontalEndpoint, lowPoint}
                End If
                Return New List(Of cSTR_Point) From {lowPoint, horizontalEndpoint}
            End If
            Dim anchoragePoint As cSTR_Point = RCB_Render_Ex_Offset_Point_By_Direction(highPoint, lowPoint, anchorageLength)
            Return New List(Of cSTR_Point) From {anchoragePoint}
        End If
        Return Nothing
    End Function

    ''' <summary>
    ''' Tạo neo ngang nếu điểm kéo dài còn nằm trong vùng dầm; nếu vượt vùng, kéo theo hướng biên và tìm giao gần nhất với biên trên. Dịch điểm giao lên 60, nối phần chiều dài neo còn lại theo phương ngang và trả điểm theo thứ tự X khi có đoạn nối.
    ''' </summary>
    Private Function RCB_Render_Ex_Create_Hook_By_Top(HookBasePoint As cSTR_Point, SegmentDirectionPoint As cSTR_Point, HookLength As Decimal, ExtendToRight As Boolean) As List(Of cSTR_Point)

        Dim Result As New List(Of cSTR_Point)

        Dim HorizontalPoint As New cSTR_Point

        If ExtendToRight Then
            HorizontalPoint = New cSTR_Point(HookBasePoint.X + HookLength, HookBasePoint.Y)
        Else
            HorizontalPoint = New cSTR_Point(HookBasePoint.X - HookLength, HookBasePoint.Y)
        End If

        If List_Region_Beam.Any(Function(x) Check_Point_in_Region(HorizontalPoint, x, False)) Then
            Result.Add(HorizontalPoint)
            Return Result
        End If

        Dim ExtendPoint = RCB_Render_Ex_Offset_Point_By_Direction(HookBasePoint, SegmentDirectionPoint, HookLength)
        Dim ExtendLine As New cSTR_Line(HookBasePoint, ExtendPoint)

        Dim HitBottomSegment As cSTR_RCB_Segment = Nothing
        Dim IntersectPoint As cSTR_Point = Nothing
        Dim MinDistance As Decimal = Decimal.MaxValue

        For Each BottomSegment In List_Segment_Top
            Dim BottomLine As New cSTR_Line(BottomSegment.StartPoint, BottomSegment.EndPoint)
            If Not ExtendLine.Check_GiaoNhau(BottomLine) Then
                Continue For
            End If
            Dim CurrentIntersectPoint = Return_Giao_Diem_Hai_Doan_Thang(ExtendLine, BottomLine)
            If CurrentIntersectPoint Is Nothing Then
                Continue For
            End If
            Dim CurrentDistance = Return_Khoang_Cach(HookBasePoint, CurrentIntersectPoint)

            If CurrentDistance < MinDistance Then
                MinDistance = CurrentDistance
                HitBottomSegment = BottomSegment
                IntersectPoint = New cSTR_Point(CurrentIntersectPoint.X, CurrentIntersectPoint.Y + 60)
            End If
        Next

        If HitBottomSegment Is Nothing Then
            Result.Add(ExtendPoint)
            Return Result
        End If

        Dim UsedLength = MinDistance
        Dim RemainingLength = Math.Max(0, HookLength - UsedLength)

        Result.Add(IntersectPoint)

        If RemainingLength <= 0 Then
            Return Result
        End If

        Dim HookPoint As cSTR_Point

        If ExtendToRight Then
            HookPoint = New cSTR_Point(IntersectPoint.X + RemainingLength, IntersectPoint.Y)
        Else
            HookPoint = New cSTR_Point(IntersectPoint.X - RemainingLength, IntersectPoint.Y)
        End If

        Result.Add(HookPoint)

        Return Result.OrderBy(Function(x) x.X).ToList
    End Function

    ''' <summary>
    ''' Nhận diện neo breakpoint của các type có profile và điểm nhấn tự chọn, kể cả nhịp thường; dùng chung bộ dựng neo sau offset, căn hàng và bù làm tròn trong abv.
    ''' </summary>
    Private Function RCB_Render_Ex_Xu_Ly_Nhan_Thep_Ex_Uses_Profile_Anchorage(segment As cSTR_RCB_Segment, isTop As Boolean, sourcePoint As cSTR_Point) As Boolean
        Dim beamType As ENUM_TYPE_NHANTHEP
        If Not RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Try_Get_Beam_Type(segment, beamType) Then
            Return False
        End If
        Dim beam As cSTR_RCB_BEAM = SYS_ConfigBeam.List_Beam.First(Function(item) item IsNot Nothing AndAlso item.id = segment.region_id)
        If beam.HasRetainedProfiles Then
            Return True
        End If
        Select Case beamType
            Case ENUM_TYPE_NHANTHEP.Type1, ENUM_TYPE_NHANTHEP.Type2, ENUM_TYPE_NHANTHEP.Type3, ENUM_TYPE_NHANTHEP.Type4
                Return True
        End Select
        Return False
    End Function

    ''' <summary>
    ''' Trả True khi cao độ điểm cuối lớn hơn điểm đầu của đoạn biên, để chọn hướng tạo neo tại profile.
    ''' </summary>
    Private Function RCB_Render_Ex_IsSegmentGoUp(Segment As cSTR_RCB_Segment) As Boolean
        Return Segment.EndPoint.Y > Segment.StartPoint.Y
    End Function

    ''' <summary>
    ''' Kiểm tra đoạn biên đứng bằng chênh lệch X giữa hai đầu đoạn trong sai số 0,001.
    ''' </summary>
    Private Function RCB_Render_Ex_IsVerticalSegment(Segment As cSTR_RCB_Segment) As Boolean
        Dim Tolerance As Decimal = 0.001
        Return Math.Abs(Segment.StartPoint.X - Segment.EndPoint.X) <= Tolerance
    End Function

    ''' <summary>
    ''' Chuẩn hóa vectơ từ điểm đầu tới điểm định hướng và trả điểm mới cách điểm đầu một khoảng yêu cầu theo vectơ đó; trả bản sao điểm đầu nếu vectơ có chiều dài bằng 0.
    ''' </summary>
    Private Function RCB_Render_Ex_Offset_Point_By_Direction(StartPoint As cSTR_Point, DirectionPoint As cSTR_Point, Distance As Decimal) As cSTR_Point

        Dim Dx = DirectionPoint.X - StartPoint.X
        Dim Dy = DirectionPoint.Y - StartPoint.Y

        Dim Length = Math.Sqrt(Dx * Dx + Dy * Dy)
        If Length = 0 Then
            Return New cSTR_Point(StartPoint.X, StartPoint.Y)
        End If

        Dx /= Length
        Dy /= Length

        Return New cSTR_Point(StartPoint.X + Dx * Distance, StartPoint.Y + Dy * Distance)

    End Function

    ''' <summary>
    ''' Trả chiều dài neo cố định 900 dùng khi dựng điểm móc tại chi tiết nhấn dầm.
    ''' </summary>
    Private Function RCB_Render_Ex_Get_L_neo() As Decimal
        Return 900
    End Function

#End Region

#Region "08 - Cot dai"

    ''' <summary>
    ''' Dựng DIM vùng đai chính giữa hai mép trong gối; riêng Type3 giật lên/gối kê trái gồm cả vùng đai trên khối kê. Nối tiếp lớp 2, không đo chồng DIM gối; không đổi vùng hoặc trạm đai.
    ''' </summary>
    Friend Sub RCB_Render_Ex_Stirrup_Dimensions(originY As Decimal, dimensionFoot As Decimal)
        RCB_Render_Ex_Stirrup_Dimensions_Ex_For_Each_Zone(
            Sub(spanIndex, zoneIndex, zone, startX, endX)
                RCB_Render_Ex_Add_Dimension_X(startX, endX, originY, dimensionFoot, "RCB_DIM_STIRRUP")
            End Sub)
    End Sub

    ''' <summary>Duyệt vùng đai chính theo mép gối, giữ vùng trên gối kê cho Type3 giật lên để DIM/ghi chú chung mốc mm toàn tuyến; bỏ vùng rỗng, không sửa nguồn.</summary>
    Friend Sub RCB_Render_Ex_Stirrup_Dimensions_Ex_For_Each_Zone(drawZone As Action(Of Integer, Integer, cSTR_RCB_Stirrup_Zone, Decimal, Decimal))
        Dim spanStartX As Decimal = 0D
        For spanIndex As Integer = 0 To SYS_ConfigBeam.List_Beam.Count - 1
            Dim span As cSTR_RCB_BEAM = SYS_ConfigBeam.List_Beam(spanIndex)
            If spanIndex >= List_Region_Beam.Count Then
                Exit For
            End If
            Dim region As List(Of cSTR_Point) = List_Region_Beam(spanIndex)
            Dim clearStartX As Decimal = region.Min(Function(point) point.X)
            Dim clearEndX As Decimal = region.Max(Function(point) point.X)
            Dim leftSupport As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(spanIndex)
            Dim rightSupport As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(spanIndex + 1)
            Dim type3Stations As List(Of Decimal) = Nothing
            Dim useType3BearingZone As Boolean = False
            If span.StirrupSettings IsNot Nothing AndAlso span.StirrupSettings.Enabled AndAlso Not span.StirrupSettings.UseCustomZones Then
                useType3BearingZone = clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(SYS_ConfigBeam, spanIndex, type3Stations)
            End If
            If Not useType3BearingZone AndAlso leftSupport.type <> ENUM_BeamSupportType.FREE AndAlso leftSupport.type <> ENUM_BeamSupportType.NONE Then
                clearStartX = Math.Max(clearStartX, spanStartX + leftSupport.section.B - leftSupport.section.Dx)
            End If
            If rightSupport.type <> ENUM_BeamSupportType.FREE AndAlso rightSupport.type <> ENUM_BeamSupportType.NONE Then
                clearEndX = Math.Min(clearEndX, spanStartX + span.Length - rightSupport.section.Dx)
            End If
            If span.StirrupZones IsNot Nothing Then
                Dim mainZones As List(Of cSTR_RCB_Stirrup_Zone) = span.StirrupZones.Where(Function(value) value IsNot Nothing AndAlso Not value.IsAdditional).OrderBy(Function(value) value.StartDistance).ToList()
                For zoneIndex As Integer = 0 To mainZones.Count - 1
                    Dim zone As cSTR_RCB_Stirrup_Zone = mainZones(zoneIndex)
                    Dim zoneStartX As Decimal = Math.Max(clearStartX, spanStartX + zone.StartDistance)
                    Dim zoneEndX As Decimal = Math.Min(clearEndX, spanStartX + zone.EndDistance)
                    If zoneIndex = 0 Then
                        zoneStartX = clearStartX
                    End If
                    If zoneIndex = mainZones.Count - 1 Then
                        zoneEndX = clearEndX
                    End If
                    If zoneEndX > zoneStartX Then
                        drawZone(spanIndex, zoneIndex, zone, zoneStartX, zoneEndX)
                    End If
                Next
            End If
            spanStartX += span.Length
        Next
    End Sub

    ''' <summary>
    ''' Dựng đai đầy đủ hoặc chỉ đầu/cuối vùng theo cấu hình hiển thị; dùng cùng biên bảo vệ, loại nét trùng và giữ nguyên dữ liệu, DIM, ghi chú đai.
    ''' </summary>
    Friend Sub RCB_Render_Ex_Stirrups()
        Dim showSymbolic As Boolean = False
        If SYS_ConfigBeam IsNot Nothing AndAlso SYS_ConfigBeam.SymbolicStirrupDisplayOverride.HasValue Then
            showSymbolic = SYS_ConfigBeam.SymbolicStirrupDisplayOverride.Value
        ElseIf SYS_Config_Settings IsNot Nothing AndAlso SYS_Config_Settings.Misc IsNot Nothing Then
            showSymbolic = SYS_Config_Settings.Misc.ShowSymbolicStirrups
        End If
        Dim stations As List(Of cSTR_RCB_StirrupStation) = clsRCB_StirrupLayout.Get_Stations(SYS_ConfigBeam, List_Region_Beam, showSymbolic)
        Dim currentSpanIndex As Integer = -1
        Dim drawnStations As New HashSet(Of String)()
        For Each station As cSTR_RCB_StirrupStation In stations
            If station.SpanIndex <> currentSpanIndex Then
                drawnStations.Clear()
                currentSpanIndex = station.SpanIndex
            End If
            Dim span As cSTR_RCB_BEAM = SYS_ConfigBeam.List_Beam(station.SpanIndex)
            RCB_Render_Ex_Add_Stirrup_Station(span, station.Zone, station.X, station.BottomY, station.TopY, SYS_Config_Settings.DrawScale, drawnStations)
        Next
    End Sub

    ''' <summary>
    ''' Thêm nét đai với XData nhịp/vùng khi chiều cao còn đủ lớp bảo vệ; dùng khóa vị trí để tránh trùng và nét đứt cho đai bổ sung.
    ''' </summary>
    Private Sub RCB_Render_Ex_Add_Stirrup_Station(span As cSTR_RCB_BEAM, zone As cSTR_RCB_Stirrup_Zone, x As Decimal, yMin As Decimal, yMax As Decimal, cover As Decimal, drawnStations As HashSet(Of String))
        Dim key = zone.IsAdditional.ToString() & "_" & x.ToString("0.#####", Globalization.CultureInfo.InvariantCulture)
        If Not drawnStations.Add(key) Then
            Return
        End If
        Dim bottomY As Decimal
        Dim topY As Decimal
        If Not RCB_Render_Ex_Get_Stirrup_Limits(span, x, yMin, yMax, cover, True, bottomY, topY, forElevation:=True) Then
            Return
        End If
        Dim lineType As ENUM_LineType = ENUM_LineType.byLayer
        If zone.IsAdditional Then
            lineType = ENUM_LineType.Dash
        End If
        Dim points As New List(Of cSTR_Point) From {New cSTR_Point(x, bottomY), New cSTR_Point(x, topY)}
        Draw_Rebar(Data_Object, points, zone.Info, ENUM_DrawingObjectType.Line, ENUM_DrawingObjectLayer.STIRRUP, $"STIRRUP_{span.id}_{zone.id}", orderId:=zone.id, lineType:=lineType)
    End Sub

    ''' <summary>Trả cao độ hai đầu nét đai dùng chung cho mặt đứng và vòng đai 3D; dùng biên ABV, nhấn cục bộ và giao thép dọc ngoài cùng hiện có, không tự bù bán kính hoặc nới bao.</summary>
    Friend Function RCB_Render_Ex_Get_Stirrup_Limits(span As cSTR_RCB_BEAM, x As Decimal, yMin As Decimal, yMax As Decimal, cover As Decimal, trimToLongitudinalRebar As Boolean, ByRef bottomY As Decimal, ByRef topY As Decimal, Optional forElevation As Boolean = False) As Boolean
        If yMax - yMin <= 2 * cover Then
            Return False
        End If
        bottomY = yMin + cover
        topY = yMax - cover
        If Not RCB_Render_Ex_Add_Stirrup_Station_Ex_Local_Limits(span, x, cover, bottomY, topY) Then
            Return False
        End If
        If trimToLongitudinalRebar Then
            Dim rebarBottomY As Decimal
            Dim rebarTopY As Decimal
            Dim searchBottomY As Decimal = bottomY
            Dim searchTopY As Decimal = topY
            If forElevation Then
                searchBottomY = yMin
                searchTopY = yMax
            End If
            rebarBottomY = bottomY
            rebarTopY = topY
            If RCB_Render_Ex_Add_Stirrup_Station_Ex_Longitudinal_Rebar_Limits(x, searchBottomY, searchTopY, rebarBottomY, rebarTopY, forElevation) Then
                bottomY = rebarBottomY
                topY = rebarTopY
            End If
        End If
        If topY <= bottomY Then
            Return False
        End If
        Return True
    End Function

    ''' <summary>Lấy chiều cao đai từ miền bê tông đã trừ ABV tại vùng nhấn, kể cả cạnh đứng; giữ nguyên giới hạn cũ nếu nhịp không có nhấn cục bộ.</summary>
    Friend Function RCB_Render_Ex_Add_Stirrup_Station_Ex_Local_Limits(span As cSTR_RCB_BEAM, x As Decimal, cover As Decimal, ByRef bottomY As Decimal, ByRef topY As Decimal) As Boolean
        If Not span.List_Profile.Any(Function(profile) profile.IsType1Recess) Then
            Return True
        End If
        Dim firstSegment = List_Segment_Top.First(Function(segment) segment.region_id = span.id)
        Dim region = RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Covered_Region(firstSegment, cover)
        Return RCB_Render_Ex_Try_Get_Vertical_Limits(region, x, bottomY, topY) AndAlso topY > bottomY
    End Function

    ''' <summary>
    ''' Lấy cao độ giao với thép dọc ngoài cùng tại trạm đai; bỏ đoạn neo đứng và chỉ dùng thanh thuộc dữ liệu thiết kế để đai đầy đủ không lồi qua thép.
    ''' </summary>
    Private Function RCB_Render_Ex_Add_Stirrup_Station_Ex_Longitudinal_Rebar_Limits(x As Decimal, currentBottomY As Decimal, currentTopY As Decimal, ByRef bottomY As Decimal, ByRef topY As Decimal, forElevation As Boolean) As Boolean
        Dim topIntersections As New List(Of Decimal)()
        Dim bottomIntersections As New List(Of Decimal)()
        Dim tolerance As Decimal = 0.001D

        For Each renderedRebar As cSTR_DrawingStructureElement_Rebar In Data_Object.OfType(Of cSTR_DrawingStructureElement_Rebar)()
            If forElevation AndAlso renderedRebar.type <> ENUM_DrawingObjectType.Rebar_Type1 Then Continue For
            If renderedRebar.indentify_data Is Nothing OrElse renderedRebar.points Is Nothing OrElse renderedRebar.points.Count < 2 Then
                Continue For
            End If

            Dim barId As Integer
            If Not Integer.TryParse(CStr(renderedRebar.indentify_data.object_id), barId) Then
                Continue For
            End If
            Dim sourceBar As cSTR_Beam_Bar_Info = SYS_ConfigBeam.Design.FirstOrDefault(Function(item) item IsNot Nothing AndAlso item.id = barId)
            If sourceBar Is Nothing Then
                Continue For
            End If

            For pointIndex As Integer = 1 To renderedRebar.points.Count - 1
                Dim first As cSTR_Point = renderedRebar.points(pointIndex - 1)
                Dim last As cSTR_Point = renderedRebar.points(pointIndex)
                If Math.Abs(last.X - first.X) <= tolerance Then
                    Continue For
                End If
                Dim minimumX As Decimal = Math.Min(first.X, last.X)
                Dim maximumX As Decimal = Math.Max(first.X, last.X)
                If x < minimumX - tolerance OrElse x > maximumX + tolerance Then
                    Continue For
                End If

                Dim intersectionY As Decimal = New cSTR_Line(first, last).Get_Y_by_X(x)
                If intersectionY < currentBottomY - tolerance OrElse intersectionY > currentTopY + tolerance Then
                    Continue For
                End If
                If sourceBar.Layer_ID = ENUM_Beam_Bar_Layer.TOP Then
                    topIntersections.Add(intersectionY)
                ElseIf sourceBar.Layer_ID = ENUM_Beam_Bar_Layer.BOTTOM Then
                    bottomIntersections.Add(intersectionY)
                End If
            Next
        Next

        If Not forElevation AndAlso (topIntersections.Count = 0 OrElse bottomIntersections.Count = 0) Then Return False
        If topIntersections.Count > 0 Then topY = topIntersections.Max()
        If bottomIntersections.Count > 0 Then bottomY = bottomIntersections.Min()
        Return topY > bottomY
    End Function

#End Region

#Region "09 - Thep chong phinh"

    ''' <summary>
    ''' Dựng thép chống phình trên dầm Full: gom nhịp đủ chiều cao, tách tại gối không thể nối và cắt từng hàng ngang trong miền ABV của bê tông thực.
    ''' </summary>
    Friend Sub RCB_Render_Ex_Middle_Bars()
        If SYS_ConfigBeam Is Nothing OrElse SYS_ConfigBeam.List_Beam Is Nothing OrElse SYS_ConfigBeam.List_Beam.Count = 0 OrElse List_Region_Beam.Count = 0 Then
            Return
        End If
        SYS_Config_Settings.Normalize()
        Dim steelEdges = RCB_Render_Ex_Middle_Bars_Ex_Collect_Steel_Edges()
        Dim spanIndex As Integer = 0
        While spanIndex < SYS_ConfigBeam.List_Beam.Count
            If Not RCB_Render_Ex_Has_Middle_Bars(spanIndex) Then
                spanIndex += 1
                Continue While
            End If
            Dim lastSpanIndex As Integer = spanIndex
            While lastSpanIndex < SYS_ConfigBeam.List_Beam.Count - 1
                If Not RCB_Render_Ex_Has_Middle_Bars(lastSpanIndex + 1) OrElse RCB_Render_Ex_Should_Split_Middle_Bars(lastSpanIndex) Then
                    Exit While
                End If
                lastSpanIndex += 1
            End While
            RCB_Render_Ex_Draw_Middle_Bar_Group(spanIndex, lastSpanIndex, steelEdges)
            spanIndex = lastSpanIndex + 1
        End While
    End Sub

    ''' <summary>Thu đoạn đứng và xiên từ thép dọc vật lý đã dựng, bỏ mũi ký hiệu M và mảnh ẩn.</summary>
    Private Function RCB_Render_Ex_Middle_Bars_Ex_Collect_Steel_Edges() As List(Of cSTR_Line)
        Dim edges As New List(Of cSTR_Line)()
        For Each bar In List_Beam_Rebar_Rendered
            Dim source = SYS_ConfigBeam.Design.FirstOrDefault(Function(item) item.id = bar.bar_id)
            For pieceIndex As Integer = 0 To bar.Segment_List.Count - 1
                If source?.HiddenPieces IsNot Nothing AndAlso source.HiddenPieces.Contains(pieceIndex) Then Continue For
                Dim piece = bar.Segment_List(pieceIndex)
                Dim points = If(piece.FabricationPoints, piece.RenderPoints)
                If points Is Nothing Then Continue For
                Dim firstIndex As Integer = 0
                Dim lastIndex As Integer = points.Count - 1
                If piece.HasDisplayStartHook Then firstIndex += 1
                If piece.HasDisplayEndHook Then lastIndex -= 1
                For index As Integer = firstIndex + 1 To lastIndex
                    Dim first = points(index - 1)
                    Dim last = points(index)
                    If first.Y = last.Y Then Continue For
                    If first.Y < last.Y Then
                        edges.Add(New cSTR_Line(first, last))
                    Else
                        edges.Add(New cSTR_Line(last, first))
                    End If
                Next
            Next
        Next
        Return edges
    End Function

    ''' <summary>
    ''' Kiểm tra ngưỡng chống phình; Type3 xét chiều cao riêng hai thân, các nhịp khác giữ chiều cao tiết diện đã thiết lập.
    ''' </summary>
    Private Function RCB_Render_Ex_Has_Middle_Bars(spanIndex As Integer) As Boolean
        If spanIndex < 0 OrElse spanIndex >= SYS_ConfigBeam.List_Beam.Count OrElse spanIndex >= List_Region_Beam.Count Then
            Return False
        End If
        Dim span As cSTR_RCB_BEAM = SYS_ConfigBeam.List_Beam(spanIndex)
        If span IsNot Nothing Then
            Dim zones = clsRCB_MiddleBarLayout.Get_Type3_Zones(span, List_Region_Beam(spanIndex))
            If zones.Count > 0 Then
                Return zones.Any(Function(zone) clsRCB_MiddleBarLayout.Get_Zone_Rows(zone, SYS_Config_Settings).Count > 0)
            End If
        End If
        Return span IsNot Nothing AndAlso span.Section IsNot Nothing AndAlso span.Section.H >= SYS_Config_Settings.Typical_Mid_Hd AndAlso SYS_Config_Settings.Return_Bar_Mid_Typical_Num(span.Section.H) > 0
    End Function

    ''' <summary>
    ''' Tách thép chống phình tại gối đổ bê tông; các gối cũ vẫn xét bề rộng và khả năng nối cao độ.
    ''' </summary>
    Private Function RCB_Render_Ex_Should_Split_Middle_Bars(leftSpanIndex As Integer) As Boolean
        Dim supportIndex As Integer = leftSpanIndex + 1
        If supportIndex <= 0 OrElse supportIndex >= SYS_ConfigBeam.List_Support.Count Then
            Return True
        End If
        Dim support As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(supportIndex)
        If support IsNot Nothing AndAlso support.type = ENUM_BeamSupportType.CONCRETE_SUPPORT Then
            Return True
        End If
        If support Is Nothing OrElse support.type = ENUM_BeamSupportType.FREE OrElse support.type = ENUM_BeamSupportType.NONE Then
            Return True
        End If
        If SYS_Config_Settings.Typical_Mid_Mode = ENUM_MidBarMode.NgatTaiCot AndAlso support.section IsNot Nothing AndAlso support.section.B > 2 * SYS_Config_Settings.Typical_Mid_Len Then
            Return True
        End If
        Return Not RCB_Render_Ex_Can_Connect_Middle_Bars(leftSpanIndex)
    End Function

    ''' <summary>
    ''' Với Type3 chỉ nối các hàng trùng cao độ tại thân giáp gối; các loại khác giữ điều kiện biên chênh không quá 50 mm.
    ''' </summary>
    Private Function RCB_Render_Ex_Can_Connect_Middle_Bars(leftSpanIndex As Integer) As Boolean
        Dim rightSpanIndex As Integer = leftSpanIndex + 1
        If leftSpanIndex < 0 OrElse rightSpanIndex >= List_Region_Beam.Count Then
            Return False
        End If
        If RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Has_Type3(leftSpanIndex, rightSpanIndex) Then
            Dim leftRows = RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_End_Rows(leftSpanIndex, False)
            Dim rightRows = RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_End_Rows(rightSpanIndex, True)
            Return leftRows.Any(Function(leftY) rightRows.Any(Function(rightY) Math.Abs(leftY - rightY) <= 0.001D))
        End If
        Dim leftRegion As List(Of cSTR_Point) = List_Region_Beam(leftSpanIndex)
        Dim rightRegion As List(Of cSTR_Point) = List_Region_Beam(rightSpanIndex)
        Dim leftBottom As Decimal
        Dim leftTop As Decimal
        Dim rightBottom As Decimal
        Dim rightTop As Decimal
        Dim leftX As Decimal = leftRegion.Max(Function(point) point.X)
        Dim rightX As Decimal = rightRegion.Min(Function(point) point.X)
        If Not RCB_Render_Ex_Try_Get_Vertical_Limits(leftRegion, leftX, leftBottom, leftTop) OrElse Not RCB_Render_Ex_Try_Get_Vertical_Limits(rightRegion, rightX, rightBottom, rightTop) Then
            Return False
        End If
        Return Math.Abs(leftTop - rightTop) <= MAX_MIDDLE_BAR_LEVEL_DIFFERENCE OrElse Math.Abs(leftBottom - rightBottom) <= MAX_MIDDLE_BAR_LEVEL_DIFFERENCE
    End Function

    ''' <summary>Điều phối chống phình: Type3 chia riêng hai thân; các nhóm khác giữ bộ hàng cũ, cùng dùng phép cắt biên và hàm xuất thanh.</summary>
    Private Sub RCB_Render_Ex_Draw_Middle_Bar_Group(firstSpanIndex As Integer, lastSpanIndex As Integer, steelEdges As List(Of cSTR_Line))
        If RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Has_Type3(firstSpanIndex, lastSpanIndex) Then
            RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Type3(firstSpanIndex, lastSpanIndex, steelEdges)
            Return
        End If
        Dim coveredRegions As New List(Of List(Of cSTR_Point))()
        For spanIndex As Integer = firstSpanIndex To lastSpanIndex
            coveredRegions.Add(RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Get_Region(spanIndex, firstSpanIndex, lastSpanIndex))
        Next
        Dim levels = RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Row_Levels(firstSpanIndex, lastSpanIndex)
        Dim pieceIndex As Integer = 0
        For Each y In levels
            Dim intervals As New List(Of cSTR_Line)()
            For Each region In coveredRegions
                intervals.AddRange(RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Clip_Row(region, y))
            Next
            Dim merged = Merge_Horizontal_Intervals(intervals)
            For Each interval In merged
                RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Draw_Row(firstSpanIndex, pieceIndex, interval, steelEdges)
                pieceIndex += 1
            Next
        Next
    End Sub

    ''' <summary>Lấy bộ hàng theo chiều cao sâu nhất của nhóm cho quy tắc cũ; nhánh Type3 gọi riêng cho nhịp kề có loại khác.</summary>
    Private Function RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Row_Levels(firstSpanIndex As Integer, lastSpanIndex As Integer) As List(Of Decimal)
        Dim rowCount As Integer = 0
        Dim deepestBottom As Decimal = 0D
        Dim maximumDepth As Decimal = 0D
        For index As Integer = firstSpanIndex To lastSpanIndex
            Dim span As cSTR_RCB_BEAM = SYS_ConfigBeam.List_Beam(index)
            rowCount = Math.Max(rowCount, SYS_Config_Settings.Return_Bar_Mid_Typical_Num(span.Section.H))
            Dim region = List_Region_Beam(index)
            Dim stations = region.Select(Function(point) point.X).Distinct().OrderBy(Function(value) value).ToList()
            For stationIndex As Integer = 1 To stations.Count - 1
                Dim bottom As Decimal
                Dim top As Decimal
                Dim sampleX As Decimal = (stations(stationIndex - 1) + stations(stationIndex)) / 2D
                If RCB_Render_Ex_Try_Get_Vertical_Limits(region, sampleX, bottom, top) AndAlso top - bottom > maximumDepth Then
                    maximumDepth = top - bottom
                    deepestBottom = bottom
                End If
            Next
        Next
        Return clsRCB_MiddleBarLayout.Get_Row_Levels(deepestBottom, maximumDepth, rowCount)
    End Function

    ''' <summary>Nhận diện nhóm có Type3 gồm hai thân ngang; chỉ nhóm này dùng quy tắc sinh hàng độc lập theo từng thân.</summary>
    Private Function RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Has_Type3(firstSpanIndex As Integer, lastSpanIndex As Integer) As Boolean
        For spanIndex As Integer = firstSpanIndex To lastSpanIndex
            Dim zones = clsRCB_MiddleBarLayout.Get_Type3_Zones(SYS_ConfigBeam.List_Beam(spanIndex), List_Region_Beam(spanIndex))
            If zones.Count > 0 Then
                Return True
            End If
        Next
        Return False
    End Function

    ''' <summary>Trả bộ hàng tại thân giáp gối để Type3 chỉ nối với nhịp kề khi có hàng trùng cao độ; loại khác dùng bộ hàng hiện có của nhịp đó.</summary>
    Private Function RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_End_Rows(spanIndex As Integer, isStart As Boolean) As List(Of Decimal)
        Dim zones = clsRCB_MiddleBarLayout.Get_Type3_Zones(SYS_ConfigBeam.List_Beam(spanIndex), List_Region_Beam(spanIndex))
        If zones.Count = 0 Then
            Return RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Row_Levels(spanIndex, spanIndex)
        End If
        Dim zone = zones.Last()
        If isStart Then
            zone = zones.First()
        End If
        Return clsRCB_MiddleBarLayout.Get_Zone_Rows(zone, SYS_Config_Settings)
    End Function

    ''' <summary>Tạo từng bộ hàng Type3 theo thân, cắt theo ABV thực và giới hạn vùng chuyển tiếp; ghép các khoảng ngang chỉ khi cùng cao độ và chạm nhau.</summary>
    Private Sub RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Type3(firstSpanIndex As Integer, lastSpanIndex As Integer, steelEdges As List(Of cSTR_Line))
        Dim rows As New Dictionary(Of Decimal, List(Of cSTR_Line))()
        For spanIndex As Integer = firstSpanIndex To lastSpanIndex
            Dim span = SYS_ConfigBeam.List_Beam(spanIndex)
            Dim covered = RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Get_Region(spanIndex, firstSpanIndex, lastSpanIndex)
            Dim zones = clsRCB_MiddleBarLayout.Get_Type3_Zones(span, List_Region_Beam(spanIndex))
            If zones.Count = 0 Then
                Dim levels = RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Row_Levels(spanIndex, spanIndex)
                RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Collect_Rows(rows, covered, levels, Nothing)
            Else
                For Each zone In zones
                    Dim levels = clsRCB_MiddleBarLayout.Get_Zone_Rows(zone, SYS_Config_Settings)
                    RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Collect_Rows(rows, covered, levels, zone)
                Next
            End If
        Next
        Dim pieceIndex As Integer = 0
        For Each entry In rows.OrderBy(Function(row) row.Key)
            Dim merged = Merge_Horizontal_Intervals(entry.Value)
            For Each interval In merged
                RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Draw_Row(firstSpanIndex, pieceIndex, interval, steelEdges)
                pieceIndex += 1
            Next
        Next
    End Sub

    ''' <summary>Cắt hàng bằng hàm giao biên hiện có, chỉ giữ khoảng đi qua thân sở hữu; cho phép chạy vào chuyển tiếp tới thân bên kia nhưng không kéo vào toàn bộ thân đó.</summary>
    Private Sub RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Collect_Rows(rows As Dictionary(Of Decimal, List(Of cSTR_Line)), covered As List(Of cSTR_Point), levels As List(Of Decimal), zone As cSTR_RCB_MiddleBarZone)
        For Each level In levels
            Dim y As Decimal = Math.Round(level, 3)
            For Each interval In RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Clip_Row(covered, y)
                Dim startX As Decimal = interval.X1
                Dim endX As Decimal = interval.X2
                If zone IsNot Nothing Then
                    If endX <= zone.StartX + 0.001D OrElse startX >= zone.EndX - 0.001D Then
                        Continue For
                    End If
                    startX = Math.Max(startX, zone.ClipStartX)
                    endX = Math.Min(endX, zone.ClipEndX)
                End If
                If endX - startX <= 0.001D Then
                    Continue For
                End If
                If Not rows.ContainsKey(y) Then
                    rows.Add(y, New List(Of cSTR_Line)())
                End If
                rows(y).Add(New cSTR_Line(startX, y, endX, y))
            Next
        Next
    End Sub

    ''' <summary>Ghép các khoảng cùng hàng khi chạm/đè nhau trong sai số 0,001 mm; giữ khoảng hở tại biên bê tông hoặc gối không nối.</summary>
    Friend Function Merge_Horizontal_Intervals(intervals As List(Of cSTR_Line)) As List(Of cSTR_Line)
        Dim result As New List(Of cSTR_Line)()
        For Each interval In intervals.OrderBy(Function(value) value.X1)
            If result.Count > 0 AndAlso interval.X1 <= result.Last().X2 + 0.001D Then
                result.Last().X2 = Math.Max(result.Last().X2, interval.X2)
            Else
                result.Add(interval)
            End If
        Next
        Return result
    End Function

    ''' <summary>Xuất một hàng chống phình và ghi chú bằng hai hàm dựng chung; XData giữ liên kết để cấp số theo đúng thanh vật lý.</summary>
    Private Sub RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Draw_Row(firstSpanIndex As Integer, pieceIndex As Integer, interval As cSTR_Line, steelEdges As List(Of cSTR_Line))
        interval = RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Trim_Ends(interval, steelEdges)
        If interval.X2 - interval.X1 <= 0.001D Then Return
        Dim identity As String = $"RCB_MIDDLE_BAR_{firstSpanIndex}_{pieceIndex}"
        Dim info As New cSTR_BAR_INFO With {.N = 2, .Fi = SYS_Config_Settings.Typical_Mid_Fi}
        Dim points As New List(Of cSTR_Point) From {New cSTR_Point(interval.X1, interval.Y1), New cSTR_Point(interval.X2, interval.Y2)}
        Draw_Rebar(Data_Object, points, info, ENUM_DrawingObjectType.Line, ENUM_DrawingObjectLayer.STEEL, identity)
        clsRCB_RebarNotes.Draw_Middle_Bar_Note(Data_Object, firstSpanIndex, pieceIndex, interval.X1, interval.X2, interval.Y1, "1")
    End Sub

    ''' <summary>Rút đầu hàng khi đầu nằm trong vùng cách thép dọc ít hơn ABV. Vùng cản giao giữa thân được giữ ngoài phép rút đầu.</summary>
    Private Function RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Trim_Ends(row As cSTR_Line, steelEdges As List(Of cSTR_Line)) As cSTR_Line
        Dim blocked As New List(Of cSTR_Line)()
        For Each edge In steelEdges
            If row.Y1 < edge.Y1 - A_BV OrElse row.Y1 > edge.Y2 + A_BV Then Continue For
            If row.X2 < Math.Min(edge.X1, edge.X2) - A_BV OrElse row.X1 > Math.Max(edge.X1, edge.X2) + A_BV Then Continue For
            Dim interval = RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Get_Clearance_Interval(edge, row.Y1)
            If interval IsNot Nothing Then blocked.Add(interval)
        Next
        Dim startX As Decimal = row.X1
        Dim endX As Decimal = row.X2
        For Each interval In Merge_Horizontal_Intervals(blocked)
            If interval.X1 <= row.X1 AndAlso row.X1 < interval.X2 Then startX = interval.X2
            If interval.X1 < row.X2 AndAlso row.X2 <= interval.X2 Then endX = interval.X1
        Next
        Return New cSTR_Line(startX, row.Y1, endX, row.Y2)
    End Function

    ''' <summary>Giao hàng ngang với dải ABV quanh đoạn hữu hạn, gồm hai biên song song và hai đầu tròn.</summary>
    Private Function RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Get_Clearance_Interval(edge As cSTR_Line, y As Decimal) As cSTR_Line
        Dim deltaX As Decimal = edge.X2 - edge.X1
        Dim deltaY As Decimal = edge.Y2 - edge.Y1
        Dim length As Decimal = CDec(Math.Sqrt(CDbl(deltaX * deltaX + deltaY * deltaY)))
        Dim normalX As Decimal = A_BV * deltaY / length
        Dim normalY As Decimal = -A_BV * deltaX / length
        Dim crossings As New List(Of Decimal)()
        For Each side As Decimal In New Decimal() {-1D, 1D}
            Dim relativeY As Decimal = y - edge.Y1 - side * normalY
            If relativeY < 0D OrElse relativeY > deltaY Then Continue For
            crossings.Add(edge.X1 + side * normalX + deltaX * relativeY / deltaY)
        Next
        For Each endpoint In New cSTR_Point() {edge.Get_P1(), edge.Get_P2()}
            Dim vertical As Decimal = y - endpoint.Y
            If Math.Abs(vertical) > A_BV Then Continue For
            Dim horizontal As Decimal = CDec(Math.Sqrt(CDbl(A_BV * A_BV - vertical * vertical)))
            crossings.Add(endpoint.X - horizontal)
            crossings.Add(endpoint.X + horizontal)
        Next
        If crossings.Count = 0 Then Return Nothing
        Return New cSTR_Line(crossings.Min(), y, crossings.Max(), y)
    End Function

    ''' <summary>
    ''' Lấy miền ABV của nhịp bằng bộ offset hiện có; chỉ mở qua cột thường khi hành lang nằm trong bê tông gối. Gối kê, gối bê tông và đầu tự do giữ đầu thanh trong dầm.
    ''' </summary>
    Private Function RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Get_Region(spanIndex As Integer, firstSpanIndex As Integer, lastSpanIndex As Integer) As List(Of cSTR_Point)
        Dim region = List_Region_Beam(spanIndex)
        Dim minimumX As Decimal = region.Min(Function(point) point.X)
        Dim maximumX As Decimal = region.Max(Function(point) point.X)
        Dim axisX As Decimal = SYS_ConfigBeam.List_Beam.Take(spanIndex).Sum(Function(value) value.Length)
        For Each isStart As Boolean In New Boolean() {True, False}
            Dim supportIndex As Integer = spanIndex + 1
            Dim face As Decimal = maximumX
            Dim desired As Decimal = face + SYS_Config_Settings.Typical_Mid_Len + A_BV
            If spanIndex < lastSpanIndex Then desired = axisX + SYS_ConfigBeam.List_Beam(spanIndex).Length + A_BV
            If isStart Then
                supportIndex = spanIndex
                face = minimumX
                desired = face - SYS_Config_Settings.Typical_Mid_Len - A_BV
                If spanIndex > firstSpanIndex Then desired = axisX - A_BV
            End If
            Dim support = SYS_ConfigBeam.List_Support(supportIndex)
            Select Case support.type
                Case ENUM_BeamSupportType.COLUMN, ENUM_BeamSupportType.COLUMN_TOP, ENUM_BeamSupportType.WALL, ENUM_BeamSupportType.BEAM
                Case Else
                    Continue For
            End Select
            Dim supportRegion = List_Region_Support(supportIndex)
            If supportRegion Is Nothing OrElse supportRegion.Count < 3 Then Continue For
            desired = Math.Max(supportRegion.Min(Function(point) point.X), Math.Min(supportRegion.Max(Function(point) point.X), desired))
            Dim bottom As Decimal
            Dim top As Decimal
            If Not RCB_Render_Ex_Try_Get_Vertical_Limits(region, face, bottom, top) Then Continue For
            If Not RCB_Render_Ex_Anchor_Cut_Region_Contains_Rectangle(supportRegion, Math.Min(face, desired), Math.Max(face, desired), bottom, top) Then Continue For
            If isStart Then
                minimumX = desired
            Else
                maximumX = desired
            End If
        Next
        Dim profile As New cSTR_RCB_Segment With {.region_id = SYS_ConfigBeam.List_Beam(spanIndex).id}
        Return RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Get_Covered_Region(profile, A_BV, minimumX, maximumX)
    End Function

    ''' <summary>
    ''' Cắt một hàng ngang tại mọi giao biên của miền đã trừ ABV; trả từng khoảng nằm trong bê tông, không nối qua vùng rỗng hay dịch cao độ thanh.
    ''' </summary>
    Private Function RCB_Render_Ex_Draw_Middle_Bar_Group_Ex_Clip_Row(region As List(Of cSTR_Point), y As Decimal) As List(Of cSTR_Line)
        Dim result As New List(Of cSTR_Line)
        Dim stations As New List(Of Decimal)
        Dim ray As New cSTR_Line(region.Min(Function(point) point.X), y, region.Max(Function(point) point.X), y)
        For Each edge In Get_BoundLines_of_Regions(region)
            If y < Math.Min(edge.Y1, edge.Y2) OrElse y > Math.Max(edge.Y1, edge.Y2) Then Continue For
            If Math.Abs(edge.Y2 - edge.Y1) <= 0.000000001D Then
                stations.Add(edge.X1)
                stations.Add(edge.X2)
            Else
                Dim intersection = Return_Giao_Diem_Hai_Doan_Thang(ray, edge)
                If intersection IsNot Nothing Then stations.Add(intersection.X)
            End If
        Next
        stations = stations.Distinct().OrderBy(Function(value) value).ToList()
        For index As Integer = 1 To stations.Count - 1
            Dim startX As Decimal = stations(index - 1)
            Dim endX As Decimal = stations(index)
            If endX - startX <= 0.001D Then Continue For
            Dim midpoint As New cSTR_Point((startX + endX) / 2D, y)
            If RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Is_Inside_Cover(midpoint, region) Then
                result.Add(New cSTR_Line(startX, y, endX, y))
            End If
        Next
        Return result
    End Function

#End Region

#Region "10 - Dam phu va tru"

    ''' <summary>
    ''' Dựng dầm phụ hoặc trụ tại các vị trí nội bộ của từng nhịp, kèm cốt đai gia cường hoặc cốt treo theo dữ liệu đã lưu trong nhịp.
    ''' </summary>
    Friend Sub RCB_Render_Ex_SubPoints()
        Dim msg_error As New List(Of String)()
        Dim hangerBars = clsRCB_StirrupLayout.Collect_Hanger_Bars_Ex_Collect_Shapes(SYS_ConfigBeam, SYS_Config_Settings, msg_error)
        If msg_error.Count > 0 Then
            Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
        End If
        Dim spanStartX As Decimal = 0D
        For spanIndex As Integer = 0 To SYS_ConfigBeam.List_Beam.Count - 1
            Dim span As cSTR_RCB_BEAM = SYS_ConfigBeam.List_Beam(spanIndex)
            If span.SubPoints IsNot Nothing Then
                For Each subPoint In span.SubPoints.OrderBy(Function(value) value.X)
                    RCB_Render_Ex_SubPoint(spanIndex, spanStartX, subPoint, hangerBars)
                Next
            End If
            spanStartX += span.Length
        Next
    End Sub

    ''' <summary>
    ''' Dựng một cấu kiện giao dầm tại X cục bộ; trụ nhô lên khỏi biên trên, dầm phụ thể hiện phần giao xuống dưới và vùng thép chống cắt.
    ''' </summary>
    Private Sub RCB_Render_Ex_SubPoint(spanIndex As Integer, spanStartX As Decimal, subPoint As cSTR_RCB_SubPoint, hangerBars As List(Of cSTR_RCB_HangerBar))
        If subPoint Is Nothing OrElse subPoint.Section Is Nothing Then
            Return
        End If
        Dim axisX As Decimal = spanStartX + subPoint.X
        Dim leftX As Decimal = axisX - subPoint.Section.Dx
        Dim rightX As Decimal = leftX + subPoint.Section.B
        Dim topY As Decimal = RCB_Render_Ex_SubPoint_Get_Boundary_Y(spanIndex, axisX, True)
        Dim bottomY As Decimal = RCB_Render_Ex_SubPoint_Get_Boundary_Y(spanIndex, axisX, False)
        Dim axisBottomY As Decimal = bottomY - 500D
        If subPoint.Type = ENUM_RCB_SubPoint_Type.Pillar Then
            axisBottomY = RCB_Render_Ex_SubPoint_Ex_Get_Axis_Bottom_Y(spanIndex, axisX, topY) - 100D
        End If
        Data_Object.Add_Line(axisX, topY + 500D, axisX, axisBottomY, ENUM_DrawingObjectLayer.DIM, $"RCB_SUBPOINT_AXIS_{spanIndex}_{subPoint.id}")
        If subPoint.DisplayMode = ENUM_RCB_SubPoint_Display_Mode.DetailCallout Then
            RCB_Render_Ex_SubPoint_Detail_Callout(spanIndex, leftX, rightX, topY, bottomY, subPoint)
            Return
        End If
        If subPoint.Type = ENUM_RCB_SubPoint_Type.Pillar Then
            Dim pillarTop As Decimal = topY + subPoint.Section.H
            Data_Object.Add_Line(leftX, topY, leftX, pillarTop, ENUM_DrawingObjectLayer.BORDER, $"RCB_SUBPOINT_{spanIndex}_{subPoint.id}")
            Data_Object.Add_Line(rightX, topY, rightX, pillarTop, ENUM_DrawingObjectLayer.BORDER, $"RCB_SUBPOINT_{spanIndex}_{subPoint.id}")
            Data_Object.Add_BreakLine(New cSTR_Point(leftX, pillarTop), New cSTR_Point(rightX, pillarTop), SYS_Config_Settings.DrawScale)
        Else
            RCB_Render_Ex_SubPoint_Ex_Draw_Secondary_Beam(spanIndex, leftX, rightX, topY, bottomY, subPoint)
        End If
        If subPoint.HasShearReinforcement Then
            If subPoint.ReinforcementType = ENUM_RCB_SubPoint_Reinforcement_Type.Stirrup Then
                RCB_Render_Ex_SubPoint_Stirrups(spanIndex, leftX, rightX, topY, bottomY, subPoint)
            Else
                RCB_Render_Ex_SubPoint_Hanger(spanIndex, leftX, rightX, topY, bottomY, subPoint, hangerBars)
            End If
        End If
    End Sub

    ''' <summary>Vẽ dầm phụ theo các lớp nét mặt đứng của RCB Net khi nhịp có sàn trái.</summary>
    Private Sub RCB_Render_Ex_SubPoint_Ex_Draw_Secondary_Beam(spanIndex As Integer, leftX As Decimal, rightX As Decimal, topY As Decimal, bottomY As Decimal, subPoint As cSTR_RCB_SubPoint)
        Dim slab = SYS_ConfigBeam.List_Beam(spanIndex).Slab?.Left
        If slab Is Nothing OrElse Not slab.IsEnabled OrElse slab.Thickness <= 0D Then Return

        Dim slabTop As Decimal = topY - slab.OffsetFromBeamTop
        Dim slabBottom As Decimal = slabTop - slab.Thickness
        Dim secondaryBottom As Decimal = topY - subPoint.Section.H
        Dim intersectionBottom As Decimal = Math.Max(secondaryBottom, bottomY)
        Dim tag As String = $"RCB_SUBPOINT_{spanIndex}_{subPoint.id}"

        For Each edgeX As Decimal In {leftX, rightX}
            If slab.OffsetFromBeamTop > 0D Then
                Data_Object.Add_Line(edgeX, topY, edgeX, slabTop, ENUM_DrawingObjectLayer.HIDDEN, tag)
            End If
            If slab.OffsetFromBeamTop > 0D AndAlso slabBottom = bottomY Then Continue For
            If slabBottom <> intersectionBottom Then
                Data_Object.Add_Line(edgeX, slabBottom, edgeX, intersectionBottom, ENUM_DrawingObjectLayer.HIDDEN, tag)
            End If
            If secondaryBottom < bottomY Then
                Dim sideLayer As ENUM_DrawingObjectLayer = ENUM_DrawingObjectLayer.HIDDEN
                If slab.OffsetFromBeamTop > 0D Then sideLayer = ENUM_DrawingObjectLayer.BORDER
                Data_Object.Add_Line(edgeX, bottomY, edgeX, secondaryBottom, sideLayer, tag)
            End If
        Next

        Dim bottomLayer As ENUM_DrawingObjectLayer = ENUM_DrawingObjectLayer.BORDER
        If secondaryBottom > bottomY Then bottomLayer = ENUM_DrawingObjectLayer.HIDDEN
        Data_Object.Add_Line(leftX, secondaryBottom, rightX, secondaryBottom, bottomLayer, tag)
    End Sub

    ''' <summary>
    ''' Tìm giao điểm gần nhất phía dưới biên trên trên đúng đoạn mép đáy của nhịp tại tim trụ, đơn vị mm; không nhận giao với phần kéo dài và không sửa cache hình học.
    ''' </summary>
    Private Function RCB_Render_Ex_SubPoint_Ex_Get_Axis_Bottom_Y(spanIndex As Integer, axisX As Decimal, topY As Decimal) As Decimal
        Dim spanId As Integer = SYS_ConfigBeam.List_Beam(spanIndex).id
        Dim nearestY As Decimal? = Nothing
        Dim axis As New cSTR_Line(axisX, topY, axisX, topY - 1D)
        For Each segment As cSTR_RCB_Segment In List_Segment_Bottom
            If segment.region_id <> spanId Then Continue For
            Dim minimumX As Decimal = Math.Min(segment.StartPoint.X, segment.EndPoint.X)
            Dim maximumX As Decimal = Math.Max(segment.StartPoint.X, segment.EndPoint.X)
            If axisX < minimumX OrElse axisX > maximumX Then Continue For
            Dim edge As New cSTR_Line(segment.StartPoint, segment.EndPoint)
            Dim intersection As cSTR_Point = Nothing
            If minimumX = maximumX Then
                Dim minimumY As Decimal = Math.Min(segment.StartPoint.Y, segment.EndPoint.Y)
                Dim maximumY As Decimal = Math.Max(segment.StartPoint.Y, segment.EndPoint.Y)
                If minimumY > topY Then Continue For
                intersection = New cSTR_Point(axisX, Math.Min(topY, maximumY))
            Else
                intersection = Return_Giao_Diem_Hai_Doan_Thang(axis, edge)
                If intersection Is Nothing OrElse Not edge.Check_ChuaPointSongSong(intersection) Then Continue For
            End If
            If intersection.Y > topY Then Continue For
            If Not nearestY.HasValue OrElse intersection.Y > nearestY.Value Then
                nearestY = intersection.Y
            End If
        Next
        If Not nearestY.HasValue Then
            Throw New InvalidOperationException("Không tìm thấy giao điểm tim trụ với mép đáy dầm tại X = " & axisX.ToString("0.##", Globalization.CultureInfo.InvariantCulture) & " mm.")
        End If
        Return nearestY.Value
    End Function

    ''' <summary>
    ''' Giữ khung vùng chi tiết gia cường tại dầm phụ/trụ; giai đoạn hiện tại không thêm chữ ghi chú.
    ''' </summary>
    Private Sub RCB_Render_Ex_SubPoint_Detail_Callout(spanIndex As Integer, leftX As Decimal, rightX As Decimal, topY As Decimal, bottomY As Decimal, subPoint As cSTR_RCB_SubPoint)
        Dim padding As Decimal = 50D
        Dim outline As New List(Of cSTR_Point) From {
            New cSTR_Point(leftX - padding, topY + padding),
            New cSTR_Point(rightX + padding, topY + padding),
            New cSTR_Point(rightX + padding, bottomY - padding),
            New cSTR_Point(leftX - padding, bottomY - padding)
        }
        Dim identity As String = $"RCB_SUBPOINT_CALLOUT_{spanIndex}_{subPoint.id}"
        Dim rectangle = Data_Object.Add_Polyline(outline, ENUM_DrawingObjectLayer.CHI, is_closed:=True)
        rectangle.xdata = identity

    End Sub

    ''' <summary>
    ''' Dựng số đai gia cường đã khai báo về hai phía cấu kiện với bước legacy 50 mm.
    ''' </summary>
    Private Sub RCB_Render_Ex_SubPoint_Stirrups(spanIndex As Integer, leftX As Decimal, rightX As Decimal, topY As Decimal, bottomY As Decimal, subPoint As cSTR_RCB_SubPoint)
        Dim cover As Decimal = 25D
        Dim span As cSTR_RCB_BEAM = SYS_ConfigBeam.List_Beam(spanIndex)
        Dim info As New cSTR_BAR_INFO With {.N = subPoint.BarCount, .Fi = subPoint.BarFi}
        For index As Integer = 1 To subPoint.BarCount
            Dim offset As Decimal = index * 50D
            Dim leftBottomY As Decimal = bottomY + cover
            Dim leftTopY As Decimal = topY - cover
            Dim rightBottomY As Decimal = leftBottomY
            Dim rightTopY As Decimal = leftTopY
            If RCB_Render_Ex_Add_Stirrup_Station_Ex_Local_Limits(span, leftX - offset, cover, leftBottomY, leftTopY) Then
                Dim points As New List(Of cSTR_Point) From {New cSTR_Point(leftX - offset, leftBottomY), New cSTR_Point(leftX - offset, leftTopY)}
                Draw_Rebar(Data_Object, points, info, ENUM_DrawingObjectType.Line, ENUM_DrawingObjectLayer.STIRRUP, $"RCB_SUBPOINT_STIRRUP_{spanIndex}_{subPoint.id}")
            End If
            If RCB_Render_Ex_Add_Stirrup_Station_Ex_Local_Limits(span, rightX + offset, cover, rightBottomY, rightTopY) Then
                Dim points As New List(Of cSTR_Point) From {New cSTR_Point(rightX + offset, rightBottomY), New cSTR_Point(rightX + offset, rightTopY)}
                Draw_Rebar(Data_Object, points, info, ENUM_DrawingObjectType.Line, ENUM_DrawingObjectLayer.STIRRUP, $"RCB_SUBPOINT_STIRRUP_{spanIndex}_{subPoint.id}")
            End If
        Next
    End Sub

    ''' <summary>
    ''' Dựng cốt treo 5 đoạn theo RCB Net: neo ngang, xiên với chạy ngang bằng nửa độ chênh cao, ngang dưới, rồi đối xứng.
    ''' </summary>
    Private Sub RCB_Render_Ex_SubPoint_Hanger(spanIndex As Integer, leftX As Decimal, rightX As Decimal, topY As Decimal, bottomY As Decimal, subPoint As cSTR_RCB_SubPoint, hangerBars As List(Of cSTR_RCB_HangerBar))
        Dim points = clsRCB_StirrupLayout.Build_Hanger_Path(leftX, rightX, topY, bottomY)
        Dim info As New cSTR_BAR_INFO With {.N = subPoint.BarCount, .Fi = subPoint.BarFi}
        Draw_Rebar(Data_Object, points, info, ENUM_DrawingObjectType.Polyline, ENUM_DrawingObjectLayer.STEEL, $"RCB_SUBPOINT_HANGER_{spanIndex}_{subPoint.id}_{subPoint.BarCount}D{subPoint.BarFi}")
    End Sub

    ''' <summary>
    ''' Nội suy cao độ biên trên hoặc dưới của nhịp tại X toàn cục; trả 0 nếu không tìm thấy đoạn bao X.
    ''' </summary>
    Private Function RCB_Render_Ex_SubPoint_Get_Boundary_Y(spanIndex As Integer, x As Decimal, isTop As Boolean) As Decimal
        Dim spanId As Integer = SYS_ConfigBeam.List_Beam(spanIndex).id
        Dim segments As List(Of cSTR_RCB_Segment) = If(isTop, List_Segment_Top, List_Segment_Bottom)
        For Each segment In segments.Where(Function(value) value.region_id = spanId)
            Dim minX As Decimal = Math.Min(segment.StartPoint.X, segment.EndPoint.X)
            Dim maxX As Decimal = Math.Max(segment.StartPoint.X, segment.EndPoint.X)
            If x >= minX AndAlso x <= maxX Then
                Return RCB_Render_Ex_Interpolate_Segment_Y(segment, x)
            End If
        Next
        Return 0D
    End Function

#End Region

#Region "11 - Kich thuoc nhip"

    ''' <summary>
    ''' Dựng chuỗi DIM trên qua đầu cắt M/K/K3 và tim dầm phụ/trụ, đơn vị mm. Với Type3 giật lên, L1 chiếm đoạn từ đầu ngoài đến bậc và chuỗi tiếp tục từ bậc trên cùng hàng.
    ''' </summary>
    Friend Sub Draw_Reinforcement_Dimensions(originY As Decimal, dimensionFoot As Decimal)
        Dim detached As Boolean = SYS_ConfigBeam.ShowDetachedLongitudinalBars
        Dim reinforcementEnds As New List(Of Decimal)()
        If Not detached AndAlso SYS_ConfigBeam.Design IsNot Nothing Then
            For Each bar As cSTR_Beam_Bar_Info In SYS_ConfigBeam.Design
                If bar.Layer_ID <> ENUM_Beam_Bar_Layer.TOP Then
                    Continue For
                End If
                Select Case bar.Loc_ID
                    Case ENUM_Beam_Bar_Loc.M_BAR, ENUM_Beam_Bar_Loc.K_BAR, ENUM_Beam_Bar_Loc.K3_BAR
                        Dim intervals As List(Of cSTR_Line) = clsRCB_RebarNotes.Get_Bar_Body_Intervals(bar.id)
                        If intervals.Count = 0 Then Continue For
                        Dim rendered = List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = bar.id)
                        If bar.HiddenPieces Is Nothing OrElse Not bar.HiddenPieces.Contains(0) Then
                            Draw_Reinforcement_Dimensions_Ex_Add_End(reinforcementEnds, bar.SNode, intervals.First().X1, rendered.Segment_List.First(), True)
                        End If
                        Dim lastPieceIndex As Integer = rendered.Segment_List.Count - 1
                        If bar.HiddenPieces Is Nothing OrElse Not bar.HiddenPieces.Contains(lastPieceIndex) Then
                            Draw_Reinforcement_Dimensions_Ex_Add_End(reinforcementEnds, bar.ENode, intervals.Last().X2, rendered.Segment_List.Last(), False)
                        End If
                End Select
            Next
        End If
        Dim type4SupportRanges As New List(Of cSTR_Line)()
        Dim type3IncomingSupportRanges As New List(Of cSTR_Line)()
        Dim supportAxisX As Decimal = 0D
        For spanIndex As Integer = 0 To SYS_ConfigBeam.List_Beam.Count - 1
            Dim span = SYS_ConfigBeam.List_Beam(spanIndex)
            If span.Type_Beam = ENUM_TYPE_NHANTHEP.Type4 AndAlso spanIndex < List_Region_Support.Count Then
                Dim support = List_Region_Support(spanIndex)
                If support.Count > 0 Then
                    Dim firstX = Math.Min(supportAxisX, support.Min(Function(point) point.X))
                    Dim lastX = Math.Max(supportAxisX, support.Max(Function(point) point.X))
                    type4SupportRanges.Add(New cSTR_Line(firstX, 0D, lastX, 0D))
                End If
            End If
            If spanIndex > 0 AndAlso span.Type_Beam = ENUM_TYPE_NHANTHEP.Type3 AndAlso
                SYS_ConfigBeam.List_Beam(spanIndex - 1).Type_Beam = ENUM_TYPE_NHANTHEP.Type2 Then
                Dim support = List_Region_Support(spanIndex)
                If support.Count > 0 Then
                    type3IncomingSupportRanges.Add(New cSTR_Line(support.Min(Function(point) point.X), 0D, supportAxisX, 0D))
                End If
            End If
            supportAxisX += span.Length
        Next
        Dim axisX As Decimal = 0D
        Dim type4Dimensions As New List(Of cSTR_DrawingDIM)()
        Dim rowDimensions As New List(Of cSTR_DrawingDIM)()
        For spanIndex As Integer = 0 To SYS_ConfigBeam.List_Beam.Count - 1
            Dim span As cSTR_RCB_BEAM = SYS_ConfigBeam.List_Beam(spanIndex)
            Dim nextAxisX As Decimal = axisX + span.Length
            Dim chainStartX As Decimal = axisX
            Dim risingStations As List(Of Decimal) = Nothing
            If clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(SYS_ConfigBeam, spanIndex, risingStations) Then
                chainStartX = axisX + risingStations(1)
                Dim leftX As Decimal = axisX + risingStations(0)
                Dim l1Identity As String = $"RCB_DIM_PROFILE_{span.id}_L1"
                RCB_Render_Ex_Add_Dimension_X(leftX, chainStartX, originY, dimensionFoot, l1Identity, ENUM_SideValue.TopLeft)
            End If
            Dim stations As New List(Of Decimal) From {nextAxisX}
            stations.Add(chainStartX)
            For Each endX As Decimal In reinforcementEnds
                If endX > chainStartX + 0.001D AndAlso endX < nextAxisX - 0.001D Then
                    If type4SupportRanges.Any(Function(range) endX >= range.X1 - 0.001D AndAlso endX <= range.X2 + 0.001D) Then Continue For
                    If type3IncomingSupportRanges.Any(Function(range) endX >= range.X1 - 0.001D AndAlso endX < range.X2) Then Continue For
                    stations.Add(endX)
                End If
            Next
            If span.SubPoints IsNot Nothing Then
                For Each subPoint As cSTR_RCB_SubPoint In span.SubPoints
                    If subPoint Is Nothing Then Continue For
                    Dim subPointX As Decimal = axisX + subPoint.X
                    If subPointX > chainStartX + 0.001D AndAlso subPointX < nextAxisX - 0.001D Then
                        stations.Add(subPointX)
                    End If
                Next
            End If
            If detached AndAlso stations.Count = 2 Then
                axisX = nextAxisX
                Continue For
            End If
            Dim identity As String = "RCB_DIM_REINFORCEMENT"
            If detached Then identity = "RCB_DIM_UPPER_GEOMETRY"
            stations.Sort()
            Dim previousX As Decimal = stations(0)
            For stationIndex As Integer = 1 To stations.Count - 1
                Dim currentX As Decimal = stations(stationIndex)
                If currentX - previousX <= 0.001D Then Continue For
                Dim dimension = RCB_Render_Ex_Add_Dimension_X(previousX, currentX, originY, dimensionFoot, identity, ENUM_SideValue.TopLeft)
                rowDimensions.Add(dimension)
                If span.Type_Beam = ENUM_TYPE_NHANTHEP.Type4 AndAlso Not detached Then type4Dimensions.Add(dimension)
                previousX = currentX
            Next
            axisX = nextAxisX
        Next
        clsRCB_DimensionLayout.Place_Short_Labels(type4Dimensions, rowDimensions, 1)
    End Sub

    ''' <summary>Thêm mốc đầu cắt thực theo mm; dùng bộ nhận diện nút gối sẵn có để loại đầu Kieu2 neo vào gối, kể cả nút lưu bằng trạm nhịp. Không suy mốc DIM từ đoạn móc neo.</summary>
    Private Sub Draw_Reinforcement_Dimensions_Ex_Add_End(stations As List(Of Decimal), node As cSTR_Beam_Bar_Node, endX As Decimal, Optional piece As cSTR_Beam_Bar_Rendered_Segment = Nothing, Optional isStart As Boolean = False)
        For supportIndex As Integer = 0 To SYS_ConfigBeam.List_Support.Count - 1
            If RCB_Render_Ex_Anchor_Node_Is_At_Support(node, supportIndex) Then Return
        Next
        If piece IsNot Nothing AndAlso Draw_Reinforcement_Dimensions_Ex_Is_Slope_Anchor_End(piece, isStart, endX) Then Return
        stations.Add(endX)
    End Sub

    ''' <summary>Bỏ mốc chiếu đầu neo xiên Type4, giữ các mốc đầu cắt ngang và mốc hình học của chuỗi DIM.</summary>
    Private Function Draw_Reinforcement_Dimensions_Ex_Is_Slope_Anchor_End(piece As cSTR_Beam_Bar_Rendered_Segment, isStart As Boolean, endX As Decimal) As Boolean
        Dim points = clsRCB_RebarNotes.Get_Piece_Body_Points(piece)
        If points.Count < 2 Then Return False
        Dim tip = points.Last()
        Dim adjacent = points(points.Count - 2)
        If isStart Then
            tip = points.First()
            adjacent = points(1)
        End If
        Dim dx = tip.X - adjacent.X
        Dim dy = tip.Y - adjacent.Y
        If Math.Abs(tip.X - endX) > 0.001D OrElse Math.Abs(dx) <= 0.001D OrElse Math.Abs(dy) <= 0.001D Then Return False
        For Each face In List_Segment_Top
            If face.Profile Is Nothing OrElse RCB_Render_Ex_IsVerticalSegment(face) OrElse face.StartPoint.Y = face.EndPoint.Y Then Continue For
            If Math.Min(tip.X, adjacent.X) > face.EndPoint.X OrElse Math.Max(tip.X, adjacent.X) < face.StartPoint.X Then Continue For
            Dim beamType As ENUM_TYPE_NHANTHEP
            If Not RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Try_Get_Beam_Type(face, beamType) OrElse beamType <> ENUM_TYPE_NHANTHEP.Type4 Then Continue For
            Dim profileSlope = (face.EndPoint.Y - face.StartPoint.Y) / (face.EndPoint.X - face.StartPoint.X)
            If Math.Abs(dy / dx - profileSlope) <= 0.001D Then Return True
        Next
        Return False
    End Function

    ''' <summary>Dựng DIM gia cường từ thân thép thực, bỏ đầu neo gối và mảnh ẩn. Type3 giật lên như D2 chỉ giữ DIM dưới trước dốc và đo các đoạn ngang chọn lọc trên một hàng riêng.</summary>
    Friend Sub Draw_Bottom_Dimensions()
        Dim reinforcementEnds As New List(Of Decimal)()
        For Each bar As cSTR_Beam_Bar_Info In SYS_ConfigBeam.Design
            If bar.Layer_ID <> ENUM_Beam_Bar_Layer.BOTTOM Then Continue For
            If bar.Loc_ID <> ENUM_Beam_Bar_Loc.M_BAR AndAlso bar.Loc_ID <> ENUM_Beam_Bar_Loc.K_BAR AndAlso bar.Loc_ID <> ENUM_Beam_Bar_Loc.K3_BAR Then Continue For
            Dim intervals = clsRCB_RebarNotes.Get_Bar_Body_Intervals(bar.id)
            If intervals.Count = 0 Then Continue For
            Dim rendered = List_Beam_Rebar_Rendered.First(Function(item) item.bar_id = bar.id)
            If bar.HiddenPieces Is Nothing OrElse Not bar.HiddenPieces.Contains(0) Then
                Draw_Reinforcement_Dimensions_Ex_Add_End(reinforcementEnds, bar.SNode, intervals.First().X1)
            End If
            Dim lastPieceIndex As Integer = rendered.Segment_List.Count - 1
            If bar.HiddenPieces Is Nothing OrElse Not bar.HiddenPieces.Contains(lastPieceIndex) Then
                Draw_Reinforcement_Dimensions_Ex_Add_End(reinforcementEnds, bar.ENode, intervals.Last().X2)
            End If
        Next
        Dim spanStartX As Decimal = 0D
        Dim dimensionFoot As Decimal = 1.2D * Math.Max(1, SYS_Config_Settings.DrawScale)
        For spanIndex As Integer = 0 To SYS_ConfigBeam.List_Beam.Count - 1
            Dim span = SYS_ConfigBeam.List_Beam(spanIndex)
            Dim region = List_Region_Beam(spanIndex)
            Dim clearStartX As Decimal = Math.Max(region.Min(Function(point) point.X), spanStartX + clsRCB_SectionLayout.GetLeftClearDistance(SYS_ConfigBeam, spanIndex))
            Dim clearEndX As Decimal = Math.Min(region.Max(Function(point) point.X), spanStartX + clsRCB_SectionLayout.GetRightClearDistance(SYS_ConfigBeam, spanIndex))
            If clearEndX > clearStartX Then
                Dim originY As Decimal = region.Min(Function(point) point.Y) + 4D * dimensionFoot
                Dim identity As String = "RCB_DIM_BOTTOM_REINFORCEMENT_" & spanIndex.ToString(Globalization.CultureInfo.InvariantCulture)
                Dim risingStations As List(Of Decimal) = Nothing
                If clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(SYS_ConfigBeam, spanIndex, risingStations) AndAlso
                    Draw_Bottom_Dimensions_Ex_Draw_Rising(risingStations, clearStartX, clearEndX, dimensionFoot) Then
                    Dim lowStations = reinforcementEnds.Where(Function(x) x > clearStartX + 0.001D AndAlso x < risingStations(2) - 0.001D).ToList()
                    lowStations.Add(clearStartX)
                    Draw_Bottom_Dimensions_Ex_Draw_Chain(lowStations, originY, dimensionFoot, identity & "_LEFT")
                    spanStartX += span.Length
                    Continue For
                End If
                Dim middleX As Decimal = (clearStartX + clearEndX) / 2D
                Dim leftStations As New List(Of Decimal) From {clearStartX}
                Dim rightStations As New List(Of Decimal) From {clearEndX}
                For Each endX As Decimal In reinforcementEnds
                    If endX <= clearStartX + 0.001D OrElse endX >= clearEndX - 0.001D Then Continue For
                    If endX <= middleX Then
                        leftStations.Add(endX)
                    Else
                        rightStations.Add(endX)
                    End If
                Next
                Dim raisedPlateau As cSTR_RCB_Segment = Nothing
                If span.Type_Beam = ENUM_TYPE_NHANTHEP.Type4 Then
                    Dim bottom = List_Segment_Bottom.Where(Function(segment) segment.region_id = span.id).ToList()
                    If bottom.Any(Function(segment) segment.Profile IsNot Nothing AndAlso
                        Math.Abs(segment.EndPoint.Y - segment.StartPoint.Y) > 0.001D) Then
                        Dim lowestY As Decimal = region.Min(Function(point) point.Y)
                        raisedPlateau = bottom.Where(Function(segment) segment.EndPoint.X > segment.StartPoint.X AndAlso
                            segment.StartPoint.Y > lowestY + 0.001D AndAlso segment.StartPoint.Y.KCS_Equals(segment.EndPoint.Y, 0.001D)).
                            OrderByDescending(Function(segment) segment.StartPoint.Y).FirstOrDefault()
                    End If
                End If
                Draw_Bottom_Dimensions_Ex_Draw_Chain(leftStations, originY, dimensionFoot, identity & "_LEFT", raisedPlateau)
                Draw_Bottom_Dimensions_Ex_Draw_Chain(rightStations, originY, dimensionFoot, identity & "_RIGHT", raisedPlateau)
            End If
            spanStartX += span.Length
        Next
    End Sub

    ''' <summary>Dựng hai DIM K/K3 dưới cách tim thép ngang cao nhất phía đáy cao 2 mm giấy.</summary>
    Private Function Draw_Bottom_Dimensions_Ex_Draw_Rising(stations As List(Of Decimal), clearStartX As Decimal, clearEndX As Decimal, dimensionFoot As Decimal) As Boolean
        Dim stepX As Decimal = stations(1)
        Dim slopeStartX As Decimal = stations(2)
        Dim slopeEndX As Decimal = stations(3)
        Dim lowTopY As Decimal = clsRCB_RebarNotes.Get_Local_Beam_Face((stations(0) + stepX) / 2D, ENUM_Beam_Bar_Layer.TOP, 0)
        Dim hasLowMainEnd As Boolean = False
        Dim highestBottomBarY As Decimal = Decimal.MinValue
        For Each bar In SYS_ConfigBeam.Design
            Dim isBottom As Boolean = bar.Layer_ID = ENUM_Beam_Bar_Layer.BOTTOM
            Dim isTopI As Boolean = bar.Layer_ID = ENUM_Beam_Bar_Layer.TOP AndAlso bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR
            If Not isBottom AndAlso Not isTopI Then Continue For
            Dim rendered = List_Beam_Rebar_Rendered.FirstOrDefault(Function(item) item.bar_id = bar.id)
            If rendered Is Nothing Then Continue For
            If isBottom Then
                For Each piece In rendered.Segment_List
                    For Each body In clsRCB_RebarNotes.Get_Piece_Horizontal_Intervals(piece, 0D)
                        If body.X2 <= slopeEndX OrElse body.X1 >= clearEndX Then Continue For
                        highestBottomBarY = Math.Max(highestBottomBarY, body.Y1)
                    Next
                Next
                Continue For
            End If
            Dim bodyY As Decimal = lowTopY - molRender_Support.RCB_Render_Ex_Anchor_Get_Layer_Cover(bar, forDrawing:=True)
            For Each piece In rendered.Segment_List
                Dim segments = clsRCB_RebarNotes.Get_Piece_Horizontal_Intervals(piece, 0D)
                Dim sameHeight = segments.Where(Function(segment) Math.Abs(segment.Y1 - bodyY) <= 0.001D).ToList()
                For Each body In Merge_Horizontal_Intervals(sameHeight)
                    If body.X1 <= stepX + 0.001D AndAlso body.X2 > stepX + 0.001D AndAlso body.X2 < slopeStartX - 0.001D Then
                        hasLowMainEnd = True
                    End If
                Next
            Next
        Next
        If Not hasLowMainEnd OrElse highestBottomBarY = Decimal.MinValue Then Return False

        Dim pairs = clsRCB_RebarNotes.Get_Rising_KK3_Pairs(stations)
        If pairs.Count = 0 Then Return False
        Dim pair = pairs(0)
        Dim measureStartX As Decimal = Math.Max(clearStartX, pair.StartX)
        If pair.EndX - measureStartX <= 0.001D OrElse clearEndX - pair.FarEndX <= 0.001D Then Return False

        Dim drawScale = Math.Max(1, SYS_Config_Settings.DrawScale)
        Dim lowerOriginY As Decimal = highestBottomBarY + 2D * drawScale - dimensionFoot
        Dim lowerIdentity As String = clsRCB_SplitPresentation.Rising_Reinforcement_Row_Identity
        RCB_Render_Ex_Add_Dimension_X(measureStartX, pair.EndX, lowerOriginY, dimensionFoot, lowerIdentity, ENUM_SideValue.TopLeft)
        RCB_Render_Ex_Add_Dimension_X(pair.FarEndX, clearEndX, lowerOriginY, dimensionFoot, lowerIdentity, ENUM_SideValue.TopLeft)
        Return True
    End Function

    ''' <summary>Sắp mốc cùng phía theo X và DIM các khoảng liên tiếp, bỏ trùng 0,001 mm; không tạo DIM nối chéo hai phía hoặc DIM rỗng.</summary>
    Private Sub Draw_Bottom_Dimensions_Ex_Draw_Chain(stations As List(Of Decimal), originY As Decimal, dimensionFoot As Decimal, identity As String, Optional raisedPlateau As cSTR_RCB_Segment = Nothing)
        Dim exterior As New List(Of cSTR_DrawingDIM)()
        stations.Sort()
        Dim previousX As Decimal = stations(0)
        For index As Integer = 1 To stations.Count - 1
            Dim currentX As Decimal = stations(index)
            If currentX - previousX <= 0.001D Then Continue For
            If raisedPlateau IsNot Nothing AndAlso previousX < raisedPlateau.EndPoint.X - 0.001D AndAlso currentX > raisedPlateau.StartPoint.X + 0.001D Then
                Dim dimension = RCB_Render_Ex_Add_Dimension_X(previousX, currentX, originY, dimensionFoot, identity & "_TYPE4_EXTERIOR")
                Dim scale = Math.Max(1, SYS_Config_Settings.DrawScale)
                Dim lineY As Double = CDbl(raisedPlateau.StartPoint.Y - 8D * Get_TextHeight(scale))
                clsRCB_DimensionLayout.Set_Line_Y(dimension, Math.Min(lineY, CDbl(originY - dimensionFoot)))
                exterior.Add(dimension)
            Else
                RCB_Render_Ex_Add_Dimension_X(previousX, currentX, originY, dimensionFoot, identity, ENUM_SideValue.TopLeft)
            End If
            previousX = currentX
        Next
        clsRCB_DimensionLayout.Place_Short_Labels(exterior, exterior, -1)
    End Sub
    ''' <summary>
    ''' Đặt chuỗi mép trong gối - đầu xiên - cuối xiên - mép phải của Type3 giật lên dưới đáy thân 9 mm giấy.
    ''' Dùng mốc hình học cục bộ của dịch vụ đai, giữ thông số L2 trong editor và thêm DIM chuẩn vào đầu ra preview/CAD.
    ''' </summary>
    Friend Sub RCB_Render_Ex_Profile_Dimensions_Ex_Type3_Rising(lowerFoot As Decimal)
        For spanIndex As Integer = 0 To SYS_ConfigBeam.List_Beam.Count - 1
            Dim stations As List(Of Decimal) = Nothing
            If Not clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(SYS_ConfigBeam, spanIndex, stations) Then
                Continue For
            End If
            Dim span As cSTR_RCB_BEAM = SYS_ConfigBeam.List_Beam(spanIndex)
            Dim axisX As Decimal = clsFunc_RCB.Get_Span_Start_X(SYS_ConfigBeam, spanIndex)
            Dim identity As String = "RCB_DIM_PROFILE_" & span.id.ToString(Globalization.CultureInfo.InvariantCulture)
            Dim drawScale As Decimal = Math.Max(1, SYS_Config_Settings.DrawScale)
            Dim minimumY As Decimal = List_Region_Beam(spanIndex).Min(Function(point) point.Y)
            Dim lowerDimensionY As Decimal = minimumY - 9D * drawScale
            Dim lowerOriginY As Decimal = lowerDimensionY + lowerFoot
            Dim innerSupportX As Decimal = axisX + clsRCB_SectionLayout.GetLeftClearDistance(SYS_ConfigBeam, spanIndex)
            Dim slopeStartX As Decimal = axisX + stations(2)
            Dim slopeEndX As Decimal = axisX + stations(3)
            Dim rightX As Decimal = axisX + stations(4)
            RCB_Render_Ex_Add_Dimension_X(innerSupportX, slopeStartX, lowerOriginY, lowerFoot, identity & "_LOWER_0")
            RCB_Render_Ex_Add_Dimension_X(slopeStartX, slopeEndX, lowerOriginY, lowerFoot, identity & "_LOWER_1")
            RCB_Render_Ex_Add_Dimension_X(slopeEndX, rightX, lowerOriginY, lowerFoot, identity & "_LOWER_2")
        Next
    End Sub

    ''' <summary>Đo chênh cốt Type1/Type2/Type4 từ cạnh chuyển tiếp thực và H1/H2 Type3 từ biên bê tông thực, chiều cao trái dầm móng đo tới đáy lớp lót dương; đặt cột trái ngoài cả vùng gối và chừa đầu dóng; chỉ thêm DIM vào đầu ra chung preview/CAD.</summary>
    Friend Sub RCB_Render_Ex_Profile_Dimensions()
        Dim axisX As Decimal = 0D
        Dim height As Decimal = TextHeight_MID
        For Each span As cSTR_RCB_BEAM In SYS_ConfigBeam.List_Beam
            If span.Type_Beam = ENUM_TYPE_NHANTHEP.Roof Then
                RCB_Render_Ex_Profile_Dimensions_Ex_Roof(span, axisX, height)
            End If
            If span.Type_Beam = ENUM_TYPE_NHANTHEP.Type1 Then
                Dim transitions = List_Segment_Top.Where(Function(segment) segment.region_id = span.id AndAlso segment.Profile IsNot Nothing AndAlso segment.Profile.IsType1Recess AndAlso segment.Profile.Top < 0D).ToList()
                Dim profileIndex As Integer = 0
                For Each transition In transitions
                    If transition.EndPoint.Y >= transition.StartPoint.Y - 0.001D Then Continue For
                    Dim identity As String = $"RCB_DIM_TYPE1_DROP_{span.id}_{profileIndex}"
                    RCB_Render_Ex_Profile_Dimensions_Ex_Add_Vertical(transition.EndPoint.X, transition.StartPoint.Y, transition.EndPoint.Y, 2D * height, ENUM_SideValue.BottomRight, identity)
                    profileIndex += 1
                Next
            End If
            If span.Type_Beam = ENUM_TYPE_NHANTHEP.Type2 Then
                Dim steps = List_Segment_Top.Where(Function(segment) segment.region_id = span.id AndAlso segment.Profile IsNot Nothing AndAlso Math.Abs(segment.StartPoint.X - segment.EndPoint.X) <= 0.001D AndAlso Math.Abs(segment.StartPoint.Y - segment.EndPoint.Y) > 0.001D).ToList()
                For stepIndex As Integer = 0 To steps.Count - 1
                    Dim stepSegment = steps(stepIndex)
                    Dim isRisingStep As Boolean = stepSegment.EndPoint.Y > stepSegment.StartPoint.Y
                    ' Vùng nhấn có cùng độ sâu ở hai mép; ghi kích thước tại mép hạ.
                    If isRisingStep AndAlso stepSegment.Profile.IsType1Recess AndAlso stepSegment.Profile.Top < 0D Then
                        Dim hasMatchingDrop = steps.Any(Function(stepEdge) Object.ReferenceEquals(stepEdge.Profile, stepSegment.Profile) AndAlso
                            stepEdge.StartPoint.Y = stepSegment.EndPoint.Y AndAlso stepEdge.EndPoint.Y = stepSegment.StartPoint.Y)
                        If hasMatchingDrop Then Continue For
                    End If
                    Dim side As ENUM_SideValue = ENUM_SideValue.BottomRight
                    If isRisingStep Then side = ENUM_SideValue.TopLeft
                    Dim identity As String = $"RCB_DIM_TYPE2_DROP_{span.id}_{stepIndex}"
                    RCB_Render_Ex_Profile_Dimensions_Ex_Add_Vertical(stepSegment.EndPoint.X, stepSegment.StartPoint.Y, stepSegment.EndPoint.Y, 2D * height, side, identity)
                Next
            End If
            If span.Type_Beam = ENUM_TYPE_NHANTHEP.Type4 Then
                Dim slopes = List_Segment_Bottom.Where(Function(segment) segment.region_id = span.id AndAlso segment.Profile IsNot Nothing AndAlso Math.Abs(segment.EndPoint.Y - segment.StartPoint.Y) > 0.001D).ToList()
                For slopeIndex As Integer = 0 To slopes.Count - 1
                    Dim slope = slopes(slopeIndex)
                    Dim dimensionX As Decimal = slope.StartPoint.X
                    Dim side As ENUM_SideValue = ENUM_SideValue.TopLeft
                    If slope.EndPoint.Y > slope.StartPoint.Y Then
                        dimensionX = slope.EndPoint.X
                        side = ENUM_SideValue.BottomRight
                    End If
                    Dim identity As String = $"RCB_DIM_TYPE4_DROP_{span.id}_{slopeIndex}"
                    RCB_Render_Ex_Profile_Dimensions_Ex_Add_Vertical(dimensionX, slope.StartPoint.Y, slope.EndPoint.Y, 2D * height, side, identity)
                Next
                RCB_Render_Ex_Profile_Dimensions_Ex_Quick_Slope(span, axisX, height)
            End If
            If span.Type_Beam = ENUM_TYPE_NHANTHEP.Type3 AndAlso Not span.HasRetainedProfiles Then
                Dim tops = List_Segment_Top.Where(Function(segment) segment.region_id = span.id).ToList()
                Dim bottoms = List_Segment_Bottom.Where(Function(segment) segment.region_id = span.id).ToList()
                Dim stepSegment = tops.FirstOrDefault(Function(segment) Math.Abs(segment.EndPoint.X - segment.StartPoint.X) < 0.001D AndAlso Math.Abs(segment.EndPoint.Y - segment.StartPoint.Y) > 0.001D)
                Dim slope = bottoms.FirstOrDefault(Function(segment) segment.Profile IsNot Nothing AndAlso segment.EndPoint.X - segment.StartPoint.X > 0.001D AndAlso Math.Abs(segment.EndPoint.Y - segment.StartPoint.Y) > 0.001D)
                Dim firstTop = tops.FirstOrDefault(Function(segment) segment.EndPoint.X - segment.StartPoint.X > 0.001D)
                Dim firstBottom = bottoms.FirstOrDefault(Function(segment) segment.EndPoint.X - segment.StartPoint.X > 0.001D)
                If firstTop IsNot Nothing AndAlso firstBottom IsNot Nothing Then
                    Dim spanIndex As Integer = SYS_ConfigBeam.List_Beam.IndexOf(span)
                    Dim region = List_Region_Beam(spanIndex)
                    Dim leftX As Decimal = region.Min(Function(point) point.X)
                    If spanIndex < List_Region_Support.Count Then
                        Dim supportRegion = List_Region_Support(spanIndex)
                        If supportRegion IsNot Nothing AndAlso supportRegion.Count > 0 Then
                            leftX = Math.Min(leftX, supportRegion.Min(Function(point) point.X))
                        End If
                    End If
                    Dim objectGap As Decimal = Math.Max(0D, Get_DimSpace(Math.Max(1, SYS_Config_Settings.DrawScale)))
                    Dim identity As String = "RCB_DIM_PROFILE_" & span.id.ToString(Globalization.CultureInfo.InvariantCulture)
                    Dim bottomDimensionY As Decimal = firstBottom.StartPoint.Y
                    If SYS_ConfigBeam.IsFoundationBeam Then
                        bottomDimensionY -= Math.Max(0, kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Detail_LotMong_T1)
                    End If
                    Dim heightSide As ENUM_SideValue = ENUM_SideValue.TopLeft
                    Dim stepSide As ENUM_SideValue = ENUM_SideValue.BottomRight
                    If spanIndex > 0 Then
                        heightSide = ENUM_SideValue.BottomRight
                        stepSide = ENUM_SideValue.TopLeft
                    End If
                    Dim risingStations As List(Of Decimal) = Nothing
                    Dim isRisingBearing As Boolean = clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(SYS_ConfigBeam, spanIndex, risingStations)
                    Dim stepIdentity As String = identity & "_TOP_STEP"
                    If isRisingBearing Then
                        stepSide = heightSide
                        stepIdentity = identity & "_RISING_TOP_STEP"
                    End If
                    Dim followsType2 = spanIndex > 0 AndAlso SYS_ConfigBeam.List_Beam(spanIndex - 1).Type_Beam = ENUM_TYPE_NHANTHEP.Type2
                    Dim omitStartHeight = followsType2 AndAlso Math.Abs(firstTop.StartPoint.Y - bottomDimensionY - 500D) <= 0.001D
                    If Not omitStartHeight Then
                        RCB_Render_Ex_Profile_Dimensions_Ex_Add_Vertical(leftX, bottomDimensionY, firstTop.StartPoint.Y, 2D * height, heightSide, identity & "_START_HEIGHT", objectGap)
                    End If
                    If stepSegment IsNot Nothing Then
                        RCB_Render_Ex_Profile_Dimensions_Ex_Add_Vertical(leftX, stepSegment.StartPoint.Y, stepSegment.EndPoint.Y, 2D * height, stepSide, stepIdentity, objectGap)
                    End If
                    If slope IsNot Nothing Then
                        Dim side As ENUM_SideValue = ENUM_SideValue.TopLeft
                        Dim dimensionX As Decimal = slope.StartPoint.X
                        If slope.EndPoint.Y > slope.StartPoint.Y Then
                            side = ENUM_SideValue.BottomRight
                            dimensionX = slope.EndPoint.X
                        End If
                        RCB_Render_Ex_Profile_Dimensions_Ex_Add_Vertical(dimensionX, slope.StartPoint.Y, slope.EndPoint.Y, 2D * height, side, identity & "_BOTTOM_RISE", objectGap)
                    End If
                End If
            End If
            axisX += span.Length
        Next
    End Sub

    ''' <summary>Đo vị trí đỉnh L1 và độ chênh D1/D2 từ hai đầu lên đỉnh thực, không tạo trục hoặc gối ở đỉnh.</summary>
    Private Sub RCB_Render_Ex_Profile_Dimensions_Ex_Roof(span As cSTR_RCB_BEAM, axisX As Decimal, height As Decimal)
        Dim top = List_Segment_Top.Where(Function(segment) segment.region_id = span.id).ToList()
        If top.Count <> 2 Then Return
        Dim index As Integer = SYS_ConfigBeam.List_Beam.IndexOf(span)
        Dim leftSupport As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(index)
        Dim rightSupport As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(index + 1)
        Dim leftX As Decimal = axisX - leftSupport.section.Dx
        Dim rightX As Decimal = axisX + span.Length + rightSupport.section.B - rightSupport.section.Dx
        Dim peak As cSTR_Point = top(0).EndPoint
        Data_Object.Add_DIM_X(leftX, peak.X, peak.Y + 2D * height, 6D * height, ENUM_SideValue.TopLeft, SYS_Config_Settings.DrawScale)
        Dim dimension As cSTR_DrawingDIM = DirectCast(Data_Object.Last(), cSTR_DrawingDIM)
        dimension.text_string = (peak.X - leftX).ToString("0.##", Globalization.CultureInfo.InvariantCulture)
        dimension.dim_linear_factor = 1D
        dimension.xdata = "RCB_DIM_ROOF_L1_" & span.id.ToString(Globalization.CultureInfo.InvariantCulture)
        dimension.is_ForSelectObject = False
        RCB_Render_Ex_Profile_Dimensions_Ex_Add_Vertical(leftX, top(0).StartPoint.Y, peak.Y, 4D * height, ENUM_SideValue.TopLeft, "RCB_DIM_ROOF_D2_" & span.id.ToString(Globalization.CultureInfo.InvariantCulture))
        RCB_Render_Ex_Profile_Dimensions_Ex_Add_Vertical(rightX, top(1).EndPoint.Y, peak.Y, 4D * height, ENUM_SideValue.BottomRight, "RCB_DIM_ROOF_D1_" & span.id.ToString(Globalization.CultureInfo.InvariantCulture))
    End Sub

    ''' <summary>Đo L1 từ mép ngoài gối đầu cao đến góc đổi dốc thực của dầm xiên nhập nhanh; chỉ thêm DIM khi profile chạm gối ở đầu thấp.</summary>
    Private Sub RCB_Render_Ex_Profile_Dimensions_Ex_Quick_Slope(span As cSTR_RCB_BEAM, axisX As Decimal, height As Decimal)
        If SYS_ConfigBeam.QuickSlopeLevels Is Nothing OrElse SYS_ConfigBeam.List_Beam.Count <> 1 Then Return
        Dim slope = List_Segment_Top.FirstOrDefault(Function(segment) segment.region_id = span.id AndAlso segment.Profile IsNot Nothing AndAlso Math.Abs(segment.EndPoint.Y - segment.StartPoint.Y) > 0.001D)
        If slope Is Nothing Then Return
        Dim leftSupport As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(0)
        Dim rightSupport As cSTR_RCB_SUPPORT = SYS_ConfigBeam.List_Support(1)
        Dim firstX As Decimal
        Dim lastX As Decimal
        Dim highY As Decimal
        If slope.EndPoint.Y < slope.StartPoint.Y Then
            Dim rightFace As Decimal = axisX + clsRCB_SectionLayout.GetRightClearDistance(SYS_ConfigBeam, 0)
            If Math.Abs(slope.EndPoint.X - rightFace) > 0.001D Then Return
            firstX = axisX - leftSupport.section.Dx
            lastX = slope.StartPoint.X
            highY = slope.StartPoint.Y
        Else
            Dim leftFace As Decimal = axisX + clsRCB_SectionLayout.GetLeftClearDistance(SYS_ConfigBeam, 0)
            If Math.Abs(slope.StartPoint.X - leftFace) > 0.001D Then Return
            firstX = slope.EndPoint.X
            lastX = axisX + span.Length + rightSupport.section.B - rightSupport.section.Dx
            highY = slope.EndPoint.Y
        End If
        If lastX <= firstX + 0.001D Then Return
        Data_Object.Add_DIM_X(firstX, lastX, highY + 2D * height, 6D * height, ENUM_SideValue.TopLeft, SYS_Config_Settings.DrawScale)
        Dim dimension As cSTR_DrawingDIM = DirectCast(Data_Object.Last(), cSTR_DrawingDIM)
        dimension.text_string = (lastX - firstX).ToString("0.##", Globalization.CultureInfo.InvariantCulture)
        dimension.dim_linear_factor = 1D
        dimension.xdata = "RCB_DIM_QUICK_SLOPE_L1_" & span.id.ToString(Globalization.CultureInfo.InvariantCulture)
        dimension.is_ForSelectObject = False
    End Sub

    ''' <summary>Dùng DIM Y chung đo chênh cao thực, đặt về phía yêu cầu; khoảng hở tùy chọn lùi gốc dóng mà giữ nguyên cột DIM. Gắn nhận diện để chọn vùng tránh ghi chú.</summary>
    Private Sub RCB_Render_Ex_Profile_Dimensions_Ex_Add_Vertical(x As Decimal, firstY As Decimal, lastY As Decimal, foot As Decimal, side As ENUM_SideValue, identity As String, Optional objectGap As Decimal = 0D)
        Dim bottomY As Decimal = Math.Min(firstY, lastY)
        Dim topY As Decimal = Math.Max(firstY, lastY)
        If topY - bottomY <= 0.001D Then Return
        Dim extensionGap As Decimal = Math.Min(Math.Max(0D, objectGap), Math.Max(0D, foot))
        Dim extensionX As Decimal = x - extensionGap
        If side = ENUM_SideValue.BottomRight Then extensionX = x + extensionGap
        Data_Object.Add_DIM_Y(extensionX, bottomY, topY, foot - extensionGap, side, Math.Max(1, SYS_Config_Settings.DrawScale))
        Dim dimension As cSTR_DrawingDIM = DirectCast(Data_Object.Last(), cSTR_DrawingDIM)
        dimension.dim_linear_factor = 1D
        dimension.text_string = (topY - bottomY).ToString("0.##", Globalization.CultureInfo.InvariantCulture)
        dimension.xdata = identity
        dimension.is_ForSelectObject = False
    End Sub

    ''' <summary>
    ''' Đo chiều cao bê tông tại giữa mỗi đoạn thẳng trước/sau chỗ nhấn, chân DIM bằng 0; bỏ khoảng có biên vát profile và không đặt tại breakpoint. Chỉ thêm đối tượng hiển thị, không đổi biên hoặc thép.
    ''' </summary>
    Friend Sub RCB_Render_Ex_Beam_Height_Dimensions()
        If SYS_Config_Settings Is Nothing OrElse SYS_Config_Settings.Misc Is Nothing OrElse Not SYS_Config_Settings.Misc.ShowBeamHeightDimensions Then
            Return
        End If
        For Each span As cSTR_RCB_BEAM In SYS_ConfigBeam.List_Beam
            Dim profileIdentity As String = "RCB_DIM_PROFILE_" & span.id.ToString(Globalization.CultureInfo.InvariantCulture)
            If Data_Object.Any(Function(item) item.xdata = profileIdentity & "_START_HEIGHT") Then Continue For
            Dim topSegments = List_Segment_Top.Where(Function(segment) segment.region_id = span.id AndAlso segment.EndPoint.X - segment.StartPoint.X > 0.001D).ToList()
            Dim bottomSegments = List_Segment_Bottom.Where(Function(segment) segment.region_id = span.id AndAlso segment.EndPoint.X - segment.StartPoint.X > 0.001D).ToList()
            If topSegments.Count = 0 OrElse bottomSegments.Count = 0 Then
                Continue For
            End If
            Dim stationValues As New List(Of Decimal)
            For Each segment As cSTR_RCB_Segment In topSegments.Concat(bottomSegments)
                stationValues.Add(segment.StartPoint.X)
                stationValues.Add(segment.EndPoint.X)
            Next
            Dim stations As List(Of Decimal) = stationValues.Distinct().OrderBy(Function(value) value).ToList()
            Dim dimensions As New KCS_DrawingObjectData()
            For intervalIndex As Integer = 0 To stations.Count - 2
                Dim leftX As Decimal = stations(intervalIndex)
                Dim rightX As Decimal = stations(intervalIndex + 1)
                If rightX - leftX <= 0.001D Then
                    Continue For
                End If
                Dim middleX As Decimal = (leftX + rightX) / 2D
                Dim top = topSegments.FirstOrDefault(Function(segment) middleX > segment.StartPoint.X AndAlso middleX < segment.EndPoint.X)
                Dim bottom = bottomSegments.FirstOrDefault(Function(segment) middleX > segment.StartPoint.X AndAlso middleX < segment.EndPoint.X)
                If top Is Nothing OrElse bottom Is Nothing Then
                    Continue For
                End If
                If top.Profile IsNot Nothing OrElse bottom.Profile IsNot Nothing Then
                    Continue For
                End If
                RCB_Render_Ex_Beam_Height_Dimensions_Ex_Add_Station(dimensions, span.id, middleX, top, bottom, ENUM_SideValue.TopLeft)
            Next
            Data_Object.AddRange(dimensions)
        Next
    End Sub

    ''' <summary>
    ''' Nội suy hai biên bê tông tại giữa đoạn thẳng và dùng DIM Y chung với chân bằng 0 để ghi chiều cao mm; bỏ bản sao, không dịch vị trí đo sang bên.
    ''' </summary>
    Private Sub RCB_Render_Ex_Beam_Height_Dimensions_Ex_Add_Station(dimensions As KCS_DrawingObjectData, spanId As Integer, x As Decimal, top As cSTR_RCB_Segment, bottom As cSTR_RCB_Segment, side As ENUM_SideValue)
        Dim topY As Decimal = RCB_Render_Ex_Interpolate_Segment_Y(top, x)
        Dim bottomY As Decimal = RCB_Render_Ex_Interpolate_Segment_Y(bottom, x)
        If topY - bottomY <= 0.001D Then
            Return
        End If
        Dim isDuplicate As Boolean = dimensions.OfType(Of cSTR_DrawingDIM)().Any(Function(item) Math.Abs(item.x1 - x) < 0.001D AndAlso Math.Abs(item.y1 - bottomY) < 0.001D AndAlso Math.Abs(item.y2 - topY) < 0.001D)
        If isDuplicate Then
            Return
        End If
        dimensions.Add_DIM_Y(x, bottomY, topY, 0D, side, Math.Max(1, SYS_Config_Settings.DrawScale))
        Dim dimension As cSTR_DrawingDIM = DirectCast(dimensions.Last(), cSTR_DrawingDIM)
        dimension.dim_linear_factor = 1D
        dimension.text_string = (topY - bottomY).ToString("0.##", Globalization.CultureInfo.InvariantCulture)
        dimension.xdata = $"RCB_DIM_BEAM_HEIGHT_{spanId}"
        dimension.is_ForSelectObject = False
    End Sub

#End Region

End Module
