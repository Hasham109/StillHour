namespace StillHour.Windows.Models;

public enum CanvasElementId
{
    Time,
    Date,
    Battery,
    Timer
}

/// <summary>
/// Normalized canvas position (0..1) and relative size scale for a draggable/resizable UI element.
/// Storing normalized coordinates keeps user layouts intact across fullscreen, windowed, and multi-monitor resolutions.
/// </summary>
public sealed class ElementLayout
{
    public const double MinScale = 0.45;
    public const double MaxScale = 2.40;

    public double CenterX { get; set; } = 0.50;
    public double CenterY { get; set; } = 0.50;
    public double Scale { get; set; } = 1.0;

    public ElementLayout Clone() => new()
    {
        CenterX = CenterX,
        CenterY = CenterY,
        Scale = Scale
    };

    public void Sanitize(double defaultX, double defaultY)
    {
        CenterX = double.IsFinite(CenterX) ? Math.Clamp(CenterX, 0.0, 1.0) : defaultX;
        CenterY = double.IsFinite(CenterY) ? Math.Clamp(CenterY, 0.0, 1.0) : defaultY;
        Scale = double.IsFinite(Scale) ? Math.Clamp(Scale, MinScale, MaxScale) : 1.0;
    }
}

/// <summary>
/// Persisted interface layout, element visibility, and calm display customization settings.
/// </summary>
public sealed class InterfaceLayoutSettings
{
    public const double MinBrightness = 0.35;
    public const double MaxBrightness = 1.00;

    private static readonly HashSet<string> AllowedWeights = new(StringComparer.OrdinalIgnoreCase)
    {
        "Light",
        "Normal",
        "Medium",
        "SemiBold"
    };

    public bool UseCustomLayout { get; set; } = false;
    public bool SnapToGuides { get; set; } = true;
    public bool ShowDate { get; set; } = true;
    public bool ShowBattery { get; set; } = true;
    public bool ShowTimer { get; set; } = false;
    public double DisplayBrightness { get; set; } = 1.0;
    public string TimeFontWeight { get; set; } = "SemiBold";
    public string ClockFont { get; set; } = nameof(ClockFontStyle.ModernSans);
    public string ClockMotion { get; set; } = nameof(ClockMotionStyle.SplitFlap);

    public ElementLayout Time { get; set; } = CreateDefaultTime();
    public ElementLayout Date { get; set; } = CreateDefaultDate();
    public ElementLayout Battery { get; set; } = CreateDefaultBattery();
    public ElementLayout Timer { get; set; } = CreateDefaultTimer();

    public static ElementLayout CreateDefaultTime() => new() { CenterX = 0.50, CenterY = 0.44, Scale = 1.0 };
    public static ElementLayout CreateDefaultDate() => new() { CenterX = 0.50, CenterY = 0.58, Scale = 1.0 };
    public static ElementLayout CreateDefaultBattery() => new() { CenterX = 0.40, CenterY = 0.65, Scale = 1.0 };
    public static ElementLayout CreateDefaultTimer() => new() { CenterX = 0.50, CenterY = 0.78, Scale = 1.0 };

    public ElementLayout GetElement(CanvasElementId id) => id switch
    {
        CanvasElementId.Time => Time,
        CanvasElementId.Date => Date,
        CanvasElementId.Battery => Battery,
        CanvasElementId.Timer => Timer,
        _ => Time
    };

    public void ResetPositionsAndScales()
    {
        UseCustomLayout = false;
        Time = CreateDefaultTime();
        Date = CreateDefaultDate();
        Battery = CreateDefaultBattery();
        Timer = CreateDefaultTimer();
    }

    public void Sanitize()
    {
        DisplayBrightness = double.IsFinite(DisplayBrightness)
            ? Math.Clamp(DisplayBrightness, MinBrightness, MaxBrightness)
            : 1.0;

        if (string.IsNullOrWhiteSpace(TimeFontWeight) || !AllowedWeights.Contains(TimeFontWeight))
        {
            TimeFontWeight = "SemiBold";
        }
        else
        {
            TimeFontWeight = TimeFontWeight.ToLowerInvariant() switch
            {
                "light" => "Light",
                "normal" => "Normal",
                "medium" => "Medium",
                _ => "SemiBold"
            };
        }

        ClockFont = ClockFontCatalog.ParseOrDefault(ClockFont).ToString();
        ClockMotion = ClockMotionCatalog.ParseOrDefault(ClockMotion).ToString();

        Time ??= CreateDefaultTime();
        Date ??= CreateDefaultDate();
        Battery ??= CreateDefaultBattery();
        Timer ??= CreateDefaultTimer();

        Time.Sanitize(0.50, 0.45);
        Date.Sanitize(0.50, 0.62);
        Battery.Sanitize(0.92, 0.06);
        Timer.Sanitize(0.50, 0.78);
    }

    public InterfaceLayoutSettings Clone() => new()
    {
        UseCustomLayout = UseCustomLayout,
        SnapToGuides = SnapToGuides,
        ShowDate = ShowDate,
        ShowBattery = ShowBattery,
        ShowTimer = ShowTimer,
        DisplayBrightness = DisplayBrightness,
        TimeFontWeight = TimeFontWeight,
        ClockFont = ClockFont,
        ClockMotion = ClockMotion,
        Time = Time.Clone(),
        Date = Date.Clone(),
        Battery = Battery.Clone(),
        Timer = Timer.Clone()
    };
}
