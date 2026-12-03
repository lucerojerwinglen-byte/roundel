using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace WeaponWheel;

/// <summary>A plain circle of app names. Slice 0 at the top, then clockwise.</summary>
public partial class WheelWindow : Window
{
    private const double SizeDip = 440, LabelRadius = 160;
    private static readonly Brush Normal = new SolidColorBrush(Color.FromRgb(0xE4, 0xE4, 0xE7));
    private static readonly Brush Selected = new SolidColorBrush(Color.FromRgb(0x0D, 0x94, 0x88)); // teal accent

    public WheelWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) =>
        {
            // Never take focus, and stay out of our own window list.
            var hwnd = Handle;
            long ex = Native.GetWindowLongPtr(hwnd, Native.GWL_EXSTYLE).ToInt64();
            Native.SetWindowLongPtr(hwnd, Native.GWL_EXSTYLE,
                new IntPtr(ex | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW));
        };
    }

    internal IntPtr Handle => new WindowInteropHelper(this).EnsureHandle();

    internal void Render(IReadOnlyList<AppGroup> apps, int selected)
    {
        Labels.Children.Clear();
        for (int i = 0; i < apps.Count; i++)
        {
            double angle = (-90 + i * 45) * Math.PI / 180;
            double x = SizeDip / 2 + LabelRadius * Math.Cos(angle);
            double y = SizeDip / 2 + LabelRadius * Math.Sin(angle);
            var app = apps[i];
            var label = new TextBlock
            {
                Text = app.Windows.Count > 1 ? $"{app.Name} ({app.Windows.Count})" : app.Name,
                Width = 120,
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                FontSize = 14,
                FontWeight = i == selected ? FontWeights.Bold : FontWeights.Normal,
                Foreground = i == selected ? Selected : Normal,
            };
            Canvas.SetLeft(label, x - 60);
            Canvas.SetTop(label, y - 10);
            Labels.Children.Add(label);
        }
        CenterText.Text = selected >= 0 && selected < apps.Count ? apps[selected].Windows[0].Title : "Aim at an app";
    }

    /// <summary>Shows the wheel centred on the monitor under the mouse, sized for that monitor's scaling.</summary>
    internal void ShowCentredOn(Native.POINT cursor)
    {
        var monitor = Native.MonitorFromPoint(cursor, Native.MONITOR_DEFAULTTONEAREST);
        var info = new Native.MONITORINFO { cbSize = System.Runtime.InteropServices.Marshal.SizeOf<Native.MONITORINFO>() };
        Native.GetMonitorInfo(monitor, ref info);
        double scale = Native.GetDpiForMonitor(monitor, 0, out uint dpi, out _) == 0 ? dpi / 96.0 : 1.0;

        int size = (int)Math.Round(SizeDip * scale);
        var r = info.rcMonitor;
        int left = r.Left + (r.Right - r.Left - size) / 2;
        int top = r.Top + (r.Bottom - r.Top - size) / 2;

        if (!IsVisible) Show();
        Native.SetWindowPos(Handle, Native.HWND_TOPMOST, left, top, size, size, Native.SWP_NOACTIVATE);
    }
}
