# 006 · Task 015 · Giảm lượt kiểm tra khi nhàn rỗi

**P2 · Chưa bắt đầu** · [AC-15](./spec.md#ac-15--giảm-lượt-kiểm-tra-khi-nhàn-rỗi) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/sync.md#lịch-thích-ứng)

## Phạm vi và phụ thuộc

Rà lại AC-03. Cập nhật bộ lập lịch và vòng đời hai client.

Phụ thuộc [002/43 · Phản hồi khi gõ và lưu](../002-note-editing/task-043-incremental-editor.md), [006/14 · Dọn dữ liệu đã gửi](task-014-outbox-retention.md).

## Nghiệm thu AC-15

- [ ] Dùng đồng hồ giả chạy 15 phút nhàn rỗi, so số request với lịch cũ. Tiêm sửa đổi từ xa, lỗi 503, mất mạng và chuyển nền.
- [ ] Đo độ trễ nhận thay đổi, kiểm tra timer dừng khi offline, không có lượt song song và có lượt tiếp nếu sửa sau khi chốt batch.
- [ ] Chạy `cargo test -p notes-app --test sync`. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.

## Bằng chứng

AC-15 chưa chạy. Ghi ngày, phiên bản, môi trường, dữ liệu, kết quả mong đợi và thực tế cùng liên kết báo cáo tại đây.
