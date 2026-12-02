Imports System.Globalization
Imports System.Linq
Imports kcs_common.clsSYS_TYPE

''' <summary>Lõi duy nhất sắp trình tự và cấp số thép liên tục cho RCB/RBS; không phụ thuộc renderer hay nhãn đầu vào.</summary>
Public NotInheritable Class clsRebarMarks
    ''' <summary>Sắp toàn bộ ứng viên của cấu kiện, dùng lại số theo khóa cấu tạo trong cùng giai đoạn rồi áp dụng bảng số lên bản render.</summary>
    Public Shared Sub Assign_Marks(candidates As IEnumerable(Of cSTR_RebarMarkCandidate))
        Dim byGroup = candidates.OrderBy(Function(item) item.Group).ThenBy(Function(item) item.SpanOrder)
        Dim byPosition = byGroup.ThenBy(Function(item) Assign_Marks_Ex_Position_Order(item)).ThenBy(Function(item) item.LayerOrder)
        Dim ordered = byPosition.ThenBy(Function(item) item.StartX).ThenBy(Function(item) item.SourceOrder).ThenBy(Function(item) item.PieceX).ToList()
        Dim marksByGroup As New Dictionary(Of ENUM_RebarMarkGroup, Dictionary(Of String, String))()
        Dim nextMark As Integer = 1
        For Each candidate In ordered
            Dim shapes As Dictionary(Of String, String) = Nothing
            If Not marksByGroup.TryGetValue(candidate.Group, shapes) Then
                shapes = New Dictionary(Of String, String)(StringComparer.Ordinal)
                marksByGroup.Add(candidate.Group, shapes)
            End If
            Dim mark As String = Nothing
            If Not shapes.TryGetValue(candidate.ShapeKey, mark) Then
                mark = nextMark.ToString(CultureInfo.InvariantCulture)
                shapes.Add(candidate.ShapeKey, mark)
                nextMark += 1
            End If
            candidate.Mark = mark
        Next
        For Each candidate In ordered
            If candidate.ApplyMark IsNot Nothing Then
                candidate.ApplyMark.Invoke(candidate.Mark)
            End If
        Next
    End Sub

    ''' <summary>Thép dọc ưu tiên tọa độ; cốt đai trong từng nhịp ưu tiên chính/bổ sung trước vị trí đầu vùng.</summary>
    Private Shared Function Assign_Marks_Ex_Position_Order(candidate As cSTR_RebarMarkCandidate) As Decimal
        If candidate.Group = ENUM_RebarMarkGroup.Stirrup Then Return 0D
        Return candidate.StartX
    End Function

    ''' <summary>Đổi phía và loại lớp thép nguồn sang giai đoạn chung; lớp chính luôn trước các lớp tăng cường cùng phía.</summary>
    Public Shared Function Get_Longitudinal_Group(isTop As Boolean, isMain As Boolean) As ENUM_RebarMarkGroup
        If isTop Then
            If isMain Then Return ENUM_RebarMarkGroup.TopMain
            Return ENUM_RebarMarkGroup.TopAdditional
        End If
        If isMain Then Return ENUM_RebarMarkGroup.BottomMain
        Return ENUM_RebarMarkGroup.BottomAdditional
    End Function

    ''' <summary>Trả thứ tự M, K, K3 tại cùng vị trí; không dùng giá trị số hiệu hoặc vị trí ghi chú.</summary>
    Public Shared Function Get_Layer_Order(location As ENUM_Beam_Bar_Loc) As Integer
        Select Case location
            Case ENUM_Beam_Bar_Loc.K_BAR
                Return 1
            Case ENUM_Beam_Bar_Loc.K3_BAR
                Return 2
        End Select
        Return 0
    End Function
End Class
