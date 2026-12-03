using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace WeaponWheel;

/// <summary>
/// Each app's large shell icon, looked up once per exe path and kept for the life of the app,
/// so opening the wheel never waits on the shell twice for the same app.
/// </summary>
// shortcut: Store/UWP apps run under ApplicationFrameHost.exe, so they show that host's icon
//   (or the placeholder); upgrade when the owner wants real Store icons (read the package's logo
//   via the window's AppUserModelID).
// shortcut: SHGFI_LARGEICON is the 32 px system icon, so it's upscaled (a bit soft) above 100%
//   scaling; upgrade to SHGetImageList(SHIL_EXTRALARGE/JUMBO) if the owner sees blurry icons.
// shortcut: failed loads are cached as null until Weapon Wheel restarts; upgrade = retry failures
//   on the next open if owners see stuck placeholders.
internal static class AppIcons
{
    private static readonly Dictionary<string, BitmapSource?> Cache = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>The app's icon, or null (show the placeholder) when there's no path or no icon.</summary>
    public static BitmapSource? For(string? exePath)
    {
        if (exePath is null) return null;
        if (Cache.TryGetValue(exePath, out var cached)) return cached;
        return Cache[exePath] = Load(exePath); // failures are cached too, so we don't retry every open
    }

    private static BitmapSource? Load(string exePath)
    {
        var info = new Native.SHFILEINFO();
        IntPtr ok = Native.SHGetFileInfo(exePath, 0, ref info, (uint)Marshal.SizeOf<Native.SHFILEINFO>(),
            Native.SHGFI_ICON | Native.SHGFI_LARGEICON);
        if (ok == IntPtr.Zero || info.hIcon == IntPtr.Zero)
        {
            Debug.WriteLine($"WeaponWheel: no icon for {exePath}; showing the placeholder");
            return null;
        }
        try
        {
            var bitmap = Imaging.CreateBitmapSourceFromHIcon(info.hIcon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
            bitmap.Freeze();
            return bitmap;
        }
        finally
        {
            Native.DestroyIcon(info.hIcon);
        }
    }
}
