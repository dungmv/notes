# WinUI · Chọn toàn bộ ghi chú có bảng

## Phạm vi

Sửa phím `Ctrl+A` trong trình soạn thảo WinUI khi ghi chú được hiển thị bằng nhiều vùng nhập do có bảng hoặc khối nhúng.

## Phụ thuộc

[Canvas và bảng WinUI](task-038-canvas-tables.md), vùng chọn RichEditBox và giao dịch biên tập của Rust.

## Tiêu chí nghiệm thu

- Từ đoạn trước bảng, ô bảng hoặc đoạn sau bảng, chọn toàn bộ văn bản và chỉ báo vùng bảng kể cả khi ô trống.
- Sao chép nội dung theo thứ tự ghi chú, với cột và hàng của bảng được phân cách.
- Thay vùng chọn trong một lần lưu và hoàn tác để khôi phục bảng cùng văn bản hai bên.
- Bỏ chọn đồng bộ khi tiếp tục đặt con trỏ hoặc chuyển ghi chú. Ghi chú chỉ có văn bản tiếp tục dùng vùng chọn RichEditBox.

## Kiểm chứng

Build WinUI Debug x64 thành công. Bộ kiểm thử native `--verify-m1` đạt 7 ca, gồm ca chọn từ ba vị trí, kiểm tra vùng tô sáng, nội dung sao chép, thay thế và hoàn tác.

Đã thử phím `Ctrl+A` bằng WinApp CLI trên đoạn trước bảng, ô trống trong bảng và đoạn sau bảng. Cả ba ảnh chụp thể hiện hai đoạn được tô sáng và bảng có viền chọn. `Delete` xóa vùng chọn và `Ctrl+Z` khôi phục bảng.

[Đặc tả · AC-35](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
