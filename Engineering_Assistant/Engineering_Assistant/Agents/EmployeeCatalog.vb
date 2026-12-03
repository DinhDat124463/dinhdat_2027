Option Strict On

Imports System.Threading
Imports System.Windows.Media

' Public so the WPF avatar templates can bind to an employee's name, icon and colours.
Public NotInheritable Class EmployeeDefinition
    Public ReadOnly Property Id As String
    Public ReadOnly Property Name As String
    Public ReadOnly Property Mission As String
    Public ReadOnly Property Tools As String()
    Public ReadOnly Property Enabled As Boolean
    ''' <summary>Segoe Fluent Icons / MDL2 character shown in the employee's avatar.</summary>
    Public ReadOnly Property Glyph As String
    ''' <summary>Colour of the avatar tile and of the employee's name.</summary>
    Public ReadOnly Property AccentBrush As SolidColorBrush
    ''' <summary>Pale tint of the accent, the tile of employees that are not available yet.</summary>
    Public ReadOnly Property SoftBrush As SolidColorBrush

    Public ReadOnly Property StatusText As String
        Get
            Return If(Enabled, "Hoạt động", "Sắp có")
        End Get
    End Property

    Friend Sub New(id As String, name As String, mission As String, enabled As Boolean,
                   glyph As Integer, accent As String, ParamArray tools As String())
        Me.Id = id
        Me.Name = name
        Me.Mission = mission
        Me.Enabled = enabled
        Me.Tools = tools
        Me.Glyph = ChrW(glyph)
        Dim color = DirectCast(ColorConverter.ConvertFromString(accent), Color)
        AccentBrush = New SolidColorBrush(color)
        AccentBrush.Freeze()
        SoftBrush = New SolidColorBrush(Color.FromArgb(&H26, color.R, color.G, color.B))
        SoftBrush.Freeze()
    End Sub
End Class

Friend NotInheritable Class EmployeeCatalog
    Friend Const CoordinatorId As String = "coordinator"
    Friend Const DocumentAnalystId As String = "document_analyst"
    Friend Const StandardsId As String = "standards"
    Friend Const DrawingsId As String = "drawings"
    Friend Const CoordinatorName As String = "Nhân viên Điều phối"
    Friend Const DocumentAnalystName As String = "Nhân viên Phân tích hồ sơ"

    ' Colours stay within the app's green family; the icon tells employees apart.
    Friend Shared ReadOnly Employees As IReadOnlyList(Of EmployeeDefinition) =
        New List(Of EmployeeDefinition) From {
            New EmployeeDefinition(CoordinatorId, CoordinatorName, "Hiểu yêu cầu, giao việc, hỏi thêm và tổng hợp kết quả.", True,
                                   &HE716, "#2E7D32", "dispatch", "compose"),
            New EmployeeDefinition(DocumentAnalystId, DocumentAnalystName, "Đọc PDF đính kèm trong chat hoặc hồ sơ dự án, trả dữ kiện kèm trích dẫn, trang, thông tin còn thiếu.", True,
                                   &HE8A5, "#00796B", "read_project_pdf", "analyze_evidence"),
            New EmployeeDefinition(StandardsId, "Nhân viên Tra cứu tiêu chuẩn", "Tra đúng phiên bản tiêu chuẩn, trích điều khoản, trang và điều kiện áp dụng.", True,
                                   &HE82D, "#558B2F", "read_standard", "analyze_evidence"),
            New EmployeeDefinition("design", "Nhân viên Tính toán thiết kế", "Tính toán và thiết kế cấu kiện.", False, &HE8EF, "#00838F"),
            New EmployeeDefinition(DrawingsId, "Nhân viên Rà soát bản vẽ", "Đọc DWG, rà soát PDF và ảnh, chỉ rõ đối tượng hoặc vị trí cần kiểm tra.", True,
                                   &HE81E, "#43A047", "review_drawing"),
            New EmployeeDefinition("software", "Nhân viên Thao tác phần mềm", "Thực hiện lệnh trong phần mềm kỹ thuật.", False, &HE756, "#1B5E20"),
            New EmployeeDefinition("review", "Nhân viên Kiểm tra kỹ thuật", "Kiểm tra và đối chiếu kết quả kỹ thuật.", False, &HE930, "#00695C"),
            New EmployeeDefinition("reports", "Nhân viên Lập thuyết minh", "Lập thuyết minh và báo cáo.", False, &HE70F, "#689F38")
        }.AsReadOnly()

    ''' <summary>
    ''' Finds an employee by id or display name. Other names, such as the test agent's, fall back to
    ''' the coordinator, who answers every chat.
    ''' </summary>
    Friend Shared Function Find(key As String) As EmployeeDefinition
        If Not String.IsNullOrWhiteSpace(key) Then
            For Each employee In Employees
                If String.Equals(employee.Id, key, StringComparison.OrdinalIgnoreCase) OrElse
                   key.StartsWith(employee.Name, StringComparison.OrdinalIgnoreCase) Then Return employee
            Next
        End If
        Return Employees(0)
    End Function
End Class

Friend Interface ISpecialistEmployee
    Function Execute_Work_Async(order As EmployeeWorkOrder, request As CoordinatorRequest,
                                token As CancellationToken) As Task(Of EmployeeWorkResult)
End Interface
