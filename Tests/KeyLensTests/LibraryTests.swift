import Foundation
import Testing
@testable import KeyLens

private final class Fixture {
    let name = "KeyLensTests." + UUID().uuidString
    lazy var defaults = UserDefaults(suiteName: name)!
    lazy var folder = FileManager.default.temporaryDirectory.appendingPathComponent(name, isDirectory: true)
    lazy var url = folder.appendingPathComponent("shortcuts.json")
    lazy var library = ShortcutLibrary(defaults: defaults, url: url)
    lazy var language = LocalizationManager(defaults: defaults)
    let record = CustomShortcut(bundleID: "test.app", title: "Play | Stop", keys: "⇧P")

    deinit {
        defaults.removePersistentDomain(forName: name)
        try? FileManager.default.removeItem(at: folder)
    }
}

@Test func savedPreferencesAndLiveSwitching() {
    let f = Fixture()
    let prefs = Preferences(defaults: f.defaults)
    #expect(prefs.mode == .doubleTap)
    prefs.mode = .singleHold
    prefs.ignored.insert("org.example.game")
    prefs.columns = 5
    f.language.language = .en
    #expect(f.language.mine == "My Shortcuts")
    f.language.language = .vi
    #expect(f.language.mine == "Phím tắt của tôi")
    let reloaded = Preferences(defaults: f.defaults)
    #expect(reloaded.mode == .singleHold)
    #expect(reloaded.columns == 5)
    #expect(reloaded.ignored.contains("org.example.game"))
    #expect(LocalizationManager(defaults: f.defaults).language == .vi)
}

@Test func bookmarkHideAndRestoreAreScopedAndDurable() throws {
    let f = Fixture()
    try f.library.add(f.record)
    let id = f.record.bundleID
    let item = try #require(f.library.visible([], in: id).first)
    #expect(item.isCustom && !item.isEnabled)
    #expect(f.library.visible([], in: "another.app").isEmpty)
    f.library.toggleBookmark(item, in: id)
    f.library.hide(item, in: id)
    let library = ShortcutLibrary(defaults: f.defaults, url: f.url)
    #expect(library.visible([], in: id).isEmpty)
    #expect(library.bookmarked[id] == [item.id])
    let hidden = try #require(library.hidden.first)
    library.restore(hidden)
    #expect(library.visible([], in: id) == [item])
    try library.remove(f.record)
    #expect(library.bookmarked[id]?.isEmpty == true)
}

@Test func importMergesAndRejectsInvalidRecordsAtomically() throws {
    let f = Fixture()
    try f.library.add(f.record)
    let file = f.folder.appendingPathComponent("input.json")
    let added = CustomShortcut(bundleID: "test.app", title: "Zoom", keys: "Z")
    try JSONEncoder().encode([f.record, added, added]).write(to: file)
    let count = try f.library.importFile(file)
    #expect(count == 1)
    #expect(f.library.custom.count == 2)
    let contents = try Data(contentsOf: f.url)
    let invalid = CustomShortcut(bundleID: " ", title: "Test", keys: "⇧")
    try JSONEncoder().encode([added, invalid]).write(to: file)
    #expect(throws: LibraryError.invalid) { try f.library.importFile(file) }
    #expect(try Data(contentsOf: f.url) == contents)
    try Data("bad json".utf8).write(to: f.url)
    f.library.reload()
    #expect(f.library.loadFailed)
    #expect(throws: LibraryError.unreadable) { try f.library.remove(added) }
    #expect(try String(contentsOf: f.url, encoding: .utf8) == "bad json")
}

@Test func bookmarksAppearFirstAndExportDoesNotDuplicateThem() {
    let f = Fixture()
    f.language.language = .en
    let item = f.record.shortcut
    let groups = ShortcutGroup.make(items: [item], bookmarks: [item.id], language: f.language)
    #expect(groups.map(\.name) == ["Bookmarked", "My Shortcuts"])
    let export = Markdown.render(app: "Demo", items: [item], language: f.language)
    #expect(export.contains("Play \\| Stop"))
    #expect(export.components(separatedBy: "⇧P").count == 2)
    f.language.language = .vi
    #expect(Markdown.render(app: "Demo", items: [item], language: f.language).contains("| Lệnh | Phím tắt |"))
}

@Test func manualFileEditsArePreservedUntilReload() throws {
    let f = Fixture()
    try f.library.add(f.record)
    let replacement = CustomShortcut(bundleID: "editor", title: "Copy Style", keys: "⌥⌘C")
    let data = try JSONEncoder().encode([replacement])
    try data.write(to: f.url)
    #expect(throws: LibraryError.unreadable) { try f.library.remove(f.record) }
    #expect(try Data(contentsOf: f.url) == data)
    f.library.reload()
    #expect(f.library.custom == [replacement])
}
