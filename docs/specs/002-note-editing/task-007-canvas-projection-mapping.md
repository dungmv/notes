# M4.W.9.1 · Projection canvas và ánh xạ TOM ↔ block

**Phụ thuộc** — [M2.3 editor rich text WinUI](task-025-windows-editor.md) cho hợp đồng thao tác và patch; [kế hoạch canvas liền mạch](plan.md#editor-canvas-liền-mạch--windows-m4-w9). Hợp đồng CRDT (`replace`, `split_paragraph`, `merge_previous`, `paragraph_style`, …) giữ nguyên; chỉ thay lớp projection trong `MainPage`.

## Phạm vi

- Gom chuỗi paragraph **liên tiếp** thành một `RichEditBox` duy nhất: TOM paragraph ↔ block, bảng/ảnh/thẻ liên kết vẫn là control nhúng và tách run. Không viền, không khoảng cách rời giữa các đoạn (`Spacing = 0`, đoạn trống đúng một dòng).
- Style đoạn áp trong TOM bằng `CharacterFormat`/`ParagraphFormat` (Title, Heading, Subheading, Body, Quote, Monospaced); dòng đầu là Title như Apple Notes.
- Lớp diff mới: so TOM với nội dung block theo **đoạn**, sinh `replace`/`split_paragraph`/`merge_previous` đúng block; ánh xạ offset UTF-16 (tiếng Việt có dấu, emoji, surrogate pair) giữa TOM và hợp đồng block.
- Enter (cuối đoạn → `split_paragraph`), Shift+Enter (ngắt dòng mềm `\v` trong cùng block, không tách TOM paragraph), Backspace đầu đoạn (`merge_previous`) — thay các handler per-field hiện tại.
- IME: giữ đường TextComposition hiện có trên control canvas; kiểm tra composition không bị diff cục bộ chen ngang.
- Cập nhật đường prototype M0 (`--m0-replay`, fixture replay, F6/F7/F8) để dùng projection mới.

## Tiêu chí nghiệm thu

- [x] Ghi chú nhiều đoạn hiển thị đúng **một** khung nhập liền mạch, không viền, giãn dòng đều; đoạn trống chiếm đúng một dòng.
- [x] Enter tạo đoạn mới trong cùng canvas, Backspace ở đầu đoạn gộp với đoạn trước; caret đúng vị trí sau split/merge, kể cả cạnh emoji và tiếng Việt có dấu. Native Enter trong TOM được diff engine chuyển thành `split_paragraph`/`split_checklist`; Backspace/Delete ở ranh giới dòng tự sinh `merge_previous` để prefix checklist không rò vào nội dung.
- [x] Đổi kiểu đoạn (Title ↔ Body ↔ Quote…) qua toolbar/phím tắt không rời canvas, không nhảy caret — style áp theo range trong TOM, prefix glyph (☐, •, 1., ❝) chỉ mang tính trình bày.
- [x] Shift+Enter xuống dòng mềm trong cùng block (TOM `\v` ↔ nội dung `\n`); fixture M0 có khối checklist với ngắt dòng mềm khôi phục đúng qua đường lưu thật.
- [x] Fixture replay M0 và telemetry prototype (edit-to-projection, patch) PASS với projection mới — `dotnet run -- --m0-replay --m0-verify`, `Revision 8 · Fixture replay PASS`, p95 patch ≈ 2,1 ms.
- [x] Undo/redo qua core giữ ý định trên canvas một control (không lệch vùng chọn khi undo) — offline harness ca 1 PASS.

Bằng chứng 2026-11-29: offline `--verify-m1` PASS 6/6 (gõ văn bản, FTS, undo/redo, retry sau lỗi ghi, liên kết, checklist, ảnh, trash); M4 dev `--verify-m4` PASS 6/6 (bảng, tag, Smart Folder, Locked Notes, import/export, Gallery). Còn lại: hiệu năng tài liệu dài và lượt M2 suite thuộc [M4-W.9.4](task-009-canvas-acceptance.md).

[Kế hoạch M4-W.9](plan.md#editor-canvas-liền-mạch--windows-m4-w9) · [Spec §2.3](spec.md#canvas-soạn-thảo-liền-mạch-single-canvas-editing) · [Sổ nợ kỹ thuật](../../technical-debt.md)

[Đặc tả · AC-07](spec.md#tiêu-chí-nghiệm-thu) · [Kế hoạch](plan.md)
