namespace FullScreenTime.Windows.Models;

/// <summary>
/// Persisted user interface preferences. Contains no personal data or battery history.
/// </summary>
public sealed class AppSettings
{
    public bool Use24HourFormat { get; set; } = false;

    public bool ShowSeconds { get; set; } = false;

    public bool StartInFullScreen { get; set; } = true;

    public bool AlwaysOnTop { get; set; } = false;

    public bool KeepScreenAwake { get; set; } = false;

    public string? PreferredMonitorDeviceName { get; set; }

    public int LastTimerDurationSeconds { get; set; } = 25 * 60;

    public bool TimerSoundEnabled { get; set; } = true;

    public InterfaceLayoutSettings Layout { get; set; } = new();

    public void Sanitize()
    {
        LastTimerDurationSeconds = Math.Clamp(LastTimerDurationSeconds, 1, 99 * 3600 + 59 * 60 + 59);
        Layout ??= new InterfaceLayoutSettings();
        Layout.Sanitize();
    }

    public AppSettings Clone() => new()
    {
        Use24HourFormat = Use24HourFormat,
        ShowSeconds = ShowSeconds,
        StartInFullScreen = StartInFullScreen,
        AlwaysOnTop = AlwaysOnTop,
        KeepScreenAwake = KeepScreenAwake,
        PreferredMonitorDeviceName = PreferredMonitorDeviceName,
        LastTimerDurationSeconds = LastTimerDurationSeconds,
        TimerSoundEnabled = TimerSoundEnabled,
        Layout = Layout.Clone()
    };
}
