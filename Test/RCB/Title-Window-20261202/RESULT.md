# View quét khung tên DWG — RCB
- Nút đọc DWG mở vRCB_TitleWindow trước khi nhận mẫu; view theo RCCd, zoom/pan/lọc layer, quét vùng và Áp dụng/Hủy.
- Adapter RCB giữ database riêng; tái sử dụng API ODA chọn WCS, bound, tách block và sao chép CAD. Quy tắc selector và DIM preview chuyển theo RCCd sang kiểu dữ liệu RCB.
- Block nằm trọn vùng giữ nguyên; block giao mép xét con. Các nét chỉ cắt qua mép bị loại. Hủy không trả dữ liệu thay thế. Mẫu vùng chọn có HasClip để không liên kết nhầm toàn bộ file nguồn khi xuất XREF.
- Không sửa RCCd, KSD hoặc DrawingVisual. Luồng nhận diện mặt bằng không đổi trong lượt sửa này.
- Debug và Release build thành công. Harness WPF ngầm + DWG native: 25 kiểm tra đạt, exit 0. Mở lại mẫu chỉ còn 1 block, không còn khung bên cạnh/đường xuyên; SHA-256 nguồn không đổi.
- Chưa kiểm thử chuột trực tiếp trong cửa sổ sản phẩm. Fixture bao gồm hai block độc lập; chưa kiểm thử đầy đủ block lồng sâu hoặc XREF thiếu nguồn.
