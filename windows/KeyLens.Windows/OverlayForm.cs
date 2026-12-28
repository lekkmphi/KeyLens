using System.Drawing;

namespace KeyLens.Windows;

internal sealed class OverlayForm : Form
{
    private readonly ShortcutStore _store;
    private readonly Action _rescan;
    private readonly FlowLayoutPanel _rows;
    private readonly Label _headline;
    private readonly Label _status;
    private readonly Button _pin;
    private bool _pinned;
    private ScanResult? _snapshot;
    private List<MenuEntry> _visible = [];
    public bool Pinned => _pinned;

    public OverlayForm(ShortcutStore store, Action rescan)
    {
        _store = store;
        _rescan = rescan;
        Text = "KeyLens";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        Size = new Size(920, 620);
        MinimumSize = new Size(560, 380);
        KeyPreview = true;
        var header = new TableLayoutPanel { Dock = DockStyle.Top, Height = 52, ColumnCount = 4, Padding = new Padding(10, 8, 10, 0) };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70));
        _headline = new Label { AutoEllipsis = true, Text = "KeyLens", TextAlign = ContentAlignment.MiddleLeft, Dock = DockStyle.Fill, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 13, FontStyle.Bold) };
        _pin = new Button { Text = "Pin", Dock = DockStyle.Fill };
        _pin.Click += (_, _) => { _pinned = !_pinned; _pin.Text = _pinned ? "Unpin" : "Pin"; };
        var refresh = new Button { Text = "Scan again", Dock = DockStyle.Fill };
        refresh.Click += (_, _) => _rescan();
        var close = new Button { Text = "Close", Dock = DockStyle.Fill };
        close.Click += (_, _) => Dismiss();
        header.Controls.Add(_headline, 0, 0);
        header.Controls.Add(_pin, 1, 0);
        header.Controls.Add(refresh, 2, 0);
        header.Controls.Add(close, 3, 0);
        _status = new Label { Dock = DockStyle.Bottom, Height = 30, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(12, 0, 0, 0) };
        _rows = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, WrapContents = true, Padding = new Padding(10) };
        Controls.Add(_rows);
        Controls.Add(_status);
        Controls.Add(header);
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) { Dismiss(); e.Handled = true; } };
        Deactivate += (_, _) => { if (!_pinned) Dismiss(); };
        FormClosing += (_, e) => { if (e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Dismiss(); } };
    }

    public void Dismiss() { _pinned = false; _pin.Text = "Pin"; Hide(); }
    public void Present(ScanResult snapshot)
    {
        _snapshot = snapshot;
        _headline.Text = snapshot.Target.Name;
        _visible = snapshot.Entries.Where(e => !_store.IsHidden(e.Shortcut, snapshot.Target.ProcessName)).ToList();
        foreach (var custom in _store.Custom.Where(x => string.Equals(x.BundleID, snapshot.Target.ProcessName, StringComparison.OrdinalIgnoreCase)))
        {
            var item = new Shortcut(custom.Id, "My Shortcuts", custom.Title, custom.Keys, false, true);
            if (!_store.IsHidden(item, snapshot.Target.ProcessName)) _visible.Add(new MenuEntry(item, null));
        }
        Render();
        var workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(workingArea.Left + (workingArea.Width - Width) / 2, workingArea.Top + (workingArea.Height - Height) / 2);
        Show();
        Activate();
    }
    private void Render()
    {
        _rows.SuspendLayout();
        _rows.Controls.Clear();
        if (_snapshot is null) return;
        var rows = _visible;
        var favorites = rows.Where(e => _store.Bookmarked(e.Shortcut)).ToList();
        var allGroups = new List<(string Group, List<MenuEntry> Entries)>();
        if (favorites.Count > 0) allGroups.Add(("★ " + (_store.Settings.Vietnamese ? "Đã đánh dấu" : "Bookmarked"), favorites));
        allGroups.AddRange(rows.GroupBy(e => e.Shortcut.Group).Select(g => (g.Key, g.ToList())));
        var columns = Math.Clamp(_store.Settings.Columns, 1, 5);
        var width = Math.Max(250, (ClientSize.Width - 40) / Math.Min(columns, 3) - 10);
        foreach (var (groupName, entries) in allGroups)
        {
            var section = new FlowLayoutPanel { Width = width, Height = Math.Min(340, Math.Max(65, entries.Count * 35 + 43)), AutoScroll = true, FlowDirection = FlowDirection.TopDown, WrapContents = false, Margin = new Padding(3) };
            var heading = new Label { Text = groupName, Width = width - 22, Height = 32, Font = new Font(Font, FontStyle.Bold), Padding = new Padding(5, 7, 0, 0) };
            section.Controls.Add(heading);
            foreach (var entry in entries)
            {
                var item = entry.Shortcut;
                var row = new Panel { Width = width - 27, Height = 32, Margin = new Padding(0, 0, 0, 1) };
                var button = new Button { Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat, TextAlign = ContentAlignment.MiddleLeft, Text = item.Title + "     " + item.Keys, Enabled = item.Enabled && entry.Execute is not null, AutoEllipsis = true };
                button.FlatAppearance.BorderSize = 0;
                button.Click += (_, _) =>
                {
                    Dismiss();
                    // The selected application must be in front again before invoking UIA.
                    // Refuse an action if activation did not return to the target process.
                    entry.Execute?.Invoke();
                };
                var menu = new ContextMenuStrip();
                menu.Items.Add(_store.Bookmarked(item) ? "Remove bookmark" : "Bookmark", null, (_, _) => { _store.ToggleBookmark(item); Render(); });
                menu.Items.Add("Hide", null, (_, _) => { _store.Hide(item, _snapshot.Target.ProcessName); _visible.RemoveAll(x => x.Shortcut.Id == item.Id); Render(); });
                row.ContextMenuStrip = menu;
                button.ContextMenuStrip = menu;
                row.Controls.Add(button);
                section.Controls.Add(row);
            }
            _rows.Controls.Add(section);
        }
        _status.Text = (_snapshot.Limited ? "Partial scan. Some menus are unavailable or slow.  " : "") + $"{rows.Count} shortcuts • Right-click to bookmark or hide";
        _rows.ResumeLayout();
    }
    public void Export()
    {
        if (_snapshot is null) return;
        using var dialog = new SaveFileDialog { Filter = "Markdown (*.md)|*.md", FileName = "KeyLens-shortcuts.md" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        File.WriteAllText(dialog.FileName, ShortcutFormatter.Markdown(_snapshot.Target.Name, _visible.Select(x => x.Shortcut), _store.Settings.Vietnamese));
    }
}
