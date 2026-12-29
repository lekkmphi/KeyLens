using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms = System.Windows.Forms;

namespace KeyLens;

internal partial class PanelWindow : Window
{
    private readonly Library store;
    private readonly Forms.NotifyIcon tray;
    private readonly Forms.ContextMenuStrip trayMenu = new();
    private SettingsDialog? settingsDialog;
    private readonly DispatcherTimer watch = new() { Interval = TimeSpan.FromMilliseconds(400) };
    private readonly DispatcherTimer releaseWatch = new() { Interval = TimeSpan.FromMilliseconds(25) };
    private bool escapeRegistered;
    private readonly HashSet<string> folded = [];
    private readonly Dictionary<string, List<Entry>> summaries = new();
    private Target? previous, target;
    private List<Entry> scanned = [], visible = [];
    private int revision;
    private bool dialog, exiting, registered, scanning, updating;
    private string status = "";
    private string AppName => target?.App ?? "windows";
    private string T(string en, string vi) => store.T(en, vi);
    private string Label(Entry row) => row.Origin == Source.Custom ? row.Title : store.Translate(row.Title);
    private string Origin(Entry row) => row.Origin switch
    {
        Source.Menu => row.Run == null ? T("Menu · Reference", "Menu · Tra cứu") : T("Menu · Double-click", "Menu · Nhấp đúp"),
        Source.Custom => T("My shortcuts", "Cá nhân"),
        Source.PhotoshopFile => T("Photoshop file", "Tệp Photoshop"),
        _ => T("Default", "Mặc định")
    };

    [DllImport("user32.dll")] private static extern bool RegisterHotKey(nint hwnd, int id, uint modifiers, uint key);
    [DllImport("user32.dll")] private static extern bool UnregisterHotKey(nint hwnd, int id);
    [DllImport("user32.dll")] private static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern nint MonitorFromPoint(System.Drawing.Point point, uint flags);
    [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(nint monitor, int type, out uint x, out uint y);

    public PanelWindow(Library library)
    {
        store = library;
        InitializeComponent();
        var icon = System.Drawing.Icon.ExtractAssociatedIcon(Forms.Application.ExecutablePath) ?? System.Drawing.SystemIcons.Application;
        tray = new Forms.NotifyIcon { Text = "KeyLens  •  Ctrl + Alt + Space", Icon = icon, ContextMenuStrip = trayMenu };
        Logo.Source = Surface.Logo;
        tray.DoubleClick += (_, _) => Display(previous);
        watch.Tick += (_, _) => { if (Target.Active() is { } current) previous = current; };
        releaseWatch.Tick += (_, _) =>
        {
            if (!releaseWatch.IsEnabled || dialog) return;
            // Only the two activation modifiers. Never read Space or a character key.
            CheckRelease(GetAsyncKeyState(0x11) < 0, GetAsyncKeyState(0x12) < 0);
        };
        Closing += (_, e) =>
        {
            if (!exiting && watch.IsEnabled) { e.Cancel = true; Dismiss(); }
        };
        Closed += (_, _) =>
        {
            watch.Stop();
            releaseWatch.Stop();
            tray.Visible = false;
            tray.Dispose();
            trayMenu.Dispose();
            icon.Dispose();
        };
        Activated += (_, _) => BackgroundEscape(false);
        Deactivated += (_, _) =>
        {
            if (dialog || !IsVisible || exiting) return;
            if (Topmost) BackgroundEscape(true); else Dismiss();
        };
        Localize();
    }

    public void Start()
    {
        previous = Target.Active();
        var hwnd = new WindowInteropHelper(this).EnsureHandle();
        HwndSource.FromHwnd(hwnd)!.AddHook(HotKey);
        registered = RegisterHotKey(hwnd, 1, 0x4003, 0x20);
        tray.Visible = true;
        watch.Start();
        tray.ShowBalloonTip(4000, "KeyLens", registered
            ? T("Press Ctrl + Alt + Space to show shortcuts.", "Nhấn Ctrl + Alt + Space để xem phím tắt.")
            : T("Shortcut in use. Double-click the tray icon.", "Phím tắt đang bận. Nhấp đúp biểu tượng ở khay hệ thống."),
            registered ? Forms.ToolTipIcon.Info : Forms.ToolTipIcon.Warning);
    }

    private nint HotKey(nint hwnd, int msg, nint id, nint data, ref bool handled)
    {
        if (msg == 0x0312 && id == 1)
        {
            handled = true;
            if (!dialog) { if (IsVisible) Dismiss(); else Display(Target.Active() ?? previous, fromShortcut: true); }
        }
        else if (msg == 0x0312 && id == 2 && escapeRegistered)
        {
            handled = true;
            if (!dialog && IsVisible) Dismiss();
        }
        return 0;
    }

    // WPF's cancel button handles Esc in the foreground. Reserve Esc only while
    // a pinned panel is behind another active window, and never during dialogs.
    private void BackgroundEscape(bool enable)
    {
        if (!watch.IsEnabled || enable == escapeRegistered) return;
        var hwnd = new WindowInteropHelper(this).Handle;
        if (enable)
        {
            escapeRegistered = RegisterHotKey(hwnd, 2, 0x4000, 0x1B);
            if (!escapeRegistered)
                Status.Text = T("Esc is in use. Click × to close.", "Esc đang bận. Nhấp × để đóng.");
        }
        else
        {
            UnregisterHotKey(hwnd, 2);
            escapeRegistered = false;
        }
    }

    internal void CheckRelease(bool control, bool alt)
    {
        if (releaseWatch.IsEnabled && (!control || !alt)) Dismiss();
    }

    private void Exit()
    {
        if (dialog) return;
        exiting = true;
        BackgroundEscape(false);
        if (registered) UnregisterHotKey(new WindowInteropHelper(this).Handle, 1);
        Application.Current.Shutdown();
    }

    private void Dismiss()
    {
        ++revision;
        releaseWatch.Stop();
        BackgroundEscape(false);
        Topmost = false;
        Hide();
        updating = true;
        Filter.Clear();
        updating = false;
        Board.ItemsSource = null;
        scanned.Clear();
        visible.Clear();
    }

    private void Localize()
    {
        Surface.Apply(this, store.Settings);
        var size = store.Settings.FontSize;
        Resources["LabelSize"] = (double)size;
        Resources["SectionSize"] = size + 2.0;
        Resources["KeySize"] = size - 1.5;
        Resources["TwoLines"] = size * 2.85;
        Resources["RowHeight"] = size + 16.0;
        Resources["Zebra"] = store.Settings.Zebra ? Resources["Stripe"] : Brushes.Transparent;
        trayMenu.Items.Clear();
        trayMenu.Items.Add(T("Show shortcuts", "Hiện phím tắt") + "    Ctrl+Alt+Space", null, (_, _) => Display(previous));
        trayMenu.Items.Add(T("Settings", "Cài đặt"), null, (_, _) => Preferences());
        trayMenu.Items.Add(T("About Us", "Giới thiệu"), null, (_, _) => Preferences(showAbout: true));
        trayMenu.Items.Add(T("Exit", "Thoát"), null, (_, _) => Exit());
        AutomationProperties.SetName(Filter, T("Find command or shortcut", "Tìm lệnh hoặc phím tắt"));
        Clear.ToolTip = T("Clear search", "Xóa tìm kiếm");
        PhotoshopMenu.ToolTip = T("Photoshop shortcuts", "Phím Photoshop");
        Settings.ToolTip = T("Settings", "Cài đặt");
        Refresh.ToolTip = T("Scan again", "Quét lại");
        Share.ToolTip = T("Export Markdown", "Xuất Markdown");
        CloseLabel.Text = T("to close", "để đóng");
        DismissButton.ToolTip = T("Close", "Đóng");
        UpdatePin();
    }

    private void UpdatePin()
    {
        CloseKey.Text = releaseWatch.IsEnabled ? T("Ctrl or Alt", "Ctrl hoặc Alt") : "Esc";
        CloseLabel.Text = releaseWatch.IsEnabled ? T("Release to close", "Thả để đóng") : T("to close", "để đóng");
        Pin.ToolTip = Topmost ? T("Unpin", "Bỏ ghim") : T("Pin", "Ghim");
        Pin.Foreground = (Brush)Resources[Topmost ? "Tone" : "Ink"];
        Pin.Background = Topmost ? (Brush)Resources["Hover"] : Brushes.Transparent;
    }

    private void PositionPanel()
    {
        var pointer = Forms.Cursor.Position;
        var area = Forms.Screen.FromPoint(pointer).WorkingArea;
        var monitor = MonitorFromPoint(pointer, 2);
        double scale = GetDpiForMonitor(monitor, 0, out var dpi, out _) == 0 && dpi > 0 ? dpi / 96d : 1;
        int count = store.Settings.Columns == 0 ? 3 : store.Settings.Columns;
        double desired = Math.Max(740, count * (store.Settings.FontSize * 26 + 12) + 60);
        Width = Math.Min(desired, area.Width / scale - 8);
        Height = Math.Min(1000, area.Height / scale * .88 + 20);
        int width = (int)Math.Round(Width * scale), height = (int)Math.Round(Height * scale);
        SetWindowPos(new WindowInteropHelper(this).EnsureHandle(), 0,
            area.Left + (area.Width - width) / 2, area.Top + (area.Height - height) / 2,
            width, height, 0x14); // SWP_NOACTIVATE | SWP_NOZORDER
    }

    internal async void Display(Target? requested, bool fromShortcut = false)
    {
        if (dialog || exiting) return;
        if (requested is { Alive: false }) requested = null;
        if (requested != null && store.Settings.Ignored.Contains(requested.App)) { Dismiss(); return; }
        int request = ++revision;
        if (!IsVisible || requested?.App != target?.App) folded.Clear();
        target = requested;
        scanned = [];
        scanning = requested != null;
        if (!IsVisible)
        {
            bool hold = fromShortcut && store.Settings.CloseOnRelease;
            Topmost = !hold;
            if (hold) releaseWatch.Start();
            Localize();
            PositionPanel();
        }
        Render();
        if (!IsVisible)
        {
            Show();
            Activate();
            Board.Focus();
            if (Topmost && !IsActive) BackgroundEscape(true);
        }
        if (requested == null) return;
        var detected = await Scanner.Read(requested);
        if (request != revision || exiting || !IsVisible) return;
        if (!requested.Alive) { Dismiss(); return; }
        scanned = detected;
        scanning = false;
        Render();
    }

    private void Render()
    {
        visible = Catalog.Combine(AppName, scanned, store, summaries.GetValueOrDefault(AppName));
        HeadingText.Text = Photoshop.Matches(AppName) ? "Adobe Photoshop" : AppName switch
        {
            "msedge" => "Microsoft Edge", "chrome" => "Google Chrome", "explorer" => "File Explorer",
            "code" => "Visual Studio Code", "winword" => "Microsoft Word", "firefox" => "Firefox",
            _ => AppName.Length > 0 ? char.ToUpperInvariant(AppName[0]) + AppName[1..] : "KeyLens"
        };
        HeadingText.ToolTip = AppName;
        PhotoshopMenu.Visibility = Photoshop.Matches(AppName) ? Visibility.Visible : Visibility.Collapsed;
        SearchBox.Width = Math.Clamp(Width - 560, 135, 245);
        Placeholder.Text = SearchBox.Width < 223 ? T("Search", "Tìm kiếm") : AutomationProperties.GetName(Filter);
        SearchBox.Visibility = Width < 640 ? Visibility.Collapsed : Visibility.Visible;
        int count = visible.Count(e => e.Origin == Source.Menu);
        status = store.Unreadable ? T("Check your JSON files in Settings.", "Kiểm tra tệp JSON trong Cài đặt.") :
            scanning ? T("Reading menus…", "Đang quét menu…") :
            summaries.ContainsKey(AppName) ? T($"{count} from menus   ·   Photoshop file in use this session",
                                              $"{count} phím từ menu   ·   Đang dùng bảng phím Photoshop trong phiên này") :
            T($"{count} from menus   ·   {visible.Count(e => e.Origin == Source.Default)} defaults   ·   Right-click to bookmark or hide",
              $"{count} phím từ menu   ·   {visible.Count(e => e.Origin == Source.Default)} phím mặc định   ·   Nhấp chuột phải để đánh dấu hoặc ẩn");
        Refresh.IsEnabled = !scanning;
        FilterBoard();
    }

    internal void ShowSample()
    {
        target = new Target(0, 0, "photoshop");
        Localize();
        Render();
    }

    private void FilterBoard()
    {
        var query = Filter.Text.Trim();
        var plain = query.Replace(" ", "");
        var items = new List<CommandRow>();
        foreach (var item in visible)
        {
            string label = Label(item);
            if (query.Length != 0 && !ShortcutBoard.Match(label, query) && !ShortcutBoard.Match(item.Title, query) &&
                !ShortcutBoard.Match(store.Translate(item.Group), query) && !ShortcutBoard.Match(item.Keys.Replace(" ", ""), plain))
                continue;
            items.Add(new CommandRow(item, label, Origin(item), false, store.Settings.Stars.Contains(item.Id(AppName))));
        }
        bool searching = query.Length != 0;
        int columns = ShortcutBoard.Columns(Width - 30, store.Settings);
        Resources["CapLimit"] = Math.Min(165, ((Width - 64) / columns) * .46);
        Board.ItemsSource = ShortcutBoard.Arrange(items, columns, searching ? searchFolded : folded, store.Translate);
        Placeholder.Visibility = Filter.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        Clear.Visibility = Filter.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        Empty.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyLabel.Text = searching ? T("No matches", "Không tìm thấy kết quả") : T("No visible shortcuts", "Không có phím tắt hiển thị");
        EmptyAction.Content = searching ? Clear.ToolTip : Settings.ToolTip;
        CountText.Text = "KeyLens   ·   " + (searching ? $"{items.Count}/{visible.Count}" : visible.Count.ToString()) + T(" shortcuts", " phím tắt");
        Status.Text = status;
        Share.IsEnabled = visible.Count > 0 && !scanning;
    }

    private readonly HashSet<string> searchFolded = [];
    private void FilterChanged(object sender, TextChangedEventArgs e)
    {
        if (updating || !IsInitialized) return;
        searchFolded.Clear();
        FilterBoard();
        if (Board.Items.Count > 0) Board.ScrollIntoView(Board.Items[0]);
    }

    private void ToggleGroup(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).DataContext is not Heading heading) return;
        var set = string.IsNullOrWhiteSpace(Filter.Text) ? folded : searchFolded;
        if (!set.Remove(heading.Group)) set.Add(heading.Group);
        FilterBoard();
    }

    private void RowEnter(object sender, MouseEventArgs e)
    {
        if (((Border)sender).DataContext is CommandRow row)
            Status.Text = row.Origin + "   ·   " + row.Item.Title + "   ·   " + row.Item.Keys;
    }
    private void RowLeave(object sender, MouseEventArgs e) => Status.Text = status;
    private void RowDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2 && ((Border)sender).DataContext is CommandRow row) Execute(row.Item);
    }

    private void Menu(FrameworkElement anchor, params (string label, Action action)[] actions)
    {
        var menu = new ContextMenu { PlacementTarget = anchor, Placement = PlacementMode.MousePoint };
        foreach (var (label, action) in actions)
        {
            var option = new MenuItem { Header = label };
            option.Click += (_, _) => action();
            menu.Items.Add(option);
        }
        menu.IsOpen = true;
    }

    private void RowMenu(object sender, MouseButtonEventArgs e)
    {
        if (((Border)sender).DataContext is not CommandRow row) return;
        e.Handled = true;
        Menu((Border)sender, (row.Marked ? T("Remove bookmark", "Bỏ đánh dấu") : T("Bookmark", "Đánh dấu"), () => Change(row.Item, false)),
            (T("Hide shortcut", "Ẩn phím tắt"), () => Change(row.Item, true)));
    }

    private void ChooseSummary(object sender, RoutedEventArgs e) =>
        Menu(PhotoshopMenu, (T("Open summary (.html)…", "Mở bảng phím (.html)…"), OpenSummary),
            (T("Use defaults", "Dùng phím mặc định"), () => { summaries.Remove(AppName); Render(); }));

    private void Change(Entry row, bool hide)
    {
        var id = row.Id(AppName);
        if (hide) store.Settings.Hidden.Add(id);
        else if (!store.Settings.Stars.Remove(id)) store.Settings.Stars.Add(id);
        try { store.SaveOptions(); } catch { Status.Text = T("Reload settings first.", "Hãy tải lại cài đặt."); return; }
        Render();
    }

    private async void Execute(Entry row)
    {
        if (row.Run is not { } run || target is not { } source) return;
        Dismiss();
        try
        {
            if (!source.Restore()) throw new InvalidOperationException();
            await Task.Run(run);
        }
        catch { if (!exiting) tray.ShowBalloonTip(3000, "KeyLens", T("Command unavailable. Scan again.", "Lệnh không khả dụng. Hãy quét lại."), Forms.ToolTipIcon.Warning); }
    }

    private void Preferences(bool showAbout = false)
    {
        if (settingsDialog is { } open)
        {
            if (showAbout) open.ShowAbout();
            open.Activate();
            return;
        }
        if (dialog) return;
        BackgroundEscape(false);
        dialog = true;
        try
        {
            var editor = new SettingsDialog(store, target?.App ?? previous?.App ?? "");
            settingsDialog = editor;
            if (showAbout) editor.ShowAbout();
            if (IsVisible) editor.Owner = this;
            editor.ShowDialog();
            Localize();
            if (IsVisible && store.Settings.Ignored.Contains(AppName)) Dismiss();
            else if (IsVisible) { PositionPanel(); Render(); }
        }
        finally { settingsDialog = null; EndDialog(); }
    }

    private void EndDialog()
    {
        dialog = false;
        if (IsVisible && Topmost && !IsActive) BackgroundEscape(true);
    }

    private void DragHeader(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }
    private void ClearFilter(object sender, RoutedEventArgs e) { Filter.Clear(); Filter.Focus(); }
    private void ResetView(object sender, RoutedEventArgs e) { if (Filter.Text.Length > 0) ClearFilter(sender, e); else Preferences(); }
    private void Rescan(object sender, RoutedEventArgs e) => Display(target);
    private void SaveMarkdown(object sender, RoutedEventArgs e) => Export();
    private void EditSettings(object sender, RoutedEventArgs e) => Preferences();
    private void TogglePin(object sender, RoutedEventArgs e)
    {
        releaseWatch.Stop();
        Topmost = !Topmost;
        BackgroundEscape(Topmost && !IsActive);
        UpdatePin();
    }
    private void ClosePanel(object sender, RoutedEventArgs e) => Dismiss();

    private void OpenSummary()
    {
        BackgroundEscape(false);
        dialog = true;
        try
        {
            var panel = new OpenFileDialog
            {
                Title = "Photoshop → Edit → Keyboard Shortcuts → Summarize",
                Filter = "Photoshop (*.html, *.htm)|*.html;*.htm"
            };
            if (panel.ShowDialog(this) != true) return;
            summaries[AppName] = PhotoshopSummary.Load(panel.FileName);
            Render();
        }
        catch
        {
            MessageBox.Show(this, T("Choose a local HTML table exported with Photoshop → Edit → Keyboard Shortcuts → Summarize.",
                "Hãy chọn bảng HTML trên máy được xuất từ Photoshop → Edit → Keyboard Shortcuts → Summarize."), "KeyLens");
        }
        finally { EndDialog(); }
    }

    private static string Escape(string text) => text.Replace("\\", "\\\\").Replace("|", "\\|").Replace("\n", " ").Replace("\r", " ").Replace("<", "&lt;").Replace(">", "&gt;").Replace("[", "\\[");
    private void Export()
    {
        BackgroundEscape(false);
        dialog = true;
        try
        {
            var panel = new SaveFileDialog { Filter = "Markdown (*.md)|*.md", FileName = "KeyLens-" + AppName + ".md" };
            if (panel.ShowDialog(this) != true) return;
            Library.RequireLocal(panel.FileName);
            var lines = new List<string> { "# " + Escape(AppName), "", T("| Group | Command | Shortcut | Source / action |", "| Nhóm | Lệnh | Phím tắt | Nguồn / thao tác |"), "| --- | --- | --- | --- |" };
            lines.AddRange(visible.Select(e => $"| {Escape(store.Translate(e.Group))} | {Escape(Label(e))} | {Escape(e.Keys)} | {Origin(e)} |"));
            File.WriteAllLines(panel.FileName, lines, Encoding.UTF8);
        }
        catch { MessageBox.Show(T("Choose a writable local folder.", "Hãy chọn thư mục cục bộ có thể ghi.")); }
        finally { EndDialog(); }
    }
}
