# Ghi nhớ kích thước cửa sổ Notes

[Kế hoạch WinUI](plan.md#hoàn-thiện-winui-theo-mockup-windows) · [Cấu hình kích thước trước đây](task-019-windows-startup-window-settings.md)

## Phạm vi và phụ thuộc

Cửa sổ chính lưu chiều rộng và chiều cao theo DIP sau khi đổi kích thước ở trạng thái bình thường. App dồn các thay đổi liên tiếp trong 400 ms và lưu thay đổi đang chờ khi đóng. Dùng tệp `startup-window-size.json` hiện có trong thư mục dữ liệu cục bộ để đọc kích thước vào lần mở tiếp theo.

## Tiêu chí nghiệm thu

- [x] Mục **Kích thước cửa sổ khi mở** được gỡ khỏi Cài đặt.
- [x] Sau khi đổi cả hai chiều và mở lại với cùng thư mục dữ liệu, cửa sổ dùng kích thước đã lưu.
- [x] Phóng to và thu nhỏ giữ kích thước của cửa sổ ở trạng thái bình thường.

Debug x64 build thành công. WinUI M4 đạt 12/12, gồm ca đổi kích thước, phóng to, thu nhỏ và khôi phục. Mở một tiến trình mới với cùng kho thử áp dụng giá trị 1027 × 647 DIP đã lưu.

[Đặc tả · AC-18](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
