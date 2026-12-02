Imports System.Windows.Media
Imports System.Windows.Media.Media3D
Imports kcs_common.clsSYS_TYPE
Imports kcs_common_helix3D_v2.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR
Imports Drawing2D = kcs_drawingvisual.clsSYS_TYPE

''' <summary>Chuyển biên bê tông đã dựng của RCB thành các mặt 3D bằng kiểu dữ liệu polygon có sẵn của Helix.</summary>
Public NotInheritable Class clsRCB_Concrete3D
    ''' <summary>Dựng bề mặt ngoài liền khối từ vùng bê tông 2D, bỏ mặt giao bên trong; giữ màu nhịp được chọn và trục 3D, không sửa model hoặc nguồn hình.</summary>
    ''' <param name="selectedSpanIndex">Chỉ số nhịp 0-based đang được chọn ở 2D; -1 để giữ toàn bộ màu thường. Không áp dụng highlight cho cột/gối.</param>
    ''' <param name="axisDrawing">Đầu ra mặt đứng 2D dùng để lấy đúng vị trí, tên và tập trục đang hiển thị; Nothing nếu chỉ dựng bê tông.</param>
    Public Shared Function Try_Build(model As cSTR_RCB_INFO, regions As List(Of List(Of cSTR_Point)), supportRegions As List(Of List(Of cSTR_Point)), ByRef drawing As KCS_DrawingObjectData3D_v2, ByRef bounds As Rect3D, msg_error As List(Of String), Optional selectedSpanIndex As Integer = -1, Optional axisDrawing As Drawing2D.KCS_DrawingObjectData = Nothing) As Boolean
        msg_error.Clear()
        drawing = New KCS_DrawingObjectData3D_v2()
        bounds = Rect3D.Empty
        If model Is Nothing OrElse model.List_Beam Is Nothing OrElse regions Is Nothing OrElse regions.Count <> model.List_Beam.Count Then
            msg_error.Add("Chưa có đủ biên bê tông dầm để hiển thị 3D.")
            Return False
        End If
        If model.List_Support Is Nothing OrElse supportRegions Is Nothing OrElse supportRegions.Count <> model.List_Support.Count Then
            msg_error.Add("Chưa có đủ vùng cột/gối của bản vẽ 2D để dựng bê tông 3D.")
            Return False
        End If
        Dim candidate As New KCS_DrawingObjectData3D_v2()
        Dim candidateBounds As Rect3D = Rect3D.Empty
        For spanIndex As Integer = 0 To model.List_Beam.Count - 1
            Dim span As cSTR_RCB_BEAM = model.List_Beam(spanIndex)
            Dim region As List(Of cSTR_Point) = regions(spanIndex)
            If span Is Nothing OrElse span.Section Is Nothing OrElse span.Section.B <= 0 OrElse region Is Nothing OrElse region.Count < 3 Then
                msg_error.Add("Nhịp " & (spanIndex + 1).ToString() & " thiếu biên hoặc bề rộng bê tông để dựng 3D.")
                Return False
            End If
            If Not Try_Build_Ex_Add_Prism(candidate, region, span.Section.B, spanIndex + 1, ENUM_DrawingObjectLayer.BORDER, candidateBounds, msg_error, isSelectedSpan:=spanIndex = selectedSpanIndex, centreY:=span.Section.B / 2D - span.Section.Dx) Then Return False
        Next
        For supportIndex As Integer = 0 To model.List_Support.Count - 1
            Dim support As cSTR_RCB_SUPPORT = model.List_Support(supportIndex)
            If support Is Nothing Then
                msg_error.Add("Thiếu dữ liệu gối " & (supportIndex + 1).ToString() & " để xác định cột 3D.")
                Return False
            End If
            Dim isConcreteSupport As Boolean = support.type = ENUM_BeamSupportType.CONCRETE_SUPPORT
            Dim isEndBearing As Boolean = support.type = ENUM_BeamSupportType.END_BEARING
            If support.type <> ENUM_BeamSupportType.COLUMN AndAlso support.type <> ENUM_BeamSupportType.COLUMN_TOP AndAlso Not isConcreteSupport AndAlso Not isEndBearing Then
                Continue For
            End If
            Dim region As List(Of cSTR_Point) = supportRegions(supportIndex)
            If support.section Is Nothing OrElse support.section.B <= 0 OrElse support.section.H <= 0 OrElse region Is Nothing OrElse region.Count < 3 Then
                msg_error.Add("Cột " & (supportIndex + 1).ToString() & " thiếu tiết diện hoặc vùng hiển thị 2D.")
                Return False
            End If
            Dim groupId As Integer = model.List_Beam.Count + supportIndex + 1
            Dim supportDepth As Decimal = support.section.H
            If isEndBearing Then
                Dim spanIndex As Integer = 0
                If supportIndex > 0 Then
                    spanIndex = model.List_Beam.Count - 1
                End If
                supportDepth = model.List_Beam(spanIndex).Section.B
            End If
            If Not Try_Build_Ex_Add_Prism(candidate, region, supportDepth, groupId, ENUM_DrawingObjectLayer.COLUMN, candidateBounds, msg_error, isConcreteSupport OrElse isEndBearing) Then Return False
        Next
        Dim secondaryOutlines As New KCS_DrawingObjectData3D_v2()
        If Not Try_Build_Ex_Add_Secondary_Beams(model, regions, candidate, secondaryOutlines, candidateBounds, msg_error) Then Return False
        If candidate.Count = 0 OrElse candidateBounds.IsEmpty Then
            msg_error.Add("Dầm chưa có phần bê tông để hiển thị 3D.")
            Return False
        End If
        Dim exterior As KCS_DrawingObjectData3D_v2 = Nothing
        If Not Try_Build_Ex_Join_Concrete(candidate, exterior, msg_error) Then Return False
        candidate = exterior
        candidate.AddRange(secondaryOutlines)
        If axisDrawing IsNot Nothing AndAlso Not Try_Build_Ex_Add_Axes(candidate, candidateBounds, axisDrawing, supportRegions, msg_error) Then
            Return False
        End If
        drawing = candidate
        bounds = candidateBounds
        Return True
    End Function

    ''' <summary>Đưa polygon 2D thành khối xám bạc theo chiều sâu và tim Y (mm); gối bê tông đậm hơn 20%, nhịp được chọn dùng màu sáng riêng.</summary>
    Private Shared Function Try_Build_Ex_Add_Prism(drawing As KCS_DrawingObjectData3D_v2, region As List(Of cSTR_Point), depth As Decimal, groupId As Integer, layer As ENUM_DrawingObjectLayer, ByRef bounds As Rect3D, msg_error As List(Of String), Optional isConcreteSupport As Boolean = False, Optional isSelectedSpan As Boolean = False, Optional centreY As Decimal = 0D) As Boolean
        Dim front As New List(Of cSTR_Point)()
        Dim back As New List(Of cSTR_Point)()
        Dim halfDepth As Decimal = depth / 2D
        For Each point As cSTR_Point In region
            If point Is Nothing Then
                msg_error.Add("Biên bê tông có điểm không hợp lệ ở nhóm " & groupId.ToString() & ".")
                Return False
            End If
            front.Add(New cSTR_Point(point.X, centreY - halfDepth, point.Y))
            back.Add(New cSTR_Point(point.X, centreY + halfDepth, point.Y))
            bounds.Union(New Point3D(CDbl(point.X), CDbl(centreY - halfDepth), CDbl(point.Y)))
            bounds.Union(New Point3D(CDbl(point.X), CDbl(centreY + halfDepth), CDbl(point.Y)))
        Next
        Dim frontColor As String = "#D6DCE3"
        Dim backColor As String = "#B8C1CC"
        Dim sideColor As String = "#EBEFF4"
        If isConcreteSupport Then
            frontColor = "#ABB0B6"
            backColor = "#939AA3"
            sideColor = "#BCBFC3"
        End If
        If isSelectedSpan Then
            frontColor = "#D5F4FF"
            backColor = "#A9DFEF"
            sideColor = "#E8FAFF"
        End If
        Try_Build_Ex_Add_Face(drawing, front, groupId, layer, frontColor)
        Dim backFace As List(Of cSTR_Point) = back.AsEnumerable().Reverse().ToList()
        Try_Build_Ex_Add_Face(drawing, backFace, groupId, layer, backColor)
        For pointIndex As Integer = 0 To region.Count - 1
            Dim nextIndex As Integer = (pointIndex + 1) Mod region.Count
            If region(pointIndex).X = region(nextIndex).X AndAlso region(pointIndex).Y = region(nextIndex).Y Then Continue For
            Dim face As New List(Of cSTR_Point) From {front(pointIndex), front(nextIndex), back(nextIndex), back(pointIndex)}
            Try_Build_Ex_Add_Face(drawing, face, groupId, layer, sideColor)
        Next
        Return True
    End Function

    ''' <summary>Dựng dầm phụ nhô 500 mm theo +Y và khung nét đứt B/H tại mặt giao; khung tách khỏi các mặt bê tông để không bị phép ghép khối loại bỏ.</summary>
    Private Shared Function Try_Build_Ex_Add_Secondary_Beams(model As cSTR_RCB_INFO, regions As List(Of List(Of cSTR_Point)), drawing As KCS_DrawingObjectData3D_v2, outlines As KCS_DrawingObjectData3D_v2, ByRef bounds As Rect3D, msg_error As List(Of String)) As Boolean
        Const projectionLength As Decimal = 500D
        Dim spanStartX As Decimal = 0D
        Dim groupId As Integer = model.List_Beam.Count + model.List_Support.Count
        For spanIndex As Integer = 0 To model.List_Beam.Count - 1
            Dim span = model.List_Beam(spanIndex)
            If span.SubPoints IsNot Nothing Then
                For Each subPoint In span.SubPoints
                    If subPoint Is Nothing Then
                        msg_error.Add("Nhịp " & (spanIndex + 1).ToString() & " có vị trí giao dầm phụ chưa có dữ liệu.")
                        Return False
                    End If
                    If subPoint.Type <> ENUM_RCB_SubPoint_Type.Beam Then Continue For
                    Dim section = subPoint.Section
                    If section Is Nothing OrElse section.B <= 0D OrElse section.H <= 0D OrElse section.Dx < 0D OrElse section.Dx > section.B Then
                        msg_error.Add("Dầm phụ " & subPoint.id.ToString() & " của nhịp " & (spanIndex + 1).ToString() & " thiếu tiết diện B/H/Dx hợp lệ để dựng 3D.")
                        Return False
                    End If
                    Dim localLeftX As Decimal = subPoint.X - section.Dx
                    Dim localRightX As Decimal = localLeftX + section.B
                    If subPoint.X <= 0D OrElse subPoint.X >= span.Length OrElse localLeftX < 0D OrElse localRightX > span.Length Then
                        msg_error.Add("Dầm phụ " & subPoint.id.ToString() & " của nhịp " & (spanIndex + 1).ToString() & " nằm ngoài chiều dài nhịp.")
                        Return False
                    End If
                    Dim axisX As Decimal = spanStartX + subPoint.X
                    Dim bottomY As Decimal
                    Dim topY As Decimal
                    If Not molRender_Span.RCB_Render_Ex_Try_Get_Vertical_Limits(regions(spanIndex), axisX, bottomY, topY) Then
                        msg_error.Add("Không xác định được cao độ dầm chính tại dầm phụ " & subPoint.id.ToString() & " của nhịp " & (spanIndex + 1).ToString() & ".")
                        Return False
                    End If
                    Dim leftX As Decimal = spanStartX + localLeftX
                    Dim rightX As Decimal = spanStartX + localRightX
                    Dim region As New List(Of cSTR_Point) From {
                        New cSTR_Point(leftX, topY), New cSTR_Point(rightX, topY),
                        New cSTR_Point(rightX, topY - section.H), New cSTR_Point(leftX, topY - section.H)
                    }
                    Dim centreY As Decimal = span.Section.B / 2D + projectionLength / 2D
                    groupId += 1
                    If Not Try_Build_Ex_Add_Prism(drawing, region, projectionLength, groupId, ENUM_DrawingObjectLayer.BEAM, bounds, msg_error, centreY:=centreY) Then Return False
                    Dim textHeight As Decimal = Get_TextHeight_MID(SYS_Config_Settings.DrawScale)
                    If textHeight <= 0D Then
                        msg_error.Add("Chiều cao chữ sau tỷ lệ phải lớn hơn 0 để dựng nét đứt giao dầm phụ.")
                        Return False
                    End If
                    Dim intersectionY As Decimal = span.Section.B / 2D
                    For edgeIndex As Integer = 0 To region.Count - 1
                        Dim first = region(edgeIndex)
                        Dim last = region((edgeIndex + 1) Mod region.Count)
                        Try_Build_Ex_Add_Dashed_Line(outlines, bounds, New cSTR_Point(first.X, intersectionY, first.Y), New cSTR_Point(last.X, intersectionY, last.Y), ENUM_DrawingObjectLayer.CHI, groupId, textHeight, textHeight, textHeight / 2D)
                    Next
                Next
            End If
            spanStartX += span.Length
        Next
        Return True
    End Function

    ''' <summary>Thêm mặt bê tông bằng polygon Helix có sẵn; giữ riêng layer và mã nhóm của từng nhịp/cột.</summary>
    Private Shared Sub Try_Build_Ex_Add_Face(drawing As KCS_DrawingObjectData3D_v2, points As List(Of cSTR_Point), groupId As Integer, layer As ENUM_DrawingObjectLayer, colorText As String)
        Dim face As New cSTR_DrawingPolygon_3D()
        face.points = points
        face.layer = layer
        face.fill_brush = ENUM_Color.byInput
        face.fill_brush_byInput = DirectCast(ColorConverter.ConvertFromString(colorText), Color)
        face.opacity = 1D
        face.group_index = groupId
        face.is_ForSelectObject = False
        drawing.Add(face)
    End Sub

#Region "Bề mặt ngoài của bê tông liền khối"
    ''' <summary>Loại mặt nằm trong khối khác và giữ một chủ sở hữu cho mặt đồng phẳng; chỉ tạo đầu ra mới, giữ nhóm/màu để chọn nhịp và không sửa vùng 2D.</summary>
    Private Shared Function Try_Build_Ex_Join_Concrete(source As KCS_DrawingObjectData3D_v2, ByRef result As KCS_DrawingObjectData3D_v2, msg_error As List(Of String)) As Boolean
        result = Nothing
        Try
            Dim groups = source.OfType(Of cSTR_DrawingPolygon_3D)().GroupBy(Function(face) face.group_index).ToDictionary(Function(group) group.Key, Function(group) group.ToList())
            Dim bounds As New Dictionary(Of Integer, Rect3D)()
            Dim cells As New Dictionary(Of Integer, List(Of List(Of Tuple(Of Vector3D, Double, Boolean))))()
            For Each group In groups
                Dim groupBounds As Rect3D = Rect3D.Empty
                For Each point In group.Value.SelectMany(Function(face) face.points)
                    groupBounds.Union(New Point3D(point.X, point.Y, point.Z))
                Next
                bounds.Add(group.Key, groupBounds)
                cells.Add(group.Key, Try_Build_Ex_Join_Concrete_Ex_Get_Cells(group.Value(0).points, groupBounds))
            Next
            Dim candidate As New KCS_DrawingObjectData3D_v2()
            For Each group In groups
                Dim neighbours = groups.Keys.Where(Function(key) key <> group.Key AndAlso bounds(key).IntersectsWith(bounds(group.Key))).ToList()
                For faceIndex As Integer = 0 To group.Value.Count - 1
                    Dim face = group.Value(faceIndex)
                    If neighbours.Count = 0 Then
                        candidate.Add(face)
                        Continue For
                    End If
                    Dim normal = Try_Build_Ex_Join_Concrete_Ex_Get_Normal(group.Value, faceIndex)
                    Dim fragments = Try_Build_Ex_Join_Concrete_Ex_Triangulate(face.points)
                    For Each neighbour In neighbours
                        For Each cell In cells(neighbour)
                            Dim remainder As New List(Of List(Of Point3D))()
                            For Each fragment In fragments
                                remainder.AddRange(Try_Build_Ex_Join_Concrete_Ex_Subtract(fragment, cell, normal, group.Key < neighbour))
                            Next
                            fragments = remainder
                            If fragments.Count = 0 Then Exit For
                        Next
                        If fragments.Count = 0 Then Exit For
                    Next
                    For Each fragment In fragments
                        Dim points = fragment.Select(Function(point) New cSTR_Point(CDec(point.X), CDec(point.Y), CDec(point.Z))).ToList()
                        Try_Build_Ex_Add_Face(candidate, points, face.group_index, face.layer, face.fill_brush_byInput.ToString())
                    Next
                Next
            Next
            If candidate.Count = 0 Then
                msg_error.Add("Không dựng được bề mặt ngoài của khối bê tông 3D.")
                Return False
            End If
            result = candidate
            Return True
        Catch ex As Exception
            msg_error.Add("Không ghép được bề mặt bê tông 3D: " & ex.Message)
            Return False
        End Try
    End Function

    ''' <summary>Chia biên X/Z lõm bằng bộ tam giác hóa Helix chung, đưa mỗi tam giác thành lăng trụ lồi; cờ mặt biên phân biệt cạnh thật với đường chia bên trong.</summary>
    Private Shared Function Try_Build_Ex_Join_Concrete_Ex_Get_Cells(front As List(Of cSTR_Point), bounds As Rect3D) As List(Of List(Of Tuple(Of Vector3D, Double, Boolean)))
        Dim outline = front.Select(Function(point) New Point(CDbl(point.X), CDbl(point.Z))).ToList()
        If outline.Count > 1 AndAlso outline(0) = outline(outline.Count - 1) Then outline.RemoveAt(outline.Count - 1)
        Dim region = outline.Select(Function(point) New cSTR_Point(CDec(point.X), CDec(point.Y))).ToList()
        Dim indices = HelixToolkit.Wpf.CuttingEarsTriangulator.Triangulate(outline)
        If indices Is Nothing Then Throw New InvalidOperationException("Không chia được biên bê tông thành tam giác.")
        Dim cells As New List(Of List(Of Tuple(Of Vector3D, Double, Boolean)))()
        For triangleIndex As Integer = 0 To indices.Count - 1 Step 3
            Dim vertices As Point() = {outline(indices(triangleIndex)), outline(indices(triangleIndex + 1)), outline(indices(triangleIndex + 2))}
            Dim firstEdge As Vector = vertices(1) - vertices(0)
            Dim lastEdge As Vector = vertices(2) - vertices(0)
            If Vector.CrossProduct(firstEdge, lastEdge) < 0D Then Array.Reverse(vertices)
            Dim planes As New List(Of Tuple(Of Vector3D, Double, Boolean)) From {
                Tuple.Create(New Vector3D(0, -1, 0), -bounds.Y, True),
                Tuple.Create(New Vector3D(0, 1, 0), bounds.Y + bounds.SizeY, True)
            }
            For edgeIndex As Integer = 0 To 2
                Dim first = vertices(edgeIndex)
                Dim last = vertices((edgeIndex + 1) Mod 3)
                Dim normal As New Vector3D(last.Y - first.Y, 0, first.X - last.X)
                normal.Normalize()
                Dim offset As Double = normal.X * first.X + normal.Z * first.Y
                Dim edge As New cSTR_Line(New cSTR_Point(CDec(first.X), CDec(first.Y)), New cSTR_Point(CDec(last.X), CDec(last.Y)))
                ' Common bổ sung điểm đóng vào danh sách, vì vậy chỉ truyền bản sao riêng của miền dựng tạm.
                Dim isBoundary As Boolean = Helper_Math.Check_Line_in_RegionEdge(edge, New List(Of cSTR_Point)(region))
                planes.Add(Tuple.Create(normal, offset, isBoundary))
            Next
            cells.Add(planes)
        Next
        If cells.Count = 0 Then Throw New InvalidOperationException("Biên bê tông không có tam giác hợp lệ.")
        Return cells
    End Function

    ''' <summary>Lấy hướng ra ngoài của mặt đầu/sau hoặc mặt cạnh theo chiều biên X/Z, kể cả biên lõm; dùng để xử lý mặt tiếp giáp và mặt đồng hướng.</summary>
    Private Shared Function Try_Build_Ex_Join_Concrete_Ex_Get_Normal(faces As List(Of cSTR_DrawingPolygon_3D), faceIndex As Integer) As Vector3D
        If faceIndex = 0 Then Return New Vector3D(0, -1, 0)
        If faceIndex = 1 Then Return New Vector3D(0, 1, 0)
        Dim front = faces(0).points
        Dim signedArea As Decimal = 0D
        For index As Integer = 0 To front.Count - 1
            Dim nextIndex As Integer = (index + 1) Mod front.Count
            signedArea += front(index).X * front(nextIndex).Z - front(nextIndex).X * front(index).Z
        Next
        Dim points = faces(faceIndex).points
        Dim normal As New Vector3D(CDbl(points(1).Z - points(0).Z), 0, CDbl(points(0).X - points(1).X))
        If signedArea < 0D Then normal.Negate()
        normal.Normalize()
        Return normal
    End Function

    ''' <summary>Tái sử dụng hệ trục và tam giác hóa Helix để chia mặt lõm thành các mảnh lồi; không đưa lỗ hoặc polygon tự cắt vào bộ dựng mesh chung.</summary>
    Private Shared Function Try_Build_Ex_Join_Concrete_Ex_Triangulate(points As List(Of cSTR_Point)) As List(Of List(Of Point3D))
        Dim spatial = points.Select(Function(point) New Point3D(CDbl(point.X), CDbl(point.Y), CDbl(point.Z))).ToList()
        If spatial.Count > 1 AndAlso spatial(0) = spatial(spatial.Count - 1) Then spatial.RemoveAt(spatial.Count - 1)
        Dim polygon As New HelixToolkit.Wpf.Polygon3D(spatial)
        Dim normal = polygon.GetNormal()
        If normal.Length <= 0.000000001D Then Throw New InvalidOperationException("Mặt bê tông có diện tích bằng 0.")
        Dim projected = polygon.Flatten()
        Dim indices = HelixToolkit.Wpf.CuttingEarsTriangulator.Triangulate(projected.Points)
        If indices Is Nothing Then Throw New InvalidOperationException("Không chia được mặt bê tông thành tam giác.")
        Dim triangles As New List(Of List(Of Point3D))()
        For index As Integer = 0 To indices.Count - 1 Step 3
            triangles.Add(New List(Of Point3D) From {spatial(indices(index)), spatial(indices(index + 1)), spatial(indices(index + 2))})
        Next
        Return triangles
    End Function

    ''' <summary>Trừ một lăng trụ lồi khỏi mảnh mặt: xuất phần ngoài từng nửa không gian, loại phần còn nằm trong cả khối; mặt ngoài đồng hướng chỉ giữ nhóm có ID nhỏ hơn.</summary>
    Private Shared Function Try_Build_Ex_Join_Concrete_Ex_Subtract(polygon As List(Of Point3D), planes As List(Of Tuple(Of Vector3D, Double, Boolean)), outward As Vector3D, ownsCoplanar As Boolean) As List(Of List(Of Point3D))
        Const tolerance As Double = 0.000001D
        Dim outside As New List(Of List(Of Point3D))()
        Dim inside As New List(Of Point3D)(polygon)
        For Each plane In planes
            Dim distances = inside.Select(Function(point) Vector3D.DotProduct(plane.Item1, CType(point, Vector3D)) - plane.Item2).ToList()
            If distances.All(Function(distance) distance > tolerance) Then
                outside.Add(inside)
                Return outside
            End If
            If distances.All(Function(distance) Math.Abs(distance) <= tolerance) Then
                If plane.Item3 AndAlso ownsCoplanar AndAlso Vector3D.DotProduct(outward, plane.Item1) > 0.5D Then
                    outside.Add(inside)
                    Return outside
                End If
                Continue For
            End If
            If distances.All(Function(distance) distance <= tolerance) Then Continue For
            Dim outerPart As New List(Of Point3D)()
            Dim innerPart As New List(Of Point3D)()
            For index As Integer = 0 To inside.Count - 1
                Dim nextIndex As Integer = (index + 1) Mod inside.Count
                Dim first = inside(index)
                Dim last = inside(nextIndex)
                Dim firstDistance As Double = distances(index)
                Dim lastDistance As Double = distances(nextIndex)
                If firstDistance >= -tolerance Then outerPart.Add(first)
                If firstDistance <= tolerance Then innerPart.Add(first)
                If (firstDistance < -tolerance AndAlso lastDistance > tolerance) OrElse (firstDistance > tolerance AndAlso lastDistance < -tolerance) Then
                    Dim ratio As Double = firstDistance / (firstDistance - lastDistance)
                    Dim intersection As Point3D = first + (last - first) * ratio
                    outerPart.Add(intersection)
                    innerPart.Add(intersection)
                End If
            Next
            If Try_Build_Ex_Join_Concrete_Ex_Has_Area(outerPart) Then outside.Add(outerPart)
            If Not Try_Build_Ex_Join_Concrete_Ex_Has_Area(innerPart) Then Return outside
            inside = innerPart
        Next
        Return outside
    End Function

    ''' <summary>Bỏ mảnh chỉ còn cạnh/điểm sau cắt; dùng diện tích vector theo mm² để không tạo tam giác suy biến.</summary>
    Private Shared Function Try_Build_Ex_Join_Concrete_Ex_Has_Area(points As List(Of Point3D)) As Boolean
        If points.Count < 3 Then Return False
        Dim area As New Vector3D()
        For index As Integer = 1 To points.Count - 2
            area += Vector3D.CrossProduct(points(index) - points(0), points(index + 1) - points(0))
        Next
        Return area.Length > 0.000001D
    End Function
#End Region

    ''' <summary>Chuyển các trục thực sự có trong bản vẽ 2D sang nét đứt đứng và vòng tên phía trên gối; chỉ dùng dữ liệu/hàm vẽ chung, không sửa nguồn.</summary>
    Private Shared Function Try_Build_Ex_Add_Axes(drawing As KCS_DrawingObjectData3D_v2, ByRef bounds As Rect3D, source As Drawing2D.KCS_DrawingObjectData, supportRegions As List(Of List(Of cSTR_Point)), msg_error As List(Of String)) As Boolean
        Dim textHeight As Decimal = Get_TextHeight_MID(SYS_Config_Settings.DrawScale)
        If textHeight <= 0D Then
            msg_error.Add("Chiều cao chữ trục 3D sau tỷ lệ phải lớn hơn 0.")
            Return False
        End If
        For Each axis In source.OfType(Of Drawing2D.cSTR_DrawingLine)().Where(Function(item) item.layer = ENUM_DrawingObjectLayer.AXIS AndAlso item.indentify_data IsNot Nothing AndAlso item.indentify_data.object_type = ENUM_ElementType.Truc)
            Dim axisIndex As Integer = CInt(axis.indentify_data.object_part_id)
            If axisIndex < 0 OrElse axisIndex >= supportRegions.Count OrElse supportRegions(axisIndex) Is Nothing OrElse supportRegions(axisIndex).Count < 3 OrElse supportRegions(axisIndex).Any(Function(point) point Is Nothing) Then
                msg_error.Add("Trục 3D không có vùng gối tương ứng: " & (axisIndex + 1).ToString())
                Return False
            End If
            Dim labels = source.OfType(Of Drawing2D.cSTR_DrawingText)().Where(Function(item) item.layer = ENUM_DrawingObjectLayer.AXIS_LABEL AndAlso item.indentify_data IsNot Nothing AndAlso item.indentify_data.object_type = ENUM_ElementType.Truc AndAlso CInt(item.indentify_data.object_part_id) = axisIndex)
            Dim label = labels.OrderBy(Function(item) item.insertPoint.Y).FirstOrDefault(Function(item) Not String.IsNullOrWhiteSpace(item.text_string))
            If label Is Nothing Then Continue For
            Dim measure As New Drawing2D.cSTR_DrawingText()
            measure.text_string = label.text_string
            measure.insertPoint = New cSTR_Point(0, 0)
            measure.height = textHeight
            ' Draw_Text_Ex không nhận width factor; đo theo bề rộng font thực của API đó để vòng không cắt tên trục dài.
            measure.width_factor = 1D
            Dim radius As Decimal = Math.Max(textHeight, CDec(measure.Get_Bounds().Width) / 2D + 0.25D * textHeight)
            Dim axisX As Decimal = axis.start_point.X
            Dim labelZ As Decimal = supportRegions(axisIndex).Max(Function(point) point.Y) + 4D * textHeight + radius
            Dim bottomZ As Decimal = supportRegions(axisIndex).Min(Function(point) point.Y) - 2D * textHeight
            Dim lineEndZ As Decimal = labelZ - radius
            Try_Build_Ex_Add_Dashed_Line(drawing, bounds, New cSTR_Point(axisX, 0, bottomZ), New cSTR_Point(axisX, 0, lineEndZ), ENUM_DrawingObjectLayer.AXIS, axisIndex, textHeight, 2D * textHeight, textHeight)
            Dim circlePoints = kcs_common.clsKCS_DrawingObject_v0.Return_RegionPoints_for_Circle(axisX, labelZ, radius, 48)
            For pointIndex As Integer = 1 To circlePoints.Count - 1
                Dim first = DirectCast(circlePoints(pointIndex - 1), cSTR_Point)
                Dim last = DirectCast(circlePoints(pointIndex), cSTR_Point)
                Try_Build_Ex_Add_Line(drawing, bounds, New cSTR_Point(first.X, 0, first.Y), New cSTR_Point(last.X, 0, last.Y), ENUM_DrawingObjectLayer.AXIS_CIRCLE, axisIndex, textHeight)
            Next
            Dim text As New cSTR_DrawingText_3D()
            text.id = -axisIndex - 1
            text.layer = ENUM_DrawingObjectLayer.AXIS_LABEL
            text.insertPoint = New cSTR_Point(axisX, 0, labelZ)
            text.text_string = label.text_string
            ' Draw_Text_Ex của Helix nhân đôi đầu vào; adapter truyền nửa h để chữ thực vẫn theo biến chiều cao chung.
            text.height = textHeight / 2D
            text.width_factor = kcs_common.clsSYS_VAR.SYS_KCS_CONFIG_Text_WidthFactor
            text.hAlign = ENUM_TextHAlign.Center
            text.vAlign = ENUM_TextVAlign.Middle
            text.is_ForSelectObject = False
            drawing.Add(text)
        Next
        Return True
    End Function

    ''' <summary>Chia đoạn 3D thành nét/gap theo mm bằng cùng một lõi cho trục và khung giao dầm phụ; nội suy theo hai đầu, giữ layer, mã nhóm và bề dày nét.</summary>
    Private Shared Sub Try_Build_Ex_Add_Dashed_Line(drawing As KCS_DrawingObjectData3D_v2, ByRef bounds As Rect3D, first As cSTR_Point, last As cSTR_Point, layer As ENUM_DrawingObjectLayer, objectIndex As Integer, textHeight As Decimal, dashLength As Decimal, gapLength As Decimal)
        Dim direction As New Vector3D(CDbl(last.X - first.X), CDbl(last.Y - first.Y), CDbl(last.Z - first.Z))
        Dim length As Decimal = CDec(direction.Length)
        If length <= 0D Then Return
        Dim distance As Decimal = 0D
        While distance < length
            Dim endDistance As Decimal = Math.Min(length, distance + dashLength)
            Dim startRatio As Decimal = distance / length
            Dim endRatio As Decimal = endDistance / length
            Dim startPoint As New cSTR_Point(first.X + (last.X - first.X) * startRatio, first.Y + (last.Y - first.Y) * startRatio, first.Z + (last.Z - first.Z) * startRatio)
            Dim endPoint As New cSTR_Point(first.X + (last.X - first.X) * endRatio, first.Y + (last.Y - first.Y) * endRatio, first.Z + (last.Z - first.Z) * endRatio)
            Try_Build_Ex_Add_Line(drawing, bounds, startPoint, endPoint, layer, objectIndex, textHeight)
            distance += dashLength + gapLength
        End While
    End Sub

    ''' <summary>Thêm đoạn trục hoặc đường chỉ giao bằng primitive 3D hiện có, không chọn được; giới hạn bao tính cả bề dày để Zoom Extents không cắt nét.</summary>
    Private Shared Sub Try_Build_Ex_Add_Line(drawing As KCS_DrawingObjectData3D_v2, ByRef bounds As Rect3D, first As cSTR_Point, last As cSTR_Point, layer As ENUM_DrawingObjectLayer, objectIndex As Integer, textHeight As Decimal)
        Dim line As New cSTR_DrawingLine_3D()
        line.id = -objectIndex - 1
        line.layer = layer
        line.start_point = first
        line.end_point = last
        line.ThickNess = Math.Max(1D, 0.04D * textHeight)
        line.is_ForSelectObject = False
        drawing.Add(line)
        For Each point In New cSTR_Point() {first, last}
            bounds.Union(New Point3D(point.X - line.ThickNess, point.Y - line.ThickNess, point.Z - line.ThickNess))
            bounds.Union(New Point3D(point.X + line.ThickNess, point.Y + line.ThickNess, point.Z + line.ThickNess))
        Next
    End Sub
End Class
