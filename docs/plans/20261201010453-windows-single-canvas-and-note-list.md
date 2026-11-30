# Windows · Danh sách ghi chú và canvas theo đặc tả mới

## Mục tiêu và phạm vi

Cập nhật ứng dụng WinUI 3 theo [spec editor §0–3](../specs/03-features-and-editor.md) và [spec Windows §2](../specs/05-platform-clients-and-roadmap.md#2-windows-client-winui-3--windows-app-sdk). Cột ghi chú chỉ dùng List View. Editor thư viện dùng một tài liệu Rich Edit với một vùng nhập cho toàn bộ ghi chú, kể cả nội dung từng ô bảng, và đáp ứng nhịp dòng mới. Rust tiếp tục quản lý mô hình block, `EditorOp`/patch và lưu trữ. Các luồng Windows hiện có được kiểm tra lại trên bản cài.

## Đầu vào

- Đối chiếu spec từ bản canvas Windows M4-W.9 (`6478659`) đến `f64b932`. `4310d17` đưa vào List View duy nhất và nhịp dòng chung. `6883847` chốt yêu cầu một vùng nhập và thao tác xuyên khối. `f64b932` bổ sung kết quả TextKit 1 để tham chiếu các ca bảng và lưu lại. Thay đổi Swift/XCFramework trong spec 01 áp dụng cho nền tảng Apple. [Kết quả macOS](../tasks/macos-single-canvas-editor.md)
- Windows hiện có `NoteList`, `GalleryList` và nút chuyển chế độ. Editor dùng một `RichEditBox` cho mỗi nhóm paragraph/checklist liền nhau và một control nhập riêng cho từng ô bảng. Ảnh và thẻ liên kết tách nhóm. [MainPage.xaml](../../clients/windows/Notes/MainPage.xaml) · [MainPage.xaml.cs](../../clients/windows/Notes/MainPage.xaml.cs) · [MainPage.Offline.cs](../../clients/windows/Notes/MainPage.Offline.cs)
- Dùng fixture editor chung, đường lưu `OfflineSession`, baseline M2/M4-W.9, build WinUI/DLL đúng kiến trúc và một phiên Windows tương tác có IME, Narrator và bản cài MSIX để nghiệm thu. [Fixture M0](../../fixtures/m0/README.md) · [Baseline M2](../m2-windows-acceptance.md) · [M4-W.9](./20261129012854-editor-single-canvas-windows.md)
- Bắt đầu bằng `RichEditBox` và chốt cách host Rich Edit theo ca thử của M4-W.10.2. Nếu không tìm được host native đạt các ca bắt buộc, ghi lại giới hạn và báo vướng trước khi tích hợp. [Spec editor §3](../specs/03-features-and-editor.md#3-chiến-lược-kiến-trúc-editor-đa-nền-tảng)

## Đầu ra và tiêu chí nghiệm thu

- [x] Danh sách một cột và thanh tìm kiếm cố định có nút xóa. Xác minh thư viện trống, danh sách có ghi chú và truy vấn không có kết quả. Kiểm tra hàng đang chọn, ghi chú ghim/khóa và tìm kiếm không dấu.
- [ ] Một vùng nhập trên ghi chú gồm chữ có định dạng, checklist, ảnh, bảng và thẻ liên kết. Dùng chuột, phím mũi tên và Shift+mũi tên chọn qua khối và vào/ra giữa ô bảng. Xóa hoặc gõ đè lưu trong một giao dịch. Undo một lần khôi phục nội dung, cấu trúc, marks và vùng chọn. Mở lại để xác nhận đúng ô và ảnh/liên kết vẫn ở đúng vị trí.
- [ ] Body, danh sách và checklist có 0 pt sau đoạn. Dòng tự xuống hàng thêm tối đa 1 pt so với chiều cao tự nhiên. Đo Title/Heading không quá 3 pt sau đoạn và dòng trống đúng một dòng Body, sau quy đổi đơn vị của host.
- [ ] Build và kiểm chứng trên Windows thật và MSIX. Ghi kết quả cho IME, Narrator, giữ vùng chọn khi sync/chuyển note, lưu bền, khóa ghi chú và hiệu năng tài liệu dài. Đưa bằng chứng vào [M4-W.8](../tasks/m4-windows-8-desktop-acceptance.md) và cập nhật [sổ nợ](../technical-debt.md).

## Các task triển khai

| Task | Đầu ra | Phụ thuộc |
| --- | --- | --- |
| [M4-W.10.1 · Danh sách một cột](../tasks/m4-windows-10-1-note-list.md) | Bỏ Gallery và nút chuyển chế độ, hoàn thiện hàng và tìm kiếm | Danh sách WinUI hiện có |
| [M4-W.10.2 · Prototype Rich Edit](../tasks/m4-windows-10-2-rich-edit-prototype.md) | Bằng chứng và quyết định bộ máy native một vùng nhập | Spec §2.3/§3, fixture editor chung |
| [M4-W.10.3 · Tích hợp canvas](../tasks/m4-windows-10-3-single-canvas-integration.md) | Editor thư viện đi qua đường lưu Rust, xử lý giao dịch xuyên khối | M4-W.10.2 đạt |
| [M4-W.10.4 · Nhịp dòng](../tasks/m4-windows-10-4-editor-line-spacing.md) | Định dạng đoạn và số đo trên canvas tích hợp | M4-W.10.3 |
| [M4-W.10.5 · Nghiệm thu Windows](../tasks/m4-windows-10-5-windows-acceptance.md) | Bằng chứng UI, hồi quy, hiệu năng và MSIX | M4-W.10.1, M4-W.10.3, M4-W.10.4, MSIX từ M4-W.6 |

M4-W.10.1 và M4-W.10.2 độc lập. Các ca còn mở của M4-W.9.3 và M4-W.9.4 được tiếp tục trong M4-W.10.3 và M4-W.10.5 trên bộ máy mới. M4-W.8 dùng kết quả M4-W.10.5 để chốt nghiệm thu Desktop 1.0 phía Windows.

## Trạng thái và tiến độ

Cập nhật 01/12/2026 · **Đang thực hiện prototype, tích hợp canvas đang chờ** · 0/5 task nghiệm thu đầy đủ. Prototype đã nối vùng chọn TOM2 với lưu, mở lại và undo Rust trên cùng host. Replay commit/hủy đạt. Kiểm chứng phím thật và Telex chưa ghi nhận đầu vào trong phiên desktop hiện tại.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| M4-W.10.1 | Đang thực hiện | Đã bỏ Gallery. Build, harness và ba trạng thái qua WinApp CLI đạt. Lọc attachment sau khóa đạt ở Rust | Xác nhận lại focus của hai phím tắt |
| M4-W.10.2 | Đang thực hiện | Cùng host TOM2 lưu một batch, mở lại chính xác và undo phục hồi cả hai đầu. Replay commit tạo một revision và hủy giữ nguyên revision | Kiểm chứng Shift+mũi tên và commit/hủy Telex trên desktop nhận được phím, rồi thử ảnh/liên kết nguyên khối |
| M4-W.10.3 | Bị chặn | Lưu và undo đạt trên fixture. Ca phím thật và Telex chưa đạt điều kiện chốt host | Tích hợp khi các ca prototype đạt |
| M4-W.10.4 | Bị chặn | Cần đo nhịp trên host tích hợp | Áp và đo trên canvas tích hợp |
| M4-W.10.5 | Bị chặn | Build Debug, Rust offline và hai harness M1/M4 dev có kết quả. MSIX và các ca canvas mới còn mở | Chạy ma trận MSIX sau khi các task triển khai đạt |
