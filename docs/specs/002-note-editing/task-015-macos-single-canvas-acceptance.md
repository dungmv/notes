# MAC.TK1.3 — Telex, VoiceOver và ghi chú dài

[Kế hoạch triển khai](plan.md#tích-hợp-canvas-textkit-1-vào-editor-macos)

## Phạm vi và phụ thuộc

Editor thư viện TextKit 1 và [MAC.TK1.2](task-014-macos-single-canvas-editor.md). Dùng kho dữ liệu thử riêng, bộ gõ Vietnamese Telex và VoiceOver của macOS. Fixture hiệu năng kết hợp khoảng 130 KB văn bản tiếng Việt và emoji trong nhiều block, theo kích thước fixture M2.

## Tiêu chí nghiệm thu

- [x] Đo riêng thời gian vào editor, sửa/lưu và bố trí văn bản trên ghi chú dài. Báo cáo p50, p95 và số mẫu trước và sau sửa.
- [x] Chạy lại bộ desktop và ghi kết quả, lỗi đã sửa cùng phần kiểm chứng còn lại.
- [x] Xác nhận Telex vật lý trong đoạn văn và mở lại ghi chú. Kiểm tra marked text cạnh emoji, lưu và undo trong ô qua API AppKit.
- [x] Khi VoiceOver bật, tạo ghi chú nhận focus trong một vùng nhập và chuyển trạng thái checklist bằng bàn phím. Cây trợ năng của bản Release hiển thị tên liên kết thật.
- [ ] Quan sát kết quả Telex vật lý trong ô bảng và xác nhận lời đọc của VoiceOver khi điều hướng qua ô bảng và checklist.

## Kết quả ngày 30/11/2026

### Telex và VoiceOver

- `TISCopyCurrentKeyboardInputSource` xác nhận bộ gõ `VietnameseSimpleTelex`. Công cụ gửi từng phím đưa ra chuỗi thô `tieengs vieetj` trên cả Notes và TextEdit. Người dùng ghi nhận `tiếng việt` khi dùng bàn phím thật. Đã mở lại trên Notes và thấy chữ có dấu lưu trong đoạn văn. Với lượt thử trong ô bảng, người dùng trả lời `tiếng việt`, nhưng giao diện và kho khi mở lại vẫn cho thấy ô chỉ có emoji. Cần quan sát bàn phím thật ghi vào đúng ô. Trên bản Release đã kiểm chứng marked text AppKit cạnh emoji, lưu đúng ô, undo và mở lại. Ca giao diện dùng dán văn bản cũng giữ emoji và undo đúng.
- VoiceOver được bật trong System Settings. Cây trợ năng của Notes hiện một vùng nhập có tên `Nội dung ghi chú` và focus vào vùng này sau khi tạo ghi chú. `⌘⇧L` đổi trạng thái checklist, cây trợ năng cập nhật `☑` trong nội dung. Liên kết cũ lộ ký tự thay thế `U+FFFC` ở tên trợ năng. Bản sửa dựng hyperlink native từ tiêu đề hoặc nhãn tùy chỉnh và vẫn lưu dưới dạng block. Cây trợ năng bản Release hiện `link Đích kiểm thử`.
- Công cụ quan sát được cây trợ năng và trạng thái VoiceOver. Phiên kiểm thử không thu được lời đọc hoặc phụ đề của trình đọc, và phím điều hướng VoiceOver gửi tới ứng dụng không cho tín hiệu đủ để xác nhận rotor hoặc việc công bố hàng/cột. Đã trả VoiceOver về trạng thái tắt ban đầu. [Hướng dẫn VoiceOver của Apple](https://support.apple.com/guide/voiceover/general-commands-cpvokys01/10/mac/27)

### Hiệu năng

Release arm64 trên macOS 27.2.1, fixture 132.888 byte UTF-8 và 2.000 block. Mỗi lượt có 5 thao tác làm nóng và 40 mẫu chèn/xóa một ký tự ở giữa ghi chú bằng `NSTextView` qua `LibraryModel`, UniFFI và lưu SQLite. Cột bố trí sau sửa đo lời gọi `ensureLayout` sau khi thao tác trả về. Số mở và bố trí ban đầu là một mẫu mỗi lượt. Các số đo dùng mili giây.

| Bản đo | Mở và dựng projection | Bố trí ban đầu | Sửa, lưu và cập nhật p50 / p95 | Bố trí bổ sung p50 / p95 |
| --- | ---: | ---: | ---: | ---: |
| Trước sửa | 169,13 | 65,61 | 41,72 / 44,08 | 63,29 / 65,51 |
| Sau sửa, lượt 1 | 235,18 | 70,63 | 11,96 / 14,54 | 0,16 / 0,18 |
| Sau sửa, lượt lặp khi build đã xong | 181,27 | 65,08 | 11,14 / 13,67 | 0,14 / 0,16 |

Một lần sửa nội dung hoặc định dạng trong đoạn đủ điều kiện chỉ cập nhật đoạn đó trong `NSTextStorage`. Rust đối chiếu patch theo ID thay cho tìm lặp qua danh sách block. Các nhánh cấu trúc, ô bảng và composition vẫn có thể dựng lại toàn bộ nội dung. Phép đo xác nhận đường sửa đoạn thường, bố trí và dữ liệu lưu. Chi phí mở ghi chú và thời điểm frame xuất hiện cần phép đo riêng nếu tối ưu tiếp.

### Chạy lại

Từ thư mục gốc của repo, chạy `./scripts/build-macos-core.sh` rồi build Release với Xcode, scheme `Notes`, đích `platform=macOS,arch=arm64` và `-derivedDataPath target/xcode`. Các lệnh kiểm chứng dùng binary Release.

```sh
target/xcode/Build/Products/Release/Notes.app/Contents/MacOS/Notes --verify-long-note
target/xcode/Build/Products/Release/Notes.app/Contents/MacOS/Notes --verify-desktop fixtures/m1/pixel.png
target/xcode/Build/Products/Release/Notes.app/Contents/MacOS/Notes --verify-textkit1-prototype
cargo test --workspace --locked --features notes-ffi/c-editor
```

Build Release, sáu nhóm desktop và ba nhóm prototype đạt. Rust đạt 43 ca, ba ca bỏ qua theo cấu hình.

[Đặc tả · AC-15](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
