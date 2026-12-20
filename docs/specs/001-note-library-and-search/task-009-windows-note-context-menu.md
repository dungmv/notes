# Menu ngữ cảnh từng ghi chú trên Windows

## Phạm vi

Đưa thao tác cấp ghi chú vào menu của từng hàng trong danh sách WinUI. Chuyển Nhập ghi chú vào Cài đặt và cập nhật mockup Windows sáng/tối. Lệnh Sửa tag cập nhật các hashtag trong nội dung qua editor CRDT. Tag thêm được ghi trong một đoạn ở cuối ghi chú.

## Phụ thuộc

Danh sách WinUI, phiên mở ghi chú khóa và các thao tác lưu trữ Rust qua C ABI. Kế thừa [đợt chỉnh giao diện Windows](task-023-windows-notes-ui-polish.md).

## Tiêu chí nghiệm thu

- Menu mở bằng chuột phải hoặc Shift+F10 trên hàng ghi chú và thao tác đúng ID của hàng, kể cả khi đang soạn một ghi chú khác.
- Trạng thái hàng quyết định các mục ghim, khóa và xóa/khôi phục. Mở khóa đưa focus tới màn hình xác thực của hàng.
- Sửa tag lưu qua CRDT và cập nhật bộ lọc. Ca thử bao gồm tiếng Việt, emoji, bảng, nhãn liên kết và hoàn tác khi đang mở ghi chú.
- Thanh công cụ bỏ menu thao tác trùng. Cài đặt chứa Nhập ghi chú và mockup thể hiện vị trí mới.

## Kết quả 13/12/2026

WinUI x64 build thành công. M1 đạt 8/8, gồm mở menu và gọi lệnh Ghim trên hàng khác với ghi chú đang soạn. M4 đạt 13/13. Rust và C ABI đạt 32 ca, với hai ca chẩn đoán được bỏ qua theo cấu hình. SVG sáng/tối đọc được dưới dạng XML. [M1](../../../target/windows-note-menu-final-m1/winui-acceptance.json) · [M4](../../../target/windows-note-menu-final-m4/m4-dev-acceptance.json)

[Đặc tả · AC-09](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
