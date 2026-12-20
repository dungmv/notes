# 002 · Kế hoạch soạn thảo ghi chú

[Đặc tả](spec.md) · [Danh mục](../README.md)

## Kế hoạch bổ sung

Ngày 20/12/2026 · **Chưa bắt đầu** · 0/2 task mới của nhóm. [Tiêu chí bổ sung](spec.md#tiêu-chí-bổ-sung) · [Thứ tự chung](../006-device-sync/plan.md#thứ-tự-triển-khai).

Số đo M2 chưa đại diện cho editor hiện tại. Đo lại trên hai client trước khi thay đường lưu và adapter. Ghi phiên bản, thiết bị, dữ liệu, lệnh, kết quả trước và sau trong từng task.

| Task | AC | Trạng thái | Bằng chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- | --- |
| P1 · [002/43 · Phản hồi khi gõ và lưu](task-043-incremental-editor.md) | [AC-43](spec.md#ac-43--phản-hồi-khi-gõ-và-lưu) | Chưa bắt đầu | Chưa chạy | Chạy 100 lần trên ghi chú 1 KiB và 130.000 byte, kèm checklist, bảng, emoji |
| P2 · [002/44 · Giảm dữ liệu qua FFI](task-044-ffi-patches.md) | [AC-44](spec.md#ac-44--giảm-dữ-liệu-qua-ffi) | Chưa bắt đầu | Chưa chạy | Chạy lại bộ AC-43 qua C ABI và UniFFI, kể cả emoji, dấu tổ hợp và revision cũ |

Nhập văn bản, định dạng, chọn nội dung, sửa bảng, checklist và danh sách trong một vùng soạn thảo. Kiểm tra thao tác nhập, vùng chọn và hoàn tác trên cùng bộ dữ liệu.

## Task theo tính năng

Đối chiếu từng mã với [tiêu chí nghiệm thu](spec.md#tiêu-chí-nghiệm-thu). Phạm vi, phụ thuộc, cách kiểm tra và kết quả nằm trong từng task.

[Nhập liệu và phản hồi khi gõ](#nhập-liệu-và-phản-hồi-khi-gõ) · [Vùng chọn và canvas](#vùng-chọn-và-canvas) · [Định dạng và chỉnh sửa văn bản](#định-dạng-và-chỉnh-sửa-văn-bản) · [Danh sách và checklist](#danh-sách-và-checklist) · [Bảng](#bảng)

### Nhập liệu và phản hồi khi gõ
- AC-01 · [M0.1 · Chuẩn bị tài liệu và ca thử chung](task-001-shared-fixtures.md)
- AC-02 · [M0.2 · Xây hợp đồng editor Rust và FFI](task-002-rust-editor-ffi.md)
- AC-03 · [M0.3 · Dựng prototype editor macOS](task-003-macos-editor-prototype.md)
- AC-04 · [M0.4 · Dựng prototype editor Windows](task-004-windows-editor-prototype.md)
- AC-05 · [M0.5 · Đo chi phí commit SQLite](task-005-sqlite-commit-benchmark.md)
- AC-06 · [M0.6 · Nghiệm thu M0 và chốt lựa chọn](task-006-editor-prototype-acceptance.md)

### Vùng chọn và canvas
- AC-07 · [M4.W.9.1 · Projection canvas và ánh xạ TOM ↔ block](task-007-canvas-projection-mapping.md)
- AC-08 · [M4.W.9.3 · Chỉnh sửa xuyên khối và chuyển vùng](task-008-canvas-cross-block-editing.md)
- AC-09 · [M4.W.9.4 · Nghiệm thu canvas và cập nhật nợ](task-009-canvas-acceptance.md)
- AC-10 · [M4-W.10.2 · Kiểm chứng bộ máy Rich Edit native](task-010-rich-edit-prototype.md)
- AC-11 · [M4-W.10.3 · Tích hợp một canvas vào editor thư viện](task-011-single-canvas-integration.md)
- AC-12 · [M4-W.10.5 · Nghiệm thu danh sách và canvas Windows](task-012-windows-acceptance.md)
- AC-13 · [MAC.TK1.1 — Prototype macOS một vùng nhập TextKit 1](task-013-macos-textkit1-single-canvas-prototype.md)
- AC-14 · [MAC.TK1.2 — Tích hợp canvas chính trên macOS](task-014-macos-single-canvas-editor.md)
- AC-15 · [MAC.TK1.3 — Telex, VoiceOver và ghi chú dài](task-015-macos-single-canvas-acceptance.md)
- AC-16 · [MAC.TK2.1 — Đo baseline và phát hiện chuyển chế độ](task-016-macos-textkit2-baseline.md)
- AC-17 · [MAC.TK2.3 — Tích hợp canvas TextKit 2 vào editor thư viện](task-017-macos-textkit2-production-canvas.md)
- AC-18 · [MAC.TK2.4 — Nghiệm thu hành vi, trợ năng và hiệu năng](task-018-macos-textkit2-acceptance.md)
- AC-19 · [MAC.TK2.5 — Chuyển mặc định và cập nhật tài liệu](task-019-macos-textkit2-cutover.md)

### Định dạng và chỉnh sửa văn bản
- AC-20 · [M4-W.10.4 · Chuẩn hóa nhịp dòng trong canvas](task-020-editor-line-spacing.md)
- AC-21 · [Windows — Lưu thao tác xóa dòng trống](task-021-windows-blank-line-deletion.md)
- AC-22 · [Cân lề văn bản trên canvas Windows](task-022-windows-canvas-text-margins.md)
- AC-23 · [TD-043 — Xóa dấu xuống đoạn trên Windows](task-023-windows-paragraph-boundary-deletion.md)
- AC-24 · [UX.3 · Thanh công cụ soạn thảo](task-024-editor-and-toolbar.md)
- AC-25 · [M2.3 · Editor rich text trên WinUI](task-025-windows-editor.md)

### Danh sách và checklist
- AC-26 · [M4.W.9.2 · Checklist trong canvas](task-026-canvas-checklists.md)
- AC-27 · [Sửa thao tác bấm checkbox trong Canvas Windows](task-027-windows-canvas-checkbox-click.md)
- AC-28 · [Windows — Xóa mục danh sách trống](task-028-windows-empty-list-deletion.md)
- AC-29 · [UX.4 · Title, checklist và danh sách trong canvas](task-029-title-checklist-and-lists.md)
- AC-30 · [Con trỏ trong lề checklist Windows](task-030-windows-canvas-checkbox-caret.md)
- AC-31 · [Checkbox Canvas theo thiết kế Windows](task-031-windows-canvas-checkbox-style.md)
- AC-32 · [Icon Checklist trên toolbar Windows](task-032-windows-checklist-toolbar-icon.md)
- AC-33 · [Con trỏ trong lề danh sách Windows](task-033-windows-list-caret.md)
- AC-34 · [M1.5 · Editor TextKit 2 và checklist](task-034-macos-rich-text-and-checklists.md)

### Bảng
- AC-35 · [WinUI · Chọn toàn bộ ghi chú có bảng](task-035-windows-select-all-with-table.md)
- AC-36 · [MAC.TK2.2 — Kiểm chứng bảng chỉnh sửa được trong một vùng nhập](task-036-macos-textkit2-editable-tables.md)
- AC-37 · [macOS · Menu ô bảng và kéo chỉnh cột](task-037-macos-table-hover-and-resize.md)
- AC-38 · [UX.2 · Bảng trong canvas và thêm hàng, cột](task-038-canvas-tables.md)
- AC-39 · [Hiển thị ô bảng trong ghi chú Windows](task-039-windows-canvas-table-cell-appearance.md)
- AC-40 · [Menu hàng và cột trên canvas Windows](task-040-windows-canvas-table-hover-menu.md)
- AC-41 · [Kéo đổi chiều rộng bảng trên canvas Windows](task-041-windows-canvas-table-resize.md)
- AC-42 · [Icon Bảng trên toolbar Windows](task-042-windows-table-toolbar-icon.md)

## Lịch sử triển khai

Các mốc trước đây có thể bao gồm nhiều tính năng. Trạng thái và kết quả dưới đây được ghi nhận tại thời điểm thực hiện.

## M0 · Prototype editor và FFI

Mục tiêu là chọn được adapter soạn thảo cho macOS và Windows, xác nhận cả hai dùng chung hợp đồng Rust và chọn cách gom batch dựa trên số đo commit. M0 dùng tài liệu mẫu và một đường ghi SQLite tối thiểu để đo. Luồng quản lý ghi chú, tìm kiếm, đính kèm, đồng bộ và mã hóa thuộc các mốc sau. [Roadmap M0](../../roadmap.md#m0--kiểm-chứng-editor-và-ffi)

### Các đầu việc

| ID | Phụ thuộc | Công việc | Đầu ra kiểm chứng được |
| --- | --- | --- | --- |
| [M0.1](task-001-shared-fixtures.md) | — | Chuẩn bị tài liệu và ca thử chung | Fixture dùng chung có đoạn tiếng Việt, emoji ghép, định dạng inline, checklist nhiều cấp và bảng đơn giản. Có thao tác mẫu, trạng thái tài liệu mong đợi và hướng dẫn chạy ca IME bằng bàn phím. Xác định môi trường chạy macOS và Windows. |
| [M0.2](task-002-rust-editor-ffi.md) | M0.1 | Xây hợp đồng editor Rust và FFI | Dùng một phần mô hình CRDT đủ cho fixture. Mở tài liệu, áp batch thao tác và trả patch tăng dần theo block. Hợp đồng xác định đơn vị offset, revision và thứ tự cập nhật. Test Rust kiểm tra round-trip, range không hợp lệ và patch trên fixture. Duy trì API phiên bản đang dùng. |
| [M0.3](task-003-macos-editor-prototype.md) | M0.2 | Dựng prototype macOS | Bọc `NSTextView` qua SwiftUI, gọi Rust qua UniFFI, áp patch gia tăng và xác minh các luồng thử chạy bằng TextKit 2. Ghi kết quả theo fixture và đo độ trễ adapter. |
| [M0.4](task-004-windows-editor-prototype.md) | M0.2 | Dựng prototype Windows | Nối WinUI 3 `RichEditBox` với cùng hợp đồng Rust. Thử UniFFI C# trước và kiểm tra khả năng dùng C ABI nếu binding không đáp ứng. Nếu `RichEditBox` hụt ca bắt buộc, thử WebView2 cục bộ trên các ca đó và đo lại. Có bằng chứng chạy trên Windows cho adapter được chọn. |
| [M0.5](task-005-sqlite-commit-benchmark.md) | M0.2 | Đo chi phí transaction và batch | Dùng SQLite file cục bộ với WAL và `synchronous=FULL`. So sánh ghi từng thao tác với batch trong khoảng ngắn trên cùng chuỗi thao tác. Đo từ lúc thao tác đến xác nhận sau commit và kiểm tra flush, thứ tự, lỗi ghi và retry. |
| [M0.6](task-006-editor-prototype-acceptance.md) | M0.3, M0.4, M0.5 | Nghiệm thu và chốt lựa chọn | Công bố kết quả từng ca trên từng OS, số đo, adapter và binding đã chọn, chính sách batch, giới hạn còn lại và ảnh hưởng đến M1/M2. |

M0.3–M0.5 có thể tiến hành độc lập sau khi hợp đồng dùng chung đã ổn định. M0.4 cần môi trường Windows có thể chạy WinUI 3 và xác minh IME. Nếu môi trường đó chưa sẵn sàng, hoàn thành các đầu việc độc lập và ghi rõ ca Windows còn chờ xác minh.

### Bộ ca nghiệm thu

| Ca | Kết quả cần quan sát trên cả hai nền tảng |
| --- | --- |
| Nhập tiếng Việt và áp patch | Gõ tiếng Việt bằng IME, kiểm tra chuỗi đang ghép và thao tác commit/hủy. Patch ở block khác giữ composition và vùng chọn hiện tại. Khi patch đụng vùng đang ghép, ghi lại cách adapter xử lý và kiểm tra nội dung cuối. |
| Unicode và vùng chọn | Chèn, xóa và thay thế cạnh emoji ghép và ký tự có dấu. Kiểm tra ánh xạ UTF-16 sang vị trí Rust/CRDT và chiều ngược lại. Range ngoài biên hoặc cắt cặp surrogate trả lỗi rõ ràng. |
| Undo/redo và patch | Undo/redo cập nhật nhất quán cả editor và tài liệu Rust. Patch từ core cập nhật đúng block, giữ vùng chọn theo thao tác và tránh phát lại patch thành thao tác nhập mới. |
| Checklist | Return tạo mục mới, Shift+Return xuống dòng cùng mục, Tab/Shift+Tab đổi cấp. Bật/tắt mục cập nhật trạng thái trong Rust và giữ cấu trúc danh sách khi áp patch. |
| Bảng cơ bản | Render bảng từ fixture, sửa nội dung một ô và áp patch ở một ô khác. Hàng, cột và dữ liệu các ô còn lại giữ nguyên. |
| Commit và retry | Xác nhận lưu đến sau commit. Dừng tiến trình sau xác nhận rồi đọc lại tài liệu mẫu. Lỗi ghi để lại trạng thái đã commit trước đó và batch còn chờ có thể thử lại theo thứ tự. |

### Đo lường và điều kiện đóng M0

- Dùng cùng phiên bản fixture và chuỗi thao tác để đo độ trễ từ thao tác đến khi editor phản hồi, thời gian áp patch và thời gian đến lúc nhận xác nhận commit. Ghi số lượt chạy, p50, p95, cấu hình máy, hệ điều hành, adapter, binding và kích thước batch. So sánh các phương án trên cùng máy.
- Lưu cách tái hiện, kết quả Đạt/Không đạt/Chưa chạy và bằng chứng cho từng ca. Các ca bắt buộc cần đạt trên cả hai nền tảng trước khi chốt M0. Kết quả build và test Rust không thay thế phép thử native.
- Ghi quyết định adapter, binding và batch kèm kết quả đo trong tài liệu nghiệm thu. Cập nhật [sổ nợ kỹ thuật](../../technical-debt.md) với các giới hạn, đánh đổi và phép thử còn thiếu. Chỉ chuyển `TD-001` sang `Resolved` sau khi có đủ kết quả Windows và số đo batch.

Tham chiếu [kiến trúc FFI](../../architecture/rust-ffi.md#01-kiến-trúc-hệ-thống--ffi-bridge), [hợp đồng lưu trữ](../../architecture/storage.md#02-mô-hình-dữ-liệu--lưu-trữ), [đặc tả editor](spec.md#hành-vi-soạn-thảo) và [nghiệm thu client](../007-installation-and-updates/spec.md#yêu-cầu-ứng-dụng-và-nghiệm-thu-bản-phát-hành).

[Fixture và hướng dẫn tái hiện](../../../fixtures/m0/README.md) · [Kết quả nghiệm thu đang mở](m0-editor-prototype-results.md)

## Editor canvas liền mạch — Windows (M4-W.9)

**Cập nhật 01/12/2026** — Các kết quả bên dưới là baseline của canvas phân khúc. [M4-W.10](#windows--danh-sách-ghi-chú-và-canvas-theo-đặc-tả-mới) tiếp tục các ca xuyên khối và nghiệm thu còn mở theo spec mới, với một vùng nhập cho cả ghi chú.

### Mục tiêu

Editor WinUI hiện dựng một `RichEditBox` cho từng block — mỗi đoạn, mỗi mục checklist, mỗi ô bảng là một ô nhập rời trong `StackPanel` ([`MainPage.xaml.cs`](../../../clients/windows/Notes/MainPage.xaml.cs)). Một ghi chú vì thế hiển thị thành nhiều ô nhập có viền và khoảng cách: không chọn/xóa/định dạng được xuyên đoạn, con trỏ và IME chịu ranh giới control — khác hẳn chuẩn Apple Notes. Kế hoạch này chuyển lớp projection sang **canvas liền mạch** theo [spec editor §2.3](spec.md#canvas-soạn-thảo-liền-mạch-single-canvas-editing): chuỗi đoạn và checklist nằm trong một `RichEditBox` duy nhất, bảng/ảnh/thẻ liên kết là block nhúng tách run, không viền input, chọn và định dạng xuyên đoạn.

[Spec editor §2.3](spec.md#canvas-soạn-thảo-liền-mạch-single-canvas-editing) · [Hiện trạng triển khai canvas phân khúc](../../architecture/editor.md#hiện-trạng-triển-khai-canvas-phân-khúc) · [Kế hoạch M4](../007-installation-and-updates/plan.md#m4--desktop-10--phần-windows)

### Điểm xuất phát và phụ thuộc

- **Từ M4 Windows**: W.1–W.7 đã thực thi (Locked Notes, bảng/tag/Smart Folders, import/export, MSIX, backup backend); M4-W.8 còn và phải chờ canvas đạt trước khi lập biên bản Desktop 1.0.
- **Không đổi hợp đồng dữ liệu**: giữ nguyên mô hình block và hợp đồng thao tác CRDT (`replace`, `split_paragraph`, `split_checklist`, `merge_previous`, `indent`, `toggle`, `paragraph_style`). Chỉ thay lớp projection trong `MainPage` — `views`/`Field` per-block thành projection canvas; `notes-crdt`, `notes-ffi` và `OfflineSession` không đổi, chỉ bổ sung helper ánh xạ offset nếu cần.
- **Nợ liên quan trực tiếp**: `TD-009` (staging toàn tài liệu, control riêng từng block), `TD-011` (UniKey không phát composition), `TD-013` (liên kết block tại caret, thứ tự checklist trình bày), `TD-020` (nợ UX "một ghi chú nhiều ô nhập" — mục tiêu chính của kế hoạch này).
- **Prototype M0**: chế độ `--m0-replay`, fixture replay và phím patch F6/F7/F8 dùng chung projection phải tiếp tục chạy PASS sau khi đổi.

[Sổ nợ kỹ thuật](../../technical-debt.md)

### Trình tự triển khai

| Task | Kết quả | Phụ thuộc chính |
| --- | --- | --- |
| [M4-W.9.1 · Projection canvas và ánh xạ TOM ↔ block](task-007-canvas-projection-mapping.md) | Một `RichEditBox` không viền cho chuỗi paragraph liên tiếp; style đoạn trong TOM; Enter/Shift+Enter/Backspace; ánh xạ offset tiếng Việt/emoji; fixture replay vẫn PASS | Editor M2.3 |
| [M4-W.9.2 · Checklist trong canvas](task-026-canvas-checklists.md) | Checkbox glyph bấm được trong canvas, `[] ` tạo nhanh, Tab/Shift+Tab, Enter/Shift+Enter, tự sắp khi bật | M4-W.9.1 |
| [M4-W.9.3 · Chỉnh sửa xuyên khối và chuyển vùng](task-008-canvas-cross-block-editing.md) | Chọn/xóa/định dạng nhiều đoạn, con trỏ đi qua bảng/ảnh/thẻ liên kết, reload sau sync giữ vùng chọn | M4-W.9.1 |
| [M4-W.9.4 · Nghiệm thu canvas và cập nhật nợ](task-009-canvas-acceptance.md) | Toàn bộ ca editor đạt lại (IME, hiệu năng, fixture), sổ nợ cập nhật, ghép biên bản M4-W.8 | M4-W.9.1 – W.9.3 |

W.9.2 và W.9.3 chạy song song được sau khi W.9.1 ổn; W.9.4 ghép kết quả vào biên bản nghiệm thu [M4-W.8](../007-installation-and-updates/task-007-desktop-acceptance.md).

### Trạng thái và tiến độ

Cập nhật 2026-11-29 · **Gần đóng** · 12/12 ca M2 suite, offline 6/6, M4 dev 6/6 và fixture replay M0 đều PASS trên canvas; còn lượt UniKey/IME chính thức và chuyển vùng mũi tên qua block nhúng (W.9.3/W.9.4).

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| [M4-W.9.1](task-007-canvas-projection-mapping.md) | Hoàn thành | Canvas run + diff engine TOM↔block: fixture replay M0 PASS, offline `--verify-m1` 6/6, M4 dev `--verify-m4` 6/6, M2 suite 12/12 (kể cả tài liệu 130KB thành ~2000 block) | — |
| [M4-W.9.2](task-026-canvas-checklists.md) | Hoàn thành (mã) | Checkbox glyph bấm được, `[] `, Tab/indent, tự sắp đạt qua offline harness | IME tiếng Việt trên dòng checklist, lượt UniKey |
| [M4-W.9.3](task-008-canvas-cross-block-editing.md) | Đang thực hiện | Định dạng xuyên đoạn, xóa nhiều đoạn, reload giữ selection, chuyển vùng Backspace/Delete qua prefix đã làm | Phím mũi tên qua ranh giới bảng/ảnh/thẻ liên kết |
| [M4-W.9.4](task-009-canvas-acceptance.md) | Đang thực hiện | M2 suite 12/12 PASS trên bản self-contained (đo 40 mẫu: ack p50 36ms/p95 40ms, projection p50 61ms/p95 114ms trên 130KB) | UniKey, đo hiệu năng chính thức, biên bản M4-W.8 |

Vướng mắc đã xử lý khi triển khai: (1) `ProjectCanvas` dùng nhầm `expected[Start..End]` thay vì `change.Text` khi ghi diff vào TOM — mọi phép chiếu từ core về canvas mất văn bản (fixture replay phát hiện); (2) chuỗi split của diff engine bị "kéo nội dung" vì `split_content` trả phần sau offset — split chuỗi phải đứng ở đuôi nội dung (paste 130KB phát hiện); (3) fixture `prepare-v1` không gỡ bảng/cột mà migration v2-v6 tạo (sync_config, note_tags, lock_metadata...) khiến migration trên client lỗi "already exists"/"duplicate column" — lỗi tiền tồn từ M4-W.1, đã sửa fixture downgrade; (4) cơ chế chèn lỗi M2 chuyển từ trigger SQLite (mất khi kho mã hóa) sang marker file mà `Commit` (DEBUG) kiểm tra; (5) bổ sung `--m0-verify` chạy fixture replay tự động.

### Điều kiện đóng kế hoạch

- Một ghi chú văn bản + checklist hiển thị như một bề mặt liên tục: không khung nhập rời, không viền, giãn dòng đều — đối chiếu hành vi tham chiếu [§2.3](spec.md#canvas-soạn-thảo-liền-mạch-single-canvas-editing).
- Chọn/xóa/định dạng xuyên đoạn và chuyển vùng qua block nhúng đạt ca W.9.3; Enter/Backspace/checklist đạt ca [§0](spec.md#hành-vi-tham-chiếu-và-nghiệm-thu) và [§2.3](spec.md#canvas-soạn-thảo-liền-mạch-single-canvas-editing).
- IME: Vietnamese Telex tích hợp và UniKey phiên bản đã xác chứng (`TD-011`) commit/hủy đúng trên canvas; emoji biên đoạn không lệch offset; fixture replay M0 và telemetry prototype vẫn PASS.
- Độ trễ gõ và patch không tệ hơn baseline M2 trên tài liệu dài; kết quả ghi vào `TD-009`.
- Sổ nợ `TD-009`, `TD-011`, `TD-013`, `TD-020` cập nhật trạng thái; kết quả ghép vào biên bản [M4-W.8](../007-installation-and-updates/task-007-desktop-acceptance.md) trước khi chốt Desktop 1.0 phần Windows.

### Sửa thao tác bấm checkbox

[Kiểm chứng thao tác tick và bỏ tick trên WinUI](task-027-windows-canvas-checkbox-click.md).

## Windows · Danh sách ghi chú và canvas theo đặc tả mới

### Mục tiêu và phạm vi

Cập nhật ứng dụng WinUI 3 theo [spec editor §0–3](spec.md#hành-vi-soạn-thảo) và [spec Windows §2](../007-installation-and-updates/spec.md#windows-client-winui-3--windows-app-sdk). Cột ghi chú chỉ dùng List View. Editor thư viện dùng một tài liệu Rich Edit với một vùng nhập cho toàn bộ ghi chú, kể cả nội dung từng ô bảng, và đáp ứng nhịp dòng mới. Rust tiếp tục quản lý mô hình block, `EditorOp`/patch và lưu trữ. Các luồng Windows hiện có được kiểm tra lại trên bản cài.

### Đầu vào

- Đối chiếu spec từ bản canvas Windows M4-W.9 (`6478659`) đến `f64b932`. `4310d17` đưa vào List View duy nhất và nhịp dòng chung. `6883847` chốt yêu cầu một vùng nhập và thao tác xuyên khối. `f64b932` bổ sung kết quả TextKit 1 để tham chiếu các ca bảng và lưu lại. Thay đổi Swift/XCFramework trong spec 01 áp dụng cho nền tảng Apple. [Kết quả macOS](task-014-macos-single-canvas-editor.md)
- Trước M4-W.10, Windows có `NoteList`, `GalleryList` và nút chuyển chế độ. Editor dùng một `RichEditBox` cho mỗi nhóm paragraph/checklist liền nhau và một control nhập riêng cho từng ô bảng. Ảnh và thẻ liên kết tách nhóm.
- Dùng fixture editor chung, đường lưu `OfflineSession`, baseline M2/M4-W.9, build WinUI/DLL đúng kiến trúc và một phiên Windows tương tác có IME, Narrator và bản cài MSIX để nghiệm thu. [Fixture M0](../../../fixtures/m0/README.md) · [Baseline M2](../004-offline-saving-and-recovery/m2-windows-acceptance.md) · [M4-W.9](#editor-canvas-liền-mạch--windows-m4-w9)
- Bắt đầu bằng `RichEditBox` và chốt cách host Rich Edit theo ca thử của M4-W.10.2. Nếu không tìm được host native đạt các ca bắt buộc, ghi lại giới hạn và báo vướng trước khi tích hợp. [Spec editor §3](../../architecture/editor.md#3-chiến-lược-kiến-trúc-editor-đa-nền-tảng)

### Đầu ra và tiêu chí nghiệm thu

- [x] Danh sách một cột và thanh tìm kiếm cố định có nút xóa. Xác minh thư viện trống, danh sách có ghi chú và truy vấn không có kết quả. Kiểm tra hàng đang chọn, ghi chú ghim/khóa và tìm kiếm không dấu.
- [x] Một vùng nhập trên ghi chú gồm chữ có định dạng, checklist, ảnh, bảng và thẻ liên kết. Đã kiểm tra kéo chuột, phím mũi tên và Shift+mũi tên xuyên khối và vào/ra giữa ô bảng. Xóa hoặc gõ đè lưu trong một giao dịch. Một lần undo khôi phục nội dung, cấu trúc, định dạng và vùng chọn. Ca mở lại xác nhận ô, ảnh và liên kết trong tài liệu đã lưu. [Kết quả M4-W.10.3](task-011-single-canvas-integration.md#tiến-độ-ngày-06122026)
- [x] Body, danh sách và checklist có 0 pt sau đoạn. Dòng tự xuống hàng thêm tối đa 1 pt so với chiều cao tự nhiên. Title/Heading không quá 3 pt sau đoạn. Ở 144 DPI và chiều rộng 645/515 DIP, dòng tự xuống hàng và dòng trống đều bằng một dòng Body (32 px). [Số đo M4-W.10.4](task-020-editor-line-spacing.md)
- [ ] Build và kiểm chứng trên Windows thật và MSIX. Ghi kết quả cho IME, Narrator, giữ vùng chọn khi sync/chuyển note, lưu bền, khóa ghi chú và hiệu năng tài liệu dài. Đưa bằng chứng vào [M4-W.8](../007-installation-and-updates/task-007-desktop-acceptance.md) và cập nhật [sổ nợ](../../technical-debt.md).
  - Bản Debug x64 đạt Telex khi chọn đến giữa ô, khôi phục vùng chọn và 12 lượt M2. Bản MSIX đã cài trong Windows Sandbox qua thao tác xuyên bảng và mở lại dữ liệu. Còn UniKey có đối chứng, lời đọc Narrator, sync hai thiết bị khi IME thật đang nhập, các ca khóa/auto-lock và số đo trên bản cài. [Ma trận M4-W.10.5](task-012-windows-acceptance.md)

### Các task triển khai

| Task | Đầu ra | Phụ thuộc |
| --- | --- | --- |
| [M4-W.10.1 · Danh sách một cột](../001-note-library-and-search/task-006-note-list.md) | Bỏ Gallery và nút chuyển chế độ, hoàn thiện hàng và tìm kiếm | Danh sách WinUI hiện có |
| [M4-W.10.2 · Prototype Rich Edit](task-010-rich-edit-prototype.md) | Bằng chứng và quyết định bộ máy native một vùng nhập | Spec §2.3/§3, fixture editor chung |
| [M4-W.10.3 · Tích hợp canvas](task-011-single-canvas-integration.md) | Editor thư viện đi qua đường lưu Rust, xử lý giao dịch xuyên khối | M4-W.10.2 đạt |
| [M4-W.10.4 · Nhịp dòng](task-020-editor-line-spacing.md) | Định dạng đoạn và số đo trên canvas tích hợp | M4-W.10.3 |
| [M4-W.10.5 · Nghiệm thu Windows](task-012-windows-acceptance.md) | Bằng chứng UI, hồi quy, hiệu năng và MSIX | M4-W.10.1, M4-W.10.3, M4-W.10.4, MSIX từ M4-W.6 |

M4-W.10.1 và M4-W.10.2 độc lập. Các ca còn mở của M4-W.9.3 và M4-W.9.4 được tiếp tục trong M4-W.10.3 và M4-W.10.5 trên bộ máy mới. M4-W.8 dùng kết quả M4-W.10.5 để chốt nghiệm thu Desktop 1.0 phía Windows.

### Trạng thái và tiến độ

Cập nhật 06/12/2026 · **Đang thực hiện** · 3/4 tiêu chí đầu ra đạt và 3/5 task nghiệm thu đầy đủ. Danh sách, canvas liền mạch và nhịp dòng đã đạt. Nghiệm thu trên Windows và MSIX còn mở theo ma trận M4-W.10.5.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| M4-W.10.1 | Hoàn thành | Danh sách một cột, lọc và tìm kiếm đã đạt. Hai phím tắt focus đạt trên MSIX ở Windows Sandbox | — |
| M4-W.10.2 | Hoàn thành | Focus, kéo bốn hướng, Shift+mũi tên, Telex thật, xóa và undo ảnh/liên kết đều qua trên prototype | Dùng kết quả để kiểm chứng editor thư viện |
| M4-W.10.3 | Đang thực hiện | Tiêu chí canvas của kế hoạch đã đạt. Bản x64 qua 17 ca native, gồm gõ đè đến giữa ô. Phím thật xác nhận vùng chọn ngược và định dạng đậm sau undo | Đối chiếu các tổ hợp điều hướng qua ảnh/liên kết và luồng lỗi lưu còn lại theo checklist của task |
| M4-W.10.4 | Hoàn thành | Đã đo TOM và hình học dòng ở 144 DPI với editor rộng 645 và 515 DIP | — |
| M4-W.10.5 | Đang thực hiện | MSIX cài thật đạt ca xuyên bảng và mở lại dữ liệu. Đã đo 40 lần nhập trên ghi chú 130.000 byte | Narrator, IME còn lại và đối chứng hai máy với composition thật |

## Prototype macOS với một vùng nhập TextKit 1

### Mục tiêu và phạm vi

Kiểm chứng một `NSTextView` quản lý văn bản và ô bảng trong cùng ghi chú. Mở prototype qua cờ riêng với kho thử để đánh giá trước khi thay editor hiện tại.

### Đầu vào

- [Đặc tả soạn thảo](../../architecture/editor.md#hợp-đồng-và-nghiệm-thu-chung) yêu cầu sửa ô bảng, chọn xuyên bảng và undo trong cùng vùng nhập.
- AppKit `NSTextTable` và `NSTextTableBlock` để bố trí bảng trong `NSTextView`. API desktop Swift/UniFFI tiếp tục dùng ID block, tọa độ ô và lịch sử của Rust.
- Ghi chú thử có hai đoạn định dạng bao quanh bảng hai cột, văn bản tiếng Việt và emoji.

### Đầu ra và tiêu chí nghiệm thu

- [x] Có thể mở prototype macOS và thấy văn bản cùng bảng trong một `NSTextView` TextKit 1.
- [x] Sửa ô qua editor, nhận xác nhận lưu của Rust và đọc lại đúng dữ liệu từ kho.
- [x] Chọn xuyên văn bản và ô bảng bằng input native. Xóa một lần và undo khôi phục nội dung, cấu trúc, định dạng và vùng chọn.
- [x] Build macOS, chạy kiểm chứng prototype và desktop hiện có. Phạm vi đã kiểm chứng và phần cần xác minh được ghi trong task và sổ nợ kỹ thuật.

### Task triển khai

1. [MAC.TK1.1 — Prototype và nghiệm thu](task-013-macos-textkit1-single-canvas-prototype.md). Phụ thuộc client macOS và Rust desktop API.

### Trạng thái và tiến độ

Ngày 30/11/2026 · Hoàn thành · 1/1 task hoàn thành.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| MAC.TK1.1 | Hoàn thành | AppKit qua Swift/UniFFI và thao tác chuột, phím trên macOS 27.2.1 đạt | Tích hợp vào editor chính được theo dõi ở TD-021 và TD-025 |

## Tích hợp canvas TextKit 1 vào editor macOS

### Mục tiêu và phạm vi

Mở mỗi ghi chú macOS trong một `NSTextView` TextKit 1 qua luồng thư viện chính. Dùng Rust để lưu block và lịch sử chỉnh sửa.

### Đầu vào

- [Đặc tả soạn thảo](spec.md#canvas-soạn-thảo-liền-mạch-single-canvas-editing) và [prototype đã nghiệm thu](#prototype-macos-với-một-vùng-nhập-textkit-1).
- Các ca offline hiện có gồm checklist, ảnh, liên kết, bảng, ghi chú khóa và mở lại dữ liệu đã lưu.

### Đầu ra và tiêu chí nghiệm thu

- [x] Editor chính có một vùng nhập chứa văn bản, checklist, bảng, ảnh và liên kết.
- [x] Sửa ô và thao tác qua bảng, ảnh hoặc liên kết được lưu một lần theo giao dịch. Undo khôi phục dữ liệu, định dạng và vùng chọn.
- [x] Kiểm chứng các luồng định dạng, bảng, checklist, tìm kiếm, clipboard, khóa và lưu kho qua build, bộ desktop, prototype và giao diện thật trong phạm vi ghi ở task.

### Task triển khai

1. [MAC.TK1.2 — Tích hợp canvas chính](task-014-macos-single-canvas-editor.md). Phụ thuộc MAC.TK1.1.
2. [MAC.TK1.3 — Telex, VoiceOver và ghi chú dài](task-015-macos-single-canvas-acceptance.md). Phụ thuộc MAC.TK1.2 và phiên macOS tương tác.

### Trạng thái và tiến độ

Ngày 30/11/2026 · Bị chặn ở phần kiểm chứng bàn phím thật trong ô và lời đọc VoiceOver · 1/2 task hoàn thành.

| Task | Trạng thái | Bằng chứng | Bước tiếp theo |
| --- | --- | --- | --- |
| MAC.TK1.2 | Hoàn thành | Build arm64, hai bộ AppKit và ca thư viện trên macOS 27.2.1 đạt | Theo dõi kiểm chứng mở rộng và hiệu năng tại TD-025 |
| MAC.TK1.3 | Bị chặn | Sửa và đo lại hiệu năng, xác nhận Telex trong đoạn văn và sửa nhãn liên kết trợ năng. Bộ kiểm chứng Release đạt. | Cần quan sát Telex vật lý ghi vào đúng ô và lời đọc khi VoiceOver điều hướng qua bảng, checklist |

## Chuyển editor macOS sang TextKit 2

### Mục tiêu và phạm vi

Chuyển editor thư viện macOS sang TextKit 2 cho mọi ghi chú, kể cả ghi chú có bảng. Duy trì một `NSTextView` cho toàn bộ ghi chú, chọn và chỉnh sửa xuyên khối, mức hỗ trợ macOS 14 trở lên, định dạng kho và hợp đồng Swift/UniFFI với Rust. Phạm vi triển khai tập trung vào AppKit và bộ kiểm chứng macOS.

### Đầu vào

- Commit khảo sát `66ab3d7`. Luồng mặc định đi từ [NotesApp](../../../clients/macos/Notes/NotesApp.swift#L49) qua [LibraryView](../../../clients/macos/Notes/LibraryView.swift#L231) đến [factory NoteCanvas](../../../clients/macos/Notes/NoteCanvas.swift#L793) với `usingTextLayoutManager: false`. [Bộ desktop](../../../clients/macos/Notes/DesktopVerification.swift#L245) xác nhận engine trên chính factory đó. [Prototype TextKit 2](../../../clients/macos/Notes/EditorPrototype.swift#L443) chạy qua cờ `--editor-prototype`.
- [Projection hiện tại](../../../clients/macos/Notes/NoteCanvas.swift#L43) dùng `NSTextTable` cho ô, API glyph khi vẽ ô đang nhập và `NSTextAttachmentCell` để định cỡ ảnh. AppKit ghi nhận `NSTextTable` và truy cập `layoutManager` trên text view hoặc container có thể kích hoạt compatibility mode. Theo dõi bằng thông báo chuyển chế độ và `textLayoutManager`. [Tài liệu NSTextView](https://developer.apple.com/documentation/appkit/nstextview) · [WWDC22](https://developer.apple.com/videos/play/wwdc2022/10090/)
- Tái sử dụng [spec canvas](spec.md#canvas-soạn-thảo-liền-mạch-single-canvas-editing), [ca M1.5](task-034-macos-rich-text-and-checklists.md), [ca hiệu năng M2.7](../004-offline-saving-and-recovery/task-008-desktop-performance-and-acceptance.md) và [baseline TextKit 1](task-015-macos-single-canvas-acceptance.md). Baseline lịch sử p95 sửa/lưu đoạn thường là 13,67 ms ở lượt lặp, với 40 mẫu trên fixture 2.000 block. Cần đo lại hai engine cùng máy và cùng mốc trước khi quyết định chuyển mặc định.

### Đầu ra và tiêu chí nghiệm thu

- [ ] **Canvas TextKit 2.** Luồng thư viện mặc định giữ `textLayoutManager` từ khi mở ghi chú đến sau khi sửa, cuộn, dán ảnh và thao tác bảng. Bộ kiểm chứng báo lỗi nếu có thông báo chuyển sang TextKit 1.
- [ ] **Bảng có thể chỉnh sửa.** Cùng vùng chọn đi từ đoạn văn vào ô và qua bảng. Sửa ô, thêm hàng/cột, xóa xuyên khối, undo/redo và mở lại giữ đúng dữ liệu và vị trí. Có bằng chứng trên macOS 14 và bản macOS dùng để nghiệm thu.
- [ ] **Hồi quy và dữ liệu.** Bộ desktop và Rust đạt. Có biên bản Telex thực, VoiceOver, kho tạo từ bản TextKit 1 và bản quay lại dùng cùng định dạng kho.
- [ ] **Hiệu năng và tài liệu phát hành.** Có số đo so sánh tái lập trên ghi chú dài, kết quả xử lý hồi quy, tài liệu cập nhật và quy trình quay lại bản trước đã kiểm tra.

### Task triển khai

| Task | Kết quả cần giao | Phụ thuộc |
| --- | --- | --- |
| [MAC.TK2.1](task-016-macos-textkit2-baseline.md) | Baseline Release và phép phát hiện chuyển chế độ | Mã nguồn và fixture hiện tại |
| [MAC.TK2.2](task-036-macos-textkit2-editable-tables.md) | Phương án bảng đạt trên các bản macOS mục tiêu | MAC.TK2.1 |
| [MAC.TK2.3](task-017-macos-textkit2-production-canvas.md) | Ứng viên TextKit 2 tích hợp vào editor thư viện | MAC.TK2.1, MAC.TK2.2 |
| [MAC.TK2.4](task-018-macos-textkit2-acceptance.md) | Biên bản tự động, native, trợ năng và hiệu năng | MAC.TK2.3 |
| [MAC.TK2.5](task-019-macos-textkit2-cutover.md) | TextKit 2 mặc định và bằng chứng quay lại bản trước | MAC.TK2.4 |

### Trạng thái và tiến độ

Cập nhật 03/12/2026. **Đang thực hiện.** Đã chốt baseline TextKit 1. Theo yêu cầu ngày 03/12/2026, editor thư viện đã dùng TextKit 2 mặc định và mã thực thi TextKit 1 đã được gỡ. Các ca tự động Release đạt trên macOS 27.2.1. Nghiệm thu macOS 14, Telex bằng bàn phím thật, VoiceOver và kiểm tra bản phát hành cũ với đầy đủ dữ liệu vẫn đang mở. Vòng dữ liệu hai chiều cho Title và bảng đã đạt. Hoàn thành **2/5** task.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| [MAC.TK2.1](task-016-macos-textkit2-baseline.md) | Hoàn thành | Bộ desktop đạt tám nhóm. Có baseline cho bốn luồng sửa và mốc vẽ vùng nhìn đầu tiên. | Dùng lại baseline và bộ phát hiện trong MAC.TK2.2–MAC.TK2.4 |
| [MAC.TK2.2](task-036-macos-textkit2-editable-tables.md) | Bị chặn | Bảng dùng fragment đạt trên macOS 27.2.1. Thiếu runtime macOS 14 và ca Telex thật. | Chạy prototype và nghiệm thu native trên macOS 14 trước khi chốt adapter |
| [MAC.TK2.3](task-017-macos-textkit2-production-canvas.md) | Hoàn thành | Canvas mặc định, kiểm chứng Release và vòng dữ liệu SQLCipher với canvas cũ đạt trên 27.2.1. | Theo dõi native macOS 14 và hiệu năng ở MAC.TK2.4 |
| [MAC.TK2.4](task-018-macos-textkit2-acceptance.md) | Đang thực hiện | Đã chạy hồi quy và phép đo Release trên 27.2.1. | Đối chiếu hiệu năng và hoàn tất ma trận native |
| [MAC.TK2.5](task-019-macos-textkit2-cutover.md) | Đang thực hiện | Đã đổi mặc định và gỡ mã TextKit 1 theo yêu cầu. | Kiểm tra bản phát hành cũ trên bản sao dữ liệu |

## Đưa thao tác bảng và danh sách ghi chú từ Windows sang macOS

### Mục tiêu và đầu vào

Đối chiếu menu ghi chú, menu ô bảng khi rê chuột và kéo chỉnh cột với các thay đổi Windows ngày 13/12/2026. macOS dùng TextKit 2 và giao dịch Rust chung để lưu chiều rộng cột, lịch sử chỉnh sửa và hashtag.

### Đầu ra và tiêu chí nghiệm thu

- [x] Thanh dẫn khi kéo, menu ô bảng theo vị trí con trỏ và thao tác thêm/xóa giữ được focus, lịch sử và dữ liệu.
- [x] Menu native trên hàng ghi chú gọi đúng ID, kể cả khi một ghi chú khác đang mở.
- [x] Build macOS với Rust core mới và chạy kiểm chứng desktop trên dữ liệu thử.

### Task và tiến độ

Cập nhật ngày 14/12/2026. Hoàn thành 2/2 task.

| Task | Trạng thái | Kết quả kiểm chứng hoặc vướng mắc | Bước tiếp theo |
| --- | --- | --- | --- |
| [Bảng TextKit 2](task-037-macos-table-hover-and-resize.md) | Hoàn thành | Kéo cột và thêm/xóa cột trên cửa sổ Notes. Bộ kiểm chứng AppKit xác nhận hover, Esc, lịch sử và mở lại. | |
| [Menu từng ghi chú](../001-note-library-and-search/task-008-macos-note-context-menu.md) | Hoàn thành | Chuột phải, ghim và sửa tag ở hàng khác trên cửa sổ Notes. Bộ desktop xác nhận di chuyển, xóa, khôi phục và khóa đúng ID. | |

Bản Release arm64 build bằng Xcode 27.2, kiểm chứng trên macOS 27.2.1 và kho SQLCipher thử. `--verify-desktop` đạt 11 nhóm và `--verify-long-note` đạt với 2.000 block. Bộ Rust editor đạt 9 ca, bộ C ABI offline đạt 6 ca và có một tiến trình kiểm thử con được bỏ qua khi chạy trực tiếp.
