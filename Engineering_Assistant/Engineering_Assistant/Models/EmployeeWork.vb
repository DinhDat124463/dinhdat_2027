Option Strict On

Imports Newtonsoft.Json

Public NotInheritable Class EmployeeWorkOrder
    Public Property Id As Guid = Guid.NewGuid()
    Public Property MessageId As Guid
    Public Property ChatId As Guid
    Public Property ProjectId As Guid?
    Public Property ProjectName As String
    Public Property RequesterId As String
    Public Property AssigneeId As String
    Public Property Task As String
    Public Property ExpectedOutput As String
    Public Property Documents As New List(Of ProjectDocument)
    Public Property DrawingPages As New Dictionary(Of Guid, List(Of Integer))
    Public Property Keywords As New List(Of String)
End Class

Public NotInheritable Class EmployeeEvidence
    Public Property DocumentId As Guid
    Public Property DocumentName As String
    Public Property Page As Integer
    Public Property Clause As String = String.Empty
    Public Property DrawingLocation As String = String.Empty
    Public Property Quote As String

    <JsonIgnore>
    Public ReadOnly Property DisplayText As String
        Get
            If Not String.IsNullOrEmpty(DrawingLocation) Then
                Dim sheet = DocumentName
                If Page > 0 Then sheet &= " · Trang " & Page.ToString()
                Return sheet & " · " & DrawingLocation & " — " & Quote
            End If
            Dim location = DocumentName & If(String.IsNullOrEmpty(Clause), "", " · Điều " & Clause) & " · Trang " & Page.ToString()
            Return location & " — «" & Quote & "»"
        End Get
    End Property
End Class

Public NotInheritable Class EmployeeWorkResult
    Public Property WorkOrderId As Guid
    Public Property EmployeeId As String
    Public Property Status As String
    Public Property Summary As String
    Public Property Sources As New List(Of EmployeeEvidence)
    Public Property MissingInformation As New List(Of String)
    Public Property Errors As New List(Of String)
End Class

Public NotInheritable Class EmployeeProgress
    Public Property Id As Guid = Guid.NewGuid()
    Public Property TimeUtc As DateTimeOffset = DateTimeOffset.UtcNow
    Public Property EmployeeId As String
    Public Property Message As String
    Public Property State As String = "running"
    Public Property WorkOrder As EmployeeWorkOrder
    Public Property Result As EmployeeWorkResult

    <JsonIgnore>
    Public ReadOnly Property Details As String
        Get
            Dim lines As New List(Of String) From {TimeUtc.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss")}
            If WorkOrder IsNot Nothing Then
                lines.Add("Phiếu giao việc " & WorkOrder.Id.ToString())
                If WorkOrder.ProjectId.HasValue Then
                    lines.Add("Dự án " & WorkOrder.ProjectName)
                Else
                    lines.Add("Chat cá nhân")
                End If
                lines.Add("Yêu cầu")
                lines.Add(WorkOrder.Task)
                lines.Add("Kết quả cần trả")
                lines.Add(WorkOrder.ExpectedOutput)
                lines.Add("Tài liệu")
                lines.AddRange(WorkOrder.Documents.Select(Function(doc) doc.Name))
            End If
            If Result IsNot Nothing Then
                lines.Add(Result.Summary)
                lines.AddRange(Result.Sources.Select(Function(source) source.DisplayText))
                If Result.MissingInformation.Count > 0 Then
                    lines.Add("Thông tin cần bổ sung")
                    lines.AddRange(Result.MissingInformation)
                End If
                lines.AddRange(Result.Errors)
            End If
            Return String.Join(Environment.NewLine, lines)
        End Get
    End Property
End Class
