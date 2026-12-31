using FullScreenTime.Windows.Models;
using FullScreenTime.Windows.Services;
using Xunit;

namespace FullScreenTime.Tests;

public sealed class TimerServiceTests
{
    [Fact]
    public void Countdown_RunsCompletesOnceAndFormatsCleanly()
    {
        DateTimeOffset now = new(2026, 12, 31, 10, 0, 0, TimeSpan.Zero);
        using var service = new TimerService(dispatcher: null, utcNow: () => now, initialDuration: TimeSpan.FromSeconds(10));

        int completedCount = 0;
        service.CountdownCompleted += (_, _) => completedCount++;

        Assert.Equal("00:10", service.CurrentSnapshot.FormattedTime);
        Assert.Equal(TimerRunState.Idle, service.CurrentSnapshot.State);

        service.Start();
        Assert.Equal(TimerRunState.Running, service.CurrentSnapshot.State);

        // 0.2s elapsed -> 9.8s left -> ceiling shows 00:10
        now = now.AddMilliseconds(200);
        Assert.Equal("00:10", service.RefreshNow().FormattedTime);

        // 3.5s elapsed -> 6.5s left -> ceiling shows 00:07
        now = now.AddMilliseconds(3300);
        Assert.Equal("00:07", service.RefreshNow().FormattedTime);
        Assert.Equal(0, completedCount);

        // Complete at 10s
        now = now.AddSeconds(7);
        TimerSnapshot done = service.RefreshNow();
        Assert.Equal(TimerRunState.Completed, done.State);
        Assert.Equal("00:00", done.FormattedTime);
        Assert.Equal("Time's up", done.StatusLabel);
        Assert.Equal(1, completedCount);

        // Subsequent refreshes must not fire CountdownCompleted again
        now = now.AddSeconds(5);
        service.RefreshNow();
        Assert.Equal(1, completedCount);
    }

    [Fact]
    public void Countdown_PauseResumeAddTimeAndReset_PreserveExactRemaining()
    {
        DateTimeOffset now = new(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);
        using var service = new TimerService(dispatcher: null, utcNow: () => now, initialDuration: TimeSpan.FromSeconds(60));

        service.Start();
        now = now.AddSeconds(15);
        service.Pause();

        Assert.Equal(TimerRunState.Paused, service.CurrentSnapshot.State);
        Assert.Equal("00:45", service.CurrentSnapshot.FormattedTime);

        // Time passes while paused -> remaining does not change
        now = now.AddMinutes(5);
        Assert.Equal("00:45", service.RefreshNow().FormattedTime);

        // Add 1 minute while paused -> 01:45 remaining
        service.AddTime(TimeSpan.FromMinutes(1));
        Assert.Equal("01:45", service.CurrentSnapshot.FormattedTime);

        // Resume and run 5 seconds -> 01:40
        service.Start();
        now = now.AddSeconds(5);
        Assert.Equal("01:40", service.RefreshNow().FormattedTime);

        // Reset restores configured duration (2:00)
        service.Reset();
        Assert.Equal(TimerRunState.Idle, service.CurrentSnapshot.State);
        Assert.Equal("02:00", service.CurrentSnapshot.FormattedTime);
    }

    [Fact]
    public void Stopwatch_CountsUpAcrossHoursAndResets()
    {
        DateTimeOffset now = new(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);
        using var service = new TimerService(dispatcher: null, utcNow: () => now);

        service.SetMode(TimerMode.Stopwatch);
        Assert.Equal("00:00", service.CurrentSnapshot.FormattedTime);
        Assert.True(service.CurrentSnapshot.IsStopwatch);

        service.Start();
        now = now.AddSeconds(75);
        Assert.Equal("01:15", service.RefreshNow().FormattedTime);

        now = now.AddHours(1);
        Assert.Equal("01:01:15", service.RefreshNow().FormattedTime);

        service.Pause();
        now = now.AddSeconds(30);
        Assert.Equal("01:01:15", service.RefreshNow().FormattedTime);

        service.Reset();
        Assert.Equal("00:00", service.CurrentSnapshot.FormattedTime);
        Assert.Equal(TimerRunState.Idle, service.CurrentSnapshot.State);
    }

    [Fact]
    public void ClampDuration_EnforcesMinAndMaxBounds()
    {
        Assert.Equal(TimeSpan.FromSeconds(1), TimerService.ClampDuration(TimeSpan.Zero));
        Assert.Equal(TimeSpan.FromSeconds(1), TimerService.ClampDuration(TimeSpan.FromSeconds(-30)));
        Assert.Equal(TimerService.MaxCountdownDuration, TimerService.ClampDuration(TimeSpan.FromHours(150)));
    }
}
