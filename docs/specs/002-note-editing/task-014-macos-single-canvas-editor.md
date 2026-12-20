# MAC.TK1.2 — Tích hợp canvas chính trên macOS

[Kế hoạch triển khai](plan.md#tích-hợp-canvas-textkit-1-vào-editor-macos)

## Phạm vi và phụ thuộc

Editor thư viện macOS, Rust/UniFFI và [prototype MAC.TK1.1](task-013-macos-textkit1-single-canvas-prototype.md).

## Tiêu chí nghiệm thu

- [x] Một vùng nhập trong thư viện cho văn bản, checklist, bảng, ảnh và liên kết.
- [x] Sửa ô bảng, vùng chọn xuyên khối, xóa và hoàn tác qua đường lưu của thư viện.
- [x] Build arm64, kiểm chứng desktop/prototype và dùng kho riêng thử editor chính.

## Kết quả ngày 30/11/2026

- Build Debug arm64 đạt trên macOS 27.2.1. `--verify-desktop fixtures/m1/pixel.png` đạt sáu nhóm kiểm chứng, gồm editor thư viện, lưu và mở lại, SQLCipher, tìm kiếm, import/export và Locked Notes. `--verify-textkit1-prototype` đạt ba nhóm. Rust workspace đạt 43 ca, ba ca bỏ qua theo cấu hình.
- Ca editor thư viện dùng cùng `LibraryModel` và `NSTextView` như bản app. Kiểm tra hai cột cùng hàng, sửa ô qua marked text, ảnh và liên kết trong cùng attributed string, xóa xuyên tất cả khối, undo/redo và phục hồi vùng chọn. Rust có ca xóa bảng duy nhất để lại đoạn có thể gõ và undo trả lại bảng.
- Trên giao diện với kho riêng đã tạo ghi chú, chèn bảng từ menu, sửa ô tiếng Việt và emoji, kéo chọn từ đoạn trước bảng sang đoạn sau, nhấn Backspace và ⌘Z. Kiểm chứng tạo ghi chú liên tiếp nhận focus đúng, gợi ý liên kết đóng sau khi chèn và bấm thẻ mở được ghi chú đích.
- Telex hệ thống, VoiceOver và hiệu năng trên ghi chú dài được theo dõi ở TD-025. Bộ AppKit kiểm tra composition bằng marked-text API.

[Đặc tả · AC-14](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
