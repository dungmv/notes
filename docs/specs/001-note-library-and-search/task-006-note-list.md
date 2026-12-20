# M4-W.10.1 · Danh sách ghi chú một cột

[Kế hoạch M4-W.10](../002-note-editing/plan.md#windows--danh-sách-ghi-chú-và-canvas-theo-đặc-tả-mới)

**Trạng thái** — Hoàn thành

## Phạm vi

Cập nhật [MainPage.xaml](../../../clients/windows/Notes/MainPage.xaml) và [MainPage.Offline.cs](../../../clients/windows/Notes/MainPage.Offline.cs) theo [spec editor §1](spec.md#bố-cục-thư-viện). Bỏ GridView, nút chuyển List/Grid và trạng thái gallery. Dùng nguồn danh sách, tìm kiếm, bộ lọc và trạng thái chọn hiện có. Đối chiếu cấu trúc hàng với [macOS](../../../clients/macos/Notes/LibraryView.swift) và dùng kiểu chọn WinUI.

## Phụ thuộc

Cột ghi chú và luồng `RefreshNotes`/lọc hiện tại của WinUI. Độc lập với prototype editor.

## Tiêu chí nghiệm thu

- [x] Chỉ còn danh sách một cột. Hàng có tiêu đề một dòng, ngày cập nhật, tối đa hai dòng xem trước và chỉ báo ghim/khóa khi có. Nhóm ghim đứng đầu, các nhóm thời gian và trạng thái chọn được giữ khi mở note hoặc làm mới danh sách. Thumbnail tiếp tục theo TD-018.
- [x] Thanh tìm kiếm ở cùng vị trí trên đầu cột khi thư viện trống, khi có ghi chú và khi truy vấn không có kết quả. Nút xóa truy vấn trả danh sách về thư mục hoặc Smart Folder đang chọn. Truy vấn `#tag` đang nhập được xóa cùng nội dung ô tìm kiếm.
- [x] `Ctrl+Shift+F` đưa focus về tìm kiếm và `Ctrl+N` tạo ghi chú, đưa focus vào editor. Tìm không dấu trả về ghi chú tiếng Việt. Ghi chú khóa chỉ hiện thông tin được phép sau khi khóa lại, kể cả qua bộ lọc tag và attachment.
- [x] Build WinUI và kiểm chứng ba trạng thái danh sách với kho thử. Ghi bằng chứng thao tác và ảnh chụp vào task.

## Kết quả ngày 06/12/2026

Trên bản MSIX Release đã cài trong Windows Sandbox, `Ctrl+N` từ ô tìm kiếm tạo ghi chú và UI Automation xác nhận focus tại `RichEdit Control`. `Ctrl+Shift+F` từ tài liệu native đưa focus về ô tìm tất cả ghi chú.

## Kết quả ngày 01/12/2026

- Đã bỏ Gallery. Cột ghi chú dùng `ListView` theo nhóm ghim và ngày, với selection của WinUI. Rust trả `updated_at` qua DTO hiện có. Hàng ghi chú khóa ẩn snippet và vẫn có chỉ báo khóa.
- Windows `10.0.26300.0`, WinUI x64 self-contained Debug. WinApp CLI tạo note, nhập truy vấn không khớp, gọi nút xóa và xác nhận hàng quay lại. [Thư viện trống](../../../target/w10-evidence/list-empty.png) · [Có ghi chú](../../../target/w10-evidence/list-populated.png) · [Không có kết quả](../../../target/w10-evidence/list-no-results.png)
- Bộ ca M1 đạt 6/6 trong phiên chạy có quyền đọc ảnh WinRT, gồm tìm tiếng Việt không dấu. M4 dev đạt 6/6, gồm ghim lên đầu, giữ hàng chọn khi xóa truy vấn, trả về đúng Smart Folder và kiểm tra dữ liệu khóa trong tìm kiếm. Rust offline đạt 7 ca, gồm lọc attachment trước, trong và sau khi gỡ bảo vệ ghi chú. [Kết quả M1](../../../target/w10-m1-final-012155/winui-acceptance.json) · [Kết quả M4](../../../target/w10-evidence/m4-dev-acceptance.json) · [Kết quả Rust](../../../target/w10-evidence/rust-offline.log)
- Còn xác nhận lặp lại focus sau `Ctrl+N` và `Ctrl+Shift+F` trong phiên desktop ổn định. UI Automation thực hiện được thao tác bằng nút. Lượt phím tắt chưa cho kết quả focus nhất quán.
- Lượt kiểm chứng vùng chọn xuyên bảng tiếp theo chỉ dùng prototype editor. Ca focus của danh sách vẫn mở.
- Lượt nối TOM2 với Rust dùng cửa sổ Win32 riêng. Focus sau `Ctrl+N` và `Ctrl+Shift+F` trong WinUI vẫn chờ một phiên desktop ổn định.
- Lượt kiểm tra lại desktop tập trung vào prototype TOM2. Hai ca phím tắt của danh sách còn mở.
- Lượt desktop đã xác nhận các ca Shift+Phải và Telex trên prototype Rich Edit. Ca kiểm chứng focus danh sách sau `Ctrl+N` và `Ctrl+Shift+F` vẫn mở.
- Lượt kiểm tra HWND nhúng dùng cửa sổ Debug riêng. Hai phím tắt của danh sách vẫn cần kiểm chứng ở cửa sổ thư viện.
- Trong editor thư viện Debug bật native canvas, click vào hàng ghi chú đã mở đúng fixture và đưa focus vào Rich Edit nhúng. Cặp ca phím tắt tạo ghi chú và tìm kiếm vẫn mở.
- Lượt IME dùng cờ Debug và kho riêng. Focus chuyển từ hàng ghi chú thử sang canvas để gõ Telex. Hai ca phím tắt của danh sách vẫn mở.

[Đặc tả · AC-06](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)

## Hồi quy Native AOT ngày 20/12/2026

[AC-06](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md#danh-sách-và-menu-ghi-chú) · Hoàn thành

- [x] Dùng kho thử riêng trên Release x64. Tạo ghi chú, nhập tiêu đề, kiểm tra hàng dưới nhóm Hôm nay, đóng và mở lại cùng kho để xác nhận nội dung.
- Bản trước sửa chỉ hiện tiêu đề nhóm sau khi tạo ghi chú. Đã khai báo NoteRowGroup và NoteRow là `partial` để C#/WinRT sinh mã cho AOT.
- AC-06 đạt trên Windows x64. Sau khi chạy `./scripts/release-windows.ps1`, bản mới hiển thị cả hai ghi chú đã lưu bằng bản lỗi trong cùng kho thử. [Kiểm thử danh sách](../../../scripts/verify-windows-note-list.ps1) chạy bằng `./scripts/verify-windows-note-list.ps1` với WinApp CLI trên kho mới đạt cả `create` và `reopen`. WinUI trả về ListItem có tiêu đề NoteAotCheck ở cả hai lần.
