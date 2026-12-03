# Hoàn thiện giao diện desktop theo mockup

[Roadmap phát triển Notes](../roadmap.md) · [Bộ mockup UI/UX](../ui-ux/README.md)

Phần Windows của UI.2–UI.4 có kế hoạch triển khai và ma trận nghiệm thu riêng. [Hoàn thiện WinUI theo mockup Windows](./20261202162013-windows-mockup-completion.md)

## Mục tiêu và phạm vi

Hoàn thiện màn hình chính và các trạng thái trong sáu mockup macOS và Windows. Theo dõi bằng chứng trên app native theo mốc M1–M4. M1.8 và M2 kiểm tra bố cục và luồng offline cốt lõi. Lượt M4 kiểm tra thêm thao tác Smart Folder trong sidebar. Các ca editor chi tiết tiếp tục theo [UX.2–UX.5](./20261201140657-desktop-ui-ux.md). Việc nghiệm thu adapter Windows mới theo [M4-W.10](./20261201010453-windows-single-canvas-and-note-list.md).

## Đầu vào

- [Mockup và quy ước UI/UX](../ui-ux/README.md), [spec client](../specs/05-platform-clients-and-roadmap.md) và [spec editor](../specs/03-features-and-editor.md).
- Baseline macOS ngày 02/12/2026 có danh sách một cột, tìm kiếm cố định, TextKit 1 và màn hình khóa. Sidebar chia các nhóm thư viện, thư mục và Smart Folders trước nhóm tag. Quick Note từng tạo ghi chú trong cửa sổ thư viện. [Giao diện thư viện](../../clients/macos/Notes/LibraryView.swift) · [Điểm vào Quick Note](../../clients/macos/Notes/NotesApp.swift)
- Windows đã có preview một dòng, thanh icon cuộn ngang, Cài đặt và Tags cùng vùng cuộn với thư mục. Cửa sổ Quick Note hiện nhập và lưu văn bản. [Bằng chứng Windows](../tasks/windows-notes-ui-polish.md) · [Quick Note hiện tại](../../clients/windows/Notes/QuickNoteWindow.cs)
- Dùng kho thử có thư mục lồng nhau, Smart Folder, tag, ghi chú ghim và khóa, ghi chú cũ và một ghi chú hỗn hợp có Title, bảng, checklist, danh sách và emoji. Dùng thêm kho trống, truy vấn không có kết quả và phiên sync hai thiết bị.
- Đầu vào đợt macOS ngày 03/12/2026 gồm ba mockup macOS trong repo và editor TextKit 2 đã tích hợp ở `ba5c8c1`. Kiểm tra UI với bản Release và thư mục dữ liệu biệt lập.

## Đầu ra và tiêu chí nghiệm thu

- [ ] Hai màn hình chính ở theme sáng/tối đúng bố cục, điều hướng, kiểu danh sách, canvas và vị trí lệnh theo mockup tương ứng. Kiểm tra tìm kiếm khi kho trống, tìm không có kết quả, xóa truy vấn và lọc bằng tag.
- [ ] macOS ở khoảng 820 px chuyển sang danh sách và editor, có cách mở lại sidebar và truy cập các lệnh soạn thảo. Windows ở khoảng 814 px cuộn được nhóm icon, giữ hai menu bên phải và preview một dòng.
- [ ] Trạng thái lưu và đồng bộ đúng theo từng nền tảng. Lượt kiểm tra M3 bao phủ sync tắt, đang đồng bộ, outbox chờ, lỗi và hoàn tất trên phiên chạy thực.
- [ ] Màn hình khóa và Quick Note đạt các ca mở bằng tùy chọn native, mật khẩu, phím tắt, tạo checklist và kiểm chứng dữ liệu sau khi mở lại.
- [ ] Có ảnh chụp đối chiếu đủ sáu mockup và kết quả thao tác trên cả hai OS. Ghi commit, loại bản build, phiên bản OS, kích thước cửa sổ, tỷ lệ hiển thị và fixture. Chạy lại các ca M1.8/M2 bị ảnh hưởng theo [kế hoạch offline](./20261201135148-close-m1-8-and-m2-acceptance.md).

## Các task triển khai

| Task | Đầu ra | Phụ thuộc |
| --- | --- | --- |
| [UI.1 · Thư viện và cửa sổ hẹp macOS](../tasks/desktop-mockup-macos-library-and-compact.md) | Sidebar, danh sách và chế độ hai cột trên macOS | Giao diện thư viện SwiftUI hiện có và nhóm lệnh UX.3 |
| [UI.2 · Màn hình chính và Cài đặt Windows](../tasks/desktop-mockup-windows-shell-and-settings.md) | Màn hình WinUI sáng/tối, editor tràn khung, Cài đặt và chỉ báo sync | Giao diện WinUI hiện có, UX.2–UX.4 và môi trường M3 cho các ca sync |
| [UI.3 · Ghi chú khóa và Quick Note](../tasks/desktop-mockup-locked-note-and-quick-note.md) | Màn hình khóa và Quick Note trên hai OS | Tính năng Locked Notes, hệ thống lưu cục bộ và phím tắt native |
| [UI.4 · Nghiệm thu giao diện native](../tasks/desktop-mockup-native-acceptance.md) | Ảnh đối chiếu và kết quả native theo mốc | UI.1–UI.3 theo phạm vi từng mốc, UX.5 và bản ứng viên cho hai OS |

## Trạng thái và tiến độ

Cập nhật 03/12/2026 · **Đang thực hiện** · **1/4 task đạt đủ tiêu chí**. UI.2 đã hoàn thành.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| UI.1 | Đang thực hiện | Đã triển khai sidebar, danh sách, toolbar và bố cục hẹp. Đã kiểm tra hai theme, chuyển sang hai cột và menu Bảng trên Release. | Hoàn tất kiểm tra bàn phím trong menu thư mục, lọc tag và giữ vùng chọn khi resize. |
| UI.2 | Hoàn thành | WinUI đã đối chiếu hai theme, cửa sổ hẹp, menu thư mục gồm xóa và Cài đặt. M2 đạt 12/12 và M3 HTTP đạt 7/7, gồm đồng bộ xóa thư mục. | Đưa ảnh và báo cáo Windows vào ma trận UI.4. |
| UI.3 | Đang thực hiện | macOS đã có màn hình khóa và Quick Note nổi. Release đạt ca mật khẩu, mở Quick Note trong app và mở lại dữ liệu SQLCipher. | Kiểm tra phím toàn cục, Touch ID trên bản ký phát hành và tiến độ UI.W.2–UI.W.3. |
| UI.4 | Đang thực hiện | Đã đối chiếu hai theme, cửa sổ hẹp và Quick Note macOS. `--verify-desktop` đạt. | Hoàn tất phần còn lại của ma trận UI.4 và xác minh sync M3. |
