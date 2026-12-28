import Testing
@testable import KeyLens

@Test func axModifiersIncludeImplicitCommand() {
    #expect(KeyLabel.make(character: "p", modifiers: 0, glyph: nil, virtualKey: nil) == "⌘P")
    #expect(KeyLabel.make(character: "a", modifiers: 7, glyph: 0, virtualKey: 0) == "⌃⌥⇧⌘A")
    #expect(KeyLabel.make(character: "d", modifiers: 13, glyph: nil, virtualKey: nil) == "⌃⇧D")
    #expect(KeyLabel.make(character: "", modifiers: 0, glyph: 0, virtualKey: nil) == nil)
}

@Test func specialGlyphsAndVirtualKeyFallbacks() {
    let glyphs = [2: "⇥", 11: "↩", 23: "⌫", 27: "⎋", 100: "←", 101: "→", 104: "↑", 106: "↓", 120: "F10"]
    for (code, label) in glyphs {
        #expect(KeyLabel.make(character: nil, modifiers: 8, glyph: code, virtualKey: nil) == label)
    }
    #expect(KeyLabel.make(character: nil, modifiers: 1, glyph: nil, virtualKey: 53) == "⇧⌘⎋")
    #expect(KeyLabel.make(character: "\u{F703}", modifiers: 2, glyph: nil, virtualKey: nil) == "⌥⌘→")
    #expect(KeyLabel.make(character: "\t", modifiers: 0, glyph: nil, virtualKey: nil) == "⌘⇥")
}
