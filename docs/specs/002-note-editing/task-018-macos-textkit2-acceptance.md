# MAC.TK2.4 — Nghiệm thu hành vi, trợ năng và hiệu năng

[Kế hoạch triển khai](plan.md#chuyển-editor-macos-sang-textkit-2)

## Phạm vi

Chạy kiểm chứng tự động, thao tác native và đo Release trên macOS 14 và bản macOS dùng để nghiệm thu. Dùng kho thử riêng và chạy lại ca canvas trong spec, ca desktop cũ cùng ca dành cho TextKit 2.

## Phụ thuộc

[MAC.TK2.3](task-017-macos-textkit2-production-canvas.md), baseline MAC.TK2.1 và [TD-025](../../technical-debt.md#active-technical-debt).

## Tiêu chí nghiệm thu

- [ ] `--verify-desktop`, `--verify-long-note` và `cargo test --workspace --locked --features notes-ffi/c-editor` đạt. Bộ desktop chạy qua editor ứng viên và thất bại nếu phát hiện chuyển engine.
- [ ] Xác minh commit/hủy Telex thật trong đoạn và ô, emoji, patch khi soạn, undo/redo, chọn và xóa xuyên bảng/ảnh/liên kết, focus sau menu bảng, dán ảnh và lưu mở lại. Ghi lời đọc và rotor VoiceOver khi điều hướng ô, checklist và liên kết.
- [ ] Báo cáo p50/p95 cùng số mẫu trên fixture 132.888 byte, 2.000 block, có cả cuộn và chỉnh cấu trúc. So sánh theo cùng cách đo với baseline, điều tra và xử lý hồi quy lặp lại trước khi đổi mặc định.

## Tiến độ

03/12/2026 · **Đang thực hiện**. Release arm64 trên macOS 27.2.1, Xcode 27.2 đạt `--verify-desktop`, `--verify-textkit2-table` và `--verify-long-note`. Hai ca native Telex bằng phím thật và VoiceOver vẫn cần xác nhận. Runtime macOS 14 còn chờ, bao gồm cảnh báo thư viện chuẩn Rust nhắm macOS 27.0 (TD-035).

Ghi chú dài 132.888 byte UTF-8, 2.000 block trên cùng máy Apple M1 Pro với baseline. Mỗi thao tác có 40 mẫu sau 5 lần làm nóng. Đơn vị ms.

| Thao tác | Từ input đến projection p50 / p95 | Bố trí phần còn lại p50 / p95 | Vẽ viewport p50 / p95 |
| --- | ---: | ---: | ---: |
| Sửa đoạn | 14,71 / 16,67 | 2,16 / 2,47 | 2,18 / 2,51 |
| Sửa ô bảng | 30,03 / 32,81 | 96,96 / 100,20 | 7,81 / 8,56 |
| Thêm hàng | 29,29 / 32,25 | 96,80 / 101,05 | 7,71 / 8,38 |
| Commit marked text trong ô | 32,01 / 33,61 | 99,48 / 103,53 | 7,93 / 8,75 |

Một mẫu mở ghi chú mất 58,35 ms tới projection và 75,98 ms tới lần vẽ bitmap đầu. Sau đó còn 93,60 ms khi ép bố trí toàn tài liệu. Phép đo không dùng thời điểm compositor đưa frame lên màn hình. Phần bố trí còn lại khi sửa bảng chậm hơn baseline TextKit 1 và đang theo dõi ở TD-034. [Baseline](task-016-macos-textkit2-baseline.md) · [Nợ kỹ thuật](../../technical-debt.md#active-technical-debt)

[Đặc tả · AC-18](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
