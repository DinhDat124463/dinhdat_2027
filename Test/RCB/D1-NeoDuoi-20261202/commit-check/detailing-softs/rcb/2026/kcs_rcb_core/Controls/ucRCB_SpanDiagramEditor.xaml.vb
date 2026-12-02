Imports System.Collections.ObjectModel
Imports System.Globalization
Imports kcs_rcb_core.clsSYS_VAR

Public Class ucRCB_SpanDiagramEditor
    ''' <summary>Xác nhận chiều dài ô nhịp và áp dụng sơ đồ khi nhấn Enter.</summary>
    Private Sub grdSpans_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        If e.Key <> Key.Enter Then
            Return
        End If
        Dim input As TextBox = TryCast(Keyboard.FocusedElement, TextBox)
        If input Is Nothing Then
            Return
        End If
        e.Handled = True
        Dim binding = input.GetBindingExpression(TextBox.TextProperty)
        If binding IsNot Nothing Then
            binding.UpdateSource()
        End If
        CommitGridEdit()
        RaiseDiagramChange()
    End Sub

    Public Event ApplyRequested(change As cSTR_RCB_SpanDiagramChange)
    Public Event ValidationFailed(messages As List(Of String))

    Public ReadOnly Property SpanRows As New ObservableCollection(Of cSTR_RCB_SpanRow)()

    ''' <summary>
    ''' Xóa bảng sơ đồ hiện tại và tạo một dòng chỉnh sửa cho mỗi nhịp trong mô hình, sao chép chiều dài và đánh số bắt đầu từ 1.
    ''' </summary>
    Public Sub BindBeam(beam As cSTR_RCB_INFO)
        SpanRows.Clear()
        If beam Is Nothing OrElse beam.List_Beam Is Nothing Then
            Return
        End If
        For index As Integer = 0 To beam.List_Beam.Count - 1
            Dim row As New cSTR_RCB_SpanRow()
            row.Number = index + 1
            row.Length = beam.List_Beam(index).Length
            SpanRows.Add(row)
        Next
    End Sub

    ''' <summary>
    ''' Xác nhận ô và dòng đang sửa, thêm một dòng nhịp với chiều dài của nhịp cuối hoặc 4000 khi bảng rỗng, rồi chọn và cuộn tới dòng mới.
    ''' </summary>
    Private Sub btnAddSpan_Click(sender As Object, e As RoutedEventArgs)
        CommitGridEdit()
        Dim length As Decimal = 4000
        If SpanRows.Count > 0 Then
            length = SpanRows(SpanRows.Count - 1).Length
        End If
        Dim row As New cSTR_RCB_SpanRow()
        row.Number = SpanRows.Count + 1
        row.Length = length
        SpanRows.Add(row)
        grdSpans.SelectedItem = row
        grdSpans.ScrollIntoView(row)
    End Sub

    ''' <summary>
    ''' Xác nhận dữ liệu đang sửa rồi xóa dòng nhịp được chọn, hoặc dòng cuối khi chưa có lựa chọn, và đánh số lại bảng. Phát ValidationFailed nếu thao tác sẽ làm sơ đồ còn dưới một nhịp.
    ''' </summary>
    Private Sub btnDeleteSpan_Click(sender As Object, e As RoutedEventArgs)
        CommitGridEdit()
        If SpanRows.Count <= 1 Then
            RaiseEvent ValidationFailed(New List(Of String) From {"Sơ đồ dầm phải có ít nhất một nhịp."})
            Return
        End If
        Dim row As cSTR_RCB_SpanRow = TryCast(grdSpans.SelectedItem, cSTR_RCB_SpanRow)
        If row Is Nothing Then
            row = SpanRows(SpanRows.Count - 1)
        End If
        SpanRows.Remove(row)
        RenumberRows()
    End Sub

    ''' <summary>
    ''' Xác nhận dữ liệu đang sửa trong bảng rồi kiểm tra và gửi yêu cầu áp dụng danh sách chiều dài nhịp.
    ''' </summary>
    Private Sub btnApplyDiagram_Click(sender As Object, e As RoutedEventArgs)
        CommitGridEdit()
        RaiseDiagramChange()
    End Sub

    ''' <summary>
    ''' Tạo yêu cầu sơ đồ từ các chiều dài nhịp dương trong bảng. Phát ValidationFailed khi có chiều dài không dương hoặc thiếu nhịp; phát ApplyRequested khi toàn bộ dữ liệu hợp lệ.
    ''' </summary>
    Private Sub RaiseDiagramChange()
        Dim messages As New List(Of String)()
        Dim change As New cSTR_RCB_SpanDiagramChange()
        For Each row As cSTR_RCB_SpanRow In SpanRows
            If row.Length <= 0 Then
                messages.Add("Chiều dài nhịp " & row.Number.ToString(CultureInfo.InvariantCulture) & " phải lớn hơn 0.")
            Else
                change.Lengths.Add(row.Length)
            End If
        Next
        If change.Lengths.Count = 0 Then
            messages.Add("Sơ đồ dầm phải có ít nhất một nhịp.")
        End If
        If messages.Count > 0 Then
            RaiseEvent ValidationFailed(messages)
            Return
        End If
        RaiseEvent ApplyRequested(change)
    End Sub

    ''' <summary>
    ''' Yêu cầu DataGrid xác nhận cả ô và dòng đang chỉnh sửa trước khi đọc hoặc thay đổi bảng nhịp.
    ''' </summary>
    Private Sub CommitGridEdit()
        grdSpans.CommitEdit(DataGridEditingUnit.Cell, True)
        grdSpans.CommitEdit(DataGridEditingUnit.Row, True)
    End Sub

    ''' <summary>
    ''' Đánh số lại các dòng nhịp liên tiếp từ 1 theo thứ tự hiện tại và làm mới phần hiển thị của DataGrid.
    ''' </summary>
    Private Sub RenumberRows()
        For index As Integer = 0 To SpanRows.Count - 1
            SpanRows(index).Number = index + 1
        Next
        grdSpans.Items.Refresh()
    End Sub
End Class
