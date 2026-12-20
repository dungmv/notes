# 3. Chiến lược Kiến trúc Editor Đa nền tảng

[Kiến trúc hệ thống](README.md) · [Đặc tả và nghiệm thu](../specs/002-note-editing/spec.md)

## Đo và cập nhật gia tăng

**P1 dự kiến.** Giữ TextKit và Rich Edit. Tách phản hồi nhập native khỏi hàng đợi lưu tuần tự theo revision. Áp patch cho vùng bị đổi, bảo toàn selection, undo và composition. Khi revision lệch, đối soát phần chưa lưu trước khi dựng lại vùng bị ảnh hưởng. Dùng [hợp đồng lưu](storage.md#lưu-thay-đổi-gia-tăng) và [đo FFI](rust-ffi.md#chi-phí-ffi).

Đo từ input tới frame đầu có ký tự, từ thao tác tới ACK bền vững và từ chọn ghi chú tới khi gõ được. Mốc thử nghiệm p95 là 16 ms cho phản hồi (xấp xỉ một frame 60 Hz), 100 ms cho ACK và mở ghi chú thường. [M2](../specs/004-offline-saving-and-recovery/m2-windows-acceptance.md) dùng điểm đo khác, cần đo lại trước khi so sánh.

**Quyết định kiến trúc** — Chọn phương án A, dùng bộ máy soạn thảo native của từng nền tảng. Các client dùng chung mô hình tài liệu và hợp đồng `EditorOp`/patch qua Rust.

## Bộ máy soạn thảo theo nền tảng

- **macOS** dùng một `NSTextView` TextKit 2 cho toàn bộ ghi chú, đặt trong `NSScrollView` và bọc bằng `NSViewRepresentable` cho SwiftUI. Lớp tích hợp ánh xạ vị trí con trỏ và vùng chọn trong `NSTextView` về ID block hoặc tọa độ ô bảng. Rust giữ mô hình block và tiếp nhận các thao tác chỉnh sửa. [Editor Simplenote macOS](https://github.com/Automattic/simplenote-macos/blob/d1d7d59863ccb6cc32c5f15ff19645f56c5b5d83/Simplenote/NoteEditorViewController.m#L71-L84)
- **Windows** dùng bộ máy Rich Edit native, với `RichEditBox` (WinUI 3) là điểm xuất phát. Một tài liệu soạn thảo quản lý toàn bộ ghi chú theo [§2.3](../specs/002-note-editing/spec.md#canvas-soạn-thảo-liền-mạch-single-canvas-editing).
- **Rust Core** giữ trạng thái CRDT và cung cấp API diff/patch gia tăng cho các client.

- **Cấu trúc dữ liệu không đổi**: canvas chỉ là lớp trình bày; mô hình block và hợp đồng thao tác CRDT (`replace`, split/merge, `paragraph_style`, `toggle`) giữ nguyên.

## Hợp đồng và nghiệm thu chung

- Mọi API giữa editor và `notes-crdt` quy định rõ hệ quy chiếu offset. Swift `NSString` và C# `string` dùng đơn vị UTF-16. Rust và GTK4 dùng offset byte UTF-8. `notes-ffi` cung cấp hàm chuyển đổi để giữ đúng vị trí con trỏ với tiếng Việt và emoji.

Editor thư viện macOS dùng `NSTextLayoutManager`. Bảng căn cột trong một tài liệu và dùng `NSTextLayoutFragment` vẽ viền. Ảnh dùng `NSTextAttachment` với hình học TextKit 2. Liên kết ghi chú dùng hyperlink có nhãn văn bản và lưu thành block. [Kế hoạch chuyển đổi](../specs/002-note-editing/plan.md#chuyển-editor-macos-sang-textkit-2)

## Hiện trạng triển khai canvas phân khúc

Bản Windows hiện dùng một vùng nhập cho mỗi nhóm đoạn văn và checklist liền nhau. Ảnh, bảng và thẻ liên kết tách các nhóm. Các ca xuyên khối trong [§2.3](../specs/002-note-editing/spec.md#canvas-soạn-thảo-liền-mạch-single-canvas-editing) là tiêu chí nghiệm thu của việc chuyển Windows sang một vùng nhập trên mỗi ghi chú. [M4-W.9 trên Windows](../specs/002-note-editing/plan.md#editor-canvas-liền-mạch--windows-m4-w9)
