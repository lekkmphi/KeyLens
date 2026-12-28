import ApplicationServices
import Carbon
import Foundation

enum ScanError: Error { case permission, unavailable, secureInput, cancelled }

struct MenuAction {
    let element: AXUIElement
    let title: String
    let keys: String

    func press(in target: AppTarget) -> Bool {
        var pid = pid_t()
        guard !IsSecureEventInputEnabled(), AXIsProcessTrusted(),
              AXUIElementGetPid(element, &pid) == .success, pid == target.pid,
              let current = AXMenuNode(element: element).metadata(), current.title == title,
              current.keys == keys, current.enabled, !IsSecureEventInputEnabled(),
              AppTarget.frontmost == target else { return false }
        return AXUIElementPerformAction(element, kAXPressAction as CFString) == .success
    }
}

struct MenuSnapshot {
    let target: AppTarget
    var items: [Shortcut] = []
    var actions: [String: MenuAction] = [:]
    var limited = false
}

struct MenuMetadata {
    let role: String
    let title: String
    let keys: String?
    let enabled: Bool
}

/// Only fetch one bounded level of the hierarchy at a time.
protocol MenuNode {
    var element: AXUIElement? { get }
    func metadata() -> MenuMetadata?
    func children(limit: Int) -> [Self]
}

struct AXMenuNode: MenuNode {
    let element: AXUIElement?
    private static let attributes = [
        kAXRoleAttribute, kAXTitleAttribute, kAXMenuItemCmdCharAttribute, kAXMenuItemCmdModifiersAttribute,
        kAXMenuItemCmdGlyphAttribute, kAXMenuItemCmdVirtualKeyAttribute, kAXEnabledAttribute
    ] as CFArray

    func children(limit: Int) -> [AXMenuNode] {
        guard let element else { return [] }
        var values: CFArray?
        AXUIElementSetMessagingTimeout(element, 0.18)
        guard AXUIElementCopyAttributeValues(element, kAXChildrenAttribute as CFString, 0, limit, &values) == .success,
              let elements = values as? [AXUIElement] else { return [] }
        return elements.map { AXMenuNode(element: $0) }
    }

    func metadata() -> MenuMetadata? {
        guard let element else { return nil }
        var raw: CFArray?
        AXUIElementSetMessagingTimeout(element, 0.18)
        guard AXUIElementCopyMultipleAttributeValues(element, Self.attributes, [], &raw) == .success,
              let array = raw as? [Any], array.count == 7, let role = array[0] as? String else { return nil }
        let keys = KeyLabel.make(character: array[2] as? String, modifiers: array[3] as? Int ?? 0,
                                 glyph: array[4] as? Int, virtualKey: array[5] as? Int)
        return MenuMetadata(role: role, title: array[1] as? String ?? "", keys: keys,
                            enabled: array[6] as? Bool ?? true)
    }
}

/// All AX calls run on the scanner's serial queue, including action validation.
final class MenuReader {
    private let operation: Operation
    private var result: MenuSnapshot
    private let browser: Bool
    private let deadline = ProcessInfo.processInfo.systemUptime + 2.5
    private var groupDeadline: TimeInterval = 0
    private var remaining = 2400
    private var groupRemaining = 0
    private var occurrences: [String: Int] = [:]

    init(target: AppTarget, operation: Operation) {
        result = MenuSnapshot(target: target)
        self.operation = operation
        let id = target.bundleID.lowercased()
        browser = ["safari", "chrome", "chromium", "firefox", "browser", "msedge", "vivaldi",
                   "brave", "opera", "orion", "zen-browser"].contains { id.contains($0) }
    }

    private func check() throws {
        if operation.isCancelled { throw ScanError.cancelled }
        if IsSecureEventInputEnabled() { throw ScanError.secureInput }
    }

    func read() throws -> MenuSnapshot {
        try check()
        guard AXIsProcessTrusted() else { throw ScanError.permission }
        let app = AXUIElementCreateApplication(result.target.pid)
        AXUIElementSetMessagingTimeout(app, 0.18)
        var value: CFTypeRef?
        guard AXUIElementCopyAttributeValue(app, kAXMenuBarAttribute as CFString, &value) == .success,
              let value, CFGetTypeID(value) == AXUIElementGetTypeID() else { throw ScanError.unavailable }
        let bar = value as! AXUIElement // Type checked with CFGetTypeID above.
        return try traverse(AXMenuNode(element: bar))
    }

    func traverse<Node: MenuNode>(_ bar: Node) throws -> MenuSnapshot {
        try check()
        let menus = children(bar, limit: 48)
        guard !menus.isEmpty else { throw ScanError.unavailable }
        for menu in menus {
            try check()
            let now = ProcessInfo.processInfo.systemUptime
            guard now < deadline, remaining > 0 else { result.limited = true; break }
            guard let info = menu.metadata(), info.role == kAXMenuBarItemRole,
                  !info.title.isEmpty, info.title != "Apple", info.title != "" else { continue }
            let name = info.title.lowercased()
            let large = browser && ["bookmarks", "favorites", "history", "dấu trang", "lịch sử",
                                    "favoris", "lesezeichen", "marcadores", "ブックマーク", "书签"]
                .contains(where: name.contains)
            groupRemaining = large ? 36 : (browser ? 160 : 360)
            groupDeadline = now + (large ? 0.12 : 0.5)
            try visit(menu, group: info.title, path: [], depth: 0, maxDepth: large ? 2 : (browser ? 6 : 12))
        }
        try check()
        return result
    }

    private func visit<Node: MenuNode>(_ parent: Node, group: String, path: [String], depth: Int, maxDepth: Int) throws {
        try check()
        guard depth < maxDepth else { return }
        let available = min(remaining, groupRemaining)
        guard available > 0 else { result.limited = true; return }
        for element in children(parent, limit: min(available, 160)) {
            try check()
            guard remaining > 0, groupRemaining > 0, ProcessInfo.processInfo.systemUptime < min(deadline, groupDeadline)
            else { result.limited = true; return }
            remaining -= 1
            groupRemaining -= 1
            guard let info = element.metadata() else { continue }
            switch info.role {
            case kAXMenuRole:
                try visit(element, group: group, path: path, depth: depth + 1, maxDepth: maxDepth)
            case kAXMenuItemRole:
                guard !info.title.isEmpty else { continue }
                let titles = path + [info.title]
                if let keys = info.keys {
                    let base = (["menu", group] + titles + [keys]).joined(separator: "\u{1F}")
                    let index = occurrences[base, default: 0]
                    occurrences[base] = index + 1
                    let item = Shortcut(id: "\(base)\u{1F}\(index)", group: group,
                                        title: titles.joined(separator: " › "), keys: keys,
                                        isEnabled: info.enabled, isCustom: false)
                    result.items.append(item)
                    if let source = element.element {
                        result.actions[item.id] = MenuAction(element: source, title: info.title, keys: keys)
                    }
                }
                try visit(element, group: group, path: titles, depth: depth + 1, maxDepth: maxDepth)
            default:
                continue
            }
        }
    }

    private func children<Node: MenuNode>(_ parent: Node, limit: Int) -> ArraySlice<Node> {
        let elements = parent.children(limit: limit + 1)
        if elements.count > limit { result.limited = true }
        return elements.prefix(limit)
    }
}
