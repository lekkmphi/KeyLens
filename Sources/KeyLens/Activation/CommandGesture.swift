import Foundation

/// Receives modifier transitions only. All times are monotonic uptime in seconds.
struct CommandGesture {
    enum Phase: Equatable { case idle, firstPress, waiting, holding, visible }
    static let tapWindow = 0.45
    static let secondHold = 0.20
    private(set) var phase = Phase.idle
    private(set) var started: TimeInterval = 0
    private var deadline: TimeInterval = 0

    mutating func modifiers(command: Bool, other: Bool, at time: TimeInterval,
                            mode: ActivationMode, delay: TimeInterval) {
        if other { reset(); return }
        if phase == .waiting && time > deadline { reset() }
        switch (phase, command) {
        case (.idle, true):
            started = time
            phase = mode == .doubleTap ? .firstPress : .holding
            deadline = time + (mode == .doubleTap ? Self.tapWindow : delay)
        case (.firstPress, false) where time <= deadline:
            phase = .waiting
        case (.waiting, true):
            phase = .holding
            deadline = time + Self.secondHold
        default:
            reset()
        }
    }

    mutating func tick(at time: TimeInterval) {
        guard time >= deadline else { return }
        switch phase {
        case .firstPress, .waiting: reset()
        case .holding: phase = .visible
        case .visible, .idle: break
        }
    }

    mutating func reset() { self = Self() }
}
