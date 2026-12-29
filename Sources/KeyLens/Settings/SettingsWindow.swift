import SwiftUI

struct SettingsView: View {
    enum Tab: Int, CaseIterable {
        case general, appearance, shortcuts, ignored, about
        var symbol: String {
            switch self {
            case .general: return "gearshape"
            case .appearance: return "paintbrush"
            case .shortcuts: return "keyboard"
            case .ignored: return "nosign"
            case .about: return "info.circle"
            }
        }
        func title(_ language: LocalizationManager) -> String {
            switch self {
            case .general: return language("General", "Cài đặt chung")
            case .appearance: return language("Appearance", "Giao diện")
            case .shortcuts: return language.mine
            case .ignored: return language.ignored
            case .about: return language.about
            }
        }
    }

    final class Navigation: ObservableObject {
        @Published var selection: Tab = .general
    }

    @ObservedObject var preferences: Preferences
    @ObservedObject var language: LocalizationManager
    let library: ShortcutLibrary
    @ObservedObject var navigation: Navigation
    let showLicense: () -> Void
    private var selection: Tab { navigation.selection }
    var updateWindow: () -> Void = {}

    var body: some View {
        VStack(spacing: 0) {
            HStack(spacing: 6) {
                ForEach(Tab.allCases, id: \.self) { tab in
                    Button { navigation.selection = tab } label: {
                        VStack(spacing: 5) {
                            Image(systemName: tab.symbol).font(.system(size: 20, weight: .medium))
                                .frame(height: 23)
                            Text(tab.title(language)).font(.system(size: 12, weight: .medium))
                        }
                        .frame(maxWidth: .infinity).padding(.vertical, 8)
                        .foregroundStyle(tab == selection ? Color.accentColor : .secondary)
                        .background(Color.accentColor.opacity(tab == selection ? 0.1 : 0), in: RoundedRectangle(cornerRadius: 9))
                        .contentShape(Rectangle())
                    }
                    .buttonStyle(.plain)
                    .accessibilityAddTraits(selection == tab ? .isSelected : [])
                }
            }.padding(.horizontal, 14).padding(.vertical, 9)
            Divider()
            Group {
                switch selection {
                case .general: GeneralSettings(preferences: preferences, language: language)
                case .appearance: AppearanceSettings(preferences: preferences, language: language)
                case .shortcuts: LibrarySettings(library: library, language: language)
                case .ignored: IgnoredAppsSettings(preferences: preferences, language: language)
                case .about: AboutSettings(language: language, showLicense: showLicense)
                }
            }.frame(maxWidth: .infinity, maxHeight: .infinity)
        }
        .frame(width: 626, height: 494)
        .environment(\.locale, Locale(identifier: language.language.rawValue))
        .onChange(of: preferences.theme) { _ in updateWindow() }
        .onChange(of: language.language) { _ in updateWindow() }
    }
}

final class SettingsWindow: NSWindowController, NSWindowDelegate {
    private let preferences: Preferences
    private let language: LocalizationManager
    private let library: ShortcutLibrary
    private let navigation = SettingsView.Navigation()
    private let showLicense: () -> Void

    init(_ preferences: Preferences, _ language: LocalizationManager, _ library: ShortcutLibrary,
         showLicense: @escaping () -> Void) {
        self.preferences = preferences
        self.language = language
        self.library = library
        self.showLicense = showLicense
        let window = NSWindow(contentRect: .zero, styleMask: [.titled, .closable, .miniaturizable],
                              backing: .buffered, defer: false)
        window.isReleasedWhenClosed = false
        super.init(window: window)
        window.delegate = self
        window.center()
    }

    @available(*, unavailable)
    required init?(coder: NSCoder) { fatalError() }

    func show(_ tab: SettingsView.Tab? = nil) {
        guard let window else { return }
        if let tab { navigation.selection = tab }
        else if window.contentViewController == nil || navigation.selection == .about { navigation.selection = .general }
        if window.contentViewController == nil {
            let view = SettingsView(preferences: preferences, language: language, library: library,
                                    navigation: navigation, showLicense: showLicense,
                                    updateWindow: { [weak self] in self?.updateWindow() })
            window.contentViewController = NSHostingController(rootView: view)
            window.setContentSize(NSSize(width: 626, height: 494))
            window.center()
        }
        updateWindow()
        NSApp.activate(ignoringOtherApps: true)
        window.makeKeyAndOrderFront(nil)
    }

    private func updateWindow() {
        window?.title = "KeyLens — " + language.settings
        window?.appearance = preferences.theme.appearance
    }

    func windowWillClose(_ notification: Notification) {
        window?.contentViewController = nil
        NSApp.deactivate()
    }
}
