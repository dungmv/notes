# 006 · Task 014 · Dọn dữ liệu đã gửi

**P1 · Chưa bắt đầu** · [AC-14](./spec.md#ac-14--dọn-dữ-liệu-đã-gửi) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/storage.md#lưu-thay-đổi-gia-tăng)

## Phạm vi và phụ thuộc

TD-052 và TD-051. Xác lập bằng chứng bao phủ checkpoint, dọn bản sao thừa trong kho cục bộ.

Phụ thuộc [006/11 · Đối soát sau phục hồi](task-011-restore-reconcile.md), [006/13 · Đồng bộ phần thay đổi](task-013-incremental-updates.md).

## Nghiệm thu AC-14

- [ ] Tạo 1.000 lượt sửa, làm mất phản hồi cuối, đo byte JSON và envelope trước và sau dọn. Dừng giữa từng lô, khởi động lại và retry.
- [ ] So ID và envelope của mục chờ, kiểm tra undo và blob. Chạy lại AC-11 sau dọn. Thiếu bằng chứng phục hồi phải giữ bản gốc.
- [ ] Chạy `cargo test -p notes-app --test sync`. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.

## Bằng chứng

AC-14 chưa chạy. Ghi ngày, phiên bản, môi trường, dữ liệu, kết quả mong đợi và thực tế cùng liên kết báo cáo tại đây.
