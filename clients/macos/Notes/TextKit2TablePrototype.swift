import AppKit
import NotesCore
import SwiftUI

private struct TableFixture {
    let root: URL
    let session: DesktopSession
    let note: String
    let table: String
    let before: Field
    let after: Field
    let snapshot: Snapshot

    static func make() throws -> TableFixture {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent("notes-textkit2-" + UUID().uuidString)
        do {
            let session = try DesktopSession.open(path: root.path, key: nil)
            let note: String = try request(session, "create_note", ["folder": "inbox"])
            let original: Snapshot = try request(session, "open_note", ["id": note])
            guard let first = original.blocks.first else { throw NoteError(message: "Thiếu đoạn đầu.") }
            let before = Field(id: first.id)
            let after = Field(id: UUID().uuidString)
            let table = UUID().uuidString
            let lead = "Đoạn trước bảng"
            let trail = "Đoạn sau bảng" + String(repeating: "\nDòng cuối để thử cuộn", count: 12)
            let update: Update = try request(session, "apply", ["batch": ["revision": original.revision, "operations": [
                before.replace(NSRange(location: 0, length: 0), lead + trail),
                ["type": "insert_at", "id": first.id, "start": lead.utf16.count, "end": lead.utf16.count,
                 "tail_id": after.id, "block": ["id": table, "kind": "table", "rows": [
                    [["text": "Ô trái 😀"], ["text": ""]],
                    [["text": "Dòng thứ nhất dài hơn một ô hẹp\nDòng thứ hai"], ["text": "Ô phải 👩🏽‍💻"]]
                 ]]]
            ]]])
            return TableFixture(root: root, session: session, note: note, table: table, before: before, after: after,
                           snapshot: try update.applying(to: original))
        } catch {
            try? FileManager.default.removeItem(at: root)
            throw error
        }
    }

    func reopen() throws -> Snapshot {
        let reopened = try DesktopSession.open(path: root.path, key: nil)
        return try request(reopened, "open_note", ["id": note])
    }
}

@MainActor
struct TextKit2TablePrototype: NSViewRepresentable {
    @Binding var status: String

    final class Coordinator {
        fileprivate var fixture: TableFixture?
        var model: LibraryModel?

        deinit {
            if let fixture { try? FileManager.default.removeItem(at: fixture.root) }
        }
    }

    func makeCoordinator() -> Coordinator { Coordinator() }

    func makeNSView(context: Context) -> NSScrollView {
        do {
            let fixture = try TableFixture.make()
            let model = LibraryModel(root: fixture.root, session: fixture.session)
            model.open(fixture.note)
            context.coordinator.fixture = fixture
            context.coordinator.model = model
            return NoteCanvas.makeScrollView(model: model, frame: CGRect(x: 0, y: 0, width: 620, height: 300))
        } catch {
            let message = error.localizedDescription
            DispatchQueue.main.async { status = message }
            return NSScrollView()
        }
    }

    func updateNSView(_ scroll: NSScrollView, context: Context) {}

    static func history(redo: Bool) {
        (NSApp.keyWindow?.firstResponder as? CanvasTextView)?.model?.history(redo: redo)
    }
}

@MainActor
enum TextKit2TableVerification {
    private static func check(_ condition: @autoclosure () throws -> Bool, _ message: String) throws {
        guard try condition() else { throw NoteError(message: message) }
    }

    private static func required<T>(_ value: T?, _ message: String) throws -> T {
        guard let value else { throw NoteError(message: message) }
        return value
    }

    private static func rect(for range: NSRange, in view: NSTextView) throws -> CGRect {
        let layout = try required(view.textLayoutManager, "Thiếu layout TextKit 2.")
        let content = try required(layout.textContentManager, "Thiếu nội dung TextKit 2.")
        let start = try required(content.location(layout.documentRange.location, offsetBy: range.location), "Thiếu đầu đoạn.")
        let end = try required(content.location(start, offsetBy: range.length), "Thiếu cuối đoạn.")
        let textRange = try required(NSTextRange(location: start, end: end), "Phạm vi TextKit 2 sai.")
        layout.ensureLayout(for: textRange)
        var first: CGRect?
        layout.enumerateTextSegments(in: textRange, type: .standard, options: []) { _, frame, _, _ in
            first = frame.offsetBy(dx: view.textContainerOrigin.x, dy: view.textContainerOrigin.y)
            return false
        }
        return try required(first, "Thiếu hình học TextKit 2 tại \(range).")
    }

    static func run() throws {
        let fixture = try TableFixture.make()
        defer { try? FileManager.default.removeItem(at: fixture.root) }
        let frame = CGRect(x: 0, y: 0, width: 520, height: 125)
        let window = NSWindow(contentRect: frame, styleMask: [.borderless], backing: .buffered, defer: false)
        window.isReleasedWhenClosed = false
        defer { window.close() }
        let model = LibraryModel(root: fixture.root, session: fixture.session)
        model.open(fixture.note)
        let scroll = NoteCanvas.makeScrollView(model: model, frame: frame)
        window.contentView = scroll
        let view = try required(scroll.documentView as? CanvasTextView, "Thiếu canvas thư viện.")
        let engine = try required(view.engineVerification, "Thiếu bộ theo dõi TextKit 2.")
        window.makeFirstResponder(view)
        let left = Field(id: fixture.table, row: 0, column: 0)
        let empty = Field(id: fixture.table, row: 0, column: 1)
        let wrapped = Field(id: fixture.table, row: 1, column: 0)
        let emoji = Field(id: fixture.table, row: 1, column: 1)

        func hit(_ field: Field, in line: Int = 0, includingPadding: Bool = false) throws -> CGRect {
            let ranges = view.displayRanges(for: field, includingPadding: includingPadding)
            try check(ranges.indices.contains(line), "Thiếu dòng \(line) của \(field).")
            let range = ranges[line]
            view.scrollRangeToVisible(NSRange(location: range.location, length: 0))
            let frame = try rect(for: NSRange(location: range.location, length: 1), in: view)
            let point = CGPoint(x: frame.minX + 0.25, y: frame.midY)
            let index = view.characterIndexForInsertion(at: point)
            try check(view.selection(NSRange(location: index, length: 0)).first?.0.field == field, "Hit test sai ô \(field), index \(index), rect \(frame).")
            view.setSelectedRange(NSRange(location: index, length: 0))
            return frame
        }

        func cellRect(_ field: Field, line: Int = 0, includingPadding: Bool = false) throws -> CGRect {
            let ranges = view.displayRanges(for: field, includingPadding: includingPadding)
            try check(ranges.indices.contains(line), "Thiếu khung dòng \(line) của \(field).")
            return try rect(for: NSRange(location: ranges[line].location, length: 1), in: view)
        }

        _ = try hit(left)
        _ = try hit(empty)
        _ = try hit(wrapped)
        _ = try hit(wrapped, in: 1)
        _ = try hit(emoji)
        _ = try hit(emoji, in: 1, includingPadding: true)
        if let manager = view.textLayoutManager { manager.ensureLayout(for: manager.documentRange) }
        let lhs = try cellRect(left)
        let rhs = try cellRect(empty)
        try check(abs(lhs.minY - rhs.minY) < 1 && rhs.minX > lhs.minX + 100, "Ô trống và ô trái phải cùng hàng (\(lhs), \(rhs)).")
        let secondRow = try cellRect(wrapped)
        let continuation = try cellRect(wrapped, line: 1)
        let emojiRect = try cellRect(emoji)
        let padding = try cellRect(emoji, line: 1, includingPadding: true)
        try check(secondRow.minY > lhs.minY && continuation.minY > secondRow.minY
                  && abs(secondRow.minY - emojiRect.minY) < 1 && abs(continuation.minY - padding.minY) < 1,
                  "Xuống dòng trong ô phải giữ cột của ô kế bên.")
        let wideCount = view.displayRanges(for: wrapped).count
        window.setContentSize(NSSize(width: 270, height: frame.height))
        scroll.layoutSubtreeIfNeeded()
        view.refresh()
        _ = try hit(empty)
        _ = try hit(wrapped, in: 1)
        try check(view.displayRanges(for: wrapped).count > wideCount, "Thu hẹp bảng cần bố trí lại ô.")
        let after = try required(view.displayRanges(for: fixture.after).first, "Thiếu đoạn sau.")
        let end = NSMaxRange(after)
        view.scrollRangeToVisible(NSRange(location: end, length: 0))
        try check(scroll.contentView.bounds.minY > 0, "Canvas phải cuộn được.")
        _ = try hit(fixture.after)
        let bitmap = try required(scroll.bitmapImageRepForCachingDisplay(in: scroll.bounds), "Thiếu bitmap vùng nhìn.")
        scroll.cacheDisplay(in: scroll.bounds, to: bitmap)
        try engine.check("sau hit test, cuộn và resize")
        try check(view.accessibilityRole() == .textArea && view.accessibilityLabel() == "Nội dung ghi chú",
                  "Vùng nhập duy nhất cần có nhãn trợ năng.")
        print("PASS TextKit 2 grid, empty cell, wrap, emoji, resize, scrolling and native hit tests")

        let input = NSRange(location: NSNotFound, length: 0)
        let beforeEdit = try required(view.displayIndex(for: fixture.before, offset: 1), "Thiếu đoạn trước bảng.")
        view.setSelectedRange(NSRange(location: beforeEdit, length: 0))
        view.insertText("!", replacementRange: input)
        try check(model.blocks.first?.content?.text == "Đ!oạn trước bảng", "Sửa đoạn văn phải áp đúng patch.")
        _ = try hit(empty)
        model.history(redo: false)
        try check(model.blocks == fixture.snapshot.blocks, "Hoàn tác patch đoạn văn cạnh bảng.")
        _ = try hit(wrapped, in: 1)
        let offset = try required(view.selection(view.selectedRange()).first?.1.location, "Thiếu offset ô xuống dòng.")
        let original = try required(fixture.snapshot.blocks.first { $0.id == fixture.table }?.rows?[1][0].text,
                                    "Thiếu nội dung ô xuống dòng.")
        let expected = (original as NSString).replacingCharacters(in: NSRange(location: offset, length: 0), with: "!")
        view.insertText("!", replacementRange: input)
        try check(model.blocks.first { $0.id == fixture.table }?.rows?[1][0].text == expected,
                  "Sửa dòng tiếp theo phải ghi đúng vị trí trong ô.")
        model.history(redo: false)
        try check(model.blocks == fixture.snapshot.blocks, "Hoàn tác sửa dòng tiếp theo phải giữ nguyên dữ liệu.")
        _ = try hit(empty)
        view.setMarkedText("Tieng", selectedRange: NSRange(location: 5, length: 0), replacementRange: input)
        try check(view.hasMarkedText() && model.blocks == fixture.snapshot.blocks, "Giữ preedit ngoài dữ liệu lưu.")
        try engine.check("trong preedit")
        view.insertText("Tiếng Việt 😀", replacementRange: input)
        try engine.check("sau commit")
        let stored = try fixture.reopen()
        try check(stored.blocks.first(where: { $0.id == fixture.table })?.rows?[0][1].text == "Tiếng Việt 😀",
                  "Commit IME phải mở lại đúng ô.")
        let editedCell = try required(view.displayRanges(for: empty).first, "Thiếu ô đã sửa.")
        view.setSelectedRange(NSRange(location: editedCell.location - 1, length: 0))
        view.moveRightAndModifySelection(nil)
        try check(view.selectedRange().length == 1 && NSMaxRange(view.selectedRange()) == editedCell.location,
                  "Shift + mũi tên phải mở rộng vùng chọn qua ranh giới ô.")
        let before = try required(view.displayRanges(for: fixture.before).first, "Thiếu đoạn trước.")
        let trailing = try required(view.displayRanges(for: fixture.after).first, "Thiếu đoạn sau.")
        let selection = NSRange(location: before.location + 2, length: trailing.location + 3 - before.location - 2)
        view.setSelectedRange(selection)
        let pasteboard = NSPasteboard.withUniqueName()
        defer { pasteboard.releaseGlobally() }
        pasteboard.declareTypes([.string], owner: nil)
        try check(view.writeSelection(to: pasteboard, type: .string), "Sao chép bảng dạng văn bản.")
        let copied = try required(pasteboard.string(forType: .string), "Thiếu nội dung sao chép.")
        try check(copied.contains(original + "\tÔ phải 👩🏽‍💻")
                  && !copied.contains("\u{200B}") && !copied.contains("\u{00A0}"),
                  "Sao chép phải giữ nội dung ô theo hàng/cột và bỏ ký tự giữ chỗ.")
        view.deleteBackward(nil)
        try engine.check("sau xóa xuyên bảng")
        try check(!model.blocks.contains { $0.id == fixture.table }, "Xóa xuyên bảng phải bỏ bảng.")
        model.history(redo: false)
        try engine.check("sau undo xuyên bảng")
        try check(model.blocks == stored.blocks && view.selectedRange() == selection, "Một undo phải khôi phục bảng và vùng chọn.")
        try check(try fixture.reopen().blocks == stored.blocks, "Mở lại phải khôi phục đúng bảng.")
        print("PASS TextKit 2 marked text, keyboard selection, cross-table delete, one undo and persisted cells")
    }
}
