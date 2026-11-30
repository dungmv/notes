# 03. Đặc tả Tính năng & Rich Text Editor

## 0. Hành vi tham chiếu và nghiệm thu

Apple Notes trên macOS là chuẩn hành vi. Ghi phiên bản hệ điều hành và loại tài khoản dùng khi đối chiếu vì hành vi có thể khác theo phiên bản và tài khoản. Hai client dùng chung nội dung tài liệu và kết quả thao tác. Cách trình bày, menu, phím tắt và điều hướng theo quy ước của từng hệ điều hành.

| Mốc | Luồng | Kết quả quan sát được |
| :--- | :--- | :--- |
| Phase 1–2 | Tạo, sửa và mở lại | Tạo note đưa focus vào editor. Gõ tiếng Việt bằng IME, sửa cạnh emoji, undo/redo và chuyển note giữ đúng vùng chọn và nội dung. Note đã báo lưu còn nguyên sau khi kill và mở lại app. |
| Phase 1–2 | Checklist | Return tạo mục tiếp theo, Shift+Return xuống dòng trong cùng mục, Tab/Shift+Tab đổi cấp khi ở trong danh sách. Khi bật tự sắp xếp, đánh dấu sẽ đưa mục xuống cuối và bỏ đánh dấu đưa mục về nhóm chưa hoàn tất. |
| Phase 2 | Đính kèm và tìm kiếm | Dán ảnh vào vị trí con trỏ, mở lại vẫn giữ ảnh đúng vị trí. Tìm không dấu trả về note tiếng Việt tương ứng. Phím tắt tìm trong note và tìm toàn bộ đưa focus vào đúng nơi. |
| Phase 2 | Liên kết ghi chú | Gõ `>>`, chọn note đích bằng bàn phím và mở được liên kết. Nhãn dùng tiêu đề tự cập nhật khi đổi tên note đích. Nhãn tùy chỉnh giữ nguyên. |
| Phase 1–2 | Canvas liền mạch | Mỗi ghi chú có một canvas và một vùng nhập duy nhất. Trên cùng một ghi chú có văn bản, checklist, ảnh, bảng và liên kết, dùng phím mũi tên để di chuyển qua các khối và vào, ra khỏi ô bảng. Kéo chọn hoặc dùng Shift với phím mũi tên xuyên khối, rồi xóa và undo để khôi phục đúng nội dung, định dạng và vùng chọn. Enter tạo đoạn mới, Backspace ở đầu đoạn gộp với đoạn văn liền trước. |
| Phase 3 | Cùng một tài liệu trên hai máy | Hai thiết bị sửa offline rồi kết nối lại. Cả hai nhận cùng nội dung, định dạng, trạng thái checklist và ảnh; chỉnh sửa độc lập ở các đoạn khác nhau đều được giữ. |
| Phase 4+ | Khóa ghi chú | Danh sách hiện tiêu đề và trạng thái khóa. Tìm theo nội dung, tag và bộ lọc attachment không tiết lộ dữ liệu đã khóa. Hủy xác thực hoặc khóa lại sẽ đưa editor về màn hình khóa và bỏ trạng thái phiên mở khóa. |

Nguồn đối chiếu [Checklist](https://support.apple.com/en-ca/guide/notes/apd93c815aa0/mac), [phím tắt](https://support.apple.com/guide/notes/keyboard-shortcuts-and-gestures-apd46c25187e/mac) và [liên kết ghi chú](https://support.apple.com/en-gb/guide/notes/apde615d29c2/mac).

## 1. Bố cục Giao diện Chuẩn (3-Pane Layout)

Tương tự Apple Notes, ứng dụng sử dụng bố cục 3 cột có thể thu gọn linh hoạt:

1. **Cột 1 — Sidebar (Folders & Tags)**:
   - **System Folders**: All Notes, Quick Notes (tùy chọn), Shared (tương lai), Recently Deleted (30 ngày).
   - **User Folders**: Hỗ trợ kéo-thả sắp xếp, lồng thư mục con, đổi tên, gán icon.
   - **Smart Folders**: Tự động nhóm ghi chú theo điều kiện (ví dụ: `#work AND has:checklist`).
   - **Tag Browser**: Danh sách các `#tag` đang có, hỗ trợ chọn nhiều tag để lọc giao (AND).
2. **Cột 2 — Note List**:
   - Thanh tìm kiếm nhanh (Search bar) hỗ trợ filter chip (`Locked`, `Shared`, `Checklists`, `Attachments`, `#tag`).
   - Nhóm **Pinned** luôn nằm trên cùng, phía dưới phân nhóm theo thời gian (`Today`, `Previous 7 Days`, `Previous 30 Days`, theo tháng/năm).
   - Hiển thị: Tiêu đề (1 dòng), Ngày cập nhật + Snippet (1–2 dòng), Thumbnail nhỏ nếu có ảnh, icon khóa nếu là Locked Note.
   - **List View** là chế độ hiển thị duy nhất trên macOS và Windows. Cả hai dùng cùng bố cục danh sách một cột và cùng cấu trúc hàng, với trạng thái chọn theo giao diện hệ thống. Thanh tìm kiếm và nút xóa truy vấn nằm ở đầu cột, kể cả khi danh sách trống. Cả hai client loại bỏ Gallery View và điều khiển chuyển List/Grid.
3. **Cột 3 — Editor**:
   - Toolbar định dạng gọn gàng: Checklist, Format (`Aa`), Table, Attachment, Link Note, Lock, Share/Export, Pin, Info (số từ, ký tự, ngày tạo/sửa).

---

## 2. Tính năng Soạn thảo (Editor Capabilities)

### 2.1. Kiểu chữ & Block Styles
- **Paragraph Styles**: Title, Heading, Subheading, Body, Monospaced, Block Quote.
- **Inline Formatting**: Bold (`Cmd/Ctrl+B`), Italic (`Cmd/Ctrl+I`), Underline (`Cmd/Ctrl+U`), Strikethrough, Highlight (nhiều màu), Inline Code, Hyperlink.
- **Lists**:
  - Bulleted List (`- ` hoặc `* ` tự động chuyển đổi khi gõ).
  - Dashed List.
  - Numbered List (`1. `).
  - **Interactive Checklists**: Gõ `[] ` để tạo nhanh; bấm `Enter` để tạo dòng checklist mới; hỗ trợ cài đặt **"Automatically sort checked items"** (tự động đẩy mục đã tick xuống cuối danh sách).
- **Tables**: Tạo bảng, thêm/xóa/kéo thả hàng và cột, định dạng text bên trong ô.
- **Note Linking**: Gõ `>>` để mở danh sách gợi ý và chèn liên kết tới một ghi chú khác (`notes://note/<uuid>`). Hỗ trợ dùng tiêu đề hiện tại của ghi chú đích hoặc nhãn tùy chỉnh.
- **Inline Tags**: Gõ `#từ-khóa` tự động highlight thành tag pill và đồng bộ vào `note_tags` ngay khi kết thúc từ.

### 2.2. Đính kèm (Attachments)
- Kéo-thả hoặc dán (Paste) trực tiếp ảnh, PDF, audio, file bất kỳ vào ghi chú.
- Ảnh hỗ trợ xem cỡ lớn (Large) hoặc cỡ nhỏ (Small/Thumbnail) và mở Lightbox khi click đúp.
- PDF hỗ trợ xem inline trang hiện tại hoặc mở bằng trình xem mặc định.

### 2.3. Canvas soạn thảo liền mạch (Single-Canvas Editing)

Mỗi ghi chú có **một canvas và một vùng nhập văn bản duy nhất**. Vùng nhập quản lý một con trỏ, một vùng chọn và một phiên nhập liệu cho toàn bộ ghi chú. Yêu cầu này áp dụng cho mọi client.

- **Không viền input**: đoạn văn, checklist và tiêu đề nằm trong cùng canvas; không hiển thị khung hay đường viền cho từng block; đoạn trống chiếm đúng một dòng; khoảng cách giữa các đoạn chỉ là giãn dòng.
- **Nhịp dòng trên mọi nền tảng** dùng chiều cao tự nhiên của font, thêm tối đa 1 pt giữa các dòng tự xuống hàng và 0 pt sau đoạn Body, mục danh sách và mục checklist. Một đoạn trống chiếm đúng một dòng Body. Title và các cấp Heading phân biệt bằng cỡ chữ và độ đậm, với khoảng cách sau đoạn tối đa 3 pt. Mỗi client quy đổi các giá trị `pt` sang đơn vị bố cục tương ứng của nền tảng và giữ nguyên định dạng đã lưu, số thứ tự, cấp thụt lề và vị trí con trỏ.
- **Tiêu đề**: dòng đầu áp kiểu Title trong cùng canvas (không phải ô tiêu đề riêng). Enter tại dòng tiêu đề tạo đoạn Body kế tiếp trong cùng canvas.
- **Con trỏ và vùng chọn xuyên suốt** di chuyển bằng chuột hoặc bàn phím từ đầu đến cuối ghi chú. Kéo chọn hoặc dùng Shift với phím mũi tên để mở rộng vùng chọn qua nhiều đoạn và khối. Định dạng áp vào các phần văn bản trong vùng chọn. Xóa hoặc gõ đè vùng chọn là một thao tác chỉnh sửa, và undo khôi phục nội dung, định dạng và vùng chọn.
- **Checklist trong canvas**: mỗi mục checklist là một dòng trong canvas với checkbox bấm được; Enter tạo mục tiếp theo, Shift+Enter xuống dòng trong cùng mục, Tab/Shift+Tab đổi cấp.
- **Khối nhúng trong dòng chảy** — Ảnh và thẻ liên kết có vị trí trong cùng tài liệu và được chọn hoặc xóa như một khối. Nội dung từng ô bảng thuộc cùng vùng nhập và vùng chọn. Có thể di chuyển con trỏ hoặc mở rộng vùng chọn từ văn bản bên ngoài vào ô bảng và từ ô bảng ra văn bản mà không chuyển sang một vùng nhập khác.
- **Cấu trúc dữ liệu không đổi**: canvas chỉ là lớp trình bày; mô hình block và hợp đồng thao tác CRDT (`replace`, split/merge, `paragraph_style`, `toggle`) giữ nguyên.

---

## 3. Chiến lược Kiến trúc Editor Đa nền tảng

**Quyết định kiến trúc** — Chọn phương án A, dùng bộ máy soạn thảo native của từng nền tảng. Các client dùng chung mô hình tài liệu và hợp đồng `EditorOp`/patch qua Rust.

### Bộ máy soạn thảo theo nền tảng

- **macOS** dùng một `NSTextView` TextKit 1 cho toàn bộ ghi chú, đặt trong `NSScrollView` và bọc bằng `NSViewRepresentable` cho SwiftUI. Lớp tích hợp ánh xạ vị trí con trỏ và vùng chọn trong `NSTextView` về ID block hoặc tọa độ ô bảng. Rust giữ mô hình block và tiếp nhận các thao tác chỉnh sửa. [Editor Simplenote macOS](https://github.com/Automattic/simplenote-macos/blob/d1d7d59863ccb6cc32c5f15ff19645f56c5b5d83/Simplenote/NoteEditorViewController.m#L71-L84)
- **Windows** dùng bộ máy Rich Edit native, với `RichEditBox` (WinUI 3) là điểm xuất phát. Một tài liệu soạn thảo quản lý toàn bộ ghi chú theo [§2.3](#23-canvas-soạn-thảo-liền-mạch-single-canvas-editing).
- **Rust Core** giữ trạng thái CRDT và cung cấp API diff/patch gia tăng cho các client.

### Hợp đồng và nghiệm thu chung

- Mọi API giữa editor và `notes-crdt` quy định rõ hệ quy chiếu offset. Swift `NSString` và C# `string` dùng đơn vị UTF-16. Rust và GTK4 dùng offset byte UTF-8. `notes-ffi` cung cấp hàm chuyển đổi để giữ đúng vị trí con trỏ với tiếng Việt và emoji.
- Các client chạy cùng tài liệu thử qua hợp đồng `EditorOp`/patch để kiểm tra IME, emoji, vùng chọn, undo/redo, checklist và bảng cơ bản.

### Kiểm chứng TextKit 1 trên macOS

Editor thư viện macOS dùng TextKit 1 sau khi các ca prototype đạt. Bảng dùng `NSTextTable`/`NSTextTableBlock`, ảnh dùng `NSTextAttachment` và liên kết ghi chú dùng hyperlink có nhãn văn bản trong cùng tài liệu. Liên kết vẫn là một block khi lưu và chỉnh sửa. [Kết quả tích hợp](../tasks/macos-single-canvas-editor.md)

- Dùng ghi chú thử có đoạn văn trước và sau một bảng hai cột. Đặt con trỏ và gõ tiếng Việt trong ô bảng. Xác minh thay đổi đi qua `EditorOp`/patch và mở lại vẫn đúng ô, đúng nội dung.
- Dùng chuột và Shift với phím mũi tên để chọn từ đoạn văn vào giữa một ô và từ ô ra đoạn văn bên kia bảng. Vùng chọn phải thuộc cùng `NSTextView`.
- Xóa vùng chọn xuyên bảng rồi undo một lần. Nội dung, cấu trúc bảng, định dạng và vùng chọn phải trở lại trạng thái trước thao tác.

### Hiện trạng triển khai canvas phân khúc

Bản Windows hiện dùng một vùng nhập cho mỗi nhóm đoạn văn và checklist liền nhau. Ảnh, bảng và thẻ liên kết tách các nhóm. Các ca xuyên khối trong [§2.3](#23-canvas-soạn-thảo-liền-mạch-single-canvas-editing) là tiêu chí nghiệm thu của việc chuyển Windows sang một vùng nhập trên mỗi ghi chú. [M4-W.9 trên Windows](../plans/20261129012854-editor-single-canvas-windows.md)

---

## 4. Ghi chú Khóa (Locked Notes) & Thao tác Nhanh

- **Locked Notes**:
  - Khóa từng ghi chú bằng mật khẩu khóa, có tùy chọn mở nhanh qua **Touch ID** (macOS) hoặc **Windows Hello** (Windows). Chính sách tiêu đề, tìm kiếm và đính kèm theo [spec lưu trữ](./02-data-model-and-storage.md#34-chính-sách-lưu-trữ-locked-notes).
  - Tự động khóa lại (auto-lock) khi: bấm nút Lock Now, khóa màn hình máy tính, hoặc sau N phút không hoạt động.
- **Quick Note**:
  - Phím tắt toàn cục (`Global Hotkey`) mở cửa sổ ghi chú nổi (Floating Window) từ bất kỳ ứng dụng nào để ghi nhanh.
- **Import / Export**:
  - Export ghi chú sang **Markdown (`.md` + folder ảnh)**, **HTML**, và **PDF**.
  - Import từ Markdown folder và Apple Notes (qua HTML/RTFD export hoặc parser).
