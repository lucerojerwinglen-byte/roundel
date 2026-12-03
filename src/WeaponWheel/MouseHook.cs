using System.Runtime.InteropServices;

namespace WeaponWheel;

/// <summary>
/// Sees mouse-wheel scrolls system-wide (a "low-level mouse hook"). The controller only installs it
/// while the wheel is open, because every mouse move in Windows passes through it while installed.
/// The handler gets the raw mouseData (scroll amount in its high word) and returns true to swallow it.
/// Install and remove it on the UI thread: Windows calls the handler on the thread that installed it.
/// </summary>
internal sealed class MouseHook : IDisposable
{
    private readonly Func<uint, bool> _onWheel; // (mouseData) => swallow?
    private readonly Native.LowLevelMouseProc _proc; // kept in a field so it isn't garbage-collected
    private IntPtr _hook;

    public MouseHook(Func<uint, bool> onWheel)
    {
        _onWheel = onWheel;
        _proc = HookProc;
        _hook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _proc, Native.GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero)
            throw new InvalidOperationException($"Could not install mouse hook (error {Marshal.GetLastWin32Error()}).");
    }

    private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (int)wParam == Native.WM_MOUSEWHEEL)
        {
            var info = Marshal.PtrToStructure<Native.MSLLHOOKSTRUCT>(lParam);
            if (_onWheel(info.mouseData))
                return new IntPtr(1);
        }
        return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_hook != IntPtr.Zero)
        {
            Native.UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
    }
}
