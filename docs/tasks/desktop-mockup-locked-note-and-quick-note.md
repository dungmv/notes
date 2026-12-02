# UI.3 · Ghi chú khóa và Quick Note

[Kế hoạch hoàn thiện giao diện desktop](../plans/20261202154010-desktop-mockup-parity.md)

Các task Windows ghi rõ chênh lệch và điều kiện nghiệm thu của từng trạng thái. [UI.W.2 · Màn hình khóa](./windows-mockup-lock-screen.md) · [UI.W.3 · Quick Note](./windows-mockup-quick-note.md)

## Phạm vi

Hoàn thiện màn hình ghi chú khóa và cửa sổ Quick Note native trên macOS và Windows theo hai mockup trạng thái. Dùng đường lưu cục bộ hiện hành để ghi chú xuất hiện trong thư viện.

## Phụ thuộc

[Trạng thái macOS](../ui-ux/README.md#23-các-trạng-thái-quan-trọng--locked-note-cửa-sổ-hẹp--quick-note) · [Trạng thái Windows](../ui-ux/README.md#33-các-trạng-thái-quan-trọng--windows-hello-cửa-sổ-hẹp-814px--quick-note) · [Locked Notes Windows](./m4-windows-2-locked-notes-ui-windows-hello.md) · [Desktop macOS](./macos-desktop-features.md)

## Tiêu chí nghiệm thu

- [ ] Mở ghi chú khóa cho thấy màn hình khóa trong vùng editor, có tiêu đề và gợi ý mật khẩu nếu có trên macOS. Dùng được Touch ID hoặc Windows Hello khi đã cấu hình. Mật khẩu vẫn mở được khi sinh trắc học không khả dụng hoặc người dùng hủy.
- [ ] Thử khóa lại, mở lại app, tìm kiếm và chuyển ghi chú. Danh sách ẩn preview, vùng editor chỉ hiện nội dung sau khi mở khóa thành công.
- [ ] macOS mở Quick Note nổi bằng **⌘⇧N** trong app và **⌃⌥N** toàn cục khi app đang chạy. Cửa sổ hỗ trợ checklist và tag. Windows mở bằng **Win+Alt+N**, có checklist tương tác và nút tạo ghi chú.
- [ ] Quick Note lưu vào cùng kho SQLCipher. Sau xác nhận lưu, mở lại từ Hộp thư và kiểm tra nội dung, trạng thái checklist và tag trên macOS. Thử một lượt lỗi ghi để xác nhận nội dung vẫn có thể lưu lại.

## Tiến độ ngày 02/12/2026

**Chưa bắt đầu.** macOS hiện tạo Quick Note trong thư viện (TD-024). Windows đã có cửa sổ nổi và đường lưu văn bản. Kiểm tra Touch ID trên thiết bị thật còn theo dõi tại TD-023. [Sổ nợ kỹ thuật](../technical-debt.md#active-technical-debt)
