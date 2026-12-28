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
    func color(_ rgb: Int) -> NSColor {
        NSColor(srgbRed: CGFloat(rgb >> 16) / 255, green: CGFloat((rgb >> 8) & 255) / 255,
                blue: CGFloat(rgb & 255) / 255, alpha: 1)
    }
    func rect(_ x: CGFloat, _ y: CGFloat, _ w: CGFloat, _ h: CGFloat, _ r: CGFloat) -> NSBezierPath {
        NSBezierPath(roundedRect: NSRect(x: x, y: y, width: w, height: h), xRadius: r, yRadius: r)
    }
    func shade(_ path: NSBezierPath, _ top: Int, _ bottom: Int, _ angle: CGFloat = -90) {
        NSGradient(starting: color(top), ending: color(bottom))!.draw(in: path, angle: angle)
    }
    func stroke(_ path: NSBezierPath, _ width: CGFloat, _ ink: Int, _ alpha: CGFloat = 1) {
        color(ink).withAlphaComponent(alpha).setStroke()
        path.lineWidth = width
        path.lineJoinStyle = .round
        path.lineCapStyle = .round
        path.stroke()
    }
    let small = side < 48
    let inset: CGFloat = small ? 32 : 100
    let base = rect(inset, inset - 8, 1024 - inset * 2, 1024 - inset * 2, 192)
    shade(base, 0x25E0CB, 0x043853, -65)
    let face = rect(inset, inset + 12, 1024 - inset * 2, 1024 - inset * 2 - 14, 190)
    shade(face, 0x27D9C1, 0x04506E, -63)
    stroke(face, 6, 0xFFFFFF, 0.36)

    let cg = context.cgContext
    cg.saveGState()
    cg.translateBy(x: 512, y: 512)
    if small { cg.scaleBy(x: 1.22, y: 1.22) }
    cg.translateBy(x: -512, y: -512)
    let board = rect(166, 335, 680, 376, 67)
    cg.saveGState()
    cg.setShadow(offset: CGSize(width: 0, height: -21 * scale), blur: 29 * scale, color: color(0x053249).withAlphaComponent(0.5).cgColor)
    shade(rect(166, 313, 680, 390, 67), 0xD3FBFD, 0x8CBAD0)
    cg.restoreGState()
    shade(board, 0xFFFFFF, 0xD9F0F7)
    stroke(board, 6, 0xFFFFFF, 0.82)

    func key(_ x: CGFloat, _ y: CGFloat, _ w: CGFloat, _ h: CGFloat) {
        shade(rect(x, y, w, h, 13), 0x0D677D, 0x052F48)
        shade(rect(x, y + 7, w, h - 7, 13), 0x427489, 0x16435D)
    }
    if small {
        for y: CGFloat in [560, 410] {
            for x: CGFloat in [211, 351, 491, 631] { key(x, y, 98, 98) }
        }
    } else {
        for row in 0..<3 {
            for col in 0..<8 {
                key(206 + CGFloat(col) * 76, 449 + CGFloat(row) * 74, 59, 57)
            }
        }
        key(206, 374, 83, 57)
        key(307, 374, 282, 57)
        key(607, 374, 83, 57)
        key(708, 374, 83, 57)
    }

    let handle = NSBezierPath()
    handle.move(to: CGPoint(x: 733, y: 436))
    handle.line(to: CGPoint(x: 828, y: 277))
    stroke(handle, 109, 0xCCF4FF)
    stroke(handle, 90, 0x082C47)
    if !small { stroke(handle, 58, 0x214D66) }

    func lens(_ r: CGFloat) -> NSBezierPath {
        NSBezierPath(ovalIn: NSRect(x: 642 - r, y: 574 - r, width: r * 2, height: r * 2))
    }
    cg.saveGState()
    cg.setShadow(offset: CGSize(width: 0, height: -18 * scale), blur: 20 * scale, color: color(0x00243E).withAlphaComponent(0.58).cgColor)
    color(0x092D49).setFill()
    lens(214).fill()
    cg.restoreGState()
    stroke(lens(210), 12, 0xDAFCFF)
    shade(lens(small ? 161 : 174), 0xE9FEFF, 0x8EDEF1, -53)
    if !small {
        cg.saveGState()
        lens(174).addClip()
        for x: CGFloat in [377, 538, 699] {
            key(x, 704, 136, 118)
            key(x, 315, 136, 128)
        }
        for x: CGFloat in [355, 771] { key(x, 475, 106, 195) }
        shade(rect(529, 457, 226, 227, 42), 0x099CA9, 0x046080)
        shade(rect(529, 473, 226, 211, 42), 0x24DCD2, 0x00839C, -59)
        let k = NSBezierPath()
        k.move(to: CGPoint(x: 599, y: 639))
        k.line(to: CGPoint(x: 599, y: 519))
        k.move(to: CGPoint(x: 687, y: 640))
        k.line(to: CGPoint(x: 600, y: 558))
        k.move(to: CGPoint(x: 635, y: 590))
        k.line(to: CGPoint(x: 690, y: 518))
        stroke(k, 30, 0xFFFFFF)
        cg.restoreGState()
        stroke(lens(174), 9, 0x03263B, 0.54)
        let glint = NSBezierPath()
        glint.appendArc(withCenter: CGPoint(x: 642, y: 574), radius: 154, startAngle: 97, endAngle: 151)
        stroke(glint, 13, 0xFFFFFF, 0.85)
    } else if side >= 28 {
        shade(rect(562, 494, 160, 160, 30), 0x13C2C6, 0x017589)
    }
    cg.restoreGState()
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

// Optional multi-resolution Windows icon. ICO accepts PNG frames on Windows 10 and 11.
if CommandLine.arguments.count > 2 {
    let sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    var directory = Data([0, 0, 1, 0, UInt8(sizes.count), 0])
    var payload = Data()
    for side in sizes {
        let data = render(side)
        let byte = UInt8(truncatingIfNeeded: side)
        directory.append(contentsOf: [byte, byte, 0, 0, 1, 0, 32, 0])
        for value in [data.count, 6 + sizes.count * 16 + payload.count] {
            withUnsafeBytes(of: UInt32(value).littleEndian) { directory.append(contentsOf: $0) }
        }
        payload.append(data)
    }
    directory.append(payload)
    try directory.write(to: URL(fileURLWithPath: CommandLine.arguments[2]), options: .atomic)
}
