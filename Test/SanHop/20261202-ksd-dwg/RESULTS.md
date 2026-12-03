# Kết quả tích hợp đọc DWG qua KSD — 02/12/2026

Đã thêm Đọc file DWG ở Khung tên và Quét mặt bằng kiến trúc. Giữ hai luồng lấy dữ liệu từ CAD hiện hành. Thực hiện trong D:\kcs-devteam-2027\detailing-softs\san_hop; không sửa thư viện chung.

## Bản build đã kiểm tra

- ODA/App: kcs_sanhop_app\bin\Debug\kcs_sanhop_app.exe.
- AutoCAD 2023: kcs_sanhop_oda\bin\Debug\AutoCAD2023\kcs_sanhop_oda.dll.
- Cả hai có SanHopDwgWorker.exe và runtime ODA cạnh adapter.
- Build bằng SanHop.proj /t:Build và /t:BuildAutoCAD2023, Configuration=Debug, BuildProjectReferences=false (dùng thư viện phụ thuộc đã build sẵn). IntermediateOutputPath chuyển vào thư mục của lượt kiểm tra bằng Canonical.targets.
- App không tham chiếu project ODA; contract ISanHopDwgReader nằm ở Core.

## Kết quả cuối

| Bộ | Kiểm tra bộ đọc | Kiểm tra WPF | Mã thoát |
|---|---:|---:|---|
| ODA | 72 đạt | 17 đạt | 0 / 0 |
| AutoCAD2023 | 72 đạt | 17 đạt | 0 / 0 |

Logs: build-ODA-final.log, build-AutoCAD2023-final.log, native-ODA-final.log, native-AutoCAD2023-final.log, ui-ODA-verified.log, ui-AutoCAD2023-verified.log. Các log chẩn đoán khác ở thư mục này thuộc quá trình xử lý lỗi, không dùng làm kết quả bản cuối.

Bộ đọc: kiểm định JSON/version, giữ giá trị mặc định và Decimal, stdout UTF-8 + stderr lớn, mã thoát lỗi, Hủy KSD, Hủy trước preview/đang chờ chọn, xóa thư mục phiên, giữ nguyên nguồn. Hình học: hai instance cùng block, khoanh một phần block cha, loại đường cắt qua vùng, giữ bulge, bind XREF, giữ ATT, native DWG mở lại đúng một block.

WPF: 7 theme dùng chung; cửa sổ thực với KSD; kéo vùng ngược chiều sau zoom; Hủy; nút khung tên/kiến trúc nối pipeline cũ; nút đọc CAD cũ; không thêm nút ở lưới trục; DIM override và chiều cao chữ; dữ liệu DIM nguồn không đổi.

## Bản vẽ thật

Nguồn: D:\Design\MR KHUONG\20261126_107 MR KHUONG 4T 2.dwg. Toàn bộ kiểm tra thực hiện trên bản sao riêng Final-ODA và Final-AutoCAD2023.

SHA256 nguồn trước/sau: C02F7807FC26E6FFAF0C3E1A801051E9FB2196FB93F87FC59A1E0289BC2AAEE9.

- Preview toàn Model Space: 154.174 đối tượng.
- Vùng kiểm tra lưu trong real-region.json: 841 đối tượng kiến trúc; 822 đối tượng khung tên (gồm một tham chiếu block native).
- Khung tên qua Build_Title_Block và Render_Title_Block thành công; DIM được chuyển sang primitive cho preview.
- Một lượt đọc toàn bản vẽ rồi trích vùng, không tính thao tác chọn của người dùng: ODA 26.734 ms kiến trúc, 32.402 ms khung; AutoCAD2023 24.511 ms kiến trúc, 27.429 ms khung. Đây là thời gian trên máy kiểm tra, không phải cam kết hiệu năng.
- Ảnh: Final-ODA\real-preview-ODA.png, Final-ODA\ATT-preview-ODA.png và các ảnh tương ứng trong Final-AutoCAD2023.

## Cô lập lỗi native

Thử nghiệm ban đầu tái hiện mã thoát 0xC0000409 sau khi xử lý DWG lớn và đóng SDK, dù WPF đã trả kết quả. Chỉ render dữ liệu đã đọc không tái hiện lỗi. Tách luồng chưa đủ; bản cuối dùng worker riêng. Worker đóng database, file và SDK trước khi tự kết thúc tiến trình bằng mã kết quả. Cha kiểm tra mã thoát, lỗi và payload trước khi nhận dữ liệu. Hủy chỉ thu hồi worker/KSD của thao tác đó, không đóng App/AutoCAD.

Đây là biện pháp cô lập lỗi native quan sát được; chưa xác định stack lỗi teardown trong thư viện chung, không sửa hoặc tuyên bố đã sửa thư viện đó.

## Giới hạn kiểm chứng

- Chạy DLL/Core/WPF AutoCAD2023 ngoài tiến trình AutoCAD; chưa NETLOAD/chèn đầu ra khung mới vào AutoCAD thật trong lượt này.
- Chỉ Model Space. Chỉ đối tượng nằm trọn vùng được lấy; block giao vùng được xét đệ quy.
- ATT lồng giữ trong DWG nhúng; bộ chọn tag chỉ lấy ATT của block gốc.
- Chưa kiểm mọi block động, scale không đều, normal 3D; preview có thể khác CAD về font cũ và DIM. Dữ liệu native để xuất được giữ riêng.
- Kiểm tra kiến trúc xác minh vùng đọc và pipeline tách mặt bằng; không áp/gán lại toàn bộ tầng của dự án người dùng.