Imports System.Windows.Media.Media3D
Imports System.Windows.Media
Imports HelixToolkit.Wpf
Imports kcs_common_helix3D_v2
Imports kcs_common_helix3D_v2.clsSYS_TYPE
Imports kcs_rcb_core.clsSYS_VAR

''' <summary>Khung xem bê tông và thép dọc 3D sử dụng control Helix chung, hai độ đậm độc lập và camera riêng với bản vẽ 2D.</summary>
Public Class ucRCB_Concrete3D
    ''' <summary>Dữ liệu các mặt bê tông gần nhất, chỉ phục vụ hiển thị.</summary>
    Private _drawing As KCS_DrawingObjectData3D_v2
    ''' <summary>Giới hạn không gian tính trực tiếp từ các mặt để không phụ thuộc Get_Bounds chưa hỗ trợ polygon của thư viện.</summary>
    Private _bounds As Rect3D = Rect3D.Empty
    ''' <summary>Yêu cầu Zoom Extents mỗi lần mở View 3D; chỉ xóa sau khi đã fit với kích thước viewport hợp lệ.</summary>
    Private _fitPending As Boolean = True
    ''' <summary>Các đường thép vật lý tách rời của lượt render 2D đang hiển thị.</summary>
    Private _steel As New List(Of cSTR_RCB_Rebar3D)()
    ''' <summary>Màu khối thép được cấp bởi caller, độc lập với độ đậm trên bảng điều khiển.</summary>
    Private _steelColor As Color
    ''' <summary>Visual thép của riêng khung này để cập nhật material mà không thay mesh hoặc nhầm với bê tông/trục.</summary>
    Private ReadOnly _steelVisuals As New List(Of KCS_ModelVisual3D)()
    ''' <summary>Khóa đường thép và màu của mesh gần nhất; chỉ giữ một bộ cache trong khung, không lưu vào dự án.</summary>
    Private _steelVisualKey As String = String.Empty
    ''' <summary>Gộp các thuộc tính camera thay đổi trong cùng một thao tác Helix; chỉ bảo vệ sau khi Position/LookDirection đã cập nhật đủ.</summary>
    Private _cameraChangePending As Boolean
    ''' <summary>Chặn sự kiện lồng nhau khi lùi camera và cập nhật khoảng cắt, không dựng lại cảnh.</summary>
    Private _isProtectingCamera As Boolean

    ''' <summary>Khởi tạo khung, ẩn khối chọn hướng ViewCube và dùng gesture camera từ thư viện Helix chung; chưa dựng hình khi View 3D còn ẩn.</summary>
    Public Sub New()
        InitializeComponent()
        Dim viewport = TryCast(concreteViewport.FindName("HelixView"), HelixViewport3D)
        If viewport IsNot Nothing Then viewport.ShowViewCube = False
    End Sub

    ''' <summary>Nhận mặt bê tông mới; mỗi yêu cầu mở khung được fit sau layout, cập nhật dầm đang mở giữ camera.</summary>
    Public Sub Show_Concrete(drawing As KCS_DrawingObjectData3D_v2, bounds As Rect3D, fit As Boolean)
        Show_Model(drawing, bounds, fit, New List(Of cSTR_RCB_Rebar3D)(), Colors.LimeGreen)
    End Sub

    ''' <summary>Nhận cùng lượt hình bê tông và thép dọc; chỉ đổi đầu ra hiển thị, giữ camera khi cập nhật và fit mỗi lần mở khung.</summary>
    Public Sub Show_Model(drawing As KCS_DrawingObjectData3D_v2, bounds As Rect3D, fit As Boolean, steel As List(Of cSTR_RCB_Rebar3D), steelColor As Color)
        _drawing = drawing
        _bounds = bounds
        _steel = steel
        If _steel Is Nothing Then _steel = New List(Of cSTR_RCB_Rebar3D)()
        _steelColor = steelColor
        For Each bar As cSTR_RCB_Rebar3D In _steel
            Dim radius As Double = CDbl(bar.Info.Fi) / 2D
            For Each point In bar.Points
                _bounds.Union(New Rect3D(CDbl(point.X) - radius, CDbl(point.Y) - radius, CDbl(point.Z) - radius, 2D * radius, 2D * radius, 2D * radius))
            Next
        Next
        _fitPending = _fitPending OrElse fit
        If IsLoaded Then
            If _fitPending Then
                Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, New Action(AddressOf Show_Concrete_Ex_Draw))
            Else
                Show_Concrete_Ex_Draw()
            End If
        End If
    End Sub

    ''' <summary>Đợi control Helix hoàn tất Loaded và layout trước khi dựng, để Zoom Extents dùng kích thước viewport thực.</summary>
    Private Sub ucRCB_Concrete3D_Loaded(sender As Object, e As RoutedEventArgs)
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Loaded, New Action(AddressOf Show_Concrete_Ex_Draw))
    End Sub

    ''' <summary>Chặn thao tác chọn đối tượng bằng chuột trái; vẫn giữ camera xoay và thu/phóng của Helix.</summary>
    Private Sub concreteViewport_PreviewMouseLeftButtonDown(sender As Object, e As MouseButtonEventArgs)
        e.Handled = True
    End Sub

    ''' <summary>Chuột giữa hai lần không kèm phím bổ trợ sẽ fit theo góc nhìn hiện tại; giữ Shift và chuột giữa cho xoay 3D.</summary>
    Private Sub concreteViewport_PreviewMouseDown(sender As Object, e As MouseButtonEventArgs)
        If e.ChangedButton <> MouseButton.Middle OrElse e.ClickCount <> 2 Then Return
        If Keyboard.Modifiers <> ModifierKeys.None Then Return
        e.Handled = True
        Dim viewport As HelixViewport3D = TryCast(concreteViewport.FindName("HelixView"), HelixViewport3D)
        If viewport Is Nothing Then Return
        Show_Concrete_Ex_Fit(viewport, False)
    End Sub

    ''' <summary>Nạp bê tông/trục bằng Helix hiện có; dùng cache mesh thép, gom đai thành khối nhỏ qua bộ dựng chung, đai dùng cam riêng để phân biệt thép dọc; mở dùng camera mặt R, fit giới hạn thật và chừa bảng độ đậm.</summary>
    Private Sub Show_Concrete_Ex_Draw()
        If _drawing Is Nothing OrElse _bounds.IsEmpty Then Return
        concreteViewport.Set_DrawingObjectData(_drawing)
        concreteViewport.Draw_Main(False)
        Dim viewport As HelixViewport3D = TryCast(concreteViewport.FindName("HelixView"), HelixViewport3D)
        If viewport Is Nothing Then Return
        RemoveHandler viewport.CameraChanged, AddressOf HelixView_CameraChanged
        AddHandler viewport.CameraChanged, AddressOf HelixView_CameraChanged
        ' Chỉ tắt gesture reset trên instance RCB; handler PreviewMouseDown thay bằng fit có khoảng lùi theo mô hình mm.
        viewport.ResetCameraGesture = New MouseGesture(MouseAction.None)
        Show_Concrete_Ex_Set_Material(viewport)
        ' Vẽ thép trước lớp bê tông trong suốt để mặt bê tông không ghi depth rồi che mất toàn bộ thép bên trong.
        Dim firstConcrete As KCS_ModelVisual3D = viewport.Children.OfType(Of KCS_ModelVisual3D)().FirstOrDefault(Function(item) TypeOf item.Content Is Model3DGroup)
        Dim steelInsertIndex As Integer = viewport.Children.Count
        If firstConcrete IsNot Nothing Then steelInsertIndex = viewport.Children.IndexOf(firstConcrete)
        Dim steelJson As String = Newtonsoft.Json.JsonConvert.SerializeObject(_steel)
        Dim steelKey As String = kcs_common.Helper_Func.md5(steelJson & _steelColor.ToString())
        If _steelVisualKey <> steelKey Then
            Dim candidate As New List(Of KCS_ModelVisual3D)()
            Dim stirrups As New List(Of cSTR_RCB_Rebar3D)()
            For Each bar As cSTR_RCB_Rebar3D In _steel
                If String.IsNullOrEmpty(bar.StirrupIdentity) Then
                    Dim barColor As Color = clsRCB_Rebar3D.Get_Bar_Color(bar, _steelColor)
                    candidate.Add(clsRCB_Rebar3D.Draw_Rebar_3D(bar.Points, bar.Info, barColor, bar.Identity))
                Else
                    stirrups.Add(bar)
                End If
            Next
            candidate.AddRange(clsRCB_Rebar3D.Draw_Stirrups_3D(stirrups, Colors.Orange))
            _steelVisuals.Clear()
            _steelVisuals.AddRange(candidate)
            _steelVisualKey = steelKey
        End If
        For Each visual As KCS_ModelVisual3D In _steelVisuals
            viewport.Children.Insert(steelInsertIndex, visual)
            steelInsertIndex += 1
        Next
        Show_Concrete_Ex_Set_Steel_Material()
        viewport.Children.Add(New DefaultLights())
        If Not _fitPending Then Return
        If Show_Concrete_Ex_Fit(viewport, True) Then _fitPending = False
    End Sub

    ''' <summary>Fit giới hạn bê tông/trục theo cơ sở camera, chừa bảng độ đậm và đặt camera ngoài toàn bộ khối; mở khung dùng mặt R, chuột giữa giữ góc nhìn.</summary>
    Private Function Show_Concrete_Ex_Fit(viewport As HelixViewport3D, resetDirection As Boolean) As Boolean
        If _bounds.IsEmpty Then Return False
        Dim viewportWidth As Double = viewport.Viewport.ActualWidth
        Dim viewportHeight As Double = viewport.Viewport.ActualHeight
        If viewportWidth <= 0 OrElse viewportHeight <= 0 Then Return False
        Dim forward As New Vector3D(0, 1, 0)
        Dim up As New Vector3D(0, 0, 1)
        Dim currentCamera As ProjectionCamera = TryCast(viewport.Camera, ProjectionCamera)
        If Not resetDirection AndAlso currentCamera IsNot Nothing Then
            If currentCamera.LookDirection.Length > 0 Then forward = currentCamera.LookDirection
            If currentCamera.UpDirection.Length > 0 Then up = currentCamera.UpDirection
        End If
        forward.Normalize()
        Dim right As Vector3D = Vector3D.CrossProduct(forward, up)
        If right.Length < 0.000001D Then
            up = New Vector3D(0, 0, 1)
            If Math.Abs(forward.Z) > 0.99D Then up = New Vector3D(0, 1, 0)
            right = Vector3D.CrossProduct(forward, up)
        End If
        right.Normalize()
        up = Vector3D.CrossProduct(right, forward)
        up.Normalize()

        Dim optionsWidth As Double = displayOptions.ActualWidth + displayOptions.Margin.Left + displayOptions.Margin.Right + 12D
        Dim availableWidth As Double = Math.Max(1D, viewportWidth - optionsWidth)
        Dim projectedWidth As Double = Math.Abs(right.X) * _bounds.SizeX + Math.Abs(right.Y) * _bounds.SizeY + Math.Abs(right.Z) * _bounds.SizeZ
        Dim projectedHeight As Double = Math.Abs(up.X) * _bounds.SizeX + Math.Abs(up.Y) * _bounds.SizeY + Math.Abs(up.Z) * _bounds.SizeZ
        Dim widthToFit As Double = projectedWidth * viewportWidth / availableWidth
        Dim heightToFit As Double = projectedHeight * viewportWidth / viewportHeight
        Dim frameWidth As Double = Math.Max(widthToFit, heightToFit) * 1.08D
        If frameWidth <= 0 Then Return False

        Dim camera As New OrthographicCamera()
        camera.UpDirection = up
        camera.Width = frameWidth
        viewport.ModelUpDirection = New Vector3D(0, 0, 1)
        If viewport.CameraController IsNot Nothing Then viewport.CameraController.StopSpin()
        viewport.Camera = camera
        Dim rightPanelOffset As Double = frameWidth * (viewportWidth - availableWidth) / viewportWidth / 2D
        Dim center As Point3D = _bounds.GetCenter() + right * rightPanelOffset
        Dim modelSize As Double = _bounds.SizeX + _bounds.SizeY + _bounds.SizeZ
        Dim cameraDistance As Double = Math.Max(1000D, modelSize)
        camera.FarPlaneDistance = cameraDistance + 2D * Math.Max(1D, modelSize)
        CameraHelper.LookAt(camera, center, forward * cameraDistance, 0)
        Return True
    End Function

    ''' <summary>Đợi Helix hoàn tất một bước zoom/pan/xoay trước khi kiểm tra mặt phẳng cắt; giữ nguyên xử lý chuột và quán tính của thư viện chung.</summary>
    Private Sub HelixView_CameraChanged(sender As Object, e As RoutedEventArgs)
        If _isProtectingCamera OrElse _cameraChangePending OrElse _bounds.IsEmpty Then Return
        Dim viewport As HelixViewport3D = TryCast(sender, HelixViewport3D)
        If viewport Is Nothing Then Return
        _cameraChangePending = True
        Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Render, New Action(
            Sub()
                _cameraChangePending = False
                Show_Concrete_Ex_Keep_Camera_Outside(viewport)
            End Sub))
    End Sub

    ''' <summary>Giữ toàn bộ bê tông/trục/thép trước mặt phẳng gần khi zoom sâu; chỉ lùi camera song song tia nhìn, bảo toàn Width, điểm đích, hướng và phép chiếu màn hình, rồi cập nhật mặt phẳng xa theo giới hạn thật.</summary>
    Private Sub Show_Concrete_Ex_Keep_Camera_Outside(viewport As HelixViewport3D)
        If _isProtectingCamera OrElse _bounds.IsEmpty Then Return
        Dim camera As OrthographicCamera = TryCast(viewport.Camera, OrthographicCamera)
        If camera Is Nothing OrElse camera.LookDirection.Length <= 0D Then Return
        Dim forward As Vector3D = camera.LookDirection
        forward.Normalize()
        Dim centerOffset As Vector3D = _bounds.GetCenter() - camera.Position
        Dim centerDepth As Double = Vector3D.DotProduct(centerOffset, forward)
        Dim halfDepth As Double = (Math.Abs(forward.X) * _bounds.SizeX + Math.Abs(forward.Y) * _bounds.SizeY + Math.Abs(forward.Z) * _bounds.SizeZ) / 2D
        Dim modelSize As Double = _bounds.SizeX + _bounds.SizeY + _bounds.SizeZ
        Dim margin As Double = Math.Max(1D, modelSize * 0.001D)
        Dim nearestDepth As Double = centerDepth - halfDepth
        Dim retreat As Double = Math.Max(0D, camera.NearPlaneDistance + margin - nearestDepth)
        Dim farPlane As Double = centerDepth + halfDepth + retreat + margin
        _isProtectingCamera = True
        Try
            If retreat > 0.000001D Then
                Dim target As Point3D = camera.Position + camera.LookDirection
                Dim position As Point3D = camera.Position - forward * retreat
                camera.Position = position
                camera.LookDirection = target - position
            End If
            If Math.Abs(camera.FarPlaneDistance - farPlane) > 0.000001D Then camera.FarPlaneDistance = farPlane
        Finally
            _isProtectingCamera = False
        End Try
    End Sub

    ''' <summary>Áp dụng độ đậm ngay khi kéo; không dựng lại geometry, thêm đèn hoặc thay camera và dữ liệu nguồn.</summary>
    Private Sub displayOptions_OpacityChanged(sender As Object, e As EventArgs)
        If concreteViewport Is Nothing OrElse displayOptions Is Nothing OrElse _drawing Is Nothing Then Return
        Dim viewport As HelixViewport3D = TryCast(concreteViewport.FindName("HelixView"), HelixViewport3D)
        If viewport Is Nothing Then Return
        Show_Concrete_Ex_Set_Material(viewport)
        Show_Concrete_Ex_Set_Steel_Material()
    End Sub

    ''' <summary>Đổi riêng độ đậm thép trên các visual đã dựng, giữ nguyên màu gốc, mesh, camera, bê tông và trục.</summary>
    Private Sub Show_Concrete_Ex_Set_Steel_Material()
        For Each visual As KCS_ModelVisual3D In _steelVisuals
            Dim geometry As GeometryModel3D = DirectCast(visual.Content, GeometryModel3D)
            Dim source As MaterialGroup = DirectCast(geometry.Material, MaterialGroup)
            For Each diffuse As DiffuseMaterial In source.Children.OfType(Of DiffuseMaterial)()
                diffuse.Brush.Opacity = displayOptions.SteelOpacity
            Next
            For Each ambient As EmissiveMaterial In source.Children.OfType(Of EmissiveMaterial)()
                ambient.Brush.Opacity = 0.3D * displayOptions.SteelOpacity
            Next
        Next
    End Sub

    ''' <summary>Thay độ đặc material của riêng các nhóm bê tông từ thanh kéo; giữ nguyên màu, ánh sáng tương đối, trục, hình học và mặt nguồn.</summary>
    Private Sub Show_Concrete_Ex_Set_Material(viewport As HelixViewport3D)
        Dim concreteOpacity As Double = displayOptions.ConcreteOpacity
        Dim groupCount As Integer = _drawing.OfType(Of cSTR_DrawingPolygon_3D)().Select(Function(item) item.group_index).Distinct().Count()
        Dim groupVisuals = viewport.Children.OfType(Of KCS_ModelVisual3D)().Where(Function(item) TypeOf item.Content Is Model3DGroup).ToList()
        ' Helix chung thêm các nhóm polygon sau trục/lưới; các nhóm này chưa mang Entity để lọc theo layer.
        Dim concreteVisuals = groupVisuals.Skip(Math.Max(0, groupVisuals.Count - groupCount))
        For Each visual As KCS_ModelVisual3D In concreteVisuals
            Dim source As Model3DGroup = TryCast(visual.Content, Model3DGroup)
            If source Is Nothing Then Continue For
            Dim display As New Model3DGroup()
            display.Transform = source.Transform
            For Each child As Model3D In source.Children
                Dim geometry As GeometryModel3D = TryCast(child, GeometryModel3D)
                If geometry Is Nothing Then
                    display.Children.Add(child)
                    Continue For
                End If
                Dim materials As MaterialGroup = TryCast(geometry.Material, MaterialGroup)
                If materials Is Nothing Then
                    display.Children.Add(child)
                    Continue For
                End If
                Dim diffuse As DiffuseMaterial = materials.Children.OfType(Of DiffuseMaterial)().FirstOrDefault()
                If diffuse Is Nothing OrElse diffuse.Brush Is Nothing Then
                    display.Children.Add(child)
                    Continue For
                End If
                Dim brush As Brush = diffuse.Brush.Clone()
                brush.Opacity = concreteOpacity
                Dim material As New MaterialGroup()
                material.Children.Add(New DiffuseMaterial(brush))
                Dim ambientBrush As Brush = brush.Clone()
                ambientBrush.Opacity = 0.3D * concreteOpacity
                material.Children.Add(New EmissiveMaterial(ambientBrush))
                Dim displayGeometry As New GeometryModel3D(geometry.Geometry, material)
                displayGeometry.Transform = geometry.Transform
                displayGeometry.BackMaterial = material
                display.Children.Add(displayGeometry)
            Next
            visual.Content = display
        Next
    End Sub
End Class
