# UI.W.2 · Màn hình khóa theo mockup Windows

[Kế hoạch WinUI](../001-note-library-and-search/plan.md#hoàn-thiện-winui-theo-mockup-windows) · [UI.3](task-001-desktop-mockup-locked-note-and-quick-note.md)

## Phạm vi và trạng thái

**Chưa bắt đầu.** Đối chiếu màn hình khóa ở giữa cột editor, phân cấp Windows Hello và mật khẩu, focus và hành vi khi thay đổi kích thước. Luồng mật khẩu và bảo vệ dữ liệu đã có bằng chứng M4 Debug.

## Phụ thuộc

[Ảnh trạng thái Windows](../../ui-ux/images/windows-states-light.jpg) · [M4-W.2](task-004-locked-notes-ui-windows-hello.md) · [TD-016](../../technical-debt.md#active-technical-debt). Cần cả cấu hình Hello đã bật và một lượt thiết bị hoặc hồ sơ không khả dụng Hello.

## Tiêu chí nghiệm thu

- [ ] Hiện tiêu đề và biểu tượng khóa ở giữa editor. Khi Hello khả dụng, **Mở khóa bằng Windows Hello** là thao tác chính, **Nhập mật khẩu** là lối dự phòng. Khi Hello không dùng được, có thể vào thẳng luồng mật khẩu.
- [ ] Kiểm tra Hello thành công, hủy xác thực, mật khẩu đúng/sai và mở lại app. Trạng thái khóa được giữ đến lúc xác thực thành công. Điều hướng bằng Tab và trình đọc màn hình tới đúng thao tác.
- [ ] Khóa lại và chuyển ghi chú trả editor về trạng thái khóa. Danh sách, tìm kiếm, tag và lọc attachment giữ kín preview và nội dung dẫn xuất. Chụp ảnh ở cửa sổ rộng và hẹp.

[Đặc tả · AC-02](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
