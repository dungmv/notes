# Notes

Monorepo cho ứng dụng ghi chú. Xem kiến trúc và lộ trình trong [đặc tả dự án](docs/specs/README.md).

| Thành phần | Thư mục | Công nghệ |
| --- | --- | --- |
| Ứng dụng macOS | `clients/macos/` | SwiftUI, Xcode, Apple Silicon, macOS 14+ |
| Ứng dụng Windows | `clients/windows/Notes/` | WinUI 3, .NET 11, Windows App SDK |
| Core dùng chung | `core/` | Rust, Cargo workspace, UniFFI |
| Backend | `backend/` | Java 21, Spring Boot 4.1.3, Maven Wrapper |

## macOS

Cần máy Mac Apple Silicon, Xcode 15.3 trở lên và Rust stable. Dùng [Rust từ rustup](https://rustup.rs/) để tránh liên kết nhầm thư viện chuẩn Homebrew được build cho macOS mới hơn. Build và mở client native từ root repo.

```sh
./scripts/build-macos-core.sh
xcodebuild -project clients/macos/Notes.xcodeproj -scheme Notes \
  -destination "platform=macOS,arch=arm64" -derivedDataPath target/xcode build
open target/xcode/Build/Products/Debug/Notes.app
```

App lưu kho SQLCipher ở `~/Library/Application Support/Notes` và giữ khóa kho trong Keychain. Để chạy thử bằng kho riêng hoặc mở lại editor prototype M0, dùng một trong các lệnh sau.

```sh
open -n target/xcode/Build/Products/Debug/Notes.app --args --data-directory "$PWD/target/macos-test"
open -n target/xcode/Build/Products/Debug/Notes.app --args --editor-prototype
```

Dùng **⌘N** để tạo ghi chú, **⌘F** để tìm trong ghi chú và **⌘⌥F** để tìm trong thư viện. Quick Note dùng **⌘⇧N** trong app hoặc **⌃⌥N** khi Notes đang chạy. Cấu hình tài khoản và địa chỉ máy chủ E2EE trong menu **Đồng bộ**.

### Đóng gói và kiểm tra

```sh
rustup target add aarch64-apple-darwin
./scripts/package-macos.sh
target/macos-release/xcode/Build/Products/Release/Notes.app/Contents/MacOS/Notes \
  --verify-desktop fixtures/m1/pixel.png
```

File cài là `target/macos-release/Notes-arm64.dmg`. Mở DMG và kéo `Notes.app` vào `Applications`. Bản build mặc định ký ad hoc để chạy thử trên máy build. Bản phân phối dùng `NOTES_MACOS_SIGN_IDENTITY` (Developer ID Application), `NOTES_MACOS_NOTARY_PROFILE` và `NOTES_MACOS_ENTITLEMENTS` nếu có tệp entitlement cho chứng chỉ phát hành.

[Kế hoạch và tiến độ macOS](docs/plans/20261130084855-macos-desktop.md)

## Windows

Để build bản Release standalone bằng Native AOT, chạy từ thư mục gốc dự án trong PowerShell.

```powershell
.\scripts\release-windows.ps1
```

Mở `target\windows-release\Notes.exe` để sử dụng. Khi chuyển sang máy Windows khác cùng kiến trúc, sao chép cả thư mục `windows-release`. Máy chạy không cần cài .NET Runtime. WinUI và hai DLL native đi kèm ứng dụng.

Đóng Notes trước khi build lại. Script publish trực tiếp vào `target/windows-release`, ghi đè các tệp của bản trước và kiểm tra đầu ra. Script không tạo bản sao lưu.

Release standalone giữ đầy đủ các gói mặc định của Windows App SDK, bao gồm ONNX Runtime và DirectML. Script báo dung lượng sau khi publish và báo lỗi nếu thư mục chứa PDB. Tệp `Notes.pdb` native dùng để gỡ lỗi nằm trong thư mục `native` dưới `clients/windows/Notes/bin/<platform>/Release/<framework>/<rid>/`.

Cần .NET SDK 11, Rust stable với target MSVC và công cụ C++ của Visual Studio Build Tools. Từ thư mục gốc của repo, build và mở Notes với kho thử riêng.

```powershell
.\scripts\run-windows.ps1
```

Script build Rust DLL và ứng dụng WinUI, mở `target/windows-app/Notes.exe` và dùng lại kho ghi chú `target/windows-dev-data` giữa các lần chạy. Nếu cần chỉ build hoặc chọn kho khác, dùng `build-windows-core.ps1` với `-StandaloneOutput` và tùy chọn `-DataDirectory`. Kho mặc định của bản standalone khi bỏ `-DataDirectory` là `%LOCALAPPDATA%\Notes`.

Bản build và gói MSIX Windows đều dùng Rich Edit native. Cài công cụ C++ của Visual Studio cho kiến trúc đích và Windows SDK để build cầu nối.

`-Run` dùng riêng với `build-windows-core.ps1` sẽ mở bản packaged thông qua WinApp CLI. Nếu bước mở bản packaged báo `Access was denied` (`0x80070005`), dùng `run-windows.ps1`. Để chạy lại bản standalone đã build với cùng kho thử:

```powershell
$app = (Resolve-Path .\target\windows-app).Path
$data = (Resolve-Path .\target\windows-dev-data).Path
Start-Process (Join-Path $app 'Notes.exe') -WorkingDirectory $app -ArgumentList '--data-dir', ('"{0}"' -f $data)
```

[Luồng nghiệm thu M1 Windows](fixtures/m1/README.md)

## Rust

Kiểm tra Cargo workspace từ root repo.

```sh
cargo test --workspace --locked
```

`notes-app` cung cấp API lõi. `notes-ffi` xuất API sang Swift qua UniFFI và sang WinUI qua C ABI.

## Backend

Cần JDK 21 trở lên. Maven Wrapper tự tải Maven ở lần chạy đầu.

```sh
cd backend
./mvnw spring-boot:run
```

Kiểm tra backend từ terminal khác.

```sh
curl -fsS http://localhost:8080/actuator/health
```

Phản hồi phải có trường `"status":"UP"`. Backend khởi động độc lập cho mốc khởi tạo, trước khi thêm lưu trữ và đồng bộ theo đặc tả.

### Gửi request bằng Zest

1. Tải và cài đặt [Zest Desktop](https://zest-desktop.vercel.app).
2. Mở Zest và chọn thư mục [`api/`](api/) của repo làm workspace.
3. Chọn môi trường `Local` và gửi request **Health Check**. Nếu backend chạy ở địa chỉ khác, cập nhật `base_url` trước khi gửi.

Xem [hướng dẫn dùng workspace](docs/tasks/zest-backend-api-workspace.md#cách-dùng) để điền token và dữ liệu cho các request cần xác thực.
