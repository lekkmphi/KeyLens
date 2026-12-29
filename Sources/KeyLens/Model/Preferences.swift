import AppKit
import SwiftUI

enum Language: String, CaseIterable { case en, vi }

final class LocalizationManager: ObservableObject {
    private let defaults: UserDefaults
    @Published var language: Language {
        didSet { defaults.set(language.rawValue, forKey: "language") }
    }

    init(defaults: UserDefaults = .standard) {
        self.defaults = defaults
        let initial = Locale.preferredLanguages.first?.hasPrefix("vi") == true ? Language.vi : .en
        language = defaults.string(forKey: "language").flatMap(Language.init(rawValue:)) ?? initial
    }

    func callAsFunction(_ english: String, _ vietnamese: String) -> String {
        language == .vi ? vietnamese : english
    }

    var mine: String { self("My Shortcuts", "Phím tắt của tôi") }
    var settings: String { self("Settings", "Cài đặt") }
    var about: String { self("About Us", "Giới thiệu") }
    var license: String { self("License", "Giấy phép") }
    var bookmarks: String { self("Bookmarked", "Đã đánh dấu") }
    var ignored: String { self("Ignored Apps", "Ứng dụng bỏ qua") }
    var close: String { self("Close", "Đóng") }
    var cancel: String { self("Cancel", "Hủy") }
    var hide: String { self("Hide shortcut", "Ẩn phím tắt") }
    func bookmark(_ selected: Bool) -> String {
        selected ? self("Remove bookmark", "Bỏ đánh dấu") : self("Bookmark", "Đánh dấu")
    }
}

enum ActivationMode: String { case doubleTap, singleHold }
enum DismissMode: String { case escape, release }

enum Theme: String, CaseIterable {
    case system, light, dark
    var appearance: NSAppearance? {
        switch self {
        case .system: return nil
        case .light: return NSAppearance(named: .aqua)
        case .dark: return NSAppearance(named: .darkAqua)
        }
    }
}

final class Preferences: ObservableObject {
    private let defaults: UserDefaults
    @Published var mode: ActivationMode { didSet { defaults.set(mode.rawValue, forKey: "mode") } }
    @Published var dismissMode: DismissMode { didSet { defaults.set(dismissMode.rawValue, forKey: "dismissMode") } }
    @Published var holdDelay: Double { didSet { defaults.set(holdDelay, forKey: "holdDelay") } }
    @Published var theme: Theme { didSet { defaults.set(theme.rawValue, forKey: "theme") } }
    @Published var fontSize: Int { didSet { defaults.set(fontSize, forKey: "fontSize") } }
    @Published var columns: Int { didSet { defaults.set(columns, forKey: "columns") } }
    @Published var zebra: Bool { didSet { defaults.set(zebra, forKey: "zebra") } }
    @Published var ignored: Set<String> { didSet { defaults.set(ignored.sorted(), forKey: "ignored") } }

    init(defaults: UserDefaults = .standard) {
        self.defaults = defaults
        mode = defaults.string(forKey: "mode").flatMap(ActivationMode.init(rawValue:)) ?? .doubleTap
        dismissMode = defaults.string(forKey: "dismissMode").flatMap(DismissMode.init(rawValue:)) ?? .escape
        let delay = defaults.double(forKey: "holdDelay")
        holdDelay = [1, 1.5, 2].contains(delay) ? delay : 1.5
        theme = defaults.string(forKey: "theme").flatMap(Theme.init(rawValue:)) ?? .system
        let size = defaults.integer(forKey: "fontSize")
        fontSize = (11...18).contains(size) ? size : 13
        let count = defaults.integer(forKey: "columns")
        columns = (1...5).contains(count) ? count : 3
        zebra = defaults.object(forKey: "zebra") as? Bool ?? true
        ignored = Set(defaults.stringArray(forKey: "ignored") ?? [])
    }
}
