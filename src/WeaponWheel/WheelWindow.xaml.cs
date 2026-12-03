using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using WeaponWheel.Core;

namespace WeaponWheel;

/// <summary>The "Dark glass" wheel (ADR 0005): 8 wedges, slice 0 at the top, then clockwise.</summary>
public partial class WheelWindow : Window
{
    private const double SizeDip = WheelGeometry.Size, LabelWidth = 96;
    private static readonly Brush WedgeFill = Frozen("#D618181B");
    private static readonly Brush WedgeStroke = Frozen("#12FFFFFF");
    private static readonly Brush WedgeSelectedFill = Frozen("#EB0D9488"); // teal accent
    private static readonly Brush TextNormal = Frozen("#F4F4F5");
    private static readonly Brush TextSelected = Brushes.White;

    private readonly Path[] _wedges = new Path[8];
    private readonly TextBlock[] _labels = new TextBlock[8];
    private readonly double[] _labelCentreY = new double[8];

    private static Brush Frozen(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }

    public WheelWindow()
    {
        InitializeComponent();
        BuildWedges();
        SourceInitialized += (_, _) =>
        {
            // Never take focus, and stay out of our own window list.
            var hwnd = Handle;
            long ex = Native.GetWindowLongPtr(hwnd, Native.GWL_EXSTYLE).ToInt64();
            Native.SetWindowLongPtr(hwnd, Native.GWL_EXSTYLE,
                new IntPtr(ex | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW));
        };
    }

    /// <summary>Builds the 8 wedges and their labels once; Render only changes fills and text.</summary>
    private void BuildWedges()
    {
        double c = SizeDip / 2;
        for (int i = 0; i < 8; i++)
        {
            var (start, end) = WheelGeometry.WedgeAngles(i);
            _wedges[i] = new Path
            {
                Data = WedgeGeometry(c, start, end),
                Fill = WedgeFill,
                Stroke = WedgeStroke,
                StrokeThickness = 1,
            };
            Wedges.Children.Add(_wedges[i]);

            var (ox, oy) = WheelGeometry.ContentOffset(i);
            _labels[i] = new TextBlock
            {
                Width = LabelWidth,
                TextAlignment = TextAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = TextNormal,
                IsHitTestVisible = false,
                Visibility = Visibility.Collapsed,
            };
            Canvas.SetLeft(_labels[i], c + ox - LabelWidth / 2);
            _labelCentreY[i] = c + oy;
            Wedges.Children.Add(_labels[i]);
        }
    }

    private static Geometry WedgeGeometry(double c, double startDeg, double endDeg)
    {
        static Point At(double c, double r, double deg) =>
            new(c + r * Math.Cos(deg * Math.PI / 180), c + r * Math.Sin(deg * Math.PI / 180));

        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(At(c, WheelGeometry.OuterRadius, startDeg), true, true);
            ctx.ArcTo(At(c, WheelGeometry.OuterRadius, endDeg), new Size(WheelGeometry.OuterRadius, WheelGeometry.OuterRadius),
                0, false, SweepDirection.Clockwise, true, false);
            ctx.LineTo(At(c, WheelGeometry.InnerRadius, endDeg), true, false);
            ctx.ArcTo(At(c, WheelGeometry.InnerRadius, startDeg), new Size(WheelGeometry.InnerRadius, WheelGeometry.InnerRadius),
                0, false, SweepDirection.Counterclockwise, true, false);
        }
        geometry.Freeze();
        return geometry;
    }

    internal IntPtr Handle => new WindowInteropHelper(this).EnsureHandle();

    internal void Render(IReadOnlyList<Slice<AppGroup>> slices, int selected)
    {
        for (int i = 0; i < SliceLayout.SliceCount; i++)
        {
            bool hasSlice = i < slices.Count;
            bool isSelected = hasSlice && i == selected;
            _wedges[i].Fill = isSelected ? WedgeSelectedFill : WedgeFill;

            var label = _labels[i];
            label.Visibility = hasSlice ? Visibility.Visible : Visibility.Collapsed;
            if (!hasSlice) continue;

            var slice = slices[i];
            var app = slice.Apps[0];
            label.Text = slice.IsMore ? $"More ({slice.Apps.Count})"
                : app.Windows.Count > 1 ? $"{app.Name} ({app.Windows.Count})" : app.Name;
            label.Foreground = isSelected ? TextSelected : TextNormal;
            label.Measure(new Size(LabelWidth, double.PositiveInfinity));
            Canvas.SetTop(label, _labelCentreY[i] - label.DesiredSize.Height / 2);
        }
        CenterText.Text = selected >= 0 && selected < slices.Count ? slices[selected].Apps[0].Windows[0].Title : "Aim at an app";
    }

    /// <summary>Sets the start state of the open animation (hidden, slightly small) before the window is shown.</summary>
    private void PrepareOpenAnimation()
    {
        Root.BeginAnimation(OpacityProperty, null);
        RootScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
        RootScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
        bool animate = SystemParameters.ClientAreaAnimation;
        Root.Opacity = animate ? 0 : 1;
        RootScale.ScaleX = RootScale.ScaleY = animate ? 0.94 : 1;
    }

    /// <summary>Fades and grows the wheel in (170 ms). Skipped when Windows animation effects are off.</summary>
    private void PlayOpenAnimation()
    {
        if (!SystemParameters.ClientAreaAnimation) return;
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var duration = TimeSpan.FromMilliseconds(170);
        Root.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, duration) { EasingFunction = ease });
        var grow = new DoubleAnimation(0.94, 1, duration) { EasingFunction = ease };
        RootScale.BeginAnimation(ScaleTransform.ScaleXProperty, grow);
        RootScale.BeginAnimation(ScaleTransform.ScaleYProperty, grow);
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

        bool wasHidden = !IsVisible;
        if (wasHidden) PrepareOpenAnimation();
        if (wasHidden) Show();
        Native.SetWindowPos(Handle, Native.HWND_TOPMOST, left, top, size, size, Native.SWP_NOACTIVATE);
        if (wasHidden) PlayOpenAnimation();
    }
}
