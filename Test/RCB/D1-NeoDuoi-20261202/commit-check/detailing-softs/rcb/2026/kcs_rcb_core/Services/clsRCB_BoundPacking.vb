Imports System.Windows

''' <summary>Chọn các dòng bằng kích thước bound, theo thứ tự đầu vào và giới hạn nhóm.</summary>
Friend NotInheritable Class clsRCB_BoundPacking
    Friend Const Tolerance As Double = 0.0001D

    Friend Structure Figure
        Public Bounds As Rect
        Public RowLimit As Integer
        Public PreferInline As Boolean
    End Structure

    Friend Structure Row
        Public First As Integer
        Public Ending As Integer
        Public Frame As Integer
        Public NumberInFrame As Integer
        Public Down As Double
        Public Height As Double

        Public ReadOnly Property Bottom As Double
            Get
                Return Down + Height
            End Get
        End Property
    End Structure

    Private ReadOnly _items As Figure()
    Private ReadOnly _width As Double
    Private ReadOnly _height As Double
    Private ReadOnly _gap As Double
    Private ReadOnly _maxRows As Integer

    Friend Sub New(items As Figure(), width As Double, height As Double, gap As Double, maxRows As Integer)
        _items = items
        _width = width
        _height = height
        _gap = gap
        _maxRows = maxRows
    End Sub

    ''' <summary>Chọn ít khung hơn, rồi đến chiều cao trống liền mạch trong khung cuối.</summary>
    Friend Function Pack() As List(Of Row)
        Dim greedy = Pack_Ex_Greedy()
        Dim alternative = Pack_Ex_Find_Rows()
        If Pack_Ex_Is_Better(alternative.Last(), greedy.Last()) Then Return alternative
        Return greedy
    End Function

    Private Shared Function Pack_Ex_Is_Better(candidate As Row, current As Row) As Boolean
        If current.Frame = 0 Then Return True
        If candidate.Frame <> current.Frame Then Return candidate.Frame < current.Frame
        If Math.Abs(candidate.Bottom - current.Bottom) > Tolerance Then Return candidate.Bottom < current.Bottom
        Return candidate.NumberInFrame < current.NumberInFrame
    End Function

    ''' <summary>Lấy phương án tuần tự làm mốc, kể cả khi còn ít dòng trong khung.</summary>
    Private Function Pack_Ex_Greedy() As List(Of Row)
        Dim path As New List(Of Row)()
        Dim previous As New Row()
        Dim first = 0
        While first < _items.Length
            Dim after = first
            Dim width As Double = 0D
            Dim height As Double = 0D
            Dim firstRow = Pack_Ex_Append_Row(previous, first, first + 1, _items(first).Bounds.Height)
            Dim availableHeight = _height - firstRow.Down
            While after < _items(first).RowLimit
                Dim bounds = _items(after).Bounds
                Dim proposed = width + bounds.Width
                If after > first Then proposed += _gap
                If proposed > _width + Tolerance OrElse bounds.Height > availableHeight + Tolerance Then Exit While
                width = proposed
                height = Math.Max(height, bounds.Height)
                after += 1
            End While
            previous = Pack_Ex_Append_Row(previous, first, after, height)
            path.Add(previous)
            first = after
        End While
        Return path
    End Function

    ''' <summary>Với mỗi tiền tố, xét điểm cuối của từng khoảng có cùng chiều cao dòng.</summary>
    Private Function Pack_Ex_Find_Rows() As List(Of Row)
        Dim furthest = Pack_Ex_Measure_Row_Limits()
        Dim nextHigher = Pack_Ex_Find_Next_Higher()
        Dim states(_items.Length) As Row
        For first = 0 To _items.Length - 1
            Dim previous = states(first)
            If first > 0 AndAlso previous.Frame = 0 Then Continue For
            Dim limit = furthest(first)
            Dim highest = first
            If _items(first).PreferInline Then
                Dim firstRow = Pack_Ex_Append_Row(previous, first, first + 1, _items(first).Bounds.Height)
                Dim availableHeight = _height - firstRow.Down
                While nextHigher(highest) < limit AndAlso _items(nextHigher(highest)).Bounds.Height <= availableHeight + Tolerance
                    highest = nextHigher(highest)
                End While
                Pack_Ex_Keep_Row(states, previous, first, Math.Min(limit, nextHigher(highest)), _items(highest).Bounds.Height)
                Continue For
            End If
            While highest < limit
                Dim after = Math.Min(limit, nextHigher(highest))
                Pack_Ex_Keep_Row(states, previous, first, after, _items(highest).Bounds.Height)
                highest = after
            End While
        Next
        Dim path As New List(Of Row)()
        Dim cursor = _items.Length
        While cursor > 0
            Dim best = states(cursor)
            If best.Frame = 0 OrElse best.First >= cursor Then Throw New InvalidOperationException("Không tìm được cách xếp bound hợp lệ.")
            path.Add(best)
            cursor = best.First
        End While
        path.Reverse()
        Return path
    End Function

    ''' <summary>Tìm giới hạn bề rộng của mọi dòng bằng một cửa sổ trượt.</summary>
    Private Function Pack_Ex_Measure_Row_Limits() As Integer()
        Dim furthest(_items.Length - 1) As Integer
        Dim right As Integer
        Dim width As Double
        For start = 0 To _items.Length - 1
            While right < _items(start).RowLimit
                Dim proposed = width + _items(right).Bounds.Width
                If right > start Then proposed += _gap
                If proposed > _width + Tolerance Then Exit While
                right += 1
                width = proposed
            End While
            furthest(start) = right
            If right = start + 1 Then
                width = 0D
            Else
                width -= _items(start).Bounds.Width + _gap
            End If
        Next
        Return furthest
    End Function

    ''' <summary>Tìm hình cao hơn kế tiếp bằng ngăn xếp đơn điệu.</summary>
    Private Function Pack_Ex_Find_Next_Higher() As Integer()
        Dim result(_items.Length - 1) As Integer
        Dim stack(_items.Length - 1) As Integer
        Dim count As Integer
        For index = _items.Length - 1 To 0 Step -1
            While count > 0 AndAlso _items(stack(count - 1)).Bounds.Height <= _items(index).Bounds.Height
                count -= 1
            End While
            result(index) = _items.Length
            If count > 0 Then result(index) = stack(count - 1)
            stack(count) = index
            count += 1
        Next
        Return result
    End Function

    Private Sub Pack_Ex_Keep_Row(states As Row(), previous As Row, first As Integer, after As Integer, height As Double)
        Dim candidate = Pack_Ex_Append_Row(previous, first, after, height)
        If Pack_Ex_Is_Better(candidate, states(after)) Then states(after) = candidate
    End Sub

    Private Function Pack_Ex_Append_Row(previous As Row, first As Integer, after As Integer, height As Double) As Row
        Dim top = previous.Bottom + _gap
        Dim frame = previous.Frame
        Dim number = previous.NumberInFrame + 1
        If frame = 0 OrElse number > _maxRows OrElse top + height > _height + Tolerance Then
            frame += 1
            number = 1
            top = 0D
        End If
        Return New Row With {.First = first, .Ending = after, .Frame = frame, .NumberInFrame = number, .Down = top, .Height = height}
    End Function
End Class
