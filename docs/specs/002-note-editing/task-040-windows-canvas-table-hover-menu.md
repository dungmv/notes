# Menu hàng và cột trên canvas Windows

## Phạm vi

Hiện nút `…` tại ô bảng dưới con trỏ chuột trong Note Canvas. Menu dùng các lệnh **Thêm hàng sau**, **Thêm cột sau**, **Xóa hàng** và **Xóa cột** theo ô đó. Đường lưới và đệm ô áp dụng cho bảng trong cả giao diện sáng và tối.

## Phụ thuộc

[Kế hoạch UI/UX desktop](../001-note-library-and-search/plan.md#cải-thiện-thanh-công-cụ-và-canvas-trên-desktop), [UX.2](task-038-canvas-tables.md), [quy tắc thiết kế bảng](../../ui-ux/README.md#4-quy-tắc-typography-nhịp-dòng--bảng-chung-cho-cả-2-nền-tảng) và luồng lệnh cấu trúc bảng hiện có của Rust.

## Tiêu chí nghiệm thu

- Rê chuột lên bảng hiện nút `…` của ô đang trỏ và giữ nguyên vùng chọn. Rê ra ngoài hoặc bắt đầu cuộn sẽ ẩn nút.
- Thêm hàng và cột sau ô được trỏ. Xóa đúng hàng hoặc cột đó. Vô hiệu hóa thao tác xóa chiều cuối cùng và ẩn nút trong ghi chú chỉ đọc.
- Chọn lệnh chuyển con trỏ đến ô thích hợp và giữ dữ liệu còn lại. Đóng menu bằng `Esc` trả focus về canvas và giữ vùng chọn trước đó. Các thao tác hỗ trợ hoàn tác và làm lại.

## Kết quả 13/12/2026

Build Debug x64 thành công, 0 lỗi và 0 cảnh báo. Bộ kiểm thử canvas native xác nhận ô trống vẫn có menu, đóng menu giữ vùng chọn, thao tác xóa dùng đúng ô dưới chuột và bảo vệ hàng hoặc cột cuối. Bộ M4 đạt 13/13. Trên cửa sổ thử nghiệm ở 144 DPI, đã mở menu bằng chuột ở cả hai theme, đóng bằng `Esc`, thêm cột sau B2 và dùng `Ctrl+Z` để khôi phục bảng.

[Ảnh sáng](../../../target/windows-table-hover-final/table-menu-light.png) · [Ảnh tối](../../../target/windows-table-hover-final/table-menu-dark.png)

[Đặc tả · AC-40](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
