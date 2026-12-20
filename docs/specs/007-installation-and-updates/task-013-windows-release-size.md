# Windows — Giảm dung lượng bản Native AOT

Kết quả dưới đây ghi lại lần thử gói thành phần. Cấu hình hiện tại [giữ các gói mặc định và chỉ loại PDB](task-015-windows-release-default-packages.md).

## Phạm vi

Chỉ thay đổi Release standalone trong [Notes.csproj](../../../clients/windows/Notes/Notes.csproj) và [release-windows.ps1](../../../scripts/release-windows.ps1). Giữ nguyên gói Windows App SDK đầy đủ cho Debug và MSIX.

## Phụ thuộc

[Native AOT](task-012-windows-native-aot.md), [publish tại chỗ](task-014-windows-release-in-place.md), Windows App SDK 2.7.0 và MSVC dumpbin.

## Tiêu chí nghiệm thu và kết quả ngày 2026-12-20

- [x] Build x64 ghi đè vào `target/windows-release`. Dung lượng giảm từ 196.746.484 byte (298 tệp) xuống 88.199.282 byte (242 tệp), giảm 55,17%.
- [x] Bản phát hành không có PDB, ONNX Runtime hay DirectML. PDB native vẫn còn trên máy build. Danh sách tệp khớp với manifest publish của SDK.
- [x] Dùng WinUI và DirectWrite thay cho gói tổng hợp. NuGet không kéo theo ML, AI, Search và Widgets. Kiểm tra bằng `dumpbin /dependents` trên 36 EXE và DLL không thấy tham chiếu ONNX hoặc DirectML.
- [x] Chạy Notes.exe với kho mới và bản sao kho M1. Cả hai lần cửa sổ phản hồi, có cơ sở dữ liệu, tiến trình nạp WinUI và Rust, không nạp ONNX hay DirectML và thoát với mã 0.

Kiểm thử khởi động trên máy build không bao phủ toàn bộ thao tác trên máy sạch. Xem [TD-045](../../technical-debt.md).

[Đặc tả · AC-13](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
