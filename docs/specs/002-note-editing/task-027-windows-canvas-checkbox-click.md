# Sửa thao tác bấm checkbox trong Canvas Windows

[Kế hoạch Canvas Windows](plan.md#editor-canvas-liền-mạch--windows-m4-w9) · [Checklist trong Canvas](task-026-canvas-checklists.md)

## Phạm vi và phụ thuộc

Xử lý sự kiện `Tapped` của WinUI kể cả khi `RichEditBox` đã đánh dấu sự kiện là đã xử lý. Dùng tọa độ bấm và vùng ký tự checkbox để tìm đúng mục, rồi dùng thao tác `toggle` hiện có của Canvas. Giữ điều kiện chỉ đọc và điều kiện đang nhập qua IME.

## Tiêu chí nghiệm thu

- [x] Bấm trực tiếp vào checkbox trên WinUI để tick và bỏ tick, kể cả khi bấm phía bên phải ký tự.
- [x] Bấm cạnh checkbox giữ nguyên trạng thái. Mở lại ghi chú vẫn thấy trạng thái đã lưu.
- [x] Bản WinUI Debug x64 build thành công.

Đã kiểm tra ngày 05/12/2026 trực tiếp bằng chuột trên bản Debug x64 với kho thử riêng. Hồi quy WinUI M1 đạt 6/6, gồm tạo, tách, thụt lề, sắp xếp và đổi trạng thái checklist.

[Đặc tả · AC-27](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
