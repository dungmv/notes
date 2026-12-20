# Làm gọn giao diện Notes trên Windows

[Kế hoạch UI/UX desktop](plan.md#cải-thiện-thanh-công-cụ-và-canvas-trên-desktop)

## Phạm vi

Chuẩn hóa kiểu chữ trong canvas, rút preview còn một dòng nội dung, gom thanh công cụ soạn thảo thành một hàng icon và thêm Cài đặt ở góc phải. Đưa tự sắp checklist, tài khoản và đồng bộ vào Cài đặt. Các lệnh di chuyển, xóa, khóa, nhập và xuất nằm trong menu `…`.

## Phụ thuộc

Thanh công cụ [UX.3](../002-note-editing/task-024-editor-and-toolbar.md), kiểu đoạn [UX.4](../002-note-editing/task-029-title-checklist-and-lists.md), WinUI và dữ liệu preview từ core Rust. Bản cập nhật kho từ schema 6 lên 7 dùng bộ nhớ đệm văn bản để khôi phục ranh giới dòng cho ghi chú cũ. Dòng đầu của ghi chú cũ bắt đầu bằng đoạn thường được trình bày như tiêu đề trên Windows.

## Tiêu chí nghiệm thu

- [x] Title lớn và đậm. Đoạn thường, danh sách và checklist dùng cùng cỡ chữ. Ghi chú cũ có đoạn đầu nhiều dòng chỉ dùng kiểu tiêu đề cho dòng đầu.
- [x] Danh sách hiển thị dòng nội dung đầu tiên có chữ, rút gọn bằng dấu ba chấm theo chiều rộng. Kho cũ, ghi chú đã xóa và ghi chú khóa được kiểm tra.
- [x] Thanh công cụ có một hàng icon, chú giải và nhãn trợ năng. Cài đặt và menu thao tác vẫn truy cập được ở cửa sổ hẹp.
- [ ] Trạng thái tắt đồng bộ nằm trong Cài đặt. Góc trên phải chỉ hiện chỉ báo khi đang đồng bộ, có mục chờ hoặc có lỗi. Có thể mở tùy chọn checklist và tài khoản từ Cài đặt.

## Kết quả 01/12/2026

- Rust đạt 44 ca, 3 ca bỏ qua theo cấu hình. Kiểm tra migration cho ghi chú đã xóa dùng dòng đầu có chữ và giữ tiêu đề cũ. WinUI M1 đạt 6/6, M4 đạt 9/9, có kiểm tra cỡ và độ đậm của Title sau khi mở lại trên điều khiển native. [M1](../../../target/windows-notes-ui-m1/winui-acceptance.json) · [M4](../../../target/windows-notes-ui-m4/m4-dev-acceptance.json)
- WinUI M2 đạt 12/12, gồm 40 lần sửa ghi chú 130 KB, định dạng ô bảng và mở lại sau dừng tiến trình. [Báo cáo M2](../../../target/windows-notes-ui-m2-final/verify/m2-result.json)
- Kiểm tra WinUI trực tiếp ở chiều rộng khoảng 1908 và 814 px. Tiêu đề và preview hiển thị đúng ở cả hai kích thước. Cửa sổ hẹp giữ hai menu ở góc phải và vùng icon định dạng cuộn ngang.
- Menu Cài đặt mở được trên WinUI và hiển thị tùy chọn checklist, đồng bộ, tài khoản. Ca M3 xác nhận trạng thái ban đầu và nút đồng bộ khi chưa bật. Mock server của M3 trả về `HttpListenerException (6)` trong phiên này khi mở listener. [M3](../../../target/windows-ui-polish-sync/m3-winui-acceptance.json)

## Điều chỉnh vị trí Tags

Tags nằm ngay sau danh sách thư mục trong cùng vùng cuộn sidebar. Mục này ẩn khi thư viện chưa có thẻ và tự cập nhật theo dữ liệu ghi chú. Kiểm tra trực tiếp cho thấy bấm thẻ vẫn lọc đúng danh sách. M4 xác nhận mục ẩn với kho trống và tự hiện sau khi thêm thẻ đầu tiên. WinUI M1 đạt 6/6 và M4 đạt 9/9. [M1](../../../target/windows-notes-sidebar-m1/winui-acceptance.json) · [M4](../../../target/windows-notes-sidebar-m4/m4-dev-acceptance.json)

Ngày 13/12/2026, các lệnh cấp ghi chú chuyển sang [menu ngữ cảnh từng hàng](task-009-windows-note-context-menu.md). Lệnh Nhập chuyển vào Cài đặt.

[Đặc tả · AC-23](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
