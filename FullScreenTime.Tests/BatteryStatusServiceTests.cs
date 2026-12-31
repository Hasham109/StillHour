using FullScreenTime.Windows.Models;
using FullScreenTime.Windows.Services;
using Xunit;

namespace FullScreenTime.Tests;

public sealed class BatteryStatusServiceTests
{
    private sealed class FakeBatteryProvider : IBatteryStatusProvider
    {
        public bool ShouldSucceed { get; set; } = true;
        public bool ShouldThrow { get; set; }
        public RawPowerStatus NextStatus { get; set; }

        public bool TryGetPowerStatus(out RawPowerStatus status)
        {
            if (ShouldThrow)
            {
                throw new InvalidOperationException("Simulated native failure");
            }

            status = NextStatus;
            return ShouldSucceed;
        }
    }

    [Fact]
    public void RefreshNow_ValidReading_UpdatesStatusAndRaisesEvent()
    {
        var provider = new FakeBatteryProvider
        {
            NextStatus = new RawPowerStatus(1, 8, 72, 0, uint.MaxValue, uint.MaxValue)
        };

        using var service = new BatteryStatusService(provider);
        BatteryStatus? raised = null;
        service.StatusChanged += (_, s) => raised = s;

        BatteryStatus result = service.RefreshNow();

        Assert.Equal(72, result.Percentage);
        Assert.True(result.IsCharging);
        Assert.Equal(result, raised);
    }

    [Fact]
    public void RefreshNow_TransientFailurePreservesBrieflyThenBecomesUnavailable()
    {
        DateTimeOffset now = new(2026, 12, 31, 10, 0, 0, TimeSpan.Zero);
        var provider = new FakeBatteryProvider
        {
            NextStatus = new RawPowerStatus(0, 0, 64, 0, 5000, uint.MaxValue)
        };

        using var service = new BatteryStatusService(provider, utcNow: () => now);
        Assert.Equal("64%", service.RefreshNow().DisplayText);

        // Single transient failure within grace window keeps last valid value briefly.
        provider.ShouldSucceed = false;
        now = now.AddSeconds(20);
        Assert.Equal("64%", service.RefreshNow().DisplayText);

        // Persistent failure transitions cleanly to N/A instead of holding stale data forever.
        now = now.AddSeconds(20);
        BatteryStatus afterRepeatedFailure = service.RefreshNow();
        Assert.Equal(BatteryVisualState.Unknown, afterRepeatedFailure.VisualState);
        Assert.Equal("N/A", afterRepeatedFailure.DisplayText);
    }

    [Fact]
    public void RefreshNow_ProviderException_NeverThrowsAndFallsBackSafely()
    {
        var provider = new FakeBatteryProvider { ShouldThrow = true };
        using var service = new BatteryStatusService(provider);

        BatteryStatus status = service.RefreshNow();

        Assert.Equal(BatteryVisualState.Unknown, status.VisualState);
        Assert.Equal("N/A", status.DisplayText);
    }
}
