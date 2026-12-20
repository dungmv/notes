# M4-W.10.4 · Chuẩn hóa nhịp dòng trong canvas

[Kế hoạch M4-W.10](plan.md#windows--danh-sách-ghi-chú-và-canvas-theo-đặc-tả-mới)

**Trạng thái** — Hoàn thành

## Phạm vi

Áp nhịp dòng của [spec editor §2.3](spec.md#canvas-soạn-thảo-liền-mạch-single-canvas-editing) trong lớp định dạng của host Rich Edit đã tích hợp. Quy đổi từ pt sang đơn vị mà API bố cục sử dụng. Đo bằng tài liệu có Body dài tự xuống hàng, Title, Heading, Subheading, mục đánh số/thụt lề, checklist và đoạn trống sau Title hoặc ở cuối ghi chú.

## Phụ thuộc

[M4-W.10.3](task-011-single-canvas-integration.md) và khả năng kiểm chứng line layout trên host đã chọn.

## Tiêu chí nghiệm thu

- [x] Đo 0 pt sau Body, mục danh sách và checklist. Dòng tự xuống hàng thêm tối đa 1 pt so với chiều cao tự nhiên của font. Đo đoạn trống đúng một dòng Body, gồm cả sau Title và cuối ghi chú.
- [x] Title và các cấp Heading phân biệt bằng cỡ chữ và độ đậm, với tối đa 3 pt sau đoạn. Giữ căn lề, đánh số, cấp thụt lề, marks và vị trí caret sau khi dựng lại layout hoặc áp patch. Các đoạn dùng chung bề mặt không có viền input riêng.
- [x] Ghi giá trị API, đơn vị và kết quả quan sát theo chiều rộng cửa sổ và DPI kiểm thử, gồm ít nhất một cấu hình tăng scale. Lưu fixture và bằng chứng đo/ảnh để dùng lại khi nghiệm thu.

## Tiến độ ngày 01/12/2026

Chờ [M4-W.10.3](task-011-single-canvas-integration.md) tích hợp host. Bước đầu sau khi có host là đo dòng Body tự xuống hàng và đoạn trống ngay sau Title ở hai mức scale.

Đường lưu và undo của host thử đã đạt trên fixture. Đo nhịp dòng vẫn chờ host được xác nhận qua kiểm tra phím và IME rồi tích hợp vào luồng ghi chú.

Lượt desktop mới ghi nhận phím thật trong host thử. Nghiệm thu Telex còn bị chặn bởi cấu hình bộ gõ, nên chưa có host tích hợp để đo nhịp dòng.

Đã xác nhận commit `tiếng`, hủy Telex và undo trên prototype standalone. Đo nhịp dòng trên cửa sổ và DPI vẫn phụ thuộc host của editor chính.

Editor thư viện đã có nhánh Debug dựng RTF từ ghi chú thật trong một HWND con. Chưa đo 0 pt sau Body, khoảng cách dòng tự xuống hàng, đoạn trống và DPI trên nhánh này. Phép đo nghiệm thu dùng định dạng đoạn sau khi hoàn tất M4-W.10.3.

Lượt desktop IME xác nhận commit, hủy và undo vùng chọn trong cùng ô. Các phép đo nhịp dòng và DPI vẫn mở.

## Kết quả ngày 06/12/2026

Projection Rich Edit đặt khoảng trước và sau đoạn bằng `\sb0\sa0` trong RTF. Ở 144 DPI, tại chiều rộng editor 645 DIP và 515 DIP, Body tự xuống dòng và đoạn trống sau Title hoặc Body đều chiếm 32 px. Harness TOM xác nhận 0 pt sau Body, mục đánh số và checklist, giãn dòng đơn, tối đa 3 pt sau Title và Heading. Ca checklist kiểm tra độ thụt lề, vị trí con trỏ và thứ tự khi bấm checkbox hoặc hoàn tác. [Fixture](../../../clients/windows/Notes/MainPage.NativeCanvas.cs) · [Đo 645 DIP](../../../target/windows-native-full/verify-c6fb6ab7/native-library-acceptance.txt) · [Đo 515 DIP](../../../target/windows-native-full/verify-7c9bdfab/native-library-acceptance.txt)

[Đặc tả · AC-20](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
