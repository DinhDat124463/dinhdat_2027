# RCB — Lấy thông tin khung tên

Source/build: D:\kcs-devteam-2027\detailing-softs\rcb\2026  
Solution: D:\kcs-devteam-2027\kcs-devteam-2027.sln

## Thay đổi
- Control hai cột nhúng vào Main, thay danh sách dầm/splitter/preview, giữ thanh công cụ.
- Hai nguồn độc lập: chọn file DWG qua bộ đọc ODA cục bộ và chọn đối tượng trong KSD qua lệnh rcbtitleblock.
- Tái sử dụng nghiệp vụ SanHop: khổ giấy, nhận ô kín, chọn REC/đa giác, vùng vẽ/tên/số, mapping ATT.
- Nguồn CAD giữ WCS và native drawing; cấu hình/contour dùng mm giấy.
- Hoàn thành nhận bản sao vào project.TitleBlock; Hủy giữ model cũ. Lưu qua đường lưu .rcb26 hiện hữu, tương thích file cũ.
- Bộ chuyển entity KSD tách thành một file nguồn và link vào adapter RCB; giữ wrapper cho caller cũ. Không sửa thư viện dùng chung.
- Parser kết quả khung tên giữ Decimal; request/result tách khỏi nhập dầm; runtime native giải phóng khi đóng RCB.
- Đã cập nhật TONG_HOP_CHUC_NANG.md.

## Build
- Core Debug/AnyCPU: PASS — build-core.log.
- RCB App + adapter Debug/AnyCPU: PASS — build-app-final.log.
- KSD đầy đủ: PASS — build-ksd.log.
- KSD cập nhật adapter cuối: PASS — build-ksd-final.log.
- Có warning sẵn có về tham chiếu kiến trúc và một số API cũ. Đọc DWG native cần tiến trình64-bit; App giữ Prefer32Bit=false.

## Kiểm thử
- CoreTests/results/results.json: 15/15 PASS. WCS lệch xa, nguồn tỷ lệ25, ô kín/T-junction, REC/đa giác lõm, vùng lỗi, ATT, DIM/Decimal, đổi khổ, nguồn bất biến, file dự án cũ/mới/hỏng.
- Acquisition/run.log: 44/44 PASS. DWG native có block dịch/phóng, text, ATT thực; hash file giữ nguyên; database khác không bị đổi; file rỗng/hỏng/sai đuôi/mất file và phục hồi; IPC localhost thật giữ Decimal, không gọi nhập dầm, phản hồi muộn/hủy/bận/lỗi/yêu cầu đồng thời/đóng kết nối.
- UITests/results.txt: 38/38 PASS trên bản build cuối sau chỉnh tương phản radio. Callback nguồn hủy/lỗi, bản nháp, ba kiểu pick, ATT, apply lỗi/thành công, nhúng Main, khóa/khôi phục lệnh và giữ identity preview/cache dầm.
- UI test không Show/Activate cửa sổ. Ảnh từ control WPF thực: UITests/main-embedded.png, control-regions.png, control-attributes.png.
- Không thay hoặc kiểm thử lại thuật toán chia/xếp dầm vì không sửa lõi đó.

## Giới hạn bằng chứng
- Chưa thao tác chọn khung bằng chuột trong KSD đang chạy. IPC và đọc DWG native đã được kiểm tra riêng.
- File DWG chỉ chứa khung tên là điều kiện đầu vào; chức năng không phân loại ngữ nghĩa mọi hình bất kỳ trong DWG.
- Thao tác Hoàn thành lưu thông tin khung trong model dự án, chưa tự áp vùng này vào thuật toán chia/xếp dầm.