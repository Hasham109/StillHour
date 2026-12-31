namespace FullScreenTime.Windows.Models;

public enum TimerMode
{
    Countdown,
    Stopwatch
}

public enum TimerRunState
{
    Idle,
    Running,
    Paused,
    Completed
}

/// <summary>
/// Immutable snapshot of the desk timer / stopwatch state for UI binding and accessibility.
/// </summary>
public sealed record TimerSnapshot(
    TimerMode Mode,
    TimerRunState State,
    TimeSpan ConfiguredDuration,
    TimeSpan DisplayDuration,
    double ProgressRatio,
    string FormattedTime,
    string StatusLabel,
    string AccessibleDescription)
{
    public bool IsRunning => State == TimerRunState.Running;
    public bool IsPaused => State == TimerRunState.Paused;
    public bool IsCompleted => State == TimerRunState.Completed;
    public bool IsCountdown => Mode == TimerMode.Countdown;
    public bool IsStopwatch => Mode == TimerMode.Stopwatch;
    public bool HasStatusLabel => !string.IsNullOrWhiteSpace(StatusLabel);
    public string PrimaryActionLabel => IsRunning ? "Pause" : (IsPaused ? "Resume" : "Start");
}
