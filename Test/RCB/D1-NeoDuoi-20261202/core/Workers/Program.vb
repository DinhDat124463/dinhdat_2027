''' <summary>Executable nhỏ chỉ để giữ renderer trong tiến trình STA độc lập; toàn bộ thuật toán chia nằm trong core.</summary>
Friend Module Program
    ''' <summary>Nhận PID cha rồi chạy kênh chia kín; không mở ứng dụng RCB hoặc KSD.</summary>
    <System.STAThread>
    Public Function Main(args As String()) As Integer
        Dim parentId As Integer = 0
        If args.Length <> 1 OrElse Not Integer.TryParse(args(0), parentId) OrElse parentId <= 0 Then Return 2
        Try
            Return kcs_rcb_core.clsRCB_SplitWorkers.Run_Worker(parentId)
        Catch ex As System.IO.IOException
            'Kênh bị đóng khi tiến trình cha kết thúc; không mở hộp thoại lỗi của CLR.
            Return 0
        Catch ex As System.Exception
            System.Console.Error.WriteLine(ex.Message)
            Return 1
        End Try
    End Function
End Module
