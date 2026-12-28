import AppKit

struct AppTarget: Equatable {
    let pid: pid_t
    let bundleID: String
    let name: String

    static var frontmost: Self? {
        guard let app = NSWorkspace.shared.frontmostApplication, app.processIdentifier != getpid(),
              let id = app.bundleIdentifier, !id.isEmpty else { return nil }
        return Self(pid: app.processIdentifier, bundleID: id, name: app.localizedName ?? id)
    }
}

struct Shortcut: Identifiable, Hashable {
    let id: String
    let group: String
    let title: String
    let keys: String
    let isEnabled: Bool
    let isCustom: Bool
}

struct CustomShortcut: Codable, Identifiable, Hashable {
    var bundleID: String
    var title: String
    var keys: String

    var id: String { "custom\u{1F}\(bundleID)\u{1F}\(title)\u{1F}\(keys)" }
    var shortcut: Shortcut {
        Shortcut(id: id, group: "", title: title, keys: keys, isEnabled: false, isCustom: true)
    }

    func normalized() throws -> Self {
        let item = Self(bundleID: bundleID.trimmingCharacters(in: .whitespacesAndNewlines),
                        title: title.trimmingCharacters(in: .whitespacesAndNewlines),
                        keys: keys.trimmingCharacters(in: .whitespacesAndNewlines))
        guard Self.validBundle(item.bundleID), !item.title.isEmpty, item.title.count <= 240,
              !item.keys.isEmpty, item.keys.count <= 64,
              (item.title + item.keys).rangeOfCharacter(from: .controlCharacters) == nil
        else { throw LibraryError.invalid }
        return item
    }

    static func validBundle(_ id: String) -> Bool {
        !id.isEmpty && id.utf8.count <= 255 &&
        id.utf8.allSatisfy { (65...90).contains($0) || (97...122).contains($0) ||
            (48...57).contains($0) || [45, 46, 95].contains($0) }
    }
}

struct HiddenShortcut: Codable, Identifiable, Equatable {
    let bundleID: String
    let shortcutID: String
    let title: String
    let keys: String
    var id: String { bundleID + "\u{1F}" + shortcutID }
}

struct ShortcutGroup: Identifiable, Equatable {
    let id: String
    let name: String
    var items: [Shortcut]

    static func make(items: [Shortcut], bookmarks: Set<String>, language: LocalizationManager) -> [Self] {
        var groups: [Self] = []
        var indices: [String: Int] = [:]
        let favorites = items.filter { bookmarks.contains($0.id) }
        if !favorites.isEmpty {
            groups.append(Self(id: "bookmarks", name: language.bookmarks, items: favorites))
        }
        for item in items {
            let groupID = item.isCustom ? "custom" : "menu:" + item.group
            if let index = indices[groupID] {
                groups[index].items.append(item)
            } else {
                indices[groupID] = groups.count
                let name = item.isCustom ? language.mine : language.menuGroup(item.group)
                groups.append(Self(id: groupID, name: name, items: [item]))
            }
        }
        return groups
    }
}
