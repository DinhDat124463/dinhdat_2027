# Neo thép trên/dưới tại gối

> Chuẩn hóa theo CodeX: 03/11/2026. Sản phẩm: kcs_rcb_app; module: kcs_rcb_core.  
> Loại tài liệu: Contract/thuật toán triển khai; không thay nguồn chuyên môn hoặc chứng nhận mọi backend.  
> KB cho người dùng/chatbot: [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md). Phân loại và mức chứng cứ: [Bản đồ tài liệu](TAI_LIEU_RCB.md).  
> Lượt này chỉ chuẩn hóa Markdown, không kiểm thử lại toàn bộ nội dung. Giữ ngày/nguồn/kết quả gốc; đề xuất chưa triển khai và kết quả cũ không tự trở thành tính năng hiện hành.

## Tổng hợp quy tắc nối thép — 02/12/2026

Bảng tra nhanh, tổng hợp từ các mục 25/11–02/12/2026 bên dưới, mục **Nối thép tại gối giữa** của [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md), đối chiếu `Services/clsRCB_RebarJoin.vb` và `Services/clsRCB_RebarSchedule.vb`. Chi tiết và kết quả kiểm chứng xem tại các mục gốc; khi khác nhau, mục gốc có ngày mới hơn được ưu tiên.

### Thuật ngữ: Joint thép

- **Joint thép** là điểm nối tại gối giữa. Thanh thép không chạy liên tục qua gối đó được vì hai nhịp khác bề rộng B hoặc khác chiều cao H, hoặc vì gối rộng đã chọn tách, nên thép bị cắt thành hai đầu ở hai bên.
- Điều kiện renderer cắt tại joint (`molRender_Support.RCB_Render_Ex_Xu_Ly_Thep_Cot`, áp cho mọi thanh I, M, K, K3 đi qua gối, từ 02/12/2026):
  - Hai nhịp khác B hoặc lệch tâm trên mặt bằng (`Is_Span_Plan_Changed`).
  - Biên trên (với thép trên) hoặc biên dưới (với thép dưới) chênh quá 50 mm; chênh ≤ 50 mm thì thanh vẫn chạy liên tục, không có joint.
  - Gối rộng đã đồng ý tách (`Is_Wide_Support_Split`).
  - Không cắt tại đầu M đã chọn đúng trạm và trong gối có neo được bảo vệ (giữ quy tắc cũ).
- Trên hàng chọn thép, joint thép hiển thị bằng hình thoi (định danh `Model_Joint`). Người dùng bấm hoặc quét chọn hình thoi để mở **chi tiết nối** (mặt bằng joint, `ucRCB_RebarJoinPreview`), rồi tự nối thủ công từng cặp thanh hai bên.
- Ngoại lệ: chênh cao độ dưới 50 mm thì phần mềm tự nối (mục 1), không cần thao tác.

### 1. Nối thép qua gối giữa (khung Nối thép)

**Điều kiện cặp nối**
- Gối giữa có đầu thanh tự do ở cả hai nhịp. Hai nhịp được khác B và khác H (bỏ điều kiện "cùng H, khác B" từ 01/12).
- Cùng hàng I/M/K/K3, cùng phía trên/dưới, cùng Ø, cùng độ dốc trên mặt đứng.
- Đủ lớp bảo vệ trên tuyến nối: ngang (`Has_Cover`) và đứng (`Has_Vertical_Cover`, tại 1/4, 1/2, 3/4 bề rộng gối, lớp bảo vệ + Ø/2). Neo còn trong cột xét theo bề rộng cột; neo vượt sang nhịp hẹp phải đạt lớp bảo vệ của nhịp đó (02/12). Từ 02/12 renderer không còn kéo thẳng thanh góc sang nhịp hẹp (mục "Neo thanh góc không vượt sang nhịp hẹp").

**Chênh cao độ hai đầu thanh** (thép trên theo mặt trên, thép dưới theo mặt dưới; `Get_Level_Offset`)

| Chênh | Xử lý |
|---|---|
| 0 | Nối thẳng |
| > 0 và < 50 mm (`AutoJoinLevelOffset`) | Renderer tự nối bằng đoạn bẻ xiên; không hủy được bằng Delete |
| ≥ 50 mm | Khung **Nối thép** xét sẵn các cặp có thể bẻ xiên. Người dùng chọn cặp rồi xác nhận nối. |
| Mọi đoạn bẻ xiên | Chạy hết bề rộng gối giữa hai mép; không giới hạn độ dốc (bỏ quy tắc 1:6 ngày 02/12/2026), chỉ kiểm tra lớp bảo vệ |

**Tự nối**
- Áp cặp lưu trong `RebarJoins` trước, sau đó xét tự nối theo từng hàng và đường kính, bỏ thanh đã thuộc cặp lưu.
- Hai bên cùng số thanh: ghép thanh thứ i theo vị trí ngang tại mép gối, các đoạn nối không cắt chéo. Khác số thanh: chỉ nhận cặp mà mỗi đầu có đúng một đối tác hợp lệ.
- Cặp tự nối có ID từ 1.000.000 (`AutoJoinIdBase`), chỉ nằm trong kết quả dựng, không ghi `RebarJoins`.
- Gối rộng đã chọn tách không tự nối; nối tay vẫn được.

**Hình học**
- Giữ nguyên thân và neo ngoài ở mỗi nhịp. Cắt neo tại hai mép gối chung, nối hai điểm cắt bằng một đoạn thẳng 3D (kể cả cột lệch tim).
- Thanh lệch hàng tạo đoạn chéo trên mặt bằng. CTK dùng hình tự do Type 0; chiều dài theo tuyến 3D thật.

**Dữ liệu, số hiệu, chỉnh sửa**
- `RebarJoins` lưu nhóm, chỉ số mảnh/thanh, gối và số lượng nguồn. Mỗi thanh nguồn chỉ thuộc một cặp.
- Trên bản sao render: mỗi mảnh nguồn giảm 1 thanh, thêm mảnh nối N = 1. Renderer từ chối nguồn mất thanh, khác Ø hoặc số lượng lệch cặp nối; không tự sửa dự án.
- Số hiệu: thanh chưa nối giữ số gốc (**1**), cấu tạo nối dùng hậu tố **1A, 1B…**; hết thanh số gốc thì cấu tạo nối đầu tiên nhận số gốc. Thống nhất trên mặt đứng, mặt cắt và CTK.
- Bảng nhập hiện tổng số thanh trước nối. Giảm số lượng chỉ bỏ cặp có chỉ số thanh vượt số mới; tăng số lượng không tự tạo cặp; đổi Ø đồng bộ qua các cặp còn lại.

**Thao tác**
- Hình thoi tại gối: **đỏ** còn cặp nối được hoặc đã có thanh nối; **tím** có đầu thanh hai phía nhưng không cùng Ø; **vàng** còn lại; **cam** khi rê chuột.
- Space / **Nối thép** để nối; Delete / **Bỏ nối** để bỏ. Quét nhiều hàng tại cùng gối rồi Space một lần để nối tất cả cặp chờ. Mỗi lượt là một bước Undo/Redo, đi qua `CommitBeamModel`.

### 2. Tách thép tại gối rộng
- Áp dụng gối giữa loại Cột, Cột mái, Vách khi B gối > 2 × hệ số neo (`Anchor.GetFactor`, không cộng `AdditionalFactor`) × Ø của thanh; bằng ngưỡng không tách. Không áp dụng Dầm đỡ, Gối đổ bê tông, Console, đầu tự do.
- Chỉ tách khi `SplitWideSupport = True`. Designer hỏi một lần cho các gối chưa có quyết định; sửa loại gối hoặc B gối thì xóa quyết định để hỏi lại.
- Muốn liền lại thì nối bằng khung Nối thép.

### 3. Nối chồng trong thống kê CTK
- Thanh Ø ≥ 10 dài hơn 11.700 mm được cộng Lnc = `SYS_KCS_CONFIG_Detail_ChieuDaiNoiChong` × Ø (mặc định 40Ø) cho mỗi mối nối.
- Số mối nối = ⌊(L − Lnc − 1) / (11.700 − Lnc)⌋; Lnc ≥ 11.700 thì báo lỗi.
- Chỉ cộng vào chiều dài thống kê, không vẽ mối nối chồng trên mặt đứng.
- Cây thép 11.700 mm đang cố định trong `clsRCB_RebarSchedule.Get_Schedule_Length`, không lấy từ **Cắt chẵn cây thép**. Thiết lập Cắt chẵn chỉ sinh danh sách chiều dài cắt (cây thép chia 2…`MaxDivisor` phần cộng chiều dài tự khai), không tạo mối nối.

### Joint thép cho M/K/K3 tại gối đổi bề rộng — 02/12/2026

- Trước đây chỉ thép I bị cắt tại gối đổi B hoặc lệch tâm; M/K/K3 đi qua gối vẫn liền nên hình thoi trên hàng M/K/K3 luôn vàng. Nay mọi hàng dùng cùng danh sách điểm cắt có `includeWidthChanges`; đầu cắt dựng neo bằng `RCB_Render_Ex_Add_Cut_Anchors` hiện có, nối tay/tự nối/cấp số hiệu dùng `clsRCB_RebarJoin` hiện có. Không thêm tham số hay trường lưu.
- Dự án đã lưu: thanh M/K/K3 qua gối đổi B hoặc lệch tâm dựng lại thành hai mảnh có neo; số hiệu và CTK thay đổi. Muốn liền lại thì nối trong khung Nối thép.
- Kiểm thử ngầm tại `D:\dinhdat_2027\Test\RCB\JointThep-20261202` (`Chay-JointM.ps1`), dầm D2 tầng 2 của tệp mẫu 10 dầm:
  - Nhịp 2 B300 hoặc Dx +50: M trên qua gối 2 và gối 3 tách 2 mảnh; nhịp không đổi giữ 1 mảnh. Giữ nguyên, H+50, H+100: M trên giữ 1 mảnh.
  - B300: hình thoi M trên gối 2 đỏ, chi tiết nối có 2 đầu mỗi bên, nối tay một cặp đạt; số hiệu 9, 10, 9A; sao chép JSON giữ cặp nối.
  - Nhịp 4 B300 + H+30 với M dưới kéo qua gối 4: M dưới tự nối.
  - Hồi quy dựng 336 dầm trên 8 tệp (tệp mẫu và `DuLieuKiemTra`): không phát sinh lỗi; chỉ D1 tầng 2 tệp mẫu (B220–400–220–220) đổi, M trên tại gối 2–3 tách và số hiệu M sau đó dịch.
  - Build Debug Core, App, ODA đạt. Chưa thao tác trên giao diện Designer và chưa xuất DWG.
- Lỗi có sẵn ghi nhận, chưa sửa: nhịp giữa đổi B và đáy chênh dưới 50 mm (ví dụ D2 nhịp 2 B300 + H+30) dựng lỗi "Thanh đã thuộc một cặp nối khác" vì mảnh I giữa được tự nối ở cả hai gối. Lỗi xảy ra cả trên bản build trước thay đổi.

### Neo thanh góc không vượt sang nhịp hẹp — 02/12/2026

- Quy tắc: neo thẳng qua gối giữa sang nhịp nhận chỉ được dùng khi thanh còn trong lồng đai của nhịp nhận trên mặt bằng. Nhóm có thanh ở góc lồng đai (I, K, K3 từ 2 thanh) không kéo thẳng sang nhịp nhận có lồng đai hẹp hơn ở bất kỳ phía nào (so mép bê tông −Dx và B − Dx, trừ đường kính đai lớn nhất của từng nhịp; lớp bảo vệ và Ø/2 hai bên như nhau). Khi đó dùng nhánh móc sẵn có: bẻ tại mép xa của gối trừ lớp bảo vệ, móc trong gối theo `Limit_Physical_Hook` và các quy tắc lùi làn hiện có.
- M (nằm giữa hàng) và nhóm 1 thanh (đặt giữa) giữ quy tắc cũ. Thanh nhịp hẹp neo sang nhịp rộng vẫn kéo thẳng. Gối cùng B, cùng Dx giữ nguyên hình neo.
- Triển khai: `molRender_Support.RCB_Render_Ex_Anchor_Can_Extend_Straight` nhận thêm nhóm thép và gọi `RCB_Render_Ex_Anchor_Can_Extend_Straight_Ex_Fits_Plan`; mọi nơi xét neo thẳng qua gối (đầu cắt, neo tự động tại gối, neo căn hàng, bù làm tròn đầu thẳng trong `molRender_Span`) dùng chung hàm này. `RCB_Render_Ex_Apply_Profile_Anchorage_Ex_Extend_Opposite_End` nhận nhóm thép thay cho mã thanh. Không đổi `clsRCB_RebarJoin`, không thêm tham số hay trường lưu.
- Lý do: trước đây hàm chỉ xét mặt đứng, thanh góc nhịp rộng kéo thẳng 300 mm vào nhịp hẹp ở vị trí ngang cũ (ví dụ ±101 mm trong nhịp B250, lớp bê tông thực ≈ 14 mm, ngoài lồng đai). Có thanh thiếu lớp bảo vệ như vậy thì mọi cặp nối của hàng đều trượt `Has_Cover`, nên hình thoi I tại gối đổi B luôn vàng.
- Kiểm chứng ngầm 02/12/2026 (`D:\dinhdat_2027\Test\RCB\JointThep-20261202`, `Chay-JointM.ps1 -Name neo`; build Debug Core/App/ODA đạt):
  - D2 tầng 2 tệp mẫu, nhịp 2 B300 và Dx +50: mảnh I nhịp rộng nằm trong hai cột (3950..10450 thay vì 3650..10750), mọi thanh 3D đủ lớp bảo vệ; hình thoi I trên/dưới tại gối 2 và 3 đỏ; nối tay I trên (5, 6, 7, 5A), I dưới (1, 2, 3, 1A) và M trên (9, 10, 9A) đạt, sao chép JSON giữ cặp nối. Các ca giữ nguyên, H+50, H+100, tự nối M dưới không đổi.
  - Hồi quy 336 dầm trên 8 tệp: không lỗi dựng, không còn thanh 3D thiếu lớp bảo vệ (trước sửa: 5 dầm). Chỉ đổi 5 dầm có gối đổi B: D1 (trục A) tầng 2 tệp mẫu; `DuAnDam` D2Y-2, D2X-10, DMX-7, DMY-2. Thay đổi: mảnh I (và K trên trong `DuAnDam`) của nhịp rộng neo móc trong cột, chiều dài cắt đổi ±25–50 mm, một số số hiệu K gộp lại.
  - Bộ hồi quy neo `AnchorOverlap.Tests.cs` ghi ở mục "Neo thẳng qua gối giữa" không còn trong `D:\dinhdat_2027\Test`; chưa chạy lại. Chưa xem ảnh bản vẽ, chưa thao tác Designer, chưa xuất DWG.

### Giới hạn chưa xác minh
- Chưa kiểm tra xuất DWG native và thao tác trong KSD.
- Thanh nhập tọa độ ngang riêng (`TransverseCoordinates`) vẫn xét theo nhóm: M luôn coi là giữa hàng, I/K/K3 từ 2 thanh luôn coi là có thanh góc.
- Cặp nối lưu sẵn tại gối Vách bị từ chối vì thiếu lớp bảo vệ (giới hạn có từ trước).

## Neo thép trên tại bậc Type3 — 13/11/2026

- Với đầu neo tự động đi từ thân cao đến bậc đứng, ưu tiên đi thẳng xuống nếu đủ chiều dài neo theo đường kính thanh và còn chỗ trong lớp bảo vệ.
- Khi cần bẻ ngang, lấy cao độ đoạn ngang theo mép bảo vệ bê tông và tuyến gia công của lớp thép dưới cao nhất trong khoảng X của đoạn neo. Giữ một khoảng bằng lớp bảo vệ thân dầm tới tim thép dưới và chuyển phần chiều dài đứng thiếu sang đoạn ngang. Nếu đoạn ngang dài thêm chạm vùng có thép dưới cao hơn, xét lại cao độ theo phạm vi mới.
- Dùng lượt dựng trước của thép dưới để xét đúng mảnh hiện có, kể cả đáy xiên. Lượt dựng chính thức vẫn kiểm tra móc ở gối với thép trên. Designer tính lại thép trên Type3 khi thay đổi thép dưới.

## Giữ kích thước móc khi tính chiều dài cắt — 13/11/2026

- Theo RCB_Net, chiều dài thanh có góc uốn lấy từ hình học đã dựng sau khi tính neo và kiểm tra va chạm. Bỏ nét móc M chỉ để hiển thị trước khi xác định đường thép vật lý. Bước làm tròn tổng lên bội 50 mm chỉ áp dụng cho đường thẳng đủ điều kiện. Khi dùng quy tắc neo theo gối, kích thước móc trước khi xét giới hạn hình học phải đạt ít nhất phần neo còn thiếu, kể cả khi phép làm tròn móc cho giá trị thấp hơn. Hình dầm và CTK dùng cùng đường cuối. [Cách RCB_Net ghi hai móc và thân](<../../RCB Net/molDraw.vb#L8056>) · [Tính chiều dài trong lõi](Services/clsRCB_RebarLength.vb)
- Thanh số 1 của dầm D1 trong AllType dùng hai móc 150 mm và thân 20.180 mm, tổng 20.480 mm trước khi CTK cộng nối chồng. Bản chia v1 được dựng lại bằng thiết lập khung đã lưu khi mở dự án để hình cũ có phần bù không được xuất cùng số liệu CTK mới.

## Neo thép trên tại bậc đứng Type2 — 13/11/2026

- Cho neo chạy đứng xuống nếu đủ chiều dài trong miền đã trừ lớp bảo vệ và còn đủ khoảng cách với lớp thép dưới. Khi phải bẻ ngang, đặt tim móc cao hơn tim lớp thép dưới cao nhất tại hoành độ bẻ đúng một bước tim. Đoạn ngang bù phần neo còn thiếu và phải nằm trong miền đã trừ lớp bảo vệ.
- Hình gia công lấy bước tim theo ABV thực. Hình đứng lấy bước tim theo tỷ lệ bản vẽ, tương ứng 30 mm mô hình ở 1:30. [Quy tắc bước tim](CTK/README.md#abv-thép-dọc-dầm-đầy-đủ) · [Kiểm tra 1–3 lớp thép dưới](<D:/dinhdat_2027/Test/RCB/kcs_rcb_core/Tests/AnchorOverlap.Tests.cs>).

## Đầu thanh gia cường M theo RCB_NET — 11/11/2026

- Xét riêng đầu trái và phải của M trên và M dưới. Đầu tự động kiểu 2 ở gối tìm thanh I đầu tiên cùng lớp, cùng phía gối. Dùng đầu neo thực của I, gồm vị trí bẻ và chiều cao nếu có móc. Khi thiếu I tại gối cột, vách hoặc dầm đồng cốt, lấy đoạn neo thẳng từ mép gần của gối theo hệ số neo và đường kính M, gồm hệ số cộng nếu có K phủ qua gối.
- Giữ neo nhập tay, bộ dựng gối đổ bê tông và tuyến neo qua gối chuyển cốt của kcs_rcb_app. Khi đầu M dùng chung hình với I, lấy hình neo đã hoàn tất của I, gồm làn móc thép dưới đã xử lý va chạm. Chiều dài gia công lấy từ tuyến cuối sau khi giữ đầu chung.
- Đầu thẳng riêng của M có nét xiên hướng vào thân, đi xuống cho M trên và đi lên cho M dưới. Hình chiếu ngang bằng 0,8 lần chiều cao chữ và hình chiếu đứng bằng 30 mm × tỷ lệ / 25 trong đơn vị mô hình. Đầu có móc đứng hoặc dùng chung đầu I bỏ nét xiên. Nét xiên đứng riêng trên bản vẽ và nằm ngoài tuyến vật lý dùng cho thống kê, 3D và DIM móc.
- Căn cứ mã RCB_NET `molDraw.vb`, phần tạo hình M trên/dưới và `Draw_Bar_Add_Top`/`Draw_Bar_Add_Bottom`. [Dựng đầu neo](Rendering/molRender_Support.vb). [Xuất nét](Rendering/molRender_Span.vb). [Kiểm tra](<D:/dinhdat_2027/Test/RCB/kcs_rcb_core/Tests/AnchorOverlap.Tests.cs>).
- Build Debug core, Main và ODA thành công. Đã chạy bộ neo/CTK ở 1:25 và 1:30, DIM ngang/móc, bố cục thép tách rời và cách thể hiện thép trong Main. Kiểm tra vị trí ghi chú D1 báo cùng một lỗi khoảng hở trên bản đối chứng và bản mới.

## Quy tắc đã chốt — 31/10/2026

- Giữ hình neo thép trên. Khi móc đứng của thép dưới chồng móc trên tại cùng gối, lùi riêng điểm bẻ và đoạn móc dưới vào phía trong, không tịnh tiến toàn bộ thân thép hoặc đổi cao độ thân.
- Đầu trái lùi theo X tăng; đầu phải theo X giảm, từng bước A_BV trong đơn vị mô hình. Hình học vật lý và chiều dài gia công không phụ thuộc tỷ lệ chữ hiển thị.
- So sánh đường thép trên đã hoàn tất offset và làm tròn. Hai đoạn đứng có cùng X trong dung sai 0,001 mm và phần giao khoảng Y lớn hơn 0,001 mm được coi là chồng. Cùng X nhưng không giao khoảng Y không bắt buộc đổi làn; tiếp xúc một điểm không phải đoạn chồng.
- Sau mỗi lần lùi phải tính lại phần neo ngang còn dùng được, phần neo đứng còn thiếu theo loại gối/hệ số/đường kính thật và làm tròn bằng quy tắc hiện có. Chiều dài gia công và thống kê lấy hình học neo cuối theo ABV thực. Hình đứng thể hiện tuyến này với khoảng lùi theo tỷ lệ, theo [quy tắc ABV thép dọc](CTK/README.md#abv-thép-dọc-dầm-đầy-đủ).
- Bước làm tròn/cắt chiều dài cũng có thể làm móc dài thêm; phải kiểm tra lại kết quả cuối trước khi nhận hình. Không chỉ kiểm tra ước lượng trước offset hoặc trước khi làm tròn.
- Khi ứng viên bù làm tròn phải đổi làn móc dưới, tách phần bù khỏi chiều dài móc danh nghĩa của làn cũ. Dựng chiều dài neo ở làn mới rồi áp phần bù vào chính đầu đó qua bộ kiểm tra lớp bảo vệ. Đo lại tuyến đầy đủ để tính cả chiều dài thân mất đi khi lùi điểm bẻ. Giữ breakpoint và đầu neo khóa. Nếu tuyến mới thiếu chỗ, loại ứng viên theo quy tắc hiện có.
- Giữ neo nhập tay và vị trí node nguồn. Nguồn gốc mốc trong nhịp (`StationOrigin`) độc lập với lựa chọn neo nhập tay (`AnchorByManual`): một mốc cố định tại gối vẫn có thể dùng neo tự động. Không đổi `Distance`, nguồn gốc mốc hoặc L1/L2 người dùng để giải quyết chồng.
- Nếu neo bị khóa hoặc không đủ chỗ để đặt hợp lệ, trả lỗi nghiệp vụ và không nhận kết quả dựng dở. Neo ở gối đổ bê tông tiếp tục dùng bộ dựng/kiểm tra lớp bảo vệ của chính loại gối này.
- Phạm vi là luồng dầm đầy đủ của RCB mới, dùng chung cho preview và các đầu ra lấy từ renderer. Không tự bổ sung chế độ/nút/tham số và không sửa thư viện chung hoặc KSD.

## Tách thép tại gối rộng — 01/12/2026

### Hỏi người dùng trước khi tách — 01/12/2026

Thay điểm 1 và điểm 5 của quy tắc bên dưới:
1. Mỗi gối lưu quyết định `cSTR_RCB_SUPPORT.SplitWideSupport` (Boolean?): Nothing là chưa hỏi, True là đồng ý tách, False là giữ liền. Renderer chỉ tách, hiện mốc "gối rộng" và chặn tự nối khi gối rộng và quyết định là True. Chưa hỏi thì không tách, nên dự án đã lưu giữ nguyên hình và CTK.
2. Designer hỏi một lần cho mọi gối rộng chưa có quyết định bằng `WPF_MsgBox_Confirm`: "Phát hiện gối đỡ có chiều rộng lớn (Gối …). Bạn có muốn tách thanh thép ra không?". Câu trả lời áp cho cả danh sách, ghi vào bản sao model trong cùng bước Undo với thao tác vừa làm.
3. Hỏi khi sửa dầm trong Designer (trước bước dựng của `CommitBeamModel`) và khi mở Designer với dầm có gối rộng chưa quyết định. Dầm dựng ở Main, nhập RCBc/KSD mà chưa qua Designer chỉ đọc quyết định đã lưu, không hỏi.
4. Sửa loại gối hoặc B gối thì xóa quyết định về Nothing để được hỏi lại. Đã tách muốn liền thì dùng khung Nối thép; không thêm nút riêng.

- Triển khai: `molRender_Support.Is_Wide_Support` giữ điều kiện hình học (nhận hệ số neo truyền vào hoặc thiết lập đang dựng); `Is_Wide_Support_Split` thêm điều kiện `SplitWideSupport = True` và là hàm duy nhất renderer, mốc chọn và tự nối dùng. `clsRCB_EditService.Get_Undecided_Wide_Supports` tìm gối giữa rộng chưa hỏi theo Ø các thanh của từng lớp; `Set_Wide_Support_Decision` ghi câu trả lời. `Try_Update_Geometry_Ex_Render` xóa quyết định khi đổi loại hoặc B gối. Designer hỏi trong `Ask_Wide_Support_Split` ở đầu `CommitBeamModel` (đồng ý thì bỏ kết quả dựng sẵn để dựng lại) và trong `InitializeDesigner_Ex_Ask_Wide_Supports` sau lần dựng đầu.
- Kiểm thử ngầm bổ sung trong `Check.ps1`: vách 3200 chưa hỏi hoặc không đồng ý thì không tách; tìm đúng gối chưa hỏi, bỏ qua gối hẹp và Dầm đỡ; ghi quyết định thì không hỏi lại; sao chép JSON giữ quyết định; dự án cũ không ghi trường mới. Các ca đồng ý tách giữ nguyên kết quả cũ; tổng 60 ca đạt. Core, App và ODA build Debug đạt. Chưa thao tác hộp thoại trên giao diện và chưa chạy test cho bước xóa quyết định khi sửa gối (đã đọc mã).

- Nguồn tham khảo: Reinforced Concrete Beam cũ, `frmBeam_Full.vb` (hộp thoại "Phát hiện gối đỡ có chiều rộng lớn…" khi thêm thép chủ/bổ sung): cắt thanh tại gối giữa Cột/Vách có bề rộng gối lớn hơn 2 × Lo × Ø.
- Quy tắc chốt cho RCB mới:
  1. Renderer tự cắt, không hỏi. Muốn thép liền qua gối thì nối lại bằng khung Nối thép; cặp nối lưu trong `RebarJoins`.
  2. Áp dụng cho gối giữa loại Cột, Cột tầng mái và Vách. Không áp dụng cho Dầm đỡ, Gối đổ bê tông, Console, đầu tự do và gối không có cột.
  3. Cắt khi bề rộng gối dọc tuyến (`section.B`) lớn hơn hẳn 2 × hệ số neo theo loại gối và lớp (`Anchor.GetFactor`) × Ø của thanh; không cộng `AdditionalFactor`. Bằng ngưỡng thì không cắt.
  4. Áp dụng cho từng thanh I, M, K, K3 có thân chạy xuyên qua gối; ngưỡng xét theo Ø của chính thanh.
  5. Gối bị cắt vì rộng không tham gia tự nối; nối tay vẫn được. Dự án đã lưu dựng lại theo quy tắc mới, chấp nhận thay đổi số hiệu và CTK.
- Mốc chọn trên làn thép hiển thị tại gối rộng khi có ít nhất một thanh của làn bị cắt, nhãn "Gối n · gối rộng".
- Triển khai: `molRender_Support.Is_Wide_Support` là hàm lõi duy nhất của quy tắc. `RCB_Render_Ex_Xu_Ly_Thep_Cot` bổ sung hai mép gối rộng vào điểm cắt của từng thanh qua `Get_Support_Faces` (dùng chung với `Get_Support_Cut_Faces`), sau đó đi tiếp bước lọc gối neo bảo vệ, chia mảnh, `Mark_Cut_Ends` và `RCB_Render_Ex_Add_Cut_Anchors` hiện có. `clsRCB_BarSelection.CreateLanes_Ex_Add_Wide_Support_Breakpoints` thêm mốc chọn. `clsRCB_RebarJoin.Apply_Joins_Ex_Find_Auto_Links` và `Has_Auto_Join_Candidate` bỏ qua đường kính có gối rộng. Ngưỡng dùng `bar.Info.Fi` của thanh trước khi chia mảnh.
- Kiểm thử ngầm `Check.ps1` tại `D:\dinhdat_2027\Test\RCB\WideSupportSplit-20261201`, dầm `three-joins.rcb26` hai nhịp cùng B300 với I trên Ø22, I dưới Ø16: Cột B300/640/641/1320/1321, Vách B960/1000/1320/3200, Cột mái, Dầm đỡ và Gối đổ bê tông B3200. Cắt đúng ngưỡng (bằng ngưỡng không cắt), neo hai đầu đúng hệ số × Ø và nằm trong gối, mốc "gối rộng", vách B3200 chênh 30 mm không tự nối còn vách B300 vẫn tự nối, nối tay lưu sẵn tại Cột B1400 giữ đủ 3 cặp, model nguồn không đổi. Bản build trước thay đổi trượt 12 ca tương ứng. Core, App và ODA build Debug đạt.
- Giới hạn còn lại: thép trên tại Cột mái giữa bị cắt dùng neo cột mái hiện có, kéo tới mép xa của gối nên hai mảnh chồng nhau trong gối. Cặp nối tay lưu sẵn tại Vách bị từ chối vì thiếu lớp bảo vệ, kể cả Vách B300 trên bản build trước thay đổi; đây là giới hạn có sẵn của kiểm tra nối tại gối không phải cột. Chưa kiểm tra M/K/K3 trên dữ liệu thật, giao diện Designer và xuất DWG.

## Nút Nối thép và Bỏ nối trong khung nối — 01/12/2026

- Hàng trạng thái cuối `ucRCB_RebarJoinPreview` có hai nút `btnJoin` ("Nối thép", `KCS_SuccessButton`) và `btnUnjoin` ("Bỏ nối", `KCS_DangerButton`), Focusable False để phím vẫn tác động lên hình. Phím Space/nút Nối dùng chung `Request_Join`; phím Delete/nút Bỏ nối dùng chung `Request_Unjoin`; điều kiện, thông báo và sự kiện gửi Designer giữ nguyên.
- `Update_Action_Buttons` chạy trong `Refresh_Preview`: Nối bật khi chọn đúng hai thanh hoặc khi quét nhiều hàng không còn đầu thanh chọn dở; Bỏ nối bật khi tập chọn có thanh đã nối và không quét nhiều hàng.
- Kiểm thử ngầm `CheckButtons.ps1` tại `D:\dinhdat_2027\Test\RCB\WideSupportSplit-20261201`: dựng control không mở cửa sổ với preview I dưới gối 2 của `three-joins.rcb26`, đạt các trạng thái không chọn, 1 thanh chưa nối, 2 thanh chưa nối, 1 thanh đã nối, lẫn đã nối/chưa nối; bấm nút phát đúng `JoinRequested`/`UnjoinRequested`; ảnh bố cục `join-buttons.png` và `join-buttons-enabled.png`. Ảnh harness không có hình thép vì bước vẽ chờ Dispatcher; chưa bấm trên Designer thật.

## Nối thép khi hai nhịp khác chiều cao — 01/12/2026

- Bỏ điều kiện tiết diện "cùng H, khác B" của `Can_Join_At_Support`; gối giữa chỉ cần hai nhịp có tiết diện hợp lệ. Mục "Nối từng thanh qua gối khác bề rộng" bên dưới không còn áp dụng điều kiện cùng H.
- Chênh cao độ xét theo từng cặp thanh bằng `Get_Level_Offset`: cắt hai thân tại hai mép gối trên mặt đứng (X, Z), kéo dài thân trái tới mép phải và đo độ lệch so với đầu thân phải (mm). Hai thân khác độ dốc thì không nối. Thép trên tự phản ánh chênh mặt trên, thép dưới phản ánh chênh mặt dưới.
- Chênh 0 nối thẳng như cũ. Chênh lớn hơn 0 và dưới `AutoJoinLevelOffset` = 50 mm được renderer tự nối. Khung Nối thép bật `cSTR_RCB_JoinPreview.AllowLargeLevelOffset` khi mở một hàng và trước khi xét cặp cho lượt quét nhiều hàng. Cặp chênh từ 50 mm chỉ được nối khi người dùng xác nhận. Điểm nối xét cùng điều kiện khi tô màu. Các cặp đã lưu được dựng lại từ dữ liệu dự án.
- Đoạn nối giữa hai mép gối là đoạn thẳng 3D; khi lệch cao độ đó là đoạn bẻ xiên. Không giới hạn độ dốc (quy tắc 1:6 đã bỏ ngày 02/12/2026). Ngoài kiểm tra ngang `Has_Cover`, `Has_Vertical_Cover` xét ba trạm 1/4, 1/2, 3/4 bề rộng gối trên biên gối (`SupportRegion`) với lớp bảo vệ cộng nửa đường kính. Hình CTK dùng hình tự do Type 0 hiện có.
- Tự nối: `Apply_Joins` áp cặp lưu dự án trước, sau đó `Apply_Joins_Ex_Find_Auto_Links` xét các gối có đầu thanh bị cắt, theo từng hàng và đường kính, bỏ thanh đã thuộc cặp lưu. Hai bên cùng số thanh thì ghép thanh thứ i theo vị trí ngang tại mép gối, các đoạn nối không cắt chéo. Số thanh khác nhau thì chỉ nhận cặp mà mỗi đầu có đúng một đối tác hợp lệ. Cặp tự nối có ID từ `AutoJoinIdBase` = 1.000.000, lưu trong `cSTR_Beam_Bar_Rendered_Segment.AutoJoin` của kết quả dựng, không ghi `RebarJoins` và không hủy được bằng Delete. Tra cứu dùng `Find_Link`/`Get_All_Links` cho bản vẽ chi tiết nối, chọn thanh và cấp số hiệu.
- Thứ tự pipeline: `Has_Auto_Join_Candidate` kiểm tra nhanh trên đường hiển thị (không dựng 3D); khi có ứng viên, renderer dựng nối trước DIM như dầm có cặp lưu.
- Kiểm thử ngầm tại `D:\dinhdat_2027\Test\RCB\RebarJoinLevelOffset-20261201`: tám ca ngưỡng/độ dốc, đo chênh và khác độ dốc, dự án ba cặp nối giữ nguyên, nhịp sau thấp hơn 30 mm tự nối bốn cặp Ø16 không cắt chéo, chênh 80 mm không tự nối, tra cặp tự nối sau khi sao chép JSON.
- Ngày 02/12/2026 đã kiểm tra trên Designer WPF với hàng I dưới tại gối 2. Nút **Nối thép** xác nhận được cặp chênh 50 mm khi mở một hàng. Phím **Space** xác nhận được cặp chênh 80 mm khi quét hai hàng. Cả hai lượt chỉ ghi mối nối sau khi xác nhận.

## Nối từng thanh qua gối khác bề rộng — 25/11/2026

- Cập nhật đổi Dx ngày 02/12/2026: `Try_Update_Geometry_Ex_Render` dựng thử trên bản sao với danh sách thu ID nối mất điều kiện. `Apply_Joins_Ex_Prepare_Link` dùng chung kiểm tra nguồn, số lượng, đường kính, tiếp giáp mặt gối, tuyến 3D và lớp bảo vệ với bước áp cặp nối. Giữ ID và nguồn của cặp hợp lệ; chỉ bỏ cặp không hợp lệ sau khi toàn bộ lượt dựng thành công. View nhận Dx, các cặp còn lại và hình trong một bước Undo/Redo. Đưa Dx trở lại không tái tạo cặp đã bỏ. Lượt render thông thường vẫn từ chối cặp lỗi, không tự xóa dữ liệu dự án; lỗi khác trong thao tác giữ nguyên model nguồn.
- Đường bao mặt bằng ngày 02/12/2026: tại mỗi mặt gối, `Draw_Preview_Ex_Outline` vẽ các khoảng chỉ thuộc cột hoặc nhịp, bỏ khoảng giao. Giữ nét vai dầm khi nhịp lệch trục nhô ngoài cột ở phía trên/dưới, không vẽ đường chia xuyên cửa tiếp giáp. Dùng layer BORDER, nét mảnh, cùng lõi cho preview và chi tiết bản đầy đủ/bản chia; không đổi tọa độ hoặc tuyến thép.
- Kiểm chứng Dx/BORDER ngày 02/12/2026 tại `D:\dinhdat_2027\Test\RCB\JoinDxOutline-20261202`: build Core/App Debug và Release đạt; Designer WPF chạy trên desktop ẩn đạt các nút ←/Giữa/→ cho B300/B600 (Dx 0/300/600), giữ đúng một trong hai cặp nối, hủy cặp cuối và ẩn hình tương ứng, Undo/Redo một lượt, ghi/mở bản sao `.rcb26`. Kiểm tra biên ở cả hai thứ tự nhịp, cả trường hợp vượt hẳn biên cột; renderer thông thường vẫn báo cặp lỗi, thao tác hình học sai không đổi dữ liệu, service không cache giữ đúng cặp. Chưa kiểm tra DWG native/KSD.

- Chi tiết nối trên bản vẽ hiển thị đủ thanh của lớp đang xét tại gối: thanh đã nối vẽ liền qua gối, thanh chưa nối giữ riêng từng bên và có ghi chú tương ứng. `Draw_Joined_Layer` giữ toàn bộ `preview.Bars` trên bản sao, dùng chung `Draw_Preview` và bộ gom ghi chú từng nhịp; không thay đổi `RebarJoins`, số lượng, vị trí thanh hoặc dữ liệu đã lưu.
- Tùy chọn `Misc.InsertRebarJoinDetails` trong Thiết lập chung → Mặt cắt ngang điều khiển chèn bản vẽ chi tiết nối. Cấu hình mới và cấu hình cũ thiếu trường đều mặc định False. Thu lớp nối từ cấu hình truyền vào trước khi dùng cache. Bật thì dùng cùng bộ dựng mặt bằng cho bản đầy đủ và các hình phụ của bản chia, đo bounds thực để bố trí. Tắt chỉ bỏ hình phụ, giữ `RebarJoins` và dữ liệu thép.
- Điều kiện tiết diện áp dụng cho màu breakpoint, mở bằng pick/quét và xác nhận nối đơn hoặc nhiều hàng bằng Space. Hai nhịp phải có cùng H và khác B theo mm. Với biên bê tông đã dựng, đối chiếu chiều cao thực tại hai mặt gối bằng cùng phép cắt đứng của mặt cắt ngang. Điều kiện này chỉ chi phối thao tác nối. Breakpoint dùng cắt/neo và hover vẫn theo quy tắc riêng.
- Nét bao dầm và gối gán trực tiếp layer BORDER, thân thép dùng STEEL. Hai DIM bề rộng chừa khe chân gióng 0,5 mm giấy, dùng chung Get_Witness_Gap của clsRCB_DimensionLayout. Dịch điểm đầu gióng ra ngoài và giảm dim_foot cùng khoảng để giữ vị trí đường DIM và hai cao độ đo B. Mặt bằng đo B mỗi nhịp tại hai mép ngang và có hai breakline ở giới hạn phần nhịp đang xem. Hai nét ngắt đại diện cho tim hai gối kề. Chuỗi DIM dọc duy nhất nằm dưới hình, chia chiều dài tim–tim của hai nhịp tại hai mép thực và tim gối giữa, kể cả khi gối lệch tim. Điểm gióng đặt trên hình thu gọn. Trị số trên preview và bản vẽ lấy theo trạm mô hình, tính bằng mm. Cột lấy hai mặt X thực và chiều ngang `section.H` từ cùng tiết diện 3D. Vòng tên trục nằm dưới chuỗi DIM khi có khai báo. Đầu trên của đường tim kết thúc phía trên hình. Ký hiệu trục bám trạm của gối, kể cả cột lệch tim. DIM dùng bộ dựng kích thước chung và bù hệ số hình học khi đổi tỷ lệ mặt cắt. Tiêu đề bản in theo mẫu “Gối 2 (Nối I trên)”, căn giữa tại tim trục. Ghi chú WEFLY dùng số hiệu đã cấp và chiều dài CTK của mảnh, gom thanh nối qua gối và gom thanh còn lại riêng từng nhịp. Vạch chỉ đi qua đúng từng thanh của nhóm. DIM, trục và ghi chú chỉ tham gia hiển thị. Đổi chọn dùng lại các cụm của lần mở khung.
- Theo yêu cầu đã chốt: chọn hình thoi breakpoint để mở `ucRCB_RebarJoinPreview` rộng 500, cao 300 ở góc trên phải Designer. Vẽ và chọn theo tọa độ mặt bằng (X,Y) với nhịp trước bên trái và nhịp sau bên phải. Dùng `ctrDrawingVisual`, dữ liệu từng thanh từ bộ dựng 3D và hình học gối của lượt render đã nhận. Chỉ hiển thị phần cục bộ hai nhịp; không dựng lại toàn dầm khi chọn thanh và không thay luồng chỉnh tiết diện gối.
- Cập nhật màu ngày 26/11/2026: hình thoi đỏ khi hàng thép tại gối có ít nhất một cặp chưa nối, cùng đường kính, có tuyến nối liền trên mặt đứng và đủ lớp bảo vệ trên tuyến qua hai mép gối. Điểm cũng đỏ nếu hàng đã có thanh nối qua đúng gối, kể cả sau khi nối cặp cuối. Tại gối đủ điều kiện tiết diện, hàng chưa có thanh nối và không có cặp nối hợp lệ được tô tím MediumPurple nếu cả hai phía có đầu thanh tự do nhưng hai tập đường kính không có phần chung. Đỏ được ưu tiên khi có cặp nối hợp lệ hoặc đã có thanh nối. Các điểm còn lại giữ vàng, kể cả đầu tuyến và hàng thiếu đầu thanh ở một phía. Hai trạng thái `CanJoinRebar` và `HasJoinDiameterMismatch` chỉ thuộc làn chọn của lượt dựng, không lưu vào model. Dựng các hàng vật lý một lần khi nhận kết quả mới rồi xét các gối/lớp; dùng chung `Has_Cover` và `Join_Paths` với lệnh nối. Không chạy lại khi hover, pan hoặc chỉ đổi lựa chọn. Join, sửa thép và Undo/Redo nhận kết quả mới sẽ cập nhật lại màu.
- Cập nhật quét nối ngày 27/11/2026: chỉ điểm có `CanJoinRebar=True` mới mang định danh `Model_Joint` để bộ chọn window/crossing nhận. Điểm vàng vẫn được vẽ và hover theo luồng hiện có. Khi nhận kết quả quét, Designer kiểm tra lại cờ, bỏ các hàng không nối được trước khi gom gối và mở preview; vùng quét toàn điểm vàng không mở khung nối. Trục cùng gối trong khung không loại các hàng hợp lệ khi phía còn lại chỉ có điểm vàng.
- Hover mọi hình thoi, kể cả điểm đang mở preview và hai đầu tuyến, dùng lớp tạm màu cam; rời chuột xóa lớp tạm và trả đúng màu đỏ/tím/vàng theo khả năng nối. Mở preview không tự đổi màu nền. Preview nối luôn dùng Zoom Extents khi nạp, chọn hoặc đổi kích thước; chặn sự kiện con lăn và chuột giữa tại control, không sửa điều hướng của thư viện chung hoặc mặt đứng. Quét chuột trái dùng bộ chọn window/crossing sẵn có của DrawingVisual và nhận đủ tập thanh; quét thay tập chọn, pick thêm/bỏ từng thanh. Lệnh Join kiểm tra đúng hai thanh mỗi phía thay vì cắt tập chọn còn hai phần tử.
- Nút X đóng khung và trả focus về mặt đứng. Esc bỏ các thanh đang chọn và giữ khung mở; trong lượt quét nhiều hàng đồng thời bỏ các cặp đang chờ. Với một hàng, trạng thái trở về Đã chọn 0/2 để chọn lại. Designer mở preview từ breakpoint. Khi chọn thanh đã nối trên mặt đứng, ánh xạ về hai lớp nguồn để sửa, không đưa chỉ số mảnh nối sinh thêm vào dữ liệu nguồn.
- Quét riêng hình thoi breakpoint trên mặt đứng mở preview khi nhả chuột. DrawingVisual trả định danh Model_Joint theo làn/chỉ số điểm. Một điểm mở mặt bằng đơn. Nhiều điểm tại cùng gối giữa mở danh sách các hàng và phía thép đã quét. Khi cửa sổ bao cả cụm trên và dưới, các đối tượng trục của chính gối đó có thể nằm giữa hai cụm. Vùng quét có thêm thanh hoặc đối tượng khác đi theo luồng chọn đối tượng. Quét hình thoi qua nhiều gối yêu cầu chọn lại cùng một gối.
- Lượt nối nhiều hàng dùng một lần dựng tập thanh vật lý. Trong từng hàng, xét các cặp đầu tự do theo đúng đường kính, cao độ và lớp bảo vệ của lệnh nối đơn. Chỉ xếp sẵn cặp khi mỗi đầu có duy nhất một đối tác hợp lệ và hai đầu đó là đối tác của nhau. Với các đầu còn lại, người dùng chỉ rõ từng cặp bằng pick hoặc quét. Đoạn màu cam giữa hai mép gối lấy từ chính tuyến đã kiểm tra. Mỗi thanh chỉ thuộc một cặp. Space kiểm tra lại toàn bộ lựa chọn, dựng thử một model rồi ghi một bước Undo. Nhận model mới hoặc đóng khung sẽ hủy danh sách tạm.
- Khi mở lần đầu, nạp dữ liệu trước rồi xếp một yêu cầu vẽ ở DispatcherPriority.Loaded để DrawingVisual con hoàn tất layout và cập nhật kích thước viewport. Gộp các yêu cầu liên tiếp và vẽ dữ liệu mới nhất. Loaded, SizeChanged và hiện lại khung đều yêu cầu fit; bỏ qua lúc khung ẩn hoặc viewport chưa có kích thước, không dựng lại model và không sửa thư viện DrawingVisual. Kiểm thử vòng đời WPF chạy ẩn xác minh lần mở đầu từ kích thước 0, mở lại, đổi dữ liệu và đổi kích thước mà không gọi Draw thủ công.
- Chọn một thanh mỗi phía rồi Space để nối. Hai thanh phải cùng I/M/K/K3, cùng phía trên/dưới, cùng đường kính và liên tục về cao độ, độ dốc trên mặt đứng. Giữ nguyên tọa độ thân và neo ngoài mỗi nhịp. Cắt hai neo tại gối chung theo mép trái và mép phải của hình học gối. Đoạn thẳng 3D giữa hai điểm cắt là toàn bộ phần nối, kể cả khi cột lệch tim.
- Với cột, cột tầng trên cùng và gối bê tông, kiểm tra thân trong bề rộng từng nhịp đến mặt cột, có xét lớp bảo vệ, đai và bán kính thanh. Trong phạm vi cột, kiểm tra lớp bảo vệ và bán kính thanh theo chiều ngang của bê tông (`section.H` trong mô hình 3D). Các loại gối khác tiếp tục dùng giới hạn ngang của hai nhịp theo trục phân nhịp.
- Cập nhật 02/12/2026: `Has_Cover` dùng biên gối thật của toàn tuyến trong cùng kết quả render, truyền qua preview và bước áp cặp nối. Kiểm tra từng vùng cột mà thanh hoặc neo đi qua; cắt khoảng kiểm tra nhịp tại mép các cột ở cả hai đầu, kể cả cột kế bên gối đang nối. Không áp bề rộng nhịp hẹp cho neo còn trong cột; neo vượt mặt cột sang nhịp hẹp vẫn phải đạt giới hạn ngang của nhịp đó. Không thay chiều dài neo, vị trí thanh hoặc cấu hình dự án để cho phép nối. Giới hạn trong ca xác minh dưới đây đã được xử lý ở renderer ngày 02/12/2026 (mục "Neo thanh góc không vượt sang nhịp hẹp").
- Xác minh 02/12/2026 bằng renderer và Designer WPF chạy ngầm: D1 (trục A), tầng 2 của `Cong-trinh-mau-10-dam-da-luu.rcb26`, B220–400–220–220, H500, Ø18. Với đầy đủ cấu hình lưu trong tệp, cả I trên/dưới ở gối 2–3 vẫn không có cặp hợp lệ vì neo vượt cột sang nhịp hẹp. Bản sao dùng cấu hình neo mặc định tái hiện lỗi nhận vùng cột thành nhịp: I dưới có bốn cách ghép ở mỗi gối, hiện đỏ và nối được; I trên vẫn bị chặn. Kiểm tra riêng neo trong cột, vượt mép cột 10 mm ở cả hai hướng, cột hẹp, cột tầng mái, gối bê tông và gối dầm; đã kiểm tra Space, Undo/Redo giữ khung, dựng lại liên kết và lưu/mở bản sao. Tệp nguồn của người dùng giữ nguyên. Harness tại `D:\dinhdat_2027\Test\RCB\JoinCover-20261202`; chưa xác minh DWG native/KSD.
- `JoinPhysicalRows` giữ tọa độ gốc hai thân và hai đầu đoạn nối tại mép gối. Chiều dài cộng khoảng cách 3D của từng cạnh bằng API dùng chung. Hình CTK của thanh nối lệch hàng dùng hình tự do Type 0, trải các cạnh và góc đổi hướng ra 2D, giữ chiều dài thực; không nhận dạng nhầm thành mẫu uốn phẳng chuẩn. Hình trải không biểu diễn góc xoắn giữa các mặt phẳng; preview mặt bằng và dữ liệu 3D dùng tuyến thật. Khóa cấp hậu tố có tọa độ 3D tương đối để không gộp các thanh không gian khác nhau chỉ vì hình trải giống nhau.
- Lưu `RebarJoins` theo mã nhóm, chỉ số mảnh/thanh, gối và số lượng nguồn. Dữ liệu cũ có trường hướng được dựng lại theo hai mép gối. Trên bản sao render, giảm mỗi mảnh nguồn đúng một thanh và thêm mảnh nối N=1. Các thanh còn lại giữ nguyên vị trí ngang, không dàn lại theo số lượng đã giảm. Mặt cắt nội suy tọa độ ngang trên tuyến thật tại X đang xét, kể cả đoạn nối trong gối; mảnh nguồn N=0 không vẽ hoặc thống kê thành thanh còn lại. Renderer tiếp tục từ chối nguồn mất thanh, khác đường kính hoặc số lượng chưa đồng bộ với cặp nối; không tự sửa dự án trong lúc dựng.
- Khi sửa số lượng/đường kính trong Designer, bảng nhập dùng tổng số thanh của lớp nguồn trước nối: lớp 4Ø16 đã nối ba thanh vẫn hiện 4Ø16. `Update_Pieces` ghi số lượng mới cho lớp tại mảnh đang chọn, đồng bộ đường kính qua các lớp có cặp nối còn tồn tại và giữ số lượng của các lớp không được chọn. Giảm số lượng chỉ bỏ cặp có chỉ số thanh nguồn vượt số mới; các cặp còn lại giữ ID, gối và chỉ số ghép, cập nhật số lượng/đường kính nguồn rồi dựng lại bằng pipeline hiện có. Tăng số lượng không tự tạo cặp mới. Chọn một thanh đã nối sửa hai lớp nguồn của cặp đó; vẫn sửa được khi không còn thanh rời. Lỗi dựng phục hồi mọi lớp và liên kết, báo lỗi ở View; thành công ghi một bước Undo/Redo cho cả lượt.
- Trên làn có thanh nối, Designer đo bounds từng nhãn theo kiểu chữ hiển thị và tách theo phương ngang khi các nhãn gần nhau. Vị trí và định danh mảnh thép vẫn lấy theo đường thanh.
- Cấp hậu tố A, B… trên số gốc của mảnh trái sau bước cấp số bình thường; các thanh nối cùng số gốc và hình gia công dùng chung số hiệu. Không lấy số nguyên kế tiếp. Số hiệu được cập nhật cho cả hai nhóm nguồn, ghi chú, mặt cắt và bảng thống kê. Giữ số gốc của các thanh chưa nối.
- Thao tác nối đi qua `CommitBeamModel`, pipeline render chung và lịch sử Undo/Redo. Lỗi không nhận model/hình dở dang. Các cặp lưu độc lập giữa hai nhịp; một thanh nguồn không đồng thời thuộc hai cặp nối khác nhau.
- Mã chính: [clsRCB_RebarJoin](Services/clsRCB_RebarJoin.vb), [preview](Controls/ucRCB_RebarJoinPreview.xaml), [tích hợp Designer](Views/RCB/vRCB_BeamDesigner.RebarJoin.vb). Kiểm thử ngầm tại `D:\dinhdat_2027\Test\RCB\RebarJoin-20261125`: hai nhịp B300/B500 với 3/5 thanh, I/M/K/K3 trên/dưới, khác đường kính, lớp bảo vệ, số hiệu, CTK, lưu JSON/snapshot, cache, sự kiện bàn phím và Undo/Redo Designer. Chưa xác minh xuất DWG trực tiếp hoặc thao tác trong KSD.

## Breakpoint tại tim gối giữa — 25/11/2026

- Cập nhật 01/12/2026: gối giữa hai nhịp cùng B nhưng lệch tâm dầm trên mặt bằng (B/2 − Dx chênh quá 0,001 mm) được xử lý như gối đổi B. `molRender_Support.Is_Span_Plan_Changed` dùng chung cho chia thép chủ I (`Get_Support_Cut_Faces` với `includeWidthChanges`) và tạo mốc trên làn chọn; nhãn mốc là "lệch trục nhịp" khi cùng B, "đổi bề rộng nhịp" khi khác B. Trước đây thép I chạy thẳng theo tâm nhịp đầu nên ra ngoài bê tông nhịp lệch trục. Người dùng nối lại các thanh qua khung Nối thép; đầu thanh cùng cao độ không tự nối. Kiểm thử ngầm `CheckDx.ps1` tại `D:\dinhdat_2027\Test\RCB\RebarJoinLevelOffset-20261201`: hai ca cùng B300 với Dx nhịp sau 100 và 0 đều cắt thép tại gối 2, mọi thanh nằm trong bê tông ở giữa hai nhịp; các cặp thanh tại gối lệch 50 mm đều có tuyến nối hợp lệ.

- Mốc chọn trên các hàng thép đặt tại trục gối chung, thay chấm tròn bằng hình thoi vàng. Chênh tuyệt đối mặt trên vượt 50 mm tạo mốc trên các hàng thép trên; chênh đáy vượt 50 mm tạo mốc trên các hàng thép dưới. Hai nhịp khác B tạo mốc cho cả hai lớp. Các lý do tại cùng trục gộp vào một mốc.
- Khi tạo đầu thanh từ mốc này, dùng nút gối hiện có. Đầu cuối của thanh thuộc nhịp trái đo neo từ mép trái gối đi sang phải. Đầu bắt đầu của thanh thuộc nhịp phải đo neo từ mép phải gối đi sang trái. Chiều dài và hình neo lấy qua bộ dựng neo theo thiết lập và lớp bảo vệ hiện hành.
- Mốc có nguồn Manual được giữ khi tự nối thanh. Các trạm đã lưu ở mép gối tiếp tục dùng dữ liệu nguồn đã lưu và luồng dựng hiện có.
- Thép chủ I trên và dưới được chia thành các mảnh vật lý tại gối giữa hai nhịp khác B. Cập nhật 02/12/2026: M, K, K3 đi qua gối cũng được chia (mục Joint thép cho M/K/K3 ở đầu tài liệu). Hai đầu sinh do chia lấy mép gối phía nhịp làm gốc đo neo và dùng bộ dựng neo sau khi xác định chỉ số mảnh. Hàng I dùng mốc tim gối và khoảng lùi hiển thị hiện có; chiều dài và bảng gia công lấy hình học từng mảnh sau offset, neo và xử lý chiều dài.

## Breakpoint tại mép gối giữa — dữ liệu trước 25/11/2026

- Designer cho bật tắt neo tự động riêng ở đầu và cuối của thanh hoặc mảnh. Đầu ngoài lưu thiết lập ở nút nguồn. Đầu sinh do cắt lưu theo mảnh và lấy mốc thân của mảnh làm gốc đo L1. L2 đo chiều dài móc đứng. Khi bật lại tự động, đầu đó dùng lại bộ dựng neo của gối hoặc profile. L1/L2 mới nhập được giữ theo kích thước thực sau offset và cập nhật bảng gia công.
- Thanh chỉ còn một mảnh sau khi cắt vẫn dùng mốc đầu mảnh nếu đầu đó sinh tại gối hoặc profile. Với M ở gối cột hoặc vách giữa, khi chiều dài neo ngang kể cả lớp bảo vệ vượt gối, kiểm tra hành lang bê tông nhịp kề. Nếu hành lang vướng biên, giữ L1 bằng phần ngang tới mép gối đối diện trừ lớp bảo vệ và cộng phần L1 giảm vào L2 của cùng đầu mảnh. Móc trên bẻ xuống, móc dưới bẻ lên. Designer nhận và hiển thị hai kích thước sau khi dựng thành công. Nếu móc không đủ chỗ, hoàn tác lần nhập và báo lỗi ở đầu đang chỉnh.

- Designer dùng cùng cặp điểm biên với bước xác định điểm cắt thép của renderer. So sánh độ chênh tuyệt đối giữa mép cuối nhịp trái và mép đầu nhịp phải. Khi chênh trên 50 mm, thêm mốc B tại hai mép gối thực trên các hàng I, M, K và K3 của lớp tương ứng. Chênh đúng 50 mm giữ quy tắc liên tục.
- Xét biên trên và dưới độc lập theo hình học đã dựng, gồm gối lệch tim, nhịp xiên, nhấn tiết diện và đáy ngang của dầm móng. Gộp mốc trùng tọa độ; các mốc được thể hiện bằng ký hiệu hình học trên hàng chọn thép, không vẽ đường gióng breakpoint.
- Đầu thanh chọn tại mốc B lưu theo trạm cố định. Với gối lệch tim làm mép cuối nhịp trái vượt qua tim gối, renderer dùng biên nhịp trái tại đúng hoành độ đã chọn.
- Với thanh M kết thúc hoặc bắt đầu đúng trạm đã chọn tại mép gối, bước cắt qua gối giữ móc M liền thân tại trạm đó.
- Với đầu M tự động kiểu 2 đặt đúng mép gối đổi cốt và có thân đi từ nhịp kề, sau bước chia mảnh dùng lại bộ dựng neo tại gối theo chiều đi của đầu thanh. Mép đã chọn là gốc đo, đủ hành lang thì neo thẳng, vướng biên thì bẻ móc. Chiều dài gia công lấy theo tuyến thực, giữ đúng chiều dài neo đã dựng.
- Khi người dùng chọn cả hai mốc B ở hai mép của cùng gối giữa, bước cắt giữ thân M nằm trong gối. Với neo tự động, tọa độ X của hai mốc được giữ sau offset và chiều dài gia công lấy theo tuyến thực. Mặt cắt giữa nhịp chứa mốc đầu cung cấp cách bố trí ngang cho 3D và bảng gia công. Bề rộng tham chiếu lấy giá trị nhỏ hơn của hai nhịp kề.
- Nếu đoạn M giữa hai mốc B gặp thanh M cùng lớp, số lượng, đường kính và thiết lập cắt ở mép nhịp kề, đầu tiếp giáp tự động có thể bỏ mốc nối và gộp hai thanh. Bộ cắt dùng hình bê tông đã dựng để xác định mép nhịp nhận và tạo đầu neo bằng quy tắc gối đổi cốt. Với `123.json`, M trên 1Ø16 ở gối 4 thành một mảnh có móc 250 mm và chiều dài 2.100 mm.

## Neo thẳng qua gối giữa — 07/11/2026

- Với đầu neo sinh ra do cắt tại gối đổi cốt, xác định mảnh sau các bước chia rồi tính neo theo đường kính của mảnh. Hình neo sau làm tròn là cơ sở tính chiều dài gia công.

- Neo tự động tại gối cột/vách giữa được xét theo chiều đi của từng đầu thanh. Từ mặt gối phía thanh đến, thử đủ chiều dài neo tại cao độ thực đã offset. Nếu phần đầu hoặc lớp bảo vệ vượt mặt đối diện của gối, kiểm tra hành lang trong cả gối và biên thật của nhịp nhận, kể cả phần lớp bảo vệ sau đầu thanh.
- Nếu cả hành lang đủ chỗ thì giữ thẳng; từ 02/12/2026 hành lang còn xét mặt bằng cho nhóm có thanh góc (mục "Neo thanh góc không vượt sang nhịp hẹp"). Nếu hành lang vướng biên, dùng móc theo quy tắc của gối. Khi làm tròn móc ở gối giữa, làm tròn lên phần neo còn thiếu trước khi áp giới hạn hình học. Chọn làn móc dưới và kiểm tra chồng móc theo hình thực như trước.
- Đầu thẳng dùng hành lang qua gối được kiểm tra lại khi thử bù chiều dài cắt. Nếu đầu đó không đủ chỗ, thử đầu hợp lệ còn lại. Khi không bù được lên bội 50 mm, giữ tuyến neo hợp lệ trước khi bù và lấy chiều dài đo trên tuyến đó làm chiều dài cắt. Với nhóm neo căn hàng, khôi phục chiều dài và tuyến neo của nhóm trước khi dựng mảnh chính thức. Các kiểm tra neo, lớp bảo vệ và va chạm tiếp tục chạy trên hình cuối. Giữ đầu neo nhập tay và quy tắc riêng của gối đổ bê tông, đầu tự do, console và neo đứng cột mái.
- Dựng mới file mẫu 5 nhịp bằng renderer WPF rồi kiểm tra 36 đầu nhóm M/K/K3 ở gối 2–4. Kết quả có 27 đầu thẳng, 9 móc, đủ chiều dài neo sau khi làm tròn. Mảnh I trên số 28 tại gối 4 giữ móc. [Log dựng lại](<D:/dinhdat_2027/Test/RCB/RCB_2026/Tests/artifacts/five-type-beam/native-across-support-234.log>).
- Build Debug lõi và ứng dụng đạt. Bộ hồi quy neo đạt 612 kiểm tra, gồm gối giữa đồng cốt và chênh ±50 mm, cả hai chiều, trường hợp đầu K3 còn trong gối nhưng lớp bảo vệ sang nhịp nhận, chiều dài cuối và CTK. [Bộ kiểm tra](<D:/dinhdat_2027/Test/RCB/kcs_rcb_core/Tests/AnchorOverlap.Tests.cs>).

## Sửa biến móc K3 của RCB_NET cũ

- Nguồn: `D:/KCS-DevTeam/detaliing-softs/rcb/RCB Net/molDraw.vb`, nhánh thu móc đầu phải trong `Bar_Main_Bottom_Shaped`.
- Nhánh `D_Loc = 3` phải gán `cBar.I_Shape.J_L2` vào `dY3`. Gán vào `dY2` làm ghi đè chiều dài lớp K, trong khi cờ lớp K3 đã bật và `dY3` vẫn bằng 0. Chỉ sửa phép gán sai này, không sao chép các bất đối xứng khác của thuật toán cũ sang RCB mới.
- Đã build Debug `RCB Net.vbproj` với `BuildProjectReferences=false`; có các cảnh báo kiến trúc/references và biến chưa gán vốn có. `Tests/Run-LegacyHookVariablesTests.ps1` trích nguyên vòng thu móc từ tệp nguồn, biên dịch VB với dữ liệu kiểm tra và đạt 24 điều kiện: chỉ K, chỉ K3, cả hai thứ tự, khác gối và khác kiểu đầu. Chưa chạy trong AutoCAD cũ.

## Kiểm chứng RCB mới

- `molRender_Support.Process_Bottom_Anchorage` được gọi tại bước tính chiều dài mảnh dưới, sau offset/profile/neo gối và trước nhận tổng chiều dài, đường thép, số hiệu/ghi chú. Bỏ bộ phân làn ước lượng theo model để tránh dịch hai lần; neo trên giữ làn gốc của từng lớp.
- Mỗi làn giữ một đường chưa làm tròn và thử trên bản sao độc lập. Khi đổi làn, loại phần bù chiều dài của lần thử bị loại; chỉ nhận hình/chiều dài của lượt cuối. Builder bù chiều dài ở đầu profile/gối đổ bê tông đi qua cùng phép kiểm tra, không tự phục hồi làn neo thường đã bị chồng. Bỏ các cạnh mũi móc M chỉ để thể hiện khi so sánh thép trên.
- Tái hiện trước sửa: dầm một nhịp L5000, B300, H620, gối cột B300, trên 2Ø22/dưới 2Ø16. Bộ phân làn ước lượng cho phép móc ở cùng X; sau làm tròn, hai đoạn đứng bên phải chồng 10 mm. Bản mới giữ nguyên toàn bộ thép trên, dịch móc dưới bên phải từ X5120 vào X5090; đầu trái không chồng vẫn giữ X−120.
- Ca chống cộng dồn phần bù: L5011, H500, hệ số neo dưới 36 với Ø16, chỉ đầu trái chồng. Lượt thử bị loại đã bù 49 mm vào đầu phải; mang phần bù này sang lượt sau làm sai L_ORG thành 5920 và L_Cut thành 5950 mm. Bản mới dựng lại đường chưa làm tròn tại làn được chọn, đạt L_ORG5871 và L_Cut5900 mm, giữ góc bẻ đầu phải X5131.
- `Tests/Run-AnchorOverlapTests.ps1`: 475 kiểm tra đạt, gồm I/M/K/K3 có đường kính/chiều dài móc khác nhau, hai đầu, hai tỷ lệ 1/20 và 1/25, đảo thứ tự model, trường hợp không chồng, neo nhập tay, mốc cố định dùng neo tự động, CUT chênh cốt 200 mm, gối đổ bê tông, cạnh móc M hiển thị và gối B60 không đủ làn. Kiểm tra độc lập trên RenderPoints cuối, chiều dài/CTK thực, số lượng/đường kính và model nguồn; không dùng lại phép kiểm tra chồng của sản phẩm làm dữ liệu kỳ vọng.
- 136 kiểm tra thống kê và 207 kiểm tra cấp số hồi quy đạt. Core, kcs_rcb_app và kcs_rcb_oda build Debug đạt với các cảnh báo tham chiếu/thư viện có sẵn. Không sửa KSD/thư viện chung và chưa thử DWG native trong lượt sửa này.
- Đã xem ảnh renderer WPF thật: `Tests/artifacts/anchor-overlap/run-1ceaa4e03fcb43a8a98ca9a878b2ce3e/anchor-overlap-H500-1-25.png` và `anchor-overlap-H620-1-20.png`; dữ liệu ca cộng dồn tại `start-only-compensation.json`. Phạm vi triển khai là luồng dầm đầy đủ; chín mẫu dầm đơn giản dùng bộ dựng riêng và được kiểm tra hồi quy thống kê, không viết lại công thức mẫu trong thay đổi này.
