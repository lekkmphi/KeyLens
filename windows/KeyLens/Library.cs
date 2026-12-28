global using System;
global using System.Collections.Generic;
global using System.IO;
global using System.Linq;
global using System.Threading;
global using System.Threading.Tasks;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace KeyLens;

internal enum Source { Default, Menu, Custom, PhotoshopFile }

internal sealed record Entry(string Group, string Title, string Keys, Action? Run = null, Source Origin = Source.Default)
{
    public string Id(string app) => string.Join("\u001f", app, Group, Title, Keys);
}

internal sealed record CustomEntry(
    [property: JsonPropertyName("bundleID")] string App,
    [property: JsonPropertyName("title")] string Title,
    [property: JsonPropertyName("keys")] string Keys)
{
    [JsonExtensionData] public Dictionary<string, JsonElement>? Extra { get; set; }
    public Entry AsRow() => new("My Shortcuts", Title, Keys, Origin: Source.Custom);
    public override string ToString() => $"{App}   ·   {Title}   ·   {Keys}";
}

internal sealed class Options
{
    public bool Vietnamese { get; set; } = true;
    public HashSet<string> Stars { get; set; } = [];
    public HashSet<string> Hidden { get; set; } = [];
    public HashSet<string> Ignored { get; set; } = [];
    public bool Dark { get; set; }
    public bool FollowSystem { get; set; }
    public bool CloseOnRelease { get; set; }
    public bool Zebra { get; set; } = true;
    public int Columns { get; set; }
    public int FontSize { get; set; } = 14;
}

internal sealed class Library
{
    private const int Limit = 2_000_000;
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true, WriteIndented = true };
    private readonly string folder;
    private string FileName => Path.Combine(folder, "shortcuts.json");
    private string Prefs => Path.Combine(folder, "preferences.json");
    private byte[]? original, originalPrefs;
    public Options Settings { get; private set; } = new();
    public List<CustomEntry> Custom { get; private set; } = [];
    public bool Unreadable { get; private set; }
    public string T(string en, string vi) => Settings.Vietnamese ? vi : en;

    public Library(string? directory = null)
    {
        folder = directory ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KeyLens");
        Reload();
    }

    public static void RequireLocal(string path)
    {
        var full = Path.GetFullPath(path);
        if (full.StartsWith(@"\\", StringComparison.Ordinal) ||
            new DriveInfo(Path.GetPathRoot(full)!).DriveType is not (DriveType.Fixed or DriveType.Removable or DriveType.Ram))
            throw new IOException("Local files only.");
        for (string? check = full; check != null; check = Path.GetDirectoryName(check))
        {
            if ((File.Exists(check) || Directory.Exists(check)) &&
                (File.GetAttributes(check) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Choose a local folder without links.");
        }
    }

    internal static byte[]? Read(string path)
    {
        RequireLocal(path);
        if (!File.Exists(path)) return null;
        using var stream = File.OpenRead(path);
        if (stream.Length > Limit) throw new InvalidDataException();
        var bytes = new byte[checked((int)stream.Length)];
        stream.ReadExactly(bytes);
        return bytes;
    }

    private static List<CustomEntry> Decode(byte[] data)
    {
        var rows = JsonSerializer.Deserialize<List<CustomEntry>>(data, Json) ?? throw new InvalidDataException();
        if (rows.Count > 5000) throw new InvalidDataException();
        foreach (var row in rows)
        {
            if (row == null || string.IsNullOrWhiteSpace(row.App) || string.IsNullOrWhiteSpace(row.Title)
                || string.IsNullOrWhiteSpace(row.Keys) || row.App.Length > 255 || row.Title.Length > 240 ||
                row.Keys.Length > 64 || (row.App + row.Title + row.Keys).Any(char.IsControl))
                throw new InvalidDataException();
        }
        return rows;
    }

    public bool Reload()
    {
        try
        {
            var data = Read(FileName);
            var prefs = Read(Prefs);
            var settings = prefs == null ? new Options { FollowSystem = true } : JsonSerializer.Deserialize<Options>(prefs, Json);
            if (settings?.Stars == null || settings.Hidden == null || settings.Ignored == null) throw new InvalidDataException();
            settings.Columns = Math.Clamp(settings.Columns, 0, 4);
            settings.FontSize = Math.Clamp(settings.FontSize, 13, 17);
            Custom = data == null ? [] : Decode(data);
            Settings = settings;
            original = data;
            originalPrefs = prefs;
            Unreadable = false;
            return true;
        }
        catch { Unreadable = true; return false; }
    }

    private byte[] Write<T>(string path, T value, byte[]? baseline)
    {
        if (Unreadable) throw new InvalidDataException();
        var data = JsonSerializer.SerializeToUtf8Bytes(value, Json);
        if (data.Length > Limit) throw new InvalidDataException();
        RequireLocal(path);
        Directory.CreateDirectory(folder);
        string temp = Path.Combine(folder, Path.GetRandomFileName());
        try
        {
            File.WriteAllBytes(temp, data);
            var now = Read(path);
            if (baseline == null ? now != null : now == null || !now.SequenceEqual(baseline))
                throw new IOException("Reload first.");
            File.Move(temp, path, baseline != null);
            return data;
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public void SaveOptions()
    {
        try { originalPrefs = Write(Prefs, Settings, originalPrefs); }
        catch { Reload(); throw; }
    }

    public int Merge(string source)
    {
        var rows = Decode(Read(source) ?? throw new InvalidDataException());
        var known = Custom.Select(c => (c.App.ToLowerInvariant(), c.Title, c.Keys)).ToHashSet();
        var added = rows.Where(c => known.Add((c.App.ToLowerInvariant(), c.Title, c.Keys))).ToList();
        if (added.Count > 0) Replace([.. Custom, .. added]);
        return added.Count;
    }

    public void Replace(List<CustomEntry> next)
    {
        _ = Decode(JsonSerializer.SerializeToUtf8Bytes(next, Json));
        original = Write(FileName, next, original);
        Custom = next;
    }

    private static readonly Dictionary<string,string> Labels = JsonSerializer.Deserialize<Dictionary<string,string>>(
        typeof(Library).Assembly.GetManifestResourceStream("KeyLens.Vietnamese.json")!)!;
    public string Translate(string title)
    {
        if (!Settings.Vietnamese) return title;
        return string.Join(" › ", title.Split(" › ").Select(part => {
            var text = part.Trim().TrimEnd('.', '…').Trim();
            var key = text.ToLowerInvariant().Replace(" & ", " and ");
            return Labels.TryGetValue(key, out var label) ? label + (text == part.Trim() ? "" : "…") : part;
        }));
    }
}
