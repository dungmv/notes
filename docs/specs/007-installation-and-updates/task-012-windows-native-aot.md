# Windows — Release standalone Native AOT

## Phạm vi

Chuyển [release-windows.ps1](../../../scripts/release-windows.ps1) sang Native AOT. Giữ luồng Debug và MSIX riêng. Dùng metadata sinh khi biên dịch cho JSON của Rust và cài đặt cục bộ. Dùng x:Bind cho tiêu đề nhóm ghi chú.

## Phụ thuộc

[Build standalone](task-011-windows-standalone-release.md), .NET SDK 11, Windows App SDK 2.7.0, Visual Studio C++, Windows SDK, Rust MSVC và Perl.

## Tiêu chí nghiệm thu

- [x] Publish x64 sinh mã native và có Notes.exe, Notes.pri, WinUI, notes_ffi.dll, NotesRichEditProbe.dll. Thư mục không có Notes.dll, hostfxr.dll, coreclr.dll hay clrjit.dll.
- [x] Release mở được với kho mới và bản sao kho M1, phản hồi và đóng với mã 0. Tiến trình nạp WinUI và Rust, không nạp CoreCLR hoặc JIT.
- [x] Kiểm tra hồi quy trên Debug với kho tạm riêng. M1 đạt 8/8, M3 dùng HTTP loopback đạt 7/7, M4 đạt 13/13.

Kiểm tra ngày 2026-12-20 trên Windows x64. Giới hạn kiểm thử Release được ghi ở [TD-045](../../technical-debt.md).

[Đặc tả · AC-12](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
