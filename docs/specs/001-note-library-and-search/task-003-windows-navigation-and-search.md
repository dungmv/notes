# M2.2 · Điều hướng, tổ chức và tìm kiếm trên Windows

**Phụ thuộc** — [M2.1](../004-offline-saving-and-recovery/task-005-windows-build-and-offline-ffi.md) và tập hành vi offline đã chốt ở M1.

## Phạm vi

Dựng sidebar thư mục, danh sách ghi chú và vùng editor trong WinUI. Nối các thao tác thư mục và vòng đời ghi chú theo M1 qua Rust core. Tìm toàn bộ qua FTS5 của core, tích hợp tìm trong ghi chú đang mở và điều hướng theo quy ước Windows.

## Tiêu chí nghiệm thu

- [ ] Người dùng dùng được cả chuột và bàn phím để chọn thư mục, chọn ghi chú, tạo, mở lại, di chuyển, xóa và khôi phục ghi chú. Danh sách phản ánh đúng thay đổi sau khi mở lại app.
- [x] `Ctrl+N` tạo ghi chú và đưa focus vào editor. `Ctrl+F` và `Ctrl+Shift+F` đưa focus đến tìm trong ghi chú và tìm toàn bộ tương ứng.
- [ ] Truy vấn có dấu và không dấu theo fixture M1 trả về ghi chú mong đợi. Sửa, xóa và khôi phục cập nhật kết quả tìm sau commit. Chọn kết quả mở đúng ghi chú.
- [ ] Các luồng trên chạy với mạng tắt.

M1 Windows xác nhận các phím tắt và FTS không dấu khi tắt mạng. M2 xác nhận query dấu tổ hợp sau mở lại, FTS cập nhật theo commit và khôi phục vùng chọn khi quay lại ghi chú. [Biên bản M2 Windows](../004-offline-saving-and-recovery/m2-windows-acceptance.md)

[Kế hoạch M2](../004-offline-saving-and-recovery/plan.md#m2--windows-offline-và-nghiệm-thu-desktop-chung) · [Đặc tả client Windows](../007-installation-and-updates/spec.md#windows-client-winui-3--windows-app-sdk)

[Đặc tả · AC-03](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
