import AppKit
import ApplicationServices
import Carbon

final class AppDelegate: NSObject, NSApplicationDelegate, NSMenuDelegate {
    private let preferences = Preferences()
    private let language = LocalizationManager()
    private let library = ShortcutLibrary()
    private lazy var overlay = OverlayController(preferences, language, library)
    private lazy var settings = SettingsWindow(preferences, language, library) { [weak self] in
        self?.showLicense()
    }
    private var status: NSStatusItem?
    private var permissionCheck: Timer?
    private var menuTarget: AppTarget?

    func applicationDidFinishLaunching(_ notification: Notification) {
        let item = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        item.button?.image = MenuIcon.image
        item.button?.toolTip = "KeyLens"
        let menu = NSMenu()
        menu.autoenablesItems = false
        menu.delegate = self
        item.menu = menu
        status = item
        overlay.onSettings = { [weak self] in self?.openSettings() }
        configureEditMenu()
        checkAccess()
        if !AXIsProcessTrusted() { openSettings() }
    }

    private func checkAccess() {
        if AXIsProcessTrusted() {
            permissionCheck?.invalidate()
            permissionCheck = nil
            overlay.activation.start()
        } else if permissionCheck == nil {
            overlay.activation.stop()
            permissionCheck = Timer.scheduledTimer(withTimeInterval: 2, repeats: true) { [weak self] _ in
                self?.checkAccess()
            }
        }
    }

    func menuNeedsUpdate(_ menu: NSMenu) {
        checkAccess()
        menuTarget = AppTarget.frontmost
        menu.removeAllItems()
        let title = NSMenuItem(title: "KeyLens", action: nil, keyEquivalent: "")
        title.isEnabled = false
        menu.addItem(title)
        let show = menu.addItem(withTitle: language("Show Shortcuts", "Hiện phím tắt"),
                                action: #selector(showShortcuts), keyEquivalent: "")
        show.target = self
        show.isEnabled = menuTarget.map { !preferences.ignored.contains($0.bundleID) } == true &&
                         !IsSecureEventInputEnabled()
        menu.addItem(.separator())
        menu.addItem(withTitle: language.settings + "…", action: #selector(openSettings), keyEquivalent: ",").target = self
        menu.addItem(withTitle: language.about + "…", action: #selector(showAbout), keyEquivalent: "").target = self
        menu.addItem(withTitle: language.license + "…",
                     action: #selector(showLicense), keyEquivalent: "").target = self
        menu.addItem(withTitle: language("Quit KeyLens", "Thoát KeyLens"),
                     action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q").target = NSApp
    }

    @objc private func showShortcuts() {
        guard let target = menuTarget else { return }
        overlay.activation.showPinned(target)
    }

    @objc private func openSettings() {
        overlay.activation.dismiss()
        settings.show()
    }

    @objc private func showAbout() {
        overlay.activation.dismiss()
        settings.show(.about)
    }

    @objc private func showLicense() {
        overlay.activation.dismiss()
        let alert = NSAlert()
        alert.messageText = "KeyLens · GPL-3.0-only"
        alert.informativeText = language("© 2026 Lekimphi. Distributed without warranty.",
                                         "© 2026 Lekimphi. Phần mềm được cung cấp không kèm bảo hành.")
        let scroll = NSScrollView(frame: NSRect(x: 0, y: 0, width: 530, height: 310))
        scroll.hasVerticalScroller = true
        let text = NSTextView(frame: scroll.contentView.bounds)
        text.isEditable = false
        text.isVerticallyResizable = true
        text.autoresizingMask = [.width]
        text.textContainer?.widthTracksTextView = true
        text.font = NSFont.systemFont(ofSize: 12)
        text.textContainerInset = NSSize(width: 8, height: 8)
        let documents = ["NOTICE", "LICENSE"].compactMap { name -> String? in
            guard let url = Bundle.main.url(forResource: name, withExtension: "txt") else { return nil }
            return try? String(contentsOf: url, encoding: .utf8)
        }
        text.string = documents.count == 2 ? documents.joined(separator: "\n\n")
            : language("License files unavailable.", "Không đọc được tệp giấy phép.")
        scroll.documentView = text
        alert.accessoryView = scroll
        alert.addButton(withTitle: language.close)
        NSApp.activate(ignoringOtherApps: true)
        alert.runModal()
    }

    // Menu-bar agents have no default Edit menu. Let AppKit handle standard text field actions.
    private func configureEditMenu() {
        let main = NSMenu()
        let edit = NSMenu()
        main.addItem(NSMenuItem())
        let entry = NSMenuItem()
        main.addItem(entry)
        entry.submenu = edit
        for (title, selector, key) in [
            ("Undo", Selector(("undo:")), "z"), ("Cut", #selector(NSText.cut(_:)), "x"),
            ("Copy", #selector(NSText.copy(_:)), "c"), ("Paste", #selector(NSText.paste(_:)), "v"),
            ("Select All", #selector(NSText.selectAll(_:)), "a"), ("Close", #selector(NSWindow.performClose(_:)), "w")
        ] { edit.addItem(withTitle: title, action: selector, keyEquivalent: key) }
        NSApp.mainMenu = main
    }

    func applicationWillTerminate(_ notification: Notification) {
        permissionCheck?.invalidate()
        overlay.activation.stop()
        if let status { NSStatusBar.system.removeStatusItem(status) }
    }
}

let application = NSApplication.shared
LegacySettings.migrate()
let delegate = AppDelegate()
application.setActivationPolicy(.accessory)
application.delegate = delegate
application.run()
