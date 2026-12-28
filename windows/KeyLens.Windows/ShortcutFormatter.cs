using System.Text;
using System.Text.RegularExpressions;

namespace KeyLens.Windows;

internal static class ShortcutFormatter
{
    public static string Format(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "";
        var value = Regex.Replace(raw.Trim(), @"\s*\+\s*", "+").Replace("Control+", "Ctrl+", StringComparison.OrdinalIgnoreCase)
            .Replace("Windows+", "Win+", StringComparison.OrdinalIgnoreCase)
            .Replace("Menu+", "Alt+", StringComparison.OrdinalIgnoreCase)
            .Replace("Return", "Enter", StringComparison.OrdinalIgnoreCase)
            .Replace("Escape", "Esc", StringComparison.OrdinalIgnoreCase)
            .Replace("Prior", "PageUp", StringComparison.OrdinalIgnoreCase)
            .Replace("Next", "PageDown", StringComparison.OrdinalIgnoreCase);
        value = Regex.Replace(value, @"\s*\+\s*", "+");
        return value.Trim();
    }
    public static string Markdown(string app, IEnumerable<Shortcut> entries, bool vietnamese)
    {
        static string Escape(string value) => Regex.Replace(value.Replace("\r", " ").Replace("\n", " "), @"([\\|*_`\[\]<>#~])", @"\$1");
        var writer = new StringBuilder().AppendLine("# " + Escape(app));
        foreach (var group in entries.GroupBy(x => x.Group))
        {
            writer.AppendLine().AppendLine("## " + Escape(group.Key)).AppendLine();
            writer.AppendLine(vietnamese ? "| Lệnh | Phím tắt |" : "| Command | Shortcut |");
            writer.AppendLine("| --- | --- |");
            foreach (var item in group) writer.AppendLine($"| {Escape(item.Title)} | {Escape(item.Keys)} |");
        }
        return writer.ToString();
    }
}
