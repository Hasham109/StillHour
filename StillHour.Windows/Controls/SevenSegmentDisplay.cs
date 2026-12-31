using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace StillHour.Windows.Controls;

/// <summary>
/// Hardware-inspired WPF vector 7-segment LED display control.
/// Renders crisp chamfered hexagonal segments, faint unlit ghost segments, beveled colons,
/// adjustable segment thickness via FontWeight, and optional forward digital slant with zero blurriness.
/// </summary>
public sealed class SevenSegmentDisplay : FrameworkElement
{
    private static readonly Brush DefaultLitBrush = CreateFrozenBrush(0xFF, 0xF5, 0xF5, 0xF5);
    private static readonly Brush DefaultGhostBrush = CreateFrozenBrush(0xFF, 0x13, 0x13, 0x13);

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty DigitHeightProperty =
        DependencyProperty.Register(
            nameof(DigitHeight),
            typeof(double),
            typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(
                110.0,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ForegroundProperty =
        DependencyProperty.Register(
            nameof(Foreground),
            typeof(Brush),
            typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(
                DefaultLitBrush,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty GhostBrushProperty =
        DependencyProperty.Register(
            nameof(GhostBrush),
            typeof(Brush),
            typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(
                DefaultGhostBrush,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SlantDegreesProperty =
        DependencyProperty.Register(
            nameof(SlantDegrees),
            typeof(double),
            typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(
                0.0,
                FrameworkPropertyMetadataOptions.AffectsMeasure | FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty SegmentWeightProperty =
        DependencyProperty.Register(
            nameof(SegmentWeight),
            typeof(FontWeight),
            typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(
                FontWeights.SemiBold,
                FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty AnimateColonProperty =
        DependencyProperty.Register(
            nameof(AnimateColon),
            typeof(bool),
            typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(
                true,
                FrameworkPropertyMetadataOptions.AffectsRender,
                OnAnimateColonChanged));

    private static readonly DependencyProperty ColonOpacityProperty =
        DependencyProperty.Register(
            nameof(ColonOpacity),
            typeof(double),
            typeof(SevenSegmentDisplay),
            new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

    private Storyboard? _colonPulseStoryboard;

    public SevenSegmentDisplay()
    {
        Loaded += (_, _) => UpdateColonPulse();
        Unloaded += (_, _) => StopColonPulse();
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public double DigitHeight
    {
        get => (double)GetValue(DigitHeightProperty);
        set => SetValue(DigitHeightProperty, value);
    }

    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    public Brush GhostBrush
    {
        get => (Brush)GetValue(GhostBrushProperty);
        set => SetValue(GhostBrushProperty, value);
    }

    public double SlantDegrees
    {
        get => (double)GetValue(SlantDegreesProperty);
        set => SetValue(SlantDegreesProperty, value);
    }

    public FontWeight SegmentWeight
    {
        get => (FontWeight)GetValue(SegmentWeightProperty);
        set => SetValue(SegmentWeightProperty, value);
    }

    public bool AnimateColon
    {
        get => (bool)GetValue(AnimateColonProperty);
        set => SetValue(AnimateColonProperty, value);
    }

    private double ColonOpacity
    {
        get => (double)GetValue(ColonOpacityProperty);
        set => SetValue(ColonOpacityProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double h = Math.Max(14.0, DigitHeight);
        double normalizedW = SevenSegmentGlyphs.MeasureNormalizedWidth(Text, SlantDegrees);
        return new Size(Math.Ceiling(normalizedW * h), Math.Ceiling(h));
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);

        string text = Text;
        if (string.IsNullOrEmpty(text))
        {
            return;
        }

        double h = Math.Max(14.0, DigitHeight);
        double slantDeg = Math.Clamp(SlantDegrees, -20.0, 20.0);
        double slantTan = Math.Tan(slantDeg * Math.PI / 180.0);

        // Apply optional crisp digital slant while shifting x so slanted tops stay inside the measured bounding box.
        bool hasSlant = Math.Abs(slantDeg) > 0.01;
        if (hasSlant)
        {
            double offsetX = slantTan > 0 ? slantTan * h : 0.0;
            dc.PushTransform(new MatrixTransform(1.0, 0.0, -slantTan, 1.0, offsetX, 0.0));
        }

        double thicknessRatio = GetThicknessRatio(SegmentWeight);
        double t = Math.Max(1.6, h * thicknessRatio);
        double gap = Math.Max(0.8, t * 0.22);

        double digitW = h * SevenSegmentGlyphs.DigitWidthRatio;
        double colonW = h * SevenSegmentGlyphs.ColonWidthRatio;
        double spaceW = h * SevenSegmentGlyphs.SpaceWidthRatio;
        double charGap = h * SevenSegmentGlyphs.CharacterGapRatio;

        Brush lit = Foreground ?? DefaultLitBrush;
        Brush ghost = GhostBrush ?? DefaultGhostBrush;

        double x = 0.0;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];

            if (c == ':')
            {
                DrawColon(dc, x, colonW, h, t, lit, ColonOpacity);
                x += colonW;
            }
            else if (c == ' ')
            {
                x += spaceW;
            }
            else
            {
                SevenSegmentMask mask = SevenSegmentGlyphs.GetMask(c);
                DrawDigitCell(dc, x, digitW, h, t, gap, mask, lit, ghost);
                x += digitW;
            }

            if (i < text.Length - 1)
            {
                x += charGap;
            }
        }

        if (hasSlant)
        {
            dc.Pop();
        }
    }

    private static double GetThicknessRatio(FontWeight weight)
    {
        if (weight.ToOpenTypeWeight() <= FontWeights.Light.ToOpenTypeWeight())
        {
            return 0.082;
        }

        if (weight.ToOpenTypeWeight() <= FontWeights.Normal.ToOpenTypeWeight())
        {
            return 0.102;
        }

        return 0.122;
    }

    private static void DrawColon(DrawingContext dc, double x, double cellW, double h, double t, Brush lit, double opacity)
    {
        double dotSize = Math.Clamp(t * 1.02, 2.5, cellW * 0.72);
        double cx = x + (cellW / 2.0);
        double topCy = h * 0.31;
        double botCy = h * 0.69;
        double r = dotSize / 2.0;

        bool pushed = opacity < 0.999;
        if (pushed)
        {
            dc.PushOpacity(Math.Clamp(opacity, 0.25, 1.0));
        }

        dc.DrawGeometry(lit, null, CreateBeveledDot(cx, topCy, r));
        dc.DrawGeometry(lit, null, CreateBeveledDot(cx, botCy, r));

        if (pushed)
        {
            dc.Pop();
        }
    }

    private static void OnAnimateColonChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SevenSegmentDisplay display)
        {
            display.UpdateColonPulse();
        }
    }

    private void UpdateColonPulse()
    {
        if (!AnimateColon || !IsLoaded || !SystemParameters.ClientAreaAnimation)
        {
            StopColonPulse();
            return;
        }

        if (_colonPulseStoryboard is not null)
        {
            return;
        }

        var pulse = new DoubleAnimation(1.0, 0.34, TimeSpan.FromMilliseconds(1000))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };

        var sb = new Storyboard();
        Storyboard.SetTarget(pulse, this);
        Storyboard.SetTargetProperty(pulse, new PropertyPath(ColonOpacityProperty));
        sb.Children.Add(pulse);
        _colonPulseStoryboard = sb;
        sb.Begin();
    }

    private void StopColonPulse()
    {
        _colonPulseStoryboard?.Stop();
        _colonPulseStoryboard = null;
        BeginAnimation(ColonOpacityProperty, null);
        ColonOpacity = 1.0;
    }

    private static void DrawDigitCell(
        DrawingContext dc,
        double x,
        double w,
        double h,
        double t,
        double gap,
        SevenSegmentMask activeMask,
        Brush lit,
        Brush ghost)
    {
        double halfT = t / 2.0;
        double midY = h / 2.0;

        // Horizontal segments A (top), G (middle), D (bottom)
        DrawSegment(dc, CreateHorizontalSegment(x + halfT + gap, x + w - halfT - gap, halfT, t), activeMask.HasFlag(SevenSegmentMask.A), lit, ghost);
        DrawSegment(dc, CreateHorizontalSegment(x + halfT + gap, x + w - halfT - gap, midY, t), activeMask.HasFlag(SevenSegmentMask.G), lit, ghost);
        DrawSegment(dc, CreateHorizontalSegment(x + halfT + gap, x + w - halfT - gap, h - halfT, t), activeMask.HasFlag(SevenSegmentMask.D), lit, ghost);

        // Vertical segments F (top-left), B (top-right), E (bottom-left), C (bottom-right)
        DrawSegment(dc, CreateVerticalSegment(x + halfT, halfT + gap, midY - gap, t), activeMask.HasFlag(SevenSegmentMask.F), lit, ghost);
        DrawSegment(dc, CreateVerticalSegment(x + w - halfT, halfT + gap, midY - gap, t), activeMask.HasFlag(SevenSegmentMask.B), lit, ghost);
        DrawSegment(dc, CreateVerticalSegment(x + halfT, midY + gap, h - halfT - gap, t), activeMask.HasFlag(SevenSegmentMask.E), lit, ghost);
        DrawSegment(dc, CreateVerticalSegment(x + w - halfT, midY + gap, h - halfT - gap, t), activeMask.HasFlag(SevenSegmentMask.C), lit, ghost);
    }

    private static void DrawSegment(DrawingContext dc, Geometry geometry, bool isOn, Brush lit, Brush ghost)
    {
        dc.DrawGeometry(isOn ? lit : ghost, null, geometry);
    }

    private static StreamGeometry CreateHorizontalSegment(double x1, double x2, double cy, double t)
    {
        double halfT = t / 2.0;
        double bevel = Math.Min(halfT, Math.Max(0.5, (x2 - x1) * 0.25));

        var g = new StreamGeometry();
        using (StreamGeometryContext ctx = g.Open())
        {
            ctx.BeginFigure(new Point(x1, cy), isFilled: true, isClosed: true);
            ctx.LineTo(new Point(x1 + bevel, cy - halfT), isStroked: false, isSmoothJoin: false);
            ctx.LineTo(new Point(x2 - bevel, cy - halfT), isStroked: false, isSmoothJoin: false);
            ctx.LineTo(new Point(x2, cy), isStroked: false, isSmoothJoin: false);
            ctx.LineTo(new Point(x2 - bevel, cy + halfT), isStroked: false, isSmoothJoin: false);
            ctx.LineTo(new Point(x1 + bevel, cy + halfT), isStroked: false, isSmoothJoin: false);
        }

        g.Freeze();
        return g;
    }

    private static StreamGeometry CreateVerticalSegment(double cx, double y1, double y2, double t)
    {
        double halfT = t / 2.0;
        double bevel = Math.Min(halfT, Math.Max(0.5, (y2 - y1) * 0.25));

        var g = new StreamGeometry();
        using (StreamGeometryContext ctx = g.Open())
        {
            ctx.BeginFigure(new Point(cx, y1), isFilled: true, isClosed: true);
            ctx.LineTo(new Point(cx + halfT, y1 + bevel), isStroked: false, isSmoothJoin: false);
            ctx.LineTo(new Point(cx + halfT, y2 - bevel), isStroked: false, isSmoothJoin: false);
            ctx.LineTo(new Point(cx, y2), isStroked: false, isSmoothJoin: false);
            ctx.LineTo(new Point(cx - halfT, y2 - bevel), isStroked: false, isSmoothJoin: false);
            ctx.LineTo(new Point(cx - halfT, y1 + bevel), isStroked: false, isSmoothJoin: false);
        }

        g.Freeze();
        return g;
    }

    private static StreamGeometry CreateBeveledDot(double cx, double cy, double r)
    {
        double cut = r * 0.35;
        var g = new StreamGeometry();
        using (StreamGeometryContext ctx = g.Open())
        {
            ctx.BeginFigure(new Point(cx - r + cut, cy - r), isFilled: true, isClosed: true);
            ctx.LineTo(new Point(cx + r - cut, cy - r), isStroked: false, isSmoothJoin: false);
            ctx.LineTo(new Point(cx + r, cy - r + cut), isStroked: false, isSmoothJoin: false);
            ctx.LineTo(new Point(cx + r, cy + r - cut), isStroked: false, isSmoothJoin: false);
            ctx.LineTo(new Point(cx + r - cut, cy + r), isStroked: false, isSmoothJoin: false);
            ctx.LineTo(new Point(cx - r + cut, cy + r), isStroked: false, isSmoothJoin: false);
            ctx.LineTo(new Point(cx - r, cy + r - cut), isStroked: false, isSmoothJoin: false);
            ctx.LineTo(new Point(cx - r, cy - r + cut), isStroked: false, isSmoothJoin: false);
        }

        g.Freeze();
        return g;
    }

    private static SolidColorBrush CreateFrozenBrush(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
}
