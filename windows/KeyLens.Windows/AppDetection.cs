using System.Diagnostics;
using System.Text;

namespace KeyLens.Windows;

internal static class AppDetection
{
    public static AppTarget? Foreground()
    {
        var window = Native.GetForegroundWindow();
        if (window == IntPtr.Zero) return null;
        Native.GetWindowThreadProcessId(window, out var raw);
        var pid = (int)raw;
        if (pid <= 0 || pid == Environment.ProcessId) return null;
        try
        {
            using var process = Process.GetProcessById(pid);
            var title = new StringBuilder(512);
            Native.GetWindowText(window, title, title.Capacity);
            var processName = process.ProcessName;
            var name = string.IsNullOrWhiteSpace(title.ToString()) ? processName : title.ToString();
            return new AppTarget(pid, name, processName.ToLowerInvariant());
        }
        catch { return null; }
    }
}
