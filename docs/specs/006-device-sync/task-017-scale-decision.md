# 006 · Task 017 · Đánh giá nhu cầu mở rộng

**P3 · Chưa bắt đầu** · [AC-17](./spec.md#ac-17--đánh-giá-nhu-cầu-mở-rộng) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/system.md#điều-kiện-mở-rộng)

## Phạm vi và phụ thuộc

TD-002. Đánh giá SSE, compaction và HA trên bản sao. Ngoài phạm vi triển khai production.

Phụ thuộc [006/15 · Giảm lượt kiểm tra khi nhàn rỗi](task-015-adaptive-polling.md), [006/16 · Giới hạn dung lượng mỗi lượt truyền](task-016-bounded-sync.md), [002/44 · Giảm dữ liệu qua FFI](../002-note-editing/task-044-ffi-patches.md), [001/26 · Tìm kiếm tiếng Việt trên kho lớn](../001-note-library-and-search/task-026-vietnamese-search.md).

## Nghiệm thu AC-17

- [ ] Chốt tải, ngân sách request, độ trễ, thời gian bootstrap, RTO và RPO trước khi đo. So đơn node với tải tăng dần, log lớn và thiết bị offline qua lần restore.
- [ ] Ghi bảng giữ hoặc thử từng phương án kèm số đo và điều kiện xét lại. Nếu thử snapshot, kiểm tra ghi đồng thời và retry qua ranh giới. Mở spec tiếp theo trước khi bật thay đổi.

## Bằng chứng

AC-17 chưa chạy. Ghi ngày, phiên bản, môi trường, dữ liệu, kết quả mong đợi và thực tế cùng liên kết báo cáo tại đây.
