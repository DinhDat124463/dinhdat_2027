# Selection Object cho khung tên — 02/12/2026

Đã đổi Đọc file DWG → Khung tên từ lấy vùng hình học sang Selection Object của DrawingVisual. Click nét hoặc ATT chọn toàn bộ block cấp Model Space; Shift + chọn để bỏ chọn; Enter hoặc Lấy đối tượng đã chọn để xác nhận; Esc/Hủy giữ khung cũ. Có thể quét chọn nhiều đối tượng. Quét mặt bằng kiến trúc tiếp tục khoanh vùng như trước.

## Thực hiện

- Contract Read_Dwg_Objects truyền danh sách handle được chọn. Adapter kiểm tra handle thuộc Model Space của bản sao đang xem, loại trùng và sao chép đúng entity; không lấy kèm entity khác nằm trong hình bao.
- Hình học/ATT/block con có chung identity của block gốc. KSD phát ATT trước carrier, và có thể có nhiều ATT trùng tag; đọc liên kết ATTR bằng native handle, không dựa vào số key hoặc nội dung Dictionary.
- Liên kết được lập một lần trong worker cho mỗi phiên file; mỗi block có ATT được trích liên kết một lần. Khi đóng cửa sổ, dữ liệu phiên hết hiệu lực. Hover/click không gọi lại KSD/native; chỉ cập nhật lớp tô sáng, giữ nguyên scene nền.
- Giữ DWG native để xuất block/ATT. Một block giữ tên và ATT, nhiều đối tượng được gói thành một block.
- Không sửa thư viện dùng chung, không ghi DWG gốc.

## Kiểm chứng

| Cấu hình | Bộ đọc | WPF thực | Mã thoát |
|---|---:|---:|---|
| ODA | 106 đạt | 28 đạt | 0 / 0 |
| AutoCAD2023 | 106 đạt | 28 đạt | 0 / 0 |

Cả hai bản Debug đã build qua SanHop.proj với BuildProjectReferences=false, dùng DLL phụ thuộc đã build sẵn. Các thư mục trung gian và log nằm trong thư mục lượt kiểm tra này. Có thêm FinalWorkerCheck xác nhận entry point và ATT trên worker ODA bản build cuối sau chuẩn hóa tên hàm; mã thoát 0.

Logs:
- build-ODA.log, build-AutoCAD2023.log
- native-ODA.log, native-AutoCAD2023.log
- ui-ODA.log, ui-AutoCAD2023.log
- final-worker-ODA.log

Phạm vi kiểm tra: chọn block có hai block con; hai instance chung definition giữ riêng handle và tọa độ; chọn nhiều có handle trùng chỉ sao chép một lần; không lấy nét khác trong/cắt ngang bao block; handle sai/chọn rỗng bị từ chối; Hủy; ATT; native DWG mở lại; hồi quy XREF/bulge/khoanh vùng. Kiểm tra WPF dùng shared hit-test và MouseUp trên control thật, chọn/bỏ chọn, Enter, giữ nguyên scene nền, đảo chiều quét vùng sau zoom và các nút nhập khung/kiến trúc. Bỏ chọn được thử qua nhánh xử lý tương ứng Shift, không gửi phím Shift thật vào desktop.

Bản sao DWG MR KHUONG có 154.174 đối tượng preview. Click khung kt chọn đúng một block, trả 521 đối tượng preview cùng một block native, không chọn mặt bằng kiến trúc ở bên trong. Pipeline Build_Title_Block chấp nhận khung này. Quét vùng kiến trúc vẫn trả 841 đối tượng như trước; đọc vùng khung kiểu cũ trong kiểm tra hồi quy trả 822 đối tượng.

Ảnh ODA/real-title-selected-ODA.png và AutoCAD2023/real-title-selected-AutoCAD2023.png thể hiện riêng khung tô hồng, mặt bằng bên trong giữ màu nền. Có ảnh ATT-selected và objects-selected tương ứng.

DWG nguồn D:\Design\MR KHUONG\20261126_107 MR KHUONG 4T 2.dwg giữ SHA256:
C02F7807FC26E6FFAF0C3E1A801051E9FB2196FB93F87FC59A1E0289BC2AAEE9.

## Giới hạn

- Bản AutoCAD2023 được chạy Core/WPF từ DLL ngoài tiến trình AutoCAD; chưa NETLOAD/chèn khung vừa nhập vào host thật trong lượt này.
- Selection Object chọn entity cấp Model Space; chọn nét của block lồng sẽ chọn block cha cấp Model Space. Không thêm chế độ chọn sâu từng block con.
- Chưa kiểm mọi biến thể block động/scale không đều/normal 3D; các giới hạn preview font/DIM và danh sách tag của block gốc giữ như tài liệu tích hợp trước.