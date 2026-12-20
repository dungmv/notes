# Con trỏ trong lề checklist Windows

[Kế hoạch WinUI](../001-note-library-and-search/plan.md#hoàn-thiện-winui-theo-mockup-windows) · [Kiểu checkbox Canvas](task-031-windows-canvas-checkbox-style.md)

## Phạm vi và phụ thuộc

Dùng lề đoạn văn của `RichEditBox` để chừa chỗ cho nút checkbox. Bấm vào lề của dòng đầu mục đặt con trỏ trước nội dung. Bấm vào nút giữ vị trí sửa theo mục checklist khi tự sắp xếp.

## Tiêu chí nghiệm thu

- [x] Mục có nội dung và mục trống đều hiển thị checkbox mà không sinh ký tự trắng trong `RichEditBox`.
- [x] Bấm bằng chuột giữa ô và chữ hoặc phía dưới ô của mục trước, trong lề của mục thụt vào, đặt con trỏ trước chữ ở đúng dòng.
- [x] Tick và bỏ tick bằng chuột. Khi mục đã tick đổi chỗ, con trỏ theo đúng mục đang sửa.
- [x] Debug x64 build thành công. WinUI M1 đạt 6/6 và M4 đạt 11/11.

[Đặc tả · AC-30](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
