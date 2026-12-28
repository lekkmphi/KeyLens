namespace KeyLens;

internal static class ShortcutText
{
    public static string Command(string title) =>
        title.Split('›')[^1].Trim().TrimEnd('.', '…').TrimEnd().ToUpperInvariant().Replace(" & ", " AND ");

    public static string Chord(string keys)
    {
        var key = string.Concat(keys.Where(c => !char.IsWhiteSpace(c))).ToUpperInvariant()
            .Replace("CONTROL+", "CTRL+").Replace("WINDOWS+", "WIN+");
        // Normalize modifier order without losing the literal plus key in Ctrl++.
        var parts = key.Split('+');
        int modifiers = parts.Length - (key.EndsWith("++", StringComparison.Ordinal) ? 2 : 1);
        if (modifiers > 1) Array.Sort(parts, 0, modifiers, StringComparer.Ordinal);
        return string.Join("+", parts);
    }

    public static (string Title, string Keys) Parse(string name, string accelerator = "", bool native = false)
    {
        var split = name.IndexOfAny(['\t', '\b']);
        string title = (split < 0 ? name : name[..split]).Trim();
        if (native)
            title = title.Replace("&&", "\u0001").Replace("&", "").Replace('\u0001', '&');
        var keys = accelerator.Trim();
        if (keys.Length == 0 && split >= 0) keys = name[(split + 1)..].Trim();
        if (title.Length is 0 or > 240 || title.Any(char.IsControl)) return ("", "");
        if (keys.Length > 64 || keys.Any(char.IsControl)) keys = "";
        return (title, keys);
    }

    public static bool SkipChildren(string label) => Command(label) is
        "HISTORY" or "BOOKMARKS" or "FAVORITES" or "OPEN RECENT" or "RECENT FILES" or "RECENT DOCUMENTS"
        or "DẤU TRANG" or "LỊCH SỬ" or "MỞ GẦN ĐÂY" or "TỆP GẦN ĐÂY";
}
