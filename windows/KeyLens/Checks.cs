using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Windows.Media.Imaging;
using System.Windows.Media;

namespace KeyLens;

internal static class Checks
{
    public static int Run()
    {
        var folder = Directory.CreateTempSubdirectory("KeyLensChecks").FullName;
        try
        {
            var library = new Library(folder);
            if (library.Unreadable || library.Translate("New Tab") != "Mở thẻ mới") return 11;
            if (library.Translate("Find › Find Next") != "Tìm › Tìm tiếp") return 12;
            library.Settings.Vietnamese = false;
            if (library.Translate("File") != "File") return 13;
            var browser = Catalog.Combine("chrome", [], library);
            if (!browser.Any(e => e.Keys == "Ctrl+T" && e.Run == null)) return 14;
            var first = browser[0].Id("chrome");
            library.Settings.Hidden.Add(first);
            library.SaveOptions();
            if (!library.Reload() || Catalog.Combine("chrome", [], library).Any(e => e.Id("chrome") == first)) return 15;
            var source = Path.Combine(folder, "input.json");
            File.WriteAllText(source, """[{"bundleID":"test","title":"Note","keys":"Alt+1","note":{"n":42}}]""");
            if (library.Merge(source) != 1 || library.Merge(source) != 0) return 16;
            if (!library.Reload() || library.Custom.Single().Extra?["note"].GetProperty("n").GetInt32() != 42) return 17;
            var path = Path.Combine(folder, "shortcuts.json");
            File.AppendAllText(path, " ");
            try { library.Replace([]); return 18; } catch (IOException) { }
            if (!library.Reload() || library.Custom.Count != 1) return 19;
            int photoshop = CheckPhotoshop(library, folder);
            if (photoshop != 0) return photoshop;
            int menu = CheckMenu();
            if (menu != 0) return menu;
            int ui = CheckWindows(library);
            if (ui != 0) return ui;
            _ = System.Windows.Automation.AutomationElement.AcceleratorKeyProperty;
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            if (Environment.GetEnvironmentVariable("KEYLENS_RENDER_TEST") == "1")
                File.WriteAllText("check-error.txt", ex.ToString());
            return 21;
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    private static int CheckWindows(Library library)
    {
        string legal = SettingsDialog.LicenseText();
        if (!legal.Contains("Copyright (C) 2026 Lekimphi") || !legal.Contains("GPL-3.0-only") ||
            !legal.Contains("Version 3, 29 June 2007") || !legal.Contains("END OF TERMS AND CONDITIONS")) return 67;
        if (!ShortcutBoard.Caps("Ctrl++").SequenceEqual(new[] { "Ctrl", "+" }) ||
            ShortcutBoard.Columns(650, library.Settings) != 1 ||
            ShortcutBoard.Columns(1150, library.Settings) != 3) return 50;
        var sample = Photoshop.Defaults.Select(e => new CommandRow(e, e.Title, "", false, e.Keys == "Ctrl+T"));
        var groups = ShortcutBoard.Arrange(sample, 3, ["File"], library.Translate);
        if (groups[0][0] is not Heading { Group: "Bookmarked" } ||
            groups.SelectMany(g => g).OfType<CommandRow>().Any(r => r.Item.Group == "File")) return 51;
        library.Settings.FollowSystem = false;
        var panel = new PanelWindow(library);
        panel.ShowSample();
        panel.Show();
        panel.UpdateLayout();
        if (panel.Board.Items.Count < 20 || !panel.CountText.Text.Contains("118") || Surface.Logo.PixelWidth != 256) return 52;
        Capture(panel, "light");
        panel.Filter.Text = "bien doi tu do";
        if (!panel.CountText.Text.Contains("1/118")) return 53;
        panel.Filter.Text = "Ctrl+J";
        if (!panel.CountText.Text.Contains("1/118")) return 54;
        panel.Filter.Text = "no such command";
        if (panel.Board.Items.Count != 0) return 55;
        panel.Filter.Clear();
        library.Settings.Dark = true;
        panel.ShowSample();
        Capture(panel, "dark");
        library.Settings.Vietnamese = false;
        library.Settings.FontSize = 17;
        panel.Width = 780;
        panel.ShowSample();
        Capture(panel, "compact");
        void Click(System.Windows.Controls.Button button) =>
            button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        Click(panel.DismissButton);
        if (panel.IsVisible) return 56;
        if (library.Settings.CloseOnRelease) return 61;
        panel.Display(null, fromShortcut: true);
        panel.UpdateLayout();
        if (panel.Board.Items.Count < 10 || panel.ActualHeight < 200) return 57;
        panel.CheckRelease(false, false);
        if (!panel.IsVisible || !panel.Topmost) return 62;
        Click(panel.DismissButton);
        library.Settings.CloseOnRelease = true;
        panel.Display(null, fromShortcut: true);
        panel.CheckRelease(true, true);
        if (!panel.IsVisible || panel.Topmost) return 63;
        panel.CheckRelease(false, true);
        if (panel.IsVisible) return 64;
        panel.Display(null, fromShortcut: true);
        panel.CheckRelease(true, false);
        if (panel.IsVisible) return 65;
        panel.Display(null, fromShortcut: true);
        Click(panel.Pin);
        panel.CheckRelease(false, false);
        if (!panel.Topmost || !panel.IsVisible) return 58;
        panel.Filter.Text = "Ctrl";
        Click(panel.DismissButton);
        if (panel.Topmost || panel.Filter.Text != "") return 59;
        panel.Display(null);
        panel.CheckRelease(false, false);
        if (!panel.Topmost || !panel.IsVisible) return 66;
        Click(panel.DismissButton);
        panel.Close();
        library.Settings.CloseOnRelease = false;
        var english = new SettingsDialog(library, "");
        english.ShowAbout();
        english.Show();
        if (english.PageTitle.Text != "About Us" || !english.AboutPage.IsVisible ||
            english.AuthorLabel.Text != "Author" || english.LicenseLabel.Text != "License") return 68;
        Capture(english, "about-en-dark");
        english.Close();
        library.Settings.Vietnamese = true;
        library.Settings.FontSize = 14;
        library.Settings.Dark = false;
        var editor = new SettingsDialog(library, "photoshop");
        editor.Show();
        Capture(editor, "settings");
        editor.Nav.SelectedIndex = 1;
        Capture(editor, "personal");
        editor.ShowAbout();
        if (editor.PageTitle.Text != "Giới thiệu" || !editor.AboutPage.IsVisible || editor.CustomPage.IsVisible ||
            editor.AuthorName.Text != "Lekimphi" || editor.AuthorLabel.Text != "Tác giả" ||
            editor.AboutVersion.Text != "Phiên bản " + typeof(Checks).Assembly.GetName().Version?.ToString(3) ||
            SettingsDialog.Repository != "https://github.com/lekkmphi/KeyLens" ||
            "https://" + editor.RepositoryAddress.Text != SettingsDialog.Repository) return 69;
        Capture(editor, "about");
        editor.Nav.SelectedIndex = 0;
        if (!editor.General.IsVisible || editor.AboutPage.IsVisible) return 70;
        editor.Theme.SelectedIndex = 2;
        editor.Columns.SelectedIndex = 2;
        editor.DismissChoice.SelectedIndex = 1;
        Click(editor.Apply);
        if (!library.Reload() || !library.Settings.CloseOnRelease || !library.Settings.Dark || library.Settings.Columns != 2 ||
            library.Custom.Single().Extra?["note"].GetProperty("n").GetInt32() != 42) return 60;
        return 0;
    }

    private static void Capture(System.Windows.Window window, string name)
    {
        if (Environment.GetEnvironmentVariable("KEYLENS_RENDER_TEST") != "1") return;
        window.UpdateLayout();
        var image = new RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        image.Render(window);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        Directory.CreateDirectory("ui-tests");
        using var output = File.Create(Path.Combine("ui-tests", name + ".png"));
        encoder.Save(output);
    }

    private static int CheckPhotoshop(Library library, string folder)
    {
        var rows = Catalog.Combine("photoshop", [], library);
        if (Photoshop.Defaults.Length < 100 || rows.Count != Photoshop.Defaults.Length + 13 ||
            rows.DistinctBy(e => ShortcutText.Chord(e.Keys)).Count() != rows.Count ||
            !rows.Any(e => e.Title == "Free Transform" && e.Keys == "Ctrl+T") ||
            !rows.Any(e => e.Title == "Brush Tool" && e.Keys == "B") ||
            rows.Any(e => e.Run != null) || rows[0].Group == "Windows shortcuts") return 30;
        if (Catalog.Combine("photoshophelper", [], library).Any(e => e.Keys == "Ctrl+T") ||
            !Catalog.Combine("Photoshop (Beta)", [], library).Any(e => e.Keys == "Ctrl+J")) return 31;
        library.Settings.Vietnamese = true;
        if (library.Translate("Free Transform") != "Biến đổi tự do" ||
            rows.Any(e => library.Translate(e.Title) == e.Title || library.Translate(e.Group) == e.Group)) return 32;
        var brush = rows.Single(e => e.Keys == "B");
        library.Settings.Hidden.Add(brush.Id("photoshop"));
        if (Catalog.Combine("photoshop", [], library).Any(e => e.Keys == "B")) return 33;
        library.Settings.Hidden.Remove(brush.Id("photoshop"));
        var custom = new CustomEntry("photoshop", "Cọ riêng", "B");
        library.Custom.Add(custom);
        Entry[] scanned = [
            new("Edit", "Free Transform...", "Ctrl + F7", () => { }, Source.Menu),
            new("Edit", "Free Transform", "Ctrl+F7", Origin: Source.Menu),
            new("Layer", "Different command", "Shift + Control + N", Origin: Source.Menu)
        ];
        var mixed = Catalog.Combine("photoshop", scanned, library);
        if (mixed.Any(e => e.Keys is "Ctrl+T" or "Ctrl+Shift+N") ||
            mixed.Single(e => e.Keys == "B").Origin != Source.Custom ||
            mixed.Count(e => e.Origin == Source.Menu) != 2 || mixed.Count(e => e.Run != null) != 1) return 34;
        library.Custom.Remove(custom);

        var summary = Path.Combine(folder, "test.htm");
        File.WriteAllText(summary, """
            <table><tr><td>Command</td><td>Shortcut</td></tr>
            <tr><td>&nbsp;</td><td><b>Free Transform...</b></td><td>Ctrl+F7</td></tr>
            <tr><td>Black &amp; White</td><td>Ctrl+Alt+B</td></tr>
            <tr><td>Brush Tool</td><td>B<br />Shift+B</td></tr>
            <tr><td>Save</td><td>&nbsp;</td></tr></table>
            """);
        var saved = File.ReadAllBytes(Path.Combine(folder, "shortcuts.json"));
        var fileRows = PhotoshopSummary.Load(summary);
        if (fileRows.Count != 4 || fileRows.Any(e => e.Run != null || e.Origin != Source.PhotoshopFile) ||
            !fileRows.Any(e => e.Title == "Black & White")) return 35;
        var replaced = Catalog.Combine("photoshop", scanned, library, fileRows);
        if (replaced.Any(e => e.Keys is "Ctrl+T" or "Ctrl+S") ||
            replaced.Count(e => e.Origin == Source.PhotoshopFile) != 3) return 36;
        File.WriteAllText(summary, "<html><body>no shortcuts</body></html>");
        try { PhotoshopSummary.Load(summary); return 37; } catch (InvalidDataException) { }
        if (!saved.SequenceEqual(File.ReadAllBytes(Path.Combine(folder, "shortcuts.json")))) return 38;
        return 0;
    }

    [DllImport("user32.dll")] private static extern nint CreateMenu();
    [DllImport("user32.dll")] private static extern nint CreatePopupMenu();
    [DllImport("user32.dll")] private static extern bool SetMenu(nint window, nint menu);
    [DllImport("user32.dll")] private static extern bool DestroyMenu(nint menu);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool AppendMenu(nint menu, uint flags, nint id, string text);

    private static int CheckMenu()
    {
        if (ShortcutText.Parse("New...\tCtrl+N") != ("New...", "Ctrl+N") ||
            ShortcutText.Parse("Black & White\tCtrl+M", "Ctrl+U") != ("Black & White", "Ctrl+U") ||
            ShortcutText.Parse("&Edit", native: true) != ("Edit", "")) return 40;
        using var host = new Form();
        var window = host.Handle;
        var menu = CreateMenu();
        try
        {
            const uint popup = 0x10;
            var image = CreatePopupMenu();
            var adjust = CreatePopupMenu();
            var recent = CreatePopupMenu();
            if (!AppendMenu(menu, popup, image, "&Image") ||
                !AppendMenu(image, popup, adjust, "&Adjustments") ||
                !AppendMenu(adjust, 0, 1, "Black && White...\tCtrl+F7") ||
                !AppendMenu(image, popup, recent, "&Open Recent") ||
                !AppendMenu(recent, 0, 2, "Skipped\tCtrl+1") ||
                !AppendMenu(image, 0, 3, "No shortcut") || !SetMenu(window, menu)) return 41;
            var target = new Target(window, Environment.ProcessId, "photoshop");
            var items = NativeMenus.Read(target);
            if (items.Count != 1 || items[0] != new Entry("Image", "Adjustments › Black & White...", "Ctrl+F7", Origin: Source.Menu))
                return 42;
            var task = Scanner.Read(target);
            while (!task.IsCompleted) { Application.DoEvents(); Thread.Sleep(10); }
            if (!task.GetAwaiter().GetResult().Any(e => e.Keys == "Ctrl+F7" && e.Origin == Source.Menu)) return 43;
            return 0;
        }
        finally { SetMenu(window, 0); DestroyMenu(menu); }
    }
}
