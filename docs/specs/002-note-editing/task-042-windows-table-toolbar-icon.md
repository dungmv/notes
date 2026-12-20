# Icon Bảng trên toolbar Windows

## Phạm vi và phụ thuộc

Nút Bảng trong toolbar trình soạn thảo WinUI dùng `FontIcon` 16 DIP. Windows 11 hiển thị glyph `U+EE4F` (`Snap4`) với khung ngang và lưới hai hàng, hai cột. Windows 10 dùng `U+E80A` vì Segoe MDL2 Assets thiếu `U+EE4F`.

## Tiêu chí nghiệm thu

- [x] Ảnh chụp nút Bảng trên Windows 11 xác nhận biểu tượng có khung ngang và lưới hai hàng, hai cột. Đã xác nhận glyph dự phòng `U+E80A` trong font Segoe MDL2 Assets.
- [x] Build Debug x64 thành công. Bộ nghiệm thu WinUI M4 đạt 13/13, gồm chèn bảng và các lệnh thao tác hàng, cột.

[Đặc tả · AC-42](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
