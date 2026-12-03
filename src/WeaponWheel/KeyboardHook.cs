using System.Runtime.InteropServices;

namespace WeaponWheel;

/// <summary>
/// Sees every key press system-wide before the focused app does (a "low-level keyboard hook").
/// The handler returns true to swallow a key so Windows never sees it.
/// Note: Windows drops the hook for a key if the handler takes too long, so keep it fast.
/// </summary>
internal sealed class KeyboardHook : IDisposable
{
    private readonly Func<int, bool, bool> _handler; // (virtualKey, isDown) => swallow?
    private readonly Native.LowLevelKeyboardProc _proc; // kept in a field so it isn't garbage-collected
    private IntPtr _hook;

    public KeyboardHook(Func<int, bool, bool> handler)
    {
        _handler = handler;
        _proc = HookProc;
        _hook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _proc, Native.GetModuleHandle(null), 0);
        if (_hook == IntPtr.Zero)
            throw new InvalidOperationException($"Could not install keyboard hook (error {Marshal.GetLastWin32Error()}).");
    }

    private IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            var key = Marshal.PtrToStructure<Native.KBDLLHOOKSTRUCT>(lParam);
            // Ignore the fake keys we send ourselves.
            if ((key.flags & Native.LLKHF_INJECTED) == 0)
            {
                int msg = (int)wParam;
                bool isDown = msg is Native.WM_KEYDOWN or Native.WM_SYSKEYDOWN;
                bool isUp = msg is Native.WM_KEYUP or Native.WM_SYSKEYUP;
                if ((isDown || isUp) && _handler((int)key.vkCode, isDown))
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
