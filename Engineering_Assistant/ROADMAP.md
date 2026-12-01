# Lộ trình Civil Engineering Assistant

Mục tiêu: một trợ lý mà **kỹ sư kết cấu dám dùng kết quả để ký**. Trợ lý giúp tìm, đối chiếu, kiểm tra, tính toán và lập hồ sơ nhanh hơn; mọi kết quả đều có nguồn để kiểm lại.

## Nguyên tắc

1. **Không có nguồn thì không khẳng định.** Mỗi dữ kiện kèm tài liệu, trang, điều khoản và bản sửa đổi (R01, R02…). Thiếu thông tin thì nói rõ là thiếu.
2. **Kỹ sư quyết định, agent đề xuất.** Agent không tự sửa tệp hay chạy lệnh phần mềm khi chưa được duyệt.
3. **Mô hình không tự làm phép tính.** Số liệu tính toán do công cụ đã kiểm chứng (code hoặc bảng tính chuẩn của công ty) thực hiện; agent lấy đầu vào, gọi công cụ và trình bày.
4. **Không train mô hình.** Dùng ChatGPT hoặc Claude. Kiến thức của công ty nằm ở **kho tài liệu local**; mỗi lần hỏi chỉ gửi các đoạn liên quan. Agent được "dạy" bằng tệp chỉ dẫn, ví dụ mẫu và checklist.
5. **Kiến thức thuộc về dự án và công ty**, không thuộc về từng máy hay từng người.

## Giai đoạn 0 — Nền đo lường

- [ ] Bộ câu hỏi chấm điểm: 50–100 câu hỏi thật của kỹ sư kết cấu, kèm đáp án đúng và nguồn.
- [ ] Nút 👍/👎 và "sửa lại đáp án" trên mỗi câu trả lời, lưu local.
- [ ] Chạy lại bộ chấm điểm sau mỗi thay đổi lớn.

## Giai đoạn 1 — Kho kiến thức local (đang làm)

- [x] **Thư viện công ty**: một thư mục chọn được trong app, chứa tiêu chuẩn (TCVN 5574, 2737, 9386, 10304…), mẫu thuyết minh, checklist kiểm tra.
- [x] **Lập chỉ mục local**: đọc PDF có lớp văn bản, tách theo trang và điều khoản, lưu chỉ mục cạnh thư viện; chỉ đọc lại tệp đã đổi.
- [x] **Tìm kiếm**: trả về các đoạn liên quan nhất kèm tài liệu, trang, điều khoản.
- [x] **Phiên bản**: nhận biết bản sửa đổi mới thay thế bản cũ (theo số hiệu và năm trong tên tệp).
- [x] **OCR** cho PDF scan bằng Windows OCR (TCVN 5574:2018, TCVN 10304:2025).
- [ ] Cài gói OCR tiếng Việt trên các máy dùng thư viện để bản OCR có dấu.
- [ ] Kiểm tra đầu-cuối qua chat với ChatGPT / Claude bằng bộ câu hỏi chấm điểm.
- Xong khi: hỏi "hệ số độ tin cậy tải trọng gió theo TCVN 2737" nhận được câu trả lời đúng, kèm điều khoản và trang.

## Giai đoạn 2 — Nhân viên Tra cứu tiêu chuẩn

- [ ] Trả lời kèm điều khoản, điều kiện áp dụng, ngoại lệ.
- [ ] Từ chối đoán khi tiêu chuẩn không đề cập.

## Giai đoạn 3 — Nhân viên Kiểm tra kỹ thuật

- [ ] Đối chiếu bản vẽ ↔ thuyết minh: mác bê tông, thép, tiết diện, cao độ.
- [ ] Đối chiếu với tiêu chuẩn: lớp bảo vệ, hàm lượng thép, cấu tạo.
- [ ] Kết quả là bảng điểm lệch (mức độ, nguồn hai bên, đề xuất sửa); kỹ sư xác nhận hoặc bỏ qua từng dòng.

## Giai đoạn 4 — Tính toán

- [ ] Đóng gói bảng tính chuẩn của công ty thành công cụ: dầm, cột, sàn, móng, võng, nứt.
- [ ] Agent lấy đầu vào từ hồ sơ, gọi công cụ, trình bày và xuất bảng tính.

## Giai đoạn 5 — Lập thuyết minh

- [ ] Điền mẫu Word của công ty từ kết quả tính và tra cứu, có mục lục và trích dẫn tiêu chuẩn.

## Giai đoạn 6 — Bản vẽ và phần mềm

- [ ] Đọc kết quả ETABS / SAP2000 qua API (nội lực, chuyển vị).
- [ ] Hỗ trợ AutoCAD / Revit: đọc ghi chú, thống kê thép; sau đó vẽ chi tiết theo mẫu.
- [ ] Luôn hỏi kỹ sư duyệt trước khi thao tác.

## Xuyên suốt

- Mỗi nhân viên có tệp chỉ dẫn riêng, cải thiện từ phản hồi 👍/👎.
- Nhật ký: mỗi câu trả lời lưu lại nguồn đã dùng.
- Hồ sơ có thể gửi lên ChatGPT / Claude theo chính sách công ty; chỉ gửi đoạn cần thiết.
