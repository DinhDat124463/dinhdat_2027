# Thống kê RBS theo RCB Net cũ

> Chuẩn hóa theo CodeX: 03/11/2026. Sản phẩm: kcs_rcb_app; module: kcs_rcb_core.  
> Loại tài liệu: Contract/thuật toán triển khai; không thay nguồn chuyên môn hoặc chứng nhận mọi backend.  
> KB cho người dùng/chatbot: [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md). Phân loại và mức chứng cứ: [Bản đồ tài liệu](TAI_LIEU_RCB.md).  
> Lượt này chỉ chuẩn hóa Markdown, không kiểm thử lại toàn bộ nội dung. Giữ ngày/nguồn/kết quả gốc; đề xuất chưa triển khai và kết quả cũ không tự trở thành tính năng hiện hành.

## Phạm vi đã triển khai

Theo yêu cầu ngày 30/10/2026, RBS độc lập thu CTK từ đúng các mặt cắt đã cấp số chung. Bảng primitive bằng `clsRCB_RebarSchedule` chỉ phục vụ hiển thị/minh họa trong kcs_rcb_app; khi chèn KSD phải gọi `cadHost.Draw_CTK` để có block và attribute chuẩn CTK. K3 dùng cùng nhánh công thức K, giữ số hiệu, đường kính và số lượng riêng. Không sửa thư viện chung/KSD. Renderer không tự ghi tệp; lệnh ODA xuất tệp trao đổi CTK mới theo mục dưới.

- `clsFunc_RBS.Try_Render`: hình mặt cắt và dữ liệu CTK. View RBS và `Try_Render_Record` cho preview dự án dùng luồng này: chỉ dựng mặt cắt/ghi chú/DIM, không ghép bảng vào Drawing hoặc PreviewDrawing. Dữ liệu CTK vẫn trả riêng để Main dựng bảng trong khung thống kê khi bật icon.
- `clsFunc_RBS.Try_Render_Sheet`: dựng sheet minh họa cục bộ, ghép bảng primitive bên trái bounds hình thật, cách 10 mm nhân tỷ lệ. Không dùng bảng này để chèn KSD.
- Bảng thống kê tầng nhận cả dầm RCB và RBS, dùng chung header/bảng và nhân số lượng từ bản ghi cấu kiện.
- Dòng tổng hợp khối lượng căn trái theo mép ô tổng hợp (sau cột cấu kiện), chừa đệm 2 mm nhân tỷ lệ; áp dụng chung RCB/RBS, giữ nội dung và số liệu.
- Khung tiêu đề bảng khép kín bằng hai nét đứng ở mép trái/phải, nối từ đường đỉnh tới đường phân cách tên cột; dùng chung cho RCB/RBS và header bảng tầng.
- Render trên bản sao; các mặt cắt và collector dùng cùng danh sách đã đánh số trong một lượt. Mỗi nhóm nguồn thống kê một lần, không nhân đôi vì xuất hiện ở hai mặt cắt. Lỗi qua `msg_error`, không trả sheet dựng dở.

## ODA và tệp dữ liệu CTK mới

- Điểm `RBS_Draw` trong `kcs_rcb_oda/clsRCB.Editors.vb` gọi `Try_Render` để nhận riêng mặt cắt và dữ liệu CTK. Sau khi có điểm, `clsRBS_CadExport.Try_Insert` xuất dữ liệu mới, chèn mặt cắt qua `clsRCB_Import.Try_Draw_Linked`, rồi nạp tạm tệp mới vào `KCS_CTK_FileService.tk_list` và gọi đúng một lần `cadHost.Draw_CTK(tablePoint, tableScale)`. Không gọi Import_CTK hoặc yêu cầu chọn điểm bảng lần nữa.
- Không gửi bảng primitive sang `Draw`: nếu caller truyền nhầm sheet minh họa, adapter bỏ các đối tượng có xdata bắt đầu `RCB_SCHEDULE` trên bản sao và tính lại bounds mặt cắt. Bản nguồn/preview vẫn nguyên vẹn.
- Tỷ lệ bảng lấy `SYS_KCS_CONFIG_THONGKE_Scale`, dự phòng 1 khi không hợp lệ; độc lập tỷ lệ mặt cắt. Với bounds mặt cắt và điểm chèn P, điểm truyền Draw_CTK là `(P.X + bounds.Left - 204s, P.Y + bounds.Bottom + 5s, P.Z)`. Theo contract hiện tại (lề 5s, rộng cột 189s), mép phải cột đầu cách hình 10s và mép trên thẳng với đỉnh bounds. Phân cột, tiêu đề, block `TK_*`, attribute và tổng hợp do renderer KSD quản lý; adapter không dựng lại bảng.
- `clsRBS_CTKExport.Try_Save` nhận `ScheduleRows` của chính kết quả mới, dùng `cSTR_CTK_Info` và `Helper_File.KCS_File_Object.Add_Row_withJsonConvert`, cùng định dạng JSON từng dòng mà `KCS_CTK_FileService.Save/Load` dùng cho CTK mới (.tk7). Không dùng STR_Thong_Ke_Info, TK_Num/TK_List hoặc chuỗi A_Symbol/B_Name của bản cũ, không đổi danh sách CTK toàn cục đang mở.
- Tệp trao đổi vẫn mang tên `C:\KetcauSoft\Com\CTK Export.txt`, lấy thư mục qua hằng dùng chung `SYS_Path_COM`, để tương thích điểm đọc CTK hiện có. Đuôi .txt không có nghĩa là dữ liệu v6: nội dung là model CTK mới. Đây là tệp đầu ra trao đổi dữ liệu, không phải cấu hình/phiên ứng dụng.
- Dòng đầu: `DataType=Ten_Cau_Kien`, tên và số lượng cấu kiện hiện tại. Các dòng sau: `DataType=Thong_Ke`, số hiệu, Type_ID, Fi, SL/CK, L1..L7, M/R/D/H và xData lấy từ lượt render mới. Không nhân số lượng cấu kiện vào SL/CK lần nữa; không lấy lại dữ liệu của lần xuất trước.
- Ghi tệp tạm cùng thư mục rồi thay đích khi hoàn tất. Hủy editor/điểm chèn không xuất hoặc vẽ. Xuất lỗi không gọi Draw/Draw_CTK; thiếu handle mặt cắt không gọi Draw_CTK. Lỗi vẽ khôi phục nguyên tệp trước bằng bản sao và File.Replace, hoặc bỏ tệp mới nếu trước đó chưa có. Nếu khôi phục lỗi, giữ .rollback và báo đường dẫn.
- Danh sách CTK đang mở và danh sách dòng ẩn được giữ theo reference và khôi phục trong Finally, kể cả Draw_CTK lỗi; cấu hình đồ họa, tỷ lệ hình/bảng cũng được khôi phục. Khi Draw_CTK ném lỗi, dọn các handle mặt cắt đã được trả. Draw_CTK trả Sub, không cung cấp handle bảng hoặc transaction; chưa bảo đảm rollback các block bảng tạo dở bên trong host và không coi Execute_Drawing là transaction.
- `Tests/Run-RBSCTKExportTests.ps1` bên ODA đạt 100 kiểm tra sau sửa: so đầy đủ dữ liệu mới, xác nhận thứ tự Draw → Draw_CTK, không có bảng primitive trong Draw, CTK nhận đúng số hiệu/SL/CK/Fi/kích thước, tỷ lệ bảng 1/25, bảo toàn sheet và danh sách CTK đang mở/ẩn, thực thi qua editor thật, hủy điểm, lỗi tệp, thiếu handle và lỗi Draw_CTK. Tệp test chỉ ghi trong artifacts, không đè tệp CTK thật.
- Core/ODA build thành công; 116 hồi quy thống kê và 33 kiểm tra dự án RBS đạt. Fixture dự án chấp nhận nút full-beam đã được gỡ khỏi View theo giao diện hiện tại, không sửa sản phẩm để đáp ứng kỳ vọng cũ. Kiểm chứng qua host giả và cửa sổ WPF thật; chưa chạy renderer block trong KSD native hoặc chép DLL vào thư mục KSD. Không sửa code KSD/thư viện chung.

## Nguồn công thức cấu tạo

- `D:/11.Code/detaliing-softs/RCB/RCB Net/molDraw.vb`: `SB_Bar_Main_Bottom_Shaped_Named` từ dòng 8579 đến nhóm `SB_CONKE_Shaped_Named`; `Draw_Section_Beam_Ex` từ dòng 10243.
- `D:/11.Code/detaliing-softs/RCB/RCB_common/clsSYS_VAR.vb`: `Stirup_Main_Quantity`, `Stirup_Add_Quantity`, mặc định cấu tạo.
- `D:/11.Code/detaliing-softs/RCB/RCB Net/molFunc.vb`: `Round_50`, `Round_10`.
- Móc CTK lấy trực tiếp `cSTR_CTK_Info.Cal_M`; tổng chiều dài lấy `Get_SicmaL`. Chỉ đọc nguồn thư viện.

## Công thức áp dụng

L, B, H, a là kích thước vật lý bằng mm; a lấy lớp bảo vệ của mặt cắt. Số liệu CTK không nhân tỷ lệ hoặc ScaleFactor.

- Chính dưới: thanh thẳng `L − 2a`; dầm móng theo neo móc bằng chiều cao dầm mặc định cũ, hai đầu `H − 2a`.
- Chính trên: CTK 8, thân `L − 2a`, hai đầu `H − 2a`.
- M dưới ở hai mặt cắt: thanh thẳng `R50(L × (1 − 2/8))`.
- K/K3 dưới ở hai mặt cắt: thanh thẳng `R50(L × (1 − 2/7))`. Một mặt cắt giữ nhánh CTK 8 của code cũ, thân `L − 2a`, hai đầu `H − 2a`, kể cả khi không bật dầm móng.
- M trên ở hai mặt cắt: CTK 5, đầu `H − 2a`, thân `R50(L/3)`, số thanh bằng hai lần số thanh lớp tại một đầu gối.
- K/K3 trên: một mặt cắt dùng CTK 8 như thép chính trên; hai mặt cắt dùng CTK 5, số thanh nhân 2, thân `R50(L/4)` khi có M trên, ngược lại `R50(L/3)`.
- Thép cấu tạo trên phát sinh giữa nhịp: hai thanh thẳng, dài `L − 2R50(L/3) + 2 × 400`, lấy số hiệu và điều kiện xuất hiện của renderer.
- R50 làm tròn tới 50 theo `MidpointRounding.ToEven`, tối thiểu 150 mm. Các hệ số 8/7, ngưỡng 150 và nối 400 mỗi đầu là mặc định cũ, không thêm thiết lập UI hoặc đọc/sửa cấu hình của bản RCB Net.
- Đai chính một mặt cắt: `Round(L/A1)`. Hai mặt cắt: `2Round(L/4/A1) + Round(L/2/A2)`. Không cộng 1. Đai kép nhân 2; kích thước đai kép/lồng dùng adapter chọn vị trí thanh sẵn có, làm tròn 10 và cộng 20 mm như code cũ.
- Đai bổ sung phân bố riêng: `Round(L/A)`; giống đai chính: lấy số đai chính rồi nhân hệ số nhánh theo sức chứa/kiểu đai cũ. Đai kín/đai U/đai móc dùng CTK 13/12/3. Cờ `AdditionalFollowsMain` giữ đúng lựa chọn View có sẵn, phân biệt với phân bố riêng có bước A1 tình cờ trùng. Dữ liệu cũ thiếu cờ thì suy ra từ hai bước đai.
- Thép hông n hàng: `2n` thanh thẳng dài `L − 100`. n lấy chính hàm bố trí của renderer. Đai chống phình: `n × (Floor(L/A) + 1)`, thân `B − 2a`, CTK 3.
- Con kê: trên `Floor(L/(3A)) + 1`, dưới `Floor(L/A) + 1`; chỉ tính phía thực sự có con kê, một lần mỗi phía, cộng chung số hiệu. Giữ điều kiện lớp K của renderer; yêu cầu K3 tương tự K áp dụng dòng thép dọc K3, không tự sinh thêm con kê ngoài hình đang có.

## Giới hạn

- RBS hiện không có đầu vào chọn ba kiểu neo dầm móng của bản cũ; triển khai nhánh mặc định neo bằng chiều cao dầm, không tự thêm chế độ mới. Các công thức cấu tạo theo mặc định cũ, không phải hình học dọc đo từ bản vẽ RCB.
- Giữ các quy tắc thể hiện/chống chồng của mặt cắt đang có. Các lỗi DIM/trục–tên đã biết không được sửa trong chức năng thống kê này.
- API trả primitive dùng được cho WPF/CAD; kiểm chứng ảnh bằng DrawingVisual/WPF, chưa chạy trực tiếp trong CAD host.

## Kiểm chứng và ảnh

- Build Debug core, kcs_rcb_app và ODA thành công; cảnh báo tham chiếu project/lambda có sẵn trong thư viện dùng chung.
- 116 kiểm tra thống kê RBS và 47 kiểm tra chỉnh ghi chú RBS đạt sau khi tách preview: kiểm tra trực tiếp control trong form không có primitive bảng; bản ghi Main giữ dữ liệu CTK và số lượng đúng trong bảng riêng. Các hồi quy trước đó: 207 kiểm tra đánh số chung, 113 kiểm tra thống kê RCB, 1.261 kiểm tra bố trí ghi chú và 1.037 kiểm tra chia/bố trí/render.
- Chạy đủ 153 tổ hợp tại `Assets/Error_RBS/Run_20261030_095042`: 126 ca dựng được có đúng 8 dòng CTK số 1..8 với số lượng/đường kính/chiều dài dương; 27 ca thiếu chỗ ba lớp được từ chối. 126 ca còn chồng trục–tên, 42 ca trong đó có DIM, không phải lỗi thống kê; chỉ ca chồng được xuất ảnh.

Script: `Tests/Run-RBSRebarScheduleTests.ps1`. Số liệu kỳ vọng độc lập gồm D1 B220×H500, L5000, SL1, ba lớp trên/dưới Ø18/Ø16/Ø14; kiểm tra CTK của từng số hiệu, chiều dài móc, số lượng một/hai cấu kiện, hai mặt cắt, K3 khi K tắt, thép móng, tỷ lệ, thép hông, con kê, thép cấu tạo trên, đai kép/U/móc, chế độ phân bố, lỗi không trả sheet dở, bảng tầng trộn RCB/RBS và bảo toàn đầu vào/ngữ cảnh.

Ảnh native và JSON tại `Tests/artifacts/RBS-rebar-schedule`:

- `RBS-D1-schedule.png`: bảng riêng D1.
- `RBS-D1-preview.png`: preview chỉ có mặt cắt D1, không ghép bảng.
- `RBS-D1-sheet.png`: bảng và mặt cắt D1 dùng chung số hiệu.
- `RBS-D2-two-sections.png`: hai mặt cắt, M/K/K3 và bảng CTK.
- `RBS-D1-input.json`, `RBS-D1-rows.json`: đầu vào và dữ liệu CTK để đối chiếu.
