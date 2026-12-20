# 006 · Đồng bộ giữa các thiết bị

Đăng nhập, khôi phục tài khoản, quản lý thiết bị và đồng bộ thay đổi cùng tệp đính kèm qua API.

[Danh mục](../README.md) · [Kế hoạch](plan.md) · [Tiêu chí nghiệm thu](#tiêu-chí-nghiệm-thu)

## Tiêu chí bổ sung

Áp dụng cho Windows và macOS khi dùng dịch vụ đồng bộ tự lưu trữ. Ghi chú khóa vẫn chỉ dùng cục bộ. Phạm vi P3 là đánh giá trên bản sao. Xem [kế hoạch và cách kiểm tra](plan.md#kế-hoạch-bổ-sung).

### AC-10 — Tách kho khi đổi tài khoản

**AC-10 — Cho trước** A có ảnh và thay đổi chưa gửi. **Khi** đăng xuất A rồi đăng nhập B trên cùng máy hoặc đổi máy chủ, **thì** B không thấy hoặc gửi dữ liệu của A. Khi quay lại A, hàng đợi tiếp tục đúng một lần.

[Thiết kế liên quan](../../architecture/storage.md#kho-theo-tài-khoản)

### AC-11 — Đối soát sau phục hồi

**AC-11 — Cho trước** hai thiết bị đã gửi thay đổi sau bản sao lưu. **Khi** server phục hồi bản cũ, **thì** ứng dụng nhận ra lần phục hồi trước khi gửi, giữ chỉnh sửa offline và khôi phục dữ liệu còn nguồn. Thiếu nguồn đã biết phải báo chưa hoàn tất.

[Thiết kế liên quan](../../architecture/sync.md#phục-hồi-đồng-bộ)

### AC-12 — Xác nhận đúng tệp đính kèm

**AC-12 — Cho trước** một ảnh cần gửi. **Khi** dữ liệu tải lên sai dù cùng kích thước, **thì** ảnh chưa được công nhận và thay đổi liên quan vẫn chờ. Gửi lại đúng thì thiết bị thứ hai mở được ảnh duy nhất.

[Thiết kế liên quan](../../architecture/backend.md#kiểm-tra-blob)

### AC-13 — Đồng bộ phần thay đổi

**AC-13 — Cho trước** ghi chú dài có ảnh đã đồng bộ. **Khi** hai thiết bị sửa các đoạn độc lập offline rồi kết nối lại, **thì** cả hai giữ đủ sửa đổi và ảnh, lượng gửi cho sửa nhỏ giảm so với bản cũ.

[Thiết kế liên quan](../../architecture/sync.md#tương-thích-update)

### AC-14 — Dọn dữ liệu đã gửi

**AC-14 — Cho trước** kho có thay đổi đã xác nhận và thay đổi đang chờ. **Khi** dọn dữ liệu rồi mở lại, **thì** dung lượng dữ liệu thừa giảm, thay đổi chờ vẫn gửi được và các bản đã xác nhận vẫn phục hồi được khi còn nguồn.

[Thiết kế liên quan](../../architecture/storage.md#lưu-thay-đổi-gia-tăng)

### AC-15 — Giảm lượt kiểm tra khi nhàn rỗi

**AC-15 — Cho trước** ứng dụng đang mở và không có thay đổi. **Khi** để yên, **thì** số lần gọi giảm so với chu kỳ 15 giây. Khi lưu, có mạng lại hoặc chọn Đồng bộ ngay, thì ứng dụng không chờ hết chu kỳ.

[Thiết kế liên quan](../../architecture/sync.md#lịch-thích-ứng)

### AC-16 — Giới hạn dung lượng mỗi lượt truyền

**AC-16 — Cho trước** hàng đợi có nhiều ghi chú lớn. **Khi** truyền vượt giới hạn một batch, **thì** ứng dụng chia lượt, hội tụ đúng thứ tự và không gửi trùng. Một mục quá lớn phải được giữ và báo lỗi rõ.

[Thiết kế liên quan](../../architecture/backend.md#giới-hạn-giao-dịch)

### AC-17 — Đánh giá nhu cầu mở rộng

**AC-17 — Cho trước** kho lớn và thiết bị offline lâu. **Khi** đo tải và phục hồi, **thì** có kết quả về thời gian nhận thay đổi, tải lại kho và mức dữ liệu phục hồi được để quyết định riêng từng phương án mở rộng.

[Thiết kế liên quan](../../architecture/system.md#điều-kiện-mở-rộng)

Hai thiết bị cùng chỉnh sửa ngoại tuyến phải hội tụ sau khi kết nối lại.

## Hành vi đồng bộ

Khi thử lại sau lỗi mạng, cùng một thao tác chỉ được áp dụng một lần. Xem [giao thức đồng bộ](../../architecture/sync.md) và [hợp đồng dịch vụ](../../architecture/backend.md).

Ghi chú vẫn dùng được khi mất mạng. Khi có mạng trở lại, các thiết bị phải hội tụ mà không làm mất thay đổi đã lưu. Người dùng có thể chủ động đồng bộ và nhận phản hồi nếu đang offline.

Xem [lịch đồng bộ và quy tắc xử lý thư mục](../../architecture/sync.md#13-lịch-đồng-bộ-trên-client) và [thiết kế bảo mật](../../architecture/security.md).

## Kiểm thử bảo mật

Mọi thay đổi trong `notes-crypto` phải vượt qua bộ kiểm thử bắt buộc trong CI:

1. **Test Vectors (KAT)**: Xác minh khớp 100% vector chuẩn RFC cho Argon2id, HKDF-SHA256 và XChaCha20-Poly1305.
2. **Tamper & AAD Binding Tests**:
   - Đảo 1 bit bất kỳ trong `ciphertext`, `nonce`, `auth_tag` → phải thất bại.
   - Giữ nguyên `encrypted_payload` nhưng đổi `user_id`, `entity_id`, `entity_type`, `client_op_id`, hoặc `key_version` trong AAD → phải trả về `CryptoError::AuthenticationFailed`.
3. **STREAM Blob Integrity Tests**:
   - Cắt bỏ chunk cuối (truncation), hoán đổi chunk 0 và chunk 1 (reordering), hoặc nhân đôi chunk → phải bị phát hiện và từ chối.
4. **Property-Based & Fuzz Testing**:
   - `proptest` cho round-trip encrypt/decrypt + padding với kích thước từ `0 B` đến `10 MiB`.
   - `cargo-fuzz` cho bộ parse Binary Envelope và Blob Header để đảm bảo không bao giờ panic/OOM khi nhận payload độc hại từ server.
5. **No-Secret-Leak Checks**:
   - Test đảm bảo `format!("{:?}", key)` không chứa byte nào của khóa.
   - Kiểm tra với note có nội dung, tag và ảnh được lưu trước khi khóa, sau khi khóa, trong phiên mở khóa, sau khi khóa lại và sau khi mở lại app. Xác minh bản chiếu cho phép, FTS, cache, metadata attachment và dọn blob mồ côi.

## Tiêu chí nghiệm thu

Mỗi mã áp dụng cho toàn bộ điều kiện nghiệm thu của task tương ứng.
- **AC-01** — [M3-W.1 · FFI đồng bộ và kho khóa an toàn Windows](task-001-sync-ffi-and-secure-storage.md#tiêu-chí-nghiệm-thu)
- **AC-02** — [M3-W.2 · Giao diện đăng nhập E2EE, phục hồi và quản lý thiết bị](task-002-auth-recovery-and-device-ui.md#tiêu-chí-nghiệm-thu)
- **AC-03** — [M3-W.3 · Vòng lặp đồng bộ, lịch kích hoạt Windows và chỉ báo trạng thái](task-003-sync-engine-and-ui-triggers.md#tiêu-chí-nghiệm-thu)
- **AC-04** — [M3-W.4 · Cập nhật giao diện trực tiếp và bảo toàn IME khi merge](task-004-live-merge-and-conflict-ux.md#tiêu-chí-nghiệm-thu)
- **AC-05** — [M3-W.5 · Đồng bộ blob mã hóa và kiểm thử bền vững trên Windows](task-005-encrypted-blobs-and-offline-durability.md#tiêu-chí-nghiệm-thu)
- **AC-06** — [M3-W.6 · Nghiệm thu đồng bộ hai thiết bị và bảo mật trên Windows](task-006-two-device-e2ee-acceptance.md#tiêu-chí-nghiệm-thu)
- **AC-08** — [MAC.2 — Đồng bộ, bảo mật và tính năng desktop](task-008-macos-desktop-features.md#tiêu-chí-nghiệm-thu)
- **AC-09** — [M4-W.7 · Diễn tập sao lưu/khôi phục backend và quyết định compaction](task-009-backend-backup-restore-and-compaction-decision.md#tiêu-chí-nghiệm-thu)
