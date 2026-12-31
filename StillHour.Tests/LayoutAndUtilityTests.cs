using System.Globalization;
using StillHour.Windows.Converters;
using StillHour.Windows.Models;
using StillHour.Windows.Services;
using Xunit;

namespace StillHour.Tests;

public sealed class LayoutAndUtilityTests
{
    [Theory]
    [InlineData(460, 320, false, false)]
    [InlineData(460, 320, false, true)]
    [InlineData(1280, 720, false, false)]
    [InlineData(1366, 768, false, false)]
    [InlineData(1920, 1080, false, true)]
    [InlineData(2560, 1440, true, false)]
    [InlineData(3440, 1440, true, true)]
    [InlineData(1080, 1920, false, true)]
    public void ResponsiveLayout_ProducesBoundedReadableMetricsWithoutOverflow(
        double width,
        double height,
        bool use24Hour,
        bool showSeconds)
    {
        ResponsiveLayoutMetrics metrics = ResponsiveLayoutCalculator.Calculate(width, height, use24Hour, showSeconds);

        Assert.InRange(metrics.TimeFontSize, ResponsiveLayoutCalculator.MinTimeFontSize, ResponsiveLayoutCalculator.MaxTimeFontSize);
        Assert.InRange(metrics.DateFontSize, ResponsiveLayoutCalculator.MinDateFontSize, ResponsiveLayoutCalculator.MaxDateFontSize);
        Assert.True(metrics.TimeFontSize > metrics.DateFontSize * 2.0, "Time should remain unmistakably larger than date.");
        Assert.True(metrics.ChromeRowMinHeight >= 44.0, "Top/bottom chrome rows must reserve room so battery never collides with time.");

        // Ensure combined center stack fits safely between top and bottom chrome rows.
        double centerAvailableHeight = height - (metrics.SafeInset.Top + metrics.SafeInset.Bottom) - (metrics.ChromeRowMinHeight * 2.0);
        double estimatedClockBlockHeight = (metrics.TimeFontSize * 1.15) + metrics.TimeDateGap + (metrics.DateFontSize * 1.35);
        Assert.True(
            estimatedClockBlockHeight <= Math.Max(centerAvailableHeight, 120.0),
            $"Estimated block height ({estimatedClockBlockHeight:F1}) exceeded center height ({centerAvailableHeight:F1}) at {width}x{height}.");
    }

    [Fact]
    public void BatteryLevelToWidthConverter_ScalesProportionallyAndClamps()
    {
        var converter = new BatteryLevelToWidthConverter { MaxWidth = 25.0 };

        Assert.Equal(0.0, (double)converter.Convert(0.0, typeof(double), "25", CultureInfo.InvariantCulture), 4);
        Assert.Equal(10.5, (double)converter.Convert(0.42, typeof(double), "25", CultureInfo.InvariantCulture), 4);
        Assert.Equal(25.0, (double)converter.Convert(1.0, typeof(double), "25", CultureInfo.InvariantCulture), 4);
        Assert.Equal(25.0, (double)converter.Convert(1.5, typeof(double), "25", CultureInfo.InvariantCulture), 4);
        Assert.Equal(0.0, (double)converter.Convert(-0.2, typeof(double), "25", CultureInfo.InvariantCulture), 4);
        Assert.True((double)converter.Convert(0.01, typeof(double), "25", CultureInfo.InvariantCulture) >= 1.5);
    }

    [Fact]
    public void ResolveMonitor_UsesPreferredWhenAvailableAndFallsBackToPrimary()
    {
        var primary = new MonitorInfo(@"\\.\DISPLAY1", "Display 1 (Primary) · 1920×1080", true, 0, 0, 1920, 1080, 0, 0, 1920, 1040);
        var secondary = new MonitorInfo(@"\\.\DISPLAY2", "Display 2 · 2560×1440", false, 1920, 0, 2560, 1440, 1920, 0, 2560, 1400);
        var monitors = new[] { primary, secondary };

        Assert.Equal(secondary, DisplayMonitorService.ResolveMonitor(monitors, @"\\.\DISPLAY2"));
        Assert.Equal(primary, DisplayMonitorService.ResolveMonitor(monitors, @"\\.\DISPLAY9"));
        Assert.Equal(primary, DisplayMonitorService.ResolveMonitor(monitors, null));
    }

    [Fact]
    public void CalculateEffectiveSizes_ScalesUpOnMaximizeAndPreventsOverflowOnSmallWindow()
    {
        var layout = new InterfaceLayoutSettings
        {
            Time = new ElementLayout { CenterX = 0.5, CenterY = 0.45, Scale = 2.0 },
            Date = new ElementLayout { CenterX = 0.5, CenterY = 0.62, Scale = 1.8 },
            Battery = new ElementLayout { CenterX = 0.92, CenterY = 0.06, Scale = 1.5 },
            Timer = new ElementLayout { CenterX = 0.5, CenterY = 0.78, Scale = 1.6 }
        };

        EffectiveElementSizes small = ResponsiveLayoutCalculator.CalculateEffectiveSizes(460, 320, false, true, layout);
        EffectiveElementSizes normal = ResponsiveLayoutCalculator.CalculateEffectiveSizes(1000, 620, false, true, layout);
        EffectiveElementSizes maximized = ResponsiveLayoutCalculator.CalculateEffectiveSizes(1920, 1040, false, true, layout);

        // Elements grow smoothly as window scales from small -> normal -> maximized
        Assert.True(small.TimeFontSize < normal.TimeFontSize);
        Assert.True(normal.TimeFontSize < maximized.TimeFontSize);
        Assert.True(small.BatteryScale < normal.BatteryScale);
        Assert.True(normal.BatteryScale <= maximized.BatteryScale);
        Assert.True(small.TimerFontSize < maximized.TimerFontSize);

        // Even with 2.0x user scale on a tiny 460x320 window, time stays bounded within viewport width
        Assert.True(small.TimeFontSize * 5.7 <= 460.0);
    }
}
