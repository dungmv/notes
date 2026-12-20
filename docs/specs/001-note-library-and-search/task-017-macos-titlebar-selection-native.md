# Triển khai thanh tiêu đề và màu chọn macOS

## Phạm vi

Áp dụng mockup vào cửa sổ thư viện SwiftUI của Notes. Chuyển ô tìm kiếm lên thanh tiêu đề, đặt nút Ghi chú mới phía trên canvas và cập nhật nền vùng chọn trong danh sách ghi chú và sidebar.

## Phụ thuộc

[Kế hoạch hoàn thiện giao diện desktop](plan.md#hoàn-thiện-giao-diện-desktop-theo-mockup) · [UI.1 · Thư viện và cửa sổ hẹp macOS](task-014-desktop-mockup-macos-library-and-compact.md) · [Mockup thanh tiêu đề và màu chọn](task-016-macos-mockup-titlebar-selection.md) · [LibraryView.swift](../../../clients/macos/Notes/LibraryView.swift)

## Tiêu chí nghiệm thu

- [x] Ô tìm kiếm nằm bên phải thanh tiêu đề ở cửa sổ ba cột và hai cột, truy cập được khi kho trống hoặc không có kết quả. Có thể xóa truy vấn trong ô và giữ truy vấn khi đổi kích thước.
- [x] Nút Ghi chú mới nằm ở đầu nhóm lệnh phía trên canvas trong cả hai bố cục. Nút bấm, phím tắt tạo ghi chú và hai phím tắt tìm kiếm hoạt động.
- [x] Ghi chú đang chọn dùng vàng sáng và chữ tối ở cả hai theme. Hàng thư mục đang chọn dùng nền vàng theo theme.
- [x] Bản Release arm64 build thành công và bộ kiểm tra desktop đạt.

## Tiến độ ngày 03/12/2026

**Hoàn thành.** Đã kiểm tra giao diện sáng và tối ở 1.100 pt và 750 pt trên macOS 27.2.1 với kho thử riêng. Đã kiểm tra tìm tiếng Việt, trạng thái không có kết quả, xóa truy vấn, giữ truy vấn khi đổi bố cục, chọn ghi chú bằng bàn phím, nút Ghi chú mới và các phím tắt `⌘N`, `⌘⌥F`, `⌘F`. Bản Release arm64 build thành công và đạt cả 9 nhóm của `--verify-desktop`.

[Đặc tả · AC-17](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
