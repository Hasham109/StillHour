namespace StillHour.Windows.Models;

public enum ClockMotionStyle
{
    SplitFlap,
    RollerSlide,
    CalmFade,
    None
}

public sealed record ClockMotionOption(
    ClockMotionStyle Style,
    string DisplayName,
    string Description)
{
    public override string ToString() => DisplayName;
}

/// <summary>
/// Curated clock digit and status motion presets, from tactile mechanical flip-clock
/// animation to calm minimal crossfades.
/// </summary>
public static class ClockMotionCatalog
{
    public static IReadOnlyList<ClockMotionOption> All { get; } =
    [
        new ClockMotionOption(
            ClockMotionStyle.SplitFlap,
            "Mechanical Split-Flap",
            "Tactile hinged flip cards when digits change"),

        new ClockMotionOption(
            ClockMotionStyle.RollerSlide,
            "Smooth Roller",
            "Silky vertical drum roll on changed digits"),

        new ClockMotionOption(
            ClockMotionStyle.CalmFade,
            "Calm Crossfade",
            "Gentle opacity blend with breathing colon"),

        new ClockMotionOption(
            ClockMotionStyle.None,
            "Still (No Motion)",
            "Instant updates with zero animation")
    ];

    public static ClockMotionOption GetOption(ClockMotionStyle style) =>
        All.FirstOrDefault(o => o.Style == style) ?? All[0];

    public static ClockMotionStyle ParseOrDefault(string? name)
    {
        if (!string.IsNullOrWhiteSpace(name) && Enum.TryParse<ClockMotionStyle>(name, ignoreCase: true, out var parsed))
        {
            return parsed;
        }

        return ClockMotionStyle.SplitFlap;
    }

    public static ClockMotionStyle GetNext(ClockMotionStyle current)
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
