# Build và mở bản Notes standalone trên Windows

## Phạm vi

Hỗ trợ dùng `-Run` cùng `-StandaloneOutput` trong [script Windows](../../../scripts/build-windows-core.ps1). Giữ luồng packaged khi chỉ dùng `-Run` và luồng chỉ build khi dùng riêng `-StandaloneOutput`.

## Phụ thuộc

.NET SDK 11, Rust MSVC, Visual Studio Build Tools và các dependency đã restore. [Hướng dẫn Windows](../../../readme.md#windows)

## Tiêu chí nghiệm thu

- [x] Script nhận `-Run -StandaloneOutput`, mở `Notes.exe` từ thư mục output, truyền đường dẫn kho thử hỗ trợ khoảng trắng và giữ `-VerifyM1`.
- [x] Build và chạy trên Windows x64 với `-StandaloneOutput 'target/windows app verification'` và kho dữ liệu có khoảng trắng. Bộ WinUI M1 đạt 6/6. [Báo cáo WinUI](../../../target/windows%20run%20verification%20165301/winui-acceptance.json)
- [x] README ghi lệnh build/mở standalone và mô tả luồng packaged.

## Kết quả chẩn đoán 01/12/2026

Terminal giới hạn quyền gặp lỗi đọc Registry ở bước khởi tạo telemetry .NET. Khi chạy lại với telemetry tắt, WinApp CLI đi tới bước mở app packaged rồi trả Win32 5 / `0x80070005`. Script dùng mặc định tắt telemetry trong phạm vi lệnh khi người gọi chưa đặt biến đó, rồi trả lại giá trị ban đầu khi thoát.

[Đặc tả · AC-10](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
