using System.Windows;

namespace FullScreenTime.Windows.Services;

public readonly record struct ResponsiveLayoutMetrics(
    double TimeFontSize,
    double PeriodFontSize,
    double DateFontSize,
    double TimeDateGap,
    double ClockVerticalOffset,
    Thickness SafeInset,
    double ChromeRowMinHeight,
    double BatteryScale);

/// <summary>
/// Computes bounded, DPI-independent clock typography and spacing across landscape,
/// ultrawide, portrait, and compact window dimensions so elements never clip or collide.
/// </summary>
public static class ResponsiveLayoutCalculator
{
    public const double MinTimeFontSize = 36.0;
    public const double MaxTimeFontSize = 216.0;
    public const double MinDateFontSize = 15.0;
    public const double MaxDateFontSize = 38.0;

    public static ResponsiveLayoutMetrics Calculate(
        double viewportWidthDip,
        double viewportHeightDip,
        bool use24HourFormat,
        bool showSeconds)
    {
        double width = Math.Max(320.0, viewportWidthDip);
        double height = Math.Max(240.0, viewportHeightDip);

        // 4-DIP spacing scale for edge insets and symmetric top/bottom chrome rows.
        double inset = (width < 680 || height < 440) ? 16.0
            : (width < 1024 || height < 620) ? 24.0
            : 32.0;

        double chromeRowHeight = (width < 680 || height < 440) ? 44.0 : 56.0;
        var safeInset = new Thickness(inset);

        double usableWidth = Math.Max(220.0, width - (inset * 2.0) - 32.0);
        double usableCenterHeight = Math.Max(120.0, height - (inset * 2.0) - (chromeRowHeight * 2.0));

        // Conservative worst-case em-width divisors for tabular numerals + optional AM/PM.
        double widthEmFactor = (use24HourFormat, showSeconds) switch
        {
            (true, false) => 3.7,   // e.g. "23:58"
            (false, false) => 4.3,  // e.g. "12:58 PM"
            (true, true) => 4.9,    // e.g. "23:58:58"
            (false, true) => 5.7    // e.g. "12:58:58 PM"
        };

        double maxByWidth = usableWidth / widthEmFactor;
        double maxByHeight = usableCenterHeight * 0.30;

        double timeFontSize = Math.Clamp(Math.Min(maxByWidth, maxByHeight), MinTimeFontSize, MaxTimeFontSize);
        double periodFontSize = Math.Clamp(timeFontSize * 0.36, 14.0, 72.0);

        double dateByTime = timeFontSize * 0.19;
        double dateByWidth = usableWidth / 18.5;
        double dateFontSize = Math.Clamp(Math.Min(dateByTime, dateByWidth), MinDateFontSize, MaxDateFontSize);

        // Snap gap and optical vertical offset to the 4-DIP scale.
        double timeDateGap = RoundTo4(Math.Clamp(timeFontSize * 0.05, 4.0, 12.0));
        double clockVerticalOffset = RoundTo4(Math.Clamp(usableCenterHeight * 0.03, 0.0, 20.0));

        double batteryScale = width >= 1800 ? 1.10
            : width < 560 ? 0.90
            : 1.00;

        return new ResponsiveLayoutMetrics(
            TimeFontSize: Math.Round(timeFontSize, 1),
            PeriodFontSize: Math.Round(periodFontSize, 1),
            DateFontSize: Math.Round(dateFontSize, 1),
            TimeDateGap: timeDateGap,
            ClockVerticalOffset: clockVerticalOffset,
            SafeInset: safeInset,
            ChromeRowMinHeight: chromeRowHeight,
            BatteryScale: batteryScale);
    }

    private static double RoundTo4(double value) => Math.Round(value / 4.0) * 4.0;
}
