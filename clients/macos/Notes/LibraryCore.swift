import AppKit
import LocalAuthentication
import NotesCore
import Security

struct Folder: Decodable, Identifiable {
    let id: String
    let parentID: String?
    let name: String
    private let storedKind: String
    private let smartQuery: SmartMarker?

    private struct SmartMarker: Decodable {}
    var kind: String { smartQuery == nil ? storedKind : "smart" }

    enum CodingKeys: String, CodingKey {
        case id, name
        case storedKind = "kind"
        case smartQuery = "smart_query"
        case parentID = "parent_id"
    }
}

struct NoteSummary: Decodable, Identifiable {
    let id: String
    let folderID: String
    let title: String
    let snippet: String
    let deleted: Bool
    let locked: Bool
    let pinned: Bool
    let updatedAt: Int64

    enum CodingKeys: String, CodingKey {
        case id, title, snippet, deleted, locked, pinned
        case folderID = "folder_id"
        case updatedAt = "updated_at"
    }

    var displayTitle: String { title.isEmpty ? "Ghi chú mới" : title }
    var updatedDate: Date { Date(timeIntervalSince1970: Double(updatedAt) / 1000) }
}

struct NoteError: LocalizedError {
    let message: String
    var code: String? = nil
    var errorDescription: String? { message }
}

private struct Reply<Value: Decodable>: Decodable {
    let value: Value?
    let hasValue: Bool

    let error: String?
    let code: String?

    enum CodingKeys: String, CodingKey { case value, error, code }

    init(from decoder: Decoder) throws {
        let container = try decoder.container(keyedBy: CodingKeys.self)
        hasValue = container.contains(.value)
        error = try container.decodeIfPresent(String.self, forKey: .error)
        code = try container.decodeIfPresent(String.self, forKey: .code)
        value = if hasValue && Value.self != EmptyReply.self {
            try container.decode(Value.self, forKey: .value)
        } else { nil }
    }
}

struct EmptyReply: Decodable {}

func request<Value: Decodable>(_ session: DesktopSession, _ type: String,
                               _ fields: [String: Any] = [:]) throws -> Value {
    var payload = fields
    payload["type"] = type
    let data = try JSONSerialization.data(withJSONObject: payload)
    let response = session.call(request: String(decoding: data, as: UTF8.self))
    let reply = try JSONDecoder().decode(Reply<Value>.self, from: Data(response.utf8))
    if let error = reply.error { throw NoteError(message: error, code: reply.code) }
    if reply.hasValue, let empty = EmptyReply() as? Value { return empty }
    guard let value = reply.value else { throw NoteError(message: "Phản hồi từ Notes core bị thiếu.") }
    return value
}

struct LibraryKeychain {
    let root: URL

    private func query(_ account: String, biometric: Bool) -> [String: Any] {
        var query: [String: Any] = [
            kSecClass as String: kSecClassGenericPassword,
            kSecAttrService as String: "com.notes.macos",
            kSecAttrAccount as String: root.standardizedFileURL.path + ":" + account
        ]
        if biometric { query[kSecUseDataProtectionKeychain as String] = true }
        return query
    }

    func read(_ account: String, context: LAContext? = nil) throws -> Data? {
        var query = query(account, biometric: context != nil)
        query[kSecReturnData as String] = true
        query[kSecMatchLimit as String] = kSecMatchLimitOne
        if let context { query[kSecUseAuthenticationContext as String] = context }
        var result: CFTypeRef?
        let status = SecItemCopyMatching(query as CFDictionary, &result)
        if status == errSecItemNotFound { return nil }
        try check(status)
        guard let data = result as? Data else { throw NoteError(message: "Dữ liệu Keychain không hợp lệ.") }
        return data
    }

    func save(_ data: Data, as account: String, biometric: Bool = false) throws {
        var item = query(account, biometric: biometric)
        item[kSecValueData as String] = data
        if biometric {
            var error: Unmanaged<CFError>?
            guard let control = SecAccessControlCreateWithFlags(nil, kSecAttrAccessibleWhenUnlockedThisDeviceOnly,
                                                                .biometryCurrentSet, &error) else {
                throw NoteError(message: "Không thể thiết lập truy cập bằng Touch ID.")
            }
            item[kSecAttrAccessControl as String] = control
        }
        let status = SecItemAdd(item as CFDictionary, nil)
        if status == errSecDuplicateItem {
            try check(SecItemUpdate(query(account, biometric: biometric) as CFDictionary,
                                    [kSecValueData as String: data] as CFDictionary))
        } else { try check(status) }
    }

    func remove(_ account: String, biometric: Bool = false) throws {
        let status = SecItemDelete(query(account, biometric: biometric) as CFDictionary)
        if status != errSecItemNotFound { try check(status) }
    }

    func databaseKey() throws -> String {
        if let data = try read("database"), let key = String(data: data, encoding: .utf8) { return key }
        let database = root.appendingPathComponent("notes.sqlite3")
        if FileManager.default.fileExists(atPath: database.path) {
            let file = try FileHandle(forReadingFrom: database)
            defer { try? file.close() }
            let header = try file.read(upToCount: 16)
            if header != Data("SQLite format 3\0".utf8) {
                throw NoteError(message: "Không tìm thấy khóa của kho ghi chú trong Keychain.")
            }
        }
        var bytes = [UInt8](repeating: 0, count: 32)
        try check(SecRandomCopyBytes(kSecRandomDefault, bytes.count, &bytes))
        let key = bytes.map { String(format: "%02x", $0) }.joined()
        try save(Data(key.utf8), as: "database")
        return key
    }

    private func check(_ status: OSStatus) throws {
        guard status == errSecSuccess else {
            throw NoteError(message: SecCopyErrorMessageString(status, nil) as String? ?? "Keychain (\(status))")
        }
    }
}
