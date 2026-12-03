# Đọc DWG mặt bằng qua KSD — 02/12/2026
- Read_Model_Space dùng clsRccdKsdDwgReader hiện có; chạy nền, giữ nguyên WCS, layer, handle, chữ/DIM. Không mở ODA database trong RCB cho luồng này. Không sửa DrawingVisual hoặc thuật toán nhận diện.
- Build Debug và Release: exit 0.
- Qua đúng clsRCB_PlanCad.Read_Dwg_Async với mbkt.dwg: 257 đối tượng, 8 kiểm tra đạt, exit 0. So toàn bộ JSON với bộ đọc KSD trực tiếp, SHA256 nguồn không đổi, preview và context hợp lệ, file thiếu và DWG hỏng trả lỗi mới.
- mbkt.dwg không có nhãn dầm BxH: Recognize trả lỗi nghiệp vụ rõ ràng, chưa chứng minh kết quả nhận diện dầm thành công.
- KETCAU.dwg và KC01 2026.06.14 A TUYEN - LANG SON - A DONG KTS.dwg đọc thành công, dữ liệu khớp KSD, nguồn không đổi. Preview bị chặn tại common/kcs_drawingvisual/Class/clsFunc_Render.vb dòng 278: xText là Integer, gán dim_label="H" gây InvalidCastException. Không sửa thư viện ngoài phạm vi.
- Chưa kiểm thử bấm UI và chưa xác nhận nhận diện ra dầm trên DWG thật. Cần xử lý tương thích nhãn DIM chữ để dùng được các file bị lỗi preview.
