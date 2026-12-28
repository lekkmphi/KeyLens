using KeyLens.Windows;

static void Expect(bool assertion, string message)
{
    if (!assertion) throw new Exception(message);
}
Expect(ShortcutFormatter.Format("Control+Shift+N") == "Ctrl+Shift+N", "modifier formatting");
Expect(ShortcutFormatter.Format(" Control + N ") == "Ctrl+N", "whitespace formatting");
var shortcut = new CustomShortcut("notepad", "New", "Ctrl+N");
Expect(ShortcutStore.Validate([shortcut, shortcut]).Count == 1, "duplicate removal");
var markdown = ShortcutFormatter.Markdown("App | Editor", [new Shortcut("1", "File", "New|File", "Ctrl+N", true, false)], false);
Expect(markdown.Contains("App \\| Editor") && markdown.Contains("New\\|File"), "markdown escaping");
var failed = false;
try { ShortcutStore.Validate([new CustomShortcut("app", "bad\nname", "Ctrl+X")]); }
catch (InvalidDataException) { failed = true; }
Expect(failed, "invalid controls are rejected");
Console.WriteLine("All KeyLens Windows pure-function checks passed.");
