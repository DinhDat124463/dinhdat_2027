# RCB đọc DWG khung tên qua KSD

- Read_Dwg dùng bộ đọc JSON v1 của RCCd qua Compile Link trong project RCB ODA; không sao chép parser hay tham chiếu DLL RCCd, không sửa source RCCd/KSD/thư viện chung.
- Tìm EXE theo KSD_DWG_READER_EXE và đăng ký HKCU, yêu cầu >=1.0.0.1. Chạy --read-dwg nền, UTF-8 stdout/stderr đồng thời, timeout 3 phút theo bộ đọc sẵn có.
- RCB mở database riêng, bind XREF trong bộ nhớ và export snapshot tạm để KSD đọc cùng dữ liệu. Tạo DWG nhúng chuẩn hóa từ cùng database; giữ nội dung native để xuất Block/XREF. Không ghi DWG nguồn, không ánh xạ font mới.
- Chỉ Read_Dwg lấy khung tên đổi nguồn preview. Read_Model_Space cho mặt bằng và Capture_Title_Block cho chọn trực tiếp giữ đường cũ.
- Test thực tế XREF_KHUNGTEN.dwg: 391 đối tượng, nhận A3, preview.png đã xem; bytes DWG nhúng giữ qua JSON và mở lại native thành công; SHA-256 nguồn không đổi. Bốn kiểm tra JSON lỗi đạt; tổng 11 kiểm tra.
- EXE KSD đăng ký đã có trên máy; harness dùng EXE cùng build qua biến môi trường chỉ của tiến trình test.
- Chưa kiểm tra tương tác UI, XREF thiếu nguồn/lồng nhiều cấp hoặc timeout cưỡng bức thực tế. File test/log trong thư mục này.
- Build Debug và Release thành công. Chạy lại harness Debug: 11/11 kiểm tra đạt, 391 đối tượng, exit code 0 sau khi gọi Shutdown_Runtime để đóng ODA đúng vòng đời ứng dụng.
