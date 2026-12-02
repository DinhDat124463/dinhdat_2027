# Chức năng kcs_rcb_core

> Chuẩn hóa theo CodeX: 03/11/2026. Sản phẩm: kcs_rcb_app; module: kcs_rcb_core.  
> Loại tài liệu: Nhật ký kỹ thuật và lịch sử triển khai; không phải KB hiện trạng đã phát hành.  
> KB cho người dùng/chatbot: [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md). Phân loại và mức chứng cứ: [Bản đồ tài liệu](TAI_LIEU_RCB.md).  
> Đợt chuẩn hóa CodeX ban đầu chỉ sửa Markdown, không kiểm thử lại toàn bộ nội dung. Các cập nhật sau ghi riêng phạm vi và bằng chứng theo mốc; giữ kết quả gốc, không coi đề xuất hoặc số đo cũ là bảo đảm hiện hành.

## Thanh tiêu đề Windows cho Designer

- Designer dùng thanh tiêu đề Windows với các nút thu nhỏ, phóng to, khôi phục và đóng.
- Build Debug kcs_rcb_app đạt. Kiểm tra WPF từ nút Thêm dầm đầy đủ xác nhận Designer mở được và thao tác đóng bằng nút Windows hủy dầm chưa xác nhận.

## Chia lại theo tỷ lệ mặt đứng chung — 16/11/2026

- Khi dựng lại bản chia đã nhận, giữ mẫu số mặc định của dự án cho dầm kế thừa. Dùng tỷ lệ riêng của mỗi dầm để tính lại mặt đứng và điểm cắt từ thiết lập chia đã nhận. [Quy tắc đổi tỷ lệ](THUAT_TOAN_SAP_XEP_DAM.md#đổi-tỷ-lệ-mặt-đứng-của-dầm-đã-chia--11112026).

## Xếp mặt cắt bên cạnh mặt đứng nguyên dầm — 16/11/2026

- Dùng kích thước thực, lề và số dòng để xếp. Đánh số trên bản bố trí dùng cho Main và dữ liệu xuất native. [Quy tắc bố trí](THUAT_TOAN_SAP_XEP_DAM.md#xếp-mặt-cắt-cùng-dòng-với-mặt-đứng-nguyên-dầm).

## Tạm ngưng hiển thị 3D

- Tạm comment nút, khung xem và luồng dựng hình 3D trong Designer. Các mục build riêng cho hiển thị 3D và tham chiếu Helix được tạm ngưng. Tuyến thép và cốt đai dùng cho thống kê tiếp tục đi qua dịch vụ hiện có.
- Build Debug của kcs_rcb_app, core và ODA đạt. Bộ thống kê thép đạt 144 kiểm tra và thống kê RBS đạt 116 kiểm tra. Bộ kiểm tra Designer dừng khi nạp XAML vì theme chung thiếu khóa KCS_MaximizeButton.

## Đồng bộ nhãn L trong Designer với bảng CTK — 13/11/2026

- Designer và bảng CTK RCB dùng chung phép tính L theo hình gia công và cấu hình nối chồng. Đối chiếu D1 trong `123.json`: số hiệu 1 là 16.165 mm, số hiệu 2 là 5.420 mm. [Quy tắc CTK](CTK/README.md).

## Căn khung theo dầm gốc trong bản xem riêng — 13/11/2026

- Khoảng hở giữa các khung trong bản xem riêng lấy bằng nửa bề rộng thực của khung kế tiếp.

- Dịch bản sao vị trí của khung, mặt đứng và mặt cắt theo biên bản gốc của dầm đang xem. Giữ khóa khung, điểm cắt, hệ số và tọa độ của bản chia toàn tầng.

## Thử khung lớn hơn khi chia tại trục — 13/11/2026

- Lõi thử ×1,10 rồi tối đa ×1,15 cho dầm thất bại ở ×1, kiểm tra mặt đứng, mặt cắt và bố trí. Trả hệ số cùng phương án thử để Main xác nhận trước khi ghi vào dầm. [Quy tắc và ca D4](THUAT_TOAN_SAP_XEP_DAM.md#gợi-ý-khung-lớn-hơn-khi-chia-tại-trục).

## Ghi chú thép trên và DIM tại chuyển tiếp Type2–Type3 — 13/11/2026

- Nhịp Type2 chỉ giữ cụm I/M khi hàng I riêng trùng đúng thanh và mảnh trong cụm. Tại đầu nhịp Type3 nối sau Type2, bỏ DIM chiều cao 500 trong vùng gối. [Quy tắc ghi chú I/M](THUAT_TOAN_BO_TRI_GHI_CHU_RCB.md#ghép-im-theo-phần-thân-thép-chung--01112026).
- Build Debug core đạt. So sánh trước/sau trên bản sao D4 ở 1:30, với chiều cao nhịp 4 đặt 500 mm trong bộ nhớ. Hàng I số 17 đứng riêng và DIM chiều cao đầu nhịp 4 biến mất, cụm 17–29 và DIM bậc 100 còn đủ. Bản D4 khớp số hiệu 18–31 trong ảnh chưa có trong `AllType.json` hiện tại. [Ảnh WPF bản sao](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/artifacts/D4-ban-sao-thu-quy-tac-1-30.png>).

## Mốc ghi chú theo gối khi có I/M và K riêng — 13/11/2026

- Khi cùng lớp và cùng nhịp có thân chung I/M và có K, mốc thử đầu tiên đo từ đầu thân gần gối vào nhịp. Cụm I/M lấy 2/3 thân chung, ghi chú K riêng lấy 1/3 thân K. Dùng cùng bộ xác định gối và dò va chạm của ghi chú dọc. Kiểm tra mốc ở gối trái/phải và cả hai lớp trong `IMNotes.Tests.cs`. [Quy tắc ghi chú](THUAT_TOAN_BO_TRI_GHI_CHU_RCB.md#mốc-ghi-chú-kk3-theo-phía-gối).

## Tách hàng DIM I trên và K/K3 dưới của Type3 — 12/11/2026

- Giữ DIM đầu I trên riêng. Hai DIM K/K3 dưới cùng cao độ, cách tim thép ngang cao nhất của lớp dưới 2 mm giấy ở vị trí thử đầu tiên. D2 trong `123.json` ở 1:25 kiểm chứng khe đứng 50 mm trong model, khe ngang 150 mm giữa DIM 5800 và 980, và DIM 670 đứng riêng. Bổ sung kiểm tra vào fixture D2 của bộ Type3 một nhịp. [Quy tắc DIM Type3](THONG_NHAT_DIM_CAO_DO_DAM.md#dim-gia-cường-type3-theo-mẫu-d2--07112026).
- Chốt tiếp theo bỏ toàn bộ DIM đầu I trên thân thấp (670 trên D2) để tránh nét thép chống phình. Giữ các mốc và khoảng cách hàng K/K3 dưới. Ca hồi quy D2 kiểm tra DIM 670 đã được bỏ và hai DIM dưới giữ đúng các thông số trên.

## Cụm I/M trên bên phải bậc giật Type3 — 12/11/2026

- Ghép hai mảnh I/M lớp trên có thân ngang chung ở cao độ thấp chạy qua bậc. Cụm đặt bên phải bậc, dùng cột dẫn chung và hai kệ quay phải. Với cụm trong thân dầm, lấy khe đứng 100 mm từ tim thép tại chân chỉ đến đáy cụm. Lưu riêng mẫu D2 từ `123.json` ở 1:25 và thêm ca vào bộ kiểm tra Type3 một nhịp. [Mẫu hồi quy](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/Fixtures/D2-123-Type3-IM-6-8.json>).

## Hạ một ghi chú K hoặc K3 dưới bên phải — 13/11/2026

- Áp dụng độ hạ nửa hàng cho cả mặt cắt chỉ có một nhóm K hoặc K3 dưới bên phải. Trên mẫu WPF 220 × 650 mm ở 1:25, cả hai ca riêng lẻ hạ 50 mm và đường DIM ngang cách mép dưới vòng 100 mm trong tọa độ vẽ. Bộ kiểm tra RBS đạt 3.995 kiểm tra.

## Hạ cặp ghi chú K/K3 dưới bên phải — 12/11/2026

- Khi có cả K và K3 dưới trong chế độ ghi chú bên phải, hạ cặp nửa khoảng cách tim hai vòng sau khi căn cột và xử lý DIM đứng. Bộ dựng nối lại các nét chỉ, sau đó xếp DIM ngang theo phần chiếm chỗ mới. [Quy tắc bố trí](THUAT_TOAN_BO_TRI_GHI_CHU_RBS.md#2-phân-vùng).
- Build Debug core và 3.995 kiểm tra RBS đạt. Mặt cắt 300 × 700 ở 1:25 xác nhận cả hai vòng hạ 50 mm, DIM ngang hạ khoảng 43,31 mm và DIM đứng giữ tọa độ. [Ảnh WPF](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/artifacts/revit-palette/rbs-lower-right-final.png>).

## Đường kính chấm thép RBS — 12/11/2026

- Chấm thép của RBS có đường kính 20 mm tại 1:25 và đổi theo mẫu số tỷ lệ chia 25. Khi xuất dầm RBS trong dự án, hệ số chèn dùng đường kính gốc 20 mm của block `KCS_SNODE`. Build Debug core và 3.995 kiểm tra RBS đạt, gồm đo đường kính hình dựng và hệ số chèn ở 1:20, 1:25 và 1:50.

## Bước tim lớp thép theo RCB_NET — 12/11/2026

- Dầm full và RBS dùng bước tim bằng 0,8 lần chiều cao chữ ghi chú trong tọa độ vẽ. I/M cùng hàng, K lùi một bước và K3 lùi hai bước. Trường `RebarLayerSpacing` phục vụ tương thích với dữ liệu RBS đã lưu. [Quy tắc bước tim](THUAT_TOAN_BO_TRI_GHI_CHU_RBS.md#bước-tim-các-lớp-thép-dọc).

## Giữ chiều dài cắt thực khi thiếu chỗ bù lên bội 50 — 12/11/2026

- Bộ thử phối hợp vẫn ưu tiên bù hợp lệ. Khi hết phương án, khôi phục neo đã căn hàng. Bộ dựng mảnh lấy chiều dài thực nếu ứng viên bù cục bộ cũng không đạt, sau đó kiểm tra hình học và bố trí như thường.
- D2 trong `kcs_rcb_app/DuLieuKiemTra/123.json`, tỷ lệ 1:25, thêm 2Ø16 theo 20 khoảng quét K/K3 dưới độc lập. Sáu ca từng lỗi bù neo dựng được. Tổng 17 ca đạt. Ba ca K3 dưới bắt đầu tại X = 1150 mm còn lỗi đặt ghi chú Type3 do thiếu đoạn thân ngang. [Kết quả 20 ca](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/artifacts/D2-123-K-K3-duoi-sau-sua.csv>).
- Core build Debug đạt. Bộ hồi quy neo đạt 758 kiểm tra, gồm trường hợp vẫn làm tròn được sau khi đổi làn và trường hợp giữ chiều dài thực khi phần bù vượt lớp bảo vệ.

## Màu chấm thép trong preview mặt cắt — 11/11/2026

- Màu tô và viền chấm thép lấy từ màu lớp thép dọc. Áp dụng cho cả các chấm thép chống phình dùng chung bộ dựng mặt cắt. Giữ lớp `STEEL_SNODE` để nhận diện khi xuất. [Bộ dựng mặt cắt](Sections/molFunc_RBS.vb).
- Build Debug core, kcs_rcb_app và ODA đạt. Bộ kiểm tra bố trí ghi chú RBS đạt 3.967 kiểm tra. Đã xem ảnh WPF mẫu 300×1300 và 300×600 tại `Tests/artifacts/rbs-note-layout/unequal-300-1300-600.png`. Chưa kiểm chứng màu block DWG trong KSD.

## Đầu neo và nét xiên M theo RCB_NET — 11/11/2026

- Áp dụng ở hai đầu M trên và M dưới. Đầu kiểu 2 lấy neo I cùng lớp và cùng phía gối khi có. Đầu thẳng riêng dùng nét xiên theo tỷ lệ RCB_NET. Móc đứng thực đi vào DIM và chiều dài gia công. [Quy tắc và bộ kiểm tra](THUAT_TOAN_NEO_THEP_TAI_GOI.md#đầu-thanh-gia-cường-m-theo-rcb_net--11112026).

## Nhập số lượng thép trong chế độ Tùy chỉnh của RBS — 11/11/2026

- Các ComboBox số lượng I, M, K và K3 cho phép gõ số nguyên hoặc chọn gợi ý theo bề rộng B. Đổi B cập nhật gợi ý và giữ số đã nhập. Từ 20/11/2026, số nhập tay không bị giới hạn theo sức chứa B hoặc số vị trí hàng ngoài cùng; vẫn kiểm tra số nguyên dương. Phiên nhập RBS và mặt cắt dự án khôi phục được số lượng hợp lệ ngoài danh sách. [Editor RBS](Views/RBS/vMain_RBS.xaml.vb).
- Build Debug core, Main và ODA thành công. Bộ kiểm tra RBS đạt 62 kiểm tra, gồm nhập từ ô gõ WPF, chọn gợi ý, đổi bề rộng, kiểm tra dữ liệu và mở lại phiên nhập hoặc mặt cắt dự án. [Bộ kiểm tra](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/RbsNoteEdit.Tests.cs>).

## Dải tiêu đề tab trong Thiết kế dầm — 11/11/2026

- Tab đang mở có nền xanh và gạch chân xanh đậm 2 DIP. Các tab còn lại dùng chữ xám đậm trên nền trắng. Mẫu hiển thị áp dụng riêng cho tiêu đề và giữ nguyên bố cục, cuộn và luồng chọn tab của Designer. [Giao diện Designer](Views/RCB/vRCB_BeamDesigner.xaml).

## Chỉnh Dx của từng nhịp trong Designer — 11/11/2026

- Ô **Dx (mm)** nằm ngay trên **Cao độ tương đối, Dy (mm)**. Nhịp mới dùng Dx = B/2. Khi nhập B mới, Designer điền lại Dx = B/2 và cho phép nhập Dx thủ công sau đó. Nhấn Enter tại ô Dx để xác nhận cho nhịp đang chọn.
- Nhịp đã lưu nạp Dx riêng, kể cả Dx = 0. Khi áp dụng B cho nhiều nhịp, các nhịp có B thay đổi được đặt lại Dx về giữa tiết diện. Mặt cắt đọc Dx của nhịp chứa vị trí cắt. [Editor nhịp](Controls/ucRCB_GeometryEditor.xaml.vb) · [Dữ liệu mặt cắt](Services/clsRCB_SectionLayout.vb).
- Build Debug core và kcs_rcb_app đạt. Bộ Designer chạy ngầm đạt 615 kiểm tra, gồm xác nhận Dx riêng khi bật áp dụng tất cả, Undo, mở lại dữ liệu và dựng mặt cắt với Dx khác nhau giữa hai nhịp. [Ca kiểm tra](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DesignerSelection.Tests.cs>).

## Nhập tên trục định vị cho mặt cắt trong Designer — 11/11/2026

- Ô **Tên trục định vị** đặt sau **Chiều dài nhịp**, trước **View 3D**. Giá trị lưu theo model dầm và dùng chung cho mọi mặt cắt ngang. Ô để trống biểu thị trục chưa đặt tên. Bộ dựng áp dụng thiết lập hiển thị trục mặt cắt từ Thiết lập chung. [Giao diện Designer](Views/RCB/vRCB_BeamDesigner.xaml) · [Ca kiểm tra](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DrawingScale.Tests.cs>).

## Gỡ ô DIM chiều cao khỏi Cài đặt Designer — 11/11/2026

- Popup **Cài đặt** đã bỏ ô **Hiển thị dim chiều cao dầm**. Renderer đọc giá trị DIM chiều cao từ cấu hình đã lưu. Build Debug core, Main và ODA đạt. Bộ kiểm tra tỷ lệ và giao diện WPF đạt 111 kiểm tra. [Ảnh popup](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/drawing-scale/designer-scale-popup.png>).

## Bật tắt trục định vị của mặt cắt ngang — 11/11/2026

- Checkbox ở tiêu đề nhóm bật/tắt đường trục, vòng tên và DIM đo tới trục. Khi tắt, ô **Chỉ vẽ trục có tên** tự bỏ chọn và bị khóa. DIM bề rộng dùng nhánh không trục hiện có. Mặc định khoảng cách tên mặt cắt là St = 2 mm và Sb = −2 mm.
- Build Debug core, Main và ODA đạt. Bộ tỷ lệ và WPF đạt 110 kiểm tra, gồm ba trạng thái vẽ trục, DIM, lưu/đọc thiết lập và mặt đứng. Bộ hồi quy bố trí RBS đạt 3.208 kiểm tra. [Ảnh tắt trục](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/drawing-scale/general-section-axes-off.png>).

## Quay ghi chú thép dọc vào nhịp tại cột — 12/11/2026

- Renderer thử hướng quay vào nhịp trước nếu chữ hoặc vòng số ở hướng mặc định chìa vào cột kề nhịp. Hai hướng dùng chung chân chỉ và lượt kiểm tra va chạm hiện có. Dựng lại D4 trong `kcs_rcb_app/DuLieuKiemTra/AllType.json` ở 1:30. Hai nhãn thép dưới `2Ø16` số 1 và 2 nằm gọn trong nhịp, cách đáy dầm 100 mm, giữ nguyên tọa độ chân chỉ và đạt kiểm tra va chạm trên bản dựng cuối.

## Text Style khi xuất dầm Full — 11/11/2026

- Renderer tầng và cache Main dùng cùng quy tắc gán `text_style_cad` khi ghép hình dầm Full. `TEXT_TCK` và `TEXT_TMCS` nhận `KCS_BIGTEXT`, các đối tượng chữ còn lại trong hình dầm nhận `KCS_SMTEXT`. Dùng thuộc tính của đối tượng `Add_Text` trả về và giữ riêng Dim Style của số đo.
- Core, ODA và kcs_rcb_app build Debug đạt. Bộ kiểm tra Main/native/ODA với CAD host mô phỏng đạt 151 kiểm tra, gồm metadata của cả ba nhóm chữ trong payload D1 ở 1:25 và 1:50. Chưa kiểm tra font và bố trí chữ trong DWG đích.

## Chia lại khi thu khung chứa dầm full — 11/11/2026

- Khi nguyên dầm và mặt cắt vượt vùng sử dụng mới, thao tác đổi hệ số chuyển sang bộ chia hiện có. Các đoạn dùng tỷ lệ mặt đứng đã nhận. Các nhóm mặt cắt kế thừa tỷ lệ đang dùng trong khung full, kể cả tỷ lệ chỉnh riêng theo khung. Kết quả lỗi giữ bố trí và dữ liệu trước thao tác. [Quy tắc đổi hệ số khung](THUAT_TOAN_SAP_XEP_DAM.md#đổi-scale-khung-và-tự-chia-lại-phần-sau--03112026).

## Mặt đứng dầm phụ theo RCB Net — 11/11/2026

- Dầm phụ hiện chi tiết đo H xuống từ mép trên dầm chính tại tim giao. Renderer ngắt nét sàn trái tại vùng giao, chọn lớp nét cạnh đứng và đáy dầm phụ theo cao độ sàn và đáy dầm chính. Biên đáy dầm chính ngắt tại dầm phụ nhô xuống. [Quy tắc mặt đứng](THUAT_TOAN_SAP_XEP_DAM.md#mặt-đứng-dầm-phụ-hiển-thị-chi-tiết).

## Nét khuất đáy sàn tại cột — 10/11/2026

- Dựng đoạn gập từ cao độ đáy sàn xuống đáy thực của từng nhịp tại mép cột. Cả đoạn ngang và đứng dùng lớp `HIDDEN`, với khoảng hở xuyên lòng gối. Ẩn viền đa giác nhận diện để bỏ nét đứng liền chồng lên nét khuất. [Quy tắc dựng mặt đứng](THUAT_TOAN_SAP_XEP_DAM.md#nét-khuất-đáy-sàn-tại-cột).

## Ghép các đoạn Tự do của cùng dầm vào khung còn chỗ — 10/11/2026

- Thử đoạn kế tiếp trong khung đích bằng vùng chiếm chỗ thực và giới hạn dòng. Gộp mặt cắt trùng ở một hàng cuối. Chỉ tạo khung sau khi có nội dung cần chuyển sang. [Quy tắc xếp khung](THUAT_TOAN_SAP_XEP_DAM.md#xếp-các-đoạn-cùng-dầm-vào-khung-còn-chỗ).
- Ca A3 với khung ×1,2 và ×1,0 đạt 47 xác nhận, gồm giới hạn 2/3 dòng, khung thiếu chiều cao, chọn xem một dầm và payload CAD. Bộ tại trục còn dừng ở kỳ vọng điểm cắt 15.000 của mẫu B475,2. Bản build trước thay đổi tái hiện cùng kết quả.

## Dựng một lượt khi sửa cốt đai một nhịp — 10/11/2026

- Designer nhận bản vẽ mặt đứng và mặt cắt từ chính lượt dựng thử của ứng viên. Dữ liệu đai chỉ đổi ở nhịp được sửa. Ca kiểm tra giữ một bước Undo/Redo và xác nhận nhập sai giữ bản vẽ đã nhận. [Ca kiểm tra Designer](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DesignerSelection.Tests.cs>).
- Đo đổi đường kính đai ở nhịp 2 của dầm mẫu 4 nhịp trong WPF chạy ngầm, 2 lượt làm nóng và 10 lượt đo mỗi bản Debug. Số lượt dựng mỗi lần sửa giảm từ 2 xuống 1. Thời gian trung vị đến khi giao diện xử lý xong giảm từ 164,01 xuống 79,20 ms. Khoảng đo tương ứng là 147,96–233,24 ms và 71,45–97,17 ms. JSON của model, mặt đứng và mặt cắt cùng ảnh mặt đứng ngay sau khi sửa khớp giữa hai bản.

## Sửa chiều dài trong tab Chỉnh sửa nhịp — 10/11/2026

- Ô **L (mm)** dùng bộ tính số chung khi nhấn Enter. Giá trị chỉ áp dụng cho nhịp đang chọn qua hàm xác nhận của DIM nhịp. Designer cập nhật sơ đồ nhịp và ghi một bước Undo khi nhận thay đổi. [Ca kiểm tra Designer](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DesignerSelection.Tests.cs>).

## Xem hình mẫu tách thép dọc trong Thiết lập chung — 10/11/2026

- Nút **i** cạnh ô ngưỡng mở popup có ảnh mặt đứng dầm D1 từ renderer WPF. Ảnh đóng gói trong core, popup đóng qua nút **×**, bấm ra ngoài hoặc Escape. Build Debug core, Main và ODA đạt. Bộ tỷ lệ và Designer đạt 90 kiểm tra, gồm vị trí nút, ảnh từ tài nguyên và sự kiện mở/đóng. [Ảnh popup WPF](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/drawing-scale/general-detached-bars-sample.png>) · [Ca kiểm tra](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DrawingScale.Tests.cs>).

## Chỉ tự tách thép dọc khi mẫu số mặt đứng vượt ngưỡng — 10/11/2026

- So sánh mẫu số mặt đứng bằng điều kiện lớn hơn ngưỡng đã lưu. Áp dụng khi tạo dầm mới hoặc khi dầm vừa vượt ngưỡng. Dầm đã lưu giữ cách thể hiện khi mở lại. Build Debug core đạt, bộ tỷ lệ và Designer đạt 85 kiểm tra, bộ nhập nhanh đạt 1.194 kiểm tra. [Ca kiểm tra tỷ lệ](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DrawingScale.Tests.cs>) · [Ca kiểm tra nhập nhanh](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/SimpleBeamNotes.Tests.cs>).

## Màu hover và chọn thép trong Designer — 10/11/2026

- Thép dọc và cốt đai hiển thị đỏ khi hover hoặc bấm chọn. Với cốt đai, hover chỉ tô nét bắt được, còn bấm chọn tô các nét đang hiện của nhịp đó. Rời nét khôi phục màu trước hover. [Quy tắc hover](QUY_TAC_TOI_UU_TOC_DO_XU_LY.md#15-quét-chọn-và-hover-trong-designer).
- Build Debug core và bản kcs_rcb_app trong thư mục SteelHoverReview đạt. Bộ Designer đạt 561 kiểm tra, gồm màu nét WPF thực tế, phục hồi màu khi rời nét, đai đầy đủ và tượng trưng, cùng vị trí bê tông ngoài nét đai. Bộ quét chọn dùng AllType thay cho dữ liệu 60 ca không có trong workspace. Bản mới qua đối chiếu nét hover và quét rồi dừng ở bước kiểm tra ID làn khi nhả chuột. Bản trước cũng dừng ở bước này khi chạy tiếp qua kiểm tra cache hover cũ. [Ca kiểm tra Designer](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DesignerSelection.Tests.cs>).

## Chuẩn hóa cấu hình màu KetcauSoft — 10/11/2026

- `cSTR_RCB_MiscSettings.Normalize` đưa giá trị phối màu trong tệp cũ về `Light` và cờ tối về `False`. Giữ tên trường cấu hình để đọc tệp cũ qua luồng nạp hiện có.
- Build Debug core đạt. Hồi quy tỷ lệ mặt cắt, số đo DIM và dữ liệu nguồn đạt 83 xác nhận.

## Đọc tỷ lệ mặc định tách thép từ cấu hình — 10/11/2026

- Dùng mẫu số đã lưu thay cho hằng số 50 khi áp dụng chế độ tách thép. Cấu hình cũ nhận mẫu số 50 và giữ trạng thái bật/tắt. Dầm đã lưu giữ cách thể hiện khi mở lại. Build Debug core và bộ 82 kiểm tra tỷ lệ, giao diện WPF và Designer đạt. [Ca kiểm tra](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DrawingScale.Tests.cs>).

## Sơ đồ loại gối trong Designer — 10/11/2026

- Đặt sơ đồ vector dưới ComboBox Loại gối. Sơ đồ thể hiện thân dầm, gối và trục theo loại đang chọn. Gối đầu dùng hình đối xứng với gối cuối. Gối kê hiện dưới đầu dầm, còn console đỡ dầm tiếp giáp theo phương ngang. Dùng các màu theme KCS và luồng xác nhận hình học hiện có. [Control sửa hình học](Controls/ucRCB_GeometryEditor.xaml).
- Build Debug core và bản kcs_rcb_app trong thư mục SupportDiagramReview đạt. Bộ Designer chạy ngầm đạt 545 kiểm tra, gồm đổi loại gối qua ComboBox, hướng của console và gối kê ở cả hai đầu, giới hạn loại gối giữa và số lần gửi yêu cầu cập nhật. Đã xem ảnh WPF ở khung rộng 310 DIP. [Ảnh console cuối tuyến](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/designer-selection-cache/support-type-diagram/support-console-last.png>) · [Ảnh gối kê đầu tuyến](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/designer-selection-cache/support-type-diagram/support-bearing-first.png>).

## Đặt ghi chú trước khi kiểm tra va chạm — 10/11/2026

- Dựng các cụm thép dọc theo mốc ưu tiên rồi mới rà va chạm. Dùng lại bộ dò hiện có cho các cụm còn vướng. Type3 một nhịp dùng bộ dò sau khi bố trí DIM để tránh dò cùng cụm hai lần. Ghi chú chống phình bắt đầu ở trung điểm. Bộ lọc dùng khung bao của nét WPF thật và vẫn kiểm tra chính xác các cặp có thể chạm. [Quy tắc](THUAT_TOAN_BO_TRI_GHI_CHU_RCB.md#đặt-đủ-ghi-chú-trước-khi-rà-va-chạm).
- Đo Designer ở 1:25, theme Revit, mặt cắt ẩn. Trên dầm mặc định bốn nhịp 5.000 mm, trung vị 5 lượt dựng và hiển thị khi bật ghi chú giảm từ 1.015 xuống 253 ms. Space sau khi sửa đường kính thép I trên giảm từ 906 xuống 180 ms. Trên mẫu Type3 một nhịp 3.200 mm B300/H750, một lượt giảm từ 19,54 xuống 8,93 giây khi bật và từ 12,52 xuống 11,91 giây khi bấm Space. Một lượt Type3 chưa đủ để kết luận về độ ổn định của cải thiện khi bấm Space.
- Phép đo bật dùng cờ trong bộ nhớ và gọi đúng hàm dựng/hiển thị của checkbox. Thời gian lưu cấu hình xuống đĩa nằm ngoài phép đo. Phép đo Space gọi handler phím và xác nhận đường kính đã được nhận. Chạy `Run-SpaceProfileTests.ps1 -AppTheme` với `RCB_TEST_NOTE_EDIT_REPEATS`, `RCB_TEST_PERFORMANCE_ONLY=1` và `RCB_TEST_HIDE_SECTIONS=1`. [Mã đo](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/SpaceProfile.Tests.cs>) · [CSV bốn nhịp trước](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/space-profile/deferred-multispan-paired-before.csv>) · [CSV bốn nhịp sau](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/space-profile/deferred-multispan-final.csv>) · [CSV Type3 trước](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/space-profile/deferred-type3-before.csv>) · [CSV Type3 sau](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/space-profile/deferred-type3-verified.csv>).
- Build Debug core, Main và ODA đạt, dùng cùng DLL core. Kiểm tra 328 mốc ghi chú, 437 trường hợp trình bày đoạn chia, 16.509 kiểm tra Designer/Main và 6/6 mẫu Type3 tập trung đạt. [Kết quả Type3](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/type3-one-span/deferred-note-layout-final/matrix.json>).

## Dùng chung sơ đồ vector chọn type — 10/11/2026

- Năm sơ đồ Default và Type 1–4 từ bảng chọn được đưa vào cùng một tài nguyên XAML. Mỗi luồng WPF nạp các mẫu một lần để cả bảng chọn lẫn khung Chi tiết nhấn dùng lại. Khung co theo chiều rộng hiện có, giữ thao tác bấm để chọn type và các ô nhập L/H. [Tài nguyên sơ đồ](Assets/Type/BeamTypeDiagrams.xaml).
- Đo ngầm trên D4 trong AllType, màu Revit, hai tiến trình mới mỗi bản chạy xen kẽ, 35 lượt sau lượt đầu cho mỗi thao tác. Trung vị chọn nhịp từ 238,6–244,2 ms xuống 196,3–225,8 ms. Trung vị mở bảng từ 30,5–31,6 ms lên 31,4–36,3 ms. P95 chọn nhịp 272,2–317,5 ms trước và 243,4–309,9 ms sau. P95 mở bảng 46,4–53,0 ms trước và 46,2–59,5 ms sau. Giữ vector vì chưa thấy chậm rõ rệt. Kiểm tra WPF xác nhận năm kiểu dùng cùng mẫu, nét, màu và nhãn ở khung rộng 170 DIP. [Phép đo và kiểm tra](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/NoteDrag.Tests.cs>).
- Build Debug core, kcs_rcb_app và ODA đạt. Designer đạt 537 kiểm tra. Bộ nhập số đi qua kiểm tra tính toán, phím và profile L/H, rồi dừng ở bước đếm TextBox. Chỉ xét XAML đã khai báo trong project, cả bản trước và sau có 106 ô trong khi bài kiểm tra cũ chờ 103.

## Đưa DIM chiều cao và cao độ sát cột cuối — 10/11/2026

- Chốt bổ sung theo ảnh thực tế. Chừa khe một `dim_foot` từ mép ngoài cột đến đầu mỗi đường gióng. Đường DIM đứng cách mép cột hai `dim_foot`. Block cao độ, đường dẫn và chữ dịch cùng DIM. Bộ kiểm tra đầu dầm đạt 201 kiểm tra, gồm đo đầu hai đường gióng và đường DIM trên nét renderer ở 1:25 và 1:50. [Quy tắc bố trí](THONG_NHAT_DIM_CAO_DO_DAM.md#dim-chiều-cao-và-cao-độ-tại-đầu-cuối-dầm--07112026).

- Bố trí trước khi bổ sung khe hở đặt hai đầu đường gióng tại mép ngoài cột, nên đường DIM đứng cách mép cột một `dim_foot`.
- Build Debug core, Main và ODA đạt. Bộ DIM cuối đạt 201 kiểm tra, gồm khoảng cách qua nét renderer ở 1:25 và 1:50 với cột lệch tim. Bộ Designer/Main đạt 16.509 kiểm tra, bộ trình bày đoạn chia đạt 437 và bộ khung chung đạt 521. Bộ chia tổng dừng tại kiểm tra mỗi vùng chỉ chứa một dầm, tái hiện với DLL core dựng trước thay đổi. [Ca kiểm tra DIM cuối](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/Type3EndLevel.Tests.cs>).

## Mặc định tách thép dọc ở tỷ lệ mặt đứng 1/50 — 10/11/2026

- Lõi dùng tỷ lệ mặt đứng hiệu lực để gán `ShowDetachedLongitudinalBars` trên bản nháp. Designer nhận tỷ lệ và cách thể hiện trong cùng lần commit, Undo/Redo dùng bản sao hiện có. Nhập nhanh dầm mới nhận mặc định trước khi dựng, còn sửa dầm hai mái giữ chế độ và tỷ lệ của dầm nguồn. Renderer đọc cờ đã lưu cùng model.
- Build Debug core đạt. Bộ tỷ lệ và Designer đạt 70 kiểm tra, gồm lưu/mở tùy chọn, giữ chế độ dầm đã lưu và dựng native ở 1/50. Bộ nhập nhanh đạt 1.194 kiểm tra, gồm chín mẫu tự tách ở 1/50. Hồi quy bản chia đạt 437 kiểm tra và bố cục thép tách rời đạt 209 kiểm tra. [Ca kiểm tra tỷ lệ](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DrawingScale.Tests.cs>) · [Ca kiểm tra nhập nhanh](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/SimpleBeamNotes.Tests.cs>).

## DIM chân 2 mm cho thép tách rời — 10/11/2026

- Dựng lại DIM ngang từ tim gối đến đầu thân và DIM đứng đo móc với chân `2 × DrawScale` mm mô hình. WPF đặt chữ ngang dưới đường DIM, dùng nét dẫn khi số không lọt đoạn đo và thu gọn dấu đầu, đầu gióng. Khe đứng giữa các hàng tiếp tục đo theo nét thép và bằng hai lần chiều cao chữ. [Quy tắc](THUAT_TOAN_SAP_XEP_DAM.md#xếp-gọn-hàng-thép-tách-rời--10112026).
- Build Debug core, Main và ODA đạt. D1 tại 1:20, 1:25 và 1:50 đạt 629 kiểm tra, điểm đo móc đạt 76, điểm đo đầu thân M đạt 67, Main đạt 292 và chia lại đạt 90. Xuất ODA qua host CAD mô phỏng đạt 112 kiểm tra và giữ DIM native. Vị trí chữ và nét dẫn riêng đã kiểm tra ở WPF. [Ảnh WPF thanh số 8](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/artifacts/detached-2mm-hooks/D1-hook8-height-dimension.png>).

## Xếp gọn hàng thép tách rời — 10/11/2026

- Core dịch nguyên hàng theo Y với khe giữa hai biên nét thép bằng hai lần chiều cao chữ. Mỗi thanh có một dòng ghi chú gồm vòng số hiệu, quy cách và chiều dài CTK phía trên. Bỏ DIM riêng của các thanh tách rời, giữ DIM mặt đứng và trục định vị. [Quy tắc](THUAT_TOAN_SAP_XEP_DAM.md#xếp-gọn-hàng-thép-tách-rời--10112026).
- Build Debug core, Main và ODA đạt. Ca D1 tại 1:20, 1:25 và 1:50 đạt 209 kiểm tra, Main đạt 292, chia lại đạt 102 và xuất qua ODA với host CAD mô phỏng đạt 112. Ảnh WPF D1 cho thấy một số vòng số hiệu thép dưới chạm nét hàng trên ở khe đã chốt. [Ca kiểm tra](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/DetachedCompactLayout.Tests.cs>) · [Ảnh WPF](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/artifacts/detached-compact-layout/D1-detached-compact-25.png>).

## Sửa neo riêng ở hai đầu của thanh và mảnh — 11/11/2026

- Designer mở hai lựa chọn neo tự động cho cả thanh lẫn mảnh. Đầu ngoài lưu tại nút nguồn và đầu sinh do cắt lưu theo mảnh. Bộ dựng dùng L1/L2 mới nhập cho hình và bảng gia công. [Quy tắc neo](THUAT_TOAN_NEO_THEP_TAI_GOI.md#breakpoint-tại-mép-gối-giữa--10112026).
- Áp dụng nhận diện đầu mảnh cả khi thanh chỉ còn một mảnh sau khi cắt. Trên `123.json`, Designer chỉnh neo M từ mép phải gối 4 và báo lỗi khi nhập L1 = 1.000 mm do đoạn ngang vượt khỏi bê tông nhịp kề. [Quy tắc neo](THUAT_TOAN_NEO_THEP_TAI_GOI.md#breakpoint-tại-mép-gối-giữa--10112026).

## Giữ thanh M giữa hai mép gối đổi cốt — 11/11/2026

- Giữ thân M khi người dùng chọn hai mốc B tại hai mép cùng gối. Hai đầu tự động giữ X sau offset và dùng chiều dài thực cho bảng gia công. [Quy tắc breakpoint](THUAT_TOAN_NEO_THEP_TAI_GOI.md#breakpoint-tại-mép-gối-giữa--10112026).
- Khi có thanh M tương thích chạm đúng mép nhịp kề và dùng neo tự động ở chỗ tiếp giáp, lõi gộp hai thanh và dựng lại neo phía gối. Designer nhận kết quả sau khi dựng thành công. [Quy tắc breakpoint](THUAT_TOAN_NEO_THEP_TAI_GOI.md#breakpoint-tại-mép-gối-giữa--10112026).

## Breakpoint tại mép gối giữa trong Designer — 10/11/2026

- Dùng chung cặp điểm biên với renderer để thêm mốc B ở hai mép gối giữa khi chênh trên 50 mm. Xét riêng mặt trên và đáy, giữ mốc tim gối và dùng chung cách hiển thị đường gióng. Chọn mốc B tạo trạm cố định. Với Dx âm, renderer xác định đúng nhịp ở mép trái dù cả hai mép nằm bên phải tim gối. Móc M tại trạm đã chọn được giữ liền thân. [Quy tắc](THUAT_TOAN_NEO_THEP_TAI_GOI.md#breakpoint-tại-mép-gối-giữa--10112026).
- Build Debug core với DLL phụ thuộc sẵn có. Designer WPF chạy ngầm đạt 537 kiểm tra, gồm ngưỡng 49/50/51 mm, nhịp xiên, Dx âm, dầm móng, đường gióng, Undo/Redo và dựng thanh M tại hai mép. StandardStations đạt 198 kiểm tra và AnchorOverlap đạt 612. [Ca kiểm tra Designer](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DesignerSelection.Tests.cs>).

## H console theo nhịp tiếp giáp — 10/11/2026

- Lõi lấy H của nhịp đầu hoặc cuối tương ứng cho gối Console đỡ dầm khi chuẩn hóa mô hình và khi nhận thay đổi hình học. Designer hiển thị H theo nhịp, còn B, Dx và Dy vẫn lấy theo gối. Gối giữa tiếp tục bị chặn. [Mã lõi](Core/clsFunc_RCB.vb) · [Luồng sửa hình học](THUAT_TOAN_SAP_XEP_DAM.md#nhận-kết-quả-dựng-khi-sửa-hình-học-trong-designer).
- Build Debug core, kcs_rcb_app và ODA đạt. Bộ hình học/DIM đạt 185 kiểm tra, gồm 18 kiểm tra mới về chọn loại gối, đồng bộ H hai đầu, đổi H nhịp, giữ B/Dx/Dy và dựng từ dữ liệu cũ. Designer đạt 334 kiểm tra, hình học và nhập mặt bằng đạt 423, nhập RCBc đạt 1.385 và xuất ODA qua host CAD mô phỏng đạt 112. [Ca kiểm tra](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/Type3EndLevel.Tests.cs>).

## Tự điền Dx khi sửa B của gối — 10/11/2026

- Khi sửa B thành số dương, Designer điền Dx bằng B/2 theo cách nhập của RCB 2020. Có thể nhập Dx tay trước khi xác nhận. Khi mở lại gối, Designer nạp B và Dx đã lưu. [Editor gối](Controls/ucRCB_GeometryEditor.xaml.vb).
- Build Debug core và kcs_rcb_app đạt. Bộ Designer chạy ngầm đạt 318 kiểm tra, gồm chín kiểm tra mới cho B lẻ, B trống hoặc âm, Dx nhập tay, áp dụng thay đổi và mở lại gối.

## Căn mép trên khi đổi H của dầm thường — 10/11/2026

- Lõi dựng lấy cốt mặt trên làm mốc cho dầm thường và cốt đáy 0 làm mốc cho dầm móng. Đồng bộ bộ chọn thép, nhánh dầm nhập nhanh và mốc tham chiếu của ký hiệu cao độ. Khi chỉ nhập H trong Designer, giữ cao độ riêng ở hai đầu của mọi nhịp được áp dụng. [Quy tắc](THONG_NHAT_DIM_CAO_DO_DAM.md#mốc-hình-học-khi-đổi-chiều-cao-nhịp--10112026).
- Build Debug core, kcs_rcb_app và ODA đạt. Bộ DIM và cao độ đạt 167 kiểm tra, gồm H500/H700/H450, dầm thường, dầm móng, nhịp dốc và áp dụng H cho mọi nhịp trong Designer. Hồi quy bộ chọn đạt 301, nhập RCBc đạt 1.385 và xuất ODA qua host CAD mô phỏng đạt 112 kiểm tra. Chưa chạy DWG trong CAD. Ba bộ SplitDrawing, SplitBottomDimension và SpaceProfile dừng cùng điểm kiểm tra trên bản dựng trước và sau sửa. [Ca kiểm tra hình học](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/Type3EndLevel.Tests.cs>).

## Đai mặc định cho nhịp biên ngắn — 10/11/2026

- Khi Designer khởi tạo đai cho nhịp chưa có thiết lập và chưa có vùng đai, dùng phân bố đều nếu nhịp đầu hoặc nhịp cuối có gối đỡ ở đầu ngoài tương ứng và L nhập của nhịp nhỏ hơn 2.000 mm. Dầm một nhịp thỏa điều kiện nếu có gối đỡ ở ít nhất một đầu. Đầu tự do và vị trí nối không có gối không được tính.
- Lựa chọn 1/4 đã áp dụng được giữ khi mở lại hoặc dựng lại vùng đai. Vùng đai tiếp tục được sinh và kiểm tra qua dịch vụ chung. [Dịch vụ cốt đai](Services/clsRCB_StirrupLayout.vb).

- Build Debug core và kcs_rcb_app đạt. Kiểm tra ngầm đạt 58 kiểm tra, gồm hai đầu tuyến, nhịp giữa, mốc 2.000 mm, đầu không có gối, dữ liệu đai cũ và phương án 1/4 sau khi áp dụng, nạp lại JSON và dựng lại vùng.

## Va chạm ghi chú mặt đứng Type3 một nhịp — 07/11/2026

- Sau lượt bố trí chung, kiểm tra chữ, vòng, kệ đường dẫn, nét thép và DIM. Khi vướng, thử dời kệ cả cụm rồi mới đổi chân chỉ trên cùng mảnh thép. Với D2, giữ cặp K/K3 trên thân ngang và mốc 1/3, 2/3 của I/K trên dốc. Kiểm tra lại sau lượt bố trí cuối và trả lỗi nếu còn va chạm. [Quy tắc](THUAT_TOAN_BO_TRI_GHI_CHU_RCB.md#xử-lý-va-chạm-ghi-chú-trên-type3-một-nhịp--07112026).
- Build Debug core và kcs_rcb_app đạt. Ca D2 độc lập qua renderer WPF chạy ngầm, giữ đúng chân chỉ I/K, cặp K/K3 và các DIM 569, 670–2400–580. [Bản dựng D2](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/type3-one-span-d2-independent/Type3OneSpanNotesFinal/D2-one-span.png>).
- Hồi quy WPF chạy ngầm đạt 152/152 ca Type3 một nhịp. Mẫu chuẩn chạy 64 cặp tổ hợp lớp trên/dưới, 11 cấu hình hình học hoặc tỷ lệ còn lại chạy tám tổ hợp giống nhau ở hai phía. Nhịp dài 3.200–7.000 mm, B300–400, H520–850, H1 từ −300 đến +500 mm, H2 từ −300 đến +450 mm, tỷ lệ 1:20, 1:25, 1:30 và 1:50. Đối chiếu ghi chú từng mảnh I/M/K/K3, vị trí chân chỉ, chữ/vòng và đường dẫn với nét thép và DIM thật. [Kết quả từng ca](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/type3-one-span/final-matrix.json>).
- Mẫu L 3.200 mm, B300 × H750, đủ I/M/K/K3 ở 1:25 dựng lại với cache trong 30,31 giây, gồm 21,25 giây bố trí lại ghi chú Type3. Bộ hồi quy chạy đồng thời trong lần đo. [Nhật ký đo](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/type3-one-span/trace-short/performance-final-34F56E78.log>).

## Gán thép Space trên dầm có vùng nhấn Type1 — 07/11/2026

- Khi phục hồi biên bê tông từ cache hoặc dùng lại biên của nhịp ngoài vùng đổi Type, nối lại các đoạn biên với profile của model dựng hiện tại theo vùng nhịp và giá trị profile. Việc này giữ đủ hai cạnh của cùng vùng nhấn khi dựng thép. Nếu không có kết quả khớp duy nhất thì dựng lại biên.
- Build Debug core và kcs_rcb_app đạt. Trên bản sao `AllType.json`, Designer nhận ba thanh trên M/K/K3 2Ø16 ở đầu nhịp 5 của D4 sau phím Space. Bộ kiểm tra đối chiếu lượt dùng cache với lượt dựng từ đầu và xác nhận vùng nhấn 50 mm ở nhịp 2 vẫn có DIM đúng. Ca đổi riêng nhịp 5 từ Type3 sang Default cũng đạt. [Hồi quy cache](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/SpaceIncremental.Tests.cs>).

## DIM gia cường Type3 theo mẫu D2 — 07/11/2026

- Lõi render dùng thân thép đã dựng để giữ 569 dưới, bỏ 1201 và cụm DIM gia cường dưới bên phải, đưa 670–2400–580 lên cùng một hàng trên D2. Giới hạn ở nhịp đầu Type3 gối kê trái có đáy xiên đi lên và đủ mốc thân thép. [Quy tắc DIM D2](THONG_NHAT_DIM_CAO_DO_DAM.md#dim-gia-cường-type3-theo-mẫu-d2--07112026).
- Build Debug core và kcs_rcb_app đạt. Hồi quy D2 qua renderer WPF đạt ở 1:25 và 1:30, gồm vị trí ghi chú đã lưu và biến thể thêm thép M. Kiểm tra các điểm đo, chữ và nét DIM, không có giao với ghi chú 1/3/4/5. Ca chia tự do D1 đạt với B275 và B280. Kiểm tra DIM bản gốc/chia đạt 1.984, kiểm tra mốc ghi chú I/M đạt 328. [Bản dựng D2 ở 1:25](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/beam-note-length-matrix/regressions/dim-after-type3-rising-rebar-notes/D2-Type3-1-25.png>).
- Bổ sung cùng ngày: DIM và ghi chú dùng chung thứ tự cặp K/K3. Khi vướng, bộ giải nâng nguyên hàng 670–2400–580 với gióng, giữ mốc X, số đo và chiều dài chân. Build Debug core và kcs_rcb_app đạt. Hồi quy WPF đạt cho bốn ca D2, ca nhiều cặp K/K3 và hai ca ép giao nét thực riêng vào chữ và đường gióng của DIM 2400. Ba DIM cùng nâng lần lượt 150,672 mm và 55,875 mm, kiểm tra lại hết giao ghi chú. Bộ kiểm tra DIM bản gốc/chia tiếp tục đạt 1.984 kiểm tra. [Bản dựng mới ở 1:25](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/beam-note-length-matrix/regressions/shared-row-type3-rising-rebar-notes/D2-Type3-1-25.png>).

## Ghi chú thép dưới Type3 giật lên có đáy xiên — 07/11/2026

- Nhịp đầu Type3 có gối kê trái và đáy xiên đi lên ưu tiên gộp K/K3 trên thân ngang chung ở đoạn đáy cao. Sau đó đặt I tại mốc 1/3 và K riêng tại mốc 2/3 của dốc. Khi DIM gia cường dưới chặn đường dẫn, bộ bố trí nguồn thử hạ hàng DIM trong phạm vi này và kiểm tra lại nét thật, giữ điểm đo và trị số. [Quy tắc chi tiết](THUAT_TOAN_BO_TRI_GHI_CHU_RCB.md#thứ-tự-ghi-chú-thép-dưới-type3-giật-lên-có-đáy-xiên--07112026).
- D2 đạt trên renderer WPF ở 1:25 với vị trí tự động và với vị trí riêng của cặp 4–5 đã lưu, đồng thời đạt ở 1:30. Hai chân chỉ trên dốc ở X 1.216,667 và X 1.733,333 mm. Lượt triển khai ghi chú ban đầu dời DIM 1201 khỏi hai chân chỉ. Bố cục DIM được chốt sau đó bỏ đoạn này trên D2. [Hồi quy D2](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/RisingType3RebarNotes.Tests.cs>).

## Nâng hàng DIM ngang gia cường phía trên — 07/11/2026

- Lõi dựng cộng 75 mm mô hình vào Y gốc của chuỗi DIM gia cường trên khi thép nằm trong thân dầm. Hàng DIM và đầu đường gióng dịch cùng nhau, giữ chiều dài chân, các trạm X và trị số. Đoạn L1 Type3 nối cùng hàng dùng cùng mốc. [Quy tắc DIM](THONG_NHAT_DIM_CAO_DO_DAM.md#nâng-hàng-dim-ngang-gia-cường-phía-trên--07112026).
- Build Debug core, Main và worker x86/AnyCPU đạt. Chạy Designer trên hai ca đủ I/M và thiếu M tại 1:25. Hàng DIM từ Y 1.100 lên 1.175 mm, đầu gióng từ Y 950 lên 1.025 mm, chân giữ 150 mm ở cả 16 đoạn DIM trên. Các DIM khác, ghi chú và hình học đối chiếu khớp bản trước. [Kết quả đối chiếu Designer](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/designer-upper-dim-75/Designer-Dim-Comparison.txt>).
- Hồi quy đạt 552 kiểm tra hàng trên, 1.984 kiểm tra DIM bản gốc/chia, 328 kiểm tra mốc ghi chú và 65 kiểm tra snapshot. Hai ca chia tự do Type3 giữ L1 nối DIM 2800 tại X 650 trên hàng Y 1.875 mm, với chân 150 mm. Đạt 112 kiểm tra chuẩn bị bản xuất trong Main và gọi adapter ODA với host giả lập. Chưa kiểm chứng trên tệp DWG native.

## Mặc định Cài đặt của Designer — 07/11/2026

- Với cấu hình mới và dầm mới thông thường, các ô trong popup Cài đặt bỏ tích và Hiển thị cốt đai chọn Tượng trưng. Designer nạp lại lựa chọn đã lưu và thuộc tính của dầm đang hiệu chỉnh. Mẫu đơn giản và chế độ tách thép dùng ghi chú đầy đủ theo quy tắc riêng.
- Build Debug core và kcs_rcb_app đạt. Kiểm tra Designer chạy ngầm xác nhận năm ô bỏ tích, chế độ Tượng trưng và khả năng nạp lại lựa chọn đã lưu.

## Mốc ưu tiên chân chỉ thép dọc theo gối — 07/11/2026

- Bộ đặt ghi chú chung lấy mốc K/K3 ở 1/3 giao thân thực, đo từ đầu gần gối vào nhịp. I/M và I riêng khi có cặp K/K3 cùng phía lấy mốc 2/3 trên đoạn thân của chính nhóm. I/M khi vắng cả K và K3 lấy 2/3 từ trái. Giữ giới hạn thân ngang của profile, tìm vị trí tránh va chạm và đọc vị trí lưu tay theo luồng hiện có. [Quy tắc và cách xử lý trường hợp biên](THUAT_TOAN_BO_TRI_GHI_CHU_RCB.md#mốc-ghi-chú-kk3-theo-phía-gối).
- Build Debug core, Main và worker x86/AnyCPU đạt với các DLL thư viện tham chiếu đã có. Harness ngầm đạt 328 kiểm tra, gồm mốc hai phía gối, gối biên, giao thân có đầu lệch, hai lớp độc lập, I/M và I riêng. Đã xem ảnh WPF 1:25 và 1:30 của dầm hai nhịp 5.000 mm, B300 × H700. Nguồn chia khớp bản dựng mặt đứng về ghi chú và DIM native trong hai ca này. Hồi quy D1 ghi chú/mặt cắt đạt 846 kiểm tra và hồi quy snapshot đạt 65 kiểm tra. [Ca kiểm tra mốc](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/IMNotes.Tests.cs>).
- Hồi quy Type2 I riêng đạt ở 1:20, 1:25 và 1:30. Ca profile Type4 I riêng còn lệch 5 mm so với tọa độ kỳ vọng, tái hiện trên DLL trước thay đổi. Bộ chia tổng hợp dừng tại kiểm tra một dầm mỗi vùng trên cả hai bản. Chưa chạy Designer tương tác hoặc xuất DWG native.

## Neo thẳng qua gối giữa — 07/11/2026

- Lõi dựng RCB xét cả hai chiều neo qua gối cột/vách và kiểm tra lớp bảo vệ trong nhịp nhận. Kiểm tra lại khi bù chiều dài cắt; giữ móc khi không thể kéo thẳng qua biên. [Quy tắc neo](THUAT_TOAN_NEO_THEP_TAI_GOI.md#neo-thẳng-qua-gối-giữa--07112026).

## DIM và cao độ theo tiết diện cuối dầm — 07/11/2026

- Cụm bên phải lấy mặt trên/đáy từ đa giác bê tông của nhịp cuối. DIM đo chiều cao thật tại đầu cuối và mũi COS_CD nằm cùng Y với mặt trên. Nhãn số tính từ cao độ tham chiếu cộng chênh lệch đầu cuối. [Quy tắc DIM và cao độ](THONG_NHAT_DIM_CAO_DO_DAM.md#dim-chiều-cao-và-cao-độ-tại-đầu-cuối-dầm--07112026).
- Build Debug core và Main đạt. Hồi quy đầu dầm đạt 102 kiểm tra, gồm đầu thấp/cao, dầm móng, tỷ lệ 25/50 và các quy tắc Type3. Ca dựng toàn tuyến có nhịp cuối Type4 hạ 150 mm cho DIM 500 mm và cao độ +3.450 m từ mốc +3.600 m. Đã xem ảnh WPF; chưa kiểm chứng DWG native. [Kiểm tra đầu dầm](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/Type3EndLevel.Tests.cs>).

## Mốc 1/3 cho ghi chú I riêng — 06/11/2026

- Type 4 tự đặt ghi chú I dưới của đoạn đáy thấp lệch 40 mm từ giữa khoảng bố trí về phía dốc lên bậc, có giới hạn theo chiều dài thân khả dụng. Đạt 109 kiểm tra tập trung, gồm mẫu nhịp 2–3 với trên 2Ø22, dưới 2Ø16. Chân chỉ số 1, 5 và 2 khớp vị trí đã duyệt khi danh sách vị trí lưu tay trống. Ảnh WPF ở 1:25 và phép đo xác nhận số 5 cách mép bê tông 100 mm. [Quy tắc bố trí](THUAT_TOAN_BO_TRI_GHI_CHU_RCB.md#vị-trí-ghi-chú-ở-đoạn-chỉ-có-lớp-i--06112026).
- Riêng Type 4 chọn đoạn thân thép ngang khớp cao độ mặt bê tông và ưu tiên trung điểm đoạn đó. Ghi đủ phần ngang trong nhịp giật bậc khi thanh chạy qua gối từ nhịp bên. Khoảng hở chữ/vòng số 100 mm dùng cùng phép đo của renderer. Đạt 79 kiểm tra tập trung và đã đối chiếu ảnh WPF Type 4 ba nhịp ở 1:25, có ghi chú trên/dưới ở hai phía bậc. [Kiểm tra I/M](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/IMNotes.Tests.cs>).
- Chân dẫn ghi chú I riêng ưu tiên mốc 1/3 tính từ đầu trái của khoảng bố trí, xét riêng thép trên và dưới. Dùng cùng bộ kiểm tra nét thật để thử vị trí khác trên mảnh khi mốc ưu tiên bị vướng. [Quy tắc bố trí](THUAT_TOAN_BO_TRI_GHI_CHU_RCB.md#vị-trí-ghi-chú-ở-đoạn-chỉ-có-lớp-i--06112026).
- Build Debug core và Main đạt. Kiểm tra đúng mốc cho hai phía, đối chiếu ảnh WPF và chạy đạt các ca Default, Type1, Type3 với 1/2/3/5 nhịp, gồm cả Type3 giật bậc ở tỷ lệ 20/25/30. Các ca hình học Type2 và Type4 một nhịp dừng vì va chạm DIM có sẵn, tái hiện trên DLL trước thay đổi. [Kiểm tra I/M](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/IMNotes.Tests.cs>).

## Liên kết ghi chú thép dầm mái khi chia tự do — 06/11/2026

- Mẫu dầm mái 03–05 gắn ID thanh và chỉ số mảnh 1-based từ cache thép thực vào chữ, vòng, nét dẫn và stick của từng ghi chú thép dọc, theo số hiệu gốc trước khi đánh lại số hiển thị. Bộ chia tự do dùng liên kết này để giữ hoặc bố trí lại đúng ghi chú trên mảnh còn thấy.
- Kiểm tra trực tiếp `DuAnDam.json` với cấu hình đã lưu. D3 và D4 chia tự do riêng đều thành công. Khi chạy toàn tầng, D1, D3 và D4 xếp vào 2 vùng. D2 là cấu kiện chỉ có mặt cắt RBS. [Mã liên kết](Services/clsRCB_SimpleBeamLayout.vb) và [kiểm tra hồi quy](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/SimpleBeamNotes.Tests.cs>).
- Build Debug core và Main đạt. Bộ kiểm tra mẫu dầm đạt 1.176 kiểm tra, gồm liên kết ghi chú của ba mẫu mái theo tỷ lệ và biến thể kích thước. Chia cả tầng đạt qua cả luồng tuần tự và nhóm worker STA. Chưa kiểm chứng DWG native.

## Chọn cốt đai theo nhịp trong Designer — 10/11/2026

- Bấm vào một nét đai chính, đai bổ sung hoặc đai gia cường tại điểm nhấn trên mặt đứng 2D sẽ chọn theo nhịp sở hữu. Designer tô cam các nét đai đang hiện của nhịp và chỉ mở tab **Cốt đai**. Đổi lựa chọn dùng bản vẽ đã nhận và trả màu gốc cho nhóm cũ. [Nhận diện nét đai](Services/clsRCB_GeometrySelection.vb) · [Cập nhật phần tô sáng](Services/clsRCB_SelectionRenderer.vb).

## Mở Type 08 và Type 09 trong Designer — 10/11/2026

- Khi nạp lại editor, dùng cùng bộ nhận diện với renderer để giữ hai gối `COLUMN_TOP` của dầm còn đúng cấu hình mẫu đơn giản. Thao tác đổi tùy chọn Dầm mái hoặc Dầm móng vẫn đi qua luồng kiểm tra và cập nhật loại gối hiện có. [Nhận diện mẫu](Services/clsRCB_SimpleBeamLayout.vb) · [Nạp editor](Views/RCB/vRCB_BeamDesigner.Editor.vb).
- Kiểm tra WPF ngầm trên Type 08 và Type 09 sau khi tuần tự hóa rồi đọc lại model. Hình thép dọc trong Designer khớp bản dựng preview. Mouse-up trên nét đai tô cam cả nhóm và mở riêng tab **Cốt đai**. Bộ hồi quy Designer đạt 334 kiểm tra. [Bộ kiểm tra](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DesignerSelection.Tests.cs>).

## Viền chọn nhịp và gối trong Designer — 06/11/2026

- Khi chọn nhịp hoặc gối, vẽ viền xanh cyan khép kín theo đa giác của đúng đối tượng, phía trên lớp bê tông và hatch. Preview 2D giữ độ dày viền 2 DIP khi zoom. Vùng bắt chọn tiếp tục dùng đa giác hiện có. [Mã dựng viền](Services/clsRCB_GeometrySelection.vb).
- Hồi quy Designer đạt 422 kiểm tra. Ảnh WPF phối màu Revit xác nhận viền nhịp/gối hiện rõ ở mức zoom toàn dầm. [Kiểm tra lựa chọn](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DesignerSelection.Tests.cs>).

## Khung xem riêng trong nhóm worker mở dự án — 06/11/2026

- Nhóm worker STA chuẩn bị bản dựng cục bộ và khung xem riêng của dầm cần dựng lại trong cùng lượt, dùng chung pipeline ghép, khai triển DIM và đo bounds. STA điều phối đọc native khi worker còn chạy rồi nhận theo thứ tự tầng/dầm sau khi lô thành công.
- Snapshot hợp lệ được nạp và chuẩn bị khung riêng tại STA điều phối. Phép đo gửi cả snapshot hợp lệ qua pipe được ghi riêng trong [báo cáo mở dự án](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/PROJECT_OPEN_WORKERS.md#chuẩn-bị-khung-xem-riêng-và-chờ-bất-đồng-bộ--06112026>).

## Mép bê tông tai sàn tại nét ngắt — 06/11/2026

- Mặt cắt RBS và RCB dùng các đỉnh zíc zắc của nét ngắt để khép mép ngoài đa giác của từng tai sàn. Nền xám và hatch trong preview Revit bám theo biên này. Hai đầu nét ngắt vẫn nhô khỏi hai mặt sàn theo tỷ lệ bản vẽ.
- Thu phần zíc zắc khi tai quá mỏng hoặc quá hẹp để đa giác khép đúng giữa hai mặt sàn và mép thân dầm. Vùng nền/hatch Revit dành riêng cho preview. [Hàm dựng mặt cắt](Sections/molFunc_RBS.vb) và [kiểm tra hình học](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/SectionScaleGeometry.Tests.cs>).
- Build Debug core và Main đạt, Main dùng `bin/SlabBreaklineDebug` do DLL trong `bin/Debug` bị khóa. Bộ kiểm tra hình học, tỷ lệ và DIM đạt 83 kiểm tra. Đã xem ảnh từ DrawingVisual với phối màu Revit, gồm hai tai bằng nhau và một tai mỏng lệch cao độ. Chưa kiểm chứng DWG native.

## Trục định vị khi tách thép dọc — 05/11/2026

- Kéo trục qua hết hàng thép trên và dưới theo biên của bản dựng. Đặt vòng và nhãn trục ra ngoài các hàng bằng lõi bố trí trục hiện có. Chế độ thép trong bê tông dùng trục như trước. [Quy tắc bố trí](THUAT_TOAN_SAP_XEP_DAM.md#kéo-dài-trục-định-vị-khi-tách-thép--05112026).
- Build core và ODA Debug đạt. Bản Main kiểm tra nằm ở `bin/DetachedAxisDebug` vì DLL trong `bin/Debug` đang bị khóa. Đạt 292 kiểm tra đổi chế độ trên Main, 86 kiểm tra chia lại và 48 kiểm tra thép tách rời. Đối chiếu ảnh WPF ở 1:25 và bản chia. [Ảnh trục kéo dài](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/detached-length-below/full-detached-L-below.png>).

## Chèn đúng full/bản chia Main — 03/11/2026

- Thêm adapter chuẩn bị/đọc native Main: dầm chưa chia dùng full; dầm đã chia dùng kết quả đã nhận, không tự chia khi chèn. Lọc dầm trong khung chung giữ Offset/DIM/tỷ lệ/hệ số khung, không thêm bản full trùng hoặc sửa snapshot.
- Dùng cache/pipeline và native adapter hiện có; whitelist kiểu vẽ, checksum tệp/payload và MVID core được kiểm tra trước điểm chèn. Build core/app/ODA đạt; 112 kiểm tra Main/adapter + 11 TCP riêng đạt. Phạm vi, ảnh và giới hạn DWG tại [MAIN_NATIVE_EXPORT](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/MAIN_NATIVE_EXPORT.md>). Không sửa KSD/thư viện chung.

## Quét chọn và chọn trục dùng cache — 03/11/2026

- Bổ sung UI Automation lần mở trục đầu — 04/11/2026: seed collection đầy đủ bằng SetCurrentValue, giữ binding; nạp/chọn trước khi gắn content. Khi có listener cấu trúc, chuẩn bị overlay theo viewport trong trạng thái Hidden, cache peer WPF chuẩn rồi phục hồi/công bố; không tạo editor sớm hoặc chuẩn bị lại khi chọn tiếp. Native client ghi nhận 40 → 11 thông báo cấu trúc, vẫn nhận lựa chọn trước khi đọc cây và thay row; cây/pattern/value giữ nguyên. Ba cặp mỗi chế độ: tổng đầu trung vị 74,84 → 69,10 ms (client thường), 75,26 → 66,16 ms (cache nguồn), 59,37 → 51,48 ms (không gắn client test). Riêng Dispatcher tăng, không ghi thành giảm riêng bước đó. Kiểm chứng UIA 87/màu, lựa chọn 413/màu, 141 đối chiếu ảnh/dữ liệu/cây trợ năng đạt; build core/app/ODA đạt. Số đo, candidate bị loại và giới hạn tại [AXIS_UI_AUTOMATION](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/AXIS_UI_AUTOMATION.md>). Không sửa thư viện chung/KSD.
- DLL đầu ra của bước UIA đạt 90 kiểm tra trục, gồm cache và bounds trợ năng khi resize; 119 kiểm tra quét native đạt. Hash và giới hạn nền renderer đồng thời ghi trong báo cáo trên.

- Đo/tối ưu Dispatcher tiếp theo: trace bắt được cập nhật cây UI Automation trong callback render; giữ notification/peer trợ năng và giảm thay đổi thừa phía app. Bind bảng tên trục chỉ thay row đổi, giữ row/container còn lại; cùng lựa chọn không xóa/nạp lại, chuyển trục không ẩn/hiện panel trung gian. Ba cặp cùng nền source: Dispatcher chọn tiếp trung vị 2,03 → 0,57 ms, tổng 16,79 → 2,57 ms; lần chọn đầu vẫn dao động, chưa chứng minh cải thiện ổn định. Baseline/candidate cô lập vì code ghi chú/chia dầm được sửa đồng thời, không trộn chênh lệch renderer vào kết luận. Kiểm tra trục 80/màu, lựa chọn 413/màu, 57 trạng thái pixel/JSON, 3 ảnh Window/6 trạng thái trục đạt; build core/app/ODA và kiểm tra DLL đầu ra 80 trục + 119 quét native đạt. Chi tiết, hash và giới hạn tại [AXIS_DISPATCHER](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/AXIS_DISPATCHER.md>).

- Tối ưu riêng UpdateLayout tiếp theo: bảng tên trục dùng DataGridRow native, bỏ nạp default theme hệ thống trước Initialize khi RowStyle KCS đã có Template; giữ snap pixel và fallback theme nếu thiếu template. Không sửa style/theme/thư viện chung, code-behind hay cache. Ba cặp trên control thật: UpdateLayout trung vị 60,01 → 49,75 ms (khoảng 17%); còn một lượt Dispatcher tăng, không coi là hết giật. Ba ảnh Window và 6 trạng thái trục khớp; kiểm chứng trục mở rộng 48/màu, lựa chọn 413/màu và 57 trạng thái pixel/JSON đạt. Core/app/ODA build đạt. Chi tiết chẩn đoán từng bước và giới hạn tại [AXIS_UPDATE_LAYOUT](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/AXIS_UPDATE_LAYOUT.md>). Các số WPF phía dưới là lịch sử trước bước này.

- Bổ sung đo/tối ưu WPF khi mở trục: giữ các nhánh DrawingVisual tĩnh và bounds, chỉ cập nhật nhánh chọn/hover; MouseUp/Leave không vẽ lại toàn cảnh khi cây còn hợp lệ. Kiểm tra nguồn/ma trận/tỷ lệ/nét trước khi dùng lại, giữ phân biệt cây sẵn với hover đã áp dụng. Không sửa thư viện chung hoặc bố cục/theme DataGrid.
- Ba cặp đo tổng tới idle 95,68 → 66,25 ms trung vị; Dispatcher sau layout 40,82 → 3,15 ms. Riêng UpdateLayout chưa giảm (28,14 → 41,16 ms trong mẫu), không ghi thành tối ưu Measure/Arrange thuần. 57 trạng thái ba màu khớp pixel/JSON; lựa chọn 413/màu, quét native 119 và Space 333.666 đạt. Build core/app/ODA đạt. Giới hạn, lỗi alpha candidate đã sửa và số đo tại [AXIS_EDITOR_LAYOUT](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/AXIS_EDITOR_LAYOUT.md>).

- Tối ưu mở editor trục lần đầu: chỉ tạo control tên trục; các editor nhịp/gối/đai/sàn/dầm phụ vẫn chưa tạo. Giữ instance/event/FindName, bind đúng model sau sửa/Undo/rollback; khi mở nhóm hình học dùng lại control trục đã có. Không sửa thư viện chung.
- Ba tiến trình trước/sau: callback chọn trục đầu trung vị 130,25 → 20,25 ms; tính cả layout/Dispatcher idle 206,30 → 76,11 ms. Còn chi phí layout WPF lần đầu, không bảo đảm 20 ms trên mọi dữ liệu. Hồi quy trục 39/lượt và bổ sung visible 40 đạt; lựa chọn 413, quét 114, Space 333.666 đạt; 6 trạng thái trục và 19 trạng thái chọn/Space khớp ảnh/dữ liệu. Build core/app/ODA đạt. Chi tiết [AXIS_EDITOR_STARTUP](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/AXIS_EDITOR_STARTUP.md>); số trên 100 ms phía dưới là lịch sử trước bước này.

- Tối ưu tiếp bước nạp tương tác: dùng chỉ mục có sẵn cho đoạn/trục/mảnh thép, chỉ đổi các khóa vừa chọn/bỏ chọn. Không ghép drawing/nạp palette/lập chỉ mục/khai triển DIM khi chuyển giữa các loại này; theme/nguồn/vùng hình học đổi vẫn làm mới đúng phụ thuộc. Không sửa thư viện chung.
- Cặp đo Revit: chọn đoạn 40,14 → 2,43 ms, trục 38,88 → 2,02 ms trung vị; lần mở editor trục đầu vẫn có thể trên 100 ms. Mỗi màu nền Light/Dark/Revit đạt 413 kiểm tra; 57/57 trạng thái khớp pixel/dữ liệu, gồm Space và đổi theme. Chi tiết tại [DESIGNER_SELECTION_DELTA](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DESIGNER_SELECTION_DELTA.md>). Các số phía dưới là bước tối ưu trước đó.
- Build cuối core/app/ODA đạt và cùng hash core; hồi quy quét native 114 và Space 333.666 kiểm tra đạt. Chưa kiểm tra phiên tương tác người dùng hoặc DWG/KSD native.

- Đổi hai caller quét đoạn M/K/K3 và chọn trục sang cập nhật tương tác từ nguồn đã nhận; không dựng lại dầm khi chỉ chọn. Giữ làn/đoạn/vùng hình học, nguồn mặt cắt, thanh nháp và xử lý bỏ highlight bê tông khi 3D đang hiện. Space, kiểm tra va chạm và Undo/Redo giữ pipeline hiện có; không sửa thư viện chung.
- Mẫu bốn nhịp, một cặp đo tám lượt/thao tác: trung vị chọn đoạn 87,46 → 40,68 ms; chọn trục 84,01 → 39,66 ms; số render dầm 8 → 0. Còn chi phí ghép/nạp tương tác, không bảo đảm hết giật trên mọi dữ liệu.
- Hồi quy chọn 236, quét native 114 và Space 333.666 kiểm tra đạt. 7/7 ảnh trạng thái chọn khớp pixel; ba ảnh Space trung gian khác bố trí, chưa khẳng định pixel tương đương toàn chuỗi. Chi tiết tại [DESIGNER_SELECTION_CACHE](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DESIGNER_SELECTION_CACHE.md>).

## Căn DIM 50/100 theo hàng 500 trong thân dầm — 03/11/2026

- Đã chốt giữ hàng 500 trong thân dầm, căn các DIM ngắn cùng hàng cho dầm gốc/đoạn chia; giữ điểm đo, trị số và hình thép, không sửa KSD.
- Sau khi xem probe, người dùng xác nhận chính mẫu có chữ 50/100 sát/chạm và đai đứng qua hàng chữ là kết quả cần dùng. Core giữ chuỗi DIM nội bộ khỏi bộ tự dịch hàng; đoạn chia giữ đủ điểm đo/trị số của DIM khi đi qua biên.
- Chấp nhận đúng tiếp xúc trong chuỗi kề cùng hàng và chữ với nét đai đứng theo mẫu; các DIM khác, thanh dọc, ghi chú, trục và khoảng đo chồng vẫn kiểm tra. Không sửa KSD/ODA/thư viện chung hoặc thêm vị trí chữ vào contract chung.
- Core/app Debug build đạt; 228 kiểm tra mới, 1.012 DIM gốc/đoạn, 193 trình bày và 1.684 kiểm tra chia/Main/cache/native đạt. Ảnh renderer thật và giới hạn sáu biến thể 1:20/1:30 vốn lỗi tại [BOTTOM_REBAR_ROW_ALIGNMENT](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/BOTTOM_REBAR_ROW_ALIGNMENT.md>). Chưa kiểm chứng DWG/KSD.

## Mở file bằng worker độc lập — 03/11/2026

- Thêm `clsRCB_ProjectOpen`: nạp snapshot hợp lệ trước, phân phối các dầm còn phải dựng cho cùng pool 2–4 worker STA x64/x86 của chức năng chia. Một công việc hoặc thiếu helper vẫn dùng lõi tuần tự. Không thêm chế độ giao diện hoặc sửa KSD/thư viện chung.
- Giữ nguyên lõi chuẩn hóa/dựng RCB, lõi RBS, số hiệu/thép/native DIM và kiểm tra va chạm. Không truyền snapshot đã xác minh lỗi qua pipe để đọc lại. Worker nhận môi trường/ghi chú tường minh; NumberFormat giữ cả trạng thái chỉ đọc để không làm sai chữ ký snapshot.
- Nhận native theo thứ tự nguồn vào cache tạm, chỉ trả cả lô khi thành công; lỗi dầm, worker hoặc callback không nhận kết quả một phần. Progress ở caller; nhóm worker dùng lại bắt tay DLL, timeout, thử lại pipe và đóng tiến trình sở hữu.
- Kiểm chứng x64/x86, đối chiếu native và số đo 100 dầm tại [PROJECT_OPEN_WORKERS](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/PROJECT_OPEN_WORKERS.md>). Đọc JSON, snapshot hợp lệ và ghép/vẽ UI cuối còn đồng bộ; không cam kết tăng tốc cho mọi file nhỏ hoặc snapshot đã có.

## Dựng DIM bằng API dùng chung — 03/11/2026

- Mọi vị trí tạo DIM mới trong core dùng `KCS_DrawingObjectData.Add_DIM`, `Add_DIM_X` hoặc `Add_DIM_Y` của `kcs_drawingvisual`. Đã chuyển ba vị trí còn tự khởi tạo `cSTR_DrawingDIM`: DIM ngang bản vẽ dầm, DIM nhịp sơ đồ chọn thép và DIM tiết diện RBS. Không sửa thư viện chung.
- Caller chỉ chuẩn bị điểm đo, chân/phía DIM, tỷ lệ; sau lời gọi chung bổ sung style, hệ số quy đổi, chữ và metadata cần thiết. Giữ pipeline bố trí/kiểm tra hiện có; sao chép DIM nguồn khi ghép/cắt bản vẽ vẫn giữ dữ liệu nguồn. Thay API tạo đối tượng không chứng minh đã khắc phục bố trí DIM ngắn 50/100 trong ảnh phản hồi.
- Build Debug core/app/ODA đạt; 1.012 kiểm tra DIM gốc/đoạn chia và 193 kiểm tra trình bày đoạn chia đạt. Đã xem ảnh WPF `Tests/artifacts/dimension-origin/dim-original-split-standard-1-25.png`; chưa kiểm chứng DWG/KSD trực tiếp. Bộ ma trận RBS chưa đạt: 27 ca lỗi harness `TargetParameterCountException`, 126 ca báo va chạm; chưa xác định quan hệ với thay đổi này. Chi tiết tại `Assets/Error_RBS/Run_20261103_090540/results.json`.

## Tỷ lệ riêng từng không gian vẽ và tự chia lại — cập nhật 03/11/2026

- Bổ sung `Try_Scale_Spaces`: nhận tập khóa ID dầm/chỉ số vùng và một hệ số chung, kiểm tra toàn bộ khóa rồi gán đủ hệ số trước khi chia mỗi dầm một lần từ vùng chọn nhỏ nhất. Không nhận kết quả một phần nếu dầm sau lỗi. Main hỗ trợ Shift-click và quét chọn nhiều khung, vẽ viền từng khung và nhập hệ số chung.
- Kiểm chứng bổ sung chọn nhiều: 457 kiểm tra lõi và 137 kiểm tra Main đạt, gồm chọn qua các dầm, khóa lặp, lỗi sau khi xử lý dầm đầu không làm đổi snapshot/model, quét sau pan/zoom và Enter áp dụng chung. Ảnh WPF và giới hạn tại [MULTI_SPACE_SELECTION](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/MULTI_SPACE_SELECTION.md>); chưa thử DWG/KSD. Số lượng phía dưới là lịch sử trước bổ sung này.

- Ô bản chia nhập **Hệ số scale khung** như 1; 1.1; 1.2, chấp nhận dấu chấm/phẩy. Vùng vẽ = B/H 1:1 × tỷ lệ triển khai × hệ số, không nhân dồn: 297 × 210 × 25 × 1.1 = 8167,5 × 5775 mm. Tỷ lệ nội dung và DIM giữ nguyên; ô bản gốc vẫn nhập mẫu số tỷ lệ.
- Lưu `SplitSpaceFactors` Decimal, đọc tương thích `SplitSpaceScales` cũ qua adapter. Thao tác mới chuyển các khóa sang hệ số và xóa map cũ của đúng dầm đã chỉnh sau khi thành công. Hệ số giữ nguyên khi đổi tỷ lệ triển khai; giữ các khóa chưa có vùng tương ứng. Runtime giữ mẫu số hiệu lực Decimal để dùng cùng lõi chia/xuất, không làm tròn hệ số lẻ.
- Bổ sung kiểm chứng: core/app/ODA build Debug đạt, 360 kiểm tra lõi và 119 kiểm tra Main đạt. Ảnh thật: `kcs_rcb_app/Tests/artifacts/beam-scale-main/main-frame-factor-1.1.png`; chưa thử DWG trực tiếp. Các số lượng bên dưới là lịch sử trước đổi cách nhập.

- Đổi scale khung chọn rồi tự chia/xếp lại từ khung đó đến hết dầm trong Progress. Các khung trước giữ nguyên; các khung sau giữ scale riêng theo chỉ số, nhưng điểm chia, nội dung và số khung có thể đổi. Dùng lại bộ chia tại trục/tự do và bố trí mặt cắt hiện có; không scale thép/chữ/DIM hoặc đổi tỷ lệ bản gốc. Lỗi giữ bản chia và dữ liệu trước thao tác.
- `SplitSpaceFactors` lưu hệ số theo chỉ số khung từ 0; dựng lại và xuất CAD áp dụng cùng map. Trở về hệ số 1 xóa đúng override đang chọn; giữ cả khóa chưa có vùng tương ứng. Khung mới dùng hệ số 1 nếu không có override. Các hàng dầm được dịch theo bounds khi cần tránh chồng lấn; render không sửa model nguồn.
- Tách mẫu số khung chứa `SpaceScale` của phiên dựng khỏi tỷ lệ hình dầm. B/H vật lý không tự tăng theo tỷ lệ hình dọc. JSON thiết lập B/H/Scale cũ và giá trị K cũ giữ tương thích; dự án chưa có `SplitSpaceScales` dùng khung mặc định.
- Kiểm tra cập nhật 03/11: 300 ca chia lại/lưu/xuất/rollback và 108 ca Main đạt; 309 ca chia trục/tự do và 193 ca trình bày đạt. Ảnh WPF: `Tests/artifacts/space-scale`, Main: `kcs_rcb_app/Tests/artifacts/beam-scale-main/main-beam-scale.png`. Chưa kiểm chứng DWG/KSD trực tiếp. Kết quả ngày 02/11 bên dưới là lịch sử trước khi tự chia lại.
- Core/app/ODA build Debug đạt. 71 kiểm tra lõi, Main 112, trục/tự do 309, DIM/bố trí 193, phương pháp chia 15 và nhãn WPF 9.380 đạt. Bộ `Run-SplitDrawingTests.ps1` tổng còn dừng tại ca cũ `Part annotations render outside source clip with the same translation`; không ghi toàn bộ bộ đó là đạt. Không sửa thư viện chung/KSD, chưa kiểm chứng DWG native. Chi tiết tại `THUAT_TOAN_SAP_XEP_DAM.md`.

## Khắc phục 47 ca ghi chú chưa đạt, giữ dữ liệu và hình học thép — 01/11/2026

- Đã sửa lỗi chiều chân DIM khi đặt lại gốc đo, bỏ bước đẩy DIM gia cường dưới xuyên qua hàng gối/trục; giữ điểm đo, giá trị và cỡ chữ. Type3 tách hai cột DIM chiều cao/chênh bậc, tránh DIM gia cường nhịp bên cạnh; chữ cao độ tránh đường trục bằng kéo dài kệ, giữ chân block.
- I/M Type2–Type4 lấy thân vật lý sau khi bỏ móc hiển thị, nhận cả thân xiên. Ưu tiên khoảng hẹp và mảnh chưa ghi; mảnh nối lấn nhịp được ưu tiên ghi ở nhịp chứa phần thân dài nhất. Mỗi khoảng I riêng vẫn có ghi chú; không đổi thép/model. K/K3 đặt trước I/M để không bị ghi chú I chiếm hết chỗ.
- Không nhận bố trí tự động còn giao glyph; kiểm tra hai chiều giữa chữ/vòng và đường dẫn. Khi ký hiệu mặt cắt chặn một khoảng thân ngắn, dời chữ/vạch theo Y sau ghi chú, giữ X/trạm/số/cỡ chữ. Tái đo bounds với DIM và ký hiệu đã đặt.
- Ma trận gốc đã đạt 60/60 khi bật ghi chú; Main mở đủ 5 tầng × 12 dầm. Lưu bộ mới tại `kcs_rcb_app/DuLieuKiemTra/Bo_60_truong_hop_2026-11-01_Da_sua`; bộ gốc giữ nguyên. Đối chiếu SHA256 67 tệp đầu vào; từng `RenderedBars` đối chiếu chính xác với DLL trước sửa và giữa bật/tắt ghi chú. Không đổi tên, L, B/H, số lượng, số hiệu, đường kính, móc hoặc điểm thép.
- Hồi quy: 25 mẫu I/M đạt 669.582 kiểm tra; DIM 1.012; D1 8.950; envelope mặt cắt 846; DIM/bố trí đoạn chia 193; trục/chia tự do 309; Main chọn vùng/tỷ lệ/chia/lưu/rollback 93. Đã xem ảnh WPF thật của Type2 hai nhịp, Type3 ba nhịp và Main; không suy rộng sang DWG native chưa kiểm chứng.
- Core và app build Debug đạt; bản app bàn giao ở `kcs_rcb_app/bin/RCB60Fix/kcs_rcb_app.exe`, core DLL được đối chiếu SHA256. Không sửa KSD/thư viện chung và không thay phiên app người dùng đang mở.

## Chạy ma trận 60 ca và lưu dự án để xem — 01/11/2026

- Tách riêng theo xác nhận của người dùng: GC1=I+M, GC2=I+K, GC3=I+K3; 5 loại Default/Type1–Type4 × 1/2/3/5 nhịp × 3 nhóm = 60 ca, cả trên/dưới. B300/H700, tỷ lệ 25; L lần lượt 5000; 4000+6000; 4000+5500+4500; 3500+5000+4200+6000+3800 mm. Mốc gia cường lấy từ API chuẩn hiện có, không thay đầu vào để tránh lỗi.
- Kết quả thực tế: 13 PASS, 39 lỗi bố trí ghi chú chống phình, 6 lỗi không đủ chỗ ghi I dưới của Type3/Type4 nhiều nhịp, 2 ca GC1 một nhịp Type2/Type3 dựng được nhưng không qua phép kiểm tra thành phần I/M tại chân chỉ. Đây là các tình huống khác bộ 25 mẫu đồng nhịp 5000 trước; chưa sửa thuật toán sản phẩm trong lượt chạy ma trận này.
- Dữ liệu lưu tại `kcs_rcb_app/DuLieuKiemTra/Bo_60_truong_hop_2026-11-01`: dự án tổng, 5 dự án theo loại, 60 dự án đơn, CSV/JSON lỗi và thời gian, ảnh renderer. Có SHA256 của 60 đầu vào và DLL dùng kiểm tra. 60/60 hình học dựng được khi ẩn toàn bộ ghi chú; chế độ xem hình không được tính là PASS của kiểm tra có ghi chú.
- Bộ mở dự án của app đọc đủ 60 ca và Main WPF dựng đủ 5 tầng × 12 dầm khi tắt toàn bộ ghi chú. Tệp xem hình rút gọn tên thành 1N-M/1N-K/1N-K3… để phân biệt được trong cột Tên, giữ nguyên hình học; đầu vào gốc vẫn giữ tên đầy đủ. Main hiện dùng thiết lập đang có, chưa tự áp toàn bộ RenderSettings nhúng, nên hướng dẫn kèm dữ liệu nêu rõ cách bỏ chọn “Hiển thị toàn bộ ghi chú thanh thép” trước khi mở các ca đang lỗi.
- Runner `Tests/Run-RCB60Cases.ps1` lưu dữ liệu trước khi dựng, cập nhật kết quả từng ca, chạy tiếp khi một ca thất bại. Resume đọc trực tiếp 60 tệp đã lưu, kiểm tra manifest SHA256 và không sinh lại đầu vào. Chưa chạy thao tác tương tác/Undo/Redo/chia từng ca hoặc kiểm chứng DWG trong ma trận này; không coi ảnh hình học là kiểm chứng bố trí ghi chú.

## Gộp ghi chú I/M theo phần thân chung — 01/11/2026

- Dùng chung bộ chia phạm vi thân thép của K/K3: phần có I+M ghi một cụm hai hàng, phần chỉ I hoặc M ghi riêng. Áp dụng trên/dưới cho Default và Type1–Type4; thay ghi M tại đầu móc bằng ghi trên thân, giữ riêng số hiệu/quy cách và nguyên hình học thép.
- Giữ phần dư I riêng ngay cả khi cùng mảnh đã xuất hiện trong cụm gộp. Kéo/đảo chiều và lưu vị trí nhận cả cụm I/M; kiểm tra đúng thành phần tại vị trí kéo. Khóa vị trí cũ được giữ trong dữ liệu, không tự chuyển sang phạm vi mới.
- Kiểm tra DIM theo primitive thật và từng cạnh đường dẫn, ký hiệu mặt cắt theo envelope cụm. DIM gia cường dưới giữ trong thân; dời riêng chữ/vạch mặt cắt nếu cần, giữ trạm và hình thép. Chi tiết quy tắc và giới hạn: `THUAT_TOAN_BO_TRI_GHI_CHU_RCB.md`.
- 25 mẫu tích hợp, hai lớp, 1/2/3/5 nhịp và các biến thể Type4 đạt 547.562 kiểm tra; D1 I/M đạt 8.950, envelope K/K3 đạt 846, bố trí/DIM đoạn chia đạt 193. Có ảnh từ renderer WPF thật trong `Tests/artifacts/im-notes/final-check`; không sửa thư viện chung hoặc KSD.
- Main/DLL mới đạt 93 kiểm tra, Designer đạt 325.934 assertion. Core/ODA build Debug đạt; app build tại `kcs_rcb_app/bin/IMNotesReview`, DLL core đã đối chiếu SHA256 với bản core kiểm chứng. Phiên Debug đang mở chưa được thay.

## Khôi phục tab gốc trong Designer — 01/11/2026

- Bỏ thanh tab xanh lá nhạt tùy biến; geometryTabControl dùng lại giao diện TabControl gốc. Gỡ resource/style tham chiếu và xóa tệp theme RCB không còn nơi sử dụng khỏi project.
- Giữ sáu tab Chỉnh sửa nhịp, Cốt đai, Bản sàn, Dầm phụ và trụ, Chỉnh sửa gối, Tên trục cùng nội dung, tên control và handler. Không đổi dữ liệu hoặc nghiệp vụ.
- Core/RCB/ODA build Debug đạt; còn cảnh báo tham chiếu/lambda chung hiện hữu. Không sửa theme hoặc thư viện dùng chung.

## Vùng nền preview cho đoạn chia — 31/10/2026

- Đoạn chia giữ riêng vùng nền dầm/cột trong Source để palette Revit có thể tô và hatch giống bản gốc. Adapter tạm tô bản sao vùng để renderer clip hiện có cắt đúng biên, rồi trả polygon không tô/không nét, không cho chọn, is_NotForCAD.
- NativeDrawing, bounds bố trí, giá trị DIM và model không đổi; vùng nền không xuất CAD. Không tự hiển thị hatch ở Light/Dark. App dựng hatch riêng trong palette Revit, giữ ký hiệu trắng.
- Core/RCB/ODA build Debug đạt; 297 kiểm tra chia, 193 DIM/bố trí và 64 palette/hatch đạt; đã xem ảnh đoạn chia WPF thật tại kcs_rcb_app/Tests/artifacts/revit-palette/revit-concrete-hatch-split.png.


## Vùng nền cột cho palette preview — 31/10/2026

- Renderer cột/gối bổ sung polygon trên đúng Region có sẵn, không nét, không tô ở nguồn, không cho chọn và đánh dấu is_NotForCAD. Palette Revit tại app tô xám vùng này, cùng màu nền dầm; Light/Dark không tự tô.
- Không đổi hình học cột, DIM hoặc model. Core/RCB/ODA build Debug đạt; kiểm tra palette app xác nhận đủ 5 cột, nguồn không đổi và glyph số thép/tên trục trắng. Không sửa thư viện dùng chung hoặc KSD.


## Dữ liệu lựa chọn màu preview — 31/10/2026

- Misc.PreviewColorScheme lưu lựa chọn Light, Revit hoặc Dark trong cấu hình ứng dụng; mặc định rỗng để ứng dụng tiếp nhận cờ UseDarkTheme từ dữ liệu cũ. Thiết lập neo sao chép toàn bộ Misc nên giữ trường này khi đọc/lưu các tùy chọn khác.
- Ba RadioButton và palette trình bày thuộc kcs_rcb_app, đi vào editor core qua callback clsRCB_EditorTheme hiện có; không đổi màu model hoặc dữ liệu CAD trong core.

## Chọn cách chia tại trục hoặc tự do — 31/10/2026

- SplitSettings.Method lưu cùng cấu hình ứng dụng: At_Axis (0) là Tại trục định vị, Free (1) là Tự do. Cấu hình chưa có trường này mặc định tại trục, giữ hành vi lượt triển khai trước.
- Tự do gọi lại nguyên Try_Plan cũ, gồm kiểm tra chiều dài thép 200 mm và bề rộng chữ DIM; có thể ngắt giữa nhịp. Hai cách cùng dùng bộ dựng đoạn, kiểm tra bounds và xếp vùng/mặt cắt, không sao chép thuật toán.
- Form Thiết lập chia dầm có hai checkbox Cách chia chọn loại trừ nhau; Hoàn thành nhận lựa chọn và lưu qua cơ chế cấu hình hiện có, mở lại khôi phục lựa chọn cuối. Hủy không thay cấu hình. Main và adapter xuất chia đều truyền lựa chọn vào lõi; cả hai cách chia áp dụng đúng phạm vi, không sửa dầm ngoài phạm vi.
- Core/RCB/ODA build Debug đạt; 117 kiểm tra chia tại trục/tự do, 13 kiểm tra form/cấu hình và 193 kiểm tra DIM/bố trí đạt. Đã xem ảnh form WPF thật tại kcs_rcb_app/Tests/artifacts/split-method/split-method-settings.png. Chưa thử chèn DWG native.


## Tự chọn trục chia dầm — 31/10/2026

- Lệnh Chia dầm tự chọn các trục định vị ở giữa dầm để ngắt, ưu tiên số đoạn ít nhất vừa khung. Giữ hai đầu dầm đầy đủ; dầm đã vừa khung giữ nguyên một đoạn. Chưa thêm giao diện chọn/sửa trục.
- Dựng thử bằng renderer và bộ bố trí hiện có, đo toàn bộ hình, chữ, DIM, tên, nét ngắt và bounds nới 100 mm; giữ tỷ lệ hiện hành, giá trị DIM và dữ liệu model. Đoạn không vừa khung hoặc bố cục không hợp lệ bị từ chối; không chuyển sang ngắt giữa nhịp.
- Main dùng phạm vi hiện có: toàn tầng chia cả tầng; phạm vi chọn chỉ chia lại các dầm được chọn. Không căn lại hàng hoặc sửa bản chụp các dầm ngoài phạm vi, kể cả khi thêm dầm có bản gốc dài hơn. Các vùng của dầm đang chia vẫn theo bộ xếp mặt đứng/mặt cắt hiện hành.
- Core/RCB/ODA build Debug đạt; 100 kiểm tra tự chia tại trục và 193 kiểm tra DIM/bố trí đạt. Đã xem ảnh renderer WPF thật ở tỷ lệ 1/20 và 1/30 tại Tests/artifacts/split-axis. Bộ SplitDrawing cũ còn thất bại tại fixture khung hẹp có lề cũ, vì trước đây được phép ngắt giữa nhịp; không coi bộ đó là đã đạt theo quy tắc mới. Chưa kiểm chứng thao tác chèn DWG native.


## Điểm đo DIM dưới theo đáy gối thực — 31/10/2026

- Bản gốc lấy gốc đo 150–150 theo đáy thực từng gối. Đoạn chia giữ gốc đo gối; hàng đai/trục chiếu theo đáy gối trong đoạn, hoặc đáy dầm khi không có gối. Thu gọn/tách tầng chỉ đổi `dim_foot` và dịch ghi chú sở hữu, không kéo điểm đo theo hàng. Giữ DIM thật, X, giá trị toàn phần (kể cả 1250 bị cắt), hệ số đo, số lượng/đường kính/bước đai và dữ liệu nguồn.
- DIM ngang trên/dưới cùng dùng DIM style hiện có theo tỷ lệ, để native lấy cùng khoảng hở nét gióng; không thêm tham số hoặc giả khe bằng dịch điểm đo. Kiểm tra cuối vẫn bao phủ cả chân DIM; không bố trí được thì trả lỗi, không trả hình dở.
- Core/RCB/ODA build Debug đạt; 967 kiểm tra riêng, 405 trục, 193 DIM/bố trí, 1.129 chia/bố trí/render và 113 polyline thép đạt. Đã xem ảnh WPF thật ở `Tests/artifacts/dimension-origin`; WPF không đọc khoảng hở native của DIM style, chưa xác minh khe hở trên DWG. Không sửa/thay DLL KSD hoặc thư viện chung. Chi tiết và giới hạn tại `THUAT_TOAN_SAP_XEP_DAM.md`.

## Neo dưới tránh chồng neo trên tại gối — 31/10/2026

- Luồng dầm đầy đủ giữ toàn bộ neo thép trên; khi móc đứng dưới chồng sau offset/làm tròn, lùi riêng điểm bẻ và mũi móc dưới vào trong từng A_BV, tính lại chiều dài neo bằng công thức hiện có rồi kiểm tra lại kết quả cuối. Cùng X nhưng không giao khoảng cao độ vẫn giữ vị trí; không tịnh tiến thân hoặc thay node nguồn.
- Mỗi lần thử bắt đầu từ đường chưa làm tròn để không cộng lặp phần bù. Dùng cùng hình học cuối cho đường thép, chiều dài gia công, đánh số và CTK; bỏ cạnh mũi móc M chỉ để hiển thị khi kiểm tra. Giữ neo nhập tay; neo bị khóa hoặc gối không đủ làn trả lỗi, không nhận kết quả dựng dở. Mốc cố định tại gối vẫn được dùng neo tự động mà không đổi StationOrigin/Distance.
- Sửa đúng phép gán dY2 → dY3 ở nhánh móc K3 đầu phải trong `RCB Net/molDraw.vb` của nguồn cũ; build Debug bản cũ đạt và 24 kiểm tra thực thi vòng thu móc nguồn đạt. Không thay các công thức/nhánh khác của bản cũ.
- Core/RCB/ODA build Debug đạt. 475 kiểm tra riêng neo, 136 thống kê và 207 cấp số đạt; đã xem ảnh WPF thật hai tỷ lệ. Tái hiện và sửa cả chồng phát sinh sau làm tròn lẫn cộng dồn phần bù ở đầu không dịch. Chưa thử DWG native; chi tiết hình học, phạm vi và ảnh tại `THUAT_TOAN_NEO_THEP_TAI_GOI.md`.

## Vòng tên trục sát DIM cuối — 31/10/2026

- Bản gốc và đoạn chia cùng dùng `clsRCB_AxisLayout.Try_Place`: đặt vòng/tên dưới nét và glyph DIM/ghi chú thực, khe tối thiểu 0,1 mm giấy theo tỷ lệ; đuôi trục ngắn và dừng trước mép nét vòng, không xuyên vòng/chữ. Giữ X, Z, đầu trên, bán kính, nội dung/font/tỷ lệ, thứ tự và metadata; không đổi giá trị hoặc điểm đo DIM.
- Đo lại sau dịch, kiểm tra giao nét và chỉ nhận bản sao trục hợp lệ; lỗi trả `msg_error`, không đổi nguồn hoặc trả kết quả dựng dở. Bố trí lặp không cộng dồn sai số. Không thêm tham số giao diện, sửa thư viện chung hoặc thay tệp KSD.
- Core/RCB/ODA build Debug đạt; 405 kiểm tra riêng, 193 DIM, 1.101 chia/bố trí và 113 polyline thép đạt. Đã xem ảnh thật của bản gốc và đoạn chia tại `Tests/artifacts/axis-layout`. Kiểm chứng WPF và payload đối tượng; chưa thử DWG native, bản vẽ cũ không tự đổi. Chi tiết tại `THUAT_TOAN_SAP_XEP_DAM.md`.

## Áp dụng lại thiết lập cốt thép — 31/10/2026

- Mỗi `cSTR_Beam_Bar_Node` lưu nguồn `StationOrigin` gồm Unknown, Manual, AutoLeft và AutoRight. `clsRCB_BarSelection.Try_Apply_Standard_Stations` chỉ tính lại vai trò tự động đã lưu bằng cùng phép tính thông thủy/hệ số/làm tròn hiện có. Không đoán nguồn gốc theo tọa độ và không reset phiên bản chuyển dữ liệu.
- Mốc chỉnh tay giữ nguyên kể cả trùng mốc chuẩn, hoặc sau nhiều lượt đổi thiết lập rồi quay lại. Dữ liệu cũ thiếu metadata mặc định Unknown, không tự nâng cấp bằng nhận diện L/n; clone, mở dự án và Undo/Redo cũng giữ tọa độ đã lưu. Giữ breakpoint, neo tay, thép chủ và thanh chỉnh mảnh; đầu/cuối đảo hoặc trùng trả lỗi qua `msg_error` và không ghi dở.
- Điểm L/n được gắn vai trò trái/phải khi sinh làn chọn; Designer truyền đúng điểm đã chọn vào `Try_Create_Station_Node`, không chỉ truyền X. Mốc riêng mặc định Manual; breakpoint trùng điểm chuẩn được ưu tiên giữ cố định. Khi gộp điểm trùng, giữ nguồn của nhãn đang hiển thị đầu tiên. Nối thanh giữ nguồn của hai đầu ngoài và không xóa mốc nối thủ công/Unknown; adapter legacy, sao chép và lưu JSON giữ metadata.
- `vRCB_AnchorSettings` giữ các tùy chọn hiển thị không có ô nhập khi đọc lại; số thập phân dùng dấu chấm/phẩy theo quy ước nhập số RCB, không hiểu nhầm dấu thập phân là phân nhóm nghìn và không cắt bớt độ chính xác Decimal khi mở/lưu form.
- 198 kiểm tra `Tests/Run-StandardStationsTests.ps1` đạt, gồm sáu hệ số, nguồn điểm chọn/factory, dữ liệu cũ, nguồn trùng tọa độ, quay lại nhiều thiết lập, lưu/mở nhiều lần cùng tệp phiên Designer, clone và Undo/Redo. Renderer WPF thật ở tỷ lệ 1/20 và 1/25 xác nhận thanh tự động đổi 2300 → 2800 mm với điểm đầu/cuối 1100/3900 mm, thanh có mốc chỉnh tay vẫn 2300 mm; DIM tổng 5000, số lượng, đường kính và model nguồn giữ nguyên. Ảnh thật tại `Tests/artifacts/standard-stations/run-ac63fafb15534ffab3bd8eab409ab514/standard-stations-manual-auto-1-20.png` và `standard-stations-manual-auto-1-25.png`. Luồng đối chiếu/lưu/preview của Main được mô tả tại `kcs_rcb_app/TONG_HOP_CHUC_NANG.md`; không sửa KSD hoặc thư viện chung, chưa thao tác DWG native trong lượt sửa này.

## Bố cục Thiết lập cốt thép — 31/10/2026

- `vRCB_AnchorSettings` dùng danh mục dọc bên trái, tiêu đề và nội dung nhóm bên phải. Giữ đủ sáu nhóm và chỉ số chọn ban đầu của API cũ, gồm chỉ số 3 cho Các thông số khác; chỉ đổi thứ tự hiển thị danh mục. Dùng trực tiếp style KCS có sẵn, không tạo Style/ControlTemplate hoặc sửa thư viện chung.
- Trang Các thông số khác chia bốn nhóm: Tỷ lệ và mặt cắt, Ghi chú cốt thép đai, Tên cấu kiện, Tên mặt cắt. Nhãn dài xuống dòng, ô nhập số rộng 100, nút Hoàn thành/Hủy bỏ ở góc dưới phải. Các nhóm khác giữ trường nhập và handler, nhãn tự xuống dòng và khung tự co theo nội dung; nội dung dài có cuộn.
- Mặc định 1080 × 640 DIP, tối thiểu 960 × 580; tiếp tục dùng cơ chế nhớ kích thước riêng hiện có. Giữ nguyên tên control nghiệp vụ, GroupName, sự kiện, binding bật/tắt, tooltip và xử lý nhận/hủy; không sửa cấu hình nguồn khi chỉ mở/chuyển nhóm hoặc hủy.
- Core/RCB/ODA build Debug đạt. Đã mở WPF thật, chuyển đủ sáu nhóm ở hai kích thước, kiểm tra nút Hủy/Hoàn thành và giá trị St/Sb/vị trí tên mặt cắt sau nhận. 12 ảnh thật tại `Tests/artifacts/anchor-settings-layout`, gồm `tabMisc-1080.png`. Không sửa KSD, không thay DLL hoặc thử host KSD native. Build bỏ sao chép XML tài liệu của reference vì tệp XML đầu ra chung đang thiếu; không bỏ qua biên dịch hoặc sửa project chung.

## Tạm ngừng thống kê trong đầu ra KSD — 31/10/2026

- Adapter `kcs_rcb_oda` tạm ngừng thu/xuất CTK và loại bảng khỏi hình mới, giữ hình dầm cùng liên kết cập nhật. Bảng CTK cũ được bỏ qua khi cập nhật hình nên không bị xóa hoặc đổi metadata. Không sửa renderer/model core, KSD hoặc thư viện chung; chi tiết và kiểm chứng tại `kcs_rcb_oda/TONG_HOP_CHUC_NANG.md` và `THUAT_TOAN_TIM_DAM_CAP_NHAT.md`.

## Giữ polyline thép khi xuất đoạn chia — 31/10/2026

- `clsRCB_RebarPolyline` chuyển đường thép/đai sang polyline CAD và cắt trực tiếp LINE/ARC theo biên đoạn. Giữ móc đầu thanh gốc, cung uốn bằng bulge, hướng cung, chiều rộng nét và metadata; không chuyển thép thành Polygon/HATCH hoặc thêm móc/cạnh đóng ở biên cắt.
- Áp dụng cho thanh Rebar, đai kín, đai C, nét STEEL/STIRRUP và polyline có sẵn. Các mảnh không liên tục được tách riêng; không sửa dữ liệu nguồn. Bản sao preview WPF lấy mẫu cung với sai số dây cung tối đa 0,05 mm; dữ liệu CAD vẫn là cung tròn.
- Kiểm chứng: 113 kiểm tra riêng hình học/metadata và xuất dầm 20 m, 193 kiểm tra DIM/bố trí chiều cao và 1.100 kiểm tra chia/bố trí/render đạt; đã xem ảnh từ renderer WPF thật. Core/RCB/ODA build Debug đạt. Không sửa thư viện chung hoặc KSD, không thay DLL trong KSD; chưa kiểm chứng entity trong DWG native. Cần nạp core mới trước lượt xuất tiếp theo; các HATCH đã vẽ không tự đổi thành polyline.

## Bản xem thống kê gọn trên Main — 30/10/2026

- Dùng cùng lõi CTK để dựng bảng xem từ bản sao các dòng đã lưu: bỏ dòng tiêu đề và toàn bộ cột tên/số lượng cấu kiện, giữ một hàng tên cột chung, các giá trị thống kê và hình thanh. Không thu lại cốt thép hoặc sửa cache dự án.
- Overload Try_Combine_Schedules nhận thiết lập dành cho Main; chữ ký bốn đối số và các caller xuất/sheet vẫn dựng bảng đầy đủ tên cấu kiện, tiêu đề như trước.
- Build core/app Debug đạt; 134 kiểm tra lõi thống kê và 38 kiểm tra Main đạt, gồm dữ liệu cache không đổi và bảng xuất còn đủ tên/tiêu đề sau khi xem bản gọn.

## Xuất thống kê RCB sang KSD qua tệp CTK — 30/10/2026

- Xuất từ Main, nhập dự án và Designer dùng luồng IFDE: thu các dòng `cSTR_CTK_Info`, ghi tệp trao đổi `CTK Export.txt` qua dịch vụ xuất CTK hiện có, nạp danh sách tạm rồi gọi `Draw_CTK` của host. Bảng primitive chỉ phục vụ preview/sheet WPF, được loại khỏi dữ liệu hình dầm gửi KSD.
- Mỗi dầm có header tên/SL cấu kiện riêng; dòng thanh giữ nguyên Type, số hiệu, đường kính, L1…L7/M/R/D/H và SL/CK. Không nhân số thanh với SL cấu kiện trước khi ghi. Type 0/chưa khớp mẫu bị từ chối trước khi vẽ, không đổi thành thanh thẳng theo tổng dài.
- Bảng chuẩn đặt bên trái dầm, khe 10 × tỷ lệ thống kê, giữ bố trí Draw_CTK hiện có. Lấy handle mới sau Draw_CTK và gắn cùng liên kết Project/Floor/Beam/Instance để cập nhật thay cả bảng cũ. Cần host có `KCS_Interface_ODAEditingHost`; không sửa thư viện chung hoặc KSD.
- Khôi phục danh sách CTK đang mở/ẩn và cấu hình sau thao tác. Lỗi CTK khôi phục tệp trước và dọn các handle hình/bảng đã nhận; nếu host không trả snapshot/handle sau lỗi thì phải kiểm tra DWG, không bảo đảm rollback đối tượng không xác định. Tệp trao đổi CTK là đầu ra tích hợp, không phải cấu hình ứng dụng.
- Kiểm chứng: core/RCB/ODA build Debug đạt; 2.254 kiểm tra chia/xuất/contract CTK, 119 cập nhật ba layout/IPC, 134 thu thống kê và 100 hồi quy CTK RBS đạt. Có ca SL cấu kiện 3, dữ liệu thanh không nhân lại, Type 0, thiếu editing, lỗi Draw_CTK và phục hồi tệp/handle. Host được mô phỏng; chưa kiểm chứng bảng CTK native trong DWG thật.

## Chia dầm: DIM thật và thu gọn chiều cao — 30/10/2026

- Mỗi đoạn giữ dữ liệu DIM thật riêng với giá trị gốc; preview mới khai triển qua renderer chung. Xuất sang KSD giữ DIM của bản gốc, các đoạn và mặt cắt, không bung toàn bản vẽ thành LINE/TEXT.
- DIM vùng đai giao đường chia giữ nguyên giá trị, số hiệu và ghi chú đầy đủ trên hai đoạn liên quan. Cụm vòng/chữ được sao chép nguyên và căn theo phần DIM đang thấy; không tính lại số lượng theo đoạn.
- Bố trí lại hàng DIM dưới → trục/tên theo bounds thực của từng đoạn; đoạn thấp không giữ khoảng trắng của đoạn sâu. Đo lại bounds rồi nới 100 mm mỗi cạnh một lần trước xếp mặt cắt/làm đều khung trong từng vùng; giữ B/H, tỷ lệ và dữ liệu gốc. DIM ngắn có chữ giao DIM khác được tách tầng; bố cục không hợp lệ trả lỗi, không xuất kết quả dựng dở.
- Có kiểm tra nét/glyph và giữ DIM cha khi xét va chạm; kiểm tra contract chưa chứng minh thao tác DIM trong KSD trên bản vẽ DWG thật. Chi tiết tại `THUAT_TOAN_SAP_XEP_DAM.md`.
- Core/RCB/ODA build Debug thành công; 193 kiểm tra riêng, 1.100 kiểm tra chia/bố trí/render và 1.125 kiểm tra xuất/liên kết đạt. Đã xem ảnh renderer thật `Tests/artifacts/split-presentation/split-height-native-dim.png`; chưa thử chọn/chỉnh DIM trong KSD native.

## TextBox và nhập phép tính bằng Enter

- Đã bỏ năm ctrTextblock tại ucRCB_NhanThep, thay bằng TextBox thường cho L1/L2/L3/H1/H2. Enter kiểm tra và nhận profile đúng một lần; Escape phục hồi riêng ô đang sửa, lỗi hình học giữ profile đã nhận. Không còn dùng control hiển thị/nhập ẩn hoặc sự kiện ShowValue cũ trong mã giao diện.
- clsRCB_NumericInput đánh dấu rõ ô/cột số và dùng trực tiếp clsRCB_EditService.Try_Calculate_Length, không thêm bộ tính khác. Nhận +, -, *, /, ngoặc và số thập phân chấm/phẩy. Tính trước handler PreviewKeyDown của form để luồng áp dụng/preview hiện có đọc kết quả số; không tự kích nút mặc định để hoàn thành/lưu form.
- Rà soát core, kcs_rcb_app và kcs_rcb_oda: 103 TextBox số và 7 cột số chỉnh sửa trong DataGrid được hỗ trợ. Tên dầm/tầng/trục, ghi chú, chuỗi thép 3D18/D8a150 và chuỗi sơ đồ giữ cách nhập riêng, không tính theo nội dung có vẻ là số. Cao độ hỗn hợp giữ nhãn chữ; biểu thức số vẫn tính được. Danh sách chiều dài bổ sung tính từng mục, dùng dấu phân cách hiện có.
- Lỗi cú pháp, chia cho 0 hoặc tràn số giữ nguyên nội dung ô/binding; không làm tròn để né kiểm tra số lượng nguyên hoặc giới hạn nghiệp vụ. Kết quả của ô có binding dùng culture của binding/Language, tránh hiểu dấu phẩy thập phân thành hàng nghìn. Ô chỉ đọc hoặc bị khóa không được tính.
- Kiểm chứng bằng Tests/Run-NumericInputTests.ps1: 203 kiểm tra tính toán, culture vi-VN/en-US, tuyến phím, nút mặc định, binding, ô bảng, profile và đối chiếu toàn bộ XAML đạt. Đã xem ảnh WPF thật của ô nhấn dầm sau Enter; 46 kiểm tra chỉnh ghi chú RBS và bố cục Main ở bốn kích thước đạt. Core/app/ODA build Debug thành công; chưa kiểm thử thao tác trong KSD native.

## Bảng thông tin thanh thép

- Bố cục bảng ucRCB_BarEditor: nhãn Đầu thanh/Cuối thanh và ô chọn Tự động tính neo, cắt thép nằm cùng một hàng, căn giữa theo chiều dọc; các ô L1/L2 giữ nguyên chức năng.

## Hoàn thiện nhận diện và kiểm chứng trên dầm D1 thực tế — 30/10/2026

- Nhận diện 27 Type đường thẳng/gãy, bổ sung mẫu cạnh lặp và lấy kích thước cộng dồn của TK_45/TK_46. Khi không khớp hệ trục gốc, thử hệ trục theo cạnh bằng API góc/đổi tọa độ dùng chung; không sửa hình học để ép khớp. Cấp số và thống kê dùng chung adapter lấy đường thanh thực, bỏ đúng mũi minh họa có cờ và nhận Fi/N riêng của từng mảnh.
- Khóa hình học độc lập Type/tag của cách đặt block, bất biến theo xoay/đảo đầu/phản chiếu; góc có độ chính xác mịn hơn dung sai nhận diện. Gộp mảnh cùng hình xoay mà không tách số do hướng đặt, vẫn giữ riêng U/Z hoặc thanh khác góc. Các dữ liệu CTK chuyên biệt không có đường nguồn giữ quy tắc so toàn bộ kích thước.
- Đã đọc `D:\Zalo\DuAnDam.json` từ trạng thái dự án gần nhất: Sàn tầng, D1 bốn nhịp, 8 mảnh dọc thành 5 nhóm (TK_9/TK_2) và 112 đai TK_14. Kiểm tra riêng phiên `DesignerODA.json` lưu gần nhất: 8 mảnh thành 7 nhóm TK_9 và 112 đai TK_14. Không đồng nhất hai nguồn vì dữ liệu thép đã thay đổi giữa các lần lưu.
- Bộ `Tests/Run-ActualRebarTests.ps1` đối chiếu từng chiều dài cạnh/góc, tag, chiều dài cắt, block, số lượng nhóm và bảo toàn tệp/model. JSON báo cáo tách chiều dài vật lý/CTK với chiều dài bảng có cộng nối chồng theo cấu hình cũ. Ảnh DrawingVisual thật của hai nguồn nằm tại `Tests/artifacts/actual-rebar`; chi tiết ở `CTK/README.md`.
- Kiểm chứng cuối: 2.975 kiểm tra hình dạng, 207 kiểm tra cấp số chung, 114 kiểm tra thống kê, 128 kiểm tra dự án/phiên Designer thực tế, 1.037 kiểm tra chia/bố trí/render và 18 kiểm tra giao diện thống kê đều đạt. Đã xem ảnh bảng hai nguồn thực tế và ba ảnh so sánh 30 đường với block TK. Core/RCB/ODA build Debug thành công, core DLL ở ba đầu ra cùng SHA-256; còn cảnh báo thư viện có sẵn.

## Nhận diện dạng thép thống kê theo góc và hướng gập — 30/10/2026

- Thay cách gán Type theo số đoạn bằng lõi `CTK.clsCTK_Shape`, đối chiếu cách giữ thân/neo và các Type dầm xiên/mái trong `RCB Net/molDraw.vb`. Cấp số và thống kê dùng cùng lõi; không sửa thư viện chung hoặc model dự án nguồn.
- Xét từng hướng cạnh và góc gập, phân biệt U/Z, neo vuông/xiên, neo nằm trước/sau đoạn xiên, thân đổi cao độ và mái. Điền từng L theo vai trò trong block, không đổi neo/thân chỉ vì neo dài hơn. Mẫu có tag dùng lặp phải khớp chiều dài thực trước làm tròn và điều kiện góc đối xứng; không ép thanh khác hình vào mẫu đối xứng.
- Nhận 27 Type đường thẳng/gãy đã đối chiếu mẫu TK; đai/móc tròn và chín mẫu đơn giản giữ bộ thu chuyên biệt hiện có. Hình chưa khớp danh mục giữ đường thực Type 0, co đồng dạng để không đổi góc. Gộp số lượng phải khớp cả hình học, không nhập các thanh chỉ cùng số hiệu/tổng dài; đảo đầu/phản chiếu hợp lệ vẫn dùng chung số.
- Chi tiết nhận diện và giới hạn ở `CTK/README.md`. Kiểm tra góc, tag, block, cấp số/gộp dòng và ảnh so sánh đường thực–TK tại `Tests/Run-RebarShapeTests.ps1`.
- Đạt 1.878 kiểm tra nhận diện/cấp số/gộp dòng, 113 kiểm tra thống kê, 1.037 kiểm tra chia/bố trí/render và 18 kiểm tra giao diện thống kê. Đã xem ảnh đối chiếu 24 đường thực với TK và ảnh hình tự do từ renderer DrawingVisual thật. Core/RCB/ODA build Debug thành công, DLL core ở ba đầu ra cùng SHA-256; còn cảnh báo tham chiếu tương đối và lambda có sẵn trong thư viện chung.

## Thống kê trong DrawingVisual riêng của Main — 30/10/2026

- Main dùng icon bảng ở thanh công cụ trái để bật/tắt vùng DrawingVisual góc trên bên phải; không có ô tích hoặc điều khiển thống kê ở thanh dưới. Bật thì icon đỏ và dựng/fit dữ liệu hiện hành; tắt hoặc Esc để ẩn, trả icon về trắng. Không thêm thiết lập lưu mới; core nhận diện/thu/gộp bảng giữ nguyên.
- Chọn tầng hiển thị toàn bộ dầm RCB của tầng, gộp các nhóm dầm liên tiếp theo thứ tự danh sách và chỉ một header. Chọn dầm hiển thị riêng dầm đó; nhận cả bấm lại dòng đang được chọn mặc định và chọn lại tầng hiện tại. Với nhiều dòng chọn, dùng dầm đang hoạt động. Phạm vi này độc lập với canvas bản chia toàn tầng đang giữ.
- `clsRCB_RebarSchedule.Try_Render_Floor` dùng cùng lõi thu/vẽ CTK từng dầm và trả một bảng độc lập; tầng tạm một dầm dùng cùng API. Nối đúng đáy nhóm trước với đầu nhóm sau, không lặp header hoặc chèn khoảng hở. Rỗng trả bảng rỗng; lỗi không trả bảng dở hoặc giữ thống kê của lựa chọn cũ.
- Bỏ ghép thống kê khỏi `clsRCB_PreviewRenderer`: canvas Main, fit/zoom và nguồn bản gốc truyền khi chia không chứa bảng. API sheet/CAD đầy đủ vẫn giữ hành vi trước đó. DrawingVisual thống kê có pan/zoom riêng, fit toàn bảng khi nhận dữ liệu hoặc đổi kích thước; chuột giữa hai lần trong vùng thống kê không fit canvas chính.
- Giữ hình thanh, số liệu và màu nguồn của CTK. Không sửa model dự án, thư viện chung hoặc tệp cấu hình. Bản ghi chỉ có mặt cắt RBS chưa có bộ thu thanh dọc thống kê: báo thiếu dữ liệu và xóa bảng cũ, không tự suy đoán số liệu hoặc âm thầm bỏ dầm khi gộp.
- Kiểm tra đạt 113 trường hợp thống kê và 18 trường hợp giao diện Main; đã xem ảnh ở kích thước 1400×900 và 800×600. Bộ kiểm tra bố cục Main hiện có vẫn đạt tại 680×520, 700×760, 900×760 và 1100×760. Core/RCB/ODA build Debug thành công; còn cảnh báo tham chiếu tương đối và lambda có sẵn trong thư viện chung.

## Hình thanh CTK theo block DWG trên DrawingVisual — 30/10/2026

- Đã giữ màu gốc cho 68 block TK_*: thép cyan, chữ kích thước vàng, nét DIM đỏ/vàng theo entity và layer trong DWG. Bộ mẫu nhúng lưu ACI khai báo/hiệu lực và tên layer; màu ByLayer được tra từ bảng layer nguồn, không lấy palette máy chạy. Giữ layer trình bày CTK nên đổi theme Main không đổi màu thép mẫu. Không sửa thư viện chung. Kiểm tra đối chiếu màu cả 612 primitive và ảnh raster đạt, cùng toàn bộ kiểm tra hình học/chữ: 16.725 kiểm tra; 101 kiểm tra thống kê đạt.
- Thư mục `CTK` chứa `clsCTK_Render`, bộ mẫu `TK_Shapes.json` nhúng trong DLL, script trích mẫu và kiểm tra đối chiếu DXF. API `CTK.clsCTK_Render.Try_Render` nhận `cSTR_CTK_Info`, gốc block và tỷ lệ; `Try_Render_Block` chọn block TK_* tường minh. Không phụ thuộc AutoCAD/DWG/DXF lúc chạy.
- Nhúng đủ 68 block TK_0…TK_67 từ `C:\KetcauSoft\Com\KCS_STYLE_ORG.dwg`, gồm 612 primitive hình/chữ và 61 cung. Hình thanh giữ tọa độ mẫu, móc, điểm căn và góc xoay kích thước; chữ Arial, chiều cao/hệ số rộng và căn trái/phải/giữa theo DWG. Các tag L1…L7/M/R/D/H nhận số liệu thực; BUOC lấy L1, SV lấy SL của thép xoắn. Không kéo giãn hình minh họa theo giá trị kích thước.
- Cung và bulge chuyển thành polyline với dung sai dây cung tối đa 0,0001 đơn vị mẫu trước khi nhân tỷ lệ vì DrawingVisual chung không có primitive cung riêng. Giữ hai đầu cung; không sửa thư viện dùng chung.
- Bảng thống kê dùng renderer CTK cho các dạng chuẩn, lấy chiều cao dòng 9/18 từ mẫu và căn lại biên cột theo DWG: 0/15/25/85,5/98/120/132,5/145/167/189. Type 0 với đường profile tự do vẫn dùng hình vật lý vì TK_1 là ô trống trong nguồn. Header và dòng tổng hợp giữ cách dựng của bảng hiện có; lượt này chỉ thay hình thanh và căn cột tương ứng.
- Đối chiếu đủ 68 block trực tiếp với DXF gốc: 14.887 kiểm tra nét, tọa độ attribute, số liệu, góc/căn chữ, cung, tỷ lệ, cache và lỗi đạt; 101 kiểm tra bảng thống kê đạt. Đã xem ảnh toàn bộ mẫu và bảng tích hợp. Core/RCB/ODA build Debug thành công, DLL core ba đầu ra cùng SHA-256; còn các cảnh báo thư viện có sẵn. Chi tiết API và tái tạo mẫu ở `CTK/README.md`.

## Bảng thống kê cốt thép trên DrawingVisual — 30/10/2026

- Sheet WPF đầy đủ có thể ghép bảng preview vào bên trái dầm. Khi xuất KSD, bỏ bảng primitive này và dùng tệp CTK/Draw_CTK theo mục đầu tài liệu. Main/preview và nguồn dùng chia dầm không ghép bảng; Main dùng DrawingVisual riêng.
- `clsRCB_RebarSchedule.Try_Collect` trả `List(Of KCS_CTK_FileService.cSTR_CTK_Info)`, số lượng trong một cấu kiện và kích thước mm. `Try_Render` chuyển cùng dữ liệu thành nét/chữ DrawingVisual, không cần block CTK hoặc tệp trung gian. Dùng trực tiếp `Get_SicmaL`, `Cal_M`, primitive chung, bộ số hiệu và thuật toán trạm/vòng đai hiện có; không sửa thư viện dùng chung.
- Các cột gồm cấu kiện/số lượng, số hiệu, hình dạng/kích thước, đường kính, chiều dài một thanh (mm), SL/CK, tổng SL, tổng chiều dài (m), khối lượng (kg). Giữ quy tắc CTK cũ cộng nối chồng cho thanh dài hơn 11.700 mm từ Φ10; khối lượng theo hệ số 0,006165376 × Φ² kg/m. Làm tròn và bật/tắt tổng hợp theo cấu hình KCS; tổng hợp theo từng đường kính hoặc ba nhóm Φ ≤ 10, 10 < Φ ≤ 18, Φ > 18.
- Chín mẫu dầm đơn giản lấy nguyên dữ liệu CTK đã thu từ công thức RCB Net cũ. Dầm đầy đủ thu thép dọc theo mảnh và thông tin chỉnh riêng, bỏ mảnh ẩn và mũi móc chỉ để hiển thị; dùng cùng phép bỏ nút thẳng hàng với cấp số. Thu đủ đai chính/phụ, cốt treo, thép hông, đai chống phình và con kê khi có cấu tạo. Đai thay đổi kích thước được tách dòng theo cùng số hiệu và từng kích thước thực. Đường gãy ngoài danh mục nhận diện đã đối chiếu giữ hình thật trong ô và tổng chiều dài ở Type 0.
- Bổ sung số hiệu vùng đai vào cache render, không lưu thêm dữ liệu dự án. Bộ thu thép hông chỉ nhận nét lớp STEEL, tránh nhầm đường dẫn ghi chú có cùng tiền tố XData thành thanh thép ngắn. Render/thu thống kê thao tác trên bản sao và khôi phục model, thiết lập, bộ đếm tạm; lỗi trả qua `msg_error`, không ghi tệp cấu hình/CTK.
- Kiểm tra chuyên biệt gồm đối chiếu dữ liệu cả chín mẫu cũ, chiều dài sau bỏ mũi hiển thị, đai theo trạm vật lý, cốt treo/thép hông/con kê, hai kiểu tổng hợp, số lượng cấu kiện, cache Main và bảo toàn đầu vào. Ảnh kiểm tra nằm trong `Tests/artifacts/rebar-schedule`; chạy bằng `Tests/Run-RebarScheduleTests.ps1`.
- Core/RCB/ODA build Debug thành công; DLL core ở ba đầu ra có cùng SHA-256. Đạt 101 kiểm tra thống kê và 1.037 kiểm tra hồi quy chia/bố trí/render; đã xem ảnh kiểm tra các bảng. Build còn cảnh báo tham chiếu tương đối của thư viện và lambda có sẵn trong Helper_Math, không sửa các thư viện này.

## Bố trí mặt đứng Type3 giật lên đầu tuyến — 06/11/2026

- Tách DIM L1 lên hàng riêng, nâng chuỗi kích thước phần vát và xoay chữ DIM bậc trong preview WPF. COS_CD bám mặt trên thân thấp ở đầu trái. Ghi chú thép chủ dùng đoạn xiên hoặc đoạn ngang tương ứng và giữ đúng số hiệu mảnh.
- Core build Debug đạt. Renderer RCB dựng toàn D1 ở 1:25 và 1:30, bộ kiểm tra đầu dầm đạt 72 ca. Biến thể 1:20 còn báo va chạm với DIM 1100. [Quy tắc và kiểm chứng](THONG_NHAT_DIM_CAO_DO_DAM.md#type3-giật-lên-ở-nhịp-đầu-gối-kê-trái--06112026).

## Cao độ trên thân thấp Type3 — 30/10/2026

- Theo chốt mới, COS_CD đặt chân tại đầu ngoài mặt trên thân thấp Type3: StartX khi thấp bên trái, EndX khi thấp bên phải; tái sử dụng Get_Type3_Zones, giữ nhãn/tỷ lệ/metadata và chữ không lật. Khi nhận diện được hai thân thì không tạo cụm DIM cuối bên phải (700 trong ảnh); giữ DIM cục bộ và các loại khác/profile tùy ý theo cách cũ.
- Core/RCB/ODA build Debug thành công; 72 kiểm tra chuyên biệt đầu dầm và 1.037 kiểm tra chia/bố trí/render đạt. Đã xem ảnh WPF renderer thật cho hai chiều của chi tiết đầu dầm; chưa thử DWG thực. DLL core đồng bộ sang đầu ra RCB/ODA. Không sửa thư viện dùng chung hoặc KSD. Chi tiết trong THONG_NHAT_DIM_CAO_DO_DAM.md.

## Tương thích Helix sau khi bỏ phụ thuộc FEM

- Khung 3D RCB xoay bằng Shift + kéo chuột giữa; chuột phải không còn dùng để xoay. Theo yêu cầu người dùng, cấu hình đã chuyển vào constructor ctrHelix3D và ctrHelixPreview3D của kcs_common_helix3D_v2; RCB dùng mặc định chung, bỏ cấu hình trùng tại ucRCB_Concrete3D. Pan/zoom giữ gesture hiện có; chuột giữa hai lần không kèm phím bổ trợ vẫn fit khung trong RCB.

- Thư viện `kcs_common_helix3D_v2` đã khôi phục `ctrHelix3D.Draw_Main` và các nhánh dựng hình học, loại bỏ phần tải trọng/nội lực/phản lực phụ thuộc FEM theo yêu cầu. Control `ucRCB_Concrete3D` tiếp tục dùng API cũ, không cần viết lại bộ dựng tại RCB.
- Build thư viện, core và RCB Debug thành công; 41 kiểm tra API/hình học/3D RCB và 133 kiểm tra chia dầm DrawingVisual đạt. Việc chia dầm tiếp tục chỉ áp dụng cho DrawingVisual 2D.

## Chia bản vẽ dầm trên DrawingVisual

- Mỗi dầm có `SplitFrameScale` mặc định 1, lưu cùng dự án và phiên gần nhất. Khung riêng B/H bằng khung chung nhân hệ số, không nhân dồn hay đổi tỷ lệ hình/chữ/DIM. `Try_Resplit` dùng bản chụp `SplitBeamLayout` để chỉ dựng lại phần thay đổi, giữ tọa độ và nội dung dầm khác; `Select_Split_Result` lọc phạm vi hiển thị mà không xóa kết quả đã giữ. Dữ liệu chia chỉ giữ trong phiên, không lưu hình học vào JSON. Chưa tự tránh chồng lấn giữa các hàng khi tăng khung; không dịch hàng dầm khác.

- Phạm vi sử dụng là DrawingVisual 2D trong MainWindow của kcs_rcb_app; không áp dụng cho Helix, mô hình Helix 3D hoặc ứng dụng nguồn kcs_helix_3d.
- `clsRCB_SplitDrawing.Try_Split` dựng riêng hình dọc của các dầm trong tầng và trả các lát cắt, phép dịch, bounds, đường vùng/dòng và bốn dấu góc ngoài. Không lấy hàng mặt cắt vào nguồn chia/bounds; sau khi xếp hình dọc, chèn các nhóm mặt cắt độc lập theo từng vùng. Bỏ qua cấu kiện chỉ có mặt cắt RBS. `Try_Plan` tính điểm chia/số dòng độc lập để kiểm tra hình học.
- Giữ bản gốc đầy đủ tại tọa độ hiện có trong `SplitResult.OriginalDrawing`. Main truyền primitive từ cache toàn tầng qua đối số `originalDrawing`; caller không có cache dùng bộ ghép tầng hiện có trong ngữ cảnh an toàn. Mỗi dầm một hàng vùng riêng ở bên phải bản gốc, bắt đầu cách B/2 và căn cùng mép trên; mặt cắt tràn nằm tiếp trên chính hàng đó. Chỉ dịch kết quả chia, không dịch bản gốc hoặc cộng dồn Offset khi chạy lại; bounds fit gồm cả hai phần.
- Gán mặt cắt theo `GlobalX` trên dầm gốc; đúng biên chia thuộc đoạn phía sau. Mỗi mặt cắt của một dầm chỉ xuất hiện một lần trong vùng sử dụng, không gộp ký hiệu trùng giữa hai dầm. `SplitResult.Sections` lưu primitive, `SourceBounds` của toàn bộ hình/chữ/DIM/ghi chú đã nới 100 mm mỗi cạnh theo tọa độ bản vẽ, không nhân tỷ lệ, và `Bounds` sau dịch; không dùng ô chữ nhật quy ước, không tạo block hoặc ghép vào bounds hình dọc. Xếp dưới hình dọc từ trái sang phải, khoảng hở giữa bounds đã nới là 5 mm × tỷ lệ; thiếu ngang xuống hàng theo bounds cao nhất, thiếu cao mở vùng bên phải sau các vùng hình dọc. Bounds sau nới không vừa vùng trống thì bỏ qua toàn bộ dầm và báo lý do.
- Dầm không dựng/chia được thì ghi tên/lý do vào `msg_error`, tăng `SkippedBeamCount` và tiếp tục; mỗi dầm chỉ nhận vùng chia sau khi hoàn tất, không để lại kết quả dở. Bản gốc nào dựng được vẫn giữ để đối chiếu, không dồn vị trí bản gốc phía sau. `Try_Split` trả True nếu có ít nhất một dầm thành công, dù `msg_error` có lỗi bỏ qua; số dầm tốt ở `SuccessfulBeamCount`. Không có dầm tốt thì trả False để View giữ bản vẽ cũ.
- Thiết lập chia dầm trên Main nhập B/H trực tiếp theo mm mô hình, cách sắp xếp và số dòng tối đa. Bộ chuyển không gian vẽ giữ `Arrangement`/`MaxRows` khi đổi tỷ lệ dựng hình, dùng lề 0; trường B/H/Scale/Margin/Gap của lõi vẫn đọc JSON cũ. Khoảng hở giữa hai bounds liên tiếp cố định 5 mm × tỷ lệ; xếp theo thứ tự đoạn và chiều cao thực tế, không đủ chỗ hoặc hết số dòng thì mở vùng bên phải B/2, thẳng mép trên trong hàng dầm.
- Nới bounds thực tế của mỗi đoạn 100 mm mỗi cạnh theo tọa độ bản vẽ, không nhân tỷ lệ. Tính số dòng/chỗ đặt/khoảng hở theo bounds này. Sau khi xếp xong hình dọc và mặt cắt, làm đều `SplitPart.DisplayBounds` theo rộng/cao lớn nhất trong từng vùng, giữ mép trái/mép trên, `Bounds`, clip, Offset và vị trí hình dầm/mặt cắt; tiêu đề được căn lại X theo tâm khung chung trong vùng. Bốn ô vuông vẫn ngoài khung; biên vùng chừa tối thiểu một cạnh ô (5 × tỷ lệ), hoặc lề cũ nếu lớn hơn. Chia và xếp dự phòng phần này trong B/H, kể cả sau làm đều khung. Khi chiều cao chung trong vùng tăng, bố trí lại các dòng theo khung chung trước khi đặt mặt cắt; giữ khoảng hở đúng một cạnh ô, thiếu chỗ chuyển vùng. Không tạo đường phân dòng ngang không in; loại đường chuẩn preview có vai trò tương ứng khỏi nguồn đoạn chia.
- Mỗi đoạn có tên riêng căn giữa theo tâm khung trình bày của vùng, giữ thông tin/kiểu chữ gốc và thêm `(Đoạn i/n)` khi dầm có nhiều đoạn. Không lặp tên gốc trong nguồn clip. Break line dùng API có sẵn, chỉ tại biên cắt xuyên thân dầm/gối, không thêm ở đầu/cuối thật. `SplitPart.Annotations` vẽ tên/nét ngắt ngoài clip theo cùng Offset và palette; tính đủ phần chiếm chỗ, không sửa dữ liệu nguồn hoặc thư viện chung.
- Nếu bounds sau nới cao quá vùng, báo số đo thực tế, chiều cao dùng được và H gợi ý rồi bỏ qua dầm đó; không tự thay thiết lập. Kiểm tra chia dầm đạt 464 kiểm tra, gồm bảo toàn bản gốc, từng dầm một hàng vùng, chạy lại không cộng dồn dịch, gán/khử trùng mặt cắt theo vùng, xuống hàng, chuyển vùng, làm đều khung sau bố trí mà không dịch nội dung và bỏ nét phân dòng ngang. D1 có hình dọc cao 2.204,71 mm, sau nới cao 2.404,71 mm, vẫn đủ với H = 210, tỷ lệ 25 và lề 25 mm.
- Chia đều ban đầu, tìm điểm hợp lệ gần nhất bảo đảm phần đường thép hai phía tối thiểu 200 mm; hòa thì ưu tiên phía đầu dầm ngắn hơn; chưa được thì tăng một đoạn và chia lại. Giới hạn 256 phương án, tối đa 4.096 đoạn; chưa dùng quay lui.
- `Try_Render_Beam_Split` dùng cùng pipeline/ngữ cảnh dựng với sheet, trả hình dọc, đường thép vật lý, `SectionGroups` và `SectionPreviewDrawing` độc lập. Các API `Try_Render_Beam_Elevation`, `Try_Render_Beam_Sheet` và preview thường giữ hành vi hiện có. Không sửa model nguồn hoặc xuất kết quả chia sang CAD. Chi tiết và giới hạn nằm trong `THUAT_TOAN_SAP_XEP_DAM.md`.

## Nhập kích thước không gian vẽ trong Main

- Phần kích thước của thiết lập chia dầm nhập B/H theo mm bản vẽ, có nhãn Không gian vẽ (mm); bỏ ô tỷ lệ/lề. Main dùng tỷ lệ dựng hình hiện hành và không trừ lề cũ. B/H không bị nhân tỷ lệ lần nữa.
- `Try_Create_Settings_From_Space` là adapter chuyển mm không gian vẽ sang dữ liệu lõi/JSON hiện có. Đọc thiết lập cũ bằng B × Scale, H × Scale; giữ schema, không sửa cấu hình hoặc model khi xem/tính/chia.
- Công khai API tính chiều dài `clsRCB_EditService.Try_Calculate_Length` để app dùng lại phép toán hiện có. B/H nhận cộng, trừ, nhân, chia, ngoặc và dấu thập phân chấm/phẩy; Enter tính riêng ô nhập, chưa lưu/đóng form. Lỗi giữ nguyên đầu vào và trả qua msg_error; View hiển thị cảnh báo.
- Build core/app đạt; kiểm tra đơn vị không gian vẽ, đổi tỷ lệ dựng hình vẫn giữ nguyên kích thước vùng, cấu hình cũ, biểu thức và sự kiện Enter thực trên TextBox đạt. Thông báo chiều cao gợi ý dùng mm không gian vẽ.

## Phạm vi đã chuyển

- Thư viện VB.NET, .NET Framework 4.8, namespace và DLL `kcs_rcb_core`.
- Model dự án/tầng/dầm, hình học nhịp/gối/profile, cốt thép, thiết lập RCB và model mặt cắt RBS giữ tên trường JSON hiện có.
- Giữ các thuật toán mặt đứng, neo/chia mảnh thép, đai, chiều dài, số hiệu, ghi chú, DIM và mặt cắt của nguồn RCB/RBS.
- Giữ bộ dựng chín mẫu dầm đơn giản, gồm nhánh Type 05 theo Type 04 và quy tắc riêng Type 06/07 đang có trong nguồn.
- Tám hàm dựng mẫu dầm đơn giản dùng block cao độ COS_CD kèm đường dẫn và chữ cùng bộ dựng dầm full. DIM ngang chuẩn hóa điểm từ trái sang phải, DIM đứng từ dưới lên trước khi chọn phía chân dóng, giữ đúng chiều DIM dù công thức mẫu truyền hai mốc theo thứ tự ngược.
- Tên cấu kiện của toàn bộ mẫu dầm đơn giản 01–09 có phần thông tin trong ngoặc giống dầm đầy đủ, ví dụ `D1 (SL=1, L=20 m)`, trên preview nhập nhanh/Main và bản vẽ xuất. Dùng thiết lập hiện có để bật/tắt số lượng, chiều dài, tỷ lệ; giữ vị trí căn giữa và gạch chân của tên mẫu.
- Chiều dài L trong tên cấu kiện dầm đơn giản lấy đúng L nhập trong form qua bộ đọc thông số mẫu hiện có, đổi mm sang m; không dùng chiều dài giữa tim gối hay chiều dài đường xiên. Áp dụng cho preview nhập nhanh/Main và bản vẽ xuất; dầm đầy đủ giữ quy tắc chiều dài hiện có.
- Ghép bản vẽ dầm/tầng bằng bố cục hiện có; không đưa làn chọn, cache giao diện hoặc đường chuẩn/khung chỉ dành cho preview vào đầu ra CAD.
- Thuật toán sao chép giữ phục hồi profile và nguồn gốc mốc thép; dữ liệu cũ thiếu nguồn không bị dịch theo nhận diện tọa độ. Bản sao hình học tạm không chạy lặp lại chuẩn hóa mốc khi đang thu breakpoint, tránh đệ quy trong dữ liệu cũ.

## API dựng bản vẽ

### RCB

`clsFunc_RCB.Try_Render_Beam(input, settings, noteSettings, result, msg_error, commonConfig)` dựng một tuyến dầm trên bản sao.

- `input`: `clsSYS_VAR.cSTR_RCB_INFO`, kích thước/tọa độ theo mm như nguồn hiện có.
- `settings`: `clsSYS_VAR.cSTR_Config_Settings`, tỷ lệ bản vẽ phải lớn hơn 0.
- `noteSettings`: `cSTR_RBS_NoteSettingsFile`; kiểm tra phiên bản và chuẩn hóa bộ mẫu bằng logic RBS hiện có.
- `result`: `clsSYS_VAR.cSTR_RCB_RenderResult`.
- `msg_error`: danh sách thông báo, được xóa ở đầu mỗi thao tác độc lập.
- `commonConfig`: tham số tùy chọn, là chuỗi cấu hình do `kcs_common.clsKCS_Config.KCS_Config_Get_to_String` xuất. Khi không truyền, dùng môi trường KCS hiện hành; mọi thay đổi tạm được khôi phục.

Kết quả gồm:

| Thuộc tính | Nội dung |
|---|---|
| `Drawing` | Đối tượng gốc của mặt đứng, giữ DIM/block và metadata cho backend CAD. |
| `Sections` | Đối tượng gốc của hàng mặt cắt. |
| `PreviewDrawing` | Primitive mặt đứng đã khai triển trong đúng ngữ cảnh cấu hình, dùng cho DrawingVisual WPF. |
| `SectionPreviewDrawing` | Primitive mặt cắt đã khai triển trong đúng ngữ cảnh cấu hình. |
| `RenderedBars`, `RenderMarks` | Dữ liệu thép cuối và bộ số hiệu của lượt dựng. |
| `BeamRegions`, `SupportRegions`, `TopSegments`, `BottomSegments` | Kết quả hình học tạm phục vụ các caller, không sửa model nguồn. |
| `Bounds` | Khung bao của hai đầu ra độc lập, tính khi cấu hình tạm còn hiệu lực. |

`clsFunc_RCB.Try_Render_Floor(floor, settings, noteSettings, result, msg_error, commonConfig)` ghép mặt đứng, tiêu đề và mặt cắt của tầng. Kết quả dùng `Drawing`, `PreviewDrawing` và `Bounds` trong cùng kiểu trả về.

### RBS

`clsFunc_RBS.Try_Render(input, noteSettings, result, msg_error, commonConfig)` dựng mặt cắt độc lập bằng `molFunc_RBS` hiện có.

- `input`: `cSTR_RBS_Section_Info`.
- `result`: `cSTR_RBS_RenderResult`, gồm đối tượng gốc `Drawing`, primitive WPF `PreviewDrawing` và `Bounds`.

Caller WPF dùng các thuộc tính preview đã khai triển thay vì khai triển DIM gốc bằng một cấu hình khác sau khi core trả về. Caller CAD dùng đối tượng gốc. Nếu caller cần đổi màu/định danh hoặc backend ghi handle, phải làm việc trên bản sao phù hợp của kết quả.

## Cô lập dữ liệu và trạng thái

- Không chứa Window/UserControl, theme riêng, thuật toán chọn/snap/Undo hoặc backend ODA.
- Core tham chiếu kcs_common_wpf để chứa hai View RBS theo yêu cầu; không tham chiếu executable kcs_rcb_app, kcs_helix_3d hoặc kcs_design_core. Preview Designer 3D dùng HelixToolkit.Wpf và kcs_common_helix3D_v2 hiện có.
- Render không tự đọc cấu hình máy và không ghi tệp dự án hoặc thiết lập người dùng.
- Mỗi lượt dựng dùng model và thiết lập sao chép độc lập, tuần tự hóa renderer kế thừa, khôi phục bộ đệm RCB/RBS và các giá trị cấu hình tạm khi thành công hoặc lỗi.
- `clsRBS_NoteSettingsStore` chỉ đọc/ghi mẫu ghi chú khi caller truyền đường dẫn tường minh; render không gọi các hàm đọc/ghi đó.

## Giới hạn của bước chuyển này

- Giao diện RCB và luồng lưu/mở JSON model thuộc app kcs_rcb_app. Riêng RBS gồm vMain_RBS, vRBS_NoteSettings, tạo mẫu preview, thiết lập ghi chú và phiên nhập nằm trong core; các dịch vụ cấu hình/kích thước/sức chứa thanh mà RBS dùng được chuyển cùng, app tái sử dụng trực tiếp.
- KSD gọi DLL kcs_rcb_oda; DLL này gọi core qua contract CAD host dùng chung. Core không tham chiếu DLL ODA, backend native hoặc executable ứng dụng.
- Nguồn cũ trong `kcs_helix_3d` được giữ nguyên để đối chiếu.

## Kiểm chứng bước chuyển ngày 29/10/2026

- Core và app tham chiếu core build Debug thành công; core còn hai cảnh báo BC42324 từ `Helper_Math.vb` của thư viện extension chung hiện có.
- Bộ đối chiếu chạy trong Windows PowerShell 5.1 STA, dùng executable RCB cũ làm baseline độc lập, không biên dịch baseline từ mã core đã chuyển.
- Đạt 25 tình huống RCB và 12 tình huống RBS ở tỷ lệ 1:25, tổng cộng 3.913 kiểm tra. Đối chiếu đối tượng gốc, primitive preview, hình học thép, DIM, chữ, layer, nhận diện và bộ số hiệu.
- Với dữ liệu mốc thép phiên bản 0, hash cache được đối chiếu với hash canonical do thuật toán clone/chuyển mốc của bản cũ tạo; dữ liệu nghiệp vụ còn lại được so sánh nguyên trạng.
- Kiểm tra mẫu ghi chú mặc định/đã lưu, cấu hình chung khác cấu hình đang hoạt động, lỗi phiên bản mẫu, tỷ lệ không hợp lệ, dữ liệu đầu vào không đổi, khôi phục tham chiếu/nội dung trạng thái chung và kết quả lặp lại.
- Kiểm tra bản ghép tầng ba dầm: tiêu đề, metadata dầm sở hữu, không có đường chuẩn/khung preview và không trả kết quả dựng dở khi một dầm lỗi. Chưa đối chiếu nguyên bản ghép tầng cũ vì API ghép tầng cũ tự đọc file ghi chú cá nhân; hình học từng dầm/mặt cắt đã được đối chiếu độc lập.
- Kiểm tra riêng ba trường hợp dữ liệu cũ dầm móng/Type3 sau adapter tránh đệ quy. Bản cũ bị tràn ngăn xếp với mẫu dầm móng phức tạp phiên bản 0 nên trường hợp đó được ghi nhận là kiểm tra an toàn của core, không tuyên bố đối chiếu trực tiếp với kết quả cũ.
- Kiểm tra hash 187 tệp nguồn/tài liệu/test trong dự án cũ: giữ nguyên. File cấu hình cá nhân mà tiến trình baseline có thể khởi tạo cũng được kiểm tra giữ nguyên hash và thời gian ghi.

## Kết nối WPF ngày 29/10/2026

- `kcs_rcb_app` dùng trực tiếp model của core; các hàm kiểm tra, clone, mốc thép và hình học trùng với core được thay bằng adapter gọi core.
- `cSTR_RCB_RenderResult.RenderedModel` trả bản sao chứa cache chiều dài/số hiệu của lượt dựng, không thay model đầu vào và không lưu vào JSON. `RenderedBars` tiếp tục là hình học thép vật lý của kết quả.
- Cấp quyền Friend riêng cho assembly `kcs_rcb_app` để giữ luồng chọn/3D và khôi phục trạng thái preview kế thừa. Các ứng dụng khác, gồm KSD, dùng `Try_Render_Beam`, `Try_Render_Floor` và `clsFunc_RBS.Try_Render` với thiết lập tường minh.
- Bộ sắp mặt cắt cho phép adapter WPF nhận khung ô qua callback để thêm khung không in; core không thêm khung preview vào bản vẽ CAD.
- Đối chiếu lại toàn bộ 3.913 kiểm tra core vẫn đạt sau thay đổi kết nối WPF. Adapter app/core cũng cho hình học và primitive preview giống nhau ở 1:25 và 1:50.

## Đọc JSON dùng chung với KSD ngày 29/10/2026

- `clsRCB_ProjectStore.Try_Load` đọc đường dẫn tường minh, kiểm tra phiên bản/định danh và phục hồi profile theo cùng quy tắc của WPF. Chỉ trả dự án khi đọc hoàn chỉnh; không sửa tệp nguồn.
- `cSTR_Project` bổ sung ba trường tùy chọn `RenderSettings`, `SectionNoteSettings`, `CommonDrawingConfig`. Phiên bản dự án vẫn là 1; dữ liệu cũ thiếu cả ba trường tiếp tục được chấp nhận. App lưu các đầu vào dựng hình này cùng model, không lưu bản vẽ đã render.
- `clsRCB_SettingsStore.Try_Load` đọc cấu hình RCB cũ theo đường dẫn caller truyền, hoặc trả mặc định khi chưa có tệp. Không thay cấu hình đang hoạt động của ứng dụng.
- `clsRCB_DrawingXData.Copy_Drawing` tạo bản sao giữ đúng kiểu đối tượng cho backend gán handle; không làm thay đổi kết quả preview/cache.
- Kiểm chứng tích hợp: 516 kiểm tra lưu JSON thật bằng app, đọc bằng KSD, đối chiếu dữ liệu gốc/preview, dữ liệu cũ, lỗi cấu trúc/thiết lập và giữ nguyên dữ liệu/trạng thái. KSD triển khai 25 bộ mẫu bằng runtime ODA rồi lưu/mở lại DWG thành công.

## Tách DLL triển khai ODA ngày 29/10/2026

- Form và adapter triển khai thuộc kcs_rcb_oda; KSD chỉ gọi RCB_Import(cadHost). Core tiếp tục giữ model, hợp đồng JSON và render, không thay thuật toán hoặc định dạng dữ liệu trong bước tách này.

## Bản vẽ đầy đủ cho Designer ODA ngày 29/10/2026

- `clsFunc_RCB.Try_Render_Beam_Sheet` nhận cSTR_Beam, thiết lập và ghi chú tường minh; trả tiêu đề dầm, mặt đứng và các mặt cắt cùng bounds/preview. Tái sử dụng bộ sắp/dựng dầm trong FloorRenderer, không nhân bản thuật toán hình học.
- Khôi phục trạng thái chung qua render context, không sửa dầm nguồn, không trả kết quả dở khi lỗi. Giữ quyền Friend hiện có cho kcs_rcb_app để editor của ứng dụng sử dụng luồng chọn/3D kế thừa; bỏ quyền cho project WPF đã gỡ.
- Core build Debug thành công; kiểm thử bản vẽ đầy đủ, preview/bounds, dầm nguồn bất biến và lọc đối tượng preview trước chèn đạt trong bộ kiểm tra ODA.

## Chuyển nhóm RBS vào core ngày 29/10/2026
- Hai View và code-behind nằm tại Views/RBS. Hai class NoteProfiles/NoteSettingsStore dùng trực tiếp bản core, bổ sung phần preview và đường dẫn còn lại từ app, không giữ wrapper trùng nghiệp vụ. Phiên nhập RBS ở clsRBS_EditorSession; app giữ phần phiên Designer. Callback mở RCB đầy đủ và palette preview do app cung cấp; core tự chạy được RBS, không tham chiếu ngược app. Giữ đường dẫn cấu hình và tên tệp kích thước RBS cũ.

- Xác minh sau chuyển: core, app và ODA build Debug; 131 kiểm tra kết nối, 20 kiểm tra import và 461 kiểm tra editor/RBS/Designer đạt, gồm preview ghi chú chạy trực tiếp từ core, không ghi khi chưa xác nhận, phục hồi section/placements và callback mở RCB. Trao đổi TCP hai tiến trình đạt; chưa kiểm tra trong CAD native.

## View thiết lập neo và cốt thép trong core ngày 29/10/2026

- vRCB_AnchorSettings và View con vRCB_RoofColumnAnchorSettings cùng code-behind nằm tại Views/RCB. Model/Enum/kiểm tra thiết lập dùng các thành phần core hiện có. Icon được đóng gói tại Assets/RC_BEAM.ico của core; hai View không tham chiếu tài nguyên assembly ứng dụng.
- App tiếp tục gọi View và tự commit bản nháp sau xác nhận. Hủy không sửa cấu hình nguồn; lựa chọn neo cột mái chỉ trả về khi hoàn thành. Core tự dựng preview; app có thể cung cấp palette qua callback. Giữ tên tệp lưu kích thước cũ của hai View để không mất thiết lập người dùng.
- Core, app và ODA build Debug thành công. Bộ kiểm tra đạt 131 tình huống kết nối, 20 import và 471 editor, gồm 10 kiểm tra bổ sung về quyền sở hữu View, icon, preview độc lập, hủy và xác nhận bản nháp/neo cột mái. Chưa xác minh trong CAD native.

## View chọn hình dạng dầm trong core ngày 29/10/2026

- vSelected_Type và code-behind nằm tại Views/RCB, dùng icon Assets/RC_BEAM.ico trong assembly core. ucRCB_NhanThep của app gọi trực tiếp kcs_rcb_core.vSelected_Type; giữ nguyên các lựa chọn Default/Type1/Type2/Type3/Type4 và chiều dài profile được truyền cho Type3. Giữ tên tệp kích thước cửa sổ cũ; không thêm dependency ngược về app.
- Core, app và ODA build Debug thành công; 131 kiểm tra kết nối, 20 import và 484 editor đạt. Có 13 kiểm tra bổ sung về quyền sở hữu assembly, icon, profile của năm kiểu dầm, Hủy/Đóng không sửa nhịp. Chưa thử trong CAD native.

## Designer và các thành phần phụ thuộc trong core ngày 29/10/2026

- View và các partial nằm tại Views/RCB; UserControl nằm tại Controls. Chuyển các DTO/Enum tương tác vào partial clsSYS_VAR.Designer, Undo/Redo, phiên Designer, selection/snap, preview bê tông/cốt thép/sàn và tài nguyên ảnh mẫu/Slider đi cùng. Các nghiệp vụ EditService/BarSelection có sẵn giữ nguyên, chỉ bổ sung phần editor trước đây còn ở app; bỏ các wrapper trùng.
- clsRCB_DesignerRender sở hữu adapter nhận cache renderer cho editor, dùng cùng Try_Render_Beam của core. Tạo dầm mặc định chuyển vào clsRCB_Project; app giữ facade gọi core. Palette preview nhận callback của app qua clsRCB_EditorTheme; khi không có caller vẫn dựng được primitive từ core. Giữ tên tệp kích thước Designer cũ và định dạng phiên/Undo.
- ODA mở RBS và Designer trực tiếp từ core, không còn ProjectReference tới kcs_rcb_app.exe. App Main vẫn sở hữu project và chỉ nhận kết quả từ editor để commit.

- Xác minh sau chuyển Designer: ba project build Debug thành công; 131 kiểm tra kết nối, 20 import và 490 editor đạt (tổng 641), gồm phiên, Undo/Redo, dữ liệu nguồn bất biến, preview 3D và sheet. Trao đổi TCP giữa hai tiến trình đạt. Core và ODA không tham chiếu kcs_rcb_app; chưa thử trong CAD native.

## Ba View nhập nhanh chuyển sang core ngày 29/10/2026

- Tất cả form nhập dầm đơn giản đều có Chọn dầm khác và cho phép chọn lại toàn bộ Type 01–09, kể cả sau khi chuyển qua lại giữa hai form. Type 01/02 dùng vRCB_Type4QuickEntry; Type 03–09 dùng vRCB_SlopedQuickEntry, không giới hạn đổi mẫu trong cùng nhóm form.
- Từ 05/11/2026, vùng minh họa của cả chín thẻ lấy trực tiếp brush nền bản vẽ Main qua tài nguyên ứng dụng. Các nhãn L/L1/L2 dùng màu chữ sáng; nền sơ đồ giữ màu Main khi giao diện chuyển Tối. Áp dụng cho bảng chọn mở từ Main và nút Chọn dầm khác. Core và app build Debug đạt; 135 kiểm tra WPF qua Sáng/Revit/Tối và cập nhật brush đạt. [Ảnh bảng chọn ở Revit](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/simple-picker-background/picker-Revit.png>).

- Form Type4 có nút Chọn dầm khác như form dầm xiên/hai mái: mở bảng Type 01–09, giữ tên/số lượng/cao độ hiện nhập và truyền danh sách tên đã có khi chuyển form. Mẫu 01/02 nạp lại ngay trong Type4; các mẫu khác mở form dầm xiên/hai mái. Hủy bảng chọn hoặc form mới giữ bản nháp Type4; chỉ trả kết quả cho Main khi Hoàn thành.

- Khi bấm Hoàn thành ở form nhập nhanh dầm xiên/hai mái và Type4, hiển thị progress chung với nội dung đang render dầm đơn giản trước khi dựng bản nháp cuối. Form khóa thao tác trong thời gian xử lý; progress luôn đóng và form được mở khóa khi hoàn tất hoặc kiểm tra không thành công.

- vRCB_SimpleBeamType, vRCB_SlopedQuickEntry và vRCB_Type4QuickEntry cùng code-behind nằm tại Views/RCB. Icon dùng tài nguyên core, preview dùng clsRCB_EditorTheme; giữ tên tệp kích thước cũ và luồng Hoàn thành/Hủy trên bản nháp.
- Chuyển các hàm tạo/đọc mẫu nhập nhanh còn lại vào partial clsRCB_QuickBeamEntry.Editor, dùng cùng bản lõi nhận diện ghi chú; chuyển clsRCB_Type4QuickEntry, pipeline clsRCB_PreviewRenderer, clsRCB_PreviewCache và DTO cache sang core. Pipeline giữ nguyên đường chuẩn, bố cục mặt cắt và cache; app FloorRenderer chỉ chuyển tiếp tới core, không nhân bản xử lý preview.

- Xác minh: core/app/ODA build Debug thành công; 136 kiểm tra kết nối, 20 import và 570 editor đạt (tổng 726). Các kiểm tra mới bao phủ chọn cả 9 mẫu, icon/preview từ core, Hoàn thành khớp kết quả dịch vụ, dữ liệu đầu vào bất biến, hủy sửa hai mái giữ nguồn, và đầu vào lỗi không trả kết quả dở. TCP hai tiến trình đạt; chưa thử trong CAD native.

## Nội dung giao diện KSD và bản vẽ DWG ngày 29/10/2026

- Thống nhất nội dung hiển thị dùng KCS Structural Detailing (KSD) và bản vẽ DWG trong menu nhận diện, nút quét/chèn, hướng dẫn thao tác và thông báo kết nối/nhận dữ liệu/lưu phiên. Khi chưa kết nối, hướng dẫn mở phần mềm và bản vẽ cần quét rồi quay lại RCB. Nút chèn RBS tự giãn theo nội dung để không cắt chữ.
- Chỉ đổi nội dung dành cho người dùng; giữ nguyên tên API/control, đường dẫn cấu hình và các nhãn dữ liệu nội bộ. Core/app/ODA build thành công; 136 kiểm tra kết nối, 20 import, 570 editor đạt (726 tổng), trao đổi hai tiến trình đạt. Đã kiểm tra ảnh render màn hình nhận diện: tiêu đề, nút quét và trạng thái DWG hiển thị đầy đủ. Chưa thử trực tiếp với KSD đang mở bản vẽ.

## Dầm RBS độc lập trong dự án ngày 29/10/2026

- cSTR_Beam bổ sung trường tùy chọn RBSInput, dùng lại toàn bộ kiểu cSTR_RBS_Section_Info; Model chỉ dùng cho dầm RCB đầy đủ. Không nhân bản thuật toán mặt cắt hoặc dựng model RCB giả. RBS bổ sung Elevation để giữ cao độ nhập.
- ProjectStore kiểm tra và đọc hai loại bản ghi trong JSON phiên bản 1; file RCB cũ vẫn hợp lệ. Các DLL đọc dữ liệu mới phải dùng core có hỗ trợ RBSInput.
- Try_Render_Record tái sử dụng Try_Render RBS; render tầng, sheet và cache Main chọn nguồn phù hợp, giữ nguyên input, metadata dầm và lỗi của các dầm trước đó. Snapshot chiều dài/số hiệu của RCB không áp dụng cho RBS.
- vMain_RBS.Set_Project_Add_Mode nhận kết quả từng lần **Lưu và tiếp tục** hoặc **Lưu và kết thúc** qua Main. Mỗi lần nhận thành công thêm một dầm vào bộ nhớ dự án. Lượt tiếp theo giữ thông số trên form và dùng tên mới do Main cấp. Chế độ sửa nạp dữ liệu gốc của mặt cắt và xác nhận bằng **Hoàn thành**. Lưu phiên nhập và chèn DWG dùng luồng hiện có.

## Mốc gốc dầm khi xuất CAD ngày 29/10/2026

- XData dầm có thêm RenderOrigin theo mm. Renderer tầng và preview ghi gốc sau khi xếp dầm; khi ghép nhiều tầng, gốc đi cùng phép dịch hình học. Sheet độc lập dùng gốc cục bộ (0,0).
- ODA thêm circle bán kính 1 mm (đường kính 2 mm), không nhân tỷ lệ, tại gốc mỗi dầm trên layer chung KHONG_IN; XData chi tiết RCB_BEAM_ORIGIN giữ định danh dầm/tầng. Bản vẽ độc lập không có owner dùng một mốc (0,0).
- Mốc chỉ thêm trên bản sao xuất CAD, không thêm vào preview hoặc sửa dữ liệu dự án. Chưa tạo GROUP: người dùng phải chọn cả circle khi MOVE dầm. Không sửa KSD hoặc thư viện dùng chung.
- Kiểm tra adapter với host giả đạt cho nhiều dầm/hai tầng, vị trí mốc sau dịch, định danh, bán kính, layer và dữ liệu nguồn bất biến. Chưa xác minh in hoặc MOVE trực tiếp trên KSD native.

## Tìm và cập nhật dầm trong DWG ngày 29/10/2026

- MainWindow chọn nhiều dòng dầm rồi bấm Cập nhật dầm trên KSD. App lưu dữ liệu đã xác nhận, gửi request/response qua localhost dùng chung với DLL ODA; không mở form nhận diện hoặc chạy AI.
- ProjectId được lưu bền vững; metadata XData của circle và hình dầm có ProjectId/FloorId/BeamId/InstanceId và BeamOrigin. Vẽ mới cấp InstanceId mới, cập nhật giữ ID. Circle mới Ø2 mm trên KHONG_IN thay cùng hình cũ tại tâm mốc hiện tại.
- ODA quét Model và mọi layout, kiểm tra handle và gom toàn DWG. Cập nhật mọi lần triển khai của dầm được chọn; mất/trùng mốc, nhóm trùng ID qua layout, không có liên kết hoặc nguồn sai ID thì báo lỗi, không tự tìm theo tên hay chèn bù. Khôi phục layout đầu sau lượt chạy.
- COS_CD giữ block và XData; ký hiệu LevelSymbol tổng hợp chuẩn bị qua renderer chung ở adapter để từng nét/chữ có metadata. Không sửa KSD hoặc thư viện dùng chung.
- Không có rollback/Undo chung và cơ chế KSD bận/khóa document theo phạm vi đã hoãn. DWG cũ chưa có liên kết không tự chuyển đổi. KSD phải nạp DLL ODA/core tương ứng; chưa chép DLL vào thư mục KSD.
- Core/app/ODA build Debug đạt. 54 kiểm tra cập nhật trên CAD host giả với ba layout và TCP localhost đạt; bộ mốc gốc đạt. Hồi quy đạt 136 kết nối, 20 import, 572 editor và 33 dự án RBS cùng trao đổi hai tiến trình. Chưa xác minh trực tiếp trong KSD native.

## Căn thẳng tiêu đề các đoạn trong cùng bản vẽ — 30/10/2026

- Sau khi xếp và làm đều khung, căn các tiêu đề RCB_SPLIT_TITLE theo tâm ngang của DisplayBounds. Các đoạn cùng vùng B×H có chung trục chữ; trừ Offset.X để giữ đúng tọa độ cục bộ. Giữ nội dung, phông, chiều cao và Y của chữ; không dịch hình dầm, DIM, ghi chú hoặc mặt cắt.
- Bounds dùng xếp chỗ, clip, Offset và điểm chia giữ nguyên. DrawingVisual xét cả DisplayBounds để tiêu đề không biến mất khi pan/zoom ra ngoài bounds ban đầu.
- Core, RCB và ODA build Debug thành công; 470 kiểm tra chia/bố trí/render đạt, gồm độ rộng lát cắt và Offset khác nhau, căn riêng từng vùng, giữ hình học nguồn và nhìn thấy tiêu đề ngoài bounds xếp chỗ cũ. Không sửa thư viện chung hoặc KSD.

## Xếp mặt cắt theo bounds nội dung — 30/10/2026

- Dùng `Get_Preview_Bounds` của toàn bộ primitive mặt cắt, nới 100 mm mỗi cạnh đúng một lần theo tọa độ bản vẽ rồi tính chỗ đặt, xuống hàng và chuyển vùng; không nhân tỷ lệ hoặc dùng kích thước ô chữ nhật quy ước. Bounds tính cả hình, tên, DIM và ghi chú, không sửa nguồn. Nét không in `RCB_NON_PRINT_SECTION_BOUNDS` minh họa đúng bounds đã nới sau dịch.
- Core, RCB và ODA build Debug thành công; 477 kiểm tra chia/bố trí/render đạt. Bao phủ nới đúng 100 mm mỗi cạnh, rộng/cao tăng đúng 200 mm theo tọa độ mô hình, chạy lại không nới cộng dồn, bounds sau dịch, bốn lề, khoảng cách, xuống hàng, chuyển vùng và ghi chú vượt ô cũ. Đã xem ảnh native bốn mặt cắt kích thước khác nhau sau nới từ dữ liệu kiểm tra riêng ở `kcs_rcb_app/Tests/artifacts/split-drawing/split-section-content-bounds.png`. Không sửa thư viện chung hoặc KSD.

## Hai cách sắp xếp và số dòng tối đa — 30/10/2026

- `SplitSettings.Arrangement` chọn xếp hết mặt đứng rồi đến mặt cắt (`Elevation_Then_Sections`), hoặc ghép mặt cắt tương ứng theo từng vùng hình dọc (`Sections_With_Elevation`). `MaxRows` mặc định 2; JSON cũ thiếu hai trường nhận mặc định tuần tự/2 dòng. Tuần tự cho phép từ 1 dòng; cách ghép cần từ 2 dòng.
- Tuần tự xếp hết các đoạn dọc trước, tối đa N dòng/vùng, rồi gom nguồn mặt cắt một lần cho cả dầm và đặt tiếp sau dòng dọc cuối. Hàng mặt cắt tính vào N; thiếu ngang được xuống hàng nếu chưa hết dòng và chiều cao. Không quay lại lấp vùng trước.
- Cách ghép tối đa N − 1 dòng dọc và 1 hàng mặt cắt/vùng; dự phòng chiều cao bounds mặt cắt tương ứng khi thêm dòng dọc. Mặt cắt xuất hiện một lần/vùng sử dụng. Thiếu ngang/cao chuyển mặt cắt sang vùng bổ sung, chỉ một hàng/vùng, giữ `OriginRegionIndex`.
- Cả hai cách dùng chung phép đặt và chuyển vùng, giữ bounds hình dọc/mặt cắt nới 100 mm mỗi cạnh đúng một lần, khoảng hở cố định, dữ liệu nguồn, điểm chia/thép, tiêu đề và vị trí bản gốc. Không tự đổi không gian vẽ/tỷ lệ/số dòng đã lưu; không sửa thư viện chung hoặc KSD.
- Core/RCB/ODA build Debug thành công; 862 kiểm tra chia/bố trí/render đạt. Bao phủ giới hạn dòng của cả hai cách, chiều cao thực, nguồn mặt cắt theo vùng/cả dầm, JSON cũ/mới, đổi tỷ lệ, giao diện và giữ nguyên padding. Đã xem ba ảnh native thiết lập/hai cách xếp trong `kcs_rcb_app/Tests/artifacts/split-drawing`. Renderer RCB dùng nhóm vẽ riêng để clip hình dọc không ảnh hưởng tên/mặt cắt; kiểm tra pixel với nội dung vẽ độc lập đạt.

## Tạm rào thiết lập ghi chú RBS ngày 30/10/2026

- Tạm ẩn menu “Ghi chú cốt thép” ở Main và nút “Vị trí ghi chú” ở RBS; rào mã mở cửa sổ thiết lập ở cả hai handler.
- Tạm ngừng áp mẫu vị trí ghi chú đã lưu cho RBS độc lập và mặt cắt trong RCB qua điểm tra mẫu chung. Renderer dùng bố trí mặc định, vẫn giữ cơ chế dồn nhóm và né chồng cục bộ hiện có.
- Giữ nguyên mã cửa sổ thiết lập, mã tra mẫu và dữ liệu cấu hình cũ; không xóa tệp hoặc đổi schema. Luồng đọc/kiểm tra/lưu dữ liệu thiết lập vẫn được giữ để tương thích.
- Thuật toán chống chồng lấn tổng thể mới chưa triển khai; sẽ thống nhất quy tắc riêng trước khi thực hiện.
- Kiểm chứng: build Debug core, kcs_rcb_app và ODA thành công; kiểm tra XML xác nhận cả hai lối mở đã Collapsed. Chưa kiểm tra giao diện runtime. Có cảnh báo tham chiếu project dùng chung và lambda trong Helper_Math khi build.

## Bố trí ghi chú RBS theo hình học ngày 30/10/2026

- Dùng một lõi `clsRBS_NoteLayout` cho RBS độc lập và mặt cắt trong RCB. Thu đủ nhóm rồi xếp theo vai trò/lớp/điểm chỉ, không gán vị trí theo số hiệu thanh.
- Ưu tiên lớp sâu nhất vào vùng giữa còn chỗ; nhóm còn lại về cụm ngoài. Các vòng cùng cụm tiếp xúc, tâm cách tổng bán kính. Mép cụm ngoài cách bê tông 1,2h; dầm móng lấy đáy lớp lót theo cấu hình render.
- Dựng lại đường dẫn, giữ điểm chỉ/tick/collector. Cho phép giao đường dẫn, chặn xuyên chữ/vòng số hiệu; kiểm tra thêm với chữ DIM, trục, tên và nét hình sau bố trí. Lỗi qua msg_error, không trả bản vẽ dựng dở.
- Căn các tầng DIM ngang và tên cùng hàng, giữ DIM riêng và giá trị đo; trục dưới dịch cùng DIM. Khung không in không quyết định đáy bố trí. Phần thiết lập ghi chú vẫn được rào.
- Quy tắc và giới hạn được ghi tại `THUAT_TOAN_BO_TRI_GHI_CHU_RBS.md`; không sửa thư viện dùng chung hoặc KSD.
- Kiểm chứng cuối: 1.124 kiểm tra ghi chú và 1.037 kiểm tra hồi quy chia/bố trí/render đạt; core, kcs_rcb_app, ODA build Debug thành công. Đã xem ảnh native WPF từ code chính tại Tests/artifacts/RBS-note-layout/RBS-note-layout-production.png. Còn cảnh báo build có sẵn trong thư viện dùng chung; chưa chạy trực tiếp CAD host.

## Sửa nét chỉ lớp thép theo RCB Net cũ

- Khôi phục DX=0,5×|DY| từ Add_Line_SNode của RCB Net; bỏ kẹp điểm gãy làm nhánh quá dốc. Dịch cả cột ghi chú nếu cần chỗ, giữ điểm chỉ, hàng và các vòng tiếp xúc; đai giữ nhánh đứng.
- 1.224 kiểm tra ghi chú đạt. Chạy lại ma trận 153 tổ hợp: 126 ca dựng được không có lỗi tỷ lệ nhánh hoặc xuyên nút thép khác; 27 ca thiếu chỗ ba lớp. Ảnh sau sửa tại Assets/Error_RBS/Run_20261030_024646; DIM và trục–tên còn giữ để thống nhất riêng.
- Build Debug core/app/ODA thành công và 1.037 kiểm tra hồi quy chia/bố trí/render đạt sau sửa.

## Giữ cặp ghi chú đai trong thân dầm

- Đai chính và bổ sung xếp cặp giữa thân, bổ sung sát dưới chính, vòng tiếp xúc; nhận diện theo vai trò, không theo nhãn. Không cho nhóm thép khác chen giữa hoặc đẩy cặp ra ngoài. Thiếu chiều cao chứa cặp thì trả lỗi.
- 1.261 kiểm tra ghi chú và 1.037 hồi quy chia/bố trí/render đạt; build Debug core/app/ODA thành công. Ma trận 153 tại Assets/Error_RBS/Run_20261030_030106: 126 ảnh chỉ cho ca còn chồng trục–tên/DIM, 27 ca không đủ chỗ ba lớp không xuất ảnh. Không có lỗi cặp đai hoặc tỷ lệ/nút đích nét chỉ trong 126 ca dựng được.

## Đánh số thép chung RCB/RBS — 30/10/2026

- Một lõi `clsRebarMarks.Assign_Marks` quyết định thứ tự và cấp số liên tục từ 1. Adapter RCB thường, 9 mẫu dầm đơn giản và RBS chỉ thu ứng viên/khóa cấu tạo rồi nhận bảng số. Thép dưới trước trên; chính trước tăng cường; đai theo nhịp, chính trước bổ sung; sau đó đai treo, thép hông, đai chống phình, con kê. Thép dọc xét trái sang phải rồi M/K/K3 khi cùng vị trí.
- RBS bỏ nhãn gán cứng trong View, dữ liệu mẫu, mặc định và nhánh thép cấu tạo trên; thu nhóm thực sự có mặt ở cả cấu kiện rồi cấp chung cho một/hai mặt cắt. Xóa nhãn cũ trên bản sao, không sửa dữ liệu đã lưu; vai trò bố trí ghi chú độc lập số hiển thị. Mặt cắt sinh từ RCB giữ số nguồn đồng bộ hình dọc/CTK.
- Giữ nhận diện cấu tạo theo hình dạng/đường kính của RCB; RBS không tự gộp các nhóm khác chỉ vì cùng đường kính. Cùng nhóm nguồn qua hai mặt cắt dùng chung số; cấu tạo trên phát sinh có số riêng. Quy tắc chi tiết tại `QUY_TAC_DANH_SO_THEP_RBS.md`.
- 207 kiểm tra đánh số chung, 1.878 hình dạng, 113 thống kê và 1.261 bố trí ghi chú đạt; core/app/ODA build Debug thành công. Ma trận 153 tại `Assets/Error_RBS/Run_20261030_085341`: 126 ca dựng được đúng số 1..8, 27 ca thiếu chỗ ba lớp được từ chối. Còn 126 ca trục–tên và 42 ca DIM đã biết; chỉ ca chồng được xuất ảnh. Đã xem ảnh WPF thật, chưa kiểm chứng trong CAD host. Không sửa thư viện chung/KSD hoặc thuật toán chống chồng trong lượt này.

## Thống kê RBS theo RCB Net — 30/10/2026

- Đã sửa luồng `RBS_Draw`: ODA chỉ gửi mặt cắt qua Draw, xuất `CTK Export.txt` bằng dữ liệu CTK mới JSON/cSTR_CTK_Info của ScheduleRows hiện tại, nạp tạm và gọi `Draw_CTK` để KSD dựng bảng block/attribute chuẩn. Bảng primitive của core chỉ dùng hiển thị/minh họa trong kcs_rcb_app. Header giữ SL cấu kiện, dòng thép giữ SL/CK; khôi phục danh sách CTK đang mở/ẩn và cấu hình khi kết thúc. Hủy không xuất/vẽ, lỗi xuất không vẽ, lỗi vẽ khôi phục tệp trước và dọn handle mặt cắt đã nhận; không bảo đảm rollback block bảng bên trong Draw_CTK. 100 kiểm tra ODA/CTK mới, 116 thống kê và 33 dự án RBS đạt; core/ODA build thành công, chưa chạy KSD native. Không sửa KSD/thư viện chung. Chi tiết tại `THUAT_TOAN_THONG_KE_RBS.md`.
- Khung tiêu đề bảng CTK chung đã có đủ hai nét viền đứng trái/phải, nối đỉnh bảng đến đường phân cách tên cột, khép kín vùng “BẢNG THỐNG KÊ CỐT THÉP”.
- Dòng “Tổng hợp (kg)” của bảng CTK chung RCB/RBS căn trái theo ô tổng hợp, đệm 2 mm nhân tỷ lệ; giữ số liệu, chiều cao chữ và bố cục các cột.
- `clsRBS_RebarSchedule` thu CTK theo công thức cấu tạo cũ từ chính các mặt cắt đã cấp số chung; mỗi nhóm một dòng cho cả cấu kiện. K3 dùng chung nhánh K, giữ số hiệu/đường kính/số thanh riêng, không bị mất khi tắt K. Thống kê dùng kích thước vật lý mm, không nhân tỷ lệ/ScaleFactor.
- View RBS và bản ghi RBS trong Main/preview chỉ dựng mặt cắt, ghi chú và DIM, không ghép bảng. Dữ liệu CTK vẫn trả riêng để khung thống kê trên Main hiển thị theo icon; bảng tầng hỗ trợ cả RCB/RBS và tổng số lượng nhân số cấu kiện một lần. `Try_Render_Sheet` chỉ dựng sheet minh họa cục bộ; ODA trực tiếp dùng Try_Render + Draw_CTK. `AdditionalFollowsMain` lưu lựa chọn phân bố đai đã có trên View, tương thích dữ liệu cũ thiếu cờ; không thêm control hoặc chế độ mới.
- Quy tắc và giới hạn tại `THUAT_TOAN_THONG_KE_RBS.md`: dùng mặc định cấu tạo cũ 8/7, tối thiểu 150, nối thép cấu tạo trên 400 mỗi đầu và neo móng bằng chiều cao dầm; không bổ sung ba lựa chọn neo của UI cũ. Giữ các lỗi DIM/trục–tên của mặt cắt để xử lý riêng. Không sửa thư viện chung/KSD hoặc dữ liệu nguồn.
- Sau khi tách preview, 116 kiểm tra thống kê RBS và 47 kiểm tra chỉnh ghi chú RBS đạt; xác nhận control trong form và bản ghi Main không có primitive bảng, vẫn giữ dữ liệu CTK cho bảng riêng. Các hồi quy trước đó: 207 đánh số chung, 113 thống kê RCB và 1.261 bố trí ghi chú. Đã xem ảnh WPF thật preview riêng D1 B220×H500, L5000, SL1 cùng bảng và sheet minh họa cục bộ tại `Tests/artifacts/RBS-rebar-schedule`; ảnh này không phải bằng chứng renderer bảng trong KSD.
- Ma trận đủ 153 tại `Assets/Error_RBS/Run_20261030_095042`: 126 ca dựng được có đủ 8 dòng CTK hợp lệ và số 1..8; 27 ca thiếu chỗ ba lớp được từ chối. Vẫn còn 126 ảnh lỗi trục–tên, 42 ca trong đó có DIM; chỉ xuất ảnh khi còn chồng.

## Ẩn khối chọn hướng trong khung 3D — 30/10/2026

- Khung ucRCB_Concrete3D tắt ShowViewCube trên instance Helix của RCB ngay khi khởi tạo, ẩn khối hướng có chữ R và vòng xoay như ảnh. Giữ cảnh bê tông/thép, camera và thao tác xoay/zoom. Không sửa thư viện chung hoặc KSD.

## Bấm ghi chú mặt cắt để chọn lại thép — 30/10/2026

- Trong form thêm/sửa dầm dạng mặt cắt (vMain_RBS), bấm một lần vào chữ ghi chú hoặc vòng số hiệu để mở hộp chọn thép chung WPF_Get_Select_Bar. Dùng metadata vai trò ghi chú 1–10 để chọn đúng đai chính/bổ sung và lớp chủ/M/K/K3 trên/dưới; không dùng số hiệu hiển thị để suy đoán lớp.
- Thép dọc đổi số lượng/đường kính trong phạm vi kiểu bố trí hiện tại. Đai chính đổi đường kính và A1, giữ A2; đai bổ sung đổi đường kính/khoảng cách, chỉ chuyển sang phân bố riêng khi khoảng cách thay đổi. Hủy không nhận dữ liệu.
- Xác nhận đồng bộ các ô nhập và dựng lại mặt cắt ngay. Lỗi dựng khôi phục đầu vào trước thay đổi rồi báo qua ToastService; dữ liệu dự án chỉ được nhận qua nút hoàn thành/thêm dầm hiện có. Click DIM, bê tông, vùng trống hoặc các ghi chú cấu tạo ngoài nhóm 1–10 không mở chọn thép. Không sửa renderer, thư viện chung hoặc KSD.

- Kiểm chứng triển khai chọn lại thép: core/RCB/ODA build Debug thành công; `Tests/Run-RBSNoteEditTests.ps1` đạt 46 kiểm tra với dữ liệu riêng, gồm ánh xạ đủ 10 vai trò, hit-test chữ/vòng số hiệu, sửa chủ/K/K3, đai A1, hủy, chặn SL vượt sức chứa và phục hồi khi tệp thiết lập preview lỗi. Không chạy Loaded/lưu phiên thật trong bộ kiểm tra. Đã đóng đúng executable RCB của dự án đang giữ DLL để cập nhật đầu ra.

## Căn hàng các khung nhập mặt cắt — 30/10/2026

- Form vMain_RBS chia ba cột nội dung bằng nhau, ngăn bằng cột đệm 6. Đai bổ sung được chuyển khỏi StackPanel dài sang cùng hàng Grid với Thép dưới và Thép trên; ba khung có chung mép trên/dưới, cùng chiều rộng và vùng header cao 22 để checkbox/nhãn không làm lệch nét khung. Hai khung thép giữ cùng cấu trúc hàng/cột nên ô Dùng/SL/Đ.kính thẳng hàng.
- Khoảng cách ngoài/trong vùng bố cục dùng hàng/cột đệm Grid; bỏ Margin trực tiếp trên các Grid đã chỉnh. Giữ nguyên control, binding, handler, dữ liệu nhập, preview và chức năng bấm ghi chú chọn lại thép. Không sửa KSD hoặc thư viện chung.
- Core/RCB/ODA build Debug thành công; 46 kiểm tra chọn/sửa thép vẫn đạt. Đã render và xem giao diện WPF thực ở bề rộng 1000 và tối thiểu 920, xác minh ba khung dưới cùng tọa độ Y và kích thước. Ảnh trong kcs_rcb_core/Tests/artifacts/RBS-note-edit/RBS-aligned-1000.png và RBS-aligned-920.png; dùng dữ liệu riêng, không chạy Loaded hoặc lưu phiên thật.

- Bổ sung căn mép dưới hàng trên: thay StackPanel chứa Thông tin chung/Thép đai chính bằng Grid hai hàng Auto/* để Thép đai chính giãn đúng phần còn lại. Hình xem trước dùng hàng đệm dưới 5, khớp phần đệm có sẵn của GroupBox; không đặt Margin/Padding trên Border. Mép dưới Thép đai chính, Kích thước và preview cùng Y=453 trong ảnh native ở bề rộng 1000/920. Ba khung dưới giữ nguyên hàng và kích thước đã căn; 46 kiểm tra sửa thép tiếp tục đạt. Chỉ thay bố cục, không sửa renderer, dữ liệu hay KSD.

## Tách ghi chú 4–5 khỏi ký hiệu mặt cắt 2 của D1 — 30/10/2026

- Bố trí ghi chú dọc xét envelope cả cụm chữ/vòng/đường dẫn với ký hiệu mặt cắt để số 2 không nằm lọt trong khoảng trống giữa các nhánh. Thử hướng và dịch X hợp lệ trên mảnh thép, không nhận fallback còn bao quanh ký hiệu cắt; thiếu chỗ thì báo lỗi.
- Vị trí kéo tay được kiểm tra cả khi nạp và khi áp lại sau dựng; nếu bao trùm ký hiệu thì dùng kết quả tự động của lượt render, không ghi đè model/dữ liệu vị trí đã lưu. Giữ khoảng hở bê tông, số hiệu, nội dung chữ, thép, vị trí cắt và DIM.
- Core/RCB/ODA build Debug thành công; 846 kiểm tra D1 chuyên biệt và 1.037 kiểm tra hồi quy chia/bố trí/render đạt. Đã xem ảnh WPF thật vùng trục 2 tại kcs_rcb_app/Tests/artifacts/note-section-overlap/d1-fixed.png; chưa thử DWG thực. Chi tiết trong THUAT_TOAN_BO_TRI_GHI_CHU_RCB.md ở core. Không sửa KSD hoặc thư viện chung.

## Chia nhóm editor dầm phụ và trụ — 30/10/2026

- ucRCB_SubPointEditor bỏ khung Các thông số gộp chung, chia thành bốn GroupBox: Danh sách dầm phụ và trụ; Thông tin dầm phụ / trụ (loại, X, Cx, Dx, H); Gia cường chống cắt (bật/tắt, loại, số lượng, đường kính theo trạng thái hiện có); Cách thể hiện (hiện chi tiết hoặc khoanh vùng).
- Các nút Thêm/Hiệu chỉnh/Xóa/Xóa hết và lời nhắc Enter giữ cố định dưới panel. Vùng danh sách/thông số có cuộn dọc khi thiếu chiều cao. Các lựa chọn loại cấu kiện/gia cường tự xuống dòng khi hẹp; hàng đường kính tự co khi trường ẩn theo logic cũ. Giữ đủ tên control, handler và nghiệp vụ; chỉ thay bố cục, không thêm tham số/nút/chế độ.
- Đã render giao diện WPF thật tại 275/300 × 520/660 với dữ liệu mẫu dầm phụ/trụ và kiểm tra nút lệnh nằm trong panel. Ảnh kcs_rcb_core/Tests/artifacts/subpoint-layout/subpoint-groups-300x660.png và các kích thước cùng thư mục. Không sửa thư viện chung hoặc KSD.

- Kiểm chứng sau chia nhóm: core/RCB/ODA build Debug thành công. Đã xem ảnh WPF thật với cả khung đầy đủ và khung thấp có cuộn; Cốt đai/Cốt treo xuống dòng khi cần, nút lệnh không bị đẩy khỏi panel. Không thay mã nghiệp vụ của editor.

## Áp style có sẵn cho bảng độ đậm 3D — 30/10/2026

- Hai Slider Bê tông/Thép của ucRCB_View3DOptions đã gán trực tiếp key KCS_Slider từ KCS_SliderStyle.xaml đang được nạp sẵn trong control; không tạo/sửa Style, ControlTemplate hoặc thư viện dùng chung. Trước đó resource có key nhưng Slider chưa gán Style nên dùng giao diện mặc định.
- Cố định font giao diện 12; nhãn/phần trăm chia cột */Auto. Dòng cuối dùng một TextBlock có xuống dòng 0%: mờ · 100%: đậm để tránh hai chuỗi chồng nhau. Giữ mặc định bê tông 50%, thép 100%, miền 0–100, bước kéo, phím và sự kiện đổi material.
- Đã render WPF thật ở chiều rộng 180 tại kcs_rcb_core/Tests/artifacts/view3d-options/view3d-options-themed.png; kiểm tra đổi độc lập sang 70%/80% vẫn phát đúng hai sự kiện và quy đổi opacity đúng. Không sửa model, camera hoặc KSD.
- Kiểm chứng build: core, RCB và ODA Debug thành công sau khi gán style; chỉ có các cảnh báo tham chiếu/lambda chung đã tồn tại.

- Đã bỏ theme tab riêng RCB_TabControlStyle.xaml theo yêu cầu ngày 01/11/2026; Designer trở về TabControl gốc. Giữ nguyên sáu tab, nội dung và SelectionChanged, không sửa thư viện chung.

## Chân DIM trên theo biên bê tông — 30/10/2026

- Chuỗi DIM gia cường phía trên và L1 Type3 lấy cao độ biên bê tông lớn hơn tại hai đầu, cộng 100 mm mô hình làm chân chung. Có xét gối BEAM/CONSOLE/END_BEARING; giữ hàng DIM bằng bù chiều dài dóng, giữ X đo/giá trị và DIM nguyên khối. DIM dưới không đổi.
- Core/RCB/ODA build Debug thành công; 290 kiểm tra chân DIM và renderer thật cùng 1.037 kiểm tra chia/bố trí/render đạt. Đã xem ảnh WPF chuyên biệt; chưa kiểm chứng DIMSTYLE trong DWG thật. Chi tiết tại THONG_NHAT_DIM_CAO_DO_DAM.md. Không sửa thư viện chung hoặc KSD.

## Tối ưu Space triển khai thép trong Designer — 30/10/2026

- Đo trực tiếp handler Space trên WPF với dầm mặc định 4 nhịp, 8 lần gán K/K3 trên/dưới, mở mặt cắt và tắt 3D. Observer nội bộ đo ms từng bước; mặc định không gắn observer nên không ghi log/tệp hoặc thêm chế độ UI.
- Cache riêng từng Designer giữ hình học bê tông/trục/gối/dầm phụ và từng nhóm mặt cắt trước căn hàng. Phục hồi bản sao khi toàn bộ dữ liệu liên quan không đổi; khóa mặt cắt gồm cấu tạo, số hiệu, vị trí, cấu hình và mẫu ghi chú. Cache chỉ nhận sau render thành công; lượt lỗi giữ phiên bản đã chấp nhận. Nhóm mặt cắt mới/đổi vẫn dùng nguyên renderer và kiểm tra bố trí hiện có; vẫn căn hàng lại sau khi ghép.
- Giữ cache bounds chữ có giới hạn 8192 mục mỗi luồng, gồm nội dung, font/weight, chiều cao, hệ số rộng, xoay, căn chữ, tọa độ thật, culture và ký hiệu đường kính. Miss gọi đúng Get_Bounds của DrawingVisual trên bản sao; không tự tính kích thước glyph hoặc dịch khung từ gốc để tránh khác sai số WPF. Adapter chữ preview dùng lại phép đo khi control nạp dữ liệu, sau khi áp palette.
- Designer bỏ bước tạo preview/bounds xuất bản vẽ bị lặp; API công khai Try_Render_Beam vẫn trả đủ preview và bounds. Thép, nối/cắt/neo, số hiệu và bố trí ghi chú có phụ thuộc liên thanh vẫn được tính lại, không giả định chỉ thanh mới bị ảnh hưởng. Không sửa thư viện chung, không dùng ảnh tạm, không thay lưu dự án/Undo.
- Mẫu đo trước/sau trong `Tests/artifacts/space-profile/before.csv` và `after.csv` (core): median Space 1199,3 → 226,2 ms (~81%); mặt cắt 462,7 → 87,2 ms; ghi chú 488,5 → 59,0 ms; trình bày 161,8 → 59,8 ms. Đây là thời gian handler trên mẫu thử, không phải cam kết 60 FPS hoặc số đo trên dự án người dùng; chưa đo khi bật 3D.
- Bộ kiểm tra `Run-SpaceProfileTests.ps1 -Verify` so sánh toàn bộ primitive/mặt cắt với dựng không cache sau các lần Space, thay chiều dài/tỷ lệ, Undo/Redo và hồi phục sau lỗi; đối chiếu bounds với API gốc qua nội dung, font, căn chữ và góc xoay. Bộ hồi quy ghi chú RBS hiện có đạt 1261 kiểm tra. Ảnh WPF thật: `Tests/artifacts/space-profile/designer-space.png` (core).
- Kiểm tra tích hợp với palette tối thật của app cũng khớp đầu ra dựng không cache. Chạy riêng (không song song profiler khác): Space nằm khoảng 0,20–0,35 giây trên cùng mẫu; chi phí palette/nạp control cao hơn đường core độc lập. Core và app build Debug thành công; hồi quy vector Main đạt 22 kiểm tra, khớp pixel native và giữ cache khi đổi text. Không khẳng định thao tác đã đạt 60 FPS.

## Sửa D1 mới không bố trí được M dưới — 30/10/2026

- Ghi chú M giữ mũi chỉ tại đầu móc, tái sử dụng cơ chế kéo để dịch cột chữ và bẻ route trong mảnh; glyph giữ khoảng hở bê tông 100 mm. Kiểm tra nét/chữ thực của route M với ký hiệu mặt cắt, giữ envelope cho cụm K/K3.
- Cụm I/K/K3 không đặt được trong khoảng ưu tiên sẽ tìm tiếp trên giao mảnh thép thực và nhịp; thử hai chiều chữ ở mỗi X. D1 mới đã render đủ ghi chú mà không bỏ M hoặc K để vượt lỗi. Không sửa dữ liệu nguồn, thư viện chung hoặc KSD.
- Build core/RCB/ODA thành công; 23.374 kiểm tra M/section và 846 hồi quy D1 cũ đạt. Ảnh renderer thật và giới hạn ghi tại THUAT_TOAN_BO_TRI_GHI_CHU_RCB.md.
- Hồi quy chia/bố trí/render sau sửa tiếp tục đạt 1.037 kiểm tra.

- Bố trí mặt cắt trong kết quả chia dầm có bốn ô vuông ngoài góc bounds, cạnh 5 mm × tỷ lệ như hình dọc. Các dấu góc là nét minh họa không in, không thay đổi bounds/nội dung/vị trí hoặc thuật toán xếp; có cả ở mặt cắt xuống hàng và tràn sang vùng mới.

## Bỏ nút Dầm full trong form mặt cắt — 30/10/2026

- Xóa nút Dầm full và handler click khỏi vMain_RBS. Hai nút xác nhận/chèn DWG và Kết thúc tiếp tục căn giữa theo StackPanel hiện có, không để khoảng trống của nút đã xóa. Áp dụng cả chế độ CAD và chế độ nhận dữ liệu về dự án; không sửa KSD.


- Sửa lệch cột khi chia từng dầm rồi ghép/mở rộng phạm vi: dùng ngữ cảnh bản gốc toàn tầng, Vùng 1 chung tại mép phải xa nhất cộng B/2. Các hàng vùng cũ được dịch ngang trên bản sao nếu cần; không dựng lại hoặc sửa dầm gốc, giữ Y và bố trí trong từng hàng.

- Quy tắc layer khung: bounds dầm gốc dùng KHONG_IN → KCS_KHONG_IN; bounds hình dọc/mặt cắt sau chia và sắp xếp dùng HIDDEN → KCS_HIDDEN; khung không gian vẽ B × H dùng BORDER → KCS_BORDER. Ô vuông góc vẫn KHONG_IN, nét liền. Kiểu nét lấy theo layer; giữ cờ chỉ hiển thị/không chọn/không xuất CAD và không đổi hình học hoặc thuật toán bố trí.

- Đã triển khai khung mặt cắt bằng nhau trong từng vùng qua SplitSection.DisplayBounds, tính từ rộng/cao lớn nhất của nhóm. Bố trí kiểm tra đủ chỗ với khung chung để không chồng hoặc vượt B/H; giữ bounds nội dung nới 100 mm và primitive nguồn. Hai ô góc trên hạ ngang mép trên khung, ô dưới ngoài đáy. Giữ KCS_HIDDEN/KHONG_IN/BORDER như đã chốt. Kiểm tra native 1.099 điều kiện chia/bố trí/render đạt; ảnh thật gồm bốn mặt cắt khác kích thước, khung bằng nhau và xuống hàng.

## Xuất kết quả chia khung sang KSD — 30/10/2026

- `clsRCB_SplitCad.Try_Render` dùng lại `clsRCB_SplitDrawing` để dựng bản gốc và các vùng chia từ B/H không gian vẽ, cách xếp, số dòng tối đa và hệ số khung từng dầm. Kích thước lưu B × Scale / H × Scale được chuyển qua API không gian vẽ, dùng tỷ lệ dựng hình hiện tại như MainWindow.
- Adapter chuyển từng lát cắt hình dọc thành đối tượng rời rồi dịch đúng Offset đã bố trí; xuất tên `(Đoạn i/n)`, break line, mặt cắt tương ứng và khung/dấu góc. Không tạo block hoặc XCLIP. Các cờ chỉ-preview của tên đoạn, break line, mặt cắt và guides chỉ được bỏ trên bản sao xuất CAD.
- LINE/POLYLINE thẳng cắt bằng giao hình học; chữ nằm trọn giữ TEXT. Chữ/đường cong/vùng tô giao biên lấy từ renderer DrawingVisual chung rồi chuyển thành contour polygon rời, giữ các lỗ/đảo; đường cong làm phẳng với sai số 0,05 mm mô hình. Không sửa giá trị DIM, model, thiết lập hoặc nguồn preview. Bulge giao biên và đối tượng renderer chưa hỗ trợ trả lỗi thay vì xuất thiếu nét.
- Giữ bản gốc tại vị trí cũ, các vùng chia bên phải theo thuật toán hiện có. Bounds đã xếp HIDDEN, không gian vẽ BORDER, ô góc KHONG_IN; mọi primitive của cùng dầm giữ chung gốc/ID tầng và dầm để liên kết cập nhật DWG. Dầm không chia được giữ bản gốc và trả lý do qua msg_error.
- ODA gọi adapter này ở luồng nhập JSON và dựng lại dầm cập nhật. Không sửa backend KSD hoặc thư viện dùng chung. Kiểm chứng bằng renderer WPF thật và CAD host giả lập; chưa kiểm chứng chèn trực tiếp vào DWG trong KSD native.
- Kiểm chứng luồng ODA sau khi dùng ngữ cảnh toàn tầng: kiểm tra chia/xuất rời đạt 1.594 điều kiện, nhập/chọn/ghép tầng đạt 20 điều kiện và cập nhật dầm qua mock CAD/IPC đạt 57 điều kiện. Core/ODA build Debug thành công. Các cảnh báo thư viện dùng chung giữ nguyên; xem TONG_HOP_CHUC_NANG của ODA về giới hạn kiểm thử editor cũ và DWG native.

## Kiểm tra thay đổi và xác nhận cập nhật dầm sang KSD — 30/10/2026

- Bấm Cập nhật tự lưu và quét khác biệt trước, mở View danh sách dầm thay đổi (tên, số lần triển khai, layout); chỉ gửi thay hình sau nút xác nhận. Hủy/đóng không cập nhật DWG; không có khác biệt thì thông báo.
- Lưu dấu dữ liệu nguồn/thiết lập trong XData liên kết khi chèn; đối chiếu từng lần triển khai, bỏ qua bản không đổi và bản cũ chưa có dấu (kèm thông báo). Sau xác nhận kiểm tra lại dấu cũ/mới, handle mốc và layout; không tự cập nhật thêm lần triển khai mới ngoài danh sách đã xác nhận.
- Build Debug core/app/ODA đạt. 100 kiểm tra CAD giả lập/IPC, 14 kiểm tra View WPF thật/localhost và 11 kiểm tra tự lưu đạt. Chưa kiểm chứng DWG native; cần nạp core/ODA mới. Không sửa KSD/thư viện chung; chi tiết tại THUAT_TOAN_TIM_DAM_CAP_NHAT.md ở core.

## Bố trí hàng mặt cắt theo mẫu tham chiếu — 30/10/2026

- Theo yêu cầu đã duyệt: căn cùng đỉnh bê tông và tâm tiết diện trong các ô cùng rộng/cao; đáy khung thẳng hàng. Mỗi mặt cắt đặt DIM ngang và tên theo bounds nội dung riêng, không căn các tên xuống đáy mặt cắt cao nhất. Khung chung lấy giá trị lớn nhất giữa khung RBS hiện có và bounds primitive thực của hình/ghi chú/DIM/tên, có khoảng trống theo chiều cao chữ.
- Align_Row tái sử dụng xếp ghi chú theo vai trò/độ sâu hiện có và kiểm tra va chạm; chỉ dịch chân DIM, không đổi điểm đo. Renderer ghép hàng chỉ tịnh tiến nguyên cụm mặt cắt, không sửa tiết diện, model, số lượng/đường kính/tuyến thép hoặc số hiệu.
- Hồi quy đúng cặp 300x1300/300x700 (2Ø18, ba/một hàng giữa, chuỗi đai 200/150), cùng 220x800/220x400 và 250x1200/250x600 ở 1:10 và 1:25: 3.009 checks đạt. Kiểm tra độc lập dùng primitive DIM thật phân biệt DIM cha, soát glyph/nét của ghi chú, DIM, trục và tên; kiểm tra bounds nằm trong khung, đỉnh/đáy ô chung, điểm đo không đổi và nút thép chỉ tịnh tiến cứng. Đã xem ảnh WPF thật tại Tests/artifacts/RBS-note-layout/unequal-300-1300-700.png. Trường hợp 300x1300/1:50 với ba hàng giữa và chuỗi đai 200/150 còn bị từ chối do va chạm; kiểm tra bảo đảm trả lỗi/không trả bản vẽ dở và không sửa thép để ép đạt.
- Core/app/ODA build Debug đạt. Hồi quy kết nối/import đạt 136/20 checks; bộ editor tổng hợp dừng ở fixture cũ gọi btnFullBeam không còn trong vMain_RBS, độc lập phần bố trí này. Không sửa View để thỏa fixture cũ; bổ sung chẩn đoán tên nút thiếu trong harness. Chưa xác minh trực tiếp trong KSD.

## Tiến trình khi bật bảng thống kê — 30/10/2026

- Bấm icon Show để bật bảng dùng Progress chung của Main: đọc thiết lập, dựng dữ liệu/lập bảng theo tên từng dầm và hiển thị bảng. Thanh tiến trình cập nhật số dầm đã hoàn tất trên tổng số dầm trong phạm vi đang chọn.
- Trong lúc xử lý, Main bị khóa; Progress luôn đóng và trạng thái Main được khôi phục khi hoàn tất hoặc có lỗi. Thao tác tắt bảng/Esc giữ hành vi hiện có.
- Core cung cấp callback tùy chọn trên Try_Render_Floor; không đổi cách thu thống kê, dữ liệu nguồn, phạm vi chọn hoặc viewport chính.
- Kiểm chứng: build Debug core/kcs_rcb_app/ODA đạt; 116 kiểm tra lõi thống kê và 29 kiểm tra panel Main đạt. Quan sát cửa sổ Progress thật trong test WPF xác nhận thông báo thiết lập/hiển thị, tên D1/D2, khóa Main và khôi phục sau khi Progress đóng. Các cảnh báo thư viện dùng chung có sẵn vẫn còn.

## Thống kê nền và lưu bảng theo từng dầm — 30/10/2026

Mục này thay thế cơ chế Show dựng lại thống kê qua cửa sổ Progress và thông tin Chưa lưu/Lưu lần cuối trên thanh đáy đã mô tả trước đó.

- Sau khi xác nhận thêm dầm RCB/RBS/mẫu đơn giản, sửa dữ liệu có ảnh hưởng hoặc copy dầm, Main đối chiếu chữ ký để xếp riêng dầm thiếu bảng/hết hiệu lực. Dữ liệu không đổi không chạy lại. Dự án cũ chưa có bảng được bổ sung bằng cùng hàng đợi nền.
- Mỗi dầm giữ Schedule riêng gồm dòng CTK, đường thanh tự do và primitive của bảng có header/thân bảng. Show đọc các bảng đúng phiên bản; toàn tầng ghép theo thứ tự dầm, dùng một header. Chờ/lỗi phải xóa phần hiển thị cũ và ghi rõ trạng thái, không trình số liệu cũ như kết quả mới.
- Hàng đợi chạy tuần tự bằng chế độ --schedule-worker của chính executable kcs_rcb_app, nhận/trả dữ liệu qua pipe UTF-8. Worker không mở Main, không đọc/ghi cấu hình người dùng; dùng cùng lõi CTK/render trên bản chụp dữ liệu và môi trường. Renderer có biến module được cô lập khỏi tiến trình giao diện để người dùng tiếp tục làm việc.
- Chữ ký gồm model/RBS, tên, số lượng, thiết lập, mẫu ghi chú, cấu hình KCS và môi trường kỹ thuật; bỏ bản chụp thép dẫn xuất/cache và màu giao diện. Chỉ nhận kết quả đúng phiên dự án, dầm còn tồn tại và phiên bản mới nhất được yêu cầu. Thay dự án/đóng Main dừng worker do hàng đợi sở hữu; không nhận kết quả muộn. Thống kê lỗi giữ dầm, báo lỗi trên trạng thái; không thử lại vô hạn cùng dữ liệu lỗi.
- Kết quả hoàn tất được giữ trong bộ nhớ và đánh dấu cần lưu. Lệnh Lưu chờ hàng đợi hiện tại rồi ghi Schedule cùng JSON dự án, không tự ghi tệp dự án sau từng tác vụ. Bảng còn hợp lệ sau mở lại được dùng trực tiếp; thay thiết lập/dữ liệu thì dựng lại. Nếu thống kê lỗi, dầm vẫn được lưu theo quy tắc kiểm tra dự án hiện có; bảng cũ không được dùng như bảng mới.
- Thanh trạng thái ở góc dưới ngoài cùng bên trái: nền xanh đen, viền/glow cyan, vòng phân đoạn xoay và vệt sáng chạy trên thanh tiến trình. Hiển thị tên dầm, thứ tự/tổng tác vụ và phần trăm hoàn tất; hoàn tất chuyển xanh ngọc rồi thu về Sẵn sàng, lỗi chuyển cam. Bỏ nhãn Chưa lưu/Lưu lần cuối; giữ cơ chế dirty/Lưu của dự án. Không thêm Style/ControlTemplate/theme hoặc sửa thư viện dùng chung.
- Dữ liệu bảng là primitive đóng gồm Line/Text/Polyline, không dùng TypeNameHandling từ tệp ngoài. Cache preview chính loại Schedule khỏi chữ ký để nhận thống kê không làm dựng lại bản vẽ dầm. Không sửa KSD, giao thức triển khai hoặc cấu tạo thép.
- Kiểm chứng triển khai: core/kcs_rcb_app/ODA build Debug thành công. 134 kiểm tra CTK RCB (chín mẫu đơn giản và dầm đầy đủ), 116 kiểm tra thống kê RBS, 69 kiểm tra Main/worker và 11 kiểm tra lưu trước cập nhật đạt; hồi quy bố trí mặt cắt đạt 3.009 checks. Bố cục Main đạt tại 680×520, 700×760, 900×760 và 1100×760.
- Kiểm tra Main dùng executable worker thật, gồm xác nhận thêm/sửa/không đổi, copy độc lập, sửa liên tiếp chỉ nhận mới nhất, xóa dầm, đổi dự án, đóng Main, lỗi giữ dầm, Save khi còn tác vụ chờ và mở lại không cần chạy worker. Bảng ghép sau lưu/đọc khớp renderer trực tiếp về loại primitive, số liệu, chữ và tọa độ trong sai số 0,0000001 mm. Đã xem ảnh WPF thật trạng thái chạy/lỗi tại kcs_rcb_app/Tests/artifacts/schedule-panel/schedule-background-running.png và schedule-background-error.png, cùng ảnh thu nhỏ. Kiểm chứng này là WPF/worker cục bộ; không chạy phiên KSD trực tiếp. Còn các cảnh báo thư viện chung có sẵn.
## Trạng thái thống kê ba dòng theo từng thanh — 30/10/2026

- Thay khung neon/vòng xoay/phần trăm bằng ba dòng trên nền thanh đáy theo ảnh người dùng: chấm xanh lá + Đã thống kê xong, chấm xanh dương + Đang thống kê (chữ đậm), chấm xám + Thanh tiếp theo. Căn cụm dưới danh sách dầm, giữ ComboBox phạm vi bên phải, chữ dài có ellipsis/tooltip.
- Worker phát các khung JSON tiến độ qua stdout trong lúc dựng dòng CTK thật: số hiệu vừa xong/đang dựng/tiếp theo lấy từ danh sách rows đã thu; chỉ báo một lần cho bảng có header, không lặp khi dựng thân bảng lưu. Giai đoạn render nguồn ghi Đang chuẩn bị; cuối ghi Đang hoàn thiện/đã cập nhật. Không mô phỏng số hiệu hoặc kéo dài tác vụ để trình diễn.
- Hàng đợi đọc tiến độ và kết quả cuối riêng qua pipe, lọc phiên dự án và chữ ký dầm trước khi cập nhật UI. Mỗi callback chụp ba nhãn độc lập để không bị thay bởi vòng đọc tiếp theo. Giữ cơ chế chạy nền, lưu cache, loại kết quả cũ và báo lỗi.- Kiểm chứng: core/kcs_rcb_app/ODA build Debug đạt; 72 kiểm tra Main/worker và 134 kiểm tra lõi CTK đạt. Kiểm tra worker thực với dầm hai số hiệu và RBS nhiều số hiệu; xác nhận ba nhãn trên UI khớp payload và chụp ảnh thật tại kcs_rcb_app/Tests/artifacts/schedule-panel/schedule-three-status-rows.png. Đã xem ảnh ba dòng xanh lá/xanh dương/xám; bộ bố cục Main đạt tại 680×520, 700×760, 900×760 và 1100×760. Các cảnh báo thư viện chung có sẵn vẫn còn.
## Chỉ hiện trạng thái khi thống kê đang chạy — 30/10/2026

- Cụm ba dòng mặc định Hidden; chỉ hiện khi worker bắt đầu tác vụ. Giữ hiển thị giữa các thanh/dầm trong hàng đợi và ẩn ngay khi hàng đợi kết thúc, kể cả kết thúc do lỗi. Không giữ thông báo hoàn tất; ComboBox phạm vi vẫn hiện. Giữ ổn định chiều cao thanh đáy để không làm dịch viewport khi ẩn/hiện.
- Khi bắt đầu lô mới, xóa nhãn thanh đã xong của lô trước. Lỗi vẫn được giữ trong hàng đợi và panel thống kê khi Show, không thay cơ chế lưu dữ liệu.
- Kiểm chứng: kcs_rcb_app build Debug đạt; 76 kiểm tra Main/worker đạt, gồm ẩn trước khi chạy, hiện trong tiến độ từng thanh, ẩn ngay sau hoàn tất hoặc lỗi và giữ nguyên pan/zoom canvas chính.

## Chuẩn hóa viết tắt RCB/RBS/CTK — 31/10/2026

- Đổi đồng bộ chữ viết tắt trong tên CLR, biến, control, handler và các caller ở ba project kcs_rcb_app/core/ODA; cập nhật reflection, XAML, tên file liên quan, project và các bộ kiểm tra. API chính dùng RCB_Import, RCB_Design, RCB_Api, RCB_Api_Stop, RCB_Extract, RCB_Extract_Send, RBS_Draw; các từ còn lại theo quy tắc tên hàm hiện có.
- Đổi RBSInput, RBSSchedule, CTKSchedules và clsRBS_CTKExport, giữ khóa JSON cũ RbsInput/RbsSchedule/CtkSchedules bằng JsonProperty. Chuẩn hóa tên khóa trong chữ ký cache theo định dạng đã lưu để không làm mất hiệu lực bảng thống kê chỉ do đổi tên CLR.
- Giữ tên project/assembly/namespace kcs_rcb_core, kcs_rcb_oda, tên tệp cấu hình/định dạng trao đổi, tài nguyên ảnh và các giá trị giao thức có sẵn. Không sửa thư viện chung hoặc KSD. Caller đã biên dịch ở ngoài ba project cần build lại với tên API CLR mới.
- Kiểm chứng: build Debug core/kcs_rcb_app/ODA đạt; kiểm tra reflection xác nhận chính xác 7 API công khai RCB_Import/RCB_Design/RCB_Api/RCB_Api_Stop/RCB_Extract/RCB_Extract_Send/RBS_Draw. 136 kiểm tra CTK RCB (gồm đọc/ghi khóa JSON RbsInput cũ), 116 kiểm tra RBS, 63 kiểm tra sửa dầm theo lô, 13 kiểm tra xuất RBS và 3.009 kiểm tra bố cục đạt. MainLayout đạt ở 680×520, 700×760, 900×760, 1100×760.
- Giới hạn kiểm tra tổng hợp của checkout hiện tại: SchedulePanel dừng vì borScheduleStatus không tồn tại lúc chạy (cụm XAML và code cập nhật trạng thái đang comment); CadConnection -ImportOnly dừng ở điều kiện all floor entities included khi so số entity bản ghép với hai nguồn split. Không mở lại code đang comment hoặc thay thuật toán import để ép các fixture này đạt trong yêu cầu đổi tên. Các thay đổi của lượt này chỉ đổi cách viết tên, giữ hợp đồng JSON và cập nhật tham chiếu/tài liệu.

## Khôi phục chân chung theo RCB_NET cũ — 31/10/2026

- Thay thế quy tắc +100 mm từng đoạn ở trên theo yêu cầu mới. Chuỗi DIM gia cường TOP và đoạn L1 Type3 nối cùng hàng dùng chung Y chân = max biên toàn dầm/gối được xét + 10 × DrawScale, không còn dò biên tại X1/X2 hoặc kẹp khoảng cách tối thiểu 100 mm. Đường DIM cao hơn chân 2,4 × chiều cao chữ đã nhân tỷ lệ. Khôi phục đúng công thức Get_Y_Limit/Set_Parameter/Draw_Top_Dim/Add_DimX của RCB_NET.
- DIM ngoài phía dưới giữ chân chung = min biên đang xét − 10 × DrawScale. Hàng gối/vùng đai thấp hơn chân 3,2 × chiều cao chữ (2,4 khi ghi chú trên DIM); hàng tổng nhịp thấp hơn chân 6,4 × chiều cao chữ. Dầm móng vẫn xét chiều dày lớp lót như trước. DIM thép dưới trong thân dầm là nhóm riêng, giữ nguyên.
- Loại helper căn chân theo bê tông cục bộ và cờ alignToConcreteTop; cập nhật hai caller cùng hàng trên. Giữ X1/X2, giá trị đo, loại Dimension_X, hệ số đo, mốc gia cường, model/cấu tạo thép, renderer DIM chung và KSD.
- Hồi quy thay yêu cầu +100 mm bằng chân chung toàn cục: dầm phẳng/xiên/giật cấp, gối nhô, vùng xa cao hơn, hai hướng, dịch gốc và tỷ lệ 1/10/25/50. Có đoạn 350/250, kiểm tra hai hàng dưới với cả hai chế độ ghi chú đai, tọa độ/chữ từ renderer thật và dữ liệu nguồn không đổi. 549 kiểm tra chuyên biệt đạt. Đã render dầm đầy đủ mặc định cùng các ca hình học chuyên biệt bằng core/WPF thật; đây không phải tệp dầm gốc trong ảnh người dùng. Không dùng ảnh imagegen làm chứng cứ kiểm thử và chưa mở DWG thật trong KSD.
- Kiểm chứng cuối: core/kcs_rcb_app/ODA build Debug đạt; 549 ca chân DIM và 1.101 ca chia/bố trí/render đạt trên bộ kiểm tra hiện hành. Đã xem ảnh renderer WPF thực: kcs_rcb_app/Tests/artifacts/upper-dim-foot/legacy-full-beam.png, legacy-full-beam-detail.png và legacy-top-bottom-raised.png. Ảnh chi tiết là vùng đầu dầm mặc định được phóng bằng viewport, không chỉnh sửa bitmap.

## Tỷ lệ mặt đứng riêng từng dầm và tỷ lệ mặt cắt độc lập — 31/10/2026

- Menu Cài đặt của vRCB_BeamDesigner có ô Tỷ lệ mặt đứng 1:, nhận số nguyên dương bằng Enter hoặc khi rời ô. Giá trị thay đổi lưu tại DrawingScaleOverride trong model từng dầm, đi cùng dự án/phiên và bản sao dầm; không ghi đè tỷ lệ chung. Hỗ trợ Undo/Redo, kiểm tra lại khi Hoàn thành; hủy không thay dầm nguồn.
- Thiết lập chung → Thông số khác → Tỷ lệ và mặt cắt có hai ô riêng: Tỷ lệ mặt đứng 1: và Tỷ lệ mặt cắt ngang 1:. DrawScale giữ vai trò mặc định mặt đứng; SectionDrawScale điều khiển mặt cắt ngang. Dầm cũ chưa có tỷ lệ riêng dùng mặc định chung. Cấu hình cũ thiếu SectionDrawScale tiếp nhận DrawScale khi chuẩn hóa để giữ bản vẽ cũ.
- Designer, preview Main nhiều dầm và bản vẽ xuất dùng tỷ lệ mặt đứng hiệu lực của từng dầm; tên cấu kiện thể hiện đúng tỷ lệ khi bật tùy chọn hiện có. Mặt cắt ngang luôn dùng tỷ lệ chung độc lập. Dùng renderer và cache hiện có; đổi tỷ lệ không sửa tiết diện, cấu tạo, số lượng hoặc chiều dài thép. Khôi phục thiết lập tạm sau render cả khi lỗi.
- Kiểm chứng: 54 kiểm tra chuyên biệt bằng core/WPF thật đạt (hai tỷ lệ, nhiều dầm khác tỷ lệ, lưu/đọc JSON, bản sao, đầu vào sai, Undo/Redo, hủy và xác nhận không đổi bảng thép). Hồi quy đạt 469 kiểm tra giao dịch thiết lập chung, 136 thống kê RCB, 116 thống kê RBS và 549 chân DIM. Đã xem ảnh popup, hai trường thiết lập và kết quả renderer tại Tests/artifacts/drawing-scale; chưa kiểm chứng mở DWG thật trong KSD. Không sửa thư viện chung hoặc KSD.

## Không gian vẽ 1:1 và tỷ lệ khung tên triển khai — 31/10/2026

- Thay cách hiển thị B/H trực tiếp theo mm mô hình trước đó: Thiết lập chia dầm nhập B/H không gian vẽ trên khung tên theo mm ở tỷ lệ 1:1, có ô Tỷ lệ khung tên triển khai 1: riêng. B/H vẫn hỗ trợ biểu thức/Enter. Ví dụ B = 297, H = 210, tỷ lệ khung tên 25 tạo vùng triển khai 7425 × 5250 mm.
- Không thêm trường JSON: SplitDrawing.B/H lưu kích thước 1:1, SplitDrawing.Scale lưu tỷ lệ khung tên. Dữ liệu cũ giữ nguyên B × Scale và H × Scale; màn hình nay hiện 297/210/25 thay cho 7425/5250. Chỉ nhận cấu hình khi Hoàn thành; nhập trước khi nhận không sửa nguồn.
- Adapter Try_Create_Settings_From_Title_Block quy đổi để kiểm tra bằng Try_Create_Settings_From_Space hiện có rồi trả dữ liệu giấy để lưu. Main và luồng xuất sang KSD tiếp tục dùng adapter không gian vẽ, giữ kích thước vùng triển khai khi tỷ lệ dựng hình thay đổi. Tỷ lệ khung tên không đổi tỷ lệ mặt đứng/mặt cắt, hình học hoặc cấu tạo thép; hệ số khung riêng từng dầm và quy tắc sắp xếp/số dòng giữ hành vi hiện có.
- Kiểm chứng: core/kcs_rcb_app/ODA build Debug đạt, còn cảnh báo thư viện có sẵn. 27 kiểm tra chuyên biệt đạt qua Run-SplitDrawingTests.ps1 -TitleBlockOnly: B/H 1:1, hai tỷ lệ độc lập, quy đổi đúng một lần, JSON cũ/mới, dữ liệu sai/tràn số, vùng triển khai với tỷ lệ 25/50, DIM/nội dung nguồn không đổi, nhận form thật và mở lại khi tỷ lệ dựng thay đổi. Đã xem ảnh WPF thật kcs_rcb_app/Tests/artifacts/title-block-scale/split-title-block-settings.png. Chưa mở DWG thật trong KSD; không sửa thư viện chung hoặc KSD.
- Giới hạn hồi quy toàn bộ của checkout hiện tại: Run-SplitDrawingTests.ps1 dừng ở kỳ vọng từ chối khung H=140, trong khi renderer hiện trả kết quả thành công và không có lỗi. Ca này chạy trước adapter/UI mới; lượt này không thay thuật toán bố trí hoặc ngưỡng chiều cao để ép ca đạt. Không báo toàn bộ bộ hồi quy đạt.


## Chọn nguyên dầm và tỷ lệ riêng trên Main — 31/10/2026

- Đã bỏ K.khung khỏi giao diện, dữ liệu JSON mới và tác động nhân kích thước khung; trường cũ được bỏ qua khi mở. Click bounds dầm gốc hoặc hàng bản chia chọn cùng dầm nguồn, giữ phạm vi đang xem, đồng bộ dòng danh sách và hiện viền chọn riêng trên preview.
- Ô Tỷ lệ 1/ trên Main áp dụng bằng Enter cho dầm chọn, gồm hình dọc/mặt cắt; giữ B/H, thép và tỷ lệ dầm khác. Dầm chưa có override dùng thiết lập chung. Cùng dữ liệu đi qua preview/chia/CAD và lưu dự án; lỗi dựng/chia giữ nguyên đầu vào và bản vẽ đã nhận, không tự lưu theo thời gian.
- Dựng lại phần chia hiện có và sắp lại các hàng theo bounds, giữ lựa chọn nguồn cả sau pan/zoom. Bổ sung các bản gốc chưa chia khi xem toàn tầng. Dùng lại renderer/core hiện có, không sửa KSD hoặc thư viện dùng chung.
- Build core/app/ODA đạt; kiểm chứng WPF, JSON, payload CAD, rollback và ảnh tại Tests/artifacts/beam-scale-main/main-beam-scale.png. Chi tiết kiểm tra đạt và ca hồi quy chia cũ thất bại cả trên baseline ghi tại kcs_rcb_core/THUAT_TOAN_SAP_XEP_DAM.md; chưa kiểm chứng DWG native.

## Tỷ lệ hình dọc và hàng mặt cắt độc lập trên Main — 31/10/2026

- Click hình dọc mở control Hình dọc; click toàn hàng mặt cắt mở control Mặt cắt, kể cả bản sau chia cùng dầm nguồn. Chỉ hiện sau click vùng, ẩn khi mở Main, chọn danh sách hoặc click ngoài vùng. Viền chọn bao đúng vùng, không bao toàn dầm.
- Hai tỷ lệ lưu riêng: Enter ở vùng nào chỉ đổi vùng đó, giữ B/H/thép và tỷ lệ vùng còn lại/dầm khác. Tiếp tục dựng thử, sắp bounds, giữ kết quả cũ khi lỗi và dùng cùng tỷ lệ trong preview/chia/JSON/payload CAD. Không có K.khung, không thêm chế độ hoặc tham số UI mới.
- BeamOwner giữ cờ vùng qua primitive preview để pick đúng DIM/chữ và mặt cắt; API cũ được giữ tương thích. 56 kiểm tra luồng Main, 54 tỷ lệ độc lập, 117 chia tại trục/tự do và bốn kích thước Main đạt. Ảnh main-beam-scale.png/main-section-scale.png trong Tests/artifacts/beam-scale-main; chi tiết tại kcs_rcb_core/THUAT_TOAN_SAP_XEP_DAM.md. Không sửa KSD hoặc thư viện chung, chưa kiểm chứng DWG native.


## Nhãn tỷ lệ phương án D luôn hiển thị trên Main — 31/10/2026

- Mỗi vùng hình dọc/hàng mặt cắt hiện tên vùng nhỏ, tỷ lệ hiệu lực lớn màu trắng và vạch nhấn xanh nhạt ở góc trên trái. Nhãn luôn hiện; control nhập chỉ mở khi click đúng vùng và chỉ đổi tỷ lệ vùng đó. Áp dụng cả bản chia cùng dầm nguồn; dầm RBS chỉ có vùng mặt cắt.
- Nhãn đi theo pan/zoom, giữ cỡ chữ giao diện; Fit chừa chỗ phía trên. Đây là lớp hiển thị Main, không sửa model/hình học hoặc thêm chữ vào payload CAD. Không sửa KSD hoặc thư viện chung.
- Build Debug app, 68 kiểm tra chọn vùng/tỷ lệ/nhãn/rollback và kiểm tra bố cục Main ở bốn kích thước đạt. Đã xem ảnh WPF thật tại Tests/artifacts/scale-D-production/main-D-always.png và main-D-sections.png của kcs_rcb_app. Bộ kiểm tra phím tắt bổ sung dừng do NullReferenceException của harness, chưa được xác nhận đạt trong lượt này. Chi tiết tại kcs_rcb_core/THUAT_TOAN_SAP_XEP_DAM.md.

## Chia tại trục giữ đủ gối — 31/10/2026

- Giữ đủ gối trong cả hai đoạn; break line đặt ngoài mép gối 6 × tỷ lệ (150 mm ở tỷ lệ 25), tham khảo RCB Net. Lấy mép gối từ hình học thực, gồm gối lệch trục. Vùng logic tại trục vẫn dùng cho điều kiện thép/mặt cắt; vùng hình và DIM gối mở rộng riêng.
- Đo lại bounds sau mở rộng, giữ đủ chỗ trong B/H; NativeDrawing là đầu ra chung của preview và KSD. Không thay thuật toán chia Tự do hoặc liên kết cập nhật dầm.
- Build core/RCB/ODA đạt; 309 kiểm tra chia và xuất vị trí break line, 193 kiểm tra trình bày DIM đạt. Ảnh thật: giu-du-goi-da-trien-khai.png tại thư mục visualization của phiên. Chưa kiểm chứng DWG native. Bộ SplitImport tổng quát còn kỳ vọng cũ về hệ số K riêng từng dầm (core hiện dùng khung chung); khi đối chiếu tiếp còn assertion tiến trình Success. Không đổi nghiệp vụ ngoài phạm vi giữ gối để đáp ứng những assertion này.
- Cập nhật nét preview kcs_rcb_app (31/10/2026): thép dọc 0,5 mm, thép đai 0,2 mm qua palette Light/Revit/Dark trên bản sao hiển thị; không sửa dữ liệu CAD nguồn, KSD hoặc thư viện chung. Chi tiết tại THUAT_TOAN_SAP_XEP_DAM.md, mục Chốt bề dày nét cốt thép.
## Giảm lag Designer khi hover và vẽ lại — 31/10/2026

- Designer dùng clsRCB_CachedDrawingVisual cho hình chính và mặt cắt: tái sử dụng glyph vector khi nội dung/font/vị trí/màu/ký hiệu/culture không đổi; hình học vẫn gọi renderer chung. Tách cơ chế cache đã có ở Main thành một lõi trong core để Main và Designer dùng chung, không sao chép thuật toán hoặc sửa thư viện chung.
- Hover cùng tập primitive và cùng viewport không dựng lại nền ghi chú/toàn cảnh. Bỏ cache hover khi xóa preview, thay bản vẽ, mouse-up hoặc rời vùng; đổi viewport/tập hover tự làm mất hit. Màu và độ dày tạm vẫn được phục hồi trong Finally.
- Adapter chữ preview sao chép tường minh các thuộc tính, tách điểm chèn và metadata thay cho JSON toàn primitive. Giữ renderer đo chữ và dữ liệu nguồn; không giảm chữ, nét hoặc bỏ kiểm tra bố trí.
- Phần dựng hình học/mặt cắt và kiểm tra ghi chú sau sửa thông số vẫn chạy đầy đủ, chưa chuyển sang tác vụ nền. Không kết luận mọi độ trễ mở/sửa dầm đã được loại bỏ. Không sửa KSD.
- Kiểm chứng Run-SpaceProfileTests.ps1 -Verify -AppTheme: 300650 assertion đạt, gồm tương đương kết quả cold render, sửa hình học/tỷ lệ, lỗi giữ cache, Undo/Redo, đối chiếu pixel cache với renderer gốc trước/sau đổi chữ/vị trí/màu và zoom, hover đổi/không đổi, adapter giữ dữ liệu và tách điểm chèn. Số assertion là kiểm tra chi tiết dữ liệu, không phải số ca hình học độc lập.
- Mẫu dầm bốn nhịp và palette Revit: đo cùng dữ liệu repaint native 13,791 ms so với cache 1,801 ms/khung; hover không đổi 0,0019 ms/sự kiện; chuyển chữ preview JSON 5,553 ms so với adapter 0,659 ms/lượt. Đây là đo cục bộ, không phải cam kết tốc độ trên mọi máy. Luồng sửa thép hoàn chỉnh vẫn khoảng 0,30–0,43 giây ở mẫu này; chưa chứng minh tăng tốc toàn bộ thời gian mở form.
- Đã xem ảnh WPF thật Tests/artifacts/space-profile/designer-space.png. Không thay mô hình dự án người dùng; bộ kiểm tra gỡ lưu kích thước form. Kết quả Main sau tách cache được kiểm tra riêng bằng Run-BeamScaleMainTests.ps1.
- Kiểm chứng cuối: core/kcs_rcb_app/ODA build Debug đạt, 74 kiểm tra Main sau dùng chung cache đạt. Các cảnh báo reference và lambda thư viện có sẵn vẫn còn; không sửa chúng trong phạm vi tối ưu này.

## Tối ưu mở Designer và sửa thông số, giữ kiểm tra hình học — 31/10/2026

- Hai luồng kiểm tra mặt cắt Arrange_Notes_Ex_Validate và Validate_Drawing dùng cache PathGeometry theo tọa độ hai đầu đoạn trong từng lượt kiểm tra. Mỗi vùng nét chỉ dựng một lần; mọi cặp đoạn–glyph vẫn gọi phép giao WPF với cùng bề dày và dung sai. Cache không sống qua lần dựng hoặc lần chỉnh sửa khác, không thay quy tắc ở tọa độ lớn.
- FitDrawing/FitSectionDrawing dùng clsRCB_TextMeasure hiện có để tái sử dụng phép đo chữ đúng nội dung, font, vị trí và tỷ lệ; không thay bounds kỳ vọng hoặc bỏ thành phần bản vẽ.
- Khi vùng mặt cắt đang ẩn/đang xem 3D, Designer tiếp tục dựng và kiểm tra toàn bộ mặt cắt nhưng chưa nạp palette/primitive, Fit hoặc Draw viewport mặt cắt. Lần hiện tiếp theo nạp nguồn mới nhất đã chấp nhận; lỗi dựng giữ nguyên nguồn đã nhận và trạng thái chờ. Không thêm chế độ, nút hay tham số; không sửa KSD hoặc thư viện chung.
- Kiểm chứng hình học: 1.008 cặp đối chiếu trực tiếp phép giao WPF gốc, có 446 cặp chạm và 562 cặp tách rời; gồm chữ nhật/ellipse xoay, nét đứng/ngang/chéo/đoạn suy biến, sát biên và tọa độ đến 1.000.000 mm. Giữ nguyên kết quả làm tròn WPF ở tọa độ lớn; không dùng loại trừ theo bounds để thay phép giao. Bộ bố trí mặt cắt đạt 3.009 kiểm tra.
- Run-SpaceProfileTests.ps1 bổ sung đo mở form sau khi Loaded và Dispatcher đã xử lý, giữ Application hoạt động qua nhiều lần mở. Đã kiểm tra khi viewport ẩn: nguồn mặt cắt vẫn được render/đối chiếu cold, chưa nạp viewport; hiện lại nhận đúng nguồn chờ mà không render model thêm lần nữa; dữ liệu không hợp lệ vẫn bị từ chối và giữ nguồn đã chấp nhận. Bộ Main đạt 74 kiểm tra; core/app/ODA build Debug đạt, còn cảnh báo thư viện/reference có sẵn.
- Đo riêng trên cùng mẫu bốn nhịp và palette Revit, vùng mặt cắt ẩn: trung bình năm lần mở lại 470,002 → 423,595 ms (khoảng 10%); trung bình tám thao tác Space bố trí thép 321,110 → 254,826 ms (khoảng 21%); bước dựng mặt cắt 92,148 → 48,412 ms. Lần mở đầu 1529,925 → 1512,919 ms chưa cải thiện rõ. Đây là số đo cục bộ, không suy rộng sang mọi kiểu sửa thông số hoặc mọi máy.
- Tách lượt đo thời gian khỏi lượt hồi quy nặng để tránh thao tác kiểm tra làm thay trạng thái viewport trước khi đo mở lại. Dữ liệu: Tests/artifacts/space-profile/form-timing-before.csv, form-timing-after.csv và tệp .open.csv tương ứng; baseline là bản core trước tối ưu, giữ riêng trong artifacts/form-edit-baseline-bin. Ảnh WPF thật designer-space.png được kiểm tra riêng; chưa kiểm chứng DWG native.

## Tối ưu lần mở Designer đầu tiên — 31/10/2026

- Bỏ khởi tạo ucRCB_Concrete3D/viewport Helix trong XAML khi mở form 2D. Chỉ tạo control sau khi người dùng bật View 3D và dữ liệu bê tông/thép đã dựng hợp lệ; gắn vào concrete3DHost hiện có, giữ FindName("concrete3DPreview") và dùng lại cùng control khi bật/tắt trong phiên.
- Caller không gọi Refresh_Concrete3D khi vùng 3D đang ẩn; giữ toàn bộ pipeline dựng và kiểm tra hình học 2D/mặt cắt khi mở form. Không tạo thêm chế độ/nút hoặc chuyển việc kiểm tra sang sau khi người dùng bắt đầu chỉnh sửa. Phần khởi tạo viewport được chuyển sang lần bấm View 3D đầu tiên.
- Khôi phục lời gọi concreteViewport.Draw_Main(False) trong control của RCB trước khi ghép mesh thép: dựng lại đúng cảnh bằng API sẵn có, tránh thêm lại visual đã có cha khi mở 3D nhiều lần. Không sửa thư viện Helix dùng chung hoặc KSD.
- Bổ sung các mốc đo Open.Xaml/Clone/InitializeEditor/BindEditors/RecordState/EditorState/Loaded qua observer đo hiện có; mặc định không ghi tệp hoặc cấu hình, không thêm giao diện đo vào sản phẩm.
- Đo ba cặp tiến trình mới trên cùng mẫu bốn nhịp/Revit, vùng mặt cắt ẩn: trung bình lần mở đầu 1751,471 → 1635,469 ms (khoảng 6,6%). Các mẫu trước là 1624,885/1634,829/1994,699 ms; sau là 1531,366/1707,473/1667,569 ms. Kết quả dao động và có cặp không nhanh hơn, không coi đây là mức cải thiện bảo đảm hoặc đo sau khi khởi động lại Windows. Dữ liệu first-start-summary.csv và first-start-before/after-1..3.csv trong Tests/artifacts/space-profile; bản baseline riêng first-open-baseline-bin.
- Run-SpaceProfileTests.ps1 -AppTheme đạt 325944 assertion, bao gồm đầy đủ các kiểm tra renderer/hình học/rollback trước đó và luồng mới: form 2D chưa có Helix, lần bật 3D đầu tạo đúng control/mesh thép, giữ tra cứu theo tên, bật/tắt dùng lại control, model và bản vẽ 2D không đổi, các callback tiếp tục chạy sau mở lại form. Đây là số assertion dữ liệu chi tiết, không phải số ca hình học độc lập. Đã xem ảnh WPF thật Tests/artifacts/space-profile/designer-first-3d.png; chưa thử DWG native.
- Kiểm chứng cuối: core/app/ODA build Debug đạt; 41 kiểm tra Helix/RCB gồm dựng lại cảnh ổn định và 74 kiểm tra Main đạt. Các cảnh báo thư viện/reference có sẵn giữ nguyên; không sửa thư viện dùng chung.

## Tối ưu tiếp khởi tạo giao diện và render Designer đầu tiên — 31/10/2026

- Sáu editor nhịp/gối/cốt đai/bản sàn/dầm phụ–trụ/tên trục chưa được tạo khi chỉ mở form xem dầm. Lần mở panel chỉnh sửa mới tạo một bộ control, nối đúng các sự kiện hiện có, giữ FindName theo tên cũ và bind model đã nhận mới nhất. Các lần sau dùng lại control. Commit model, Undo/Redo và xóa lựa chọn vẫn làm việc trước khi editor tồn tại. Chi phí tạo editor được chuyển sang lần mở panel đầu; không thêm chế độ, nút hoặc tham số giao diện.
- Chuẩn bị metadata JSON một lần mỗi tiến trình bằng Task trong lúc dựng giao diện. Chỉ duyệt kiểu DTO/contract của DefaultContractResolver, không đọc model, tạo control hoặc dựng hình học; bỏ DependencyObject/Delegate, không áp dụng cho resolver tùy chỉnh. Đã đối chiếu Newtonsoft.Json 13.0 thực dùng trong .NET Framework: serializer mặc định dùng chung resolver có ThreadSafeStore/ConcurrentDictionary. Công việc này không được chờ trên UI và không thay pipeline kiểm tra model; lỗi chuẩn bị tùy chọn trả qua msg_error trong Task, đường render thật vẫn xử lý lỗi theo cơ chế hiện có.
- Align_Row tái sử dụng primitive DIM trong cùng giai đoạn đặt tên và kiểm tra cuối, sau khi dịch hàng DIM. Cache cục bộ theo đối tượng, hủy entry khi bắt đầu xử lý hàng đó và hết hiệu lực khi Align_Row kết thúc. Giữ nguyên renderer DIM, chữ/đường/dấu đầu, dữ liệu đo và toàn bộ phép kiểm tra cuối. Public Create_Preview_Drawing/Place_Title/Validate_Drawing giữ chữ ký và hành vi cũ khi không có cache.
- Đo ba cặp tiến trình mới trên mẫu bốn nhịp/Revit, mặt cắt ẩn: UI XAML trung bình 371,261 → 192,288 ms (khoảng 48%); tổng mở đầu 1574,740 → 1463,515 ms (khoảng 7%). Riêng bước Render.Total là 693,326 → 735,938 ms, chưa chứng minh giảm thời gian render đầu; một phần khởi tạo trước đây nằm trong editor được chuyển sang renderer. Số đo có dao động, không cam kết tốc độ cố định hoặc suy rộng mọi dầm/máy.
- Baseline là bản trước lượt tối ưu này trong Tests/artifacts/ui-render-baseline-bin. Các tệp ui-prepared-before/after-1..3.csv và ui-prepared-summary.csv lưu tại Tests/artifacts/space-profile. Snapshot .drawing.json của hình dọc và mặt cắt lần đầu khớp chính xác baseline ở cả ba cặp, độc lập với phép so sánh cold render trong cùng phiên. Phương án batch-copy JSON đã loại bỏ vì làm chậm render đầu; hàm deep copy hiện có giữ nguyên.
- Kiểm chứng: 325944 assertion luồng Designer/renderer/hình học/rollback và 48 kiểm tra mới về tạo editor muộn, giữ model khi bind, sự kiện sửa H, dữ liệu sai, chuyển nhịp/gối/trục, DIM 1:20/25/50, cache/invalidation và chuẩn bị metadata một lần đạt; bộ bố trí mặt cắt đạt 3009 kiểm tra. Các số assertion dữ liệu không phải số ca hình học độc lập. Đã xem ảnh WPF thật Tests/artifacts/space-profile/designer-lazy-geometry.png. Không sửa KSD hoặc thư viện dùng chung; chưa kiểm chứng DWG native.
- Kiểm chứng cuối với mặt cắt hiện: 325934 assertion nền và cùng 48 kiểm tra startup/DIM đạt. Core/app/ODA build Debug đạt; 74 kiểm tra Main và 41 kiểm tra Helix/RCB đạt. Các cảnh báo reference/lambda thư viện có sẵn không được sửa trong lượt này.


## Tối ưu riêng render dầm lần đầu — 01/11/2026

- Bỏ dựng cả cụm ghi chú nháp chỉ để lấy chiều dài đoạn ngang. Draw_Rebar_Note và bố trí cụm dùng chung phép đo glyph native qua clsRCB_TextMeasure, giữ font, width factor, chiều cao theo tỷ lệ, chiều dài tối thiểu và hai khoảng đệm 0,4h như trước. Không viết lại renderer chữ/DIM hoặc sửa model.
- Mỗi cụm ghi chú chỉ dựng hướng đầu khi cần; hướng đối diện được dựng khi hướng đầu không hợp lệ và dùng lại trong các lần thử dịch. Lazy chỉ sống trong một lần bố trí cụm; không dùng lại hình học giữa hai lần render/model. Giữ thứ tự thử, bản sao ứng viên, khoảng hở bê tông 100 mm, kiểm tra ký hiệu mặt cắt/DIM, giới hạn mảnh thép, khóa mũi móc M, vị trí lưu thủ công và chính sách báo lỗi hiện có. Toàn bộ pipeline kiểm tra hình học vẫn chạy trước khi chấp nhận kết quả.
- Bổ sung mốc đo riêng các bước ghi chú trên/dưới/K–K3/bố trí/đai và bounds chữ bị miss cache. Observer mặc định Nothing; không thêm control hoặc ghi log trong luồng sử dụng bình thường.
- Ba cặp tiến trình mới, mẫu bốn nhịp, theme Revit, viewport mặt cắt ẩn nhưng vẫn dựng/kiểm tra nguồn: Render.Total trung bình 675,432 → 658,506 ms (khoảng 2,5%); Render.Notes 242,802 → 236,148 ms; tổng mở 1344,542 → 1274,430 ms. Chênh lệch nhỏ và dao động giữa các lượt, chưa chứng minh mức tăng ổn định trên mọi dầm/máy. Một cặp đo chi tiết riêng vẫn có 321 lần miss bounds chữ ở cả hai bản do cache trước đó đã tái sử dụng phép đo; không tuyên bố giảm số phép đo native.
- Baseline lưu ở Tests/artifacts/first-render-baseline-bin; render-before/after-1..3.csv và first-render-summary.csv tại Tests/artifacts/space-profile. Snapshot hình dọc và mặt cắt lần đầu khớp chính xác baseline ở cả ba cặp, gồm primitive và metadata; không chỉ so sánh render nóng với cùng code mới.
- Kiểm tra riêng bổ sung đo chiều dài bằng Get_Bounds native độc lập ở bốn chiều cao chữ và hai chiều dài tối thiểu; kiểm chứng cụm đủ chỗ không dựng hướng thừa, hướng ngược được dựng khi cần, dịch X tái sử dụng cụm và vật cản kín vẫn bị từ chối. Đã xem ảnh từ WPF renderer thật designer-space.png. Không sửa KSD hoặc thư viện dùng chung; chưa kiểm chứng DWG native.
- Kiểm chứng cuối: core/app/ODA build Debug đạt; 325944 assertion nền Designer/hình học/rollback, 95 kiểm tra startup/DIM/ghi chú, 207 kiểm tra đánh số thép (có chín mẫu dầm nhanh) và 3009 kiểm tra bố trí mặt cắt đạt. Số assertion dữ liệu không phải số ca hình học độc lập. Cảnh báo reference/lambda thư viện có sẵn giữ nguyên.

## Giảm dựng lặp trong render dầm đầu tiên — 01/11/2026

- Các cụm I/M trong cùng lớp dùng chung dictionary primitive DIM native của đúng lượt bố trí; K/K3 trên/dưới dùng dictionary riêng trong lượt bố trí K/K3. Truyền cache tường minh qua các hàm con và tái sử dụng Create_Preview_Drawing_Ex_With_Dimensions hiện có, không viết lại renderer DIM. Nguồn DIM, môi trường dựng và điểm đo không đổi trong phạm vi này; dictionary tự hết vòng đời khi hàm trả về hoặc lỗi, không dùng qua lượt render khác. Ghi chú mới vẫn được xét như vật cản ở từng lần đặt cụm. Trên mẫu bốn nhịp Type3, bước ghi chú trên và dưới mỗi bước chỉ dựng 42 DIM native, đúng bằng số DIM nguồn, rồi dùng lại cho các cụm tiếp theo.
- Kiểm tra va chạm mặt cắt thu danh sách glyph/route/tick một lần thay vì lọc lại trong các vòng lặp. Mỗi đối tượng chữ/vòng chỉ tạo geometry một lần trong cùng lượt kiểm tra không sửa hình. Geometry và vùng nét cache được Freeze; vẫn giữ nguyên hình ellipse/rectangle, bounds native tại tọa độ thật, dung sai, mọi phép FillContainsWithDetail và thứ tự trả lỗi. Không thêm broad phase để bỏ cặp kiểm tra; sau khi dịch hình/đổi chữ sẽ vào lượt kiểm tra mới với cache mới.
- Mốc Render.DimensionPreview.Build đếm/đo đúng các lần thực sự gọi renderer DIM; Observer vẫn mặc định Nothing, không thêm UI hoặc log vận hành. Tất cả kiểm tra hình học, khoảng hở, bố trí ghi chú/DIM/trục/tên và rollback hiện có được giữ nguyên.
- Đo tiến trình mới với theme Revit, mẫu bốn nhịp, viewport mặt cắt ẩn nhưng vẫn dựng và kiểm tra nguồn: dầm thường ba cặp Render.Total 642,332 → 643,710 ms, chưa có cải thiện rõ; Type3 ba cặp 782,706 → 705,068 ms (khoảng 9,9%), Render.Notes 277,789 → 238,508 ms. Không suy rộng mức giảm này cho mọi dầm/máy vì số đo dao động và gồm chi phí khởi tạo runtime.
- Type4 ba cặp đầu có một lượt sau tối ưu chậm 1029,053 ms; đo thêm ba cặp có đảo thứ tự chạy đạt trung bình 701,927 → 682,076 ms. Ghi nhận đầy đủ cả sáu cặp: trung bình 728,245 → 762,496 ms, chưa chứng minh tăng tốc ổn định; không loại lượt chậm khỏi dữ liệu tổng hoặc báo riêng lượt tốt như kết quả chung. Mục tiêu giảm lag rõ cho mọi loại dầm chưa được chứng minh.
- Baseline đóng băng ở Tests/artifacts/render-repeat-baseline-bin. Dữ liệu repeat-full-default/type3/type4-before/after-*.csv và render-repeat-summary.csv ở Tests/artifacts/space-profile. Snapshot toàn bộ primitive/metadata hình dọc và mặt cắt khớp chính xác baseline ở 12/12 cặp (ba dầm thường, ba Type3, sáu Type4). Các lượt thử quick template trước đó đi vào pipeline dầm đơn giản khác nên không dùng làm bằng chứng cho tối ưu DIM của dầm full.
- Kiểm chứng: 325944 assertion nền Designer/hình học/rollback; 114 kiểm tra startup/DIM/ghi chú, gồm 19 kiểm tra mới về geometry cache, hình/bounds native và cache mới sau dịch tại tọa độ 0/10000/1000000; ma trận 1008 cặp WPF gồm 446 giao và 562 không giao; 3009 kiểm tra bố trí mặt cắt và 207 kiểm tra đánh số thép có chín mẫu nhập nhanh đạt. Số assertion chi tiết không phải số ca hình học độc lập. Đã xem ảnh WPF renderer thật, chưa kiểm chứng DWG native. Tuyệt đối không sửa KSD hoặc thư viện dùng chung.
- Build Debug core/app/ODA đạt; DLL core tại ba đầu ra có cùng SHA-256. Các cảnh báo reference/lambda thư viện có sẵn giữ nguyên.

## Esc bỏ chọn vùng tỷ lệ trên Main — 01/11/2026

- Sửa MainWindow_PreviewKeyDown nhận Esc không kèm modifier khi đang chọn vùng tỷ lệ. Dùng Reset_Beam_Scale hiện có để đóng ô nhập và xóa viền, trả focus về previewDrawing rồi vẽ lại overlay; không đổi model, tỷ lệ đã nhận hoặc dữ liệu bản vẽ. Giá trị đang nhập chưa nhấn Enter không được áp dụng.
- Áp dụng cho hình dọc và hàng mặt cắt, khi focus ở ô nhập hoặc canvas. Sau Esc có thể chọn lại vùng khác; hai nhãn tỷ lệ luôn hiển thị vẫn giữ nguyên. Khi không còn vùng tỷ lệ đang chọn, Main không chiếm Esc của control khác.
- Build Debug kcs_rcb_app đạt. Bộ Run-BeamScaleMainTests.ps1 đạt 87 kiểm tra, gồm 13 kiểm tra hồi quy mới về routed Esc ở hai vùng, focus, dữ liệu chưa xác nhận, nhãn và chọn tiếp; giữ kiểm tra chia bản vẽ/lưu/rollback hiện có. Không sửa KSD hoặc thư viện dùng chung.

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

## Tối ưu chuyển tầng trên bộ 60 ca — 01/11/2026

- Khi mở/khôi phục dự án, dùng lại snapshot của lượt kiểm tra dầm để chuẩn bị cache cục bộ và bản ghép tầng. Mỗi dầm chỉ dựng hình học/ghi chú một lần; không dựng lại cùng dầm khi chuyển tầng. Giữ luồng đọc thông thường cho các caller không cần preview. Chỉ nhận dự án/cache sau khi toàn bộ lượt mở thành công.
- Main giữ primitive, bounds từng đối tượng và vùng thao tác theo chữ ký đầy đủ của dữ liệu/thiết lập. Dùng adapter đo chữ hiện có sau palette; không đo glyph và vùng chọn lại ở mỗi lượt chuyển. Cache Rect giới hạn 65536 mục trên từng luồng, đo native ở tọa độ thật; không nội suy hoặc đổi renderer DIM.
- Preview chưa có cache chạy trong worker STA riêng của chính executable, dùng pipe UTF-8 và tập kiểu native đóng. Không chạy renderer có biến module chung đồng thời với Designer trên luồng UI. Hủy yêu cầu cũ khi đổi lựa chọn, chỉ nhận kết quả đúng phiên/chữ ký; lỗi giữ cache đã nhận. Worker rảnh giữ cache và được đóng khi Main đóng. Không thêm điều khiển hoặc chế độ UI.
- Kiểm chứng bằng sự kiện chọn tầng thật trên Main, 5 tầng × 12 dầm, ghi chú bật, tỷ lệ 1:25: 15 lượt chuyển; so khớp toàn bộ trường drawing với bản trước tối ưu của cả 5 tầng, bounds chữ native và từng byte pixel render. Kiểm tra chọn nhanh/đa chọn, thiết lập đổi giữa lượt, dữ liệu lỗi, RBS và đóng/hủy worker. Nguồn và hình học thép không đổi.
- Lượt đo cuối `final-prepared`: mở bộ dữ liệu dựng đúng 60 lần, cache đủ 5 tầng; chuyển lần đầu sau mở khoảng 0,73–1,32 giây, chuyển lại 0,23–0,32 giây. Bản trước tối ưu mất khoảng 4,6–49,7 giây trong handler ở lần đầu. Số đo gồm cập nhật WPF tại viewport 1300×850; thống kê nền được tách khỏi benchmark. Mở toàn bộ dự án vẫn cần thời gian kiểm tra 60 dầm (khoảng 80 giây ở lượt đo này); dữ liệu mới/đổi thiết lập vẫn phải dựng lại nhưng phần nặng chạy nền.
- Nhật ký và dữ liệu đo: kcs_rcb_app/Tests/artifacts/floor-switch-60; bản chạy riêng: kcs_rcb_app/bin/FloorSwitchReview. Không sửa KSD, thư viện dùng chung, thuật toán bố trí thép hoặc tệp đầu vào của bộ 60 ca. Chưa kiểm chứng DWG native trong lượt tối ưu này.

- Kiểm chứng bổ sung của lượt tối ưu: chọn riêng dầm từ cache cục bộ không mở worker hoặc dựng lại hình học; mở dữ liệu lỗi không công bố dự án/cache dở. Hồi quy Main 93, giao dịch thiết lập 469, palette Revit 85 đạt trên bản build cuối. Báo cáo đo/bàn giao lưu tại kcs_rcb_app/DuLieuKiemTra/Bo_60_truong_hop_2026-11-01_Da_sua/Toi_uu_chuyen_tang. Tệp dự án tổng trùng byte gốc; tệp riêng 01_Dam_thuong_12_ca.json đang khác manifest cũ ở thiết lập/MiddleStirrups và được giữ nguyên, không ghi đè.

## Chuẩn bị sẵn khung xem riêng khi mở file — 01/11/2026

- Lượt mở/khôi phục dự án lưu luôn khung xem riêng đầy đủ của mỗi dầm từ snapshot đang kiểm tra, gồm tiêu đề, primitive đã khai triển, bounds từng đối tượng và vùng chọn. Dùng cùng lõi tạo/nhận cache với bản ghép tầng; không sao chép thuật toán ghép, dựng thép hoặc DIM.
- Trước khi kết thúc mở, chuẩn bị palette hiện hành và adapter đo chữ của cả khung tầng và khung từng dầm. Cache chỉ sống trong phiên, không ghi vào JSON dự án. RBS đi qua bộ dựng hiện có và cũng được chuẩn bị khung riêng.
- Chọn một dòng có cache hợp lệ nạp ngay khung sẵn có và fit/vẽ viewport; không chờ Dispatcher idle, không hiện bảng “Đang render”, không ghép lại khung, tạo lại palette hoặc đo chữ/DIM. Bản vẽ vật lý, điểm đo và dữ liệu thép giữ nguyên.
- Vẫn kiểm tra chữ ký dữ liệu và môi trường trước khi dùng cache. Dầm đổi chỉ làm mất hiệu lực khung phụ thuộc dầm đó; thiết lập ảnh hưởng bản vẽ đổi làm mất hiệu lực các khung liên quan. Dữ liệu mới dùng luồng dựng/worker và kiểm tra nguyên tử hiện có; lỗi không nhận bản vẽ dở. Không sửa KSD hoặc thư viện chung.
- Kiểm chứng bản cuối tại bin/RowPreviewReview: mở bộ 60 ca dựng đúng 60 lần, sẵn 5 khung tầng và 60 khung riêng/palette. 120 lượt SelectionChanged thực qua 60 dầm hai vòng dùng lại đúng tham chiếu drawing và primitive đã chuẩn bị, không có lời gọi dựng hình học/DIM/đo chữ hoặc bảng chờ. Trung vị cập nhật WPF 34 ms, P95 100 ms, lớn nhất 126 ms; viewport 1300×850, thống kê nền được tách khỏi benchmark. Mở cả bộ vẫn cần chuẩn bị (khoảng 109 giây ở lượt đo), thời gian không phải cam kết cho mọi máy/dữ liệu.
- Hồi quy chọn nhanh/đa chọn, dữ liệu lỗi, mở lỗi, RBS, đổi thiết lập giữa lượt, đóng/hủy worker và 15 lượt chuyển tầng đạt; drawing 5 tầng, bounds chữ và pixel native khớp, gồm khung riêng 10 dầm đầu/cuối mỗi tầng. Đổi một dầm chỉ dựng lại khung đó, giữ tham chiếu khung dầm khác; đổi thiết lập làm cache phụ thuộc hết hiệu lực. Model khi chọn và SHA256 dự án tổng không đổi. Main 93, thiết lập 469, palette Revit 85 đạt. Chứng cứ lưu tại kcs_rcb_app/DuLieuKiemTra/Bo_60_truong_hop_2026-11-01_Da_sua/Toi_uu_chon_dong; chưa kiểm chứng DWG native.

## Tối ưu pan chuột giữa trong Designer — 01/11/2026

- Designer không tự giữ capture, cập nhật viewport và Draw toàn bộ ở mỗi MouseMove nữa. Chuyển tiếp chuột giữa cho điều hướng có sẵn của ctrDrawingVisual: cache hiển thị theo frame, nạp thêm khi vượt overscan, vẽ lại vector đầy đủ khi thả. Giữ nhấp đúp chuột giữa để fit, chặn hover khi đang pan, xóa trạng thái khi mất capture và bỏ lượt vẽ lặp của handler MouseUp. Không sửa thư viện chung, hình học, dữ liệu thép, glyph hoặc DIM.
- Kiểm tra WPF thật ở palette Revit với 5 loại Default/Type1–Type4, 5 nhịp/loại, GC2 I+K: 60 bước pan ngắn mỗi dầm, trước 60 lượt dựng vector/dầm, sau 0. CPU xử lý mỗi bước trung bình khoảng 2,97–4,14 ms trước và 0,003–0,017 ms sau; số này không phải FPS hoặc đo toàn bộ độ trễ GPU. 61 kiểm tra routed middle-down/up, pan ngắn/dài, refill overscan, kết thúc/mất capture, pixel native sau pan và model/drawing không đổi đạt.
- Hồi quy Designer đạt 325934 assertion và 114 kiểm tra startup/DIM/ghi chú, gồm chọn/hover/Space/Undo/Redo/mở lại. Sửa lời gọi reflection trong test startup để truyền đủ đối số occupiedRoutes hiện có, không đổi kỳ vọng hoặc hành vi sản phẩm. Core build đạt, DLL DrawingVisual giữ nguyên SHA256. Bản chạy tại kcs_rcb_app/bin/DesignerPanReview; chứng cứ trong DuLieuKiemTra/Bo_60_truong_hop_2026-11-01_Da_sua/Toi_uu_pan_vDesign.
- Giới hạn fixture: mẫu Type3-5N-GC1-M mở Designer bản cũ đã lỗi bố trí ghi chú M phía dưới nhịp 1; không đo pan trên màn hình rỗng. Ma trận GC2 I+K hợp lệ được dùng thống nhất cho trước/sau; giữ nguyên dữ liệu và thuật toán ghi chú, ghi log lỗi riêng. Chưa kiểm chứng DWG native trong lượt này.
## Sửa ghi chú M Type3 khi mở Designer — 01/11/2026

- Đã xử lý giới hạn Type3-5N-GC1-M từng ghi ở mục pan: Designer bổ sung vùng đai mặc định/DIM, trong khi thứ tự bố trí cũ ưu tiên khoảng giao ngắn nên ghi lặp mảnh M rộng trước mảnh M hẹp. Đổi riêng nhánh ghép I/M theo mảnh vật lý sang ưu tiên tổng chiều dài thân khả dụng nhỏ nhất của thành viên, rồi dùng độ dài khoảng giao, số thành viên và X làm thứ tự phụ. Không đổi thuật toán K/K3, dữ liệu đầu vào, hình học thanh, glyph hoặc điểm đo DIM; không nới khoảng hở 100 mm, thu nhỏ chữ, bỏ DIM/ghi chú hoặc bỏ kiểm tra va chạm.
- Mẫu lỗi mở được bằng vRCB_BeamDesigner và bố trí đủ ghi chú. JSON thép sau sửa trùng byte bản chụp trước sửa (SHA256 18A577BB1F08E8173A6741A6499009A04EFB0181EF7AF79ADF04F167AB28C742). Kiểm tra 8 trường hợp Designer thật: Type3 I+M 1/2/3/5 nhịp, Type2/Type4 I+M 5 nhịp, Type3 5 nhịp ở tỷ lệ 20/30; 50 kiểm tra bảo toàn và kiểm tra I/M dùng chung về thành phần, mảnh vật lý, glyph/nét với DIM và ký hiệu mặt cắt đạt. Đã xem ảnh WPF/Designer thật, gồm cận cảnh nhịp 1.
- Chạy lại đủ 60 ca giữ đúng dữ liệu gốc, GC1 I+M / GC2 I+K / GC3 I+K3: 60/60 đạt, 5547 kiểm tra, cả 60 đầu vào và hình học thép được bảo toàn; Main dựng đủ 5 tầng × 12 dầm khi bật ghi chú. Hồi quy I/M 636086 assertion và pan 61 kiểm tra trên cả 5 loại I+M đạt, gồm Type3 lỗi cũ. Các số assertion không phải số ca hình học độc lập.
- Core build đạt; bản chạy mới kcs_rcb_app/bin/Type3MNotesReview, tệp dữ liệu/ảnh/báo cáo để mở tại kcs_rcb_app/DuLieuKiemTra/Kiem_tra_lai_Type3_M_2026-11-01. Giữ nguyên bộ dữ liệu cũ và các tệp người dùng đã sửa. Không sửa KSD/thư viện chung; chưa kiểm chứng DWG native trong lượt này. Lỗi ghi chú M Type3 ở mục pan trước đó đã được xử lý trong phạm vi các ca đã nêu.
## Căn mép trái hình dọc và hàng mặt cắt — 01/11/2026

- Hàng ô mặt cắt bắt đầu tại mép trái bounds hình dọc, thay cho việc đặt tâm ô đầu tại X = 0. Preview dựng đường chuẩn hình dọc trước khi sắp mặt cắt, để nhãn HÌNH DỌC/MẶT CẮT, tỷ lệ và mép trái hàng ô dùng cùng mốc. Dịch nguyên cụm trong từng ô, giữ hình học, DIM, ghi chú và kích thước ô bằng nhau.
- Core build và 56 kiểm tra tỷ lệ độc lập đạt, gồm kiểm tra trực tiếp hai mép trái trên tầng có hình dọc tỷ lệ 40/25, mặt cắt tỷ lệ 20. Đã xem ảnh WPF renderer thật tại Tests/artifacts/drawing-scale/aligned-section-rows.png; chưa kiểm chứng DWG native trong lượt này.

## Khe đầu đường gióng DIM dưới theo RCB_NET — 01/11/2026

- DIM dưới RCB_DIM_SUPPORT/STIRRUP/AXIS chừa 4 lần tỷ lệ hiệu lực của chính DIM dưới mép cắt gối/cột. DIM gối theo đáy thực từng gối; chuỗi trục/vùng đai giữ mốc chung từ đáy cắt thấp nhất. Tỷ lệ 25 tạo khe 100 mm mô hình. Dùng Set_Lower_Origin của clsRCB_DimensionLayout và Set_Origin_Y hiện có để bù dim_foot, giữ hàng DIM nguồn, X đo, số đo, style/hệ số/loại; không đổi thép hoặc renderer DIM.
- Đoạn chia dùng chân DIM gối đã có khe, không cộng hai lần. Nếu không có DIM gối, lấy đáy hình gối/dầm trong đoạn rồi chừa khe theo tỷ lệ DIM. Bố trí hàng tiếp tục qua thuật toán kiểm tra va chạm hiện có; tắt DIM gối vẫn giữ khe cho chuỗi trục/vùng đai. DIM trên và DIM thép cục bộ giữ nguyên.
- Kiểm chứng: 1584 kiểm tra của 24 ca tỷ lệ 1/10/20/25/30/50, khác cao độ/chiều cao và dầm móng; so với snapshot trước sửa, giữ mọi số đo/style/hàng DIM và JSON thép chính xác. 1012 kiểm tra gốc/chia/value/style và 549 hồi quy DIM trên đạt. Fixture tích hợp DIM trên được bổ sung đủ đa giác hai gối thật; cập nhật kỳ vọng khe mới, không đổi kỳ vọng số đo hoặc DIM trên.
- 8 ca Designer/50 kiểm tra bảo toàn I/M vẫn đạt, gồm Type3 lỗi cũ và tỷ lệ 20/25/30. Chạy lại đủ 60 ca: 60/60 đạt, 5547 kiểm tra, dữ liệu/steel cả 60 ca giữ nguyên; Main mở đủ 5 tầng × 12 dầm với ghi chú bật. Đã xem ảnh WPF thật cận gối và bản gốc/đoạn chia. Core build đạt (intermediate riêng tránh cache WPF cũ trùng khóa); không sửa KSD/thư viện chung, chưa kiểm chứng DWG native.
- Bản chạy: kcs_rcb_app/bin/LowerDimGapReview. Dữ liệu, ảnh và kết quả: kcs_rcb_app/DuLieuKiemTra/Kiem_tra_DIM_duoi_2026-11-01; giữ nguyên dữ liệu cũ. Quy tắc mới thay điểm bắt đầu đường gióng nối sát mép cắt trong các mục DIM gốc/chia trước đây.

## Chia D1 có DIM thép đáy 50/100 mm kề nhau — 01/11/2026

- Tách tầng theo đúng cụm gây va chạm; thử hai phía khi chữ DIM ngắn chắn chân nhau hoặc chân gặp chữ cố định. Dùng footprint thật cho bounds hàng DIM và toàn bộ bước lọc va chạm, giữ kiểm tra chữ/nét và các điểm đo. Không thay số đo để né lỗi.
- D1 gần nhất ở khung B297/H210, tỷ lệ 25, Margin 0 chia được thành bốn đoạn; 85 DIM giữ điểm đo/giá trị/style/hệ số/tỷ lệ nguồn, JSON dự án không đổi. 184 assertion của ca D1 và ca âm đạt; đã xem ảnh renderer WPF thật. Hồi quy trình bày 193, trục/tự do 309, khe DIM dưới 1584, thép tách rời 2452 kiểm tra đạt; core build Debug đạt.
- Trạng thái trước lượt đồng bộ tiếp: hàng DIM/chiều dài chân được bố trí riêng, chưa khớp nguồn. Trạng thái này được thay thế ở mục dưới. Các ca D1 tỷ lệ 20/30 còn giới hạn bố trí; bộ SplitDrawing app lỗi cùng fixture ban đầu ở cả DLL trước/sau sửa. Không sửa KSD/thư viện chung.

## Đồng bộ DIM dầm gốc và dầm chia

- Main (dựng mới, dùng lại cache và snapshot mở dự án), bản xuất và nguồn chia dùng một thuật toán bố trí DIM trên toàn bộ hình dọc trước khi ghép tên/mặt cắt. Các đoạn kế thừa nguyên hàng, chân gióng và phía đặt; không tự bố trí DIM lại từng đoạn. Nguồn và đoạn đều kiểm tra va chạm đầy đủ, kể cả sau thêm tên/nét ngắt; không hợp lệ thì báo lỗi, giữ dữ liệu/bản vẽ cũ.
- Giữ số đo gốc với khoảng đo trọn vẹn. DIM tự động qua biên chia hiển thị đúng khoảng mới bằng renderer native (10000 cắt còn 5000 phải ghi 5000); nhãn thay thế riêng khác số đo tự động không được cắt. Không sửa model/steel hoặc renderer dùng chung.
- D1 gần nhất ở 1:25 chia đủ bốn đoạn: 85 DIM gốc trên Main/nguồn/đoạn trùng vị trí và số đo; payload CAD giữ đúng sau dịch Offset. 1169 assertion D1/các nhánh Main (gồm 17 kiểm tra tập trung), hồi quy trình bày 193, trục/tự do 309 và thép tách rời 2452 đạt; core Debug build đạt. Ca D1 1:20 và 1:30 vẫn lỗi bố trí; ca DrawingScale 1:40 với DIM gối 150/DIM thép dọc 5000 cũng chưa đạt. Chưa khẳng định mọi tỷ lệ. Bộ SplitDrawing app vẫn lỗi fixture ban đầu đã có từ DLL cũ.
- Đã xem ảnh renderer thật tại `Tests/artifacts/split-bottom-dimension/D1-original-vs-split-25.png` và `D1-four-parts-review-25.png`; chi tiết trong `THUAT_TOAN_SAP_XEP_DAM.md`. Chưa kiểm chứng DWG trực tiếp; tuyệt đối không sửa KSD/thư viện chung.

## Chung bố trí DIM giữa vDesign, Main và bản chia — 02/11/2026

- Bước bố trí DIM/trục/lớp lót đã nằm trong `molRender.RCB_Render`, áp dụng cho dầm tiêu chuẩn và mẫu đơn giản trước khi cache Designer được nhận. Main/bản xuất nhận cùng đầu ra, không bố trí DIM lần hai; bản chia kế thừa và kiểm tra lại. Giữ các kiểm tra hình học/va chạm, không sửa project model hoặc cốt thép để né lỗi.
- D1 ở 1:25 qua 1651 assertion: 85 DIM khớp điểm đo, số hiển thị, hàng, foot, phía và tỷ lệ ở Designer (cả cache lạnh/ấm), Main (cả cache/snapshot), bản xuất và bốn đoạn. Cache bê tông vẫn có hit; mỗi lượt Designer chỉ có một bước bố trí DIM. Đã xem ảnh ba vùng tại `Tests/artifacts/designer-common-dimension/D1-designer-main-split-25.png`.
- Core/app build đạt; bản chạy `kcs_rcb_app/bin/DesignerDimSharedReview/kcs_rcb_app.exe`, dùng DLL phụ thuộc có sẵn để không sửa thư viện chung. Hồi quy trục/tự do 309 và trình bày 193 đạt. Bộ AxisLayout còn ca vượt khung 5840/5740 mm ở 1:20; bộ DetachedBars cũ còn ca DIM gối 150/DIM dọc 5000 chưa bố trí được khi kiểm tra đầy đủ. Không coi mọi tỷ lệ là đã đạt, không bỏ kiểm tra/nới khung. Chi tiết trong `THUAT_TOAN_SAP_XEP_DAM.md`; không sửa KSD, chưa kiểm chứng DWG trực tiếp.


## Giữ nguyên cụm ghi chú khi chia Tự do — 02/11/2026

- Các cụm I/M, K/K3 sát biên không còn bị cắt thành chữ/vòng rời. Giữ cụm nguồn hợp lệ; đặt lại hoặc bổ sung nguyên cụm cho đúng mảnh còn thấy trên từng đoạn, giữ số hiệu, số lượng, đường kính, metadata và tầng hàng của lớp thép. Đuôi thanh ngắn dùng đường dẫn xiên về điểm thật, không sửa thép.
- Chỉ áp dụng Free trong core; dùng lại renderer ghi chú và bộ cắt hình/DIM hiện có. Giữ polyline/móc/cung uốn, điểm đo, hàng DIM và nguồn dự án. Kiểm tra footprint thật, biên đoạn và va chạm sau ghép; thiếu chỗ báo lỗi thay vì nhận drawing dở. Không sửa KSD, ODA hoặc thư viện chung.
- Core Debug build đạt; mẫu bốn nhịp 4×5000 mm, B300/H800, 1:25, gia cường trên tại gối/dưới tại nhịp chia đủ ba đoạn và đã xem ảnh WPF thật. 1618 assertion tập trung, DIM 193, polyline 113, trục/Tự do 309, I/M 636086 đạt. Đối chiếu hình thép/DIM ngoài ghi chú trùng JSON bộ cắt cũ; nguồn không đổi. Chưa kiểm chứng DWG native. Chi tiết: THUAT_TOAN_SAP_XEP_DAM.md, Tests/SplitNotes.Tests.cs và Tests/artifacts/splitnotes-notes.log.

## Nền bê tông mặt cắt ngang trong màu Revit — 02/11/2026

- RCB_Draw_Section_Ex_Border bổ sung vùng bê tông ẩn cho thân dầm và cánh sàn đang bật theo đúng các mép hình học đã tính. Cùng lõi này phục vụ mặt cắt RCB và RBS. Vùng không có nét/nền trong dữ liệu trung tính, không chọn và is_NotForCAD=True; không gồm lớp bê tông lót.
- Palette Revit hiện có nhận các vùng này và dùng lại nền xám xi măng #AAA9A3 cùng hatch BETONG như mặt cắt dọc. Giữ màu thép đỏ, ghi chú/DIM ở phía trên. Light/Dark vẫn trong suốt; không sửa tiết diện, cấu tạo thép, số liệu DIM hoặc nguồn dự án. Không thêm renderer/palette hoặc sửa thư viện dùng chung.
- Build Debug core/kcs_rcb_app/ODA đạt. 265 kiểm tra palette đạt gồm RCB tích hợp, RBS thân/sàn trái/sàn phải/hai bên, dầm móng, tỷ lệ 25/50, cờ preview, không lặp hatch, dữ liệu nguồn không đổi và điểm ảnh xám từ renderer WPF thật. Hồi quy đạt 3.009 kiểm tra bố trí RBS, 116 thống kê RBS và 12.206 kiểm tra nhãn/khung chia. Đã xem ảnh kcs_rcb_app/Tests/artifacts/revit-section-concrete/revit-section-concrete.png; đây là tiết diện mẫu 300×500 với sàn, không phải tệp dự án gốc trong ảnh người dùng. Không kiểm chứng native DWG trong KSD ở lượt này.
## Chia hàng loạt bằng worker riêng — 02/11/2026

- Core tự dùng nhóm 2–4 tiến trình STA cho nhiều dầm, phân phối động từng dầm và ghép đúng thứ tự; một dầm/host thiếu helper giữ tuần tự. Chia lại phạm vi chọn cũng dùng lô, giữ nguyên các deployment ngoài phạm vi.
- Hai helper x86/x64 đi cùng output core và kcs_rcb_app, chọn cùng kiến trúc caller. Mỗi worker dùng nguyên thuật toán chia/renderer/kiểm tra va chạm, giữ native thép, số hiệu/quy cách, móc/cung và DIM. Pipe kiểm tra đúng DLL/dầm, giữ độ chính xác và tham chiếu mặt cắt; lỗi không trả dữ liệu dựng dở, worker được đóng sau lô hoặc khi parent thoát. Không sửa KSD/thư viện chung hoặc thêm giao diện thiết lập.
- 100 dầm mẫu trên bản 32-bit: 150.409 s tuần tự → 59.410 s với 4 worker (2.53 lần); 8 mẫu đầy đủ gia cường trên/dưới ở 64-bit: 356.961 s → 100.081 s (3.57 lần). Kết quả cùng kiến trúc trùng SHA256 toàn bộ, nguồn không đổi. Đây là các bản sao fixture, chưa phải 100 dầm dự án người dùng.
- Worker x86/x64, lỗi/rollback/cleanup và các hồi quy native/DIM/chia dầm đạt; core/app Debug build đạt. Cách đo, thông tin DLL đối chứng và giới hạn được ghi tại Tests/SPLIT_WORKERS_BENCHMARK.md. Chưa kiểm chứng DWG native trong KSD.

## Vị trí toast trong Thiết kế dầm — 02/11/2026

- Toast của Designer bắt đầu ở góc phải vùng bản vẽ hình dọc, cách mép trên vùng này 5 DIP, nằm dưới hàng nhập liệu. Độ lệch được lấy từ vị trí previewHost theo bố cục hiện tại mỗi lần thông báo, thay cho offset mặc định 30 DIP của cửa sổ.
- Giữ ToastService, loại thông báo, nội dung và thời gian hiển thị hiện có; không sửa thư viện dùng chung hoặc thuật toán thiết kế dầm.

## Mở Chỉnh sửa dầm từ snapshot Main — 02/11/2026

- Main chuyển cache preview vào Designer bằng overload mới; giữ nguyên constructor công khai cũ để caller ODA/kiểm tra tương thích. Không thay luồng Hoàn thành: CommitDesignerResult vẫn chạy bên trong Run_Project_Progress và giữ callback hiện có.
- Cache từng dầm giữ thêm kết quả Designer đã được pipeline chung kiểm tra, trước khi Main bỏ vòng trục, thêm tiêu đề hoặc dịch mặt cắt. Worker preview truyền cả snapshot này qua pipe bằng whitelist primitive hiện có; không tự dựng/đặt DIM riêng ở nhánh cache.
- Khi Loaded, Designer thực hiện cùng chuẩn hóa thép chủ/cốt đai như trước, đối chiếu lại chữ ký model/thiết lập/môi trường của cache Main rồi nhận bản sao độc lập (drawing, sections, vùng, đoạn biên, cache thép, số hiệu và model tính toán). Snapshot thiếu/hết hiệu lực hoặc chuẩn hóa làm đổi dữ liệu thì dựng lại bằng pipeline cũ.
- Bản nháp/hover/owner metadata/Undo không sửa snapshot Main hoặc dữ liệu dự án. Đổi model, tỷ lệ, cấu hình hoặc ghi chú làm mất hit theo chữ ký hiện có. Không ghi snapshot vào JSON dự án; chi phí bộ nhớ/pipe tăng do giữ thêm bản dựng Designer của phiên hiện hành.
- Bộ kiểm tra DesignerOpenCache đạt 37 kiểm tra: raw primitive/mặt cắt/DIM khớp cold render, cách ly bản sao, sửa/Undo/Redo/hủy, miss model/tỷ lệ/tầng, bổ sung cốt đai mặc định và worker thật truyền snapshot tới Designer (không gọi Render.Total khi hit). Đã xem ảnh WPF thật tại core/Tests/artifacts/designer-open-cache/designer-cache-open.png.
- Ba cặp đo cùng mẫu 4 nhịp đã có cốt đai, cùng tiến trình: cold 866,570/378,271/421,246 ms; dùng snapshot 225,709/228,874/196,168 ms. Trung vị 421,246 → 225,709 ms (giảm khoảng 46%). Mẫu warm/đã nạp DLL, không so trực tiếp với số cold startup 1,52 s; chưa đo trên dầm thực của người dùng hoặc CAD native. Cache miss vẫn có chi phí dựng ban đầu.
## Main giữ DIM từ snapshot xác nhận của vDesign — 02/11/2026

- Designer trả ResultDrawing là bản dựng native đã kiểm tra tại lần Hoàn thành hợp lệ; xóa snapshot khi xác nhận lại, lỗi hoặc hủy. Main chuyển snapshot vào cache Try_Prepare_Beam, chỉ ghép tên/hàng mặt cắt và dịch toàn cụm. Giữ Progress và bước kiểm tra dữ liệu trong dịch vụ Main.
- Khi Main cấp ID dầm mới, preview lấy bản sao model của snapshot để ghép; không đổi ID trên model render rồi làm mất hiệu lực cache số hiệu và vô tình dựng DIM lại. Metadata chủ dầm/tầng được gắn ở bước ghép Main hiện có. Không sửa model dự án hay snapshot nguồn.
- Run-DesignerMainDimensionsTests.ps1 đạt 16509 assertion trên mẫu bốn nhịp ở tỷ lệ 20/25/30, gồm thêm và hiệu chỉnh: DIM native trên vDesign trước Hoàn thành khớp snapshot, DIM Main khớp sau loại độ dịch (điểm đo, giá trị/list, chữ/style và thuộc tính DIM), snapshot không đổi, lỗi/hủy không giữ snapshot cũ. Observer ghi nhận một lượt render kiểm tra tại Main, không có lượt render preview thứ hai ở đường nhận snapshot. Đây là số assertion chi tiết, không phải số ca dầm độc lập.
- Hồi quy Space/cache/khởi tạo đạt 333656 assertion và Main đạt 103 kiểm tra. Core/kcs_rcb_app Debug build thành công. Đã xem ảnh WPF thật kcs_rcb_app/Tests/artifacts/designer-main-dimensions/main-dim-from-vDesign.png. Copy/caller không có snapshot giữ đường dựng cũ; chưa kiểm chứng DWG native hoặc cam kết thời gian toàn thao tác.

- Hồi quy Main hiện hành đạt với một tầng thật của bộ 60 ca: chuyển tầng/nhận worker, trường native, bounds chữ, pixel so với renderer gốc, chọn nhanh, thiết lập lỗi thời, lỗi model, RBS và đóng/hủy. Báo cáo `kcs_rcb_app/Tests/artifacts/floor-switch-60/designer-open-cache-current/after/passed.txt`. Phép so sánh với artifact `before/floor-1.json` ngày 01/11 không đạt (số primitive 3674 so với 3746 của pipeline hiện hành); không ghi phép đối chiếu lịch sử này là đạt hoặc sửa DIM để khớp artifact cũ. Đối chiếu snapshot/cold cùng pipeline hiện tại trong DesignerOpenCache đã đạt.
## Lưu snapshot bản vẽ RCB cùng model — 02/11/2026

- Lệnh Lưu của Main giữ cả model chỉnh sửa và SavedDrawing của từng dầm RCB đầy đủ trong cùng JSON dự án. Snapshot gồm bản vẽ native vDesign, DIM, thép, ghi chú, mặt cắt và khung Main cục bộ đã bố trí/kiểm tra. Không lưu ảnh raster hoặc control WPF để thay dữ liệu dầm.
- Khi lưu, ưu tiên snapshot còn hợp lệ trong cache Main, sau đó snapshot đã lưu còn khớp; nếu thiếu/miss mới dựng và kiểm tra. Khung Main hoàn chỉnh được kiểm tra khi đóng gói snapshot. Chỉ nhận snapshot vào model sống sau khi thay tệp thành công; lỗi giữ nguyên tệp/model/snapshot cũ. Giữ Progress hiện có.
- Khi mở, so chữ ký model/metadata, thiết lập RCB/ghi chú/KCS, thông số chữ/thép, culture và phiên bản các DLL renderer; kiểm tra checksum payload và chỉ đọc các kiểu native trong whitelist serializer hiện có. Snapshot hợp lệ được nhận trực tiếp vào cache khung cục bộ: không dựng lại thép, không bố trí lại ghi chú/DIM/mặt cắt và không chạy lại vòng va chạm. Vẫn đọc JSON, kiểm tra cấu trúc dự án, ghép vị trí tầng, đo/nạp primitive/palette WPF và hiển thị.
- File cũ chưa có snapshot, payload thiếu/hỏng, model/thiết lập hoặc DLL thay đổi thì dựng và kiểm tra lại dầm tương ứng. Đọc không tự ghi đè file; cần Lưu để cập nhật snapshot mới. Snapshot chỉ là dữ liệu dẫn xuất, không được dùng khi khóa không khớp để né lỗi bố trí.
- Dùng clsRCB_SplitWire để giữ DIM/native thép, Decimal, Double và quan hệ tham chiếu. Yêu cầu worker không mang thêm SavedDrawing vì worker vẫn xử lý model theo yêu cầu; serializer tệp dự án tiếp tục lưu snapshot. Không sửa thư viện chung hoặc KSD.
- Phạm vi hiện tại: dầm RCB có hình dọc; cấu kiện chỉ có RBSInput giữ luồng dựng hiện có. File lớn hơn do chứa thêm bản dựng native; chưa bổ sung nén dữ liệu hoặc tham số mới.
- Kiểm chứng Run-SavedDrawingTests.ps1: 65 kiểm tra về lưu/mở, pixel native khớp cold render (DIM/ghi chú/mặt cắt), cache Main khi lưu không dựng lại model, mở snapshot hợp lệ có 0 lượt Render.Concrete, sửa một dầm/mất payload/khác phiên bản chỉ dựng lại dầm đó, thay thiết lập dựng lại phần liên quan, file cũ dựng đủ, thay hệ số chữ làm mất hit và lỗi lưu bảo toàn dữ liệu. Hai dầm bốn nhịp ở tỷ lệ 25/20; số kiểm tra không phải số ca dầm độc lập.
- Hồi quy SaveProgress/ghi nguyên tử đạt 12 kiểm tra; split worker đạt 91 kiểm tra, gồm output chính xác, x64, culture riêng, native, lỗi và cleanup. Core/app Debug build thành công. Đã xem ảnh renderer WPF thật tại kcs_rcb_app/Tests/artifacts/saved-drawing/saved-1.png và đối chiếu pixel với cold-1.png. Chưa kiểm chứng DWG native hoặc toàn bộ ma trận 60 dầm trong lượt này.

## Tối ưu sao chép và va chạm ghi chú — 02/11/2026

### Cache bounds và phép giao trong bố trí/kiểm tra DIM — 03/11/2026

- Dùng lại bounds WPF thật và kết quả giao hình có thứ tự của các Geometry đã Freeze; đổi hình học tạo footprint mới, geometry mutable luôn đo/kiểm tra lại. Đặt/kiểm tra trục và đo bounds cụm dùng cùng cache. Cache riêng Designer, mất hiệu lực theo môi trường và có ngưỡng giữa các lượt.
- Vẫn duyệt đủ các cặp có thể va chạm và xét lại parent/metadata/quy tắc tiếp xúc hiện tại; không cache lỗi hoặc kết luận hợp lệ qua lượt render. Giữ điểm/số đo/hàng DIM, vector, Undo/Redo/rollback và kiểm tra cuối; không sửa thư viện chung/KSD.
- Năm cặp bật ghi chú: trung vị của thời gian trung bình DIM 102,72 → 52,70 ms (khoảng 49%); toàn Space 290,10 → 228,31 ms (khoảng 21%). Có một cặp toàn Space chậm hơn, không cam kết mọi lượt đều nhanh hơn. 56/56 trạng thái native/model/lỗi khớp; 4674 kiểm tra cache hình học và hồi quy Space/DIM đạt. Hai bộ AxisLayout/DetachedBars vẫn có lỗi giống DLL trước, không coi đã đạt. Chi tiết và ảnh renderer thật: `Tests/DIM_GEOMETRY_CACHE_PERFORMANCE.md`.

### Cache phần không đổi khi Space — 03/11/2026

- Cache riêng đầu ra thép trên/dưới trước số hiệu/DIM/ghi chú; chỉ dựng lại phía đổi đầu vào, phía kia nhận bản sao hình học/mảnh/chiều dài. Cùng phía vẫn xét chung do phụ thuộc neo I/K và căn neo qua gối/profile. Chỉ nhận cache sau render hợp lệ; cấp lại ID drawing và giữ liên kết điểm phục vụ gán số hiệu.
- Dùng chung lõi sao chép primitive tường minh đã có và cache footprint theo đầu vào renderer thay vì metadata ID/XData. Giữ vector, cache bê tông/mặt cắt/glyph, mọi kiểm tra bố cục và Undo/Redo/rollback; 3D chỉ dựng khi đang hiện. Không sửa thư viện chung/KSD hoặc tự lưu dự án.
- Ba cặp, mỗi cặp tám Space bật ghi chú: trung vị thời gian trung bình 368,33 → 252,22 ms (khoảng 32%). Tắt ghi chú một cặp 325,20 → 210,86 ms; quét nhóm một cặp 456,90 → 333,37 ms. 40/40 trạng thái native/model/lỗi khớp trước/sau. Vẫn cần bố trí/kiểm tra DIM chung, chưa cập nhật hoàn toàn theo một mảnh và chưa cam kết hết khựng. Chi tiết, kiểm chứng và giới hạn: `Tests/SPACE_INCREMENTAL_PERFORMANCE.md`.

### Quét chọn vùng thép và hover Designer — 03/11/2026

- Giữ cây vector của viewport, chỉ thay nhóm nét/nền vào hoặc ra vùng quét. Không đo lại nền ghi chú và vẽ toàn dầm ở mỗi thay đổi vùng chọn; giữ màu/độ dày, thứ tự nội dung và glyph từ renderer có sẵn. Không dùng ảnh hoặc sửa thư viện chung/KSD.
- Draw/zoom/pan/thay lựa chọn thật bỏ cache tương tác cũ; Clear/Escape xóa highlight. Luồng nhận ID khi nhả chuột, tạo nháp/Space và hủy vẫn giữ nguyên, không sửa model hoặc tự lưu dự án.
- Ba cặp trên mẫu 5 nhịp, 90 vùng quét/cặp: trung vị thời gian trung bình xử lý 4,413 → 1,949 ms (khoảng 56%). Quét 114, Space khi ẩn mặt cắt 333666 và pan dầm thường 13 kiểm tra đạt; Core/app/ODA Debug build đạt. Bộ pan Type1 và assertion mặt cắt hiện có lỗi giống DLL trước sửa, không coi toàn bộ hồi quy đã đạt. Phạm vi đo và ảnh thật: `Tests/DESIGNER_SCAN_PERFORMANCE.md`.

### Tắt ghi chú và cache footprint qua các lần Space — 03/11/2026

- Tắt ghi chú thép dọc thì bỏ cả nhánh dựng/bố trí/áp vị trí các ghi chú đó; giữ quy tắc ghi chú bắt buộc của mẫu nhập nhanh. Các DIM, trục, nhãn mặt cắt và ghi chú đai còn vẽ vẫn được kiểm tra.
- Designer dùng lại Geometry bất biến theo đầy đủ dữ liệu primitive và chữ ký môi trường; tạo mới renderer/viewport/pen mỗi lượt. Đổi tỷ lệ, cấu hình/cờ ghi chú, culture/NumberFormat thì bỏ cache tương ứng; kiểm tra ngưỡng 8192 mục giữa các lượt. Không lưu cache vào dự án, không giữ cache lỗi bố cục qua lượt khác, không sửa thư viện chung/KSD.
- Ba cặp đo, mỗi cặp tám Space khi tắt ghi chú: trung vị của thời gian trung bình mỗi lượt 324,4 → 284,6 ms (khoảng 12%). 24 trạng thái native/model/lỗi khớp trước/sau, không vào các bước ghi chú đã tắt. Cache 290, Space verify 289396, nhãn/DIM 547, trình bày DIM 193 đạt; Core/app/ODA Debug build đạt. Không cam kết hết mọi độ trễ; chi tiết và giới hạn tại `Tests/HIDDEN_NOTES_PERFORMANCE.md`.

### Sửa nhãn mặt cắt va DIM sau Space — 03/11/2026

- Khi DIM đã dịch hàng rồi va chữ/vạch mặt cắt, lõi bố trí gọi lại hàm đặt nhãn hiện có với tỷ lệ tường minh. Chỉ dịch cụm chữ/vạch theo Y, giữ X, nội dung/font/cỡ chữ và hình học đo; sau dịch phải bỏ cache lỗi phụ thuộc phần cố định và kiểm tra lại toàn bộ. Nhận diện cả metadata chủ dầm/tầng, giữ cùng pipeline Designer/Main/cache/xuất/chia; không sửa thư viện chung/KSD.
- Ca bốn nhịp B300/H500, 1:25 trước đây lỗi sau lần Space thứ sáu nay hoàn thành cả tám lần. Hồi quy 547 kiểm tra chính gồm ca nhãn 5/DIM 50 tại 20/25/30 có/không metadata, các biến thể chiều cao, dữ liệu đo, glyph/nét và Main/cache/snapshot/lấy đoạn. Bốn ca vốn hợp lệ giữ nguyên native trước/sau; Space 333656, trình bày DIM 193, ghi chú chia 1618, DIM đáy 1651 đạt. Core/app/ODA Debug build đạt.
- Dầm đầy đủ tỷ lệ 30 vẫn còn va ghi chú I/M phía trên với DIM 1100, được trả lỗi và chưa coi là dựng thành công. Chi tiết, ảnh thật và phạm vi kiểm chứng: `Tests/SECTION_LABEL_DIM_REPAIR.md`.

### Bổ sung tối ưu Space và DIM sau clip

- Renderer bố trí dùng lại footprint WPF theo đầy đủ dữ liệu primitive trong cùng thao tác. Bộ giải giữ bounds cụm và kết quả va chạm của trạng thái không đổi; dịch/sửa dữ liệu phải kiểm tra lại. Giữ vector, thứ tự/giới hạn thử, mọi quy tắc DIM và rollback; không sửa thư viện chung/KSD hoặc tự lưu dự án.
- Mẫu 8 Space đơn: trung bình 470,1 → 390,1 ms, trung vị 348,2 → 341,7 ms. Năm lần quét nhóm thành công trung bình 505,8 → 440,5 ms; ca bố trí lỗi/phục hồi 5603,4 → 1576,0 ms. Số liệu từ mẫu tái hiện, chưa bảo đảm hết giật trên dự án thực.
- 14 trạng thái Space trước/sau khớp toàn bộ native/model/lỗi. Cache footprint 237, Space/cold/Undo/Redo/pixel 333666, ma trận 30 cấu hình khớp trước/sau (14 thành công/16 lỗi có sẵn), SplitPresentation 193, DIM đáy D1 1651 đạt. AxisLayout vẫn lỗi khung chia như DLL trước sửa. Chi tiết: `Tests/SPACE_LAG_REVIEW.md`.

- Ứng viên ghi chú và thao tác kéo dùng sao chép tường minh năm primitive thường gặp, tách điểm/metadata/bulges và giữ đầy đủ thuộc tính vẽ; kiểu khác giữ đường sao chép cũ. Không đưa reflection của bản thử vào production.
- Kiểm tra mặt cắt loại sớm các cặp glyph/nét cách xa bằng bounds hình học thật có biên bảo thủ. Cặp gần, bounds không an toàn hoặc tọa độ lớn vẫn dùng nguyên phép giao WPF; giữ toàn bộ bố trí/kiểm tra cuối và cache cục bộ. Không sửa thư viện chung/KSD, không thêm worker hoặc ảnh tạm.
- Cùng ba mẫu tổng hợp, trung vị bốn lượt warm: ghi chú 121,7 → 32,1 ms (4 nhịp 1:25), 106,1 → 27,9 ms (4 nhịp 1:20), 260,8 → 75,4 ms (8 nhịp 1:25); toàn lượt dựng giảm 9–29%. Chưa phải thời gian toàn thao tác chỉnh sửa/Space hoặc cam kết trên dự án người dùng.
- Kiểm tra mới đạt 12150; đối chiếu 15 lượt native và hai ảnh WPF tỷ lệ 20/25 khớp trước/sau. Ma trận 30 cấu hình giữ cùng kết quả/lỗi (14 thành công, 16 lỗi bố trí có sẵn). RBS layout/edit, SplitNotes và Space/cache đạt; bộ IMNotes cũ vẫn dừng ở lỗi DIM Type1 như DLL trước sửa. Core/RCB/ODA Debug build đạt. Chi tiết và giới hạn tại `Tests/NOTE_COLLISION_PERFORMANCE.md`.

## Progress chia dầm song song theo từng dầm — 03/11/2026

- Giữ pool 2–4 tiến trình STA và phân phối động. Worker phát thêm frame tiến độ gắn RequestId, host xác minh trước khi nhận rồi chụp toàn bộ dầm đang chạy thành một thông báo nhiều dòng. Mỗi dòng có tên dầm, cách chia tại trục/tự do theo khung và công đoạn thực tế. Bên dưới là số dầm đã hoàn tất xử lý; bỏ thông tin số worker khỏi thông báo người dùng.
- Tiến độ lõi báo khi dựng/kiểm tra nguồn, lập phương án chia và chuẩn bị mặt cắt ngang; caller báo khi bố trí mặt cắt dọc, sắp xếp mặt cắt ngang và kiểm tra khung. Đường tuần tự dùng cùng callback. Chỉ Dispatcher caller cập nhật Progress, các task không gọi UI; timeout 15 phút tính cho toàn yêu cầu, không gia hạn theo frame tiến độ. Giữ bắt tay/đối chiếu DLL, BeamId, kết quả theo thứ tự nguồn và đóng worker khi lỗi.
- Main dùng tiêu đề RCB – Đang chia dầm, cấu hình instance Progress dùng chung để các dòng tự xuống hàng, giữ Progress đến hết cập nhật/vẽ bản chia và khôi phục tương tác trong Finally. Không sửa thư viện chung, KSD hoặc thuật toán hình học/DIM.
- Kiểm chứng cuối: core/kcs_rcb_app/ODA build Debug đạt; 281 kiểm tra worker thật đạt với 2/4 tiến trình, gồm snapshot đồng thời ít nhất hai dầm, tên/cách chia, callback trên caller, số hoàn tất, kết quả khớp tuần tự, lỗi giao tiếp/nghiệp vụ, fallback khi thiếu worker và dọn tiến trình. UI Progress đạt 6 kiểm tra bố cục/đóng/phục hồi trạng thái.

## Nhãn tỷ lệ ở đúng vùng mặt cắt — 03/11/2026

- Chừa khoảng giữa mặt cắt dọc và hàng mặt cắt ngang theo bounds vector nhãn MẶT CẮT NGANG thực tế và khoảng hở chữ. Nhãn ngang nằm ngay trên khung mặt cắt, bên dưới vùng hình dọc; không còn bị thuật toán tránh va chạm đẩy lên chung với nhãn dọc. Dịch cả hàng mặt cắt, giữ tương quan bê tông/thép/DIM/ghi chú và giá trị đo.
- clsRCB_EditorTheme.Create_Scale_Label là một nguồn dựng vector cho cả đo khoảng trống trong RCB_Render_Ex_Arrange_Sections và vẽ overlay Main. Tái sử dụng phép đo theo từng tỷ lệ trong một lần bố trí; giữ cache vector và vị trí khi pan/zoom, giữ kiểm tra khung/ô góc và FitDrawing bao phủ nhãn. Phép ghép mặt cắt dùng chung trong core cho Main/bản vẽ xuất; không có nhánh bố trí DIM riêng tại View.
- Core/kcs_rcb_app/ODA build Debug đạt. 112 kiểm tra Main đạt, gồm nhãn ngang nằm giữa đúng hai vùng tại tỷ lệ mặc định và sau đổi tỷ lệ riêng; 12.206 kiểm tra vector nhãn/khung đạt. Đã xem ảnh WPF thật kcs_rcb_app/Tests/artifacts/beam-scale-main/region-caption-positions.png từ mẫu dầm kiểm thử. Không dùng ảnh minh họa AI làm chứng cứ và chưa mở DWG native trong KSD.

## Vector thông tin khung một dòng — 03/11/2026

- clsRCB_EditorTheme.Create_Scale_Label bổ sung tùy chọn singleLine cho chuỗi thông tin khung triển khai, giữ chung font Segoe UI, cấu hình chiều cao chữ MID, bộ dựng glyph và nét nhấn. Mặc định False giữ nguyên nhãn hai dòng và cách đo khoảng trống của mặt cắt ngang. Main chuẩn bị chuỗi từ số khung/tỷ lệ triển khai/hệ số/kích thước thực và dùng cùng vector để đo/vẽ; không đổi thuật toán DIM hoặc dữ liệu dự án.
- Kiểm chứng: core/kcs_rcb_app/ODA build Debug đạt. 123 kiểm tra Main đạt, gồm chuỗi một dòng, số khung, tỷ lệ gốc, hệ số 1,0/1,1/2 và kích thước vùng hiện hành; 12.206 kiểm tra vector nhãn/khung đạt. Đã xem ảnh WPF thật tại kcs_rcb_app/Tests/artifacts/split-scale-label-layout/split-space-label.png. Không sửa thư viện chung hoặc KSD.

## Tỷ lệ hình học mặt cắt ngang theo RCB_NET — 03/11/2026

- Hệ số dựng hình mặt cắt ngang = tỷ lệ mặt cắt / 25. Ví dụ 1:25 dùng hệ số 1; 1:50 dùng 2; 1:10 dùng 0,4. B/H, vị trí và đường kính thép, cốt đai, chiều dày/độ lệch sàn được dựng theo hệ số hiện có của renderer; chữ/ký hiệu tiếp tục theo tỷ lệ bản vẽ.
- Tỷ lệ riêng của dầm ưu tiên hơn SectionDrawScale trong thiết lập chung. RCB, RBS độc lập và preview thiết lập ghi chú cùng dùng clsFunc_RBS.Get_Section_Scale_Factor; không đặt thuật toán tỷ lệ riêng tại Main/bản chia. ScaleFactor cũ trong dữ liệu được tính lại trên bản sao render, không sửa nguồn.
- DIM native dùng hệ số đo nghịch đảo 25/tỷ lệ, giữ số đo thật: B300/H500 ở 1:50 có hình học 600×1000 nhưng DIM ghi 300/500. Giữ dữ liệu tiết diện, cấu tạo thép, số lượng/chiều dài thống kê. Không thay đổi quy tắc hình học mặt cắt dọc hoặc scale khung triển khai trong lượt này.
- Kiểm chứng: 70 kiểm tra tỷ lệ 10/25/40/50 (RCB riêng/chung, RBS, DIM, nguồn và CTK); 3333 bố trí RBS; 116 thống kê RBS; 137 Main/tỷ lệ/lưu/rollback; 265 palette Revit; 12206 bố trí nhãn bản chia đạt. Core/kcs_rcb_app/ODA Debug build đạt. Đã xem ảnh WPF thật tại Tests/artifacts/section-scale-geometry/section-scale-50.png. Chưa kiểm chứng DIM trong DWG native; không sửa KSD/thư viện chung.
## Xếp nhiều dầm vào khung chung — 03/11/2026

- Duyệt đúng thứ tự dầm/đoạn, xếp nguyên cụm đoạn và mặt cắt tương ứng từ trên xuống. Còn chỗ thì nhận dầm kế tiếp; thiếu chỗ chuyển cả cụm sang khung mới. Không co hình/chữ/DIM, không xếp cạnh nhau hoặc sắp theo kích thước. Một dầm riêng giữ cách xếp cũ.
- Lõi Shared giữ BeamLayouts nguồn và PackedBeamLayouts xuất; aggregate Parts/Sections/Regions là bố trí hiển thị. Đo bounds native/tên thật, giữ nới 100 mm, kiểm tra vừa khung và liên kết đủ mặt cắt. Một khung có một nhãn/vùng chọn/đường bao xuất. Khung khác cỡ/tỷ lệ/hệ số không gộp.
- Hệ số khung chung cập nhật đủ thành viên theo giao dịch, ghi map của từng dầm sau thành công; lỗi giữ bản nhận trước. Giữ zoom, Progress, pipeline DIM, cache và pool worker. Tách PlanningSettings để cách đặt cụm không làm đổi thuật toán cắt native; chuyển map mẫu số legacy theo vùng cũ trước khi chia lại.
- Kiểm chứng: file bốn dầm D1-SAVED/MC2/D3/D1 cho 8 đoạn trong 3 khung; 525 kiểm tra lõi/Main/payload native đạt, gồm B350/H700/tỷ lệ ngang40, source không đổi, DIM/Offset xuất, không chồng bounds, chọn/scale/lưu/mở lại/rollback và chia lại riêng một dầm. Worker thật 291 kiểm tra đạt với 2/4 tiến trình và số thập phân tùy chỉnh; đường tuần tự khớp. Hồi quy native 193, chia trục/tự do 309, ghi chú 1618 đạt. Chi tiết/ảnh và giới hạn tại Tests/SHARED_FRAME_LAYOUT.md.
## Thép tách rời thẳng lớp và ghi chú ở giữa thanh — 03/11/2026

- Gom theo phía trên/dưới và I/M/K/K3; các mảnh cùng nhóm dùng chung cao độ thân, không xếp riêng từng gối. Giữ X, chiều dài, móc/profile và mọi mảnh vật lý; mốc thân là trung điểm đoạn có hình chiếu X dài nhất. Các lớp ngoài nhau dùng footprint toàn bộ hàng gồm DIM, cách nhau ít nhất 100 mm.
- Ghi chú một dòng dạng vòng số hiệu + NØFi (L = ... mm), lấy số hiệu/quy cách thực và chiều dài CTK của mảnh. Dùng builder hiện có để giữ kiểu chữ/vòng, bỏ leader/stick chỉ tại cách thể hiện tách rời. Tâm ngang toàn bộ glyph/vòng trùng (Xmin+Xmax)/2 của thanh; mép dưới cụm cách mép nét cao nhất của thanh đúng DrawScale mm (1 mm giấy × tỷ lệ). Đo qua renderer WPF, không suy từ insertPoint hoặc chiều cao chữ.
- Giải DIM nền/trục trước khi thêm thép minh họa; giữ phạm vi trục nguồn, không kéo dài qua các DIM ngắn của hàng thép. Sau thêm chỉ kiểm tra toàn cảnh trước nhận cache. Giữ đủ kiểm tra glyph/vòng với thép, DIM và cụm khác. DIM cùng lớp cần bố trí lại dùng lõi chung, giữ điểm đo/số đo; không dịch riêng thanh hoặc ghi chú để né va chạm. Lớp lót dầm móng chỉ thêm một lần.
- 865 kiểm tra tập trung đạt: ba gối × M/K/K3 cả trên/dưới, B350/H700 và B300/H500 tại 25; mẫu xiên ở 50; dầm móng; ink center/gap, CTK, mọi primitive/điểm/móc, Main/native DIM, render lặp, dữ liệu lỗi, Designer/Undo/Redo/hủy. Hồi quy DIM origin 1012 và SplitPresentation 193 đạt. Đã xem ảnh WPF thật Tests/artifacts/detached-layer-notes/detached-aligned-25-0.png. Core/app/ODA build đạt; app tại kcs_rcb_app/bin/DetachedNotesReview, DLL core đồng SHA-256. Bộ DetachedBars cũ còn lỗi DIM 5000/gối 150 ở baseline 1:20; không coi toàn bộ dữ liệu/tỷ lệ đã đạt. Chưa kiểm chứng DWG trực tiếp; không sửa KSD/thư viện chung.
## Main áp dụng cách thể hiện thép dọc toàn dự án — 03/11/2026

> Mốc ban đầu được bổ sung bằng tự chia lại ở mục tiếp theo; hành vi bỏ bản chia/chia lại thủ công không còn áp dụng khi đổi chế độ.

- App kcs_rcb_app bổ sung hai lựa chọn trong Thiết lập → Cách thể hiện thép dọc, áp dụng tất cả dầm full ở mọi tầng. Dùng lại cờ model và pipeline/worker/cache của core, không tạo cách render/DIM riêng tại Main.
- Giữ Progress tới hết nhận/ghép/hiển thị; dựng bản sao bằng tối đa 4 worker STA, nhận toàn bộ cache hợp lệ rồi commit. Một dầm hoặc thiếu worker giữ tuần tự. Lỗi không nhận dở; thành công bỏ bản chia cũ, giữ hệ số khung và tỷ lệ cho lần Chia lại.
- 115 kiểm tra ngầm trên bộ build MainPresentationReview đạt, đối chiếu worker/tuần tự, model/JSON, cache đa tầng và rollback. Không sửa code core, thư viện chung hoặc KSD trong chức năng này; có build lại core hiện hành để kiểm tra app. Giới hạn và SHA-256: [báo cáo Main](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/MAIN_LONGITUDINAL_PRESENTATION.md>).

## DIM móc neo đứng của thép tách rời — 03/11/2026

- Cùng bộ dựng hàng thêm DIM Y native cho cạnh neo đứng đầu/cuối từ đường thân thật, bỏ mũi M; đặt DIM ngoài trái/phải, căn hàng chỉ trên DIM X. Giữ nguyên hình/CTK/DIM ngang và bounds/worker/Progress/chia lại.
- 76 kiểm tra móc, 67 M và 86 chia lại đạt; core build đạt và review app nhận DLL/worker. Đã xem ảnh thật thanh 8: móc 250 và ngang 60/1.140, L=1.450. Không sửa KSD/thư viện chung. [Bằng chứng/giới hạn](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/DETACHED_HOOK_DIMENSIONS.md>).

## DIM M tách rời lấy đầu thân, bỏ mũi ký hiệu — 03/11/2026

- Dùng cùng quy tắc lấy điểm thân của RebarNotes theo cờ mũi hiển thị của renderer. DIM M trên/dưới nhận hai đầu thân từng mảnh, giữ neo thật, I/K/K3, hình thép và CTK. Ca M số 9 ở D1: 1.700 + 1.700, L vẫn 3.400 mm.
- 67 kiểm tra tập trung, 17 va chạm và 86 chia lại đạt; ảnh WPF đã xem, core build đạt và review app nhận DLL/worker. Không sửa KSD/thư viện chung, chưa kiểm chứng DWG trực tiếp. [Báo cáo](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/DETACHED_M_BODY_DIMENSIONS.md>).

## Tách thép vẫn nhận khi DIM/ghi chú va chạm — 03/11/2026

- Người dùng cho phép va chạm phần tách rời. Validator chung nhận cặp có thành phần `RCB_DETACHED_`, bỏ kiểm tra ghi chú tách riêng đang chặn trùng. Vẫn giữ chữ/nét/DIM và hình học dữ liệu, native DIM/cốt thép/chiều dài; cặp DIM thường và lỗi hình học/khung không được miễn.
- D1 bốn nhịp, DIM 60/1.140 và mẫu dầm dốc DIM 50 ở 1:50 đều dựng được. 17 kiểm tra chính sách, 86 chia lại và 193 native đạt; core build đạt, review app nhận DLL/worker mới. Không sửa KSD/thư viện chung. [Báo cáo hiện hành](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/DETACHED_ALLOW_COLLISION.md>).

## Tự chia lại theo thiết lập riêng khi Main đổi cách thể hiện thép — 03/11/2026

- Thêm `Try_Resplit_Stored` để lấy đúng ID và `PlanningSettings`/`Settings` của các dầm đã chia, truyền vào cùng lõi/worker hiện có; chỉ trả kết quả khi cả lô hợp lệ. Chia thường và chia lại dùng chung thuật toán, giữ API cũ.
- App dựng trên bản sao, giữ tỷ lệ/hệ số khung, cấp bản gốc mới từ cache và nhận nguyên tử cùng đổi chế độ. Progress bao gồm chia lại/ghép/hiển thị; lỗi giữ cờ/cache/bản gốc/bản chia/chữ ký nguồn cũ. Không chia thêm dầm chưa chia; chỉ áp dụng snapshot đang giữ trong phiên Main.
- 86 kiểm tra mới, 115 hồi quy Main, 309 tại trục/tự do và 193 native đạt. Core/app build MainPresentationReview đạt; đã xem ảnh WPF native, không sửa KSD/thư viện chung hoặc bỏ kiểm tra. [Báo cáo và giới hạn](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/MAIN_PRESENTATION_AUTO_RESPLIT.md>).

## Progress khi đổi cách thể hiện thép dọc — 03/11/2026

- cbbLongitudinalPresentation_SelectionChanged dùng clsProgressBar có sẵn. Tách thép hiện “RCB – Đang tách thép dọc”; chuyển lại dùng tiêu đề đổi cách thể hiện. Progress hiện trước sao chép model/CommitBeamModel, báo bước kiểm tra/dựng và cập nhật bản vẽ; đóng sau refresh/fit/draw và lượt Dispatcher hoàn tất hiển thị.
- Đóng popup cài đặt, khóa Designer và chặn thao tác đổi chế độ lồng trong khi xử lý. Dùng indeterminate, không gán phần trăm giả; giữ luồng STA hiện có. Finally luôn đóng Progress, phục hồi IsEnabled và cờ xử lý kể cả khi lỗi. Commit/rollback/Undo/Redo giữ luồng cũ; không sửa thư viện chung hoặc thuật toán render.
- Core/app/ODA build Debug đạt, DLL core đồng SHA-256 ở bản build app bin/DetachedNotesReview và ODA. 23 kiểm tra lifecycle WPF đạt: trước render, giai đoạn cập nhật, khóa form, indeterminate, chống lồng, popup, thành công/không đổi, Undo/Redo, chuyển lại, lỗi nghiệp vụ và ngoại lệ, không sửa seed. Ảnh thật Tests/artifacts/detached-progress/detached-progress.png; runner Tests/Run-DetachedProgressTests.ps1.

## DIM thép tách rời: cùng hàng và khe hở chân gióng — 03/11/2026

- DIM đầu/cuối của tất cả gối trong cùng lớp dùng một cao độ chung. Khoảng chân lấy Get_DimFoot; nếu vướng, dịch hoặc đổi phía cả hàng, không đẩy riêng DIM sang tầng khác. Giữ điểm đo tại đầu thanh/tim gối, số đo, hình móc, ghi chú và dữ liệu CTK. DIM mới dùng Get_DimStyle theo tỷ lệ.
- Adapter clsRCB_DimensionLayout.Create_Preview dùng renderer DIM chung và lùi riêng đầu nét gióng theo Get_DimSpace; không đổi native DIM hoặc renderer dùng chung. Các đường đo bounds/kiểm tra/preview dùng cùng adapter, nhận cả tiền tố ghép tầng. Nét gióng chung trạm/cùng hàng được tiếp xúc; không bỏ kiểm tra chữ.
- 3.846 kiểm tra tập trung đạt; hồi quy DIM origin 1.012 và SplitPresentation 193 đạt. Ảnh WPF thật và các ca B/H/cấu hình: [Tests/DETACHED_DIM_ALIGNMENT.md](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DETACHED_DIM_ALIGNMENT.md>). Mẫu dầm dốc loại 1 tại 1:50 có DIM 50 mm không thể căn chung mà hết va chữ/chân; nay trả lỗi thay vì tách tầng như trước, giữ dữ liệu và không có kết quả dở. Chưa kiểm chứng khe hở DIMEXO trong DWG native; không sửa KSD/thư viện chung.
- Build Debug core/app/ODA đạt; bản app bin/DetachedNotesReview đã nhận DLL core mới nhất và đồng SHA-256 với core/ODA. Phiên ứng dụng đang chạy cần nạp lại DLL.

## DIM giao biên: kẹp đầu tới điểm cắt, giữ chữ gốc — 03/11/2026

- Theo mẫu được người dùng duyệt: DIM bị cắt trên đoạn chia đưa đầu vượt biên tới điểm cắt; đầu còn nằm trong đoạn giữ nguyên. Nếu cả hai đầu vượt hai biên thì kẹp cả hai. Giữ chữ số gốc, kể cả nhãn thay thế số đã có; không tính lại số đo hiển thị từ khoảng ngắn đi. Ví dụ DIM gốc 500 từ X=10.150 đến 10.650, đoạn kết thúc X=10.444,6328125: x2 trình bày tới điểm cắt nhưng chữ vẫn 500.
- Chụp chữ bằng renderer DIM hiện có trước khi đổi tọa độ, giữ hệ số, style, tỷ lệ, hàng/foot và phía đặt. DIM xiên nội suy hai Y theo đường đo gốc; chuỗi liên tục tách theo các khoảng gốc và giữ giá trị từng khoảng. DIM nằm trọn không đổi. Đầu nào vượt biên phụ thuộc hướng DIM, không giả định x1 luôn bên trái.
- Biên kẹp là vùng hình thực có nét ngắt (physicalClip), gồm phần giữ gối ở chế độ tại trục; clip logic tiếp tục quyết định DIM thuộc đoạn. Không sửa dữ liệu hình thép, DIM dầm gốc/Main/vDesign hoặc snapshot nguồn. Không tạo renderer DIM riêng, không bỏ kiểm tra va chạm.
- Quy tắc này thay các mốc cũ yêu cầu đo lại giá trị phần DIM bị cắt, từ chối nhãn thay thế giao biên hoặc giữ cả hai đầu chuỗi DIM thép đáy dù vượt đoạn. Những quy tắc cũ chỉ là lịch sử, không còn là kỳ vọng hiện hành của bản chia.
- Core dùng cùng Try_Extract/Try_Create cho nhánh lấy đoạn và các backend nhận native DIM đó. Ca D1 cũ bị va DIM500–RCB_SPLIT_BREAK_RIGHT đã chia thành 4 đoạn; chưa xác minh chèn DWG trực tiếp trong lượt này.
- Chứng cứ: Tests/Run-ClippedDimValueTests.ps1 đạt 372 kiểm tra (20/25/30, cắt trái/phải/hai phía, đảo chiều, hệ số/nhãn số, xiên, liên tục, physicalClip và D1 thật); ảnh Tests/artifacts/clipped-dim-value/D1-after-clipped-DIM500.png. Hồi quy trình bày native đạt 193; nhóm DIM gốc/nhãn thay thế nền đạt 17 với kỳ vọng cập nhật theo yêu cầu mới. Chưa chạy lại toàn ma trận cũ có assertion bắt tọa độ bản chia phải trùng nguồn khi qua biên.

## Chiều dài L của thép tách rời nằm dưới thanh — 03/11/2026

- Tách phần L khỏi ghi chú số hiệu/quy cách phía trên. Số hiệu trong vòng tròn và NØFi giữ phía trên; L = … mm thành dòng riêng phía dưới, căn giữa theo bounds glyph thật và toàn bề rộng hình mảnh.
- Giữ giá trị chiều dài CTK vật lý đang dùng, số lượng/đường kính, hình thanh/móc, metadata chọn thanh/mảnh. Khoảng hở hai phía dùng tỷ lệ hiện hành; bounds hàng tính cả dòng L trước khi xếp các hàng/DIM. Không thay công thức chiều dài hoặc thêm thiết lập.
- Thực hiện trong clsRCB_DetachedBars của pipeline chung, Main/vDesign/bản chia nhận cùng kết quả; không sửa View, KSD hoặc thư viện dùng chung. Chính sách va chạm phần tách rời đã chốt giữ nguyên.
- Kiểm chứng renderer WPF thật: 48 kiểm tra cho thanh 3.500 mm 2Ø16 thẳng/dốc ở 20/25/50 và toàn pipeline dầm mẫu; chiều dài/nhãn/metadata, nguồn và dữ liệu thanh vật lý giữ nguyên. Ảnh Tests/artifacts/detached-length-below/L-below-steel.png và full-detached-L-below.png; runner Tests/Run-DetachedLengthBelowTests.ps1 chạy ẩn, không mở form. Chưa kiểm chứng DWG native trực tiếp.

## 04/11/2026 — Đọc trực tiếp RCBc4, hình học trước và cốt thép theo RCBc cũ

- Lệnh Mở của kcs_rcb_app nhận `.rcbc4` trực tiếp; đọc toàn bộ hình học rồi chuyển thép trên ứng viên, dùng pipeline render/worker/cache/Progress hiện có trước khi nhận Main. Lưu sang JSON mới, không ghi đè nguồn; lỗi giữ dự án, đường dẫn và cache trước đó.
- Dùng parser DataTag, kiểu serial thiết kế và API mốc thông thủy có sẵn. Giữ phân đoạn thép chủ theo exporter RCBc 2023; Designer không kéo đoạn đầu thành thanh toàn tuyến. Core cho phép các đoạn chủ nối tiếp phủ kín toàn tuyến, vẫn chặn thiếu/chồng đoạn hoặc thanh đơn rút ngắn.
- Fixture thật: 3 mặt bằng (3F rỗng), 48 tuyến/216 nhịp/182 nhóm thép; 852 kiểm tra nhập/pipeline/JSON, 198 mốc thép và 806 mở dự án worker đạt. Core/app/ODA build Debug đạt; đã xem ba ảnh WPF ở 1:25. Không sửa KSD/thư viện chung, chưa kiểm chứng UI hộp thoại hoặc DWG native.
- Contract: [THUAT_TOAN_NHAP_RCBC.md](THUAT_TOAN_NHAP_RCBC.md). Bằng chứng: [RCBC_IMPORT.md](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/RCBC_IMPORT.md>). KB: [Mở file RCBc](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md#mở-file-rcbc).

## 05/11/2026 — DIM mặt đứng khi tách thép trên / dưới

- Lõi render bỏ mốc DIM đầu cắt thép trên và chuỗi DIM gia cường dưới khi tách rời. Chuỗi trên còn lại theo mốc hình học dầm phụ, trụ hoặc bậc Type3. Giữ DIM bê tông, gối, đai, trục, cao độ và DIM native theo từng hàng thép tách rời. Nguồn chung đi qua kiểm tra va chạm trước khi ghi cache. [Quy tắc](THUAT_TOAN_SAP_XEP_DAM.md#dim-mặt-đứng-khi-tách-thép-trên--dưới--05112026).
- Chạy lại 47 cấu hình, gồm đủ 20 ca lỗi trước đó. 29/29 cấu hình tách thép đạt cả full và chia, gồm ba ca nhịp 1.500 mm từng vướng DIM 45. 17 ca thép trong thân vẫn báo lỗi bố trí cũ. Cùng 17 bộ đầu vào ấy đạt khi bật tách rời. Ca đối chứng thép trong thân trùng dữ liệu native full và chia trước sửa. [Bảng kết quả và đường dẫn ảnh](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/beam-note-length-matrix/detached-body-dims-report/results.csv>).
- Build Debug core, RCB và ODA đạt tại `bin/DetachedBodyDimensionsReview`. Kiểm tra cache khớp với dựng mới ở 30 kết quả đạt. Ca dầm phụ/trụ giữ đúng mốc khi đọc snapshot, bộ trình bày native đạt 193 kiểm tra và Main chia lại đạt 86 kiểm tra. Phạm vi xác minh là WPF và dữ liệu native của bản chia. [Tổng hợp kiểm chứng](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/beam-note-length-matrix/detached-body-dims-report/summary.json>).

## 05/11/2026 — Mở và dựng preview dầm đơn giản

- Tái hiện lỗi vòng ghi chú thép dưới chạm trục với Type 01, B220/H300, L5000, gối 220 mm, thép 3Ø18 tại 1:25. Lõi bố trí giữ vị trí mẫu nếu hợp lệ và thử dịch cụm ghi chú bị vướng bằng footprint thật. Giữ chân đường dẫn, stick, nội dung, cỡ chữ/vòng, hình học thép, điểm đo và giá trị DIM. [Quy tắc bố trí](THUAT_TOAN_SAP_XEP_DAM.md#ghi-chú-dầm-đơn-giản-khi-mở--05112026).
- Sửa thứ tự tuần tự hóa nội bộ để tham số profile đã lưu được đọc sau kiểu nhịp, tránh phục hồi nhầm kích thước mẫu khi mở lại. Tệp dự án dùng định dạng hiện có.
- Build Debug core đạt. Hồi quy WPF 1.026 kiểm tra đạt, gồm 45 cấu hình preview, 9 ca thép tách rời và mở lại dự án chứa đủ chín mẫu qua đường tuần tự/worker. Kiểm tra độc lập giao vòng–trục và đối chiếu dữ liệu. [Runner](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/Run-SimpleBeamNotesTests.ps1>), [ảnh trước](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/simple-note-layout/regression/Type01-before.png>), [ảnh sau](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/simple-note-layout/regression/Type01-after.png>).
- Hồi quy ghi chú chia tự do đạt 1.618 kiểm tra và hồi quy worker chia x64 đạt 295 kiểm tra. Ca riêng DIM500 trên dầm đầy đủ dừng ở cùng phép tìm DIM trong cả DLL trước và sau sửa. Bản kcs_rcb_app Debug đã nhận core và hai worker cùng lượt build.

## 05/11/2026 — Chữ block cao độ theo chênh cao độ tầng

- `LevelLabelOffset` chỉ phục vụ trình bày. Lõi dựng thay `text_string` của chữ gắn với COS_CD sau bố trí, bảo toàn dữ liệu `Level` nguồn, mốc tương đối và tọa độ các đối tượng. Giữ tiền tố mốc A/B/C và định dạng ba số lẻ của bản vẽ.
- Sau khi đổi chữ, lõi dùng kiểm tra va chạm hiện có. Main, Designer và các caller dựng native nhận cùng nội dung, mức bù được đưa vào chữ ký nguồn vì lưu cùng model. [Danh sách tầng](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md#danh-sách-tầng).
- Khi dựng lại dầm hai mái trong form nhập nhanh, truyền mức bù vào bản nháp để preview và kết quả hoàn thành dùng cùng chữ cao độ.

## 05/11/2026 — Nét dẫn ngang cho ghi chú cốt đai mặt cắt

- Lõi bố trí RBS/RCB chọn hàng có giao với đúng đường bao đai. Từ mép vòng số hiệu vẽ một nét ngang tới giao điểm xa nhất, giữ vạch xiên 45° có tâm tại mỗi giao điểm. Cặp đai chính và bổ sung tiếp xúc theo thứ tự hiện có.
- Hồi quy đạt 3.168 kiểm tra. Ma trận 153 tổ hợp xác nhận nét dẫn và tick ở 126 ca dựng được; 27 ca thiếu chỗ cho ba lớp thép. Build Debug Core/RCB/ODA đạt. [Quy tắc và chứng cứ](THUAT_TOAN_BO_TRI_GHI_CHU_RBS.md#nét-dẫn-ghi-chú-đai-luôn-nằm-ngang).

## 05/11/2026 — Bỏ kiểm tra va chạm DIM–DIM

- Bộ kiểm tra bố cục chung bỏ qua các cặp thành phần thuộc hai DIM và giữ kiểm tra ghi chú với DIM. Hồi quy trình bày đạt 196 kiểm tra, gồm hai DIM chồng nhau giữ nguyên hàng và trường hợp chữ va DIM vẫn được xử lý. Hồi quy ghi chú chia tự do đạt 1.618 kiểm tra.
- Build Debug core và kcs_rcb_app đạt. Harness mở `DAM.rcbc4` ở 1:25 thành công và chuẩn bị preview cho 122 dầm trên 16 mặt bằng. [Quy tắc pipeline render chung](THUAT_TOAN_SAP_XEP_DAM.md#quy-tắc-bắt-buộc-cho-pipeline-render-chung).

## 06/11/2026 — Bản xem chẩn đoán khi dựng hình lỗi

- Designer, Main và form RBS hiện phần hình renderer đã dựng cùng thông báo lỗi trong viewport chẩn đoán riêng. Khi có bounds giao do validator trả về, viewport hiển thị dấu vị trí va chạm. RBS giữ bê tông, đai và các lớp thép đã dựng trước lớp lỗi.
- Hình chẩn đoán qua worker preview được tách khỏi kết quả hợp lệ. Thao tác lỗi giữ dữ liệu và cache đã nhận, còn lần dựng hợp lệ tiếp theo gỡ lớp chẩn đoán. Lỗi phát sinh trước khi có hình vẫn hiện thông báo.
- Build Debug Core, kcs_rcb_app và ODA đạt. Kiểm thử ngầm đạt 25 kiểm tra tập trung cho dầm 1:40, RBS B220×H220, hai editor WPF và worker Main. Hồi quy trình bày đoạn chia đạt 196, ghi chú RBS đạt 3.168 và lưu dự án đạt 12 kiểm tra. Phạm vi kiểm tra là WPF và dữ liệu native trong worker preview. [Log](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/diagnostic-preview/diagnostic.out.log>) · [Ảnh RCB](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/diagnostic-preview/runtime/rcb-main-diagnostic.png>) · [Ảnh RBS](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/diagnostic-preview/runtime/rbs-diagnostic.png>).

## 06/11/2026 — Giảm lượt kiểm tra khi tách thép dọc

- Bộ tách vẫn kiểm tra toàn cảnh sau khi xếp thép, DIM và kéo trục. Renderer bỏ lượt kiểm tra kế tiếp khi giữ cùng bản vẽ. Nếu thực sự thêm lớp lót móng, renderer kiểm tra lại trước khi nhận cache. Các lần kiểm tra sau thay đổi chữ, ghép hoặc chia vẫn theo pipeline chung.
- Đo ngầm Debug 1:25, mỗi tiến trình dựng chế độ trong thân trước rồi dựng tách rời 7 lượt. Trung vị sáu lượt ấm ở cặp đo liền nhau đầu tiên giảm từ 191 xuống 167 ms với dầm 4 nhịp có 2 thanh nguồn, và từ 942 xuống 781 ms với D1 có 29 thanh nguồn. Lượt kiểm tra bị bỏ tương ứng có trung vị 36 và 168 ms trong lần đo trước sửa. Các lượt sau có dao động thời gian máy, riêng số lần gọi kiểm tra và SHA-256 hình native, mặt cắt, dữ liệu thép đều lặp lại đúng.
- Ca móng có lớp lót 100 mm vẫn chạy lượt kiểm tra sau khi thêm hai đối tượng lót. Mẫu đầu vào sai vẫn bị từ chối. Hồi quy trình bày đoạn chia đạt 196 kiểm tra, chiều dài dưới thép tách rời đạt 48. Core và ODA build Debug đạt. Main build Debug ở thư mục kiểm thử riêng vì DLL trong thư mục Debug thường của Main đang bị khóa. Số đo chỉ bao gồm renderer, không gồm thời gian cập nhật cửa sổ. [Trước](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/detached-validation-performance/1-before.csv>) · [Sau](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/detached-validation-performance/2-after.csv>) · [Đo lại sau](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/detached-validation-performance/3-after.csv>) · [Đo lại trước](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/detached-validation-performance/4-before.csv>).

## 06/11/2026 — Dời DIM đứng đo bậc trên Type 3

- Bộ bố trí dùng chung dời cột DIM bậc trên khi có va chạm, giữ hai điểm đo và giá trị. Khi hết vị trí thử, giữ DIM ở vị trí ban đầu và tiếp tục dựng. Bộ kiểm tra bố cục chung cho phép va chạm trình bày còn lại của ba DIM đứng Type 3. [Quy tắc bố trí](THUAT_TOAN_SAP_XEP_DAM.md#bố-trí-dim-đứng-type-3).
- Tái hiện bằng mẫu B300 × H700, hai nhịp 5.000 + 5.000 mm và bậc 100 mm. Cả chín tổ hợp Type 3 ở nhịp đầu, nhịp sau hoặc cả hai tại tỷ lệ 1:20, 1:25 và 1:30 đều dựng được. Bản trước sửa báo va chạm `RCB_BAR_1` với DIM bậc trên ở chín tổ hợp. Hồi quy trình bày đạt 234 kiểm tra, gồm bậc 90/100/110 mm, giữ điểm đo và vẫn dựng khi các vị trí thử bị chặn.

## 06/11/2026 — Cho phép DIM đứng Type1 chạm hình thân dầm

- Lõi bố trí nhận DIM độ nhấn Type1 khi va vùng hoặc nét biên thân dầm có định danh Beam. Giữ vị trí, trị số và điểm đo DIM. Kiểm tra ghi chú vẫn xử lý theo quy tắc hiện hành.
- Mẫu tái hiện B300 × H500, bốn nhịp 5.000 mm, nhịp đầu nhấn 50 mm, dùng neo tay 150 mm cho thép dưới để tách lỗi làm tròn neo khỏi ca kiểm tra. Bản trước báo va chạm polygon với DIM Type1. Bản mới dựng được ở 1:20, 1:25 và 1:30. Hồi quy đạt 245 kiểm tra, gồm ca ghi chú chồng chữ DIM vẫn báo lỗi. [Log hồi quy](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/type1-dim-after/stdout.log>) · [Ảnh renderer WPF](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/type1-dim-after/Type1-drop-50.png>).
- Hồi quy ghi chú chia tự do đạt 1.618 kiểm tra. Build Debug Core, kcs_rcb_app và ODA đạt với DLL thư viện có sẵn. Đã xem ảnh renderer WPF của mẫu 1:25. Kiểm tra dùng dữ liệu tái hiện, chưa chạy trên tệp dự án gốc hoặc DWG native. [Ảnh WPF](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/type3-top-step/after/D1-5000-5000-H700-Step100-25-0.png>) · [Log trước](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/type3-top-step/before/test.stdout.log>) · [Log sau](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/type3-top-step/after/test.stdout.log>).

## 06/11/2026 — Dùng lại kết quả dựng khi sửa hình học Designer

- Khi áp dụng chỉnh sửa nhịp, gối hoặc kiểu dầm, Designer trình bày bản vẽ và mặt cắt từ lượt kiểm tra ứng viên. Dùng thiết lập và cache của Designer trong lượt đó. [Quy tắc pipeline](THUAT_TOAN_SAP_XEP_DAM.md#nhận-kết-quả-dựng-khi-sửa-hình-học-trong-designer).
- Đo ngầm trên cùng mẫu tái hiện Type 3 hai nhịp 5.000 + 5.000 mm, H700, bậc trên +700 mm, đáy xiên −100 mm, tỷ lệ 1:25. Hai cặp trước/sau xen kẽ, mỗi bản 20 lượt sau khởi động. Trung vị từ áp dụng tới Dispatcher idle giảm từ 757,59 xuống 380,51 ms, khoảng 50%. Hai lượt dựng giảm còn một qua observer. [Số đo](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/rising-type3-lag/reuse/timing-summary.csv>).
- Đối chiếu trùng dữ liệu model, thép, hình native, mặt cắt và viewport sau ba lần chỉnh profile, Redo và chỉnh gối. Pixel preview mặt đứng trùng ở ba lần chỉnh profile. Nhập mốc ngoài nhịp giữ nguyên dữ liệu và preview, Undo/Redo hoạt động. Hồi quy bố trí 234 kiểm tra đạt, gồm ca DIM Type 3 còn va chạm vẫn dựng. Đã xem [ảnh Designer](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/rising-type3-lag/reuse/after/verify/edit-1.png>). Số đo dùng mẫu tái hiện từ ảnh, chưa đo tệp dự án gốc.
- Build Debug Core và ODA đạt. kcs_rcb_app build vào `bin/RisingType3Reuse` do DLL ở thư mục Debug mặc định đang bị khóa.

## 06/11/2026 — Khoảng hở giữa vòng trục và tên dầm RBS

- Khung đo chữ trước đây chưa tính phép lật Y tại điểm chèn của renderer. Bố trí tên dầm có vòng trục dùng footprint nét/chữ thật và chừa khe bằng bốn lần chiều cao chữ nhỏ. Preview thiết lập ghi chú dùng cùng bước bố trí.
- Mẫu D2 dựng lại từ ảnh với mặt cắt 220×500, trục A, chiều dài 5.000 mm, đai Ø8a150 và tỷ lệ 1:25. Khe theo đo WPF từ −46,83 lên 249,88 mm mô hình, xấp xỉ 10 mm trên giấy. Hồi quy kiểm tra thêm 1:20 và 1:30, giữ số đo 220/500. Bộ RBS đạt 3.189 kiểm tra. [Trước sửa](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/rbs-title-gap/before/D2-220x500-25.png>) · [Sau sửa](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/rbs-title-gap/after/D2-220x500-25.png>).
- Build Debug Core và ODA đạt. Build kcs_rcb_app ở `bin/RbsTitleGap`. Kiểm chứng bằng renderer WPF trên dữ liệu tái hiện, chưa kiểm tra tệp dự án gốc hoặc DWG native.

## 06/11/2026 — Đầu gióng DIM bề rộng bám từng gối

- Hai DIM 150 của gối trục 2 trên D1 dùng đáy gối trục 2 thay cho đáy gối thấp nhất toàn tuyến. Ở 1:25, đáy gối Y=350 mm, đầu gióng Y=250 mm và hàng DIM Y=−1300 mm. Đã đối chiếu hai đầu gióng bằng renderer WPF.
- Chân gióng vùng đai và tim trục trên mặt đứng dầm gốc vẫn theo mốc đáy thấp nhất. Core và kcs_rcb_app build Debug đạt, bản chạy ở `kcs_rcb_app/bin/Verify-SupportDim`. [Quy tắc](THONG_NHAT_DIM_CAO_DO_DAM.md#khe-đầu-đường-gióng-dim-dưới-theo-rcb_net--01112026).
- Kiểm tra tập trung mặt đứng gốc và nguồn chia đạt 1.414 điều kiện. Hồi quy có dựng đoạn chia dừng ở va chạm giữa ghi chú thép dưới và DIM trục 5000. Ảnh D1 xác minh bằng WPF.

## 06/11/2026 — Chân DIM dưới dầm gốc theo đáy thấp nhất

- Dầm gốc dùng cùng mốc chân gióng thấp nhất cho DIM bề rộng gối, vùng đai và tim trục. Giữ khe đầu gióng, X đo, số đo và style. Nguồn chia giữ mốc cục bộ từng gối và dùng cùng pipeline kiểm tra/bố trí. [Quy tắc](THUAT_TOAN_SAP_XEP_DAM.md#chân-dim-dưới-của-dầm-gốc-theo-đáy-thấp-nhất).
- Mẫu WPF dựng lại từ ảnh với hai nhịp 5.000 + 5.000 mm, H500/H1700 và cùng cao độ đỉnh. Ở 1:25, 14 DIM dưới dầm gốc có một cao độ chân chung −1.550 mm, tính từ đáy gối thấp nhất −1.450 mm. Đạt thêm ở 1:20 và 1:30. Drawing native của nguồn chia trùng trước/sau ở cả ba tỷ lệ. Hồi quy DimensionOrigin dừng ở ca chia dầm móng 1:30 do ghi chú thép giao DIM trục, tái hiện trên cả DLL trước sửa. [Ảnh WPF](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/uncut-lowest-dim/after/D1-5000-5000-H500-H1700-25.png>).
- Build Debug Core, kcs_rcb_app và ODA đạt. Bản ứng dụng ở `bin/UncutLowestDim`. Chưa kiểm tra DWG native.

## 06/11/2026 — Bỏ cụm cao độ đầu trái Type3 giật lên

- Bỏ cả block COS_CD, đường dẫn và chữ ở đầu ngoài thân thấp của nhịp đầu Type3 giật lên có gối kê trái. Giữ DIM của nhịp cuối khác loại và quy tắc cao độ riêng của nhịp cuối Type3.
- Mẫu tái hiện hai nhịp 5.000 mm, bậc 700 mm, đáy xiên chênh 600 mm ở 1:25 giảm từ bốn primitive cao độ xuống không còn; DIM bậc 700 và DIM cuối vẫn có. Hồi quy đầu dầm đạt 78 kiểm tra. [Ảnh WPF sau sửa](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/type3-remove-left-level/after/D1-Type3-25.png>).

## 06/11/2026 — Giữ phần bù làm tròn khi móc dưới đổi làn

- Trên ca neo tái hiện thông báo thanh số 2, hai đầu lùi 30 mm khiến thân ngắn đi 60 mm. Bộ dựng làn cũ thay móc bằng chiều dài danh nghĩa, mất thêm phần bù đang thử nên cả hai ứng viên dừng ở 20.480 mm. Bản sửa chuyển phần bù sang làn mới rồi kiểm tra lớp bảo vệ và đo lại. Ca hồi quy nhận đúng 20.550 mm theo chiều dài hình học, giữ breakpoint và từ chối khi lớp bảo vệ thiếu. [Quy tắc neo](THUAT_TOAN_NEO_THEP_TAI_GOI.md).
- Dầm mặc định bốn nhịp 5.000 mm, B300×H500 chạy được khi đổi từng nhịp hoặc toàn tuyến sang Type 2. Kiểm tra với cấu hình RCB đã lưu trên máy. Mẫu mặc định có L_ORG thanh số 2 là 20.480 mm, làm tròn thành 20.500 mm. Cho phép tiếp xúc giữa DIM bậc Type 2 và biên bê tông tương tự Type 1. [Ảnh renderer](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/type2-rounding/after/D1-4-span-Type2.png>).
- Hồi quy neo đạt 480 kiểm tra. Build Debug Core, kcs_rcb_app và ODA đạt. Bản ứng dụng ở `bin/Type2AnchorRound`. Số 20.550 mm được xác minh bằng ca neo tái hiện, không phải số đo từ tệp dầm trong ảnh.

## 06/11/2026 — Nối DIM L1 Type3 vào chuỗi DIM trên

- Với Type3 giật lên có gối kê trái, DIM L1 dùng chung hàng DIM gia cường trên. Chuỗi tiếp tục tại điểm bậc trên, bỏ đoạn đo trùng nằm trong phạm vi L1. Giữ các mốc sau bậc và chuỗi DIM dưới.
- Mẫu WPF dựng lại từ ảnh ở 1:25. Trước sửa, DIM 800 ở hàng riêng và DIM 3450 đo từ tim trục. Sau sửa, DIM 800 và 2800 có chung chân gióng X650 và cùng đường DIM, đoạn 1550 kế tiếp giữ số đo. Bộ hồi quy DIM trên đạt 552 kiểm tra. [Ảnh WPF sau sửa](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/type3-800-2800/after/D1-Type3-25.png>).

## 06/11/2026 — Căn đầu gióng chuỗi DIM dưới trên D1

- Mặt đứng dầm gốc lấy cùng đáy thấp nhất cho DIM gối, vùng đai và tim trục. Nguồn chia giữ mốc cục bộ. [Quy tắc bố trí](THUAT_TOAN_SAP_XEP_DAM.md#chân-dim-dưới-của-dầm-gốc-theo-đáy-thấp-nhất).
- Render WPF từ D1 trong `D:\Zalo\DuAnDam.json` ở 1:25 xác nhận đáy gối trái Y=−900 mm và cả 12 DIM dưới có đầu gióng Y=−1.000 mm. Hai DIM 150 trục 2 giữ hàng Y=−1.300 mm. Ảnh từ bản build trùng ảnh xem trước đã chốt.
- Build Debug Core và kcs_rcb_app đạt, bản chạy ở `kcs_rcb_app/bin/Verify-AlignedDim`. Kiểm tra tập trung mặt đứng dầm gốc và nguồn chia đạt 1.534 điều kiện ở 1:20, 1:25, 1:30. Bộ hồi quy có dựng đoạn chia vẫn dừng tại va chạm đã biết giữa ghi chú thép dưới và DIM trục 5000. Chưa xác minh DWG native.

## 06/11/2026 — Chân chỉ ghi chú thép I trên Type 2

- Chân chỉ I đứng riêng ưu tiên đoạn thép trên nằm ngang ngay trước chỗ bẻ dốc của đúng mảnh. Dùng bộ bố trí và kiểm tra va chạm chung. Vùng nhấn có hai bậc đối xứng giữ một DIM đứng ở mép hạ, với đúng điểm đo và số đo nguồn. [Quy tắc](THUAT_TOAN_SAP_XEP_DAM.md#chân-chỉ-ghi-chú-thép-i-trên-type-2).
- WPF dựng mẫu nhịp 5.000 mm, B300×H700, nhấn 50 mm từ bản sao tạm của D1. Ở 1:25, chân chỉ 2Ø22 số 2 tại X=6.175,63 mm, trước chỗ bẻ X=6.517,52 mm, và DIM 50 còn tại mép hạ X=6.850 mm. Ảnh dùng trực tiếp preview của renderer.
- Build Debug Core và kcs_rcb_app đạt tại `kcs_rcb_app/bin/Verify-Type2Note`. Kiểm tra tập trung Type2 đạt 143.457 điều kiện, gồm mẫu bậc 50 ở 1:20, 1:25, 1:30 và mẫu 1/2/3/5 nhịp. Bộ I/M đầy đủ dừng ở kiểm tra tọa độ ghi chú Type4 số 2; kiểm tra này cũng sai lệch trên bản trước sửa. Chưa xác minh DWG native.

## 06/11/2026 — Cụm ghi chú I/M lớp trên Type 4

- Nhận diện mảnh theo ID thanh và chỉ số mảnh để bỏ ghi chú I/M lặp trong nhịp. Ưu tiên thân ngang tương ứng từng bậc và đặt I trên M trong cụm chung. [Quy tắc](THUAT_TOAN_SAP_XEP_DAM.md#cụm-ghi-chú-i-và-m-lớp-trên-type-4).
- Render WPF từ nhịp 4.800 mm trục 5–6 của `Dam 5 nhip - 5 type - 3 lop thep.json`. Ở 1:25, 2Ø18 số 49 đứng riêng trước dốc và ngang số 53. Số 30 xuất hiện một lần, cùng số 50 trên đoạn ngang sau dốc. DIM 150 giữ X=20.950 mm và hai cao độ −150/0 mm.
- Build Debug Core và kcs_rcb_app đạt tại `kcs_rcb_app/bin/Verify-Type4IMLayout`. Ca hồi quy nhịp 5–6 đạt ở 1:20, 1:25 và 1:30, kiểm tra riêng chân chỉ trên mảnh và điểm đo DIM. Ảnh được tạo từ preview WPF của bản build. Chưa xác minh DWG native.
- Bộ I/M đầy đủ dừng tại ca hình học Type4 một nhịp do thanh 3 giao DIM thép dưới 850, trùng lỗi đã ghi ở lần chạy trước. Bố trí thử các cụm dưới của ảnh xem trước nằm ngoài phần thay đổi ghi chú I/M lớp trên.

## 06/11/2026 — Tách hai cụm ghi chú dưới bậc cao Type 4

- Cụm K/K3 dưới bậc cao ưu tiên dịch xa dốc trong đoạn ngang chung. Bộ bố trí chung tiếp tục kiểm tra chân chỉ và va chạm. [Quy tắc](THUAT_TOAN_SAP_XEP_DAM.md#tách-cụm-ghi-chú-dưới-ở-bậc-cao-type-4).
- Ảnh WPF nhịp 4.800 mm trục 5–6 ở 1:25 xác nhận cụm 22/24 dời 250 mm mô hình, tách khỏi cụm 20/3. DIM bậc 150 giữ điểm đo và trị số. Build Debug Core và kcs_rcb_app đạt tại `kcs_rcb_app/bin/Verify-Type4SeparateNotes`.
- 51 kiểm tra tập trung ở 1:20, 1:25 và 1:30 đạt, gồm chân chỉ trên đúng mảnh và khe chữ/vòng giữa hai cụm đạt ít nhất 4 mm trên bản vẽ.

## 07/11/2026 — Ghi chú I/M ở hai bậc Type 3

- Với I/M cùng phủ nhịp Type3 ngoài mẫu giật lên có gối kê trái, ưu tiên đoạn ngang đúng cao độ bậc và ghi mỗi mảnh một lần. Giữ các ca I/M phủ một phần nhịp theo luồng bố trí hiện có. [Quy tắc](THUAT_TOAN_SAP_XEP_DAM.md#cụm-ghi-chú-i-và-m-ở-hai-bậc-type-3).
- Render WPF nhịp 5.400 mm trục 4–5 ở 1:25 từ dữ liệu mẫu. Số 28, 43 và 2 mỗi số xuất hiện một lần trong nhịp. Cụm 29/44 cùng X=16.575,005 mm sau bậc, số 14 đứng riêng trước cụm 16/18. Các DIM 100, 100 và 750 giữ điểm đo và trị số. Build Debug Core và kcs_rcb_app đạt tại `kcs_rcb_app/bin/Verify-Type3NoteGroups`.
- Hồi quy tập trung đạt 184.424 kiểm tra, gồm mẫu nhịp trục 4–5 và 5–6 ở 1:20, 1:25, 1:30 cùng các ca Type3 1/2/3/5 nhịp. Đã xác minh đầu ra WPF của bản build, chưa xác minh DWG native.

## 07/11/2026 — Cụm I/M nối nhịp và ghi chú giữa thanh chống phình

- I nối từ nhịp bên tham gia cụm với M cần ghi nếu có đoạn ngang chung trong nhịp Type3. Vẫn theo dõi mảnh đã ghi trong nhịp để tránh lặp. Ghi chú chống phình ưu tiên trung điểm thanh theo định danh hàng và thử lại cột dự phòng nếu vướng.
- WPF ở 1:25 trên nhịp trục 4–5 xác nhận cụm 1/14 cùng chân chỉ trên đoạn ngang, thanh chống phình 57/58 lấy trung điểm X=14.800 và X=17.200 mm. Hai DIM 100 và DIM 750 giữ điểm đo, trị số. Build Debug Core và kcs_rcb_app đạt tại `kcs_rcb_app/bin/Verify-Type3CommonNotes`.
- Hồi quy tập trung đạt 184.434 kiểm tra, gồm nhịp mẫu ở 1:20, 1:25, 1:30 và các ca Type3 1/2/3/5 nhịp. Kiểm tra chân chỉ và nét đánh dấu cùng nằm trên thanh, và đúng trung điểm trong ảnh 1:25.
- Bộ I/M đầy đủ đi qua các ca Default và Type1–Type3, rồi dừng tại lỗi đã biết giữa thanh 3 và DIM 850 của Type4 một nhịp.

## 06/11/2026 — Ghi chú thép giữa khi chia tự do Type 3

- Ở mảnh đầu, chân chỉ nguồn nằm ngoài đoạn và phần thân thép còn thấy nằm sát DIM dưới, nhãn mặt cắt và gối. Khi dịch ngang vẫn va chạm, bộ chia thử dời hàng chữ ra xa bê tông, giữ chân chỉ trên đúng mảnh, rồi kiểm tra lại footprint và khung. [Quy tắc bố trí](THUAT_TOAN_SAP_XEP_DAM.md#ghi-chú-thép-tại-biên-chia-tự-do--02112026).
- Mẫu D1 tái hiện từ ảnh, hai nhịp 5.000 mm, B300×H700, tỷ lệ 1:25 và bật ghi chú thép giữa, chia tự do đủ hai mảnh ở khung B275 và B280. Hồi quy đối chiếu chữ, vòng, nét dẫn, thân thép và DIM native. DIM 800 và 2800 cùng hàng Y1800, chân gióng tại X650 trùng cả hai đầu nét, đoạn đo 650 không xuất hiện. [Ảnh WPF mảnh đầu](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/beam-note-length-matrix/regressions/after-type3-free-split-notes/D1-Type3-Free-275.png>).
- Build Debug Core và kcs_rcb_app đạt tại `kcs_rcb_app/bin/Type3FreeNotes`. Xác minh qua lõi chia và preview WPF trên dữ liệu tái hiện, chưa thử DWG native.
- Hồi quy trình bày đạt 245 kiểm tra. Mẫu bốn nhịp có cùng hai điểm cắt X6937,67 và X13062,33 trên cả bản trước và sau, lệch mốc lịch sử X13900 của bộ test. Chạy đối chiếu riêng với tọa độ thực tế đạt 1507 kiểm tra trên mỗi bản, gồm ghi chú, hình thép, DIM và biên lân cận.

## 07/11/2026 — Giữ đủ chiều chân DIM dưới trên mặt đứng gốc

- Bản gốc đặt hàng gối, vùng đai và tim trục đủ thấp so với đầu gióng đã chừa khe. Khi bố trí lại dãy DIM, giữ giới hạn cao độ hàng đã đặt. Bộ kiểm tra va chạm tiếp tục dùng đầy đủ nét và chữ DIM.
- Mẫu tái hiện từ ảnh gồm hai nhịp 5.000 mm, tiết diện B300×H500, gối 150–150 và đai 1.250–2.200–1.250 mm. Ở 1:25 khi bật ghi chú trên DIM, đầu gióng giữ Y = −350 mm, hàng gối/đai chuyển từ Y = −400 xuống −500 mm. Chiều chân từ đầu gióng đến hàng tăng từ 50 lên 150 mm. [Ảnh WPF](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/lower-witness-review/after/flat-5000-5000-B300-H500-25-True.png>).
- Hồi quy ngầm 437 kiểm tra đạt. Ca mới bắt lỗi chiều chân trên DLL trước sửa, kiểm tra nét renderer thật tại 1:20, 1:25, 1:30 và hai thiết lập ghi chú đai. Đầu ra native nguồn chia trên mẫu H500/H1700 trùng SHA-256 trước/sau ở cả ba tỷ lệ. Core và ODA build Debug đạt. Bản kcs_rcb_app build tại `bin/LowerWitnessReview` vì DLL trong thư mục Debug thường bị khóa. Chưa kiểm tra tệp nguồn của ảnh và DWG native.

## 07/11/2026 — Giữ bản vẽ khi còn va chạm trình bày

- Các bước dựng mặt đứng, mặt cắt và bản chia ưu tiên né va chạm. Khi không tìm được bố cục sạch, giữ các ghi chú, DIM, trục và hình đã dựng. Bộ dò hàng DIM dừng nếu quay lại đúng trạng thái đã thử. Ghi chú vẫn phải trỏ đúng thép hoặc đai và nằm trong biên đoạn. Kiểm tra hình học, dữ liệu và sức chứa khung tiếp tục chặn kết quả sai. [Quy tắc pipeline](THUAT_TOAN_SAP_XEP_DAM.md#quy-tắc-bắt-buộc-cho-pipeline-render-chung).
- Tệp `Test - Dam 5 nhip 5 type - Thep tren goi, thep duoi nhip.json` dựng đủ mặt đứng và mặt cắt, nhận được bản vẽ tầng và giữ nguyên đầu vào. Hai mẫu 5 nhịp Type 2 và Type 4 có gia cường từng bị loại vì va chạm nay dựng được. Ca chiều dài nhịp bằng 0 vẫn trả lỗi. [Ảnh WPF D1](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/beam-note-length-matrix/regressions/overlap-after-render-overlap/D1-5TYPE-full.png>).
- Hồi quy trình bày đạt 245 kiểm tra, mặt cắt RBS đạt 3.208. Chia tự do Type 3 giữ DIM 800 và 2800 cùng hàng và chung chân gióng, không lặp DIM 650. Ca tích hợp chia tại trục của AxisLayout vẫn báo hình rộng 5.840 mm vượt khung 5.740 mm, trùng giới hạn đã ghi. Build Debug Core và kcs_rcb_app đạt ở `bin/RenderOverlapReview`. Kiểm tra chạy ngầm trên WPF và dữ liệu native, chưa chạy tương tác hoặc DWG.


## 07/11/2026 — Cập nhật riêng cụm ghi chú thép khi kéo

- Designer tra cụm I/M hoặc K/K3 một lần theo đúng định danh hàng. Khi di chuột, renderer chỉ ẩn nhánh gốc của cụm và cập nhật visual tạm, giữ các nhánh hình dầm, DIM và danh sách primitive của viewport. Hủy kéo khôi phục các nhánh gốc. Khi thả, vẫn dùng kiểm tra và dựng lại bản vẽ theo pipeline hiện có rồi ghi một bước Undo.
- Đo ngầm WPF trên D1-5TYPE, một dầm năm nhịp, cùng ghi chú M và cùng quỹ đạo. Sau lượt làm nóng, đo 192 callback mỗi bản. Trung vị 94,641 → 0,772 ms, p95 116,780 → 0,878 ms, số lượt thay cây vector 192 → 0. Thời gian thả và dựng lại ở ca đo khoảng 4 giây trên cả hai bản. Số đo bao gồm thời gian xử lý callback trong harness. [Trước](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/note-drag/before/run.log>) · [Sau](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/note-drag/after/run.log>).
- Build Debug Core và kcs_rcb_app đạt với ứng dụng đặt ở `bin/NoteDragReview` do DLL của Debug chính bị khóa. [Kiểm tra WPF kéo và Undo/Redo](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/NoteDrag.Tests.cs>).

## 07/11/2026 — Kiểm tra cục bộ khi thả ghi chú thép

- Designer kiểm tra lại chân chỉ, chữ, vòng và nét trong khung bao cụm nới hai lần chiều cao chữ. Vật cản có footprint đi vào vùng được xét kể cả từ nhịp kế bên. Cụm bị vướng trở về vị trí trước khi kéo và giữ lịch sử. Cụm hợp lệ thay đúng primitive tương ứng và ghi một bước Undo. Vị trí mới được áp lại ở bước cuối của pipeline dựng chung khi mở hoặc phục hồi model.
- Đo ngầm trên cùng dầm WPF D1-5TYPE và cùng thao tác. Ca bị vướng giảm từ 4,394 giây xuống 94 ms, ca hợp lệ từ 11,628 giây xuống 196 ms. Kiểm tra giữ nguyên hình học/DIM, giữ nguyên model và lịch sử ở ca bị vướng, phục hồi vị trí và dữ liệu qua Undo/Redo ở ca hợp lệ. [Log trước](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/note-drag/drop-before.log>) · [Log sau](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/note-drag/release/run.log>).
- Build Debug Core và kcs_rcb_app đạt ở `bin/NoteDropReview`. Số đo là thời gian callback khi thả trong harness WPF trên mẫu năm nhịp.

## 07/11/2026 — Kiểm tra cục bộ khi bấm Space đảo chiều ghi chú

- Khi đã chọn ghi chú, Space dựng ứng viên đảo chiều tại nguyên X, dùng cùng vùng kiểm tra nới hai chiều cao chữ và cùng bước nhận kết quả với thả chuột. Cụm bị vướng giữ chiều cũ và lịch sử. Cụm hợp lệ ghi một bước Undo. Vị trí và chiều được kiểm tra lại tại chỗ khi dựng qua pipeline chung.
- Đo ngầm WPF trên D1-5TYPE, ba lượt trước và sau mỗi ca. Trung vị ca vướng giảm từ 4.112 ms xuống 59 ms, ca hợp lệ từ 12.001 ms xuống 146 ms. Kiểm tra giữ nguyên các ghi chú khác, hình thép và DIM, đồng thời so khớp bản vẽ sau Undo/Redo. [Log trước](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/note-drag/space-before/run.log>) · [Log sau](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/note-drag/space-after/run.log>).
- Hồi quy kéo/thả đạt, gồm ca vướng giữ nguyên bản vẽ/lịch sử và ca hợp lệ khôi phục đúng qua Undo/Redo. Build Debug chính thành công, SHA-256 của DLL Core trùng DLL đã kiểm thử. [Log hồi quy kéo/thả](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/note-drag/space-release-regression.log>).

## 07/11/2026 — Phạm vi dựng khi đổi Type riêng một nhịp

- Chọn nhịp hoặc mở danh sách Type dùng bản vẽ đã nhận. Khi đổi Type riêng một nhịp ở mặt đứng thường, dùng lại biên nhịp ngoài phạm vi, giữ X, Y và chiều ghi chú. Dựng và bố trí ghi chú trong nhịp đổi, xét footprint vật cản tại phần giao gối, đồng thời cập nhật số hiệu/chân chỉ khi mảnh nguồn đổi. Mốc đo DIM và đường thép liên tục vẫn lấy từ lõi chung.
- Đo ngầm WPF trên D1-5TYPE khi đổi nhịp 2 từ Type 1 sang không nhấn. Chọn nhịp 4,324 → 0,348 giây. Mở danh sách có 0 lượt render ở hai bản. Đổi Type trung vị ba lượt 4,366 → 2,416 giây. Bản mới giữ X, Y và chiều 37/37 ghi chú ngoài nhịp đổi, gồm ca thử riêng đã kéo tay ghi chú ở nhịp 1. Undo trả đúng Type cũ. [Log trước](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/note-drag/type-before/run.log>) · [Log sau](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/note-drag/type-after/run.log>).

## 07/11/2026 — Giữ nguyên cụm ghi chú tại biên chia trục

- File `Dam 5 nhip - 5 type - 3 lop thep.json` ở khung 841 × 597 mm, 1:25 từng bỏ qua D1 vì phần nét ghi chú I thép dưới ở nhịp đầu bị cắt rời tại biên vật lý. Tách nguyên cụm khỏi bước cắt hình và giao từng hàng cho đoạn sở hữu chân chỉ gốc. Kiểm tra footprint trên vùng giữ đủ gối. Cụm chưa lọt dùng bộ đặt lại trên mảnh thép còn thấy. [Quy tắc giữ đủ gối](THUAT_TOAN_SAP_XEP_DAM.md#giữ-đủ-gối-tại-điểm-chia--đã-triển-khai-31102026).
- Test ngầm đúng file đạt 612 kiểm tra. D1 chia hai đoạn tại X = 15.000 mm, D2 có một đoạn, đủ 60 ghi chú thép dọc D1. Đối chiếu định danh mảnh, chân chỉ trên đường thép nguồn, nội dung và footprint nằm trong đoạn. Hồi quy chia tại trục/tự do đạt 309 và 1.596 kiểm tra. Debug chính build thành công, DLL trùng DLL đã kiểm thử. [Log D1](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/split-axis-note-edge/run.log>) · [Ảnh renderer WPF](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/split-axis-note-edge/D1-axis-part.png>).
## Quy đổi dầm full theo tỷ lệ khung — 10/11/2026

- Chuẩn bị mặt đứng và từng mặt cắt theo tỷ lệ hình, quy đổi primitive theo tỷ lệ khung trước khi đo và xếp cụm. Dữ liệu preview và CAD giữ cùng vị trí, DIM còn native với hệ số đo bù phép quy đổi. Cụm không vừa sau khi đổi tỷ lệ giữ bản đã nhận. [Quy tắc và phạm vi kiểm chứng](THUAT_TOAN_SAP_XEP_DAM.md#dầm-full-nhiều-tỷ-lệ-trong-khung--10112026).
- Ca hồi quy khung chung đạt 521 xác nhận. Ca chuyên biệt xác nhận nhịp 5.000 mm bố trí dài 2.500 mm ở Model của khung 1/25, mặt cắt 300 × 500 sau khi đổi sang 1/50 đo 150 × 250 với hệ số DIM 2. [Bài kiểm tra](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/BeamScaleMain.Tests.cs>).

## Một tỷ lệ mặt đứng cho các đoạn cùng dầm — 11/11/2026

- Dựng và chọn các đoạn theo dầm sở hữu, dùng một mẫu số mặt đứng chung. Điểm ngắt và vị trí mặt cắt lấy theo tọa độ nguồn 1:1. Quy đổi nội dung mỗi đoạn sang mẫu số khung trước khi bố trí và giữ DIM native. Tỷ lệ mặt cắt lưu theo khóa nhóm và hệ số kích thước khung lưu theo khung. [Quy tắc bố trí](THUAT_TOAN_SAP_XEP_DAM.md#đổi-tỷ-lệ-mặt-đứng-của-dầm-đã-chia--11112026) · [Ca kiểm tra Main](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/BeamScaleMain.Tests.cs>).
- Main chọn toàn bộ mặt cắt trong cùng khung để áp dụng một mẫu số chung. Khi nhấn Enter để đổi tỷ lệ hoặc hệ số khung, Main dùng cửa sổ tiến trình chung và cập nhật trạng thái ở các bước dựng, chia lại và xếp khung. [Ca kiểm tra Main](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/BeamScaleMain.Tests.cs>).
- Tỷ lệ mặt cắt lưu riêng theo khung chứa. Một mặt cắt lặp ở nhiều khung có thể dùng các tỷ lệ khác nhau. Lượt sửa chỉ thay mặt cắt trong khung đang chọn, kiểm tra vừa khung và giữ dữ liệu các khung còn lại. Map nguồn cũ tiếp tục làm giá trị mặc định. [Quy tắc bố trí](THUAT_TOAN_SAP_XEP_DAM.md#đổi-tỷ-lệ-mặt-đứng-của-dầm-đã-chia--11112026).

## Chuyển phần L1 dư sang L2 tại đầu mảnh M

- Khi đường neo ngang vướng biên nhịp kề, phần dư chuyển sang móc đứng cùng đầu nếu gối đủ chỗ. Designer lưu kích thước đã dựng và hiện lại hai ô L1/L2. [Quy tắc neo](THUAT_TOAN_NEO_THEP_TAI_GOI.md#breakpoint-tại-mép-gối-giữa--10112026).
- Test ngầm WPF trên D1, gối 4 của `123.json`, đổi L1/L2 từ 1.000/0 thành 270/730 mm. Thanh M trên 1Ø16 vẫn có một mảnh, chiều dài cắt 2.550 mm. Dựng lại từ kích thước đã lưu cho cùng hình học. Nhập L1 quá lớn để bẻ trong gối giữ lại giá trị hợp lệ. [Hồi quy neo và CTK](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/AnchorOverlap.Tests.cs>).

## Áp dụng L2 nhấn kiểu 3 khi va chạm giữa ghi chú và trục

- Bộ kiểm tra chỉ ghi thông tin sửa DIM khi cặp va chạm có DIM, đồng thời giữ thông tin nhãn mặt cắt để bộ bố trí hiện có xử lý. Hồi quy native layout đạt 439 kiểm tra, gồm ca ghi chú đai giao nét đứng không thuộc DIM. [Ca kiểm tra](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/SplitPresentation.Tests.cs>).
- Test WPF ngầm trên mẫu D2 một nhịp 8.000 mm dựng lại theo ảnh. Enter nhận L2 = 1.500 mm vào mô hình. Kiểm tra ghi chú thép dọc và chống phình đạt. Bộ kiểm tra bố trí nghiêm ngặt vẫn phát hiện ghi chú đai đầu nhịp giao trục đầu dầm.

## Neo tự động cho thanh M riêng ở mép gối đổi cốt

- Bổ sung đầu neo vào mảnh đã chia khi nút M tự động kiểu 2 trùng mép gối và thân đi từ nhịp kề. Dùng bộ dựng neo tại gối và giữ tuyến thực khi tính chiều dài gia công. [Quy tắc neo](THUAT_TOAN_NEO_THEP_TAI_GOI.md#breakpoint-tại-mép-gối-giữa--10112026).
- Chạy ngầm mẫu D1 tái lập từ `123.json`, thanh M số 5 tại trục 4 có một mảnh, neo thẳng 480 mm và dài gia công 2.030 mm. Bộ hồi quy neo/CTK đạt 737 kiểm tra, gồm cả hai phía gối và hai lớp thép. [Hồi quy](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/AnchorOverlap.Tests.cs>).

## Tính neo đầu cắt theo đường kính từng mảnh

- Dựng neo tại gối đổi cốt sau khi chia xong và lấy đường kính hiệu lực của mảnh. Chạy ngầm mẫu D1 tái lập từ `123.json` tại trục 4. Đổi riêng mảnh K từ Ø16 sang Ø12 cho đoạn neo sau làm tròn giảm từ 500 xuống 400 mm, chiều dài gia công giảm từ 2.050 xuống 1.950 mm. Bộ hồi quy neo và CTK đạt 757 kiểm tra, gồm đổi đường kính độc lập ở đầu neo thẳng và đầu có móc. [Hồi quy](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/AnchorOverlap.Tests.cs>).

## Chữ DIM ngang của thép tách rời

- Bỏ bước dời chữ và thêm nét dẫn riêng trong preview WPF. Renderer DIM chung đặt chữ theo kích thước đo. Build Debug core đạt. Bộ hồi quy D1 tại 1:20, 1:25 và 1:50 đạt 800 kiểm tra, gồm đối chiếu vị trí chữ và số nét với renderer chung. [Hồi quy](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/DetachedCompactLayout.Tests.cs>).

## Căn ghi chú thép M theo thân thanh

- Lấy trung điểm và mép nét từ thân thanh vật lý để đặt cả vòng số và chữ, cách thân 1 mm trên giấy. Hai mũi xiên vẫn hiện trên hình thép. Build Debug core đạt. Bộ kiểm tra D1 tại 1:20, 1:25 và 1:50 đạt 851 kiểm tra. Render WPF mẫu D1 với mảnh 2Ø22 dài 3.700 mm xác nhận khe đúng 1 mm trên giấy. [Hồi quy](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/DetachedCompactLayout.Tests.cs>).

## Tách hai mảnh chồng hình chiếu của cùng thanh I

- Dịch nguyên cụm mảnh trên, ghi chú và DIM sau khi đặt hàng I. Render D1 từ `123.json` tại trục 4 ở 1:25 xác nhận mảnh dưới giữ mốc và mảnh trên tăng 50 mm mô hình, bằng một chiều cao chữ trong cấu hình dự án. Build Debug core và 851 kiểm tra bố cục tách rời đạt. [Ảnh kiểm chứng](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/artifacts/D1-truc-4-tach-hai-manh-thep-I.png>).
- Ưu tiên mảnh có móc làm mốc dưới khi chỉ một trong hai mảnh có móc. Render ngầm từ mẫu D1 chỉnh neo đầu tuyến để có một mảnh thẳng và một mảnh có móc. So sánh tọa độ trước và sau xác nhận ghi chú và DIM dịch cùng mảnh và độ lệch hai mốc thân là 50 mm ở 1:25. Build Debug core và 851 kiểm tra bố cục tách rời đạt. [Ảnh kiểm chứng](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/artifacts/D1-truc-4-manh-I-co-moc-o-duoi.png>).

## Hạ đường DIM ngang của thép tách rời

- Hạ các đường DIM ngang thêm một chiều cao chữ trước khi đặt trục. Các mảnh I chồng theo X dùng đường DIM thấp nhất của cụm làm mốc. Renderer DIM chung đặt chữ theo đường mới. Build Debug core đạt và bộ kiểm tra bố cục đạt 1.025 điều kiện. Render D1 trục 4 ở 1:25 xác nhận DIM 120 và 550 cùng cao độ sau khi hạ 50 mm mô hình từ mốc thấp và chữ hết chạm nét thép. [Ảnh kiểm chứng](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/artifacts/D1-truc-4-DIM-ngang-ha-mot-chieu-cao-chu.png>).

## Ghi chú trên đoạn thân ngang dài nhất của thép có móc

- Gộp các đoạn ngang liền cùng cao độ của thân, bỏ móc và mũi xiên khỏi phép đặt ghi chú. Căn cả vòng số và chữ theo đoạn ngang liền dài nhất, cách mép nét 1 mm trên giấy. Bộ hồi quy bố cục đạt 1.046 kiểm tra. Render D1 với thanh 2Ø16 dài 20.480 mm xác nhận ghi chú căn giữa thân ngang và khe đúng 1 mm ở 1:25. [Ảnh kiểm chứng](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/artifacts/D1-ghi-chu-thep-co-moc-can-doan-ngang.png>).

## Neo thép trên tại bậc Type3 — 13/11/2026

- Chạy ngầm mặt đứng Type3 một nhịp 5.000 mm, thép trên Ø22. Với 1, 2 và 3 lớp dưới, neo 264 mm đi thẳng xuống. Neo 660 mm lần lượt gồm 410 + 250, 380 + 280 và 350 + 310 mm theo phương đứng và ngang. Bộ hồi quy đo tuyến gia công và ảnh WPF phóng to bậc. [Quy tắc neo](THUAT_TOAN_NEO_THEP_TAI_GOI.md#neo-thép-trên-tại-bậc-type3--13112026).

## Khe 2,5 chiều cao chữ giữa các lớp thép tách rời

- Đo khe theo biên nét thép gồm móc sau khi đã dịch các mảnh I chồng nhau. Build Debug core và ứng dụng đạt. Bộ bố cục D1 ở 1:20, 1:25 và 1:50 đạt 1.046 kiểm tra. D1 trong `123.json` ở 1:25 với cỡ chữ 2 mm trên giấy cho khe đo 125 mm trong mô hình. [Ảnh kiểm chứng ở 1:25 với cỡ chữ 2,5 mm](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/artifacts/detached-layer-gap-25/D1-detached-compact-25.png>).

