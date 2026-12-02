# Quy tắc và thuật toán sắp xếp bản vẽ dầm

> Chuẩn hóa theo CodeX: 03/11/2026. Sản phẩm: kcs_rcb_app; module: kcs_rcb_core.  
> Loại tài liệu: Contract/thuật toán triển khai; không thay nguồn chuyên môn hoặc chứng nhận mọi backend.  
> KB cho người dùng/chatbot: [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md). Phân loại và mức chứng cứ: [Bản đồ tài liệu](TAI_LIEU_RCB.md).  
> Mục đầu ghi quy tắc xếp hiện hành. Các mục có ngày bên dưới lưu lại quyết định và kết quả kiểm chứng của từng lượt.

## Xếp bound theo điểm đổi chiều cao — 18/11/2026

1. Chuẩn bị mặt đứng nguyên dầm hoặc từng đoạn chia tại trục hoặc tự do theo khung. Chạy tối đa bốn worker cho một lượt nhiều dầm và nhận kết quả theo thứ tự dầm nguồn. Luồng gọi lấy hoặc dựng bản gốc trong lúc worker chuẩn bị các đoạn. Một dầm hoặc host chỉ có DLL dùng đường tuần tự.
2. Chuẩn bị mặt cắt với tỷ lệ sử dụng và liên kết theo khoảng X của đoạn. **Mặt đứng trước, mặt cắt sau** dùng một dãy số cho cả lượt xếp. **Ghép mặt đứng và mặt cắt tương ứng** xếp thử với số tạm theo dầm, rồi dùng chung một dãy số cho các khung liên kết qua dầm. Hai dầm xuất hiện trên cùng khung dùng chung dãy số. Các nhóm độc lập bắt đầu từ 1. Đánh số theo thứ tự dầm và thứ tự xuất hiện của mặt cắt nguồn. Cùng ID dầm và ID mặt cắt dùng cùng số ở ký hiệu mặt đứng và tên mặt cắt, kể cả khi có bản sao qua nhiều khung. Đo lại bound bị ảnh hưởng bởi chữ đã đổi rồi xếp lại trong từng nhóm. Nếu một nhóm tách thêm sau khi xếp lại, chốt lại số cho các nhóm mới. Khi đổi một khung, số đã nhận trên các khung trước được giữ để khớp với các hình còn liên quan.
3. Xếp bằng bound đã nới 100 mm mỗi cạnh và khoảng hở một ô góc. **Mặt đứng trước, mặt cắt sau** hoàn tất pha mặt đứng của tất cả dầm trước khi mở dòng mặt cắt, mỗi mặt cắt nguồn một lần. **Ghép mặt đứng và mặt cắt tương ứng** đặt một mặt đứng rồi lấy dãy mặt cắt liên tiếp vừa phần trống bên phải cùng dòng. Trong cùng khung đích, các đoạn của một dầm dùng chung hình mặt cắt cùng ID nguồn và cùng tỷ lệ. Chỉ các mặt cắt mới chiếm bề rộng, chiều cao và số dòng. Giữ ký hiệu trên tất cả mặt đứng. Mặt cắt còn lại tiếp tục ở các dòng dưới. Trước khi sang khung sau, thử đặt mặt cắt còn chờ vào cuối những dòng phía trên mặt đứng tương ứng trong cùng khung. Dùng bound ở tỷ lệ đang xếp, lề, khoảng hở và chiều cao đã chốt của dòng. Ưu tiên đặt cả nhóm vào dòng gần mặt đứng nhất nếu vừa. Khi phải tách nhóm, thử lần lượt từ dòng trên xuống để giữ thứ tự mặt cắt. Phần chưa vừa sang khung sau trước khi sang mặt đứng kế tiếp. Khi mở khung mới, xét lại các mặt cắt của đoạn để tra ngay trên khung đó.
4. Dùng cửa sổ trượt để tìm đoạn vừa bề rộng và ngăn xếp đơn điệu để tìm bound cao hơn tiếp theo. Với mỗi mức chiều cao dòng, xét vị trí cuối xa nhất của mức đó. Chọn ít khung hơn, sau đó chọn phần chiều cao trống liền mạch lớn hơn ở khung cuối. So kết quả với cách xếp lần lượt. Khung có quy cách hoặc hệ số riêng dùng sức chứa tương ứng.
5. Trong cách ghép, dùng bound và khoảng hở để dồn mặt cắt từ dòng riêng sang phần trống bên phải một mặt đứng cùng dầm trong khung, kể cả khi đoạn nhận không tham chiếu mặt cắt đó. Xét bound tại tỷ lệ riêng của từng hình. Giữ chiều cao dòng nhận, Owner và liên kết vùng nguồn của mặt cắt. Đặt các mặt cắt đã dồn cùng các mặt cắt đang ghép theo thứ tự nguồn và bỏ dòng mặt cắt đã rỗng. Khi chốt khung, xét tiền tố dài nhất còn vừa chiều cao thực và giới hạn dòng sau dồn. Phần mở rộng qua khung chỉ nhận khi chứa được toàn bộ mặt đứng còn lại của dầm cuối đã có trong khung, dùng chung mặt cắt đã có đúng dầm, ID nguồn và tỷ lệ. Các phương án thử chỉ tính trên bound. Khi thử chèn mặt cắt vào hàng trước làm vượt sức chứa, hoàn tác phương án chèn rồi xét lại tiền tố gốc. Chốt tỷ lệ riêng và số mặt cắt theo bố cục khung cuối. Hiển thị các dòng có mặt đứng trước các dòng chỉ có mặt cắt, giữ thứ tự trong mỗi nhóm. Tính Offset theo mép trái và mép trên của từng bound. Bản xem trước và xuất CAD dùng cùng bản chụp native và các Offset. Giữ khóa vùng nguồn để xác định đoạn cần chia lại khi đổi hệ số. Tỷ lệ riêng theo khung được chuẩn bị thành bound trước khi chạy lại bước tìm vị trí.

Khi bật chèn chi tiết nối, mỗi gối có một hình cho từng lớp thép có cặp nối đã xác nhận. Dùng tim gối trong tọa độ nguồn để gán hình cho đúng đoạn theo quy tắc biên ở mục 5.2. Sau mặt đứng của đoạn, xếp các mặt cắt ngang rồi mới đến các chi tiết nối. Chỉ chốt khung khi chứa đủ cụm, kể cả các mặt cắt ngang cùng dầm và tỷ lệ đã có sẵn trên khung. Nếu một khung trống cũng không đủ chỗ, trả lỗi cho dầm đó. Các đoạn không có chi tiết dùng cách xếp đã chọn.

Progress theo dầm ở pha chuẩn bị và chốt bound. Pha tìm bố cục báo số bound đang xét, sau đó pha đặt báo số hình đã đặt, khung và dòng. Khi đọc cấu hình, lựa chọn thứ ba cũ được nhận thành cách ghép. Bản lưu theo bộ xếp bound mở lại đúng vị trí và số mặt cắt đã nhận.

Trong lượt chia, đo bound chữ một lần tại gốc bằng renderer và tịnh tiến Rect theo điểm chèn. Hình học glyph và nét dùng kiểm tra giao nhau vẫn được lấy ở vị trí thật.

Khi thử các biên cắt trong cùng dầm và tỷ lệ, dùng chung footprint WPF bất biến. Cùng biên logic và biên vật lý dùng lại thân đoạn đã dựng, sau đó dựng tên, nét ngắt và kiểm tra theo phương án hiện tại.

Ở chế độ ghép, trước khi mở khung ×1, thử đặt nguyên mặt đứng kế tiếp cùng các mặt cắt tương ứng vào phần trống của khung vừa xếp có hệ số lớn hơn 1. Dùng bounds của cả cụm, lề, khoảng cách và giới hạn dòng của khung đích. Chỉ nhận khi cả cụm vừa và hai khung cùng khổ cơ sở, tỷ lệ in. Khung đã khóa và vùng nguồn có hệ số riêng vẫn giữ thiết lập.

Khung có hệ số lưu sẵn được chia lại theo sức chứa tương ứng. Khi tìm lại điểm chia gặp lỗi, có thể dùng các đoạn đã chuẩn bị nếu từng mặt đứng và mặt cắt còn vừa vùng sử dụng theo đúng hệ số đó.

Trong bước lấy đoạn Tự do và Tại trục, chép nguyên chữ, vòng số, đường dẫn và chân chỉ của ghi chú thép dọc. Mỗi hàng thuộc đoạn chứa chân chỉ gốc theo biên logic. Chân chỉ ở biên phải thuộc đoạn tiếp theo. Bố cục nguồn được dùng trực tiếp, kể cả các vị trí có giao nhau. Bound thực bao trọn ghi chú, DIM, tên và nét ngắt trước khi xếp. Với Tự do, bề rộng ghi chú được đo một lần theo X chân chỉ và xét cùng phần nhô của nét ngắt khi chọn điểm cắt.

## Quy tắc xếp hàng mặt cắt trước bộ xếp bound — 18/11/2026

- Giữ thứ tự dầm, đoạn và mặt cắt nguồn. Xếp mặt cắt từ trái sang phải theo bề rộng riêng đã đo; hết ngang thì xuống hàng. Chiều cao mỗi hàng lấy theo mặt cắt cao nhất của chính hàng đó. Không xoay hình, đổi tỷ lệ hoặc nới lại SourceBounds.
- Dùng cùng một bước tính hàng cho kiểm tra vừa khung, đặt mặt cắt, thử giữ dầm full và gom các đoạn cùng dầm trong khung chung. Tổng chiều cao gồm chiều cao từng hàng và khoảng hở giữa các hàng; khoảng hở trước mặt cắt và sau cụm chỉ tính một lần.
- Với Ghép mặt đứng và mặt cắt, các đoạn cùng dầm có thể dùng chung nhiều hàng mặt cắt ở cuối cụm khi đủ bề rộng, chiều cao và số dòng còn lại của khung. Mặt cắt trùng nguồn chỉ xuất hiện một lần trong cụm. Mỗi mặt đứng và mỗi hàng mặt cắt tính một dòng; vẫn đọc giới hạn MaxRows của API/dữ liệu cũ.
- Giữ khóa vùng nguồn làm mốc chia lại của cụm trong SharedFrames.Members như trước. Khi chia lại từ khung chọn, các nhánh quay về cách xếp không dồn vẫn giữ khung phía trước và các tỷ lệ mặt cắt đã chụp.
- Phép đo native và annotations của cùng đoạn nguồn được dùng lại trong một lượt ghép khung. Sau căn tên hoặc áp dụng tỷ lệ riêng, vẫn đo và kiểm tra bounds cuối theo pipeline hiện có. Không lưu cache phép đo qua lượt hoặc thay đổi thuật toán tìm điểm chia.
- Cách đặt mặt cắt bên phải dầm full và cách mặt đứng trước, mặt cắt sau giữ thứ tự đã quy định. Không bổ sung nút, tham số, cách xếp tự do, sắp theo kích thước hoặc vùng loại trừ khung tên mới.

Kiểm chứng ngày 18/11: build core, ứng dụng và worker AnyCPU/x86 cô lập đạt. Bản mới đạt 91 kiểm tra tập trung, 377 kiểm tra lõi/native khung chung, 154 kiểm tra xếp đoạn, 11 kiểm tra mặt cắt bên phải và 439 kiểm tra trình bày native. Ca mặt cắt khác bề rộng giảm hai hàng còn một; hai đoạn kèm hai hàng mặt cắt giảm hai khung còn một khi cho phép bốn dòng, vẫn tách khi thiếu dòng hoặc chiều cao. Đã xem ảnh renderer WPF thật. Các số kiểm tra không phải số ca hình học độc lập và không chứng minh mức tăng tốc toàn lệnh.

Chia lại từ khung thứ ba giữ chính xác khung một và hai trên cả bản trước/sau. Kiểm tra giữ hệ số của mặt cắt phía sau vẫn lỗi giống bản trước; assertion bố cục AllType đã lưu cũng lỗi trên cả hai bản. Bộ Main UI đầy đủ chưa hoàn tất trong môi trường kiểm tra, chưa thử chèn/in DWG trong KSD. Chi tiết, runner và log đặt tại `D:\dinhdat_2027\Test\rcb-bound-packing-20261118\REPORT.md`; không coi toàn bộ các bộ trên đã đạt.

## Xuất bản full hoặc bản đã sắp xếp từ Main — 16/11/2026

- Nhánh full dùng bản gốc kể cả khi dầm đã được xếp vào khung. Nhánh bản đã sắp xếp dùng toàn bộ snapshot đã nhận của một tầng hoặc các tầng có khung theo thứ tự dự án. Dầm nguyên đã đặt vào khung thuộc snapshot như các đoạn dầm.
- Payload xuất khung giữ khung, mặt đứng và mặt cắt đã bố trí, gồm cả khung chung. Dùng lại dữ liệu native và các độ dịch trong snapshot. Tập dầm CTK lấy theo các dầm thực sự có trong bản bố trí.
- Mẫu khung tên nhận từ DWG hoặc KSD dùng góc dưới trái khung ngoài làm gốc block. Với bản đã sắp xếp, mỗi vùng khung trong snapshot sinh một tham chiếu. Vị trí căn theo không gian vẽ đã chọn, tỷ lệ lấy từ khổ giấy, tỷ lệ bản vẽ và hệ số của tờ. Khi xuất, Block dùng chung một định nghĩa nhúng theo nội dung mẫu. XREF dùng chung một định nghĩa theo đường dẫn của DWG khung tên. Khi cần một DWG độc lập, người dùng chọn đường dẫn lưu. Dự án ghi nhớ file cho đúng định nghĩa mẫu và các tờ dùng chung file đó. Khung chọn từ một XREF trong KSD giữ phép đặt và vùng cắt của tham chiếu nguồn.
- Thiết lập khung tên có tên bản vẽ chung và số bắt đầu nguyên dương, lưu theo dự án. Số liên tục theo thứ tự tầng và các khung của snapshot đầy đủ; lọc dầm, xem riêng hoặc xuất một tầng không đánh số lại từ đầu.
- Khi có khung tên, vùng xếp dầm cơ sở lấy từ kích thước vùng chọn trên giấy nhân tỷ lệ khung và scale_for_plan. B/H nhập tay của ứng dụng được giữ nguyên; cửa sổ thiết lập chỉ đọc kích thước suy ra của dự án. Hệ số riêng từng khung tiếp tục dùng pipeline đã có.
- Hoàn thành khung tên chuẩn bị bản chia mới trên bản sao cho các tầng bị đổi kích thước cơ sở; dùng lại cache, worker và Progress. Chỉ nhận mẫu và tất cả bố cục khi mọi tầng hợp lệ, kiểm tra chữ và phạm vi số đầy đủ. Lỗi giữ mẫu/bố cục đã nhận.
- Preview Main và payload CAD dùng chung điểm chèn, tỷ lệ và nội dung chữ từng tờ. Không gắn thêm hình vào Guides của snapshot. Cache primitive khung tên chỉ dựng lại khi đổi dữ liệu/theme, không đổi khi pan/zoom.
- Các chữ tên/số cũ chỉ được bỏ trong mẫu sao chép theo vùng hoặc tag đã chọn; giữ phần còn lại của mẫu và DWG nguồn. Block dùng lại định nghĩa theo mẫu và cấu hình vùng thay chữ, tên/số từng tờ đặt riêng. XREF cần thay chữ dùng mẫu DWG riêng. Khi chưa gán trường, cặp tag TBV và SH_UTC trên cùng block được nhận diện theo chính ATTRIB trong DWG, kể cả khi hai giá trị trống. Chữ Fit/Aligned dùng trung điểm của hai điểm căn và đo lại chiều rộng theo nội dung mới. Với XREF, chữ tên/số nằm trên layer chữ của bản vẽ đích. Nếu thiếu trường hoặc không xác định duy nhất vị trí ATT, yêu cầu hoàn tất hai ô trong trình chọn khung tên trước khi xuất.
- Với host chỉ có API CAD cơ bản, `Selection_Khung_Ten` dùng `Extract_Object(byWindow)` để nhận hình học; hủy trả Nothing và lỗi trả qua `msg_error`. `Create_Khung_Ten` dùng `Create_Block` trên bản sao primitive đã đưa về gốc khung, bỏ carrier block vì extract đã có hình con. Các tham chiếu từng tờ tiếp tục đi qua pipeline `Draw` hiện có, giữ điểm đặt, tỷ lệ và rollback. Nhánh này không yêu cầu sửa KSD hoặc interface dùng chung. Mẫu DWG nhúng và XREF vẫn dùng khả năng native riêng hiện có; không âm thầm đổi mẫu DWG gốc sang hình học khi host thiếu khả năng nhập.
- Adapter dùng một điểm chèn cho cả lô, đặt mép trên bên trái của cụm khung tầng đầu tại điểm chọn. Bản bố trí đã lỗi thời bị từ chối trong bước chuẩn bị.

## Chèn đúng bản Main — 03/11/2026

Luồng lịch sử theo ID dầm trước khi Main tách hai lựa chọn xuất, còn dùng để đối chiếu caller cũ.

- Chèn từ Main giữ bản nguyên tuyến của mọi dầm được chọn. Với dầm đã chia, chèn thêm các đoạn, mặt cắt và khung của kết quả đã nhận tại đúng vị trí trên Main. Dầm chưa chia chỉ có một bản nguyên tuyến. Thao tác chèn dùng kết quả chia hiện có.
- Dùng snapshot đang hiển thị nếu đủ các dầm chia được chọn; nếu không, dùng snapshot đã nhận của đúng tầng. Khi xuất một dầm, dịch cả cụm khung để mép trên ngang bản gốc và mép trái cụm cách mép phải bản gốc 5 mm trên giấy. Giữ thứ tự, khoảng cách giữa các khung, DIM native, tỷ lệ và kích thước khung. Khi xuất nhiều dầm, giữ tọa độ trên Main. Bản gốc và snapshot giữ nguyên.
- Snapshot chia lỗi thời phải báo lỗi trước khi hỏi điểm chèn. Không dựng/chia lại tại đầu nhận CAD; kiểm tra payload/tệp/phiên bản core rồi dùng adapter native hiện có. Các kiểm tra hình học/va chạm của pipeline nhận full/chia vẫn giữ; không thêm ngoại lệ va chạm để chèn.
- Progress bao phủ chuẩn bị/gửi/nhận/vẽ; ẩn ở bước chọn điểm. Chi tiết giao thức, giới hạn phiên và liên kết tại [thuật toán tìm/cập nhật](THUAT_TOAN_TIM_DAM_CAP_NHAT.md), bằng chứng tại [MAIN_NATIVE_EXPORT](<D:/dinhdat_2027/Test/RCB/kcs_rcb_core/Tests/MAIN_NATIVE_EXPORT.md>). Không sửa KSD/thư viện chung.

## Dầm full nhiều tỷ lệ trong khung — 10/11/2026

- Khi bố trí, Main thử xếp mặt đứng nguyên dầm và toàn bộ mặt cắt tương ứng theo tỷ lệ đang dùng. Nếu cụm vượt vùng sử dụng, Main chuyển sang luồng chia. Đổi tỷ lệ mặt đứng từ trong khung cũng chạy lại bước này. Nếu cả hai cách bố trí đều thất bại, Main giữ bản vẽ đã nhận.
- Mặt đứng nguồn dựng 1:1. Với khung 1:F và mẫu số mặt đứng E (mặc định 25), hình trong khung nhân F/E, DIM nhân E/F. Mặt cắt có giá trị S (mặc định F) nhân S/25, DIM nhân 25/S. Ghi chú và chữ DIM dùng chiều cao 2,5 × F mm trong Model.
- Hệ số kích thước khung giữ mẫu số in. Mẫu số mặt đứng dùng chung với dầm gốc. Tỷ lệ riêng của mặt cắt lưu theo khóa nhóm và khung chứa. Preview và dữ liệu chèn lấy cùng bản bố trí.
- [Kiểm tra Main](<D:/dinhdat_2027/Test/RCB/RCB_2026/Tests/BeamScaleMain.Tests.cs>) kiểm tra click và Enter, lưu/mở, giới hạn vừa khung, kích thước theo tỷ lệ in và DIM trong payload native. Ảnh kiểm tra lấy từ renderer WPF. Chưa đo bản in từ DWG trong KSD.

## Đổi tỷ lệ mặt đứng của dầm đã chia — 11/11/2026

- Các đoạn có cùng ID dầm dùng một mẫu số mặt đứng khi bố trí. Khi đổi tỷ lệ, bộ chia vẫn chọn điểm ngắt và nhận mặt cắt theo X nguồn 1:1. Sức chứa khung được quy ngược về tọa độ nguồn để tính điểm chia. Sau đó dùng quy tắc quy đổi hình, chữ và DIM của dầm full để đưa từng đoạn vào tọa độ khung.
- Main giữ tập mặt đứng theo ID dầm để Shift + click hoặc quét chọn có thể áp dụng một mẫu số tỷ lệ cho cả tập trong một lần Enter. Tập chọn dùng các mặt đứng của bản gốc hoặc của bản đã bố trí. Cả hai thao tác đều ghi `Model.DrawingScaleOverride` trên bản sao tầng và xóa `FramedElevationScale` cũ của các dầm được chỉnh. Main dựng lại bản gốc và chia lại theo thiết lập đã nhận bằng `Try_Resplit_Stored`, sau đó khôi phục vùng chọn ở bản vẽ vừa thao tác.
- Tỷ lệ mặt cắt ghi riêng theo khóa nhóm mặt cắt. Hệ số khung đổi kích thước vùng bố trí và giữ mẫu số in. Chỉ nhận tỷ lệ mới khi dựng và bố trí thành công.
- Khi Main chọn một mặt cắt, mọi mặt cắt trong vùng hiển thị của cùng khung được chọn chung, kể cả của nhiều dầm. Tỷ lệ mới chỉ áp dụng cho các bản mặt cắt trong khung được chọn. Bản lặp của cùng mặt cắt ở khung khác giữ tỷ lệ riêng.
- Lưu tỷ lệ theo dầm, thứ tự khung chứa mặt cắt của dầm và khóa mặt cắt. Giá trị theo khung ưu tiên hơn map tỷ lệ nguồn cũ. Dựng lại mặt cắt từ hình học 1:1 sau khi đã xác định bố trí khung, giữ tọa độ và tỷ lệ ở khung khác. Trong khung đích, xếp lại các mặt cắt trên hàng đã nhận và kiểm tra bounds, va chạm. Nếu vượt khung hoặc chồng lên hình khác thì giữ bản bố trí trước thao tác.

## Xếp nhiều dầm chung khung — 03/11/2026

Quy tắc mới ở mục này thay cách mỗi dầm một hàng khung riêng khi phạm vi chia có nhiều dầm. Một dầm riêng vẫn dùng cách xếp và giới hạn dòng hiện có. Không thay thuật toán tìm điểm cắt/native DIM.

1. Worker dựng/chia từng dầm độc lập; nhận kết quả theo đúng thứ tự danh sách tầng, không theo thứ tự worker hoàn tất.
2. Với **Ghép mặt đứng và mặt cắt**, mỗi đoạn và toàn bộ mặt cắt ngang tương ứng tạo một cụm nguyên vẹn. Mặt cắt nằm dưới đoạn, xếp trái sang phải; nhiều mặt cắt được xuống hàng khi cần, không thay tỷ lệ. Các đoạn cùng dầm có thể dùng chung hàng mặt cắt theo quy tắc bên dưới.
3. Xếp cụm từ trên xuống dưới, căn trái. Đo lại bounds thật của native + tên/nét ngắt sau bố trí; nới đúng 100 mm mỗi cạnh. Mặt cắt dùng SourceBounds đã đo và nới tại pipeline nguồn. Khoảng cách giữa các cụm/hàng bằng 5 × tỷ lệ dựng, lề tối thiểu bằng cạnh ô góc. Không xếp cụm cạnh nhau hoặc sắp theo kích thước.
4. Cụm kế tiếp vừa phần còn lại thì đặt tiếp, kể cả khi thuộc dầm khác. Khi kích thước hoặc hệ số khung khác nhau, thử dồn cụm vào khung đang xếp nếu cùng tỷ lệ in và vừa bề rộng, chiều cao sử dụng, lề và số dòng còn lại của khung đích. Tính mỗi mặt đứng và mỗi hàng mặt cắt là một dòng. Thiếu chỗ thì chuyển cả cụm sang khung mới. Giữ thứ tự các đoạn cùng dầm và chỉ tạo khung có nội dung.
   - Cập nhật 02/12/2026 (`Pack_Bounds_Ex_Plan_Rows_Ex_Accept_Compacted`): chỗ trống thu hồi sau khi dồn mặt cắt lên cạnh mặt đứng được dùng trước để hoàn tất dầm đang có trong khung, sau đó cho **trọn cụm** dầm kế tiếp (mọi mặt đứng và mặt cắt không dùng chung). Không nhận một phần dầm kế tiếp; không vừa thì giữ bố trí cũ. Dầm cùng khung chung nhóm đánh số mặt cắt. Kiểm chứng: 56 ca (7 tệp × tầng × Tại trục/Tự do × hai cách xếp × không gian SplitDrawing/khung tên), không vượt khung hay chồng hình; chỉ đổi ở tệp mẫu 10 dầm, Tầng 2, khung tên, Ghép mặt đứng và mặt cắt: DP1 vào chung khung D5 (6 → 5 khung). Log và harness: `D:\dinhdat_2027\Test\RCB\XepDamKeTiepVaoKhung-20261202`. Chưa xem trên giao diện Main hay DWG.
5. Sau xếp, căn tên các đoạn trong cùng khung theo một trục dọc; sao chép riêng annotations, giữ Y/nội dung/font/cỡ chữ. Đo lại bounds native và kiểm tra toàn bộ cụm–cụm/cụm–mặt cắt/vừa khung trước khi nhận.
6. Cụm không vừa cả khung trống hoặc thiếu mặt cắt liên kết thì báo msg_error, không giảm chữ, bỏ DIM/mặt cắt hoặc nhận kết quả dở. Hình học, cấu tạo thép và số đo vật lý không đổi; thao tác bố trí chỉ dịch các wrapper.

- Bước dồn giữ hệ số và tỷ lệ in của khung đích. Kiểm tra lại lề sau căn tên và áp dụng tỷ lệ mặt cắt riêng theo khung. Nếu kết quả thử vượt lề, va chạm hoặc làm thay đổi tỷ lệ của một bản mặt cắt, dùng bố trí trước bước dồn.

### Dữ liệu và caller

- BeamLayouts giữ bản chụp vùng nguồn theo dầm; PlanningSettings giữ cách tìm điểm chia trước khi đổi cách đặt cụm. PackedBeamLayouts chứa Offset xuất theo dầm; Parts/Sections/Regions/Guides của kết quả là bố trí chung đã nhận. Main và Create_Drawing cùng dùng bố trí này.
- SharedFrames lưu một khung và tập khóa nguồn (BeamId, RegionIndex). Get_Space_Regions trả mỗi khung một lần; khóa âm chỉ dùng cho tương tác khung chung, không ghi làm khóa cấu hình dự án. Nhãn, click, quét/Shift và highlight sử dụng cùng danh sách này.
- Đổi hệ số khung chung mở rộng sang tất cả thành viên trước khi chia lại từng dầm một lần. Chỉ commit khi toàn bộ hợp lệ; lưu SplitSpaceFactors cho mọi dầm có thay đổi, kể cả dầm không phải đại diện của khung. Giữ zoom/pan. Hệ số legacy SplitSpaceScales của vùng nhiều đoạn được chuyển sang các vùng nguồn tương ứng trước khi chia lại; không ghi đè tệp dự án khi render.
- Mỗi khung chỉ xuất một đường bao; metadata sở hữu gắn dầm đầu tiên trong khung, primitive từng dầm giữ chủ và gốc renderer riêng. Dữ liệu xuất được kiểm tra ở payload native; chưa chứng nhận cập nhật/hiển thị DWG trực tiếp trong KSD.
- Pool worker, cache nguồn, pipeline DIM/ghi chú và Progress hiện có được giữ. Bước ghép chung chạy sau worker và trước điểm nhận kết quả. Không bố trí riêng tại View hoặc KSD.

Kiểm chứng và giới hạn: [SHARED_FRAME_LAYOUT](<D:/dinhdat_2027/Test/RCB/kcs_rcb_core/Tests/SHARED_FRAME_LAYOUT.md>).

### Mặt đứng trước, mặt cắt sau

- Xếp theo thứ tự dầm trong phạm vi đang vẽ. Với mỗi dầm, xếp hết các đoạn mặt đứng rồi đến mặt cắt ngang của chính dầm đó trước khi sang dầm tiếp theo. Một khung có thể dùng hết số dòng cho mặt đứng.
- Một mặt cắt chỉ xuất hiện một lần trong cả lượt xếp của dầm. Sau mặt đứng cuối của dầm, thử đặt mặt cắt vào dòng còn trống của khung hiện tại trước khi mở khung tiếp theo. Mỗi dòng mặt cắt dùng bề rộng thực, lề và khoảng cách của khung đích.
- Khi mở bản lưu dùng thứ tự cũ, xếp lại từ các đoạn và mặt cắt đã lưu. Giữ vị trí cắt, tỷ lệ, DIM native và dữ liệu nguồn.

## Xếp các đoạn cùng dầm vào khung còn chỗ

### Xếp mặt cắt cùng dòng với mặt đứng nguyên dầm

- Khi chọn cách xếp này, đặt mặt đứng nguyên dầm ở đầu dòng, rồi thử các mặt cắt theo thứ tự bên phải. Dùng kích thước thực có chữ, DIM, lề và khoảng hở. Chiều cao dòng lấy theo hình cao nhất. Mặt cắt còn lại xếp từ mép trái dòng kế tiếp, hoặc sang khung mới nếu hết chỗ.
- Dầm phải chia dùng thứ tự mặt đứng rồi mặt cắt theo từng dầm. Số hiệu mặt cắt được cấp theo thứ tự bố trí trong khung, dùng chung cho ký hiệu trên mặt đứng và nhãn dưới hình. Khi mặt cắt và ký hiệu nằm khác khung, giữ số của nhóm trên cả hai khung. Nhãn mặt cắt chỉ ghi số hiệu và tỷ lệ riêng nếu có.

### Số dòng tự động theo khung

- Thiết lập chia dầm nhận cách chia, kích thước khung và cách sắp xếp. Khi chạy lệnh chia, cả ba cách xếp dùng kích thước thực của dòng, lề và khoảng hở để xác định sức chứa riêng cho từng khung.
- Trong cách ghép, xét cả hàng mặt cắt tương ứng trước khi nhận thêm mặt đứng. Trong cách xếp cùng dòng, chiều cao dòng lấy theo hình cao nhất. Mặt cắt xuống dưới chiếm chiều cao của dòng kế tiếp.
- Main và luồng dựng bản xuất từ thiết lập dùng sức chứa hình học kể cả khi cấu hình cũ có lưu `MaxRows`. API lõi và bản bố trí đã lưu vẫn đọc được giá trị cũ. Xuất bản đã sắp xếp lấy kết quả Main đã nhận.

- Với cách Ghép mặt đứng và mặt cắt, áp dụng cùng bước xếp cho cả Tại trục định vị và Tự do. Thử lần lượt các đoạn tiếp theo của cùng dầm, căn trái theo khung đang xếp. Dùng kích thước và hệ số của khung đích, kể cả khi đoạn kế tiếp thuộc vùng nguồn có hệ số khác.
- Đo chiều cao thực của từng đoạn gồm chữ và DIM, cộng lề và khoảng hở. Trong cùng khung, mỗi nhóm mặt cắt ngang của dầm xuất hiện một lần ở các hàng cuối cụm. Tính bề rộng hàng theo bề rộng thực của từng mặt cắt. Chỉ nhận đoạn tiếp theo khi vừa cả hai chiều và còn đủ số dòng. Hai mặt đứng và một hàng mặt cắt cần tối thiểu ba dòng; hai mặt đứng và hai hàng mặt cắt cần tối thiểu bốn dòng.
- Khung không còn nội dung không xuất hiện trong bố trí hoặc payload CAD. Giữ điểm cắt và primitive đã dựng ở bước ghép khung chung. Khi lọc một dầm đã ghép từ bố trí toàn tầng, giữ vị trí đã nhận và khóa khung để chọn lại.

## Đổi scale khung và tự chia lại phần sau — 03/11/2026

- Chọn nhiều bằng quét/Shift trên Main lưu tập khóa `(BeamId, RegionIndex)`, không dùng bounds làm định danh. `Try_Scale_Spaces` nhận các khóa ban đầu, kiểm tra hết rồi gán hệ số chung cho mọi khóa trên map tạm trước khi chia từng dầm đúng một lần từ chỉ số nhỏ nhất đã chọn. Trước vùng đó giữ nguyên; vùng không chọn sau đó giữ hệ số riêng. Chỉ nhận/commit sau khi tất cả dầm hợp lệ; lỗi dầm sau không công bố kết quả dầm trước.
- Với khung chung, giữ nguyên vị trí, đường bao, mặt đứng và mặt cắt của các khung đứng trước khung được chọn sớm nhất. Phần xếp lại bắt đầu tại mép trái của khung được chọn. Các hàng mặt cắt tuần tự ở phía sau giữ hệ số khung đã nhận, kể cả khi khung chỉ có mặt cắt.
- Khi chỉnh một phần khung, sau chia lại chỉ làm sáng các khóa còn hiện và giữ hệ số của khóa chưa có vùng. Hệ số khác nhau để ô nhập trống. Hủy quét bằng Escape, mất capture hoặc chuyển pan chỉ xóa tương tác. Báo cáo [MULTI_SPACE_SELECTION](<D:/dinhdat_2027/Test/RCB/kcs_rcb_core/Tests/MULTI_SPACE_SELECTION.md>) ghi nhận 457 kiểm tra lõi và 137 kiểm tra Main, chưa thử DWG native.
- Chọn toàn bộ khung trong chế độ xem rồi nhập ×1 sẽ xóa mọi hệ số cũ của các dầm đang xem, gồm vùng đang ẩn. Chia lại từ đầu từng dầm và chỉ nhận khi mọi khung trong phạm vi đó đều ×1. Làm sáng toàn bộ khung kết quả sau khi nhận. Khi xem một dầm, hệ số đã lưu của các dầm ngoài phạm vi được giữ.

- Cập nhật cách nhập: ô của bản chia là **Hệ số scale khung**, nhận số dương `1`, `1.1`, `1.2` (cả dấu chấm/phẩy). Kích thước vùng = B/H khung 1:1 × tỷ lệ triển khai × hệ số tuyệt đối, không nhân dồn. Ví dụ 297 × 210, tỷ lệ 25, hệ số 1.1 tạo vùng 8167,5 × 5775 mm. Tỷ lệ hình dầm/chữ/DIM không đổi; ô bản gốc vẫn nhập mẫu số nguyên.
- `SplitSpaceFactors` lưu hệ số Decimal theo chỉ số khung, giữ nguyên 1.1 khi tỷ lệ triển khai đổi. `SplitSpaceScales` chỉ còn đọc tương thích mẫu số hiệu lực cũ; khóa hệ số mới ưu tiên khi cùng tồn tại. Sau thao tác hợp lệ Main chuyển các khóa sang hệ số và xóa map mẫu số cũ trên dầm đã chỉnh. Runtime `SpaceScales` giữ mẫu số hiệu lực Decimal = tỷ lệ triển khai × hệ số, dùng adapter `Try_Scale_Space` vào cùng lõi chia lại; không làm tròn 27.5 thành 28.
- Bổ sung kiểm chứng hệ số: core/app/ODA build Debug đạt; 360 kiểm tra lõi và 119 kiểm tra Main đạt, gồm 1.1/1,2, kích thước tuyệt đối, JSON cũ/mới, đổi tỷ lệ triển khai 25 → 30, rollback và payload CAD. Đã xem ảnh WPF `kcs_rcb_app/Tests/artifacts/beam-scale-main/main-frame-factor-1.1.png`; chưa thử DWG/KSD trực tiếp. Các số đo bên dưới là lịch sử trước bước đổi cách nhập.

- Khi xác nhận scale của không gian K, tự chia/xếp lại từ nội dung bắt đầu tại K đến hết dầm. Các vùng trước K giữ nguyên điểm chia, primitive, vị trí và kích thước; chỉ K đổi scale, vùng sau giữ scale riêng theo chỉ số. Số vùng, điểm ngắt và nội dung thuộc các vùng sau có thể thay đổi; vùng mới dùng scale gốc nếu chưa có override.
- Khi đổi hệ số và cụm dầm full vượt vùng sử dụng mới, bộ chia dùng lại bản vẽ nguồn để chia dầm và xếp mặt cắt. Mỗi nhóm mặt cắt kế thừa tỷ lệ đang dùng trong khung full khi chuyển sang các đoạn mới. Chỉ nhận hệ số và bố trí khi toàn bộ kết quả hợp lệ.
- Dựng nguồn một lần bằng pipeline chung, dùng lại bộ chia tại trục/tự do, tạo đoạn, bố trí mặt cắt và kiểm tra native. Không scale thép/chữ/DIM hoặc đổi tỷ lệ nội dung. Main chạy trong Progress, chỉ nhận kết quả đầy đủ; lỗi giữ dữ liệu và bản chia đã nhận.
- Giữ góc trái trên của khung chọn. Các khung sau xếp tiếp sang phải theo bề rộng riêng; sắp lại hàng dầm theo bounds thực. `SourceContext` chụp độc lập đầu vào, chỉ thuộc phiên và không ghi vào JSON dự án. Giữ cả khóa hệ số chưa có vùng tương ứng. Dựng lại/xuất CAD áp dụng đủ map từ override đầu tiên, không dựng lại nguồn cho từng khóa.
- Thay thế hành vi ngày 02/11 chỉ xếp lại nội dung trong một khung. Kiểm chứng: 300 kiểm tra chia lại với hai phương pháp × hai cách xếp (gồm giữ scale chưa có vùng tương ứng), 108 kiểm tra Main (Enter/chọn vùng/lưu/rollback), 309 kiểm tra chia trục/tự do và 193 kiểm tra trình bày đạt. Đã xem ảnh WPF tại `Tests/artifacts/space-scale`; chưa kiểm chứng DWG/KSD trực tiếp.

## Lịch sử tỷ lệ khung chứa riêng — 02/11/2026

- Người dùng chốt: không chọn/đổi tỷ lệ nội dung từng đoạn dầm hoặc mặt cắt ở bản chia; chọn cả không gian vẽ và đổi riêng khung đang chọn. 1:25 → 1:50 làm khung rộng/cao gấp đôi; giữ tỷ lệ nội dung, chữ, DIM và dữ liệu đo. Bản gốc giữ cách chọn/đổi tỷ lệ hiện có.
- `SplitSettings.SpaceScale` là mẫu số khung chứa trước quy đổi sang tỷ lệ dựng hình, chỉ dùng trong phiên dựng. `SplitBeamLayout.SpaceScales` ghi tỷ lệ đã nhận của từng vùng; `cSTR_Beam.SplitSpaceScales` lưu override theo chỉ số vùng cục bộ từ 0 trong JSON dự án. Không dùng K cũ hoặc ghi override vào `DrawingScaleOverride`/`SectionDrawingScaleOverride`.
- Lõi `Try_Resize_Space` dựng thử trên wrapper/bản sao ghi chú: B/H mới = B/H hiện tại × mẫu số mới / mẫu số đã nhận. Dùng lại thuật toán đặt đoạn, đặt nhóm mặt cắt và kiểm tra bounds hiện có; giữ native drawing, giá trị DIM, clip, số vùng và nội dung sở hữu từng vùng. Không tự cắt lại đoạn; khung không đủ rộng/cao/số dòng trả lỗi qua `msg_error`, không spill sang vùng khác hoặc nhận bản dở.
- Giữ góc trái trên của khung chọn; các khung sau dịch ngang bằng chênh lệch bề rộng để giữ khoảng cách cũ, không đổi kích thước. Giữ primitive nguồn, chỉ đổi Offset/bounds trình bày. Tính lại guides và sắp hàng theo bounds mới để tránh chồng giữa các dầm. Trở về mẫu số gốc xóa đúng override. Các chỉ số không còn tồn tại sau sửa/chia lại không được áp dụng, nhưng render không xóa dữ liệu nguồn.
- Main cache vùng chọn theo toàn khung, gồm cả vùng trống; đoạn/mặt cắt trong khung không có ô tỷ lệ nội dung riêng. Nhãn bản chia là `KHÔNG GIAN VẼ`, nhãn bản gốc vẫn giữ. Dùng cùng cache/đo vector và quy tắc tránh cạnh khung hiện có. Tệp dự án, dựng lại và xuất CAD cùng áp dụng override; không sửa KSD hoặc thư viện dùng chung.
- Kiểm chứng: core/app/ODA build Debug đạt; lõi 71, Main 112, nhãn WPF 9.380, trục/tự do 309, DIM/bố trí 193 và phương pháp chia 15 đạt. Đã xem ảnh Main WPF thật tại `kcs_rcb_app/Tests/artifacts/beam-scale-main/main-beam-scale.png`. Payload xuất giữ tỷ lệ DIM 25 sau đổi khung 40/60; chưa thử DWG native.
- Bộ tổng cũ được ghi rõ phương pháp Tự do thay vì dựa vào default nay là Tại trục; kiểm tra kích thước khung theo B × Scale thực, chiều cao theo bounds thực và phân biệt preview native với vùng bê tông phụ không xuất CAD. Bộ này vẫn dừng ở ca `Part annotations render outside source clip with the same translation`; chưa xác nhận các ca sau điểm đó.

## Chốt bề dày nét cốt thép — 31/10/2026

- Thép dọc: 0,5 mm.
- Thép đai: 0,2 mm.
- Đã triển khai trong clsRCB_Theme.Create_Drawing_Preview của kcs_rcb_app: thay mức tăng nét preview cũ 1/0,5 mm bằng 0,5/0,2 mm cho cả Light, Revit và Dark. Main/đoạn chia và các viewport qua palette app dùng chung quy tắc. Chỉ thay hệ số nét trên bản sao hiển thị; hình học, đường kính thép và dữ liệu CAD nguồn giữ nguyên. Không sửa KSD hoặc thư viện chung.
- Kiểm chứng phiên bản 0,5/0,2 mm: build Debug kcs_rcb_app đạt, Run-RevitPaletteTests.ps1 đạt 85 kiểm tra, gồm đo bề dày pen từ DrawingVisual thật tại 1:25 cho từng nhóm layer và nét gán riêng ở cả ba palette, cùng kiểm tra dữ liệu nguồn không đổi. Chỉ xác nhận preview WPF, không kiểm chứng DWG native. Build còn cảnh báo thư viện/reference có sẵn.

Ngày tổng hợp: 29/10/2026.

Trạng thái: **đã triển khai trên DrawingVisual trong MainWindow**, gồm bố trí mới đã duyệt: giữ dầm gốc nguyên vị trí, đặt các vùng chia của từng dầm cùng hàng bên phải. Các nội dung sâu chưa chốt được giữ riêng để xử lý sau; không coi là đã hoàn thiện.

## Chân DIM lớp dưới bám đáy gối — 31/10/2026, đã triển khai trong core

Mốc này mô tả quy tắc giữ chân riêng theo đáy từng gối. Từ 06/11/2026, dầm gốc dùng [mốc đáy thấp nhất chung](#chân-dim-dưới-của-dầm-gốc-theo-đáy-thấp-nhất). Nguồn chia và đoạn chia giữ quy tắc cục bộ bên dưới.

- DIM bề rộng gối lấy Y từ đáy vùng hình học thực của từng gối, không dùng cao độ giả chung `minimumY - 10 × scale`. Giữ X và số đo 150–150; gối khác cao độ có điểm đo riêng. Vị trí hàng DIM vẫn nằm dưới toàn bộ gối/ghi chú. Vùng đai và DIM trục dùng mặt phẳng chiếu đáy gối; không thay chiều dài, hệ số đo hoặc chuỗi giá trị.
- Khoảng hở đầu nét gióng dưới lấy từ cùng DIM style hiện có của lớp trên, theo tỷ lệ dựng: `Get_DimStyle(scale)`. Không thêm trị số khoảng hở riêng, không dịch điểm đo để giả khoảng hở và không bung DIM thành LINE/TEXT. Chưa đọc/đổi DIMEXO trong DWG; không kết luận đây là nguyên nhân đã xác minh của ảnh người dùng gửi.
- `clsRCB_DimensionLayout.Set_Origin_Y` giữ cao độ hàng khi đặt gốc đo thực; `Move_Rows` chỉ đổi `dim_foot` và dịch ghi chú sở hữu. Đo phần hàng cần bố trí qua renderer DIM chung, gồm đường đo/dấu đầu/chữ và ghi chú; không lấy chiều dài chân gióng làm lý do đẩy hàng xuống. Kiểm tra va chạm cuối vẫn dùng đầy đủ cả chân DIM.
- Với đoạn chia, giữ điểm đo riêng của DIM gối; chiếu DIM đai/trục theo đáy gối có trong đoạn. Nếu không có DIM gối, lấy hình cột thực; đoạn giữa nhịp không có cột dùng đáy hình dầm. Chỉ dịch hàng, không kéo gốc đo theo hàng khi thu gọn hoặc tách tầng. Tiếp xúc giữa các DIM ngang tại cùng trạm X được giữ theo quy tắc chân chung, kể cả gốc khác Y; ngoại lệ không áp dụng cho chữ.
- Giữ giá trị toàn phần khi cắt, kể cả 1250 mm chỉ còn thấy 1100 mm. Giữ nguyên số lượng/đường kính/bước đai, style, tỷ lệ và hệ số đo. Nếu mảnh quá ngắn khiến ghi chú giao chân đo mà không bố trí được, trả lỗi `msg_error` với va chạm cuối, không dịch sai gốc đo hoặc nhận đầu ra dở. Nguồn model và bản gốc không đổi cả khi thành công lẫn thất bại.
- Kiểm chứng: 967 kiểm tra riêng điểm đo/hàng/giá trị/style đạt, gồm tỷ lệ 20/25/30, B300/Dx150, H500/H1200, cao độ 0/-700, dầm móng theo quy tắc đáy ngang hiện có, ẩn DIM gối, đoạn không chứa gối và vùng đai 1250. Hồi quy 405 trục, 193 DIM/bố trí, 1.129 chia/bố trí/render và 113 polyline thép đạt. H140 hiện vừa 2250 mm chiều cao hữu dụng sau khi chỉ dịch hàng; H130 vẫn bị từ chối, không đổi tỷ lệ hoặc bỏ qua phần chiếm chỗ.
- Đã xem ảnh WPF thật tại `Tests/artifacts/dimension-origin/dim-original-split-standard-1-20.png` và `dim-original-split-mixed-1-25.png` (trái bản gốc, phải đoạn chia). WPF không đọc khoảng hở native của DIM style nên ảnh chỉ kiểm chứng vị trí/hình học/bố trí; chưa xác nhận khe hở nét gióng trên DWG thật. Core/RCB/ODA build Debug đạt; không sửa thư viện chung/KSD hoặc thay DLL trong KSD. Bản vẽ đã chèn không tự đổi.

## Vòng tên trục và đuôi trục — 31/10/2026, đã triển khai trong core

- Theo ảnh mẫu người dùng gửi (`codex-clipboard-c36cc18a-002b-4e11-8e5e-616b6d5306ab.png`), vòng tên trục nằm gần ngay dưới DIM cuối. Đường trục đi qua hàng DIM, có đoạn đuôi ngắn hướng về vòng rồi dừng trước mép ngoài vòng, chừa khe hở nhỏ; không chạm vòng hoặc đi vào chữ.
- Giữ đồng tâm theo X giữa đường trục, vòng và tên; giữ nội dung tên trục, bán kính vòng, font, tỷ lệ, Z và đầu trên đường trục. Không thêm ô thiết lập hoặc thay dữ liệu đo.
- `clsRCB_AxisLayout.Try_Place` là lõi duy nhất cho bản gốc (`RCB_Render_Ex_Axis_Ex_Place_Bottom_Names`) và đoạn chia (`Try_Create_Ex_Place_Axes`). Đo nét/glyph thực của toàn bộ DIM, gồm đường, chân, dấu đầu, chữ và ghi chú bằng renderer hiện có; đặt vòng dưới phần chiếm chỗ thấp nhất, thay khoảng chừa cũ bằng khe tối thiểu 0,1 mm trên giấy nhân tỷ lệ. Ghi chú nhô xuống được tính vào vùng cần tránh.
- Đo lại vòng/chữ sau khi dịch; đặt đầu dưới đường trục phía ngoài nét vòng và cộng bề dày nét theo đúng pen của renderer. Không gán đầu trục vào tâm vòng; không sửa kiểu nét hoặc thêm đầu móc. Giữ định danh trước metadata dầm, cả dạng có tiền tố tầng. Trục nguồn được sao chép, chỉ nhận kết quả sau kiểm tra các vòng/tên độc lập và đường trục với vòng/chữ. Không bố trí được thì trả `msg_error` và không trả đầu ra dở.
- Bố trí lại không cộng dồn; bỏ qua sai số contour WPF dưới 0,001 mm. Giữ thứ tự primitive và metadata; DIM và model đầu vào không đổi. Sau bước ghép/căn vùng tiếp tục kiểm tra theo luồng bố trí hiện có.
- Kiểm chứng: 405 kiểm tra riêng, 193 DIM/bố trí chiều cao, 1.101 chia/bố trí/render và 113 polyline thép đạt. Có tên `5`/`a1`, tỷ lệ 20/25/30, B300/H500/H1200, dầm móng, hai hướng đường trục, đầu trên/Z/metadata, bố trí lặp và lỗi giao vòng không làm đổi nguồn. Khoảng trống giảm làm ca H147 trước đây tràn nay vừa; H140 vẫn bị từ chối khi không đủ nội dung thật, không đổi tỷ lệ để đạt kiểm tra.
- Đã xem ảnh renderer WPF thật: `Tests/artifacts/axis-layout/axis-a1-detail.png`, `axis-original-native-detail.png` và `axis-split-native-detail.png`. Core/RCB/ODA build Debug đạt; không sửa thư viện chung hoặc KSD, không thay DLL KSD, chưa kiểm chứng DWG native. Bản vẽ đã chèn không tự đổi; lần dựng/xuất dùng core mới mới áp dụng hình học này.

## DIM thật và chiều cao riêng từng đoạn — 30/10/2026

- Nguồn chia lấy đối tượng nghiệp vụ của bản vẽ. Mỗi đoạn giữ `NativeDrawing`; `Source` là preview dựng từ chính nội dung đã bố trí đó. Main và xuất KSD dùng cùng kết quả bố trí.
- DIM giao biên chia có DIM thật trên từng đoạn liên quan. Adapter cắt đường đo trình bày theo lát X và giữ `text_string` bằng giá trị gốc trước khi cắt; không đo lại theo chiều dài phần đang thấy. DIM liên tục chuyển thành DIM đơn theo từng khoảng gốc, giữ style, tỷ lệ và metadata. Bản dầm gốc và DIM mặt cắt cũng giữ kiểu DIM khi xuất; không dùng preview đã bung DIM làm dữ liệu xuất.
- Với DIM vùng đai, nhận diện theo vùng đo gốc rồi sao chép trọn cụm vòng số hiệu và chữ. Khi đường DIM bị kẹp tại biên chia, căn giữa cụm theo phần DIM nhìn thấy. Nếu cụm bị nhô ở biên và chiều rộng đoạn đủ chứa, dịch X tối thiểu vào trong biên hình. Thực hiện trước khi đo bound của đoạn để xếp khung. Vùng 1810 bị chia vẫn ghi **1810**, **⑤**, **10Ø8A200** ở cả hai phía.
- Khi hoạch định điểm chia, dự phòng bề rộng glyph giá trị DIM cộng dấu đầu/khoảng chữ; tránh mẩu DIM quá ngắn sát điểm đo làm chữ xuyên trục. Bổ sung ứng viên tại đầu DIM và biên khoảng chừa, vẫn chọn gần vị trí dự kiến nhất và kiểm tra thép vật lý tối thiểu 200 mm như trước. Không thay giá trị đo để vượt kiểm tra.
- Sau cắt hình cố định/ghi chú, đưa dải DIM dưới lên theo bounds render thực của phần hàng tại chính đoạn; giữ tương quan các hàng từ DIM gần hình đến DIM tổng, giữ gốc đo bám hình học và chỉ đổi `dim_foot`. Khoảng chừa đến hình/ghi chú dùng `Max(Get_TextHeight, Get_DimSpace)` theo tỷ lệ hiện hành. Không giữ khoảng trống theo phần dầm sâu ở đoạn khác. Nếu chữ giá trị gốc trên đoạn ngắn giao DIM khác, tách hàng DIM/cụm ghi chú sở hữu sang tầng ngoài; không giảm chữ, dịch gốc đo hoặc đổi giá trị.
- Đặt vòng/tên trục dưới theo nội dung đã bố trí; chỉ rút đầu dưới đường trục, giữ X và đầu trên. Tên `(Đoạn i/n)` đặt dưới nội dung. Đo lại bounds gồm tên/nét ngắt rồi nới **100 mm mỗi cạnh đúng một lần**; sau đó xếp mặt cắt và làm đều khung trong cùng vùng. Giữ B/H bên ngoài, tỷ lệ và bản gốc.
- Kiểm tra nét/glyph bằng renderer chung, giữ DIM cha riêng cho primitive. DIM kề nhau được chung chân/dấu đầu tại đúng đầu đường DIM; DIM nhiều tầng đo cùng điểm được tiếp xúc tại đầu hàng DIM với chân đo chung. Các ngoại lệ này chỉ áp dụng cho nét tại trạm đo, không áp dụng cho chữ. Kiểm tra lại sau căn tên vào khung đã làm đều. Vượt vùng hoặc không tìm được bố cục hợp lệ thì trả lỗi qua `msg_error`, không nhận bản dựng dở; không xuất riêng bản gốc như thành công nếu toàn bộ dầm chia đều lỗi.
- Ca hồi quy và ảnh renderer thật nằm tại `Tests/SplitPresentation.Tests.cs` và `Tests/artifacts/split-presentation/split-height-native-dim.png`, cùng các bộ kiểm tra chia/xuất liên quan. Kiểm tra contract xuất không thay thế thử tương tác DIM trong KSD trên bản vẽ DWG thật.
- Kiểm chứng: core/RCB/ODA build Debug thành công; **193** kiểm tra DIM/ghi chú/chiều cao, **1.100** kiểm tra chia/bố trí/render và **1.125** kiểm tra xuất/liên kết đạt. Đã xem ảnh DrawingVisual thật ở tỷ lệ 25; ca dữ liệu bao phủ tỷ lệ 20/25/30, phần sâu 1.200/1.700/1.800 mm, DIM liên tục/nghiêng, va chạm chữ, giá trị và tọa độ nguồn. Cảnh báo dependency/import kế thừa vẫn còn; chưa thử DIM native trong KSD.

## Hệ số khung riêng theo dầm — đã triển khai

- Bỏ cột cao độ khỏi danh sách Main; nhãn thông tin tại góc trái phía trên DrawingVisual ghi rõ cao độ dầm đang chọn.
- Sau khi bấm Chia dầm, cột K.khung xuất hiện với TextBox riêng từng dầm; mặc định 1 khi tệp chưa có thiết lập. Giữ nguyên lệnh Chia dầm hiện có, không thêm hộp thoại, nút chỉnh khung hoặc quy trình Hoàn thành/Hủy riêng.
- Gõ số chỉ tạo bản nháp. Bấm Chia dầm lần tiếp theo mới kiểm tra số dương, nhận hệ số và lưu. Chấp nhận dấu chấm hoặc phẩy thập phân; lỗi nhập/dựng/lưu giữ nguyên hệ số đã nhận và bản vẽ trước đó. Ô được khôi phục theo dầm khi cuộn/ảo hóa bảng; cấu kiện chỉ có mặt cắt RBS không nhập hệ số chia.
- B/H thực của riêng dầm bằng B/H chung nhân K; hệ số là giá trị tuyệt đối so với thiết lập chung, không nhân dồn qua mỗi lần bấm. Chữ, DIM, hình dầm/mặt cắt, tỷ lệ dựng và cạnh ô góc không scale theo K.
- SplitFrameScale lưu trên cSTR_Beam trong JSON dự án/phiên gần nhất qua cơ chế lưu có sẵn. Không tạo tệp cấu hình riêng hay đổi B/H chung. Tệp cũ thiếu trường dùng 1; hệ số không dương bị từ chối khi kiểm tra dự án.
- SplitBeamLayout giữ bản chụp kết quả mỗi dầm trong phiên. Chia lại chỉ dựng các dầm trong phạm vi có K hoặc thiết lập khung thay đổi; dầm ngoài phạm vi và dầm không đổi giữ nguyên primitive, phần chia, mặt cắt, khung và tọa độ. Các wrapper tổng hợp có thể đổi chỉ số vùng khi ghép, không sửa bản chụp đã nhận.
- Dầm được chia lại giữ góc bắt đầu hàng vùng đã nhận; chỉ chia lại điểm cắt/số đoạn và bố trí hình dọc/mặt cắt của chính dầm đó. Không tự dịch các dầm khác để tránh chồng lấn khi khung mới lớn lên; chưa có chức năng tự tránh chồng lấn giữa các hàng dầm.
- Đổi lựa chọn trong danh sách khi đang xem kết quả chia không xóa kết quả chia. Đổi Toàn tầng/Dầm đang chọn chỉ lọc phần hiển thị từ bản chụp; bấm chia áp dụng đúng phạm vi. Mở rộng phạm vi bổ sung dầm chưa chia mà giữ bản chụp dầm đã có.
- Kết quả hình học đã chia được lưu theo mặt bằng khi lưu JSON dự án. Khôi phục dùng dữ liệu native đã ghi, gồm khung chung, vị trí các đoạn và mặt cắt, hệ số khung và tỷ lệ nội dung. Nguồn model/tên/số lượng thay đổi làm hết hiệu lực bản chụp. Tệp cũ chỉ có hệ số khung dùng các giá trị đó ở lần chia tiếp theo.

## 1. Phạm vi

- Cập nhật 26/11/2026: nút Chia dầm trên Main duyệt tất cả tầng có dầm theo thứ tự dự án. Mỗi tầng chạy pipeline chia/xếp riêng và lưu kết quả trong tầng sở hữu; không gộp hình hoặc mặt cắt qua tầng. Toàn tầng/Dầm đang chọn chỉ lọc phần hiển thị. Tầng trống được bỏ qua.
- Đầu vào là bản vẽ dầm đã dựng; không thiết kế lại dầm hoặc cốt thép.
- Code chia **phần hình dọc**, gồm tên dầm, kích thước và ghi chú; sau đó chèn các mặt cắt tương ứng theo từng vùng như mục 5.2. Mặt cắt là nhóm primitive độc lập, không đưa vào bounds, số đoạn hoặc số dòng hình dọc. Cấu kiện chỉ có mặt cắt RBS vẫn được bỏ qua trong lần chia hiện tại.
- Một dầm có thể được chia thành nhiều đoạn để trình bày.
- Mỗi dòng chỉ chứa một đoạn bản vẽ dầm.
- Mỗi dầm có một hàng vùng riêng. Các vùng B × H của cùng dầm nối sang phải, thẳng mép trên; chuyển sang dầm kế tiếp thì xuống hàng vùng mới theo thứ tự danh sách tầng. Không dùng chung vùng giữa hai dầm và không nối toàn bộ tầng thành một hàng ngang. Quy tắc này thay cho cách dùng chung vùng nhiều dầm trong phiên bản trước.
- Giữ bản vẽ dầm gốc chưa chia để đối chiếu với kết quả của chính dầm đó; không thay thế hoặc sửa dữ liệu dầm gốc khi hiển thị kết quả chia.
- Dầm nào không dựng/chia được thì bỏ qua và tiếp tục dầm kế tiếp. Giữ kết quả các dầm thành công; báo tên và lý do dầm bị bỏ qua. Không dừng toàn tầng chỉ vì một dầm lỗi.
- Chia đoạn chỉ thay đổi cách thể hiện bản vẽ, không cắt hoặc thay đổi chiều dài, cấu tạo thanh thép thực tế.
- Sắp xếp theo dòng, không dùng phương án xếp tự do MaxRects đã đề xuất ban đầu.

### 1.1. Áp dụng trước trên DrawingVisual

- Giai đoạn đầu áp dụng thuật toán cho DrawingVisual trong cửa sổ chính (MainWindow).
- Chức năng chia dầm chỉ áp dụng cho DrawingVisual 2D của MainWindow trong kcs_rcb_app. Không áp dụng cho Helix/Helix 3D, không chia hoặc bố trí lại mô hình 3D và không đưa chức năng vào ứng dụng nguồn kcs_helix_3d.
- MainWindow có chức năng **Bắt đầu chia dầm** để người dùng chủ động chạy thuật toán.
- Khi kích hoạt, sử dụng thiết lập và toàn bộ dầm có hình dọc của tầng hiện tại, thực hiện chia đoạn và bố trí theo các quy tắc trong tài liệu, sau đó hiển thị kết quả trên DrawingVisual của cửa sổ chính. Nếu tầng chỉ có cấu kiện mặt cắt RBS thì báo chưa có hình dọc để chia.
- Kết quả hiển thị gồm các đoạn dầm đã bố trí, nét bounds và bốn ô vuông căn góc của từng đoạn theo quy tắc đã chốt.
- Chưa triển khai xuất kết quả chia dầm sang CAD. Giữ thứ tự dầm trong tầng, không dùng tối ưu xếp tự do. Điều chỉnh hàng vùng riêng từng dầm và giữ bản gốc được ghi tại mục 1.2.
- Giao diện triển khai: menu **Thiết lập → Thiết lập chia dầm** và nút **Bắt đầu chia dầm** trên MainWindow. Dùng các thao tác chọn tầng/dầm hoặc đổi chế độ xem hiện có để trở lại bản vẽ thường; không thêm chế độ xem hoặc nút phục hồi riêng.
- Cấu hình được lưu cùng thiết lập RCB qua cơ chế lưu và đường dẫn cấu hình hiện có. Hủy View không sửa thiết lập; lưu thất bại phục hồi giá trị trước đó.

### 1.2. Bố trí đối chiếu đã triển khai sau khi duyệt mẫu

- Mỗi dầm là một nhóm trình bày riêng trên một hàng vùng. Trong nhóm, các vùng chia nối ngang theo thứ tự; nhóm dầm kế tiếp đặt bên dưới.
- Giữ bản vẽ đầy đủ chưa chia của từng dầm tại đúng vị trí đang hiển thị để đối chiếu; không dịch, xếp lại hoặc thay thế dầm gốc. Kết quả chia được hiển thị đồng thời và giữ liên kết với đúng dầm gốc.
- Các vùng chia của từng dầm nằm cùng hàng, ở bên phải dầm gốc đó. Giữ vị trí các dầm gốc trong tầng, không tự giãn hoặc đổi khoảng cách giữa chúng để xếp kết quả chia.
- Vùng đầu của mọi dầm bắt đầu cùng một cột X, bằng mép phải xa nhất của bounds các dầm gốc có hình dọc trong tầng cộng B/2 (dầm dài nhất khi các bản gốc cùng mép trái). Tính mốc trước khi chia, gồm cả bản gốc dựng được nhưng không chia được. Giữ mép trên theo bản gốc từng dầm; các vùng tiếp theo cách nhau B/2 nên Vùng 2, Vùng 3… cũng thẳng cột giữa các hàng. Không dịch bản gốc.
- Main truyền primitive bản gốc từ cache đúng phạm vi đang chọn vào thuật toán, cùng danh sách dầm của phạm vi đó. `SplitResult.OriginalDrawing` giữ bản sao nguyên tọa độ để vẽ đồng thời; bản gốc không chịu phép dịch hoặc clip của các đoạn. Bấm chia lại không cộng dồn Offset.
- Không thêm nút, chế độ xem hoặc tham số thiết lập cho hai yêu cầu này.

## 2. Không gian vẽ và thiết lập

Không gian vẽ là vùng hình chữ nhật do người dùng thiết lập, không phải khung tên cần tự nhận diện và loại trừ ô tên.

Các đại lượng đã thống nhất:

| Đại lượng | Ý nghĩa |
| --- | --- |
| B | Chiều rộng không gian vẽ, nhập trực tiếp theo mm mô hình; hỗ trợ phép tính và Enter |
| H | Chiều cao không gian vẽ, nhập trực tiếp theo mm mô hình; hỗ trợ phép tính và Enter |
| Cách sắp xếp | Xếp hết mặt đứng rồi đến mặt cắt, hoặc ghép mặt cắt tương ứng với mặt đứng trong từng bản vẽ |
| Số dòng tối đa | Giới hạn tổng số dòng mặt đứng và hàng mặt cắt trên một vùng, mặc định 2 |
| Khoảng hở giữa các đoạn | Cố định bằng cạnh một ô vuông căn góc: 5 mm trên giấy × tỷ lệ, không còn ô nhập riêng |

- Không tự trừ thêm vùng ô tên hoặc vùng dành riêng nào khác.
- Main và CAD dùng B/H cấu hình trực tiếp theo mm bản vẽ. Dùng chung `Try_Create_Settings_From_Drawing_Space` để chuyển sang kiểu thiết lập của lõi, lấy tỷ lệ dựng hình hiện hành, tỷ lệ khung đã lưu và cách sắp xếp. Số dòng lấy theo phần còn trống của khung.
- Các tên trường B/H/Scale/Margin của API lõi và JSON cũ vẫn được giữ tương thích. Những ví dụ mm giấy/tỷ lệ/lề bên dưới mô tả API cũ; chúng không tạo thêm lề hoặc nhân thêm tỷ lệ lên kích thước mm người dùng đang nhập.
- Chiều dài tối thiểu của phần thanh thép ở mỗi phía điểm chia là 100 mm theo đường thép thực, áp dụng cho chia tại trục và chia tự do.

Quy đổi với hệ số tỷ lệ S:

- B trong tọa độ bản vẽ = B trên giấy × S.
- H trong tọa độ bản vẽ = H trên giấy × S.
- Lề trong tọa độ bản vẽ = lề trên giấy × S.
- Chiều rộng sử dụng = B trong tọa độ bản vẽ − lề trái − lề phải.
- Chiều cao sử dụng = H trong tọa độ bản vẽ − lề trên − lề dưới.

Quy tắc mới đã được xác nhận qua hình render: hai bounds đã nới của hai đoạn liên tiếp trong cùng vùng luôn cách nhau **đúng một cạnh ô vuông**, tức **5 × S mm trong tọa độ bản vẽ**. Tỷ lệ 25 dùng 125 mm; tỷ lệ 30 dùng 150 mm. Quy tắc này thay cho khoảng hở nhập trực tiếp trước đây. Giá trị `Gap` cũ chỉ giữ tương thích JSON, không tham gia bố trí hoặc kiểm tra thiết lập.

### 2.1. Nhập kích thước không gian vẽ và tính bằng Enter — 30/10/2026

- Phần kích thước trên Main chỉ nhập B — chiều rộng và H — chiều cao, có ghi rõ **Không gian vẽ (mm)**. Đây là mm trực tiếp trong tọa độ bản vẽ; cách nhập này thay cho các kích thước trên giấy và lề ở cấu hình cũ nêu trên.
- Không còn ô tỷ lệ/lề trong phần kích thước và không có ghi chú khoảng hở cũ. Main dùng tỷ lệ dựng hình hiện hành để dựng nội dung; không nhân thêm tỷ lệ lên B/H đã nhập, không thêm tham số lề. Biên vùng tự chừa đúng phần cần cho ô góc ngoài khung (ít nhất 5 mm × tỷ lệ). Khoảng hở và cạnh ô góc vẫn theo quy tắc 5 mm × tỷ lệ dựng hình hiện hành.
- B/H nhận số hoặc biểu thức gồm `+`, `-`, `*`, `/`, ngoặc tròn, dấu chấm hoặc phẩy thập phân. Dùng lại `clsRCB_EditService.Try_Calculate_Length`, không viết bộ tính mới.
- Nhấn Enter chỉ tính ô đang nhập, thay biểu thức bằng kết quả và chặn phím mặc định; không đóng form, không lưu cấu hình và không đổi ô khác. Ví dụ `297*25` → `7425`, `210*25` → `5250`. Hoàn thành cũng đọc được biểu thức chưa bấm Enter; sai cú pháp hoặc kết quả không dương thì giữ nội dung và cảnh báo tại View.
- Khi đọc cấu hình ứng dụng cũ có mẫu số khung bằng 1 và mẫu số dựng chung lớn hơn 1, dùng mẫu số dựng chung cho khung. Cả hai cách chia và lần lưu thiết lập kế tiếp dùng mẫu số đã hiệu chỉnh. B/H vẫn là mm bản vẽ; mẫu số khung riêng lớn hơn 1 được giữ nguyên.
- Cấu hình hiển thị và lưu đúng B/H đã nhập theo mm bản vẽ. Mặc định là 10.500 × 7.425 mm, tương đương vùng A3 ở 1:25. Các tệp cấu hình đã có tiếp tục đọc đúng số B/H đang lưu, kể cả tệp từng dùng giá trị giấy. Hệ số khung do người dùng đặt riêng được áp dụng trên kích thước cơ sở này. Khi xuất CAD từ bản bố trí đã nhận, dùng tọa độ các khung đã bố trí.
- Khi thiếu chiều cao, thông báo H gợi ý dùng mm không gian vẽ. Với luồng Main không có lề, H tối thiểu là làm tròn lên chiều cao bounds thực tế đã nới hai cạnh cộng hai cạnh ô góc; không báo theo mm giấy hoặc yêu cầu người dùng đổi tỷ lệ ẩn.

### 2.2. Hai cách sắp xếp và giới hạn dòng của API lõi — 30/10/2026

- `SplitSettings.Arrangement` có hai giá trị: `Elevation_Then_Sections` và `Sections_With_Elevation`. `MaxRows` là số nguyên dương; cách ghép yêu cầu ít nhất 2 dòng. Mặc định xếp lần lượt và 2 dòng như SFDe cũ; JSON chưa có hai trường này nhận cùng mặc định.
- **Sắp xếp lần lượt từ mặt đứng đến mặt cắt:** xếp hết các đoạn dọc của một dầm, mỗi vùng tối đa N dòng; sau đó gom toàn bộ nguồn mặt cắt theo thứ tự sử dụng, mỗi nguồn một lần cho cả dầm. Bắt đầu sau đoạn dọc cuối, không quay lại lấp vùng trước. Một hàng mặt cắt tính là một dòng; thiếu ngang xuống hàng nếu còn chiều cao và chưa đạt N, nếu không thì mở vùng mới.
- **Sắp xếp mặt cắt phù hợp với mặt đứng trong một bản vẽ:** mỗi vùng tối đa N − 1 dòng dọc và một hàng mặt cắt tương ứng. Khi thêm dòng dọc, xét cả chiều cao lớn nhất của các bounds mặt cắt đã nới để dành chỗ nếu có thể. Cùng nguồn chỉ xuất hiện một lần trong mỗi vùng sử dụng; sang vùng khác có thể lặp để đối chiếu. Thiếu ngang hoặc chiều cao thì mặt cắt tràn sang vùng mới, mỗi vùng tràn vẫn chỉ có một hàng mặt cắt và giữ vùng hình dọc sở hữu.
- Số dòng là giới hạn trên, không ép đủ N, không chia H thành các ô bằng nhau. Nếu một dòng dọc và hàng mặt cắt không cùng vừa chiều cao vùng nhưng từng nội dung vẫn vừa riêng lẻ, giữ dòng dọc và chuyển mặt cắt sang vùng bổ sung. Không tự đổi B/H/tỷ lệ hoặc ghi lại số dòng tính được vào thiết lập.
- Cả hai cách giữ bounds hình dọc và mặt cắt nới 100 mm mỗi cạnh đúng một lần, khoảng hở, hàng vùng riêng từng dầm, vị trí bản gốc và thuật toán điểm chia/thép đã chốt. Không bổ sung tùy chọn tự xếp bảng thống kê hoặc thêm tỷ lệ vào tên của SFDe.
- Xác minh: core/RCB/ODA build Debug thành công; **862 kiểm tra** chia/bố trí/render đạt. Bao phủ JSON cũ/mới, chuyển tỷ lệ giữ B/H/cách xếp/số dòng, giá trị sai, giới hạn N và N − 1, chiều cao thực, khử trùng, tràn ngang/cao, bảo toàn nguồn và padding 100 mm. Ảnh native `split-settings.png`, `split-sequential-layout.png`, `split-matched-layout.png` ở `kcs_rcb_app/Tests/artifacts/split-drawing` đã được xem lại.
- Renderer RCB vẽ từng nguồn trong `DrawingGroup` riêng; clip thuộc nhóm hình dọc, tên và mặt cắt dùng nhóm độc lập. Đã đối chiếu pixel tên/mặt cắt khi có và không có nguồn hình dọc, xác nhận clip không ảnh hưởng sang nội dung phía sau. Không sửa thư viện chung hoặc KSD.

## 3. Bounds và dấu căn góc

### 3.1. Bounds

- Tạm dùng bounds để xác định kích thước chiếm chỗ của bản vẽ dầm và từng đoạn sau chia.
- Bounds phải phản ánh riêng nội dung hình dọc được trình bày, gồm hình dầm, kích thước, ghi chú và tên riêng của đoạn. Không lấy bounds của hàng hình mặt cắt.
- Mỗi đoạn có bounds được nới ra **100 mm ở mỗi cạnh trái, phải, trên, dưới**, tính trực tiếp theo tọa độ bản vẽ, không nhân tỷ lệ. Chiều rộng và chiều cao chiếm chỗ tăng thêm 200 mm. Đây là giá trị cố định tạm thời, không thêm ô nhập mới.
- Bounds thực tế đã nới dùng để tính chỗ đặt, số dòng và khoảng hở; chỉ nới một lần cho mỗi đoạn. Không đổi hình học, tỷ lệ hoặc mở rộng clip sang đoạn bên cạnh. Sau khi bố trí xong, khung trình bày có thể lớn hơn bounds này theo mục 3.3.
- Khi vẽ kết quả, vẽ nét khung bounds đã làm đều để người dùng kiểm tra trực quan; không vẽ thêm đường phân dòng ngang không in.
- Dùng bounds để kiểm tra vừa vùng, tính số dòng và chống chồng nhau.
- Đường gióng hoặc khung ô mặt cắt hiện có không thay thế cho bounds hình dọc.

### 3.2. Bốn ô vuông ngoài góc

- Mỗi đoạn bản vẽ dầm có bốn ô vuông tại bốn góc khung trình bày sau bước làm đều bounds của chính vùng đó.
- Không đặt bốn ô này tại bốn góc chung của vùng B × H.
- Các ô nằm hoàn toàn phía ngoài bounds; mỗi ô chỉ chạm bounds tại một đỉnh.
- Hướng mở: góc trên trái mở lên và sang trái; góc trên phải mở lên và sang phải; góc dưới phải mở xuống và sang phải; góc dưới trái mở xuống và sang trái.
- Kích thước mỗi ô là 5 × 5 mm ở tỷ lệ 1:1. Khi hệ số tỷ lệ là 25, cạnh ô trong tọa độ bản vẽ bằng 125 mm.
- Không cộng ô góc vào bounds nội dung. Khi chia và xếp hình dọc, mỗi biên vùng chừa ít nhất một cạnh ô: khoảng chừa bằng Max(lề cũ × tỷ lệ, 5 × tỷ lệ). Toàn bộ khung đã làm đều và bốn ô ngoài góc phải nằm trong vùng B × H; khoảng hở giữa hai khung vẫn đúng một cạnh ô.
- Các ô vuông chỉ là dấu căn góc, được phép giao nhau. Khi hai đoạn thẳng mép trái và cách nhau đúng một cạnh ô, ô dưới của đoạn trên trùng với ô trên của đoạn dưới. Nếu hai bounds cùng chiều rộng thì cả hai cặp góc trái/phải đều trùng nhau.

### 3.3. Làm các khung bounds bằng nhau sau bố trí — đã triển khai

- Người dùng yêu cầu các khung bounds hình dọc trong cùng một vùng B × H có kích thước bằng nhau, chỉ thực hiện sau khi đã chia dầm và bố trí xong.
- Chia đoạn, kiểm tra thép, tính số dòng và xếp chỗ vẫn dùng bounds thực tế đã nới 100 mm; không dùng kích thước khung chung để chia hoặc xếp lại từ đầu.
- Trong từng vùng, lấy chiều rộng lớn nhất và chiều cao lớn nhất của các bounds làm kích thước khung chung, giữ mép trái/mép trên từng khung và vị trí nội dung đã xếp. Khi xếp, dự tính chiều cao lớn nhất trong từng vùng và bố trí lại các dòng trong vùng nếu chiều cao chung tăng; không đủ chiều cao kể cả ô góc thì chuyển đoạn mới sang vùng kế tiếp. Chỉ làm đều trong cùng vùng, không lấy kích thước chung cho cả dầm/tầng; vùng có một đoạn giữ nguyên kích thước. Bốn ô vuông ngoài góc đi theo khung mới.
- `SplitPart.Bounds` giữ bounds đã dùng xếp chỗ; `SplitPart.DisplayBounds` lưu khung trình bày đã làm đều. Bước này chạy sau khi xếp cả hình dọc và mặt cắt, tạo nét khung/dấu góc và căn lại X của tiêu đề đoạn theo tâm khung; không xếp lại, không thay điểm chia, clip, Offset, nội dung tên, DIM, ghi chú, bản gốc hoặc mặt cắt.
- Theo yêu cầu ngày 30/10/2026, các dòng tên dầm/đoạn trong cùng một bản vẽ (vùng B × H) phải thẳng trục dọc. Tâm chữ trong tọa độ thế giới trùng tâm ngang của khung trình bày chung; tọa độ X cục bộ bằng tâm khung trừ Offset.X. Giữ Y, phông, chiều cao, gạch chân và nội dung chữ. Mỗi vùng có mốc riêng, không ép các vùng/bản vẽ khác nhau về cùng một trục.
- Khi pan/zoom, xét cả DisplayBounds để tiêu đề đã căn không bị bỏ vẽ nếu vùng nhìn nằm ngoài bounds xếp chỗ ban đầu. Circle/cốt thép/DIM và hình dầm không bị dịch theo tiêu đề.
- Bỏ việc tạo đường phân dòng ngang không in trong vùng chia. Nếu nguồn hình dọc có đường chuẩn preview mang vai trò `RCB_NON_PRINT_ELEVATION_GUIDE`, không đưa nét đó vào nội dung đoạn chia; giữ các cạnh khung bounds, khung vùng và ô mặt cắt. Bản gốc dùng đối chiếu vẫn giữ nguyên dữ liệu.

## 4. Chia đoạn dầm

### 4.1. Ưu tiên sử dụng hết bề rộng khung ở chế độ Tự do

Khi dựng bản chia Tự do, mỗi đoạn bắt đầu ở phía trái và ưu tiên điểm cắt hợp lệ xa nhất về phía phải trong chiều rộng cho phép. Nếu toàn bộ phần còn lại vừa khung thì giữ nguyên phần đó. Lề ô góc và phần nới bounds vẫn được tính trước khi chọn điểm cắt. Sau khi dựng đoạn, RCB kiểm tra cả DIM, ghi chú và nét ngắt. Khi phần nhô vượt mép sử dụng, RCB thử lùi điểm cắt theo bề rộng đã đo rồi kiểm tra lại. Quy tắc này cũng áp dụng khi chia lại theo tỷ lệ hoặc hệ số khung.

#### Cách chia đều trước đây và API tính sơ bộ

Tham khảo cách chia của SFDe:

1. Lấy chiều dài bounds theo phương ngang của bản vẽ dầm.
2. Dự phòng 100 mm mỗi cạnh cho từng đoạn: chiều rộng nội dung tối đa = chiều rộng sử dụng − 200 mm. Tính số đoạn ban đầu bằng cách làm tròn lên thương của chiều dài bounds hình dọc chưa nới và chiều rộng nội dung tối đa này.
3. Chia đều chiều dài bounds cho số đoạn để có các điểm chia dự kiến.

Cách chia đều thay thế phương án lấy đầy chiều rộng từng đoạn rồi để đoạn cuối ngắn đã dùng trong minh họa trước đó.

Không dùng riêng chiều dài hình học của dầm để khẳng định số đoạn cuối cùng nếu chưa tính phần kích thước, ghi chú và nội dung thực tế của đoạn bản vẽ.

### 4.2. Điều kiện điểm chia theo thanh thép

- Điểm chia được phép nằm ở bất kỳ vị trí nào, không bắt buộc tại gối hoặc ranh giới nhịp.
- Với **mọi thanh thép đi qua điểm chia**, chiều dài phần thanh ở **cả hai phía điểm chia đều phải ≥ 100 mm**.
- Nếu một trong các thanh đi qua không đạt thì điểm chia đó không hợp lệ.
- Nếu điểm chia dự kiến không hợp lệ, tìm vị trí hợp lệ gần điểm chia dự kiến nhất. Vị trí được chọn phải đáp ứng điều kiện thép và bảo đảm các đoạn bản vẽ sau điều chỉnh vẫn nằm vừa chiều rộng sử dụng, bao gồm cả đoạn trước và đoạn sau điểm chia.
- Nếu hai vị trí hợp lệ cách điểm chia dự kiến một khoảng bằng nhau, ưu tiên vị trí làm đoạn phía đầu dầm ngắn hơn, tức vị trí gần đầu dầm hơn theo chiều từ đầu đến cuối dầm. Vị trí này vẫn phải đáp ứng đầy đủ điều kiện thép và chiều rộng sử dụng.
- Không thay đổi thanh thép thực tế để làm cho điểm chia đạt điều kiện.

Ví dụ một thanh dài 1.000 mm:

| Hai phần tại điểm chia | Kết luận |
| --- | --- |
| 950 mm và 50 mm | Không hợp lệ |
| 900 mm và 100 mm | Hợp lệ |
| 500 mm và 500 mm | Hợp lệ |

Nếu nhiều điểm chia cùng đi qua một thanh, phần thanh giữa hai điểm chia cũng phải dài ít nhất 100 mm.

Đã chốt ưu tiên vị trí hợp lệ gần điểm chia dự kiến nhất; nếu hai vị trí hợp lệ cách đều thì chọn vị trí làm đoạn phía đầu dầm ngắn hơn. Chưa chốt cách phối hợp điều chỉnh nhiều điểm chia. Không tự đổi tỷ lệ hoặc bỏ qua điều kiện thép.

### 4.3. Tăng số đoạn khi chưa tìm được phương án hợp lệ

- Nếu không tìm được phương án chia hợp lệ với số đoạn đang xét, tăng số đoạn thêm một.
- Tính lại các điểm cắt theo số đoạn mới. Bản dựng Tự do vẫn ưu tiên điểm hợp lệ xa nhất bên phải trong giới hạn từng đoạn.
- Mọi phương án thử lại phải bảo đảm phần thanh thép ở cả hai phía mỗi điểm chia đều ít nhất 100 mm và các đoạn bản vẽ vẫn vừa chiều rộng sử dụng.
- Mỗi lần tăng số đoạn, tính lại từ đầu để kiểm tra cả phần dầm còn lại.
- Chưa chốt giới hạn thử và cách xử lý khi không thể tìm được phương án hợp lệ. Việc cho phép tăng số đoạn không đồng nghĩa cho phép lặp vô hạn.

## 5. Tính số dòng và bố trí từng dầm — áp dụng một dầm; nhiều dầm theo mục đầu tài liệu

1. Dựng và chia từng dầm độc lập theo mục 4. Chỉ đưa các lát cắt vào danh sách xếp sau khi toàn bộ điểm chia của dầm hợp lệ; bỏ qua dầm lỗi và tiếp tục.
2. Giữ các lát cắt thành từng nhóm dầm theo thứ tự trong tầng; các đoạn của mỗi dầm theo chiều từ đầu đến cuối. Mỗi bounds hình dọc là một khối riêng; không sắp lại theo kích thước.
3. Với mỗi dầm, mở vùng B × H đầu tiên trên hàng vùng riêng. Đặt bounds đầu tại lề trên và lề trái của vùng sử dụng. Bounds đã nới 100 mm mỗi cạnh; nội dung lùi vào 100 mm so với mép bounds.
4. Với bounds tiếp theo của cùng dầm, đặt mép trên cách mép dưới bounds trước đúng g = 5 × tỷ lệ. Dùng chiều cao thực tế của bounds này để kiểm tra phần chiều cao còn lại.
5. Nếu bounds tiếp theo vừa vùng và chưa đạt số dòng tối đa của cách xếp thì đặt vào vùng hiện tại. Cách tuần tự tối đa N dòng dọc; cách ghép tối đa N − 1 và dự phòng chiều cao hàng mặt cắt nếu có thể. Mỗi dòng chỉ có một bounds dọc, mọi bounds căn trái; không giãn đều chiều cao hoặc xếp hai đoạn trên cùng dòng.
6. Nếu không đủ chiều cao, không còn chỗ dành cho hàng mặt cắt hoặc đã đạt giới hạn dòng thì mở vùng kế tiếp bên phải trong cùng hàng vùng của dầm, cách vùng trước B/2 và thẳng mép trên; đặt bounds đó lại từ đầu vùng. Tiếp tục đến hết các đoạn, sau đó xếp mặt cắt theo cách đã chọn tại mục 2.2 và 5.2.
7. Sau khi hoàn tất bố trí hình dọc và mặt cắt của một dầm, làm đều khung trình bày theo từng vùng như mục 3.3, rồi đặt cả hàng vùng sang bên phải bản gốc. Không tạo đường phân dòng ngang không in.
8. Chuyển sang dầm kế tiếp thì bắt đầu hàng vùng mới bên dưới; không dùng phần dư của vùng thuộc dầm trước. Giữ bản vẽ gốc chưa chia để đối chiếu như mục 1.2.

Nếu một bounds đã nới không vừa chiều cao sử dụng thì bỏ qua dầm và báo lý do theo quy tắc lỗi từng dầm. Không ép thêm dòng hoặc đổi tỷ lệ để vừa vùng.

- Số dòng thực tế được hình thành khi xếp, không vượt `MaxRows` và không lấy chiều cao lớn nhất cả tầng. Điều kiện chứa n bounds là **tổng chiều cao thực tế của n bounds + (n − 1) × g ≤ chiều cao sử dụng**; mỗi hàng mặt cắt tính một dòng. Không chừa thêm g sau bounds cuối.
- Với bounds dọc cùng chiều cao h, sức chứa hình học là phần nguyên của (chiều cao sử dụng + g) / (h + g). `Try_Plan` chặn kết quả tại N hoặc N − 1 tùy cách xếp; bước bố trí vẫn dùng chiều cao thực tế, không tạo ô dòng cố định.
- Giữ bounds nội dung độc lập với ô góc; chừa tại biên vùng tối thiểu một cạnh ô để các ô ngoài khung không vượt B × H. Khoảng hở g giữa hai khung không tăng.
- Một vùng chỉ chứa các đoạn và mặt cắt tương ứng của cùng một dầm. Phần dư không dùng cho dầm khác. Khoảng cách giữa hai hàng vùng cần chốt riêng, chưa mặc định H/2.
- Không quay lại lấp các vùng trước và không nhảy qua một đoạn để thử đoạn nhỏ hơn; giữ nguyên thứ tự đã chốt. Đây là xếp tuần tự vào vùng hiện tại, chưa phải tối ưu diện tích toàn cục.
- Trong mỗi hàng vùng của một dầm, các vùng nối từ trái sang phải và thẳng hàng mép trên; xếp các đoạn từ trên xuống dưới trong từng vùng. Các dầm khác nhau nằm trên các hàng vùng khác nhau.
- Khoảng trống từ mép phải vùng trước đến mép trái vùng sau bằng B/2, với B là toàn bộ chiều rộng không gian vẽ trước khi trừ lề. Bước dịch ngang giữa hai vùng bằng B + B/2 = 1,5 × B. Các đại lượng được quy đổi về cùng hệ tọa độ bản vẽ.
- Canh trên từ dòng đầu và đặt đoạn tiếp theo dựa trên mép dưới thực tế của đoạn trước cùng g; không căn giữa hoặc giãn đều theo H. Video toàn bộ tầng nằm trên một hàng ngang là hiện trạng cần điều chỉnh, không phải bố trí mới đã chốt.
- Tên từng đoạn căn giữa theo chiều ngang tại cuối bounds theo mục 5.1.

### 5.1. Tên từng đoạn và break line

- Mỗi đoạn có một tên riêng ở cuối bounds; sau bước làm đều khung trình bày, căn X của tên theo tâm `DisplayBounds` để các tên trong cùng vùng thẳng trục dọc như mục 3.3. Giữ Y, nội dung tên gốc, số lượng, chiều dài, tỷ lệ đang được bật và kiểu chữ kỹ thuật của bản vẽ nguồn.
- Dầm chia thành nhiều đoạn thêm hậu tố **`(Đoạn i/n)`**, với i bắt đầu từ 1 và n là tổng số đoạn của chính dầm đó; chỉ số không đặt lại khi sang vùng mới. Ví dụ `D3 (SL=1, L=5.765 m) (Đoạn 1/2)` và `D3 (SL=1, L=5.765 m) (Đoạn 2/2)`.
- Dầm không chia chỉ giữ tên đầy đủ ban đầu, không thêm `(Đoạn 1/1)`.
- Tách chữ tên gốc khỏi nguồn clip và dựng một bản sao riêng cho mỗi đoạn; không để sót chữ tên cũ hoặc nhân đôi trong đoạn đầu. Tên di chuyển cùng đoạn khi đổi dòng/vùng.
- Thêm break line tại biên bị cắt: đoạn đầu chỉ có ở bên phải, đoạn giữa có hai bên, đoạn cuối chỉ có ở bên trái. Không thêm nét ngắt ở đầu/cuối thật; dầm không chia không có nét ngắt mới.
- Lấy chiều cao bê tông thực tại hoành độ cắt qua vùng thân dầm; nếu hoành độ nằm trong gối thì dùng vùng gối. Không vẽ nét ngắt chạy suốt chiều cao DIM/ghi chú/tên. Nếu biên clip chỉ cắt phần chú thích ngoài bê tông thì không tạo nét ngắt giả qua chỗ trống.
- Dùng trực tiếp `KCS_DrawingObjectData.Add_BreakLine` và API lấy biên đứng `RCB_Render_Ex_Try_Get_Vertical_Limits`; không sửa hoặc viết lại thư viện chung.
- Nhãn và nét ngắt nằm trong `SplitPart.Annotations` theo tọa độ nguồn, dùng cùng phép dịch/palette với nội dung và được vẽ ngoài clip. Vì vậy tên không bị xén, phần gấp khúc của break line vẫn thấy ở cả hai phía biên cắt.
- Bounds chiếm chỗ tính cả tên trước khi nới 100 mm; nét ngắt vươn ra ngoài khoảng nới cũng được tính vào bounds. Nếu tên/nét ngắt khiến đoạn không vừa vùng sử dụng sau khi chừa ô góc thì báo lý do và bỏ qua dầm, không tự thu chữ hoặc đổi tỷ lệ. Ô góc không gộp vào bounds nội dung nhưng phải nằm trọn trong vùng B × H.

### 5.2. Chèn mặt cắt tương ứng theo vùng — đã triển khai

- Mỗi đoạn dọc có khoảng X đầu đến X cuối trong hệ tọa độ bản vẽ dầm gốc.
- Gán mặt cắt cho đoạn dọc theo vị trí cắt thực tế trên dầm gốc: vị trí nằm trong khoảng của đoạn nào thì mặt cắt thuộc đoạn đó. Không dùng vị trí trình bày của hình mặt cắt trong hàng mặt cắt đã xếp để suy ra đoạn sở hữu.
- Mặt cắt nằm đúng điểm chia thuộc đoạn phía sau. Xét khoảng X đầu ≤ X mặt cắt < X cuối; riêng đoạn cuối nhận cả mặt cắt tại X cuối để không bỏ sót đầu cuối thật của dầm. Ví dụ chia tại X = 5.000 mm thì mặt cắt đúng X = 5.000 mm thuộc đoạn 2.
- Xếp các đoạn hình dọc trước. Cách tuần tự gom nguồn một lần cho cả dầm và đặt sau dòng dọc cuối; cách ghép gom các mặt cắt tương ứng theo từng vùng hình dọc như mục 2.2.
- Trong cùng một vùng, cùng một mặt cắt của một dầm chỉ vẽ một lần dù được dùng ở nhiều đoạn hoặc vị trí. Chỉ cách ghép lặp nguồn ở các vùng hình dọc khác nhau; cách tuần tự không lặp nguồn theo vùng.
- Nhận diện mặt cắt theo dầm sở hữu và nhóm mặt cắt; không gộp hai mặt cắt của hai dầm khác nhau chỉ vì cùng ký hiệu 1-1 hoặc 2-2.
- Mặt cắt là nhóm đối tượng/primitive DrawingVisual độc lập, tách hẳn khỏi dầm full; giữ liên kết tới dầm, nhóm mặt cắt và các đoạn sử dụng để chọn đúng mặt cắt. Không tạo block hoặc BlockReference; không dùng XClip block của SFDe.
- Theo yêu cầu ngày 30/10/2026, lấy **bounds thực của toàn bộ nội dung mặt cắt** qua `clsRCB_FloorRenderer.Get_Preview_Bounds`: gồm hình, tên mặt cắt, DIM và ghi chú; sau đó **nới ra 100 mm ở mỗi cạnh trái/phải/trên/dưới**, đúng một lần theo tọa độ bản vẽ, không nhân tỷ lệ. Chiều rộng và chiều cao chiếm chỗ tăng 200 mm. Dùng bounds đã nới để kiểm tra vừa vùng, xếp chỗ, xuống hàng và chuyển vùng. Không dùng ô chữ nhật quy ước từ `Get_Section_Frame_Bounds`, không đổi tỷ lệ/hình học.
- `SplitSection.SourceBounds` lưu bounds đã nới trong tọa độ nguồn; `Bounds` lưu bounds sau khi dịch cùng toàn bộ nhóm primitive đến vị trí đặt, không nới thêm lần nữa. Nét chữ nhật không in `RCB_NON_PRINT_SECTION_BOUNDS` bám theo bounds đã nới 100 mm, không quyết định kích thước ô quy ước.
- Bố trí bounds mặt cắt từ trái sang phải, căn cùng mép trên. Cách tuần tự được xuống hàng theo chiều cao lớn nhất của hàng trước, mỗi hàng tính một dòng trong N; cách ghép chỉ một hàng mặt cắt mỗi vùng nên thiếu ngang chuyển sang vùng mới. Thiếu chiều cao hoặc hết số dòng thì chuyển vùng; giữ khoảng cách vùng và lề của caller.
- Khoảng từ hình dọc xuống hàng mặt cắt, giữa hai bounds mặt cắt và giữa hai hàng bằng một ô góc: 5 mm × tỷ lệ, đo giữa các bounds đã nới. Xuống hàng theo bounds đã nới cao nhất của hàng trước; không thêm thiết lập khoảng cách hoặc số dòng.
- Trong nhóm của mỗi dầm, hoàn tất các vùng hình dọc trước; vùng bổ sung cho mặt cắt được nối tiếp sang phải sau các vùng của chính dầm đó. Không gom vùng mặt cắt của toàn tầng vào cuối một dải ngang chung. Mỗi nhóm mặt cắt vẫn lưu vùng hình dọc sở hữu; không gom phần tràn của các vùng gốc khác nhau vào chung một vùng bổ sung.
- Nếu bounds mặt cắt sau nới 100 mm mỗi cạnh không vừa vùng B × H trống sau khi trừ lề, bỏ qua toàn bộ dầm đó và ghi rõ kích thước sau nới/lý do; không thu nhỏ nội dung hoặc tự đổi tỷ lệ. Bounds nội dung rỗng hoặc có kích thước không hợp lệ cũng báo lỗi trước khi nới.
- Bounds hình dọc và bounds mặt cắt độc lập. Bỏ quy tắc ghép hình dọc với hàng mặt cắt thành một bounds chung đã trao đổi trước đó; bounds xanh bao cả hai phần trong hình mẫu cũ không còn là phương án hiện tại.
- Tên cấu kiện kèm `(Đoạn i/n)` vẫn thuộc phần hình dọc; mỗi mặt cắt giữ tên riêng trong bounds của nó. Bộ vẽ dịch toàn bộ nhóm mặt cắt theo bounds đích, không áp clip của đoạn hình dọc lên mặt cắt. Bản vẽ gốc dùng đối chiếu vẫn giữ nguyên bố cục.

## 6. Ví dụ đã trao đổi

Các số liệu giấy/lề trong ví dụ này là thiết lập cũ dùng để đối chiếu thuật toán hình học. Phần nhập kích thước hiện hành trong Main dùng mm không gian vẽ trực tiếp, không áp lề, theo mục 2.1.

### 6.1. Dữ liệu

| Đại lượng | Giá trị |
| --- | --- |
| Chiều dài dầm dùng để minh họa | 123.445 mm |
| Kích thước vùng trên giấy | 297 × 210 mm |
| Hệ số tỷ lệ | 25 |
| Lề mỗi phía trên giấy | 25 mm |
| Chiều cao bounds hình dọc chưa nới | 850 mm trong tọa độ bản vẽ |
| Nới mỗi cạnh bounds từng đoạn | 100 mm trong tọa độ bản vẽ, không nhân tỷ lệ |
| Khoảng hở cố định | Một cạnh ô vuông = 5 × 25 = 125 mm trong tọa độ bản vẽ |

### 6.2. Kết quả hình học minh họa

- Kích thước vùng trong tọa độ bản vẽ: 7.425 × 5.250 mm.
- Khoảng trống giữa hai vùng: 7.425 / 2 = **3.712,5 mm**; bước dịch ngang giữa hai vùng: **11.137,5 mm**.
- Lề mỗi phía trong tọa độ bản vẽ: 625 mm.
- Chiều rộng sử dụng: 7.425 − 625 − 625 = **6.175 mm**.
- Chiều cao sử dụng: 5.250 − 625 − 625 = **4.000 mm**.
- Chiều rộng nội dung tối đa mỗi đoạn: 6.175 − 200 = **5.975 mm**.
- Chiều cao bounds sau nới: 850 + 200 = **1.050 mm**.
- Số dòng: phần nguyên của (4.000 + 125) / (1.050 + 125) = **3 dòng**.
- Bước đặt dòng: 1.050 + 125 = **1.175 mm**.
- Hai bounds liên tiếp cách đúng **125 mm**. Ba bounds cùng hai khoảng hở chiếm 3 × 1.050 + 2 × 125 = **3.400 mm**; còn dư **600 mm** cuối vùng sử dụng.
- Tạm coi chiều dài bounds hình dọc chưa nới bằng 123.445 mm: số đoạn = làm tròn lên của 123.445 / 5.975 = **21 đoạn**.
- Chia đều nội dung ban đầu: 123.445 / 21 ≈ **5.878,33 mm/đoạn**; bounds chiếm chỗ rộng khoảng **6.078,33 mm** sau khi nới hai cạnh.
- Riêng dầm minh họa này: số vùng hình dọc = 21 / 3 = **7 vùng**, nằm trên hàng vùng của dầm. Khi có thêm dầm, tạo hàng vùng riêng cho dầm tiếp theo; không dùng tiếp chỗ trống của dầm trước.
- Mỗi ô vuông căn góc có cạnh 5 × 25 = **125 mm**.

Kết quả 21 đoạn và 7 vùng là minh họa hình học có khoảng nới 100 mm mỗi cạnh; chưa xác minh vị trí thanh thép. Điều chỉnh điểm chia có thể làm thay đổi kết quả này. Kết quả 20 đoạn/5 vùng trước đây là trước khi nới bounds.

Hình render trước khi đọc thuật toán chia đều SFDe đã dùng 19 đoạn dài 6.175 mm và đoạn cuối dài 6.120 mm. Hình đó minh họa bố trí và dấu góc; chiều dài từng đoạn trong hình không phải kết quả chia đều vừa thống nhất tham khảo.

Hai dấu góc đối diện cùng nằm trong khoảng hở 125 mm và trùng nhau khi cùng mép. Không cộng thêm 250 mm cho hai dấu này.

## 7. Mã nguồn tham khảo đã đọc

### 7.1. SFDe ODA

- `D:\11.Code\detaliing-softs\kcs_sfde_common_oda\Moduls\Split\molFunc_Split.vb`: tính số đoạn, chia đều chiều dài, tính số dòng/vùng, sao chép block và XClip.
- `D:\11.Code\detaliing-softs\kcs_sfde_common_oda\Moduls\Split\molFunc_xClip.vb`: tạo đường bao chữ nhật chung của vùng. Trong file này không có đoạn vẽ bốn ô vuông căn góc.
- Mã chia dầm đã đọc chưa kiểm tra phần thanh thép tối thiểu 200 mm ở hai phía điểm chia.

### 7.2. SFDe CAD

- `D:\11.Code\design-softs\sfds\kcs_sfde_cad\Moduls\molFunc_ORG.vb`, hàm `xClip_Block`: vẽ bốn ô vuông ngoài bốn góc vùng XClip của từng đoạn.
- Hàm `CreateCornerPolyline` tạo ô vuông và chuyển tọa độ theo block.
- Cạnh ô trong mã tham khảo lấy từ `margin`, khai báo mặc định 100 đơn vị bản vẽ. Yêu cầu RCB đã chốt là 5 mm ở tỷ lệ 1:1, không sao chép mặc định 100 này.
- Việc tham khảo XClip chưa đồng nghĩa chốt backend hoặc cách triển khai RCB.

### 7.3. RCB hiện tại

- `Services\clsRCB_FloorRenderer.vb`: có phép tính bounds gồm cả thành phần kích thước được dựng ra.
- `D:\11.Code\detaliing-softs\RCB\2026\kcs_rcb_app\Func\RCB\Services\clsRCB_FloorRenderer.vb`: View chính có đường gióng phía trên hình dọc và khung ô mặt cắt không xuất CAD; đây không phải khung bao toàn bộ từng dầm.

### 7.4. Đối chiếu lại cách xếp mặt cắt SFDe

Đã đọc cả hai nguồn `D:\11.Code\detaliing-softs\kcs_sfde_common_oda\Moduls\Split` và `D:\11.Code\design-softs\sfds\kcs_sfde_cad\Moduls\Split`. Luồng bố trí tương ứng trong hai nguồn về cơ bản giống nhau; khác backend và kiểu định danh block.

- `molFunc_Split.vb`, `SplitBeam_v4`: chia/xếp các đoạn hình dọc trước, sau đó mới gọi nhánh xếp mặt cắt. Mỗi mặt cắt là block riêng với `P_min`/`P_max`; không ghép vào bounds hình dọc.
- `molFunc_LimitRow.vb`, `SplitBeam_v4_Ex_LimitRow`: nhánh có giới hạn dòng dành chỗ bên dưới các đoạn dọc. Duyệt từng khung, gọi `Get_TMC_in_xClip` để gom các nhãn mặt cắt đang xuất hiện trong khung, rồi chèn các mặt cắt có tên tương ứng thành hàng từ trái sang phải. Mỗi bản ghi mặt cắt được xét một lần trong khung; không vừa vùng thì tạo khung mới. Nhánh này không tự xuống hàng khi thiếu ngang mà chuyển sang khung mới.
- `molFunc_UnLimitRow.vb`, `SplitBeam_v4_Ex_Section_UnLimitRow`: bắt đầu xếp từ điểm sau phần hình dọc cuối cùng, duyệt các mặt cắt của dầm theo thứ tự. Xếp trái sang phải; thiếu ngang thì xuống hàng theo chiều cao lớn nhất của hàng vừa xếp cộng khoảng hở; thiếu cao thì mở khung mới. Nhánh này không lọc danh sách mặt cắt theo nhãn trong từng khung như `LimitRow`.
- ODA `molFunc_xClip.vb`, `Get_TMC_in_xClip` và CAD `molFunc_ORG.vb`, hàm cùng tên: đọc chữ trên lớp `TEXT_TMC` trong vùng đặt các đoạn dọc, lấy danh sách ký hiệu mặt cắt để chọn hình tương ứng. Đây là nhận diện theo nội dung đã đặt trong khung; quy tắc RCB đang chốt dùng vị trí mặt cắt trên dầm gốc.
- Bước khung cũ dùng khoảng ngang B/4 và có bù theo H/5. Không tự thay quy tắc RCB đã chốt là khoảng ngang B/2, thẳng mép trên hoặc tự thêm thiết lập giới hạn số dòng.
- Theo yêu cầu bổ sung ngày 30/10/2026, RCB đã có cả hai cách xếp và số dòng tối đa như mục 2.2. Backend vẫn dùng primitive DrawingVisual với bounds nới 100 mm, không tạo block; giữ khoảng ngang B/2, thẳng mép trên trong hàng vùng từng dầm và bản gốc bên trái. Chỉ tham khảo lựa chọn bố trí của SFDe, không sao chép việc tự ghi lại `Row_Max` hoặc đề nghị phóng vùng vẽ.

### 7.5. Thiết lập sắp xếp của SFDe CAD cũ đã đối chiếu — 30/10/2026

Nguồn giao diện: `D:\11.Code\design-softs\sfds\kcs_sfde_cad\Views\vSettings.xaml`, `vSettings.xaml.vb`, `vSettings_Draw.xaml` và `vSettings_Draw.xaml.vb`. Dữ liệu thiết lập tại `D:\11.Code\design-softs\sfds\kcs_sfde_common\clsSYS_VAR.vb`, lớp `cSTR_Settings_xClip`. Đây là kết quả tra cứu SFDe cũ, không phải yêu cầu bổ sung chức năng RCB đã chốt.

| Thiết lập | Nội dung trong SFDe cũ |
|---|---|
| Không gian vẽ | Nhập chiều dài/chiều cao hoặc bấm **Lấy không gian vẽ** rồi chọn hai điểm trong CAD; lưu thành `SYS_GetKhungTen_Config.drawing_space`. |
| Tự động sắp xếp dầm vào bản vẽ | Bật/tắt `Auto_Split`; tắt thì các ô chọn kiểu xếp và số dòng bị vô hiệu hóa. |
| Kiểu sắp xếp | **Sắp xếp lần lượt từ mặt đứng đến mặt cắt** (`KhongGioiHan_Row`): xếp hết hình dọc rồi mới xếp mặt cắt ngang. **Sắp xếp mặt cắt phù hợp với mặt đứng trong 1 bản vẽ** (`GioiHan_Row`): lấy các ký hiệu mặt cắt có trong vùng hình dọc rồi chèn hình tương ứng. |
| Số dòng tối đa trong 1 bản vẽ | `Row_Max`, mặc định trong dữ liệu là 2. Hướng dẫn giao diện chế độ `GioiHan_Row` mô tả N − 1 dòng hình dọc và 1 dòng mặt cắt; ví dụ nhập 5 thì 4 dòng dọc + 1 dòng ngang. |
| Tự động sắp xếp bảng thống kê vào bản vẽ | Bật/tắt `Auto_Split_ThongKe`, mặc định True. |
| Thêm tỉ lệ bản vẽ vào tên cấu kiện | Bật/tắt `SYS_Config_Settings.Add_DrawScale`. |

- Mặc định `Auto_Split = True`, kiểu xếp `KhongGioiHan_Row`, `Row_Max = 2`, `Auto_Split_ThongKe = True`. Giá trị Text="3" trong XAML của ô số dòng bị `Load_Data` thay bằng dữ liệu đã nạp.
- Các giá trị margin 100, bước khung ngang B/4 và độ lệch H/5 nằm trong code, không phải ô nhập của form thiết lập sắp xếp.
- `CalculateSplitScale` của SFDe CAD cũ còn hỏi xác nhận phóng vùng vẽ khi cách tính số dòng/chiều cao yêu cầu; đây là xử lý trong lúc vẽ, không phải tùy chọn riêng trên form. `Cal_Max_Column` có thể gán lại `Row_Max` theo số dòng tính từ chiều cao; vì vậy mô tả N − 1 + 1 trên giao diện chưa chứng minh số dòng thực tế luôn đúng giá trị nhập.

## 8. Các điểm sâu để xử lý sau

- Cách phối hợp điều chỉnh nhiều điểm chia. Đã chốt ưu tiên điểm hợp lệ gần điểm chia dự kiến nhất; nếu hai vị trí hợp lệ cách đều thì ưu tiên vị trí làm đoạn phía đầu dầm ngắn hơn. Mọi đoạn vẫn phải vừa chiều rộng sử dụng.
- Giới hạn thử tăng số đoạn và cách xử lý khi vẫn không có phương án hợp lệ. Đã chốt mỗi lần chưa tìm được phương án hợp lệ thì tăng thêm một đoạn, chia đều lại rồi tìm điểm chia.
- Cách đo phần thanh thép ở điểm chia đối với thanh có móc, xiên hoặc nhiều đoạn hình học.
- Cách dàn lại kích thước và ghi chú tại chỗ ngắt. Tên từng đoạn và break line đã triển khai theo mục 5.1.
- Tối ưu thứ tự dầm để tận dụng diện tích tốt hơn. Hiện giữ thứ tự tầng; tên từng đoạn căn giữa cuối bounds theo mẫu đã xác nhận.

Không tự thêm nút, chế độ, quy trình hoặc thay đổi tỷ lệ để giải quyết các điểm chưa thống nhất.

## 9. Hiện trạng triển khai và giới hạn

Đã triển khai bố trí đối chiếu tại mục 1.2; không còn nối toàn bộ vùng của cả tầng thành một hàng ngang.

- Core có `clsRCB_SplitDrawing.Try_Split` nhận primitive bản gốc từ cache Main qua đối số tùy chọn `originalDrawing`, giữ nguyên tọa độ và xử lý từng dầm độc lập. Khi caller không có cache, dùng bộ ghép tầng hiện có trong ngữ cảnh dựng an toàn, giữ phần dựng được để lỗi của một dầm không chặn dầm tốt. `Try_Plan` tính điểm chia/số dòng từ bounds và đường thép vật lý.
- Dùng `Try_Render_Beam_Split` để lấy hình dọc, đường thép vật lý và các nhóm mặt cắt trong cùng ngữ cảnh dựng. `SectionGroups` giữ vị trí `GlobalX` gốc để gán đoạn; `SectionPreviewDrawing` chứa primitive từng mặt cắt độc lập. Các API `Try_Render_Beam_Elevation`, `Try_Render_Beam_Sheet` và preview thường giữ hành vi hiện có.
- `clsRCB_SplitVisual` tại app kế thừa `KCS_DrawingVisual`, vẽ `SplitResult.OriginalDrawing` nguyên tọa độ, sau đó áp clip riêng cho từng đoạn và dịch đến dòng đích. Các nhóm mặt cắt trong `SplitResult.Sections` được dịch và vẽ độc lập, không chịu clip hình dọc; `SplitResult.Regions` lưu các vùng theo thứ tự dầm rồi thứ tự trong hàng. Khi nhận Result, chuẩn bị palette đồng bộ để lượt vẽ do thay kích thước không dùng cache thiếu. Bounds fit gồm cả bản gốc và vùng chia. Pan/zoom, theme và hiển thị thường tiếp tục dùng control DrawingVisual hiện có; không sửa thư viện chung.
- Canh trên/trái; xếp bounds theo thứ tự đoạn trong vùng của chính dầm đó, kiểm tra từng chiều cao thực tế với n − 1 khoảng hở. Khoảng giữa hai bounds luôn bằng cạnh ô góc 5 mm × tỷ lệ, không giãn theo chiều cao vùng; phần dư nằm cuối vùng. View chỉ nhập B/H/tỷ lệ/lề; `Gap` cũ trong JSON không điều khiển bố trí.
- Nới mỗi cạnh bounds 100 mm bằng `Rect.Inflate` sẵn có. Khi chia dự phòng 200 mm theo chiều rộng từng đoạn; khi tính dòng dùng chiều cao hình dọc + 200 mm. Không nhân tỷ lệ, không nới hai lần và không đưa phần nới vào đường thép để kiểm tra điểm chia.
- Sau khi xếp xong hình dọc và mặt cắt, `Try_Split_Ex_Equalize_Bounds` lấy rộng/cao lớn nhất theo `RegionIndex`, ghi `DisplayBounds`, căn X tiêu đề theo tâm khung và vẽ khung/dấu góc. `Bounds`, clip, Offset và nguồn giữ nguyên; phần dịch sang hàng bên phải áp dụng đồng thời lên khung trình bày. Không có đường phân dòng ngang không in trong `Guides`.
- Mỗi dầm có hàng vùng riêng bên phải bản gốc. Xếp hình dọc/mặt cắt trong tọa độ cục bộ trước, sau đó dịch toàn hàng theo cột X chung tại mục 1.2 và mép trên của bounds bản gốc từng dầm; ghép lại chỉ số vùng cho đoạn, mặt cắt và nét khung. Không dịch bản gốc, không dùng vùng chung giữa các dầm, không dồn mặt cắt toàn tầng ra cuối dải ngang. Không quay lại lấp vùng trước hoặc đổi thứ tự để tối ưu.
- Hình dọc nguồn cắt theo lát đứng; DIM thật và cụm ghi chú đai giao biên được bố trí lại theo mục ngày 30/10/2026 ở đầu tài liệu. Tên gốc được tách và lặp riêng từng đoạn kèm `(Đoạn i/n)`; break line đánh dấu biên cắt xuyên bê tông. Mặt cắt giữ nguyên dữ liệu, gom theo vùng và bố trí theo bounds toàn bộ nội dung sau khi xếp hình dọc.
- Kiểm tra 200 mm dùng chiều dài đường điểm vật lý `Point_List`, cộng chiều dài đoạn bằng `cSTR_Line.Get_L` có sẵn. Không dùng độ dài móc ký hiệu hiển thị hoặc chiều dài cắt tiêu chuẩn để thay thế đường vật lý. Quy tắc chuyên biệt cho các cấu tạo phức tạp tiếp tục để sau.
- Chọn tuần tự điểm hợp lệ gần nhất từ đầu đến cuối; hòa thì chọn phía đầu dầm ngắn hơn. Chưa dùng quay lui hoặc tối ưu đồng thời nhiều điểm chia. Mỗi lần thất bại tăng số đoạn một rồi chia đều lại.
- Giới hạn bảo vệ xử lý: tối đa 256 phương án số đoạn và 4.096 đoạn cho một dầm. Không thêm ô nhập giới hạn. Vượt giới hạn hoặc bounds cao quá vùng thì báo lỗi, không tự đổi tỷ lệ hoặc bỏ qua điều kiện thép.
- Khi bounds đã nới cao quá vùng, thông báo ghi chiều cao sau nới, chiều cao dùng được và H không gian vẽ gợi ý bằng mm mô hình. Trong Main không có lề, H gợi ý = làm tròn lên (chiều cao hình dọc chưa nới + 200 mm); API lõi đọc cấu hình cũ cộng thêm hai lề đã quy đổi nếu caller còn sử dụng lề. Không tự thay thiết lập. Vùng sử dụng rộng/cao không quá 200 mm bị từ chối vì không đủ phần nới hai cạnh.
- Đã kiểm tra D1 thực tế: bounds gồm mặt cắt trước đây cao 4.533,41 mm; bounds riêng hình dọc cao 2.204,71 mm, sau nới cao 2.404,71 mm. Với B = 297, H = 210, tỷ lệ 25, lề 25, vẫn đủ một dòng mỗi vùng. Đây là kích thước của dữ liệu phiên kiểm tra, không phải giá trị cố định cho mọi dầm.
- Nhận kết quả độc lập theo từng dầm: chỉ ghép sau khi đã dựng, lập đủ điểm chia hợp lệ và xếp hình dọc/mặt cắt của dầm đó. Dầm lỗi không để lại lát cắt hoặc vùng chia dở, không làm mất các dầm thành công và không chặn dầm phía sau. Bản gốc nào dựng được vẫn giữ để đối chiếu dù không chia được; vị trí các dầm gốc phía sau không bị dồn lên.
- `Try_Split` trả True nếu có ít nhất một dầm thành công; `SuccessfulBeamCount`/`SkippedBeamCount` ghi số lượng, lý do bỏ qua vẫn trả qua `msg_error` dù kết quả là True. Main xếp các dầm thành công trước. Nếu có dầm bị bỏ qua, Main mở một hộp `WPF_MsgBox_Error` sau khi đóng tiến trình. Mỗi tên xuất hiện một lần và các dầm cùng nguyên nhân nằm trên một dòng.
- Nếu không dầm nào thành công hoặc thiết lập chung không hợp lệ thì trả False, không thay bản vẽ đang hiển thị. Không lưu cache/lát cắt vào JSON dự án. Cấu kiện chỉ có mặt cắt RBS vẫn được để lại cho giai đoạn sau, không tính là dầm hình dọc bị lỗi.
- Đã thử tầng thực tế gồm 9 dầm: chia thành công 7 dầm; bỏ qua D7 và D9 do miền đai quá ngắn trong mẫu dầm đơn giản 01. Các dầm còn lại tiếp tục được xử lý.
- Với thiết lập phiên kiểm tra B = 297, H = 210, tỷ lệ 25, lề 5: 7 dầm thành công, 18 đoạn, 21 lượt mặt cắt trên 26 vùng, bố trí thành 7 hàng theo vị trí bản gốc; D7/D9 bị bỏ qua do lỗi miền đai đã nêu. Ảnh native D1–D3 lấy primitive từ cache Main rồi gọi trực tiếp code mới: 9 đoạn, 12 lượt mặt cắt trên 12 vùng, mỗi dầm một hàng; giữ nguyên tọa độ bản gốc. Không thay đổi thiết lập hoặc tệp dự án đang lưu để tạo ảnh.
- Build core và RCB Debug thành công, không build lại thư viện chung. Có cảnh báo kế thừa `BC42324` trong extension chung và `MSB3202` từ tham chiếu project chung hiện có.
- Bộ kiểm tra `kcs_rcb_app\Tests\Run-SplitDrawingTests.ps1` đạt **464 kiểm tra**, gồm ví dụ 123.445 mm sau nới bounds, số dòng riêng, khoảng hở cố định một ô góc tại tỷ lệ 1/25/30 và biên vừa đủ hoặc thiếu 0,001 mm, ràng buộc thép và biên 199/200 mm, tăng số đoạn, thông báo H gợi ý, bảo toàn đầu vào/trạng thái renderer, vị trí vùng và ô vuông, clip không tràn, pan/zoom, nạp View thiết lập và lưu cấu hình. Kiểm tra nới đúng 100 mm mỗi cạnh, không nhân tỷ lệ/không nới hai lần, nội dung nằm lùi vào bounds thực tế 100 mm. Các kiểm tra chỉ chia hình dọc, giữ tên/thép/sheet đầy đủ và bỏ qua RBS tiếp tục đạt. Bổ sung kiểm tra dầm lỗi dựng, quá cao và bản ghi rỗng nằm giữa hai dầm tốt; kết quả giữ cả hai dầm tốt, đếm/báo đúng dầm bỏ qua, lỗi toàn bộ không thay kết quả cũ, lần chạy kế tiếp xóa lỗi cũ.
- Kiểm tra hậu xử lý: khung khác rộng/cao trong cùng vùng được làm đều, vùng khác giữ kích thước riêng, giữ nguyên bounds thực tế/clip/Offset/nội dung/nhãn/mặt cắt, bốn dấu góc theo khung mới và không có nét phân dòng ngang. Ảnh native D2 từ code mới có hai khung cùng 6.058,7 × 2.404,7 mm; chiều rộng bounds thực tế vẫn là 5.618,1 và 6.058,7 mm, không đổi vị trí nội dung hoặc tệp phiên đã lưu.
- Kiểm tra mặt cắt: gán đúng `GlobalX`/biên chia, khử trùng theo dầm và vùng, không dùng block, giữ kích thước/vị trí tương đối của primitive; bounds toàn bộ nội dung nằm trong bốn lề, không chồng hình dọc hoặc mặt cắt khác. Đã kiểm tra xuống hàng theo bounds cao nhất, phần tràn tạo vùng đúng B/2 và giữ vùng sở hữu sau khi ghép các hàng dầm, bỏ qua dầm có bounds quá lớn, palette không sửa nguồn và mặt cắt vẫn vẽ độc lập ngoài clip hình dọc.
- Kiểm tra bố trí đối chiếu dùng hai dầm có chiều cao khác nhau: từng vùng chỉ thuộc một dầm, hàng vùng thẳng mép trên với chính bản gốc, bắt đầu cùng cột cách mép phải xa nhất của các bản gốc B/2 và đủ bốn lề. So sánh bản gốc với bộ ghép tầng, thử primitive cache có tọa độ dịch sẵn, xác nhận không đổi nguồn và không cộng dồn Offset khi chia lại. Bản gốc vẫn vẽ khi không có Parts; bounds fit chứa cả bản gốc; dựng control/thay kích thước trước lượt refresh tường minh không lỗi. Dầm quá cao để chia vẫn giữ bản gốc, không dồn vị trí các bản gốc phía sau.
- Kiểm tra tên/nét ngắt: mỗi đoạn đúng một nhãn đầy đủ với hậu tố đúng i/n, căn giữa và giữ font/chiều cao; nguồn clip không còn tên cũ, sheet thường không đổi. Đoạn đầu/giữa/cuối có đúng các bên break line, hình ngắt của hai phía cùng đường chia trùng nhau và chỉ cao theo bê tông. Tên/nét ngắt nằm trong bounds, đi theo Offset, hiện ngoài clip và không bị sửa khi refresh palette. Dầm không chia không có hậu tố hoặc nét ngắt mới. Đã xem ảnh native dữ liệu thực D2 đoạn 3/3 và D3 đoạn 1/2 có tên và break line đúng bên.
- Ngày 30/10/2026, bộ kiểm tra chia/bố trí/render đạt **477 kiểm tra** sau khi đổi sang bounds mặt cắt thực và nới 100 mm mỗi cạnh. Đối chiếu `SourceBounds` với toàn bộ primitive đã nới đúng 100 mm mỗi cạnh, `Bounds` với phép dịch nguồn, rộng/cao tăng đúng 200 mm ở tỷ lệ 25, chạy lại không nới cộng dồn. Ghi chú vượt ô cũ vẫn được tính vào kích thước; kiểm tra vừa vùng, khoảng hở, xuống hàng và chuyển vùng theo bounds đã nới. Render native bốn mặt cắt kích thước khác nhau từ dữ liệu kiểm tra riêng tại `kcs_rcb_app/Tests/artifacts/split-drawing/split-section-content-bounds.png`; mẫu hiện xếp ba mặt cắt hàng đầu và mặt cắt thứ tư xuống hàng sau khi nới. Core/RCB/ODA build Debug thành công, không sửa thư viện chung hoặc KSD.

- Mỗi mặt cắt sau khi bố trí có thêm bốn ô vuông ngoài bốn góc bounds đã nới, cùng cách đánh dấu hình dọc. Cạnh ô bằng 5 mm × tỷ lệ dựng hình; dùng nét xám không in. Chỉ thêm primitive vào Guides, không cộng vào SourceBounds/Bounds, không đổi Offset, khoảng hở, xuống hàng/chuyển vùng hoặc thuật toán bố trí mặt cắt.


- Mốc X chung áp dụng cả khi chia theo phạm vi một dầm rồi mở rộng phạm vi: Main cung cấp primitive gốc của toàn tầng để xác định mép phải xa nhất và vị trí hàng. Khi ghép dầm dài hơn, dịch ngang bản sao hàng vùng đã chia về cùng mốc; không dịch bản gốc hoặc đổi Y, điểm chia, primitive, bố trí nội bộ, hệ số khung của dầm khác. Nếu mốc đã đúng thì giữ bản chụp hiện có.

- Quy tắc layer khung: bounds dầm gốc dùng KHONG_IN → KCS_KHONG_IN; bounds hình dọc/mặt cắt sau chia và sắp xếp dùng HIDDEN → KCS_HIDDEN; khung không gian vẽ B × H dùng BORDER → KCS_BORDER. Ô vuông góc vẫn KHONG_IN, nét liền. Kiểu nét lấy theo layer; giữ cờ chỉ hiển thị/không chọn/không xuất CAD và không đổi hình học hoặc thuật toán bố trí.

## Làm đều khung mặt cắt và vị trí dấu góc đã triển khai

- Các mặt cắt trong cùng một vùng B × H dùng khung trình bày bằng nhau cả rộng và cao, lấy theo kích thước lớn nhất của nhóm trong vùng. Kích thước lấy từ bounds render thật đã nới 100 mm; không dùng ô quy ước cố định.
- `SplitSection.SourceBounds` và kích thước `Bounds` vẫn mô tả nội dung thật. `DisplayBounds` lưu khung đã làm đều; ghép/chia lại phải sao chép và dịch khung này cùng nhóm. Không sửa primitive, DIM, ghi chú hoặc tên trong nguồn.
- Dự tính nhóm với kích thước khung chung trước khi nhận vào vùng. Xếp từ trái sang phải rồi xuống hàng, khung cách nhau một cạnh ô góc. Nếu không đủ rộng/cao hoặc quá số dòng, kết thúc nhóm và mở vùng tiếp theo; giữ thứ tự và liên kết vùng hình dọc. Chừa lề ít nhất một cạnh ô để dấu góc không vượt không gian vẽ.
- Hai ô góc trên nằm ngoài cạnh trái/phải và hạ xuống để mép trên ô trùng mép trên khung. Hai ô góc dưới nằm ngoài đáy, đúng mẫu đã render. Cạnh ô vẫn 5 mm × tỷ lệ.
- Bounds sắp xếp dùng KCS_HIDDEN, dấu góc dùng KCS_KHONG_IN, khung không gian vẽ dùng KCS_BORDER; bản gốc giữ nguyên. Hình minh họa đã kiểm tra bằng DrawingVisual thật với các mặt cắt khác B/H, nhiều hàng và trường hợp tràn vùng.

## Áp dụng khi đọc file RCB trong KSD — 30/10/2026

- Đọc SplitDrawing trong RenderSettings của JSON cùng hệ số SplitFrameScale từng dầm; dùng lại thuật toán chia/bố trí core qua clsRCB_SplitCad, không viết thuật toán riêng trong KSD.
- Giữ đối tượng rời: lát cắt được chuyển thành primitive hình học thực; không dùng block/XCLIP. Xuất đủ tên đoạn, break line, mặt cắt và các khung đã bố trí; giữ dầm gốc để đối chiếu. Không sửa dữ liệu nguồn.
- Bộ chuyển đổi cắt LINE/POLYLINE, gồm cung bulge; thép/đai dùng nhánh polyline riêng theo mục ngày 31/10/2026 bên dưới. Chữ nguyên vẹn giữ TEXT; chữ và đối tượng còn lại giao biên dùng contour từ renderer chung (sai số làm phẳng 0,05 mm). Giữ lỗ vùng tô. Kiểu chưa chuyển được báo lỗi, không xuất bản vẽ thiếu nét như thành công.
- Kiểm chứng renderer WPF và host CAD giả lập; chưa xác nhận kết quả trực tiếp trong DWG native KSD.

### Chẩn đoán thép thành HATCH ở đoạn chia — 31/10/2026

- Ảnh người dùng có nhãn Đoạn 1/4. Đối chiếu mã cho thấy clsRCB_PrimitiveClip giữ nguyên đối tượng nằm trọn, cắt riêng LINE/POLYLINE thẳng; cốt thép tổng hợp giao biên chưa có nhánh cắt riêng nên đi qua Capture/Vector.
- Nhánh Vector dùng GetWidenedPathGeometry để lấy vùng bao nét đậm, giao với biên và trả cSTR_DrawingPolygon. Adapter KSD ánh xạ Polygon sang HATCH SOLID, vì vậy nét thép đã cắt có hình gần giống preview nhưng mất kiểu đối tượng thép/polyline gốc. Bản gốc và thanh nằm trọn đoạn có thể vẫn giữ kiểu cũ.
- Đây là giới hạn của luồng xuất đoạn chia trong core; không phải yêu cầu đổi thép sang hatch. Phương án cần xem xét là cắt theo đường/hình học thép gốc, giữ móc/cung uốn và metadata thay vì xuất vùng tô preview. Chưa sửa thuật toán hoặc KSD trong lượt chẩn đoán này; kiểm tra WPF/host giả trước đây chưa chứng minh kiểu entity thép trong DWG native.

### Đã sửa xuất thép thành polyline có cung — 31/10/2026

- Theo yêu cầu chỉ sửa core, `clsRCB_PrimitiveClip` đưa Rebar, đai kín/đai C, nét STEEL/STIRRUP và polyline vào adapter `clsRCB_RebarPolyline` trước nhánh Capture/Vector. Không dùng vùng bao nét preview để xuất thép.
- Dựng đường tâm theo contract CAD hiện có: giữ đoạn móc tường minh, quy tắc bo góc, giới hạn tiếp điểm và móc tự động ở hai đầu thật. LINE giữ đỉnh; ARC giữ bằng bulge có dấu. Cắt theo giao điểm giải tích với bốn cạnh Rect, giữ nguyên tâm/bán kính phần cung còn lại; đoạn không bị cắt giữ nguyên bulge gốc.
- Chỉ nối các cạnh liên tục còn nằm trong biên; nối lại qua đỉnh đầu của polyline kín khi phù hợp. Phần bị cắt không có cạnh đóng hoặc móc mới. Giữ Z, layer, style, chiều rộng và XData; mọi đỉnh/metadata đầu ra là bản sao, không sửa model nguồn.
- Renderer WPF dùng bản sao lấy mẫu cung, sai số dây cung tối đa 0,05 mm, để hiển thị/đo footprint vì renderer chung chưa đọc bulge. Payload CAD không dùng bản lấy mẫu này.
- 113 kiểm tra riêng gồm móc gốc, cung thuận/ngược, cung lớn, nhiều biên, tiếp tuyến, polyline kín, đai kín/đai C, tổng chiều dài sau chia, metadata và xuất dầm B300/H500 dài 20 m, tỷ lệ 25. 193 kiểm tra DIM/bố trí chiều cao và 1.100 kiểm tra chia/bố trí/render đạt. Ảnh từ renderer thật: `Tests/artifacts/split-rebar-polyline/steel-split-native-polyline.png` và `steel-hook-arc-detail.png`.
- Core/RCB/ODA build Debug đạt; không sửa KSD hoặc thư viện chung, không thay DLL KSD. Kiểm tra hiện tại chứng minh payload native polyline/bulge và WPF, chưa chứng minh entity trong DWG thật. Chỉ lượt xuất dùng core mới áp dụng thay đổi; HATCH đã có không tự chuyển đổi.

## Thống nhất chọn nguyên dầm và tỷ lệ riêng trên Main — 31/10/2026

- Người dùng yêu cầu bỏ hệ số K.khung; đây là yêu cầu mới thay cho cơ chế hệ số riêng theo dầm đã ghi trước đó. Chưa xóa cột, dữ liệu hoặc code trong lượt thảo luận này.
- Mỗi dầm full được coi là một bounds cho toàn bộ nội dung của chính dầm đó để chọn bằng cách click trên vùng xem trước Main, tương tự thao tác chọn dầm dạng mặt cắt ngang. Không gom nhiều dầm thành một bounds chung.
- Người dùng xác nhận thao tác sau khi chọn là đổi tỷ lệ bản vẽ riêng của dầm được chọn, ví dụ 1/25 sang 1/50; không phải sửa B/H hoặc cốt thép. Tỷ lệ của các dầm khác giữ nguyên. Không dùng K.khung thay cho tỷ lệ bản vẽ.
- Người dùng đã chốt đủ bốn mục sau:
  1. **Nhập tỷ lệ trên Main:** khi chọn dầm, hiện ô “Tỷ lệ” ngay trên Main, hiển thị tỷ lệ của dầm đang chọn; Enter để áp dụng cho đúng dầm đó.
  2. **Phạm vi chọn:** bounds riêng của mỗi dầm full bao gồm hình dọc, các mặt cắt, ghi chú, tên dầm và bảng thống kê thuộc dầm. Click bản vẽ gốc hoặc bản vẽ sau chia đều chọn cùng dầm nguồn; bản chia không có định danh/tỷ lệ riêng tách khỏi dầm nguồn.
  3. **Áp dụng tỷ lệ:** dựng lại chữ, DIM và ký hiệu theo tỷ lệ mới, giữ nguyên kích thước vật lý và dữ liệu thép. Sau đó tính lại bounds theo nội dung đã dựng và sắp xếp để các dầm không đè nhau. Có thể thay vị trí bố trí của các dầm khi sắp xếp lại, nhưng tỷ lệ của dầm khác giữ nguyên.
  4. **Ghi nhớ và đầu ra:** lưu tỷ lệ riêng theo từng dầm trong dự án; dầm chưa có tỷ lệ riêng dùng tỷ lệ chung. Dùng thống nhất tỷ lệ đã xác định khi xem trước, chia dầm và xuất/cập nhật CAD. Ghi tệp theo luồng Lưu hiện có, gồm tự lưu trước cập nhật CAD; không thêm tự lưu theo thời gian.
- Giai đoạn chốt ban đầu chỉ cập nhật tài liệu. Người dùng sau đó yêu cầu triển khai theo MD; kết quả triển khai và kiểm chứng ghi ở mục dưới. Không sửa KSD hoặc thư viện dùng chung.


## Tự động chọn trục ngắt theo phạm vi — đã triển khai 31/10/2026

Yêu cầu mới thay lựa chọn điểm ngắt tự do trong luồng chia sản phẩm. API hình học Try_Plan cũ vẫn giữ để tương thích caller; Main và xuất chia qua Try_Split dùng Try_Split_Ex_Plan_Axes.

- Cắt tại tim gối giữa trong mô hình. Tọa độ X của mỗi tim gối là tổng chiều dài các nhịp từ đầu dầm đến gối đó. Khi chia tiếp một đoạn, chỉ xét các tim gối nằm bên trong đoạn còn lại. Hai gối đầu và cuối chỉ làm mốc, biên ngoài lấy theo bounds đầy đủ của hình dọc. Tùy chọn **Chỉ vẽ trục có tên trên mặt đứng** chỉ điều khiển ký hiệu trục hiển thị.
- Thử số đoạn tăng dần, từ cận dưới theo bề rộng hữu dụng tới số khoảng trục, tối đa 4096. Tại mỗi bước giữ đường chia hợp lệ tới trục ứng viên; ưu tiên ứng viên xa hơn trong cùng số đoạn. Kiểm tra quy tắc thép 200 mm hiện có, dựng riêng đoạn bằng SplitPresentation, thêm đúng tên/chỉ số đoạn và nét ngắt, kiểm tra va chạm và đo bounds thực. Không đổi giá trị/điểm đo DIM để né lỗi.
- Đo đủ phần vượt biên của vòng trục, tên, nét ngắt, rồi nới bounds 100 mm mỗi cạnh; chừa dấu góc theo cơ chế hiện có. Chỉ nhận phương án có tất cả đoạn hợp lệ. Bộ xếp dòng và mặt cắt dùng nguyên cơ chế hiện hành sau khi đã chọn trục.
- Main tiếp tục truyền toàn tầng hoặc tập dầm đang chọn. Try_Resplit dựng lại đúng tập đó, thay bản chụp từng dầm và giữ mốc đầu hàng đã nhận; bỏ bước căn X chung có thể dịch các dầm ngoài phạm vi. Bản chụp nguồn không bị sửa. Khi bấm Chia và sắp xếp dầm, cả lượt đầu và lượt chia lại đều nhận các dầm thành công trong phạm vi. Nếu toàn bộ dầm trong phạm vi đều lỗi, Main giữ bản chia trước.
- Chưa có chỉnh trục thủ công. Nhịp dài hơn khung hoặc không bố trí được tại trục sẽ báo lỗi, không ngắt giữa nhịp. Không tự dịch các dầm ngoài phạm vi để tránh giao vùng khi thay kích thước khung của phạm vi chọn.

Kiểm chứng: Run-SplitAxisTests.ps1 đạt 100 kiểm tra gồm trục 5000/10000/15000, nhịp không đều 3500/8000/12000, khung rộng chỉ ngắt tại 10000, dầm vừa khung không ngắt, khung nhỏ hơn nhịp bị từ chối, phạm vi chọn/toàn tầng, ảnh WPF 1/20 và 1/30, bản chụp dầm ngoài phạm vi giữ nguyên cả khi bổ sung nguồn có biên phải xa hơn. Run-SplitPresentationTests.ps1 đạt 193 kiểm tra DIM thật/ghi chú/thu gọn chiều cao. Core, RCB và ODA build Debug đạt, còn cảnh báo reference và lambda có sẵn. Bộ SplitDrawing cũ thất bại tại fixture khung hẹp có lề cũ vốn dùng điểm ngắt tự do; không đổi hành vi mới để đạt kỳ vọng cũ. Chưa xác nhận DWG native hoặc mọi hình học dầm đặc biệt.

### Gợi ý khung lớn hơn khi chia tại trục

- Chạy thiết lập gốc trước. Với dầm chia tại trục thất bại ở hệ số ×1, Main yêu cầu thử lần lượt ×1,10 rồi ×1,15, dừng ở mức đầu tiên vừa cả mặt đứng và mặt cắt. Hệ số chỉ nhân B/H, tỷ lệ hình và quy tắc chọn trục giữ nguyên.
- Lõi dựng và bố trí kết quả thử trước khi Main hỏi. Đồng ý áp dụng bản đã kiểm tra và ghi hệ số theo vùng của dầm. Khi hủy, lần chia đầu có thể nhận các dầm đã vừa khung gốc. Lần chia lại giữ bản chia đã nhận trước đó.
- Kiểm tra trên Main với D4 trong `AllType.json`, khung 420 × 297 mm, tỷ lệ 1:25, tối đa ba dòng. ×1,10 chưa đạt, ×1,15 chia ba đoạn tại trục 3 và 4, bố trí năm mặt cắt trên tổng cộng hai khung. Đã thử cả Hủy bỏ, Đồng ý và chia lại sau khi đồng ý.
- Khi Main hiển thị **Dầm đang chọn**, dùng biên bản gốc của dầm đó để căn các khung bên phải, cùng mép trên. Khung đầu cách bản gốc một cạnh ô góc. Các khung tiếp theo cách khung trước một nửa bề rộng thực của chính khung kế tiếp, kể cả hệ số khung. Dịch vị trí khung, đoạn và mặt cắt trên bản hiển thị, rồi zoom theo cụm. Bản chia đã lưu và bố cục **Toàn tầng** dùng tọa độ khung chung.

### Đã triển khai trên Main — 31/10/2026

- Xóa cột/ô nhập K.khung và bản nháp hệ số trên Main; chia dầm không nhân B/H hoặc chặn vì hệ số cũ. SplitFrameScale chỉ còn property tương thích mã cũ, JsonIgnore nên tệp mới không ghi và tệp cũ có trường này được tiếp nhận nhưng bỏ qua. Tỷ lệ riêng được lưu trong model, không chuyển dữ liệu K cũ thành tỷ lệ.
- Mỗi bản gốc lấy một bounds đầy đủ từ primitive/glyph thực và metadata BeamOwner. Hàng bản chia lấy bounds từ các vùng, hình dọc và mặt cắt đã bố trí; cùng liên kết BeamId nguồn. Click đổi tọa độ qua viewport, chọn đúng một dòng, giữ chế độ Toàn tầng/Một dầm và hiện viền xanh; không đưa highlight vào DWG. Ô Tỷ lệ 1/ nằm góc trên phải Main, hiện tên và mẫu số của dầm chọn; Enter nhận số nguyên dương qua cơ chế nhập số hiện có.
- Main dùng lại DrawingScaleOverride và Get_Draw_Scale cho hình dọc; bổ sung SectionDrawingScaleOverride nullable để đổi cả mặt cắt của dầm chọn mà không thay hành vi tỷ lệ mặt đứng/mặt cắt độc lập của dầm cũ trong Designer. RBS dùng DrawingConfig.DrawScale đã có. Không đổi B/H, tọa độ vật lý, cốt thép hoặc tỷ lệ dầm khác; JSON/copy và cache chứa đúng override, không chứa K.
- Dựng thử tầng trên bản sao trước khi commit. Nếu đã có bản chia, dựng lại đúng những dầm đã chia với tỷ lệ nguồn và tính lại bounds; chỉ nhận khi mọi dầm trong phạm vi này dựng/chia được. Lỗi giữ model và bản chia đã nhận. Sau đó sắp dầm gốc/hàng chia xuống khi chúng đè nhau, giữ 500 mm giữa các cụm; Full bổ sung các bản gốc còn thiếu mà không ghi đè vị trí đã sắp. Không ghi tệp khi mới đổi tỷ lệ; theo luồng Lưu/tự lưu trước cập nhật CAD đã có.
- Core, kcs_rcb_app và kcs_rcb_oda build Debug thành công, không sửa KSD hoặc thư viện chung, không thay DLL trong bin KSD. Payload CAD đi qua cùng renderer/model override; chưa kiểm chứng DWG native.
- Kiểm chứng WPF thật qua kcs_rcb_app/Tests/Run-BeamScaleMainTests.ps1: chọn hai dầm độc lập bằng bounds, pan/zoom, Enter trên control thật, giữ Full view, DIM theo tỷ lệ nguồn, lưu/mở JSON, dựng lại payload CAD, chọn bản chia cùng ID, bố trí các hàng, từ chối đổi tỷ lệ khi vùng chia quá nhỏ và RBS dùng cùng ô nhập. Ảnh Main tại kcs_rcb_app/Tests/artifacts/beam-scale-main/main-beam-scale.png.
- Hồi quy: 54 kiểm tra tỷ lệ độc lập của Designer, 100 kiểm tra chia tự động tại trục và 193 kiểm tra DIM/bố trí chiều cao đạt; Main ở 680×520, 700×760, 900×760, 1100×760 và Full/Single khi bản chia chỉ có một phần tầng đạt. Bộ lưu/lựa chọn/cache đạt 52 kiểm tra sau bỏ các kiểm tra K đã lỗi thời.
- Giới hạn hồi quy cũ: kcs_rcb_app/Tests/Run-SplitDrawingTests.ps1 dừng ở ca khởi tạo B297/H650/Margin25 không tìm được cách chia tại trục. Đã chạy cùng ca trên DLL baseline trong Tests/artifacts/split-axis trước sửa và tái hiện cùng lỗi; không thay quy tắc chia ở giữa nhịp hoặc dữ liệu đo để vượt bộ kiểm tra cũ. Không công bố toàn bộ bộ kiểm tra cũ là đạt. Bộ chia tại trục hiện hành vẫn đạt như trên.


## Lựa chọn Cách chia — đã triển khai 31/10/2026

Yêu cầu bổ sung thay phần không có lựa chọn cách chia ở lượt trước: Hai checkbox Cách chia tại đầu form Thiết lập chia dầm gồm Tại trục định vị và Tự do. Chưa có chọn trục thủ công. Thiết lập Method lưu cùng SplitDrawing qua luồng ConfigSettings hiện có; không tạo tệp cấu hình mới. Thiếu trường mặc định At_Axis; giá trị ngoài enum bị từ chối. Hoàn thành nhận bản cấu hình mới, Hủy giữ bản cũ.

Nhánh Free khôi phục chính Try_Plan trước khi thêm chia tại trục: đo bề rộng glyph DIM bằng renderer, giữ khoảng chữ/dấu đầu, điều kiện thép tối thiểu 200 mm và chọn điểm ngắt tự do trong bề rộng hữu dụng. Không đặt điều kiện phải nằm trên trục. Nhánh At_Axis giữ bộ tự chọn trục đã triển khai. Cả hai nhánh gọi chung Try_Split_Ex_Create_Part và bộ bố trí phần còn lại; giữ dữ liệu nguồn, giá trị DIM, phông và tỷ lệ. Nếu đoạn sau render không bố trí được thì trả lỗi, không nhận hình dở.

Main và SplitCad gán Method đã lưu sau adapter quy đổi khung để không mất lựa chọn khi chuyển đơn vị. Try_Resplit dựng lại đúng tập dầm do Main truyền, kể cả khi chỉ đổi Method; các bản chụp ngoài phạm vi không bị đổi. Kiểm chứng: 117 kiểm tra lõi gồm tự do thực sự ngắt giữa nhịp, chuyển riêng D1 từ tự do về tại trục và giữ nguyên byte dữ liệu D2; 13 kiểm tra UI/config gồm chọn loại trừ nhau, khôi phục lựa chọn, đổi cả hai chiều, Hủy và truyền cấu hình cho Main/xuất; 193 kiểm tra DIM/bố trí đạt. Core/RCB/ODA build Debug đạt, còn cảnh báo reference có sẵn. Ảnh form renderer WPF: kcs_rcb_app/Tests/artifacts/split-method/split-method-settings.png; chưa thử DWG native.
- Kiểm tra cuối của luồng Main: 34 kiểm tra đạt, bổ sung mở tệp legacy có K bằng 0 và lưu đồng thời tỷ lệ mặt cắt riêng; chỉ chia lại hình không tự đánh dấu thay đổi model sau khi bỏ K. Các bộ kiểm tra khác và giới hạn baseline giữ như trên.

### Điều chỉnh mới nhất: chọn hai vùng và tỷ lệ độc lập — 31/10/2026

- Người dùng xác nhận thay thế quy tắc tỷ lệ chung cho cả dầm: click vùng hình dọc chỉnh riêng hình dọc; click hàng mặt cắt chỉnh riêng hàng mặt cắt. Chỉ hiện control khi click vào vùng tương ứng, không tự hiện khi mở Main hoặc chọn dòng danh sách. K.khung vẫn bị bỏ; bản chia vẫn liên kết về dầm nguồn.
- Đã triển khai: mỗi dầm có bounds hình dọc và bounds cho toàn hàng mặt cắt, gồm các ô trống của hàng. Bản chia có vùng hình dọc/mặt cắt riêng theo RegionIndex để không gộp cả vùng giấy làm lẫn loại hình. Pick giữ Full/Single, đồng bộ dòng, highlight đúng vùng và hiện tên dầm kèm Hình dọc/Mặt cắt; Enter áp dụng tỷ lệ vùng đó. Click ra ngoài hoặc click danh sách ẩn control/viền chọn; mở lại bằng click vùng.
- DrawingScaleOverride chỉ nhận thay đổi hình dọc; SectionDrawingScaleOverride chỉ nhận thay đổi hàng mặt cắt. Dầm RBS dùng DrawingConfig.DrawScale sẵn có cho vùng mặt cắt. Giá trị chưa có kế thừa đúng thiết lập chung của loại vùng. Lưu/mở và payload CAD giữ cả hai tỷ lệ riêng; không thay B/H/thép, tỷ lệ vùng còn lại hoặc dầm khác.
- BeamOwner bổ sung cờ IsSection cho primitive, truyền từ đối tượng tổng hợp xuống nét/chữ preview và giữ khi sao chép/dịch. Nhận diện tag RCB_SECTION_<số> trong XData có prefix/marker; ký hiệu RCB_SECTION_LABEL_* trên hình dọc không bị coi là hàng mặt cắt. RBS gán vùng mặt cắt rõ ràng. Giữ chữ ký Set_Beam_Owner năm tham số qua overload tương thích, không đổi bốn ID liên kết DWG hoặc metadata chi tiết gốc.
- Giữ cơ chế dựng thử và sắp xếp lại đã có; lỗi nhập/dựng/chia không nhận model hoặc bản chia dở. Control đang chỉnh được giữ đúng loại vùng sau khi dựng lại; lần dựng mới do đổi lựa chọn/chế độ xem sẽ ẩn control cho đến click tiếp.
- Kiểm chứng bằng kcs_rcb_app/Tests/Run-BeamScaleMainTests.ps1: 56 kiểm tra đạt. Có phím Enter trên control WPF, hình dọc 1/30 đồng thời mặt cắt 1/40, thay hình dọc về 1/25 vẫn giữ mặt cắt 1/40, các nhánh ẩn/hiện, pan/zoom, bản chia về đúng dầm nguồn/loại vùng, JSON legacy K, payload CAD theo hai loại DIM, rollback và RBS. 54 kiểm tra tỷ lệ độc lập và 117 kiểm tra chia tự động tại trục/tự do đạt; Main ở bốn kích thước 680×520, 700×760, 900×760, 1100×760 và Full/Single khi bản chia chưa đủ tầng đạt.
- Đã xem ảnh WPF thật kcs_rcb_app/Tests/artifacts/beam-scale-main/main-beam-scale.png và main-section-scale.png: control phân biệt Hình dọc/Mặt cắt, viền xanh chỉ bao vùng đã click. Core/app/ODA được build cho luồng này. Không sửa KSD hoặc thư viện chung; chưa kiểm chứng DWG native. Giới hạn của bộ hồi quy chia cũ đã ghi ở mục trên vẫn được giữ rõ, không công bố toàn bộ bộ cũ đạt.


## Bố cục thiết lập 3 group — 31/10/2026

Đã áp dụng bố cục được duyệt vào vRCB_SplitSettings.xaml: Cách chia (hai checkbox), Khung tên (B/H/tỷ lệ cùng hàng), Sắp xếp bản vẽ (hai radio, số dòng, một minh họa động). Form rộng 500 và tự lấy chiều cao nội dung, giữ cơ chế kích thước cố định hiện có; Hoàn thành/Hủy nằm ngoài group. Gỡ hai hình minh họa tĩnh riêng của từng radio và dùng lại cnvRowLimitExample/Draw_Row_Limit hiện có. Không đổi code-behind, nghiệp vụ, đơn vị hoặc cấu hình lưu. Build Debug app và 13 kiểm tra UI/config đạt; đã xem ảnh WPF thật trong kcs_rcb_app/Tests/artifacts/split-method/split-method-settings.png.

### Render đối chiếu hai vùng trên Main — 31/10/2026

- Đã render lại bằng Main và renderer WPF thật, cùng camera cho hai trạng thái: kcs_rcb_app/Tests/artifacts/region-scale-review/click-elevation.png và click-section-row.png.
- Dầm minh họa D1 dài 10 m, bốn nhịp, ba loại tiết diện để nhìn rõ toàn hàng mặt cắt. Click hình dọc hiện D1 · Hình dọc với 1/25, viền xanh chỉ hình dọc; click hàng mặt cắt hiện D1 · Mặt cắt với 1/40, viền xanh bao cả hàng. Đã kiểm tra control ẩn trước lần click đầu.
- Đây là dữ liệu minh họa riêng trong harness render, không sửa tệp dự án người dùng, code sản phẩm, cấu hình cá nhân hoặc KSD.

### Render thử nhãn tỷ lệ phía trên vùng — 31/10/2026 (chưa triển khai chức năng)

- Theo yêu cầu render thử, ảnh minh họa thêm một nhãn Tỷ lệ 1/N màu xanh, căn giữa ngay phía trên bounds vùng đang chọn. Hình dọc hiện 1/25; hàng mặt cắt hiện 1/40. Control nhập góc trên phải vẫn giữ để đối chiếu.
- Ảnh: kcs_rcb_app/Tests/artifacts/region-scale-label-review/label-elevation.png và label-sections.png. Nhãn được dựng bằng lớp overlay chỉ trong harness render trên giao diện WPF thật; chưa thêm vào code sản phẩm hoặc payload CAD, chưa chốt màu/vị trí/kích thước như yêu cầu triển khai.
- Không sửa tệp dự án người dùng, chức năng hiện hành, thư viện chung hoặc KSD.

### Chốt nhãn tỷ lệ luôn hiển thị — 31/10/2026 (chưa triển khai nhãn vào sản phẩm)

- Người dùng sửa lại phương án render: nhãn Tỷ lệ 1/N phải luôn hiển thị trên cả vùng hình dọc và hàng mặt cắt, không phụ thuộc click hoặc highlight. Thay thế phương án chỉ hiện nhãn của vùng đang chọn ở mục render thử trước.
- Control nhập tỷ lệ vẫn chỉ hiện khi click đúng vùng theo thống nhất trước; nhãn thông tin và control nhập có hai điều kiện hiển thị khác nhau. Mỗi nhãn phản ánh tỷ lệ hiệu lực của chính vùng đó.
- Đã render trạng thái không có vùng đang chọn tại kcs_rcb_app/Tests/artifacts/region-scale-label-review/labels-always-visible.png: hai nhãn 1/25 và 1/40 cùng hiện, control nhập vẫn ẩn. Chỉ cập nhật MD và harness ảnh thử; chưa sửa code sản phẩm để thêm nhãn, không sửa KSD.


### Phương án bố cục nhãn lần hai — 31/10/2026 (ảnh thử, chưa chốt)

- Người dùng không chọn kiểu chữ xanh lớn căn giữa, yêu cầu render bố cục khác.
- Phương án ảnh mới đặt nhãn nhỏ sát góc trên phải từng vùng: tên loại vùng màu xám, tỷ lệ chữ trắng đậm, nền xanh tối và viền mảnh. Cả hai nhãn vẫn luôn hiển thị; control nhập tiếp tục chỉ hiện khi click vùng.
- Ảnh WPF từ harness: kcs_rcb_app/Tests/artifacts/region-scale-layout-v2/labels-compact-layout.png. Chỉ thay lớp minh họa trong harness, chưa sửa code sản phẩm/KSD hoặc ghi nhận hình thức này là đã được duyệt.

### Sáu phương án bố cục nhãn để so sánh — 31/10/2026 (chưa chốt)

- Người dùng yêu cầu thêm nhiều lựa chọn. Đã render sáu phương án trên cùng Main WPF và cùng camera/dữ liệu: A chữ nhỏ canh trái; B thanh tiêu đề ngang; C chú thích góc dưới; D tỷ lệ lớn với tên vùng hai dòng; E tab gắn đường viền; F bảng chú giải hai dòng cho hai tỷ lệ.
- Tất cả nhãn luôn hiển thị, control nhập vẫn ẩn khi không chọn vùng. Chỉnh vị trí A/B để không che nhãn tầng, trục và ghi chú bản vẽ có sẵn trong ca minh họa.
- Bảng so sánh: kcs_rcb_app/Tests/artifacts/region-scale-options/options-comparison.png; ảnh Main đầy đủ riêng: option-A.png đến option-F.png cùng thư mục. Chỉ là phương án hình thức trong harness, chưa được duyệt hoặc đưa vào chức năng; không sửa KSD/code sản phẩm.

### Đã chốt hình thức nhãn: phương án D — 31/10/2026 (đã triển khai ở mục dưới)

- Người dùng chọn phương án D trong bảng sáu lựa chọn: nhãn hai dòng tại góc trên trái mỗi vùng, có vạch nhấn xanh nhạt bên trái; dòng tên vùng nhỏ HÌNH DỌC/MẶT CẮT, dòng dưới hiển thị tỷ lệ lớn, đậm, màu trắng dạng 1:25 hoặc 1:40 theo tỷ lệ hiệu lực.
- Mỗi vùng có một nhãn riêng và cả hai luôn hiển thị, không phụ thuộc chọn/click. Control nhập vẫn chỉ mở khi click vùng tương ứng, giữ cách đổi hai tỷ lệ độc lập đã triển khai.
- Hình thức đối chiếu đã duyệt: kcs_rcb_app/Tests/artifacts/region-scale-options/option-D.png. Phương án A/B/C/E/F và bố cục nhãn trước đó không được chọn.
- Lượt này xác nhận lựa chọn hình thức và cập nhật MD; chưa phải yêu cầu code/triển khai nhãn. Không sửa code sản phẩm, KSD hoặc thư viện chung.

## Giữ đủ gối khi chia tại trục — yêu cầu đã chốt 31/10/2026, chưa sửa code

- Trục dùng làm mốc xác định gối chia. Cả đoạn phía trước và phía sau phải giữ đầy đủ hình gối tại trục đó; phần hình quanh gối được thể hiện lặp để đối chiếu.
- Break line của đoạn trước đặt ngoài mép phải gối; break line của đoạn sau đặt ngoài mép trái gối. Không cắt đôi hình gối tại tim trục.
- Đã tham khảo RCB Net: molBreakBeam.vb dùng mép gối thực, cộng/trừ SYS_Break_At_Lenght; molDraw.vb đặt khoảng này bằng 6 × SYS_Draw_Scale, tức 150 mm mô hình ở tỷ lệ 1:25. Ảnh xem trước dùng đúng giá trị tham khảo này, với gối rộng 300 mm; hai vùng hiển thị trùng nhau quanh gối dài 600 mm. Chưa bổ sung tham số hoặc thay thuật toán của ứng dụng.
- Ảnh xem trước dùng hình học từ renderer RCB và bố trí tạm riêng, có phóng to cuối đoạn 1/4 và đầu đoạn 2/4. Đây là phương án trình bày để người dùng xem, không phải ảnh xác nhận chức năng mới đã được triển khai. Mã sản phẩm hiện vẫn giữ cách chia tại tim trục cho tới khi được yêu cầu sửa code.


## Hatch bê tông Revit trên bản gốc và đoạn chia — 31/10/2026

App bổ sung hatch chỉ trên palette preview Revit sau khi tô nền xám các polygon Beam/Column. Hạt đá tam giác, chấm và nét nhỏ giữ hình thức mẫu đã duyệt; WPF StreamGeometry/GeometryGroup được Freeze và dùng lại qua cache primitive. Dùng cSTR_DrawingHatch.render_pattern, pattern_strokes/pattern_dots và renderer hatch chung để clip theo points/inner_loops; không viết lại renderer hoặc thay thư viện. Hatch ở lớp nền, không cho chọn, is_NotForCAD, không đưa vào model/cấu hình hay NativeDrawing. Chữ và vòng số thép/tên trục tiếp tục dùng ENUM_Color.White.

Native clip bỏ vùng is_NotForCAD, vì vậy Try_Split_Ex_Add_Preview_Regions dựng riêng phần nền cho Source: bản sao polygon nguồn được tô tạm để gọi clsRCB_PrimitiveClip.Clip_Drawing, sau cắt trả về vùng không nét/không tô và is_NotForCAD. Không sửa source input, primitive native, DIM, bounds xếp chỗ hoặc các dầm ngoài phạm vi. Palette thêm hatch sau khi đã nhận bản chia; không dùng hatch trang trí vào kiểm tra va chạm.

Kiểm chứng: 64 kiểm tra app bao gồm đủ vùng dầm/cột, geometry frozen, cache pan/zoom, Designer measured preview, áp lại palette không nhân đôi, renderer thật clip nét/chấm khỏi lỗ rỗng và ngoài biên, đoạn chia có vùng cột/hatch nhưng NativeDrawing không có hatch, glyph trắng và Light/Dark giữ nguồn. Hồi quy 297 kiểm tra chia và 193 DIM/bố trí đạt. Core/RCB/ODA build Debug đạt, còn cảnh báo shared reference/lambda sẵn có. Đã xem ảnh WPF thật tại kcs_rcb_app/Tests/artifacts/revit-palette/revit-concrete-hatch-detail.png và revit-concrete-hatch-split.png. Chưa xác nhận DWG native. Không sửa thư viện chung/KSD, không thêm hatch native vào đầu ra CAD.


### Triển khai nhãn tỷ lệ phương án D trên Main — 31/10/2026

- Đã triển khai nhãn hai dòng ở góc trên trái vùng: tên HÌNH DỌC/MẶT CẮT nhỏ, tỷ lệ hiệu lực dạng 1:N lớn màu trắng, vạch nhấn xanh nhạt bên trái. Hai nhãn luôn hiển thị khi có hai vùng bản vẽ, kể cả chưa click hoặc đã bỏ chọn; dầm RBS chỉ có nhãn mặt cắt tương ứng.
- Control nhập giữ điều kiện riêng: chỉ hiện khi click đúng vùng, sửa tỷ lệ vùng đó bằng Enter. Chọn danh sách hoặc click ngoài vùng ẩn control và viền chọn nhưng giữ nhãn. Nhãn dùng chung quy tắc lấy tỷ lệ hiệu lực với control, cập nhật sau khi nhận kết quả dựng mới; giữ hai tỷ lệ độc lập.
- Dùng bounds vùng đã có cho hình gốc và bản chia, cùng dầm nguồn; không thay hình học, bounds dữ liệu hoặc model khi vẽ nhãn. Nhãn là lớp hiển thị Main, không thêm chữ vào dữ liệu bản vẽ hoặc payload CAD. Vị trí theo pan/zoom, cỡ chữ giữ theo DIP và có clip viewport; Fit dùng khoảng đệm 56 DIP khi có nhãn để chứa phần nhãn cao 46 DIP.
- Kiểm chứng: build Debug kcs_rcb_app đạt. Run-BeamScaleMainTests.ps1 đạt 68 kiểm tra, gồm nhãn trước click/sau bỏ chọn, glyph WPF thật, hai tỷ lệ độc lập sau Enter, pan/zoom, bản chia, RBS, dữ liệu bản vẽ không đổi và rollback. Run-MainLayoutTests.ps1 đạt bốn kích thước Main và Full/Single với bản chia chưa đủ tầng. Bộ kiểm tra phím tắt bổ sung hiện dừng bởi NullReferenceException trong MainShortcutsTests.Main; không công bố bộ này đạt trong lượt nhãn D và chưa dùng nó để kết luận hành vi phím tắt.
- Đã xem ảnh từ renderer sản phẩm thật: kcs_rcb_app/Tests/artifacts/scale-D-production/main-D-always.png (control ẩn), main-D-elevation.png và main-D-sections.png (control đúng vùng). D1 minh họa dài 10 m, hình dọc 1:25 và hàng ba mặt cắt 1:40; không sửa tệp dự án người dùng. Không sửa KSD hoặc thư viện dùng chung. Phạm vi kiểm chứng là Main WPF, không phải DWG native.

## Giữ đủ gối tại điểm chia — đã triển khai 31/10/2026

- Thay thế trạng thái chỉ xem trước ở mục trước: chế độ Tại trục giữ Clip logic tại tim trục cho kiểm tra thép 200 mm, trục và xác định mặt cắt. Vùng hình thực mở rộng tới mép trái gối − 6 × tỷ lệ ở đầu đoạn và mép phải gối + 6 × tỷ lệ ở cuối đoạn. Mép lấy từ SupportRegions thực; không đoán gối đối xứng hoặc đổi model.
- Cả hai đoạn giữ đủ hình gối và DIM bề rộng gối. Hình bê tông, thép và vùng nền preview được cắt theo vùng mở rộng; break line đặt tại biên mới. Các DIM nhịp/đai, trục và nhóm mặt cắt vẫn theo khoảng logic để không thêm nhịp giả do phần hình lặp.
- Ghi chú thép dọc được tách nguyên hàng trước khi cắt hình. Chân chỉ gốc xác định đoạn sở hữu theo khoảng logic từ tim trục, nên phần gối lặp không tạo nét ghi chú rời ở đoạn bên cạnh. Kiểm tra đủ chữ, vòng và nét trong vùng vật lý. Nếu cụm vượt biên, dùng bộ đặt ghi chú dùng chung để giữ đủ cụm và đặt chân chỉ trên đúng mảnh thép còn thấy.
- Kiểm tra bounds/nét/chữ sau dựng bao gồm phần gối lặp và phần nhô ngoài gối. Không đủ B/H thì thử phương án nhiều đoạn hơn hoặc bỏ qua theo cơ chế lỗi hiện có; không nhận đoạn vượt khung. Chế độ Tự do giữ nguyên phạm vi cắt cũ.
- NativeDrawing dùng chung cho DrawingVisual và xuất KSD, nên không cắt lại phần gối về tim trục ở backend. Không sửa thư viện chung hoặc KSD.
- Core/kcs_rcb_app/ODA build Debug thành công. Hồi quy tại trục/tự do đạt 309 kiểm tra, gồm tỷ lệ 20/25/30, gối 300 mm, gối 600 mm lệch trục 150/450, đủ DIM hai phía, vị trí break line trong payload CAD và trường hợp phải tăng số đoạn khi khung thiếu chỗ. Hồi quy trình bày DIM đạt 193 kiểm tra. Đã xem ảnh DrawingVisual thật sau thay đổi; chưa kiểm chứng DWG trực tiếp trong KSD.

## Sửa lỗi chia D1 gần nhất — 01/11/2026

- Fixture `Tests/Fixtures/D1-split-bottom-dim-project.json` chụp dự án được chọn trong ProjectSelection: tầng `02 - Type1`, dầm D1 bốn nhịp 5000 mm, B/H 300/500, khung B297/H210, tỷ lệ 25, Margin/Gap 0, chia tại trục. Không sửa tệp dự án người dùng.
- Lỗi ban đầu: hai DIM thép đáy 50/100 mm kề nhau chắn chữ/chân của nhau. Dịch cả hai ra xa cùng phía không giải quyết được; việc đẩy mỗi DIM ra ngoài toàn bộ drawing còn làm tăng chiều cao không cần thiết.
- Bộ giải giữ hướng đặt ban đầu, dùng phần chiếm chỗ của đúng cụm gây va chạm để tách tầng. Với hai DIM thép đáy mà chữ native của mỗi DIM phủ qua trạm đo của DIM kia, thử hai phía đối nhau. Khi chân đứng gặp chữ cố định, thử phía ngược với hàng thực tế; không kéo dài chân xuyên qua chữ. Khi hai nét DIM giao nhau, chọn hàng ngang để đặt ngoài chân gây giao. Mỗi lần dịch vẫn chạy lại kiểm tra đầy đủ và có giới hạn số lượt; không bố trí được thì trả lỗi, không nhận drawing dựng dở.
- Bounds hàng DIM loại riêng chân gióng nhưng đo toàn bộ chữ, đường đo, dấu đầu và ghi chú sở hữu bằng footprint renderer thật. Bộ lọc va chạm lấy bounds từ cùng footprint của tất cả primitive, gồm transform glyph và bề dày nét; không dùng bounds chữ chưa phản ánh transform để loại sớm cặp cần kiểm tra. Giữ nguyên các ngoại lệ tiếp xúc đầu DIM hiện có; không mở ngoại lệ xuyên chữ hoặc bỏ cặp va chạm.
- Chỉ dịch hàng/ghi chú sở hữu bằng Move_Rows; giữ điểm đo, giá trị, style, hệ số và tỷ lệ của DIM. D1 ở thiết lập đã lưu chia được thành bốn đoạn, bounds nới 100 mm vẫn vừa khung. Đối chiếu toàn bộ 85 DIM trong bốn đoạn với DIM native của nguồn: không lệch điểm đo hoặc giá trị hiển thị; style/hệ số/tỷ lệ được giữ. JSON dự án không đổi.
- Trạng thái của lượt sửa trước: hàng DIM/chân gióng được bố trí riêng từng đoạn, chưa đồng bộ với nguồn. Trạng thái này được thay thế bởi mục đồng bộ triển khai tiếp bên dưới.
- Kiểm chứng: core build Debug đạt; 184 assertion trên D1 thật, gồm ca âm tái hiện 100/50 và kiểm tra glyph độc lập với mọi DIM/đối tượng thường trong từng đoạn. Hồi quy trình bày 193, trục/tự do 309, khe chân DIM dưới 1584, thép tách rời 2452 kiểm tra đạt. Bộ SplitDrawing của app vẫn lỗi ngay fixture ban đầu ở cả DLL trước sửa và DLL mới; không ghi bộ đó là đạt.
- Giới hạn còn lại: thử cùng D1 ở tỷ lệ 20/30 vẫn có ca không tìm được bố cục, giữ kết quả lỗi thay vì bỏ kiểm tra. Không khẳng định sửa mọi tỷ lệ. Đã xem ảnh WPF renderer thật của bốn đoạn ở tỷ lệ 25; chưa kiểm chứng DWG trực tiếp. Ảnh tổng hợp để xem chi tiết tại `Tests/artifacts/split-bottom-dimension/D1-four-parts-review-25.png`; đây là bố cục ảnh kiểm tra 2×2, không đổi cách xếp vùng sản phẩm. Không sửa KSD hoặc thư viện chung.

## Đồng bộ vị trí DIM giữa dầm gốc và dầm chia

- Trạng thái ban đầu của lượt đồng bộ: Main và bản xuất gọi chung `Try_Arrange_Source` trước khi ghép tên/mặt cắt. Theo yêu cầu tiếp, bước này đã được chuyển xuống lõi `molRender.RCB_Render` để Designer cũng nhận cùng kết quả, như mục dưới.
- Nguồn được sao chép sâu trước khi di chuyển; các DIM liên tục được tách thành khoảng native bằng adapter hiện có. Chỉ chuẩn hóa một lần khi cùng một instance DIM bị thêm hai lần; hai DIM độc lập trùng hình học vẫn được giữ và kiểm tra/bố trí. Giữ nguyên primitive bê tông/thép, vùng nền preview và dữ liệu vật lý. Nguồn đã hợp lệ được giữ bố cục, không đẩy hàng lại không cần thiết.
- Chỉ có một lõi `Try_Create_Ex_Resolve_Dimensions` dùng renderer/footprint thật. Khi hai gốc DIM khác cao độ làm việc đẩy hàng ra xa lặp lại, thử phía đầu gốc của chân đang chắn; chỉ nhận vị trí thử cùng phía đặt và vượt được kiểm tra với hình học/ghi chú cố định. Không dùng vị trí thử để đưa DIM vào bê tông/thép/chữ, không giảm hoặc bỏ kiểm tra.
- Nhánh sản phẩm `Try_Extract` lấy đoạn từ nguồn đã bố trí: kế thừa hàng, chân, phía đặt, style, tỷ lệ và cụm ghi chú; không chạy lại bộ giải riêng hoặc dịch vòng trục độc lập. Sau cắt vẫn kiểm tra toàn bộ chữ/nét; sau thêm tên và nét ngắt kiểm tra lại trước nhận đoạn, rồi kiểm tra bounds nới 100 mm/vừa khung. Nếu không hợp lệ thì thử phương án chia khác hoặc báo lỗi; không trả đoạn dựng dở.
- **Lịch sử, đã được thay bởi chốt “DIM giao biên: kẹp đầu tới điểm cắt, giữ chữ gốc” ngày 03/11/2026:** DIM nằm trọn trong đoạn giữ cả điểm đo và số hiển thị gốc. Quy tắc cũ với DIM đi qua biên chia cho renderer tính số đo khoảng còn lại: ví dụ khoảng 0–10000 sau lấy đoạn 0–5000 hiển thị 5000, không giữ nhãn 10000 trên hai điểm đã bị cắt. DIM có giá trị thay thế khác số đo tự động không được cắt: báo lỗi và yêu cầu phương án giữ đủ khoảng đo. Không tự viết renderer hoặc quy tắc định dạng/đo mới.
- D1 từ fixture gần nhất ở B297/H210, tỷ lệ 25, Margin 0 chia được bốn đoạn. Đối chiếu 85 DIM: Main gốc sau trừ RenderOrigin, nguồn cục bộ và cả bốn đoạn trùng điểm đo/số hiển thị/hàng DIM/chiều dài chân/phía đặt; style/hệ số/tỷ lệ giữ nguyên. Payload CAD giữ các thuộc tính này sau cộng Offset. JSON dự án và danh sách thanh vật lý trùng trước/sau.
- Kiểm chứng bản build: 1169 assertion đạt, gồm đối chiếu D1 ở bản xuất, Main dựng mới, cache dùng lại và snapshot mở dự án; trong đó có 17 kiểm tra tập trung về cắt 10000/5000, nhãn thay thế, DIM lặp/độc lập và hai DIM gối 150 ở tỷ lệ 40. Hồi quy trình bày 193, trục/tự do 309 và thép tách rời 2452 đạt. Bộ SplitDrawing của app vẫn lỗi ở fixture mở đầu như DLL trước sửa; không ghi bộ đó là đạt. Source/ảnh kiểm tra: `Tests/SplitBottomDimension.Tests.cs`, `Tests/artifacts/sync-main-preview-final.log`, `Tests/artifacts/sync-dim-unit.log`.
- Đã xem ảnh renderer WPF thật: `Tests/artifacts/split-bottom-dimension/D1-original-vs-split-25.png` so hai vùng ở cùng tỷ lệ/mốc bê tông; `D1-four-parts-review-25.png` xem đủ bốn đoạn. Ảnh đối chiếu không thay đổi cách xếp vùng của sản phẩm. Chưa kiểm chứng DWG trực tiếp; không sửa KSD/thư viện chung. Ca D1 tỷ lệ 20/30 vẫn báo không tìm được bố cục; bộ DrawingScale cũng chưa đạt ca dầm mặc định ở tỷ lệ 40 do DIM gối 150 với DIM thép dọc 5000 còn va chạm. Giữ lỗi, không bỏ kiểm tra hoặc khẳng định hỗ trợ mọi tỷ lệ.

## Dùng chung bước bố trí DIM cho vDesign, Main và bản chia — 02/11/2026

### Quy tắc bắt buộc cho pipeline render chung

- Khung xem mặt cắt phía dưới Designer xếp mặt cắt rồi đến chi tiết joint trên một hàng. Sau khi sao chép hình nguồn và ghép joint, `Arrange_Section_Preview` đo bounds thực của từng cụm gồm hình, chữ và DIM; tịnh tiến nguyên cụm để cùng mép trên, khoảng hở bằng 4 lần chiều cao chữ của tỷ lệ hình dọc và tâm toàn hàng tại X=0. `FitSectionDrawing` dùng cùng phép đo bounds để căn giữa cả hàng trong viewport. Giữ nguyên tỷ lệ, tọa độ tương đối trong từng hình, số hiệu, DIM và dữ liệu model; chỉ bố trí bản sao riêng của Designer khi nhận kết quả dựng mới, không đổi nguồn cache hoặc cách xếp bản vẽ đầy đủ/bản chia.
> Chốt 07/11/2026: nếu hình học và dữ liệu hợp lệ, va chạm trình bày còn lại giữa ghi chú, DIM, ký hiệu trục, tên hoặc nét bản vẽ không chặn dựng hình. Bộ bố trí vẫn ưu tiên vị trí hết va chạm. Khi hết ứng viên phù hợp, giữ đủ đối tượng, giá trị và điểm đo, rồi hoàn tất các bước dựng còn lại. Giữ kiểm tra vị trí chân chỉ trên thép/đai, biên đoạn và sức chứa khung. Quy tắc này thay chính sách chặn va chạm trình bày ở các mốc cũ bên dưới.

> Chốt 05/11/2026: bỏ kiểm tra va chạm DIM–DIM, gồm chữ và nét của hai DIM độc lập. Giữ kiểm tra va chạm ghi chú với DIM bằng renderer hiện có. Quy tắc này thay các yêu cầu và ngoại lệ tiếp xúc giữa hai DIM ghi ở các mốc trước.

> Ngoại lệ theo yêu cầu trực tiếp ngày 03/11/2026: vẫn nhận chế độ tách thép khi chữ/DIM/ghi chú của phần `RCB_DETACHED_` còn va chạm. Không áp dụng ngoại lệ này cho cặp đối tượng thường hoặc lỗi dữ liệu/hình học/khung. Chi tiết ở mục “Cho phép va chạm khi tách thép” bên dưới; quy tắc chặn mọi va chạm ở các mốc trước được thay trong đúng phạm vi này.

- Chốt 03/11/2026: mọi DIM mới phải được tạo qua `Add_DIM`/`Add_DIM_X`/`Add_DIM_Y` có sẵn trong `kcs_drawingvisual`; không tự khởi tạo `cSTR_DrawingDIM` tại RCB. Caller chuẩn bị dữ liệu đo và bổ sung style, hệ số, chữ/metadata sau khi API chung thêm DIM. Sao chép DIM đã có khi ghép/cắt vẫn phải giữ contract nguồn. Quy tắc áp dụng cả sơ đồ chọn thép và tiết diện RBS, không thay pipeline bố trí/kiểm tra hoặc tự sửa thư viện chung.

- Bổ sung tối ưu DIM ngày 03/11/2026: được giữ bounds native và phép giao WPF theo cặp Geometry đã Freeze, đúng thứ tự toán hạng và môi trường. Mỗi lượt vẫn xét đủ đối tượng/cặp có thể va chạm và quy tắc parent/metadata/tiếp xúc hiện tại; không dùng kết quả hình học như cache lỗi/kết luận hợp lệ. Dịch/đổi chữ/nét phải tạo footprint tương ứng mới; geometry mutable không memo. Bố trí trục/cụm và các backend tiếp tục cùng lõi. Kiểm chứng và giới hạn tại `Tests/DIM_GEOMETRY_CACHE_PERFORMANCE.md`.

- Bổ sung 03/11/2026: nếu DIM vừa dàn hàng va nhãn/vạch mặt cắt đã đặt trước đó, dùng lại lõi bố trí nhãn mặt cắt để dịch cả cụm theo Y, giữ trạm X/nội dung/font/cỡ chữ/chiều dài vạch. Phải đo và kiểm tra toàn bộ sau dịch; bỏ cache lỗi của bộ giải khi phần cố định đã đổi. Không đổi số đo/điểm đo DIM hoặc thêm ngoại lệ xuyên chữ. Quy tắc nằm trong pipeline nguồn, không thực hiện riêng ở Main/bản xuất. Ca hồi quy và giới hạn tỷ lệ 30 tại `Tests/SECTION_LABEL_DIM_REPAIR.md`.

- vDesign, Main, bản xuất và nguồn chia phải dùng chung pipeline: dựng hình học/thép → dựng ghi chú → bố trí DIM/trục → kiểm tra va chạm → nhận kết quả/cache. Áp dụng cả dầm tiêu chuẩn và mẫu đơn giản. Không sao chép hoặc tạo nhánh thuật toán bố trí DIM riêng theo View/backend.
- Bước bố trí nằm ở lõi render trước điểm nhận cache. Main/preview chỉ sao chép kết quả đã nhận để ghép tên, mặt cắt, đường chuẩn và phần tương tác; không chạy lại bước bố trí DIM. Cache dùng lại hoặc snapshot phải chứa kết quả hợp lệ từ cùng pipeline, không được sửa ngược bản chụp nguồn.
- Bản chia kế thừa hàng DIM, foot, phía đặt, style và tỷ lệ từ nguồn; không tự dịch hàng để né lỗi. Khoảng đo nằm trọn giữ nguyên; DIM giao biên của đoạn được kẹp đầu vượt biên tới điểm cắt thực, vẫn giữ chữ/giá trị gốc theo chốt mới ngày 03/11/2026. Chỉ thay tọa độ trình bày trên bản sao đoạn chia; không thay DIM dầm gốc.
- Phần riêng của View không được thay hình học/cốt thép hoặc tọa độ DIM đã bố trí. Có thể ẩn ID trục trên ở Main, thêm làn tương tác ở vDesign, ghép tên/mặt cắt/nét ngắt ở đầu ra tương ứng; sau thay đổi làm đổi phần chiếm chỗ phải đo lại và kiểm tra các đối tượng liên quan.
- Giữ đầy đủ kiểm tra hình học và va chạm bằng footprint renderer thật. Không thu nhỏ chữ, xóa DIM/nét, đổi số đo hoặc nới khung/khe hở để nhận kết quả. Lỗi ngoài các ngoại lệ trình bày đã chốt trả qua `msg_error`. Giữ dữ liệu dự án và bản chụp hợp lệ trước đó khi dựng thất bại.
- DIM đứng đo độ nhấn Type1 vẫn được nhận khi va vùng hoặc nét biên thân dầm có định danh Beam. Giữ trị số, điểm đo, vị trí DIM và kiểm tra va chạm ghi chú. DIM đứng Type 3 có ngoại lệ trình bày riêng tại [Bố trí DIM đứng Type 3](#bố-trí-dim-đứng-type-3).
- Mỗi lần sửa pipeline phải đối chiếu DIM giữa vDesign, Main dựng mới/cache/snapshot, bản xuất và bản chia theo cùng mốc/tỷ lệ; kiểm tra cả số đo/điểm đo lẫn vị trí hàng/foot/style. Có ảnh renderer thật và ghi rõ ca đạt/giới hạn còn lại. Không coi một ca D1 đạt là đã bảo đảm mọi dữ liệu/tỷ lệ. Tuyệt đối không sửa KSD; sửa thư viện chung phải tuân theo quy trình xin ý kiến trong `AGENTS.md`.

### Chân chỉ ghi chú thép I trên Type 2

- Với bậc đứng, ghi chú I/M lớp trên ưu tiên thân ngang của đúng mảnh theo cao độ bê tông mỗi phía. Khi một thanh có thân đúng cao độ trong khoảng đang ghi, bỏ phần neo của mảnh khác lấn sang khoảng đó. Chân chỉ bám thân ngang, kể cả khi mảnh kết thúc bằng móc đứng ở bậc.
- Với ghi chú I đứng riêng của lớp trên, khi mảnh có đoạn ngang nối trực tiếp với đoạn xiên trong khoảng đang ghi, chọn đoạn ngang đó và ưu tiên điểm ở ba phần tư chiều dài đoạn trong khoảng. Dịch để tránh va chạm vẫn giữ chân chỉ trong đoạn ngang đã chọn.
- Giữ định danh mảnh, quy cách và số hiệu. Mảnh không có đoạn chuyển tiếp phù hợp và nhóm I/M ghép dùng quy tắc bố trí hiện có.
- Với vùng nhấn cục bộ có hai mép cùng độ sâu, ghi DIM đứng ở mép hạ. Giữ trị số, điểm đo và vị trí của DIM đó. Các bậc độc lập giữ cách ghi DIM hiện có.

### Cụm ghi chú I và M lớp trên Type 4

- Ưu tiên đoạn thép ngang theo cao độ mặt bê tông của từng bậc. Trong cùng nhịp, mảnh đã có ghi chú được nhận diện bằng ID thanh và chỉ số mảnh. Khi hai mảnh I/M có đoạn ngang chung, xếp I trên M. Mảnh M đứng riêng dùng hàng gần dầm.
- Chọn điểm ưu tiên trong đoạn ngang về phía dốc, chừa thêm khoảng trên bậc thấp. Mọi lần dời dùng kiểm tra va chạm và chân chỉ của bộ bố trí chung. Giữ DIM đo chênh bậc và hình học thép.

### Cụm ghi chú I và M ở hai bậc Type 3

- Với Type3 ngoài mẫu giật lên có gối kê trái, khi I và M cùng phủ toàn nhịp, ưu tiên thân ngang đúng cao độ từng bậc. Nhận diện ghi chú lặp theo ID thanh và chỉ số mảnh. Hai mảnh có khoảng ngang chung dùng một cụm, còn mảnh đứng riêng dùng hàng gần dầm.
- Khi mảnh I nối từ nhịp bên còn có đoạn ngang chung với mảnh M cần ghi ở nhịp hiện tại, ghi đủ I và M trong cụm chung. Kiểm tra trùng trong từng nhịp theo định danh mảnh đã thực sự được ghi.
- Chọn mốc trong khoảng ngang khả dụng để chừa chỗ cho K/K3. Bộ bố trí chung kiểm tra lại chân chỉ và va chạm. Giữ điểm đo và trị số DIM bậc và chiều cao.

### Chân chỉ ghi chú giữa thanh chống phình

- Đầu thanh chống phình nằm trong khoảng bảo vệ quanh móc đứng hoặc đoạn xiên của thép dọc được rút ngang đến biên khoảng bảo vệ `A_BV` (30 mm). Dùng khoảng cách ngắn nhất đến đoạn thép hữu hạn trên mặt đứng. Chiều dài cuối dùng cho ghi chú, thống kê và hình 3D.

- Xác định thanh theo định danh hàng. Ưu tiên đặt chân chỉ tại trung điểm của thanh đã dựng, dịch đồng bộ nét chỉ, chữ và vòng số hiệu. Nếu vị trí giữa thiếu chỗ, thử cột dự phòng trên thân qua bộ bố trí hiện có.

### Tách cụm ghi chú dưới ở bậc cao Type 4

- Cụm K/K3 dưới bậc cao ưu tiên dời khỏi dốc 10 mm trên bản vẽ, tối đa một phần tư khoảng thân ngang chung. Bộ bố trí kiểm tra chân chỉ đúng mảnh và va chạm trên từng ứng viên. Cụm I/M liền kề dùng luồng bố trí hiện có.

### Trạng thái triển khai và kiểm chứng

- Đã chuyển bước bố trí vào `molRender.RCB_Render`, sau dựng hình/ghi chú/thép tách rời và trước `cache.Accept_Render`. Cả nhánh dầm tiêu chuẩn và nhánh mẫu dầm đơn giản đều gọi `RCB_Render_Ex_Arrange_Dimensions`: bổ sung lớp lót trên đầu ra rồi gọi cùng lõi `Try_Arrange_Source`. Các kiểm tra đầu vào, tính thép, hình học và bố trí native vẫn được giữ.
- Main preview, Main có cache/snapshot và bản xuất chỉ sao chép sâu kết quả đã bố trí rồi ghép tên/mặt cắt/đường chuẩn; đã bỏ lần bố trí DIM riêng tại FloorRenderer và PreviewRenderer. Designer không vẽ thêm lớp lót lần hai. Bản chia tiếp tục kế thừa hàng/foot/phía đặt từ nguồn và kiểm tra lại sau cắt/tên/nét ngắt.
- Giữ ID trục trên để Designer chọn/sửa trục. Khi cần, lõi trục hoàn chỉnh nâng vòng/nhãn trên ra ngoài footprint nội dung, giữ nguyên X/Z/định danh, rồi mở dài đầu trên của đường trục tương ứng. Khi ẩn ID trên ở Main, rút đầu đường trục đến đỉnh đường gióng DIM trên cao nhất tại đúng tim trục nếu có. Đỉnh đường gióng lấy từ renderer DIM chung. API `Try_Place` năm tham số giữ nguyên contract cũ; nhánh đầy đủ được dùng trong pipeline chung.
- Kết quả D1 1:25 đạt 1651 assertion: 85 DIM có cùng điểm đo/giá trị/hàng/foot/phía đặt/tỷ lệ giữa API dựng Designer, Designer cache lạnh/ấm, Main bản xuất, Main cache/snapshot và bốn đoạn. Observer xác nhận cache bê tông có hit và bước `Render.Dimensions.Layout` chạy đúng một lần mỗi lượt render Designer. Snapshot startup, JSON dự án và danh sách thanh vật lý không bị thay đổi; layout lỗi không đi qua điểm nhận cache.
- Đã build core và app thành công tại `bin/DesignerDimSharedReview` và `kcs_rcb_app/bin/DesignerDimSharedReview`. Debug ban đầu thiếu DLL phụ thuộc/EXE; build kiểm tra dùng bộ DLL sẵn có từ LowerDimGapReview trong thư mục output riêng, không build/sửa nguồn thư viện chung. Hồi quy chia trục/tự do 309 và trình bày 193 đạt. Bộ AxisLayout còn dừng ở ca tích hợp khung 1:20: bounds 5840 mm lớn hơn vùng dùng được 5740 mm; không nới khung để đạt test. Bộ DetachedBars cũ còn dừng ở ca DIM gối 150/DIM thép dọc 5000 khi kiểm tra layout đầy đủ; không ghi các bộ này là đạt toàn bộ.
- Ảnh renderer thật ba vùng cùng tỷ lệ/mốc: `Tests/artifacts/designer-common-dimension/D1-designer-main-split-25.png`. Báo cáo: `Tests/artifacts/designer-common-dim.log`; hình đủ bốn đoạn tại `Tests/artifacts/designer-common-dimension/D1-four-parts-review-25.png`. Chưa kiểm chứng DWG trực tiếp; không sửa KSD/thư viện chung. Các giới hạn tỷ lệ/bố trí đã ghi ở mục trước vẫn chưa được chứng nhận giải quyết.


### Giữ bản vẽ khi render lỗi

- Designer, Main và RBS chỉ nhận bản dựng thành công. Nếu lỗi, báo lỗi bằng toast và giữ bản vẽ, dữ liệu đã nhận, lựa chọn và viewport. Designer chỉ ghi bước Undo khi nhận lần sửa thành công.
- Khi mở dữ liệu chưa từng dựng thành công, giữ canvas hiện tại và từ chối kết quả lỗi. Bản xem chẩn đoán không còn hiển thị trên ba cửa sổ.

## Ghi chú thép tại biên chia Tự do — 02/11/2026

Mục này lưu cách bố trí lại ghi chú của phiên bản trước. Bản hiện hành lấy ghi chú theo chân chỉ và giữ nguyên bố cục nguồn theo mục [Xếp bound theo điểm đổi chiều cao](#xếp-bound-theo-điểm-đổi-chiều-cao--18112026).

- Chỉ nhánh Free tách các cụm I/M và K/K3 khỏi bộ cắt primitive. Giữ nguyên cụm nguồn còn trọn, có chân chỉ trong đoạn và không va chạm; cụm sát biên được dựng lại nguyên chữ, vòng và đường dẫn. Mảnh thép còn thấy nhưng chưa có ghi chú được bổ sung từ mẫu nguồn theo ID thanh/mảnh, không suy liên kết từ số hiệu trùng nhau.
- Dùng lại bộ gom cụm, chọn điểm trên thân mảnh và Draw_Rebar_Note hiện có. Giữ nguyên chuỗi số hiệu/quy cách, số lượng, đường kính và metadata. Khi chỉ còn một lớp, giữ đúng tầng gốc của hàng đó. Với đuôi thanh ngắn, cho dịch phần chú thích vào trong và nối xiên về điểm thật trên thân thép; không thay hình thanh, móc, cung uốn hoặc tạo neo mới.
- Chữ/vòng/đường dẫn phải nằm trọn theo X trong đoạn. Kiểm tra footprint thật với DIM native đã khai triển, trục, tên và ghi chú độc lập; giữ tiếp xúc hợp lệ giữa hai vòng cùng cột. Kiểm tra lại sau ghép tên/nét ngắt và trước nhận bounds. Không tìm được bố cục thì trả msg_error và không trả drawing dựng dở. Ngữ cảnh renderer được khóa, sao chép thiết lập và phục hồi bằng clsRCB_RenderContext.
- Phần hình và DIM vẫn dùng nguyên Try_Extract hiện có; không đổi thuật toán chọn biên, giá trị/điểm đo, hàng DIM hoặc nhánh Tại trục. Không sửa KSD, ODA hoặc thư viện dùng chung.
- Bổ sung 06/11/2026 cho dầm có nhịp Type 3: khi đã thử dịch X mà cụm vẫn bị chặn, bộ chia thử dời chữ, vòng và đầu đường dẫn ra xa bê tông theo tối đa bốn nấc bằng chiều cao chữ. Mỗi ứng viên giữ chân chỉ và stick tại vị trí đã chọn trên thân mảnh. Chỉ nhận ứng viên nằm trong biên X và qua kiểm tra va chạm cùng kiểm tra khung hiện có. Ca kiểm chứng xử lý được đuôi thép dưới sát DIM và nhãn mặt cắt, đồng thời giữ chuỗi DIM trên.
- Core Debug build đạt. Tests/Run-SplitNotesTests.ps1 đạt 1618 assertion: mẫu 4 nhịp 5000 mm, B300/H800, 1:25, thép trên gia cường tại gối, dưới tại nhịp; ba đoạn giữ các biên 6937.6708984375 và 13900 mm. Hai biến thể biên ±75 mm và trường hợp khung không thể chứa nguyên ghi chú được kiểm tra. Đối chiếu toàn bộ primitive ngoài ghi chú với bộ cắt cũ trùng JSON, gồm hình thép và DIM native; dự án/model/cache nguồn không đổi. Số assertion không phải số ca hình học độc lập.
- Hồi quy cuối: trình bày DIM 193, polyline/cung thép 113, chia trục/Tự do 309 và I/M 636086 assertion đạt. Đã xem ảnh renderer WPF thật của cả ba đoạn từ DLL mới tại C:/Users/Admin/.codex/visualizations/2026/10/29/01a18669-21ad-7403-b729-1d7a28a300a7/beam-4span-free-notes-after-20261102. Chưa kiểm chứng DWG native; không khẳng định giải được mọi dữ liệu/tỷ lệ.
## Chia nhiều dầm bằng 2–4 worker độc lập — 02/11/2026

- Try_Split phân phối động từng dầm vào tối đa 2–4 tiến trình STA riêng; mỗi tiến trình gọi đúng Try_Split_Ex_Beam hiện có. Dùng lại tiến trình trong lô, kết thúc lô thì đóng pipe/worker. Máy 12 CPU logic dùng tối đa 4; không tạo một tiến trình cho mỗi dầm.
- Caller chụp model, thiết lập, ghi chú, cấu hình KCS, ngôn ngữ/culture và NumberFormat thực tế; giữ tùy chỉnh dấu thập phân Windows. Bắt tay xác minh MVID của core, đối chiếu RequestId/BeamId; native chỉ nhận whitelist kiểu vẽ. Giữ chính xác Decimal, Double của Rect/cung uốn và quan hệ dùng chung giữa mặt cắt/primitive, không chuyển thép hoặc DIM thành ảnh/hatch.
- Worker dùng nguyên renderer và mọi kiểm tra ghi chú/DIM/trục/tên/bounds đã có. Mỗi job trả cả kết quả hoặc msg_error; lỗi nghiệp vụ không thử lại bằng cách nới/bỏ kiểm tra. Lỗi pipe/tiến trình được khởi động lại một lần; không có kết quả thì ghi lỗi của dầm theo chính sách bỏ qua cũ. Parent ghép theo thứ tự nguồn, không theo thứ tự worker hoàn tất; primitive được đọc trên luồng caller, callback tiến độ cũng ở luồng caller.
- Try_Resplit dựng cả phạm vi được chọn trong một lô để dùng được worker, rồi thay đúng từng deployment tại tọa độ cũ. Dầm ngoài phạm vi và bản chụp đã chấp nhận giữ nguyên; có dầm lỗi thì không commit chia lại. Callback/điều phối lỗi dừng giao job mới và chờ các kênh đang sở hữu đóng trước khi trả lỗi.
- Worker cùng kiến trúc caller: executable x64 và x86 nằm cạnh core; kcs_rcb_app hiện ưu tiên 32-bit nên chọn helper x86. Core build tự sinh/copy helper, ProjectReference chuyển cả hai sang app. Thiếu executable hoặc host nạp DLL từ byte không có đường dẫn thì giữ nhánh tuần tự. Không gọi KSD hoặc khởi động ứng dụng RCB đầy đủ trong worker; không ghi cấu hình/dự án của người dùng.
- Đo trên 100 bản sao dầm mẫu 4 nhịp có thép chủ/đai: x86 tuần tự 150.409 s, 4 worker 59.410 s (2.53 lần). x64 tuần tự 152.949 s, 2 worker 81.678 s, 4 worker 50.763 s (3.01 lần). Lô 8 dầm 4 nhịp đủ thép trên/gối và dưới/nhịp ở x64: 356.961 s → 100.081 s (3.57 lần). Mọi lô cùng kiến trúc trùng SHA256 toàn bộ kết quả, input không đổi; chưa đo bộ 100 dầm thực tế của người dùng.
- Worker x86/x64 kiểm tra PID riêng, native/độ chính xác, culture, lỗi/crash/sai DLL, tiến độ và cleanup/chia lại. Hồi quy ghi chú 1618, chia trục/Tự do 309, DIM 193, polyline 113 đạt. Core và kcs_rcb_app Debug build đạt; đã kiểm tra đóng gói helper vào output riêng. Không sửa KSD/thư viện chung; chưa kiểm chứng DWG native. Chi tiết cách đo, giới hạn và DLL đối chứng: Tests/SPLIT_WORKERS_BENCHMARK.md.

## Mở Chỉnh sửa dầm từ snapshot Main — 02/11/2026

- Main chuyển cache preview vào Designer bằng overload mới; giữ nguyên constructor công khai cũ để caller ODA/kiểm tra tương thích. Không thay luồng Hoàn thành: CommitDesignerResult vẫn chạy bên trong Run_Project_Progress và giữ callback hiện có.
- Cache từng dầm giữ thêm kết quả Designer đã được pipeline chung kiểm tra, trước khi Main bỏ vòng trục, thêm tiêu đề hoặc dịch mặt cắt. Worker preview truyền cả snapshot này qua pipe bằng whitelist primitive hiện có; không tự dựng/đặt DIM riêng ở nhánh cache.
- Khi Loaded, Designer thực hiện cùng chuẩn hóa thép chủ/cốt đai như trước, đối chiếu lại chữ ký model/thiết lập/môi trường của cache Main rồi nhận bản sao độc lập (drawing, sections, vùng, đoạn biên, cache thép, số hiệu và model tính toán). Snapshot thiếu/hết hiệu lực hoặc chuẩn hóa làm đổi dữ liệu thì dựng lại bằng pipeline cũ.
- Bản nháp/hover/owner metadata/Undo không sửa snapshot Main hoặc dữ liệu dự án. Đổi model, tỷ lệ, cấu hình hoặc ghi chú làm mất hit theo chữ ký hiện có. Không ghi snapshot vào JSON dự án; chi phí bộ nhớ/pipe tăng do giữ thêm bản dựng Designer của phiên hiện hành.
- Bộ kiểm tra DesignerOpenCache đạt 37 kiểm tra: raw primitive/mặt cắt/DIM khớp cold render, cách ly bản sao, sửa/Undo/Redo/hủy, miss model/tỷ lệ/tầng, bổ sung cốt đai mặc định và worker thật truyền snapshot tới Designer (không gọi Render.Total khi hit). Đã xem ảnh WPF thật tại core/Tests/artifacts/designer-open-cache/designer-cache-open.png.
- Ba cặp đo cùng mẫu 4 nhịp đã có cốt đai, cùng tiến trình: cold 866,570/378,271/421,246 ms; dùng snapshot 225,709/228,874/196,168 ms. Trung vị 421,246 → 225,709 ms (giảm khoảng 46%). Mẫu warm/đã nạp DLL, không so trực tiếp với số cold startup 1,52 s; chưa đo trên dầm thực của người dùng hoặc CAD native. Cache miss vẫn có chi phí dựng ban đầu.
- Hồi quy Main hiện hành đạt với một tầng thật của bộ 60 ca: chuyển tầng/nhận worker, trường native, bounds chữ, pixel so với renderer gốc, chọn nhanh, thiết lập lỗi thời, lỗi model, RBS và đóng/hủy. Báo cáo `kcs_rcb_app/Tests/artifacts/floor-switch-60/designer-open-cache-current/after/passed.txt`. Phép so sánh với artifact `before/floor-1.json` ngày 01/11 không đạt (số primitive 3674 so với 3746 của pipeline hiện hành); không ghi phép đối chiếu lịch sử này là đạt hoặc sửa DIM để khớp artifact cũ. Đối chiếu snapshot/cold cùng pipeline hiện tại trong DesignerOpenCache đã đạt.

### Khoảng dành cho nhãn vùng mặt cắt — 03/11/2026

- Bước ghép hàng mặt cắt tại RCB_Render_Ex_Arrange_Sections dành khoảng trống trên hàng dựa vào DrawingGroup.Bounds của nhãn tỷ lệ được dựng bằng clsRCB_EditorTheme.Create_Scale_Label, cộng khoảng hở chữ. Dùng đúng tỷ lệ mặt cắt ngang, không lấy tỷ lệ hình dọc thay thế. Nhãn MẶT CẮT NGANG phải ở dưới vùng mặt cắt dọc và trên khung ngang tương ứng.
- Toàn bộ mặt cắt dịch cùng cụm; giữ DIM native, giá trị/điểm đo và bố trí bên trong. Main dùng lại cùng vector nhãn, kiểm tra chiếm chỗ sau bố trí và không tự bố trí lại DIM. Giữ cơ chế cache/worker/Progress hiện có.

### Tỷ lệ hình học mặt cắt ngang theo RCB_NET — 03/11/2026

Dầm full dùng cùng phép phóng hình mặt cắt từ mốc 25 như RBS. Trong khung 1:25, giá trị mặt cắt 50 biến tiết diện thật 300 × 500 thành 600 × 1.000 mm trong Model. DIM nhân 0,5. Trong khung 1:50, hình này chiếm 12 × 20 mm trên giấy. Khi bật hiển thị tỷ lệ ở tên mặt cắt, mẫu số tỷ lệ in bằng F × 25/S.


- Tỷ lệ ngang hiệu lực lấy override riêng của dầm, nếu không có lấy SectionDrawScale chung. Trước dựng hình, tính ScaleFactor = tỷ lệ ngang / 25 trên bản sao; không tin ScaleFactor cũ đã lưu và không nhân dồn vào model.
- Dùng nguyên renderer mặt cắt cho bê tông/thép/sàn và bố trí ghi chú/DIM. DIM đo trên hình đã scale nhưng dim_linear_factor = 25/tỷ lệ ngang và chữ số đo giữ kích thước thật. Ví dụ B300/H500, tỷ lệ 50: hình 600×1000, DIM 300/500. Thống kê lấy cấu tạo/kích thước vật lý gốc.
- Designer/Main/preview/bản xuất/bản chia nhận cùng hình học từ lõi; ghép hàng và kiểm tra bounds dùng đầu ra sau scale. RBS độc lập và preview ghi chú dùng cùng hàm quy đổi. Hệ số kích thước khung chỉ điều chỉnh không gian bố trí.
- Hồi quy và giới hạn kiểm chứng ghi tại mục cùng tên trong TONG_HOP_CHUC_NANG.md; ảnh renderer WPF không chứng nhận DWG native.
## Đổi cách thể hiện thép dọc toàn dự án từ Main — 03/11/2026

- Main → Thiết lập → Cách thể hiện thép dọc có đúng hai lựa chọn như Designer: “1 · Thép trong bê tông” và “2 · Tách thép trên / dưới”. Lệnh áp dụng cho mọi dầm full ở tất cả tầng trong dự án đang mở, không phụ thuộc dòng/tầng đang chọn. Mặt cắt RBS độc lập giữ nguyên dữ liệu.
- Dùng cờ `ShowDetachedLongitudinalBars` hiện có của từng model; không tạo thuật toán thể hiện hoặc tham số toàn cục song song. Chỉ nhận cờ khi toàn bộ bản dựng hợp lệ; không đổi B/H, cốt thép, số lượng, định danh, tỷ lệ riêng hoặc khung triển khai. Cờ được lưu cùng model bằng lệnh Lưu hiện có; đổi chế độ không tự ghi tệp dự án. Designer vẫn đọc/sửa cờ của dầm đang mở.
- Trước khi dựng, hủy preview đang chờ và khóa Main qua `Run_Project_Progress`. Tiến độ theo các bước sao chép, kiểm tra snapshot, worker dựng/kiểm tra, nhận dầm, ghép tầng và cập nhật Main; Progress đóng trong Finally và phục hồi tương tác cả khi lỗi.
- `clsRCB_LongitudinalPresentation.Try_Prepare` chỉ làm việc trên bản sao, gọi `clsRCB_ProjectOpen.Try_Prepare` để dùng nhóm worker STA 2–4 tiến trình hiện có, tự giới hạn theo CPU/số việc cần dựng. Mỗi worker có renderer riêng; không `Parallel.ForEach` trực tiếp trên biến renderer toàn cục. Một dầm hoặc host thiếu worker giữ đường tuần tự hiện có. Không bỏ kiểm tra hình học, bố trí DIM/ghi chú hoặc va chạm để tăng tốc.
- Nhận native đã kiểm tra vào cache riêng, chuẩn bị cả khung toàn tầng và từng dầm; Main dùng lại cache, không render hình học lần nữa chỉ để hiển thị. Dầm đổi cờ không dùng snapshot theo chế độ cũ. Snapshot của dầm đã cùng chế độ chỉ tái dùng khi chữ ký hợp lệ theo cơ chế hiện có.
- Sau khi mọi tầng/dầm hợp lệ mới nhận các cờ và cache trên Main. Nếu bất kỳ dầm hoặc bước nhận preview lỗi, giữ lại cờ, model, cache và bản vẽ đã nhận trước đó. Menu đọc lại toàn dự án: dữ liệu đang có hai chế độ thì cả hai mục không được đánh dấu chung; chọn lại cùng chế độ không dựng lại.
- Theo yêu cầu bổ sung, đổi chế độ tự động chia lại đúng các dầm trong bản chia đã nhận của phiên Main; không chia thêm dầm chưa chia. Lấy `PlanningSettings`/`Settings` của từng dầm, giữ cách chia, B/H khung gốc, tỷ lệ hình dọc/mặt cắt và hệ số khung theo chỉ số vùng. Không lấy thiết lập chung hiện tại để ghi đè thiết lập đã nhận. Điểm cắt/số khung được tìm lại theo phần chiếm chỗ mới; không ép dùng lát cắt cũ nếu không còn vừa.
- `Try_Resplit_Stored` chuyển thiết lập từng dầm vào cùng lõi `Try_Split_Ex_Run_With_Settings`; API chia thông thường vẫn dùng lõi này, giữ chữ ký `Try_Split_Ex_Run`/`Try_Resplit` cũ. Dùng nguyên nhóm worker chia 2–4, native DIM/ghi chú, bounds nới 100 mm và kiểm tra hình học/va chạm. Không tự bố trí DIM khác cho bản chia.
- Dựng bản gốc và chia lại trên bản sao trước commit; lấy bản gốc từ cache mới, không ghép lại hình gốc của chế độ cũ. Chỉ nhận khi mọi dầm đã chia đều thành công, không áp dụng quy tắc bỏ qua dầm lỗi cho thao tác đổi chế độ nguyên tử này. Lỗi giữ cờ thể hiện, cache, bản gốc, bản chia, chữ ký nguồn và trạng thái chưa lưu cũ.
- Progress giữ tới hết chia/ghép/hiển thị. Nếu đang xem đúng phạm vi có bản chia thì hiện ngay kết quả mới; nếu đang xem tầng khác hoặc một dầm chưa chia thì giữ phạm vi đang xem và cập nhật bản chia của tầng sở hữu. Tính chữ ký theo tầng sở hữu, không theo tầng đang chọn. Không tự ghi tệp dự án.
- Lệnh đổi chế độ lấy bản chia đang hoạt động trên Main. Khi lưu dự án, mỗi mặt bằng có bản chia còn khớp dữ liệu nguồn được ghi vào JSON. Sau khi mở, chuyển mặt bằng lấy lại đúng bản chia của mặt bằng đó.
- Triển khai ở app kcs_rcb_app và adapter thiết lập của lõi chia trong core; không đổi thuật toán render, thư viện dùng chung hoặc KSD. Kiểm chứng/giới hạn: `kcs_rcb_app/Tests/MAIN_PRESENTATION_AUTO_RESPLIT.md`. Báo cáo `MAIN_LONGITUDINAL_PRESENTATION.md` giữ mốc triển khai ban đầu.

## Quy tắc thép tách rời cùng lớp và ghi chú — 03/11/2026

- Cùng phía và cùng nhóm I/M/K/K3 dùng chung cao độ mốc thân trên toàn dầm khi các mảnh không chồng hình chiếu X. Các mảnh chồng hình chiếu X, kể cả khác thanh nguồn, được tách theo footprint nét thép trước khi đặt cả hàng. Chỉ dịch Y, giữ X và hình dạng móc/profile; chọn đoạn có hình chiếu X dài nhất làm mốc, không làm phẳng hình thép thật. Các hàng xếp theo footprint chung gồm đủ DIM/ghi chú, không xếp nối tiếp từng mảnh theo thứ tự gối.
- Cụm ghi chú gồm vòng số hiệu ở trái và nội dung NØFi (L = chiều dài CTK mm) trên một dòng, không leader/stick. Tâm ngang bounds WPF của cả cụm trùng trung điểm (Xmin+Xmax)/2 của thanh; cạnh dưới bounds cách mép nét cao nhất của hình thanh đúng 1 × DrawScale mm. Dùng chiều dài/quy cách/số hiệu của từng mảnh, không gán cứng ví dụ ② 2Ø18 cho mọi thanh.
- Nền DIM/trục được giải trước khi tách. Từ 05/11/2026, sau khi đặt xong thép tách rời, đặt lại riêng các trục theo biên trên và dưới của nội dung rồi kiểm tra toàn bộ trước khi nhận cache. DIM đầu/cuối của toàn bộ gối trong cùng lớp dùng chung một cao độ đường DIM. Kiểm tra qua SplitPresentation và footprint glyph/vòng với mọi thép/DIM/cụm khác.
- Không tự đẩy ghi chú khỏi tâm/khoảng hở để né lỗi. Không có bố trí hợp lệ thì trả msg_error và giữ snapshot. Dữ liệu dự án, cấu tạo và thống kê không đổi; Main/Designer/cache/xuất dùng cùng kết quả core. Mô tả và giới hạn kiểm chứng tại mục cùng tên trong TONG_HOP_CHUC_NANG.md.

## Móc tượng trưng của thép tách rời — 26/11/2026

- Theo phương án được người dùng duyệt, móc đứng thật ở đầu/cuối mảnh I/M/K/K3 được vẽ tượng trưng dài đúng hai lần chiều cao chữ tiêu chuẩn theo tỷ lệ hiện hành. Móc hướng lên hoặc xuống giữ đúng chiều; móc ngắn hơn 2H cũng được đưa về 2H.
- Chỉ đổi đầu móc trên bản sao primitive của hàng tách rời. Giữ thân giữa, tọa độ X, mũi xiên 45°, điểm gãy tiết diện và metadata. Đường vật lý, neo, RenderPoints, FabricationPoints, L gia công, thống kê và hình thép trong bê tông dùng dữ liệu thực.
- DIM móc bám hai đầu nét móc tượng trưng và ghi chiều dài thật từ đường gia công. Hệ số đo của DIM móc bằng chiều dài thật chia chiều dài hiển thị; giữ chữ số thật. DIM ngang tiếp tục dùng hệ số 1 và cách đặt hiện có. Ví dụ móc 400 và 650 mm đều vẽ 2H nhưng DIM vẫn ghi 400 và 650.
- Xếp hàng và đo bounds thực hiện sau khi tạo móc tượng trưng; giữ khe 2,5H giữa các lớp, quy tắc mảnh I và ghi chú theo thân ngang. Designer, Main, bản chia và native xuất nhận cùng kết quả trong pipeline.
- Quy tắc này thay thế phần yêu cầu giữ chiều cao hình móc thật và hệ số DIM móc bằng 1 ở các mục lịch sử dưới đây.

## Xếp gọn hàng thép tách rời — 10/11/2026

- Xếp từ thân dầm ra ngoài. Hai hàng thép liên tiếp cùng phía có khe đứng bằng `2,5 × Get_TextHeight(DrawScale)`, đo theo biên nét thép thực của từng hàng, kể cả móc. Khe này không tính chiều cao ghi chú. Hàng đầu lấy mốc từ phần nội dung cố định và giữ khoảng cách 100 mm mô hình với phần đó. Trục được đặt lại sau khi xếp thép.
- Các mảnh cùng phía và cùng nhóm I/M/K/K3 có phần nét thép chồng hình chiếu X được tách theo mốc thân, kể cả khác thanh nguồn. Nếu chỉ một mảnh có móc, ưu tiên mảnh đó ở dưới. Khi cùng có móc hoặc cùng thẳng, mảnh có thân ở cao độ thấp hơn làm mốc. Khi hai cao độ bằng nhau, lấy mảnh có hình chiếu X dài hơn làm mốc trước. Mảnh trên dịch lên ít nhất một chiều cao chữ cùng ghi chú và DIM. Nếu footprint móc/profile vẫn chạm hoặc chồng nét mảnh dưới, nâng thêm để giữa hai footprint có một chiều cao chữ. Mảnh thẳng đủ chỗ giữ độ lệch thân một chiều cao chữ. Hoàn tất bước tách mảnh trước khi đặt cả lớp để khoảng cách 100 mm với nội dung cố định và khe 2,5H giữa các lớp được đo từ bố cục cuối.
- Mỗi hàng dịch nguyên cụm theo Y. Một dòng ghi chú phía trên gồm vòng số hiệu, quy cách và chiều dài CTK `NØFi (L = … mm)`. Với thanh có móc, gộp các đoạn ngang nối liền cùng cao độ, căn cả cụm ghi chú theo giữa đoạn dài nhất và chừa 1 mm giấy từ mép nét đoạn đó. Khi thân chỉ có dốc, dùng đoạn có hình chiếu ngang dài nhất. Móc thật và mũi xiên ký hiệu được bỏ qua khi chọn mốc ghi chú. Khe thép cố định có thể khiến vòng số hiệu chạm nét của hàng liền kề ở một số cụm thép dưới.
- Mỗi hàng có DIM ngang từ đầu thân đến tim gối gần nhất theo X và DIM đứng từ góc gập đến đầu móc thật. DIM ngang của thép trên đặt dưới thân, của thép dưới đặt trên thân; khoảng cách từ mốc thân bằng `2 × DrawScale` mm mô hình cộng một chiều cao chữ. Với các mảnh I chồng theo X, các DIM ngang dùng đường thấp nhất của cụm thép trên hoặc cao nhất của cụm thép dưới. Tạo đúng chiều và đo đủ bounds DIM trước khi đặt cả lớp. DIM móc đặt phía ngoài đầu thanh với chân `2 × DrawScale` mm mô hình. Mũi xiên ký hiệu M không tính vào điểm đo. Giữ DIM mặt đứng còn lại, hình thanh, tọa độ X, chiều dài CTK và metadata chọn.
- WPF dùng renderer DIM chung để đặt chữ DIM ngang, kể cả đoạn đo ngắn. Preview thu gọn dấu đầu và nét gióng của DIM tách rời, đồng thời đặt chữ DIM móc phía ngoài tương ứng. Hàng thép lấy khe từ nét thép. Bản chia và bản xuất giữ điểm đo và chân DIM native. [Kiểm tra bố cục](<D:/dinhdat_2027/Test/RCB/RCB_2026/Tests/DetachedCompactLayout.Tests.cs>).

### DIM thép tách rời: chung một hàng và khe hở chân gióng — 03/11/2026

- Sau gom cùng phía và cùng nhóm I/M/K/K3, dùng bounds nét thép thật để đặt một hàng DIM phía dưới, khoảng chân theo Get_DimFoot. Set_Line_Y chỉ đổi dim_foot/phía đặt của từng DIM để cùng cao độ; giữ X/Y điểm đo tại đầu thanh và tim gối, hệ số đo 1, số đo và định danh. DIM mới nhận Get_DimStyle theo tỷ lệ riêng của DIM.
- Khi vướng, thử dịch cả hàng với bước lấy từ Get_DimSpace và chiều cao/khoảng chữ; có thể thử cả hàng phía trên phần cố định. Không tách DIM đầu/cuối hoặc các gối thành các tầng khác nhau. Nếu cả hai phía vẫn không hợp lệ thì trả lỗi, không trả hình dựng dở.
- Create_Preview trong clsRCB_DimensionLayout dùng renderer DIM chung rồi chỉ lùi đầu nét gióng một đoạn Get_DimSpace(DrawScale) từ điểm đo về phía hàng DIM. Giữ nét vượt Get_DimExt, chữ/Get_TextSpace, dấu đầu và đường DIM của renderer. Không dịch gốc đo để tạo khe hở, không sửa thư viện chung. Adapter nhận cả định danh nguồn và định danh sau tiền tố ghép tầng; đo bounds, kiểm tra, Designer/Main/bản chia dùng cùng primitive này.
- Hai DIM ngang tách rời cùng cao độ đường DIM và cùng trạm X được dùng chung nét gióng, kể cả khi gốc đo khác Y. Ngoại lệ chỉ áp dụng nét gióng với nét gióng; mọi cặp có chữ vẫn kiểm tra đầy đủ.
- Giới hạn lịch sử trước yêu cầu cho phép va chạm: dầm dốc mẫu 1, tỷ lệ 1:50, DIM đầu thanh 50 mm từng bị từ chối. Theo yêu cầu mới bên dưới, va chạm của phần tách rời không còn chặn; giữ chữ/nét/số đo, không tự tách tầng hoặc dời chữ để che lỗi.

## Cho phép va chạm khi tách thép — 03/11/2026

- Chốt: “va chạm thì vẫn tách như bình thường”. Va chạm trình bày liên quan DIM/ghi chú của thép tách rời không làm thao tác thất bại. Vẫn giữ đủ hình thanh, móc, X, số hiệu, chiều dài, chữ và DIM; không xóa nét, giảm chữ, thay điểm đo hoặc số đo.
- Quy tắc đặt trong validator dùng chung: sau khi đo giao thật, cặp có định danh `RCB_DETACHED_` được nhận; nhận diện cả sau ghép metadata Main/bản chia. Cặp DIM/ghi chú thường không có thành phần tách vẫn giữ cách chặn cũ. Bỏ bộ kiểm tra ghi chú tách riêng đang ném lỗi trùng; không tạo ngoại lệ bằng chuỗi thông báo lỗi.
- Giữ DIM cùng hàng, ưu tiên vị trí mặc định; việc nhận va chạm không có nghĩa đã dời chữ để hết va chạm. Bề rộng/cao khung, bounds nới 100, kiểm tra dữ liệu/hình học và chính sách lỗi khác vẫn giữ. Main, Designer, cache và nguồn chia dùng cùng quy tắc, giữ Progress/worker/chia lại tự động.
- D1 thực tế bốn nhịp 5.000 mm, thanh 8 K3 2Ø16: giờ tách thành công ở 1:25, giữ DIM 60/1.140 dù chữ 60 vẫn chạm nét gióng. Dầm dốc mẫu 1 có DIM 50 ở 1:50 cũng được nhận. 17 kiểm tra chính sách, 86 hồi quy chia lại và 193 native đạt; core build đạt tại MainPresentationReview. Chưa thử DWG trực tiếp, không sửa KSD/thư viện chung. Bằng chứng: `kcs_rcb_app/Tests/DETACHED_ALLOW_COLLISION.md`.
- Khe hở đã kiểm chứng trên WPF. Đầu ra xuất vẫn là DIM native mang style KCS và điểm đo thật; khe hở DIMEXO thực tế trong DWG phụ thuộc host/style, chưa được kiểm chứng trực tiếp và không được suy từ ảnh WPF.

## DIM thanh gia cường M tách rời tới đầu thân — 03/11/2026

- DIM định vị thanh M đo từ tim gối đến hai đầu thân thật, đúng vạch đỏ người dùng chỉ; bỏ mũi xiên ký hiệu M khỏi tập điểm dùng đo. Áp dụng cả M trên/dưới và từng mảnh riêng, không dùng bounds có bề dày hoặc một khoảng bù cố định.
- Dùng cờ `HasDisplayStartHook`/`HasDisplayEndHook` và `RenderPoints` của mảnh. `Get_Piece_Body_Points` tách từ quy tắc có sẵn trong `Get_Bar_Body_Intervals`; bộ ghi chú/DIM dùng chung quy tắc bỏ mũi hiển thị. Móc neo vật lý giữ nguyên, không suy cắt mũi bằng tọa độ hoặc độ dài quy ước.
- Chỉ đổi điểm đo cho M ở chế độ tách. I/K/K3 và thép chống phình giữ đầu đường vẽ như trước. Không đổi hình thanh/móc, X, CTK, số hiệu hoặc nội dung chiều dài. Giữ hàng DIM, native DIM/style và quy tắc cho phép va chạm đã chốt.
- Ca ảnh: M số 9, 2Ø16, L=3.400 mm cho DIM 1.700 + 1.700 thay 1.665 + 1.665; ghi chú L vẫn 3.400 mm. Designer/Main/cache/chia nhận cùng nguồn, không sửa riêng tại View hoặc sửa KSD/thư viện chung. Bằng chứng: `kcs_rcb_app/Tests/DETACHED_M_BODY_DIMENSIONS.md`.

## DIM chiều cao móc neo của thép tách rời — 03/11/2026

- Bổ sung DIM đứng đo đoạn neo đứng tại đầu/cuối mảnh, từ góc gập tới đầu móc như dấu đỏ người dùng chỉ. Áp dụng các nhóm thép và hai phía trên/dưới; móc trái đặt DIM bên trái, móc phải đặt DIM bên phải.
- Đọc đường thân thật qua `Get_Piece_Body_Points`, bỏ mũi M hiển thị theo cờ renderer. Chỉ xét cạnh đứng đầu/cuối có chiều cao thực; không đo mũi ký hiệu, cạnh profile giữa thanh hoặc suy chiều cao từ L thống kê/B/H. Đo bằng `Add_DIM_Y`, `Get_DimFoot`, `Get_DimStyle`, hệ số 1 và tỷ lệ hiện hành; native DIM giữ đúng hai Y đầu móc/góc gập.
- DIM ngang vẫn giữ nguyên điểm đo và quy tắc M tới đầu thân đã chốt. Khi căn cùng hàng chỉ căn DIM X; DIM Y đi cùng móc khi dịch cả hàng. Bounds của cả cụm tính đủ DIM đứng trước xếp hàng/chia khung. Giữ CTK, hình thép/móc, quy tắc chấp nhận va chạm, Progress/worker/cache/chia lại; không sửa KSD/thư viện chung.
- Ca thanh 8 2Ø16 L=1.450: bổ sung móc 250 mm, giữ DIM ngang 60/1.140. 76 kiểm tra tập trung, 67 hồi quy M và 86 chia lại đạt; đã xem ảnh renderer thật. Chi tiết: `kcs_rcb_app/Tests/DETACHED_HOOK_DIMENSIONS.md`.

## DIM thép dưới trong thân dầm: giữ hàng theo mẫu được duyệt — 03/11/2026

- Người dùng chọn chỉ sửa core và chấp nhận ảnh render có chữ 50/100 sát/chạm, nét đai đứng qua hàng DIM; yêu cầu giữ hàng của DIM 500 trong thân dầm. Quy tắc này chỉ áp dụng chuỗi `RCB_DIM_BOTTOM_REINFORCEMENT_`, không áp dụng DIM thép tách rời hoặc các DIM khác.
- Trong chế độ thép trong thân, giữ hàng DIM 500. Có thể tách tầng DIM ngắn gây chồng nếu cả chữ, đường DIM và đường gióng nằm trong bê tông thực và qua bộ kiểm tra chung. Giữ điểm đo, trị số, cỡ chữ và DIM native. Khi đường biên chia đi qua, áp dụng quy tắc kẹp đầu bản sao ở mục dưới.
- Phạm vi tiếp xúc được chấp nhận: hai DIM kề cùng chuỗi/tỷ lệ/gốc Y/hàng nội bộ và chữ DIM đó với nét đai đứng line/polyline không bulge. Không nhận khoảng đo trùng/chồng, DIM khác chuỗi, ghi chú, trục hoặc thanh dọc theo ngoại lệ này. Các kiểm tra còn lại và rollback giữ nguyên.
- Pipeline gốc/Main/cache/chia/xuất vẫn dùng cùng kết quả; không sửa KSD/ODA hoặc thư viện chung. Kết quả kiểm tra, ảnh WPF thật, dữ liệu so DLL trước/sau và các lỗi biến thể có sẵn ghi tại [BOTTOM_REBAR_ROW_ALIGNMENT](<D:/dinhdat_2027/Test/RCB/kcs_rcb_core/Tests/BOTTOM_REBAR_ROW_ALIGNMENT.md>). Không coi mẫu được người dùng chấp nhận là ảnh không có tiếp xúc chữ/nét hoặc là đã kiểm chứng DWG.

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

## Bổ sung tương thích RCBc4 — 04/11/2026

- Nhánh mở trực tiếp `.rcbc4` chuyển dữ liệu sang model trước khi gọi nguyên pipeline dựng/kiểm tra của RCB mới; không bố trí DIM riêng cho dữ liệu nhập.
- Thép chủ có thể gồm các đoạn theo gối từ quy tắc exporter RCBc cũ. Các đoạn cùng lớp phải nối tiếp phủ kín toàn tuyến, không hở/chồng; không được tự kéo một đoạn thành thanh phủ toàn tuyến khi mở Designer. Giữ kiểm tra primitive, DIM, ghi chú, cache và worker như các dự án JSON.
- Contract và hồi quy: [THUAT_TOAN_NHAP_RCBC.md](THUAT_TOAN_NHAP_RCBC.md), [RCBC_IMPORT.md](<D:/dinhdat_2027/Test/RCB/RCB_2026/Tests/RCBC_IMPORT.md>). Đây là bổ sung ánh xạ dữ liệu/kiểm tra liên tục, không đổi thuật toán bố trí bản vẽ.

## DIM mặt đứng khi tách thép trên / dưới — 05/11/2026

- Chế độ tách rời bỏ mốc đầu cắt thép khỏi chuỗi DIM trên và bỏ chuỗi DIM gia cường dưới trong thân. Nếu chuỗi trên còn mốc tim dầm phụ, tim trụ hoặc bậc bê tông Type3, dựng lại chuỗi theo các mốc hình học đó. Giữ DIM bê tông, gối, vùng đai, trục và ký hiệu cao độ. DIM riêng của thép tách rời dùng quy tắc xếp gọn hàng thép và cao độ đường DIM ở trên.
- Quyết định nhóm DIM ngay lúc dựng nguồn trong `molRender`, trước bố trí, kiểm tra va chạm và ghi cache. Designer, Main và các đầu ra chia/xuất nhận cùng nguồn. Snapshot lưu với DLL renderer cũ được dựng lại qua cơ chế chữ ký hiện có. Các DIM còn lại đi qua bộ bố trí, footprint native và kiểm tra cuối như trước.
- Kiểm tra WPF và dữ liệu chia ở 1:25 với 29 cấu hình tách rời (2–4 nhịp, B300/H500). Cả ba ca nhịp 1.500 mm từng vướng DIM 45 trong thân đã dựng và chia được. Hai ca dầm phụ/trụ còn DIM đúng tim sau khi nạp snapshot. [Kết quả và ảnh](<D:/dinhdat_2027/Test/RCB/kcs_rcb_core/Tests/artifacts/beam-note-length-matrix/detached-body-dims-report/summary.json>).

### Kéo dài trục định vị khi tách thép — 05/11/2026

- Sau khi đặt đủ hàng thép, dùng `clsRCB_AxisLayout` để kéo trục qua biên trên và dưới của các hàng theo footprint thật của thép, DIM và ghi chú. Chừa thêm 1 mm trên giấy theo phương dọc để hai đầu nét vượt qua hàng ngoài cùng. Vòng và nhãn trục nằm ngoài các hàng. Tim gối, định danh trục, loại nét và thứ tự vẽ lấy từ nguồn.
- Main, Designer và bản chia nhận cùng hình trục từ renderer RCB. Chế độ thép trong bê tông dùng bố trí trục ban đầu. Phạm vi cho phép va chạm của phần thép tách rời vẫn theo quy tắc đã chốt.

## Bố trí DIM đứng Type 3

- Bộ bố trí dùng chung thử dời cột DIM `RCB_DIM_PROFILE_<nhịp>_TOP_STEP` theo hai hướng khi vị trí ban đầu có va chạm. Mỗi vị trí thử dùng footprint renderer thật của chữ, đường đo và dấu đầu. Hai chân gióng vẫn nối với điểm đo ban đầu. Vị trí gần được thử trước, tối đa tám bước mỗi hướng với bước bằng nửa khe bố trí theo tỷ lệ.
- Chỉ đổi `dim_foot` và `dim_side`. Giữ nguyên tọa độ hai điểm đo, số đo, style, tỷ lệ và hình thép. Nếu hết vị trí thử mà vẫn va chạm, khôi phục vị trí DIM ban đầu và tiếp tục dựng.
- Bộ kiểm tra bố cục chung vẫn nhận bản vẽ khi còn va chạm trình bày của DIM bậc trên, DIM chiều cao đầu nhịp hoặc DIM chênh cao đáy xiên Type 3. Lỗi hình học, dữ liệu, khung, kiểm tra cụm ghi chú và va chạm của các cặp khác xử lý theo quy tắc hiện có. Đoạn trích giữ bố cục nguồn đã nhận.

## Nhận kết quả dựng khi sửa hình học trong Designer

- Ba nút căn Dx nhịp trên mặt bằng dùng gối đầu tại `List_Support(spanIndex)` làm chuẩn. Với gối có H mặt bằng, căn mép trái lấy `Dx = H_gối / 2`, căn giữa lấy `Dx = B_nhịp / 2`, căn mép phải lấy `Dx = B_nhịp - H_gối / 2`. Mép trái/phải tiết diện tương ứng mép trên/dưới của hình chiếu joint. Gối kê đầu dầm dùng bề ngang của nhịp theo bộ dựng 3D hiện có. Loại gối chưa có bề ngang mặt bằng không được suy từ H mặt đứng khi căn mép. Giá trị Dx là một số cho toàn nhịp, có thể nằm ngoài khoảng 0–B khi gối rộng hơn dầm. View gửi qua `ApplyCurrentGeometry(spanAxisRequested:=True)` để chỉnh riêng nhịp và đi qua pipeline nhận thay đổi hiện hành.
- Console đỡ dầm chỉ đặt tại hai gối ngoài cùng. H gối đầu lấy H tiết diện nhịp đầu, H gối cuối lấy H tiết diện nhịp cuối. H tự cập nhật khi sửa nhịp; B, Dx và Dy vẫn lấy từ gối. Designer hiển thị H tính được và lõi dựng chuẩn hóa H này cả khi đọc dữ liệu cũ.
- Gối Dầm đỡ (`BEAM`) tự lấy H tiết diện lớn nhất của các nhịp tiếp giáp gối, theo yêu cầu ngày 27/11/2026. Gối giữa dùng `Max(H trái, H phải)`, gối đầu/cuối dùng nhịp kề duy nhất. Ô H chỉ hiển thị giá trị tự động. Chọn loại gối, sửa H nhịp, chuẩn hóa và dựng hình dùng cùng `Try_Get_Adjacent_Span_Height`/`Sync_Support_Heights`; dữ liệu gối đã lưu được đồng bộ theo quy tắc này khi chuẩn hóa. B, Dx và Dy tiếp tục lấy từ tiết diện gối.
- Thay đổi nhịp, gối và kiểu dầm đi qua `Try_Update_Geometry_Ex_Render`. Dịch vụ sao chép model, tính vùng đai tự động, kiểm tra profile và chuẩn bị thép chủ/đai mặc định như luồng dựng Designer.
- Một lượt renderer dùng thiết lập hiện tại và cache của Designer trả `cSTR_RCB_RenderResult`. Khi nhận ứng viên, Designer dùng `Apply_Rendered_Result` và luồng trình bày hiện có để cập nhật preview mặt đứng, mặt cắt, chỉ mục tương tác và lịch sử. Kết quả chỉ dùng cho đúng ứng viên trong thao tác đó.
- Quy tắc điểm đo, số đo và ngoại lệ va chạm DIM đứng Type 3 thuộc bộ bố trí chung. Ứng viên dựng thất bại giữ model và preview đã nhận. Đường công khai `Try_Update_Geometry` vẫn tự kiểm tra như trước.
- Khi đổi Type riêng một nhịp trong mặt đứng thường, truyền kết quả đang hiển thị để giữ biên các nhịp còn lại và tọa độ, chiều ghi chú đã nhận. Bố trí ghi chú mới và giải DIM trong vùng nhịp đổi. Nới đến phần gối có biên thay đổi và xét vật cản theo footprint thực đi vào vùng. Các cụm bên ngoài tham gia với tư cách vật cản cố định. Mốc đo DIM dùng chung và thanh thép nối qua gối vẫn theo dữ liệu dựng thực, gồm số hiệu và chân chỉ tương ứng.

## Mặt đứng dầm phụ hiển thị chi tiết

- Theo `Draw_Span` của RCB Net, lấy đáy dầm phụ bằng cao độ mép trên dầm chính tại tim giao trừ H dầm phụ. Với sàn trái đang bật, cạnh đáy dầm phụ dùng nét khuất khi nằm trong thân dầm chính và nét biên liền khi bằng hoặc thấp hơn đáy dầm chính. Nét sàn ngắt tại hai mép dầm phụ.
- Cạnh đứng trong thân dùng nét khuất theo cao độ sàn. Phần cạnh đứng nhô dưới đáy dầm chính dùng nét khuất khi mặt trên sàn đồng cốt và nét biên khi sàn hạ cốt. Biên đáy dầm chính ngắt qua bề rộng dầm phụ khi dầm phụ nhô xuống. [Mã RCB Net](<../../RCB Net/molDraw.vb>).

## Nét khuất đáy sàn tại cột

- Theo mặt đứng RCB Net, đáy sàn dừng tại mép cột thật rồi gập xuống biên dưới của nhịp cùng phía. Cả hai đoạn thuộc lớp `HIDDEN`. Mỗi cao độ đáy sàn chỉ vẽ một lần. Khi đáy sàn trùng đáy nhịp tại gối, đoạn gập không phát sinh. Lòng gối cột không có đoạn nối nét khuất sàn.
- Đa giác nhận diện nhịp giữ nguyên vùng và ẩn viền để các mép trong thân dầm chỉ hiện nét dựng thực. Renderer nguồn dùng chung cho Designer, Main và xuất bản vẽ. [Mã tham chiếu RCB Net](<../../RCB Net/molDraw.vb>).

## Chân DIM dưới của dầm gốc theo đáy thấp nhất

- Trên mặt đứng dầm gốc, đầu đường gióng của DIM bề rộng gối, vùng đai và tim trục cùng lấy theo đáy thấp nhất của dầm và gối trong toàn tuyến, có tính lớp lót với dầm móng, rồi chừa khe bốn lần tỷ lệ. Bộ bố trí giữ X đo, số đo, style và mốc đầu gióng khi dịch hàng.
- Hàng DIM dưới của dầm gốc tính chiều dài chân theo mốc đầu gióng đã chừa khe. Nếu cao độ tham chiếu cũ cao hơn mốc đó, dùng mốc đầu gióng để đặt hàng xuống theo chiều chân đã cấu hình. Khi bố trí lại cả dãy ở bản gốc, chỉ dời xuống khi cần chỗ. Cách thu gọn chân/hàng theo hình học cục bộ của đoạn chia vẫn dùng quy tắc riêng.
- Designer, Main và bản xuất đầy đủ dùng chung renderer. Nguồn chia lấy đáy từng gối cho DIM bề rộng gối, còn đoạn chia dùng các mốc cục bộ đã có.

## Ghi chú dầm đơn giản khi mở — 05/11/2026

- Chín mẫu ưu tiên vị trí ghi chú gốc. Khi footprint của cụm chạm trục, DIM, hình dầm hoặc ghi chú khác, thử dịch vòng, chữ và phần đầu đường dẫn. Giữ chân chỉ, stick, cỡ chữ/vòng và nội dung. Số hiệu và quy cách đai phân bố đều được xét như một cụm.
- Kiểm tra ứng viên qua renderer chung trước khi nhận bản vẽ. Giữ giá trị và điểm đo DIM, hình học và dữ liệu thép. Bố trí trên bản sao dựng hình, áp dụng cả nguồn bê tông khi tách thép dọc.
- JSON nội bộ của worker đọc kiểu nhịp trước danh sách profile để giữ đoạn xiên đã lưu. Dùng cùng thứ tự khi dựng một dầm tuần tự, nhiều dầm bằng worker và nhận bản dựng trả về.

### Đầu ra hình học dùng trong nhận diện mặt bằng — 25/11/2026

- Theo yêu cầu trực tiếp, editor nhận diện mặt bằng chỉ hiển thị hình học. Cờ nội bộ geometryOnly trong snapshot đi qua pipeline Designer hiện có; mặc định False cho các caller khác. Dùng chung bước bê tông/trục/gối và hàm DIM hình học; bỏ các bước dựng thép, đai, mặt cắt, ghi chú/số hiệu và DIM cấu tạo thép trong đầu ra này. Không tạo thuật toán DIM tại View.
- Đầu ra vẫn qua cùng bộ bố trí DIM/kiểm tra và giao dịch cache. Bản xem trước chỉ cung cấp vùng chọn gối/nhịp qua clsRCB_GeometrySelection; không có hình thép để chọn. Không nhận số hiệu/chiều dài thép từ lượt hình học về model.
- Sáu model đối chiếu bản đầy đủ trước/sau sửa trùng primitive, DIM, vùng hình học và thép; các điều kiện cache khi đổi geometry-only sang đầy đủ đạt. Bằng chứng nằm ngoài source tại D:/dinhdat_2027/Test/RCB/PlanGeometryOnly-20261125.

## Chia toàn dự án và đánh dấu dầm lỗi — 26/11/2026

- Main dùng lại Try_Resplit, cache preview và worker hiện có cho lần lượt từng tầng. Progress duy nhất ghi thứ tự/tên tầng và công việc của dầm/khung. Tầng lỗi không chặn tầng sau.
- Bản chia được nhận vào SplitDrawing/SplitDrawingSourceKey của đúng cSTR_Floor. Sau lượt chia, Main nạp lại bản chụp của tầng đang xem. Đề xuất tăng khung tại trục vẫn cần xác nhận, thông báo ghi rõ tên tầng.
- SplitErrors lưu nguyên nhân đã rút gọn theo ID dầm trong từng tầng. Khi nhận kết quả mới, thay toàn bộ trạng thái lỗi của tầng; dầm thành công tự hết lỗi. Dữ liệu cũ thiếu trường này nhận danh sách rỗng.
- Main lấy bounds mặt đứng gốc đã đo, nới 100 mm mỗi phía rồi vẽ viền đỏ bằng overlay riêng, nét 2 pixel giữ ổn định khi zoom. Cập nhật bounds khi nhận bản vẽ hoặc đổi tầng; pan/zoom dùng lại bounds đã có. Overlay không thêm vào primitive native, payload chia hoặc bản vẽ CAD.
- Lỗi cuối lượt được gom theo từng tầng và nguyên nhân trong một WPF_MsgBox_Error. Tầng lỗi hoàn toàn vẫn giữ bản chia đã nhận trước đó và khoanh đỏ các dầm nguồn lỗi.
- Lưu/mở dùng cơ chế JSON và bản chụp native hiện có, bổ sung SplitErrors trong model tầng để khôi phục cả trường hợp toàn bộ dầm của tầng đều lỗi.
