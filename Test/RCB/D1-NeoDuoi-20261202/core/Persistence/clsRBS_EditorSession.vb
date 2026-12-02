Imports System.IO
Imports System.Windows.Controls.Primitives
Imports Newtonsoft.Json
Imports Newtonsoft.Json.Linq

''' <summary>Lưu và khôi phục phiên nhập RBS độc lập với ứng dụng RCB.</summary>
Public NotInheritable Class clsRBS_EditorSession
    Public Shared Function Get_File(name As String) As String
        Return clsRCB_ConfigPath.Get_File(Path.Combine("EditorSessions", name & ".json"))
    End Function

    Public Shared Function Try_Load_RBS(filename As String, ByRef values As Dictionary(Of String, String), msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        values = New Dictionary(Of String, String)()
        Try
            If Not File.Exists(filename) Then Return True
            Dim payload = Try_Load_Ex_Read(filename, "RBS")
            values = payload("Controls").ToObject(Of Dictionary(Of String, String))()
            If values Is Nothing Then Throw New InvalidDataException("Thiếu dữ liệu nhập mặt cắt.")
            Return True
        Catch ex As Exception
            msg_error.Add("Không đọc được dữ liệu RBS lần trước: " & ex.Message)
            Return False
        End Try
    End Function

    Public Shared Function Try_Save_RBS(filename As String, root As DependencyObject, msg_error As List(Of String)) As Boolean
        msg_error.Clear()
        Try
            Dim values As New Dictionary(Of String, String)()
            Try_Save_RBS_Ex_Capture(root, values)
            Dim payload As New JObject From {{"Version", 1}, {"Kind", "RBS"}, {"Controls", JObject.FromObject(values)}}
            Return Try_Save_Ex_Write(filename, payload, msg_error)
        Catch ex As Exception
            msg_error.Add("Không thu được dữ liệu nhập RBS: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Khôi phục nhập liệu nguyên văn, gồm cả ô chưa hoàn tất; để bộ kiểm tra của RBS quyết định có thể vẽ hay chưa.</summary>
    Public Shared Sub Restore_RBS(root As DependencyObject, values As Dictionary(Of String, String))
        Dim element = TryCast(root, FrameworkElement)
        If element IsNot Nothing AndAlso Not String.IsNullOrEmpty(element.Name) Then
            Dim value As String = Nothing
            Dim text = TryCast(element, TextBox)
            Dim combo = TryCast(element, ComboBox)
            Dim toggle = TryCast(element, ToggleButton)
            If text IsNot Nothing AndAlso values.TryGetValue("Text:" & element.Name, value) Then
                text.Text = value
            ElseIf combo IsNot Nothing AndAlso values.TryGetValue("Combo:" & element.Name, value) Then
                Dim match As Object = Nothing
                For Each item In combo.Items
                    If Convert.ToString(item, Globalization.CultureInfo.InvariantCulture) = value Then
                        match = item
                        Exit For
                    End If
                Next
                If match IsNot Nothing Then
                    combo.SelectedItem = match
                ElseIf combo.IsEditable Then
                    combo.Text = value
                ElseIf values.TryGetValue("Index:" & element.Name, value) Then
                    Dim index As Integer
                    If Integer.TryParse(value, index) AndAlso index >= 0 AndAlso index < combo.Items.Count Then combo.SelectedIndex = index
                End If
            ElseIf toggle IsNot Nothing AndAlso values.TryGetValue("Check:" & element.Name, value) Then
                toggle.IsChecked = value = "1"
            End If
        End If
        For Each child In LogicalTreeHelper.GetChildren(root)
            Dim dependency = TryCast(child, DependencyObject)
            If dependency IsNot Nothing Then Restore_RBS(dependency, values)
        Next
    End Sub

    Private Shared Sub Try_Save_RBS_Ex_Capture(root As DependencyObject, values As Dictionary(Of String, String))
        Dim element = TryCast(root, FrameworkElement)
        If element IsNot Nothing AndAlso Not String.IsNullOrEmpty(element.Name) Then
            Dim text = TryCast(element, TextBox)
            Dim combo = TryCast(element, ComboBox)
            Dim toggle = TryCast(element, ToggleButton)
            If text IsNot Nothing Then
                values("Text:" & element.Name) = text.Text
            ElseIf combo IsNot Nothing Then
                If combo.IsEditable Then
                    values("Combo:" & element.Name) = combo.Text
                Else
                    values("Combo:" & element.Name) = Convert.ToString(combo.SelectedItem, Globalization.CultureInfo.InvariantCulture)
                End If
                values("Index:" & element.Name) = combo.SelectedIndex.ToString(Globalization.CultureInfo.InvariantCulture)
            ElseIf toggle IsNot Nothing Then
                If toggle.IsChecked = True Then
                    values("Check:" & element.Name) = "1"
                Else
                    values("Check:" & element.Name) = "0"
                End If
            End If
        End If
        For Each child In LogicalTreeHelper.GetChildren(root)
            Dim dependency = TryCast(child, DependencyObject)
            If dependency IsNot Nothing Then Try_Save_RBS_Ex_Capture(dependency, values)
        Next
    End Sub

    Friend Shared Function Try_Load_Ex_Read(filename As String, kind As String) As JObject
        Dim payload = JObject.Parse(File.ReadAllText(filename))
        If CInt(payload("Version")) <> 1 OrElse CStr(payload("Kind")) <> kind Then Throw New InvalidDataException("Phiên bản hoặc loại dữ liệu editor không hợp lệ.")
        Return payload
    End Function

    Friend Shared Function Try_Save_Ex_Write(filename As String, payload As JObject, msg_error As List(Of String)) As Boolean
        Dim temporaryFile As String = Nothing
        Try
            Dim fullPath = Path.GetFullPath(filename)
            Directory.CreateDirectory(Path.GetDirectoryName(fullPath))
            temporaryFile = fullPath & "." & Guid.NewGuid().ToString("N") & ".tmp"
            File.WriteAllText(temporaryFile, payload.ToString(Formatting.None))
            If File.Exists(fullPath) Then
                File.Replace(temporaryFile, fullPath, fullPath & ".bak")
            Else
                File.Move(temporaryFile, fullPath)
            End If
            Return True
        Catch ex As Exception
            msg_error.Add("Không lưu được dữ liệu editor: " & ex.Message)
            Return False
        Finally
            If temporaryFile IsNot Nothing AndAlso File.Exists(temporaryFile) Then
                Try
                    File.Delete(temporaryFile)
                Catch
                End Try
            End If
        End Try
    End Function
End Class
