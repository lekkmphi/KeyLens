import AppKit
import Carbon

final class ActivationMonitor {
    private let preferences: Preferences
    private var gesture = CommandGesture()
    private var target: AppTarget?
    private var monitors: [Any] = []
    private var timer: Timer?
    private let escape: EscapeBinding
    private var commandDown = false
    private(set) var escapeUnavailable = false
    private(set) var pinned = false
    weak var panel: NSPanel?
    var onShow: ((AppTarget) -> Void)?
    var onHide: (() -> Void)?

    init(_ preferences: Preferences, escape: EscapeBinding = EscapeShortcut()) {
        self.preferences = preferences
        self.escape = escape
        escape.onEscape = { [weak self] in self?.dismiss() }
    }

    func start() {
        guard monitors.isEmpty else { return }
        commandDown = NSEvent.modifierFlags.contains(.command)
        let mask: NSEvent.EventTypeMask = [.flagsChanged, .leftMouseDown, .rightMouseDown, .otherMouseDown]
        let global = NSEvent.addGlobalMonitorForEvents(matching: mask) { [weak self] event in
            self?.handle(event, local: false)
        }
        let local = NSEvent.addLocalMonitorForEvents(matching: mask) { [weak self] event in
            self?.handle(event, local: true)
            return event
        }
        monitors = [global, local].compactMap { $0 }
    }

    func stop() {
        monitors.forEach(NSEvent.removeMonitor)
        monitors.removeAll()
        dismiss()
    }

    func dismiss() {
        let showing = pinned || gesture.phase == .visible
        timer?.invalidate()
        timer = nil
        escape.unregister()
        escapeUnavailable = false
        gesture.reset()
        pinned = false
        target = nil
        if showing { onHide?() }
    }

    func pin() -> Bool {
        guard !IsSecureEventInputEnabled() else { return false }
        escapeUnavailable = !escape.register()
        pinned = true
        gesture.reset()
        watch()
        return true
    }

    func showPinned(_ app: AppTarget) {
        dismiss()
        guard !preferences.ignored.contains(app.bundleID), pin() else { NSSound.beep(); return }
        target = app
        onShow?(app)
    }

    func presentAfterGesture(_ app: AppTarget) {
        if preferences.dismissMode == .escape && !pin() { dismiss(); return }
        onShow?(app)
    }

    private func handle(_ event: NSEvent, local: Bool) {
        let wasDown = commandDown
        if event.type == .flagsChanged { commandDown = event.modifierFlags.contains(.command) }
        guard !IsSecureEventInputEnabled() else { dismiss(); return }
        guard !pinned else { return }
        if event.type != .flagsChanged {
            // Allow clicks on our own buttons, including the pin control.
            if local, let panel, event.window === panel { return }
            dismiss()
            return
        }
        let flags = event.modifierFlags
        let command = flags.contains(.command)
        let other = !flags.intersection([.control, .shift, .option, .function, .capsLock, .help]).isEmpty
        if gesture.phase == .idle {
            // Releasing Shift or Option while Command remains down is not a new press.
            guard command, !wasDown, !other, let app = AppTarget.frontmost,
                  !preferences.ignored.contains(app.bundleID) else { return }
            target = app
        } else if other || interrupted || gesture.phase == .visible {
            dismiss()
            return
        }
        gesture.modifiers(command: command, other: other, at: event.timestamp,
                          mode: preferences.mode, delay: preferences.holdDelay)
        if gesture.phase == .idle { dismiss() } else { watch() }
    }

    // Quartz exposes elapsed time without handing this process a keystroke or a key code.
    private var interrupted: Bool {
        let elapsed = ProcessInfo.processInfo.systemUptime - gesture.started
        return CGEventSource.secondsSinceLastEventType(.combinedSessionState, eventType: .keyDown) < elapsed ||
            CGEventSource.secondsSinceLastEventType(.combinedSessionState, eventType: .keyUp) < elapsed
    }

    private func watch() {
        timer?.invalidate()
        let timer = Timer(timeInterval: pinned ? 0.05 : 1.0 / 60, repeats: true) { [weak self] _ in
            self?.tick()
        }
        self.timer = timer
        RunLoop.main.add(timer, forMode: .common)
    }

    private func tick() {
        guard !IsSecureEventInputEnabled() else { dismiss(); return }
        guard !pinned else { return }
        guard !interrupted, let app = target, AppTarget.frontmost == app,
              !preferences.ignored.contains(app.bundleID) else { dismiss(); return }
        let previous = gesture.phase
        gesture.tick(at: ProcessInfo.processInfo.systemUptime)
        if gesture.phase == .idle { dismiss(); return }
        if gesture.phase == .visible {
            guard NSEvent.modifierFlags.contains(.command) else { dismiss(); return }
            if previous != .visible { presentAfterGesture(app) }
        }
    }
}
