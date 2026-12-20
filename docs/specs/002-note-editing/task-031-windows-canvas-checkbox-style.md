# Checkbox Canvas theo thiết kế Windows

[Kế hoạch WinUI](../001-note-library-and-search/plan.md#hoàn-thiện-winui-theo-mockup-windows) · [Checklist trong Canvas](task-026-canvas-checklists.md) · [Mockup tối](../../ui-ux/images/windows-main-dark.svg) · [Mockup sáng](../../ui-ux/images/windows-main-light.svg)

## Phạm vi và phụ thuộc

Căn kiểu checkbox đầu dòng và biểu tượng checklist trên thanh công cụ theo hai SVG Windows. Nút checkbox dùng vị trí đầu mục trong `RichEditBox`, gọi thao tác checklist hiện có và dùng bảng màu hệ thống trong High Contrast. [Sửa thao tác con trỏ trong lề checklist](task-030-windows-canvas-checkbox-caret.md).

## Tiêu chí nghiệm thu

- [x] Theme tối hiển thị ô 16 × 16 DIP, bo góc 3,5 DIP, viền xám khi trống và nền xanh với dấu tối khi đã tick. Ô thẳng hàng với nội dung và đi theo độ thụt lề của mục.
- [x] Bấm trực tiếp để tick và bỏ tick, kể cả ở mép phải của ô. Tự sắp xếp cập nhật đúng mục và mở lại ghi chú giữ trạng thái đã lưu.
- [x] Build Debug x64 thành công. Nghiệm thu WinUI M1 đạt 6/6, gồm đổi trạng thái qua UI Automation. M4 đạt 11/11.

Ngày 05/12/2026 đã xem và bấm thử trên bản Debug x64 ở theme tối với bản sao kho nghiệm thu.

[Đặc tả · AC-31](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
