import Foundation

enum LibraryError: Error { case invalid, tooLarge, unsafeFile, duplicate, unreadable }

final class ShortcutLibrary: ObservableObject {
    static let defaultURL = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
        .appendingPathComponent("KeyLens/shortcuts.json")
    private static let byteLimit = 2_000_000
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
            custom = FileManager.default.fileExists(atPath: url.path) ? try Self.read(url) : []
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

    private static func read(_ url: URL) throws -> [CustomShortcut] {
        try requireLocal(url)
        let values = try url.resourceValues(forKeys: [.fileSizeKey, .isRegularFileKey])
        guard values.isRegularFile == true else { throw LibraryError.unsafeFile }
        guard let size = values.fileSize, size <= byteLimit else { throw LibraryError.tooLarge }
        let data = try Data(contentsOf: url)
        guard let records = try? JSONDecoder().decode([CustomShortcut].self, from: data)
        else { throw LibraryError.invalid }
        guard records.count <= 5000 else { throw LibraryError.tooLarge }
        var seen = Set<String>()
        return try records.map { try $0.normalized() }.filter { seen.insert($0.id).inserted }
    }

    private func save(_ records: [CustomShortcut]) throws {
        guard !loadFailed else { throw LibraryError.unreadable }
        if FileManager.default.fileExists(atPath: url.path) {
            guard try Self.read(url) == custom else { throw LibraryError.unreadable }
        } else if !custom.isEmpty {
            throw LibraryError.unreadable
        }
        let encoder = JSONEncoder()
        encoder.outputFormatting = [.prettyPrinted, .sortedKeys, .withoutEscapingSlashes]
        let data = try encoder.encode(records)
        guard data.count <= Self.byteLimit, records.count <= 5000 else { throw LibraryError.tooLarge }
        let folder = url.deletingLastPathComponent()
        try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)
        try Self.requireLocal(folder)
        try data.write(to: url, options: .atomic)
        custom = records
    }

    @discardableResult
    func importFile(_ source: URL) throws -> Int {
        let existing = Set(custom.map(\.id))
        let added = try Self.read(source).filter { !existing.contains($0.id) }
        try save(custom + added)
        return added.count
    }

    func add(_ record: CustomShortcut) throws {
        let item = try record.normalized()
        guard !custom.contains(item) else { throw LibraryError.duplicate }
        try save(custom + [item])
    }

    func remove(_ record: CustomShortcut) throws {
        try save(custom.filter { $0.id != record.id })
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
