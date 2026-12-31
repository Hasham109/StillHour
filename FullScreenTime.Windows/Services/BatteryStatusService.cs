using System.Windows.Threading;
using FullScreenTime.Windows.Models;
using FullScreenTime.Windows.Native;

namespace FullScreenTime.Windows.Services;

/// <summary>
/// Reads live Windows battery status directly through Kernel32 GetSystemPowerStatus.
/// </summary>
public sealed class WindowsBatteryStatusProvider : IBatteryStatusProvider
{
    public bool TryGetPowerStatus(out RawPowerStatus status)
    {
        if (NativePowerMethods.GetSystemPowerStatus(out var native))
        {
            status = new RawPowerStatus(
                native.ACLineStatus,
                native.BatteryFlag,
                native.BatteryLifePercent,
                native.SystemStatusFlag,
                native.BatteryLifeTime,
                native.BatteryFullLifeTime);
            return true;
        }

        status = default;
        return false;
    }
}

/// <summary>
/// Coordinates real-time Windows battery queries, event-driven refreshes,
/// modest fallback polling, and safe failure fallback without ever interrupting the clock.
/// </summary>
public sealed class BatteryStatusService : IDisposable
{
    public static readonly TimeSpan DefaultFallbackPollingInterval = TimeSpan.FromSeconds(20);
    public static readonly TimeSpan MaxStaleRetentionDuration = TimeSpan.FromSeconds(45);
    public const int MaxConsecutiveTransientFailures = 2;

    private readonly IBatteryStatusProvider _provider;
    private readonly Func<DateTimeOffset> _utcNow;
    private readonly DispatcherTimer? _fallbackTimer;

    private BatteryStatus _currentStatus = BatteryStatus.CreateUnavailable();
    private DateTimeOffset? _lastValidReadingUtc;
    private int _consecutiveFailures;
    private bool _hasValidReading;
    private bool _disposed;

    public event EventHandler<BatteryStatus>? StatusChanged;

    public BatteryStatus CurrentStatus => _currentStatus;

    public BatteryStatusService(
        IBatteryStatusProvider? provider = null,
        Dispatcher? dispatcher = null,
        TimeSpan? fallbackInterval = null,
        Func<DateTimeOffset>? utcNow = null)
    {
        _provider = provider ?? new WindowsBatteryStatusProvider();
        _utcNow = utcNow ?? (() => DateTimeOffset.UtcNow);

        if (dispatcher is not null)
        {
            _fallbackTimer = new DispatcherTimer(DispatcherPriority.Background, dispatcher)
            {
                Interval = fallbackInterval ?? DefaultFallbackPollingInterval
            };
            _fallbackTimer.Tick += OnFallbackTimerTick;
        }
    }

    public void Start()
    {
        if (_disposed)
        {
            return;
        }

        RefreshNow();
        _fallbackTimer?.Start();
    }

    public void Stop()
    {
        _fallbackTimer?.Stop();
    }

    /// <summary>
    /// Queries Windows power status safely. Never throws to callers so battery failures cannot disrupt the clock.
    /// </summary>
    public BatteryStatus RefreshNow()
    {
        if (_disposed)
        {
            return _currentStatus;
        }

        bool succeeded = false;
        RawPowerStatus raw = default;

        try
        {
            succeeded = _provider.TryGetPowerStatus(out raw);
        }
        catch
        {
            succeeded = false;
        }

        BatteryStatus nextStatus;
        DateTimeOffset now = _utcNow();

        if (succeeded)
        {
            _consecutiveFailures = 0;
            nextStatus = BatteryStatusParser.Parse(raw);
            if (!nextStatus.IsUnavailableOrMissing || nextStatus.VisualState == BatteryVisualState.NoBattery)
            {
                _hasValidReading = true;
                _lastValidReadingUtc = now;
            }
        }
        else
        {
            _consecutiveFailures++;

            bool withinGraceWindow =
                _hasValidReading &&
                _consecutiveFailures < MaxConsecutiveTransientFailures &&
                _lastValidReadingUtc.HasValue &&
                (now - _lastValidReadingUtc.Value) <= MaxStaleRetentionDuration;

            if (withinGraceWindow)
            {
                return _currentStatus;
            }

            _hasValidReading = false;
            nextStatus = BatteryStatus.CreateUnavailable();
        }

        if (nextStatus != _currentStatus)
        {
            _currentStatus = nextStatus;
            StatusChanged?.Invoke(this, _currentStatus);
        }

        return _currentStatus;
    }

    private void OnFallbackTimerTick(object? sender, EventArgs e)
    {
        RefreshNow();
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_fallbackTimer is not null)
        {
            _fallbackTimer.Stop();
            _fallbackTimer.Tick -= OnFallbackTimerTick;
        }
    }
}
