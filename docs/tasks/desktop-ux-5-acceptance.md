# UX.5 · Nghiệm thu thanh công cụ và canvas

[Kế hoạch UI/UX desktop](../plans/20261201140657-desktop-ui-ux.md)

## Phạm vi

So sánh trước/sau bằng kịch bản native và rà hồi quy trên cả hai nền tảng. Ghi biên bản và các giới hạn còn lại.

## Phụ thuộc

[UX.2](./desktop-ux-2-canvas-tables.md), [UX.3](./desktop-ux-3-editor-and-toolbar.md), [UX.4](./desktop-ux-4-title-checklist-and-lists.md), baseline [UX.1](./desktop-ux-1-baseline-and-design.md), hai app native và cùng phiên bản fixture.

## Tiêu chí nghiệm thu

- [ ] Trên cả hai OS, gõ Title và Enter sang Body, chọn các kiểu danh sách bằng thanh công cụ, tick checklist, chèn bảng rồi thêm hàng/cột. Đối chiếu con trỏ sau lệnh, định dạng, số thứ tự và dữ liệu sau undo/redo và mở lại.
- [ ] Lưu ảnh trước/sau ở cửa sổ rộng và hẹp, theme sáng/tối và mức scale dùng để thử. Kiểm tra dấu focus, cách gọi lệnh bằng bàn phím và nhãn điều khiển bằng VoiceOver/Narrator.
- [ ] Chạy hồi quy các ca editor M1.8/M2 bị ảnh hưởng trên build mới, gồm Telex cạnh emoji, vùng chọn, định dạng, checklist, ảnh, liên kết và lưu/mở lại. Ghi lỗi tái hiện được hoặc kết quả đạt cho từng ca trước khi kết luận.
