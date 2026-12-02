# UI.1 · Thư viện và cửa sổ hẹp macOS

[Kế hoạch hoàn thiện giao diện desktop](../plans/20261202154010-desktop-mockup-parity.md)

## Phạm vi

Hoàn thiện bố cục SwiftUI/AppKit ở hai theme. Tổ chức lại sidebar, danh sách, Unified Toolbar và chuyển bố cục ở cửa sổ hẹp. Tái dùng TextKit 1 và các lệnh soạn thảo đã có.

## Phụ thuộc

[Mockup macOS](../ui-ux/README.md#2-mockup-macos-swiftui--appkit--textkit-1) · [LibraryView.swift](../../clients/macos/Notes/LibraryView.swift) · [UX.3](./desktop-ux-3-editor-and-toolbar.md)

## Tiêu chí nghiệm thu

- [ ] Sidebar Vibrancy có nhóm **Thư mục** chứa Tất cả ghi chú, Hộp thư, Đã xóa, thư mục người dùng và Smart Folder, với **Tags** ngay dưới. Menu ngữ cảnh cho phép tạo thư mục, tạo thư mục con, tạo Smart Folder, đổi tên và xóa ở ngữ cảnh hợp lệ.
- [ ] Danh sách một cột có nhóm ghim và theo thời gian, tiêu đề một dòng, preview 1–2 dòng, biểu tượng ghim/khóa cùng hàng và màu nhấn ở hàng đang chọn. Tìm kiếm và xóa truy vấn truy cập được ở đầu cột, kể cả khi danh sách trống.
- [ ] Unified Toolbar tách nhóm soạn thảo và nhóm tiện ích theo mockup. Canvas giữ chiều rộng tối đa 860 pt và đệm ngang 24 pt theo đặc tả thiết kế, có chỉ báo lưu/đồng bộ ở đáy. Đối chiếu Vibrancy, màu nhấn vàng, Title, checklist tròn và bảng ở hai theme.
- [ ] Ở khoảng 820 px, hiển thị danh sách và editor, mở lại được sidebar và vẫn truy cập các lệnh chính. Đổi kích thước qua ngưỡng hẹp giữ ghi chú đang mở, văn bản truy vấn và vùng chọn editor khi đang soạn.

## Tiến độ ngày 02/12/2026

**Chưa bắt đầu.** Mã nguồn đã có tìm kiếm cố định, dấu ghim/khóa và canvas TextKit 1. Sidebar còn nhóm Thư viện, Thư mục, Smart Folders riêng và menu quản lý ở đáy.
