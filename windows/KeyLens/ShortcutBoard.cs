using System.Globalization;

namespace KeyLens;

internal sealed record Heading(string Group, string Label, int Count, bool Folded)
{
    public string Arrow => Folded ? "\uE76C" : "\uE70D";
    public string Icon => Group.ToLowerInvariant() switch
    {
        "bookmarked" => "\uE734", "file" => "\uE8B7", "edit" => "\uE70F",
        "image" => "\uE91B", "layer" or "layers" => "\uE81E", "select" => "\uEF20",
        "filter" => "\uE71C", "view" => "\uE7B3", "window" => "\uE737",
        "tools" => "\uE790", "windows shortcuts" => "\uE782", "browser" => "\uE774",
        "my shortcuts" => "\uE77B", _ => "\uE8FD"
    };
}

internal sealed record CommandRow(Entry Item, string Label, string Origin, bool Alternate, bool Marked)
{
    public string[] Caps { get; } = ShortcutBoard.Caps(Item.Keys);
    public string Hint => $"{Label}   ·   {Item.Keys}\n" + (Label == Item.Title ? "" : Item.Title + "   ·   ") + Origin;
    public bool Runnable => Item.Run != null;
    public bool FromMenu => Item.Origin == Source.Menu;
    public bool Personal => Item.Origin is Source.Custom or Source.PhotoshopFile;
}

internal static class ShortcutBoard
{
    public static int Columns(double width, Options options)
    {
        int fit = Math.Max(1, (int)((width - 36) / (options.FontSize * 22 + 16)));
        return Math.Min(options.Columns == 0 ? 3 : options.Columns, fit);
    }

    public static string[] Caps(string chord)
    {
        var parts = new List<string>();
        string tail = chord.Trim();
        while (tail.IndexOf('+') is int i && i > 0)
        {
            string modifier = tail[..i].Trim();
            if (modifier.ToLowerInvariant() is not ("ctrl" or "control" or "alt" or "shift" or "win" or "windows"))
                break;
            parts.Add(modifier);
            tail = tail[(i + 1)..].Trim();
        }
        if (tail.Length == 0 || parts.Count > 4) return [chord];
        parts.Add(tail);
        return parts.ToArray();
    }

    public static bool Match(string value, string query) =>
        CultureInfo.InvariantCulture.CompareInfo.IndexOf(value.Replace('đ', 'd').Replace('Đ', 'D'),
            query.Replace('đ', 'd').Replace('Đ', 'D'), CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;

    // Each viewport row holds the visible cells across the stacks. Virtualize by row,
    // so importing thousands of commands doesn't create thousands of WPF controls.
    public static object?[][] Arrange(IEnumerable<CommandRow> items, int columns, HashSet<string> folded,
                                     Func<string, string> translate)
    {
        var stacks = Enumerable.Range(0, columns).Select(_ => new List<object>()).ToArray();
        foreach (var group in items.OrderByDescending(e => e.Marked)
                     .GroupBy(e => e.Marked ? "Bookmarked" : e.Item.Group))
        {
            var stack = stacks.MinBy(s => s.Count)!;
            bool closed = folded.Contains(group.Key);
            stack.Add(new Heading(group.Key, translate(group.Key), group.Count(), closed));
            if (closed) continue;
            int index = 0;
            foreach (var row in group) stack.Add(row with { Alternate = index++ % 2 == 0 });
        }
        // No blank columns for applications exposing just one or two sections.
        var used = stacks.Where(s => s.Count > 0).ToArray();
        return Enumerable.Range(0, stacks.Max(s => s.Count))
            .Select(i => used.Select(s => i < s.Count ? s[i] : null).ToArray()).ToArray();
    }
}
