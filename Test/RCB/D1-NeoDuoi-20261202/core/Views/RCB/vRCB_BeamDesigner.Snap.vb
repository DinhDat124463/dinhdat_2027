Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Partial Public Class vRCB_BeamDesigner
    ''' <summary>Xóa dấu bắt sau khi dựng lại drawing và chỉ bật bắt điểm nối biên bê tông khi chọn mốc điểm nhấn.</summary>
    Private Sub Refresh_Snap_State()
        Clear_Snap_Preview()
        mainDrawingVisual.SnapMode_On = False
    End Sub


    ''' <summary>Xóa dấu bắt và điểm tạm của DrawingVisual, không sửa lựa chọn hiện tại hoặc dữ liệu dầm.</summary>
    Private Sub Clear_Snap_Preview()
        If mainDrawingVisual IsNot Nothing Then
            mainDrawingVisual.Snap_Object = Nothing
            mainDrawingVisual.SYS_SnapObjectData.Clear()
            mainDrawingVisual.SYS_SnapVisual.Clear()
        End If
    End Sub

    ''' <summary>Xóa dấu bắt trên màn hình khi vùng vẽ đổi kích thước; giữ trạng thái chờ chọn mốc.</summary>
    Private Sub mainDrawingVisual_SizeChanged(sender As Object, e As SizeChangedEventArgs)
        Clear_Snap_Preview()
    End Sub

End Class
