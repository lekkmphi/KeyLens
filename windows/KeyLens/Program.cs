using System.Runtime.InteropServices;
using System.Text;

namespace KeyLens;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Contains("--self-test")) return Checks.Run();
        using var mutex = new Mutex(true, @"Local\KeyLens.Windows.SingleInstance", out bool first);
        if (!first)
        {
            MessageBox.Show("KeyLens đang chạy. Nhấn Ctrl + Alt + Space hoặc mở biểu tượng trên khay hệ thống.\nKeyLens is running. Press Ctrl + Alt + Space or use the tray icon.", "KeyLens");
            return 0;
        }
        using var app = new PanelWindow(new Library());
        app.Start();
        Application.Run();
        return 0;
    }
}

internal sealed class PanelWindow : Form
{
    private readonly Library store;
    private readonly NotifyIcon tray;
    private readonly ContextMenuStrip trayMenu = new(), rowMenu = new();
    private readonly ToolStrip tools = new() { GripStyle = ToolStripGripStyle.Hidden, Padding = new Padding(8, 6, 8, 6) };
    private readonly Label heading = new() { Dock = DockStyle.Top, Height = 54, Padding = new Padding(16, 0, 0, 0), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly Label status = new() { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(12, 0, 0, 0), TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly ListView rows = new() { Dock = DockStyle.Fill, FullRowSelect = true, MultiSelect = false, View = View.Details, ShowItemToolTips = true, BorderStyle = BorderStyle.None };
    private readonly System.Windows.Forms.Timer watch = new() { Interval = 400 };
    private Target? previous, target;
    private List<Entry> scanned = [], visible = [];
    private readonly Dictionary<string, List<Entry>> summaries = new();
    private int revision;
    private bool pinned, dialog, exiting, registered, scanning;
    private string T(string en, string vi) => store.T(en, vi);
    private string AppName => target?.App ?? "windows";
    private Entry? Selected => rows.SelectedItems.Count > 0 ? rows.SelectedItems[0].Tag as Entry : null;

    [DllImport("user32.dll")] private static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(nint hwnd, int id);
    protected override void WndProc(ref Message message)
    {
        if (message.Msg == 0x0312 && message.WParam == 1)
        {
            if (!dialog) { if (Visible) Dismiss(); else Display(Target.Active() ?? previous); }
            return;
        }
        base.WndProc(ref message);
    }

    public PanelWindow(Library library)
    {
        store = library;
        Text = "KeyLens";
        Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        tray = new NotifyIcon { Text = "KeyLens  •  Ctrl + Alt + Space", Icon = Icon, ContextMenuStrip = trayMenu };
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Size = new Size(870, 660);
        MinimumSize = new Size(580, 360);
        Font = new Font("Segoe UI", 10);
        heading.Font = new Font("Segoe UI Semibold", 15);
        status.Font = new Font("Segoe UI", 9);
        rows.Columns.Add("", 400);
        rows.Columns.Add("", 155);
        rows.Columns.Add("", 180);
        rows.Resize += (_, _) => rows.Columns[0].Width = Math.Max(180, rows.ClientSize.Width - 355);
        rows.ContextMenuStrip = rowMenu;
        rows.DoubleClick += (_, _) => Execute();
        rows.MouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Right && rows.GetItemAt(e.X, e.Y) is { } item) item.Selected = true;
        };
        rowMenu.Opening += (_, e) =>
        {
            if (Selected is not { } item) { e.Cancel = true; return; }
            rowMenu.Items[0].Text = store.Settings.Stars.Contains(item.Id(AppName))
                ? T("Remove bookmark", "Bỏ đánh dấu") : T("Bookmark", "Đánh dấu");
        };
        tray.DoubleClick += (_, _) => Display(previous);
        watch.Tick += (_, _) => { if (Target.Active() is { } current) previous = current; };
        FormClosing += (_, e) =>
        {
            if (!exiting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Dismiss(); }
        };
        Deactivate += (_, _) => { if (!dialog && !pinned && !rowMenu.Visible) Dismiss(); };
        var close = new Button { Text = "Esc", Dock = DockStyle.Right, Width = 64, FlatStyle = FlatStyle.Flat, ForeColor = Color.White };
        close.Click += (_, _) => Dismiss();
        heading.Controls.Add(close);
        Controls.AddRange([rows, status, tools, heading]);
        CancelButton = close;
        ApplyLanguage();
    }

    public void Start()
    {
        previous = Target.Active();
        registered = RegisterHotKey(Handle, 1, 0x4003, 0x20); // MOD_NOREPEAT | ALT | CONTROL, Space
        tray.Visible = true;
        watch.Start();
        if (!registered)
            tray.ShowBalloonTip(5000, "KeyLens", T("Shortcut in use. Double-click the tray icon.", "Phím tắt đang bận. Nhấp đúp vào biểu tượng ở khay hệ thống."), ToolTipIcon.Warning);
        else
            tray.ShowBalloonTip(3500, "KeyLens", T("Press Ctrl + Alt + Space to show shortcuts.", "Nhấn Ctrl + Alt + Space để xem phím tắt."), ToolTipIcon.Info);
    }

    private void Dismiss()
    {
        revision++;
        pinned = false;
        TopMost = false;
        Hide();
    }

    private void ApplyLanguage()
    {
        trayMenu.Items.Clear();
        trayMenu.Items.Add(T("Show shortcuts", "Hiện phím tắt") + "    Ctrl+Alt+Space", null, (_, _) => Display(previous));
        trayMenu.Items.Add(T("Settings", "Cài đặt"), null, (_, _) => Preferences());
        trayMenu.Items.Add(T("Exit", "Thoát"), null, (_, _) => { exiting = true; Application.Exit(); });
        rowMenu.Items.Clear();
        rowMenu.Items.Add("★", null, (_, _) => Change(false));
        rowMenu.Items.Add(T("Hide shortcut", "Ẩn phím tắt"), null, (_, _) => Change(true));
        tools.Items.Clear();
        tools.Items.Add(T("Scan again", "Quét lại"), null, (_, _) => Display(target));
        tools.Items.Add(pinned ? T("Unpin", "Bỏ ghim") : T("Pin", "Ghim"), null, (_, _) =>
        {
            TopMost = pinned = !pinned;
            tools.Items[1].Text = pinned ? T("Unpin", "Bỏ ghim") : T("Pin", "Ghim");
        });
        tools.Items.Add(T("Export Markdown", "Xuất Markdown"), null, (_, _) => Export());
        if (Photoshop.Matches(AppName))
        {
            var menu = new ToolStripDropDownButton(T("Photoshop shortcuts", "Phím Photoshop"));
            menu.DropDownItems.Add(T("Open summary (.html)…", "Mở bảng phím (.html)…"), null, (_, _) => OpenSummary());
            menu.DropDownItems.Add(T("Use defaults", "Dùng phím mặc định"), null, (_, _) =>
            {
                summaries.Remove(AppName);
                Render();
            });
            tools.Items.Add(menu);
        }
        tools.Items.Add(T("Settings", "Cài đặt"), null, (_, _) => Preferences());
        tools.Items.Add(T("Close", "Đóng") + "   Esc", null, (_, _) => Dismiss());
        rows.Columns[0].Text = T("Command", "Lệnh");
        rows.Columns[1].Text = T("Shortcut", "Phím tắt");
        rows.Columns[2].Text = T("Source / action", "Nguồn / thao tác");
        rows.BackColor = store.Settings.Dark ? Color.FromArgb(30, 43, 48) : Color.White;
        rows.ForeColor = store.Settings.Dark ? Color.WhiteSmoke : Color.FromArgb(24, 43, 48);
        heading.ForeColor = Color.White;
        heading.BackColor = Color.FromArgb(10, 98, 103);
    }

    internal async void Display(Target? requested)
    {
        if (dialog || exiting) return;
        if (requested is { Alive: false }) requested = null;
        if (requested != null && store.Settings.Ignored.Contains(requested.App))
        {
            Dismiss();
            return;
        }
        int request = ++revision;
        target = requested;
        scanned = [];
        scanning = requested != null;
        ApplyLanguage();
        Render();
        if (!Visible)
        {
            var area = Screen.FromPoint(Cursor.Position).WorkingArea;
            Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
            Location = new Point(area.Left + (area.Width - Width) / 2, area.Top + (area.Height - Height) / 2);
            Show();
            Activate();
        }
        if (requested == null) return;
        var detected = await Scanner.Read(requested);
        if (request != revision || IsDisposed || !Visible) return;
        if (!requested.Alive) { Dismiss(); return; }
        scanning = false;
        scanned = detected;
        Render();
    }

    internal int RowCount => rows.Items.Count;
    private string Title(Entry row) => row.Origin == Source.Custom ? row.Title : store.Translate(row.Title);
    private string Origin(Entry row) => row.Origin switch
    {
        Source.Menu => row.Run == null ? T("Menu · Reference", "Menu · Tra cứu") : T("Menu · Double-click", "Menu · Nhấp đúp"),
        Source.Custom => T("My shortcuts", "Cá nhân"),
        Source.PhotoshopFile => T("Photoshop file", "Tệp Photoshop"),
        _ => T("Default", "Mặc định")
    };

    private void OpenSummary()
    {
        dialog = true;
        try
        {
            using var panel = new OpenFileDialog
            {
                Title = "Photoshop → Edit → Keyboard Shortcuts → Summarize",
                Filter = "Photoshop (*.html, *.htm)|*.html;*.htm"
            };
            if (panel.ShowDialog(this) != DialogResult.OK) return;
            summaries[AppName] = PhotoshopSummary.Load(panel.FileName);
            Render();
        }
        catch
        {
            MessageBox.Show(this, T("Choose a local HTML table exported with Photoshop → Edit → Keyboard Shortcuts → Summarize.",
                "Hãy chọn bảng HTML trên máy được xuất từ Photoshop → Edit → Keyboard Shortcuts → Summarize."), "KeyLens");
        }
        finally { dialog = false; }
    }

    private void Render()
    {
        visible = Catalog.Combine(AppName, scanned, store, summaries.GetValueOrDefault(AppName));
        heading.Text = $"KeyLens    /    {AppName}    ·    {visible.Count} " + T("shortcuts", "phím tắt");
        rows.BeginUpdate();
        rows.Items.Clear();
        rows.Groups.Clear();
        var stars = store.Settings.Stars;
        foreach (var group in visible.OrderByDescending(e => stars.Contains(e.Id(AppName))).GroupBy(e => stars.Contains(e.Id(AppName)) ? "Bookmarked" : e.Group))
        {
            var section = new ListViewGroup(store.Translate(group.Key)) { CollapsedState = ListViewGroupCollapsedState.Expanded };
            rows.Groups.Add(section);
            foreach (var entry in group)
            {
                rows.Items.Add(new ListViewItem(new[] { Title(entry), entry.Keys, Origin(entry) }, section)
                    { Tag = entry, ToolTipText = entry.Title + "    " + entry.Keys });
            }
        }
        rows.EndUpdate();
        int count = visible.Count(e => e.Origin == Source.Menu);
        status.Text = store.Unreadable ? T("Check your local JSON files in Settings.", "Kiểm tra các tệp JSON trong Cài đặt.") :
            scanning ? T("Reading application menus…", "Đang quét menu ứng dụng…") :
            summaries.ContainsKey(AppName) ? T($"{count} from menus. Photoshop file loaded for this session.",
                                              $"{count} phím từ menu. Bảng phím Photoshop chỉ dùng trong phiên này.") :
            Photoshop.Matches(AppName) ? T($"{count} from menus. For custom keys, open a Summarize file under Photoshop shortcuts.",
                                            $"{count} phím từ menu. Nếu đã đổi phím, mở tệp Summarize trong Phím Photoshop.") :
            T($"{count} from menus. Right-click to bookmark or hide.", $"{count} phím từ menu. Nhấp chuột phải để đánh dấu hoặc ẩn.");
    }

    private void Change(bool hide)
    {
        if (Selected is not { } row) return;
        var id = row.Id(AppName);
        if (hide) store.Settings.Hidden.Add(id);
        else if (!store.Settings.Stars.Remove(id)) store.Settings.Stars.Add(id);
        try { store.SaveOptions(); } catch { status.Text = T("Reload settings first.", "Hãy tải lại cài đặt."); return; }
        Render();
    }

    private async void Execute()
    {
        if (Selected?.Run is not { } run || target is not { } source) return;
        Dismiss();
        try
        {
            if (!source.Restore()) throw new InvalidOperationException();
            await Task.Run(run);
        }
        catch { if (!exiting) tray.ShowBalloonTip(3000, "KeyLens", T("Command unavailable. Scan again.", "Lệnh không khả dụng. Hãy quét lại."), ToolTipIcon.Warning); }
    }

    private void Preferences()
    {
        if (dialog) return;
        dialog = true;
        try
        {
            using var editor = new SettingsDialog(store, target?.App ?? previous?.App ?? "");
            if (Visible) editor.ShowDialog(this); else editor.ShowDialog();
            ApplyLanguage();
            if (Visible && store.Settings.Ignored.Contains(AppName)) Dismiss();
            else if (Visible) Render();
        }
        finally { dialog = false; }
    }

    private static string Escape(string text) => text.Replace("\\", "\\\\").Replace("|", "\\|").Replace("\n", " ").Replace("\r", " ").Replace("<", "&lt;").Replace(">", "&gt;").Replace("[", "\\[");
    private void Export()
    {
        dialog = true;
        try
        {
            using var panel = new SaveFileDialog { Filter = "Markdown (*.md)|*.md", FileName = "KeyLens-" + AppName + ".md" };
            if (panel.ShowDialog(this) != DialogResult.OK) return;
            Library.RequireLocal(panel.FileName);
            var lines = new List<string> { "# " + Escape(AppName), "", T("| Group | Command | Shortcut | Source / action |", "| Nhóm | Lệnh | Phím tắt | Nguồn / thao tác |"), "| --- | --- | --- | --- |" };
            lines.AddRange(visible.Select(e => $"| {Escape(store.Translate(e.Group))} | {Escape(Title(e))} | {Escape(e.Keys)} | {Origin(e)} |"));
            File.WriteAllLines(panel.FileName, lines, Encoding.UTF8);
        }
        catch { MessageBox.Show(T("Choose a writable local folder.", "Hãy chọn thư mục cục bộ có thể ghi.")); }
        finally { dialog = false; }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            if (registered && IsHandleCreated) UnregisterHotKey(Handle, 1);
            watch.Dispose();
            tray.Visible = false;
            tray.Dispose();
            rowMenu.Dispose();
            trayMenu.Dispose();
        }
        base.Dispose(disposing);
    }
}
