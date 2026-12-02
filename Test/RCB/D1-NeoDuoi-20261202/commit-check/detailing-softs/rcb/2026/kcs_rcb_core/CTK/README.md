# Render hình thanh CTK theo DWG

## API

Main hiển thị bảng tại DrawingVisual riêng qua icon bảng trên thanh công cụ trái, ngay trên bánh răng thiết lập. Không có ô tích hoặc điều khiển thống kê ở thanh dưới; bật icon đỏ, tắt icon trắng. Esc ẩn bảng và trả icon về trắng. `clsRCB_RebarSchedule.Try_Render_Floor` nối các dầm RCB của tầng với một header; tầng tạm một dầm dùng cùng API. Bảng không còn ghép vào preview bản vẽ chính. API sheet/CAD vẫn giữ cách dựng hiện có. Phạm vi dữ liệu là dầm RCB đầy đủ và chín mẫu đơn giản; bản ghi chỉ có mặt cắt RBS báo chưa có dữ liệu thống kê thanh dọc.

`kcs_rcb_core.CTK.clsCTK_Render.Try_Render(row, insertPoint, scale, result, msg_error)` nhận `KCS_CTK_FileService.cSTR_CTK_Info`, trả `KCS_DrawingObjectData` gồm nét, polyline và chữ DrawingVisual. `Try_Render_Block` cho phép chọn tên block `TK_*` tường minh.

- `insertPoint` là gốc block dòng số liệu, không phải góc trái trên của ô hình. Trong bảng đầy đủ, gốc X cách mép trái bảng `15 × scale`; Y nằm tại đáy dòng.
- Hình và điểm căn chữ giữ tọa độ danh nghĩa của DWG, chỉ dịch và nhân cùng tỷ lệ theo X/Y. Thay kích thước gia công không làm kéo giãn hình minh họa.
- Các tag `L1`…`L7`, `M`, `R`, `D`, `H` lấy từ đúng trường của `row`; `BUOC = L1`, `SV = SL` cho thép xoắn. Giá trị 0 để trống như bộ dựng CTK chung.
- `Type_ID` ánh xạ sang `TK_{Type_ID + 1}`; riêng Type 67 dùng `TK_67`. Type -1 dùng `TK_0`. `TK_0`/`TK_1` là ô hình tự do rỗng của DWG, không tự thay bằng hình thanh thẳng.
- Lỗi trả qua `msg_error`, được xóa đầu mỗi thao tác. Kết quả chỉ công bố khi thành công; không sửa dữ liệu thanh hoặc mẫu cache.

## ABV thép dọc dầm đầy đủ

Hình đứng dùng bước 25 mm mô hình ở 1:25, 30 mm ở 1:30 và 50 mm ở 1:50. Khoảng lùi từ biên bê tông là một bước cho I/M, hai bước cho K và ba bước cho K3.

Ở mặt đứng dầm đầy đủ, hai đầu nét đai chính và đai bổ sung lấy giao với tim thép dọc ngoài cùng tại trạm đai. Quy tắc áp dụng cả đai đầy đủ và đai tượng trưng. Phía thiếu giao điểm lấy biên bê tông sau khi trừ ABV hiển thị theo tỷ lệ.

Hình gia công dùng ABV phần thân hoặc phần móng trong `kcs_common`. Luồng neo lấy ABV thực để tính khoảng lùi các lớp và bước chuyển làn móc. Móc trên K/K3 khi tắt tính neo dừng cách đáy 2 × ABV như `RCB Net/molDraw.vb` (các nhánh quanh dòng 1358 và 1617). Cấp số, CTK và chiều dài cắt lấy hình gia công ở mọi tỷ lệ. Phép kiểm tra vướng đầu thép chống phình lấy cạnh thép dọc từ cùng hình gia công.

Ở hình thép tách rời, chân DIM bám nét trình bày. Trị số DIM móc và khoảng cách đầu thanh đến tim gối lấy từ đường gia công. Ghi chú tổng chiều dài dùng cùng dữ liệu hình thanh với CTK trước nối chồng.

Nhãn L trên làn chọn thép của Designer dùng `Get_Piece_Shape` và cùng phép tính chiều dài có nối chồng với cột L của bảng CTK RCB. D1 trong `123.json` cho 16.165 mm ở số hiệu 1 (15.525 mm gia công và 640 mm nối chồng), 5.420 mm ở số hiệu 2.

Kiểm tra bằng `Tests/Run-AnchorOverlapTests.ps1 -CoverOnly`, gồm dầm thường và dầm móng, ba tỷ lệ, bật/tắt quy tắc neo, khoảng lùi K/K3 ở hai đầu và dữ liệu CTK khi đổi tỷ lệ.

## Nhận diện hình thanh vật lý

`clsCTK_Shape` là lõi nội bộ dùng chung cho cấp số và bộ thu thống kê. Đã đối chiếu `RCB Net/molDraw.vb`: thống kê dầm đầy đủ tại khoảng dòng 8029–8150 giữ riêng thân/neo để chọn Type 1/5/8; các mẫu dầm xiên tại 10589–10599 dùng Type 16/17/5; dầm mái tại 11055–11060 dùng Type 23. Thư viện chung có kiểu CTK và công thức chiều dài, chưa có API nhận diện polyline tương ứng; chỉ bổ sung phần nhận diện tại core, không sửa thư viện chung.

- Bỏ điểm trùng và nút thẳng hàng cùng chiều; giữ đoạn quay ngược 180°. Dữ liệu đầu vào tính bằng mm và không bị sửa.
- Khớp lần lượt hướng ngang/đứng/xiên và dấu các góc gập của từng cạnh. Dung sai hướng là `10^-7`; không xem một đoạn xiên gần đứng là neo vuông. Góc xiên được lấy từ đường thực, không ép về 45°. Hình minh họa TK giữ nguyên tọa độ/góc nguồn DWG.
- L/U/Z vuông còn được kiểm tra bằng tích vô hướng và dấu tích có hướng khi thanh xoay so với trục bản vẽ. Với L nghiêng, thân là cạnh gần hướng ngang hơn; chỉ dùng độ dài để chuẩn hóa khi hai hướng tạo góc ngang bằng nhau và không có vai trò thân/neo phân biệt từ hướng.
- Cho phép đảo đầu và phản chiếu toàn thanh. L1/L2 của chữ L luôn theo vai trò neo/thân, kể cả neo dài hơn thân. Chỉ đổi hai đầu trong các đối xứng hợp lệ của mẫu; không sắp xếp tùy ý chiều dài các cạnh.
- Ngoài Type 1/5/8, nhận diện Type 16/17/20/21/23/24/27/33/36/37/38/39/44/45/46/47/49/52/54/60/61/62/63/64 (tổng 27 Type). Type 39 dùng cho hai hướng đặt Z vuông. Mỗi mẫu có ánh xạ từng cạnh sang tag L cụ thể; mẫu 21/27/33/37 kiểm tra cạnh lặp và điều kiện hướng/góc tương ứng bằng số thực trước khi làm tròn.
- Type 44/45 (TK_45/TK_46) có các tag chỉ đo một phần cạnh: lấy phần chênh lệch đúng theo DWG, không lấy toàn cạnh cho tag cộng dồn. Với TK_45, cạnh đứng dài là L2+L4 và cạnh ngang dài là L3+L5; với TK_46 lần lượt là L3+L5 và L4+L6. Các phần chênh lệch phải dương. Tổng chiều dài vẫn qua `cSTR_CTK_Info.Get_SicmaL` dùng chung.
- Ưu tiên hệ trục hiện hành để giữ vai trò thân/neo của code cũ. Nếu chưa khớp, dùng `cSTR_Line.Get_Anfa(False)` và `clsFunc_Math.Return_Doi_He_Toa_Do` của thư viện chung để kiểm tra trong các hệ trục theo cạnh. Không đổi điểm nguồn hoặc góc vật lý để ép khớp.
- Khóa cấp số chỉ gồm chuỗi chiều dài và góc uốn có dấu sau chuẩn hóa, bất biến khi tịnh tiến/xoay/đảo đầu/phản chiếu. Không đưa Type/tag trình bày vào khóa vì cùng hình xoay có thể dùng cách đặt block khác. Góc khóa làm tròn 9 chữ số thập phân rad, mịn hơn dung sai nhận diện. U/Z và các góc khác nhau không nhập chung chỉ vì cùng tổng dài.
- Cấp số và thống kê lấy đường vật lý qua cùng `Get_Piece_Points`; thống kê nhận Fi/N/Mark riêng của mảnh qua `Get_Piece_Shape`. Gộp dòng theo khóa vật lý khi có đường nguồn; dữ liệu CTK chuyên biệt không có đường nguồn vẫn so Type/toàn bộ tag. Nếu nhóm có hình tự do và một mẫu chuẩn hợp lệ cùng hình học, giữ mẫu chuẩn làm đại diện.
- Đường không khớp các mẫu đường gãy đã xác minh giữ Type 0 và tổng chiều dài thực; không đoán một block gần giống. Nhánh hình tự do dùng cùng tỷ lệ X/Y để giữ góc và tỷ lệ cạnh, nét cyan và chữ kích thước vàng. Đai/móc tròn và chín mẫu nhập nhanh tiếp tục nhận Type/kích thước từ bộ thu nghiệp vụ hiện có.

Chạy `Tests/Run-RebarShapeTests.ps1` ở gốc core bằng Windows PowerShell. Bộ kiểm tra dùng các đường vật lý độc lập và giá trị Type/tag kỳ vọng, kiểm tra bộ thu/cấp số/gộp dòng thật, đảo đầu/phản chiếu, góc gần vuông, cạnh lặp và bảo toàn đầu vào. Ảnh `Tests/artifacts/rebar-shape/physical-vs-tk-*.png` đặt đường thực màu trắng cạnh hình TK màu nguồn để kiểm tra trực quan.

Kiểm chứng ban đầu ngày 30/10/2026: 1.878 kiểm tra hình dạng, 113 kiểm tra thống kê, 1.037 kiểm tra chia/bố trí/render và 18 kiểm tra giao diện thống kê đạt. Kết quả mới trên dầm thực tế và phiên Designer được ghi ở mục dưới.

### Dầm thực tế D1

`Tests/Run-ActualRebarTests.ps1 -ProjectFile D:\Zalo\DuAnDam.json -EditorSession C:\KetcauSoft\Config\COM\RCB\EditorSessions\DesignerODA.json` đọc hai nguồn độc lập bằng API lưu/mở hiện có, dựng trên bản sao và kiểm tra tệp/model đầu vào không đổi. Hai nguồn có thay đổi thép nên báo cáo giữ riêng kết quả:

- Dự án đã lưu: tầng Sàn tầng, D1 bốn nhịp, 8 mảnh dọc thành 5 số hiệu (2 nhóm TK_9 và 3 nhóm TK_2), thêm 112 đai TK_14.
- Phiên Designer lưu gần nhất: 8 mảnh dọc thành 7 nhóm TK_9; số 3 gộp hai mảnh cùng hình học thành 4 thanh, các nhóm còn lại 2 thanh; thêm 112 đai TK_14.
- Đối chiếu từng góc gập, từng chiều dài cạnh, tag CTK, chiều dài cắt, khóa hình học và số lượng gộp. Báo cáo `Tests/artifacts/actual-rebar/actual-rebar-report.json` tách chiều dài vật lý/CTK và chiều dài bảng sau phần nối chồng theo cấu hình cũ; không suy phần nối chồng từ hình TK. Ảnh bảng và dầm thật nằm cùng thư mục, tiền tố `Editor-` dành cho phiên Designer.

Kiểm chứng cuối: 2.975 kiểm tra hình dạng, 207 kiểm tra cấp số, 114 kiểm tra thống kê, 128 kiểm tra trên hai nguồn D1, 1.037 kiểm tra chia/bố trí/render và 18 kiểm tra giao diện đạt. Đã xem ảnh bảng thực tế và ba ảnh so sánh 30 đường, gồm hai đường gốc D1 có nhiều nút thẳng hàng. Core/RCB/ODA build Debug thành công; core DLL cùng SHA-256 ở ba đầu ra, còn cảnh báo thư viện có sẵn. Tệp dự án, phiên Designer và model đầu vào giữ nguyên. Chưa kiểm tra dữ liệu thay đổi chưa được lưu trong bộ nhớ của một CAD host đang chạy.

## Nguồn mẫu

`TK_Shapes.json` trích từ DXF ASCII của bản sao `C:\KetcauSoft\Com\KCS_STYLE_ORG.dwg`, nhúng vào DLL bằng EmbeddedResource. Runtime không cần DWG, DXF, Python hoặc AutoCAD. Mẫu chứa 68 block, 612 primitive hình/chữ, trong đó có 61 cung.

- Giữ đầu/cuối nét, hình móc, điểm căn attribute, góc xoay, kiểu căn, chữ Arial, chiều cao và hệ số rộng theo nguồn.
- Giữ màu entity và ByLayer từ chính DWG: thép cyan (ACI 4), chữ kích thước vàng (ACI 2), nét DIM đỏ (ACI 1) hoặc vàng khi entity chỉ định riêng. JSON lưu layer gốc, ACI khai báo và ACI hiệu lực. Renderer dùng enum màu sẵn có; cyan dùng RGB của primitive nét/polyline. Không thay bảng màu thư viện hoặc cấu hình máy.
- `layer_cad` giữ tên layer DWG và `color_index_cad` giữ ACI hiệu lực để đầu ra CAD có cùng màu; layer trình bày vẫn là THONGKE để palette thép của Main không ghi đè màu nguồn. Bộ TK hiện tại không có ByBlock/TrueColor; script trích mẫu dừng khi gặp các trường hợp này thay vì đoán màu. Chữ trong bộ TK hiện tại đều màu vàng, dùng trực tiếp renderer chữ chung.
- Chỉ lấy vùng hình `10 < X < 70,5` của block, bỏ khung dòng và các attribute số lượng/khối lượng. Hai block hình tự do không có primitive hình/chữ kích thước.
- DrawingVisual chung chưa có primitive cung riêng: cung và đoạn bulge được chuyển thành polyline khi trích mẫu, dung sai dây cung tối đa `0,0001` đơn vị block trước khi nhân tỷ lệ. Các đỉnh nằm trên cung nguồn; giữ cả hai đầu cung.
- `Get_Row_Height` nội bộ lấy chiều cao 9/18 từ khung dòng nguồn để bảng bố trí đúng chỗ. Các cột của bảng đã căn theo biên nguồn để hình và kích thước không lệch sang cột bên cạnh.

## Tái tạo và kiểm tra

1. Từ bản sao DWG, xuất DXF ASCII qua AutoCAD. Không cần và không sửa DWG gốc.
2. Chạy `Extract_Templates.py <reference.dxf> <TK_Shapes.json>` bằng Python. Script chỉ đọc nguồn, kiểm tra loại entity, extrusion và căn chữ; gặp dạng chưa hỗ trợ thì dừng thay vì bỏ qua âm thầm. JSON có SHA-256 của DXF dùng trích.
3. Build core, chạy `Tests/Run-CTKShapesTests.ps1 -ReferenceDxf <reference.dxf>` bằng Windows PowerShell. Bộ kiểm tra đọc DXF độc lập và so vị trí từng nét/attribute, số liệu, xoay/căn chữ, cung, tỷ lệ, cache và lỗi; đồng thời xuất ảnh toàn bộ 68 block.

Trong bảng thống kê RCB, các hình CTK chuẩn dùng trực tiếp API này. Thanh profile tự do Type 0 tiếp tục dùng đường vật lý vì `TK_1` nguồn không có hình; đây là nhánh riêng, không giả lập một block CTK khác.


## Minh họa thanh Join trong CTK
Hình trong ô CTK của thanh Join dùng đường chiếu mặt đứng, không khai triển chi tiết lệch ngang tại gối; giữ móc và các thay đổi hình học trên mặt đứng. Chỉ đổi đường minh họa sau khi gộp dòng theo hình học thực. Dòng CTK vẫn lấy chiều dài cắt, số hiệu, số lượng và khối lượng từ đường gia công thật; không dùng kích thước hình giản lược để tính lại. Khóa nguồn cache thống kê đổi phiên bản để các bảng đã lưu được dựng lại.
