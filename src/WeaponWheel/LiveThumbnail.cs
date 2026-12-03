using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using WeaponWheel.Core;

namespace WeaponWheel;

/// <summary>
/// The live picture in the centre preview. DWM draws the shown window's live image into a small
/// borderless window of ours that sits exactly over the thumbnail box.
/// Why a separate window: the wheel itself is a per-pixel-transparent (layered) WPF window, and DWM
/// thumbnails are not reliably drawn into those. This host is a plain, non-layered window instead:
/// owned by the wheel (so it stays above it), never activated, a tool window with no title
/// (so neither Windows nor our WindowList treat it as an app window).
/// </summary>
internal sealed class LiveThumbnail : IDisposable
{
    private readonly IntPtr _owner;
    private Window? _host;
    private IntPtr _hostHandle, _thumb, _source;

    public LiveThumbnail(IntPtr owner) => _owner = owner;

    /// <summary>
    /// Shows <paramref name="source"/>'s live image fitted (aspect kept, centred) inside <paramref name="boxPx"/>,
    /// a screen rect in physical pixels. Hides instead when there is nothing to show: no window, a minimised
    /// window (DWM has no live image of it, so the empty box stays), or DWM refusing.
    /// </summary>
    public void Show(IntPtr source, Native.RECT boxPx)
    {
        // shortcut: minimised windows show the empty box; upgrade = cached last frame or the app icon.
        if (source == IntPtr.Zero || Native.IsIconic(source))
        {
            Hide();
            return;
        }

        EnsureHost();
        if (source != _source)
        {
            Unregister();
            int regHr = Native.DwmRegisterThumbnail(_hostHandle, source, out _thumb);
            if (regHr != 0)
            {
                Debug.WriteLine($"WeaponWheel: DwmRegisterThumbnail failed 0x{regHr:X8}");
                _thumb = IntPtr.Zero;
                Hide();
                return;
            }
            _source = source;
        }

        int sizeHr = Native.DwmQueryThumbnailSourceSize(_thumb, out var size);
        if (sizeHr != 0)
        {
            Debug.WriteLine($"WeaponWheel: DwmQueryThumbnailSourceSize failed 0x{sizeHr:X8}");
            Hide();
            return;
        }
        var fit = ThumbnailFit.Fit(size.cx, size.cy, boxPx.Right - boxPx.Left, boxPx.Bottom - boxPx.Top);
        int w = (int)Math.Round(fit.Width), h = (int)Math.Round(fit.Height);
        if (w <= 0 || h <= 0)
        {
            Hide();
            return;
        }

        var props = new Native.DWM_THUMBNAIL_PROPERTIES
        {
            dwFlags = Native.DWM_TNP_RECTDESTINATION | Native.DWM_TNP_VISIBLE | Native.DWM_TNP_OPACITY,
            rcDestination = new Native.RECT { Left = 0, Top = 0, Right = w, Bottom = h },
            opacity = 255,
            fVisible = true,
        };
        int updateHr = Native.DwmUpdateThumbnailProperties(_thumb, ref props);
        if (updateHr != 0)
        {
            Debug.WriteLine($"WeaponWheel: DwmUpdateThumbnailProperties failed 0x{updateHr:X8}");
            Hide();
            return;
        }

        // shortcut: thumbnail popup skips the 170 ms grow-in (appears at once); upgrade = show it when PlayOpenAnimation completes.
        if (!_host!.IsVisible) _host.Show();
        // Physical pixels, like the wheel itself (ShowCentredOn). Topmost + owned keeps it above the wheel.
        Native.SetWindowPos(_hostHandle, Native.HWND_TOPMOST,
            boxPx.Left + (int)Math.Round(fit.X), boxPx.Top + (int)Math.Round(fit.Y), w, h, Native.SWP_NOACTIVATE);
    }

    /// <summary>Removes the picture and hides the host window (the wheel closed, or nothing to show).</summary>
    public void Hide()
    {
        Unregister();
        _host?.Hide();
    }

    private void Unregister()
    {
        if (_thumb != IntPtr.Zero) Native.DwmUnregisterThumbnail(_thumb);
        _thumb = IntPtr.Zero;
        _source = IntPtr.Zero;
    }

    private void EnsureHost()
    {
        if (_host is not null) return;
        var background = new SolidColorBrush(Color.FromRgb(0x27, 0x27, 0x2A)); // same as the box, for any rounding sliver
        background.Freeze();
        _host = new Window
        {
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            AllowsTransparency = false, // must stay a normal (non-layered) window for DWM to draw into
            ShowInTaskbar = false,
            ShowActivated = false,
            Topmost = true,
            Background = background,
            Left = -10000,
            Top = -10000,
            Width = 1,
            Height = 1,
        };
        var helper = new WindowInteropHelper(_host) { Owner = _owner };
        _hostHandle = helper.EnsureHandle();

        long ex = Native.GetWindowLongPtr(_hostHandle, Native.GWL_EXSTYLE).ToInt64();
        Native.SetWindowLongPtr(_hostHandle, Native.GWL_EXSTYLE,
            new IntPtr(ex | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW));
        // Windows 11 would otherwise round the corners and draw a thin border; ignored on Windows 10.
        int noRound = Native.DWMWCP_DONOTROUND, noBorder = Native.DWMWA_COLOR_NONE;
        Native.DwmSetWindowAttribute(_hostHandle, Native.DWMWA_WINDOW_CORNER_PREFERENCE, ref noRound, sizeof(int));
        Native.DwmSetWindowAttribute(_hostHandle, Native.DWMWA_BORDER_COLOR, ref noBorder, sizeof(int));
    }

    public void Dispose()
    {
        Unregister();
        _host?.Close();
        _host = null;
    }
}
