using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace KeyLens;

// Read only existing HMENU strings. Do not open menus, send commands or query document controls.
internal static class NativeMenus
{
    [DllImport("user32.dll")] private static extern nint GetMenu(nint hwnd);
    [DllImport("user32.dll")] private static extern nint GetSubMenu(nint menu, int position);
    [DllImport("user32.dll")] private static extern int GetMenuItemCount(nint menu);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetMenuString(nint menu, int position, StringBuilder text, int max, uint flags);

    public static List<Entry> Read(Target target)
    {
        var rows = new List<Entry>();
        var visited = new HashSet<nint>();
        var text = new StringBuilder(320);
        var clock = Stopwatch.StartNew();
        int budget = 650;

        void Visit(nint menu, int depth, string group, string path)
        {
            if (menu == 0 || depth > 9 || !visited.Add(menu)) return;
            int count = Math.Min(GetMenuItemCount(menu), 100);
            for (int i = 0; i < count; i++)
            {
                if (--budget < 0 || clock.ElapsedMilliseconds > 500 || !target.Alive) return;
                const uint byPosition = 0x400;
                int length = GetMenuString(menu, i, text, text.Capacity, byPosition);
                if (length <= 0 || length >= text.Capacity - 1) continue;
                var (label, keys) = ShortcutText.Parse(text.ToString(), native: true);
                if (label.Length == 0) continue;
                string title = path.Length == 0 ? label : path + " › " + label;
                if (keys.Length > 0)
                    rows.Add(new Entry(group.Length == 0 ? "Menu" : group, title, keys, Origin: Source.Menu));
                if (!ShortcutText.SkipChildren(label))
                    Visit(GetSubMenu(menu, i), depth + 1, depth == 0 ? label : group, depth == 0 ? "" : title);
            }
        }

        if (target.Alive) Visit(GetMenu(target.Window), 0, "", "");
        return rows;
    }
}
