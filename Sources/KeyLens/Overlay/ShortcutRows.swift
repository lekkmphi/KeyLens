import SwiftUI

struct ToolButton: View {
    let symbol: String
    let label: String
    var selected = false
    var size: CGFloat = 27
    let action: () -> Void
    @State private var hovered = false

    var body: some View {
        Button(action: action) {
            Image(systemName: symbol)
                .font(.system(size: size * 0.48, weight: .medium))
                .foregroundStyle(selected ? Color.accentColor : Color.primary.opacity(0.85))
                .frame(width: size, height: size)
                .background(.primary.opacity(hovered ? 0.11 : (selected ? 0.07 : 0)), in: RoundedRectangle(cornerRadius: 6))
                .contentShape(Rectangle())
        }
        .buttonStyle(.plain)
        .onHover { hovered = $0 }
        .help(label)
        .accessibilityLabel(label)
    }
}

struct KeyCap: View {
    let keys: String
    var size: CGFloat = 12

    var body: some View {
        Text(verbatim: keys)
            .font(.system(size: size, weight: .medium, design: .rounded))
            .lineLimit(1).minimumScaleFactor(0.8)
            .padding(.horizontal, 6).padding(.vertical, 2)
            .background(.primary.opacity(0.045), in: RoundedRectangle(cornerRadius: 5))
            .overlay(RoundedRectangle(cornerRadius: 5).strokeBorder(.primary.opacity(0.13), lineWidth: 0.7))
    }
}

struct ShortcutRow: View {
    let item: Shortcut
    let size: CGFloat
    let alternate: Bool
    let marked: Bool
    @ObservedObject var language: LocalizationManager
    let run: () -> Void
    let bookmark: () -> Void
    let hide: () -> Void
    @State private var hovered = false

    private var label: some View {
        let title = language.command(item)
        return HStack(spacing: 5) {
            if marked && !hovered {
                Image(systemName: "bookmark.fill").font(.caption2).foregroundStyle(Color.accentColor)
            }
            Text(verbatim: title).font(.system(size: size)).lineLimit(2)
                .multilineTextAlignment(.leading).fixedSize(horizontal: false, vertical: true)
            Spacer(minLength: 2)
            KeyCap(keys: item.keys, size: size - 0.5)
                .fixedSize(horizontal: item.keys.count <= 7, vertical: true)
                .layoutPriority(1)
        }
        .contentShape(Rectangle())
        .help(title + "  " + item.keys + (title == item.title ? "" : "\n" + item.title)
              + (item.isCustom ? language(" · Reference only", " · Chỉ để tra cứu") : ""))
    }

    var body: some View {
        HStack(spacing: 3) {
            if item.isEnabled {
                Button(action: run) { label }.buttonStyle(.plain)
            } else {
                label.opacity(item.isCustom ? 1 : 0.60)
            }
            if hovered {
                ToolButton(symbol: marked ? "bookmark.fill" : "bookmark", label: language.bookmark(marked),
                           selected: marked, size: 21, action: bookmark)
                ToolButton(symbol: "eye.slash", label: language.hide, size: 21, action: hide)
            }
        }
        .padding(.horizontal, 7).padding(.vertical, 3).frame(minHeight: size + 16)
        .background((hovered ? Color.accentColor : Color.primary).opacity(hovered ? 0.13 : (alternate ? 0.045 : 0)),
                    in: RoundedRectangle(cornerRadius: 6))
        .contentShape(Rectangle())
        .onHover { hovered = $0 }
        .contextMenu {
            Button(action: bookmark) { Label(language.bookmark(marked), systemImage: marked ? "bookmark.slash" : "bookmark") }
            Button(action: hide) { Label(language.hide, systemImage: "eye.slash") }
        }
    }
}
