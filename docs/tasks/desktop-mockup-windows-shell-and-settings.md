# UI.2 · Màn hình chính và Cài đặt Windows

[Kế hoạch hoàn thiện giao diện desktop](../plans/20261202154010-desktop-mockup-parity.md)

## Phạm vi

Đối chiếu màn hình chính WinUI 3 với mockup sáng/tối và cửa sổ hẹp. Hoàn thiện phần chênh lệch về shell, thanh công cụ, canvas và Cài đặt.

## Phụ thuộc

[Mockup Windows](../ui-ux/README.md#3-mockup-windows-winui-3--fluent-design-2) · [MainPage.xaml](../../clients/windows/Notes/MainPage.xaml) · [Windows UI polish](./windows-notes-ui-polish.md) · [UX.3](./desktop-ux-3-editor-and-toolbar.md) · Phiên sync M3 cho các ca chỉ báo.

## Tiêu chí nghiệm thu

- [ ] Bố cục rộng có ba cột, sidebar Mica với cột Thư mục 200 và danh sách 260 theo đơn vị bố cục WinUI. Thư mục và Tags dùng cùng kiểu tiêu đề. Tags ở cùng vùng cuộn, ẩn khi chưa có tag và lọc đúng. Menu chuột phải cung cấp các lệnh thư mục theo ngữ cảnh.
- [ ] Ô tìm kiếm với nút clear tích hợp và icon tạo ghi chú nằm cùng một hàng. Tiêu đề và preview dùng mỗi mục một dòng, preview dài có dấu ba chấm, chỉ báo ghim/khóa đọc được và preview ghi chú khóa được ẩn.
- [ ] Editor lấp vùng nội dung tới mép cột, thể hiện phân cách bằng màu theo theme. Thanh lệnh một hàng icon 32×32 có chú giải và tên trợ năng. Ở khoảng 814 px, vùng lệnh cuộn ngang và `…` cùng **Cài đặt** ghim bên phải. Checklist dùng ô vuông bo góc.
- [ ] Flyout có tự sắp checklist, trạng thái E2EE, **Đồng bộ ngay** và **Tài khoản**. Chỉ báo cạnh `…` hiện khi đang sync, có outbox chờ hoặc có lỗi. Kiểm tra khi chưa bật, đang chạy, mất mạng, retry và hoàn tất trong phiên sync M3.

## Tiến độ ngày 02/12/2026

**Đang thực hiện.** Có bằng chứng WinUI cho preview một dòng, Tags, Cài đặt và hành vi toolbar ở 814 px. Lượt kiểm tra sync còn vướng listener, theo dõi tại TD-027. [Bằng chứng Windows](./windows-notes-ui-polish.md) · [Sổ nợ kỹ thuật](../technical-debt.md#active-technical-debt)
