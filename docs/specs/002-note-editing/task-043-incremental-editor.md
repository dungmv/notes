# 002 · Task 043 · Phản hồi khi gõ và lưu

**P1 · Đang thực hiện** · [AC-43](./spec.md#ac-43--phản-hồi-khi-gõ-và-lưu) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/editor.md#đo-và-cập-nhật-gia-tăng)

## Phạm vi và phụ thuộc

TD-009 và TD-014. Đo lại editor Rust, WinUI và macOS. Tách hiển thị khỏi lưu, cập nhật vùng thay đổi.

Phụ thuộc [006/13 · Đồng bộ phần thay đổi](../006-device-sync/task-013-incremental-updates.md).

## Nghiệm thu AC-43

- [ ] Chạy 100 lần trên ghi chú 1 KiB và 130.000 byte, kèm checklist, bảng, emoji. Ghi p50/p95 từng điểm đo trước và sau. Đối chiếu mốc thử 16 ms cho gõ, 100 ms cho ACK và mở ghi chú ngắn.
- [ ] Thử undo, lỗi ghi, đổi note giữa composition và dừng tiến trình sau ACK. Kiểm tra bản nháp, revision, FTS và nội dung mở lại.
- [ ] Chạy `cargo test -p notes-app --test editor` và `cargo test -p notes-app --test offline`. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.

## Bằng chứng

**Nghiệm thu lại 21/12/2026 sau P0.** WinUI `--verify-typing-only`, 100 mẫu mỗi cấu hình. p95 edit→projection đồng bộ và nền lần lượt 10,325 và 6,706 ms cho 1.024 byte, 31,804 và 16,900 ms cho 130.000 byte. ACK nền p95 7,887 và 31,513 ms. Rust Release p95 mở 223 và 579 µs, ACK 1.306 và 8.106 µs. M1 đạt 8/8, M3 loopback 7/7, backend thật 6/6. Chưa đạt mục tiêu 16 ms cho mẫu dài. Không đo frame thật.

**21/12/2026 · Windows x64 · Rust Release**

WinUI Debug x64 `--verify-m1` đạt 8/8 sau khi cập nhật harness chờ ACK và kiểm tra revision chưa đổi khi đang lưu. Có thử lỗi giả lập, chặn chuyển ghi chú, retry, checklist, bảng, ảnh và undo/redo. `--verify-m3` đạt 7/7 trên HTTP loopback, gồm hoãn merge khi mô phỏng composition và khôi phục vùng chọn.

- `cargo test --offline --locked --release -p notes-app --test editor --test offline --test sync` đạt 9 + 9 + 3 test, gồm rollback, retry, undo và bảng. `--test offline measure_editor_commits -- --ignored --nocapture` đo 100 mẫu. p50/p95 mở trong Rust lần lượt 0,098/0,144 ms và 0,506/0,662 ms cho 1 KiB và 130.000 byte. ACK lần lượt 0,835/1,811 và 5,400/9,438 ms. Trước tối ưu editor, p95 ACK 1,288 và 10,229 ms.
- Build WinUI Debug x64 với notes-ffi Release, chạy `Notes.exe --verify-native-library-canvas --verify-typing-only --data-dir <kho-mới>`. Cùng core, 100 lần chèn mỗi cỡ và chế độ, undo/redo và mở lại đúng. Số đo dưới đây là ms từ WM_CHAR đến khi cập nhật Rich Edit và tới ACK sau flush, chưa đo frame màn hình.

| Byte | Chế độ | Cập nhật p50/p95 | ACK p50/p95 |
| --- | --- | --- | --- |
| 1.024 | Đồng bộ | 7,276/8,393 | 7,277/8,395 |
| 1.024 | Nền | 5,460/5,978 | 6,370/7,583 |
| 130.000 | Đồng bộ | 26,631/30,163 | 26,631/30,164 |
| 130.000 | Nền | 11,604/16,451 | 25,465/30,018 |

Chưa đóng AC-43. Mẫu dài vượt mốc thử 16 ms. Cần đo gõ liên tục, frame, mở tới khi gõ được, checklist/bảng/emoji, Telex khi merge, chuyển note, dừng tiến trình sau ACK và macOS. Chưa thay đường lưu native macOS.
