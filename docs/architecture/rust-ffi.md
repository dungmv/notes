# 01. Kiến trúc Hệ thống & FFI Bridge

[Kiến trúc hệ thống](README.md) · [Đặc tả chức năng](../specs/README.md)

## Chi phí FFI

**P2 dự kiến.** Giữ bốn crate, tách module trong notes-app theo trách nhiệm. Chỉ tách crate khi có nhu cầu tái sử dụng hoặc số đo build phù hợp. Đo byte, số lần gọi, cấp phát và thời gian encode/decode riêng cho C ABI và UniFFI. Trả patch kèm revision, vùng chọn và trạng thái lưu cho batch thường. Chỉ lấy snapshot khi mở hoặc cần đồng bộ lại. Giữ đường đọc cũ trong thời gian chuyển adapter, kiểm tra UTF-16 và vòng đời buffer.

## 1. Tổng quan Kiến trúc

Hệ thống tuân theo mô hình **Shared Core + Native Shells**:

```text
+-----------------------+   +-----------------------+   +-----------------------+
|   macOS (SwiftUI)     |   |  Windows (WinUI 3)    |   |  Linux / Mobile UI    |
|  AppKit + TextKit 2   |   |  C# + Windows App SDK |   | GTK4 / Compose / iOS  |
+-----------+-----------+   +-----------+-----------+   +-----------+-----------+
            |                           |                           |
            | UniFFI (Swift)            | P/Invoke qua C ABI        | Direct / UniFFI
            v                           v                           v
+-------------------------------------------------------------------------------+
|                         notes-ffi (FFI Boundary Layer)                        |
|        Commands (Sync/Async)  |  DTOs  |  Event Stream / Observer Callback    |
+-------------------------------------------------------------------------------+
|                              notes-core (Rust)                                |
|  +--------------+  +--------------+  +--------------+  +-------------------+  |
|  | notes-domain |  |  notes-crdt  |  |notes-storage |  |    notes-sync     |  |
|  +--------------+  +--------------+  +--------------+  +-------------------+  |
|  | notes-search |  | notes-crypto |  | notes-export |  |  notes-telemetry  |  |
|  +--------------+  +--------------+  +--------------+  +-------------------+  |
+-------------------------------------------------------------------------------+
```

---

## 2. Cấu trúc Rust Workspace

Workspace hiện tại có bốn crate, xem [cấu hình đang dùng](README.md#3-hiện-trạng-và-định-hướng). Sơ đồ sau mô tả cách phân tách đề xuất khi mở rộng. Các crate domain, CRDT, lưu trữ, tìm kiếm và xuất dữ liệu trong sơ đồ là các ranh giới dự kiến.

```text
notes/
├── Cargo.toml                  # Rust workspace root
├── core/
│   ├── notes-domain/           # Entities, Value Objects, Errors, Domain Rules
│   ├── notes-crdt/             # Rich-text CRDT engine (yrs / Loro wrapper), AST & Operations
│   ├── notes-storage/          # SQLite (rusqlite/sqlx), migrations, Content-Addressable Blob Store
│   ├── notes-search/           # FTS5 query builder, Vietnamese diacritic folding, Smart Folder eval
│   ├── notes-crypto/           # Argon2id, AES-256-GCM / XChaCha20-Poly1305, Key wrapping
│   ├── notes-sync/             # Sync state machine, Delta push/pull, Blob chunking, Conflict resolution
│   ├── notes-export/           # Markdown, HTML, PDF/Print AST exporters & importers
│   ├── notes-app/              # Application Service / Facade (AppCore), Tokio runtime management
│   └── notes-ffi/              # UniFFI & C-ABI bindings generation
├── clients/
│   ├── macos/                  # Xcode project (SwiftUI + AppKit)
│   ├── windows/                # Visual Studio solution (WinUI 3 / C#)
│   ├── linux/                  # (Future) GTK4 / libadwaita
│   └── mobile/                 # (Future) iOS (SwiftUI) & Android (Kotlin)
├── docs/
│   ├── architecture/
│   └── specs/
└── scripts/                    # Build scripts tạo XCFramework, DLL, bindings
```

### Trách nhiệm từng Crate

Phân công dưới đây thuộc kiến trúc mục tiêu.

- **`notes-domain`**: Không phụ thuộc I/O. Chứa `NoteId`, `FolderId`, `Tag`, `SmartFolderQuery`, `NoteMetadata`, `RichTextOp`, và các domain error.
- **`notes-crdt`**: Đóng gói thư viện CRDT (khuyến nghị **`yrs`** hoặc **`loro`**). Quản lý cấu trúc cây block/text của ghi chú, chuyển đổi giữa CRDT state ↔ `DocumentSnapshot` (JSON/Binary) ↔ `RenderBlock[]` để UI vẽ.
- **`notes-storage`**: Quản lý SQLite (WAL mode, connection pool), schema migrations, và lưu file đính kèm theo SHA-256 hash (`blobs/<hash[0..2]>/<hash>`).
- **`notes-search`**: Xây dựng chỉ mục FTS5, chuẩn hóa chuỗi tiếng Việt (tìm `"ghi chu"` khớp cả `"ghi chú"`), lọc theo `#tag`, checklist, attachment.
- **`notes-crypto`**: Xử lý mã hóa Locked Notes và E2EE Sync. Không bao giờ lưu plaintext key trên disk.
- **`notes-sync`**: Giao tiếp qua trait `SyncTransport` (HTTPS REST do client khởi tạo), quản lý sync cursor, retry backoff, và upload/download blob.
- **`notes-app`**: Điểm vào duy nhất cho mọi client (`NotesEngine`). Sở hữu một `tokio::runtime::Runtime` nội bộ để chạy I/O bất đồng bộ mà không bắt UI phải tự quản lý async runtime của Rust.

---

## 3. Chiến lược FFI (Foreign Function Interface)

### 3.1. Công cụ Binding

- **macOS & iOS (Swift)**: Dùng **Mozilla UniFFI** (`uniffi-bindgen generate --language swift`). Tạo ra `NotesCoreFFI.xcframework` (`arm64` cho macOS Apple Silicon và iOS).
- **Android (Kotlin)**: Dùng **UniFFI** (`--language kotlin`).
- **Windows (C# / WinUI 3)**:
  - [OfflineSession.cs](../../clients/windows/Notes/OfflineSession.cs) dùng P/Invoke qua C ABI của notes_ffi.dll. UniFFI C# và csbindgen là các phương án từng được xem xét.
- **Linux**: Nếu viết UI bằng `gtk4-rs` (Rust), gọi trực tiếp `notes-app` không qua FFI. Nếu dùng ngôn ngữ khác, dùng C-header từ `cbindgen`.

### 3.2. Thiết kế API qua FFI

Ví dụ dưới đây minh họa API đề xuất.

Tránh gọi FFI quá dày đặc cho từng ký tự gõ phím nếu có chi phí serialize, hoặc giữ payload nhỏ gọn (protobuf/bincode hoặc flat UniFFI records):

1. **Command API (UI → Core)**:
   - `initialize(config: EngineConfig) -> Result<NotesEngine>`
   - `list_folders() -> Vec<FolderDto>`
   - `list_notes(filter: NoteFilter, sort: SortOrder) -> Vec<NoteSummaryDto>`
   - `open_note(note_id: String) -> Result<NoteDetailDto>`
   - `apply_editor_ops(note_id: String, ops: Vec<EditorOp>) -> Result<EditorUpdateDto>` chạy bất đồng bộ qua FFI. Kết quả thành công chỉ trả về sau commit cục bộ; xem [hợp đồng lưu](storage.md#31-lưu-bền-vững-và-khôi-phục).
   - `unlock_note(note_id: String, secret: UnlockSecret) -> Result<NoteDetailDto>`
   - `trigger_sync() -> Result<()>` nhận yêu cầu **Đồng bộ ngay** và chuyển cho sync engine. Kết quả trả về xác nhận yêu cầu đã được tiếp nhận. Tiến độ và kết quả push/pull đến qua `SyncStateChanged` theo [lịch đồng bộ](sync.md#13-lịch-đồng-bộ-trên-client).
2. **Observer / Event Callback (Core → UI)**:
   - UI đăng ký một `CoreEventListener` (UniFFI callback interface).
   - Khi trạng thái đồng bộ thay đổi, hoặc một ghi chú thay đổi từ thiết bị khác, hoặc tiến trình index tìm kiếm cập nhật, Rust Core phát sự kiện:
     - `FoldersChanged`
     - `NoteListInvalidated { folder_id }`
     - `NoteContentUpdated { note_id, delta_blocks }`
     - `SyncStateChanged { state: SyncStatus }`
     - `ErrorOccurred { code, message }`

---

## 4. Threading & Async Model

Đây là yêu cầu thiết kế cho xử lý nền và phản hồi giao diện.

- **UI Thread không bao giờ bị block**: Mọi thao tác đọc/ghi DB nặng, giải mã, OCR/thumbnail, hoặc network sync đều chạy trên Tokio worker threads bên trong `notes-app`.
- **Dispatch về Main Thread**: Callback từ Rust sang Swift/C#/Kotlin luôn được gọi trên background thread của Rust. Lớp wrapper mỏng ở phía client (Swift `Actor`/`@MainActor`, C# `DispatcherQueue.TryEnqueue`) có trách nhiệm chuyển sự kiện về UI thread trước khi cập nhật Observable state.
- **Phản hồi editor và lưu dữ liệu**. UI cập nhật buffer ngay để giữ độ mượt và theo dõi phần đang chờ lưu. Core xử lý batch theo thứ tự, commit trước khi xác nhận cho UI. Có thể gom thao tác chưa gửi trong một khoảng ngắn. Khi chuyển hoặc đóng note bình thường, UI yêu cầu flush. Nếu lưu lỗi, giữ thao tác chưa lưu trong phiên để thử lại và hiện trạng thái lỗi. Bản cập nhật đến từ sync không được đặt lại toàn bộ buffer đang soạn hoặc ghi đè composition của IME.
