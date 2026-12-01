# UX.4 · Title, checklist và danh sách trong canvas

[Kế hoạch UI/UX desktop](../plans/20261201140657-desktop-ui-ux.md)

## Phạm vi

Chuẩn hóa cách hiển thị và sửa Title, checklist, danh sách đánh số và danh sách dấu đầu dòng.

## Phụ thuộc

[UX.1](./desktop-ux-1-baseline-and-design.md), quy tắc lệnh [UX.3](./desktop-ux-3-editor-and-toolbar.md) và [spec canvas](../specs/03-features-and-editor.md#23-canvas-soạn-thảo-liền-mạch-single-canvas-editing).

## Tiêu chí nghiệm thu

- [ ] Ghi chú mới đưa con trỏ vào dòng Title trong canvas. Title dài xuống dòng đúng kiểu. Enter ở cuối Title tạo Body và chuyển con trỏ tới dòng mới. Kiểm tra xóa, undo và mở lại. Nội dung cũ giữ kiểu đã lưu.
- [ ] Checkbox tick/bỏ tick bằng chuột và bàn phím, thụt cấp theo spec và giữ trạng thái khi lưu. Kiểm tra tự sắp khi bật tùy chọn hiện có.
- [ ] Với danh sách đánh số và dấu đầu dòng, dòng dài căn theo phần văn bản. Số cập nhật khi thêm/xóa mục và quay lại đúng khi undo/redo. Đoạn Body xen giữa tách nhóm số kế tiếp.
- [ ] Enter nối mục, Shift+Enter xuống dòng trong mục, Enter trên mục trống thoát thành Body cho cả ba kiểu. Kiểm tra trạng thái nút, con trỏ, định dạng và nội dung sau khi mở lại ghi chú tiếng Việt có emoji.
