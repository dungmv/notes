# Tích hợp canvas TextKit 1 vào editor macOS

## Mục tiêu và phạm vi

Mở mỗi ghi chú macOS trong một `NSTextView` TextKit 1 qua luồng thư viện chính. Dùng Rust để lưu block và lịch sử chỉnh sửa.

## Đầu vào

- [Đặc tả 03](../specs/03-features-and-editor.md#23-canvas-soạn-thảo-liền-mạch-single-canvas-editing) và [prototype đã nghiệm thu](./20261130102320-macos-textkit1-single-canvas-prototype.md).
- Các ca offline hiện có gồm checklist, ảnh, liên kết, bảng, ghi chú khóa và mở lại dữ liệu đã lưu.

## Đầu ra và tiêu chí nghiệm thu

- [x] Editor chính có một vùng nhập chứa văn bản, checklist, bảng, ảnh và liên kết.
- [x] Sửa ô và thao tác qua bảng, ảnh hoặc liên kết được lưu một lần theo giao dịch. Undo khôi phục dữ liệu, định dạng và vùng chọn.
- [x] Kiểm chứng các luồng định dạng, bảng, checklist, tìm kiếm, clipboard, khóa và lưu kho qua build, bộ desktop, prototype và giao diện thật trong phạm vi ghi ở task.

## Task triển khai

1. [MAC.TK1.2 — Tích hợp canvas chính](../tasks/macos-single-canvas-editor.md). Phụ thuộc MAC.TK1.1.
2. [MAC.TK1.3 — Telex, VoiceOver và ghi chú dài](../tasks/macos-single-canvas-acceptance.md). Phụ thuộc MAC.TK1.2 và phiên macOS tương tác.

## Trạng thái và tiến độ

Ngày 30/11/2026 · Bị chặn ở phần kiểm chứng bàn phím thật trong ô và lời đọc VoiceOver · 1/2 task hoàn thành.

| Task | Trạng thái | Bằng chứng | Bước tiếp theo |
| --- | --- | --- | --- |
| MAC.TK1.2 | Hoàn thành | Build arm64, hai bộ AppKit và ca thư viện trên macOS 27.2.1 đạt | Theo dõi kiểm chứng mở rộng và hiệu năng tại TD-025 |
| MAC.TK1.3 | Bị chặn | Sửa và đo lại hiệu năng, xác nhận Telex trong đoạn văn và sửa nhãn liên kết trợ năng. Bộ kiểm chứng Release đạt. | Cần quan sát Telex vật lý ghi vào đúng ô và lời đọc khi VoiceOver điều hướng qua bảng, checklist |
