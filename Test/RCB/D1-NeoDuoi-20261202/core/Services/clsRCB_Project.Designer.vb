Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

Partial Public Class clsRCB_Project
    ''' <summary>Tạo bản nháp dầm nhiều nhịp theo cấu hình chung hiện hành.</summary>
    Public Shared Function Create_Default_Model() As cSTR_RCB_INFO
        Return Create_Default_Model(SYS_Config_Settings)
    End Function

    ''' <summary>Tạo bản nháp dầm nhiều nhịp theo cấu hình của phiên gọi, gồm tỷ lệ mặc định tách thép.</summary>
    Public Shared Function Create_Default_Model(settings As cSTR_Config_Settings) As cSTR_RCB_INFO
        Dim previousBeam = SYS_ConfigBeam
        Try
            Create_Default_Model_Ex_Create_Empty_Beam()
            Dim model = clsRCB_Project.Clone_Model(SYS_ConfigBeam)
            clsRCB_BarSelection.Ensure_Main_Bars(model)
            For Each bar As cSTR_Beam_Bar_Info In model.Design
                If bar.Loc_ID = ENUM_Beam_Bar_Loc.I_BAR Then
                    bar.Info.N = 2
                    Select Case bar.Layer_ID
                        Case ENUM_Beam_Bar_Layer.TOP
                            bar.Info.Fi = 22
                        Case ENUM_Beam_Bar_Layer.BOTTOM
                            bar.Info.Fi = 16
                    End Select
                End If
            Next
            clsFunc_RCB.Apply_Detached_Bars_Default(model, settings)
            Return model
        Finally
            SYS_ConfigBeam = previousBeam
        End Try
    End Function

    ''' <summary>
    ''' Tạo dầm mới bốn nhịp không nhấn, mỗi nhịp dài 5000 mm, B×H = 300×500 mm; trục ở giữa tiết diện nhịp và năm gối cột.
    ''' </summary>
    Private Shared Sub Create_Default_Model_Ex_Create_Empty_Beam()
        Dim beamLine As New cSTR_RCB_INFO With {.id = 1, .BarCapacity = ENUM_Beam_BarCapacity.BarCapacity_6Thanh}
        beamLine.Level = Enumerable.Repeat("+3.600", 4).ToList()
        beamLine.LabelAxit = New List(Of String) From {"1", "2", "3", "4", "5"}
        beamLine.Design = New List(Of cSTR_Beam_Bar_Info)()
        For index As Integer = 0 To 4
            Dim section As New cSTR_RCB_Section_Info With {.B = 300D, .H = 900D, .Dx = 150D}
            beamLine.List_Support.Add(New cSTR_RCB_SUPPORT With {.id = index, .type = ENUM_BeamSupportType.COLUMN, .section = section})
        Next
        For index As Integer = 0 To 3
            Dim span As New cSTR_RCB_BEAM With {.id = index + 1, .Length = 5000D, .Type_Beam = ENUM_TYPE_NHANTHEP.Default}
            span.Section = New cSTR_RCB_Section_Info With {.B = 300D, .H = 500D}
            span.Section.Dx = span.Section.B / 2D
            span.SectionStations.Add(New cSTR_RCB_Section_Station With {.id = index * 3 + 1, .Label = (index + 1).ToString() & "A", .Distance = 1250D})
            span.SectionStations.Add(New cSTR_RCB_Section_Station With {.id = index * 3 + 2, .Label = (index + 1).ToString() & "B", .Distance = 2500D})
            beamLine.List_Beam.Add(span)
        Next
        beamLine.SoNhip = beamLine.List_Beam.Count
        SYS_ConfigBeam = beamLine
    End Sub
End Class
