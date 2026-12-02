# Mẫu bảng thống kê CTK từ DWG — 30/10/2026

> Chuẩn hóa theo CodeX: 03/11/2026. Sản phẩm: kcs_rcb_app; module: kcs_rcb_core.  
> Loại tài liệu: Tài liệu tham khảo; không tự xác nhận chức năng đang hỗ trợ hoặc công thức đã được duyệt.  
> KB cho người dùng/chatbot: [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md). Phân loại và mức chứng cứ: [Bản đồ tài liệu](TAI_LIEU_RCB.md).  
> Lượt này chỉ chuẩn hóa Markdown, không kiểm thử lại toàn bộ nội dung. Giữ ngày/nguồn/kết quả gốc; đề xuất chưa triển khai và kết quả cũ không tự trở thành tính năng hiện hành.

## Quy tắc thống kê K3 của RBS độc lập đã chốt — đã triển khai

- Người dùng chốt: lớp K3 thống kê tương tự lớp K, tương ứng cùng phía trên/dưới và cùng trường hợp một/hai mặt cắt của RBS cũ.
- Dùng cùng quy tắc hình dạng, chiều dài, neo, làm tròn và hệ số số lượng của K; đường kính và số thanh đầu vào lấy riêng từ lớp K3. Không lấy đường kính hoặc số thanh của K thay cho K3.
- K3 là nhóm nguồn riêng, dùng số hiệu do lõi đánh số chung cấp; không gộp vào dòng K chỉ vì áp dụng cùng công thức. Nhóm tắt hoặc không thực sự xuất hiện thì không tạo dòng thống kê.
- K và K3 đã dùng chung hàm tính nghiệp vụ trong `clsRBS_RebarSchedule`; adapter truyền dữ liệu lớp tương ứng. RBS đã nối bảng thống kê qua renderer CTK chung. Quy tắc, nguồn đối chiếu và giới hạn tại `THUAT_TOAN_THONG_KE_RBS.md`.

## Nguồn đối chiếu

- Người dùng cung cấp `C:\KetcauSoft\Com\KCS_STYLE_ORG.dwg` và ảnh bảng thống kê làm mẫu tham khảo.
- Đã đọc bản sao bằng AutoCAD Core Console 2021, xuất DXF ASCII và kiểm tra block/attribute. Tệp DWG gốc không sửa. Phần hình thanh đã triển khai trong `CTK/clsCTK_Render.vb` theo yêu cầu tiếp theo; trạng thái chi tiết ở cuối tài liệu.
- DWG chứa 71 block liên quan CTK, gồm nhóm `TK_*`, `THONGKE_TITLE`, `CTK_THKL` và `CTK_THKL2`.

## Kích thước và chia cột của mẫu

Tất cả kích thước dưới đây tính theo đơn vị danh nghĩa của block, trước khi nhân tỷ lệ:

- Bề rộng bảng 189; header cao 35, vùng tiêu đề cao 12, phần tên cột cao 23.
- Biên cột tính từ mép trái: `0; 15; 25; 85,5; 98; 120; 132,5; 145; 167; 189`.

| Cột | Bề rộng |
|---|---:|
| Cấu kiện | 15 |
| STT/số hiệu | 10 |
| Hình dạng, kích thước | 60,5 |
| Đường kính (mm) | 12,5 |
| Chiều dài thanh (mm) | 22 |
| Số lượng — 1 CK | 12,5 |
| Số lượng — T. BỘ | 12,5 |
| Tổng chiều dài (m) | 22 |
| Trọng lượng (kG) | 22 |

- Header có nhóm `SỐ LƯỢNG` chung cho hai cột con `1 CK` và `T. BỘ`, với đường chia ngang tại khoảng Y = -23,564. Các tên cột được chia nhiều dòng theo mẫu, không dùng một hàng nhãn rút gọn.
- `THONGKE_TITLE`: tiêu đề cao 4,5; chữ header cao 2,5, hệ số rộng thường 0,75.
- Dòng thường cao 9. `TK_1` dùng gốc cục bộ lệch 15 so với mép trái toàn bảng, khung từ X = -15 đến 174; khi ghép vào bảng vẫn rộng tổng cộng 189.
- Attribute số liệu dòng thường cao 2,5, hệ số rộng 0,75. Các tag chính: `SH`, `DK`, `DAI`, `SL1`, `SLA`, `DT`, `TL`; các tag kích thước tùy hình là `L1`…`L7`, `M`, `R`, `D`, `H`.
- Hình thanh và vị trí từng kích thước nằm sẵn trong block `TK_*`. Cần đối chiếu trực tiếp từng block khi chuyển sang primitive, thay cho việc gom mọi kích thước thành một chuỗi phía trên hình.

## Tổng hợp khối lượng

- `CTK_THKL` có nhãn `TỔNG HỢP KHỐI LƯỢNG (kG):` và ba attribute `TL1`, `TL2`, `TL3` cho các nhóm đường kính theo thuật toán CTK hiện có.
- `CTK_THKL2` có nhãn `THKL (kG):`, các attribute `TL1`…`TL10` được bố trí thành hai hàng, mỗi hàng năm vị trí; không dồn tất cả vào một dòng chữ dài.

## Trạng thái sau khi bổ sung renderer hình thanh

- Nhận diện thanh đã chuyển sang lõi `CTK.clsCTK_Shape`: xét hướng/góc từng cạnh và ánh xạ tag theo mẫu, không chọn thẳng/L/U chỉ bằng số đoạn. Cấp số/gộp dòng dùng chung khóa hình học để phân biệt U/Z và các góc xiên khác nhau. Danh mục đã hỗ trợ và giới hạn mô tả trong `CTK/README.md`.
- Đã nhúng 68 block TK_* và dùng trực tiếp hình/thẻ kích thước của mẫu trong bảng DrawingVisual. Giữ vị trí, góc xoay, căn chữ, phông Arial và tỷ lệ đồng dạng; số liệu lấy từ thanh thực.
- Màu các hình TK_* đã lấy từ entity/layer DWG: nét thép ACI 4 (cyan), chữ kích thước ACI 2 (vàng); nét DIM ACI 1 (đỏ), riêng nét có màu entity ACI 2 giữ vàng. Giữ màu này trong dữ liệu preview và ACI hiệu lực cho CAD, không thay màu theo palette thép Main. Kiểm tra cả dữ liệu màu và pixel trên ảnh DrawingVisual đã đạt.
- Biên cột DrawingVisual đã đổi sang `0; 15; 25; 85,5; 98; 120; 132,5; 145; 167; 189` để khớp gốc và vùng hình block. Chiều cao dòng 9/18 lấy từ khung block nguồn.
- Hai block TK_0/TK_1 nguồn là ô hình tự do trống. Type 0 có đường profile thực tiếp tục dùng nhánh hình tự do; không thay bằng hình CTK chuẩn khác.
- Tiêu đề bảng hiện cao 3,5 và ngăn tiêu đề tại 15: chưa đổi theo mẫu DWG trong phạm vi bổ sung hình thanh.
- Header hiện dùng nhãn một dòng và chưa có nhóm cột số lượng hai tầng như mẫu.
- Các hình CTK chuẩn đã bỏ sơ đồ co theo kích thước và chuỗi kích thước gom trên hình; kích thước nằm tại đúng điểm căn attribute DWG.
- Tổng hợp từng đường kính hiện là một chuỗi chữ; chưa theo bố trí hai hàng của `CTK_THKL2`.
- Đã đối chiếu 68 block với DXF bằng 14.887 kiểm tra hình học/chữ, 101 kiểm tra thống kê và ảnh render. Chi tiết API, dung sai cung và cách tái tạo ở `CTK/README.md`.
