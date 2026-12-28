import Foundation
import Testing
@testable import KeyLens

private final class TestEscape: EscapeBinding {
    var onEscape: (() -> Void)?
    var available = true
    var registered = false
    func register() -> Bool { registered = available; return registered }
    func unregister() { registered = false }
}

@MainActor
@Test func escapeIsDefaultAndReleasePersists() throws {
    let domain = "KeyLensDismissTest." + UUID().uuidString
    let defaults = try #require(UserDefaults(suiteName: domain))
    defer { defaults.removePersistentDomain(forName: domain) }
    defaults.set("singleHold", forKey: "mode")
    let preferences = Preferences(defaults: defaults)
    #expect(preferences.dismissMode == .escape)
    preferences.dismissMode = .release
    #expect(Preferences(defaults: defaults).dismissMode == .release)
    #expect(Preferences(defaults: defaults).mode == .singleHold)
    preferences.dismissMode = .escape
    #expect(Preferences(defaults: defaults).dismissMode == .escape)
}

@MainActor
@Test func completedGesturePinsBeforeShowingAndReleasesEscape() throws {
    let domain = "KeyLensPinTest." + UUID().uuidString
    let defaults = try #require(UserDefaults(suiteName: domain))
    defer { defaults.removePersistentDomain(forName: domain) }
    let preferences = Preferences(defaults: defaults)
    let binding = TestEscape()
    let monitor = ActivationMonitor(preferences, escape: binding)
    defer { monitor.stop() }
    let app = AppTarget(pid: 0, bundleID: "test", name: "Test")
    var pinnedAtShow: [Bool] = []
    var closes = 0
    monitor.onShow = { [weak monitor] _ in pinnedAtShow.append(monitor?.pinned == true) }
    monitor.onHide = { closes += 1 }
    for mode in [ActivationMode.doubleTap, .singleHold] {
        preferences.mode = mode
        monitor.presentAfterGesture(app)
        #expect(binding.registered)
        binding.onEscape?()
        #expect(!monitor.pinned && !binding.registered)
    }
    #expect(closes == 2)
    preferences.dismissMode = .release
    monitor.presentAfterGesture(app)
    #expect(!binding.registered)
    #expect(pinnedAtShow == [true, true, false])
    #expect(monitor.pin())
    binding.onEscape?()
    #expect(closes == 3)
    preferences.dismissMode = .escape
    binding.available = false
    monitor.presentAfterGesture(app)
    #expect(monitor.pinned && monitor.escapeUnavailable)
    monitor.dismiss()
    #expect(closes == 4 && !monitor.escapeUnavailable)
}

private extension CommandGesture {
    mutating func tap(_ down: Bool, _ time: Double, other: Bool = false) {
        modifiers(command: down, other: other, at: time, mode: .doubleTap, delay: 1.5)
    }
}

@Test func doubleTapRequiresHoldingSecondPress() {
    var gesture = CommandGesture()
    gesture.tap(true, 1)
    gesture.tap(false, 1.1)
    gesture.tap(true, 1.2)
    gesture.tick(at: 1.35)
    #expect(gesture.phase == .holding)
    gesture.tick(at: 1.41)
    #expect(gesture.phase == .visible)
    gesture.tap(false, 1.42)
    #expect(gesture.phase == .idle)
}

@Test func staleOrShortSecondTapCannotOpen() {
    var gesture = CommandGesture()
    gesture.tap(true, 0)
    gesture.tap(false, 0.1)
    gesture.tap(true, 0.7)
    #expect(gesture.phase == .firstPress)
    gesture.tick(at: 1.2)
    #expect(gesture.phase == .idle)
    gesture.tap(false, 1.3)
    gesture.tap(true, 2)
    gesture.tap(false, 2.1)
    gesture.tap(true, 2.2)
    gesture.tap(false, 2.25)
    gesture.tick(at: 3)
    #expect(gesture.phase == .idle)
}

@Test(arguments: [1.0, 1.5, 2.0])
func singleHoldDelayAndCancellation(delay: Double) {
    var gesture = CommandGesture()
    gesture.modifiers(command: true, other: false, at: 1, mode: .singleHold, delay: delay)
    gesture.tick(at: 1 + delay - 0.01)
    #expect(gesture.phase == .holding)
    gesture.tick(at: 1 + delay)
    #expect(gesture.phase == .visible)
    gesture.tap(true, 4, other: true)
    #expect(gesture.phase == .idle)
}

@Test func cancelWhileWaitingDiscardsFirstTap() {
    var gesture = CommandGesture()
    gesture.tap(true, 0)
    gesture.tap(false, 0.1)
    gesture.reset()
    gesture.tap(true, 0.2)
    #expect(gesture.phase == .firstPress)
    gesture.tap(true, 0.3, other: true)
    gesture.tick(at: 2.0)
    #expect(gesture.phase == .idle)
}
