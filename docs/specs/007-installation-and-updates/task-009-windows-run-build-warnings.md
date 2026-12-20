# Giảm cảnh báo khi chạy Notes trên Windows

## Phạm vi

Sửa `LNK4099` khi [script chạy Notes](../../../scripts/run-windows.ps1) build DLL `notes-ffi` và xác định nguyên nhân `NU1900`. Log ban đầu ghi 809 dòng `LNK4099`.

## Phụ thuộc

[Luồng chạy Windows](task-008-windows-run-script.md), Rust MSVC, Windows App SDK và .NET SDK. Việc cung cấp PDB OpenSSL cho linker được theo dõi ở [TD-037](../../technical-debt.md).

## Tiêu chí nghiệm thu

- [x] Lấy `ossl_static.pdb` từ đúng bản OpenSSL qua `DEP_OPENSSL_ROOT`, đặt cạnh thư viện Rust trước khi link DLL và bỏ `/IGNORE:4099`.
- [x] Build Rust x64 từ thư mục `target` mới không có `LNK4099`. PDB cạnh thư viện Rust trùng SHA-256 với bản OpenSSL vừa tạo. Lượt build tiếp dùng cache, không link lại. [Log build sạch](../../../target/windows-pdb-clean-eb19fa62.log)
- [x] Build standalone Windows x64 báo 0 cảnh báo, 0 lỗi và đạt 6/6 ca WinUI M1 với kho thử riêng. [Log build](../../../target/windows-pdb-m1-7eea0fa2.log) · [Báo cáo M1](../../../target/windows-pdb-data-7eea0fa2/winui-acceptance.json)
- [x] Đối chiếu truy cập NuGet từ hai môi trường. Trong sandbox, DNS phân giải được `api.nuget.org` nhưng kết nối TCP tới cổng 443 bị từ chối quyền socket. Ngoài sandbox, restore với NuGet Audit bật và bỏ qua HTTP cache tải được chỉ mục lỗ hổng, dữ liệu gốc và bản cập nhật. Giữ nguyên cấu hình NuGet Audit. [Log restore](../../../target/nuget-audit-fresh.log)

[Đặc tả · AC-09](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
