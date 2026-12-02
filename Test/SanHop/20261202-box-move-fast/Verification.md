# Hover và dịch hộp bằng phím — 02/12/2026

Bản Debug App/ODA và AutoCAD 2023 đã build qua SanHop.proj. Kiểm tra WPF ngoài tiến trình AutoCAD, không thao tác trên DWG thật.

## Kết quả chức năng

Mỗi cấu hình đạt 104 kiểm tra: Fast 51, Keyboard 20, Boundary 33. Các file *-CanonicalODA.log và *-CanonicalAutoCAD2023.log ghi kết quả từ bộ Debug sản phẩm.

- Hover một hộp highlight toàn bộ nhóm; chuyển sang hộp khác dùng lại overlay; ra ngoài xóa highlight, không sinh DIM.
- Phím mũi tên đi qua routed event thực và focus thật trong HwndSource ẩn; đúng 10 mm/bước và không chiếm phím nhập liệu.
- 10 yêu cầu nhanh dùng một tác vụ và cộng đủ 100 mm; chỉ áp trạng thái đích, nguồn thay đổi thì loại kết quả cũ.
- Rải lại khi tác vụ dịch còn chờ, đổi tầng, lưu, Undo/Redo, gốc mặc định và tọa độ lẻ đều đạt. Đối chiếu kết quả với Lay_Boxes; lưu/mở giữ nguyên.
- Lỗi quay về gốc cũ khi bấm Rải hộp trong lúc dịch đã tái hiện ở Boundary-before.log và qua kiểm tra sau sửa.

## Số đo trước/sau

Cùng bản sao dữ liệu Tầng 3, 148 hộp trước dịch. Năm mẫu mỗi lượt; đơn vị ms, trung vị.

| Chỉ tiêu | Trước | App ODA | DLL AutoCAD |
|---|---:|---:|---:|
| Bấm đến preview mới | 341,67 | 105,68 | 98,64 |
| Nhận yêu cầu, trả điều khiển | — | 1,04 | 0,94 |
| 10 yêu cầu nhanh đến kết quả cuối | — | 156,56 | 147,30 |

Trước sửa, mỗi lần dịch dựng lại toàn cảnh và ghi file. Sau sửa, preview nhanh giữ cache nền; tên nhóm/khung và ghi file thực hiện sau 250 ms ngừng dịch hoặc trước các thao tác cần chốt dữ liệu. Số đo mới không phải tổng thời gian bao gồm lưu cuối chuỗi. Phép Lay_Boxes không đổi.

Số đo trước: ../20261202-box-move-profile/summary.json. Số đo sau: CanonicalODA-ui/timings.json và CanonicalAutoCAD2023-ui/timings.json. Ảnh hover thật: CanonicalODA-ui/hover.png.