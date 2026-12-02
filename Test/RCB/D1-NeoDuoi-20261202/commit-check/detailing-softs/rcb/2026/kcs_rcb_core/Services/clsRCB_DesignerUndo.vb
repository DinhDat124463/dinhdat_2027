Imports kcs_rcb_core.clsSYS_VAR
Imports Newtonsoft.Json.Linq

''' <summary>Lịch sử Undo/Redo của bản nháp trong một phiên Designer; sao chép model qua dịch vụ dự án, không ghi tệp hoặc thay đổi dầm nguồn.</summary>
Public Class clsRCB_DesignerUndo
    ''' <summary>Giữ tối đa 100 bước hoàn tác cùng trạng thái hiện tại để giới hạn bộ nhớ của phiên thiết kế.</summary>
    Private Const MaximumUndoSteps As Integer = 100
    ''' <summary>Các trạng thái độc lập theo thứ tự thời gian cùng khóa dữ liệu, không chứa drawing hoặc tham chiếu editor.</summary>
    Private ReadOnly _states As New List(Of KeyValuePair(Of String, cSTR_RCB_DesignerState))()
    ''' <summary>Các trạng thái vừa hoàn tác, bước gần nhất ở đỉnh; chỉ xóa khi có thay đổi dữ liệu mới được ghi nhận.</summary>
    Private ReadOnly _redoStates As New Stack(Of KeyValuePair(Of String, cSTR_RCB_DesignerState))()

    ''' <summary>Ghi thay đổi thành công và xóa nhánh Redo; dữ liệu trùng hoặc chỉ đổi chiều dài/cache render giữ nguyên cả hai nhánh lịch sử.</summary>
    Public Function Try_Record_State(beam As cSTR_Beam, nameText As String, quantityText As String, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        Try
            Dim state = Try_Record_State_Ex_Clone(beam, nameText, quantityText)
            Dim key As String = Try_Record_State_Ex_Get_Key(state)
            If _states.Count > 0 AndAlso _states.Last().Key = key Then Return True
            _states.Add(New KeyValuePair(Of String, cSTR_RCB_DesignerState)(key, state))
            _redoStates.Clear()
            If _states.Count > MaximumUndoSteps + 1 Then _states.RemoveAt(0)
            Return True
        Catch ex As Exception
            msg_error.Add("Không ghi được lịch sử thiết kế dầm: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Lấy bản sao trạng thái trước mà chưa tiêu thụ lịch sử; chỉ xác nhận sau khi View phục hồi và render thành công.</summary>
    Public Function Try_Get_Previous(ByRef state As cSTR_RCB_DesignerState, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        state = Nothing
        If _states.Count < 2 Then Return False
        Try
            Dim source = _states(_states.Count - 2).Value
            state = Try_Record_State_Ex_Clone(source.Beam, source.NameText, source.QuantityText)
            Return True
        Catch ex As Exception
            msg_error.Add("Không đọc được dữ liệu hoàn tác: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Chuyển trạng thái mới nhất sang nhánh Redo sau khi phục hồi thành công; Ctrl+Z tiếp tục lùi một bước.</summary>
    Public Sub Accept_Undo()
        If _states.Count > 1 Then
            _redoStates.Push(_states.Last())
            _states.RemoveAt(_states.Count - 1)
        End If
    End Sub

    ''' <summary>Lấy bản sao bước vừa hoàn tác mà chưa tiêu thụ nhánh Redo; View phải dựng và phục hồi thành công trước khi xác nhận.</summary>
    Public Function Try_Get_Next(ByRef state As cSTR_RCB_DesignerState, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        state = Nothing
        If _redoStates.Count = 0 Then Return False
        Try
            Dim source = _redoStates.Peek().Value
            state = Try_Record_State_Ex_Clone(source.Beam, source.NameText, source.QuantityText)
            Return True
        Catch ex As Exception
            msg_error.Add("Không đọc được dữ liệu làm lại: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Trả bước Redo về lịch sử hiện tại sau khi View phục hồi thành công; không sinh bản chụp mới.</summary>
    Public Sub Accept_Redo()
        If _redoStates.Count > 0 Then _states.Add(_redoStates.Pop())
    End Sub

    ''' <summary>Sao chép đầy đủ hình học, profile, thép và hai chuỗi đang nhập; không chia sẻ model hoặc danh sách với View.</summary>
    Private Function Try_Record_State_Ex_Clone(beam As cSTR_Beam, nameText As String, quantityText As String) As cSTR_RCB_DesignerState
        If beam Is Nothing OrElse beam.Model Is Nothing Then Throw New InvalidOperationException("Chưa có bản nháp dầm.")
        Dim copy As New cSTR_Beam With {.id = beam.id, .Name = beam.Name, .Quantity = beam.Quantity, .Model = clsRCB_Project.Clone_Model(beam.Model)}
        Return New cSTR_RCB_DesignerState With {.Beam = copy, .NameText = nameText, .QuantityText = quantityText}
    End Function

    ''' <summary>So sánh dữ liệu nhập, bỏ các chiều dài kết quả và thống kê sinh lại từ model; giữ mọi cấu tạo và thuộc tính thiết kế.</summary>
    Private Function Try_Record_State_Ex_Get_Key(state As cSTR_RCB_DesignerState) As String
        Dim token = JObject.FromObject(state)
        Dim model = token("Beam")("Model")
        For Each bar In model("Design")
            CType(bar, JObject).Remove("Length_ORG")
            CType(bar, JObject).Remove("Length_CutRebar")
        Next
        CType(model, JObject).Remove("MiddleStirrups")
        CType(model, JObject).Remove("HangerBars")
        Return token.ToString(Newtonsoft.Json.Formatting.None)
    End Function
End Class
