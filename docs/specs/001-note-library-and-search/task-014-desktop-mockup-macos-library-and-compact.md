# UI.1 · Thư viện và cửa sổ hẹp macOS

[Kế hoạch hoàn thiện giao diện desktop](plan.md#hoàn-thiện-giao-diện-desktop-theo-mockup)

## Phạm vi

Hoàn thiện bố cục SwiftUI/AppKit ở hai theme. Tổ chức lại sidebar, danh sách, Unified Toolbar và chuyển bố cục ở cửa sổ hẹp. Tái dùng canvas TextKit 2 và các lệnh soạn thảo đã có.

## Phụ thuộc

[Mockup macOS](../../ui-ux/README.md#2-mockup-macos-swiftui--appkit--textkit-2) · [LibraryView.swift](../../../clients/macos/Notes/LibraryView.swift) · [UX.3](../002-note-editing/task-024-editor-and-toolbar.md)

## Tiêu chí nghiệm thu

- [ ] Sidebar Vibrancy có nhóm **Thư mục** chứa Tất cả ghi chú, Hộp thư, Đã xóa, thư mục người dùng và Smart Folder, với **Tags** ngay dưới. Menu ngữ cảnh cho phép tạo thư mục, tạo thư mục con, tạo Smart Folder, đổi tên và xóa ở ngữ cảnh hợp lệ.
- [ ] Danh sách một cột có nhóm ghim và theo thời gian, tiêu đề một dòng, preview 1–2 dòng, biểu tượng ghim/khóa cùng hàng và nền vàng sáng ở ghi chú đang chọn theo từng theme. Tìm kiếm và xóa truy vấn truy cập được trên thanh tiêu đề, kể cả khi danh sách trống.
- [ ] Unified Toolbar tách nhóm soạn thảo và nhóm tiện ích theo mockup, đặt nút Ghi chú mới ở đầu nhóm lệnh phía trên canvas. Canvas giữ chiều rộng tối đa 860 pt và đệm ngang 24 pt theo đặc tả thiết kế, có chỉ báo lưu/đồng bộ ở đáy. Đối chiếu Vibrancy, màu nhấn vàng, Title, checklist tròn và bảng ở hai theme.
- [ ] Ở khoảng 820 px, hiển thị danh sách và editor, mở lại được sidebar và vẫn truy cập các lệnh chính. Đổi kích thước qua ngưỡng hẹp giữ ghi chú đang mở, văn bản truy vấn và vùng chọn editor khi đang soạn.

## Tiến độ ngày 03/12/2026

**Đang thực hiện.** Sidebar có nhóm Thư mục và Tags, menu theo hàng, xác nhận xóa và chọn lại thư mục cha. Danh sách có nhóm ghim, ngày sửa, màu nhấn vàng và tìm kiếm cố định. Canvas dùng lề 24 pt, vùng văn bản tối đa 860 pt, tag màu nhấn và checklist tròn. Nút Bảng dùng vị trí ô để hiện lệnh thêm và xóa. Sidebar chuyển sang hai cột dưới 900 pt.

- Bản Release arm64 trên macOS 27.2.1 hiển thị ba cột ở 1.100 pt và hai cột ở 757 pt, tỷ lệ 2×. Ghi chú mẫu “Kế hoạch phát hành Notes Desktop”, con trỏ, tag và toàn bộ nút toolbar hiện diện sau khi thu hẹp. Nút Show Sidebar còn trong toolbar. Đã kiểm tra kho trống, thông báo không kết quả và nút xóa truy vấn.
- Đã đối chiếu theme tối với bản thử đặt `darkAqua` riêng trong tiến trình. Menu Bảng hiện Chèn bảng ở đoạn văn, bốn lệnh thêm/xóa khi ở trong ô, và Esc giữ vị trí nhập trong ô.
- `--verify-desktop` đạt với Title, checklist, thêm/xóa hàng và cột, chọn ô còn lại sau xóa, undo/redo và mở lại từ SQLCipher.
- Nghiệm thu còn lại gồm lưu bộ ảnh, thao tác bàn phím ở menu thư mục, lọc tag và các ca đổi kích thước với vùng chọn có nội dung. Theo dõi ở [UI.4](task-024-desktop-mockup-native-acceptance.md) và [TD-036](../../technical-debt.md#active-technical-debt).
- Đã áp dụng [mockup thanh tiêu đề và màu chọn](task-016-macos-mockup-titlebar-selection.md) vào ứng dụng. [Task triển khai](task-017-macos-titlebar-selection-native.md) ghi kết quả kiểm tra ở 1.100 pt và 750 pt trong cả hai theme.

[Đặc tả · AC-14](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
