# 006 · Task 012 · Xác nhận đúng tệp đính kèm

**P0 · Chưa bắt đầu** · [AC-12](./spec.md#ac-12--xác-nhận-đúng-tệp-đính-kèm) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/backend.md#kiểm-tra-blob)

## Phạm vi và phụ thuộc

TD-041. Rà lại AC-05 trên Spring Boot, kho S3 tương thích và client.

Phụ thuộc [006/10 · Tách kho khi đổi tài khoản](task-010-account-stores.md).

## Nghiệm thu AC-12

- [ ] Thử tệp đúng, sai một byte, thay object tạm giữa kiểm tra và công bố, hai yêu cầu hoàn tất đồng thời và mất phản hồi. Đối chiếu object cuối, user_blobs và outbox.
- [ ] Không công bố bản sai, retry không nhân đôi. Chạy lại bài phục hồi AC-11 với metadata còn nhưng object mất.
- [ ] Chạy `cargo test -p notes-app --test sync` và `./mvnw.cmd test` trong backend cho phần Java. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.
- [ ] Khi đổi API, dùng [skill Zest](../../../.agents/skills/zest/SKILL.md), cập nhật [collection](../../../api/collections/) và [hướng dẫn](../../../api/README.md) cùng thay đổi. Đối chiếu controller, DTO, auth, YAML, JSON, biến và thứ tự request. Chạy mẫu thành công và lỗi với dữ liệu giả.

## Bằng chứng

AC-12 chưa chạy. Ghi ngày, phiên bản, môi trường, dữ liệu, kết quả mong đợi và thực tế cùng liên kết báo cáo tại đây.
