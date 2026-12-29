import SwiftUI

struct AboutSettings: View {
    static let author = "Lekimphi"
    static let repository = URL(string: "https://github.com/lekkmphi/KeyLens")!

    @ObservedObject var language: LocalizationManager
    let showLicense: () -> Void
    var version = Bundle.main.object(forInfoDictionaryKey: "CFBundleShortVersionString") as? String
    var icon: NSImage = NSApp.applicationIconImage

    var body: some View {
        VStack(spacing: 22) {
            VStack(spacing: 5) {
                Image(nsImage: icon)
                    .resizable().scaledToFit().frame(width: 96, height: 96)
                    .accessibilityHidden(true)
                Text("KeyLens").font(.system(size: 25, weight: .bold, design: .rounded))
                if let version {
                    Text(language("Version ", "Phiên bản ") + version).foregroundStyle(.secondary)
                }
            }
            VStack(spacing: 12) {
                HStack {
                    Text(language("Author", "Tác giả")).foregroundStyle(.secondary)
                    Spacer()
                    Text(Self.author).fontWeight(.semibold).textSelection(.enabled)
                }
                Divider()
                HStack {
                    Text("GitHub").foregroundStyle(.secondary)
                    Spacer()
                    Link(destination: Self.repository) {
                        HStack(spacing: 5) {
                            Text(Self.repository.absoluteString.replacingOccurrences(of: "https://", with: ""))
                            Image(systemName: "arrow.up.right").font(.caption.bold())
                        }
                    }
                    .help(language("Open in your browser", "Mở trong trình duyệt"))
                }
                Divider()
                HStack {
                    Text(language.license).foregroundStyle(.secondary)
                    Spacer()
                    Button("GPL-3.0-only", action: showLicense).buttonStyle(.link)
                }
            }
            .padding(.horizontal, 18).padding(.vertical, 15)
            .background(.background, in: RoundedRectangle(cornerRadius: 12))
            .overlay(RoundedRectangle(cornerRadius: 12).strokeBorder(.quaternary))
            .frame(width: 410)
            Text("© 2026 " + Self.author).font(.callout).foregroundStyle(.secondary)
        }
    }
}
