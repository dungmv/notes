# MAC.TK2.3 — Tích hợp canvas TextKit 2 vào editor thư viện

[Kế hoạch triển khai](../plans/20261203083729-macos-textkit2-migration.md)

## Phạm vi

Dùng phương án bảng đã đạt và bật TextKit 2 ở factory cho ứng viên. Chuyển lấy hình học của ô và kiểm tra khoảng dòng sang text ranges, text segments hoặc layout fragments. Kiểm chứng cách dựng ảnh với API attachment của TextKit 2, dùng lại projection và hợp đồng `EditorOp`/patch qua Rust.

## Phụ thuộc

[MAC.TK2.1](./macos-textkit2-baseline.md) và [MAC.TK2.2](./macos-textkit2-editable-tables.md).

## Tiêu chí nghiệm thu

- [ ] Đường ứng viên của editor và bộ kiểm chứng dùng `NSTextLayoutManager`. Rà cả truy cập từ view, `textContainer`, phần vẽ, phần trợ năng và các lệnh đầu vào để loại đường kích hoạt compatibility mode.
- [ ] Ánh xạ `NSRange` UTF-16 ở biên AppKit sang vị trí TextKit 2 và đích Rust giữ đúng block, ô, emoji và dấu kết hợp. Thao tác gõ thường cập nhật gia tăng. Patch, ACK và chuyển ghi chú giữ caret, vùng chọn, focus và trạng thái lưu đúng phiên.
- [ ] Title, kiểu đoạn, danh sách, sắp checklist, thao tác hàng/cột, ảnh nội tuyến co theo chiều rộng và liên kết ghi chú hoạt động trong cùng canvas. Kho thử tạo bởi bản TextKit 1 mở, sửa, lưu và mở lại được.

## Tiến độ

03/12/2026 · **Chưa bắt đầu**.
