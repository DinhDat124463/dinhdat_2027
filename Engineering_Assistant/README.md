# Civil Engineering Assistant

Civil Engineering Assistant là ứng dụng WPF dành cho kỹ sư xây dựng. Mỗi cuộc trò chuyện có nhiều lượt nhắn và thuộc phạm vi cá nhân hoặc một dự án cụ thể.

## Giao diện chat

Cửa sổ dùng thanh tiêu đề và viền mặc định của Windows, hỗ trợ thu nhỏ, phóng to, kéo di chuyển và đóng bằng các nút hệ thống.

Kéo đường phân cách dọc giữa thanh bên và vùng hội thoại sang trái hoặc phải để chỉnh độ rộng danh sách dự án và chat.

Thanh bên trái chứa **Chat mới**, các thư mục **Dự án** có thể mở rộng hoặc thu gọn, và lịch sử **Chat cá nhân**. Mỗi dự án hiển thị các đoạn chat ngay bên dưới tên dự án, thụt vào một cấp. Vùng chính hiển thị tên phạm vi, nội dung cuộc trò chuyện và ô soạn tin. Khi chat còn trống, ô soạn nằm giữa màn hình. Sau tin đầu tiên, ô soạn chuyển xuống dưới để nhường chỗ cho các lượt trao đổi.

| Thao tác | Kết quả |
| --- | --- |
| Bấm **Chat mới** | Mở ô soạn của một chat cá nhân mới, kể cả khi đang xem dự án. |
| Bấm dấu **＋** cạnh **Dự án**, nhập tên rồi bấm **Tạo** | Tạo dự án và mở chat đầu tiên trong dự án đó. |
| Bấm tên hoặc mũi tên cạnh dự án | Mở rộng hoặc thu gọn danh sách chat bên trong dự án. Chọn một chat để tiếp tục trao đổi. |
| Bấm **⋯** cạnh tên dự án, chọn **Đổi tên** | Nhập tên mới rồi bấm **Lưu tên** hoặc nhấn **Enter**. Các cuộc trò chuyện, danh sách PDF và bản nháp vẫn thuộc cùng dự án. |
| Bấm **⋯** cạnh tên dự án, chọn **Xoá dự án…** | Kiểm tra tên rồi bấm **Xoá** để xoá dự án cùng mọi đoạn chat và bản nháp bên trong. Bấm **Hủy** để quay lại. Nếu đang xem dự án vừa xoá, ứng dụng mở ô soạn cá nhân. |
| Bấm **Chat mới trong dự án** bên trong một thư mục dự án | Bắt đầu một chủ đề khác thuộc đúng dự án đó. |
| Chọn một chat trong lịch sử | Hiện lại toàn bộ các tin nhắn theo thứ tự gửi và bản nháp đang soạn của chat đó. |
| Nhấn **Enter** hoặc bấm **Gửi** | Lưu tin nhắn và gửi cho nhà cung cấp, model đang chọn. **Shift+Enter** để xuống dòng. |
| Kéo chuột chọn chữ trong tin nhắn hoặc câu trả lời, rồi nhấn **Ctrl+C** | Sao chép phần văn bản đã chọn. Nội dung lịch sử chỉ đọc, không bị sửa khi gõ hoặc dán. |
| Bấm **⋯** cạnh tên chat, chọn **Đổi tên** | Nhập tên mới rồi bấm **Lưu tên** hoặc nhấn **Enter**. Lịch sử và vị trí của chat trong dự án được giữ lại. |
| Bấm **⋯** cạnh tên chat, chọn **Xoá đoạn chat…** | Kiểm tra tên được hiển thị rồi bấm **Xoá** để xoá toàn bộ hội thoại, hoặc **Hủy** để quay lại. |

Một chat xuất hiện trong lịch sử khi có tin nhắn đầu tiên. Dòng đầu của tin nhắn đó trở thành tiêu đề. Chat vừa gửi được đưa lên đầu danh sách. Mỗi phạm vi giữ một bản nháp cho chat mới, nên bấm **Chat mới** nhiều lần sẽ không làm đầy lịch sử bằng các mục trống.

### Đính kèm file và dán ảnh

Bấm biểu tượng **kẹp giấy** cạnh model để chọn một hoặc nhiều tệp. Đặt con trỏ trong ô soạn và nhấn **Ctrl+V** để dán ảnh từ clipboard; có thể dán các tệp đã sao chép trong Explorer. Dán văn bản vẫn hoạt động bình thường. Các tệp chờ gửi hiện phía trên ô nhập, kèm ảnh thu nhỏ và nút **×** để bỏ tệp. Bấm **Gửi** hoặc Enter để gửi cùng nội dung đang soạn. Có thể gửi riêng tệp; tên tệp đầu tiên trở thành tiêu đề chat khi chưa có văn bản.

- Hỗ trợ DWG, PDF, PNG, JPG/JPEG, BMP và văn bản TXT/MD/CSV. Tối đa **10 tệp mỗi tin**, mỗi tệp **20 MB**. Ảnh được lưu thành PNG, tối đa **4 MB**, mỗi cạnh tối đa 8000 pixel và tổng tối đa 40 triệu pixel; ảnh vượt giới hạn sẽ có thông báo để chọn vùng nhỏ hơn.
- Bản nháp và tệp đã gửi được lưu cùng chat. Bản sao nằm trong thư mục `attachments` bên cạnh `history.json`, nên đổi chỗ hoặc xoá tệp nguồn không làm mất bản đã đính kèm. Khi chọn thư mục lưu mới chưa có lịch sử, các bản sao này cũng được chép sang. Khi sao lưu thủ công, sao lưu cả `history.json` và thư mục `attachments`.
- Áp dụng cho cả chat cá nhân và chat trong dự án. Tệp đính kèm thuộc đúng chat đã gửi; các chat khác không tự nhận tệp đó. PDF trong **Hồ sơ dự án** vẫn dùng chung trong dự án như trước.
- Điều phối nhận nội dung ảnh thực qua ChatGPT hoặc Claude, cùng văn bản của TXT/MD/CSV và tệp trong lịch sử chat. Mỗi lượt gửi lại tối đa **10 ảnh gần nhất**; các ảnh cũ hơn được ghi rõ là chưa gửi lại. Văn bản lấy tối đa **24.000 ký tự mỗi tệp**, có đánh dấu nếu bị cắt. Tệp mất hoặc không đọc được được báo rõ trong dữ liệu đầu vào.
- PDF đính kèm được giao cho **Nhân viên Phân tích hồ sơ**, kể cả trong chat cá nhân, và vẫn kiểm tra trích dẫn cùng số trang. PDF scan chưa có OCR cần bổ sung PDF có lớp văn bản hoặc dán ảnh trang cần xem. DWG được đọc qua Nhân viên Rà soát bản vẽ. Word và Excel cần bổ sung bộ đọc.

ChatGPT nhận ảnh qua tham số `codex exec --image`; Claude nhận các khối ảnh qua đầu vào `stream-json` của Claude Code. Cả hai dùng phiên đăng nhập đang có. [Cấu trúc thông điệp ảnh của Claude](https://code.claude.com/docs/en/agent-sdk/streaming-vs-single-mode)

## Thư viện kiến thức

Thư viện là một thư mục chứa tiêu chuẩn (TCVN, QCVN…), mẫu thuyết minh và tài liệu tham khảo của công ty. Ứng dụng lập chỉ mục ngay trên máy; mỗi câu hỏi chỉ gửi vài đoạn liên quan nhất cho ChatGPT hoặc Claude, kèm số điều khoản và trang để kiểm tra lại.

1. Bấm **Thư viện kiến thức → Đổi…** ở cuối thanh bên trái và chọn thư mục, ví dụ `D:\TCVN`. Thư mục con cũng được đọc.
2. Chờ dòng trạng thái báo **… tài liệu sẵn sàng**. Di chuột lên nút để xem từng tài liệu và tình trạng của nó.
3. Hỏi trong bất kỳ chat nào, ví dụ “Hệ số độ tin cậy tải trọng gió theo TCVN 2737:2023?”. Nhân viên Điều phối giao câu hỏi cho **Nhân viên Tra cứu tiêu chuẩn**. Kết quả kèm nguồn dạng `TCVN 2737:2023 · Điều 10.1.6 · Trang 28`. Nếu thư viện và hồ sơ của chat thiếu phiên bản được hỏi, ứng dụng sẽ yêu cầu bổ sung đúng PDF.

- Đọc PDF có lớp văn bản, TXT và MD. PDF scan (chỉ có ảnh trang, ví dụ TCVN 5574:2018) được đọc bằng **OCR có sẵn trong Windows**; lần đầu mất khoảng 1 phút cho 200 trang, các lần sau dùng lại chỉ mục. Câu trả lời dựa trên bản OCR được ghi rõ để kỹ sư đối chiếu số liệu với bản gốc.
- OCR tiếng Việt cần gói ngôn ngữ OCR tiếng Việt của Windows. Mở PowerShell bằng quyền Administrator và chạy `Add-WindowsCapability -Online -Name "Language.OCR~~~vi-VN~0.0.1.0"`, hoặc thêm tiếng Việt trong **Settings → Time & language → Language & region**. Khi chưa có gói này, ứng dụng dùng OCR tiếng Anh và báo **OCR thiếu dấu**; sau khi cài, bấm **↻** để đọc lại có dấu.
- Đặt số hiệu và năm trong tên tệp, ví dụ `TCVN 2737-2023 Tai trong.pdf` hoặc `TCVN 5574_2018.pdf`. Khi có nhiều bản của cùng tiêu chuẩn, bản cũ được đánh dấu **đã có bản mới hơn** và chỉ dùng khi được hỏi đúng bản đó.
- Chỉ mục lưu ở tệp ẩn `.cea-index.json` trong thư mục thư viện để đồng nghiệp dùng chung không phải đọc lại; nếu thư mục chỉ đọc, chỉ mục được lưu riêng trên máy. Lần mở sau chỉ đọc lại tệp mới hoặc đã sửa. Sau khi thêm tài liệu, bấm nút **↻** cạnh thư viện.

## Lưu và tiếp tục hội thoại

Ứng dụng tự lưu chat cá nhân, dự án và lịch sử chat của từng dự án vào cùng một tệp `history.json`. Các thao tác gửi tin, đổi tên và xoá được ghi ngay. Khi đóng cửa sổ bình thường, ứng dụng cũng lưu các bản nháp đang soạn.

Khi mở lại ứng dụng, chọn một chat trong **Chat cá nhân**, hoặc mở rộng thư mục dự án rồi chọn đoạn chat bên dưới tên dự án. Gửi tin nhắn để tiếp tục chính hội thoại đó. Các chat có thể trùng tiêu đề vì ứng dụng nhận diện từng chat bằng mã riêng.

### Chọn thư mục lưu

Bấm **Chọn nơi lưu chat…** ở cuối thanh bên trái và chọn một thư mục trên máy. Đường dẫn hiện ngay dưới nút. Mặc định là `%LOCALAPPDATA%\CivilEngineeringAssistant`.

| Thư mục đã chọn | Ứng dụng xử lý thế nào |
| --- | --- |
| Chưa có `history.json` | Sao chép toàn bộ lịch sử hiện tại, gồm cả bản nháp, sang thư mục đã chọn. Bạn tiếp tục ở đúng đoạn chat đang mở. |
| Đã có `history.json` | Ứng dụng hỏi xác nhận trước khi mở lịch sử trong thư mục đó. Bản nháp đang soạn được lưu ở thư mục cũ. Hai lịch sử được giữ riêng. |

Sau khi đổi thành công, các lần gửi, sửa và xoá tiếp theo được ghi vào thư mục mới. Bản ở thư mục cũ vẫn có thể mở lại. Bản Debug và Release cùng ghi nhớ lựa chọn của tài khoản Windows qua tệp `%LOCALAPPDATA%\CivilEngineeringAssistant\storage-folder.txt`.

## Chọn tài khoản và model

Cài Codex cho Windows hoặc đặt `codex.exe` trong `PATH` của tài khoản Windows. Mở Civil Engineering Assistant và bấm **Đăng nhập ChatGPT** ở góc trên bên phải. Nếu Codex đã đăng nhập bằng ChatGPT, ứng dụng xác nhận kết nối ngay. Lần đầu, Codex mở trình duyệt để bạn đăng nhập. Sau đó, mở một đoạn chat và bấm **Gửi**. Phản hồi mới mang nhãn **Nhân viên Điều phối · ChatGPT**. [Đăng nhập Codex bằng ChatGPT](https://developers.openai.com/codex/auth)

Phiên bản này dùng `codex exec` và phiên đăng nhập do Codex quản lý. Bạn cần kết nối Internet và tài khoản có quyền dùng Codex. Các lượt xử lý tính vào hạn mức Codex của tài khoản. Ứng dụng không yêu cầu API key. [Chạy Codex từ ứng dụng khác](https://developers.openai.com/codex/noninteractive)

Ở góc trên bên phải, chọn **ChatGPT** hoặc **Claude** và đăng nhập tài khoản tương ứng. Chọn **Model** trong ô soạn tin, ngay bên trái nút **Gửi**. **Mặc định** dùng cấu hình mặc định của công cụ. Danh sách ChatGPT lấy từ danh mục model do Codex lưu trên máy. Claude có các tên `sonnet`, `opus`, `haiku`, được Claude Code phân giải theo phiên bản và tài khoản. Ô model chỉ cho chọn trong danh sách. Model đã lưu từ phiên bản trước được giữ lại khi mở ứng dụng. Quyền sử dụng từng model phụ thuộc tài khoản. [Model trong Claude Code](https://code.claude.com/docs/en/model-config)

Để dùng Claude, cài Claude Code bản Windows từ Anthropic, chọn **Claude** rồi bấm **Đăng nhập Claude**. Hoàn tất đăng nhập tài khoản trong cửa sổ Claude Code và trình duyệt, sau đó gửi tin trong WPF. Ứng dụng gọi `claude -p` với phiên đăng nhập của chính người dùng. [Cài Claude Code](https://code.claude.com/docs/en/setup) · [Cách chạy Claude Code trong sản phẩm](https://code.claude.com/docs/en/legal-and-compliance)

Lựa chọn nhà cung cấp và model dùng chung cho các chat, được lưu khi gửi, đăng nhập hoặc đóng cửa sổ vào `ai-settings.json` cạnh tệp ghi nhớ nơi lưu chat. Chuyển nhà cung cấp đặt model về **Mặc định**. Mỗi lượt gửi giữ nguyên lựa chọn tại thời điểm gửi, kể cả hai bước đọc hồ sơ và tổng hợp. Lựa chọn mới áp dụng từ lượt gửi kế tiếp. Có thể đổi nhà cung cấp để tiếp tục cùng lịch sử hội thoại. Lịch sử đó được gửi cho nhà cung cấp đang chọn.

Nhãn câu trả lời ghi nhà cung cấp và mã model đã chọn. Với lựa chọn **Mặc định**, công cụ quyết định model. Khi chưa đăng nhập, model bị từ chối hoặc hết hạn mức, ứng dụng báo lỗi trong vùng trạng thái.

## Nhân viên Điều phối nhận gì và quyết định thế nào?

Khi bấm **Gửi** hoặc nhấn **Enter**, WPF lưu tin mới rồi tạo một `CoordinatorRequest` từ chính kho lịch sử vừa ghi. Yêu cầu gồm mã chat, mã tin gốc, nội dung, lịch sử trước tin đó theo thứ tự thời gian và phạm vi cá nhân hoặc dự án. Với dự án, yêu cầu có thêm mã, tên dự án và danh sách PDF đã đăng ký. Chat mới bắt đầu với lịch sử trống.

`ChatGptCoordinator` gửi mô hình tin mới, vai trò và nội dung các tin trước **trong cùng đoạn chat**, phạm vi, tên dự án cùng mã và tên PDF của dự án. Lời đáp mẫu hoặc lời của agent thử cũ được đánh dấu minh họa. Thư mục lưu lịch sử và đường dẫn đầy đủ tới các tài liệu do WPF quản lý trên máy.

| Quyết định | Hành vi trong cửa sổ chat |
| --- | --- |
| Trả lời trực tiếp (`answer`) | Giải thích khái niệm, tóm tắt hoặc trả lời bằng thông tin đã có trong cuộc trò chuyện. |
| Hỏi thêm (`clarify`) | Hỏi về thông tin còn thiếu ảnh hưởng tới kết quả, chẳng hạn bạn muốn kiểm tra cột C3 hay C5. Bạn trả lời tiếp ngay trong cùng chat. |
| Giao đọc hồ sơ (`delegate`) | Lập phiếu giao việc cho Nhân viên Phân tích hồ sơ. Nhân viên này đọc các tài liệu của dự án, phân tích và trả nguồn trích dẫn. Nhân viên Điều phối nhận kết quả để tổng hợp câu trả lời. |

### Danh mục nhân viên

`EmployeeCatalog` khai báo tám nhân viên. Bốn nhân viên đang hoạt động là **Điều phối**, **Phân tích hồ sơ**, **Tra cứu tiêu chuẩn** và **Rà soát bản vẽ**. Danh mục gửi cho mô hình chỉ chứa nhân viên có công cụ thực thi.

### Rà soát bản vẽ

Đọc DWG cần AutoCAD có Core Console trên máy. Ứng dụng đọc bản sao tạm bằng tiến trình nền, lấy chữ, kích thước và tọa độ trong Model/Layout cùng handle và layer. Trích dẫn DWG dẫn tới đối tượng cụ thể. Với tệp lớn, ứng dụng chọn tối đa 160 đối tượng có chữ phù hợp với câu hỏi và ghi phạm vi đã tra. Để kiểm tra trực quan đường nét hoặc ký hiệu chưa đọc được từ đối tượng CAD, gửi thêm PDF hoặc ảnh của vùng liên quan. Xref hoặc đối tượng Proxy thiếu dữ liệu được báo trong kết quả.

Đính kèm bản vẽ DWG, PDF hoặc ảnh, dán ảnh vào chat, hoặc chọn bản vẽ DWG/PDF đã thêm vào hồ sơ dự án. Nêu tầng, mã cấu kiện hoặc trang nếu chỉ cần xem một phần hồ sơ. Ví dụ “Rà soát dầm D1 tầng 2, đối chiếu tiết diện ghi trên mặt bằng với mặt cắt A–A.”

Nhân viên xem hình của từng trang được giao, kể cả PDF scan, và ghi vị trí quan sát theo tên tệp, trang, trục hoặc ký hiệu chi tiết. Khi hai vị trí ghi khác nhau, kết quả nêu cả hai giá trị để kỹ sư đối chiếu. Khi chữ mờ hoặc thiếu mặt cắt, nhân viên nêu phần cần bổ sung.

### Quy tắc phân công khi tích hợp AutoCAD, KSD và KBA

**Thao tác phần mềm** là tên nhóm. Kỹ sư gửi một yêu cầu trong chat và Nhân viên Điều phối giao từng bước trực tiếp cho nhân viên phụ trách phần mềm tương ứng.

| Nhân viên | Phạm vi công việc |
| --- | --- |
| AutoCAD | Đọc và chỉnh sửa đối tượng trên bản vẽ trong AutoCAD. |
| KSD | Đọc và chỉnh sửa bản vẽ trong KSD bằng các lệnh KSD hỗ trợ. |
| KBA | Đọc và cập nhật mô hình kết cấu trong KBA, chạy phân tích và lấy kết quả. |

Điều phối ưu tiên phần mềm kỹ sư chỉ định. Khi kỹ sư nói “bản vẽ này”, Điều phối dùng phần mềm đang mở bản vẽ được nhắc đến. Nếu chưa xác định được bản vẽ hoặc phần mềm đích, Điều phối hỏi lại trước khi giao lệnh.

Mỗi nhân viên dùng bộ lệnh riêng và kiểm tra kết quả trong phần mềm mình phụ trách. Các nhân viên có thể dùng chung model AI. Khi công việc đi qua nhiều phần mềm, Điều phối chuyển kết quả đã kiểm tra của bước trước sang bước sau. Tọa độ, hệ tọa độ, đơn vị và mã cấu kiện được trao đổi theo một quy ước chung.

Ví dụ, với yêu cầu lấy tim dầm từ KSD để tạo dầm tầng 2 trong KBA, nhân viên KSD đọc hình học rồi trả dữ liệu cho Điều phối. Nhân viên KBA dùng dữ liệu đó để tạo dầm và trả mã các dầm đã tạo. Điều phối báo kết quả hoặc chỉ rõ bước gặp lỗi trong cùng đoạn chat.

### Phiếu giao việc và kết quả

Mỗi phiếu có mã riêng, mã tin nhắn, mã chat, mã và tên dự án, nhân viên giao và nhận, yêu cầu, kết quả mong muốn, tài liệu và từ khóa. Trước khi đọc, ứng dụng xác minh phạm vi dự án và tài liệu. Phiếu được lưu cùng tiến trình của tin nhắn.

Nhân viên Phân tích hồ sơ trả mã phiếu, mã nhân viên, trạng thái `completed`, `needs_information` hoặc `failed`, nội dung phân tích, nguồn gồm mã tài liệu, tên tệp, trang và đoạn trích, danh sách thông tin còn thiếu và lỗi. Đoạn trích được đối chiếu với văn bản PDF. Nhân viên Điều phối kiểm tra mã phiếu, đọc kết quả đã trả và tổng hợp lời đáp.

### Tiến trình trong từng lượt chat

Dưới tin bạn gửi có dòng trạng thái hiện tại, chẳng hạn **Nhân viên Điều phối đang giao việc cho Nhân viên Phân tích hồ sơ**. Bấm mũi tên ở dòng này để xem các bước. Mở một bước để xem thời gian, phiếu giao việc hoặc kết quả nhân viên trả về. Tên từng PDF xuất hiện khi tệp đó thực sự được đọc.

Tên **Nhân viên Điều phối** được in đậm. Khi cần bổ sung thông tin hoặc tài liệu, cụm **chờ bạn bổ sung thông tin** hiện màu đỏ, in đậm và cỡ chữ 14 thay cho 12 ở cả dòng trạng thái và bước chi tiết.

Mỗi bước được ghi ngay vào `history.json` dưới tin nhắn gốc. Chuyển chat, đổi tên hoặc chọn thư mục lưu khác trong lúc chờ vẫn ghi tiến trình vào kho ban đầu. Khi đã xoá chat hoặc dự án, các cập nhật đến muộn được bỏ qua. Trạng thái hoàn thành và câu trả lời được lưu cùng một lần ghi. Lỗi cũng được lưu trong tiến trình khi kho lịch sử còn ghi được.

Khi mở lại, các bước đã lưu vẫn xem được. Nếu lần chạy trước kết thúc đột ngột và chưa ghi kết quả cuối, dòng trạng thái hiển thị **Lần cập nhật cuối** kèm bước đã lưu. Mỗi lần gửi mới tạo một tiến trình riêng. Các tiến trình này chứa hoạt động của chương trình, phiếu giao việc và kết quả thực hiện.

### Tra PDF của dự án

1. Chọn dự án, mở **Hồ sơ dự án** và bấm **Thêm PDF…**. Có thể thêm lần lượt nhiều tệp. Ứng dụng lưu đường dẫn tới bản gốc. Nếu tệp được chuyển chỗ, thêm lại từ vị trí mới.
2. Trong chat của dự án, hỏi chẳng hạn “Trong thuyết minh đã thêm, mục vật liệu ghi gì cho cột C3? Trích nguyên văn và cho biết trang.”
3. Khi tìm được bằng chứng, câu trả lời có tên tệp, số trang tính từ trang đầu của PDF và đoạn trích nguyên văn. Ứng dụng kiểm tra đoạn trích với văn bản đã đọc trước khi hiển thị. Nếu các trang thuần ảnh hoặc các đoạn đã đọc chưa đủ căn cứ, agent sẽ báo phần còn thiếu.

Bộ đọc hiện lấy tối đa ba đoạn cho mỗi tài liệu được chọn. Khi cần tra tiêu chuẩn, thêm đúng bản PDF muốn áp dụng vào dự án. Bản đầu hỗ trợ PDF có lớp văn bản. OCR và thao tác vẽ CAD chưa được tích hợp.

### Trả kết quả về đúng hội thoại

WPF ghi nhận thư mục lịch sử, phạm vi, mã chat và mã tin gốc tại lúc gửi. Khi agent trả lời, ứng dụng kiểm tra `inReplyTo` rồi lưu lời đáp ngay sau tin tương ứng. Bạn có thể chuyển chat hoặc đổi thư mục trong lúc chờ. Nếu đã xoá đoạn chat hay dự án, ứng dụng bỏ qua phản hồi đến muộn. Khi đóng bình thường, cửa sổ chờ các lượt đang xử lý và lưu bản nháp.

Để thử đọc lại lịch sử, hãy gửi một mã tùy ý trong chat cá nhân, đóng rồi mở lại ứng dụng, chọn đúng chat đó và hỏi “Mã tôi vừa gửi là gì?”. Để thử chuyển chat trong lúc chờ, gửi một câu tra PDF trong dự án rồi bấm **Chat mới**. Chọn lại chat dự án để đọc kết quả kèm trang.

Chỉ dẫn mô hình và cấu trúc JSON cho phân loại, phân tích hồ sơ và tổng hợp nằm trong `Engineering_Assistant/Agents`. Luồng đọc hồ sơ dùng ba lượt mô hình với cùng nhà cung cấp và model đã chọn lúc gửi. Các lượt trả lời trực tiếp hoặc hỏi thêm dùng một lượt. WPF gọi `IChatCoordinator.Process_Message_Async` và nhận cập nhật qua `CoordinatorRequest.Report_Progress_Async`. Lời đáp mới mang tên **Nhân viên Điều phối**. Các tin từ bản thử giữ nhãn cũ khi mở lịch sử.

## Hồ sơ và tiến độ minh họa

Ở lần sử dụng đầu tiên, ứng dụng tạo dự án **Nhà điều hành A** với chat mẫu **Đối chiếu vật liệu cột**. Trong câu trả lời mẫu, bấm **B30** để xem ghi chú của bản vẽ KC-07, trang 1, hoặc **B25** để xem thuyết minh TM-KC, trang 8. **Xem tiến độ mẫu** mở các bước điều phối, đọc hồ sơ và kiểm tra. Mở từng bước để xem việc đã nhận và kết quả trả về.

Nút **Hồ sơ dự án** mở khung tài liệu bên phải khi cần. Hai hồ sơ minh họa thuộc dự án Nhà điều hành A. Các dự án tự tạo bắt đầu với danh sách hồ sơ trống.

## Chạy và kiểm tra

Mở `Engineering_Assistant.sln` bằng Visual Studio, khôi phục các gói NuGet và nhấn **F5**. Khi dựng bằng MSBuild, dùng tùy chọn `-restore` để lấy thư viện đọc PDF. Project dùng VB.NET, WPF trên .NET Framework 4.8 và bộ theme `kcs_common_wpf`.

Để thử việc tách phạm vi, hãy gửi hai tin trong một chat cá nhân, tạo dự án rồi gửi một tin trong **Chat mới trong dự án**. Bấm **Chat mới** để trở về phạm vi cá nhân và chọn lại chat ban đầu. Hai tin cá nhân vẫn thuộc cùng một cuộc trò chuyện.

Để kiểm tra lưu trữ, đổi tên chat cá nhân, đóng ứng dụng rồi mở lại. Chọn tên vừa đổi và gửi thêm một tin. Sau đó xoá một chat thử trong dự án, mở lại ứng dụng và kiểm tra chat cá nhân vẫn còn đủ các tin nhắn.

Để thử đổi thư mục, để một tin nhắn ở dạng bản nháp rồi chọn thư mục trống. Mở lại ứng dụng, kiểm tra đường dẫn dưới nút và mở lại đoạn chat để tiếp tục gõ. Có thể dùng một dự án thử để kiểm tra đổi tên và xác nhận xoá.

