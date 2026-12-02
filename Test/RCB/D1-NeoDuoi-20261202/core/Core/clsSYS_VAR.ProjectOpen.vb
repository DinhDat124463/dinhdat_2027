Partial Public Class clsSYS_VAR
    ''' <summary>Kết quả chuẩn bị một dầm khi mở dự án; chỉ chứa dữ liệu native, không chứa control hoặc đối tượng viewport.</summary>
    Public Class cSTR_RCB_OpenBeamResult
        ''' <summary>Mô hình đã qua bước chuẩn hóa hiện có khi phải dựng lại; Nothing đối với cấu kiện RBS.</summary>
        Public Property Model As cSTR_RCB_INFO
        ''' <summary>Hình cục bộ đã bố trí và kiểm tra, dùng ghép cache tầng trên luồng giao diện.</summary>
        Public Property Entry As cSTR_RCB_PreviewCacheEntry
        ''' <summary>Khung xem riêng đã ghép tiêu đề tầng, khai triển primitive và đo bounds tại worker.</summary>
        Public Property SinglePreview As cSTR_RCB_PreviewCacheEntry
        ''' <summary>True khi dùng snapshot hợp lệ mà không phải dựng và kiểm tra lại hình học.</summary>
        Public Property Restored As Boolean
    End Class
End Class
