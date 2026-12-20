# MAC.3 — Đóng gói và nghiệm thu

[Kế hoạch Notes Desktop trên macOS](plan.md#notes-desktop-trên-macos)

## Phạm vi

Build release, đóng gói DMG, hướng dẫn cài và kiểm thử dữ liệu dùng chung.

## Phụ thuộc

MAC.1, MAC.2 và máy Apple Silicon cho ma trận phát hành.

## Tiêu chí nghiệm thu

- [x] Tạo DMG chứa `Notes.app` và liên kết `Applications`. Kiểm tra checksum, mount chỉ đọc và xác minh chữ ký ad hoc của app.
- [x] Xác nhận XCFramework và app chỉ có arm64. Xác nhận deployment target 14.0.
- [x] Khởi chạy bản chép từ DMG trên Apple Silicon và chạy bộ kiểm tra tích hợp.
- [ ] Chạy trên macOS 14, nghiệm thu phím tắt, VoiceOver và nâng cấp app với danh tính ký ổn định.


## Kết quả ngày 30/11/2026

- Bản cài `target/macos-release/Notes-arm64.dmg` (21 MB). SHA-256 `0834402bfc41a871875e155a960610c0ff30bc5ffa3eefc1fc0815bdd3208a87`.
- Xác minh thư viện Rust trong XCFramework và executable trong DMG đều chỉ có arm64. Deployment target là macOS 14.0.
- App chép từ DMG qua kiểm tra chữ ký ad hoc và toàn bộ ca `--verify-desktop fixtures/m1/pixel.png` trên macOS 27.2.1 Apple Silicon.

[Đặc tả · AC-04](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
