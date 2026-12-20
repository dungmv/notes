# M0.4 · Dựng prototype editor Windows

**Phụ thuộc** — [M0.2 · Hợp đồng editor Rust và FFI](task-002-rust-editor-ffi.md) và môi trường chạy WinUI 3.

Nối `RichEditBox` với hợp đồng Rust dùng chung. Thử UniFFI C# trước và đánh giá C ABI nếu binding không đáp ứng. Nếu `RichEditBox` hụt ca bắt buộc, thử WebView2 cục bộ trên các ca đó.

## Tiêu chí nghiệm thu

- [x] Chạy bộ ca chung trên Windows, ghi rõ phiên bản OS, adapter, binding và kết quả từng ca.
- [x] Lưu số đo độ trễ gõ, áp patch và bằng chứng chạy cho phương án được chọn. Ghi rõ các ca chưa chạy nếu còn thiếu môi trường.

Windows M0.4 đạt với WinUI `RichEditBox` và C ABI. Đã chạy replay, Unicode, checklist, bảng, undo/redo và composition, commit/hủy với Vietnamese Telex tích hợp. [Kết quả từng ca và số đo](m0-editor-prototype-results.md)

[Kế hoạch M0](plan.md#bộ-ca-nghiệm-thu)

[Đặc tả · AC-04](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
