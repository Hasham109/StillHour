using System.Globalization;
using FullScreenTime.Windows.Models;
using FullScreenTime.Windows.Services;
using Xunit;

namespace FullScreenTime.Tests;

public sealed class ClockServiceTests
{
    [Fact]
    public void Format_12HourWithoutSeconds_FormatsCleanTimeAndDate()
    {
        var dt = new DateTime(2026, 12, 31, 22, 42, 19);
        var ukCulture = CultureInfo.GetCultureInfo("en-GB");

        ClockSnapshot snapshot = ClockService.Format(dt, use24HourFormat: false, showSeconds: false, culture: ukCulture);

        Assert.Equal("10:42", snapshot.TimeDigits);
        Assert.Equal("PM", snapshot.TimePeriod, ignoreCase: true);
        Assert.True(snapshot.HasPeriod);
        Assert.Contains("Thursday", snapshot.DateText);
        Assert.Contains("31", snapshot.DateText);
        Assert.Contains("December", snapshot.DateText);
        Assert.Contains("2026", snapshot.DateText);
    }

    [Fact]
    public void Format_12HourWithSeconds_IncludesSeconds()
    {
        var dt = new DateTime(2026, 12, 31, 9, 5, 7);
        var usCulture = CultureInfo.GetCultureInfo("en-US");

        ClockSnapshot snapshot = ClockService.Format(dt, use24HourFormat: false, showSeconds: true, culture: usCulture);

        Assert.Equal("9:05:07", snapshot.TimeDigits);
        Assert.Equal("AM", snapshot.TimePeriod);
        Assert.Equal("Thursday, December 31, 2026", snapshot.DateText);
    }

    [Fact]
    public void Format_24HourWithAndWithoutSeconds_OmitsPeriodAndPadsHours()
    {
        var dt = new DateTime(2026, 12, 31, 0, 5, 9);
        var usCulture = CultureInfo.GetCultureInfo("en-US");

        ClockSnapshot withoutSeconds = ClockService.Format(dt, use24HourFormat: true, showSeconds: false, culture: usCulture);
        ClockSnapshot withSeconds = ClockService.Format(dt, use24HourFormat: true, showSeconds: true, culture: usCulture);

        Assert.Equal("00:05", withoutSeconds.TimeDigits);
        Assert.Equal(string.Empty, withoutSeconds.TimePeriod);
        Assert.False(withoutSeconds.HasPeriod);

        Assert.Equal("00:05:09", withSeconds.TimeDigits);
        Assert.Equal(string.Empty, withSeconds.TimePeriod);
    }

    [Fact]
    public void Format_CultureWithoutAmPmDesignators_FallsBackToAmPmIn12HourMode()
    {
        var customCulture = (CultureInfo)CultureInfo.GetCultureInfo("en-GB").Clone();
        customCulture.DateTimeFormat.AMDesignator = string.Empty;
        customCulture.DateTimeFormat.PMDesignator = string.Empty;
        customCulture.DateTimeFormat.LongDatePattern = "d MMMM yyyy";

        var dt = new DateTime(2026, 12, 31, 22, 42, 0);
        ClockSnapshot snapshot = ClockService.Format(dt, use24HourFormat: false, showSeconds: false, culture: customCulture);

        Assert.Equal("10:42", snapshot.TimeDigits);
        Assert.Equal("PM", snapshot.TimePeriod);
        Assert.Equal("Thursday, 31 December 2026", snapshot.DateText);
    }

    [Fact]
    public void Format_AcrossMidnight_UpdatesWeekdayAndDate()
    {
        var beforeMidnight = new DateTime(2026, 12, 31, 23, 59, 59);
        var afterMidnight = new DateTime(2027, 1, 1, 0, 0, 0);
        var usCulture = CultureInfo.GetCultureInfo("en-US");

        ClockSnapshot s1 = ClockService.Format(beforeMidnight, use24HourFormat: true, showSeconds: false, culture: usCulture);
        ClockSnapshot s2 = ClockService.Format(afterMidnight, use24HourFormat: true, showSeconds: false, culture: usCulture);

        Assert.Equal("Thursday, December 31, 2026", s1.DateText);
        Assert.Equal("Friday, January 1, 2027", s2.DateText);
    }

    [Fact]
    public void CalculateNextTickDelay_AlignsToNextMinuteOrSecondBoundary()
    {
        var now = new DateTime(2026, 12, 31, 10, 42, 15, 250);

        TimeSpan minuteDelay = ClockService.CalculateNextTickDelay(now, showSeconds: false);
        TimeSpan secondDelay = ClockService.CalculateNextTickDelay(now, showSeconds: true);

        // 44.75s remaining + 20ms boundary buffer = 44770ms
        Assert.InRange(minuteDelay.TotalMilliseconds, 44750, 44800);
        // 0.75s remaining + 20ms boundary buffer = 770ms
        Assert.InRange(secondDelay.TotalMilliseconds, 750, 800);
    }
}
