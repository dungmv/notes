# UI.3 · Ghi chú khóa và Quick Note

[Kế hoạch hoàn thiện giao diện desktop](../001-note-library-and-search/plan.md#hoàn-thiện-giao-diện-desktop-theo-mockup)

Các task Windows ghi rõ chênh lệch và điều kiện nghiệm thu của từng trạng thái. [UI.W.2 · Màn hình khóa](task-002-windows-mockup-lock-screen.md) · [UI.W.3 · Quick Note](../001-note-library-and-search/task-010-windows-mockup-quick-note.md)

## Phạm vi

Hoàn thiện màn hình ghi chú khóa và cửa sổ Quick Note native trên macOS và Windows theo hai mockup trạng thái. Dùng đường lưu cục bộ hiện hành để ghi chú xuất hiện trong thư viện.

## Phụ thuộc

[Trạng thái macOS](../../ui-ux/README.md#23-các-trạng-thái-quan-trọng--locked-note-cửa-sổ-hẹp--quick-note) · [Trạng thái Windows](../../ui-ux/README.md#33-các-trạng-thái-quan-trọng--windows-hello-cửa-sổ-hẹp-814px--quick-note) · [Locked Notes Windows](task-004-locked-notes-ui-windows-hello.md) · [Desktop macOS](../006-device-sync/task-008-macos-desktop-features.md)

## Tiêu chí nghiệm thu

- [ ] Mở ghi chú khóa cho thấy màn hình khóa trong vùng editor, có tiêu đề và gợi ý mật khẩu nếu có trên macOS. Dùng được Touch ID hoặc Windows Hello khi đã cấu hình. Mật khẩu vẫn mở được khi sinh trắc học không khả dụng hoặc người dùng hủy.
- [ ] Thử khóa lại, mở lại app, tìm kiếm và chuyển ghi chú. Danh sách ẩn preview, vùng editor chỉ hiện nội dung sau khi mở khóa thành công.
- [ ] macOS mở Quick Note nổi bằng **⌘⇧N** trong app và **⌃⌥N** toàn cục khi app đang chạy. Cửa sổ hỗ trợ checklist và tag. Windows mở bằng **Win+Alt+N**, có checklist tương tác và nút tạo ghi chú.
- [ ] Quick Note lưu vào cùng kho SQLCipher. Sau xác nhận lưu, mở lại từ Hộp thư và kiểm tra nội dung, trạng thái checklist và tag trên macOS. Thử một lượt lỗi ghi để xác nhận nội dung vẫn có thể lưu lại.

## Tiến độ ngày 03/12/2026

**Đang thực hiện.** Màn hình khóa macOS có tiêu đề, gợi ý, Touch ID và mật khẩu. Quick Note là cửa sổ nổi với tiêu đề, checklist tương tác và tag. Nút Lưu ghi cả ghi chú trong một giao dịch và chỉ báo Đã lưu sau khi kho xác nhận. Cửa sổ giữ bản nháp khi ẩn hoặc khi lưu thất bại.

- Đã mở cửa sổ nổi bằng **⌘⇧N** trên bản Release. `--verify-desktop` đạt luồng khóa/mật khẩu và ca Quick Note khi kho bận, thử lại tạo đúng một ghi chú trong Hộp thư, giữ ghi chú đang soạn và kiểm tra Title, tag, trạng thái checklist sau khi mở lại SQLCipher.
- Phím **⌃⌥N** khi Notes ở nền, xác nhận Touch ID trên bản ký phát hành và ảnh trạng thái khóa thuộc lượt nghiệm thu native. Tiến độ Windows nằm trong các task UI.W.2 và UI.W.3. [UI.4](../001-note-library-and-search/task-024-desktop-mockup-native-acceptance.md) · [TD-023 và TD-036](../../technical-debt.md#active-technical-debt)

[Đặc tả · AC-01](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
