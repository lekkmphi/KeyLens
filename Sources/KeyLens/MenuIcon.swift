import AppKit

enum MenuIcon {
    static var image: NSImage {
        let icon = NSImage(size: NSSize(width: 23, height: 18), flipped: false) { _ in
            NSColor.black.set()
            let keyboard = NSBezierPath(roundedRect: NSRect(x: 1, y: 4, width: 18, height: 11),
                                        xRadius: 2, yRadius: 2)
            keyboard.lineWidth = 1.45
            keyboard.stroke()
            for y: CGFloat in [9, 12] {
                for x: CGFloat in [3, 6, 9] {
                    NSBezierPath(roundedRect: NSRect(x: x, y: y, width: 1.9, height: 1.6),
                                 xRadius: 0.4, yRadius: 0.4).fill()
                }
            }
            NSBezierPath(roundedRect: NSRect(x: 4, y: 6, width: 7, height: 1.5),
                         xRadius: 0.6, yRadius: 0.6).fill()
            NSGraphicsContext.current?.cgContext.setBlendMode(.clear)
            NSBezierPath(ovalIn: NSRect(x: 10, y: 3, width: 13, height: 13)).fill()
            NSGraphicsContext.current?.cgContext.setBlendMode(.normal)
            let glass = NSBezierPath(ovalIn: NSRect(x: 12, y: 5, width: 9, height: 9))
            glass.move(to: NSPoint(x: 19.1, y: 5.9))
            glass.line(to: NSPoint(x: 22, y: 1.7))
            glass.lineWidth = 1.9
            glass.lineCapStyle = .round
            glass.stroke()
            return true
        }
        icon.isTemplate = true
        icon.accessibilityDescription = "KeyLens"
        return icon
    }
}
