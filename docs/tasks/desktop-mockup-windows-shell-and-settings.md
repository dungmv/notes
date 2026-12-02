# UI.2 · Màn hình chính và Cài đặt Windows

[Kế hoạch hoàn thiện giao diện desktop](../plans/20261202154010-desktop-mockup-parity.md)

## Phạm vi

Đối chiếu màn hình chính WinUI 3 với mockup sáng/tối và cửa sổ hẹp. Hoàn thiện phần chênh lệch về shell, thanh công cụ, canvas và Cài đặt.

## Phụ thuộc

[Mockup Windows](../ui-ux/README.md#3-mockup-windows-winui-3--fluent-design-2) · [MainPage.xaml](../../clients/windows/Notes/MainPage.xaml) · [Windows UI polish](./windows-notes-ui-polish.md) · [UX.3](./desktop-ux-3-editor-and-toolbar.md) · Phiên sync M3 cho các ca chỉ báo.

## Tiêu chí nghiệm thu

- [ ] Bố cục rộng có ba cột, sidebar Mica với cột Thư mục 200 và danh sách 260 theo đơn vị bố cục WinUI. Thư mục và Tags dùng cùng kiểu tiêu đề. Tags ở cùng vùng cuộn, ẩn khi chưa có tag và lọc đúng. Menu chuột phải cung cấp các lệnh thư mục theo ngữ cảnh.
- [x] Ô tìm kiếm với nút clear tích hợp và icon tạo ghi chú nằm cùng một hàng. Tiêu đề và preview dùng mỗi mục một dòng, preview dài có dấu ba chấm, chỉ báo ghim/khóa đọc được và preview ghi chú khóa được ẩn.
- [ ] Editor lấp vùng nội dung tới mép cột, thể hiện phân cách bằng màu theo theme. Thanh lệnh một hàng icon 32×32 có chú giải và tên trợ năng. Ở khoảng 814 px, vùng lệnh cuộn ngang và `…` cùng **Cài đặt** ghim bên phải. Checklist dùng ô vuông bo góc.
- [ ] Flyout có tự sắp checklist, trạng thái E2EE, **Đồng bộ ngay** và **Tài khoản**. Chỉ báo cạnh `…` hiện khi đang sync, có outbox chờ hoặc có lỗi. Kiểm tra khi chưa bật, đang chạy, mất mạng, retry và hoàn tất trong phiên sync M3.

## Tiến độ ngày 02/12/2026

**Đang thực hiện.** Phần Windows của đợt thư viện và cửa sổ hẹp dùng cột 200/260 ở bố cục rộng. Dưới 900 đơn vị bố cục WinUI, sidebar mở dạng overlay từ nút cạnh ô tìm kiếm. Thư mục con nằm ngay sau thư mục cha. Menu ngữ cảnh cung cấp tạo thư mục, tạo thư mục con, tạo Smart Folder và đổi tên theo loại thư mục. Lệnh xóa thư mục còn phụ thuộc hợp đồng lưu trữ và đồng bộ, theo dõi tại TD-029. [Sổ nợ kỹ thuật](../technical-debt.md#active-technical-debt)

- WinUI x64 Debug self-contained trên Windows 10.0.26300.0, 96 DPI, với kho thử riêng. Giao diện tối hiển thị ba cột ở 1200×620 và hai cột ở 814×620. WinApp CLI tạo ghi chú, xác nhận trạng thái không có kết quả, xóa giá trị truy vấn qua UI Automation, mở sidebar hẹp và chọn **Đã xóa**. Ảnh truy vấn cho thấy nút xóa nội tại của TextBox. Ở 814 px toàn bộ icon vừa hàng. Ở 660 px vùng định dạng thu hẹp và **Cài đặt** vẫn mở được từ góc phải. [Cửa sổ rộng](../../target/windows-mockup-native-160104/wide.png) · [Tìm kiếm](../../target/windows-mockup-native-160104/search.png) · [Cửa sổ hẹp](../../target/windows-mockup-native-160104/compact.png) · [Sidebar hẹp](../../target/windows-mockup-native-160104/compact-folders.png) · [660 px](../../target/windows-mockup-native-160104/narrow-overflow.png)
- M1 đạt 6/6 và M4 Debug đạt 10/10, gồm thứ tự và thụt lề thư mục con, tag, ghim, lọc Smart Folder và dữ liệu dẫn xuất của ghi chú khóa. [M1](../../target/windows-mockup-regression-160122/m1/winui-acceptance.json) · [M4](../../target/windows-mockup-regression-160122/m4/m4-dev-acceptance.json)
- WinApp CLI cuộn thanh định dạng qua ScrollPattern ở 660 px. **Hoàn tác** hiện sau khi cuộn, còn hai nút ở góc phải giữ vị trí. [Trước khi cuộn](../../target/windows-mockup-native-160409/toolbar-before.png) · [Sau khi cuộn](../../target/windows-mockup-native-160409/toolbar-after.png)
- Replay M0 đạt và M2 Windows đạt 12/12 với fixture hiện hành, gồm giữ bản nháp và thử lưu lại, chỉnh ghi chú 130 KB và mở lại sau khi dừng tiến trình sau ACK. [M0](../../target/windows-mockup-shell/m0-replay-result.json) · [M2](../../target/windows-mockup-m2-160256/)
- Còn đối chiếu giao diện sáng và thao tác menu ngữ cảnh bằng chuột/phím thật. WinApp CLI trong phiên kiểm tra gọi được UI Automation nhưng đường gửi đầu vào chuột trả lỗi `SendInput`. Ca đồng bộ đang theo dõi riêng tại TD-027. [Bằng chứng Windows trước đó](./windows-notes-ui-polish.md) · [Sổ nợ kỹ thuật](../technical-debt.md#active-technical-debt)
