# Thuật toán tìm dầm cập nhật

> Chuẩn hóa theo CodeX: 03/11/2026. Sản phẩm: kcs_rcb_app; module: kcs_rcb_core.  
> Loại tài liệu: Contract/thuật toán triển khai; không thay nguồn chuyên môn hoặc chứng nhận mọi backend.  
> KB cho người dùng/chatbot: [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md). Phân loại và mức chứng cứ: [Bản đồ tài liệu](TAI_LIEU_RCB.md).  
> Lượt này chỉ chuẩn hóa Markdown, không kiểm thử lại toàn bộ nội dung. Giữ ngày/nguồn/kết quả gốc; đề xuất chưa triển khai và kết quả cũ không tự trở thành tính năng hiện hành.

## Kiểm tra kết nối trước mọi bước cập nhật — đã triển khai 01/11/2026

- Yêu cầu mới: kiểm tra kết nối KSD ngay sau xác định dầm được chọn, trước tự lưu dự án, Save As, tạo tệp, gửi yêu cầu so sánh hoặc mở View xác nhận. Chỉ khi thành công mới chạy luồng cũ. Bổ sung này thay thứ tự tự lưu trước phát hiện mất kết nối được ghi ở các mục cũ.
- clsRCB_CadConnection.Check_Connection dùng Probe_Action=4 và pending id:ack hiện có. Đầu nhận đang chạy phản hồi Ack_Action=3/Response/ok; app chỉ nhận phản hồi từ remotePort cấu hình, đúng api_id. Send_Data của thư viện chỉ chứng minh gửi TCP, do đó app còn chờ ACK thật tối đa 3 giây; cổng mở nhưng không có phản hồi giao thức vẫn thất bại. Dispose hoàn tất pending false; Finally dọn pending riêng mỗi lần kiểm tra. Không tạo giao thức điều khiển DWG mới hoặc sửa thư viện.
- Probe không đọc/vẽ/xóa DWG và không đi vào Update_Requested. Nó xác minh kênh API, không kiểm tra DWG active, khả năng khóa document hoặc busy đã hoãn. Sau khi mất kết nối, View báo Warning và dừng, giữ dirty state/tệp/model; Finally luôn khôi phục Main và nút cập nhật. Thứ tự tự lưu/so sánh/xác nhận/cập nhật sau khi kiểm tra thành công giữ nguyên; lỗi gửi cập nhật giữa chừng vẫn theo cơ chế cũ.
- Phạm vi sửa: MainWindow.CadConnection.vb của app và Services/clsRCB_CadConnection.vb của ODA (file link vào app). Không sửa source, project hoặc tệp đầu ra KSD; không sửa thư viện chung. Đầu KSD cần nạp DLL RCB/ODA mới có nhánh trả lời probe; bản cũ không phản hồi được thì app báo hướng dẫn nạp DLL.
- Kiểm chứng: kcs_rcb_app và kcs_rcb_oda build Debug đạt; 24 kiểm tra WPF/localhost riêng cho chưa start, mất endpoint, TCP mở không ACK, dừng trước Save As/tạo tệp/tự lưu, ACK trước lưu, không viết lại tệp sạch, lỗi khóa tệp chặn so sánh và khôi phục enabled/busy; 18 kiểm tra xác nhận qua IPC hai chiều đạt, hủy không cập nhật và chỉ gửi dầm được tích. Dùng tệp thử/cổng riêng, không ghi cấu hình hoặc thao tác DWG thật; localhost được chạy ngoài sandbox do sandbox chặn socket. Chưa kiểm chứng KSD native.


Cập nhật: 01/11/2026.

## Quy tắc làm việc đã chốt

- Bổ sung 31/10/2026, tạm ngừng thống kê: người dùng yêu cầu comment xuất CTK sang KSD, giữ hình dầm và liên kết cập nhật, tuyệt đối không xóa bảng cũ hoặc sửa KSD. Đã tắt thu/xuất/gắn liên kết CTK tại ODA, lọc thống kê khỏi hình mới và khỏi nhóm đối tượng cũ được thay/xóa. Giữ nguyên nội dung/handle/XData bảng cũ, cả khi bảng chuyển layout; bảng không tự cập nhật theo hình dầm. Không đổi SourceSignature hoặc cơ chế xác nhận, không triển khai Write_XData trong lượt này. 69 kiểm tra xuất, 110 cập nhật và 13 RBS đạt bằng host giả/localhost cổng riêng; chưa thử DWG native.

- Bổ sung 31/10/2026: người dùng yêu cầu chỉ sửa core để thép trong đoạn chia xuất dưới dạng polyline giữ móc/cung uốn, không thành HATCH và không sửa KSD. Đã thêm nhánh cắt LINE/ARC và giữ bulge/metadata tại core; không sửa model, chữ ký nguồn, luồng xác nhận hoặc xuất CTK. Không thay tệp KSD; cần nạp core mới cho lượt xuất tiếp theo. HATCH đã vẽ không tự đổi và không có cơ chế ép đánh dấu dầm không thay dữ liệu là cần cập nhật trong thay đổi này. Kiểm chứng payload và WPF; chưa thử DWG native.

- Bổ sung 30/10/2026: thống kê RCB xuất bằng tệp CTK riêng và `Draw_CTK`, theo IFDE; không ghép bảng preview vào hình xuất. Đối tượng bảng do host tạo phải có cùng Project/Floor/Beam/Instance và `BeamOrigin=False`; khi cập nhật thay bảng cùng hình cũ. Dùng API editing hiện có, không sửa KSD/thư viện chung. Hash nguồn có dấu `CTK_FILE_V1` để bản primitive cũ được nhận là cần cập nhật. Nếu không có API gắn metadata thì chưa triển khai. Khi lỗi chỉ dọn các handle đã nhận, báo kiểm tra DWG nếu không nhận được snapshot sau Draw_CTK.

- Chỉ sửa code khi người dùng yêu cầu rõ là code hoặc triển khai. Thảo luận, hỏi phương án, thống nhất yêu cầu hoặc yêu cầu kiểm tra API không phải là cho phép code.
- Mỗi khi chốt thêm hoặc thay đổi một nội dung, cập nhật ngay tài liệu này. Việc cập nhật tài liệu không đồng nghĩa được triển khai nội dung đó.
- Phân biệt yêu cầu đã chốt, đề xuất chưa chốt và trạng thái mã hiện có. Không trình bày đề xuất như quyết định của người dùng.
- Tuyệt đối không sửa KSD. Không sửa mã nguồn, project, cấu hình hoặc thay tệp đầu ra của KSD để thực hiện chức năng này.
- Ngoại lệ người dùng cho phép ngày 30/10/2026: thay hai DLL kcs_rcb_core/kcs_rcb_oda và thêm gọi API khi KSD khởi động, build/mở để kiểm tra nút xuất nhận trực tiếp. Quyền này không mở rộng sang thư viện chung hoặc nghiệp vụ khác của KSD.

## Yêu cầu chức năng đã chốt

1. Mục tiêu: tìm lại và vẽ lại dầm đã triển khai trên KSD khi dữ liệu dầm được thay đổi trong RCB.
2. Chức năng điều khiển nằm tại MainWindow của RCB; người dùng chọn các dầm cần cập nhật.
3. Mỗi lần triển khai dầm cần đánh dấu gốc của chính dầm đó trong DWG để phục vụ xác định vị trí khi cập nhật.
4. Mốc phải là circle thật nhỏ tại gốc dầm, đường kính 2 mm (bán kính 1 mm), nằm trên layer không in.
5. Giả định circle luôn được MOVE cùng toàn bộ dầm. Thuật toán được phép dựa trên giả định này; không cần xây dựng cơ chế GROUP/block hoặc tự giữ mốc đi cùng dầm. Tâm circle hiện tại là mốc vị trí sau MOVE.
6. Với mỗi dầm được chọn trong MainWindow RCB, cập nhật tất cả các lần triển khai của dầm đó trong DWG đang mở (bản vẽ đang active khi bắt đầu cập nhật); không mở rộng sang các DWG khác.
7. Lần triển khai nào mất circle mốc thì bỏ qua lần đó, giữ nguyên hình hiện có và báo lỗi nhận diện lần triển khai bị bỏ qua. Các lần triển khai khác còn mốc vẫn tiếp tục được cập nhật; không tự đoán hoặc yêu cầu chọn lại mốc.
8. Dùng bộ định danh ProjectId + FloorId + BeamId + InstanceId trong XData của circle mốc và toàn bộ đối tượng thuộc dầm để tìm và gom nhóm. ProjectId xác định dự án, FloorId xác định tầng, BeamId xác định dầm và InstanceId phân biệt từng lần triển khai của dầm.
9. Khi cập nhật, tìm theo ProjectId + FloorId + BeamId của dầm được chọn trong RCB, sau đó gom các đối tượng theo đầy đủ bộ bốn định danh để xử lý từng lần triển khai riêng. Circle và hình dầm thuộc cùng lần triển khai phải mang cùng bộ định danh; không dùng tên dầm làm khóa tìm.
10. Phạm vi tìm và cập nhật là toàn bộ DWG đang mở, gồm Model Space và tất cả layout (Paper Space), không chỉ layout đang active. Mỗi lần triển khai được cập nhật tại đúng space/layout chứa nó.
11. Chỉ làm việc với đối tượng khi tìm thấy handle và handle còn trỏ tới đối tượng tồn tại trong DWG đích. Không thao tác chỉ dựa trên chuỗi handle đã lưu mà chưa xác minh đối tượng. Nếu không tìm được circle mốc qua handle hợp lệ thì áp dụng quy tắc mất mốc: bỏ qua lần triển khai đó và báo lỗi. Điều kiện handle không thay thế bộ bốn định danh XData đã chốt.
12. Với các trường hợp ngoài MOVE, quy tắc được chốt là báo lỗi khi không tìm thấy handle; không xử lý đối tượng không tìm được handle. Không suy diễn rằng xoay, scale hoặc sửa nét luôn làm mất handle; việc còn handle không đồng nghĩa thuật toán đã hỗ trợ khôi phục các biến đổi này.
13. Khi cập nhật thành công, thay circle mới cùng toàn bộ hình dầm của lần triển khai đó. Circle mới vẫn có đường kính 2 mm, nằm trên layer không in và có tâm tại mốc hiện tại đã đọc trước khi thay thế; không giữ lại circle cũ sau khi thay thành công.
14. Không hỗ trợ trường hợp ID liên kết bị thay đổi (ProjectId, FloorId, BeamId hoặc InstanceId). Không tự suy đoán, khôi phục hoặc ghép lại định danh theo tên/hình dạng để tiếp tục cập nhật.
15. Circle mốc có dấu hiệu BeamOrigin trong XData để phân biệt với circle kỹ thuật. Mỗi nhóm lần triển khai phải có đúng một circle mốc; nếu tìm thấy nhiều circle mốc trong cùng nhóm thì bỏ qua nhóm đó, giữ nguyên hình hiện có và báo lỗi. Các nhóm hợp lệ khác vẫn tiếp tục được cập nhật.
16. Mỗi lần vẽ mới tạo InstanceId mới. Khi cập nhật một lần triển khai đã có, giữ nguyên InstanceId và bộ định danh của lần đó trên circle mới cùng toàn bộ hình dầm mới.
17. Không hỗ trợ COPY trong CAD làm trùng ID giữa các lần triển khai; không tự cấp lại hoặc ghép lại ID để xử lý bản COPY. Nhóm trùng nhiều mốc áp dụng quy tắc bỏ qua và báo lỗi tại mục 15.
18. Dùng cùng một gốc chuẩn của renderer cho lần vẽ đầu và khi cập nhật. Khi cập nhật, đọc tâm circle hiện tại rồi tính vector dịch = tâm circle hiện tại − gốc bản render mới. Dịch toàn bộ hình dầm mới theo vector này để gốc renderer trùng tâm mốc; không lấy góc khung bao thay cho gốc chuẩn. Circle mới đặt tại tâm mốc hiện tại đã đọc.
19. Tạm thời bỏ qua yêu cầu rollback/Undo chung cho toàn bộ lần cập nhật dầm. Đây là phần hoãn, không phải xác nhận API đã hỗ trợ hoặc tính năng đã được triển khai.
20. Tạm thời bỏ qua cơ chế kiểm tra KSD bận và khóa/giữ DWG đích trong suốt lượt cập nhật. Phạm vi chức năng vẫn là toàn bộ DWG đang mở đã chốt, không tự mở rộng sang DWG khác.
21. Bổ sung XData định danh ProjectId + FloorId + BeamId + InstanceId cho block cao độ để tìm và thay cùng nhóm dầm. Các line/text rời do ký hiệu cao độ sinh ra cũng thuộc toàn bộ hình dầm theo mục 8, phải giữ cùng định danh để không bỏ sót khi cập nhật. Thực hiện tại RCB/core/ODA qua API sẵn có, không sửa KSD; cách truyền metadata cụ thể cần đối chiếu khi triển khai, không tự sửa thư viện dùng chung.

## Kết quả kiểm tra API hiện có

- Có luồng vẽ CIRCLE, có layer dùng chung ENUM_DrawingObjectLayer.KHONG_IN (tên mặc định KCS_KHONG_IN).
- Có XData/XRecord, đọc bounds theo handle, tạo block và chèn block reference.
- Chưa tìm thấy API công khai tạo CAD GROUP và thêm các đối tượng vào GROUP trong contract đã kiểm tra.
- Luồng vẽ adapter đã kiểm tra chưa có nhánh tạo entity POINT thực sự.
- Không được sửa KSD để bổ sung các khả năng còn thiếu.

### Đối chiếu toàn bộ thuật toán ngày 29/10/2026

Phạm vi kiểm tra: chỉ đọc contract dùng chung, mã adapter KSD, dịch vụ document/viewer và luồng RCB/ODA hiện có. Không sửa code, không build, không thay DLL/executable hoặc cấu hình KSD, không chạy lệnh sửa DWG. Kết quả dưới đây là đối chiếu mã nguồn, chưa phải kiểm chứng runtime ODA/native.

**Kết luận:** API có các thao tác cơ bản để tìm và dựng lại dầm trên toàn bộ layout bằng cách lần lượt kích hoạt từng space/layout. Chưa đủ bằng chứng để xác nhận quy trình thay thế hoàn chỉnh có rollback và Undo thống nhất. Không coi Execute_Drawing là transaction. Metadata bốn ID/BeamOrigin và lệnh cập nhật cũng chưa được triển khai đầy đủ trong RCB/core/ODA; đây là phần thiếu ở ứng dụng, không phải lý do sửa KSD.

**Điều chỉnh phạm vi sau kiểm tra:** Người dùng đã tạm bỏ qua rollback/Undo chung và cơ chế KSD bận/giữ DWG đích (mục 19–20). Hai giới hạn API này được giữ trong bảng để tham khảo, không dùng làm điều kiện chặn phạm vi hiện tại. Với phần thiếu XData của ký hiệu cao độ, người dùng chốt bổ sung định danh cho block cao độ (mục 21), giữ yêu cầu tìm đủ mọi đối tượng thuộc dầm. Sau đó người dùng đã yêu cầu triển khai; trạng thái thực hiện ghi ở mục bên dưới. Bảng kiểm tra API là bằng chứng lịch sử trước triển khai.

| Yêu cầu đã chốt | API/mã hiện có | Đánh giá |
|---|---|---|
| Duyệt Model Space và mọi Paper Space | Get_Layout_List, Get_Active_Layout, Set_Active_Layout, Set_Active_ModelSpace | Có contract và đường thực thi. GetLayouts lấy danh sách layout; ActivateLayout chuyển layout database/viewer. |
| Tìm đối tượng của từng layout mà không bắt người dùng chọn | Extract_Object(KCS_SelectMode.None) | Có. None dẫn tới ExtractDrawingEntities với handles rỗng, nghĩa là đọc toàn bộ current space; phải duyệt từng layout, không gọi một lần rồi coi là toàn bộ DWG. |
| Đọc định danh để tìm và gom nhóm | Extract_Object trả handle và xdata; KCS_Interface_ODAEditingHost có Read_XData/Write_XData | Có thao tác nền. RCB/ODA cần bổ sung schema ProjectId/FloorId/BeamId/InstanceId và BeamOrigin đã chốt. Không dùng tên dầm để thay ID. |
| Đọc tâm circle sau MOVE | Nhánh Circle của Convert_Entity_to_drawingObject lấy center_point từ entity.Points(0), radius từ entity.Radius và giữ handle/XData | Có thể đọc tâm trực tiếp từ circle được trích xuất. Get_Object_Bounds cũng có nhưng không cần dùng góc bounds làm gốc dầm. |
| Kiểm tra handle còn tồn tại | Đối chiếu tập handle vừa trích xuất trong layout; đọc XData/bounds theo handle | Có cơ sở kiểm tra cho các kiểu entity được hỗ trợ. Không có hàm EntityExists/Get_Object_ByHandle trong contract đang kiểm tra; không chỉ kiểm tra chuỗi handle khác rỗng. Trích xuất flatten block/XRef nên không được nhầm handle entity con thành đối tượng dầm top-level. |
| Vẽ lại đúng layout và vị trí | Set_Active_Layout rồi Draw(drawing, insertPoint); Draw truyền insertPoint vào renderer CAD | Có thao tác nền. RCB/ODA tính vector dịch theo mục 18. Cần giữ DWG đích và khôi phục layout ban đầu trong Finally; runtime còn phải kiểm chứng Paper Space và viewport. |
| Tạo circle Ø2 mm và gắn XData | Draw hỗ trợ Circle; Add_Circle chuyển radius, layer, xdata tới AppendDrawingCircle | Có. Adapter hiện dùng radius=1 và layer KHONG_IN. Contract không có API đọc/đặt cờ Plot của layer; việc layer thực sự không in còn phải kiểm chứng trên DWG/template thực tế. |
| Gắn định danh cho toàn bộ hình dầm | Các primitive thông thường và nhãn thép nhận xdata; riêng Level_Symbol đi qua Add_LevelSymbol không có tham số xdata | Chưa được bảo đảm trên toàn bộ luồng hiện tại. Add_LevelSymbol sinh block/line/text không truyền owner; việc tìm bằng XData sẽ bỏ sót các phần này nếu giữ nguyên đường xuất đó. Draw cũng không trả danh sách đầy đủ handle con của mọi đối tượng tổng hợp. Phải xử lý ở RCB/core/ODA bằng API/renderer sẵn có trước khi coi việc thay toàn bộ dầm là đủ; không sửa KSD. |
| Xóa hình cũ cùng circle cũ | Delete_byHandles gọi CadDocumentService.EraseEntities; nhận các handle đã xác minh | Có xóa nhiều đối tượng, có operation ERASE trong lịch sử edit. Không có contract thay cả nhóm dầm và circle theo một transaction. |
| Giữ hình cũ nếu vẽ mới lỗi | Try_Draw kiểm tra handle và cố dọn handle mới khi lỗi | Chỉ là dọn bù cho các handle mà adapter biết, chưa phải rollback tổng thể. Một đối tượng tổng hợp có thể sinh thêm handle con; không được cam kết dọn hết nếu chưa kiểm chứng. Cần vẽ mới/kiểm tra xong trước khi xóa cũ, nhưng thứ tự này tự nó chưa bảo đảm rollback khi bước xóa lỗi. |
| Undo một lần cho cả lần cập nhật | Execute_Drawing, Delete_byHandles, Update_Object | Chưa đủ contract. Execute_Drawing chủ yếu quản lý buffer/regen và kết thúc batch trong Finally; Update_Object chỉ thay một entity, không thay một nhóm có số lượng entity thay đổi. ERASE có Undo riêng; chưa thấy API công khai gom append + erase + XData thành một Undo/Redo của lần cập nhật dầm. |
| Gửi yêu cầu từ MainWindow RCB mà không sửa KSD | KCS_API_Object/TCP; clsRCB_CadConnection; Register_CommandAlias và Run_Command | Có hạ tầng và mẫu DLL đăng ký lệnh/nhận yêu cầu trong clsRCB.Connection.vb. Luồng hiện có phục vụ quét/nhận bản vẽ; chưa có request/response cập nhật dầm theo phương án mới. Có thể phát triển ở RCB/ODA sau khi được phép code, không cần thêm điểm gọi vào mã KSD chỉ để đăng ký lệnh. |
| KSD bận, khóa đúng DWG khi chạy | Có dispatcher và mẫu báo busy cho lượt quét; host contract có sự kiện mở/đóng document | Chưa thấy contract IsBusy/khóa document/token document để bảo đảm toàn bộ lượt cập nhật. Run_Command trả Boolean không tự chứng minh KSD rảnh; CadCommandManager.Execute gọi action trực tiếp. Không được mặc nhiên coi lượt quét và mọi lệnh tương tác đều dùng chung khóa. |

Các điểm kỹ thuật còn ghi nhận, vẫn không sửa KSD; phần hoãn không phải điều kiện chặn phạm vi hiện tại:

- Đã hoãn theo mục 19: khả năng bảo đảm rollback và Undo của toàn bộ lần thay dầm qua API được hỗ trợ; không truy cập private field hoặc thêm reference ngược tới executable KSD để lách contract.
- Cách xuất các đối tượng tổng hợp tại RCB/core/ODA để giữ đủ XData và handle, đặc biệt ký hiệu cao độ; không nhân bản thuật toán đã có trong thư viện chung.
- Đã hoãn theo mục 20: điều kiện KSD rảnh và giữ/khóa document đích trong suốt lượt chạy. Việc duyệt đủ layout vẫn thuộc phạm vi đã chốt.
- Kiểm chứng runtime trong phạm vi hiện tại: hai layout Paper Space và Model Space, MOVE circle cùng dầm, lưu/mở DWG, mất/trùng mốc và XData đầy đủ của ký hiệu cao độ. Các kiểm chứng rollback/Undo chung và khóa/busy được hoãn theo mục 19–20. Chưa thực hiện thử nghiệm runtime trong lượt kiểm tra chỉ đọc.

Nguồn mã đã đối chiếu (đường dẫn và dòng tại thời điểm kiểm tra):

- [Contract host: layout, Draw, Extract, delete và editing](D:/11.Code/common/kcs_drawingvisual/CADHost/ODA/KCS_Interface_ODAHost.vb:4).
- [Adapter layout](<D:/11.Code/detaliing-softs/kcs-structural-detailing/KCS Structural Detailing/Interface/KCS_OdaObject.vb:301>), [batch vẽ](<D:/11.Code/detaliing-softs/kcs-structural-detailing/KCS Structural Detailing/Interface/KCS_OdaObject.vb:527>), [xóa theo handle](<D:/11.Code/detaliing-softs/kcs-structural-detailing/KCS Structural Detailing/Interface/KCS_OdaObject.vb:422>).
- [Extract None/current space](<D:/11.Code/detaliing-softs/kcs-structural-detailing/KCS Structural Detailing/Interface/Moduls/Func/molExtract_Object_v2.vb:21>), [đọc circle](<D:/11.Code/detaliing-softs/kcs-structural-detailing/KCS Structural Detailing/Interface/Moduls/Func/molExtract_Object_v2.vb:155>), [giữ handle/XData](<D:/11.Code/detaliing-softs/kcs-structural-detailing/KCS Structural Detailing/Interface/Moduls/Func/molExtract_Object_v2.vb:282>).
- [Vẽ primitive và truyền XData](<D:/11.Code/detaliing-softs/kcs-structural-detailing/KCS Structural Detailing/Interface/Moduls/molDraw_MainFunc.vb:78>), [Level_Symbol không truyền XData](<D:/11.Code/detaliing-softs/kcs-structural-detailing/KCS Structural Detailing/Interface/Moduls/molFunc_Unit.vb:100>).
- [Batch viewer không phải contract rollback](D:/11.Code/common/kcs_common_oda/Controls/ctrODA_Object.xaml.vb:3992), [operation ERASE](<D:/11.Code/detaliing-softs/kcs-structural-detailing/KCS Structural Detailing/CAD_Architect/06_Application/KCS.CAD.DocumentServices/CadDocumentService.vb:2850>).
- [Đăng ký lệnh động](<D:/11.Code/detaliing-softs/kcs-structural-detailing/KCS Structural Detailing/CAD_Architect/08_API/KCS.CAD.ManagedApi/CadManagedApi.vb:51>), [mẫu kết nối trong DLL ODA](D:/11.Code/detaliing-softs/RCB/2026/kcs_rcb_oda/clsRCB.Connection.vb:19), [adapter triển khai hiện có](D:/11.Code/detaliing-softs/RCB/2026/kcs_rcb_oda/Services/clsRCB_Import.vb:128).

## Các đề xuất chưa chốt

- Định dạng/schema XData cụ thể và nhu cầu lưu thêm handle hoặc chỉ mục phụ. Bộ bốn định danh trong XData, dấu hiệu BeamOrigin, quy tắc trùng mốc và vòng đời InstanceId đã chốt; không hỗ trợ ID bị thay đổi hoặc COPY làm trùng ID.
- Quy tắc dùng chung gốc renderer và công thức dịch hình mới về tâm circle đã chốt tại mục 18; còn cần đối chiếu cách lấy gốc và đọc tâm circle bằng API hiện có khi kiểm tra kỹ thuật.
- Tên nút, thời điểm lưu và gửi cập nhật, giao tiếp RCB–KSD. Phạm vi đã chốt là toàn bộ DWG đang mở, gồm Model Space và tất cả layout; còn cần xác minh cách thực hiện qua API hiện có mà không sửa KSD.
- Cơ chế KSD bận/giữ DWG đích và rollback/Undo chung đã tạm hoãn theo mục 19–20, không còn là yêu cầu cần chốt để làm phạm vi hiện tại. Các trường hợp ngoài MOVE đã chốt báo lỗi khi không tìm thấy handle; mất mốc thì bỏ qua lần triển khai đó và báo lỗi.

## Trạng thái triển khai sau yêu cầu "triển khai đi"

- Đã triển khai trong RCB/core/ODA. Không sửa nguồn, project, cấu hình, executable hoặc DLL trong thư mục KSD; không sửa thư viện dùng chung.
- Core bổ sung ProjectId cho dự án và DTO clsRCB_DrawingLink, clsRCB_UpdateRequest, clsRCB_UpdateResponse. Tệp cũ chưa có ProjectId cần mở/lưu bằng RCB trước khi triển khai liên kết. Khi lưu, chỉ nhận ProjectId mới về model sau khi lưu tệp thành công.
- XData liên kết dùng hậu tố |RCB_LINK_V1: và JSON mã hóa Base64, giữ phần XData nghiệp vụ phía trước. Chứa ProjectId/FloorId/BeamId/InstanceId và BeamOrigin. Dữ liệu hỏng hoặc thiếu ID không được tìm ghép theo tên/hình dạng.
- Lệnh triển khai JSON hiện có gọi Try_Draw_Linked: mỗi dầm/tầng trong lượt chèn có InstanceId mới, marker circle Ø2 mm trên KHONG_IN cùng định danh. Sheet/RBS độc lập không có ngữ cảnh dự án vẫn vẽ như trước; không tự liên kết với dầm trong MainWindow.
- Block COS_CD giữ nguyên block và nhận XData cùng nhóm dầm. Với cSTR_DrawingLevelSymbol, adapter dùng Render_Unit_LevelSymbol sẵn có để chuẩn bị các primitive rồi truyền cùng XData xuống từng phần. RebarNode được chuyển sang block KCS_SNODE có cùng XData trước Draw. Không sửa renderer backend KSD.
- Bản vẽ xuất từ Main giữ `COS_CD` nguyên block cho cả dầm full và bản chia. Bước lấy đoạn giao block cho đoạn chứa điểm chèn theo biên logic, kể cả khi hai đoạn cùng lặp hình gối. Dữ liệu chèn giữ tỷ lệ và XData của block sau khi dịch tới vị trí bố trí. [Ca kiểm tra Main và adapter](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/MainNativeExport.Tests.cs>).
- Sau khi bố trí bản full hoặc bản chia, bước chuẩn bị xuất đổi hình tròn trên lớp `STEEL_SNODE` thành `RebarNode`. Tâm chấm là điểm chèn, scale tính theo đường kính chấm đã bố trí so với đường kính chuẩn ở 1:25. ODA chèn `KCS_SNODE` với các thuộc tính đó, giữ layer và XData nguồn rồi bổ sung định danh lần triển khai.
- MainWindow có nút "Cập nhật dầm trên KSD", dùng các dòng đang chọn trong danh sách dầm (Ctrl/Shift để chọn nhiều). Lưu dự án thành công rồi gửi đường dẫn/ID nguồn qua kết nối localhost có sẵn. Không mở form quét/AI và không gửi bản nháp Designer.
- ODA dùng Get_Layout_List, Set_Active_Layout và Extract_Object(None) để quét toàn bộ space/layout. Gom nhóm theo bốn ID trên toàn DWG trước khi thay để phát hiện nhiều mốc/copy trùng ID cả khi nằm khác layout. Khôi phục layout ban đầu khi kết thúc.
- Mỗi lần triển khai hợp lệ được render lại từ JSON mới nhất; đọc tâm circle theo handle đang tồn tại, tính vector dịch theo mục 18. Vẽ hình/circle mới trước rồi mới xóa handle hình/circle cũ. Giữ nguyên InstanceId; chỉ tăng số cập nhật khi bước xóa trả thành công. Mất mốc, nhiều mốc, nhóm trải nhiều layout, không tìm thấy handle hoặc sai ID nguồn đều báo lỗi và không tự chèn bù.
- Kết quả trả về MainWindow gồm số lần triển khai cập nhật và lỗi từng nhóm. Packet cùng api_id được chặn thực hiện lặp trong bộ đệm hữu hạn của kết nối; giao diện chặn bấm lặp khi đang đợi kết quả.
- Chưa triển khai rollback/Undo chung, khóa document hoặc kiểm tra mọi lệnh bận của KSD theo mục 19–20. Nếu xóa cũ lỗi sau khi vẽ mới, báo rõ có hình mới để người dùng kiểm tra; không cam kết phục hồi tự động toàn bộ. COPY thiếu mốc hoặc chỉnh sửa định danh không được hỗ trợ phục hồi.
- Build Debug core/app/ODA thành công. Run-BeamUpdateTests.ps1 đạt 54 kiểm tra qua CAD host giả trên Model/Sheet1/Sheet2 và TCP localhost: nhiều lần chèn, giữ ID, MOVE toàn bộ hình, dữ liệu nguồn đổi, cập nhật lặp, giữ nét ngoài nhóm, mất/trùng mốc, COPY qua layout, lỗi vẽ, XData cao độ và phản hồi IPC. Bộ OriginMarkers đạt; hồi quy đạt 136 kết nối, 20 import, 572 editor và 33 dự án RBS, kèm trao đổi hai tiến trình.
- Chưa thử MOVE/in/lưu mở DWG trực tiếp bằng KSD native trong lượt triển khai này. Chưa chép bản DLL mới vào thư mục KSD; KSD đang nạp DLL cũ sẽ chưa có luồng cập nhật mới cho tới khi được nạp bộ DLL tương ứng.

## Chẩn đoán thông báo không gửi được yêu cầu — 30/10/2026

- Thông báo "Không gửi được yêu cầu cập nhật tới KSD." phát sinh trong clsRCB_CadConnection.Update_Beams khi Send_Packet trả False. Điểm gọi giao diện là btnUpdateCadBeams_Click; đây là luồng cập nhật các dầm đã lưu, chưa tới bước ODA tìm mốc hoặc dựng lại dầm. Menu nhận diện mặt bằng gọi Open_Plan_Cad riêng.
- Send_Packet hiện chỉ nhận response.status và trả False khi có exception, không chuyển response.error_msg hoặc ex.Message về msg_error. Vì vậy ảnh thông báo không đủ để xác định lỗi socket, trạng thái đầu nhận tại thời điểm bấm hoặc lỗi serialization cụ thể.
- Đã kiểm tra runtime chỉ đọc: KSD PID 12388 giữ listener 127.0.0.1:21032, RCB PID 27804 ban đầu giữ 127.0.0.1:20032. Sau đó RCB đã đóng, chỉ còn listener KSD. Các quan sát này không tái hiện thời điểm lỗi trên ảnh và không chứng minh gửi request thành công.
- Tệp kcs_rcb_oda.dll trong bin KSD có mốc 09:58, khác bản build ODA 11:10; kcs_common_api.dll và Newtonsoft.Json.dll của hai bin có cùng hash. Chưa xác nhận DLL managed thực tế trong tiến trình hoặc kết luận lệch phiên bản gây thông báo gửi thất bại.
- Lượt này chỉ chẩn đoán, không sửa code, thay DLL KSD hoặc gửi lại lệnh cập nhật vào DWG. Chưa tái hiện lỗi với đầy đủ response.error_msg.

## Lịch sử thống nhất

- 29/10/2026: Người dùng yêu cầu chức năng cập nhật các dầm được chọn từ MainWindow RCB và tuyệt đối không sửa KSD.
- 29/10/2026: Người dùng yêu cầu đánh dấu gốc từng dầm, dùng circle đường kính 2 mm trên layer không in.
- 29/10/2026: Người dùng chốt chỉ code khi được yêu cầu rõ; mọi thống nhất phải được cập nhật vào tệp Markdown.
- 29/10/2026: Người dùng chốt giả định circle luôn được MOVE cùng dầm; không cần giải quyết cơ chế giữ mốc đi cùng dầm trong thuật toán.
- 29/10/2026: Người dùng chốt cập nhật tất cả các lần triển khai của dầm được chọn trong DWG đang mở; mất mốc thì bỏ qua lần triển khai đó và báo lỗi. Chỉ cập nhật tài liệu, chưa code.
- 29/10/2026: Người dùng chốt dùng ProjectId + FloorId + BeamId + InstanceId trong XData của circle và toàn bộ đối tượng dầm để tìm và gom nhóm từng lần triển khai. Chỉ cập nhật tài liệu, chưa code.
- 29/10/2026: Người dùng chốt phạm vi layout là toàn bộ bản vẽ DWG đang mở, gồm Model Space và tất cả layout. Chỉ cập nhật tài liệu, chưa code.
- 29/10/2026: Người dùng yêu cầu chỉ làm việc khi tìm thấy handle. Ghi nhận điều kiện handle hợp lệ; dấu hiệu XData phân biệt mốc và quy tắc trùng nhiều mốc vẫn chưa chốt. Chỉ cập nhật tài liệu, chưa code.
- 29/10/2026: Người dùng chốt các trường hợp ngoài MOVE báo lỗi khi không tìm thấy handle; thay circle mới cùng hình dầm khi cập nhật; không hỗ trợ ID bị thay đổi. Chỉ cập nhật tài liệu, chưa code.
- 29/10/2026: Người dùng chốt dấu hiệu BeamOrigin trong XData nhận diện circle mốc; trùng nhiều mốc thì bỏ qua nhóm và báo lỗi. Vẽ mới tạo InstanceId mới, cập nhật giữ nguyên ID; không hỗ trợ COPY làm trùng ID. Chỉ cập nhật tài liệu, chưa code.
- 29/10/2026: Người dùng đồng ý dùng cùng gốc chuẩn renderer khi vẽ lần đầu và cập nhật; vector dịch bằng tâm circle hiện tại trừ gốc bản render mới. Chỉ cập nhật tài liệu, chưa code.
- 29/10/2026: Theo yêu cầu người dùng, chỉ đọc API và cập nhật kết quả đối chiếu toàn bộ layout vào tài liệu. Có thao tác nền để duyệt/tìm/đọc mốc/vẽ/xóa; chưa đủ bằng chứng về rollback/Undo chung, an toàn document/busy và XData đầy đủ của đối tượng tổng hợp. Không sửa code, không build, không sửa KSD.
- 29/10/2026: Người dùng tạm bỏ qua mục 2 (rollback/Undo chung) và mục 3 (KSD bận/giữ DWG đích) của kết quả kiểm tra; yêu cầu gắn thêm XData cho block cao độ. Cập nhật phạm vi và yêu cầu trong tài liệu, chưa code, không sửa KSD.
- 29/10/2026: Người dùng yêu cầu "triển khai đi". Đã triển khai luồng MainWindow–localhost–ODA theo phạm vi trên, build và kiểm tra tập trung/hồi quy; không sửa KSD hoặc thư viện chung. Giữ các giới hạn runtime và tính năng đã hoãn như ghi tại mục trạng thái triển khai.

## Tiến trình cập nhật dầm trong DWG — 30/10/2026

- Quy tắc backend thống kê RBS đã được sửa ở lệnh chèn độc lập `RBS_Draw`: core chỉ cung cấp mặt cắt và dữ liệu CTK mới; bảng trong KSD dùng `cadHost.Draw_CTK`, không dùng primitive của bảng preview kcs_rcb_app. Thao tác này không sửa schema liên kết hoặc quy tắc tìm/thay dầm trong tài liệu; chi tiết phạm vi, kiểm chứng và giới hạn tại `THUAT_TOAN_THONG_KE_RBS.md`.

- Bấm nút cập nhật dầm trên Main kiểm tra lựa chọn, tự lưu nếu còn thay đổi hoặc chưa có tệp rồi mới gửi yêu cầu và hiện tiến trình cập nhật. Khóa thao tác Main trong lúc chờ, đóng progress và khôi phục trạng thái khi thành công, lỗi hoặc hết thời gian chờ. Hủy/lỗi lưu thì dừng trước khi gửi CAD.
- Ban đầu hiện đang gửi yêu cầu tới KSD. DLL RCB gửi trạng thái thực: đọc dự án; tìm liên kết trong từng layout; xử lý/dựng lại dầm theo tên; từng lần triển khai và layout; kiểm tra mốc/handle; vẽ bản mới; xóa hình cũ. Thanh tiến trình tính theo dầm nguồn đã xử lý, không mô phỏng phần trăm thời gian hoặc số đối tượng CAD.
- Bổ sung packet tiến trình action 7 theo api_id trên giao thức localhost hiện có. Chỉ callback của yêu cầu đang chờ được nhận; packet muộn/sai ID bị bỏ qua, callback hiển thị lỗi không làm dừng listener hoặc kết thúc yêu cầu cập nhật. Callback được dọn khi yêu cầu kết thúc/đóng kết nối.
- Cần nạp DLL kcs_rcb_oda mới để có nội dung từng bước; DLL cũ vẫn trả kết quả và app giữ thông báo chờ chung. Không sửa thư viện chung, KSD, điểm khởi tạo kết nối hoặc quy tắc tìm/thay dầm.
- Build Debug app và DLL đạt. Kiểm tra cập nhật dầm: 57 checks với CAD giả lập, ba layout và IPC; truyền tiến trình: 11 checks với hai đầu localhost thật. Chưa kiểm chứng thao tác trong CAD native.

## Kiểm tra thay đổi và hiển thị danh sách trước cập nhật — yêu cầu ngày 30/10/2026

- Khi bấm Cập nhật, kiểm tra các dầm trong phạm vi đang chọn và mở View liệt kê các dầm có thay đổi so với bản đã triển khai/cập nhật thành công gần nhất trong DWG, trước khi thực hiện thay hình.
- Dầm không thay đổi không đưa vào danh sách cần cập nhật và không dựng lại trong DWG. Mốc đối chiếu là bản đã triển khai thành công, không phải lần lưu tệp RCB trước đó hoặc cờ thay đổi chung của dự án.
- Việc đối chiếu cần xét từng lần triển khai, vì cùng một dầm có thể có các lần triển khai đang ở phiên bản khác nhau. View tập hợp theo dầm; chỉ những lần triển khai có thay đổi mới cần cập nhật.
- Luồng mong muốn: bấm Cập nhật → tự lưu qua luồng hiện có → kiểm tra khác biệt → hiển thị View các dầm thay đổi → thực hiện cập nhật sau bước xem trước. Nếu không có thay đổi thì thông báo, không thay hình.
- Đã triển khai theo yêu cầu tiếp theo: Main tự lưu rồi gửi yêu cầu chỉ đọc, View vRCB_CadUpdateConfirm gom theo dầm, hiển thị tên, số lần triển khai thay đổi và layout; nút Cập nhật sang KSD xác nhận toàn bộ danh sách, Hủy/đóng không gửi lệnh thay hình. Không có khác biệt thì thông báo; lỗi/thiếu dấu được báo riêng và không tự coi là dầm thay đổi.
- Dấu RCB_SOURCE_V1 dùng hàm MD5 có sẵn trong kcs_common.clsFunc (không phục vụ bảo mật), bao gồm JSON dầm nguồn, tên/cao độ tầng, thiết lập render, ghi chú và cấu hình đồ họa. Không dùng dirty state hoặc thời gian lưu. Dấu được tính trước render và truyền qua kết quả dựng/multi-floor tới XData liên kết khi chèn; so sánh theo circle của từng InstanceId, không đổi khi MOVE. So sánh toàn bộ dữ liệu nguồn/thiết lập là bảo thủ: thay trường chưa ảnh hưởng nét vẫn có thể yêu cầu cập nhật.
- Bản cũ thiếu dấu dữ liệu bị bỏ qua và báo rõ, không tự suy đoán bản trước hoặc gắn dấu mới khi chưa thay hình. Đây là giới hạn tương thích; chỉ các lần triển khai bằng luồng mới có mốc đối chiếu.
- Bước xem trước chỉ quét/kiểm tra, không render/vẽ/xóa. Sau xác nhận quét lại, chỉ thay những InstanceId đã xác nhận còn khớp dấu cũ/mới, handle mốc và layout. Dữ liệu hoặc mốc thay đổi sau khi xem trước thì báo yêu cầu kiểm tra lại. Dầm không đổi không render hoặc thay hình. Vẫn giữ thứ tự vẽ mới rồi xóa cũ và giới hạn chưa có rollback/Undo chung.
- Giao thức cập nhật mới dùng action 8 thay action 5 để DLL cũ không hiểu nhầm yêu cầu xem trước thành lệnh vẽ ngay. Cần nạp đồng bộ core/ODA mới; đầu nhận cũ có thể không phản hồi và app báo hết thời gian chờ. Không sửa hoặc chép DLL vào KSD, không sửa thư viện dùng chung.
- Build Debug core/app/ODA đạt. Run-BeamUpdateTests.ps1 đạt 100 điều kiện qua CAD giả lập ba layout/IPC; Run-CadUpdateConfirmTests.ps1 đạt 14 kiểm tra Main–View thật–localhost (gộp danh sách, Hủy, xác nhận, khôi phục UI), ảnh thật tại kcs_rcb_app/Tests/artifacts/cad-update-confirm/confirm-view.png. Hồi quy tự lưu đạt 11 kiểm tra. Chưa chạy trên DWG KSD native.

## Tự lưu trước khi cập nhật CAD — 30/10/2026

- Theo yêu cầu mới, nút cập nhật CAD tự gọi SaveCurrentProject(False) nếu dự án có thay đổi, chưa có đường dẫn hoặc tệp đích không tồn tại. Bỏ thông báo yêu cầu người dùng bấm Lưu thủ công trước. Đây là tự lưu khi bấm cập nhật, không phải tự lưu theo thời gian hoặc khi chọn/chỉnh dầm.
- Dùng nguyên luồng Lưu/Progress, bản chụp cấu hình và ghi tệp nguyên tử hiện có; cập nhật thời gian lưu và trạng thái đã lưu. Dự án chưa có tên mở hộp Lưu thành hiện có; hủy hoặc lưu lỗi thì không tạo/gửi yêu cầu CAD. Dự án đã lưu và không thay đổi không ghi lại tệp thừa.
- Khóa cờ gửi lặp và nút cập nhật trước cả bước lưu. Chỉ tạo request với tên tệp hiện hành sau khi lưu thành công; các nhánh thoát/hủy/lỗi đều qua Finally để khôi phục trạng thái. Sau bước lưu thành công mà CAD lỗi, dự án vẫn đã được lưu, không hoàn tác tệp đã lưu.
- Build Debug kcs_rcb_app thành công. Tests/Run-CadUpdateAutoSaveTests.ps1 đạt 11 kiểm tra tích hợp handler với cửa sổ WPF thật: dự án bẩn được lưu, thời gian lưu/dirty state cập nhật, tệp sạch không ghi lại, tệp thiếu được tạo và lỗi khóa tệp giữ tệp cũ/trạng thái chưa lưu, luôn khôi phục enabled/busy. Chỉ dùng tệp thử, tách Loaded/ghi kích thước, không kết nối hoặc sửa DWG thật; chưa tự động hóa thao tác hủy hộp Lưu thành native. Không sửa KSD, ODA hoặc thư viện chung.

## Xuất mới trực tiếp từ MainWindow sang KSD — yêu cầu triển khai ngày 30/10/2026

> Luồng chèn hiện hành đã được thay theo yêu cầu ngày 03/11/2026 ở mục “Chèn đúng bản full hoặc kết quả chia Main”; các bước render/chia tại đầu nhận trong phần ngày 30/10 là lịch sử.

- Người dùng yêu cầu tạo một nút xuất trực tiếp qua localhost. Phạm vi triển khai: các dầm đang chọn trong tầng hiện tại của MainWindow, gồm dầm đầy đủ và RBS; không thêm lựa chọn phạm vi hoặc View trung gian.
- Luồng: tự lưu nếu còn thay đổi/chưa có tệp → gửi đường dẫn dự án đã lưu và ProjectId/FloorId/BeamIds qua kcs_common_api → DLL ODA đọc/render bằng pipeline hiện có → người dùng chọn một điểm chèn ở KSD → vẽ một lô và trả trạng thái. Hủy điểm chèn không vẽ; lỗi không báo thành công.
- Khi xuất đúng một dầm, adapter ODA dùng `điểm pick − RenderOrigin` làm độ dịch chung cho toàn bộ hình đã nhận. Dấu gốc liên kết của dầm rơi đúng điểm pick và được dùng lại khi cập nhật DWG.
- Xuất mới tạo InstanceId và mốc/liên kết/dấu dữ liệu theo Try_Draw_Linked hiện có để nút cập nhật nhận diện được về sau. Không tìm/xóa hoặc thay các lần triển khai cũ trong luồng xuất mới.
- Bổ sung giao thức/adapter trong ba project RCB; tuyệt đối không sửa hoặc thay tệp đầu ra KSD. KSD cần đang mở kết nối RCB và được nạp DLL ODA hỗ trợ lệnh xuất mới; phiên đang nạp DLL cũ không tự có chức năng này.
- Trạng thái tại thời điểm ghi mục này: đã chốt phạm vi và đang triển khai, chưa coi là đã kiểm chứng.

## Chèn đúng bản full hoặc kết quả chia Main — 03/11/2026

- Dầm chưa có kết quả chia được Main nhận trong phiên: chèn bản full. Dầm đã chia: chèn đúng các đoạn, mặt cắt và khung đã nhận; không kèm thêm bản full trùng. Một lô được chọn lẫn hai loại. Không tự gọi chia để chèn hoặc suy trạng thái đã chia chỉ từ map hệ số khung.
- Main dùng snapshot đang hiển thị nếu có đủ các dầm đã chia cần xuất; nếu không, dùng snapshot đã nhận của đúng tầng. Chỉ lọc ID, giữ Offset, điểm cắt, nội dung DIM, tỷ lệ hình dọc/mặt cắt và hệ số/kích thước khung. Chọn một thành viên khung chung vẫn giữ hình học khung, loại nội dung dầm không chọn; không xếp lại vị trí.
- Snapshot chia không khớp dữ liệu nguồn thì báo lỗi, yêu cầu chia lại trên Main trước khi gửi. Dầm full không bị chặn bởi snapshot cũ của dầm khác. Snapshot là dữ liệu phiên, không lưu trong JSON; mở lại dự án không tự khôi phục trạng thái chia từ hệ số.
- Luồng mới: tự lưu → Progress chuẩn bị native từ cache/full và snapshot Main → xác nhận đầu nhận hỗ trợ native Main → gửi đường dẫn/ID, payload whitelist, checksum bản vẽ/tệp và MVID core → adapter kiểm tra trước khi hỏi điểm → chọn điểm → vẽ bằng `Try_Draw_Linked` hiện có. Đầu nhận không render, bố trí DIM hay chia lại payload Main.
- Giao thức chèn Main dùng action 11, phản hồi 10/progress 7; probe năng lực `RCB_EXPORT_MAIN_V1`. Đầu nhận cũ chỉ ACK `ok` bị từ chối trước lệnh chèn. Caller cũ không có payload giữ action 9; luồng nhập JSON/cập nhật cũ không đổi trong lượt này.
- Giữ Progress chuẩn bị/gửi/chờ/vẽ, ẩn khi chọn điểm để không che DWG, khôi phục tương tác trong `Finally`. Hủy điểm không vẽ; thiếu handle/lỗi vẽ dùng hoàn tác hiện có. Vẫn cấp InstanceId mới và circle Ø2 không in cho mỗi dầm nguồn; không sửa quy tắc tìm/cập nhật liên kết.
- Core/RCB/ODA build đạt; kiểm tra Main/native/adapter qua CAD host giả đạt 112, TCP localhost cổng riêng đạt 11. Xem [bằng chứng và giới hạn](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/MAIN_NATIVE_EXPORT.md>). Chưa kiểm chứng DWG thật hoặc tự thay DLL trong KSD; cần core/ODA đồng nhất đã được host nạp qua cơ chế hiện có. Không sửa KSD/thư viện chung.

## Chọn dầm trong View xác nhận cập nhật — 30/10/2026

- Bảng xác nhận chỉ còn hai cột: checkbox Chọn và Tên dầm. Mỗi dầm thay đổi một dòng, mặc định tích chọn; không còn cột số lần triển khai/layout.
- Xác nhận chỉ gửi BeamIds và ApprovedChanges của các dầm được tích, giữ đủ các lần triển khai đã đối chiếu của từng dầm. Bỏ chọn hết thì nhắc chọn ít nhất một dầm và giữ View mở; Hủy/đóng không gửi cập nhật. Không thay thuật toán tìm/so sánh trong DWG.
- Build Debug kcs_rcb_app đạt; 18 kiểm tra Main–View WPF–TCP localhost đạt trên cổng test riêng, gồm checkbox cập nhật binding ngay, lọc cả BeamIds và các lần triển khai, chưa chọn, Hủy, xác nhận và khôi phục trạng thái Main. Đã xem ảnh thật tại Tests/artifacts/cad-update-confirm/confirm-view.png của app: D1 được chọn, D2 bỏ chọn. Không thao tác DWG hoặc sửa KSD/thư viện chung.

### Kết quả triển khai xuất mới qua localhost — 30/10/2026

- Đã thêm một nút Xuất sang KSD trên thanh công cụ MainWindow, cạnh nút cập nhật. Xuất phạm vi các dầm đang chọn; dùng theme KCS có sẵn và font chung. Không thêm menu hoặc View chọn JSON/phạm vi.
- Main tự lưu qua luồng hiện có nếu còn thay đổi/chưa có tệp. Trong lúc gửi/chờ chọn điểm, khóa thao tác và chặn bấm lặp; mọi kết quả/hủy/lỗi đều khôi phục trạng thái. Thông báo hướng dẫn chuyển sang KSD; không đặt progress topmost che vùng chọn điểm.
- Protocol dùng action 9/10 trên TCP localhost hiện có của kcs_common_api. Gửi đường dẫn JSON đã lưu, ProjectId, FloorId, BeamIds; ODA xác minh nguồn, render cùng chia khung/cấu hình đang có rồi gọi command rcbexport để chọn điểm trên UI của host. Command do DLL đăng ký khi cần, không sửa KSD.
- clsRCB_Export dùng Try_Load/Try_Render/Try_Draw_Linked hiện có. Một lần chèn cho cả lô, giữ thứ tự trong tầng, hỗ trợ RCB/RBS và cấp InstanceId/mốc/dấu nguồn mới để cập nhật về sau. Không xóa hình cũ. Trả riêng ok/cancelled/busy/error; lỗi hoặc thiếu handle không báo thành công.
- Chặn request trùng api_id ở đầu ODA (đang chạy và đã trả kết quả), trả lỗi khi không đăng ký/chạy được command. Xuất/quét/cập nhật không chen nhau trong khi đang chọn điểm hoặc thay hình. Đóng kết nối giải phóng các request đang chờ; hết thời gian chờ hướng dẫn kiểm tra DWG trước khi gửi lại.
- Build Debug core/app/ODA thành công. 49 kiểm tra xuất đạt: service, Main thật, tự lưu trước gửi, lưu lỗi không gửi, đủ/thiếu ID, dầm full và RBS, liên kết/mốc không in, command/UI thread, lỗi vẽ/thiếu handle, hủy, bận, gửi trùng, packet lỗi và offline. Hồi quy cập nhật đạt 100 checks; xác nhận Main–View–IPC đạt 18 checks.
- KSD đang chạy giữ cổng thật nên kiểm thử dùng bản build fixture từ cùng nguồn, chỉ thay hai hằng cổng trong bản sao giao thức; cổng và binary sản phẩm vẫn là 20032/21032. CAD host giả, TCP localhost thật và WPF thật; chưa xác minh chọn điểm/vẽ DWG native. Không dừng hoặc thay tệp đầu ra của KSD. KSD cần được nạp bộ core/ODA mới để nhận action xuất; chưa tự triển khai bộ DLL vào KSD.

### Kiểm tra triển khai tại máy — 30/10/2026

- Khi kiểm tra, không có tiến trình KCS Structural Detailing hoặc kcs_rcb_app; AutoCAD 2023 đang mở riêng. Không có listener trên 21032/20032. Vì vậy chưa thể xác nhận DLL đã nạp hoặc thử nhận trong KSD thật.
- Thư mục KSD bin/Debug còn core/ODA từ 18:40, khác SHA256 bộ build RCB hiện tại. Đọc metadata xác nhận ODA trong KSD chưa có action xuất 9/10; bản mới đã có, đúng cổng 21032/20032. Các chữ ký clsRCB mà executable KSD tham chiếu vẫn tồn tại trong DLL mới.
- Mã hiện tại chỉ gọi RCB_Api từ luồng nhập hoặc nút quét; chưa tự mở đầu nhận RCB khi KSD khởi động. Chỉ chép DLL mới chưa bảo đảm mở KSD là nhận được ngay.
- Đã chuẩn bị hai DLL core/ODA và manifest SHA256 trong kcs_rcb_oda/Tests/artifacts/ksd-deployment-check-20261030; chưa thay tệp KSD. kcs_common_api.dll tại hai nơi có cùng SHA256, không cần thay.
- Phương án cần người dùng cho phép ngoại lệ quy tắc không sửa KSD: đồng bộ hai DLL đã chuẩn bị và gọi RCB_Api(_odaHost, msg_error) trong OnWindowLoaded của MainWindow.xaml.vb, sau InitializeCadExtensions. Sau đó build/mở KSD và kiểm tra nhận yêu cầu xuất. Đây mới là đề xuất, chưa sửa hoặc triển khai vào KSD.

### Đối chiếu ảnh mặt cắt thiếu đai — 30/10/2026

- Tệp thử KSD-live-export.json đã chuẩn bị cho kiểm tra kết nối có dầm B300/H500, thép trên 2Ø22, dưới 2Ø16; mọi nhịp đều có StirrupZones rỗng và StirrupSettings = null. Create_Default_Model hiện cũng tạo mẫu này, chưa bố trí đai.
- Renderer mặt cắt dầm đầy đủ chỉ ghép nét/ghi chú đai khi HasMainStirrup = true; điều kiện lấy từ vùng đai chính bao phủ vị trí cắt. Với dữ liệu thử trên, renderer không tạo nét và ghi chú đai ngay từ core. Adapter KSD hiện có nhánh vẽ Stirrup_Round/Stirrup_C; chưa có bằng chứng lỗi bỏ nét của adapter trong tình huống này.
- Kết luận trên xác minh dữ liệu thử và mã hiện có; chưa đối chiếu tệp dự án gốc của ảnh nếu người dùng đã đổi sang dự án khác. Chưa thay mặc định hoặc tự bổ sung dữ liệu đai vào dự án người dùng.
