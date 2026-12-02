# Đọc trực tiếp RCBc4 vào RCB 2026

Ngày triển khai và xác minh: 04/11/2026. Phạm vi được duyệt: đọc hình học trước, sau đó chuyển cốt thép theo quy tắc exporter RCBc 2023. Không sửa RCBc, KSD hoặc thư viện dùng chung.

## Luồng sử dụng và tính nguyên tử

- Từ 05/11/2026, nút có biểu tượng RCBc ở đầu thanh công cụ dọc bên trái mở riêng `.rcbc4`. **Tệp → Mở file…** chấp nhận `.json` và `.rcbc4`. Hai điểm vào dùng cùng luồng mở dự án.
- `clsRCB_RCBcReader.Read_Geometry` phân nhánh `.rcbc4` sang phần hình học, giữ đường đọc `.rcb2` cũ. `Read_Project` đọc `.rcbc4` trực tiếp thành ứng viên độc lập, không xuất tệp `.rcb2` trung gian.
- Hoàn tất toàn bộ hình học rồi mới chuyển thép. Lỗi nguồn, lỗi callback hoặc lỗi dựng trả thất bại qua danh sách lỗi; không nhận một phần tuyến/tầng.
- `clsRCB_Project.Try_Load_With_Preview` dùng nguyên pipeline mở dự án, nhóm worker STA, kiểm tra render, cache tầng/dầm và Progress hiện có. Main chỉ nhận sau khi chuẩn bị xong; lỗi phục hồi cả dự án, đường dẫn và cache cũ.
- Sau khi mở thành công và hiển thị preview, hộp kết quả RCBc ghi tên file trên thanh tiêu đề. DataGrid chỉ đọc liệt kê tên và số dầm từng tầng theo thứ tự dự án, tô đỏ tầng 0 dầm và hiển thị tổng số tầng, tổng số dầm bên dưới bảng.
- Nút xóa tầng trống chỉ xóa các tầng 0 dầm khỏi dự án trong bộ nhớ. Hộp kết quả cập nhật bảng và tổng số, đồng thời vô hiệu hóa nút khi hết tầng trống. Main cập nhật lựa chọn, dùng lại preview đã chuẩn bị nếu tầng đang chọn bị xóa. File nguồn chỉ được đọc.
- Từ 05/11/2026, kiểm tra bố cục chung bỏ qua va chạm giữa hai DIM và tiếp tục kiểm tra va chạm ghi chú với DIM. Xem [quy tắc pipeline render chung](THUAT_TOAN_SAP_XEP_DAM.md#quy-tắc-bắt-buộc-cho-pipeline-render-chung).
- File nhập chưa có đường dẫn lưu JSON và được đánh dấu có thay đổi. Lưu lần đầu yêu cầu chọn `.json`; không ghi vào `.rcbc4` nguồn.

## Hình học

- Dùng parser `clsSYS_DATA_Tag.DataTagString_to_Array`/`STR_DATA_TAG` của `kcs_common`. Adapter kiểm tra ngoặc và nội dung ngoài tag trước khi gọi parser cũ, tránh lặp vô hạn với chuỗi hỏng. Không viết parser nghiệp vụ thay thế trong sản phẩm.
- Đọc các bảng `cSTR_Story`, `Data_Plan_Table`, `Data_Beam_Table`, `Data_Beam_Span_Table`, các bảng đường dầm/cột/vách mặt bằng; không cần nạp bảng nội lực.
- Kiểm tra ID dương và trùng bằng `HashSet(Of Integer)` riêng cho mỗi bảng. Thứ tự dòng nguồn và thông báo lỗi theo bảng, dòng được giữ.
- Giữ ID, tên, thứ tự mặt bằng/dầm theo `order_id`. Nhịp giữ thứ tự dòng nguồn của từng tuyến như `DataTable.Select` không sort trong RCBc cũ. Cao độ lấy tầng đầu tiên trong `story_ids`, đổi mm sang m như `Return_Plan_Level_by_ID` cũ; không nhân bản mặt bằng điển hình thành các tầng khác.
- Giữ `bar_capacity` theo từng nhịp. Lõi mặt cắt dùng kiểu của nhịp tại vị trí cắt, kể cả khi tuyến có nhiều kiểu bố trí. JSON cũ thiếu trường cấp nhịp tiếp tục dùng kiểu chung của tuyến. Mẫu dầm đơn giản giữ bố trí tự do.
- Nhịp giữ L/B/H theo mm, Dx = B/2, Dy = 0 theo exporter cũ. Chỉ chuyển tiết diện chữ nhật; không biến mã FULL hay mã `span_type` thành profile nhấn Type1–Type4.
- Nhận đầu tuyến từ `line_labels`/p1/p2; gối ưu tiên vách → cột → đầu dầm ngang → điểm nằm trên dầm ngang. Giữ điều kiện góc π/100 của RCBc cũ. Chiều cột: tuyến gần đứng dùng t2, còn lại dùng t3. Vách đầu mút dùng B300/Dx150 như bản cũ; vách giữa có khoảng hở thì chia khoảng hở vào hai nhịp và dùng bề rộng hở cho gối.
- RCBc cũ không xuất H cột/vách. Adapter RCB mới lấy H từ chiều cao tầng nguồn; không coi đây là H đã lưu trong exporter cũ. Gối tự do dùng tiết diện nhịp kề làm dữ liệu biểu diễn hợp lệ, giữ chiều dài nhịp. Gối dầm ngang lấy B/H của dầm giao; đầu tuyến được đổi thành console theo điều kiện Mmin đầu so với giữa nhịp của exporter cũ.
- Sàn hai bên mặc định 120 mm, offset 0, không có subpoint: đây là quy tắc exporter cũ, không phải số liệu sàn thực đọc từ mô hình. Không suy diễn điểm nhấn/hình học profile từ nội lực.

## Cốt thép

- Ánh xạ serial tám trường A_n/B_i/C_m/D_j/E_k/F_t/G_k3/H_t3 vào `cSTR_Rebar_Serial_Info` hiện có trong `kcs_design_core_v2`; không tạo model serial mới.
- Adapter riêng một tuyến giữ thứ tự và điều kiện nhóm của `molFile_RCB.Get_Bar_List`: thép chủ trên → chủ dưới → tăng cường trên → tăng cường dưới. Giữ phân đoạn tại chỗ đổi sức chứa, đổi bề rộng và điều kiện nối theo chênh biên 50 mm hoặc dốc 1/6 qua gối. Giữ cách cộng phần M đều vào thép chủ của bản cũ.
- Biểu thức so Dx cùng chính nó trong bản cũ luôn bằng 0; adapter bỏ hạng tử vô hiệu này, không tự bổ sung quy tắc tách mới. Bản oracle lịch sử giữ nguyên biểu thức để đối chiếu.
- M/K trên: đầu kiểu 1 vươn vào nhịp kề; kiểu 2 neo tại gối. M/K/K3 dưới: kiểu 1 lùi vào nhịp, kiểu 2 neo tại gối, kiểu 3 kết thúc tại mép gối. Không ánh xạ số kiểu cũ sang enum mới một cách máy móc.
- K3 trên lấy số lượng `G_k3` và đường kính `H_t3` tại đầu, giữa và cuối nhịp. Dùng hai mốc K3 trên theo chiều dài thông thủy hiện có để chia ba vùng. Gom các vùng kề có cùng số lượng và đường kính. Qua gối chỉ gom khi bề rộng bằng nhau và thỏa điều kiện nối biên trên hiện hành. Đây là ánh xạ bổ sung vì exporter RCBc 2023 chỉ có quy tắc xuất K3 dưới.
- Mốc trong nhịp dùng `Try_Get_Standard_Stations`, `Try_Create_Station_Node` và hai hàm lấy mép thông thủy hiện có của core. Giữ vai trò AutoLeft/AutoRight cho mốc chia nhịp; mốc mép gối giữ Manual. Renderer/thiết lập neo hiện hành dựng đầu thanh; không sao chép renderer cũ.
- Đai lấy thiết kế tại A_SNode như exporter cũ: đường kính, phân bố 1/4/đều, A1/A2; một nhánh dùng đai móc, các trường hợp còn lại dùng đai đơn theo quy tắc cũ. Từ 05/11/2026, sau khi chuyển đủ thép chủ I trên và dưới, gọi `clsRCB_StirrupLayout.TryBuildZones` cho từng nhịp theo thiết lập đã đọc, rồi lưu vùng đai vào model ứng viên để dùng khi dựng và lưu dự án. Không tạo đai bổ sung. Lỗi bố trí báo rõ tầng, dầm và nhịp.
- Không chạy `Ensure_Main_Bars` khi chuyển nguồn. Khi mở Designer, overload giữ dữ liệu hiện có không kéo đoạn chủ đầu tiên phủ toàn tuyến hoặc đổi số lượng. Chữ ký overload một tham số cũ được giữ tương thích.
- Core cho phép nhiều đoạn I cùng lớp khi các đoạn theo gối nối tiếp phủ kín 0..L toàn tuyến. Vẫn chặn thanh đơn bị rút ngắn, thiếu đoạn, khoảng hở, đảo chiều, chồng đoạn và bỏ mảnh chủ; không bỏ kiểm tra hình học hoặc va chạm.

## Giới hạn

- Chưa chuyển mô hình tính, nội lực, tổ hợp, vật liệu tính toán, kiểm tra nứt/võng/xoắn hoặc thép hông thành chức năng RCB.
- Thiếu thép chủ cả một lớp hoặc thiếu thông số đai trả lỗi, không tự tạo thép thay nguồn.
- Quy tắc vách/console/gối tự do có source đối chiếu nhưng chưa có fixture thực riêng trong lượt này; không xem 48 tuyến đạt là xác minh tất cả hình học RCBc4 hoặc mọi phiên bản file. Không đổi quy tắc cũ để sửa các giới hạn nghiệp vụ chưa được duyệt.
- Kiểm chứng ở tỷ lệ bản vẽ 1:25, backend WPF/worker. Chưa thao tác hộp thoại mở/lưu trên UI và chưa kiểm chứng DWG/KSD native. Giữ các kiểm tra DIM/ghi chú/bố trí của pipeline chung.

## Nguồn và bằng chứng

- [Reader hình học](../kcs_rcb_app/Func/RCB/Services/clsRCB_RCBcReader.RCBc4.vb), [adapter thép](../kcs_rcb_app/Func/RCB/Services/clsRCB_RCBcReader.Rebar.vb), [caller mở dự án](../kcs_rcb_app/Func/RCB/Services/clsRCB_Project.vb).
- Mã gốc: `D:/KCS-DevTeam/design-softs/rcbc_2023/File/molFile_RCB.vb`, các hàm `Export_RCB2020_Ex`, `Export_RCB_Tranfer_Beam_Design_to_RCB_Element`, `Get_Bar_List`, `Check_Can_NhanThep`; thứ tự nguồn theo `Tranfer_Span_Data` trong `molFunc.vb` và khởi tạo bảng trong `molSYS_TYPE.vb`.
- [Hồi quy và kết quả](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/RCBC_IMPORT.md>), [fixture oracle thuật toán cũ](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/Fixtures/RCBcLegacyOracle.vb>). Oracle chỉ nằm trong Tests, không liên kết vào sản phẩm.
