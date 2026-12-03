# Quét chọn mặt bằng trước khi nhận diện dầm
- Mở DWG: đọc qua KSD, mở view toàn bản vẽ, quét và Áp dụng mới đưa vùng chọn vào Set_Cad_Drawing_Ex_Apply và lưu theo tầng.
- Hủy trả Nothing trước bước thay dữ liệu/lưu. Chọn vùng mặt bằng dùng lại view này, không đưa toàn bản vẽ vào preview của tầng trước khi xác nhận.
- Tái sử dụng vRCB_TitleWindow với tên vùng mặt bằng và Crop_Region sẵn có. Hình học WCS gốc không thay đổi; giữ nguồn đầy đủ trong phiên để chọn lại.
- Debug/Release build thành công. Bộ test view WPF ngầm + caller chuẩn bị preview: 12 kiểm tra đạt, exit 0. Hồi quy khung tên native: 25 kiểm tra đạt, exit 0.
- Chưa thử kéo chuột trực tiếp hoặc kiểm tra nhận diện dầm hoàn chỉnh trên mặt bằng thực. Không sửa thuật toán nhận diện hoặc DrawingVisual; lỗi DIM nhãn chữ ở preview mặt bằng đã báo trước vẫn ngoài phạm vi thay đổi này.
