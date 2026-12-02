# Bản đồ tài liệu RCB và quy tắc xác minh

Ngày chuẩn hóa tài liệu: 03/11/2026. Bản khởi tạo chỉ sửa Markdown; các báo cáo bổ sung sau đó ghi riêng build/kiểm thử đúng phạm vi, không chứng nhận DWG từ kết quả harness.

## 1. Nguồn quy tắc

- [CodeX/AGENTS.md](../../../../dll/CodeX/AGENTS.md): cách làm việc, tái sử dụng, xác minh và giới hạn phạm vi.
- [Software_Functions_Chatbot_Template.md](../../../../dll/CodeX/Software_Functions_Chatbot_Template.md): mẫu KB 0.3, không phải dữ liệu chức năng thực tế.
- [AGENTS core](AGENTS.md), [AGENTS app](../kcs_rcb_app/AGENTS.md), [AGENTS ODA](../kcs_rcb_oda/AGENTS.md): quy tắc chuyên biệt từng project. Giữ quy tắc project khi khác ví dụ chung về form/spacing, và ưu tiên yêu cầu trực tiếp.

## 2. Sản phẩm và chủ sở hữu

| Thành phần | Vai trò đã đối chiếu | Nguồn |
| --- | --- | --- |
| kcs_rcb_app | Ứng dụng MainWindow, dự án/tầng/dầm, điều phối editor/preview/CAD | [MainWindow](../kcs_rcb_app/MainWindow.xaml.vb) |
| kcs_rcb_core | Thư viện model/editor/render/chia/bố trí và kiểm tra | [Project](kcs_rcb_core.vbproj), [pipeline chung](THUAT_TOAN_SAP_XEP_DAM.md#quy-tắc-bắt-buộc-cho-pipeline-render-chung) |
| kcs_rcb_oda | Adapter nhận CAD host, extract/import/export/update và localhost | [clsRCB](../kcs_rcb_oda/clsRCB.vb), [connection](../kcs_rcb_oda/clsRCB.Connection.vb) |
| KSD | Host bên ngoài; không thuộc phạm vi được sửa hoặc chứng nhận từ các báo cáo mock | [contract host trong nhật ký ODA](../kcs_rcb_oda/TONG_HOP_CHUC_NANG.md) |

Không tạo ba bộ tên menu trùng nhau cho ba project. AssemblyVersion hiện cùng `1.0.0.0` không đủ xác định một bộ cài; cần phạm vi source hoặc DLL/bộ phát hành cụ thể.

## 3. Tài liệu cho chatbot/người dùng

Nguồn chức năng chuẩn hóa: [TONG_HOP_CHUC_NANG.md](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md).

- Mỗi mục ghi tên chức năng, vị trí mở, điều kiện nếu có và các bước đánh số. Hỏi đáp chỉ đọc các mục đã xác minh.
- Bản hiện tại nội bộ, chưa phát hành; mức xác minh source được ghi rõ, không trình bày thành đã thử UI/KSD trực tiếp.
- Bổ sung sau chuẩn hóa ngày 03/11/2026: mục [Chọn và đổi kích thước khung](../kcs_rcb_app/TONG_HOP_CHUC_NANG.md#chọn-và-đổi-kích-thước-khung) đã đối chiếu handler/contract và kiểm tra WPF cho hệ số khung, chọn nhiều bằng quét/Shift và Enter áp dụng hàng loạt. Căn cứ tại [MULTI_SPACE_SELECTION](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/MULTI_SPACE_SELECTION.md>); chưa chứng nhận DWG/KSD hoặc mọi bộ cài. Khung chia nhập hệ số, không nhập mẫu số 25/50.
- Bảng Main/CTK đang tạm ngừng. Xem [tài liệu tham khảo CTK](THAM_KHAO_BANG_THONG_KE_CTK.md) để tra cứu lịch sử triển khai.
- Chưa có mục nghiệp vụ chuyên môn/tiêu chuẩn được duyệt. Không suy công thức thiết kế từ tên editor hoặc tài liệu thuật toán.

## 4. Nhật ký module

| Tài liệu | Dùng để làm gì | Không dùng để kết luận |
| --- | --- | --- |
| [TONG_HOP core](TONG_HOP_CHUC_NANG.md) | Mốc triển khai, kiểm tra, giới hạn theo module | Mọi mục lịch sử đều đang hiện hành |
| [TONG_HOP ODA](../kcs_rcb_oda/TONG_HOP_CHUC_NANG.md) | Contract/tích hợp CAD và bằng chứng mock/native được ghi riêng | Nạp DLL đồng nghĩa host đã đăng ký lệnh hoặc listener |

Giữ nguyên mốc lịch sử, kết quả chưa đạt và đề xuất chưa triển khai. Cập nhật trạng thái hiện hành vào KB bằng nguồn mới; không xóa báo cáo lỗi để làm danh mục có vẻ hoàn chỉnh.

## 5. Contract, thuật toán và quyết định

| Tài liệu | Vai trò |
| --- | --- |
| [THUAT_TOAN_SAP_XEP_DAM](THUAT_TOAN_SAP_XEP_DAM.md) | Chia/xếp, pipeline render chung, DIM, scale khung, giới hạn kiểm tra |
| [QUY_TAC_TOI_UU_TOC_DO_XU_LY](QUY_TAC_TOI_UU_TOC_DO_XU_LY.md) | Các tối ưu phải giữ, cache/worker/Progress, số đo lịch sử và việc còn chậm |
| [THUAT_TOAN_TIM_DAM_CAP_NHAT](THUAT_TOAN_TIM_DAM_CAP_NHAT.md) | Liên kết, so sánh/xác nhận cập nhật CAD và bảo toàn dữ liệu |
| [THUAT_TOAN_BO_TRI_GHI_CHU_RCB](THUAT_TOAN_BO_TRI_GHI_CHU_RCB.md) | Bố trí ghi chú dọc, mảnh vật lý và va chạm |
| [THUAT_TOAN_BO_TRI_GHI_CHU_RBS](THUAT_TOAN_BO_TRI_GHI_CHU_RBS.md) | Bố trí ghi chú mặt cắt; không tự chứng nhận mọi tiết diện |
| [THUAT_TOAN_NEO_THEP_TAI_GOI](THUAT_TOAN_NEO_THEP_TAI_GOI.md) | Quy tắc neo được phần mềm triển khai; không thay nguồn tiêu chuẩn độc lập |
| [THUAT_TOAN_THONG_KE_RBS](THUAT_TOAN_THONG_KE_RBS.md) | Contract thống kê RBS; cần phân biệt nhánh bị tạm ngừng ở adapter/UI |
| [QUY_TAC_DANH_SO_THEP_RBS](QUY_TAC_DANH_SO_THEP_RBS.md) | Định danh/cấp số RBS theo phạm vi tài liệu |
| [THONG_NHAT_DIM_CAO_DO_DAM](THONG_NHAT_DIM_CAO_DO_DAM.md) | Quyết định/đặc tả, đọc trạng thái triển khai từng mục |
| [THONG_NHAT_SUA_HANG_LOAT_DAM](THONG_NHAT_SUA_HANG_LOAT_DAM.md) | Phạm vi sửa hàng loạt đã trao đổi |
| [THAM_KHAO_BANG_THONG_KE_CTK](THAM_KHAO_BANG_THONG_KE_CTK.md) | Nguồn tham khảo, không tự suy thành chức năng UI/CTK đang bật |
| [Nhận diện AI app](../kcs_rcb_app/THONG_NHAT_NHAN_DIEN_DAM_AI.md) | Đặc tả/trao đổi nhận diện; phải đối chiếu handler hiện tại |

Contract và mô tả code không phải căn cứ chuyên môn được chuyên gia phê duyệt. Giữ nguyên nguyên tắc một pipeline, kiểm tra footprint, native DIM/thép và rollback; cập nhật MD không cho phép đổi code để khớp tài liệu.

## 6. Bằng chứng và báo cáo kỹ thuật

| Nguồn | Phạm vi / cách đọc |
| --- | --- |
| [SPLIT_WORKERS_BENCHMARK](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/SPLIT_WORKERS_BENCHMARK.md>) | Worker, fixture, kiến trúc, DLL, giai đoạn đo; không cam kết tốc độ mọi dự án |
| [BOTTOM_REBAR_ROW_ALIGNMENT](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/BOTTOM_REBAR_ROW_ALIGNMENT.md>) | Hàng DIM thép dưới theo ảnh duyệt, ngoại lệ tiếp xúc giới hạn, so native trước/sau và ảnh gốc/đoạn chia |
| [PROJECT_OPEN_WORKERS](<D:/ChatGPT_Temp_Test/RCB/RCB_2026/Tests/PROJECT_OPEN_WORKERS.md>) | Mở file/khôi phục Main, snapshot, worker, so native x64/x86 và số đo 100 dầm tổng hợp |
| [LAG_AUDIT_2026_11_03](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/LAG_AUDIT_2026_11_03.md>) | Rà tốc độ theo lượt đo/ngày được ghi |
| [DESIGNER_SCAN_PERFORMANCE](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DESIGNER_SCAN_PERFORMANCE.md>) | Quét/hover Designer theo mẫu đo |
| [DIM_GEOMETRY_CACHE_PERFORMANCE](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/DIM_GEOMETRY_CACHE_PERFORMANCE.md>) | Cache hình học DIM; vẫn giữ kiểm tra va chạm |
| [HIDDEN_NOTES_PERFORMANCE](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/HIDDEN_NOTES_PERFORMANCE.md>) | Chi phí nhánh ghi chú ẩn, không phải chứng cứ bố trí khi bật |
| [NOTE_COLLISION_PERFORMANCE](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/NOTE_COLLISION_PERFORMANCE.md>) | Ghi chú/va chạm theo các tình huống báo cáo |
| [SECTION_LABEL_DIM_REPAIR](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/SECTION_LABEL_DIM_REPAIR.md>) | Ca sửa nhãn mặt cắt/DIM và giới hạn còn lại |
| [SPACE_INCREMENTAL_PERFORMANCE](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/SPACE_INCREMENTAL_PERFORMANCE.md>) | Thao tác Space, cache và số đo tương ứng |
| [SPACE_LAG_REVIEW](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Tests/SPACE_LAG_REVIEW.md>) | Bản rà tình trạng Space tại thời điểm báo cáo |
| [Assets/Error_RBS](<D:/ChatGPT_Temp_Test/RCB/kcs_rcb_core/Assets/Error_RBS/README.md>) | Bằng chứng lỗi/bộ chạy; giữ nội dung và mốc gốc, không sửa dữ liệu lịch sử |
| [CTK/README](CTK/README.md) | Tài liệu phục vụ module CTK, không phải KB thao tác Main |

Lượt khởi tạo bản đồ không chạy lại các bộ test. Với báo cáo bổ sung, kết quả phải lấy từ artefact đúng mốc và đúng DLL; tệp script tồn tại chưa phải bằng chứng đã chạy. Không gom số assertion thành số ca hình học độc lập hoặc chứng nhận DWG native.

## 7. Quy trình cập nhật tiếp

1. Xác định sản phẩm/module, phiên bản/source và câu hỏi cần trả lời.
2. Đối chiếu nguồn liên quan; giữ Chưa xác minh nếu thiếu hoặc mâu thuẫn. Không tự đổi thành Chưa hỗ trợ.
3. Cập nhật mục KB/ID và nhật ký kỹ thuật tương ứng; cập nhật contract trong đúng phạm vi đã duyệt.
4. Nếu chỉ sửa MD: rà liên kết, metadata, trạng thái và phân loại; không sửa code, mẫu CodeX hoặc bằng chứng lịch sử.
5. Trước phát hành chatbot: xác minh UI/backend/bộ cài đúng phạm vi, thử định tuyến tên đồng nghĩa/chuyên môn/sai sản phẩm/ngoài KB, rồi mới đánh dấu phát hành.
