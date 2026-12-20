# RUN.MACOS — Launcher macOS

Liên quan đến [MAC.TK2.1](../002-note-editing/task-016-macos-textkit2-baseline.md).

## Phạm vi và phụ thuộc

Build Rust/UniFFI bằng `build-macos-core.sh`, build scheme Notes Release cho Apple Silicon bằng Xcode, rồi chuyển tham số cho binary. Mặc định dùng kho phát triển tại `target/macos-dev-data`. Phụ thuộc Rust và Xcode đã cấu hình theo dự án.

## Tiêu chí nghiệm thu

- [x] `scripts/run-macos.sh --help` ghi cách chạy và thư mục dữ liệu mặc định. `--data-directory` thiếu giá trị trả mã 2 trước khi build.
- [x] `scripts/run-macos.sh --verify-desktop fixtures/m1/pixel.png` build Rust core và app, sau đó chạy toàn bộ bộ desktop trên kho fixture.

## Tiến độ

03/12/2026 · **Hoàn thành.** Kiểm tra cú pháp Bash, mã thoát khi thiếu đường dẫn, build Release arm64 và tám nhóm PASS của bộ desktop.

[Đặc tả · AC-05](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
