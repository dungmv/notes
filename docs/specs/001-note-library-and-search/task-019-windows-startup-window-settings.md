# Cài đặt kích thước cửa sổ khi mở Notes

[Kế hoạch WinUI](plan.md#hoàn-thiện-winui-theo-mockup-windows) · [Kích thước mặc định](task-020-windows-startup-window-size.md)

Mục này ghi lại cách cấu hình ban đầu. Hành vi hiện tại được mô tả trong [Ghi nhớ kích thước cửa sổ Notes](task-018-windows-remember-resized-window.md).

## Phạm vi và phụ thuộc

Trong **Cài đặt → Kích thước cửa sổ khi mở**, nhập chiều rộng và chiều cao theo DIP rồi chọn **Lưu**. Lưu hai giá trị trong `startup-window-size.json` ở thư mục dữ liệu cục bộ. Cửa sổ chính đọc tệp trước lần hiển thị đầu tiên, quy đổi theo DPI và giới hạn theo vùng làm việc. Giá trị mặc định là 1120 × 720 DIP.

## Tiêu chí nghiệm thu

- [x] Có thể đặt và lưu riêng chiều rộng và chiều cao. Giá trị sai làm hộp thoại giữ nguyên và hiện lỗi.
- [x] Tắt và mở lại với cùng thư mục dữ liệu áp dụng cả hai giá trị đã lưu.
- [x] Khi tệp vắng mặt hoặc nội dung sai định dạng, cửa sổ dùng kích thước mặc định.
- [x] Loại bỏ phương thức `SetStartupSize()`.

Debug x64 build thành công. WinUI M4 đạt 12/12, gồm ca thử giá trị sai và lưu 980 × 610 DIP qua hộp thoại. Tiến trình mới dùng cả hai giá trị đã lưu. WinUI M1 đạt 6/6 với tệp cấu hình sai định dạng và cửa sổ mở ở kích thước mặc định.

[Đặc tả · AC-19](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
