# 006 · Task 014 · Dọn dữ liệu đã gửi

**P1 · Đang thực hiện** · [AC-14](./spec.md#ac-14--dọn-dữ-liệu-đã-gửi) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/storage.md#lưu-thay-đổi-gia-tăng)

## Phạm vi và phụ thuộc

Trước AC-11 chỉ loại bản JSON trùng khi giải mã được envelope gốc và đối chiếu từng byte. Giữ envelope và mọi thông tin phát lại, kể cả ID và tham chiếu blob.

TD-052 và TD-051. Xác lập bằng chứng bao phủ checkpoint, dọn bản sao thừa trong kho cục bộ.

Phụ thuộc [006/11 · Đối soát sau phục hồi](task-011-restore-reconcile.md), [006/13 · Đồng bộ phần thay đổi](task-013-incremental-updates.md).

## Nghiệm thu AC-14

- [x] Tạo 1.000 lượt sửa, làm mất phản hồi cuối, đo byte JSON và envelope trước và sau dọn. Dừng giữa từng lô, khởi động lại và retry.
- [x] So ID và envelope của mục chờ, kiểm tra undo và blob. Chạy lại AC-11 sau dọn. Thiếu bằng chứng phục hồi phải giữ bản gốc.
- [ ] Chạy `cargo test -p notes-app --test sync`. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.

## Bằng chứng

**Nghiệm thu lại 21/12/2026 sau P0.** 1.000 lần sửa cho 14.330.782 → 14.320.434 khi gián đoạn → 3.296 byte JSON, giữ nguyên 14.889.694 byte envelope. Hai lượt [phục hồi sau dọn](task-011-restore-reconcile.md#bằng-chứng) đều đọc lại được ảnh, gồm trường hợp bucket trống.

**21/12/2026 · Windows x64 · Rust Release**

Hồi quy cuối đạt như sau. `attachment_bootstrap_and_undo_survive_outbox_cleanup` kiểm tra ảnh có trước đăng ký, đọc đúng byte trên thiết bị thứ hai, undo/redo và hội tụ sau dọn. WinUI `--verify-m3` đạt 7/7 trên loopback. Benchmark lặp lại cho 14.344.138 → 3.296 byte JSON, envelope giữ 14.906.078 byte. Trigger mô phỏng lỗi trong giao dịch, chưa thử mất điện.

- `cargo test --offline --locked --release -p notes-app --test sync --test offline --test editor` đạt 4 + 9 + 9. Ca retry giữ đúng ID và envelope, bỏ qua mục chưa kéo tới cursor và JSON không khớp.
- `cargo test --offline --locked --release -p notes-app --test sync measure_outbox_retention -- --ignored --nocapture` đạt với 1.000 thay đổi và một bản tạo. Mock làm mất phản hồi cuối. Trigger SQLite từ chối lô thứ hai, mở lại kho, cố ý sửa một JSON và tiếp tục dọn. Tổng byte JSON trước, sau gián đoạn và sau dọn lần lượt 14.339.610, 14.329.362 và 3.288. Envelope giữ nguyên 14.894.814 byte. Đây là độ dài trường trong SQLite, không đo kích thước file DB.
- Chưa đóng AC-14. Giữ envelope làm nguồn phát lại. Cần kiểm tra ảnh và undo trên hai desktop.
