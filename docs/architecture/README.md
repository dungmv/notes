# Kiến trúc hệ thống Notes

Giao diện native xử lý thao tác nhập và hiển thị trên macOS và Windows. Rust quản lý tài liệu, lưu cục bộ và đồng bộ. Khi có mạng, client trao đổi thay đổi với backend qua HTTPS.

## Các quyết định sau rà soát

Ngày 21/12/2026 đã triển khai P0 và kiểm tra lại P1. Còn nghiệm thu trên hai desktop. [Thứ tự triển khai P0–P3](../specs/006-device-sync/plan.md#thứ-tự-triển-khai) bao gồm cả editor và tìm kiếm.

| Ưu tiên | Quyết định dự kiến |
| --- | --- |
| P0 | [Tách kho](storage.md#kho-theo-tài-khoản), [đối soát khi phục hồi](sync.md#phục-hồi-đồng-bộ), [kiểm tra object](backend.md#kiểm-tra-blob) |
| P1 | [Update và outbox](storage.md#lưu-thay-đổi-gia-tăng), [đường nhập liệu](editor.md#đo-và-cập-nhật-gia-tăng) |
| P2 | [Nhịp đồng bộ](sync.md#lịch-thích-ứng), [batch SQL](backend.md#giới-hạn-giao-dịch), [FFI](rust-ffi.md#chi-phí-ffi), [tìm kiếm](storage.md#đo-tìm-kiếm) |
| P3 | [Điều kiện mở rộng](system.md#điều-kiện-mở-rộng) |

[Đặc tả chức năng](../specs/README.md) · [Lộ trình](../roadmap.md) · [Hướng dẫn build](../../readme.md)

## 1. Tra cứu theo thành phần

| Tài liệu | Nội dung |
| --- | --- |
| [Tổng quan hệ thống](system.md) | Sơ đồ, trách nhiệm từng lớp, đường đi của dữ liệu và triển khai |
| [Rust core và FFI](rust-ffi.md) | Workspace, API, binding và xử lý bất đồng bộ |
| [Ứng dụng native](clients.md) | Tích hợp macOS, Windows và định hướng Linux, mobile |
| [Trình soạn thảo](editor.md) | TextKit, Rich Edit và ánh xạ vùng chọn |
| [Dữ liệu và lưu trữ](storage.md) | CRDT, SQLite, tìm kiếm, tệp đính kèm và ghi chú khóa |
| [Đồng bộ](sync.md) | Outbox, push và pull, cursor và xử lý cây thư mục |
| [Bảo mật](security.md) | Mô hình đe dọa, phân cấp khóa và định dạng dữ liệu mã hóa |
| [Backend và API](backend.md) | Spring Boot, PostgreSQL, API đồng bộ, kho blob và vận hành |

## 2. Nền tảng mục tiêu & Công nghệ

| Thành phần | Thư mục | Công nghệ |
| --- | --- | --- |
| Ứng dụng macOS | `clients/macos/` | SwiftUI, Xcode, Apple Silicon, macOS 14+ |
| Ứng dụng Windows | `clients/windows/Notes/` | WinUI 3, .NET 11, Windows App SDK |
| Core dùng chung | `core/` | Rust, Cargo workspace, UniFFI |
| Backend | `backend/` | Java 21, Spring Boot 4.1.3, Maven Wrapper |

## 3. Hiện trạng và định hướng

- [Cargo workspace](../../Cargo.toml) có bốn crate. [notes-app](../../core/notes-app/Cargo.toml) dùng yrs và rusqlite với SQLCipher. [notes-ffi](../../core/notes-ffi/Cargo.toml) cung cấp lớp giao tiếp cho client. [notes-sync](../../core/notes-sync/Cargo.toml) và [notes-crypto](../../core/notes-crypto/Cargo.toml) phụ trách đồng bộ và mật mã. Tên notes-core trong tài liệu chỉ toàn bộ lõi Rust.
- [Swift package NotesCore](../../clients/macos/Packages/NotesCore/Package.swift) dùng NotesCoreFFI.xcframework. [WinUI](../../clients/windows/Notes/Notes.csproj) dùng .NET 11 và [OfflineSession](../../clients/windows/Notes/OfflineSession.cs) gọi notes_ffi.dll.
- [Backend](../../backend/pom.xml) dùng Java và Spring Boot. Xem [cấu hình triển khai](../../backend/docker-compose.yml) và [các thành phần dịch vụ](../../backend/src/main/java/com/notes/backend/features/).
- Linux, iOS và Android thuộc [hướng mở rộng](clients.md#3-kế-hoạch-mở-rộng-tương-lai). Các chương thiết kế mô tả cả kiến trúc mục tiêu. Đối chiếu [kế hoạch và kết quả nghiệm thu](../specs/README.md) để xác định phạm vi đã triển khai.

## 4. Nguyên tắc thiết kế (Design Principles)

1. **Thin UI, Fat Core**: Lớp UI chỉ giữ trạng thái hiển thị (view state), xử lý layout, animation và native input. Mọi validate, phân loại Smart Folder, parse `#tag`, tính toán sort order, lưu trữ và sync đều thuộc về `notes-core`.
2. **Idempotent & Deterministic**: Thao tác chỉnh sửa nội dung đi qua CRDT. Kiểm thử riêng khả năng hội tụ, lưu bền vững và giữ ý định người dùng.
3. **Zero-Knowledge Security**: Mọi nội dung đồng bộ được mã hóa ở client. Locked Notes có lớp bảo vệ độc lập theo [chính sách lưu trữ](storage.md#34-chính-sách-lưu-trữ-locked-notes).
4. **Hiệu năng đo trên từng client**. Đo cold start tới khi có thể gõ, độ trễ gõ và độ trễ từ thao tác tới xác nhận lưu. Báo cáo thiết bị, hệ điều hành và bộ dữ liệu để so sánh kết quả prototype.
