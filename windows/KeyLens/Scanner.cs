using System.Collections.Concurrent;
using System.Diagnostics;
using System.Windows.Automation;

namespace KeyLens;

internal static class Scanner
{
    // A hung third-party UIA provider must not prevent a later native menu scan.
    private static readonly SemaphoreSlim Workers = new(2, 2);

    public static async Task<List<Entry>> Read(Target target)
    {
        var native = Task.Run(() => NativeMenus.Read(target));
        var rows = new ConcurrentQueue<Entry>();
        if (Workers.Wait(0))
        {
            var clock = Stopwatch.StartNew();
            var work = Task.Run(() =>
            {
                try { ReadAutomation(target, rows, clock); }
                catch (Exception) { /* The window may have closed or refused UI Automation. */ }
                finally { Workers.Release(); }
            });
            await Task.WhenAny(work, Task.Delay(2300)).ConfigureAwait(false);
        }
        var combined = rows.ToList();
        combined.AddRange(await native.ConfigureAwait(false));
        return combined;
    }

    private static void ReadAutomation(Target target, ConcurrentQueue<Entry> rows, Stopwatch clock)
    {
        var walker = TreeWalker.ControlViewWalker;
        int remaining = 650;
        bool Expired() => remaining <= 0 || clock.ElapsedMilliseconds >= 2000 || !target.Alive;

        void Visit(AutomationElement parent, int depth, bool inBar, string group, string path)
        {
            if (depth > 9 || Expired()) return;
            var node = walker.GetFirstChild(parent);
            for (int i = 0; node != null && i < 100 && !Expired(); i++, node = walker.GetNextSibling(node))
            {
                remaining--;
                try
                {
                    var type = node.Current.ControlType;
                    if (type == ControlType.MenuBar || type == ControlType.Menu)
                        Visit(node, depth + 1, true, group, path);
                    else if (depth < 5 && (type == ControlType.Pane || type == ControlType.TitleBar ||
                             type == ControlType.ToolBar || type == ControlType.Group || type == ControlType.Custom))
                        Visit(node, depth + 1, inBar, group, path);
                    else if (inBar && type == ControlType.MenuItem)
                    {
                        var menu = node;
                        if (menu.Current.ProcessId != target.Pid || menu.Current.IsPassword) continue;
                        var (label, keys) = Describe(menu);
                        if (label.Length == 0) continue;
                        string title = path.Length == 0 ? label : path + " › " + label;
                        if (keys.Length > 0)
                        {
                            Action? run = null;
                            try
                            {
                                if (menu.Current.IsEnabled && menu.TryGetCurrentPattern(InvokePattern.Pattern, out _))
                                    run = () => Invoke(target, menu, label, keys);
                            }
                            catch (Exception) { /* Keep a readable menu item as a reference. */ }
                            rows.Enqueue(new Entry(group.Length > 0 ? group : "Menu", title, keys, run, Source.Menu));
                        }
                        if (!ShortcutText.SkipChildren(label))
                            Visit(menu, depth + 1, true, group.Length == 0 ? label : group, group.Length == 0 ? "" : title);
                    }
                }
                catch (Exception) { /* A single broken item should not discard its siblings. */ }
            }
        }
        if (target.Alive) Visit(AutomationElement.FromHandle(target.Window), 0, false, "", "");
    }

    private static (string, string) Describe(AutomationElement menu)
    {
        var name = menu.Current.Name;
        string accelerator;
        try { accelerator = menu.Current.AcceleratorKey; }
        catch (Exception) { accelerator = ""; }
        return ShortcutText.Parse(name, accelerator);
    }

    private static void Invoke(Target target, AutomationElement element, string name, string keys)
    {
        if (!target.Current || element.Current.ProcessId != target.Pid || !element.Current.IsEnabled ||
            element.Current.ControlType != ControlType.MenuItem || element.Current.IsPassword ||
            Describe(element) != (name, keys) ||
            !element.TryGetCurrentPattern(InvokePattern.Pattern, out var pattern) || !target.Current)
            throw new InvalidOperationException();
        ((InvokePattern)pattern).Invoke();
    }
}
