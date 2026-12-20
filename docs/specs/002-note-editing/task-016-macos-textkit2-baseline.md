# MAC.TK2.1 — Đo baseline và phát hiện chuyển chế độ

[Kế hoạch triển khai](plan.md#chuyển-editor-macos-sang-textkit-2)

## Phạm vi

Ghi lại hành vi TextKit 1 trên nhánh hiện tại, sau đó thêm phép xác nhận engine vào bộ kiểm chứng của editor thư viện. Dùng đường mở ghi chú thật qua `NoteCanvas.makeTextView` và kho thử.

## Phụ thuộc

[Nghiệm thu TextKit 1](task-015-macos-single-canvas-acceptance.md), fixture M1 và Xcode. Dùng [launcher macOS](../007-installation-and-updates/task-005-run-macos.md) để build app cùng Rust core.

## Tiêu chí nghiệm thu

- [x] Build Release và chạy `--verify-desktop fixtures/m1/pixel.png` và `--verify-long-note`. Ghi commit, OS, Xcode, phần cứng, fixture, số mẫu và kết quả.
- [x] Đối chiếu assertion projection với spec và sửa mục nợ kỹ thuật macOS, nay mang mã TD-033.
- [x] Đo mốc AppKit vẽ vùng nhìn đầu tiên và baseline sửa đoạn thường, sửa ô, thêm hàng và commit IME. Báo cáo riêng các khoảng đến ACK, cập nhật projection, layout và vẽ.
- [x] Kiểm chứng bộ phát hiện chuyển engine trên `NSTextView` TextKit 2 độc lập. Đăng ký `willSwitchToNSLayoutManagerNotification` trước khi nạp nội dung, kiểm tra `textLayoutManager` trước và sau nạp, rồi buộc AppKit đổi engine và xác minh bộ phát hiện báo lỗi. MAC.TK2.2 và MAC.TK2.3 sẽ sử dụng lại trên bản ứng viên.

## Tiến độ

03/12/2026 · **Hoàn thành**.

TD-033 đã đóng. Commit `3e877e5` đổi từ hai dấu cách sang tab để canh marker theo nhịp dòng. Bài kiểm tra nay dùng tab và xác nhận vị trí UTF-16 đầu nội dung của danh sách đánh số và checklist. [Mục nợ kỹ thuật đã đóng](../../technical-debt.md#resolved-technical-debt)

`--verify-desktop` đạt tám nhóm, gồm nhịp dòng, phát hiện chuyển engine, UTF-16 và thao tác core, canvas thư viện, định dạng và thao tác bảng, mở lại PNG và migration SQLCipher, nhập xuất, ghi chú khóa. `--verify-long-note` đạt, giữ nguyên nội dung UTF-16 sau các thao tác và khớp snapshot khi mở lại.

## Baseline TextKit 1

Release arm64 với Rust core build lại từ HEAD `44a406e` và thay đổi của task này. MacBookPro18,3, Apple M1 Pro, 32 GB, macOS 27.2.1, Xcode 27.2. Ghi chú tạo từ fixture tổng hợp 132.888 byte UTF-8, 2.000 block tiếng Việt và emoji. Bảng 2 × 2 được chèn giữa ghi chú sau phép đo đoạn thường. Mỗi thao tác có 5 lượt làm nóng, 40 mẫu và undo sau mỗi mẫu để phục hồi đầu vào.

Một mẫu mở ghi chú mất 57,88 ms đến khi dựng projection và 67,31 ms đến khi AppKit vẽ xong vùng nhìn 720 × 500 pt vào bitmap. Sau đó còn 60,85 ms để bố trí phần còn lại của tài liệu.

| Thao tác | Đến ACK p50 / p95 | ACK đến cập nhật projection p50 / p95 | Đến cập nhật projection p50 / p95 | Layout bổ sung p50 / p95 | Vẽ vùng nhìn p50 / p95 |
| --- | ---: | ---: | ---: | ---: | ---: |
| Sửa đoạn | 6,74 / 8,56 | 3,69 / 3,84 | 10,45 / 12,34 | 0,13 / 0,14 | 0,81 / 0,86 |
| Sửa ô bảng | 7,36 / 9,29 | 21,06 / 22,00 | 28,56 / 30,64 | 61,13 / 62,07 | 1,08 / 1,14 |
| Thêm hàng bảng | 7,89 / 10,12 | 21,34 / 22,14 | 29,49 / 31,45 | 61,75 / 63,40 | 1,11 / 1,17 |
| Commit IME trong ô | 10,23 / 11,99 | 20,22 / 20,99 | 30,58 / 32,57 | 61,44 / 63,03 | 1,16 / 1,26 |

Đơn vị ms. ACK là lúc lời gọi Swift/UniFFI trả về sau ghi SQLite. Cột tiếp theo gồm áp patch, cập nhật projection và xử lý selection đồng bộ đến lúc thao tác trả về. Layout ép bố trí phần còn lại trước khi vẽ bitmap. Bài đo IME dùng marked text AppKit và bắt đầu tính tại lúc commit. Ca Telex bằng bàn phím, VoiceOver và thời điểm compositor đưa frame lên màn hình được theo dõi ở [TD-025](../../technical-debt.md#active-technical-debt).

```sh
scripts/run-macos.sh --verify-desktop fixtures/m1/pixel.png
scripts/run-macos.sh --verify-long-note
```

[Đặc tả · AC-16](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
