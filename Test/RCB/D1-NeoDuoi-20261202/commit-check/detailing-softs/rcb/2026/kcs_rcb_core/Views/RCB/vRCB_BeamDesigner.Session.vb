Imports kcs_common_wpf
Imports kcs_rcb_core.clsSYS_VAR

Partial Public Class vRCB_BeamDesigner
    Private _cadSessionFile As String
    Private _previousNoteSettingsFile As String

    Public ReadOnly Property Editor_Settings As cSTR_Config_Settings
        Get
            Return CloneSettings(_workingSettings)
        End Get
    End Property

    ''' <summary>Chỉ caller ODA truyền trạng thái lần trước. Main/new/edit của app tiếp tục dùng seed của dự án hoặc mẫu mặc định.</summary>
    Public Sub Restore_Cad_Metadata(state As cSTR_RCB_DesignerState)
        If state Is Nothing OrElse String.IsNullOrWhiteSpace(_cadSessionFile) Then Return
        txtBeamName.Text = state.NameText
        txtBeamQuantity.Text = state.QuantityText
    End Sub

    Private Sub Save_Cad_Session(sender As Object, e As ComponentModel.CancelEventArgs) Handles Me.Closing
        If e.Cancel OrElse String.IsNullOrWhiteSpace(_cadSessionFile) OrElse _editingBeam Is Nothing Then Return
        Try
            If Not _isAccepted Then TryConfirmBeam(False)
            Dim beam = _resultBeam
            If beam Is Nothing Then beam = CloneBeam(_editingBeam)
            Dim state As New cSTR_RCB_DesignerState With {.Beam = beam, .NameText = txtBeamName.Text, .QuantityText = txtBeamQuantity.Text}
            Dim errors As New List(Of String)()
            If Not clsRCB_EditorSession.Try_Save_Designer(_cadSessionFile, state, CloneSettings(_workingSettings), errors) Then
                Show_Toast(String.Join(Environment.NewLine, errors), ToastService.ENUM_ToastType.Error)
            End If
        Catch ex As Exception
            Show_Toast("Không lưu được dữ liệu thiết kế dầm của lần làm việc này: " & ex.Message, ToastService.ENUM_ToastType.Error)
        End Try
    End Sub
End Class
