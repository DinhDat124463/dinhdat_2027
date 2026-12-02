Imports kcs_common
Imports kcs_common.clsFunc_JSON
Imports kcs_common.clsSYS_TYPE
Imports kcs_common.clsSYS_VAR
Imports System.Threading

''' <summary>Adapter cấu hình và ảnh của editor trong core; giữ API đường dẫn cấu hình KCS và định dạng tệp hiện có.</summary>
Public Module molRCB_EditorAdapters
    ''' <summary>Nạp các mẫu sơ đồ một lần trên mỗi luồng WPF để dùng lại khi chọn nhịp và mở bảng type.</summary>
    Private ReadOnly BeamTypeDiagrams As New ThreadLocal(Of ResourceDictionary)(
        Function() New ResourceDictionary With {.Source = New Uri("/kcs_rcb_core;component/Assets/Type/BeamTypeDiagrams.xaml", UriKind.Relative)})

    ''' <summary>Lấy mẫu vector dùng chung của kiểu nhịp; kiểu ngoài bảng chọn dùng hình mặc định.</summary>
    Friend Function Get_Beam_Type_Diagram(beamType As ENUM_TYPE_NHANTHEP) As DataTemplate
        Dim diagramKey As String = "RCB_BeamType_" & beamType.ToString()
        Dim resources As ResourceDictionary = BeamTypeDiagrams.Value
        Dim diagram As DataTemplate = TryCast(resources(diagramKey), DataTemplate)
        If diagram Is Nothing Then
            diagram = CType(resources("RCB_BeamType_Default"), DataTemplate)
        End If
        Return diagram
    End Function

    ''' <summary>Lưu thiết lập ứng dụng bằng luồng tệp tạm KCS hiện có; dữ liệu cấu hình dùng kiểu của core.</summary>
    <System.Runtime.CompilerServices.Extension>
    Public Function Save(settings As cSTR_Config_Settings, Optional msg_error As List(Of String) = Nothing) As Boolean
        If msg_error Is Nothing Then
            msg_error = New List(Of String)()
        End If
        If SYS_Config_Settings Is Nothing Then
            SYS_Config_Settings = New cSTR_Config_Settings()
            SYS_Config_Settings.Set_Default()
        End If
        SYS_Config_Settings.Normalize()
        msg_error.Clear()
        Dim filename As String = clsRCB_ConfigPath.Get_File("ConfigSettings.txt", Helper_Func.Return_App_Path() & "ConfigSettings.txt")
        Dim temporaryFilename As String = filename & "." & Guid.NewGuid().ToString("N") & ".tmp"
        Dim file_object As New KCS_File_Object(temporaryFilename)
        file_object.Add_TableName("Settings")
        file_object.Add_Row(JSON_Convert_Class_to_JSON(SYS_Config_Settings))
        If Not file_object.Save() Then
            Try
                If IO.File.Exists(temporaryFilename) Then
                    IO.File.Delete(temporaryFilename)
                End If
            Catch
            End Try
            msg_error.Add("Không thể lưu file thiết lập.")
            Return False
        End If

        Try
            If IO.File.Exists(filename) Then
                IO.File.Replace(temporaryFilename, filename, Nothing)
            Else
                IO.File.Move(temporaryFilename, filename)
            End If
        Catch ex As Exception
            Try
                If IO.File.Exists(temporaryFilename) Then
                    IO.File.Delete(temporaryFilename)
                End If
            Catch
            End Try
            Dim errorPrefix As String = "Không thể thay thế file thiết lập: "
            msg_error.Add(errorPrefix & ex.Message)
            Return False
        End Try
        Return True
    End Function

    ''' <summary>Nạp thiết lập giao diện RCB qua thư mục cấu hình KCS và khôi phục mặc định khi chưa có tệp.</summary>
    <System.Runtime.CompilerServices.Extension>
    Public Sub Load(settings As cSTR_Config_Settings)
        Dim filename As String = clsRCB_ConfigPath.Get_File("ConfigSettings.txt", Helper_Func.Return_App_Path() & "ConfigSettings.txt")
        If Not IO.File.Exists(filename) Then
            settings.Set_Default()
            Exit Sub
        End If
        Dim file_object As New KCS_File_Object(filename)
        If Not file_object.Load Then
            settings.Set_Default()
            Exit Sub
        End If
        Dim table_name As String = ""
        For Each xText As String In file_object.xlist.ToList
            If file_object.Check_TableName(xText) Then
                table_name = file_object.Get_TableName(xText)
            Else
                Select Case table_name
                    Case "Settings"
                        SYS_Config_Settings = New cSTR_Config_Settings
                        SYS_Config_Settings = JSON_Convert_StringToClass(Of cSTR_Config_Settings)(xText)
                End Select
            End If
        Next
        If SYS_Config_Settings Is Nothing Then
            SYS_Config_Settings = New cSTR_Config_Settings
            SYS_Config_Settings.Set_Default()
        End If
        SYS_Config_Settings.Normalize()
    End Sub

    ''' <summary>Chuyển loại nhịp trong model core thành ảnh tài nguyên của ứng dụng WPF.</summary>
    <System.Runtime.CompilerServices.Extension>
    Public Function Get_Image_byType(beam As cSTR_RCB_BEAM) As BitmapImage
        Dim imageName As String = "Default.jpg"

        Select Case beam.Type_Beam
            Case ENUM_TYPE_NHANTHEP.Default
                imageName = "Default.jpg"
            Case ENUM_TYPE_NHANTHEP.Type1
                imageName = "rcb_type-0.jpg"
            Case ENUM_TYPE_NHANTHEP.Type2
                imageName = "rcb_type-1.jpg"
            Case ENUM_TYPE_NHANTHEP.Type3
                imageName = "rcb_type-2.jpg"
            Case ENUM_TYPE_NHANTHEP.Type4
                imageName = "rcb_type-3.jpg"
        End Select

        Dim imageUri As New Uri("/kcs_rcb_core;component/Assets/Type/" & imageName, UriKind.Relative)
        Return New BitmapImage(imageUri)
    End Function
End Module
