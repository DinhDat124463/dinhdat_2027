# Bố trí ghi chú dầm RCB

> Chuẩn hóa theo CodeX: 03/11/2026. Sản phẩm: kcs_rcb_app; module: kcs_rcb_core.  
> Loại tài liệu: Contract/thuật toán triển khai; không thay nguồn chuyên môn hoặc chứng nhận mọi backend.  
> KB cho người dùng/chatbot: [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md). Phân loại và mức chứng cứ: [Bản đồ tài liệu](TAI_LIEU_RCB.md).  
> Lượt này chỉ chuẩn hóa Markdown, không kiểm thử lại toàn bộ nội dung. Giữ ngày/nguồn/kết quả gốc; đề xuất chưa triển khai và kết quả cũ không tự trở thành tính năng hiện hành.

## Đặt đủ ghi chú trước khi rà va chạm

- Quy cách vòng số hiệu được người dùng sửa lại ngày 01/12/2026: bán kính bằng chiều cao chữ h sau nhân tỷ lệ, đường kính 2h; số hiệu giữ cỡ chữ và căn giữa hai chiều. Áp dụng cho mặt đứng, thép tách, đai, dầm mẫu, mặt cắt ngang và chi tiết nối dùng bộ dựng chung. Vòng trục định vị giữ quy cách riêng.
- Đầu đường ngang chạm mép vòng; khoảng đệm chữ đo từ mép vòng. Giữ chân chỉ trên thanh, nội dung số hiệu và dữ liệu thép. Các hàng I/M, K/K3 có khoảng tâm tối thiểu 2h, đồng thời chừa đủ chiều cao glyph thật, khe chữ trên đường ngang và đệm 0,2h. Khi phần chữ vừa trong bước 2h, hai vòng liên tiếp tiếp xúc; nếu chữ cần thêm chỗ thì lấy khoảng lớn hơn.

- Nếu chữ hoặc vòng số của ghi chú thép dọc chìa vào phạm vi X của cột kề nhịp, ưu tiên thử hướng ngược lại khi cả phần chữ và vòng nằm trong nhịp. Dùng cùng chân chỉ trên mảnh thép, tính lại khoảng hở bê tông rồi kiểm tra va chạm theo lượt hiện có. Vị trí kéo tay hợp lệ tiếp tục được ưu tiên.

- Với thép trong thân dầm, dựng đủ I/M/K/K3 theo mốc và đúng mảnh thép của các mục dưới. Ghi chú chống phình bắt đầu ở giữa thân thép. Sau khi có đủ cụm trên bản vẽ, rà chữ, vòng, đường dẫn, DIM và ký hiệu mặt cắt. Cụm đạt giữ vị trí ưu tiên.
- Chỉ các cụm còn vướng mới vào bộ dò theo thứ tự đã dựng. Cụm đạt và cụm đã xử lý giữ chỗ khi xử lý cụm tiếp theo, kể cả qua gối hoặc khác lớp thép. Các bước kiểm tra và bố trí DIM, trục và ghi chú Type3 sau đó vẫn xác minh bản vẽ đã ghép.
- Vòng dò dùng lại hình học và khung bao WPF của vật cản trong lượt hiện tại. Cặp nằm xa nhau được lọc theo khung bao. Các cặp còn khả năng chạm vẫn kiểm tra giao nét thật.
- Type3 một nhịp dùng lượt dò chung sau DIM trước. Nếu còn vướng, lượt cứu xét các cụm va chạm và những hàng phụ thuộc vì cùng chia khoảng thân thép. Nếu chỉ còn vướng hàng DIM gia cường trên, thử nâng nguyên hàng với số đo, trạm X và chiều dài chân được giữ. Chỉ nhận vị trí sau khi kiểm tra lại ghi chú và DIM.

## Vị trí ghi chú ở đoạn chỉ có lớp I — 06/11/2026

- Với mỗi đoạn dầm chỉ có thép dọc lớp I ở phía đang xét, đặt chân đường dẫn của ghi chú I tại vị trí **1/3 chiều dài đoạn**, tính từ đầu trái. Theo hình chiếu ngang, vị trí ưu tiên là `X_đầu + (X_cuối − X_đầu) / 3`. Xét phía trên và phía dưới độc lập.
- Nếu vị trí ưu tiên vướng DIM, ký hiệu mặt cắt hoặc ghi chú khác, dùng quy tắc né va chạm hiện có trong phạm vi đoạn chỉ có I. Chân chỉ vẫn phải nằm trên đúng mảnh thép. Các đoạn có cụm I+M hoặc ghi chú gia cường tiếp tục theo quy tắc bố trí tương ứng.
- Riêng Type 4, với I riêng ưu tiên giữa đoạn thân thép ngang bám theo mặt bê tông cùng phía và cùng cao độ. Xét phần ngang hai phía bậc độc lập, kể cả khi một mảnh chạy từ nhịp kế bên. Chân chỉ nằm trên đúng mảnh. Đo khoảng hở 100 mm từ mép gần nhất của chữ/vòng số đến mép bê tông tại vùng đặt ghi chú. Nếu mảnh chỉ còn phần xiên trong khoảng đang xét, dùng quy tắc I riêng theo thân thực.
- Ở đoạn đáy ngang thấp liền với dốc lên bậc của Type 4, mốc tự động của ghi chú I dưới dịch từ trung điểm khoảng bố trí về phía dốc 40 mm, tối đa bằng 1/4 chiều dài thân ngang khả dụng. Mốc này dùng cho vị trí số 2 trong mẫu nhịp 2–3 với thép trên 2Ø22 và dưới 2Ø16. Chữ/vòng vẫn cách mép bê tông 100 mm và vị trí tự động vẫn qua kiểm tra va chạm.

## Mốc ghi chú K/K3 theo phía gối

Đã triển khai ngày 07/11/2026 trong [bộ đặt cụm của lõi RCB](Services/clsRCB_RebarNotes.vb).

- Với mỗi gối, xét riêng thép trên và thép dưới trong từng nhịp kề gối. Đoạn chuyển giao K/K3 là phần giao theo X của hai thân thép thực ở phía đang xét. Cụm I/M có phần thân chung riêng.
- Mốc thử đầu tiên của chân chỉ K/K3 nằm cách **đầu đoạn chuyển giao gần gối 1/3 chiều dài đoạn**, theo hướng vào nhịp.
- **Phía trái gối:** đo 1/3 từ đầu phải của đoạn sang trái. **Phía phải gối:** đo 1/3 từ đầu trái của đoạn sang phải. Gối đầu hoặc cuối tuyến chỉ xét phía có nhịp.
- Ví dụ ở phía phải gối, thân K và K3 cùng bắt đầu ở X = 0 và lần lượt kết thúc tại 2.000 mm và 1.500 mm. Đoạn chung dài 1.500 mm nên chân chỉ ưu tiên tại X = 500 mm.
- Nếu thân K3 bắt đầu tại X = 300 mm và kết thúc tại X = 1.500 mm, giao thân là [300, 1.500] mm. Mốc bên phải gối là X = 700 mm.
- Xác định phía theo đầu mảnh neo vào gối hoặc thân thực tới vùng cover của mặt gối. Khi mảnh nằm lọt trong nhịp và thiếu mốc neo, xét đầu nhịp gần hơn. Nếu phần giao của một cụm có thể quy về cả hai đầu, chọn đầu gần phần giao hơn, hòa thì chọn đầu trái. Cách xử lý này giữ số cụm của pipeline hiện hành.

## Mốc ghi chú I và I/M theo sự có mặt của K/K3

Đã triển khai ngày 07/11/2026 tại cùng bước đặt cụm, kể cả khi pipeline thử lại ghi chú trước DIM và trục.

- Khi có I và M, còn K và K3 đều vắng mặt, chân chỉ cụm I/M ưu tiên ở **2/3 phần thân chung I/M**, tính từ đầu trái. Đoạn chỉ có I áp dụng mục vị trí ghi chú I riêng ở trên.
- Khi có K và K3 ở cùng phía gối và cùng phía thép trên hoặc dưới, chân chỉ của **I/M hoặc I riêng** ưu tiên ở **2/3** đoạn thân tương ứng, đo từ đầu đoạn gần gối theo hướng vào nhịp. Có M thì lấy phần thân chung I/M. Thiếu M thì lấy đoạn thân I riêng.
- **Phía trái gối:** đo từ đầu phải của đoạn sang trái. **Phía phải gối:** đo từ đầu trái của đoạn sang phải. Cụm K/K3 lấy mốc **1/3** trên phần thân chung K/K3 của chính nó.
- Khi lớp đang xét trong nhịp có thân chung I/M và có K, còn K3 vắng mặt, cụm I/M ưu tiên tại **2/3** thân chung tính từ đầu gần gối. Ghi chú K riêng ưu tiên tại **1/3** thân K thực trong nhịp, đo từ đầu gần gối của chính mảnh K. Nếu hai đầu có K, cụm I/M chọn gối gần trung điểm khoảng đang ghi hơn.
- Khi có K và K3, xét đầu gần trung điểm đoạn đang ghi hơn nếu cả hai đầu có gia cường. Chỉ áp dụng mốc theo cặp nếu tại đầu đã chọn có giao thân K/K3 thực. Trường hợp chỉ có K3 hoặc K và K3 nằm ở hai đầu khác nhau giữ mốc cũ.
- Mốc mới là vị trí thử đầu tiên. Khi profile yêu cầu thân ngang, giới hạn mốc trong khoảng ngang khả dụng đã chọn. Bước đặt cụm tiếp tục thử hai hướng, dịch 50 mm, thử mép/khe theo quy tắc của nhóm và kiểm tra chân chỉ trên đúng mảnh. Vị trí lưu tay hợp lệ và cách xử lý va chạm trình bày tiếp tục dùng luồng hiện có.
- Kiểm chứng bằng harness ngầm ở hai tỷ lệ 1:25 và 1:30. Xem [nhật ký triển khai và giới hạn](TONG_HOP_CHUC_NANG.md#mốc-ưu-tiên-chân-chỉ-thép-dọc-theo-gối--07112026).

## Thứ tự ghi chú thép dưới Type3 giật lên có đáy xiên — 07/11/2026

Đã triển khai trong pipeline dựng chung của RCB theo bố trí ghi chú đã chốt trên D2.

- Phạm vi là nhịp đầu Type3 có gối kê trái, bậc trên đứng và đáy đi từ đoạn ngang thấp qua đoạn xiên lên đoạn ngang cao. Dùng nhận diện hình học `Try_Get_Type3_Rising_Stations` hiện có. Các dạng Type3 khác tiếp tục theo quy tắc bố trí hiện hành.
- Với thép dưới của dạng này, dùng cùng thứ tự chọn cặp K/K3 với DIM, ưu tiên phần thân ngang chung dài nhất ở phía đáy cao. Nếu đặt được, ghi hai dòng trong một cụm tại cùng X, giữ số hiệu, quy cách và chân chỉ của từng mảnh. Sau đó mới đặt ghi chú riêng cho mảnh trên dốc hoặc mảnh còn lại. Trên D2, cụm ngang là thanh 4 và 5, còn ghi chú gia cường riêng trên dốc là thanh 3.
- Trên đoạn đáy xiên, mốc chân chỉ ưu tiên của mảnh thép chủ I là **1/3**, mốc của mảnh K riêng chạy xiên là **2/3**, tính từ đầu trái của đoạn dốc theo hình chiếu X. Nhận diện theo lớp, vị trí và hình học mảnh thép. Số 1 và số 3 là số hiệu của mẫu D2. Chân chỉ phải nằm trên đúng thân mảnh và qua bước kiểm tra va chạm hiện có.
- Ưu tiên giữ X mốc bằng cách thử hai chiều kệ và khoảng hở theo Y. Nếu chỉ vướng DIM gia cường dưới, bước bố trí nguồn thử đưa riêng hàng DIM đang va xuống dưới thân dầm và kiểm tra lại bằng renderer thật. Giữ các điểm đo, trị số và kiểu DIM. Với vị trí kéo đã lưu, khóa riêng của một hàng cũ được bỏ qua khi hàng đó đã thuộc cụm K/K3, để hai chân chỉ tiếp tục dùng chung X.
- Trên D2, dốc từ X 700 đến X 2.250 mm cho hai mốc X 1.216,667 và X 1.733,333 mm. Bản dựng WPF 1:25 cho cụm 4–5 dùng chung X 3.370 mm. Bố cục DIM đã chốt bỏ đoạn 1201 khỏi vùng hai ghi chú trên dốc. [Quy tắc DIM D2](THONG_NHAT_DIM_CAO_DO_DAM.md#dim-gia-cường-type3-theo-mẫu-d2--07112026). [Ảnh bản dựng WPF](<D:/dinhdat_2027/Test/RCB/kcs_rcb_core/Tests/artifacts/beam-note-length-matrix/regressions/shared-row-type3-rising-rebar-notes/D2-Type3-1-25.png>).

### Trường hợp đặc biệt của cụm I/M trên ở bậc giật lên — 12/11/2026

- Mẫu đã chốt vị trí cho D2 trong `kcs_rcb_app/DuLieuKiemTra/123.rcb26`. Khi thân ngang của hai mảnh I/M lớp trên ở cao độ đoạn thấp cùng kéo qua bậc đứng, đặt cụm trên phần thân chung **bên phải bậc**, trong vùng trống của phần dầm cao, ngay phía trên hai thanh. Đây là vùng người dùng đánh dấu đỏ trong mẫu.
- Gộp thành **một cụm hai dòng** với cột dẫn đứng chung tại cùng X trên phần thân ngang chung bên phải bậc. Hai kệ chữ quay sang phải, vòng số nằm phía phải. Mỗi dòng giữ quy cách, số hiệu và dấu chỉ trên đúng mảnh tương ứng. Trên D2, hai dòng là **2Ø22 số 6** và **2Ø16 số 8**. Nhận diện theo hình học và nhóm I/M, dùng số 6 và 8 để đối chiếu mẫu.
- Xác định tọa độ trong vùng đặt theo thân chung thực tế. Với cụm nằm trong thân dầm, đo khe đứng **100 mm** từ tim thanh thép cao nhất tại chân chỉ chung đến mép dưới thấp nhất của chữ hoặc vòng số. Kiểm tra va chạm cả cụm bằng luồng hiện có. [Mẫu D2 chạy hồi quy](<D:/dinhdat_2027/Test/RCB/kcs_rcb_core/Tests/Fixtures/D2-123-Type3-IM-6-8.json>).

## Xử lý va chạm ghi chú trên Type3 một nhịp — 07/11/2026

- Mặt đứng có thép trong thân kiểm tra chữ, vòng, nét DIM và phần kệ của đường dẫn với footprint WPF thật. Kiểm tra cả đường dẫn của một hàng với chữ và vòng của hàng kia trong cùng cụm gộp. Chân chỉ đứng đi qua nét thép để tới thanh được ghi và tiếp xúc của hai vòng cùng cột vẫn theo quy tắc hiện có.
- Khi bộ bố trí chung còn giao nét, thử dời kệ cả cụm theo Y hoặc X với chân chỉ giữ nguyên. Nếu cần né ngang, đoạn chuyển hướng đặt về phía ngoài thép và nối vào đoạn đứng tới chân chỉ. Có thể thử cột khác trên đúng mảnh khi chân hiện tại bị chặn. Mốc chân chỉ của ghi chú dưới dạng D2 và ghi chú đầu móc được giữ trong lượt bố trí lại này.
- Ghi chú chống phình cũng tham gia kiểm tra để chữ và vòng của chúng tránh thép, DIM và các cụm I/M/K/K3. Sau mỗi lần đổi vị trí, kiểm tra lại các nét trước khi dùng ứng viên. Nếu sau lượt bố trí cuối vẫn còn va chạm, trả lỗi bố trí qua `msg_error`.
- [Ma trận hồi quy một nhịp](<D:/dinhdat_2027/Test/RCB/kcs_rcb_core/Tests/Type3OneSpanNotes.Tests.cs>).

## Gộp I/M theo phần thân thép chung — 01/11/2026

- Với thép trên trong cùng một nhịp Type2, khi hàng I đã có trong cụm I/M, bỏ hàng I đứng riêng nếu trùng cả ID thanh lẫn ID mảnh. Số hiệu hiển thị dùng để đối chiếu bản vẽ. Ví dụ duyệt trên D4 giữ cụm 18–31 và bỏ các hàng 18 riêng cùng mảnh.
- **Thiết lập chung → Mặt cắt dọc** mặc định chọn **Tắt ghi chú I lặp**. Khi tắt, xét riêng thép trên và dưới trên toàn mặt đứng. Một hàng I đứng riêng chỉ bị ẩn nếu cùng ID thanh và ID mảnh đã có trong cụm I/M. Bỏ cả chữ, vòng số hiệu và nét chỉ của hàng lặp trước lượt rà va chạm. Giữ cụm I/M và các mảnh chỉ có ghi chú I riêng.

- Thay cách I ghi riêng cả nhịp và M ghi tại đầu móc bằng chia phạm vi thân thực trong từng nhịp: có I và M thì dựng một cụm hai hàng, chỉ có I thì ghi I, chỉ có M thì ghi M. Áp dụng độc lập lớp trên/dưới cho Default và Type1–Type4. Không gộp số lượng hoặc số hiệu giữa hai hàng, không thay hình học/chiều dài thép hoặc model đầu vào.
- Dùng chung `Draw_Bar_Notes_Ex_Collect_Intervals` và `Draw_Bar_Notes_Ex_Draw_Intervals` với K/K3. K/K3 giữ quy tắc bỏ hàng K riêng đã được ghi trong cụm; I/M giữ hàng riêng ở phần dư theo yêu cầu. Type2–Type4 chia theo hình chiếu X của thân từng mảnh thực, bỏ đoạn móc hiển thị; chân chỉ được nội suy trên đúng thân ngang hoặc xiên. Ưu tiên khoảng hẹp trước, chọn mảnh chưa ghi và nhịp chứa phần thân dài nhất; mảnh nối chỉ lấn ngắn sang nhịp bên cạnh không bị ép ghi lặp. Mảnh đã có ghi chú trong phần gộp không phải ghi lặp ở mọi khoảng dư, nhưng mỗi phần I riêng vẫn có ghi chú. K/K3 đặt trước I/M để giữ chỗ cho vùng gia cường ngắn.
- Mũi chỉ M chuyển lên thân thép, cùng kiểu đường dẫn/stick của I/K/K3. Không sinh thêm ghi chú đầu móc M. Điểm chỉ phải thuộc đúng thanh/mảnh, phạm vi tìm của I/M không mở rộng sang phần có thành phần khác. Giữ khoảng hở chữ/vòng với bê tông 100 mm; thử hướng và bước 50 mm như cũ. Khi bước này bỏ lọt khoảng hẹp, I/M thử thêm mép khung vật cản và trung điểm khoảng hở, rồi đo/kiểm tra lại bằng renderer thật.
- Với I/M trên dầm có profile, ký hiệu mặt cắt dùng envelope toàn cụm; DIM dùng từng primitive chữ/vòng/cạnh đường dẫn, không coi phần rỗng giữa các nét là vật cản. Giữ DIM gia cường dưới ở hàng trong thân dầm; bỏ bước đẩy hàng này qua các hàng DIM gối/trục vì tạo đường gióng xuyên ghi chú. Adapter dời hàng DIM bảo đảm `dim_foot` không âm và đảo `dim_side` khi hàng đi qua gốc đo, giữ điểm đo/giá trị/style. Không giảm chữ hoặc bỏ nét để đặt được ghi chú.
- Kéo/đảo chiều cụm I/M dùng chung cơ chế cụm K/K3, giữ riêng khóa ID thanh/mảnh. I riêng không được kéo vào phần I+M và ngược lại. Vị trí/chiều mới được lưu bằng hai hàng của cụm; các khóa ghi chú I/móc M cũ không khớp phạm vi mới được giữ trong model nhưng không tự chuyển đổi hoặc xóa. Vị trí mới không hợp lệ với mảnh/phần thân/ký hiệu mặt cắt được bỏ qua ở đầu ra render, giữ bố trí tự động.
- Kiểm tra cả hai chiều giữa glyph ghi chú và đường dẫn đã đặt; cho phép giao các đường dẫn khi không xuyên chữ/vòng. Không nhận ứng viên còn giao glyph. Khi ký hiệu mặt cắt chặn hết một khoảng thân ngắn, cho đặt ghi chú rồi dời riêng chữ/vạch mặt cắt theo Y, giữ nguyên X/trạm cắt, số và cỡ chữ; đo lại với ghi chú, DIM và ký hiệu khác. Chữ cao độ giao trục được dịch sang phải bằng kéo dài kệ, giữ chân block/cao độ.
- Type3 đặt DIM chiều cao và DIM chênh bậc về hai phía riêng của gốc đo; ở gối giữa, cột DIM chiều cao nằm phía trong gối để không xuyên DIM gia cường nhịp trước. Giữ giá trị và điểm đo. Không sửa KSD hoặc thư viện dùng chung.

### Xóa một hàng ghi chú trong Design

- Bấm chọn hàng ghi chú thép dọc I/M/K/K3 rồi nhấn Delete. Chỉ bỏ chữ, vòng số, đường dẫn và dấu chân của hàng được chọn. Mỗi hàng có đường dẫn tới mảnh thép của nó, nên hàng còn lại trong cụm giữ đường dẫn gốc.
- Lưu khóa gồm định danh hàng và ID thanh/mảnh trong dữ liệu dầm. Luồng dựng chung áp dụng danh sách hàng đã xóa sau khi bố trí, đồng thời giữ các chỉnh sửa vị trí đã lưu của những hàng còn hiển thị. Thao tác ghi một bước hoàn tác trong Design.

### Kiểm chứng I/M

- Sau sửa 47 ca chưa đạt: ma trận gốc đạt 60/60 với ghi chú bật và Main đủ 5 tầng × 12 dầm. Tệp và thép đầu vào đối chiếu SHA256; thép sau dựng so chính xác với snapshot `RenderedBars` từ DLL trước sửa, không chỉ so hai lượt cùng DLL. Kiểm tra mọi mảnh hiển thị có ghi chú, đúng chân chỉ/số hiệu/quy cách, I/M tại phần thân chung, I riêng, DIM–DIM/DIM–ghi chú/trục/tên bằng validator và footprint renderer thật, glyph–glyph và route–glyph giữa các ghi chú. Đo từng cạnh polyline, không lấy hình chữ nhật rỗng của cả đường dẫn L làm nét. Không dùng phép đo xoay Y của chữ ngang cho DIM xoay.
- Hồi quy 25 mẫu đồng nhịp/biến thể sau sửa đạt 669.582 kiểm tra; DIM origin/row/value/style đạt 1.012, D1 I/M 8.950, mặt cắt 846, split presentation 193, trục/chia 309 và Main 93. Ảnh đại diện đã xem từ WPF thật ở bộ `Bo_60_truong_hop_2026-11-01_Da_sua/Anh`; không kiểm chứng DWG native trong lượt này.

- `Tests/Run-IMNotesTests.ps1 -ArtifactName final-check`: 547.562 kiểm tra đạt. Có 20 mẫu Default/Type1/Type2/Type3/Type4 × 1/2/3/5 nhịp, hai lớp; thêm I-only tỷ lệ 30, M ẩn và Type4 H650/H750/tỷ lệ 30: tổng 25 mẫu tích hợp. M-only còn được kiểm tra riêng tại module ghi chú với hình học từ renderer thật, vì bản vẽ mặt cắt đầy đủ yêu cầu thép chủ I hợp lệ.
- Kiểm tra độc lập thành phần I/M tại chân chỉ từ đường thép cuối, điểm chỉ thuộc đúng mảnh, số hiệu/quy cách từng hàng, phần I riêng còn đủ, model/thiết lập bất biến. Trên 20 mẫu chính, bật/tắt ghi chú cho cùng dữ liệu cho kết quả RenderedBars giống hệt; DIM giữ mọi thuộc tính ngoại trừ `dim_foot` được bố trí lại. Kiểm tra khung chữ/vòng/nét với primitive DIM từ renderer chung và ký hiệu mặt cắt; có kiểm tra kéo cụm, khôi phục vị trí và từ chối kéo I riêng vào phần gộp.
- Snapshot DLL trước sửa tại `Tests/artifacts/im-notes/baseline-bin` không qua ca đầu vì vẫn sinh ghi chú móc M; DLL mới qua các ca trên. Ảnh WPF thật đã xem: `Tests/artifacts/im-notes/final-check/Default-1.png` và `Type4-1.png`; đủ năm loại có ảnh riêng cùng thư mục. Chưa kiểm chứng DWG thật trong lượt này.
- Hồi quy D1 được cập nhật theo hợp đồng mới, không còn yêu cầu ghi tại mũi móc: 8.950 kiểm tra đạt; envelope cụm K/K3 với ký hiệu mặt cắt: 846 kiểm tra đạt; DIM/bố trí đoạn chia: 193 kiểm tra đạt.
- Main với DLL mới đạt 93 kiểm tra chọn vùng/tỷ lệ/chia/lưu/rollback; hồi quy Designer đạt 325.934 assertion, gồm 114 kiểm tra khởi tạo/DIM. Core và ODA build Debug đạt; app build tại `kcs_rcb_app/bin/IMNotesReview` để giữ phiên người dùng đang mở. DLL core trong bản app này và ODA được đối chiếu SHA256 trùng bản core đã kiểm chứng. Warning thư viện/đường dẫn tham chiếu có sẵn vẫn còn.

## Tách cụm K/K3 khỏi ký hiệu mặt cắt — 30/10/2026

- Người dùng xác nhận lỗi D1 là cụm ghi chú 4–5 quá sát ký hiệu mặt cắt 2, khiến số 2 nằm lọt giữa đường dẫn. Cần tách cả cụm, giữ nguyên vị trí ký hiệu mặt cắt và hình học thép. Không sửa KSD hoặc thư viện dùng chung.
- Kiểm tra từng nét/chữ riêng lẻ chưa đủ: ký hiệu có thể nằm trong khoảng trống giữa các thành phần của cụm dù không có nét xuyên trực tiếp qua glyph. Vì vậy, khi xét với ký hiệu mặt cắt, dùng envelope của toàn cụm gồm chữ, vòng số và các nhánh dẫn. Các ký hiệu mặt cắt vẫn là những vật cản riêng tại từng vị trí, không gộp các số 2 ở xa nhau thành một khung lớn.
- `Draw_IM_Notes_Ex_Get_Bounds` bổ sung tùy chọn bao trọn cụm bằng bounds thực đã quy về Y hướng lên. `Draw_IM_Notes_Ex_Place_Group` thử hướng trái/phải và dịch X theo bước 50 mm hiện có trong phạm vi hợp lệ của mảnh thép; không dừng sớm chỉ vì gặp mức giao tăng tại một vị trí gần.
- Không nhận fallback còn bao trùm ký hiệu mặt cắt. Nếu không tìm được chỗ hợp lệ thì trả lỗi qua `msg_error`, không bỏ cụm thép hoặc coi bản vẽ thiếu ghi chú là thành công. Giữ khoảng hở với bê tông đúng 100 mm theo quy tắc hiện hành.
- D1 còn có dữ liệu vị trí kéo tay đã lưu. Ứng viên từ vị trí này phải qua cùng kiểm tra envelope trước khi được nhận; lượt áp lại vị trí sau dựng cũng không được kéo cụm trở lại bao quanh ký hiệu mặt cắt. Vị trí lưu không hợp lệ với ký hiệu sẽ được bỏ qua trong đầu ra render để dùng bố trí tự động. Không ghi đè hoặc xóa dictionary vị trí trong model/tệp người dùng.
- Không sửa số hiệu, nội dung chữ, kích thước chữ, điểm đo DIM, vị trí cắt hoặc thanh thép để né lỗi. Giữ chính sách xử lý các ghi chú khác hiện có; phạm vi sửa này là quan hệ giữa cụm ghi chú dọc và ký hiệu mặt cắt, không tuyên bố đã xử lý mọi loại va chạm trên toàn bản vẽ.

## Kiểm chứng

- Fixture tái hiện lấy riêng model D1 và cấu hình dựng đã lưu, không chứa đường dẫn tệp dự án: `kcs_rcb_app/Tests/Fixtures/D1-note-section-overlap.json`. Bộ kiểm tra không đọc/ghi lại tệp dự án gốc.
- Ca gốc có bốn nhịp L=5.000 mm, B=300 mm, H=500 mm, tỷ lệ 25, offset ký hiệu mặt cắt trên/dưới 2/−2. Dựng đủ chữ và nét từ renderer hiện có; ảnh đối chiếu tập trung vào cụm 4–5 và ký hiệu 2 tại trục 2.
- `kcs_rcb_app/Tests/Run-NoteSectionOverlapTests.ps1`: 846 kiểm tra đạt, gồm đủ 4 cụm K/K3 với 24 ký hiệu mặt cắt, tỷ lệ 25/30, vị trí kéo tay gốc và ±50 mm, trường hợp không có vị trí lưu, render lặp không trôi, model/dictionary đầu vào bất biến, giữ hình học thép và các primitive DIM/bê tông/ký hiệu cắt khi chỉ đổi vị trí ghi chú.
- Cùng ca kiểm tra trên snapshot DLL trước sửa tái hiện lỗi tại `RCB_SECTION_LABEL_2` trong cụm `RCB_TOP_KK3_NOTE_1_SUPPORT_1_RIGHT_0`; DLL đã sửa đạt. Kiểm tra độc lập dựng envelope từ primitive/glyph, không gọi lại hàm chấm va chạm đang sửa.
- Hồi quy chia/bố trí/render hiện có đạt 1.037 kiểm tra. Core/RCB/ODA build Debug thành công; không sửa thư viện chung hoặc KSD.
- Đã xem ảnh WPF từ renderer thật ở vùng trục 2 của D1 sau sửa: `kcs_rcb_app/Tests/artifacts/note-section-overlap/d1-fixed.png`. Ký hiệu 2 nằm ngoài cụm 4–5, các vòng số K/K3 vẫn tiếp xúc theo quy tắc cũ. Chưa mở DWG thực trong lượt kiểm chứng này.

## D1 mới: không đủ chỗ ghi chú M phía dưới — 30/10/2026

- Đã tái hiện đúng thông báo trong ảnh trên snapshot D1 mới từ dự án hiện có, bật ShowMiddleBarNotes để đi vào nhánh ghi chú đầy đủ giống lỗi. Fixture riêng: kcs_rcb_app/Tests/Fixtures/D1-m-hook-no-space.json; không ghi lại tệp dự án người dùng.
- Nguyên nhân thứ nhất: ghi chú M khóa cả độ dịch của chữ/cột dẫn về 0 khi khóa mũi chỉ tại đầu móc. Đồng thời envelope toàn route M gấp khúc chặn cả khoảng trống không có nét. M là ghi chú riêng một đầu móc: nay dùng Try_Place_Note hiện có để di chuyển chữ/cột dẫn trong mảnh, khóa nguyên mũi chỉ, bẻ route và giữ mép glyph/vòng cách bê tông 100 mm. Kiểm tra từng glyph/vòng và từng cạnh route với ký hiệu mặt cắt; không nới quy tắc envelope cụm K/K3 đã chốt.
- Sau khi M qua được bước bố trí, D1 còn lộ lỗi K dưới: khoảng ưu tiên 4200–4250 mm chỉ rộng 50 mm, mặc dù mảnh cho phép 750–4250 mm. Nếu khoảng ưu tiên không đặt được, dùng lại cùng bộ tìm vị trí trên giao của mảnh thực và nhịp hiện tại, giữ kiểm tra đúng thanh/mảnh, Y, thông tin và số hiệu. Tại mỗi X thử cả hai chiều chữ thay vì chỉ thử chiều đảo tại X ban đầu.
- Không thay thép, đầu móc, số hiệu, vị trí ký hiệu mặt cắt, DIM hoặc vị trí kéo tay đã lưu trong model. Không sửa thư viện dùng chung/KSD. Trường hợp thật sự không có chỗ hợp lệ vẫn trả lỗi qua msg_error.
- kcs_rcb_app/Tests/Run-MHookPlacementTests.ps1 đạt 23.374 kiểm tra: D1 bốn nhịp 5000, B300/H500, tỷ lệ 25/30, vị trí lưu gốc/±50/không lưu; đủ ghi chú M và K/K3, mũi M trùng đầu RenderPoints, không stick, route gấp khúc, cột chữ trong mảnh, glyph cách bê tông 100 mm, chữ/nét M không xuyên ký hiệu, K/K3 không bao ký hiệu, giữ dữ liệu/geometry và render lặp không trôi. Hồi quy D1 cũ 846 kiểm tra vẫn đạt.
- Core/RCB/ODA build Debug thành công. Đã xem ảnh WPF thật vùng cuối nhịp 1 tại kcs_rcb_app/Tests/artifacts/m-hook-placement/d1-m-hooks-fixed.png. Ảnh có đủ ký hiệu mặt cắt 3 và ghi chú M số 2 tại đầu móc. Chưa kiểm chứng DWG; phạm vi kiểm tra này không kết luận đã sửa mọi va chạm DIM hoặc ghi chú khác.
- Chạy bổ sung hồi quy chia/bố trí/render sau sửa: 1.037 kiểm tra đạt.

## Phương án 2 — tách thép dọc khỏi thân bê tông (thống nhất bố cục, chưa triển khai) — 01/11/2026

- Phương án 1 giữ cách thể hiện hiện có. Người dùng yêu cầu xem trước phương án 2, chưa cho phép code chức năng.
- Phương án 2 bỏ hình thép dọc trong thân bê tông: thép lớp trên đưa lên phía trên dầm, thép lớp dưới đưa xuống phía dưới dầm. Không vẽ thêm bản sao thép dọc còn nằm trong bê tông.
- Ảnh xem trước dùng để trao đổi bố cục, không phải kết quả renderer sản phẩm đã triển khai. Cách xếp hàng, khoảng cách và chi tiết ghi chú sẽ tiếp tục chốt sau khi duyệt ảnh; không tự coi là đã thống nhất.
- Chỉ cập nhật tài liệu và tạo ảnh minh họa; không sửa code, KSD hoặc thư viện dùng chung.

### Bổ sung DIM định vị thanh của phương án 2 — 01/11/2026 (chưa triển khai)

- Người dùng chốt thêm DIM định vị đầu/cuối từng thanh thép đã tách rời theo tim trục gối; không chỉ kéo đường dóng trục qua các hàng thép.
- Tiếp tục render ảnh minh họa để duyệt cách thể hiện, chưa code chức năng. Giá trị và cách xếp tầng DIM trong ảnh là minh họa, chưa phải quy tắc thuật toán đã triển khai.

## Hai cách thể hiện thép dọc trong Designer — đã triển khai 01/11/2026

- Trong Thiết kế dầm → Cài đặt có ComboBox Cách thể hiện thép dọc: 1 · Thép trong bê tông và 2 · Tách thép trên / dưới. Lựa chọn lưu riêng ở cSTR_RCB_INFO.ShowDetachedLongitudinalBars; dữ liệu cũ mặc định phương án 1. Đổi trên bản sao qua CommitBeamModel, hỗ trợ Undo/Redo, hủy và rollback khi dữ liệu hoặc bố trí không hợp lệ; không ghi vào thiết lập chung.
- Phương án 2 dùng primitive của từng mảnh đã dựng, giữ X, hình dạng/móc/độ cong, metadata bar/piece, số hiệu, số lượng và đường kính. Thép trên dịch lên, thép dưới dịch xuống; bỏ hình và ghi chú dọc cũ trong bê tông. Chống phình có hàng tách riêng bên dưới. Giữ đai và các thông tin bê tông/trục/cao độ/mặt cắt. RenderedBars/model vật lý và hình 3D không bị dịch theo hình minh họa.
- Mỗi mảnh có số/vòng/quy cách và DIM X từ đầu/cuối mảnh đến tim gối gần nhất. DIM giữ giá trị mm, tỷ lệ hiệu lực và điểm đầu mảnh; bỏ đoạn đo bằng 0, dùng Add_DIM_X và renderer hiện có. Không vẽ lại thanh hoặc DIM thành primitive tự chế. Định danh ghi chú/DIM bao gồm bar và piece, giữ liên kết với mảnh nguồn.
- Bố trí hàng theo footprint thật gồm glyph, nét dày, cung và toàn bộ DIM từ renderer. Mỗi hàng cách phần đã dựng ít nhất 100 mm; tính lại footprint và kiểm tra sau dịch. DIM/chữ/nét trong hàng dùng Validate_Layout hiện có, chỉ tăng khoảng đặt DIM khi cần; không đổi giá trị/điểm đo, chữ hay hình thép. Không đặt được thì trả msg_error và không nhận đầu ra dựng dở/cache mới.
- Các làn chọn thép của Designer đặt ngoài toàn bộ footprint của hình tách rời để không đè thanh, ghi chú hoặc DIM. Vị trí thao tác chỉ đổi Y; ID, trạm và dữ liệu dầm giữ nguyên. Phương án 1 giữ cách đặt làn cũ.
- Phương án 1 dùng luồng ghi chú cũ; phương án 2 kiểm tra cụm tách mới sau khi dựng/kiểm tra thanh, gối, bê tông, mặt cắt và đai. Vị trí ghi chú kéo tay của phương án 1 vẫn lưu nguyên trong model. Ghi chú số/quy cách là thành phần của phương án 2 nên checkbox ghi chú được khóa bật trong phương án này; trở về phương án 1 khôi phục lựa chọn cũ mà không sửa cấu hình chung.
- Lõi render dùng chung đưa cách thể hiện đã chọn vào bản vẽ tầng/Main và payload CAD. Tên dầm đơn giản đặt dưới bounds mới thay vì tọa độ tên cố định của mẫu cũ. Đã kiểm tra nội dung payload và bounds tên bằng renderer thật; chưa kiểm chứng DWG native hoặc tổ hợp chia khung với phương án 2. Không sửa KSD hoặc thư viện dùng chung.
- Run-DetachedBarsTests.ps1 đạt 2452 kiểm tra: Default/Type3/Type4 ở tỷ lệ 20/25/50, tỷ lệ riêng hình dọc/mặt cắt, dầm móng, H800/chống phình, chín mẫu nhập nhanh, dữ liệu D1 thực có thép bổ sung khi tệp fixture có sẵn; giữ X và mọi tọa độ tương đối/móc, không còn đỉnh thép dọc trong bao bê tông, chiều dài/số hiệu/mặt cắt không đổi, native DIM theo trục, render lặp không trôi, Mode 1 quay lại khớp chính xác, JSON, Main/CAD/title, giao diện, Undo/Redo, lỗi hình học, hủy và làn thao tác. Các số kiểm tra dữ liệu không phải số ca hình học độc lập. Đã xem ảnh WPF thật Tests/artifacts/detached-bars/designer-detached.png và designer-presentation-options.png; ảnh minh họa AI trước đó không phải bằng chứng triển khai.
- Kiểm chứng cuối: core/app/ODA build Debug đạt; đồng bộ DLL/PDB core mới nhất vào hai đầu ra ứng dụng và xác nhận cùng SHA-256. Bộ Main đạt 93 kiểm tra bound/tỷ lệ/chia/lưu/rollback. Hồi quy Designer phương án 1 đạt 325944 assertion nền và 114 kiểm tra startup/DIM/ghi chú. Cảnh báo thư viện/reference có sẵn giữ nguyên.
