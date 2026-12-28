import Foundation
import Testing
@testable import KeyLens

@Test func chromeAndMacMenuVariants() {
    let expected = [
        "New Tab": "Mở thẻ mới", "New Incognito Window": "Mở cửa sổ ẩn danh",
        "Reopen Closed Tab": "Mở lại thẻ vừa đóng", "Hide Google Chrome": "Ẩn Google Chrome",
        "Quit Google Chrome": "Thoát Google Chrome", "  Settings... ": "Cài đặt…",
        "Delete Browsing Data…": "Xóa dữ liệu duyệt web…", "Undo Paste": "Hoàn tác dán",
        "Always Show Bookmarks Bar": "Luôn hiện thanh dấu trang",
        "Emoji & Symbols": "Biểu tượng cảm xúc và ký hiệu", "Open\u{a0}File...": "Mở tệp…",
        "REPORT AN ISSUE…": "Báo cáo sự cố…", "Unlisted Action...": "Unlisted Action...",
        "Đóng thẻ": "Đóng thẻ"
    ]
    for (title, localized) in expected {
        #expect(VietnameseMenu.translate(title) == localized)
    }
    for key in VietnameseMenu.commands.keys { #expect(key == VietnameseMenu.key(key)) }
    for key in VietnameseMenu.groups.keys { #expect(key == VietnameseMenu.key(key)) }
}

@Test func languageChangesOnlyPresentation() throws {
    let domain = "KeyLensTranslation." + UUID().uuidString
    let defaults = try #require(UserDefaults(suiteName: domain))
    defer { defaults.removePersistentDomain(forName: domain) }
    let language = LocalizationManager(defaults: defaults)
    let item = Shortcut(id: "menu-1", group: "Edit", title: "Find › Find Next", keys: "⌘G",
                        isEnabled: true, isCustom: false)
    let custom = CustomShortcut(bundleID: "test.app", title: "New Tab", keys: "⌘T").shortcut
    language.language = .vi
    let groups = ShortcutGroup.make(items: [item, custom], bookmarks: [item.id], language: language)
    #expect(groups.map(\.name) == ["Đã đánh dấu", "Chỉnh sửa", "Phím tắt của tôi"])
    #expect(groups.first?.items == [item])
    #expect(language.command(item) == "Tìm › Tìm tiếp")
    #expect(language.command(custom) == custom.title)
    #expect(language.menuCommand("Move & Resize › Left") == "Di chuyển và đổi cỡ › Bên trái")
    #expect(language.menuCommand("Developer › JavaScript Console") == "Nhà phát triển › Bảng điều khiển JavaScript")
    #expect(language.menuCommand("Unknown › Save As…") == "Unknown › Lưu thành…")
    let hidden = HiddenShortcut(bundleID: "test.app", shortcutID: item.id, title: item.title, keys: item.keys)
    #expect(language.command(hidden) == language.command(item))
    let exported = Markdown.render(app: "Chrome", items: [item, custom], language: language)
    #expect(exported.contains("## Chỉnh sửa"))
    #expect(exported.contains("| Tìm › Tìm tiếp | ⌘G |"))
    #expect(exported.contains("| New Tab | ⌘T |"))
    language.language = .en
    #expect(language.command(item) == item.title)
    #expect(language.menuGroup(item.group) == item.group)
    #expect(language.command(hidden) == hidden.title)
}

@Test func migrationPreservesLanguageAndNeverOverwritesChanges() throws {
    let suite = "KeyLensMigration." + UUID().uuidString
    let previous = suite + ".old"
    let defaults = try #require(UserDefaults(suiteName: suite))
    let root = FileManager.default.temporaryDirectory.appendingPathComponent(suite)
    let source = root.appendingPathComponent("MyKeyClu/shortcuts.json")
    let destination = root.appendingPathComponent("KeyLens/shortcuts.json")
    defer {
        defaults.removePersistentDomain(forName: suite)
        defaults.removePersistentDomain(forName: previous)
        try? FileManager.default.removeItem(at: root)
    }
    defaults.setPersistentDomain(["language": "vi", "columns": 4, "ignored": ["test.app"]], forName: previous)
    defaults.set(2, forKey: "columns")
    try FileManager.default.createDirectory(at: source.deletingLastPathComponent(), withIntermediateDirectories: true)
    let records = [CustomShortcut(bundleID: "test.app", title: "My shortcut", keys: "⌘U")]
    try JSONEncoder().encode(records).write(to: source)
    LegacySettings.migrate(defaults: defaults, previousDomain: previous, destination: destination)
    #expect(LocalizationManager(defaults: defaults).language == .vi)
    #expect(Preferences(defaults: defaults).columns == 2)
    #expect(Preferences(defaults: defaults).ignored == ["test.app"])
    #expect(ShortcutLibrary(defaults: defaults, url: destination).custom == records)
    try Data("[]".utf8).write(to: destination)
    defaults.set("en", forKey: "language")
    LegacySettings.migrate(defaults: defaults, previousDomain: previous, destination: destination)
    #expect(LocalizationManager(defaults: defaults).language == .en)
    #expect(ShortcutLibrary(defaults: defaults, url: destination).custom.isEmpty)
    #expect(ShortcutLibrary(defaults: defaults, url: source).custom == records)
}
