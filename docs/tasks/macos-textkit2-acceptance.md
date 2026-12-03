# MAC.TK2.4 — Nghiệm thu hành vi, trợ năng và hiệu năng

[Kế hoạch triển khai](../plans/20261203083729-macos-textkit2-migration.md)

## Phạm vi

Chạy kiểm chứng tự động, thao tác native và đo Release trên macOS 14 và bản macOS dùng để nghiệm thu. Dùng kho thử riêng và chạy lại ca canvas trong spec, ca desktop cũ cùng ca dành cho TextKit 2.

## Phụ thuộc

[MAC.TK2.3](./macos-textkit2-production-canvas.md), baseline MAC.TK2.1 và [TD-025](../technical-debt.md#active-technical-debt).

## Tiêu chí nghiệm thu

- [ ] `--verify-desktop`, `--verify-long-note` và `cargo test --workspace --locked --features notes-ffi/c-editor` đạt. Bộ desktop chạy qua editor ứng viên và thất bại nếu phát hiện chuyển engine.
- [ ] Xác minh commit/hủy Telex thật trong đoạn và ô, emoji, patch khi soạn, undo/redo, chọn và xóa xuyên bảng/ảnh/liên kết, focus sau menu bảng, dán ảnh và lưu mở lại. Ghi lời đọc và rotor VoiceOver khi điều hướng ô, checklist và liên kết.
- [ ] Báo cáo p50/p95 cùng số mẫu trên fixture 132.888 byte, 2.000 block, có cả cuộn và chỉnh cấu trúc. So sánh theo cùng cách đo với baseline, điều tra và xử lý hồi quy lặp lại trước khi đổi mặc định.

## Tiến độ

03/12/2026 · **Chưa bắt đầu**.
