# 001 · Tổ chức và tìm kiếm ghi chú

Tạo ghi chú nhanh, quản lý thư mục và thẻ, ghim, lọc và tìm kiếm trong thư viện.

[Danh mục](../README.md) · [Kế hoạch](plan.md) · [Tiêu chí nghiệm thu](#tiêu-chí-nghiệm-thu)

## Tiêu chí bổ sung

Áp dụng cho Windows và macOS trên cùng bộ dữ liệu. Các mốc thời gian là mục tiêu đo thử, chưa phải cam kết phát hành. Xem [kế hoạch và cách kiểm tra](plan.md#kế-hoạch-bổ-sung).

### AC-26 — Tìm kiếm tiếng Việt trên kho lớn

**AC-26 — Cho trước** 10.000 ghi chú có tiêu đề và nội dung tiếng Việt. **Khi** tìm có dấu, không dấu hoặc dùng Unicode tổ hợp, **thì** trả đúng tập và thứ tự đã định, không lộ nội dung khóa.

[Thiết kế liên quan](../../architecture/storage.md#đo-tìm-kiếm)

Tìm kiếm không dấu phải trả về ghi chú có dấu tương ứng. Khi tự lưu, danh sách giữ vị trí và lựa chọn của người dùng.

## Bố cục thư viện

Tương tự Apple Notes, ứng dụng sử dụng bố cục 3 cột có thể thu gọn linh hoạt:

1. **Cột 1 — Sidebar (Folders & Tags)**:
   - **System Folders**: All Notes, Quick Notes (tùy chọn), Shared (tương lai), Recently Deleted (30 ngày).
   - **User Folders**: Hỗ trợ kéo-thả sắp xếp, lồng thư mục con, đổi tên, gán icon.
   - **Smart Folders**: Tự động nhóm ghi chú theo điều kiện (ví dụ: `#work AND has:checklist`).
   - **Tag Browser**: Danh sách các `#tag` đang có, hỗ trợ chọn nhiều tag để lọc giao (AND).
2. **Cột 2 — Note List**:
   - Thanh tìm kiếm nhanh (Search bar) hỗ trợ filter chip (`Locked`, `Shared`, `Checklists`, `Attachments`, `#tag`).
   - Nhóm **Pinned** luôn nằm trên cùng, phía dưới phân nhóm theo thời gian (`Today`, `Previous 7 Days`, `Previous 30 Days`, theo tháng/năm).
   - Hiển thị: Tiêu đề (1 dòng), Ngày cập nhật + Snippet (1–2 dòng), Thumbnail nhỏ nếu có ảnh, icon khóa nếu là Locked Note.
   - **List View** là chế độ hiển thị duy nhất trên macOS và Windows. Cả hai dùng cùng bố cục danh sách một cột và cùng cấu trúc hàng, với trạng thái chọn theo giao diện hệ thống. Thanh tìm kiếm và nút xóa truy vấn nằm ở đầu cột, kể cả khi danh sách trống. Cả hai client loại bỏ Gallery View và điều khiển chuyển List/Grid.
3. **Cột 3 — Editor**:
   - Toolbar định dạng gọn gàng: Checklist, Format (`Aa`), Table, Attachment, Link Note, Lock, Share/Export, Pin, Info (số từ, ký tự, ngày tạo/sửa).

## Ghi chú nhanh

- **Quick Note**:
  - Phím tắt toàn cục (`Global Hotkey`) mở cửa sổ ghi chú nổi (Floating Window) từ bất kỳ ứng dụng nào để ghi nhanh.

## Tiêu chí nghiệm thu

Mỗi mã áp dụng cho toàn bộ điều kiện nghiệm thu của task tương ứng.

[Tìm kiếm, thư mục và thẻ](#tìm-kiếm-thư-mục-và-thẻ) · [Danh sách và menu ghi chú](#danh-sách-và-menu-ghi-chú) · [Tạo nhanh và ghi chú mẫu](#tạo-nhanh-và-ghi-chú-mẫu) · [Bố cục và cửa sổ](#bố-cục-và-cửa-sổ) · [Kiểm tra giao diện](#kiểm-tra-giao-diện)

### Tìm kiếm, thư mục và thẻ
- **AC-01** — [M1.3 · Tìm kiếm tiếng Việt trong Rust core](task-001-vietnamese-search.md#tiêu-chí-nghiệm-thu)
- **AC-02** — [M1.4 · UniFFI và giao diện macOS ba cột](task-002-macos-ffi-and-navigation.md#tiêu-chí-nghiệm-thu)
- **AC-03** — [M2.2 · Điều hướng, tổ chức và tìm kiếm trên Windows](task-003-windows-navigation-and-search.md#tiêu-chí-nghiệm-thu)
- **AC-04** — [M4-W.3 · Core bảng đầy đủ, tag inline và Smart Folders](task-004-tables-tags-smart-folders-core.md#tiêu-chí-nghiệm-thu)
- **AC-05** — [UI.W.1 · Xóa thư mục an toàn trên Windows](task-005-windows-mockup-folder-deletion.md#tiêu-chí-nghiệm-thu)

### Danh sách và menu ghi chú
- **AC-06** — [M4-W.10.1 · Danh sách ghi chú một cột](task-006-note-list.md#tiêu-chí-nghiệm-thu)
- **AC-07** — [Ổn định danh sách ghi chú khi tự lưu trên Windows](task-007-windows-stable-note-list-autosave.md#tiêu-chí-nghiệm-thu)
- **AC-08** — [macOS · Menu chuột phải từng ghi chú](task-008-macos-note-context-menu.md#tiêu-chí-nghiệm-thu)
- **AC-09** — [Menu ngữ cảnh từng ghi chú trên Windows](task-009-windows-note-context-menu.md#tiêu-chí-nghiệm-thu)

### Tạo nhanh và ghi chú mẫu
- **AC-10** — [UI.W.3 · Quick Note có checklist trên Windows](task-010-windows-mockup-quick-note.md#tiêu-chí-nghiệm-thu)
- **AC-11** — [M4-W.4 · UI tổ chức: bảng, tag, Smart Folders, Gallery, Quick Note](task-011-organization-ui-gallery-quick-note.md#tiêu-chí-nghiệm-thu)
- **AC-12** — [Ghi chú mẫu Canvas theo mockup Windows Light](task-012-windows-mockup-sample-note.md#tiêu-chí-nghiệm-thu)

### Bố cục và cửa sổ
- **AC-13** — [MAC.UI.1 — Danh sách và nhịp dòng trên macOS](task-013-macos-list-and-editor-density.md#tiêu-chí-nghiệm-thu)
- **AC-14** — [UI.1 · Thư viện và cửa sổ hẹp macOS](task-014-desktop-mockup-macos-library-and-compact.md#tiêu-chí-nghiệm-thu)
- **AC-15** — [UI.2 · Màn hình chính và Cài đặt Windows](task-015-desktop-mockup-windows-shell-and-settings.md#tiêu-chí-nghiệm-thu)
- **AC-16** — [Cập nhật mockup thanh tiêu đề và màu chọn trên macOS](task-016-macos-mockup-titlebar-selection.md#tiêu-chí-nghiệm-thu)
- **AC-17** — [Triển khai thanh tiêu đề và màu chọn macOS](task-017-macos-titlebar-selection-native.md#tiêu-chí-nghiệm-thu)
- **AC-18** — [Ghi nhớ kích thước cửa sổ Notes](task-018-windows-remember-resized-window.md#tiêu-chí-nghiệm-thu)
- **AC-19** — [Cài đặt kích thước cửa sổ khi mở Notes](task-019-windows-startup-window-settings.md#tiêu-chí-nghiệm-thu)
- **AC-20** — [Kích thước cửa sổ Notes khi khởi động](task-020-windows-startup-window-size.md#tiêu-chí-nghiệm-thu)

### Kiểm tra giao diện
- **AC-21** — [UX.1 · Khảo sát và thiết kế desktop](task-021-baseline-and-design.md#tiêu-chí-nghiệm-thu)
- **AC-22** — [UX.5 · Nghiệm thu thanh công cụ và canvas](task-022-acceptance.md#tiêu-chí-nghiệm-thu)
- **AC-23** — [Làm gọn giao diện Notes trên Windows](task-023-windows-notes-ui-polish.md#tiêu-chí-nghiệm-thu)
- **AC-24** — [UI.4 · Nghiệm thu giao diện native](task-024-desktop-mockup-native-acceptance.md#tiêu-chí-nghiệm-thu)
- **AC-25** — [UI.W.4 · Nghiệm thu toàn bộ mockup WinUI](task-025-windows-mockup-native-verification.md#tiêu-chí-nghiệm-thu)
