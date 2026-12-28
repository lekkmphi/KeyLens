import Foundation

/// The normalized shortcut is for display and matching. Keep the original object
/// bytes for storage, including unknown fields, numeric precision and escaping.
struct ShortcutDocument {
    struct Entry {
        let item: CustomShortcut
        let json: Data
    }

    private(set) var entries: [Entry] = []

    var shortcuts: [CustomShortcut] {
        var seen = Set<String>()
        return entries.compactMap { seen.insert($0.item.id).inserted ? $0.item : nil }
    }

    init() {}

    init(data: Data) throws {
        guard data.count <= Self.byteLimit else { throw LibraryError.tooLarge }
        guard !data.contains(0), String(data: data, encoding: .utf8) != nil,
              let items = try? JSONDecoder().decode([CustomShortcut].self, from: data)
        else { throw LibraryError.invalid }
        guard items.count <= Self.countLimit else { throw LibraryError.tooLarge }

        // JSONDecoder has already validated the array. Locate object boundaries
        // without decoding arbitrary extension values into lossy numeric types.
        var start = data.startIndex
        var depth = 0
        var quoted = false
        var escaped = false
        for index in data.indices {
            let byte = data[index]
            if quoted {
                if escaped { escaped = false }
                else if byte == 0x5C { escaped = true } // backslash
                else if byte == 0x22 { quoted = false }
                continue
            }
            switch byte {
            case 0x22: quoted = true
            case 0x7B: // {
                if depth == 0 { start = index }
                depth += 1
            case 0x7D: // }
                depth -= 1
                if depth == 0 {
                    guard entries.count < items.count else { throw LibraryError.invalid }
                    let item = try items[entries.count].normalized()
                    entries.append(Entry(item: item, json: data.subdata(in: start..<(index + 1))))
                }
            default: break
            }
        }
        guard depth == 0, !quoted, entries.count == items.count else { throw LibraryError.invalid }
    }

    mutating func append(_ item: CustomShortcut) throws {
        let encoder = JSONEncoder()
        encoder.outputFormatting = [.sortedKeys, .withoutEscapingSlashes]
        entries.append(Entry(item: item, json: try encoder.encode(item)))
    }

    mutating func merge(_ incoming: Self) -> Int {
        var seen = Set(entries.map { $0.item.id })
        let added = incoming.entries.filter { seen.insert($0.item.id).inserted }
        entries.append(contentsOf: added)
        return added.count
    }

    mutating func remove(id: String) throws {
        let matches = entries.indices.filter { entries[$0].item.id == id }
        guard let index = matches.first else { throw LibraryError.invalid }
        guard matches.count == 1 else { throw LibraryError.ambiguousRemoval }
        entries.remove(at: index)
    }

    static let byteLimit = 2_000_000
    private static let countLimit = 5_000

    func encoded() throws -> Data {
        guard entries.count <= Self.countLimit else { throw LibraryError.tooLarge }
        var data = Data("[".utf8)
        for (index, entry) in entries.enumerated() {
            if index != 0 { data.append(0x2C) }
            data.append(contentsOf: "\n  ".utf8)
            data.append(entry.json)
        }
        data.append(contentsOf: "\n]\n".utf8)
        guard data.count <= Self.byteLimit else { throw LibraryError.tooLarge }
        return data
    }
}
