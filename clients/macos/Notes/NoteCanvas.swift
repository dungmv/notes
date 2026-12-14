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

    var isEmbed: Bool { kind == "image" || kind == "note_link" }
    var isBody: Bool { field.row == nil && !isEmbed }
    var isList: Bool { kind == "checklist" || style == "bullet" || style == "dashed" || style == "numbered" }
    var textStart: Int { start + prefix.utf16.count }
    var end: Int { textStart + content.text.utf16.count }

    func offset(_ position: Int) -> Int { max(0, min(end, position) - textStart) }

    func placed(at position: Int, content: RichText? = nil) -> CanvasLine {
        CanvasLine(field: field, content: content ?? self.content, kind: kind, style: style, checked: checked,
                   depth: depth, prefix: prefix, start: position)
    }
}

struct CanvasProjection {
    static let bodyFontSize: CGFloat = 15
    private static let inlineTag = try? NSRegularExpression(
        pattern: #"(?<![^\s,;.!?()"])#[\p{L}\p{N}_-]+"#
    )

    let lines: [CanvasLine]
    let display: NSAttributedString

    private let blockOrder: [String]

    init(blocks: [Block], cell: Field? = nil, sortChecklist: Bool = false,
         image: (String) -> NSImage? = { _ in nil },
         linkTitle: (String?, String?) -> String = { _, label in label ?? "Ghi chú" }) {
        let rendered = NSMutableAttributedString()
        var listNumber = 0
        var lines: [CanvasLine] = []

        func append(_ block: Block, field: Field, content: RichText,
                    attachment: NSTextAttachment? = nil, link: URL? = nil) {
            listNumber = block.style == "numbered" ? listNumber + 1 : 0
            let prefix: String
            switch block.kind {
            case "checklist": prefix = (block.checked == true ? "✓" : "◯") + "\t"
            case "styled":
                switch block.style {
                case "bullet": prefix = "•\t"
                case "dashed": prefix = "–\t"
                case "numbered": prefix = "\(listNumber).\t"
                case "quote": prefix = "│  "
                default: prefix = ""
                }
            default: prefix = ""
            }
            let line = CanvasLine(field: field, content: content, kind: block.kind,
                                  style: block.style, checked: block.checked, depth: block.depth ?? 0,
                                  prefix: prefix, start: rendered.length)
            lines.append(line)
            rendered.append(Self.render(line, attachment: attachment, link: link))
        }

        let ordered = DocumentGroup.groups(blocks, sortChecklist: sortChecklist).flatMap(\.blocks)
        for block in ordered {
            if let row = cell?.row, let column = cell?.column, let rows = block.rows,
               rows.indices.contains(row), rows[row].indices.contains(column) {
                append(block, field: Field(id: block.id, row: row, column: column), content: rows[row][column])
            } else if let content = block.content {
                append(block, field: Field(id: block.id), content: content)
            } else if let rows = block.rows {
                for (row, cells) in rows.enumerated() {
                    for (column, content) in cells.enumerated() {
                        append(block, field: Field(id: block.id, row: row, column: column), content: content)
                    }
                }
            } else if let noteID = block.note_id {
                let link = URL(string: "notes://note")?.appendingPathComponent(noteID)
                append(block, field: Field(id: block.id),
                       content: RichText(text: linkTitle(noteID, block.label), marks: []), link: link)
            } else {
                let picture = block.attachment_id.flatMap(image)
                let attachment = CanvasAttachment(image: picture)
                append(block, field: Field(id: block.id), content: RichText(text: "\u{FFFC}", marks: []),
                       attachment: attachment)
            }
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
        self.blockOrder = blocks.map(\.id)
        display = rendered
    }

    private init(lines: [CanvasLine], display: NSAttributedString, blockOrder: [String]) {
        self.lines = lines
        self.display = display
        self.blockOrder = blockOrder
    }

    func replacingParagraph(_ id: String, with content: RichText) ->
        (projection: CanvasProjection, range: NSRange, text: NSAttributedString)? {
        guard let index = lines.firstIndex(where: { $0.field.id == id && $0.isBody }) else { return nil }
        let old = lines[index]
        guard old.content.text.isEmpty == content.text.isEmpty else { return nil }
        let line = old.placed(at: old.start, content: content)
        let replacement = Self.render(line, attachment: nil, link: nil)
            .attributedSubstring(from: NSRange(location: 0, length: line.end - line.start))
        let range = NSRange(location: old.start, length: old.end - old.start)
        let delta = replacement.length - range.length
        let updated = NSMutableAttributedString(attributedString: display)
        updated.replaceCharacters(in: range, with: replacement)
        var shifted = lines
        shifted[index] = line
        if delta != 0 {
            for next in shifted.indices.dropFirst(index + 1) {
                shifted[next] = shifted[next].placed(at: shifted[next].start + delta)
            }
        }
        return (CanvasProjection(lines: shifted, display: updated, blockOrder: blockOrder), range, replacement)
    }

    private static func render(_ line: CanvasLine,
                               attachment: NSTextAttachment?, link: URL?) -> NSAttributedString {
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
        var prefixWidth: CGFloat = 0
        if line.prefix.hasSuffix("\t") {
            prefixWidth = max(22, ceil((String(line.prefix.dropLast()) as NSString).size(withAttributes: [.font: font]).width) + 8)
            paragraph.tabStops = [NSTextTab(textAlignment: .left,
                                           location: paragraph.firstLineHeadIndent + prefixWidth, options: [:])]
        } else if !line.prefix.isEmpty {
            prefixWidth = 20
        }
        paragraph.headIndent = paragraph.firstLineHeadIndent + prefixWidth
        // Give the paragraph terminator the same style, including for empty blocks.
        let text = line.content.text.replacingOccurrences(of: "\n", with: "\u{2028}")
        let value = NSMutableAttributedString(string: line.prefix + text + "\n", attributes: [
            .font: font, .foregroundColor: NSColor.labelColor, .paragraphStyle: paragraph
        ])
        if let attachment {
            value.addAttribute(.attachment, value: attachment, range: NSRange(location: 0, length: 1))
        }
        if let link, !text.isEmpty {
            value.addAttribute(.link, value: link, range: NSRange(location: 0, length: text.utf16.count))
        }
        if line.isBody, text.contains("#"), let inlineTag {
            inlineTag.enumerateMatches(in: text, range: NSRange(location: 0, length: text.utf16.count)) { match, _, _ in
                guard let range = match?.range else { return }
                value.addAttribute(.foregroundColor, value: NotesPalette.tag,
                                   range: NSRange(location: line.prefix.utf16.count + range.location, length: range.length))
            }
        }
        let prefixLength = line.prefix.utf16.count
        if prefixLength > 0 {
            value.addAttribute(.foregroundColor, value: NSColor.secondaryLabelColor,
                               range: NSRange(location: 0, length: prefixLength))
        }
        if line.kind == "checklist" {
            let checked = line.checked == true
            let symbol = checked ? "checkmark.circle.fill" : "circle"
            let color = checked ? NotesPalette.accent : NSColor.secondaryLabelColor
            let configuration = NSImage.SymbolConfiguration(pointSize: Self.bodyFontSize, weight: .regular)
                .applying(NSImage.SymbolConfiguration(hierarchicalColor: color))
            if let image = NSImage(systemSymbolName: symbol, accessibilityDescription: nil)?
                .withSymbolConfiguration(configuration) {
                let marker = NSTextAttachment()
                marker.image = image
                marker.bounds = CGRect(x: 0, y: -2, width: 16, height: 16)
                value.addAttribute(.attachment, value: marker, range: NSRange(location: 0, length: 1))
            }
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

    func edit(_ range: NSRange, replacement: String) -> (operations: [[String: Any]], focus: (Field, Int)?)? {
        let selected = selection(range)
        guard !selected.isEmpty else { return nil }
        let upper = NSMaxRange(range)
        var removed = Set<String>()
        for (line, span) in selected {
            if line.isEmbed, span.length > 0 {
                removed.insert(line.field.id)
            } else if line.field.row == 0, line.field.column == 0, range.location <= line.start,
                      let lastCell = lines.last(where: { $0.field.id == line.field.id }),
                      upper > lastCell.end || (upper == display.length && upper == lastCell.end
                                               && (range.location < line.start || line.field != lastCell.field)) {
                removed.insert(line.field.id)
            }
        }
        let remaining = selected.filter { !removed.contains($0.0.field.id) && !$0.0.isEmbed }
        let fallback = lines[..<(lineIndex(at: range.location) ?? 0)].last {
            !$0.isEmbed && !removed.contains($0.field.id)
        }
        guard let first = remaining.first?.0 ?? fallback else {
            return (removed.map { ["type": "remove_embed", "id": $0] }, nil)
        }
        let start = remaining.first?.1.location ?? first.content.text.utf16.count
        let normalized = replacement.replacingOccurrences(of: "\r\n", with: "\n")
            .replacingOccurrences(of: "\r", with: "\n")
        let parts = first.isBody ? normalized.components(separatedBy: "\n")
            : [normalized.replacingOccurrences(of: "\u{2028}", with: "\n")]
        var operations: [[String: Any]] = []
        let firstPart = parts[0]
        let checklist = first.kind == "checklist"

        if first.isBody, remaining.count == 1, removed.isEmpty, first.content.text == "[]",
           firstPart == " ", start == 2, parts.count == 1 {
            return ([first.field.replace(NSRange(location: 0, length: 2), ""),
                     ["type": "paragraph_style", "id": first.field.id, "checklist": true]], (first.field, 0))
        }
        if first.isList, remaining.count == 1, removed.isEmpty, first.content.text.isEmpty, normalized == "\n" {
            return ([["type": "paragraph_style", "id": first.field.id, "checklist": false]], (first.field, 0))
        }
        for (line, span) in remaining {
            let inserted = line.field == first.field ? firstPart : ""
            if span.length > 0 || !inserted.isEmpty { operations.append(line.field.replace(span, inserted)) }
        }
        if remaining.isEmpty, !firstPart.isEmpty {
            operations.append(first.field.replace(NSRange(location: start, length: 0), firstPart))
        }
        operations += removed.map { ["type": "remove_embed", "id": $0] }

        // Merge only consecutive text blocks in the persisted order. Retained tables and
        // attachment boundaries separate runs, as do checklists reordered for display.
        if selected.count > 1 {
            let canonical = blockOrder.filter { !removed.contains($0) }
            let predecessors = Dictionary(uniqueKeysWithValues: zip(canonical.dropFirst(), canonical))
            var previous: CanvasLine?
            for (line, _) in selected where !removed.contains(line.field.id) {
                if line.isBody, let previous, previous.isBody, predecessors[line.field.id] == previous.field.id {
                    operations.append(["type": "merge_previous", "id": line.field.id])
                }
                previous = line
            }
        }

        var field = first.field
        var offset = start + firstPart.utf16.count
        for part in parts.dropFirst() {
            let next = UUID().uuidString
            operations.append(["type": checklist ? "split_checklist" : "split_paragraph",
                               "id": field.id, "offset": offset, "new_id": next])
            field = Field(id: next)
            if !part.isEmpty { operations.append(field.replace(NSRange(location: 0, length: 0), part)) }
            offset = part.utf16.count
        }
        return (operations, (field, offset))
    }

}

struct CanvasSelection {
    let range: NSRange
    let width: CGFloat
    let tableWidths: [String: [Int]]
    let start: (field: Field, offset: Int)?
    let end: (field: Field, offset: Int)?
    let endsDocument: Bool
}

@MainActor
final class CanvasTextView: NSTextView, NSTextViewDelegate, NSTextLayoutManagerDelegate {
    weak var model: LibraryModel?
    var editorEpoch: UUID?
    private(set) var projection = CanvasProjection(blocks: [])
    private var tableProjection: TableProjection?
    private var projectedWidth: CGFloat = 0
    var engineVerification: TextKit2Verification?
    var display: NSAttributedString { tableProjection?.display ?? projection.display }

    func selection(_ range: NSRange) -> [(CanvasLine, NSRange)] {
        if let tableProjection { return tableProjection.selection(range) }
        return projection.selection(range)
    }

    func displayIndex(for field: Field, offset: Int = 0) -> Int? {
        if let tableProjection { return tableProjection.index(field: field, offset: offset) }
        return projection.lines.first { $0.field == field }.map { min($0.end, $0.textStart + offset) }
    }

    func displayRanges(for field: Field, includingPadding: Bool = false) -> [NSRange] {
        if let tableProjection { return tableProjection.displayRanges(for: field, includingPadding: includingPadding) }
        guard let line = projection.lines.first(where: { $0.field == field }) else { return [] }
        return [NSRange(location: line.textStart, length: line.end - line.textStart)]
    }

    private func position(at index: Int) -> (field: Field, offset: Int)? {
        if let tableProjection { return tableProjection.position(at: index) }
        guard let lineIndex = projection.lineIndex(at: index) else { return nil }
        let line = projection.lines[lineIndex]
        return (line.field, line.offset(index))
    }

    private func line(at index: Int) -> CanvasLine? {
        guard let target = position(at: index) else { return nil }
        return projection.lines.first { $0.field == target.field }
    }

    nonisolated func textLayoutManager(_ textLayoutManager: NSTextLayoutManager,
                                       textLayoutFragmentFor location: any NSTextLocation,
                                       in textElement: NSTextElement) -> NSTextLayoutFragment {
        if GridFragment.stripe(in: textElement) != nil {
            return GridFragment(textElement: textElement, range: nil)
        }
        return NSTextLayoutFragment(textElement: textElement, range: nil)
    }

    override func setFrameSize(_ newSize: NSSize) {
        if textContainer?.widthTracksTextView == true {
            let inset = max(24 - (textContainer?.lineFragmentPadding ?? 0), (newSize.width - 860) / 2)
            if textContainerInset.width != inset { textContainerInset.width = inset }
        }
        super.setFrameSize(newSize)
        if tableProjection != nil { refresh() }
    }

    private var layoutWidth: CGFloat {
        guard let container = textContainer else { return 720 }
        let width = container.widthTracksTextView ? frame.width - 2 * textContainerInset.width : container.size.width
        return max(80, floor(width - 2 * container.lineFragmentPadding))
    }

    func bookmark(_ range: NSRange) -> CanvasSelection {
        CanvasSelection(range: range, width: projectedWidth, tableWidths: tableProjection?.columnWidths ?? [:],
                        start: position(at: range.location), end: position(at: NSMaxRange(range)),
                        endsDocument: NSMaxRange(range) == display.length)
    }

    private func restore(_ bookmark: CanvasSelection) -> NSRange {
        let layoutChanged = bookmark.width != projectedWidth || bookmark.tableWidths != (tableProjection?.columnWidths ?? [:])
        func remap(_ anchor: (field: Field, offset: Int)?, fallback: Int) -> Int {
            if layoutChanged, let anchor,
               let index = displayIndex(for: anchor.field, offset: anchor.offset) { return index }
            return min(fallback, display.length)
        }
        let start = remap(bookmark.start, fallback: bookmark.range.location)
        let end = bookmark.endsDocument && bookmark.range.length > 0 ? display.length
            : remap(bookmark.end, fallback: NSMaxRange(bookmark.range))
        return NSRange(location: min(start, end), length: abs(end - start))
    }

    private var projectedBlocks: [Block]?
    private var projectedSort = false
    private var projecting = false
    private var inputDepth = 0
    private var compositionSelection: NSRange?
    private var indicatedCell: Field?

    private struct TableTarget {
        let field: Field
        let revision: UInt64
    }

    private struct ColumnDrag {
        let target: TableTarget
        let pointerX: CGFloat
        let originX: CGFloat
        let widths: [Int]
        let column: Int
        let guideRange: ClosedRange<CGFloat>
    }

    private static let dividerTolerance: CGFloat = 4
    private var tableTracking: NSTrackingArea?
    private var hoverTarget: TableTarget?
    private var columnDrag: ColumnDrag?
    private var resizeGuide: CGRect = .null
    private lazy var tableMenuButton: NSButton = {
        let button = NSButton(title: "…", target: self, action: #selector(openTableHoverMenu))
        if let image = NSImage(systemSymbolName: "ellipsis", accessibilityDescription: nil) {
            button.image = image
            button.imagePosition = .imageOnly
        }
        button.bezelStyle = .recessed
        button.refusesFirstResponder = true
        button.setAccessibilityLabel("Hàng và cột")
        button.isHidden = true
        addSubview(button)
        return button
    }()

    private var canEditCanvas: Bool {
        guard let model else { return false }
        return model.editorEpoch == editorEpoch && isEditable && !model.busy && !model.pending && !hasMarkedText()
    }

    override func updateTrackingAreas() {
        super.updateTrackingAreas()
        if let tableTracking { removeTrackingArea(tableTracking) }
        let area = NSTrackingArea(rect: .zero, options: [.inVisibleRect, .activeInKeyWindow,
                                  .mouseEnteredAndExited, .mouseMoved, .cursorUpdate], owner: self, userInfo: nil)
        addTrackingArea(area)
        tableTracking = area
    }

    override func mouseEntered(with event: NSEvent) {
        super.mouseEntered(with: event)
        updateTableHover(at: convert(event.locationInWindow, from: nil))
    }

    override func mouseMoved(with event: NSEvent) {
        super.mouseMoved(with: event)
        updateTableHover(at: convert(event.locationInWindow, from: nil))
    }

    override func mouseExited(with event: NSEvent) {
        super.mouseExited(with: event)
        hideTableHover()
    }

    override func cursorUpdate(with event: NSEvent) {
        let point = convert(event.locationInWindow, from: nil)
        if columnDrag != nil || (canEditCanvas && tableHit(at: point, tolerance: Self.dividerTolerance)?.divider != nil) {
            NSCursor.resizeLeftRight.set()
        } else {
            super.cursorUpdate(with: event)
        }
    }

    override func scrollWheel(with event: NSEvent) {
        hideTableHover()
        super.scrollWheel(with: event)
    }

    private func tableHit(at point: CGPoint, tolerance: CGFloat = 0) -> (field: Field, frame: CGRect, divider: Int?)? {
        let origin = textContainerOrigin
        let local = CGPoint(x: point.x - origin.x, y: point.y - origin.y)
        guard let manager = textLayoutManager else { return nil }
        let fragment = manager.textLayoutFragment(for: local) as? GridFragment
        guard let fragment, let grid = GridFragment.stripe(in: fragment.textElement),
              let first = fragment.cellFrame(column: 0), let last = fragment.cellFrame(column: grid.columns - 1),
              local.y >= first.minY, local.y < first.maxY, local.x >= first.minX,
              local.x <= last.maxX + tolerance else { return nil }
        let column = (0..<grid.columns).first { local.x < first.minX + grid.edges[$0 + 1] } ?? grid.columns - 1
        guard let frame = fragment.cellFrame(column: column) else { return nil }
        let divider: Int?
        if abs(local.x - frame.maxX) <= tolerance { divider = column }
        else if column > 0, abs(local.x - frame.minX) <= tolerance { divider = column - 1 }
        else { divider = nil }
        return (Field(id: grid.id, row: grid.row, column: column),
                frame.offsetBy(dx: origin.x, dy: origin.y), divider)
    }

    private func updateTableHover(at point: CGPoint) {
        guard columnDrag == nil else { return }
        guard canEditCanvas, tableProjection != nil, let model,
              let hit = tableHit(at: point, tolerance: Self.dividerTolerance) else {
            if NSCursor.current == .resizeLeftRight { NSCursor.iBeam.set() }
            hideTableHover()
            return
        }
        if hit.divider != nil {
            NSCursor.resizeLeftRight.set()
            hideTableHover()
            return
        }
        NSCursor.iBeam.set()
        let size = NSSize(width: 19, height: max(14, min(18, hit.frame.height)))
        let x = max(hit.frame.minX, min(hit.frame.maxX, visibleRect.maxX) - size.width - Self.dividerTolerance)
        tableMenuButton.frame = CGRect(x: x, y: hit.frame.midY - size.height / 2, width: size.width, height: size.height)
        hoverTarget = TableTarget(field: hit.field, revision: model.revision)
        tableMenuButton.isHidden = false
    }

    func hideTableHover() {
        guard hoverTarget != nil else { return }
        hoverTarget = nil
        tableMenuButton.isHidden = true
    }

    @objc private func openTableHoverMenu() {
        guard let target = hoverTarget, canEditCanvas, let model, model.revision == target.revision,
              let rows = model.blocks.first(where: { $0.id == target.field.id })?.rows else { return }
        let location = NSPoint(x: tableMenuButton.frame.minX, y: tableMenuButton.frame.maxY)
        hideTableHover()
        let menu = NSMenu()
        menu.autoenablesItems = false
        addTableMenuItems(to: menu, target: target, rows: rows)
        menu.popUp(positioning: nil, at: location, in: self)
    }

    func beginColumnDrag(at point: CGPoint) -> Bool {
        guard canEditCanvas, let model, let hit = tableHit(at: point, tolerance: Self.dividerTolerance),
              let column = hit.divider, let hitColumn = hit.field.column,
              let table = model.blocks.first(where: { $0.id == hit.field.id }),
              let rows = table.rows, let columns = rows.first?.count, let manager = textLayoutManager else { return false }
        let widths = TableProjection.storedWidths(for: table, columns: columns)
        let edges = TableProjection.columnEdges(for: widths, fitting: layoutWidth)
        let id = table.id
        let first = Field(id: id, row: 0, column: 0)
        let last = Field(id: id, row: rows.count - 1, column: 0)
        let top = displayIndex(for: first).flatMap { manager.canvasCellFrame(at: $0, column: 0)?.minY }
        let bottom = displayRanges(for: last, includingPadding: true).last.flatMap {
            manager.canvasCellFrame(at: $0.location, column: 0)?.maxY
        }
        let minY = max(visibleRect.minY, top.map { $0 + textContainerOrigin.y } ?? hit.frame.minY)
        let maxY = min(visibleRect.maxY, bottom.map { $0 + textContainerOrigin.y } ?? hit.frame.maxY)
        guard minY < maxY else { return false }
        let drag = ColumnDrag(target: TableTarget(field: hit.field, revision: model.revision), pointerX: point.x,
                              originX: hit.frame.minX - edges[hitColumn],
                              widths: widths, column: column, guideRange: minY...maxY)
        columnDrag = drag
        hideTableHover()
        showResizeGuide(drag, width: widths[column])
        NSCursor.resizeLeftRight.set()
        return true
    }

    private func resizeWidth(_ drag: ColumnDrag, at x: CGFloat) -> Int {
        let available = Int(layoutWidth * TableProjection.twipsPerPoint)
        let original = drag.widths[drag.column]
        let extra = max(0, available - drag.widths.reduce(0, +))
        let maximum = min(TableProjection.maximumColumnWidth, original + extra)
        let delta = Int(((x - drag.pointerX) * TableProjection.twipsPerPoint).rounded())
        return max(TableProjection.minimumColumnWidth, min(maximum, original + delta))
    }

    private func showResizeGuide(_ drag: ColumnDrag, width: Int) {
        var widths = drag.widths
        widths[drag.column] = width
        let edge = TableProjection.columnEdges(for: widths, fitting: layoutWidth)[drag.column + 1]
        let frame = CGRect(x: drag.originX + edge - 0.5, y: drag.guideRange.lowerBound, width: 1,
                           height: drag.guideRange.upperBound - drag.guideRange.lowerBound)
        setNeedsDisplay(resizeGuide.union(frame).insetBy(dx: -2, dy: -2))
        resizeGuide = frame
    }

    private func cancelColumnDrag() {
        guard columnDrag != nil else { return }
        columnDrag = nil
        setNeedsDisplay(resizeGuide.insetBy(dx: -2, dy: -2))
        resizeGuide = .null
        NSCursor.iBeam.set()
    }

    override func mouseDragged(with event: NSEvent) {
        guard let drag = columnDrag else { super.mouseDragged(with: event); return }
        let x = convert(event.locationInWindow, from: nil).x
        showResizeGuide(drag, width: resizeWidth(drag, at: x))
    }

    override func mouseUp(with event: NSEvent) {
        guard let drag = columnDrag else { super.mouseUp(with: event); return }
        let width = resizeWidth(drag, at: convert(event.locationInWindow, from: nil).x)
        cancelColumnDrag()
        guard canEditCanvas, let model, model.revision == drag.target.revision,
              width != drag.widths[drag.column] else { return }
        model.apply([["type": "table_resize_column", "id": drag.target.field.id,
                      "column": drag.column, "width_twips": width]])
        refresh()
    }

    override func viewDidMoveToWindow() {
        super.viewDidMoveToWindow()
        if window != nil, let model, model.editorEpoch == editorEpoch {
            model.activeCanvas = self
            refresh()
        }
    }

    override func becomeFirstResponder() -> Bool {
        let result = super.becomeFirstResponder()
        if result, !projecting { announceSelection() }
        return result
    }

    override func resignFirstResponder() -> Bool {
        let result = super.resignFirstResponder()
        if result {
            cancelColumnDrag()
            hideTableHover()
            if indicatedCell != nil {
                indicatedCell = nil
                needsDisplay = true
            }
        }
        return result
    }

    override func draw(_ dirtyRect: NSRect) {
        super.draw(dirtyRect)
        if dirtyRect.intersects(resizeGuide) {
            NotesPalette.accent.setFill()
            NSBezierPath(rect: resizeGuide).fill()
        }
        guard window?.firstResponder === self, !hasMarkedText(), selectedRange().length == 0,
              let field = indicatedCell, let column = field.column, let manager = textLayoutManager else { return }
        let rectangles = displayRanges(for: field, includingPadding: true).compactMap { range in
            manager.canvasCellFrame(at: range.location, column: column)
        }
        guard let first = rectangles.first else { return }
        let indicator = rectangles.dropFirst().reduce(first) { $0.union($1) }
            .offsetBy(dx: textContainerOrigin.x, dy: textContainerOrigin.y).insetBy(dx: 0.5, dy: 0.5)
        if indicator.intersects(dirtyRect) {
            NotesPalette.accent.setStroke()
            NSBezierPath(rect: indicator).stroke()
        }
    }

    override func setMarkedText(_ string: Any, selectedRange: NSRange, replacementRange: NSRange) {
        guard isEditable else { return }
        hideTableHover()
        if compositionSelection == nil { compositionSelection = self.selectedRange() }
        inputDepth += 1
        super.setMarkedText(string, selectedRange: selectedRange, replacementRange: replacementRange)
        inputDepth -= 1
    }

    override func insertText(_ string: Any, replacementRange: NSRange) {
        let composed = compositionSelection != nil
        let selection = selectedRange()
        let range = replacementRange.location == NSNotFound ? selection : replacementRange
        if isEditable, !composed, range.length > 0,
           let text = (string as? NSAttributedString)?.string ?? (string as? String) {
            commit(range, text)
            return
        }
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
        guard inputDepth == 0, !hasMarkedText(), let before = compositionSelection else { return }
        compositionSelection = nil
        let change = TextChange(from: display.string, to: string)
        commit(change.range, change.replacement, before: before)
    }

    func textView(_ textView: NSTextView, shouldChangeTextIn affectedCharRange: NSRange,
                  replacementString: String?) -> Bool {
        if projecting || inputDepth > 0 || hasMarkedText() { return true }
        guard isEditable, let replacementString else { return false }
        commit(affectedCharRange, replacementString)
        return false
    }

    func refresh() {
        guard let model, model.editorEpoch == editorEpoch, !projecting, !hasMarkedText(), inputDepth == 0 else { return }
        isEditable = model.note?.deleted == false && !model.pending && !model.busy
        projecting = true
        defer { projecting = false }
        let previous = projection
        let old = selectedRange()
        let hasTables = model.blocks.contains { $0.rows != nil }
        let width = layoutWidth
        let widthChanged = hasTables && width != projectedWidth
        let documentChanged = projectedBlocks != model.blocks || projectedSort != model.checklistSort
        let previousStart = documentChanged || widthChanged ? position(at: old.location) : nil
        let previousEnd = documentChanged || widthChanged ? position(at: NSMaxRange(old)) : nil
        var updated = false
        if !isEditable || documentChanged || widthChanged {
            cancelColumnDrag()
            hideTableHover()
        }
        if documentChanged || widthChanged {
            if !widthChanged, hasTables == (tableProjection != nil), projectedSort == model.checklistSort,
               let storage = textContentStorage, let text = storage.textStorage,
               text.string.utf16.elementsEqual(display.string.utf16),
               let changed = changedParagraph(in: model.blocks), let content = changed.content,
               let update = previous.replacingParagraph(changed.id, with: content) {
                projection = update.projection
                let range = hasTables
                    ? tableProjection?.replaceParagraph(Field(id: changed.id), logical: update.projection, text: update.text)
                    : update.range
                if let range {
                    storage.performEditingTransaction { text.replaceCharacters(in: range, with: update.text) }
                } else {
                    tableProjection = TableProjection(logical: projection, blocks: model.blocks, width: width)
                    installDisplay()
                }
            } else {
                if documentChanged {
                    projection = CanvasProjection(blocks: model.blocks, sortChecklist: model.checklistSort,
                                                  image: model.image, linkTitle: model.linkTitle)
                }
                tableProjection = hasTables ? TableProjection(logical: projection, blocks: model.blocks, width: width) : nil
                installDisplay()
            }
            projectedBlocks = model.blocks
            projectedSort = model.checklistSort
            projectedWidth = width
            updated = true
        } else if !string.utf16.elementsEqual(display.string.utf16) {
            installDisplay()
            updated = true
        }

        if let restored = model.restoredSelection {
            model.restoredSelection = nil
            setSelectedRange(restore(restored))
            scrollRangeToVisible(selectedRange())
        } else if let focus = model.focus, let index = displayIndex(for: focus.field, offset: focus.offset) {
            setSelectedRange(NSRange(location: index, length: 0))
            if let window {
                model.focus = nil
                if window.firstResponder === self { scrollRangeToVisible(selectedRange()) }
                else {
                    DispatchQueue.main.async { [weak self, weak window] in
                        guard let self, let window, self.window === window, self.model?.activeCanvas === self else { return }
                        window.makeFirstResponder(self)
                        self.scrollRangeToVisible(self.selectedRange())
                    }
                }
            }
        } else if updated {
            func translate(_ index: Int, anchor: (field: Field, offset: Int)?) -> Int {
                guard let anchor, let from = previous.lines.first(where: { $0.field == anchor.field }),
                      let to = projection.lines.first(where: { $0.field == anchor.field }) else {
                    return min(index, display.length)
                }
                let change = TextChange(from: from.content.text, to: to.content.text)
                return displayIndex(for: to.field, offset: change.translate(anchor.offset)) ?? min(index, display.length)
            }
            let start = translate(old.location, anchor: previousStart)
            let end = translate(NSMaxRange(old), anchor: previousEnd)
            setSelectedRange(NSRange(location: min(start, end), length: abs(end - start)))
        }
        if updated { invalidateIntrinsicContentSize() }
        if updated || old != selectedRange() {
            DispatchQueue.main.async { [weak self] in self?.announceSelection() }
        }
    }

    private func installDisplay() {
        guard let storage = textContentStorage else { return }
        storage.performEditingTransaction { storage.textStorage?.setAttributedString(display) }
    }

    private func changedParagraph(in blocks: [Block]) -> Block? {
        guard let projectedBlocks, projectedBlocks.count == blocks.count else { return nil }
        var changed: Block?
        for (before, after) in zip(projectedBlocks, blocks) where before != after {
            guard changed == nil, before.id == after.id, before.kind == after.kind,
                  before.style == after.style, before.checked == after.checked, before.depth == after.depth,
                  before.content != nil, after.content != nil else { return nil }
            changed = after
        }
        return changed
    }

    private func commit(_ range: NSRange, _ replacement: String, before: NSRange? = nil) {
        guard isEditable, let model, model.editorEpoch == editorEpoch else { return }
        let change = if let tableProjection { tableProjection.edit(range, replacement: replacement) }
            else { projection.edit(range, replacement: replacement) }
        if let change, !change.operations.isEmpty {
            model.apply(change.operations, focus: change.focus, selectionBefore: before ?? selectedRange())
        }
        refresh()
        announceSelection()
    }

    // Route a selection spanning several cells or blocks as one operation batch.
    private func deleteSelection() -> Bool {
        let range = selectedRange()
        guard isEditable, !hasMarkedText(), range.length > 0 else { return false }
        commit(range, "")
        return true
    }

    override func deleteBackward(_ sender: Any?) {
        if !deleteSelection() { super.deleteBackward(sender) }
    }

    override func deleteForward(_ sender: Any?) {
        if !deleteSelection() { super.deleteForward(sender) }
    }

    override func deleteBackwardByDecomposingPreviousCharacter(_ sender: Any?) {
        if !deleteSelection() { super.deleteBackwardByDecomposingPreviousCharacter(sender) }
    }

    override func delete(_ sender: Any?) {
        if !deleteSelection() { super.delete(sender) }
    }

    override func cut(_ sender: Any?) {
        guard isEditable, !hasMarkedText(), selectedRange().length > 0 else { return }
        copy(sender)
        _ = deleteSelection()
    }

    override func writeSelection(to pasteboard: NSPasteboard, type: NSPasteboard.PasteboardType) -> Bool {
        if type == .string, let text = tableProjection?.clipboardText(for: selectedRange()) {
            return pasteboard.setString(text, forType: type)
        }
        return super.writeSelection(to: pasteboard, type: type)
    }

    func textViewDidChangeSelection(_ notification: Notification) {
        guard !projecting, inputDepth == 0, !hasMarkedText() else { return }
        announceSelection()
    }

    private func announceSelection() {
        guard window?.firstResponder === self, let model, model.editorEpoch == editorEpoch else { return }
        model.activeCanvas = self
        let line = selection(selectedRange()).first?.0
        if model.activeField != line?.field { model.activeField = line?.field }
        let cell = selectedRange().length == 0 && line?.field.row != nil ? line?.field : nil
        if cell != indicatedCell {
            indicatedCell = cell
            needsDisplay = true
        }
        let query = linkTarget()?.query
        if model.linkQuery != query { model.linkQuery = query }
    }

    private func linkTarget() -> (line: CanvasLine, range: NSRange, query: String)? {
        guard selectedRange().length == 0,
              let (line, span) = selection(selectedRange()).first, line.isBody else { return nil }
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
        guard let (line, range) = selection(selectedRange()).first, line.isBody else { return }
        let empty = ["text": ""]
        insertEmbed(["kind": "table", "rows": [[empty, empty], [empty, empty]]], line: line, span: range,
                    focusInTable: true)
    }

    private func insertEmbed(_ fields: [String: Any], line: CanvasLine, span: NSRange, focusInTable: Bool = false) {
        guard isEditable, !hasMarkedText() else { return }
        var block = fields
        let id = UUID().uuidString
        block["id"] = id
        let tail = UUID().uuidString
        let target = focusInTable ? Field(id: id, row: 0, column: 0) : Field(id: tail)
        model?.apply([["type": "insert_at", "id": line.field.id, "start": span.location,
                       "end": NSMaxRange(span), "block": block, "tail_id": tail]], focus: (target, 0))
        refresh()
    }

    func addTableDimension(_ field: Field, row addingRow: Bool) {
        guard isEditable, !hasMarkedText(), let model, model.editorEpoch == editorEpoch,
              let row = field.row, let column = field.column,
              let rows = model.blocks.first(where: { $0.id == field.id })?.rows,
              rows.indices.contains(row), rows[row].indices.contains(column) else { return }
        let target = Field(id: field.id, row: row + (addingRow ? 1 : 0), column: column + (addingRow ? 0 : 1))
        let operation: [String: Any] = addingRow
            ? ["type": "table_insert_row", "id": field.id, "after_row": row]
            : ["type": "table_insert_column", "id": field.id, "after_column": column]
        model.apply([operation], focus: (target, 0))
        refresh()
        window?.makeFirstResponder(self)
    }

    func removeTableDimension(_ field: Field, row removingRow: Bool) {
        guard isEditable, !hasMarkedText(), let model, model.editorEpoch == editorEpoch,
              let row = field.row, let column = field.column,
              let rows = model.blocks.first(where: { $0.id == field.id })?.rows,
              rows.indices.contains(row), rows[row].indices.contains(column) else { return }
        let size = removingRow ? rows.count : rows[row].count
        guard size > 1 else { return }
        let target = Field(id: field.id, row: removingRow ? min(row, size - 2) : row,
                           column: removingRow ? column : min(column, size - 2))
        let operation: [String: Any] = removingRow
            ? ["type": "table_remove_row", "id": field.id, "row": row]
            : ["type": "table_remove_column", "id": field.id, "column": column]
        model.apply([operation], focus: (target, 0))
        refresh()
        window?.makeFirstResponder(self)
    }

    func format(_ style: String) {
        guard isEditable, !hasMarkedText() else { return }
        model?.apply(selection(selectedRange()).compactMap { line, range in
            guard !line.isEmbed, range.length > 0 else { return nil }
            var operation: [String: Any] = ["type": "format", "id": line.field.id, "style": style,
                                           "start": range.location, "end": NSMaxRange(range)]
            if let row = line.field.row, let column = line.field.column {
                operation["cell"] = ["row": row, "column": column]
            }
            return operation
        })
    }

    func paragraphStyle(_ style: String?) {
        guard isEditable, !hasMarkedText() else { return }
        model?.apply(selection(selectedRange()).compactMap { line, _ in
            guard line.isBody else { return nil }
            var operation: [String: Any] = ["type": "paragraph_style", "id": line.field.id,
                                           "checklist": style == "checklist"]
            if let style, style != "checklist" { operation["style"] = style }
            return operation
        })
        refresh()
        window?.makeFirstResponder(self)
    }

    func find(_ query: String, afterSelection: Bool) -> Bool {
        guard let model else { return false }
        struct Match: Decodable { let start: Int; let end: Int }
        func displayPosition(_ position: Int) -> Int? {
            guard let index = projection.lineIndex(at: position) else { return nil }
            let line = projection.lines[index]
            guard let start = displayIndex(for: line.field, offset: line.offset(position)) else { return nil }
            return start - max(0, line.textStart - position)
        }
        guard let matches: [Match] = try? model.call("find_in_text", ["text": projection.display.string, "query": query]),
              let range = matches.lazy.compactMap({ [tableProjection, projection] match -> NSRange? in
                  guard let start = displayPosition(match.start), let end = displayPosition(match.end), end >= start else {
                      return nil
                  }
                  let range = NSRange(location: start, length: end - start)
                  if let tableProjection {
                      let expected = projection.selection(NSRange(location: match.start, length: match.end - match.start))
                          .filter { $0.1.length > 0 }
                      let visible = tableProjection.selection(range).filter { $0.1.length > 0 }
                      guard expected.elementsEqual(visible, by: { $0.0.field == $1.0.field && $0.1 == $1.1 }) else {
                          return nil
                      }
                  }
                  return range
              }).first(where: { !afterSelection || $0.location >= NSMaxRange(selectedRange()) }) else { return false }
        window?.makeFirstResponder(self)
        setSelectedRange(range)
        scrollRangeToVisible(range)
        return true
    }

    override func paste(_ sender: Any?) {
        guard isEditable, !hasMarkedText() else { return }
        if let image = NSImage(pasteboard: .general), let tiff = image.tiffRepresentation,
           let bitmap = NSBitmapImageRep(data: tiff), let png = bitmap.representation(using: .png, properties: [:]),
           let (line, range) = selection(selectedRange()).first, line.isBody,
           selection(selectedRange()).count == 1 {
            model?.pasteImage(png, block: line.field.id, start: range.location, end: NSMaxRange(range))
            refresh()
        } else { pasteAsPlainText(sender) }
    }

    override func pasteAsPlainText(_ sender: Any?) {
        guard isEditable, !hasMarkedText(), let text = NSPasteboard.general.string(forType: .string) else { return }
        commit(selectedRange(), text)
    }

    override func keyDown(with event: NSEvent) {
        if event.keyCode == 53, columnDrag != nil { cancelColumnDrag(); return }
        hideTableHover()
        let modifiers = event.modifierFlags.intersection(.deviceIndependentFlagsMask)
        if !hasMarkedText(), modifiers.contains(.command) {
            switch event.charactersIgnoringModifiers?.lowercased() {
            case "z": model?.history(redo: modifiers.contains(.shift)); return
            case "b": format("bold"); return
            case "i": format("italic"); return
            case "u": format("underline"); return
            case "l" where modifiers.contains(.shift):
                if isEditable, selectedRange().length == 0,
                   let (line, _) = selection(selectedRange()).first, line.kind == "checklist" {
                    model?.apply([["type": "toggle", "id": line.field.id]])
                } else { paragraphStyle("checklist") }
                return
            case "k" where isEditable && selection(selectedRange()).first?.0.isBody == true: commit(selectedRange(), ">>"); return
            default: break
            }
        }
        if isEditable, !hasMarkedText(), modifiers.contains(.shift), [36, 76].contains(event.keyCode),
           let (line, range) = selection(selectedRange()).first, line.isList,
           selection(selectedRange()).count == 1 {
            model?.apply([line.field.replace(range, "\n")], focus: (line.field, range.location + 1))
            return
        }
        if isEditable, !hasMarkedText(), event.keyCode == 48,
           let (line, _) = selection(selectedRange()).first, line.kind == "checklist" {
            model?.apply([["type": "indent", "id": line.field.id, "delta": modifiers.contains(.shift) ? -1 : 1]])
            return
        }
        super.keyDown(with: event)
    }

    override func mouseDown(with event: NSEvent) {
        let point = convert(event.locationInWindow, from: nil)
        if beginColumnDrag(at: point) { return }
        hideTableHover()
        super.mouseDown(with: event)
        let location = characterIndexForInsertion(at: convert(event.locationInWindow, from: nil))
        guard selectedRange().length == 0, let line = line(at: location),
              let textStart = displayIndex(for: line.field) else { return }
        if isEditable, line.kind == "checklist", location == textStart - line.prefix.utf16.count {
            model?.apply([["type": "toggle", "id": line.field.id]])
        } else if location < textStart {
            setSelectedRange(NSRange(location: textStart, length: 0))
        }
    }

    func textView(_ textView: NSTextView, clickedOnLink link: Any, at charIndex: Int) -> Bool {
        guard let line = line(at: charIndex), let block = model?.blocks.first(where: { $0.id == line.field.id }),
              let id = block.note_id else { return false }
        model?.open(id)
        return true
    }

    override func menu(for event: NSEvent) -> NSMenu? {
        let menu = super.menu(for: event) ?? NSMenu()
        let point = convert(event.locationInWindow, from: nil)
        if let hit = tableHit(at: point), canEditCanvas, let model,
           let rows = model.blocks.first(where: { $0.id == hit.field.id })?.rows {
            menu.addItem(.separator())
            let target = TableTarget(field: hit.field, revision: model.revision)
            addTableMenuItems(to: menu, target: target, rows: rows)
            addTableArrangementItems(to: menu, target: target, rows: rows)
            return menu
        }
        let position = characterIndexForInsertion(at: point)
        guard let line = line(at: position), let block = model?.blocks.first(where: { $0.id == line.field.id }) else {
            return menu
        }
        if let id = block.note_id {
            let item = NSMenuItem(title: "Mở ghi chú", action: #selector(openLinkedNote(_:)), keyEquivalent: "")
            item.target = self
            item.representedObject = id
            menu.addItem(item)
        }
        if canEditCanvas, line.isEmbed {
            menu.addItem(.separator())
            let item = NSMenuItem(title: "Gỡ khối", action: #selector(applyMenuOperation(_:)), keyEquivalent: "")
            item.target = self
            item.representedObject = ["type": "remove_embed", "id": block.id]
            menu.addItem(item)
        }
        return menu
    }

    private func addTableMenuItems(to menu: NSMenu, target: TableTarget, rows: [[RichText]]) {
        guard let row = target.field.row, let column = target.field.column,
              rows.indices.contains(row), rows[row].indices.contains(column) else { return }
        let titles = ["Thêm hàng sau", "Thêm cột sau", "Xóa hàng", "Xóa cột"]
        let enabled = [true, true, rows.count > 1, rows[row].count > 1]
        for (index, title) in titles.enumerated() {
            if index == 2 { menu.addItem(.separator()) }
            let action = enabled[index] ? #selector(applyTableMenuItem(_:)) : nil
            let item = NSMenuItem(title: title, action: action, keyEquivalent: "")
            item.target = self
            item.tag = index
            item.isEnabled = enabled[index]
            item.representedObject = target
            menu.addItem(item)
        }
    }

    private func addTableArrangementItems(to menu: NSMenu, target: TableTarget, rows: [[RichText]]) {
        guard let row = target.field.row, let column = target.field.column else { return }
        menu.addItem(.separator())
        func add(_ title: String, _ type: String, fields: [String: Int] = [:]) {
            var operation: [String: Any] = fields
            operation["id"] = target.field.id
            operation["type"] = type
            let item = NSMenuItem(title: title, action: #selector(applyMenuOperation(_:)), keyEquivalent: "")
            item.target = self
            item.representedObject = operation
            menu.addItem(item)
        }
        if row > 0 { add("Chuyển hàng lên", "table_move_row", fields: ["from": row, "to": row - 1]) }
        if row + 1 < rows.count { add("Chuyển hàng xuống", "table_move_row", fields: ["from": row, "to": row + 1]) }
        if column > 0 { add("Chuyển cột sang trái", "table_move_column", fields: ["from": column, "to": column - 1]) }
        if column + 1 < rows[row].count {
            add("Chuyển cột sang phải", "table_move_column", fields: ["from": column, "to": column + 1])
        }
        add("Gỡ khối", "remove_embed")
    }

    @objc private func applyTableMenuItem(_ sender: NSMenuItem) {
        guard canEditCanvas, let model, let target = sender.representedObject as? TableTarget,
              model.revision == target.revision else { return }
        if sender.tag < 2 { addTableDimension(target.field, row: sender.tag == 0) }
        else { removeTableDimension(target.field, row: sender.tag == 2) }
    }

    @objc private func openLinkedNote(_ sender: NSMenuItem) {
        if let id = sender.representedObject as? String { model?.open(id) }
    }

    @objc private func applyMenuOperation(_ sender: NSMenuItem) {
        if canEditCanvas, let operation = sender.representedObject as? [String: Any] {
            model?.apply([operation])
        }
    }
}

private final class CanvasAttachment: NSTextAttachment {
    init(image: NSImage?) {
        super.init(data: nil, ofType: nil)
        let thumbnail: NSImage
        if let image {
            thumbnail = image
        } else {
            let text = NSAttributedString(string: "Ảnh đính kèm chưa khả dụng", attributes: [
                .font: NSFont.systemFont(ofSize: CanvasProjection.bodyFontSize),
                .foregroundColor: NSColor.linkColor
            ])
            let size = text.size()
            thumbnail = NSImage(size: size, flipped: false) { rect in
                text.draw(in: rect)
                return true
            }
        }
        thumbnail.accessibilityDescription = image == nil ? "Ảnh đính kèm chưa khả dụng" : "Ảnh đính kèm"
        self.image = thumbnail
    }

    required init?(coder: NSCoder) { nil }
    override func attachmentBounds(for attributes: [NSAttributedString.Key: Any], location: any NSTextLocation,
                                   textContainer: NSTextContainer?, proposedLineFragment lineFragment: CGRect,
                                   position: CGPoint) -> CGRect {
        guard let size = image?.size, size.width > 0, size.height > 0 else { return .zero }
        let scale = min(1, max(1, lineFragment.width) / size.width, 430 / size.height)
        return CGRect(x: 0, y: 0, width: size.width * scale, height: size.height * scale)
    }
}

private final class CanvasScrollView: NSScrollView {
    private var lastVisibleOrigin = NSPoint.zero

    override func reflectScrolledClipView(_ clipView: NSClipView) {
        super.reflectScrolledClipView(clipView)
        if clipView.bounds.origin != lastVisibleOrigin {
            lastVisibleOrigin = clipView.bounds.origin
            (documentView as? CanvasTextView)?.hideTableHover()
        }
    }
}

struct NoteCanvas: NSViewRepresentable {
    @ObservedObject var model: LibraryModel

    func makeNSView(context: Context) -> NSScrollView {
        Self.makeScrollView(model: model)
    }

    static func makeScrollView(model: LibraryModel, frame: CGRect = .zero) -> NSScrollView {
        let scroll = CanvasScrollView(frame: frame)
        scroll.hasVerticalScroller = true
        scroll.drawsBackground = false
        let view = Self.makeTextView(model: model)
        view.frame = scroll.contentView.bounds
        view.isVerticallyResizable = true
        view.autoresizingMask = [.width]
        view.textContainer?.widthTracksTextView = true
        scroll.documentView = view
        return scroll
    }

    static func makeTextView(model: LibraryModel) -> CanvasTextView {
        let view = CanvasTextView(usingTextLayoutManager: true)
        view.engineVerification = TextKit2Verification(view: view)
        view.textLayoutManager?.delegate = view
        view.model = model
        view.editorEpoch = model.editorEpoch
        view.delegate = view
        view.drawsBackground = false
        view.isRichText = true
        view.importsGraphics = false
        view.allowsUndo = false
        view.isAutomaticQuoteSubstitutionEnabled = false
        view.isAutomaticDashSubstitutionEnabled = false
        view.isAutomaticTextReplacementEnabled = false
        view.font = .systemFont(ofSize: CanvasProjection.bodyFontSize)
        view.textContainerInset = NSSize(width: 4, height: 18)
        view.textContainer?.widthTracksTextView = false
        view.textContainer?.size = CGSize(width: 720, height: CGFloat.greatestFiniteMagnitude)
        view.setAccessibilityLabel("Nội dung ghi chú")
        return view
    }

    func updateNSView(_ view: NSScrollView, context: Context) {
        (view.documentView as? CanvasTextView)?.refresh()
    }
}
