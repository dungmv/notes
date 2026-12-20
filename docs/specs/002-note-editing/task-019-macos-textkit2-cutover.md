# MAC.TK2.5 — Chuyển mặc định và cập nhật tài liệu

[Kế hoạch triển khai](plan.md#chuyển-editor-macos-sang-textkit-2)

## Phạm vi

Đổi luồng mở ghi chú thông thường sang TextKit 2 và dọn mã TextKit 1 theo yêu cầu chuyển hẳn ngày 03/12/2026. Chuẩn bị khả năng quay lại bản phát hành TextKit 1 đã kiểm chứng và kiểm tra tương thích dữ liệu hai chiều trên kho sao chép.

## Phụ thuộc

[MAC.TK2.4](task-018-macos-textkit2-acceptance.md) đạt toàn bộ tiêu chí.

## Tiêu chí nghiệm thu

- [x] Mở ghi chú thường và ghi chú có bảng qua thư viện mặc định, chạy lại bộ desktop. `textLayoutManager` còn hoạt động sau mở, chỉnh sửa, đóng và mở lại.
- [ ] Ghi chú đã được bản TextKit 2 chỉnh sửa mở lại ở bản TextKit 1 đã chọn cho rollback. Kiểm tra văn bản, thứ tự block, ô bảng, ảnh và liên kết trên kho thử.
- [ ] Cập nhật spec editor, spec nền tảng, roadmap và tài liệu UI mô tả hiện trạng. Giữ biên bản lịch sử TextKit 1, cập nhật M1.5 và từng phần TD-025 theo kết quả thực tế.

## Tiến độ

03/12/2026 · **Đang thực hiện**. Factory của thư viện khởi tạo TextKit 2. Target macOS đã bỏ source, cờ chạy và kiểm thử cũ của prototype TextKit 1. Bước xác nhận engine và bố trí chuyển sang API TextKit 2. Ba bộ kiểm chứng Release đạt trên macOS 27.2.1. Vòng dữ liệu hai chiều với canvas tại `306e65d` đạt trên kho SQLCipher tạm cho Title và ô bảng. Ma trận native macOS 14, Telex/VoiceOver và phép thử bằng bản phát hành cũ với đủ ảnh, liên kết còn mở.

[Đặc tả · AC-19](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
