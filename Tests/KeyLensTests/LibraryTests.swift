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
    #expect(throws: LibraryError.changedOnDisk) { try f.library.remove(f.record) }
    #expect(try Data(contentsOf: f.url) == data)
    f.library.reload()
    #expect(f.library.custom == [replacement])
}

@Test func metadataOnlyChangeBlocksSaveUntilReload() throws {
    let f = Fixture()
    try f.library.add(f.record)
    let changed = Data(#"[{"bundleID":"test.app","title":"Play | Stop","keys":"⇧P","note":"Keep me"}]"#.utf8)
    try changed.write(to: f.url)
    let other = CustomShortcut(bundleID: "test.app", title: "Next", keys: "N")
    #expect(throws: LibraryError.changedOnDisk) { try f.library.add(other) }
    #expect(try Data(contentsOf: f.url) == changed)
    #expect(f.library.custom == [f.record])
    f.library.reload()
    try f.library.add(other)
    let rows = try #require(JSONSerialization.jsonObject(with: Data(contentsOf: f.url)) as? [[String: Any]])
    #expect(rows.first?["note"] as? String == "Keep me")
    #expect(rows.count == 2)
}

@Test func importedMetadataSurvivesAddRemoveAndReload() throws {
    let f = Fixture()
    try f.library.add(f.record)
    let source = f.folder.appendingPathComponent("external.json")
    let extended = #"{"bundleID":"test.app","title":"Zoom","keys":"Z","meta":[true,null,{"note":"a \"quote\" and } , { \\","n":1234567890123456789012345678901234567890}]}"#
    let input = Data(("[" + extended + "]").utf8)
    try input.write(to: source)
    let count = try f.library.importFile(source)
    #expect(count == 1)
    f.library.reload()
    try f.library.remove(f.record)
    try f.library.add(f.record)
    #expect(try String(contentsOf: f.url, encoding: .utf8).contains(extended))
    #expect(try Data(contentsOf: source) == input)
}

@Test func whitespaceAndRepeatedChangesBlockImportAndDeletion() throws {
    let f = Fixture()
    try f.library.add(f.record)
    f.library.hide(f.record.shortcut, in: f.record.bundleID)
    let source = f.folder.appendingPathComponent("extra.json")
    let extra = CustomShortcut(bundleID: "example.app", title: "Example", keys: "⌘K")
    try JSONEncoder().encode([extra]).write(to: source)
    var bytes = try Data(contentsOf: f.url)
    bytes.append(0x20)
    try bytes.write(to: f.url)
    #expect(throws: LibraryError.changedOnDisk) { try f.library.importFile(source) }
    #expect(try Data(contentsOf: f.url) == bytes)
    f.library.reload()
    bytes.append(0x0A)
    try bytes.write(to: f.url)
    #expect(throws: LibraryError.changedOnDisk) { try f.library.remove(f.record) }
    #expect(f.library.hidden.count == 1)
    #expect(try Data(contentsOf: f.url) == bytes)
    f.library.reload()
    let count = try f.library.importFile(source)
    #expect(count == 1)
}

@Test func missingAndNewEmptyFilesAreDifferent() throws {
    let f = Fixture()
    let library = f.library
    try FileManager.default.createDirectory(at: f.folder, withIntermediateDirectories: true)
    let empty = Data("[]".utf8)
    try empty.write(to: f.url)
    #expect(throws: LibraryError.changedOnDisk) { try library.add(f.record) }
    #expect(try Data(contentsOf: f.url) == empty)
    library.reload()
    try FileManager.default.removeItem(at: f.url)
    #expect(throws: LibraryError.changedOnDisk) { try library.add(f.record) }
    #expect(!FileManager.default.fileExists(atPath: f.url.path))
    library.reload()
    try library.add(f.record)
    #expect(library.custom == [f.record])
}

@Test func twoEditorsMustReloadBeforeMerging() throws {
    let f = Fixture()
    try f.library.add(f.record)
    let second = ShortcutLibrary(defaults: f.defaults, url: f.url)
    let extra = CustomShortcut(bundleID: "test.app", title: "Another", keys: "A")
    try f.library.add(extra)
    #expect(throws: LibraryError.changedOnDisk) { try second.remove(f.record) }
    second.reload()
    #expect(second.custom == [f.record, extra])
    try second.remove(f.record)
    f.library.reload()
    #expect(f.library.custom == [extra])
}

@Test func duplicateRowsKeepDistinctMetadataAndNoOpImportLeavesBytesAlone() throws {
    let f = Fixture()
    try FileManager.default.createDirectory(at: f.folder, withIntermediateDirectories: true)
    let raw = Data(#"[{"bundleID":"test.app","title":"Play | Stop","keys":"⇧P","note":"one"},{"bundleID":"test.app","title":"Play | Stop","keys":"⇧P","note":"two"}]"#.utf8)
    try raw.write(to: f.url)
    let count = try f.library.importFile(f.url)
    #expect(count == 0)
    #expect(try Data(contentsOf: f.url) == raw)
    #expect(throws: LibraryError.ambiguousRemoval) { try f.library.remove(f.record) }
    #expect(try Data(contentsOf: f.url) == raw)
    try f.library.add(CustomShortcut(bundleID: "test.app", title: "Pause", keys: "P"))
    let rows = try #require(JSONSerialization.jsonObject(with: Data(contentsOf: f.url)) as? [[String: Any]])
    #expect(rows.compactMap { $0["note"] as? String } == ["one", "two"])
}
