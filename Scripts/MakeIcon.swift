import AppKit

let folder = URL(fileURLWithPath: CommandLine.arguments[1])
try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)

func render(_ side: Int) -> Data {
    let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: side, pixelsHigh: side,
                                  bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true,
                                  isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
    NSGraphicsContext.saveGraphicsState()
    let context = NSGraphicsContext(bitmapImageRep: bitmap)!
    NSGraphicsContext.current = context
    let scale = CGFloat(side) / 1024
    context.cgContext.scaleBy(x: scale, y: scale)
    func color(_ r: CGFloat, _ g: CGFloat, _ b: CGFloat) -> NSColor {
        NSColor(srgbRed: r / 255, green: g / 255, blue: b / 255, alpha: 1)
    }
    let key = NSBezierPath(roundedRect: NSRect(x: 102, y: 88, width: 820, height: 820), xRadius: 185, yRadius: 185)
    color(9, 42, 49).setFill()
    key.fill()
    let face = NSBezierPath(roundedRect: NSRect(x: 102, y: 138, width: 820, height: 790), xRadius: 185, yRadius: 185)
    NSGradient(starting: color(27, 167, 162), ending: color(9, 73, 91))!.draw(in: face, angle: -65)
    NSColor.white.withAlphaComponent(0.18).setStroke()
    face.lineWidth = 8
    face.stroke()
    let symbol = NSBezierPath()
    symbol.move(to: CGPoint(x: 412, y: 428))
    symbol.line(to: CGPoint(x: 412, y: 731))
    for (x, y, angle) in [(319.0,731.0,0.0),(705,731,270),(705,335,180),(319,335,90)] {
        symbol.appendArc(withCenter: CGPoint(x: x, y: y), radius: 93, startAngle: angle, endAngle: angle + 270)
    }
    symbol.close()
    symbol.lineWidth = 62
    NSColor.white.setStroke()
    symbol.stroke()
    NSGraphicsContext.restoreGraphicsState()
    return bitmap.representation(using: .png, properties: [:])!
}

for points in [16, 32, 128, 256, 512] {
    for scale in [1, 2] {
        let suffix = scale == 2 ? "@2x" : ""
        let name = "icon_\(points)x\(points)\(suffix).png"
        try render(points * scale).write(to: folder.appendingPathComponent(name))
    }
}
