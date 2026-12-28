using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Automation;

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
    public static List<Entry> Combine(string app, IEnumerable<Entry> detected, Library library)
    {
        var output = detected.ToList();
        var found = output.Select(r => r.Keys.Replace(" ", "")).ToHashSet(StringComparer.OrdinalIgnoreCase);
        void Add(string section, params (string, string)[] rows)
        {
            foreach (var (label, keys) in rows)
                if (found.Add(keys)) output.Add(new Entry(section, label, keys));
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
        output.AddRange(library.Custom.Where(c => c.App.Equals(app, StringComparison.OrdinalIgnoreCase)).Select(c => c.AsRow()));
        return output.DistinctBy(e => e.Id(app)).Where(e => !library.Settings.Hidden.Contains(e.Id(app))).ToList();
    }
}

// Keep UI Automation on an MTA worker. Only read names and accelerators of menu items.
// A blocked provider can occupy at most one worker; the built-in list stays available.
internal static class Scanner
{
    private static int busy;
    public static async Task<List<Entry>> Read(Target target)
    {
        if (Interlocked.Exchange(ref busy, 1) != 0) return [];
        var work = Task.Run(() =>
        {
            var result = new List<Entry>();
            try
            {
                var walker = TreeWalker.ControlViewWalker;
                var clock = Stopwatch.StartNew();
                int remaining = 650;
                bool Expired() => remaining <= 0 || clock.ElapsedMilliseconds > 2000 || !target.Alive;
                void Visit(AutomationElement parent, int depth, bool inBar, string group, string path)
                {
                    if (depth > 9 || Expired()) return;
                    var node = walker.GetFirstChild(parent);
                    for (int i = 0; node != null && i < 100 && !Expired(); i++, node = walker.GetNextSibling(node))
                    {
                        remaining--;
                        var type = node.Current.ControlType;
                        if (type == ControlType.MenuBar || (inBar && type == ControlType.Menu))
                            Visit(node, depth + 1, true, group, path);
                        else if (!inBar && depth < 3 && (type == ControlType.Pane || type == ControlType.TitleBar || type == ControlType.ToolBar))
                            Visit(node, depth + 1, false, "", "");
                        else if (inBar && type == ControlType.MenuItem)
                        {
                            var menu = node;
                            var label = menu.Current.Name.Trim();
                            if (label.Length == 0 || label.Length > 240) continue;
                            string keys = menu.Current.AcceleratorKey.Trim();
                            string title = path.Length == 0 ? label : path + " › " + label;
                            if (keys.Length is > 0 and <= 64)
                            {
                                Action? run = null;
                                if (menu.Current.IsEnabled && menu.TryGetCurrentPattern(InvokePattern.Pattern, out _))
                                    run = () => Invoke(target, menu, label, keys);
                                result.Add(new Entry(group.Length > 0 ? group : "Menu", title, keys, run));
                            }
                            if (label.ToLowerInvariant() is "history" or "bookmarks" or "favorites" or "dấu trang" or "lịch sử") continue;
                            Visit(menu, depth + 1, true, group.Length == 0 ? label : group, group.Length == 0 ? "" : title);
                        }
                    }
                }
                if (target.Alive) Visit(AutomationElement.FromHandle(target.Window), 0, false, "", "");
            }
            catch (Exception) { /* Providers may disappear while their menus are read. */ }
            finally { Interlocked.Exchange(ref busy, 0); }
            return result;
        });
        if (await Task.WhenAny(work, Task.Delay(2300)) != work) return [];
        return await work;
    }

    private static void Invoke(Target target, AutomationElement element, string name, string keys)
    {
        if (!target.Current || element.Current.ProcessId != target.Pid || !element.Current.IsEnabled ||
            element.Current.Name.Trim() != name || element.Current.AcceleratorKey.Trim() != keys ||
            !element.TryGetCurrentPattern(InvokePattern.Pattern, out var pattern) || !target.Current)
            throw new InvalidOperationException();
        ((InvokePattern)pattern).Invoke();
    }
}
