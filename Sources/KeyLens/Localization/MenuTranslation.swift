import Foundation

extension LocalizationManager {
    func menuGroup(_ source: String) -> String {
        guard language == .vi else { return source }
        return VietnameseMenu.groups[VietnameseMenu.key(source)] ?? source
    }

    func command(_ shortcut: Shortcut) -> String {
        guard !shortcut.isCustom else { return shortcut.title }
        return menuCommand(shortcut.title)
    }

    func command(_ hidden: HiddenShortcut) -> String {
        guard !hidden.shortcutID.hasPrefix("custom\u{1F}") else { return hidden.title }
        return menuCommand(hidden.title)
    }

    func menuCommand(_ source: String) -> String {
        guard language == .vi else { return source }
        return source.components(separatedBy: " › ").map(VietnameseMenu.translate).joined(separator: " › ")
    }
}

/// Display only. Menu IDs, AX validation and the stored source names always use the original text.
enum VietnameseMenu {
    static func key(_ source: String) -> String {
        source.split(whereSeparator: { $0.isWhitespace }).joined(separator: " ").lowercased()
            .replacingOccurrences(of: " & ", with: " and ")
    }

    static func translate(_ source: String) -> String {
        var text = source.trimmingCharacters(in: .whitespacesAndNewlines)
        let suffix = text.hasSuffix("…") ? 1 : (text.hasSuffix("...") ? 3 : 0)
        if suffix > 0 { text = String(text.dropLast(suffix)).trimmingCharacters(in: .whitespaces) }
        let lookup = key(text)
        guard let matched = commands[lookup] ?? groups[lookup] ?? dynamic(text) else { return source }
        return matched + (suffix > 0 ? "…" : "")
    }

    private static func dynamic(_ text: String) -> String? {
        // Preserve application names, project names and variable command arguments.
        for (start, translated) in [("Hide ", "Ẩn "), ("Show ", "Hiện "), ("Quit ", "Thoát "),
                                    ("About ", "Giới thiệu "), ("Search with ", "Tìm bằng "),
                                    ("Move to ", "Di chuyển đến "), ("Switch to ", "Chuyển sang "),
                                    ("Undo ", "Hoàn tác "), ("Redo ", "Làm lại ")] {
            guard text.lowercased().hasPrefix(start.lowercased()) else { continue }
            let rest = String(text.dropFirst(start.count))
            if ["Undo ", "Redo ", "Show ", "Hide "].contains(start),
               let known = commands[key(rest)] ?? groups[key(rest)] {
                return translated + known.lowercased()
            }
            return translated + rest
        }
        return nil
    }
}
