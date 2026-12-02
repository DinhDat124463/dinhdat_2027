Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Quản lý mẫu nhập nhanh, tạo dầm và nhận diện quy tắc ghi chú; các thao tác làm việc trên dữ liệu độc lập.</summary>
Partial Public Class clsRCB_QuickBeamEntry
    ''' <summary>Luôn giữ đầy đủ ghi chú cho dầm một nhịp thuộc chín mẫu nhập nhanh, kể cả model đã lưu; dầm thông thường hoặc đã mở rộng nhiều nhịp dùng lựa chọn hiển thị chung.</summary>
    Friend Shared Function Requires_Full_Rebar_Notes(model As cSTR_RCB_INFO) As Boolean
        If model Is Nothing OrElse model.List_Beam Is Nothing OrElse model.List_Beam.Count <> 1 Then
            Return False
        End If
        Return model.QuickType4Levels IsNot Nothing OrElse model.QuickSlopeLevels IsNot Nothing OrElse model.QuickRoofLevels IsNot Nothing
    End Function
End Class
