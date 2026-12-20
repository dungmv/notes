# MAC.TK2.3 — Tích hợp canvas TextKit 2 vào editor thư viện

[Kế hoạch triển khai](plan.md#chuyển-editor-macos-sang-textkit-2)

## Phạm vi

Đưa bố cục bảng đã chạy trên macOS 27.2.1 vào canvas mặc định theo yêu cầu chuyển hẳn sang TextKit 2 ngày 03/12/2026. Chuyển lấy hình học của ô và kiểm tra khoảng dòng sang text ranges, text segments hoặc layout fragments. Kiểm chứng cách dựng ảnh với API attachment của TextKit 2, dùng lại projection và hợp đồng `EditorOp`/patch qua Rust.

## Phụ thuộc

[MAC.TK2.1](task-016-macos-textkit2-baseline.md) và [MAC.TK2.2](task-036-macos-textkit2-editable-tables.md).

## Tiêu chí nghiệm thu

- [x] Luồng mặc định của editor và bộ kiểm chứng dùng `NSTextLayoutManager`. Rà cả truy cập từ view, `textContainer`, phần vẽ, phần trợ năng và các lệnh đầu vào để loại đường kích hoạt compatibility mode.
- [x] Ánh xạ `NSRange` UTF-16 ở biên AppKit sang vị trí TextKit 2 và đích Rust giữ đúng block, ô, emoji và dấu kết hợp. Thao tác gõ trong đoạn văn cập nhật gia tăng, kể cả khi ghi chú có bảng. Patch, ACK và chuyển ghi chú giữ caret, vùng chọn, focus và trạng thái lưu đúng phiên.
- [x] Title, kiểu đoạn, danh sách, sắp checklist, thao tác hàng/cột, ảnh nội tuyến co theo chiều rộng và liên kết ghi chú hoạt động trong cùng canvas. Chạy ca tương thích trên kho thử tạo bởi bản TextKit 1.

## Tiến độ

03/12/2026 · **Hoàn thành**. Đã tích hợp luồng mặc định. Trên macOS 27.2.1 arm64, Release qua `--verify-desktop fixtures/m1/pixel.png`, `--verify-textkit2-table` và `--verify-long-note`. Bộ kiểm chứng theo dõi thông báo chuyển chế độ khi nạp nội dung, sửa ô, cuộn, đổi kích thước, commit marked text và undo/redo. Ca desktop cũng kiểm tra định dạng, ảnh, liên kết và mở lại dữ liệu. Kiểm chứng vòng dữ liệu dùng canvas TextKit 1 tại `306e65d` tạo ghi chú có bảng trong kho SQLCipher tạm, canvas TextKit 2 sửa ô, sau đó canvas cũ mở lại đúng ID bảng, Title, nội dung tiếng Việt và emoji. Ma trận native macOS 14 tiếp tục theo dõi ở [MAC.TK2.4](task-018-macos-textkit2-acceptance.md).

Projection bảng ánh xạ giữa offset UTF-16 trong tài liệu và ID block, hàng, cột và offset ô. Bookmark vùng chọn dùng ID và offset khi chiều rộng đổi. Sao chép văn bản bảng dùng nội dung logic. Hiệu năng bố trí và phạm vi nghiệm thu trợ năng đang theo dõi ở [TD-034](../../technical-debt.md#active-technical-debt).

[Đặc tả · AC-17](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
