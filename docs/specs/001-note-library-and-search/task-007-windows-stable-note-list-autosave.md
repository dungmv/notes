# Ổn định danh sách ghi chú khi tự lưu trên Windows

## Phạm vi

Giữ hàng và trạng thái chọn của danh sách WinUI khi ghi chú đang mở tự lưu. Cập nhật tiêu đề và nội dung xem trước ngay trên hàng hiện có. Áp dụng lại thứ tự theo thời gian cập nhật khi chuyển ghi chú.

## Phụ thuộc

Danh sách theo nhóm từ [M4-W.10.1](task-006-note-list.md), thông tin ghi chú do kho offline trả về và bộ kiểm chứng `--verify-m4`.

## Tiêu chí nghiệm thu

- [x] Tự lưu cập nhật dữ liệu hàng. Danh sách chỉ đổi nguồn khi thứ tự, nhóm hoặc các hàng hiển thị thay đổi.
- [x] Khi soạn, ghi chú giữ thứ tự dựa trên thời điểm trước lượt sửa đầu tiên. Khi chuyển ghi chú, danh sách dùng thời điểm cập nhật đã lưu.
- [x] Kiểm chứng nhiều lượt tự lưu liên tiếp với hai ghi chú, bao gồm vị trí, hàng đang chọn, con trỏ và nội dung xem trước.

## Kết quả ngày 05/12/2026

- Build WinUI x64 Debug thành công với 0 cảnh báo và 0 lỗi.
- M4 đạt 13/13. Ca tự lưu kiểm tra tiêu đề và phần xem trước hiển thị trên cùng hàng, thứ tự, trạng thái chọn, focus và con trỏ qua hai lượt sửa. Sau khi chuyển ghi chú, hàng đã sửa lên đầu theo thời gian lưu. [Kết quả M4](../../../target/windows-stable-note-list-m4-4ed8fd48/m4-dev-acceptance.json)
- M1 đạt 6/6, gồm lưu offline, tìm kiếm và thử lưu lại sau lỗi. [Kết quả M1](../../../target/windows-stable-note-list-m1-3c9e8428/winui-acceptance.json)

[Đặc tả · AC-07](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
