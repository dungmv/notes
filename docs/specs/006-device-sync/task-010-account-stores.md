# 006 · Task 010 · Tách kho khi đổi tài khoản

**P0 · Đang thực hiện** · [AC-10](./spec.md#ac-10--tách-kho-khi-đổi-tài-khoản) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/storage.md#kho-theo-tài-khoản)

## Phạm vi và phụ thuộc

TD-050. Chuyển kho cũ, phiên Rust, khóa OS và worker của hai client.

Bắt đầu từ kho cũ có dữ liệu và bản sao lưu riêng cho kiểm thử. Không phụ thuộc task mới khác.

## Nghiệm thu AC-10

- [ ] Tạo A và B cùng email trên hai máy chủ, thêm B khác trên cùng máy chủ. Ngắt mạng khi A lưu, đổi kho lúc có callback trễ. Kiểm tra danh sách, FTS, preview, blob và log thao tác từng tài khoản.
- [ ] Dừng giữa migration rồi mở lại. Kho chưa rõ chủ vẫn riêng, lỗi lưu giữ bản nháp, kho A không bootstrap lại sau đăng nhập.
- [ ] Chạy `cargo test -p notes-app --test sync`. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.

## Bằng chứng

**21/12/2026 · Windows x64 · Rust Release**

- `cargo test --offline --locked --release -p notes-app --test sync` đạt 6 ca. Ca profile_binding kiểm tra đăng xuất khi còn mục chờ, sửa offline, đổi email, đổi đường dẫn máy chủ, mở lại kho, callback từ client khác, retry và metadata mâu thuẫn. A trở lại chỉ gửi hai thay đổi chưa ACK.
- Windows x64 Debug build sạch, `--verify-m1` đạt 8/8 và `--verify-m3` loopback đạt 7/7. Cần thử chuyển kho thật và lỗi lúc chuyển trên hai desktop. Chưa có môi trường chạy macOS.
- Di chuyển tại chỗ trong giao dịch mở kho, giữ nguyên đường dẫn kho đầu tiên. Kho khác có DB, blob và khóa riêng. Email chỉ tra thư mục, user_id và endpoint mới quyết định quyền gắn phiên.
