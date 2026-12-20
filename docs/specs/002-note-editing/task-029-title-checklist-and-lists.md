# UX.4 · Title, checklist và danh sách trong canvas

[Kế hoạch UI/UX desktop](../001-note-library-and-search/plan.md#cải-thiện-thanh-công-cụ-và-canvas-trên-desktop)

## Phạm vi

Chuẩn hóa cách hiển thị và sửa Title, checklist, danh sách đánh số và danh sách dấu đầu dòng.

## Phụ thuộc

[UX.1](../001-note-library-and-search/task-021-baseline-and-design.md), quy tắc lệnh [UX.3](task-024-editor-and-toolbar.md) và [spec canvas](spec.md#canvas-soạn-thảo-liền-mạch-single-canvas-editing).

## Tiêu chí nghiệm thu

- [ ] Ghi chú mới đưa con trỏ vào dòng Title trong canvas. Title dài xuống dòng đúng kiểu. Enter ở cuối Title tạo Body và chuyển con trỏ tới dòng mới. Kiểm tra xóa, undo và mở lại. Nội dung cũ giữ kiểu đã lưu.
- [ ] Checkbox tick/bỏ tick bằng chuột và bàn phím, thụt cấp theo spec và giữ trạng thái khi lưu. Kiểm tra tự sắp khi bật tùy chọn hiện có.
- [ ] Với danh sách đánh số và dấu đầu dòng, dòng dài căn theo phần văn bản. Số cập nhật khi thêm/xóa mục và quay lại đúng khi undo/redo. Đoạn Body xen giữa tách nhóm số kế tiếp.
- [ ] Enter nối mục, Shift+Enter xuống dòng trong mục, Enter trên mục trống thoát thành Body cho cả ba kiểu. Kiểm tra trạng thái nút, con trỏ, định dạng và nội dung sau khi mở lại ghi chú tiếng Việt có emoji.

## Tiến độ 01/12/2026

Ghi chú tạo mới có block Title với revision ban đầu 0. Hai editor dùng dấu đầu mục trong phần hiển thị và canh đoạn xuống dòng theo tab. Windows đã kiểm tra Title sang Body, đổi dấu đầu dòng, đánh số lại, undo và tick checklist. Đã bổ sung ca tương ứng vào `--verify-desktop` trên macOS. Còn kiểm tra Enter/Shift+Enter và Telex bằng phím thật.

[Đặc tả · AC-29](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
