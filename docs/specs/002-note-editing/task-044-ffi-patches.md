# 002 · Task 044 · Giảm dữ liệu qua FFI

**P2 · Chưa bắt đầu** · [AC-44](./spec.md#ac-44--giảm-dữ-liệu-qua-ffi) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/rust-ffi.md#chi-phí-ffi)

## Phạm vi và phụ thuộc

Đo notes-ffi và hai adapter. Triển khai patch có revision và đường phục hồi khi lệch phiên bản.

Phụ thuộc [002/43 · Phản hồi khi gõ và lưu](task-043-incremental-editor.md), [006/14 · Dọn dữ liệu đã gửi](../006-device-sync/task-014-outbox-retention.md).

## Nghiệm thu AC-44

- [ ] Chạy lại bộ AC-43 qua C ABI và UniFFI, kể cả emoji, dấu tổ hợp và revision cũ. So byte, cấp phát, số lời gọi, p95 encode/decode.
- [ ] So snapshot sau mỗi chuỗi, kiểm tra không mất thao tác chờ khi đồng bộ lại và không tăng độ trễ gõ trên cùng máy.
- [ ] Chạy `cargo test -p notes-app --test editor` và `cargo test -p notes-app --test offline`. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.

## Bằng chứng

AC-44 chưa chạy. Ghi ngày, phiên bản, môi trường, dữ liệu, kết quả mong đợi và thực tế cùng liên kết báo cáo tại đây.
