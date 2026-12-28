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
            using var panel = new PanelWindow(library);
            using var settings = new SettingsDialog(library, "notepad");
            _ = panel.Handle;
            _ = settings.Handle;
            panel.Display(null);
            Application.DoEvents();
            if (panel.RowCount < 10) return 20;
            _ = System.Windows.Automation.AutomationElement.AcceleratorKeyProperty;
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return 21;
        }
        finally { Directory.Delete(folder, recursive: true); }
    }
}
