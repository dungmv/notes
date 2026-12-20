# 005 · Kế hoạch khóa và mở khóa ghi chú

[Đặc tả](spec.md) · [Danh mục](../README.md)

Bảo vệ từng ghi chú bằng mật khẩu hoặc xác thực hệ thống và kiểm soát nội dung hiển thị khi khóa. Khi khóa lại, danh sách vẫn hiện tiêu đề và trạng thái khóa. Tìm theo nội dung, thẻ hoặc tệp đính kèm không được tiết lộ dữ liệu đã khóa. Xem [chính sách lưu trữ](../../architecture/storage.md#34-chính-sách-lưu-trữ-locked-notes).

## Task theo tính năng

Đối chiếu từng mã với [tiêu chí nghiệm thu](spec.md#tiêu-chí-nghiệm-thu). Phạm vi, phụ thuộc, cách kiểm tra và kết quả nằm trong từng task.
- AC-01 · [UI.3 · Ghi chú khóa và Quick Note](task-001-desktop-mockup-locked-note-and-quick-note.md)
- AC-02 · [UI.W.2 · Màn hình khóa theo mockup Windows](task-002-windows-mockup-lock-screen.md)
- AC-03 · [M4-W.1 · Locked Notes trong Rust core và SQLCipher](task-003-locked-notes-core-and-sqlcipher.md)
- AC-04 · [M4-W.2 · Locked Notes UI trên WinUI và Windows Hello](task-004-locked-notes-ui-windows-hello.md)
