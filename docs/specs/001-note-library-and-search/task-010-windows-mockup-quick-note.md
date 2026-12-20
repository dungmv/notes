# UI.W.3 · Quick Note có checklist trên Windows

[Kế hoạch WinUI](plan.md#hoàn-thiện-winui-theo-mockup-windows) · [UI.3](../005-note-lock/task-001-desktop-mockup-locked-note-and-quick-note.md)

## Phạm vi và trạng thái

**Chưa bắt đầu.** Hoàn thiện cửa sổ Quick Note nhỏ gọn, checklist và nút tạo ghi chú theo ảnh. Chuyển luồng lưu sang nhận ACK trước lúc đóng và giữ bản nháp khi kho chưa sẵn sàng hoặc ghi lỗi.

**Chờ xác nhận** hành vi của ghim, biểu tượng tùy chọn và menu `…` trong ảnh Quick Note. Phương án đề xuất dùng ghim để bật/tắt luôn nổi và dùng tùy chọn cho cài đặt checklist. Cần chốt lệnh của menu `…` trước khi nghiệm thu nhóm điều khiển.

## Phụ thuộc

[Ảnh trạng thái Windows](../../ui-ux/images/windows-states-light.jpg) · [QuickNoteWindow.cs](../../../clients/windows/Notes/QuickNoteWindow.cs) · điểm vào **Win+Alt+N**, hợp đồng checklist của core và kho SQLCipher dùng chung với thư viện. [TD-031](../../technical-debt.md#active-technical-debt)

## Tiêu chí nghiệm thu

- [ ] **Win+Alt+N** gọi cửa sổ nổi khi Notes đang chạy và đưa focus vào nhập liệu. Gọi lặp đưa người dùng về cùng bản nháp. Nút **Tạo ghi chú** và lối bàn phím có nhãn truy cập được.
- [ ] Tạo, thêm và tick mục checklist bằng chuột/phím. Cửa sổ gọn, đọc được ở theme sáng/tối và ghi được tiếng Việt cạnh emoji.
- [ ] Đối chiếu tiêu đề, nút **Tạo ghi chú**, ghim và các điều khiển ở đáy với ảnh. Kiểm tra từng điều khiển theo hành vi đã được xác nhận.
- [ ] Sau ACK, ghi chú xuất hiện trong Hộp thư và mở lại đúng chữ, cấu trúc checklist và trạng thái tick. Mở lại app vẫn đọc được. Bản nháp trống được xử lý theo hành vi hiện có.
- [ ] Thử lưu lúc kho đang mở, lỗi ghi trước ACK và kích hoạt lệnh tạo lặp. Cửa sổ giữ bản nháp để thử lại, lần thử lại thành công tạo đúng một ghi chú. Kiểm tra trình tự đóng bằng nút cửa sổ và bằng bàn phím.

[Đặc tả · AC-10](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
