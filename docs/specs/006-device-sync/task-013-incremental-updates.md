# 006 · Task 013 · Đồng bộ phần thay đổi

**P1 · Chưa bắt đầu** · [AC-13](./spec.md#ac-13--đồng-bộ-phần-thay-đổi) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/sync.md#tương-thích-update)

## Phạm vi và phụ thuộc

TD-052. Thay đường lưu và bootstrap trong notes-app, cập nhật notes-sync và kiểm tra tương thích các phiên bản.

Phụ thuộc [006/11 · Đối soát sau phục hồi](task-011-restore-reconcile.md), [006/12 · Xác nhận đúng tệp đính kèm](task-012-blob-integrity.md).

## Nghiệm thu AC-13

- [ ] So cùng 100 lần chèn một ký tự vào tài liệu 130.000 byte trước và sau. Ghi tổng byte gửi, byte mỗi lần lưu, số lần gửi snapshot và thời gian thiết bị mới tải kho.
- [ ] Thử trùng, đảo thứ tự, thiếu cơ sở và client cũ. So nội dung, metadata, ảnh sau replay. Không tiến cursor khi thiếu cơ sở.
- [ ] Chạy `cargo test -p notes-app --test sync` và `./mvnw.cmd test` trong backend cho phần Java. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.
- [ ] Khi đổi API, dùng [skill Zest](../../../.agents/skills/zest/SKILL.md), cập nhật [collection](../../../api/collections/) và [hướng dẫn](../../../api/README.md) cùng thay đổi. Đối chiếu controller, DTO, auth, YAML, JSON, biến và thứ tự request. Chạy mẫu thành công và lỗi với dữ liệu giả.

## Bằng chứng

AC-13 chưa chạy. Ghi ngày, phiên bản, môi trường, dữ liệu, kết quả mong đợi và thực tế cùng liên kết báo cáo tại đây.
