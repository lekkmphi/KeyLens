using System.Text.Json;

namespace KeyLens.Windows;

internal sealed class ShortcutStore
{
    private const int MaxBytes = 2_000_000;
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true, PropertyNameCaseInsensitive = true };
    public static string DirectoryPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeyLens");
    public static string LibraryPath => Path.Combine(DirectoryPath, "shortcuts.json");
    public static string SettingsPath => Path.Combine(DirectoryPath, "settings.json");
    public Settings Settings { get; private set; } = new();
    public List<CustomShortcut> Custom { get; private set; } = [];
    public bool LoadFailed { get; private set; }
    private byte[]? _loadedBytes;

    public ShortcutStore() { Reload(); }
    public void Reload()
    {
        try
        {
            var settings = ReadJson<Settings>(SettingsPath) ?? new Settings();
            var bytes = File.Exists(LibraryPath) ? ReadBounded(LibraryPath) : null;
            List<CustomShortcut> records = bytes is null ? [] : Validate(JsonSerializer.Deserialize<List<CustomShortcut>>(bytes, Options) ?? throw new InvalidDataException("Invalid library"));
            settings.HoldSeconds = Math.Clamp(settings.HoldSeconds, 1, 2);
            settings.Columns = Math.Clamp(settings.Columns, 1, 5);
            settings.Ignored ??= [];
            settings.Bookmarked ??= [];
            settings.Hidden ??= [];
            Settings = settings;
            Custom = records;
            _loadedBytes = bytes;
            LoadFailed = false;
        }
        catch { LoadFailed = true; } // Keep existing in-memory data on malformed external edits.
    }
    private static T? ReadJson<T>(string path) => File.Exists(path) ? JsonSerializer.Deserialize<T>(ReadBounded(path), Options) : default;
    private static byte[] ReadBounded(string path)
    {
        var info = new FileInfo(path);
        if ((info.Attributes & FileAttributes.ReparsePoint) != 0 || info.Length > MaxBytes) throw new InvalidDataException("Invalid file");
        return File.ReadAllBytes(path);
    }
    public static List<CustomShortcut> Validate(IEnumerable<CustomShortcut> records)
    {
        var result = new List<CustomShortcut>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var record in records)
        {
            if (result.Count >= 5000) throw new InvalidDataException("Too many shortcuts");
            var item = new CustomShortcut(record.BundleID?.Trim() ?? "", record.Title?.Trim() ?? "", record.Keys?.Trim() ?? "");
            if (item.BundleID.Length is < 1 or > 255 || item.BundleID.Any(c => !(char.IsLetterOrDigit(c) || c is '.' or '-' or '_')) ||
                item.Title.Length is < 1 or > 240 || item.Keys.Length is < 1 or > 64 ||
                (item.Title + item.Keys).Any(char.IsControl)) throw new InvalidDataException("Invalid shortcut");
            if (ids.Add(item.Id)) result.Add(item);
        }
        if (result.Count > 5000) throw new InvalidDataException("Too many shortcuts");
        return result;
    }
    private void SaveLibrary(List<CustomShortcut> items)
    {
        if (LoadFailed) throw new InvalidOperationException("Reload the library before editing.");
        var current = File.Exists(LibraryPath) ? ReadBounded(LibraryPath) : null;
        if (!(current ?? []).SequenceEqual(_loadedBytes ?? [])) throw new IOException("The library changed externally. Reload it first.");
        var bytes = JsonSerializer.SerializeToUtf8Bytes(items, Options);
        if (bytes.Length > MaxBytes || items.Count > 5000) throw new InvalidDataException("Library too large");
        Directory.CreateDirectory(DirectoryPath);
        var temporary = LibraryPath + ".tmp";
        File.WriteAllBytes(temporary, bytes);
        File.Move(temporary, LibraryPath, true);
        _loadedBytes = bytes;
        Custom = items;
    }
    public void Add(string app, string title, string keys)
    {
        var item = Validate([new CustomShortcut(app, title, keys)])[0];
        if (Custom.Any(x => x.Id == item.Id)) throw new InvalidOperationException("Duplicate shortcut");
        SaveLibrary([.. Custom, item]);
    }
    public int Import(string path)
    {
        var entries = Validate(JsonSerializer.Deserialize<List<CustomShortcut>>(ReadBounded(path), Options) ?? throw new InvalidDataException("Invalid JSON"));
        var known = Custom.Select(c => c.Id).ToHashSet();
        var extra = entries.Where(x => known.Add(x.Id)).ToList();
        SaveLibrary([.. Custom, .. extra]);
        return extra.Count;
    }
    public void Remove(CustomShortcut entry)
    {
        SaveLibrary(Custom.Where(x => x.Id != entry.Id).ToList());
        Settings.Bookmarked.RemoveAll(x => x == entry.Id);
        Settings.Hidden.RemoveAll(x => x.ShortcutID == entry.Id);
        SaveSettings();
    }
    public bool IsHidden(Shortcut item, string app) => Settings.Hidden.Any(x => x.BundleID == app && x.ShortcutID == item.Id);
    public bool Bookmarked(Shortcut item) => Settings.Bookmarked.Contains(item.Id);
    public void ToggleBookmark(Shortcut item)
    {
        if (!Settings.Bookmarked.Remove(item.Id)) Settings.Bookmarked.Add(item.Id);
        SaveSettings();
    }
    public void Hide(Shortcut item, string app)
    {
        if (!IsHidden(item, app)) Settings.Hidden.Add(new HiddenShortcut(app, item.Id, item.Title, item.Keys));
        SaveSettings();
    }
    public void Restore(HiddenShortcut item) { Settings.Hidden.RemoveAll(x => x.BundleID == item.BundleID && x.ShortcutID == item.ShortcutID); SaveSettings(); }
    public void SaveSettings()
    {
        Directory.CreateDirectory(DirectoryPath);
        var temp = SettingsPath + ".tmp";
        File.WriteAllBytes(temp, JsonSerializer.SerializeToUtf8Bytes(Settings, Options));
        File.Move(temp, SettingsPath, true);
    }
}

internal sealed class Settings
{
    public bool Vietnamese { get; set; }
    public bool DoubleCtrl { get; set; } = true;
    public double HoldSeconds { get; set; } = 1.5;
    public int Columns { get; set; } = 3;
    public List<string> Ignored { get; set; } = [];
    public List<string> Bookmarked { get; set; } = [];
    public List<HiddenShortcut> Hidden { get; set; } = [];
}
