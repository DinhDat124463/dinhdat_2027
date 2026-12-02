# Thiết kế sửa hàng loạt tên và số lượng dầm

> Chuẩn hóa theo CodeX: 03/11/2026. Sản phẩm: kcs_rcb_app; module: kcs_rcb_core.  
> Loại tài liệu: Đặc tả và quyết định trao đổi; trạng thái triển khai cần đối chiếu từng mục với source.  
> KB cho người dùng/chatbot: [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md). Phân loại và mức chứng cứ: [Bản đồ tài liệu](TAI_LIEU_RCB.md).  
> Lượt này chỉ chuẩn hóa Markdown, không kiểm thử lại toàn bộ nội dung. Giữ ngày/nguồn/kết quả gốc; đề xuất chưa triển khai và kết quả cũ không tự trở thành tính năng hiện hành.

## Phạm vi đã yêu cầu

- Chọn nhiều dầm và sửa tên/số lượng trong một bảng chung.
- Tạo tên bằng ký hiệu, số hiệu và dấu phân cách. Theo yêu cầu mới, đã bỏ ký hiệu bổ sung và toàn bộ hậu tố bổ sung, gồm cả lựa chọn tổng số dầm trong tầng.
- Đã triển khai chức năng tại kcs_rcb_app; tuyệt đối không sửa KSD hoặc thư viện dùng chung.

## Nhóm tham số theo ảnh người dùng — 30/10/2026

Phần tạo tên dùng đúng các nhóm sau; chỉ một ô nhập số bắt đầu.

1. **Ký hiệu**: ComboBox chọn ký hiệu; checkbox **Tùy chỉnh** và ô nhập ký hiệu riêng. Giá trị S1 chỉ là ví dụ, không gán cố định cho dầm RCB.
2. **Số hiệu bắt đầu từ**: chỉ có một ô để người dùng nhập số bắt đầu. Theo xác nhận của người dùng, bỏ các radio lựa chọn bắt đầu từ 1 hoặc lấy số tiếp theo hiện có; không tự tính số bắt đầu từ danh sách dầm.
3. **Ký hiệu phân cách**: ô nhập chuỗi phân cách, ví dụ dấu `-`.

- Không đưa thêm bước tăng, số chữ số tối thiểu hoặc hai chế độ giữ tên gốc/đánh số mới của bản đề xuất trước vào phần tham số này.
- Quy tắc hiện tại thay thế mẫu có hậu tố trước đó: **Ký hiệu + dấu phân cách + số hiệu**. Ví dụ `S1-43`, tiếp theo `S1-44`; dấu phân cách có thể để rỗng. Đã bỏ cả tham số và xử lý ký hiệu/hậu tố bổ sung trong DTO, service và View.
- Số hiệu tăng từng đơn vị theo thứ tự dầm trong tầng, không theo thứ tự click chọn. Chặn số bắt đầu không nguyên dương và trường hợp vượt giới hạn số nguyên.

## Tiến độ triển khai

- Đã thêm DTO bản nháp và service tại kcs_rcb_app, dùng lại Try_Rename_Beam để kiểm tra tên/số lượng trên tầng nháp. Cho phép hoán đổi tên cùng một lô, chặn trùng tên với dầm không chọn, phát hiện bản nháp cũ và ID trùng.
- Service nhận toàn bộ lô sau kiểm tra; callback cập nhật/lưu thất bại hoặc ném lỗi thì phục hồi mọi tên/số lượng. Giữ nguyên wrapper/ID/model/RBS của dầm.
- Dán vùng một/hai cột từ Excel vào bản nháp; kiểm tra kích thước trước khi sửa, số liệu sai được giữ để kiểm tra khi áp dụng.
- View đã đăng ký project và nối Main: chọn nhiều dầm bằng Ctrl/Shift rồi bấm **Hiệu chỉnh**, hoặc dùng menu **Đổi tên và số lượng hàng loạt…** cho một/nhiều dầm. Hiệu chỉnh một dầm vẫn mở trình sửa dầm hiện có. Giữ lựa chọn nhiều dầm sau cập nhật.
- Đổi tham số tạo lại tên xem trước và giữ SL mới. Áp dụng giữ tên đã sửa tay/dán, không tạo lại tên thêm lần nữa. Form dùng theme KCS, kéo giãn và ghi nhớ kích thước bằng cơ chế sẵn có.
- Khi nhận, cập nhật preview và lưu dự án/phiên. Lỗi thì phục hồi tên/SL trong bộ nhớ; nếu dự án đã lưu trước khi lưu phiên thất bại, thử ghi lại dự án đã phục hồi. Lỗi ghi phục hồi tệp cũng được báo, không che giấu.
- RCB build Debug thành công; **63 kiểm tra đạt** qua `kcs_rcb_app/Tests/Run-BulkBeamEditTests.ps1`, gồm quy tắc bỏ hai phần bổ sung, TextBox hiển thị sẵn, nhập cập nhật nháp, Áp dụng giữ nội dung nhập và thanh cuộn danh sách. Kiểm chứng thứ tự dầm trước đó đạt 11 trường hợp qua `Move-Beams.Tests.ps1`. Không sửa KSD/thư viện dùng chung.

## Bảng sửa chung được giữ lại

- Từ 11/11/2026, `Đồng ý` hợp lệ mở Progress ở Main. STA nền kiểm tra và ghép trên bản ghi nháp, dùng cache hiện hành cho dầm không đổi và snapshot Designer còn hợp lệ cho dầm đầy đủ chỉ đổi tên/SL. Nhóm worker hiện có dựng song song các dầm thiếu bản dựng khi đủ điều kiện. Main nhận tên, SL và cache cùng lúc sau khi toàn lô thành công. Dự án ghi model khi người dùng bấm Lưu. [Luồng Main](../kcs_rcb_app/MainWindow.BulkBeamEdit.vb) · [Dịch vụ](../kcs_rcb_app/Func/RCB/Services/clsRCB_BulkBeamEdit.vb).

- Bảng nằm bên trái và chiếm chiều cao form; ba nhóm tham số xếp dọc bên phải theo thứ tự Ký hiệu, Số hiệu bắt đầu từ, Ký hiệu phân cách. Nút Đồng ý/Hủy bỏ ở cuối cột phải. Vùng trống bảng dùng nền xám của theme KCS; vẫn giữ năm cột phục vụ sửa tên/SL và chỉ một ô số bắt đầu.
- View WPF thực đã render và kiểm tra ở 600×490: `kcs_rcb_app/Tests/artifacts/bulk-beam-edit/bulk-beam-edit-native.png` và `bulk-beam-edit-small.png`. Thiết lập có cuộn khi thiếu chiều cao, nút lệnh giữ ở dưới. Bộ kiểm tra dùng dữ liệu riêng, không lưu đè dự án/thiết lập thật của người dùng.

- Bảng đối chiếu tên/số lượng hiện tại với tên/số lượng mới; hai cột mới luôn hiển thị TextBox để nhập trực tiếp, không cần nhấp đúp vào chế độ sửa. SL dùng ô rộng 100 theo quy chuẩn; dòng tự lấy chiều cao nội dung. Nhập cập nhật ngay bản nháp, Áp dụng giữ nội dung sửa tay. Cho phép dán một/hai cột từ Excel bằng Ctrl+V; vùng dán vượt bảng bị từ chối trước khi sửa nháp.
- Thay đổi chỉ là bản nháp cho đến Áp dụng; Hủy giữ nguyên. Kiểm tra tên rỗng/trùng và số lượng nguyên dương trước khi nhận toàn bộ. Giữ nguyên ID/hình học dầm.
- Không tự bổ sung quy tắc tìm/thay thế hoặc chế độ khác khi chưa được duyệt.

- Thu gọn form sửa hàng loạt: kích thước mặc định 600×490, tối thiểu 600×490; vùng bảng hiển thị khoảng 10 dòng với TextBox theo theme, danh sách dài tiếp tục cuộn. Giữ khả năng kéo giãn và ghi nhớ kích thước người dùng đã lưu. Ảnh kiểm chứng 12 dầm: `kcs_rcb_app/Tests/artifacts/bulk-beam-edit/bulk-beam-edit-ten-rows.png`.

- Danh sách dùng ScrollViewer nội bộ của DataGrid hiện có, kèm thanh cuộn KCS bên phải bảng; thanh cuộn tự hiện khi vượt vùng khoảng 10 dòng và ẩn khi vừa vùng. Tiêu đề DataGrid đứng yên, chỉ các dòng dữ liệu cuộn. Giữ form 600×490 và cột thiết lập/nút lệnh tại chỗ. Đã kiểm tra 12 dầm, cuộn đến cuối để thấy dầm 11/12; ảnh `bulk-beam-edit-scrolled.png` cùng thư mục kiểm chứng.

- Form Width=600, MinWidth=600, Height=490; cột thiết lập rộng 170. Đã căn lại đủ năm cột trong vùng bảng: STT 32, Tên cũ 70, SL cũ 42, Tên mới co giãn (tối thiểu 100), SL mới 112 chứa TextBox rộng 100. Bảng lấy chiều rộng viewport và clip trong vùng trái, không chồng lấn thiết lập/thanh cuộn; không cần cuộn ngang. Thanh cuộn dọc tự hiện khi nội dung dài. Build Debug thành công, 63 kiểm tra đạt, gồm tổng chiều rộng các cột không vượt viewport và cuộn tới dầm cuối.
