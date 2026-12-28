namespace KeyLens;

internal sealed class SettingsDialog : Form
{
    private readonly Library store;
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly ListBox custom = new() { Dock = DockStyle.Fill };
    private readonly ListBox hidden = new() { Dock = DockStyle.Fill };
    private readonly ListBox ignored = new() { Dock = DockStyle.Fill };
    private string T(string en, string vi) => store.T(en, vi);

    public SettingsDialog(Library library, string app)
    {
        store = library;
        Text = "KeyLens   /   " + T("Settings", "Cài đặt");
        StartPosition = FormStartPosition.CenterScreen;
        Size = new Size(730, 490);
        MinimumSize = new Size(680, 415);
        Font = new Font("Segoe UI", 10);
        Controls.Add(tabs);
        var general = new TabPage(T("General", "Cài đặt chung"));
        var generalFlow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(16) };
        var vi = new CheckBox { Text = "Tiếng Việt", Checked = store.Settings.Vietnamese, AutoSize = true };
        var dark = new CheckBox { Text = T("Dark shortcut list", "Danh sách phím tắt nền tối"), Checked = store.Settings.Dark, AutoSize = true };
        generalFlow.Controls.AddRange([
            new Label { Text = T("Press Ctrl + Alt + Space to show KeyLens.", "Nhấn Ctrl + Alt + Space để hiện KeyLens."), AutoSize = true, Margin = new Padding(3, 10, 3, 24) },
            vi, dark,
            ButtonFor(T("Apply and close", "Áp dụng và đóng"), () =>
            {
                store.Settings.Vietnamese = vi.Checked;
                store.Settings.Dark = dark.Checked;
                store.SaveOptions();
                Close();
            }),
            new Label { Text = T("Settings and shortcuts are saved locally.", "Cài đặt và phím tắt được lưu trên máy."), AutoSize = true }
        ]);
        general.Controls.Add(generalFlow);
        tabs.TabPages.Add(general);

        var process = new TextBox { Text = app, PlaceholderText = "chrome", Width = 126 };
        var title = new TextBox { PlaceholderText = T("Command name", "Tên lệnh"), Width = 202 };
        var keys = new TextBox { PlaceholderText = "Ctrl+L", Width = 128 };
        var inputs = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 47 };
        inputs.Controls.AddRange([process, title, keys, ButtonFor(T("Add", "Thêm"), () =>
        {
            var entry = new CustomEntry(process.Text.Trim().ToLowerInvariant(), title.Text.Trim(), keys.Text.Trim());
            if (store.Custom.Any(c => c.AsRow().Id(c.App) == entry.AsRow().Id(entry.App)))
                throw new InvalidDataException();
            store.Replace([.. store.Custom, entry]);
            title.Clear();
            keys.Clear();
        })]);
        var page = Page(T("My shortcuts", "Phím tắt của tôi"), custom,
            ButtonFor(T("Import JSON", "Nhập JSON"), () =>
            {
                using var dialog = new OpenFileDialog { Filter = "JSON (*.json)|*.json" };
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    var count = store.Merge(dialog.FileName);
                    MessageBox.Show(this, T($"Added {count} shortcuts.", $"Đã thêm {count} phím tắt."), "KeyLens");
                }
            }),
            ButtonFor(T("Reload", "Tải lại"), () => { if (!store.Reload()) throw new InvalidDataException(); }),
            ButtonFor(T("Delete selected", "Xóa mục đã chọn"), () =>
            {
                if (custom.SelectedIndex < 0) return;
                var next = store.Custom.ToList();
                next.RemoveAt(custom.SelectedIndex);
                store.Replace(next);
            }));
        page.Controls.Add(inputs);

        Page(T("Hidden", "Đã ẩn"), hidden, ButtonFor(T("Restore", "Hiện lại"), () =>
        {
            if (hidden.SelectedItem is not Hidden item) return;
            store.Settings.Hidden.Remove(item.Id);
            store.SaveOptions();
        }));
        var exclude = new TextBox { Text = app, Width = 200, PlaceholderText = "notepad" };
        Page(T("Ignored apps", "Ứng dụng bỏ qua"), ignored, exclude,
            ButtonFor(T("Ignore", "Bỏ qua"), () =>
            {
                var key = exclude.Text.Trim().ToLowerInvariant();
                if (key.EndsWith(".exe")) key = key[..^4];
                if (key.Length == 0) return;
                store.Settings.Ignored.Add(key);
                store.SaveOptions();
            }),
            ButtonFor(T("Remove", "Xóa"), () =>
            {
                if (ignored.SelectedItem is not string key) return;
                store.Settings.Ignored.Remove(key);
                store.SaveOptions();
            }));
        Populate();
    }

    private sealed record Hidden(string Id)
    {
        public override string ToString() => Id.Replace("\u001f", "   ·   ");
    }

    private TabPage Page(string label, ListBox list, params Control[] controls)
    {
        var page = new TabPage(label) { Padding = new Padding(12) };
        var bar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(0, 5, 0, 0) };
        bar.Controls.AddRange(controls);
        page.Controls.Add(list);
        page.Controls.Add(bar);
        tabs.TabPages.Add(page);
        return page;
    }

    private void Populate()
    {
        custom.DataSource = store.Custom.ToList();
        hidden.DataSource = store.Settings.Hidden.Select(x => new Hidden(x)).ToList();
        ignored.DataSource = store.Settings.Ignored.Order().ToList();
    }

    private Button ButtonFor(string text, Action execute)
    {
        var button = new Button { Text = text, AutoSize = true };
        button.Click += (_, _) =>
        {
            try { execute(); if (!IsDisposed) Populate(); }
            catch
            {
                MessageBox.Show(this, T("Check your data. If the file changed, reload it before saving.", "Kiểm tra dữ liệu. Nếu tệp đã thay đổi, hãy tải lại trước khi lưu."), "KeyLens");
            }
        };
        return button;
    }
}
