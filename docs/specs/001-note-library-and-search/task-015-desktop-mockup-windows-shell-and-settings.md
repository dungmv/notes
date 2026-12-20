# UI.2 · Màn hình chính và Cài đặt Windows

[Kế hoạch hoàn thiện giao diện desktop](plan.md#hoàn-thiện-giao-diện-desktop-theo-mockup) · [Kế hoạch WinUI](plan.md#hoàn-thiện-winui-theo-mockup-windows)

## Phạm vi

Đối chiếu màn hình chính WinUI 3 với mockup sáng/tối và cửa sổ hẹp. Hoàn thiện phần chênh lệch về shell, thanh công cụ, canvas và Cài đặt.

## Phụ thuộc

[Mockup Windows](../../ui-ux/README.md#3-mockup-windows-winui-3--fluent-design-2) · [MainPage.xaml](../../../clients/windows/Notes/MainPage.xaml) · [Windows UI polish](task-023-windows-notes-ui-polish.md) · [UX.3](../002-note-editing/task-024-editor-and-toolbar.md) · [UI.W.1 cho lệnh xóa](task-005-windows-mockup-folder-deletion.md) · Phiên sync M3 cho các ca chỉ báo.

## Tiêu chí nghiệm thu

- [x] Bố cục rộng có ba cột, sidebar Mica với cột Thư mục 200 và danh sách 260 theo đơn vị bố cục WinUI. Thư mục và Tags dùng cùng kiểu tiêu đề. Tags ở cùng vùng cuộn, ẩn khi chưa có tag và lọc đúng. Menu chuột phải cung cấp các lệnh thư mục theo ngữ cảnh.
- [x] Ô tìm kiếm với nút clear tích hợp và icon tạo ghi chú nằm cùng một hàng. Tiêu đề và preview dùng mỗi mục một dòng, preview dài có dấu ba chấm, chỉ báo ghim/khóa đọc được và preview ghi chú khóa được ẩn.
- [x] Editor lấp vùng nội dung tới mép cột, thể hiện phân cách bằng màu theo theme. Thanh lệnh một hàng icon 32×32 có chú giải và tên trợ năng. Ở khoảng 814 px, `…` cùng **Cài đặt** ghim bên phải. Vùng lệnh cuộn ngang khi thiếu chỗ. Checklist dùng ô vuông theo Fluent.
- [x] Flyout có tự sắp checklist, trạng thái E2EE, lần đồng bộ gần nhất, **Đồng bộ ngay** và **Tài khoản**. Chỉ báo cạnh `…` hiện khi đang sync, có outbox chờ hoặc có lỗi. Harness M3 qua HTTP kiểm tra khi chưa bật, đang chạy, lỗi máy chủ, mất kết nối, retry và hoàn tất.

## Tiến độ ngày 02/12/2026

**Hoàn thành.** Bố cục rộng dùng cột 200/260. Dưới 900 đơn vị bố cục WinUI, sidebar mở dạng overlay từ nút cạnh ô tìm kiếm. Menu ngữ cảnh cung cấp tạo thư mục, tạo thư mục con, tạo Smart Folder, đổi tên và xóa theo loại thư mục. [UI.W.1](task-005-windows-mockup-folder-deletion.md)

- WinUI x64 Debug self-contained trên Windows 10.0.26300.0, 96 DPI, với kho thử riêng. Giao diện tối hiển thị ba cột ở 1200×620 và hai cột ở 814×620. WinApp CLI tạo ghi chú, xác nhận trạng thái không có kết quả, xóa giá trị truy vấn qua UI Automation, mở sidebar hẹp và chọn **Đã xóa**. Ảnh truy vấn cho thấy nút xóa nội tại của TextBox. Ở 814 px toàn bộ icon vừa hàng. Ở 660 px vùng định dạng thu hẹp và **Cài đặt** vẫn mở được từ góc phải. [Cửa sổ rộng](../../../target/windows-mockup-native-160104/wide.png) · [Tìm kiếm](../../../target/windows-mockup-native-160104/search.png) · [Cửa sổ hẹp](../../../target/windows-mockup-native-160104/compact.png) · [Sidebar hẹp](../../../target/windows-mockup-native-160104/compact-folders.png) · [660 px](../../../target/windows-mockup-native-160104/narrow-overflow.png)
- M1 đạt 6/6 và M4 Debug đạt 10/10, gồm thứ tự và thụt lề thư mục con, tag, ghim, lọc Smart Folder và dữ liệu dẫn xuất của ghi chú khóa. [M1](../../../target/windows-mockup-regression-160122/m1/winui-acceptance.json) · [M4](../../../target/windows-mockup-regression-160122/m4/m4-dev-acceptance.json)
- WinApp CLI cuộn thanh định dạng qua ScrollPattern ở 660 px. **Hoàn tác** hiện sau khi cuộn, còn hai nút ở góc phải giữ vị trí. [Trước khi cuộn](../../../target/windows-mockup-native-160409/toolbar-before.png) · [Sau khi cuộn](../../../target/windows-mockup-native-160409/toolbar-after.png)
- Replay M0 đạt và M2 Windows đạt 12/12 với fixture hiện hành, gồm giữ bản nháp và thử lưu lại, chỉnh ghi chú 130 KB và mở lại sau khi dừng tiến trình sau ACK. [M0](../../../target/windows-mockup-shell/m0-replay-result.json) · [M2](../../../target/windows-mockup-m2-160256)
- Lượt sau đối chiếu WinUI sáng/tối ở 1426×738. Chuột phải và `Shift+F10` mở menu thư mục thường. `Esc` đóng menu và lệnh **Thư mục con mới** đặt focus vào ô tên. Sau khi lưu, thư mục mới xuất hiện dưới thư mục cha. Theme tối mở được flyout **Cài đặt** trên ghi chú đang hiển thị. [Menu thư mục sáng](../../../target/windows-ui2-evidence/light-context-0.png) · [Cài đặt tối](../../../target/windows-ui2-evidence/dark-settings-0.png)
- M3 Debug đạt 6/6 với listener loopback trong phiên Windows ngoài sandbox. Ca mới thử HTTP 503, mất kết nối khi gửi, giữ outbox và thử lại. Khi retry thành công, lần đồng bộ gần nhất hiện trong Cài đặt và chỉ báo biến mất. Hai phiên kho hội tụ qua HTTP E2EE. Ca này đã xử lý TD-027 và lỗi core trả trạng thái cũ sau retry thành công. [Kết quả M3](../../../target/windows-ui2-m3-verified-165417/m3-winui-acceptance.json)
- Bản WinUI x64 Debug cuối đạt M1 6/6, M2 12/12, M4 10/10 và kiểm thử Rust đồng bộ hai thiết bị. Harness M2 chờ sự kiện focus của ô bảng trước khi thử định dạng, undo và redo. [M1](../../../target/windows-ui2-final-smoke-165415/m1/winui-acceptance.json) · [M2](../../../target/windows-ui2-m2-final-165351) · [M4](../../../target/windows-ui2-final-smoke-165415/m4/m4-dev-acceptance.json)
- Bản tích hợp **Xóa thư mục** đã qua thử hủy và xác nhận từ menu native. M3 HTTP đạt 7/7, M4 đạt 11/11 và M2 Windows đạt 12/12 sau khi tích hợp. [Bằng chứng UI.W.1](task-005-windows-mockup-folder-deletion.md#kết-quả-ngày-02122026)

[Đặc tả · AC-15](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
