# MAC.TK2.5 — Chuyển mặc định và cập nhật tài liệu

[Kế hoạch triển khai](../plans/20261203083729-macos-textkit2-migration.md)

## Phạm vi

Đổi luồng mở ghi chú thông thường sang TextKit 2 sau nghiệm thu. Chuẩn bị khả năng quay lại bản phát hành TextKit 1 đã kiểm chứng và kiểm tra tương thích dữ liệu hai chiều trên kho sao chép.

## Phụ thuộc

[MAC.TK2.4](./macos-textkit2-acceptance.md) đạt toàn bộ tiêu chí.

## Tiêu chí nghiệm thu

- [ ] Mở ghi chú thường và ghi chú có bảng qua thư viện mặc định, chạy lại bộ desktop. `textLayoutManager` còn hoạt động sau mở, chỉnh sửa, đóng và mở lại.
- [ ] Ghi chú đã được bản TextKit 2 chỉnh sửa mở lại ở bản TextKit 1 đã chọn cho rollback. Kiểm tra văn bản, thứ tự block, ô bảng, ảnh và liên kết trên kho thử.
- [ ] Cập nhật spec editor, spec nền tảng, roadmap và tài liệu UI mô tả hiện trạng. Giữ biên bản lịch sử TextKit 1, cập nhật M1.5 và từng phần TD-025 theo kết quả thực tế.

## Tiến độ

03/12/2026 · **Chưa bắt đầu**.
