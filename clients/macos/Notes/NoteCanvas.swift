import AppKit
import SwiftUI

struct CanvasLine {
    let field: Field
    let content: RichText
    let kind: String
    let style: String?
    let checked: Bool?
    let depth: Int
    let prefix: String
    let start: Int

    var textStart: Int { start + prefix.utf16.count }
    var end: Int { textStart + content.text.utf16.count }

    func offset(_ position: Int) -> Int { max(0, min(end, position) - textStart) }
}

struct CanvasProjection {
    static let bodyFontSize: CGFloat = 15

    let lines: [CanvasLine]
    let display: NSAttributedString

    init(blocks: [Block], cell: Field? = nil) {
        let rendered = NSMutableAttributedString()
        var lines: [CanvasLine] = []
        for block in blocks {
            let rich: RichText?
            if let row = cell?.row, let column = cell?.column, let rows = block.rows,
               rows.indices.contains(row), rows[row].indices.contains(column) {
                rich = rows[row][column]
            } else { rich = cell == nil ? block.content : nil }
            guard let rich else { continue }
            let prefix: String
            switch block.kind {
            case "checklist": prefix = (block.checked == true ? "☑" : "☐") + "  "
            case "styled":
                switch block.style {
                case "bullet": prefix = "•  "
                case "dashed": prefix = "–  "
                case "numbered":
                    let previous = lines.reversed().prefix { $0.style == "numbered" }.count
                    prefix = "\(previous + 1).  "
                case "quote": prefix = "│  "
                default: prefix = ""
                }
            default: prefix = ""
            }
            let line = CanvasLine(field: cell ?? Field(id: block.id), content: rich, kind: block.kind,
                                  style: block.style, checked: block.checked, depth: block.depth ?? 0,
                                  prefix: prefix, start: rendered.length)
            lines.append(line)
            rendered.append(Self.render(line))
        }
        if rendered.length > 0 {
            rendered.deleteCharacters(in: NSRange(location: rendered.length - 1, length: 1))
        }
        if let last = lines.last, last.start == rendered.length, rendered.length > 0 {
            // TextKit uses the preceding newline's font for a trailing empty line.
            rendered.addAttribute(.font, value: NSFont.systemFont(ofSize: Self.bodyFontSize),
                                  range: NSRange(location: rendered.length - 1, length: 1))
        }
        self.lines = lines
        display = rendered
    }

    private static func render(_ line: CanvasLine) -> NSAttributedString {
        let font: NSFont
        switch line.style {
        case "title": font = .systemFont(ofSize: 26, weight: .bold)
        case "heading": font = .systemFont(ofSize: 21, weight: .semibold)
        case "subheading": font = .systemFont(ofSize: 17, weight: .semibold)
        case "monospaced": font = .monospacedSystemFont(ofSize: 15, weight: .regular)
        default: font = .systemFont(ofSize: bodyFontSize)
        }
        let paragraph = NSMutableParagraphStyle()
        paragraph.lineSpacing = 1
        switch line.style {
        case "title", "heading", "subheading": paragraph.paragraphSpacing = 3
        default: break
        }
        paragraph.firstLineHeadIndent = CGFloat(line.depth * 19)
        paragraph.headIndent = paragraph.firstLineHeadIndent + (line.prefix.isEmpty ? 0 : 20)
        // Give the paragraph terminator the same style, including for empty blocks.
        let value = NSMutableAttributedString(string: line.prefix + line.content.text + "\n", attributes: [
            .font: font, .foregroundColor: NSColor.labelColor, .paragraphStyle: paragraph
        ])
        let prefixLength = line.prefix.utf16.count
        if prefixLength > 0 {
            value.addAttribute(.foregroundColor, value: NSColor.secondaryLabelColor,
                               range: NSRange(location: 0, length: prefixLength))
        }
        let validMarks = line.content.marks.filter { $0.start >= 0 && $0.end <= line.content.text.utf16.count }
        let boundaries = Set(validMarks.flatMap { [$0.start, $0.end] }).sorted()
        for (start, end) in zip(boundaries, boundaries.dropFirst()) {
            let range = NSRange(location: prefixLength + start, length: end - start)
            let styles = Set(validMarks.filter { $0.start <= start && end <= $0.end }.map(\.style))
            var traits: NSFontTraitMask = []
            if styles.contains("bold") { traits.insert(.boldFontMask) }
            if styles.contains("italic") { traits.insert(.italicFontMask) }
            if !traits.isEmpty {
                value.addAttribute(.font, value: NSFontManager.shared.convert(font, toHaveTrait: traits), range: range)
            }
            if styles.contains("underline") { value.addAttribute(.underlineStyle, value: 1, range: range) }
            if styles.contains("strikethrough") { value.addAttribute(.strikethroughStyle, value: 1, range: range) }
        }
        return value
    }

    func lineIndex(at offset: Int) -> Int? {
        lines.lastIndex { $0.start <= offset }
    }

    func selection(_ range: NSRange) -> [(CanvasLine, NSRange)] {
        guard range.location != NSNotFound, let start = lineIndex(at: range.location),
              let end = lineIndex(at: NSMaxRange(range)) else { return [] }
        return lines[start...end].map { line in
            let lower = line.offset(range.location)
            let upper = line.offset(NSMaxRange(range))
            return (line, NSRange(location: lower, length: upper - lower))
        }
    }

    func edit(_ range: NSRange, replacement: String) -> (operations: [[String: Any]], focus: (String, Int))? {
        let selected = selection(range)
        guard let (first, firstRange) = selected.first else { return nil }
        if first.field.row != nil {
            return ([first.field.replace(firstRange, replacement)], (first.field.id, firstRange.location + replacement.utf16.count))
        }
        let normalized = replacement.replacingOccurrences(of: "\r\n", with: "\n")
            .replacingOccurrences(of: "\r", with: "\n")
        var inserted = normalized.components(separatedBy: "\n")
        var operations: [[String: Any]] = []
        if selected.count > 1 {
            for (line, span) in selected where span.length > 0 { operations.append(line.field.replace(span, "")) }
            for (line, _) in selected.dropFirst() { operations.append(["type": "merge_previous", "id": line.field.id]) }
        }
        let start = firstRange.location
        var id = first.field.id
        var offset = start
        let firstPart = inserted.removeFirst()
        let replaced = NSRange(location: start, length: selected.count == 1 ? firstRange.length : 0)
        let checklist = first.kind == "checklist"
        if firstPart == " " && start == 2 && first.content.text == "[]" && selected.count == 1 {
            operations.append(first.field.replace(NSRange(location: 0, length: 2), ""))
            operations.append(["type": "paragraph_style", "id": id, "checklist": true])
            offset = 0
        } else {
            if !firstPart.isEmpty || replaced.length > 0 { operations.append(first.field.replace(replaced, firstPart)) }
            offset += firstPart.utf16.count
        }
        if checklist && first.content.text.isEmpty && selected.count == 1 && normalized == "\n" {
            operations.append(["type": "paragraph_style", "id": id, "checklist": false])
            return (operations, (id, 0))
        }
        for part in inserted {
            let next = UUID().uuidString
            operations.append(["type": checklist ? "split_checklist" : "split_paragraph",
                               "id": id, "offset": offset, "new_id": next])
            if !part.isEmpty {
                operations.append(Field(id: next).replace(NSRange(location: 0, length: 0), part))
            }
            id = next
            offset = part.utf16.count
        }
        return (operations, (id, offset))
    }
}

@MainActor
final class CanvasTextView: NSTextView, NSTextViewDelegate {
    weak var model: LibraryModel?
    var projection = CanvasProjection(blocks: [])
    var cell: Field?
    var projecting = false
    var inputDepth = 0

    override func viewDidMoveToWindow() {
        super.viewDidMoveToWindow()
        if window != nil {
            model?.register(self)
            install(projection, editable: isEditable, cell: cell)
        }
    }

    override func becomeFirstResponder() -> Bool {
        let result = super.becomeFirstResponder()
        if result { announceSelection() }
        return result
    }

    override func setMarkedText(_ string: Any, selectedRange: NSRange, replacementRange: NSRange) {
        inputDepth += 1
        super.setMarkedText(string, selectedRange: selectedRange, replacementRange: replacementRange)
        inputDepth -= 1
    }

    override func insertText(_ string: Any, replacementRange: NSRange) {
        let composed = hasMarkedText()
        if composed { inputDepth += 1 }
        super.insertText(string, replacementRange: replacementRange)
        if composed {
            inputDepth -= 1
            finishComposition()
        }
    }

    override func unmarkText() {
        inputDepth += 1
        super.unmarkText()
        inputDepth -= 1
        finishComposition()
    }

    private func finishComposition() {
        guard inputDepth == 0, !hasMarkedText(), isEditable else { return }
        let change = TextChange(from: projection.display.string, to: string)
        if change.range.length > 0 || !change.replacement.isEmpty {
            commit(change.range, change.replacement)
        }
    }

    func textView(_ textView: NSTextView, shouldChangeTextIn affectedCharRange: NSRange,
                  replacementString: String?) -> Bool {
        if projecting || inputDepth > 0 || hasMarkedText() { return true }
        guard isEditable, let replacementString else { return false }
        commit(affectedCharRange, replacementString)
        return false
    }

    func install(_ newProjection: CanvasProjection, editable: Bool, cell: Field?) {
        self.cell = cell
        isEditable = editable
        guard !hasMarkedText(), inputDepth == 0 else { return }
        let oldSelection = selectedRange()
        let previous = projection.selection(oldSelection).first
        projecting = true
        defer { projecting = false }
        let updated = !projection.display.isEqual(to: newProjection.display) || string != newProjection.display.string
        projection = newProjection
        if updated {
            textContentStorage?.performEditingTransaction {
                textContentStorage?.textStorage?.setAttributedString(newProjection.display)
            }
        }
        if let cell, let line = projection.lines.first, let cellCaret,
           cell == line.field {
            self.cellCaret = nil
            setSelectedRange(NSRange(location: line.textStart + min(cellCaret, line.end - line.textStart), length: 0))
        } else if let focus = model?.focus, cell == nil,
                  let target = projection.lines.first(where: { $0.field.id == focus.id }) {
            let location = min(target.textStart + focus.offset, target.end)
            setSelectedRange(NSRange(location: location, length: 0))
            guard let window else { return }
            if window.firstResponder !== self { window.makeFirstResponder(self) }
            scrollRangeToVisible(selectedRange())
            let expected = model?.focus
            DispatchQueue.main.async { [weak self] in
                guard let self, let expected,
                      self.model?.focus?.id == expected.id, self.model?.focus?.offset == expected.offset else { return }
                self.model?.focus = nil
                self.announceSelection()
            }
        } else if updated, let (oldLine, _) = previous,
                  let line = projection.lines.first(where: { $0.field == oldLine.field }) {
            let change = TextChange(from: oldLine.content.text, to: line.content.text)
            let original = oldLine.offset(oldSelection.location)
            let start = min(line.textStart + change.translate(original), line.end)
            let end = min(line.textStart + change.translate(original + oldSelection.length), projection.display.length)
            setSelectedRange(NSRange(location: start, length: end - start))
        }
        invalidateIntrinsicContentSize()
    }

    private var cellCaret: Int?

    private func commit(_ range: NSRange, _ replacement: String) {
        guard let model, let change = projection.edit(range, replacement: replacement) else { return }
        let selected = projection.selection(range).map { $0.0.field.id }
        if selected.count > 1 {
            let ids = model.blocks.map(\.id)
            if let first = ids.firstIndex(of: selected[0]), Array(ids.dropFirst(first).prefix(selected.count)) != selected {
                NSSound.beep()
                return
            }
        }
        if cell != nil { cellCaret = change.focus.1 }
        model.apply(change.operations, focus: cell == nil ? change.focus : nil)
        if model.pending {
            projecting = true
            textContentStorage?.performEditingTransaction {
                textContentStorage?.textStorage?.setAttributedString(projection.display)
            }
            projecting = false
        } else {
            let blocks = currentBlocks(in: model)
            if !blocks.isEmpty {
                install(CanvasProjection(blocks: blocks, cell: cell), editable: isEditable, cell: cell)
            }
            announceSelection()
        }
    }

    private func currentBlocks(in model: LibraryModel) -> [Block] {
        if let cell { return model.blocks.filter { $0.id == cell.id } }
        guard let first = projection.lines.first?.field.id else { return [] }
        return DocumentGroup.groups(model.blocks, sortChecklist: model.checklistSort).first { group in group.blocks.contains { $0.id == first } }?.blocks ?? []
    }

    func textViewDidChangeSelection(_ notification: Notification) {
        guard !projecting, inputDepth == 0, !hasMarkedText() else { return }
        announceSelection()
    }

    private func announceSelection() {
        guard window?.firstResponder === self, let model else { return }
        model.activeCanvas = self
        let line = projection.selection(selectedRange()).first?.0
        if model.activeField != line?.field { model.activeField = line?.field }
        let query = linkTarget()?.query
        if model.linkQuery != query { model.linkQuery = query }
    }

    private func linkTarget() -> (line: CanvasLine, range: NSRange, query: String)? {
        guard cell == nil, selectedRange().length == 0,
              let (line, span) = projection.selection(selectedRange()).first else { return nil }
        let prefix = (line.content.text as NSString).substring(to: span.location)
        guard let trigger = prefix.range(of: ">>", options: .backwards) else { return nil }
        let query = String(prefix[trigger.upperBound...])
        guard query.utf16.count <= 70, !query.contains("\n") else { return nil }
        let location = NSRange(trigger, in: prefix).location
        return (line, NSRange(location: location, length: span.location - location), query)
    }

    func insertLink(_ note: NoteSummary) {
        guard let target = linkTarget() else { return }
        insertEmbed(["kind": "note_link", "note_id": note.id], line: target.line, span: target.range)
    }

    func insertTable() {
        guard cell == nil, let (line, range) = projection.selection(selectedRange()).first else { return }
        let empty = ["text": ""]
        insertEmbed(["kind": "table", "rows": [[empty, empty], [empty, empty]]], line: line, span: range)
    }

    private func insertEmbed(_ fields: [String: Any], line: CanvasLine, span: NSRange) {
        var block = fields
        block["id"] = UUID().uuidString
        let tail = UUID().uuidString
        model?.apply([["type": "insert_at", "id": line.field.id, "start": span.location,
                       "end": NSMaxRange(span), "block": block, "tail_id": tail]], focus: (tail, 0))
    }

    func format(_ style: String) {
        guard isEditable, !hasMarkedText() else { return }
        model?.apply(projection.selection(selectedRange()).compactMap { line, range in
            guard range.length > 0 else { return nil }
            var operation: [String: Any] = ["type": "format", "id": line.field.id, "style": style,
                                           "start": range.location, "end": NSMaxRange(range)]
            if let row = line.field.row, let column = line.field.column {
                operation["cell"] = ["row": row, "column": column]
            }
            return operation
        })
    }

    func paragraphStyle(_ style: String?) {
        guard isEditable, cell == nil, !hasMarkedText() else { return }
        model?.apply(projection.selection(selectedRange()).map { line, _ in
            var operation: [String: Any] = ["type": "paragraph_style", "id": line.field.id,
                                           "checklist": style == "checklist"]
            if let style, style != "checklist" { operation["style"] = style }
            return operation
        })
    }

    func find(_ query: String, afterSelection: Bool) -> Bool {
        guard let model else { return false }
        struct Match: Decodable { let start: Int; let end: Int }
        guard let matches: [Match] = try? model.call("find_in_text", ["text": string, "query": query]),
              let match = afterSelection ? matches.first(where: { $0.start >= NSMaxRange(selectedRange()) }) : matches.first else {
            return false
        }
        let range = NSRange(location: match.start, length: match.end - match.start)
        window?.makeFirstResponder(self)
        setSelectedRange(range)
        scrollRangeToVisible(range)
        return true
    }

    func focusAtEdge(first: Bool) {
        guard let line = first ? projection.lines.first : projection.lines.last else { return }
        window?.makeFirstResponder(self)
        setSelectedRange(NSRange(location: first ? line.textStart : line.end, length: 0))
        scrollRangeToVisible(selectedRange())
    }

    override func paste(_ sender: Any?) {
        guard isEditable, !hasMarkedText() else { return }
        if cell == nil, let image = NSImage(pasteboard: .general), let tiff = image.tiffRepresentation,
           let bitmap = NSBitmapImageRep(data: tiff), let png = bitmap.representation(using: .png, properties: [:]),
           let (line, range) = projection.selection(selectedRange()).first {
            model?.pasteImage(png, block: line.field.id, start: range.location, end: NSMaxRange(range))
        } else { pasteAsPlainText(sender) }
    }

    override func keyDown(with event: NSEvent) {
        let modifiers = event.modifierFlags.intersection(.deviceIndependentFlagsMask)
        if !hasMarkedText(), modifiers.contains(.command) {
            switch event.charactersIgnoringModifiers?.lowercased() {
            case "z": model?.history(redo: modifiers.contains(.shift)); return
            case "b": format("bold"); return
            case "i": format("italic"); return
            case "u": format("underline"); return
            case "l" where modifiers.contains(.shift):
                if isEditable, selectedRange().length == 0,
                   let (line, _) = projection.selection(selectedRange()).first, line.kind == "checklist" {
                    model?.apply([["type": "toggle", "id": line.field.id]])
                } else { paragraphStyle("checklist") }
                return
            case "k" where isEditable && cell == nil: commit(selectedRange(), ">>"); return
            default: break
            }
        }
        if !hasMarkedText(), modifiers.isDisjoint(with: [.command, .option, .control, .shift]),
           selectedRange().length == 0, let model {
            let position = selectedRange().location
            if [123, 126].contains(event.keyCode), position == projection.lines.first?.textStart,
               model.moveCanvas(from: self, forward: false) { return }
            if [124, 125].contains(event.keyCode), position == projection.display.length,
               model.moveCanvas(from: self, forward: true) { return }
        }
        if isEditable, !hasMarkedText(), modifiers.contains(.shift), [36, 76].contains(event.keyCode),
           let (line, range) = projection.selection(selectedRange()).first, line.kind == "checklist",
           projection.selection(selectedRange()).count == 1 {
            model?.apply([line.field.replace(range, "\n")], focus: (line.field.id, range.location + 1))
            return
        }
        if isEditable, !hasMarkedText(), event.keyCode == 48,
           let (line, _) = projection.selection(selectedRange()).first, line.kind == "checklist" {
            model?.apply([["type": "indent", "id": line.field.id, "delta": modifiers.contains(.shift) ? -1 : 1]])
            return
        }
        super.keyDown(with: event)
    }

    override func mouseDown(with event: NSEvent) {
        super.mouseDown(with: event)
        let location = characterIndexForInsertion(at: convert(event.locationInWindow, from: nil))
        guard isEditable, let index = projection.lineIndex(at: location) else { return }
        let line = projection.lines[index]
        if line.kind == "checklist", location == line.start {
            model?.apply([["type": "toggle", "id": line.field.id]])
        } else if location < line.textStart {
            setSelectedRange(NSRange(location: line.textStart, length: 0))
        }
    }
}

struct NoteCanvas: NSViewRepresentable {
    let blocks: [Block]
    @ObservedObject var model: LibraryModel
    var cell: Field? = nil
    var readOnly = false

    func makeNSView(context: Context) -> CanvasTextView {
        let view = CanvasTextView(usingTextLayoutManager: true)
        view.model = model
        view.delegate = view
        view.drawsBackground = false
        view.isRichText = true
        view.importsGraphics = false
        view.allowsUndo = false
        view.isAutomaticQuoteSubstitutionEnabled = false
        view.isAutomaticDashSubstitutionEnabled = false
        view.isAutomaticTextReplacementEnabled = false
        view.font = .systemFont(ofSize: CanvasProjection.bodyFontSize)
        view.textContainerInset = NSSize(width: 4, height: 3)
        view.textContainer?.widthTracksTextView = true
        view.isVerticallyResizable = true
        view.isHorizontallyResizable = false
        view.setAccessibilityLabel(cell == nil ? "Nội dung ghi chú" : "Ô bảng")
        return view
    }

    func updateNSView(_ view: CanvasTextView, context: Context) {
        view.install(CanvasProjection(blocks: blocks, cell: cell),
                     editable: !readOnly && !model.pending && !model.busy, cell: cell)
    }

    func sizeThatFits(_ proposal: ProposedViewSize, nsView view: CanvasTextView, context: Context) -> CGSize? {
        guard let width = proposal.width, let container = view.textContainer,
              let manager = view.textLayoutManager else { return nil }
        container.size = CGSize(width: max(1, width - 2 * view.textContainerInset.width), height: CGFloat.greatestFiniteMagnitude)
        manager.ensureLayout(for: manager.documentRange)
        return CGSize(width: width, height: max(28, ceil(manager.usageBoundsForTextContainer.maxY) + 9))
    }
}
