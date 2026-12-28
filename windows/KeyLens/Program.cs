using System.Windows;

namespace KeyLens;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        if (args.Contains("--self-test")) return Checks.Run();
        using var mutex = new Mutex(true, @"Local\KeyLens.Windows.SingleInstance", out bool first);
        if (!first)
        {
            MessageBox.Show("KeyLens đang chạy. Nhấn Ctrl + Alt + Space hoặc mở biểu tượng trên khay hệ thống.\nKeyLens is running. Press Ctrl + Alt + Space or use the tray icon.", "KeyLens");
            return 0;
        }
        var panel = new PanelWindow(new Library());
        panel.Start();
        return app.Run();
    }
}
