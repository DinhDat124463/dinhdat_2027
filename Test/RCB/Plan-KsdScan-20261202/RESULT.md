# Khôi phục quét mặt bằng từ KSD
- Giao diện nhận diện dùng Quét từ KSD, không còn nút mở DWG. Chọn vùng mặt bằng trong app được ẩn; quét lại từ KSD để đổi nguồn.
- Main cấp kết nối chung, dùng Request_Drawing với callback theo lượt và cửa sổ yêu cầu. KSD gửi chủ động được nhận lại; giữ gắn tầng khi mở cửa sổ.
- Dữ liệu đến khi đang xử lý được chờ, dữ liệu đến sau đóng cửa sổ bị bỏ qua. Chỉ lưu sau khi dựng preview thành công.
- Build Debug/Release exit 0. Test WPF ngầm 10 kiểm tra đạt, exit 0: nút, context, callback, bận, nhận dữ liệu chờ và đóng cửa sổ.
- Chưa thực hiện quét chuột trực tiếp trên KSD hoặc kiểm thử socket end-to-end trong lượt này; tái sử dụng giao thức hiện có, không sửa KSD hay DrawingVisual.
- Không thay luồng đọc/quét khung tên từ DWG.
