Imports System.Collections.Generic
Imports System.Linq
Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Public Class clsRCB_RebarLength

    ''' <summary>
    ''' Tính chiều dài từng mảnh không kể móc hiển thị lớp M; thanh có góc uốn giữ kích thước hình học, thanh thẳng chỉ bù tại đầu đủ điều kiện.
    ''' </summary>
    Public Shared Sub Process_Piece(bar As cSTR_Beam_Bar_Info, segment As cSTR_Beam_Bar_Rendered_Segment, points As List(Of cSTR_Point), settings As cSTR_RCB_RebarLengthSettings, Optional hasDisplayStartHook As Boolean = False, Optional hasDisplayEndHook As Boolean = False, Optional preserveProfileAnchorage As Boolean = False, Optional roundingCandidates As List(Of Func(Of Decimal, List(Of cSTR_Point))) = Nothing)
        Process_Piece(bar, segment, points, settings, hasDisplayStartHook, hasDisplayEndHook, preserveProfileAnchorage, roundingCandidates, requireRoundedLength:=False)
    End Sub

    Friend Shared Sub Process_Piece(bar As cSTR_Beam_Bar_Info, segment As cSTR_Beam_Bar_Rendered_Segment, points As List(Of cSTR_Point), settings As cSTR_RCB_RebarLengthSettings, hasDisplayStartHook As Boolean, hasDisplayEndHook As Boolean, preserveProfileAnchorage As Boolean, roundingCandidates As List(Of Func(Of Decimal, List(Of cSTR_Point))), requireRoundedLength As Boolean)
        If bar Is Nothing OrElse segment Is Nothing Then
            Return
        End If
        segment.Length_ORG = Get_Length(points, hasDisplayStartHook, hasDisplayEndHook)
        segment.Length_CutRebar = segment.Length_ORG
        segment.IsLengthOptimized = False
        If points Is Nothing OrElse points.Count < 2 OrElse segment.Length_ORG <= 0 Then
            Return
        End If
        If settings Is Nothing Then
            settings = New cSTR_RCB_RebarLengthSettings()
        End If
        Dim keepEnds As Boolean = segment.KeepSelectedSupportEnds OrElse segment.HasSelectedSupportAnchorage OrElse
                                  segment.HasManualPieceStart OrElse segment.HasManualPieceEnd

        If bar.Cut_Rebar AndAlso Not preserveProfileAnchorage AndAlso Not keepEnds Then
            Dim targetLength = settings.Get_Near_Smaller_Length(segment.Length_ORG)
            If targetLength > 0 Then
                segment.IsLengthOptimized = Try_Trim_Straight_Piece(bar, points, segment.Length_ORG - targetLength, hasDisplayStartHook, hasDisplayEndHook)
            End If
        End If

        Dim roundedLength As Decimal = 0D
        If Not segment.IsLengthOptimized AndAlso Not keepEnds AndAlso
            Process_Piece_Ex_Is_Straight(points, hasDisplayStartHook, hasDisplayEndHook) Then
            roundedLength = segment.Length_ORG.KCS_Round_withStep(50)
            Dim extension As Decimal = roundedLength - segment.Length_ORG
            If extension > 0D Then
                If preserveProfileAnchorage OrElse segment.IsLastEndpointLimited Then
                    If requireRoundedLength AndAlso (segment.AlignedStartAnchorage > 0D OrElse segment.AlignedEndAnchorage > 0D) AndAlso (roundingCandidates Is Nothing OrElse roundingCandidates.Count = 0) Then
                        Dim msg_error As New List(Of String)
                        msg_error.Clear()
                        msg_error.Add($"Thanh thép {bar.id}: cần bù thêm {extension} mm để đạt {roundedLength} mm nhưng đầu neo cùng nhóm phải giữ thẳng hàng, đầu đối diện cũng đã căn hàng hoặc được nhập tay. Không thay đổi đầu neo hay rút ngắn thanh.")
                        Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
                    End If
                    Process_Piece_Ex_Round_Profile(bar.id, points, extension, roundedLength, hasDisplayStartHook, hasDisplayEndHook, roundingCandidates, requireRoundedLength)
                Else
                    Extend_Last_Endpoint(points, extension, hasDisplayEndHook)
                End If
            End If
        End If

        segment.Length_CutRebar = Get_Length(points, hasDisplayStartHook, hasDisplayEndHook)
        If roundedLength > 0D AndAlso segment.Length_CutRebar.KCS_Equals(roundedLength, 0.001D) Then
            segment.Length_CutRebar = roundedLength
        End If
        bar.Length_ORG += segment.Length_ORG
        bar.Length_CutRebar += segment.Length_CutRebar
    End Sub

    ''' <summary>Xét đường vật lý đã bỏ nét móc M hiển thị và nút thẳng hàng; đường có góc uốn giữ chiều dài thực như RCB_Net.</summary>
    Private Shared Function Process_Piece_Ex_Is_Straight(points As List(Of cSTR_Point), hasDisplayStartHook As Boolean, hasDisplayEndHook As Boolean) As Boolean
        Dim firstIndex As Integer = If(hasDisplayStartHook, 1, 0)
        Dim lastIndex As Integer = points.Count - 1 - If(hasDisplayEndHook, 1, 0)
        Dim physicalPoints = points.GetRange(firstIndex, lastIndex - firstIndex + 1)
        Return CTK.clsCTK_Shape.Get_Shape_Points(physicalPoints).Count = 2
    End Function

    ''' <summary>Làm tròn đoạn cấu tạo dương về bội 50 mm gần nhất theo ToEven và chặn chiều dài tối thiểu, dùng chung cho móc neo và mốc gia cường RCB_NET; đoạn không dương trả 0.</summary>
    Friend Shared Function Round_Detail_Length(length As Decimal, minimumLength As Decimal) As Decimal
        If length <= 0D Then
            Return 0D
        End If
        Dim roundedLength As Decimal = Math.Round(length / 50D, 0, MidpointRounding.ToEven) * 50D
        Return Math.Max(minimumLength, roundedLength)
    End Function

#Region "Helper"
    ''' <summary>
    ''' Thử tăng neo cuối rồi neo đầu bằng renderer; đo lại và hiệu chỉnh phần bù khi đổi tuyến làm đoạn dẫn tới breakpoint thay đổi. Chỉ nhận đúng chiều dài làm tròn, không sửa đường nguồn khi thử thất bại.
    ''' </summary>
    Private Shared Sub Process_Piece_Ex_Round_Profile(barId As Integer, points As List(Of cSTR_Point), extension As Decimal, targetLength As Decimal, hasDisplayStartHook As Boolean, hasDisplayEndHook As Boolean, roundingCandidates As List(Of Func(Of Decimal, List(Of cSTR_Point))), requireRoundedLength As Boolean)
        Dim msg_error As New List(Of String)
        msg_error.Clear()
        If roundingCandidates IsNot Nothing Then
            For Each createCandidate In roundingCandidates
                Try
                    Dim compensation As Decimal = extension
                    Dim candidateLength As Decimal = 0D
                    For attempt As Integer = 0 To 3
                        Dim candidate As List(Of cSTR_Point) = createCandidate(compensation)
                        candidateLength = Get_Length(candidate, hasDisplayStartHook, hasDisplayEndHook)
                        If candidateLength.KCS_Equals(targetLength, 0.001D) Then
                            points.Clear()
                            points.AddRange(candidate)
                            Return
                        End If
                        compensation += targetLength - candidateLength
                        If compensation < 0D Then
                            Exit For
                        End If
                    Next
                    msg_error.Add($"Chiều dài ứng viên {candidateLength} mm không khớp {targetLength} mm sau khi đo lại tuyến neo.")
                Catch ex As InvalidOperationException
                    msg_error.Add(ex.Message)
                End Try
            Next
        End If
        If Not requireRoundedLength Then Return
        msg_error.Insert(0, $"Thanh thép {barId}: không thể bù thêm {extension} mm để làm tròn đoạn lên {targetLength} mm mà vẫn giữ breakpoint, chiều dài neo tối thiểu và lớp bảo vệ.")
        Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
    End Sub

    ''' <summary>
    ''' Cộng khoảng cách giữa các điểm liên tiếp để lấy chiều dài gia công; bỏ cạnh móc hiển thị ở đầu/cuối khi được chỉ định và trả 0 nếu không còn cạnh hợp lệ.
    ''' </summary>
    Friend Shared Function Get_Length(points As List(Of cSTR_Point), ignoreStartHook As Boolean, ignoreEndHook As Boolean) As Decimal
        If points Is Nothing OrElse points.Count < 2 Then
            Return 0
        End If
        Dim firstEdgeIndex As Integer = If(ignoreStartHook, 1, 0)
        Dim lastEdgeIndex As Integer = points.Count - 2 - If(ignoreEndHook, 1, 0)
        If firstEdgeIndex > lastEdgeIndex Then
            Return 0
        End If
        Dim length As Decimal = 0
        For index = firstEdgeIndex To lastEdgeIndex
            length += points(index).Get_KhoangCach_to_Point(points(index + 1))
        Next
        Return length
    End Function

    ''' <summary>
    ''' Rút đều hai đầu phần thân thẳng của thép M, K hoặc K3 khi còn đủ chiều dài, giữ các đoạn móc xiên liên quan và trả kết quả khả thi.
    ''' </summary>
    Private Shared Function Try_Trim_Straight_Piece(bar As cSTR_Beam_Bar_Info, points As List(Of cSTR_Point), reduction As Decimal, hasDisplayStartHook As Boolean, hasDisplayEndHook As Boolean) As Boolean
        If reduction < 0 Then
            Return False
        End If
        Select Case bar.Loc_ID
            Case ENUM_Beam_Bar_Loc.M_BAR, ENUM_Beam_Bar_Loc.K_BAR, ENUM_Beam_Bar_Loc.K3_BAR
            Case Else
                Return False
        End Select

        Dim firstBodyIndex As Integer = 0
        Dim lastBodyIndex As Integer = points.Count - 1
        If hasDisplayStartHook Then
            firstBodyIndex += 1
        End If
        If hasDisplayEndHook Then
            lastBodyIndex -= 1
        End If
        If firstBodyIndex >= lastBodyIndex Then
            Return False
        End If

        Dim bodyY = points(firstBodyIndex).Y
        Dim bodyDirection = Math.Sign(points(lastBodyIndex).X - points(firstBodyIndex).X)
        If bodyDirection = 0 Then
            Return False
        End If
        For index = firstBodyIndex To lastBodyIndex
            If Not points(index).Y.KCS_Equals(bodyY, 0.000001) Then
                Return False
            End If
            If index = lastBodyIndex Then
                Continue For
            End If
            Dim edgeDirection = Math.Sign(points(index + 1).X - points(index).X)
            If edgeDirection <> 0 AndAlso edgeDirection <> bodyDirection Then
                Return False
            End If
        Next

        If reduction.KCS_Equals(0, 0.000001) Then
            Return True
        End If
        Dim firstFixedIndex = firstBodyIndex + 1
        While firstFixedIndex <= lastBodyIndex AndAlso points(firstFixedIndex).X.KCS_Equals(points(firstBodyIndex).X, 0.000001)
            firstFixedIndex += 1
        End While
        Dim lastFixedIndex = lastBodyIndex - 1
        While lastFixedIndex >= firstBodyIndex AndAlso points(lastFixedIndex).X.KCS_Equals(points(lastBodyIndex).X, 0.000001)
            lastFixedIndex -= 1
        End While
        If firstFixedIndex > lastBodyIndex OrElse lastFixedIndex < firstBodyIndex Then
            Return False
        End If

        Dim halfReduction = reduction / 2
        Dim firstAvailableLength = Math.Abs(points(firstFixedIndex).X - points(firstBodyIndex).X)
        Dim lastAvailableLength = Math.Abs(points(lastBodyIndex).X - points(lastFixedIndex).X)
        If firstAvailableLength <= halfReduction OrElse lastAvailableLength <= halfReduction Then
            Return False
        End If
        Dim bodyLength = Math.Abs(points(lastBodyIndex).X - points(firstBodyIndex).X)
        If bodyLength <= reduction Then
            Return False
        End If
        If firstFixedIndex - 1 >= lastFixedIndex + 1 Then
            Return False
        End If

        For index = 0 To firstFixedIndex - 1
            Dim point = points(index)
            points(index) = New cSTR_Point(point.X + bodyDirection * halfReduction, point.Y)
        Next
        For index = lastFixedIndex + 1 To points.Count - 1
            Dim point = points(index)
            points(index) = New cSTR_Point(point.X - bodyDirection * halfReduction, point.Y)
        Next
        Return True
    End Function

    ''' <summary>
    ''' Nhận biết cạnh có thay đổi đồng thời tọa độ ngang và đứng để phân biệt móc xiên với thân thép thẳng.
    ''' </summary>
    Private Shared Function Has_Diagonal_Edge(first As cSTR_Point, last As cSTR_Point) As Boolean
        If first.X.KCS_Equals(last.X, 0.000001) Then
            Return False
        End If
        Return Not first.Y.KCS_Equals(last.Y, 0.000001)
    End Function

    ''' <summary>
    ''' Kéo dài điểm cuối vật lý theo hướng cạnh cuối có chiều dài khác 0 để bù phần làm tròn; nếu có móc hiển thị thì dịch móc theo thân mà không tính nó vào chiều dài.
    ''' </summary>
    Private Shared Sub Extend_Last_Endpoint(points As List(Of cSTR_Point), extension As Decimal, hasDisplayEndHook As Boolean)
        If extension <= 0 Then
            Return
        End If
        Dim endpointIndex As Integer = points.Count - 1 - If(hasDisplayEndHook, 1, 0)
        If endpointIndex <= 0 Then
            Return
        End If
        Dim endpoint = points(endpointIndex)
        Dim previousIndex = endpointIndex - 1
        While previousIndex >= 0
            Dim previous = points(previousIndex)
            Dim dx = endpoint.X - previous.X
            Dim dy = endpoint.Y - previous.Y
            Dim edgeLength = CDec(Math.Sqrt(CDbl(dx * dx + dy * dy)))
            If edgeLength > 0 Then
                Dim x = endpoint.X + extension * dx / edgeLength
                Dim y = endpoint.Y + extension * dy / edgeLength
                Dim deltaX As Decimal = x - endpoint.X
                Dim deltaY As Decimal = y - endpoint.Y
                points(endpointIndex) = New cSTR_Point(x, y)
                If hasDisplayEndHook Then
                    Dim displayHook As cSTR_Point = points.Last()
                    points(points.Count - 1) = New cSTR_Point(displayHook.X + deltaX, displayHook.Y + deltaY)
                End If
                Return
            End If
            previousIndex -= 1
        End While
    End Sub
#End Region
End Class
