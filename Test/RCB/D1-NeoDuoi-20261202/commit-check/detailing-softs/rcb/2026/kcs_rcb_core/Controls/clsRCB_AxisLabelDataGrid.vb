Imports System.Windows
Imports System.Windows.Controls

''' <summary>Bảng tên trục dùng nguyên style KCS; tránh nạp thêm theme hệ thống cho dòng đã có template tường minh.</summary>
Public NotInheritable Class clsRCB_AxisLabelDataGrid
    Inherits DataGrid

    ''' <summary>Tạo dòng bằng factory WPF hiện có; khi style đã cấp template, bỏ lookup theme mặc định và giữ snap pixel như dòng native.</summary>
    Protected Overrides Function GetContainerForItemOverride() As DependencyObject
        Dim row As DataGridRow = DirectCast(MyBase.GetContainerForItemOverride(), DataGridRow)
        If GetContainerForItemOverride_Ex_Has_Row_Template() Then
            row.OverridesDefaultStyle = True
            row.SnapsToDevicePixels = True
        End If
        Return row
    End Function

    ''' <summary>Kiểm tra template của style dòng hiện hành và chuỗi kế thừa; thiếu template vẫn giữ theme/factory WPF mặc định.</summary>
    Private Function GetContainerForItemOverride_Ex_Has_Row_Template() As Boolean
        Dim currentStyle As Style = RowStyle
        While currentStyle IsNot Nothing
            For Each item As SetterBase In currentStyle.Setters
                Dim templateSetter As Setter = TryCast(item, Setter)
                If templateSetter IsNot Nothing AndAlso templateSetter.Property Is Control.TemplateProperty Then
                    Return True
                End If
            Next
            currentStyle = currentStyle.BasedOn
        End While
        Return False
    End Function
End Class
