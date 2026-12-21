import AppKit
import CryptoKit
import LocalAuthentication
import NotesCore
import SwiftUI

struct Tag: Decodable, Identifiable {
    let tag: String
    let notes: Int
    var id: String { tag }
}

struct DocumentGroup: Identifiable {
    let blocks: [Block]
    let id: String

    static func groups(_ blocks: [Block], sortChecklist: Bool = false) -> [Self] {
        var result: [Self] = []
        var text: [Block] = []

        func appendText() {
            guard !text.isEmpty else { return }
            let id = text[0].id
            if sortChecklist {
                var start = 0
                while start < text.count {
                    guard text[start].kind == "checklist" else { start += 1; continue }
                    let end = start + text[start...].prefix { $0.kind == "checklist" }.count
                    let cluster = Array(text[start..<end])
                    text.replaceSubrange(start..<end, with: cluster.filter { $0.checked != true }
                                         + cluster.filter { $0.checked == true })
                    start = end
                }
            }
            result.append(Self(blocks: text, id: id))
            text.removeAll()
        }
        for block in blocks {
            if block.content != nil {
                text.append(block)
            } else {
                appendText()
                result.append(Self(blocks: [block], id: block.id))
            }
        }
        appendText()
        return result
    }
}

private struct LockInfo: Decodable {
    let locked_note_ids: [String]
}

struct SyncInfo: Decodable {
    let enabled: Bool
    let unlocked: Bool
    let authenticated: Bool
    let email: String
    let user_id: String
    let server_url: String
    let pending_outbox_count: Int
}

struct SyncDevice: Decodable, Identifiable {
    let id: String
    let device_name: String
    let platform: String
    let revoked_at: Int?
    let is_current: Bool
}

struct SyncCredentials: Codable {
    let amk_b64: String
    var refresh_token: String
}

private struct SyncAuth: Decodable {
    let amk_b64: String
    let refresh_token: String
    let recovery_key: String?
}

private struct SyncResult: Decodable {
    let changed_note_ids: [String]
}

@MainActor
final class LibraryModel: ObservableObject {
    @Published var folders: [Folder] = []
    @Published var notes: [NoteSummary] = []
    @Published var tags: [Tag] = []
    @Published var selectedTags: Set<String> = []
    @Published var folderID = "all"
    @Published var note: NoteSummary?
    @Published var blocks: [Block] = []
    @Published var query = ""
    @Published var message: String?
    @Published var startupError: String?
    @Published var pending = false
    @Published var editorEpoch = UUID()
    var focus: (field: Field, offset: Int)?
    var restoredSelection: CanvasSelection?
    @Published var syncInfo: SyncInfo?
    @Published var devices: [SyncDevice] = []
    @Published var recoveryKey: String?
    @Published var busy = false
    @Published private(set) var syncing = false
    @Published private(set) var syncError: String?
    @Published var lockHint: String?
    @Published var isUnlocked = false
    @Published var checklistSort = false
    @Published var linkQuery: String?
    @Published var activeField: Field?

    private let baseRoot: URL
    private(set) var root: URL
    private var keychain: LibraryKeychain
    private var session: DesktopSession?
    private(set) var revision: UInt64 = 0
    private var pendingSave: (@MainActor () throws -> Void)?
    private var credentials: SyncCredentials?
    private var imageCache: [String: NSImage] = [:]
    private var syncScheduled: Task<Void, Never>?
    private var lockDeadline: Date?
    weak var activeCanvas: CanvasTextView?
    var onEditAcknowledged: (() -> Void)?
    private struct SelectionHistory {
        let before: CanvasSelection?
        let after: (field: Field, offset: Int)?
    }

    private var undoSelections: [SelectionHistory] = []
    private var redoSelections: [SelectionHistory] = []

    func findInDocument(_ query: String) {
        if activeCanvas?.find(query, afterSelection: true) != true,
           activeCanvas?.find(query, afterSelection: false) != true { NSSound.beep() }
    }

    func prepareToQuit() -> Bool {
        if activeCanvas?.hasMarkedText() == true { activeCanvas?.unmarkText() }
        guard pending else { return true }
        let alert = NSAlert()
        alert.messageText = "Ghi chú còn thay đổi chưa lưu"
        alert.informativeText = "Bạn có thể quay lại để thử lưu, hoặc thoát và bỏ các thay đổi đang chờ."
        alert.addButton(withTitle: "Quay lại ghi chú")
        alert.addButton(withTitle: "Thoát và bỏ thay đổi")
        return alert.runModal() == .alertSecondButtonReturn
    }

    init(root: URL, session: DesktopSession? = nil) {
        baseRoot = root
        let profiles = root.appendingPathComponent("profiles")
        let active = try? String(contentsOf: profiles.appendingPathComponent("active"), encoding: .utf8)
        let selected: URL
        if session == nil, let active, active.count == 64, active.allSatisfy({ $0.isHexDigit }) {
            selected = profiles.appendingPathComponent(active)
        } else { selected = root }
        self.root = selected
        keychain = LibraryKeychain(root: selected)
        self.session = session
    }

    func start() {
        guard session == nil else { return }
        startupError = nil
        do {
            session = try DesktopSession.open(path: root.path, key: keychain.databaseKey())
            try refresh()
            checklistSort = try call("checklist_sort")
            syncInfo = try call("sync_status")
        } catch {
            session = nil
            startupError = error.localizedDescription
            return
        }
        run {
            if syncInfo?.enabled == true, let data = try keychain.read("sync") {
                let saved = try JSONDecoder().decode(SyncCredentials.self, from: data)
                syncInfo = try call("sync_unlock", ["amk_b64": saved.amk_b64, "refresh_token": saved.refresh_token])
                credentials = saved
                scheduleSync(after: 1)
            }
        }
    }

    func call<T: Decodable>(_ type: String, _ fields: [String: Any] = [:]) throws -> T {
        guard !busy, let session else { throw NoteError(message: startupError ?? "Kho ghi chú chưa mở.") }
        return try request(session, type, fields)
    }

    func command(_ type: String, _ fields: [String: Any] = [:]) throws {
        let _: EmptyReply = try call(type, fields)
    }

    func run(_ action: () throws -> Void) {
        do { try action() } catch { message = error.localizedDescription }
    }

    func refresh() throws {
        folders = try call("folders")
        tags = try call("tags_list")
        try refreshNotes()
    }

    func refreshNotes() throws {
        let text = query.trimmingCharacters(in: .whitespacesAndNewlines)
        if selectedTags.isEmpty {
            notes = text.isEmpty ? try call("notes", ["folder": folderID]) : try call("find", ["query": text])
        } else {
            let tagged: [NoteSummary] = try call("tagged_notes", ["tags": selectedTags.sorted()])
            if text.isEmpty { notes = tagged }
            else {
                let matches: [NoteSummary] = try call("find", ["query": text])
                let ids = Set(tagged.map(\.id))
                notes = matches.filter { ids.contains($0.id) }
            }
        }
    }

    func selectFolder(_ id: String) {
        guard canLeaveEditor() else { return }
        folderID = id
        query = ""
        selectedTags = []
        run { try refreshNotes() }
    }

    private func canLeaveEditor() -> Bool {
        guard !busy else { return false }
        if let activeCanvas, activeCanvas.hasMarkedText() {
            activeCanvas.unmarkText()
        }
        return !pending
    }

    func open(_ id: String, force: Bool = false) {
        guard canLeaveEditor(), force || note?.id != id else { return }
        run {
            let next: NoteSummary = try call("note", ["id": id])
            relockEditor()
            note = next
            clearEditor()
            if next.locked {
                lockHint = try call("lock_hint", ["id": id])
            } else {
                let snapshot: Snapshot = try call("open_note", ["id": id])
                load(snapshot)
            }
        }
    }

    private func load(_ snapshot: Snapshot) {
        revision = snapshot.revision
        undoSelections.removeAll()
        redoSelections.removeAll()
        blocks = snapshot.blocks
    }

    private func clearEditor() {
        blocks = []
        imageCache.removeAll()
        editorEpoch = UUID()
        focus = nil
        activeField = nil
        activeCanvas = nil
        restoredSelection = nil
        undoSelections.removeAll()
        redoSelections.removeAll()
        linkQuery = nil
        lockHint = nil
    }

    private func accept(_ update: Update) throws {
        let snapshot = try update.applying(to: Snapshot(revision: revision, blocks: blocks))
        revision = snapshot.revision
        blocks = snapshot.blocks
        if isUnlocked { lockDeadline = Date().addingTimeInterval(300) }
    }

    func apply(_ operations: [[String: Any]], focus newFocus: (Field, Int)? = nil,
               selectionBefore: NSRange? = nil) {
        guard !busy, !pending, note?.deleted == false, !operations.isEmpty else { return }
        let before = activeCanvas.map { $0.bookmark(selectionBefore ?? $0.selectedRange()) }
        save {
            let update: Update = try self.call("apply", [
                "batch": ["revision": self.revision, "operations": operations]
            ])
            self.onEditAcknowledged?()
            try self.acceptLocal(update, before: before, focus: newFocus)
        }
    }

    private func acceptLocal(_ update: Update, before: CanvasSelection?, focus next: (Field, Int)?) throws {
        try accept(update)
        if !update.patches.isEmpty {
            undoSelections.append(SelectionHistory(before: before, after: next))
            redoSelections.removeAll()
        }
        focus = next
    }

    func history(redo: Bool) {
        guard !busy, !pending, note?.deleted == false, !blocks.isEmpty, activeCanvas?.hasMarkedText() != true else { return }
        run {
            let update: Update = try call("history", ["revision": revision, "redo": redo])
            try accept(update)
            guard !update.patches.isEmpty else { return }
            if redo, let selection = redoSelections.popLast() {
                undoSelections.append(selection)
                focus = selection.after
                restoredSelection = selection.after == nil ? selection.before : nil
            } else if !redo, let selection = undoSelections.popLast() {
                redoSelections.append(selection)
                focus = nil
                restoredSelection = selection.before
            }
            activeCanvas?.refresh()
            didSave()
        }
    }

    private func save(_ work: @escaping @MainActor () throws -> Void) {
        do {
            try work()
            didSave()
        } catch {
            pendingSave = work
            pending = true
            message = error.localizedDescription
        }
    }

    func retry() {
        guard let work = pendingSave else { return }
        save(work)
    }

    func discardPending() {
        pendingSave = nil
        pending = false
        editorEpoch = UUID()
    }

    private func didSave() {
        pendingSave = nil
        pending = false
        run {
            if let id = note?.id { note = try call("note", ["id": id]) }
            try refreshNotes()
            tags = try call("tags_list")
            if syncInfo?.enabled == true { syncInfo = try call("sync_status") }
        }
        scheduleSync(after: 1.5)
    }

    func pasteImage(_ data: Data, block: String, start: Int, end: Int) {
        guard !busy, !pending else { return }
        let before = activeCanvas.map { $0.bookmark($0.selectedRange()) }
        save {
            let update: Update = try self.call("paste_image", [
                "revision": self.revision, "id": block, "start": start, "end": end,
                "png": data.base64EncodedString()
            ])
            let tail = update.patches.compactMap(\.block).last
            let next = tail.map { (Field(id: $0.id), 0) }
            try self.acceptLocal(update, before: before, focus: next)
        }
    }

    func image(_ id: String) -> NSImage? {
        if let image = imageCache[id] { return image }
        struct ImageData: Decodable { let data: String }
        guard let reply: ImageData = try? call("image_data", ["id": id]),
              let bytes = Data(base64Encoded: reply.data), let image = NSImage(data: bytes) else { return nil }
        imageCache[id] = image
        return image
    }

    func newNote(inInbox: Bool = false) {
        guard canLeaveEditor() else { return }
        run {
            let destination = !inInbox && folders.contains { $0.id == folderID && $0.kind == "normal" }
                ? folderID : "inbox"
            let id: String = try call("create_note", ["folder": destination])
            if inInbox || !selectedTags.isEmpty || !query.isEmpty || folderID == "trash"
                || folders.contains(where: { $0.id == folderID && $0.kind == "smart" }) {
                selectFolder(destination)
            }
            open(id)
            if let block = blocks.first { focus = (Field(id: block.id), 0) }
            didSave()
        }
    }

    func editNote(_ type: String, id: String, fields: [String: Any]) {
        guard canLeaveEditor() else { return }
        run {
            try command(type, fields.merging(["id": id]) { current, _ in current })
            if type == "set_deleted", note?.id == id {
                relockEditor()
                note = nil
                clearEditor()
            }
            didSave()
        }
    }

    struct EditableTags: Decodable {
        let revision: UInt64
        let tags: [String]
    }

    func editableTags(for id: String) throws -> EditableTags {
        guard canLeaveEditor() else { throw NoteError(message: "Hãy lưu thay đổi đang chờ trước khi sửa tag.") }
        return try call("editable_note_tags", ["id": id])
    }

    func setTags(_ text: String, for id: String, revision: UInt64) throws {
        guard canLeaveEditor() else { throw NoteError(message: "Hãy lưu thay đổi đang chờ trước khi sửa tag.") }
        let before = activeCanvas.map { $0.bookmark($0.selectedRange()) }
        let update: Update = try call("set_note_tags", ["id": id, "revision": revision, "text": text])
        if note?.id == id {
            try acceptLocal(update, before: before, focus: nil)
            activeCanvas?.refresh()
        }
        didSave()
    }

    func editFolder(name: String, smart: String? = nil, renaming id: String? = nil, parent: String? = nil) {
        guard canLeaveEditor() else { return }
        run {
            if let id { try command("rename_folder", ["id": id, "name": name]) }
            else if let smart {
                let id: String = try call("create_smart_folder", ["name": name, "query": smart])
                try refresh()
                selectFolder(id)
            } else {
                var fields: [String: Any] = ["name": name]
                if let parent { fields["parent"] = parent }
                let id: String = try call("create_folder", fields)
                try refresh()
                selectFolder(id)
            }
            try refresh()
            scheduleSync(after: 1.5)
        }
    }

    func deleteFolder(_ folder: Folder) {
        guard canLeaveEditor(), ["normal", "smart"].contains(folder.kind) else { return }
        run {
            try command("delete_folder", ["id": folder.id])
            if folderID == folder.id { selectFolder(folder.parentID ?? "all") }
            try refresh()
            didSave()
        }
    }

    func saveQuickNote(title: String, items: [QuickNoteItem], tags: String) throws {
        var blocks: [[String: Any]] = [
            ["id": UUID().uuidString, "kind": "styled", "style": "title", "content": ["text": title]]
        ]
        for item in items {
            blocks.append(["id": item.id.uuidString, "kind": "checklist", "depth": 0, "checked": item.checked,
                           "content": ["text": item.text]])
        }
        if !tags.isEmpty {
            blocks.append(["id": UUID().uuidString, "kind": "paragraph", "content": ["text": tags]])
        }
        let _: String = try call("create_quick_note", ["blocks": blocks])
        // The create transaction is already committed. Refresh errors must not retry it.
        didSave()
    }

    func setChecklistSort(_ enabled: Bool) {
        run {
            try command("set_checklist_sort", ["enabled": enabled])
            checklistSort = enabled
        }
    }

    func links() -> [NoteSummary] {
        guard !busy, let linkQuery else { return [] }
        let candidates: [NoteSummary]? = linkQuery.isEmpty
            ? try? call("notes", ["folder": "all"])
            : try? call("find", ["query": linkQuery])
        return Array((candidates ?? []).filter { $0.id != note?.id }.prefix(8))
    }

    func linkTitle(_ id: String?, fallback: String?) -> String {
        if let fallback { return fallback }
        guard let id, let target: NoteSummary = try? call("note", ["id": id]), !target.deleted else {
            return "Ghi chú không khả dụng"
        }
        return target.displayTitle
    }

    func protection(_ type: String, id targetID: String? = nil, fields: [String: Any], remember: String? = nil) {
        guard let id = targetID ?? note?.id, (type == "lock_note" || note?.id == id), canLeaveEditor() else { return }
        run {
            if type == "unlock_note" {
                let snapshot: Snapshot = try call(type, fields.merging(["id": id]) { current, _ in current })
                clearEditor()
                load(snapshot)
                isUnlocked = true
                lockDeadline = Date().addingTimeInterval(300)
            } else {
                try command(type, fields.merging(["id": id]) { current, _ in current })
                if type != "lock_change_password", note?.id == id { open(id, force: true) }
                if type == "lock_change_password" || type == "lock_remove_protection" {
                    try keychain.remove("note:" + id, biometric: true)
                }
            }
            if let remember { try keychain.save(Data(remember.utf8), as: "note:" + id, biometric: true) }
            try refreshNotes()
        }
    }

    func unlockWithTouchID() {
        guard let id = note?.id else { return }
        let context = LAContext()
        context.localizedReason = "Mở khóa ghi chú"
        guard context.canEvaluatePolicy(.deviceOwnerAuthenticationWithBiometrics, error: nil) else {
            message = "Touch ID chưa khả dụng. Hãy dùng mật khẩu ghi chú."
            return
        }
        Task {
            do {
                let passphrase = try await Task.detached { [keychain] in
                    try keychain.read("note:" + id, context: context).flatMap { String(data: $0, encoding: .utf8) }
                }.value
                guard note?.id == id else { return }
                guard let passphrase else {
                    throw NoteError(message: "Hãy mở bằng mật khẩu và bật tùy chọn Touch ID cho ghi chú này.")
                }
                protection("unlock_note", fields: ["passphrase": passphrase])
            } catch { message = error.localizedDescription }
        }
    }

    private func relockEditor() {
        guard isUnlocked, let id = note?.id else { return }
        run { try command("relock_note", ["id": id]) }
        isUnlocked = false
        lockDeadline = nil
    }

    func lockNow() {
        guard isUnlocked else { return }
        discardPending()
        relockEditor()
        clearEditor()
        if let id = note?.id { run { lockHint = try call("lock_hint", ["id": id]) } }
    }

    func checkLockTimeout() {
        if let lockDeadline, lockDeadline <= Date() { lockNow() }
    }

    func transfer(_ format: String, importing: Bool, note target: NoteSummary? = nil) {
        guard canLeaveEditor(), importing || target?.locked == false else { return }
        let panel = NSOpenPanel()
        panel.canChooseFiles = false
        panel.canChooseDirectories = true
        panel.canCreateDirectories = !importing
        panel.prompt = importing ? "Nhập" : "Xuất"
        guard panel.runModal() == .OK, let url = panel.url else { return }
        run {
            if importing {
                var fields = ["path": url.path, "format": format]
                if folders.contains(where: { $0.id == folderID && $0.kind == "normal" }) {
                    fields["parent"] = folderID
                }
                let ids: [String] = try call("import_folder", fields)
                try refresh()
                message = "Đã nhập \(ids.count) ghi chú."
                scheduleSync(after: 1.5)
            } else if let id = target?.id {
                let path: String = try call("export_note", ["id": id, "format": format, "dir": url.path])
                NSWorkspace.shared.activateFileViewerSelecting([URL(fileURLWithPath: path)])
            }
        }
    }

    func scheduleSync(after delay: Double) {
        guard syncInfo?.authenticated == true, syncInfo?.unlocked == true else { return }
        syncScheduled?.cancel()
        syncScheduled = Task { [weak self] in
            do { try await Task.sleep(for: .seconds(delay)) } catch { return }
            self?.sync(quiet: true)
        }
    }

    private func persistSyncToken(force: Bool = false) throws {
        guard var credentials else { return }
        let token: String? = try call("sync_refresh_token")
        guard let token else {
            try keychain.remove("sync")
            self.credentials = nil
            return
        }
        guard force || token != credentials.refresh_token else { return }
        credentials.refresh_token = token
        try keychain.save(JSONEncoder().encode(credentials), as: "sync")
        self.credentials = credentials
    }

    private func syncAction<T: Decodable & Sendable>(_ type: String, fields: [String: String] = [:],
                                                      quiet: Bool = false, persist: Bool = true,
                                                      receive: @escaping (T) throws -> Void) {
        guard !busy, !pending, !isUnlocked, activeCanvas?.hasMarkedText() != true, let session else { return }
        busy = true
        if type == "sync_now" {
            syncing = true
            syncError = nil
        }
        Task {
            let outcome = await Task.detached { () -> Result<T, Error> in
                Result { try request(session, type, fields) }
            }.value
            busy = false
            syncing = false
            do {
                syncInfo = try call("sync_status")
                if persist { try persistSyncToken() }
                try receive(outcome.get())
            } catch {
                if type == "sync_now" { syncError = error.localizedDescription }
                if !quiet { message = error.localizedDescription }
            }
        }
    }

    func sync(quiet: Bool = false) {
        guard syncInfo?.authenticated == true, syncInfo?.unlocked == true else { return }
        syncAction("sync_now", quiet: quiet) { (result: SyncResult) in
            if let id = self.note?.id, result.changed_note_ids.contains(id) {
                self.note = try self.call("note", ["id": id])
                let snapshot: Snapshot = try self.call("open_note", ["id": id])
                self.load(snapshot)
            }
            try self.refresh()
        }
    }

    func authenticate(_ operation: String, server: String, email: String, passphrase: String, recovery: String) {
        let server = server.trimmingCharacters(in: .whitespacesAndNewlines)
        let email = email.trimmingCharacters(in: .whitespacesAndNewlines)
        guard !busy, !pending, !isUnlocked, activeCanvas?.hasMarkedText() != true else { return }
        var fields = ["server_url": server, "email": email, "device_name": Host.current().localizedName ?? "Mac",
                      "platform": "macos"]
        if operation == "sync_recover" {
            fields["recovery_key"] = recovery
            fields["new_passphrase"] = passphrase
        } else { fields["passphrase"] = passphrase }
        if let info = syncInfo, !info.user_id.isEmpty {
            let old = profileHint(info.server_url, info.email)
            let next = profileHint(server, email)
            if old != next {
                switchProfile(old: old, next: next, operation: operation, fields: fields)
                return
            }
        }
        if let locked: LockInfo = try? call("lock_status"), !locked.locked_note_ids.isEmpty {
            message = "Kho còn ghi chú khóa. Bỏ bảo vệ các ghi chú trước khi bật đồng bộ."
            return
        }
        syncAction(operation, fields: fields, persist: false) { (auth: SyncAuth) in
            self.credentials = SyncCredentials(amk_b64: auth.amk_b64, refresh_token: auth.refresh_token)
            self.recoveryKey = auth.recovery_key
            try self.persistSyncToken(force: true)
            self.scheduleSync(after: 0.5)
        }
    }

    private func profileHint(_ server: String, _ email: String) -> String {
        let hint = server.trimmingCharacters(in: CharacterSet(charactersIn: "/")) + "\n" + email.lowercased()
        return SHA256.hash(data: Data(hint.utf8)).map { String(format: "%02x", $0) }.joined()
    }

    private func switchProfile(old: String, next: String, operation: String, fields: [String: String]) {
        busy = true
        syncScheduled?.cancel()
        Task {
            defer { busy = false }
            do {
                let profiles = baseRoot.appendingPathComponent("profiles")
                try FileManager.default.createDirectory(at: profiles, withIntermediateDirectories: true)
                let original = profiles.appendingPathComponent("original")
                if root == baseRoot { try old.write(to: original, atomically: true, encoding: .utf8) }
                let first = try String(contentsOf: original, encoding: .utf8)
                let target = first == next ? baseRoot : profiles.appendingPathComponent(next)
                let keys = LibraryKeychain(root: target)
                let candidate = try DesktopSession.open(path: target.path, key: keys.databaseKey())
                let auth: SyncAuth = try await Task.detached {
                    try request(candidate, operation, fields) as SyncAuth
                }.value
                let saved = SyncCredentials(amk_b64: auth.amk_b64, refresh_token: auth.refresh_token)
                try keys.save(JSONEncoder().encode(saved), as: "sync")
                try (first == next ? "original" : next).write(to: profiles.appendingPathComponent("active"),
                                                               atomically: true, encoding: .utf8)
                editorEpoch = UUID()
                activeCanvas = nil
                imageCache.removeAll()
                undoSelections.removeAll()
                redoSelections.removeAll()
                note = nil; blocks = []; notes = []; folders = []; tags = []; devices = []
                revision = 0; selectedTags = []; folderID = "all"; query = ""
                activeField = nil; focus = nil; restoredSelection = nil; linkQuery = nil
                lockHint = nil; syncError = nil; syncInfo = nil
                root = target
                keychain = keys
                session = candidate
                credentials = saved
                recoveryKey = auth.recovery_key
                busy = false
                syncInfo = try call("sync_status")
                checklistSort = try call("checklist_sort")
                try refresh()
                scheduleSync(after: 0.5)
            } catch { message = error.localizedDescription }
        }
    }

    func signOut() {
        guard !busy else { return }
        run {
            try keychain.remove("sync")
            syncInfo = try call("sync_clear")
            credentials = nil
            devices = []
        }
    }

    func changeSyncPassword(current: String, new: String) {
        syncAction("sync_change_password", fields: ["current_passphrase": current, "new_passphrase": new]) {
            (_: EmptyReply) in self.message = "Đã đổi mật khẩu đồng bộ."
        }
    }

    func loadDevices() {
        syncAction("sync_list_devices") { (items: [SyncDevice]) in self.devices = items }
    }

    func revoke(_ id: String) {
        syncAction("sync_revoke_device", fields: ["target_device_id": id]) {
            (_: EmptyReply) in self.loadDevices()
        }
    }
}
