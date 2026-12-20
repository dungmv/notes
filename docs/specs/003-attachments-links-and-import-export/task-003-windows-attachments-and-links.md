# M2.4 · Dán ảnh và liên kết ghi chú trên Windows

**Phụ thuộc** — [M2.2](../001-note-library-and-search/task-003-windows-navigation-and-search.md), [M2.3](../002-note-editing/task-025-windows-editor.md) và API attachment/liên kết của M1.

## Phạm vi

Đọc ảnh từ clipboard Windows, chèn ảnh vào tài liệu tại caret và lưu thông qua blob store của core. Gắn gợi ý `>>`, thao tác chèn liên kết và điều hướng tới ghi chú đích vào WinUI.

## Tiêu chí nghiệm thu

- [x] Dán ảnh giữa hai phần văn bản, mở lại ghi chú và thấy đúng ảnh tại đúng vị trí. Core ghi bền vững blob trước khi commit tham chiếu. Lỗi lưu ảnh hiển thị được và có thể thử lại trong phiên.
- [x] Gõ `>>`, dùng bàn phím chọn ghi chú đích và mở liên kết đến đúng ID. Phím `Ctrl+K` mở thao tác chèn liên kết theo quy ước Windows.
- [x] Đổi tên ghi chú đích cập nhật nhãn lấy theo tiêu đề. Nhãn tùy chỉnh giữ nguyên sau đổi tên và mở lại.
- [x] Ảnh và hai dạng nhãn đều sử dụng được với mạng tắt.

M1 xác nhận clipboard hệ thống và hai kiểu nhãn trong Windows Sandbox. M2 bổ sung lỗi SQLite thật và thử lại ảnh, đối chiếu vị trí, blob và SHA-256 sau khi mở lại. [Biên bản M2 Windows](../004-offline-saving-and-recovery/m2-windows-acceptance.md)

[Kế hoạch M2](../004-offline-saving-and-recovery/plan.md#m2--windows-offline-và-nghiệm-thu-desktop-chung) · [Đặc tả editor](../002-note-editing/spec.md#hành-vi-soạn-thảo) · [Hợp đồng lưu](../../architecture/storage.md#31-lưu-bền-vững-và-khôi-phục)

[Đặc tả · AC-03](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
