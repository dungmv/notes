# M2.3 · Editor rich text trên WinUI

**Phụ thuộc** — [M2.1](../004-offline-saving-and-recovery/task-005-windows-build-and-offline-ffi.md), [M2.2](../001-note-library-and-search/task-003-windows-navigation-and-search.md) cho luồng chuyển ghi chú, định dạng tài liệu và tập thao tác editor của M1.

## Phạm vi

Đưa adapter `RichEditBox` vào luồng editor offline. Dùng thao tác và patch Rust cho rich text, vùng chọn, undo/redo và checklist. Đánh giá bảng mẫu và undo khi patch chạm cùng block theo TD-009. Kiểm tra lại Vietnamese Telex và tái hiện ca UniKey đã ghi ở TD-011.

## Tiêu chí nghiệm thu

- [ ] Các kiểu đoạn và định dạng inline cơ bản của M1 chỉnh sửa được bằng toolbar hoặc phím tắt Windows tương ứng. Nội dung và định dạng mở lại đúng qua đường lưu thật.
- [ ] IME tiếng Việt commit và hủy đúng khi có patch, kể cả patch cùng control. Vị trí caret và vùng chọn đúng khi sửa cạnh emoji, undo/redo và chuyển ghi chú. Kết quả UniKey và phạm vi bộ gõ đã kiểm chứng được ghi vào biên bản.
- [x] Checklist đạt các ca Return, Shift+Return, Tab/Shift+Tab, tick/bỏ tick và tự sắp xếp khi bật. Trạng thái, cấp và thứ tự giữ đúng sau khi mở lại.
- [x] Mở và sửa một ô bảng fixture M0, giữ nội dung và định dạng các ô còn lại. Ghi kết quả thử patch chạm cùng block, undo/redo và tài liệu dài vào các mục nợ kỹ thuật liên quan.

Lượt WinUI M2 xác nhận định dạng ô bảng và lịch sử, vùng chọn emoji qua hai lần đổi ghi chú, và khả năng tiếp tục soạn thảo sau xung đột undo. Vietnamese Telex tích hợp đạt commit và hủy với patch cùng control trong Sandbox offline. Còn lượt UniKey và đối chiếu toàn bộ các kiểu đoạn. [Biên bản M2 Windows](../004-offline-saving-and-recovery/m2-windows-acceptance.md)

[Kế hoạch M2](../004-offline-saving-and-recovery/plan.md#m2--windows-offline-và-nghiệm-thu-desktop-chung) · [Ca editor](spec.md#hành-vi-tham-chiếu-và-nghiệm-thu) · [Sổ nợ kỹ thuật](../../technical-debt.md)

[Đặc tả · AC-25](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
