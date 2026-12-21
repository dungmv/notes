# 006 · Task 013 · Đồng bộ phần thay đổi

**P1 · Đang thực hiện** · [AC-13](./spec.md#ac-13--đồng-bộ-phần-thay-đổi) · [Kế hoạch](./plan.md#kế-hoạch-bổ-sung) · [Thiết kế](../../architecture/sync.md#tương-thích-update)

## Phạm vi và phụ thuộc

Giai đoạn tương thích dùng update yrs v1 mà client hiện tại đã đọc được, kiểm tra thêm cơ sở ở client mới. Chưa bật định dạng yêu cầu nâng cấp thiết bị trước khi đạt AC-11 và AC-12.

TD-052. Thay đường lưu và bootstrap trong notes-app, cập nhật notes-sync và kiểm tra tương thích các phiên bản.

Phụ thuộc [006/11 · Đối soát sau phục hồi](task-011-restore-reconcile.md), [006/12 · Xác nhận đúng tệp đính kèm](task-012-blob-integrity.md).

## Nghiệm thu AC-13

- [x] So cùng 100 lần chèn một ký tự vào tài liệu 130.000 byte trước và sau. Ghi tổng byte gửi, byte mỗi lần lưu, số lần gửi snapshot và thời gian thiết bị mới tải kho.
- [ ] Thử trùng, đảo thứ tự, thiếu cơ sở và client cũ. So nội dung, metadata, ảnh sau replay. Không tiến cursor khi thiếu cơ sở.
- [ ] Chạy `cargo test -p notes-app --test sync` và `./mvnw.cmd test` trong backend cho phần Java. Đối chiếu ca trên với Windows và macOS, ghi lỗi và kết quả từng nền tảng.
- [ ] Khi đổi API, dùng [skill Zest](../../../.agents/skills/zest/SKILL.md), cập nhật [collection](../../../api/collections/) và [hướng dẫn](../../../api/README.md) cùng thay đổi. Đối chiếu controller, DTO, auth, YAML, JSON, biến và thứ tự request. Chạy mẫu thành công và lỗi với dữ liệu giả.

## Bằng chứng

**Nghiệm thu lại 21/12/2026 sau P0.** Backend thật đạt live_backend và WinUI M3 6/6. Sau restore, thiết bị mới đọc được ảnh và nội dung. 100 lần sửa vẫn gửi 23.434.036 byte Base64, một snapshot ban đầu, replay 666,9 ms. Chưa chứng minh replay nhanh hơn. Reader v1 chỉ kiểm tra payload. Client cũ thiếu header epoch nhận 428 ở cấu hình mặc định.

**21/12/2026 · Windows x64 · Rust Release**

Hồi quy cuối đạt 5/5 test sync mặc định. Test reader v1 bỏ qua vector mới và áp update lên Doc. WinUI Debug x64 `--verify-m3` đạt 7/7 với HTTP loopback sau khi sửa kỳ vọng bootstrap từ ít nhất hai bản ghi thành đúng một cho một ghi chú không ảnh. Có thử mất mạng, lỗi HTTP, hai thiết bị và hoãn merge lúc mô phỏng composition. Benchmark cuối giữ mức 23.434.036 byte và replay 488,4 ms.

- `cargo test --offline --locked --release -p notes-app --test sync --test editor --test offline` đạt 3 sync, 9 editor, 9 offline. Mock kiểm tra trang thiếu cơ sở, thứ tự sai, phát lặp, hai sửa độc lập, ảnh và recovery. Ở lượt đầu chưa kiểm chứng client cũ thực tế hoặc server thật. Không sửa endpoint hay Java.
- `cargo test --offline --locked --release -p notes-app --test sync measure_sync_edits -- --ignored --nocapture` dùng 100 lần chèn vào 130.000 byte, kho tạm và hai Rust client. Trước và sau lần lượt 46.767.564 và 23.434.036 byte Base64 của envelope, trung bình 467.675 và 234.340 byte/lần, không tính HTTP. Bootstrap ban đầu giảm từ hai bản ghi chứa snapshot xuống một. Pull toàn bộ vào kho mới 476,0 → 514,3 ms trong một lượt, chưa chứng minh giảm độ trễ.
- Chưa đóng AC-13. Cần kiểm tra tương thích hai phiên bản thật, hai desktop và xử lý layout còn chứa văn bản. Phần triển khai ở notes-app do notes-sync chỉ chuyển envelope.
