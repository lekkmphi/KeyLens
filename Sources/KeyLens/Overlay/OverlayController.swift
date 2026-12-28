import AppKit
import Carbon
import SwiftUI

private final class OverlayHost: NSHostingView<OverlayView> {
    override func acceptsFirstMouse(for event: NSEvent?) -> Bool { true }
}

private final class ShortcutPanel: NSPanel {
    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }

    init() {
        super.init(contentRect: .zero, styleMask: [.borderless, .nonactivatingPanel],
                   backing: .buffered, defer: false)
        isReleasedWhenClosed = false
        isFloatingPanel = true
        level = .floating
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .ignoresCycle]
        isOpaque = false
        backgroundColor = .clear
        hasShadow = true
        hidesOnDeactivate = false
        acceptsMouseMovedEvents = true
        animationBehavior = .none
    }
}

final class OverlayController {
    let activation: ActivationMonitor
    private let scanner = MenuScanner()
    private let panel = ShortcutPanel()
    private let preferences: Preferences
    private let language: LocalizationManager
    private let library: ShortcutLibrary
    private var current: OverlayModel?
    var onSettings: (() -> Void)?

    init(_ preferences: Preferences, _ language: LocalizationManager, _ library: ShortcutLibrary) {
        self.preferences = preferences
        self.language = language
        self.library = library
        activation = ActivationMonitor(preferences)
        activation.panel = panel
        activation.onHide = { [weak self] in self?.hide() }
        activation.onShow = { [weak self] in self?.present($0) }
    }

    private func present(_ target: AppTarget) {
        guard !IsSecureEventInputEnabled() else { activation.dismiss(); return }
        let model = OverlayModel(target: target, pinned: activation.pinned)
        model.escapeUnavailable = activation.escapeUnavailable
        current = model
        model.close = { [weak self] in self?.activation.dismiss() }
        model.pin = { [weak self, weak model] in
            guard let self, let model else { return }
            if model.pinned { self.activation.dismiss() }
            else if self.activation.pin() {
                model.pinned = true
                model.escapeUnavailable = self.activation.escapeUnavailable
            } else { self.activation.dismiss() }
        }
        model.settings = { [weak self] in self?.activation.dismiss(); self?.onSettings?() }
        model.refresh = { [weak self] in self?.scan(refresh: true) }
        model.run = { [weak self, weak model] shortcut in
            guard let self, let model, shortcut.isEnabled, !shortcut.isCustom,
                  let action = model.snapshot?.actions[shortcut.id] else { return }
            self.activation.dismiss()
            self.scanner.perform(action, in: target) { success in if !success { NSSound.beep() } }
        }
        model.export = { [weak self] items in
            guard let self else { return }
            self.activation.dismiss()
            DispatchQueue.main.async { Markdown.save(app: target.name, items: items, language: self.language) }
        }

        let screen = NSScreen.screens.first { $0.frame.contains(NSEvent.mouseLocation) } ?? NSScreen.main
        guard let area = screen?.visibleFrame else { activation.dismiss(); return }
        let available = max(320, area.width - 48)
        let columnWidth = CGFloat(preferences.fontSize) * 21.5 + 38
        let count = min(preferences.columns, max(1, Int(available / (columnWidth * 0.84))))
        let width = min(available, max(516, columnWidth * CGFloat(count) + 32))
        let height = min(960, area.height * 0.84)
        let rect = NSRect(x: area.midX - width / 2, y: area.midY - height / 2, width: width, height: height)
        let view = OverlayView(model: model, preferences: preferences, language: language, library: library, columns: count)
        let host = OverlayHost(rootView: view)
        host.sizingOptions = []
        panel.appearance = preferences.theme.appearance
        panel.contentView = host
        panel.setFrame(rect.integral, display: true)
        scan(refresh: false)
        if current === model { panel.orderFrontRegardless() }
    }

    private func scan(refresh: Bool) {
        guard let model = current else { return }
        model.loading = true
        model.error = nil
        scanner.scan(model.target, refresh: refresh) { [weak self, weak model] outcome in
            guard let self, let model, self.current === model else { return }
            model.loading = false
            switch outcome {
            case .success(let snapshot): model.snapshot = snapshot
            case .failure(.cancelled), .failure(.secureInput): self.activation.dismiss()
            case .failure(let error): model.snapshot = nil; model.error = error
            }
        }
    }

    private func hide() {
        scanner.cancel()
        panel.orderOut(nil)
        panel.contentView = nil
        current = nil
    }
}
