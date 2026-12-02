Imports System.Collections.ObjectModel
Imports System.Globalization
Imports kcs_common
Imports kcs_rcb_core.clsSYS_VAR

Public Class ucRCB_AxisLabelEditor
    Public Event ApplyRequested(change As cSTR_RCB_AxisLabelsChange)
    Public Event ValidationFailed(messages As List(Of String))

    Public ReadOnly Property AxisRows As New ObservableCollection(Of cSTR_RCB_AxisLabelRow)()

    ''' <summary>
    ''' Đồng bộ dòng theo gối và LabelAxit, giữ dòng không đổi và bỏ nội dung chưa nhận. Nạp collection đầy đủ cho lượt đầu bằng SetCurrentValue để giữ binding khi control chưa có visual ancestor.
    ''' </summary>
    Public Sub BindBeam(beam As cSTR_RCB_INFO)
        grdAxisLabels.CancelEdit(DataGridEditingUnit.Cell)
        grdAxisLabels.CancelEdit(DataGridEditingUnit.Row)
        Dim supportCount As Integer = 0
        If beam IsNot Nothing AndAlso beam.List_Support IsNot Nothing Then
            supportCount = beam.List_Support.Count
        End If
        While AxisRows.Count > supportCount
            AxisRows.RemoveAt(AxisRows.Count - 1)
        End While
        For index As Integer = 0 To supportCount - 1
            Dim label As String = String.Empty
            If beam.LabelAxit IsNot Nothing AndAlso index < beam.LabelAxit.Count Then
                label = If(beam.LabelAxit(index), String.Empty)
            End If
            If index < AxisRows.Count Then
                Dim currentRow = AxisRows(index)
                If currentRow.Number = index + 1 AndAlso String.Equals(currentRow.Label, label, StringComparison.Ordinal) Then Continue For
                AxisRows(index) = New cSTR_RCB_AxisLabelRow With {.Number = index + 1, .Label = label}
            Else
                AxisRows.Add(New cSTR_RCB_AxisLabelRow With {.Number = index + 1, .Label = label})
            End If
        Next
        If Not Object.ReferenceEquals(grdAxisLabels.ItemsSource, AxisRows) Then
            grdAxisLabels.SetCurrentValue(ItemsControl.ItemsSourceProperty, AxisRows)
        End If
    End Sub

    ''' <summary>
    ''' Đồng bộ các dòng vừa pick/quét, chỉ thêm/bớt phần chọn thay đổi khi dòng đầu giữ nguyên; giữ thứ tự và dòng bắt đầu auto như cách chọn từ đầu.
    ''' </summary>
    Public Sub SelectAxes(indexes As IEnumerable(Of Integer))
        Dim desiredRows As New List(Of cSTR_RCB_AxisLabelRow)()
        If indexes IsNot Nothing Then
            For Each index As Integer In indexes.Distinct().OrderBy(Function(value) value)
                If index >= 0 AndAlso index < AxisRows.Count Then desiredRows.Add(AxisRows(index))
            Next
        End If
        Dim selectedRows = grdAxisLabels.SelectedItems.OfType(Of cSTR_RCB_AxisLabelRow)().ToList()
        If selectedRows.SequenceEqual(desiredRows) Then Return
        Dim keepFirstRow As Boolean = desiredRows.Count > 0 AndAlso Object.ReferenceEquals(grdAxisLabels.SelectedItem, desiredRows(0))
        If keepFirstRow Then
            For Each row In selectedRows
                If Not desiredRows.Contains(row) Then grdAxisLabels.SelectedItems.Remove(row)
            Next
        Else
            grdAxisLabels.SelectedItems.Clear()
        End If
        For Each row In desiredRows
            If Not grdAxisLabels.SelectedItems.Contains(row) Then
                grdAxisLabels.SelectedItems.Add(row)
            End If
        Next
    End Sub

    ''' <summary>
    ''' Xác nhận nội dung Tên trục người dùng sửa trực tiếp trong bảng và phát yêu cầu cập nhật mô hình.
    ''' </summary>
    Private Sub btnApplyAxisLabels_Click(sender As Object, e As RoutedEventArgs)
        CommitGridEdit()
        RaiseChange()
    End Sub

    ''' <summary>
    ''' Đánh tiếp Tên trục từ dòng đang chọn theo hàm AutoLabel_Grid của Vẽ lưới DSG; giữ nguyên toàn bộ Tên trục đứng trước dòng bắt đầu.
    ''' </summary>
    Private Sub btnAutoAxisLabels_Click(sender As Object, e As RoutedEventArgs)
        CommitGridEdit()
        If AxisRows.Count = 0 Then
            RaiseEvent ValidationFailed(New List(Of String) From {"Dầm chưa có trục để đánh số."})
            Return
        End If
        Dim startIndex As Integer = grdAxisLabels.SelectedIndex
        If startIndex < 0 OrElse startIndex >= AxisRows.Count Then
            RaiseEvent ValidationFailed(New List(Of String) From {"Hãy chọn trục bắt đầu auto đánh số."})
            Return
        End If
        Dim currentLabel As String = If(AxisRows(startIndex).Label, String.Empty).Trim()
        If currentLabel = String.Empty OrElse currentLabel = "*" Then
            currentLabel = (startIndex + 1).ToString(CultureInfo.InvariantCulture)
            AxisRows(startIndex).Label = currentLabel
        End If
        Try
            For index As Integer = startIndex + 1 To AxisRows.Count - 1
                currentLabel = clsFunc.AutoLabel_Grid(currentLabel)
                AxisRows(index).Label = currentLabel
            Next
        Catch ex As Exception
            RaiseEvent ValidationFailed(New List(Of String) From {"Tên trục bắt đầu không phù hợp để auto đánh số: " & currentLabel & "."})
            Return
        End Try
        grdAxisLabels.Items.Refresh()
        RaiseChange()
    End Sub

    ''' <summary>
    ''' Xử lý phím Delete ngay trong danh sách để đổi Tên trục của các dòng được chọn thành dấu sao.
    ''' </summary>
    Private Sub grdAxisLabels_PreviewKeyDown(sender As Object, e As KeyEventArgs)
        Dim input As TextBox = TryCast(Keyboard.FocusedElement, TextBox)
        If input IsNot Nothing Then
            If e.Key = Key.Enter Then
                e.Handled = True
                Dim binding = input.GetBindingExpression(TextBox.TextProperty)
                If binding IsNot Nothing Then
                    binding.UpdateSource()
                End If
                CommitGridEdit()
                RaiseChange()
            End If
            Return
        End If
        If e.Key <> Key.Delete Then
            Return
        End If
        DeleteSelectedAxisNames()
        e.Handled = True
    End Sub

    ''' <summary>
    ''' Đổi Tên trục của các dòng đang chọn thành dấu sao, giữ nguyên ID trục và phát yêu cầu refresh mô hình.
    ''' </summary>
    Private Sub btnDeleteAxisLabels_Click(sender As Object, e As RoutedEventArgs)
        DeleteSelectedAxisNames()
    End Sub

    ''' <summary>
    ''' Đổi Tên trục của các dòng đang chọn thành dấu sao khi gọi từ button hoặc phím Delete, rồi phát yêu cầu cập nhật mô hình.
    ''' </summary>
    Public Sub DeleteSelectedAxisNames()
        CommitGridEdit()
        Dim selectedRows As List(Of cSTR_RCB_AxisLabelRow) = grdAxisLabels.SelectedItems.OfType(Of cSTR_RCB_AxisLabelRow)().ToList()
        If selectedRows.Count = 0 Then
            RaiseEvent ValidationFailed(New List(Of String) From {"Hãy chọn ít nhất một trục cần xóa Tên trục."})
            Return
        End If
        For Each row As cSTR_RCB_AxisLabelRow In selectedRows
            row.Label = "*"
        Next
        grdAxisLabels.Items.Refresh()
        RaiseChange()
    End Sub

    ''' <summary>
    ''' Tạo yêu cầu cập nhật từ danh sách Tên trục hiện tại; không dùng cột ID trục làm giá trị thay thế.
    ''' </summary>
    Private Sub RaiseChange()
        Dim change As New cSTR_RCB_AxisLabelsChange()
        For Each row As cSTR_RCB_AxisLabelRow In AxisRows
            change.Labels.Add(If(row.Label, String.Empty).Trim())
        Next
        RaiseEvent ApplyRequested(change)
    End Sub

    ''' <summary>
    ''' Yêu cầu DataGrid xác nhận cả ô và dòng đang chỉnh sửa trước khi đọc danh sách Tên trục.
    ''' </summary>
    Private Sub CommitGridEdit()
        grdAxisLabels.CommitEdit(DataGridEditingUnit.Cell, True)
        grdAxisLabels.CommitEdit(DataGridEditingUnit.Row, True)
    End Sub
End Class
