# UI.W.1 · Xóa thư mục an toàn trên Windows

[Kế hoạch WinUI](plan.md#hoàn-thiện-winui-theo-mockup-windows) · [UI.2](task-015-desktop-mockup-windows-shell-and-settings.md)

## Phạm vi và trạng thái

**Hoàn thành.** Quy tắc đã duyệt ngày 02/12/2026. Xóa thư mục thường chuyển ghi chú trực tiếp về Hộp thư và đưa thư mục con trực tiếp lên một cấp. Quy tắc áp dụng cả với ghi chú ghim, khóa và đã xóa. Ghi chú thuộc cây con ở lại thư mục của chúng. Xóa Smart Folder chỉ gỡ bộ lọc đã lưu. Các thư mục hệ thống không có lệnh xóa.

## Phụ thuộc

[TD-029](../../technical-debt.md) · [Kho offline](../../../core/notes-app/src/offline.rs) · [Hợp đồng sync](../../architecture/sync.md#14-đồng-bộ-cây-thư-mục-và-xóa-thư-mục) · [Mockup menu](../../ui-ux/images/windows-main-light.svg).

## Tiêu chí nghiệm thu

- [x] Đặc tả đã duyệt ghi rõ xử lý thư mục rỗng, thư mục có ghi chú, cây con, Smart Folder và hạn chế với thư mục hệ thống.
- [x] Hộp thoại xác nhận cho biết đối tượng và hậu quả. Bấm hủy giữ nguyên dữ liệu. Lỗi ghi giữa giao dịch giữ nguyên trạng thái. Thử lại sau lỗi hoàn tất đúng một lần.
- [x] Sau ACK và mở lại app, sidebar, truy vấn và danh sách phản ánh đúng kết quả. Ghi chú vẫn truy cập được theo chính sách đã duyệt. Thao tác từ menu của hàng khác tác động đúng thư mục được chọn trong ngữ cảnh.
- [x] Hai thiết bị hội tụ sau xóa, kể cả thiết bị offline có chỉnh sửa đồng thời. Core đã kiểm tra giải mã v1 kiểu cũ, replay từ kho v7, rollback và retry. Bản v7 còn có thể hiện thư mục đã xóa đến khi nâng cấp. [TD-032](../../technical-debt.md#active-technical-debt)

## Kết quả ngày 02/12/2026

- WinApp CLI mở mục **Xóa thư mục** từ chuột phải trên hàng chưa chọn, kiểm tra **Hủy** giữ thư mục và **Xóa thư mục** gỡ đúng hàng trong kho thử. [Menu](../../../target/uiw1-menu-171540/delete-menu.png) · [Hộp thoại](../../../target/uiw1-menu-171540/delete-confirmation.png)
- Rust giữ nguyên ghi chú ghim, khóa và đã xóa qua giao dịch. Ca ép lỗi khi enqueue xác nhận rollback và gọi lại giữ đúng một bộ outbox. Ca sync hai thiết bị giữ chỉnh sửa và chuyển ghi chú đến muộn về Hộp thư. Kho v7 đã advance cursor đọc lại folder metadata sau nâng cấp. [Rust và C ABI](../../../target/uiw1-tests-final.log)
- WinUI M4 đạt 11/11, gồm xóa thư mục đang chọn và giữ truy vấn khi xóa Smart Folder khác. M3 HTTP loopback đạt 7/7, gồm xóa trên thiết bị thứ hai, làm mới sidebar WinUI, đưa thư mục con lên đúng cấp và nhận ghi chú đến muộn. M1 đạt 6/6 và M2 Windows đạt 12/12. [M4](../../../target/uiw1-winui-171508/m4/m4-dev-acceptance.json) · [M3](../../../target/uiw1-http-171512/m3-winui-acceptance.json) · [M2](../../../target/uiw1-winui-171508/m2)

[Đặc tả · AC-05](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
