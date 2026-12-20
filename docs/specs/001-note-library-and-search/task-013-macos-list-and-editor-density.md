# MAC.UI.1 — Danh sách và nhịp dòng trên macOS

[Kế hoạch triển khai](plan.md#danh-sách-ghi-chú-và-nhịp-dòng-trên-macos)

## Phạm vi

Cột danh sách và nhịp dòng của canvas trong ứng dụng macOS.

## Phụ thuộc

Ứng dụng desktop macOS và [spec editor](../002-note-editing/spec.md#hành-vi-soạn-thảo).

## Tiêu chí nghiệm thu

- [x] Chốt spec trước khi sửa ứng dụng.
- [x] Chỉ có danh sách một cột, với tiêu đề, đoạn xem trước và trạng thái ghim hoặc khóa. Ô tìm kiếm có nút xóa truy vấn khi đang lọc.
- [x] Body và mục danh sách dùng 0 pt sau đoạn. Dòng tự xuống hàng thêm tối đa 1 pt, dòng trống giữ chiều cao tự nhiên của Body và các cấp tiêu đề giữ phân cấp kiểu chữ.
- [x] Build thành công và chạy ca kiểm chứng desktop. Fixture có dòng trống, văn bản dài và danh sách.
- [x] Vị trí ô tìm kiếm ở đầu cột giống nhau khi thư viện trống, khi có ghi chú và khi truy vấn không có kết quả.

## Kết quả ngày 30/11/2026

Build Debug arm64 và `--verify-desktop fixtures/m1/pixel.png` đạt trên macOS 27.2.1. Ca TextKit 2 kiểm tra văn bản tự xuống hàng, hai mục đánh số, checklist và dòng trống ở cuối sau Title. Fixture 220 pt cho thấy các mục danh sách cách nhau khoảng 19 pt, dòng trống sau Title có chiều cao Body 18 pt. Trên bản app chạy với kho riêng, tạo ghi chú đưa focus vào editor, hàng đã chọn hiển thị tiêu đề và đoạn xem trước, nhập truy vấn lọc danh sách và xóa truy vấn trả hàng về danh sách.

Đối chiếu ảnh chụp ba trạng thái trên cùng cửa sổ với kho thử. Ô tìm kiếm nằm ở cùng vị trí khi thư viện mới còn trống, sau khi tạo ghi chú và khi truy vấn loại hết kết quả. Build Debug arm64 và năm nhóm kiểm chứng desktop đạt sau bản sửa.

[Đặc tả · AC-13](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
