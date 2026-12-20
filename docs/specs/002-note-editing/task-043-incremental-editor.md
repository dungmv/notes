# 002 · Task 043 · Phản hồi khi gõ và lưu

**P1 · Chưa bắt đầu** · [AC-43](./spec.md#ac-43--phản-hồi-khi-gõ-và-lưu) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/editor.md#đo-và-cập-nhật-gia-tăng)

## Phạm vi và phụ thuộc

TD-009 và TD-014. Đo lại editor Rust, WinUI và macOS. Tách hiển thị khỏi lưu, cập nhật vùng thay đổi.

Phụ thuộc [006/13 · Đồng bộ phần thay đổi](../006-device-sync/task-013-incremental-updates.md).

## Nghiệm thu AC-43

- [ ] Chạy 100 lần trên ghi chú 1 KiB và 130.000 byte, kèm checklist, bảng, emoji. Ghi p50/p95 từng điểm đo trước và sau. Đối chiếu mốc thử 16 ms cho gõ, 100 ms cho ACK và mở ghi chú ngắn.
- [ ] Thử undo, lỗi ghi, đổi note giữa composition và dừng tiến trình sau ACK. Kiểm tra bản nháp, revision, FTS và nội dung mở lại.
- [ ] Chạy `cargo test -p notes-app --test editor` và `cargo test -p notes-app --test offline`. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.

## Bằng chứng

AC-43 chưa chạy. Ghi ngày, phiên bản, môi trường, dữ liệu, kết quả mong đợi và thực tế cùng liên kết báo cáo tại đây.
