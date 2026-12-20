# 006 · Task 010 · Tách kho khi đổi tài khoản

**P0 · Chưa bắt đầu** · [AC-10](./spec.md#ac-10--tách-kho-khi-đổi-tài-khoản) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/storage.md#kho-theo-tài-khoản)

## Phạm vi và phụ thuộc

TD-050. Chuyển kho cũ, phiên Rust, khóa OS và worker của hai client.

Bắt đầu từ kho cũ có dữ liệu và bản sao lưu riêng cho kiểm thử. Không phụ thuộc task mới khác.

## Nghiệm thu AC-10

- [ ] Tạo A và B cùng email trên hai máy chủ, thêm B khác trên cùng máy chủ. Ngắt mạng khi A lưu, đổi kho lúc có callback trễ. Kiểm tra danh sách, FTS, preview, blob và log thao tác từng tài khoản.
- [ ] Dừng giữa migration rồi mở lại. Kho chưa rõ chủ vẫn riêng, lỗi lưu giữ bản nháp, kho A không bootstrap lại sau đăng nhập.
- [ ] Chạy `cargo test -p notes-app --test sync`. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.

## Bằng chứng

AC-10 chưa chạy. Ghi ngày, phiên bản, môi trường, dữ liệu, kết quả mong đợi và thực tế cùng liên kết báo cáo tại đây.
