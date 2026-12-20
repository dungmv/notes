# Hiển thị ô bảng trong ghi chú Windows

## Phạm vi và phụ thuộc

Dùng nền và đường lưới theo theme cho bảng WinUI, kể cả khi ô đang nhận con trỏ hoặc có chuột trỏ vào. Công việc dựa trên [bảng trong canvas](task-038-canvas-tables.md). Con trỏ soạn thảo vẫn hiển thị trong ô đang nhập.

Khung ngoài và các đường phân cách dùng chung màu và độ dày 1 DIP. Mỗi ô phủ kín diện tích bên trong lưới để tránh tạo viền và khe riêng quanh ô.

## Tiêu chí nghiệm thu

- [x] Chèn bảng qua toolbar và chụp trên cả theme tối và sáng. Bảng mới có hai hàng, hai cột, các đường lưới gặp nhau liền mạch tại giao điểm và khung ngoài. Nền ô đồng đều khi con trỏ ở ô đầu.
- [x] Build Debug x64 thành công. Bộ nghiệm thu WinUI M4 đạt 13/13, gồm chèn, sửa, thêm hàng hoặc cột và mở lại bảng.

[Đặc tả · AC-39](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
