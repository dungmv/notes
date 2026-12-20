# Windows — Ghi đè bản Release

## Phạm vi

Sửa [release-windows.ps1](../../../scripts/release-windows.ps1) để dùng duy nhất `target/windows-release` làm đầu ra. Giữ nguyên các bản sao lưu đã có.

## Phụ thuộc

[Release Native AOT](task-012-windows-native-aot.md) và `scripts/build-windows-core.ps1`.

## Tiêu chí nghiệm thu

Build lại thành công vào thư mục hiện có, kiểm tra đủ tệp Native AOT và không tạo thêm thư mục `windows-publish-*`.

[Đặc tả · AC-14](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
