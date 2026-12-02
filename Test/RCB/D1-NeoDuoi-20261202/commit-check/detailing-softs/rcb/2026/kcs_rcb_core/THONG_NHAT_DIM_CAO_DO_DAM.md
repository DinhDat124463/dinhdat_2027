# Thống nhất DIM và vị trí block cao độ dầm

> Chuẩn hóa theo CodeX: 03/11/2026. Sản phẩm: kcs_rcb_app; module: kcs_rcb_core.  
> Loại tài liệu: Đặc tả và quyết định trao đổi; trạng thái triển khai cần đối chiếu từng mục với source.  
> KB cho người dùng/chatbot: [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md). Phân loại và mức chứng cứ: [Bản đồ tài liệu](TAI_LIEU_RCB.md).  
> Lượt này chỉ chuẩn hóa Markdown, không kiểm thử lại toàn bộ nội dung. Giữ ngày/nguồn/kết quả gốc; đề xuất chưa triển khai và kết quả cũ không tự trở thành tính năng hiện hành.

## Mốc hình học khi đổi chiều cao nhịp — 10/11/2026

- Dầm thường lấy cao độ tương đối ở hai đầu làm mốc mặt trên, theo cách dựng của RCB 2020. Đáy tại mỗi đầu bằng mặt trên trừ H. Hai nhịp cùng cao độ thẳng mép trên dù khác H. Khi chỉ đổi H trong Designer, giữ cao độ hai đầu của từng nhịp, kể cả khi áp dụng H cho nhiều nhịp.
- Dầm móng lấy đáy ngang cốt 0 làm mốc, mặt trên tại cốt chuẩn bằng H. Các profile tiếp tục áp dụng theo quy tắc riêng của từng loại dầm.
- Designer, Main, bản chia và bản xuất dùng cùng mốc hình học của lõi. DIM và ký hiệu cao độ cuối dầm tiếp tục lấy điểm từ biên bê tông thực. [Mã dựng nhịp](Rendering/molRender_Span.vb) · [Mã dựng DIM và cao độ](Rendering/molRender.vb).

## Nâng hàng DIM ngang gia cường phía trên — 07/11/2026

- Khi thép dọc nằm trong thân dầm, mốc đầu đường gióng của chuỗi DIM gia cường phía trên bằng cao độ biên lớn nhất đã xét cộng `10 × DrawScale + 75 mm` mô hình. Đường DIM nâng cùng 75 mm vì giữ chiều dài chân `2,4 × chiều cao chữ đã nhân tỷ lệ`. Ở tỷ lệ 1:25, mức nâng tương ứng 3 mm trên giấy.
- DIM L1 của Type3 giật lên dịch cùng chuỗi khi nối cùng hàng. Giữ các trạm X, trị số, kiểu DIM và cách bố trí khi tách thép. Bước dựng DIM của lõi áp dụng mốc mới trước khi bố trí ghi chú, trục và kiểm tra va chạm.

## DIM gia cường trên mặt đứng Type 4

- Qua gối trái của nhịp Type 4, chuỗi trên dùng tim trục định vị. Bỏ trạm lấy từ đầu thép nằm trong bề rộng gối, giữ trạm hình học và trạm đầu thép còn lại.
- Khi chữ các đoạn ngắn chồng nhau, xếp DIM lên hàng cao hơn. Chuỗi DIM dưới ở phía đáy cao nằm dưới biên đáy cục bộ và dùng lại phép xếp lệch cho các đoạn ngắn. Giữ kích thước đo và đối tượng DIM native cho Designer, Main và bản chia.

## DIM chiều cao và cao độ tại đầu cuối dầm — 07/11/2026

- Khi có cụm DIM chiều cao và ký hiệu cao độ bên phải, cả hai lấy tiết diện bê tông thực tại đầu cuối tuyến dầm, ở phía dầm tiếp giáp gối. Mốc trên DIM và mũi ký hiệu cao độ cùng ngang mặt trên. Mốc dưới DIM ngang đáy dầm. Giá trị DIM bằng chênh cao giữa hai mặt tại tiết diện này.
- Nhãn cao độ lấy cao độ thực của mặt trên ở đầu cuối theo dữ liệu dầm. Nếu tuyến dầm thay đổi cao độ hoặc chiều cao tiết diện, lấy mốc tại chính đầu cuối. `500` và `+3.600` trong ảnh xem trước là giá trị minh họa. Quy tắc này áp dụng khi cụm cuối được hiển thị.
- Lõi render dùng `RCB_Render_Ex_Try_Get_Vertical_Limits` tại biên phải của đa giác nhịp cuối. Cụm DIM phải đo giữa hai mặt của thân dầm, kể cả với dầm móng có bê tông lót. Với nhãn dạng số, cộng chênh lệch hình học vào cao độ tham chiếu trước khi định dạng. Giữ nhãn chữ, quy ước mốc A/B/C và các trường hợp Type3 dùng mốc riêng hoặc ẩn cụm.
- Chốt 10/11/2026. Tại cột cuối tuyến (`COLUMN`, `COLUMN_TOP`), chừa đúng một `dim_foot` từ mép ngoài cột đến đầu mỗi đường gióng DIM chiều cao. Đường DIM đứng cách mép cột tổng cộng hai `dim_foot`. Một `dim_foot` bằng 2,4 lần chiều cao chữ theo tỷ lệ. Block cao độ, đường dẫn và chữ dịch theo DIM, giữ tương quan trong cụm và cao độ thực tại đầu dầm.

## Vị trí block cao độ — 30/10/2026

- Với Type3 hai thân ngang như ảnh người dùng gửi, thân thấp bên trái thì đặt chân block cao độ tại đầu ngoài bên trái của mặt trên thân thấp; thân thấp bên phải thì đặt tại đầu ngoài bên phải. Đây là chốt mới thay thế vị trí giữa thân thấp trước đó.
- Khi hình học đảo chiều, đoạn thấp nằm bên phải thì block cao độ chuyển sang mặt trên đoạn thấp bên phải. Chữ và ký hiệu giữ chiều đọc bình thường, không lật chữ theo hình học.
- Chân ký hiệu cao độ phải bám mặt trên bê tông thực tại vị trí đặt, không bám thép, khung gối hoặc một mốc ngoài dầm không có liên kết rõ ràng.
- Nhãn +3.600 trong ảnh minh họa là ví dụ cho mốc mặt trên đoạn thấp. Giá trị thực phải theo dữ liệu/mốc cao độ của dầm, không gán cố định.
- Bỏ cụm DIM cuối dầm ngoài cùng phải của Type3 đã nhận diện được hai thân ngang (DIM chiều cao 700 trong ảnh). Không xóa DIM theo giá trị 700 trên toàn bản vẽ; các DIM cục bộ trong thân vẫn giữ nguyên. Không sửa KSD.

## Triển khai — 30/10/2026

- Cụm cao độ cuối tuyến dầm Type3 dùng lại `clsRCB_MiddleBarLayout.Get_Type3_Zones` để lấy hai thân ngang từ biên bê tông thực; chọn thân có TopY thấp hơn. Chân COS_CD lấy StartX của thân trái thấp hoặc EndX của thân phải thấp, Y lấy TopY thực. Điểm chèn block bù đúng 3,5 × tỷ lệ theo quy ước COS_CD hiện có; không lật chữ.
- Dựng cao độ Type3 trước khi xét cụm DIM cuối. Khi đặt thành công trên thân thấp thì không tạo cụm `RCB_DIM_END_*` bên phải; không dựng rồi xóa theo nội dung chữ. Giữ nhãn đã nhập, formatter, tỷ lệ, metadata `RCB_END_LEVEL_SYMBOL` và model nguồn; không thêm block trùng ngoài cùng phải.
- Loại khác, profile giữ lại tùy ý hoặc Type3 không nhận diện được hai thân ngang vẫn dùng cách đặt hiện có.

### Type3 giật lên ở nhịp đầu, gối kê trái — 06/11/2026

- Dùng cùng mốc hình học với chia vùng đai. L1 đo từ đầu ngoài đến bậc trên và dùng cùng hàng DIM gia cường trên. Chuỗi gia cường tiếp tục từ đúng bậc, bỏ phần trùng nằm trong L1. Trên mẫu D1, DIM 800 nối với 2800 tại X650, phần 650 của DIM 3450 cũ không vẽ lại. Chuỗi dưới mép trong gối, đầu xiên, cuối xiên và mép phải giữ cách đáy thấp 9 mm giấy.
- DIM đứng đo bậc trên cùng cột trái với DIM chiều cao thân thấp. Cả hai dùng cùng chiều đọc của renderer DIM chung, với điểm đo, đường gióng và dấu đầu theo hình học nguồn.
- Theo yêu cầu mới ngày 06/11/2026, bỏ cụm COS_CD, đường dẫn và chữ cao độ ở đầu ngoài thân thấp của nhịp đầu thuộc trường hợp này. Giữ DIM của nhịp cuối khác loại. Nếu nhịp cuối có mốc Type3 riêng thì vẫn dựng mốc đó.
- Chân ghi chú thép chủ lấy từ mảnh đã dựng: hai cao độ của thép trên, đoạn xiên và thân ngang cao của thép dưới. Số hiệu lấy từ đúng mảnh. Trên D1, hai mảnh trên là 4 và 5; hai mảnh dưới là 1 và 2. Bộ đặt ghi chú chừa hàng DIM trên ngay từ lúc chọn ứng viên.
- Kiểm chứng lịch sử trước khi bỏ cụm cao độ trên D1 hai nhịp 5000 mm từ dự án người dùng, bậc 700 mm, đáy vát chênh 600 mm và bê tông nhịp cuối cao 700 mm. Renderer WPF nhận bố cục ở 1:25 và 1:30; đối chiếu điểm đo, giá trị, góc chữ DIM bậc, chân COS_CD, vị trí chân chỉ trên mảnh thật và model nguồn. Ở 1:20, bộ giải vẫn báo giao giữa ghi chú M nhịp phải và DIM 1100.
- Core, RCB và ODA build Debug thành công; 72 kiểm tra chuyên biệt qua `kcs_rcb_app/Tests/Run-Type3EndLevelTests.ps1` và 1.037 kiểm tra chia/bố trí/render đạt. Ca chuyên biệt gọi thực `Draw_End_Annotation` với biên dầm 800 + 5.765 mm, cao 700 và bậc 600 như ảnh, hai hướng, tỷ lệ 25/50 và biến thể chiều dài/vị trí. Kiểm tra chân block, nhãn, tỷ lệ, không còn DIM cuối; DIM cục bộ 700 được giữ cả giá trị, điểm đo và thuộc tính. Không sửa thư viện chung hoặc KSD.

### DIM gia cường Type3 theo mẫu D2 — 07/11/2026

- Áp dụng trên mặt đứng có thép trong thân, tại nhịp đầu Type3 có gối kê trái, bậc trên đứng và đáy xiên đi lên. Dùng nhận diện `Try_Get_Type3_Rising_Stations` và các mảnh thép đang hiển thị. Nếu thiếu đầu I trên thân thấp, cặp K/K3 có thân ngang chung ở phía đáy cao hoặc khoảng đo từ đầu xa nhất của cặp ưu tiên đến mép gối phải, giữ chuỗi DIM gia cường dưới hiện có.
- Giữ các mốc đầu thép gia cường dưới nằm trước đầu dốc. Mẫu D2 ban đầu có đoạn từ mép gối trái đến đầu K là 569 mm. Bỏ đoạn 1201 và cụm gia cường dưới bên phải. Hai khoảng đo ở vùng đáy cao là phần ngang chung của K/K3 và khoảng từ đầu thanh xa nhất trong cặp đến mép gối phải.
- DIM và ghi chú dùng cùng danh sách cặp K/K3, ưu tiên phần thân chung dài nhất trên vùng đáy cao. DIM lấy mốc thân thực của cặp đứng đầu. Ghi chú dùng phần nằm trên đáy cao có chừa đầu thanh. Hàng DIM mới được xử lý sau khi đặt ghi chú K/K3 để việc vướng hàng DIM không làm đổi cặp ưu tiên. Ghi chú vẫn có thể thử cặp kế tiếp khi vướng vật cản khác.
- Bỏ đối tượng DIM từ bậc đến đầu I trên thân thấp, gồm cả chữ, nét DIM và đường gióng. Hai DIM K/K3 dưới cùng cao độ, khởi tạo đường DIM cao hơn tim thanh ngang cao nhất của lớp dưới ở vùng đáy cao **2 mm trên giấy**. Giữ chân DIM 1,2 mm giấy và khe giữa hai khoảng đo. Khi cần né va chạm, chỉ dời cả hai DIM dưới và các đầu gióng cùng một độ dịch Y. D2 trong `123.json` ở 1:25 bỏ DIM 670, giữ DIM 5800 tại X 1170–6970 và DIM 980 tại X 7120–8100. Hàng dưới ở Y 140 mm, cao hơn tim thép Y 90 mm đúng 50 mm trong model, và hai đoạn cách nhau 150 mm theo X. [Ảnh WPF toàn dầm](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/artifacts/D2-123-bo-DIM-670-1-25.png>).
- [Hồi quy hình học và nét WPF](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/RisingType3RebarNotes.Tests.cs>). [Bản dựng D2 ở 1:25](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/artifacts/beam-note-length-matrix/regressions/shared-row-type3-rising-rebar-notes/D2-Type3-1-25.png>).

## Ảnh minh họa

- Ở chuyển tiếp từ nhịp Type2 sang Type3 như mẫu D4 tại trục 4, bỏ DIM đứng chiều cao đầu nhịp Type3 khi chiều cao đo được là 500 mm. Nhận theo loại nhịp, vị trí và đối tượng DIM chiều cao đầu nhịp. Các DIM bậc và DIM ngang 500 vẫn dùng quy tắc riêng.

- `kcs_rcb_app/Tests/artifacts/split-drawing/beam-level-left-right-proposal.png`: sơ đồ hình học dựng riêng, thể hiện hai chiều và vị trí block cao độ cần áp dụng; không phải ảnh từ renderer RCB đã sửa.
- `kcs_rcb_app/Tests/artifacts/type3-end-level/type3-level-left.png` và `type3-level-right.png`: ảnh WPF từ renderer thật của RCB cho biên bê tông và cụm cao độ/DIM kiểm chứng. Đây là ca kiểm tra chi tiết đầu dầm, không phải ảnh đầy đủ thép/mặt cắt của tệp người dùng. Chưa kiểm chứng mở DWG thực trong lượt này; đầu ra vẫn dùng block COS_CD và metadata hiện có.

## Quy tắc cũ đã thay thế: chân DIM phía trên cách biên bê tông 100 mm — 30/10/2026

- Chốt cuối cùng: nếu hai đầu DIM khác cao độ bê tông, **lấy cao độ lớn hơn** làm chuẩn chung. Hai chân cùng Y = max(biên bê tông tại X1, biên bê tông tại X2) + **100 mm mô hình**, không nhân DrawScale. Chân phía thấp vì vậy có thể cách biên tại đó hơn 100 mm.
- Đã triển khai cho chuỗi DIM gia cường phía trên và đoạn L1 Type3 nối hàng trên. DIM thép dưới, DIM chiều cao và các chuỗi dưới giữ cách tính hiện có.
- Dùng RCB_Render_Ex_Try_Get_Vertical_Limits cắt đa giác tại hai X; xét vùng dầm và gối BEAM/CONSOLE/END_BEARING đang được tính trong hàng DIM. Biên xiên nội suy tại X thực; tại bậc đứng lấy cao độ trên. Không lấy đỉnh của vùng xa không phủ hai đầu làm chuẩn chân DIM. Nếu không có giao hợp lệ ở cả hai đầu, giữ cao độ tham chiếu của hàng trên.
- Hai X và nội dung số đo không đổi, hệ số đo vẫn bằng 1. Bù dim_foot để giữ đường kích thước cùng hàng như trước; cao độ tham chiếu toàn cục có khoảng hở tối thiểu 100 mm để chân không vượt hàng DIM ở tỷ lệ nhỏ. Không đổi dữ liệu dự án/đa giác nguồn.
- API hiện có đủ cho quy tắc mới: giữ đối tượng Dimension_X với Y1 = Y2, preview dùng renderer chung và CAD dùng Add_DimX hiện có. Không xuất DIM thành nhóm nét/chữ, không sửa renderer chung, thư viện chung hoặc KSD.
- Core, kcs_rcb_app và kcs_rcb_oda build Debug thành công. kcs_rcb_app/Tests/Run-UpperDimFootTests.ps1 đạt **290** kiểm tra: biên phẳng, giật cấp, biên xiên, đầu đo đúng bậc, gối cao, gối rộng 220 nhô 100 mm như chi tiết ảnh; hai hướng, dịch gốc, tỷ lệ 1/25/50, vùng xa cao hơn và caller chuỗi DIM trên. Kiểm tra độc lập cao độ chân/nét renderer thật, hàng DIM, giá trị/X đo, DIM dưới và dữ liệu nguồn. **1.037** kiểm tra chia/bố trí/render hiện có tiếp tục đạt.
- Đã xem ảnh WPF từ renderer thật tại kcs_rcb_app/Tests/artifacts/upper-dim-foot/upper-dim-1.png, upper-dim-4.png và upper-dim-5.png. Đây là ca hình học chuyên biệt, không phải toàn bộ dầm người dùng. Chưa mở DWG thực để kiểm chứng DIMSTYLE của host; lượt này không xác nhận xử lý toàn bộ loại va chạm DIM/ghi chú khác.

### Ảnh kiểm tra khoảng hở theo yêu cầu

- Render chuyên biệt bằng core và renderer WPF hiện hành: kcs_rcb_app/Tests/artifacts/upper-dim-foot/review-different-levels.png và review-raised-support.png. Nét bê tông/DIM lấy từ dữ liệu thật của ca kiểm tra; dấu đo và chữ vàng chỉ là lớp đánh dấu trên ảnh, không thêm vào bản vẽ sản phẩm.
- Ca hai đầu khác cao độ: biên phía cao Y=600, hai chân DIM Y=700, khoảng hở chuẩn 100 mm; chân phía thấp có khoảng hở lớn hơn. Ca gối nhô: đỉnh gối Y=100, hai chân DIM Y=200, khoảng hở 100 mm, giữ DIM bề rộng 220. Tỷ lệ 1/25; ảnh thứ hai phóng to chi tiết gối. Đây là ca chuyên biệt, không phải dựng toàn bộ tệp dầm của người dùng; không thay code sản phẩm hoặc KSD.

## Khôi phục chân chung theo RCB_NET cũ — 31/10/2026

Mốc nền của hàng trên bên dưới được bổ sung 75 mm theo [quy tắc ngày 07/11/2026](#nâng-hàng-dim-ngang-gia-cường-phía-trên--07112026).

- Thay thế quy tắc +100 mm từng đoạn ở trên theo yêu cầu mới. Chuỗi DIM gia cường TOP và đoạn L1 Type3 nối cùng hàng dùng chung Y chân = max biên toàn dầm/gối được xét + 10 × DrawScale, không còn dò biên tại X1/X2 hoặc kẹp khoảng cách tối thiểu 100 mm. Đường DIM cao hơn chân 2,4 × chiều cao chữ đã nhân tỷ lệ. Khôi phục đúng công thức Get_Y_Limit/Set_Parameter/Draw_Top_Dim/Add_DimX của RCB_NET.
- DIM ngoài phía dưới giữ chân chung = min biên đang xét − 10 × DrawScale. Hàng gối/vùng đai thấp hơn chân 3,2 × chiều cao chữ (2,4 khi ghi chú trên DIM); hàng tổng nhịp thấp hơn chân 6,4 × chiều cao chữ. Dầm móng vẫn xét chiều dày lớp lót như trước. DIM thép dưới trong thân dầm là nhóm riêng, giữ nguyên.
- Loại helper căn chân theo bê tông cục bộ và cờ alignToConcreteTop; cập nhật hai caller cùng hàng trên. Giữ X1/X2, giá trị đo, loại Dimension_X, hệ số đo, mốc gia cường, model/cấu tạo thép, renderer DIM chung và KSD.
- Hồi quy thay yêu cầu +100 mm bằng chân chung toàn cục: dầm phẳng/xiên/giật cấp, gối nhô, vùng xa cao hơn, hai hướng, dịch gốc và tỷ lệ 1/10/25/50. Có đoạn 350/250, kiểm tra hai hàng dưới với cả hai chế độ ghi chú đai, tọa độ/chữ từ renderer thật và dữ liệu nguồn không đổi. 549 kiểm tra chuyên biệt đạt. Đã render dầm đầy đủ mặc định cùng các ca hình học chuyên biệt bằng core/WPF thật; đây không phải tệp dầm gốc trong ảnh người dùng. Không dùng ảnh imagegen làm chứng cứ kiểm thử và chưa mở DWG thật trong KSD.
- Kiểm chứng cuối: core/kcs_rcb_app/ODA build Debug đạt; 549 ca chân DIM và 1.101 ca chia/bố trí/render đạt trên bộ kiểm tra hiện hành. Đã xem ảnh renderer WPF thực: kcs_rcb_app/Tests/artifacts/upper-dim-foot/legacy-full-beam.png, legacy-full-beam-detail.png và legacy-top-bottom-raised.png. Ảnh chi tiết là vùng đầu dầm mặc định được phóng bằng viewport, không chỉnh sửa bitmap.
## Khe đầu đường gióng DIM dưới theo RCB_NET — 01/11/2026

- Cập nhật 06/11/2026. Trên bản dầm gốc, DIM bề rộng gối, vùng đai và tim trục cùng lấy đáy thấp nhất toàn dầm làm mốc. Trên D1, đáy gối kê trái xác định hàng đầu gióng chung, gồm cả hai DIM 150 tại trục 2. Nguồn chia giữ mốc đáy cục bộ của từng gối.
- DIM dưới RCB_DIM_SUPPORT/STIRRUP/AXIS chừa khe 4 lần tỷ lệ hiệu lực dưới mốc đáy. Tỷ lệ 25 tạo khe 100 mm mô hình. Set_Lower_Origin của clsRCB_DimensionLayout dùng Set_Origin_Y để bù dim_foot và giữ hàng DIM nguồn, X đo, số đo và style.
- Đoạn chia dùng chân DIM gối đã có khe, không cộng hai lần. Nếu không có DIM gối, lấy đáy hình gối/dầm trong đoạn rồi chừa khe theo tỷ lệ DIM. Bố trí hàng tiếp tục qua thuật toán kiểm tra va chạm hiện có; tắt DIM gối vẫn giữ khe cho chuỗi trục/vùng đai. DIM trên và DIM thép cục bộ giữ nguyên.
- Kiểm chứng: 1584 kiểm tra của 24 ca tỷ lệ 1/10/20/25/30/50, khác cao độ/chiều cao và dầm móng; so với snapshot trước sửa, giữ mọi số đo/style/hàng DIM và JSON thép chính xác. 1012 kiểm tra gốc/chia/value/style và 549 hồi quy DIM trên đạt. Fixture tích hợp DIM trên được bổ sung đủ đa giác hai gối thật; cập nhật kỳ vọng khe mới, không đổi kỳ vọng số đo hoặc DIM trên.
- 8 ca Designer/50 kiểm tra bảo toàn I/M vẫn đạt, gồm Type3 lỗi cũ và tỷ lệ 20/25/30. Chạy lại đủ 60 ca: 60/60 đạt, 5547 kiểm tra, dữ liệu/steel cả 60 ca giữ nguyên; Main mở đủ 5 tầng × 12 dầm với ghi chú bật. Đã xem ảnh WPF thật cận gối và bản gốc/đoạn chia. Core build đạt (intermediate riêng tránh cache WPF cũ trùng khóa); không sửa KSD/thư viện chung, chưa kiểm chứng DWG native.
- Bản chạy: kcs_rcb_app/bin/LowerDimGapReview. Dữ liệu, ảnh và kết quả: kcs_rcb_app/DuLieuKiemTra/Kiem_tra_DIM_duoi_2026-11-01; giữ nguyên dữ liệu cũ. Quy tắc mới thay điểm bắt đầu đường gióng nối sát mép cắt trong các mục DIM gốc/chia trước đây.
