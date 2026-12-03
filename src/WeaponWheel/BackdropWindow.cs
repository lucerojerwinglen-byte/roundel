using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using WeaponWheel.Core;

namespace WeaponWheel;

/// <summary>
/// The full-screen layer behind the wheel (#16, ADR 0005): the desktop blurred by an acrylic accent, with a black
/// dim layer on top that fades in on open and out on close (timing from <see cref="BackdropFade"/>).
/// A plain (non-layered) window, because the accent blur only works on those; so Window.Opacity can't be used and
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
    private bool _accentApiMissing;       // SetWindowCompositionAttribute isn't there: stop trying
    private int _appliedAccent = -1;      // last accent state sent (-1 = none yet)

    public BackdropWindow()
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        AllowsTransparency = false; // must stay non-layered for the accent blur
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
        // so the area behind shows (blurred by the accent, or plain if the accent is off).
        if (HwndSource.FromHwnd(hwnd) is { CompositionTarget: { } target }) target.BackgroundColor = Colors.Transparent;
        var glass = new Native.MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };
        int hr = Native.DwmExtendFrameIntoClientArea(hwnd, ref glass);
        if (hr != 0)
        {
            // Without it the window could paint black; no dim at all beats a black screen.
            Trace.WriteLine($"WeaponWheel: DwmExtendFrameIntoClientArea failed (0x{hr:X8}); no backdrop");
            _usable = false;
            return;
        }
        UpdateAccent();
    }

    /// <summary>
    /// Turns the blur on when Windows allows it now ("Transparency effects" on and battery/energy saver off), else off
    /// (dim only): with either off, the acrylic accent can render as an opaque near-black fill.
    /// Checked on every open; SetWindowCompositionAttribute is only called when the wanted state changes.
    /// </summary>
    private void UpdateAccent()
    {
        if (_accentApiMissing) return;
        int wanted = TransparencyEffectsOn() && !BatterySaverOn() ? Native.ACCENT_ENABLE_ACRYLICBLURBEHIND : Native.ACCENT_DISABLED;
        if (wanted == _appliedAccent) return;
        _appliedAccent = wanted; // cached even if the call fails, so a failing call isn't retried on every open
        if (wanted == Native.ACCENT_DISABLED) Trace.WriteLine("WeaponWheel: transparency effects or battery saver; backdrop is dim only");
        SetAccent(wanted);
    }

    // shortcut: undocumented API (ADR 0005); a Windows update may drop the blur, dim still works
    // shortcut: the blur snaps on/off; only the dim fades (a non-layered window can't fade the accent); upgrade = fade a layered copy or a captured blur.
    private void SetAccent(int accentState)
    {
        // The tint is almost clear (alpha 1 of 255, ABGR): the visible darkening comes from the WPF dim layer.
        var accent = new Native.ACCENT_POLICY { AccentState = accentState, GradientColor = 0x01000000 };
        int size = Marshal.SizeOf<Native.ACCENT_POLICY>();
        IntPtr ptr = Marshal.AllocHGlobal(size);
        try
        {
            Marshal.StructureToPtr(accent, ptr, false);
            var data = new Native.WINDOWCOMPOSITIONATTRIBDATA { Attribute = Native.WCA_ACCENT_POLICY, Data = ptr, SizeOfData = size };
            if (Native.SetWindowCompositionAttribute(Handle, ref data) == 0)
                Trace.WriteLine($"WeaponWheel: SetWindowCompositionAttribute({accentState}) failed, error {Marshal.GetLastWin32Error()}; dim only");
        }
        catch (Exception e) when (e is EntryPointNotFoundException or DllNotFoundException)
        {
            _accentApiMissing = true;
            Trace.WriteLine("WeaponWheel: blur unavailable (" + e.Message + "); dim only");
        }
        finally
        {
            Marshal.FreeHGlobal(ptr);
        }
    }

    /// <summary>Windows Settings > Personalisation > Colours > Transparency effects. Missing value = on (the default).</summary>
    private static bool TransparencyEffectsOn()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("EnableTransparency") is not int value || value != 0;
        }
        catch (Exception e)
        {
            Trace.WriteLine("WeaponWheel: could not read the transparency setting (" + e.Message + ")");
            return true;
        }
    }

    /// <summary>Battery saver / Energy saver is on (SYSTEM_POWER_STATUS.SystemStatusFlag == 1).</summary>
    private static bool BatterySaverOn() =>
        Native.GetSystemPowerStatus(out var status) && status.SystemStatusFlag == 1;

    /// <summary>Covers the monitor under <paramref name="cursor"/> and fades the dim in (from the current dim if a fade-out is running). Rechecks the blur first.</summary>
    internal void FadeInOn(Native.POINT cursor)
    {
        if (!_usable) return;
        UpdateAccent();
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

    /// <summary>Moves the window offscreen (keeping its size, so the next open only moves it). The blur goes with it.</summary>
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
