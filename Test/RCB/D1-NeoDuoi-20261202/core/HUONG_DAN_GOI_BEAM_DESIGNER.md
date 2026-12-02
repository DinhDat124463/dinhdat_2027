# Hướng dẫn gọi Beam Designer từ dự án khác

Tài liệu dành cho lập trình viên tích hợp cửa sổ Thiết kế dầm của `kcs_rcb_core` vào ứng dụng khác. Designer nhận dữ liệu một dầm, chỉnh sửa trên bản sao và trả kết quả; ứng dụng gọi tự thêm hoặc cập nhật dầm trong dự án của mình.

Cập nhật ngày 25/11/2026 theo workspace 2027. Đã bổ sung điểm gọi công khai nhận một dầm, build Debug Core/App/ODA thành công và đạt 59 kiểm tra bằng chương trình WPF độc lập chạy ẩn. Bộ kiểm tra có Hoàn thành, Hủy, mở lại dầm, giữ nguồn/cấu hình và khôi phục trạng thái; chưa tích hợp vào một sản phẩm bên ngoài cụ thể hoặc kiểm thử DWG native.

## 1. Class nào chứa thông số dầm

Các kiểu RCB dưới đây nằm trong `kcs_rcb_core.clsSYS_VAR`. Có thể import namespace `kcs_rcb_core` và class `kcs_rcb_core.clsSYS_VAR` khi viết VB.NET.

| Class | Vai trò | Nơi sử dụng |
| --- | --- | --- |
| `cSTR_Beam` | Bao ngoài một dầm: ID, tên, số lượng cấu kiện và model | Đối tượng truyền vào Designer và nhận lại qua `ResultBeam` |
| `cSTR_RCB_INFO` | Toàn bộ thông số hình học và cốt thép của một tuyến dầm | `cSTR_Beam.Model` |
| `cSTR_RCB_BEAM` | Một nhịp trong tuyến dầm | `Model.List_Beam` |
| `cSTR_RCB_SUPPORT` | Một gối | `Model.List_Support` |
| `cSTR_RCB_Section_Info` | Kích thước và độ lệch tiết diện | `span.Section`, `support.section` |
| `cSTR_Beam_Bar_Info` | Một nhóm thép dọc cùng thông tin bố trí và hai đầu thanh | `Model.Design` |
| `cSTR_Beam_Bar_Node` | Vị trí và thông số neo của đầu thanh | `bar.SNode`, `bar.ENode` |
| `cSTR_RCB_Stirrup_Zone` | Một vùng bố trí đai | `span.StirrupZones` |
| `kcs_common.clsSYS_TYPE.cSTR_BAR_INFO` | Số thanh, đường kính và bước thép | `bar.Info`, `zone.Info` |

```text
cSTR_Beam
├── id, Name, Quantity
└── Model : cSTR_RCB_INFO
    ├── List_Beam    : danh sách nhịp
    ├── List_Support : danh sách gối
    └── Design       : danh sách nhóm thép dọc
```

`cSTR_Beam.Quantity` là số lượng cấu kiện giống nhau. `Model.Design(i).Info.N` là số thanh của một nhóm thép. `Model.Design.Count` là số nhóm khai báo, không phải tổng số thanh vật lý sau chia.

## 2. Thông số cần chuẩn bị hoặc cập nhật

### Thông tin bao ngoài của dầm

| Property | Kiểu | Ý nghĩa và yêu cầu |
| --- | --- | --- |
| `id` | `Integer` | Định danh dầm; Designer giữ giá trị được truyền vào. Ứng dụng gọi quản lý ánh xạ với ID riêng của mình |
| `Name` | `String` | Tên dầm; khi Hoàn thành phải khác rỗng |
| `Quantity` | `Integer` | Số lượng cấu kiện giống nhau, phải lớn hơn 0; mặc định của class là 1 |
| `Model` | `cSTR_RCB_INFO` | Dữ liệu hình học và cốt thép của tuyến dầm; phải có model hợp lệ trước khi sử dụng editor |

Không cần tạo `cSTR_Project`, `cSTR_Floor`, MainWindow của RCB hoặc file dự án RCB để truyền một dầm vào Designer.

### Thông số của toàn tuyến dầm

| Property trong `Model` | Nội dung | Cách sử dụng |
| --- | --- | --- |
| `List_Beam` | Các nhịp theo thứ tự từ trái sang phải | Ít nhất một nhịp; mỗi phần tử là `cSTR_RCB_BEAM` |
| `SoNhip` | Số nhịp | Đồng bộ với `List_Beam.Count`; chỉ đổi `SoNhip` không tạo hoặc xóa nhịp |
| `List_Support` | Các gối theo thứ tự tuyến | Bộ kiểm tra hiện có yêu cầu số gối bằng số nhịp cộng một |
| `Design` | Các nhóm thép dọc | Khai báo số lượng, đường kính, lớp/vị trí và phạm vi của từng nhóm |
| `BarCapacity` | Kiểu bố trí/sức chứa thép chung | Dùng giá trị của `ENUM_Beam_BarCapacity`; không thay cho `Info.N` |
| `Level` | Danh sách chuỗi nhãn cao độ | Giữ định dạng nhãn của model, ví dụ `+3.600`; không coi đây là chiều dài mm |
| `LevelLabelOffset` | Độ lệch cộng vào nhãn cao độ | Đơn vị mét; khác đơn vị của cao độ hình học từng nhịp |
| `LabelAxit` | Tên trục tương ứng các gối | Đồng bộ khi thay danh sách gối |
| `SectionAxisLabel` | Tên trục định vị mặt cắt ngang | Có thể để trống |
| `IsFoundationBeam`, `IsRoofBeam` | Loại dầm móng hoặc dầm mái | Giữ đúng loại của nguồn; thay loại phải đi qua nghiệp vụ hiện có |

### Thông số của từng nhịp và gối

| Property | Ý nghĩa | Đơn vị hoặc kiểu |
| --- | --- | --- |
| `span.id` | Định danh nhịp trong model | `Integer`; phân biệt với vị trí trong danh sách |
| `span.Length` | Chiều dài hình học của nhịp, lớn hơn 0 | mm |
| `span.Section.B`, `span.Section.H` | Bề rộng, chiều cao tiết diện nhịp, lớn hơn 0 | mm |
| `span.Section.Dx`, `span.Section.Dy` | Độ lệch tiết diện theo hai phương | mm; không tự coi 0 là giá trị chưa nhập |
| `span.StartLevel`, `span.EndLevel` | Cao độ hình học tương đối hai đầu nhịp | mm; không thay bằng chuỗi nhãn `Level` |
| `span.Type_Beam` | Kiểu hình học nhịp | `ENUM_TYPE_NHANTHEP` |
| `span.List_Profile`, `span.RoofProfile` | Hình học nhấn hoặc hai mái nếu có | Giữ dữ liệu gốc khi hiệu chỉnh |
| `span.BarCapacity` | Ghi đè bố trí thép của nhịp | Nullable enum; thiếu thì dùng kiểu chung của tuyến |
| `span.StirrupSettings`, `span.StirrupZones` | Thiết lập và các vùng đai | Dùng cùng cơ chế sinh/kiểm tra đai của Core |
| `span.SectionStations` | Các vị trí lấy mặt cắt | Giữ vị trí hợp lệ trong nhịp |
| `span.SubPoints`, `span.Slab` | Dầm phụ/trụ và bản sàn liên quan | Giữ khi nhận lại model đã sửa |
| `support.id`, `support.type` | Định danh và loại gối | `Integer`, `ENUM_BeamSupportType` |
| `support.section` | Tiết diện gối, gồm `B`, `H`, `Dx`, `Dy` | mm; kiểm tra theo loại gối bằng Core |

Gán lại `Type_Beam` sang một loại khác có tác dụng tạo lại profile. Khi nạp dầm đã có hình học riêng, sử dụng luồng sao chép/phục hồi của Core, tránh gán lại kiểu sau khi đã chép profile.

### Thông số cốt thép

| Property | Ý nghĩa |
| --- | --- |
| `bar.id` | Định danh nhóm thép |
| `bar.Info.N` | Số thanh của nhóm, số nguyên lớn hơn 0 |
| `bar.Info.Fi` | Đường kính thép, mm, lớn hơn 0 |
| `bar.Layer_ID` | Lớp trên hoặc dưới, theo `ENUM_Beam_Bar_Layer` |
| `bar.Loc_ID` | Vị trí/nhóm cấu tạo theo `ENUM_Beam_Bar_Loc` |
| `bar.SNode`, `bar.ENode` | Đầu và cuối thanh, gồm vị trí và thông số neo |
| `node.ID` | Chỉ số gối theo thứ tự tuyến; không phải ID của dầm trong cơ sở dữ liệu ngoài |
| `node.IsSpanStation`, `node.SpanIndex`, `node.Distance` | Khai báo đầu thanh tại trạm trong nhịp; chỉ số nhịp bắt đầu từ 0, khoảng cách tính bằng mm |
| `node.StationOrigin` | Nguồn/mốc xác định trạm; giữ thông tin đã có, không tự suy lại từ khoảng cách |
| `node.AnchorByManual`, `node.L1_User`, `node.L2_User` | Neo nhập tay và kích thước neo tính bằng mm |
| `zone.StartDistance`, `zone.EndDistance` | Đầu/cuối vùng đai trong nhịp, mm |
| `zone.Info.Fi`, `zone.Info.A` | Đường kính và bước đai, mm |
| `zone.LegCount`, `zone.Type`, `zone.IsAdditional` | Số nhánh, loại đai và vùng bổ sung |

Với trạm trong nhịp, validator còn yêu cầu `SNode.ID = SNode.SpanIndex` và `ENode.ID = ENode.SpanIndex + 1`. Không chỉ gán `Distance` mà bỏ các trường xác định phạm vi.

Những dữ liệu chỉnh sửa chi tiết như `PieceInfos`, `PieceAnchors`, `HiddenPieces`, `RebarJoins` và vị trí/chiều ghi chú phải được giữ cùng model khi lưu lại. Không tái tạo kết quả chỉ từ số nhịp và số thanh vì sẽ làm mất các chỉnh sửa này.

## 3. Chuẩn bị dữ liệu bằng API hiện có

1. Nếu dự án đã lưu dầm theo model Core, dùng model đó làm đầu vào. Nếu dùng model riêng, chuyển đổi sang `cSTR_Beam` và `cSTR_RCB_INFO`, giữ rõ đơn vị, thứ tự nhịp/gối và ánh xạ ID.
2. Khi cần chỉnh trước khi mở, tạo bản sao bằng `clsRCB_Project.Clone_Model`. Hàm giữ luồng sao chép sâu, phục hồi profile và chuẩn hóa của Core.
3. Chuẩn bị đầy đủ các danh sách, tiết diện, chiều dài và nhóm thép thực tế. Khi thêm/bớt nhịp, cập nhật cả gối, trục, cao độ, phạm vi thép và các vị trí mặt cắt có liên quan.
4. Điểm gọi `Try_Edit_Beam` đã sao chép và kiểm tra model trước khi mở. Nếu tự gọi `clsFunc_RCB.Validate_Input`, hãy truyền bản sao vì validator có thể bổ sung danh sách còn thiếu; nhận lỗi qua `Errors`. Kiểm tra đầu vào không thay cho toàn bộ kiểm tra khi Designer xác nhận/render.
5. `clsFunc_RCB.Normalize_Input` có sửa model được truyền vào, bao gồm bổ sung danh sách, đồng bộ `SoNhip` và chiều cao console. Chỉ gọi trên dữ liệu chuẩn bị/bản sao khi không muốn sửa nguồn.

`clsRCB_Project.Create_Default_Model(settings)` đã có, nhưng hiện tạo một mẫu cố định bốn nhịp, mỗi nhịp dài 5000 mm, tiết diện 300 × 500 mm, năm gối và các nhóm thép chủ mặc định. Đây không phải API nhận số nhịp tùy ý. Không dùng các kích thước/cốt thép mẫu như dữ liệu thiết kế đã được xác nhận cho dự án ngoài.

## 4. Cách mở Designer

Điểm gọi công khai dành cho dự án khác là `clsRCB_EditService.Try_Edit_Beam`. Chỉ cần truyền một `cSTR_Beam`, biến nhận kết quả và danh sách lỗi; `owner` và `settings` là tùy chọn.

```vb
Public Shared Function Try_Edit_Beam(input As cSTR_Beam,
                                     ByRef result As cSTR_Beam,
                                     ByRef msg_error As List(Of String),
                                     Optional owner As Window = Nothing,
                                     Optional settings As cSTR_Config_Settings = Nothing) As Boolean
```

| Tham số | Ý nghĩa |
| --- | --- |
| `input` | Một dầm đầy đủ; `Model` chứa các nhịp, gối, hình học và cốt thép |
| `result` | Dầm đã xác nhận; được đặt về `Nothing` trước mỗi lượt và giữ `Nothing` nếu hủy/lỗi |
| `msg_error` | Được khởi tạo nếu đang `Nothing`, xóa lỗi cũ trước mỗi lượt; service không tự hiển thị thông báo |
| `owner` | Window sở hữu tùy chọn, phải cùng luồng UI; bỏ trống nếu không có Window WPF sở hữu phù hợp |
| `settings` | Cấu hình đầu vào tùy chọn; bỏ trống dùng `cSTR_Config_Settings.Set_Default()` trên đối tượng mới |

| Kết quả hàm | `result` | `msg_error` | Ý nghĩa |
| --- | --- | --- | --- |
| `True` | Dầm đã sửa | Rỗng | Người dùng đã bấm Hoàn thành |
| `False` | `Nothing` | Rỗng | Người dùng Hủy hoặc đóng cửa sổ chưa xác nhận |
| `False` | `Nothing` | Có nội dung | Dữ liệu đầu vào, luồng gọi, khởi tạo hoặc kết thúc phiên bị lỗi |

Hàm sao chép và kiểm tra model trước khi mở, gọi Designer hiện có với tầng trống và không bật lưu phiên CAD. Dữ liệu thiếu model, số nhịp/gối không hợp lệ hoặc thông số thép sai được trả qua `msg_error`; không tự sinh kích thước dầm thay cho dữ liệu còn thiếu. Các bước bổ sung dữ liệu phụ mặc định của editor tiếp tục dùng nghiệp vụ hiện có.

Ví dụ dưới đây là phần gọi trong một Window WPF, trên luồng UI STA. Biến `seed` đã chứa dầm hợp lệ. Mã lưu vào dự án riêng thuộc ứng dụng gọi.

```vb
Imports kcs_rcb_core
Imports kcs_rcb_core.clsSYS_VAR

' seed As cSTR_Beam đã được chuẩn bị trước.
Dim editedBeam As cSTR_Beam = Nothing
Dim msg_error As New List(Of String)()

If clsRCB_EditService.Try_Edit_Beam(seed, editedBeam, msg_error, owner:=Me) Then
    ' editedBeam.Name, Quantity và Model chứa kết quả đã xác nhận.
    ' Ứng dụng gọi thêm hoặc cập nhật dầm trong dữ liệu dự án của mình tại đây.
ElseIf msg_error.Count > 0 Then
    ' View của ứng dụng gọi hiển thị String.Join(Environment.NewLine, msg_error).
Else
    ' Người dùng Hủy hoặc đóng cửa sổ: giữ nguyên dữ liệu dự án.
End If
```

Muốn dùng cấu hình riêng, chuẩn bị `cSTR_Config_Settings` rồi truyền `settings:=editorSettings`. Hàm và Designer không sửa cấu hình hoặc dầm nguồn của caller. Không cần tự đóng Designer hay tự chụp/khôi phục trạng thái render khi dùng điểm gọi này.

Trong file VB thực tế, `Imports` đặt ở đầu file; phần gọi đặt trong handler/hàm của View. Kiểm thử đã biên dịch và gọi API từ một chương trình WPF độc lập, không nạp executable App hoặc DLL ODA.

### Cách mở trực tiếp đang dùng trong App và ODA

Constructor `New vRCB_BeamDesigner(seed As cSTR_Beam)` và các overload nhận `floorId`, `settings`, `cadSessionFile`, `noteSettingsFile`, cache vẫn giữ nguyên. App/ODA tiếp tục dùng cách gọi hiện có để giữ tầng, cache, phiên CAD và kết quả bản vẽ.

Với constructor trực tiếp, caller tự gọi `ShowDialog()`, đọc `ResultBeam` khi xác nhận và đóng cửa sổ trong `Finally`. Có thể gán `ExistingBeamNames` để kiểm tra tên trùng trong phạm vi caller; loại tên dầm đang sửa khỏi danh sách. Các tùy chọn này không được tự suy từ dự án bên ngoài.

Không truyền `cadSessionFile` nếu chỉ muốn nhận dữ liệu; đường dẫn này bật lưu phiên CAD, kể cả khi đóng mà chưa Hoàn thành. Điểm gọi `Try_Edit_Beam` không truyền đường dẫn này.

## 5. Nhận kết quả và lưu vào dự án khác

Với `Try_Edit_Beam`, chỉ lưu khi hàm trả `True`; dầm nằm trong biến `result`. Với constructor trực tiếp, nhận khi `ShowDialog() = True` và `ResultBeam IsNot Nothing`. Bấm Hủy hoặc đóng chưa xác nhận không áp dụng bản nháp vào dầm nguồn. Bảng dưới liệt kê các property của View; hàm gọi gọn chỉ trả dầm, không trả riêng cấu hình hoặc bản vẽ.

| Kết quả | Nội dung | Khi cần dùng |
| --- | --- | --- |
| `ResultBeam` | `id`, `Name`, `Quantity` và `Model` của dầm đã xác nhận | Đầu ra chính để thêm/sửa dầm của dự án ngoài |
| `ResultDrawing` | Kết quả dựng đã kiểm tra tại lần xác nhận | Nếu bên gọi cần dùng lại hình đã duyệt |
| `ResultRebarLength` | Bản sao thiết lập chiều dài thép của phiên | Nếu cần lưu cùng thiết lập đã chỉnh trong editor |
| `Editor_Settings` | Bản sao cấu hình editor | Nếu dự án gọi cần giữ cấu hình của phiên chỉnh sửa |

Ví dụ: dự án ngoài quản lý D1 tại tầng 2. Người dùng đổi thép trong Designer từ 3 thanh sang 4 thanh. Ứng dụng nhận lại model đã sửa và cập nhật D1; quan hệ D1 thuộc tầng 2 vẫn do ứng dụng đó giữ.

- Khi thêm mới, ứng dụng gọi cấp ID hoặc ánh xạ ID, chọn vị trí lưu và thêm model vào dữ liệu của mình.
- Khi sửa, cập nhật `Name`, `Quantity` và toàn bộ `Model` đã xác nhận; giữ quan hệ với dự án/tầng/đối tượng của ứng dụng gọi.
- `ResultBeam` được tạo mới và hiện chỉ gán bốn trường `id`, `Name`, `Quantity`, `Model`. Không mặc định đây là bản sao đầy đủ của wrapper đầu vào.
- Các trường wrapper như `SavedDrawing`, `Schedule`, thông tin khung chia và tỷ lệ khung không được chép vào `ResultBeam` trong bước xác nhận này. Nếu ứng dụng có sử dụng, giữ riêng dữ liệu quản lý cần thiết và làm mất hiệu lực hoặc dựng lại dữ liệu phát sinh đã cũ.
- Nếu dự án ngoài có model riêng, bộ chuyển đổi đầu ra phải giữ được các dữ liệu Designer cho phép chỉnh. Một lựa chọn là lưu cả model Core cùng đối tượng của ứng dụng để có thể mở lại đủ thông tin.
- Designer không tự ghi kết quả vào cơ sở dữ liệu hoặc file dự án của ứng dụng gọi.

## 6. Điều kiện tích hợp và giới hạn hiện tại

- Core hiện là thư viện WPF trên .NET Framework 4.8. Ứng dụng gọi cần môi trường .NET/WPF tương thích, luồng UI STA và đầy đủ DLL/tài nguyên phụ thuộc theo project hiện hành.
- Mở editor trực tiếp từ ứng dụng WPF không yêu cầu tham chiếu executable `kcs_rcb_app` hoặc DLL `kcs_rcb_oda`. Nhánh thao tác CAD cần contract và cách mở cửa sổ của Host riêng.
- Khi dùng `Try_Edit_Beam` và bỏ `settings`, hàm tạo cấu hình mặc định mới, không lấy cấu hình toàn cục của RCB đang mở. Constructor trực tiếp vẫn giữ hành vi cũ: thiếu `settings` thì lấy bản sao cấu hình dùng chung hiện hành.
- Designer còn sử dụng trạng thái render dùng chung và cơ chế chụp/khôi phục khi đóng. Tài liệu này không cam kết mở nhiều phiên Designer đồng thời độc lập.
- Tệp ghi nhớ kích thước cửa sổ và cấu hình/ghi chú vẫn theo cơ chế hiện có của Core. Việc không lưu file dự án của caller không có nghĩa editor không dùng tệp cấu hình.
- Bộ kiểm tra có quy tắc riêng cho gối đầu, console, hình học nhấn/xiên, phạm vi thép, đai và sức chứa. Dùng API của Core; không coi các bảng tham số ở trên là bản thay thế toàn bộ validator.
- API gọi gọn `Try_Edit_Beam` đã có, nhận đúng một dầm theo model Core. Caller vẫn cung cấp hình học và cốt thép có ý nghĩa; chỉ có số nhịp/số thanh thì chưa đủ để tự suy ra chiều dài, tiết diện, gối hoặc đường kính.

## 7. Nguồn đối chiếu và cách cập nhật tài liệu

| Nội dung | Nguồn trong Core |
| --- | --- |
| Model dầm, nhịp, gối, thép và kiểu dữ liệu | [Core/clsSYS_VAR.vb](Core/clsSYS_VAR.vb) |
| Điểm gọi công khai cho ứng dụng khác | [Services/clsRCB_EditService.Designer.vb](Services/clsRCB_EditService.Designer.vb) |
| Constructor và nút Hoàn thành | [Views/RCB/vRCB_BeamDesigner.xaml.vb](Views/RCB/vRCB_BeamDesigner.xaml.vb) |
| Bản sao, kiểm tra tên/số lượng, kết quả và khôi phục trạng thái | [Views/RCB/vRCB_BeamDesigner.Editor.vb](Views/RCB/vRCB_BeamDesigner.Editor.vb) |
| Cấu hình trả về và lưu phiên CAD | [Views/RCB/vRCB_BeamDesigner.Session.vb](Views/RCB/vRCB_BeamDesigner.Session.vb) |
| Tạo mẫu bốn nhịp | [Services/clsRCB_Project.Designer.vb](Services/clsRCB_Project.Designer.vb) |
| Sao chép model và phục hồi profile | [Services/clsRCB_Project.vb](Services/clsRCB_Project.vb) |
| Kiểm tra và chuẩn hóa model | [Core/clsFunc_RCB.vb](Core/clsFunc_RCB.vb) |
| Tham chiếu runtime và thư viện | [kcs_rcb_core.vbproj](kcs_rcb_core.vbproj) |

`cSTR_BAR_INFO` nằm trong `common/kcs_common/clsSYS_TYPE.vb` của workspace hiện hành. Tài liệu thao tác người dùng nằm trong danh mục chức năng của App; tài liệu này là hướng dẫn tích hợp kỹ thuật, không đưa nguyên nội dung vào nguồn Hỏi đáp cho người dùng phần mềm.

Khi thay chữ ký Designer, model hoặc quy tắc nhận kết quả, cập nhật bảng tham số, ví dụ và giới hạn trong cùng lần thay đổi. Chỉ ghi khả năng gọi từ Host/ứng dụng ngoài là đã kiểm chứng sau khi thực sự chạy luồng nhận, sửa, Hoàn thành, Hủy và mở lại dữ liệu ở môi trường đó.
