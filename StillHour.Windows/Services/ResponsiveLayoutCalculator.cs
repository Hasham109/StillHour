using System.Windows;
using StillHour.Windows.Models;

namespace StillHour.Windows.Services;

public readonly record struct ResponsiveLayoutMetrics(
    double TimeFontSize,
    double PeriodFontSize,
    double DateFontSize,
    double TimeDateGap,
    double ClockVerticalOffset,
    Thickness SafeInset,
    double ChromeRowMinHeight,
    double BatteryScale);

public readonly record struct EffectiveElementSizes(
    ResponsiveLayoutMetrics BaseMetrics,
    double TimeFontSize,
    double PeriodFontSize,
    double DateFontSize,
    double BatteryScale,
    double TimerFontSize,
    double TimerCaptionFontSize,
    double DateMaxWidth);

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
        double widthEmFactor = GetWidthEmFactor(use24HourFormat, showSeconds);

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

        // Smoothly scale the battery indicator across compact, normal, maximized, and 4K/ultrawide displays.
        double referenceSpan = Math.Min(width, height * 1.65);
        double batteryScale = Math.Round(Math.Clamp(0.76 + (referenceSpan / 1280.0) * 0.28, 0.85, 1.25), 2);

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

    public static EffectiveElementSizes CalculateEffectiveSizes(
        double viewportWidthDip,
        double viewportHeightDip,
        bool use24HourFormat,
        bool showSeconds,
        InterfaceLayoutSettings layout)
    {
        double width = Math.Max(320.0, viewportWidthDip);
        double height = Math.Max(240.0, viewportHeightDip);

        ResponsiveLayoutMetrics metrics = Calculate(width, height, use24HourFormat, showSeconds);
        double inset = metrics.SafeInset.Left;
        double usableWidth = Math.Max(220.0, width - (inset * 2.0) - 24.0);
        double usableHeight = Math.Max(140.0, height - (inset * 2.0));

        double widthEmFactor = GetWidthEmFactor(use24HourFormat, showSeconds);

        // Clamp custom-scaled sizes against the live viewport so resizing/restoring never clips widgets off-screen.
        double maxAllowedTime = Math.Max(MinTimeFontSize, Math.Min((usableWidth / widthEmFactor) * 1.08, usableHeight * 0.68));
        double timeFontSize = Math.Round(Math.Clamp(metrics.TimeFontSize * layout.Time.Scale, 24.0, Math.Min(360.0, maxAllowedTime)), 1);
        double periodFontSize = Math.Round(Math.Clamp(timeFontSize * 0.36, 12.0, 130.0), 1);

        double maxAllowedDate = Math.Max(MinDateFontSize, Math.Min(usableWidth / 10.5, usableHeight * 0.22));
        double dateFontSize = Math.Round(Math.Clamp(metrics.DateFontSize * layout.Date.Scale, 12.0, Math.Min(96.0, maxAllowedDate)), 1);

        double maxAllowedBatteryScale = Math.Clamp(usableWidth / 200.0, 0.70, 2.50);
        double batteryScale = Math.Round(Math.Clamp(metrics.BatteryScale * layout.Battery.Scale, 0.55, maxAllowedBatteryScale), 2);

        double baseTimerFont = Math.Clamp(metrics.TimeFontSize * 0.34, 28.0, 74.0);
        double maxAllowedTimer = Math.Max(22.0, Math.Min(usableWidth / 3.4, usableHeight * 0.45));
        double timerFontSize = Math.Round(Math.Clamp(baseTimerFont * layout.Timer.Scale, 20.0, Math.Min(180.0, maxAllowedTimer)), 1);
        double timerCaptionFontSize = Math.Round(Math.Clamp(timerFontSize * 0.28, 11.5, 28.0), 1);

        double dateMaxWidth = Math.Max(220.0, usableWidth);

        return new EffectiveElementSizes(
            BaseMetrics: metrics,
            TimeFontSize: timeFontSize,
            PeriodFontSize: periodFontSize,
            DateFontSize: dateFontSize,
            BatteryScale: batteryScale,
            TimerFontSize: timerFontSize,
            TimerCaptionFontSize: timerCaptionFontSize,
            DateMaxWidth: dateMaxWidth);
    }

    private static double GetWidthEmFactor(bool use24HourFormat, bool showSeconds) =>
        (use24HourFormat, showSeconds) switch
        {
            (true, false) => 3.7,   // e.g. "23:58"
            (false, false) => 4.3,  // e.g. "12:58 PM"
            (true, true) => 4.9,    // e.g. "23:58:58"
            (false, true) => 5.7    // e.g. "12:58:58 PM"
        };

    private static double RoundTo4(double value) => Math.Round(value / 4.0) * 4.0;
}
