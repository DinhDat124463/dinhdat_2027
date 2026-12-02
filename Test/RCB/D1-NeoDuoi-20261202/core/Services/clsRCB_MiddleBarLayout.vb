Imports System.Collections.Generic
Imports System.Linq
Imports kcs_common.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Quy tắc sinh hàng chống phình cho hai thân dầm Type3; miền chuyển tiếp không tạo thêm một bộ hàng độc lập.</summary>
Friend NotInheritable Class clsRCB_MiddleBarLayout
#Region "Helper"
    ''' <summary>Nhận diện hai vùng thân ổn định ở hai đầu Type3 từ đa giác thực; trả rỗng với loại khác, profile tùy ý hoặc thân không nằm ngang.</summary>
    Friend Shared Function Get_Type3_Zones(span As cSTR_RCB_BEAM, region As List(Of cSTR_Point)) As List(Of cSTR_RCB_MiddleBarZone)
        Dim result As New List(Of cSTR_RCB_MiddleBarZone)()
        If span.Type_Beam <> ENUM_TYPE_NHANTHEP.Type3 OrElse span.HasRetainedProfiles Then
            Return result
        End If
        If region Is Nothing OrElse region.Count < 4 OrElse span.List_Profile.Any(Function(profile) profile.IsType1Recess) Then
            Return result
        End If
        Dim stations = region.Select(Function(point) point.X).Distinct().OrderBy(Function(value) value).ToList()
        If stations.Count < 3 Then
            Return result
        End If
        Dim first = Get_Type3_Zones_Ex_Flat_Body(region, stations(0), stations(1))
        Dim last = Get_Type3_Zones_Ex_Flat_Body(region, stations(stations.Count - 2), stations.Last())
        If first Is Nothing OrElse last Is Nothing Then
            Return result
        End If
        If Math.Abs(first.TopY - last.TopY) <= 0.001D AndAlso Math.Abs(first.BottomY - last.BottomY) <= 0.001D Then
            Return result
        End If
        first.ClipStartX = Decimal.MinValue
        first.ClipEndX = last.StartX
        last.ClipStartX = first.EndX
        last.ClipEndX = Decimal.MaxValue
        result.Add(first)
        result.Add(last)
        Return result
    End Function

    ''' <summary>Lấy cao độ biên tại hai vị trí trong một khoảng X; chỉ tạo vùng thân khi cả biên trên và dưới nằm ngang.</summary>
    Private Shared Function Get_Type3_Zones_Ex_Flat_Body(region As List(Of cSTR_Point), startX As Decimal, endX As Decimal) As cSTR_RCB_MiddleBarZone
        If endX - startX <= 0.001D Then
            Return Nothing
        End If
        Dim firstBottom As Decimal
        Dim firstTop As Decimal
        Dim lastBottom As Decimal
        Dim lastTop As Decimal
        Dim firstX As Decimal = startX + (endX - startX) / 4D
        Dim lastX As Decimal = endX - (endX - startX) / 4D
        If Not molRender_Span.RCB_Render_Ex_Try_Get_Vertical_Limits(region, firstX, firstBottom, firstTop) Then
            Return Nothing
        End If
        If Not molRender_Span.RCB_Render_Ex_Try_Get_Vertical_Limits(region, lastX, lastBottom, lastTop) Then
            Return Nothing
        End If
        If Math.Abs(firstTop - lastTop) > 0.001D OrElse Math.Abs(firstBottom - lastBottom) > 0.001D Then
            Return Nothing
        End If
        Return New cSTR_RCB_MiddleBarZone With {.StartX = startX, .EndX = endX, .BottomY = firstBottom, .TopY = firstTop}
    End Function

    ''' <summary>Chia hàng riêng theo chiều cao thực của vùng thân, dùng ngưỡng và số hàng cấu tạo hiện có.</summary>
    Friend Shared Function Get_Zone_Rows(zone As cSTR_RCB_MiddleBarZone, settings As cSTR_Config_Settings) As List(Of Decimal)
        Dim height As Decimal = zone.TopY - zone.BottomY
        Dim rowCount As Integer = settings.Return_Bar_Mid_Typical_Num(height)
        Return Get_Row_Levels(zone.BottomY, height, rowCount)
    End Function

    ''' <summary>Giữ công thức chia đều đối xứng và làm tròn bước 10 mm hiện có; không phát sinh hàng khi vùng quá thấp hoặc không đủ ABV.</summary>
    Friend Shared Function Get_Row_Levels(bottom As Decimal, height As Decimal, rowCount As Integer) As List(Of Decimal)
        Dim result As New List(Of Decimal)()
        If rowCount <= 0 OrElse height <= 2D * A_BV Then
            Return result
        End If
        Dim spacing As Decimal = Math.Floor(height / (rowCount + 1) / 10D) * 10D
        Dim firstY As Decimal = bottom + (height - (rowCount - 1) * spacing) / 2D
        For rowIndex As Integer = 0 To rowCount - 1
            result.Add(firstY + rowIndex * spacing)
        Next
        Return result
    End Function
#End Region
End Class
