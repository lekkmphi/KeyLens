import AppKit
import SwiftUI
import Testing
@testable import KeyLens

@MainActor
@Test func overlayLayoutAndLiveLocalization() throws {
    _ = NSApplication.shared
    let domain = "KeyLensViewTest." + UUID().uuidString
    let defaults = try #require(UserDefaults(suiteName: domain))
    defer { defaults.removePersistentDomain(forName: domain) }
    let preferences = Preferences(defaults: defaults)
    let library = ShortcutLibrary(defaults: defaults, url: FileManager.default.temporaryDirectory.appendingPathComponent(domain))
    let language = LocalizationManager(defaults: defaults)
    language.language = .en
    let target = AppTarget(pid: 0, bundleID: "com.google.Chrome", name: "Google Chrome")
    let model = OverlayModel(target: target, pinned: true)
    var snapshot = MenuSnapshot(target: target)
    let groups: [(String, [(String, String)])] = [
        ("Chrome", [("Settings…", "⌘,"), ("Delete Browsing Data…", "⇧⌘⌫"),
                    ("Hide Google Chrome", "⌘H"), ("Hide Others", "⌥⌘H"), ("Quit Google Chrome", "⌘Q")]),
        ("File", [("New Tab", "⌘T"), ("New Window", "⌘N"), ("New Incognito Window", "⇧⌘N"),
                  ("Reopen Closed Tab", "⇧⌘T"), ("Open File…", "⌘O"), ("Open Location…", "⌘L"),
                  ("Close Window", "⇧⌘W"), ("Save Page As…", "⌘S"), ("Print Using System Dialog…", "⌥⌘P")]),
        ("Edit", [("Undo", "⌘Z"), ("Redo", "⇧⌘Z"), ("Cut", "⌘X"), ("Copy", "⌘C"), ("Paste", "⌘V"),
                  ("Paste and Match Style", "⇧⌘V"), ("Select All", "⌘A"), ("Find › Find Next", "⌘G"),
                  ("Spelling and Grammar › Check Document Now", "⌘;")]),
        ("View", [("Always Show Bookmarks Bar", "⇧⌘B"), ("Always Show Toolbar in Full Screen", "⇧⌘F"),
                  ("Reload This Page", "⌘R"), ("Developer › JavaScript Console", "⌥⌘J")]),
        ("Bookmarks", [("Open Bookmark Manager", "⌥⌘B"), ("Bookmark This Tab…", "⌘D")])
    ]
    for (group, titles) in groups {
        for (title, keys) in titles {
            snapshot.items.append(Shortcut(id: group + title, group: group, title: title, keys: keys,
                                           isEnabled: title != "Redo", isCustom: false))
        }
    }
    model.snapshot = snapshot
    library.toggleBookmark(snapshot.items[5], in: target.bundleID)
    let view = OverlayView(model: model, preferences: preferences, language: language, library: library, columns: 3)
    let host = NSHostingView(rootView: view)
    host.sizingOptions = []
    let bounds = NSRect(x: 0, y: 0, width: 990, height: 640)
    let window = NSPanel(contentRect: bounds, styleMask: [.borderless, .nonactivatingPanel],
                         backing: .buffered, defer: false)
    window.contentView = host
    window.setFrame(bounds, display: false)
    for locale in [Language.en, Language.vi] {
        language.language = locale
        window.appearance = NSAppearance(named: locale == .en ? .aqua : .darkAqua)
        host.layoutSubtreeIfNeeded()
        #expect(host.bounds == bounds)
        if ProcessInfo.processInfo.environment["KEYLENS_PREVIEW"] == "1" {
            let rep = try #require(host.bitmapImageRepForCachingDisplay(in: bounds))
            host.cacheDisplay(in: bounds, to: rep)
            let data = try #require(rep.representation(using: .png, properties: [:]))
            try data.write(to: URL(fileURLWithPath: ".build/overlay-\(locale.rawValue).png"))
        }
    }
}
