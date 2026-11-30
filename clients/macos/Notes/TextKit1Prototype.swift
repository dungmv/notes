import AppKit
import NotesCore
import SwiftUI

private struct TableCanvasProjection {
    struct Span {
        let field: Field
        let range: NSRange

        func offset(_ position: Int) -> Int {
            min(max(0, position - range.location), range.length)
        }
    }

    let display: NSAttributedString
    let spans: [Span]
    private let tables: [(id: String, range: NSRange)]

    init(_ blocks: [Block]) {
        let display = NSMutableAttributedString()
        var spans: [Span] = []
        var tables: [(String, NSRange)] = []

        func append(_ block: Block, field: Field, cell: NSTextTableBlock?, terminated: Bool) {
            let projection = CanvasProjection(blocks: [block], cell: cell == nil ? nil : field)
            let contents = NSMutableAttributedString(attributedString: projection.display)
            let breaks = (contents.string as NSString).components(separatedBy: "\n")
            var offset = 0
            for part in breaks.dropLast() {
                offset += part.utf16.count
                contents.replaceCharacters(in: NSRange(location: offset, length: 1), with: "\u{2028}")
                offset += 1
            }
            let font = NSFont.systemFont(ofSize: CanvasProjection.bodyFontSize)
            let paragraph = (contents.length > 0
                ? contents.attribute(.paragraphStyle, at: 0, effectiveRange: nil) as? NSParagraphStyle
                : nil)?.mutableCopy() as? NSMutableParagraphStyle ?? NSMutableParagraphStyle()
            paragraph.lineSpacing = 1
            if let cell { paragraph.textBlocks = [cell] }
            if contents.length > 0 {
                contents.addAttribute(.paragraphStyle, value: paragraph, range: NSRange(location: 0, length: contents.length))
            }
            let prefix = projection.lines.first?.textStart ?? 0
            spans.append(Span(field: field, range: NSRange(location: display.length + prefix,
                                                           length: contents.length - prefix)))
            display.append(contents)
            if terminated {
                display.append(NSAttributedString(string: "\n", attributes: [.font: font, .paragraphStyle: paragraph]))
            }
        }

        for (index, block) in blocks.enumerated() {
            if let rows = block.rows, let columns = rows.first?.count {
                let start = display.length
                let table = NSTextTable()
                table.numberOfColumns = columns
                table.layoutAlgorithm = .fixed
                table.collapsesBorders = true
                for (row, cells) in rows.enumerated() {
                    for column in cells.indices {
                        let cell = NSTextTableBlock(table: table, startingRow: row, rowSpan: 1,
                                                    startingColumn: column, columnSpan: 1)
                        cell.setBorderColor(.separatorColor)
                        cell.setWidth(1, type: .absolute, for: .border)
                        cell.setWidth(6, type: .absolute, for: .padding)
                        append(block, field: Field(id: block.id, row: row, column: column), cell: cell, terminated: true)
                    }
                }
                tables.append((block.id, NSRange(location: start, length: display.length - start)))
            } else if block.content != nil {
                append(block, field: Field(id: block.id), cell: nil, terminated: index < blocks.count - 1)
            }
        }
        self.display = display
        self.spans = spans
        self.tables = tables
    }

    func edit(_ range: NSRange, replacement: String) -> (operations: [[String: Any]], field: Field, offset: Int)? {
        guard range.location != NSNotFound, NSMaxRange(range) <= display.length,
              let first = spans.lastIndex(where: { $0.range.location <= range.location }),
              let last = spans.lastIndex(where: { $0.range.location <= NSMaxRange(range) }) else { return nil }
        let removedTables = tables.filter {
            range.location <= $0.range.location && NSMaxRange($0.range) <= NSMaxRange(range)
        }
        let removedIDs = Set(removedTables.map(\.id))
        let touched = spans[first...last].filter { !removedIDs.contains($0.field.id) }
        guard let anchor = touched.first ?? spans[..<first].last ?? spans.last else { return nil }
        let offset = anchor.offset(range.location)
        var operations: [[String: Any]] = []
        for span in touched {
            let lower = span.offset(range.location)
            let upper = span.offset(NSMaxRange(range))
            let inserted = span.field == anchor.field ? replacement : ""
            if upper > lower || !inserted.isEmpty {
                operations.append(span.field.replace(NSRange(location: lower, length: upper - lower), inserted))
            }
        }
        if touched.isEmpty, !replacement.isEmpty {
            operations.append(anchor.field.replace(NSRange(location: offset, length: 0), replacement))
        }
        operations += removedTables.map { ["type": "remove_embed", "id": $0.id] }
        if touched.allSatisfy({ $0.field.row == nil }) {
            operations += touched.dropFirst().map { ["type": "merge_previous", "id": $0.field.id] }
        }
        return (operations, anchor.field, offset + replacement.utf16.count)
    }
}

@MainActor
private final class TableCanvasTextView: NSTextView, NSTextViewDelegate {
    private var projection = TableCanvasProjection([])
    private var session: DesktopSession?
    private var root: URL?
    private var noteID = ""
    private(set) var snapshot = Snapshot(revision: 0, blocks: [])
    private var writingComposition = false
    private var compositionSelection: NSRange?
    private var undoSelections: [(before: NSRange, after: NSRange)] = []
    private var redoSelections: [(before: NSRange, after: NSRange)] = []
    var report: (String) -> Void = { _ in }

    deinit {
        if let root { try? FileManager.default.removeItem(at: root) }
    }

    func loadFixture() throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent("notes-textkit1-" + UUID().uuidString)
        try FileManager.default.createDirectory(at: root, withIntermediateDirectories: true)
        self.root = root
        let session = try DesktopSession.open(path: root.path, key: nil)
        self.session = session
        noteID = try request(session, "create_note", ["folder": "inbox"])
        snapshot = try request(session, "open_note", ["id": noteID])
        guard let first = snapshot.blocks.first else { throw NoteError(message: "Ghi chú thử thiếu đoạn đầu.") }
        let before = "Đoạn trước bảng"
        let after = "Đoạn sau bảng"
        let pivot = before.utf16.count
        let table = UUID().uuidString
        let tail = UUID().uuidString
        _ = try apply([
            Field(id: first.id).replace(NSRange(location: 0, length: 0), before + after),
            ["type": "insert_at", "id": first.id, "start": pivot, "end": pivot, "tail_id": tail,
             "block": ["id": table, "kind": "table", "rows": [[
                ["text": "Ô trái 😀", "marks": [["start": 0, "end": 1, "style": "bold"]]],
                ["text": "Ô phải"]
             ]]]],
            ["type": "format", "id": first.id, "start": 0, "end": 4, "style": "bold"],
            ["type": "format", "id": tail, "start": 0, "end": 4, "style": "italic"]
        ])
        delegate = self
        allowsUndo = false
        importsGraphics = false
        isAutomaticQuoteSubstitutionEnabled = false
        isAutomaticDashSubstitutionEnabled = false
        isAutomaticTextReplacementEnabled = false
        setAccessibilityLabel("Canvas TextKit 1")
        project(selection: NSRange(location: 0, length: 0))
    }

    private func apply(_ operations: [[String: Any]]) throws -> Bool {
        guard let session else { return false }
        let update: Update = try request(session, "apply", ["batch": ["revision": snapshot.revision, "operations": operations]])
        snapshot = try update.applying(to: snapshot)
        return !update.patches.isEmpty
    }

    func reopenedSnapshot() throws -> Snapshot {
        guard let root else { throw NoteError(message: "Thiếu kho thử.") }
        let reopened = try DesktopSession.open(path: root.path, key: nil)
        return try request(reopened, "open_note", ["id": noteID])
    }

    func span(for field: Field) -> NSRange? {
        projection.spans.first { $0.field == field }?.range
    }

    private func project(selection: NSRange) {
        projection = TableCanvasProjection(snapshot.blocks)
        install(selection: selection)
    }

    private func install(selection: NSRange) {
        textStorage?.setAttributedString(projection.display)
        let start = min(selection.location, projection.display.length)
        let end = min(NSMaxRange(selection), projection.display.length)
        let restored = NSRange(location: start, length: end - start)
        setSelectedRange(restored)
        scrollRangeToVisible(restored)
    }

    private func commit(_ range: NSRange, replacement: String, before: NSRange) {
        let normalized = replacement.replacingOccurrences(of: "\r\n", with: "\n")
            .replacingOccurrences(of: "\r", with: "\n").replacingOccurrences(of: "\u{2028}", with: "\n")
        do {
            guard let change = projection.edit(range, replacement: normalized), !change.operations.isEmpty,
                  try apply(change.operations) else {
                if string != projection.display.string { project(selection: before) }
                return
            }
            projection = TableCanvasProjection(snapshot.blocks)
            let anchor = span(for: change.field)
            let position = anchor.map { $0.location + min(change.offset, $0.length) } ?? range.location
            let after = NSRange(location: position, length: 0)
            undoSelections.append((before, after))
            redoSelections.removeAll()
            install(selection: after)
            report("Đã lưu · revision \(snapshot.revision)")
        } catch {
            project(selection: before)
            report(error.localizedDescription)
            NSSound.beep()
        }
    }

    func textView(_ textView: NSTextView, shouldChangeTextIn affectedCharRange: NSRange,
                  replacementString: String?) -> Bool {
        if writingComposition || hasMarkedText() { return true }
        guard let replacementString else { return false }
        commit(affectedCharRange, replacement: replacementString, before: selectedRange())
        return false
    }

    // AppKit may split a deletion across cells into several delegate edits.
    // Submit the original selection as one Rust transaction before it does so.
    private func deleteSelection() -> Bool {
        let range = selectedRange()
        guard isEditable, compositionSelection == nil, range.length > 0 else { return false }
        commit(range, replacement: "", before: range)
        return true
    }

    override func deleteBackward(_ sender: Any?) {
        if !deleteSelection() { super.deleteBackward(sender) }
    }

    override func deleteForward(_ sender: Any?) {
        if !deleteSelection() { super.deleteForward(sender) }
    }

    override func delete(_ sender: Any?) {
        if !deleteSelection() { super.delete(sender) }
    }

    override func cut(_ sender: Any?) {
        guard isEditable, compositionSelection == nil, selectedRange().length > 0 else {
            super.cut(sender)
            return
        }
        copy(sender)
        _ = deleteSelection()
    }

    override func setMarkedText(_ string: Any, selectedRange: NSRange, replacementRange: NSRange) {
        if compositionSelection == nil { compositionSelection = self.selectedRange() }
        writingComposition = true
        super.setMarkedText(string, selectedRange: selectedRange, replacementRange: replacementRange)
        writingComposition = false
    }

    override func insertText(_ string: Any, replacementRange: NSRange) {
        let composing = compositionSelection != nil
        let selection = selectedRange()
        let range = replacementRange.location == NSNotFound ? selection : replacementRange
        if isEditable, !composing, range.length > 0,
           let text = (string as? NSAttributedString)?.string ?? (string as? String) {
            commit(range, replacement: text, before: selection)
            return
        }
        if composing { writingComposition = true }
        super.insertText(string, replacementRange: replacementRange)
        if composing {
            writingComposition = false
            finishComposition()
        }
    }

    override func paste(_ sender: Any?) {
        guard isEditable, let text = NSPasteboard.general.string(forType: .string) else { return }
        insertText(text, replacementRange: NSRange(location: NSNotFound, length: 0))
    }

    override func unmarkText() {
        let wasWriting = writingComposition
        writingComposition = true
        super.unmarkText()
        writingComposition = wasWriting
        finishComposition()
    }

    private func finishComposition() {
        guard !writingComposition, !hasMarkedText(), let before = compositionSelection else { return }
        compositionSelection = nil
        let change = TextChange(from: projection.display.string, to: string)
        commit(change.range, replacement: change.replacement, before: before)
    }

    @objc func undoTableCanvas(_ sender: Any?) { history(redo: false) }
    @objc func redoTableCanvas(_ sender: Any?) { history(redo: true) }

    private func history(redo: Bool) {
        guard let session, compositionSelection == nil,
              let selection = (redo ? redoSelections : undoSelections).last else { return }
        do {
            let update: Update = try request(session, "history", ["revision": snapshot.revision, "redo": redo])
            snapshot = try update.applying(to: snapshot)
            if redo {
                redoSelections.removeLast()
                undoSelections.append(selection)
            } else {
                undoSelections.removeLast()
                redoSelections.append(selection)
            }
            project(selection: redo ? selection.after : selection.before)
            report("Đã lưu · revision \(snapshot.revision)")
        } catch {
            report(error.localizedDescription)
            NSSound.beep()
        }
    }
}

struct TextKit1Prototype: View {
    @State private var status = ""

    var body: some View {
        VStack(alignment: .leading, spacing: 0) {
            Text("Thử sửa ô bảng, chọn từ đoạn trước sang đoạn sau, rồi xóa và nhấn ⌘Z.")
                .foregroundStyle(.secondary)
                .padding(12)
            Divider()
            TableCanvasView(status: $status)
            if !status.isEmpty {
                Divider()
                Text(status).font(.caption).padding(8)
            }
        }
    }

    @MainActor
    static func undo(redo: Bool) {
        let action = redo ? #selector(TableCanvasTextView.redoTableCanvas(_:)) : #selector(TableCanvasTextView.undoTableCanvas(_:))
        NSApp.sendAction(action, to: nil, from: nil)
    }
}

private struct TableCanvasView: NSViewRepresentable {
    @Binding var status: String

    func makeNSView(context: Context) -> NSScrollView {
        let scroll = NSScrollView()
        scroll.hasVerticalScroller = true
        let editor = TableCanvasTextView(usingTextLayoutManager: false)
        editor.isVerticallyResizable = true
        editor.autoresizingMask = [.width]
        editor.textContainer?.widthTracksTextView = true
        editor.textContainerInset = NSSize(width: 24, height: 16)
        scroll.documentView = editor
        let status = $status
        editor.report = { status.wrappedValue = $0 }
        do { try editor.loadFixture() }
        catch {
            editor.isEditable = false
            editor.string = error.localizedDescription
        }
        return scroll
    }

    func updateNSView(_ view: NSScrollView, context: Context) {}
}

enum TextKit1Verification {
    @MainActor
    static func run() throws {
        let view = TableCanvasTextView(usingTextLayoutManager: false)
        view.frame = CGRect(x: 0, y: 0, width: 640, height: 480)
        view.textContainer?.size = CGSize(width: 640, height: 480)
        try view.loadFixture()
        guard view.textLayoutManager == nil, let layout = view.layoutManager, let container = view.textContainer,
              view.snapshot.blocks.count == 3 else { throw NoteError(message: "Thiếu bố cục TextKit 1.") }
        let blocks = view.snapshot.blocks
        let left = Field(id: blocks[1].id, row: 0, column: 0)
        let right = Field(id: blocks[1].id, row: 0, column: 1)
        let after = Field(id: blocks[2].id)
        guard let leftRange = view.span(for: left), let rightRange = view.span(for: right) else {
            throw NoteError(message: "Thiếu tọa độ ô bảng.")
        }
        layout.ensureLayout(for: container)
        let leftOrigin = layout.lineFragmentRect(forGlyphAt: layout.glyphIndexForCharacter(at: leftRange.location), effectiveRange: nil).origin
        let rightOrigin = layout.lineFragmentRect(forGlyphAt: layout.glyphIndexForCharacter(at: rightRange.location), effectiveRange: nil).origin
        try require(leftOrigin.y == rightOrigin.y && leftOrigin.x < rightOrigin.x, "Hai ô phải nằm trên cùng hàng.")
        print("PASS TextKit 1, one NSTextView, two native table columns")

        let noRange = NSRange(location: NSNotFound, length: 0)
        let originalRevision = view.snapshot.revision
        view.setSelectedRange(rightRange)
        view.setMarkedText("Tieng", selectedRange: NSRange(location: 5, length: 0), replacementRange: noRange)
        try require(view.hasMarkedText() && view.snapshot.revision == originalRevision,
                    "Văn bản đang composition chưa được lưu.")
        view.insertText("Tiếng Việt 😀", replacementRange: noRange)
        let edited = view.snapshot
        try require(edited.revision == originalRevision + 1 && edited.blocks[1].rows?[0][1].text == "Tiếng Việt 😀",
                    "Commit composition đúng ô qua NSTextView.")
        try require(edited.blocks[1].rows?[0][0] == blocks[1].rows?[0][0], "Giữ ô lân cận và định dạng.")
        try require(try view.reopenedSnapshot().blocks == edited.blocks, "Mở lại giữ nội dung ô đã lưu.")
        print("PASS marked-text composition, UTF-16 cell mapping, persisted through Rust/UniFFI")

        guard let afterRange = view.span(for: after) else { throw NoteError(message: "Thiếu đoạn sau bảng.") }
        let intoCell = NSRange(location: 5, length: leftRange.location + 1 - 5)
        view.setSelectedRange(intoCell)
        try require(view.selectedRange() == intoCell, "Chọn từ đoạn văn vào giữa ô.")
        let fromCell = NSRange(location: leftRange.location + 1, length: afterRange.location + 1 - leftRange.location - 1)
        view.setSelectedRange(fromCell)
        try require(view.selectedRange() == fromCell, "Chọn từ giữa ô ra đoạn văn.")
        view.deleteBackward(nil)
        try require(view.snapshot.revision == edited.revision + 1, "Xóa một phần phải tạo đúng một revision, nhận \(view.snapshot.revision - edited.revision).")
        try require(view.snapshot.blocks[1].rows?[0][0].text == "Ô" && view.snapshot.blocks[1].rows?[0][1].text == "",
                    "Xóa vùng chọn một phần giữ bảng và xóa đúng các phần văn bản.")
        view.undoTableCanvas(nil)
        try require(view.snapshot.blocks == edited.blocks, "Undo phải khôi phục dữ liệu sau khi xóa một phần bảng.")
        try require(view.selectedRange() == fromCell, "Undo phải khôi phục vùng chọn \(fromCell), nhận \(view.selectedRange()).")

        let throughTable = NSRange(location: 5, length: afterRange.location)
        view.setSelectedRange(throughTable)
        view.deleteBackward(nil)
        try require(view.snapshot.blocks.count == 1 && view.snapshot.blocks[0].content?.text == "Đoạn sau bảng",
                    "Xóa cả bảng và ghép hai đầu văn bản.")
        try require(view.snapshot.revision == edited.revision + 3, "Xóa cả bảng tạo đúng một revision.")
        view.undoTableCanvas(nil)
        try require(view.snapshot.blocks == edited.blocks && view.selectedRange() == throughTable,
                    "Một lần undo phải khôi phục nội dung, bảng, định dạng và vùng chọn.")
        try require(try view.reopenedSnapshot().blocks == edited.blocks, "Mở lại giữ trạng thái sau undo.")
        print("PASS selection into and out of a cell, partial and full table delete, Rust undo and selection restoration")
    }

    private static func require(_ condition: @autoclosure () throws -> Bool, _ message: String) throws {
        guard try condition() else { throw NoteError(message: message) }
    }
}
