import Foundation

enum LibraryError: Error {
    case invalid, tooLarge, unsafeFile, duplicate, unreadable, changedOnDisk, ambiguousRemoval
}

final class ShortcutLibrary: ObservableObject {
    static let defaultURL = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
        .appendingPathComponent("KeyLens/shortcuts.json")
    private var document = ShortcutDocument()
    // nil represents a missing file, distinct from an existing empty JSON array.
    private var lastRead: Data?
    private let defaults: UserDefaults
    let url: URL

    @Published private(set) var custom: [CustomShortcut] = []
    @Published private(set) var loadFailed = false
    @Published private(set) var bookmarked: [String: Set<String>] = [:]
    @Published private(set) var hidden: [HiddenShortcut] = []

    init(defaults: UserDefaults = .standard, url: URL = ShortcutLibrary.defaultURL) {
        self.defaults = defaults
        self.url = url
        let decoder = JSONDecoder()
        if let data = defaults.data(forKey: "bookmarked") {
            bookmarked = (try? decoder.decode([String: Set<String>].self, from: data)) ?? [:]
        }
        if let data = defaults.data(forKey: "hidden") {
            hidden = (try? decoder.decode([HiddenShortcut].self, from: data)) ?? []
        }
        reload()
    }

    func reload() {
        do {
            let data = try Self.readIfPresent(url)
            document = try data.map(ShortcutDocument.init(data:)) ?? ShortcutDocument()
            lastRead = data
            custom = document.shortcuts
            loadFailed = false
        } catch {
            // Never replace an invalid user-edited file with an empty library.
            loadFailed = true
        }
    }

    static func requireLocal(_ url: URL) throws {
        guard url.isFileURL else { throw LibraryError.unsafeFile }
        let values = try url.resolvingSymlinksInPath().resourceValues(forKeys: [.volumeIsLocalKey, .isUbiquitousItemKey])
        guard values.volumeIsLocal == true, values.isUbiquitousItem != true else { throw LibraryError.unsafeFile }
    }

    private static func readIfPresent(_ url: URL) throws -> Data? {
        do {
            return try read(url)
        } catch CocoaError.fileReadNoSuchFile, CocoaError.fileNoSuchFile {
            return nil
        }
    }

    private static func read(_ url: URL) throws -> Data {
        try requireLocal(url)
        let values = try url.resourceValues(forKeys: [.fileSizeKey, .isRegularFileKey, .isSymbolicLinkKey])
        guard values.isRegularFile == true, values.isSymbolicLink != true else { throw LibraryError.unsafeFile }
        guard let size = values.fileSize, size <= ShortcutDocument.byteLimit else { throw LibraryError.tooLarge }
        return try Data(contentsOf: url)
    }

    private func save(_ updated: ShortcutDocument) throws {
        guard !loadFailed else { throw LibraryError.unreadable }
        let data = try updated.encoded()
        let folder = url.deletingLastPathComponent()
        try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        try Self.requireLocal(folder)

        // Coordinate the byte comparison and replacement with other cooperating writers.
        var coordinationError: NSError?
        var writeResult: Result<Void, Error>?
        NSFileCoordinator().coordinate(writingItemAt: url, options: [], error: &coordinationError) { file in
            writeResult = Result {
                guard try Self.readIfPresent(file) == self.lastRead else { throw LibraryError.changedOnDisk }
                try data.write(to: file, options: .atomic)
            }
        }
        if let coordinationError { throw coordinationError }
        guard let writeResult else { throw LibraryError.unreadable }
        try writeResult.get()
        document = updated
        lastRead = data
        custom = updated.shortcuts
    }

    @discardableResult
    func importFile(_ source: URL) throws -> Int {
        var updated = document
        let count = updated.merge(try ShortcutDocument(data: Self.read(source)))
        if count > 0 { try save(updated) }
        return count
    }

    func add(_ record: CustomShortcut) throws {
        let item = try record.normalized()
        guard !custom.contains(item) else { throw LibraryError.duplicate }
        var updated = document
        try updated.append(item)
        try save(updated)
    }

    func remove(_ record: CustomShortcut) throws {
        var updated = document
        try updated.remove(id: record.id)
        try save(updated)
        bookmarked[record.bundleID]?.remove(record.id)
        hidden.removeAll { $0.shortcutID == record.id }
        persist()
    }

    func visible(_ scanned: [Shortcut], in bundleID: String) -> [Shortcut] {
        let excluded = Set(hidden.filter { $0.bundleID == bundleID }.map(\.shortcutID))
        let extra = custom.filter { $0.bundleID == bundleID }.map(\.shortcut)
        return (scanned + extra).filter { !excluded.contains($0.id) }
    }

    func toggleBookmark(_ item: Shortcut, in bundleID: String) {
        if bookmarked[bundleID, default: []].remove(item.id) == nil {
            bookmarked[bundleID, default: []].insert(item.id)
        }
        persist()
    }

    func hide(_ item: Shortcut, in bundleID: String) {
        let record = HiddenShortcut(bundleID: bundleID, shortcutID: item.id, title: item.title, keys: item.keys)
        guard !hidden.contains(where: { $0.id == record.id }) else { return }
        hidden.append(record)
        persist()
    }

    func restore(_ record: HiddenShortcut) {
        hidden.removeAll { $0.id == record.id }
        persist()
    }

    private func persist() {
        defaults.set(try? JSONEncoder().encode(bookmarked), forKey: "bookmarked")
        defaults.set(try? JSONEncoder().encode(hidden), forKey: "hidden")
    }
}
