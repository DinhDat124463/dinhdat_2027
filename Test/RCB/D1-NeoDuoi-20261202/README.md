# D1 - thử tách móc neo dưới

Chỉ sửa bản sao core trong thư mục này. RCB chính và file rcb26 không thay đổi.
Bản thử bổ sung các móc dưới đã dựng vào phép kiểm tra chồng; bỏ qua chính thanh đang dựng và giữ quy tắc I/M chung tuyến. Dùng lại bộ tính chiều dài, lùi làn, kiểm tra giới hạn và renderer RCB.

Build bản thử: thành công. Render D1 bằng DLL gốc và DLL thử: thành công.
Tất cả hình học thép trên được so với render gốc và không thay đổi.
Gối trái: thanh 1 X=-50; thanh 4 X=-25; thanh 5 X=0 mm; cao độ thân giữ nguyên.
Đây là bản thử để duyệt hình D1, chưa phải bản sửa sản phẩm hoặc kiểm chứng toàn bộ loại gối/chiều dài/thống kê.
D1-truoc.png: DLL gốc. D1-sau-thu.png: DLL thử. Preview.cs: harness xuất PNG bằng KCS_DrawingVisual.
