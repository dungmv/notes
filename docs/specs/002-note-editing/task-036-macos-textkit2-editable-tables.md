# MAC.TK2.2 — Kiểm chứng bảng chỉnh sửa được trong một vùng nhập

[Kế hoạch triển khai](plan.md#chuyển-editor-macos-sang-textkit-2)

## Phạm vi

Thử trên `NSTextView` TextKit 2 với văn bản trước/sau bảng. Bắt đầu bằng cách thử hành vi của `NSTextTable` trên macOS 14 và bản macOS dùng để nghiệm thu. Kiểm chứng cách trình bày dựa trên `NSTextLayoutFragment` với ký tự của từng ô nằm trong cùng tài liệu văn bản. Ghi lại cách bố trí, hit testing, ánh xạ vị trí và kết quả trợ năng. Chốt phương án theo bằng chứng trên cả hai bản macOS.

## Phụ thuộc

[MAC.TK2.1](task-016-macos-textkit2-baseline.md), [yêu cầu single canvas](spec.md#canvas-soạn-thảo-liền-mạch-single-canvas-editing) và [tài liệu AppKit](https://developer.apple.com/documentation/appkit/nstextview).

## Tiêu chí nghiệm thu

- [x] Trên macOS 27.2.1, bảng 2 × 2 có ô trống, ô xuống dòng, emoji và phần trống dưới ô ngắn. Hit test, điều hướng chọn bằng Shift + phím mũi tên, cuộn và đổi chiều rộng đều đạt qua AppKit.
- [x] Trên macOS 27.2.1, kéo chọn từ đoạn văn vào ô và xuyên hết bảng trong cửa sổ thử. Xóa và một lần undo khôi phục bảng. Bộ tự động cũng đối chiếu nội dung từng ô, vùng chọn và snapshot mở lại sau commit marked text và sau undo.
- [ ] Gõ Vietnamese Telex bằng bàn phím thật trong ô và xác nhận tiếng Việt có dấu sau khi mở lại. Đã qua preedit và commit bằng `NSTextInputClient` trên 27.2.1.
- [ ] Chạy trên macOS 14. Ghi engine và thông báo chuyển chế độ của `NSTextTable` và prototype, chạy lại ma trận hình học, thao tác, Telex và trợ năng. Hoàn tất cả hai môi trường trước khi chốt phương án tích hợp.

## Tiến độ

03/12/2026 · **Bị chặn ở nghiệm thu macOS 14**. Đã triển khai và kiểm chứng prototype trên macOS 27.2.1 arm64, Xcode 27.2. Máy hiện chỉ có runtime 27.2.1, chưa có máy hoặc VM macOS 14.

Từ lần tích hợp MAC.TK2.3, cờ kiểm chứng bảng chạy cùng viewport và factory của editor thư viện. Kết quả đối chiếu `NSTextTable` bên dưới là biên bản thử trước khi dọn mã.

## Bằng chứng và phương án thử

| Phương án | macOS 27.2.1 | macOS 14 |
| --- | --- | --- |
| `NSTextTable` với `NSTextTableBlock` | Khi nạp và đo hình học, `textLayoutManager` còn hoạt động và không có thông báo chuyển chế độ. Cả hai ô hàng đầu có x = 5 pt, y lần lượt 34 và 52 pt. AppKit xếp ô thành hai đoạn dọc, nên phép thử hình học bảng không đạt. | Chờ chạy |
| Căn cột bằng tab và vẽ viền với `NSTextLayoutFragment` | Một `NSTextView`, một `NSTextContentStorage` và một vùng chọn. `textLayoutManager` hoạt động khi nạp, cuộn, đổi chiều rộng, composition, xóa và undo. Không ghi nhận chuyển chế độ. | Build nhắm macOS 14.0, chờ xác nhận runtime |

Prototype cho Core Text đo điểm ngắt trong từng ô, dùng tab căn các cột theo chiều rộng và dùng fragment vẽ lưới. Mỗi đoạn hiển thị ánh xạ khoảng UTF-16 về ID block, hàng, cột và offset dữ liệu. Khi vùng chọn theo màn hình đi qua các dòng ngắt xen kẽ, thao tác sửa các khoảng đã chọn của từng ô và gửi cùng một giao dịch Rust. Tab căn cột và các ký tự giữ chỗ thuộc projection hiển thị.

Cây trợ năng trên cửa sổ thử có một vùng nhập tên “Nội dung bảng TextKit 2”. Đã thấy hai cột, đường viền, vùng chọn kéo từ tiêu đề vào ô và khôi phục bảng sau Backspace, ⌘Z. Lời đọc và điều hướng theo hàng/cột của VoiceOver còn cần kiểm chứng. Các giới hạn của prototype và cảnh báo thư viện Rust được theo dõi trong [TD-034 và TD-035](../../technical-debt.md#active-technical-debt).

`--verify-desktop` đạt lại tám nhóm trên cùng bản Release. `vtool -show-build` báo `minos 14.0` và SDK 27.2. Linker cảnh báo một số object của thư viện chuẩn Rust Homebrew được build cho macOS 27.0. Kết quả khởi chạy trên 14 vẫn cần kiểm chứng.

## Chạy lại

```sh
scripts/run-macos.sh --verify-textkit2-table
scripts/run-macos.sh --textkit2-table-prototype
```

Bản tương tác mở một ghi chú fixture trong kho tạm. Trên macOS 14, chạy bộ tự động rồi dùng bàn phím Telex thật trong ô trống, kéo vùng chọn qua bảng, xóa và hoàn tác. Ghi lại phiên bản OS và Rust, kết quả engine, lỗi khởi chạy nếu có và kết quả trợ năng trước khi chốt adapter.

[Đặc tả · AC-36](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
