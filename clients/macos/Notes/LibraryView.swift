import AppKit
import Combine
import SwiftUI

enum NotesPalette {
    static let accent = NSColor(name: nil) { appearance in
        appearance.bestMatch(from: [.darkAqua, .aqua]) == .darkAqua
            ? NSColor(srgbRed: 1, green: 214 / 255, blue: 10 / 255, alpha: 1)
            : NSColor(srgbRed: 217 / 255, green: 163 / 255, blue: 30 / 255, alpha: 1)
    }

    static let tag = NSColor(name: nil) { appearance in
        appearance.bestMatch(from: [.darkAqua, .aqua]) == .darkAqua
            ? accent : NSColor(srgbRed: 130 / 255, green: 88 / 255, blue: 0, alpha: 1)
    }
}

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
    @State private var folderTarget: Folder?
    @State private var folderToDelete: Folder?
    @State private var findQuery = ""
    @State private var lastPoll = Date.distantPast
    @State private var columnVisibility: NavigationSplitViewVisibility = .automatic
    @FocusState private var searchFocused: Bool
    @Environment(\.colorScheme) private var colorScheme
    private let timer = Timer.publish(every: 5, on: .main, in: .common).autoconnect()

    static let compactWidth: CGFloat = 900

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
                NavigationSplitView(columnVisibility: $columnVisibility) {
                    sidebar.navigationSplitViewColumnWidth(min: 175, ideal: 220)
                } content: {
                    noteList.navigationSplitViewColumnWidth(min: 225, ideal: 285)
                } detail: { detail }
                .navigationSplitViewStyle(.balanced)
                .toolbar { toolbar }
                .background {
                    GeometryReader { geometry in
                        Color.clear
                            .onChange(of: geometry.size.width < Self.compactWidth, initial: true) { _, compact in
                                columnVisibility = compact ? .doubleColumn : .all
                            }
                    }
                    .allowsHitTesting(false)
                }
            }
        }
        .disabled(model.busy)
        .sheet(item: $dialog) { item in
            if item == .sync {
                SyncSheet(model: model)
            } else {
                LibraryForm(dialog: item, model: model, folder: folderTarget, findQuery: findQuery) { value in
                    findQuery = value
                    model.findInDocument(value)
                }
            }
        }
        .alert("Notes", isPresented: Binding(get: { model.message != nil }, set: { if !$0 { model.message = nil } })) {
            Button("OK", role: .cancel) { model.message = nil }
        } message: { Text(model.message ?? "") }
        .alert("Xóa thư mục?", isPresented: Binding(
            get: { folderToDelete != nil }, set: { if !$0 { folderToDelete = nil } }
        ), presenting: folderToDelete) { folder in
            Button("Hủy", role: .cancel) {}
            Button("Xóa thư mục", role: .destructive) { model.deleteFolder(folder) }
        } message: { folder in
            Text(folder.kind == "smart" ? "Bộ lọc “\(folder.name)” sẽ bị xóa. Các ghi chú vẫn ở trong thư viện."
                 : "Ghi chú trong “\(folder.name)” sẽ chuyển vào Hộp thư. Thư mục con sẽ chuyển lên một cấp.")
        }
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
            Section {
                sidebarRow("Tất cả ghi chú", icon: "square.stack", id: "all")
                sidebarRow("Hộp thư", icon: "tray", id: "inbox")
                sidebarRow("Đã xóa", icon: "trash", id: "trash")
                ForEach(orderedFolders, id: \.folder.id) { item in
                    sidebarRow(item.folder.name, icon: "folder", id: item.folder.id,
                               depth: item.depth, folder: item.folder)
                }
                ForEach(model.folders.filter { $0.kind == "smart" }) { folder in
                    sidebarRow(folder.name, icon: "folder.badge.gearshape", id: folder.id, folder: folder)
                }
            } header: {
                Text("Thư mục").contextMenu { folderMenu(nil) }
            }
            if !model.tags.isEmpty {
                Section("Tags") {
                    ForEach(model.tags) { tag in
                        Button {
                            if !model.selectedTags.insert(tag.tag).inserted { model.selectedTags.remove(tag.tag) }
                        } label: {
                            HStack {
                                Text("#" + tag.tag)
                                Spacer()
                                if model.selectedTags.contains(tag.tag) { Image(systemName: "checkmark") }
                            }
                            .foregroundStyle(Color(nsColor: NotesPalette.tag))
                            .contentShape(Rectangle())
                        }
                        .buttonStyle(.plain)
                        .accessibilityAddTraits(model.selectedTags.contains(tag.tag) ? .isSelected : [])
                    }
                }
            }
        }
        .listStyle(.sidebar)
        .tint(Color(nsColor: NotesPalette.accent))
        .contextMenu { folderMenu(nil) }
    }

    private func sidebarRow(_ title: String, icon: String, id: String, depth: Int = 0,
                            folder: Folder? = nil) -> some View {
        Label(title, systemImage: icon)
            .lineLimit(1)
            .padding(.leading, CGFloat(depth) * 12)
            .frame(maxWidth: .infinity, alignment: .leading)
            .contentShape(Rectangle())
            .contextMenu { folderMenu(folder) }
            .tag(id)
    }

    @ViewBuilder
    private func folderMenu(_ folder: Folder?) -> some View {
        Button("Thư mục mới") { showFolderForm(.folder) }
        if let folder, folder.kind == "normal" {
            Button("Thư mục con mới") { showFolderForm(.subfolder, target: folder) }
        }
        Button("Smart Folder mới") { showFolderForm(.smart) }
        if let folder {
            Divider()
            Button("Đổi tên thư mục") { showFolderForm(.rename, target: folder) }
            Button("Xóa thư mục", role: .destructive) { folderToDelete = folder }
        }
    }

    private func showFolderForm(_ form: LibraryDialog, target: Folder? = nil) {
        folderTarget = target
        dialog = form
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
            HStack(spacing: 6) {
                Image(systemName: "magnifyingglass").foregroundStyle(.secondary)
                    .accessibilityHidden(true)
                TextField("Tìm tất cả ghi chú", text: $model.query)
                    .textFieldStyle(.plain)
                    .focused($searchFocused)
                if !model.query.isEmpty {
                    Button("Xóa tìm kiếm", systemImage: "xmark.circle.fill") { model.query = "" }
                        .labelStyle(.iconOnly).buttonStyle(.plain)
                }
            }
            .font(.callout)
            .padding(.horizontal, 8)
            .padding(.vertical, 5)
            .background(.quaternary, in: RoundedRectangle(cornerRadius: 6))
            .padding(.horizontal, 12)
            .padding(.vertical, 8)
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
                ContentUnavailableView(model.query.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
                                       && model.selectedTags.isEmpty ? "Chưa có ghi chú" : "Không có kết quả",
                                       systemImage: "note.text")
                    .frame(maxWidth: .infinity, maxHeight: .infinity)
            } else {
                List(selection: Binding(get: { model.note?.id }, set: { if let id = $0 { model.open(id) } })) {
                    ForEach(noteGroups, id: \.title) { group in
                        if group.title.isEmpty {
                            noteRows(group.notes)
                        } else {
                            Section(group.title) { noteRows(group.notes) }
                        }
                    }
                }
                .listStyle(.inset)
                .scrollContentBackground(.hidden)
                .tint(Color(nsColor: NotesPalette.accent))
            }
        }
        .background(colorScheme == .dark ? Color(white: 0.127) : Color(white: 0.98))
    }

    private var noteGroups: [(title: String, notes: [NoteSummary])] {
        guard model.query.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty else {
            return [("", model.notes)]
        }
        let calendar = Calendar.current
        let buckets: [(String, (NoteSummary) -> Bool)] = [
            ("Đã ghim", { $0.pinned }),
            ("Hôm nay", { !$0.pinned && calendar.isDateInToday($0.updatedDate) }),
            ("Hôm qua", { !$0.pinned && calendar.isDateInYesterday($0.updatedDate) }),
            ("Trước đó", { !$0.pinned && !calendar.isDateInToday($0.updatedDate)
                && !calendar.isDateInYesterday($0.updatedDate) })
        ]
        return buckets.compactMap { title, filter in
            let notes = model.notes.filter(filter)
            return notes.isEmpty ? nil : (title, notes)
        }
    }

    private func noteRows(_ notes: [NoteSummary]) -> some View {
        ForEach(notes) { note in
            noteRow(note)
                .listRowInsets(EdgeInsets(top: 2, leading: 0, bottom: 2, trailing: 0))
                .tag(note.id)
        }
    }

    private func noteRow(_ note: NoteSummary) -> some View {
        let selected = model.note?.id == note.id
        let secondary: Color = selected
            ? (colorScheme == .dark ? Color(white: 0.9) : Color(white: 0.19))
            : .secondary
        return VStack(alignment: .leading, spacing: 4) {
            HStack(spacing: 5) {
                Text(note.displayTitle).font(.callout.weight(.semibold)).lineLimit(1)
                if note.pinned { Image(systemName: "pin.fill").imageScale(.small).accessibilityLabel("Đã ghim") }
                if note.locked { Image(systemName: "lock.fill").imageScale(.small).accessibilityLabel("Đã khóa") }
            }
            HStack(alignment: .firstTextBaseline, spacing: 6) {
                Text(Calendar.current.isDateInToday(note.updatedDate)
                     ? note.updatedDate.formatted(.dateTime.hour().minute())
                     : note.updatedDate.formatted(.dateTime.day().month()))
                    .lineLimit(1)
                    .fixedSize(horizontal: true, vertical: false)
                Text(note.locked ? "Đã khóa" : note.snippet)
                    .lineLimit(2)
            }
            .font(.caption)
            .foregroundStyle(secondary)
            if let folder = model.folders.first(where: { $0.id == note.folderID && $0.kind == "normal" }),
               model.folderID != folder.id {
                Text(folder.name).font(.caption).foregroundStyle(secondary).lineLimit(1)
            }
        }
        .foregroundStyle(selected ? (colorScheme == .dark ? Color.white : Color.black) : .primary)
        .frame(maxWidth: .infinity, alignment: .leading)
        .padding(.horizontal, 11)
        .padding(.vertical, 8)
        .background {
            if selected {
                RoundedRectangle(cornerRadius: 8)
                    .fill(colorScheme == .dark ? Color(red: 0.36, green: 0.31, blue: 0.12)
                          : Color(nsColor: NotesPalette.accent))
            }
        }
        .contentShape(Rectangle())
    }

    @ViewBuilder
    private var detail: some View {
        editor
            .frame(maxWidth: .infinity, maxHeight: .infinity)
            .background(colorScheme == .dark ? Color(white: 0.11) : Color.white)
    }

    @ViewBuilder
    private var editor: some View {
        if let note = model.note {
            if note.locked && !model.isUnlocked {
                ContentUnavailableView {
                    VStack(spacing: 12) {
                        Image(systemName: "lock.fill").font(.system(size: 36))
                            .foregroundStyle(Color(nsColor: NotesPalette.accent))
                            .accessibilityHidden(true)
                        Text(note.displayTitle).font(.title2.bold())
                    }
                } description: {
                    VStack(spacing: 6) {
                        Text("Ghi chú này được khóa bằng mật khẩu.")
                        if let hint = model.lockHint, !hint.isEmpty { Text("Gợi ý: \(hint)") }
                    }
                } actions: {
                    HStack {
                        Button("Touch ID", systemImage: "touchid", action: model.unlockWithTouchID)
                            .buttonStyle(.borderedProminent)
                            .tint(Color(nsColor: NotesPalette.accent))
                            .foregroundStyle(.black)
                        Button("Nhập mật khẩu") { dialog = .unlock }
                            .buttonStyle(.bordered)
                    }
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
                    NoteCanvas(model: model)
                        .id(model.editorEpoch)
                        .frame(maxWidth: .infinity, maxHeight: .infinity)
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
                        if model.syncing {
                            ProgressView().controlSize(.small)
                            Text("Đang đồng bộ")
                        } else if let error = model.syncError, model.syncInfo?.enabled == true {
                            Label("Lỗi đồng bộ", systemImage: "exclamationmark.icloud").help(error)
                        } else if let info = model.syncInfo, info.enabled {
                            Label(info.authenticated && info.unlocked
                                  ? "Đã kết nối E2EE · \(info.pending_outbox_count) đang chờ đồng bộ"
                                  : "Đồng bộ chưa kết nối", systemImage: "icloud")
                                .lineLimit(1)
                        }
                        Spacer()
                        Label(note.deleted ? "Trong thùng rác" : model.pending ? "Chưa lưu" : "Đã lưu",
                              systemImage: note.deleted ? "trash" : model.pending ? "exclamationmark.circle" : "checkmark")
                    }.font(.caption).foregroundStyle(.secondary).padding(.horizontal, 14).padding(.vertical, 7)
                }
            }
        } else {
            ContentUnavailableView("Chọn một ghi chú", systemImage: "square.and.pencil")
        }
    }

    @ToolbarContentBuilder
    private var toolbar: some ToolbarContent {
        ToolbarItemGroup(placement: .automatic) {
            Button("Ghi chú mới", systemImage: "square.and.pencil") { model.newNote() }
                .keyboardShortcut("n", modifiers: .command)
                .disabled(model.pending)
            Menu {
                Button("Đậm") { model.activeCanvas?.format("bold") }
                Button("Nghiêng") { model.activeCanvas?.format("italic") }
                Button("Gạch chân") { model.activeCanvas?.format("underline") }
                Button("Gạch ngang") { model.activeCanvas?.format("strikethrough") }
            } label: { Label("Định dạng", systemImage: "textformat") }
            .disabled(!canEditCanvas)
            Menu {
                paragraphStyleItem("Đoạn văn", nil)
                ForEach([("Tiêu đề", "title"), ("Đề mục", "heading"), ("Đề mục phụ", "subheading"),
                         ("Trích dẫn", "quote"), ("Chữ đơn cách", "monospaced")], id: \.1) { title, style in
                    paragraphStyleItem(title, style)
                }
            } label: { Label("Kiểu đoạn", systemImage: "textformat.size") }
            .disabled(!canEditCanvas || model.activeField?.row != nil)
            Menu {
                paragraphStyleItem("Dấu đầu dòng", "bullet")
                paragraphStyleItem("Đánh số", "numbered")
                paragraphStyleItem("Gạch ngang", "dashed")
                Toggle("Đưa mục đã đánh dấu xuống dưới", isOn: Binding(get: { model.checklistSort },
                                                                         set: model.setChecklistSort))
            } label: { Label("Danh sách", systemImage: "list.bullet") }
            .disabled(!canEditCanvas || model.activeField?.row != nil)
            Button("Checklist", systemImage: currentBlock?.kind == "checklist" ? "checkmark.circle.fill" : "checklist") {
                model.activeCanvas?.paragraphStyle(currentBlock?.kind == "checklist" ? nil : "checklist")
            }
            .disabled(!canEditCanvas || model.activeField?.row != nil)
            Menu {
                if let field = model.activeField, field.row != nil {
                    Button("Thêm hàng sau") { model.activeCanvas?.addTableDimension(field, row: true) }
                    Button("Thêm cột sau") { model.activeCanvas?.addTableDimension(field, row: false) }
                    Divider()
                    Button("Xóa hàng") { model.activeCanvas?.removeTableDimension(field, row: true) }
                        .disabled((currentBlock?.rows?.count ?? 0) < 2)
                    Button("Xóa cột") { model.activeCanvas?.removeTableDimension(field, row: false) }
                        .disabled((currentBlock?.rows?.first?.count ?? 0) < 2)
                } else {
                    Button("Chèn bảng") { model.activeCanvas?.insertTable() }
                }
            } label: { Label("Bảng", systemImage: "tablecells") }
            .disabled(!canEditCanvas)
        }
        #if compiler(>=6.2)
        if #available(macOS 26, *) {
            ToolbarSpacer(.flexible, placement: .automatic)
        }
        #endif
        ToolbarItemGroup(placement: .primaryAction) {
            Menu {
                Button("Tìm tất cả") { searchFocused = true }.keyboardShortcut("f", modifiers: [.command, .option])
                Button("Tìm trong ghi chú") {
                    dialog = .find
                }.keyboardShortcut("f", modifiers: .command).disabled(model.blocks.isEmpty)
            } label: { Label("Tìm kiếm", systemImage: "magnifyingglass") }
            Menu {
                if model.note?.locked == true {
                    if model.isUnlocked {
                        Button("Khóa lại", action: model.lockNow)
                        Button("Đổi mật khẩu ghi chú") { dialog = .changeLock }
                        Button("Bỏ bảo vệ") { dialog = .removeLock }
                    } else {
                        Button("Touch ID", action: model.unlockWithTouchID)
                        Button("Nhập mật khẩu") { dialog = .unlock }
                    }
                } else {
                    Button("Khóa ghi chú") { dialog = .protect }
                }
            } label: { Label("Bảo vệ ghi chú", systemImage: "lock") }
            .disabled(model.note == nil || model.note?.deleted == true || model.pending)
            Menu {
                Button("Cài đặt đồng bộ") { dialog = .sync }
                Button("Đồng bộ ngay") { model.sync() }.disabled(model.syncInfo?.unlocked != true)
            } label: { Label("Đồng bộ", systemImage: "arrow.clockwise.icloud") }
            Menu {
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
                        if !note.locked {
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
        }
    }

    private var canEditCanvas: Bool {
        model.activeField != nil && model.note?.deleted == false && !model.pending && !model.busy
    }

    private var currentBlock: Block? {
        guard let field = model.activeField else { return nil }
        return model.blocks.first { $0.id == field.id }
    }

    private func paragraphStyleItem(_ title: String, _ style: String?) -> some View {
        Button {
            model.activeCanvas?.paragraphStyle(style)
        } label: {
            if currentBlock?.kind != "checklist", currentBlock?.style == style {
                Label(title, systemImage: "checkmark")
            } else {
                Text(title)
            }
        }
    }
}

private struct LibraryForm: View {
    let dialog: LibraryDialog
    let folder: Folder?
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

    init(dialog: LibraryDialog, model: LibraryModel, folder: Folder?, findQuery: String, onFind: @escaping (String) -> Void) {
        self.dialog = dialog
        self.model = model
        self.folder = folder
        self.onFind = onFind
        if dialog == .find { _name = State(initialValue: findQuery) }
        if dialog == .rename {
            _name = State(initialValue: folder?.name ?? "")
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
        case .subfolder:
            if let folder { model.editFolder(name: name, parent: folder.id) }
        case .rename:
            if let folder { model.editFolder(name: name, renaming: folder.id) }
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
