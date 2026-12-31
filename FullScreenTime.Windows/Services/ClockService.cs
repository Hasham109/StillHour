using System.Globalization;
using System.Windows.Threading;
using FullScreenTime.Windows.Models;

namespace FullScreenTime.Windows.Services;

/// <summary>
/// Provides drift-free local time and date snapshots directly from DateTime.Now.
/// Schedules updates only at minute boundaries by default, or second boundaries when seconds are shown.
/// </summary>
public sealed class ClockService : IDisposable
{
    private const int BoundaryBufferMilliseconds = 20;

    private readonly Func<DateTime> _localNow;
    private readonly DispatcherTimer? _timer;

    private bool _use24HourFormat;
    private bool _showSeconds;
    private bool _isRunning;
    private bool _disposed;
    private ClockSnapshot _currentSnapshot;

    public event EventHandler<ClockSnapshot>? TimeUpdated;

    public ClockSnapshot CurrentSnapshot => _currentSnapshot;

    public ClockService(Dispatcher? dispatcher = null, Func<DateTime>? localNow = null)
    {
        _localNow = localNow ?? (() => DateTime.Now);
        _currentSnapshot = Format(_localNow(), _use24HourFormat, _showSeconds);

        if (dispatcher is not null)
        {
            _timer = new DispatcherTimer(DispatcherPriority.Render, dispatcher);
            _timer.Tick += OnTimerTick;
        }
    }

    public void Configure(bool use24HourFormat, bool showSeconds)
    {
        bool changed = _use24HourFormat != use24HourFormat || _showSeconds != showSeconds;
        _use24HourFormat = use24HourFormat;
        _showSeconds = showSeconds;

        if (changed || !_isRunning)
        {
            RefreshNow();
        }
    }

    public void Start()
    {
        if (_disposed)
        {
            return;
        }

        _isRunning = true;
        RefreshNow();
    }

    public void Stop()
    {
        _isRunning = false;
        _timer?.Stop();
    }

    public ClockSnapshot RefreshNow()
    {
        if (_disposed)
        {
            return _currentSnapshot;
        }

        DateTime now = _localNow();
        ClockSnapshot snapshot = Format(now, _use24HourFormat, _showSeconds);

        if (snapshot != _currentSnapshot)
        {
            _currentSnapshot = snapshot;
            TimeUpdated?.Invoke(this, snapshot);
        }

        if (_isRunning && _timer is not null)
        {
            _timer.Stop();
            _timer.Interval = CalculateNextTickDelay(now, _showSeconds);
            _timer.Start();
        }

        return snapshot;
    }

    public static TimeSpan CalculateNextTickDelay(DateTime now, bool showSeconds)
    {
        int remainingMs = showSeconds
            ? (1000 - now.Millisecond) + BoundaryBufferMilliseconds
            : ((60 - now.Second) * 1000) - now.Millisecond + BoundaryBufferMilliseconds;

        if (remainingMs < 50)
        {
            remainingMs = showSeconds ? 1000 : 60_000;
        }

        return TimeSpan.FromMilliseconds(remainingMs);
    }

    public static ClockSnapshot Format(
        DateTime localTime,
        bool use24HourFormat,
        bool showSeconds,
        CultureInfo? culture = null)
    {
        CultureInfo effectiveCulture = culture ?? CultureInfo.CurrentCulture;

        string digits;
        string period;
        string fullTime;

        if (use24HourFormat)
        {
            string pattern = showSeconds ? "HH:mm:ss" : "HH:mm";
            digits = localTime.ToString(pattern, effectiveCulture);
            period = string.Empty;
            fullTime = digits;
        }
        else
        {
            string pattern = showSeconds ? "h:mm:ss" : "h:mm";
            digits = localTime.ToString(pattern, effectiveCulture);

            // Some regional cultures leave AM/PM designators blank; fall back to AM/PM so 12-hour mode is never ambiguous.
            bool hasDesignators =
                !string.IsNullOrWhiteSpace(effectiveCulture.DateTimeFormat.AMDesignator) &&
                !string.IsNullOrWhiteSpace(effectiveCulture.DateTimeFormat.PMDesignator);

            period = localTime.ToString("tt", hasDesignators ? effectiveCulture : CultureInfo.InvariantCulture).Trim();
            fullTime = $"{digits} {period}";
        }

        string dateText = FormatFullDate(localTime, effectiveCulture);
        return new ClockSnapshot(localTime, digits, period, fullTime, dateText);
    }

    public static string FormatFullDate(DateTime localTime, CultureInfo culture)
    {
        string longDatePattern = culture.DateTimeFormat.LongDatePattern;
        string formatted = localTime.ToString("D", culture);

        // Ensure the weekday is always present even on locales whose LongDatePattern omits dddd/ddd.
        if (!longDatePattern.Contains("ddd", StringComparison.Ordinal))
        {
            string weekday = localTime.ToString("dddd", culture);
            formatted = $"{weekday}, {formatted}";
        }

        return formatted;
    }

    private void OnTimerTick(object? sender, EventArgs e)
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
        _isRunning = false;
        if (_timer is not null)
        {
            _timer.Stop();
            _timer.Tick -= OnTimerTick;
        }
    }
}
