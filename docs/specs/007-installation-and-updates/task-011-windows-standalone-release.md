# Windows — Build bản Release standalone

## Phạm vi

Dùng [release-windows.ps1](../../../scripts/release-windows.ps1) để build bản Release vào `target/windows-release` mà không mở ứng dụng.

## Phụ thuộc

`scripts/build-windows-core.ps1`, Rust MSVC, Perl, Visual Studio C++, Windows SDK và .NET 11 SDK.

## Tiêu chí nghiệm thu

- [x] Chạy script từ thư mục `scripts` vẫn xuất bản Release vào đúng thư mục dưới gốc dự án.
- [x] Build x64 thành công và xác nhận có `Notes.exe`, `notes_ffi.dll` và `NotesRichEditProbe.dll`.
- [x] README có lệnh build và vị trí ứng dụng.

[Đặc tả · AC-11](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
