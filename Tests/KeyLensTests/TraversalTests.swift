import ApplicationServices
import Foundation
import Testing
@testable import KeyLens

private struct SampleNode: MenuNode {
    let element: AXUIElement? = nil
    var info: MenuMetadata
    var nodes: [SampleNode]

    init(_ role: String, _ title: String = "", keys: String? = nil, children: [SampleNode] = []) {
        info = MenuMetadata(role: role, title: title, keys: keys, enabled: true)
        nodes = children
    }

    func metadata() -> MenuMetadata? { info }
    func children(limit: Int) -> [SampleNode] { Array(nodes.prefix(limit)) }

    static func group(_ title: String, _ items: [SampleNode]) -> SampleNode {
        SampleNode(kAXMenuBarItemRole, title, children: [SampleNode(kAXMenuRole, children: items)])
    }
}

private let browserTarget = AppTarget(pid: 0, bundleID: "com.apple.Safari", name: "Safari")

@Test func nestedMenusProduceStableDistinctRows() throws {
    let item = SampleNode(kAXMenuItemRole, "Clear", keys: "⌘K")
    let sub = SampleNode(kAXMenuItemRole, "Recent", children: [SampleNode(kAXMenuRole, children: [item, item])])
    let root = SampleNode(kAXMenuBarRole, children: [.group("File", [sub])])
    let result = try MenuReader(target: browserTarget, operation: Operation()).traverse(root)
    #expect(result.items.map(\.title) == ["Recent › Clear", "Recent › Clear"])
    #expect(Set(result.items.map(\.id)).count == 2)
    let next = try MenuReader(target: browserTarget, operation: Operation()).traverse(root)
    #expect(next.items == result.items)
}

@Test func largeBookmarksMenuLeavesRoomForLaterMenus() throws {
    let bookmark = SampleNode(kAXMenuItemRole, "Bookmark", keys: "⌘D")
    let group = SampleNode.group("Bookmarks", Array(repeating: bookmark, count: 10000))
    let edit = SampleNode.group("Edit", [SampleNode(kAXMenuItemRole, "Copy", keys: "⌘C")])
    let root = SampleNode(kAXMenuBarRole, children: [group, edit])
    let result = try MenuReader(target: browserTarget, operation: Operation()).traverse(root)
    #expect(result.limited)
    #expect(result.items.count <= 36)
    #expect(result.items.last?.title == "Copy")
}

@Test func cancelledScanExitsBeforeReading() {
    let operation = Operation()
    operation.cancel()
    #expect(throws: ScanError.cancelled) {
        try MenuReader(target: browserTarget, operation: operation).traverse(SampleNode(kAXMenuBarRole))
    }
}
