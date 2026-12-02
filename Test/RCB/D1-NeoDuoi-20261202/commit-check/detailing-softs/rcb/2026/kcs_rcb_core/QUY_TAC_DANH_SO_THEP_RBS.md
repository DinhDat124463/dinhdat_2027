# Thuật toán đánh số thép chung cho RCB và RBS

> Chuẩn hóa theo CodeX: 03/11/2026. Sản phẩm: kcs_rcb_app; module: kcs_rcb_core.  
> Loại tài liệu: Ràng buộc kỹ thuật phải giữ; số đo và trạng thái lịch sử phải đọc theo đúng mốc.  
> KB cho người dùng/chatbot: [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md). Phân loại và mức chứng cứ: [Bản đồ tài liệu](TAI_LIEU_RCB.md).  
> Lượt này chỉ chuẩn hóa Markdown, không kiểm thử lại toàn bộ nội dung. Giữ ngày/nguồn/kết quả gốc; đề xuất chưa triển khai và kết quả cũ không tự trở thành tính năng hiện hành.

## Trạng thái

Đã được người dùng chốt và triển khai ngày 30/10/2026. RCB và RBS dùng `clsRebarMarks.Assign_Marks` để sắp trình tự, dùng lại số và cấp số liên tục từ 1. Các adapter chỉ chuẩn bị dữ liệu và nhận bảng số trên bản render.

## Một thuật toán nghiệp vụ duy nhất

- Một lõi chung quản lý thứ tự ưu tiên, sắp xếp, tái sử dụng số và bộ đếm liên tục từ 1. Không sao chép bảng thứ tự hoặc thuật toán cấp số riêng cho RCB và RBS.
- RCB và RBS chỉ có phần chuyển đổi dữ liệu nguồn sang danh sách ứng viên của lõi chung, sau đó nhận bảng số để vẽ và thống kê. Không phân nhánh quy tắc thứ tự theo tên chức năng.
- Mỗi ứng viên cần xác định nhóm nghiệp vụ, vị trí vật lý nếu có, thứ tự lớp, định danh nguồn và dữ liệu nhận diện cấu tạo. Các trường này độc lập với số hiệu hiển thị.
- Mặt cắt lấy từ RCB tra bảng số đã cấp của cùng cấu kiện; không chạy một lượt cấp số mới riêng cho mặt cắt.

## Phạm vi

- RBS độc lập cấp lại số từ 1 trong mỗi cấu kiện/lần dựng đầy đủ. Một hoặc hai mặt cắt của cùng cấu kiện dùng chung một bộ số.
- Mặt cắt sinh từ RCB giữ bộ số nguồn của RCB để đồng bộ hình dọc và thống kê; không cấp lại cục bộ khi chỉ dựng một mặt cắt.
- Bộ đếm và nhãn mới chỉ tồn tại trên bản sao render; không sửa trực tiếp dữ liệu nguồn hoặc tệp dự án. Không thêm chế độ đánh số tay hoặc tham số giao diện trong phạm vi này.

## Thứ tự

1. Thép chính dưới.
2. Thép tăng cường dưới: M, lớp 2, lớp 3.
3. Thép chính trên.
4. Thép tăng cường trên: M, lớp 2, lớp 3. Thép cấu tạo trên phát sinh thực tế được xác định đúng nhóm nguồn, không suy ra từ nhãn cũ.
5. Cốt đai: duyệt từng nhịp từ trái sang phải; trong nhịp xét đai chính trước đai bổ sung, rồi vị trí bắt đầu vùng đai.
6. Các nhóm cấu tạo còn lại: đai treo → thép hông → đai chống phình → con kê; nhóm không có thì bỏ qua.

Trong mỗi giai đoạn thép dọc, ưu tiên vị trí đầu thanh từ trái sang phải; nếu cùng vị trí thì dùng thứ tự M → lớp 2 → lớp 3, sau đó định danh nguồn ổn định. Các mảnh của thanh xét từ trái sang phải. Đây là thứ tự đang thể hiện trong RCB; không diễn giải M → lớp 2 → lớp 3 thành ưu tiên cao hơn vị trí vật lý. Với RBS không có tọa độ dọc, các nhóm không được tự gán vị trí giả; adapter biểu diễn chúng cùng vị trí xét thứ tự để áp dụng thứ tự lớp.

Chỉ cấp số cho nhóm có hình học thực được vẽ; không cấp số cho nhóm tắt, số lượng bằng 0 hoặc không xuất hiện trong toàn bộ các mặt cắt của cấu kiện. Không để khoảng trống do nhóm thiếu. Không phụ thuộc thứ tự gọi hàm vẽ, vị trí chữ hoặc kết quả né chồng.

## Nhóm dùng chung số

- Cùng nhóm nguồn thể hiện lại ở mặt cắt khác thì dùng cùng số khi đường kính và cấu tạo thể hiện tương ứng không đổi; không khởi động lại bộ đếm giữa các mặt cắt.
- Nhóm khác nhau không tự gộp số chỉ vì cùng đường kính hoặc số thanh. RBS không có đủ hình học dọc/chiều dài để kết luận đó là cùng thanh như RCB.
- Quy tắc chung là chỉ tái sử dụng số khi đủ bằng chứng cùng cấu tạo trong phạm vi được phép gộp. RCB giữ khóa đường kính và hình dạng/kích thước chuẩn hóa bằng lõi CTK; bốn giai đoạn thép dọc không gộp số lẫn nhau. Đai giữ khóa chính/bổ sung, đường kính, kiểu, số nhánh và kích thước sau lớp bảo vệ; không lấy bước đai làm khóa. Các collector cấu tạo còn lại giữ cách nhận diện nhóm hiện có.
- RBS chỉ có dữ liệu mặt cắt nên dùng định danh nhóm nguồn và cấu tạo tương ứng trên các bản sao của cùng cấu kiện, không đoán hai lớp cùng đường kính là cùng một thanh. Con kê trên/dưới cùng cấu tạo của cấu kiện dùng chung số. Thép trên phát sinh thay M tại giữa nhịp có mục riêng, độc lập số hiệu của M tại đầu gối.
- Chín mẫu dầm đơn giản RCB cũng chuyển mảnh và CTK sang lõi chung. Mã mảnh trong công thức mẫu cũ chỉ còn là định danh nguồn tạm; số trên hình dọc, mặt cắt, cache và CTK được cập nhật theo bảng số mới. Khóa gộp xét hình dạng vật lý cùng thông số CTK, không đổi kích thước, đường kính hoặc công thức khối lượng.
- Cùng một đầu vào chuẩn hóa phải cho cùng kết quả, bất kể đi từ RCB hay RBS.
- Trường hợp cấu tạo phát sinh khác nhóm nguồn (ví dụ thép cấu tạo trên thay cho thép M, khác đường kính) phải có mục riêng trong danh sách cấp số; không dùng chung số chỉ vì có cùng mã bố trí ghi chú.
- Số lượng và bước đai là nội dung ghi chú, không phải số thứ tự. Không đổi hình học, đường kính, số lượng hoặc khoảng cách để làm số liên tục.

## Luồng đã triển khai

Thu dữ liệu cần đánh số của toàn cấu kiện → chuyển thành ứng viên chung → lõi chung sắp xếp theo quy tắc trên → tra khóa cấu tạo, tái sử dụng số hợp lệ hoặc cấp số tiếp theo → trả bảng số → dựng bằng bộ số đó → bố trí ghi chú theo vai trò/hình học. Tách khóa định danh nghiệp vụ khỏi chữ số hiệu hiển thị. Các trường hợp cặp đai chính/bổ sung và lớp thép trong/ngoài tiếp tục nhận diện theo vai trò, không theo số đã cấp.

Mỗi lần đổi cấu hình, lập lại bộ số từ 1; tắt một nhóm có thể làm số phía sau thay đổi. Số hiệu không phải định danh bền vững.

Sau Join, mỗi nhóm số hiệu phải còn số gốc trước hậu tố: 1, 1A, 1B… Nếu còn mảnh chưa nối dùng số gốc thì giữ số đó; nếu toàn bộ mảnh mang số gốc đã nối, cấu tạo nối đầu tiên theo id cặp nhận số gốc, các cấu tạo khác tăng hậu tố. Cùng khóa cấu tạo nối tiếp tục dùng chung số. Chuẩn hóa trên cache render trước tổng hợp số của thanh nguồn, dựng ghi chú mặt cắt và thu CTK; không đổi số lượng hoặc đường điểm.

RBS dùng `Create_Numbered_Sections` sao chép và thu các nhóm hiển thị bằng chính quy tắc của renderer trước khi vẽ. Xóa nhãn/danh sách nhãn cũ trên bản sao, cấp một lượt cho cả cấu kiện rồi mới dựng và xếp ghi chú. Không còn số gán sẵn theo vai trò trong View, dữ liệu mẫu hoặc nhánh thép cấu tạo trên. Mặt cắt lấy từ RCB tiếp tục dùng bảng số của RCB.

## Ví dụ

Có đủ ba lớp trên/dưới, không có M hoặc nhóm cấu tạo khác: dưới lớp 1/2/3 nhận 1/2/3; trên lớp 1/2/3 nhận 4/5/6; đai chính nhận 7; đai bổ sung nhận 8. Khi tắt đai bổ sung thì dãy kết thúc tại 7. Khi chỉ có thép chính dưới/trên và đai chính thì dãy là 1/2/3.

## Kiểm chứng ngày 30/10/2026

- `Tests/Run-RebarMarksTests.ps1`: 207 kiểm tra đạt. Có dữ liệu kỳ vọng độc lập cho thứ tự giai đoạn, trái/phải, M/K/K3, chính/bổ sung, tái sử dụng số và bắt đầu lại; 32 tổ hợp bật/tắt lớp/đai; ảnh hưởng nhãn cũ; số thực trong bản vẽ RBS; hai mặt cắt; thép trên phát sinh; thép hông/đai chống phình/con kê; RCB thường và cả 9 mẫu đơn giản. Kiểm tra dữ liệu nguồn và ngữ cảnh không đổi.
- `Tests/Run-RebarShapeTests.ps1`: 1.878 kiểm tra hình dạng và khóa số hiệu đạt. `Tests/Run-RebarScheduleTests.ps1`: 113 kiểm tra thống kê đạt. `Tests/Run-RBSNoteLayoutTests.ps1`: 1.261 kiểm tra bố trí ghi chú đạt. Hồi quy chia/bố trí/render: 1.037 kiểm tra đạt.
- `Tests/Run-RBSDimensionMatrixTests.ps1`: đủ 153 tổ hợp, 3 lớp trên/dưới, tỷ lệ 1:25. Cả 126 ca dựng được đều có đúng số 1..8 theo vai trò kỳ vọng; 27 ca H=220/250/300 không đủ chỗ ba lớp được từ chối, không xuất ảnh. Không có lỗi script hoặc đánh số.
- 126 ca dựng được vẫn có lỗi trục–tên đã biết, 42 ca trong đó có thêm DIM; chỉ xuất ảnh ca chồng tại `Assets/Error_RBS/Run_20261030_085341`. Việc thay bộ số không sửa các lỗi bố cục này. Đã xem ảnh native WPF B250×H350 với số mới.
- Core, app RCB và ODA build Debug thành công; còn cảnh báo thư viện dùng chung có sẵn. Không sửa thư viện chung hoặc KSD; chưa chạy trực tiếp CAD host.
