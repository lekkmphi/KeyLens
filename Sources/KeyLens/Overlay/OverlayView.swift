import SwiftUI

final class OverlayModel: ObservableObject {
    let target: AppTarget
    let icon: NSImage?
    @Published var pinned: Bool
    @Published var loading = false
    @Published var snapshot: MenuSnapshot?
    @Published var error: ScanError?
    @Published var escapeUnavailable = false
    var pin: () -> Void = {}
    var close: () -> Void = {}
    var refresh: () -> Void = {}
    var settings: () -> Void = {}
    var run: (Shortcut) -> Void = { _ in }
    var export: ([Shortcut]) -> Void = { _ in }

    init(target: AppTarget, pinned: Bool) {
        self.target = target
        self.pinned = pinned
        icon = NSRunningApplication(processIdentifier: target.pid)?.icon
    }
}

struct OverlayView: View {
    @ObservedObject var model: OverlayModel
    @ObservedObject var preferences: Preferences
    @ObservedObject var language: LocalizationManager
    @ObservedObject var library: ShortcutLibrary
    @State private var collapsed = Set<String>()
    let columns: Int

    private var bundleID: String { model.target.bundleID }
    private var bookmarks: Set<String> { library.bookmarked[bundleID] ?? [] }
    private var shortcuts: [Shortcut] { library.visible(model.snapshot?.items ?? [], in: bundleID) }

    var body: some View {
        let items = shortcuts
        let groups = ShortcutGroup.make(items: items, bookmarks: bookmarks, language: language)
        VStack(spacing: 0) {
            header(items)
            Divider()
            if groups.isEmpty {
                emptyState
            } else {
                ScrollView {
                    let stacks = distribute(groups, columns: columns)
                    HStack(alignment: .top, spacing: 16) {
                        ForEach(stacks.indices, id: \.self) { column in
                            LazyVStack(spacing: 14) {
                                ForEach(stacks[column]) { group in section(group) }
                            }.frame(maxWidth: .infinity)
                        }
                    }.padding(16)
                }
            }
            Divider()
            footer
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity)
        .background(Glass())
        .clipShape(RoundedRectangle(cornerRadius: 18, style: .continuous))
        .overlay(RoundedRectangle(cornerRadius: 18, style: .continuous).strokeBorder(.primary.opacity(0.13)))
        .tint(Color.accentColor)
    }

    private func header(_ items: [Shortcut]) -> some View {
        HStack(spacing: 9) {
            if let icon = model.icon {
                Image(nsImage: icon).resizable().frame(width: 36, height: 36)
            }
            VStack(alignment: .leading, spacing: 1) {
                Text(verbatim: model.target.name).font(.system(size: 17, weight: .semibold)).lineLimit(1)
                Text(language("\(items.count) shortcuts", "\(items.count) phím tắt"))
                    .font(.caption).foregroundStyle(.secondary)
            }
            Spacer()
            if model.loading { ProgressView().controlSize(.small) }
            ToolButton(symbol: "arrow.clockwise", label: language("Scan again", "Quét lại"), action: model.refresh)
            ToolButton(symbol: "square.and.arrow.up", label: language("Export to Markdown", "Xuất tệp Markdown")) {
                model.export(items)
            }.disabled(items.isEmpty || model.loading)
            Divider().frame(height: 19)
            ToolButton(symbol: model.pinned ? "pin.fill" : "pin",
                       label: model.pinned ? language("Unpin and close", "Bỏ ghim và đóng") : language("Keep open", "Ghim cửa sổ"),
                       selected: model.pinned, action: model.pin)
            ToolButton(symbol: "xmark", label: language.close, action: model.close)
        }.padding(.horizontal, 18).padding(.vertical, 13)
    }

    @ViewBuilder private var emptyState: some View {
        VStack(spacing: 11) {
            if model.loading {
                ProgressView().controlSize(.small)
                Text(language("Reading menus…", "Đang đọc trình đơn…"))
            } else {
                Image(systemName: "keyboard").font(.system(size: 36)).foregroundStyle(.secondary)
                Text(message ?? language("No visible shortcuts", "Không có phím tắt nào hiển thị")).font(.headline)
                Button(language.settings, action: model.settings)
            }
        }.frame(maxWidth: .infinity, maxHeight: .infinity)
    }

    private var message: String? {
        if model.escapeUnavailable { return language("Esc is in use. Click × to close.", "Esc đang bận. Nhấp × để đóng.") }
        if model.error == .permission { return language("Allow Accessibility in Settings", "Cấp quyền Trợ năng trong Cài đặt") }
        if model.error == .unavailable { return language("Menus unavailable for this app", "Không đọc được trình đơn của ứng dụng này") }
        if model.snapshot?.limited == true { return language("Showing a limited menu scan", "Chỉ hiển thị một phần trình đơn") }
        return nil
    }

    private var footer: some View {
        HStack(spacing: 8) {
            ToolButton(symbol: "gearshape", label: language.settings, action: model.settings)
            Text(message ?? language("Click to run · Right-click for options", "Nhấp để chạy · Nhấp chuột phải để xem tùy chọn"))
                .lineLimit(1).foregroundStyle(.secondary)
            Spacer()
            if !model.escapeUnavailable {
                KeyCap(keys: model.pinned ? "esc" : "⌘", size: 11)
                Text(model.pinned ? language("to close", "để đóng") : language("Release to close", "Thả để đóng"))
            }
        }.font(.caption).padding(.horizontal, 14).padding(.vertical, 7)
    }

    private func section(_ group: ShortcutGroup) -> some View {
        let folded = collapsed.contains(group.id)
        return VStack(spacing: 3) {
            Button {
                if folded { collapsed.remove(group.id) } else { collapsed.insert(group.id) }
            } label: {
                HStack(spacing: 6) {
                    Image(systemName: folded ? "chevron.right" : "chevron.down")
                        .font(.system(size: 10, weight: .bold)).frame(width: 12)
                    if group.id == "bookmarks" { Image(systemName: "bookmark.fill").foregroundStyle(Color.accentColor) }
                    Text(verbatim: group.name).lineLimit(1)
                    Spacer()
                    Text(String(group.items.count)).font(.caption.monospacedDigit()).foregroundStyle(.secondary)
                }
                .font(.system(size: CGFloat(preferences.fontSize) + 1, weight: .semibold, design: .rounded))
                .padding(.horizontal, 7).frame(height: 27).contentShape(Rectangle())
            }.buttonStyle(.plain)
            if !folded {
                LazyVStack(spacing: 1) {
                    ForEach(Array(group.items.enumerated()), id: \.element.id) { index, item in
                        ShortcutRow(item: item, size: CGFloat(preferences.fontSize),
                                    alternate: preferences.zebra && index.isMultiple(of: 2),
                                    marked: bookmarks.contains(item.id), language: language,
                                    run: { model.run(item) },
                                    bookmark: { library.toggleBookmark(item, in: bundleID) },
                                    hide: { library.hide(item, in: bundleID) })
                    }
                }
            }
        }
    }

    private func distribute(_ groups: [ShortcutGroup], columns: Int) -> [[ShortcutGroup]] {
        let count = min(columns, groups.count)
        var result = Array(repeating: [ShortcutGroup](), count: count)
        var heights = Array(repeating: 0, count: count)
        for group in groups {
            let column = heights.indices.min { heights[$0] < heights[$1] } ?? 0
            result[column].append(group)
            heights[column] += 2 + (collapsed.contains(group.id) ? 0 : group.items.count)
        }
        return result
    }
}

private struct Glass: NSViewRepresentable {
    func makeNSView(context: Context) -> NSVisualEffectView {
        let view = NSVisualEffectView()
        view.blendingMode = .behindWindow
        view.material = .popover
        view.state = .active
        return view
    }
    func updateNSView(_ view: NSVisualEffectView, context: Context) {}
}
