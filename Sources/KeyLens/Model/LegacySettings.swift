import Foundation

/// Only copy KeyLens preferences and shortcut data. System permissions belong to macOS.
enum LegacySettings {
    static func migrate(defaults: UserDefaults = .standard,
                        previousDomain: String = "local.mykeyclu.MyKeyClu",
                        destination: URL = ShortcutLibrary.defaultURL) {
        guard !defaults.bool(forKey: "importedLegacySettings") else { return }
        let previous = defaults.persistentDomain(forName: previousDomain) ?? [:]
        for key in ["language", "mode", "holdDelay", "theme", "fontSize", "columns",
                    "zebra", "ignored", "bookmarked", "hidden"] where defaults.object(forKey: key) == nil {
            if let value = previous[key] { defaults.set(value, forKey: key) }
        }

        let folder = destination.deletingLastPathComponent()
        let source = folder.deletingLastPathComponent().appendingPathComponent("MyKeyClu/shortcuts.json")
        let files = FileManager.default
        if !files.fileExists(atPath: destination.path), files.fileExists(atPath: source.path) {
            do {
                try ShortcutLibrary.requireLocal(source)
                let values = try source.resourceValues(forKeys: [.isRegularFileKey, .isSymbolicLinkKey, .fileSizeKey])
                guard values.isRegularFile == true, values.isSymbolicLink != true,
                      let size = values.fileSize, size <= ShortcutDocument.byteLimit else { return }
                try files.createDirectory(at: folder, withIntermediateDirectories: true)
                try ShortcutLibrary.requireLocal(folder)
                try files.copyItem(at: source, to: destination)
            } catch {
                return // Retry on the next launch without replacing either file.
            }
        }
        defaults.set(true, forKey: "importedLegacySettings")
    }
}
