Imports System.Collections.Generic
Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Chuẩn bị bản sao mô hình hiệu lực cho bộ dựng dùng chung, giữ nguyên dữ liệu dầm nguồn.</summary>
Partial Public Class clsRCB_EditService
    ''' <summary>
    ''' Trả ngữ cảnh dựng hình: Type3 giật lên/gối kê trái dùng bản sao có ba vùng đai tự động theo hình học; dầm móng dùng bản sao có đáy ngang tại cốt 0; các trường hợp khác giữ nguyên.
    ''' Giữ H và nhấn biên trên; tạm không áp dụng StartLevel, EndLevel và nhấn biên dưới. Không ghi đè dữ liệu để bỏ tích hoặc mở lại file vẫn khôi phục được thiết lập gốc.
    ''' </summary>
    Public Shared Function Create_Render_Model(model As cSTR_RCB_INFO) As cSTR_RCB_INFO
        If model Is Nothing OrElse model.List_Beam Is Nothing Then
            Return model
        End If
        Dim type3Spans As New List(Of Integer)()
        For spanIndex As Integer = 0 To model.List_Beam.Count - 1
            Dim span As cSTR_RCB_BEAM = model.List_Beam(spanIndex)
            If span Is Nothing OrElse span.StirrupSettings Is Nothing OrElse span.StirrupSettings.UseCustomZones OrElse Not span.StirrupSettings.Enabled Then
                Continue For
            End If
            Dim stations As List(Of Decimal) = Nothing
            If clsRCB_StirrupLayout.Try_Get_Type3_Rising_Stations(model, spanIndex, stations) Then
                type3Spans.Add(spanIndex)
            End If
        Next
        If Not model.IsFoundationBeam AndAlso type3Spans.Count = 0 Then
            Return model
        End If
        Dim renderModel As cSTR_RCB_INFO = clsRCB_Project.Clone_Model_Ex_Copy(model)
        For Each spanIndex As Integer In type3Spans
            Dim span As cSTR_RCB_BEAM = renderModel.List_Beam(spanIndex)
            Dim zones As List(Of cSTR_RCB_Stirrup_Zone) = Nothing
            Dim msg_error As New List(Of String)()
            If Not clsRCB_StirrupLayout.TryBuildZones(renderModel, spanIndex, span.StirrupSettings, zones, msg_error) Then
                Throw New InvalidOperationException(String.Join(Environment.NewLine, msg_error))
            End If
            span.StirrupZones = zones
        Next
        If Not renderModel.IsFoundationBeam Then
            Return renderModel
        End If
        For Each span As cSTR_RCB_BEAM In renderModel.List_Beam
            If span Is Nothing Then
                Continue For
            End If
            span.StartLevel = 0D
            span.EndLevel = 0D
            If span.List_Profile Is Nothing Then
                Continue For
            End If
            For Each profile As cSTR_RCB_Profile In span.List_Profile
                If profile IsNot Nothing Then
                    profile.Bottom = 0D
                End If
            Next
        Next
        Return renderModel
    End Function
End Class
