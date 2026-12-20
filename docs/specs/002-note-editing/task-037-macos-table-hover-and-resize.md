# macOS · Menu ô bảng và kéo chỉnh cột

## Phạm vi

Hiện nút … theo ô dưới con trỏ, thao tác thêm/xóa hàng cột và kéo đường dọc hoặc mép phải để chỉnh chiều rộng. Hàng tự giãn theo nội dung.

## Phụ thuộc

[Kế hoạch](plan.md#đưa-thao-tác-bảng-và-danh-sách-ghi-chú-từ-windows-sang-macos) · [Menu ô Windows](task-040-windows-canvas-table-hover-menu.md) · [Resize Windows](task-041-windows-canvas-table-resize.md) · TextKit 2 và giao dịch resize Rust.

## Tiêu chí nghiệm thu

- [x] Nhắm đúng ô, kể cả ô trống. Hủy menu giữ vùng chọn, xóa chiều cuối bị khóa và ghi chú chỉ đọc không có nút.
- [x] Kéo có đường dẫn, Esc hủy, thả lưu một lần và giữ vùng chọn. Undo/redo và mở lại giữ chiều rộng theo dữ liệu Rust.
- [x] Thêm/xóa hàng cột giữ dữ liệu còn lại, đưa con trỏ đến ô phù hợp và hỗ trợ undo/redo.

## Kết quả 14/12/2026

Bản Release trên macOS 27.2.1 đã thử kéo đường phân cách, mở menu chuột phải ở ô trống và thêm rồi xóa cột bằng chuột. Bộ `--verify-desktop` kiểm tra nút khi rê chuột, ghi chú chỉ đọc, hủy kéo, một giao dịch lưu, kích thước hiển thị, vị trí con trỏ sau thêm/xóa, undo/redo và chiều rộng sau khi mở lại.

Chiều rộng dùng dữ liệu twip chung với Windows. Khi cửa sổ hẹp, canvas thu tỷ lệ hiển thị để giữ các cột trong khung. Giới hạn kéo trong khung hẹp được theo dõi ở [TD-044](../../technical-debt.md).

[Đặc tả · AC-37](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
