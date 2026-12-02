Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports kcs_common.clsFunc_JSON
Imports kcs_rcb_core.clsSYS_VAR
Imports Newtonsoft.Json.Linq

''' <summary>Sao chép sâu và phục hồi hình học mô hình RCB theo luồng tương thích hiện có; không quản lý dự án đang mở hoặc ghi tệp.</summary>
Partial Public Class clsRCB_Project
    ''' <summary>
    ''' Sao chép sâu mô hình qua JSON, khôi phục đoạn nhấn/danh sách và chuẩn hóa mốc đã lưu nguồn tự động; giữ nguyên mốc chỉnh tay hoặc thiếu nguồn gốc, không sửa nguồn.
    ''' </summary>
    Public Shared Function Clone_Model(model As cSTR_RCB_INFO) As cSTR_RCB_INFO
        Dim clone = Clone_Model_Ex_Copy(model)
        If clone Is Nothing Then
            Return Nothing
        End If
        clsRCB_BarSelection.Normalize_Standard_Stations(clone)
        Return clone
    End Function

    ''' <summary>
    ''' Sao chép sâu qua JSON, phục hồi profile và chuẩn hóa danh sách mà không chuyển mốc thép; dùng cho bản sao hình học tạm trong khi đang chuyển mốc để tránh gọi lặp lại quá trình đó.
    ''' </summary>
    Friend Shared Function Clone_Model_Ex_Copy(model As cSTR_RCB_INFO) As cSTR_RCB_INFO
        If model Is Nothing Then
            Return Nothing
        End If
        Dim json = JSON_Convert_Class_to_JSON(model)
        Dim clone = JSON_Convert_StringToClass(Of cSTR_RCB_INFO)(json)
        If clone Is Nothing Then
            Return Nothing
        End If
        Restore_Profiles(clone, JObject.Parse(json))
        clsFunc_RCB.Normalize_Input(clone)
        Return clone
    End Function

    ''' <summary>
    ''' Phục hồi các đoạn nhấn nguyên gốc từ JSON sau khi giải tuần tự mô hình; báo lỗi nếu dữ liệu đoạn nhấn không chuyển đổi được.
    ''' </summary>
    Friend Shared Sub Restore_Profiles(model As cSTR_RCB_INFO, token As JToken)
        If model Is Nothing OrElse model.List_Beam Is Nothing OrElse token Is Nothing Then
            Return
        End If
        Dim spanTokens = TryCast(token("List_Beam"), JArray)
        If spanTokens Is Nothing Then
            Return
        End If
        For index = 0 To Math.Min(model.List_Beam.Count, spanTokens.Count) - 1
            Dim span = model.List_Beam(index)
            Dim spanToken = spanTokens(index)
            If span Is Nothing OrElse spanToken Is Nothing OrElse spanToken.Type <> JTokenType.Object Then
                Continue For
            End If
            Dim profilesToken = spanToken("List_Profile")
            Dim customPointsToken = spanToken("HasCustomProfilePoints")
            span.HasRetainedProfiles = customPointsToken IsNot Nothing AndAlso customPointsToken.Type <> JTokenType.Null AndAlso customPointsToken.Value(Of Boolean)()
            If profilesToken Is Nothing OrElse profilesToken.Type = JTokenType.Null Then
                span.List_Profile = New List(Of cSTR_RCB_Profile)()
                Continue For
            End If
            Dim profiles = JSON_Convert_StringToClass(Of List(Of cSTR_RCB_Profile))(profilesToken.ToString())
            If profiles Is Nothing Then
                Throw New InvalidDataException("Dữ liệu nhấn của nhịp " & (index + 1).ToString() & " không hợp lệ.")
            End If
            span.List_Profile = profiles
            Restore_Profiles_Ex_Normalize_Type1(model, span)
        Next
    End Sub

    ''' <summary>Đổi hai bậc đứng Type1 cũ thành một vùng Type1 90° tương đương; giữ nguyên vị trí, độ nhấn và các profile phức tạp đã lưu.</summary>
    Friend Shared Sub Restore_Profiles_Ex_Normalize_Type1(model As cSTR_RCB_INFO, span As cSTR_RCB_BEAM)
        If span.Type_Beam <> ENUM_TYPE_NHANTHEP.Type1 OrElse span.HasRetainedProfiles OrElse span.List_Profile.Count <> 2 Then Return
        Dim first = span.List_Profile(0)
        Dim last = span.List_Profile(1)
        If first Is Nothing OrElse last Is Nothing OrElse first.IsType1Recess OrElse last.IsType1Recess Then Return
        Dim hasPieceOverrides As Boolean = model.Design.Any(Function(bar) (bar.PieceInfos IsNot Nothing AndAlso bar.PieceInfos.Count > 0) OrElse bar.PieceAnchors?.Count > 0 OrElse (bar.HiddenPieces IsNot Nothing AndAlso bar.HiddenPieces.Count > 0))
        If hasPieceOverrides Then
            span.HasRetainedProfiles = True
            Return
        End If
        If first.Bottom <> 0D OrElse last.Bottom <> 0D OrElse first.Top = 0D OrElse last.Top <> -first.Top Then Return
        If first.StartPoint <> first.EndPoint OrElse last.StartPoint <> last.EndPoint OrElse first.StartPoint >= last.StartPoint Then Return
        Dim profile As New cSTR_RCB_Profile With {.id = first.id, .StartPoint = first.StartPoint, .EndPoint = last.StartPoint, .Top = first.Top, .IsType1Recess = True, .UseChamfer45 = False}
        span.List_Profile = New List(Of cSTR_RCB_Profile) From {profile}
    End Sub
End Class
