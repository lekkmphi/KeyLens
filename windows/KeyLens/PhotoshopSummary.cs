using System.Text.RegularExpressions;

namespace KeyLens;

// Photoshop's Edit > Keyboard Shortcuts > Summarize export. Treat it only as local text.
internal static class PhotoshopSummary
{
    private const RegexOptions Flags = RegexOptions.CultureInvariant | RegexOptions.IgnoreCase |
        RegexOptions.Singleline | RegexOptions.NonBacktracking;
    private static readonly Regex Row = new(@"<tr\b[^>]*>(.*?)</tr\s*>", Flags);
    private static readonly Regex Cell = new(@"<td\b[^>]*>(.*?)</td\s*>", Flags);
    private static readonly Regex Tags = new(@"<[^>]*>", Flags);
    private static readonly Regex Break = new(@"<br\s*/?\s*>", Flags);
    private static readonly Regex Chord = new(
        @"^(?:(?:Ctrl|Control|Alt|Shift|Win)\s*\+\s*)*(?:[^\s]|F(?:[1-9]|1\d|2[0-4])|Tab|Enter|Return|Esc(?:ape)?|Space(?:bar)?|Backspace|Del(?:ete)?|Home|End|Page\s*(?:Up|Down)|Left|Right|Up|Down)$",
        Flags);

    private static string Plain(string cell) => string.Join(" ",
        System.Net.WebUtility.HtmlDecode(Tags.Replace(cell, "")).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    public static List<Entry> Load(string file)
    {
        using var stream = new MemoryStream(Library.Read(file) ?? throw new InvalidDataException());
        using var reader = new StreamReader(stream, new System.Text.UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true);
        var html = reader.ReadToEnd();
        var shortcuts = new List<Entry>();
        foreach (Match row in Row.Matches(html))
        {
            string title = "";
            foreach (Match cell in Cell.Matches(row.Groups[1].Value))
            {
                string value = cell.Groups[1].Value;
                if (title.Length == 0)
                {
                    title = Plain(value);
                    if (title.Length > 240 || title.Any(char.IsControl)) break;
                    continue;
                }
                foreach (var line in Break.Split(value))
                {
                    string keys = Plain(line);
                    if (keys.Length is 0 or > 64 || !Chord.IsMatch(keys)) continue;
                    shortcuts.Add(new Entry("Photoshop", title, keys, Origin: Source.PhotoshopFile));
                    if (shortcuts.Count > 5000) throw new InvalidDataException();
                }
            }
        }
        if (shortcuts.Count == 0) throw new InvalidDataException();
        return shortcuts.DistinctBy(e => (ShortcutText.Command(e.Title), ShortcutText.Chord(e.Keys))).ToList();
    }
}
