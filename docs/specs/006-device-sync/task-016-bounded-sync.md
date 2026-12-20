# 006 · Task 016 · Giới hạn dung lượng mỗi lượt truyền

**P2 · Chưa bắt đầu** · [AC-16](./spec.md#ac-16--giới-hạn-dung-lượng-mỗi-lượt-truyền) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/backend.md#giới-hạn-giao-dịch)

## Phạm vi và phụ thuộc

Tối ưu SyncService, SyncRepository, phân trang và client chia lô. Đo trước khi chọn giới hạn.

Phụ thuộc [002/43 · Phản hồi khi gõ và lưu](../002-note-editing/task-043-incremental-editor.md), [006/14 · Dọn dữ liệu đã gửi](task-014-outbox-retention.md).

## Nghiệm thu AC-16

- [ ] Thử giới hạn trừ một, bằng và cộng một byte, hai push đồng thời, ID trùng khác dữ liệu và lịch sử lớn. So rollback, receipt, cursor và số dòng sau retry.
- [ ] Đo truy vấn mỗi batch, thời gian giữ khóa, RAM và p95 pull trước và sau. Không bỏ dòng ở biên trang, không lặp vô hạn khi gặp 413.
- [ ] Chạy `cargo test -p notes-app --test sync` và `./mvnw.cmd test` trong backend cho phần Java. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.
- [ ] Khi đổi API, dùng [skill Zest](../../../.agents/skills/zest/SKILL.md), cập nhật [collection](../../../api/collections/) và [hướng dẫn](../../../api/README.md) cùng thay đổi. Đối chiếu controller, DTO, auth, YAML, JSON, biến và thứ tự request. Chạy mẫu thành công và lỗi với dữ liệu giả.

## Bằng chứng

AC-16 chưa chạy. Ghi ngày, phiên bản, môi trường, dữ liệu, kết quả mong đợi và thực tế cùng liên kết báo cáo tại đây.
