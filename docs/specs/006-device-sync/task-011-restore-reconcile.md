# 006 · Task 011 · Đối soát sau phục hồi

**P0 · Đang thực hiện** · [AC-11](./spec.md#ac-11--đối-soát-sau-phục-hồi) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/sync.md#phục-hồi-đồng-bộ)

## Phạm vi và phụ thuộc

TD-051. Bổ sung kiểm tra thế hệ ở dịch vụ và client, cập nhật runbook. Tiếp tục [diễn tập AC-09](task-009-backend-backup-restore-and-compaction-decision.md) trên môi trường sạch.

Phụ thuộc [006/10 · Tách kho khi đổi tài khoản](task-010-account-stores.md).

## Nghiệm thu AC-11

- [ ] Backup ở 800, đồng bộ tới 1000 rồi restore. Thử cả khi server đã cấp lại tới 1001. Kiểm tra từ chối phiên cũ, hai thiết bị sửa offline, ghim, xóa, ảnh thiếu và mất kết nối giữa đối soát.
- [ ] Khởi động lại hai lần, so ID, nội dung, dấu xóa và hash ảnh. Bỏ nguồn cuối của một ảnh, kiểm tra cảnh báo. Lặp lại với AC-12 trước khi đóng P0.
- [ ] Chạy `cargo test -p notes-app --test sync` và `./mvnw.cmd test` trong backend cho phần Java. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.
- [x] Khi đổi API, dùng [skill Zest](../../../.agents/skills/zest/SKILL.md), cập nhật [collection](../../../api/collections/) và [hướng dẫn](../../../api/README.md) cùng thay đổi. Đối chiếu controller, DTO, auth, YAML, JSON, biến và thứ tự request. Chạy mẫu thành công và lỗi với dữ liệu giả.

## Bằng chứng

**Nghiệm thu lại 21/12/2026 sau P0.** 8/8 test sync đạt. `restore_after_first_ack_before_first_cursor` phát lại đúng ID sau lỗi pull đầu, mở lại kho và đổi epoch khi cursor vẫn bằng 0. [Lần hai với AC-12](task-012-blob-integrity.md#bằng-chứng) đạt khi còn metadata và bucket trống. Còn diễn tập trên giao diện hai desktop.

**21/12/2026 · Windows x64 · Rust Release**

- `cargo test --offline --locked --release -p notes-app --test sync` đạt 7 ca. Mô phỏng mốc 800 → 1.000 → 800, trang lỗi trước push, mở lại kho và tái cấp số tới 1.002. Ảnh mất cả ở client và server làm lượt sync thất bại, thiết bị còn bản sao sửa được.
- `./mvnw.cmd package` đạt. `live_restore_drill` chạy trên hệ thống thử biệt lập. Tạo A/B trước backup, pg_dump 23.283 byte và sao chép volume RustFS, sau đó sửa, dán ảnh, ghim, xóa và dọn JSON. Dựng PostgreSQL 16 và RustFS mới, pg_restore, chạy [after-restore.sql](../../../backend/ops/after-restore.sql), khôi phục quyền volume cho UID/GID 10001 của image thử. Lần đầu RustFS không đọc được volume chép từ Windows, đã sửa quyền trên volume thử và khởi động lại. Reader B phát lại từ lịch sử đã lưu, A và thiết bị mới C hội tụ, kiểm tra ảnh, ghim, dấu xóa và lượt pull rỗng. Tổng 66,38 giây gồm thời gian chờ điều phối.
- Đối chiếu controller, DTO và JwtAuthFilter. Đã thêm status và header epoch, bổ sung X-Device-Id cho request được bảo vệ. PyYAML kiểm tra file, JSON, biến và order đạt. Gọi HTTP cục bộ bằng dữ liệu giả đạt status, 428, 409, pull. Chưa chạy native macOS.
