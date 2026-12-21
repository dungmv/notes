# 006 · Kế hoạch đồng bộ giữa các thiết bị

[Đặc tả](spec.md) · [Danh mục](../README.md)

## Thứ tự triển khai

**P1 ngày 21/12/2026 · 3/3 task đã triển khai một phần, 0/3 đủ điều kiện đóng.** Chạy theo thứ tự 006/13 → 002/43 → 006/14. Hồi quy `cargo test --offline --locked --release --workspace --features notes-ffi/c-editor` đạt 52 test, 6 test bỏ qua mặc định. Đã chạy riêng ba benchmark P1. WinUI Debug x64 đạt 8/8 ca offline và 7/7 ca HTTP loopback. Còn P0, client cũ thực tế, server thật và nghiệm thu hai nền tảng.

Theo yêu cầu triển khai P1 trước khi P0 hoàn tất, kiểm tra riêng từng phần bằng kho tạm và transport giả. Giữ các phụ thuộc P0 cho nghiệm thu liên phiên bản, phục hồi thật và phát hành. Không xóa nguồn phát lại cuối cùng.

Ngày 21/12/2026 · **Đang thực hiện** · 0/11 task mới. [Kiến trúc](../../architecture/README.md#các-quyết-định-sau-rà-soát) · [Editor](../002-note-editing/plan.md#kế-hoạch-bổ-sung) · [Tìm kiếm](../001-note-library-and-search/plan.md#kế-hoạch-bổ-sung).

Thực hiện theo thứ tự bên dưới. Phụ thuộc bắt buộc ghi trong từng task. AC-11 có thể thử với kho ảnh hợp lệ trước AC-12. Chỉ đóng P0 sau khi chạy lại ca phục hồi với cả ba thay đổi. Các mốc lịch sử giữ nguyên bằng chứng cũ.

1. **P0** · [006/10 · Tách kho khi đổi tài khoản](task-010-account-stores.md)
2. **P0** · [006/11 · Đối soát sau phục hồi](task-011-restore-reconcile.md)
3. **P0** · [006/12 · Xác nhận đúng tệp đính kèm](task-012-blob-integrity.md)
4. **P1** · [006/13 · Đồng bộ phần thay đổi](task-013-incremental-updates.md)
5. **P1** · [002/43 · Phản hồi khi gõ và lưu](../002-note-editing/task-043-incremental-editor.md)
6. **P1** · [006/14 · Dọn dữ liệu đã gửi](task-014-outbox-retention.md)
7. **P2** · [006/15 · Giảm lượt kiểm tra khi nhàn rỗi](task-015-adaptive-polling.md)
8. **P2** · [006/16 · Giới hạn dung lượng mỗi lượt truyền](task-016-bounded-sync.md)
9. **P2** · [002/44 · Giảm dữ liệu qua FFI](../002-note-editing/task-044-ffi-patches.md)
10. **P2** · [001/26 · Tìm kiếm tiếng Việt trên kho lớn](../001-note-library-and-search/task-026-vietnamese-search.md)
11. **P3** · [006/17 · Đánh giá nhu cầu mở rộng](task-017-scale-decision.md)

## Kế hoạch bổ sung

Ngày 21/12/2026 · **Đang thực hiện** · 0/8 task mới của nhóm. [Tiêu chí bổ sung](spec.md#tiêu-chí-bổ-sung) · [Thứ tự chung](#thứ-tự-triển-khai).

Hiện còn rủi ro đổi chủ kho, phục hồi lùi mốc và xác nhận blob theo kích thước. Chuẩn bị hai client, hai tài khoản và bản sao dịch vụ có thể phục hồi. Đo trên log lớn trước khi quyết định mở rộng. Ghi phiên bản, thiết bị, dữ liệu, lệnh, kết quả trước và sau trong từng task.

| Task | AC | Trạng thái | Bằng chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- | --- |
| P0 · [006/10 · Tách kho khi đổi tài khoản](task-010-account-stores.md) | [AC-10](spec.md#ac-10--tách-kho-khi-đổi-tài-khoản) | Chưa bắt đầu | Chưa chạy | Tạo A và B cùng email trên hai máy chủ, thêm B khác trên cùng máy chủ |
| P0 · [006/11 · Đối soát sau phục hồi](task-011-restore-reconcile.md) | [AC-11](spec.md#ac-11--đối-soát-sau-phục-hồi) | Chưa bắt đầu | Chưa chạy | Backup ở 800, đồng bộ tới 1000 rồi restore |
| P0 · [006/12 · Xác nhận đúng tệp đính kèm](task-012-blob-integrity.md) | [AC-12](spec.md#ac-12--xác-nhận-đúng-tệp-đính-kèm) | Chưa bắt đầu | Chưa chạy | Thử tệp đúng, sai một byte, thay object tạm giữa kiểm tra và công bố, hai yêu cầu hoàn tất đồng thời và mất phản hồi |
| P1 · [006/13 · Đồng bộ phần thay đổi](task-013-incremental-updates.md) | [AC-13](spec.md#ac-13--đồng-bộ-phần-thay-đổi) | Đang thực hiện | 21 test đạt, payload giảm 49,9% | Xác minh client cũ và AC-11, AC-12 |
| P1 · [006/14 · Dọn dữ liệu đã gửi](task-014-outbox-retention.md) | [AC-14](spec.md#ac-14--dọn-dữ-liệu-đã-gửi) | Đang thực hiện | 1.000 lượt sửa, retry và ảnh sau undo/redo đạt | Diễn tập AC-11 sau dọn trên hai desktop |
| P2 · [006/15 · Giảm lượt kiểm tra khi nhàn rỗi](task-015-adaptive-polling.md) | [AC-15](spec.md#ac-15--giảm-lượt-kiểm-tra-khi-nhàn-rỗi) | Chưa bắt đầu | Chưa chạy | Dùng đồng hồ giả chạy 15 phút nhàn rỗi, so số request với lịch cũ |
| P2 · [006/16 · Giới hạn dung lượng mỗi lượt truyền](task-016-bounded-sync.md) | [AC-16](spec.md#ac-16--giới-hạn-dung-lượng-mỗi-lượt-truyền) | Chưa bắt đầu | Chưa chạy | Thử giới hạn trừ một, bằng và cộng một byte, hai push đồng thời, ID trùng khác dữ liệu và lịch sử lớn |
| P3 · [006/17 · Đánh giá nhu cầu mở rộng](task-017-scale-decision.md) | [AC-17](spec.md#ac-17--đánh-giá-nhu-cầu-mở-rộng) | Chưa bắt đầu | Chưa chạy | Chốt tải, ngân sách request, độ trễ, thời gian bootstrap, RTO và RPO trước khi đo |

Đăng nhập, khôi phục tài khoản, quản lý thiết bị và đồng bộ thay đổi cùng tệp đính kèm qua API. Hai thiết bị cùng chỉnh sửa ngoại tuyến phải hội tụ sau khi kết nối lại.

## Task theo tính năng

Đối chiếu từng mã với [tiêu chí nghiệm thu](spec.md#tiêu-chí-nghiệm-thu). Phạm vi, phụ thuộc, cách kiểm tra và kết quả nằm trong từng task.
- AC-01 · [M3-W.1 · FFI đồng bộ và kho khóa an toàn Windows](task-001-sync-ffi-and-secure-storage.md)
- AC-02 · [M3-W.2 · Giao diện đăng nhập E2EE, phục hồi và quản lý thiết bị](task-002-auth-recovery-and-device-ui.md)
- AC-03 · [M3-W.3 · Vòng lặp đồng bộ, lịch kích hoạt Windows và chỉ báo trạng thái](task-003-sync-engine-and-ui-triggers.md)
- AC-04 · [M3-W.4 · Cập nhật giao diện trực tiếp và bảo toàn IME khi merge](task-004-live-merge-and-conflict-ux.md)
- AC-05 · [M3-W.5 · Đồng bộ blob mã hóa và kiểm thử bền vững trên Windows](task-005-encrypted-blobs-and-offline-durability.md)
- AC-06 · [M3-W.6 · Nghiệm thu đồng bộ hai thiết bị và bảo mật trên Windows](task-006-two-device-e2ee-acceptance.md)
- AC-08 · [MAC.2 — Đồng bộ, bảo mật và tính năng desktop](task-008-macos-desktop-features.md)
- AC-09 · [M4-W.7 · Diễn tập sao lưu/khôi phục backend và quyết định compaction](task-009-backend-backup-restore-and-compaction-decision.md)

## Lịch sử triển khai

Các mốc trước đây có thể bao gồm nhiều tính năng. Trạng thái và kết quả dưới đây được ghi nhận tại thời điểm thực hiện.

## M3 · Đồng bộ E2EE trên nền tảng Windows

### Mục tiêu

Hoàn thiện trải nghiệm đồng bộ mã hóa đầu cuối (E2EE) hai thiết bị trên client Windows (WinUI 3 / Windows App SDK) kết nối tới backend self-host (Spring Boot + PostgreSQL + MinIO/S3). Người dùng có thể đăng ký, đăng nhập, bật đồng bộ cho kho ghi chú offline hiện có, đồng bộ ghi chú thường (rich text, checklist, thư mục, ảnh đính kèm, ghim, xóa/khôi phục) một cách an toàn và hội tụ với thiết bị thứ hai.

Phạm vi M3 trên Windows tập trung vào ghi chú thường (không bao gồm Locked Notes và đồng bộ Locked Notes, vốn thuộc M4 và `TD-003`). Toàn bộ logic mật mã (`notes-crypto`) và máy trạng thái đồng bộ (`notes-sync`) nằm trong Rust core; lớp WinUI 3 đảm nhiệm giao tiếp FFI bất đồng bộ, lưu khóa an toàn qua Windows DPAPI / `PasswordVault`, kích hoạt lịch đồng bộ theo vòng đời cửa sổ/mạng Windows và cập nhật giao diện trực tiếp mà không làm gián đoạn bộ gõ tiếng Việt.

[Roadmap M3](../../roadmap.md#m3--beta-đồng-bộ-e2ee) · [Giao thức đồng bộ](../../architecture/sync.md#04-đồng-bộ-hóa--bảo-mật) · [Đặc tả E2EE](../../architecture/security.md#07-đặc-tả-mã-hóa-đầu-cuối-end-to-end-encryption--e2ee) · [Backend Spring Boot](../../architecture/backend.md#06-backend-service-java--spring-boot)

### Điểm xuất phát và phụ thuộc

- **Từ M2 Windows**: Đã có ứng dụng WinUI 3 (`clients/windows/Notes`) giao tiếp `notes_ffi.dll` qua `LibraryImport` và `SafeHandle` (`OfflineSession.cs`), hỗ trợ offline đầy đủ theo [biên bản M2 Windows](../004-offline-saving-and-recovery/m2-windows-acceptance.md). Còn các nợ kỹ thuật `TD-007` (CI/kiến trúc), `TD-008` (trimming/binding), `TD-009` & `TD-014` (staging toàn tài liệu và lưu đồng bộ trên UI thread).
- **Phụ thuộc chéo ngoài client Windows**:
  - Rust core đã có `notes-crypto` (Argon2id, HKDF, XChaCha20-Poly1305, STREAM AEAD, zeroize) và `notes-sync` (outbox, push/pull, retry backoff, blob presigned upload/download) cùng hợp đồng FFI bất đồng bộ / event callback (`notes-ffi`).
  - Backend self-host một node (Spring Boot + PostgreSQL + MinIO) đã sẵn sàng các endpoint auth, key bundle, recovery (`TD-005`), device management, sync push/pull và blob presign.
  - Để chạy nghiệm thu hai thiết bị đầy đủ, cần một thiết bị thứ hai (macOS hoặc máy Windows thứ hai) cùng kết nối vào backend self-host.

[Kế hoạch M2](../004-offline-saving-and-recovery/plan.md#m2--windows-offline-và-nghiệm-thu-desktop-chung) · [Kiến trúc FFI](../../architecture/rust-ffi.md#01-kiến-trúc-hệ-thống--ffi-bridge) · [Sổ nợ kỹ thuật](../../technical-debt.md)

### Trình tự triển khai

| Task | Kết quả | Phụ thuộc chính |
| --- | --- | --- |
| [M3-W.1 · FFI đồng bộ và kho khóa Windows](task-001-sync-ffi-and-secure-storage.md) | Hợp đồng FFI bất đồng bộ, event callback về `DispatcherQueue`, lưu `AMK`/token bằng DPAPI | M2.1, `notes-ffi` có API sync & sự kiện |
| [M3-W.2 · Đăng nhập, phục hồi và thiết bị](task-002-auth-recovery-and-device-ui.md) | UI đăng ký/đăng nhập E2EE, Recovery Key, đổi mật khẩu, quản lý thiết bị, bootstrap outbox | M3-W.1, Backend auth/keys/devices, `TD-005` |
| [M3-W.3 · Vòng lặp đồng bộ và lịch kích hoạt](task-003-sync-engine-and-ui-triggers.md) | Nút **Đồng bộ ngay**, trạng thái tách biệt với **Đã lưu**, polling 15s, hook cửa sổ/mạng Windows | M3-W.1, M3-W.2 |
| [M3-W.4 · Cập nhật trực tiếp và giữ IME](task-004-live-merge-and-conflict-ux.md) | Áp delta từ server vào sidebar/list/editor đang mở, giữ vùng chọn và composition IME | M3-W.1, M3-W.3, M2.3 |
| [M3-W.5 · Blob mã hóa và bền vững đồng bộ](task-005-encrypted-blobs-and-offline-durability.md) | Upload/download ảnh STREAM AEAD, kill tiến trình giữa chừng, retry và phân trang trên Windows | M3-W.3, M3-W.4, Backend blob/sync |
| [M3-W.6 · Nghiệm thu hai thiết bị và bảo mật](task-006-two-device-e2ee-acceptance.md) | Hội tụ hai thiết bị, đo độ trễ end-to-end, kiểm tra bảo mật & cập nhật `technical-debt.md` | M3-W.2 – M3-W.5, thiết bị thứ hai |

### Điều kiện đóng mốc (phần Windows)

- Windows client kết nối được tới bản self-host (Spring Boot + PostgreSQL + MinIO) qua HTTPS/TLS; đăng ký, đăng nhập, xuất/nhập Recovery Key, đổi mật khẩu, phục hồi tài khoản (`TD-005`) và thu hồi thiết bị hoạt động đúng.
- Khi bật đồng bộ lần đầu trên kho dữ liệu offline M2, toàn bộ ghi chú thường, thư mục và ảnh hiện có được đưa vào outbox và đồng bộ thành công.
- Kiểm chứng hội tụ hai thiết bị (Windows ↔ macOS hoặc Windows ↔ Windows) sau khi sửa offline: cả hai hiển thị cùng nội dung, định dạng, checklist, ảnh và trạng thái thư mục/ghim/xóa; các chỉnh sửa độc lập ở vùng khác nhau được giữ nguyên.
- Thao tác cập nhật từ sync không làm mất composition của bộ gõ tiếng Việt (Telex/UniKey) hoặc reset buffer đang soạn trên `RichEditBox`.
- Vượt qua các ca bền vững trên Windows: mất mạng giữa chừng, retry sau mất phản hồi HTTP, pull phân trang, và dừng tiến trình WinUI ngay sau ACK cục bộ hoặc giữa lượt sync.
- Ghi nhận đầy đủ số đo độ trễ đồng bộ (từ lúc thiết bị A xác nhận đã lưu đến lúc thiết bị B hiển thị khi B đang mở và khi B vừa quay lại app), số lượt pull rỗng (`TD-004`), cấu hình máy/OS/build và cập nhật trạng thái các mục liên quan trong [sổ nợ kỹ thuật](../../technical-debt.md).
