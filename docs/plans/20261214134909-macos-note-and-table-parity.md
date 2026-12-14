# Đưa thao tác bảng và danh sách ghi chú từ Windows sang macOS

## Mục tiêu và đầu vào

Đối chiếu menu ghi chú, menu ô bảng khi rê chuột và kéo chỉnh cột với các thay đổi Windows ngày 13/12/2026. macOS dùng TextKit 2 và giao dịch Rust chung để lưu chiều rộng cột, lịch sử chỉnh sửa và hashtag.

## Đầu ra và tiêu chí nghiệm thu

- [x] Thanh dẫn khi kéo, menu ô bảng theo vị trí con trỏ và thao tác thêm/xóa giữ được focus, lịch sử và dữ liệu.
- [x] Menu native trên hàng ghi chú gọi đúng ID, kể cả khi một ghi chú khác đang mở.
- [x] Build macOS với Rust core mới và chạy kiểm chứng desktop trên dữ liệu thử.

## Task và tiến độ

Cập nhật ngày 14/12/2026. Hoàn thành 2/2 task.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| [Bảng TextKit 2](../tasks/macos-table-hover-and-resize.md) | Hoàn thành | Kéo cột và thêm/xóa cột trên cửa sổ Notes. Bộ kiểm chứng AppKit xác nhận hover, Esc, lịch sử và mở lại. | |
| [Menu từng ghi chú](../tasks/macos-note-context-menu.md) | Hoàn thành | Chuột phải, ghim và sửa tag ở hàng khác trên cửa sổ Notes. Bộ desktop xác nhận di chuyển, xóa, khôi phục và khóa đúng ID. | |

Bản Release arm64 build bằng Xcode 27.2, kiểm chứng trên macOS 27.2.1 và kho SQLCipher thử. `--verify-desktop` đạt 11 nhóm và `--verify-long-note` đạt với 2.000 block. Bộ Rust editor đạt 9 ca, bộ C ABI offline đạt 6 ca và có một tiến trình kiểm thử con được bỏ qua khi chạy trực tiếp.
