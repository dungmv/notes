# 006 · Đồng bộ giữa các thiết bị

Đăng nhập, khôi phục tài khoản, quản lý thiết bị và đồng bộ thay đổi cùng tệp đính kèm qua API.

[Danh mục](../README.md) · [Kế hoạch](plan.md) · [Tiêu chí nghiệm thu](#tiêu-chí-nghiệm-thu)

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
