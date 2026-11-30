# Danh sách ghi chú và nhịp dòng trên macOS

## Mục tiêu và phạm vi

Giữ một danh sách ghi chú trên macOS, tăng độ rõ của hàng và giảm khoảng cách giữa các dòng trong editor. Dùng bố cục native và kiểu chữ phân cấp của dự án.

## Đầu vào

- Ảnh màn hình ngày 30/11/2026 cho thấy nút List/Grid cạnh ô tìm kiếm và các dòng Body, danh sách đánh số có khoảng cách lớn.
- Tham khảo [cách xem danh sách](https://support.apple.com/guide/notes/customize-how-notes-appear-apd000074a4e/mac) và [kiểu đoạn trong Apple Notes](https://support.apple.com/guide/notes/apd1955d3b21/mac).
- [Spec editor](../specs/03-features-and-editor.md) và [spec client](../specs/05-platform-clients-and-roadmap.md) quy định phạm vi macOS.

## Đầu ra và tiêu chí nghiệm thu

- [x] Cập nhật spec trước mã nguồn.
- [x] Thanh tìm kiếm chỉ có chức năng nhập và xóa truy vấn. Note hiển thị trong danh sách một cột với tiêu đề, đoạn xem trước và biểu tượng trạng thái phù hợp.
- [x] Kiểm tra Body, đoạn tự xuống hàng, đoạn trống, Title, danh sách đánh số và checklist theo nhịp dòng trong spec.
- [x] Build macOS và chạy kiểm chứng desktop qua Swift/UniFFI.

## Các task triển khai

1. [MAC.UI.1 — Danh sách và nhịp dòng](../tasks/macos-list-and-editor-density.md). Phụ thuộc ứng dụng desktop macOS hiện có.

## Trạng thái và tiến độ

Ngày 30/11/2026 · Hoàn thành · 1/1 task hoàn thành.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| MAC.UI.1 | Hoàn thành | Build arm64, 5 nhóm kiểm chứng desktop và ca giao diện với kho thử đạt | — |
