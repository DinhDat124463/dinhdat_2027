# Tổng hợp chức năng RCB 2026

Tệp chạy ứng dụng là `kcs_rcb_app.exe`. Dự án tiếp tục dùng định dạng `.rcb26` và các thiết lập RCB đã lưu.

Mỗi chức năng có một mục ghi vị trí mở, điều kiện nếu cần và các bước thực hiện. Khi chức năng thay đổi, cập nhật trực tiếp mục tương ứng. Hỏi đáp dùng các mục có dòng **Xác minh:** Đã xác minh.

## Tạo file mới
- **Vị trí mở:** Tệp → Tạo file mới, nút Tạo dự án mới trên trang bắt đầu hoặc Ctrl+N.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Mở lệnh để vào Danh sách tầng. Dự án mới có sẵn Tầng 2 ở cao độ +3.900 m.
2. Kiểm tra danh sách tầng. Dùng Thêm tầng nếu cần.
3. Bấm Hoàn thành để vào vùng làm việc.

## Mở file
- **Vị trí mở:** Tệp → Mở file, nút Mở dự án trên trang bắt đầu hoặc Ctrl+O.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Trong hộp thoại KCS, chọn tệp .rcb26 ở chế độ Mở thông thường hoặc chọn dự án để mở tệp .rcb26 lưu gần nhất.
2. Bấm Mở. Dự án gần đây cũng có thể mở bằng cách bấm vào dòng của dự án trên trang bắt đầu. Dòng đổi màu khi rê chuột lên. Dung lượng file hiển thị dưới thời gian mở ở bên phải; file đã mất hoặc không đọc được thông tin hiện dấu “—”.
3. Có thể dán đường dẫn đầy đủ của tệp .rcb26 hoặc .rcbc4 vào ô tìm kiếm trên trang bắt đầu rồi nhấn Enter. Đường dẫn có dấu ngoặc kép bao quanh được chấp nhận; khi gõ thông thường, ô vẫn lọc danh sách dự án.
- Kiểm tra bổ sung: đã kiểm thử gửi đường dẫn bằng Enter, lọc và hover trên UserControl WPF; chưa kiểm thử mở tệp đầu-cuối của thao tác Enter trong ứng dụng do build bị lỗi ở module cấp phép.

## Lưu và Lưu thành
- **Vị trí mở:** Tệp → Lưu (Ctrl+S) hoặc Tệp → Lưu thành (Ctrl+Shift+S).
- **Điều kiện:** Có dự án đang mở.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Chọn Lưu để ghi thay đổi vào dự án hiện tại, hoặc Lưu thành để chọn tệp khác.
2. Trong hộp thoại KCS, chọn thư mục và tên tệp .rcb26 ở chế độ Lưu thông thường, hoặc chọn dự án để lưu một phiên bản mới.
3. Khi Lưu hoàn tất, phần mềm báo “Đã lưu — HH:mm:ss”, là thời điểm hoàn tất lệnh. Nếu dữ liệu không thay đổi và tệp hiện tại còn tồn tại, phần mềm bỏ qua ghi lại tệp và vẫn hiện thông báo này. Lưu thành vẫn ghi vào tệp được chọn.

## Mở file RCBc
- **Vị trí mở:** Tệp → Mở file RCBc.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Chọn tệp .rcbc4 trong hộp thoại KCS.
2. Kiểm tra số tầng và số dầm trong hộp kết quả.
3. Khi lưu lần đầu, chọn tên tệp .rcb26 mới.

## Về trang chủ
- **Vị trí mở:** Tệp → Về trang chủ.
- **Điều kiện:** Có dự án đang mở.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Chọn Về trang chủ.
2. Nếu được hỏi về thay đổi chưa lưu, chọn Lưu, Không lưu hoặc Hủy.

## Danh sách tầng
- **Vị trí mở:** Dầm → Danh sách tầng.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Mở Danh sách tầng.
2. Nhập tên tầng và Cao độ (m) rồi bấm Thêm tầng. Để sửa hoặc xóa, chọn tầng rồi bấm Cập nhật tầng hoặc Xóa tầng.
3. Bấm Hoàn thành để xác nhận danh sách.

## Nhập nhanh danh sách tầng
- **Vị trí mở:** Dầm → Danh sách tầng → Nhập nhanh.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Bấm Nhập nhanh và nhập chiều cao tầng theo mét. Có thể nhập một chiều cao hoặc dùng dạng N*H cho N tầng cùng chiều cao. Nối các nhóm bằng dấu cộng.
2. Xác nhận để thêm các tầng vào danh sách.
3. Bấm Hoàn thành trong Danh sách tầng để áp dụng.

## Dầm đầy đủ
- **Vị trí mở:** Dầm → Thêm dầm → Dầm đầy đủ.
- **Điều kiện:** Có tầng đang chọn.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Mở Dầm đầy đủ. Với tên tầng dạng Tầng n, RCB gợi ý tên dầm theo số tầng và số thứ tự còn trống. Ví dụ ở Tầng 2, RCB gợi ý D2-1, D2-2… Nhập thông tin hình học, nhịp, gối và cốt thép trong Thiết kế dầm.
2. Kiểm tra bản xem trước rồi bấm **Hoàn thành**. RCB chọn dầm vừa thêm trong danh sách của tầng và hiển thị bản vẽ dầm.

Trong chế độ bố trí cốt thép Tùy chỉnh, chọn thanh trên bản vẽ rồi gõ số nguyên dương trong ô Số lượng và nhấn Enter hoặc chuyển sang ô khác để xác nhận. Danh sách Số lượng chỉ là gợi ý theo bề rộng dầm. Số nguyên dương nhập tay được giữ nguyên cho thanh hoặc mảnh thép đang chọn, không giới hạn theo bề rộng hay sức chứa và không tự xóa thép gia cường khi đổi số lượng thép chủ. Có thể nhập cùng đường kính bằng ký hiệu như 3D16 trong ô Nhập nhanh. Ghi chú ngay dưới ô là “Nhập nhanh 2D18 cho 2 thanh Ø18”.

Với lớp đã nối thép qua gối, bảng nhập vẫn hiện tổng số lượng và đường kính của lớp: 4Ø16 đã nối ba thanh vẫn hiện **4Ø16**. Nhập số lượng mới để sửa cả lớp tại nhịp đang chọn. Đổi đường kính đồng bộ các lớp đang nối liền với lớp đó; số lượng ở lớp không chọn được giữ nguyên. Giảm số lượng chỉ gỡ cặp nối thuộc thanh bị bỏ, giữ các cặp còn lại; tăng số lượng không tự nối thêm. Có thể bấm thanh đã nối để sửa hai lớp nguồn, kể cả khi mọi thanh đã nối hết. Bản vẽ cập nhật ngay; lỗi có thông báo và giữ dữ liệu trước khi sửa. Dùng Ctrl+Z/Ctrl+Shift+Z để hoàn tác/làm lại cả lượt.

## Dầm mặt cắt
- **Vị trí mở:** Dầm → Thêm dầm → Dầm mặt cắt.
- **Điều kiện:** Có tầng đang chọn.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Mở Dầm mặt cắt rồi nhập thông tin mặt cắt và cốt thép. Trong kiểu bố trí Tùy chỉnh, nhập số nguyên dương cho các nhóm I, M, K và K3 đang dùng. Số nhập tay không bị giới hạn theo bề rộng B hoặc số thanh hàng ngoài cùng. Thép M giữ điều kiện hai mặt cắt và ít nhất hai thanh chủ.
2. Bấm Lưu và tiếp tục để thêm dầm và nhập dầm kế tiếp, hoặc Lưu và kết thúc để thêm dầm và đóng cửa sổ.

## Hiệu chỉnh dầm
- **Vị trí mở:** Dầm → Hiệu chỉnh hoặc nhấp đúp dòng dầm.
- **Điều kiện:** Có dầm trong danh sách.
- **Xác minh:** Đã xác minh

Hàng nhập phía trên căn trái, gồm Tên dầm, Số lượng, Chiều dài nhịp và Tên trục định vị. Các ô tên dầm và chiều dài nhịp tự co khi thu hẹp cửa sổ.

**Các bước:**
1. Chọn dầm rồi bấm Hiệu chỉnh, hoặc nhấp đúp dòng cần sửa.
2. Chỉnh thông tin trong cửa sổ tương ứng với loại dầm.
   Trong Thiết kế dầm, bấm vào một nhịp hoặc gối trên hình để chọn. Nhịp hoặc gối đang chọn có viền xanh và được phủ mờ màu xanh để dễ nhận biết; lớp phủ chỉ hiển thị trên màn hình, không in và không xuất sang CAD.
   Với gối **Cột**, **Cột tầng trên cùng** hoặc **Gối đổ bê tông sẵn**, ô **H mặt bằng (mm)** là kích thước gối vuông góc tuyến dầm trên mặt bằng joint. Nhập H lớn hơn 0 rồi nhấn Enter để cập nhật đường bao gối trên hình joint; có thể Hoàn tác/Làm lại thay đổi này.
   Khi chọn gối **Dầm đỡ**, H tự lấy bằng chiều cao tiết diện lớn nhất của hai nhịp tiếp giáp; gối đầu/cuối lấy H của nhịp kề duy nhất. Ô H hiển thị giá trị tự động và cập nhật khi sửa chiều cao nhịp.
   Trong phần sửa nhịp, ba nút **←**, **Giữa**, **→** cạnh ô Dx căn mép trái, tim hoặc mép phải của nhịp theo **gối đầu nhịp** trên mặt bằng. Căn mép dùng H mặt bằng của gối Cột, Cột tầng trên cùng hoặc Gối đổ bê tông sẵn; với Gối kê đầu dầm, căn mép theo bề rộng B của dầm. Khi gối đầu nhịp là Vách, Dầm đỡ, Console hoặc không có gối, hai nút **←** và **→** bị khóa và tooltip nêu lý do; chỉ dùng được **Giữa** hoặc nhập Dx trực tiếp. Khi hai gối khác kích thước, giá trị căn lấy theo gối đầu và dùng suốt nhịp. Chọn nút để cập nhật riêng nhịp đang chỉnh.
3. Với dầm đầy đủ, kiểm tra bản xem trước rồi bấm **Hoàn thành**. Danh sách của tầng và bản vẽ dầm hiển thị các thay đổi vừa xác nhận. Với các loại dầm khác, xác nhận trong cửa sổ tương ứng. Nếu cửa sổ Thiết kế dầm được mở từ phần mềm khác đã tích hợp, kết quả được trả về phần mềm đó để thêm hoặc cập nhật dầm.
4. Bấm Hủy hoặc đóng Thiết kế dầm khi chưa Hoàn thành để giữ nguyên dầm nguồn của dự án gọi.

## Xóa một hàng ghi chú thép dọc

- **Vị trí mở:** Dầm → Hiệu chỉnh → Thiết kế dầm.
- **Điều kiện:** Ghi chú I, M, K hoặc K3 đang hiển thị trên mặt cắt dọc.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Bấm vào chữ hoặc vòng số của hàng cần xóa.
2. Nhấn Delete. Thanh thép và các hàng còn lại trong cụm vẫn hiển thị.
3. Nhấn Ctrl+Z để hoàn tác. Xác nhận thay đổi và lưu tệp để giữ kết quả khi mở lại.

## Thêm thép tại breakpoint gối giữa

- **Vị trí mở:** Thiết kế dầm → hàng chọn thép dọc.
- **Điều kiện:** Hai nhịp kề có chênh mặt trên hoặc đáy trên 50 mm, có bề rộng B khác nhau, hoặc cùng B nhưng lệch trục (Dx khác nhau làm tâm dầm lệch trên mặt bằng). Gối giữa là **Cột**, **Cột tầng mái** hoặc **Vách** có bề rộng gối lớn hơn hai lần chiều dài neo của thanh (theo thiết lập neo của loại gối và lớp thép) cũng được coi là **gối rộng**.
- **Xác minh:** Đã xác minh bằng renderer và luồng tạo đầu thanh. Trường hợp lệch trục cùng B (01/12/2026): đã kiểm tra ngầm việc chia thép và vị trí thép trong bê tông; chưa thao tác trên giao diện. Trường hợp gối rộng (01/12/2026): đã kiểm tra ngầm việc chia thép, chiều dài neo, mốc "gối rộng" và việc không tự nối; chưa thao tác trên giao diện.

**Các bước:**
1. Chọn hàng thép cần thêm. Hình thoi vàng tại tim gối thay chấm tròn khi lớp thép tương ứng có chênh cao trên 50 mm. Khi hai nhịp khác B hoặc lệch trục, cả hàng thép trên và dưới có breakpoint.
2. Chọn các khoảng trên hàng thép với đầu hoặc cuối tại hình thoi vàng, rồi xác nhận theo thao tác thêm thép hiện có.
3. Kiểm tra neo trên mặt đứng. Thanh từ nhịp trái neo từ mép trái gối sang phải; thanh từ nhịp phải neo từ mép phải gối sang trái. Chiều dài và hình neo dùng thiết lập của đầu thanh.
4. Khi hai nhịp khác B hoặc lệch trục, thép chủ I trên và dưới tự chia tại gối chung; dùng **Nối thép tại gối giữa** nếu cần thép liền qua gối. Kiểm tra từng đoạn trên hàng thép chủ, neo và chiều dài từng mảnh trên mặt đứng.
5. Tại gối rộng, mọi thanh I, M, K, K3 chạy qua gối mà bề rộng gối lớn hơn hai lần chiều dài neo của thanh đều tự chia, hai đầu neo thẳng vào gối. Hàng thép có hình thoi với chú thích "Gối n · gối rộng". Thanh đường kính lớn, có hai lần chiều dài neo không nhỏ hơn bề rộng gối, vẫn chạy liền. Muốn thép liền qua gối rộng, dùng **Nối thép tại gối giữa** để nối lại; phần mềm không tự nối tại gối rộng.

## Nối thép tại gối giữa

Chú giải bên dưới hình dầm chỉ hiện những loại điểm đang có trên hình. Mỗi mục gồm biểu tượng và nhãn tương ứng, gồm điểm chọn thường, breakpoint vàng, **Điểm có thể nối thép** màu đỏ và **Khác đường kính** màu tím. Chú giải tự cập nhật khi sửa thép hoặc Undo/Redo.

- **Vị trí mở:** Thiết kế dầm → hình thoi breakpoint trên hàng chọn thép I, M, K hoặc K3 → **Nối thép** ở góc trên bên phải.
- **Điều kiện:** Gối giữa hai nhịp có đầu thanh tự do ở cả hai phía; hai nhịp có thể khác chiều cao H hoặc khác bề rộng B. Hai đầu thanh phải cùng hàng thép, cùng đường kính, cùng độ dốc trên mặt đứng và đủ lớp bảo vệ dọc đường nối. Chênh cao độ giữa hai đầu thanh được xét theo từng cặp (thép trên theo mặt trên, thép dưới theo mặt dưới):
  - Chênh bằng 0: nối thẳng qua gối như trước.
  - Chênh lớn hơn 0 và dưới 50 mm: phần mềm tự nối bằng đoạn bẻ xiên trong gối, không cần thao tác. Khi hai bên cùng số thanh cùng đường kính, thanh thứ nhất bên trái nối với thanh thứ nhất bên phải theo vị trí ngang, tiếp tục như vậy; các mối nối tự động không hủy được. Tại gối rộng, phần mềm không tự nối; chọn cặp và nối bằng tay.
  - Chênh từ 50 mm trở lên: chỉ nối khi tích **Cho phép nối bẻ xiên (chênh ≥ 50 mm)** trong khung Nối thép.
  - Đoạn bẻ xiên nằm giữa hai mép gối, độ dốc không quá 1:6 (chênh cao độ không quá 1/6 bề rộng gối) và phải đủ lớp bảo vệ theo phương đứng.
- **Xác minh:** Đã kiểm tra bằng renderer và Designer WPF chạy ngầm với hai thứ tự nhịp rộng/hẹp, hai nhịp bằng bề rộng và hai nhịp khác chiều cao. Đã kiểm tra DIM dầm/cột, trục và ghi chú mặt bằng khi nối nhiều cặp. Các thao tác đã kiểm tra gồm mở lần đầu, nối đơn, bỏ chọn bằng Esc, quét tám hàng trên/dưới, nối bằng Space, ghi chú mặt cắt, lưu/mở lại và hoàn tác/làm lại cả lượt. Đã kiểm tra Delete sau khi mở lại dự án có hai cặp nối cùng lượt, hình neo hai đầu, số hiệu và số lượng tại giữa hai nhịp và trong bảng thống kê, Undo/Redo, lưu kết quả hủy và hủy cặp cuối. Đã kiểm tra chọn nhiều thanh bằng bấm/quét rồi Delete, chọn lẫn thanh chưa nối, giữ các mối nối ngoài tập chọn và Undo/Redo cả lượt. Chưa kiểm tra tương tác trong KSD. Nối khác chiều cao (01/12/2026): đã kiểm tra ngầm ngưỡng 50 mm, độ dốc 1:6, đo chênh, tự nối bốn cặp Ø16 theo thứ tự ngang khi nhịp sau thấp hơn 30 mm và không tự nối khi chênh 80 mm; chưa thao tác ô tích và Space trên giao diện Designer.

**Các bước:**
1. Tại gối giữa, hình thoi **đỏ** cho biết hàng thép còn cặp đủ điều kiện (kể cả cặp chỉ nối được khi tích tùy chọn chênh ≥ 50 mm) hoặc đã có thanh nối qua gối. Hình thoi **tím** cho biết có đầu thanh ở cả hai phía gối nhưng không có cặp nào cùng đường kính. Các hình thoi còn lại màu **vàng**. Rê chuột lên hình thoi để tô **cam**. Bấm một hình thoi hoặc quét các hình thoi tại cùng gối. Quét trái sang phải để bao trọn, quét phải sang trái để chọn hình thoi mà khung cắt qua. Khi nhả chuột, mặt bằng ngang tự vừa khung, nhịp trước ở trái và nhịp sau ở phải. Hai đầu chi tiết có nét ngắt dầm. Đọc DIM bề rộng dầm ở mỗi bên. Chân đường gióng của hai DIM này chừa khe 0,5 mm trên giấy tại mép dầm. Nét bao dầm và gối thuộc layer BORDER, thân thanh thép thuộc layer STEEL. Chuỗi DIM dọc nằm dưới hình, chia chiều dài thực tế của hai nhịp tại hai mép và tim gối giữa. Ví dụ với hai nhịp 5000 và 6000 mm, gối giữa rộng 300 mm đặt đúng tim, chuỗi DIM lần lượt ghi 4850, 150, 150 và 5850 mm. Vòng tên trục nằm dưới chuỗi DIM khi dầm có khai báo. Ghi chú WEFLY chỉ vào thanh của lớp đang xem, ghi số hiệu, số lượng, đường kính và chiều dài. Thanh nối có ghi chú chung qua gối, phần thép còn lại được ghi riêng ở từng nhịp.
2. Khi mở một hàng, bấm từng thanh hoặc kéo quét để chọn một thanh bên trái gối và một thanh bên phải gối, rồi bấm **Space** để nối. Sau khi nối thành công, thanh vừa nối tự bỏ chọn. Khung vẫn mở ở đúng hàng và gối để bạn chọn ngay cặp tiếp theo. Quét lại để thay tập đang chọn, bấm lại một thanh để bỏ chọn hoặc bấm **Esc** để bỏ toàn bộ lựa chọn. Nếu chọn quá hai thanh hoặc cùng phía, phần mềm báo chọn lại. Hai thanh khác đường kính sẽ có thông báo khi nối.
3. Để nối nhanh, kéo từ trái sang phải bao các hình thoi **I, M, K, K3** tại cùng một gối. Chỉ hình thoi **đỏ** được nhận khi quét nối; các điểm vàng và tím được bỏ qua. Có thể kéo một khung dọc qua cả cụm thép trên và cụm thép dưới; khung chỉ nhận các hàng nối hợp lệ kể cả khi bao cả nhãn trục. Hai đầu chỉ có một cách ghép hợp lệ với nhau sẽ được chọn sẵn. Với hàng **Cần chọn cặp**, bấm tên hàng rồi chọn hoặc quét một thanh ở mỗi nhịp. Có thể ghép thêm nhiều cặp và chuyển hàng. Các cặp chờ nối hiện màu cam. Bấm một thân màu cam để bỏ riêng cặp đó. Số thứ tự các đầu thanh tự do được đếm từ dưới lên trên từng nhịp. Hàng **Khác đường kính** hiển thị lý do khi chọn. Đọc tổng số cặp ở cuối khung rồi bấm **Space** một lần để nối tất cả các cặp đang chờ. Bấm **Esc** trước khi nối để hủy cả lượt.
4. Thân thanh và neo ngoài ở hai nhịp giữ nguyên vị trí. Trong cột, hai đầu thanh tại hai mép đối diện được nối bằng một đoạn thẳng. Hai thanh lệch hàng tạo một đoạn chéo trên mặt bằng. Phần mềm báo lỗi nếu tuyến nối thiếu lớp bảo vệ. Số hiệu trong cùng nhóm bắt đầu bằng số gốc, ví dụ **1**, rồi mới **1A, 1B…** cho các cấu tạo nối khác nhau. Khi còn thanh chưa nối mang số **1**, thanh đó giữ số gốc và các thanh nối dùng hậu tố. Khi không còn thanh mang số gốc, cấu tạo nối đầu tiên nhận số **1**. Số hiệu thống nhất trên mặt đứng, mặt cắt và bảng thống kê. Trong bảng thống kê, hình thanh nối được vẽ thẳng tại đoạn chuyển lệch ngang; các móc đầu thanh vẫn thể hiện. Chiều dài và khối lượng vẫn tính theo đường thanh thật, bao gồm đoạn chuyển lệch.
5. Thanh đã nối hiện liên tục qua gối trên hàng chọn thép, kèm số hiệu, số lượng, đường kính và chiều dài. Các nhãn trên cùng hàng được đặt cạnh nhau khi có thanh nối. Chọn lại breakpoint để xem mặt bằng của hàng thép.

   Các thanh còn lại trong mỗi nhịp có nhãn số hiệu gốc trên hàng chọn. Trên mặt cắt, đọc số lượng và đường kính theo từng số hiệu. Ví dụ, sau khi nối một trong hai thanh Ø16, mỗi mặt cắt có ghi chú **1 · 1Ø16** và **1A · 1Ø16**, với chân chỉ đến đúng từng thanh.
6. Để hủy nối, bấm hình thoi của hàng thép tại gối, bấm hoặc quét chọn các thân thanh đang chạy liên tục qua gối rồi nhấn **Delete**. Tất cả mối nối được chọn bị hủy trong một lượt, các thanh trở về từng nhịp. Nếu chọn lẫn thanh chưa nối, thao tác chỉ hủy các mối nối trong tập chọn. Có thể hủy các cặp đã nối theo lô hoặc đã lưu trong dự án. Nhấn **Ctrl+Z** để khôi phục toàn bộ lượt hủy.
7. Nhấn **Ctrl+Z** để hoàn tác thao tác vừa làm. Nếu vừa hủy một cặp, cặp đó được nối lại. Nếu vừa nối nhiều cặp bằng Space, cả lượt nối được hoàn tác. Nhấn **Ctrl+Shift+Z** để làm lại. Khi khung **Nối thép** đang mở, hình thanh cập nhật ngay tại gối và hàng đang xem. Khi quét nhiều hàng, bạn có thể tiếp tục từ hàng đang chọn với các cặp chờ còn hợp lệ. Nếu gối không còn đủ điều kiện nối sau khi hoàn tác, khung tự đóng.
8. Bấm nút **X** để đóng khung, bấm **Hoàn thành** và lưu dự án để giữ kết quả.
9. Khi hai thanh chênh cao độ từ 50 mm trở lên, tích **Cho phép nối bẻ xiên (chênh ≥ 50 mm)** ở cuối khung Nối thép rồi chọn cặp và bấm **Space**. Khi đang nối nhiều hàng, đổi ô tích sẽ xét lại các cặp và giữ các cặp chờ còn hợp lệ. Nếu gối không đủ rộng cho độ dốc 1:6, phần mềm báo lỗi và không nối.

## Chỉnh neo riêng từng đầu thanh
- **Vị trí mở:** Thiết kế dầm → chọn thanh thép dọc.
- **Điều kiện:** Dầm đang mở trong Thiết kế dầm.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Chọn thanh thép dọc cần chỉnh. Bảng **Thông tin thanh thép** hiển thị các ô nhập nhanh, số lượng, đường kính và neo đầu/cuối thanh.
2. Bỏ tích Tự động tính neo, cắt thép ở đầu cần chỉnh.
3. Nhập L1 (mm) và L2 (mm), rồi kiểm tra hình xem trước. Tích lại tùy chọn để dùng thiết lập tự động ở đầu đó.

## Sao chép dầm
- **Vị trí mở:** Dầm → Sao chép.
- **Điều kiện:** Đã chọn ít nhất một dầm.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Chọn các dòng dầm cần sao chép.
2. Chọn Sao chép và kiểm tra dầm mới trong danh sách.

## Sao chép từ mặt bằng khác
- **Vị trí mở:** Dầm → Sao chép từ mặt bằng khác.
- **Điều kiện:** Có mặt bằng nhận và mặt bằng nguồn có dầm.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Chọn mặt bằng nhận rồi mở lệnh.
2. Chọn mặt bằng nguồn và các dầm cần sao chép.
3. Kiểm tra thông tin tại mặt bằng đích trước khi xác nhận.

## Xóa dầm
- **Vị trí mở:** Nút Xóa các dầm được chọn trên thanh công cụ hoặc phím Delete trong danh sách dầm.
- **Điều kiện:** Đã chọn dầm cần xóa.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Bấm nút Xóa hoặc nhấn Delete.
2. Kiểm tra danh sách dầm trong hộp thoại rồi xác nhận.

## Đổi tên và số lượng hàng loạt
- **Vị trí mở:** Dầm → Đổi tên và số lượng hàng loạt.
- **Điều kiện:** Đã chọn dầm cần đổi.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Mở lệnh và kiểm tra danh sách dầm đã chọn.
2. Chỉnh Tên mới hoặc SL mới rồi bấm Đồng ý.

## Thiết lập số lượng cốt thép
- **Vị trí mở:** Thiết lập → Số lượng cốt thép; hoặc Thiết kế dầm → nút Thiết lập số lượng cốt thép ngay sau ô Tên trục định vị, trước nút Hiện mặt cắt.
- **Điều kiện:** Có dầm đang chỉnh khi mở từ Thiết kế dầm.
- **Xác minh:** Đã kiểm thử ngầm trên bản Debug: cập nhật dầm và bản vẽ, giữ lựa chọn, Hủy, Undo/Redo và giữ dữ liệu khi lỗi.

**Các bước:**
1. Khi mở Thiết kế dầm, RCB tự nạp chế độ số lượng thép, khoảng cách thanh và bảng thiết lập đã lưu. Ở chế độ Tùy chỉnh, ô nhập và mặt cắt cùng dùng chế độ tùy chỉnh, kể cả dầm cũ còn lưu kiểu bố trí định sẵn. Mở Thiết lập số lượng cốt thép để chỉnh bảng thiết lập sẵn hoặc cấu hình Tùy chỉnh.
2. Bấm Hoàn thành để lưu thiết lập. Trong Thiết kế dầm, số lượng của dầm đang chỉnh và bản vẽ cập nhật ngay. Số lượng còn hợp lệ được giữ; số không hợp lệ được đổi về gợi ý đầu tiên của nhóm và bề rộng tương ứng, kể cả thông tin riêng của mảnh. Mảnh đã bỏ giữ nguyên.
3. Nếu dầm không hợp lệ theo thiết lập mới, phần mềm báo lỗi và giữ dầm cùng bản vẽ đã nhận. Có thể hoàn tác thay đổi số lượng trong Thiết kế dầm bằng Undo. Bấm Hủy trong hộp thiết lập để giữ dầm đang chỉnh.

## Thiết lập mặt cắt dọc và mặt cắt ngang

- Vòng số hiệu thép trên mặt cắt dọc, mặt cắt ngang, ghi chú đai và chi tiết nối có bán kính bằng chiều cao chữ, đường kính gấp đôi chiều cao chữ. Số hiệu căn giữa; đường dẫn chạm mép vòng và khoảng hàng chừa đủ chữ để đọc rõ.
- Mỗi lần mở **Thiết lập chung**, cửa sổ nằm giữa vùng làm việc của màn hình đang hiển thị RCB và dùng kích thước đã lưu ở lần đóng trước.
- **Mặt cắt dọc:** Tỷ lệ mặt đứng, mặc định tách thép dọc, trục có tên, DIM kích thước cột, ghi chú cốt đai, ghi chú I lặp và vị trí ký hiệu mặt cắt trên mặt đứng (St/Sb).
- **Mặt cắt ngang:** Khi chưa có thiết lập đã lưu, mặc định chọn **Giữ vị trí I/M, đặt K/K3 bên phải**. Phần mềm giữ lựa chọn người dùng đã lưu ở những lần mở sau. Ở bố cục K/K3 bên phải, ghi chú thấp hơn hàng I/M tương ứng bên trái 1/3 khoảng cách hai hàng; áp dụng cho cả thép trên, thép dưới và khi chỉ dùng K hoặc K3. Khi lớp K/K3 có nhiều số hiệu do nối thép, mỗi số hiệu có ghi chú số lượng và đường kính riêng, đặt đúng phía với vòng số hiệu. Bố trí ghi chú thép, trục định vị, tỷ lệ mặt cắt ngang và hiển thị tỷ lệ ở tên mặt cắt. Nét trục định vị mặt cắt dùng layer AXIS, lấy màu và kiểu nét theo layer; vòng trục và chữ tên trục giữ layer riêng. Với dầm đầy đủ, nhập 50 ở ô mặt cắt sẽ phóng bê tông và thép gấp đôi so với mốc 25. Trong khung, ghi chú và chữ DIM cao 2,5 mm trên giấy. Tên dầm và tên mặt cắt dùng cùng cỡ chữ trung bình.
- **Các thông số khác:** Số lượng, chiều dài và tỷ lệ trong tên cấu kiện. Tùy chọn số lượng cũng áp dụng cho thống kê.

**Các bước chèn chi tiết nối thép vào bản vẽ**

1. Mở **Thiết lập → Thiết lập chung → Mặt cắt ngang**.
2. Tích **Chèn chi tiết nối thép vào bản vẽ** để bổ sung mặt bằng các lớp thép đã nối tại gối vào bản vẽ đầy đủ và bản chia. Bỏ tích để ẩn các hình bổ sung. Lựa chọn mặc định bỏ tích và được lưu cùng thiết lập chung.
3. Bấm **Hoàn thành** để cập nhật bản vẽ. Chi tiết dùng hình học, số hiệu và tỷ lệ mặt cắt hiện hành. Dầm chưa có thanh nối không phát sinh hình chi tiết. Việc bật hoặc tắt hình chi tiết giữ các cặp nối đã lưu. Trong cửa sổ Thiết kế dầm, vùng mặt cắt phía dưới cũng hiển thị các chi tiết nối bên phải hàng mặt cắt ngang khi tùy chọn này bật. Hình cập nhật sau khi nối, hủy nối, đổi Dx và Hoàn tác/Làm lại. Ghi chú mỗi bên được gom thành một cụm xếp sát, căn thẳng chữ và vòng số hiệu. Mặt bằng chi tiết lấy Dx riêng của từng nhịp để đặt bê tông, thép, nét ngắt, DIM và ghi chú theo trục. Chiều chiếu ngang khớp mặt cắt: mép trên tại Dx, mép dưới tại Dx − B so với trục ngang. Khi bật hiển thị trục mặt cắt và có tên trục định vị, hình nối hiển thị thêm trục ngang mang tên đó (ví dụ A), cùng với trục gối. Vòng trục ngang đặt ngoài vùng DIM và ghi chú, chừa khoảng thoáng theo cỡ chữ. Phép chiếu hình nối giữ nguyên hình học thép 3D. Hai DIM bề rộng đặt cân hai bên ngoài nét ngắt, đường gióng thu gọn; giữ giá trị bề rộng theo tiết diện. Trên trang bản vẽ, chi tiết nối có khung không in bao cả hình, DIM, ghi chú và tên gối; mép trên và dưới thẳng hàng với khung mặt cắt ngang. Mép chữ hoặc vòng gần bê tông nhất cách mép bê tông 100 mm; ghi chú chỉ hiện số lượng và đường kính, không hiện chiều dài thanh.

Trong khung xem phía dưới cửa sổ **Thiết kế dầm**, các mặt cắt và chi tiết nối được xếp cùng một hàng, căn cùng mép trên và cách đều nhau theo toàn bộ hình, chữ và DIM. Cả nhóm được căn giữa khung xem; mỗi hình giữ nguyên tỷ lệ đang dùng.

## Hiện hoặc ẩn ghi chú I lặp trên mặt cắt dọc
- **Vị trí mở:** Thiết lập → Thiết lập chung → Mặt cắt dọc.
- Nhóm **Ghi chú I lặp trên mặt đứng** nằm dưới **Tỷ lệ và hiển thị mặt đứng**. Chọn **Bật** hoặc **Tắt** bằng nút radio ngay trên từng ảnh. Mặc định chọn **Tắt** nếu cấu hình chưa có lựa chọn.
- Bấm một ảnh thu nhỏ để xem ảnh đó phóng to, giữ lựa chọn đang dùng.
- Bấm **Hoàn thành** để áp dụng. Ở chế độ **Tắt**, RCB chỉ ẩn ghi chú I đứng riêng của mảnh đã có trong cụm I/M, xét theo ID thanh và ID mảnh.

## Lấy thông tin khung tên
- **Vị trí mở:** Thanh công cụ bên trái màn hình chính → Lấy thông tin khung tên, ngay dưới Thiết lập chia dầm.
- **Điều kiện:** Đã tạo hoặc mở dự án RCB. File DWG nguồn chỉ chứa khung tên; chọn đúng khổ giấy tương ứng. Đọc file cần bộ RCB 64-bit đầy đủ thành phần DWG. Chọn trực tiếp cần KSD đang mở bản vẽ và có kết nối RCB.
- **Xác minh:** Đã kiểm tra giao diện nhúng, đọc DWG có ATT, chọn vùng, Hoàn thành/Hủy và mở lại mẫu sau khi chuyển file nguồn. Chế độ Select objects đã được kiểm tra qua host mô phỏng ở cả nhánh trích hình học và nhánh DWG khi hủy chọn; chưa kiểm tra thao tác click/quét trực tiếp trong KSD cho thay đổi này.

**Các bước:**
1. Mở Lấy thông tin khung tên. Trang gồm ba cột: chọn nguồn và vùng xếp dầm bên trái, preview khung tên ở giữa, hai nhóm **Tên bản vẽ** và **Đánh số bản vẽ** bên phải.
2. Chọn **Đọc file DWG** để mở file trên máy, không cần chạy hoặc kết nối KSD; hoặc chọn **Chọn khung tên trong KSD** để vào chế độ **Select objects**. Click hoặc quét để chọn các đối tượng khung tên trong KSD, nhấn **Enter** hoặc **chuột phải** để nhận; **Esc** hủy chọn. Với Block hoặc nhóm đối tượng, chọn thư mục và tên `.dwg` trong **Lưu Block khung tên**. Bấm **Hủy** để giữ mẫu trước đó. Khi chọn một XREF còn file nguồn, RCB dùng đường dẫn của XREF đó.
3. Chọn **Khổ giấy**. Tại **Tỷ lệ bản vẽ**, nhập trực tiếp mẫu số nguyên dương trong ô TextBox, ví dụ `37` hoặc `1:37`. Bấm **Ô kín**, **REC hai góc** hoặc **Nhiều điểm** để chọn ngay vùng xếp dầm trên preview. Bấm lại cách đang dùng sẽ bắt đầu lượt chọn mới. Với nhiều điểm, nhấn Enter để khép kín; Esc hủy lượt chọn đang dở.
4. Trong nhóm **Tên bản vẽ**, tên mặc định khi nhận khung mới là **CHI TIẾT DẦM**; tên đã nhập hoặc lưu trong dự án được giữ nguyên. Có thể sửa tên dùng chung cho mọi khung và chọn **Pick vùng Tên bản vẽ**. Trong nhóm **Đánh số bản vẽ**, mặc định ban đầu **Tiền tố số bản vẽ** là `KC-` và **Đánh số bắt đầu từ** là `1`; có thể sửa hoặc để trống tiền tố, rồi nhập số nguyên bắt đầu từ 1 trở lên (ví dụ tiền tố `KC-` và số đầu `1` cho `KC-01`, `KC-02`, `KC-03` …) và chọn **Pick vùng Số bản vẽ**. Tiền tố và số đầu đã lưu được giữ nguyên khi mở lại hoặc thay mẫu khung. Số tăng liên tục theo thứ tự tầng và khung trong dự án; xem hoặc xuất riêng một tầng vẫn giữ số này. Nếu mẫu DWG có hai tag **TBV** và **SH_UTC** và chưa chọn ô, RCB tự dùng chúng cho tên và số, kể cả khi giá trị trong DWG đang trống. RCB giữ các vùng hoặc tag đã chọn trước đó. Với mẫu khác, chọn hai tag trong **Dùng tag ATT** hoặc chọn trực tiếp hai vùng trên mẫu.
5. Bấm **Hoàn thành** để cập nhật khung, tên và số vào bản vẽ đã sắp xếp trên Main. Nếu kích thước vùng xếp dầm thay đổi, RCB chuẩn bị lại các khung trước khi nhận; không xếp được thì giữ mẫu và bố cục cũ. Dùng **Tệp → Lưu** để lưu cùng file RCB. **Hủy** bỏ bản nháp và trở về vùng dầm. Hủy chọn nguồn hoặc đọc lỗi giữ nguyên khung đang xem.

Các vùng hợp lệ được tô phân biệt trên preview: xanh cho không gian vẽ, cam cho tên bản vẽ và tím cho số bản vẽ. Khi lưu dự án, RCB lưu dữ liệu khung tên đã nhận. Nếu KSD chỉ cung cấp chức năng chọn và trích hình học, RCB vẫn nhận phần khung đã chọn, lưu cùng dự án và dựng lại bằng **Chèn Block vào bản vẽ**. Khi đọc file DWG hoặc chọn khung trong bản vẽ KSD, RCB lưu mẫu DWG cùng dự án. Nếu chọn một XREF, RCB giữ cả đường dẫn, vị trí, tỷ lệ, góc xoay và vùng cắt. Lần sau mở file `.rcb26`, dữ liệu đã lưu vẫn dùng được khi file DWG nguồn được chuyển đi.

## Thiết lập chia dầm
- **Vị trí mở:** Thiết lập → Thiết lập chia dầm.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Mở cửa sổ Thiết lập chia dầm.
2. Chọn cách chia và cách sắp xếp. Thông tin **Khung tên** nằm cùng hàng với tiêu đề nhóm **Không gian xếp dầm**. Nhập **Tỷ lệ bản vẽ** trực tiếp trong ô TextBox, ví dụ `37` hoặc `1:37`. Khi có khung tên, nhóm này chỉ hiển thị **Khung tên**, **Tỷ lệ bản vẽ** và **Vùng vẽ** theo mm; kích thước vùng cập nhật theo tỷ lệ đã chọn. Tỷ lệ dùng chung với trang **Lấy thông tin khung tên**. Khi chưa có khung tên, các ô **Tỷ lệ bản vẽ**, **B — Rộng (mm)** và **H — Cao (mm)** nằm trên cùng một dòng ở kích thước form mặc định; nhập B và H trực tiếp theo mm bản vẽ, ví dụ 10500 × 7425; đổi tỷ lệ không tự nhân B/H nhập tay.
3. Bấm **Hoàn thành** để nhận thiết lập. Nếu đổi tỷ lệ của khung tên, RCB cập nhật các bố cục bị ảnh hưởng trước khi nhận; lỗi giữ dữ liệu cũ. **Hủy** giữ tỷ lệ và thiết lập trước đó. Dùng **Tệp → Lưu** để lưu tỷ lệ khung tên cùng dự án. Form giới hạn trong màn hình, phần nội dung cuộn riêng và có thể kéo đổi kích thước. Khi chia và sắp xếp dầm, RCB tự tính số dòng theo phần còn trống của từng khung.

Ở chế độ **Tại trục định vị**, RCB có thể cắt tại tim các gối giữa, kể cả gối chưa đặt tên. Tùy chọn **Chỉ vẽ trục có tên trên mặt đứng** chỉ ảnh hưởng đến các ký hiệu trục được vẽ.

Mặt đứng mặc định lấy mốc 25. Nhịp thật 5.000 mm dài 200 mm trên giấy ở cả khung 1:25 và 1:50. Khi đặt vào khung 1:F, phần mềm nhân hình mặt đứng với F/25. Nếu đã đặt mẫu số mặt đứng riêng cho dầm, phần mềm dùng mẫu số đó thay cho 25. Hình nguồn giữ kích thước thật.

Ô chỉnh trên Main hiển thị nhãn **Mặt cắt** khi chọn mặt cắt ở dầm gốc hoặc trong khung. Mặt cắt lấy giá trị nhập chia 25 để phóng hình bê tông và thép trong khung. Ở khung 1:25, nhập 50 sẽ vẽ tiết diện thật 300 × 500 mm thành 600 × 1.000 mm, tương ứng 24 × 40 mm trên giấy. Khi chưa chỉnh riêng, ô mặt cắt lấy mẫu số của khung. DIM vẫn ghi 300 và 500. Ghi chú và chữ DIM trong khung cao 2,5 × F mm trong Model, tương ứng 2,5 mm trên giấy.

Đã đo D1 của AllType ở năm cặp khung/mặt cắt 25/25, 25/50, 30/30, 50/25 và 50/50. Nhịp 5.000 mm dài 200 mm trên giấy. Sau khi ghi và mở lại DWG, DIM native cho 5.000, 300 và 500 mm. Đã kiểm tra đổi mặt cắt riêng từng khung, lưu/mở Main và chia đủ 7 dầm bằng cả hai cách chia ở khung 25 với mặt cắt 50 và khung 50 với mặt cắt 25. [Kết quả đo D1](<D:/ChatGPT_Temp_Test/RCB/RCB2027-Moc25-20261125/Check-Moc25-run.log>) · [Kiểm tra DWG](<D:/ChatGPT_Temp_Test/RCB/RCB2027-Moc25-20261125/CheckDwg-run.log>)

Với cấu hình cũ đang giữ giá trị 1 làm mặc định, RCB dùng tỷ lệ chung của dự án khi chia lại. Ví dụ, ở tỷ lệ 1:25, cả **Tại trục định vị** và **Tự do** đều dùng đúng vùng 10.500 × 7.425 mm đã nhập.

- **Mặt đứng trước, mặt cắt sau** xếp toàn bộ mặt đứng của các dầm trong phạm vi đã chọn trước, rồi xếp mỗi mặt cắt ngang một lần.
- **Ghép mặt đứng và mặt cắt tương ứng** xếp lần lượt từng mặt đứng và các mặt cắt của nó. Các đoạn của cùng một dầm trong một khung dùng chung mặt cắt cùng số hiệu và tỷ lệ. Mỗi đoạn vẫn ghi đủ ký hiệu để tra. Khi sang khung mới, RCB vẽ lại các mặt cắt cần cho đoạn ở khung đó. Mặt cắt mới vừa chỗ được đặt bên phải cùng dòng, phần tiếp theo xuống dòng. Trước khi sang khung mới, RCB thử đặt các mặt cắt còn lại vào ô trống phía trên trong khung chứa mặt đứng. Trong mỗi khung, các dòng có mặt đứng nằm phía trên các dòng chỉ có mặt cắt. Nếu bên phải một mặt đứng còn đủ chỗ, RCB dồn các mặt cắt cùng dầm đã xếp ở hàng riêng trong khung lên cùng dòng, kể cả mặt cắt được tham chiếu từ đoạn khác. Số hiệu và liên kết với đoạn nguồn được giữ đúng. Mỗi hình mặt cắt dùng chung trong khung vẫn xuất hiện một lần. Sau khi dồn, RCB dùng phần chiều cao còn lại để nhận trọn các đoạn còn lại của dầm cuối đang có trong khung khi đủ chỗ và khoảng hở, áp dụng cho cả Tại trục định vị và Tự do. Các nhóm khung được đánh số mặt cắt theo bố cục sau cùng. Nếu khung trước đã nới và còn đủ chỗ, RCB đặt tiếp đoạn dầm của khung ×1 cùng các mặt cắt đi kèm vào khung đó.

## Chia và sắp xếp dầm
- **Vị trí mở:** Bản vẽ → Chia và sắp xếp dầm.
- **Điều kiện:** Có dữ liệu dầm và đã kiểm tra thiết lập chia.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Kiểm tra thiết lập chia dầm và không gian vẽ. Lệnh chia áp dụng cho tất cả các tầng có dầm trong dự án; tầng trống được bỏ qua.
2. Chạy Chia và sắp xếp dầm. Cửa sổ tiến độ ghi tên và thứ tự tầng, dầm đang xử lý và khung đang bố trí. Mỗi tầng được chia và xếp riêng, giữ tỷ lệ dầm, mặt cắt và hệ số khung đã đặt. Phạm vi xem Toàn tầng hoặc Dầm đang chọn chỉ điều khiển phần hiển thị. Khi xong, Main giữ tầng đang xem; chuyển tầng để xem kết quả tương ứng.
3. Kiểm tra các khung trong bản xem trước. Nhãn phía trên mỗi khung có hai dòng: `Khung 01 · TL 1:25 · Scale khung ×1,1` và `Không gian vẽ · 9.926,25 × 8.056,50 mm`. Số khung, tỷ lệ, scale và kích thước cập nhật theo từng khung thực tế. Kích thước tính bằng mm trong Model, đã gồm scale khung. Nếu có dầm lỗi, RCB xếp các dầm thành công và mở một hộp thông báo. Thông báo cuối lượt gom lỗi riêng từng tầng; các dầm cùng nguyên nhân nằm trên một dòng, mỗi tên chỉ xuất hiện một lần trong tầng đó. Dầm lỗi được khoanh viền đỏ quanh mặt đứng gốc trên Main. Nếu toàn bộ dầm của tầng đều lỗi, bản vẽ đang xem của tầng được giữ lại và vẫn hiện viền đỏ. Các tầng tiếp theo vẫn được xử lý. Chia lại thành công tự bỏ viền đỏ của dầm đó. Dùng Tệp → Lưu để lưu bản chia và trạng thái lỗi riêng từng tầng; mở lại dự án sẽ khôi phục đúng trạng thái của mỗi tầng.

Khi bật **Chèn chi tiết nối thép vào bản vẽ**, tìm chi tiết tại khung chứa đoạn dầm đi qua điểm nối. Trong khung đó, RCB xếp mặt cắt ngang của đoạn trước rồi xếp chi tiết nối. Mỗi lớp có thanh đã nối tại gối có một hình riêng. Trên bản vẽ đầy đủ, khung bao chi tiết nối hiển thị cùng màu xám và nét mảnh như khung mặt cắt ngang. Hình chi tiết hiển thị đủ các thanh của lớp đang xét và ghi chú tương ứng: thanh đã nối vẽ liền qua gối, thanh chưa nối hiện riêng từng bên. Cách hiển thị này giữ nguyên dữ liệu nối đã lưu. Nhiều cặp nối cùng lớp tại cùng gối dùng chung hình. Nếu chia ngay tim gối, tra chi tiết ở đoạn kế tiếp. Khi khung đang xếp thiếu chỗ, RCB chuyển cả cụm sang khung tiếp theo. Đoạn không có chi tiết nối dùng cách sắp xếp đã chọn.

Với **Ghép mặt đứng và mặt cắt tương ứng**, mỗi nhóm khung độc lập bắt đầu số mặt cắt từ 1. Hai dầm chung một khung đánh số nối tiếp. Nếu một dầm xuất hiện ở nhiều khung, các khung đó dùng chung dãy số. Quy tắc này áp dụng cho cả **Tại trục định vị** và **Tự do**. Với **Mặt đứng trước, mặt cắt sau**, số chạy liên tục trong cả lượt xếp. Ký hiệu trên mặt đứng khớp với tên dưới mặt cắt ngang, kể cả khi hai hình nằm trên hai khung. Ghi chú thép dọc giữ vị trí chữ, vòng số và đường dẫn của dầm gốc. Mỗi ghi chú đi theo đoạn chứa chân chỉ của nó. Nếu vùng đai đi qua biên chia, cụm vòng số và ghi chú được đặt dưới phần đường DIM còn thấy trên từng đoạn, dùng số liệu của cả vùng đai.

## Chọn và đổi kích thước khung
- **Vị trí mở:** Bản xem trước các khung trên màn hình chính.
- **Điều kiện:** Có bản vẽ dầm đã sắp xếp vào khung.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Bấm khung để chọn. Giữ Shift khi bấm để thêm hoặc bỏ khung khỏi tập đang chọn.
2. Dùng ô hệ số kích thước khung trên màn hình chính để chỉnh khung đã chọn.
3. Kiểm tra lại khung trong bản xem trước. Nhấn Esc để bỏ chọn.

## Cách thể hiện thép dọc
- **Vị trí mở:** Thiết lập → Cách thể hiện thép dọc cho toàn dự án, hoặc nhóm Cách thể hiện thép dọc ngay dưới ô tỷ lệ khi chọn mặt đứng dầm trên Main.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Chọn Thép trong bê tông hoặc Tách thép trên / dưới.
2. Kiểm tra cách thể hiện trên mặt đứng dầm. Ở chế độ **Tách thép trên / dưới**, móc đầu và cuối thanh được vẽ tượng trưng dài **2 lần chiều cao chữ**. DIM móc ghi chiều dài thực tế; nhãn L, chiều dài gia công và thống kê vẫn dùng hình thép thật.

Các mảnh cùng lớp chồng hình chiếu ngang được xếp lệch theo biên nét thép và móc. Ghi chú và DIM đi theo mảnh. Khi có móc, khoảng lệch tăng đủ để các nét thép tách khỏi nhau. DIM ngang đặt dưới thân thép trên và trên thân thép dưới.

Để chỉ đổi các dầm đang chọn trên Main, thao tác theo thứ tự sau.

1. Bấm mặt đứng dầm. Giữ Shift và bấm các mặt đứng khác để chọn thêm dầm.
2. Đánh dấu Thép trong bê tông hoặc Tách thép trên / dưới ngay dưới ô tỷ lệ. Nếu các dầm đang dùng hai chế độ khác nhau, cả hai ô để trống trước khi chọn.
3. Kiểm tra mặt đứng và các đoạn chia của dầm đã chọn, rồi dùng lệnh Lưu để ghi vào dự án.

Lựa chọn thủ công được lưu riêng cho mỗi dầm và giữ nguyên khi đổi tỷ lệ mặt đứng. Trên Main có thể bấm lại ô đang được đánh dấu để lưu chế độ hiện tại thành lựa chọn thủ công.

## Mặc định tách thép dọc khi mẫu số tỷ lệ mặt đứng lớn hơn hoặc bằng
- **Vị trí mở:** Thiết lập → Thiết lập chung → Mặt cắt dọc → Tỷ lệ và hiển thị mặt đứng.

**Các bước:**
1. Bật tùy chọn và nhập mẫu số ngưỡng, mặc định là 50.
2. Tạo dầm có mẫu số tỷ lệ mặt đứng đạt ngưỡng hoặc tăng mẫu số của dầm chưa chọn tay từ dưới ngưỡng lên đến ngưỡng trở lên để áp dụng mặc định.

## Tự động nhận diện dầm từ mặt bằng
- **Vị trí mở:** Tệp → Tự động nhận diện dầm từ mặt bằng hoặc nút cùng tên trên trang bắt đầu.
- **Điều kiện:** Mở bản vẽ DWG cần quét trong KSD.
- **Các đoạn cùng tên:** D2.8 ở vùng chữ U được giữ thành ba đoạn riêng: đứng trái, ngang dưới và đứng phải. Danh sách hiển thị số lượng 3; chọn D2.8 sẽ tô nổi cả ba đoạn, mỗi đoạn giữ chiều dài và hai đầu nối riêng. Các đầu nối chưa rõ cần được kiểm tra trước khi nhập.
- **Xác minh:** Đã đối chiếu mã nguồn; bố cục WPF, chỉnh hình học và chuyển dữ liệu nhập tầng được kiểm tra ngầm. Chưa kiểm tra lượt quét mới trên DWG native cho bố cục này. Đọc DWG chạy nền (01/12/2026): đã kiểm tra ngầm việc dựng ảnh trên luồng nền cho kết quả trùng cách dựng cũ; chưa chạy thử trên giao diện.

**Các bước:**
1. Bấm Quét bản vẽ DWG rồi chọn hai góc vùng mặt bằng trong KSD. Khi RCB nhận vùng vừa quét hoặc mở lại mặt bằng đã lưu của tầng, việc đọc bản vẽ DWG chạy nền và khung xử lý hiển thị tiến trình; cửa sổ vẫn phản hồi. Các nút Quét và Nhận diện dầm tạm khóa đến khi đọc xong. Vùng DWG mới gửi từ KSD trong lúc đang đọc sẽ được mở ngay sau lượt hiện tại.
2. Kiểm tra mặt bằng ở vùng dưới bên phải rồi bấm **Nhận diện dầm**. Nhãn dầm có thể ghi `D2.1 (22X28)` hoặc `D2.1 22X28`; cả hai nhận tên D2.1 và tiết diện 220 × 280 mm khi không ghi đơn vị. Với dạng không ngoặc, đặt tiết diện cuối nhãn và cách tên bằng khoảng trắng. Cửa sổ Windows có danh sách dầm ở cột trái; cột phải chia hình dầm phía trên và mặt bằng kết cấu KSD phía dưới. Hai vùng bản vẽ được mở rộng nhờ bỏ các hàng chú thích, tiêu đề và thống kê phụ; ô Tên đoạn dầm và Trục dọc đoạn dầm nằm phía trên.
3. Chọn tên dầm trong danh sách bên trái. Kéo thanh phân cách ngang giữa hình dầm và mặt bằng lên/xuống để điều chỉnh chiều cao hai vùng. Hình dầm phía trên chỉ hiển thị hình học dầm, gối, trục và kích thước, không hiển thị cốt thép, đai hoặc ghi chú thép. Chọn gối/nhịp để chỉnh hình học như trong Thiết kế dầm; thông số hiển thị theo tuyến đang xem; mặt bằng phía dưới tô nổi các tuyến thuộc dòng tên dầm đã chọn. Rà soát đường tô nổi theo đủ tuyến và gối thực tế; dầm ngang tựa vào tuyến không tự chia nhịp tuyến đó. Với kết quả đã lưu trước bản sửa nhận diện, bấm **Nhận diện dầm** để tính lại trên vùng quét hiện có.
4. Chọn trực tiếp gối trên DrawingVisual phía trên để mở bảng thuộc tính nổi và sửa loại gối, trục gối, tiết diện B/H/Dx/Dy. Nhấn Enter để áp dụng. Các loại công xôn, đầu tự do và gối kê đầu dầm chỉ được chọn ở hai đầu tuyến.
5. Chọn trực tiếp nhịp trên hình để sửa L, kiểu nhịp, tiết diện và chi tiết nhấn như trong Thiết kế dầm. Nhấn Enter để áp dụng. Nạp hoặc đổi dầm, kể cả dầm chưa dựng được hình vì thiếu dữ liệu, không tự mở bảng thuộc tính. Click vùng trống cũng không mở bảng; chỉ chọn trúng gối hoặc nhịp mới mở. H gối loại Dầm đỡ tự lấy bằng H lớn nhất của hai nhịp tiếp giáp; gối đầu/cuối lấy theo nhịp kề duy nhất. H console đỡ dầm theo nhịp tiếp giáp.
Có thể đóng bảng thuộc tính bằng dấu ×, phím Esc hoặc chọn vùng trống để xem toàn bộ hình dầm. DrawingVisual dùng chọn/pick, quét và pan chuột giữa như Designer; lăn chuột zoom tại con trỏ, nhấp đúp chuột giữa vừa hình. Bảng thuộc tính không đóng khi ô đang nhập chưa hợp lệ.

6. Rà soát toàn bộ danh sách rồi bấm **Thêm dầm**, chọn các tầng đích và xác nhận. Thông số hình học đã sửa được đưa vào dầm tại tầng đích. **Đóng** không thêm bản nháp vào dự án.

## Xuất hình dầm sang KSD
- **Vị trí mở:** Công cụ Xuất sang KSD trên màn hình chính.
- **Điều kiện:** Mở bản vẽ DWG đích trong KSD; cả RCB và đầu nhận KSD phải xác minh được bản quyền RCB. KSD tự mở kết nối nhận dầm từ RCB khi khởi động.
- **Xác minh:** Đã kiểm tra cửa sổ chọn kiểu chèn, mở lại dự án và mở lại DWG xuất bằng cả Block và XREF. Đã đối chiếu vị trí khung và chữ trên hai tờ và kiểm tra một liên kết chung cho lô nhiều mặt bằng. Khi kiểm tra qua KSD, điểm chọn được cung cấp tự động.

**Các bước:**
1. Bấm Xuất sang KSD. RCB kiểm tra bản quyền trước khi mở cửa sổ Triển khai cốt thép dầm. Cửa sổ có kích thước cố định, người dùng không thể kéo giãn. Tab đang chọn có gạch xanh bên dưới; dòng danh sách được chọn có nền xanh nhạt và vạch xanh bên trái. Khi chưa có mẫu khung tên, hàng chọn Block/XREF được ẩn hoàn toàn.
2. Chọn tab **Dầm full (chưa sắp xếp)** để chọn phạm vi dầm hoặc mặt bằng cần vẽ. Để xuất các khung đã bố trí, chuyển sang tab **Bản vẽ đã sắp xếp**. Trong tab này, bấm **Vẽ tất cả các khung** để xuất các tầng đã sắp xếp trong một lượt. KSD yêu cầu một điểm chèn cho cả lô; các tầng giữ dầm, mặt cắt và khung riêng.
3. Khi dự án có mẫu khung tên, tab **Bản vẽ đã sắp xếp** hiển thị hai checkbox **Block** và **XREF** để chọn một kiểu chèn; mặc định **Block**, chọn kiểu này sẽ bỏ chọn kiểu kia. Với dự án cũ chỉ lưu hình học, KSD dựng lại khung để chèn Block hoặc lưu thành DWG cho XREF. Nếu mẫu cũ thiếu kiểu CAD hoặc có biên hatch lỗi, mở **Lấy thông tin khung tên**, chọn lại mẫu từ DWG gốc hoặc KSD rồi bấm **Hoàn thành**. Lựa chọn áp dụng cho tất cả các tờ trong lượt xuất này. Với Block, mỗi tờ dùng một lần chèn của cùng định nghĩa trong DWG đích. Với XREF, các tờ dùng chung DWG khung tên. Nếu cần tạo DWG riêng, chọn thư mục và tên file trong **Lưu Block khung tên**. RCB nhớ đường dẫn trong dự án và dùng chung file này cho các tờ. Bấm **Hủy** để dừng lượt xuất.
4. Bấm nút vẽ cho phạm vi cần xuất. Nếu chưa xác định đủ ô tên và ô số của mẫu, RCB mở **Lấy thông tin khung tên**. Chọn các ô còn thiếu, bấm **Hoàn thành** rồi xuất lại. KSD xác minh bản quyền trước khi cho chọn điểm chèn. Nếu quyền không còn hợp lệ, KSD báo lỗi và dừng trước khi ghi DWG hoặc CTK. Sau khi chọn điểm, mỗi tờ được đặt khung tên, tên và số theo đúng không gian vẽ và tỷ lệ đang thấy trên Main. Chữ cũ trong vùng tên/số được thay trên bản sao mẫu. Với XREF có chữ cần thay, RCB dùng file riêng tại đường dẫn đã chọn để giữ nguyên DWG nguồn.
5. Sau khi chèn, KSD đặt DIM hiện hành theo DimStyle của DIM đầu tiên trong hình xuất, ví dụ KCS_DIM25 cho tỷ lệ 1:25. Khi lô có nhiều tỷ lệ, dùng DIM đầu tiên của lô. Nếu xuất lỗi sau bước đổi DIM, KSD khôi phục DimStyle trước đó.

## Triển khai cốt thép dầm bằng lệnh kcs_rcb_open_2026

- **Vị trí mở:** Dòng lệnh KSD → `kcs_rcb_open_2026`.
- **Điều kiện:** Có bản quyền RCB, một dự án `.rcb26` đã lưu và bản vẽ DWG đích đang mở.
- **Xác minh:** Đã đối chiếu tên lệnh và thao tác với giao diện KSD và RCB.

**Các bước:**

1. Gõ `kcs_rcb_open_2026` rồi nhấn Enter. Trong cửa sổ **Triển khai cốt thép dầm**, bấm **Mở file** và chọn dự án.
2. Trong tab **Dầm full (chưa sắp xếp)**, chọn vẽ tất cả mặt bằng, một mặt bằng hoặc các dầm đã chọn. Nếu dự án có khung đã sắp xếp, chuyển sang tab **Bản vẽ đã sắp xếp** để vẽ tất cả khung hoặc các khung của tầng đã chọn. Khi dự án có mẫu khung tên, tab này hiển thị hai checkbox **Block** và **XREF** để chọn một kiểu chèn. Khi chưa có mẫu, toàn bộ hàng chọn kiểu chèn được ẩn.
3. Chọn điểm chèn trên DWG.

## Thêm dầm dạng mặt cắt bằng lệnh kcs_rbs_design_2026

- **Vị trí mở:** Dòng lệnh KSD → `kcs_rbs_design_2026`.
- **Điều kiện:** Có bản quyền RCB và bản vẽ DWG đích đang mở.
- **Xác minh:** Đã đối chiếu tên lệnh và thao tác với giao diện KSD và RCB.

**Các bước:**

1. Gõ `kcs_rbs_design_2026` rồi nhấn Enter.
2. Nhập tiết diện và cốt thép, bấm **Chèn vào bản vẽ DWG** rồi chọn điểm chèn mặt cắt.

## Thiết kế dầm bằng lệnh kcs_rcb_design_2026

- **Vị trí mở:** Dòng lệnh KSD → `kcs_rcb_design_2026`.
- **Điều kiện:** Có bản quyền RCB và bản vẽ DWG đích đang mở.
- **Xác minh:** Đã đối chiếu tên lệnh và thao tác với giao diện KSD và RCB.

**Các bước:**

1. Gõ `kcs_rcb_design_2026` rồi nhấn Enter để mở **Thiết kế dầm**.
2. Chỉnh dầm và cốt thép, bấm **Chèn vào bản vẽ DWG** rồi chọn điểm chèn dầm.

## Cập nhật dầm trên CAD
- **Vị trí mở:** Bản vẽ → Cập nhật dầm trên CAD.
- **Điều kiện:** Dầm đã được liên kết với bản vẽ.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Chọn dầm cần cập nhật rồi mở lệnh.
2. Rà soát danh sách thay đổi và xác nhận các mục muốn áp dụng.

## Neo cốt thép
- **Vị trí mở:** Thiết lập → Thiết lập chung → Neo cốt thép.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Mở Neo cốt thép trong Thiết lập chung.
2. Để thiết lập chiều dài neo cốt thép cấu tạo, tích Neo thép theo các hệ số cấu tạo dưới đây. Nhập hệ số ở cột Lớp trên và Lớp dưới của dòng Vách, Cột / cột mái hoặc Dầm đỡ cần chỉnh.
3. Nếu cần chỉnh hệ số neo tại điểm nhấn dầm, dùng ô Hệ số chiều dài neo (D) trong nhóm Neo tại điểm nhấn dầm.
4. Bấm Hoàn thành.

## Chiều dài thép gia cường
- **Vị trí mở:** Thiết lập → Thiết lập chung → Chiều dài thép gia cường.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Chọn Chiều dài thép gia cường.
2. Nhập hệ số tại Lớp 1, Lớp 2 hoặc Lớp 3 trong nhóm Thép nhịp hoặc Thép gối cần chỉnh.
3. Xem hai hình Thép gối vươn vào nhịp và Thép nhịp giữa hai gối ngay bên dưới. Mỗi hình hiển thị ba lớp và cập nhật theo ô hệ số đang nhập. Khoảng cách L/k được đo từ mép gối theo nhịp thông thủy L; nét DIM theo lớp đang chọn.
4. Bấm Hoàn thành.

## Cắt chẵn cây thép
- **Vị trí mở:** Thiết lập → Thiết lập chung → Cắt chẵn cây thép.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Tích Cắt chẵn cây thép.
2. Nhập Chiều dài cây thép (mm), Số lần chia tối đa và các thông số bổ sung cần chỉnh.
3. Kiểm tra Danh sách chiều dài cắt rồi bấm Hoàn thành.

## Hướng dẫn sử dụng
- **Vị trí mở:** Trợ giúp → Hướng dẫn sử dụng.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Chọn Hướng dẫn sử dụng để mở trang hướng dẫn RCB trên KetcauSoft.

## Hỏi đáp RCB
- **Vị trí mở:** Trợ giúp → Hỏi đáp RCB.
- **Điều kiện:** Có kết nối Internet và đăng nhập ChatGPT cá nhân qua Codex.
- **Xác minh:** Đã xác minh

**Các bước:**
1. Mở Hỏi đáp RCB rồi bấm Đăng nhập ChatGPT nếu chưa đăng nhập.
2. Nhập câu hỏi về thao tác phần mềm và bấm Gửi.
3. Đọc các bước trả lời và tên mục nguồn trong TONG_HOP_CHUC_NANG.md hiện bên dưới câu trả lời.

### Neo các lớp thép dưới tại gối

- **Vị trí:** mặt đứng dầm trong phần thiết kế và triển khai bản vẽ.
- **Điều kiện:** dầm có nhiều lớp thép dưới và đầu neo tự động.
1. Mở dầm và kiểm tra các đầu neo tại gối.
2. Phần mềm giữ hình neo thép trên; móc dưới chồng lớp đã đặt sẽ lùi vào trong theo lớp bảo vệ và tính lại chiều dài. Các lớp I, K, K3 được đặt lần lượt; M giữ đầu chung với I.
3. Nếu không đủ chỗ hoặc neo nhập riêng bị chồng, xử lý thông báo lỗi và kiểm tra lại thiết lập; phần mềm không tự thay dữ liệu neo đã nhập.
- **Xác minh (02/12/2026):** renderer D1, các tỷ lệ 1/20, 1/25, 1/50, đổi thứ tự thanh, ẩn/bỏ lớp và lưu/đọc dữ liệu đã được kiểm tra. Chưa xác minh thao tác trực tiếp trên UI hoặc CAD native trong đợt này.
