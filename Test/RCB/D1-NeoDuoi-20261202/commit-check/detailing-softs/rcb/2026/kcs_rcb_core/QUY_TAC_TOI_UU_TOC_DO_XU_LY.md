# Quy tắc bảo toàn và tối ưu tốc độ xử lý RCB

> Chuẩn hóa theo CodeX: 03/11/2026. Sản phẩm: kcs_rcb_app; module: kcs_rcb_core.  
> Loại tài liệu: Ràng buộc kỹ thuật phải giữ; số đo và trạng thái lịch sử phải đọc theo đúng mốc.  
> KB cho người dùng/chatbot: [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md). Phân loại và mức chứng cứ: [Bản đồ tài liệu](TAI_LIEU_RCB.md).  
> Đợt chuẩn hóa CodeX ban đầu chỉ sửa Markdown, không kiểm thử lại toàn bộ nội dung. Các cập nhật sau ghi riêng phạm vi và bằng chứng theo mốc; giữ kết quả gốc, không coi đề xuất hoặc số đo cũ là bảo đảm hiện hành.

Cập nhật: 03/11/2026.

### Bổ sung đổi scale không gian và chia lại phần sau

- Bổ sung chọn nhiều: MouseMove khi quét chỉ vẽ rectangle qua `SYS_OverlayVisual.DrawRect`; chỉ xét bounds khung khi kết thúc. Không đo chữ hoặc dựng lại model mỗi lần di chuột. Batch gán đủ hệ số cho các khóa trước rồi dựng nguồn/chia mỗi dầm một lần từ khung chọn nhỏ nhất, giữ Progress và rollback toàn nhóm. Không chuyển thành lặp chia riêng từng khung.

- Ô bản chia nhập hệ số Decimal so với khung gốc, không nhập mẫu số: B/H vùng = B/H 1:1 × tỷ lệ triển khai × hệ số. `Try_Scale_Space` chỉ đổi dữ liệu đầu vào để gọi cùng lõi; giữ pipeline/cache/worker/Progress và kiểm tra. `SplitSpaceFactors` lưu hệ số không phụ thuộc mẫu số triển khai; map mẫu số cũ chỉ dùng tương thích.

- Đổi scale khung K phải chạy cùng bộ chia/bố trí từ K đến cuối dầm; giữ các khung trước và scale riêng từng khung sau. Không thay bằng dịch các phần cũ khi điểm chia cần đổi theo cỡ khung mới.
- Chụp đầu vào độc lập trong `SplitBeamLayout.SourceContext` của phiên. Mỗi thao tác dựng nguồn một lần rồi dùng lại khi xét từng đoạn. Dựng lại dự án áp dụng đủ map từ override đầu tiên; không lặp dựng nguồn cho từng khóa. Context không serialize cùng tệp dự án.
- Main dùng Progress và hủy preview đang chờ trước khi dựng thử; chỉ commit scale/kết quả khi toàn bộ phần sau hợp lệ. Giữ worker chia lô, cache nguồn, kiểm tra native, dữ liệu và rollback hiện có.

Tài liệu tập trung các tối ưu đồ họa/xử lý đã triển khai, hành vi phải giữ khi sửa code và những điểm còn chậm. Áp dụng cho Designer (vDesign), Main, preview và chia dầm trong RCB. Đây không phải yêu cầu triển khai thêm tính năng. Quy chuẩn code, quyền sửa thư viện và phạm vi công việc tiếp tục theo AGENTS.md; yêu cầu trực tiếp của người dùng được ưu tiên.

## 1. Nguyên tắc bắt buộc

- Chốt 07/11/2026: render vẫn hoàn tất khi bộ bố trí đã thử né và còn va chạm trình bày. Khi vòng dò quay lại đúng trạng thái đã thử, dùng bố cục đầy đủ trước vòng dò. Giữ kiểm tra hình học, chân chỉ, biên và khung, cùng các cơ chế cache/worker hiện có. [Quy tắc pipeline](THUAT_TOAN_SAP_XEP_DAM.md#quy-tắc-bắt-buộc-cho-pipeline-render-chung).
- Ngoại lệ nghiệp vụ được người dùng yêu cầu ngày 03/11/2026: va chạm trình bày của DIM/ghi chú thép tách rời không chặn tách. Đây là thay đổi hành vi, không phải bỏ kiểm tra để tăng tốc. Vẫn giữ hình học/dữ liệu, bounds/khung và cách chặn cặp đối tượng thường; xem mục “Cho phép va chạm khi tách thép” trong THUAT_TOAN_SAP_XEP_DAM.md.
- Tối ưu phải giữ đúng dữ liệu thép, hình học, số hiệu, quy cách, móc/cung, tỷ lệ, nội dung chữ và điểm đo/giá trị DIM.
- Không tăng tốc bằng cách bỏ kiểm tra va chạm, xóa nét/chữ/DIM, thu nhỏ chữ, giảm độ chính xác hoặc nhận bản vẽ chưa hoàn chỉnh như thành công.
- Render và preview không được sửa model dự án. Sửa trên bản sao; chỉ nhận kết quả hợp lệ. Lỗi/hủy phải giữ dữ liệu và bản vẽ đã chấp nhận, phục hồi trạng thái renderer tạm trong Finally.
- Giữ một lõi nghiệp vụ dùng chung cho Designer/preview/chia/xuất phù hợp; không tạo bản thuật toán riêng chỉ để benchmark nhanh hơn.
- DIM trên Main phải theo vDesign: với cùng dữ liệu và thiết lập, dùng cùng kết quả/lõi dựng DIM của vDesign, không đặt quy tắc DIM riêng cho Main. Tối ưu cache/worker không được làm khác điểm đo, giá trị, nội dung, style, tỷ lệ hiệu lực, thứ tự tầng DIM hoặc vị trí tương đối của DIM với hình dầm.
- Không bỏ cache, cơ chế tạo muộn, worker hoặc callback Progress đã có chỉ để đơn giản hóa code. Khi thay cách triển khai, phải kiểm chứng tương đương về dữ liệu, hiển thị và hiệu năng của thao tác bị ảnh hưởng.
- Không tự sửa thư viện dùng chung hoặc KSD để tối ưu RCB. Tuân theo phạm vi phê duyệt trong AGENTS.md.

## 2. Designer: thêm thép, sửa thép và bấm Space

- Bổ sung sau bước dùng cache ngày 03/11/2026: đoạn quét/trục/mảnh thép được cập nhật theo tập khóa thêm/bớt trên primitive nguồn/native đã nạp; không ghép drawing, nạp lại palette hay lập lại chỉ mục chỉ vì chuyển giữa ba loại này. Giữ màu/độ đậm/trạng thái gốc khi bỏ chọn. Preview/theme/vùng hình học đổi vẫn làm mới đúng phụ thuộc; chi tiết số đo và giới hạn mở editor lần đầu tại [DESIGNER_SELECTION_DELTA](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DESIGNER_SELECTION_DELTA.md>).

- Cập nhật 03/11/2026: nhận vùng quét M/K/K3 và chọn trục dùng `Refresh_Selection` từ nguồn render đã nhận; không dựng lại dầm chỉ để chọn, giữ cache làn/đoạn/vùng hình học và nguồn mặt cắt. Vẫn ghép/nạp lại phần tương tác khi đổi loại chọn. Space hoặc thay model thật vẫn dựng/kiểm tra đầy đủ; không bỏ kiểm tra DIM/ghi chú. Số đo, hồi quy và giới hạn pixel sau Space tại [DESIGNER_SELECTION_CACHE](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DESIGNER_SELECTION_CACHE.md>).

### Tối ưu đã triển khai cần giữ

- Dùng clsRCB_CachedDrawingVisual cho hình chính và mặt cắt; tái sử dụng vector glyph khi các đầu vào liên quan không đổi.
- Dùng clsRCB_TextMeasure để tái sử dụng phép đo chữ khi nội dung, font, vị trí, tỷ lệ và môi trường đo phù hợp. Không dùng chiều cao chữ hoặc bounds ước lượng thay cho phép đo thật.
- Adapter chữ preview sao chép tường minh các thuộc tính cần thiết, tách điểm chèn và metadata; không quay lại JSON toàn primitive ở đường tương tác đã tối ưu nếu chưa có chứng cứ cần thiết.
- Kiểm tra mặt cắt dùng cache PathGeometry cục bộ cho các đoạn trong cùng lượt kiểm tra. Vẫn chạy phép giao WPF với đúng bề dày/dung sai; không tái sử dụng cache hình học qua lượt chỉnh sửa khác.
- Primitive DIM trong bước Align_Row được tái sử dụng trong cùng giai đoạn bố trí/kiểm tra; làm mất hiệu lực đúng khi dịch hàng DIM và khi kết thúc giai đoạn.
- Cụm ghi chú chỉ dựng hướng đối diện khi hướng đầu chưa hợp lệ; dùng lại ứng viên trong cùng lần bố trí. Không giữ hình học cụm cũ qua model/lần render khác.

### Hành vi phải giữ

- Sau Space, hình học, cốt thép, mặt cắt, ghi chú và DIM vẫn phải được dựng/kiểm tra theo thay đổi thực tế trước khi nhận kết quả.
- Khi áp dụng thay đổi hình học nhịp/gối hoặc đổi kiểu dầm trong Designer, dịch vụ chuẩn bị ứng viên với thép chủ và đai mặc định rồi dựng và kiểm tra một lượt bằng thiết lập và cache của Designer. Preview nhận bản vẽ native, mặt cắt và các dữ liệu render từ chính lượt này. Kết quả chỉ truyền trong thao tác hiện tại. Lỗi giữ bản nháp, bản vẽ và lịch sử đã nhận. [Quy tắc pipeline](THUAT_TOAN_SAP_XEP_DAM.md#nhận-kết-quả-dựng-khi-sửa-hình-học-trong-designer).
- Khi sửa cốt đai chỉ tác động đến một nhịp, Designer cũng dùng thiết lập, cache và kết quả của một lượt dựng thử để nhận bản vẽ. Vùng đai của nhịp sửa và các dữ liệu dùng chung như số hiệu, DIM, ghi chú, mặt cắt vẫn đi qua pipeline đầy đủ. Nếu dựng thất bại, giữ bản nháp, bản vẽ và lịch sử đã nhận.
- Khi chọn nhịp đang có bản vẽ hoặc mở danh sách Type, Designer dùng bản vẽ đã nhận. Khi đổi Type riêng một nhịp trong mặt đứng thường, dùng lại biên các nhịp còn lại và giữ X, Y, chiều ghi chú của chúng. Dựng, bố trí và kiểm tra va chạm trong vùng nhịp đổi cùng phần giao liên quan ở gối. Số hiệu và chân chỉ theo mảnh thép thật nếu thay đổi qua gối. Lõi thép liên tục và đánh số dùng chung toàn dầm.
- Không suy ra rằng cache glyph cho phép bỏ render model khi vừa sửa thép hoặc thông số hình học.
- Giữ chọn thanh, hover, xác nhận, Undo/Redo và rollback khi lỗi.
- Kết quả cache phải tương đương cold render; đối chiếu dữ liệu và ảnh renderer thật khi sửa cache.
- Bổ sung 07/11/2026. Sau khi sao chép biên bê tông từ cache hoặc dùng lại biên nhịp ngoài vùng đổi Type, gắn mỗi đoạn biên vào đúng profile của model dựng hiện tại theo vùng nhịp và các giá trị profile. Hai cạnh của cùng vùng nhấn Type1 cần trỏ cùng profile để bước dựng tuyến thép nhận đủ cạnh chuyển tiếp. Nếu thiếu dữ liệu hoặc không khớp duy nhất, dựng lại phần biên qua pipeline chung. Kiểm chứng Space và đổi Type riêng nhịp trên mẫu D4. [Hồi quy cache](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/SpaceIncremental.Tests.cs>).

## 3. Hover, pan và zoom

- Hover cùng tập primitive và cùng viewport không dựng lại nền ghi chú/toàn cảnh.
- Làm mất hiệu lực cache hover khi thay bản vẽ, xóa preview, đổi viewport/tập hover, mouse-up hoặc rời vùng theo cơ chế hiện có. Thuộc tính hiển thị tạm phải được phục hồi.
- Pan chuột giữa của Designer dùng điều hướng/cache frame có sẵn của ctrDrawingVisual; không quay lại tự Draw toàn bộ vector ở mỗi MouseMove.
- Nạp thêm khi vượt overscan, vẽ đầy đủ khi kết thúc pan; giữ nhấp đúp chuột giữa để fit, xử lý mất capture và chặn hover trong khi pan.
- Chỉ đổi biến đổi hiển thị không được kích hoạt dựng lại model hoặc đo lại toàn bộ chữ/DIM không thay đổi.

## 4. Mở Designer và vùng hiển thị đang ẩn

- Bổ sung UIA 04/11/2026: nguồn bảng trục phải sẵn trước khi chuẩn bị control/peer; SetCurrentValue chỉ nạp cùng AxisRows, giữ BindingExpression và identity container. Lần đầu có listener cấu trúc chuẩn bị overlay bằng viewport thật và peer WPF chuẩn; không đổi provider, pattern, role, notification hoặc theme để tăng tốc. Trạng thái Hidden tạm phải phục hồi trong Finally; không lặp chuẩn bị ở lượt chọn tiếp hoặc nạp sớm khi mở Designer. Đo đủ chi phí chuẩn bị trong callback và tổng tới idle, kiểm tra native client đọc/chọn/cập nhật được sau thay row và cache còn hợp lệ. Số thông báo giảm không tương đương cùng tỷ lệ giảm thời gian; xem [AXIS_UI_AUTOMATION](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/AXIS_UI_AUTOMATION.md>).

- Bổ sung Dispatcher 03/11/2026: bảng tên trục đồng bộ row theo số gối/nhãn hiện hành, giữ row/container bằng nhau và chỉ thay phần đổi; không Clear/Add toàn bảng mỗi lần pick. Bỏ nội dung nhập chưa nhận khi bind như contract cũ, không dùng reference model thay cho đối chiếu giá trị. Selection giữ dòng bắt đầu auto nhỏ nhất, không phát lại cho cùng tập; chuyển trục không ẩn/hiện panel trung gian. Giữ automation peer/notification, binding và validation cho thay đổi thật; không tắt trợ năng hoặc đổi priority để giấu chi phí native. Đo callback/Layout/Dispatcher tách riêng, dùng cùng nền source khi có sửa đổi đồng thời. Số đo chọn tiếp và giới hạn lần đầu tại [AXIS_DISPATCHER](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/AXIS_DISPATCHER.md>).

- Bổ sung UpdateLayout 03/11/2026: riêng bảng tên trục dùng factory DataGridRow native, bỏ default theme trước Initialize chỉ khi RowStyle hiện có đã cấp Template; giữ SnapsToDevicePixels như native. Không thêm template/style hoặc áp dụng rộng sang bảng khác; thiếu template thì dùng theme mặc định. Giữ binding, kiểm tra dữ liệu, cache, tạo muộn editor và pixel tuyệt đối; không chuyển công việc sang mở Designer. Phân biệt probe từng bước với đo control sản phẩm tại [AXIS_UPDATE_LAYOUT](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/AXIS_UPDATE_LAYOUT.md>).

- Bổ sung WPF 03/11/2026: phân biệt callback, UpdateLayout và Dispatcher/render; không gọi toàn bộ tới idle là thời gian DataGrid layout. Designer giữ bounds các nhánh vector tĩnh bằng visual con, cập nhật phần lựa chọn thay đổi và tránh vẽ lại toàn cảnh ở MouseUp/Leave. Nguồn/viewport/tỷ lệ/chế độ nét đổi phải làm mới cây; Draw mới phải xét lại hover. Giữ transform trong DrawingContext để khớp alpha glyph native. Không đổi theme hoặc bỏ kiểm tra pixel để đạt số đo. Kết quả và giới hạn tại [AXIS_EDITOR_LAYOUT](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/AXIS_EDITOR_LAYOUT.md>).

- Bổ sung 03/11/2026: chọn trục chỉ tạo editor tên trục qua `Ensure_Axis_Label_Editor`; không tạo cả nhóm nhịp/gối/đai/sàn/dầm phụ. Giữ instance và sự kiện, đăng ký tên một lần; khi nhận/khôi phục model phải bind lại editor trục kể cả nhóm hình học chưa tồn tại. Nhóm hình học được tạo sau phải dùng lại editor trục đã có. Không chuyển chi phí sang nạp trước khi mở Designer. Số đo layout còn lại và kiểm chứng tại [AXIS_EDITOR_STARTUP](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/AXIS_EDITOR_STARTUP.md>).

- Không tạo Helix/viewport 3D ngay khi mở form 2D. Tạo khi bật View 3D lần đầu với dữ liệu hợp lệ, sau đó dùng lại control trong phiên.
- Không gọi refresh 3D khi vùng 3D đang ẩn.
- Các editor nhịp/gối/cốt đai/bản sàn/dầm phụ–trụ/tên trục được tạo khi cần mở; các lần sau dùng lại và bind model mới nhất. Không làm mất sự kiện, FindName hoặc Undo/Redo khi editor chưa tồn tại.
- Khi mặt cắt ẩn, vẫn dựng và kiểm tra nguồn mặt cắt; hoãn nạp palette/primitive, Fit và Draw viewport tới khi hiện lại. Không biến việc trì hoãn vẽ thành bỏ kiểm tra.
- Chuẩn bị metadata JSON chỉ làm với contract/DTO phù hợp, không chạm model/control WPF trong Task và không chờ công việc chuẩn bị tùy chọn trên UI.
- Tạo muộn chuyển chi phí sang lần sử dụng đầu tiên; không mô tả là đã loại bỏ hoàn toàn chi phí đó.

## 5. Main: preview, chuyển tầng và chọn dầm

- Đổi cách thể hiện thép dọc toàn dự án từ Main dùng `clsRCB_ProjectOpen.Try_Prepare` và nhóm worker STA hiện có trên bản sao. Khi có snapshot chia, tự chia lại đúng các dầm đã chia qua `Try_Resplit_Stored`, truyền thiết lập riêng từng dầm vào cùng pipeline/worker; giữ tỷ lệ, hệ số khung, bounds và mọi kiểm tra. Dùng bản gốc/cache mới, không tiếp tục dùng primitive chế độ cũ. Giữ Progress tới hết chia/nhận/ghép/hiển thị; chỉ commit nếu cả bản gốc lẫn bản chia hợp lệ, lỗi một dầm giữ nguyên toàn bộ lô. Một dầm hoặc thiếu worker giữ fallback tuần tự; không suy ra thao tác luôn chạy nhiều worker hoặc bảo đảm tốc độ trên mọi dữ liệu. Contract và hồi quy ngày 03/11/2026: [thuật toán](THUAT_TOAN_SAP_XEP_DAM.md), [báo cáo chia lại](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/MAIN_PRESENTATION_AUTO_RESPLIT.md>).
- vDesign là chuẩn DIM cho Main. Khi nhận dầm từ vDesign, ưu tiên dùng lại snapshot đã dựng và kiểm tra hợp lệ nếu snapshot còn khớp dữ liệu/môi trường. Nếu cần dựng lại, phải đi qua cùng lõi DIM của vDesign; không dựng một phương án DIM khác chỉ dành cho preview Main.
- Khi ghép bản vẽ, dịch nguyên cụm DIM cùng hình dầm; không tự bố trí lại tầng DIM, sửa điểm đo hoặc đổi giá trị để phù hợp khung Main. Khi thay dữ liệu/tỷ lệ, dựng lại bằng cùng quy tắc vDesign rồi mới nhận kết quả hợp lệ.
- Đối chiếu Main với vDesign sau khi quy về cùng tọa độ và cùng đầu vào/tỷ lệ. So cache với cold render của riêng Main chưa đủ chứng minh DIM trên Main đã theo đúng vDesign. Đây là quy tắc phải kiểm chứng, không phải khẳng định mọi đường dựng hiện tại đã được đối chiếu đạt.
- Giữ clsRCB_PreviewCache và chữ ký dữ liệu/môi trường hiện có. Kiểm tra tính hợp lệ trước khi dùng cache.
- Mở/khôi phục dự án chuẩn bị snapshot và khung xem riêng của từng dầm, cùng khung tầng, palette hiện hành, bounds primitive và vùng chọn theo pipeline hiện có.
- Chọn dầm có cache hợp lệ phải dùng lại khung sẵn có; không dựng lại hình học/DIM, tạo lại palette hoặc đo lại chữ chỉ vì chọn dòng.
- Dầm thay đổi chỉ làm mất hiệu lực dữ liệu phụ thuộc dầm đó; thay thiết lập ảnh hưởng render phải làm mất hiệu lực các khung liên quan. Không Clear toàn bộ cache theo thói quen.
- Preview worker tách công việc dựng khỏi UI; không đồng nghĩa với nhiều dầm luôn được xử lý song song.
- Khi đổi yêu cầu nhanh, chỉ nhận kết quả của yêu cầu còn hiệu lực. Giữ xử lý hủy, kết quả lỗi thời, đóng cửa sổ và lỗi worker; không nhận kết quả nửa chừng.
- Việc nhận/vẽ WPF trên Main vẫn thuộc luồng giao diện. Không chuyển DependencyObject đang dùng sang Task tùy ý.

## 6. Hoàn thành Designer, thêm và copy dầm

### Progress bắt buộc

- Sau khi Hoàn thành hợp lệ và trả kết quả từ Designer, OpenBeamDesigner phải nhận dầm qua Run_Project_Progress, truyền callback vào CommitDesignerResult và các bước dựng preview.
- Giữ Progress cho cả thêm và hiệu chỉnh qua Designer, cũng như luồng copy hiện có. Không thay bằng toast hoàn tất hoặc bỏ callback để rút ngắn code.
- Progress phản ánh công việc thực tế, được đóng trong Finally và khôi phục trạng thái tương tác của Main cả khi lỗi. Hủy/xác nhận không hợp lệ không bắt đầu nhận dầm về Main.
- Progress chỉ báo tiến trình, không phải cơ chế đa luồng và không tự làm phép tính nhanh hơn.

### Giới hạn hiện tại

- Lượt đo trước sửa ngày 02/11/2026 xác nhận thêm/copy dựng mỗi dầm hai lần: kiểm tra/snapshot tại dịch vụ dự án rồi dựng preview Main.
- Đã sửa đường Hoàn thành từ Designer: ResultDrawing giữ snapshot native của lần xác nhận hợp lệ; Main chuyển snapshot vào Try_Prepare_Beam để ghép preview, giữ nguyên DIM. Bước kiểm tra dữ liệu tại dịch vụ Main vẫn chạy; observer kiểm chứng còn một lượt render kiểm tra ở Main, không thêm lượt render preview ở đường nhận snapshot này.
- Copy và các caller không có snapshot vẫn dùng đường dựng hiện có. Chưa loại bỏ mọi render lặp trong các luồng đó; không suy rộng số lần render của đường Hoàn thành sang toàn ứng dụng.
- Bước xác nhận model trong Designer là một phạm vi đo riêng; không gộp thời gian nhận dầm về Main thành toàn bộ thời gian từ lúc bấm Hoàn thành.

## 7. Chia nhiều dầm

### Hiện trạng đã triển khai ngày 02/11/2026

- clsRCB_SplitWorkers dùng 2–4 tiến trình STA riêng, phân phối động từng dầm; mỗi worker có trạng thái renderer độc lập.
- Lượt chia dùng tối đa bốn worker, theo số dầm của lô. Lượt mở dự án chọn số worker theo CPU như trước.
- Khi có lô worker, luồng gọi lấy bản gốc từ cache hoặc dựng bản gốc trong lúc các tiến trình worker chuẩn bị dầm. Bản gốc và kết quả theo dầm được nhận đủ trước khi xếp bound.
- Một dầm hoặc host thiếu executable worker sử dụng đường tuần tự hiện có. Khi triển khai phải kiểm tra worker x86/x64 nằm cạnh đúng DLL và khớp kiến trúc caller.
- Mỗi worker dùng nguyên thuật toán chia/renderer/kiểm tra. Giữ xác minh RequestId, BeamId và định danh DLL; giữ độ chính xác và tham chiếu dữ liệu trong trao đổi.
- Phép đo chữ trong lượt chia dùng lại bound tại gốc chèn theo nội dung, phông, tỷ lệ, góc, căn lề và môi trường chữ. Tịnh tiến Rect theo điểm chèn. Kiểm tra giao nét và glyph dùng footprint WPF tại tọa độ thật. Cache Preview và Designer lưu phép đo tại vị trí thật.
- Nhận kết quả theo thứ tự nguồn. Chốt nhãn và bound trước khi tính vị trí theo điểm đổi chiều cao. Vòng tìm bố cục chỉ đọc bound, số dòng và sức chứa khung. Sau khi chọn bố cục, tính Offset và giao bản chụp cho bản xem trước và xuất CAD.
- Dầm không chia được phải được bỏ qua và báo lý do theo quy tắc nghiệp vụ; không nhận phần dựng dở hoặc tự đổi cách chia để báo thành công.
- Giữ Progress trong lô, đóng worker sau lô/lỗi hoặc khi parent thoát, giữ các kết quả ngoài phạm vi chia lại.

### Phân biệt các loại thời gian

- Thời gian toàn thao tác gồm chuẩn bị bản gốc/cache, đóng gói yêu cầu, khởi động worker, render/chia, truyền/đọc kết quả, ghép và vẽ WPF.
- Không tuyên bố thời gian toàn thao tác chính là thời gian thuật toán worker.
- Điều phối Main hiện vẫn đi qua hàm đồng bộ và cập nhật Progress/Dispatcher; có worker không có nghĩa toàn bộ đường xử lý đã bất đồng bộ hoặc UI không bao giờ khựng.
- Không thay worker bằng Parallel.ForEach/Task.Run trực tiếp quanh renderer có biến toàn cục. Render_Lock có thể tuần tự hóa công việc; bỏ khóa có thể gây sai dữ liệu.

## 8. Quy tắc sử dụng và làm mất hiệu lực cache

| Thành phần | Phạm vi dùng lại | Khi phải bỏ/làm mới |
|---|---|---|
| Glyph/vector chữ | Khi đầy đủ đầu vào hiển thị tương thích | Đổi nội dung, font, vị trí, màu, tỷ lệ hoặc môi trường liên quan |
| Bounds chữ | Đúng đầu vào phép đo hiện có | Đổi thuộc tính ảnh hưởng phần chiếm chỗ |
| PathGeometry kiểm tra mặt cắt | Một lượt kiểm tra | Kết thúc lượt hoặc đổi hình học |
| Primitive DIM trong Align_Row | Giai đoạn bố trí tương ứng | Dịch/thay DIM, hết giai đoạn |
| Ứng viên cụm ghi chú | Một lần bố trí cụm | Đổi model hoặc lần render |
| Hover | Cùng viewport và tập primitive | Thay nguồn, viewport, tương tác kết thúc/rời vùng |
| Khung preview dầm/tầng | Phiên dữ liệu và môi trường có chữ ký hợp lệ | Đổi model/thiết lập/phụ thuộc tương ứng |

Bảng này mô tả ràng buộc, không thay thế khóa cache hoặc API hiện có. Cache không được ghi vào model dự án để giả lập dữ liệu nghiệp vụ; việc lưu cấu hình phải qua đường dẫn cấu hình chuẩn.

## 9. Cách đo và chống chậm trở lại

1. Chọn đúng thao tác: mở đầu, mở lại, Space, hover, pan, nhận dầm, copy, chia một dầm hoặc chia cả tầng. Tách UI phản hồi khỏi tổng thời gian hoàn thành.
2. Dùng cùng model, thiết lập, tỷ lệ, theme, viewport, kiến trúc x86/x64 và backend; ghi rõ DLL/bản build. Không so hai fixture khác nhau để tuyên bố tăng tốc.
3. Tách cold/warm và thời gian chuẩn bị cache khỏi thao tác dùng lại cache. Đo nhiều lượt khi đánh giá mức cải thiện; ghi trung vị/P95 hoặc số lượt và độ dao động.
4. Ghi số lần render, miss bounds chữ và các bước tốn thời gian bằng observer hiện có. Không cộng các mốc lồng nhau như những khoảng độc lập.
5. Kiểm tra dữ liệu, native DIM/điểm đo, glyph/nét và ảnh renderer thật; cache phải khớp đường không cache. Số assertion không thay số ca hình học độc lập.
6. Giữ ca hồi quy lỗi/hủy/Undo/Redo/mất capture/đổi tỷ lệ/đổi theme và yêu cầu worker lỗi thời tùy phạm vi sửa.
7. Không đặt độ trễ giả, bỏ lỗi hoặc thay dữ liệu mẫu để đạt mục tiêu thời gian. Nếu chậm hơn, xác định bước phát sinh và ghi rõ trước khi kết luận tối ưu.
8. Build phần sửa và chạy bộ kiểm tra liên quan; không chạy toàn bộ hồi quy nặng sau mỗi chỉnh sửa giao diện nhỏ. Cập nhật tài liệu khi hành vi cache/worker thay đổi.

Không có ngưỡng mili giây bảo đảm cho mọi máy/dầm. Các số dưới đây là bằng chứng đo trên những mẫu đã nêu, không phải SLA hoặc khẳng định code hiện tại luôn đạt lại đúng số cũ.

## 10. Số đo đã lưu và giới hạn

| Phạm vi | Số đo lịch sử | Điều kiện/nguồn |
|---|---|---|
| Repaint Designer | 13,791 → 1,801 ms/khung | Mẫu bốn nhịp, native so với cache, theme Revit |
| Space bố trí thép | 321,110 → 254,826 ms | Trung bình tám thao tác, cùng mẫu, mặt cắt ẩn nhưng vẫn kiểm tra nguồn |
| Mở lại Designer | 470,002 → 423,595 ms | Trung bình năm lần trên mẫu tương ứng |
| Khởi tạo XAML | 371,261 → 192,288 ms | Ba cặp tiến trình, editor tạo muộn; không suy ra render đầu cũng giảm tương ứng |
| Chia 100 bản sao dầm | 150,409 → 59,410 s | x86, tuần tự so với bốn worker; fixture, không phải 100 dầm khác nhau của người dùng |

### Lượt đo thao tác Main ngày 02/11/2026

| Thao tác | Mẫu một nhịp | Mẫu năm nhịp GC3 |
|---|---:|---:|
| Nhận dầm đã xác nhận vào Main | 0,39 s | 0,97 s |
| Copy một dầm | 0,51 s | 0,98 s |
| Chia một dầm và hiển thị | 1,59 s | 2,53 s |
| Chia tầng 14 dầm và hiển thị | 8,31 s | 9,15 s |

- Hai cột là hai tiến trình/lượt đo riêng, không phải trung bình hoặc so sánh trước/sau tối ưu.
- Tầng ban đầu có 12 dầm, sau thêm/copy có 14. Chia lô có 11 thành công, ba bị bỏ qua vì không tìm được cách chia tại trục vừa khung; không coi là cả 14 dầm đều chia thành công.
- Thêm đo từ bước nhận kết quả sau xác nhận, chưa gồm TryConfirmBeam và ghi thiết lập của Designer. Hàng đợi thống kê nền được tách khỏi phép đo; không đại diện toàn bộ tải nền trong phiên người dùng.
- Một mẫu tầng Type3 bị lỗi bố trí giữa RCB_BAR_1 và DIM:464:RCB_DIM_PROFILE_1_TOP_STEP:100 ngay khi dựng tầng ban đầu. Đã ghi riêng, không tính như mẫu hiệu năng thành công hoặc dùng để kết luận mọi mẫu Type3 đều lỗi.
- Lượt đo chỉ dùng bản sao dữ liệu kiểm tra, chưa sửa các điểm chậm nêu trên. Chưa kiểm chứng DWG native trong KSD.

## 11. Nguồn tham chiếu và kiểm tra liên quan

- TONG_HOP_CHUC_NANG.md: các mục tối ưu Designer/Space, mở form, preview/chuyển tầng/chọn dòng, pan và chia worker; giữ lịch sử phép đo và điều kiện kiểm chứng.
- Services/clsRCB_CachedDrawingVisual.vb, clsRCB_TextMeasure.vb, clsRCB_PreviewCache.vb, clsRCB_DesignerRender.vb, clsRCB_DesignerPerformance.vb, clsRCB_SplitDrawing.vb và clsRCB_SplitWorkers.vb: phần triển khai trong core.
- kcs_rcb_app/MainWindow.xaml.vb, MainWindow.SplitDrawing.vb và Func/RCB/Services/clsRCB_PreviewWorker.vb: điều phối Main, Progress và preview worker.
- Tests/Run-SpaceProfileTests.ps1: hồi quy Designer/Space/cache; Tests/Run-DesignerPanTests.ps1: pan; Tests/DesignerStartup.Tests.cs: tạo muộn/khởi tạo.
- kcs_rcb_app/Tests/Run-DesignerMainDimensionsTests.ps1: bấm Hoàn thành thật, so DIM native vDesign trước xác nhận với snapshot, so Main sau loại độ dịch ghép, bảo toàn snapshot và lỗi/hủy; mẫu bốn nhịp ở tỷ lệ 20/25/30, gồm thêm và hiệu chỉnh.
- kcs_rcb_app/Tests/Run-BeamScaleMainTests.ps1, Run-FloorSwitchPerformanceTests.ps1: Main/cache/chuyển tầng; Tests/Run-SplitWorkersTests.ps1 và Tests/Run-SplitWorkersBenchmark.ps1 trong core: tính đúng và tốc độ chia worker.
- Tests/SPLIT_WORKERS_BENCHMARK.md trong core: điều kiện benchmark worker và DLL đối chứng.
- Báo cáo lượt đo Main: kcs_rcb_app/Tests/artifacts/operations-2026-11-02/BAO_CAO.md, results.json và heavy/results.json.

Các đường dẫn kcs_rcb_app ở trên tính từ thư mục cha của core. Tệp artifact là chứng cứ của lượt đo, có thể không có trong checkout khác; khi thiếu cần đo lại, không tự coi số lịch sử là đã kiểm chứng trên bản build mới.

### Bổ sung ngày 02/11/2026: mở Designer từ Main

- Bảo toàn snapshot Designer nguyên bản trong cache từng dầm và trong giao thức worker preview. Snapshot chứa kết quả từ cùng pipeline đã kiểm tra, không suy ngược từ bản Main đã bố trí/đổi trục.
- Trước khi dùng phải chuẩn hóa bản nháp như luồng cũ rồi kiểm tra chữ ký dữ liệu/môi trường bằng cache Main. Miss quay về renderer cũ; hit sao chép độc lập đủ cache thép/vùng/biên/số hiệu và nguồn mặt cắt. Không dùng chung drawing có thể bị owner metadata hoặc tương tác sửa tại chỗ.
- Constructor cũ vẫn hoạt động không cần cache. Hoàn thành vẫn nhận qua Run_Project_Progress; không thay Progress, worker hoặc cơ chế xác nhận/Undo/rollback khi tối ưu mở form.
- Số đo mở lại mẫu 4 nhịp có cốt đai: median 421,246 → 225,709 ms, ba cặp trong cùng tiến trình đã nạp DLL. Không diễn giải thành mọi dầm mở dưới 226 ms; bản thiếu cache hoặc cần chuẩn hóa vẫn dựng đầy đủ.

## 12. Snapshot lưu cùng dự án để mở lại nhanh

- Bổ sung 03/11/2026: mở file/khôi phục Main nạp snapshot hợp lệ trước, chỉ phân phối các dầm phải dựng lại cho 2–4 worker độc lập. Đường nạp nhanh không khởi động worker chỉ để đọc một snapshot đã hợp lệ. Chi tiết tại mục 18; đây là tối ưu đã triển khai, khác worker preview chuyển tầng.

- Phân biệt cache runtime (glyph, PathGeometry, viewport) với SavedDrawing bền vững. Chỉ snapshot native đã dựng và kiểm tra đầy đủ mới được lưu cùng model; không tuần tự hóa control WPF hoặc biến cache đo chữ vào model dầm.
- Khi Lưu, dùng snapshot hợp lệ từ Main nếu có, nếu không thì dựng/kiểm tra theo lõi hiện có. Lưu nguyên tử model và snapshot trong một tệp; chỉ cập nhật snapshot sống sau khi ghi thành công.
- Snapshot phải chứa cả native vDesign và khung Main đã ghép/kiểm tra để mở không phải bố trí hoặc kiểm tra va chạm lại. Mở hợp lệ chỉ giải mã, ghép hàng, chuẩn bị dữ liệu hiển thị và vẽ. Không gọi lại bước chuẩn hóa qua render chỉ vì mở file.
- Luôn kiểm tra chữ ký dữ liệu/thiết lập/ghi chú/môi trường chữ-thép và phiên bản DLL, checksum cùng cấu trúc payload. Khác hoặc thiếu thì dựng/kiểm tra lại; không dùng snapshot cũ như một ngoại lệ va chạm.
- Giữ model để chỉnh sửa; snapshot không thay thế dữ liệu gốc. Sửa dầm không được tiếp tục hiện snapshot có khóa lỗi thời. File cũ vẫn mở được qua đường dựng cũ, không tự ghi file khi đọc.
- Giữ serializer native có whitelist và độ chính xác tọa độ; không gửi lặp payload SavedDrawing trong yêu cầu worker. Dùng chung contract metadata thread-safe, không dùng chung serializer có trạng thái giữa các tác vụ.
- Hiện áp dụng cho dầm RCB đầy đủ; RBSInput riêng chưa lưu snapshot. Cập nhật code/tài liệu và kiểm chứng nếu mở rộng phạm vi. File có snapshot sẽ lớn hơn; không tự thêm nén hoặc tham số ngoài yêu cầu.
- Kiểm tra liên quan: kcs_rcb_app/Tests/Run-SavedDrawingTests.ps1 và Run-SaveProgressTests.ps1; core Tests/Run-SplitWorkersTests.ps1. Nạp snapshot hợp lệ phải không phát sinh Render.Concrete và pixel phải khớp cold render trên mẫu tương ứng.

## 13. Sao chép ứng viên và lọc va chạm ghi chú

- `clsRCB_RebarNotes.Copy_Note_Primitives` tách độc lập điểm, metadata và danh sách/bulges của Text/Circle/Polyline/Leader/Line. Giữ mọi thuộc tính vẽ/CAD; kiểu ngoài phạm vi giữ sao chép đầy đủ cũ. Không quay lại JSON toàn cụm trong vòng thử vị trí nếu chưa có bằng chứng cần thiết, không dùng bản sao nông làm thay đổi nguồn.
- `clsRBS_NoteLayout` chỉ loại cặp cách xa theo bounds hình học WPF thật, nới bảo thủ 0,25 mm. Không đổi hình học kiểm tra chính xác. Bounds rỗng/không hữu hạn hoặc tọa độ tuyệt đối >= 1e6 mm dùng phép giao WPF gốc; giữ hành vi làm tròn đã được đối chiếu ở tọa độ lớn.
- Không thay lọc cặp xa bằng bỏ kiểm tra cuối, chỉ xét cùng nhịp hoặc giữ cache sau dịch hình/sửa chữ. Cache nét/glyph vẫn có phạm vi một lượt kiểm tra không đổi hình học.
- Đã triển khai giảm sao chép và lọc cặp; chưa có chỉ mục không gian hoặc cập nhật tăng dần theo vùng. Thử hai worker cho nhóm trên/dưới trước đó chậm hơn, chưa áp dụng vào sản phẩm.
- Số đo production ba mẫu tổng hợp ngày 02/11: phần ghi chú giảm 71–74%, toàn lượt dựng giảm 9–29%; không suy thành mức giảm toàn thao tác UI. Test, dữ liệu trước/sau và lỗi DIM Type1 có sẵn ghi tại `Tests/NOTE_COLLISION_PERFORMANCE.md`.

## 14. Footprint và trạng thái kiểm tra trong bộ giải DIM

- Bổ sung sau tối ưu Space ngày 03/11/2026: với Line/Text/Circle/Polyline chuẩn, khóa footprint theo các đầu vào hình học/nét/chữ thật của renderer, không theo ID/XData/trạng thái chọn. Line/Text/Circle dùng khóa giá trị để tránh JSON lặp; kiểu con/tổng hợp vẫn khóa đầy đủ. Giữ kiểm tra môi trường, Geometry Freeze và giới hạn dung lượng. Mô tả “toàn bộ dữ liệu primitive” bên dưới là phiên bản trước bổ sung này; xem `Tests/SPACE_INCREMENTAL_PERFORMANCE.md`.

- Bổ sung tối ưu tắt ghi chú ngày 03/11/2026: Geometry footprint đã Freeze có thể dùng lại giữa các render của cùng Designer nếu khóa toàn bộ dữ liệu primitive và môi trường còn khớp. Renderer/viewport/pen vẫn mới mỗi lượt; không dùng lại cache lỗi/kết quả bố cục giữa các lượt. Thay tỷ lệ, cấu hình, cờ ghi chú, culture/NumberFormat hoặc đầu vào renderer phải làm mất hit. Ngưỡng 8192 mục được kiểm tra trước mỗi lượt. Các mô tả cache chỉ trong một thao tác ở báo cáo cũ là trạng thái trước bổ sung này; xem `Tests/HIDDEN_NOTES_PERFORMANCE.md`.

- Bổ sung 03/11/2026: khi nhãn/vạch mặt cắt được đặt lại sau DIM, phần cố định của vòng giải đã đổi. Bắt buộc xóa cache lỗi trước khi thử tiếp; không được dùng lại lỗi chỉ khóa theo cụm DIM trong tình huống này. Footprint/bounds mới phải phản ánh điểm mới. Ca Space đã được sửa hành vi tại `Tests/SECTION_LABEL_DIM_REPAIR.md`; số đo/lỗi trong báo cáo ngày 02/11 là lịch sử trước lần sửa này.

- Dùng lại footprint WPF bất biến theo runtime type và đầy đủ dữ liệu primitive trong renderer cục bộ của một thao tác bố trí. Chia sẻ giữa đặt trục, đo bounds và kiểm tra; không giữ renderer/cache này qua lần đổi tỷ lệ/môi trường. Nguồn đổi phải tạo khóa mới, không nội suy/dịch hình học glyph đã đo.
- Trong một lượt giải DIM, cache bounds cụm và lỗi của trạng thái đã kiểm tra. Nội dung cố định, thứ tự và membership không được thay đổi trong vòng giải; nếu tái cấu trúc làm thay đổi chúng thì phải mở rộng khóa hoặc bỏ cache trạng thái tương ứng. Mọi trạng thái mới vẫn kiểm tra đủ các cặp, giữ giới hạn/hướng thử và thông tin lỗi.
- Không dùng lỗi cache để nhận bản vẽ chưa hợp lệ hoặc bỏ rollback. Lần thất bại vẫn trả cùng lỗi và phục hồi dữ liệu/bản vẽ đã chấp nhận; không tự lưu dự án khi Space.
- Đo ngày 02/11 sau clip: mẫu 8 Space đơn trung bình 470,1 → 390,1 ms, trung vị 348,2 → 341,7 ms. Mẫu quét nhóm 5 lần thành công trung bình 505,8 → 440,5 ms; lần thất bại/phục hồi 5603,4 → 1576,0 ms. Đây là mẫu tái hiện, không phải số đo trực tiếp video hoặc bảo đảm đã hết khựng. Giữ đầy đủ giới hạn và hồi quy tại `Tests/SPACE_LAG_REVIEW.md`.

## 15. Quét chọn và hover trong Designer

- Hover tô đỏ thép dọc hoặc một nét đai trúng con trỏ. Designer dùng cùng dung sai bắt nét của DrawingVisual để phân biệt đai và bê tông chung nhịp. Rời nét trả màu đang có trước hover, gồm cả đỏ của lựa chọn đã xác nhận. Cây vector chỉ cập nhật các nét liên quan.
- Bổ sung 03/11/2026: mainDrawingVisual của Designer dùng cây vector giữ lại; thay đổi membership vùng quét chỉ đổi nhóm nét/nền liên quan. Không quay về đo nền ghi chú và Draw toàn bộ dầm mỗi MouseMove. Không thay bằng ảnh, không đổi hàm kiểm tra cửa sổ hoặc kết quả chọn của thư viện.
- Giữ thứ tự primitive, nền ghi chú ở sau nội dung và vector glyph/nét từ renderer hiện có. Chỉ đổi màu/độ dày hiển thị tạm thời, phục hồi nguồn trong Finally. Clear/Escape phải xóa nhóm đang hiện; nhả chuột vẫn nhận đủ ID đoạn và tạo nháp để Space xử lý như cũ.
- Draw thường hoặc thay viewport/lựa chọn thật làm mất cây hover cũ. Không chỉ dựa vào danh sách hover bằng nhau để kết luận cache còn hợp lệ sau Draw. Zoom/pan và thay bản vẽ phải nhận đúng hình học, màu và độ dày mới; không chia sẻ cây WPF sang worker hoặc lưu vào dự án.
- Khi kéo ghi chú thép I/M/K/K3, tra cụm theo nguồn render một lần. Ẩn nhánh vector gốc của các hàng thuộc cụm và cập nhật một visual tạm bằng renderer vector hiện có. Hình dầm, DIM và danh sách primitive của viewport được giữ lại trong các lần cập nhật theo chuột. Nếu viewport phải vẽ lại, dựng lại lớp tạm từ ứng viên hợp lệ cuối.
- Khi thả, dựng lại ứng viên của riêng cụm và kiểm tra chân chỉ trên đúng mảnh. Lọc vật cản theo footprint WPF trong khung bao đủ chữ, vòng và đường dẫn, nới đều hai lần chiều cao chữ theo tỷ lệ hiệu lực. DIM, ký hiệu hoặc ghi chú từ nhịp khác đi vào vùng vẫn được kiểm tra bằng hình học thật.
- Nếu vướng, hiện lại đúng nhánh gốc và giữ lịch sử. Nếu hợp lệ, thay primitive cụm trong bản vẽ đã nhận, giữ hình dầm/DIM và ghi một bước Undo. Khi dựng lại, lõi chung áp các vị trí kéo mới sau bố trí chung và kiểm tra lại tại chỗ. Dữ liệu vị trí thủ công cũ vẫn theo luồng cũ.
- Space khi đã chọn ghi chú dùng cùng bước kiểm tra cục bộ. Ứng viên đảo chiều tại nguyên cột X. Nếu vướng thì giữ chiều hiện tại và lịch sử. Nếu hợp lệ thì nhận cụm mới và ghi một bước Undo.
- Ba cặp 90 vùng quét trên mẫu 5 nhịp: trung vị thời gian trung bình xử lý vùng chọn 4,413 → 1,949 ms, giảm khoảng 56%; đây chưa phải số đo toàn frame/compositor. Cache glyph, Space, pan native và Progress vẫn giữ. Test, ảnh thật, lỗi hồi quy đã có và giới hạn tại `Tests/DESIGNER_SCAN_PERFORMANCE.md`.

## 16. Cache thép trên/dưới và sao chép primitive khi Space

- Cache đầu ra từng phía trước số hiệu/DIM/ghi chú, khóa đủ hình học/cấu hình và thép cùng phía. Không tách độc lập từng thanh nếu còn phụ thuộc neo I/K hoặc căn neo qua gối/profile. Thay đầu vào phải dựng lại phía liên quan; các bước bố trí/kiểm tra chung vẫn thực hiện đầy đủ.
- Chỉ commit cache sau cả lượt hợp lệ. Khi phục hồi, cấp ID drawing qua cơ chế Add hiện có, giữ ID thanh/mảnh và nối đúng `entity.points` với `piece.RenderPoints` để số hiệu tiếp tục cập nhật. Tách bản sao cache với drawing/model đang dùng; lỗi/Undo/Redo không nhận dữ liệu dựng dở.
- Lõi sao chép tường minh Line/Text/Circle/Polyline/Leader dùng chung tại DrawingXData; ghi chú gọi lại cùng lõi. Kiểu tổng hợp/kiểu con giữ JSON như cũ. Không quay lại sao chép JSON hàng loạt các primitive chuẩn khi chưa có lý do/tính tương đương đã kiểm chứng.
- Mẫu bốn nhịp, tám Space, ba cặp bật ghi chú: 368,33 → 252,22 ms theo trung vị của thời gian trung bình (khoảng 32%). 40 trạng thái native/model/lỗi khớp; vẫn còn thời gian bố trí DIM, chưa coi hết khựng hoặc đã cập nhật một mảnh cho toàn pipeline. Giữ phạm vi, ảnh renderer thật và các giới hạn kiểm tra tại `Tests/SPACE_INCREMENTAL_PERFORMANCE.md`.

## 17. Bounds và phép giao của hình học DIM bất biến

- Chỉ giữ Rect native và kết quả `FillContainsWithDetail <> Empty` theo đúng thứ tự hai Geometry đã Freeze. Geometry mutable đo/kiểm tra lại; thay hình học phải nhận footprint mới. Không dùng bounds ước lượng hoặc đối xứng suy diễn thay native.
- Mỗi lượt vẫn dựng danh sách đối tượng hiện tại, duyệt đủ cặp có thể va chạm và xét lại parent/metadata/quy tắc tiếp xúc. Kết quả giao hình thuần túy không phải cache lỗi/kết luận bố cục; tuyệt đối không dùng memo này để bỏ kiểm tra sau thêm đối tượng/dịch nhãn/đổi text hoặc để nhận kết quả dựng dở.
- Cache bounds/phép giao thuộc Designer và cùng môi trường footprint. Đổi môi trường hoặc chạm ngưỡng footprint/bounds 8192 thì bỏ cả phần phụ thuộc; cặp có ngưỡng 8192 riêng, kiểm tra giữa lượt. Trục dùng cùng lõi/cache và probe nét liên tục như cũ. Giữ xóa cache lỗi trong bộ giải khi nhãn mặt cắt vừa dịch.
- Năm cặp bật ghi chú, bốn nhịp: riêng DIM 102,72 → 52,70 ms theo trung vị các thời gian trung bình, toàn Space 290,10 → 228,31 ms; một cặp toàn Space vẫn chậm hơn. 56 trạng thái native/model/lỗi khớp. Không coi mọi bộ hồi quy hoặc mọi tỷ lệ đều đã đạt; số liệu/ảnh/giới hạn tại `Tests/DIM_GEOMETRY_CACHE_PERFORMANCE.md`.

### Giữ Progress khi đổi cách thể hiện thép dọc — 03/11/2026

- Khi chọn tách thép hoặc chuyển lại trong Designer, giữ Progress dùng chung từ trước clone/CommitBeamModel đến hết refresh, fit và draw. Khóa form, đóng popup, chặn thao tác lồng; hiển thị bước xử lý thật và indeterminate, không tính phần trăm giả.
- Phải cho Dispatcher vẽ Progress trước công việc nặng. Không tự đưa thao tác WPF/commit lên Task.Run. Luôn đóng trong Finally và trả trạng thái tương tác; lỗi nghiệp vụ giữ rollback/Undo và hiển thị lỗi hiện có. Không bỏ Progress khi tối ưu hoặc tái cấu trúc luồng này.
- Từ 06/11/2026, bộ tách kiểm tra từng hàng và toàn cảnh sau khi xếp thép, đặt DIM và kéo trục. Renderer dùng lại kết quả kiểm tra của chính bản vẽ đó. Nếu bước kế tiếp thực sự thêm hình học lớp lót móng thì kiểm tra lại toàn cảnh trước nhận cache. Các bước sau có thay đổi hình học hoặc chữ vẫn phải kiểm tra theo pipeline chung.
- Kiểm chứng WPF: 23 kiểm tra tại Tests/DetachedProgress.Tests.cs, gồm thành công, lỗi nghiệp vụ và ngoại lệ. Không thay renderer, cache hoặc thư viện dùng chung.

## 18. Mở file và khôi phục phiên bằng worker — 03/11/2026

- `clsRCB_ProjectOpen.Try_Prepare` là bước chuẩn bị native/cache của nhánh `Try_Load_With_Preview`, dùng cho cả Mở file và khôi phục phiên gần nhất trên Main. Không thêm nút hoặc tham số giao diện.
- Kiểm tra/nạp snapshot còn khớp tại caller trước. Với các dầm còn thiếu, dùng chung pool `clsRCB_SplitWorkers` và hai helper x64/x86; tự chọn 2–4 tiến trình STA theo CPU, không vượt số công việc. Một dầm cần dựng hoặc thiếu helper giữ đường tuần tự qua cùng lõi.
- Snapshot đã xác minh lỗi không được gửi cả payload cũ qua pipe để kiểm tra lại lần nữa. Các công việc chia vẫn không gửi SavedDrawing kèm wrapper dầm. Model nguồn/tệp mở không bị sửa trong bước chuẩn bị; Main chỉ nhận mô hình chuẩn hóa và cache sau khi toàn bộ lô hợp lệ.
- Worker nhận bản chụp thiết lập, ghi chú, cấu hình chung, culture, ngôn ngữ và định dạng số. Giữ cả trạng thái IsReadOnly của NumberFormat vì nó thuộc chữ ký snapshot hiện tại; không làm snapshot mất hiệu lực chỉ do sao chép định dạng qua JSON.
- Dùng nguyên lõi Normalize_Input/Normalize_Standard_Stations/Try_Render_Beam và Try_Prepare_Beam; RBS dùng Try_Render_Record với ghi chú đã chụp. Không cài thêm cách dựng DIM/ghi chú hoặc bỏ kiểm tra va chạm riêng cho mở file.
- Ghép về đúng thứ tự tầng/dầm, kể cả ID dầm trùng giữa các tầng; tái gắn khóa cache theo tầng thật. Chuẩn bị khung tầng, khung xem riêng, palette, bounds và vùng chọn như trước. Không truyền đối tượng WPF của viewport giữa các Task; task điều phối trao đổi chuỗi, native được đọc tại caller.
- Giữ Progress/callback trên luồng caller, bắt tay đúng DLL/RequestId/BeamId, giới hạn chờ, thử lại lỗi pipe và đóng đúng worker sở hữu. Lỗi bất kỳ dầm, worker hoặc callback không trả dự án/cache một phần. Không tự khởi động ứng dụng để thử tương tác trên màn hình.
- Đọc/parse JSON, kiểm tra cấu trúc, nạp snapshot hợp lệ và ghép/vẽ WPF cuối vẫn đồng bộ tại caller. Không mô tả toàn thao tác là async hoặc hứa UI không khựng. Lô ít dầm cần dựng có thể tốn thêm thời gian khởi động worker; bộ có snapshot hợp lệ giữ đường nạp nhanh.
- Kiểm chứng và số đo theo đúng backend/bộ mẫu: [PROJECT_OPEN_WORKERS](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/PROJECT_OPEN_WORKERS.md>). Không suy số đo bộ mẫu thành cam kết cho mọi file 100 dầm hoặc chứng nhận KSD/DWG native.

### Chuẩn bị khung xem riêng khi mở dự án — 06/11/2026

- `Try_Prepare_Previews` giữ đường xác minh và nạp snapshot hợp lệ trước. Với ít nhất hai dầm cần dựng lại và có helper phù hợp, worker nhận thông tin tầng và trả cả bản dựng cục bộ lẫn khung xem riêng đã khai triển primitive, đo bounds và xác định vùng chọn. Dùng cùng pipeline ghép và kiểm tra hiện có.
- Main chờ `Load_With_Preview_Async`. STA điều phối đọc tệp và native qua pipe, nhận cache theo thứ tự nguồn, ghép khung tầng và chuẩn bị palette. Snapshot hợp lệ và trường hợp fallback chuẩn bị khung riêng ngay tại STA này. Tiến trình worker chỉ gửi dữ liệu native, Dispatcher vẫn chịu trách nhiệm cập nhật Progress và hiển thị viewport cuối.
- Chỉ đưa dự án/cache lên Main sau khi chuẩn bị thành công. Khi thiếu helper, dùng đường tuần tự trên STA nền. [Kết quả đối chiếu và phép đo](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/PROJECT_OPEN_WORKERS.md#chuẩn-bị-khung-xem-riêng-và-chờ-bất-đồng-bộ--06112026>).

### DIM giao biên của bản chia — chốt 03/11/2026

- Được kẹp đầu DIM của bản sao đoạn chia tới biên hình có nét ngắt, nhưng giữ nhãn/giá trị gốc bằng renderer chung. Đây là ngoại lệ trình bày do người dùng duyệt, không phải thay số đo/dữ liệu trên dầm gốc hoặc bố trí DIM riêng theo backend.
- Dầm gốc/Main/vDesign vẫn giữ tọa độ, DIM/style/hàng như nguồn; không sửa nguồn hoặc làm mất hiệu lực kiểm tra va chạm để chấp nhận đoạn.
- Giữ quy tắc mới khi sửa cache/worker/xuất: cùng native DIM đã kẹp và cùng chữ gốc. Test/giá trị lịch sử yêu cầu số đo ngắn đi hoặc bắt tọa độ đoạn phải trùng hai điểm nguồn không còn áp dụng khi DIM thực sự giao biên.
- Hồi quy tập trung: Tests/Run-ClippedDimValueTests.ps1; ca D1 DIM500 với nét ngắt phải. Các backend chưa kiểm chứng trực tiếp phải được ghi rõ.
