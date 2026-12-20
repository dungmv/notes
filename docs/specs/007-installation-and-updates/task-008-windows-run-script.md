# Chạy Notes trên Windows với một lệnh

## Phạm vi

Thêm [script PowerShell](../../../scripts/run-windows.ps1) để build và mở bản standalone bằng các đường dẫn mặc định đã dùng trong hướng dẫn Windows.

## Phụ thuộc

[Luồng build và mở standalone](task-010-windows-standalone-build-and-run.md), .NET SDK 11, Rust MSVC và Visual Studio Build Tools.

## Tiêu chí nghiệm thu

- [x] Chạy script không kèm tham số chuyển `-Run`, đường dẫn đầu ra và đường dẫn kho thử vào script build standalone.
- [x] Kiểm tra bằng script build giả lập từ thư mục `docs`, với đường dẫn repo thử có khoảng trắng.
- [x] [README](../../../readme.md#windows) đặt lệnh mới ở đầu hướng dẫn Windows.
- [x] Luồng build và mở standalone trên Windows x64 chạy bộ WinUI M1 với kho thử riêng, đạt 6/6. [Báo cáo nghiệm thu](../../../target/windows-launcher-check-7424c15899274a929a37976f90f64380/data/winui-acceptance.json)

[Đặc tả · AC-08](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
