# M4-W.10.3 · Tích hợp một canvas vào editor thư viện

[Kế hoạch M4-W.10](plan.md#windows--danh-sách-ghi-chú-và-canvas-theo-đặc-tả-mới)

**Trạng thái** — Đang thực hiện

## Phạm vi

Thay projection phân khúc và editor riêng từng ô bằng host đã kiểm chứng trong luồng mở ghi chú chính. Ánh xạ caret và hai đầu vùng chọn giữa Rich Edit và ID block/ô/offset UTF-16. Dùng helper UTF-16 hiện có, batch `EditorOp` và patch từ Rust qua [OfflineSession](../../../clients/windows/Notes/OfflineSession.cs). Gắn undo/redo của giao dịch Rust với phục hồi vùng chọn. Tận dụng luồng chờ hết composition, retry/discard và reload sau sync trong WinUI.

## Phụ thuộc

[M4-W.10.2](task-010-rich-edit-prototype.md) đạt và host đã được chốt. Dùng [editor Rust](../../../core/notes-app/src/editor.rs), luồng lưu Windows và fixture ghi chú hiện có. Tiếp tục ca xuyên khối còn mở của [M4-W.9.3](task-008-canvas-cross-block-editing.md).

## Tiêu chí nghiệm thu

- [ ] Mở ghi chú có đủ các loại block cũ trong một vùng nhập. Điều hướng bằng chuột/phím và Shift+mũi tên xuyên ô bảng, ảnh và thẻ liên kết; ảnh và thẻ liên kết chọn/xóa theo khối. Phím mở link và chỉnh hàng/cột tác động đúng đối tượng.
- [ ] Xóa và gõ đè vùng chọn xuyên đoạn, checklist, ô và block nhúng đều qua một batch lưu cho mỗi thao tác. Một lần undo phục hồi đúng cấu trúc, marks, hai đầu vùng chọn và nội dung. Redo áp lại đúng kết quả. Format chỉ áp vào phần văn bản được chọn, gồm cả phần trong ô.
- [ ] Title → Body khi Enter, Backspace gộp đoạn văn kề, Return/Shift+Return/Tab/Shift+Tab và toggle checklist hoạt động đúng. Tự sắp checklist giữ đúng mục đang thao tác. Dán ảnh và chèn liên kết tại caret, lưu và mở lại đúng vị trí.
- [ ] Thử fixture cũ, sửa đúng ô cạnh emoji, tìm trong note, chuyển note qua lại giữ vùng chọn. Patch từ phiên khác chờ hết composition rồi khôi phục con trỏ/vùng chọn theo ID và offset hợp lệ. Ca lỗi commit, retry và bỏ bản chờ giữ nhất quán nội dung, revision và lịch sử.
- [x] Build và chạy replay M0 cùng ca kiểm chứng đường mở/lưu thật qua UI. Ghi kết quả và nợ kỹ thuật phát hiện vào task và sổ nợ.

## Tiến độ ngày 01/12/2026

Hai host trong [M4-W.10.2](task-010-rich-edit-prototype.md) đều chỉnh điểm đầu hoặc cuối của vùng chọn xuyên ô về ranh giới hàng. Đường lưu ô và undo bảng qua Rust có bằng chứng ở prototype. Điều kiện mở tích hợp là chọn được host và cách ánh xạ vùng chọn đáp ứng spec, rồi kiểm chứng bằng chuột, bàn phím và IME.

Lượt sau đã nối phép chiếu TOM2 với C ABI Rust trên cùng host thử. Gõ đè, mở lại, undo và replay composition đều đạt trên fixture. Phần tích hợp editor chính chờ bằng chứng Shift+mũi tên và Telex thật, đồng thời cần giữ hành vi ảnh và thẻ liên kết khi chỉnh sửa xuyên khối. [Kết quả và điều kiện còn mở](task-010-rich-edit-prototype.md)

Host tương tác đã ghi nhận Shift+mũi tên thật qua hàng bảng và từ đoạn văn vào giữa ô A1 trong ca đang thử composition. Ca chọn độc lập và commit/hủy qua Windows Telex vẫn mở. Phiên desktop hiện chỉ cấu hình bộ gõ US, nên chưa thay editor chính.

Host standalone đã qua Shift+Phải, commit và hủy Telex thật qua Rust, cùng ca gõ cạnh emoji trong ô. Build WinUI x64 Debug thành công. Cửa sổ WinUI Debug đã tạo được HWND con `RICHEDIT50W` với `ITextDocument2`, trong khi `RichEditBox` trả `E_NOINTERFACE`. Editor chính chưa chuyển host. Cần xác thực lifecycle, focus và mô hình giao dịch Rust cho toàn bộ block trước khi chuyển luồng mở ghi chú. [Kết quả prototype](task-010-rich-edit-prototype.md) · [Log kiểm tra HWND con](../../../target/w10-selection/winui-child/rich-edit-prototype.txt)

HWND con layered đã hiển thị trong WinUI Debug. Kéo chọn bốn hướng và chuyển focus sang TextBox rồi về native đều có log. Xóa và undo ảnh/liên kết qua C ABI Rust đạt trên kho fixture. [Log host nhúng](../../../target/w10-embedded-layered/embedded-probe.txt)

Đã nối một nhánh trong editor thư viện, bật bằng `--native-library-canvas` ở bản Debug có DLL probe đi kèm. Khi mở note, `MainPage` dựng một Rich Edit từ `EditorSnapshot`, ánh xạ UTF-16 của đoạn, ô và embed về ID thật, rồi dựng lại từ trạng thái sau patch. Gõ ký tự thường, Backspace, Delete và undo/redo đi qua phiên Rust hiện tại. HWND tạm ẩn khi mở hộp thoại và giải phóng khi chuyển note hay hiện màn hình khóa. Luồng mặc định vẫn dùng editor hiện có. [Adapter editor thư viện](../../../clients/windows/Notes/MainPage.NativeCanvas.cs)

Harness `--native-library-canvas --verify-native-library-canvas --data-dir <kho-mới>` đã qua projection ghi chú có bảng, ảnh và liên kết, sửa A1 cạnh emoji, xóa hai embed trong một revision, undo và mở lại note. Lượt desktop qua UI Automation thấy một tài liệu Rich Edit, và phím thật chèn `!` cạnh emoji rồi Ctrl+Z bỏ đúng ký tự đó. [Log nghiệm thu editor thư viện](../../../target/w10-library-validated/acceptance/native-library-acceptance.txt)

### IME trong editor thư viện

- Adapter Debug nhận thông báo composition của Rich Edit và giữ bản nháp trong HWND. Phím kết thúc hoặc hủy được ghi nhận trên luồng UI trước khi TSF xử lý. Commit ánh xạ về đúng ID hàng/cột và gửi một batch Rust. Escape dựng lại từ snapshot hiện tại và giữ nguyên revision. Undo/redo lưu hai đầu vùng chọn theo ID block, ô và offset UTF-16 sau ACK.
- Desktop Windows, Vietnamese Telex tích hợp. Trong A1 chứa `😀xy`, chọn ngược `xy` (`18→16`), gõ `tieengs` và Enter. Commit lưu `tiếng` ở revision `7→8`. Ctrl+Z lên `9`, phục hồi `xy` với cùng hướng `18→16` và TOM2 `31→29`. Gõ tiếp `tiee` rồi Escape giữ revision `9` và vùng chọn. Ctrl+Y và Ctrl+Z tiếp theo xác nhận lịch sử còn nguyên. Ca dấu cách ở revision `11→12` lưu `tiếng` kèm đúng một dấu cách, undo lên `13` và phục hồi `18→16`. [Log desktop Telex](../../../target/w10-library-ime-final/desktop-store/native-library-telex.txt)
- Để lặp lại trên bản mới, dùng `--native-library-telex-diagnostics --data-dir <kho-thử>`. `F6` kích hoạt profile Telex cho tiến trình thử. Native DLL được đóng gói cùng ứng dụng. Harness đã kiểm tra lại vùng chọn ngược trên đường lưu thường và undo. [Harness editor thư viện](../../../target/w10-library-ime-final/desktop-store/native-library-acceptance.txt)

Còn nối toolbar, hành vi Tab/Return ngoài composition và clipboard. Ca IME xuyên nhiều block, IME khác, khôi phục vùng chọn khi có patch đồng bộ, resize/DPI, retry và MSIX vẫn mở trước khi bật mặc định. [TD-026](../../technical-debt.md)

## Tiến độ ngày 06/12/2026

- [x] Editor thư viện Rich Edit native giữ hai đầu khi kéo chọn từ đoạn vào ô, từ ô ra đoạn và qua toàn bảng. UI Automation báo một vùng soạn thảo có bảng. [Ảnh kéo chọn trên desktop](../../../target/windows-native-table-20261206/native-cross-selection.png)
- [x] `Ctrl+C` xuất văn bản Unicode và HTML từ cùng vùng chọn logic. HTML giữ bảng và định dạng chữ. Văn bản dùng tab cho cột. Harness đọc lại cả hai định dạng và ca desktop xác nhận nội dung sao chép bằng Ctrl+C.
- [x] Gõ đè vùng bao trọn bảng xóa bảng và nối phần văn bản còn lại trong một giao dịch Rust. Vùng chọn chỉ đi vào một phần bảng giữ các ô ngoài vùng chọn. Undo phục hồi bảng, nội dung và hướng vùng chọn. Đã thử kéo chuột, gõ đè và Ctrl+Z trên desktop.
- [x] Dán văn bản Unicode đè vùng chọn dùng cùng giao dịch Rust. Đã thử Ctrl+V với tiếng Việt và Ctrl+Z trên desktop. Harness native đạt 9 ca và hồi quy editor mặc định đạt 7 ca. [Kết quả native](../../../target/windows-native-table-20261206/verify-8c39bf93/native-library-acceptance.txt)

Chạy `./scripts/run-windows.ps1` từ gốc repo để mở bằng bản Debug x64. Bản build chính và gói MSIX x64 tự đóng gói cầu nối Rich Edit. Script dùng bộ công cụ C++ x64 và Windows SDK của Visual Studio.

Đã nối định dạng chữ và kiểu đoạn, chèn bảng và thao tác hàng/cột, tìm kiếm, định dạng theo theme và lưu bookmark vùng chọn theo block/ô khi đổi ghi chú hoặc nạp lại snapshot. Các bản Debug và Release dùng chung editor native. Đã bỏ bố cục RichEditBox theo đoạn và ô cùng cờ chuyển editor. M1, M2 và M4 đọc vùng hiển thị của Rich Edit native và kiểm tra với snapshot Rust.

Đã build `target/windows-app` và MSIX Release x64 bằng cấu hình chính. Gói MSIX chứa `NotesRichEditProbe.dll`. Chạy bản standalone mà không truyền cờ chọn editor đạt 16 ca native và 7 ca hồi quy M1. [Kết quả native](../../../target/windows-main-check-1a7b68d7/native/native-library-acceptance.txt) · [Kết quả M1](../../../target/windows-main-check-1a7b68d7/m1/winui-acceptance.json)

Với vùng chọn bao trọn bảng, TOM dùng một vùng liền khi trả lại đúng hai đầu. Vietnamese Telex đã gõ `tiếng` qua bảng theo cả hai chiều trong một revision. Ctrl+Z khôi phục bảng và hướng vùng chọn. [Log chọn trọn bảng](../../../target/windows-native-full/verify-c6fb6ab7/native-library-telex.txt)

Với vùng chọn một phần ô, Rich Edit dùng một vùng nhập TSF tại đầu đang hoạt động. Các phần còn lại được tô sáng trong editor. Editor dùng hai đầu vùng chọn ban đầu để ghi một giao dịch Rust. Bộ thử đạt 17/17, gồm chọn theo hai chiều và đối chiếu chữ ngoài vùng chọn, ba ô còn lại, đoạn sau bảng và hướng vùng chọn sau hoàn tác. Trên bản Debug x64, kéo giữa đoạn văn và giữa A1 theo hai chiều, `Ctrl+C` lấy đúng `bảng` và `A`. Gõ Telex lưu `tiếng` trong một revision rồi `Ctrl+Z` khôi phục các vùng `6→14` và `14→6` tương ứng. [Log Telex](../../../target/windows-native-only/verification-372a76b2/verify-native-library-canvas/native-library-telex.txt) · [Kết quả bộ thử](../../../target/windows-native-only/verification-372a76b2/verify-native-library-canvas/native-library-acceptance.txt)

Bản x64 trong `target/windows-app` qua toàn bộ 12 lượt M2, gồm dán tài liệu 130 KB, lưu 40 lần chỉnh qua Rich Edit native, kiểm tra ảnh, sửa ô bảng, xử lý xung đột hoàn tác và mở lại dữ liệu. [Kết quả M2](../../../target/windows-native-only/m2-clipboard/verify/m2-result.json)

Đối chiếu tiêu chí canvas của kế hoạch trên bản x64 chính. Dùng `→` đi từ cuối đoạn vào giữa A1, rồi `Shift+←` chọn ngược về đoạn văn. `Delete` và một lần `Ctrl+Z` khôi phục đúng vùng `14→9`, nội dung và định dạng đậm của `A` trong HTML clipboard. Ca native xóa ảnh và liên kết trong một revision, hoàn tác và mở lại; M2 đối chiếu snapshot lưu bền và ảnh được render. Replay M0 đạt revision 8. [Log phím và hoàn tác](../../../target/windows-native-only/acceptance-keyboard.txt) · [Kết quả 17 ca native](../../../target/windows-native-only/verification-b4247c38/verify-native-library-canvas/native-library-acceptance.txt) · [Replay M0](../../../target/windows-app/m0-replay-result.json)

[Đặc tả · AC-11](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
