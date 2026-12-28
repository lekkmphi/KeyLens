import AppKit
import UniformTypeIdentifiers

enum Markdown {
    static func render(app: String, items: [Shortcut], language: LocalizationManager) -> String {
        let groups = ShortcutGroup.make(items: items, bookmarks: [], language: language)
        var sections = ["# " + escaped(app)]
        for group in groups {
            var lines = ["## " + escaped(group.name), "",
                         language("| Command | Shortcut |", "| Lệnh | Phím tắt |"), "| --- | --- |"]
            for item in group.items {
                lines.append("| \(escaped(language.command(item))) | \(escaped(item.keys)) |")
            }
            sections.append(lines.joined(separator: "\n"))
        }
        return sections.joined(separator: "\n\n") + "\n"
    }

    private static func escaped(_ text: String) -> String {
        let plain = text.components(separatedBy: .newlines).joined(separator: " ")
        return plain.reduce(into: "") { result, char in
            if "\\|*_\u{60}[]<>#~".contains(char) { result.append("\\") }
            result.append(char)
        }
    }

    static func save(app: String, items: [Shortcut], language: LocalizationManager) {
        let panel = NSSavePanel()
        panel.title = language("Export shortcuts", "Xuất phím tắt")
        panel.nameFieldStringValue = app.replacingOccurrences(of: "/", with: "-") + ".md"
        if let markdown = UTType(filenameExtension: "md") { panel.allowedContentTypes = [markdown] }
        NSApp.activate(ignoringOtherApps: true)
        guard panel.runModal() == .OK, let dest = panel.url else { return }
        do {
            try ShortcutLibrary.requireLocal(dest.deletingLastPathComponent())
            try render(app: app, items: items, language: language).write(to: dest, atomically: true, encoding: .utf8)
        } catch {
            let alert = NSAlert()
            alert.messageText = language("Couldn’t export shortcuts", "Không thể xuất phím tắt")
            alert.informativeText = language("Choose a writable local folder.", "Chọn một thư mục cục bộ có quyền ghi.")
            alert.runModal()
        }
    }
}
