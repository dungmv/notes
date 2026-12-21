# 006 · Task 012 · Xác nhận đúng tệp đính kèm

**P0 · Đang thực hiện** · [AC-12](./spec.md#ac-12--xác-nhận-đúng-tệp-đính-kèm) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/backend.md#kiểm-tra-blob)

## Phạm vi và phụ thuộc

TD-041. Rà lại AC-05 trên Spring Boot, kho S3 tương thích và client.

Phụ thuộc [006/10 · Tách kho khi đổi tài khoản](task-010-account-stores.md).

## Nghiệm thu AC-12

- [ ] Thử tệp đúng, sai một byte, thay object tạm giữa kiểm tra và công bố, hai yêu cầu hoàn tất đồng thời và mất phản hồi. Đối chiếu object cuối, user_blobs và outbox.
- [x] Không công bố bản sai, retry không nhân đôi. Chạy lại bài phục hồi AC-11 với metadata còn nhưng object mất.
- [ ] Chạy `cargo test -p notes-app --test sync` và `./mvnw.cmd test` trong backend cho phần Java. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.
- [x] Khi đổi API, dùng [skill Zest](../../../.agents/skills/zest/SKILL.md), cập nhật [collection](../../../api/collections/) và [hướng dẫn](../../../api/README.md) cùng thay đổi. Đối chiếu controller, DTO, auth, YAML, JSON, biến và thứ tự request. Chạy mẫu thành công và lỗi với dữ liệu giả.

## Bằng chứng

**21/12/2026 · Windows x64 · Rust Release**

- `./mvnw.cmd package` đạt. BlobServiceTest mô phỏng đổi byte sau HEAD, yêu cầu đọc bản sao riêng, trả 422 và không ghi user_blobs. `cargo test --offline --locked --release -p notes-app --test sync` đạt 7 ca, gồm outbox còn đủ sau 422, retry, ảnh và undo.
- [Bài HTTP](../../../scripts/verify-sync-restore-api.py) dùng dữ liệu giả, kiểm tra YAML, JSON, biến và order, đối chiếu header và DTO. RustFS trả 400 khi ký checksum và sai một byte. Khi tắt ký, xác minh bản sao trả 422, download 404. Retry, ba lần complete đồng thời, lặp token, ghi đè vùng tạm, tải bản đúng và xung đột 409 đạt. Test live_backend đạt với cả hai chế độ.
- Chạy lại live_restore_drill với metadata ảnh có trong pg_dump 49.762 byte và bucket mới trống. A/B, thiết bị mới C, retry và hash ảnh đạt trong 24,44 giây gồm thời gian điều phối. Chưa chạy native macOS.
