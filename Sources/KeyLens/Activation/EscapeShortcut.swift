import Carbon

protocol EscapeBinding: AnyObject {
    var onEscape: (() -> Void)? { get set }
    func register() -> Bool
    func unregister()
}

/// A temporary system hot key allows a non-key panel to close without reading key events.
final class EscapeShortcut: EscapeBinding {
    private var hotKey: EventHotKeyRef?
    private var handler: EventHandlerRef?
    var onEscape: (() -> Void)?

    func register() -> Bool {
        if hotKey != nil { return true }
        var type = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed))
        let context = Unmanaged.passUnretained(self).toOpaque()
        let status = InstallEventHandler(GetApplicationEventTarget(), { _, event, context in
            guard let event, let context else { return OSStatus(eventNotHandledErr) }
            var id = EventHotKeyID()
            guard GetEventParameter(event, EventParamName(kEventParamDirectObject),
                                    EventParamType(typeEventHotKeyID), nil,
                                    MemoryLayout<EventHotKeyID>.size, nil, &id) == noErr,
                  id.signature == 0x4D4B434C, id.id == 1 else { return OSStatus(eventNotHandledErr) }
            Unmanaged<EscapeShortcut>.fromOpaque(context).takeUnretainedValue().onEscape?()
            return noErr
        }, 1, &type, context, &handler)
        guard status == noErr else { return false }
        let id = EventHotKeyID(signature: 0x4D4B434C, id: 1)
        guard RegisterEventHotKey(UInt32(kVK_Escape), 0, id, GetApplicationEventTarget(), 0, &hotKey) == noErr
        else { unregister(); return false }
        return true
    }

    func unregister() {
        if let hotKey { UnregisterEventHotKey(hotKey) }
        if let handler { RemoveEventHandler(handler) }
        hotKey = nil
        handler = nil
    }

    deinit { unregister() }
}
