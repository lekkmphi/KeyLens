using System.Diagnostics;
using System.Windows.Automation;

namespace KeyLens.Windows;

/// <summary>
/// UI Automation only: inspect application menu items, never focused edit controls,
/// keystrokes, typed text, document contents or password fields. All provider calls
/// run on a dedicated STA thread. UIA providers may hang; bound traversal, and keep
/// the UI thread responsive. Timeout is best effort because a blocked COM call cannot
/// be reliably interrupted.
/// </summary>
internal static class MenuScanner
{
    private const int MaxItems = 1600;
    private const int MaxDepth = 8;
    private static readonly TimeSpan Budget = TimeSpan.FromSeconds(2.5);
    private static readonly TimeSpan BrowserGroupBudget = TimeSpan.FromMilliseconds(250);

    public static Task<ScanResult> ScanAsync(AppTarget target, CancellationToken token = default)
    {
        var completion = new TaskCompletionSource<ScanResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { completion.TrySetResult(Scan(target, token)); }
            catch (Exception ex) { completion.TrySetException(ex); }
        }) { IsBackground = true, Name = "KeyLens UI Automation" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }
    private static ScanResult Scan(AppTarget target, CancellationToken token)
    {
        var all = new List<MenuEntry>();
        var seen = new Dictionary<string, int>();
        var watch = Stopwatch.StartNew();
        var limited = false;
        var foreground = AppDetection.Foreground();
        if (foreground?.ProcessId != target.ProcessId) return new ScanResult(target, all, false);
        var root = AutomationElement.RootElement;
        var windows = root.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ProcessIdProperty, target.ProcessId));
        // Only inspect menu-bar descendants of a process's top-level windows.
        foreach (AutomationElement window in windows)
        {
            token.ThrowIfCancellationRequested();
            if (watch.Elapsed > Budget || all.Count >= MaxItems) { limited = true; break; }
            AutomationElementCollection bars;
            try { bars = window.FindAll(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuBar)); }
            catch (ElementNotAvailableException) { continue; }
            foreach (AutomationElement bar in bars)
            {
                if (watch.Elapsed > Budget || all.Count >= MaxItems) { limited = true; break; }
                var groups = bar.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuItem));
                foreach (AutomationElement group in groups)
                {
                    if (watch.Elapsed > Budget || all.Count >= MaxItems) { limited = true; break; }
                    var groupName = SafeName(group);
                    if (string.IsNullOrWhiteSpace(groupName)) continue;
                    var groupDeadline = watch.Elapsed + (IsBrowser(target.ProcessName) && IsLargeGroup(groupName) ? BrowserGroupBudget : TimeSpan.FromMilliseconds(650));
                    Walk(group, groupName, [], 0, target, all, seen, watch, groupDeadline, token, ref limited);
                }
            }
        }
        return new ScanResult(target, all, limited);
    }
    private static bool IsBrowser(string name) => new[] { "chrome", "firefox", "edge", "brave", "opera", "vivaldi" }.Any(name.Contains);
    private static bool IsLargeGroup(string name) => new[] { "history", "favorites", "bookmarks", "lịch sử", "dấu trang" }.Any(x => name.Contains(x, StringComparison.OrdinalIgnoreCase));
    private static string SafeName(AutomationElement element)
    {
        try { return element.Current.Name ?? ""; }
        catch (ElementNotAvailableException) { return ""; }
    }
    private static void Walk(AutomationElement parent, string group, IReadOnlyList<string> prefix, int depth, AppTarget target,
        List<MenuEntry> all, Dictionary<string, int> seen, Stopwatch watch, TimeSpan groupDeadline, CancellationToken token, ref bool limited)
    {
        if (depth >= MaxDepth) { limited = true; return; }
        if (watch.Elapsed > Budget || watch.Elapsed > groupDeadline || all.Count >= MaxItems) { limited = true; return; }
        AutomationElementCollection children;
        try { children = parent.FindAll(TreeScope.Children, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.MenuItem)); }
        catch (ElementNotAvailableException) { return; }
        // Some providers expose submenu items only while their menu is expanded.
        // Do not expand menus globally: expanding can change the foreground app or cause side effects.
        var n = Math.Min(children.Count, 120);
        if (children.Count > n) limited = true;
        for (var i = 0; i < n; i++)
        {
            token.ThrowIfCancellationRequested();
            if (watch.Elapsed > Budget || watch.Elapsed > groupDeadline || all.Count >= MaxItems) { limited = true; return; }
            var element = children[i];
            var name = SafeName(element).Trim();
            if (string.IsNullOrWhiteSpace(name)) continue;
            var trail = prefix.Concat([name]).ToArray();
            string keys = "";
            bool enabled = false;
            try
            {
                keys = ShortcutFormatter.Format(element.Current.AcceleratorKey);
                enabled = element.Current.IsEnabled;
            }
            catch (ElementNotAvailableException) { continue; }
            if (keys.Length > 0)
            {
                var identity = string.Join("\u001f", new[] { "menu", group }.Concat(trail).Append(keys));
                var count = seen.GetValueOrDefault(identity, 0);
                seen[identity] = count + 1;
                var item = new Shortcut($"{identity}\u001f{count}", group, string.Join(" › ", trail), keys, enabled, false);
                var selected = element;
                all.Add(new MenuEntry(item, enabled ? () => InvokeIfUnchanged(selected, target, name, keys) : null));
            }
            Walk(element, group, trail, depth + 1, target, all, seen, watch, groupDeadline, token, ref limited);
        }
    }
    private static void InvokeIfUnchanged(AutomationElement element, AppTarget target, string title, string keys)
    {
        if (AppDetection.Foreground()?.ProcessId != target.ProcessId) return;
        try
        {
            if (element.Current.ProcessId != target.ProcessId || !element.Current.IsEnabled ||
                element.Current.Name != title || ShortcutFormatter.Format(element.Current.AcceleratorKey) != keys) return;
            if (element.TryGetCurrentPattern(InvokePattern.Pattern, out var pattern))
                ((InvokePattern)pattern).Invoke();
        }
        catch (ElementNotAvailableException) { }
        catch (InvalidOperationException) { }
        catch (System.Runtime.InteropServices.COMException) { }
    }
}
