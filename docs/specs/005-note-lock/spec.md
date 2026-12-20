# 005 · Khóa và mở khóa ghi chú

Bảo vệ từng ghi chú bằng mật khẩu hoặc xác thực hệ thống và kiểm soát nội dung hiển thị khi khóa.

[Danh mục](../README.md) · [Kế hoạch](plan.md) · [Tiêu chí nghiệm thu](#tiêu-chí-nghiệm-thu)

Khi khóa lại, danh sách vẫn hiện tiêu đề và trạng thái khóa. Tìm theo nội dung, thẻ hoặc tệp đính kèm không được tiết lộ dữ liệu đã khóa. Xem [chính sách lưu trữ](../../architecture/storage.md#34-chính-sách-lưu-trữ-locked-notes).

## Bảo vệ ghi chú

- **Locked Notes**:
  - Khóa từng ghi chú bằng mật khẩu khóa, có tùy chọn mở nhanh qua **Touch ID** (macOS) hoặc **Windows Hello** (Windows). Chính sách tiêu đề, tìm kiếm và đính kèm theo [spec lưu trữ](../../architecture/storage.md#34-chính-sách-lưu-trữ-locked-notes).
  - Tự động khóa lại (auto-lock) khi: bấm nút Lock Now, khóa màn hình máy tính, hoặc sau N phút không hoạt động.

## Tiêu chí nghiệm thu

Mỗi mã áp dụng cho toàn bộ điều kiện nghiệm thu của task tương ứng.
- **AC-01** — [UI.3 · Ghi chú khóa và Quick Note](task-001-desktop-mockup-locked-note-and-quick-note.md#tiêu-chí-nghiệm-thu)
- **AC-02** — [UI.W.2 · Màn hình khóa theo mockup Windows](task-002-windows-mockup-lock-screen.md#tiêu-chí-nghiệm-thu)
- **AC-03** — [M4-W.1 · Locked Notes trong Rust core và SQLCipher](task-003-locked-notes-core-and-sqlcipher.md#tiêu-chí-nghiệm-thu)
- **AC-04** — [M4-W.2 · Locked Notes UI trên WinUI và Windows Hello](task-004-locked-notes-ui-windows-hello.md#tiêu-chí-nghiệm-thu)
