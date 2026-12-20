# MAC.1 — Client offline và editor

[Kế hoạch Notes Desktop trên macOS](../007-installation-and-updates/plan.md#notes-desktop-trên-macos)

## Phạm vi

Nối Rust qua UniFFI, giao diện ba cột, tìm tiếng Việt và editor AppKit với ảnh, checklist và liên kết.

## Phụ thuộc

Rust core M1–M4 và client prototype.

## Tiêu chí nghiệm thu

- [x] Tạo, sửa, di chuyển, xóa, khôi phục, tìm và mở lại ghi chú cùng ảnh đã lưu. Editor giữ UTF-16, định dạng và undo/redo.


## Kết quả ngày 30/11/2026

- Giao diện AppKit tạo ghi chú có hai đoạn và checklist, lưu Unicode và tìm **tieng viet** ra ghi chú **Tiếng Việt**.
- Bản Release mở dữ liệu thử schema 1 từ công cụ fixture desktop chung. Cây trợ năng hiển thị ảnh, bảng, hai checklist, link theo tiêu đề và link có nhãn riêng. Đã sửa ô **Một** thành **Hai 😀** trong giao diện.
- Chế độ `--verify-desktop fixtures/m1/pixel.png` của app kiểm chứng tách và ghép đoạn UTF-16, undo, ảnh mở lại đúng byte, di chuyển, ghim, xóa, khôi phục và SQLCipher migration giữ tag.
- Chạy `cargo test --workspace --locked --features notes-ffi/c-editor` trên Apple Silicon. 42 ca đạt, 3 ca bỏ qua theo cấu hình bộ test, gồm benchmark, helper tiến trình và test backend live.

[Ca nghiệm thu mở rộng và nợ kỹ thuật](../../technical-debt.md)

[Đặc tả · AC-09](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
