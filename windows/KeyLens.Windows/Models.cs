namespace KeyLens.Windows;

internal sealed record AppTarget(int ProcessId, string Name, string ProcessName);
internal sealed record Shortcut(string Id, string Group, string Title, string Keys, bool Enabled, bool Custom);
internal sealed record CustomShortcut(string BundleID, string Title, string Keys)
{
    public string Id => $"custom\u001f{BundleID}\u001f{Title}\u001f{Keys}";
}
internal sealed record HiddenShortcut(string BundleID, string ShortcutID, string Title, string Keys);
internal sealed record MenuEntry(Shortcut Shortcut, Action? Execute);
internal sealed record ScanResult(AppTarget Target, IReadOnlyList<MenuEntry> Entries, bool Limited);
