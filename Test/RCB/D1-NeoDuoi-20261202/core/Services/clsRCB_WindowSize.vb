Imports System.IO
Imports System.Windows
Imports Newtonsoft.Json
Imports kcs_common

''' <summary>Lưu và khôi phục kích thước riêng của các cửa sổ RCB, độc lập với dữ liệu dự án.</summary>
Public Class clsRCB_WindowSize

    ''' <summary>Đăng ký vòng đời lưu kích thước cho một View sau InitializeComponent.</summary>
    Public Shared Sub Attach(window As Window)
        AddHandler window.SourceInitialized, AddressOf Attach_Ex_Restore
        AddHandler window.ContentRendered, AddressOf Attach_Ex_Finish_Auto_Size
        AddHandler window.Closing, AddressOf Attach_Ex_Save
    End Sub

    ''' <summary>Lấy tệp kích thước qua cấu hình chung, giữ khóa RCB_2026 để đọc lại trạng thái trước khi đổi tên ứng dụng.</summary>
    Private Shared Function Attach_Ex_Get_File(window As Window) As String
        Dim windowTypeName As String = window.GetType().FullName
        If window.GetType().Namespace = "kcs_rcb_app" Then
            windowTypeName = "RCB_2026." & window.GetType().Name
        End If
        ' Giữ khóa kích thước cũ khi Main được đổi tên để không mất trạng thái đã lưu.
        If windowTypeName = "RCB_2026.MainWindow" Then
            windowTypeName = "RCB_2026.vMain_RCB"
        End If
        Dim isRBSView As Boolean = TypeOf window Is vMain_RBS OrElse TypeOf window Is vRBS_NoteSettings
        Dim isDesignerView As Boolean = TypeOf window Is vRCB_AnchorSettings OrElse TypeOf window Is vRCB_RoofColumnAnchorSettings OrElse TypeOf window Is vSelected_Type OrElse TypeOf window Is vRCB_BeamDesigner
        Dim isQuickEntryView As Boolean = TypeOf window Is vRCB_SimpleBeamType OrElse TypeOf window Is vRCB_SlopedQuickEntry OrElse TypeOf window Is vRCB_Type4QuickEntry
        If isRBSView OrElse isDesignerView OrElse isQuickEntryView Then
            windowTypeName = "RCB_2026." & window.GetType().Name
        End If
        Return clsRCB_ConfigPath.Get_File(Path.Combine("WindowSizes", windowTypeName & ".json"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KCS", "Helix3D", "RCB", "WindowSizes", windowTypeName & ".json"))
    End Function

    ''' <summary>Khôi phục trước khi hiển thị cửa sổ; ghi chẩn đoán nếu tệp tùy chọn không hợp lệ.</summary>
    Private Shared Sub Attach_Ex_Restore(sender As Object, e As EventArgs)
        Dim window As Window = DirectCast(sender, Window)
        Dim msg_error As New List(Of String)()
        Load_Size(window, Attach_Ex_Get_File(window), msg_error)
        If msg_error.Count > 0 Then System.Diagnostics.Trace.WriteLine(String.Join(Environment.NewLine, msg_error))
    End Sub

    ''' <summary>Chốt kích thước nội dung lần đầu để nội dung thay đổi không ghi đè kích thước người dùng kéo.</summary>
    Private Shared Sub Attach_Ex_Finish_Auto_Size(sender As Object, e As EventArgs)
        Dim window As Window = DirectCast(sender, Window)
        RemoveHandler window.ContentRendered, AddressOf Attach_Ex_Finish_Auto_Size
        If window.SizeToContent = SizeToContent.Manual Then Return
        Dim width As Double = window.ActualWidth
        Dim height As Double = window.ActualHeight
        window.SizeToContent = SizeToContent.Manual
        window.Width = width
        window.Height = height
    End Sub

    ''' <summary>Lưu kích thước thường khi đóng, kể cả khi cửa sổ đang phóng to hoặc thu nhỏ.</summary>
    Private Shared Sub Attach_Ex_Save(sender As Object, e As System.ComponentModel.CancelEventArgs)
        Dim window As Window = DirectCast(sender, Window)
        Dim msg_error As New List(Of String)()
        Save_Size(window, Attach_Ex_Get_File(window), msg_error)
        If msg_error.Count > 0 Then System.Diagnostics.Trace.WriteLine(String.Join(Environment.NewLine, msg_error))
    End Sub

    ''' <summary>Nạp Width/Height thường theo đơn vị WPF DIP; Main luôn mở maximized, View khác dùng kích thước lưu. Tệp thiếu/hỏng giữ mặc định.</summary>
    Public Shared Function Load_Size(window As Window, filename As String, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        If Not File.Exists(filename) Then Return True
        Try
            Dim json As String = Helper_File.Load_File_Ex_to_String(filename)
            Dim sizes As Dictionary(Of String, Double) = JsonConvert.DeserializeObject(Of Dictionary(Of String, Double))(json)
            If sizes Is Nothing OrElse Not sizes.ContainsKey("Width") OrElse Not sizes.ContainsKey("Height") Then
                Throw New InvalidDataException("Thiếu kích thước cửa sổ.")
            End If
            Dim width As Double = sizes("Width")
            Dim height As Double = sizes("Height")
            If Not Load_Size_Ex_Is_Valid(width) OrElse Not Load_Size_Ex_Is_Valid(height) Then
                Throw New InvalidDataException("Kích thước cửa sổ không hợp lệ.")
            End If
            width = Math.Max(window.MinWidth, Math.Min(width, Math.Min(window.MaxWidth, SystemParameters.WorkArea.Width)))
            height = Math.Max(window.MinHeight, Math.Min(height, Math.Min(window.MaxHeight, SystemParameters.WorkArea.Height)))
            window.WindowState = WindowState.Normal
            window.SizeToContent = SizeToContent.Manual
            window.Width = width
            window.Height = height
            Dim windowTypeName As String = window.GetType().FullName
            If windowTypeName = "kcs_rcb_app.MainWindow" OrElse windowTypeName = "RCB_2026.MainWindow" Then
                window.WindowState = WindowState.Maximized
            End If
            Return True
        Catch ex As Exception
            msg_error.Add("Không khôi phục được kích thước " & window.GetType().Name & ": " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Kiểm tra kích thước hữu hạn và dương trước khi dùng hoặc ghi cấu hình.</summary>
    Private Shared Function Load_Size_Ex_Is_Valid(value As Double) As Boolean
        Return value > 0 AndAlso Not Double.IsNaN(value) AndAlso Not Double.IsInfinity(value)
    End Function

    ''' <summary>Lưu kích thước thường bằng tệp tạm, không dùng kích thước maximize/minimize và không sửa model.</summary>
    Public Shared Function Save_Size(window As Window, filename As String, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        Dim temporaryFile As String = filename & ".tmp"
        Try
            Dim bounds As Rect = window.RestoreBounds
            If bounds.IsEmpty OrElse Not Load_Size_Ex_Is_Valid(bounds.Width) OrElse Not Load_Size_Ex_Is_Valid(bounds.Height) Then Return True
            Dim sizes As New Dictionary(Of String, Double) From {{"Width", bounds.Width}, {"Height", bounds.Height}}
            Dim json As String = JsonConvert.SerializeObject(sizes)
            If Not Helper_File.Save_File_Ex(temporaryFile, json) Then Throw New IOException("Không ghi được tệp kích thước.")
            If File.Exists(filename) Then
                File.Replace(temporaryFile, filename, Nothing)
            Else
                File.Move(temporaryFile, filename)
            End If
            Return True
        Catch ex As Exception
            msg_error.Add("Không lưu được kích thước " & window.GetType().Name & ": " & ex.Message)
            Return False
        End Try
    End Function
End Class
