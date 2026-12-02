# Quy chuẩn phát triển VB.NET / WPF KCS

File này là nguồn quy chuẩn chung cho dự án; có thể sao chép thành `AGENTS.md` ở gốc project khác. Quy tắc nghiệp vụ riêng đặt tại module tương ứng, không đưa vào bản quy chuẩn dùng chung. Yêu cầu trực tiếp của người dùng được ưu tiên.

## Solution và source hiện hành

- Dự án hiện tại chỉ thuộc solution `D:\kcs-devteam-2027\kcs-devteam-2027.sln`, workspace `D:\kcs-devteam-2027`; xem [hướng dẫn ở gốc RCB](../AGENTS.md#thư-mục-dự-án).
- Thư mục ứng dụng RCB hiện hành do người dùng chỉ định là `D:\kcs-devteam-2027\detailing-softs\rcb\2026\kcs_rcb_app`; project ứng dụng là `kcs_rcb_app.vbproj`. Khi tiếp tục chat cũ, kiểm tra đường dẫn thực tế trước mọi thao tác source/build.
- Quy tắc đường dẫn này được chốt lại ngày 23/11/2026 và thay thế các chỉ dẫn workspace RCB 2026 trong lịch sử chat. Không dùng `D:\kcs-devteam-2026` làm workspace triển khai RCB hiện hành.
- Dùng source, project reference và đầu ra build trong workspace hiện hành. Không lấy lại source/DLL hoặc sửa solution Dev-team cũ theo lịch sử chat.

## Nguồn CodeX và quản lý tài liệu — 03/11/2026

- Quy tắc dùng chung: [CodeX/AGENTS.md](../../../../dll/CodeX/AGENTS.md). Mẫu tài liệu chức năng: [Software_Functions_Chatbot_Template.md](../../../../dll/CodeX/Software_Functions_Chatbot_Template.md). Đây là tên tệp thực tế; không dẫn tới tên `Software_Functions_Chatbot_KB_Template.md` chưa tồn tại.
- Yêu cầu trực tiếp và quy tắc chuyên biệt của project được ưu tiên khi khác ví dụ chung. Giữ `CanResizeWithGrip`, quy tắc Grid/Border, pipeline render chung, Progress, cache và worker của RCB; không đổi sang `NoResize` hoặc thêm Margin/Padding theo mẫu chung cũ.
- Với mọi yêu cầu triển khai hoặc sửa code, kể cả sửa lỗi nhỏ, trước hết chỉ khảo sát mã nguồn, tài liệu và trạng thái Git ở chế độ đọc. Trình bày hiện trạng, phương án đề xuất, tệp hoặc module dự kiến sửa, phần có thể tái sử dụng, ảnh hưởng tới các nơi gọi, rủi ro và cách kiểm tra.
- Trước khi đề xuất phương án liên quan đến kết cấu, phải đọc tài liệu nghiệp vụ của RCB liên quan đến đầu việc. Trong đề xuất, dẫn tên tệp và mục liên quan, đồng thời nêu quy tắc nào làm căn cứ cho phương án. Nếu thiếu tài liệu, quy tắc chưa rõ hoặc các nguồn mâu thuẫn, nêu rõ điểm cần xác nhận và hỏi người dùng trước khi đề xuất phần phương án phụ thuộc vào quy tắc đó.
- Khi người dùng nói “render mẫu”, phải trình bày phương án và tạo, gửi hình ảnh mẫu để người dùng xem trước khi viết code. Dùng công cụ hoặc luồng render có sẵn, có thể ghi tệp ảnh đầu ra. Nếu không thể tạo ảnh bằng công cụ hiện có, nêu rõ giới hạn và chờ người dùng quyết định. Yêu cầu render mẫu hoặc duyệt ảnh không cho phép viết code, kể cả script hay mã kiểm thử tạm.
- Sau khi gửi phương án, dừng và chờ người dùng ra lệnh rõ ràng cho phép viết code hoặc triển khai phương án đã trình bày, ví dụ “code đi”. Chỉ sau lệnh đó mới được thêm, sửa, xóa hoặc đổi tên mã nguồn, XAML, tệp project, cấu hình, script hay mã kiểm thử. Yêu cầu ban đầu, việc đồng ý với phương án hoặc duyệt ảnh mẫu chưa phải là lệnh viết code.
- Khi đã được lệnh triển khai, thực hiện và kiểm tra trong phạm vi đã chốt mà không hỏi lại từng chỉnh sửa. Nếu cần mở rộng phạm vi hoặc đổi phương án, trình bày đề xuất mới và chờ người dùng ra lệnh triển khai phần thay đổi.
- Yêu cầu cập nhật Markdown chỉ cho phép sửa tài liệu.
- Danh mục chức năng duy nhất của RCB và nguồn Markdown của Hỏi đáp là [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md) của ứng dụng kcs_rcb_app. Áp dụng mục Danh mục chức năng và nguồn Hỏi đáp trong [AGENTS.md ở gốc](../AGENTS.md#danh-mục-chức-năng-và-nguồn-hỏi-đáp). kcs_rcb_app là ứng dụng, kcs_rcb_core và kcs_rcb_oda là module của sản phẩm.
- Mỗi chức năng ghi tên trên giao diện, vị trí mở, điều kiện cần thiết và các bước đánh số. Khi tên, vị trí hoặc thao tác thay đổi, cập nhật trực tiếp mục tương ứng.
- Chỉ dùng thông tin đã xác minh và đúng phạm vi phiên bản cho Hỏi đáp. Ghi rõ mức xác minh đã thực hiện, ví dụ đọc mã nguồn, chạy giao diện hoặc kiểm tra DWG native. Mục thiếu chứng cứ giữ trạng thái Chưa xác minh.
- Tài liệu THUAT_TOAN và QUY_TAC lưu quy tắc kỹ thuật. Báo cáo và bằng chứng kiểm thử do agent tạo được lưu bên ngoài source tại D:\ChatGPT_Temp_Test theo quy định chung của dự án. Các tài liệu này phục vụ xác minh nội bộ. Hỏi đáp chỉ dùng thông tin thao tác đã xác minh trong danh mục Markdown của RCB_2026 và hiển thị hướng dẫn bằng chữ.
- Khi chỉ sửa tài liệu, kiểm tra liên kết và tính nhất quán. Ghi kết quả build hoặc kiểm thử khi đã thực sự thực hiện.
- Không tự tạo PROJECT_CONTEXT.md, commit/push/phát hành hoặc sửa các mẫu trong CodeX để hoàn thành công việc của project.

## Phạm vi và kiến trúc

- Chỉ được chỉnh sửa trong ba project `kcs_rcb_app`, `kcs_rcb_core` và `kcs_rcb_oda`; áp dụng trong mọi chat, kể cả khi mở riêng project hoặc tiếp tục chat cũ. Xem [quy tắc giới hạn project ở gốc RCB](../AGENTS.md#giới-hạn-project-được-phép-chỉnh-sửa).
- Trước khi thêm, sửa, xóa hoặc đổi tên bất kỳ tệp nào trong project khác, gồm KSD, thư viện dùng chung và thư viện bản quyền, phải nêu rõ project/tệp, lý do và ảnh hưởng; hỏi ý kiến và chờ người dùng cho phép rõ ràng. Yêu cầu chức năng RCB, kết nối KSD hoặc build đồng bộ không mặc nhiên cấp quyền sửa project khác; vẫn được đọc và đối chiếu API để khảo sát.

- Chỉ sửa code khi người dùng yêu cầu rõ là code hoặc triển khai; thảo luận, thống nhất yêu cầu và kiểm tra API không phải là cho phép code. Mỗi nội dung được chốt phải cập nhật vào tài liệu Markdown liên quan. Với chức năng cập nhật dầm sang KSD, đọc và cập nhật `THUAT_TOAN_TIM_DAM_CAP_NHAT.md`; tuyệt đối không sửa KSD.

- Chỉ triển khai chức năng đã yêu cầu; không tự thêm nút, tham số, chế độ hoặc quy trình.
- Đặt nghiệp vụ trong module/service sở hữu chức năng; View/code-behind chỉ điều phối giao diện. Model/DTO/Enum đặt tại nơi quản lý dữ liệu của dự án.
- Một nghiệp vụ dùng một hàm lõi. Các caller chuẩn bị dữ liệu; không sao chép thuật toán giữa View, preview, bản vẽ và xuất dữ liệu. Chỉ viết adapter khi khác kiểu dữ liệu hoặc backend; không ép các đầu ra khác bản chất dùng cùng primitive.
- Mọi View và backend phải nhận cùng kết quả từ pipeline dựng hình, bố trí DIM/ghi chú và kiểm tra va chạm. Không bố trí DIM riêng ở View, Main, preview, nhánh cache/snapshot hoặc bản xuất; chỉ bổ sung phần tương tác/trình bày riêng và kiểm tra lại khi phần chiếm chỗ thay đổi. Quy tắc áp dụng cho vDesign/Main/bản chia RCB được chốt tại mục “Quy tắc bắt buộc cho pipeline render chung” trong `THUAT_TOAN_SAP_XEP_DAM.md`; thay đổi sau này phải giữ thống nhất pipeline này.
- Không tự sửa dữ liệu đầu vào. Render chỉ dựng đầu ra/cache, không sửa model dự án; khôi phục trạng thái dùng chung tạm thời trong `Finally`.
- Với thao tác chỉnh sửa có xác nhận: sửa bản sao độc lập, kiểm tra trước khi commit; hủy hoặc lỗi phải giữ nguyên dữ liệu và tệp đã lưu.

## Phải xin ý kiến trước khi sửa thư viện dùng chung

- Áp dụng cho mọi tệp trong các project thư viện dùng chung của solution: toàn bộ nhóm `kcs_common*`, `kcs_design_core*`, `kcs_drawingvisual`, `kcs_fem_core`, `kcs_open_xml`, `kcs_project_manager`, `QC02_Plugin`, `kcs_cad_extension` và các project dùng chung liên quan trong ảnh/danh sách solution.
- Nguồn hiện nằm dưới `D:\kcs-devteam-2027\common`; xác minh project reference trong solution hiện hành trước khi đọc hoặc đề xuất sửa thư viện.
- Trước khi thêm, sửa, xóa hoặc đổi tên bất kỳ tệp nào thuộc phạm vi trên (kể cả mã nguồn, XAML, tệp project và cấu hình), phải trình bày project/tệp dự kiến thay đổi, lý do và ảnh hưởng; hỏi ý kiến và chờ người dùng đồng ý rồi mới thực hiện.
- Yêu cầu sửa chức năng RCB hoặc ứng dụng đang làm không mặc nhiên cho phép sửa thư viện dùng chung. Chỉ thực hiện đúng phạm vi thư viện đã được người dùng chấp thuận trong phiên; nếu cần mở rộng phạm vi thì phải hỏi lại.
- Được đọc, tìm kiếm và đối chiếu API dùng chung để đề xuất phương án mà không cần xin phép. Ưu tiên dùng trực tiếp API hiện có hoặc adapter tại ứng dụng khi phù hợp; không tự sửa thư viện để tiện triển khai.

## Tra cứu trước khi tạo mới

- Dùng `rg` tìm tên nghiệp vụ và từ đồng nghĩa trong dự án và hai nguồn chung:
  - `D:\kcs-devteam-2027\common\kcs_common\kcs_common.vbproj`
  - `D:\kcs-devteam-2027\common\kcs_common_v2\kcs_common_v2.shproj`
- Nếu đường dẫn không tồn tại, tìm nguồn thực tế qua project reference; không coi thư viện là không có.
- Giới hạn tìm kiếm mặc định ở `*.vb`, `*.xaml` và file project. Nếu có chỉ mục API, đọc chỉ mục trước; chỉ mở file và vùng khai báo liên quan, không đọc toàn bộ thư viện.
- Xác minh chữ ký, kiểu dữ liệu, đơn vị, hệ tọa độ, mặc định và tác dụng phụ. Ưu tiên hàm, biến, hằng số, Enum và kiểu dữ liệu hiện có; chỉ tạo mới khi không có lựa chọn phù hợp.

## Viết và trình bày code

- Viết tường minh, dễ đọc và debug. Mỗi câu lệnh thực hiện một bước chính; không ghép nhiều phép gán hoặc tác dụng phụ trên một dòng.
- Giữ biểu thức đơn giản, khai báo và lời gọi hàm trên một dòng khi vẫn dễ đọc. Không tách mỗi đối số thành một dòng hoặc áp dụng giới hạn 80/120 ký tự máy móc.
- Khi câu lệnh khó đọc, tạo biến trung gian có tên rõ nghĩa. Chỉ xuống dòng theo nhóm logic, điều kiện hoặc thuộc tính; không chèn dòng trống giữa các câu lệnh cùng bước xử lý.
- Dùng `If...Else` cho các nhánh nghiệp vụ; không gộp nhiều nhánh vào toán tử `If` ba tham số hoặc một biểu thức dài.
- LINQ dài chia thành các bước trung gian có tên mô tả dữ liệu; không nối nhiều toán tử vào một câu khó đọc.
- Tên hàm mô tả hành động; mỗi từ/đoạn phân tách bằng `_` viết hoa chữ đầu. Hàm chính ngắn gọn, ví dụ `Draw_Mu`; hàm con riêng dùng `<Ham_Cha>_Ex_<Nhiem_Vu>`, ví dụ `Draw_Mu_Ex_Draw_Text`.
- Các chữ viết tắt nghiệp vụ RCB, RBS và CTK luôn viết hoa toàn bộ trong tên hàm, class, biến, property, control và chỗ gọi (ví dụ RCB_Import, Try_Set_RBS, RBSInput, clsRBS_CTKExport). Tên project/assembly và khóa dữ liệu lưu/trao đổi có hợp đồng riêng giữ tương thích; dùng JsonProperty tường minh khi tên CLR đổi cách viết.
- Không thêm tiền tố theo thư mục/nhóm như `UTC_`; tránh hậu tố mơ hồ `Helper`, `Internal` hoặc `Ex` đứng riêng.
- Mọi hàm, thủ tục, constructor, handler, field và property cấp class/module có XML `<summary>` tiếng Việt ngay trước khai báo. Nêu mục đích, dữ liệu, kết quả/tác động; bổ sung đơn vị, điều kiện, `<param>`, `<returns>` hoặc `<remarks>` khi cần.
- Cập nhật summary cùng hành vi; không chỉ lặp lại tên. Không gắn XML vào lambda/accessor riêng; biến cục bộ ưu tiên tên rõ nghĩa.

## Lỗi và thông báo

- Lỗi nghiệp vụ trả qua `List(Of String)` tên `msg_error`; mỗi thao tác độc lập gọi `msg_error.Clear()` trước khi thu thập lỗi.
- Module nghiệp vụ không tự hiển thị MessageBox/Toast. View ghép danh sách và hiển thị qua `ToastService` của `kcs_common_wpf`; không gọi `ToastManager` trực tiếp trong code mới.
- Chọn đúng loại thông báo `Info`, `Success`, `Warning`, `Error`.

## Theme và control WPF

- Thống nhất FontFamily="Segoe UI" cho chữ giao diện tại gốc mọi Window/UserControl để áp dụng cả khi mở từ ODA. Chỉ dùng font khác cho ký hiệu biểu tượng (ví dụ Segoe MDL2 Assets) hoặc chữ kỹ thuật trong bản vẽ; không đổi font CAD theo font giao diện.

- Trong XAML, thống nhất dùng `x:Name` để đặt tên control, không dùng thuộc tính `Name`; áp dụng các tiền tố đặt tên bên dưới, ví dụ `x:Name="txtH"`, `x:Name="btnClose"`.
- Tên TextBox dùng tiền tố `txt` và tên đại lượng, viết hoa chữ cái đầu sau tiền tố, ví dụ `txtH`, `txtB`.
- Tên ComboBox dùng tiền tố `cbb` và tên dữ liệu/chức năng, viết hoa chữ cái đầu sau tiền tố, ví dụ `cbbLevel`.
- Tên RadioButton dùng tiền tố `rdb` và tên dữ liệu/chức năng, viết hoa chữ cái đầu sau tiền tố, ví dụ `rdbLevel`.
- Tên Button dùng tiền tố `btn` và tên hành động, viết hoa chữ cái đầu sau tiền tố, ví dụ `btnClose`.
- Hàm xử lý sự kiện đặt tên theo mẫu `<TênControl>_<TênSựKiện>`, giữ đúng tên control và tên sự kiện, ví dụ `btnClose_Click`, `txtH_TextChanged`, `cbbLevel_SelectionChanged`, `rdbLevel_Checked`. Sự kiện của Window/UserControl gốc chưa có `x:Name` dùng `<TênClass>_<TênSựKiện>`, ví dụ `vMain_RCB_Loaded`.

- Không khai báo `Width`, `MinWidth`, `MaxWidth` trực tiếp trên TextBox. Dùng Grid với cột Auto/* theo nhãn và phần nhập liệu để ô co giãn theo form; không chuyển cùng một bề rộng cứng sang cột cha để lách quy tắc.
- Form ưu tiên kích thước mặc định gọn, giảm vùng trống cố định. Nội dung dài có cuộn; giữ cơ chế ghi nhớ kích thước người dùng và không cắt mất trường nhập khi thu nhỏ.


- Mỗi View/UserControl trực tiếp khai báo đủ bảy ResourceDictionary từ `/kcs_common_wpf;component/Themes/`: `KCS_FormTemplete.xaml`, `KCS_Colors.xaml`, `KCS_Effect.xaml`, `KCS_ButtonStyle.xaml`, `KCS_ButtonRadioStyle.xaml`, `KCS_DataGridStyle.xaml`, `KCS_ScrollBarStyle.xaml`.
- Dùng trực tiếp theme/style/control có sẵn; không tạo theme, `Style`, `ControlTemplate` hoặc `BasedOn` riêng trong View/UserControl. Bố cục đặt trên control hoặc phần tử cha.
- `Grid`, `UniformGrid` và `DataGrid` không khai báo `Margin` trực tiếp trong XAML hoặc code-behind. Khoảng cách cần thiết dùng hàng/cột đệm của Grid; không chuyển khoảng cách sang Margin/Padding của Border.
- `Border` trong mã giao diện dự án tuyệt đối không khai báo hoặc gán `Padding` hay `Margin`, kể cả trong XAML, code-behind, binding hoặc setter của style. Border chỉ làm nền, viền, bo góc hoặc hiệu ứng; khoảng cách trong/ngoài dùng hàng/cột đệm của Grid. Áp dụng cả borMain, header, nội dung, hàng nút và panel nổi. Khi đổi bố cục, giữ đúng vị trí Grid/DockPanel/ZIndex, trạng thái ẩn/hiện và kích thước nội dung; không tạo style hoặc control dùng chung mới để lách quy tắc.
- `TextBox` và `Button` không đặt trực tiếp `Height`, `MinHeight`, `MaxHeight`; chiều cao do theme quyết định.
- `Button` dùng style KCS phải giữ nguyên `Padding` của theme; không đặt `Padding` cục bộ trong XAML/code-behind để chỉnh bề rộng hoặc chiều cao nút (ví dụ `Padding="20,0"` làm mất đệm trên/dưới). Nếu cần chỉnh bề rộng, dùng `Width`/`MinWidth`; khoảng cách ngoài dùng bố cục cha hoặc `Margin`. Không ép chiều cao gián tiếp qua container; hàng nút lệnh cao 80 chỉ là vùng bố trí, cụm nút căn giữa và giữ chiều cao tự nhiên theo theme.
- `TextBox` nhập số liệu (số lượng, chiều dài, kích thước, cao độ, khoảng cách...) luôn mặc định `Width="100"`. Chiều cao vẫn theo theme chung.
- UserControl dùng tiền tố `uc` và tên chức năng/vai trò, ví dụ `ucColumnCapEditor`. Tên file XAML, `.xaml.vb`, `x:Class` và class phải giống nhau; đổi tên phải cập nhật mọi tham chiếu/project.
- ComboBox chọn dữ liệu hỗ trợ con lăn qua cơ chế chung có sẵn; không sao chép handler. Mỗi nấc đổi một lựa chọn hợp lệ, không vượt biên; bỏ qua khi rỗng/disabled/read-only, để dropdown mở cuộn tự nhiên. Cập nhật qua binding/`SelectionChanged` hiện có đúng một lần và chặn cuộn cha khi đã xử lý; giữ thao tác bàn phím/click và viewport.

## Mẫu Window dạng form

- Mọi form View dùng `ResizeMode="CanResizeWithGrip"`. Window không viền giữ `AllowsTransparency="True"`, `Background="Transparent"`, `WindowStartupLocation="CenterScreen"`, `WindowStyle="None"`; không dùng `ResizeMode="NoResize"`.
- Mỗi form phải lưu riêng kích thước Width/Height cuối cùng người dùng kéo và khôi phục ở lần mở sau, kể cả sau khi khởi động lại ứng dụng. Ưu tiên cơ chế lưu/khôi phục có sẵn của thư viện chung hoặc dự án; không ghi đè kích thước đã lưu bằng kích thước mặc định hoặc kích thước khi maximize/minimize.
- Lần mở đầu dùng kích thước mặc định phù hợp nội dung. Khi đã có kích thước lưu, dùng `SizeToContent="Manual"` để không tự co đè kích thước người dùng; giới hạn kích thước khôi phục theo MinWidth/MinHeight và vùng hiển thị khả dụng.
- Gốc là `Grid`, dùng hàng/cột đệm 5 để đặt `Border` tên `borMain` cách mép cửa sổ. borMain không có Margin/Padding; nền `KCS_BGWhiteColor`, viền `KCS_DarkPrimaryColor`, `BorderThickness="1"`, `CornerRadius="5"`, hiệu ứng `KCS_DropShadow`.
- Grid trong `borMain` có ba hàng: header `26`, nội dung `*`, nút lệnh `80` (công cụ đặc biệt được đổi chiều cao hàng nút).
- Header là `Border` hàng 0, nền `KCS_DarkPrimaryColor`, `CornerRadius="3,3,0,0"`, `x:Name="borHeader"`, `MouseDown="borHeader_MouseDown"`; bên trái favicon KCS và `lblForm_Title`, bên phải nút đóng style `KCS_CloseButton` với event `Click` tường minh.
- Nội dung ở hàng 1, dùng hàng/cột đệm Grid tạo khoảng cách 10. Vùng nút lệnh ở hàng 2, dùng hàng/cột đệm Grid tạo khoảng cách ngang 10 và dọc 5, chứa StackPanel căn giữa; hoàn thành dùng `KCS_SuccessButton`, hủy dùng `KCS_DangerButton`. Border nếu có ở hai vùng này không được có Margin/Padding.
- Không dùng `IsCancel`. Đóng/hủy qua event `Click`; code-behind quyết định đóng, `DialogResult` hoặc hủy. `borHeader_MouseDown` chỉ gọi `DragMove()` khi giữ chuột trái.
- Tạo View mới phải đổi đồng bộ tên file, class, `x:Class`, `Title`, `lblForm_Title`; không để tên mẫu.

## Dừng ứng dụng để build

- Người dùng cho phép chủ động dừng ứng dụng của dự án đang sửa nếu ứng dụng đang chạy và cần dừng để build, thay thế tệp đầu ra hoặc chạy bản mới; không cần hỏi lại quyền này ở mỗi lần thực hiện.
- Xác định đúng tiến trình qua đường dẫn executable của dự án trước khi dừng. Quyền này bao gồm ứng dụng đang chạy dưới debugger; không đóng IDE hoặc tiến trình của dự án khác.
- Ưu tiên đóng bình thường; nếu ứng dụng không thoát hoặc vẫn khóa tệp build, được phép kết thúc đúng tiến trình đó rồi tiếp tục build.

## Bố cục bản vẽ và kích thước

- Bố trí dựa trên hình học và phần chiếm chỗ thực của kết quả render theo đúng tỷ lệ, phông, nội dung chữ và đơn vị. Không dùng riêng tọa độ gốc, chiều cao chữ hoặc một khoảng dịch cố định để kết luận DIM/chữ đã hết chồng lấn.
- Khi kiểm tra ghi chú với DIM, dùng renderer hiện có để lấy chữ kích thước, đường kích thước, đường gióng và dấu đầu. Giữ định danh DIM cha cho các primitive. Không viết lại renderer DIM hoặc đổi giá trị/điểm đo để né chồng.
- Thứ tự bố trí phải phản ánh phụ thuộc: hình cố định → ghi chú/đường dẫn → DIM → trục/tên → căn hàng/ghép bản vẽ → kiểm tra cuối. Sau mọi thao tác dịch, căn hàng, đổi tỷ lệ hoặc đổi chữ làm thay đổi phần chiếm chỗ, phải tính lại bounds và kiểm tra lại các đối tượng liên quan.
- Kiểm tra cuối giữ quy tắc va chạm ghi chú, kể cả ghi chú với chữ hoặc nét DIM, và các kiểm tra trình bày khác đang áp dụng. Không xét va chạm giữa các thành phần của hai DIM. Quy tắc cho phép giao nét hoặc tiếp xúc của ghi chú đặt trong tài liệu nghiệp vụ.
- Nếu còn va chạm, bố trí lại đối tượng hoặc cả cụm trong phạm vi đã được cho phép rồi render/kiểm tra lại. Không giải quyết bằng cách giảm chữ, giãn cụm có quy tắc tiếp xúc, xóa nét, sửa dữ liệu đo hoặc bỏ qua lỗi. Không tìm được bố cục hợp lệ thì trả lỗi qua msg_error, không trả kết quả dựng dở như thành công.
- Mỗi lỗi bố cục được sửa phải có ca hồi quy tái hiện đúng hình học, B/H, tỷ lệ, nội dung chữ và loại DIM gây lỗi, kèm các biến thể lân cận có ý nghĩa. Kiểm tra riêng chữ/nét và giá trị/điểm đo; dùng phép kiểm tra độc lập hoặc dữ liệu kỳ vọng để tránh test lặp lại cùng sai sót của thuật toán.
- Xem ảnh từ renderer thật trên các tình huống đại diện, bao gồm khác kích thước/tỷ lệ và nhiều tầng DIM. Ghi rõ backend đã kiểm chứng và giới hạn còn lại; ảnh minh họa hoặc số lượng test đạt không chứng minh một loại va chạm chưa được kiểm tra.

## Nơi lưu kiểm thử của dự án RCB

- Tuân theo mục Thư mục kiểm thử trong [AGENTS.md ở gốc](../AGENTS.md#thư-mục-kiểm-thử), áp dụng cho mọi chat và cả ba project RCB.
- Mọi mã test, harness, script, fixture tự sinh, bản sao source/build riêng, log, ảnh và báo cáo kiểm thử do agent tạo đều đặt trực tiếp dưới `D:\ChatGPT_Temp_Test`; không để trong source, `Tests`, `work`, `Assets`, `bin` hoặc `obj` của project.
- Bộ test cũ lưu tại `D:\ChatGPT_Temp_Test\RCB`; runner phải chỉ rõ source/build sản phẩm và ghi mọi đầu ra ở thư mục kiểm thử bên ngoài.

## Kiểm tra và tài liệu

- Với dự án RCB, mọi lần chạy test phải chạy ngầm: không bật cửa sổ console/test trước màn hình, không kích hoạt cửa sổ WPF test hoặc giành focus của người dùng. Test cần dựng WPF phải dùng harness không kích hoạt cửa sổ; tiến trình phụ có tùy chọn cửa sổ phải khởi chạy ẩn. Không tự mở ứng dụng để chạy thử tương tác trên màn hình khi chưa được yêu cầu.

- Kiểm tra tập trung phần thay đổi trước; build khi sửa code. Mở rộng hồi quy khi có ảnh hưởng liên quan, thay thuật toán dùng chung hoặc phát hiện lỗi; không chạy toàn bộ bộ kiểm tra sau mỗi chỉnh sửa nhỏ.
- Tuân theo tỷ lệ, dữ liệu và phạm vi kiểm tra người dùng đã chốt. Không đổi hành vi sản phẩm chỉ để đạt test/tài liệu đã lỗi thời.
- Rà code vừa sửa về định dạng, summary, tái sử dụng và tác động lên dữ liệu. Thay đổi định dạng phải giữ nguyên hành vi.
- Khi thêm hoặc sửa chức năng, cập nhật mục tương ứng trong [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md) của kcs_rcb_app. Ghi hành vi đã triển khai và phạm vi đã xác minh.

## Thư mục lưu cấu hình và trạng thái ứng dụng

- Mọi tệp cấu hình, thiết lập lần cuối, phiên gần nhất, vị trí/kích thước cửa sổ và dữ liệu ghi nhớ của ứng dụng phải lấy đường dẫn qua `Helper_Func.Get_Config_Folder_v2`. Chọn đúng `ENUM_ConfigPath_Type` và thư mục con theo phần mềm; không tự ghép LocalAppData hoặc đặt cấu hình cạnh executable.
- Adapter chỉ bổ sung tên tệp/thư mục và tương thích dữ liệu cũ; không viết lại thuật toán xác định thư mục. Khi đổi nơi lưu, tiếp nhận dữ liệu cũ nếu đích chưa có, không ghi đè cấu hình mới hoặc xóa dữ liệu cũ.
- Tệp dự án do người dùng chọn qua Mở/Lưu vẫn theo đường dẫn đã chọn; đường dẫn tìm ứng dụng ngoài không phải tệp cấu hình.

## Quy tắc RCB: Progress khi Hoàn thành thiết kế dầm

- Khi người dùng bấm Hoàn thành trong Designer và kết quả hợp lệ được trả về Main, bắt buộc hiển thị Progress dùng chung trong suốt bước nhận dữ liệu, dựng preview và ghi nhận thay đổi. Áp dụng cho cả thêm mới và hiệu chỉnh dầm qua Designer.
- Luồng OpenBeamDesigner phải gọi CommitDesignerResult bên trong Run_Project_Progress và truyền callback tiến trình tới các bước xử lý hiện có. Không gọi trực tiếp bỏ qua Progress, không xóa callback hoặc thay bằng toast thông báo hoàn tất. Nếu tái cấu trúc hoặc chuyển View giữa project, phải giữ hành vi này; chỉ bỏ khi người dùng yêu cầu rõ.
- Hủy hoặc xác nhận không hợp lệ không bắt đầu bước nhận dầm về Main. Khi đã bắt đầu, Progress phải được cập nhật theo công việc thực tế và đóng trong Finally, khôi phục trạng thái tương tác của Main kể cả khi lỗi; giữ nguyên cơ chế phục hồi dữ liệu.

- Trước khi sửa các luồng render/Space/hover/pan/preview/thêm-copy/chia dầm, đọc và giữ các ràng buộc trong [Quy tắc tối ưu tốc độ xử lý RCB](QUY_TAC_TOI_UU_TOC_DO_XU_LY.md). Phân biệt tối ưu đã triển khai, số đo lịch sử và điểm còn cần tối ưu; không bỏ cache, worker hoặc Progress khi tái cấu trúc.

