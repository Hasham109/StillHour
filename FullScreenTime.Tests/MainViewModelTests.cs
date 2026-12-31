using System.IO;
using FullScreenTime.Windows.Models;
using FullScreenTime.Windows.Services;
using FullScreenTime.Windows.ViewModels;
using Xunit;

namespace FullScreenTime.Tests;

public sealed class MainViewModelTests : IDisposable
{
    private readonly string _tempDir;

    private sealed class ThrowingBatteryProvider : IBatteryStatusProvider
    {
        public bool TryGetPowerStatus(out RawPowerStatus status) =>
            throw new InvalidOperationException("Simulated P/Invoke error");
    }

    private sealed class FixedBatteryProvider(RawPowerStatus reading) : IBatteryStatusProvider
    {
        public bool TryGetPowerStatus(out RawPowerStatus status)
        {
            status = reading;
            return true;
        }
    }

    public MainViewModelTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"FullScreenTimeVmTests_{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
    }

    [Fact]
    public void Preferences_UpdateClockImmediatelyAndPersistAutomatically()
    {
        string settingsPath = Path.Combine(_tempDir, "settings.json");
        var fixedNow = new DateTime(2026, 12, 31, 22, 42, 8);
        var settingsService = new SettingsService(settingsPath);
        var clockService = new ClockService(dispatcher: null, localNow: () => fixedNow);
        var batteryService = new BatteryStatusService(new FixedBatteryProvider(new RawPowerStatus(1, 8, 85, 0, uint.MaxValue, uint.MaxValue)));
        var monitorService = new DisplayMonitorService();
        var keepAwakeService = new KeepAwakeService();

        using var vm = new MainViewModel(settingsService, clockService, batteryService, monitorService, keepAwakeService);
        vm.Start();

        // Defaults: 12-hour, seconds off, fullscreen on, always on top off, battery 85% charging
        Assert.False(vm.Use24HourFormat);
        Assert.True(vm.Use12HourFormat);
        Assert.False(vm.ShowSeconds);
        Assert.True(vm.StartInFullScreen);
        Assert.False(vm.AlwaysOnTop);
        Assert.Equal("10:42", vm.TimeDigits);
        Assert.True(vm.HasTimePeriod);
        Assert.Equal("85%", vm.BatteryStatus.DisplayText);
        Assert.True(vm.BatteryStatus.IsCharging);

        // Switch to 24-hour + seconds on
        vm.Use24HourFormat = true;
        vm.ShowSeconds = true;
        vm.AlwaysOnTop = true;
        vm.StartInFullScreen = false;

        Assert.Equal("22:42:08", vm.TimeDigits);
        Assert.False(vm.HasTimePeriod);
        Assert.Equal(string.Empty, vm.FormattedTimePeriod);

        // Reload from disk and verify auto-persistence
        AppSettings reloaded = settingsService.Load();
        Assert.True(reloaded.Use24HourFormat);
        Assert.True(reloaded.ShowSeconds);
        Assert.True(reloaded.AlwaysOnTop);
        Assert.False(reloaded.StartInFullScreen);
    }

    [Fact]
    public void BatteryServiceFailure_NeverInterruptsClockUpdates()
    {
        string settingsPath = Path.Combine(_tempDir, "settings2.json");
        DateTime currentTime = new(2026, 12, 31, 10, 42, 0);

        var settingsService = new SettingsService(settingsPath);
        var clockService = new ClockService(dispatcher: null, localNow: () => currentTime);
        var failingBatteryService = new BatteryStatusService(new ThrowingBatteryProvider());
        var monitorService = new DisplayMonitorService();
        var keepAwakeService = new KeepAwakeService();

        using var vm = new MainViewModel(settingsService, clockService, failingBatteryService, monitorService, keepAwakeService);
        vm.Start();

        Assert.Equal("N/A", vm.BatteryStatus.DisplayText);
        Assert.Equal("10:42", vm.TimeDigits);

        // Advance time and refresh even while battery provider keeps throwing
        currentTime = new DateTime(2026, 12, 31, 10, 43, 0);
        vm.RefreshBatteryNow();
        vm.HandleSystemTimeChanged();

        Assert.Equal("N/A", vm.BatteryStatus.DisplayText);
        Assert.Equal("10:43", vm.TimeDigits);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempDir))
            {
                Directory.Delete(_tempDir, recursive: true);
            }
        }
        catch
        {
            // Ignore cleanup errors.
        }
    }
}
