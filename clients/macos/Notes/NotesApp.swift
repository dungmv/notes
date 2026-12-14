import AppKit
import Carbon
import NotesCore
import SwiftUI

@main
struct NotesApp: App {
    @StateObject private var model: LibraryModel
    @NSApplicationDelegateAdaptor(NotesDelegate.self) private var delegate
    @FocusedValue(\.libraryCommands) private var libraryCommands
    @State private var textKit2Status = "TextKit 2 · Bảng thử nghiệm"
    private let textKit2Prototype = ProcessInfo.processInfo.arguments.contains("--textkit2-table-prototype")
    private let editorPrototype = ProcessInfo.processInfo.arguments.contains("--editor-prototype")

    init() {
        let arguments = ProcessInfo.processInfo.arguments
        if arguments.contains("--verify-long-note") {
            do {
                try DesktopVerification.verifyLongNote()
                exit(EXIT_SUCCESS)
            } catch {
                FileHandle.standardError.write(Data("FAIL: \(error.localizedDescription)\n".utf8))
                exit(EXIT_FAILURE)
            }
        }
        if arguments.contains("--verify-textkit2-table") {
            do {
                try TextKit2TableVerification.run()
                exit(EXIT_SUCCESS)
            } catch {
                FileHandle.standardError.write(Data("FAIL: \(error.localizedDescription)\n".utf8))
                exit(EXIT_FAILURE)
            }
        }
        if let index = arguments.firstIndex(of: "--verify-desktop"), arguments.indices.contains(index + 1) {
            do {
                try DesktopVerification.run(fixture: URL(fileURLWithPath: arguments[index + 1]))
                exit(EXIT_SUCCESS)
            } catch {
                FileHandle.standardError.write(Data("FAIL: \(error.localizedDescription)\n".utf8))
                exit(EXIT_FAILURE)
            }
        }
        let support = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
        let root: URL
        if let index = arguments.firstIndex(of: "--data-directory"), arguments.indices.contains(index + 1) {
            root = URL(fileURLWithPath: arguments[index + 1]).standardizedFileURL
        } else { root = support.appendingPathComponent("Notes", isDirectory: true) }
        _model = StateObject(wrappedValue: LibraryModel(root: root))
    }

    var body: some Scene {
        Window(textKit2Prototype ? "Notes — Bảng TextKit 2" : "Notes", id: "library") {
            if textKit2Prototype {
                VStack(alignment: .leading, spacing: 0) {
                    TextKit2TablePrototype(status: $textKit2Status)
                    Divider()
                    Text(textKit2Status).padding(8)
                }
                .frame(minWidth: 320, minHeight: 250)
            } else if editorPrototype {
                EditorPrototype(version: coreVersion())
                    .frame(minWidth: 600, minHeight: 420)
            } else {
                LibraryView(model: model)
                    .frame(minWidth: 750, minHeight: 450)
                    .onAppear { delegate.model = model }
            }
        }
        .defaultSize(width: 1100, height: 700)
        .windowToolbarStyle(.unified(showsTitle: false))
        .commands {
            CommandGroup(after: .newItem) {
                if !textKit2Prototype && !editorPrototype {
                    Button("Ghi chú mới") { libraryCommands?.newNote?() }
                        .keyboardShortcut("n", modifiers: .command)
                        .disabled(libraryCommands?.newNote == nil)
                    Button("Quick Note", action: delegate.quickNote)
                        .keyboardShortcut("n", modifiers: [.command, .shift])
                    Menu("Nhập thư mục") {
                        Button("Markdown") { libraryCommands?.importNotes?("markdown") }
                        Button("Apple Notes HTML") { libraryCommands?.importNotes?("apple_html") }
                    }.disabled(libraryCommands?.importNotes == nil)
                }
            }
            CommandGroup(replacing: .undoRedo) {
                Button("Hoàn tác") { history(redo: false) }.keyboardShortcut("z", modifiers: .command)
                Button("Làm lại") { history(redo: true) }.keyboardShortcut("z", modifiers: [.command, .shift])
            }
            CommandGroup(after: .textEditing) {
                if !textKit2Prototype && !editorPrototype {
                    Button("Tìm trong ghi chú") { libraryCommands?.findInNote?() }
                        .keyboardShortcut("f", modifiers: .command)
                        .disabled(libraryCommands?.findInNote == nil)
                    Button("Tìm tất cả ghi chú") { libraryCommands?.searchAll() }
                        .keyboardShortcut("f", modifiers: [.command, .option])
                        .disabled(libraryCommands == nil)
                }
            }
        }
    }

    private func history(redo: Bool) {
        if textKit2Prototype {
            TextKit2TablePrototype.history(redo: redo)
        } else if let panel = NSApp.keyWindow as? QuickNotePanel {
            if redo { panel.undoManager?.redo() } else { panel.undoManager?.undo() }
        } else { model.history(redo: redo) }
    }
}


@MainActor
private final class NotesDelegate: NSObject, NSApplicationDelegate {
    weak var model: LibraryModel?

    private var quickNoteHandler: EventHandlerRef?
    private var quickNoteKey: EventHotKeyRef?
    private var quickNotePanel: QuickNotePanel?
    private let draft = QuickNoteDraft()

    func applicationDidFinishLaunching(_ notification: Notification) {
        let arguments = ProcessInfo.processInfo.arguments
        guard !arguments.contains("--textkit2-table-prototype"),
              !arguments.contains("--editor-prototype") else { return }
        var event = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed))
        let context = Unmanaged.passUnretained(self).toOpaque()
        let target = GetApplicationEventTarget()
        let status = InstallEventHandler(target, { _, _, context in
            guard let context else { return OSStatus(eventNotHandledErr) }
            let owner = Unmanaged<NotesDelegate>.fromOpaque(context).takeUnretainedValue()
            DispatchQueue.main.async { owner.quickNote() }
            return noErr
        }, 1, &event, context, &quickNoteHandler)
        guard status == noErr else { return }
        let id = EventHotKeyID(signature: 0x4E4F5445, id: 1)
        RegisterEventHotKey(UInt32(kVK_ANSI_N), UInt32(controlKey | optionKey), id, target, 0, &quickNoteKey)
    }

    func applicationWillTerminate(_ notification: Notification) {
        if let quickNoteKey { UnregisterEventHotKey(quickNoteKey) }
        if let quickNoteHandler { RemoveEventHandler(quickNoteHandler) }
    }

    func quickNote() {
        guard let model else { return }
        if quickNotePanel == nil {
            let panel = QuickNotePanel(contentRect: NSRect(x: 0, y: 0, width: 400, height: 330),
                                       styleMask: [.titled, .closable, .resizable, .utilityWindow],
                                       backing: .buffered, defer: false)
            panel.title = "Quick Note"
            panel.contentMinSize = NSSize(width: 340, height: 280)
            panel.isFloatingPanel = true
            panel.isReleasedWhenClosed = false
            panel.hidesOnDeactivate = false
            panel.contentView = NSHostingView(rootView: QuickNoteView(model: model, draft: draft))
            panel.center()
            quickNotePanel = panel
        }
        NSApp.activate(ignoringOtherApps: true)
        quickNotePanel?.makeKeyAndOrderFront(nil)
    }

    func applicationShouldTerminate(_ sender: NSApplication) -> NSApplication.TerminateReply {
        guard model?.prepareToQuit() != false else { return .terminateCancel }
        guard draft.hasContent && !draft.saved else { return .terminateNow }
        let alert = NSAlert()
        alert.messageText = "Quick Note còn nội dung chưa lưu"
        alert.addButton(withTitle: "Quay lại Quick Note")
        alert.addButton(withTitle: "Thoát và bỏ bản nháp")
        if alert.runModal() == .alertSecondButtonReturn { return .terminateNow }
        quickNote()
        return .terminateCancel
    }
}

private final class QuickNotePanel: NSPanel {
    override var canBecomeKey: Bool { true }
}

struct QuickNoteItem: Identifiable {
    let id = UUID()
    var text = ""
    var checked = false
}

@MainActor
private final class QuickNoteDraft: ObservableObject {
    @Published var title = ""
    @Published var items = [QuickNoteItem()]
    @Published var tags = ""
    @Published var saved = false
    @Published var error: String?

    var hasContent: Bool {
        !title.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty ||
        items.contains { !$0.text.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty } ||
        !tags.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty
    }

    func reset() {
        title = ""
        items = [QuickNoteItem()]
        tags = ""
        saved = false
        error = nil
    }

    func save(to model: LibraryModel) {
        let tags = tags.split(whereSeparator: \.isWhitespace).compactMap { token -> String? in
            let name = token.drop(while: { $0 == "#" })
            return name.isEmpty ? nil : "#" + name
        }.joined(separator: " ")
        do {
            try model.saveQuickNote(title: title.trimmingCharacters(in: .whitespacesAndNewlines),
                                    items: items.filter { !$0.text.trimmingCharacters(in: .whitespacesAndNewlines).isEmpty },
                                    tags: tags)
            saved = true
            error = nil
        } catch {
            self.error = error.localizedDescription
        }
    }
}

private struct QuickNoteView: View {
    @ObservedObject var model: LibraryModel
    @ObservedObject var draft: QuickNoteDraft
    @FocusState private var focus: Focus?

    private enum Focus: Hashable {
        case title, item(UUID), tags
    }

    var body: some View {
        VStack(alignment: .leading, spacing: 0) {
            ScrollView {
                VStack(alignment: .leading, spacing: 12) {
                    TextField("Tiêu đề", text: $draft.title)
                        .textFieldStyle(.plain)
                        .font(.title2.bold())
                        .focused($focus, equals: .title)
                        .onSubmit { focus = .item(draft.items[0].id) }
                    ForEach($draft.items) { $item in
                        HStack(spacing: 8) {
                            Button {
                                item.checked.toggle()
                            } label: {
                                Image(systemName: item.checked ? "checkmark.circle.fill" : "circle")
                                    .foregroundStyle(item.checked ? Color(nsColor: NotesPalette.accent) : .secondary)
                            }
                            .buttonStyle(.plain)
                            .accessibilityLabel(item.checked ? "Bỏ đánh dấu" : "Đánh dấu")
                            .accessibilityValue(item.text)
                            TextField("Việc cần làm", text: $item.text)
                                .textFieldStyle(.plain)
                                .focused($focus, equals: .item(item.id))
                                .onSubmit { addItem(after: item.id) }
                            if draft.items.count > 1 {
                                Button("Xóa mục", systemImage: "minus.circle") {
                                    let id = item.id
                                    draft.items.removeAll { $0.id == id }
                                }
                                .labelStyle(.iconOnly)
                                .buttonStyle(.plain)
                                .foregroundStyle(.secondary)
                            }
                        }
                    }
                    Button("Thêm mục", systemImage: "plus") { addItem(after: nil) }
                        .buttonStyle(.plain)
                        .foregroundStyle(.secondary)
                    TextField("#tag", text: $draft.tags)
                        .textFieldStyle(.plain)
                        .foregroundStyle(Color(nsColor: NotesPalette.tag))
                        .accessibilityLabel("Tags")
                        .focused($focus, equals: .tags)
                }
                .padding(18)
                .disabled(draft.saved)
            }
            Divider()
            VStack(alignment: .leading, spacing: 8) {
                if let error = draft.error {
                    Label(error, systemImage: "exclamationmark.circle").foregroundStyle(.red)
                }
                HStack {
                    if draft.saved {
                        Button("Ghi chú mới", systemImage: "plus") {
                            draft.reset()
                            focus = .title
                        }
                    } else {
                        Button(draft.error == nil ? "Lưu ghi chú" : "Thử lưu lại") { draft.save(to: model) }
                            .disabled(!draft.hasContent || model.busy)
                    }
                    Spacer()
                    if draft.saved {
                        Label("Đã lưu", systemImage: "checkmark").foregroundStyle(.secondary)
                    }
                }
            }
            .font(.callout)
            .padding(12)
        }
        .defaultFocus($focus, .title)
    }

    private func addItem(after id: UUID?) {
        let item = QuickNoteItem()
        let index = id.flatMap { id in draft.items.firstIndex { $0.id == id } }
        draft.items.insert(item, at: index.map { $0 + 1 } ?? draft.items.endIndex)
        focus = .item(item.id)
    }
}
