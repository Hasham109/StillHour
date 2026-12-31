namespace StillHour.Windows.Models;

public enum ClockFontStyle
{
    ModernSans,
    SevenSegment,
    SevenSegmentSlanted,
    Industrial,
    Monospace,
    ClassicSerif,
    Geometric
}

public sealed record ClockFontOption(
    ClockFontStyle Style,
    string DisplayName,
    string FontFamilyName,
    bool IsSevenSegment,
    double SlantDegrees)
{
    public override string ToString() => DisplayName;
}

/// <summary>
/// Curated offline clock font presets using native Windows typefaces and custom vector 7-segment LED rendering.
/// </summary>
public static class ClockFontCatalog
{
    public static IReadOnlyList<ClockFontOption> All { get; } =
    [
        new ClockFontOption(
            ClockFontStyle.ModernSans,
            "Modern Sans",
            "Segoe UI Variable Display, Segoe UI Variable, Segoe UI",
            IsSevenSegment: false,
            SlantDegrees: 0.0),

        new ClockFontOption(
            ClockFontStyle.SevenSegment,
            "7-Segment Digital",
            "Segoe UI Variable Text, Segoe UI",
            IsSevenSegment: true,
            SlantDegrees: 0.0),

        new ClockFontOption(
            ClockFontStyle.SevenSegmentSlanted,
            "7-Segment Retro Slanted",
            "Segoe UI Variable Text, Segoe UI",
            IsSevenSegment: true,
            SlantDegrees: 7.5),

        new ClockFontOption(
            ClockFontStyle.Industrial,
            "Industrial DIN (Bahnschrift)",
            "Bahnschrift, Segoe UI",
            IsSevenSegment: false,
            SlantDegrees: 0.0),

        new ClockFontOption(
            ClockFontStyle.Monospace,
            "Monospace (Consolas)",
            "Cascadia Mono, Consolas, Lucida Console",
            IsSevenSegment: false,
            SlantDegrees: 0.0),

        new ClockFontOption(
            ClockFontStyle.ClassicSerif,
            "Editorial Serif (Sitka)",
            "Sitka Display, Georgia, Times New Roman",
            IsSevenSegment: false,
            SlantDegrees: 0.0),

        new ClockFontOption(
            ClockFontStyle.Geometric,
            "Geometric (Century Gothic)",
            "Century Gothic, Trebuchet MS, Segoe UI",
            IsSevenSegment: false,
            SlantDegrees: 0.0)
    ];

    public static ClockFontOption GetOption(ClockFontStyle style) =>
        All.FirstOrDefault(o => o.Style == style) ?? All[0];

    public static ClockFontStyle ParseOrDefault(string? name)
    {
        if (!string.IsNullOrWhiteSpace(name) && Enum.TryParse<ClockFontStyle>(name, ignoreCase: true, out var parsed))
        {
            return parsed;
        }

        return ClockFontStyle.ModernSans;
    }

    public static ClockFontStyle GetNext(ClockFontStyle current)
    {
        for (int i = 0; i < All.Count; i++)
        {
            if (All[i].Style == current)
            {
                return All[(i + 1) % All.Count].Style;
            }
        }

        return All[0].Style;
    }
}
