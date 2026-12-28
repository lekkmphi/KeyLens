using System.Drawing;

namespace KeyLens.Windows;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Length == 1 && args[0] == "--smoke-test")
        {
            try
            {
                var store = new ShortcutStore();
                using var overlay = new OverlayForm(store, () => { });
                using var settings = new SettingsForm(store, () => { });
                _ = overlay.Handle;
                _ = settings.Handle;
                _ = System.Windows.Automation.AutomationElement.AcceleratorKeyProperty;
                return 0;
            }
            catch { return 1; }
        }
        using var mutex = new Mutex(true, "Local\\KeyLens.Windows.SingleInstance", out var first);
        if (!first) { MessageBox.Show("KeyLens is already running."); return 0; }
        Application.Run(new TrayApplication());
        return 0;
    }
}

internal sealed class TrayApplication : ApplicationContext
{
    private readonly ShortcutStore _store = new();
    private readonly NotifyIcon _tray;
    private readonly OverlayForm _overlay;
    private readonly ActivationMonitor _activation;
    private SettingsForm? _settings;
    private ScanResult? _last;
    private DateTime _lastRead = DateTime.MinValue;
    private bool _scanning;
    private readonly System.Windows.Forms.Timer _foregroundWatcher;
    private readonly SynchronizationContext _uiContext;
    private int _previousForegroundPid;

    public TrayApplication()
    {
        _uiContext = SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext();
        _overlay = new OverlayForm(_store, () => _ = OpenOverlay(force: true));
        var menu = new ContextMenuStrip();
        menu.Items.Add("Show Shortcuts", null, (_, _) => _ = OpenOverlay(force: false));
        menu.Items.Add("Scan again", null, (_, _) => _ = OpenOverlay(force: true));
        menu.Items.Add("Export Markdown", null, (_, _) => _overlay.Export());
        menu.Items.Add("Settings", null, (_, _) => OpenSettings());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        _tray = new NotifyIcon { Icon = SystemIcons.Information, Text = "KeyLens - offline shortcuts", ContextMenuStrip = menu, Visible = true };
        _tray.DoubleClick += (_, _) => _ = OpenOverlay(force: false);
        _activation = new ActivationMonitor(() =>
        {
            _uiContext.Post(_ => _ = OpenOverlay(false), null);
        }, () => _store.Settings);
        _foregroundWatcher = new System.Windows.Forms.Timer { Interval = 200 };
        _foregroundWatcher.Tick += (_, _) =>
        {
            Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out var rawPid);
            var pid = (int)rawPid;
            if (pid != _previousForegroundPid)
            {
                if (_overlay.Visible && !_overlay.Pinned && pid != Environment.ProcessId) _overlay.Dismiss();
                _previousForegroundPid = pid;
            }
        };
        _foregroundWatcher.Start();
    }
    private async Task OpenOverlay(bool force)
    {
        if (_scanning) return;
        var target = AppDetection.Foreground();
        // The tray icon/overlay can take foreground focus; allow cached snapshot in that case.
        if (target is null && _last is not null) target = _last.Target;
        if (target is null) return;
        if (_store.Settings.Ignored.Contains(target.ProcessName)) return;
        if (!force && _last?.Target.ProcessId == target.ProcessId && DateTime.UtcNow - _lastRead < TimeSpan.FromSeconds(12))
        { _overlay.Present(_last); return; }
        _scanning = true;
        try
        {
            var snapshot = await MenuScanner.ScanAsync(target);
            _last = snapshot;
            _lastRead = DateTime.UtcNow;
            _overlay.Present(snapshot);
        }
        catch (Exception ex) { _tray.ShowBalloonTip(3000, "KeyLens", "Unable to scan this app: " + ex.Message, ToolTipIcon.Warning); }
        finally { _scanning = false; }
    }
    private void OpenSettings()
    {
        if (_settings is null || _settings.IsDisposed) _settings = new SettingsForm(_store, () => { _last = null; });
        _settings.Show(); _settings.Activate();
    }
    protected override void ExitThreadCore()
    {
        _foregroundWatcher.Stop(); _foregroundWatcher.Dispose();
        _activation.Dispose();
        _tray.Visible = false; _tray.Dispose();
        _settings?.Dispose(); _overlay.Dispose();
        base.ExitThreadCore();
    }
}
