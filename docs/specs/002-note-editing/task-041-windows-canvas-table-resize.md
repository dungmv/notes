# Kéo đổi chiều rộng bảng trên canvas Windows

## Phạm vi

Kéo đường phân cách dọc để đổi chiều rộng cột bên trái. Kéo mép phải để đổi chiều rộng toàn bảng qua cột cuối. Đường dẫn màu nhấn cho biết vị trí mới trong lúc kéo. Chiều cao hàng tự điều chỉnh theo nội dung xuống dòng.

## Phụ thuộc

[UX.2 và kế hoạch UI/UX desktop](../001-note-library-and-search/plan.md#cải-thiện-thanh-công-cụ-và-canvas-trên-desktop), [menu bảng Windows](task-040-windows-canvas-table-hover-menu.md), canvas Rich Edit và giao dịch editor Rust.

## Tiêu chí nghiệm thu

- Con trỏ đổi dạng khi nằm trên đường phân cách. Kéo cập nhật vị trí đường dẫn. Thả áp dụng đúng chiều rộng, còn `Esc` hủy kéo.
- Kéo không thay đổi nội dung, định dạng hoặc vùng chọn. Có thể hoàn tác, làm lại và mở lại ghi chú với chiều rộng đã lưu.
- Thêm, xóa hoặc di chuyển cột giữ chiều rộng gắn với các cột còn lại. Bảng cũ dùng chiều rộng mặc định cho tới khi được đổi kích thước.

## Kết quả 13/12/2026

Build Debug x64 thành công, 0 lỗi và 0 cảnh báo. Bộ Rust editor đạt 9/9, M4 đạt 13/13. Bộ canvas native xác nhận xem trước, hủy bằng `Esc`, lưu một lần, giữ vùng chọn, hoàn tác/làm lại và mở lại ghi chú đúng chiều rộng. Thao tác chuột thật ở 144 DPI xác nhận kéo đường phân cách và mép phải thay đổi đúng cột. [Ảnh bảng sau khi kéo](../../../target/windows-table-resize-app/table-resized.png)

[Đặc tả · AC-41](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
