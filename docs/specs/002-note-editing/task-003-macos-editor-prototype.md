# M0.3 · Dựng prototype editor macOS

**Phụ thuộc** — [M0.2 · Hợp đồng editor Rust và FFI](task-002-rust-editor-ffi.md).

Bọc `NSTextView` trong SwiftUI, kết nối với Rust qua UniFFI và áp patch gia tăng. Xác minh TextKit 2 đang hoạt động trong các luồng thử.

## Tiêu chí nghiệm thu

- [ ] Chạy bộ ca chung trên macOS, gồm IME tiếng Việt, emoji, vùng chọn, undo/redo, checklist và bảng cơ bản.
- [ ] Lưu kết quả từng ca, cấu hình máy, phiên bản macOS và số đo độ trễ gõ, áp patch.

Đã thêm [adapter SwiftUI/AppKit](../../../clients/macos/Notes/EditorPrototype.swift) và sinh bindings. Cần máy macOS với Xcode và Telex để build và chạy [bộ ca native](../../../fixtures/m0/README.md).

[Kế hoạch M0](plan.md#bộ-ca-nghiệm-thu)

[Đặc tả · AC-03](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
