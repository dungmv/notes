# 006 · Task 011 · Đối soát sau phục hồi

**P0 · Chưa bắt đầu** · [AC-11](./spec.md#ac-11--đối-soát-sau-phục-hồi) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/sync.md#phục-hồi-đồng-bộ)

## Phạm vi và phụ thuộc

TD-051. Bổ sung kiểm tra thế hệ ở dịch vụ và client, cập nhật runbook. Tiếp tục [diễn tập AC-09](task-009-backend-backup-restore-and-compaction-decision.md) trên môi trường sạch.

Phụ thuộc [006/10 · Tách kho khi đổi tài khoản](task-010-account-stores.md).

## Nghiệm thu AC-11

- [ ] Backup ở 800, đồng bộ tới 1000 rồi restore. Thử cả khi server đã cấp lại tới 1001. Kiểm tra từ chối phiên cũ, hai thiết bị sửa offline, ghim, xóa, ảnh thiếu và mất kết nối giữa đối soát.
- [ ] Khởi động lại hai lần, so ID, nội dung, dấu xóa và hash ảnh. Bỏ nguồn cuối của một ảnh, kiểm tra cảnh báo. Lặp lại với AC-12 trước khi đóng P0.
- [ ] Chạy `cargo test -p notes-app --test sync` và `./mvnw.cmd test` trong backend cho phần Java. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.
- [ ] Khi đổi API, dùng [skill Zest](../../../.agents/skills/zest/SKILL.md), cập nhật [collection](../../../api/collections/) và [hướng dẫn](../../../api/README.md) cùng thay đổi. Đối chiếu controller, DTO, auth, YAML, JSON, biến và thứ tự request. Chạy mẫu thành công và lỗi với dữ liệu giả.

## Bằng chứng

AC-11 chưa chạy. Ghi ngày, phiên bản, môi trường, dữ liệu, kết quả mong đợi và thực tế cùng liên kết báo cáo tại đây.
