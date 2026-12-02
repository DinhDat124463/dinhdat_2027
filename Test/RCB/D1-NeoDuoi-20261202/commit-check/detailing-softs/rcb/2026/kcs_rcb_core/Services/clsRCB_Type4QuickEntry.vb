Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Giữ API nhập nhanh Type4 hiện có và chuyển thông số sang lõi nhập nhanh dùng chung.</summary>
Public Class clsRCB_Type4QuickEntry
    ''' <summary>Dựng Type4 từ dữ liệu riêng trên cùng luồng kiểm tra, đai, neo và preview của dầm nhập nhanh.</summary>
    Public Shared Function Try_Create(input As cSTR_RCB_Type4QuickInput, ByRef result As cSTR_Beam, ByRef drawing As KCS_DrawingObjectData, msg_error As List(Of String)) As Boolean
        Return clsRCB_QuickBeamEntry.Try_Create(input, result, drawing, msg_error, input)
    End Function
End Class