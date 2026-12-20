# 002 · Soạn thảo ghi chú

Nhập văn bản, định dạng, chọn nội dung, sửa bảng, checklist và danh sách trong một vùng soạn thảo.

[Danh mục](../README.md) · [Kế hoạch](plan.md) · [Tiêu chí nghiệm thu](#tiêu-chí-nghiệm-thu)

## Tiêu chí bổ sung

Áp dụng cho Windows và macOS trên cùng bộ dữ liệu. Các mốc thời gian là mục tiêu đo thử, chưa phải cam kết phát hành. Xem [kế hoạch và cách kiểm tra](plan.md#kế-hoạch-bổ-sung).

### AC-43 — Phản hồi khi gõ và lưu

**AC-43 — Cho trước** ghi chú đang soạn bằng Telex. **Khi** nhận sửa đổi từ xa hoặc lưu chậm, **thì** ký tự hiện ngay, vùng chọn và chuỗi đang gõ được giữ. Chỉ báo đã lưu sau khi có thể mở lại đúng nội dung.

[Thiết kế liên quan](../../architecture/editor.md#đo-và-cập-nhật-gia-tăng)

### AC-44 — Giảm dữ liệu qua FFI

**AC-44 — Cho trước** cùng chuỗi chỉnh sửa trên hai desktop. **Khi** gõ, chọn và hoàn tác, **thì** nội dung, vùng chọn và xác nhận lưu khớp bản tham chiếu, lượng dữ liệu trao đổi khi sửa nhỏ giảm.

[Thiết kế liên quan](../../architecture/rust-ffi.md#chi-phí-ffi)

Đối chiếu [thư viện](../001-note-library-and-search/spec.md), [ảnh và liên kết](../003-attachments-links-and-import-export/spec.md) và [kiến trúc editor](../../architecture/editor.md).

## Hành vi soạn thảo

### Hành vi tham chiếu và nghiệm thu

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

### Tính năng Soạn thảo (Editor Capabilities)

#### Kiểu chữ & Block Styles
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

#### Canvas soạn thảo liền mạch (Single-Canvas Editing)

Mỗi ghi chú có **một canvas và một vùng nhập văn bản duy nhất**. Vùng nhập quản lý một con trỏ, một vùng chọn và một phiên nhập liệu cho toàn bộ ghi chú. Yêu cầu này áp dụng cho mọi client.

- **Không viền input**: đoạn văn, checklist và tiêu đề nằm trong cùng canvas; không hiển thị khung hay đường viền cho từng block; đoạn trống chiếm đúng một dòng; khoảng cách giữa các đoạn chỉ là giãn dòng.
- **Nhịp dòng trên mọi nền tảng** dùng chiều cao tự nhiên của font, thêm tối đa 1 pt giữa các dòng tự xuống hàng và 0 pt sau đoạn Body, mục danh sách và mục checklist. Một đoạn trống chiếm đúng một dòng Body. Title và các cấp Heading phân biệt bằng cỡ chữ và độ đậm, với khoảng cách sau đoạn tối đa 3 pt. Mỗi client quy đổi các giá trị `pt` sang đơn vị bố cục tương ứng của nền tảng và giữ nguyên định dạng đã lưu, số thứ tự, cấp thụt lề và vị trí con trỏ.
- **Tiêu đề**: dòng đầu áp kiểu Title trong cùng canvas (không phải ô tiêu đề riêng). Enter tại dòng tiêu đề tạo đoạn Body kế tiếp trong cùng canvas.
- **Con trỏ và vùng chọn xuyên suốt** di chuyển bằng chuột hoặc bàn phím từ đầu đến cuối ghi chú. Kéo chọn hoặc dùng Shift với phím mũi tên để mở rộng vùng chọn qua nhiều đoạn và khối. Định dạng áp vào các phần văn bản trong vùng chọn. Xóa hoặc gõ đè vùng chọn là một thao tác chỉnh sửa, và undo khôi phục nội dung, định dạng và vùng chọn.
- **Checklist trong canvas**: mỗi mục checklist là một dòng trong canvas với checkbox bấm được; Enter tạo mục tiếp theo, Shift+Enter xuống dòng trong cùng mục, Tab/Shift+Tab đổi cấp.
- **Khối nhúng trong dòng chảy** — Ảnh và thẻ liên kết có vị trí trong cùng tài liệu và được chọn hoặc xóa như một khối. Nội dung từng ô bảng thuộc cùng vùng nhập và vùng chọn. Có thể di chuyển con trỏ hoặc mở rộng vùng chọn từ văn bản bên ngoài vào ô bảng và từ ô bảng ra văn bản mà không chuyển sang một vùng nhập khác.

[Kiến trúc editor và hợp đồng với Rust](../../architecture/editor.md)

### Kiểm thử editor

#### Hợp đồng và nghiệm thu chung

- Các client chạy cùng tài liệu thử qua hợp đồng `EditorOp`/patch để kiểm tra IME, emoji, vùng chọn, undo/redo, checklist và bảng cơ bản.

#### Kiểm chứng TextKit 2 trên macOS

- Dùng ghi chú thử có đoạn văn trước và sau một bảng hai cột. Đặt con trỏ và gõ tiếng Việt trong ô bảng. Xác minh thay đổi đi qua `EditorOp`/patch và mở lại vẫn đúng ô, đúng nội dung.
- Dùng chuột và Shift với phím mũi tên để chọn từ đoạn văn vào giữa một ô và từ ô ra đoạn văn bên kia bảng. Vùng chọn phải thuộc cùng `NSTextView`.
- Xóa vùng chọn xuyên bảng rồi undo một lần. Nội dung, cấu trúc bảng, định dạng và vùng chọn phải trở lại trạng thái trước thao tác.

## Tiêu chí nghiệm thu

Mỗi mã áp dụng cho toàn bộ điều kiện nghiệm thu của task tương ứng.

[Nhập liệu và phản hồi khi gõ](#nhập-liệu-và-phản-hồi-khi-gõ) · [Vùng chọn và canvas](#vùng-chọn-và-canvas) · [Định dạng và chỉnh sửa văn bản](#định-dạng-và-chỉnh-sửa-văn-bản) · [Danh sách và checklist](#danh-sách-và-checklist) · [Bảng](#bảng)

### Nhập liệu và phản hồi khi gõ
- **AC-01** — [M0.1 · Chuẩn bị tài liệu và ca thử chung](task-001-shared-fixtures.md#tiêu-chí-nghiệm-thu)
- **AC-02** — [M0.2 · Xây hợp đồng editor Rust và FFI](task-002-rust-editor-ffi.md#tiêu-chí-nghiệm-thu)
- **AC-03** — [M0.3 · Dựng prototype editor macOS](task-003-macos-editor-prototype.md#tiêu-chí-nghiệm-thu)
- **AC-04** — [M0.4 · Dựng prototype editor Windows](task-004-windows-editor-prototype.md#tiêu-chí-nghiệm-thu)
- **AC-05** — [M0.5 · Đo chi phí commit SQLite](task-005-sqlite-commit-benchmark.md#tiêu-chí-nghiệm-thu)
- **AC-06** — [M0.6 · Nghiệm thu M0 và chốt lựa chọn](task-006-editor-prototype-acceptance.md#tiêu-chí-nghiệm-thu)

### Vùng chọn và canvas
- **AC-07** — [M4.W.9.1 · Projection canvas và ánh xạ TOM ↔ block](task-007-canvas-projection-mapping.md#tiêu-chí-nghiệm-thu)
- **AC-08** — [M4.W.9.3 · Chỉnh sửa xuyên khối và chuyển vùng](task-008-canvas-cross-block-editing.md#tiêu-chí-nghiệm-thu)
- **AC-09** — [M4.W.9.4 · Nghiệm thu canvas và cập nhật nợ](task-009-canvas-acceptance.md#tiêu-chí-nghiệm-thu)
- **AC-10** — [M4-W.10.2 · Kiểm chứng bộ máy Rich Edit native](task-010-rich-edit-prototype.md#tiêu-chí-nghiệm-thu)
- **AC-11** — [M4-W.10.3 · Tích hợp một canvas vào editor thư viện](task-011-single-canvas-integration.md#tiêu-chí-nghiệm-thu)
- **AC-12** — [M4-W.10.5 · Nghiệm thu danh sách và canvas Windows](task-012-windows-acceptance.md#tiêu-chí-nghiệm-thu)
- **AC-13** — [MAC.TK1.1 — Prototype macOS một vùng nhập TextKit 1](task-013-macos-textkit1-single-canvas-prototype.md#tiêu-chí-nghiệm-thu)
- **AC-14** — [MAC.TK1.2 — Tích hợp canvas chính trên macOS](task-014-macos-single-canvas-editor.md#tiêu-chí-nghiệm-thu)
- **AC-15** — [MAC.TK1.3 — Telex, VoiceOver và ghi chú dài](task-015-macos-single-canvas-acceptance.md#tiêu-chí-nghiệm-thu)
- **AC-16** — [MAC.TK2.1 — Đo baseline và phát hiện chuyển chế độ](task-016-macos-textkit2-baseline.md#tiêu-chí-nghiệm-thu)
- **AC-17** — [MAC.TK2.3 — Tích hợp canvas TextKit 2 vào editor thư viện](task-017-macos-textkit2-production-canvas.md#tiêu-chí-nghiệm-thu)
- **AC-18** — [MAC.TK2.4 — Nghiệm thu hành vi, trợ năng và hiệu năng](task-018-macos-textkit2-acceptance.md#tiêu-chí-nghiệm-thu)
- **AC-19** — [MAC.TK2.5 — Chuyển mặc định và cập nhật tài liệu](task-019-macos-textkit2-cutover.md#tiêu-chí-nghiệm-thu)

### Định dạng và chỉnh sửa văn bản
- **AC-20** — [M4-W.10.4 · Chuẩn hóa nhịp dòng trong canvas](task-020-editor-line-spacing.md#tiêu-chí-nghiệm-thu)
- **AC-21** — [Windows — Lưu thao tác xóa dòng trống](task-021-windows-blank-line-deletion.md)
- **AC-22** — [Cân lề văn bản trên canvas Windows](task-022-windows-canvas-text-margins.md#tiêu-chí-nghiệm-thu)
- **AC-23** — [TD-043 — Xóa dấu xuống đoạn trên Windows](task-023-windows-paragraph-boundary-deletion.md)
- **AC-24** — [UX.3 · Thanh công cụ soạn thảo](task-024-editor-and-toolbar.md#tiêu-chí-nghiệm-thu)
- **AC-25** — [M2.3 · Editor rich text trên WinUI](task-025-windows-editor.md#tiêu-chí-nghiệm-thu)

### Danh sách và checklist
- **AC-26** — [M4.W.9.2 · Checklist trong canvas](task-026-canvas-checklists.md#tiêu-chí-nghiệm-thu)
- **AC-27** — [Sửa thao tác bấm checkbox trong Canvas Windows](task-027-windows-canvas-checkbox-click.md#tiêu-chí-nghiệm-thu)
- **AC-28** — [Windows — Xóa mục danh sách trống](task-028-windows-empty-list-deletion.md)
- **AC-29** — [UX.4 · Title, checklist và danh sách trong canvas](task-029-title-checklist-and-lists.md#tiêu-chí-nghiệm-thu)
- **AC-30** — [Con trỏ trong lề checklist Windows](task-030-windows-canvas-checkbox-caret.md#tiêu-chí-nghiệm-thu)
- **AC-31** — [Checkbox Canvas theo thiết kế Windows](task-031-windows-canvas-checkbox-style.md#tiêu-chí-nghiệm-thu)
- **AC-32** — [Icon Checklist trên toolbar Windows](task-032-windows-checklist-toolbar-icon.md#tiêu-chí-nghiệm-thu)
- **AC-33** — [Con trỏ trong lề danh sách Windows](task-033-windows-list-caret.md#tiêu-chí-nghiệm-thu)
- **AC-34** — [M1.5 · Editor TextKit 2 và checklist](task-034-macos-rich-text-and-checklists.md#tiêu-chí-nghiệm-thu)

### Bảng
- **AC-35** — [WinUI · Chọn toàn bộ ghi chú có bảng](task-035-windows-select-all-with-table.md#tiêu-chí-nghiệm-thu)
- **AC-36** — [MAC.TK2.2 — Kiểm chứng bảng chỉnh sửa được trong một vùng nhập](task-036-macos-textkit2-editable-tables.md#tiêu-chí-nghiệm-thu)
- **AC-37** — [macOS · Menu ô bảng và kéo chỉnh cột](task-037-macos-table-hover-and-resize.md#tiêu-chí-nghiệm-thu)
- **AC-38** — [UX.2 · Bảng trong canvas và thêm hàng, cột](task-038-canvas-tables.md#tiêu-chí-nghiệm-thu)
- **AC-39** — [Hiển thị ô bảng trong ghi chú Windows](task-039-windows-canvas-table-cell-appearance.md#tiêu-chí-nghiệm-thu)
- **AC-40** — [Menu hàng và cột trên canvas Windows](task-040-windows-canvas-table-hover-menu.md#tiêu-chí-nghiệm-thu)
- **AC-41** — [Kéo đổi chiều rộng bảng trên canvas Windows](task-041-windows-canvas-table-resize.md#tiêu-chí-nghiệm-thu)
- **AC-42** — [Icon Bảng trên toolbar Windows](task-042-windows-table-toolbar-icon.md#tiêu-chí-nghiệm-thu)
