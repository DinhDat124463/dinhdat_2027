Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Kiểm tra biên Type1 vát 45°/90° và profile giữ lại từ tệp cũ bằng cùng hình học renderer; không sửa model.</summary>
Public Class clsRCB_Type1Profiles
    ''' <summary>Kiểm tra vùng Type1 và profile giữ lại khi đổi H, gối hoặc sơ đồ nhịp; bảo đảm chiều dài, chồng lấn và chiều cao bê tông hợp lệ.</summary>
    Public Shared Function Validate_Profiles(model As cSTR_RCB_INFO, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        If model Is Nothing OrElse model.List_Beam Is Nothing Then
            Return True
        End If
        For index As Integer = 0 To model.List_Beam.Count - 1
            Dim span = model.List_Beam(index)
            If span Is Nothing OrElse (Not span.HasRetainedProfiles AndAlso Not span.List_Profile.Any(Function(profile) profile.IsType1Recess)) Then
                Continue For
            End If
            Dim start As cSTR_Point = Nothing
            Dim finish As cSTR_Point = Nothing
            If Not Validate_Profiles_Ex_Get_Span_Ends(model, index, start, finish, msg_error) Then
                Return False
            End If
            If Not Validate_Profiles_Ex_Check_Boundaries(span, start, finish, msg_error) Then
                Return False
            End If
        Next
        Return True
    End Function

    ''' <summary>Lấy hai mép nhịp bằng hàm renderer dùng chung, quy đổi đúng vị trí toàn tuyến và gối NONE/FREE.</summary>
    Private Shared Function Validate_Profiles_Ex_Get_Span_Ends(model As cSTR_RCB_INFO, beamIndex As Integer, ByRef start As cSTR_Point, ByRef finish As cSTR_Point, msg_error As List(Of String)) As Boolean
        If model Is Nothing OrElse model.List_Beam Is Nothing OrElse model.List_Support Is Nothing OrElse beamIndex < 0 OrElse beamIndex >= model.List_Beam.Count OrElse model.List_Support.Count <> model.List_Beam.Count + 1 Then
            msg_error.Add("Nhịp cần chọn điểm nhấn không hợp lệ.")
            Return False
        End If
        Dim axisX As Decimal = 0
        For index As Integer = 0 To beamIndex - 1
            axisX += model.List_Beam(index).Length
        Next
        If Not molRender_Span.RCB_Render_Ex_Get_Beam_Start_End(axisX, 0D, model.List_Beam(beamIndex), model.List_Support(beamIndex), model.List_Support(beamIndex + 1), model.IsFoundationBeam, start, finish) Then
            msg_error.Add("Nhịp không còn chiều dài bê tông giữa hai mép gối.")
            Return False
        End If
        Return True
    End Function

    ''' <summary>Không cho đoạn vát cùng biên chồng/chạm đầu nhau; kiểm tra khoảng cách hai biên tại mọi đầu đoạn tuyến tính.</summary>
    Private Shared Function Validate_Profiles_Ex_Check_Boundaries(span As cSTR_RCB_BEAM, start As cSTR_Point, finish As cSTR_Point, msg_error As List(Of String)) As Boolean
        For Each isTop In New Boolean() {True, False}
            Dim profiles = span.List_Profile.Where(Function(profile) (isTop AndAlso profile.Top <> 0) OrElse (Not isTop AndAlso profile.Bottom <> 0)).ToList()
            Dim previousEnd As Decimal = Decimal.MinValue
            For index As Integer = 0 To profiles.Count - 1
                Dim profile = profiles(index)
                Dim occupiedEnd As Decimal = profile.EndPoint
                If profile.IsType1Recess AndAlso profile.UseChamfer45 Then
                    Dim height As Decimal = profile.Bottom
                    If isTop Then
                        height = profile.Top
                    End If
                    occupiedEnd += 2D * Math.Abs(height)
                End If
                If profile.ReferencePoint < 0 OrElse profile.ReferencePoint > profile.StartPoint OrElse profile.StartPoint < 0 OrElse profile.EndPoint < profile.StartPoint OrElse occupiedEnd > finish.X - start.X Then
                    msg_error.Add("Mốc định vị hoặc đoạn nhấn không hợp lệ trong phần bê tông của nhịp.")
                    Return False
                End If
                If profile.IsType1Recess AndAlso profile.EndPoint <= profile.StartPoint Then
                    msg_error.Add("Vùng nhấn Type1 phải còn đoạn ngang dương giữa hai góc; hãy kiểm tra L1/L2 và H1.")
                    Return False
                End If
                If index > 0 AndAlso profile.StartPoint <= previousEnd Then
                    msg_error.Add("Các đoạn nhấn trên cùng một biên không được chồng lấn hoặc trùng đầu mút.")
                    Return False
                End If
                previousEnd = occupiedEnd
            Next
        Next
        Dim tops = molRender_Span.RCB_Render_Ex_Create_Beam_TopLine(start, finish, span)
        Dim bottoms = molRender_Span.RCB_Render_Ex_Create_Beam_BottomLine(start, finish, span)
        For Each top In tops
            For Each bottom In bottoms
                Dim left As Decimal = Math.Max(top.StartPoint.X, bottom.StartPoint.X)
                Dim right As Decimal = Math.Min(top.EndPoint.X, bottom.EndPoint.X)
                If left > right Then
                    Continue For
                End If
                Dim topLine As New cSTR_Line(top.StartPoint, top.EndPoint)
                Dim bottomLine As New cSTR_Line(bottom.StartPoint, bottom.EndPoint)
                For Each x In New Decimal() {left, right}
                    Dim topY = topLine.Get_Y_by_X(x)
                    Dim bottomY = bottomLine.Get_Y_by_X(x)
                    If topLine.X1 = topLine.X2 Then
                        topY = Math.Min(topLine.Y1, topLine.Y2)
                    End If
                    If bottomLine.X1 = bottomLine.X2 Then
                        bottomY = Math.Max(bottomLine.Y1, bottomLine.Y2)
                    End If
                    If topY <= bottomY Then
                        msg_error.Add("Độ nhấn làm hai biên bê tông chạm hoặc cắt nhau; hãy giảm độ nhấn H1 hoặc đổi vị trí.")
                        Return False
                    End If
                Next
            Next
        Next
        Return True
    End Function
End Class
