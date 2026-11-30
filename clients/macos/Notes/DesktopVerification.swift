import AppKit
import NotesCore

enum DesktopVerification {
    @MainActor
    static func run(fixture: URL) throws {
        try verifyCanvasSpacing()
        let root = FileManager.default.temporaryDirectory.appendingPathComponent("notes-macos-" + UUID().uuidString)
        try FileManager.default.createDirectory(at: root, withIntermediateDirectories: true)
        defer { try? FileManager.default.removeItem(at: root) }
        let key = (UUID().uuidString + UUID().uuidString).replacingOccurrences(of: "-", with: "")
        let png = try Data(contentsOf: fixture)
        let note = try write(root: root, png: png)
        let reopened = try DesktopSession.open(path: root.path, key: key)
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
    private static func verifyCanvasSpacing() throws {
        func block(_ id: String, _ text: String, kind: String = "paragraph", style: String? = nil) -> Block {
            Block(id: id, kind: kind, content: RichText(text: text, marks: []), depth: nil, checked: nil,
                  rows: nil, style: style, attachment_id: nil, note_id: nil, label: nil)
        }

        let body = "Một đoạn tiếng Việt đủ dài để tự xuống hàng trong khung soạn thảo hẹp."
        let projection = CanvasProjection(blocks: [
            block("body", body), block("blank", ""),
            block("first", "Mục một", kind: "styled", style: "numbered"),
            block("second", "Mục hai", kind: "styled", style: "numbered"),
            block("check", "Một việc", kind: "checklist"),
            block("title", "Tiêu đề", kind: "styled", style: "title"), block("end", "")
        ])
        try check(projection.display.string == "\(body)\n\n1.  Mục một\n2.  Mục hai\n☐  Một việc\nTiêu đề\n",
                  "giữ dấu xuống dòng, marker và offset của canvas")
        for line in projection.lines.dropLast() {
            let style = projection.display.attribute(.paragraphStyle, at: line.start, effectiveRange: nil) as? NSParagraphStyle
            try check(style?.lineSpacing == 1 && style?.paragraphSpacing == (line.style == "title" ? 3 : 0),
                      "nhịp dòng của \(line.field.id)")
        }

        let view = NSTextView(usingTextLayoutManager: true)
        let manager = try required(view.textLayoutManager, "TextKit 2")
        view.textContainer?.size = CGSize(width: 220, height: CGFloat.greatestFiniteMagnitude)
        view.textContentStorage?.textStorage?.setAttributedString(projection.display)
        var rows: [NSTextLineFragment] = []
        manager.enumerateTextLayoutFragments(from: manager.documentRange.location,
                                             options: [.ensuresLayout, .ensuresExtraLineFragment]) { fragment in
            rows.append(contentsOf: fragment.textLineFragments)
            return true
        }
        try check(rows.count > projection.lines.count, "Body tự xuống hàng ở chiều rộng 220 pt")
        let bodyHeight = rows.first?.typographicBounds.height ?? 0
        try check(bodyHeight > 0 && rows.last?.typographicBounds.height == bodyHeight,
                  "dòng trống sau Title dùng chiều cao Body")
        print("PASS TextKit 2 spacing, wrapped body, blank lines, numbered list, checklist, title")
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
