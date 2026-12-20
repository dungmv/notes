# 001 · Task 026 · Tìm kiếm tiếng Việt trên kho lớn

**P2 · Chưa bắt đầu** · [AC-26](./spec.md#ac-26--tìm-kiếm-tiếng-việt-trên-kho-lớn) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/storage.md#đo-tìm-kiếm)

## Phạm vi và phụ thuộc

Đo truy vấn và hiển thị kết quả trên hai desktop. Chỉ điều chỉnh chỉ mục khi có sai lệch hoặc nút thắt đã đo.

Phụ thuộc [002/43 · Phản hồi khi gõ và lưu](../002-note-editing/task-043-incremental-editor.md), [006/14 · Dọn dữ liệu đã gửi](../006-device-sync/task-014-outbox-retention.md).

## Nghiệm thu AC-26

- [ ] Lập bộ đáp án gồm Đà Nẵng, da nang, NFC/NFD, trùng tiêu đề, ghi chú đã xóa và từ chỉ có trong thân bài khóa. So ID trước và sau sửa, khóa và đồng bộ.
- [ ] Đo 100 truy vấn theo từng chế độ cache, p50/p95 đến khi thấy kết quả. So với mốc thử 100 ms và ghi riêng thời gian SQL.
- [ ] Chạy `cargo test -p notes-app --test offline`. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.

## Bằng chứng

AC-26 chưa chạy. Ghi ngày, phiên bản, môi trường, dữ liệu, kết quả mong đợi và thực tế cùng liên kết báo cáo tại đây.
