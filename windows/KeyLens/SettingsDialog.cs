using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace KeyLens;

internal partial class SettingsDialog : Window
{
    internal const string Repository = "https://github.com/lekkmphi/KeyLens";
    private readonly Library store;
    private string T(string en, string vi) => store.T(en, vi);
    private sealed record Page(string Label, string Glyph, FrameworkElement View);
    private sealed record Hidden(string Id)
    {
        public override string ToString() => Id.Replace("\u001f", "   ·   ");
    }

    public SettingsDialog(Library library, string app)
    {
        store = library;
        InitializeComponent();
        Surface.Apply(this, store.Settings);
        Logo.Source = Surface.Logo;
        var version = typeof(SettingsDialog).Assembly.GetName().Version?.ToString(3);
        AppVersion.Text = "KeyLens  ·  " + version;
        AboutVersion.Text = T("Version ", "Phiên bản ") + version;
        AuthorLabel.Text = T("Author", "Tác giả");
        LicenseLabel.Text = T("License", "Giấy phép");
        RepositoryAddress.Text = Repository["https://".Length..];
        RepositoryLink.ToolTip = T("Open in your browser", "Mở trong trình duyệt");
        AutomationProperties.SetName(RepositoryLink, RepositoryAddress.Text);
        Legal.Content = T("License · GPLv3", "Giấy phép · GPLv3");
        Title = "KeyLens  ·  " + T("Settings", "Cài đặt");
        CloseButton.ToolTip = T("Close", "Đóng");
        Nav.ItemsSource = new Page[] {
            new(T("General", "Cài đặt chung"), "\uE713", General),
            new(T("My shortcuts", "Phím tắt của tôi"), "\uE765", CustomPage),
            new(T("Hidden", "Đã ẩn"), "\uED1A", HiddenPage),
            new(T("Ignored apps", "Ứng dụng bỏ qua"), "\uE711", IgnoredPage),
            new(T("About Us", "Giới thiệu"), "\uE946", AboutPage)
        };
        Nav.SelectedIndex = 0;
        LanguageLabel.Text = T("Language", "Ngôn ngữ");
        ThemeLabel.Text = T("Appearance", "Giao diện");
        FontLabel.Text = T("Font size", "Cỡ chữ");
        ColumnLabel.Text = T("Columns", "Số cột");
        StripeLabel.Text = T("Alternate rows", "Tô màu xen kẽ");
        DismissLabel.Text = T("Close panel", "Đóng bảng");
        DismissChoice.ItemsSource = new[] { T("Press Esc", "Nhấn Esc"), T("Release Ctrl or Alt", "Thả Ctrl hoặc Alt") };
        DismissChoice.ToolTip = T("Applies the next time you use Ctrl + Alt + Space.",
                                   "Áp dụng từ lần tiếp theo bạn nhấn Ctrl + Alt + Space.");
        LanguageChoice.ItemsSource = new[] { "Tiếng Việt", "English" };
        Theme.ItemsSource = new[] { T("System", "Hệ thống"), T("Light", "Sáng"), T("Dark", "Tối") };
        TextSize.ItemsSource = Enumerable.Range(13, 5);
        Columns.ItemsSource = new[] { T("Auto", "Tự động"), "1", "2", "3", "4" };
        Stripes.ItemsSource = new[] { T("On", "Bật"), T("Off", "Tắt") };
        Apply.Content = T("Apply and close", "Áp dụng và đóng");
        ProcessName.Text = Exclude.Text = app;
        AppLabel.Text = T("Process name", "Tên tiến trình");
        Exclude.ToolTip = AppLabel.Text;
        CommandLabel.Text = T("Command", "Tên lệnh");
        ShortcutLabel.Text = T("Shortcut", "Phím tắt");
        Add.Content = T("Add", "Thêm");
        Delete.Content = T("Delete selected", "Xóa mục đã chọn");
        Import.Content = T("Import JSON", "Nhập JSON");
        Reload.Content = T("Reload", "Tải lại");
        Restore.Content = T("Restore", "Hiện lại");
        Ignore.Content = T("Ignore", "Bỏ qua");
        Remove.Content = T("Remove", "Xóa");
        LoadOptions();
        Populate();
    }

    internal void ShowAbout() => Nav.SelectedItem = Nav.Items.Cast<Page>().Single(p => p.View == AboutPage);

    private void OpenRepository(object sender, RoutedEventArgs e)
    {
        try
        {
            using var browser = Process.Start(new ProcessStartInfo(Repository) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(this, T("Could not open the browser.", "Không mở được trình duyệt.") +
                                  "\n" + Repository, "KeyLens");
        }
    }

    internal static string LicenseText()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "KeyLens-Legal");
        return File.ReadAllText(Path.Combine(folder, "NOTICE.txt")) + "\n\n" +
               File.ReadAllText(Path.Combine(folder, "LICENSE.txt"));
    }

    private void ShowLicense(object sender, RoutedEventArgs e)
    {
        try
        {
            var text = new TextBox
            {
                IsReadOnly = true, Text = LicenseText(), TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(16), FontSize = 14
            };
            var viewer = new Window
            {
                Title = "KeyLens · GPL-3.0-only · Lekimphi", Owner = this,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Width = Math.Min(680, SystemParameters.WorkArea.Width),
                Height = Math.Min(540, SystemParameters.WorkArea.Height),
                Content = text, ShowInTaskbar = false
            };
            viewer.ShowDialog();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, T("License files unavailable.", "Không đọc được tệp giấy phép."), "KeyLens");
        }
    }

    private void LoadOptions()
    {
        var s = store.Settings;
        LanguageChoice.SelectedIndex = s.Vietnamese ? 0 : 1;
        Theme.SelectedIndex = s.FollowSystem ? 0 : s.Dark ? 2 : 1;
        TextSize.SelectedIndex = s.FontSize - 13;
        Columns.SelectedIndex = s.Columns;
        Stripes.SelectedIndex = s.Zebra ? 0 : 1;
        DismissChoice.SelectedIndex = s.CloseOnRelease ? 1 : 0;
    }

    private void PageChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Nav.SelectedItem is not Page active) return;
        foreach (Page page in Nav.Items) page.View.Visibility = page == active ? Visibility.Visible : Visibility.Collapsed;
        PageTitle.Text = active.Label;
    }

    private void Populate()
    {
        Custom.ItemsSource = store.Custom.ToList();
        HiddenItems.ItemsSource = store.Settings.Hidden.Select(id => new Hidden(id)).ToList();
        Ignored.ItemsSource = store.Settings.Ignored.Order().ToList();
    }

    private void Guard(Action edit)
    {
        try { edit(); }
        catch
        {
            MessageBox.Show(this, T("Check the data. If the file changed, reload before saving.",
                "Kiểm tra dữ liệu. Nếu tệp đã thay đổi, hãy tải lại trước khi lưu."), "KeyLens");
        }
        if (IsVisible) Populate();
    }

    private void Save(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var s = store.Settings;
        s.Vietnamese = LanguageChoice.SelectedIndex == 0;
        s.FollowSystem = Theme.SelectedIndex == 0;
        s.Dark = Theme.SelectedIndex == 2;
        s.Zebra = Stripes.SelectedIndex == 0;
        s.CloseOnRelease = DismissChoice.SelectedIndex == 1;
        s.Columns = Math.Max(0, Columns.SelectedIndex);
        s.FontSize = 13 + Math.Max(0, TextSize.SelectedIndex);
        store.SaveOptions();
        Close();
    });

    private void AddRow(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var row = new CustomEntry(ProcessName.Text.Trim().ToLowerInvariant(), CommandName.Text.Trim(), Shortcut.Text.Trim());
        if (store.Custom.Any(c => c.AsRow().Id(c.App) == row.AsRow().Id(row.App))) throw new InvalidDataException();
        store.Replace([.. store.Custom, row]);
        CommandName.Clear();
        Shortcut.Clear();
    });

    private void ImportFile(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var file = new OpenFileDialog { Filter = "JSON (*.json)|*.json" };
        if (file.ShowDialog(this) != true) return;
        int count = store.Merge(file.FileName);
        MessageBox.Show(this, T($"Added {count} shortcuts.", $"Đã thêm {count} phím tắt."), "KeyLens");
    });

    private void ReloadFile(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (!store.Reload()) throw new InvalidDataException();
        LoadOptions();
    });

    private void DeleteRow(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (Custom.SelectedIndex < 0) return;
        var next = store.Custom.ToList();
        next.RemoveAt(Custom.SelectedIndex);
        store.Replace(next);
    });

    private void RestoreRow(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (HiddenItems.SelectedItem is not Hidden row) return;
        store.Settings.Hidden.Remove(row.Id);
        store.SaveOptions();
    });

    private void IgnoreApp(object sender, RoutedEventArgs e) => Guard(() =>
    {
        var key = Exclude.Text.Trim().ToLowerInvariant();
        if (key.EndsWith(".exe")) key = key[..^4];
        if (key.Length == 0) throw new InvalidDataException();
        store.Settings.Ignored.Add(key);
        store.SaveOptions();
    });

    private void AllowApp(object sender, RoutedEventArgs e) => Guard(() =>
    {
        if (Ignored.SelectedItem is not string key) return;
        store.Settings.Ignored.Remove(key);
        store.SaveOptions();
    });

    private void Drag(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed) DragMove();
    }
}
