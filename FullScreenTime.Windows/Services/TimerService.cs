using System.Windows.Threading;
using FullScreenTime.Windows.Models;

namespace FullScreenTime.Windows.Services;

/// <summary>
/// Drift-free countdown timer and stopwatch service backed by wall-clock UTC timestamps.
/// Stops its UI timer completely when idle, paused, or completed so idle CPU use remains near zero.
/// </summary>
public sealed class TimerService : IDisposable
{
    public static readonly TimeSpan MinCountdownDuration = TimeSpan.FromSeconds(1);
    public static readonly TimeSpan MaxCountdownDuration = new(99, 59, 59);
    public static readonly TimeSpan DefaultCountdownDuration = TimeSpan.FromMinutes(25);
    private static readonly TimeSpan ActiveTickInterval = TimeSpan.FromMilliseconds(100);

    private readonly Func<DateTimeOffset> _utcNow;
    private readonly DispatcherTimer? _timer;

    private TimerMode _mode = TimerMode.Countdown;
    private TimerRunState _state = TimerRunState.Idle;
    private TimeSpan _configuredDuration = DefaultCountdownDuration;
    private TimeSpan _accumulatedElapsed = TimeSpan.Zero;
    private DateTimeOffset? _runStartedUtc;
    private TimerSnapshot _currentSnapshot;
    private bool _disposed;

    public event EventHandler<TimerSnapshot>? TimerUpdated;
    public event EventHandler? CountdownCompleted;

    public TimerSnapshot CurrentSnapshot => _currentSnapshot;

    public TimerService(Dispatcher? dispatcher = null, Func<DateTimeOffset>? utcNow = null, TimeSpan? initialDuration = null)
    {
        _utcNow = utcNow ?? (() => DateTimeOffset.UtcNow);
        if (initialDuration.HasValue)
        {
            _configuredDuration = ClampDuration(initialDuration.Value);
        }

        _currentSnapshot = BuildSnapshot(_utcNow());

        if (dispatcher is not null)
        {
            _timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher)
            {
                Interval = ActiveTickInterval
            };
            _timer.Tick += OnTimerTick;
        }
    }

    public void SetMode(TimerMode mode)
    {
        if (_disposed || _mode == mode)
        {
            return;
        }

        StopTimerLoop();
        _mode = mode;
        _state = TimerRunState.Idle;
        _accumulatedElapsed = TimeSpan.Zero;
        _runStartedUtc = null;
        EmitSnapshot(force: true);
    }

    public void SetDuration(TimeSpan duration)
    {
        if (_disposed)
        {
            return;
        }

        TimeSpan clamped = ClampDuration(duration);
        StopTimerLoop();
        _mode = TimerMode.Countdown;
        _configuredDuration = clamped;
        _accumulatedElapsed = TimeSpan.Zero;
        _runStartedUtc = null;
        _state = TimerRunState.Idle;
        EmitSnapshot(force: true);
    }

    public void Start()
    {
        if (_disposed || _state == TimerRunState.Running)
        {
            return;
        }

        if (_mode == TimerMode.Countdown && _state == TimerRunState.Completed)
        {
            _accumulatedElapsed = TimeSpan.Zero;
        }

        _runStartedUtc = _utcNow();
        _state = TimerRunState.Running;
        _timer?.Start();
        EmitSnapshot(force: true);
    }

    public void Pause()
    {
        if (_disposed || _state != TimerRunState.Running)
        {
            return;
        }

        DateTimeOffset now = _utcNow();
        _accumulatedElapsed = GetTotalElapsed(now);
        _runStartedUtc = null;
        _state = TimerRunState.Paused;
        StopTimerLoop();
        EmitSnapshot(force: true);
    }

    public void ToggleStartPause()
    {
        if (_state == TimerRunState.Running)
        {
            Pause();
        }
        else
        {
            Start();
        }
    }

    public void Reset()
    {
        if (_disposed)
        {
            return;
        }

        StopTimerLoop();
        _accumulatedElapsed = TimeSpan.Zero;
        _runStartedUtc = null;
        _state = TimerRunState.Idle;
        EmitSnapshot(force: true);
    }

    public void AddTime(TimeSpan delta)
    {
        if (_disposed || _mode != TimerMode.Countdown)
        {
            return;
        }

        if (_state == TimerRunState.Completed && delta > TimeSpan.Zero)
        {
            _configuredDuration = ClampDuration(delta);
            _accumulatedElapsed = TimeSpan.Zero;
            _runStartedUtc = _utcNow();
            _state = TimerRunState.Running;
            _timer?.Start();
            EmitSnapshot(force: true);
            return;
        }

        TimeSpan next = ClampDuration(_configuredDuration + delta);
        _configuredDuration = next;

        // If reduced below already-elapsed time while running, complete cleanly.
        RefreshNow();
    }

    public TimerSnapshot RefreshNow()
    {
        if (_disposed)
        {
            return _currentSnapshot;
        }

        bool justCompleted = false;
        DateTimeOffset now = _utcNow();

        if (_state == TimerRunState.Running && _mode == TimerMode.Countdown)
        {
            TimeSpan elapsed = GetTotalElapsed(now);
            if (elapsed >= _configuredDuration)
            {
                _accumulatedElapsed = _configuredDuration;
                _runStartedUtc = null;
                _state = TimerRunState.Completed;
                StopTimerLoop();
                justCompleted = true;
            }
        }

        EmitSnapshot(force: justCompleted);

        if (justCompleted)
        {
            CountdownCompleted?.Invoke(this, EventArgs.Empty);
        }

        return _currentSnapshot;
    }

    public static TimeSpan ClampDuration(TimeSpan duration)
    {
        if (duration < MinCountdownDuration)
        {
            return MinCountdownDuration;
        }

        if (duration > MaxCountdownDuration)
        {
            return MaxCountdownDuration;
        }

        return TimeSpan.FromSeconds(Math.Round(duration.TotalSeconds));
    }

    public static string FormatDuration(TimeSpan duration)
    {
        TimeSpan safe = duration < TimeSpan.Zero ? TimeSpan.Zero : duration;
        int totalHours = (int)safe.TotalHours;
        if (totalHours > 0)
        {
            return $"{totalHours:00}:{safe.Minutes:00}:{safe.Seconds:00}";
        }

        return $"{safe.Minutes:00}:{safe.Seconds:00}";
    }

    private TimeSpan GetTotalElapsed(DateTimeOffset now)
    {
        if (_state == TimerRunState.Running && _runStartedUtc.HasValue)
        {
            TimeSpan delta = now - _runStartedUtc.Value;
            if (delta > TimeSpan.Zero)
            {
                return _accumulatedElapsed + delta;
            }
        }

        return _accumulatedElapsed;
    }

    private TimerSnapshot BuildSnapshot(DateTimeOffset now)
    {
        TimeSpan elapsed = GetTotalElapsed(now);
        TimeSpan displayDuration;
        double progress;

        if (_mode == TimerMode.Countdown)
        {
            TimeSpan exactRemaining = _configuredDuration - elapsed;
            if (exactRemaining <= TimeSpan.Zero || _state == TimerRunState.Completed)
            {
                displayDuration = TimeSpan.Zero;
                progress = 0.0;
            }
            else
            {
                // Use whole-second ceiling while running so 00:00 appears strictly upon completion.
                double seconds = _state == TimerRunState.Running
                    ? Math.Ceiling(exactRemaining.TotalSeconds)
                    : Math.Round(exactRemaining.TotalSeconds);
                displayDuration = TimeSpan.FromSeconds(Math.Clamp(seconds, 0, _configuredDuration.TotalSeconds));
                progress = _configuredDuration.TotalSeconds > 0
                    ? Math.Clamp(exactRemaining.TotalSeconds / _configuredDuration.TotalSeconds, 0.0, 1.0)
                    : 0.0;
            }
        }
        else
        {
            displayDuration = TimeSpan.FromSeconds(Math.Floor(Math.Max(0, elapsed.TotalSeconds)));
            progress = 0.0;
        }

        string formatted = FormatDuration(displayDuration);

        string statusLabel = (_mode, _state) switch
        {
            (TimerMode.Countdown, TimerRunState.Completed) => "Time's up",
            (_, TimerRunState.Paused) => "Paused",
            (TimerMode.Stopwatch, TimerRunState.Idle) => "Stopwatch",
            (TimerMode.Countdown, TimerRunState.Idle) => "Timer",
            _ => string.Empty
        };

        string modeWord = _mode == TimerMode.Countdown ? "Countdown timer" : "Stopwatch";
        string statePhrase = _state switch
        {
            TimerRunState.Running => "running",
            TimerRunState.Paused => "paused",
            TimerRunState.Completed => "completed, time's up",
            _ => "ready"
        };

        string accessible = $"{modeWord} {formatted}, {statePhrase}";

        return new TimerSnapshot(
            Mode: _mode,
            State: _state,
            ConfiguredDuration: _configuredDuration,
            DisplayDuration: displayDuration,
            ProgressRatio: progress,
            FormattedTime: formatted,
            StatusLabel: statusLabel,
            AccessibleDescription: accessible);
    }

    private void EmitSnapshot(bool force)
    {
        TimerSnapshot next = BuildSnapshot(_utcNow());
        if (force || next != _currentSnapshot)
        {
            _currentSnapshot = next;
            TimerUpdated?.Invoke(this, next);
        }
    }

    private void StopTimerLoop()
    {
        _timer?.Stop();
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
        if (_timer is not null)
        {
            _timer.Stop();
            _timer.Tick -= OnTimerTick;
        }
    }
}
