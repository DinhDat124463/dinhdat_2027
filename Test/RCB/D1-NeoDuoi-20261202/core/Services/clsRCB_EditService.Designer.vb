Imports System.Collections.Generic
Imports System.Threading
Imports System.Windows
Imports kcs_rcb_core.clsSYS_VAR

Partial Public Class clsRCB_EditService
    ''' <summary>
    ''' Mở Designer độc lập trên bản sao một dầm đầy đủ, không cần dự án/tầng RCB hoặc CAD host.
    ''' Chỉ trả dầm khi người dùng Hoàn thành; hủy trả False và không có lỗi, lỗi trả False kèm msg_error.
    ''' Cấu hình bỏ trống dùng mặc định mới; không lấy cấu hình của phiên RCB đang mở và không sửa input/settings.
    ''' </summary>
    ''' <param name="input">Tên, số lượng và model hình học/cốt thép của một dầm; các kích thước model theo đơn vị hiện có của Core.</param>
    ''' <param name="result">Dầm đã xác nhận gồm id, Name, Quantity và Model; Nothing khi hủy hoặc lỗi. Caller tự lưu vào dự án của mình.</param>
    ''' <param name="msg_error">Danh sách lỗi được khởi tạo nếu cần và xóa trước mỗi lượt gọi; service không tự hiển thị thông báo.</param>
    ''' <param name="owner">Cửa sổ sở hữu tùy chọn, phải thuộc luồng UI đang gọi.</param>
    ''' <param name="settings">Cấu hình editor tùy chọn; Designer làm việc trên bản sao.</param>
    ''' <returns>True khi nhận được dầm đã xác nhận; False khi hủy hoặc lỗi.</returns>
    ''' <remarks>Gọi trên luồng UI STA. Không mở nhiều phiên Designer đồng thời vì renderer còn có trạng thái dùng chung.</remarks>
    Public Shared Function Try_Edit_Beam(input As cSTR_Beam, ByRef result As cSTR_Beam, ByRef msg_error As List(Of String),
                                         Optional owner As Window = Nothing, Optional settings As cSTR_Config_Settings = Nothing) As Boolean
        result = Nothing
        If msg_error Is Nothing Then
            msg_error = New List(Of String)()
        End If
        msg_error.Clear()

        Dim designer As vRCB_BeamDesigner = Nothing
        Dim acceptedBeam As cSTR_Beam = Nothing
        Try
            If input Is Nothing OrElse input.Model Is Nothing Then
                msg_error.Add("Chưa có dữ liệu hình học và cốt thép của dầm để mở Thiết kế dầm.")
                Return False
            End If
            If input.RBSInput IsNot Nothing Then
                msg_error.Add("Thiết kế dầm nhận dầm đầy đủ, không nhận dữ liệu chỉ vẽ mặt cắt.")
                Return False
            End If
            If Thread.CurrentThread.GetApartmentState() <> ApartmentState.STA Then
                msg_error.Add("Cần mở Thiết kế dầm trên luồng giao diện STA của ứng dụng gọi.")
                Return False
            End If
            If owner IsNot Nothing AndAlso Not owner.Dispatcher.CheckAccess() Then
                msg_error.Add("Cửa sổ gọi và Thiết kế dầm phải thuộc cùng luồng giao diện.")
                Return False
            End If
            If Application.Current IsNot Nothing AndAlso Not Application.Current.Dispatcher.CheckAccess() Then
                msg_error.Add("Cần mở Thiết kế dầm trên luồng giao diện chính của ứng dụng gọi.")
                Return False
            End If

            Dim candidate As cSTR_RCB_INFO = clsRCB_Project.Clone_Model(input.Model)
            Dim validation As cSTR_RCB_Validation_Result = clsFunc_RCB.Validate_Input(candidate)
            If validation.Errors.Count > 0 Then
                msg_error.AddRange(validation.Errors)
                Return False
            End If

            Dim editorSettings As cSTR_Config_Settings = settings
            If editorSettings Is Nothing Then
                editorSettings = New cSTR_Config_Settings()
                editorSettings.Set_Default()
            End If

            Dim seed As New cSTR_Beam With {.id = input.id, .Name = input.Name, .Quantity = input.Quantity, .Model = candidate}
            designer = New vRCB_BeamDesigner(seed, Nothing, editorSettings)
            If owner IsNot Nothing Then
                designer.Owner = owner
            End If
            If designer.ShowDialog() = True Then
                acceptedBeam = designer.ResultBeam
                If acceptedBeam Is Nothing Then
                    msg_error.Add("Thiết kế dầm đã đóng nhưng chưa trả dữ liệu dầm được xác nhận.")
                End If
            End If
        Catch ex As Exception
            acceptedBeam = Nothing
            msg_error.Add("Không mở hoặc nhận được kết quả Thiết kế dầm: " & ex.Message)
        Finally
            If designer IsNot Nothing Then
                Try
                    designer.Close()
                Catch ex As Exception
                    acceptedBeam = Nothing
                    msg_error.Add("Không kết thúc được phiên Thiết kế dầm: " & ex.Message)
                End Try
            End If
        End Try

        If msg_error.Count > 0 OrElse acceptedBeam Is Nothing Then
            Return False
        End If
        result = acceptedBeam
        Return True
    End Function
End Class
