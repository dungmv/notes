# M4-W.4 · UI tổ chức: bảng, tag, Smart Folders, Gallery, Quick Note

**Phụ thuộc** — [M4-W.3](task-004-tables-tags-smart-folders-core.md) (FFI bảng/tag/smart query/thư mục con).

## Phạm vi

- UI bảng trên `RichEditBox` trong giới hạn adapter đã chốt (`TD-009`): toolbar thao tác hàng/cột, điều hướng bằng phím giữa các ô, định dạng inline trong ô; phần RichEditBox chưa hỗ trợ được ghi rõ vào `TD-009`/`TD-014` kèm phương án.
- Tag Browser trong sidebar: danh sách `#tag` đang có, chọn nhiều tag để lọc giao AND, đếm số ghi chú theo tag; tag pill trong editor theo khả năng renderer.
- Smart Folders trong sidebar: tạo/sửa điều kiện bằng form đơn giản (tag, checklist, attachment, khoảng ngày), icon riêng, hiển thị số ghi chú; không cho di chuyển ghi chú vào Smart Folder.
- Gallery View: chuyển đổi List View ↔ Gallery View dạng thẻ có thumbnail; nhóm **Pinned** trên cùng và phân nhóm thời gian (Today, Previous 7 Days, Previous 30 Days, theo tháng) hoạt động ở cả hai chế độ; thumbnail lấy từ blob store, bỏ qua ghi chú khóa.
- Quick Note: cửa sổ nổi mở bằng phím tắt toàn cục `Win+Alt+N` kể cả khi app chạy nền (system tray), ghi nhanh vào thư mục Quick Notes, đóng cửa sổ vẫn lưu theo đường commit core.
- Filter chip trong Note List: `Locked`, `Checklists`, `Attachments`, `#tag` theo [03 §1](spec.md#bố-cục-thư-viện).

## Tiêu chí nghiệm thu

- [ ] Tạo bảng, thêm/xóa hàng-cột và định dạng ô bằng chuột và bàn phím hoạt động trên WinUI; nội dung bảng mở lại và đồng bộ sang thiết bị thứ hai đúng.
- [ ] Tag Browser lọc giao AND đúng khi chọn nhiều tag; danh sách tag tự cập nhật khi sửa ghi chú; không tag nào của ghi chú khóa xuất hiện.
- [ ] Smart Folder tạo từ form lọc đúng và cập nhật kết quả theo thời gian thực khi ghi chú thay đổi.
- [ ] Gallery View hiển thị thumbnail đúng, chấp nhận chuyển đổi qua lại mà không mất vị trí chọn; ghi chú khóa hiển thị theo chính sách.
- [ ] `Win+Alt+N` mở Quick Note từ ứng dụng bất kỳ; ghi chú nhanh lưu bền vững (kill tiến trình ngay sau khi báo lưu vẫn còn) và xuất hiện trong thư mục Quick Notes sau khi app focus lại.
- [ ] Filter chip kết hợp đúng với tìm kiếm và nhóm Pinned/thời gian; các thao tác mới không phá IME tiếng Việt và giữ vùng chọn khi chuyển ghi chú.

[Kế hoạch M4](../007-installation-and-updates/plan.md#m4--desktop-10--phần-windows) · [Bố cục chuẩn](spec.md#bố-cục-thư-viện) · [Client Windows](../007-installation-and-updates/spec.md#windows-client-winui-3--windows-app-sdk)

## Trạng thái thực thi (2026-11-28)

- Hoàn thành: toolbar bảng (tạo bảng 2×2, ±hàng/cột, di chuyển hàng/cột), Tag Browser sidebar lọc `#tag`, tạo Smart Folder qua form, Gallery View (thẻ tiêu đề/snippet), Quick Note Win+Alt+N (cửa sổ nổi, phiên riêng, lưu vào inbox), nút Xuất/Nhập.
- Kiểm chứng: build x64 xanh; nghiệm thu M1 6/6 PASS sau khi thêm UI.
- Còn lại: thumbnail Gallery (TD-018), tag pill render (TD-018), đếm ghi chú theo tag hiển thị trên sidebar.

## Kết quả test bản dev (--verify-m4, 2026-11-28)

Harness `Testing/DevM4Acceptance.cs` chạy trên bản dev Debug với kho SQLCipher (header không còn `SQLite format 3`): **6/6 PASS** — bảng (chèn/thêm-hàng/sửa-ô/di-chuyển/xóa-hàng), tag inline + Tag Browser + tìm `#tag`, Smart Folder (tạo/đánh giá/chặn DSL sai), Locked Notes (khóa→scrub→mở bằng màn hình khóa→khóa lại→gỡ bảo vệ→FTS khôi phục), export/import Markdown round trip có bảng + ảnh, Gallery/List toggle.

Harness phát hiện và đã sửa 2 bug UI thật:
1. `Upsert` không dựng lại lưới ô khi bảng đổi cấu trúc → các ô mới không xuất hiện (sửa: rebuild khi số ô thay đổi).
2. `SetCurrent` early-return khi cùng note id nên chuyển trạng thái khóa không rebuild → khóa xong vẫn ở editor (sửa: so sánh thêm `Locked`).

[Đặc tả · AC-11](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)

## Hồi quy Native AOT ngày 20/12/2026

[AC-11](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md) · Hoàn thành

- [x] Kiểm tra Tag Browser trên Release x64 khi nhập tag đầu tiên, mở lại kho và lọc ghi chú theo tag.
- Trước sửa, kho thử có tag báo 0x80070057 khi khởi động. Danh sách tag không hiển thị dù tìm theo tag có kết quả. Chuyển TagCountDto ra ngoài MainPage, cập nhật WireJson và dùng x:Bind cho tên tag kèm số lượng.
- Chạy `./scripts/release-windows.ps1` và [kiểm thử danh sách](../../../scripts/verify-windows-note-list.ps1) trên Release x64. Cả create và reopen đều có dòng thư mục, tiêu đề ghi chú và `#aotcheck (1)`.
- Mở lại kho từng báo lỗi, WinApp CLI thấy `#extra (1)` và `#notetag (1)`. Chọn tag extra đưa `#extra` vào ô tìm kiếm và chỉ còn ghi chú tương ứng. Mở ghi chú thấy bảng đã chèn trước đó. Hộp chọn liên kết cũng hiển thị tên ghi chú đích trong lần thử riêng. Giới hạn kiểm thử máy sạch, khóa và đồng bộ theo [TD-045](../../technical-debt.md).
