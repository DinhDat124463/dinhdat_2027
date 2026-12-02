# Thuật toán bố trí ghi chú RBS

> Chuẩn hóa theo CodeX: 03/11/2026. Sản phẩm: kcs_rcb_app; module: kcs_rcb_core.  
> Loại tài liệu: Contract/thuật toán triển khai; không thay nguồn chuyên môn hoặc chứng nhận mọi backend.  
> KB cho người dùng/chatbot: [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md). Phân loại và mức chứng cứ: [Bản đồ tài liệu](TAI_LIEU_RCB.md).  
> Lượt này chỉ chuẩn hóa Markdown, không kiểm thử lại toàn bộ nội dung. Giữ ngày/nguồn/kết quả gốc; đề xuất chưa triển khai và kết quả cũ không tự trở thành tính năng hiện hành.

## Trạng thái ngày 30/10/2026

Người dùng đã chốt và yêu cầu triển khai: ưu tiên lớp nằm sâu nhất vào vùng giữa; khoảng hở cụm với bê tông 1,2h; cho phép đường dẫn giao nhau nhưng không xuyên chữ hoặc vòng tròn. Đã triển khai trong `Sections/clsRBS_NoteLayout.vb`, dùng chung cho RBS độc lập và mặt cắt RCB. Phần thiết lập vị trí ghi chú tiếp tục được rào, không thêm giao diện hoặc tham số người dùng.

## Đầu vào và nguyên tắc

- Thu đủ nhóm trước khi bố trí. Nhóm được nhận diện bằng metadata vai trò của renderer, không bằng nội dung số hiệu. Đổi số hiệu giữ nguyên hình học thì không làm thay vùng/hàng; chữ dài hơn vẫn được tính đủ kích thước thực.
- Với lớp có thanh nối qua gối, giữ số hiệu và đường kính theo tọa độ từng thanh tại trạm cắt. Mỗi nhóm cùng số hiệu và đường kính có vòng số hiệu riêng, số lượng bằng số chấm trong nhóm, chân chỉ đến các chấm của nhóm. Khi có nhiều nhóm, vị trí ngang trung bình của nhóm quyết định phía ghi chú ban đầu. Các nhóm giữ vai trò lớp và định danh phần riêng để bộ bố trí xử lý từng cụm. Khi đặt K/K3 sang phải, chỉ phản chiếu chữ và vòng của nhóm đang ở trái. Nhóm nối vốn ở phải giữ hướng chữ, sau đó cùng căn cột và xếp hàng theo luồng chung.
- Mỗi nhóm gồm điểm chỉ thực, vai trò, lớp, chữ, một hoặc nhiều vòng tròn, đường ngang và nhánh chỉ. Giữ nguyên cách gộp nhóm hiện có.
- Chỉ thay đối tượng bản vẽ tạm. Giữ hình bê tông, thép, đai và nét thu gom. Điểm chỉ thép dọc cố định; điểm chỉ và tâm tick đai tính lại theo hàng.
- h là chiều cao chữ của lượt dựng; theo yêu cầu sửa lại ngày 01/12/2026, vòng số hiệu có bán kính h, đường kính 2h. Chữ số hiệu giữ chiều cao và căn giữa hai chiều. Các phép bố trí tính theo mm trong hệ tọa độ render, lấy B/H nhân ScaleFactor và h từ cấu hình tỷ lệ hiện hành; lấy chiều cao chữ trực tiếp từ glyph.

## 1. Thu nhóm và căn cột

Lấy điểm đầu các nhánh dẫn làm điểm chỉ. Cao độ đại diện của thép dọc là trung bình các điểm chỉ; đai dùng cao độ hàng gốc giới hạn theo đường bao của nhóm. Điểm chỉ và tâm tick đai được tính lại sau khi xếp hàng. Phía trên/dưới được xác định theo vai trò lớp và cao độ đại diện.

Các vòng sát chữ của các nhóm cùng phía thẳng cột. Dãy nhiều vòng trên cùng hàng được giữ nguyên. Nếu nội dung dài, dịch cột ra ngoài vừa đủ để còn hành lang giữa chữ và tiết diện; không dịch điểm chỉ.

Trên mỗi mặt cắt của dầm RBS độc lập, **Tự động hiện hành** xếp ghi chú I, M, K (lớp 2) và K3 (lớp 3) ở bên trái khi lớp tương ứng xuất hiện. Chữ, vòng số hiệu và nhánh dẫn đi theo phía đặt ghi chú.

Trong **Thiết lập chung → Mặt cắt ngang**, lựa chọn **Giữ vị trí I/M, đặt K/K3 bên phải** xếp các hàng từ bố cục cột trái trước rồi chuyển riêng K/K3. Từ phương án được duyệt ngày 25/11/2026, các ghi chú bên phải thấp hơn hàng I/M tương ứng bên trái một phần ba khoảng cách tim hai hàng. Theo thứ tự từ trên xuống: K3/K ở phía trên và K/K3 ở phía dưới. Khi chỉ bật một nhóm, giữ đúng hàng tham chiếu của nhóm đó. Nếu chỉ còn một mốc I/M thì dùng khoảng cách hai hàng bằng hai lần bán kính vòng lớn nhất; khi thiếu mốc dùng cao độ đã xếp làm tham chiếu. Dùng khoảng ngang theo chiều rộng thực của từng ghi chú và hệ số nhánh xiên 0,32 trong chế độ này. Chữ nằm trên đường dẫn. DIM đứng giữ tọa độ gốc và cặp vòng dịch lên hoặc xuống khi vùng ghi chú chạm DIM.

## 2. Phân vùng

Độ lệch một phần ba hàng áp dụng cho cả phía trên và dưới, thay thế việc hạ riêng cụm dưới nửa hàng trước đây. I/M giữ nguyên tọa độ. Dựng lại đường chỉ từ các điểm thép; DIM ngang tiếp tục tự lùi theo phần chiếm chỗ mới. Vẫn giữ bước né va chạm DIM đứng khi cần.

- Thép biên và nhóm bổ sung cùng hàng biên ưu tiên cụm ngoài trên/dưới.
- Khi có cả đai chính và đai bổ sung, xếp thành cặp ưu tiên trong thân bê tông, đai chính trên và đai bổ sung sát dưới. Khi chỉ có một đai, giữ hàng đai trong thân trước khi xét các nhóm thép khác.
- Các lớp thép bên trong được xét theo độ sâu tính từ biên tương ứng, sâu nhất trước; trường hợp bằng nhau dùng mã vai trò ổn định, không dùng số hiệu.
- Mỗi lần thử thêm một nhóm, xét lại toàn bộ cụm giữa thành chuỗi sát nhau. Nếu không đủ chiều cao thì giữ cụm giữa đã nhận và đưa nhóm còn lại về cụm ngoài tương ứng.
- Nhóm giữa bị tràn về cụm ngoài gần phía điểm chỉ. Hàng ghi chú đai cần cắt đúng đường bao đai, thiếu hàng hợp lệ thì trả lỗi.

## 3. Xếp vòng tròn

- Vòng gần tiết diện nhất của cụm ngoài cách biên bê tông 1,2h tính từ mép vòng. Với dầm móng, cụm dưới lấy đáy bê tông lót theo cấu hình chung đúng như renderer.
- Cụm trên phát triển lên trên, cụm dưới phát triển xuống dưới; thứ tự lớp tính từ biên vào sâu, dùng vai trò để phân xử trường hợp cùng lớp.
- Hai hàng liên tiếp có khoảng cách tâm tối thiểu bằng tổng bán kính, tức 2h khi cùng cỡ chữ. Đo chiều cao glyph thật, khe chữ trên đường ngang và đệm 0,2h; khi chữ vừa trong bước 2h thì các vòng tiếp xúc, nếu cần thêm chỗ thì lấy khoảng lớn hơn. Nhiều vòng trên cùng hàng cách tâm đúng tổng bán kính.
- Cặp đai được căn giữa chiều cao thân, chừa đủ chữ giữa hai hàng và giữ toàn bộ vòng trong thân. Khoảng biên của cặp theo chỗ thực còn lại; không áp giới hạn 1,2h lên cặp làm đai bị đẩy ra ngoài. Nếu thân không đủ chứa cặp thì trả lỗi, không hạ cỡ chữ hoặc đưa đai ra ngoài.
- Nhóm giữa khác vẫn cách hai biên bê tông 1,2h. Khi có cặp đai, chỉ được ghép phía trên hoặc dưới cặp nếu còn chỗ; khi không có cặp thì xếp theo cao độ điểm chỉ và vị trí gần điểm chỉ nhất.
- Khoảng hàng dùng chung quy tắc glyph thật của ghi chú mặt đứng; giữ cỡ chữ và kiểm tra cả dãy vòng tròn cùng bounds chữ thực sau bố trí. Quy cách 01/12/2026 thay yêu cầu tiếp xúc giữa các hàng trong tài liệu và kết quả kiểm chứng lịch sử bên dưới.

## 4. Dựng lại đường dẫn

Xóa các nhánh và đường ngang tạm ban đầu. Đầu đường ngang nằm đúng mép vòng số hiệu theo bán kính h. Nhánh chỉ thép dọc giữ điểm chỉ gốc và tỷ lệ RCB Net ΔX = 0,5 × |ΔY| theo phía đặt ghi chú. Nếu thiếu chỗ, dịch cả cột glyph ra ngoài để chừa hành lang sau chữ, giữ khoảng hàng đã tính. Với cốt đai, dựng theo mục “Nét dẫn ghi chú đai luôn nằm ngang” bên dưới.

Đường dẫn được phép giao nhau hoặc cắt nét hình để tới điểm cần chỉ. Không được xuyên chữ hoặc vòng tròn ghi chú khác, chữ DIM, ký hiệu trục hoặc tên. Vòng thép tại đúng điểm chỉ là hình học vật lý, không phải vòng số hiệu cần tránh.

Kiểm tra đoạn dẫn bằng hình học WPF với dung sai tuyệt đối nhỏ, không dùng dung sai làm phẳng mặc định vì có thể bỏ sót nét mảnh. Co glyph 0,001 mm để cho phép tiếp xúc biên; không coi tiếp xúc giữa vòng cùng cụm là chồng lấn.

## 5. DIM, trục và tên

- Thiết lập chung quyết định có dựng trục mặt cắt ngang và có lọc theo tên. Khi không dựng trục, dùng nhánh DIM bề rộng và kích thước bê tông lót hiện có. Nhánh này bỏ đường trục, vòng tên và DIM đo tới trục.

- Tính đáy nội dung thực sau khi xếp ghi chú; bỏ khung không in khỏi phép tính chiếm chỗ.
- Giữ các tầng DIM ngang và giá trị/hoành độ điểm đo. Căn tầng thấp nhất của các mặt cắt trong cùng hàng về cùng cao độ; tầng trên cùng chừa ít nhất 2h dưới nội dung thấp nhất.
- Mỗi mặt cắt giữ DIM riêng, không nối thành chuỗi giữa các mặt cắt. Ký hiệu trục dưới dịch theo độ dịch của DIM. DIM đứng bên phải vẫn dùng cơ chế chung hiện có để chừa vùng ghi chú.
- Tên nằm dưới bounds thực của DIM/trục, khoảng hở 1,2h. Các tên cùng hàng có chung cao độ và giữ tâm X từng mặt cắt.
- Với RBS hai mặt cắt, chú thích đầu gối/giữa nhịp phía trên được đặt cao hơn ghi chú cao nhất; tên dầm chung đặt dưới toàn bộ nội dung.
- Khi mặt cắt RBS có vòng trục, đặt tên dầm dưới mép thấp nhất của nội dung với khe bằng bốn lần chiều cao chữ nhỏ. Đo glyph tên và nét vòng theo footprint thật của DrawingVisual, gồm phép lật Y của chữ. Giữ tâm X, nội dung và kiểu chữ. Preview thiết lập ghi chú dùng cùng bước đặt tên sau khi dựng DIM và vòng trục.

## 6. Kiểm tra và lỗi

Kiểm tra các glyph khác nhóm không chồng diện tích; đường dẫn/tick không xuyên glyph khác. Sau bố trí DIM/tên, kiểm tra thêm ghi chú với hình, DIM, trục và tên. Lỗi trả qua `msg_error`, caller không trả bản vẽ dựng dở. Không có quy tắc hết số lần thử thì coi là thành công.

Khi dựng mặt cắt lỗi, giữ mặt cắt hợp lệ đang hiển thị. Hoàn thành yêu cầu lần kiểm tra hiện tại thành công. [Quy tắc giữ bản vẽ](THUAT_TOAN_SAP_XEP_DAM.md#giữ-bản-vẽ-khi-render-lỗi).

Lấy cao độ điểm chỉ cố định của thép dọc và hàng gốc của đai làm mốc để chạy lại trên cùng bản vẽ giữ nguyên kết quả. Render trên bản sao và khôi phục ngữ cảnh kể cả khi lỗi.

## Kiểm chứng

- Bộ `Tests/Run-RBSNoteLayoutTests.ps1`: kiểm tra khoảng hở 1,2h, vòng tiếp xúc, ưu tiên lớp sâu, đổi nhãn không đổi bố cục, chạy lại không trôi, đường dẫn xuyên vòng bị từ chối và kiểm tra độc lập các tuyến trong ảnh mẫu.
- Các trường hợp: H 220–1195 mm, tỷ lệ 1:10/1:25/1:50 trên tiết diện đủ điều kiện hình học; nhiều lớp, nhiều số hiệu, hai đai, thép hông, trục/DIM nhiều tầng, khung không in, ScaleFactor 2, dầm móng và RCB tích hợp.
- Ảnh native được dựng từ code chính tại `Tests/artifacts/RBS-note-layout/RBS-note-layout-production.png`.
- Kết quả cuối: 1.124 kiểm tra ghi chú đạt; 1.037 kiểm tra hồi quy chia/bố trí/render đạt tại `kcs_rcb_app/Tests/artifacts/RBS-note-layout-split`. Core, kcs_rcb_app và ODA build Debug thành công; còn cảnh báo có sẵn về tham chiếu project dùng chung và lambda trong Helper_Math.
- Đã xem lại ảnh WPF từ code chính, xác nhận lớp sâu lên giữa, vòng tiếp xúc và DIM/tên chung hàng. Kiểm chứng này không thay cho chạy trực tiếp trong CAD host.

## Bổ sung quy tắc chống chồng tại DIM ngày 30/10/2026

Đây là yêu cầu bổ sung cho các lần triển khai tiếp theo. Lượt cập nhật này chỉ sửa tài liệu, chưa mở rộng code hoặc bộ kiểm tra. Các kết quả kiểm chứng ở trên thuộc phiên bản đã triển khai trước mục này.

### Phạm vi còn thiếu trong code hiện tại

`Validate_Drawing` hiện kiểm tra ghi chú với các đối tượng còn lại. Nó chưa kiểm tra đầy đủ giữa các DIM độc lập, giữa DIM với trục/tên hoặc giữa mọi đối tượng cố định với nhau. Vì vậy không được diễn giải kết quả kiểm tra hiện tại thành bảo đảm không có mọi loại chồng lấn kích thước.

### Quy tắc bắt buộc khi hoàn thiện bố trí DIM

1. Render các DIM bằng renderer dùng chung, giữ quan hệ primitive–DIM cha. Lấy bounds thực riêng của chữ, đường kích thước, đường gióng và dấu đầu trong hệ tọa độ bản vẽ. Các phép tính phải dùng đúng B/H, ScaleFactor, tỷ lệ và chiều cao chữ hiện hành.
2. Đặt DIM ngang sau toàn bộ ghi chú/đường dẫn dưới; đặt DIM đứng ngoài toàn bộ nội dung bên tương ứng. Tính khoảng cách giữa các tầng từ phần chiếm chỗ thực của chúng; khoảng hở theo h là ràng buộc tối thiểu, không thay cho phép kiểm tra hình học.
3. Khi căn chung hàng, xét mặt cắt có nội dung và hệ DIM chiếm chỗ nhiều nhất, bao gồm chữ thực, DIM nhiều tầng, trục dưới và phần móng/lót. Sau khi dịch phải render lại DIM và tính lại bounds trước khi đặt tên. Căn tên xong phải kiểm tra lại toàn bộ kết quả.
4. Không cho phép chữ DIM chồng chữ ghi chú, chữ DIM khác, tên hoặc ký hiệu trục; nét của đối tượng độc lập không được xuyên các vùng chữ này. Tiếp xúc/giao cần thiết giữa chữ và nét thuộc cùng một DIM tuân theo chính renderer DIM. Đường dẫn có thể giao đường dẫn; giao nét không xuyên chữ không tự động bị coi là lỗi.
5. Kiểm tra giữa các mặt cắt cùng hàng sau khi ghép, kể cả DIM đứng của mặt cắt trước với ghi chú của mặt cắt sau. Giữ quy tắc vòng cùng cụm tiếp xúc và khoảng hở cụm–bê tông 1,2h đã chốt. Không nới các vòng để né DIM.
6. Khi có va chạm, điều chỉnh vị trí DIM/cả hệ DIM hoặc tên trong phạm vi bố trí đã thống nhất; không thay điểm đo, giá trị, phông hoặc cỡ chữ. Mỗi lần đổi vị trí phải render/kiểm tra lại. Nếu không giải được thì trả lỗi, không tiếp tục với một kết quả còn chồng.

### Ca kiểm tra cần bổ sung khi triển khai

- Giữ ca tái hiện thực tế của mỗi lỗi DIM; lưu dữ liệu mặt cắt và cấu hình render để chạy lại được.
- B/H nhỏ và lớn, các kích thước quanh ngưỡng đủ chỗ; cả tỷ lệ đang hỗ trợ và ScaleFactor khác 1 trên đầu vào hình học hợp lệ.
- DIM đơn, nhiều tầng, đoạn đo ngắn; giá trị số dài/thập phân; nhãn thay thế và phông/cấu hình chữ đang hỗ trợ.
- Một/hai/nhiều mặt cắt với H khác nhau trong cùng hàng, nhiều lớp thép, nhiều vòng số hiệu, trục có/không có và dầm móng có lớp lót.
- Kiểm tra riêng chữ–chữ, nét–chữ và ngoại lệ trong cùng DIM; xác nhận giá trị/điểm đo không đổi, chạy lại không trôi và nguồn không bị sửa.
- Lưu và xem ảnh native tương ứng; không dùng ảnh AI làm bằng chứng. Chỉ ghi đã kiểm chứng backend WPF/CAD nào thực sự đã chạy.

## Ma trận RBS theo yêu cầu người dùng

- Script riêng `Tests/Run-RBSDimensionMatrixTests.ps1`, không sửa thuật toán chính. Chạy đủ 153 tổ hợp B=220/250/300/350/400/450/500/550/600 và H=220/250/300/350/400/450/500/550/600/650/700/750/800/850/900/950/1000, một mặt cắt mỗi tổ hợp, đủ 3 lớp trên/dưới, tỷ lệ 1:25.
- Kết quả tại `Assets/Error_RBS/README.md`: 126 ảnh có chồng trục A–tên; trong đó 42 ca B=220/250/300 còn có nét DIM thành phần cắt chữ DIM khác. 27 ca H=220/250/300 bị RBS từ chối vì không đủ hình học cho ba lớp; không tự giảm lớp và không tính là ca không chồng.
- Checker lấy vùng chữ từ hàm Draw_Text WPF thật, đã gồm phép đảo Y cục bộ; Get_Bounds chữ hiện có có thể khác vùng hiển thị. Đây là phát hiện cần tính đến khi thống nhất sửa bố trí DIM/trục/tên; chưa sửa thư viện hoặc thuật toán sản phẩm.

## Bước tim các lớp thép dọc

Mặt cắt dầm full và RBS dùng bước tim bằng 0,8 lần chiều cao chữ ghi chú trong tọa độ vẽ, theo `Draw_Section_Bar_K_Top` và `Draw_Section_Bar_K3_Top` của RCB_NET. I và M cùng cao độ, K lùi vào một bước và K3 lùi vào hai bước. Thép dưới áp dụng đối xứng. Ở tỷ lệ 1:25, chữ 2,5 mm cho bước 50 mm và chữ 2,0 mm cho bước 40 mm.

## Sửa nét chỉ theo RCB Net cũ

- Đã đối chiếu nguồn chỉ đọc `D:/11.Code/detaliing-softs/RCB/RCB Net/molDraw.vb`, hàm `Draw_Section_Bar_I_Top` và chuỗi gọi `Add_SNode_by_ID_with_Line` → `Add_Line_SNode_by_ID` → `Add_Line_SNode` trong `molDraw_ORG.vb` (khai báo khoảng dòng 1669). Nhánh cũ: `(X,Y)` → `(X − 0,5×|DY|, Y+DY)`; các nhánh cùng hàng song song và chung đường ngang.
- Lõi RBS/RCB đã khôi phục tỷ lệ trên, bỏ giới hạn hành lang làm sai độ nghiêng. Thiếu chỗ được giải quyết bằng dịch cả cột ghi chú, không bóp nhánh xiên và không đổi vị trí thanh thép. Giữ nhánh đai đứng như renderer đai hiện có.
- Bộ kiểm tra tập trung đạt 1.224 kiểm tra, có kiểm tra tỷ lệ nhánh, điểm chỉ đúng nút thép và tránh nút khác. So sánh hình học khi chạy lại dùng dung sai 0,001 mm phù hợp sai số bounds/font WPF.
- Đã chạy lại đủ 153 tổ hợp tại `Assets/Error_RBS/Run_20261030_024646`: 126 ca dựng được không có lỗi tỷ lệ nét chỉ thép hoặc xuyên nút thép khác theo phép kiểm tra độc lập; 27 ca H=220/250/300 vẫn không đủ chỗ ba lớp. 126 ảnh vẫn được xuất vì còn lỗi trục–tên và 42 ca DIM đã ghi nhận; không coi toàn bộ bản vẽ đã hết chồng lấn.
- Core, kcs_rcb_app và ODA build Debug thành công; 1.037 kiểm tra hồi quy chia/bố trí/render đạt sau sửa nét chỉ. Còn cảnh báo build có sẵn trong thư viện dùng chung.

## Ảnh thử cụm ghi chú đai

Theo yêu cầu người dùng, đã dựng ảnh riêng đưa ghi chú đai bổ sung sát dưới đai chính trong chiều cao thân dầm, hai vòng tiếp xúc. Mẫu B250×H350 tại Assets/Error_RBS/Preview_StirrupPair_B250_H350. Dùng script riêng và điểm chỉ đai gốc; chưa đưa thay đổi này vào code chính. Cụm giữa trong ảnh thử được căn giữa thân, khoảng biên 50 mm; đây chưa phải cập nhật quy tắc biên cho mọi H.

## Triển khai cặp ghi chú đai trong thân

- Đã đưa ảnh duyệt vào code chính `clsRBS_NoteLayout`: dựa vào vai trò đai chính/bổ sung, không theo chữ số hiệu. Cặp ở giữa thân, bổ sung ngay dưới chính, vòng tiếp xúc. Mọi lần thử thêm nhóm thép đều giữ cặp nguyên vị trí; không tự đưa đai bổ sung ra ngoài khi hết hàng giữa.
- B250×H350 khớp ảnh duyệt: Y=-112,5/-237,5 mm, bán kính 62,5 mm. Bộ kiểm tra có đổi nhãn đai, chạy lại, và ca thân quá thấp phải trả lỗi thay vì đẩy cặp ra ngoài.
- 1.261 kiểm tra tập trung và 1.037 kiểm tra hồi quy chia/bố trí/render đạt; core, kcs_rcb_app và ODA build Debug thành công, còn cảnh báo dùng chung có sẵn.
- Chạy lại đủ 153 tổ hợp tại `Assets/Error_RBS/Run_20261030_030106`: 126 ca dựng được, không có lỗi cặp đai/nét chỉ; vẫn xuất 126 ảnh do các lỗi trục–tên và DIM còn lại. 27 ca không đủ hình học ba lớp được ghi lỗi và không xuất ảnh.
- Script chỉ xuất PNG khi CollisionCount > 0. Đã đối chiếu toàn bộ tên ảnh với manifest; không xuất ảnh cho ca không chồng hoặc chỉ bị từ chối render mà không phát hiện va chạm. Các lượt cũ giữ nguyên để đối chiếu, không cộng vào lượt 153 mới.

## Nét dẫn ghi chú đai luôn nằm ngang

Đã triển khai ngày 05/11/2026 trong lõi bố trí tự động dùng chung cho mặt cắt RCB và RBS.

- Áp dụng theo vai trò cho đai chính và đai bổ sung, không theo chữ số hiệu.
- Từ mép vòng số hiệu/đường ngang ghi chú tới điểm chỉ trên đường bao đai là một nét nằm ngang. Mọi điểm trên nét dẫn có cùng Y với tâm vòng ghi chú; không có nhánh nối đứng hoặc xiên.
- Khi đổi hàng ghi chú, tìm lại giao điểm của đường ngang cao độ mới với đường bao đai thực cần chỉ. Điểm chỉ và tick được tính lại tại giao điểm mới trên cùng đai; không giữ điểm chỉ cũ rồi nối bằng đoạn đứng. Hình học bản thân đai và thanh thép không đổi.
- Giữ vạch tick xiên ngắn tại điểm chỉ theo kiểu ký hiệu hiện có. Tick là dấu chỉ đai, không phải nhánh dẫn; yêu cầu nằm ngang áp dụng cho nét dẫn.
- Nếu đường ngang không giao đúng đai cần chỉ, phải chọn lại hàng/cụm trong vùng hợp lệ, giữ đai bổ sung sát dưới đai chính và vòng tiếp xúc. Không kéo nét tới điểm ngoài đai hoặc tự thêm nhánh để nối; không bố trí được thì trả lỗi.
- Nét chỉ thép dọc vẫn theo tỷ lệ RCB cũ ΔX=0,5×|ΔY|. Quy tắc nằm ngang này không áp dụng sang ghi chú thép dọc.
- Với đai kép hoặc nhiều đai chung ghi chú, đặt tick tại từng giao điểm và kéo nét ngang đến giao điểm xa nhất. Phép kiểm tra độc lập so Y tâm vòng, tâm tick và điểm cuối nét dẫn, đồng thời đối chiếu đường bao của từng đai từ WPF.
- Hồi quy đạt 3.168 kiểm tra, có đai đơn, đai kép, cặp đai và tỷ lệ 1:10/25/50. Ma trận 153 tổ hợp xác nhận quy tắc nét đai ở 126 ca dựng được. 27 ca H=220/250/300 thiếu chỗ cho ba lớp thép. Báo cáo vẫn ghi nhận các va chạm trục/tên và DIM thuộc phạm vi khác. [Ma trận](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Assets/Error_RBS/Run_20261105_154407/README.md>) · [Ảnh WPF](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/rbs-note-layout/rbs-note-layout-production.png>).

## Chọn lại thép từ ghi chú trong editor mặt cắt — 30/10/2026

- vMain_RBS dùng PreviewMouseLeftButtonDown, đổi điểm màn hình sang tọa độ bản vẽ bằng SYS_Viewport.ScreenToWorld. Hit-test bounds chữ/vòng số của preview bằng Get_Bounds có dung sai 4 pixel theo tỷ lệ viewport; không bắt đường dẫn hoặc DIM.
- Chọn theo indentify_data.object_part_id và order_id=1000+nhóm: 1 đai chính, 2 đai bổ sung; 3/4 chủ trên/dưới, 5/6 M trên/dưới, 7/8 K trên/dưới, 9/10 K3 trên/dưới. Số hiệu chữ có thể thay đổi mà không đổi lớp được sửa.
- Dùng trực tiếp clsFunc.WPF_Get_Select_Bar(cSTR_BAR_INFO), nạp N/Fi cho thép dọc hoặc A/Fi cho đai. Giữ giới hạn số lượng của ComboBox hiện có; đồng bộ các ô nhập trong khi tạm chặn sự kiện, sau đó UpdatePreview một lần. Hủy giữ nguyên; lỗi dựng phục hồi qua luồng nạp đầu vào hiện có, không sửa trực tiếp model dự án hoặc bố trí ghi chú.
- Đai chính sửa A1 và giữ A2. Đai bổ sung giữ chế độ theo đai chính khi chỉ đổi đường kính; nếu sửa khoảng cách thì dùng lựa chọn phân bố riêng đã có trên form. Không thêm tham số hoặc sửa thư viện dùng chung/KSD.

- Kiểm chứng triển khai chọn lại thép: core/RCB/ODA build Debug thành công; `Tests/Run-RBSNoteEditTests.ps1` đạt 46 kiểm tra với dữ liệu riêng, gồm ánh xạ đủ 10 vai trò, hit-test chữ/vòng số hiệu, sửa chủ/K/K3, đai A1, hủy, chặn SL vượt sức chứa và phục hồi khi tệp thiết lập preview lỗi. Không chạy Loaded/lưu phiên thật trong bộ kiểm tra. Đã đóng đúng executable RCB của dự án đang giữ DLL để cập nhật đầu ra.

## Số lượng Tùy chỉnh RBS — 20/11/2026

- Theo yêu cầu người dùng, bỏ giới hạn sức chứa B cho I/M/K/K3 trong editor Tùy chỉnh; số nhập phải là số nguyên dương. Danh sách theo B chỉ là gợi ý. Giữ điều kiện hiện hành của M về số mặt cắt và hai thanh chủ.
- Tái sử dụng GetFreeMainPattern cho hàng I/M. K/K3 vượt số vị trí hàng ngoài cùng được chia đều độc lập từ 0 đến 1 theo đúng số nhập. Khi không vượt, giữ cách chọn vị trí theo hàng ngoài cùng. Chế độ Tùy chỉnh không bị chặn bởi khoảng cách giữa các chấm biểu diễn; đường kính chấm và tỷ lệ giữ nguyên. Các kiểu cố định giữ kiểm tra cũ.
- Build Debug core/Main/ODA đạt. Run-RbsCustomUnlimited.ps1 trong D:\ChatGPT_Temp_Test\RCB\kcs_rcb_core\Tests xác minh nhập trực tiếp phần editable WPF, đủ 60 chấm cho sáu nhóm 10 thanh và 44 chấm khi I trên/dưới là 2 còn K/K3 là 10, ở cả Drawing cho CAD và PreviewDrawing, cả hai chế độ ghi chú. M trên/dưới có đủ 10 vị trí; 0, số âm và chữ bị từ chối. Chưa kiểm tra chèn DWG native trong CAD.

- Hồi quy editor Run-RBSNoteEditTests.ps1 đạt 66 kiểm tra sau khi cập nhật các kỳ vọng giới hạn số lượng cũ sang quy tắc Tùy chỉnh mới, gồm chọn ghi chú, nhập tay, đổi B, lưu và nạp lại phiên.

- Kiểm chứng 25/11/2026: renderer sản phẩm qua Try_Render và WPF khớp độ lệch 1/3 hàng ở đủ K/K3, chỉ K, chỉ K3 trên/dưới (8 vị trí). Mẫu đầy đủ I/M được ghép từ thép trên tại gối và thép dưới giữa nhịp để minh họa bố cục; không phải một mặt cắt thi công mới. Bằng chứng tại D:\ChatGPT_Temp_Test\RCB\RbsThirdRowPreview. Build Debug core, ODA và kcs_rcb_app thành công; chưa kiểm tra chèn DWG native trong CAD.
