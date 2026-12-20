# Thiết kế UI/UX & Mockup cho Desktop (macOS & Windows)

Tài liệu này tổng hợp bộ mockup giao diện chuẩn và quy ước thiết kế trực quan cho hai nền tảng đang phát triển: **macOS (SwiftUI + AppKit / TextKit 2)** và **Windows (WinUI 3 / Fluent Design 2)**.

> **Tham chiếu đặc tả:**
> - [03. Đặc tả Tính năng & Rich Text Editor](../specs/002-note-editing/spec.md#hành-vi-soạn-thảo)
> - [05. Đặc tả Client Đa nền tảng & Lộ trình](../specs/007-installation-and-updates/spec.md#yêu-cầu-ứng-dụng-và-nghiệm-thu-bản-phát-hành)
> - [Kế hoạch cải thiện UI/UX desktop](../specs/001-note-library-and-search/plan.md#cải-thiện-thanh-công-cụ-và-canvas-trên-desktop)
> - [Task UX.1 · Khảo sát và thiết kế desktop](../specs/001-note-library-and-search/task-021-baseline-and-design.md)
> - [Task chỉnh giao diện Windows theo phản hồi](../specs/001-note-library-and-search/task-023-windows-notes-ui-polish.md)
> - [Task cập nhật mockup thanh tiêu đề và màu chọn trên macOS](../specs/001-note-library-and-search/task-016-macos-mockup-titlebar-selection.md)

---

## 1. Tổng quan đối chiếu hai nền tảng

Cả hai client dùng chung mô hình tài liệu, hành vi chỉnh sửa CRDT và thuật ngữ tiếng Việt, nhưng trình bày theo ngôn ngữ thiết kế native của từng hệ điều hành.

| Thành phần | macOS (SwiftUI + AppKit) | Windows (WinUI 3 / Fluent 2) |
| --- | --- | --- |
| **Vật liệu & Cửa sổ** | `NavigationSplitView` 3 cột, Vibrancy sidebar, Unified Toolbar, accent vàng ấm (`#D9A31E` / `#FFD60A`) | `MicaBackdrop`, 3 cột tách bằng `CardStrokeColorDefaultBrush`, accent hệ thống Fluent (`#0067C0` / `#60CDFF`) |
| **Cột 1 · Sidebar** | `min: 175pt`, `ideal: 220pt`. Đồng nhất tổ chức với Windows: bỏ nhóm *Thư viện* riêng, gom trực tiếp thành **Thư mục** (gồm *Tất cả ghi chú*, *Hộp thư*, *Đã xóa*, thư mục người dùng và Smart Folder) và **Tags** ngay bên dưới. Thao tác thư mục (*Thư mục mới*, *Thư mục con mới*, *Smart Folder mới*, *Đổi tên*, *Xóa*) qua menu chuột phải | `200px`. Không đặt các nút tạo/đổi tên thư mục ở đầu cột; tiêu đề **Thư mục** dùng cùng style gọn (`BodyStrongTextBlockStyle`) với **Tags**. Mọi thao tác quản lý thư mục (*Thư mục mới*, *Thư mục con mới*, *Smart Folder mới*, *Đổi tên*, *Xóa thư mục*) nằm trong menu chuột phải; *Tags* nằm ngay dưới danh sách thư mục trong cùng vùng cuộn (ẩn khi chưa có tag) |
| **Cột 2 · Note List** | `min: 225pt`, `ideal: 285pt`. Danh sách bắt đầu ngay dưới thanh tiêu đề, nhóm *Đã ghim* / thời gian, tiêu đề 1 dòng + preview 1–2 dòng. Ô tìm kiếm nằm trên thanh tiêu đề của cửa sổ | `260px`. List View một cột cố định, ô `GlobalSearch` (dùng nút xóa nội tại của `TextBox` khi có chữ) và **icon Thêm ghi chú** nằm gọn trên **cùng 1 hàng** ở đầu cột (bỏ nút `✕` riêng và hàng `+ Ghi chú` cũ), tiêu đề 1 dòng + **preview đúng 1 dòng** rút gọn bằng dấu `…` |
| **Cột 3 · Editor** | `NSTextView` TextKit 2 liền mạch (`maxWidth: 860pt`, padding ngang `24pt`), thanh trạng thái *Đã lưu* / đồng bộ ở đáy | `RichEditBox` liền mạch **tràn toàn bộ vùng Editor** (edge-to-edge, không bọc khung card thừa để tận dụng tối đa không gian), thanh công cụ **một hàng icon** (`32×32`) bên trái, `…` và `Cài đặt` ghim ở góc phải |
| **Checklist** | Checkbox tròn theo Apple Notes | Checkbox vuông bo góc theo Fluent Design |
| **Khóa ghi chú** | Mật khẩu + **Touch ID** (`LocalAuthentication`) | Mật khẩu + **Windows Hello** (`UserConsentVerifier`) |
| **Quick Note** | Cửa sổ nổi (`⌘⇧N` trong app · `⌃⌥N` toàn cục) | Cửa sổ nổi (`Win+Alt+N` toàn cục) |

---

## 2. Mockup macOS (SwiftUI + AppKit / TextKit 2)

### 2.1. Màn hình chính 3 cột — Light Mode (Cửa sổ rộng)

![macOS Notes Light Mode 3-Pane Mockup](./images/macos-main-light.svg)

**Điểm cần bám sát khi dựng UI:**
- **Sidebar đồng nhất với Windows**: Bỏ nhóm *Thư viện* riêng; chỉ giữ hai nhóm chính là **Thư mục** (gồm *Tất cả ghi chú*, *Hộp thư*, *Đã xóa*, thư mục cá nhân và Smart Folder) và **Tags** ngay bên dưới. Thao tác quản lý thư mục mở qua menu chuột phải.
- **Thanh tiêu đề** đặt ô *Tìm tất cả ghi chú* bên phải, cạnh nhóm tiện ích *Khóa*, *Đồng bộ* và *`…`*. Ô tìm kiếm vẫn hiển thị khi danh sách trống hoặc tìm kiếm không có kết quả. Nút xóa truy vấn xuất hiện trong ô khi có nội dung.
- **Thanh công cụ Canvas** đặt nút *Ghi chú mới* ở đầu nhóm lệnh ngay phía trên vùng soạn thảo, kế đến là *Định dạng (`Aa`)*, *Kiểu đoạn*, *Danh sách*, *Checklist* và *Bảng*.
- **Note List một cột** dùng nền vàng sáng `#FFE58F` với chữ tối cho ghi chú đang chọn. Hàng thư mục đang chọn dùng nền vàng nhạt `#FFF0BD`. Biểu tượng ghim và khóa đặt cạnh tiêu đề ghi chú.
- **Single-Canvas Editor**: Không viền giữa các block. Dòng đầu là kiểu **Title** đậm lớn; đoạn văn, checklist tròn, bảng 3×3 có đường lưới mảnh + đệm ô và danh sách đánh số nằm chung một vùng nhập duy nhất.

### 2.2. Màn hình chính — Dark Mode & Menu ngữ cảnh Bảng

![macOS Notes Dark Mode & Table Context Menu Mockup](./images/macos-main-dark.svg)

**Điểm cần bám sát khi dựng UI:**
- **Dark Mode**: Nền editor `#1C1C1E`, danh sách `#202022`, sidebar `#252527`, màu nhấn vàng `#FFD60A` đảm bảo độ tương phản cao cho checkbox đã chọn, `#tag` và viền ô bảng đang sửa.
- **Mục đang chọn** dùng nền vàng `#F5D66D` với chữ tối cho ghi chú và nền `#806B34` với chữ sáng cho thư mục.
- **Menu Bảng theo ngữ cảnh**: Khi con trỏ nằm trong một ô bảng hợp lệ, nút **Bảng** trên thanh công cụ mở danh sách thao tác ô (*Thêm hàng sau*, *Thêm cột sau*, *Xóa hàng*, *Xóa cột*). Khi con trỏ ở ngoài bảng, menu chỉ kích hoạt lệnh *Chèn bảng*.
- **Đóng menu trả focus**: Chọn lệnh hoặc nhấn `Esc` phải trả focus và vùng chọn đúng về ô/đoạn tương ứng trong canvas.

### 2.3. Các trạng thái quan trọng — Locked Note, Cửa sổ hẹp & Quick Note

![macOS Key States: Locked Note, Compact Window, Quick Note](./images/macos-states-light.svg)

- **Ghi chú khóa (Locked Note)**: Hiển thị tiêu đề ghi chú, gợi ý mật khẩu (nếu có) và hai thao tác *Touch ID* / *Nhập mật khẩu*. Không lộ nội dung xem trước trong danh sách.
- **Cửa sổ hẹp (~820px)** chuyển sang 2 cột (Note List + Editor). Ô *Tìm kiếm* thu gọn trên thanh tiêu đề. Nút *Ghi chú mới* và các lệnh soạn thảo chính vẫn nằm phía trên canvas.
- **Quick Note nổi**: Cửa sổ gọn nhẹ hỗ trợ ghi nhanh checklist và tag, tự đồng bộ trạng thái *Đã lưu* vào cùng kho SQLCipher.

---

## 3. Mockup Windows (WinUI 3 / Fluent Design 2)

### 3.1. Màn hình chính 3 cột — Light Mode & Menu chuột phải thư mục

![Windows 11 WinUI 3 Notes Light Mode 3-Pane Mockup](./images/windows-main-light.svg)

**Điểm cần bám sát khi dựng UI:**
- **Sidebar Mica tối giản**: Xóa các nút `+ Thư mục`, `+ Smart Folder` và `Đổi tên` ở đầu cột. Nhãn **Thư mục** dùng chung kiểu chữ và căn lề (`BodyStrongTextBlockStyle`) với **Tags** để đồng nhất thị giác và tăng diện tích hiển thị danh sách. Toàn bộ thao tác thư mục (*Thư mục mới*, *Thư mục con mới*, *Smart Folder mới*, *Đổi tên*, *Xóa thư mục*) mở qua **menu chuột phải** (`MenuFlyout`). Mục **Tags** nằm ngay dưới thư mục trong cùng `ScrollViewer` và ẩn khi chưa có tag.
- **Note List**: Ô tìm kiếm và **nút icon Thêm ghi chú** nằm gọn trên **cùng 1 hàng** ở đầu cột (bỏ nút xóa `✕` bên ngoài và bỏ hàng `+ Ghi chú` riêng; xóa truy vấn dùng nút clear tích hợp bên trong ô nhập khi có văn bản). Mỗi hàng hiển thị tiêu đề 1 dòng, biểu tượng ghim/khóa và **đúng 1 dòng preview** cắt bằng `TextTrimming="CharacterEllipsis"`.
- Chuột phải hoặc **Shift+F10** trên một hàng ghi chú mở các lệnh **Ghim/Bỏ ghim**, **Sửa tag**, **Khóa/Mở khóa/Khóa lại**, **Di chuyển**, **Xuất ghi chú** và **Xóa/Khôi phục** tùy trạng thái của hàng. [Task menu ghi chú Windows](../specs/001-note-library-and-search/task-009-windows-note-context-menu.md)
- Thanh công cụ soạn thảo có một hàng icon `32×32` với chú giải và nhãn trợ năng cho kiểu đoạn, danh sách, checklist, bảng, định dạng chữ, liên kết và hoàn tác/làm lại. **Cài đặt** nằm ở góc phải. Canvas dùng hết vùng nội dung của editor.
- Rê chuột vào ô bảng để hiện nút `…` mở các lệnh **Thêm hàng sau**, **Thêm cột sau**, **Xóa hàng** và **Xóa cột**. Các lệnh áp dụng cho ô đang trỏ. Nhấn `Esc` để đóng menu và trở về vị trí soạn thảo. Người dùng bàn phím có thể mở menu **Bảng** trên thanh công cụ theo ô đang chọn.
- Kéo đường phân cách dọc để đổi chiều rộng cột bên trái, hoặc kéo mép phải để đổi chiều rộng toàn bảng. Đường màu nhấn theo vị trí kéo. Thả chuột để lưu, `Esc` để hủy.

### 3.2. Màn hình chính — Dark Mode & Flyout Cài đặt

![Windows 11 WinUI 3 Notes Dark Mode & Settings Flyout Mockup](./images/windows-main-dark.svg)

**Điểm cần bám sát khi dựng UI:**
- **Dark Mode Fluent 2**: Sidebar Mica `#202020`, Note List `#272727`, vùng Editor tràn toàn khung `#1E1E1E` (không khung card bọc ngoài) tách nhẹ với thanh công cụ `#232323`, màu nhấn `#60CDFF`.
- Flyout **Cài đặt** chứa tùy chọn **Tự sắp checklist**, nút **Nhập ghi chú**, trạng thái đồng bộ E2EE và hai nút **Đồng bộ ngay** và **Tài khoản**.
- Chỉ báo cạnh **Cài đặt** hiển thị khi đang đồng bộ, có mục chờ hoặc có lỗi. Trạng thái tắt đồng bộ nằm trong **Cài đặt**.

### 3.3. Các trạng thái quan trọng — Windows Hello, Cửa sổ hẹp (~814px) & Quick Note

![Windows 11 Key States: Windows Hello, Compact Window, Quick Note](./images/windows-states-light.jpg)

- **Ghi chú khóa (Windows Hello)**: Màn hình khóa đặt giữa vùng editor với nút chính *Mở khóa bằng Windows Hello* và nút phụ *Nhập mật khẩu*.
- Ở cửa sổ hẹp khoảng 814 px, vùng icon định dạng cuộn ngang, **Cài đặt** cố định ở góc phải và danh sách giữ preview một dòng.
- **Quick Note nổi (`Win+Alt+N`)**: Cửa sổ nổi nhỏ gọn với checklist tương tác và nút tạo ghi chú nhanh.

---

## 4. Quy tắc Typography, Nhịp dòng & Bảng chung cho cả 2 nền tảng

1. **Phân cấp kiểu chữ**:
   - **Title** (dòng đầu ghi chú mới): cỡ lớn, đậm, khoảng cách sau đoạn tối đa `3 pt`.
   - **Body, Danh sách, Checklist**: dùng chung cỡ chữ chuẩn, `0 pt` sau đoạn, thêm tối đa `1 pt` giữa các dòng tự xuống hàng. Một đoạn trống chiếm đúng chiều cao một dòng Body.
2. **Danh sách & Checklist**:
   - Dấu đầu dòng và đánh số căn thẳng phần nội dung ở dòng xuống hàng theo điểm tab sau ký hiệu đầu dòng.
   - `Enter` nối mục mới, `Enter` trên mục trống thoát về Body, `Shift+Enter` xuống dòng phụ trong cùng mục.
3. **Bảng trong canvas**:
   - Đường lưới `1px` nhất quán, có đệm ô (`padding` ngang/dọc rõ ràng), văn bản dài tự xuống dòng, hỗ trợ gõ tiếng Việt Telex cạnh emoji.
   - Ô đang chỉnh sửa hiển thị viền nhấn rõ ràng; lệnh *Thêm hàng sau* / *Thêm cột sau* giữ nguyên dữ liệu cũ và hỗ trợ hoàn tác/làm lại (`Undo/Redo`).
