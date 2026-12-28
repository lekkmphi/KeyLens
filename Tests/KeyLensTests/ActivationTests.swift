import Testing
@testable import KeyLens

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
