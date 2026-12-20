# MAC.TK1.1 — Prototype macOS một vùng nhập TextKit 1

[Kế hoạch triển khai](plan.md#prototype-macos-với-một-vùng-nhập-textkit-1)

## Phạm vi

Prototype macOS độc lập để kiểm chứng bảng native, điều hướng vùng chọn xuyên bảng, lưu sửa ô vào Rust và undo.

## Phụ thuộc

[Đặc tả soạn thảo](spec.md#hành-vi-soạn-thảo), AppKit TextKit 1, Swift/UniFFI và kho dữ liệu thử.

## Tiêu chí nghiệm thu

- [x] Một `NSTextView` chứa đoạn văn và bảng hai cột có thể sửa.
- [x] Sửa tiếng Việt và emoji trong ô. Mở lại từ Rust vẫn đúng nội dung và đúng ô.
- [x] Chọn từ đoạn văn vào giữa ô và từ ô ra đoạn văn phía sau. Xóa rồi undo từ cùng editor khôi phục nội dung, cấu trúc, định dạng và vùng chọn.
- [x] Build arm64 và chạy bộ kiểm chứng prototype cùng bộ kiểm chứng desktop.

## Chạy lại từ thư mục gốc của repo

```sh
./scripts/build-macos-core.sh
xcodebuild -project clients/macos/Notes.xcodeproj -scheme Notes \
  -destination 'platform=macOS,arch=arm64' -derivedDataPath target/xcode build
open -n target/xcode/Build/Products/Debug/Notes.app --args --textkit1-prototype
target/xcode/Build/Products/Debug/Notes.app/Contents/MacOS/Notes --verify-textkit1-prototype
target/xcode/Build/Products/Debug/Notes.app/Contents/MacOS/Notes --verify-desktop fixtures/m1/pixel.png
```

## Kết quả ngày 30/11/2026

- Build Debug arm64, ba nhóm kiểm chứng prototype và năm nhóm kiểm chứng desktop đạt trên macOS 27.2.1. Kiểm thử Rust workspace đạt 42 ca, ba ca bỏ qua theo cấu hình.
- Bộ kiểm chứng đưa marked text vào AppKit, commit tiếng Việt cùng emoji, rồi mở lại bằng phiên Rust riêng để đối chiếu nội dung ô. Xóa vùng chọn cắt qua một phần bảng giữ cấu trúc, còn xóa vùng chọn bao trọn bảng gỡ block bảng và ghép hai đoạn. Mỗi lần xóa chỉ tạo một revision. Undo khôi phục cả bảng, định dạng và vùng chọn, sau đó mở lại từ kho cho cùng nội dung.
- Trên giao diện đã dán tiếng Việt và emoji vào ô phải, kéo chuột vào và ra khỏi ô, dùng Shift+Mũi tên để mở rộng vùng chọn qua mép bảng, nhấn Backspace xóa cả bảng và ⌘Z để khôi phục bảng cùng vùng chọn.
- Ca marked text dùng API AppKit. Bộ gõ Telex từ bàn phím hệ thống, VoiceOver, ảnh, liên kết và hiệu năng trên tài liệu lớn thuộc phạm vi tích hợp tiếp theo. [TD-021 và TD-025](../../technical-debt.md)

[Đặc tả · AC-13](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
