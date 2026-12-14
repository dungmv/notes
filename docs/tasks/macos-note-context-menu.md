# macOS · Menu chuột phải từng ghi chú

## Phạm vi

Thêm menu theo hàng để ghim, sửa tag, khóa/mở khóa, di chuyển, xuất, xóa hoặc khôi phục theo trạng thái. Dùng kho và phiên editor hiện có.

## Phụ thuộc

[Kế hoạch](../plans/20261214134909-macos-note-and-table-parity.md) · [Menu ghi chú Windows](windows-note-context-menu.md) · API hashtag qua Rust.

## Tiêu chí nghiệm thu

- [x] Mở menu theo hàng và các thao tác chạy trên đúng ID, kể cả khi đang sửa ghi chú khác.
- [x] Menu phản ánh trạng thái đã khóa, đã ghim, trong thùng rác. Nhập ghi chú vẫn truy cập được từ menu ứng dụng.
- [x] Sửa hashtag Unicode, giữ phiên editor và undo được khi sửa tag của ghi chú đang mở.

## Kết quả 14/12/2026

Trên bản Release, chuột phải vào hàng thứ hai khi đang soạn một ghi chú khác, ghim hàng đó rồi lưu hashtag `#bảng-thử`. Hàng chuyển vào nhóm Đã ghim, tag xuất hiện ở sidebar và ghi chú đang soạn vẫn được chọn. Bộ `--verify-desktop` kiểm tra thêm di chuyển, xóa, khôi phục, khóa đúng ID và undo khi sửa tag của ghi chú đang mở. Lệnh nhập Markdown và Apple Notes HTML nằm ở **File → Nhập thư mục**.
