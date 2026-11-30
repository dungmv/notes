import AppKit
import Combine
import SwiftUI

private enum LibraryDialog: String, Identifiable {
    case folder, subfolder, rename, smart, protect, unlock, changeLock, removeLock, sync, find
    var id: String { rawValue }

    var title: String {
        switch self {
        case .folder: "Thư mục mới"
        case .subfolder: "Thư mục con mới"
        case .rename: "Đổi tên thư mục"
        case .smart: "Smart Folder mới"
        case .protect: "Khóa ghi chú"
        case .unlock: "Mở khóa ghi chú"
        case .changeLock: "Đổi mật khẩu ghi chú"
        case .removeLock: "Bỏ bảo vệ ghi chú"
        case .sync: "Đồng bộ mã hóa đầu cuối"
        case .find: "Tìm trong ghi chú"
        }
    }
}

struct LibraryView: View {
    @ObservedObject var model: LibraryModel
    @Environment(\.scenePhase) private var scenePhase
    @State private var dialog: LibraryDialog?
    @State private var gallery = false
    @State private var findQuery = ""
    @State private var lastPoll = Date.distantPast
    @FocusState private var searchFocused: Bool
    private let timer = Timer.publish(every: 5, on: .main, in: .common).autoconnect()

    var body: some View {
        Group {
            if let error = model.startupError {
                ContentUnavailableView {
                    Label("Không thể mở kho ghi chú", systemImage: "exclamationmark.triangle")
                } description: {
                    Text(error)
                } actions: {
                    Button("Thử lại", action: model.start)
                }
            } else {
                NavigationSplitView {
                    sidebar.navigationSplitViewColumnWidth(min: 175, ideal: 220)
                } content: {
                    noteList.navigationSplitViewColumnWidth(min: 225, ideal: 285)
                } detail: { detail }
                .navigationSplitViewStyle(.balanced)
                .toolbar { toolbar }
            }
        }
        .disabled(model.busy)
        .sheet(item: $dialog) { item in
            if item == .sync {
                SyncSheet(model: model)
            } else {
                LibraryForm(dialog: item, model: model, findQuery: findQuery) { value in
                    findQuery = value
                    model.findInDocument(value)
                }
            }
        }
        .alert("Notes", isPresented: Binding(get: { model.message != nil }, set: { if !$0 { model.message = nil } })) {
            Button("OK", role: .cancel) { model.message = nil }
        } message: { Text(model.message ?? "") }
        .task { model.start() }
        .onChange(of: model.query) { _, _ in model.run { try model.refreshNotes() } }
        .onChange(of: model.selectedTags) { _, _ in model.run { try model.refreshNotes() } }
        .onChange(of: scenePhase) { _, phase in
            if phase == .active { model.scheduleSync(after: 1) }
        }
        .onReceive(timer) { now in
            model.checkLockTimeout()
            if scenePhase == .active && now.timeIntervalSince(lastPoll) >= 30 {
                lastPoll = now
                model.sync(quiet: true)
            }
        }
        .onReceive(NSWorkspace.shared.notificationCenter.publisher(for: NSWorkspace.willSleepNotification)) { _ in
            model.lockNow()
        }
        .onReceive(NSWorkspace.shared.notificationCenter.publisher(for: NSWorkspace.sessionDidResignActiveNotification)) { _ in
            model.lockNow()
        }
        .onReceive(DistributedNotificationCenter.default().publisher(for: Notification.Name("com.apple.screenIsLocked"))) { _ in
            model.lockNow()
        }
    }

    private var sidebar: some View {
        List(selection: Binding(get: { model.folderID }, set: model.selectFolder)) {
            Section("Thư viện") {
                Label("Tất cả ghi chú", systemImage: "square.stack").tag("all")
                Label("Hộp thư", systemImage: "tray").tag("inbox")
                Label("Đã xóa", systemImage: "trash").tag("trash")
            }
            Section("Thư mục") {
                ForEach(orderedFolders, id: \.folder.id) { item in
                    Label(item.folder.name, systemImage: "folder")
                        .padding(.leading, CGFloat(item.depth) * 12)
                        .tag(item.folder.id)
                }
            }
            let smart = model.folders.filter { $0.kind == "smart" }
            if !smart.isEmpty {
                Section("Smart Folders") {
                    ForEach(smart) { folder in
                        Label(folder.name, systemImage: "folder.badge.gearshape").tag(folder.id)
                    }
                }
            }
            if !model.tags.isEmpty {
                Section("Tag") {
                    ForEach(model.tags) { tag in
                        Button {
                            if !model.selectedTags.insert(tag.tag).inserted { model.selectedTags.remove(tag.tag) }
                        } label: {
                            Label("#" + tag.tag, systemImage: model.selectedTags.contains(tag.tag) ? "checkmark.circle.fill" : "number")
                        }
                        .buttonStyle(.plain)
                    }
                }
            }
        }
        .listStyle(.sidebar)
        .safeAreaInset(edge: .bottom) {
            Menu {
                Button("Thư mục mới") { dialog = .folder }
                Button("Thư mục con mới") { dialog = .subfolder }.disabled(!normalFolder)
                Button("Đổi tên thư mục") { dialog = .rename }.disabled(!normalFolder)
                Button("Smart Folder mới") { dialog = .smart }
            } label: { Label("Quản lý thư mục", systemImage: "folder.badge.plus") }
            .padding(10)
        }
    }

    private var normalFolder: Bool {
        model.folders.contains { $0.id == model.folderID && $0.kind == "normal" }
    }

    private var orderedFolders: [(folder: Folder, depth: Int)] {
        let folders = model.folders.filter { $0.kind == "normal" }
        let ids = Set(folders.map(\.id))
        func children(of parent: String?, depth: Int, visited: Set<String>) -> [(folder: Folder, depth: Int)] {
            folders.filter {
                !visited.contains($0.id) && ($0.parentID.flatMap { ids.contains($0) ? $0 : nil }) == parent
            }.flatMap { folder in
                [(folder, depth)] + children(of: folder.id, depth: depth + 1, visited: visited.union([folder.id]))
            }
        }
        return children(of: nil, depth: 0, visited: [])
    }

    private var noteList: some View {
        VStack(spacing: 0) {
            HStack {
                Image(systemName: "magnifyingglass").foregroundStyle(.secondary)
                TextField("Tìm tất cả ghi chú", text: $model.query)
                    .textFieldStyle(.plain)
                    .focused($searchFocused)
                if !model.query.isEmpty {
                    Button("Xóa tìm kiếm", systemImage: "xmark.circle.fill") { model.query = "" }
                        .labelStyle(.iconOnly).buttonStyle(.plain)
                }
                Button(gallery ? "Danh sách" : "Gallery", systemImage: gallery ? "list.bullet" : "square.grid.2x2") {
                    gallery.toggle()
                }.labelStyle(.iconOnly).buttonStyle(.borderless)
            }.padding(12)
            Divider()
            if !model.selectedTags.isEmpty {
                ScrollView(.horizontal) {
                    HStack {
                        ForEach(model.selectedTags.sorted(), id: \.self) { tag in
                            Button("#" + tag, systemImage: "xmark") { model.selectedTags.remove(tag) }
                        }
                    }.padding(8)
                }
            }
            if model.notes.isEmpty {
                ContentUnavailableView("Chưa có ghi chú", systemImage: "note.text")
            } else if gallery {
                ScrollView {
                    LazyVGrid(columns: [GridItem(.adaptive(minimum: 125), spacing: 10)], spacing: 10) {
                        ForEach(model.notes) { note in
                            Button { model.open(note.id) } label: {
                                noteRow(note)
                                    .frame(maxWidth: .infinity, minHeight: 72, alignment: .topLeading)
                                    .padding(10)
                                    .background(model.note?.id == note.id ? Color.accentColor.opacity(0.18)
                                                : Color(nsColor: .controlBackgroundColor), in: RoundedRectangle(cornerRadius: 8))
                            }.buttonStyle(.plain)
                        }
                    }.padding(10)
                }
            } else {
                List(selection: Binding(get: { model.note?.id }, set: { if let id = $0 { model.open(id) } })) {
                    ForEach(model.notes) { note in noteRow(note).tag(note.id) }
                }.listStyle(.inset)
            }
        }
    }

    private func noteRow(_ note: NoteSummary) -> some View {
        VStack(alignment: .leading, spacing: 5) {
            HStack {
                Text(note.displayTitle).font(.headline).lineLimit(1)
                if note.pinned { Image(systemName: "pin.fill").imageScale(.small).accessibilityLabel("Đã ghim") }
                if note.locked { Image(systemName: "lock.fill").imageScale(.small).accessibilityLabel("Đã khóa") }
            }
            if !note.locked && !note.snippet.isEmpty {
                Text(note.snippet).font(.subheadline).foregroundStyle(.secondary).lineLimit(2)
            }
        }.frame(maxWidth: .infinity, alignment: .leading).padding(.vertical, 5)
    }

    @ViewBuilder
    private var detail: some View {
        if let note = model.note {
            if note.locked && !model.isUnlocked {
                ContentUnavailableView {
                    Label(note.displayTitle, systemImage: "lock.fill")
                } description: {
                    if let hint = model.lockHint, !hint.isEmpty { Text(hint) }
                } actions: {
                    Button("Nhập mật khẩu") { dialog = .unlock }
                    Button("Touch ID", action: model.unlockWithTouchID)
                }
            } else {
                VStack(spacing: 0) {
                    if model.pending {
                        HStack {
                            Label("Thay đổi đang chờ lưu", systemImage: "exclamationmark.circle")
                            Spacer()
                            Button("Thử lại", action: model.retry)
                            Button("Bỏ thay đổi", role: .destructive, action: model.discardPending)
                        }.padding(10)
                    }
                    ScrollView {
                        NoteDocument(model: model, readOnly: note.deleted)
                            .id(model.editorEpoch)
                            .frame(maxWidth: 860)
                            .padding(.horizontal, 24)
                            .padding(.vertical, 18)
                            .frame(maxWidth: .infinity, alignment: .top)
                    }
                    if model.linkQuery != nil {
                        let candidates = model.links()
                        if !candidates.isEmpty {
                            Divider()
                            ScrollView(.horizontal) {
                                HStack {
                                    ForEach(candidates) { item in
                                        Button(item.displayTitle, systemImage: "link") { model.activeCanvas?.insertLink(item) }
                                    }
                                }.padding(8)
                            }
                        }
                    }
                    Divider()
                    HStack {
                        if let info = model.syncInfo, info.enabled {
                            Label("\(info.pending_outbox_count) đang chờ đồng bộ", systemImage: "arrow.trianglehead.clockwise")
                        }
                        Spacer()
                        Text(note.deleted ? "Trong thùng rác" : model.pending ? "Chưa lưu" : "Đã lưu")
                    }.font(.caption).foregroundStyle(.secondary).padding(8)
                }
            }
        } else {
            ContentUnavailableView("Chọn một ghi chú", systemImage: "square.and.pencil")
        }
    }

    @ToolbarContentBuilder
    private var toolbar: some ToolbarContent {
        ToolbarItemGroup {
            Button("Ghi chú mới", systemImage: "square.and.pencil") { model.newNote() }
                .keyboardShortcut("n", modifiers: .command)
                .disabled(model.pending)
            Menu {
                Button("Đậm") { model.activeCanvas?.format("bold") }
                Button("Nghiêng") { model.activeCanvas?.format("italic") }
                Button("Gạch chân") { model.activeCanvas?.format("underline") }
                Button("Gạch ngang") { model.activeCanvas?.format("strikethrough") }
                Divider()
                Button("Đoạn văn") { model.activeCanvas?.paragraphStyle(nil) }
                ForEach([("Tiêu đề", "title"), ("Đề mục", "heading"), ("Đề mục phụ", "subheading"),
                         ("Trích dẫn", "quote"), ("Chữ đơn cách", "monospaced"), ("Danh sách dấu đầu dòng", "bullet"),
                         ("Danh sách gạch đầu dòng", "dashed"), ("Danh sách đánh số", "numbered"),
                         ("Checklist", "checklist")], id: \.1) { title, style in
                    Button(title) { model.activeCanvas?.paragraphStyle(style) }
                }
                Button("Chèn bảng") { model.activeCanvas?.insertTable() }
                Toggle("Đưa mục đã đánh dấu xuống dưới", isOn: Binding(get: { model.checklistSort },
                                                                         set: model.setChecklistSort))
            } label: { Label("Định dạng", systemImage: "textformat") }
            .disabled(model.activeField == nil || model.note?.deleted == true || model.pending)
            Menu {
                Button("Tìm tất cả") { searchFocused = true }.keyboardShortcut("f", modifiers: [.command, .option])
                Button("Tìm trong ghi chú") {
                    dialog = .find
                }.keyboardShortcut("f", modifiers: .command).disabled(model.blocks.isEmpty)
                if let note = model.note {
                    if note.deleted {
                        Button("Khôi phục") { model.editNote("set_deleted", fields: ["deleted": false]) }
                    } else {
                        Button(note.pinned ? "Bỏ ghim" : "Ghim") { model.editNote("set_pinned", fields: ["pinned": !note.pinned]) }
                        Menu("Di chuyển tới") {
                            ForEach(model.folders.filter { ["inbox", "normal"].contains($0.kind) }) { folder in
                                Button(folder.name) { model.editNote("move_note", fields: ["folder": folder.id]) }
                            }
                        }
                        Button("Chuyển vào thùng rác", role: .destructive) { model.editNote("set_deleted", fields: ["deleted": true]) }
                        Divider()
                        if note.locked && model.isUnlocked {
                            Button("Khóa lại", action: model.lockNow)
                            Button("Đổi mật khẩu ghi chú") { dialog = .changeLock }
                            Button("Bỏ bảo vệ") { dialog = .removeLock }
                        } else if !note.locked {
                            Button("Khóa ghi chú") { dialog = .protect }
                            Menu("Xuất ghi chú") {
                                Button("Markdown") { model.transfer("markdown", importing: false) }
                                Button("HTML") { model.transfer("html", importing: false) }
                                Button("PDF") { model.transfer("pdf", importing: false) }
                            }
                        }
                    }
                }
                Menu("Nhập thư mục") {
                    Button("Markdown") { model.transfer("markdown", importing: true) }
                    Button("Apple Notes HTML") { model.transfer("apple_html", importing: true) }
                }
            } label: { Label("Thao tác ghi chú", systemImage: "ellipsis.circle") }
            Menu {
                Button("Cài đặt đồng bộ") { dialog = .sync }
                Button("Đồng bộ ngay") { model.sync() }.disabled(model.syncInfo?.unlocked != true)
            } label: { Label("Đồng bộ", systemImage: "arrow.clockwise.icloud") }
        }
    }
}

private struct NoteDocument: View {
    @ObservedObject var model: LibraryModel
    let readOnly: Bool

    private var groups: [DocumentGroup] {
        DocumentGroup.groups(model.blocks, sortChecklist: model.checklistSort)
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 5) {
            ForEach(groups) { group in
                if let block = group.blocks.first {
                    if block.content != nil {
                        NoteCanvas(blocks: group.blocks, model: model, readOnly: readOnly)
                    } else {
                        embed(block)
                    }
                }
            }
        }.frame(maxWidth: .infinity, alignment: .leading)
    }

    @ViewBuilder
    private func embed(_ block: Block) -> some View {
        HStack(alignment: .top) {
            if let rows = block.rows {
                table(block, rows: rows)
            } else if let id = block.attachment_id {
                if let image = model.image(id) {
                    Image(nsImage: image).resizable().scaledToFit().frame(maxHeight: 430)
                        .accessibilityLabel("Ảnh đính kèm")
                } else { Label("Ảnh đính kèm chưa khả dụng", systemImage: "photo") }
            } else if let id = block.note_id {
                Button(model.linkTitle(id, fallback: block.label), systemImage: "link") { model.open(id) }
            }
            Spacer(minLength: 0)
            if !readOnly {
                Button("Gỡ khối", systemImage: "xmark.circle") {
                    model.apply([["type": "remove_embed", "id": block.id]])
                }.labelStyle(.iconOnly).buttonStyle(.borderless)
            }
        }.padding(.vertical, 4)
    }

    private func table(_ block: Block, rows: [[RichText]]) -> some View {
        Grid(alignment: .leading, horizontalSpacing: 1, verticalSpacing: 1) {
            ForEach(rows.indices, id: \.self) { row in
                GridRow {
                    ForEach(rows[row].indices, id: \.self) { column in
                        NoteCanvas(blocks: [block], model: model, cell: Field(id: block.id, row: row, column: column),
                                   readOnly: readOnly)
                            .frame(minWidth: 60, maxWidth: 280)
                            .background(Color(nsColor: .textBackgroundColor))
                            .contextMenu {
                                if !readOnly { tableCommands(block, row: row, column: column, rows: rows) }
                            }
                    }
                }
            }
        }
        .padding(1)
        .background(Color(nsColor: .separatorColor))
    }

    @ViewBuilder
    private func tableCommands(_ block: Block, row: Int, column: Int, rows: [[RichText]]) -> some View {
        Button("Thêm hàng sau") { tableEdit("table_insert_row", block, ["after_row": row]) }
        Button("Thêm cột sau") { tableEdit("table_insert_column", block, ["after_column": column]) }
        Divider()
        Button("Chuyển hàng lên") { tableEdit("table_move_row", block, ["from": row, "to": row - 1]) }.disabled(row == 0)
        Button("Chuyển hàng xuống") { tableEdit("table_move_row", block, ["from": row, "to": row + 1]) }.disabled(row + 1 >= rows.count)
        Button("Chuyển cột sang trái") { tableEdit("table_move_column", block, ["from": column, "to": column - 1]) }.disabled(column == 0)
        Button("Chuyển cột sang phải") { tableEdit("table_move_column", block, ["from": column, "to": column + 1]) }
            .disabled(column + 1 >= rows[row].count)
        Divider()
        Button("Xóa hàng") { tableEdit("table_remove_row", block, ["row": row]) }.disabled(rows.count <= 1)
        Button("Xóa cột") { tableEdit("table_remove_column", block, ["column": column]) }.disabled(rows[row].count <= 1)
    }

    private func tableEdit(_ action: String, _ block: Block, _ values: [String: Int]) {
        var operation: [String: Any] = values
        operation["type"] = action
        operation["id"] = block.id
        model.apply([operation])
    }
}

private struct LibraryForm: View {
    let dialog: LibraryDialog
    @ObservedObject var model: LibraryModel
    @Environment(\.dismiss) private var dismiss
    @State private var name = ""
    @State private var passphrase = ""
    @State private var newPassphrase = ""
    @State private var hint = ""
    @State private var tag = ""
    @State private var requireChecklist = false
    @State private var requireAttachment = false
    @State private var remember = false
    let onFind: (String) -> Void

    init(dialog: LibraryDialog, model: LibraryModel, findQuery: String, onFind: @escaping (String) -> Void) {
        self.dialog = dialog
        self.model = model
        self.onFind = onFind
        if dialog == .find { _name = State(initialValue: findQuery) }
        if dialog == .rename {
            _name = State(initialValue: model.folders.first { $0.id == model.folderID }?.name ?? "")
        }
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 16) {
            Text(dialog.title).font(.title2.bold())
            switch dialog {
            case .folder, .subfolder, .rename:
                TextField("Tên thư mục", text: $name)
            case .smart:
                TextField("Tên Smart Folder", text: $name)
                TextField("Tag", text: $tag)
                Toggle("Có checklist", isOn: $requireChecklist)
                Toggle("Có ảnh đính kèm", isOn: $requireAttachment)
            case .protect, .unlock:
                SecureField("Mật khẩu ghi chú", text: $passphrase)
                if dialog == .protect {
                    SecureField("Xác nhận mật khẩu", text: $newPassphrase)
                    TextField("Gợi ý mật khẩu (tùy chọn)", text: $hint)
                }
                Toggle("Cho phép mở bằng Touch ID trên máy này", isOn: $remember)
            case .changeLock:
                SecureField("Mật khẩu hiện tại", text: $passphrase)
                SecureField("Mật khẩu mới", text: $newPassphrase)
                TextField("Gợi ý mật khẩu mới (tùy chọn)", text: $hint)
            case .removeLock:
                SecureField("Mật khẩu ghi chú", text: $passphrase)
            case .find:
                TextField("Từ khóa", text: $name)
            case .sync:
                EmptyView()
            }
            HStack {
                Spacer()
                Button("Hủy", role: .cancel) { dismiss() }
                Button(dialog == .find ? "Tìm" : "Xác nhận", action: submit)
                    .keyboardShortcut(.defaultAction)
                    .disabled(!valid)
            }
        }.padding(24).frame(width: 390)
    }

    private var valid: Bool {
        switch dialog {
        case .folder, .subfolder, .rename, .find:
            !name.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
        case .smart:
            !name.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
                && (!tag.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty || requireChecklist || requireAttachment)
        case .protect:
            !passphrase.isEmpty && passphrase == newPassphrase
        case .changeLock:
            !passphrase.isEmpty && !newPassphrase.isEmpty
        case .unlock, .removeLock:
            !passphrase.isEmpty
        case .sync: false
        }
    }

    private func submit() {
        dismiss()
        switch dialog {
        case .folder: model.editFolder(name: name)
        case .subfolder: model.editFolder(name: name, parent: model.folderID)
        case .rename: model.editFolder(name: name, rename: true)
        case .smart:
            model.run {
                var query: [String: Any] = [:]
                let tag = tag.trimmingCharacters(in: .whitespacesAndNewlines)
                if !tag.isEmpty { query["tag"] = tag.hasPrefix("#") ? String(tag.dropFirst()) : tag }
                if requireChecklist { query["has_checklist"] = true }
                if requireAttachment { query["has_attachments"] = true }
                let data = try JSONSerialization.data(withJSONObject: query)
                model.editFolder(name: name, smart: String(decoding: data, as: UTF8.self))
            }
        case .protect:
            model.protection("lock_note", fields: ["passphrase": passphrase, "hint": hint],
                             remember: remember ? passphrase : nil)
        case .unlock:
            model.protection("unlock_note", fields: ["passphrase": passphrase], remember: remember ? passphrase : nil)
        case .changeLock:
            model.protection("lock_change_password", fields: ["current": passphrase, "new": newPassphrase, "hint": hint])
        case .removeLock:
            model.protection("lock_remove_protection", fields: ["passphrase": passphrase])
        case .find:
            let query = name
            DispatchQueue.main.async { onFind(query) }
        case .sync: break
        }
    }
}

private enum SyncMode: String, CaseIterable {
    case login = "Đăng nhập"
    case register = "Tạo tài khoản"
    case recover = "Khôi phục"
}

private struct SyncSheet: View {
    @ObservedObject var model: LibraryModel
    @Environment(\.dismiss) private var dismiss
    @State private var mode = SyncMode.login
    @State private var server = ""
    @State private var email = ""
    @State private var password = ""
    @State private var recovery = ""
    @State private var newPassword = ""
    @State private var deviceToRevoke: SyncDevice?

    var body: some View {
        VStack(alignment: .leading, spacing: 14) {
            Text("Đồng bộ mã hóa đầu cuối").font(.title2.bold())
            if let info = model.syncInfo, info.unlocked && info.authenticated {
                LabeledContent("Tài khoản", value: info.email)
                LabeledContent("Máy chủ", value: info.server_url)
                HStack {
                    Button("Đồng bộ ngay") { model.sync() }
                    Button("Tải danh sách thiết bị", action: model.loadDevices)
                    Spacer()
                    Button("Đăng xuất", role: .destructive, action: model.signOut)
                }
                if !model.devices.isEmpty {
                    List(model.devices) { device in
                        HStack {
                            Text(device.device_name)
                            Text(device.platform).foregroundStyle(.secondary)
                            Spacer()
                            if device.is_current { Text("Thiết bị này") }
                            else if device.revoked_at != nil { Text("Đã thu hồi") }
                            else { Button("Thu hồi", role: .destructive) { deviceToRevoke = device } }
                        }
                    }.frame(height: 120)
                }
                if let key = model.recoveryKey {
                    Text("Khóa khôi phục").font(.headline)
                    Text(key).font(.body.monospaced()).textSelection(.enabled)
                }
                DisclosureGroup("Đổi mật khẩu đồng bộ") {
                    SecureField("Mật khẩu hiện tại", text: $password)
                    SecureField("Mật khẩu mới", text: $newPassword)
                    Button("Đổi mật khẩu") {
                        model.changeSyncPassword(current: password, new: newPassword)
                        password = ""
                        newPassword = ""
                    }.disabled(password.isEmpty || newPassword.isEmpty)
                }
            } else {
                Picker("Thao tác", selection: $mode) {
                    ForEach(SyncMode.allCases, id: \.self) { Text($0.rawValue).tag($0) }
                }.pickerStyle(.segmented)
                TextField("URL máy chủ", text: $server)
                TextField("Email", text: $email)
                SecureField(mode == .recover ? "Mật khẩu mới" : "Mật khẩu", text: $password)
                if mode == .recover { SecureField("Khóa khôi phục", text: $recovery) }
                Button(mode.rawValue) {
                    let action: String
                    switch mode {
                    case .login: action = "sync_login"
                    case .register: action = "sync_register"
                    case .recover: action = "sync_recover"
                    }
                    model.authenticate(action, server: server, email: email, passphrase: password, recovery: recovery)
                    password = ""
                    recovery = ""
                }.disabled(server.isEmpty || email.isEmpty || password.isEmpty || (mode == .recover && recovery.isEmpty))
            }
            HStack {
                if model.busy { ProgressView().controlSize(.small) }
                Spacer()
                Button("Đóng") { dismiss() }.keyboardShortcut(.cancelAction)
            }
        }
        .padding(24).frame(width: 490).disabled(model.busy)
        .onAppear {
            server = model.syncInfo?.server_url ?? ""
            email = model.syncInfo?.email ?? ""
        }
        .confirmationDialog("Thu hồi quyền truy cập của thiết bị?", isPresented: Binding(
            get: { deviceToRevoke != nil }, set: { if !$0 { deviceToRevoke = nil } })
        ) {
            if let device = deviceToRevoke {
                Button("Thu hồi \(device.device_name)", role: .destructive) { model.revoke(device.id) }
            }
        }
        .alert("Notes", isPresented: Binding(get: { model.message != nil }, set: { if !$0 { model.message = nil } })) {
            Button("OK", role: .cancel) { model.message = nil }
        } message: { Text(model.message ?? "") }
    }
}
