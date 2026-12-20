# 004 · Lưu ngoại tuyến và khôi phục dữ liệu

Lưu khi mất mạng, mở lại sau khi thoát, xử lý lỗi ghi và chuyển dữ liệu giữa các phiên bản.

[Danh mục](../README.md) · [Kế hoạch](plan.md) · [Tiêu chí nghiệm thu](#tiêu-chí-nghiệm-thu)

Khi khởi động lại sau khi nhận xác nhận lưu, đối chiếu văn bản và ảnh với trạng thái đã lưu cuối cùng.

## Hành vi khi làm việc offline

- Có thể soạn, tìm kiếm và mở lại ghi chú khi mất mạng. Tìm kiếm tiếng Việt hỗ trợ truy vấn không dấu.
- Chỉ báo đã lưu sau khi core xác nhận. Sau khi dừng tiến trình và mở lại, nội dung đã xác nhận phải còn đầy đủ. Nếu ghi thất bại, giữ thay đổi chưa lưu trong phiên để người dùng thử lại.
- Ghi chú khóa chỉ cho phép tìm theo tiêu đề. Khi khóa lại, nội dung và tệp đính kèm phải được ẩn.

Xem [mô hình dữ liệu, lưu trữ và khôi phục](../../architecture/storage.md).

## Tiêu chí nghiệm thu

Mỗi mã áp dụng cho toàn bộ điều kiện nghiệm thu của task tương ứng.
- **AC-01** — [M1.1 · Dữ liệu cục bộ và migration SQLite](task-001-local-storage-and-migrations.md#tiêu-chí-nghiệm-thu)
- **AC-02** — [M1.2 · CRDT và lưu editor bền vững](task-002-persistent-crdt-editor.md#tiêu-chí-nghiệm-thu)
- **AC-03** — [M1.8 · Nghiệm thu MVP macOS và bàn giao M2](task-003-macos-offline-acceptance.md#tiêu-chí-nghiệm-thu)
- **AC-04** — [M1 Windows · MVP offline](task-004-m1-windows-offline.md#tiêu-chí-nghiệm-thu)
- **AC-05** — [M2.1 · Build Windows và FFI offline](task-005-windows-build-and-offline-ffi.md#tiêu-chí-nghiệm-thu)
- **AC-06** — [M2.5 · Fixture chung và tương thích hai chiều](task-006-desktop-fixtures-and-compatibility.md#tiêu-chí-nghiệm-thu)
- **AC-07** — [M2.6 · Lưu bền vững và phục hồi desktop](task-007-desktop-durability-and-recovery.md#tiêu-chí-nghiệm-thu)
- **AC-08** — [M2.7 · Đo hiệu năng và nghiệm thu desktop](task-008-desktop-performance-and-acceptance.md#tiêu-chí-nghiệm-thu)
- **AC-09** — [MAC.1 — Client offline và editor](task-009-macos-desktop-offline.md#tiêu-chí-nghiệm-thu)
