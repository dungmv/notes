import AppKit
import CoreText

struct TableProjection {
    private struct Span {
        let field: Field
        var display: NSRange
        let source: NSRange
        var padding = false
        var prefixLength = 0

        func offset(at position: Int) -> Int {
            source.location + min(max(position - display.location, 0), source.length)
        }
    }

    let columnWidths: [String: [Int]]
    private var logical: CanvasProjection
    private var spans: [Span] = []
    private let value = NSMutableAttributedString()
    var display: NSAttributedString { value }
    static let grid = NSAttributedString.Key("NotesTextKit2TableGrid")
    static let inset: CGFloat = 8
    static let defaultColumnWidth = 2000
    static let minimumColumnWidth = 600
    static let maximumColumnWidth = 30000
    static let twipsPerPoint: CGFloat = 15

    static func storedWidths(for block: Block, columns: Int) -> [Int] {
        if let widths = block.column_widths_twips, widths.count == columns { return widths }
        return Array(repeating: defaultColumnWidth, count: columns)
    }

    static func columnEdges(for widths: [Int], fitting available: CGFloat) -> [CGFloat] {
        let total = CGFloat(widths.reduce(0, +)) / twipsPerPoint
        let minimum = CGFloat(minimumColumnWidth) / twipsPerPoint
        let base = min(minimum, available / CGFloat(widths.count))
        let stretch = total - minimum * CGFloat(widths.count)
        let remaining = max(0, available - base * CGFloat(widths.count))
        let scale = stretch > 0 ? min(1, remaining / stretch) : 0
        var edges: [CGFloat] = [0]
        var edge: CGFloat = 0
        for width in widths {
            edge += base + scale * (CGFloat(width) / twipsPerPoint - minimum)
            edges.append(edge)
        }
        return edges
    }

    init(logical: CanvasProjection, blocks: [Block], width: CGFloat) {
        self.logical = logical
        let source = logical.display.string as NSString
        let groupedLines = Dictionary(grouping: logical.lines, by: { $0.field.id })
        let tables = Dictionary(uniqueKeysWithValues: blocks.filter { $0.rows != nil }.map { ($0.id, $0) })
        columnWidths = tables.compactMapValues { $0.column_widths_twips }
        var previous: String?
        for line in logical.lines {
            let id = line.field.id
            guard id != previous else { continue }
            previous = id
            let lines = groupedLines[id] ?? []
            if let table = tables[id], let rows = table.rows, let columns = rows.first?.count, columns > 0 {
                let edges = Self.columnEdges(for: Self.storedWidths(for: table, columns: columns), fitting: width)
                let style = NSMutableParagraphStyle()
                style.lineBreakMode = .byClipping
                style.baseWritingDirection = .leftToRight
                style.tabStops = (1..<columns).map {
                    NSTextTab(textAlignment: .left, location: edges[$0] + Self.inset, options: [:])
                }
                style.firstLineHeadIndent = Self.inset
                let font = NSFont.systemFont(ofSize: CanvasProjection.bodyFontSize)
                let base: [NSAttributedString.Key: Any] = [.font: font, .foregroundColor: NSColor.labelColor,
                                                           .paragraphStyle: style]
                for (row, cells) in rows.enumerated() {
                    let cellLines = lines.filter { $0.field.row == row }
                    let slices = cellLines.enumerated().map { column, line in
                        let columnWidth = edges[column + 1] - edges[column]
                        let range = NSRange(location: line.textStart, length: line.end - line.textStart)
                        return chunks(logical.display.attributedSubstring(from: range), width: max(1, columnWidth - 2 * Self.inset))
                    }
                    let count = slices.map(\.count).max() ?? 0
                    for index in 0..<count {
                        let start = value.length
                        for column in cells.indices {
                            if column > 0 { value.append(NSAttributedString(string: "\t", attributes: base)) }
                            let line = cellLines[column]
                            let position = value.length
                            guard slices[column].indices.contains(index) else {
                                spans.append(Span(field: line.field, display: NSRange(location: position, length: 0),
                                                  source: NSRange(location: line.content.text.utf16.count, length: 0),
                                                  padding: true))
                                value.append(NSAttributedString(string: "\u{00A0}", attributes: base))
                                continue
                            }
                            let span = slices[column][index]
                            if span.length == 0 {
                                value.append(NSAttributedString(string: "\u{00A0}", attributes: base))
                            } else {
                                let contents = NSMutableAttributedString(attributedString: logical.display.attributedSubstring(
                                    from: NSRange(location: line.textStart + span.location, length: span.length)))
                                if (contents.string as NSString).hasSuffix("\u{2028}") {
                                    contents.replaceCharacters(in: NSRange(location: contents.length - 1, length: 1),
                                                               with: "\u{200B}")
                                }
                                value.append(contents)
                            }
                            spans.append(Span(field: line.field, display: NSRange(location: position, length: span.length),
                                              source: span))
                        }
                        value.append(NSAttributedString(string: "\n", attributes: base))
                        let range = NSRange(location: start, length: value.length - start)
                        value.addAttribute(.paragraphStyle, value: style, range: range)
                        value.addAttribute(Self.grid, value: GridStripe(id: id, row: row, edges: edges,
                                                                        first: index == 0, last: index == count - 1),
                                           range: range)
                    }
                }
            } else {
                let length = line.end - line.textStart
                spans.append(Span(field: line.field, display: NSRange(location: value.length + line.prefix.utf16.count,
                                                                       length: length),
                                  source: NSRange(location: 0, length: length), prefixLength: line.prefix.utf16.count))
                let lengthWithSeparator = min(line.end + 1, source.length) - line.start
                value.append(logical.display.attributedSubstring(from: NSRange(location: line.start, length: lengthWithSeparator)))
            }
        }
    }

    private func chunks(_ contents: NSAttributedString, width: CGFloat) -> [NSRange] {
        let text = contents.string as NSString
        let typesetter = CTTypesetterCreateWithAttributedString(contents)
        var ranges: [NSRange] = []
        var start = 0
        while start < text.length {
            let breakIndex = text.range(of: "\u{2028}", range: NSRange(location: start, length: text.length - start)).location
            let end = breakIndex == NSNotFound ? text.length : breakIndex + 1
            let suggested = CTTypesetterSuggestLineBreak(typesetter, start, width)
            let cluster = text.rangeOfComposedCharacterSequence(at: start)
            let length = min(end - start, max(cluster.length, suggested))
            ranges.append(NSRange(location: start, length: length))
            start += length
        }
        if text.length == 0 || text.hasSuffix("\u{2028}") { ranges.append(NSRange(location: text.length, length: 0)) }
        return ranges
    }

    func position(at index: Int) -> (field: Field, offset: Int)? {
        guard index != NSNotFound, index >= 0, index <= display.length,
              let span = spans.last(where: { $0.display.location - $0.prefixLength <= index }) ?? spans.first else { return nil }
        return (span.field, span.offset(at: index))
    }

    func index(field: Field, offset: Int) -> Int? {
        guard let span = spans.last(where: { !$0.padding && $0.field == field && $0.source.location <= offset }) else {
            return nil
        }
        return span.display.location + min(offset - span.source.location, span.source.length)
    }

    func displayRanges(for field: Field, includingPadding: Bool) -> [NSRange] {
        spans.filter { $0.field == field && (includingPadding || !$0.padding) }.map(\.display)
    }

    mutating func replaceParagraph(_ field: Field, logical updated: CanvasProjection,
                                   text: NSAttributedString) -> NSRange? {
        guard let index = spans.firstIndex(where: { $0.field == field }) else { return nil }
        let span = spans[index]
        let range = NSRange(location: span.display.location - span.prefixLength,
                            length: span.prefixLength + span.display.length)
        let delta = text.length - range.length
        logical = updated
        value.replaceCharacters(in: range, with: text)
        spans[index] = Span(field: field, display: NSRange(location: span.display.location, length: span.display.length + delta),
                            source: NSRange(location: 0, length: span.source.length + delta), prefixLength: span.prefixLength)
        if delta != 0 {
            for next in spans.indices.dropFirst(index + 1) { spans[next].display.location += delta }
        }
        return range
    }

    private func selectedSpans(in selected: NSRange) -> [Field: NSRange] {
        var visible: [Field: NSRange] = [:]
        for span in spans {
            let clipped = NSIntersectionRange(selected, span.display)
            guard clipped.length > 0 else { continue }
            let part = NSRange(location: span.offset(at: clipped.location), length: clipped.length)
            visible[span.field] = visible[span.field].map { NSUnionRange($0, part) } ?? part
        }
        return visible
    }

    func selection(_ range: NSRange) -> [(CanvasLine, NSRange)] {
        guard let anchor = position(at: range.location) else { return [] }
        let visible = selectedSpans(in: range)
        if visible.isEmpty, let line = logical.lines.first(where: { $0.field == anchor.field }) {
            return [(line, NSRange(location: anchor.offset, length: 0))]
        }
        return logical.lines.compactMap { line in visible[line.field].map { (line, $0) } }
    }

    func clipboardText(for range: NSRange) -> String? {
        let visible = selectedSpans(in: range)
        guard visible.keys.contains(where: { $0.row != nil }) else { return nil }
        var result = ""
        var previous: Field?
        for line in logical.lines {
            let field = line.field
            let includesEmptyCell = field.row != nil && line.content.text.isEmpty
                && index(field: field, offset: 0).map { NSLocationInRange($0, range) } == true
            guard let part = visible[field] ?? (includesEmptyCell ? NSRange(location: 0, length: 0) : nil) else {
                continue
            }
            if let previous {
                result += field.id == previous.id && field.row == previous.row ? "\t" : "\n"
            }
            if !line.prefix.isEmpty, let offset = index(field: field, offset: 0),
               range.location <= offset - line.prefix.utf16.count {
                result += line.prefix
            }
            result += (line.content.text as NSString).substring(with: part)
            previous = field
        }
        return result
    }

    func edit(_ selected: NSRange, replacement: String) -> (operations: [[String: Any]], focus: (Field, Int)?)? {
        guard let anchor = position(at: selected.location),
              let end = position(at: NSMaxRange(selected)),
              let first = logical.lines.first(where: { $0.field == anchor.field }),
              let last = logical.lines.first(where: { $0.field == end.field }) else { return nil }
        let start = first.textStart + anchor.offset
        let finish = last.textStart + end.offset
        if selected.length == 0 { return logical.edit(NSRange(location: start, length: 0), replacement: replacement) }

        let visible = selectedSpans(in: selected)
        if start <= finish {
            let logicalSelection = NSRange(location: start, length: finish - start)
            let expected = logical.selection(logicalSelection).filter { $0.1.length > 0 }
            if expected.count == visible.count && expected.allSatisfy({ visible[$0.0.field] == $0.1 }) {
                return logical.edit(logicalSelection, replacement: replacement)
            }
        }
        // A screen-order selection can cross a wrapped row in a different order from storage.
        // Update only characters intersecting that selection.
        let operations = logical.lines.compactMap { line -> [String: Any]? in
            let inserted = line.field == anchor.field ? replacement : ""
            let range = visible[line.field] ?? NSRange(location: anchor.offset, length: 0)
            guard visible[line.field] != nil || !inserted.isEmpty else { return nil }
            return line.field.replace(range, inserted)
        }
        return (operations, (anchor.field, anchor.offset + replacement.utf16.count))
    }

    final class GridStripe: NSObject {
        let id: String
        let row: Int
        let edges: [CGFloat]
        var columns: Int { edges.count - 1 }
        let first: Bool
        let last: Bool

        init(id: String, row: Int, edges: [CGFloat], first: Bool, last: Bool) {
            self.id = id
            self.row = row
            self.edges = edges
            self.first = first
            self.last = last
        }
    }
}

final class GridFragment: NSTextLayoutFragment {
    static func stripe(in element: NSTextElement?) -> TableProjection.GridStripe? {
        guard let paragraph = element as? NSTextParagraph, paragraph.attributedString.length > 0 else { return nil }
        return paragraph.attributedString.attribute(TableProjection.grid, at: 0, effectiveRange: nil)
            as? TableProjection.GridStripe
    }

    private var gridOriginX: CGFloat { textLayoutManager?.textContainer?.lineFragmentPadding ?? 0 }

    private var gridHeight: CGFloat {
        // The last fragment can contain the extra insertion line after the table.
        textLineFragments.last(where: { $0.characterRange.length > 0 })?.typographicBounds.maxY
            ?? layoutFragmentFrame.height
    }

    func cellFrame(column: Int) -> CGRect? {
        guard let grid = Self.stripe(in: textElement), (0..<grid.columns).contains(column) else { return nil }
        return CGRect(x: gridOriginX + grid.edges[column], y: layoutFragmentFrame.minY,
                      width: grid.edges[column + 1] - grid.edges[column], height: gridHeight)
    }

    override func draw(at point: CGPoint, in context: CGContext) {
        super.draw(at: point, in: context)
        guard let grid = Self.stripe(in: textElement) else { return }
        let x = point.x + gridOriginX - layoutFragmentFrame.minX
        let right = x + (grid.edges.last ?? 0)
        let top = point.y
        let bottom = top + gridHeight
        context.saveGState()
        context.setStrokeColor(NSColor.separatorColor.cgColor)
        context.setLineWidth(1)
        for offset in grid.edges {
            let edge = x + offset
            context.move(to: CGPoint(x: edge, y: top))
            context.addLine(to: CGPoint(x: edge, y: bottom))
        }
        if grid.first {
            context.move(to: CGPoint(x: x, y: top))
            context.addLine(to: CGPoint(x: right, y: top))
        }
        if grid.last {
            context.move(to: CGPoint(x: x, y: bottom))
            context.addLine(to: CGPoint(x: right, y: bottom))
        }
        context.strokePath()
        context.restoreGState()
    }

    override var renderingSurfaceBounds: CGRect {
        let bounds = super.renderingSurfaceBounds
        guard let grid = Self.stripe(in: textElement) else { return bounds }
        return bounds.union(CGRect(x: gridOriginX - layoutFragmentFrame.minX - 1, y: -1,
                                   width: (grid.edges.last ?? 0) + 2,
                                   height: gridHeight + 2))
    }
}

extension NSTextLayoutManager {
    func canvasCellFrame(at index: Int, column: Int) -> CGRect? {
        guard let content = textContentManager,
              let start = content.location(documentRange.location, offsetBy: index),
              let end = content.location(start, offsetBy: 1),
              let range = NSTextRange(location: start, end: end) else { return nil }
        ensureLayout(for: range)
        return (textLayoutFragment(for: start) as? GridFragment)?.cellFrame(column: column)
    }

    func canvasRects(for range: NSRange) -> [CGRect] {
        guard let content = textContentManager,
              let start = content.location(documentRange.location, offsetBy: range.location),
              let end = content.location(start, offsetBy: range.length),
              let textRange = NSTextRange(location: start, end: end) else { return [] }
        ensureLayout(for: textRange)
        var rectangles: [CGRect] = []
        enumerateTextSegments(in: textRange, type: .standard, options: [.rangeNotRequired]) { _, rect, _, _ in
            rectangles.append(rect)
            return true
        }
        return rectangles
    }
}
