namespace FullScreenTime.Windows.Services;

/// <summary>
/// Raw fields read from Windows GetSystemPowerStatus.
/// </summary>
public readonly record struct RawPowerStatus(
    byte AcLineStatus,
    byte BatteryFlag,
    byte BatteryLifePercent,
    byte SystemStatusFlag,
    uint BatteryLifeTime,
    uint BatteryFullLifeTime);

/// <summary>
/// Abstraction around the native Windows power API so parsing and failure handling can be unit tested.
/// </summary>
public interface IBatteryStatusProvider
{
    bool TryGetPowerStatus(out RawPowerStatus status);
}
