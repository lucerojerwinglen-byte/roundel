using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using WeaponWheel.Core;

namespace WeaponWheel;

/// <summary>The "disc" wheel (ADR 0005): 8 slices, slice 0 at the top, then clockwise.</summary>
public partial class WheelWindow : Window
{
    private const double SizeDip = WheelGeometry.Size, LabelWidth = 96;
    private static readonly Brush TextWhite = Brushes.White;
    private static readonly Brush NumberFaint = Frozen("#47FFFFFF");   // empty slot: white at 28%
    private static readonly Brush NumberTotal = Frozen("#80FFFFFF");   // "/ 7": white at 50%
    private static readonly Brush IconPlaceholderFill = Frozen("#3F3F46");
    private static readonly Brush BadgeFill = Frozen("#F2F4F7");
    private static readonly Brush BadgeText = Frozen("#111318");
    private static readonly double IconBox = SliceLook.IconSize(aimed: true); // fixed icon area: the aimed icon is the biggest (#22)
    private static readonly TimeSpan AimDuration = TimeSpan.FromMilliseconds(160);
    private const double PopGrow = WheelGeometry.PopGrow;
    private const double ArcRadius = WheelGeometry.OuterRadius + 2; // preview: wedge radius + 2
    private const double ThumbBoxWidth = 136, ThumbBoxHeight = 80, ThumbBoxBorder = 1;

    private LiveThumbnail? _thumbnail;
    private IntPtr _shownHandle;           // window shown in the centre preview, or zero
    private double _thumbBoxLeftDip, _thumbBoxTopDip; // the box's top-left inside the wheel, in DIP
    private bool _placed;                  // ShowCentredOn has run at least once
    private int _leftPx, _topPx;           // wheel's top-left on screen, physical pixels
    private double _scale = 1;             // monitor DPI / 96 used for the wheel

    private readonly Geometry[] _popWedgeShapes = new Geometry[8]; // aimed wedge: outer radius + 6 (#22)
    private readonly Geometry[] _popEdgeShapes = new Geometry[8];  // bright arc just inside its outer edge (#22)
    private readonly Geometry[] _arcShapes = new Geometry[8];
    private readonly Geometry[] _popArcShapes = new Geometry[8]; // current-app arc when its slice is aimed: just outside the popped wedge (#22)
    private readonly TranslateTransform _arcShift = new();
    private int _lastArcPop = -2;          // slice whose current-app arc is popped out, -1 none, -2 = just opened
    private readonly TranslateTransform[] _shifts = new TranslateTransform[8]; // each slice's content pop offset (#22)
    private readonly Grid[] _iconHolders = new Grid[8];
    private int _lastAim = -2;             // aim last rendered; -2 = wheel just opened, snap without animating
    private readonly StackPanel[] _contents = new StackPanel[8];
    private readonly Image[] _icons = new Image[8];
    private readonly Border[] _placeholders = new Border[8];
    private readonly TextBlock[] _moreGlyphs = new TextBlock[8];
    private readonly Border[] _badges = new Border[8];
    private readonly Border[] _pinMarks = new Border[8]; // corner pin on pinned slices (#21)
    private readonly TextBlock[] _badgeTexts = new TextBlock[8];
    private readonly TextBlock[] _numbers = new TextBlock[8]; // "3 / 7" under the icon
    private readonly Run[] _numberMain = new Run[8], _numberRest = new Run[8];
    private readonly double[] _contentCentreY = new double[8];

    private static readonly Geometry PinGeometry = Geometry.Parse("M8 2h8l-1.5 2.5V10l3.5 3.5V16H6v-2.5L9.5 10V4.5z M11 16h2v5.5L12 23l-1-1.5z");

    private static Brush Frozen(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }

    public WheelWindow()
    {
        InitializeComponent();
        ((System.Windows.Media.Effects.DropShadowEffect)SelectedWedge.Effect).BlurRadius = WheelGeometry.GlowRadius;
        CurrentArc.RenderTransform = _arcShift;
        BuildSliceShapes();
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
        IsVisibleChanged += (_, _) => { if (!IsVisible) { _thumbnail?.Hide(); _lastAim = _lastArcPop = -2; } };
        Closing += (_, _) => _thumbnail?.Dispose();
    }

    /// <summary>Builds the dividers, the 8 selectable wedge/arc shapes and the slice contents once; Render only picks shapes and sets text.</summary>
    private void BuildSliceShapes()
    {
        double c = SizeDip / 2;
        var dividers = new StreamGeometry();
        using (var ctx = dividers.Open())
            for (int i = 0; i < 8; i++)
            {
                double edge = WheelGeometry.CentreAngle(i) - 22.5; // preview: dividers on the slice edges, hub to rim
                var (from, to) = WheelGeometry.DividerSpan(); // #22: shorter than hub-to-rim
                ctx.BeginFigure(PointAt(c, from, edge), false, false);
                ctx.LineTo(PointAt(c, to, edge), true, false);
            }
        dividers.Freeze();
        Dividers.Data = dividers;

        for (int i = 0; i < 8; i++)
        {
            double start = WheelGeometry.CentreAngle(i) - 22.5, end = start + 45;
            _popWedgeShapes[i] = WedgeGeometry(c, start, end, WheelGeometry.OuterRadius + PopGrow);
            _popEdgeShapes[i] = ArcGeometry(c, start + 1.5, end - 1.5, WheelGeometry.OuterRadius + PopGrow - 4); // #22: 1.5 degrees in, 4 px inside the edge
            _arcShapes[i] = ArcGeometry(c, start + 3, end - 3, ArcRadius); // preview: 3 degrees in from each edge
            _popArcShapes[i] = ArcGeometry(c, start + 3, end - 3, WheelGeometry.OuterRadius + PopGrow + 2); // #22: the popped wedge's edge + 2

            // ContentOffset (196, pinned by tests) is centred for the old 128 hub; push it out to the middle of the ring.
            double push = (WheelGeometry.InnerRadius + WheelGeometry.OuterRadius) / 2 / WheelGeometry.ContentRadius;
            var (ox, oy) = WheelGeometry.ContentOffset(i);
            (ox, oy) = (ox * push, oy * push);
            _contents[i] = BuildSliceContent(i);
            _shifts[i] = new TranslateTransform();
            _contents[i].RenderTransform = _shifts[i];
            Canvas.SetLeft(_contents[i], c + ox - LabelWidth / 2);
            _contentCentreY[i] = c + oy;
            SliceContents.Children.Add(_contents[i]);
        }
    }

    /// <summary>One slice's content: a fixed 54x54 icon area holding the icon box (46, or 54 when aimed, #22) with a badge, above the slot number.</summary>
    private StackPanel BuildSliceContent(int i)
    {
        _icons[i] = new Image { Stretch = Stretch.Uniform };
        RenderOptions.SetBitmapScalingMode(_icons[i], BitmapScalingMode.HighQuality);
        _placeholders[i] = new Border { CornerRadius = new CornerRadius(10), Background = IconPlaceholderFill };
        _moreGlyphs[i] = new TextBlock
        {
            Text = "\u22EF", // "⋯"
            FontSize = 28,
            FontWeight = FontWeights.Bold,
            Foreground = TextWhite,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        // The icon box's size animates; its children (icon, badge, pin) follow its corners.
        var iconBox = new Grid { Width = SliceLook.IconSize(false), Height = SliceLook.IconSize(false), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        _iconHolders[i] = iconBox;
        iconBox.Children.Add(_placeholders[i]);
        iconBox.Children.Add(_icons[i]);
        iconBox.Children.Add(_moreGlyphs[i]);

        _badgeTexts[i] = new TextBlock
        {
            FontSize = 11,
            FontWeight = FontWeights.Bold,
            Foreground = BadgeText,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        _badges[i] = new Border
        {
            Height = 18,
            MinWidth = 18,
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(5, 0, 5, 0),
            Background = BadgeFill,
            Child = _badgeTexts[i],
        };
        // A Canvas never clips, so the badge can hang off the icon's top-right corner (preview: right -8, top -7).
        var corners = new Canvas();
        iconBox.Children.Add(corners);
        var iconArea = new Grid { Width = IconBox, Height = IconBox, HorizontalAlignment = HorizontalAlignment.Center };
        iconArea.Children.Add(iconBox);
        corners.Children.Add(_badges[i]);
        // Corner pin (#21): on the top-left, so it never fights the badge on the top-right.
        _pinMarks[i] = new Border
        {
            Width = 20,
            Height = 20,
            CornerRadius = new CornerRadius(10),
            Background = BadgeFill,
            Visibility = Visibility.Collapsed,
            Effect = new System.Windows.Media.Effects.DropShadowEffect { BlurRadius = 4, ShadowDepth = 1, Opacity = 0.35 },
            Child = new Path { Width = 13, Height = 13, Stretch = Stretch.Uniform, Fill = BadgeText, Data = PinGeometry },
        };
        corners.Children.Add(_pinMarks[i]);
        Canvas.SetLeft(_pinMarks[i], -9);
        Canvas.SetTop(_pinMarks[i], -8);
        Canvas.SetRight(_badges[i], -8);
        Canvas.SetTop(_badges[i], -7);

        // "3 / 7": the number 16 px bold white, "/ 7" 13 px semibold at 50%. An empty slot: 14 px semibold at 28%.
        _numberMain[i] = new Run();
        _numberRest[i] = new Run { FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = NumberTotal };
        _numbers[i] = new TextBlock
        {
            Margin = new Thickness(0, 6, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Center,
            FontFamily = new FontFamily("Bahnschrift, Segoe UI"),
            FontStretch = FontStretches.Condensed,
            FontWeight = FontWeights.SemiBold,
        };
        _numbers[i].Inlines.Add(_numberMain[i]);
        _numbers[i].Inlines.Add(_numberRest[i]);

        var content = new StackPanel { Width = LabelWidth, IsHitTestVisible = false, Visibility = Visibility.Collapsed };
        content.Children.Add(iconArea);
        content.Children.Add(_numbers[i]);
        return content;
    }

    private static Point PointAt(double c, double r, double deg) =>
        new(c + r * Math.Cos(deg * Math.PI / 180), c + r * Math.Sin(deg * Math.PI / 180));

    private static Geometry WedgeGeometry(double c, double startDeg, double endDeg, double outer)
    {
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(PointAt(c, outer, startDeg), true, true);
            ctx.ArcTo(PointAt(c, outer, endDeg), new Size(outer, outer),
                0, false, SweepDirection.Clockwise, true, false);
            ctx.LineTo(PointAt(c, WheelGeometry.InnerRadius, endDeg), true, false);
            ctx.ArcTo(PointAt(c, WheelGeometry.InnerRadius, startDeg), new Size(WheelGeometry.InnerRadius, WheelGeometry.InnerRadius),
                0, false, SweepDirection.Counterclockwise, true, false);
        }
        geometry.Freeze();
        return geometry;
    }

    private static Geometry ArcGeometry(double c, double startDeg, double endDeg, double radius)
    {
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(PointAt(c, radius, startDeg), false, false);
            ctx.ArcTo(PointAt(c, radius, endDeg), new Size(radius, radius), 0, false, SweepDirection.Clockwise, true, false);
        }
        geometry.Freeze();
        return geometry;
    }

    internal IntPtr Handle => new WindowInteropHelper(this).EnsureHandle();

    /// <param name="currentApp">Slice holding the app that was in front when the wheel opened (SlotLabel.CurrentAppSlice), or -1.</param>
    /// <param name="shown">The window currently shown in the selected slice (Q/E and scroll change it), or null.</param>
    /// <param name="shownIndex">Its 0-based position among the slice's windows.</param>
    /// <param name="windowCount">How many windows the selected slice has.</param>
    /// <param name="pinned">Per slice, whether to draw the corner pin (PinMark.Shows).</param>
    /// <param name="pinMessage">"PINNED TO SLOT n" / "UNPINNED" for the pill in the centre, or null.</param>
    internal void Render(IReadOnlyList<Slice<AppGroup>> slices, int selected, int currentApp, AppWindow? shown, int shownIndex, int windowCount,
        IReadOnlyList<bool> pinned, string? pinMessage)
    {
        bool anySelected = selected >= 0 && selected < slices.Count;
        SelectedWedge.Data = anySelected ? _popWedgeShapes[selected] : null;
        SelectedEdge.Data = anySelected ? _popEdgeShapes[selected] : null;
        int aim = anySelected ? selected : -1;
        bool aimChanged = aim != _lastAim; // Render runs every tick; only restart animations when the aim moved (#22)
        bool animate = aimChanged && _lastAim != -2 && SystemParameters.ClientAreaAnimation;
        _lastAim = aim;
        bool anyArc = currentApp >= 0 && currentApp < SliceLayout.SliceCount;
        int arcPop = anyArc && currentApp == aim ? currentApp : -1;
        if (arcPop != _lastArcPop || aimChanged)
        {
            // The current-app arc rides out with its slice when that slice is aimed (#22).
            _lastArcPop = arcPop;
            var (ax, ay) = arcPop >= 0 ? WheelGeometry.PopOffset(arcPop) : (0.0, 0.0);
            Ease(_arcShift, TranslateTransform.XProperty, ax, animate);
            Ease(_arcShift, TranslateTransform.YProperty, ay, animate);
        }
        CurrentArc.Data = anyArc ? (arcPop >= 0 ? _popArcShapes[currentApp] : _arcShapes[currentApp]) : null;
        CurrentArc.Visibility = anyArc ? Visibility.Visible : Visibility.Collapsed;

        for (int i = 0; i < SliceLayout.SliceCount; i++)
        {
            var content = _contents[i];
            content.Visibility = Visibility.Visible;

            var slice = slices[i];
            bool filled = slice.Apps.Count > 0 || slice.FadedPinKey is not null;

            // Slot number: "3 / 7" (number bold, "/ 7" lighter), or a faint bare number for an empty slot.
            string text = SlotLabel.Text(slices, i);
            int space = text.IndexOf(' ');
            _numberMain[i].Text = space < 0 ? text : text[..space];
            _numberRest[i].Text = space < 0 ? "" : text[space..];
            _numberMain[i].FontSize = filled ? 16 : 14;
            _numberMain[i].FontWeight = filled ? FontWeights.Bold : FontWeights.SemiBold;
            _numberMain[i].Foreground = filled ? TextWhite : NumberFaint;

            if (slice.Apps.Count == 0)
            {
                // Empty slice (nothing) or a pinned app that isn't running (its icon at ~35%, no badge).
                var faded = slice.FadedPinKey is null ? null : AppIcons.For(slice.FadedPinKey);
                _icons[i].Source = faded;
                _icons[i].Opacity = 0.35;
                _icons[i].Visibility = faded is null ? Visibility.Collapsed : Visibility.Visible;
                // A pinned app with no icon still shows the placeholder (faded), so it never looks like an empty slot.
                _placeholders[i].Opacity = 0.35;
                _placeholders[i].Visibility = slice.FadedPinKey is not null && faded is null ? Visibility.Visible : Visibility.Collapsed;
                _moreGlyphs[i].Visibility = Visibility.Collapsed;
                _badges[i].Visibility = Visibility.Collapsed;
                // The number of a faded pin fades with its icon, as in the preview; an empty slot's number is already faint.
                _numbers[i].Opacity = slice.FadedPinKey is null ? 1 : 0.35;
            }
            else
            {
                var app = slice.Apps[0];
                _numbers[i].Opacity = 1;

                // Icons keep their own colours on the selected slice too.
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

            bool showPin = i < pinned.Count && pinned[i];
            _pinMarks[i].Visibility = showPin ? Visibility.Visible : Visibility.Collapsed;
            _pinMarks[i].Opacity = slice.Apps.Count == 0 ? 0.35 : 1; // fades with a faded pin's icon

            if (aimChanged) AimContent(i, i == aim, animate);

            content.Measure(new Size(LabelWidth, double.PositiveInfinity));
            Canvas.SetTop(content, _contentCentreY[i] - content.DesiredSize.Height / 2);
        }
        if (aimChanged) AimWedge(aim, animate);
        string? fadedKey = shown is null && anySelected ? slices[selected].FadedPinKey : null;
        RenderCentre(shown, fadedKey, shownIndex, windowCount, pinMessage);
    }

    /// <summary>Moves a slice's content to (or back from) its popped position and sizes its icon (#22).</summary>
    private void AimContent(int i, bool aimed, bool animate)
    {
        var (x, y) = aimed ? WheelGeometry.PopOffset(i) : (0.0, 0.0);
        double size = SliceLook.IconSize(aimed);
        Ease(_shifts[i], TranslateTransform.XProperty, x, animate);
        Ease(_shifts[i], TranslateTransform.YProperty, y, animate);
        Ease(_iconHolders[i], WidthProperty, size, animate);
        Ease(_iconHolders[i], HeightProperty, size, animate);
    }

    /// <summary>The aimed wedge and its edge start flush with the disc and slide out; no aim hides them (#22).</summary>
    private void AimWedge(int aim, bool animate)
    {
        var (x, y) = aim >= 0 ? WheelGeometry.PopOffset(aim) : (0.0, 0.0);
        WedgeShift.BeginAnimation(TranslateTransform.XProperty, null);
        WedgeShift.BeginAnimation(TranslateTransform.YProperty, null);
        WedgeShift.X = animate ? 0 : x;
        WedgeShift.Y = animate ? 0 : y;
        Ease(WedgeShift, TranslateTransform.XProperty, x, animate);
        Ease(WedgeShift, TranslateTransform.YProperty, y, animate);
    }

    /// <summary>Eases a property to a value over 160 ms (cubic ease-out), or sets it at once.</summary>
    private static void Ease(IAnimatable target, DependencyProperty property, double to, bool animate)
    {
        if (animate)
        {
            target.BeginAnimation(property, new DoubleAnimation { To = to, Duration = AimDuration, EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
            return;
        }
        target.BeginAnimation(property, null);
        ((DependencyObject)target).SetValue(property, to);
    }

    /// <summary>Centre preview: app name, title, thumbnail box, "‹ n / m ›", stacked and centred in the disc.</summary>
    private void RenderCentre(AppWindow? shown, string? fadedPinKey, int shownIndex, int windowCount, string? pinMessage)
    {
        bool hasPill = !string.IsNullOrEmpty(pinMessage);
        PinText.Text = pinMessage ?? "";
        PinPill.Visibility = hasPill ? Visibility.Visible : Visibility.Collapsed;
        var hasShown = shown is null ? Visibility.Collapsed : Visibility.Visible;
        bool showName = shown is not null || fadedPinKey is not null; // a faded pin names its app but has no thumbnail
        // The shown window's own app, so the More slice names the real app instead of "More".
        // shortcut: no letter-spacing (the preview has 0.3 px on the name, 1 px on "‹ n / m ›"; WPF TextBlock has none); upgrade = draw with FormattedText/Glyphs if the owner wants it visible.
        var centre = CentreText.For(shown?.AppName, shown?.Title, fadedPinKey);
        CentreName.Text = centre.Name;
        CentreName.Visibility = showName ? Visibility.Visible : Visibility.Collapsed;
        ThumbBox.Visibility = hasShown;
        CentreTitle.Text = centre.Title;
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
        // Pill (its DesiredSize includes its 8 px bottom margin, #21), name, then title (its DesiredSize includes its 8 px top margin), then the box's own 8 px top margin.
        double pillHeight = PinPill.DesiredSize.Height; // 0 when collapsed
        _thumbBoxTopDip = top + pillHeight + (showName ? CentreName.DesiredSize.Height : 0) + CentreTitle.DesiredSize.Height + ThumbBox.Margin.Top;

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
    /// <summary>Runs one full draw while the window is parked offscreen and then hides it again (#36).
    /// The first real open used to pay for creating the window's native handle, loading WPF's drawing code and compiling ours
    /// (up to ~180 ms); doing it once at startup, while idle, moves that cost out of the first Alt+Tab.</summary>
    internal void WarmUp(Action render)
    {
        PrepareOpenAnimation();
        Show(); // still at Left/Top = -10000 from the XAML, so nothing is visible
        render();
        UpdateLayout();
        Hide();
        _lastAim = _lastArcPop = -2; // the warm-up's draw must not count as "the previous aim" for the first real open
    }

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
    /// <summary>Where the wheel is on screen, in physical pixels: its centre and the DPI scale (#35).
    /// The cursor is physical too, so "is the mouse over the ring" must use these, not the DIP sizes.</summary>
    internal (double CentreX, double CentreY, double Scale) ScreenPlacement =>
        (_leftPx + SizeDip * _scale / 2, _topPx + SizeDip * _scale / 2, _scale);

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
