using System.Diagnostics;
using System.Runtime.InteropServices;

namespace KeyLens;

internal sealed record Target(nint Window, int Pid, string App)
{
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out int pid);
    [DllImport("user32.dll")] private static extern bool IsWindow(nint hwnd);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint hwnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(nint hwnd, System.Text.StringBuilder text, int max);

    public bool Alive => IsWindow(Window) && GetWindowThreadProcessId(Window, out var actual) != 0 && actual == Pid;
    public bool Current => Alive && Window == GetForegroundWindow();
    public bool Restore() => Alive && (Current || SetForegroundWindow(Window));

    public static Target? Active()
    {
        var hwnd = GetForegroundWindow();
        GetWindowThreadProcessId(hwnd, out var pid);
        if (pid <= 0 || pid == Environment.ProcessId) return null;
        var className = new System.Text.StringBuilder(256);
        GetClassName(hwnd, className, className.Capacity);
        if (className.ToString() is "Shell_TrayWnd" or "Shell_SecondaryTrayWnd" or "NotifyIconOverflowWindow" or "#32768") return null;
        try
        {
            using var process = Process.GetProcessById(pid);
            return new Target(hwnd, pid, process.ProcessName.ToLowerInvariant());
        }
        catch { return null; }
    }
}

internal static class Catalog
{
    public static List<Entry> Combine(string app, IEnumerable<Entry> detected, Library library,
                                      IReadOnlyList<Entry>? photoshopFile = null)
    {
        // Prefer the invokable UI Automation record when Win32 exposes the same command.
        static (string, string) Binding(Entry e) => (ShortcutText.Command(e.Title), ShortcutText.Chord(e.Keys));
        var output = detected.GroupBy(Binding)
            .Select(group => group.FirstOrDefault(e => e.Run != null) ?? group.First()).ToList();
        var found = output.Select(r => ShortcutText.Chord(r.Keys)).ToHashSet();
        var custom = library.Custom.Where(c => c.App.Equals(app, StringComparison.OrdinalIgnoreCase))
            .Select(c => c.AsRow()).ToList();
        bool photoshop = Photoshop.Matches(app);
        if (photoshop)
        {
            var scanned = output.Select(Binding).ToHashSet();
            var commands = output.Select(e => ShortcutText.Command(e.Title)).ToHashSet();
            foreach (var item in custom)
            {
                found.Add(ShortcutText.Chord(item.Keys));
                commands.Add(ShortcutText.Command(item.Title));
            }
            // A user-selected summary replaces defaults, including unassigned shortcuts.
            foreach (var item in photoshopFile ?? Photoshop.Defaults)
                if (!commands.Contains(ShortcutText.Command(item.Title)) && !found.Contains(ShortcutText.Chord(item.Keys)))
                    output.Add(item);
            found.UnionWith(output.Select(e => ShortcutText.Chord(e.Keys)));
            output.AddRange(custom.Where(e => !scanned.Contains(Binding(e))));
        }
        void Add(string section, params (string, string)[] rows)
        {
            foreach (var (label, keys) in rows)
                if (found.Add(ShortcutText.Chord(keys))) output.Add(new Entry(section, label, keys));
        }
        if (app is "chrome" or "msedge" or "firefox" or "brave" or "opera" or "vivaldi")
        {
            bool firefox = app == "firefox";
            Add("Browser", ("New tab", "Ctrl+T"), ("Reopen closed tab", "Ctrl+Shift+T"),
                ("New window", "Ctrl+N"), (firefox ? "New private window" : "New incognito window", firefox ? "Ctrl+Shift+P" : "Ctrl+Shift+N"),
                ("Close tab", "Ctrl+W"), ("Next tab", "Ctrl+Tab"), ("Previous tab", "Ctrl+Shift+Tab"),
                ("Address bar", "Ctrl+L"), ("Downloads", "Ctrl+J"), ("Browser history", "Ctrl+H"),
                ("Bookmark this tab", "Ctrl+D"), ("Find in page", "Ctrl+F"), ("Reload", "Ctrl+R"),
                ("Go back", "Alt+Left"), ("Go forward", "Alt+Right"), ("Zoom in", "Ctrl++"),
                ("Zoom out", "Ctrl+-"), ("Reset zoom", "Ctrl+0"), ("Full screen", "F11"), ("Print", "Ctrl+P"));
        }
        if (app == "explorer")
            Add("File", ("New folder", "Ctrl+Shift+N"), ("Rename selected item", "F2"),
                ("Properties", "Alt+Enter"), ("Move to Recycle Bin", "Delete"), ("Refresh", "F5"),
                ("Select address bar", "Alt+D"), ("Go back", "Alt+Left"), ("Go forward", "Alt+Right"));
        if (app == "notepad")
            Add("File", ("New", "Ctrl+N"), ("Open", "Ctrl+O"), ("Save", "Ctrl+S"), ("Save as", "Ctrl+Shift+S"),
                ("Print", "Ctrl+P"), ("Find", "Ctrl+F"), ("Replace", "Ctrl+H"), ("Time/Date", "F5"));
        if (app is "chrome" or "msedge" or "firefox" or "brave" or "opera" or "vivaldi" or "notepad" or "explorer" or "winword" or "excel" or "code")
            Add("Edit", ("Undo", "Ctrl+Z"), ("Cut", "Ctrl+X"), ("Copy", "Ctrl+C"), ("Paste", "Ctrl+V"), ("Select all", "Ctrl+A"));
        Add("Windows shortcuts", ("Switch apps", "Alt+Tab"), ("Close active window", "Alt+F4"),
            ("Show desktop", "Win+D"), ("Open File Explorer", "Win+E"), ("Open Settings", "Win+I"),
            ("Open Task Manager", "Ctrl+Shift+Esc"), ("Take a screenshot", "Win+Shift+S"),
            ("Snap left", "Win+Left"), ("Snap right", "Win+Right"), ("Clipboard history", "Win+V"),
            ("Lock computer", "Win+L"), ("Run dialog", "Win+R"), ("New virtual desktop", "Win+Ctrl+D"));
        if (!photoshop) output.AddRange(custom);
        return output.DistinctBy(e => e.Id(app)).Where(e => !library.Settings.Hidden.Contains(e.Id(app))).ToList();
    }
}
