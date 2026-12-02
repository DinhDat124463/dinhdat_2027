Imports System.Globalization
Imports kcs_common.clsSYS_TYPE
Imports kcs_common.KCS_CTK_FileService
Imports kcs_rcb_core.clsSYS_VAR

Namespace CTK
    ''' <summary>Nhận dạng đường thép vật lý theo hướng cạnh, góc gập và ánh xạ kích thước của các mẫu CTK; dùng chung cho cấp số và thống kê RCB.</summary>
    Friend NotInheritable Class clsCTK_Shape
        ''' <summary>Các mẫu đường gãy không có móc tròn: Type CTK, hướng cạnh và tag L tương ứng. E/W là ngang, N/S là đứng, R/F là xiên lên/xuống về phải, C là vuông góc quay phải với cạnh trước.</summary>
        Private Shared ReadOnly Profiles As Tuple(Of Integer, String, Integer())() = {
            Tuple.Create(5, "NE", New Integer() {1, 2}),
            Tuple.Create(8, "NES", New Integer() {1, 2, 3}),
            Tuple.Create(39, "NEN", New Integer() {1, 2, 3}),
            Tuple.Create(39, "ESE", New Integer() {1, 2, 3}),
            Tuple.Create(17, "FE", New Integer() {1, 2}),
            Tuple.Create(60, "RN", New Integer() {1, 2}),
            Tuple.Create(16, "NEF", New Integer() {1, 2, 3}),
            Tuple.Create(46, "NER", New Integer() {1, 2, 3}),
            Tuple.Create(47, "SFE", New Integer() {1, 2, 3}),
            Tuple.Create(20, "EFE", New Integer() {1, 2, 3}),
            Tuple.Create(38, "FER", New Integer() {1, 2, 3}),
            Tuple.Create(52, "WSE", New Integer() {1, 2, 3}),
            Tuple.Create(54, "ESF", New Integer() {1, 2, 3}),
            Tuple.Create(61, "EFN", New Integer() {1, 2, 3}),
            Tuple.Create(62, "SRN", New Integer() {1, 2, 3}),
            Tuple.Create(63, "ERC", New Integer() {1, 2, 3}),
            Tuple.Create(23, "NRFS", New Integer() {1, 2, 3, 4}),
            Tuple.Create(24, "NEFE", New Integer() {1, 2, 3, 4}),
            Tuple.Create(36, "NEFS", New Integer() {1, 2, 3, 4}),
            Tuple.Create(49, "ESFE", New Integer() {1, 2, 3, 4}),
            Tuple.Create(64, "RNES", New Integer() {1, 2, 3, 4}),
            Tuple.Create(27, "EFERE", New Integer() {1, 2, 3, 2, 1}),
            Tuple.Create(21, "NEFERE", New Integer() {1, 2, 3, 4, 3, 5}),
            Tuple.Create(33, "NESWNES", New Integer() {1, 2, 3, 4, 3, 2, 1}),
            Tuple.Create(37, "RNFSR", New Integer() {1, 2, 3, 2, 1}),
            Tuple.Create(44, "ESWNES", New Integer() {}),
            Tuple.Create(45, "NESWNES", New Integer() {})
        }

        ''' <summary>Lấy đường vật lý chuẩn của mảnh sau neo/chia; bỏ đúng hai mũi ký hiệu được renderer đánh dấu, không bỏ neo thật hoặc thay dữ liệu nguồn.</summary>
        Friend Shared Function Get_Piece_Points(piece As cSTR_Beam_Bar_Rendered_Segment) As List(Of cSTR_Point)
            If piece Is Nothing OrElse piece.RenderPoints Is Nothing Then Throw New InvalidOperationException("Mảnh thép chưa có đường hình học.")
            Dim points = If(piece.FabricationPoints, piece.RenderPoints).ToList()
            If piece.HasDisplayEndHook AndAlso points.Count > 0 Then points.RemoveAt(points.Count - 1)
            If piece.HasDisplayStartHook AndAlso points.Count > 0 Then points.RemoveAt(0)
            Return Get_Shape_Points(points)
        End Function

        ''' <summary>Chuyển mảnh render sang dòng CTK bằng cùng đường vật lý cấp số; nhận đúng đường kính và số thanh đã chỉnh riêng của mảnh.</summary>
        Friend Shared Function Get_Piece_Shape(piece As cSTR_Beam_Bar_Rendered_Segment) As cSTR_CTK_Info
            If piece Is Nothing OrElse piece.Info Is Nothing Then Throw New InvalidOperationException("Mảnh thép chưa có đường kính và số lượng thực.")
            Dim row = Get_Shape(Get_Piece_Points(piece))
            If piece.JoinId > 0 AndAlso piece.JoinPhysicalRows IsNot Nothing Then
                Dim physical = piece.JoinPhysicalRows(0).Points
                If physical.Any(Function(point) Math.Abs(point.Y - physical(0).Y) > 0.001D) Then
                    ' Hình trải có thể gồm các đoạn ở nhiều mặt phẳng; không gán nhầm mẫu uốn phẳng chuẩn.
                    row = New cSTR_CTK_Info With {.Type_ID = 0, .L2 = CInt(Math.Round(piece.Length_CutRebar))}
                End If
            End If
            row.label = piece.Mark
            row.Fi = piece.Info.Fi
            row.SL = piece.Info.N
            Return row
        End Function

        ''' <summary>Trả dòng CTK từ đường vật lý mm; chỉ chọn mẫu khi khớp toàn bộ hướng/góc và các cạnh dùng chung tag bằng nhau. Không khớp giữ Type 0 và tổng dài thực.</summary>
        Friend Shared Function Get_Shape(source As List(Of cSTR_Point)) As cSTR_CTK_Info
            Dim points = Get_Shape_Points(source)
            If points.Count < 2 Then Throw New InvalidOperationException("Đường thép phải có ít nhất hai điểm vật lý phân biệt.")
            Dim total As Decimal = 0D
            For index As Integer = 1 To points.Count - 1
                total += kcs_common.clsFunc_Math.Return_Khoang_Cach(points(index - 1), points(index))
            Next
            If points.Count = 2 Then Return New cSTR_CTK_Info With {.Type_ID = 1, .L2 = CInt(Math.Round(total))}
            Dim direct = Get_Shape_Ex_Profiles(points)
            If direct IsNot Nothing Then Return direct
            Dim orthogonal = Get_Shape_Ex_Orthogonal(points)
            If orthogonal IsNot Nothing Then Return orthogonal
            Dim rotated As cSTR_CTK_Info = Nothing
            Dim rotatedKey As String = Nothing
            For index As Integer = 1 To points.Count - 1
                Dim angle = New cSTR_Line(points(index - 1), points(index)).Get_Anfa(False)
                For Each offset As Decimal In New Decimal() {0D, CDec(Math.PI / 2D)}
                    Dim localPoints As New List(Of cSTR_Point)()
                    For Each point In points
                        localPoints.Add(kcs_common.clsFunc_Math.Return_Doi_He_Toa_Do(point, points(0), angle + offset))
                    Next
                    Dim candidate = Get_Shape_Ex_Profiles(localPoints)
                    If candidate Is Nothing Then Continue For
                    Dim key = candidate.Type_ID.ToString("D3", CultureInfo.InvariantCulture) & ":" & Get_Shape_Ex_Dimensions(candidate)
                    If rotated Is Nothing OrElse StringComparer.Ordinal.Compare(key, rotatedKey) < 0 Then
                        rotated = candidate
                        rotatedKey = key
                    End If
                Next
            Next
            If rotated IsNot Nothing Then Return rotated
            Return New cSTR_CTK_Info With {.Type_ID = 0, .L2 = CInt(Math.Round(total))}
        End Function

        ''' <summary>Đối chiếu toàn bộ chuỗi cạnh trong một hệ trục; đảo đầu/phản chiếu chỉ chuẩn hóa các cách đặt hợp lệ của cùng mẫu.</summary>
        Private Shared Function Get_Shape_Ex_Profiles(points As List(Of cSTR_Point)) As cSTR_CTK_Info
            For Each profile In Profiles
                If profile.Item2.Length <> points.Count - 1 Then Continue For
                Dim best As cSTR_CTK_Info = Nothing
                Dim bestKey As String = Nothing
                For Each reverse As Boolean In New Boolean() {False, True}
                    For Each mirrorX As Integer In New Integer() {1, -1}
                        For Each mirrorY As Integer In New Integer() {1, -1}
                            Dim ordered As New List(Of cSTR_Point)()
                            For Each point In points
                                ordered.Add(New cSTR_Point(point.X * mirrorX, point.Y * mirrorY))
                            Next
                            If reverse Then ordered.Reverse()
                            Dim row = Get_Shape_Ex_Match(ordered, profile)
                            If row Is Nothing Then Continue For
                            Dim key = Get_Shape_Ex_Dimensions(row)
                            If best Is Nothing OrElse StringComparer.Ordinal.Compare(key, bestKey) < 0 Then
                                best = row
                                bestKey = key
                            End If
                        Next
                    Next
                Next
                If best IsNot Nothing Then Return best
            Next
            Return Nothing
        End Function

        ''' <summary>Nhận L/U/Z vuông khi cả thanh nghiêng so với trục bản vẽ; dùng tích vô hướng kiểm tra góc và tích có hướng phân biệt U/Z. Chữ L lấy thân theo hướng gần ngang hơn.</summary>
        Private Shared Function Get_Shape_Ex_Orthogonal(points As List(Of cSTR_Point)) As cSTR_CTK_Info
            If points.Count < 3 OrElse points.Count > 4 Then Return Nothing
            Dim lengths As New List(Of Decimal)()
            Dim turns As New List(Of Decimal)()
            For index As Integer = 1 To points.Count - 1
                Dim a = points(index - 1)
                Dim b = points(index)
                Dim length = kcs_common.clsFunc_Math.Return_Khoang_Cach(a, b)
                lengths.Add(length)
                If index < points.Count - 1 Then
                    Dim c = points(index + 1)
                    Dim product = length * kcs_common.clsFunc_Math.Return_Khoang_Cach(b, c)
                    Dim dot = (b.X - a.X) * (c.X - b.X) + (b.Y - a.Y) * (c.Y - b.Y)
                    If Math.Abs(dot) > product * 0.0000001D Then Return Nothing
                    turns.Add((b.X - a.X) * (c.Y - b.Y) - (b.Y - a.Y) * (c.X - b.X))
                End If
            Next
            If points.Count = 3 Then
                Dim firstHorizontal = Math.Abs(points(1).X - points(0).X) / lengths(0)
                Dim secondHorizontal = Math.Abs(points(2).X - points(1).X) / lengths(1)
                Dim bodyIndex As Integer = 0
                If secondHorizontal > firstHorizontal + 0.0000001D Then
                    bodyIndex = 1
                ElseIf Math.Abs(secondHorizontal - firstHorizontal) <= 0.0000001D AndAlso lengths(1) > lengths(0) Then
                    bodyIndex = 1
                End If
                Return New cSTR_CTK_Info With {.Type_ID = 5, .L1 = CInt(Math.Round(lengths(1 - bodyIndex))), .L2 = CInt(Math.Round(lengths(bodyIndex)))}
            End If
            Dim typeId As Integer = 8
            If Math.Sign(turns(0)) <> Math.Sign(turns(1)) Then typeId = 39
            Return New cSTR_CTK_Info With {.Type_ID = typeId, .L1 = CInt(Math.Round(Math.Min(lengths(0), lengths(2)))), .L2 = CInt(Math.Round(lengths(1))), .L3 = CInt(Math.Round(Math.Max(lengths(0), lengths(2))))}
        End Function

        ''' <summary>Khớp từng cạnh với mẫu theo dung sai góc 10^-7 rad; cạnh xiên không bị ép thành ngang/đứng. Kiểm tra cạnh lặp bằng số thực trước khi làm tròn mm.</summary>
        Private Shared Function Get_Shape_Ex_Match(points As List(Of cSTR_Point), profile As Tuple(Of Integer, String, Integer())) As cSTR_CTK_Info
            Dim dimensions As New Dictionary(Of Integer, Decimal)()
            Dim lengths As New List(Of Decimal)()
            For index As Integer = 0 To profile.Item2.Length - 1
                Dim first = points(index)
                Dim last = points(index + 1)
                Dim dx = last.X - first.X
                Dim dy = last.Y - first.Y
                Dim length = kcs_common.clsFunc_Math.Return_Khoang_Cach(first, last)
                Dim horizontal = Math.Abs(dy) <= length * 0.0000001D
                Dim vertical = Math.Abs(dx) <= length * 0.0000001D
                Dim matches As Boolean
                Select Case profile.Item2(index)
                    Case "E"c
                        matches = horizontal AndAlso dx > 0D
                    Case "W"c
                        matches = horizontal AndAlso dx < 0D
                    Case "N"c
                        matches = vertical AndAlso dy > 0D
                    Case "S"c
                        matches = vertical AndAlso dy < 0D
                    Case "R"c
                        matches = Not horizontal AndAlso Not vertical AndAlso dx > 0D AndAlso dy > 0D
                    Case "F"c
                        matches = Not horizontal AndAlso Not vertical AndAlso dx > 0D AndAlso dy < 0D
                    Case "C"c
                        Dim previous = points(index - 1)
                        Dim previousDx = first.X - previous.X
                        Dim previousDy = first.Y - previous.Y
                        Dim product = length * kcs_common.clsFunc_Math.Return_Khoang_Cach(previous, first)
                        Dim dot = previousDx * dx + previousDy * dy
                        Dim cross = previousDx * dy - previousDy * dx
                        matches = Math.Abs(dot) <= product * 0.0000001D AndAlso cross < 0D
                End Select
                If Not matches Then Return Nothing
                lengths.Add(length)
                If profile.Item1 = 44 OrElse profile.Item1 = 45 Then Continue For
                Dim tag = profile.Item3(index)
                If dimensions.ContainsKey(tag) Then
                    If Math.Abs(dimensions(tag) - length) > 0.001D Then Return Nothing
                Else
                    dimensions.Add(tag, length)
                End If
            Next
            If profile.Item1 = 44 OrElse profile.Item1 = 45 Then Return Get_Shape_Ex_Cumulative_Dimensions(profile.Item1, lengths)
            ' Hai cạnh xiên đối xứng của TK_22/TK_28 dùng chung một kích thước, không biểu diễn hai góc xiên khác nhau.
            If profile.Item1 = 21 OrElse profile.Item1 = 27 Then
                Dim firstSlope = profile.Item2.IndexOf("F"c)
                Dim lastSlope = profile.Item2.IndexOf("R"c)
                Dim firstDx = points(firstSlope + 1).X - points(firstSlope).X
                Dim firstDy = points(firstSlope + 1).Y - points(firstSlope).Y
                Dim lastDx = points(lastSlope + 1).X - points(lastSlope).X
                Dim lastDy = points(lastSlope + 1).Y - points(lastSlope).Y
                Dim product = kcs_common.clsFunc_Math.Return_Khoang_Cach(points(firstSlope), points(firstSlope + 1)) * kcs_common.clsFunc_Math.Return_Khoang_Cach(points(lastSlope), points(lastSlope + 1))
                If Math.Abs(firstDx * lastDy + firstDy * lastDx) > product * 0.0000001D Then Return Nothing
            End If
            If profile.Item1 = 37 Then
                Dim firstDx = points(1).X - points(0).X
                Dim firstDy = points(1).Y - points(0).Y
                Dim lastDx = points.Last().X - points(points.Count - 2).X
                Dim lastDy = points.Last().Y - points(points.Count - 2).Y
                If Math.Abs(firstDx * lastDy - firstDy * lastDx) > lengths(0) * lengths.Last() * 0.0000001D Then Return Nothing
            End If
            Dim row As New cSTR_CTK_Info With {.Type_ID = profile.Item1}
            For Each dimension In dimensions
                Dim value = CInt(Math.Round(dimension.Value))
                Select Case dimension.Key
                    Case 1
                        row.L1 = value
                    Case 2
                        row.L2 = value
                    Case 3
                        row.L3 = value
                    Case 4
                        row.L4 = value
                    Case 5
                        row.L5 = value
                    Case 6
                        row.L6 = value
                    Case 7
                        row.L7 = value
                End Select
            Next
            Return row
        End Function

        ''' <summary>Lấy tag của TK_45/TK_46 từ các đoạn kích thước cộng dồn trong DWG; kiểm tra phần còn lại dương, không gán chiều dài toàn cạnh cho một tag chỉ đo một phần cạnh.</summary>
        Private Shared Function Get_Shape_Ex_Cumulative_Dimensions(typeId As Integer, lengths As List(Of Decimal)) As cSTR_CTK_Info
            Dim values As Decimal()
            If typeId = 44 Then
                values = {lengths(0), lengths(1) - lengths(3), lengths(2), lengths(3), lengths(4) - lengths(2), lengths(5), 0D}
            Else
                values = {lengths(0), lengths(1), lengths(2) - lengths(4), lengths(3), lengths(4), lengths(5) - lengths(3), lengths(6)}
            End If
            Dim dimensionCount As Integer = 7
            If typeId = 44 Then dimensionCount = 6
            If values.Take(dimensionCount).Any(Function(value) value <= 0.001D) Then Return Nothing
            Dim row As New cSTR_CTK_Info With {.Type_ID = typeId}
            row.L1 = CInt(Math.Round(values(0)))
            row.L2 = CInt(Math.Round(values(1)))
            row.L3 = CInt(Math.Round(values(2)))
            row.L4 = CInt(Math.Round(values(3)))
            row.L5 = CInt(Math.Round(values(4)))
            row.L6 = CInt(Math.Round(values(5)))
            row.L7 = CInt(Math.Round(values(6)))
            Return row
        End Function

        ''' <summary>Khóa hình học vật lý từ toàn bộ chiều dài và góc uốn có dấu; bất biến khi tịnh tiến/xoay/đảo đầu/phản chiếu, độc lập cách đặt block và tag minh họa.</summary>
        Friend Shared Function Get_Shape_Key(source As List(Of cSTR_Point)) As String
            Dim points = Get_Shape_Points(source)
            If points.Count < 2 Then Throw New InvalidOperationException("Đường thép phải có ít nhất hai điểm vật lý phân biệt.")
            Dim variants As New List(Of String)()
            For Each reverse As Boolean In New Boolean() {False, True}
                Dim ordered = points.ToList()
                If reverse Then ordered.Reverse()
                For Each mirror As Integer In New Integer() {1, -1}
                    Dim tokens As New List(Of String)()
                    For index As Integer = 1 To ordered.Count - 1
                        Dim length = kcs_common.clsFunc_Math.Return_Khoang_Cach(ordered(index - 1), ordered(index))
                        tokens.Add(Math.Round(length, 3).ToString("0.###", CultureInfo.InvariantCulture))
                        If index < ordered.Count - 1 Then
                            Dim a = ordered(index - 1)
                            Dim b = ordered(index)
                            Dim c = ordered(index + 1)
                            Dim cross = (b.X - a.X) * (c.Y - b.Y) - (b.Y - a.Y) * (c.X - b.X)
                            Dim dot = (b.X - a.X) * (c.X - b.X) + (b.Y - a.Y) * (c.Y - b.Y)
                            Dim turn = Math.Atan2(CDbl(cross), CDbl(dot))
                            tokens.Add(Math.Round(turn * mirror, 9).ToString("0.#########", CultureInfo.InvariantCulture))
                        End If
                    Next
                    variants.Add(String.Join("/", tokens))
                Next
            Next
            Dim geometry = variants.OrderBy(Function(value) value, StringComparer.Ordinal).First()
            Return geometry
        End Function

        ''' <summary>Chuẩn hóa thứ tự các tag khi đảo đầu/lật một mẫu đối xứng; không hoán thân với chân neo hoặc sắp xếp các đoạn tùy theo độ dài.</summary>
        Private Shared Function Get_Shape_Ex_Dimensions(row As cSTR_CTK_Info) As String
            Dim dimensions As Integer() = {row.L1, row.L2, row.L3, row.L4, row.L5, row.L6, row.L7}
            Return String.Join(":", dimensions.Select(Function(value) value.ToString("D10", CultureInfo.InvariantCulture)))
        End Function

        ''' <summary>Bỏ điểm trùng và nút thẳng hàng cùng chiều theo dung sai cấp số; trả danh sách mới, giữ mọi góc uốn vật lý và đoạn quay ngược.</summary>
        Friend Shared Function Get_Shape_Points(source As List(Of cSTR_Point)) As List(Of cSTR_Point)
            Dim points As New List(Of cSTR_Point)()
            For Each point In source
                If points.Count > 0 AndAlso kcs_common.clsFunc_Math.Return_Khoang_Cach(points.Last(), point) <= 0.001D Then Continue For
                While points.Count >= 2
                    Dim first = points(points.Count - 2)
                    Dim second = points.Last()
                    Dim dx1 = second.X - first.X
                    Dim dy1 = second.Y - first.Y
                    Dim dx2 = point.X - second.X
                    Dim dy2 = point.Y - second.Y
                    Dim cross = dx1 * dy2 - dy1 * dx2
                    Dim product = kcs_common.clsFunc_Math.Return_Khoang_Cach(first, second) * kcs_common.clsFunc_Math.Return_Khoang_Cach(second, point)
                    If Math.Abs(cross) > product * 0.0000001D OrElse dx1 * dx2 + dy1 * dy2 <= 0D Then Exit While
                    points.RemoveAt(points.Count - 1)
                End While
                points.Add(point)
            Next
            Return points
        End Function
    End Class
End Namespace
