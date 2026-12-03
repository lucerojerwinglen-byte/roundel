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
    private static readonly Brush IconPlaceholderFill = Frozen("#3F3F46");
    private static readonly Brush BadgeFill = Frozen("#F4F4F5");
    private static readonly Brush BadgeText = Frozen("#18181B");
    private static readonly Brush BadgeSelectedFill = Brushes.White;
    private static readonly Brush BadgeSelectedText = Frozen("#0D9488");
    private const double IconSize = 32;
    private const double ThumbBoxWidth = 150, ThumbBoxHeight = 94, ThumbBoxBorder = 1;

    private LiveThumbnail? _thumbnail;
    private IntPtr _shownHandle;           // window shown in the centre preview, or zero
    private double _thumbBoxLeftDip, _thumbBoxTopDip; // the box's top-left inside the wheel, in DIP
    private bool _placed;                  // ShowCentredOn has run at least once
    private int _leftPx, _topPx;           // wheel's top-left on screen, physical pixels
    private double _scale = 1;             // monitor DPI / 96 used for the wheel

    private readonly Path[] _wedges = new Path[8];
    private readonly StackPanel[] _contents = new StackPanel[8];
    private readonly Image[] _icons = new Image[8];
    private readonly Border[] _placeholders = new Border[8];
    private readonly TextBlock[] _moreGlyphs = new TextBlock[8];
    private readonly Border[] _badges = new Border[8];
    private readonly TextBlock[] _badgeTexts = new TextBlock[8];
    private readonly TextBlock[] _labels = new TextBlock[8];
    private readonly double[] _contentCentreY = new double[8];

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
            _thumbnail = new LiveThumbnail(hwnd);
        };
        // The live thumbnail goes when the wheel closes, and is freed while both windows still exist.
        IsVisibleChanged += (_, _) => { if (!IsVisible) _thumbnail?.Hide(); };
        Closing += (_, _) => _thumbnail?.Dispose();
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
            _contents[i] = BuildSliceContent(i);
            Canvas.SetLeft(_contents[i], c + ox - LabelWidth / 2);
            _contentCentreY[i] = c + oy;
            Wedges.Children.Add(_contents[i]);
        }
    }

    /// <summary>One slice's content: a 32x32 icon area (icon, placeholder or More glyph) with a badge, above the name.</summary>
    private StackPanel BuildSliceContent(int i)
    {
        _icons[i] = new Image { Width = IconSize, Height = IconSize, Stretch = Stretch.Uniform };
        RenderOptions.SetBitmapScalingMode(_icons[i], BitmapScalingMode.HighQuality);
        _placeholders[i] = new Border { Width = IconSize, Height = IconSize, CornerRadius = new CornerRadius(8), Background = IconPlaceholderFill };
        _moreGlyphs[i] = new TextBlock
        {
            Text = "\u22EF", // "⋯"
            FontSize = 24,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        var iconBox = new Grid { Width = IconSize, Height = IconSize };
        iconBox.Children.Add(_placeholders[i]);
        iconBox.Children.Add(_icons[i]);
        iconBox.Children.Add(_moreGlyphs[i]);

        _badgeTexts[i] = new TextBlock
        {
            FontSize = 11,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _badges[i] = new Border
        {
            Height = 18,
            MinWidth = 18,
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(5, 0, 5, 0),
            Child = _badgeTexts[i],
        };
        // A Canvas never clips, so the badge can hang off the icon's top-right corner.
        var iconArea = new Canvas { Width = IconSize, Height = IconSize, HorizontalAlignment = HorizontalAlignment.Center };
        iconArea.Children.Add(iconBox);
        iconArea.Children.Add(_badges[i]);
        Canvas.SetRight(_badges[i], -14);
        Canvas.SetTop(_badges[i], -6);

        _labels[i] = new TextBlock
        {
            Width = LabelWidth,
            Margin = new Thickness(0, 6, 0, 0),
            TextAlignment = TextAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            FontSize = 12,
            FontWeight = FontWeights.SemiBold,
        };

        var content = new StackPanel { Width = LabelWidth, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        content.Children.Add(iconArea);
        content.Children.Add(_labels[i]);
        return content;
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

    /// <param name="shown">The window currently shown in the selected slice (Q/E and scroll change it), or null.</param>
    /// <param name="shownIndex">Its 0-based position among the slice's windows.</param>
    /// <param name="windowCount">How many windows the selected slice has.</param>
    internal void Render(IReadOnlyList<Slice<AppGroup>> slices, int selected, AppWindow? shown, int shownIndex, int windowCount)
    {
        for (int i = 0; i < SliceLayout.SliceCount; i++)
        {
            bool hasSlice = i < slices.Count;
            bool isSelected = hasSlice && i == selected;
            _wedges[i].Fill = isSelected ? WedgeSelectedFill : WedgeFill;

            var content = _contents[i];
            content.Visibility = hasSlice ? Visibility.Visible : Visibility.Collapsed;
            if (!hasSlice) continue;

            var slice = slices[i];
            var textBrush = isSelected ? TextSelected : TextNormal;
            _labels[i].Foreground = textBrush;
            _moreGlyphs[i].Foreground = textBrush;
            _badges[i].Background = isSelected ? BadgeSelectedFill : BadgeFill;
            _badgeTexts[i].Foreground = isSelected ? BadgeSelectedText : BadgeText;

            if (slice.Apps.Count == 0)
            {
                // Empty slice (nothing) or a pinned app that isn't running (its icon at ~35%, no badge).
                var faded = slice.FadedPinKey is null ? null : AppIcons.For(slice.FadedPinKey);
                _labels[i].Text = "";
                _icons[i].Source = faded;
                _icons[i].Opacity = 0.35;
                _icons[i].Visibility = faded is null ? Visibility.Collapsed : Visibility.Visible;
                // A pinned app with no icon still shows the placeholder (faded), so it never looks like an empty slot.
                _placeholders[i].Opacity = 0.35;
                _placeholders[i].Visibility = slice.FadedPinKey is not null && faded is null ? Visibility.Visible : Visibility.Collapsed;
                _moreGlyphs[i].Visibility = Visibility.Collapsed;
                _badges[i].Visibility = Visibility.Collapsed;
            }
            else
            {
                var app = slice.Apps[0];
                _labels[i].Text = slice.IsMore ? "More" : app.Name;

                // Icons keep their own colours on the teal slice; only text and the More glyph follow the slice.
                var icon = slice.IsMore ? null : AppIcons.For(app.Windows[0].ExePath);
                _icons[i].Source = icon;
                _icons[i].Opacity = 1;
                _placeholders[i].Opacity = 1;
                _icons[i].Visibility = icon is null ? Visibility.Collapsed : Visibility.Visible;
                _placeholders[i].Visibility = !slice.IsMore && icon is null ? Visibility.Visible : Visibility.Collapsed;
                _moreGlyphs[i].Visibility = slice.IsMore ? Visibility.Visible : Visibility.Collapsed;

                string badge = SliceBadge.Text(slice.IsMore ? slice.Apps.Count : app.Windows.Count, slice.IsMore);
                _badges[i].Visibility = badge.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
                _badgeTexts[i].Text = badge;
            }

            content.Measure(new Size(LabelWidth, double.PositiveInfinity));
            Canvas.SetTop(content, _contentCentreY[i] - content.DesiredSize.Height / 2);
        }
        RenderCentre(shown, shownIndex, windowCount);
    }

    /// <summary>Centre preview: app name, thumbnail box, title, "‹ n / m ›", stacked and centred in the disc.</summary>
    private void RenderCentre(AppWindow? shown, int shownIndex, int windowCount)
    {
        var hasShown = shown is null ? Visibility.Collapsed : Visibility.Visible;
        // The shown window's own app, so the More slice names the real app instead of "More".
        // shortcut: no letter-spacing (WPF TextBlock has none; 0.06em is under 1 px at 11 px); upgrade = draw with FormattedText/Glyphs if the owner wants it visible.
        CentreName.Text = shown?.AppName.ToUpperInvariant() ?? "";
        CentreName.Visibility = hasShown;
        ThumbBox.Visibility = hasShown;
        CentreTitle.Text = shown?.Title ?? "Aim at an app";
        string position = shown is null ? "" : WindowPosition.Text(shownIndex, windowCount);
        CentrePosition.Text = position;
        CentrePosition.Visibility = position.Length == 0 ? Visibility.Collapsed : Visibility.Visible;

        // Place the stack ourselves so the thumbnail box's position is known right now, without a layout pass.
        CentreStack.Measure(new Size(CentreStack.Width, double.PositiveInfinity));
        double c = SizeDip / 2;
        double top = c - CentreStack.DesiredSize.Height / 2;
        Canvas.SetLeft(CentreStack, c - CentreStack.Width / 2);
        Canvas.SetTop(CentreStack, top);
        _thumbBoxLeftDip = c - ThumbBoxWidth / 2;
        _thumbBoxTopDip = top + (shown is null ? 0 : CentreName.DesiredSize.Height) + ThumbBox.Margin.Top;

        _shownHandle = shown?.Handle ?? IntPtr.Zero;
        if (IsVisible) UpdateThumbnail();
    }

    /// <summary>Puts the live thumbnail over the box's inside (within its 1 px border), in physical screen pixels.</summary>
    private void UpdateThumbnail()
    {
        if (!_placed || _thumbnail is null) return;
        int Px(double dip) => (int)Math.Round(dip * _scale);
        var inner = new Native.RECT
        {
            Left = _leftPx + Px(_thumbBoxLeftDip + ThumbBoxBorder),
            Top = _topPx + Px(_thumbBoxTopDip + ThumbBoxBorder),
            Right = _leftPx + Px(_thumbBoxLeftDip + ThumbBoxWidth - ThumbBoxBorder),
            Bottom = _topPx + Px(_thumbBoxTopDip + ThumbBoxHeight - ThumbBoxBorder),
        };
        _thumbnail.Show(_shownHandle, inner);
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
        (_leftPx, _topPx, _scale, _placed) = (left, top, scale, true);
        UpdateThumbnail();
        if (wasHidden) PlayOpenAnimation();
    }
}
