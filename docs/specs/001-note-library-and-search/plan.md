# 001 · Kế hoạch tổ chức và tìm kiếm ghi chú

[Đặc tả](spec.md) · [Danh mục](../README.md)

## Kế hoạch bổ sung

Ngày 20/12/2026 · **Chưa bắt đầu** · 0/1 task mới của nhóm. [Tiêu chí bổ sung](spec.md#tiêu-chí-bổ-sung) · [Thứ tự chung](../006-device-sync/plan.md#thứ-tự-triển-khai).

Đã có tìm kiếm không dấu. Dùng kho cố định và bộ đáp án duyệt trước để đánh giá chất lượng và độ trễ. Ghi phiên bản, thiết bị, dữ liệu, lệnh, kết quả trước và sau trong từng task.

| Task | AC | Trạng thái | Bằng chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- | --- |
| P2 · [001/26 · Tìm kiếm tiếng Việt trên kho lớn](task-026-vietnamese-search.md) | [AC-26](spec.md#ac-26--tìm-kiếm-tiếng-việt-trên-kho-lớn) | Chưa bắt đầu | Chưa chạy | Lập bộ đáp án gồm Đà Nẵng, da nang, NFC/NFD, trùng tiêu đề, ghi chú đã xóa và từ chỉ có trong thân bài khóa |

Tạo ghi chú nhanh, quản lý thư mục và thẻ, ghim, lọc và tìm kiếm trong thư viện. Tìm kiếm không dấu phải trả về ghi chú có dấu tương ứng. Khi tự lưu, danh sách giữ vị trí và lựa chọn của người dùng.

## Task theo tính năng

Đối chiếu từng mã với [tiêu chí nghiệm thu](spec.md#tiêu-chí-nghiệm-thu). Phạm vi, phụ thuộc, cách kiểm tra và kết quả nằm trong từng task.

[Tìm kiếm, thư mục và thẻ](#tìm-kiếm-thư-mục-và-thẻ) · [Danh sách và menu ghi chú](#danh-sách-và-menu-ghi-chú) · [Tạo nhanh và ghi chú mẫu](#tạo-nhanh-và-ghi-chú-mẫu) · [Bố cục và cửa sổ](#bố-cục-và-cửa-sổ) · [Kiểm tra giao diện](#kiểm-tra-giao-diện)

### Tìm kiếm, thư mục và thẻ
- AC-01 · [M1.3 · Tìm kiếm tiếng Việt trong Rust core](task-001-vietnamese-search.md)
- AC-02 · [M1.4 · UniFFI và giao diện macOS ba cột](task-002-macos-ffi-and-navigation.md)
- AC-03 · [M2.2 · Điều hướng, tổ chức và tìm kiếm trên Windows](task-003-windows-navigation-and-search.md)
- AC-04 · [M4-W.3 · Core bảng đầy đủ, tag inline và Smart Folders](task-004-tables-tags-smart-folders-core.md)
- AC-05 · [UI.W.1 · Xóa thư mục an toàn trên Windows](task-005-windows-mockup-folder-deletion.md)

### Danh sách và menu ghi chú
- AC-06 · [M4-W.10.1 · Danh sách ghi chú một cột](task-006-note-list.md) · 20/12/2026 · Hoàn thành kiểm tra lại AC-06 trên Native AOT (1/1)
- AC-07 · [Ổn định danh sách ghi chú khi tự lưu trên Windows](task-007-windows-stable-note-list-autosave.md)
- AC-08 · [macOS · Menu chuột phải từng ghi chú](task-008-macos-note-context-menu.md)
- AC-09 · [Menu ngữ cảnh từng ghi chú trên Windows](task-009-windows-note-context-menu.md)

### Tạo nhanh và ghi chú mẫu
- AC-10 · [UI.W.3 · Quick Note có checklist trên Windows](task-010-windows-mockup-quick-note.md)
- AC-11 · [M4-W.4 · UI tổ chức: bảng, tag, Smart Folders, Gallery, Quick Note](task-011-organization-ui-gallery-quick-note.md) · 20/12/2026 · Hoàn thành kiểm tra lại Tag Browser theo AC-11 trên Native AOT (1/1)
- AC-12 · [Ghi chú mẫu Canvas theo mockup Windows Light](task-012-windows-mockup-sample-note.md)

### Bố cục và cửa sổ
- AC-13 · [MAC.UI.1 — Danh sách và nhịp dòng trên macOS](task-013-macos-list-and-editor-density.md)
- AC-14 · [UI.1 · Thư viện và cửa sổ hẹp macOS](task-014-desktop-mockup-macos-library-and-compact.md)
- AC-15 · [UI.2 · Màn hình chính và Cài đặt Windows](task-015-desktop-mockup-windows-shell-and-settings.md)
- AC-16 · [Cập nhật mockup thanh tiêu đề và màu chọn trên macOS](task-016-macos-mockup-titlebar-selection.md)
- AC-17 · [Triển khai thanh tiêu đề và màu chọn macOS](task-017-macos-titlebar-selection-native.md)
- AC-18 · [Ghi nhớ kích thước cửa sổ Notes](task-018-windows-remember-resized-window.md)
- AC-19 · [Cài đặt kích thước cửa sổ khi mở Notes](task-019-windows-startup-window-settings.md)
- AC-20 · [Kích thước cửa sổ Notes khi khởi động](task-020-windows-startup-window-size.md)

### Kiểm tra giao diện
- AC-21 · [UX.1 · Khảo sát và thiết kế desktop](task-021-baseline-and-design.md)
- AC-22 · [UX.5 · Nghiệm thu thanh công cụ và canvas](task-022-acceptance.md)
- AC-23 · [Làm gọn giao diện Notes trên Windows](task-023-windows-notes-ui-polish.md)
- AC-24 · [UI.4 · Nghiệm thu giao diện native](task-024-desktop-mockup-native-acceptance.md)
- AC-25 · [UI.W.4 · Nghiệm thu toàn bộ mockup WinUI](task-025-windows-mockup-native-verification.md)

## Lịch sử triển khai

Các mốc trước đây có thể bao gồm nhiều tính năng. Trạng thái và kết quả dưới đây được ghi nhận tại thời điểm thực hiện.

## Cải thiện thanh công cụ và canvas trên desktop

### Mục tiêu và phạm vi

Cải thiện thao tác soạn thảo trực tiếp trên macOS và Windows. Phạm vi gồm thanh công cụ, hiển thị bảng trong canvas, thêm hàng và cột, Title, checklist, danh sách đánh số và danh sách dấu đầu dòng. Dùng chung hành vi và thuật ngữ. Điều khiển theo quy ước từng nền tảng. Thư viện, tìm kiếm và trạng thái toàn app được xếp sang đợt sau.

Khảo sát và thiết kế có thể bắt đầu cạnh kế hoạch M1.8–M2. Giữ bản ứng viên dùng cho từng lượt nghiệm thu theo commit đã ghi. Nếu thay đổi UI chạm đường chạy đang nghiệm thu, chạy lại các ca liên quan trên build mới trước khi dùng kết quả để đóng mốc. [Kế hoạch đóng M1.8 và M2](../004-offline-saving-and-recovery/plan.md#đóng-m18-và-nghiệm-thu-m2-hai-chiều)

Phản hồi ngày 01/12/2026 bổ sung preview một dòng, menu Cài đặt và chỉ báo đồng bộ cho Windows. [Task chỉnh giao diện Windows](task-023-windows-notes-ui-polish.md)

### Đầu vào

- Windows đang đặt các lệnh hàng/cột thường trực trên thanh công cụ, kể cả ngoài bảng. Rich Edit mặc định đã có các lệnh chỉnh bảng, kiểu Title, số thứ tự và checkbox. Canvas một vùng nhập trên Windows tiếp tục theo [M4-W.10](../002-note-editing/plan.md#windows--danh-sách-ghi-chú-và-canvas-theo-đặc-tả-mới). Dùng editor mặc định khi nghiệm thu lượt này. [Thanh công cụ WinUI](../../../clients/windows/Notes/MainPage.xaml) · [Editor WinUI](../../../clients/windows/Notes/MainPage.xaml.cs)
- macOS TextKit 1 hiển thị bảng trong canvas, có menu ngữ cảnh thêm hàng/cột, và đã có các kiểu đoạn và danh sách trong menu định dạng. Kiểm chứng vị trí con trỏ và khả năng tìm thấy lệnh trên app native. [Thanh công cụ macOS](../../../clients/macos/Notes/LibraryView.swift) · [Canvas macOS](../../../clients/macos/Notes/NoteCanvas.swift)
- Dùng [spec editor](../002-note-editing/spec.md#hành-vi-soạn-thảo), [bộ mockup UI/UX macOS & Windows](../../ui-ux/README.md) và [fixture M2](../../../fixtures/m2/README.md) làm đầu vào. Bổ sung kịch bản có Title, bảng giữa hai đoạn, ô dài có tiếng Việt và emoji, checklist, danh sách đánh số và dấu đầu dòng. Dùng các thao tác CRDT và đường lưu hiện có.

### Đầu ra và tiêu chí nghiệm thu

- [ ] **Baseline và thiết kế.** Có ảnh editor hiện hành trên hai OS và bản phác vị trí lệnh, bảng, Title và ba kiểu danh sách ở cửa sổ rộng/hẹp. Ghi trạng thái menu khi con trỏ ở đoạn thường, danh sách hoặc ô bảng.
- [ ] **Thanh công cụ.** Có lệnh **Kiểu đoạn**, **Danh sách**, **Checklist** và **Bảng**, có tên truy cập được và trạng thái theo vị trí con trỏ. Lệnh thêm hàng/cột chỉ khả dụng khi chọn ô hợp lệ. Chọn kiểu hoặc đóng menu trả focus và vùng chọn đúng về canvas. Các lệnh chính vẫn truy cập được ở cửa sổ hẹp.
- [ ] **Bảng trong canvas.** Bảng nằm đúng giữa hai đoạn, đường kẻ và đệm nhất quán, ô dài xuống dòng và ô đang sửa có chỉ báo. Từ ô giữa và ô cuối, **Thêm hàng sau** chèn một hàng dưới ô đang chọn và đặt con trỏ vào cột tương ứng. **Thêm cột sau** chèn một cột bên phải và đặt con trỏ vào hàng tương ứng. Mỗi thao tác thêm đúng một hàng/cột, giữ dữ liệu, định dạng các ô cũ và có undo/redo. Sau ACK, mở lại vẫn đúng kích thước, nội dung và vị trí bảng.
- [ ] **Title, checklist và danh sách.** Dòng đầu ghi chú mới là Title trong canvas. Enter ở cuối Title đưa con trỏ vào Body. Checklist có checkbox tương tác. Danh sách đánh số tự cập nhật số khi chèn, xóa, undo hoặc redo mục. Danh sách dấu đầu dòng căn dòng tiếp theo với nội dung. Enter nối danh sách, Enter trên mục trống thoát về Body, Shift+Enter tạo dòng phụ trong cùng mục. Mở lại giữ loại, nội dung, cấp thụt và trạng thái checklist theo thao tác đã hỗ trợ.
- [ ] **Nghiệm thu native.** Dùng cùng ghi chú hỗn hợp trên hai OS, kiểm tra sáng/tối, cửa sổ hẹp, chuột, bàn phím và Telex cạnh emoji trong ô và mục danh sách. Ghi build, kích thước cửa sổ, ảnh trước/sau, vùng chọn, kết quả undo/redo và đối chiếu dữ liệu sau khi mở lại. Chạy lại ca M1.8/M2 bị ảnh hưởng trên ứng viên mới.

### Các task triển khai

| Task | Đầu ra | Phụ thuộc |
| --- | --- | --- |
| [UX.1 · Khảo sát và thiết kế](task-021-baseline-and-design.md) | Ảnh và số liệu trước sửa, bản phác, cấu trúc lệnh và tiêu chí đối chiếu | App native, kho thử, spec editor |
| [UX.3 · Thanh công cụ](../002-note-editing/task-024-editor-and-toolbar.md) | Lệnh soạn thảo chính, trạng thái và menu theo ngữ cảnh | UX.1 |
| [UX.2 · Bảng trong canvas](../002-note-editing/task-038-canvas-tables.md) | Hiển thị bảng và thêm hàng/cột tại ô đang chọn | UX.1, quy tắc lệnh từ UX.3 |
| [Menu hàng và cột trên canvas Windows](../002-note-editing/task-040-windows-canvas-table-hover-menu.md) | Menu thêm và xóa hàng hoặc cột tại ô dưới chuột | UX.2, canvas Rich Edit native |
| [Đổi chiều rộng bảng trên canvas Windows](../002-note-editing/task-041-windows-canvas-table-resize.md) | Kéo đường phân cách cột và mép phải, lưu chiều rộng trong ghi chú | UX.2, menu bảng Windows, editor Rust |
| [UX.4 · Title, checklist và danh sách](../002-note-editing/task-029-title-checklist-and-lists.md) | Phân cấp Title/Body và luồng chỉnh sửa ba kiểu danh sách | UX.1, quy tắc lệnh từ UX.3 |
| [UX.5 · Nghiệm thu editor](task-022-acceptance.md) | Bằng chứng trước/sau, kết quả native và hồi quy | UX.2–UX.4, build và fixture trên hai OS |
| [Chỉnh giao diện Windows theo phản hồi](task-023-windows-notes-ui-polish.md) | Cỡ chữ canvas, preview một dòng, thanh icon, Cài đặt và chỉ báo đồng bộ | UX.3, UX.4, WinUI và core Rust |

### Trạng thái và tiến độ

Cập nhật 01/12/2026 · **Đang thực hiện** · 0/5 task đạt đủ tiêu chí trên hai nền tảng. Các thay đổi đã vào editor mặc định của hai client. macOS còn cần phiên native có Xcode.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| UX.1 | Đang thực hiện | Đã đối chiếu ảnh WinUI trước thay đổi với mã nguồn hai client và chốt vị trí các nhóm lệnh. | Bổ sung ảnh native macOS và đối chiếu ở cửa sổ hẹp. |
| UX.3 | Đang thực hiện | Hai client đã tách Kiểu đoạn, Danh sách, Checklist và Bảng. WinApp CLI gọi được lệnh chèn bảng và thêm hàng/cột từ menu thật. | Xác nhận điều hướng và đóng menu bằng bàn phím trên cả hai OS. |
| UX.2 | Đang thực hiện | WinUI đã qua vị trí chèn, ô nhận con trỏ, undo/redo và mở lại bảng với dữ liệu tiếng Việt và emoji. TextKit 1 đi qua cùng hợp đồng thao tác Rust. | Build và kiểm tra hiển thị, cuộn, vùng chọn trên AppKit. |
| UX.4 | Đang thực hiện | Core tạo ghi chú mới với Title. WinUI đã qua ca Title sang Body, đổi kiểu để cập nhật thứ tự và tick checklist. | Chạy lại trên macOS và kiểm tra các ca phím thật. |
| UX.5 | Bị chặn | Rust/C ABI đạt 43 ca. WinUI đạt M0, M1 6/6, M2 12/12 trên host và M4 8/8. Đã bổ sung ca định dạng và bảng vào `--verify-desktop` trên macOS. | Chạy Xcode, bộ kiểm tra native và rà theme/Telex/trợ năng khi có máy Mac. |

## Danh sách ghi chú và nhịp dòng trên macOS

### Mục tiêu và phạm vi

Giữ một danh sách ghi chú trên macOS, tăng độ rõ của hàng và giảm khoảng cách giữa các dòng trong editor. Dùng bố cục native và kiểu chữ phân cấp của dự án.

### Đầu vào

- Ảnh màn hình ngày 30/11/2026 cho thấy nút List/Grid cạnh ô tìm kiếm và các dòng Body, danh sách đánh số có khoảng cách lớn.
- Tham khảo [cách xem danh sách](https://support.apple.com/guide/notes/customize-how-notes-appear-apd000074a4e/mac) và [kiểu đoạn trong Apple Notes](https://support.apple.com/guide/notes/apd1955d3b21/mac).
- [Spec editor](../002-note-editing/spec.md#hành-vi-soạn-thảo) và [spec client](../007-installation-and-updates/spec.md#yêu-cầu-ứng-dụng-và-nghiệm-thu-bản-phát-hành) quy định phạm vi macOS.

### Đầu ra và tiêu chí nghiệm thu

- [x] Cập nhật spec trước mã nguồn.
- [x] Thanh tìm kiếm chỉ có chức năng nhập và xóa truy vấn. Note hiển thị trong danh sách một cột với tiêu đề, đoạn xem trước và biểu tượng trạng thái phù hợp.
- [x] Kiểm tra Body, đoạn tự xuống hàng, đoạn trống, Title, danh sách đánh số và checklist theo nhịp dòng trong spec.
- [x] Build macOS và chạy kiểm chứng desktop qua Swift/UniFFI.

### Các task triển khai

1. [MAC.UI.1 — Danh sách và nhịp dòng](task-013-macos-list-and-editor-density.md). Phụ thuộc ứng dụng desktop macOS hiện có.

### Trạng thái và tiến độ

Ngày 30/11/2026 · Hoàn thành · 1/1 task hoàn thành.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| MAC.UI.1 | Hoàn thành | Build arm64, 5 nhóm kiểm chứng desktop và ca giao diện với kho thử đạt | — |

## Hoàn thiện giao diện desktop theo mockup

[Roadmap phát triển Notes](../../roadmap.md) · [Bộ mockup UI/UX](../../ui-ux/README.md)

Phần Windows của UI.2–UI.4 có kế hoạch triển khai và ma trận nghiệm thu riêng. [Hoàn thiện WinUI theo mockup Windows](#hoàn-thiện-winui-theo-mockup-windows)

### Mục tiêu và phạm vi

Hoàn thiện màn hình chính và các trạng thái trong sáu mockup macOS và Windows. Theo dõi bằng chứng trên app native theo mốc M1–M4. M1.8 và M2 kiểm tra bố cục và luồng offline cốt lõi. Lượt M4 kiểm tra thêm thao tác Smart Folder trong sidebar. Các ca editor chi tiết tiếp tục theo [UX.2–UX.5](#cải-thiện-thanh-công-cụ-và-canvas-trên-desktop). Việc nghiệm thu adapter Windows mới theo [M4-W.10](../002-note-editing/plan.md#windows--danh-sách-ghi-chú-và-canvas-theo-đặc-tả-mới).

### Đầu vào

- [Mockup và quy ước UI/UX](../../ui-ux/README.md), [spec client](../007-installation-and-updates/spec.md#yêu-cầu-ứng-dụng-và-nghiệm-thu-bản-phát-hành) và [spec editor](../002-note-editing/spec.md#hành-vi-soạn-thảo).
- Baseline macOS ngày 02/12/2026 có danh sách một cột, tìm kiếm cố định, TextKit 1 và màn hình khóa. Sidebar chia các nhóm thư viện, thư mục và Smart Folders trước nhóm tag. Quick Note từng tạo ghi chú trong cửa sổ thư viện. [Giao diện thư viện](../../../clients/macos/Notes/LibraryView.swift) · [Điểm vào Quick Note](../../../clients/macos/Notes/NotesApp.swift)
- Windows đã có preview một dòng, thanh icon cuộn ngang, Cài đặt và Tags cùng vùng cuộn với thư mục. Cửa sổ Quick Note hiện nhập và lưu văn bản. [Bằng chứng Windows](task-023-windows-notes-ui-polish.md) · [Quick Note hiện tại](../../../clients/windows/Notes/QuickNoteWindow.cs)
- Dùng kho thử có thư mục lồng nhau, Smart Folder, tag, ghi chú ghim và khóa, ghi chú cũ và một ghi chú hỗn hợp có Title, bảng, checklist, danh sách và emoji. Dùng thêm kho trống, truy vấn không có kết quả và phiên sync hai thiết bị.
- Đầu vào đợt macOS ngày 03/12/2026 gồm ba mockup macOS trong repo và editor TextKit 2 đã tích hợp ở `ba5c8c1`. Kiểm tra UI với bản Release và thư mục dữ liệu biệt lập.

### Đầu ra và tiêu chí nghiệm thu

- [ ] Hai màn hình chính ở theme sáng/tối đúng bố cục, điều hướng, kiểu danh sách, canvas và vị trí lệnh theo mockup tương ứng. Kiểm tra tìm kiếm khi kho trống, tìm không có kết quả, xóa truy vấn và lọc bằng tag.
- [ ] macOS ở khoảng 820 px chuyển sang danh sách và editor, có cách mở lại sidebar và truy cập các lệnh soạn thảo. Windows ở khoảng 814 px cuộn được nhóm icon, giữ hai menu bên phải và preview một dòng.
- [ ] Trạng thái lưu và đồng bộ đúng theo từng nền tảng. Lượt kiểm tra M3 bao phủ sync tắt, đang đồng bộ, outbox chờ, lỗi và hoàn tất trên phiên chạy thực.
- [ ] Màn hình khóa và Quick Note đạt các ca mở bằng tùy chọn native, mật khẩu, phím tắt, tạo checklist và kiểm chứng dữ liệu sau khi mở lại.
- [ ] Có ảnh chụp đối chiếu đủ sáu mockup và kết quả thao tác trên cả hai OS. Ghi commit, loại bản build, phiên bản OS, kích thước cửa sổ, tỷ lệ hiển thị và fixture. Chạy lại các ca M1.8/M2 bị ảnh hưởng theo [kế hoạch offline](../004-offline-saving-and-recovery/plan.md#đóng-m18-và-nghiệm-thu-m2-hai-chiều).

### Các task triển khai

| Task | Đầu ra | Phụ thuộc |
| --- | --- | --- |
| [UI.1 · Thư viện và cửa sổ hẹp macOS](task-014-desktop-mockup-macos-library-and-compact.md) | Sidebar, danh sách và chế độ hai cột trên macOS | Giao diện thư viện SwiftUI hiện có và nhóm lệnh UX.3 |
| [UI.2 · Màn hình chính và Cài đặt Windows](task-015-desktop-mockup-windows-shell-and-settings.md) | Màn hình WinUI sáng/tối, editor tràn khung, Cài đặt và chỉ báo sync | Giao diện WinUI hiện có, UX.2–UX.4 và môi trường M3 cho các ca sync |
| [UI.3 · Ghi chú khóa và Quick Note](../005-note-lock/task-001-desktop-mockup-locked-note-and-quick-note.md) | Màn hình khóa và Quick Note trên hai OS | Tính năng Locked Notes, hệ thống lưu cục bộ và phím tắt native |
| [UI.4 · Nghiệm thu giao diện native](task-024-desktop-mockup-native-acceptance.md) | Ảnh đối chiếu và kết quả native theo mốc | UI.1–UI.3 theo phạm vi từng mốc, UX.5 và bản ứng viên cho hai OS |

### Tiến độ đối chiếu mockup

Cập nhật 03/12/2026 · **Đang thực hiện** · **1/4 task đạt đủ tiêu chí**. UI.2 đã hoàn thành.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| UI.1 | Đang thực hiện | Đã triển khai sidebar, danh sách, toolbar và bố cục hẹp. Đã kiểm tra hai theme, chuyển sang hai cột và menu Bảng trên Release. | Hoàn tất kiểm tra bàn phím trong menu thư mục, lọc tag và giữ vùng chọn khi resize. |
| UI.2 | Hoàn thành | WinUI đã đối chiếu hai theme, cửa sổ hẹp, menu thư mục gồm xóa và Cài đặt. M2 đạt 12/12 và M3 HTTP đạt 7/7, gồm đồng bộ xóa thư mục. | Đưa ảnh và báo cáo Windows vào ma trận UI.4. |
| UI.3 | Đang thực hiện | macOS đã có màn hình khóa và Quick Note nổi. Release đạt ca mật khẩu, mở Quick Note trong app và mở lại dữ liệu SQLCipher. | Kiểm tra phím toàn cục, Touch ID trên bản ký phát hành và tiến độ UI.W.2–UI.W.3. |
| UI.4 | Đang thực hiện | Đã đối chiếu hai theme, cửa sổ hẹp và Quick Note macOS. `--verify-desktop` đạt. | Hoàn tất phần còn lại của ma trận UI.4 và xác minh sync M3. |

## Hoàn thiện WinUI theo mockup Windows

[Roadmap](../../roadmap.md) · [Kế hoạch giao diện desktop](#hoàn-thiện-giao-diện-desktop-theo-mockup) · [Quy ước UI/UX](../../ui-ux/README.md)

### Mục tiêu và phạm vi

Hoàn thiện và nghiệm thu toàn bộ giao diện WinUI trong ba ảnh Windows mới nhất của repo. Phạm vi gồm màn hình chính sáng và menu thư mục, màn hình chính tối và Cài đặt, cửa sổ hẹp, màn hình khóa và Quick Note. Kết quả cập nhật tiến độ Windows của UI.2–UI.4 trong kế hoạch desktop.

### Đầu vào

- [Màn hình chính sáng](../../ui-ux/images/windows-main-light.svg), [màn hình chính tối](../../ui-ux/images/windows-main-dark.svg), [cửa sổ hẹp, Windows Hello và Quick Note](../../ui-ux/images/windows-states-light.jpg). Phạm vi Windows tiếp nối yêu cầu trước.
- [Ghi chú mẫu Canvas Windows Light](task-012-windows-mockup-sample-note.md) để đối chiếu tiêu đề, đoạn văn, checklist, bảng và danh sách.
- [Checkbox Canvas theo thiết kế Windows](../002-note-editing/task-031-windows-canvas-checkbox-style.md) và [con trỏ trong lề checklist](../002-note-editing/task-030-windows-canvas-checkbox-caret.md) ghi kết quả kiểm tra nút và vị trí nhập trong editor.
- [Icon Checklist trên toolbar Windows](../002-note-editing/task-032-windows-checklist-toolbar-icon.md) ghi kết quả đồng bộ kiểu nút với các lệnh định dạng.
- [Con trỏ trong lề danh sách Windows](../002-note-editing/task-033-windows-list-caret.md) ghi kiểm tra cho dấu chấm, gạch ngang và số thứ tự trong Canvas.
- Baseline `d6b135f` đã có sidebar thu gọn, tìm kiếm và tạo ghi chú cùng hàng, preview một dòng và editor tràn cột. Theme tối đã được đối chiếu ở 1200 và 814 px, toolbar đã cuộn được ở 660 px. M0 đạt, M1 đạt 6/6, M2 Windows đạt 12/12 và M4 Debug đạt 10/10. [Bằng chứng UI.2](task-015-desktop-mockup-windows-shell-and-settings.md)
- Dùng bản Windows x64 với kho SQLCipher thử riêng. Fixture gồm cây thư mục, Smart Folder, tag, ghi chú ghim và khóa, ghi chú cũ, nội dung tiếng Việt dài và ghi chú có Title, checklist, danh sách, bảng, emoji. Bổ sung kho trống và truy vấn không có kết quả. Ca sync cần hai client thử và listener hoạt động. Ca Windows Hello cần máy đã cấu hình Hello.
- **Quy tắc Xóa thư mục đã được duyệt.** Ghi chú trực tiếp về Hộp thư, thư mục con lên một cấp và Smart Folder chỉ mất bộ lọc. [UI.W.1](task-005-windows-mockup-folder-deletion.md)
- **Chờ xác nhận điều khiển phụ của Quick Note.** Ảnh có ghim, tùy chọn và menu `…`. Task UI.W.3 ghi phần cần chốt. Có thể triển khai checklist và luồng lưu trước.

### Đầu ra và tiêu chí nghiệm thu

- [x] **Màn hình chính.** Đối chiếu ảnh WinUI sáng/tối với hai SVG. Ở cửa sổ rộng có sidebar Mica, cột 200/260 theo đơn vị WinUI, nhóm Thư mục và Tags, editor tràn cột và hàng icon 32×32. Kiểm tra tạo ghi chú, tìm kiếm, xóa truy vấn, chọn tag, dấu ghim/khóa và preview một dòng ở kho trống, có dữ liệu và không có kết quả.
- [ ] **Cửa sổ hẹp.** Ở khoảng 814 px, mở lại được sidebar từ bố cục hai cột. Đổi kích thước giữ ghi chú đang mở, truy vấn và vùng chọn editor. Khi toolbar thiếu chỗ, cuộn ngang đến lệnh cuối và kiểm tra `…` cùng **Cài đặt** vẫn truy cập được. Ca giữ vùng chọn qua resize thuộc ma trận cuối UI.W.4.
- [x] **Menu thư mục và Cài đặt.** Kiểm tra menu chuột phải và bàn phím theo ngữ cảnh. Xóa an toàn và đồng bộ nhất quán theo quy tắc được duyệt. Cài đặt có tự sắp checklist, trạng thái E2EE, **Đồng bộ ngay** và **Tài khoản**. Chỉ báo cạnh `…` đúng trong các ca tắt, đang chạy, outbox chờ, lỗi, retry và hoàn tất.
- [ ] **Màn hình khóa và Quick Note.** Đối chiếu hai trạng thái với ảnh JPG. Hello và mật khẩu mở đúng ghi chú, hủy hoặc thất bại giữ màn hình khóa. Quick Note mở qua **Win+Alt+N**, hỗ trợ checklist tương tác, xác nhận lưu trước khi đóng và mở lại được từ Hộp thư.
- [ ] **Bằng chứng bàn giao.** Lưu ảnh màn hình chính sáng/tối có menu tương ứng, ảnh cửa sổ hẹp có sidebar mở/đóng, màn hình khóa và Quick Note. Ghi commit, bản build, OS, DPI, kích thước và fixture. Gắn kết quả hồi quy Windows vào các mốc M2, M3 và M4 tương ứng.

### Các task triển khai

| Task | Kết quả cần giao | Phụ thuộc |
| --- | --- | --- |
| [UI.W.1 · Xóa thư mục an toàn](task-005-windows-mockup-folder-deletion.md) | Quy tắc đã duyệt, giao dịch lưu trữ và đồng bộ, lệnh menu theo ngữ cảnh | TD-029, Rust core/FFI và phiên sync thử |
| [UI.2 · Màn hình chính và Cài đặt Windows](task-015-desktop-mockup-windows-shell-and-settings.md) | Hoàn thiện hai theme, bố cục hẹp, menu thư mục và chỉ báo đồng bộ | Baseline `d6b135f`, UI.W.1 cho lệnh xóa, UX.3 và môi trường M3 cho sync |
| [Kích thước cửa sổ khi khởi động](task-020-windows-startup-window-size.md) | Cửa sổ chính mở ở 1120 × 720 DIP, giới hạn theo vùng làm việc | WinUI `AppWindow` và DPI của cửa sổ |
| [Ghi nhớ kích thước cửa sổ Notes](task-018-windows-remember-resized-window.md) | Lưu hai chiều khi đổi kích thước và dùng lại ở lần mở sau | Kích thước mặc định và thư mục dữ liệu cục bộ |
| [UI.W.2 · Màn hình khóa WinUI](../005-note-lock/task-002-windows-mockup-lock-screen.md) | Màn hình khóa theo ảnh, Hello chính và mật khẩu dự phòng | M4-W.2, thiết bị Windows Hello |
| [UI.W.3 · Quick Note WinUI](task-010-windows-mockup-quick-note.md) | Cửa sổ nổi có checklist, nút tạo, giữ bản nháp đến ACK | Điểm vào Quick Note, SQLCipher và hợp đồng checklist |
| [UI.W.4 · Nghiệm thu mockup Windows](task-025-windows-mockup-native-verification.md) | Ma trận ảnh, chuột/phím, trợ năng và hồi quy Windows | UI.2, UI.W.1–UI.W.3, bản ứng viên và các môi trường nghiệm thu |

Có thể làm đối chiếu shell/theme, màn hình khóa và Quick Note song song với việc chốt quy tắc xóa. Ma trận cuối chạy trên một bản ứng viên sau khi các task triển khai đạt tiêu chí.

### Trạng thái và tiến độ

Cập nhật 02/12/2026 · **Đang thực hiện** · **2/5 task đạt đủ tiêu chí**. UI.W.1 và UI.2 đã hoàn thành.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| UI.W.1 | Hoàn thành | Đã thử xóa và hủy trên WinUI, rollback SQLite, tương thích v1, replay v7 và hội tụ sau chỉnh sửa offline. | Đưa ca xóa vào ma trận UI.W.4. |
| UI.2 | Hoàn thành | Đã đối chiếu hai theme, kiểm tra menu thư mục và Cài đặt. M2 đạt 12/12, M3 HTTP đạt 7/7 và M4 đạt 11/11. | Đưa bằng chứng vào ma trận UI.W.4. |
| UI.W.2 | Chưa bắt đầu | Luồng mật khẩu đã qua M4 Debug. | Rà phân cấp hai nút và thử Hello trên thiết bị đã cấu hình. |
| UI.W.3 | Chưa bắt đầu | Cửa sổ nổi lưu văn bản, hiện chạy lưu khi đã đóng cửa sổ. | Thêm checklist và nút tạo, giữ bản nháp đến khi nhận ACK. |
| UI.W.4 | Chưa bắt đầu | Có baseline hồi quy Windows và ảnh một phần. | Chuẩn bị fixture và thu đủ ảnh, kết quả thao tác trên build ứng viên. |

## Biểu tượng Notes trên desktop

Dùng biểu tượng Notes trong ứng dụng và gói phát hành của từng hệ điều hành.

Các task dưới đây lưu phạm vi, phụ thuộc và kết quả kiểm tra ban đầu.
