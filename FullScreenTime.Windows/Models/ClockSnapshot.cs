namespace FullScreenTime.Windows.Models;

/// <summary>
/// Snapshot of the formatted local time and date derived directly from the system clock.
/// </summary>
public sealed record ClockSnapshot(
    DateTime LocalTime,
    string TimeDigits,
    string TimePeriod,
    string FullTimeText,
    string DateText)
{
    public bool HasPeriod => !string.IsNullOrEmpty(TimePeriod);
}
