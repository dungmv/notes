# MAC.TK2.2 — Kiểm chứng bảng chỉnh sửa được trong một vùng nhập

[Kế hoạch triển khai](../plans/20261203083729-macos-textkit2-migration.md)

## Phạm vi

Thử trên `NSTextView` TextKit 2 với văn bản trước/sau bảng. Bắt đầu bằng cách thử hành vi của `NSTextTable` trên macOS 14 và bản macOS dùng để nghiệm thu. Kiểm chứng cách trình bày dựa trên `NSTextLayoutFragment` với ký tự của từng ô nằm trong cùng tài liệu văn bản. Ghi lại cách bố trí, hit testing, ánh xạ vị trí và kết quả trợ năng. Chốt phương án theo bằng chứng trên cả hai bản macOS.

## Phụ thuộc

[MAC.TK2.1](./macos-textkit2-baseline.md), [yêu cầu single canvas](../specs/03-features-and-editor.md#23-canvas-soạn-thảo-liền-mạch-single-canvas-editing) và [tài liệu AppKit](https://developer.apple.com/documentation/appkit/nstextview).

## Tiêu chí nghiệm thu

- [ ] Bảng nhiều hàng/cột có ô trống, ô xuống dòng và emoji. Click đặt caret đúng ô, điều hướng bằng phím, cuộn và đổi chiều rộng vẫn khớp hình học của vùng chọn.
- [ ] Gõ Telex trong ô bằng bàn phím, chọn xuyên bảng bằng chuột và Shift + phím mũi tên, xóa một giao dịch rồi undo khôi phục nội dung, cấu trúc và vùng chọn. Mở lại thấy dữ liệu đúng ô.
- [ ] Ghi kết quả `textLayoutManager` và thông báo chuyển chế độ trên từng OS. Nếu phương án bảng chưa đạt, ghi vướng mắc và giữ TextKit 1 làm mặc định trong lúc tiếp tục thử.

## Tiến độ

03/12/2026 · **Chưa bắt đầu**.
