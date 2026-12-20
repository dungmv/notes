# Cân lề văn bản trên canvas Windows

## Phạm vi và phụ thuộc

Điều chỉnh lề của RichEdit trong `NativeRichEditHost.cs` khi `PlaceLibraryCanvas` đặt lại kích thước hoặc hiển thị ghi chú. Lấy độ rộng thanh cuộn dọc theo DPI và khoảng đệm phải mặc định làm chuẩn.

## Tiêu chí nghiệm thu

- Văn bản thường cách đều hai mép canvas khi thanh cuộn hiện hoặc ẩn.
- Giữ nguyên lề phải khi có thanh cuộn và giữ nguyên định dạng thụt dòng của ghi chú.

[Đặc tả · AC-22](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
