# 04. Đồng bộ hóa & Bảo mật

[Kiến trúc hệ thống](README.md) · [Đặc tả và nghiệm thu](../specs/006-device-sync/spec.md)

## Phục hồi đồng bộ

**Đã triển khai 21/12/2026.** Mỗi lượt đọc status trước push. SQLite lưu `sync_owner.epoch` và cursor trong cùng giao dịch với trang. `sync_history` lưu thứ tự và ID, tham chiếu outbox cho thao tác cục bộ và giữ envelope cho thao tác từ xa. Lịch sử trước nâng cấp có thể thiếu nguồn để phục hồi nếu server đã mất dữ liệu.

Nếu [thế hệ server](backend.md#thế-hệ-dữ-liệu) đổi, kho cũ có cursor chưa gắn thế hệ hoặc server lùi mốc, dừng gửi bình thường. Giữ hàng đợi và bản sao cục bộ trong suốt đối soát.

1. Đọc lịch sử thế hệ mới từ đầu vào vùng tạm, kiểm tra từng trang, so sánh ID thao tác đã nhận, metadata, dấu xóa và blob thực có. Không dùng riêng số thứ tự để suy ra dữ liệu trùng.
2. Kiểm tra ảnh, bù object thiếu trước khi phát lại thao tác thiếu theo thứ tự cũ. Dùng đúng ID và envelope gốc, kể cả thao tác đã ACK. Gửi tiếp các mục đang chờ.
3. Kéo lại toàn bộ vào RAM, kiểm tra tham chiếu, hợp nhất và commit thế hệ cùng cursor và dữ liệu. Gián đoạn thì đọc lại từ đầu, server khử trùng theo ID. Nếu thiếu nguồn hoặc sai thế hệ, không công bố cursor mới. Không thể tái tạo thay đổi không còn trên bất kỳ thiết bị hay bản sao nào.

## Tương thích update

**Hiện tại, 21/12/2026.** Giữ `note_crdt_update` với `crdt_state_b64` là update yrs v1. Có `base_vector_b64` khi chỉ gửi chênh lệch, thiếu trường này ở snapshot cũ. Client mới kiểm tra đủ các clock cơ sở và từ chối commit trang nếu còn phụ thuộc chưa giải quyết. Khi hai bên sửa văn bản, dựng nội dung theo Y.Text của ID khối trong layout thắng. Chưa xử lý toàn bộ xung đột cấu trúc. Đã thử reader theo cấu trúc v1, chưa nghiệm thu bản phát hành cũ. Giao thức HTTP yêu cầu [epoch](backend.md#thế-hệ-dữ-liệu) ngay cả khi đọc payload v1.

**P1 dự kiến.** Phiên bản payload mới phân biệt snapshot và update gia tăng. Đọc được lịch sử cũ, kiểm tra khả năng đọc của mọi thiết bị còn hiệu lực trước khi bật ghi mới theo tài khoản. Khi còn client cũ, tiếp tục ghi dạng cũ. Sau chuyển đổi, chặn client không tương thích trước khi tiến cursor. Update thiếu cơ sở phải tải lại cơ sở hoặc dừng trang. Giữ ID thao tác qua retry và kiểm tra áp dụng lặp, đảo thứ tự, hội tụ sau offline.

## Lịch thích ứng

**P2 dự kiến thay nhịp cố định ở §1.3.** Thử các khoảng 15, 30, 60 giây sau các lượt thành công rỗng liên tiếp, đặt lại 15 giây khi có thay đổi. Trigger thủ công, trở lại foreground, có mạng và lưu mới đánh thức lịch ngay. Giữ một lượt đang chạy và một yêu cầu tiếp theo khi cần. Tách backoff lỗi tạm thời khỏi lịch nhàn rỗi. Tạm dừng timer khi offline hoặc chạy nền.

## 1. Kiến trúc Đồng bộ (Offline-First Sync Engine)

Ghi chú vẫn dùng được khi mất mạng. Client chủ động đồng bộ qua HTTPS REST khi đang hoạt động hoặc khi người dùng yêu cầu. Lượt đồng bộ chạy bất đồng bộ với editor.

### 1.1. Sync Protocol (Backend-Agnostic)
`notes-sync` định nghĩa một trait `SyncTransport` để có thể cắm nhiều backend khác nhau:
- **Spring Boot Backend (Mặc định, không vendor lock-in)**: Sử dụng **Java 21+ / Spring Boot 4.x + PostgreSQL** (lưu sync deltas/metadata) + **S3-compatible Storage / MinIO** (lưu encrypted blobs). Xem chi tiết tại [Backend Service (Java / Spring Boot)](backend.md#06-backend-service-java--spring-boot).
- **Object Storage / WebDAV** (tùy chọn serverless-less sync qua manifest + delta files).

### 1.2. Luồng Đồng bộ (Sync Loop)

Client thực hiện push rồi pull trong cùng lượt đồng bộ. Push gửi các thay đổi cục bộ đã commit. Pull đọc các thay đổi đã commit trên server.

1. **Local mutation**. Lưu thay đổi tài liệu cùng outbox trong [transaction cục bộ](storage.md#31-lưu-bền-vững-và-khôi-phục). `seq` trong outbox là thứ tự cục bộ.
2. **Push**. Đọc các mục chưa đồng bộ, bảo đảm mọi blob được tham chiếu đã upload và xác nhận, rồi gửi delta với `client_op_id` ổn định. Khi nhận phản hồi, đánh dấu từng mục tương ứng với biên nhận; giữ mục chưa được xác nhận để retry.
3. **Pull**. Lấy từng trang theo cursor, xác thực và áp dụng toàn bộ trang. Commit trạng thái và `last_server_cursor` trong cùng transaction cục bộ, rồi mới phát sự kiện UI. Nếu xác thực hoặc lưu thất bại, giữ nguyên cursor và báo lỗi đồng bộ.
4. **Hội tụ**. Kiểm tra từng loại thao tác ngoài nội dung CRDT, gồm di chuyển, ghim, xóa và khôi phục. Phải định nghĩa quy tắc merge trước khi đưa từng loại thao tác vào sync. Dùng fixture riêng để kiểm tra hội tụ và bảo toàn các chỉnh sửa độc lập.
5. **Compaction**. Phase 3 giữ log append-only để thiết bị mới hoặc offline lâu có thể đọc lại. Chỉ bật dọn log khi có hợp đồng snapshot, cursor và phục hồi đã kiểm thử.

### 1.3. Lịch đồng bộ trên client

- **Kích hoạt ngay** khi mở app, khi cửa sổ trở lại hoạt động hoặc khi có mạng trở lại trong lúc app đang dùng. Sau một batch sửa đã lưu cục bộ, lên lịch sync sớm để gửi outbox.
- **Polling** khi app desktop đang hoạt động và đã bật sync. Thử mặc định mỗi **15 giây** rồi điều chỉnh theo độ trễ và số request đo được. Tạm dừng polling định kỳ khi app không hoạt động hoặc mất mạng. Retry lỗi mạng tạm thời dùng backoff.
- **Đồng bộ ngay** trên thanh công cụ macOS và Windows gọi `trigger_sync()` để gửi outbox và kéo các trang mới. Nếu mất mạng, hiển thị **Chờ mạng** và giữ các thay đổi đã lưu để gửi khi kết nối lại. UI phân biệt **Đã lưu trên thiết bị** với trạng thái đồng bộ.
- **Một lượt sync tại một thời điểm** cho mỗi tài khoản trên mỗi client. Các trigger trùng nhau dùng chung lượt đang chạy. Nếu có thay đổi được commit sau khi lượt hiện tại đã chốt phần outbox cần gửi, lên lịch lượt tiếp theo. Báo hoàn tất qua `SyncStateChanged` sau khi áp dụng trang cuối và xác nhận phần outbox thuộc lượt đó.
- **Mobile** lấy lúc app trở lại foreground làm điểm kích hoạt chính. Tác vụ đồng bộ nền phụ thuộc lịch của hệ điều hành.

---

### 1.4. Đồng bộ cây thư mục và xóa thư mục

- Xóa thư mục thường ghi dấu xóa, chuyển ghi chú trực tiếp về Hộp thư và đưa thư mục con trực tiếp lên một cấp trong cùng giao dịch SQLite với outbox. Giữ nguyên ID, nội dung, ghim, khóa và trạng thái Đã xóa của ghi chú. Xóa Smart Folder chỉ gỡ bộ lọc cục bộ. Thư mục hệ thống được bảo vệ.
- Payload v1 `folder_upsert` có thêm `parent_id` và `deleted_at` tùy chọn. Dấu xóa thắng đổi tên đến muộn. Một thư mục con đến muộn dùng tổ tiên còn hiệu lực gần nhất. Ghi chú mới hoặc thao tác di chuyển đến thư mục đã xóa được đưa về Hộp thư. Thao tác di chuyển hợp lệ tới thư mục còn tồn tại vẫn đi theo quy tắc LWW của vị trí ghi chú.
- Client cũ đọc được payload v1 và nhận `note_move` tương thích cho các ghi chú đã biết tại thời điểm xóa. Nó vẫn có thể hiển thị thư mục cũ và cây con theo cách cũ. Client mới bỏ qua các lượt di chuyển có `deleted_folder_id` và áp dụng dấu xóa để xử lý cả ghi chú đến muộn. Khi mở kho v7, v8 đọc lại metadata thư mục qua cursor cũ một lần, rồi tiếp tục nhận các bản ghi mới. Trong phần lịch sử đã nhận, nội dung ghi chú và blob được giữ nguyên.

## 2. Mô hình Bảo mật & Mã hóa (Security & E2EE)

> **Đặc tả mật mã chi tiết** (Threat Model, Cipher Suite, Wire Format, AAD, Streaming Blobs, Recovery Key, Key Rotation và Kiểm thử bảo mật) được định nghĩa đầy đủ tại [Đặc tả Mã hóa Đầu cuối (End-to-End Encryption — E2EE)](security.md#07-đặc-tả-mã-hóa-đầu-cuối-end-to-end-encryption--e2ee). Dưới đây là tóm tắt tổng quan:

### 2.1. Phân tầng Bảo vệ
1. **At-Rest (Trên thiết bị)**:
   - Dùng **SQLCipher** cho kho có bật Locked Notes (kể cả FTS5 và WAL), tùy chọn cho kho ghi chú thường. Khóa lưu trong OS Secure Storage.
   - **Locked Notes**. Dùng `Note Lock Key (NLK)` tách khỏi `AMK`. Tiêu đề là một phần của bản chiếu được phép hiện; FTS5 và cache tuân theo [chính sách lưu trữ](storage.md#34-chính-sách-lưu-trữ-locked-notes).
2. **In-Transit**: Bắt buộc TLS 1.3 cho mọi kết nối sync.
3. **End-to-End Encryption (E2EE)**:
   - Toàn bộ `title`, `snippet`, `crdt_state`, `folder.name`, `tags`, và `attachments` đều được mã hóa bằng **XChaCha20-Poly1305** (kèm **AAD** ràng buộc `user_id`, `entity_id`, `client_op_id`, `key_version` và **STREAM AEAD** cho file đính kèm) tại client trước khi rời khỏi `notes-core`.
   - Server thấy ciphertext và metadata theo [mô hình đe dọa](security.md#13-giảm-thiểu-metadata-what-server-sees-vs-never-sees).

### 2.2. Quản lý Khóa (Key Management)

```text
User Passphrase
      │
      ▼  Argon2id (salt, m=64MB, t=3, p=1)
Master Secret (MS)
      │
      ├──► HKDF ──► Auth Key (AK) ──► Xác thực đăng nhập (Server không nhận MS/KEK)
      │
      └──► HKDF ──► Key Encryption Key (KEK)
                         │
                         ▼  Unwrap (hỗ trợ cả 256-bit Recovery Key)
                    Account Master Key (AMK) ──► Wrap từng Per-Entity DEK & Blob Keys

Locked Notes (độc lập):
Lock Passphrase / Biometric Secret ──► Note Lock Key (NLK) ──► Wrap Locked Note DEK
```

- **Tích hợp Biometrics của OS (Không lưu mật khẩu thô)**:
  - **macOS**: Lưu `KEK` hoặc `NLK` vào **macOS Keychain** với ACL `biometryCurrentSet` (yêu cầu **Touch ID** qua `LocalAuthentication`).
  - **Windows**: Dùng **Windows Hello (`UserConsentVerifier`)** để xác thực người dùng, sau đó giải mã khóa được bảo vệ bằng **Windows DPAPI / `Windows.Security.Credentials.KeyCredentialManager`**.
  - Rust Core **không tự gọi API sinh trắc học của OS**. Thay vào đó, Client Native thực hiện xác thực Touch ID / Windows Hello, lấy lại key material từ Secure Storage của OS, và truyền vào `notes-core` qua FFI (`unlock_with_key(bytes)`). Sau khi khóa note lại, `notes-core` gọi `zeroize` để xóa sạch key khỏi RAM.
