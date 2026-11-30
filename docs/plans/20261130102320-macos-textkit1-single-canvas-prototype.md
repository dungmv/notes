# Prototype macOS với một vùng nhập TextKit 1

## Mục tiêu và phạm vi

Kiểm chứng một `NSTextView` quản lý văn bản và ô bảng trong cùng ghi chú. Mở prototype qua cờ riêng với kho thử để đánh giá trước khi thay editor hiện tại.

## Đầu vào

- [Đặc tả 03](../specs/03-features-and-editor.md#kiểm-chứng-textkit-1-trên-macos) yêu cầu sửa ô bảng, chọn xuyên bảng và undo trong cùng vùng nhập.
- AppKit `NSTextTable` và `NSTextTableBlock` để bố trí bảng trong `NSTextView`. API desktop Swift/UniFFI tiếp tục dùng ID block, tọa độ ô và lịch sử của Rust.
- Ghi chú thử có hai đoạn định dạng bao quanh bảng hai cột, văn bản tiếng Việt và emoji.

## Đầu ra và tiêu chí nghiệm thu

- [x] Có thể mở prototype macOS và thấy văn bản cùng bảng trong một `NSTextView` TextKit 1.
- [x] Sửa ô qua editor, nhận xác nhận lưu của Rust và đọc lại đúng dữ liệu từ kho.
- [x] Chọn xuyên văn bản và ô bảng bằng input native. Xóa một lần và undo khôi phục nội dung, cấu trúc, định dạng và vùng chọn.
- [x] Build macOS, chạy kiểm chứng prototype và desktop hiện có. Phạm vi đã kiểm chứng và phần cần xác minh được ghi trong task và sổ nợ kỹ thuật.

## Task triển khai

1. [MAC.TK1.1 — Prototype và nghiệm thu](../tasks/macos-textkit1-single-canvas-prototype.md). Phụ thuộc client macOS và Rust desktop API.

## Trạng thái và tiến độ

Ngày 30/11/2026 · Hoàn thành · 1/1 task hoàn thành.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| MAC.TK1.1 | Hoàn thành | AppKit qua Swift/UniFFI và thao tác chuột, phím trên macOS 27.2.1 đạt | Tích hợp vào editor chính được theo dõi ở TD-021 và TD-025 |
