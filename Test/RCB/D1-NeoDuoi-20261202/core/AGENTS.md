# kcs_rcb_core — quy tắc riêng

Áp dụng toàn bộ [AGENTS.md ở gốc RCB](../AGENTS.md) (quy chuẩn VB.NET/WPF, phạm vi, kiểm thử, duyệt phương án). File này chỉ ghi phần riêng của module core.

## Phạm vi

- Chỉ sửa code khi người dùng yêu cầu rõ là code hoặc triển khai; thảo luận, thống nhất yêu cầu và kiểm tra API không phải là cho phép code. Mỗi nội dung được chốt phải cập nhật vào tài liệu Markdown liên quan. Với chức năng cập nhật dầm sang KSD, đọc và cập nhật `THUAT_TOAN_TIM_DAM_CAP_NHAT.md`; tuyệt đối không sửa KSD.
- Mọi View và backend phải nhận cùng kết quả từ pipeline dựng hình, bố trí DIM/ghi chú và kiểm tra va chạm. Không bố trí DIM riêng ở View, Main, preview, nhánh cache/snapshot hoặc bản xuất; chỉ bổ sung phần tương tác/trình bày riêng và kiểm tra lại khi phần chiếm chỗ thay đổi. Quy tắc cho vDesign/Main/bản chia RCB chốt tại mục “Quy tắc bắt buộc cho pipeline render chung” trong `THUAT_TOAN_SAP_XEP_DAM.md`; thay đổi sau này phải giữ thống nhất pipeline này.
- Danh mục chức năng: cập nhật [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md) của kcs_rcb_app khi thêm hoặc sửa chức năng.

## Bố cục bản vẽ và kích thước

- Bố trí dựa trên hình học và phần chiếm chỗ thực của kết quả render theo đúng tỷ lệ, phông, nội dung chữ và đơn vị. Không dùng riêng tọa độ gốc, chiều cao chữ hoặc một khoảng dịch cố định để kết luận DIM/chữ đã hết chồng lấn.
- Khi kiểm tra ghi chú với DIM, dùng renderer hiện có để lấy chữ kích thước, đường kích thước, đường gióng và dấu đầu. Giữ định danh DIM cha cho các primitive. Không viết lại renderer DIM hoặc đổi giá trị/điểm đo để né chồng.
- Thứ tự bố trí phải phản ánh phụ thuộc: hình cố định → ghi chú/đường dẫn → DIM → trục/tên → căn hàng/ghép bản vẽ → kiểm tra cuối. Sau mọi thao tác dịch, căn hàng, đổi tỷ lệ hoặc đổi chữ làm thay đổi phần chiếm chỗ, phải tính lại bounds và kiểm tra lại các đối tượng liên quan.
- Kiểm tra cuối giữ quy tắc va chạm ghi chú, kể cả ghi chú với chữ hoặc nét DIM, và các kiểm tra trình bày khác đang áp dụng. Không xét va chạm giữa các thành phần của hai DIM. Quy tắc cho phép giao nét hoặc tiếp xúc của ghi chú đặt trong tài liệu nghiệp vụ.
- Nếu còn va chạm, bố trí lại đối tượng hoặc cả cụm trong phạm vi đã được cho phép rồi render/kiểm tra lại. Không giải quyết bằng cách giảm chữ, giãn cụm có quy tắc tiếp xúc, xóa nét, sửa dữ liệu đo hoặc bỏ qua lỗi. Không tìm được bố cục hợp lệ thì trả lỗi qua msg_error, không trả kết quả dựng dở như thành công.
- Mỗi lỗi bố cục được sửa phải có ca hồi quy tái hiện đúng hình học, B/H, tỷ lệ, nội dung chữ và loại DIM gây lỗi, kèm các biến thể lân cận có ý nghĩa. Kiểm tra riêng chữ/nét và giá trị/điểm đo; dùng phép kiểm tra độc lập hoặc dữ liệu kỳ vọng để tránh test lặp lại cùng sai sót của thuật toán.
- Xem ảnh từ renderer thật trên các tình huống đại diện, bao gồm khác kích thước/tỷ lệ và nhiều tầng DIM. Ghi rõ backend đã kiểm chứng và giới hạn còn lại; ảnh minh họa hoặc số lượng test đạt không chứng minh một loại va chạm chưa được kiểm tra.
