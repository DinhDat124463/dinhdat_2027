Imports kcs_common.Helper_Func
Imports System.IO
Imports System.Text
Imports kcs_common.clsFunc_JSON

''' <summary>Dữ liệu thiết lập ghi chú mặt cắt có phiên bản, được caller truyền vào hoặc đọc từ tệp chỉ định.</summary>
Public Class cSTR_RBS_NoteSettingsFile
    ''' <summary>Phiên bản cấu trúc dữ liệu của tệp thiết lập ghi chú.</summary>
    Public Property Version As Integer = 1
    ''' <summary>Phiên bản bộ kích thước ghi chú dùng để tiếp nhận dữ liệu cũ.</summary>
    Public Property PresetSetVersion As Integer
    ''' <summary>Tên mẫu ghi chú đang được chọn trong dữ liệu thiết lập.</summary>
    Public Property SelectedProfileName As String = String.Empty
    ''' <summary>Danh sách các mẫu vị trí ghi chú theo kích thước tiết diện.</summary>
    Public Property Profiles As New List(Of cSTR_RBS_NoteProfileData)()
End Class

''' <summary>Một mẫu vị trí ghi chú áp dụng theo khoảng kích thước tiết diện.</summary>
Public Class cSTR_RBS_NoteProfileData
    ''' <summary>Tên ổn định của mẫu ghi chú.</summary>
    Public Property Name As String = String.Empty
    ''' <summary>Cận dưới bề rộng tiết diện áp dụng, đơn vị mm.</summary>
    Public Property BMin As Decimal
    ''' <summary>Cận trên bề rộng tiết diện áp dụng, đơn vị mm.</summary>
    Public Property BMax As Decimal
    ''' <summary>Cận dưới chiều cao tiết diện áp dụng, đơn vị mm.</summary>
    Public Property HMin As Decimal
    ''' <summary>Cận trên chiều cao tiết diện áp dụng, đơn vị mm.</summary>
    Public Property HMax As Decimal
    ''' <summary>Vị trí ghi chú riêng của từng nhóm thép theo mã nhóm.</summary>
    Public Property Placements As New Dictionary(Of Integer, cSTR_RBS_NotePlacement)()
End Class

''' <summary>Quản lý mẫu ghi chú RBS và đường dẫn cấu hình editor; renderer vẫn nhận thiết lập tường minh từ caller.</summary>
Public Class clsRBS_NoteSettingsStore
    Friend Shared Active_Editor_File As String

    ''' <summary>
    ''' Trả về đường dẫn tệp JSON lưu cấu hình vị trí ghi chú mặt cắt.
    ''' </summary>
    Public Shared Function GetFilePath() As String
        If Not String.IsNullOrWhiteSpace(Active_Editor_File) Then Return Active_Editor_File
        Return clsRCB_ConfigPath.Get_File(Path.Combine("SectionNotes", "note_settings.json"), Get_Config_Folder("RBS", "note_settings.json"))
    End Function


    ''' <summary>Kiểm tra cấu trúc và phiên bản mẫu ghi chú trước khi đọc hoặc dựng; danh sách rỗng truyền trực tiếp dùng bố cục mặc định hiện có.</summary>
    Public Shared Function Validate_Settings(settings As cSTR_RBS_NoteSettingsFile, ByRef msg_error As List(Of String)) As Boolean
        If msg_error Is Nothing Then msg_error = New List(Of String)()
        msg_error.Clear()
        If settings Is Nothing OrElse settings.Profiles Is Nothing Then
            msg_error.Add("Dữ liệu thiết lập ghi chú RBS không đúng định dạng.")
            Return False
        End If
        If settings.Version <> 1 Then
            msg_error.Add("Phiên bản tệp thiết lập ghi chú RBS chưa được hỗ trợ.")
        End If
        If settings.PresetSetVersion > clsRBS_NoteProfiles.Preset_Set_Version Then
            msg_error.Add("Phiên bản bộ kích thước ghi chú RBS chưa được hỗ trợ.")
        End If
        Return msg_error.Count = 0
    End Function

    ''' <summary>
    ''' Đọc và kiểm tra phiên bản tệp thiết lập, trả lỗi khi nội dung không hợp lệ.
    ''' </summary>
    Public Shared Function TryLoad(filePath As String, ByRef settings As cSTR_RBS_NoteSettingsFile, ByRef errorMessage As String) As Boolean
        settings = Nothing
        errorMessage = String.Empty
        Try
            If Not File.Exists(filePath) Then
                settings = clsRBS_NoteProfiles.Prepare_Settings(New cSTR_RBS_NoteSettingsFile())
                Return True
            End If

            Dim jsonText As String = File.ReadAllText(filePath, Encoding.UTF8)
            settings = JSON_Convert_StringToClass(Of cSTR_RBS_NoteSettingsFile)(jsonText)
            If settings Is Nothing OrElse settings.Profiles Is Nothing OrElse settings.Profiles.Count = 0 Then
                errorMessage = "Tệp thiết lập ghi chú RBS không đúng định dạng."
                Return False
            End If
            Dim msg_error As New List(Of String)()
            If Not Validate_Settings(settings, msg_error) Then
                errorMessage = String.Join(Environment.NewLine, msg_error)
                Return False
            End If
            settings = clsRBS_NoteProfiles.Prepare_Settings(settings)
            Return True
        Catch ex As Exception
            errorMessage = "Không đọc được thiết lập ghi chú RBS: " & ex.Message
            Return False
        End Try
    End Function

    ''' <summary>
    ''' Lưu cấu hình qua tệp tạm và thay thế tệp đích an toàn, đồng thời giữ bản sao lưu.
    ''' </summary>
    Public Shared Function TrySave(filePath As String, settings As cSTR_RBS_NoteSettingsFile, ByRef errorMessage As String) As Boolean
        errorMessage = String.Empty
        Dim temporaryFilePath As String = String.Empty
        Try
            Dim jsonText As String = JSON_Convert_Class_to_String(settings)
            Dim folderPath As String = Path.GetDirectoryName(filePath)
            Directory.CreateDirectory(folderPath)
            temporaryFilePath = filePath & "." & Guid.NewGuid().ToString("N") & ".tmp"
            File.WriteAllText(temporaryFilePath, jsonText, New UTF8Encoding(False))

            If File.Exists(filePath) Then
                File.Replace(temporaryFilePath, filePath, filePath & ".bak")
            Else
                File.Move(temporaryFilePath, filePath)
            End If
            Return True
        Catch ex As Exception
            errorMessage = "Không lưu được thiết lập ghi chú RBS: " & ex.Message
            Return False
        Finally
            If Not String.IsNullOrWhiteSpace(temporaryFilePath) AndAlso File.Exists(temporaryFilePath) Then
                Try
                    File.Delete(temporaryFilePath)
                Catch ex As Exception
                    errorMessage &= Environment.NewLine & "Không xóa được tệp lưu tạm: " & ex.Message
                End Try
            End If
        End Try
    End Function

    ''' <summary>
    ''' Tạm ngừng áp mẫu vị trí đã lưu: trả False, danh sách rỗng và tên rỗng để renderer dùng bố trí mặc định; giữ mã tra mẫu để mở lại sau.
    ''' </summary>
    Public Shared Function TryGetPlacementsForSection(settings As cSTR_RBS_NoteSettingsFile, sectionWidth As Decimal, sectionHeight As Decimal, ByRef placements As Dictionary(Of Integer, cSTR_RBS_NotePlacement), ByRef profileName As String) As Boolean
        placements = New Dictionary(Of Integer, cSTR_RBS_NotePlacement)()
        profileName = String.Empty
        ' Tạm rào mẫu vị trí đã lưu để chuẩn bị thuật toán chống chồng lấn RBS.
        Return False
#If False Then
        Dim profile As cSTR_RBS_NoteProfileData = TryGetPlacementsForSection_Ex_Find_Profile(settings, clsRBS_NoteProfiles.Preview_Width, sectionHeight, False)
        If profile Is Nothing OrElse profile.Placements Is Nothing Then
            Return False
        End If
        profileName = profile.Name
        placements = ClonePlacements(profile.Placements)
        Return placements.Count > 0
#End If
    End Function

    ''' <summary>
    ''' Tra đúng kích thước; chỉ cho phép khoảng B/H khi chuyển cấu hình cũ, giữ ưu tiên cận dưới lớn hơn.
    ''' </summary>
    Friend Shared Function TryGetPlacementsForSection_Ex_Find_Profile(settings As cSTR_RBS_NoteSettingsFile, sectionWidth As Decimal, sectionHeight As Decimal, allowLegacyRanges As Boolean) As cSTR_RBS_NoteProfileData
        If settings Is Nothing OrElse settings.Profiles Is Nothing Then
            Return Nothing
        End If
        Dim matchingProfile As cSTR_RBS_NoteProfileData = Nothing
        For Each profile As cSTR_RBS_NoteProfileData In settings.Profiles
            If profile Is Nothing Then
                Continue For
            End If
            Dim matchesWidth As Boolean = profile.BMin = sectionWidth AndAlso profile.BMax = sectionWidth
            Dim matchesHeight As Boolean = profile.HMin = sectionHeight AndAlso profile.HMax = sectionHeight
            If allowLegacyRanges Then
                matchesWidth = sectionWidth >= profile.BMin AndAlso sectionWidth <= profile.BMax
                matchesHeight = sectionHeight >= profile.HMin AndAlso sectionHeight <= profile.HMax
            End If
            If Not matchesWidth OrElse Not matchesHeight Then
                Continue For
            End If
            If matchingProfile Is Nothing Then
                matchingProfile = profile
            ElseIf profile.BMin > matchingProfile.BMin Then
                matchingProfile = profile
            ElseIf profile.BMin = matchingProfile.BMin AndAlso profile.HMin > matchingProfile.HMin Then
                matchingProfile = profile
            End If
        Next
        Return matchingProfile
    End Function

    ''' <summary>
    ''' Sao chép từng vị trí ghi chú để các cấu hình không dùng chung đối tượng chỉnh sửa.
    ''' </summary>
    Public Shared Function ClonePlacements(source As Dictionary(Of Integer, cSTR_RBS_NotePlacement)) As Dictionary(Of Integer, cSTR_RBS_NotePlacement)
        Dim result As New Dictionary(Of Integer, cSTR_RBS_NotePlacement)()
        If source Is Nothing Then
            Return result
        End If
        For Each item As KeyValuePair(Of Integer, cSTR_RBS_NotePlacement) In source
            If item.Value Is Nothing Then
                Continue For
            End If
            Dim placement As New cSTR_RBS_NotePlacement()
            placement.Side = item.Value.Side
            placement.Zone = item.Value.Zone
            placement.RowIndex = item.Value.RowIndex
            placement.ColumnDistanceFactor = item.Value.ColumnDistanceFactor
            result(item.Key) = placement
        Next
        Return result
    End Function

End Class
