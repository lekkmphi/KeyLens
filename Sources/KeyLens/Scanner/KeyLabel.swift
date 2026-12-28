import Foundation

/// AX menu metadata uses Carbon's Menu Manager glyph and modifier values.
enum KeyLabel {
    private static let glyphs: [Int: String] = [
        2: "⇥", 3: "⇤", 4: "⌤", 9: "␣", 10: "⌦", 11: "↩", 12: "↩", 13: "↩",
        23: "⌫", 27: "⎋", 28: "⌧", 98: "⇞", 100: "←", 101: "→", 102: "↖",
        103: "Help", 104: "↑", 105: "↘", 106: "↓", 107: "⇟"
    ]
    private static let specialKeys: [Int: String] = [
        36: "↩", 48: "⇥", 49: "␣", 51: "⌫", 53: "⎋", 76: "⌤", 115: "↖",
        116: "⇞", 117: "⌦", 119: "↘", 121: "⇟", 123: "←", 124: "→", 125: "↓", 126: "↑"
    ]
    private static let functionKeys = [122, 120, 99, 118, 96, 97, 98, 100, 101, 109, 103,
                                       111, 105, 107, 113, 106, 64, 79, 80, 90]

    static func make(character: String?, modifiers: Int, glyph: Int?, virtualKey: Int?) -> String? {
        guard let key = keyName(character, glyph, virtualKey) else { return nil }
        var prefix = ""
        if modifiers & 4 != 0 { prefix += "⌃" }
        if modifiers & 2 != 0 { prefix += "⌥" }
        if modifiers & 1 != 0 { prefix += "⇧" }
        if modifiers & 8 == 0 { prefix += "⌘" }
        return prefix + key
    }

    private static func keyName(_ character: String?, _ glyph: Int?, _ virtualKey: Int?) -> String? {
        if let g = glyph {
            if let name = glyphs[g] { return name }
            if (111...122).contains(g) { return "F\(g - 110)" }
            if (135...137).contains(g) { return "F\(g - 122)" }
            if (143...146).contains(g) { return "F\(g - 127)" }
        }
        if let code = virtualKey {
            if let key = specialKeys[code] { return key }
            if let n = functionKeys.firstIndex(of: code) { return "F\(n + 1)" }
        }
        guard let character, !character.isEmpty else { return nil }
        switch character {
        case "\r", "\n": return "↩"
        case "\t": return "⇥"
        case " ": return "␣"
        case "\u{03}": return "⌤"
        case "\u{08}", "\u{7F}": return "⌫"
        case "\u{1B}": return "⎋"
        case "\u{F700}": return "↑"
        case "\u{F701}": return "↓"
        case "\u{F702}": return "←"
        case "\u{F703}": return "→"
        case "\u{F728}": return "⌦"
        default:
            if let code = character.unicodeScalars.first?.value, (0xF704...0xF726).contains(code) {
                return "F\(code - 0xF703)"
            }
            guard character.rangeOfCharacter(from: .controlCharacters) == nil else { return nil }
            return character.uppercased()
        }
    }
}
