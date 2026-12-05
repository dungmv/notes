# Hoàn thiện WinUI theo mockup Windows

[Roadmap](../roadmap.md) · [Kế hoạch giao diện desktop](./20261202154010-desktop-mockup-parity.md) · [Quy ước UI/UX](../ui-ux/README.md)

## Mục tiêu và phạm vi

Hoàn thiện và nghiệm thu toàn bộ giao diện WinUI trong ba ảnh Windows mới nhất của repo. Phạm vi gồm màn hình chính sáng và menu thư mục, màn hình chính tối và Cài đặt, cửa sổ hẹp, màn hình khóa và Quick Note. Kết quả cập nhật tiến độ Windows của UI.2–UI.4 trong kế hoạch desktop.

## Đầu vào

- [Màn hình chính sáng](../ui-ux/images/windows-main-light.svg), [màn hình chính tối](../ui-ux/images/windows-main-dark.svg), [cửa sổ hẹp, Windows Hello và Quick Note](../ui-ux/images/windows-states-light.jpg). Phạm vi Windows tiếp nối yêu cầu trước.
- [Ghi chú mẫu Canvas Windows Light](../tasks/windows-mockup-sample-note.md) để đối chiếu tiêu đề, đoạn văn, checklist, bảng và danh sách.
- [Checkbox Canvas theo thiết kế Windows](../tasks/windows-canvas-checkbox-style.md) và [con trỏ trong lề checklist](../tasks/windows-canvas-checkbox-caret.md) ghi kết quả kiểm tra nút và vị trí nhập trong editor.
- [Icon Checklist trên toolbar Windows](../tasks/windows-checklist-toolbar-icon.md) ghi kết quả đồng bộ kiểu nút với các lệnh định dạng.
- [Con trỏ trong lề danh sách Windows](../tasks/windows-list-caret.md) ghi kiểm tra cho dấu chấm, gạch ngang và số thứ tự trong Canvas.
- Baseline `d6b135f` đã có sidebar thu gọn, tìm kiếm và tạo ghi chú cùng hàng, preview một dòng và editor tràn cột. Theme tối đã được đối chiếu ở 1200 và 814 px, toolbar đã cuộn được ở 660 px. M0 đạt, M1 đạt 6/6, M2 Windows đạt 12/12 và M4 Debug đạt 10/10. [Bằng chứng UI.2](../tasks/desktop-mockup-windows-shell-and-settings.md)
- Dùng bản Windows x64 với kho SQLCipher thử riêng. Fixture gồm cây thư mục, Smart Folder, tag, ghi chú ghim và khóa, ghi chú cũ, nội dung tiếng Việt dài và ghi chú có Title, checklist, danh sách, bảng, emoji. Bổ sung kho trống và truy vấn không có kết quả. Ca sync cần hai client thử và listener hoạt động. Ca Windows Hello cần máy đã cấu hình Hello.
- **Quy tắc Xóa thư mục đã được duyệt.** Ghi chú trực tiếp về Hộp thư, thư mục con lên một cấp và Smart Folder chỉ mất bộ lọc. [UI.W.1](../tasks/windows-mockup-folder-deletion.md)
- **Chờ xác nhận điều khiển phụ của Quick Note.** Ảnh có ghim, tùy chọn và menu `…`. Task UI.W.3 ghi phần cần chốt. Có thể triển khai checklist và luồng lưu trước.

## Đầu ra và tiêu chí nghiệm thu

- [x] **Màn hình chính.** Đối chiếu ảnh WinUI sáng/tối với hai SVG. Ở cửa sổ rộng có sidebar Mica, cột 200/260 theo đơn vị WinUI, nhóm Thư mục và Tags, editor tràn cột và hàng icon 32×32. Kiểm tra tạo ghi chú, tìm kiếm, xóa truy vấn, chọn tag, dấu ghim/khóa và preview một dòng ở kho trống, có dữ liệu và không có kết quả.
- [ ] **Cửa sổ hẹp.** Ở khoảng 814 px, mở lại được sidebar từ bố cục hai cột. Đổi kích thước giữ ghi chú đang mở, truy vấn và vùng chọn editor. Khi toolbar thiếu chỗ, cuộn ngang đến lệnh cuối và kiểm tra `…` cùng **Cài đặt** vẫn truy cập được. Ca giữ vùng chọn qua resize thuộc ma trận cuối UI.W.4.
- [x] **Menu thư mục và Cài đặt.** Kiểm tra menu chuột phải và bàn phím theo ngữ cảnh. Xóa an toàn và đồng bộ nhất quán theo quy tắc được duyệt. Cài đặt có tự sắp checklist, trạng thái E2EE, **Đồng bộ ngay** và **Tài khoản**. Chỉ báo cạnh `…` đúng trong các ca tắt, đang chạy, outbox chờ, lỗi, retry và hoàn tất.
- [ ] **Màn hình khóa và Quick Note.** Đối chiếu hai trạng thái với ảnh JPG. Hello và mật khẩu mở đúng ghi chú, hủy hoặc thất bại giữ màn hình khóa. Quick Note mở qua **Win+Alt+N**, hỗ trợ checklist tương tác, xác nhận lưu trước khi đóng và mở lại được từ Hộp thư.
- [ ] **Bằng chứng bàn giao.** Lưu ảnh màn hình chính sáng/tối có menu tương ứng, ảnh cửa sổ hẹp có sidebar mở/đóng, màn hình khóa và Quick Note. Ghi commit, bản build, OS, DPI, kích thước và fixture. Gắn kết quả hồi quy Windows vào các mốc M2, M3 và M4 tương ứng.

## Các task triển khai

| Task | Kết quả cần giao | Phụ thuộc |
| --- | --- | --- |
| [UI.W.1 · Xóa thư mục an toàn](../tasks/windows-mockup-folder-deletion.md) | Quy tắc đã duyệt, giao dịch lưu trữ và đồng bộ, lệnh menu theo ngữ cảnh | TD-029, Rust core/FFI và phiên sync thử |
| [UI.2 · Màn hình chính và Cài đặt Windows](../tasks/desktop-mockup-windows-shell-and-settings.md) | Hoàn thiện hai theme, bố cục hẹp, menu thư mục và chỉ báo đồng bộ | Baseline `d6b135f`, UI.W.1 cho lệnh xóa, UX.3 và môi trường M3 cho sync |
| [Kích thước cửa sổ khi khởi động](../tasks/windows-startup-window-size.md) | Cửa sổ chính mở ở 1120 × 720 DIP, giới hạn theo vùng làm việc | WinUI `AppWindow` và DPI của cửa sổ |
| [Ghi nhớ kích thước cửa sổ Notes](../tasks/windows-remember-resized-window.md) | Lưu hai chiều khi đổi kích thước và dùng lại ở lần mở sau | Kích thước mặc định và thư mục dữ liệu cục bộ |
| [UI.W.2 · Màn hình khóa WinUI](../tasks/windows-mockup-lock-screen.md) | Màn hình khóa theo ảnh, Hello chính và mật khẩu dự phòng | M4-W.2, thiết bị Windows Hello |
| [UI.W.3 · Quick Note WinUI](../tasks/windows-mockup-quick-note.md) | Cửa sổ nổi có checklist, nút tạo, giữ bản nháp đến ACK | Điểm vào Quick Note, SQLCipher và hợp đồng checklist |
| [UI.W.4 · Nghiệm thu mockup Windows](../tasks/windows-mockup-native-verification.md) | Ma trận ảnh, chuột/phím, trợ năng và hồi quy Windows | UI.2, UI.W.1–UI.W.3, bản ứng viên và các môi trường nghiệm thu |

Có thể làm đối chiếu shell/theme, màn hình khóa và Quick Note song song với việc chốt quy tắc xóa. Ma trận cuối chạy trên một bản ứng viên sau khi các task triển khai đạt tiêu chí.

## Trạng thái và tiến độ

Cập nhật 02/12/2026 · **Đang thực hiện** · **2/5 task đạt đủ tiêu chí**. UI.W.1 và UI.2 đã hoàn thành.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| UI.W.1 | Hoàn thành | Đã thử xóa và hủy trên WinUI, rollback SQLite, tương thích v1, replay v7 và hội tụ sau chỉnh sửa offline. | Đưa ca xóa vào ma trận UI.W.4. |
| UI.2 | Hoàn thành | Đã đối chiếu hai theme, kiểm tra menu thư mục và Cài đặt. M2 đạt 12/12, M3 HTTP đạt 7/7 và M4 đạt 11/11. | Đưa bằng chứng vào ma trận UI.W.4. |
| UI.W.2 | Chưa bắt đầu | Luồng mật khẩu đã qua M4 Debug. | Rà phân cấp hai nút và thử Hello trên thiết bị đã cấu hình. |
| UI.W.3 | Chưa bắt đầu | Cửa sổ nổi lưu văn bản, hiện chạy lưu khi đã đóng cửa sổ. | Thêm checklist và nút tạo, giữ bản nháp đến khi nhận ACK. |
| UI.W.4 | Chưa bắt đầu | Có baseline hồi quy Windows và ảnh một phần. | Chuẩn bị fixture và thu đủ ảnh, kết quả thao tác trên build ứng viên. |
