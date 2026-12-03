# Chuyển editor macOS sang TextKit 2

## Mục tiêu và phạm vi

Chuyển editor thư viện macOS sang TextKit 2 cho mọi ghi chú, kể cả ghi chú có bảng. Duy trì một `NSTextView` cho toàn bộ ghi chú, chọn và chỉnh sửa xuyên khối, mức hỗ trợ macOS 14 trở lên, định dạng kho và hợp đồng Swift/UniFFI với Rust. Phạm vi triển khai tập trung vào AppKit và bộ kiểm chứng macOS.

## Đầu vào

- Commit khảo sát `66ab3d7`. Luồng mặc định đi từ [NotesApp](../../clients/macos/Notes/NotesApp.swift#L49) qua [LibraryView](../../clients/macos/Notes/LibraryView.swift#L231) đến [factory NoteCanvas](../../clients/macos/Notes/NoteCanvas.swift#L793) với `usingTextLayoutManager: false`. [Bộ desktop](../../clients/macos/Notes/DesktopVerification.swift#L245) xác nhận engine trên chính factory đó. [Prototype TextKit 2](../../clients/macos/Notes/EditorPrototype.swift#L443) chạy qua cờ `--editor-prototype`.
- [Projection hiện tại](../../clients/macos/Notes/NoteCanvas.swift#L43) dùng `NSTextTable` cho ô, API glyph khi vẽ ô đang nhập và `NSTextAttachmentCell` để định cỡ ảnh. AppKit ghi nhận `NSTextTable` và truy cập `layoutManager` trên text view hoặc container có thể kích hoạt compatibility mode. Theo dõi bằng thông báo chuyển chế độ và `textLayoutManager`. [Tài liệu NSTextView](https://developer.apple.com/documentation/appkit/nstextview) · [WWDC22](https://developer.apple.com/videos/play/wwdc2022/10090/)
- Tái sử dụng [spec canvas](../specs/03-features-and-editor.md#23-canvas-soạn-thảo-liền-mạch-single-canvas-editing), [ca M1.5](../tasks/m1-5-macos-rich-text-and-checklists.md), [ca hiệu năng M2.7](../tasks/m2-7-desktop-performance-and-acceptance.md) và [baseline TextKit 1](../tasks/macos-single-canvas-acceptance.md). Baseline lịch sử p95 sửa/lưu đoạn thường là 13,67 ms ở lượt lặp, với 40 mẫu trên fixture 2.000 block. Cần đo lại hai engine cùng máy và cùng mốc trước khi quyết định chuyển mặc định.

## Đầu ra và tiêu chí nghiệm thu

- [ ] **Canvas TextKit 2.** Luồng thư viện mặc định giữ `textLayoutManager` từ khi mở ghi chú đến sau khi sửa, cuộn, dán ảnh và thao tác bảng. Bộ kiểm chứng báo lỗi nếu có thông báo chuyển sang TextKit 1.
- [ ] **Bảng có thể chỉnh sửa.** Cùng vùng chọn đi từ đoạn văn vào ô và qua bảng. Sửa ô, thêm hàng/cột, xóa xuyên khối, undo/redo và mở lại giữ đúng dữ liệu và vị trí. Có bằng chứng trên macOS 14 và bản macOS dùng để nghiệm thu.
- [ ] **Hồi quy và dữ liệu.** Bộ desktop và Rust đạt. Có biên bản Telex thực, VoiceOver, kho tạo từ bản TextKit 1 và bản quay lại dùng cùng định dạng kho.
- [ ] **Hiệu năng và tài liệu phát hành.** Có số đo so sánh tái lập trên ghi chú dài, kết quả xử lý hồi quy, tài liệu cập nhật và quy trình quay lại bản trước đã kiểm tra.

## Task triển khai

| Task | Kết quả cần giao | Phụ thuộc |
| --- | --- | --- |
| [MAC.TK2.1](../tasks/macos-textkit2-baseline.md) | Baseline Release và phép phát hiện chuyển chế độ | Mã nguồn và fixture hiện tại |
| [MAC.TK2.2](../tasks/macos-textkit2-editable-tables.md) | Phương án bảng đạt trên các bản macOS mục tiêu | MAC.TK2.1 |
| [MAC.TK2.3](../tasks/macos-textkit2-production-canvas.md) | Ứng viên TextKit 2 tích hợp vào editor thư viện | MAC.TK2.1, MAC.TK2.2 |
| [MAC.TK2.4](../tasks/macos-textkit2-acceptance.md) | Biên bản tự động, native, trợ năng và hiệu năng | MAC.TK2.3 |
| [MAC.TK2.5](../tasks/macos-textkit2-cutover.md) | TextKit 2 mặc định và bằng chứng quay lại bản trước | MAC.TK2.4 |

## Trạng thái và tiến độ

Cập nhật 03/12/2026. **Đang thực hiện.** Đã chốt baseline TextKit 1. Theo yêu cầu ngày 03/12/2026, editor thư viện đã dùng TextKit 2 mặc định và mã thực thi TextKit 1 đã được gỡ. Các ca tự động Release đạt trên macOS 27.2.1. Nghiệm thu macOS 14, Telex bằng bàn phím thật, VoiceOver và kiểm tra bản phát hành cũ với đầy đủ dữ liệu vẫn đang mở. Vòng dữ liệu hai chiều cho Title và bảng đã đạt. Hoàn thành **2/5** task.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| [MAC.TK2.1](../tasks/macos-textkit2-baseline.md) | Hoàn thành | Bộ desktop đạt tám nhóm. Có baseline cho bốn luồng sửa và mốc vẽ vùng nhìn đầu tiên. | Dùng lại baseline và bộ phát hiện trong MAC.TK2.2–MAC.TK2.4 |
| [MAC.TK2.2](../tasks/macos-textkit2-editable-tables.md) | Bị chặn | Bảng dùng fragment đạt trên macOS 27.2.1. Thiếu runtime macOS 14 và ca Telex thật. | Chạy prototype và nghiệm thu native trên macOS 14 trước khi chốt adapter |
| [MAC.TK2.3](../tasks/macos-textkit2-production-canvas.md) | Hoàn thành | Canvas mặc định, kiểm chứng Release và vòng dữ liệu SQLCipher với canvas cũ đạt trên 27.2.1. | Theo dõi native macOS 14 và hiệu năng ở MAC.TK2.4 |
| [MAC.TK2.4](../tasks/macos-textkit2-acceptance.md) | Đang thực hiện | Đã chạy hồi quy và phép đo Release trên 27.2.1. | Đối chiếu hiệu năng và hoàn tất ma trận native |
| [MAC.TK2.5](../tasks/macos-textkit2-cutover.md) | Đang thực hiện | Đã đổi mặc định và gỡ mã TextKit 1 theo yêu cầu. | Kiểm tra bản phát hành cũ trên bản sao dữ liệu |
