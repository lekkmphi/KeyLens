using System.Drawing;

namespace KeyLens.Windows;

internal sealed class SettingsForm : Form
{
    private readonly ShortcutStore _store;
    private readonly Action _refresh;
    private readonly ListBox _customList = new() { Dock = DockStyle.Fill };
    private readonly ListBox _hiddenList = new() { Dock = DockStyle.Fill };
    private readonly ListBox _ignoredList = new() { Dock = DockStyle.Fill };
    private readonly TextBox _process = new() { PlaceholderText = "Process name (e.g. notepad)" };
    private readonly TextBox _title = new() { PlaceholderText = "Shortcut description" };
    private readonly TextBox _keys = new() { PlaceholderText = "Ctrl+N" };
    public SettingsForm(ShortcutStore store, Action refresh)
    {
        _store = store;
        _refresh = refresh;
        Text = "KeyLens Settings";
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(650, 550);
        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(General());
        tabs.TabPages.Add(Custom());
        tabs.TabPages.Add(Hidden());
        tabs.TabPages.Add(Ignored());
        Controls.Add(tabs);
        UpdateLists();
    }
    private TabPage General()
    {
        var page = new TabPage("General");
        var layout = Stack();
        var vi = new CheckBox { Text = "Tiếng Việt (giao diện cơ bản)", Checked = _store.Settings.Vietnamese, AutoSize = true };
        vi.CheckedChanged += (_, _) => { _store.Settings.Vietnamese = vi.Checked; Save(); };
        var mode = new CheckBox { Text = "Double-tap Ctrl to show shortcuts (uncheck to hold Ctrl)", Checked = _store.Settings.DoubleCtrl, AutoSize = true };
        mode.CheckedChanged += (_, _) => { _store.Settings.DoubleCtrl = mode.Checked; Save(); };
        var seconds = new NumericUpDown { DecimalPlaces = 1, Increment = .5m, Minimum = 1, Maximum = 2, Value = (decimal)_store.Settings.HoldSeconds, Width = 95 };
        seconds.ValueChanged += (_, _) => { _store.Settings.HoldSeconds = (double)seconds.Value; Save(); };
        var columns = new NumericUpDown { Minimum = 1, Maximum = 5, Value = _store.Settings.Columns, Width = 95 };
        columns.ValueChanged += (_, _) => { _store.Settings.Columns = (int)columns.Value; Save(); };
        layout.Controls.Add(vi);
        layout.Controls.Add(mode);
        layout.Controls.Add(new Label { AutoSize = true, Text = "Hold duration (seconds):" });
        layout.Controls.Add(seconds);
        layout.Controls.Add(new Label { AutoSize = true, Text = "Columns (adaptive, maximum 3 on compact overlay):" });
        layout.Controls.Add(columns);
        layout.Controls.Add(new Label { AutoSize = true, Text = "Ctrl is used instead of macOS Command. Windows key is reserved by the OS.\nOnly classic UI Automation menus are scanned. No keystroke text is recorded." });
        page.Controls.Add(layout);
        return page;
    }
    private TabPage Custom()
    {
        var page = new TabPage("Custom shortcuts");
        var outer = new TableLayoutPanel { Dock = DockStyle.Fill, RowCount = 3, ColumnCount = 1, Padding = new Padding(10) };
        outer.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
        outer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        outer.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        var inputs = new FlowLayoutPanel { Dock = DockStyle.Fill };
        foreach (var input in new[] { _process, _title, _keys }) { input.Width = 180; inputs.Controls.Add(input); }
        var add = new Button { Text = "Add", Width = 72 };
        add.Click += (_, _) => Try(() => _store.Add(_process.Text, _title.Text, _keys.Text));
        inputs.Controls.Add(add);
        var tools = new FlowLayoutPanel { Dock = DockStyle.Fill };
        var remove = new Button { Text = "Remove selected", AutoSize = true };
        remove.Click += (_, _) => { if (_customList.SelectedItem is CustomShortcut item) Try(() => _store.Remove(item)); };
        var import = new Button { Text = "Import JSON", AutoSize = true };
        import.Click += (_, _) => { using var dialog = new OpenFileDialog { Filter = "JSON (*.json)|*.json" }; if (dialog.ShowDialog(this) == DialogResult.OK) Try(() => { var count = _store.Import(dialog.FileName); MessageBox.Show($"Imported {count} shortcuts."); }); };
        var reload = new Button { Text = "Reload", AutoSize = true };
        reload.Click += (_, _) => { _store.Reload(); UpdateLists(); if (_store.LoadFailed) MessageBox.Show("Could not load the library. Fix the file and reload."); };
        var folder = new Button { Text = "Show folder", AutoSize = true };
        folder.Click += (_, _) => { Directory.CreateDirectory(ShortcutStore.DirectoryPath); System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo { FileName = ShortcutStore.DirectoryPath, UseShellExecute = true }); };
        tools.Controls.AddRange([remove, import, reload, folder]);
        outer.Controls.Add(inputs, 0, 0);
        outer.Controls.Add(_customList, 0, 1);
        outer.Controls.Add(tools, 0, 2);
        _customList.Format += (_, e) => { if (e.ListItem is CustomShortcut item) e.Value = $"{item.BundleID} • {item.Title} • {item.Keys}"; };
        page.Controls.Add(outer);
        return page;
    }
    private TabPage Hidden()
    {
        var page = new TabPage("Hidden");
        var restore = new Button { Text = "Restore selected", Dock = DockStyle.Bottom, Height = 42 };
        restore.Click += (_, _) => { if (_hiddenList.SelectedItem is HiddenShortcut item) Try(() => _store.Restore(item)); };
        _hiddenList.Format += (_, e) => { if (e.ListItem is HiddenShortcut item) e.Value = $"{item.BundleID} • {item.Title} • {item.Keys}"; };
        page.Controls.Add(_hiddenList);
        page.Controls.Add(restore);
        return page;
    }
    private TabPage Ignored()
    {
        var page = new TabPage("Ignored apps");
        var row = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52 };
        var field = new TextBox { Width = 340, PlaceholderText = "Process name (e.g. chrome)" };
        var add = new Button { Text = "Ignore" };
        add.Click += (_, _) => { var v = field.Text.Trim().ToLowerInvariant(); if (v.Length > 0 && !_store.Settings.Ignored.Contains(v)) { _store.Settings.Ignored.Add(v); Save(); UpdateLists(); } };
        var remove = new Button { Text = "Remove" };
        remove.Click += (_, _) => { if (_ignoredList.SelectedItem is string item) { _store.Settings.Ignored.Remove(item); Save(); UpdateLists(); } };
        row.Controls.AddRange([field, add, remove]);
        page.Controls.Add(_ignoredList);
        page.Controls.Add(row);
        return page;
    }
    private static FlowLayoutPanel Stack() => new() { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(20), AutoScroll = true };
    private void Save() { _store.SaveSettings(); _refresh(); }
    private void UpdateLists()
    {
        _customList.DataSource = null;
        _customList.DataSource = _store.Custom.ToList();
        _hiddenList.DataSource = null;
        _hiddenList.DataSource = _store.Settings.Hidden.ToList();
        _ignoredList.DataSource = null;
        _ignoredList.DataSource = _store.Settings.Ignored.ToList();
        _refresh();
    }
    private void Try(Action operation)
    {
        try { operation(); UpdateLists(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "KeyLens", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
