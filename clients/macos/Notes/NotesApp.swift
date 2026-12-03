import AppKit
import Carbon
import NotesCore
import SwiftUI

@main
struct NotesApp: App {
    @StateObject private var model: LibraryModel
    @NSApplicationDelegateAdaptor(NotesDelegate.self) private var delegate
    @State private var textKit2Status = "TextKit 2 · Bảng thử nghiệm"
    private let textKit2Prototype = ProcessInfo.processInfo.arguments.contains("--textkit2-table-prototype")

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
            } else if ProcessInfo.processInfo.arguments.contains("--editor-prototype") {
                EditorPrototype(version: coreVersion())
                    .frame(minWidth: 600, minHeight: 420)
            } else {
                LibraryView(model: model)
                    .frame(minWidth: 750, minHeight: 450)
                    .onAppear { delegate.model = model }
            }
        }
        .defaultSize(width: 1100, height: 700)
        .commands {
            CommandGroup(after: .newItem) {
                if !textKit2Prototype {
                    Button("Quick Note") { model.newNote(inInbox: true) }
                        .keyboardShortcut("n", modifiers: [.command, .shift])
                }
            }
            CommandGroup(replacing: .undoRedo) {
                Button("Hoàn tác") { history(redo: false) }.keyboardShortcut("z", modifiers: .command)
                Button("Làm lại") { history(redo: true) }.keyboardShortcut("z", modifiers: [.command, .shift])
            }
        }
    }

    private func history(redo: Bool) {
        if textKit2Prototype {
            TextKit2TablePrototype.history(redo: redo)
        } else { model.history(redo: redo) }
    }
}


@MainActor
private final class NotesDelegate: NSObject, NSApplicationDelegate {
    weak var model: LibraryModel?

    private var quickNoteHandler: EventHandlerRef?
    private var quickNoteKey: EventHotKeyRef?

    func applicationDidFinishLaunching(_ notification: Notification) {
        let arguments = ProcessInfo.processInfo.arguments
        guard !arguments.contains("--textkit2-table-prototype") else { return }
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

    private func quickNote() {
        NSApp.activate(ignoringOtherApps: true)
        NSApp.windows.first { $0.identifier?.rawValue == "library" || $0.title == "Notes" }?.makeKeyAndOrderFront(nil)
        model?.newNote(inInbox: true)
    }

    func applicationShouldTerminate(_ sender: NSApplication) -> NSApplication.TerminateReply {
        model?.prepareToQuit() == false ? .terminateCancel : .terminateNow
    }
}
