# Con trỏ trong lề danh sách Windows

[Kế hoạch WinUI](../plans/20261202162013-windows-mockup-completion.md) · [Con trỏ trong lề checklist](./windows-canvas-checkbox-caret.md)

## Phạm vi và phụ thuộc

Dùng chung lề Canvas cho danh sách dấu chấm, gạch ngang, đánh số và checklist. Ký hiệu danh sách được vẽ ở lề đoạn. Khoảng đệm không chiếm vị trí ký tự trong `RichEditBox`. Enter tại đầu mục dùng thao tác tách của chính mục đó để giữ kiểu danh sách.

## Tiêu chí nghiệm thu

- [x] Dấu chấm, gạch ngang và số hiển thị ngoài phần có thể sửa. Đổi kiểu giữa các mục đánh số làm nhóm sau bắt đầu lại từ 1. Hoàn tác khôi phục số thứ tự.
- [x] Bấm lề danh sách bằng chuột đặt con trỏ trước chữ của đúng mục.
- [x] Debug x64 build thành công. Nghiệm thu WinUI M1 đạt 6/6 và M4 đạt 11/11.

Sao chép hoặc cắt trực tiếp lấy nội dung vùng chọn. Việc giữ ký hiệu danh sách trong dữ liệu clipboard được theo dõi ở [TD-039](../technical-debt.md).
