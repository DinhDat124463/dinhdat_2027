Imports kcs_common.clsSYS_TYPE
Imports kcs_drawingvisual.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>
''' Dựng dữ liệu DrawingVisual minh họa tiết diện dầm và sàn từ các thông số đang nhập trong trình biên tập sàn.
''' </summary>
Public NotInheritable Class clsRCB_SlabPreviewRenderer
    ''' <summary>
    ''' Ngăn tạo instance vì renderer chỉ cung cấp các hàm dựng hình dùng chung.
    ''' </summary>
    Private Sub New()
    End Sub

    ''' <summary>
    ''' Dựng đường bao tiết diện, nhãn kích thước dầm và nhãn Hf/Cf cho các phía sàn đang bật mà không thay đổi model nguồn.
    ''' </summary>
    Public Shared Function Render(beamWidth As Decimal, beamHeight As Decimal, slab As cSTR_RCB_SlabSerialInfo) As KCS_DrawingObjectData
        Dim drawing As New KCS_DrawingObjectData()
        Dim previewBeamWidth As Decimal = beamWidth
        Dim previewBeamHeight As Decimal = beamHeight
        If previewBeamWidth <= 0 Then
            previewBeamWidth = 300D
        End If
        If previewBeamHeight <= 0 Then
            previewBeamHeight = 700D
        End If

        Dim hasLeftSlab As Boolean = False
        Dim hasRightSlab As Boolean = False
        Dim leftThickness As Decimal = 0D
        Dim leftOffset As Decimal = 0D
        Dim rightThickness As Decimal = 0D
        Dim rightOffset As Decimal = 0D
        If slab IsNot Nothing Then
            If slab.Left IsNot Nothing Then
                hasLeftSlab = slab.Left.IsEnabled
                leftThickness = Math.Max(0D, slab.Left.Thickness)
                leftOffset = Math.Max(0D, slab.Left.OffsetFromBeamTop)
            End If
            If slab.Right IsNot Nothing Then
                hasRightSlab = slab.Right.IsEnabled
                rightThickness = Math.Max(0D, slab.Right.Thickness)
                rightOffset = Math.Max(0D, slab.Right.OffsetFromBeamTop)
            End If
        End If

        Dim slabExtension As Decimal = Math.Max(700D, previewBeamWidth * 2D)
        Dim beamLeft As Decimal = -previewBeamWidth / 2D
        Dim beamRight As Decimal = previewBeamWidth / 2D
        Dim slabLeft As Decimal = beamLeft - slabExtension
        Dim slabRight As Decimal = beamRight + slabExtension
        Dim beamTop As Decimal = 0D
        Dim beamBottom As Decimal = -previewBeamHeight
        Dim leftSlabTop As Decimal = beamTop - leftOffset
        Dim leftSlabBottom As Decimal = leftSlabTop - leftThickness
        Dim rightSlabTop As Decimal = beamTop - rightOffset
        Dim rightSlabBottom As Decimal = rightSlabTop - rightThickness

        Render_ex_AddBorder(drawing, beamLeft, beamRight, slabLeft, slabRight, beamTop, beamBottom, leftSlabTop, leftSlabBottom, rightSlabTop, rightSlabBottom, hasLeftSlab, hasRightSlab)

        Dim textHeight As Decimal = Math.Max(55D, previewBeamHeight * 0.08D)
        Dim beamLabel As String = $"Dầm {Render_ex_FormatNumber(previewBeamWidth)} x {Render_ex_FormatNumber(previewBeamHeight)}"
        Render_ex_AddText(drawing, 0D, beamBottom + previewBeamHeight / 2D, beamLabel, textHeight, ENUM_Color.White)
        If hasLeftSlab Then
            Dim leftLabel As String = $"Hf1={Render_ex_FormatNumber(leftThickness)}; Cf1={Render_ex_FormatNumber(leftOffset)}"
            Dim leftLabelX As Decimal = (slabLeft + beamLeft) / 2D
            Dim leftLabelY As Decimal = Math.Min(leftSlabTop, leftSlabBottom) - textHeight
            Render_ex_AddText(drawing, leftLabelX, leftLabelY, leftLabel, textHeight, ENUM_Color.LightBlue)
        End If
        If hasRightSlab Then
            Dim rightLabel As String = $"Hf2={Render_ex_FormatNumber(rightThickness)}; Cf2={Render_ex_FormatNumber(rightOffset)}"
            Dim rightLabelX As Decimal = (beamRight + slabRight) / 2D
            Dim rightLabelY As Decimal = Math.Min(rightSlabTop, rightSlabBottom) - textHeight
            Render_ex_AddText(drawing, rightLabelX, rightLabelY, rightLabel, textHeight, ENUM_Color.LightBlue)
        End If
        If Not hasLeftSlab AndAlso Not hasRightSlab Then
            Render_ex_AddText(drawing, 0D, beamTop + 1.5D * textHeight, "Không có sàn", textHeight, ENUM_Color.LightBlue)
        End If

        For Each drawingObject As cSTR_DrawingObject In drawing
            drawingObject.is_NotForCAD = True
        Next
        Return drawing
    End Function

    ''' <summary>
    ''' Dựng đường bao liên tục cho bốn trường hợp sàn hai bên, chỉ trái, chỉ phải hoặc không có sàn.
    ''' </summary>
    Private Shared Sub Render_ex_AddBorder(drawing As KCS_DrawingObjectData, beamLeft As Decimal, beamRight As Decimal, slabLeft As Decimal, slabRight As Decimal, beamTop As Decimal, beamBottom As Decimal, leftSlabTop As Decimal, leftSlabBottom As Decimal, rightSlabTop As Decimal, rightSlabBottom As Decimal, hasLeftSlab As Boolean, hasRightSlab As Boolean)
        If hasLeftSlab AndAlso hasRightSlab Then
            Dim topPoints As New List(Of cSTR_Point)()
            topPoints.Add(New cSTR_Point(slabLeft, leftSlabTop))
            topPoints.Add(New cSTR_Point(beamLeft, leftSlabTop))
            topPoints.Add(New cSTR_Point(beamLeft, beamTop))
            topPoints.Add(New cSTR_Point(beamRight, beamTop))
            topPoints.Add(New cSTR_Point(beamRight, rightSlabTop))
            topPoints.Add(New cSTR_Point(slabRight, rightSlabTop))
            drawing.Add_Polyline(topPoints, ENUM_DrawingObjectLayer.BORDER, "RCB_SLAB_PREVIEW_TOP")

            Dim bottomPoints As New List(Of cSTR_Point)()
            bottomPoints.Add(New cSTR_Point(slabLeft, leftSlabBottom))
            bottomPoints.Add(New cSTR_Point(beamLeft, leftSlabBottom))
            bottomPoints.Add(New cSTR_Point(beamLeft, beamBottom))
            bottomPoints.Add(New cSTR_Point(beamRight, beamBottom))
            bottomPoints.Add(New cSTR_Point(beamRight, rightSlabBottom))
            bottomPoints.Add(New cSTR_Point(slabRight, rightSlabBottom))
            drawing.Add_Polyline(bottomPoints, ENUM_DrawingObjectLayer.BORDER, "RCB_SLAB_PREVIEW_BOTTOM")
            Return
        End If

        If hasLeftSlab Then
            Dim borderPoints As New List(Of cSTR_Point)()
            borderPoints.Add(New cSTR_Point(slabLeft, leftSlabTop))
            borderPoints.Add(New cSTR_Point(beamLeft, leftSlabTop))
            borderPoints.Add(New cSTR_Point(beamLeft, beamTop))
            borderPoints.Add(New cSTR_Point(beamRight, beamTop))
            borderPoints.Add(New cSTR_Point(beamRight, beamBottom))
            borderPoints.Add(New cSTR_Point(beamLeft, beamBottom))
            borderPoints.Add(New cSTR_Point(beamLeft, leftSlabBottom))
            borderPoints.Add(New cSTR_Point(slabLeft, leftSlabBottom))
            drawing.Add_Polyline(borderPoints, ENUM_DrawingObjectLayer.BORDER, "RCB_SLAB_PREVIEW_BORDER")
            Return
        End If

        If hasRightSlab Then
            Dim borderPoints As New List(Of cSTR_Point)()
            borderPoints.Add(New cSTR_Point(slabRight, rightSlabTop))
            borderPoints.Add(New cSTR_Point(beamRight, rightSlabTop))
            borderPoints.Add(New cSTR_Point(beamRight, beamTop))
            borderPoints.Add(New cSTR_Point(beamLeft, beamTop))
            borderPoints.Add(New cSTR_Point(beamLeft, beamBottom))
            borderPoints.Add(New cSTR_Point(beamRight, beamBottom))
            borderPoints.Add(New cSTR_Point(beamRight, rightSlabBottom))
            borderPoints.Add(New cSTR_Point(slabRight, rightSlabBottom))
            drawing.Add_Polyline(borderPoints, ENUM_DrawingObjectLayer.BORDER, "RCB_SLAB_PREVIEW_BORDER")
            Return
        End If

        Dim beamPoints As New List(Of cSTR_Point)()
        beamPoints.Add(New cSTR_Point(beamLeft, beamTop))
        beamPoints.Add(New cSTR_Point(beamRight, beamTop))
        beamPoints.Add(New cSTR_Point(beamRight, beamBottom))
        beamPoints.Add(New cSTR_Point(beamLeft, beamBottom))
        drawing.Add_Polyline(beamPoints, ENUM_DrawingObjectLayer.BORDER, "RCB_SLAB_PREVIEW_BEAM", Nothing, True)
    End Sub

    ''' <summary>
    ''' Thêm nhãn chỉ dùng cho preview với vị trí, chiều cao và màu được yêu cầu.
    ''' </summary>
    Private Shared Sub Render_ex_AddText(drawing As KCS_DrawingObjectData, x As Decimal, y As Decimal, text As String, textHeight As Decimal, color As ENUM_Color)
        Dim textObject As cSTR_DrawingText = drawing.Add_Text(New cSTR_Point(x, y), text, textHeight, 0D, ENUM_TextVAlign.Middle, ENUM_TextHAlign.Center, ENUM_DrawingObjectLayer.TEXT)
        textObject.stroke_color = color
        textObject.is_NotForCAD = True
        textObject.order_id = 10
    End Sub

    ''' <summary>
    ''' Định dạng số kích thước tối đa hai chữ số thập phân để nhãn preview ngắn gọn và ổn định.
    ''' </summary>
    Private Shared Function Render_ex_FormatNumber(value As Decimal) As String
        Return value.ToString("0.##", Globalization.CultureInfo.InvariantCulture)
    End Function
End Class
