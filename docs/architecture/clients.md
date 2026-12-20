# Tích hợp ứng dụng native

[Kiến trúc hệ thống](README.md) · [Đặc tả và nghiệm thu](../specs/007-installation-and-updates/spec.md)

Các mục bên dưới mô tả tích hợp dự kiến theo nền tảng. Xem [cấu hình hiện tại](README.md#3-hiện-trạng-và-định-hướng) và [kiểm thử desktop](../specs/007-installation-and-updates/spec.md#chiến-lược-kiểm-thử-testing-strategy).

## macOS

- **Editor** dùng một `NSTextView` TextKit 2 cho mỗi ghi chú, kết nối với `notes-core` qua `NotesCoreFFI.xcframework`. [Canvas và tiêu chí nghiệm thu](../specs/002-note-editing/spec.md#canvas-soạn-thảo-liền-mạch-single-canvas-editing)
- **Dịch vụ hệ thống**: Touch ID (`LocalAuthentication` + Keychain), Spotlight indexing (tùy chọn), Share Extension, Quick Note window.
- **Phân phối**: DMG / Mac App Store (lưu ý App Sandbox entitlements cho thư mục dữ liệu và Network client).

## Windows

- **Công nghệ**. C# trên .NET 11, WinUI 3 và P/Invoke qua C ABI của notes_ffi.dll. Xem [lớp tích hợp](../../clients/windows/Notes/OfflineSession.cs).
- **Tích hợp hệ thống**:
    - **Windows Hello**: `UserConsentVerifier` + `PasswordVault` / DPAPI để mở khóa Locked Notes.
    - **System Tray / Quick Note**: Phím tắt toàn cục (ví dụ `Win+Alt+N`) mở cửa sổ Quick Note.
    - **Đóng gói**: MSIX package (hỗ trợ auto-update và Microsoft Store).

## 3. Kế hoạch Mở rộng Tương lai

### 3.1. Linux Client (Phase 4+)
- **Đề xuất công nghệ**: **GTK4 + libadwaita** viết bằng **Rust (`gtk4-rs`)**.
  - **Lợi thế lớn**: Vì UI cũng viết bằng Rust, client Linux có thể **import trực tiếp crate `notes-app`**, không cần lớp FFI hay serialize dữ liệu trung gian.
  - Tích hợp `libsecret` (GNOME Keyring / KWallet) để lưu khóa bảo mật.
  - Đóng gói dưới dạng **Flatpak** (Flathub) và AppImage.

### 3.2. Mobile Clients: iOS & Android (Phase 4+)
- **iOS / iPadOS (SwiftUI)**:
  - Tái sử dụng 100% Swift package `NotesCore` từ macOS.
  - Chuyển từ 3-pane sang `NavigationStack` (iPhone) và `NavigationSplitView` (iPad).
  - Tận dụng Face ID / Touch ID và Share Sheet.
- **Android (Jetpack Compose + Kotlin)**:
  - Dùng UniFFI Kotlin bindings + `libnotes_ffi.so` biên dịch qua `cargo-ndk` (cho `arm64-v8a`, `armeabi-v7a`, `x86_64`).
  - Bảo mật qua `BiometricPrompt` + Android Keystore.
