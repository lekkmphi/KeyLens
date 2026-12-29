import AppKit
import SwiftUI
import Testing
@testable import KeyLens

@MainActor
@Test func aboutPageIsLocalizedAndUsesThePublicRepository() throws {
    _ = NSApplication.shared
    let domain = "KeyLensAboutTest." + UUID().uuidString
    let defaults = try #require(UserDefaults(suiteName: domain))
    defer { defaults.removePersistentDomain(forName: domain) }
    let language = LocalizationManager(defaults: defaults)
    #expect(AboutSettings.author == "Lekimphi")
    #expect(AboutSettings.repository.absoluteString == "https://github.com/lekkmphi/KeyLens")

    struct Info: Decodable { let CFBundleShortVersionString: String }
    let plist = try Data(contentsOf: URL(fileURLWithPath: "Resources/Info.plist"))
    let version = try PropertyListDecoder().decode(Info.self, from: plist).CFBundleShortVersionString
    let icon = try #require(NSImage(contentsOfFile: "docs/keylens.png"))
    let page = AboutSettings(language: language, showLicense: {}, version: version, icon: icon)
    let host = NSHostingView(rootView: page.frame(width: 626, height: 416).background(.background))
    let bounds = NSRect(x: 0, y: 0, width: 626, height: 416)
    let window = NSPanel(contentRect: bounds, styleMask: [.borderless, .nonactivatingPanel],
                         backing: .buffered, defer: false)
    window.contentView = host
    for locale in Language.allCases {
        language.language = locale
        #expect(SettingsView.Tab.about.title(language) == (locale == .vi ? "Giới thiệu" : "About Us"))
        for theme in [Theme.light, Theme.dark] {
            window.appearance = theme.appearance
            host.layoutSubtreeIfNeeded()
            #expect(host.bounds == bounds)
            if ProcessInfo.processInfo.environment["KEYLENS_PREVIEW"] == "1" {
                let rep = try #require(host.bitmapImageRepForCachingDisplay(in: bounds))
                host.cacheDisplay(in: bounds, to: rep)
                let data = try #require(rep.representation(using: .png, properties: [:]))
                try data.write(to: URL(fileURLWithPath: ".build/about-\(locale.rawValue)-\(theme.rawValue).png"))
            }
        }
    }
}
