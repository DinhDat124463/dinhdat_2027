Imports System.IO
Imports kcs_common
Imports kcs_common.KCS_CTK_FileService
Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Xuất dữ liệu CTK mới của chính lượt render RBS, dùng JSON từng dòng tương thích KCS_CTK_FileService; không dùng hoặc đổi danh sách CTK toàn cục.</summary>
Public NotInheritable Class clsRBS_CTKExport
    ''' <summary>Tệp trao đổi CTK theo điểm đọc Import_CTK hiện có; đây là đầu ra dữ liệu, không phải tệp cấu hình hay phiên ứng dụng.</summary>
    Public Shared Function Get_Exchange_File() As String
        Return Path.Combine(kcs_common.clsSYS_VAR.SYS_Path_COM, "CTK Export.txt")
    End Function

    ''' <summary>Ghi header cấu kiện và các dòng cSTR_CTK_Info mới từ ScheduleRows; SL dòng thép là SL/CK. Ghi tệp tạm rồi thay đích sau khi lưu đủ, giữ nguyên nguồn và tệp cũ khi lỗi.</summary>
    Public Shared Function Try_Save(rendered As cSTR_RBS_RenderResult, name As String, quantity As Integer, filename As String, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        If rendered Is Nothing OrElse rendered.ScheduleRows Is Nothing Then
            msg_error.Add("Thiếu kết quả RBS để xuất dữ liệu CTK.")
            Return False
        End If
        Dim settings As New cSTR_Config_Settings()
        settings.Set_Default()
        Dim rows As List(Of cSTR_CTK_Info) = Nothing
        Dim source As New cSTR_RCB_RenderResult With {.RBSSchedule = rendered.ScheduleRows}
        If Not clsRCB_RebarSchedule.Try_Collect(source, settings, rows, msg_error) Then Return False
        Dim schedule As New cSTR_RCB_CTKSchedule With {.Name = name, .Quantity = quantity, .Rows = rows}
        Return Try_Save_Schedules(New cSTR_RCB_CTKSchedule() {schedule}, filename, msg_error)
    End Function

    ''' <summary>Ghi một tệp CTK cho toàn bộ cấu kiện, đánh ID liên tục và thay tệp đích sau khi mọi dòng được lưu.</summary>
    Public Shared Function Try_Save_Schedules(schedules As IReadOnlyList(Of cSTR_RCB_CTKSchedule), filename As String, msg_error As List(Of String)) As Boolean
        Dim savedRows As List(Of cSTR_CTK_Info) = Nothing
        Return Try_Save_Schedules(schedules, filename, msg_error, savedRows)
    End Function

    ''' <summary>Trả đúng bản sao các dòng đã ghi để CAD vẽ cùng dữ liệu, kể cả khi tệp trao đổi được thay bởi lượt xuất khác.</summary>
    Public Shared Function Try_Save_Schedules(schedules As IReadOnlyList(Of cSTR_RCB_CTKSchedule), filename As String, msg_error As List(Of String),
                                             ByRef savedRows As List(Of cSTR_CTK_Info)) As Boolean
        msg_error.Clear()
        savedRows = Nothing
        Dim temporaryFile As String = Nothing
        Try
            If schedules Is Nothing OrElse schedules.Count = 0 OrElse String.IsNullOrWhiteSpace(filename) Then
                Throw New InvalidDataException("Thiếu cấu kiện hoặc đường dẫn tệp CTK.")
            End If
            Dim fullPath = Path.GetFullPath(filename)
            Dim folder = Path.GetDirectoryName(fullPath)
            Directory.CreateDirectory(folder)
            temporaryFile = Path.Combine(folder, Path.GetFileName(fullPath) & "." & Guid.NewGuid().ToString("N") & ".tmp")
            Dim fileData As New Helper_File.KCS_File_Object(temporaryFile)
            Dim rows As New List(Of cSTR_CTK_Info)()
            Dim nextId As Integer = 1
            For Each schedule In schedules
                If schedule Is Nothing OrElse String.IsNullOrWhiteSpace(schedule.Name) OrElse schedule.Quantity <= 0 OrElse schedule.Rows Is Nothing OrElse schedule.Rows.Count = 0 Then
                    Throw New InvalidDataException("Thiếu tên, số lượng cấu kiện hoặc dòng thép CTK.")
                End If
                Dim header As New cSTR_CTK_Info With {
                    .id = nextId, .DataType = ENUM_ThongKe_DataType.Ten_Cau_Kien, .label = schedule.Name, .SL = schedule.Quantity}
                fileData.Add_Row_withJsonConvert(header)
                rows.Add(header)
                nextId += 1
                For Each sourceRow In schedule.Rows
                    Dim row = clsFunc_JSON.JSON_Make_Copy(sourceRow)
                    row.id = nextId
                    fileData.Add_Row_withJsonConvert(row)
                    rows.Add(row)
                    nextId += 1
                Next
            Next
            If Not fileData.Save() Then Throw New IOException("Không ghi được tệp dữ liệu CTK tạm.")
            If File.Exists(fullPath) Then
                File.Replace(temporaryFile, fullPath, Nothing)
            Else
                File.Move(temporaryFile, fullPath)
            End If
            savedRows = rows
            Return True
        Catch ex As Exception
            msg_error.Add("Không xuất được dữ liệu CTK: " & ex.Message)
            Return False
        Finally
            If Not String.IsNullOrWhiteSpace(temporaryFile) AndAlso File.Exists(temporaryFile) Then
                Try
                    File.Delete(temporaryFile)
                Catch ex As Exception
                    msg_error.Add("Không dọn được tệp CTK tạm: " & ex.Message)
                End Try
            End If
        End Try
    End Function
End Class
