Imports System.Globalization
Imports System.Linq
Imports System.Windows
Imports System.Windows.Controls
Imports System.Windows.Input
Imports System.Windows.Media
Imports System.Text.RegularExpressions
Imports kcs_common_wpf

''' <summary>Ứng xử giao diện cho TextBox số: tính bằng lõi hiện có trước handler Enter của form; ô chữ không được đánh dấu nên không bị can thiệp.</summary>
Public NotInheritable Class clsRCB_NumericInput
    ''' <summary>Đánh dấu rõ ô hoặc cột bảng nhập một số; không suy đoán theo nội dung hoặc tên control.</summary>
    Public Shared ReadOnly IsNumericProperty As DependencyProperty = DependencyProperty.RegisterAttached("IsNumeric", GetType(Boolean), GetType(clsRCB_NumericInput), New PropertyMetadata(False))
    ''' <summary>Cho phép nhãn chữ trong trường cao độ hỗn hợp; chỉ tính khi người dùng nhập biểu thức số.</summary>
    Public Shared ReadOnly AllowTextProperty As DependencyProperty = DependencyProperty.RegisterAttached("AllowText", GetType(Boolean), GetType(clsRCB_NumericInput), New PropertyMetadata(False))
    ''' <summary>Danh sách chiều dài dùng dấu phân cách hiện có; mỗi mục được tính riêng, không dùng bộ tính khác.</summary>
    Public Shared ReadOnly IsNumericListProperty As DependencyProperty = DependencyProperty.RegisterAttached("IsNumericList", GetType(Boolean), GetType(clsRCB_NumericInput), New PropertyMetadata(False))

    ''' <summary>Đăng ký ở đầu tuyến Preview để tính trước handler form/UserControl; chặn Enter mặc định ở ô số khi chưa có handler nghiệp vụ xử lý.</summary>
    Shared Sub New()
        EventManager.RegisterClassHandler(GetType(Window), Keyboard.PreviewKeyDownEvent, New KeyEventHandler(AddressOf Calculate_Enter))
        EventManager.RegisterClassHandler(GetType(UserControl), Keyboard.PreviewKeyDownEvent, New KeyEventHandler(AddressOf Calculate_Enter))
        EventManager.RegisterClassHandler(GetType(TextBox), Keyboard.KeyDownEvent, New KeyEventHandler(AddressOf Calculate_Enter_Ex_Stop_Default_Button))
    End Sub

    ''' <summary>Đọc cờ ô số của TextBox hoặc DataGridColumn.</summary>
    Public Shared Function GetIsNumeric(target As DependencyObject) As Boolean
        Return CBool(target.GetValue(IsNumericProperty))
    End Function
    ''' <summary>Gắn cờ ô số cho TextBox hoặc DataGridColumn.</summary>
    Public Shared Sub SetIsNumeric(target As DependencyObject, value As Boolean)
        target.SetValue(IsNumericProperty, value)
    End Sub
    ''' <summary>Đọc quyền giữ nhãn chữ của trường cao độ hỗn hợp.</summary>
    Public Shared Function GetAllowText(target As DependencyObject) As Boolean
        Return CBool(target.GetValue(AllowTextProperty))
    End Function
    ''' <summary>Gắn quyền giữ nhãn chữ, không tính tên hoặc chuỗi cao độ không phải biểu thức.</summary>
    Public Shared Sub SetAllowText(target As DependencyObject, value As Boolean)
        target.SetValue(AllowTextProperty, value)
    End Sub
    ''' <summary>Đọc cờ danh sách số được đánh dấu rõ.</summary>
    Public Shared Function GetIsNumericList(target As DependencyObject) As Boolean
        Return CBool(target.GetValue(IsNumericListProperty))
    End Function
    ''' <summary>Gắn cờ danh sách số cho trường chiều dài bổ sung.</summary>
    Public Shared Sub SetIsNumericList(target As DependencyObject, value As Boolean)
        target.SetValue(IsNumericListProperty, value)
    End Sub

    ''' <summary>Tính nội dung một ô đã đánh dấu; lỗi giữ nguyên chuỗi và binding. Không xác nhận form, không tự làm tròn số nguyên hay sửa model ngoài binding sẵn có.</summary>
    Public Shared Function Try_Calculate_Input(input As TextBox, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        If input Is Nothing OrElse input.IsReadOnly OrElse Not input.IsEnabled Then Return True
        Dim target = Calculate_Enter_Ex_Get_Target(input)
        If target Is Nothing Then Return True
        If GetAllowText(target) AndAlso Calculate_Enter_Ex_Is_Label(input.Text) Then Return True
        Dim expressions As New List(Of String)()
        If GetIsNumericList(target) Then
            For Each entry In input.Text.Split({";"c, ","c, ChrW(10), ChrW(13)}, StringSplitOptions.RemoveEmptyEntries)
                If entry.IndexOfAny("+-*/()".ToCharArray()) < 0 Then
                    expressions.AddRange(Regex.Split(entry.Trim(), "\s+").Where(Function(item) item.Length > 0))
                Else
                    expressions.Add(entry.Trim())
                End If
            Next
            If expressions.Count = 0 Then Return True
        Else
            Dim plainNumber As Decimal
            Dim numericStyle = NumberStyles.AllowLeadingSign Or NumberStyles.AllowDecimalPoint
            If Decimal.TryParse(input.Text.Trim().Replace(",", "."), numericStyle, CultureInfo.InvariantCulture, plainNumber) Then
                If input.GetBindingExpression(TextBox.TextProperty) IsNot Nothing Then input.SetCurrentValue(TextBox.TextProperty, Calculate_Enter_Ex_Format_Value(input, plainNumber))
                Return True
            End If
            expressions.Add(input.Text)
        End If
        Dim results As New List(Of String)()
        For Each expression In expressions
            Dim value As Decimal
            Dim calculationErrors As New List(Of String)()
            If Not clsRCB_EditService.Try_Calculate_Length(expression, value, calculationErrors) Then
                For Each message In calculationErrors
                    msg_error.Add(message.Replace("chiều dài", "giá trị số"))
                Next
                Return False
            End If
            results.Add(Calculate_Enter_Ex_Format_Value(input, value))
        Next
        input.SetCurrentValue(TextBox.TextProperty, String.Join("; ", results))
        input.CaretIndex = input.Text.Length
        Return True
    End Function

    ''' <summary>Định dạng kết quả theo culture của binding khi có, tránh dấu phẩy thập phân bị hiểu thành phân cách hàng nghìn trong DataGrid; ô tự đọc số dùng InvariantCulture.</summary>
    Private Shared Function Calculate_Enter_Ex_Format_Value(input As TextBox, value As Decimal) As String
        Dim culture As CultureInfo = CultureInfo.InvariantCulture
        Dim binding = input.GetBindingExpression(TextBox.TextProperty)
        If binding IsNot Nothing Then
            culture = binding.ParentBinding.ConverterCulture
            If culture Is Nothing Then culture = input.Language.GetSpecificCulture()
        End If
        Return value.ToString("0.############################", culture)
    End Function

    ''' <summary>Tính trước tuyến Preview của form, giữ handler xác nhận hiện có khi thành công; lỗi được hiển thị tại giao diện và chặn xác nhận sai.</summary>
    Private Shared Sub Calculate_Enter(sender As Object, e As KeyEventArgs)
        If e.Key <> Key.Enter OrElse e.Handled Then Return
        Dim input = Calculate_Enter_Ex_Find_Input(e.OriginalSource)
        If input Is Nothing Then Return
        Dim msg_error As New List(Of String)()
        If Try_Calculate_Input(input, msg_error) Then Return
        e.Handled = True
        Dim owner = Window.GetWindow(input)
        If owner IsNot Nothing Then ToastService.Show(owner, String.Join(Environment.NewLine, msg_error), ToastService.ENUM_ToastType.Warning)
    End Sub

    ''' <summary>Ngăn Enter trong ô số tự kích nút mặc định; DataGrid và handler Preview sẵn có vẫn tự xác nhận ô/dòng theo luồng nghiệp vụ.</summary>
    Private Shared Sub Calculate_Enter_Ex_Stop_Default_Button(sender As Object, e As KeyEventArgs)
        If e.Key <> Key.Enter OrElse e.Handled Then Return
        Dim input = TryCast(sender, TextBox)
        If input Is Nothing OrElse input.IsReadOnly OrElse Not input.IsEnabled Then Return
        Dim target = Calculate_Enter_Ex_Get_Target(input)
        If target Is Nothing Then Return
        If GetAllowText(target) AndAlso Calculate_Enter_Ex_Is_Label(input.Text) Then Return
        Dim parent As DependencyObject = input
        While parent IsNot Nothing
            If TypeOf parent Is DataGridCell Then Return
            parent = Calculate_Enter_Ex_Get_Parent(parent)
        End While
        e.Handled = True
    End Sub

    ''' <summary>Tìm TextBox phát phím, kể cả khi OriginalSource là phần tử bên trong template.</summary>
    Private Shared Function Calculate_Enter_Ex_Find_Input(source As Object) As TextBox
        Dim current = TryCast(source, DependencyObject)
        While current IsNot Nothing
            If TypeOf current Is TextBox Then Return DirectCast(current, TextBox)
            current = Calculate_Enter_Ex_Get_Parent(current)
        End While
        Return Nothing
    End Function

    ''' <summary>Tìm dấu hiệu số trực tiếp hoặc từ đúng cột của ô DataGrid đang nhập; không đánh dấu cả bảng có cột tên chữ.</summary>
    Private Shared Function Calculate_Enter_Ex_Get_Target(input As TextBox) As DependencyObject
        If GetIsNumeric(input) OrElse GetIsNumericList(input) Then Return input
        Dim current As DependencyObject = input
        While current IsNot Nothing
            Dim cell = TryCast(current, DataGridCell)
            If cell IsNot Nothing Then
                If cell.Column IsNot Nothing AndAlso (GetIsNumeric(cell.Column) OrElse GetIsNumericList(cell.Column)) Then Return cell.Column
                Return Nothing
            End If
            current = Calculate_Enter_Ex_Get_Parent(current)
        End While
        Return Nothing
    End Function

    ''' <summary>Lấy cha visual hoặc logical, tránh gọi VisualTreeHelper cho đối tượng không phải Visual.</summary>
    Private Shared Function Calculate_Enter_Ex_Get_Parent(target As DependencyObject) As DependencyObject
        If TypeOf target Is Visual OrElse TypeOf target Is System.Windows.Media.Media3D.Visual3D Then Return VisualTreeHelper.GetParent(target)
        Return LogicalTreeHelper.GetParent(target)
    End Function

    ''' <summary>Nhận nhãn chữ hoặc chuỗi nhãn cao độ không chứa phép toán; số đơn vẫn giữ định dạng gốc, biểu thức số được tính bình thường.</summary>
    Private Shared Function Calculate_Enter_Ex_Is_Label(text As String) As Boolean
        If String.IsNullOrWhiteSpace(text) Then Return True
        If Regex.IsMatch(text, "[^0-9+\-*/().,\s]") Then Return True
        Dim number As Decimal
        If Decimal.TryParse(text.Trim().Replace(",", "."), NumberStyles.AllowLeadingSign Or NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, number) Then Return False
        Dim expression = text.Trim().TrimStart("+"c, "-"c)
        Return expression.IndexOfAny("+-*/()".ToCharArray()) < 0
    End Function
End Class
