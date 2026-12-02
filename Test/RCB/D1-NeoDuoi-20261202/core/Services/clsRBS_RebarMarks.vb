Imports System.Globalization
Imports kcs_common.clsFunc_JSON
Imports kcs_common.clsSYS_TYPE

''' <summary>Adapter các nhóm mặt cắt thực sự hiển thị của RBS sang lõi đánh số chung; không tự suy ra cùng thanh từ riêng đường kính.</summary>
Public NotInheritable Class clsRBS_RebarMarks
    ''' <summary>Tạo bản sao từng mặt cắt của cấu kiện, thu toàn bộ nhóm hiển thị rồi cấp một bộ số chung; không sửa dữ liệu nguồn.</summary>
    Public Shared Function Create_Numbered_Sections(input As cSTR_RBS_Section_Info) As List(Of cSTR_RBS_Section_Info)
        Dim sections As New List(Of cSTR_RBS_Section_Info)()
        Dim candidates As New List(Of cSTR_RebarMarkCandidate)()
        For sectionIndex As Integer = 0 To input.SectionCount - 1
            Dim section = JSON_Make_Copy(input)
            section.IsEndSection = sectionIndex = 0
            section.MainBottomBarQuantity = 0
            If section.SectionCount = 1 OrElse Not section.IsEndSection Then
                If section.Rebar.BottomM IsNot Nothing AndAlso section.Rebar.BottomM.IsEnabled Then
                    section.MainBottomBarQuantity = section.Rebar.BottomM.Quantity
                End If
            End If
            Create_Numbered_Sections_Ex_Clear_Labels(section)
            For Each role In molFunc_RBS.Collect_Visible_Mark_Groups(section)
                candidates.Add(Create_Numbered_Sections_Ex_Candidate(section, role))
            Next
            sections.Add(section)
        Next
        clsRebarMarks.Assign_Marks(candidates)
        Return sections
    End Function

    ''' <summary>Bỏ nhãn nguồn và danh sách số cũ trên bản sao, để dữ liệu cũ không quyết định số hoặc số vòng tròn mới.</summary>
    Private Shared Sub Create_Numbered_Sections_Ex_Clear_Labels(info As cSTR_RBS_Section_Info)
        Dim layers As New List(Of cSTR_RBS_RebarLayerInfo)()
        layers.AddRange(info.Rebar.TopLayers)
        layers.AddRange(info.Rebar.BottomLayers)
        layers.Add(info.Rebar.TopM)
        layers.Add(info.Rebar.BottomM)
        For Each layer In layers
            If layer Is Nothing Then Continue For
            layer.Label = String.Empty
            layer.Labels = New List(Of String)()
        Next
        For Each stirrup In New cSTR_RBS_StirrupInfo() {info.Stirrup.Main, info.Stirrup.Additional}
            If stirrup Is Nothing Then Continue For
            stirrup.Label = String.Empty
            stirrup.Labels = New List(Of String)()
        Next
        info.DrawingConfig.TypicalTopLabel = String.Empty
        info.DrawingConfig.MiddleBarLabel = String.Empty
        info.DrawingConfig.MiddleStirrupLabel = String.Empty
        info.DrawingConfig.HungBarLabel = String.Empty
    End Sub

    ''' <summary>Đổi mã vai trò ổn định thành ứng viên; thứ tự cấp số thuộc lõi chung, mã vai trò chỉ nhận diện nhóm nguồn.</summary>
    Private Shared Function Create_Numbered_Sections_Ex_Candidate(info As cSTR_RBS_Section_Info, role As Integer) As cSTR_RebarMarkCandidate
        Dim candidate As New cSTR_RebarMarkCandidate With {.SourceOrder = role}
        Dim sourceKey As String = "RBS_SOURCE:" & role.ToString(CultureInfo.InvariantCulture)
        If role >= 3 AndAlso role <= 10 Then
            Dim isTop As Boolean = role Mod 2 = 1
            Dim layerIndex As Integer = 0
            If role = 5 OrElse role = 6 Then
                layerIndex = -1
            ElseIf role = 7 OrElse role = 8 Then
                layerIndex = 1
            ElseIf role = 9 OrElse role = 10 Then
                layerIndex = 2
            End If
            Dim layers = info.Rebar.BottomLayers
            Dim layer = info.Rebar.BottomM
            If isTop Then
                layers = info.Rebar.TopLayers
                layer = info.Rebar.TopM
            End If
            If layerIndex >= 0 Then layer = layers(layerIndex)
            candidate.Group = clsRebarMarks.Get_Longitudinal_Group(isTop, layerIndex = 0)
            Dim location As ENUM_Beam_Bar_Loc = ENUM_Beam_Bar_Loc.M_BAR
            If layerIndex = 1 Then location = ENUM_Beam_Bar_Loc.K_BAR
            If layerIndex = 2 Then location = ENUM_Beam_Bar_Loc.K3_BAR
            candidate.LayerOrder = clsRebarMarks.Get_Layer_Order(location)
            If role = 5 AndAlso Not info.IsEndSection Then
                candidate.ShapeKey = sourceKey & ":TYPICAL:" & info.DrawingConfig.TypicalTopDiameter.ToString(CultureInfo.InvariantCulture)
                candidate.ApplyMark = Sub(mark) info.DrawingConfig.TypicalTopLabel = mark
            Else
                candidate.ShapeKey = sourceKey & ":" & layer.Diameter.ToString(CultureInfo.InvariantCulture)
                candidate.ApplyMark = Sub(mark) layer.Label = mark
            End If
        ElseIf role = 1 OrElse role = 2 Then
            Dim stirrup = info.Stirrup.Main
            If role = 2 Then stirrup = info.Stirrup.Additional
            candidate.Group = ENUM_RebarMarkGroup.Stirrup
            candidate.LayerOrder = role - 1
            candidate.ShapeKey = sourceKey
            candidate.ApplyMark = Sub(mark) stirrup.Label = mark
        ElseIf role = 12 Then
            candidate.Group = ENUM_RebarMarkGroup.SideBar
            candidate.ShapeKey = sourceKey
            candidate.ApplyMark = Sub(mark) info.DrawingConfig.MiddleBarLabel = mark
        ElseIf role = 13 Then
            candidate.Group = ENUM_RebarMarkGroup.SideTie
            candidate.ShapeKey = sourceKey
            candidate.ApplyMark = Sub(mark) info.DrawingConfig.MiddleStirrupLabel = mark
        ElseIf role = RBS_NoteGroup_HungBarTop OrElse role = RBS_NoteGroup_HungBarBottom Then
            candidate.Group = ENUM_RebarMarkGroup.Conke
            candidate.ShapeKey = "RBS_CONKE"
            candidate.ApplyMark = Sub(mark) info.DrawingConfig.HungBarLabel = mark
        Else
            Throw New ArgumentOutOfRangeException(NameOf(role))
        End If
        Return candidate
    End Function
End Class
