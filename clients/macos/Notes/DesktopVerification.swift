import AppKit
import NotesCore

@MainActor
final class TextKit2Verification: NSObject {
    private weak var view: NSTextView?
    private var switchedLayoutManager = false

    init(view: NSTextView) {
        self.view = view
        super.init()
        NotificationCenter.default.addObserver(self, selector: #selector(willSwitchLayoutManager(_:)),
                                               name: NSTextView.willSwitchToNSLayoutManagerNotification,
                                               object: view)
    }

    @objc private func willSwitchLayoutManager(_ notification: Notification) {
        switchedLayoutManager = true
    }

    func check(_ stage: String) throws {
        if switchedLayoutManager {
            throw NoteError(message: "TextKit 2 chuyển sang TextKit 1 ở bước \(stage).", code: "textkit_fallback")
        }
        guard view?.textLayoutManager != nil else {
            throw NoteError(message: "Thiếu NSTextLayoutManager ở bước \(stage).", code: "textkit_inactive")
        }
    }
}

enum DesktopVerification {
    @MainActor
    static func verifyLongNote() throws {
        let root = FileManager.default.temporaryDirectory.appendingPathComponent("notes-macos-long-" + UUID().uuidString)
        try FileManager.default.createDirectory(at: root, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let fixture = root.appendingPathComponent("fixture", isDirectory: true)
        try FileManager.default.createDirectory(at: fixture, withIntermediateDirectories: true)
        let text = (0..<2_000).map { "Đoạn \($0) · tiếng Việt 😀 · dữ liệu ghi chú dài." }.joined(separator: "\n\n")
        try text.write(to: fixture.appendingPathComponent("long.md"), atomically: true, encoding: .utf8)

        let session = try DesktopSession.open(path: root.appendingPathComponent("store").path, key: nil)
        let imported: [String] = try request(session, "import_folder", ["path": fixture.path, "format": "markdown"])
        let note = try required(imported.first, "fixture ghi chú dài")
        let model = LibraryModel(root: root, session: session)
        let clock = ContinuousClock()
        let viewport = CGRect(x: 0, y: 0, width: 720, height: 500)
        let window = NSWindow(contentRect: viewport, styleMask: [.borderless], backing: .buffered, defer: false)
        window.isReleasedWhenClosed = false
        defer { window.close() }
        let openedAt = clock.now
        model.open(note)
        let scroll = NoteCanvas.makeScrollView(model: model, frame: viewport)
        window.contentView = scroll
        let view = try required(scroll.documentView as? CanvasTextView, "editor ghi chú dài")
        let open = openedAt.duration(to: clock.now)
        let frame = try required(scroll.bitmapImageRepForCachingDisplay(in: scroll.bounds), "bitmap viewport")
        // Render the viewport synchronously without involving the window server's presentation timing.
        func drawViewport() { scroll.cacheDisplay(in: scroll.bounds, to: frame) }
        drawViewport()
        let firstFrame = openedAt.duration(to: clock.now)
        let engine = try required(view.engineVerification, "Bộ theo dõi TextKit 2.")
        try engine.check("mở ghi chú dài")
        let manager = try required(view.textLayoutManager, "layout TextKit 2")
        let layoutAt = clock.now
        manager.ensureLayout(for: manager.documentRange)
        let layout = layoutAt.duration(to: clock.now)
        let baseline = model.blocks
        try check(baseline.count == 2_000, "Fixture có đủ 2.000 block.")
        let middle = baseline.count / 2
        let original = try required(baseline[middle].content?.text, "đoạn giữa fixture")
        var acknowledged: ContinuousClock.Instant?
        model.onEditAcknowledged = { acknowledged = clock.now }
        func ms(_ duration: Duration) -> Double {
            let (seconds, attoseconds) = duration.components
            return Double(seconds) * 1_000 + Double(attoseconds) / 1e15
        }

        func summary(_ values: [Double]) -> String {
            let sorted = values.sorted()
            func percentile(_ p: Double) -> Double { sorted[Int(ceil(p * Double(sorted.count))) - 1] }
            return String(format: "p50=%.2f ms p95=%.2f ms (n=%d)", percentile(0.5), percentile(0.95), sorted.count)
        }
        func measure(_ label: String, prepare: () throws -> Void, edit: () -> Void,
                     validate: () throws -> Void) throws {
            var ackSamples: [Double] = []
            var projectionSamples: [Double] = []
            var editSamples: [Double] = []
            var layoutSamples: [Double] = []
            var drawSamples: [Double] = []
            for index in 0..<45 {
                try prepare()
                acknowledged = nil
                let started = clock.now
                edit()
                let projected = clock.now
                let ack = try required(acknowledged, "Thiếu ACK cho \(label).")
                manager.ensureLayout(for: manager.documentRange)
                let laidOut = clock.now
                drawViewport()
                let drawn = clock.now
                try check(!model.pending && view.string.utf16.elementsEqual(view.display.string.utf16),
                          "Nội dung, UTF-16 và trạng thái lưu của \(label).")
                try engine.check(label)
                try validate()
                if index >= 5 {
                    ackSamples.append(ms(started.duration(to: ack)))
                    projectionSamples.append(ms(ack.duration(to: projected)))
                    editSamples.append(ms(started.duration(to: projected)))
                    layoutSamples.append(ms(projected.duration(to: laidOut)))
                    drawSamples.append(ms(laidOut.duration(to: drawn)))
                }
                model.history(redo: false)
            }
            print("\(label): input → ACK \(summary(ackSamples)); ACK → projection \(summary(projectionSamples))")
            print("  Input → projection \(summary(editSamples)); layout \(summary(layoutSamples)); viewport draw \(summary(drawSamples))")
        }
        func selectEnd(of field: Field) throws {
            let line = try required(view.projection.lines.first { $0.field == field }, "Dòng đo \(field).")
            let index = try required(view.displayIndex(for: field, offset: line.content.text.utf16.count), "Vị trí dòng đo.")
            view.setSelectedRange(NSRange(location: index, length: 0))
            view.scrollRangeToVisible(view.selectedRange())
        }
        func edit(_ text: String) { view.insertText(text, replacementRange: NSRange(location: NSNotFound, length: 0)) }

        print("Fixture: \(text.utf8.count) UTF-8 bytes, \(baseline.count) blocks")
        print(String(format: "Open and project: %.2f ms; first viewport draw: %.2f ms; remaining full layout: %.2f ms",
                     ms(open), ms(firstFrame), ms(layout)))
        let paragraph = Field(id: baseline[middle].id)
        try measure("Paragraph", prepare: { try selectEnd(of: paragraph) }, edit: { edit("!") }, validate: {
            try check(model.blocks[middle].content?.text == original + "!", "Sửa đúng đoạn.")
        })
        try selectEnd(of: paragraph)
        view.insertTable()
        let table = try required(model.blocks.first { $0.kind == "table" }?.id, "Bảng trong fixture hiệu năng.")
        let cell = Field(id: table, row: 0, column: 0)
        func cellText() -> String? { model.blocks.first { $0.id == table }?.rows?.first?.first?.text }
        try selectEnd(of: cell)
        edit("Ô 😀")
        try measure("Table cell", prepare: { try selectEnd(of: cell) }, edit: { edit("!") }, validate: {
            try check(cellText() == "Ô 😀!", "Sửa đúng ô.")
        })
        try measure("Insert table row", prepare: { try selectEnd(of: cell) },
                    edit: { view.addTableDimension(cell, row: true) }, validate: {
            try check(model.blocks.first { $0.id == table }?.rows?.count == 3, "Thêm đúng hàng.")
        })
        let nativeRange = NSRange(location: NSNotFound, length: 0)
        try measure("Commit IME in cell", prepare: {
            try selectEnd(of: cell)
            view.setMarkedText("Tieng", selectedRange: NSRange(location: 5, length: 0), replacementRange: nativeRange)
            try check(view.hasMarkedText() && cellText() == "Ô 😀", "Giữ dữ liệu trong lúc có marked text.")
        }, edit: { edit("Tiếng Việt") }, validate: {
            try check(!view.hasMarkedText() && cellText() == "Ô 😀Tiếng Việt", "Commit IME đúng ô.")
        })
        let persisted: Snapshot = try request(session, "open_note", fields(note))
        try check(persisted.blocks == model.blocks, "Mở lại giữ đủ dữ liệu của ghi chú dài.")
    }

    @MainActor
    static func run(fixture: URL) throws {
        try verifyCanvasSpacing()
        try verifyTextKit2SwitchDetection()
        let root = FileManager.default.temporaryDirectory.appendingPathComponent("notes-macos-" + UUID().uuidString)
        try FileManager.default.createDirectory(at: root, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let key = (UUID().uuidString + UUID().uuidString).replacingOccurrences(of: "-", with: "")
        let png = try Data(contentsOf: fixture)
        let note = try write(root: root, png: png)
        let reopened = try DesktopSession.open(path: root.path, key: key)
        try verifyLibraryCanvas(root: root, session: reopened, note: note)
        try verifyEditorFormatting(root: root, session: reopened)
        try verifyNoteMenuActions(root: root, session: reopened, currentNote: note)
        try verifyQuickNote(root: root, session: reopened, currentNote: note, key: key)
        var snapshot: Snapshot = try ask(reopened, "open_note", ["id": note])
        let image = try required(snapshot.blocks.first(where: { $0.kind == "image" })?.attachment_id, "ảnh sau khi mở lại")
        struct ImageData: Decodable { let data: String }
        let attachment: ImageData = try ask(reopened, "image_data", ["id": image])
        try check(Data(base64Encoded: attachment.data) == png, "bytes PNG đã lưu")
        let tagged: [NoteSummary] = try ask(reopened, "tagged_notes", ["tags": ["macos"]])
        try check(tagged.contains { $0.id == note }, "migrate SQLCipher giữ dữ liệu tag")
        print("PASS reopen, PNG, SQLCipher migration")

        let md: String = try ask(reopened, "export_note", fields(note, ["format": "markdown", "dir": root.path]))
        let html: String = try ask(reopened, "export_note", fields(note, ["format": "html", "dir": root.path]))
        let pdf: String = try ask(reopened, "export_note", fields(note, ["format": "pdf", "dir": root.path]))
        for path in [md, html, pdf] {
            try check((try Data(contentsOf: URL(fileURLWithPath: path))).count > 0, "tệp xuất có nội dung")
        }
        let imported: [String] = try ask(reopened, "import_folder", ["path": root.path, "format": "markdown"])
        try check(!imported.isEmpty, "nhập lại Markdown")
        let found: [NoteSummary] = try ask(reopened, "find", ["query": "tieng viet"])
        try check(found.contains { imported.contains($0.id) }, "ghi chú nhập có thể tìm theo nội dung")
        print("PASS Markdown, HTML, PDF, import")

        let passphrase = "fixture test passphrase"
        try command(reopened, "lock_note", fields(note, ["passphrase": passphrase]))
        let locked: NoteSummary = try ask(reopened, "note", fields(note))
        try check(locked.locked && locked.snippet.isEmpty, "không lộ bản xem trước ghi chú khóa")
        let hint: String? = try ask(reopened, "lock_hint", fields(note))
        try check(hint == nil, "gợi ý tùy chọn")
        try expectError("note_locked") {
            let _: Snapshot = try ask(reopened, "open_note", fields(note))
        }
        try expectError("wrong_passphrase") {
            let _: Snapshot = try ask(reopened, "unlock_note", fields(note, ["passphrase": "wrong"]))
        }
        snapshot = try ask(reopened, "unlock_note", fields(note, ["passphrase": passphrase]))
        try check(snapshot.blocks.contains { $0.kind == "image" }, "mở ghi chú khóa giữ nội dung")
        let lockedImage: ImageData = try ask(reopened, "image_data", fields(image))
        try check(Data(base64Encoded: lockedImage.data) == png, "ảnh ghi chú khóa được giải mã")
        let editable = try required(snapshot.blocks.first(where: { $0.content != nil }), "đoạn trong ghi chú khóa")
        let offset = editable.content?.text.utf16.count ?? 0
        let edited: Update = try apply(reopened, snapshot, [
            Field(id: editable.id).replace(NSRange(location: offset, length: 0), " riêng")
        ])
        try check(edited.revision > snapshot.revision, "lưu qua phiên ghi chú đã mở khóa")
        try command(reopened, "relock_note", fields(note))
        try expectError("note_locked") {
            let _: Snapshot = try ask(reopened, "open_note", fields(note))
        }
        let header = try Data(contentsOf: root.appendingPathComponent("notes.sqlite3")).prefix(16)
        try check(header != Data("SQLite format 3\0".utf8), "SQLCipher trên đĩa")
        print("PASS Locked Notes, SQLCipher")
    }

    @MainActor
    private static func verifyTextKit2SwitchDetection() throws {
        let view = NSTextView(usingTextLayoutManager: true)
        let verification = TextKit2Verification(view: view)
        try verification.check("trước khi nạp nội dung")
        view.string = "Tiếng Việt 😀"
        try verification.check("sau khi nạp nội dung")
        NotificationCenter.default.post(name: NSTextView.willSwitchToNSLayoutManagerNotification, object: view)
        try expectError("textkit_fallback") { try verification.check("sau thông báo chuyển chế độ") }
        print("PASS TextKit 2 observer before/after content and simulated switch")
    }

    @MainActor
    private static func verifyEditorFormatting(root: URL, session: DesktopSession) throws {
        let model = LibraryModel(root: root, session: session)
        model.newNote()
        let id = try required(model.note?.id, "ghi chú editor mới")
        let viewport = CGRect(x: 0, y: 0, width: 630, height: 420)
        let window = NSWindow(contentRect: viewport, styleMask: [.borderless], backing: .buffered, defer: false)
        window.isReleasedWhenClosed = false
        defer { window.close() }
        let scroll = NoteCanvas.makeScrollView(model: model, frame: viewport)
        window.contentView = scroll
        let view = try required(scroll.documentView as? CanvasTextView, "canvas soạn bảng")
        window.makeFirstResponder(view)
        view.refresh()
        let native = NSRange(location: NSNotFound, length: 0)
        try check(model.blocks.first?.style == "title", "Ghi chú mới dùng Title trong canvas.")
        view.insertText("Tiêu đề 😀\nMột\nHai\nViệc cần làm\nSau bảng", replacementRange: native)
        try check(model.blocks.count == 5 && model.blocks[0].content?.text == "Tiêu đề 😀" &&
                  model.blocks[1].style == nil, "Enter từ Title tạo đoạn Body.")

        func select(_ field: Field) throws {
            let index = try required(view.displayIndex(for: field), "dòng trong canvas")
            view.setSelectedRange(NSRange(location: index, length: 0))
        }
        let first = view.projection.lines[1].field
        let second = view.projection.lines[2].field
        let task = view.projection.lines[3].field
        try select(first)
        view.paragraphStyle("numbered")
        try select(second)
        view.paragraphStyle("numbered")
        try check(view.projection.lines[1...2].map(\.prefix) == ["1.\t", "2.\t"], "Danh sách đánh số theo thứ tự.")
        try select(first)
        view.paragraphStyle("bullet")
        try check(view.projection.lines[1...2].map(\.prefix) == ["•\t", "1.\t"], "Dấu đầu dòng tách nhóm đánh số.")
        model.history(redo: false)
        try check(view.projection.lines[2].prefix == "2.\t", "Undo cập nhật số mục.")
        try select(task)
        view.paragraphStyle("checklist")
        model.apply([["type": "toggle", "id": task.id]])
        view.refresh()
        try check(model.blocks[3].checked == true, "Checklist được lưu sau khi tick.")

        try select(view.projection.lines[4].field)
        view.insertTable()
        let table = try required(model.blocks.first { $0.kind == "table" }?.id, "ID bảng")
        let manager = try required(view.textLayoutManager, "layout của bảng")
        let gridCells = try [(0, 0), (0, 1), (1, 0)].map { row, column in
            let index = try required(view.displayIndex(for: Field(id: table, row: row, column: column)),
                                     "vị trí ô cần áp viền")
            return try required(manager.canvasCellFrame(at: index, column: column), "viền ô đầy đủ")
        }
        try check(gridCells[0].maxX == gridCells[1].minX && gridCells[0].minX == gridCells[2].minX
                  && gridCells[0].width > 100 && gridCells[0].minY < gridCells[2].minY,
                  "Viền ô dùng toàn chiều rộng cột và giữ thẳng hai hàng.")
        let origin = view.textContainerOrigin
        let right = gridCells[1].offsetBy(dx: origin.x, dy: origin.y)
        let cellPoint = CGPoint(x: right.midX, y: right.midY)
        let divider = CGPoint(x: right.minX, y: right.midY)
        let outer = CGPoint(x: right.maxX, y: right.midY)
        func mouse(_ type: NSEvent.EventType, at location: CGPoint) throws -> NSEvent {
            try required(NSEvent.mouseEvent(with: type, location: view.convert(location, to: nil), modifierFlags: [],
                                           timestamp: 0, windowNumber: window.windowNumber, context: nil,
                                           eventNumber: 0, clickCount: 1, pressure: 0), "sự kiện chuột cho bảng")
        }
        let beforeHover = view.selectedRange()
        view.mouseMoved(with: try mouse(.mouseMoved, at: cellPoint))
        try check(view.subviews.contains { ($0 as? NSButton)?.accessibilityLabel() == "Hàng và cột" && !$0.isHidden },
                  "Hiện nút menu khi rê chuột trên vùng trống của ô.")
        try check(view.selectedRange() == beforeHover, "Rê chuột giữ vùng chọn.")
        let menu = try required(view.menu(for: mouse(.rightMouseDown, at: cellPoint)), "menu ô trống")
        try check(menu.item(withTitle: "Thêm hàng sau") != nil && menu.item(withTitle: "Xóa cột") != nil,
                  "Chuột phải trên vùng trống nhắm đúng ô bảng.")
        view.hideTableHover()
        view.isEditable = false
        view.mouseMoved(with: try mouse(.mouseMoved, at: cellPoint))
        try check(!view.subviews.contains { ($0 as? NSButton)?.accessibilityLabel() == "Hàng và cột" && !$0.isHidden },
                  "Ghi chú chỉ đọc không hiện menu khi rê chuột.")
        view.refresh()

        let selected = view.bookmark(view.selectedRange())
        let oldRevision = model.revision
        let cancel = try required(NSEvent.keyEvent(with: .keyDown, location: .zero, modifierFlags: [],
                                                   timestamp: 0, windowNumber: window.windowNumber, context: nil,
                                                   characters: "\u{001B}", charactersIgnoringModifiers: "\u{001B}",
                                                   isARepeat: false, keyCode: 53), "phím Esc")
        let moved = CGPoint(x: divider.x + 48, y: divider.y)
        try check(view.beginColumnDrag(at: divider), "Bắt được đường phân cách cột.")
        view.mouseDragged(with: try mouse(.leftMouseDragged, at: moved))
        try check(model.revision == oldRevision, "Kéo xem trước chưa ghi thay đổi.")
        view.keyDown(with: cancel)
        try check(model.revision == oldRevision && view.selectedRange() == selected.range,
                  "Esc hủy kéo và giữ vùng chọn.")
        try check(view.beginColumnDrag(at: outer), "Bắt được mép phải bảng.")
        view.keyDown(with: cancel)
        try check(view.beginColumnDrag(at: divider), "Bắt đầu kéo lại sau khi hủy.")
        view.mouseUp(with: try mouse(.leftMouseUp, at: moved))
        func widths() -> [Int]? { model.blocks.first { $0.id == table }?.column_widths_twips }
        let resizedSelection = view.bookmark(view.selectedRange())
        try check(widths() == [2720, 2000] && model.revision == oldRevision + 1 &&
                  resizedSelection.start?.field == selected.start?.field &&
                  resizedSelection.start?.offset == selected.start?.offset, "Thả chuột lưu đúng cột một lần và giữ vùng chọn.")
        let resizedIndex = try required(view.displayIndex(for: Field(id: table, row: 0, column: 0)), "ô đã đổi chiều rộng")
        let resizedFrame = try required(manager.canvasCellFrame(at: resizedIndex, column: 0), "viền mới")
        try check(abs(resizedFrame.width - gridCells[0].width - 48) < 0.01, "TextKit 2 vẽ viền theo chiều rộng đã lưu.")
        model.history(redo: false)
        try check(widths() == nil, "Undo trả bảng về chiều rộng mặc định.")
        model.history(redo: true)
        try check(widths() == [2720, 2000], "Redo khôi phục chiều rộng.")
        let narrowEdges = TableProjection.columnEdges(for: [2720, 2000], fitting: 200)
        try check(narrowEdges.last == 200 && narrowEdges[1] > 100 && narrowEdges[1] < 160,
                  "Bảng rộng vừa khung hẹp và từng ô vẫn có vùng hiển thị.")
        let existing = Field(id: table, row: 0, column: 1)
        try select(existing)
        view.insertText("Ô cũ có dấu 😀", replacementRange: native)
        view.addTableDimension(existing, row: true)
        let newRow = Field(id: table, row: 1, column: 1)
        try check(view.selection(view.selectedRange()).first?.0.field == newRow, "Thêm hàng chọn đúng ô mới.")
        view.addTableDimension(newRow, row: false)
        let newColumn = Field(id: table, row: 1, column: 2)
        try check(view.selection(view.selectedRange()).first?.0.field == newColumn, "Thêm cột chọn đúng ô mới.")
        model.history(redo: false)
        try check(model.blocks.first { $0.id == table }?.rows?.first?.count == 2, "Undo chỉ gỡ cột mới.")
        model.history(redo: true)
        try select(newColumn)
        view.insertText("Ô mới 😀", replacementRange: native)
        let saved: Snapshot = try ask(session, "open_note", ["id": id])
        let rows = try required(saved.blocks.first { $0.id == table }?.rows, "bảng đã lưu")
        try check(rows.count == 3 && rows.allSatisfy { $0.count == 3 }, "Mở lại bảng 3×3.")
        try check(saved.blocks.first { $0.id == table }?.column_widths_twips == [2720, 2000, 2000],
                  "Mở lại giữ chiều rộng sau khi thêm hàng và cột.")
        try check(rows[0][1].text == "Ô cũ có dấu 😀" && rows[1][2].text == "Ô mới 😀" &&
                  saved.blocks.first?.style == "title", "Mở lại giữ dữ liệu ô cũ, ô mới và Title.")
        view.removeTableDimension(newColumn, row: false)
        let remaining = Field(id: table, row: 1, column: 1)
        try check(view.selection(view.selectedRange()).first?.0.field == remaining, "Xóa cột cuối đặt focus vào ô liền kề.")
        view.removeTableDimension(remaining, row: true)
        try check(view.selection(view.selectedRange()).first?.0.field == remaining, "Xóa hàng giữa chọn hàng còn lại.")
        model.history(redo: false)
        model.history(redo: false)
        let restored: Snapshot = try ask(session, "open_note", ["id": id])
        try check(restored.blocks.first { $0.id == table }?.rows == rows, "Undo hai thao tác xóa khôi phục đủ ô.")
        print("PASS editor toolbar styles, Title, checklist, numbering, table add/delete focus, undo/redo and reopen")
        print("PASS table hover hit testing, resize preview and cancel, saved width, undo/redo")
    }

    @MainActor
    private static func verifyNoteMenuActions(root: URL, session: DesktopSession, currentNote: String) throws {
        let model = LibraryModel(root: root, session: session)
        let target: String = try ask(session, "create_note", ["folder": "inbox"])
        let destination: String = try ask(session, "create_folder", ["name": "Đích menu ghi chú"])
        model.open(currentNote)
        let blocks = model.blocks
        model.editNote("set_pinned", id: target, fields: ["pinned": true])
        model.editNote("move_note", id: target, fields: ["folder": destination])
        var row: NoteSummary = try ask(session, "note", fields(target))
        try check(row.pinned && row.folderID == destination, "Ghim và di chuyển đúng ghi chú ở hàng khác.")
        model.editNote("set_deleted", id: target, fields: ["deleted": true])
        row = try ask(session, "note", fields(target))
        try check(row.deleted, "Xóa đúng ghi chú ở hàng khác.")
        model.editNote("set_deleted", id: target, fields: ["deleted": false])
        row = try ask(session, "note", fields(target))
        try check(!row.deleted, "Khôi phục đúng hàng đã xóa.")
        let tags = try model.editableTags(for: target)
        try model.setTags("#công-việc, #dự-án", for: target, revision: tags.revision)
        let tagged: [NoteSummary] = try ask(session, "tagged_notes", ["tags": ["công-việc", "dự-án"]])
        try check(tagged.map(\.id) == [target] && model.note?.id == currentNote && model.blocks == blocks,
                  "Sửa tag trên hàng khác cập nhật bộ lọc và giữ phiên editor.")
        model.protection("lock_note", id: target, fields: ["passphrase": "fixture menu lock"])
        row = try ask(session, "note", fields(target))
        try check(row.locked && model.note?.id == currentNote && model.blocks == blocks,
                  "Khóa ghi chú ở hàng khác giữ phiên editor đang mở.")
        let original = try model.editableTags(for: currentNote)
        try model.setTags("#thử-nghiệm", for: currentNote, revision: original.revision)
        try check(model.blocks != blocks, "Editor đang mở nhận patch sửa tag.")
        model.history(redo: false)
        try check(model.blocks == blocks, "Undo phục hồi nội dung và hashtag cũ.")
        print("PASS note-row targeting, pin/move/delete/restore, Unicode tags, undo and locking another note")
    }

    @MainActor
    private static func verifyQuickNote(root: URL, session: DesktopSession, currentNote: String, key: String) throws {
        let model = LibraryModel(root: root, session: session)
        model.open(currentNote)
        let editing = model.blocks
        let previous: [NoteSummary] = try ask(session, "notes", ["folder": "inbox"])
        let items = [QuickNoteItem(text: "Chốt tiêu đề 😀", checked: true), QuickNoteItem(text: "Xem lại")]
        model.busy = true
        let failed = Result {
            try model.saveQuickNote(title: "Ý tưởng họp sáng", items: items, tags: "#quick")
        }
        model.busy = false
        try check((try? failed.get()) == nil, "Quick Note báo lỗi khi kho đang bận.")
        let unchanged: [NoteSummary] = try ask(session, "notes", ["folder": "inbox"])
        try check(unchanged.count == previous.count, "Lỗi lưu Quick Note không tạo bản ghi rỗng.")
        try model.saveQuickNote(title: "Ý tưởng họp sáng", items: items, tags: "#quick #ux")
        try check(model.note?.id == currentNote && model.blocks == editing, "Lưu Quick Note giữ phiên đang soạn.")
        let reopened = try DesktopSession.open(path: root.path, key: key)
        let inbox: [NoteSummary] = try ask(reopened, "notes", ["folder": "inbox"])
        let ids = Set(previous.map(\.id))
        let created = inbox.filter { !ids.contains($0.id) }
        try check(created.count == 1, "Thử lại chỉ tạo một ghi chú.")
        let quick = try required(created.first, "Quick Note trong Hộp thư")
        let tagged: [NoteSummary] = try ask(reopened, "tagged_notes", ["tags": ["quick", "ux"]])
        let content: Snapshot = try ask(reopened, "open_note", ["id": quick.id])
        try check(quick.displayTitle == "Ý tưởng họp sáng" && tagged.contains { $0.id == quick.id }
                  && content.blocks.filter { $0.kind == "checklist" }.map(\.checked) == [true, false],
                  "Quick Note giữ tiêu đề, tag và trạng thái checklist khi mở lại SQLCipher.")
        print("PASS Quick Note retry, single committed inbox note, title, checklist and tags after reopen")
    }

    @MainActor
    private static func verifyCanvasSpacing() throws {
        func block(_ id: String, _ text: String, kind: String = "paragraph", style: String? = nil) -> Block {
            Block(id: id, kind: kind, content: RichText(text: text, marks: []), depth: nil, checked: nil,
                  rows: nil, column_widths_twips: nil, style: style, attachment_id: nil, note_id: nil, label: nil)
        }

        let body = "Một đoạn tiếng Việt đủ dài để tự xuống hàng trong khung soạn thảo hẹp."
        let projection = CanvasProjection(blocks: [
            block("body", body), block("blank", ""),
            block("first", "Mục một", kind: "styled", style: "numbered"),
            block("second", "Mục hai", kind: "styled", style: "numbered"),
            block("check", "Một việc", kind: "checklist"),
            block("title", "Tiêu đề", kind: "styled", style: "title"), block("end", "")
        ])
        try check(projection.display.string == "\(body)\n\n1.\tMục một\n2.\tMục hai\n◯\tMột việc\nTiêu đề\n",
                  "giữ dấu xuống dòng và marker của canvas")
        let display = projection.display.string as NSString
        for (id, text) in [("first", "Mục một"), ("second", "Mục hai"), ("check", "Một việc")] {
            let line = try required(projection.lines.first { $0.field.id == id }, "Dòng danh sách \(id)")
            try check(line.textStart == display.range(of: text).location, "Vị trí UTF-16 của mục \(id)")
        }
        for line in projection.lines.dropLast() {
            let style = projection.display.attribute(.paragraphStyle, at: line.start, effectiveRange: nil) as? NSParagraphStyle
            try check(style?.lineSpacing == 1 && style?.paragraphSpacing == (line.style == "title" ? 3 : 0),
                      "nhịp dòng của \(line.field.id)")
        }

        let view = NSTextView(usingTextLayoutManager: true)
        view.frame = CGRect(x: 0, y: 0, width: 220, height: 500)
        view.font = .systemFont(ofSize: CanvasProjection.bodyFontSize)
        let engine = TextKit2Verification(view: view)
        let manager = try required(view.textLayoutManager, "TextKit 2")
        let container = try required(view.textContainer, "container TextKit 2")
        container.widthTracksTextView = false
        container.size = CGSize(width: 220, height: 500)
        view.textStorage?.setAttributedString(projection.display)
        manager.ensureLayout(for: manager.documentRange)
        var rows: [CGRect] = []
        manager.enumerateTextLayoutFragments(from: nil, options: [.ensuresLayout, .ensuresExtraLineFragment]) { fragment in
            rows.append(contentsOf: fragment.textLineFragments.map(\.typographicBounds))
            return true
        }
        try check(rows.count > projection.lines.count, "Body tự xuống hàng ở chiều rộng 220 pt")
        let bodyHeight = rows.first?.height ?? 0
        let lastHeight = rows.last?.height ?? 0
        try check(bodyHeight > 0 && abs(lastHeight - bodyHeight) <= 1,
                  "dòng trống sau Title dùng chiều cao Body (\(lastHeight) / \(bodyHeight))")
        try engine.check("nhịp dòng")
        print("PASS TextKit 2 spacing, wrapped body, blank lines, numbered list, checklist, title")
    }

    @MainActor
    private static func verifyLibraryCanvas(root: URL, session: DesktopSession, note: String) throws {
        let model = LibraryModel(root: root, session: session)
        model.open(note)
        let view = NoteCanvas.makeTextView(model: model)
        let engine = try required(view.engineVerification, "Bộ theo dõi TextKit 2.")
        try engine.check("trước khi nạp ghi chú")
        model.activeCanvas = view
        view.refresh()
        let original = model.blocks
        try engine.check("sau khi nạp ghi chú")
        let table = try required(original.first { $0.kind == "table" }, "bảng trong editor thư viện")
        let left = try required(view.projection.lines.first { $0.field == Field(id: table.id, row: 0, column: 0) }, "ô trái")
        let right = try required(view.projection.lines.first { $0.field == Field(id: table.id, row: 0, column: 1) }, "ô phải")
        let manager = try required(view.textLayoutManager, "layout của editor")
        let locations = try [left, right].map { line in
            let index = try required(view.displayIndex(for: line.field), "vị trí ô")
            return try required(manager.canvasRects(for: NSRange(location: index, length: 1)).first, "khung ô").origin
        }
        try check(locations[0].y == locations[1].y && locations[0].x < locations[1].x,
                  "Hai ô bảng thật nằm trên cùng hàng.")
        let embeds = view.projection.lines.filter(\.isEmbed)
        try check(embeds.map(\.kind) == ["image", "note_link"], "Ảnh và liên kết cùng tài liệu.")
        let image = try required(embeds.first, "ảnh trong tài liệu")
        let imageIndex = try required(view.displayIndex(for: image.field), "vị trí ảnh")
        try check(view.textStorage?.attribute(.attachment, at: imageIndex, effectiveRange: nil) is NSTextAttachment,
                  "Ảnh có vị trí trong vùng chọn.")
        let imageRect = try required(manager.canvasRects(for: NSRange(location: imageIndex, length: 1)).first,
                                     "khung ảnh nội tuyến TextKit 2")
        try check(imageRect.width >= 16 && imageRect.height >= 16,
                  "TextKit 2 phải dành chỗ cho ảnh fixture 16 × 16 pt (\(imageRect)).")
        let link = try required(embeds.last, "thẻ liên kết")
        let linkIndex = try required(view.displayIndex(for: link.field), "vị trí liên kết")
        try check(!link.content.text.isEmpty && !link.content.text.contains("\u{FFFC}")
                  && view.textStorage?.attribute(.link, at: linkIndex, effectiveRange: nil) is URL,
                  "Liên kết có nhãn văn bản mà trợ năng đọc được và hành động native.")
        let rightEnd = try required(view.displayIndex(for: right.field, offset: right.content.text.utf16.count), "cuối ô phải")
        let caret = NSRange(location: rightEnd, length: 0)
        view.setSelectedRange(caret)
        let nativeRange = NSRange(location: NSNotFound, length: 0)
        view.setMarkedText("Tieng", selectedRange: NSRange(location: 5, length: 0), replacementRange: nativeRange)
        try check(model.blocks == original, "Chưa lưu trong khi composition.")
        view.insertText("Tiếng Việt 😀", replacementRange: nativeRange)
        let edited = model.blocks
        try check(edited.first { $0.id == table.id }?.rows?[0][1].text == right.content.text + "Tiếng Việt 😀",
                  "Commit cạnh emoji giữ ký tự và lưu đúng ô bảng.")

        let range = NSRange(location: 0, length: view.string.utf16.count)
        view.setSelectedRange(range)
        view.deleteBackward(nil)
        try check(model.blocks.count == 1 && model.blocks[0].content?.text == "", "Xóa cả canvas trong một thao tác.")
        model.history(redo: false)
        try check(model.blocks == edited && view.selectedRange() == range, "Undo khôi phục bảng, ảnh, link, dấu định dạng và vùng chọn.")
        model.history(redo: true)
        try check(model.blocks.count == 1 && view.selectedRange().length == 0, "Redo xóa khối và thu vùng chọn.")
        model.history(redo: false)
        model.history(redo: false)
        try check(model.blocks == original && view.selectedRange() == caret, "Undo riêng thao tác sửa ô sau khi undo xóa.")
        model.newNote()
        view.refresh()
        try check(model.note?.id != note && model.focus?.field.id == model.blocks.first?.id,
                  "Canvas bị thay thế không nhận focus của ghi chú mới.")
        try engine.check("sau khi sửa và hoàn tác")
        print("PASS library TextKit 2 NSTextView, persisted cell composition, inline images/links, cross-block delete, undo/redo selection")
    }

    @MainActor
    private static func write(root: URL, png: Data) throws -> String {
        let session = try DesktopSession.open(path: root.path, key: nil)
        let folder: String = try ask(session, "create_folder", ["name": "Công việc"])
        let note: String = try ask(session, "create_note", ["folder": folder])
        var snapshot: Snapshot = try ask(session, "open_note", fields(note))
        let first = try required(snapshot.blocks.first, "đoạn đầu tiên")
        let initial = CanvasProjection(blocks: snapshot.blocks)
        let paste = try required(initial.edit(NSRange(location: 0, length: 0),
                                              replacement: "Tiếng Việt 😀\nDanh sách #macos"), "chèn hai đoạn")
        let inserted: Update = try apply(session, snapshot, paste.operations)
        try check(inserted.revision > snapshot.revision, "ACK sau khi ghi")
        snapshot = try ask(session, "open_note", fields(note))
        try check(snapshot.blocks.map { $0.content?.text } == ["Tiếng Việt 😀", "Danh sách #macos"],
                  "tách đoạn và giữ Unicode")

        let projected = CanvasProjection(blocks: snapshot.blocks)
        let (head, tail) = (projected.lines[0], projected.lines[1])
        let joined = try required(projected.edit(NSRange(location: head.end, length: tail.start - head.end),
                                                replacement: ""), "xóa ranh giới đoạn")
        let merged: Update = try apply(session, snapshot, joined.operations)
        let undone: Update = try ask(session, "history", ["revision": merged.revision, "redo": false])
        try check(undone.patches.contains { $0.block?.content?.text == "Danh sách #macos" }, "hoàn tác xóa xuyên đoạn")
        snapshot = try ask(session, "open_note", fields(note))
        let second = snapshot.blocks[1].id
        let updated: Update = try apply(session, snapshot, [
            ["type": "format", "id": first.id, "start": 0, "end": 5, "style": "bold"],
            ["type": "paragraph_style", "id": second, "checklist": true],
            ["type": "toggle", "id": second],
            ["type": "indent", "id": second, "delta": 1]
        ])
        let image: Update = try ask(session, "paste_image", [
            "revision": updated.revision, "id": first.id, "start": 0, "end": 0, "png": png.base64EncodedString()
        ])
        try check(image.revision > updated.revision, "ACK sau khi dán ảnh")
        let found: [NoteSummary] = try ask(session, "find", ["query": "tieng viet"])
        try check(found.contains { $0.id == note }, "FTS tiếng Việt không dấu")
        let tagged: [NoteSummary] = try ask(session, "tagged_notes", ["tags": ["macos"]])
        try check(tagged.contains { $0.id == note }, "lọc theo tag")
        let smart: String = try ask(session, "create_smart_folder",
                                       ["name": "Checklist", "query": #"{"has_checklist":true}"#])
        let smartNotes: [NoteSummary] = try ask(session, "notes", ["folder": smart])
        try check(smartNotes.contains { $0.id == note }, "Smart Folder")
        try command(session, "move_note", fields(note, ["folder": "inbox"]))
        try command(session, "set_pinned", fields(note, ["pinned": true]))
        try command(session, "set_deleted", fields(note, ["deleted": true]))
        let trash: [NoteSummary] = try ask(session, "notes", ["folder": "trash"])
        try check(trash.contains { $0.id == note && $0.pinned }, "thùng rác và trạng thái ghim")
        try command(session, "set_deleted", fields(note, ["deleted": false]))
        let linked: String = try ask(session, "create_note", ["folder": "inbox"])
        snapshot = try ask(session, "open_note", fields(note))
        let text = try required(snapshot.blocks.last(where: { $0.kind == "checklist" }), "khối checklist")
        let tableID = UUID().uuidString
        let tableTail = UUID().uuidString
        let table: Update = try apply(session, snapshot, [["type": "insert_at", "id": text.id, "start": 0, "end": 0,
            "block": ["id": tableID, "kind": "table", "rows": [[["text": ""], ["text": ""]]]], "tail_id": tableTail]])
        let cell = Field(id: tableID, row: 0, column: 1)
        let embedded: Update = try ask(session, "apply", ["batch": ["revision": table.revision, "operations": [
            cell.replace(NSRange(location: 0, length: 0), "Ô 😀"),
            ["type": "insert_at", "id": tableTail, "start": 0, "end": 0,
             "block": ["id": UUID().uuidString, "kind": "note_link", "note_id": linked], "tail_id": UUID().uuidString]
        ]]])
        try check(embedded.patches.contains { $0.block?.rows?.first?.last?.text == "Ô 😀" }, "sửa ô bảng")
        try check(embedded.patches.contains { $0.block?.note_id == linked }, "link giữ ID ghi chú đích")
        print("PASS UTF-16, canvas, undo, checklist, tags, Smart Folder, lifecycle, table, note link")
        return note
    }

    private static func fields(_ id: String, _ values: [String: Any] = [:]) -> [String: Any] {
        values.merging(["id": id]) { first, _ in first }
    }

    private static func apply(_ session: DesktopSession, _ snapshot: Snapshot, _ operations: [[String: Any]]) throws -> Update {
        try ask(session, "apply", ["batch": ["revision": snapshot.revision, "operations": operations]])
    }

    private static func ask<T: Decodable>(_ session: DesktopSession, _ type: String,
                                           _ fields: [String: Any]) throws -> T {
        do { return try request(session, type, fields) }
        catch let error as NoteError { throw NoteError(message: "\(type): \(error.message)", code: error.code) }
    }

    private static func command(_ session: DesktopSession, _ type: String, _ fields: [String: Any]) throws {
        let _: EmptyReply = try ask(session, type, fields)
    }

    private static func check(_ value: @autoclosure () throws -> Bool, _ detail: String) throws {
        guard try value() else { throw NoteError(message: detail) }
    }

    private static func required<T>(_ value: T?, _ detail: String) throws -> T {
        guard let value else { throw NoteError(message: detail) }
        return value
    }

    private static func expectError(_ code: String, _ work: () throws -> Void) throws {
        do {
            try work()
        } catch let error as NoteError where error.code == code {
            return
        }
        throw NoteError(message: "Thiếu lỗi \(code)")
    }
}
