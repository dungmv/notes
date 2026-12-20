# UI.W.4 · Nghiệm thu toàn bộ mockup WinUI

[Kế hoạch WinUI](plan.md#hoàn-thiện-winui-theo-mockup-windows) · [UI.4](task-024-desktop-mockup-native-acceptance.md)

## Phạm vi và trạng thái

**Chưa bắt đầu.** Thu bằng chứng cho cả ba ảnh Windows trên một bản ứng viên và ghi kết quả hồi quy của phần WinUI.

## Phụ thuộc

[UI.2](task-015-desktop-mockup-windows-shell-and-settings.md) · [UI.W.1](task-005-windows-mockup-folder-deletion.md) · [UI.W.2](../005-note-lock/task-002-windows-mockup-lock-screen.md) · [UI.W.3](task-010-windows-mockup-quick-note.md) · [UX.5](task-022-acceptance.md). Cần phiên desktop có đầu vào thật, Narrator, Windows Hello và môi trường sync M3.

## Tiêu chí nghiệm thu

- [ ] Chụp màn hình rộng sáng có menu thư mục, màn hình rộng tối có Cài đặt, hai trạng thái sidebar ở khoảng 814 px, toolbar có overflow, màn hình khóa và Quick Note. Ghi commit, bản build, Windows, DPI, kích thước và fixture.
- [ ] Dùng chuột và phím thật để kiểm tra menu thư mục, xóa truy vấn, đổi ghi chú, mở/đóng overlay và cuộn toolbar. Kiểm tra focus, tên lệnh bằng Narrator và tương phản ở cả hai theme.
- [ ] Với ghi chú hỗn hợp, kiểm chứng Title sang Body, Telex cạnh emoji, checklist, danh sách, thêm hàng/cột, undo/redo, ACK và mở lại. Chạy lại M0/M1 harness WinUI, M2 Windows và M4 Debug. So sánh với kết quả baseline trong UI.2.
- [ ] Ghép vào hồ sơ release kết quả sync M3, Hello và Quick Note trên bản ứng viên M4. Ghi vấn đề còn mở vào sổ nợ kỹ thuật, cập nhật tiêu chí và tiến độ UI.2–UI.4 theo bằng chứng.

[Đặc tả · AC-25](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
