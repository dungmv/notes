# Windows — Giữ gói mặc định và chỉ loại PDB

## Phạm vi

Khôi phục gói Microsoft.WindowsAppSDK đầy đủ cho Release standalone. Giữ Native AOT và publish trực tiếp vào `target/windows-release`. Chỉ loại tệp PDB khỏi bản phân phối.

## Phụ thuộc

[Thử nghiệm giảm dung lượng](task-013-windows-release-size.md), Windows App SDK 2.7.0 và [script Release](../../../scripts/release-windows.ps1).

## Tiêu chí nghiệm thu

Build x64 thành công. Thư mục phát hành có ONNX Runtime, DirectML, AI, Search và Widgets, không chứa PDB. Script hiển thị tổng dung lượng.

[Đặc tả · AC-15](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
