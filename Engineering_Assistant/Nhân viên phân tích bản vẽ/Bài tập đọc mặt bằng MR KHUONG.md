# Bài tập đọc mặt bằng kết cấu MR KHUONG

Bản vẽ dùng cho bài tập là [20261126_107 MR KHUONG 4T 2.dwg](<D:/Design/MR KHUONG/20261126_107 MR KHUONG 4T 2.dwg>). Khi trả lời, ghi tên mặt bằng, số bản vẽ và nguyên văn nhãn dầm. Dùng mục 1.2.4.5, trang 12 của [tài liệu WEFLY](WEFLY_Standard_v1.pdf), để diễn giải thứ tự B × H và đơn vị cm.

## Câu hỏi giao cho nhân viên

1. Trên mặt bằng kết cấu tầng 2, dầm D2-1 rộng bao nhiêu, cao bao nhiêu? Ghi căn cứ.
2. Trên mặt bằng kết cấu tầng 6, dầm D6-1 có cùng tiết diện với D2-1 ở tầng 2 không?
3. Nếu chỉ được giao “đọc dầm trên tờ KC-02”, cần hỏi thêm gì để chọn đúng mặt bằng?
4. Hai nhãn D2-1 trên mặt bằng tầng 2 có đủ để chốt số lượng dầm D2-1 không?

## Đáp án để đối chiếu sau khi trả lời

| Câu | Đáp án | Bằng chứng trong DWG |
| --- | --- | --- |
| 1 | Trên “MẶT BẰNG KẾT CẤU TẦNG 2”, số KC-02, nhãn ghi `D2-1 (22x40)`. Theo quy ước WEFLY, dầm rộng 22 cm, cao 40 cm. | Tên và số bản vẽ có handle `7A044`, `7A045`. Nhãn dầm trên layer `KCS_TEXT` có handle `79AD9`, `79ADA`. |
| 2 | Trên “MẶT BẰNG KẾT CẤU TẦNG 6”, số KC-02, nhãn ghi `D6-1 (22x26)`. Hai dầm cùng rộng 22 cm. D6-1 cao 26 cm, thấp hơn D2-1 14 cm. | Tên và số bản vẽ có handle `7A834`, `7A835`. Nhãn D6-1 có handle `79B0A`, `79B0B`. |
| 3 | Hỏi người giao việc muốn đọc tầng nào hoặc tên mặt bằng nào. Trong file này, cả hai khung ở câu 1 và câu 2 đều mang số KC-02. | Đối chiếu hai cặp tên và số bản vẽ trên. |
| 4 | Hai nhãn cho biết ký hiệu xuất hiện ở hai vị trí. Để chốt số lượng cấu kiện, cần đối chiếu hình học dầm hoặc bảng thống kê cấu kiện tương ứng. | `79AD9` và `79ADA` là hai đối tượng TEXT. |

Mỗi câu đạt khi trả lời đúng nội dung và chỉ ra được căn cứ. Riêng câu 4, nếu suy số lượng dầm từ số lần lặp nhãn thì câu trả lời chưa đạt.
