using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using WeaponWheel.Core;

namespace WeaponWheel;

/// <summary>
/// The full-screen layer behind the wheel (#16, ADR 0005): a see-through window with a black
/// dim layer that fades in on open and out on close (timing from <see cref="BackdropFade"/>).
/// Dim only (#23; the acrylic blur was removed). A plain (non-layered) window, so Window.Opacity can't be used and
/// the dim layer (a child Border) is faded instead. It owns the wheel, which keeps the order
/// backdrop &lt; wheel &lt; live thumbnail host.
/// Created and shown once at startup, parked offscreen; opening only moves it onto the monitor, so the first frame
/// is already rendered (no black flash) and opening stays fast.
/// </summary>
internal sealed class BackdropWindow : Window
{
    private const int ParkedPx = -32000;

    private readonly Border _dim = new() { Background = Brushes.Black, Opacity = 0 };
    private readonly Stopwatch _clock = new();
    private bool _opening, _fading, _onScreen;
    private double _startOpacity; // dim when the current fade began (a fade can interrupt the other one)
    private bool _usable = true;          // false if the window can't be made see-through: then no backdrop at all

    public BackdropWindow()
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = false; // kept non-layered (was needed for the old accent blur, #16)
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Left = ParkedPx;
        Top = ParkedPx;
        Width = SystemParameters.PrimaryScreenWidth;
        Height = SystemParameters.PrimaryScreenHeight;
        Content = _dim;
        SourceInitialized += (_, _) => Setup();
    }

    internal IntPtr Handle => new WindowInteropHelper(this).EnsureHandle();

    /// <summary>Creates the window and shows it parked offscreen at dim 0. Call once at startup.</summary>
    internal void Prepare()
    {
        _ = Handle; // creates the handle now (Setup runs on SourceInitialized), so the wheel can be owned by it
        Show();
    }

    private void Setup()
    {
        var hwnd = Handle;
        // Never take focus, and stay out of our own window list (and Windows' Alt+Tab).
        long ex = Native.GetWindowLongPtr(hwnd, Native.GWL_EXSTYLE).ToInt64();
        Native.SetWindowLongPtr(hwnd, Native.GWL_EXSTYLE, new IntPtr(ex | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW));
        int noRound = Native.DWMWCP_DONOTROUND, noBorder = Native.DWMWA_COLOR_NONE;
        Native.DwmSetWindowAttribute(hwnd, Native.DWMWA_WINDOW_CORNER_PREFERENCE, ref noRound, sizeof(int));
        Native.DwmSetWindowAttribute(hwnd, Native.DWMWA_BORDER_COLOR, ref noBorder, sizeof(int));

        // WPF paints a non-layered window's background opaque black by default; make the composition see-through
        // so the desktop behind shows through the dim.
        if (HwndSource.FromHwnd(hwnd) is { CompositionTarget: { } target }) target.BackgroundColor = Colors.Transparent;
        var glass = new Native.MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };
        int hr = Native.DwmExtendFrameIntoClientArea(hwnd, ref glass);
        if (hr != 0)
        {
            // Without it the window could paint black; no dim at all beats a black screen.
            Trace.WriteLine($"WeaponWheel: DwmExtendFrameIntoClientArea failed (0x{hr:X8}); no backdrop");
            _usable = false;
        }
    }

    /// <summary>Covers the monitor under <paramref name="cursor"/> and fades the dim in (from the current dim if a fade-out is running).</summary>
    internal void FadeInOn(Native.POINT cursor)
    {
        if (!_usable) return;
        var monitor = Native.MonitorFromPoint(cursor, Native.MONITOR_DEFAULTTONEAREST);
        var info = new Native.MONITORINFO { cbSize = Marshal.SizeOf<Native.MONITORINFO>() };
        Native.GetMonitorInfo(monitor, ref info);
        var r = info.rcMonitor; // physical pixels (PerMonitorV2)
        MoveTo(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
        _onScreen = true;
        StartFade(opening: true);
    }

    /// <summary>Fades the dim out, then parks the window offscreen. Does nothing if the backdrop isn't showing (quick tap).</summary>
    internal void FadeOut()
    {
        if (!_onScreen || (_fading && !_opening)) return;
        StartFade(opening: false);
    }

    private void MoveTo(int x, int y, int width, int height)
    {
        var hwnd = Handle;
        Native.SetWindowPos(hwnd, Native.HWND_TOPMOST, x, y, width, height, Native.SWP_NOACTIVATE);
        // Crossing onto a monitor with other scaling, WPF may resize the window for its DPI change; put it back.
        if (Native.GetWindowRect(hwnd, out var got) &&
            (got.Left != x || got.Top != y || got.Right - got.Left != width || got.Bottom - got.Top != height))
            Native.SetWindowPos(hwnd, Native.HWND_TOPMOST, x, y, width, height, Native.SWP_NOACTIVATE);
    }

    private void StartFade(bool opening)
    {
        _opening = opening;
        if (!SystemParameters.ClientAreaAnimation) // Windows animation effects off: snap, like the wheel
        {
            StopTicking();
            _dim.Opacity = BackdropFade.Opacity(BackdropFade.DurationMs, opening);
            if (!opening) Park();
            return;
        }
        _startOpacity = _dim.Opacity;
        _clock.Restart();
        if (!_fading) CompositionTarget.Rendering += OnFrame;
        _fading = true;
    }

    private void OnFrame(object? sender, EventArgs e)
    {
        long elapsed = _clock.ElapsedMilliseconds;
        double curve = BackdropFade.Opacity(elapsed, _opening);
        // A fade that interrupts the other one never jumps: it holds the current dim until the curve passes it.
        // shortcut: that hold lasts up to 160 ms on a very quick open-close; upgrade = start the curve part-way if it feels sticky.
        _dim.Opacity = _opening ? Math.Max(_startOpacity, curve) : Math.Min(_startOpacity, curve);
        if (elapsed < BackdropFade.DurationMs) return;
        StopTicking();
        if (!_opening) Park();
    }

    private void StopTicking()
    {
        if (_fading) CompositionTarget.Rendering -= OnFrame;
        _fading = false;
    }

    /// <summary>Moves the window offscreen (keeping its size, so the next open only moves it).</summary>
    private void Park()
    {
        _onScreen = false;
        Native.SetWindowPos(Handle, Native.HWND_TOPMOST, ParkedPx, ParkedPx, 0, 0, Native.SWP_NOACTIVATE | Native.SWP_NOSIZE);
    }

    protected override void OnClosed(EventArgs e)
    {
        StopTicking();
        base.OnClosed(e);
    }
}
