# Civil Engineering Assistant

Civil Engineering Assistant là ứng dụng WPF dành cho kỹ sư xây dựng. Mỗi cuộc trò chuyện có nhiều lượt nhắn và thuộc phạm vi cá nhân hoặc một dự án cụ thể.

## Giao diện chat

Thanh bên trái chứa **Chat mới**, danh sách **Dự án** và lịch sử chat của phạm vi đang chọn. Vùng chính hiển thị tên phạm vi, nội dung cuộc trò chuyện và ô soạn tin. Khi chat còn trống, ô soạn nằm giữa màn hình. Sau tin đầu tiên, ô soạn chuyển xuống dưới để nhường chỗ cho các lượt trao đổi.

| Thao tác | Kết quả |
| --- | --- |
| Bấm **Chat mới** | Mở ô soạn của một chat cá nhân mới, kể cả khi đang xem dự án. |
| Bấm dấu **＋** cạnh **Dự án**, nhập tên rồi bấm **Tạo** | Tạo dự án và mở chat đầu tiên trong dự án đó. |
| Chọn tên dự án | Hiện lịch sử riêng của dự án và mở chat có hoạt động gần nhất. Dự án còn trống mở thẳng ô soạn. |
| Bấm **⋯** cạnh tên dự án, chọn **Đổi tên** | Nhập tên mới rồi bấm **Lưu tên** hoặc nhấn **Enter**. Các cuộc trò chuyện, hồ sơ minh họa và bản nháp vẫn thuộc cùng dự án. |
| Bấm **⋯** cạnh tên dự án, chọn **Xoá dự án…** | Kiểm tra tên rồi bấm **Xoá** để xoá dự án cùng mọi đoạn chat và bản nháp bên trong. Bấm **Hủy** để quay lại. Nếu đang xem dự án vừa xoá, ứng dụng mở ô soạn cá nhân. |
| Bấm **Chat mới trong dự án** | Bắt đầu một chủ đề khác thuộc dự án đang chọn. |
| Chọn một chat trong lịch sử | Hiện lại toàn bộ các tin nhắn theo thứ tự gửi và bản nháp đang soạn của chat đó. |
| Nhấn **Enter** hoặc bấm **Gửi** | Lưu tin nhắn và gửi cho agent điều phối thử. **Shift+Enter** để xuống dòng. |
| Bấm **⋯** cạnh tên chat, chọn **Đổi tên** | Nhập tên mới rồi bấm **Lưu tên** hoặc nhấn **Enter**. Lịch sử và vị trí của chat trong dự án được giữ lại. |
| Bấm **⋯** cạnh tên chat, chọn **Xoá đoạn chat…** | Kiểm tra tên được hiển thị rồi bấm **Xoá** để xoá toàn bộ hội thoại, hoặc **Hủy** để quay lại. |

Một chat xuất hiện trong lịch sử khi có tin nhắn đầu tiên. Dòng đầu của tin nhắn đó trở thành tiêu đề. Chat vừa gửi được đưa lên đầu danh sách. Mỗi phạm vi giữ một bản nháp cho chat mới, nên bấm **Chat mới** nhiều lần sẽ không làm đầy lịch sử bằng các mục trống.

## Lưu và tiếp tục hội thoại

Ứng dụng tự lưu chat cá nhân, dự án và lịch sử chat của từng dự án vào cùng một tệp `history.json`. Các thao tác gửi tin, đổi tên và xoá được ghi ngay. Khi đóng cửa sổ bình thường, ứng dụng cũng lưu các bản nháp đang soạn.

Khi mở lại ứng dụng, chọn một chat trong **Chat cá nhân**, hoặc chọn tên dự án rồi chọn chat trong **Chat trong dự án**. Gửi tin nhắn để tiếp tục chính hội thoại đó. Các chat có thể trùng tiêu đề vì ứng dụng nhận diện từng chat bằng mã riêng.

### Chọn thư mục lưu

Bấm **Chọn nơi lưu chat…** ở cuối thanh bên trái và chọn một thư mục trên máy. Đường dẫn hiện ngay dưới nút. Mặc định là `%LOCALAPPDATA%\CivilEngineeringAssistant`.

| Thư mục đã chọn | Ứng dụng xử lý thế nào |
| --- | --- |
| Chưa có `history.json` | Sao chép toàn bộ lịch sử hiện tại, gồm cả bản nháp, sang thư mục đã chọn. Bạn tiếp tục ở đúng đoạn chat đang mở. |
| Đã có `history.json` | Ứng dụng hỏi xác nhận trước khi mở lịch sử trong thư mục đó. Bản nháp đang soạn được lưu ở thư mục cũ. Hai lịch sử được giữ riêng. |

Sau khi đổi thành công, các lần gửi, sửa và xoá tiếp theo được ghi vào thư mục mới. Bản ở thư mục cũ vẫn có thể mở lại. Bản Debug và Release cùng ghi nhớ lựa chọn của tài khoản Windows qua tệp `%LOCALAPPDATA%\CivilEngineeringAssistant\storage-folder.txt`.

## Kiểm tra agent điều phối thử

Agent chạy ngay trên máy. Mỗi phản hồi có nhãn **Agent điều phối · Bản thử**, nhắc lại tin vừa nhận, ghi phạm vi đang dùng và đếm các tin đã có trong đoạn chat. Bên dưới số đếm là trích đoạn của tối đa ba tin gần nhất, kèm người gửi. Agent nhận đủ các tin trước đó trong chính đoạn chat này.

1. Bấm **Chat mới**, gửi **Rà bản vẽ KC-07** và chờ phản hồi. Phạm vi là **Chat cá nhân**, số tin trước đó là **0**.
2. Trong cùng đoạn chat, gửi **Tiếp tục tầng 2**. Số tin trước đó là **2**, gồm tin đầu của bạn và phản hồi đầu của agent.
3. Chọn một dự án, bấm **Chat mới trong dự án** và gửi **Rà mặt bằng tầng 3**. Trong hai giây agent xử lý, bấm **Chat mới** để chuyển về cá nhân. Khi chọn lại đoạn chat trong dự án, bạn sẽ thấy phản hồi ghi đúng tên dự án và lịch sử ban đầu là **0**.
4. Đóng rồi mở lại ứng dụng, chọn đoạn chat cũ và gửi thêm tin để kiểm tra cả lời bạn lẫn lời agent đã lưu.

### Điểm nối trong WPF

`CivilEngineeringAssistant.Send_Message_Async()` gọi agent sau khi `Save_Changes(...)` ghi thành công tin của kỹ sư. Cả phím **Enter** và nút **Gửi** đều đi qua hàm này. WPF gọi `IChatCoordinator.Process_Message_Async(request As CoordinatorRequest, cancellationToken As CancellationToken) As Task(Of CoordinatorReply)`. Bản đang dùng là `TestChatCoordinator`.

### Dữ liệu cho một lượt gửi

Code dùng bản `ChatArchive` vừa lưu (`saved`), tìm phạm vi bằng `saved.Find_Workspace(spaceId)` và lấy cuộc trò chuyện có `Id = chatId` trong `space.Chats`. Với chat mới, `chatId` là mã mà `Send_Message()` vừa cấp khi gửi tin đầu tiên.

| Dữ liệu | Cách xác định |
| --- | --- |
| `scope`, `projectId`, `projectName` | Khi `space.Id = saved.Personal.Id`, gửi `personal` và hai giá trị `null`. Với dự án, gửi `project`, `space.Id` và `space.Name`. Mã dự án vẫn dùng được sau khi đổi tên. |
| `chatId` | Mã của cuộc trò chuyện vừa nhận tin. Mỗi chat trong cùng một dự án có một mã riêng. |
| `currentMessage` | Tin vừa lưu, gồm mã tin, vai trò và nội dung. Cấp và lưu mã tin ngay khi ghi tin của kỹ sư. |
| `history` | Các tin đã gửi trước `currentMessage` trong đúng cuộc trò chuyện, theo thứ tự cũ đến mới, gồm cả lời kỹ sư và phản hồi của trợ lý. Chat mới có `history = []`. Bản nháp thuộc ô soạn. |

Ví dụ rút gọn của một `CoordinatorRequest` trong chat dự án, trình bày bằng JSON. Ứng dụng truyền đối tượng VB.NET trực tiếp cho agent.

```json
{
  "scope": "project",
  "projectId": "265ba1ac-4a78-401d-8db9-948dee16a371",
  "projectName": "Nhà điều hành A",
  "chatId": "880f1c10-239e-4512-9aaf-e21b34ce03c8",
  "history": [
    { "role": "user", "text": "Tôi đang rà bản vẽ KC-07 của tầng 2." },
    { "role": "assistant", "text": "Đã nhận «Tôi đang rà bản vẽ KC-07 của tầng 2.».\n\nPhạm vi · Dự án Nhà điều hành A\nLịch sử trước tin này · 0 tin" }
  ],
  "currentMessage": {
    "id": "73ff8391-e33f-4331-8a53-595d5e96060d",
    "role": "user",
    "text": "Đối chiếu nó với thuyết minh."
  }
}
```

Trong ví dụ này, agent thử hiển thị tên dự án và đếm hai tin trước câu “Đối chiếu nó với thuyết minh.” Chức năng trả lời chuyên môn và đọc hồ sơ thuộc giai đoạn tích hợp mô hình AI.

### Trả lời đúng đoạn chat

1. Ứng dụng ghi nhớ kho lịch sử, `spaceId`, `chatId` và mã tin gốc cho lượt gửi. Sau khi lưu tin và nhả khoá tệp, ứng dụng hiển thị tin rồi gọi agent bất đồng bộ.
2. Agent trả về `inReplyTo` là mã tin gốc và `text` là nội dung trả lời. Ứng dụng đọc lại kho ban đầu dưới khoá ghi và chèn một phản hồi có vai trò `assistant` ngay sau tin gốc, kể cả khi nhiều phản hồi về khác thứ tự. Mỗi yêu cầu lấy lịch sử tại thời điểm gửi.
3. Nếu bạn đang xem chat khác, phản hồi xuất hiện khi bạn quay lại. Nếu bạn đổi thư mục lưu trong lúc chờ, phản hồi được ghi vào kho đã gửi yêu cầu. Nếu đã xoá đoạn chat hoặc dự án, phản hồi đến muộn được bỏ qua. Khi đóng cửa sổ bình thường, ứng dụng chờ các phản hồi đang xử lý và lưu bản nháp trước khi đóng.

`ChatMessage` lưu mã tin và vai trò `user` hoặc `assistant`. Khi đọc lịch sử cũ, ứng dụng cấp mã cho các tin còn thiếu, nhận diện câu trả lời minh họa bằng `IsExampleReply` và giữ phần hiển thị hồ sơ của ví dụ. Các trường mới được ghi cùng lần lưu lịch sử kế tiếp.

## Hồ sơ và tiến độ minh họa

Ở lần sử dụng đầu tiên, ứng dụng tạo dự án **Nhà điều hành A** với chat mẫu **Đối chiếu vật liệu cột**. Trong câu trả lời mẫu, bấm **B30** để xem ghi chú của bản vẽ KC-07, trang 1, hoặc **B25** để xem thuyết minh TM-KC, trang 8. **Xem tiến độ mẫu** mở các bước điều phối, đọc hồ sơ và kiểm tra. Mở từng bước để xem việc đã nhận và kết quả trả về.

Nút **Hồ sơ dự án** mở khung tài liệu bên phải khi cần. Hai hồ sơ minh họa thuộc dự án Nhà điều hành A. Các dự án tự tạo bắt đầu với danh sách hồ sơ trống.

## Chạy và kiểm tra

Mở `Engineering_Assistant.sln` bằng Visual Studio và nhấn **F5**. Project dùng VB.NET, WPF trên .NET Framework 4.8 và bộ theme `kcs_common_wpf`.

Để thử việc tách phạm vi, hãy gửi hai tin trong một chat cá nhân, tạo dự án rồi gửi một tin trong **Chat mới trong dự án**. Bấm **Chat mới** để trở về phạm vi cá nhân và chọn lại chat ban đầu. Hai tin cá nhân vẫn thuộc cùng một cuộc trò chuyện.

Để kiểm tra lưu trữ, đổi tên chat cá nhân, đóng ứng dụng rồi mở lại. Chọn tên vừa đổi và gửi thêm một tin. Sau đó xoá một chat thử trong dự án, mở lại ứng dụng và kiểm tra chat cá nhân vẫn còn đủ các tin nhắn.

Để thử đổi thư mục, để một tin nhắn ở dạng bản nháp rồi chọn thư mục trống. Mở lại ứng dụng, kiểm tra đường dẫn dưới nút và mở lại đoạn chat để tiếp tục gõ. Có thể dùng một dự án thử để kiểm tra đổi tên và xác nhận xoá.

