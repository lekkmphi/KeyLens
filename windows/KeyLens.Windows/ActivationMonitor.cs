using System.Runtime.InteropServices;

namespace KeyLens.Windows;

/// <summary>
/// A low-level hook sees virtual key codes to recognize Ctrl alone. It never stores,
/// writes or transmits regular keystrokes; all events are immediately forwarded.
/// The low-level hook is kept small to avoid interfering with other software.
/// </summary>
internal sealed class ActivationMonitor : IDisposable
{
    private readonly Native.KeyboardProc _callback;
    private readonly System.Windows.Forms.Timer _clock;
    private readonly Action _activated;
    private readonly Func<Settings> _settings;
    private IntPtr _hook;
    private bool _ctrlDown, _spoiled;
    private long _lastTapMs, _downMs;
    private readonly System.Diagnostics.Stopwatch _uptime = System.Diagnostics.Stopwatch.StartNew();

    public ActivationMonitor(Action activated, Func<Settings> settings)
    {
        _activated = activated;
        _settings = settings;
        _callback = OnKey;
        _hook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _callback, IntPtr.Zero, 0);
        if (_hook == IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        _clock = new System.Windows.Forms.Timer { Interval = 40 };
        _clock.Tick += (_, _) => Tick();
        _clock.Start();
    }
    private IntPtr OnKey(int code, IntPtr wParam, IntPtr lParam)
    {
        if (code < 0) return Native.CallNextHookEx(_hook, code, wParam, lParam);
        var vk = (int)Marshal.PtrToStructure<Native.KbdLlHookStruct>(lParam).VkCode;
        var action = (int)wParam;
        var down = action is Native.WM_KEYDOWN or Native.WM_SYSKEYDOWN;
        var up = action is Native.WM_KEYUP or Native.WM_SYSKEYUP;
        var ctrl = vk is Native.VK_CONTROL or Native.VK_LCONTROL or Native.VK_RCONTROL;
        var now = _uptime.ElapsedMilliseconds;
        if (ctrl)
        {
            if (down && !_ctrlDown)
            {
                _ctrlDown = true;
                _spoiled = Native.Down(Native.VK_SHIFT) || Native.Down(Native.VK_MENU) || Native.Down(Native.VK_LWIN) || Native.Down(Native.VK_RWIN);
                _downMs = now;
            }
            else if (up && _ctrlDown)
            {
                _ctrlDown = false;
                var clean = !_spoiled && now - _downMs < 700;
                if (clean && _settings().DoubleCtrl)
                {
                    if (_lastTapMs != 0 && now - _lastTapMs is >= 50 and <= 450) { _lastTapMs = 0; _activated(); }
                    else _lastTapMs = now;
                }
                else _lastTapMs = 0;
                _spoiled = false;
            }
        }
        else if (down) { _spoiled = true; _lastTapMs = 0; }
        return Native.CallNextHookEx(_hook, code, wParam, lParam);
    }
    private void Tick()
    {
        if (!_ctrlDown || _spoiled || _settings().DoubleCtrl) return;
        if (!Native.Down(Native.VK_CONTROL)) { _ctrlDown = false; return; }
        if (Native.Down(Native.VK_SHIFT) || Native.Down(Native.VK_MENU) || Native.Down(Native.VK_LWIN) || Native.Down(Native.VK_RWIN)) { _spoiled = true; return; }
        if (_uptime.ElapsedMilliseconds - _downMs < _settings().HoldSeconds * 1000) return;
        _spoiled = true;
        _activated();
    }
    public void Dispose()
    {
        _clock.Stop();
        _clock.Dispose();
        if (_hook != IntPtr.Zero) Native.UnhookWindowsHookEx(_hook);
        _hook = IntPtr.Zero;
    }
}
