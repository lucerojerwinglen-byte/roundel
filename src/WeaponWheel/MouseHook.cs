using System.Runtime.InteropServices;

namespace WeaponWheel;

/// <summary>
/// Sees mouse-wheel scrolls and right-clicks system-wide (a "low-level mouse hook"). The controller only installs it
/// while the wheel is open, because every mouse move in Windows passes through it while installed.
/// The scroll handler gets the raw mouseData (scroll amount in its high word) and returns true to swallow it.
/// The right-click handler runs on button down and returns true to swallow it; the matching button up is then
/// swallowed too, so the app under the cursor doesn't open its context menu. The middle button works the same way (#15).
/// Install and remove it on the UI thread: Windows calls the handler on the thread that installed it.
/// </summary>
internal sealed class MouseHook : IDisposable
{
    private readonly Func<uint, bool> _onWheel; // (mouseData) => swallow?
    private readonly Func<bool> _onRightDown; // () => swallow?
    private readonly Func<bool> _onMiddleDown; // () => swallow?
    private readonly Action _onPendingUpSwallowed;
    private bool _swallowRightUp, _swallowMiddleUp;

    /// <summary>True between a swallowed right- or middle-button down and its button up.</summary>
    public bool PendingUp => _swallowRightUp || _swallowMiddleUp;
    private readonly Native.LowLevelMouseProc _proc; // kept in a field so it isn't garbage-collected
    private IntPtr _hook;

    public MouseHook(Func<uint, bool> onWheel, Func<bool> onRightDown, Func<bool> onMiddleDown, Action onPendingUpSwallowed)
    {
        _onWheel = onWheel;
        _onRightDown = onRightDown;
        _onMiddleDown = onMiddleDown;
        _onPendingUpSwallowed = onPendingUpSwallowed;
        _proc = HookProc;
        _hook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _proc, Native.GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero)
            throw new InvalidOperationException($"Could not install mouse hook (error {Marshal.GetLastWin32Error()}).");
    }

    private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = (int)wParam;
            if (msg == Native.WM_MOUSEWHEEL)
            {
                var info = Marshal.PtrToStructure<Native.MSLLHOOKSTRUCT>(lParam);
                if (_onWheel(info.mouseData))
                    return new IntPtr(1);
            }
            else if (msg == Native.WM_RBUTTONDOWN)
            {
                _swallowRightUp = _onRightDown();
                if (_swallowRightUp)
                    return new IntPtr(1);
            }
            else if (msg == Native.WM_RBUTTONUP && _swallowRightUp)
            {
                _swallowRightUp = false;
                _onPendingUpSwallowed();
                return new IntPtr(1);
            }
            else if (msg == Native.WM_MBUTTONDOWN)
            {
                _swallowMiddleUp = _onMiddleDown();
                if (_swallowMiddleUp)
                    return new IntPtr(1);
            }
            else if (msg == Native.WM_MBUTTONUP && _swallowMiddleUp)
            {
                _swallowMiddleUp = false;
                _onPendingUpSwallowed();
                return new IntPtr(1);
            }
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
