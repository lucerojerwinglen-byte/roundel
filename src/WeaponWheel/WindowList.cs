using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace WeaponWheel;

/// <summary>ExePath is null when Windows won't tell us (process gone, access denied).</summary>
internal sealed record AppWindow(IntPtr Handle, string Title, string AppName, string? ExePath);

internal sealed record AppGroup(string Name, IReadOnlyList<AppWindow> Windows);

/// <summary>Lists the windows Alt+Tab would show, most recently used first.</summary>
internal static class WindowList
{
    public static List<AppWindow> Snapshot(IntPtr exclude)
    {
        var result = new List<AppWindow>();
        var appNameByPid = new Dictionary<uint, string>();
        var exePathByPid = new Dictionary<uint, string?>();

        // EnumWindows returns top-level windows in z-order (front to back), which is
        // close to "most recently used" for normal windows.
        Native.EnumWindows((hWnd, _) =>
        {
            if (hWnd != exclude && IsAltTabWindow(hWnd))
            {
                Native.GetWindowThreadProcessId(hWnd, out uint pid);
                if (!appNameByPid.TryGetValue(pid, out var appName))
                    appNameByPid[pid] = appName = AppNameFor(pid);
                if (!exePathByPid.TryGetValue(pid, out var exePath))
                    exePathByPid[pid] = exePath = ExePathFor(pid);
                result.Add(new AppWindow(hWnd, TitleOf(hWnd), appName, exePath));
            }
            return true;
        }, IntPtr.Zero);

        return result;
    }

    /// <summary>One group per app, in order of each app's most recent window. No cap: SliceLayout decides what fits.</summary>
    public static List<AppGroup> GroupByApp(IEnumerable<AppWindow> windows) =>
        windows.GroupBy(w => w.AppName)
               .Select(g => new AppGroup(g.Key, g.ToList()))
               .ToList();

    // The same rules Windows' own switcher roughly follows.
    private static bool IsAltTabWindow(IntPtr hWnd)
    {
        if (!Native.IsWindowVisible(hWnd)) return false;
        if (Native.GetWindowTextLength(hWnd) == 0) return false;

        long exStyle = Native.GetWindowLongPtr(hWnd, Native.GWL_EXSTYLE).ToInt64();
        bool appWindow = (exStyle & Native.WS_EX_APPWINDOW) != 0;
        if (!appWindow)
        {
            if ((exStyle & Native.WS_EX_TOOLWINDOW) != 0) return false;
            if ((exStyle & Native.WS_EX_NOACTIVATE) != 0) return false;
            if (Native.GetWindow(hWnd, Native.GW_OWNER) != IntPtr.Zero) return false;
        }

        // "Cloaked" = hidden by Windows itself (other virtual desktops, suspended Store apps).
        if (Native.DwmGetWindowAttribute(hWnd, Native.DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
            return false;

        var cls = new StringBuilder(64);
        Native.GetClassName(hWnd, cls, cls.Capacity);
        return cls.ToString() != "Progman"; // the desktop itself
    }

    private static string TitleOf(IntPtr hWnd)
    {
        var sb = new StringBuilder(Native.GetWindowTextLength(hWnd) + 1);
        Native.GetWindowText(hWnd, sb, sb.Capacity);
        return sb.ToString();
    }

    /// <summary>Full exe path, or null if the process is gone or won't let us look (limited access works for most elevated apps).</summary>
    private static string? ExePathFor(uint pid)
    {
        IntPtr process = Native.OpenProcess(Native.PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
        if (process == IntPtr.Zero) return null;
        try
        {
            var sb = new StringBuilder(1024);
            uint size = (uint)sb.Capacity;
            if (Native.QueryFullProcessImageName(process, 0, sb, ref size)) return sb.ToString();
            Debug.WriteLine($"WeaponWheel: QueryFullProcessImageName failed for pid {pid}, Win32 error {Marshal.GetLastWin32Error()}");
            return null;
        }
        finally
        {
            Native.CloseHandle(process);
        }
    }

    private static string AppNameFor(uint pid)
    {
        try
        {
            using var p = Process.GetProcessById((int)pid);
            var name = p.ProcessName;
            return name.Length == 0 ? "?" : char.ToUpperInvariant(name[0]) + name[1..];
        }
        catch
        {
            return "?"; // e.g. an admin process we aren't allowed to inspect
        }
    }
}
